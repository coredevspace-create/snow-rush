using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SnowRush.EditorTools
{
    /// <summary>
    /// Matériaux "réalistes" construits à partir des ressources libres de droits (CC0) incluses dans le projet :
    ///   - Poly Haven (polyhaven.com, CC0) : ciel HDRI, textures de neige, roche, écorce, modèles de rochers ;
    ///   - textures générées par Tools/ArtGen (branches de sapin enneigées).
    /// Voir Assets/SnowRush/Art/ThirdParty/PolyHaven/CREDITS.md.
    ///
    /// Si une ressource manque, le champ correspondant reste null et la scène utilise le matériau
    /// provisoire équivalent (aucune fausse texture n'est inventée).
    /// </summary>
    public sealed class RealisticArt
    {
        public const string PolyHaven = SnowRushProjectSetup.Root + "/Art/ThirdParty/PolyHaven";
        public const string Generated = SnowRushProjectSetup.Root + "/Art/Generated";
        public const string MaterialFolder = SnowRushProjectSetup.Root + "/Art/Materials";

        // Ciel HDRI "Kloofendal 48d Partly Cloudy" (Poly Haven) : soleil mesuré dans l'image
        // (u = 0.595, élévation 47.9°), voir docs/ART_PIPELINE.md.
        public const float HdriSunU = 0.595f;
        public const float HdriSunElevation = 47.9f;

        public Material Sky, Snow, SnowPacked, Bark, FirNeedles, Rock07, Rock09;
        public Mesh Rock07Mesh, Rock09Mesh;
        public TerrainLayer SnowLayer, RockLayer;

        public static RealisticArt Load()
        {
            EditorFolders.Ensure(MaterialFolder);
            var a = new RealisticArt();

            var hdr = ConfigureHdri(PolyHaven + "/HDRI/Sky_Day_Kloofendal48d_2k.hdr");
            var snowAlbedo = Tex(PolyHaven + "/Textures/Snow02_AlbedoClean_2k.jpg", normal: false);
            var snowNormal = Tex(PolyHaven + "/Textures/Snow02_Normal_2k.jpg", normal: true);
            var snowSmooth = Tex(PolyHaven + "/Textures/Snow02_MetalSmooth_1k.png", normal: false, linear: true);
            var rockAlbedo = Tex(PolyHaven + "/Textures/RockFace03_Albedo_2k.jpg", normal: false);
            var rockNormal = Tex(PolyHaven + "/Textures/RockFace03_Normal_2k.jpg", normal: true);
            var barkAlbedo = Tex(PolyHaven + "/Textures/PineBark_Albedo_1k.jpg", normal: false);
            var barkNormal = Tex(PolyHaven + "/Textures/PineBark_Normal_1k.jpg", normal: true);
            var firAlbedo = Tex(Generated + "/FirBranch_Snow.png", normal: false, alphaCoverage: true);

            if (hdr != null) a.Sky = SkyMaterial(hdr);
            if (snowAlbedo != null)
            {
                a.Snow = Lit("Snow_Real", snowAlbedo, snowNormal, 0.9f, new Color(0.93f, 0.95f, 0.99f), 0.55f, new Vector2(2f, 2f), snowSmooth);
                a.SnowPacked = Lit("SnowPacked_Real", snowAlbedo, snowNormal, 0.4f, new Color(0.9f, 0.94f, 1f), 0.7f, new Vector2(0.7f, 0.7f), snowSmooth);
            }
            if (barkAlbedo != null) a.Bark = Lit("PineBark", barkAlbedo, barkNormal, 1f, new Color(0.8f, 0.78f, 0.76f), 0.1f, new Vector2(1f, 1f));
            if (firAlbedo != null)
                a.FirNeedles = Lit("FirNeedles", firAlbedo, null, 1f, Color.white, 0.12f, Vector2.one, alphaClip: true, cutoff: 0.45f, doubleSided: true);

            a.Rock07Mesh = ModelMesh(PolyHaven + "/Models/Rock07.fbx");
            a.Rock09Mesh = ModelMesh(PolyHaven + "/Models/Rock09.fbx");
            var tint = new Color(0.82f, 0.85f, 0.92f); // roche légèrement bleutée, cohérente avec la lumière de montagne
            if (a.Rock07Mesh != null)
                a.Rock07 = Lit("Rock07", Tex(PolyHaven + "/Models/Rock07_Albedo_1k.jpg", false), Tex(PolyHaven + "/Models/Rock07_Normal_1k.jpg", true), 1f, tint, 0.18f, Vector2.one);
            if (a.Rock09Mesh != null)
                a.Rock09 = Lit("Rock09", Tex(PolyHaven + "/Models/Rock09_Albedo_1k.jpg", false), Tex(PolyHaven + "/Models/Rock09_Normal_1k.jpg", true), 1f, tint, 0.18f, Vector2.one);

            if (snowAlbedo != null)
                a.SnowLayer = Layer("Terrain_Snow", snowAlbedo, snowNormal, new Vector2(5f, 5f), Color.white, 0.4f);
            if (rockAlbedo != null)
                a.RockLayer = Layer("Terrain_Rock", rockAlbedo, rockNormal, new Vector2(18f, 18f), new Color(0.5f, 0.55f, 0.66f), 0.1f);

            AssetDatabase.SaveAssets();
            return a;
        }

        /// <summary>
        /// Rotation (degrés) à donner au skybox "Panoramic" pour que le soleil de l'HDRI se trouve au cap
        /// <paramref name="sunYaw"/> (0° = +Z, 90° = +X). Le shader lit la texture avec la direction tournée
        /// de +_Rotation autour de Y : longitude_texture = atan2(z, x) + _Rotation, et u = 0.5 − longitude / 2π.
        /// </summary>
        public static float SkyRotationForSunYaw(float sunYaw)
        {
            float sunLongitudeInTexture = (0.5f - HdriSunU) * 360f; // −34.2°
            float sunLongitudeWanted = 90f - sunYaw;
            return Mathf.Repeat(sunLongitudeInTexture - sunLongitudeWanted, 360f);
        }

        // ------------------------------------------------------------------ Import

        private static Texture2D ConfigureHdri(string path)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter imp)) return null;
            bool dirty = false;
            if (imp.textureShape != TextureImporterShape.Texture2D) { imp.textureShape = TextureImporterShape.Texture2D; dirty = true; }
            // Pas de mipmaps : évite la couture verticale visible des panoramas latitude/longitude.
            if (imp.mipmapEnabled) { imp.mipmapEnabled = false; dirty = true; }
            if (imp.wrapModeU != TextureWrapMode.Repeat) { imp.wrapModeU = TextureWrapMode.Repeat; dirty = true; }
            if (imp.wrapModeV != TextureWrapMode.Clamp) { imp.wrapModeV = TextureWrapMode.Clamp; dirty = true; }
            if (imp.maxTextureSize != 2048) { imp.maxTextureSize = 2048; dirty = true; }
            if (dirty) imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        internal static Texture2D Tex(string path, bool normal, bool alphaCoverage = false, bool linear = false)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter imp)) return null;
            bool dirty = false;
            var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (imp.textureType != type) { imp.textureType = type; dirty = true; }
            var wrap = alphaCoverage ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            if (imp.wrapMode != wrap) { imp.wrapMode = wrap; dirty = true; }
            if (!imp.mipmapEnabled) { imp.mipmapEnabled = true; dirty = true; }
            if (linear && imp.sRGBTexture) { imp.sRGBTexture = false; dirty = true; }
            if (alphaCoverage)
            {
                // Conserve la densité des branches au loin (sinon l'alpha-clip "fond" avec les mipmaps).
                if (!imp.alphaIsTransparency) { imp.alphaIsTransparency = true; dirty = true; }
                if (!imp.mipMapsPreserveCoverage) { imp.mipMapsPreserveCoverage = true; dirty = true; }
                if (Mathf.Abs(imp.alphaTestReferenceValue - 0.45f) > 1e-3f) { imp.alphaTestReferenceValue = 0.45f; dirty = true; }
            }
            if (dirty) imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Mesh ModelMesh(string path)
        {
            if (!(AssetImporter.GetAtPath(path) is ModelImporter imp)) return null;
            bool dirty = false;
            if (imp.materialImportMode != ModelImporterMaterialImportMode.None) { imp.materialImportMode = ModelImporterMaterialImportMode.None; dirty = true; }
            if (imp.importAnimation) { imp.importAnimation = false; dirty = true; }
            if (imp.animationType != ModelImporterAnimationType.None) { imp.animationType = ModelImporterAnimationType.None; dirty = true; }
            if (!imp.isReadable) { imp.isReadable = true; dirty = true; } // collider de forme exacte avec échelle non uniforme
            if (dirty) imp.SaveAndReimport();
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().FirstOrDefault();
        }

        // ------------------------------------------------------------------ Matériaux

        private static Material SkyMaterial(Texture2D hdr)
        {
            var shader = Shader.Find("Skybox/Panoramic");
            if (shader == null) return null;
            string path = MaterialFolder + "/Sky_HDRI_Day.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            mat.SetTexture("_MainTex", hdr);
            mat.SetFloat("_Mapping", 1f);   // Latitude/Longitude
            mat.SetFloat("_ImageType", 0f); // 360°
            mat.EnableKeyword("_MAPPING_LATITUDE_LONGITUDE_LAYOUT");
            mat.DisableKeyword("_MAPPING_6_FRAMES_LAYOUT");
            mat.SetFloat("_Exposure", 1.15f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        internal static Material Lit(string name, Texture2D albedo, Texture2D normal, float normalScale, Color tint, float smoothness,
                                    Vector2 tiling, Texture2D metallicSmoothness = null,
                                    bool alphaClip = false, float cutoff = 0.5f, bool doubleSided = false)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }

            Set(mat, "_BaseMap", albedo);
            Set(mat, "_MainTex", albedo);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", tint);
            if (mat.HasProperty("_BaseMap")) mat.SetTextureScale("_BaseMap", tiling);
            if (mat.HasProperty("_MainTex")) mat.SetTextureScale("_MainTex", tiling);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);

            if (normal != null && mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", normal);
                if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", normalScale);
                mat.EnableKeyword("_NORMALMAP");
            }
            else
            {
                if (mat.HasProperty("_BumpMap")) mat.SetTexture("_BumpMap", null);
                mat.DisableKeyword("_NORMALMAP");
            }

            if (metallicSmoothness != null && mat.HasProperty("_MetallicGlossMap"))
            {
                // URP Lit : lissage lu dans l'alpha de la carte métal/lissage, multiplié par _Smoothness.
                mat.SetTexture("_MetallicGlossMap", metallicSmoothness);
                if (mat.HasProperty("_SmoothnessTextureChannel")) mat.SetFloat("_SmoothnessTextureChannel", 0f);
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            else
            {
                mat.DisableKeyword("_METALLICSPECGLOSSMAP");
            }

            if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", alphaClip ? 1f : 0f);
            if (mat.HasProperty("_Cutoff")) mat.SetFloat("_Cutoff", cutoff);
            if (alphaClip)
            {
                mat.EnableKeyword("_ALPHATEST_ON");
                mat.SetOverrideTag("RenderType", "TransparentCutout");
                mat.renderQueue = (int)RenderQueue.AlphaTest;
            }
            else
            {
                mat.DisableKeyword("_ALPHATEST_ON");
                mat.SetOverrideTag("RenderType", "Opaque");
                mat.renderQueue = -1;
            }
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", doubleSided ? (float)CullMode.Off : (float)CullMode.Back);

            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void Set(Material m, string prop, Texture t)
        {
            if (m.HasProperty(prop)) m.SetTexture(prop, t);
        }

        private static TerrainLayer Layer(string name, Texture2D albedo, Texture2D normal, Vector2 tileSize, Color tint, float smoothness)
        {
            string path = $"{MaterialFolder}/{name}.terrainlayer";
            var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
            if (layer == null)
            {
                layer = new TerrainLayer();
                AssetDatabase.CreateAsset(layer, path);
            }
            layer.diffuseTexture = albedo;
            layer.normalMapTexture = normal;
            layer.normalScale = 1f;
            layer.tileSize = tileSize;
            layer.diffuseRemapMin = Vector4.zero;
            layer.diffuseRemapMax = new Vector4(tint.r, tint.g, tint.b, 1f);
            layer.smoothness = smoothness;
            layer.metallic = 0f;
            EditorUtility.SetDirty(layer);
            return layer;
        }
    }
}
