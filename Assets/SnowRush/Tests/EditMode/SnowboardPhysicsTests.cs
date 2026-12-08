using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;

namespace SnowRush.Simulation.Tests
{
    /// <summary>
    /// Tests de comportement de la glisse. Ils vérifient la "sensation" attendue sous forme mesurable :
    /// accélération dans la pente, inertie des virages, perte de vitesse en dérapage, sauts, réceptions.
    /// </summary>
    public class SnowboardPhysicsTests
    {
        private const float Dt = 1f / 120f;

        private static SnowboardPhysics Create(IGroundProbe probe, out SnowboardPhysicsConfig cfg, float startZ = 0f, float speed = 10f)
        {
            cfg = new SnowboardPhysicsConfig();
            var sim = new SnowboardPhysics(cfg, probe);
            sim.Reset(new Vector3(0f, 5f - startZ * 0.25f, startZ), 0f, speed);
            return sim;
        }

        private static void Run(SnowboardPhysics sim, float seconds, Func<float, RiderInput> input = null)
        {
            int steps = (int)MathF.Round(seconds / Dt);
            for (int i = 0; i < steps; i++)
            {
                var inp = input != null ? input(i * Dt) : RiderInput.None;
                sim.Step(inp, Dt);
            }
        }

        [Test]
        public void Reset_SnapsRiderToGround()
        {
            var ground = HeightfieldProbe.Slope(15f);
            var sim = Create(ground, out _);
            Assert.AreEqual(RiderPhase.Grounded, sim.Phase);
            Assert.AreEqual(ground.Height(0f, 0f), sim.Position.Y, 0.01f);
        }

        [Test]
        public void Slope_AcceleratesAndStaysGrounded()
        {
            var ground = HeightfieldProbe.Slope(15f);
            var sim = Create(ground, out _, speed: 8f);
            Run(sim, 3f);
            Assert.AreEqual(RiderPhase.Grounded, sim.Phase);
            Assert.Greater(sim.Speed, 15f, "La pente doit accélérer nettement le rider.");
            Assert.AreEqual(ground.Height(sim.Position.X, sim.Position.Z), sim.Position.Y, 0.05f);
        }

        [Test]
        public void SpeedCap_IsRespectedOnLongDescent()
        {
            var ground = HeightfieldProbe.Slope(30f);
            var sim = Create(ground, out var cfg);
            Run(sim, 30f);
            Assert.LessOrEqual(sim.Speed, cfg.MaxSpeed * 1.05f);
            Assert.Greater(sim.Speed, cfg.MaxSpeed * 0.8f);
        }

        [Test]
        public void FlatGround_RiderNeverStops()
        {
            var ground = new HeightfieldProbe((x, z) => 0f);
            var sim = Create(ground, out var cfg, speed: 0f);
            Run(sim, 10f);
            Assert.AreEqual(cfg.CruiseSpeed, sim.Speed, 0.5f);
        }

        [Test]
        public void Steering_IsProgressiveNotInstant()
        {
            var ground = HeightfieldProbe.Slope(12f);
            var sim = Create(ground, out _);
            Run(sim, 0.05f, _ => new RiderInput { Steer = 0.6f });
            float early = sim.Heading;
            Run(sim, 0.45f, _ => new RiderInput { Steer = 0.6f });
            float later = sim.Heading;

            Assert.Greater(early, 0f, "La rotation doit commencer immédiatement.");
            Assert.Less(early, later * 0.15f, "La rotation doit monter en puissance (inertie).");
            Assert.Greater(sim.Position.X, 0.2f, "Diriger à droite doit déplacer le rider vers +X.");
        }

        [Test]
        public void Steering_Left_MovesTowardNegativeX()
        {
            var ground = HeightfieldProbe.Slope(12f);
            var sim = Create(ground, out _);
            Run(sim, 0.5f, _ => new RiderInput { Steer = -0.7f });
            Assert.Less(sim.LeanAngle, -5f * SimMath.Deg2Rad, "Le rider doit se pencher dans le virage.");
            Run(sim, 1f, _ => new RiderInput { Steer = -0.7f });
            Assert.Less(sim.Position.X, -1f);
        }

        [Test]
        public void Heading_IsLimitedAroundFallLine()
        {
            var ground = HeightfieldProbe.Slope(12f);
            var sim = Create(ground, out var cfg);
            Run(sim, 5f, _ => new RiderInput { Steer = 1f });
            Assert.LessOrEqual(MathF.Abs(sim.Heading) * SimMath.Rad2Deg, cfg.MaxHeadingAngle + 0.01f);
        }

        [Test]
        public void ReleasingSteer_RealignsSlowlyWithSlope()
        {
            var ground = HeightfieldProbe.Slope(12f);
            var sim = Create(ground, out _);
            Run(sim, 0.8f, _ => new RiderInput { Steer = 0.8f });
            float turned = sim.Heading;
            Run(sim, 4f);
            Assert.Less(MathF.Abs(sim.Heading), MathF.Abs(turned) * 0.5f);
        }

        [Test]
        public void HardTurn_LosesMoreSpeedThanSoftTurn()
        {
            var g1 = HeightfieldProbe.Slope(10f);
            var soft = Create(g1, out _, speed: 20f);
            var hard = Create(HeightfieldProbe.Slope(10f), out _, speed: 20f);

            // Même parcours en zigzag, seule l'amplitude change.
            Run(soft, 3f, t => new RiderInput { Steer = MathF.Sign(MathF.Sin(t * 3f)) * 0.6f });
            Run(hard, 3f, t => new RiderInput { Steer = MathF.Sign(MathF.Sin(t * 3f)) * 1f });

            Assert.Less(hard.Speed, soft.Speed - 1f, "Un virage serré doit freiner davantage.");
            Assert.Greater(hard.SkidIntensity + 0.001f, 0f);
        }

        [Test]
        public void Ollie_JumpsAndLandsCleanly()
        {
            var ground = HeightfieldProbe.Slope(12f);
            var sim = Create(ground, out _, speed: 12f);
            var landings = new List<LandingResult>();
            int jumps = 0;
            sim.Landed += r => landings.Add(r);
            sim.Jumped += _ => jumps++;

            Run(sim, 0.2f);
            sim.Step(new RiderInput { JumpPressed = true }, Dt);
            Assert.AreEqual(RiderPhase.Airborne, sim.Phase);
            Run(sim, 2f);

            Assert.AreEqual(1, jumps);
            Assert.AreEqual(1, landings.Count);
            Assert.AreEqual(RiderPhase.Grounded, sim.Phase);
            Assert.AreEqual(LandingQuality.Perfect, landings[0].Quality);
            Assert.That(landings[0].AirTime, Is.InRange(0.35f, 1.0f), "Durée de vol d'un ollie cohérente.");
        }

        [Test]
        public void JumpBuffer_AcceptsSlightlyEarlyPress()
        {
            var ground = HeightfieldProbe.Slope(12f);
            var sim = Create(ground, out _, speed: 12f);
            sim.Step(new RiderInput { JumpPressed = true }, Dt);
            Assert.AreEqual(RiderPhase.Airborne, sim.Phase);
        }

        [Test]
        public void Kicker_LaunchesRiderWithoutInput()
        {
            var ground = HeightfieldProbe.SlopeWithKicker(12f, start: 20f, length: 6f, height: 2f);
            var sim = Create(ground, out _, speed: 16f);
            float maxAir = 0f;
            sim.Landed += r => maxAir = MathF.Max(maxAir, r.AirTime);
            Run(sim, 4f);
            Assert.Greater(maxAir, 0.6f, "Le tremplin doit produire un vrai saut.");
            Assert.AreEqual(RiderPhase.Grounded, sim.Phase);
        }

        [Test]
        public void BigKicker_StraightAir_CanBePerfect()
        {
            // Le plus gros tremplin de la scène d'essai, abordé vite : une réception droite doit rester "parfaite".
            var ground = HeightfieldProbe.SlopeWithKicker(14f, start: 30f, length: 11f, height: 4.2f);
            var sim = Create(ground, out _, speed: 26f);
            LandingResult? landing = null;
            sim.Landed += r => landing ??= r;
            Run(sim, 5f);
            Assert.IsTrue(landing.HasValue);
            Assert.Greater(landing.Value.AirTime, 1.4f);
            Assert.AreEqual(LandingQuality.Perfect, landing.Value.Quality);
        }

        [Test]
        public void Spin360_WithRelease_IsAssistedToCleanLanding()
        {
            var ground = HeightfieldProbe.SlopeWithKicker(12f, start: 20f, length: 6f, height: 2.5f);
            var sim = Create(ground, out _, speed: 18f);
            LandingResult? trick = null;
            sim.Landed += r => { if (!r.IsSmallHop) trick = r; };

            // On tient le spin jusqu'à environ 300°, puis on relâche : l'assistance termine le 360.
            for (int i = 0; i < 600 && trick == null; i++)
            {
                bool spin = sim.Phase == RiderPhase.Airborne && sim.Air.SpinAngle < 300f;
                sim.Step(new RiderInput { Spin = spin ? 1f : 0f }, Dt);
            }

            Assert.IsTrue(trick.HasValue, "Le rider doit atterrir.");
            Assert.AreEqual(360, trick.Value.SpinDegrees);
            Assert.AreNotEqual(LandingQuality.Crash, trick.Value.Quality);
            Assert.IsFalse(trick.Value.Switch);
        }

        [Test]
        public void Evaluator_HalfSpin_LandsSwitch()
        {
            var cfg = new SnowboardPhysicsConfig();
            var air = new AirRotationTracker();
            air.ForceState(180f, 0f, false);
            var r = LandingEvaluator.Evaluate(air, 1f, new Vector3(0, -5, 10), SimMath.Up, cfg);
            Assert.AreEqual(LandingQuality.Perfect, r.Quality);
            Assert.IsTrue(r.Switch);
        }

        [Test]
        public void Evaluator_SidewaysLanding_IsCrash()
        {
            var cfg = new SnowboardPhysicsConfig();
            var air = new AirRotationTracker();
            air.ForceState(90f, 0f, false);
            var r = LandingEvaluator.Evaluate(air, 1f, new Vector3(0, -5, 10), SimMath.Up, cfg);
            Assert.AreEqual(LandingQuality.Crash, r.Quality);
        }

        [Test]
        public void Evaluator_HalfFlip_IsCrash_FullFlip_IsClean()
        {
            var cfg = new SnowboardPhysicsConfig();
            var air = new AirRotationTracker();
            air.ForceState(0f, 180f, false);
            Assert.AreEqual(LandingQuality.Crash, LandingEvaluator.Evaluate(air, 1.2f, new Vector3(0, -5, 10), SimMath.Up, cfg).Quality);
            air.ForceState(0f, 355f, false);
            var r = LandingEvaluator.Evaluate(air, 1.2f, new Vector3(0, -5, 10), SimMath.Up, cfg);
            Assert.AreEqual(LandingQuality.Perfect, r.Quality);
            Assert.AreEqual(1, r.Flips);
        }

        [Test]
        public void Evaluator_GrabbingAtImpact_IsSloppy()
        {
            var cfg = new SnowboardPhysicsConfig();
            var air = new AirRotationTracker();
            air.ForceState(0f, 0f, true);
            Assert.AreEqual(LandingQuality.Sloppy, LandingEvaluator.Evaluate(air, 1f, new Vector3(0, -5, 10), SimMath.Up, cfg).Quality);
        }

        [Test]
        public void Evaluator_SlightOffset_IsGoodNotPerfect()
        {
            var cfg = new SnowboardPhysicsConfig();
            var air = new AirRotationTracker();
            air.ForceState(385f, 0f, false);
            Assert.AreEqual(LandingQuality.Good, LandingEvaluator.Evaluate(air, 1f, new Vector3(0, -5, 10), SimMath.Up, cfg).Quality);
        }

        [Test]
        public void BadLanding_CrashesAndRaisesEvent()
        {
            var ground = HeightfieldProbe.SlopeWithKicker(12f, start: 20f, length: 6f, height: 2.5f);
            var sim = Create(ground, out _, speed: 18f);
            CrashReason? crash = null;
            sim.Crashed += c => crash = c;
            // Gestes de flip répétés : un double flip est lancé, bien trop long pour ce petit tremplin.
            Run(sim, 4f, _ => new RiderInput
            {
                Flip = sim.Phase == RiderPhase.Airborne && (int)(sim.TimeInPhase / 0.05f) % 2 == 0 ? 1f : 0f,
            });
            Assert.AreEqual(CrashReason.BadLanding, crash);
        }

        // ------------------------------------------------------------------ Flips engagés

        private static void StepAir(AirRotationTracker air, SnowboardPhysicsConfig cfg, float seconds, float flip = 0f, float spin = 0f)
        {
            int steps = (int)MathF.Round(seconds / Dt);
            var input = new RiderInput { Flip = flip, Spin = spin };
            for (int i = 0; i < steps; i++) air.Step(input, cfg, Dt);
        }

        private static AirRotationTracker NewFlight()
        {
            var air = new AirRotationTracker();
            air.Reset();
            return air;
        }

        [Test]
        public void Flip_OnceLaunched_GoesAllTheWayAround()
        {
            var cfg = new SnowboardPhysicsConfig();
            var air = NewFlight();
            StepAir(air, cfg, 0.05f);
            StepAir(air, cfg, 0.08f, flip: 1f);   // geste court
            Assert.IsTrue(air.IsFlipping);

            StepAir(air, cfg, 0.3f);               // geste relâché : le flip continue
            Assert.IsTrue(air.IsFlipping);
            Assert.Greater(air.FlipAngle, 100f);

            StepAir(air, cfg, 2f);
            Assert.IsFalse(air.IsFlipping);
            Assert.AreEqual(360f, air.FlipAngle, 0.001f, "Le flip s'arrête pile sur le tour complet.");
            Assert.AreEqual(0f, air.FlipRate);
        }

        [Test]
        public void Flip_CannotBePausedOrReversed()
        {
            var cfg = new SnowboardPhysicsConfig();
            var air = NewFlight();
            StepAir(air, cfg, 0.05f);
            StepAir(air, cfg, 0.1f, flip: 1f);
            float before = air.FlipAngle;
            StepAir(air, cfg, 0.2f, flip: -1f);    // geste inverse pendant le backflip
            Assert.Greater(air.FlipAngle, before, "Le flip ne repart pas en arrière.");
            StepAir(air, cfg, 2f, flip: -1f);
            Assert.AreEqual(360f, air.FlipAngle, 0.001f, "Le geste inverse ne lance pas de frontflip pendant le backflip.");
        }

        [Test]
        public void Flip_SecondSwipe_ChainsAnotherTurn_HoldingDoesNot()
        {
            var cfg = new SnowboardPhysicsConfig();
            var held = NewFlight();
            StepAir(held, cfg, 0.05f);
            StepAir(held, cfg, 3f, flip: 1f);       // geste maintenu : un seul tour
            Assert.AreEqual(360f, held.FlipAngle, 0.001f);

            var chained = NewFlight();
            StepAir(chained, cfg, 0.05f);
            StepAir(chained, cfg, 0.08f, flip: -1f);
            StepAir(chained, cfg, 0.08f);
            StepAir(chained, cfg, 0.08f, flip: -1f); // deuxième geste pendant le frontflip
            StepAir(chained, cfg, 4f);
            Assert.AreEqual(-720f, chained.FlipAngle, 0.001f, "Double frontflip.");
        }

        [Test]
        public void Flip_GestureHeldBeforeTakeoff_DoesNotTrigger()
        {
            var cfg = new SnowboardPhysicsConfig();
            var air = NewFlight();
            StepAir(air, cfg, 1f, flip: -1f);      // touche « bas » gardée depuis le sol (freinage)
            Assert.AreEqual(0f, air.FlipAngle);
            Assert.IsFalse(air.IsFlipping);
        }

        // ------------------------------------------------------------------ Freinage

        [Test]
        public void Brake_SlowsTheRiderDown_ButNeverStopsDead()
        {
            var ground = HeightfieldProbe.Slope(15f);
            var free = Create(ground, out _, speed: 22f);
            var braking = Create(ground, out var cfg, speed: 22f);
            Run(free, 2f);
            Run(braking, 2f, _ => new RiderInput { Brake = 1f });
            Assert.Greater(free.Speed, 21f);
            Assert.Less(braking.Speed, 10f, "Un freinage complet doit faire nettement ralentir.");
            Assert.Greater(braking.SkidIntensity, 0.2f, "La carre racle la neige : gerbe et posture de dérapage.");

            Run(braking, 6f, _ => new RiderInput { Brake = 1f });
            Assert.AreEqual(RiderPhase.Grounded, braking.Phase);
            Assert.Greater(braking.Speed, cfg.BrakeMinSpeed * 0.9f, "On ne s'arrête jamais net.");
            Assert.Less(braking.Speed, cfg.CruiseSpeed, "Le freinage permet de descendre sous la vitesse de croisière.");

            Run(braking, 3f);
            Assert.GreaterOrEqual(braking.Speed, cfg.CruiseSpeed * 0.95f, "Frein relâché : le rider repart.");
        }

        [Test]
        public void Speed_StaysAroundTheCap_EvenOnASteepSlope()
        {
            // Sur une pente raide, la vitesse plafonne vers 85 km/h au lieu de grimper à 130.
            var sim = Create(HeightfieldProbe.Slope(28f), out var cfg, speed: 10f);
            float max = 0f;
            for (int i = 0; i < 25 * 120; i++)
            {
                sim.Step(RiderInput.None, 1f / 120f);
                max = MathF.Max(max, sim.Speed);
            }
            Assert.AreEqual(RiderPhase.Grounded, sim.Phase);
            Assert.Less(max, cfg.MaxSpeed * 1.08f, "Le plafond doux ne doit être dépassé que de peu.");
            Assert.Greater(sim.Speed, cfg.MaxSpeed * 0.95f, "Sur une pente raide, on atteint bien le plafond.");
            Assert.Less(cfg.MaxSpeed * 3.6f, 90f, "Plafond de la descente : 70-90 km/h.");
        }

        [Test]
        public void Obstacle_Crash_SlowsRiderToStop()
        {
            var ground = HeightfieldProbe.Slope(12f);
            var sim = Create(ground, out var cfg, speed: 20f);
            Run(sim, cfg.RespawnImmunity + 0.05f); // après l'immunité du départ
            Assert.IsTrue(sim.Crash(CrashReason.Obstacle));
            Run(sim, 3f);
            Assert.AreEqual(RiderPhase.Crashed, sim.Phase);
            Assert.Less(sim.Speed, 1.5f);
        }

        [Test]
        public void Simulation_IsDeterministic()
        {
            Func<float, RiderInput> script = t => new RiderInput
            {
                Steer = MathF.Sin(t * 2f),
                JumpPressed = MathF.Abs(t - 1f) < 0.004f,
                Spin = t > 1.1f ? 1f : 0f,
            };
            var a = Create(HeightfieldProbe.Slope(14f), out _);
            var b = Create(HeightfieldProbe.Slope(14f), out _);
            Run(a, 5f, script);
            Run(b, 5f, script);
            Assert.AreEqual(a.Position, b.Position);
            Assert.AreEqual(a.Velocity, b.Velocity);
        }
    }
}
