using System;
using System.Numerics;

namespace SnowRush.Simulation
{
    /// <summary>Niveau d'une piste, comme dans les stations françaises (couleur des balises et du plan des pistes).</summary>
    public enum PisteLevel
    {
        None = 0,
        Verte = 1,
        Bleue = 2,
        Rouge = 3,
        Noire = 4,
    }

    /// <summary>Nom, difficulté et couleur de chaque niveau de piste (code couleur des stations françaises).</summary>
    public static class PisteLevels
    {
        /// <summary>Les quatre niveaux, du plus facile au plus difficile.</summary>
        public static readonly PisteLevel[] All = { PisteLevel.Verte, PisteLevel.Bleue, PisteLevel.Rouge, PisteLevel.Noire };

        /// <summary>« VERTE », « BLEUE », « ROUGE », « NOIRE » (vide sans niveau).</summary>
        public static string Name(PisteLevel level) => level switch
        {
            PisteLevel.Verte => "VERTE",
            PisteLevel.Bleue => "BLEUE",
            PisteLevel.Rouge => "ROUGE",
            PisteLevel.Noire => "NOIRE",
            _ => "",
        };

        /// <summary>Difficulté en clair, comme sur les plans des stations.</summary>
        public static string Difficulty(PisteLevel level) => level switch
        {
            PisteLevel.Verte => "Facile",
            PisteLevel.Bleue => "Moyenne",
            PisteLevel.Rouge => "Difficile",
            PisteLevel.Noire => "Très difficile",
            _ => "",
        };

        /// <summary>Couleur du niveau (composantes 0..1) ; orange de balisage sans niveau.</summary>
        public static Vector3 Color(PisteLevel level) => level switch
        {
            PisteLevel.Verte => new Vector3(0.13f, 0.66f, 0.29f),
            PisteLevel.Bleue => new Vector3(0.10f, 0.44f, 0.92f),
            PisteLevel.Rouge => new Vector3(0.90f, 0.15f, 0.16f),
            PisteLevel.Noire => new Vector3(0.09f, 0.09f, 0.11f),
            _ => new Vector3(1f, 0.45f, 0.05f),
        };
    }

    /// <summary>
    /// Un tronçon de piste dessinée. Le cap, la pente et les bosses passent en douceur des valeurs de fin du tronçon
    /// précédent à celles de ce tronçon. Le contenu (tremplins, obstacles, forêt) est celui du tronçon.
    /// </summary>
    public struct PisteLeg
    {
        /// <summary>Longueur du tronçon, le long de la descente (m, selon Z).</summary>
        public float Length;
        /// <summary>Cap de la piste en fin de tronçon (degrés ; + : vers +X, à droite en descendant ; au plus ±60°).</summary>
        public float Heading;
        /// <summary>Pente de la piste en fin de tronçon, dans le sens de la piste (m/m : 0,2 = 20 %).</summary>
        public float Gradient;
        /// <summary>Probabilité d'un tremplin sur ce tronçon (segments pairs seulement), 0 à 1.</summary>
        public float Kickers;
        /// <summary>Multiplicateur du nombre d'obstacles sur la piste (0 : aucun).</summary>
        public float Obstacles;
        /// <summary>Multiplicateur des sapins des berges (0,3 : alpage dégagé ; 1,5 : forêt dense).</summary>
        public float Forest;
        /// <summary>Hauteur des bosses en fin de tronçon (m).</summary>
        public float Rollers;

        public PisteLeg(float length, float heading, float gradient, float kickers = 0f, float obstacles = 1f,
                        float forest = 1f, float rollers = 0.6f)
        {
            Length = length;
            Heading = heading;
            Gradient = gradient;
            Kickers = kickers;
            Obstacles = obstacles;
            Forest = forest;
            Rollers = rollers;
        }
    }

    /// <summary>
    /// Tracé d'une piste dessinée : une suite de tronçons (lignes droites, grands virages, lacets, murs, replats) qui se
    /// répète sans fin (le Sans fin la reprend ; la Descente s'arrête à sa ligne d'arrivée). Le dernier tronçon revient
    /// au cap 0 et ses valeurs de fin sont celles du départ : la répétition se raccorde sans couture.
    ///
    /// Fournit l'axe de la piste <c>X = C(z)</c> (intégrale de la tangente du cap), l'altitude de l'axe <c>B(z)</c>
    /// (la piste descend de <c>pente</c> mètres par mètre parcouru, soit <c>pente / cos(cap)</c> par mètre selon Z) et la
    /// longueur parcourue <c>A(z)</c>. Ces intégrales sont tabulées au mètre (Simpson), puis interpolées par des cubiques
    /// d'Hermite avec les dérivées exactes : valeurs et pentes continues partout.
    /// </summary>
    public sealed class PisteLayout
    {
        /// <summary>Cap maximal accepté (degrés) : au-delà, les rangées de la piste (Z constant) la couperaient trop en biais.</summary>
        public const float MaxHeadingDeg = 60f;
        private const float Step = 1f;

        private readonly PisteLeg[] _legs;
        private readonly float[] _keyZ;
        private readonly float[] _keyHeading; // radians
        private readonly float[] _keyGradient;
        private readonly float[] _keyRollers;
        private readonly float[] _center, _base, _arc;
        // Dérivées des intégrales, gardées une fois pour toutes (aucune allocation par appel).
        private readonly Func<float, float> _tan, _secant, _baseRate;

        public PisteLayout(params PisteLeg[] legs)
        {
            if (legs == null || legs.Length == 0) throw new ArgumentException("Une piste a au moins un tronçon.", nameof(legs));
            _legs = (PisteLeg[])legs.Clone();
            _tan = Tan;
            _secant = Secant;
            _baseRate = BaseRate;
            int n = _legs.Length;
            _keyZ = new float[n + 1];
            _keyHeading = new float[n + 1];
            _keyGradient = new float[n + 1];
            _keyRollers = new float[n + 1];
            var last = _legs[n - 1];
            _keyHeading[0] = 0f;
            _keyGradient[0] = MathF.Max(0f, last.Gradient);
            _keyRollers[0] = MathF.Max(0f, last.Rollers);
            for (int i = 0; i < n; i++)
            {
                var leg = _legs[i];
                if (!(leg.Length > 1f)) throw new ArgumentException("Tronçon trop court : " + leg.Length, nameof(legs));
                _keyZ[i + 1] = _keyZ[i] + leg.Length;
                float heading = SimMath.Clamp(leg.Heading, -MaxHeadingDeg, MaxHeadingDeg);
                _keyHeading[i + 1] = i == n - 1 ? 0f : heading * SimMath.Deg2Rad; // la boucle revient dans l'axe
                _keyGradient[i + 1] = MathF.Max(0f, leg.Gradient);
                _keyRollers[i + 1] = MathF.Max(0f, leg.Rollers);
            }
            Period = _keyZ[n];

            int count = (int)MathF.Ceiling(Period / Step) + 1;
            _center = new float[count];
            _base = new float[count];
            _arc = new float[count];
            for (int i = 1; i < count; i++)
            {
                float a = (i - 1) * Step, b = MathF.Min(i * Step, Period), m = 0.5f * (a + b), h = b - a;
                _center[i] = _center[i - 1] + h / 6f * (Tan(a) + 4f * Tan(m) + Tan(b));
                _base[i] = _base[i - 1] + h / 6f * (BaseRate(a) + 4f * BaseRate(m) + BaseRate(b));
                _arc[i] = _arc[i - 1] + h / 6f * (Secant(a) + 4f * Secant(m) + Secant(b));
            }
            PeriodCenter = _center[count - 1];
            PeriodDrop = -_base[count - 1];
            PeriodArc = _arc[count - 1];
        }

        /// <summary>Longueur d'un tour du tracé (m, selon Z).</summary>
        public float Period { get; }
        /// <summary>Décalage latéral de l'axe sur un tour (m).</summary>
        public float PeriodCenter { get; }
        /// <summary>Dénivelé d'un tour (m, positif).</summary>
        public float PeriodDrop { get; }
        /// <summary>Longueur parcourue sur l'axe en un tour (m).</summary>
        public float PeriodArc { get; }
        public int LegCount => _legs.Length;
        public PisteLeg Leg(int index) => _legs[index];
        /// <summary>Début du tronçon <paramref name="index"/> (m, selon Z, dans le premier tour).</summary>
        public float LegStart(int index) => _keyZ[index];

        // ------------------------------------------------------------------ Valeurs locales

        /// <summary>Tronçon à la distance <paramref name="z"/> (le tracé se répète).</summary>
        public ref readonly PisteLeg LegAt(float z)
        {
            float r = Wrap(z, out _);
            int i = KeyIndex(r);
            return ref _legs[Math.Min(i, _legs.Length - 1)];
        }

        /// <summary>Cap de la piste (radians, 0 = +Z).</summary>
        public float Heading(float z) => z <= 0f ? 0f : Key(_keyHeading, Wrap(z, out _));

        /// <summary>Pente de la piste dans son sens (m/m).</summary>
        public float Gradient(float z) => Key(_keyGradient, z <= 0f ? 0f : Wrap(z, out _));

        /// <summary>Hauteur des bosses (m).</summary>
        public float Rollers(float z) => Key(_keyRollers, z <= 0f ? 0f : Wrap(z, out _));

        /// <summary>Tangente du cap : dX/dZ de l'axe.</summary>
        public float CenterSlope(float z) => MathF.Tan(Heading(z));

        /// <summary>Altitude de l'axe par mètre selon Z (négative) : -pente / cos(cap).</summary>
        public float BaseSlope(float z) => z <= 0f ? -Gradient(0f) : BaseRate(Wrap(z, out _));

        /// <summary>Longueur parcourue sur l'axe par mètre selon Z : 1 / cos(cap).</summary>
        public float ArcRate(float z) => z <= 0f ? 1f : Secant(Wrap(z, out _));

        // ------------------------------------------------------------------ Intégrales

        /// <summary>Position latérale de l'axe.</summary>
        public float CenterX(float z)
        {
            if (z <= 0f) return 0f;
            float r = Wrap(z, out int turns);
            return turns * PeriodCenter + Hermite(_center, r, _tan);
        }

        /// <summary>Altitude de l'axe (0 au départ, négative en descendant ; remonte en amont du départ).</summary>
        public float BaseHeight(float z)
        {
            if (z <= 0f) return -Gradient(0f) * z;
            float r = Wrap(z, out int turns);
            return -turns * PeriodDrop + Hermite(_base, r, _baseRate);
        }

        /// <summary>Longueur parcourue sur l'axe depuis le départ (m).</summary>
        public float ArcLength(float z)
        {
            if (z <= 0f) return z;
            float r = Wrap(z, out int turns);
            return turns * PeriodArc + Hermite(_arc, r, _secant);
        }

        /// <summary>Distance selon Z où la longueur parcourue sur l'axe vaut <paramref name="arc"/> (inverse de <see cref="ArcLength"/>).</summary>
        public float ZAtArcLength(float arc)
        {
            if (arc <= 0f) return arc;
            int turns = (int)MathF.Floor(arc / PeriodArc);
            float rest = arc - turns * PeriodArc;
            // Dichotomie dans le tableau, puis Newton sur la cubique (dérivée 1/cos(cap) ≥ 1).
            int lo = 0, hi = _arc.Length - 1;
            while (hi - lo > 1)
            {
                int mid = (lo + hi) >> 1;
                if (_arc[mid] <= rest) lo = mid; else hi = mid;
            }
            float z = MathF.Min(Period, lo * Step + (rest - _arc[lo]) / MathF.Max(1f, Secant(lo * Step)));
            for (int i = 0; i < 4; i++)
            {
                float f = Hermite(_arc, z, _secant) - rest;
                z = SimMath.Clamp(z - f / Secant(z), 0f, Period);
            }
            return turns * Period + z;
        }

        // ------------------------------------------------------------------ Outils

        private float Tan(float r) => MathF.Tan(Key(_keyHeading, r));
        private float Secant(float r) => 1f / MathF.Cos(Key(_keyHeading, r));
        private float BaseRate(float r) => -Key(_keyGradient, r) / MathF.Cos(Key(_keyHeading, r));

        /// <summary>Ramène <paramref name="z"/> dans le premier tour.</summary>
        private float Wrap(float z, out int turns)
        {
            turns = (int)MathF.Floor(z / Period);
            float r = z - turns * Period;
            if (r >= Period) { r -= Period; turns++; }
            if (r < 0f) r = 0f;
            return r;
        }

        private int KeyIndex(float r)
        {
            int lo = 0, hi = _keyZ.Length - 1;
            while (hi - lo > 1)
            {
                int mid = (lo + hi) >> 1;
                if (_keyZ[mid] <= r) lo = mid; else hi = mid;
            }
            return lo;
        }

        /// <summary>Valeur entre deux clés, en douceur (smoothstep : dérivée nulle sur chaque clé).</summary>
        private float Key(float[] values, float r)
        {
            int i = KeyIndex(r);
            if (i >= _keyZ.Length - 1) return values[_keyZ.Length - 1];
            float t = SimMath.Clamp01((r - _keyZ[i]) / (_keyZ[i + 1] - _keyZ[i]));
            t = t * t * (3f - 2f * t);
            return values[i] + (values[i + 1] - values[i]) * t;
        }

        /// <summary>Cubique d'Hermite sur le tableau, avec la dérivée exacte aux nœuds.</summary>
        private float Hermite(float[] table, float r, Func<float, float> derivative)
        {
            int i = (int)(r / Step);
            if (i >= table.Length - 1) i = table.Length - 2;
            float a = i * Step, b = MathF.Min((i + 1) * Step, Period), h = b - a;
            if (h <= 1e-6f) return table[i];
            float t = SimMath.Clamp01((r - a) / h);
            float t2 = t * t, t3 = t2 * t;
            return (2f * t3 - 3f * t2 + 1f) * table[i] + (t3 - 2f * t2 + t) * h * derivative(a)
                   + (-2f * t3 + 3f * t2) * table[i + 1] + (t3 - t2) * h * derivative(b);
        }
    }
}
