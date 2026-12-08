using System;
using NUnit.Framework;

namespace SnowRush.Simulation.Tests
{
    /// <summary>Cartes : catalogue, pistes générées de FORÊT et NUIT, Descente avec arrivée.</summary>
    public class MapCatalogTests
    {
        private const int CoinsPerKicker = 7;

        private static EndlessCourse CourseOf(MapId id, bool withFinish)
        {
            var map = MapCatalog.Get(id);
            var config = map.Course();
            if (withFinish) config.FinishZ = 8f + map.DescenteLength;
            return new EndlessCourse(map.Seed, config);
        }

        [Test]
        public void Catalog_HasUniqueIds_AndOnlyRealMapsArePlayable()
        {
            var seen = new System.Collections.Generic.HashSet<MapId>();
            foreach (var m in MapCatalog.All)
            {
                Assert.IsTrue(seen.Add(m.Id), "carte en double : " + m.Id);
                Assert.IsFalse(string.IsNullOrEmpty(m.Name));
                Assert.IsFalse(string.IsNullOrEmpty(m.Image));
                if (m.Available) Assert.IsNotNull(m.Course, m.Name + " : une carte jouable a une piste");
            }
            Assert.IsFalse(MapCatalog.Get(MapId.GrandSommet).Available, "GRAND SOMMET reste « BIENTÔT »");
            Assert.AreEqual(MapId.Alpes, MapCatalog.Playable((int)MapId.GrandSommet).Id);
            Assert.AreEqual(MapId.Alpes, MapCatalog.Playable(99).Id);
            Assert.AreEqual(MapId.Foret, MapCatalog.Playable((int)MapId.Foret).Id);
            Assert.IsTrue(MapCatalog.Get(MapId.Nuit).ForceNight);
            Assert.IsFalse(MapCatalog.Get(MapId.Foret).ForceNight);
            Assert.IsFalse(MapCatalog.Get(MapId.Alpes).GeneratedDescente, "la Descente des Alpes est la piste faite à la main");
            Assert.IsTrue(MapCatalog.Get(MapId.Foret).GeneratedDescente);
            Assert.IsTrue(MapCatalog.Get(MapId.Nuit).GeneratedDescente);
        }

        [TestCase(MapId.Foret)]
        [TestCase(MapId.Nuit)]
        public void GeneratedMaps_KeepTheCorridorFreeAndTheKickersOnTheTrack(MapId id)
        {
            var course = CourseOf(id, withFinish: false);
            var c = course.Config;
            var seg = new EndlessSegment();
            for (int k = 0; k < 160; k++)
            {
                course.Generate(k, seg);
                foreach (var o in seg.Obstacles)
                {
                    float gap = MathF.Abs(o.X - course.CorridorX(o.Z)) - o.Radius;
                    Assert.GreaterOrEqual(gap, course.CorridorHalfWidth(o.Z) - 1e-3f, $"{id} segment {k} : obstacle dans le couloir");
                }
                if (seg.HasKicker)
                    Assert.LessOrEqual(MathF.Abs(seg.Kicker.X - course.CenterX(seg.Kicker.Z)) + seg.Kicker.Width * 0.5f,
                                       c.RideHalfWidth, $"{id} : tremplin sur la zone praticable");
            }
            // Le couloir libre reste sur la zone praticable.
            for (float z = 0f; z < 8000f; z += 5f)
                Assert.LessOrEqual(MathF.Abs(course.CorridorX(z) - course.CenterX(z)) + course.CorridorHalfWidth(z),
                                   c.RideHalfWidth, $"{id} : couloir hors de la piste à {z} m");
            Assert.Less(c.MeshHalfWidth, 110f, "le maillage détaillé s'arrête avant le relief");
            Assert.Greater(c.TrackHalfWidth, c.RideHalfWidth);
            Assert.Greater(c.MeshHalfWidth, c.TrackHalfWidth);
        }

        [Test]
        public void Forest_IsASlalomBetweenTrees()
        {
            var alpes = CourseOf(MapId.Alpes, withFinish: false);
            var forest = CourseOf(MapId.Foret, withFinish: false);
            int alpesTrees = TrackTrees(alpes, 30), forestTrees = TrackTrees(forest, 30);
            Assert.Greater(forestTrees, alpesTrees * 2, $"FORÊT : {forestTrees} sapins sur la piste, ALPES : {alpesTrees}");
            Assert.Less(forest.Config.RideHalfWidth, alpes.Config.RideHalfWidth, "piste plus étroite");
            Assert.Less(forest.SpeedCapKmh(0f), alpes.SpeedCapKmh(0f), "un peu moins rapide");
        }

        [TestCase(MapId.Foret)]
        [TestCase(MapId.Nuit)]
        public void Descente_StopsTheContentBeforeTheFinish_AndCountsItsCoins(MapId id)
        {
            var course = CourseOf(id, withFinish: true);
            var c = course.Config;
            Assert.IsTrue(course.HasFinish);
            var seg = new EndlessSegment();
            int coins = 0, kickers = 0, bankAfterFinish = 0;
            int last = EndlessCourse.SegmentIndex(c.FinishZ + 200f, c.SegmentLength);
            for (int k = 0; k <= last; k++)
            {
                course.Generate(k, seg);
                foreach (var o in seg.Obstacles)
                {
                    if (o.OnBank)
                    {
                        if (o.Z > c.FinishZ) bankAfterFinish++;
                        continue;
                    }
                    Assert.Less(o.Z, c.FinishZ - c.FinishClearance, $"{id} : obstacle sur la ligne d'arrivée");
                }
                foreach (var coin in seg.Coins)
                {
                    Assert.Less(coin.Z, c.FinishZ - c.FinishClearance, $"{id} : pièce après l'arrivée");
                    coins++;
                }
                if (seg.HasKicker)
                {
                    Assert.Less(seg.Kicker.ZoneEnd, c.FinishZ - c.FinishClearance, $"{id} : réception sur la ligne d'arrivée");
                    kickers++;
                }
            }
            Assert.Greater(bankAfterFinish, 0, "la forêt continue après l'arrivée (on y freine)");
            Assert.Greater(kickers, 3, "des tremplins sur la Descente");
            Assert.AreEqual(coins + kickers * CoinsPerKicker, course.CountCoins(CoinsPerKicker));
            Assert.Greater(coins, 60, "des pièces tout au long de la Descente");
        }

        [Test]
        public void Descente_IsTheStartOfTheEndlessCourse()
        {
            // Même carte : la Descente reprend le début du Sans fin à l'identique, jusqu'à la zone de l'arrivée.
            var finite = CourseOf(MapId.Foret, withFinish: true);
            var endless = CourseOf(MapId.Foret, withFinish: false);
            var a = new EndlessSegment();
            var b = new EndlessSegment();
            int lastFull = (int)((finite.Config.FinishZ - finite.Config.FinishClearance - 90f) / finite.SegmentLength);
            for (int k = 0; k < lastFull; k++)
            {
                finite.Generate(k, a);
                endless.Generate(k, b);
                Assert.AreEqual(b.Obstacles.Count, a.Obstacles.Count, "segment " + k);
                Assert.AreEqual(b.Coins.Count, a.Coins.Count, "segment " + k);
                Assert.AreEqual(b.HasKicker, a.HasKicker, "segment " + k);
            }
            Assert.AreEqual(0, endless.CountCoins(CoinsPerKicker), "pas de total sans arrivée");
            Assert.AreEqual(finite.Height(3f, 500f), endless.Height(3f, 500f), "même relief");
        }

        private static int TrackTrees(EndlessCourse course, int segments)
        {
            var seg = new EndlessSegment();
            int n = 0;
            for (int k = 0; k < segments; k++)
            {
                course.Generate(k, seg);
                foreach (var o in seg.Obstacles)
                    if (!o.OnBank && o.Kind == EndlessObstacleKind.Tree) n++;
            }
            return n;
        }
    }
}
