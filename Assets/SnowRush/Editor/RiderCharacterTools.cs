using System.Collections.Generic;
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
        /// <summary>Notre rider, généré par Tools/ArtGen/generate_rider.py (Blender).</summary>
        public const string OwnRiderPath = SnowRushProjectSetup.Root + "/Art/Rider/SnowRushRider.fbx";
        private const string RiderMaterialFolder = SnowRushProjectSetup.Root + "/Art/Materials/Rider";

        /// <summary>Tenue par défaut (style semi-réaliste stylisé) : couleur, lissage, métal. Clé = nom du matériau dans le FBX.</summary>
        private static readonly Dictionary<string, (Color color, float smoothness, float metallic)> RiderLook =
            new Dictionary<string, (Color, float, float)>
            {
                { "Rider_Jacket", (new Color(0.93f, 0.94f, 0.96f), 0.3f, 0f) },
                { "Rider_JacketAccent", (new Color(0.0f, 0.62f, 0.7f), 0.35f, 0f) },
                { "Rider_Pants", (new Color(0.13f, 0.14f, 0.17f), 0.22f, 0f) },
                { "Rider_Gaiter", (new Color(0.07f, 0.07f, 0.08f), 0.1f, 0f) },
                { "Rider_Helmet", (new Color(0.05f, 0.05f, 0.06f), 0.82f, 0f) },
                { "Rider_Lens", (new Color(0.42f, 0.25f, 0.9f), 0.95f, 0.6f) },
                { "Rider_Strap", (new Color(0.0f, 0.62f, 0.7f), 0.3f, 0f) },
                { "Rider_Gloves", (new Color(0.07f, 0.07f, 0.08f), 0.3f, 0f) },
                { "Rider_Boots", (new Color(0.16f, 0.16f, 0.18f), 0.35f, 0f) },
                { "Rider_Backpack", (new Color(0.12f, 0.13f, 0.16f), 0.3f, 0f) },
            };
        private const string ModelName = "HumanoidModel";

        /// <summary>
        /// Modèle du rider : un personnage déposé dans Art/Characters est prioritaire (essais) ;
        /// sinon notre rider (Art/Rider). Null si aucun n'est utilisable.
        /// </summary>
        public static GameObject FindCharacterModel()
        {
            if (AssetDatabase.IsValidFolder(CharactersFolder))
            {
                foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { CharactersFolder }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (EnsureHumanoid(path)) return AssetDatabase.LoadAssetAtPath<GameObject>(path);
                }
            }
            if (AssetImporter.GetAtPath(OwnRiderPath) is ModelImporter)
            {
                ApplyRiderMaterials(OwnRiderPath);
                if (EnsureHumanoid(OwnRiderPath)) return AssetDatabase.LoadAssetAtPath<GameObject>(OwnRiderPath);
            }
            return null;
        }

        /// <summary>Remplace les matériaux du FBX par des matériaux URP du projet (même nom) : base des tenues personnalisables.</summary>
        public static void ApplyRiderMaterials(string modelPath)
        {
            if (!(AssetImporter.GetAtPath(modelPath) is ModelImporter imp)) return;
            EditorFolders.Ensure(RiderMaterialFolder);
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            bool changed = false;
            foreach (var kv in RiderLook)
            {
                string matPath = $"{RiderMaterialFolder}/{kv.Key}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null)
                {
                    mat = new Material(shader);
                    AssetDatabase.CreateAsset(mat, matPath);
                }
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", kv.Value.color);
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", kv.Value.color);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", kv.Value.smoothness);
                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", kv.Value.metallic);
                mat.enableInstancing = true;
                EditorUtility.SetDirty(mat);

                var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key);
                if (!imp.GetExternalObjectMap().TryGetValue(id, out var current) || current != mat)
                {
                    imp.AddRemap(id, mat);
                    changed = true;
                }
            }
            AssetDatabase.SaveAssets();
            if (changed) imp.SaveAndReimport();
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

        [MenuItem("Snow Rush/Personnage/Utiliser notre rider (SnowRushRider)", priority = 19)]
        private static void UseOwnRider()
        {
            var rig = Object.FindFirstObjectByType<RiderRig>();
            if (rig == null || !(AssetImporter.GetAtPath(OwnRiderPath) is ModelImporter))
            {
                EditorUtility.DisplayDialog("Snow Rush", "Il faut la scène d'essai ouverte et le fichier " + OwnRiderPath + ".", "OK");
                return;
            }
            ApplyRiderMaterials(OwnRiderPath);
            if (!EnsureHumanoid(OwnRiderPath)) return;
            Attach(rig, AssetDatabase.LoadAssetAtPath<GameObject>(OwnRiderPath));
            EditorSceneManager.MarkSceneDirty(rig.gameObject.scene);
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
