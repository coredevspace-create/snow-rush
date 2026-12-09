# Architecture

## Principes

1. **La simulation est séparée du moteur.** Toute la physique de glisse (`SnowRush.Simulation`) est du C# pur,
   déterministe, à pas fixe, sans `UnityEngine`. Avantages :
   - testable automatiquement en quelques secondes (115 tests : glisse, figures et combo, progression, pistes
     générées, cartes, cycle jour/nuit, sons ; plus 18 tests de l'interface) ;
   - réglable sans toucher au code (ScriptableObject `SnowboardPhysicsSettings`, modifiable en Play Mode) ;
   - **déterministe** : base pour les rejeux, le "ghost" d'un ami, la vérification serveur des scores
     et la prédiction côté client en multijoueur (Phase 5).
2. **Données / logique / présentation séparées** : ScriptableObjects pour les réglages, simulation pour la logique,
   MonoBehaviours pour le rendu (animation, caméra, effets) qui *écoutent* des événements.
3. **Aucune fausse fonctionnalité** : ce qui n'existe pas encore n'est jamais présenté comme fonctionnel. Au plus,
   une carte ou un bouton marqué « BIENTÔT », verrouillé, qui l'annonce et l'explique ; jamais de faux achat,
   de fausse récompense ni de fausses données.

## Assemblies

| Assembly | Dossier | Rôle |
|---|---|---|
| `SnowRush.Simulation` | `Assets/SnowRush/Scripts/Simulation` | Physique de glisse, rotations aériennes, réceptions, score et combo, progression, génération des pistes, cartes, heure du soleil, sons calculés. `noEngineReferences`. |
| `SnowRush.Runtime` | `Assets/SnowRush/Scripts/Runtime` | Pont Unity : contrôles, joueur, caméra, animation, effets, niveau, mode de jeu (`Game/`), interface (`UI/`). |
| `SnowRush.Editor` | `Assets/SnowRush/Editor` | Configuration du projet, génération de la scène d'essai et des assets provisoires. |
| `SnowRush.Simulation.Tests` | `Assets/SnowRush/Tests/EditMode` | Tests NUnit de la simulation (dans Unity et via `dotnet test Tools/SimulationTests`). |
| `SnowRush.Ui.Tests` | `Assets/SnowRush/Tests/EditModeUi` | Tests de l'interface : géométrie uGUI, formats, découpage des paragraphes (dans Unity et via `dotnet test Tools/UiTests`). |

## Flux d'une frame

```
Touches / clavier
   └─ RiderInputRouter (TouchReader → RiderGestureInput, KeyboardRiderInput)  →  RiderInput
        └─ PlayerController.Update
             ├─ SnowboardPhysics.Step × N  (120 Hz fixes, UnityGroundProbe pour le sol)
             ├─ détection obstacles (OverlapCapsule)
             ├─ interpolation du rendu entre deux pas
             └─ événements : Jumped, Landed(LandingResult), Crashed, Respawned
                  ├─ RiderPoseAnimator  (posture, inclinaison, IK, spins/flips, amorti)
                  ├─ RiderEffects       (gerbes de neige, traces, nuage de réception)
                  ├─ RiderCameraController (inertie, FOV, roulis, secousses)
                  └─ DescentGame (modes Descente et Sans fin, carte choisie) → ScoreTracker (figures, combo, pièces, distance)
                       ├─ piste générée (Sans fin, Descente FORÊT / NUIT) : EndlessTrack (segments autour du rider,
                       │    pooling, arche d'arrivée) ← EndlessCourse (génération pure, profil de la carte : MapCatalog)
                       ├─ en fin de partie : PlayerProfile.ApplyRun (EXP, pièces, gemmes, records, succès) → ProfileStore
                       └─ GameUi (IGameSession) → FrontEnd : menus, HUD, pause, écran de fin

DayNightCycle (heure du téléphone, réglage, nuit imposée par la carte) → lumière, ciel, brouillard, post-traitement
   └─ Floodlights (LateUpdate) : allume les projecteurs la nuit, transmet les 16 mâts proches au shader de la neige
```

## Modèle de glisse (résumé)

- **Sol** : gravité projetée sur la pente ; frottement de la neige ∝ charge normale ; traînée ∝ v² ;
  plafond de vitesse doux (piloté par le mode de jeu) ; poussée automatique sous une vitesse de croisière.
- **Direction** : la consigne fixe une vitesse de rotation cible, atteinte avec inertie (`SteerResponse`) ;
  on tourne plus large à haute vitesse ; cap limité autour de l'axe de la pente, réalignement doux sans commande.
- **Carre** : la vitesse latérale est absorbée et majoritairement redirigée vers l'avant (carving).
  Virage serré : adhérence réduite → dérapage, perte de vitesse, gerbe de neige.
- **Décollage** : naturel quand la surface s'éloigne (bord de tremplin, bosse), ou ollie (swipe), avec
  tampon de saut et "coyote time" pour popper au bord d'un tremplin.
- **Vol** : balistique, spins/flips avec inertie et assistance de fin de rotation, grabs.
- **Réception** : écarts de spin (au demi-tour près) et de flip (au tour près), grab, vitesse d'impact
  → `Perfect` (bonus de vitesse) / `Good` / `Sloppy` (perte de vitesse, combo perdu) / `Crash`.
- **Surfaces** : damée, poudreuse (plus lente, plus de gerbes), glace (moins d'adhérence) — composant `SnowSurface`.

## Correspondance avec les managers prévus

| Manager demandé | État | Implémentation |
|---|---|---|
| PlayerController | ✅ Phase 1 | `Runtime/Player/PlayerController.cs` |
| SnowboardPhysics | ✅ Phase 1 | `Simulation/SnowboardPhysics.cs` (+ config, réception, rotations) |
| CameraController | ✅ Phase 1 | `Runtime/Camera/RiderCameraController.cs` |
| TrickSystem, ComboSystem, ScoreManager | ✅ première version | `Simulation/TrickScoring.cs` (`ScoreTracker` : nom des figures, points, combo x1 → x10, pièces ; C# pur, testé) |
| ProceduralTrackGenerator, ObstacleManager | ✅ Sans fin et cartes générées | `Simulation/EndlessCourse.cs` (fonction de hauteur continue, segments de 50 m, difficulté, obstacles, tremplins, pièces, mâts d'éclairage, arrivée facultative ; C# pur, testé) ; `Runtime/Level/EndlessTrack.cs` (segments recyclés autour du rider, pooling des sapins, rochers, tremplins et mâts, relief lointain, arche d'arrivée) |
| CollectibleManager | ✅ | `Runtime/Game/CoinField.cs` : pièces de la piste fixe (Descente) ou ajoutées et retirées par segment (Sans fin), objets réutilisés |
| GameModeManager, MapManager | 🟡 Descente et Sans fin, 3 cartes | `Runtime/Game/DescentGame.cs` (mode et carte choisis, départ, arrivée ou vies, records) ; `Simulation/MapCatalog.cs` (ALPES, FORÊT, NUIT ; GRAND SOMMET « BIENTÔT » ; profil de piste de chaque carte ; testé) ; `PlayerController.SetSpeedCap` pour la vitesse croissante |
| CurrencyManager, ProgressionManager | 🟡 sur l'appareil | `Simulation/Progression.cs` : `PlayerProfile` (pièces, gemmes, EXP/niveaux, records par carte, succès, réglages), `Levels`, `Achievements` ; C# pur, testé |
| MissionManager | ⏳ Phase 3 | — |
| InventoryManager, ShopManager, CharacterCustomization | 🟡 planches | `BoardCatalog` (11 planches, achat avec la monnaie du jeu), `CustomizeScreen`, `Runtime/Player/BoardSkin.cs` + `BoardMesh.cs` (planche 3D et son design) ; autres catégories ⏳, achats réels ⏳ Phase 6 |
| DayNightSystem | ✅ première version | `Simulation/DayCycle.cs` (hauteur du soleil selon la date et l'heure locales ; testé) ; `Runtime/Level/DayNightCycle.cs` (lumière, ciel `SkyDayNight.shader`, brouillard, post-traitement ; Auto / Jour / Nuit, nuit imposée par la carte) ; projecteurs : `Floodlights`, `FloodlightMast`, `FloodlightMeshes`, shaders `SnowSparkleOverlay` (flaques), `LightCone`, `LampGlow` |
| AudioManager | 🟡 sons provisoires | `Simulation/SoundSynth.cs` (sons calculés par code : bruits filtrés, boucles sans raccord par FFT, notes ; testé) ; `Runtime/Audio/GameAudio.cs` (calcul en tâche de fond, boucles glisse / carre / vent selon `Speed`, `CarveIntensity`, `Surface` et le vol, sons brefs sur les événements du rider et de la partie (dont un souffle par demi-tour en l'air), clics de l'interface, sons des écrans demandés par `UiCanvas.PlaySound` : récompense, coffre, montée de niveau, record, « presque ! », compteur qui défile, passage d'écran, nouveau niveau du Sans fin ; pause) ; volume dans les paramètres |
| SaveManager | 🟡 local | `Runtime/Game/ProfileStore.cs` : profil en JSON dans PlayerPrefs (reprend l'ancien record) ; cloud ⏳ Phase 5 |
| MultiplayerManager | ⏳ Phase 5 | Simulation déterministe déjà compatible |
| AdvertisementManager, PremiumManager | ⏳ Phase 6 | — |
| UIManager | 🟡 première version | `Runtime/UI/` (voir [Interface](#interface)) ; HUD de réglage `RiderDebugHud` (F1) |

## Interface

- `GameUi` (MonoBehaviour de la scène) relie l'interface à la partie (`DescentGame`), au profil, à la caméra des
  menus (`RiderCameraController.Showcase` : le rider de face derrière les menus) et à la planche du rider ; il
  implémente `IGameSession`, la seule chose que les écrans voient du jeu.
- `FrontEnd` choisit l'écran selon la phase et la page : `MenuScreens` (menu principal, modes, cartes, records,
  succès, paramètres, crédits), `CustomizeScreen`, `ShopScreen`, `RewardsScreen` (cadeaux), `MissionsScreen`,
  `RoadScreen`, `CollectionScreen`, `HudScreen` (HUD, compte à rebours, pause), `ResultsScreen` ; plus le plein écran
  des récompenses (`RewardOverlay`), les fenêtres « bientôt », les messages et le rideau de passage d'un écran à
  l'autre (`ScreenWipe` : la page change quand il couvre l'écran). Widgets communs et couleurs : `UiKit`, `UiTheme` ; nombres, distances
  et temps à la française : `UiFormat` ; paragraphes : `UiTextWrap`. Les deux derniers gardent leurs textes en cache
  (l'interface est redessinée à chaque image : une valeur qui ne change pas ne recrée rien pour le ramasse-miettes).
- Logique et affichage sont séparés : la logique (partie, profil, achats, score) est dans `DescentGame` et la
  Simulation, exposée aux écrans par `IGameSession` ; les écrans ne font que décrire l'image et lire leurs boutons.
- Les écrans dessinent en mode immédiat sur `UiCanvas` (repère 1080 px de haut, zone sûre de l'écran, boutons
  multi-touch qui gardent leur doigt). Rendu (réglage « Ui Renderer » de `GameUi`, modifiable en jeu) :
  - **uGUI** (par défaut) : `UguiCanvas` crée un Canvas « Screen Space - Overlay » ; `UiMeshBuilder` (code pur)
    transforme les ordres de dessin en maillages : rectangles arrondis en vrais polygones avec un liseré d'un pixel
    qui adoucit les bords, lettres prises dans l'atlas des polices dynamiques à la taille exacte en pixels et calées
    sur les pixels, éléments regroupés par texture tant que l'ordre visible est gardé (≈ 10 à 40 appels de dessin
    par écran au lieu d'un par élément). Une couche n'est renvoyée au Canvas que si son contenu a changé
    (empreinte), donc un menu immobile ne coûte presque rien. Pas d'OnGUI.
  - **IMGUI** (secours) : `ImguiCanvas`, l'ancien rendu, dessiné depuis `ImguiHost.OnGUI`.
  Les deux lisent les doigts de la même façon (`UnityUiCanvas`) et déclarent les zones des boutons à
  `UiTouchBlocker` pour qu'un appui sur un bouton ne dirige pas le rider.
- Les écrans ne dépendent ni de la scène ni de la plateforme : on les prévisualise hors de Unity avec un canvas
  d'enregistrement et des données d'exemple ; `UiMeshBuilder` étant du code pur, la géométrie exacte du rendu uGUI
  se vérifie aussi hors de Unity.
- Images : `Resources/UI` (police Barlow Condensed, icônes Material Icons, logo, pinceaux, cartes, designs des
  planches), générées par `Tools/UiArt/make_ui_art.py` ; réglages d'import : `Editor/UiTextureImporter.cs`.

## Performances mobiles

- 60 images/s visées et écran toujours allumé (`GameBootstrap`) ; trois niveaux de qualité (`GraphicsQuality` :
  profil URP, post-traitement, densité des particules), MOYENNE par défaut sur téléphone, BASSE s'il a peu de mémoire.
- Rien n'est créé pendant la course : piste générée par segments recyclés (tableaux de sommets réutilisés), sapins,
  rochers, tremplins, mâts, balises et pièces en réserve ; pièces lointaines non dessinées (LOD) et non animées au-delà de
  90 m (`CoinField`).
- Interface : une couche n'est renvoyée au Canvas que si elle a changé ; textes formatés (`UiFormat` : nombres,
  `Join`, `Concat`, `Upper`, caches à deux cases par ensemble), paragraphes (`UiTextWrap`) et chemins des icônes gardés
  en cache : aucune allocation par image dans les menus, quelques dizaines d'octets en course (chrono, distance qui
  changent), mesuré écran par écran (à revoir dans le Profiler, colonne GC Alloc). Pas de fonction anonyme qui garde
  des paramètres dans une méthode appelée à chaque image : son objet serait créé à chaque appel.
- Lumière : cycle jour/nuit recalculé toutes les 20 s (et seulement s'il a changé) ; projecteurs sans lumière temps
  réel (les 16 mâts les plus proches sont transmis au shader de la neige).
- Sons calculés une seule fois, en tâche de fond, au lancement (`GameAudio`).
