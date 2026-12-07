using System.Collections.Generic;
using SnowRush.CameraSystem;
using SnowRush.Controls;
using SnowRush.Core;
using SnowRush.Data;
using SnowRush.DebugTools;
using SnowRush.Game;
using SnowRush.Level;
using SnowRush.Player;
using SnowRush.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using CameraSettings = SnowRush.Data.CameraSettings;

namespace SnowRush.EditorTools
{
    /// <summary>
    /// Génère la scène "Phase1_Playground" : une longue pente enneigée avec tremplins, sapins,
    /// rochers, montagnes en arrière-plan, le rider provisoire, la caméra de poursuite et l'éclairage.
    /// Objectif : régler la sensation de glisse (Phase 1). La scène peut être régénérée à tout moment.
    /// </summary>
    public static class PlaygroundSceneBuilder
    {
        public const string ScenePath = SnowRushProjectSetup.Root + "/Scenes/Phase1_Playground.unity";
        private const string SettingsFolder = SnowRushProjectSetup.Root + "/Settings/Gameplay";
        private const string MeshFolder = SnowRushProjectSetup.Root + "/Art/Placeholder/Meshes";
        /// <summary>Ligne d'arrivée du mode Descente (m depuis le haut de la piste) : après le dernier tremplin.</summary>
        private const float FinishDistance = 1240f;

        [MenuItem("Snow Rush/Setup/2. Générer la scène d'essai (Phase 1)", priority = 2)]
        public static void BuildPlayground()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorFolders.Ensure(SnowRushProjectSetup.Root + "/Scenes");
            EditorFolders.Ensure(SettingsFolder);
            EditorFolders.Ensure(MeshFolder);

            var mats = PlaceholderMaterials.CreateAll();
            var art = RealisticArt.Load();
            // Nouvelle scène AVANT de charger les réglages : l'ouverture d'une scène décharge les assets
            // non référencés, ce qui laissait des références vides dans la scène générée.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var physicsSettings = LoadOrCreate<SnowboardPhysicsSettings>(SettingsFolder + "/SnowboardPhysics_Default.asset");
            var cameraSettings = LoadOrCreate<CameraSettings>(SettingsFolder + "/Camera_Default.asset");
            SettingsPresetUpgrader.UpgradeCamera(cameraSettings);
            SettingsPresetUpgrader.UpgradePhysics(physicsSettings);
            var controlSettings = LoadOrCreate<ControlSettings>(SettingsFolder + "/Controls_Default.asset");
            var rnd = new System.Random(1234);

            var sun = RealisticEnvironment.BuildLighting(art, mats.Skybox);
            var terrain = BuildTerrain(art.Snow != null ? art.Snow : mats.Snow);
            var kickerZones = BuildKickers(terrain, art.SnowPacked != null ? art.SnowPacked : mats.SnowPacked);
            var firs = RealisticEnvironment.FirTrees(art, mats);
            BuildTrees(terrain, firs.meshes, firs.materials, rnd, kickerZones);
            BuildRocks(terrain, art, mats, rnd, kickerZones);
            TrackDecor.Build(terrain, FinishDistance, rnd);
            if (art.SnowLayer != null) RealisticEnvironment.BuildBackdropTerrain(terrain, art, firs.prefabs, 7);
            else BuildBackdrop(terrain, mats);

            var player = BuildPlayer(terrain, mats, physicsSettings, controlSettings);
            var character = RiderCharacterTools.FindCharacterModel();
            if (character != null)
            {
                RiderCharacterTools.Attach(player.GetComponentInChildren<RiderRig>(), character);
                Debug.Log("[SnowRush] Personnage humanoïde utilisé : " + AssetDatabase.GetAssetPath(character));
            }
            var cam = BuildCamera(player, cameraSettings, mats);
            BuildPostProcessing();
            BuildDescentMode(terrain, player, mats);

            var systems = new GameObject("Systems");
            systems.AddComponent<GameBootstrap>();
            var hud = systems.AddComponent<RiderDebugHud>();
            SetRef(hud, "player", player);
            SetValue(hud, "visible", false); // affichage de réglage : F1 (ou trois doigts) pour l'afficher

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuild(ScenePath);
            ValidateReferences(player, physicsSettings, controlSettings, cameraSettings);
            BakeEnvironmentLighting();
            Selection.activeGameObject = player.gameObject;
            Debug.Log("[SnowRush] Scène de jeu générée (mode Descente) : " + ScenePath + ". Appuyez sur Play, puis JOUER dans le menu. " +
                      "Souris : maintenir le clic et glisser = diriger, glisser vite vers le haut = sauter, vers le bas = freiner. " +
                      "Clavier : flèches/QD, Espace, bas = freiner, Échap = pause. F1 : affichage de réglage.");
        }

        // ------------------------------------------------------------------ Terrain et modules

        private static SlopeTerrain BuildTerrain(Material snow)
        {
            var go = new GameObject("SlopeTerrain", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
            go.isStatic = true;
            var terrain = go.AddComponent<SlopeTerrain>();
            go.AddComponent<SnowSurface>();
            go.GetComponent<MeshRenderer>().sharedMaterial = snow;
            terrain.Generate();
            return terrain;
        }

        /// <summary>Place des tremplins de tailles croissantes ; renvoie leurs zones (z) pour éviter d'y mettre des obstacles.</summary>
        private static List<Vector2> BuildKickers(SlopeTerrain terrain, Material packedSnow)
        {
            var parent = new GameObject("Kickers").transform;
            var zones = new List<Vector2>();
            // (x, z, largeur, longueur, hauteur)
            var specs = new (float x, float z, float w, float l, float h)[]
            {
                (0f, 110f, 5f, 5f, 1.1f),
                (0f, 210f, 6f, 7f, 2f),
                (0f, 330f, 7f, 9f, 3f),
                (-14f, 450f, 6f, 7f, 2f),
                (14f, 450f, 6f, 7f, 2.4f),
                (0f, 600f, 8f, 10f, 3.6f),
                (-16f, 760f, 6f, 7f, 2.2f),
                (16f, 810f, 6f, 8f, 2.8f),
                (0f, 960f, 9f, 11f, 4.2f),
                (0f, 1120f, 7f, 8f, 2.6f),
            };
            int i = 0;
            foreach (var s in specs)
            {
                var go = new GameObject($"Kicker_{i++:00} ({s.h:0.0} m)", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
                go.transform.SetParent(parent, false);
                var k = go.AddComponent<KickerRamp>();
                k.width = s.w; k.length = s.l; k.height = s.h;
                go.AddComponent<SnowSurface>();
                go.GetComponent<MeshRenderer>().sharedMaterial = packedSnow;
                Vector3 p = terrain.SampleWorld(s.x, s.z);
                Vector3 n = terrain.NormalWorld(s.x, s.z);
                go.transform.SetPositionAndRotation(p, Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.forward, n), n));
                k.Build();
                zones.Add(new Vector2(s.z - 30f, s.z + s.l + 45f));
            }
            return zones;
        }

        private static bool InZone(List<Vector2> zones, float z)
        {
            foreach (var zone in zones) if (z >= zone.x && z <= zone.y) return true;
            return false;
        }

        private static void BuildTrees(SlopeTerrain terrain, Mesh[] treeMeshes, Material[] materials, System.Random rnd, List<Vector2> kickerZones)
        {
            var parent = new GameObject("Trees").transform;
            float half = terrain.width * 0.5f;
            float rideHalf = terrain.rideableWidth * 0.5f;

            // Forêt dense sur les bords relevés (décor + limites naturelles).
            for (int i = 0; i < 380; i++)
            {
                float side = rnd.NextDouble() < 0.5 ? -1f : 1f;
                float x = side * Mathf.Lerp(rideHalf + 4f, half - 2f, (float)rnd.NextDouble());
                float z = (float)rnd.NextDouble() * (terrain.length - 20f) + 10f;
                PlaceTree(parent, terrain, treeMeshes[rnd.Next(treeMeshes.Length)], materials, x, z, Mathf.Lerp(7f, 15f, (float)rnd.NextDouble()), rnd);
            }

            // Lisière : des sapins serrés juste derrière les filets et les banderoles, qui encadrent la piste.
            for (int i = 0; i < 110; i++)
            {
                float side = rnd.NextDouble() < 0.5 ? -1f : 1f;
                float x = side * Mathf.Lerp(rideHalf + 6.5f, rideHalf + 14f, (float)rnd.NextDouble());
                float z = (float)rnd.NextDouble() * (terrain.length - 30f) + 15f;
                PlaceTree(parent, terrain, treeMeshes[rnd.Next(treeMeshes.Length)], materials, x, z, Mathf.Lerp(4.5f, 10f, (float)rnd.NextDouble()), rnd);
            }

            // Quelques sapins isolés sur la piste : de vrais obstacles à éviter.
            int placed = 0;
            for (int attempt = 0; attempt < 400 && placed < 34; attempt++)
            {
                float z = Mathf.Lerp(140f, terrain.length - 60f, (float)rnd.NextDouble());
                if (InZone(kickerZones, z)) continue;
                float x = Mathf.Lerp(-rideHalf + 4f, rideHalf - 4f, (float)rnd.NextDouble());
                PlaceTree(parent, terrain, treeMeshes[rnd.Next(treeMeshes.Length)], materials, x, z, Mathf.Lerp(6f, 11f, (float)rnd.NextDouble()), rnd);
                placed++;
            }
        }

        private static void PlaceTree(Transform parent, SlopeTerrain terrain, Mesh mesh, Material[] materials, float x, float z, float height, System.Random rnd)
        {
            var go = new GameObject("Tree", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.position = terrain.SampleWorld(x, z) - Vector3.up * 0.3f;
            go.transform.rotation = Quaternion.Euler(0f, (float)rnd.NextDouble() * 360f, 0f);
            float w = height * Mathf.Lerp(0.85f, 1.1f, (float)rnd.NextDouble());
            go.transform.localScale = new Vector3(w, height, w);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterials = materials;
            go.isStatic = true;

            // Collider : tronc + base du feuillage (on peut frôler les branches hautes).
            var col = go.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.25f, 0f);
            col.height = 0.5f;
            col.radius = 0.07f;
            go.AddComponent<Obstacle>().blocksCamera = false;
        }

        private static void BuildRocks(SlopeTerrain terrain, RealisticArt art, PlaceholderMaterials mats, System.Random rnd, List<Vector2> kickerZones)
        {
            var parent = new GameObject("Rocks").transform;
            float rideHalf = terrain.rideableWidth * 0.5f;
            float half = terrain.width * 0.5f;
            int placed = 0;
            // Rochers sur la piste : obstacles à éviter.
            for (int attempt = 0; attempt < 300 && placed < 26; attempt++)
            {
                float z = Mathf.Lerp(160f, terrain.length - 60f, (float)rnd.NextDouble());
                if (InZone(kickerZones, z)) continue;
                float x = Mathf.Lerp(-rideHalf, rideHalf, (float)rnd.NextDouble());
                float s = Mathf.Lerp(1.2f, 2.6f, (float)rnd.NextDouble());
                if (RealisticEnvironment.Rock(art, rnd, parent, terrain.SampleWorld(x, z), s * 1.6f, obstacle: true) == null)
                    PlaceholderRock(parent, mats, rnd, terrain.SampleWorld(x, z), s);
                placed++;
            }
            // Gros blocs à demi enfouis sur les berges : décor (et limites naturelles).
            if (art.Rock07Mesh == null && art.Rock09Mesh == null) return;
            // Rochers de lisière, juste au bord de la piste.
            for (int i = 0; i < 30; i++)
            {
                float side = rnd.NextDouble() < 0.5 ? -1f : 1f;
                float x = side * Mathf.Lerp(rideHalf + 2.6f, rideHalf + 10f, (float)rnd.NextDouble());
                float z = Mathf.Lerp(40f, terrain.length - 30f, (float)rnd.NextDouble());
                RealisticEnvironment.Rock(art, rnd, parent, terrain.SampleWorld(x, z), Mathf.Lerp(1.4f, 3f, (float)rnd.NextDouble()), obstacle: true);
            }
            for (int i = 0; i < 60; i++)
            {
                float side = rnd.NextDouble() < 0.5 ? -1f : 1f;
                float x = side * Mathf.Lerp(rideHalf + 6f, half - 3f, (float)rnd.NextDouble());
                float z = Mathf.Lerp(30f, terrain.length - 20f, (float)rnd.NextDouble());
                RealisticEnvironment.Rock(art, rnd, parent, terrain.SampleWorld(x, z), Mathf.Lerp(3f, 7f, (float)rnd.NextDouble()), obstacle: true);
            }
        }

        private static void PlaceholderRock(Transform parent, PlaceholderMaterials mats, System.Random rnd, Vector3 ground, float s)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Rock (provisoire)";
            go.transform.SetParent(parent, false);
            go.transform.position = ground - Vector3.up * s * 0.2f;
            go.transform.rotation = Quaternion.Euler((float)rnd.NextDouble() * 30f, (float)rnd.NextDouble() * 360f, (float)rnd.NextDouble() * 30f);
            go.transform.localScale = new Vector3(s * 1.3f, s * 0.75f, s);
            go.GetComponent<Renderer>().sharedMaterial = mats.Rock;
            go.AddComponent<Obstacle>();
            go.isStatic = true;
        }

        /// <summary>Montagnes lointaines (sans collision) pour donner de la profondeur au paysage.</summary>
        private static void BuildBackdrop(SlopeTerrain terrain, PlaceholderMaterials mats)
        {
            var parent = new GameObject("Backdrop").transform;
            var meshes = new Mesh[4];
            for (int i = 0; i < meshes.Length; i++) meshes[i] = SaveMesh(ProceduralMeshes.Mountain(100 + i), $"{MeshFolder}/Mountain_{i}.asset");

            float midY = terrain.SampleWorld(0f, terrain.length * 0.5f).y;
            var spots = new (float x, float z, float r, float h)[]
            {
                (-520f, 200f, 380f, 520f), (-700f, 750f, 450f, 640f), (-560f, 1350f, 420f, 560f),
                (540f, 350f, 400f, 560f), (720f, 950f, 480f, 700f), (560f, 1500f, 380f, 520f),
                (-250f, 2300f, 520f, 760f), (300f, 2400f, 560f, 820f), (0f, 2700f, 600f, 900f),
                (-900f, 1900f, 500f, 620f), (950f, 2000f, 520f, 660f),
            };
            int idx = 0;
            foreach (var s in spots)
            {
                var go = new GameObject("Mountain", typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(parent, false);
                go.transform.position = new Vector3(s.x, midY - 260f - s.z * 0.12f, s.z);
                go.transform.rotation = Quaternion.Euler(0f, idx * 47f, 0f);
                go.transform.localScale = new Vector3(s.r, s.h, s.r);
                go.GetComponent<MeshFilter>().sharedMesh = meshes[idx % meshes.Length];
                var r = go.GetComponent<MeshRenderer>();
                r.sharedMaterial = mats.MountainSnow;
                r.shadowCastingMode = ShadowCastingMode.Off;
                go.isStatic = true;
                idx++;
            }
        }

        // ------------------------------------------------------------------ Joueur et caméra

        private static PlayerController BuildPlayer(SlopeTerrain terrain, PlaceholderMaterials mats,
                                                    SnowboardPhysicsSettings physics, ControlSettings controls)
        {
            var go = new GameObject("Player");
            go.transform.position = terrain.SampleWorld(0f, 8f) + Vector3.up * 0.3f;
            go.transform.rotation = Quaternion.identity;

            var router = go.AddComponent<RiderInputRouter>();
            SetRef(router, "controlSettings", controls);

            var controller = go.AddComponent<PlayerController>();
            SetRef(controller, "physicsSettings", physics);
            SetRef(controller, "input", router);

            var rig = PlaceholderRiderBuilder.Build(go.transform, mats.Rider);
            SetRef(rig.GetComponent<RiderPoseAnimator>(), "player", controller);

            var fx = go.AddComponent<RiderEffects>();
            SetRef(fx, "player", controller);
            SetRef(fx, "rig", rig);
            SetRef(fx, "snowParticleMaterial", mats.Particle);
            SetRef(fx, "trackMaterial", mats.Track);
            return controller;
        }

        private static Camera BuildCamera(PlayerController player, CameraSettings settings, PlaceholderMaterials mats)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            var cam = go.AddComponent<Camera>();
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 3500f;
            cam.fieldOfView = settings.fov;
            go.AddComponent<AudioListener>();
            go.transform.position = player.transform.position + new Vector3(0f, 2.5f, -6f);

            var additional = cam.GetUniversalAdditionalCameraData();
            if (additional != null) additional.renderPostProcessing = true;

            var follow = go.AddComponent<RiderCameraController>();
            SetRef(follow, "target", player);
            SetRef(follow, "settings", settings);

            var streaks = go.AddComponent<SpeedStreaks>();
            SetRef(streaks, "player", player);
            SetRef(streaks, "material", mats.Particle);

            var snowGo = new GameObject("AmbientSnowfall");
            var snow = snowGo.AddComponent<AmbientSnowfall>();
            SetRef(snow, "follow", go.transform);
            SetRef(snow, "flakeMaterial", mats.Particle);
            return cam;
        }

        /// <summary>Post-traitement léger : tonemapping, bloom discret (reflets sur la neige), vignette.</summary>
        private static void BuildPostProcessing()
        {
            string path = SnowRushProjectSetup.Root + "/Settings/Rendering/PostProcess_Day.asset";
            EditorFolders.Ensure(SnowRushProjectSetup.RenderingFolder);
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);

                var tonemap = profile.Add<Tonemapping>(true);
                tonemap.mode.Override(TonemappingMode.ACES);
                var bloom = profile.Add<Bloom>(true);
                bloom.intensity.Override(0.35f);
                bloom.threshold.Override(1.05f);
                var color = profile.Add<ColorAdjustments>(true);
                color.postExposure.Override(0.25f);
                color.saturation.Override(12f);
                color.contrast.Override(8f);
                var vignette = profile.Add<Vignette>(true);
                vignette.intensity.Override(0.18f);

                foreach (var component in profile.components)
                {
                    component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                    AssetDatabase.AddObjectToAsset(component, profile);
                }
                AssetDatabase.SaveAssets();
            }
            // Exposition réglée pour le ciel HDRI : la neige garde son relief au lieu de "brûler" en blanc.
            if (profile.TryGet<ColorAdjustments>(out var adjust))
            {
                adjust.postExposure.Override(-0.15f);
                adjust.contrast.Override(14f);
                adjust.saturation.Override(8f);
                EditorUtility.SetDirty(adjust);
            }
            if (profile.TryGet<Bloom>(out var glow))
            {
                glow.threshold.Override(1.2f);
                EditorUtility.SetDirty(glow);
            }
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            var go = new GameObject("PostProcessVolume");
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        // ------------------------------------------------------------------ Mode Descente

        /// <summary>
        /// Mode Descente : arche d'arrivée, pièces, déroulement de la partie (menu, départ, pause, arrivée, profil)
        /// et interface (menus, HUD, écran de fin, personnalisation).
        /// </summary>
        private static void BuildDescentMode(SlopeTerrain terrain, PlayerController player, PlaceholderMaterials mats)
        {
            BuildFinishArch(terrain, mats, FinishDistance);

            var go = new GameObject("Game");
            var coins = go.AddComponent<CoinField>();
            SetRef(coins, "slope", terrain);
            var kickers = GameObject.Find("Kickers");
            if (kickers != null) SetRef(coins, "kickers", kickers.transform);
            SetRef(coins, "player", player);
            SetRef(coins, "coinMaterial", mats.Coin);
            SetRef(coins, "coinFaceMaterial", mats.CoinFace);
            SetValue(coins, "lastLineDistance", FinishDistance - 40f);

            var game = go.AddComponent<DescentGame>();
            SetRef(game, "player", player);
            SetRef(game, "slope", terrain);
            SetRef(game, "coins", coins);
            SetValue(game, "finishDistance", FinishDistance);

            var skin = player.gameObject.AddComponent<BoardSkin>();
            var ui = go.AddComponent<GameUi>();
            SetRef(ui, "game", game);
            SetRef(ui, "boardSkin", skin);
            var cameraController = Object.FindAnyObjectByType<RiderCameraController>();
            if (cameraController != null) SetRef(ui, "cameraController", cameraController);
        }

        /// <summary>Arche d'arrivée : deux mâts rouges et une banderole à damier sur toute la largeur de la piste.</summary>
        private static void BuildFinishArch(SlopeTerrain terrain, PlaceholderMaterials mats, float z)
        {
            var parent = new GameObject("FinishLine").transform;
            float half = terrain.rideableWidth * 0.5f + 3f;
            const float poleHeight = 9f;
            Vector3 left = terrain.SampleWorld(-half, z);
            Vector3 right = terrain.SampleWorld(half, z);
            foreach (var ground in new[] { left, right })
            {
                var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pole.name = "Pole";
                pole.transform.SetParent(parent, false);
                pole.transform.position = ground + Vector3.up * (poleHeight * 0.5f - 0.5f);
                pole.transform.localScale = new Vector3(0.45f, poleHeight * 0.5f, 0.45f);
                pole.GetComponent<Renderer>().sharedMaterial = mats.FinishPole;
                Object.DestroyImmediate(pole.GetComponent<Collider>());
            }

            var banner = GameObject.CreatePrimitive(PrimitiveType.Cube);
            banner.name = "Banner";
            banner.transform.SetParent(parent, false);
            banner.transform.position = new Vector3((left.x + right.x) * 0.5f, Mathf.Max(left.y, right.y) + poleHeight - 1.7f, (left.z + right.z) * 0.5f);
            banner.transform.localScale = new Vector3(Vector3.Distance(left, right), 2.2f, 0.25f);
            banner.GetComponent<Renderer>().sharedMaterial = mats.FinishBanner;
            Object.DestroyImmediate(banner.GetComponent<Collider>());
        }

        // ------------------------------------------------------------------ Utilitaires

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            asset.name = System.IO.Path.GetFileNameWithoutExtension(path);
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            // Recharge l'asset depuis le disque : la scène référencera bien le fichier, pas l'objet en mémoire.
            return AssetDatabase.LoadAssetAtPath<T>(path);
        }

        /// <summary>Vérifie, après sauvegarde, que la scène référence bien les assets de réglages.</summary>
        private static void ValidateReferences(PlayerController player, Object physics, Object controls, Object camera)
        {
            void Check(Object target, string field, Object expected)
            {
                if (target == null) return;
                var prop = new SerializedObject(target).FindProperty(field);
                if (prop == null || prop.objectReferenceValue == null || prop.objectReferenceValue != expected)
                    Debug.LogError($"[SnowRush] Référence '{field}' manquante sur {target.GetType().Name} : " +
                                   $"glissez {AssetDatabase.GetAssetPath(expected)} dans le champ correspondant.", target);
            }
            Check(player, "physicsSettings", physics);
            Check(player.GetComponent<RiderInputRouter>(), "controlSettings", controls);
            var cam = Object.FindAnyObjectByType<RiderCameraController>();
            Check(cam, "settings", camera);
        }

        /// <summary>
        /// Calcule les reflets du ciel (cubemap d'environnement) sans lightmaps : rapide, en arrière-plan.
        /// La neige brillante en dépend ; sans ce calcul, elle reflète un ciel gris par défaut.
        /// </summary>
        private static void BakeEnvironmentLighting()
        {
            string path = SnowRushProjectSetup.RenderingFolder + "/Lighting_EnvironmentOnly.lighting";
            var settings = AssetDatabase.LoadAssetAtPath<LightingSettings>(path);
            if (settings == null)
            {
                settings = new LightingSettings { name = "Lighting_EnvironmentOnly", bakedGI = false, realtimeGI = false };
                AssetDatabase.CreateAsset(settings, path);
            }
            Lightmapping.lightingSettings = settings;
            Lightmapping.bakeCompleted -= OnBakeCompleted;
            Lightmapping.bakeCompleted += OnBakeCompleted;
            if (!Lightmapping.BakeAsync())
                Debug.LogWarning("[SnowRush] Calcul de l'éclairage non lancé : Window > Rendering > Lighting > Generate Lighting.");
        }

        private static void OnBakeCompleted()
        {
            Lightmapping.bakeCompleted -= OnBakeCompleted;
            var active = SceneManager.GetActiveScene();
            if (active.path == ScenePath) EditorSceneManager.SaveScene(active);
        }

        private static Mesh SaveMesh(Mesh mesh, string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                Object.DestroyImmediate(mesh);
                return existing;
            }
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        /// <summary>Renseigne un champ [SerializeField] privé (nombre ou case à cocher) d'un composant.</summary>
        private static void SetValue(Object target, string field, float value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null || prop.propertyType != SerializedPropertyType.Float)
            {
                Debug.LogError($"[SnowRush] Champ numérique '{field}' introuvable sur {target.GetType().Name}.");
                return;
            }
            prop.floatValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetValue(Object target, string field, bool value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null || prop.propertyType != SerializedPropertyType.Boolean)
            {
                Debug.LogError($"[SnowRush] Case '{field}' introuvable sur {target.GetType().Name}.");
                return;
            }
            prop.boolValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Renseigne un champ [SerializeField] privé d'un composant.</summary>
        private static void SetRef(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null)
            {
                Debug.LogError($"[SnowRush] Champ '{field}' introuvable sur {target.GetType().Name}.");
                return;
            }
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AddSceneToBuild(string path)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (scenes.Exists(s => s.path == path)) return;
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
