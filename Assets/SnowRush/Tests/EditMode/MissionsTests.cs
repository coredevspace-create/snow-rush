using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace SnowRush.Simulation.Tests
{
    /// <summary>
    /// Missions : 3 du jour et 3 de la semaine, tirées d'après la date ; elles avancent pendant les parties et, une fois
    /// récupérées, montent un multiplicateur de score qui ne baisse jamais. Rien n'est perdu si l'on ne revient pas.
    /// </summary>
    public class MissionsTests
    {
        /// <summary>Un vendredi (le jour 4 est un lundi) : le lundi suivant est le jour 403.</summary>
        private const int Today = 400;

        private static MissionState Add(PlayerProfile p, string template, int target, bool weekly = false, int tier = 0, int period = Today)
        {
            var m = new MissionState { Template = template, Target = target, Weekly = weekly, Tier = tier, Period = weekly ? Missions.WeekOf(period) : period };
            p.ActiveMissions.Add(m);
            return m;
        }

        private static IEnumerable<MissionState> Daily(PlayerProfile p) => p.ActiveMissions.Where(m => !m.Weekly);
        private static IEnumerable<MissionState> Weekly(PlayerProfile p) => p.ActiveMissions.Where(m => m.Weekly);

        // ------------------------------------------------------------------ Tirage

        [Test]
        public void Refresh_DrawsThreeDailyAndThreeWeekly_AllDifferent_SameForEveryone()
        {
            var p = new PlayerProfile();
            Assert.IsTrue(Missions.Refresh(p, Today));
            Assert.AreEqual(Missions.DailyCount, Daily(p).Count());
            Assert.AreEqual(Missions.WeeklyCount, Weekly(p).Count());
            CollectionAssert.AllItemsAreUnique(Daily(p).Select(m => m.Template));
            CollectionAssert.AllItemsAreUnique(Weekly(p).Select(m => m.Template));
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, Daily(p).Select(m => m.Tier), "une facile, une moyenne, une difficile");
            foreach (var m in p.ActiveMissions)
            {
                Assert.IsNotNull(m.Def, m.Template);
                Assert.Greater(m.Target, 0, m.Template);
                Assert.IsFalse(string.IsNullOrEmpty(m.Text), m.Template);
                Assert.IsFalse(m.Text.Contains("{0}"), m.Text);
            }
            foreach (var m in Weekly(p)) Assert.Greater(m.Def.Weekly, 0, "seuls les modèles prévus pour la semaine");

            Assert.IsFalse(Missions.Refresh(p, Today), "rien à tirer deux fois le même jour");
            var other = new PlayerProfile();
            Missions.Refresh(other, Today);
            CollectionAssert.AreEqual(p.ActiveMissions.Select(m => m.Template + m.Target), other.ActiveMissions.Select(m => m.Template + m.Target),
                                      "le tirage ne dépend que de la date");
        }

        [Test]
        public void Refresh_NewDay_NewDailies_WeekliesStayUntilMonday()
        {
            var p = new PlayerProfile();
            Missions.Refresh(p, Today);
            var weekly = Weekly(p).ToList();
            Assert.IsTrue(Missions.Refresh(p, Today + 1));
            Assert.IsTrue(Daily(p).All(m => m.Period == Today + 1));
            Assert.AreEqual(3, Daily(p).Count());
            CollectionAssert.AreEqual(weekly, Weekly(p).ToList(), "même semaine : les mêmes missions, avec leur progression");

            Missions.Refresh(p, Today + 3); // lundi
            Assert.IsTrue(Weekly(p).All(m => m.Period == Missions.WeekOf(Today + 3)));
            Assert.AreEqual(Missions.WeekOf(Today) + 1, Missions.WeekOf(Today + 3));
            Assert.AreEqual(Missions.WeekOf(Today), Missions.WeekOf(Today + 2), "dimanche : encore la même semaine");
        }

        [Test]
        public void Refresh_VariesFromDayToDay_AndUsesEveryTemplate()
        {
            var seen = new HashSet<string>();
            var sets = new HashSet<string>();
            for (int day = Today; day < Today + 28; day++)
            {
                var p = new PlayerProfile();
                Missions.Refresh(p, day);
                var ids = Daily(p).Select(m => m.Template).ToList();
                foreach (var id in ids) seen.Add(id);
                sets.Add(string.Join(",", ids));
            }
            Assert.Greater(sets.Count, 20, "les missions changent d'un jour à l'autre");
            Assert.AreEqual(Missions.All.Length, seen.Count, "chaque modèle finit par sortir");
        }

        [Test]
        public void Refresh_LongAbsence_KeepsFinishedRewards_DropsTheRest()
        {
            var p = new PlayerProfile();
            Missions.Refresh(p, Today);
            var done = Daily(p).First();
            done.Progress = done.Target;
            var started = Daily(p).Last();
            started.Progress = 1;

            Missions.Refresh(p, Today + 30);
            Assert.Contains(done, p.ActiveMissions, "une mission terminée attend qu'on récupère sa récompense");
            Assert.IsFalse(p.ActiveMissions.Contains(started), "les missions non terminées sont simplement remplacées");
            Assert.AreEqual(3, Daily(p).Count(m => m.Period == Today + 30));
            Assert.IsNotNull(Missions.Claim(p, done));
            Assert.AreEqual(1, p.MultiplierSteps);
        }

        // ------------------------------------------------------------------ Progression

        [Test]
        public void Track_CumulativeGoalsAddUp_OneRunGoalsKeepTheBest()
        {
            var p = new PlayerProfile();
            var coins = Add(p, "coins", 100);
            var combo = Add(p, "combo", 5);
            var spin = Add(p, "spin", 540);

            var first = p.ApplyRun(new RunReport { Coins = 60, MaxCombo = 3, BestSpin = -360 });
            Assert.AreEqual(60, coins.Progress);
            Assert.AreEqual(3, combo.Progress);
            Assert.AreEqual(360, spin.Progress, "une rotation à gauche compte aussi");
            Assert.IsEmpty(first.CompletedMissions);

            var second = p.ApplyRun(new RunReport { Coins = 50, MaxCombo = 2, BestSpin = 540 });
            Assert.AreEqual(100, coins.Progress, "s'arrête à l'objectif");
            Assert.AreEqual(3, combo.Progress, "une moins bonne partie ne fait pas reculer");
            CollectionAssert.AreEquivalent(new[] { coins, spin }, second.CompletedMissions);

            var third = p.ApplyRun(new RunReport { Coins = 10, MaxCombo = 6 });
            CollectionAssert.AreEqual(new[] { combo }, third.CompletedMissions, "une mission n'est annoncée terminée qu'une fois");
        }

        [Test]
        public void Track_DescentGoals_CountOnlyFinishedDescents_EndlessGoalsOnlyEndless()
        {
            var p = new PlayerProfile();
            var descents = Add(p, "descents", 2);
            var clean = Add(p, "clean", 1);
            var endless = Add(p, "endless", 500);
            var distance = Add(p, "distance", 3000);

            p.ApplyRun(new RunReport { Mode = GameMode.Descente, Finished = false, Distance = 600f });
            p.ApplyRun(new RunReport { Mode = GameMode.Descente, Finished = true, Crashes = 2, Distance = 1240f });
            Assert.AreEqual(1, descents.Progress);
            Assert.AreEqual(0, clean.Progress, "avec des chutes, la descente ne compte pas comme propre");
            Assert.AreEqual(0, endless.Progress, "la distance d'une descente ne compte pas pour le Sans fin");
            Assert.AreEqual(1840, distance.Progress, "la distance totale compte partout, même partie quittée");

            p.ApplyRun(new RunReport { Mode = GameMode.Endless, Finished = true, Distance = 650f });
            Assert.AreEqual(1, descents.Progress, "une partie Sans fin n'est pas une descente");
            Assert.AreEqual(500, endless.Progress);
            Assert.IsTrue(endless.Done);
            p.ApplyRun(new RunReport { Mode = GameMode.Descente, Finished = true, Crashes = 0, Distance = 1240f });
            Assert.IsTrue(descents.Done);
            Assert.IsTrue(clean.Done);
        }

        [Test]
        public void ApplyRun_FirstEverRun_WithoutMissions_DoesNotFail()
        {
            var p = new PlayerProfile();
            var rewards = p.ApplyRun(new RunReport { Coins = 5 });
            Assert.IsEmpty(rewards.CompletedMissions);
        }

        // ------------------------------------------------------------------ Récompense et multiplicateur

        [Test]
        public void Claim_GivesCoins_RaisesTheMultiplier_OnlyOnce()
        {
            var p = new PlayerProfile();
            var easy = Add(p, "coins", 50, tier: 0);
            var hard = Add(p, "tricks", 20, tier: 2);
            Assert.AreEqual(1f, p.ScoreMultiplier);
            Assert.IsNull(Missions.Claim(p, easy), "pas avant d'être terminée");
            Assert.AreEqual(0, Missions.ToClaim(p));

            easy.Progress = easy.Target;
            hard.Progress = hard.Target;
            Assert.AreEqual(2, Missions.ToClaim(p));
            var grant = Missions.Claim(p, easy);
            Assert.AreEqual(Missions.DailyCoins[0], grant.Coins);
            Assert.AreEqual(Missions.DailyCoins[0], p.Coins);
            Assert.AreEqual(1f, grant.MultiplierFrom, 1e-5f);
            Assert.AreEqual(1.1f, grant.MultiplierTo, 1e-5f);
            Assert.IsTrue(grant.MultiplierUp);
            Assert.AreEqual(1.1f, p.ScoreMultiplier, 1e-5f);
            Assert.IsNull(Missions.Claim(p, easy), "une seule fois");
            Assert.AreEqual(1, Missions.ToClaim(p));

            Assert.AreEqual(Missions.DailyCoins[2], Missions.Claim(p, hard).Coins, "la difficile rapporte plus");
            Assert.AreEqual(2, p.MissionsClaimed);
        }

        [Test]
        public void ClaimAll_AddsEverything_AndSkipsWhatIsNotReady()
        {
            var p = new PlayerProfile();
            var a = Add(p, "coins", 10, tier: 0, period: Today - 2);
            var b = Add(p, "tricks", 10, weekly: true, period: Today - 7);
            var c = Add(p, "combo", 5, tier: 1);
            a.Progress = a.Target;
            b.Progress = b.Target;
            var grant = Missions.ClaimAll(p, new[] { a, b, c });
            Assert.AreEqual(Missions.DailyCoins[0] + Missions.WeeklyCoins, grant.Coins);
            Assert.AreEqual(Missions.WeeklyGems, grant.Gems);
            Assert.AreEqual(1f, grant.MultiplierFrom, 1e-5f);
            Assert.AreEqual(1.2f, grant.MultiplierTo, 1e-5f);
            Assert.IsFalse(c.Claimed, "une mission pas terminée reste");
            Assert.IsNull(Missions.ClaimAll(p, new[] { a, b, c }), "rien de plus à récupérer");
        }

        [Test]
        public void Claim_Weekly_AlsoGivesGems()
        {
            var p = new PlayerProfile();
            var m = Add(p, "tricks", 80, weekly: true, tier: 2);
            m.Progress = 80;
            var grant = Missions.Claim(p, m);
            Assert.AreEqual(Missions.WeeklyCoins, grant.Coins);
            Assert.AreEqual(Missions.WeeklyGems, grant.Gems);
            Assert.AreEqual(Missions.WeeklyGems, p.Gems);
        }

        [Test]
        public void Multiplier_CapsAtX3_AndNeverGoesDown()
        {
            var p = new PlayerProfile();
            for (int i = 0; i < Missions.MaxSteps + 5; i++)
            {
                var m = Add(p, "coins", 1);
                m.Progress = 1;
                var grant = Missions.Claim(p, m);
                Assert.IsNotNull(grant, "au plafond, la mission donne quand même ses pièces");
            }
            Assert.AreEqual(Missions.MaxSteps, p.MultiplierSteps);
            Assert.AreEqual(3f, p.ScoreMultiplier, 1e-5f);

            Missions.Refresh(p, Today + 100);
            p.ApplyRun(new RunReport { Score = 0 });
            p.Sanitize();
            Assert.AreEqual(3f, p.ScoreMultiplier, 1e-5f, "ne pas jouer ne fait rien perdre");
        }

        [Test]
        public void Sanitize_RepairsBrokenMissions()
        {
            var p = new PlayerProfile { MultiplierSteps = 99, MissionsClaimed = -3 };
            p.ActiveMissions.Add(null);
            p.ActiveMissions.Add(new MissionState { Template = "inconnue", Target = 3 });
            p.ActiveMissions.Add(new MissionState { Template = "coins", Target = 0 });
            var ok = new MissionState { Template = "coins", Target = 50, Progress = 900, Tier = 7 };
            p.ActiveMissions.Add(ok);
            p.Sanitize();
            CollectionAssert.AreEqual(new[] { ok }, p.ActiveMissions);
            Assert.AreEqual(50, ok.Progress);
            Assert.AreEqual(2, ok.Tier);
            Assert.AreEqual(Missions.MaxSteps, p.MultiplierSteps);
            Assert.AreEqual(0, p.MissionsClaimed);
        }

        [Test]
        public void Texts_AreReadable()
        {
            Assert.AreEqual("Ramasse 120 pièces", new MissionState { Template = "coins", Target = 120 }.Text);
            Assert.AreEqual("Réussis un backflip", new MissionState { Template = "backflips", Target = 1 }.Text);
            Assert.AreEqual("Parcours 3,5 km au total", new MissionState { Template = "distance", Target = 3500 }.Text);
            Assert.AreEqual("Parcours 700 m d'une traite en Sans fin", new MissionState { Template = "endless", Target = 700 }.Text);
            Assert.AreEqual("Marque 15 000 points en une partie", new MissionState { Template = "score", Target = 15000 }.Text);
            Assert.AreEqual("Atteins un combo x5", new MissionState { Template = "combo", Target = 5 }.Text);
        }

        // ------------------------------------------------------------------ Score

        [Test]
        public void ScoreMultiplier_AppliesToEveryPoint_WithoutLosingFractions()
        {
            var plain = new ScoreTracker();
            var boosted = new ScoreTracker { ScoreMultiplier = 1.5f };
            var landing = new LandingResult { AirTime = 1f, SpinDegrees = 360, Quality = LandingQuality.Good };
            int trick = plain.OnLanding(landing, false).Value.Points;
            Assert.AreEqual((int)System.MathF.Round(trick * 1.5f), boosted.OnLanding(landing, false).Value.Points);

            boosted.Reset();
            Assert.AreEqual(1.5f, boosted.ScoreMultiplier, "Reset garde le multiplicateur");
            boosted.OnCoin();
            Assert.AreEqual(15, boosted.Score);
            for (int i = 0; i < 10; i++) boosted.OnDistance(1f);
            Assert.AreEqual(15 + 15, boosted.Score, "les demi-points s'additionnent");
            Assert.AreEqual(150, boosted.AddBonus(100));

            var x11 = new ScoreTracker { ScoreMultiplier = 1.1f };
            for (int i = 0; i < 10; i++) x11.OnCoin();
            Assert.AreEqual(110, x11.Score);
            var x13 = new ScoreTracker { ScoreMultiplier = Missions.Multiplier(3) };
            x13.OnCoin();
            Assert.AreEqual(13, x13.Score, "pas d'erreur d'arrondi");
            Assert.AreEqual(1f, new ScoreTracker { ScoreMultiplier = 0.2f }.ScoreMultiplier, "jamais sous x1");
        }
    }
}
