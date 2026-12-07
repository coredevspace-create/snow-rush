# Feuille de route

## Phase 1 — Fondations ✅ (première version, à valider en main)

- [x] Projet Unity 6 + URP + Input System, configuration mobile automatisée
- [x] Architecture modulaire (simulation pure / runtime / éditeur / tests)
- [x] Personnage provisoire articulé (IK jambes et bras), animation procédurale
- [x] Caméra de poursuite avec inertie, FOV dynamique, roulis, comportement en vol, secousses
- [x] Déplacement libre sur toute la largeur (pas de voies), inertie, prise de vitesse dans les pentes
- [x] Virages progressifs et serrés (dérapage avec perte de vitesse)
- [x] Sauts : ollie (swipe), décollage naturel des tremplins, pop au bord, durée de vol cohérente
- [x] Rotations en l'air (spins, flips) et grabs, assistance de fin de rotation
- [x] Réceptions Perfect / Good / Sloppy / Crash, retour switch
- [x] Gerbes de neige, traces de planche, chute de neige ambiante
- [x] Scène d'essai : pente de 1,4 km, 10 tremplins, sapins et rochers, montagnes
- [x] 22 tests automatisés de comportement
- [x] Passe « réalisme » : ciel HDRI et soleil alignés, montagnes (terrain), sapins en cartes de branches,
      neige et rochers PBR (Poly Haven, CC0), caméra plus basse avec trépidation de vitesse,
      prise en charge d'un personnage humanoïde piloté par la pose procédurale
- [x] Rider v2 : modèle Meshy (CC BY 4.0) texturé depuis l'image de référence, squelette humanoïde et poids
      (`Tools/ArtGen/build_rider_from_meshy.py`) — à valider en jeu (pose sur la planche, déformations)

**À faire par vous :** ouvrir le projet, jouer la scène d'essai sur téléphone (Unity Remote ou build),
et donner un retour sur la sensation (vitesse, réactivité, inclinaison, caméra). Tous les réglages sont dans
`Assets/SnowRush/Settings/Gameplay/*.asset` et modifiables en Play Mode.

## Phase 2 — Premier jeu jouable (en cours)

**Première version jouable : mode « Descente »** sur la piste d'essai (à valider en main) :

- [x] Boucle de partie : écran titre, compte à rebours, départ, ligne d'arrivée, résultats, rejouer
      (`Scripts/Runtime/Game/DescentGame.cs`)
- [x] Figures nommées (« 540 Indy », « Switch Backflip »…), points, qualité de réception, combo x1 → x10
      avec délai au sol (`Scripts/Simulation/TrickScoring.cs`, testé : `TrickScoringTests`)
- [x] Pièces (lignes au sol, rampes et trajectoires des tremplins), jamais dans un obstacle (`CoinField.cs`)
- [x] Bonus de temps, record de score et meilleur temps enregistrés sur l'appareil
- [x] HUD de jeu et écran d'arrivée **provisoires** (IMGUI, `GameHud.cs`), arche d'arrivée provisoire
- [x] Rider plus vivant : position basse à haute vitesse, angulation et main dans la neige en carving, absorption
      des bosses, rebond entre deux virages, bras d'équilibre, regard dans le virage, gestes en l'air
- [ ] Génération procédurale par segments raccordés (sans couture), pooling
- [ ] Mode Endless Downhill : difficulté et vitesse progressives, distance, record
- [ ] Obstacles et tremplins générés, pièces placées sur les segments
- [ ] Sons (glisse, vent, réceptions, pièces) et retour haptique
- [ ] Pause, menu principal, interface définitive (uGUI ou UI Toolkit)

## Phase 3 — Progression
Pièces, expérience et niveaux, missions renouvelables, boutique, inventaire, personnalisation, sauvegarde, paramètres.
Écran Crédits : attribution **obligatoire** « Modèle 3D du rider créé avec Meshy (meshy.ai), CC BY 4.0 » ;
Poly Haven (CC0, facultatif mais prévu).

## Phase 4 — Contenu
Snowpark (rails, halfpipe, modules), Freeride, maps Alpine Snowpark / Deep Forest / Frozen Peak / Night Resort,
cycle jour/nuit synchronisé (optionnel, heure locale uniquement, sans localisation).

## Phase 5 — Services en ligne
Comptes, synchronisation cloud, amis, salons privés à code, matchmaking, multijoueur.

## Phase 6 — Monétisation
Publicités récompensées facultatives, achats intégrés, abonnement Premium, vérification serveur, restauration.

## Phase 7 — Polissage
Optimisation (LOD, occlusion, budgets de particules par appareil), tests sur appareils, animations, interfaces, publication.
