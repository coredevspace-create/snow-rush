using System;
using System.Text;

namespace SnowRush.Simulation
{
    /// <summary>Figure réalisée pendant un saut : nom affiché et points gagnés.</summary>
    public struct TrickAward
    {
        /// <summary>Nom affiché, ex. « 540 Indy », « Double Backflip », « Big Air ».</summary>
        public string Name;
        public LandingQuality Quality;
        /// <summary>Points de la figure avant multiplicateurs.</summary>
        public int BasePoints;
        /// <summary>Multiplicateur de combo appliqué à cette figure.</summary>
        public int Combo;
        /// <summary>Points réellement ajoutés au score.</summary>
        public int Points;
        /// <summary>Faux si la réception a fait perdre le combo (réception approximative).</summary>
        public bool ComboKept;
    }

    /// <summary>
    /// Score d'une descente : nomme et note les figures à chaque réception, gère le combo (x1 → x10),
    /// les pièces et les bonus. Logique pure (sans Unity), testée hors moteur.
    ///
    /// Règles :
    /// - une figure réussie (réception Parfaite ou Bonne) rapporte ses points × qualité × combo, puis le combo augmente ;
    /// - une réception approximative rapporte la moitié des points, sans combo, et le combo retombe à x1 ;
    /// - une chute fait perdre le combo et la figure en cours ;
    /// - le combo expire après <see cref="ComboWindow"/> secondes passées au sol sans nouvelle figure.
    /// </summary>
    public sealed class ScoreTracker
    {
        public const int MaxCombo = 10;
        public const int CoinValue = 10;

        /// <summary>Temps au sol (s) pour enchaîner une nouvelle figure avant de perdre le combo.</summary>
        public float ComboWindow { get; set; } = 7f;

        public int Score { get; private set; }
        public int Combo { get; private set; } = 1;
        public float ComboTimeLeft { get; private set; }
        public int Coins { get; private set; }
        public int TrickCount { get; private set; }
        public int CrashCount { get; private set; }
        public int BestTrickPoints { get; private set; }
        public string BestTrickName { get; private set; } = "";
        /// <summary>Plus haut multiplicateur de combo atteint pendant la descente (x1 → x10).</summary>
        public int PeakCombo { get; private set; } = 1;
        /// <summary>Plus grande rotation (degrés) d'une figure réussie.</summary>
        public int BestSpin { get; private set; }
        /// <summary>Plus grand nombre de flips d'une figure réussie.</summary>
        public int BestFlips { get; private set; }
        public int Backflips { get; private set; }
        public int Frontflips { get; private set; }

        public void Reset()
        {
            Score = 0;
            Combo = 1;
            PeakCombo = 1;
            ComboTimeLeft = 0f;
            Coins = TrickCount = CrashCount = BestTrickPoints = 0;
            BestSpin = BestFlips = Backflips = Frontflips = 0;
            BestTrickName = "";
        }

        /// <summary>
        /// Note une réception. Renvoie null si le saut ne compte pas comme une figure (petit saut) ou si c'est une
        /// chute (gérée par <see cref="OnCrash"/>).
        /// </summary>
        public TrickAward? OnLanding(in LandingResult landing, bool tookOffSwitch)
        {
            if (landing.IsSmallHop || landing.Quality == LandingQuality.Crash) return null;

            int basePoints = BasePoints(landing, tookOffSwitch);
            bool sloppy = landing.Quality == LandingQuality.Sloppy;
            int combo = sloppy ? 1 : Combo;
            int points = (int)MathF.Round(basePoints * QualityMultiplier(landing.Quality) * combo);

            Score += points;
            TrickCount++;
            BestSpin = Math.Max(BestSpin, Math.Abs(landing.SpinDegrees));
            BestFlips = Math.Max(BestFlips, Math.Abs(landing.Flips));
            if (landing.Flips > 0) Backflips += landing.Flips;
            else Frontflips -= landing.Flips;
            string name = NameTrick(landing, tookOffSwitch);
            if (points > BestTrickPoints)
            {
                BestTrickPoints = points;
                BestTrickName = name;
            }

            if (sloppy)
            {
                Combo = 1;
                ComboTimeLeft = 0f;
            }
            else
            {
                Combo = Math.Min(MaxCombo, Combo + 1);
                PeakCombo = Math.Max(PeakCombo, Combo);
                ComboTimeLeft = ComboWindow;
            }

            return new TrickAward
            {
                Name = name,
                Quality = landing.Quality,
                BasePoints = basePoints,
                Combo = combo,
                Points = points,
                ComboKept = !sloppy,
            };
        }

        /// <summary>Chute : le combo est perdu.</summary>
        public void OnCrash()
        {
            CrashCount++;
            Combo = 1;
            ComboTimeLeft = 0f;
        }

        /// <summary>Pièce ramassée.</summary>
        public void OnCoin()
        {
            Coins++;
            Score += CoinValue;
        }

        /// <summary>Ajoute un bonus (ex. temps d'arrivée) ; renvoie les points ajoutés.</summary>
        public int AddBonus(int points)
        {
            points = Math.Max(0, points);
            Score += points;
            return points;
        }

        /// <summary>Le temps du combo ne s'écoule qu'au sol : un long vol ne le fait pas perdre.</summary>
        public void Tick(float dt, bool grounded)
        {
            if (Combo <= 1 || !grounded) return;
            ComboTimeLeft -= dt;
            if (ComboTimeLeft > 0f) return;
            Combo = 1;
            ComboTimeLeft = 0f;
        }

        public static float QualityMultiplier(LandingQuality quality)
        {
            switch (quality)
            {
                case LandingQuality.Perfect: return 1.5f;
                case LandingQuality.Good: return 1f;
                case LandingQuality.Sloppy: return 0.5f;
                default: return 0f;
            }
        }

        /// <summary>
        /// Points d'une figure avant multiplicateurs : temps de vol, spins et flips (progressifs : les rotations
        /// multiples valent plus que la somme des simples), grab (tenu plus longtemps = plus de points), switch +20 %.
        /// </summary>
        public static int BasePoints(in LandingResult landing, bool tookOffSwitch)
        {
            float points = 50f * MathF.Max(0f, landing.AirTime);

            int halfTurns = Math.Abs(landing.SpinDegrees) / 180;
            if (halfTurns > 0) points += 100f * halfTurns * (1f + 0.25f * (halfTurns - 1));

            int flips = Math.Abs(landing.Flips);
            if (flips > 0) points += 400f * flips * (1f + 0.5f * (flips - 1));

            if (landing.GrabCount > 0)
                points += Math.Min(landing.GrabCount, 2) * 150f + 150f * MathF.Min(landing.GrabTime, 2f);

            if (halfTurns == 0 && flips == 0 && landing.GrabCount == 0 && landing.AirTime >= BigAirTime)
                points += 100f;

            if (tookOffSwitch) points *= 1.2f;
            return (int)MathF.Round(points);
        }

        /// <summary>Temps de vol (s) à partir duquel un saut sans figure devient un « Big Air ».</summary>
        public const float BigAirTime = 1.6f;

        /// <summary>Nom affiché : [Switch] [spin] [flip] [grab], ou « Air » / « Big Air » pour un saut simple.</summary>
        public static string NameTrick(in LandingResult landing, bool tookOffSwitch)
        {
            var sb = new StringBuilder();
            void Add(string part)
            {
                if (sb.Length > 0) sb.Append(' ');
                sb.Append(part);
            }

            int spin = Math.Abs(landing.SpinDegrees);
            int flips = Math.Abs(landing.Flips);
            if (tookOffSwitch) Add("Switch");
            if (spin > 0) Add(spin.ToString());
            if (flips > 0)
            {
                string flipName = landing.Flips > 0 ? "Backflip" : "Frontflip";
                Add(flips == 1 ? flipName : (flips == 2 ? "Double " : flips == 3 ? "Triple " : flips + "x ") + flipName);
            }
            if (landing.GrabCount > 0) Add(GrabName(landing.Grab));
            if (spin == 0 && flips == 0 && landing.GrabCount == 0) Add(landing.AirTime >= BigAirTime ? "Big Air" : "Air");
            return sb.ToString();
        }

        /// <summary>Nom d'un grab tel qu'affiché dans le nom de la figure.</summary>
        public static string GrabName(GrabKind grab)
        {
            switch (grab)
            {
                case GrabKind.Mute: return "Mute";
                case GrabKind.Method: return "Method";
                case GrabKind.Nose: return "Nose Grab";
                case GrabKind.Tail: return "Tail Grab";
                default: return "Indy";
            }
        }
    }
}
