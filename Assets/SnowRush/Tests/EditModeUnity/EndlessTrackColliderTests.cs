using System.Collections.Generic;
using NUnit.Framework;
using SnowRush.Level;
using SnowRush.Simulation;
using UnityEngine;

namespace SnowRush.Tests
{
    /// <summary>
    /// Tests à lancer dans Unity (Window > General > Test Runner > EditMode) : la neige de la piste générée est bien
    /// trouvée par un raycast Unity au départ, pour chaque carte et chaque mode joué sur la piste générée, y compris après
    /// un pas de physique et après le recyclage des segments. C'est le scénario de la chute au départ (raycasts du rider
    /// qui ne trouvaient pas la neige) : si l'un de ces tests échoue, le message dit ce que Unity voit du segment.
    /// </summary>
    public class EndlessTrackColliderTests
    {
        private static readonly Vector3 Origin = new Vector3(7000f, 0f, 0f); // comme dans la scène générée

        private GameObject _go;
        private EndlessTrack _track;
#if UNITY_2022_2_OR_NEWER
        private SimulationMode _previousMode;
#else
        private bool _previousAuto;
#endif

        public static IEnumerable<TestCaseData> GeneratedTracks()
        {
            foreach (var map in MapCatalog.All)
            {
                if (map.Course == null) continue;
                yield return new TestCaseData(map.Id, false).SetName($"Ground_{map.Id}_SansFin");
                if (map.GeneratedDescente) yield return new TestCaseData(map.Id, true).SetName($"Ground_{map.Id}_Descente");
            }
        }

        [SetUp]
        public void SetUp()
        {
            // Pas de physique manuels (Physics.Simulate). Aucun Rigidbody dans le projet : rien d'autre ne bouge.
#if UNITY_2022_2_OR_NEWER
            _previousMode = Physics.simulationMode;
            Physics.simulationMode = SimulationMode.Script;
#else
            _previousAuto = Physics.autoSimulation;
            Physics.autoSimulation = false;
#endif
            _go = new GameObject("EndlessTrack (test)");
            _go.transform.position = Origin;
            _track = _go.AddComponent<EndlessTrack>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_go != null) Object.DestroyImmediate(_go);
#if UNITY_2022_2_OR_NEWER
            Physics.simulationMode = _previousMode;
#else
            Physics.autoSimulation = _previousAuto;
#endif
        }

        [TestCaseSource(nameof(GeneratedTracks))]
        public void StartGround_IsFoundByRaycast_AfterAPhysicsStep_AndAfterRecycling(MapId mapId, bool descente)
        {
            var map = MapCatalog.Get(mapId);
            _track.SetCourse(map.Seed, map.CourseFor(descente));
            _track.Visible = true;
            _track.ResetRun();

            AssertSnowUnderStart("juste après la construction");

            Physics.Simulate(0.02f);
            AssertSnowUnderStart("après un pas de physique");

            // Le rider part loin devant, puis nouvelle partie : les segments sont rendus à la réserve puis réutilisés.
            _track.FocusZ = 600f;
            _track.ResetRun();
            Physics.Simulate(0.02f);
            AssertSnowUnderStart("après recyclage des segments");
        }

        private void AssertSnowUnderStart(string when)
        {
            float z = EndlessTrack.StartZ;
            float x = _track.Course.CenterX(z);
            Vector3 snow = _track.SurfacePoint(x, z);
            bool hit = Physics.Raycast(snow + Vector3.up * 1.5f, Vector3.down, out var info, 50f, ~0, QueryTriggerInteraction.Ignore);
            Assert.IsTrue(hit, $"{when} : aucun collider sous le départ. {_track.DescribeGround(snow)}");
            Assert.AreEqual(snow.y, info.point.y, 0.1f, $"{when} : touché « {info.collider.name} » à la mauvaise hauteur. " +
                                                         _track.DescribeGround(snow));
            Assert.IsInstanceOf<MeshCollider>(info.collider, $"{when} : touché « {info.collider.name} » au lieu de la neige");

            // Le point de départ du jeu est posé sur cette neige.
            Assert.AreEqual(info.point.y + 0.1f, _track.StartPosition.y, 0.02f, when + " : point de départ");
        }
    }
}
