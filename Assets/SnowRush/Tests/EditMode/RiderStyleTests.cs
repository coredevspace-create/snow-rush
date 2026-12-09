using System.Collections.Generic;
using NUnit.Framework;

namespace SnowRush.Simulation.Tests
{
    /// <summary>
    /// Couche de style du rider : des mouvements visuels qui rendent la glisse vivante, sans jamais gêner le joueur
    /// (toute commande les relâche aussitôt) ni mentir sur ce qui se passe (célébration seulement après une vraie
    /// figure posée parfaitement).
    /// </summary>
    public class RiderStyleTests
    {
        private const float Dt = 1f / 60f;

        private static RiderStyleInput Calm(float speed = 12f) => new RiderStyleInput
        {
            Phase = RiderPhase.Grounded, Speed = speed,
        };

        private static RiderStyleInput InAir(float verticalSpeed = 0f, bool tricking = false) => new RiderStyleInput
        {
            Phase = RiderPhase.Airborne, Speed = 14f, VerticalSpeed = verticalSpeed, Tricking = tricking,
        };

        private static void Run(RiderStyle s, RiderStyleInput input, float seconds)
        {
            for (float t = 0f; t < seconds; t += Dt) s.Step(input, Dt);
        }

        private static LandingResult Landing(LandingQuality q, int spin = 0, int flips = 0, float grabTime = 0f,
                                             float airTime = 0.8f, float impact = 2f, bool smallHop = false)
            => new LandingResult
            {
                Quality = q, SpinDegrees = spin, Flips = flips, GrabTime = grabTime, AirTime = airTime,
                ImpactSpeed = impact, IsSmallHop = smallHop,
            };

        [Test]
        public void GlidingStraight_StartsVariedMoves_ThatEndOnTheirOwn()
        {
            var s = new RiderStyle();
            var seen = new List<GlideStyle>();
            var previous = GlideStyle.None;
            float maxWeight = 0f;
            for (float t = 0f; t < 90f; t += Dt)
            {
                s.Step(Calm(), Dt);
                Assert.That(s.GlideWeight, Is.InRange(0f, 1f));
                maxWeight = System.Math.Max(maxWeight, s.GlideWeight);
                if (s.Glide != GlideStyle.None && s.Glide != previous)
                {
                    if (seen.Count > 0) Assert.That(s.Glide, Is.Not.EqualTo(seen[seen.Count - 1]), "jamais deux fois le même de suite");
                    seen.Add(s.Glide);
                }
                if (s.Glide == GlideStyle.None) Assert.That(s.GlideWeight, Is.EqualTo(0f));
                previous = s.Glide;
            }
            Assert.That(seen.Count, Is.GreaterThanOrEqualTo(10), "un mouvement toutes les 3 à 6 s environ");
            Assert.That(new HashSet<GlideStyle>(seen).Count, Is.EqualTo(4), "les quatre mouvements apparaissent");
            Assert.That(maxWeight, Is.EqualTo(1f).Within(1e-3f));
        }

        [Test]
        public void FirstMove_WaitsForAFewSecondsOfStraightGliding()
        {
            var s = new RiderStyle();
            Run(s, Calm(), RiderStyle.FirstGlideDelay - 0.1f);
            Assert.That(s.Glide, Is.EqualTo(GlideStyle.None));
            Run(s, Calm(), 0.2f);
            Assert.That(s.Glide, Is.Not.EqualTo(GlideStyle.None));
        }

        [Test]
        public void NoGroundMove_WhileTurningBrakingTooSlowTooFastOrFlying()
        {
            var turning = Calm(); turning.Steer = 0.6f;
            var carving = Calm(); carving.Carve = 0.7f;
            var braking = Calm(); braking.Brake = 0.5f;
            var skidding = Calm(); skidding.Skid = 0.6f;
            var slow = Calm(1f);
            var fast = Calm(30f);
            foreach (var input in new[] { turning, carving, braking, skidding, slow, fast, InAir() })
            {
                var s = new RiderStyle();
                for (float t = 0f; t < 20f; t += Dt)
                {
                    s.Step(input, Dt);
                    Assert.That(s.Glide, Is.EqualTo(GlideStyle.None));
                }
            }
        }

        [Test]
        public void AnyPlayerCommand_ReleasesTheMoveAtOnce()
        {
            var s = new RiderStyle();
            while (s.GlideWeight < 1f) s.Step(Calm(), Dt);
            var steer = Calm(); steer.Steer = -0.8f;
            Run(s, steer, RiderStyle.ReleaseTime + 2f * Dt);
            Assert.That(s.GlideWeight, Is.EqualTo(0f));
            Assert.That(s.Glide, Is.EqualTo(GlideStyle.None));

            // Un saut relâche aussi le mouvement en cours.
            var j = new RiderStyle();
            while (j.GlideWeight < 1f) j.Step(Calm(), Dt);
            j.Jumped();
            Run(j, InAir(), RiderStyle.ReleaseTime + 2f * Dt);
            Assert.That(j.GlideWeight, Is.EqualTo(0f));
        }

        [Test]
        public void AfterALanding_TheRiderStaysFocusedForAMoment()
        {
            var s = new RiderStyle();
            Run(s, Calm(), 2f);                      // presque prêt pour un premier mouvement
            s.Landed(Landing(LandingQuality.Good));
            Run(s, Calm(), RiderStyle.AfterLandingCalm - 0.1f);
            Assert.That(s.Glide, Is.EqualTo(GlideStyle.None));
        }

        [Test]
        public void JumpWithoutTrick_GetsAStyle_ThatIsGoneRightAfterLanding()
        {
            var s = new RiderStyle();
            var styles = new HashSet<AirStyle>();
            for (int jump = 0; jump < 12; jump++)
            {
                s.Jumped();
                Assert.That(s.Air, Is.Not.EqualTo(AirStyle.None));
                styles.Add(s.Air);
                float peak = 0f;
                for (float t = 0f; t < 1.2f; t += Dt)
                {
                    s.Step(InAir(t < 0.6f ? 2f : -6f), Dt);
                    Assert.That(s.AirWeight, Is.InRange(0f, 1f));
                    peak = System.Math.Max(peak, s.AirWeight);
                    // Le shifty revient dans l'axe avant une réception normale.
                    if (s.Air == AirStyle.Shifty && t > RiderStyle.ShiftyStart + RiderStyle.ShiftyDuration + 0.05f)
                        Assert.That(s.AirWeight, Is.LessThan(0.05f));
                }
                Assert.That(peak, Is.GreaterThan(0.9f), s.Air.ToString());
                s.Landed(Landing(LandingQuality.Good));
                Run(s, Calm(), 0.15f);
                Assert.That(s.AirWeight, Is.EqualTo(0f));
            }
            Assert.That(styles.Count, Is.EqualTo(3));
        }

        [Test]
        public void TrickInput_CancelsTheAirStyle_ForTheWholeJump()
        {
            var s = new RiderStyle();
            s.Jumped();
            Run(s, InAir(1f), 0.3f);
            Run(s, InAir(1f, tricking: true), 0.15f);
            Assert.That(s.AirWeight, Is.EqualTo(0f));
            Run(s, InAir(1f), 0.5f);
            Assert.That(s.AirWeight, Is.EqualTo(0f), "le style ne revient pas pendant ce saut");
        }

        [Test]
        public void Cheer_OnlyAfterAPerfectlyLandedTrick()
        {
            Assert.That(RiderStyle.DeservesCheer(Landing(LandingQuality.Perfect, spin: 360)), Is.True);
            Assert.That(RiderStyle.DeservesCheer(Landing(LandingQuality.Perfect, flips: 1)), Is.True);
            Assert.That(RiderStyle.DeservesCheer(Landing(LandingQuality.Perfect, grabTime: 0.5f)), Is.True);
            Assert.That(RiderStyle.DeservesCheer(Landing(LandingQuality.Perfect, airTime: 1.5f)), Is.True);
            Assert.That(RiderStyle.DeservesCheer(Landing(LandingQuality.Good, spin: 720)), Is.False);
            Assert.That(RiderStyle.DeservesCheer(Landing(LandingQuality.Sloppy, spin: 360)), Is.False);
            Assert.That(RiderStyle.DeservesCheer(Landing(LandingQuality.Perfect)), Is.False, "petit saut droit");
            Assert.That(RiderStyle.DeservesCheer(Landing(LandingQuality.Perfect, spin: 360, smallHop: true)), Is.False);

            var s = new RiderStyle();
            s.Landed(Landing(LandingQuality.Perfect, spin: 360));
            Assert.That(s.Cheer, Is.Not.EqualTo(Cheer.None));
            Run(s, Calm(), RiderStyle.CheerDelay - 0.05f);
            Assert.That(s.CheerWeight, Is.EqualTo(0f), "le temps d'amortir la réception");
            float peak = 0f;
            for (float t = 0f; t < RiderStyle.CheerDuration + 0.2f; t += Dt)
            {
                s.Step(Calm(), Dt);
                peak = System.Math.Max(peak, s.CheerWeight);
            }
            Assert.That(peak, Is.GreaterThan(0.95f));
            Assert.That(s.Cheer, Is.EqualTo(Cheer.None));
            Assert.That(s.CheerWeight, Is.EqualTo(0f));

            var big = new RiderStyle();
            big.Landed(Landing(LandingQuality.Perfect, spin: 720));
            Assert.That(big.Cheer, Is.EqualTo(Cheer.ArmsUp));
        }

        [Test]
        public void Cheer_StopsOnAJumpOrACrash()
        {
            var s = new RiderStyle();
            s.Landed(Landing(LandingQuality.Perfect, flips: 1));
            Run(s, Calm(), 0.6f);
            Assert.That(s.CheerWeight, Is.GreaterThan(0.5f));
            s.Jumped();
            Run(s, InAir(3f), 0.2f);
            Assert.That(s.Cheer, Is.EqualTo(Cheer.None));

            var c = new RiderStyle();
            c.Landed(Landing(LandingQuality.Perfect, flips: 1));
            Run(c, Calm(), 0.6f);
            c.Step(new RiderStyleInput { Phase = RiderPhase.Crashed }, Dt);
            Assert.That(c.CheerWeight, Is.EqualTo(0f));
            Assert.That(c.Cheer, Is.EqualTo(Cheer.None));
        }

        [Test]
        public void HandTouch_OnBigLandingsOnly_AndBriefly()
        {
            Assert.That(RiderStyle.DeservesHandTouch(Landing(LandingQuality.Good, impact: 6f)), Is.True);
            Assert.That(RiderStyle.DeservesHandTouch(Landing(LandingQuality.Perfect, airTime: 1.4f)), Is.True);
            Assert.That(RiderStyle.DeservesHandTouch(Landing(LandingQuality.Good, impact: 2f, airTime: 0.6f)), Is.False);
            Assert.That(RiderStyle.DeservesHandTouch(Landing(LandingQuality.Sloppy, impact: 8f)), Is.False, "moulinets à la place");

            var s = new RiderStyle();
            s.Landed(Landing(LandingQuality.Good, impact: 6f));
            float peak = 0f;
            for (float t = 0f; t < RiderStyle.HandTouchDuration + 0.05f; t += Dt)
            {
                s.Step(Calm(), Dt);
                Assert.That(s.HandTouch, Is.InRange(0f, 1f));
                peak = System.Math.Max(peak, s.HandTouch);
            }
            Assert.That(peak, Is.EqualTo(1f).Within(1e-3f));
            Assert.That(s.HandTouch, Is.EqualTo(0f));
        }

        [Test]
        public void Cheer_WaitsForTheHandToLeaveTheSnow()
        {
            var s = new RiderStyle();
            s.Landed(Landing(LandingQuality.Perfect, spin: 540, impact: 6f));
            for (float t = 0f; t < 2f; t += Dt)
            {
                s.Step(Calm(), Dt);
                if (s.HandTouch > 0.2f) Assert.That(s.CheerWeight, Is.LessThan(0.2f));
            }
        }

        [Test]
        public void Preload_BuildsUpOnAKicker_AndReleasesAtTakeoff()
        {
            var s = new RiderStyle();
            var ramp = Calm(); ramp.VerticalSpeed = 5f;
            Run(s, ramp, 0.3f);
            Assert.That(s.Preload, Is.GreaterThan(0.9f));
            s.Jumped();
            Run(s, InAir(4f), 0.12f);
            Assert.That(s.Preload, Is.EqualTo(0f));
            Run(s, Calm(), 0.5f);
            Assert.That(s.Preload, Is.EqualTo(0f), "pas de charge sur le plat");
        }

        [Test]
        public void SameRun_SameStyle()
        {
            var a = new RiderStyle();
            var b = new RiderStyle();
            for (int i = 0; i < 6000; i++)
            {
                var input = i % 900 < 600 ? Calm() : InAir(i % 900 < 750 ? 2f : -5f);
                if (i % 900 == 600) { a.Jumped(); b.Jumped(); }
                if (i % 900 == 0 && i > 0)
                {
                    var l = Landing(LandingQuality.Perfect, spin: 360, impact: 5f);
                    a.Landed(l); b.Landed(l);
                }
                a.Step(input, Dt);
                b.Step(input, Dt);
                Assert.That(a.Glide, Is.EqualTo(b.Glide));
                Assert.That(a.GlideWeight, Is.EqualTo(b.GlideWeight));
                Assert.That(a.Air, Is.EqualTo(b.Air));
                Assert.That(a.AirWeight, Is.EqualTo(b.AirWeight));
                Assert.That(a.Cheer, Is.EqualTo(b.Cheer));
                Assert.That(a.HandTouch, Is.EqualTo(b.HandTouch));
            }
        }
    }
}
