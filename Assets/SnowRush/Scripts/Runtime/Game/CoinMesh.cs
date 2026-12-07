using System.Collections.Generic;
using UnityEngine;

namespace SnowRush.Game
{
    /// <summary>
    /// Maillage de pièce généré par code : disque doré à bord relevé et chanfreiné, face creusée,
    /// emblème « montagne » en relief des deux côtés. Diamètre 1, axe de la pièce = Z local
    /// (la pièce est debout et tourne autour de Y).
    /// Deux sous-maillages : 0 = bord et emblème (or poli), 1 = fond des faces (or plus sombre),
    /// pour que la montagne se lise de loin.
    /// </summary>
    public static class CoinMesh
    {
        private const int Segments = 40;
        private const float Radius = 0.5f;
        private const float RimInner = 0.41f;    // début du bord relevé
        private const float RimChamfer = 0.485f; // début du chanfrein
        private const float HalfThickness = 0.06f;
        private const float ChamferZ = 0.045f;
        private const float FaceZ = 0.034f;      // face creusée
        private const float EmblemZ = 0.066f;    // dessus de l'emblème (dépasse légèrement du bord)
        private const float EmblemScale = 1.12f;

        // Silhouette de montagne (deux sommets), dans le plan de la face, centrée.
        private static readonly Vector2[] Mountain =
        {
            new Vector2(-0.29f, -0.16f),
            new Vector2(-0.13f, 0.06f),
            new Vector2(-0.065f, -0.01f),
            new Vector2(0.035f, 0.205f),
            new Vector2(0.29f, -0.16f),
        };

        // Triangulation de la silhouette (indices dans Mountain).
        private static readonly int[] MountainTris = { 0, 1, 2, 0, 2, 4, 2, 3, 4 };

        private sealed class Builder
        {
            public readonly List<Vector3> Vertices;
            public readonly List<Vector3> Normals;
            public readonly List<Vector2> Uvs;
            /// <summary>Sous-maillage qui reçoit les triangles ajoutés.</summary>
            public List<int> Target;

            public Builder(List<Vector3> vertices, List<Vector3> normals, List<Vector2> uvs, List<int> triangles)
            {
                Vertices = vertices;
                Normals = normals;
                Uvs = uvs;
                Target = triangles;
            }

            public int Add(Vector3 p, Vector3 n)
            {
                Vertices.Add(p);
                Normals.Add(n.normalized);
                Uvs.Add(new Vector2(p.x + 0.5f, p.y + 0.5f));
                return Vertices.Count - 1;
            }

            /// <summary>Ajoute un triangle orienté vers <paramref name="facing"/> (ordre corrigé si besoin).</summary>
            public void Tri(int a, int b, int c, Vector3 facing)
            {
                Vector3 n = Vector3.Cross(Vertices[b] - Vertices[a], Vertices[c] - Vertices[a]);
                if (n.sqrMagnitude < 1e-12f) return;
                if (Vector3.Dot(n, facing) < 0f) { int t = b; b = c; c = t; }
                Target.Add(a);
                Target.Add(b);
                Target.Add(c);
            }
        }

        public static Mesh Create()
        {
            var vertices = new List<Vector3>(2048);
            var normals = new List<Vector3>(2048);
            var uvs = new List<Vector2>(2048);
            var triangles = new List<int>(4096);
            var faceTriangles = new List<int>(512);
            Build(vertices, normals, uvs, triangles, faceTriangles);

            var mesh = new Mesh { name = "SnowRush_Coin" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(triangles, 0);
            mesh.SetTriangles(faceTriangles, 1);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Géométrie seule (testable et prévisualisable sans Unity).</summary>
        public static void Build(List<Vector3> vertices, List<Vector3> normals, List<Vector2> uvs, List<int> triangles,
                                 List<int> faceTriangles)
        {
            var b = new Builder(vertices, normals, uvs, triangles);

            // Profil tourné autour de l'axe Z, de la face avant à la face arrière. (r, z) et normale (nr, nz).
            b.Target = faceTriangles;
            LatheBand(b, 0f, FaceZ, RimInner, FaceZ, 0f, 1f);                         // face avant creusée
            b.Target = triangles;
            LatheBand(b, RimInner, FaceZ, RimInner, HalfThickness, -1f, 0f);          // paroi intérieure du bord
            LatheBand(b, RimInner, HalfThickness, RimChamfer, HalfThickness, 0f, 1f); // dessus du bord
            LatheBand(b, RimChamfer, HalfThickness, Radius, ChamferZ, 0.7f, 0.7f);    // chanfrein
            LatheBand(b, Radius, ChamferZ, Radius, -ChamferZ, 1f, 0f);                // tranche
            LatheBand(b, Radius, -ChamferZ, RimChamfer, -HalfThickness, 0.7f, -0.7f);
            LatheBand(b, RimChamfer, -HalfThickness, RimInner, -HalfThickness, 0f, -1f);
            LatheBand(b, RimInner, -HalfThickness, RimInner, -FaceZ, -1f, 0f);
            b.Target = faceTriangles;
            LatheBand(b, RimInner, -FaceZ, 0f, -FaceZ, 0f, -1f);                      // face arrière creusée
            b.Target = triangles;

            Emblem(b, front: true);
            Emblem(b, front: false);
        }

        private static void LatheBand(Builder b, float r0, float z0, float r1, float z1, float nr, float nz)
        {
            int start = b.Vertices.Count;
            for (int i = 0; i <= Segments; i++)
            {
                float a = i / (float)Segments * Mathf.PI * 2f;
                float c = Mathf.Cos(a), s = Mathf.Sin(a);
                Vector3 n = new Vector3(nr * c, nr * s, nz);
                b.Add(new Vector3(r0 * c, r0 * s, z0), n);
                b.Add(new Vector3(r1 * c, r1 * s, z1), n);
            }
            for (int i = 0; i < Segments; i++)
            {
                int a0 = start + i * 2, a1 = a0 + 1, b0 = a0 + 2, b1 = a0 + 3;
                float mid = (i + 0.5f) / Segments * Mathf.PI * 2f;
                Vector3 facing = new Vector3(nr * Mathf.Cos(mid), nr * Mathf.Sin(mid), nz);
                b.Tri(a0, a1, b0, facing);
                b.Tri(b0, a1, b1, facing);
            }
        }

        private static void Emblem(Builder b, bool front)
        {
            float side = front ? 1f : -1f;
            float zBase = FaceZ * side, zTop = EmblemZ * side;
            Vector3 up = new Vector3(0f, 0f, side);
            // Vu de l'arrière, la silhouette est retournée pour se lire dans le même sens.
            Vector3 P(Vector2 p, float z) => new Vector3((front ? p.x : -p.x) * EmblemScale, p.y * EmblemScale, z);

            // Dessus de l'emblème.
            int start = b.Vertices.Count;
            foreach (var p in Mountain) b.Add(P(p, zTop), up);
            for (int i = 0; i < MountainTris.Length; i += 3)
                b.Tri(start + MountainTris[i], start + MountainTris[i + 1], start + MountainTris[i + 2], up);

            // Flancs : normale perpendiculaire à chaque arête, vers l'extérieur de la silhouette.
            float area = 0f;
            for (int i = 0; i < Mountain.Length; i++)
            {
                Vector2 p = Mountain[i], q = Mountain[(i + 1) % Mountain.Length];
                area += p.x * q.y - q.x * p.y;
            }
            for (int i = 0; i < Mountain.Length; i++)
            {
                Vector2 p = Mountain[i], q = Mountain[(i + 1) % Mountain.Length];
                Vector2 e = q - p;
                Vector2 out2 = area > 0f ? new Vector2(e.y, -e.x) : new Vector2(-e.y, e.x);
                Vector3 n = new Vector3(front ? out2.x : -out2.x, out2.y, 0f).normalized;
                int s = b.Vertices.Count;
                b.Add(P(p, zBase), n);
                b.Add(P(q, zBase), n);
                b.Add(P(p, zTop), n);
                b.Add(P(q, zTop), n);
                b.Tri(s, s + 1, s + 2, n);
                b.Tri(s + 2, s + 1, s + 3, n);
            }
        }
    }
}
