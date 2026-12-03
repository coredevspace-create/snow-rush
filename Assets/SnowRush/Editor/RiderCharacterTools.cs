using System.Linq;
using SnowRush.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SnowRush.EditorTools
{
    /// <summary>
    /// Remplace le corps provisoire (primitives) par un personnage humanoïde skinné, par exemple un
    /// personnage Mixamo (gratuit, compte Adobe requis) : FBX déposé dans Assets/SnowRush/Art/Characters.
    /// La planche, la physique, la caméra et les effets ne changent pas ; la pose procédurale existante
    /// est transférée aux os du modèle par <see cref="HumanoidRiderPose"/>.
    /// </summary>
    public static class RiderCharacterTools
    {
        public const string CharactersFolder = SnowRushProjectSetup.Root + "/Art/Characters";
        private const string ModelName = "HumanoidModel";

        /// <summary>Premier modèle du dossier Characters, configuré en Humanoid (null s'il n'y en a pas).</summary>
        public static GameObject FindCharacterModel()
        {
            if (!AssetDatabase.IsValidFolder(CharactersFolder)) return null;
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { CharactersFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (EnsureHumanoid(path)) return AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }
            return null;
        }

        /// <summary>Passe l'import du FBX en "Humanoid" si nécessaire ; renvoie vrai si l'avatar est valide.</summary>
        public static bool EnsureHumanoid(string path)
        {
            if (!(AssetImporter.GetAtPath(path) is ModelImporter imp)) return false;
            if (imp.animationType != ModelImporterAnimationType.Human)
            {
                imp.animationType = ModelImporterAnimationType.Human;
                imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                imp.SaveAndReimport();
            }
            var avatar = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
            if (avatar == null || !avatar.isValid || !avatar.isHuman)
            {
                Debug.LogWarning($"[SnowRush] '{path}' n'a pas pu être configuré en Humanoid (squelette non reconnu). " +
                                 "Sur Mixamo, téléchargez le personnage en 'FBX for Unity', pose 'T-pose'.");
                return false;
            }
            return true;
        }

        /// <summary>Installe le modèle sous BodyRoot et masque le corps provisoire (la planche reste).</summary>
        public static HumanoidRiderPose Attach(RiderRig rig, GameObject modelAsset)
        {
            Remove(rig);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset, rig.bodyRoot);
            instance.name = ModelName;
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;

            var animator = instance.GetComponent<Animator>();
            if (animator == null) animator = instance.AddComponent<Animator>();
            if (animator.avatar == null)
                animator.avatar = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(modelAsset)).OfType<Avatar>().FirstOrDefault();
            animator.runtimeAnimatorController = null;
            animator.applyRootMotion = false;

            // Les os s'éloignent beaucoup de la pose de référence (flips, grabs) : bornes recalculées.
            foreach (var smr in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true)) smr.updateWhenOffscreen = true;

            var pose = instance.AddComponent<HumanoidRiderPose>();
            pose.Configure(rig, rig.GetComponent<RiderPoseAnimator>(), animator);
            EditorUtility.SetDirty(pose);
            SetPlaceholderVisible(rig, false);
            return pose;
        }

        public static void Remove(RiderRig rig)
        {
            foreach (var pose in rig.GetComponentsInChildren<HumanoidRiderPose>(true))
                Object.DestroyImmediate(pose.gameObject);
            SetPlaceholderVisible(rig, true);
        }

        private static void SetPlaceholderVisible(RiderRig rig, bool visible)
        {
            var parts = new[]
            {
                rig.hips, rig.torso, rig.head, rig.frontThigh, rig.frontShin, rig.backThigh, rig.backShin,
                rig.frontUpperArm, rig.frontForearm, rig.backUpperArm, rig.backForearm, rig.frontHand, rig.backHand,
            };
            foreach (var p in parts) if (p != null) p.gameObject.SetActive(visible);
        }

        // ------------------------------------------------------------------ Menus

        [MenuItem("Snow Rush/Personnage/Utiliser le modèle humanoïde sélectionné", priority = 20)]
        private static void UseSelected()
        {
            string path = Selection.activeObject != null ? AssetDatabase.GetAssetPath(Selection.activeObject) : null;
            if (string.IsNullOrEmpty(path) || !(AssetImporter.GetAtPath(path) is ModelImporter))
            {
                EditorUtility.DisplayDialog("Snow Rush", "Sélectionnez d'abord un fichier FBX de personnage dans la fenêtre Project " +
                                                         "(par ex. un personnage Mixamo dans Assets/SnowRush/Art/Characters).", "OK");
                return;
            }
            var rig = Object.FindFirstObjectByType<RiderRig>();
            if (rig == null)
            {
                EditorUtility.DisplayDialog("Snow Rush", "Aucun rider dans la scène ouverte. Générez d'abord la scène d'essai.", "OK");
                return;
            }
            if (!EnsureHumanoid(path)) return;
            Attach(rig, AssetDatabase.LoadAssetAtPath<GameObject>(path));
            EditorSceneManager.MarkSceneDirty(rig.gameObject.scene);
            Debug.Log("[SnowRush] Personnage installé : " + path + ". Enregistrez la scène puis appuyez sur Play.");
        }

        [MenuItem("Snow Rush/Personnage/Revenir au personnage provisoire", priority = 21)]
        private static void RevertToPlaceholder()
        {
            var rig = Object.FindFirstObjectByType<RiderRig>();
            if (rig == null) return;
            Remove(rig);
            EditorSceneManager.MarkSceneDirty(rig.gameObject.scene);
        }
    }
}
