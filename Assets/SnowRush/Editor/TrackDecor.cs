using System.Collections.Generic;
using SnowRush.Level;
using SnowRush.Player;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SnowRush.EditorTools
{
    /// <summary>
    /// Habillage de la piste d'essai, construit par code :
    /// - filets orange de bord de piste par tronçons (les toucher fait chuter, comme un vrai filet) ;
    /// - balises orange et noires tous les 25 m de chaque côté (repères de vitesse) ;
    /// - banderoles « SNOW RUSH » tournées vers les riders qui arrivent ;
    /// - arche de départ ;
    /// - tremplins marqués : lignes bleues sur les bords et la lèvre, drapeaux, balises d'approche.
    /// Textures : <c>Tools/ArtGen/generate_decor_textures.py</c> (Art/Generated/Decor, créées pour le projet).
    /// </summary>
    internal static class TrackDecor
    {
        private const string TextureFolder = SnowRushProjectSetup.Root + "/Art/Generated/Decor";
        private const string MeshFolder = SnowRushProjectSetup.Root + "/Art/Placeholder/Meshes/Decor";

        private sealed class Materials
        {
            public Material Net, Post, Marker, Paint, FlagRed, FlagBlue, Banner;
            public Material[] Banners;
            public Material Start;
        }

        public static void Build(SlopeTerrain terrain, float finishZ, System.Random rnd)
        {
            EditorFolders.Ensure(MeshFolder);
            var m = CreateMaterials();
            var root = new GameObject("TrackDecor").transform;
            BuildNets(root, terrain, m, rnd, finishZ);
            BuildMarkers(root, terrain, m, finishZ);
            BuildBanners(root, terrain, m, finishZ);
            BuildStartArch(root, terrain, m, 22f);
            DecorateKickers(m);
        }

        // ------------------------------------------------------------------ Filets

        private static void BuildNets(Transform root, SlopeTerrain t, Materials m, System.Random rnd, float finishZ)
        {
            var parent = new GameObject("Nets").transform;
            parent.SetParent(root, false);
            float x = t.rideableWidth * 0.5f + 2f;
            int index = 0;
            foreach (float side in new[] { -1f, 1f })
            {
                float z = 35f + (float)rnd.NextDouble() * 25f;
                while (z < finishZ - 15f)
                {
                    float z1 = Mathf.Min(z + Mathf.Lerp(45f, 95f, (float)rnd.NextDouble()), finishZ - 10f);
                    if (z1 - z > 15f) NetSegment(parent, t, m, side * x, z, z1, index++);
                    z = z1 + Mathf.Lerp(12f, 35f, (float)rnd.NextDouble());
                }
            }
        }

        private static void NetSegment(Transform parent, SlopeTerrain t, Materials m, float x, float z0, float z1, int index)
        {
            const float height = 1.4f, step = 2f;
            var data = new MeshData(2);
            Vector3 inward = new Vector3(-Mathf.Sign(x), 0f, 0f);
            int n = Mathf.Max(1, Mathf.CeilToInt((z1 - z0) / step));
            float dist = 0f;
            Vector3 prev = Vector3.zero;
            int prevBottom = -1, prevTop = -1;
            for (int i = 0; i <= n; i++)
            {
                Vector3 g = t.SampleWorld(x, Mathf.Lerp(z0, z1, i / (float)n));
                if (i > 0) dist += Vector3.Distance(g, prev);
                prev = g;
                int bottom = data.Vertex(g + Vector3.up * 0.05f, inward, new Vector2(dist / height, 0f));
                int top = data.Vertex(g + Vector3.up * height, inward, new Vector2(dist / height, 1f));
                if (i > 0) data.Quad(0, prevBottom, bottom, top, prevTop);
                prevBottom = bottom;
                prevTop = top;
                if (i % 2 == 0) data.Prism(1, g - Vector3.up * 0.25f, Vector3.up, height + 0.4f, 0.045f, 6);
            }
            var go = Place(parent, $"Net_{index:00}", data, MeshFolder + $"/Net_{index:00}.asset", m.Net, m.Post);
            var col = go.AddComponent<MeshCollider>();
            col.sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
            go.AddComponent<Obstacle>().blocksCamera = false;
        }

        // ------------------------------------------------------------------ Balises

        private static void BuildMarkers(Transform root, SlopeTerrain t, Materials m, float finishZ)
        {
            var parent = new GameObject("Markers").transform;
            parent.SetParent(root, false);
            float x = t.rideableWidth * 0.5f + 0.8f;
            const float spacing = 25f, chunk = 200f;
            int index = 0;
            foreach (float side in new[] { -1f, 1f })
            {
                for (float c0 = 0f; c0 < finishZ + 40f; c0 += chunk)
                {
                    var data = new MeshData(1);
                    for (float z = c0 + (side > 0f ? spacing * 0.5f : 0f) + 12f; z < Mathf.Min(c0 + chunk, finishZ + 40f); z += spacing)
                        data.Prism(0, t.SampleWorld(side * x, z) - Vector3.up * 0.3f, Vector3.up, 2.1f, 0.05f, 6);
                    if (data.VertexCount > 0) Place(parent, $"Markers_{index:00}", data, MeshFolder + $"/Markers_{index:00}.asset", m.Marker);
                    index++;
                }
            }
        }

        // ------------------------------------------------------------------ Banderoles

        private static void BuildBanners(Transform root, SlopeTerrain t, Materials m, float finishZ)
        {
            var parent = new GameObject("Banners").transform;
            parent.SetParent(root, false);
            float x = t.rideableWidth * 0.5f + 4.5f;
            int index = 0;
            for (float z = 70f; z < finishZ - 20f; z += 80f, index++)
            {
                float side = index % 2 == 0 ? -1f : 1f;
                int variant = (index / 2) % m.Banners.Length;
                bool mirror = side > 0f && variant == 2; // flèches : toujours vers l'aval
                Banner(parent, t, m.Banners[variant], m.Post, side * x, z, 5.6f, 1.4f, 0.8f, mirror, $"Banner_{index:00}");
            }
        }

        private static void Banner(Transform parent, SlopeTerrain t, Material face, Material post, float x, float z, float width,
                                   float height, float bottom, bool mirror, string name)
        {
            float side = Mathf.Sign(x);
            // Tournée vers le centre de la piste et vers l'amont : on la lit en arrivant.
            Vector3 normal = new Vector3(-side, 0f, -0.6f).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, -normal).normalized;
            Vector3 centerGround = t.SampleWorld(x, z);
            Vector3 a = t.SampleWorld(x - right.x * width * 0.5f, z - right.z * width * 0.5f);
            Vector3 b = t.SampleWorld(x + right.x * width * 0.5f, z + right.z * width * 0.5f);
            float baseY = Mathf.Max(a.y, b.y) + bottom;
            Vector3 c = new Vector3(centerGround.x, baseY + height * 0.5f, centerGround.z);

            var data = new MeshData(2);
            Vector3 hw = right * (width * 0.5f), hh = Vector3.up * (height * 0.5f);
            float u0 = mirror ? 1f : 0f, u1 = mirror ? 0f : 1f;
            int v = data.Vertex(c - hw - hh, normal, new Vector2(u0, 0f));
            data.Vertex(c + hw - hh, normal, new Vector2(u1, 0f));
            data.Vertex(c - hw + hh, normal, new Vector2(u0, 1f));
            data.Vertex(c + hw + hh, normal, new Vector2(u1, 1f));
            data.Quad(0, v + 2, v + 3, v + 1, v);
            foreach (var foot in new[] { a, b })
                data.Prism(1, new Vector3(foot.x, foot.y - 0.3f, foot.z), Vector3.up, baseY + height + 0.15f - (foot.y - 0.3f), 0.06f, 6);
            var go = Place(parent, name, data, $"{MeshFolder}/{name}.asset", face, post);
            // Collision : une boîte tournée comme la banderole (on chute si on la percute).
            var colliderGo = new GameObject("Collider");
            colliderGo.transform.SetParent(go.transform, false);
            colliderGo.transform.SetPositionAndRotation(c - Vector3.up * (bottom * 0.5f), Quaternion.LookRotation(normal, Vector3.up));
            var col = colliderGo.AddComponent<BoxCollider>();
            col.size = new Vector3(width, height + bottom, 0.25f);
            colliderGo.AddComponent<Obstacle>().blocksCamera = false;
        }

        private static void BuildStartArch(Transform root, SlopeTerrain t, Materials m, float z)
        {
            var parent = new GameObject("StartArch").transform;
            parent.SetParent(root, false);
            const float halfSpan = 7f, poleHeight = 8f, bannerHeight = 3f;
            Vector3 left = t.SampleWorld(-halfSpan, z), right = t.SampleWorld(halfSpan, z);
            float top = Mathf.Max(left.y, right.y) + poleHeight;
            var data = new MeshData(2);
            Vector3 n = Vector3.back; // tournée vers le rider au départ
            Vector3 c = new Vector3(0f, top - bannerHeight * 0.5f - 0.3f, (left.z + right.z) * 0.5f);
            Vector3 hw = Vector3.right * (halfSpan - 0.2f), hh = Vector3.up * (bannerHeight * 0.5f);
            int v = data.Vertex(c - hw - hh, n, new Vector2(0f, 0f));
            data.Vertex(c + hw - hh, n, new Vector2(1f, 0f));
            data.Vertex(c - hw + hh, n, new Vector2(0f, 1f));
            data.Vertex(c + hw + hh, n, new Vector2(1f, 1f));
            data.Quad(0, v + 2, v + 3, v + 1, v);
            foreach (var foot in new[] { left, right })
                data.Prism(1, foot - Vector3.up * 0.4f, Vector3.up, top - foot.y + 0.4f, 0.22f, 8);
            Place(parent, "StartArch", data, MeshFolder + "/StartArch.asset", m.Start, m.FlagBlue);
        }

        // ------------------------------------------------------------------ Tremplins

        private static void DecorateKickers(Materials m)
        {
            var root = GameObject.Find("Kickers");
            if (root == null) return;
            var kickers = root.GetComponentsInChildren<KickerRamp>();
            int index = 0;
            foreach (var k in kickers)
            {
                var data = new MeshData(3);
                float hw = k.width * 0.5f;
                // Lèvre et bords peints en bleu (comme les lignes de colorant des snowparks).
                Stripe(data, k, -hw + 0.02f, hw - 0.02f, Mathf.Clamp01((k.length - 0.45f) / k.length), 1f);
                Stripe(data, k, -hw + 0.03f, -hw + 0.2f, 0.06f, 1f);
                Stripe(data, k, hw - 0.2f, hw - 0.03f, 0.06f, 1f);

                // Drapeaux aux coins de la lèvre, balises d'approche.
                foreach (float side in new[] { -1f, 1f })
                {
                    Vector3 basePos = new Vector3(side * (hw + 0.45f), -0.3f, k.length - 0.2f);
                    float poleH = k.height + 1.9f;
                    data.Prism(2, basePos, Vector3.up, poleH, 0.04f, 6);
                    Vector3 top = basePos + Vector3.up * poleH;
                    Vector3 outward = new Vector3(side, 0f, 0f);
                    int v = data.Vertex(top, Vector3.back, new Vector2(0f, 1f));
                    data.Vertex(top - Vector3.up * 0.6f, Vector3.back, new Vector2(0f, 0f));
                    data.Vertex(top - Vector3.up * 0.3f + outward * 0.9f, Vector3.back, new Vector2(1f, 0.5f));
                    data.Triangle(1, v, v + 2, v + 1);
                    for (int i = 1; i <= 2; i++)
                        data.Prism(2, new Vector3(side * (hw + 0.35f), -0.3f, -5f * i), Vector3.up, 1.5f, 0.04f, 6);
                }
                var go = new GameObject("KickerMarks", typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(k.transform, false);
                go.GetComponent<MeshFilter>().sharedMesh = SaveMesh(data.ToMesh("KickerMarks"), $"{MeshFolder}/KickerMarks_{index:00}.asset");
                go.GetComponent<MeshRenderer>().sharedMaterials = new[] { m.Paint, index % 2 == 0 ? m.FlagRed : m.FlagBlue, m.Marker };
                go.isStatic = true;
                index++;
            }
        }

        /// <summary>Bande peinte qui épouse la surface du tremplin entre les fractions de longueur u0 et u1.</summary>
        private static void Stripe(MeshData data, KickerRamp k, float x0, float x1, float u0, float u1)
        {
            const int steps = 10;
            int prevLeft = -1;
            for (int i = 0; i <= steps; i++)
            {
                float u = Mathf.Lerp(u0, u1, i / (float)steps);
                float z = u * k.length;
                float y = k.height * u * u - 0.05f * (1f - u);
                float slope = (2f * k.height * u + 0.05f) / k.length;
                Vector3 normal = new Vector3(0f, 1f, -slope).normalized;
                Vector3 p = new Vector3(0f, y, z) + normal * 0.02f;
                int left = data.Vertex(new Vector3(x0, p.y, p.z), normal, new Vector2(0f, u));
                int right = data.Vertex(new Vector3(x1, p.y, p.z), normal, new Vector2(1f, u));
                if (prevLeft >= 0) data.Quad(0, prevLeft, left, right, prevLeft + 1);
                prevLeft = left;
            }
        }

        // ------------------------------------------------------------------ Matériaux et meshes

        /// <summary>
        /// Matériau des balises orange et noires (créé s'il manque) : aussi celui des balises de la piste générée
        /// (Sans fin, FORÊT, NUIT), posées en course par <see cref="EndlessTrack"/>.
        /// </summary>
        internal static Material MarkerMaterial()
            => Mat("Marker", Color.white, Texture("MarkerPole", TextureWrapMode.Clamp, alpha: false), 0.4f);

        private static Materials CreateMaterials()
        {
            var net = Texture("Net_Orange", TextureWrapMode.Repeat, alpha: true);
            var marker = Texture("MarkerPole", TextureWrapMode.Clamp, alpha: false);
            var m = new Materials
            {
                Net = Mat("Net", Color.white, net, 0.15f, alphaClip: true, doubleSided: true),
                Post = Mat("Post", new Color(0.16f, 0.17f, 0.2f), null, 0.35f),
                Marker = Mat("Marker", Color.white, marker, 0.4f),
                Paint = Mat("KickerPaint", new Color(0.1f, 0.42f, 1f), null, 0.5f),
                FlagRed = Mat("FlagRed", new Color(0.9f, 0.12f, 0.15f), null, 0.3f, doubleSided: true),
                FlagBlue = Mat("FlagBlue", new Color(0.1f, 0.3f, 0.9f), null, 0.3f, doubleSided: true),
                Start = Mat("Banner_Depart", Color.white, Texture("Banner_Depart", TextureWrapMode.Clamp, false), 0.25f, doubleSided: true),
            };
            m.Banners = new[]
            {
                Mat("Banner_SnowRush", Color.white, Texture("Banner_SnowRush", TextureWrapMode.Clamp, false), 0.25f, doubleSided: true),
                Mat("Banner_Descente", Color.white, Texture("Banner_Descente", TextureWrapMode.Clamp, false), 0.25f, doubleSided: true),
                Mat("Banner_Chevrons", Color.white, Texture("Banner_Chevrons", TextureWrapMode.Clamp, false), 0.25f, doubleSided: true),
            };
            AssetDatabase.SaveAssets();
            return m;
        }

        private static Texture2D Texture(string name, TextureWrapMode wrap, bool alpha)
        {
            string path = $"{TextureFolder}/{name}.png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning("[SnowRush] Texture du décor manquante : " + path + " (python3 Tools/ArtGen/generate_decor_textures.py).");
                return null;
            }
            if (importer.wrapMode != wrap || importer.alphaIsTransparency != alpha || importer.mipmapEnabled == false)
            {
                importer.wrapMode = wrap;
                importer.alphaIsTransparency = alpha;
                importer.alphaSource = alpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
                importer.mipmapEnabled = true;
                importer.mipMapsPreserveCoverage = alpha; // le filet ne « fond » pas au loin
                importer.alphaTestReferenceValue = 0.5f;
                importer.anisoLevel = 4;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Material Mat(string name, Color color, Texture2D tex, float smoothness, bool alphaClip = false, bool doubleSided = false)
        {
            string path = $"{PlaceholderMaterials.Folder}/Decor_{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.color = color;
            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            }
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (alphaClip)
            {
                if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", 1f);
                if (mat.HasProperty("_Cutoff")) mat.SetFloat("_Cutoff", 0.5f);
                mat.EnableKeyword("_ALPHATEST_ON");
                mat.SetOverrideTag("RenderType", "TransparentCutout");
                mat.renderQueue = (int)RenderQueue.AlphaTest;
            }
            if (doubleSided)
            {
                if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", (float)CullMode.Off);
                mat.doubleSidedGI = true;
            }
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject Place(Transform parent, string name, MeshData data, string meshPath, params Material[] materials)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = SaveMesh(data.ToMesh(name), meshPath);
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterials = materials;
            go.isStatic = true;
            return go;
        }

        /// <summary>Enregistre le mesh (remplace une version précédente : le décor peut changer d'une version à l'autre).</summary>
        private static Mesh SaveMesh(Mesh mesh, string path)
        {
            if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        /// <summary>Petit constructeur de mesh à plusieurs sous-meshes (bandes, quads, prismes).</summary>
        private sealed class MeshData
        {
            private readonly List<Vector3> _vertices = new List<Vector3>();
            private readonly List<Vector3> _normals = new List<Vector3>();
            private readonly List<Vector2> _uvs = new List<Vector2>();
            private readonly List<int>[] _triangles;

            public MeshData(int submeshes)
            {
                _triangles = new List<int>[submeshes];
                for (int i = 0; i < submeshes; i++) _triangles[i] = new List<int>();
            }

            public int VertexCount => _vertices.Count;

            public int Vertex(Vector3 p, Vector3 n, Vector2 uv)
            {
                _vertices.Add(p);
                _normals.Add(n);
                _uvs.Add(uv);
                return _vertices.Count - 1;
            }

            public void Triangle(int submesh, int a, int b, int c) => _triangles[submesh].AddRange(new[] { a, b, c });

            /// <summary>Quad a-b-c-d (sens horaire vu de face).</summary>
            public void Quad(int submesh, int a, int b, int c, int d)
            {
                _triangles[submesh].AddRange(new[] { a, b, c, a, c, d });
            }

            /// <summary>Prisme vertical (poteau) : base, axe, hauteur, rayon ; V de la texture le long de la hauteur.</summary>
            public void Prism(int submesh, Vector3 basePos, Vector3 axis, float height, float radius, int sides)
            {
                Vector3 right = Vector3.Cross(axis, Vector3.forward).sqrMagnitude > 1e-4f
                    ? Vector3.Cross(axis, Vector3.forward).normalized
                    : Vector3.right;
                Vector3 forward = Vector3.Cross(right, axis).normalized;
                Vector3 top = basePos + axis * height;
                for (int i = 0; i < sides; i++)
                {
                    float a0 = i / (float)sides * Mathf.PI * 2f, a1 = (i + 1) / (float)sides * Mathf.PI * 2f;
                    Vector3 d0 = right * Mathf.Cos(a0) + forward * Mathf.Sin(a0);
                    Vector3 d1 = right * Mathf.Cos(a1) + forward * Mathf.Sin(a1);
                    Vector3 n = (d0 + d1).normalized;
                    int v = Vertex(basePos + d0 * radius, n, new Vector2(i / (float)sides, 0f));
                    Vertex(basePos + d1 * radius, n, new Vector2((i + 1) / (float)sides, 0f));
                    Vertex(top + d1 * radius, n, new Vector2((i + 1) / (float)sides, 1f));
                    Vertex(top + d0 * radius, n, new Vector2(i / (float)sides, 1f));
                    _triangles[submesh].AddRange(new[] { v, v + 3, v + 2, v, v + 2, v + 1 });
                    int c = Vertex(top + axis * (radius * 0.3f), axis, new Vector2(0.5f, 1f));
                    _triangles[submesh].AddRange(new[] { v + 3, c, v + 2 });
                }
            }

            public Mesh ToMesh(string name)
            {
                var mesh = new Mesh { name = name };
                if (_vertices.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(_vertices);
                mesh.SetNormals(_normals);
                mesh.SetUVs(0, _uvs);
                mesh.subMeshCount = _triangles.Length;
                for (int i = 0; i < _triangles.Length; i++) mesh.SetTriangles(_triangles[i], i);
                mesh.RecalculateBounds();
                mesh.RecalculateTangents();
                return mesh;
            }
        }
    }
}
