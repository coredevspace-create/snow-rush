using System.Runtime.CompilerServices;
using UnityEngine;

namespace SnowRush.UI
{
    /// <summary>
    /// Formats d'affichage à la française : « 12 450 », « 1,2 km », « 1:42,3 », « RECORD : 12 450 ».
    /// <para>
    /// L'interface est redessinée à chaque image. Pour qu'une valeur qui ne change pas (record, pièces, temps entre deux
    /// dixièmes, vitesse stable…) ne recrée pas son texte à chaque image, les textes formatés sont gardés dans de petits
    /// caches : rien n'est alloué tant que la valeur reste la même, donc moins de passages du ramasse-miettes et moins
    /// d'à-coups sur mobile. Fil principal uniquement, comme toute l'interface.
    /// </para>
    /// </summary>
    public static class UiFormat
    {
        private const int CacheBits = 7; // 128 ensembles de 2 textes par format

        /// <summary>Premier indice de l'ensemble d'un hachage (hachage de Fibonacci) ; ses deux cases sont i et i + 1.</summary>
        private static int SetOf(int hash) => (int)(unchecked((uint)hash * 2654435761u) >> (32 - CacheBits)) << 1;

        /// <summary>
        /// Cache à deux cases par ensemble : la case 0 tient le texte servi en dernier, la case 1 le précédent. Deux textes
        /// affichés sur le même écran qui tombent dans le même ensemble ne se chassent donc pas à chaque image ; seul un
        /// troisième fait oublier le plus ancien. La clé est un entier et, pour <see cref="Join"/>, un préfixe et un
        /// suffixe comparés par référence (des textes constants du code : le même objet à chaque appel).
        /// </summary>
        private sealed class TextCache
        {
            private readonly int[] _values = new int[2 << CacheBits];
            private readonly string[] _prefixes = new string[2 << CacheBits];
            private readonly string[] _suffixes = new string[2 << CacheBits];
            private readonly string[] _texts = new string[2 << CacheBits];

            public string Find(int value, string prefix, string suffix, out int set)
            {
                int h = value;
                unchecked
                {
                    if (prefix != null) h = h * 31 + RuntimeHelpers.GetHashCode(prefix);
                    if (suffix != null) h = h * 31 + RuntimeHelpers.GetHashCode(suffix);
                }
                set = SetOf(h);
                if (Holds(set, value, prefix, suffix)) return _texts[set];
                if (!Holds(set + 1, value, prefix, suffix)) return null;
                Swap(set); // servi à l'instant : il passe devant
                return _texts[set];
            }

            public string Store(int set, int value, string prefix, string suffix, string text)
            {
                Copy(set, set + 1); // l'ancien premier devient second ; l'ancien second est oublié
                _values[set] = value;
                _prefixes[set] = prefix;
                _suffixes[set] = suffix;
                return _texts[set] = text;
            }

            private bool Holds(int i, int value, string prefix, string suffix)
                => _texts[i] != null && _values[i] == value && ReferenceEquals(_prefixes[i], prefix) && ReferenceEquals(_suffixes[i], suffix);

            private void Copy(int from, int to)
            {
                _values[to] = _values[from];
                _prefixes[to] = _prefixes[from];
                _suffixes[to] = _suffixes[from];
                _texts[to] = _texts[from];
            }

            private void Swap(int set)
            {
                (_values[set], _values[set + 1]) = (_values[set + 1], _values[set]);
                (_prefixes[set], _prefixes[set + 1]) = (_prefixes[set + 1], _prefixes[set]);
                (_suffixes[set], _suffixes[set + 1]) = (_suffixes[set + 1], _suffixes[set]);
                (_texts[set], _texts[set + 1]) = (_texts[set + 1], _texts[set]);
            }
        }

        /// <summary>
        /// Même cache, gardé par référence : une paire de textes (<see cref="Concat"/>) ou un texte seul
        /// (<see cref="Upper"/>, second texte nul).
        /// </summary>
        private sealed class PairCache
        {
            private readonly string[] _a = new string[2 << CacheBits];
            private readonly string[] _b = new string[2 << CacheBits];
            private readonly string[] _texts = new string[2 << CacheBits];

            public string Find(string a, string b, out int set)
            {
                int h = RuntimeHelpers.GetHashCode(a);
                if (b != null) h = unchecked(h * 31 + RuntimeHelpers.GetHashCode(b));
                set = SetOf(h);
                if (ReferenceEquals(_a[set], a) && ReferenceEquals(_b[set], b)) return _texts[set];
                if (!ReferenceEquals(_a[set + 1], a) || !ReferenceEquals(_b[set + 1], b)) return null;
                (_a[set], _a[set + 1]) = (_a[set + 1], _a[set]);
                (_b[set], _b[set + 1]) = (_b[set + 1], _b[set]);
                (_texts[set], _texts[set + 1]) = (_texts[set + 1], _texts[set]);
                return _texts[set];
            }

            public string Store(int set, string a, string b, string text)
            {
                _a[set + 1] = _a[set];
                _b[set + 1] = _b[set];
                _texts[set + 1] = _texts[set];
                _a[set] = a;
                _b[set] = b;
                return _texts[set] = text;
            }
        }

        private static readonly TextCache Numbers = new TextCache();
        private static readonly TextCache Distances = new TextCache();
        private static readonly TextCache Times = new TextCache();
        private static readonly TextCache Joins = new TextCache();
        private static readonly TextCache Ratios = new TextCache();
        private static readonly char[] Digits = new char[16];

        /// <summary>Nombre entier, milliers séparés par une espace : « 12 450 », « -1 200 ».</summary>
        public static string Number(int value)
            => Numbers.Find(value, null, null, out int set) ?? Numbers.Store(set, value, null, null, FormatNumber(value));

        /// <summary>Compteur de collection : « 3/12 » (nombres de 0 à 65 535).</summary>
        public static string Ratio(int count, int total)
        {
            int key = (count & 0xFFFF) << 16 | (total & 0xFFFF);
            return Ratios.Find(key, null, null, out int set) ?? Ratios.Store(set, key, null, null, count + "/" + total);
        }

        /// <summary>Distance : « 850 m » en dessous d'un kilomètre, puis « 1,2 km » (au dixième).</summary>
        public static string Distance(float meters)
        {
            if (!(meters >= 0f)) meters = 0f; // négatif ou NaN
            int m = Mathf.RoundToInt(Mathf.Min(meters, 1e9f));
            if (m < 1000) return Distances.Find(m, null, null, out int set) ?? Distances.Store(set, m, null, null, m + " m");
            int tenths = Mathf.RoundToInt(Mathf.Min(meters, 1e9f) / 100f);
            int key = ~tenths; // clés négatives : pas de mélange avec les mètres
            return Distances.Find(key, null, null, out int kmSet)
                   ?? Distances.Store(kmSet, key, null, null, (tenths / 10) + "," + (tenths % 10) + " km");
        }

        /// <summary>Temps de course : « 1:42,3 » (minutes, secondes, dixièmes), « -- » si nul.</summary>
        public static string Time(float seconds)
        {
            if (!(seconds > 0f)) return "--"; // nul, négatif ou NaN
            int tenths = Mathf.RoundToInt(Mathf.Min(seconds, 1e7f) * 10f);
            if (Times.Find(tenths, null, null, out int set) is string cached) return cached;
            int minutes = tenths / 600;
            int rest = tenths % 600;
            return Times.Store(set, tenths, null, null, $"{minutes}:{rest / 10:00},{rest % 10}");
        }

        /// <summary>
        /// Texte « préfixe + nombre + suffixe », le nombre au format de <see cref="Number"/> : « RECORD : 12 450 »,
        /// « x3 », « ENCORE 2 VIES ». Préfixe et suffixe sont des textes constants (gardés par référence).
        /// </summary>
        public static string Join(string prefix, int value, string suffix = null)
            => Joins.Find(value, prefix, suffix, out int set)
               ?? Joins.Store(set, value, prefix, suffix, string.Concat(prefix, Number(value), suffix));

        private static readonly PairCache Concats = new PairCache();
        private static readonly PairCache Uppers = new PairCache();

        /// <summary>
        /// « a + b », gardé tant que les deux textes sont les mêmes objets : des constantes du code ou des textes déjà gardés
        /// par <see cref="UiFormat"/> (« Meilleur temps : » + <see cref="Time"/>, « SCORE » + <see cref="Multiplier"/>).
        /// </summary>
        public static string Concat(string a, string b)
        {
            if (string.IsNullOrEmpty(a)) return b ?? "";
            if (string.IsNullOrEmpty(b)) return a;
            return Concats.Find(a, b, out int set) ?? Concats.Store(set, a, b, string.Concat(a, b));
        }

        /// <summary>Texte en majuscules, gardé tant que le texte d'origine est le même objet (libellés constants).</summary>
        public static string Upper(string text)
        {
            if (string.IsNullOrEmpty(text)) return text ?? "";
            return Uppers.Find(text, null, out int set) ?? Uppers.Store(set, text, null, text.ToUpperInvariant());
        }

        private static readonly string[] Multipliers = new string[101];

        /// <summary>Multiplicateur au dixième : « x1,3 », « x3 » (de x0 à x10, textes gardés).</summary>
        public static string Multiplier(float value)
        {
            int tenths = Mathf.Clamp(Mathf.RoundToInt(value * 10f), 0, Multipliers.Length - 1);
            return Multipliers[tenths] ??= tenths % 10 == 0 ? "x" + tenths / 10 : "x" + tenths / 10 + "," + tenths % 10;
        }

        public static string Flips(int flips) => flips switch
        {
            0 => "--",
            1 => "Simple",
            2 => "Double",
            3 => "Triple",
            _ => Join(null, flips, " flips"),
        };

        private static string FormatNumber(int value)
        {
            long v = value;
            bool negative = v < 0;
            if (negative) v = -v;
            int i = Digits.Length, count = 0;
            do
            {
                if (count > 0 && count % 3 == 0) Digits[--i] = ' ';
                Digits[--i] = (char)('0' + (int)(v % 10));
                v /= 10;
                count++;
            } while (v > 0);
            if (negative) Digits[--i] = '-';
            return new string(Digits, i, Digits.Length - i);
        }
    }
}
