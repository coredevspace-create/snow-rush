# SNOW RUSH

Jeu mobile de snowboard arcade en 3D (Android / iOS) — Unity 6 LTS, URP, C#.

> **État actuel : Phase 1 — Fondations (glisse, virages, sauts, réceptions, caméra).**
> Le rider (modèle 3D texturé et riggé, voir [Art/Rider](Assets/SnowRush/Art/Rider/README.md)), le ciel, la neige,
> les rochers et les montagnes sont en première version réelle ; les tremplins, la planche et l'interface restent
> **provisoires** (formes simples), destinés à régler la sensation de jeu.

## Démarrer

1. Installer **Unity 6.6 (6000.6.12f1)** via Unity Hub (passage à la prochaine LTS avant publication), avec les modules *Android Build Support* et/ou *iOS Build Support*.
2. Unity Hub → *Add project from disk* → sélectionner ce dossier.
   Si votre version de Unity 6 diffère de celle indiquée dans `ProjectSettings/ProjectVersion.txt`, acceptez la mise à jour.
3. Une fois le projet ouvert : menu **Snow Rush → Setup → Tout configurer (projet + scène d'essai)**.
   - configure le projet pour le mobile (paysage, IL2CPP/ARM64, espace linéaire) ;
   - crée le pipeline URP avec trois profils de qualité (Low / Medium / High) ;
   - active le nouvel Input System si nécessaire (Unity demande alors un **redémarrage** : acceptez) ;
   - génère la scène `Assets/SnowRush/Scenes/Phase1_Playground.unity`.
4. Appuyer sur **Play**.
5. Le rider (`Assets/SnowRush/Art/Rider`) est installé automatiquement par la génération de la scène.
   *(Optionnel)* Pour essayer un autre personnage (ex. Mixamo) : le déposer dans `Assets/SnowRush/Art/Characters`
   puis régénérer la scène — voir [Art/Characters/README.md](Assets/SnowRush/Art/Characters/README.md).

### Contrôles

| Action | Téléphone | Éditeur (souris) | Clavier |
|---|---|---|---|
| Diriger | Glisser le doigt à gauche / droite (joystick flottant, sans bouton) | Clic maintenu + glisser | ← → ou Q/A, D |
| Virage serré (dérapage) | Glisser jusqu'au bout de la course | idem | Maj + direction |
| Sauter | Swipe rapide vers le haut | Glisser vite vers le haut | Espace |
| Spin | En l'air : glisser à gauche / droite | idem | ← → |
| Backflip / frontflip | En l'air : glisser vers le haut / le bas | idem | ↑ ↓ (Z/W, S) |
| Grab | En l'air : poser un nouveau doigt et le maintenir immobile | — | J ou E |
| Afficher / masquer l'écran de debug | Tap à 3 doigts | — | F1 |

Relâcher une rotation près d'un demi-tour (spin) ou d'un tour complet (flip) : l'assistance termine la rotation.
Un grab maintenu à la réception ou une rotation inachevée donne une réception ratée ou une chute.

## Tests

La physique de glisse est un module C# pur (sans dépendance à Unity), testé de deux façons :

- dans Unity : *Window → General → Test Runner → EditMode* ;
- sans Unity (CI, ligne de commande) : `dotnet test Tools/SimulationTests`.

Vérification rapide de compilation des scripts runtime sans Unity : `dotnet build Tools/RuntimeCompileCheck`
(contre les assemblies de référence UnityEngine 2021.3 ; ne couvre ni URP, ni l'Input System, ni les scripts Editor).

## Documentation

- [Architecture](docs/ARCHITECTURE.md) — organisation du code, flux de données, correspondance avec les managers prévus.
- [Choix techniques](docs/TECH_CHOICES.md) — moteur, rendu, réseau, paiements, publicités, et ce qui devra être fourni.
- [Feuille de route](docs/ROADMAP.md) — phases, avancement, prochaines étapes.
- [Pipeline graphique](docs/ART_PIPELINE.md) — ciel HDRI, terrain, sapins, rochers, personnage ; ressources CC0 et budget mobile.
