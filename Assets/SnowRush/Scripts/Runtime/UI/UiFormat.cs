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
        private const int CacheBits = 7; // 128 textes gardés par format

        /// <summary>
        /// Cache à accès direct : une case par clé (hachage de Fibonacci), la dernière valeur écrite remplace l'ancienne.
        /// La clé est un entier et, pour <see cref="Join"/>, un préfixe et un suffixe comparés par référence (des
        /// textes constants du code : le même objet à chaque appel).
        /// </summary>
        private sealed class TextCache
        {
            private readonly int[] _values = new int[1 << CacheBits];
            private readonly string[] _prefixes = new string[1 << CacheBits];
            private readonly string[] _suffixes = new string[1 << CacheBits];
            private readonly string[] _texts = new string[1 << CacheBits];

            public string Find(int value, string prefix, string suffix, out int slot)
            {
                unchecked
                {
                    int h = value;
                    if (prefix != null) h = h * 31 + RuntimeHelpers.GetHashCode(prefix);
                    if (suffix != null) h = h * 31 + RuntimeHelpers.GetHashCode(suffix);
                    slot = (int)(((uint)h * 2654435761u) >> (32 - CacheBits));
                }
                string text = _texts[slot];
                if (text == null || _values[slot] != value) return null;
                return ReferenceEquals(_prefixes[slot], prefix) && ReferenceEquals(_suffixes[slot], suffix) ? text : null;
            }

            public string Store(int slot, int value, string prefix, string suffix, string text)
            {
                _values[slot] = value;
                _prefixes[slot] = prefix;
                _suffixes[slot] = suffix;
                _texts[slot] = text;
                return text;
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
            => Numbers.Find(value, null, null, out int slot) ?? Numbers.Store(slot, value, null, null, FormatNumber(value));

        /// <summary>Compteur de collection : « 3/12 » (nombres de 0 à 65 535).</summary>
        public static string Ratio(int count, int total)
        {
            int key = (count & 0xFFFF) << 16 | (total & 0xFFFF);
            return Ratios.Find(key, null, null, out int slot) ?? Ratios.Store(slot, key, null, null, count + "/" + total);
        }

        /// <summary>Distance : « 850 m » en dessous d'un kilomètre, puis « 1,2 km » (au dixième).</summary>
        public static string Distance(float meters)
        {
            if (!(meters >= 0f)) meters = 0f; // négatif ou NaN
            int m = Mathf.RoundToInt(Mathf.Min(meters, 1e9f));
            if (m < 1000) return Distances.Find(m, null, null, out int slot) ?? Distances.Store(slot, m, null, null, m + " m");
            int tenths = Mathf.RoundToInt(Mathf.Min(meters, 1e9f) / 100f);
            int key = ~tenths; // clés négatives : pas de mélange avec les mètres
            return Distances.Find(key, null, null, out int kmSlot)
                   ?? Distances.Store(kmSlot, key, null, null, (tenths / 10) + "," + (tenths % 10) + " km");
        }

        /// <summary>Temps de course : « 1:42,3 » (minutes, secondes, dixièmes), « -- » si nul.</summary>
        public static string Time(float seconds)
        {
            if (!(seconds > 0f)) return "--"; // nul, négatif ou NaN
            int tenths = Mathf.RoundToInt(Mathf.Min(seconds, 1e7f) * 10f);
            if (Times.Find(tenths, null, null, out int slot) is string cached) return cached;
            int minutes = tenths / 600;
            int rest = tenths % 600;
            return Times.Store(slot, tenths, null, null, $"{minutes}:{rest / 10:00},{rest % 10}");
        }

        /// <summary>
        /// Texte « préfixe + nombre + suffixe », le nombre au format de <see cref="Number"/> : « RECORD : 12 450 »,
        /// « x3 », « ENCORE 2 VIES ». Préfixe et suffixe sont des textes constants (gardés par référence).
        /// </summary>
        public static string Join(string prefix, int value, string suffix = null)
            => Joins.Find(value, prefix, suffix, out int slot)
               ?? Joins.Store(slot, value, prefix, suffix, string.Concat(prefix, Number(value), suffix));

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
