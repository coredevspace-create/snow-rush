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
3. **Aucune fausse fonctionnalité** : ce qui n'existe pas encore n'a ni bouton ni écran.

## Assemblies

| Assembly | Dossier | Rôle |
|---|---|---|
| `SnowRush.Simulation` | `Assets/SnowRush/Scripts/Simulation` | Physique de glisse, rotations aériennes, évaluation des réceptions. `noEngineReferences`. |
| `SnowRush.Runtime` | `Assets/SnowRush/Scripts/Runtime` | Pont Unity : contrôles, joueur, caméra, animation, effets, niveau, mode de jeu (`Game/`). |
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
                  └─ DescentGame (mode Descente) → ScoreTracker (figures, combo, pièces) → GameHud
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
| ProceduralTrackGenerator, ObstacleManager | ⏳ Phase 2 | `SlopeTerrain` sert de base pour la fonction de hauteur |
| CollectibleManager | 🟡 piste d'essai | `Runtime/Game/CoinField.cs` : pièces placées sur la piste fixe ; à brancher sur les segments générés |
| GameModeManager, MapManager | 🟡 mode Descente / ⏳ Phase 4 | `Runtime/Game/DescentGame.cs` (titre, départ, arrivée, record) ; `PlayerController.SetSpeedCap` pour la difficulté progressive |
| CurrencyManager, ProgressionManager, MissionManager | ⏳ Phase 3 | — |
| InventoryManager, ShopManager, CharacterCustomization | ⏳ Phase 3 | `RiderRig` / `RiderAppearance` sont les points d'attache |
| DayNightSystem | ⏳ Phase 4 | — |
| AudioManager | ⏳ | Les événements et `CarveIntensity`/`Surface` piloteront les sons de glisse |
| SaveManager | ⏳ Phase 3 | — |
| MultiplayerManager | ⏳ Phase 5 | Simulation déterministe déjà compatible |
| AdvertisementManager, PremiumManager | ⏳ Phase 6 | — |
| UIManager | 🟡 provisoire | `Runtime/Game/GameHud.cs` (IMGUI, marqué « version de test ») ; HUD de réglage `RiderDebugHud` (F1) |
