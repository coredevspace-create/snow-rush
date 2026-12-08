using NUnit.Framework;

namespace SnowRush.Simulation.Tests
{
    /// <summary>Progression locale : niveaux, récompenses d'une descente, achats de planches, succès.</summary>
    public class ProgressionTests
    {
        private static RunReport Run(int score = 0, int coins = 0, bool finished = true, float time = 90f, int combo = 1,
                                     int crashes = 0, int tricks = 0)
            => new RunReport
            {
                Finished = finished, Score = score, Coins = coins, Time = time, MaxCombo = combo, Crashes = crashes,
                Tricks = tricks, Distance = 1240f, MaxSpeedKmh = 60f,
            };

        [Test]
        public void Levels_FollowTheXpCurve()
        {
            Assert.AreEqual(1, Levels.LevelFromXp(0));
            Assert.AreEqual(1, Levels.LevelFromXp(399));
            Assert.AreEqual(2, Levels.LevelFromXp(400));
            Assert.AreEqual(3, Levels.LevelFromXp(400 + 600));
            Levels.LevelFromXp(500, out int into, out int needed);
            Assert.AreEqual(100, into);
            Assert.AreEqual(600, needed);
        }

        [Test]
        public void ApplyRun_RecordsBestsAndGivesRewards()
        {
            var profile = new PlayerProfile();
            var rewards = profile.ApplyRun(Run(score: 12000, coins: 40, combo: 4, tricks: 6));

            Assert.AreEqual(12000, profile.BestScore);
            Assert.AreEqual(90f, profile.BestTime);
            Assert.AreEqual(4, profile.BestCombo);
            Assert.IsTrue(rewards.NewBestScore);
            Assert.IsTrue(rewards.NewBestTime);
            Assert.AreEqual(50 + 120, rewards.XpGained);
            Assert.AreEqual(40 + 12000 / 250, rewards.CoinsGained);
            Assert.AreEqual(rewards.CoinsGained, profile.Coins, "les pièces gagnées sont créditées");

            var second = profile.ApplyRun(Run(score: 5000, coins: 10, time: 120f));
            Assert.IsFalse(second.NewBestScore);
            Assert.IsFalse(second.NewBestTime);
            Assert.AreEqual(12000, profile.BestScore);
            Assert.AreEqual(90f, profile.BestTime);
            Assert.AreEqual(2, profile.Runs);
        }

        [Test]
        public void UnfinishedRun_GivesLessAndKeepsTheBestTime()
        {
            var profile = new PlayerProfile();
            var rewards = profile.ApplyRun(Run(score: 4000, coins: 12, finished: false, time: 30f));
            Assert.AreEqual(4000 / 200, rewards.XpGained);
            Assert.AreEqual(12, rewards.CoinsGained, "pas de bonus de score sans arrivée");
            Assert.AreEqual(0f, profile.BestTime);
            Assert.AreEqual(0, profile.RunsFinished);
        }

        [Test]
        public void LevelUp_AndAchievements_GiveGems()
        {
            var profile = new PlayerProfile();
            var rewards = profile.ApplyRun(Run(score: 40000, coins: 5, combo: 5, tricks: 3));
            Assert.IsTrue(rewards.LevelUp);
            Assert.Greater(rewards.GemsGained, 0);
            Assert.AreEqual(rewards.GemsGained, profile.Gems);
            CollectionAssert.Contains(profile.UnlockedAchievements, "first_trick");
            CollectionAssert.Contains(profile.UnlockedAchievements, "combo5");
            CollectionAssert.Contains(profile.UnlockedAchievements, "clean_run");

            // Un succès ne se gagne qu'une fois.
            int gems = profile.Gems;
            var again = profile.ApplyRun(Run(score: 0, coins: 0, finished: false));
            Assert.AreEqual(0, again.NewAchievements.Count);
            Assert.AreEqual(gems, profile.Gems);
        }

        [Test]
        public void Buying_NeedsLevelAndCurrency_AndEquipNeedsOwnership()
        {
            var profile = new PlayerProfile();
            var cheap = BoardCatalog.Get("crossbones");
            var levelLocked = BoardCatalog.Get("gold_rush");

            Assert.AreEqual(PlayerProfile.BuyResult.NotEnoughCoins, profile.Buy(cheap));
            Assert.IsFalse(profile.Equip(cheap.Id));

            profile.Coins = cheap.PriceCoins + 5;
            Assert.AreEqual(PlayerProfile.BuyResult.Bought, profile.Buy(cheap));
            Assert.AreEqual(5, profile.Coins);
            Assert.AreEqual(PlayerProfile.BuyResult.AlreadyOwned, profile.Buy(cheap));
            Assert.IsTrue(profile.Equip(cheap.Id));
            Assert.AreEqual(cheap.Id, profile.EquippedBoard);

            profile.Gems = 1000;
            Assert.AreEqual(PlayerProfile.BuyResult.LevelTooLow, profile.Buy(levelLocked));
        }

        [Test]
        public void Sanitize_RepairsAnOldOrDamagedProfile()
        {
            var profile = new PlayerProfile { OwnedBoards = null, EquippedBoard = "inconnue", Coins = -3, Name = " " };
            profile.Sanitize();
            CollectionAssert.Contains(profile.OwnedBoards, BoardCatalog.DefaultBoard);
            Assert.AreEqual(BoardCatalog.DefaultBoard, profile.EquippedBoard);
            Assert.AreEqual(0, profile.Coins);
            Assert.AreEqual("Rider", profile.Name);
        }

        [Test]
        public void Catalog_HasUniqueIdsAndAFreeDefaultBoard()
        {
            var ids = new System.Collections.Generic.HashSet<string>();
            foreach (var board in BoardCatalog.All) Assert.IsTrue(ids.Add(board.Id), board.Id);
            var first = BoardCatalog.Get(BoardCatalog.DefaultBoard);
            Assert.AreEqual(0, first.PriceCoins + first.PriceGems);
        }

        [Test]
        public void Riders_AreBoughtWithCoins_AfterTheLevel_AndEquippedOnlyWhenOwned()
        {
            var profile = new PlayerProfile();
            Assert.AreEqual(RiderCatalog.DefaultRider, profile.EquippedRider);
            Assert.IsTrue(profile.OwnsRider(RiderCatalog.DefaultRider), "le rider de départ est offert");

            var glacier = RiderCatalog.Get("glacier");
            Assert.AreEqual(PlayerProfile.BuyResult.LevelTooLow, profile.Buy(glacier));
            profile.Xp = 400; // niveau 2
            Assert.AreEqual(PlayerProfile.BuyResult.NotEnoughCoins, profile.Buy(glacier));
            Assert.IsFalse(profile.EquipRider(glacier.Id));

            profile.Coins = glacier.PriceCoins + 7;
            Assert.AreEqual(PlayerProfile.BuyResult.Bought, profile.Buy(glacier));
            Assert.AreEqual(7, profile.Coins);
            Assert.AreEqual(PlayerProfile.BuyResult.AlreadyOwned, profile.Buy(glacier));
            Assert.IsTrue(profile.EquipRider(glacier.Id));
            Assert.AreEqual(glacier.Id, profile.EquippedRider);
            Assert.IsFalse(profile.EquipRider("inconnu"));
        }

        [Test]
        public void Sanitize_RepairsTheRiders()
        {
            var profile = new PlayerProfile { OwnedRiders = null, EquippedRider = "aurore" };
            profile.Sanitize();
            CollectionAssert.Contains(profile.OwnedRiders, RiderCatalog.DefaultRider);
            Assert.AreEqual(RiderCatalog.DefaultRider, profile.EquippedRider, "un rider non débloqué n'est pas équipé");

            profile = new PlayerProfile { EquippedRider = "disparu" };
            profile.OwnedRiders.Add("disparu");
            profile.Sanitize();
            Assert.AreEqual(RiderCatalog.DefaultRider, profile.EquippedRider, "un rider retiré du catalogue n'est plus équipé");
        }

        [Test]
        public void RiderCatalog_HasUniqueIds_AFreeDefault_AndOutfitTextures()
        {
            var ids = new System.Collections.Generic.HashSet<string>();
            foreach (var rider in RiderCatalog.All)
            {
                Assert.IsTrue(ids.Add(rider.Id), rider.Id);
                if (rider.Id == RiderCatalog.DefaultRider) continue;
                Assert.Greater(rider.PriceCoins, 0, rider.Id + " se débloque avec des pièces");
                Assert.AreEqual("Riders/rider_" + rider.Id + "_albedo", rider.TextureResource);
            }
            var first = RiderCatalog.Get(RiderCatalog.DefaultRider);
            Assert.AreEqual(0, first.PriceCoins);
            Assert.IsNull(first.TextureResource, "le rider de départ garde la texture du modèle");
            Assert.AreSame(RiderCatalog.All[0], RiderCatalog.Get("inconnu"));
        }

        [Test]
        public void ScoreTracker_TracksPeakComboAndFlips()
        {
            var score = new ScoreTracker();
            var good = new LandingResult { AirTime = 1f, Flips = 1, Quality = LandingQuality.Good };
            var front = new LandingResult { AirTime = 1f, Flips = -2, SpinDegrees = 360, Quality = LandingQuality.Good };
            score.OnLanding(good, false);
            score.OnLanding(front, false);
            score.OnLanding(good, false);
            Assert.AreEqual(4, score.PeakCombo);
            Assert.AreEqual(2, score.Backflips);
            Assert.AreEqual(2, score.Frontflips);
            Assert.AreEqual(2, score.BestFlips);
            Assert.AreEqual(360, score.BestSpin);
            score.OnCrash();
            Assert.AreEqual(1, score.Combo);
            Assert.AreEqual(4, score.PeakCombo, "le meilleur combo reste acquis après une chute");
        }
    }
}
