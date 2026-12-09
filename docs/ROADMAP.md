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

- [x] Boucle de partie : menu, compte à rebours, départ, ligne d'arrivée, résultats, retour au menu ou rejouer,
      pause (`Scripts/Runtime/Game/DescentGame.cs`)
- [x] Figures nommées (« 540 Indy », « Switch Backflip »…), points, qualité de réception, combo x1 → x10
      avec délai au sol (`Scripts/Simulation/TrickScoring.cs`, testé : `TrickScoringTests`)
- [x] Pièces (lignes au sol, rampes et trajectoires des tremplins), jamais dans un obstacle (`CoinField.cs`)
- [x] Bonus de temps, record de score et meilleur temps enregistrés sur l'appareil
- [x] Interface d'après les maquettes (`Scripts/Runtime/UI/`) : menu principal, choix du mode et de la carte,
      HUD (score, combo, record, distance, pièces, vitesse, caméra, bouton SAUT/GRAB, joystick sous le doigt,
      bannières de figures), pause, écran de fin (score, EXP, récompenses, succès, MENU / REJOUER),
      personnalisation, records, succès, paramètres, crédits ; arche d'arrivée encore provisoire
- [x] Flips engagés (un flip lancé va jusqu'au bout), freinage sur la carre, pièces plus petites et plus faciles
      à ramasser, planche 3D à spatules relevées avec 11 designs
- [x] Rider plus vivant : position basse à haute vitesse, angulation et main dans la neige en carving, absorption
      des bosses, rebond entre deux virages, bras d'équilibre, regard dans le virage, gestes en l'air
- [x] Génération procédurale par segments raccordés (sans couture), pooling (`EndlessCourse`, `EndlessTrack`)
- [x] Mode Endless Downhill (« Sans fin ») : difficulté et vitesse progressives, combo x1/x2/x3/x5/x10, distance,
      trois vies, records (à valider en main)
- [x] Obstacles et tremplins générés, pièces placées sur les segments
- [x] Sons provisoires calculés par code (glisse, carre, vent, saut, réceptions, chute, pièces, figures, compte à
      rebours, arrivée, boutons), volume réglable (`SoundSynth`, `GameAudio`)
- [x] Sons des écrans et du jeu ajoutés la nuit du 9 décembre (calculés par code) : récompenses, coffre, montée de
      niveau, record, « presque ! », compteur, passage d'écran, souffle des rotations en l'air, nouveau niveau du Sans fin
- [ ] Sons définitifs (enregistrements CC0 ou créés) et musique ; retour haptique
- [x] Interface portée sur uGUI (`UguiCanvas` + `UiMeshBuilder`) : peu d'appels de dessin, rien de renvoyé quand
      l'écran ne bouge pas, textes gardés en cache ; l'IMGUI reste en secours. Reste à mesurer sur téléphone
      (profiler : UI.Render, UGUI, `UiMeshBuilder.Build`)

## Phase 3 — Progression (commencée)
- [x] Première version sur l'appareil (`Scripts/Simulation/Progression.cs`, testé : `ProgressionTests`) :
      pièces, gemmes gagnées en jeu, EXP et niveaux, 11 planches (niveau requis, prix en pièces ou gemmes),
      14 succès, records, paramètres, sauvegarde locale (`ProfileStore`, reprend l'ancien record)
- [x] Écran Crédits : « Modèle 3D du rider créé avec Meshy (meshy.ai), CC BY 4.0 » (obligatoire), Barlow
      (SIL OFL 1.1), Material Icons (Apache 2.0), Poly Haven (CC0), sons calculés par le jeu
- [x] Missions du jour et de la semaine, multiplicateur de score permanent (x1 → x3) (`Missions`, testé)
- [x] Cadeaux : calendrier de 7 jours, coffres gratuits au contenu connu d'avance (`Rewards`, `Chests`, testé) ;
      un jour manqué ne fait rien perdre
- [x] Route des sommets (30 paliers, flocons gagnés en jouant) et collection en 7 sets avec bonus (`Road`,
      `Collection`, testés)
- [x] BOUTIQUE et PERSONNALISATION séparées : riders, planches, bonnets et sacs à dos (`Shop`, `AccessoryCatalog`),
      offres du jour, essayage sur le rider 3D
- [ ] Effets et poses (affichés « BIENTÔT »), suite de la route après le sommet (« BIENTÔT »)
- [ ] Sauvegarde dans le cloud (avec les comptes, Phase 5)

## Phase 4 — Contenu (commencée)
- [x] Cycle jour/nuit lié à l'heure du téléphone (heure locale uniquement, sans localisation), réglage
      Auto / Toujours jour / Toujours nuit, ciel étoilé, lune, crépuscule (`DayCycle`, `DayNightCycle`)
- [x] Projecteurs de piste la nuit : mâts, lampes, halos, faisceaux, flaques de lumière calculées dans le shader
      de la neige (aucune lumière temps réel) (`Floodlights`)
- [x] Cartes FORÊT (« Deep Forest » : slalom entre les sapins) et NUIT (« Night Resort » : sous les projecteurs),
      premières versions sur la piste générée, Descente avec arche d'arrivée et Sans fin ; records par carte
      (`MapCatalog`). À régler en main (largeur, densité des sapins, vitesse)
- [ ] Carte GRAND SOMMET (« Frozen Peak » : pente raide et poudreuse) — affichée « BIENTÔT »
- [x] Balises orange et noires de bord de piste aussi sur la piste générée (Sans fin, FORÊT, NUIT)
- [ ] Décor propre à chaque carte (sapins enneigés plus denses, chalets, remontées mécaniques), arche d'arrivée
      définitive
- [ ] Snowpark (rails, halfpipe, modules), Freeride — affichés « BIENTÔT »

## Phase 5 — Services en ligne
Comptes, synchronisation cloud, amis, salons privés à code, matchmaking, multijoueur.

## Phase 6 — Monétisation
Publicités récompensées facultatives, achats intégrés, abonnement Premium, vérification serveur, restauration.
En attendant, les boutons « + » des monnaies et PREMIUM ouvrent un message « bientôt » : rien n'est vendu.

## Phase 7 — Polissage
- [x] Première passe d'optimisation mobile : objets recyclés, pièces lointaines non dessinées ni animées, interface
      sans déchets à chaque image (mesuré : 0 octet alloué par image dans les menus), qualité par défaut selon
      l'appareil (voir [Architecture](ARCHITECTURE.md#performances-mobiles))
- [x] Identité de l'interface : images illustrées (fonds, cartes, icônes, coffres), rideau aux couleurs du jeu entre
      les écrans, « jus » des récompenses (particules, tampons NOUVEAU RECORD et niveau, sons)
- [ ] Mesures sur téléphones (Profiler), occlusion, budgets de particules par appareil
- [ ] Tests sur appareils, animations, interfaces, publication
