using System.Collections.Generic;
using SnowRush.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SnowRush.EditorTools
{
    /// <summary>
    /// Répare une scène dont le personnage 3D du rider a disparu (fichier supprimé ou renommé par une mise à jour
    /// du projet) : sans cela, le corps provisoire reste masqué et seule la planche s'affiche.
    /// Vérifié après chaque chargement des scripts et à l'ouverture d'une scène. Ne fait rien si le personnage
    /// est en place ou si le corps provisoire est affiché (choix « Revenir au personnage provisoire »).
    /// </summary>
    [InitializeOnLoad]
    internal static class RiderSceneRepair
    {
        static RiderSceneRepair()
        {
            if (Application.isBatchMode) return;
            EditorSceneManager.sceneOpened += OnSceneOpened;
            EditorApplication.delayCall += RepairOpenScenes;
        }

        private static void OnSceneOpened(Scene scene, OpenSceneMode mode)
        {
            EditorApplication.delayCall += () => Repair(scene);
        }

        private static void RepairOpenScenes()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++) Repair(SceneManager.GetSceneAt(i));
        }

        private static void Repair(Scene scene)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !scene.IsValid() || !scene.isLoaded) return;

            var broken = new List<RiderRig>();
            foreach (var root in scene.GetRootGameObjects())
                foreach (var rig in root.GetComponentsInChildren<RiderRig>(true))
                    if (rig.PlaceholderBodyHidden && !RiderCharacterTools.HasUsableCharacter(rig)) broken.Add(rig);
            if (broken.Count == 0) return;

            bool wasDirty = scene.isDirty;
            var model = RiderCharacterTools.FindCharacterModel();
            foreach (var rig in broken)
            {
                if (rig == null) continue;
                if (model != null)
                {
                    RiderCharacterTools.Attach(rig, model);
                    Debug.Log($"[SnowRush] Le personnage du rider n'existait plus dans la scène « {scene.name} » : " +
                              $"remplacé par {AssetDatabase.GetAssetPath(model)}.", rig);
                }
                else
                {
                    RiderCharacterTools.Remove(rig);
                    Debug.LogWarning($"[SnowRush] Le personnage du rider n'existait plus dans la scène « {scene.name} » " +
                                     "et aucun autre n'est utilisable : corps provisoire réaffiché.", rig);
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            // Aucune autre modification en cours : on enregistre, pour ne pas laisser une question « Save ? » inattendue.
            if (!wasDirty && !string.IsNullOrEmpty(scene.path)) EditorSceneManager.SaveScene(scene);
        }
    }
}
