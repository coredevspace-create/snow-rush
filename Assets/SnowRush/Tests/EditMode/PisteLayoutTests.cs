using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;

namespace SnowRush.Simulation.Tests
{
    /// <summary>
    /// Petites pistes dessinées (verte, bleue, rouge, noire) : tracé exact et bouclé, neige qui descend dans le sens de la
    /// piste et à plat en travers, largeurs gardées dans les virages, contenu à sa place, relief lointain sous la piste,
    /// et un rider qui suit l'axe va au bout de chacune sans tomber, avant le temps de référence.
    /// </summary>
    public class PisteLayoutTests
    {
        private static readonly Vector3 TrackOrigin = new Vector3(7000f, 0f, 0f);

        public static IEnumerable<TestCaseData> Pistes()
        {
            foreach (var id in MapCatalog.Pistes) yield return new TestCaseData(id).SetName("Piste_" + id);
        }

        private static EndlessCourse CourseOf(MapId id, bool descente = true)
        {
            var map = MapCatalog.Get(id);
            return new EndlessCourse(map.Seed, map.CourseFor(descente));
        }

        /// <summary>Piste dessinée sans bruit ni bosses : seules la pente, les virages et les berges façonnent la neige.</summary>
        private static EndlessCourse Smooth(MapId id)
        {
            var map = MapCatalog.Get(id);
            var config = map.CourseFor(true);
            var legs = new PisteLeg[config.Layout.LegCount];
            for (int i = 0; i < legs.Length; i++)
            {
                legs[i] = config.Layout.Leg(i);
                legs[i].Rollers = 0f;
            }
            config.Layout = new PisteLayout(legs);
            config.NoiseAmplitude = 0f;
            return new EndlessCourse(map.Seed, config);
        }

        // ------------------------------------------------------------------ Tracé

        [TestCaseSource(nameof(Pistes))]
        public void Integrals_MatchABruteForceSum(MapId id)
        {
            var layout = CourseOf(id).Layout;
            const float dz = 0.01f;
            double center = 0, height = 0, arc = 0;
            float z = 0f;
            for (int i = 0; z < layout.Period * 1.5f; i++)
            {
                float m = z + dz * 0.5f;
                double heading = layout.Heading(m);
                center += Math.Tan(heading) * dz;
                height -= layout.Gradient(m) / Math.Cos(heading) * dz;
                arc += 1.0 / Math.Cos(heading) * dz;
                z = (i + 1) * dz;
                if ((i + 1) % 5000 != 0) continue; // tous les 50 m
                Assert.AreEqual(center, layout.CenterX(z), 0.05, $"axe à z = {z:0}");
                Assert.AreEqual(height, layout.BaseHeight(z), 0.05, $"altitude à z = {z:0}");
                Assert.AreEqual(arc, layout.ArcLength(z), 0.05, $"longueur parcourue à z = {z:0}");
                Assert.AreEqual(z, layout.ZAtArcLength((float)arc), 0.02f, "z retrouvé depuis la longueur parcourue");
            }
        }

        [TestCaseSource(nameof(Pistes))]
        public void Layout_LoopsSmoothly_AndStartsAndEndsStraight(MapId id)
        {
            var layout = CourseOf(id).Layout;
            float p = layout.Period;
            Assert.AreEqual(0f, layout.Heading(0f), 1e-6f, "départ dans l'axe");
            Assert.AreEqual(0f, layout.Heading(p), 1e-4f, "fin du tracé dans l'axe");
            foreach (float d in new[] { 0.01f, 0.5f, 3f })
            {
                Assert.AreEqual(layout.Heading(p - d), layout.Heading(p + d), 0.01f, "cap continu au raccord");
                Assert.AreEqual(layout.Gradient(p - d), layout.Gradient(p + d), 0.01f, "pente continue au raccord");
            }
            float slope = layout.CenterSlope(p);
            Assert.AreEqual(layout.CenterX(p) + slope * 0.5f, layout.CenterX(p + 0.5f), 0.01f, "axe continu au raccord");
            Assert.AreEqual(layout.BaseHeight(p) + layout.BaseSlope(p) * 0.5f, layout.BaseHeight(p + 0.5f), 0.01f,
                            "altitude continue au raccord");
            Assert.AreEqual(layout.PeriodDrop * 2f, -layout.BaseHeight(2f * p), 0.1f, "le deuxième tour descend autant");
        }

        [TestCaseSource(nameof(Pistes))]
        public void Turns_AreWideEnoughForTheTrack(MapId id)
        {
            var course = CourseOf(id);
            var layout = course.Layout;
            float minRadius = float.MaxValue, maxHeading = 0f;
            for (float z = 0.5f; z < layout.Period; z += 0.5f)
            {
                float rate = (layout.Heading(z + 0.25f) - layout.Heading(z - 0.25f)) / 0.5f * MathF.Cos(layout.Heading(z));
                if (MathF.Abs(rate) > 1e-6f) minRadius = MathF.Min(minRadius, 1f / MathF.Abs(rate));
                maxHeading = MathF.Max(maxHeading, MathF.Abs(layout.Heading(z)));
            }
            Assert.GreaterOrEqual(minRadius, 2f * course.Config.TrackHalfWidth, "rayon d'au moins deux demi-largeurs (berges comprises)");
            Assert.Greater(maxHeading, 20f * SimMath.Deg2Rad, "de vrais virages");
            Assert.LessOrEqual(maxHeading, PisteLayout.MaxHeadingDeg * SimMath.Deg2Rad + 1e-4f);
        }

        // ------------------------------------------------------------------ Neige

        [TestCaseSource(nameof(Pistes))]
        public void Snow_FallsAlongTheTrack_AndIsFlatAcrossIt(MapId id)
        {
            var course = Smooth(id);
            var c = course.Config;
            float period = course.Layout.Period;
            for (float z = 5f; z < period; z += 7f)
            {
                float heading = course.Heading(z);
                var along = new Vector2(MathF.Sin(heading), MathF.Cos(heading));
                var across = new Vector2(along.Y, -along.X);
                foreach (float q in new[] { -0.6f, -0.3f, 0f, 0.3f, 0.6f })
                {
                    // Point de la zone praticable, en travers de l'axe.
                    float d = q * c.RideHalfWidth;
                    float x = course.CenterX(z) + across.X * d, zz = z + across.Y * d;
                    var n = course.Normal(x, zz);
                    var downhill = new Vector2(n.X, n.Z); // la neige descend vers où la normale penche
                    float fall = MathF.Atan2(Vector2.Dot(downhill, across), Vector2.Dot(downhill, along)) * SimMath.Rad2Deg;
                    Assert.Less(MathF.Abs(fall), 3f, $"ligne de pente le long de la piste (z = {z:0}, écart {d:0} m)");
                    // À plat en travers : 1 m de chaque côté, même altitude.
                    float left = course.Height(x - across.X, zz - across.Y), right = course.Height(x + across.X, zz + across.Y);
                    Assert.AreEqual(left, right, 0.03f, $"à plat en travers (z = {z:0}, écart {d:0} m)");
                }
            }
        }

        [TestCaseSource(nameof(Pistes))]
        public void Widths_AreMeasuredAcrossTheTrack_EvenInTurns(MapId id)
        {
            var course = Smooth(id);
            var c = course.Config;
            for (float z = 10f; z < course.Layout.Period; z += 11f)
            {
                float heading = course.Heading(z);
                float cos = MathF.Cos(heading), sin = MathF.Sin(heading);
                // Points sur la perpendiculaire à l'axe menée de (CenterX(z), z).
                float Height(float d) => course.Height(course.CenterX(z) + cos * d, z - sin * d);
                foreach (float d in new[] { -c.TrackHalfWidth, -c.RideHalfWidth, c.RideHalfWidth * 0.5f, c.RideHalfWidth, c.TrackHalfWidth })
                {
                    // Précis sur la zone praticable ; un peu moins au sommet des berges (développement au second ordre).
                    float x = course.CenterX(z) + cos * d, zz = z - sin * d;
                    float tolerance = MathF.Abs(d) * (MathF.Abs(d) <= c.RideHalfWidth ? 0.015f : 0.04f) + 0.05f;
                    Assert.AreEqual(d, course.Across(x, zz), tolerance, $"écart en travers (z = {z:0})");
                    Assert.AreEqual(d, course.Across(course.LateralX(zz, d), zz), 0.01f, "LateralX et Across réciproques");
                }
                // Plat jusqu'au bord de la zone praticable, berges au-delà, des deux côtés : la piste garde sa largeur.
                float axis = Height(0f);
                foreach (int side in new[] { -1, 1 })
                {
                    Assert.AreEqual(axis, Height(side * (c.RideHalfWidth - 1f)), 0.08f, $"plat en travers (z = {z:0})");
                    Assert.Greater(Height(side * (c.RideHalfWidth + 6f)) - axis, 0.3f, $"berge au bord (z = {z:0})");
                }
            }
        }

        [Test]
        public void ClassicCourses_AreUnchanged()
        {
            var course = new EndlessCourse(20261208);
            Assert.IsFalse(course.HasLayout);
            for (float z = 0f; z < 3000f; z += 97f)
            {
                Assert.AreEqual(1f, course.Scale(z));
                Assert.AreEqual(course.Heading(z), course.GuidanceHeading(z, 25f), "pas d'anticipation sur les autres cartes");
                var row = course.RowAt(z);
                Assert.AreEqual(1f, row.Scale);
                Assert.AreEqual(0f, row.HeadingRate);
                Assert.AreEqual(17.5f, course.Across(course.LateralX(z, 17.5f), z), 1e-3f);
            }
        }

        // ------------------------------------------------------------------ Contenu

        [TestCaseSource(nameof(Pistes))]
        public void Kickers_SitOnStraights_WithFreeLanes(MapId id)
        {
            var course = CourseOf(id);
            var c = course.Config;
            var seg = new EndlessSegment();
            int kickers = 0, last = EndlessCourse.SegmentIndex(c.FinishZ, c.SegmentLength);
            for (int k = 0; k <= last; k++)
            {
                if (!course.TryGetKicker(k, out var kicker)) continue;
                kickers++;
                Assert.Greater(course.Layout.LegAt(kicker.Z).Kickers, 0f, "tremplin sur un tronçon prévu pour");
                Assert.Less(MathF.Abs(course.Heading(kicker.ZoneEnd) - course.Heading(kicker.ZoneStart)), 10f * SimMath.Deg2Rad,
                            "élan et réception en ligne droite");
                Assert.LessOrEqual(MathF.Abs(course.Across(kicker.X, kicker.Z)) + kicker.Width * 0.5f, c.RideHalfWidth,
                                   "tremplin sur la zone praticable");
                Assert.LessOrEqual(kicker.ZoneEnd, c.FinishZ - c.FinishClearance + 1e-3f, "réception avant l'arrivée");
                for (int j = k - 1; j <= k + 2; j++)
                {
                    course.Generate(j, seg);
                    foreach (var o in seg.Obstacles)
                        Assert.IsFalse(kicker.Blocks(o.X, o.Z, o.Radius), $"obstacle dans l'élan ou la réception (segment {k})");
                }
            }
            Assert.AreEqual(3, kickers, "trois tremplins par piste");
        }

        [TestCaseSource(nameof(Pistes))]
        public void Corridor_StaysFree_AndOnThePiste(MapId id)
        {
            var course = CourseOf(id);
            var c = course.Config;
            var seg = new EndlessSegment();
            int last = EndlessCourse.SegmentIndex(c.FinishZ, c.SegmentLength);
            int onTrack = 0;
            for (int k = 0; k <= last; k++)
            {
                course.Generate(k, seg);
                foreach (var o in seg.Obstacles)
                {
                    if (o.OnBank) continue;
                    onTrack++;
                    float gap = MathF.Abs(course.Across(o.X, o.Z) - course.Across(course.CorridorX(o.Z), o.Z)) - o.Radius;
                    Assert.GreaterOrEqual(gap, course.CorridorHalfWidth(o.Z) - 0.05f, $"obstacle dans le couloir (segment {k})");
                    Assert.Greater(o.Z, c.SafeStartLength - 1e-3f, "départ dégagé");
                }
            }
            for (float z = 0f; z < c.FinishZ; z += 3f)
                Assert.LessOrEqual(MathF.Abs(course.Across(course.CorridorX(z), z)) + course.CorridorHalfWidth(z),
                                   c.RideHalfWidth + 0.5f, "couloir dans la zone praticable");
            if (id != MapId.Marmottes) Assert.Greater(onTrack, 5, "des obstacles à éviter");
        }

        [TestCaseSource(nameof(Pistes))]
        public void Markers_LineTheEdges_EvenlyAlongTheTrack(MapId id)
        {
            var course = CourseOf(id);
            var c = course.Config;
            var layout = course.Layout;
            var seg = new EndlessSegment();
            var arcs = new List<float>[] { new List<float>(), new List<float>() };
            int last = EndlessCourse.SegmentIndex(c.FinishZ, c.SegmentLength);
            for (int k = 0; k <= last; k++)
            {
                course.Generate(k, seg);
                foreach (var m in seg.Markers)
                {
                    Assert.AreEqual((c.RideHalfWidth + c.MarkerEdgeOffset) * m.Side, course.Across(m.X, m.Z), 0.01f,
                                    "juste au-delà du bord, en travers de la piste");
                    arcs[m.Side > 0 ? 1 : 0].Add(layout.ArcLength(m.Z));
                }
            }
            foreach (var list in arcs)
            {
                Assert.Greater(list.Count, layout.PeriodArc / c.MarkerSpacing * 0.8f, "balises tout le long");
                for (int i = 1; i < list.Count; i++)
                {
                    float steps = (list[i] - list[i - 1]) / c.MarkerSpacing;
                    Assert.AreEqual(MathF.Round(steps), steps, 0.01f, "écart régulier le long de la piste");
                    Assert.GreaterOrEqual(MathF.Round(steps), 1f);
                }
            }
        }

        [Test]
        public void Backdrop_StaysUnderEveryTrack()
        {
            // Maillage du relief lointain interpolé comme dans EndlessTrack.Grid : colonnes en travers de la piste
            // (× Scale selon X), deux triangles par maille. Il doit rester sous la neige partout où la piste détaillée existe.
            foreach (var map in MapCatalog.All)
            {
                if (map.Course == null) continue;
                var course = new EndlessCourse(map.Seed, map.CourseFor(true));
                var c = course.Config;
                float[] cols = course.BackdropColumns();
                float length = course.HasLayout ? course.Layout.Period + 60f : 2400f;
                float worst = float.MaxValue;
                for (float z0 = 0f; z0 < length; z0 += c.BackdropRowSpacing)
                {
                    var r0 = course.RowAt(z0);
                    var r1 = course.RowAt(z0 + c.BackdropRowSpacing);
                    for (int i = 0; i + 1 < cols.Length; i++)
                    {
                        if (cols[i + 1] < -c.MeshHalfWidth || cols[i] > c.MeshHalfWidth) continue;
                        Vector3 V(in EndlessCourse.Row row, float col)
                        {
                            float x = row.Center + col * row.Scale;
                            return new Vector3(x, course.BackdropHeight(row, x), row.Z);
                        }
                        Vector3 p00 = V(r0, cols[i]), p10 = V(r0, cols[i + 1]), p01 = V(r1, cols[i]), p11 = V(r1, cols[i + 1]);
                        for (float a = 0.1f; a < 1f; a += 0.2f)
                        {
                            for (float b = 0.1f; b < 1f; b += 0.2f)
                            {
                                // Même découpe que le maillage : triangles (00, 01, 10) et (10, 01, 11).
                                Vector3 p = a + b <= 1f
                                    ? p00 + (p10 - p00) * a + (p01 - p00) * b
                                    : p11 + (p01 - p11) * (1f - a) + (p10 - p11) * (1f - b);
                                if (MathF.Abs(course.Across(p.X, p.Z)) > c.MeshHalfWidth) continue;
                                worst = MathF.Min(worst, course.Height(p.X, p.Z) - p.Y);
                            }
                        }
                    }
                }
                Assert.Greater(worst, 0.5f, map.Name + " : le relief lointain ne traverse jamais la piste");
            }
        }

        // ------------------------------------------------------------------ Catalogue

        [Test]
        public void Catalog_HasFourDistinctPistes_FromGreenToBlack()
        {
            Assert.AreEqual(4, MapCatalog.Pistes.Length);
            var levels = new List<PisteLevel>();
            float lastGradient = 0f, lastSpeed = 0f, lastWidth = float.MaxValue;
            var signatures = new HashSet<string>();
            foreach (var id in MapCatalog.Pistes)
            {
                var map = MapCatalog.Get(id);
                Assert.IsTrue(map.Available && map.Designed && map.GeneratedDescente, map.Name);
                var config = map.CourseFor(true);
                Assert.IsNotNull(config.Layout, map.Name);
                Assert.AreEqual(map.Level, config.Level, "balises aux couleurs du niveau");
                levels.Add(map.Level);

                float maxGradient = 0f;
                for (int i = 0; i < config.Layout.LegCount; i++) maxGradient = MathF.Max(maxGradient, config.Layout.Leg(i).Gradient);
                Assert.Greater(maxGradient, lastGradient, map.Name + " : plus raide que la précédente");
                Assert.Greater(config.MaxSpeedKmh, lastSpeed, map.Name + " : plus rapide");
                Assert.Less(config.RideHalfWidth, lastWidth, map.Name + " : plus étroite");
                lastGradient = maxGradient;
                lastSpeed = config.MaxSpeedKmh;
                lastWidth = config.RideHalfWidth;

                var text = new System.Text.StringBuilder();
                for (int i = 0; i < config.Layout.LegCount; i++) text.Append(config.Layout.Leg(i).Heading).Append(';');
                Assert.IsTrue(signatures.Add(text.ToString()), map.Name + " : tracé différent des autres");
                Assert.AreEqual(0f, config.Layout.Heading(config.FinishZ), 1e-4f, map.Name + " : arrivée en ligne droite");
                Assert.AreEqual(config.StartSpeedKmh, config.MaxSpeedKmh, map.Name + " : vitesse plafond fixe en Descente");

                var endless = map.CourseFor(false);
                Assert.AreEqual(0f, endless.FinishZ, "Sans fin : pas d'arrivée, le tracé se répète");
                Assert.Greater(endless.MaxSpeedKmh, endless.StartSpeedKmh, "Sans fin : la piste se charge avec la distance");
            }
            CollectionAssert.AreEqual(PisteLevels.All, levels, "verte, bleue, rouge, noire");
            foreach (var level in PisteLevels.All)
            {
                Assert.IsNotEmpty(PisteLevels.Name(level));
                Assert.IsNotEmpty(PisteLevels.Difficulty(level));
            }
            foreach (var map in MapCatalog.All) Assert.AreNotEqual(PisteLevel.None, map.Level, map.Name + " : chaque carte a un niveau");
        }

        // ------------------------------------------------------------------ Descente

        [TestCaseSource(nameof(Pistes))]
        public void RiderFollowingTheAxis_FinishesBeforeTheParTime_WithoutFalling(MapId id)
        {
            var map = MapCatalog.Get(id);
            var course = CourseOf(id);
            var c = course.Config;
            var ground = new CourseGround(course, TrackOrigin);
            var sim = new SnowboardPhysics(new SnowboardPhysicsConfig(), ground);
            float z0 = EndlessCourse.RiderStartZ;
            sim.Reset(ground.SurfaceAt(TrackOrigin.X + course.CenterX(z0), TrackOrigin.Z + z0) + new Vector3(0f, 0.3f, 0f),
                      course.Heading(z0), 8f);
            const float dt = 1f / 60f;
            float t = 0f, limit = MathF.Min(92f, c.MeshHalfWidth - 8f);
            while (true)
            {
                float x = sim.Position.X - TrackOrigin.X, z = sim.Position.Z - TrackOrigin.Z;
                if (z >= c.FinishZ) break;
                Assert.Less(t, map.ParTime, "arrivée avant le temps de référence");
                sim.TrackHeading = course.GuidanceHeading(z, sim.Speed); // comme DescentGame.FollowEndless
                sim.SpeedCap = course.SpeedCapKmh(z) / 3.6f;
                // Vise l'axe un peu plus loin, et y revient s'il s'en écarte.
                float across = course.Across(x, z);
                float target = course.Heading(z + sim.Speed * 0.6f) - Math.Clamp(across * 0.05f, -0.6f, 0.6f);
                sim.Step(new RiderInput { Steer = Math.Clamp((target - sim.Heading) * 3f, -1f, 1f) }, dt);
                t += dt;
                Assert.AreNotEqual(RiderPhase.Crashed, sim.Phase, $"chute à t = {t:0.0} s");
                Assert.Less(MathF.Abs(across), Math.Min(limit, c.RideHalfWidth), $"sur la piste à t = {t:0.0} s");
            }
            Assert.Greater(t, map.ParTime * 0.45f, "temps de référence pas trop généreux");
        }
    }
}
