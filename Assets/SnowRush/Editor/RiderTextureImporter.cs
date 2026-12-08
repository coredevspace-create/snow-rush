using UnityEditor;

namespace SnowRush.EditorTools
{
    /// <summary>
    /// Réglages d'import des masques du rider (Assets/SnowRush/Resources/Riders/*_mask) : ce sont des données lues par
    /// un shader (où s'allument les bandes réfléchissantes), pas des couleurs. Sans conversion sRGB, pour que les bords
    /// adoucis du masque gardent leur valeur ; taille limitée à celle de la source. Les textures des tenues gardent les
    /// réglages par défaut de Unity.
    /// </summary>
    public sealed class RiderTextureImporter : AssetPostprocessor
    {
        private const string Folder = "Assets/SnowRush/Resources/Riders/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder) || !assetPath.Contains("_mask")) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = false;
            importer.alphaSource = TextureImporterAlphaSource.None;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = 1024;
            importer.textureCompression = TextureImporterCompression.Compressed;
        }
    }
}
