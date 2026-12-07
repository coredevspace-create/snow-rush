using UnityEditor;
using UnityEngine;

namespace SnowRush.EditorTools
{
    /// <summary>
    /// Matériaux des effets écrits pour le projet (dossier Assets/SnowRush/Shaders) :
    ///   - « SnowSparkle » : scintillement de la neige (SnowRush/Snow Sparkle Overlay) ;
    ///   - « BoardTrail » : traces de planche (SnowRush/Board Trail).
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
