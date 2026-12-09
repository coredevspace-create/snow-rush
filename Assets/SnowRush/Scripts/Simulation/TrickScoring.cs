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
    /// les pièces, les points de distance et les bonus. Logique pure (sans Unity), testée hors moteur.
    ///
    /// Règles :
    /// - une figure réussie (réception Parfaite ou Bonne) rapporte ses points × qualité × combo, puis le combo monte
    ///   d'un cran sur l'échelle (<see cref="ComboLadder"/> : x1, x2, x3… x10 en Descente ; x1, x2, x3, x5, x10 en Sans fin) ;
    /// - une réception approximative rapporte la moitié des points, sans combo, et le combo retombe à x1 ;
    /// - une chute fait perdre le combo et la figure en cours ;
    /// - le combo expire après <see cref="ComboWindow"/> secondes passées au sol sans nouvelle figure ;
    /// - mode Sans fin : chaque mètre parcouru rapporte 1 point × combo (<see cref="OnDistance"/>) ;
    /// - tous les points sont multipliés par le multiplicateur permanent du joueur (<see cref="ScoreMultiplier"/>, missions).
    /// </summary>
    public sealed class ScoreTracker
    {
        public const int MaxCombo = 10;
        public const int CoinValue = 10;

        /// <summary>Échelle du mode Descente : le combo monte d'un point à chaque figure, jusqu'à x10.</summary>
        public static readonly int[] DescenteLadder = { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 };
        /// <summary>Échelle du mode Sans fin : x1, x2, x3, x5 puis x10.</summary>
        public static readonly int[] EndlessLadder = { 1, 2, 3, 5, 10 };

        private int[] _ladder = DescenteLadder;
        private int _step;
        private float _distanceCarry;
        /// <summary>Multiplicateur permanent en dixièmes (10 = x1) : calculs exacts, sans dérive des nombres à virgule.</summary>
        private int _tenths = 10;
        /// <summary>Dixièmes de point pas encore comptés (distance, pièces et bonus multipliés).</summary>
        private int _carryTenths;

        /// <summary>
        /// Multiplicateur de score permanent du joueur (missions), au dixième près, appliqué à tous les points : figures,
        /// distance, pièces et bonus. Il n'est pas remis à zéro par <see cref="Reset"/>. Entre x1 et x10.
        /// </summary>
        public float ScoreMultiplier
        {
            get => _tenths / 10f;
            set => _tenths = float.IsNaN(value) ? 10 : Math.Clamp((int)MathF.Round(value * 10f), 10, 100);
        }

        /// <summary>Temps au sol (s) pour enchaîner une nouvelle figure avant de perdre le combo.</summary>
        public float ComboWindow { get; set; } = 7f;

        /// <summary>
        /// Crans du multiplicateur de combo, du plus petit (x1) au plus grand. Changer d'échelle remet le combo à x1.
        /// </summary>
        public int[] ComboLadder
        {
            get => _ladder;
            set
            {
                _ladder = value != null && value.Length > 0 ? value : DescenteLadder;
                _step = 0;
                ComboTimeLeft = 0f;
                PeakCombo = Math.Max(1, _ladder[0]);
            }
        }

        public int Score { get; private set; }
        /// <summary>Multiplicateur de combo actuel (un cran de <see cref="ComboLadder"/>).</summary>
        public int Combo => _ladder[_step];
        /// <summary>Multiplicateur du cran suivant (le même au sommet de l'échelle).</summary>
        public int NextCombo => _ladder[Math.Min(_ladder.Length - 1, _step + 1)];
        /// <summary>Points rapportés par la distance (mode Sans fin).</summary>
        public int DistancePoints { get; private set; }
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
            _step = 0;
            PeakCombo = Combo;
            ComboTimeLeft = 0f;
            DistancePoints = 0;
            _distanceCarry = 0f;
            _carryTenths = 0;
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
            float multiplier = _tenths == 10 ? 1f : _tenths / 10f;
            int points = (int)MathF.Round(basePoints * QualityMultiplier(landing.Quality) * combo * multiplier);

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
                _step = 0;
                ComboTimeLeft = 0f;
            }
            else
            {
                _step = Math.Min(_ladder.Length - 1, _step + 1);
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
            _step = 0;
            ComboTimeLeft = 0f;
        }

        /// <summary>
        /// Distance parcourue (mode Sans fin) : 1 point par mètre, multiplié par le combo en cours. Les fractions de mètre
        /// sont gardées pour l'appel suivant ; une distance négative (recul, réapparition) ne compte pas.
        /// Renvoie les points ajoutés.
        /// </summary>
        public int OnDistance(float meters)
        {
            if (!(meters > 0f)) return 0;
            _distanceCarry += meters;
            int whole = (int)_distanceCarry;
            if (whole <= 0) return 0;
            _distanceCarry -= whole;
            int points = Multiply(whole * Combo);
            DistancePoints += points;
            Score += points;
            return points;
        }

        /// <summary>Pièce ramassée.</summary>
        public void OnCoin()
        {
            Coins++;
            Score += Multiply(CoinValue);
        }

        /// <summary>Ajoute un bonus (ex. temps d'arrivée) ; renvoie les points ajoutés.</summary>
        public int AddBonus(int points)
        {
            points = Multiply(Math.Max(0, points));
            Score += points;
            return points;
        }

        /// <summary>Points × multiplicateur permanent ; les fractions sont gardées pour les points suivants.</summary>
        private int Multiply(int points)
        {
            if (_tenths == 10) return points;
            int total = points * _tenths + _carryTenths;
            _carryTenths = total % 10;
            return total / 10;
        }

        /// <summary>Le temps du combo ne s'écoule qu'au sol : un long vol ne le fait pas perdre.</summary>
        public void Tick(float dt, bool grounded)
        {
            if (_step == 0 || !grounded) return;
            ComboTimeLeft -= dt;
            if (ComboTimeLeft > 0f) return;
            _step = 0;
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
