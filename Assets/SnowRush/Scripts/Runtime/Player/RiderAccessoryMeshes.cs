using System;
using System.Collections.Generic;
using UnityEngine;

namespace SnowRush.Player
{
    /// <summary>
    /// Accessoires des riders modélisés par code, en mètres, dans le repère du personnage :
    /// x = sa droite, y = le haut, z = devant lui.
    ///   - bonnet tricoté posé sur le casque : calotte (sous-maillage 0), revers côtelé (1), pompon (2) ;
    ///   - sac à dos de freeride : corps (0), rabat et poche (1), sangles de compression (2) ;
    ///   - lampe frontale : boîtier (0), vitre (1).
    /// Les tailles sont prises sur le casque et le dos de notre rider (Tools/ArtGen/RiderSource).
    /// </summary>
    public static class RiderAccessoryMeshes
    {
        // Bonnet : demi-ellipsoïde un peu plus grand que le casque (casque : 0,20 m de large, 0,25 m de profondeur).
        private const float BeanieHalfWidth = 0.112f, BeanieHalfDepth = 0.14f, BeanieHeight = 0.14f;
        // Bord inférieur incliné : au-dessus du masque devant, plus bas derrière (mètres par rapport au centre).
        private const float BeanieEdgeFront = 0.04f, BeanieEdgeBack = -0.015f;
        private const float PompomRadius = 0.045f;
        private const int BeanieSegments = 28, BeanieRings = 9;

        /// <summary>Bonnet, origine au centre de la calotte (le centre du casque, à hauteur des tempes).</summary>
        public static Mesh Beanie()
        {
            var b = new Builder(3);

            // Calotte : ellipsoïde du bord incliné jusqu'au sommet.
            b.Grid(0, BeanieSegments, BeanieRings, (u, v) =>
            {
                float theta = u * Mathf.PI * 2f;
                float phi = Mathf.Lerp(EdgeAngle(theta), Mathf.PI * 0.5f, v);
                return Ellipsoid(theta, phi, 1f);
            }, (u, v) =>
            {
                float theta = u * Mathf.PI * 2f;
                float phi = Mathf.Lerp(EdgeAngle(theta), Mathf.PI * 0.5f, v);
                return EllipsoidNormal(Ellipsoid(theta, phi, 1f));
            }, new Vector2(10f, 3f));

            // Revers : bourrelet autour du bord (rayon relatif, hauteur au-dessus du bord).
            Vector2[] cuff =
            {
                new Vector2(0.985f, 0.05f), new Vector2(1.045f, 0.049f), new Vector2(1.075f, 0.04f), new Vector2(1.085f, 0.024f),
                new Vector2(1.075f, 0.008f), new Vector2(1.045f, -0.002f), new Vector2(0.985f, -0.004f),
            };
            Func<float, float, Vector3> cuffPoint = (u, v) =>
            {
                float theta = u * Mathf.PI * 2f;
                float t = v * (cuff.Length - 1);
                int i = Mathf.Min((int)t, cuff.Length - 2);
                var c = Vector2.Lerp(cuff[i], cuff[i + 1], t - i);
                float h = EdgeHeight(theta) + c.y;
                float phi = Mathf.Asin(Mathf.Clamp(h / BeanieHeight, -1f, 1f));
                return Ellipsoid(theta, phi, c.x);
            };
            b.Grid(1, BeanieSegments, cuff.Length - 1, cuffPoint, null, new Vector2(12f, 1f), reverse: true);

            // Pompon : boule un peu irrégulière posée sur le sommet.
            var top = new Vector3(0f, BeanieHeight + PompomRadius * 0.62f, 0f);
            b.Grid(2, 14, 9, (u, v) =>
            {
                Vector3 n = Sphere(u, v);
                // Relief périodique autour (pas de couture) et nul aux pôles.
                float fluff = 1f + 0.07f * Mathf.Sin(u * Mathf.PI * 14f + v * 11f) * Mathf.Sin(v * Mathf.PI) * Mathf.Sin(v * 23f + 1.3f);
                return top + n * (PompomRadius * fluff);
            }, (u, v) => Sphere(u, v), Vector2.one);

            return b.ToMesh("Bonnet");
        }

        // Sac à dos (mètres) : corps 0,30 × 0,40 × 0,13 ; z vers le dos du rider.
        private static readonly Vector3 PackSize = new Vector3(0.30f, 0.40f, 0.13f);

        /// <summary>Sac à dos, origine au centre du corps du sac ; sa face +z se pose contre le dos.</summary>
        public static Mesh Backpack()
        {
            var b = new Builder(3);
            float outer = -PackSize.z * 0.5f; // face extérieure (vers l'arrière du rider)
            b.RoundedBox(0, Vector3.zero, PackSize, 0.045f);
            // Rabat sur le dessus, légèrement plus large et plus profond que le sac.
            b.RoundedBox(1, new Vector3(0f, PackSize.y * 0.5f - 0.035f, -0.006f), new Vector3(0.305f, 0.10f, 0.145f), 0.035f);
            // Poche extérieure.
            b.RoundedBox(1, new Vector3(0f, -0.075f, outer - 0.012f), new Vector3(0.2f, 0.17f, 0.05f), 0.02f);
            // Sangles de compression verticales et sangle de poitrine du rabat.
            b.RoundedBox(2, new Vector3(-0.118f, -0.01f, outer - 0.004f), new Vector3(0.026f, 0.36f, 0.014f), 0.006f);
            b.RoundedBox(2, new Vector3(0.118f, -0.01f, outer - 0.004f), new Vector3(0.026f, 0.36f, 0.014f), 0.006f);
            b.RoundedBox(2, new Vector3(0f, PackSize.y * 0.5f - 0.04f, outer - 0.017f), new Vector3(0.03f, 0.075f, 0.012f), 0.005f);
            return b.ToMesh("Sac à dos");
        }

        /// <summary>
        /// Lampe frontale clipsée à l'avant du casque : boîtier (sous-maillage 0) et vitre (1), origine au centre du
        /// boîtier, vitre vers +z.
        /// </summary>
        public static Mesh Headlamp()
        {
            var b = new Builder(2);
            b.RoundedBox(0, Vector3.zero, new Vector3(0.058f, 0.034f, 0.026f), 0.009f);
            b.RoundedBox(1, new Vector3(0f, 0f, 0.0125f), new Vector3(0.04f, 0.022f, 0.005f), 0.002f);
            return b.ToMesh("Lampe frontale");
        }

        // ------------------------------------------------------------------ Bonnet : géométrie

        private static float EdgeHeight(float theta)
            => Mathf.Lerp(BeanieEdgeBack, BeanieEdgeFront, 0.5f + 0.5f * Mathf.Cos(theta));

        private static float EdgeAngle(float theta)
            => Mathf.Asin(Mathf.Clamp(EdgeHeight(theta) / BeanieHeight, -1f, 1f));

        /// <summary>Point de l'ellipsoïde du bonnet (theta = 0 devant, vers la droite ; phi = latitude), rayon relatif.</summary>
        private static Vector3 Ellipsoid(float theta, float phi, float radius)
        {
            float c = Mathf.Cos(phi) * radius;
            return new Vector3(BeanieHalfWidth * c * Mathf.Sin(theta), BeanieHeight * Mathf.Sin(phi), BeanieHalfDepth * c * Mathf.Cos(theta));
        }

        private static Vector3 EllipsoidNormal(Vector3 p)
            => new Vector3(p.x / (BeanieHalfWidth * BeanieHalfWidth), p.y / (BeanieHeight * BeanieHeight),
                           p.z / (BeanieHalfDepth * BeanieHalfDepth)).normalized;

        /// <summary>Sphère unité : u autour de l'axe vertical, v du pôle bas (0) au pôle haut (1).</summary>
        private static Vector3 Sphere(float u, float v)
        {
            float theta = u * Mathf.PI * 2f;
            float phi = (v - 0.5f) * Mathf.PI;
            return new Vector3(Mathf.Cos(phi) * Mathf.Sin(theta), Mathf.Sin(phi), Mathf.Cos(phi) * Mathf.Cos(theta));
        }

        // ------------------------------------------------------------------ Construction

        private sealed class Builder
        {
            private readonly List<Vector3> _vertices = new List<Vector3>();
            private readonly List<Vector3> _normals = new List<Vector3>();
            private readonly List<Vector2> _uvs = new List<Vector2>();
            private readonly List<int>[] _triangles;

            public Builder(int submeshes)
            {
                _triangles = new List<int>[submeshes];
                for (int i = 0; i < submeshes; i++) _triangles[i] = new List<int>();
            }

            /// <summary>
            /// Surface paramétrée (u autour, v vers le haut), faces vers l'extérieur quand u tourne de l'avant vers la
            /// droite du personnage et v monte. Normales données, ou calculées par différences si <paramref name="normal"/> est null.
            /// </summary>
            public void Grid(int submesh, int nu, int nv, Func<float, float, Vector3> point,
                             Func<float, float, Vector3> normal, Vector2 uvScale, bool reverse = false)
            {
                int start = _vertices.Count;
                const float e = 1e-3f;
                for (int j = 0; j <= nv; j++)
                {
                    float v = (float)j / nv;
                    for (int i = 0; i <= nu; i++)
                    {
                        float u = (float)i / nu;
                        Vector3 p = point(u, v);
                        Vector3 n;
                        if (normal != null)
                        {
                            n = normal(u, v);
                        }
                        else
                        {
                            // Dérivées, et non simples différences : sur le revers du bonnet (bande de quelques
                            // millimètres), le produit des différences valait ~1e-7, sous le seuil de
                            // Vector3.normalized (1e-5), qui rendait alors des normales nulles. URP les normalise
                            // par pixel : NaN, que le bloom étalait sur tout l'écran (aperçu de Braise tout blanc).
                            float v0 = Mathf.Max(0f, v - e), v1 = Mathf.Min(1f, v + e);
                            Vector3 du = (point(u + e, v) - point(u - e, v)) / (2f * e);
                            Vector3 dv = (point(u, v1) - point(u, v0)) / (v1 - v0);
                            n = Vector3.Cross(du, dv);
                            if (reverse) n = -n;
                        }
                        _vertices.Add(p);
                        _normals.Add(UnitNormal(n, p));
                        _uvs.Add(new Vector2(u * uvScale.x, v * uvScale.y));
                    }
                }
                var tris = _triangles[submesh];
                int row = nu + 1;
                for (int j = 0; j < nv; j++)
                {
                    for (int i = 0; i < nu; i++)
                    {
                        int a = start + j * row + i, bb = a + 1, c = a + row, d = c + 1;
                        if (!reverse)
                        {
                            tris.Add(d); tris.Add(c); tris.Add(a);
                            tris.Add(d); tris.Add(a); tris.Add(bb);
                        }
                        else
                        {
                            tris.Add(a); tris.Add(c); tris.Add(d);
                            tris.Add(bb); tris.Add(a); tris.Add(d);
                        }
                    }
                }
            }

            /// <summary>Boîte aux arêtes arrondies (rayon <paramref name="radius"/>), normales lisses.</summary>
            public void RoundedBox(int submesh, Vector3 center, Vector3 size, float radius, int steps = 3)
            {
                Vector3 half = size * 0.5f;
                radius = Mathf.Min(radius, Mathf.Min(half.x, Mathf.Min(half.y, half.z)) * 0.95f);
                Vector3 inner = half - Vector3.one * radius;
                // Faces : normale, axes u et v tels que u × v = normale (triangles tournés vers l'extérieur).
                Vector3[,] faces =
                {
                    { Vector3.forward, Vector3.right, Vector3.up }, { Vector3.back, Vector3.left, Vector3.up },
                    { Vector3.right, Vector3.back, Vector3.up }, { Vector3.left, Vector3.forward, Vector3.up },
                    { Vector3.up, Vector3.right, Vector3.back }, { Vector3.down, Vector3.right, Vector3.forward },
                };
                for (int f = 0; f < 6; f++)
                {
                    Vector3 n = faces[f, 0], ua = faces[f, 1], va = faces[f, 2];
                    float[] us = Axis(Abs(Vector3.Scale(ua, half)), Abs(Vector3.Scale(ua, inner)), radius, steps);
                    float[] vs = Axis(Abs(Vector3.Scale(va, half)), Abs(Vector3.Scale(va, inner)), radius, steps);
                    int start = _vertices.Count;
                    float hn = Abs(Vector3.Scale(n, half));
                    for (int j = 0; j < vs.Length; j++)
                    {
                        for (int i = 0; i < us.Length; i++)
                        {
                            Vector3 p = n * hn + ua * us[i] + va * vs[j];
                            Vector3 q = new Vector3(Mathf.Clamp(p.x, -inner.x, inner.x), Mathf.Clamp(p.y, -inner.y, inner.y),
                                                    Mathf.Clamp(p.z, -inner.z, inner.z));
                            Vector3 dir = p - q;
                            Vector3 normal = dir.sqrMagnitude > 1e-12f ? dir.normalized : n;
                            _vertices.Add(center + q + normal * radius);
                            _normals.Add(normal);
                            _uvs.Add(Vector2.zero);
                        }
                    }
                    var tris = _triangles[submesh];
                    int row = us.Length;
                    for (int j = 0; j < vs.Length - 1; j++)
                    {
                        for (int i = 0; i < us.Length - 1; i++)
                        {
                            int a = start + j * row + i, bb = a + 1, c = a + row, d = c + 1;
                            tris.Add(d); tris.Add(c); tris.Add(a);
                            tris.Add(d); tris.Add(a); tris.Add(bb);
                        }
                    }
                }
            }

            private static float Abs(Vector3 v) => Mathf.Abs(v.x) + Mathf.Abs(v.y) + Mathf.Abs(v.z);

            /// <summary>
            /// Normale unitaire, sans le seuil de <see cref="Vector3.normalized"/> (qui rend zéro sous 1e-5) ; si elle
            /// est vraiment nulle ou invalide : direction depuis le centre de l'accessoire, sinon le haut.
            /// Une normale nulle donne des NaN dans l'éclairage d'URP.
            /// </summary>
            internal static Vector3 UnitNormal(Vector3 n, Vector3 position)
            {
                double length = Math.Sqrt((double)n.x * n.x + (double)n.y * n.y + (double)n.z * n.z);
                if (length > 1e-12 && !double.IsInfinity(length)) return n / (float)length;
                double radial = Math.Sqrt((double)position.x * position.x + (double)position.y * position.y + (double)position.z * position.z);
                if (radial > 1e-12 && !double.IsInfinity(radial)) return position / (float)radial;
                return Vector3.up;
            }

            /// <summary>Coordonnées le long d'une face : arrondi (pas angulaires réguliers), partie plate, arrondi.</summary>
            private static float[] Axis(float half, float inner, float radius, int steps)
            {
                var list = new List<float>();
                for (int k = steps; k >= 0; k--) list.Add(-(inner + radius * Mathf.Tan(Mathf.PI * 0.25f * k / steps)));
                for (int k = 0; k <= steps; k++) list.Add(inner + radius * Mathf.Tan(Mathf.PI * 0.25f * k / steps));
                return list.ToArray();
            }

            public Mesh ToMesh(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(_vertices);
                mesh.SetNormals(_normals);
                mesh.SetUVs(0, _uvs);
                mesh.subMeshCount = _triangles.Length;
                for (int i = 0; i < _triangles.Length; i++) mesh.SetTriangles(_triangles[i], i);
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
