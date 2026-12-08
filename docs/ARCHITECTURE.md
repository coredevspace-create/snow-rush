# Architecture

## Principes

1. **La simulation est séparée du moteur.** Toute la physique de glisse (`SnowRush.Simulation`) est du C# pur,
   déterministe, à pas fixe, sans `UnityEngine`. Avantages :
   - testable automatiquement en quelques millisecondes (22 tests de comportement) ;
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
| `SnowRush.Simulation` | `Assets/SnowRush/Scripts/Simulation` | Physique de glisse, rotations aériennes, évaluation des réceptions. `noEngineReferences`. |
| `SnowRush.Runtime` | `Assets/SnowRush/Scripts/Runtime` | Pont Unity : contrôles, joueur, caméra, animation, effets, niveau, mode de jeu (`Game/`), interface (`UI/`). |
| `SnowRush.Editor` | `Assets/SnowRush/Editor` | Configuration du projet, génération de la scène d'essai et des assets provisoires. |
| `SnowRush.Simulation.Tests` | `Assets/SnowRush/Tests/EditMode` | Tests NUnit (exécutables dans Unity et via `dotnet test`). |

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
                  └─ DescentGame (modes Descente et Sans fin) → ScoreTracker (figures, combo, pièces, distance)
                       ├─ Sans fin : EndlessTrack (segments autour du rider, pooling) ← EndlessCourse (génération pure)
                       ├─ en fin de partie : PlayerProfile.ApplyRun (EXP, pièces, gemmes, records, succès) → ProfileStore
                       └─ GameUi (IGameSession) → FrontEnd : menus, HUD, pause, écran de fin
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
| ProceduralTrackGenerator, ObstacleManager | ✅ mode Sans fin | `Simulation/EndlessCourse.cs` (fonction de hauteur continue, segments de 50 m, difficulté, obstacles, tremplins, pièces ; C# pur, testé) ; `Runtime/Level/EndlessTrack.cs` (segments recyclés autour du rider, pooling des sapins, rochers et tremplins, relief lointain) |
| CollectibleManager | ✅ | `Runtime/Game/CoinField.cs` : pièces de la piste fixe (Descente) ou ajoutées et retirées par segment (Sans fin), objets réutilisés |
| GameModeManager, MapManager | 🟡 Descente et Sans fin / ⏳ cartes | `Runtime/Game/DescentGame.cs` (mode choisi, départ, arrivée ou vies, records) ; `PlayerController.SetSpeedCap` pour la vitesse croissante du Sans fin |
| CurrencyManager, ProgressionManager | 🟡 sur l'appareil | `Simulation/Progression.cs` : `PlayerProfile` (pièces, gemmes, EXP/niveaux, records, succès, réglages), `Levels`, `Achievements` ; C# pur, testé |
| MissionManager | ⏳ Phase 3 | — |
| InventoryManager, ShopManager, CharacterCustomization | 🟡 planches | `BoardCatalog` (11 planches, achat avec la monnaie du jeu), `CustomizeScreen`, `Runtime/Player/BoardSkin.cs` + `BoardMesh.cs` (planche 3D et son design) ; autres catégories ⏳, achats réels ⏳ Phase 6 |
| DayNightSystem | ⏳ Phase 4 | — |
| AudioManager | ⏳ | Les événements et `CarveIntensity`/`Surface` piloteront les sons de glisse |
| SaveManager | 🟡 local | `Runtime/Game/ProfileStore.cs` : profil en JSON dans PlayerPrefs (reprend l'ancien record) ; cloud ⏳ Phase 5 |
| MultiplayerManager | ⏳ Phase 5 | Simulation déterministe déjà compatible |
| AdvertisementManager, PremiumManager | ⏳ Phase 6 | — |
| UIManager | 🟡 première version | `Runtime/UI/` (voir [Interface](#interface)) ; HUD de réglage `RiderDebugHud` (F1) |

## Interface

- `GameUi` (MonoBehaviour de la scène) relie l'interface à la partie (`DescentGame`), au profil, à la caméra des
  menus (`RiderCameraController.Showcase` : le rider de face derrière les menus) et à la planche du rider ; il
  implémente `IGameSession`, la seule chose que les écrans voient du jeu.
- `FrontEnd` choisit l'écran selon la phase et la page : `MenuScreens` (menu principal, modes, cartes, records,
  succès, paramètres, crédits), `CustomizeScreen`, `HudScreen` (HUD, compte à rebours, pause), `ResultsScreen` ;
  plus les fenêtres « bientôt » et les messages. Widgets communs et couleurs : `UiKit`, `UiTheme`, `UiFormat`.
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
