using System;
using System.Collections.Generic;

namespace SnowRush.Simulation
{
    /// <summary>Ce que mesure une mission.</summary>
    public enum MissionGoal
    {
        /// <summary>Pièces ramassées (cumul).</summary>
        Coins,
        /// <summary>Figures réussies (cumul).</summary>
        Tricks,
        /// <summary>Backflips réussis (cumul).</summary>
        Backflips,
        /// <summary>Frontflips réussis (cumul).</summary>
        Frontflips,
        /// <summary>Combo atteint en une partie.</summary>
        Combo,
        /// <summary>Score d'une partie.</summary>
        RunScore,
        /// <summary>Descentes terminées (cumul).</summary>
        Descents,
        /// <summary>Descentes terminées sans chute (cumul).</summary>
        CleanDescents,
        /// <summary>Distance d'une partie Sans fin (m).</summary>
        EndlessDistance,
        /// <summary>Distance parcourue (cumul, m).</summary>
        Distance,
        /// <summary>Vitesse atteinte (km/h).</summary>
        Speed,
        /// <summary>Rotation d'une figure réussie (degrés).</summary>
        Spin,
    }

    /// <summary>Un modèle de mission : ce qu'elle mesure, son texte, ses objectifs du jour (facile, moyen, difficile) et de la semaine.</summary>
    public sealed class MissionTemplate
    {
        public string Id;
        public MissionGoal Goal;
        /// <summary>Vrai : les parties s'additionnent. Faux : il faut le faire en une seule partie.</summary>
        public bool Cumulative;
        /// <summary>Texte, {0} étant l'objectif : « Ramasse {0} pièces ».</summary>
        public string Text;
        /// <summary>Texte quand l'objectif vaut 1 (« Termine une descente sans chute »), sinon <see cref="Text"/>.</summary>
        public string TextOne;
        /// <summary>Objectifs du jour : facile, moyen, difficile.</summary>
        public int[] Daily;
        /// <summary>Objectif de la semaine (0 : jamais en mission de la semaine).</summary>
        public int Weekly;
        /// <summary>Icône (Resources/UI/Icons).</summary>
        public string Icon;
    }

    /// <summary>Une mission en cours, gardée dans le profil.</summary>
    [Serializable]
    public sealed class MissionState
    {
        /// <summary><see cref="MissionTemplate.Id"/>.</summary>
        public string Template = "";
        public int Target;
        public int Progress;
        /// <summary>Mission de la semaine (sinon du jour).</summary>
        public bool Weekly;
        /// <summary>Difficulté d'une mission du jour (0 facile, 1 moyenne, 2 difficile).</summary>
        public int Tier;
        /// <summary>Jour (mission du jour) ou semaine (mission de la semaine) auquel elle appartient.</summary>
        public int Period;
        /// <summary>Récompense déjà récupérée.</summary>
        public bool Claimed;

        public bool Done => Progress >= Target;

        public MissionTemplate Def => Missions.Find(Template);

        // Texte gardé (l'interface le lit à chaque image) ; refait si la mission change. Pas sauvegardé (champs privés).
        [NonSerialized] private string _text;
        [NonSerialized] private string _textTemplate;
        [NonSerialized] private int _textTarget;

        /// <summary>Texte de la mission (« Ramasse 120 pièces »).</summary>
        public string Text
        {
            get
            {
                if (_text != null && _textTarget == Target && _textTemplate == Template) return _text;
                var def = Def;
                if (def == null) return "";
                _textTemplate = Template;
                _textTarget = Target;
                return _text = Target == 1 && def.TextOne != null
                    ? def.TextOne
                    : string.Format(def.Text, Missions.FormatTarget(def.Goal, Target));
            }
        }
    }

    /// <summary>
    /// Missions : 3 du jour (facile, moyenne, difficile) et 3 de la semaine, tirées d'après la date. Elles avancent toutes
    /// seules pendant les parties. Chaque mission terminée, une fois récupérée, donne des pièces et monte le
    /// <b>multiplicateur de score permanent</b> de 0,1 (jusqu'à x3) : il ne baisse jamais.
    /// Garde-fous : les nouvelles missions remplacent simplement les anciennes (rien de perdu : une mission terminée
    /// reste à récupérer), aucun compte à rebours, et aucune mission ne demande de « jouer N parties ».
    /// </summary>
    public static class Missions
    {
        public const int DailyCount = 3;
        public const int WeeklyCount = 3;
        /// <summary>Nombre de crans du multiplicateur (x1 → x3).</summary>
        public const int MaxSteps = 20;

        /// <summary>Pièces d'une mission du jour selon sa difficulté.</summary>
        public static readonly int[] DailyCoins = { 60, 90, 120 };
        public const int WeeklyCoins = 300;
        public const int WeeklyGems = 5;

        public static readonly MissionTemplate[] All =
        {
            new MissionTemplate { Id = "coins", Goal = MissionGoal.Coins, Cumulative = true, Text = "Ramasse {0} pièces", Daily = new[] { 50, 100, 160 }, Weekly = 700, Icon = "coin" },
            new MissionTemplate { Id = "tricks", Goal = MissionGoal.Tricks, Cumulative = true, Text = "Réussis {0} figures", Daily = new[] { 6, 12, 20 }, Weekly = 80, Icon = "star" },
            new MissionTemplate { Id = "backflips", Goal = MissionGoal.Backflips, Cumulative = true, Text = "Réussis {0} backflips", TextOne = "Réussis un backflip", Daily = new[] { 1, 3, 5 }, Weekly = 15, Icon = "replay" },
            new MissionTemplate { Id = "frontflips", Goal = MissionGoal.Frontflips, Cumulative = true, Text = "Réussis {0} frontflips", TextOne = "Réussis un frontflip", Daily = new[] { 1, 2, 4 }, Weekly = 0, Icon = "replay" },
            new MissionTemplate { Id = "combo", Goal = MissionGoal.Combo, Cumulative = false, Text = "Atteins un combo x{0}", Daily = new[] { 3, 5, 7 }, Weekly = 8, Icon = "fire" },
            new MissionTemplate { Id = "score", Goal = MissionGoal.RunScore, Cumulative = false, Text = "Marque {0} points en une partie", Daily = new[] { 4000, 9000, 15000 }, Weekly = 25000, Icon = "trophy" },
            new MissionTemplate { Id = "descents", Goal = MissionGoal.Descents, Cumulative = true, Text = "Termine {0} descentes", TextOne = "Termine une descente", Daily = new[] { 1, 2, 3 }, Weekly = 8, Icon = "finish" },
            new MissionTemplate { Id = "clean", Goal = MissionGoal.CleanDescents, Cumulative = true, Text = "Termine {0} descentes sans chute", TextOne = "Termine une descente sans chute", Daily = new[] { 1, 1, 2 }, Weekly = 4, Icon = "check_circle" },
            new MissionTemplate { Id = "endless", Goal = MissionGoal.EndlessDistance, Cumulative = false, Text = "Parcours {0} d'une traite en Sans fin", Daily = new[] { 300, 700, 1200 }, Weekly = 2500, Icon = "all_inclusive" },
            new MissionTemplate { Id = "distance", Goal = MissionGoal.Distance, Cumulative = true, Text = "Parcours {0} au total", Daily = new[] { 1000, 2000, 3500 }, Weekly = 12000, Icon = "place" },
            new MissionTemplate { Id = "speed", Goal = MissionGoal.Speed, Cumulative = false, Text = "Atteins {0} km/h", Daily = new[] { 50, 65, 78 }, Weekly = 0, Icon = "speed" },
            new MissionTemplate { Id = "spin", Goal = MissionGoal.Spin, Cumulative = false, Text = "Réussis une rotation de {0}°", Daily = new[] { 360, 540, 720 }, Weekly = 900, Icon = "restart" },
        };

        public static MissionTemplate Find(string id)
        {
            foreach (var t in All)
                if (t.Id == id) return t;
            return null;
        }

        /// <summary>Objectif écrit pour le texte : distances en m ou km, nombres groupés par milliers.</summary>
        public static string FormatTarget(MissionGoal goal, int target)
        {
            if (goal == MissionGoal.Distance || goal == MissionGoal.EndlessDistance)
                return target >= 1000 ? (target / 1000f).ToString(target % 1000 == 0 ? "0" : "0.0", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',') + " km"
                                      : target + " m";
            return GroupThousands(target);
        }

        private static string GroupThousands(int n)
        {
            string digits = Math.Abs(n).ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (digits.Length <= 3) return n < 0 ? "-" + digits : digits;
            var sb = new System.Text.StringBuilder();
            int head = digits.Length % 3;
            if (head > 0) sb.Append(digits, 0, head);
            for (int i = head; i < digits.Length; i += 3)
            {
                if (sb.Length > 0) sb.Append(' '); // même séparateur que les nombres de l'interface
                sb.Append(digits, i, 3);
            }
            return (n < 0 ? "-" : "") + sb;
        }

        /// <summary>Semaine (du lundi au dimanche) d'un jour <see cref="DailyShop.DayNumber"/> (le 1er janvier 2026 était un jeudi).</summary>
        public static int WeekOf(int day) => (int)Math.Floor((day - 4) / 7.0);

        /// <summary>Multiplicateur de score d'un profil (x1 au départ, +0,1 par mission récupérée, x3 au plus).</summary>
        public static float Multiplier(int steps) => (10 + Math.Clamp(steps, 0, MaxSteps)) / 10f;

        /// <summary>
        /// Tire les missions du jour et de la semaine si elles manquent. Les anciennes partent, sauf celles terminées et
        /// pas encore récupérées (la récompense n'est jamais perdue). Vrai si le profil a changé (à sauvegarder).
        /// Appelé à chaque image du menu : sans rien à renouveler, rien n'est alloué.
        /// </summary>
        public static bool Refresh(PlayerProfile profile, int today)
        {
            int week = WeekOf(today);
            bool hasDaily = false, hasWeekly = false;
            foreach (var m in profile.ActiveMissions)
            {
                if (m.Weekly) hasWeekly |= m.Period == week;
                else hasDaily |= m.Period == today;
            }
            if (hasDaily && hasWeekly) return false;
            Renew(profile, today, week, hasDaily, hasWeekly);
            return true;
        }

        /// <summary>
        /// Remplace les missions périmées. À part de <see cref="Refresh"/> : la fonction anonyme garde des paramètres, et
        /// l'objet qui les porte est créé dès l'entrée de la méthode qui la contient, même quand elle ne sert pas.
        /// </summary>
        private static void Renew(PlayerProfile profile, int today, int week, bool hasDaily, bool hasWeekly)
        {
            profile.ActiveMissions.RemoveAll(m => (m.Weekly ? !hasWeekly && m.Period != week : !hasDaily && m.Period != today)
                                            && !(m.Done && !m.Claimed));
            if (!hasDaily) Draw(profile, today, false);
            if (!hasWeekly) Draw(profile, week, true);
        }

        /// <summary>Tire les missions d'une période : modèles tous différents, dans un ordre propre à la période.</summary>
        private static void Draw(PlayerProfile profile, int period, bool weekly)
        {
            var pool = new List<MissionTemplate>();
            foreach (var t in All)
                if (!weekly || t.Weekly > 0) pool.Add(t);
            int salt = weekly ? 0x3EE7 : 0xDA1;
            pool.Sort((a, b) =>
            {
                int c = Rewards.Hash(period * 31 + salt, Key(a.Id)).CompareTo(Rewards.Hash(period * 31 + salt, Key(b.Id)));
                return c != 0 ? c : string.CompareOrdinal(a.Id, b.Id);
            });
            int count = weekly ? WeeklyCount : DailyCount;
            for (int i = 0; i < count && i < pool.Count; i++)
            {
                var t = pool[i];
                profile.ActiveMissions.Add(new MissionState
                {
                    Template = t.Id,
                    Target = weekly ? t.Weekly : t.Daily[Math.Min(i, t.Daily.Length - 1)],
                    Weekly = weekly,
                    Tier = weekly ? 2 : i,
                    Period = period,
                });
            }
        }

        private static int Key(string id)
        {
            unchecked
            {
                int h = 17;
                foreach (char c in id) h = h * 31 + c;
                return h;
            }
        }

        /// <summary>
        /// Fait avancer les missions en cours avec une partie. Les missions qui viennent d'être terminées sont ajoutées
        /// à <paramref name="completed"/> (affichées sur l'écran de fin).
        /// </summary>
        public static void Track(PlayerProfile profile, in RunReport run, List<MissionState> completed)
        {
            foreach (var m in profile.ActiveMissions)
            {
                if (m.Claimed || m.Done) continue;
                var def = m.Def;
                if (def == null) continue;
                int value = ValueOf(def.Goal, run);
                if (value <= 0) continue;
                m.Progress = def.Cumulative ? Math.Min(m.Target, m.Progress + value) : Math.Max(m.Progress, Math.Min(m.Target, value));
                if (m.Done) completed?.Add(m);
            }
        }

        /// <summary>Ce qu'une partie apporte à une mission.</summary>
        public static int ValueOf(MissionGoal goal, in RunReport run)
        {
            bool descente = run.Mode == GameMode.Descente;
            switch (goal)
            {
                case MissionGoal.Coins: return run.Coins;
                case MissionGoal.Tricks: return run.Tricks;
                case MissionGoal.Backflips: return run.Backflips;
                case MissionGoal.Frontflips: return run.Frontflips;
                case MissionGoal.Combo: return run.MaxCombo > 1 ? run.MaxCombo : 0;
                case MissionGoal.RunScore: return run.Score;
                case MissionGoal.Descents: return descente && run.Finished ? 1 : 0;
                case MissionGoal.CleanDescents: return descente && run.Finished && run.Crashes == 0 ? 1 : 0;
                case MissionGoal.EndlessDistance: return descente ? 0 : (int)run.Distance;
                case MissionGoal.Distance: return (int)Math.Max(0f, run.Distance);
                case MissionGoal.Speed: return (int)run.MaxSpeedKmh;
                case MissionGoal.Spin: return Math.Abs(run.BestSpin);
                default: return 0;
            }
        }

        /// <summary>Pièces et gemmes d'une mission.</summary>
        public static void RewardOf(MissionState m, out int coins, out int gems)
        {
            coins = m.Weekly ? WeeklyCoins : DailyCoins[Math.Clamp(m.Tier, 0, DailyCoins.Length - 1)];
            gems = m.Weekly ? WeeklyGems : 0;
        }

        /// <summary>Missions terminées dont la récompense attend (pastille rouge).</summary>
        public static int ToClaim(PlayerProfile profile)
        {
            int n = 0;
            foreach (var m in profile.ActiveMissions)
                if (m.Done && !m.Claimed) n++;
            return n;
        }

        /// <summary>
        /// Récupère d'un coup plusieurs missions terminées (celles des jours passés) : une seule récompense qui additionne
        /// tout, multiplicateur compris. Null si aucune n'était à récupérer.
        /// </summary>
        public static RewardGrant ClaimAll(PlayerProfile profile, IReadOnlyList<MissionState> missions)
        {
            RewardGrant total = null;
            foreach (var m in missions)
            {
                var grant = Claim(profile, m);
                if (grant == null) continue;
                if (total == null) total = grant;
                else
                {
                    total.Coins += grant.Coins;
                    total.Gems += grant.Gems;
                    total.MultiplierTo = grant.MultiplierTo;
                }
            }
            return total;
        }

        /// <summary>
        /// Récupère la récompense d'une mission terminée : pièces (et gemmes pour celles de la semaine), multiplicateur
        /// +0,1. Null si elle n'est pas terminée ou déjà récupérée.
        /// </summary>
        public static RewardGrant Claim(PlayerProfile profile, MissionState mission)
        {
            if (mission == null || !mission.Done || mission.Claimed || !profile.ActiveMissions.Contains(mission)) return null;
            mission.Claimed = true;
            RewardOf(mission, out int coins, out int gems);
            profile.Coins += coins;
            profile.Gems += gems;
            var grant = new RewardGrant { Coins = coins, Gems = gems, MultiplierFrom = profile.ScoreMultiplier };
            if (profile.MultiplierSteps < MaxSteps) profile.MultiplierSteps++;
            grant.MultiplierTo = profile.ScoreMultiplier;
            profile.MissionsClaimed++;
            return grant;
        }
    }
}
