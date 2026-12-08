# Journal de la mission de nuit — 8 décembre 2026

Branche de travail : **`nuit/2026-12-08`**, créée depuis `claude/admiring-cerf-g1crs1` (commit `7742ce1`).
La branche `claude/admiring-cerf-g1crs1` n'a pas été touchée.

## Bilan de la nuit (fin de mission)

Les étapes demandées, de A à G, sont faites : 18 commits poussés sur `nuit/2026-12-08`, plus ce bilan. Chaque commit
compile (`Tools/RuntimeCompileCheck` : 0 erreur, 0 avertissement) et passe les tests (aujourd'hui 115 tests de la
simulation et 18 de l'interface). Rien n'a pu être lancé dans Unity : tout ce qui se voit ou se ressent est à
vérifier de votre côté, avec la liste ci-dessous.

### 1. Ce qui a été fait

| Étape | Commits | En bref |
|---|---|---|
| A — caméra, vitesse, décor | `6ac5a03`, `7157c90` | caméra proche et basse sans retard à haute vitesse, caméra de chute qui ne traverse plus le décor, vitesse plafonnée vers 85 km/h ; filets, balises, banderoles, arche de départ, tremplins marqués |
| B — rendu | `6691c73`, `c6be003` | qualité BASSE / MOYENNE / HAUTE, ombres, post-traitement, neige scintillante, traces qui restent, poudreuse |
| C — rider | `d4c5e73`, `5167af7` | cinq grabs, culbute à la chute, déséquilibre après une réception ratée ; quatre riders (tenues, bonnet, sac à dos) à débloquer avec les pièces |
| D — interface | `376833f` | rendu uGUI (Canvas maillé, peu d'appels de dessin) à la place de l'IMGUI, gardé en secours |
| E — mode Sans fin | `7a28af5`, `1b7d68d`, `b417618`, `25c28c9` | piste générée par segments recyclés, difficulté croissante, combo x1/x2/x3/x5/x10, trois vies, records |
| F — cartes, jour/nuit | `f94f2ee`, `7b35ce1`, `ab58aaa`, `a74dc7f` | jour/nuit selon l'heure du téléphone (ou forcé), ciel étoilé, projecteurs ; cartes FORÊT et NUIT jouables en Descente (avec arrivée) et en Sans fin, records par carte |
| G — sons, optimisation, nettoyage | `e565e5f`, `86513f9`, `850955d` | sons provisoires calculés par code, volume réglable ; HUD sans déchets à chaque image, pièces lointaines non animées ; code mort retiré, documentation à jour |

Le détail est dans « Fait, commit par commit » (un numéro de commit par ligne) puis dans la partie de chaque étape
(ce qui a été fait et les décisions prises).

### 2. À tester en premier, dans cet ordre

Avant tout, **passer sur la branche de la nuit** : le travail est sur `nuit/2026-12-08`, pas sur votre branche
`claude/admiring-cerf-g1crs1` (laissée intacte) ; un simple `git pull` sur votre branche n'apporte donc rien.

1. Arrêter le mode Play dans Unity.
2. Dans un terminal, dans le dossier du projet : `git fetch origin` puis `git checkout nuit/2026-12-08`
   (GitHub Desktop : *Fetch origin*, puis *Current branch* → `nuit/2026-12-08`).
3. Revenir dans Unity et attendre la fin de la compilation.
4. **Snow Rush → Setup → 2. Générer la scène d'essai (Phase 1)** : la scène n'est pas versionnée, sans cette commande
   les nouveaux objets n'apparaissent pas.

Bonne version si : sur l'accueil, la carte du mode affiche « CARTE ALPES » à côté de « MODE » ; PARAMÈTRES contient
« Jour / nuit » et « Volume des sons » ; la hiérarchie contient `TrackDecor`, `Floodlights`, `DayNight`, `GameAudio`
et `EndlessTrack`. Ensuite :

1. **Sensation de jeu** : Play → JOUER en Descente sur ALPES. Caméra, vitesse vers 80-88 km/h, chute dans un sapin
   (« À tester » 1 à 4). C'est ce qui change le plus le ressenti.
2. **Mode Sans fin** : carte MODE de l'accueil → SANS FIN. La piste se construit sans à-coup, de plus en plus
   rapide, trois vies, écran de fin (« À tester » 13 et 14).
3. **Cartes et nuit** : MAPS → FORÊT puis NUIT, en Descente et en Sans fin ; PARAMÈTRES → Jour / nuit
   (« À tester » 15 à 17).
4. **Sons**, avec un casque : glisse, carre, saut, réception, pièces ; PARAMÈTRES → Volume des sons (« À tester » 18).
5. **Sur téléphone** (build Android ou Unity Remote) : fluidité, qualité MOYENNE par défaut, lisibilité du HUD,
   Profiler si possible (« À tester » 6 et 19).

Puis le reste de « À tester en priorité dans Unity » (rendu, grabs, riders, interface). Chaque point dit quoi
regarder, quels réglages changer et quoi me signaler.

### 3. Blocages et ce que vous devez faire

- **Unity** : je ne peux pas le lancer. Les scripts du jeu sont compilés contre les assemblies de référence de Unity,
  et les scripts de l'éditeur avec les DLL de Unity 2021.3 (deux API plus récentes y sont signalées à tort), mais ni
  la scène ni le rendu n'ont été vus pour de vrai. En cas de souci, la console Unity l'indique souvent (messages
  « [SnowRush] ») : copiez-la-moi.
- **Réseau** : seul Poly Haven était joignable. Kenney, Quaternius, ambientCG, Freesound, OpenGameArt et poly.pizza
  étaient bloqués : décor, accessoires et sons ont été faits par code. Ce que vous pouvez télécharger vous-même
  (CC0 uniquement) est listé dans « Bloqué / à faire de votre côté », en bas.
- **Aucune tâche abandonnée** cette nuit : aucune n'a échoué trois fois.
- Rien de payant, de publicitaire ni de multijoueur n'a été ajouté ; ce qui n'existe pas reste « BIENTÔT ».

### 4. Prochaines étapes conseillées

1. Vos retours sur la sensation (caméra, vitesse, difficulté de FORÊT, nuit) : les réglages sont dans « À tester ».
2. Mesures sur téléphone (Profiler) et ajustement des niveaux de qualité selon les appareils.
3. Sons définitifs et musique (enregistrements CC0), retour haptique.
4. Arche d'arrivée et tremplins définitifs, décor propre à chaque carte (chalets, remontées mécaniques).
5. Carte GRAND SOMMET (pente raide, poudreuse), puis missions renouvelables et autres catégories de
   personnalisation (Phase 3 de la feuille de route).

## Pour reprendre (autre session)

1. `git fetch origin nuit/2026-12-08 && git checkout nuit/2026-12-08`
2. Vérifications à lancer après chaque changement (aucune ne demande Unity) :
   - `dotnet build Tools/RuntimeCompileCheck` (scripts du jeu) ;
   - `dotnet test Tools/SimulationTests` (physique, score, progression) ;
   - `dotnet test Tools/UiTests` (géométrie du rendu uGUI de l'interface, formats des nombres, découpage des
     paragraphes) ;
   - `dotnet run --project Tools/CoursePreview -- carte.png 0 1500 2 foret descente` (piste générée d'une carte vue de
     dessus, à regarder ; `alpes`, `foret` ou `nuit` ; `descente` ajoute la ligne d'arrivée) ;
   - les scripts Editor ne sont compilables qu'avec les DLL de Unity (vérification faite dans le bac à sable de la session).
3. La mission de nuit est terminée (tout est coché dans « Suite prévue », en bas) : continuer avec les « Prochaines
   étapes conseillées » du bilan ci-dessus, ou avec les retours de tests.
4. Règles : petits commits poussés sur `nuit/2026-12-08`, ce journal mis à jour à chaque commit, rien de faux
   présenté comme réel (« BIENTÔT »), pas de paiement, pas de pub, ressources CC0 notées dans `CREDITS.md`.

## Décisions prises cette nuit

- **Réseau** : seul Poly Haven (CC0) est joignable depuis la session. Kenney, Quaternius, ambientCG, OpenGameArt,
  Freesound et poly.pizza sont bloqués : je n'ai pas insisté. Ce qui devait en venir est fait par code (décor,
  accessoires) ou noté dans « À faire de votre côté ».
- **Caméra** : le rider paraissait minuscule surtout parce que la caméra prenait du retard avec la vitesse
  (lissage de la position dans le monde : environ 3 m de retard à 130 km/h), en plus d'un champ de vision qui
  montait à 78°. Le lissage se fait maintenant autour du rider (aucun retard lié à la vitesse) et le cadrage
  place le rider à un endroit fixe de l'écran (`riderScreenY`).
- **Vitesse** : plafond à 23,5 m/s (≈ 85 km/h) au lieu de 30 m/s, retour au plafond deux fois plus rapide,
  traînée réglée pour que la vitesse d'équilibre de la pente moyenne soit proche du plafond. Une réception ne
  peut plus dépasser le plafond de plus de 10 %. Le compteur n'additionne plus la vitesse de chute en l'air
  (c'est ce qui affichait 130-150 km/h pendant les grands sauts).
- **Rider** : il n'est plus en formes simples depuis le commit `7cc3363` (modèle Meshy texturé, squelette de
  22 os, animé par code). S'il apparaît en formes simples chez vous, c'est que le modèle n'a pas été chargé :
  la console Unity l'indique (« corps provisoire »). Je garde ce modèle et je l'améliore (voir étape C).

## Fait, commit par commit

| # | Commit | Contenu | Comment le vérifier dans Unity |
|---|---|---|---|
| 1 | `6ac5a03` Caméra proche et basse, caméra de chute, vitesse plafonnée vers 85 km/h | Étape A1-A3 ci-dessous | « À tester » 1 à 4 |
| 2 | `7157c90` Décor de piste : filets, balises, banderoles, arche de départ, tremplins marqués | Étape A4 ci-dessous | « À tester » 5 |
| 3 | `6691c73` Rendu : qualité BASSE/MOYENNE/HAUTE, ombres, post-traitement, neige scintillante, traces, poudreuse | Étape B ci-dessous | « À tester » 6 à 9 |
| 4 | `d4c5e73` Animations : cinq grabs, culbute à la chute, déséquilibre après une réception ratée | Étape C1 ci-dessous | « À tester » 10 |
| 5 | `5167af7` Riders sélectionnables : quatre tenues, bonnet, sac à dos, déblocage avec les pièces | Étape C3 ci-dessous | « À tester » 11 |
| 6 | `376833f` Interface rendue par un Canvas uGUI à la place de l'IMGUI (IMGUI gardé en secours) | Étape D ci-dessous | « À tester » 12 |
| 7 | `7a28af5` Mode Sans fin (1/3) : génération de la piste, combo x1/x2/x3/x5/x10, records Sans fin | Étape E ci-dessous | rien encore (logique seule, testée) |
| 8 | `1b7d68d` Mode Sans fin (2/3) : piste construite autour du rider, segments recyclés, réserves d'objets | Étape E ci-dessous | rien encore (pas encore dans la scène) |
| 9 | `b417618` Mode Sans fin (3/3) : boucle de jeu (3 vies, vitesse croissante, points de distance) et interface | Étape E ci-dessous | « À tester » 13 |
| 10 | `25c28c9` Mode Sans fin dans la scène générée, objets lointains non dessinés, documentation | Étape E ci-dessous | « À tester » 13 et 14 |
| 11 | `c6be003` Scintillement de la neige : coordonnées du motif recentrées près de la caméra | Étape E ci-dessous | « À tester » 13 (dernier point) |
| 12 | `f94f2ee` Cycle jour/nuit : réglage Auto / Jour / Nuit, heure du téléphone, ciel étoilé, lune, crépuscule | Étape F1 ci-dessous | « À tester » 15 |
| 13 | `7b35ce1` Projecteurs de piste allumés la nuit : mâts, lampes, halos, faisceaux, flaques de lumière sur la neige | Étape F2 ci-dessous | « À tester » 16 |
| 14 | `ab58aaa` Cartes FORÊT et NUIT jouables (Descente avec arrivée et Sans fin), choix de la carte, records par carte | Étape F3 ci-dessous | « À tester » 17 |
| 15 | `a74dc7f` Génération de la scène : arche d'arrivée des pistes générées ; README, architecture, feuille de route | Étape F4 ci-dessous | « À tester » 17 (arche rouge et damier) |
| 16 | `e565e5f` Sons provisoires calculés par code (glisse, carre, vent, saut, réceptions, chute, pièces, figures, départ, arrivée, boutons), volume réglable | Étape G1 ci-dessous | « À tester » 18 |
| 17 | `86513f9` Optimisation mobile : textes de l'interface gardés en cache (plus de déchets à chaque image), paragraphes découpés une fois, pièces lointaines non animées | Étape G2 ci-dessous | « À tester » 19 |
| 18 | `850955d` Nettoyage : départ de la piste défini à un seul endroit, code mort retiré, ligne « Sons » dans les crédits du jeu ; README, architecture (performances mobiles), feuille de route | Étape G3 ci-dessous | « À tester » 19 (écran CRÉDITS) |
| 19 | (dernier commit) Bilan de fin de mission en tête de ce journal | « Bilan de la nuit » | — |

### Étape A1-A3 : caméra et vitesse

- `CameraSettings` v3 : caméra à 3,6 m derrière et ~2 m au-dessus de la planche (4,1 m à pleine vitesse),
  champ de vision 56° → 64°, rider placé à 72 % de la hauteur de l'écran (`riderScreenY`), regard qui suit
  30 % de la pente (`slopeLookDown`).
- `RiderCameraController` réécrit : lissage relatif au rider, collisions par sphère (relief, rochers,
  tremplins : rapprochement immédiat, retour en 0,35 s), caméra toujours au-dessus du sol (les sapins ne
  comptent pas), caméra de chute (cap gelé, recul à 4,6 m, hauteur 2,2 m, regard sur le rider).
- `Obstacle.blocksCamera` : coché pour les rochers, décoché pour les sapins (la caméra passe dans les branches).
- `SettingsPresetUpgrader` (éditeur) : au chargement des scripts, les assets `Camera_Default` et
  `SnowboardPhysics_Default` existants passent aux nouvelles valeurs, avec un message dans la console.
- Vitesse : `MaxSpeed` 23,5, `OverSpeedDamping` 3, `AirDrag` 0,0052, `LandingMaxOverspeed` 1,1 (nouveau).
- Sensation de vitesse : `SpeedStreaks` (traits fins qui filent vers les bords au-dessus de ~50 km/h),
  flocons étirés par la vitesse de la caméra, champ de vision qui s'ouvre de 8°.
- Tests : 52/52 (nouveau test : la vitesse reste autour du plafond sur une pente de 28°).

### Étape A4 : décor de piste (`Editor/TrackDecor.cs`, appelé par la génération de la scène)

- **Filets orange** de bord de piste par tronçons de 45 à 95 m, à 2 m du bord praticable, avec poteaux.
  Les toucher fait chuter (comme un vrai filet). La caméra peut passer au travers sans à-coup.
- **Balises** orange et noires de 2 m tous les 25 m de chaque côté : repères qui renforcent la vitesse.
- **Banderoles** « SNOW RUSH », « DESCENTE · SNOW RUSH » et flèches, tous les 80 m en alternant les côtés,
  tournées vers les riders qui arrivent (on chute si on les percute).
- **Arche de départ** « DÉPART » 14 m après la position de départ.
- **Tremplins** : lèvre et bords peints en bleu, deux drapeaux (rouges ou bleus) aux coins de la lèvre,
  deux balises d'approche de chaque côté, 5 et 10 m avant.
- **Plus de nature** : 380 sapins sur les berges (au lieu de 260), 110 sapins de lisière juste derrière les
  filets, 30 rochers de lisière, 60 gros blocs sur les berges (au lieu de 45).
- Textures créées pour le projet : `python3 Tools/ArtGen/generate_decor_textures.py` → `Art/Generated/Decor`.

### Étape B : rendu

- **Trois niveaux de qualité du jeu** (`Core/GraphicsQuality.cs`) : le menu Paramètres affiche maintenant
  BASSE / MOYENNE / HAUTE (au lieu des noms anglais des niveaux Unity). Chaque niveau choisit un niveau Unity
  (donc un profil URP), son volume de post-traitement et la quantité de particules. Par défaut : HAUTE sur
  ordinateur, MOYENNE sur téléphone, BASSE si le téléphone a moins de 3,5 Go de mémoire. Un ancien choix
  enregistré est ramené à 0..2.
- **Profils URP** (`SnowRushProjectSetup`, relancé aussi par la génération de la scène) :
  | | Résolution | Ombres | Anticrénelage | HDR |
  |---|---|---|---|---|
  | BASSE | 75 % | 35 m, 1 cascade 1024, nettes | non | non |
  | MOYENNE | 90 % | 60 m, 2 cascades 2048, douces | MSAA 2x | oui |
  | HAUTE | 100 % | 90 m, 4 cascades 2048, douces | MSAA 4x | oui |
  Décision : HDR aussi en MOYENNE, sinon la neige au soleil sature en blanc et le bloom bave sur toute la piste.
- **Post-traitement** (`Editor/PostProcessLooks.cs`) : un objet `PostProcessing` avec trois volumes ; le composant
  `QualityVolumes` allume celui du niveau choisi. Commun : étalonnage (exposition −0,15, contraste 14,
  saturation 8), balance des blancs un peu froide (−6), ombres légèrement bleutées et hautes lumières un peu
  chaudes (split toning), vignette 0,2. MOYENNE/HAUTE : ACES + bloom (seuil 1,15). HAUTE : flou de mouvement
  léger (0,16), seulement si URP propose le mode « caméra et objets » (sinon le rider serait flou ; la console le dit).
  Les profils : `Settings/Rendering/PostProcess_Day_Low/Medium/High.asset` (l'ancien `PostProcess_Day.asset`
  n'est plus utilisé).
- **Neige scintillante** (`Shaders/SnowSparkleOverlay.shader` + composant `SnowSparkle` sur la piste) : la piste
  est redessinée par-dessus en additif ; des micro-facettes aléatoires s'allument quand elles renvoient le soleil
  vers la caméra, s'éteignent à l'ombre et disparaissent après ~36 m. MOYENNE et HAUTE seulement.
  Si le shader ne compile pas chez vous, la console l'indique et la neige reste normale (pas d'écran rose).
- **Traces persistantes** (`Player/BoardTrails.cs` + `Shaders/BoardTrail.shader`) : ruban posé sur la neige qui
  assombrit la neige (creux bleuté, bords un peu plus clairs), fin en carving, large en dérapage/freinage, plus
  marqué en poudreuse. Il reste toute la descente (250 / 700 / 1600 m gardés selon la qualité), s'interrompt en
  l'air et s'efface à chaque nouveau départ.
- **Poudreuse** (`RiderEffects`) : gerbe fine plus fournie vers l'extérieur des virages, gerbe vers l'aval quand on
  freine sur la carre, et nouveau nuage de poudreuse (grosses bouffées qui restent en l'air 1 à 2 s) dans les
  virages appuyés, les freinages et les réceptions.
- Flocons, traits de vitesse et gerbes réduits en BASSE (45 %) et MOYENNE (70 %).
- Brouillard et ciel : inchangés (brouillard linéaire 120 → 3400 m couleur de l'horizon, ciel HDRI aligné sur le
  soleil) ; ils étaient déjà en place. Réglage : `RealisticEnvironment.BuildLighting`.

### Étape C1 : animations du rider

Le rider reste animé par code (pas d'Animator) : glisse, virages, saut, réception et chute existaient déjà ;
ajouts de cette nuit :
- **Cinq grabs** au lieu d'un : la simulation choisit le grab au moment où on attrape la planche
  (`AirRotationTracker.ChooseGrab`) : bouton GRAB seul = **Indy** (main arrière, carre côté pointes),
  GRAB + glisser à droite = **Mute** (main avant), GRAB + glisser à gauche = **Method** (main avant côté talons,
  planche relevée de côté), GRAB pendant un backflip = **Tail Grab**, pendant un frontflip = **Nose Grab**.
  Le nom de la figure suit le grab tenu le plus longtemps (« 360 Method »). Mêmes points pour tous les grabs.
  Clavier : J ou E (+ flèches). 13 nouveaux tests (65 au total).
- **Pose de grab** : genoux ramenés vers la poitrine, buste penché vers la main qui attrape, et planche
  « tweakée » (nez ou queue relevés de 24°, Method basculée de 45°) : les pieds suivent la planche.
- **Chute** : à la réception ratée au-delà de ~32 km/h, culbute vers l'avant (un tour, petit rebond, corps
  groupé) puis bascule sur le côté ; contre un obstacle, le rider est renvoyé en arrière puis tombe ; lentement,
  il bascule simplement sur le côté. Réglages : `RiderPoseAnimator` → section « Chute ».
- **Réception ratée** (« RÉCEPTION RATÉE ») : moulinets des bras et déséquilibre de côté pendant ~0,7 s.

### Étape C3 : riders sélectionnables

- **Quatre riders** (`Simulation/RiderCatalog.cs`) sur le même modèle 3D :
  | Rider | Rareté | Prix | Niveau | Tenue | Accessoire |
  |---|---|---|---|---|---|
  | Kaki | Commune | offert | 1 | veste kaki et noire, masque irisé | — |
  | Glacier | Rare | 1 200 pièces | 2 | veste blanche et bleu glacier, pantalon marine, casque blanc, verres cyan | — |
  | Braise | Rare | 2 000 pièces | 3 | veste rouge et noire, pantalon gris | bonnet rouge à pompon |
  | Aurore | Épique | 3 500 pièces | 5 | veste violette et turquoise, pantalon gris clair, casque turquoise | sac à dos |
  Décision : déblocage avec les **pièces** seulement (comme demandé), pas de gemmes, rien à acheter en argent réel.
- **Sauvegarde** : `PlayerProfile.OwnedRiders` / `EquippedRider`, `Buy(RiderDef)`, `EquipRider` ; un ancien profil
  reçoit le rider Kaki ; un rider équipé mais non débloqué (ou retiré du catalogue) redevient Kaki. 3 tests (68 au total).
- **Tenues** : textures générées par `Tools/ArtGen/generate_rider_outfits.py` (Python de Blender) dans
  `Resources/Riders`. Le script retrouve dans le maillage source quelle partie du corps occupe chaque pixel
  (veste, capuche, pantalon, gants, casque, verres), sépare les empiècements kaki du noir, puis recolore en gardant
  plis et ombres. Planche de contrôle : `docs/images/RiderOutfits_Preview.png` (face et dos de chaque rider).
- **Accessoires** (`Player/RiderAccessoryMeshes.cs`, modélisés par code) : bonnet tricoté côtelé avec revers et
  pompon, posé sur le casque au-dessus du masque ; sac à dos de freeride (rabat, poche, sangles). Ils sont placés
  d'après la pose de liaison du squelette puis suivent les os (le sac suit la moyenne des deux vertèbres du dos,
  pour ne pas décoller en grab).
- **En jeu** (`Player/RiderOutfit.cs`, ajouté au joueur par la génération de la scène, sinon par `GameUi`) : la
  tenue équipée est appliquée au départ ; l'écran Personnalisation la change en direct (essayage).
- **Personnalisation** : nouvelle catégorie **Riders** (vignettes rendues par le même script, `--portraits`), fiche
  avec rareté, couleurs, équipement, boutons ÉQUIPER / DÉBLOQUER / NIVEAU REQUIS. « Vêtements » a été remplacé par
  « Riders » ; Accessoires, Sac à dos, Effets et Poses portent maintenant une étiquette **BIENTÔT** visible
  (choix d'accessoires à la carte pas encore fait).
- **Outils de test (éditeur seulement, absents du jeu)** : menu Snow Rush → Test → « Ajouter 5 000 pièces au profil
  local », « Passer au niveau 5 », « Effacer la progression locale ».
- Un personnage d'essai (Art/Characters) ou le corps provisoire garde son apparence (message dans la console) :
  les tenues sont faites pour la texture de notre rider.

### Étape D : interface uGUI

- **Ce qui change** : l'interface n'est plus dessinée par l'IMGUI (OnGUI) mais par un **Canvas uGUI**
  (« Screen Space - Overlay », créé en Play sous l'objet `GameUi` : « Interface (uGUI) » et ses « Couche N »).
  Les écrans gardent exactement leur mise en page (cartes de modes, bandeaux, compteurs de pièces et de gemmes,
  écran de fin… faits d'après les maquettes au commit `7742ce1`).
- **Logique et affichage séparés** :
  - logique : `DescentGame` + Simulation (profil, achats, score), exposés aux écrans par `IGameSession` (`GameUi`) ;
  - affichage : les écrans (`FrontEnd`, `MenuScreens`, `HudScreen`, `ResultsScreen`, `CustomizeScreen`) décrivent
    l'image sur `UiCanvas` et lisent leurs boutons, sans rien savoir de Unity ;
  - rendu : `UguiCanvas` (uGUI) ou `ImguiCanvas` (secours), au choix dans l'inspecteur de `GameUi` → **Ui Renderer**
    (modifiable en Play pour comparer).
- **Comment** (`UI/UiMeshBuilder.cs`, code pur) : chaque rectangle arrondi devient un vrai polygone avec un liseré
  d'un pixel qui adoucit le bord (coins plus lisses qu'avant) ; chaque lettre est un quadrilatère pris dans l'atlas
  des polices Barlow à la taille exacte en pixels et calé sur les pixels (texte net) ; contour et ombre des textes
  comme avant. Les éléments sont regroupés par texture tant que l'ordre visible ne change pas : 10 à 40 appels de
  dessin par écran (l'IMGUI en faisait un par élément, plus de 100 sur le menu). Une couche n'est renvoyée au Canvas
  que si son contenu a changé : sur le menu, environ 6 % des couches par image.
- **Vérifié hors de Unity** : la géométrie produite a été rendue par un petit moteur logiciel (triangles, textures,
  mélange alpha) et comparée au rendu de référence sur tous les écrans, en 1920×1080 et en 2400×1080 à 1,33 pixel
  par unité : mêmes images, coins plus lisses. 10 tests (`Tests/EditModeUi`, lancés par `dotnet test Tools/UiTests`
  et aussi visibles dans le Test Runner de Unity) : formes, contours, textes calés sur les pixels, contour et ombre,
  rotation, images Cover/Contain, ordre des lots, empreintes, atlas demandé avant toute lecture de glyphe.
- **Décisions** :
  - uGUI plutôt qu'UI Toolkit : un Canvas se crée entièrement par code (UI Toolkit demande des fichiers
    PanelSettings/thème créés dans l'éditeur, impossibles à vérifier ici) ;
  - les écrans ne sont pas refaits en préfabs : ils suivent déjà les maquettes et sont testés ; les refaire en
    hiérarchie d'objets aurait doublé le travail sans pouvoir le vérifier, avec un risque de casser les menus ;
  - projet en espace linéaire : les couleurs des sommets sont des couleurs « écran ». Le Canvas les convertit
    (`vertexColorAlwaysGammaSpace`, Unity 2022.2 et plus, réglé par réflexion pour compiler partout) ; sans cette
    option, elles sont converties par le code ;
  - l'IMGUI reste disponible (secours) tant que le rendu uGUI n'a pas été validé sur téléphone.

### Étape E : mode Sans fin

- **E1 fait — génération de la piste** (`Simulation/EndlessCourse.cs`, code pur, 17 tests dans
  `Tests/EditMode/EndlessCourseTests.cs`) :
  - une seule fonction de hauteur, continue et lisse : les segments (50 m) l'échantillonnent sur les mêmes colonnes,
    donc deux segments voisins partagent exactement leurs sommets (**aucun trou**) et les normales sont calculées sur la
    fonction elle-même (**aucune couture de lumière**). La pente est l'intégrale exacte d'une pente qui varie en douceur
    (**aucune cassure**) : départ adouci (≈ 4°), puis 12° → 19° avec la distance, et une lente alternance de passages
    raides et doux ; rouleaux et bruit comme la Descente ; berges en cuvette, puis collines et montagnes au loin ;
  - virages de plus en plus marqués (axe sinueux, jamais plus de 25° par rapport à la pente) ;
  - **difficulté** = 1 − exp(−distance / 2 500 m) : niveau 1 → 10, vitesse plafond 72 → 100 km/h, obstacles de 0,8 à
    4,6 par segment (aucun avant 150 m), tremplins de 1,4 m à 3,6 m de haut, couloir libre de 20 m → 11 m de large ;
  - un **couloir sinueux reste toujours libre** d'obstacles (testé sur 20 km) ; les tremplins sont posés dessus, jamais
    deux à la suite, le premier à 100-130 m ; leur élan et leur réception sont dégagés ; lignes de pièces le long du
    couloir, trois pièces sur l'élan de chaque tremplin ; forêt, sapins de lisière et rochers sur les berges ;
  - tout dépend de la graine et du numéro du segment : un segment recréé est identique (pooling sans surprise).
  - **Combo du mode Sans fin** : échelle x1 → x2 → x3 → x5 → x10 (`ScoreTracker.EndlessLadder`, la Descente garde
    x1 → x10) ; chaque mètre parcouru rapporte 1 point × combo (`OnDistance`).
  - **Profil** : records à part pour le mode Sans fin (score, plus longue distance, nombre de parties), mode choisi
    mémorisé, succès « Longue route » (3 km d'une traite). Icônes cœur, cœur brisé et infini ajoutées (Material Icons).
  - Outil `Tools/CoursePreview` : carte vue de dessus d'une portion de piste (PNG) pour régler la génération.
- **Décisions** :
  - la piste Sans fin est placée dans la **même scène**, loin de la Descente (x = 7 000 m, au-delà de la distance
    d'affichage) : pas de chargement de scène, mêmes réglages de rendu, même rider ;
  - **pas d'origine flottante** : à 20 km de descente, la précision des flottants reste de l'ordre du millimètre
    (largement suffisant ; une partie dure rarement plus de 10 km) ;
  - **fin de partie à la troisième chute** (3 vies), pour une partie plus longue qu'une chute unique ;
  - le combo multiplie les figures et les points de distance, pas les pièces (10 points, comme en Descente).
- **E2 fait — la piste dans Unity** (`Level/EndlessTrack.cs`) :
  - segments de 50 m construits de 100 m derrière à 1 200 m devant le rider ; un segment dépassé est **recyclé**
    (même objet, même maillage recalculé, collider recuit) ; un segment par image au plus, sauf ceux autour du rider
    (un derrière, deux devant), toujours construits tout de suite : jamais de trou sous la planche ;
  - **réserves d'objets (pooling)** : un pool par modèle de sapin et de rocher, un pool de tremplins (le tremplin
    reconstruit son maillage à sa nouvelle taille quand il est réactivé) ; tout est rendu au pool avec le segment ;
  - **pièces par groupes** (`CoinField.Spawn` / `ReleaseGroup`, un groupe = un segment), objets des pièces réutilisés,
    pièces en l'air au-dessus des tremplins calculées pour une vitesse de décollage qui monte avec la difficulté ;
  - **relief lointain** en tronçons de 600 m (113 colonnes jusqu'à 3 km de l'axe, sans collider ni ombre), toujours
    un peu sous la piste détaillée (pas de scintillement entre les deux) ;
  - normales et tangentes calculées sur la fonction de hauteur (grille élargie d'une rangée) : deux segments voisins
    ont les mêmes au raccord, la carte de normales de la neige est orientée correctement ; UV remis à zéro tous les
    600 m (pas de flou de texture au bout de 20 km).
  - Vérifié hors Unity : sur 175 tremplins, l'écart entre le dessous du tremplin et la neige ne dépasse pas 0,44 m
    (caché par la « jupe » de 0,6 m du tremplin).
- **E3 fait — boucle de jeu et interface** :
  - `DescentGame` gère les deux modes (nom gardé pour ne pas casser les scènes existantes). Mode choisi au menu et
    gardé dans le profil ; changer de mode pose le rider au départ de l'autre piste (la caméra suit aussitôt).
  - Sans fin : **3 vies** (fin de partie à la 3e chute, 1,8 s après pour laisser finir la culbute), **vitesse plafond
    72 → 100 km/h** selon la distance, cap de la piste qui suit les virages (le rider est guidé comme en Descente),
    **1 point par mètre × combo**, compté seulement au-delà du point le plus loin atteint (pas de points en repassant
    au même endroit après une réapparition). Sortie de piste : à plus de 92 m de l'axe ou 12 m sous la neige → chute
    (la limite d'altitude de la Descente est coupée : la piste Sans fin descend sans fin).
  - Décor de la Descente caché pendant le Sans fin (sapins, rochers, décor de piste, arrivée) et inversement ; la
    piste et les tremplins de la Descente restent (ils recalculeraient leur maillage à chaque réactivation).
  - Interface : carte SANS FIN disponible dans « Choisir un mode » (record et plus longue distance), carte du mode
    choisi sur l'accueil ; HUD Sans fin : cœurs (vies), niveau 1 → 10, temps, bannières « NIVEAU 5 · jusqu'à
    85 km/h » et « CHUTE ! · DERNIÈRE VIE ! » ; écran de fin « FIN DE PARTIE » puis « SANS FIN : 3,4 KM », record de
    distance, points de distance ; page Records : record et plus longue distance du Sans fin.
  - Corrigé au passage : dans « Choisir un mode », le bouton JOUER d'une carte ne répondait jamais (la carte captait
    l'appui). La carte choisit maintenant le mode (retour à l'accueil) et JOUER lance la partie.
- **E4 fait — dans la scène** : `PlaygroundSceneBuilder` crée l'objet `EndlessTrack` à x = 7 000 m (neige, scintillement,
  sapins et rochers de la Descente, rochers provisoires en sphères si les modèles Poly Haven manquent), son champ de
  pièces (`EndlessTrack/Coins`) et la liste du décor de la Descente à cacher (`DescentGame` → `Descente Objects`).
  - **Objets lointains non dessinés** (LODGroup à un seul niveau) : sapins de la piste Sans fin sous 1 % de la hauteur
    de l'écran (≈ 700 m), rochers sous 0,6 %, pièces sous 0,3 % (≈ 140 m, aussi en Descente). Sans cela, la piste
    Sans fin dessinerait plusieurs centaines de sapins et de pièces non regroupés.
  - Documentation : README (mode Sans fin, outil `CoursePreview`), ARCHITECTURE, ROADMAP.
  - **Précision loin de l'origine** : le shader de scintillement calculait ses coordonnées de texture à partir de la
    position monde (x = 7 000 m, z jusqu'à 20 km et plus : coordonnées énormes, imprécises sur les GPU mobiles). Elles
    sont maintenant recentrées près de la caméra par pas entiers du motif (aucun saut visible). La neige elle-même
    utilise les UV du maillage, remis à zéro tous les 600 m.

### Étape F : maps Forêt et Nuit, cycle jour/nuit

- **F1 fait — cycle jour/nuit** :
  - Réglage **Jour / nuit** dans PARAMÈTRES : AUTO (selon l'heure du téléphone), JOUR, NUIT ; gardé dans le profil,
    même après « Réinitialiser ». En AUTO, la ligne indique le moment : « Maintenant : crépuscule ».
  - **Heure du téléphone** (`Simulation/DayCycle.cs`, 7 tests) : la hauteur du soleil est calculée pour la date et
    l'heure locales, à la latitude des Alpes (46° N), heure d'été comprise. Plein jour quand le soleil est à plus de
    4° au-dessus de l'horizon, nuit noire à 8° en dessous, crépuscule entre les deux. En décembre : crépuscule de
    16 h 15 à 17 h 40, nuit jusqu'à 7 h 20 ; en juin : jour jusqu'à 20 h 50, nuit après 22 h 15.
  - **Éclairage** (`Level/DayNightCycle.cs`) : le jour est l'éclairage de la scène tel que généré. Au crépuscule,
    soleil bas (9°) et orangé, ambiance rosée, brouillard mauve. La nuit, lune bleutée (30° de haut, sur la gauche de
    la piste), ambiance bleu nuit, brouillard sombre et plus proche (40 → 1 100 m), reflets du ciel réduits (la neige
    reflétait le ciel du jour), flocons et gerbes de neige assombris. Tout est interpolé entre ces trois moments.
    En AUTO, l'heure est relue toutes les 20 s.
  - **Ciel** (`Shaders/SkyDayNight.shader`) : le jour, le même HDRI qu'avant (même rotation, même exposition). Au
    crépuscule, un dégradé orangé côté soleil couchant, violacé à l'opposé. La nuit, un dégradé bleu nuit dont
    l'horizon prend la couleur du brouillard, des étoiles qui scintillent (au moins un pixel de large : pas de
    grésillement quand la caméra bouge) et la lune avec un halo. La densité d'étoiles et le halo ont été réglés sur un
    aperçu calculé hors Unity (même formule que le shader).
  - **Post-traitement de nuit** : trois volumes de plus, un par niveau de qualité : image un peu éclaircie, désaturée
    et bleutée, bloom plus généreux (lampes), vignette plus marquée. Le jour garde ses volumes.
- **Décisions** :
  - heure de référence = Alpes (46° N, midi solaire à 12 h 30, heure d'hiver) : juste pour la France et l'Europe
    centrale ; ailleurs, le crépuscule peut être décalé d'une heure environ. Aucune localisation demandée ;
  - le moment est recalculé même pendant une partie (changement très lent : le crépuscule dure plus d'une heure) ;
    seul le post-traitement bascule d'un coup, à mi-crépuscule.
- **F2 fait — projecteurs de piste** :
  - **Mâts** (`Level/FloodlightMeshes.cs`, construits par code, rien à télécharger) : mât effilé de 15 m, socle,
    bras, boîtier de lampe incliné vers la piste et sa vitre. Posés par paires tous les 50 m, 3,2 m au-delà de la zone
    praticable (juste derrière les filets) : 52 mâts sur la Descente (aucun près de l'arche d'arrivée), et sur la piste
    Sans fin, des mâts pris dans une réserve et posés avec chaque segment (`EndlessCourse` place les paires ; les
    sapins des berges s'en écartent ; testé). Sur la Descente, sapins et rochers sont tenus à 4-6 m des mâts.
    Un mât arrête le rider comme un sapin.
  - **Allumage** (`Level/Floodlights.cs`) : quand la nuit tombe (à partir du milieu du crépuscule, pleinement allumés
    au début de la nuit), éteints le jour. La vitre de la lampe s'allume (assez forte pour que le bloom la fasse
    rayonner), un halo calculé (`Shaders/LampGlow.shader`) reste visible de loin, même en BASSE : on voit les rangées
    de lampes descendre la pente. Faisceaux (`Shaders/LightCone.shader`) : cônes de lumière additifs, plus denses au
    centre, qui s'effacent vers le sol, près de la caméra et au loin ; seulement sur les mâts proches, en MOYENNE et
    HAUTE.
  - **Flaques de lumière sur la neige**, sans lumière temps réel (des dizaines de lumières seraient bien trop lentes
    sur téléphone) : chaque image, les 16 mâts les plus proches de ce que regarde la caméra sont transmis au shader de
    la neige (la passe du scintillement, `Shaders/SnowSparkleOverlay.shader`), qui calcule la lumière par sommet. La
    lumière part d'un point situé au-dessus de la piste (30 m vers l'intérieur, 22 m de haut, portée 45 m) : deux mâts
    face à face éclairent toute la largeur, en bandes chaudes sous chaque paire et une pénombre d'environ 30 % entre
    deux (calculé hors Unity avec la même formule). Les mâts en limite de sélection s'estompent : aucune flaque
    n'apparaît d'un coup. La nuit, cette passe est dessinée à tous les niveaux (en BASSE, sans paillettes), et aussi
    sur les tremplins (sinon ils resteraient sombres au milieu d'une flaque).
- **Décisions F2** :
  - pas de lumière sur le rider ni sur les sapins (ils restent éclairés par la lune) : une vraie lumière qui ne
    touche que le rider demande d'activer les « Rendering Layers » d'URP (coût sur mobile, non vérifiable sans Unity).
    À reconsidérer si le rider paraît trop sombre dans les flaques ;
  - mâts aussi le jour (éteints, vitre grise) : ils font partie du décor d'une station éclairée.
- **F3 fait — cartes FORÊT et NUIT jouables** (premières versions) :
  - **Catalogue** (`Simulation/MapCatalog.cs`, 7 tests) : ALPES, FORÊT et NUIT jouables ; GRAND SOMMET reste
    « BIENTÔT » (aucune piste n'existe pour elle). La carte choisie est gardée dans le profil, même après
    « Réinitialiser ».
  - **ALPES** : inchangée (Descente : la piste faite à la main ; Sans fin : la piste générée d'avant, même graine).
  - **FORÊT et NUIT** : les deux modes se jouent sur la piste générée (`EndlessTrack`) avec le profil de la carte.
    La Descente en est le début, jusqu'à une arche d'arrivée (mâts rouges et banderole) : 1,4 km en FORÊT, 1,5 km en
    NUIT. Les 25 derniers mètres avant l'arche sont dégagés ; après, plus rien sur la piste mais les sapins des berges
    continuent (on freine entre eux). Le Sans fin reprend la même piste à l'identique, sans arrivée (testé).
  - **FORÊT** : piste étroite (zone praticable de 48 m au lieu de 80) qui serpente davantage ; sapins sur la piste
    (92 % des obstacles, 2,4 à 6 par segment de 50 m au lieu de 0,8 à 4,6 : un slalom), avec toujours un couloir libre
    de 14 m puis 9 m de large qui ondule plus ; forêt dense sur les berges (28 sapins par segment au lieu de 16) ;
    moins de tremplins (45 → 60 % des segments) et plus bas ; un peu moins rapide (66 → 92 km/h au lieu de
    72 → 100). La nuit, des lampadaires plus bas (18 m) tous les 45 m, en flaques séparées. Bonus de temps sous 125 s.
    Sur la Descente : 7 tremplins, 83 sapins ou rochers sur la piste, 126 pièces.
  - **NUIT** : toujours de nuit, quel que soit le réglage Jour / nuit (projecteurs allumés, ciel étoilé) ; piste un
    peu moins large que les Alpes (68 m praticables), projecteurs tous les 40 m qui éclairent presque toute la piste,
    davantage de tremplins (80 → 95 % des segments). Bonus de temps sous 115 s. Sur la Descente : 13 tremplins,
    50 obstacles, 123 pièces.
  - **Records par carte** (`Simulation/Progression.cs`, 2 tests de plus) : record Descente, meilleur temps, record
    Sans fin et plus longue distance sont gardés pour chaque carte (ceux des Alpes restent ceux d'avant, rien n'est
    perdu). Le reste (combo, figures, pièces, distance totale, niveau) compte toutes les cartes ; les succès
    « 25 000 points » et « 3 km en Sans fin » se gagnent sur n'importe quelle carte.
  - **Interface** : l'écran MAPS vient du catalogue : SÉLECTIONNÉE / DISPONIBLE / BIENTÔT, « TOUJOURS DE NUIT » sur
    NUIT, et le record de la carte dans le mode choisi (score et temps ou distance). Toucher une carte la choisit et
    revient à l'accueil, qui affiche « CARTE FORÊT » à côté de « MODE ». Choix du mode, RECORDS, HUD (record à battre)
    et écran de fin montrent les records de la carte jouée.
  - **Outil** : `Tools/CoursePreview` prend le nom de la carte (`alpes`, `foret`, `nuit`) et `descente` (ligne
    d'arrivée en rouge, mâts en violet) : c'est ainsi que j'ai réglé les deux cartes sans Unity.
- **Décisions F3** :
  - FORÊT et NUIT réutilisent la piste générée plutôt qu'une piste faite à la main comme les Alpes : un seul système
    à maintenir, et la Descente est exactement le début du Sans fin de la même carte ;
  - aucun nouveau modèle 3D (mêmes sapins et rochers, en plus grand nombre) ; arche d'arrivée en formes simples ;
  - sur la Descente FORÊT/NUIT, vitesse plafond de la piste (elle monte avec la distance) et sortie de piste comme en
    Sans fin, mais sans vies : le rider réapparaît, comme sur la Descente des Alpes ;
  - dans une scène générée avant l'étape E (sans piste Sans fin), seule ALPES peut être choisie : toucher FORÊT ou
    NUIT dit de régénérer la scène.
- **F4 fait** : la génération de la scène donne à la piste générée les matériaux de l'arche d'arrivée des Alpes
  (mâts rouges, banderole à damier). Sans régénérer la scène, l'arche des cartes FORÊT et NUIT apparaît quand même,
  mais blanche. README (cartes, jour / nuit, records par carte), architecture (cycle jour/nuit, projecteurs, cartes)
  et feuille de route (phase 4 commencée) à jour.

### Étape G : sons, optimisation mobile, nettoyage, documentation

- **G1 fait — sons provisoires** :
  - **Aucun téléchargement** : Freesound, OpenGameArt et Kenney sont bloqués par le réseau de la session ; plutôt que
    d'insister, les sons sont **calculés par le code du jeu** au lancement (`Simulation/SoundSynth.cs`, 7 tests) :
    bruits filtrés pour la neige et le vent, coups sourds pour la planche, notes pour les pièces et les figures. Rien
    à créditer (`CREDITS.md`), rien à importer.
  - **Boucles** (sans raccord : bruit dont le spectre est tiré au hasard puis repassé en temps par FFT) :
    - glisse (souffle de la neige damée, avec du grain), plus forte et plus aiguë avec la vitesse, étouffée dans la
      poudreuse, plus claire sur la glace ;
    - carre (raclement clair qui crisse), selon l'intensité du virage serré, du dérapage et du freinage ;
    - vent (souffle grave avec rafales et un léger sifflement), selon la vitesse, plus fort en l'air, léger dans les
      menus. La glisse et la carre se taisent en l'air.
  - **Sons brefs** : saut (tape de la planche, gerbe, élan ; plus discret au départ d'un tremplin sans ollie),
    réception (coup sourd et neige tassée ; plus lourde et plus longue si elle est approximative ; plus douce après
    un petit saut), chute (culbute : quatre chocs dans la neige), pièce (« ding » si → mi, de plus en plus aigu quand
    les pièces s'enchaînent, jusqu'à une quinte), figure (arpège do-mi-sol, un peu plus aigu quand le combo monte),
    compte à rebours (3, 2, 1, puis départ), arrivée de la Descente (petite fanfare), fin de partie Sans fin (trois
    notes descendantes), boutons de l'interface (clic discret ; pas le bouton des figures).
  - **Dans le jeu** (`Runtime/Audio/GameAudio.cs`) : les sons sont calculés en tâche de fond (une centaine de
    millisecondes sur ordinateur, sans à-coup) puis joués en 2D. En pause, tout se tait sauf les boutons.
    **PARAMÈTRES → Volume des sons** : COUPÉ / FAIBLE / MOYEN / FORT (gardé dans le profil, même après
    « Réinitialiser »). La scène générée a un objet `GameAudio` ; une scène générée avant l'ajoute toute seule.
  - **Outil** : `dotnet run --project Tools/SoundPreview -- dossier` écrit tous les sons en WAV (les boucles trois
    fois de suite) pour les écouter sans Unity.
- **Décisions G1** :
  - sons calculés plutôt que téléchargés : réseau bloqué, et aucun risque de licence ; ils restent **provisoires**
    (marqués ainsi dans la feuille de route), à remplacer par des enregistrements CC0 quand vous pourrez les
    télécharger (voir « Bloqué / à faire de votre côté ») ;
  - pas de musique : une musique calculée de cette façon serait pauvre ; à prévoir avec de vrais morceaux.
- **G2 fait — optimisation mobile** (rien ne change à l'écran, il y a moins de travail à chaque image) :
  - **Déjà en place, vérifié** : 60 images/s visées et écran toujours allumé (`GameBootstrap`) ; qualité BASSE /
    MOYENNE / HAUTE (profil URP : résolution de rendu, ombres, anticrénelage ; post-traitement ; densité des
    particules), MOYENNE par défaut sur téléphone et BASSE s'il a peu de mémoire ; piste Sans fin recyclée (segments,
    sapins, rochers et pièces en réserve, tableaux de sommets réutilisés) ; pièces et objets lointains non dessinés ;
    couches de l'interface renvoyées au GPU seulement quand elles changent ; cycle jour/nuit recalculé toutes les
    quelques secondes seulement ; collisions du rider sans allocation.
  - **Ramasse-miettes** : l'interface est redessinée à chaque image, et le HUD recréait une vingtaine de textes par
    image (score, record, distance, pièces, temps deux fois, vitesse, combo, chemin de chaque icône…), soit plusieurs
    kilo-octets de déchets par seconde. Sur téléphone, ce sont ces déchets qui provoquent des à-coups réguliers quand
    le ramasse-miettes passe. Maintenant :
    - `UI/UiFormat.cs` (sorti de `UiKit.cs`) garde les textes formatés dans de petits caches : un nombre qui ne change
      pas ne recrée rien ; `UiFormat.Join("RECORD : ", record)` remplace les concaténations du HUD ;
    - chemins des icônes gardés (`UiKit.Icon`) ; textes de la figure en cours calculés une fois par figure ; rappel
      des commandes du compte à rebours et ligne de la pause plus recréés à chaque image ;
    - `UI/UiTextWrap.cs` : le découpage des paragraphes (menus, fenêtres de message) mesurait chaque mot à chaque
      image ; il est gardé tant que le texte, la police, la largeur et la taille de l'écran ne changent pas ;
    - les boutons ne créent plus de liste à chaque image (`UiCanvas`).
    Restent les textes dont la valeur change (score qui défile après une figure, distance au mètre près) : quelques
    dizaines d'octets par image au plus.
  - **Pièces** (`CoinField`) : chaque pièce était déplacée et tournée à chaque image, même à un kilomètre (plus d'une
    centaine de pièces en Descente, deux mises à jour de transform chacune). Au-delà de 90 m du rider
    (`Animate Distance`), elles ne tournent plus : elles n'y font que quelques pixels. Les pièces ramassées sont
    suivies sans interroger Unity à chaque image.
  - **Tests** : `dotnet test Tools/UiTests` passe de 10 à 18 tests (formats et caches, découpage et cache des
    paragraphes) ; les aperçus de l'interface (HUD, pause, compte à rebours, crédits, fenêtre de message) sont
    identiques avant et après.
- **Décisions G2** :
  - pas de refonte du rendu de l'interface : son maillage est reconstruit par le processeur à chaque image (seules les
    couches qui changent partent au GPU). À ne reprendre que si le Profiler sur téléphone montre `UiMeshBuilder.Build`
    au-dessus d'une milliseconde par image ;
  - pas de réglage graphique imposé selon l'appareil au-delà du niveau par défaut : le choix BASSE / MOYENNE / HAUTE
    reste au joueur dans les paramètres.
- **G3 fait — nettoyage et documentation** :
  - la position de départ du rider sur la piste générée (8 m) était recopiée à trois endroits (jeu, tests, outil
    `CoursePreview`) : elle est définie une fois (`EndlessCourse.RiderStartZ`), et `MapDef.CourseFor(descente)` donne
    le profil de piste d'une carte avec ou sans arrivée ;
  - code mort retiré : deux fonctions de doigts de `UiCanvas`, `EndlessTrack.CenterHeight` et `FocusOn`,
    `UnityGroundProbe.ClearCache` (son commentaire demandait de l'appeler au recyclage des segments, ce qui est
    inutile : les objets recyclés gardent leurs composants ; c'est maintenant expliqué dans le code) ;
  - écran CRÉDITS du jeu : nouvelle ligne « Sons : calculés par le jeu au lancement, aucun enregistrement extérieur »,
    liste construite une fois au lieu de chaque image ;
  - documentation : `README.md` (tests de l'interface, lien vers ce journal), `docs/ARCHITECTURE.md` (nombre de tests,
    assemblies, nouvelle partie « Performances mobiles »), `docs/ROADMAP.md` (première passe d'optimisation cochée,
    mesures sur téléphone à faire), commentaire de `Tools/CoursePreview`.

## À tester en priorité dans Unity

1. **Caméra** (Play, JOUER) : le rider doit être vu de dos, assez grand, ses pieds vers le bas de l'écran.
   Réglages en Play Mode dans `Assets/SnowRush/Settings/Gameplay/Camera_Default.asset` :
   - rider trop grand / trop petit → `distance` et `distanceAtMaxSpeed` (± 0,5) ;
   - rider trop haut / trop bas à l'écran → `riderScreenY` (0,65 à 0,8) ;
   - on ne voit pas assez la piste devant → `slopeLookDown` (0,3 → 0,5) ou `height` (+0,3) ;
   - caméra trop raide / trop molle dans les virages → `yawSmoothTime` (0,2 à 0,4).
   La console doit afficher « Réglages caméra … mis à jour (v3) » au premier chargement.
2. **Chute** : foncer dans un rocher et dans un sapin. La caméra doit s'arrêter derrière, monter un peu et
   regarder le rider glisser, sans entrer dans le rocher ni dans le sol. Réglages : section « Chute ».
3. **Vitesse** : le compteur doit plafonner vers 80-88 km/h, même après les grands tremplins. Réglage :
   `SnowboardPhysics_Default.asset` → `MaxSpeed` (m/s ; 22 ≈ 79 km/h, 25 ≈ 90 km/h). La console doit afficher
   « Réglages de glisse … mis à jour (v2) ».
4. **Traits de vitesse** : visibles au-dessus de ~50 km/h, sur les bords. Trop présents → composant
   `SpeedStreaks` de la caméra : `maxRate` (60 → 30) ou `stretch`.
5. **Décor** : régénérer la scène (Snow Rush → Setup → 2. Générer la scène d'essai), puis vérifier :
   - les filets orange sont transparents entre les mailles et visibles des deux côtés ;
   - les banderoles se lisent dans le bon sens en arrivant, les flèches pointent vers l'aval ;
   - les lignes bleues des tremplins collent à la surface (pas de scintillement) ; sinon, dans
     `TrackDecor.Stripe`, augmenter le décalage `normal * 0.02f` ;
   - le nombre d'images par seconde reste correct (Paramètres → Afficher les FPS). Si ça rame sur téléphone :
     réduire les boucles de sapins dans `PlaygroundSceneBuilder.BuildTrees` (380 et 110).

6. **Qualité graphique** : régénérer la scène (Snow Rush → Setup → 2), Play, Paramètres → Qualité graphique.
   BASSE / MOYENNE / HAUTE doivent changer la netteté des ombres et le bloom sans à-coup durable. La console
   affiche au moment de la génération : « Niveaux Unity → niveaux du jeu : … ». Vérifier qu'aucun
   avertissement « Réglage URP introuvable » ou « Effet URP introuvable » n'apparaît (sinon me les copier).
7. **Couleurs** : si l'image est trop froide/bleue → `PostProcessLooks.Day` : `Temperature` (−6 → 0) ;
   trop sombre → `Exposure` (−0,15 → 0) ; bloom trop fort → `BloomIntensity` (0,4 → 0,25). Régénérer ensuite.
   Pour tester sans régénérer : modifier directement `Settings/Rendering/PostProcess_Day_High.asset`.
8. **Scintillement** : par beau temps, en descendant, la neige proche doit pétiller (petits points brillants qui
   changent quand on tourne), pas dans l'ombre des sapins. Réglages dans le matériau
   `Art/Placeholder/Materials/SnowSparkle.mat` (modifiable en Play) : trop de points → `Finesse` (1400 → 2500) ;
   pas assez visibles → `Intensité` (5 → 8) ; motif trop gros/petit → `Répétitions du motif par mètre`.
   Si la console dit « Le shader … ne compile pas » : me copier l'erreur affichée dans l'inspecteur du shader.
9. **Traces et poudreuse** : en zigzag puis en freinant (glisser vers le bas), la trace doit rester visible
   derrière soi, fine dans les virages et large au freinage, sans scintiller (z-fighting). Si elle scintille :
   composant `BoardTrails` du rider (ajouté en Play) → `lift` (0,015 → 0,03). Trop marquée →
   `Art/Placeholder/Materials/BoardTrail.mat` → `Force du creux`. Gerbes trop/pas assez fournies →
   `RiderEffects` : `sprayRatePerSpeed`, `cloudRatePerSpeed`, `brakeSprayRate`.

10. **Grabs et chutes** : sauter sur un gros tremplin, tenir GRAB (ou J) seul, puis avec droite, puis avec
    gauche, puis pendant un flip : la main doit toucher la planche au bon endroit et le nom affiché changer.
    Si la main n'atteint pas la planche : `RiderPoseAnimator` → `grabHipHeight` (0,34 → 0,28). Rater exprès une
    réception à pleine vitesse (flip incomplet) : culbute puis glissade sur le côté ; la caméra ne doit pas
    traverser le sol. Culbute trop longue/haute → `tumbleDuration`, `tumbleBounce`.

11. **Riders** : régénérer la scène (Snow Rush → Setup → 2), puis Snow Rush → Test → « Ajouter 5 000 pièces » et
    « Passer au niveau 5 ». Play → PERSONNALISER → Riders. Toucher chaque vignette : le rider 3D au centre doit
    changer de tenue (Braise avec bonnet, Aurore avec sac à dos). DÉBLOQUER puis ÉQUIPER, quitter l'écran,
    lancer une descente : le rider garde sa tenue. Arrêter puis relancer Play : le choix est gardé.
    - Bonnet qui traverse le casque ou qui flotte, sac qui rentre dans le dos ou qui décolle : en Play, composant
      `RiderOutfit` du joueur → `beanieOffset` / `beanieScale`, `backpackOffset` / `backpackTilt` / `backpackScale`
      (mètres depuis le bassin : x droite, y haut, z devant ; la place change aussitôt). Me donner les valeurs
      trouvées pour que je les reporte dans le code.
    - Vérifier aussi en grab et pendant une chute (le sac doit rester collé au dos).
    - Couleurs d'une tenue à revoir : `OUTFITS` dans `Tools/ArtGen/generate_rider_outfits.py` (couleurs sRGB),
      relancer le script avec le Python de Blender (voir l'en-tête du script).
    - Si la console affiche « Tenue du rider non appliquée » : le rider n'est pas notre modèle 3D (personnage
      d'essai ou corps provisoire).

12. **Interface uGUI** : Play. Les menus, le HUD, la pause et l'écran de fin doivent être identiques à avant, avec
    des coins arrondis plus lisses. Dans la hiérarchie, sous l'objet de `GameUi` : « Interface (uGUI) » et ses
    « Couche N ».
    - Comparer : sélectionner `GameUi`, passer **Ui Renderer** sur `Imgui` en Play (ancien rendu), puis revenir sur
      `Ugui`. Les deux images doivent se superposer.
    - **Couleurs plus claires/délavées qu'avant** : sélectionner « Interface (uGUI) » ; dans le Canvas, la case
      « Vertex Color Always In Gamma Color Space » doit être cochée. Me dire si elle ne l'est pas.
    - **Texte flou, décalé de quelques pixels en hauteur, ou lettres manquantes** : me faire une capture et copier
      les messages de la console.
    - Toucher : les boutons répondent au premier appui ; un doigt sur PAUSE ne dirige pas le rider ; un second doigt
      peut diriger pendant qu'un premier tient un bouton.
    - Performance : Window → Analysis → Frame Debugger, entrée « Canvas » : de l'ordre de 10 à 40 appels pour
      l'interface. Sur téléphone : Profiler, module UI (« UGUI.Rendering ») et CPU (`GameUi.LateUpdate`).
    - Encoche / coins arrondis du téléphone : les compteurs et le bouton pause restent dans la zone visible.

13. **Mode Sans fin** : régénérer la scène (Snow Rush → Setup → 2), Play. Toucher la carte « MODE » de l'accueil →
    SANS FIN (la carte reprend la place de DESCENTE sur l'accueil) → JOUER. Vérifier :
    - **aucun trou ni marche** entre les segments (tous les 50 m), y compris au loin ; pas de raccord de lumière ;
      la neige a la même texture que la Descente (sans flou au bout de quelques kilomètres) ;
    - les sapins et rochers sont posés sur la neige (ni en l'air ni enfouis) ; les tremplins tiennent sur la pente,
      leur « jupe » cache le dessous ; les pièces flottent à hauteur de planche et sont dans l'axe des tremplins ;
    - **la piste ne s'arrête jamais** devant soi (construction autour du rider), et rien n'apparaît brusquement à
      moins de 300 m ; au loin, vallée, collines puis montagnes ;
    - la vitesse plafond monte doucement (72 km/h au départ, ~83 km/h vers 1,3 km, ~92 km/h vers 3 km) et le HUD affiche
      « NIVEAU 2 » vers 260 m, « NIVEAU 5 » vers 1,3 km, avec une bannière à chaque niveau ;
    - combo : x1 → x2 → x3 → x5 → x10 au fil des figures ; le score monte aussi avec la distance (plus vite avec
      un combo) ;
    - **trois chutes** (foncer dans des sapins) : cœurs qui se brisent, « ENCORE 2 VIES », « DERNIÈRE VIE ! », puis
      « FIN DE PARTIE » et l'écran de fin (« SANS FIN : x KM », record de distance). REJOUER repart du départ.
    - En remontant sur une berge et en sautant par-dessus : chute « hors piste » puis réapparition sur la piste.
    - Revenir au mode DESCENTE (carte du mode) : le rider revient en haut de la Descente, le décor est là.
    Réglages (composant `EndlessTrack`, modifiables en Play) : piste construite trop loin / pas assez →
    `aheadDistance` (1 200 m) ; à-coups quand un segment se construit → laisser `segmentsPerFrame` à 1 ;
    sapins qui disparaissent trop tôt → `treeCullScreenHeight` (0,01 → 0,005). Difficulté, vitesses, densité
    d'obstacles, hauteur des tremplins : `EndlessCourseConfig` dans `Simulation/EndlessCourse.cs` (valeurs par
    défaut commentées) ; la carte `Tools/CoursePreview` montre le résultat sans Unity. Vies, délai de fin, limite
    hors piste : composant `DescentGame` (section « Mode Sans fin »).
    Me signaler : un trou ou une marche (avec la distance affichée), un sapin au milieu du couloir sans échappatoire,
    un tremplin qui flotte, et les FPS au bout de 3 km sur téléphone.
    Au-delà de 5 km : la neige doit toujours pétiller près du rider (qualité MOYENNE ou HAUTE), sans paillettes en
    gros carrés ; le rider ne doit pas trembler (sinon, me le dire : il faudrait recentrer le monde en cours de partie).
14. **Pièces au loin** : en Descente comme en Sans fin, les pièces apparaissent maintenant vers 140 m (avant : toutes
    visibles). Trop tard → composant `CoinField` → `cullScreenHeight` (0,003 → 0,002 ; 0 = toujours visibles).

15. **Jour / nuit** : régénérer la scène (Snow Rush → Setup → 2), Play, PARAMÈTRES → « Jour / nuit ».
    - NUIT : ciel bleu nuit étoilé (les étoiles scintillent doucement, sans grésiller quand la caméra tourne), lune
      avec un halo, neige bleutée au clair de lune mais lisible, horizon fondu dans le brouillard sombre, flocons et
      gerbes de neige moins blancs. Projecteurs de piste allumés : voir le point 16.
    - JOUR : exactement le jour d'avant (ciel, lumière, couleurs).
    - AUTO : selon l'heure du PC (dans l'éditeur) ou du téléphone ; la ligne affiche « Maintenant : jour »,
      « crépuscule », « nuit » ou « aube ». Pour voir le crépuscule sans attendre : objet `DayNight`, champ
      `Preview Night` = 0,5 pendant le Play (-1 pour revenir à l'heure réelle).
    - Réglages (composant `DayNight`, modifiables en Play, effet immédiat) : `Dusk` et `Night` → hauteur et cap de
      l'astre, couleur et intensité de la lumière (nuit trop sombre : `Light Intensity` 0,4 → 0,6, ou `Ambient Sky`
      plus clair), brouillard (`Fog End`), reflets. Ciel : matériau `Assets/SnowRush/Art/Placeholder/Materials/Sky_DayNight`
      (densité, éclat et finesse des étoiles, taille et couleur de la lune, couleurs du crépuscule et de la nuit).
      Image de nuit : `Assets/SnowRush/Settings/Rendering/PostProcess_Night_*` (exposition, bloom).
    - Si le ciel reste celui du jour la nuit (pas d'étoiles) : la console signale que le shader « SnowRush/Sky Day
      Night » ne compile pas. Me copier l'erreur affichée dans l'inspecteur du shader.

16. **Projecteurs** : régénérer la scène (Snow Rush → Setup → 2), Play, PARAMÈTRES → Jour / nuit → NUIT.
    - Sur la Descente : rangées de mâts des deux côtés, lampes allumées avec un halo, faisceaux visibles près de vous
      (MOYENNE / HAUTE), et sur la neige des bandes de lumière chaude sous chaque paire de mâts, la neige au clair de
      lune bleutée entre deux. Rien ne doit clignoter ni apparaître d'un coup au loin en avançant.
    - En BASSE : halos et flaques, sans faisceaux. Le jour (JOUR) : mâts éteints, vitre grise, aucune flaque.
    - En Sans fin : les mêmes mâts le long de la piste, qui suivent les virages, posés au fur et à mesure.
    - Au crépuscule (objet `DayNight` → `Preview Night` = 0,5 en Play) : projecteurs à moitié allumés.
    - Réglages (objet `FloodlightControl`, composant `Floodlights`, modifiables en Play) : `Color`, `Intensity`
      (flaques trop fortes ou trop faibles : 1,6 → 1,2 ou 2), `Switch On` (moment de l'allumage), `Look Ahead`,
      `Lens On Intensity` (éclat des lampes), `Always On` (pour les voir allumés en plein jour).
      Forme des flaques : composant `FloodlightMast` de chaque mât (`Light Point` : 30 m vers la piste, 22 m de haut ;
      `Range` : 45 m) ; pour la piste Sans fin, sur le mât modèle « Floodlight (modèle) » sous `EndlessTrack`.
      Blancheur de la neige éclairée : matériau `SnowSparkle` → `Flood Albedo`. Faisceaux : matériau
      `Floodlight_Beam` (`Intensity` 0,22, `Far Fade` 200 m). Halos : matériau `Floodlight_Glow` (`Size`, `Intensity`).
    - Me signaler : des flaques trop découpées (bandes trop marquées), un rider trop sombre dans la lumière, des
      faisceaux gênants, et les FPS la nuit sur téléphone.

17. **Cartes FORÊT et NUIT** : régénérer la scène (Snow Rush → Setup → 2), Play, MAPS.
    - Quatre cartes : ALPES et FORÊT disponibles, GRAND SOMMET « BIENTÔT » (cadenas, message « en préparation »),
      NUIT avec « TOUJOURS DE NUIT ». Toucher FORÊT : message « Carte FORÊT choisie », retour à l'accueil avec
      « CARTE FORÊT » à côté de « MODE », le rider posé au départ de la piste de la forêt.
    - JOUER en DESCENTE sur FORÊT : piste étroite entre les sapins, un slalom avec toujours un passage libre, l'arche
      d'arrivée au bout de 1,4 km (barre de progression du HUD), l'écran de fin avec le bonus de temps et
      « Pièces collectées x / 126 ». Le rider freine ensuite entre les sapins.
    - NUIT : la nuit tombe même en réglage JOUR (et revient au jour en repassant sur ALPES ou FORÊT), projecteurs tous
      les 40 m.
    - SANS FIN sur FORÊT ou NUIT : même début de piste, sans arche, de plus en plus rapide ; 3 vies.
    - RECORDS : sous-titre « CARTE FORÊT », les quatre premiers chiffres sont ceux de la carte ; les records des
      Alpes d'avant doivent être intacts (revenir sur ALPES).
    - Réglages : dans `Assets/SnowRush/Scripts/Simulation/MapCatalog.cs` (code, pas de Play Mode), méthodes
      `ForestCourse()` et `NightCourse()` : largeur (`RideHalfWidth`), nombre de sapins sur la piste
      (`MinObstaclesPerSegment` / `MaxObstaclesPerSegment`, `TreeObstacleShare`), largeur du passage libre
      (`CorridorStartHalfWidth` / `CorridorEndHalfWidth`), tremplins (`KickerStartChance`…), vitesse
      (`StartSpeedKmh` / `MaxSpeedKmh`), projecteurs (`LightSpacing`, `LightReach`, `LightHeight`, `LightRange`) ; et
      dans le catalogue : longueur de la Descente (`DescenteLength`), bonus de temps (`ParTime`), graine (`Seed` :
      une autre piste). Après un changement, `dotnet run --project Tools/CoursePreview -- foret.png 0 1600 2 foret
      descente` montre la nouvelle piste sans Unity.
    - Me signaler : FORÊT trop difficile ou trop facile (passages trop étroits), la piste qui sort de l'écran dans les
      virages serrés, l'arche d'arrivée mal placée ou trop simple, une NUIT trop sombre.

18. **Sons** (casque ou haut-parleurs) : Play. Au menu, un vent léger ; toucher un bouton fait un petit clic.
    - JOUER : trois bips puis un bip plus aigu au départ. En descendant, la glisse monte avec la vitesse ; un virage
      serré ou un freinage (glisser vers le bas) ajoute le raclement de la carre ; en l'air, seul le vent reste.
    - Saut (ollie) : tape de la planche ; réception : coup sourd (plus lourd si elle est ratée) ; chute : culbute ;
      pièces en ligne : « ding » qui monte à chaque pièce ; figure validée : arpège ; arrivée : petite fanfare ;
      Sans fin, plus de vies : trois notes descendantes. Pause : tout se tait, puis reprend.
    - PARAMÈTRES → Volume des sons : COUPÉ doit tout couper, FORT est le volume normal.
    - Réglages (objet `GameAudio`, modifiables en Play) : un volume par son (`Glide Volume`, `Coin Volume`…),
      réponse de la glisse et du vent à la vitesse (`Glide Speed`, `Glide Pitch`, `Wind Speed`, `Wind Pitch`), vent
      des menus (`Wind Ambient`), série de pièces (`Coin Step`, `Coin Max Semitones`, `Coin Streak Window`).
      Le timbre des sons se change dans `Scripts/Simulation/SoundSynth.cs` (puis `Tools/SoundPreview` pour écouter).
    - Me signaler : un son désagréable ou trop présent (la carre et le vent surtout), un clic ou une coupure audible
      dans les boucles, un retard du son sur téléphone.

19. **Optimisation mobile** (rien ne doit avoir changé à l'écran) : Play, une Descente puis une partie Sans fin.
    - Vérifier que le HUD affiche toujours bien le score, le record, la distance (« 850 m » puis « 1,2 km »), les
      pièces, le temps, la vitesse, le combo, les bannières (figure, combo, chute, niveau) et la ligne de la pause.
    - Pièces : de loin, elles sont immobiles ; elles se mettent à tourner bien avant d'être lisibles. Si vous voyez une
      pièce « se réveiller », augmenter `Animate Distance` sur l'objet `CoinField` (90 m par défaut ; 0 = toujours
      animées).
    - Mesure (facultatif) : Window → Analysis → Profiler, module CPU, vue Hierarchy, colonne **GC Alloc** pendant une
      descente : `GameUi.LateUpdate` doit rester à 0 B la plupart des images (quelques dizaines d'octets quand le score
      défile ou que la distance change). Sur téléphone : Build Settings → Development Build + Autoconnect Profiler.
    - Me signaler : un chiffre du HUD qui reste figé (ce serait un cache mal remis à jour), des à-coups réguliers sur
      téléphone, le temps de `UiMeshBuilder.Build` s'il dépasse 1 ms.
    - PARAMÈTRES → CRÉDITS : six rubriques, la dernière « Sons », sans débordement du cadre.

## Bloqué / à faire de votre côté

- **À chaque mise à jour** (`git pull`) : Snow Rush → Setup → 2. Générer la scène d'essai. La scène n'est pas
  versionnée ; c'est cette commande qui ajoute les nouveaux objets (sons, projecteurs, piste générée, arche…).
- **Tests dans Unity et sur téléphone** : rien n'a pu être lancé cette nuit ; suivre « À tester en premier » dans le
  bilan en tête de ce journal, et me renvoyer la console Unity en cas d'erreur.
- **Décor définitif (facultatif)** : l'arche d'arrivée et les tremplins sont encore des formes simples, et il n'y a
  ni chalet ni remontée mécanique. Les sites de modèles CC0 (kenney.nl, quaternius.com) étaient bloqués : si vous
  trouvez des modèles qui vous plaisent **en CC0**, déposez-les dans `Assets/SnowRush/Art/ThirdParty/<site>/` et
  dites-moi lesquels : je les brancherai et je les noterai dans `CREDITS.md` (source et licence).
- **Sons définitifs (facultatif)** : le réseau de la session bloque Freesound, Kenney et OpenGameArt ; les sons
  actuels sont calculés par code (provisoires, sans licence). Pour de vrais enregistrements, à télécharger de votre
  côté, en CC0 uniquement : Kenney « Impact Sounds » et « Interface Sounds » (kenney.nl, CC0), et sur freesound.org
  avec le filtre de licence « Creative Commons 0 » : « snowboard carve », « snow footsteps » (réceptions), « wind
  loop ». Les déposer dans `Assets/SnowRush/Audio/` et me le dire : je les brancherai à la place des sons calculés
  et je les noterai dans `CREDITS.md`.

## Suite prévue

- [x] A1-A3 Caméra, caméra de chute, vitesse
- [x] A4 Décor de piste : sapins et rochers en bordure, filets, banderoles, balises, tremplins plus visibles
- [x] B Rendu : post-traitement par niveau de qualité, neige scintillante, traces persistantes, poudreuse, ombres
- [x] C Rider : animations (chute, réception, grabs), 4 riders sélectionnables (tenues, bonnet, sac à dos)
- [x] D Interface uGUI : Canvas maillé à la place de l'IMGUI (IMGUI en secours), logique et affichage séparés
- [x] E Mode Sans fin par segments, pooling, difficulté progressive, combo x1/x2/x3/x5/x10
  - [x] E1 génération pure de la piste, combo x1/x2/x3/x5/x10, records (tests)
  - [x] E2 piste dans Unity : `Level/EndlessTrack.cs` (segments recyclés, pools, relief lointain), `CoinField` par groupes
  - [x] E3 boucle de jeu (`DescentGame` : mode, 3 vies, vitesse, cap) et interface (carte SANS FIN, HUD, résultats, records)
  - [x] E4 génération de la scène (`PlaygroundSceneBuilder`), vérifications, journal
- [x] F Maps Forêt et Nuit, cycle jour/nuit (Auto / Toujours jour / Toujours nuit)
  - [x] F1 cycle jour/nuit : `Simulation/DayCycle.cs`, `Level/DayNightCycle.cs`, `Shaders/SkyDayNight.shader`, réglage
  - [x] F2 projecteurs : `Level/Floodlights.cs`, `Level/FloodlightMast.cs`, `Level/FloodlightMeshes.cs`, `Editor/FloodlightBuilder.cs`, shaders
  - [x] F3 maps Forêt et Nuit jouables : `Simulation/MapCatalog.cs`, `DescentGame` (carte, Descente avec arrivée), records par carte, écran MAPS
  - [x] F4 génération de la scène (arche d'arrivée de la piste générée), documentation, journal
- [x] G Sons générés, optimisation, nettoyage, documentation
  - [x] G1 sons provisoires calculés par code : `Simulation/SoundSynth.cs`, `Runtime/Audio/GameAudio.cs`, réglage du volume
  - [x] G2 optimisation mobile : `UI/UiFormat.cs`, `UI/UiTextWrap.cs` (caches des textes), `CoinField` (pièces lointaines)
  - [x] G3 nettoyage du code et documentation : départ de piste unique, code mort retiré, crédits, README, architecture
  - [x] Fin de mission : bilan de la nuit en tête de ce journal
