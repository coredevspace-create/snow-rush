using System.Linq;
using SnowRush.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SnowRush.EditorTools
{
    /// <summary>
    /// Remplace le corps provisoire (primitives) par un personnage humanoïde skinné : par défaut notre rider
    /// (Assets/SnowRush/Art/Rider, construit par Tools/ArtGen/build_rider_from_meshy.py), ou un personnage
    /// d'essai (ex. Mixamo) déposé dans Assets/SnowRush/Art/Characters.
    /// La planche, la physique, la caméra et les effets ne changent pas ; la pose procédurale existante
    /// est transférée aux os du modèle par <see cref="HumanoidRiderPose"/>.
    /// </summary>
    public static class RiderCharacterTools
    {
        public const string CharactersFolder = SnowRushProjectSetup.Root + "/Art/Characters";
        public const string RiderFolder = SnowRushProjectSetup.Root + "/Art/Rider";
        /// <summary>Notre rider : modèle Meshy (CC BY 4.0) texturé et riggé par Tools/ArtGen/build_rider_from_meshy.py.</summary>
        public const string OwnRiderPath = RiderFolder + "/SnowRushRider_v2.fbx";
        private const string RiderMaterialFolder = RealisticArt.MaterialFolder + "/Rider";

        /// <summary>Matériau unique du rider dans le FBX, remplacé par un matériau URP du projet (même nom).</summary>
        private const string BodyMaterial = "Rider_Body";
        private const string BodyAlbedo = RiderFolder + "/SnowRushRider_v2_Albedo.jpg";
        /// <summary>R = métal, A = lissage (verres du masque brillants, casque satiné, tissu mat). Linéaire.</summary>
        private const string BodyMetalSmooth = RiderFolder + "/SnowRushRider_v2_MetalSmooth.png";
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

        /// <summary>
        /// Remplace le matériau du FBX par un matériau URP Lit du projet (textures couleur et métal/lissage du rider) :
        /// base des tenues personnalisables (Phase 3 : autre texture, même modèle).
        /// </summary>
        public static void ApplyRiderMaterials(string modelPath)
        {
            if (!(AssetImporter.GetAtPath(modelPath) is ModelImporter imp)) return;
            var albedo = RealisticArt.Tex(BodyAlbedo, normal: false);
            var metalSmooth = RealisticArt.Tex(BodyMetalSmooth, normal: false, linear: true);
            if (albedo == null)
            {
                Debug.LogWarning($"[SnowRush] Texture du rider introuvable : {BodyAlbedo}. Le modèle garde le matériau importé du FBX.");
                return;
            }
            EditorFolders.Ensure(RiderMaterialFolder);
            var mat = RealisticArt.Lit("Rider/" + BodyMaterial, albedo, null, 1f, Color.white, 1f, Vector2.one, metalSmooth);
            AssetDatabase.SaveAssets();

            var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), BodyMaterial);
            if (!imp.GetExternalObjectMap().TryGetValue(id, out var current) || current != mat)
            {
                imp.AddRemap(id, mat);
                imp.SaveAndReimport();
            }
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
                                 "Voir Rig > Configure dans l'inspecteur du modèle ; pour un personnage Mixamo, " +
                                 "téléchargez-le en 'FBX for Unity', pose 'T-pose'.");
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
            SetPlaceholderVisible(rig, false, instance.transform);
            return pose;
        }

        public static void Remove(RiderRig rig)
        {
            foreach (var pose in rig.GetComponentsInChildren<HumanoidRiderPose>(true))
                Object.DestroyImmediate(pose.gameObject);
            // Restes d'un modèle dont le fichier a disparu (prefab manquant) : rien à afficher, on les retire.
            if (rig.bodyRoot != null)
            {
                for (int i = rig.bodyRoot.childCount - 1; i >= 0; i--)
                {
                    var child = rig.bodyRoot.GetChild(i).gameObject;
                    if (!child.name.StartsWith(ModelName, System.StringComparison.Ordinal) && !PrefabUtility.IsPrefabAssetMissing(child)) continue;
                    try { Object.DestroyImmediate(child); }
                    catch (System.Exception e) { Debug.LogWarning($"[SnowRush] Impossible de retirer '{child.name}' : {e.Message}. Supprimez-le à la main.", child); }
                }
            }
            SetPlaceholderVisible(rig, true);
        }

        /// <summary>
        /// Vrai si le rig porte un personnage 3D affichable : mesh skinné présent et avatar humanoïde valide.
        /// Faux par exemple quand le fichier du modèle a été supprimé ou renommé (prefab manquant).
        /// </summary>
        public static bool HasUsableCharacter(RiderRig rig)
        {
            foreach (var pose in rig.GetComponentsInChildren<HumanoidRiderPose>(true))
            {
                var animator = pose.GetComponent<Animator>();
                if (animator == null || animator.avatar == null || !animator.avatar.isValid || !animator.avatar.isHuman) continue;
                foreach (var smr in pose.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    if (smr.sharedMesh != null) return true;
            }
            return false;
        }

        private static void SetPlaceholderVisible(RiderRig rig, bool visible, Transform model = null)
            => rig.SetPlaceholderBodyVisible(visible, model);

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
            var rig = Object.FindAnyObjectByType<RiderRig>();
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
            var rig = Object.FindAnyObjectByType<RiderRig>();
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
            var rig = Object.FindAnyObjectByType<RiderRig>();
            if (rig == null) return;
            Remove(rig);
            EditorSceneManager.MarkSceneDirty(rig.gameObject.scene);
        }
    }
}
