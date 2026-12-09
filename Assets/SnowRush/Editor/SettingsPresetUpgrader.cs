using SnowRush.Data;
using UnityEditor;
using UnityEngine;

namespace SnowRush.EditorTools
{
    /// <summary>
    /// Met à jour les réglages créés avec d'anciennes valeurs de référence (caméra, glisse), dès le chargement des
    /// scripts : après un <c>git pull</c>, la nouvelle caméra et le nouveau plafond de vitesse s'appliquent même sans
    /// régénérer la scène. Chaque mise à jour est annoncée dans la console.
    /// </summary>
    [InitializeOnLoad]
    internal static class SettingsPresetUpgrader
    {
        static SettingsPresetUpgrader()
        {
            EditorApplication.delayCall += UpgradeAll;
        }

        private static void UpgradeAll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(CameraSettings)))
                UpgradeCamera(AssetDatabase.LoadAssetAtPath<CameraSettings>(AssetDatabase.GUIDToAssetPath(guid)));
            foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(SnowboardPhysicsSettings)))
                UpgradePhysics(AssetDatabase.LoadAssetAtPath<SnowboardPhysicsSettings>(AssetDatabase.GUIDToAssetPath(guid)));
        }

        /// <summary>Caméra : les valeurs de référence remplacent tout l'ancien réglage (cadrage refait).</summary>
        internal static void UpgradeCamera(CameraSettings settings)
        {
            if (settings == null || settings.presetVersion >= CameraSettings.CurrentPresetVersion) return;
            string name = settings.name;
            var fresh = ScriptableObject.CreateInstance<CameraSettings>();
            EditorUtility.CopySerialized(fresh, settings);
            Object.DestroyImmediate(fresh);
            settings.name = name;
            settings.presetVersion = CameraSettings.CurrentPresetVersion;
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Debug.Log($"[SnowRush] Réglages caméra « {name} » mis à jour (v{CameraSettings.CurrentPresetVersion}) : valeurs de " +
                      "référence ; pendant les sauts, le rider reste cadré près du centre de l'écran, même en retombant vite.");
        }

        /// <summary>Glisse : seules les valeurs changées par une version sont reprises (les autres réglages restent).</summary>
        internal static void UpgradePhysics(SnowboardPhysicsSettings settings)
        {
            if (settings == null || settings.presetVersion >= SnowboardPhysicsSettings.CurrentPresetVersion) return;
            var c = settings.Config;
            if (settings.presetVersion < 2)
            {
                // v2 : plafond vers 85 km/h (au lieu de 108, et jusqu'à 150 après les sauts).
                c.MaxSpeed = 23.5f;
                c.OverSpeedDamping = 3f;
                c.AirDrag = 0.0052f;
                c.LandingMaxOverspeed = 1.1f;
            }
            settings.presetVersion = SnowboardPhysicsSettings.CurrentPresetVersion;
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Debug.Log($"[SnowRush] Réglages de glisse « {settings.name} » mis à jour (v{SnowboardPhysicsSettings.CurrentPresetVersion}) : " +
                      "vitesse plafonnée vers 85 km/h.");
        }
    }
}
