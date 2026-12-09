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
        /// Balise de bord de piste : poteau à <paramref name="sides"/> pans, pied à l'origine, petit chapeau pointu ; V de
        /// la texture le long de la hauteur (bandes orange et noires de MarkerPole). Même forme que les balises de la piste
        /// des Alpes (TrackDecor, dans l'éditeur).
        /// </summary>
        public static Mesh MarkerPole(float height = 2.1f, float radius = 0.05f, int sides = 6)
        {
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            Vector3 top = Vector3.up * height;
            for (int i = 0; i < sides; i++)
            {
                float u0 = i / (float)sides, u1 = (i + 1) / (float)sides;
                float a0 = u0 * Mathf.PI * 2f, a1 = u1 * Mathf.PI * 2f;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
                Vector3 d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                Vector3 n = (d0 + d1).normalized;
                int v = verts.Count;
                verts.Add(d0 * radius); uvs.Add(new Vector2(u0, 0f));
                verts.Add(d1 * radius); uvs.Add(new Vector2(u1, 0f));
                verts.Add(top + d1 * radius); uvs.Add(new Vector2(u1, 1f));
                verts.Add(top + d0 * radius); uvs.Add(new Vector2(u0, 1f));
                for (int k = 0; k < 4; k++) normals.Add(n);
                tris.AddRange(new[] { v, v + 3, v + 2, v, v + 2, v + 1 });
                // Chapeau : un triangle par pan vers la pointe.
                int c = verts.Count;
                verts.Add(top + Vector3.up * (radius * 0.3f)); uvs.Add(new Vector2(0.5f, 1f)); normals.Add(Vector3.up);
                tris.AddRange(new[] { v + 3, c, v + 2 });
            }
            var mesh = new Mesh { name = "MarkerPole" };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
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

        /// <summary>
        /// Sapin "réaliste" léger pour mobile (≈ 300 triangles), hauteur unitaire (y de 0 à 1).
        /// Sous-mesh 0 : tronc (écorce). Sous-mesh 1 : branches en "cartes" texturées (alpha-clip,
        /// double face) disposées en verticilles tombants, chaque branche formée de deux cartes en V.
        /// Les normales des branches sont "sphériques" (centre → extérieur, tirées vers le haut) :
        /// l'éclairage du feuillage reste doux et cohérent, quel que soit le côté visible.
        /// UV des cartes : v = 0 à la base de la branche, v = 1 à la pointe (cf. Tools/ArtGen).
        /// </summary>
        public static Mesh FirTree(int seed = 1, int whorls = 15)
        {
            var rnd = new System.Random(seed);
            float Rand(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var trunkTris = new List<int>();
            var leafTris = new List<int>();

            // --- Tronc : cône à 7 côtés, légèrement enfoncé dans la neige.
            const int sides = 7;
            float baseR = 0.028f, topR = 0.004f, y0 = -0.05f, y1 = 0.97f;
            for (int i = 0; i <= sides; i++)
            {
                float a = i / (float)sides * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                verts.Add(dir * baseR + Vector3.up * y0); normals.Add(dir); uvs.Add(new Vector2(i / (float)sides * 2f, 0f));
                verts.Add(dir * topR + Vector3.up * y1); normals.Add(dir); uvs.Add(new Vector2(i / (float)sides * 2f, 9f));
            }
            for (int i = 0; i < sides; i++)
            {
                int a = i * 2, b = a + 1, c = a + 2, d = a + 3;
                trunkTris.AddRange(new[] { a, b, c, c, b, d });
            }

            // --- Branches.
            float startY = 0.1f, endY = 0.93f;
            for (int w = 0; w < whorls; w++)
            {
                float t = w / (float)(whorls - 1);              // 0 = bas, 1 = sommet
                float y = Mathf.Lerp(startY, endY, t) + Rand(-0.012f, 0.012f);
                float length = 0.03f + 0.27f * Mathf.Pow(1f - t, 0.85f) * Rand(0.9f, 1.1f);
                int count = Mathf.RoundToInt(Mathf.Lerp(8f, 4f, t));
                float droop = Mathf.Lerp(24f, 8f, t) * Mathf.Deg2Rad;
                float phase = Rand(0f, Mathf.PI * 2f);
                for (int b = 0; b < count; b++)
                {
                    float yaw = phase + b / (float)count * Mathf.PI * 2f + Rand(-0.25f, 0.25f);
                    var dir = new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw));
                    float l = length * Rand(0.85f, 1.12f);
                    float d = droop + Rand(-0.08f, 0.08f);
                    var axis = (dir * Mathf.Cos(d) - Vector3.up * Mathf.Sin(d)).normalized;
                    var side = Vector3.Cross(Vector3.up, dir).normalized;
                    var basePos = new Vector3(0f, y, 0f) + dir * 0.01f;
                    // Deux cartes en V (±32° autour de l'axe de la branche) : lisibles de profil comme de dessus.
                    for (int k = -1; k <= 1; k += 2)
                    {
                        var cardSide = Quaternion.AngleAxis(32f * k, axis) * side;
                        AddCard(verts, normals, uvs, leafTris, basePos, axis, cardSide, l, l * 0.9f, y);
                    }
                }
            }
            // Cime : deux cartes verticales croisées.
            for (int k = 0; k < 2; k++)
            {
                var side = k == 0 ? Vector3.right : Vector3.forward;
                AddCard(verts, normals, uvs, leafTris, new Vector3(0f, 0.86f, 0f), Vector3.up, side, 0.15f, 0.07f, 0.95f);
            }

            var mesh = new Mesh { name = "FirTree" };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(trunkTris, 0);
            mesh.SetTriangles(leafTris, 1);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AddCard(List<Vector3> verts, List<Vector3> normals, List<Vector2> uvs, List<int> tris,
                                    Vector3 basePos, Vector3 axis, Vector3 side, float length, float width, float height)
        {
            int i = verts.Count;
            Vector3 tip = basePos + axis * length;
            Vector3 hw = side * (width * 0.5f);
            Vector3[] p = { basePos - hw, basePos + hw, tip - hw, tip + hw };
            Vector2[] uv = { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
            for (int k = 0; k < 4; k++)
            {
                // Normale "sphérique" : depuis un point de l'axe du tronc un peu plus bas, tirée vers le haut.
                Vector3 n = (p[k] - new Vector3(0f, height - 0.15f, 0f)).normalized + Vector3.up * 0.6f;
                verts.Add(p[k]);
                normals.Add(n.normalized);
                uvs.Add(uv[k]);
            }
            tris.AddRange(new[] { i, i + 2, i + 1, i + 1, i + 2, i + 3 });
        }

        private static void AddTri(List<Vector3> verts, List<int> tris, Vector3 a, Vector3 b, Vector3 c)
        {
            int i = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c);
            tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
        }
    }
}
