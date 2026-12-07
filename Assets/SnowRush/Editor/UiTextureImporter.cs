using UnityEditor;
using UnityEngine;

namespace SnowRush.EditorTools
{
    /// <summary>
    /// Réglages d'import des images de l'interface (Assets/SnowRush/Resources/UI) : transparence propre, bords non
    /// répétés, taille d'origine (pas d'arrondi en puissance de 2) et mipmaps pour rester nettes une fois réduites.
    /// Les designs de planches (boardtex_*) sont aussi appliqués sur la planche 3D.
    /// </summary>
    public sealed class UiTextureImporter : AssetPostprocessor
    {
        private const string Folder = "Assets/SnowRush/Resources/UI/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = true;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = assetPath.Contains("/Boards/boardtex_") ? 4 : 1;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.maxTextureSize = 2048;
        }
    }
}
