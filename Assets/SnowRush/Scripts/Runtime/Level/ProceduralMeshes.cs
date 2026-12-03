using System.Collections.Generic;
using UnityEngine;

namespace SnowRush.Level
{
    /// <summary>Génération de meshes simples pour les éléments provisoires (tremplins, sapins, montagnes).</summary>
    public static class ProceduralMeshes
    {
        /// <summary>
        /// Tremplin ("kicker") : surface courbe y = h·u² (l'angle augmente jusqu'au bord), flancs,
        /// face arrière verticale. Origine au pied du tremplin, axe Z = sens de la descente.
        /// L'angle de décollage par rapport à la pente vaut atan(2·h / longueur).
        /// </summary>
        public static Mesh Kicker(float width, float length, float height, int segments = 16, float skirt = 0.6f)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            float hw = width * 0.5f;

            // Surface de roulement.
            for (int i = 0; i <= segments; i++)
            {
                float u = i / (float)segments;
                float z = u * length;
                float y = height * u * u - 0.05f * (1f - u);
                verts.Add(new Vector3(-hw, y, z)); uvs.Add(new Vector2(0f, z / 2f));
                verts.Add(new Vector3(hw, y, z)); uvs.Add(new Vector2(width / 2f, z / 2f));
                if (i > 0)
                {
                    int a = (i - 1) * 2, b = a + 1, c = a + 2, d = a + 3;
                    tris.AddRange(new[] { a, c, b, b, c, d });
                }
            }

            // Flancs (descendent sous la neige pour éviter tout jour avec le terrain).
            AddSide(verts, uvs, tris, -hw, length, height, segments, skirt, flip: false);
            AddSide(verts, uvs, tris, hw, length, height, segments, skirt, flip: true);

            // Face arrière.
            int s0 = verts.Count;
            verts.Add(new Vector3(-hw, height, length)); verts.Add(new Vector3(hw, height, length));
            verts.Add(new Vector3(-hw, -skirt, length)); verts.Add(new Vector3(hw, -skirt, length));
            uvs.Add(new Vector2(0, 1)); uvs.Add(new Vector2(1, 1)); uvs.Add(new Vector2(0, 0)); uvs.Add(new Vector2(1, 0));
            tris.AddRange(new[] { s0, s0 + 1, s0 + 2, s0 + 1, s0 + 3, s0 + 2 });

            var mesh = new Mesh { name = "Kicker" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AddSide(List<Vector3> verts, List<Vector2> uvs, List<int> tris, float x, float length,
                                    float height, int segments, float skirt, bool flip)
        {
            int start = verts.Count;
            for (int i = 0; i <= segments; i++)
            {
                float u = i / (float)segments;
                float z = u * length;
                float y = height * u * u - 0.05f * (1f - u);
                verts.Add(new Vector3(x, y, z)); uvs.Add(new Vector2(z / 2f, y / 2f));
                verts.Add(new Vector3(x, -skirt, z)); uvs.Add(new Vector2(z / 2f, -skirt / 2f));
                if (i > 0)
                {
                    int a = start + (i - 1) * 2, b = a + 1, c = a + 2, d = a + 3;
                    if (flip) tris.AddRange(new[] { a, c, b, b, c, d });
                    else tris.AddRange(new[] { a, b, c, b, d, c });
                }
            }
        }

        /// <summary>Cône (sapins, sommets lointains). Base au sol, pointe en Y = 1, rayon 1.</summary>
        public static Mesh Cone(int segments = 14, string name = "Cone")
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int i = 0; i < segments; i++)
            {
                float a0 = i / (float)segments * Mathf.PI * 2f;
                float a1 = (i + 1) / (float)segments * Mathf.PI * 2f;
                Vector3 p0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
                Vector3 p1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                int v = verts.Count;
                verts.Add(p0); verts.Add(Vector3.up); verts.Add(p1);
                tris.AddRange(new[] { v, v + 1, v + 2 });
                int b = verts.Count;
                verts.Add(Vector3.zero); verts.Add(p0); verts.Add(p1);
                tris.AddRange(new[] { b, b + 1, b + 2 });
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Sapin enneigé en un seul mesh à 3 sous-meshes (0 = tronc, 1 = feuillage, 2 = neige) :
        /// un seul renderer par arbre, ce qui limite les draw calls sur mobile.
        /// Hauteur totale ~1 (à mettre à l'échelle), base à l'origine.
        /// </summary>
        public static Mesh SnowyTree(int segments = 9)
        {
            var cone = Cone(segments);
            var trunk = new List<CombineInstance>();
            var foliage = new List<CombineInstance>();
            var snow = new List<CombineInstance>();

            trunk.Add(new CombineInstance { mesh = cone, transform = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(0.06f, 0.35f, 0.06f)) });

            float[] baseY = { 0.12f, 0.38f, 0.6f };
            float[] radius = { 0.36f, 0.27f, 0.17f };
            float[] tier = { 0.42f, 0.36f, 0.4f };
            for (int i = 0; i < 3; i++)
            {
                var rot = Quaternion.Euler(0f, i * 23f, 0f);
                foliage.Add(new CombineInstance { mesh = cone, transform = Matrix4x4.TRS(new Vector3(0f, baseY[i], 0f), rot, new Vector3(radius[i], tier[i], radius[i])) });
                // Calotte de neige : cône légèrement plus petit posé sur le haut de l'étage.
                float capStart = baseY[i] + tier[i] * 0.45f;
                snow.Add(new CombineInstance { mesh = cone, transform = Matrix4x4.TRS(new Vector3(0f, capStart, 0f), rot, new Vector3(radius[i] * 0.6f, tier[i] * 0.58f, radius[i] * 0.6f)) });
            }

            var parts = new Mesh[3];
            var lists = new[] { trunk, foliage, snow };
            for (int i = 0; i < 3; i++)
            {
                parts[i] = new Mesh();
                parts[i].CombineMeshes(lists[i].ToArray(), true, true);
            }
            var mesh = new Mesh { name = "SnowyTree" };
            var combine = new CombineInstance[3];
            for (int i = 0; i < 3; i++) combine[i] = new CombineInstance { mesh = parts[i], transform = Matrix4x4.identity };
            mesh.CombineMeshes(combine, false, false);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Montagne lointaine : cône irrégulier à facettes (style low-poly propre).</summary>
        public static Mesh Mountain(int seed, int segments = 18, int rings = 5)
        {
            var rnd = new System.Random(seed);
            var verts = new List<Vector3>();
            var tris = new List<int>();
            var grid = new Vector3[rings + 1, segments];
            for (int r = 0; r <= rings; r++)
            {
                float t = r / (float)rings;
                for (int s = 0; s < segments; s++)
                {
                    float a = s / (float)segments * Mathf.PI * 2f;
                    float radius = (1f - t) * (0.85f + 0.3f * (float)rnd.NextDouble());
                    float y = t * (0.9f + 0.2f * (float)rnd.NextDouble());
                    if (r == rings) { radius = 0f; y = 1f; }
                    grid[r, s] = new Vector3(Mathf.Cos(a) * radius, y, Mathf.Sin(a) * radius);
                }
            }
            // Facettes non partagées : ombrage plat, lisible de loin.
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segments; s++)
                {
                    int s1 = (s + 1) % segments;
                    AddTri(verts, tris, grid[r, s], grid[r + 1, s], grid[r, s1]);
                    if (r + 1 < rings) AddTri(verts, tris, grid[r, s1], grid[r + 1, s], grid[r + 1, s1]);
                }
            }
            var mesh = new Mesh { name = "Mountain" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AddTri(List<Vector3> verts, List<int> tris, Vector3 a, Vector3 b, Vector3 c)
        {
            int i = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c);
            tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
        }
    }
}
