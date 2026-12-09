using System;

namespace SnowRush.Simulation
{
    /// <summary>Un palier de la route des sommets : le nombre de flocons à atteindre et sa récompense.</summary>
    public readonly struct RoadStep
    {
        public readonly int Flakes;
        public readonly Reward Reward;

        public RoadStep(int flakes, Reward reward)
        {
            Flakes = flakes;
            Reward = reward;
        }
    }

    /// <summary>
    /// Route des sommets : chaque partie rapporte des <b>flocons</b> (points de progression qui ne se perdent jamais),
    /// et la route aligne 30 paliers dont les récompenses sont toutes visibles d'avance, jusqu'à la planche Gold Rush au
    /// sommet. On voit toujours le prochain palier et la barre qui s'en approche.
    /// Les flocons récompensent la façon de jouer (descente terminée, sans chute, figures, combo, record), pas le temps
    /// passé : aucune partie n'en fait perdre, et il n'y a ni saison ni date limite.
    /// </summary>
    public static class Road
    {
        // Barème des flocons d'une partie (affiché sur la page de la route).
        public const int FinishFlakes = 10;
        public const int CleanFlakes = 5;
        /// <summary>Figures par flocon, et flocons de figures au plus par partie.</summary>
        public const int TricksPerFlake = 2, MaxTrickFlakes = 10;
        public const int ComboFlakes = 3, ComboForFlakes = 5;
        public const int RecordFlakes = 5;
        /// <summary>Sans fin : mètres par flocon, et flocons de distance au plus par partie.</summary>
        public const int MetersPerFlake = 100, MaxDistanceFlakes = 30;

        public static readonly RoadStep[] Steps =
        {
            new RoadStep(25, Reward.Coins(150)),
            new RoadStep(60, Reward.Gems(5)),
            new RoadStep(100, Reward.ItemOf(ShopItemKind.Accessory, "bonnet_neige")),
            new RoadStep(150, Reward.Coins(250)),
            new RoadStep(210, Reward.Chest(Rarity.Rare)),
            new RoadStep(280, Reward.Gems(10)),
            new RoadStep(360, Reward.ItemOf(ShopItemKind.Board, "smiley")),
            new RoadStep(450, Reward.Coins(400)),
            new RoadStep(550, Reward.ItemOf(ShopItemKind.Accessory, "sac_kaki")),
            new RoadStep(660, Reward.Chest(Rarity.Epique)),
            new RoadStep(780, Reward.Gems(15)),
            new RoadStep(910, Reward.Coins(600)),
            new RoadStep(1050, Reward.ItemOf(ShopItemKind.Accessory, "bonnet_glacier")),
            new RoadStep(1200, Reward.Chest(Rarity.Rare)),
            new RoadStep(1360, Reward.ItemOf(ShopItemKind.Rider, "glacier")),
            new RoadStep(1530, Reward.Gems(20)),
            new RoadStep(1710, Reward.Coins(800)),
            new RoadStep(1900, Reward.ItemOf(ShopItemKind.Board, "toxic")),
            new RoadStep(2100, Reward.Chest(Rarity.Epique)),
            new RoadStep(2310, Reward.Gems(25)),
            new RoadStep(2530, Reward.Coins(1000)),
            new RoadStep(2760, Reward.ItemOf(ShopItemKind.Accessory, "sac_glacier")),
            new RoadStep(3000, Reward.Chest(Rarity.Epique)),
            new RoadStep(3250, Reward.Gems(30)),
            new RoadStep(3510, Reward.ItemOf(ShopItemKind.Rider, "braise")),
            new RoadStep(3780, Reward.Coins(1500)),
            new RoadStep(4060, Reward.Chest(Rarity.Epique)),
            new RoadStep(4350, Reward.Gems(40)),
            new RoadStep(4650, Reward.Coins(2000)),
            new RoadStep(5000, Reward.ItemOf(ShopItemKind.Board, "gold_rush")),
        };

        /// <summary>
        /// Flocons gagnés par une partie : 10 pour une descente terminée (+5 sans chute) ; en Sans fin, 1 par 100 m
        /// (30 au plus) ; 1 pour 2 figures (10 au plus) ; 3 pour un combo x5 ; 5 pour un nouveau record.
        /// </summary>
        public static int FlakesFor(in RunReport run, bool newRecord)
        {
            int flakes = 0;
            if (run.Mode == GameMode.Endless)
                flakes += Math.Min(MaxDistanceFlakes, (int)(Math.Max(0f, run.Distance) / MetersPerFlake));
            else if (run.Finished)
                flakes += FinishFlakes + (run.Crashes == 0 ? CleanFlakes : 0);
            flakes += Math.Min(MaxTrickFlakes, Math.Max(0, run.Tricks) / TricksPerFlake);
            if (run.MaxCombo >= ComboForFlakes) flakes += ComboFlakes;
            if (newRecord) flakes += RecordFlakes;
            return flakes;
        }

        /// <summary>Paliers atteints (récupérés ou non).</summary>
        public static int Reached(PlayerProfile profile) => ReachedWith(profile.Flakes);

        /// <summary>Paliers atteints avec <paramref name="flakes"/> flocons (pour voir ce qu'une partie a débloqué).</summary>
        public static int ReachedWith(int flakes)
        {
            int n = 0;
            while (n < Steps.Length && flakes >= Steps[n].Flakes) n++;
            return n;
        }

        /// <summary>Paliers atteints dont la récompense attend (pastille rouge).</summary>
        public static int ToClaim(PlayerProfile profile) => Math.Max(0, Reached(profile) - profile.RoadClaimed);

        /// <summary>Le palier suivant à atteindre, -1 si le sommet est atteint.</summary>
        public static int NextIndex(PlayerProfile profile)
        {
            int reached = Reached(profile);
            return reached < Steps.Length ? reached : -1;
        }

        /// <summary>Flocons du palier précédent (0 au départ) : début de la barre vers le palier <paramref name="index"/>.</summary>
        public static int StartOf(int index) => index <= 0 ? 0 : Steps[Math.Min(index, Steps.Length) - 1].Flakes;

        /// <summary>Avancée vers le prochain palier, de 0 à 1 (1 au sommet).</summary>
        public static float ProgressToNext(PlayerProfile profile)
        {
            int next = NextIndex(profile);
            if (next < 0) return 1f;
            int from = StartOf(next), to = Steps[next].Flakes;
            return Math.Clamp((profile.Flakes - from) / (float)Math.Max(1, to - from), 0f, 1f);
        }

        /// <summary>
        /// Récupère la récompense du premier palier atteint pas encore récupéré (les paliers se récupèrent dans l'ordre).
        /// Null s'il n'y en a pas. Un coffre est rangé avec son contenu, un objet déjà possédé devient de la monnaie.
        /// </summary>
        public static RewardGrant ClaimNext(PlayerProfile profile)
        {
            int index = profile.RoadClaimed;
            if (index < 0 || index >= Steps.Length || profile.Flakes < Steps[index].Flakes) return null;
            profile.RoadClaimed = index + 1;
            return Rewards.Grant(profile, Steps[index].Reward, "Route des sommets, palier " + (index + 1));
        }
    }
}
