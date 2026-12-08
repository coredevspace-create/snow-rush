using System.Collections.Generic;
using UnityEngine;

namespace SnowRush.Level
{
    /// <summary>
    /// Maillages des projecteurs de piste, construits par code (aucun modèle à télécharger) :
    /// mât effilé avec bras et boîtier de lampe (deux sous-maillages : métal, vitre), faisceau en cône, halo.
    /// Repère du mât : base au sol à l'origine, +Y vers le haut, +X vers la piste (le bras et la lampe).
    /// </summary>
    public static class FloodlightMeshes
    {
        /// <summary>Hauteur du mât (m).</summary>
        public const float Height = 15f;
        /// <summary>Longueur du bras qui porte la lampe au-dessus du bord de la piste.</summary>
        public const float ArmLength = 2.4f;
        /// <summary>Angle entre l'axe de la lampe et la verticale, vers la piste (degrés) : la lampe vise le milieu de la piste.</summary>
        public const float LampTilt = 60f;

        /// <summary>Centre de la vitre de la lampe (repère du mât) : départ du faisceau et du halo.</summary>
        public static Vector3 LensCenter => new Vector3(ArmLength + 0.35f, Height + 0.02f, 0f) + LampDown * 0.2f;

        /// <summary>Direction vers laquelle la lampe éclaire (repère du mât).</summary>
        public static Vector3 LampDown => Quaternion.Euler(0f, 0f, LampTilt) * Vector3.down;

        /// <summary>Mât, bras et boîtier (sous-maillage 0, métal) et vitre de la lampe (sous-maillage 1).</summary>
        public static Mesh Mast()
        {
            var b = new Builder();
            // Mât effilé, huit pans.
            b.Prism(0, Vector3.zero, Height + 0.2f, 0.17f, 0.1f, 8);
            // Socle.
            b.Box(0, new Vector3(0f, 0.2f, 0f), new Vector3(0.7f, 0.4f, 0.7f), Quaternion.identity);
            // Bras, légèrement montant vers la piste.
            var armRot = Quaternion.Euler(0f, 0f, 6f);
            b.Box(0, new Vector3(ArmLength * 0.5f, Height - 0.05f, 0f), new Vector3(ArmLength + 0.2f, 0.12f, 0.14f), armRot);
            // Boîtier de la lampe, incliné vers la piste ; vitre sous le boîtier.
            var tilt = Quaternion.Euler(0f, 0f, LampTilt);
            var head = new Vector3(ArmLength + 0.35f, Height + 0.02f, 0f);
            b.Box(0, head, new Vector3(1.0f, 0.32f, 0.78f), tilt);
            b.Quad(1, head + tilt * new Vector3(0f, -0.17f, 0f), tilt * new Vector3(0.42f, 0f, 0f), tilt * new Vector3(0f, 0f, 0.34f),
                   tilt * Vector3.down);
            return b.ToMesh("Floodlight mast", 2);
        }

        /// <summary>
        /// Faisceau : cône ouvert, axe le long de -Y, de la lampe (rayon <paramref name="topRadius"/>) jusqu'à
        /// <paramref name="length"/> m (rayon <paramref name="bottomRadius"/>). Alpha des sommets : 1 en haut, 0 en bas.
        /// </summary>
        public static Mesh Cone(float length, float topRadius, float bottomRadius, int sides = 16)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var colors = new List<Color>();
            var triangles = new List<int>();
            float slope = (bottomRadius - topRadius) / Mathf.Max(length, 0.01f);
            for (int i = 0; i <= sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides;
                var radial = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var normal = (radial + Vector3.up * slope).normalized;
                vertices.Add(radial * topRadius);
                vertices.Add(radial * bottomRadius + Vector3.down * length);
                normals.Add(normal);
                normals.Add(normal);
                colors.Add(new Color(1f, 1f, 1f, 1f));
                colors.Add(new Color(1f, 1f, 1f, 0f));
            }
            for (int i = 0; i < sides; i++)
            {
                int v = i * 2;
                triangles.Add(v); triangles.Add(v + 2); triangles.Add(v + 1);
                triangles.Add(v + 1); triangles.Add(v + 2); triangles.Add(v + 3);
            }
            var mesh = new Mesh { name = "Floodlight cone" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Carré de 1 m centré sur l'origine (le shader du halo le tourne vers la caméra).</summary>
        public static Mesh GlowQuad()
        {
            var mesh = new Mesh { name = "Lamp glow" };
            mesh.SetVertices(new List<Vector3> { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f) });
            mesh.SetUVs(0, new List<Vector2> { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) });
            mesh.SetNormals(new List<Vector3> { Vector3.back, Vector3.back, Vector3.back, Vector3.back });
            mesh.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
            // Le halo grandit avec la distance dans le shader : bornes larges pour qu'il ne soit pas coupé trop tôt.
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 8f);
            return mesh;
        }

        /// <summary>Petit assembleur de maillages à facettes (normales par face).</summary>
        private sealed class Builder
        {
            private readonly List<Vector3> _vertices = new List<Vector3>();
            private readonly List<Vector3> _normals = new List<Vector3>();
            private readonly List<int>[] _triangles = { new List<int>(), new List<int>() };

            public void Quad(int sub, Vector3 center, Vector3 halfRight, Vector3 halfForward, Vector3 normal)
            {
                int v = _vertices.Count;
                _vertices.Add(center - halfRight - halfForward);
                _vertices.Add(center + halfRight - halfForward);
                _vertices.Add(center + halfRight + halfForward);
                _vertices.Add(center - halfRight + halfForward);
                for (int i = 0; i < 4; i++) _normals.Add(normal);
                // Sens des triangles choisi pour que la face regarde du côté de la normale (Unity : un triangle est vu de
                // face quand Cross(b - a, c - a) pointe vers la caméra ; pour (v0, v1, v2), c'est Cross(right, forward)).
                bool flip = Vector3.Dot(Vector3.Cross(halfRight, halfForward), normal) < 0f;
                var t = _triangles[sub];
                if (flip) { t.Add(v); t.Add(v + 2); t.Add(v + 1); t.Add(v); t.Add(v + 3); t.Add(v + 2); }
                else { t.Add(v); t.Add(v + 1); t.Add(v + 2); t.Add(v); t.Add(v + 2); t.Add(v + 3); }
            }

            public void Box(int sub, Vector3 center, Vector3 size, Quaternion rotation)
            {
                Vector3 x = rotation * new Vector3(size.x * 0.5f, 0f, 0f);
                Vector3 y = rotation * new Vector3(0f, size.y * 0.5f, 0f);
                Vector3 z = rotation * new Vector3(0f, 0f, size.z * 0.5f);
                Quad(sub, center + y, x, z, y.normalized);
                Quad(sub, center - y, x, z, -y.normalized);
                Quad(sub, center + x, y, z, x.normalized);
                Quad(sub, center - x, y, z, -x.normalized);
                Quad(sub, center + z, x, y, z.normalized);
                Quad(sub, center - z, x, y, -z.normalized);
            }

            /// <summary>Prisme vertical effilé (rayon <paramref name="bottomRadius"/> en bas, <paramref name="topRadius"/> en haut).</summary>
            public void Prism(int sub, Vector3 bottom, float height, float bottomRadius, float topRadius, int sides)
            {
                for (int i = 0; i < sides; i++)
                {
                    float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                    var d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
                    var d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                    var n = ((d0 + d1) * 0.5f).normalized;
                    int v = _vertices.Count;
                    _vertices.Add(bottom + d0 * bottomRadius);
                    _vertices.Add(bottom + d1 * bottomRadius);
                    _vertices.Add(bottom + d1 * topRadius + Vector3.up * height);
                    _vertices.Add(bottom + d0 * topRadius + Vector3.up * height);
                    for (int k = 0; k < 4; k++) _normals.Add(n);
                    var t = _triangles[sub];
                    t.Add(v); t.Add(v + 2); t.Add(v + 1);
                    t.Add(v); t.Add(v + 3); t.Add(v + 2);
                }
            }

            public Mesh ToMesh(string name, int subMeshes)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(_vertices);
                mesh.SetNormals(_normals);
                mesh.subMeshCount = subMeshes;
                for (int i = 0; i < subMeshes; i++) mesh.SetTriangles(_triangles[i], i);
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
