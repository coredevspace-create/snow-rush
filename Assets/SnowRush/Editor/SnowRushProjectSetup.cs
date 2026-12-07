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
        /// <remarks>Appelée aussi par la génération de la scène : les réglages de rendu suivent toujours le code.</remarks>
        internal static void ConfigureRendering()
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
                // HDR aussi en MOYENNE : sans lui la neige au soleil sature en blanc (format 32 bits, coût faible sur mobile).
                var medium = CreateOrLoadPipeline("SnowRush_URP_Medium", renderer, renderScale: 0.9f, shadowDistance: 60f, msaa: 2, hdr: true);
                var high = CreateOrLoadPipeline("SnowRush_URP_High", renderer, renderScale: 1f, shadowDistance: 90f, msaa: 4, hdr: true);
                // Ombres : BASSE = une cascade nette 1024 ; MOYENNE = deux cascades douces 2048 ; HAUTE = quatre cascades douces.
                ConfigureShadows(low, resolution: 1024, cascades: 1, soft: false, softQuality: 1, hdrGrading: false);
                ConfigureShadows(medium, resolution: 2048, cascades: 2, soft: true, softQuality: 1, hdrGrading: true);
                ConfigureShadows(high, resolution: 2048, cascades: 4, soft: true, softQuality: 2, hdrGrading: true);

                GraphicsSettings.defaultRenderPipeline = high;

                // Associe chaque niveau de qualité Unity au profil URP du niveau du jeu correspondant
                // (même règle qu'en jeu : SnowRush.Core.GraphicsQuality).
                int current = QualitySettings.GetQualityLevel();
                string[] names = QualitySettings.names;
                var pipelines = new[] { low, medium, high };
                var report = new System.Text.StringBuilder();
                for (int i = 0; i < names.Length; i++)
                {
                    QualitySettings.SetQualityLevel(i, false);
                    int tier = SnowRush.Core.GraphicsQuality.TierOfUnityLevel(names, i);
                    QualitySettings.renderPipeline = pipelines[tier];
                    report.Append(names[i]).Append(" → ").Append(SnowRush.Core.GraphicsQuality.Labels[tier]).Append("  ");
                }
                QualitySettings.SetQualityLevel(current, false);
                Debug.Log("[SnowRush] URP configuré : profils Low / Medium / High dans " + RenderingFolder +
                          ". Niveaux Unity → niveaux du jeu : " + report);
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

        /// <summary>
        /// Ombres et étalonnage d'un profil URP. Réglés par leurs noms sérialisés (pas d'API publique pour tout) :
        /// un nom inconnu dans une future version d'URP est signalé dans la console, sans bloquer le reste.
        /// </summary>
        private static void ConfigureShadows(UniversalRenderPipelineAsset asset, int resolution, int cascades, bool soft,
                                             int softQuality, bool hdrGrading)
        {
            var so = new SerializedObject(asset);
            SetInt(so, asset, "m_MainLightShadowmapResolution", resolution);
            SetInt(so, asset, "m_ShadowCascadeCount", cascades);
            SetFloat(so, asset, "m_Cascade2Split", 0.22f);
            var c4 = so.FindProperty("m_Cascade4Split");
            if (c4 != null) c4.vector3Value = new Vector3(0.07f, 0.2f, 0.45f);
            SetFloat(so, asset, "m_CascadeBorder", 0.15f);
            SetBool(so, asset, "m_MainLightShadowsSupported", true);
            SetBool(so, asset, "m_SoftShadowsSupported", soft);
            SetInt(so, asset, "m_SoftShadowQuality", softQuality); // 1 = faible, 2 = moyenne, 3 = haute
            SetFloat(so, asset, "m_ShadowDepthBias", 1f);
            SetFloat(so, asset, "m_ShadowNormalBias", 0.8f);
            SetInt(so, asset, "m_ColorGradingMode", hdrGrading ? 1 : 0); // 1 = étalonnage HDR (profils avec HDR)
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }

        private static SerializedProperty Find(SerializedObject so, UnityEngine.Object owner, string name)
        {
            var p = so.FindProperty(name);
            if (p == null) Debug.LogWarning($"[SnowRush] Réglage URP introuvable dans {owner.name} : {name} (version d'URP différente). Ignoré.");
            return p;
        }

        private static void SetInt(SerializedObject so, UnityEngine.Object owner, string name, int value)
        {
            var p = Find(so, owner, name);
            if (p != null) p.intValue = value;
        }

        private static void SetFloat(SerializedObject so, UnityEngine.Object owner, string name, float value)
        {
            var p = Find(so, owner, name);
            if (p != null) p.floatValue = value;
        }

        private static void SetBool(SerializedObject so, UnityEngine.Object owner, string name, bool value)
        {
            var p = Find(so, owner, name);
            if (p != null) p.boolValue = value;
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
