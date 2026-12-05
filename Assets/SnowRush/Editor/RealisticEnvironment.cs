using System.Collections.Generic;
using SnowRush.Level;
using SnowRush.Player;
using SnowRush.Simulation;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SnowRush.EditorTools
{
    /// <summary>
    /// Décor "réaliste" de la scène d'essai :
    ///   - ciel HDRI et soleil alignés (direction, élévation), brouillard teinté comme l'horizon ;
    ///   - terrain Unity autour de la piste : montagnes (bruit "ridged"), neige/roche selon la pente, forêt ;
    ///   - sapins légers en cartes de branches ; rochers Poly Haven.
    /// La piste jouable reste <see cref="SlopeTerrain"/> (la physique ne change pas) : le terrain l'entoure
    /// et passe juste en dessous pour ne jamais la traverser.
    /// </summary>
    public static class RealisticEnvironment
    {
        public const string GeneratedFolder = SnowRushProjectSetup.Root + "/Generated";
        private const string TerrainFolder = GeneratedFolder + "/Terrain";
        private const string PrefabFolder = GeneratedFolder + "/Prefabs";
        private const string MeshFolder = GeneratedFolder + "/Meshes";

        /// <summary>Cap du soleil (0° = sens de la descente, 90° = droite). De 3/4 face : ombres vers la caméra, neige en relief.</summary>
        public const float SunYaw = 40f;

        // ------------------------------------------------------------------ Lumière

        public static Light BuildLighting(RealisticArt art, Material fallbackSky)
        {
            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;
            sun.color = new Color(1f, 0.965f, 0.92f);
            sun.intensity = 1.35f;
            // La lumière se propage du soleil vers le sol : cap + 180°.
            sunGo.transform.rotation = Quaternion.Euler(RealisticArt.HdriSunElevation, SunYaw + 180f, 0f);
            RenderSettings.sun = sun;

            if (art.Sky != null)
            {
                art.Sky.SetFloat("_Rotation", RealisticArt.SkyRotationForSunYaw(SunYaw));
                EditorUtility.SetDirty(art.Sky);
                RenderSettings.skybox = art.Sky;
            }
            else if (fallbackSky != null)
            {
                RenderSettings.skybox = fallbackSky;
            }

            // Ambiance mesurée dans l'HDRI (zénith / horizon), exprimée en sRGB. Le sol = rebond sur la neige.
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.66f, 0.72f, 0.86f);
            RenderSettings.ambientEquatorColor = new Color(0.7f, 0.74f, 0.83f);
            RenderSettings.ambientGroundColor = new Color(0.6f, 0.62f, 0.67f);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.reflectionIntensity = 0.9f;

            // Perspective atmosphérique : couleur de l'horizon de l'HDRI.
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.71f, 0.75f, 0.84f);
            RenderSettings.fogStartDistance = 120f;
            RenderSettings.fogEndDistance = 3400f;
            return sun;
        }

        // ------------------------------------------------------------------ Sapins

        /// <summary>Crée (ou recharge) les variantes de sapin : meshes + prefabs (prefabs utilisés par le terrain).</summary>
        public static (Mesh[] meshes, GameObject[] prefabs, Material[] materials) FirTrees(RealisticArt art, PlaceholderMaterials fallback)
        {
            EditorFolders.Ensure(MeshFolder);
            EditorFolders.Ensure(PrefabFolder);
            var materials = new[] { art.Bark != null ? art.Bark : fallback.TreeTrunk, art.FirNeedles != null ? art.FirNeedles : fallback.TreeFoliage };
            var meshes = new Mesh[3];
            var prefabs = new GameObject[3];
            for (int i = 0; i < meshes.Length; i++)
            {
                string meshPath = $"{MeshFolder}/FirTree_{i}.asset";
                var mesh = ProceduralMeshes.FirTree(11 + i * 7, 14 + i);
                mesh.name = $"FirTree_{i}";
                var existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                if (existing != null)
                {
                    EditorUtility.CopySerialized(mesh, existing);
                    Object.DestroyImmediate(mesh);
                    mesh = existing;
                }
                else
                {
                    AssetDatabase.CreateAsset(mesh, meshPath);
                }
                meshes[i] = mesh;

                var go = new GameObject($"FirTree_{i}", typeof(MeshFilter), typeof(MeshRenderer));
                go.GetComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.GetComponent<MeshRenderer>();
                r.sharedMaterials = materials;
                r.shadowCastingMode = ShadowCastingMode.On;
                // Un LODGroup indique au terrain qu'il s'agit d'un arbre "maillage" (pas un arbre Nature/SpeedTree).
                var lod = go.AddComponent<LODGroup>();
                lod.SetLODs(new[] { new LOD(0.004f, new Renderer[] { r }) });
                prefabs[i] = PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabFolder}/FirTree_{i}.prefab");
                Object.DestroyImmediate(go);
            }
            return (meshes, prefabs, materials);
        }

        // ------------------------------------------------------------------ Rochers

        /// <summary>Instancie un rocher Poly Haven (ou null si les modèles sont absents), taille = plus grande dimension horizontale.</summary>
        public static GameObject Rock(RealisticArt art, System.Random rnd, Transform parent, Vector3 groundPoint, float size, bool obstacle)
        {
            bool first = rnd.NextDouble() < 0.5;
            var mesh = first ? art.Rock07Mesh : art.Rock09Mesh;
            var mat = first ? art.Rock07 : art.Rock09;
            if (mesh == null || mat == null) { mesh = art.Rock07Mesh ?? art.Rock09Mesh; mat = art.Rock07 ?? art.Rock09; }
            if (mesh == null || mat == null) return null;

            var go = new GameObject("Rock", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;

            var b = mesh.bounds;
            float extent = Mathf.Max(b.size.x, b.size.z, 0.01f);
            float s = size / extent;
            float squash = Mathf.Lerp(0.75f, 1.05f, (float)rnd.NextDouble());
            go.transform.localScale = new Vector3(s, s * squash, s);
            go.transform.rotation = Quaternion.Euler((float)rnd.NextDouble() * 10f - 5f, (float)rnd.NextDouble() * 360f, (float)rnd.NextDouble() * 10f - 5f);
            // Base du modèle enfouie d'environ 30 % de sa hauteur dans la neige.
            float bottom = b.min.y * s * squash;
            float height = b.size.y * s * squash;
            go.transform.position = groundPoint - Vector3.up * (bottom + height * 0.3f);

            var col = go.AddComponent<MeshCollider>();
            col.sharedMesh = mesh;
            if (obstacle) go.AddComponent<Obstacle>();
            go.isStatic = true;
            return go;
        }

        // ------------------------------------------------------------------ Terrain de fond

        public static Terrain BuildBackdropTerrain(SlopeTerrain slope, RealisticArt art, GameObject[] treePrefabs, int seed)
        {
            EditorFolders.Ensure(TerrainFolder);
            const int res = 513;
            const float minX = -2200f, maxX = 2200f, minZ = -1000f, maxZ = 3600f;

            var raw = new float[res, res];
            float lo = float.MaxValue, hi = float.MinValue;
            for (int iz = 0; iz < res; iz++)
            {
                float z = Mathf.Lerp(minZ, maxZ, iz / (float)(res - 1));
                for (int ix = 0; ix < res; ix++)
                {
                    float x = Mathf.Lerp(minX, maxX, ix / (float)(res - 1));
                    float h = Height(slope, x, z, seed);
                    raw[iz, ix] = h;
                    if (h < lo) lo = h;
                    if (h > hi) hi = h;
                }
            }
            lo -= 2f; hi += 2f;
            for (int iz = 0; iz < res; iz++)
                for (int ix = 0; ix < res; ix++)
                    raw[iz, ix] = (raw[iz, ix] - lo) / (hi - lo);

            string dataPath = TerrainFolder + "/BackdropTerrain.asset";
            AssetDatabase.DeleteAsset(dataPath);
            var data = new TerrainData();
            data.heightmapResolution = res; // avant 'size' : changer la résolution réinitialise la taille
            data.size = new Vector3(maxX - minX, hi - lo, maxZ - minZ);
            data.SetHeights(0, 0, raw);
            AssetDatabase.CreateAsset(data, dataPath);

            // --- Neige / roche selon la pente.
            var layers = new List<TerrainLayer>();
            if (art.SnowLayer != null) layers.Add(art.SnowLayer);
            if (art.RockLayer != null) layers.Add(art.RockLayer);
            data.terrainLayers = layers.ToArray();
            if (layers.Count == 2)
            {
                const int aRes = 512;
                data.alphamapResolution = aRes;
                var maps = new float[aRes, aRes, 2];
                for (int y = 0; y < aRes; y++)
                {
                    for (int x = 0; x < aRes; x++)
                    {
                        float u = x / (float)(aRes - 1), v = y / (float)(aRes - 1);
                        float steep = data.GetSteepness(u, v);
                        float noise = Mathf.PerlinNoise(u * 60f + seed, v * 60f) * 8f - 4f;
                        float rock = Smooth(31f, 43f, steep + noise);
                        maps[y, x, 0] = 1f - rock;
                        maps[y, x, 1] = rock;
                    }
                }
                data.SetAlphamaps(0, 0, maps);
            }

            // --- Forêt (prototypes = prefabs de sapins, hauteur unitaire).
            if (treePrefabs != null && treePrefabs.Length > 0)
            {
                var protos = new TreePrototype[treePrefabs.Length];
                for (int i = 0; i < protos.Length; i++) protos[i] = new TreePrototype { prefab = treePrefabs[i] };
                data.treePrototypes = protos;
                data.SetTreeInstances(ScatterTrees(slope, data, minX, minZ, lo, seed, protos.Length).ToArray(), true);
                data.RefreshPrototypes();
            }
            EditorUtility.SetDirty(data);

            var go = Terrain.CreateTerrainGameObject(data);
            go.name = "BackdropTerrain";
            go.transform.position = new Vector3(minX, lo, minZ);
            go.isStatic = true;
            go.AddComponent<SnowSurface>().kind = SurfaceKind.Powder; // hors-piste : neige profonde
            var terrain = go.GetComponent<Terrain>();
            terrain.heightmapPixelError = 6f;
            terrain.basemapDistance = 600f;
            terrain.drawInstanced = true;
            terrain.treeDistance = 1100f;
            terrain.treeBillboardDistance = 1100f;
            terrain.detailObjectDistance = 0f;
            terrain.shadowCastingMode = ShadowCastingMode.Off;
            var terrainMat = TerrainMaterial();
            if (terrainMat != null) terrain.materialTemplate = terrainMat;
            return terrain;
        }

        private static Material TerrainMaterial()
        {
            var shader = Shader.Find("Universal Render Pipeline/Terrain/Lit");
            if (shader == null) return null;
            string path = RealisticArt.MaterialFolder + "/Terrain_Lit.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.enableInstancing = true;
            return mat;
        }

        /// <summary>
        /// Hauteur monde du décor. Dans l'emprise de la piste : 3 m sous sa surface (jamais visible à travers).
        /// Au-delà des bords : le haut des berges se prolonge en remontant, puis les montagnes.
        /// </summary>
        public static float Height(SlopeTerrain slope, float x, float z, int seed)
        {
            float L = slope.length, half = slope.width * 0.5f;
            float d = Mathf.Abs(x), sign = x < 0f ? -1f : 1f;
            float zc = Mathf.Clamp(z, 0f, L);

            float h = d <= half
                ? slope.Height(x, zc)
                : slope.Height(sign * half, zc) - 0.6f + (d - half) * 0.3f;

            // Prolongements amont (remonte) et aval (la vallée continue de descendre, en s'adoucissant).
            if (z < 0f) h += -z * Mathf.Tan(8f * Mathf.Deg2Rad);
            else if (z > L) h -= (z - L) * Mathf.Tan(slope.slopeAngle * Mathf.Deg2Rad) * 0.55f;

            // Enfouissement sous la piste (moins profond vers la fin pour un raccord propre).
            if (d <= half + 2f && z >= 0f && z <= L)
                h -= Mathf.Lerp(3f, 0.3f, Smooth(L - 80f, L, z));

            // Collines douces près de la piste, puis vrais sommets plus loin (pentes 25–40°, pas d'aiguilles).
            float hills = 70f * Smooth(90f, 450f, d) * Mathf.PerlinNoise(x * 0.004f + seed * 3.1f, z * 0.004f);
            float amp = 560f * Smooth(260f, 1600f, d) * (0.6f + 0.4f * Mathf.PerlinNoise(x * 0.0006f + seed, z * 0.0006f))
                      + 420f * Smooth(L + 700f, L + 2000f, z)
                      + 320f * Smooth(-200f, -900f, z);
            return h + hills + amp * Ridged(x, z, seed);
        }

        private static float Ridged(float x, float z, int seed)
        {
            float sum = 0f, norm = 0f, amp = 1f, freq = 1f / 950f, weight = 1f;
            for (int o = 0; o < 5; o++)
            {
                float n = Mathf.PerlinNoise(x * freq + seed * 13.7f + o * 31.1f, z * freq + seed * 7.3f + o * 17.9f);
                float r = 1f - Mathf.Abs(n * 2f - 1f);
                r *= r;
                sum += r * amp * weight;
                norm += amp;
                weight = Mathf.Clamp01(r * 1.6f);
                amp *= 0.45f;
                freq *= 2.05f;
            }
            return sum / norm * 1.4f;
        }

        private static List<TreeInstance> ScatterTrees(SlopeTerrain slope, TerrainData data, float minX, float minZ, float baseY, int seed, int prototypes)
        {
            var rnd = new System.Random(seed * 31 + 5);
            var list = new List<TreeInstance>();
            float half = slope.width * 0.5f;
            Vector3 size = data.size;
            for (int attempt = 0; attempt < 60000 && list.Count < 2400; attempt++)
            {
                // Densité décroissante avec la distance à la piste (là où le joueur regarde).
                float side = rnd.NextDouble() < 0.5 ? -1f : 1f;
                float d = half + 6f + (float)(-System.Math.Log(1.0 - rnd.NextDouble() * 0.999) * 420.0);
                float x = side * d;
                float z = Mathf.Lerp(-300f, slope.length + 1500f, (float)rnd.NextDouble());
                if (Mathf.Abs(x - minX) < 1f || x > minX + size.x || z < minZ || z > minZ + size.z) continue;

                float u = (x - minX) / size.x, v = (z - minZ) / size.z;
                if (data.GetSteepness(u, v) > 30f) continue;
                // Limite des arbres : pas de forêt sur les sommets.
                float ground = data.GetInterpolatedHeight(u, v) + baseY;
                float valley = Height(slope, Mathf.Sign(x) * (half + 6f), z, seed);
                if (ground - valley > 380f) continue;
                // Bosquets : bruit basse fréquence.
                if (Mathf.PerlinNoise(x * 0.006f + seed, z * 0.006f) < 0.36f) continue;

                float hgt = Mathf.Lerp(8f, 17f, (float)rnd.NextDouble());
                list.Add(new TreeInstance
                {
                    position = new Vector3(u, 0f, v),
                    prototypeIndex = rnd.Next(prototypes),
                    heightScale = hgt,
                    widthScale = hgt * Mathf.Lerp(0.85f, 1.1f, (float)rnd.NextDouble()),
                    rotation = (float)rnd.NextDouble() * Mathf.PI * 2f,
                    color = Color.white,
                    lightmapColor = Color.white,
                });
            }
            return list;
        }

        /// <summary>smoothstep GLSL (accepte e0 &gt; e1 pour une rampe descendante).</summary>
        private static float Smooth(float e0, float e1, float x)
        {
            float t = Mathf.Clamp01((x - e0) / (e1 - e0));
            return t * t * (3f - 2f * t);
        }
    }
}
