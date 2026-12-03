using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SnowRush.EditorTools
{
    /// <summary>
    /// Configuration automatique du projet Unity pour le mobile :
    /// identité de l'application, orientation paysage, IL2CPP/ARM64, espace colorimétrique linéaire,
    /// pipeline URP avec trois niveaux de qualité (Low / Medium / High), Input System.
    ///
    /// Menu : Snow Rush > Setup. Chaque étape est idempotente (peut être relancée sans risque).
    /// </summary>
    public static class SnowRushProjectSetup
    {
        public const string Root = "Assets/SnowRush";
        public const string RenderingFolder = Root + "/Settings/Rendering";
        public const string ApplicationId = "com.snowrush.game"; // À remplacer par l'identifiant définitif avant publication.

        [MenuItem("Snow Rush/Setup/Tout configurer (projet + scène d'essai)", priority = 0)]
        public static void SetupEverything()
        {
            ConfigureProject();
            PlaygroundSceneBuilder.BuildPlayground();
        }

        [MenuItem("Snow Rush/Setup/1. Configurer le projet (mobile, URP, Input System)", priority = 1)]
        public static void ConfigureProject()
        {
            ConfigurePlayer();
            ConfigureRendering();
            ConfigureInputHandling();
            AssetDatabase.SaveAssets();
            Debug.Log("[SnowRush] Projet configuré. Si Unity propose de redémarrer pour l'Input System, acceptez.");
        }

        private static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "Snow Rush";
            PlayerSettings.productName = "Snow Rush";

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            PlayerSettings.colorSpace = ColorSpace.Linear;

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, ApplicationId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, ApplicationId);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        }

        /// <summary>Crée les assets URP (un renderer partagé, trois profils de qualité) et les assigne.</summary>
        private static void ConfigureRendering()
        {
            try
            {
                EditorFolders.Ensure(RenderingFolder);

                string rendererPath = RenderingFolder + "/SnowRush_Renderer.asset";
                var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
                if (renderer == null)
                {
                    renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                    AssetDatabase.CreateAsset(renderer, rendererPath);
                }
                AssignDefaultPostProcessData(renderer);

                var low = CreateOrLoadPipeline("SnowRush_URP_Low", renderer, renderScale: 0.75f, shadowDistance: 35f, msaa: 1, hdr: false);
                var medium = CreateOrLoadPipeline("SnowRush_URP_Medium", renderer, renderScale: 0.9f, shadowDistance: 60f, msaa: 2, hdr: false);
                var high = CreateOrLoadPipeline("SnowRush_URP_High", renderer, renderScale: 1f, shadowDistance: 90f, msaa: 4, hdr: true);

                GraphicsSettings.defaultRenderPipeline = high;

                // Associe chaque niveau de qualité Unity au profil URP correspondant.
                int current = QualitySettings.GetQualityLevel();
                string[] names = QualitySettings.names;
                for (int i = 0; i < names.Length; i++)
                {
                    QualitySettings.SetQualityLevel(i, false);
                    string n = names[i].ToLowerInvariant();
                    QualitySettings.renderPipeline = n.Contains("low") ? low : (n.Contains("medium") ? medium : high);
                }
                QualitySettings.SetQualityLevel(current, false);
                Debug.Log("[SnowRush] URP configuré : profils Low / Medium / High dans " + RenderingFolder);
            }
            catch (Exception e)
            {
                Debug.LogError("[SnowRush] Échec de la configuration automatique d'URP : " + e.Message +
                               "\nConfiguration manuelle : Assets > Create > Rendering > URP Asset (with Universal Renderer), " +
                               "puis Edit > Project Settings > Graphics > Default Render Pipeline.");
            }
        }

        private static UniversalRenderPipelineAsset CreateOrLoadPipeline(string name, ScriptableRendererData renderer,
            float renderScale, float shadowDistance, int msaa, bool hdr)
        {
            string path = $"{RenderingFolder}/{name}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if (asset == null)
            {
                asset = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(asset, path);
            }
            asset.renderScale = renderScale;
            asset.shadowDistance = shadowDistance;
            asset.msaaSampleCount = msaa;
            asset.supportsHDR = hdr;
            EditorUtility.SetDirty(asset);
            return asset;
        }

        /// <summary>Le renderer a besoin des données de post-traitement (bloom, tonemapping) fournies par URP.</summary>
        private static void AssignDefaultPostProcessData(UniversalRendererData renderer)
        {
            var so = new SerializedObject(renderer);
            var prop = so.FindProperty("postProcessData");
            if (prop == null || prop.objectReferenceValue != null) return;
            string[] guids = AssetDatabase.FindAssets("t:PostProcessData", new[] { "Packages/com.unity.render-pipelines.universal" });
            if (guids.Length == 0) return;
            prop.objectReferenceValue = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(AssetDatabase.GUIDToAssetPath(guids[0]));
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// Active le nouvel Input System si le projet n'utilise encore que l'ancien Input Manager
        /// (déprécié dans Unity 6.x). Un réglage déjà sur "nouveau" ou "les deux" est conservé.
        /// Unity demande un redémarrage après modification.
        /// </summary>
        private static void ConfigureInputHandling()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets == null || assets.Length == 0) return;
            var so = new SerializedObject(assets[0]);
            var prop = so.FindProperty("activeInputHandler");
            if (prop == null || prop.intValue != 0) return; // 0 = ancien uniquement, 1 = nouveau, 2 = les deux
            prop.intValue = 1;
            so.ApplyModifiedProperties();
            Debug.Log("[SnowRush] Gestion des entrées réglée sur 'Input System Package (New)'. Redémarrez Unity pour l'appliquer.");
        }
    }

    internal static class EditorFolders
    {
        /// <summary>Crée récursivement un dossier d'assets (ex. "Assets/SnowRush/Art/Materials").</summary>
        public static void Ensure(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            string parent = path.Substring(0, slash);
            Ensure(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
        }
    }
}
