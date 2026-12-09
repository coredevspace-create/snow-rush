using UnityEditor;
using UnityEngine;

namespace SnowRush.EditorTools
{
    /// <summary>
    /// Réglages d'import des images de l'interface (Assets/SnowRush/Resources/UI), posés à chaque import (les .meta ne
    /// sont pas versionnés) :
    /// <list type="bullet">
    /// <item>type Sprite (cadre plein, sans forme physique), transparence propre, bords non répétés, taille d'origine
    /// et mipmaps pour rester nettes une fois réduites ;</item>
    /// <item>mobile (Android, iOS) : compression ASTC, 4×4 pour les images détourées (bords nets), 6×6 pour les
    /// illustrations opaques (.jpg : fonds, cartes des modes et des pistes) ;</item>
    /// <item>designs de planches (Boards/boardtex_*) : texture du dessus de la planche 3D, donc type Default, filtrage
    /// anisotrope (vue rasante).</item>
    /// </list>
    /// Les originaux reçus (Art/Incoming) sont importés petits : ce sont des sources, jamais chargées par le jeu.
    /// </summary>
    public sealed class UiTextureImporter : AssetPostprocessor
    {
        private const string Folder = "Assets/SnowRush/Resources/UI/";
        private const string Incoming = "Assets/SnowRush/Art/Incoming/";
        private static readonly string[] MobilePlatforms = { "Android", "iPhone" };

        /// <summary>Changer ce numéro réimporte les images déjà importées avec d'anciens réglages.</summary>
        public override uint GetVersion() => 2;

        private void OnPreprocessTexture()
        {
            var importer = (TextureImporter)assetImporter;
            if (assetPath.StartsWith(Incoming))
            {
                importer.maxTextureSize = 512;
                importer.mipmapEnabled = false;
                return;
            }
            if (!assetPath.StartsWith(Folder)) return;

            bool boardTexture = assetPath.Contains("/Boards/boardtex_");
            bool opaque = assetPath.EndsWith(".jpg") || assetPath.EndsWith(".jpeg");
            importer.textureType = boardTexture ? TextureImporterType.Default : TextureImporterType.Sprite;
            importer.sRGBTexture = true;
            importer.alphaSource = opaque ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = !opaque;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = true;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = boardTexture ? 4 : 1;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.maxTextureSize = 2048;
            if (!boardTexture)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteGenerateFallbackPhysicsShape = false;
                importer.SetTextureSettings(settings);
            }

            var format = opaque || boardTexture ? TextureImporterFormat.ASTC_6x6 : TextureImporterFormat.ASTC_4x4;
            foreach (var platform in MobilePlatforms)
            {
                var mobile = importer.GetPlatformTextureSettings(platform);
                mobile.overridden = true;
                mobile.maxTextureSize = 2048;
                mobile.format = format;
                mobile.compressionQuality = 50;
                importer.SetPlatformTextureSettings(mobile);
            }
        }
    }
}
