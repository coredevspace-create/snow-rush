using SnowRush.Level;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SnowRush.EditorTools
{
    /// <summary>
    /// Met à jour une scène générée avant l'arrivée des balises sur la piste générée (Sans fin, FORÊT, NUIT) : donne à
    /// <see cref="EndlessTrack"/> le matériau des balises des Alpes, sans avoir à régénérer la scène. Une seule fois par
    /// scène : si le champ est vidé ensuite à la main (pas de balises), il le reste.
    /// Vérifié après chaque chargement des scripts et à l'ouverture d'une scène, comme <see cref="RiderSceneRepair"/>.
    /// </summary>
    [InitializeOnLoad]
    internal static class TrackMarkerUpgrade
    {
        private const string DoneKey = "SnowRush.TrackMarkers.";

        static TrackMarkerUpgrade()
        {
            if (Application.isBatchMode) return;
            EditorSceneManager.sceneOpened += (scene, mode) => EditorApplication.delayCall += () => Upgrade(scene);
            EditorApplication.delayCall += UpgradeOpenScenes;
        }

        private static void UpgradeOpenScenes()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++) Upgrade(SceneManager.GetSceneAt(i));
        }

        private static void Upgrade(Scene scene)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !scene.IsValid() || !scene.isLoaded) return;
            if (string.IsNullOrEmpty(scene.path) || EditorPrefs.GetBool(DoneKey + scene.path, false)) return;

            bool wasDirty = scene.isDirty, changed = false, found = false;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var track in root.GetComponentsInChildren<EndlessTrack>(true))
                {
                    found = true;
                    var so = new SerializedObject(track);
                    var prop = so.FindProperty("markerMaterial");
                    if (prop == null || prop.objectReferenceValue != null) continue;
                    var material = TrackDecor.MarkerMaterial();
                    if (material == null) return;
                    prop.objectReferenceValue = material;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    changed = true;
                    Debug.Log($"[SnowRush] Balises de bord de piste ajoutées à la piste générée de la scène « {scene.name} ».", track);
                }
            if (!found) return;
            EditorPrefs.SetBool(DoneKey + scene.path, true);
            if (!changed) return;
            EditorSceneManager.MarkSceneDirty(scene);
            // Aucune autre modification en cours : on enregistre, pour ne pas laisser une question « Save ? » inattendue.
            if (!wasDirty) EditorSceneManager.SaveScene(scene);
        }
    }
}
