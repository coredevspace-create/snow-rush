using NUnit.Framework;

namespace SnowRush.Simulation.Tests
{
    /// <summary>
    /// Route des sommets : des flocons gagnés en jouant (jamais perdus) et 30 paliers aux récompenses connues d'avance,
    /// récupérées dans l'ordre.
    /// </summary>
    public class RoadTests
    {
        [Test]
        public void Steps_GrowUpToTheSummit_AndEveryRewardExists()
        {
            Assert.AreEqual(30, Road.Steps.Length);
            for (int i = 0; i < Road.Steps.Length; i++)
            {
                var step = Road.Steps[i];
                if (i > 0) Assert.Greater(step.Flakes, Road.Steps[i - 1].Flakes, "palier " + (i + 1));
                Assert.Greater(step.Reward.Worth, 0, "palier " + (i + 1));
                if (step.Reward.Kind == RewardKind.Item) Assert.IsNotNull(Shop.Find(step.Reward.Item), step.Reward.Item);
            }
            var summit = Road.Steps[Road.Steps.Length - 1].Reward;
            Assert.AreEqual(RewardKind.Item, summit.Kind);
            Assert.AreEqual(Rarity.Legendaire, Shop.Find(summit.Item).Rarity, "le sommet : une planche légendaire");
            Assert.Less(Road.Steps[0].Flakes, Road.FinishFlakes * 3, "le premier palier arrive vite (deux ou trois parties)");
        }

        [Test]
        public void Flakes_RewardHowYouPlay()
        {
            var clean = new RunReport { Mode = GameMode.Descente, Finished = true, Crashes = 0, Tricks = 9, MaxCombo = 5 };
            Assert.AreEqual(10 + 5 + 4 + 3 + 5, Road.FlakesFor(clean, true));
            var crashes = new RunReport { Mode = GameMode.Descente, Finished = true, Crashes = 2, Tricks = 3, MaxCombo = 2 };
            Assert.AreEqual(10 + 1, Road.FlakesFor(crashes, false));
            var quit = new RunReport { Mode = GameMode.Descente, Finished = false, Tricks = 3 };
            Assert.AreEqual(1, Road.FlakesFor(quit, false), "une partie quittée garde ses figures");
            var endless = new RunReport { Mode = GameMode.Endless, Finished = true, Distance = 1250f, Tricks = 4, MaxCombo = 3 };
            Assert.AreEqual(12 + 2, Road.FlakesFor(endless, false));
            var marathon = new RunReport { Mode = GameMode.Endless, Distance = 90000f, Tricks = 500, MaxCombo = 10 };
            Assert.AreEqual(Road.MaxDistanceFlakes + Road.MaxTrickFlakes + Road.ComboFlakes, Road.FlakesFor(marathon, false),
                            "une partie très longue ne rapporte pas sans limite");
            Assert.AreEqual(0, Road.FlakesFor(new RunReport { Mode = GameMode.Endless, Distance = -50f }, false));
        }

        [Test]
        public void ApplyRun_AddsFlakes_NeverRemovesThem()
        {
            var p = new PlayerProfile();
            var first = p.ApplyRun(new RunReport { Mode = GameMode.Descente, Finished = true, Score = 4000, Time = 90f, Tricks = 6 });
            Assert.Greater(first.FlakesGained, 0);
            Assert.AreEqual(first.FlakesGained, p.Flakes);
            int before = p.Flakes;
            var bad = p.ApplyRun(new RunReport { Mode = GameMode.Descente, Finished = false, Crashes = 5 });
            Assert.AreEqual(0, bad.FlakesGained);
            Assert.AreEqual(before, p.Flakes, "une mauvaise partie ne fait rien perdre");
        }

        [Test]
        public void ClaimNext_InOrder_OnlyWhatIsReached()
        {
            var p = new PlayerProfile { Flakes = 70 };
            Assert.AreEqual(2, Road.Reached(p));
            Assert.AreEqual(2, Road.ToClaim(p));
            var a = Road.ClaimNext(p);
            Assert.AreEqual(150, a.Coins);
            var b = Road.ClaimNext(p);
            Assert.AreEqual(5, b.Gems);
            Assert.IsNull(Road.ClaimNext(p), "le palier 3 demande 100 flocons");
            Assert.AreEqual(2, p.RoadClaimed);
            Assert.AreEqual(0, Road.ToClaim(p));
            Assert.AreEqual(150, p.Coins);
            Assert.AreEqual(5, p.Gems);
        }

        [Test]
        public void ClaimNext_ChestIsStoredWithItsContents_OwnedItemBecomesCoins()
        {
            var p = new PlayerProfile { Flakes = 210 };
            p.OwnedAccessories.Add("bonnet_neige");
            Road.ClaimNext(p);
            Road.ClaimNext(p);
            var hat = Road.ClaimNext(p);
            Assert.IsTrue(hat.ItemConverted, "déjà à lui : changé en monnaie");
            Assert.Greater(hat.Coins, 0);
            Road.ClaimNext(p);
            var chest = Road.ClaimNext(p);
            Assert.IsNotNull(chest.NewChest);
            Assert.AreEqual(Rarity.Rare, chest.NewChest.Rarity);
            Assert.Contains(chest.NewChest, p.Chests, "le coffre attend dans CADEAUX, contenu déjà tiré");
        }

        [Test]
        public void Progress_ShowsTheNextStep_UntilTheSummit()
        {
            var p = new PlayerProfile { Flakes = 40 };
            Assert.AreEqual(1, Road.NextIndex(p));
            Assert.AreEqual(25, Road.StartOf(1));
            Assert.AreEqual((40f - 25f) / (60f - 25f), Road.ProgressToNext(p), 1e-4f);
            Assert.AreEqual(0f, Road.ProgressToNext(new PlayerProfile()), 1e-4f);

            var top = new PlayerProfile { Flakes = 99999 };
            Assert.AreEqual(-1, Road.NextIndex(top));
            Assert.AreEqual(1f, Road.ProgressToNext(top));
            RewardGrant last = null;
            for (int i = 0; i < Road.Steps.Length; i++) last = Road.ClaimNext(top);
            Assert.AreEqual("gold_rush", last.Item.Id);
            Assert.IsTrue(top.Owns(last.Item));
            Assert.IsNull(Road.ClaimNext(top));
        }

        [Test]
        public void ReachedWith_CountsTheStepsAFlakeTotalOpens()
        {
            Assert.AreEqual(0, Road.ReachedWith(-5));
            Assert.AreEqual(0, Road.ReachedWith(24));
            Assert.AreEqual(1, Road.ReachedWith(25));
            Assert.AreEqual(2, Road.ReachedWith(60));
            Assert.AreEqual(Road.Steps.Length, Road.ReachedWith(int.MaxValue));
            // Une partie qui fait passer de 20 à 70 flocons ouvre deux paliers (25 et 60).
            Assert.AreEqual(2, Road.ReachedWith(70) - Road.ReachedWith(20));
            Assert.AreEqual(Road.Reached(new PlayerProfile { Flakes = 70 }), Road.ReachedWith(70));
        }

        [Test]
        public void Sanitize_RepairsRoadCounters()
        {
            var p = new PlayerProfile { Flakes = -4, RoadClaimed = 99 };
            p.Sanitize();
            Assert.AreEqual(0, p.Flakes);
            Assert.AreEqual(Road.Steps.Length, p.RoadClaimed);
        }
    }
}
