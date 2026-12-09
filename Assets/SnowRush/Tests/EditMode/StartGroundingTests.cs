using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;

namespace SnowRush.Simulation.Tests
{
    /// <summary>
    /// Départ d'une partie : pour chaque carte et chaque mode joués sur la piste générée, le rider est posé sur la neige
    /// dès le départ, y reste et ne tombe pas pendant les premières secondes ; de même après une réapparition. Le sol est
    /// celui que le jeu garde en secours sous la piste générée (<see cref="CourseGround"/>), placé comme dans la scène.
    /// La Descente des ALPES se joue sur la piste faite à la main de la scène Unity : elle n'est pas dans ces cas.
    /// Immunité du départ : ni choc ni réception ratée ne font tomber pendant <see cref="SnowboardPhysicsConfig.RespawnImmunity"/>.
    /// </summary>
    public class StartGroundingTests
    {
        /// <summary>Origine de la piste générée dans la scène (PlaygroundSceneBuilder).</summary>
        private static readonly Vector3 TrackOrigin = new Vector3(7000f, 0f, 0f);
        private const float Dt = 1f / 120f;

        public static IEnumerable<TestCaseData> GeneratedStarts()
        {
            foreach (var map in MapCatalog.All)
            {
                if (map.Course == null) continue; // carte sans piste (BIENTÔT)
                yield return new TestCaseData(map.Id, false).SetName($"Start_{map.Id}_SansFin");
                if (map.GeneratedDescente) yield return new TestCaseData(map.Id, true).SetName($"Start_{map.Id}_Descente");
            }
        }

        [TestCaseSource(nameof(GeneratedStarts))]
        public void Start_PutsTheRiderOnTheSnow_AndHeStaysUp(MapId mapId, bool descente)
        {
            var map = MapCatalog.Get(mapId);
            var course = new EndlessCourse(map.Seed, map.CourseFor(descente));
            var ground = new CourseGround(course, TrackOrigin);
            var sim = new SnowboardPhysics(new SnowboardPhysicsConfig(), ground);

            // Comme DescentGame / EndlessTrack.StartPosition : sur l'axe, 30 cm au-dessus de la neige, 8 m/s.
            float z = EndlessCourse.RiderStartZ;
            Vector3 start = ground.SurfaceAt(TrackOrigin.X + course.CenterX(z), TrackOrigin.Z + z) + new Vector3(0f, 0.3f, 0f);
            sim.TrackHeading = course.Heading(z);
            sim.Reset(start, course.Heading(z), 8f);

            Assert.AreEqual(RiderPhase.Grounded, sim.Phase, "posé au sol dès le départ");
            Assert.AreEqual(ground.HeightAt(sim.Position.X, sim.Position.Z), sim.Position.Y, 0.01f, "sur la neige, pas au-dessus");
            Assert.IsTrue(sim.IsImmune, "immunité de départ active");

            Ride(sim, ground, course, 4f, out float startZ, out float endZ);
            Assert.Greater(endZ - startZ, 25f, "le rider descend la piste");

            // Réapparition (PlayerController.Respawn : 50 cm au-dessus du dernier point sûr, 10 m/s).
            Vector3 safe = sim.Position;
            sim.Reset(safe + new Vector3(0f, 0.5f, 0f), sim.Heading, 10f);
            Assert.AreEqual(RiderPhase.Grounded, sim.Phase, "posé au sol après une réapparition");
            Ride(sim, ground, course, 3f, out _, out _);
        }

        /// <summary>Descend sans commande : jamais de chute, jamais sous la neige, presque toujours au sol.</summary>
        private static void Ride(SnowboardPhysics sim, CourseGround ground, EndlessCourse course, float seconds,
                                 out float startZ, out float endZ)
        {
            startZ = sim.Position.Z - TrackOrigin.Z;
            int steps = (int)(seconds / Dt), grounded = 0;
            for (int i = 0; i < steps; i++)
            {
                sim.TrackHeading = course.GuidanceHeading(sim.Position.Z - TrackOrigin.Z, sim.Speed); // comme DescentGame.FollowEndless
                sim.Step(RiderInput.None, Dt);
                Assert.AreNotEqual(RiderPhase.Crashed, sim.Phase, $"chute à t = {i * Dt:0.00} s");
                float snow = ground.HeightAt(sim.Position.X, sim.Position.Z);
                Assert.GreaterOrEqual(sim.Position.Y, snow - 0.02f, $"sous la neige à t = {i * Dt:0.00} s");
                if (sim.Phase == RiderPhase.Grounded) grounded++;
            }
            Assert.Greater(grounded, steps * 8 / 10, "au sol la plupart du temps");
            endZ = sim.Position.Z - TrackOrigin.Z;
        }

        // ------------------------------------------------------------------ Sol analytique

        [Test]
        public void CourseGround_VerticalAndSlantedRays_HitTheSnow()
        {
            var course = new EndlessCourse(31415, MapCatalog.ForestCourse());
            var ground = new CourseGround(course, TrackOrigin);
            foreach (float z in new[] { 8f, 140f, 900f })
            {
                float x = TrackOrigin.X + course.CenterX(z) + 3f;
                float snow = ground.HeightAt(x, z);

                Assert.IsTrue(ground.Cast(new Vector3(x, snow + 1f, z), -SimMath.Up, 50f, out var hit));
                Assert.AreEqual(snow, hit.Point.Y, 1e-3f);
                Assert.AreEqual(1f, hit.Distance, 2e-3f);

                // Rayon le long de la normale (comme le suivi du sol), depuis 60 cm au-dessus.
                Vector3 n = ground.NormalAt(x, z);
                Vector3 p = new Vector3(x, snow, z);
                Assert.IsTrue(ground.Cast(p + n * 0.6f, -n, 0.95f, out hit));
                Assert.AreEqual(0.6f, hit.Distance, 0.01f);

                // Comme un raycast Unity : un rayon qui part sous la neige ne la touche pas ; un rayon trop court non plus.
                Assert.IsFalse(ground.Cast(new Vector3(x, snow - 0.5f, z), -SimMath.Up, 50f, out _));
                Assert.IsFalse(ground.Cast(new Vector3(x, snow + 2f, z), -SimMath.Up, 1.5f, out _));
            }
        }

        // ------------------------------------------------------------------ Immunité

        [Test]
        public void Crash_IsIgnored_DuringTheStartImmunity_ThenWorksAgain()
        {
            var sim = new SnowboardPhysics(new SnowboardPhysicsConfig(), HeightfieldProbe.Slope(12f));
            sim.Reset(new Vector3(0f, 0f, 5f), 0f, 8f);
            Assert.IsFalse(sim.Crash(CrashReason.Obstacle), "pas de chute juste après le départ");
            Assert.AreEqual(RiderPhase.Grounded, sim.Phase);

            for (int i = 0; i < 200; i++) sim.Step(RiderInput.None, Dt); // 1,67 s
            Assert.IsFalse(sim.IsImmune);
            Assert.IsTrue(sim.Crash(CrashReason.Obstacle), "après l'immunité, le choc fait tomber");
            Assert.AreEqual(RiderPhase.Crashed, sim.Phase);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void VeryHardLanding_DuringImmunity_IsNotACrash(bool immune)
        {
            var cfg = new SnowboardPhysicsConfig { RespawnImmunity = immune ? 5f : 0f };
            var probe = new SwitchableProbe { Inner = HeightfieldProbe.Slope(10f), On = false };
            var sim = new SnowboardPhysics(cfg, probe);
            sim.Reset(new Vector3(0f, 40f, 10f), 0f, 5f); // aucun sol trouvé : en l'air, 40 m au-dessus de la pente
            Assert.AreEqual(RiderPhase.Airborne, sim.Phase);
            probe.On = true;

            for (int i = 0; i < 600 && sim.Phase == RiderPhase.Airborne; i++) sim.Step(RiderInput.None, Dt);
            Assert.AreEqual(immune ? RiderPhase.Grounded : RiderPhase.Crashed, sim.Phase,
                            immune ? "réception forcée pendant l'immunité" : "sans immunité, un tel impact fait tomber");
        }

        private sealed class SwitchableProbe : IGroundProbe
        {
            public IGroundProbe Inner;
            public bool On = true;

            public bool Cast(Vector3 origin, Vector3 direction, float maxDistance, out GroundHit hit)
            {
                hit = default;
                return On && Inner.Cast(origin, direction, maxDistance, out hit);
            }
        }
    }
}
