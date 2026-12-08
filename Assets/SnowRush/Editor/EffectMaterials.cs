using UnityEditor;
using UnityEngine;

namespace SnowRush.EditorTools
{
    /// <summary>
    /// Matériaux des effets écrits pour le projet (dossier Assets/SnowRush/Shaders) :
    ///   - « SnowSparkle » : scintillement de la neige (SnowRush/Snow Sparkle Overlay) ;
    ///   - « BoardTrail » : traces de planche (SnowRush/Board Trail) ;
    ///   - « Sky_DayNight » : ciel du jour (HDRI), du crépuscule et de la nuit étoilée (SnowRush/Sky Day Night) ;
    ///   - « Floodlight_Beam » et « Floodlight_Glow » : faisceau et halo des projecteurs (SnowRush/Light Cone, Lamp Glow).
    /// Si un shader ne compile pas sur la machine (version d'URP différente), le matériau n'est pas créé :
    /// la neige reste en URP Lit sans scintillement, les traces reprennent l'ancien matériau. La console le signale.
    /// </summary>
    internal static class EffectMaterials
    {
        private const string ShaderFolder = SnowRushProjectSetup.Root + "/Shaders";
        private const string SparkleTexture = RealisticArt.Generated + "/SnowSparkle_Noise.png";

        public static Material SnowSparkle()
        {
            var shader = LoadShader("SnowSparkleOverlay.shader", "SnowRush/Snow Sparkle Overlay");
            if (shader == null) return null;
            var noise = SparkleNoise();
            if (noise == null)
            {
                Debug.LogWarning("[SnowRush] Texture du scintillement absente (" + SparkleTexture + ") : " +
                                 "python3 Tools/ArtGen/generate_snow_sparkle.py");
                return null;
            }
            var mat = LoadOrCreate("SnowSparkle", shader);
            mat.SetTexture("_SparkleTex", noise);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static Material BoardTrail()
        {
            var shader = LoadShader("BoardTrail.shader", "SnowRush/Board Trail");
            if (shader == null) return null;
            var mat = LoadOrCreate("BoardTrail", shader);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>
        /// Ciel jour/nuit. Reprend l'HDRI, la rotation, l'exposition et la teinte du ciel du jour (Skybox/Panoramic)
        /// pour que le jour soit identique ; sans HDRI, le jour est un dégradé. Null si le shader ne compile pas
        /// (le ciel du jour reste alors seul : pas d'étoiles, mais la lumière et le brouillard changent quand même).
        /// </summary>
        public static Material DayNightSky(Material daySky)
        {
            var shader = LoadShader("SkyDayNight.shader", "SnowRush/Sky Day Night");
            if (shader == null) return null;
            var mat = LoadOrCreate("Sky_DayNight", shader);
            var hdr = daySky != null && daySky.HasProperty("_MainTex") ? daySky.GetTexture("_MainTex") : null;
            mat.SetTexture("_MainTex", hdr);
            mat.SetFloat("_HasTexture", hdr != null ? 1f : 0f);
            if (daySky != null)
            {
                if (daySky.HasProperty("_Rotation")) mat.SetFloat("_Rotation", daySky.GetFloat("_Rotation"));
                if (daySky.HasProperty("_Exposure")) mat.SetFloat("_Exposure", daySky.GetFloat("_Exposure"));
                if (daySky.HasProperty("_Tint")) mat.SetColor("_Tint", daySky.GetColor("_Tint"));
            }
            mat.SetFloat("_Night", 0f); // le ciel enregistré est celui du jour (reflets calculés avec lui)
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>Faisceau des projecteurs (null si le shader ne compile pas : les mâts restent sans faisceau).</summary>
        public static Material LightCone()
        {
            var shader = LoadShader("LightCone.shader", "SnowRush/Light Cone");
            if (shader == null) return null;
            var mat = LoadOrCreate("Floodlight_Beam", shader);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>Halo des lampes des projecteurs (null si le shader ne compile pas).</summary>
        public static Material LampGlow()
        {
            var shader = LoadShader("LampGlow.shader", "SnowRush/Lamp Glow");
            if (shader == null) return null;
            var mat = LoadOrCreate("Floodlight_Glow", shader);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Shader LoadShader(string file, string name)
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderFolder + "/" + file) ?? Shader.Find(name);
            if (shader == null)
            {
                Debug.LogWarning($"[SnowRush] Shader « {name} » introuvable : effet désactivé.");
                return null;
            }
            if (ShaderUtil.ShaderHasError(shader))
            {
                Debug.LogWarning($"[SnowRush] Le shader « {name} » ne compile pas avec cette version d'URP : effet désactivé " +
                                 "(voir l'inspecteur du shader pour l'erreur).", shader);
                return null;
            }
            return shader;
        }

        private static Material LoadOrCreate(string name, Shader shader)
        {
            EditorFolders.Ensure(PlaceholderMaterials.Folder);
            string path = $"{PlaceholderMaterials.Folder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }
            return mat;
        }

        /// <summary>Données de directions (linéaires), sans mipmaps ni compression : chaque pixel est une facette.</summary>
        private static Texture2D SparkleNoise()
        {
            if (!(AssetImporter.GetAtPath(SparkleTexture) is TextureImporter imp)) return null;
            bool dirty = false;
            if (imp.textureType != TextureImporterType.Default) { imp.textureType = TextureImporterType.Default; dirty = true; }
            if (imp.sRGBTexture) { imp.sRGBTexture = false; dirty = true; }
            if (imp.mipmapEnabled) { imp.mipmapEnabled = false; dirty = true; }
            if (imp.wrapMode != TextureWrapMode.Repeat) { imp.wrapMode = TextureWrapMode.Repeat; dirty = true; }
            if (imp.filterMode != FilterMode.Bilinear) { imp.filterMode = FilterMode.Bilinear; dirty = true; }
            if (imp.textureCompression != TextureImporterCompression.Uncompressed) { imp.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
            if (imp.alphaSource != TextureImporterAlphaSource.None) { imp.alphaSource = TextureImporterAlphaSource.None; dirty = true; }
            if (dirty) imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(SparkleTexture);
        }
    }
}
