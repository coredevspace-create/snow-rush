using System.Collections.Generic;
using SnowRush.Audio;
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
    /// rochers, montagnes en arrière-plan, le rider, la caméra de poursuite et l'éclairage (mode Descente),
    /// et la piste du mode Sans fin, construite en jeu autour du rider, loin de la Descente (x = 7 000 m).
    /// La scène peut être régénérée à tout moment.
    /// </summary>
    public static class PlaygroundSceneBuilder
    {
        public const string ScenePath = SnowRushProjectSetup.Root + "/Scenes/Phase1_Playground.unity";
        private const string SettingsFolder = SnowRushProjectSetup.Root + "/Settings/Gameplay";
        private const string MeshFolder = SnowRushProjectSetup.Root + "/Art/Placeholder/Meshes";
        /// <summary>Ligne d'arrivée du mode Descente (m depuis le haut de la piste) : après le dernier tremplin.</summary>
        private const float FinishDistance = 1240f;
        /// <summary>
        /// Origine de la piste Sans fin : assez loin de la Descente pour que les deux décors ne se voient jamais
        /// (brouillard opaque à 3,4 km, relief de la Descente jusqu'à x = ±2,2 km, relief Sans fin à ±3 km de son axe).
        /// </summary>
        private static readonly Vector3 EndlessOrigin = new Vector3(7000f, 0f, 0f);

        [MenuItem("Snow Rush/Setup/2. Générer la scène d'essai (Phase 1)", priority = 2)]
        public static void BuildPlayground()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorFolders.Ensure(SnowRushProjectSetup.Root + "/Scenes");
            EditorFolders.Ensure(SettingsFolder);
            EditorFolders.Ensure(MeshFolder);

            // Profils URP (ombres, qualité) toujours alignés sur le code, même sans relancer l'étape 1.
            SnowRushProjectSetup.ConfigureRendering();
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
            var rootsBeforeLevel = new HashSet<GameObject>(scene.GetRootGameObjects());
            var terrain = BuildTerrain(art.Snow != null ? art.Snow : mats.Snow);
            var sparkle = EffectMaterials.SnowSparkle();
            if (sparkle != null) terrain.gameObject.AddComponent<SnowSparkle>().Overlay = sparkle;
            var kickerZones = BuildKickers(terrain, art.SnowPacked != null ? art.SnowPacked : mats.SnowPacked, sparkle);
            // Projecteurs : emplacements choisis d'abord, pour tenir les sapins et les rochers à l'écart des mâts.
            var mastSpots = FloodlightBuilder.DescenteSpots(terrain, FinishDistance);
            var firs = RealisticEnvironment.FirTrees(art, mats);
            BuildTrees(terrain, firs.meshes, firs.materials, rnd, kickerZones, mastSpots);
            BuildRocks(terrain, art, mats, rnd, kickerZones, mastSpots);
            TrackDecor.Build(terrain, FinishDistance, rnd);
            var floodlights = FloodlightBuilder.CreateKit();
            FloodlightBuilder.BuildDescente(terrain, floodlights, mastSpots);
            if (art.SnowLayer != null) RealisticEnvironment.BuildBackdropTerrain(terrain, art, firs.prefabs, 7);
            else BuildBackdrop(terrain, mats);
            var descenteDecor = DescenteDecorRoots(scene, rootsBeforeLevel);

            var player = BuildPlayer(terrain, mats, physicsSettings, controlSettings);
            var character = RiderCharacterTools.FindCharacterModel();
            if (character != null)
            {
                RiderCharacterTools.Attach(player.GetComponentInChildren<RiderRig>(), character);
                Debug.Log("[SnowRush] Personnage humanoïde utilisé : " + AssetDatabase.GetAssetPath(character));
            }
            var cam = BuildCamera(player, cameraSettings, mats);
            var post = PostProcessLooks.Build(PostProcessLooks.Day, PostProcessLooks.Night);
            var dayNight = BuildDayNight(sun, art, mats, post);
            FloodlightBuilder.BuildManager(dayNight, floodlights);
            var game = BuildDescentMode(terrain, player, mats, descenteDecor);
            BuildEndlessMode(game, player, art, mats, sparkle, firs.meshes, firs.materials, descenteDecor, floodlights);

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
            Debug.Log("[SnowRush] Scène de jeu générée (modes Descente et Sans fin) : " + ScenePath + ". Appuyez sur Play, puis JOUER dans le menu " +
                      "(le mode se change en touchant la carte du mode sur l'accueil). " +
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

        /// <summary>
        /// Place des tremplins de tailles croissantes ; renvoie leurs zones (z) pour éviter d'y mettre des obstacles.
        /// Passe de neige (scintillement, flaques des projecteurs la nuit) comme sur la piste.
        /// </summary>
        private static List<Vector2> BuildKickers(SlopeTerrain terrain, Material packedSnow, Material sparkle)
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
                if (sparkle != null) go.AddComponent<SnowSparkle>().Overlay = sparkle;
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

        private static void BuildTrees(SlopeTerrain terrain, Mesh[] treeMeshes, Material[] materials, System.Random rnd,
                                       List<Vector2> kickerZones, List<FloodlightBuilder.Spot> masts)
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
                if (FloodlightBuilder.NearMast(masts, x, z, FloodlightBuilder.TreeClearance)) continue;
                PlaceTree(parent, terrain, treeMeshes[rnd.Next(treeMeshes.Length)], materials, x, z, Mathf.Lerp(7f, 15f, (float)rnd.NextDouble()), rnd);
            }

            // Lisière : des sapins serrés juste derrière les filets et les banderoles, qui encadrent la piste.
            for (int i = 0; i < 110; i++)
            {
                float side = rnd.NextDouble() < 0.5 ? -1f : 1f;
                float x = side * Mathf.Lerp(rideHalf + 6.5f, rideHalf + 14f, (float)rnd.NextDouble());
                float z = (float)rnd.NextDouble() * (terrain.length - 30f) + 15f;
                if (FloodlightBuilder.NearMast(masts, x, z, FloodlightBuilder.TreeClearance)) continue;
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

        private static void BuildRocks(SlopeTerrain terrain, RealisticArt art, PlaceholderMaterials mats, System.Random rnd,
                                       List<Vector2> kickerZones, List<FloodlightBuilder.Spot> masts)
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
                if (FloodlightBuilder.NearMast(masts, x, z, FloodlightBuilder.RockClearance)) continue;
                RealisticEnvironment.Rock(art, rnd, parent, terrain.SampleWorld(x, z), Mathf.Lerp(1.4f, 3f, (float)rnd.NextDouble()), obstacle: true);
            }
            for (int i = 0; i < 60; i++)
            {
                float side = rnd.NextDouble() < 0.5 ? -1f : 1f;
                float x = side * Mathf.Lerp(rideHalf + 6f, half - 3f, (float)rnd.NextDouble());
                float z = Mathf.Lerp(30f, terrain.length - 20f, (float)rnd.NextDouble());
                if (FloodlightBuilder.NearMast(masts, x, z, FloodlightBuilder.RockClearance + 3f)) continue;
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
            // Traces : shader « Board Trail » (assombrit la neige) ; ancien matériau si le shader ne compile pas.
            SetRef(fx, "trackMaterial", EffectMaterials.BoardTrail() ?? mats.Track);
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

        // ------------------------------------------------------------------ Mode Descente

        /// <summary>
        /// Mode Descente : arche d'arrivée, pièces, déroulement de la partie (menu, départ, pause, arrivée, profil),
        /// interface (menus, HUD, écran de fin, personnalisation) et sons (calculés par code au lancement).
        /// </summary>
        private static DescentGame BuildDescentMode(SlopeTerrain terrain, PlayerController player, PlaceholderMaterials mats,
                                                    List<GameObject> descenteDecor)
        {
            descenteDecor.Add(BuildFinishArch(terrain, mats, FinishDistance));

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
            var outfit = player.gameObject.AddComponent<RiderOutfit>();
            var ui = go.AddComponent<GameUi>();
            SetRef(ui, "game", game);
            SetRef(ui, "boardSkin", skin);
            SetRef(ui, "riderOutfit", outfit);
            var cameraController = Object.FindAnyObjectByType<RiderCameraController>();
            if (cameraController != null) SetRef(ui, "cameraController", cameraController);

            // Sons : glisse, carre, vent, saut, réception, chute, pièces, figures, compte à rebours, boutons.
            var audio = new GameObject("GameAudio").AddComponent<GameAudio>();
            SetRef(audio, "game", game);
            return game;
        }

        /// <summary>
        /// Cycle jour/nuit (réglage Jour / nuit des paramètres) : ciel jour/nuit étoilé, lumière du soleil puis de la
        /// lune, brouillard, post-traitement de nuit, particules assombries.
        /// </summary>
        private static DayNightCycle BuildDayNight(Light sun, RealisticArt art, PlaceholderMaterials mats, QualityVolumes post)
        {
            var cycle = new GameObject("DayNight").AddComponent<DayNightCycle>();
            SetRef(cycle, "sun", sun);
            SetRef(cycle, "postProcess", post);
            var sky = EffectMaterials.DayNightSky(art.Sky);
            if (sky != null)
            {
                // Le jour (_Night = 0) est identique au ciel HDRI : reflets de l'environnement calculés avec ce ciel.
                RenderSettings.skybox = sky;
                SetRef(cycle, "sky", sky);
            }
            if (mats.Particle != null) SetRefs(cycle, "unlitEffects", new[] { mats.Particle });
            return cycle;
        }

        /// <summary>
        /// Objets de décor de la Descente des Alpes créés depuis <paramref name="before"/> (sapins, rochers, décor de piste,
        /// projecteurs, relief) : le jeu les cache pendant les parties sur la piste générée (Sans fin, Descente des cartes
        /// FORÊT et NUIT). La piste et les tremplins restent : ils recalculent leur maillage à chaque réactivation.
        /// </summary>
        private static List<GameObject> DescenteDecorRoots(Scene scene, HashSet<GameObject> before)
        {
            var roots = new List<GameObject>();
            foreach (var root in scene.GetRootGameObjects())
            {
                if (before.Contains(root)) continue;
                if (root.GetComponentInChildren<SlopeTerrain>(true) != null || root.GetComponentInChildren<KickerRamp>(true) != null) continue;
                roots.Add(root);
            }
            return roots;
        }

        // ------------------------------------------------------------------ Piste générée (Sans fin, cartes FORÊT et NUIT)

        /// <summary>
        /// Piste générée (<see cref="EndlessTrack"/>) : mode Sans fin de toutes les cartes et Descente des cartes FORÊT et
        /// NUIT (<see cref="SnowRush.Simulation.MapCatalog"/> : le jeu y règle le profil de la carte). Mêmes matériaux de
        /// neige, sapins, rochers et arche d'arrivée que la Descente des Alpes, pièces à part (ajoutées et retirées avec les
        /// segments). Reliée à la partie (<see cref="DescentGame"/>).
        /// </summary>
        private static void BuildEndlessMode(DescentGame game, PlayerController player, RealisticArt art, PlaceholderMaterials mats,
                                             Material sparkle, Mesh[] treeMeshes, Material[] treeMaterials, List<GameObject> descenteDecor,
                                             FloodlightBuilder.Kit floodlights)
        {
            var go = new GameObject("EndlessTrack");
            go.transform.position = EndlessOrigin;
            var track = go.AddComponent<EndlessTrack>();
            var snow = art.Snow != null ? art.Snow : mats.Snow;
            SetRef(track, "snowMaterial", snow);
            SetRef(track, "backdropMaterial", snow);
            if (sparkle != null) SetRef(track, "sparkleOverlay", sparkle);
            SetRef(track, "kickerMaterial", art.SnowPacked != null ? art.SnowPacked : mats.SnowPacked);
            SetRefs(track, "treeMeshes", treeMeshes);
            SetRefs(track, "treeMaterials", treeMaterials);

            // Rochers Poly Haven si présents, sinon sphères écrasées (comme les rochers provisoires de la Descente).
            var rockMeshes = new List<Object>();
            var rockMaterials = new List<Object>();
            if (art.Rock07Mesh != null && art.Rock07 != null) { rockMeshes.Add(art.Rock07Mesh); rockMaterials.Add(art.Rock07); }
            if (art.Rock09Mesh != null && art.Rock09 != null) { rockMeshes.Add(art.Rock09Mesh); rockMaterials.Add(art.Rock09); }
            if (rockMeshes.Count == 0)
            {
                var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                rockMeshes.Add(sphere.GetComponent<MeshFilter>().sharedMesh);
                rockMaterials.Add(mats.Rock);
                Object.DestroyImmediate(sphere);
            }
            SetRefs(track, "rockMeshes", rockMeshes);
            SetRefs(track, "rockMaterials", rockMaterials);
            // Mâts d'éclairage : un modèle inactif, copié par paires le long de la piste.
            SetRef(track, "floodlightTemplate", FloodlightBuilder.Template(go.transform, floodlights));
            // Arche d'arrivée des Descentes FORÊT et NUIT : mêmes matériaux que celle des Alpes.
            SetRef(track, "finishPoleMaterial", mats.FinishPole);
            SetRef(track, "finishBannerMaterial", mats.FinishBanner);
            // Balises orange et noires du bord de piste : les mêmes que sur la piste des Alpes.
            SetRef(track, "markerMaterial", TrackDecor.MarkerMaterial());

            // Pièces : un champ à part, enfant de la piste (caché avec elle en mode Descente).
            var coinsGo = new GameObject("Coins");
            coinsGo.transform.SetParent(go.transform, false);
            var coins = coinsGo.AddComponent<CoinField>();
            SetRef(coins, "player", player);
            SetRef(coins, "coinMaterial", mats.Coin);
            SetRef(coins, "coinFaceMaterial", mats.CoinFace);
            SetRef(track, "coins", coins);

            SetRef(game, "endless", track);
            SetRefs(game, "descenteObjects", descenteDecor);
        }

        /// <summary>Arche d'arrivée : deux mâts rouges et une banderole à damier sur toute la largeur de la piste.</summary>
        private static GameObject BuildFinishArch(SlopeTerrain terrain, PlaceholderMaterials mats, float z)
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
            return parent.gameObject;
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

        /// <summary>Renseigne un champ tableau [SerializeField] (références) d'un composant.</summary>
        private static void SetRefs<T>(Object target, string field, IList<T> values) where T : Object
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null || !prop.isArray)
            {
                Debug.LogError($"[SnowRush] Tableau '{field}' introuvable sur {target.GetType().Name}.");
                return;
            }
            prop.arraySize = values != null ? values.Count : 0;
            for (int i = 0; i < prop.arraySize; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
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
