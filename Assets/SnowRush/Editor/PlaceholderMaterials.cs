using System.IO;
using SnowRush.Player;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SnowRush.EditorTools
{
    /// <summary>
    /// Matériaux et textures PROVISOIRES générés par code (couleurs inspirées des visuels de référence :
    /// veste blanche/noire, pantalon anthracite, planche bleu nuit). Ils seront remplacés par les
    /// matériaux définitifs de la direction artistique.
    /// </summary>
    public sealed class PlaceholderMaterials
    {
        public const string Folder = SnowRushProjectSetup.Root + "/Art/Placeholder/Materials";
        public const string TextureFolder = SnowRushProjectSetup.Root + "/Art/Placeholder/Textures";

        public Material Snow, SnowPacked, Rock, TreeTrunk, TreeFoliage, MountainSnow, Particle, Track, Skybox;
        /// <summary>Mode Descente : pièces, mâts et banderole à damier de l'arrivée.</summary>
        public Material Coin, CoinFace, FinishPole, FinishBanner;
        public RiderAppearance Rider;

        public static PlaceholderMaterials CreateAll()
        {
            EditorFolders.Ensure(Folder);
            EditorFolders.Ensure(TextureFolder);
            var m = new PlaceholderMaterials();

            var snowAlbedo = NoiseTexture("Snow_Albedo", 256, 0.93f, 1f, 0.06f, normalMap: false);
            var snowNormal = NoiseTexture("Snow_Normal", 256, 0f, 1f, 0.09f, normalMap: true);
            var softDot = SoftDotTexture("Particle_SoftDot", 64);

            m.Snow = Lit("Snow", new Color(0.94f, 0.96f, 1f), 0.42f, snowAlbedo, snowNormal, tiling: 1f);
            m.SnowPacked = Lit("SnowPacked", new Color(0.86f, 0.91f, 0.99f), 0.55f, snowAlbedo, snowNormal, tiling: 0.5f);
            m.MountainSnow = Lit("MountainSnow", new Color(0.9f, 0.93f, 1f), 0.25f, null, null, 1f);
            m.Rock = Lit("Rock", new Color(0.33f, 0.34f, 0.38f), 0.15f, null, null, 1f);
            m.TreeTrunk = Lit("TreeTrunk", new Color(0.3f, 0.2f, 0.14f), 0.1f, null, null, 1f);
            m.TreeFoliage = Lit("TreeFoliage", new Color(0.09f, 0.24f, 0.2f), 0.12f, null, null, 1f);

            m.Rider = new RiderAppearance
            {
                board = Lit("Rider_Board", new Color(0.08f, 0.12f, 0.28f), 0.6f, null, null, 1f),
                boardAccent = Lit("Rider_BoardAccent", new Color(0.93f, 0.95f, 1f), 0.5f, null, null, 1f),
                jacket = Lit("Rider_Jacket", new Color(0.92f, 0.93f, 0.95f), 0.25f, null, null, 1f),
                jacketAccent = Lit("Rider_JacketAccent", new Color(0.08f, 0.08f, 0.1f), 0.2f, null, null, 1f),
                pants = Lit("Rider_Pants", new Color(0.12f, 0.12f, 0.14f), 0.2f, null, null, 1f),
                helmet = Lit("Rider_Helmet", new Color(0.05f, 0.05f, 0.06f), 0.7f, null, null, 1f),
                goggles = Lit("Rider_Goggles", new Color(0.35f, 0.25f, 0.95f), 0.95f, null, null, 1f),
                gloves = Lit("Rider_Gloves", new Color(0.06f, 0.06f, 0.07f), 0.3f, null, null, 1f),
                backpack = Lit("Rider_Backpack", new Color(0.1f, 0.1f, 0.12f), 0.3f, null, null, 1f),
            };

            // Pièce : bord et emblème en or poli, fond des faces plus sombre pour que la montagne se lise de loin.
            m.Coin = Lit("Coin", new Color(1f, 0.8f, 0.32f), 0.82f, null, null, 1f);
            MetallicEmissive(m.Coin, 1f, new Color(1f, 0.62f, 0.12f) * 0.22f);
            m.CoinFace = Lit("Coin_Face", new Color(0.86f, 0.43f, 0.06f), 0.55f, null, null, 1f);
            MetallicEmissive(m.CoinFace, 1f, new Color(0.9f, 0.4f, 0.04f) * 0.16f);
            m.FinishPole = Lit("FinishPole", new Color(0.85f, 0.08f, 0.1f), 0.5f, null, null, 1f);
            m.FinishBanner = Lit("FinishBanner", Color.white, 0.2f, CheckerTexture("Finish_Checker", 64), null, 1f);
            m.FinishBanner.mainTextureScale = new Vector2(40f, 1f); // carreaux d'environ 1,1 m sur 86 m de banderole

            m.Particle = ParticleMat("SnowParticle", softDot);
            m.Track = ParticleMat("BoardTrack", null);
            m.Skybox = SkyboxMat();

            AssetDatabase.SaveAssets();
            return m;
        }

        private static Shader LitShader()
            => Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

        private static Material Lit(string name, Color color, float smoothness, Texture2D albedo, Texture2D normal, float tiling)
        {
            string path = $"{Folder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(LitShader());
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.color = color;
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            if (albedo != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", albedo);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", albedo);
                mat.mainTextureScale = new Vector2(tiling, tiling);
            }
            if (normal != null && mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", normal);
                if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", 0.35f);
                mat.EnableKeyword("_NORMALMAP");
            }
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>Matériau de particules transparent (alpha blend), compatible couleurs de sommets.</summary>
        private static Material ParticleMat(string name, Texture2D tex)
        {
            string path = $"{Folder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                             ?? Shader.Find("Particles/Standard Unlit")
                             ?? Shader.Find("Sprites/Default");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            }
            mat.color = Color.white;
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material SkyboxMat()
        {
            string path = $"{Folder}/Sky_Day.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                var shader = Shader.Find("Skybox/Procedural");
                if (shader == null) return null;
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetFloat("_SunSize", 0.045f);
            mat.SetFloat("_SunSizeConvergence", 6f);
            mat.SetFloat("_AtmosphereThickness", 0.75f);
            mat.SetColor("_SkyTint", new Color(0.45f, 0.58f, 0.85f));
            mat.SetColor("_GroundColor", new Color(0.72f, 0.78f, 0.88f));
            mat.SetFloat("_Exposure", 1.3f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>Texture de bruit (albédo légèrement irrégulier ou normal map) pour éviter une neige "plate".</summary>
        private static Texture2D NoiseTexture(string name, int size, float min, float max, float scale, bool normalMap)
        {
            string path = $"{TextureFolder}/{name}.png";
            if (!File.Exists(path))
            {
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                var heights = new float[size, size];
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    // Bruit tuilable : somme de sinus de périodes entières + Perlin périodisé.
                    float u = x / (float)size, v = y / (float)size;
                    float h = 0f, amp = 1f, total = 0f;
                    for (int o = 1; o <= 4; o++)
                    {
                        float f = o * 4f;
                        h += amp * TileablePerlin(u * f, v * f, f);
                        total += amp;
                        amp *= 0.5f;
                    }
                    heights[x, y] = h / total;
                }
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    Color c;
                    if (normalMap)
                    {
                        float dx = heights[(x + 1) % size, y] - heights[(x - 1 + size) % size, y];
                        float dy = heights[x, (y + 1) % size] - heights[x, (y - 1 + size) % size];
                        var n = new Vector3(-dx * 6f, -dy * 6f, 1f).normalized;
                        c = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                    }
                    else
                    {
                        float g = Mathf.Lerp(min, max, heights[x, y]);
                        c = new Color(g * 0.985f, g * 0.99f, g, 1f);
                    }
                    tex.SetPixel(x, y, c);
                }
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.mipmapEnabled = true;
                if (normalMap) importer.textureType = TextureImporterType.NormalMap;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static float TileablePerlin(float x, float y, float period)
        {
            float fx = x % period, fy = y % period;
            float a = Mathf.PerlinNoise(fx, fy);
            float b = Mathf.PerlinNoise(fx - period, fy);
            float c = Mathf.PerlinNoise(fx, fy - period);
            float d = Mathf.PerlinNoise(fx - period, fy - period);
            float tx = fx / period, ty = fy / period;
            return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), ty);
        }

        private static void MetallicEmissive(Material mat, float metallic, Color emission)
        {
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.SetColor("_EmissionColor", emission);
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            EditorUtility.SetDirty(mat);
        }

        /// <summary>Damier noir et blanc (2 × 2 cases), répété sur la banderole d'arrivée.</summary>
        private static Texture2D CheckerTexture(string name, int size)
        {
            string path = $"{TextureFolder}/{name}.png";
            if (!File.Exists(path))
            {
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                int half = size / 2;
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    bool white = (x < half) == (y < half);
                    tex.SetPixel(x, y, white ? new Color(0.95f, 0.95f, 0.95f) : new Color(0.06f, 0.06f, 0.07f));
                }
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Texture2D SoftDotTexture(string name, int size)
        {
            string path = $"{TextureFolder}/{name}.png";
            if (!File.Exists(path))
            {
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size, size) * 0.5f) / (size * 0.5f);
                    float a = Mathf.Clamp01(1f - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
