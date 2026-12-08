using System;
using System.Collections.Generic;

namespace SnowRush.Simulation
{
    /// <summary>Rareté d'un objet de personnalisation.</summary>
    public enum Rarity
    {
        Commune = 0,
        Rare = 1,
        Epique = 2,
        Legendaire = 3,
    }

    /// <summary>Une planche de la collection (design, prix, condition de déblocage).</summary>
    public sealed class BoardDef
    {
        public string Id;
        public string Name;
        public Rarity Rarity;
        public string Description;
        /// <summary>Prix en pièces (gagnées en jeu). 0 si payée en gemmes ou offerte.</summary>
        public int PriceCoins;
        /// <summary>Prix en gemmes (gagnées avec les niveaux et les succès).</summary>
        public int PriceGems;
        /// <summary>Niveau minimal pour l'acheter.</summary>
        public int UnlockLevel = 1;
    }

    /// <summary>Catalogue des planches. Les designs sont dans Resources/UI/Boards (board_*, boardtex_*).</summary>
    public static class BoardCatalog
    {
        public const string DefaultBoard = "mountain_vibes";

        public static readonly BoardDef[] All =
        {
            new BoardDef { Id = "mountain_vibes", Name = "Mountain Vibes", Rarity = Rarity.Rare, Description = "Un snowboard classique au design intemporel." },
            new BoardDef { Id = "crossbones", Name = "Croix noires", Rarity = Rarity.Commune, Description = "Sobre et efficace, en noir et blanc.", PriceCoins = 600 },
            new BoardDef { Id = "smiley", Name = "Smile", Rarity = Rarity.Commune, Description = "Toujours de bonne humeur, même après une chute.", PriceCoins = 700 },
            new BoardDef { Id = "forest", Name = "Forêt", Rarity = Rarity.Commune, Description = "Pour ceux qui préfèrent les sous-bois.", PriceCoins = 900 },
            new BoardDef { Id = "toxic", Name = "Toxique", Rarity = Rarity.Rare, Description = "Impossible de passer inaperçu.", PriceCoins = 1800, UnlockLevel = 2 },
            new BoardDef { Id = "aurora", Name = "Aurore", Rarity = Rarity.Rare, Description = "Les couleurs du ciel au lever du jour.", PriceCoins = 2400, UnlockLevel = 3 },
            new BoardDef { Id = "glacier", Name = "Glacier", Rarity = Rarity.Rare, Description = "Fraîcheur garantie, même en plein soleil.", PriceCoins = 3000, UnlockLevel = 4 },
            new BoardDef { Id = "lightning", Name = "Éclair", Rarity = Rarity.Epique, Description = "Électrique, du nez jusqu'au talon.", PriceGems = 60, UnlockLevel = 3 },
            new BoardDef { Id = "midnight", Name = "Minuit", Rarity = Rarity.Epique, Description = "Pour les descentes au clair de lune.", PriceGems = 80, UnlockLevel = 5 },
            new BoardDef { Id = "royal", Name = "Royal", Rarity = Rarity.Epique, Description = "Digne d'un champion.", PriceGems = 100, UnlockLevel = 6 },
            new BoardDef { Id = "gold_rush", Name = "Gold Rush", Rarity = Rarity.Legendaire, Description = "Réservée aux riders confirmés.", PriceGems = 150, UnlockLevel = 10 },
        };

        public static BoardDef Get(string id)
        {
            foreach (var b in All)
                if (b.Id == id) return b;
            return All[0];
        }

        public static string RarityName(Rarity r) => r switch
        {
            Rarity.Commune => "Commune",
            Rarity.Rare => "Rare",
            Rarity.Epique => "Épique",
            _ => "Légendaire",
        };
    }

    /// <summary>Courbe d'expérience : chaque niveau demande un peu plus que le précédent.</summary>
    public static class Levels
    {
        /// <summary>XP nécessaire pour passer du niveau <paramref name="level"/> au suivant.</summary>
        public static int XpToNext(int level) => 400 + 200 * Math.Max(0, level - 1);

        public static int LevelFromXp(int xp) => LevelFromXp(xp, out _, out _);

        /// <summary>Niveau atteint avec <paramref name="xp"/> au total, XP déjà acquise dans ce niveau et XP à atteindre.</summary>
        public static int LevelFromXp(int xp, out int intoLevel, out int needed)
        {
            int level = 1;
            int remaining = Math.Max(0, xp);
            while (remaining >= XpToNext(level) && level < 99)
            {
                remaining -= XpToNext(level);
                level++;
            }
            intoLevel = remaining;
            needed = XpToNext(level);
            return level;
        }
    }

    /// <summary>Bilan d'une descente, fourni par le mode de jeu.</summary>
    public struct RunReport
    {
        public GameMode Mode;
        /// <summary>Carte jouée (records à part pour chaque carte).</summary>
        public MapId Map;
        /// <summary>Descente : ligne d'arrivée franchie. Sans fin : partie allée à son terme (plus de vies).</summary>
        public bool Finished;
        public int Score;
        public int TimeBonus;
        public float Time;
        public int Coins;
        public int CoinsTotal;
        public int MaxCombo;
        public int Tricks;
        public int Crashes;
        public int BestTrickPoints;
        public string BestTrickName;
        public int BestSpin;
        public int BestFlips;
        public int Backflips;
        public int Frontflips;
        public float MaxSpeedKmh;
        public float Distance;
        /// <summary>Points rapportés par la distance (mode Sans fin).</summary>
        public int DistancePoints;
    }

    /// <summary>Ce que la descente a rapporté (affiché sur l'écran de fin).</summary>
    public sealed class RunRewards
    {
        public int XpGained;
        public int LevelBefore;
        public int LevelAfter;
        public int CoinsGained;
        public int GemsGained;
        /// <summary>Record de score du mode joué (Descente ou Sans fin).</summary>
        public bool NewBestScore;
        public bool NewBestTime;
        public bool NewBestCombo;
        /// <summary>Plus longue distance du mode Sans fin.</summary>
        public bool NewBestDistance;
        public readonly List<AchievementDef> NewAchievements = new List<AchievementDef>();
        public bool LevelUp => LevelAfter > LevelBefore;
    }

    /// <summary>Un succès : objectif mesurable, récompense en gemmes.</summary>
    public sealed class AchievementDef
    {
        public string Id;
        public string Name;
        public string Description;
        public string Icon;
        public int Gems;
        public int Target;
        public Func<PlayerProfile, int> Progress;
    }

    public static class Achievements
    {
        public static readonly AchievementDef[] All =
        {
            new AchievementDef { Id = "first_trick", Name = "Premier envol", Description = "Réussir une figure", Icon = "star", Gems = 5, Target = 1, Progress = p => p.TotalTricks },
            new AchievementDef { Id = "spin360", Name = "Toupie", Description = "Réussir un 360", Icon = "restart", Gems = 5, Target = 360, Progress = p => p.BestSpin },
            new AchievementDef { Id = "backflip", Name = "Tête à l'envers", Description = "Réussir un backflip", Icon = "replay", Gems = 5, Target = 1, Progress = p => p.TotalBackflips },
            new AchievementDef { Id = "frontflip", Name = "Plongeon", Description = "Réussir un frontflip", Icon = "replay", Gems = 5, Target = 1, Progress = p => p.TotalFrontflips },
            new AchievementDef { Id = "combo5", Name = "En rythme", Description = "Atteindre un combo x5", Icon = "fire", Gems = 10, Target = 5, Progress = p => p.BestCombo },
            new AchievementDef { Id = "combo10", Name = "Inarrêtable", Description = "Atteindre un combo x10", Icon = "fire", Gems = 20, Target = 10, Progress = p => p.BestCombo },
            new AchievementDef { Id = "coins100", Name = "Tirelire", Description = "Ramasser 100 pièces au total", Icon = "coin", Gems = 5, Target = 100, Progress = p => p.TotalCoins },
            new AchievementDef { Id = "coins1000", Name = "Trésor", Description = "Ramasser 1 000 pièces au total", Icon = "coin", Gems = 15, Target = 1000, Progress = p => p.TotalCoins },
            new AchievementDef { Id = "clean_run", Name = "Sans faute", Description = "Terminer une descente sans chute", Icon = "check_circle", Gems = 10, Target = 1, Progress = p => p.CleanRuns },
            new AchievementDef { Id = "speed100", Name = "Fusée", Description = "Atteindre 100 km/h", Icon = "speed", Gems = 5, Target = 100, Progress = p => (int)p.BestSpeedKmh },
            new AchievementDef { Id = "score25k", Name = "Grand score", Description = "Marquer 25 000 points en une descente", Icon = "trophy", Gems = 15, Target = 25000, Progress = p => p.BestDescenteScoreAllMaps },
            new AchievementDef { Id = "runs10", Name = "Pisteur", Description = "Terminer 10 descentes", Icon = "finish", Gems = 10, Target = 10, Progress = p => p.RunsFinished },
            new AchievementDef { Id = "level5", Name = "Habitué", Description = "Atteindre le niveau 5", Icon = "medal", Gems = 10, Target = 5, Progress = p => p.Level },
            new AchievementDef { Id = "endless3k", Name = "Longue route", Description = "Parcourir 3 km d'une traite en mode Sans fin", Icon = "all_inclusive", Gems = 15, Target = 3000, Progress = p => (int)p.BestEndlessDistanceAllMaps },
        };
    }

    /// <summary>Records d'une carte dans un mode (cartes autres qu'ALPES, dont les records sont les champs historiques du profil).</summary>
    [Serializable]
    public sealed class MapRecord
    {
        /// <summary><see cref="MapId"/>.</summary>
        public int Map;
        /// <summary><see cref="GameMode"/>.</summary>
        public int Mode;
        public int BestScore;
        /// <summary>Descente : meilleur temps jusqu'à l'arrivée (s), 0 si jamais terminée.</summary>
        public float BestTime;
        /// <summary>Sans fin : plus longue distance (m).</summary>
        public float BestDistance;
        public int Runs;
    }

    /// <summary>
    /// Profil du joueur, sauvegardé sur l'appareil (JSON). Tout ce qui s'y trouve se gagne en jouant :
    /// aucune monnaie n'est achetée pour l'instant (les achats intégrés viendront avec la vérification serveur).
    /// </summary>
    [Serializable]
    public sealed class PlayerProfile
    {
        public int Version = 1;
        public string Name = "Rider";
        public int Coins;
        public int Gems;
        public int Xp;
        public List<string> OwnedBoards = new List<string> { BoardCatalog.DefaultBoard };
        public string EquippedBoard = BoardCatalog.DefaultBoard;
        public List<string> OwnedRiders = new List<string> { RiderCatalog.DefaultRider };
        public string EquippedRider = RiderCatalog.DefaultRider;
        public List<string> UnlockedAchievements = new List<string>();

        // Records et statistiques.
        /// <summary>Meilleur score en mode Descente (carte ALPES ; les autres cartes : <see cref="MapRecords"/>).</summary>
        public int BestScore;
        /// <summary>Meilleur temps de la Descente (carte ALPES).</summary>
        public float BestTime;
        /// <summary>Meilleur score en mode Sans fin (carte ALPES).</summary>
        public int BestEndlessScore;
        /// <summary>Plus longue distance (m) parcourue en une partie Sans fin (carte ALPES).</summary>
        public float BestEndlessDistance;
        /// <summary>Records des autres cartes, par carte et par mode.</summary>
        public List<MapRecord> MapRecords = new List<MapRecord>();
        public int EndlessRuns;
        public int BestCombo;
        public int BestTrickPoints;
        public string BestTrickName = "";
        public int BestSpin;
        public int BestFlips;
        public float BestSpeedKmh;
        public int Runs;
        public int RunsFinished;
        public int CleanRuns;
        public int TotalCoins;
        public int TotalTricks;
        public int TotalBackflips;
        public int TotalFrontflips;
        public float TotalDistance;

        // Réglages.
        /// <summary>Qualité graphique : -1 = automatique, 0 = basse, 1 = moyenne, 2 = haute.</summary>
        public int Quality = -1;
        public float Sensitivity = 1f;
        public bool InvertFlip;
        public bool ShowFps;
        /// <summary>Distance de la caméra : 0 = normale, 1 = proche, 2 = large.</summary>
        public int CameraView;
        /// <summary>Dernier mode choisi (<see cref="GameMode"/>), proposé au menu.</summary>
        public int Mode;
        /// <summary>Jour / nuit (<see cref="TimeOfDayMode"/>) : 0 = selon l'heure du téléphone, 1 = jour, 2 = nuit.</summary>
        public int TimeOfDay;
        /// <summary>Dernière carte choisie (<see cref="MapId"/>).</summary>
        public int Map;
        /// <summary>Volume des sons : 0 = coupé, 1 = faible, 2 = moyen, 3 = fort (<see cref="SoundVolumes"/>).</summary>
        public int SoundLevel = 3;
        /// <summary>Lampe frontale du rider la nuit (faisceau sur la neige devant lui).</summary>
        public bool Headlamp = true;

        /// <summary>Volume général pour chaque niveau de <see cref="SoundLevel"/>.</summary>
        public static readonly float[] SoundVolumes = { 0f, 0.3f, 0.6f, 1f };

        public float SoundVolume => SoundVolumes[Math.Clamp(SoundLevel, 0, SoundVolumes.Length - 1)];

        public GameMode SelectedMode
        {
            get => Mode == (int)GameMode.Endless ? GameMode.Endless : GameMode.Descente;
            set => Mode = (int)value;
        }

        public TimeOfDayMode DayNight
        {
            get => TimeOfDay >= 0 && TimeOfDay <= (int)TimeOfDayMode.Night ? (TimeOfDayMode)TimeOfDay : TimeOfDayMode.Auto;
            set => TimeOfDay = (int)value;
        }

        /// <summary>Carte choisie (ALPES si la carte enregistrée n'est pas jouable).</summary>
        public MapId SelectedMap
        {
            get => MapCatalog.Playable(Map).Id;
            set => Map = (int)value;
        }

        /// <summary>Record de score d'une carte dans un mode.</summary>
        public int BestScoreFor(MapId map, GameMode mode)
        {
            if (map == MapId.Alpes) return mode == GameMode.Endless ? BestEndlessScore : BestScore;
            var r = FindRecord(map, mode);
            return r != null ? r.BestScore : 0;
        }

        /// <summary>Meilleur temps de la Descente d'une carte (0 si jamais terminée).</summary>
        public float BestTimeFor(MapId map)
        {
            if (map == MapId.Alpes) return BestTime;
            var r = FindRecord(map, GameMode.Descente);
            return r != null ? r.BestTime : 0f;
        }

        /// <summary>Plus longue distance en Sans fin sur une carte (m).</summary>
        public float BestDistanceFor(MapId map)
        {
            if (map == MapId.Alpes) return BestEndlessDistance;
            var r = FindRecord(map, GameMode.Endless);
            return r != null ? r.BestDistance : 0f;
        }

        /// <summary>Meilleur score en Descente, toutes cartes confondues.</summary>
        public int BestDescenteScoreAllMaps
        {
            get
            {
                int best = BestScore;
                foreach (var r in MapRecords)
                    if (r.Mode == (int)GameMode.Descente) best = Math.Max(best, r.BestScore);
                return best;
            }
        }

        /// <summary>Plus longue distance en Sans fin, toutes cartes confondues (m).</summary>
        public float BestEndlessDistanceAllMaps
        {
            get
            {
                float best = BestEndlessDistance;
                foreach (var r in MapRecords)
                    if (r.Mode == (int)GameMode.Endless) best = Math.Max(best, r.BestDistance);
                return best;
            }
        }

        private MapRecord FindRecord(MapId map, GameMode mode)
        {
            if (MapRecords == null) return null;
            foreach (var r in MapRecords)
                if (r.Map == (int)map && r.Mode == (int)mode) return r;
            return null;
        }

        private MapRecord RecordFor(MapId map, GameMode mode)
        {
            var r = FindRecord(map, mode);
            if (r != null) return r;
            r = new MapRecord { Map = (int)map, Mode = (int)mode };
            MapRecords.Add(r);
            return r;
        }

        public int Level => Levels.LevelFromXp(Xp);

        public bool Owns(string boardId) => OwnedBoards.Contains(boardId);

        public bool OwnsRider(string riderId) => OwnedRiders.Contains(riderId);

        /// <summary>Remet le profil en état après chargement (champs manquants d'une ancienne version).</summary>
        public void Sanitize()
        {
            OwnedBoards ??= new List<string>();
            OwnedRiders ??= new List<string>();
            UnlockedAchievements ??= new List<string>();
            MapRecords ??= new List<MapRecord>();
            MapRecords.RemoveAll(r => r == null || r.Map == (int)MapId.Alpes || !Enum.IsDefined(typeof(MapId), r.Map)
                                      || (r.Mode != (int)GameMode.Descente && r.Mode != (int)GameMode.Endless));
            foreach (var r in MapRecords)
            {
                r.BestScore = Math.Max(0, r.BestScore);
                r.BestTime = Math.Max(0f, r.BestTime);
                r.BestDistance = Math.Max(0f, r.BestDistance);
            }
            BestTrickName ??= "";
            Name = string.IsNullOrWhiteSpace(Name) ? "Rider" : Name.Trim();
            if (!OwnedBoards.Contains(BoardCatalog.DefaultBoard)) OwnedBoards.Add(BoardCatalog.DefaultBoard);
            if (string.IsNullOrEmpty(EquippedBoard) || !OwnedBoards.Contains(EquippedBoard)) EquippedBoard = BoardCatalog.DefaultBoard;
            if (!OwnedRiders.Contains(RiderCatalog.DefaultRider)) OwnedRiders.Add(RiderCatalog.DefaultRider);
            if (RiderCatalog.Find(EquippedRider) == null || !OwnedRiders.Contains(EquippedRider)) EquippedRider = RiderCatalog.DefaultRider;
            if (Sensitivity < 0.5f || Sensitivity > 2f) Sensitivity = 1f;
            if (CameraView < 0 || CameraView > 2) CameraView = 0;
            if (Mode != (int)GameMode.Endless) Mode = (int)GameMode.Descente;
            if (TimeOfDay < 0 || TimeOfDay > (int)TimeOfDayMode.Night) TimeOfDay = (int)TimeOfDayMode.Auto;
            if (SoundLevel < 0 || SoundLevel >= SoundVolumes.Length) SoundLevel = SoundVolumes.Length - 1;
            Map = (int)MapCatalog.Playable(Map).Id;
            BestEndlessDistance = Math.Max(0f, BestEndlessDistance);
            // Les anciennes versions enregistraient l'indice d'un niveau Unity (jusqu'à 5) : ramené à 0..2.
            if (Quality < -1) Quality = -1;
            if (Quality > 2) Quality = 2;
            Coins = Math.Max(0, Coins);
            Gems = Math.Max(0, Gems);
            Xp = Math.Max(0, Xp);
        }

        public enum BuyResult { Bought, AlreadyOwned, LevelTooLow, NotEnoughCoins, NotEnoughGems }

        public BuyResult CanBuy(BoardDef board)
        {
            if (Owns(board.Id)) return BuyResult.AlreadyOwned;
            if (Level < board.UnlockLevel) return BuyResult.LevelTooLow;
            if (Coins < board.PriceCoins) return BuyResult.NotEnoughCoins;
            if (Gems < board.PriceGems) return BuyResult.NotEnoughGems;
            return BuyResult.Bought;
        }

        /// <summary>Achète une planche avec la monnaie gagnée en jeu.</summary>
        public BuyResult Buy(BoardDef board)
        {
            var result = CanBuy(board);
            if (result != BuyResult.Bought) return result;
            Coins -= board.PriceCoins;
            Gems -= board.PriceGems;
            OwnedBoards.Add(board.Id);
            return BuyResult.Bought;
        }

        public bool Equip(string boardId)
        {
            if (!Owns(boardId)) return false;
            EquippedBoard = boardId;
            return true;
        }

        public BuyResult CanBuy(RiderDef rider)
        {
            if (OwnsRider(rider.Id)) return BuyResult.AlreadyOwned;
            if (Level < rider.UnlockLevel) return BuyResult.LevelTooLow;
            if (Coins < rider.PriceCoins) return BuyResult.NotEnoughCoins;
            return BuyResult.Bought;
        }

        /// <summary>Débloque un rider avec les pièces gagnées en jeu.</summary>
        public BuyResult Buy(RiderDef rider)
        {
            var result = CanBuy(rider);
            if (result != BuyResult.Bought) return result;
            Coins -= rider.PriceCoins;
            OwnedRiders.Add(rider.Id);
            return BuyResult.Bought;
        }

        public bool EquipRider(string riderId)
        {
            if (!OwnsRider(riderId) || RiderCatalog.Find(riderId) == null) return false;
            EquippedRider = riderId;
            return true;
        }

        /// <summary>Enregistre une descente : records, statistiques, XP, pièces, niveaux et succès.</summary>
        public RunRewards ApplyRun(in RunReport run)
        {
            var rewards = new RunRewards { LevelBefore = Level };

            Runs++;
            if (run.Mode == GameMode.Endless)
            {
                // Sans fin : records à part ; pas d'arrivée, donc ni temps ni « descente terminée ».
                EndlessRuns++;
                int bestScore = BestScoreFor(run.Map, GameMode.Endless);
                float bestDistance = BestDistanceFor(run.Map);
                bool newScore = run.Score > bestScore, newDistance = run.Distance > bestDistance;
                if (newScore) rewards.NewBestScore = bestScore > 0 || run.Score > 0;
                if (newDistance) rewards.NewBestDistance = bestDistance > 0f;
                if (run.Map == MapId.Alpes)
                {
                    if (newScore) BestEndlessScore = run.Score;
                    if (newDistance) BestEndlessDistance = run.Distance;
                }
                else
                {
                    var r = RecordFor(run.Map, GameMode.Endless);
                    r.Runs++;
                    if (newScore) r.BestScore = run.Score;
                    if (newDistance) r.BestDistance = run.Distance;
                }
            }
            else
            {
                int bestScore = BestScoreFor(run.Map, GameMode.Descente);
                float bestTime = BestTimeFor(run.Map);
                bool newScore = run.Score > bestScore;
                bool newTime = run.Finished && (bestTime <= 0f || run.Time < bestTime);
                if (run.Finished)
                {
                    RunsFinished++;
                    if (run.Crashes == 0) CleanRuns++;
                }
                if (newTime) rewards.NewBestTime = true;
                if (newScore) rewards.NewBestScore = bestScore > 0 || run.Score > 0;
                if (run.Map == MapId.Alpes)
                {
                    if (newTime) BestTime = run.Time;
                    if (newScore) BestScore = run.Score;
                }
                else
                {
                    var r = RecordFor(run.Map, GameMode.Descente);
                    r.Runs++;
                    if (newTime) r.BestTime = run.Time;
                    if (newScore) r.BestScore = run.Score;
                }
            }
            if (run.MaxCombo > BestCombo)
            {
                rewards.NewBestCombo = BestCombo > 1;
                BestCombo = run.MaxCombo;
            }
            if (run.BestTrickPoints > BestTrickPoints)
            {
                BestTrickPoints = run.BestTrickPoints;
                BestTrickName = run.BestTrickName ?? "";
            }
            BestSpin = Math.Max(BestSpin, Math.Abs(run.BestSpin));
            BestFlips = Math.Max(BestFlips, Math.Abs(run.BestFlips));
            BestSpeedKmh = Math.Max(BestSpeedKmh, run.MaxSpeedKmh);
            TotalCoins += run.Coins;
            TotalTricks += run.Tricks;
            TotalBackflips += run.Backflips;
            TotalFrontflips += run.Frontflips;
            TotalDistance += Math.Max(0f, run.Distance);

            // Récompenses : expérience et pièces (ramassées + bonus de score à l'arrivée).
            int score = Math.Max(0, run.Score);
            rewards.XpGained = run.Finished ? 50 + score / 100 : score / 200;
            rewards.CoinsGained = run.Coins + (run.Finished ? score / 250 : 0);
            Xp += rewards.XpGained;
            Coins += rewards.CoinsGained;

            rewards.LevelAfter = Level;
            int levelGems = 10 * Math.Max(0, rewards.LevelAfter - rewards.LevelBefore);
            rewards.GemsGained += levelGems;
            Gems += levelGems;

            foreach (var a in Achievements.All)
            {
                if (UnlockedAchievements.Contains(a.Id) || a.Progress(this) < a.Target) continue;
                UnlockedAchievements.Add(a.Id);
                rewards.NewAchievements.Add(a);
                rewards.GemsGained += a.Gems;
                Gems += a.Gems;
            }
            return rewards;
        }
    }
}
