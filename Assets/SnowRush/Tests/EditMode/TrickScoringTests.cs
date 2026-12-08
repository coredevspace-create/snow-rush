using NUnit.Framework;

namespace SnowRush.Simulation.Tests
{
    /// <summary>Score d'une descente : noms des figures, points, combo, pièces.</summary>
    public class TrickScoringTests
    {
        private static LandingResult Jump(float airTime = 1f, int spin = 0, int flips = 0, int grabs = 0, float grabTime = 0f,
                                          LandingQuality quality = LandingQuality.Good, bool smallHop = false)
            => new LandingResult
            {
                AirTime = airTime, SpinDegrees = spin, Flips = flips, GrabCount = grabs, GrabTime = grabTime,
                Quality = quality, IsSmallHop = smallHop,
            };

        [TestCase(0, 0, 0, 1f, false, "Air")]
        [TestCase(0, 0, 0, 2f, false, "Big Air")]
        [TestCase(360, 0, 0, 1f, false, "360")]
        [TestCase(-540, 0, 1, 1f, false, "540 Indy")]
        [TestCase(0, 1, 0, 1f, false, "Backflip")]
        [TestCase(0, -1, 0, 1f, false, "Frontflip")]
        [TestCase(0, 2, 0, 1f, false, "Double Backflip")]
        [TestCase(360, 1, 1, 1f, false, "360 Backflip Indy")]
        [TestCase(180, 0, 0, 1f, true, "Switch 180")]
        public void NameTrick_DescribesTheJump(int spin, int flips, int grabs, float airTime, bool fromSwitch, string expected)
        {
            Assert.AreEqual(expected, ScoreTracker.NameTrick(Jump(airTime, spin, flips, grabs), fromSwitch));
        }

        [TestCase(GrabKind.Indy, "360 Indy")]
        [TestCase(GrabKind.Mute, "360 Mute")]
        [TestCase(GrabKind.Method, "360 Method")]
        [TestCase(GrabKind.Nose, "360 Nose Grab")]
        [TestCase(GrabKind.Tail, "360 Tail Grab")]
        public void NameTrick_UsesTheMainGrab(GrabKind grab, string expected)
        {
            var jump = Jump(spin: 360, grabs: 1, grabTime: 0.5f);
            jump.Grab = grab;
            Assert.AreEqual(expected, ScoreTracker.NameTrick(jump, false));
        }

        [TestCase(0f, 0f, 0f, GrabKind.Indy)]
        [TestCase(0.8f, 0f, 0f, GrabKind.Mute)]
        [TestCase(-0.8f, 0f, 0f, GrabKind.Method)]
        [TestCase(0f, 1f, 0f, GrabKind.Tail)]
        [TestCase(0f, -1f, 0f, GrabKind.Nose)]
        [TestCase(0.8f, 0f, 300f, GrabKind.Tail)]
        [TestCase(-0.8f, 0f, -300f, GrabKind.Nose)]
        public void ChooseGrab_DependsOnTheGesture(float spin, float flip, float flipRate, GrabKind expected)
        {
            Assert.AreEqual(expected, AirRotationTracker.ChooseGrab(spin, flip, flipRate));
        }

        [Test]
        public void MainGrab_IsTheLongestHeld()
        {
            var cfg = new SnowboardPhysicsConfig();
            var air = new AirRotationTracker();
            air.Reset();
            const float dt = 1f / 120f;
            for (int i = 0; i < 24; i++) air.Step(new RiderInput { Grab = true }, cfg, dt);               // Indy 0,2 s
            for (int i = 0; i < 12; i++) air.Step(new RiderInput(), cfg, dt);                            // mains libres
            for (int i = 0; i < 60; i++) air.Step(new RiderInput { Grab = true, Spin = 0.8f }, cfg, dt); // Mute 0,5 s
            Assert.AreEqual(2, air.GrabCount);
            Assert.AreEqual(GrabKind.Mute, air.MainGrab);
            air.Step(new RiderInput(), cfg, dt);
            Assert.AreEqual(GrabKind.None, air.CurrentGrab);
            Assert.AreEqual(GrabKind.Mute, air.MainGrab, "le grab principal reste connu jusqu'à la réception");
        }

        [Test]
        public void HarderTricks_ScoreMore()
        {
            int air = ScoreTracker.BasePoints(Jump(), false);
            int spin360 = ScoreTracker.BasePoints(Jump(spin: 360), false);
            int spin720 = ScoreTracker.BasePoints(Jump(spin: 720), false);
            int flip = ScoreTracker.BasePoints(Jump(flips: 1), false);
            int doubleFlip = ScoreTracker.BasePoints(Jump(flips: 2), false);
            Assert.Less(air, spin360);
            Assert.Greater(spin720 - air, 2 * (spin360 - air), "les rotations multiples sont progressives");
            Assert.Greater(doubleFlip - air, 2 * (flip - air));
            Assert.Greater(ScoreTracker.BasePoints(Jump(spin: 360), true), spin360, "bonus switch");
        }

        [Test]
        public void SuccessfulTricks_BuildTheCombo_UpToTen()
        {
            var score = new ScoreTracker();
            var first = score.OnLanding(Jump(spin: 360), false).Value;
            Assert.AreEqual(1, first.Combo, "la première figure compte x1");
            Assert.AreEqual(2, score.Combo);

            var second = score.OnLanding(Jump(spin: 360), false).Value;
            Assert.AreEqual(2, second.Combo);
            Assert.AreEqual(first.Points * 2, second.Points);

            for (int i = 0; i < 20; i++) score.OnLanding(Jump(), false);
            Assert.AreEqual(ScoreTracker.MaxCombo, score.Combo);
        }

        [Test]
        public void PerfectLanding_IsWorthMoreThanGood()
        {
            var a = new ScoreTracker();
            var b = new ScoreTracker();
            int good = a.OnLanding(Jump(flips: 1, quality: LandingQuality.Good), false).Value.Points;
            int perfect = b.OnLanding(Jump(flips: 1, quality: LandingQuality.Perfect), false).Value.Points;
            Assert.Greater(perfect, good);
        }

        [Test]
        public void SloppyLanding_HalfPoints_AndLosesCombo()
        {
            var score = new ScoreTracker();
            score.OnLanding(Jump(), false);
            score.OnLanding(Jump(), false);
            Assert.AreEqual(3, score.Combo);

            var sloppy = score.OnLanding(Jump(flips: 1, quality: LandingQuality.Sloppy), false).Value;
            Assert.IsFalse(sloppy.ComboKept);
            Assert.AreEqual(1, sloppy.Combo);
            Assert.AreEqual(ScoreTracker.BasePoints(Jump(flips: 1), false) / 2, sloppy.Points, 1);
            Assert.AreEqual(1, score.Combo);
        }

        [Test]
        public void CrashOrSmallHop_ScoresNothing_AndCrashLosesCombo()
        {
            var score = new ScoreTracker();
            score.OnLanding(Jump(), false);
            int before = score.Score;

            Assert.IsNull(score.OnLanding(Jump(airTime: 0.2f, smallHop: true), false));
            Assert.IsNull(score.OnLanding(Jump(spin: 360, quality: LandingQuality.Crash), false));
            Assert.AreEqual(before, score.Score);

            score.OnCrash();
            Assert.AreEqual(1, score.Combo);
            Assert.AreEqual(1, score.CrashCount);
        }

        [Test]
        public void Combo_ExpiresOnlyOnTheGround()
        {
            var score = new ScoreTracker { ComboWindow = 5f };
            score.OnLanding(Jump(), false);
            Assert.AreEqual(2, score.Combo);

            score.Tick(10f, grounded: false);
            Assert.AreEqual(2, score.Combo, "un long vol ne fait pas perdre le combo");

            score.Tick(4f, grounded: true);
            Assert.AreEqual(2, score.Combo);
            score.Tick(1.5f, grounded: true);
            Assert.AreEqual(1, score.Combo);
        }

        [Test]
        public void EndlessLadder_Goes1_2_3_5_10()
        {
            var score = new ScoreTracker { ComboLadder = ScoreTracker.EndlessLadder };
            Assert.AreEqual(1, score.Combo);
            Assert.AreEqual(2, score.NextCombo);
            var seen = new System.Collections.Generic.List<int>();
            for (int i = 0; i < 6; i++)
            {
                var award = score.OnLanding(Jump(spin: 180), false).Value;
                seen.Add(award.Combo);
            }
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 5, 10, 10 }, seen, "multiplicateur appliqué à chaque figure");
            Assert.AreEqual(10, score.Combo);
            Assert.AreEqual(10, score.PeakCombo);

            score.OnCrash();
            Assert.AreEqual(1, score.Combo, "une chute fait retomber à x1");
            score.OnLanding(Jump(), false);
            score.OnLanding(Jump(), false);
            Assert.AreEqual(3, score.Combo);
            score.OnLanding(Jump(quality: LandingQuality.Sloppy), false);
            Assert.AreEqual(1, score.Combo, "une réception ratée aussi");
            Assert.AreEqual(10, score.PeakCombo, "le record de combo reste acquis");

            score.Reset();
            Assert.AreEqual(1, score.Combo);
            Assert.AreEqual(1, score.PeakCombo);
            CollectionAssert.AreEqual(ScoreTracker.EndlessLadder, score.ComboLadder, "Reset garde l'échelle");
        }

        [Test]
        public void ChangingLadder_ResetsTheCombo()
        {
            var score = new ScoreTracker();
            score.OnLanding(Jump(), false);
            score.OnLanding(Jump(), false);
            Assert.AreEqual(3, score.Combo);
            score.ComboLadder = ScoreTracker.EndlessLadder;
            Assert.AreEqual(1, score.Combo);
            score.ComboLadder = null;
            CollectionAssert.AreEqual(ScoreTracker.DescenteLadder, score.ComboLadder, "échelle vide → Descente");
        }

        [Test]
        public void Distance_ScoresOnePointPerMeter_TimesCombo()
        {
            var score = new ScoreTracker { ComboLadder = ScoreTracker.EndlessLadder };
            Assert.AreEqual(0, score.OnDistance(0.6f));
            Assert.AreEqual(1, score.OnDistance(0.6f), "les fractions de mètre s'additionnent");
            Assert.AreEqual(0, score.OnDistance(-5f), "reculer ne fait rien perdre ni gagner");
            Assert.AreEqual(10, score.OnDistance(10f));
            int before = score.Score;

            score.OnLanding(Jump(), false);
            score.OnLanding(Jump(), false);
            score.OnLanding(Jump(), false);
            Assert.AreEqual(5, score.Combo);
            int tricks = score.Score - before;
            Assert.AreEqual(100, score.OnDistance(20f), "x5 : 20 m = 100 points");
            Assert.AreEqual(before + tricks + 100, score.Score);
            Assert.AreEqual(111, score.DistancePoints);
        }

        [Test]
        public void Coins_AndBonus_AddToScore()
        {
            var score = new ScoreTracker();
            score.OnCoin();
            score.OnCoin();
            Assert.AreEqual(2, score.Coins);
            Assert.AreEqual(2 * ScoreTracker.CoinValue, score.Score);
            Assert.AreEqual(500, score.AddBonus(500));
            Assert.AreEqual(0, score.AddBonus(-20));
            Assert.AreEqual(2 * ScoreTracker.CoinValue + 500, score.Score);

            score.Reset();
            Assert.AreEqual(0, score.Score);
            Assert.AreEqual(1, score.Combo);
        }
    }
}
