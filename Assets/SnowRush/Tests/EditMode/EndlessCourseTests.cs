using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace SnowRush.Simulation.Tests
{
    /// <summary>Piste du mode Sans fin : continuité, difficulté progressive, couloir libre, contenu reproductible.</summary>
    public class EndlessCourseTests
    {
        private const int Seed = 20261208;
        private const int Segments = 400; // 20 km

        private static EndlessCourse Course(int seed = Seed) => new EndlessCourse(seed);

        // ------------------------------------------------------------------ Relief continu

        [Test]
        public void Height_IsSmoothAlongTheTrack_NoStepNorKink()
        {
            var course = Course();
            const float dz = 0.5f;
            float maxStep = 0f, maxSlopeChange = 0f;
            float prevH = course.Height(course.CenterX(-120f), -120f);
            float prevSlope = float.NaN;
            for (float z = -120f + dz; z < 12000f; z += dz)
            {
                float h = course.Height(course.CenterX(z), z);
                float slope = (h - prevH) / dz;
                maxStep = MathF.Max(maxStep, MathF.Abs(h - prevH));
                if (!float.IsNaN(prevSlope)) maxSlopeChange = MathF.Max(maxSlopeChange, MathF.Abs(slope - prevSlope));
                prevH = h;
                prevSlope = slope;
            }
            // Pente max ~ 0,45 (19° + vague + rouleaux) : jamais de marche ; la pente change graduellement.
            Assert.Less(maxStep, 0.3f, "aucune marche entre deux points voisins");
            Assert.Less(maxSlopeChange, 0.03f, "aucune cassure de pente (transition brutale)");
        }

        [Test]
        public void BaseSlope_IsTheDerivativeOfBaseHeight_AndGentleAtTheStart()
        {
            var course = Course();
            foreach (float z in new[] { -50f, 5f, 30f, 59f, 61f, 400f, 2500f, 9000f })
            {
                // Pas de 0,5 m : avec des altitudes de centaines de mètres, un pas plus fin mesure surtout l'arrondi des flottants.
                float numeric = (course.BaseHeight(z + 0.5f) - course.BaseHeight(z - 0.5f)) / 1f;
                Assert.AreEqual(course.BaseSlope(z), numeric, 2e-3f, "pente analytique = dérivée de l'altitude en z = " + z);
            }
            float startDeg = MathF.Atan(-course.BaseSlope(1f)) * SimMath.Rad2Deg;
            float laterDeg = MathF.Atan(-course.BaseSlope(5000f)) * SimMath.Rad2Deg;
            Assert.Less(startDeg, 6f, "départ adouci");
            Assert.Greater(laterDeg, 15f, "la pente se raidit avec la distance");
            Assert.Less(laterDeg, 22f);
        }

        [Test]
        public void SegmentEdges_ShareTheSameVertices()
        {
            var course = Course();
            float[] columns = course.MeshColumns();
            float length = course.SegmentLength;
            for (int k = -2; k < Segments; k += 7)
            {
                float zEdge = (k + 1) * length;
                // Dernière rangée du segment k et première du segment k+1 : même Z, mêmes colonnes → mêmes sommets.
                var endOfK = course.RowAt(k * length + length);
                var startOfNext = course.RowAt(zEdge);
                foreach (float u in columns)
                {
                    float x1 = endOfK.Center + u, x2 = startOfNext.Center + u;
                    Assert.AreEqual(x1, x2, 1e-4f);
                    Assert.AreEqual(course.Height(endOfK, x1), course.Height(startOfNext, x2), 1e-4f);
                }
            }
        }

        [Test]
        public void MeshColumns_AreSortedSymmetricAndCoverTheTrack()
        {
            var course = Course();
            float[] cols = course.MeshColumns();
            Assert.AreEqual(-course.Config.MeshHalfWidth, cols[0], 1e-4f);
            Assert.AreEqual(course.Config.MeshHalfWidth, cols[cols.Length - 1], 1e-4f);
            for (int i = 1; i < cols.Length; i++)
            {
                Assert.Greater(cols[i], cols[i - 1]);
                Assert.LessOrEqual(cols[i] - cols[i - 1], 5.001f);
                Assert.AreEqual(-cols[i], cols[cols.Length - 1 - i], 1e-4f);
            }
            Assert.Less(cols.Length, 80, "maillage léger pour mobile");
        }

        [Test]
        public void Backdrop_StaysBelowTheDetailedTrack()
        {
            // Le relief lointain est un maillage à grandes mailles : interpolé comme le maillage (deux triangles par
            // maille), il doit rester sous la piste détaillée partout où celle-ci existe.
            var course = Course();
            var c = course.Config;
            float[] cols = course.BackdropColumns();
            float worst = float.MaxValue;
            for (float z0 = 0f; z0 < 9000f; z0 += c.BackdropRowSpacing * 3f)
            {
                float z1 = z0 + c.BackdropRowSpacing;
                var r0 = course.RowAt(z0);
                var r1 = course.RowAt(z1);
                for (int i = 0; i + 1 < cols.Length; i++)
                {
                    if (cols[i + 1] < -c.MeshHalfWidth || cols[i] > c.MeshHalfWidth) continue;
                    float h00 = course.BackdropHeight(r0, r0.Center + cols[i]);
                    float h10 = course.BackdropHeight(r0, r0.Center + cols[i + 1]);
                    float h01 = course.BackdropHeight(r1, r1.Center + cols[i]);
                    float h11 = course.BackdropHeight(r1, r1.Center + cols[i + 1]);
                    for (float a = 0.1f; a < 1f; a += 0.2f)
                    {
                        for (float b = 0.1f; b < 1f; b += 0.2f)
                        {
                            // Même découpe que le maillage : triangles (00, 01, 10) et (10, 01, 11).
                            float h = a + b <= 1f
                                ? h00 + (h10 - h00) * a + (h01 - h00) * b
                                : h11 + (h01 - h11) * (1f - a) + (h10 - h11) * (1f - b);
                            float z = z0 + b * (z1 - z0);
                            float x = Lerp(r0.Center + cols[i], r1.Center + cols[i], b)
                                      + a * (cols[i + 1] - cols[i]);
                            float u = x - course.CenterX(z);
                            if (MathF.Abs(u) > c.MeshHalfWidth) continue;
                            worst = MathF.Min(worst, course.Height(x, z) - h);
                        }
                    }
                }
            }
            Assert.Greater(worst, 0.3f, "le relief lointain ne traverse jamais la piste");
        }

        [Test]
        public void TrackHeading_StaysRideable()
        {
            var course = Course();
            float maxHeading = 0f, maxCorridor = 0f;
            for (float z = 0f; z < 20000f; z += 5f)
            {
                maxHeading = MathF.Max(maxHeading, MathF.Abs(course.Heading(z)) * SimMath.Rad2Deg);
                maxCorridor = MathF.Max(maxCorridor, MathF.Abs(MathF.Atan(course.CorridorSlope(z))) * SimMath.Rad2Deg);
                float slack = course.Config.RideHalfWidth - course.CorridorHalfWidth(z);
                Assert.LessOrEqual(MathF.Abs(course.CorridorX(z) - course.CenterX(z)), slack, "couloir dans la zone praticable");
            }
            Assert.Less(maxHeading, 25f, "virages doux : le rider garde toujours la pente devant lui");
            Assert.Less(maxCorridor, 40f);
            Assert.AreEqual(0f, course.CenterX(0f), 1e-5f, "départ dans l'axe");
        }

        [Test]
        public void CorridorSlope_MatchesCorridorX()
        {
            var course = Course();
            foreach (float z in new[] { 10f, 333f, 1500f, 7000f })
            {
                float numeric = (course.CorridorX(z + 0.5f) - course.CorridorX(z - 0.5f)) / 1f;
                Assert.AreEqual(numeric, course.CorridorSlope(z), 2e-3f);
                float center = (course.CenterX(z + 0.5f) - course.CenterX(z - 0.5f)) / 1f;
                Assert.AreEqual(center, course.CenterSlope(z), 2e-3f);
            }
        }

        // ------------------------------------------------------------------ Difficulté

        [Test]
        public void Difficulty_GrowsSmoothlyWithDistance()
        {
            var course = Course();
            Assert.AreEqual(0f, course.Difficulty(0f));
            Assert.AreEqual(1, course.Level(0f));
            float prev = -1f;
            for (float z = 0f; z < 20000f; z += 100f)
            {
                float d = course.Difficulty(z);
                Assert.Greater(d, prev - 1e-6f);
                Assert.LessOrEqual(d, 1f);
                prev = d;
            }
            Assert.AreEqual(72f, course.SpeedCapKmh(0f), 0.01f);
            Assert.Greater(course.SpeedCapKmh(5000f), 92f);
            Assert.LessOrEqual(course.SpeedCapKmh(50000f), 100f);
            Assert.AreEqual(10, course.Level(30000f));
        }

        [Test]
        public void ObstacleDensity_Increases()
        {
            var course = Course();
            var seg = new EndlessSegment();
            int early = 0, late = 0;
            for (int k = 4; k < 24; k++)
            {
                course.Generate(k, seg);
                early += CountTrack(seg);
            }
            for (int k = 200; k < 220; k++)
            {
                course.Generate(k, seg);
                late += CountTrack(seg);
            }
            Assert.Greater(late, early * 2, $"plus d'obstacles au loin ({early} → {late})");
        }

        // ------------------------------------------------------------------ Contenu

        [Test]
        public void Generation_IsReproducible_AndDependsOnTheSeed()
        {
            var a = new EndlessSegment();
            var b = new EndlessSegment();
            var course = Course();
            // Ordre quelconque : un segment régénéré est identique.
            course.Generate(57, a);
            course.Generate(12, b);
            Course().Generate(57, b);
            Assert.AreEqual(Describe(a), Describe(b));

            Course(Seed + 1).Generate(57, b);
            Assert.AreNotEqual(Describe(a), Describe(b));
        }

        [Test]
        public void StartArea_HasNoObstacleOnTheTrack()
        {
            var course = Course();
            var seg = new EndlessSegment();
            for (int k = -2; k * course.SegmentLength < course.Config.SafeStartLength; k++)
            {
                course.Generate(k, seg);
                Assert.AreEqual(0, CountTrack(seg), "segment " + k);
            }
        }

        [Test]
        public void Corridor_IsAlwaysFree()
        {
            var course = Course();
            var seg = new EndlessSegment();
            for (int k = 0; k < Segments; k++)
            {
                course.Generate(k, seg);
                foreach (var o in seg.Obstacles)
                {
                    float gap = MathF.Abs(o.X - course.CorridorX(o.Z)) - o.Radius;
                    Assert.GreaterOrEqual(gap, course.CorridorHalfWidth(o.Z) - 1e-3f, $"segment {k} : obstacle dans le couloir");
                }
            }
        }

        [Test]
        public void Kickers_AreSpacedAndTheirLanesClear()
        {
            var course = Course();
            var seg = new EndlessSegment();
            Assert.IsTrue(course.TryGetKicker(2, out _), "un premier tremplin tôt pour apprendre");
            int kickers = 0;
            for (int k = 0; k < Segments; k++)
            {
                bool has = course.TryGetKicker(k, out var kicker);
                if (!has) continue;
                kickers++;
                Assert.IsFalse(course.TryGetKicker(k + 1, out _), "jamais deux tremplins à la suite");
                Assert.GreaterOrEqual(kicker.Z, k * course.SegmentLength);
                Assert.Less(kicker.Z + kicker.Length, (k + 1) * course.SegmentLength, "le tremplin tient dans son segment");
                Assert.LessOrEqual(MathF.Abs(kicker.X - course.CenterX(kicker.Z)) + kicker.Width * 0.5f,
                                   course.Config.RideHalfWidth, "tremplin sur la zone praticable");
                for (int j = k - 1; j <= k + 2; j++)
                {
                    course.Generate(j, seg);
                    foreach (var o in seg.Obstacles)
                        Assert.IsFalse(kicker.Blocks(o.X, o.Z, o.Radius), $"obstacle dans l'élan ou la réception du tremplin du segment {k}");
                }
            }
            Assert.Greater(kickers, Segments / 4, "des tremplins tout au long de la piste");
            Assert.Less(kickers, Segments / 2 + 1);
        }

        [Test]
        public void Kickers_GetBigger()
        {
            var course = Course();
            float early = 0f, late = 0f;
            int ne = 0, nl = 0;
            for (int k = 0; k < 40; k++)
                if (course.TryGetKicker(k, out var a)) { early += a.Height; ne++; }
            for (int k = 300; k < 340; k++)
                if (course.TryGetKicker(k, out var b)) { late += b.Height; nl++; }
            Assert.Greater(late / nl, early / ne + 0.8f);
        }

        [Test]
        public void Coins_AreNeverInsideAnObstacle()
        {
            var course = Course();
            var seg = new EndlessSegment();
            int coins = 0;
            for (int k = 0; k < Segments; k++)
            {
                course.Generate(k, seg);
                coins += seg.Coins.Count;
                foreach (var coin in seg.Coins)
                {
                    foreach (var o in seg.Obstacles)
                    {
                        float dx = o.X - coin.X, dz = o.Z - coin.Z;
                        Assert.Greater(MathF.Sqrt(dx * dx + dz * dz), o.Radius + 1.4f, $"pièce dans un obstacle (segment {k})");
                    }
                    Assert.Less(MathF.Abs(coin.X - course.CenterX(coin.Z)), course.Config.RideHalfWidth, "pièce sur la piste");
                }
            }
            Assert.Greater(coins, Segments * 3, "des pièces régulièrement");
        }

        [Test]
        public void BankDecor_StaysOffTheTrackAndOnTheMesh()
        {
            var course = Course();
            var seg = new EndlessSegment();
            for (int k = 0; k < 60; k++)
            {
                course.Generate(k, seg);
                int bank = 0;
                foreach (var o in seg.Obstacles)
                {
                    float d = MathF.Abs(o.X - course.CenterX(o.Z));
                    if (o.OnBank)
                    {
                        bank++;
                        Assert.Greater(d, course.Config.RideHalfWidth);
                        Assert.Less(d, course.Config.MeshHalfWidth);
                    }
                    else Assert.Less(d, course.Config.RideHalfWidth);
                }
                Assert.Greater(bank, 10, "une vraie forêt sur les berges");
            }
        }

        [Test]
        public void Lights_ComeInPairsAlongTheEdges_ClearOfTheDecor()
        {
            var course = Course();
            var c = course.Config;
            var seg = new EndlessSegment();
            int pairs = 0;
            float lastZ = float.NaN;
            for (int k = 0; k < 120; k++)
            {
                course.Generate(k, seg);
                Assert.AreEqual(0, seg.Lights.Count % 2, "un mât de chaque côté");
                for (int i = 0; i < seg.Lights.Count; i += 2)
                {
                    var left = seg.Lights[i];
                    var right = seg.Lights[i + 1];
                    Assert.AreEqual(left.Z, right.Z);
                    Assert.AreEqual(-1, left.Side);
                    Assert.AreEqual(1, right.Side);
                    Assert.That(left.Z, Is.GreaterThanOrEqualTo(seg.StartZ).And.LessThan(seg.EndZ));
                    float center = course.CenterX(left.Z);
                    Assert.AreEqual(c.RideHalfWidth + c.LightEdgeOffset, center - left.X, 1e-3f, "hors de la zone praticable");
                    Assert.AreEqual(c.RideHalfWidth + c.LightEdgeOffset, right.X - center, 1e-3f);
                    if (!float.IsNaN(lastZ)) Assert.AreEqual(c.LightSpacing, left.Z - lastZ, 1e-2f, "espacement régulier");
                    lastZ = left.Z;
                    pairs++;
                }
                foreach (var o in seg.Obstacles)
                    foreach (var l in seg.Lights)
                    {
                        float dx = o.X - l.X, dz = o.Z - l.Z;
                        Assert.Greater(MathF.Sqrt(dx * dx + dz * dz), o.Radius * 0.5f + 1.9f, $"segment {k} : décor collé à un mât");
                    }
            }
            Assert.AreEqual(120, pairs, "une paire tous les 50 m sur 6 km");

            var dark = new EndlessCourse(Seed, new EndlessCourseConfig { LightSpacing = 0f });
            dark.Generate(5, seg);
            Assert.AreEqual(0, seg.Lights.Count, "piste sans éclairage");
        }

        [Test]
        public void Markers_LineBothEdgesInQuincunx_ClearOfTheDecor()
        {
            var course = Course();
            var c = course.Config;
            var seg = new EndlessSegment();
            int left = 0, right = 0;
            for (int k = 0; k < 120; k++)
            {
                course.Generate(k, seg);
                foreach (var m in seg.Markers)
                {
                    Assert.That(m.Z, Is.GreaterThanOrEqualTo(seg.StartZ).And.LessThan(seg.EndZ));
                    Assert.AreEqual(c.RideHalfWidth + c.MarkerEdgeOffset, (m.X - course.CenterX(m.Z)) * m.Side, 1e-3f,
                                    "juste au-delà du bord de la zone praticable");
                    // Quinconce : à gauche tous les écarts depuis MarkerStart, à droite décalé d'un demi-écart.
                    float steps = (m.Z - c.MarkerStart - (m.Side > 0 ? c.MarkerSpacing * 0.5f : 0f)) / c.MarkerSpacing;
                    Assert.AreEqual(MathF.Round(steps), steps, 1e-3f, "espacement régulier");
                    foreach (var o in seg.Obstacles)
                    {
                        float dx = o.X - m.X, dz = o.Z - m.Z;
                        Assert.Greater(MathF.Sqrt(dx * dx + dz * dz), o.Radius + EndlessCourse.MarkerRadius, $"segment {k} : balise dans le décor");
                    }
                    if (m.Side < 0) left++;
                    else right++;
                }
            }
            // 6 km : 240 balises au plus à gauche, 239 à droite ; quelques-unes sautées (rocher ou sapin sur le bord).
            Assert.That(left, Is.InRange(216, 240), "gauche");
            Assert.That(right, Is.InRange(215, 239), "droite");

            // Le contenu tiré au hasard ne change pas avec ou sans balises.
            var bare = new EndlessCourse(Seed, new EndlessCourseConfig { MarkerSpacing = 0f });
            var other = new EndlessSegment();
            for (int k = 0; k < 12; k++)
            {
                course.Generate(k, seg);
                bare.Generate(k, other);
                Assert.AreEqual(0, other.Markers.Count, "piste sans balises");
                Assert.AreEqual(seg.Obstacles.Count, other.Obstacles.Count);
                Assert.AreEqual(seg.Coins.Count, other.Coins.Count);
            }

            var withFinish = new EndlessCourse(Seed, new EndlessCourseConfig { FinishZ = 1000f });
            for (int k = 0; k < 30; k++)
            {
                withFinish.Generate(k, seg);
                foreach (var m in seg.Markers) Assert.LessOrEqual(m.Z, 1040f, "plus de balises après l'arche");
            }
        }

        [Test]
        public void Noise_IsDeterministicAndBounded()
        {
            var a = new GradientNoise2D(3);
            var b = new GradientNoise2D(3);
            float min = 1f, max = -1f;
            for (int i = 0; i < 2000; i++)
            {
                float x = i * 0.37f - 300f, y = i * 0.11f + 40f;
                float v = a.Sample(x, y);
                Assert.AreEqual(v, b.Sample(x, y));
                min = MathF.Min(min, v);
                max = MathF.Max(max, v);
            }
            Assert.GreaterOrEqual(min, -1.01f);
            Assert.LessOrEqual(max, 1.01f);
            Assert.Greater(max - min, 0.8f, "le bruit varie vraiment");
            Assert.AreEqual(0f, a.Sample(5f, 9f), 1e-6f, "nul aux nœuds de la grille");
        }

        // ------------------------------------------------------------------ Aides

        private static int CountTrack(EndlessSegment seg)
        {
            int n = 0;
            foreach (var o in seg.Obstacles) if (!o.OnBank) n++;
            return n;
        }

        private static string Describe(EndlessSegment seg)
        {
            var parts = new List<string> { seg.HasKicker ? $"K{seg.Kicker.X:0.00},{seg.Kicker.Z:0.00},{seg.Kicker.Height:0.00}" : "-" };
            foreach (var o in seg.Obstacles) parts.Add($"{o.Kind}{o.X:0.00},{o.Z:0.00},{o.Size:0.00}");
            foreach (var c in seg.Coins) parts.Add($"c{c.X:0.00},{c.Z:0.00}");
            return string.Join(";", parts);
        }

        private static float Lerp(float a, float b, float t) => a + (b - a) * t;
    }
}
