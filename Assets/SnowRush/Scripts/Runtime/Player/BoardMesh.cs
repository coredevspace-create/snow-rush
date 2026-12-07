using System.Collections.Generic;
using UnityEngine;

namespace SnowRush.Player
{
    /// <summary>
    /// Planche de snowboard générée par code : taille plus fine au centre (ligne de cotes), spatules arrondies et
    /// relevées, épaisseur et chants. Axe Z = vers le nez, Y = haut ; centrée comme l'ancien plateau (dessus à
    /// +épaisseur/2). Sous-maillage 0 = dessus (design de la planche, UV sur toute la surface : nez en haut de
    /// l'image) ; 1 = semelle et chants.
    /// </summary>
    public static class BoardMesh
    {
        public const float Length = 1.52f;
        /// <summary>Largeur aux points de contact (la plus grande).</summary>
        public const float Width = 0.27f;
        /// <summary>Largeur au centre.</summary>
        public const float WaistWidth = 0.25f;
        /// <summary>Longueur de chaque spatule arrondie.</summary>
        public const float TipLength = 0.17f;
        /// <summary>Relevé des spatules.</summary>
        public const float Kick = 0.07f;

        private const int TipSteps = 10;
        private const int FlatSteps = 24;

        private struct Station
        {
            public float Z, HalfWidth, Y;
        }

        public static Mesh Create(float thickness)
        {
            var vertices = new List<Vector3>(512);
            var normals = new List<Vector3>(512);
            var uvs = new List<Vector2>(512);
            var top = new List<int>(1024);
            var rest = new List<int>(2048);
            Build(thickness, vertices, normals, uvs, top, rest);
            var mesh = new Mesh { name = "SnowRush_Board" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(top, 0);
            mesh.SetTriangles(rest, 1);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return mesh;
        }

        private static List<Station> Outline()
        {
            float flatHalf = Length * 0.5f - TipLength;
            var stations = new List<Station>(FlatSteps + 2 * TipSteps + 1);
            // Talon : de la pointe vers le début de la partie plate.
            for (int i = TipSteps; i >= 1; i--) stations.Add(Tip(-1f, i / (float)TipSteps, flatHalf));
            for (int i = 0; i <= FlatSteps; i++)
            {
                float z = -flatHalf + 2f * flatHalf * i / FlatSteps;
                float k = z / flatHalf;
                stations.Add(new Station { Z = z, HalfWidth = Mathf.Lerp(WaistWidth, Width, k * k) * 0.5f, Y = 0f });
            }
            for (int i = 1; i <= TipSteps; i++) stations.Add(Tip(1f, i / (float)TipSteps, flatHalf));
            return stations;
        }

        /// <summary>Point d'une spatule : quart d'ellipse en plan, relevé progressif.</summary>
        private static Station Tip(float side, float t, float flatHalf)
        {
            float angle = t * Mathf.PI * 0.5f;
            float u = Mathf.Sin(angle);
            return new Station
            {
                Z = side * (flatHalf + u * TipLength),
                HalfWidth = Width * 0.5f * Mathf.Cos(angle),
                Y = Kick * u * u,
            };
        }

        /// <summary>Géométrie seule (prévisualisable hors de Unity).</summary>
        public static void Build(float thickness, List<Vector3> vertices, List<Vector3> normals, List<Vector2> uvs,
                                 List<int> top, List<int> rest)
        {
            var stations = Outline();
            int n = stations.Count;
            float half = thickness * 0.5f;

            // Normale du dessus à chaque station (pente des spatules).
            var up = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                var a = stations[Mathf.Max(0, i - 1)];
                var b = stations[Mathf.Min(n - 1, i + 1)];
                float dz = b.Z - a.Z, dy = b.Y - a.Y;
                up[i] = new Vector3(0f, dz, -dy).normalized;
            }

            // Dessus et semelle : deux sommets par station (bord gauche, bord droit).
            int topStart = vertices.Count;
            for (int i = 0; i < n; i++)
            {
                var st = stations[i];
                for (int side = -1; side <= 1; side += 2)
                {
                    var p = new Vector3(side * st.HalfWidth, st.Y + half, st.Z);
                    vertices.Add(p);
                    normals.Add(up[i]);
                    uvs.Add(new Vector2(0.5f + p.x / Width, 0.5f + st.Z / Length));
                }
            }
            int bottomStart = vertices.Count;
            for (int i = 0; i < n; i++)
            {
                var st = stations[i];
                for (int side = -1; side <= 1; side += 2)
                {
                    vertices.Add(new Vector3(side * st.HalfWidth, st.Y - half, st.Z));
                    normals.Add(-up[i]);
                    uvs.Add(new Vector2(0.5f + side * st.HalfWidth / Width, 0.5f + st.Z / Length));
                }
            }
            for (int i = 0; i < n - 1; i++)
            {
                int a = i * 2, b = a + 2;
                Quad(top, vertices, topStart + a, topStart + a + 1, topStart + b + 1, topStart + b, up[i]);
                Quad(rest, vertices, bottomStart + a, bottomStart + a + 1, bottomStart + b + 1, bottomStart + b, -up[i]);
            }

            // Chants : bande verticale tout autour (côté gauche puis côté droit).
            for (int side = -1; side <= 1; side += 2)
            {
                int start = vertices.Count;
                for (int i = 0; i < n; i++)
                {
                    var prev = stations[Mathf.Max(0, i - 1)];
                    var next = stations[Mathf.Min(n - 1, i + 1)];
                    Vector2 tangent = new Vector2(side * (next.HalfWidth - prev.HalfWidth), next.Z - prev.Z).normalized;
                    // Normale du chant : tangente du contour tournée de 90° vers l'extérieur.
                    Vector3 outward = new Vector3(side * tangent.y, 0f, -side * tangent.x).normalized;
                    if (i == 0) outward = new Vector3(0f, 0f, -1f);
                    if (i == n - 1) outward = new Vector3(0f, 0f, 1f);
                    var st = stations[i];
                    vertices.Add(new Vector3(side * st.HalfWidth, st.Y + half, st.Z));
                    normals.Add(outward);
                    uvs.Add(new Vector2(0f, i / (float)(n - 1)));
                    vertices.Add(new Vector3(side * st.HalfWidth, st.Y - half, st.Z));
                    normals.Add(outward);
                    uvs.Add(new Vector2(1f, i / (float)(n - 1)));
                }
                for (int i = 0; i < n - 1; i++)
                {
                    int a = start + i * 2, b = a + 2;
                    Vector3 facing = (normals[a] + normals[b]).normalized;
                    Quad(rest, vertices, a, a + 1, b + 1, b, facing);
                }
            }
        }

        /// <summary>Ajoute un quadrilatère (deux triangles) orienté vers <paramref name="facing"/>.</summary>
        private static void Quad(List<int> target, List<Vector3> v, int a, int b, int c, int d, Vector3 facing)
        {
            Tri(target, v, a, b, c, facing);
            Tri(target, v, a, c, d, facing);
        }

        private static void Tri(List<int> target, List<Vector3> v, int a, int b, int c, Vector3 facing)
        {
            Vector3 n = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
            if (n.sqrMagnitude < 1e-14f) return;
            if (Vector3.Dot(n, facing) < 0f)
            {
                int t = b;
                b = c;
                c = t;
            }
            target.Add(a);
            target.Add(b);
            target.Add(c);
        }
    }
}
