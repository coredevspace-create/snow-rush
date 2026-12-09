# Journal de la mission de nuit — 9 décembre 2026

Branche de travail : **`nuit/2026-12-09`**, créée depuis `nuit/2026-12-08` (commit `ef082e4`, fin de la nuit
précédente). Les branches `nuit/2026-12-08` et `claude/admiring-cerf-g1crs1` ne sont pas touchées.
Journal de la nuit précédente (étapes A à G) : [JOURNAL_NUIT_2026-12-08.md](JOURNAL_NUIT_2026-12-08.md).

## Où en est-on (à lire en premier pour reprendre)

- **Temps 1 : fait.** La liste des 25 images à générer a été donnée à l'utilisateur : noms exacts, usages, formats et
  prompts. Elle est rangée dans [`Assets/SnowRush/Art/Incoming/README.md`](../Assets/SnowRush/Art/Incoming/README.md).
- **Images reçues : 25 sur 25.** Envoyées dans la conversation, rangées telles quelles (`.webp` ou `.jpg`, octets
  d'origine) dans `Assets/SnowRush/Art/Incoming/` sous les noms de la liste. Icônes, coffres, planches et logo ont un
  vrai fond transparent. Tailles : fonds 1344 × 756, fonds du menu 1493 × 640 (très larges), cartes Sans fin et
  Descente 864 × 1152 (portrait, à recadrer), cartes FREERIDE et SNOWPARK 1152 × 864.
- **Temps 2 terminé** (autonomie totale) : voir « Bilan final » juste en dessous. Fait : P1a (chute au départ), P1e (erreur de la Console : bug de Unity,
  pas notre code), P1c (aperçu blanc de Braise : cause trouvée et corrigée), P1b (rider visible la nuit : lumière
  qui le suit, contour, bandes réfléchissantes, lampe frontale ; éclaire aussi l'aperçu des menus), P1d
  (BOUTIQUE et PERSONNALISATION séparées, en trois commits : logique, vignettes, puis les deux écrans avec le rider
  qu'on fait tourner au doigt), images 1/3 (les 25 images préparées pour le jeu, réglages d'import mobile, CREDITS ;
  logo, pièce, gemme, cartes des modes et des pistes, planches Gold Rush, Éclair et Minuit remplacés), images 2/3
  (fonds illustrés derrière le rider 3D : accueil de jour et de nuit, boutique, personnalisation ; fond de l'écran de
  fin), images 3/3 (trophée illustré sur la page SUCCÈS, illustrations citées dans les CRÉDITS du jeu).
- **P2 fait** (rétention), en six étapes : 1. REJOUER en moins de 2 s ; 2. récompenses, coffres gratuits et
  calendrier de 7 jours ; 3. missions et multiplicateur permanent ; 4. route des sommets ; 5. collection et sets ;
  6. « jus » (sons des récompenses, NOUVEAU RECORD, « PRESQUE ! », montée de niveau). Les dernières images (cadeau,
  missions, coffres, fond des récompenses) sont arrivées avec les étapes 2 à 4.
- **P3 fait**, dans l'ordre de la consigne : 1. uGUI à la place de l'IMGUI (déjà fait la nuit dernière, vérifié) ;
  2. identité et animations d'entrée et de sortie des écrans (rideau aux couleurs du jeu : fait) ; 3. caméra et
  vitesse, mode Sans fin (déjà faits) ; 4. optimisation mobile (allocations de l'interface : fait, 0 octet par image
  dans tous les menus) ; 5. décor : balises de bord de piste sur la piste générée (fait) ; 6. sons : souffle des
  rotations en l'air, signal du nouveau niveau du Sans fin (fait) ; bilan final rédigé.
- **Demande ajoutée** : donner aux riders des noms dans le style américain, comme dans Subway Surfers (voir
  « Décisions »).
- **Pour reprendre :** `git fetch origin nuit/2026-12-09` puis `git merge --ff-only FETCH_HEAD`, lire le « Bilan
  final » ci-dessous, puis « À tester dans Unity » (détail étape par étape) et « La suite ».
- **Pour tester dans Unity :** d'abord passer sur la branche `nuit/2026-12-09` (un `git pull` sur `nuit/2026-12-08`
  n'apporte rien) : marche à suivre et repères de la bonne version en tête de « À tester en priorité dans Unity ».

## Bilan final (fin du Temps 2)

Toutes les priorités de la consigne sont traitées et poussées sur `nuit/2026-12-09` (29 commits, détail dans « Fait,
commit par commit ») :

- **P1, corrections** : chute au départ, erreur de la Console (bug de Unity, pas notre code), aperçu blanc de Braise,
  rider visible la nuit, BOUTIQUE et PERSONNALISATION séparées ; noms américains des riders (Chase, Skye, Blaze, Nova).
- **Images** : les 25 images intégrées (import mobile Sprite + ASTC, tailles adaptées), chacune notée dans
  `CREDITS.md`.
- **P2, envie de rejouer** : REJOUER en moins de 2 s, cadeaux et coffres gratuits, missions et multiplicateur,
  route des sommets, collection et sets, « jus » de l'arrivée et des récompenses.
- **P3** : uGUI (déjà fait, vérifié), rideau aux couleurs du jeu entre les écrans, caméra, vitesse et mode Sans fin
  (déjà faits), optimisation mobile (0 octet alloué par image dans les menus), balises sur la piste générée, sons des
  rotations et du nouveau niveau.
- **Rien de faux** : PREMIUM, « + » des monnaies, AMIS, SNOWPARK, FREERIDE, effets, poses et suite de la route restent
  marqués « BIENTÔT » ; aucun paiement, aucune pub, aucun multijoueur simulé. Garde-fous : un jour manqué ne fait rien
  perdre, aucun compte à rebours pressant, aucune mission « joue N parties ».

Vérifié ici, sans Unity : compilation du jeu, de l'éditeur et des tests contre les DLL de Unity (0 avertissement),
185 tests de la simulation et 26 de l'interface au vert, écrans rendus et comparés avec l'outil d'aperçu, allocations
mesurées écran par écran, sons contrôlés sur spectrogramme.

### À tester en priorité dans Unity (ordre conseillé)

**Avant tout, passer sur la branche `nuit/2026-12-09`.** Le travail de cette nuit n'est pas sur `nuit/2026-12-08` :
un `git pull` sur cette branche-là n'apporte rien. Signes que Unity montre encore l'ancienne version : riders GLACIER,
BRAISE et AURORE, onglets Accessoires et Sac à dos marqués BIENTÔT, 133 tests dans le Test Runner.

1. Fermer Unity.
2. GitHub Desktop : *Fetch origin*, puis *Current branch* → `nuit/2026-12-09` (s'il propose de garder des
   modifications locales : *Leave my changes on nuit/2026-12-08*). Ou dans un terminal, dans le dossier du projet :
   `git fetch origin` puis `git checkout nuit/2026-12-09` ; si Git refuse à cause de « local changes » : `git stash`,
   puis relancer le `checkout`.
3. Rouvrir le projet et attendre la fin de l'import (25 nouvelles images). Inutile de régénérer la scène : sa seule
   nouveauté (les balises) s'ajoute toute seule. Quelques avertissements jaunes « A meta data file (.meta) exists but
   its asset … can't be found » sont normaux : ce sont les anciennes images remplacées, Unity fait le ménage tout seul.

Bonne version si : l'accueil montre les tuiles CADEAUX, MISSIONS et ROUTE ; PERSONNALISATION montre CHASE, SKYE, BLAZE
et NOVA, avec les onglets BONNETS et SACS À DOS disponibles ; le Test Runner compte 218 tests (185 de la simulation, 26 de
l'interface, 7 qui demandent Unity : `AccessoryMeshTests` et les 5 `Ground_…`).

1. **Ouvrir le projet** sur la branche et laisser recompiler : aucune erreur dans la Console ; le message « Balises de
   bord de piste ajoutées… » une seule fois (la scène se met à jour toute seule).
2. **Tests** : `Window > General > Test Runner`, onglet EditMode, `Run All` : 218 tests, tout au vert (sinon, copier
   le message).
3. **Départ** (P1a) : jouer FORÊT et NUIT en Descente et en Sans fin, puis ALPES : le rider part sans tomber.
4. **Une boucle complète** : JOUER → arrivée (tics du score, tampons, récompenses) → REJOUER (moins de 2 s) → MENU →
   CADEAUX, MISSIONS, ROUTE, COLLECTION, BOUTIQUE (essayage, achat confirmé), PERSONNALISATION.
5. **Passage d'écran** : bande bleu nuit et logo entre les pages, au départ d'une course et au retour au menu ; un
   double toucher ne fait qu'une navigation.
6. **Nuit** : `Paramètres > Jour / nuit > NUIT` : rider visible, projecteurs, balises éclairées.
7. **Sons** (son allumé) : souffles des rotations, signal du nouveau niveau en Sans fin, sons des récompenses.
8. **Téléphone** (build ou Unity Remote) : fluidité ; Profiler, colonne `GC Alloc` des menus à 0 B.

Le détail, étape par étape, est dans « À tester dans Unity » plus bas.

### Ce qui bloque

Rien ne bloque. Limite de cette session : Unity ne tourne pas ici. Le rendu 3D (balises, lumière de nuit, rider),
l'écoute des sons et les performances sur téléphone restent à voir dans Unity (liste ci-dessus).

### La suite (proposée)

- Musique d'ambiance et sons définitifs (calculés par code ou CC0), vibrations aux réceptions et aux chutes.
- Décor propre à chaque carte : banderoles et filets sur la piste générée, chalets, remontée mécanique au loin ;
  arche d'arrivée définitive.
- Panneaux de distance en Sans fin (500 m, 1 km…) ; réglage fin des cartes FORÊT et NUIT après essai en main.
- Mesures sur téléphones (processeur, carte graphique, mémoire) et réglage des qualités par appareil.
- Ce qui reste « BIENTÔT » (SNOWPARK, FREERIDE, effets, poses, comptes et amis, Premium) attend vos choix (services en
  ligne, vraie boutique) avant d'être rendu réel.

## Consignes du Temps 2 (recopiées de la demande, à respecter)

**Autonomie totale** : aucune question, aucune attente de validation, même pour un choix important. Décider, noter la
décision et sa raison dans ce journal, enchaîner. Ne jamais finir une réponse par une question.

Règles :

1. Travailler sur `nuit/2026-12-09`, créée depuis la dernière branche de nuit.
2. Petites étapes : vérifier la compilation, lancer les tests, commit et push après chaque amélioration. Ne jamais
   laisser le projet dans un état qui ne compile pas.
3. Une tâche qui échoue 3 fois : l'annuler proprement, la noter, passer à la suivante.
4. Tenir ce journal à jour après chaque commit (fait, reste, décisions, à tester dans Unity), pour qu'une autre session
   puisse reprendre.
5. Aucune fausse fonctionnalité : pas de vrai paiement, pas de pub, pas de multijoueur simulé. Ce qui n'est pas réel
   reste marqué « BIENTÔT ».
6. Intégrer les images : réglages d'import corrects (Sprite, compression mobile, tailles), puis remplacer l'interface
   provisoire. Noter chaque image dans `CREDITS.md`.

**Priorité 1 : bugs, à corriger avant tout le reste.**

- a. On tombe dès le départ d'une partie : trouver la vraie cause et la corriger. Pistes données : le joueur démarre à
  Y ≈ -4,37 (sous le terrain ?) ; le composant Player Controller est désactivé dans l'Inspector ; la piste Sans fin
  (vers X = 7000) n'est peut-être pas générée au moment de l'apparition ; Kill Height vaut -Infinity. Placer le joueur
  au départ avec un raycast vers le sol, ajouter 1 à 2 s d'immunité aux chutes au départ, écrire un test qui vérifie
  qu'on démarre posé au sol, pour chaque mode et chaque map.
- b. Thème nuit : on ne voit pas le personnage (silhouette noire), en jeu comme dans les menus. Lumière qui suit le
  rider (douce, de face, plus un contour lumineux de dos), bandes réfléchissantes sur la tenue, lampe frontale en
  option. Le rider doit toujours se détacher nettement du décor.
- c. Personnalisation : avec le rider « Braise », l'aperçu devient tout blanc (surexposé). Corriger l'éclairage et
  l'exposition de l'aperçu pour tous les riders, de jour comme de nuit.
- d. BOUTIQUE et PERSONNALISATION ouvrent la même page : deux écrans séparés.
  BOUTIQUE = acheter : offres du jour qui changent chaque jour, catégories, prix clairs, aperçu, bouton acheter ;
  uniquement avec les pièces et les gemmes gagnées en jeu, sans argent réel.
  PERSONNALISATION = équiper ce qu'on possède : riders, planches, accessoires, avec un aperçu 3D qu'on peut faire
  tourner.
- e. Erreur rouge « BeginImportAsyncTask called while OndemandScheduler was stopped » : vérifier si notre code éditeur
  la provoque. Si oui la corriger, sinon noter ici que c'est un bug de Unity.

**Priorité 2 : donner envie de rejouer.** S'inspirer des systèmes de rétention de Brawl Stars et de Subway Surfers,
sans copier leurs interfaces.

- Rejouer en un seul geste : bouton REJOUER énorme, retour en jeu en moins de 2 s.
- Récompenses quotidiennes : calendrier de 7 jours, récompense qui grandit chaque jour.
- Missions : 3 quotidiennes et des hebdomadaires. Les terminer fait monter un multiplicateur de score permanent.
- Route de progression (type « route des trophées ») : longue piste de récompenses visibles à l'avance, débloquées
  avec des points de progression. On voit toujours la prochaine récompense et la barre qui s'en approche.
- Coffres gratuits gagnés en jouant : contenu affiché AVANT l'ouverture, belle animation d'ouverture. Jamais de coffre
  payant ni de récompense aléatoire payante.
- Le « jus » partout : chiffres qui défilent, particules, petits tremblements, sons, écrans de montée de niveau, gros
  « NOUVEAU RECORD ! », effet « presque ! » quand on frôle son record, pastilles rouges sur les menus où quelque chose
  est à récupérer.
- Collection : compteur « 12/48 planches », sets à compléter avec une récompense bonus.
- Garde-fous obligatoires (cahier des charges) : rien qui punit le joueur s'il ne revient pas, pas de compte à rebours
  anxiogène, pas d'incitation à jouer de façon excessive. L'envie de revenir vient du plaisir, pas de la pression.

**Priorité 3 : ensuite, dans cet ordre.** Remplacer l'IMGUI par uGUI avec les images ; interface moins générique
(vraie identité visuelle, animations d'entrée et de sortie des écrans) ; caméra plus proche et vitesse plafonnée vers
70-90 km/h si ce n'est pas déjà fait ; mode Sans fin complet (segments procéduraux, difficulté progressive, combos
jusqu'à x10) ; plus de décor sur les pistes ; sons ; optimisation mobile. D'autres améliorations utiles sont permises
si elles respectent le cahier des charges. Déjà fait la nuit dernière, à compléter seulement : rendu uGUI (étape D),
caméra et vitesse (A), mode Sans fin (E).

**À la fin, ou en cas d'arrêt** : mettre à jour ce journal (fait commit par commit, à tester en priorité dans Unity et
comment, ce qui bloque, la suite) et tout pousser sur `nuit/2026-12-09`.

## Plan du Temps 2 (ordre prévu)

1. P1a : chute au départ (cause réelle, pose au sol par raycast, immunité de départ, test par mode et par map).
2. P1e : erreur de la Console (code éditeur à vérifier).
3. P1b : rider visible la nuit (lumière qui le suit, contour, bandes réfléchissantes, lampe frontale en option).
4. P1c : aperçu de la personnalisation surexposé.
5. P1d : BOUTIQUE et PERSONNALISATION séparées.
6. Images : récupération, traitement hors Unity (conversion, détourage d'un fond uni, recadrage selon l'usage, tailles
   mobiles) vers `Resources/UI`, réglages d'import automatiques, `CREDITS.md`, puis remplacement de l'interface
   provisoire.
7. P2, dans l'ordre de la liste ci-dessus.
8. P3.

## Fait, commit par commit

| # | Commit | Contenu |
|---|---|---|
| 1 | `a5b4d2e` | Temps 1 : branche créée, journal de la nuit 1 archivé, liste des 25 images et dossier de dépôt |
| 2 | `c54a8fa` | 20 images reçues rangées dans le dossier de dépôt ; noms des riders prévus |
| 3 | `719c271` | 5 dernières images (logo, fonds du menu, cartes Sans fin et Descente) |
| 4 | `c8040ad` | P1a : chute au départ corrigée (collider des segments, neige de secours, pose au sol par raycast, immunité, tests) |
| 5 | `2da0a00` | P1e : erreur « BeginImportAsyncTask… » vérifiée : bug de Unity, notre code n'en est pas la cause |
| 6 | `606e75f` | P1c : aperçu tout blanc de Braise corrigé (normales nulles du revers du bonnet) + test des accessoires |
| 7 | `a2f4bf5` | P1b : rider visible la nuit (lumière qui le suit, contour, bandes réfléchissantes, lampe frontale en option) |
| 8 | `03b5072` | P1d, 1/3 : accessoires séparés des riders, offres du jour (logique et tests), noms Chase / Skye / Blaze / Nova |
| 9 | `5abf7fa` | P1d, 2/3 : vignettes des 11 accessoires (Blender), icônes étiquette, boutique, 360°, glisser, bonnet |
| 10 | `23c6b85` | P1d, 3/3 : écrans BOUTIQUE et PERSONNALISATION séparés, essayage, achat confirmé, rider qu'on fait tourner |
| 11 | `80365ff` | Images, 1/3 : 25 images préparées (script), import Sprite + ASTC, CREDITS ; logo, monnaies, cartes, 3 planches |
| 12 | `321f22d` | Images, 2/3 : fonds illustrés derrière le rider 3D (accueil jour et nuit, boutique, personnalisation), ombre sous la planche, fond de l'écran de fin |
| 13 | `2cf49c9` | Images, 3/3 : trophée illustré devant le compte des SUCCÈS, ligne « Illustrations » dans les CRÉDITS du jeu |
| 14 | `1f77148` | P2, 1/6 : REJOUER en moins de 2 s (départ court de 1 s, très grand bouton animé) |
| 15 | `5ecd42b` | P2, 2/6 (logique) : récompenses, coffres gratuits au contenu connu d'avance, calendrier de 7 jours, 13 tests |
| 16 | `e2a58ec` | P2, 2/6 (écrans) : page CADEAUX, tuile de l'accueil avec pastille rouge, ouverture animée des coffres, particules |
| 17 | `fef2f52` | P2, 3/6 (logique) : missions du jour et de la semaine, multiplicateur de score permanent (x1 → x3), 13 tests |
| 18 | `3da0944` | P2, 3/6 (écrans) : page MISSIONS, tuile avec pastille, multiplicateur en course et à l'arrivée, en-têtes 4:3 |
| 19 | `2c2d80b` | P2, 4/6 (logique) : route des sommets, flocons gagnés en jouant, 30 paliers, icône flocon, 7 tests |
| 20 | `c99aede` | P2, 4/6 (écrans) : page ROUTE, tuile avec pastille, flocons et palier atteint sur l'écran de fin, 1 test |
| 21 | `e5c2c22` | P2, 5/6 (logique) : 7 sets de la collection (chaque objet dans un set), récompense bonus, 7 tests |
| 22 | `12a4322` | P2, 5/6 (écrans) : page COLLECTION, carte et pastilles, objet manquant ouvert en boutique, titres 4:3 |
| 23 | `54ce967` | P2, 6/6 : le « jus » (6 sons de récompense, NOUVEAU RECORD, PRESQUE !, montée de niveau), 1 test |
| 24 | `55c1d28` | P3, 1 : rideau de passage entre les écrans (aller, retour, départ de course), son de passage |
| 25 | `9fdf624` | P3, 2 : optimisation mobile, plus aucune allocation par image dans les menus (968 → 0 octet), 2 tests |
| 26 | `4e03981` | P3, 3 : balises orange et noires de bord de piste sur la piste générée (Sans fin, FORÊT, NUIT), 1 test |
| 27 | `c542b7f` | P3, 4 : sons, souffle à chaque demi-tour en l'air, signal du nouveau niveau en Sans fin, 1 test |
| 28 | `77bcc99` | Bilan final du Temps 2 : journal (fait, à tester en priorité, ce qui bloque, la suite), feuille de route |
| 29 | (ce commit) | Journal : passer sur la branche `nuit/2026-12-09` avant de tester, repères de la bonne version (218 tests) |

## P1a : chute au départ (diagnostic et correction)

**Ce que montrent les captures** (FORÊT, Sans fin, de nuit) :

- Au menu, le rider est posé sur la neige : Y = -0,375 à Z = 8, incliné de 4,6° (la pente du départ). Le raycast du
  départ a donc trouvé la neige.
- En course, à 6,4 s : Y = -4,37 à Z = 15,2, à plat (en l'air), 2 vies perdues, record de la carte 11 points pour 12 m.
  La neige est à -1,0 m à cet endroit : le rider est 3,4 m dessous.
- Les chiffres collent exactement à une **chute libre dès le départ, recommencée à chaque réapparition** : chute
  d'environ 1,2 s jusqu'à 12 m sous la neige (sortie de piste), réapparition 1,6 s plus tard au point de départ, et ainsi
  de suite. 6,4 s correspond à 0,7 s après la 2e réapparition. Le compteur (35 km/h) affiche bien la vitesse d'un rider
  en l'air.
- La Descente des ALPES (piste faite à la main) marche : 11 descentes terminées, 13,7 km. Seule la piste générée
  (Sans fin de toutes les cartes, Descentes FORÊT et NUIT) est touchée, et elle ne l'a jamais été que par ce chemin.

**Conclusion** : sur la piste générée, les raycasts du rider ne trouvent plus la neige après le départ, alors qu'ils la
trouvaient au menu, dans l'image même où les segments venaient d'être construits. Ce qui distingue la piste générée de
la piste faite à la main : ses segments sont des objets recyclés dont le collider recevait son maillage **pendant que
l'objet était inactif**, puis l'objet était activé. C'est la cause la plus probable ; Unity n'étant pas disponible ici,
elle n'a pas pu être observée directement.

Les autres pistes ont été vérifiées et écartées : ordre des sommets (faces vers le haut, comme la piste des Alpes),
couches et masques (« Everything »), aucun objet de la piste marqué obstacle, aucun script qui déplace ou désactive les
segments, aucun réglage de la physique modifié par le projet, simulation sans Unity correcte (aucune chute).
Le Player Controller désactivé au menu est voulu : le rider est tenu immobile au départ, et il est réactivé au top
départ (la capture en course le montre coché). Kill Height = -Infinity est voulu sur la piste générée, qui descend
sans fin ; la sortie de piste y est surveillée par le jeu.

**Corrections (plusieurs protections indépendantes)** :

1. Collider des segments : maillage donné une fois l'objet actif et placé, vidé quand le segment retourne à la réserve,
   puis `Physics.SyncTransforms()` avant les raycasts suivants (`EndlessTrack.AttachCollider`, `SyncColliders`).
2. Neige de secours : sur la piste générée, le sol du rider est le raycast Unity, plus la neige calculée par la
   fonction de hauteur de la piste (`CourseGround`, code pur). Si le raycast passe là où la neige devrait être sans
   rien toucher, la neige calculée le remplace (`RiderGroundProbe`) : le rider ne peut plus traverser la piste. Coût
   mesuré : 3,5 µs par rayon (moins de 0,1 ms par image). La caméra s'en sert aussi pour ne jamais passer sous la neige.
3. Départ posé par raycast vers le sol (`EndlessTrack.GroundPoint`), avec la neige calculée si le raycast ne la trouve
   pas.
4. Immunité de 1,5 s après chaque départ et chaque réapparition (`SnowboardPhysicsConfig.RespawnImmunity`) : ni choc,
   ni obstacle, ni réception ratée ne font tomber.
5. Filet de sécurité : un rider passé sous la neige est reposé dessus, sans chute ni vie perdue (au lieu de tomber
   jusqu'à 12 m plus bas).
6. Diagnostic : chaque fois que la neige de secours sert, la Console l'écrit (au plus toutes les 20 s) avec l'état du
   segment concerné (actif ou non, collider, maillage, bornes, `Collider.Raycast`). C'est ce message qui confirmera
   la cause dans Unity.

**Tests** :

- Sans Unity (`dotnet test Tools/SimulationTests`) : pour chaque carte et chaque mode joués sur la piste générée
  (ALPES Sans fin, FORÊT Sans fin et Descente, NUIT Sans fin et Descente), le rider est posé sur la neige au départ, y
  reste 4 s sans chute ni passage sous la neige, et de même après une réapparition. Plus : rayons contre la neige
  calculée, immunité (choc ignoré puis de nouveau actif, réception très dure sans chute pendant l'immunité).
- Dans Unity (Test Runner, EditMode, `SnowRush.Unity.Tests`) : pour les mêmes cartes et modes, un raycast Unity
  trouve la neige sous le départ juste après la construction, après un pas de physique et après le recyclage des
  segments. Ces tests ne tournent que dans Unity : c'est eux qui vérifient la cause.

## P1e : erreur « BeginImportAsyncTask called while OndemandScheduler was stopped »

**Verdict : bug de Unity, pas notre code. Rien à corriger de notre côté.**

- Le message vient du planificateur des processus d'import de Unity (« OnDemandScheduler », celui des Asset Import
  Workers) : une demande d'import arrive pendant que ce planificateur est arrêté, c'est-à-dire pendant un
  rechargement des scripts.
- Notre code éditeur ne demande aucun import à ce moment-là :
  - les deux scripts lancés au chargement (`RiderSceneRepair`, `SettingsPresetUpgrader`) ne font que s'abonner ;
    leur travail se fait après le rechargement, et jamais en Play Mode ;
  - les imports (`ImportAsset`, `SaveAndReimport`, `CreateAsset`) ne se font que dans les commandes du menu
    Snow Rush (génération de la scène, outils du rider), ou si le modèle du rider a disparu de la scène ;
  - le réglage d'import des images (`UiTextureImporter`) ne fait que régler l'import en cours ;
  - aucun script du jeu ne charge d'asset en mode édition (`OnValidate` et `OnEnable` ne chargent rien) ;
  - pas de `[InitializeOnLoadMethod]`, `[DidReloadScripts]` ni `AssemblyReloadEvents`.
- Le même message est déjà signalé à Unity : après un rechargement des scripts quand un élément est sélectionné dans
  la fenêtre Systems (paquet Entities), et une variante après la création d'un script IComponentData, notée comme
  régression de Unity 6.5. Notre projet n'utilise pas Entities : c'est le même défaut interne, déclenché ailleurs.
- Sans effet constaté sur le jeu : les 10 captures le montrent en bas de la fenêtre pendant que le jeu tourne.
  Il y reste parce que c'est le dernier message écrit (le jeu n'écrit presque rien dans la Console).

**Pour le vérifier** : cliquer sur l'erreur dans la Console. La pile d'appels, en bas, ne cite aucun fichier
`Assets/SnowRush/…`. Si elle en cite un, me copier la pile : ce verdict serait à revoir.

**S'il gêne** (facultatif, non vérifié ici) : mettre Unity à jour vers le dernier correctif 6.6, ou essayer de
décocher Edit > Project Settings > Editor > Asset Pipeline > « Parallel Import » (imports un peu plus lents).

## P1c : aperçu de Braise tout blanc

**Ce n'était pas un réglage d'exposition.** La capture montre un écran blanc avec un vignettage, et une seule forme
noire : une bande courbe, à la place du revers du bonnet de Braise. Braise est le seul rider qui porte le bonnet.

**Cause** : les normales du revers du bonnet étaient toutes nulles (203 sur 203). Elles étaient calculées par
différences sur une bande de quelques millimètres ; leur produit valait environ 1e-7, sous le seuil de
`Vector3.normalized` (1e-5), qui rend alors un vecteur nul. URP normalise la normale à chaque pixel : 0/0 donne un
NaN. Le bloom remplace ce NaN par sa valeur maximale (65 472) et l'étale sur tout l'écran : tout devient blanc, sauf
les pixels NaN eux-mêmes, qui restent noirs (la bande du revers).

**Correction** : dérivées au lieu de simples différences, et normalisation sans seuil, avec un repli si la normale
est vraiment nulle (`RiderAccessoryMeshes`). Recalcul hors Unity : 0 normale invalide. Les autres maillages faits par
code ont été relus : aucun autre calcul de normale de ce type. Test Unity ajouté (`AccessoryMeshTests` : bonnet et
sac à dos n'ont que des normales unitaires).

L'éclairage de l'aperçu de nuit (rider sombre sur fond sombre) est traité avec P1b : la lumière qui suit le rider
sert aussi dans les menus.

## P1b : rider visible la nuit

**Cause** : la nuit, les projecteurs de piste ne sont pas de vraies lumières. Leurs flaques de lumière sont calculées
dans le shader de la neige (variables globales `_FloodLights`…), pour ne rien coûter sur mobile. Le rider ne reçoit
donc que la lune (intensité 0,4) et une ambiance très sombre : silhouette noire sur une neige éclairée, en course comme
dans l'aperçu des menus.

**Correction** : nouveau composant `RiderLighting`, ajouté au rider au lancement (comme les tenues, donc sans
régénérer la scène). Quatre aides, qui s'allument progressivement avec la nuit (entre 35 % et 70 % de nuit, réglage
« Night Ramp ») :

1. **Lumière qui suit le rider** : lumière ponctuelle douce placée entre la caméra et lui (1,8 m vers la caméra,
   0,9 m au-dessus du buste, 0,5 m sur le côté) : la face que voit le joueur est toujours éclairée. Elle n'éclaire que
   le rider (masque de calque : rider, planche et accessoires passent sur le calque « Rider » s'il existe, sinon sur
   le calque 30). Intensité 5 la nuit. Dans les menus, elle sert aussi de jour, faiblement (0,6), pour un aperçu
   lisible ; en course de jour, elle est éteinte.
2. **Contour lumineux** bleuté sur le bord de la silhouette, vu depuis la caméra : il détache le rider du fond, de dos
   en course comme de face dans les menus.
3. **Bandes réfléchissantes** : peintes sur les 4 tenues (gris clair : avant-bras, bas des jambes, dos de la veste,
   arrière du casque) et allumées la nuit, plus vives quand elles font face à la caméra, comme un catadioptre. Les
   sangles du sac à dos s'allument aussi. Contour et bandes viennent d'un petit shader additif
   (`Resources/Shaders/RiderNightGlow.shader`, « SnowRush/Rider Night Glow ») ajouté comme deuxième matériau du
   corps, avec un masque (`Resources/Riders/rider_reflective_mask.png`, importé sans conversion sRGB).
4. **Lampe frontale** (Paramètres > « Lampe frontale », activée par défaut) : boîtier sur le casque (devant le bonnet
   pour Blaze), vitre allumée et faisceau sur la neige devant le rider (projecteur qui éclaire tout sauf le rider). Au
   niveau BASSE, la vitre s'allume mais sans faisceau : une lumière de plus sur toute la neige coûte cher sur mobile.

Coût : de jour en course, tout est éteint. La nuit, une lumière limitée au rider (portée 6 m), une passe additive sur
son corps, et le faisceau de la lampe en MOYENNE et HAUTE. Aucune ombre ajoutée.

Textures : les 4 tenues ont été régénérées avec les bandes (`Tools/ArtGen/generate_rider_outfits.py`). Kaki (Chase)
utilisait la texture d'origine du modèle ; il a maintenant la sienne dans `Resources/Riders`, avec les bandes. Les
vignettes des riders ont été régénérées.

Aperçu hors Unity : [`docs/images/RiderNight_Preview.png`](images/RiderNight_Preview.png), un rendu Blender qui
reproduit l'éclairage URP de nuit (en course et dans le menu, avant et après). Script :
`Tools/ArtGen/render_night_preview.py`.

**Limites connues** (non vérifiables ici, à regarder dans Unity) :

- URP ne respecte le masque de calque d'une lumière qu'en rendu « Forward », celui du renderer créé par le projet.
  En « Forward+ », la lumière qui suit le rider éclairerait aussi la neige autour de lui (un halo doux, sans gravité).
- Le calque 30 est pris s'il n'existe pas de calque « Rider ». S'il sert déjà à autre chose, nommer un calque libre
  « Rider » : le code le prend automatiquement.

## P1d : BOUTIQUE et PERSONNALISATION séparées

**Avant** : les deux boutons du menu ouvraient la même page (la personnalisation, où l'on achetait et équipait).

**Partage des rôles** :

- BOUTIQUE = acheter, uniquement avec les pièces et les gemmes gagnées en jeu : offres du jour, catégories (riders,
  planches, bonnets, sacs à dos), prix clairs, essai sur le rider, bouton acheter.
- PERSONNALISATION = équiper ce qu'on possède (riders, planches, bonnets, sacs à dos), rider en 3D qu'on fait tourner
  au doigt.

**1/3, logique (code pur, testé sans Unity)** :

- **Accessoires séparés des riders** (`AccessoryCatalog`) : 6 bonnets et 5 sacs à dos, qui se portent avec n'importe
  quel rider. Le bonnet de Blaze et le sac de Nova sont leurs accessoires « signature » : offerts quand on débloque le
  rider, mis quand on l'équipe, puis remplaçables ; ils ne se vendent pas seuls. Les 9 autres s'achètent (400 à
  1 400 pièces, ou 50 et 60 gemmes pour les deux épiques), certains à partir d'un niveau.
- **Tenue complète** (`RiderLook` : rider, bonnet, sac) : équipée dans le profil, essayée en boutique, appliquée au
  modèle 3D par `RiderOutfit.Apply(look)`.
- **Sauvegardes** : format version 2. Une ancienne sauvegarde reçoit les accessoires des riders déjà débloqués, et le
  rider équipé garde les siens (Blaze garde son bonnet).
- **Objets vendus** (`Shop`) : planches et riders payants, accessoires vendus seuls, avec une clé unique
  (`board:toxic`, `rider:glacier`, `acc:bonnet_or`).
- **Offres du jour** (`DailyShop`) : 3 objets à prix réduit, tirés au premier passage de la journée parmi ce que le
  joueur peut acheter (pas encore à lui, niveau atteint), si possible un de chaque famille. Remise de 30 à 40 % pour
  l'offre vedette, 15 à 25 % pour les deux autres, prix arrondis à 10 pièces (ou à la gemme). Gardées dans le profil
  jusqu'au lendemain : en acheter une ne change pas les autres. Elles changent à minuit (date du téléphone).
- **Noms des riders** : Chase, Skye, Blaze, Nova (identifiants inchangés : `kaki`, `glacier`, `braise`, `aurore`).
- 15 tests ajoutés (`ShopTests`) : catalogues, accessoires offerts et non vendus, achat et port par emplacement,
  migration des sauvegardes, offres stables dans la journée, variées, différentes d'un jour à l'autre, seulement
  achetables, payées au prix réduit, arrondis des prix.

Pour cette étape, l'écran de personnalisation existant est seulement adapté (il montre les nouveaux noms et Blaze avec
son bonnet) ; les deux nouveaux écrans arrivent à l'étape 3.

**2/3, images** :

- Vignettes des 11 accessoires, seuls, de trois quarts, fond transparent (`Resources/UI/Accessories/acc_<id>.png`,
  256 × 256), rendues avec Blender : `python Tools/ArtGen/generate_rider_outfits.py --renders-only --accessories`.
  Les couleurs sont relues dans `AccessoryCatalog.cs` : une seule source, le jeu et les vignettes ne peuvent pas
  diverger. Bonnets lissés comme dans le jeu (la vignette de Blaze en profite).
- Icônes ajoutées : étiquette de prix (offres), boutique, 360° (aperçu qui tourne), glisser, et un bonnet dessiné pour
  le projet (absent des Material Icons). Rendues seules : `node Tools/UiArt/render.js Icons/ico_<nom>.png`.
- Import : dossier `Resources/UI`, donc mêmes réglages automatiques que le reste de l'interface.

**3/3, les deux écrans** :

- **Menu principal** : BOUTIQUE ouvre la boutique, PERSONNALISATION la personnalisation : deux pages distinctes
  (`MenuPage.Shop`, `MenuPage.Customize`), avec le même cadrage du rider au centre.
- **BOUTIQUE** (`ShopScreen`) : rayons à gauche (Offres du jour, Riders, Snowboards, Bonnets, Sacs à dos), rider au
  centre, panneau à droite.
  - Offres du jour : 3 cartes (image, famille, rareté, remise en biais, ancien prix barré, nouveau prix, ACHETER),
    « Nouvelles offres chaque jour » sans compte à rebours, et le rappel « Pièces et gemmes se gagnent en jeu. Aucun
    achat en argent réel. ». Pastille rouge sur le rayon, vue depuis les autres rayons : offres encore à prendre.
  - Rayons : tout ce qui est en vente, prix en pièces ou en gemmes, niveau requis (cadenas), « À TOI » pour ce qui est
    déjà acheté, compteur « à toi 1/3 ». Fiche en bas : nom, rareté, description, équipement fourni (riders), ACHETER
    avec le prix. Grille adaptée au nombre d'objets (peu d'objets : grandes cases).
  - Essayage : toucher un objet le montre sur le rider (rider, planche, bonnet et sac s'additionnent) ; « MA TENUE »
    remet l'équipement réel ; en sortant de la page, le rider reprend son équipement.
  - Achat : fenêtre de confirmation (image de l'objet, prix, ancien prix barré pour une offre, ANNULER / ACHETER), puis
    « Nouveau dans ta collection : … » et un éclat doré ; le bouton devient ÉQUIPER. Sans assez de monnaie, le bouton
    reste touchable et dit combien il manque et comment en gagner.
- **PERSONNALISATION** (`CustomizeScreen`) : seulement ce qu'on possède. Toucher un objet l'équipe (sauvegardé tout de
  suite, petit rebond de la case) ; « AUCUN » retire le bonnet ou le sac ; compteur par rayon (« 2/6 ») et carte
  COLLECTION au total ; case « + N EN BOUTIQUE » qui ouvre la boutique sur le bon rayon ; fiche de l'objet porté
  (« Offert avec Blaze » pour un accessoire signature). Effets et Poses restent BIENTÔT.
- **Rider qu'on fait tourner** (`ShowcaseTurntable`) : glisser le doigt dans la zone du rider le fait tourner sur
  lui-même, avec un peu d'élan au lâcher ; l'aide « Glisse pour faire tourner » s'efface au premier geste ; le rider
  revient de face en quittant la page. Nouveau geste du canevas : `UiCanvas.Drag` (le doigt reste à la zone jusqu'à ce
  qu'il se lève ; les boutons gardent la priorité).
- **Fenêtres** : la confirmation devient générique (`FrontEnd.Confirm`, `ConfirmPurchase`) ; la réinitialisation de
  la progression l'utilise aussi.
- **« + » des pastilles de pièces et de gemmes** : il explique comment les gagner (il annonçait des packs « bientôt »).
- **Correctif** : un appui très bref (posé et levé dans la même image) ne déclenche plus deux boutons superposés (le
  bouton ACHETER posé sur une carte d'offre).
- **Tests** : 6 tests d'interface (`UiCanvasInputTests` : glisser, doigt pris par un bouton, page changée, appui bref,
  grille ; compteur « 3/12 ») et 1 test de collection (`ShopTests`). Écrans vérifiés en aperçu hors Unity : offres,
  essai, confirmation, achat, rayons, joueur débutant sans assez de pièces, personnalisation.

## Images : préparation et import

**Script** : `python3 Tools/UiArt/import_incoming.py` relit `Art/Incoming` et écrit dans `Resources/UI` (liste
complète, image par image, dans [`CREDITS.md`](../CREDITS.md)) :

- détourées (`.webp`) : marges transparentes retirées ; icônes (pièce, gemme, cadeau, missions, trophée) en carré
  256 px, coffres en carré 512 px avec **le même cadrage pour le coffre fermé et le coffre ouvert** (pas de saut à
  l'ouverture), logo 768 px de large ; réduction en alpha prémultiplié (pas de liseré sombre autour des formes) ;
- planches : vignette 200 × 720 (même cadre que les planches dessinées) et **texture du dessus de la planche 3D
  « déroulée » sur sa forme** : chaque ligne du dessin, de carre à carre, est étirée sur la largeur de la planche du
  jeu (`BoardMesh`), pour que les liserés suivent exactement les bords ;
- opaques (`.jpg`) : fonds, cartes des pistes et des modes **copiés sans recompression** (l'interface les recadre en
  remplissage centré) ; cartes larges de l'accueil (`card_*_wide`) recadrées sur le rider, la Descente et le Sans fin
  ayant leur rider loin du centre.

**Import Unity** (`Editor/UiTextureImporter.cs`, posé à chaque import, les `.meta` n'étant pas versionnés) : type
Sprite (cadre plein), mipmaps, bords non répétés ; sur Android et iOS, ASTC 4×4 pour les images détourées (bords
nets), 6×6 pour les illustrations opaques et les textures de planche ; taille maximale 2048 (aucune image ne la
dépasse : les tailles sont réglées par le script). Les originaux d'`Art/Incoming` sont importés en 512 px sans
mipmaps : ce sont des sources, jamais chargées par le jeu. Version du réglage passée à 2 : Unity réimporte les images
déjà importées.

**Remplacés dans l'interface** : logo (accueil, écran de fin), pièce et gemme (partout), cartes des modes (écran des
modes ; version large sur la carte de l'accueil), cartes des pistes (dont GRAND SOMMET, grisée avec cadenas), cartes
SNOWPARK et FREERIDE (BIENTÔT, grisées avec cadenas), planches Gold Rush, Éclair et Minuit (vignettes, boutique,
planche 3D). `make_ui_art.py` ne dessine plus ce que les images remplacent (sinon le relancer les écraserait).
Restent pour la suite : fonds d'écran (images 2/3), coffres, cadeau, missions, trophée et fond des récompenses (P2).

## Images 2/3 : fonds derrière le rider 3D

Dans les menus, le rider reste **le vrai rider 3D** (tenue, planche, rotation au doigt) ; derrière lui, l'image
illustrée remplace le décor 3D :

| Page | Image | Point d'appui (pieds du rider) |
|---|---|---|
| Accueil et autres pages du menu, de jour | `bg_menu_day` | la neige au premier plan, au centre |
| Les mêmes, de nuit (réglage Jour / nuit, heure réelle) | `bg_menu_night` | idem |
| BOUTIQUE | `bg_shop` | le plancher du chalet, devant le comptoir |
| PERSONNALISATION | `bg_customize` | l'estrade, à gauche de la grille |
| Écran de fin (Descente et Sans fin) | `bg_results` | (fond de l'interface, pas de rider) |

**Comment** (`Camera/ShowcaseBackdrop.cs`, shader `Resources/Shaders/ShowcaseBackdrop.shader`) :

- l'image est une plaque attachée à la caméra, loin derrière le rider, à la taille exacte du champ de vision ;
  cadrée en remplissage (comme `UiFit.Cover`), puis glissée (et grossie de 20 % au plus pour l'estrade) pour que son
  point d'appui tombe sous la planche, où qu'elle soit à l'écran (les pages vitrines décalent le rider à gauche) ;
- la caméra ne rend plus que le calque du rider (`RiderLighting.RiderLayer`, déjà utilisé par sa lumière) et ne
  dessine plus le ciel : le décor 3D, invisible, ne coûte plus rien dans les menus ;
- une ombre douce, dans le plan de la planche, pose le rider sur le sol de l'image ;
- le post-traitement est coupé pendant ce temps (`QualityVolumes.Suspended`) : l'image garde ses couleurs
  (le tonemapping ACES et l'exposition de la nuit la terniraient) ;
- tout est rétabli dès qu'on lance une course (et à l'écran de fin, où l'on voit l'arrivée en 3D, sous
  `bg_results` en fondu, assombri pour la lecture des chiffres).

Sans le shader, un avertissement est écrit dans la Console et les menus gardent le décor 3D (rien ne casse).

## Images 3/3 : dernières images

- Page SUCCÈS : le trophée illustré devant le compte (« 5/14 ») ; `UiKit.Header` accepte une image devant son
  sous-titre.
- Page CRÉDITS du jeu : nouvelle ligne « Illustrations » (logo, fonds, cartes, icônes illustrées, trois planches :
  créés pour le projet), texte un peu resserré pour que les 7 lignes tiennent dans le panneau.
- **Gardées pour P2**, qui crée les écrans où elles servent : `gift` (calendrier de 7 jours), `missions` (missions),
  `trophy` (route des trophées), `chest_closed` et `chest_open` (coffres gratuits), `bg_rewards` (écran des
  récompenses). Elles sont déjà prêtes et importées.

## P2 : donner envie de rejouer

### 1/6 : REJOUER en moins de 2 s

- REJOUER (écran de fin) et RECOMMENCER (pause) lancent un **départ court** : compte à rebours de 1 s
  (`DescentGame.replayCountdownSeconds`) au lieu de 3 s depuis le menu ; le rider est replacé au départ et la caméra
  s'y recale dans la même image. Un toucher → en course 1 s plus tard.
- Pendant ce départ court, le rappel des commandes n'est pas affiché (on vient de jouer).
- Écran de fin : REJOUER devient le plus gros bouton (640 × 148, texte 86, légère pulsation), MENU plus petit à côté.

### 2/6 : récompenses, coffres gratuits, calendrier de 7 jours

**Logique** (`Simulation/Rewards.cs`, testée par `RewardsTests`) :

- `Reward` : pièces, gemmes, objet de la boutique ou coffre. `Rewards.Grant` la donne ; un objet déjà possédé devient
  la moitié de son prix (dans sa monnaie), jamais rien de perdu.
- **Coffres gratuits** (`Chests`) : le contenu est **tiré au moment où le coffre est gagné** et rangé avec lui dans le
  profil (`PlayerProfile.Chests`) : l'écran le montre avant l'ouverture. Commun : 150 à 250 pièces et 2 gemmes ;
  rare : 300 à 450 pièces, 6 gemmes et un objet commun qu'on n'a pas ; épique : 600 à 800 pièces, 15 gemmes et un
  objet rare qu'on n'a pas. L'objet est pris jusqu'à deux niveaux au-dessus du sien, jamais deux fois dans des
  coffres non ouverts ; s'il n'y a plus rien à offrir, plus de monnaie. Ouverture immédiate (aucune attente, aucun
  paiement).
- **Calendrier** (`DailyGifts`) : 100 pièces, 150 pièces, 7 gemmes, 300 pièces, 12 gemmes, coffre rare, coffre épique.
  Un cadeau par jour (date du téléphone, comme les offres du jour). **Un jour manqué ne fait rien perdre** : le
  calendrier reprend où on l'a laissé. Après le 7e, une nouvelle semaine. Le premier cadeau attend dès le premier
  lancement.

**Écrans** :

- Accueil : tuile illustrée **CADEAUX** au-dessus de la carte du mode, avec **pastille rouge** (cadeau du jour +
  coffres à ouvrir) ; le cadeau se balance doucement quand quelque chose attend. Les deux places à côté sont pour
  MISSIONS et ROUTE (étapes 3 et 4).
- Page **CADEAUX** (`RewardsScreen`) sur le fond « bg_rewards » : les 7 jours (reçus cochés, celui du jour mis en avant,
  « DEMAIN » pour le suivant), grand bouton RÉCUPÉRER ; sinon une phrase calme (« Le suivant t'attendra demain, ou au
  prochain jour où tu joues »), jamais de minuteur. En dessous, **MES COFFRES** avec le contenu de chacun et OUVRIR.
- Plein écran de récompense (`RewardOverlay`) : coffre fermé posé sur le sommet du fond, **contenu affiché avant
  l'ouverture**, OUVRIR ou PLUS TARD ; à l'ouverture il tremble de plus en plus, s'ouvre dans un éclair, confettis,
  pièces et gemmes jaillissent, les tuiles du contenu sautent l'une après l'autre et les nombres défilent ; SUPER !
  ferme. Toucher l'écran pendant le tremblement passe à l'ouverture. La récompense est déjà donnée et sauvegardée
  avant l'animation.
- Particules d'interface (`UiParticles`) : confettis, étincelles, pièces et gemmes, réservoir fixe sans allocation.

### 3/6 : missions et multiplicateur de score permanent

**Logique** (`Simulation/Missions.cs`, testée par `MissionsTests`) :

- 12 modèles de missions : pièces, figures, backflips, frontflips, combo, score d'une partie, descentes terminées,
  descentes sans chute, distance d'une traite en Sans fin, distance totale, vitesse, rotation. Certaines
  s'additionnent d'une partie à l'autre (pièces, figures, distance totale…), d'autres se réussissent en une partie
  (combo, score, vitesse…). Textes au tutoiement : « Ramasse 100 pièces », « Atteins un combo x5 ».
- **3 missions du jour** (facile, moyenne, difficile) et **3 de la semaine** (du lundi au dimanche), tirées d'après la
  date : les mêmes pour tout le monde ce jour-là, trois modèles différents.
- Elles avancent toutes seules à chaque partie (`PlayerProfile.ApplyRun` → `Missions.Track`), même une partie
  quittée en cours (comme les pièces). Les missions terminées pendant une partie sont listées dans `RunRewards`.
- Récompense (`Missions.Claim`) : 60, 90 ou 120 pièces (jour), 300 pièces et 5 gemmes (semaine), **et +0,1 au
  multiplicateur de score permanent**, de x1 jusqu'à **x3** (20 missions). Il ne baisse jamais.
- Le multiplicateur s'applique à **tous** les points d'une partie (figures, distance, pièces, bonus de temps) :
  `ScoreTracker.ScoreMultiplier`, réglé au départ de chaque partie. Calcul en dixièmes (aucune erreur d'arrondi, les
  demi-points ne se perdent pas).
- Les missions du jour sont tirées à l'ouverture du menu et juste avant d'enregistrer une partie
  (`DescentGame.ApplyToProfile`), pour qu'une partie à cheval sur minuit compte pour le jour nouveau.
- **Rien n'est perdu** : une mission terminée mais pas encore récupérée reste jusqu'à ce qu'on la récupère, même
  après des semaines d'absence. Les autres sont simplement remplacées par celles du jour.
- Garde-fous : aucune mission « joue N parties » ; objectifs réglés sur les vrais chiffres du jeu (vitesse maximale
  85 km/h en Descente, environ 150 pièces sur la piste, 30 points par seconde d'avance) : une mission du jour se fait
  en une à trois parties ; pas de compte à rebours.

**Écrans** :

- Accueil : tuile illustrée **MISSIONS** à côté de CADEAUX, **pastille rouge** = missions terminées à récupérer.
- Page **MISSIONS** (`MissionsScreen`, fond « bg_rewards ») : en haut, le **multiplicateur** en grand (x1,4) et ses
  20 crans de x1 à x3 (« Chaque mission récupérée : +0,1 à tous tes points, pour toujours ») ; en dessous, deux
  colonnes DU JOUR et DE LA SEMAINE. Chaque mission : icône, texte, barre de progression (« 32 / 65 km/h »,
  « 1,2 km / 3,5 km »), récompense (pièces, gemmes, +0,1). Terminée : carte dorée qui palpite et grand bouton
  RÉCUPÉRER ; récupérée : cochée, en grisé. « Nouvelles missions chaque jour / chaque lundi », sans minuteur.
- Missions des jours passés terminées mais pas récupérées : **une seule bande** en haut de la colonne (« 2 missions
  terminées les jours passés », total des pièces et « +0,2 »), tout se récupère d'un toucher (`Missions.ClaimAll`).
- Récupérer → plein écran « MISSION RÉUSSIE ! » (ou « MISSION DE LA SEMAINE ! ») avec le texte de la mission : pièces
  (et gemmes) qui défilent, puis le **multiplicateur qui passe de x1,4 à x1,5** dans sa propre tuile, étincelles dorées.
- En course : petite étiquette jaune « x1,4 » à côté de SCORE (seulement au-dessus de x1).
- Écran de fin : étiquette « SCORE x1,6 » à côté du combo et du bonus de temps (si la place le permet) ; dans
  RÉCOMPENSES, les missions terminées pendant la partie (« Mission : Atteins 65 km/h », « À RÉCUPÉRER »), puis les
  succès, trois lignes au plus et « + N autres ».
- En-têtes des pages (tous les écrans) : sur un écran étroit (4:3), l'image du sous-titre disparaît puis le texte
  rétrécit pour ne jamais passer sous les compteurs de pièces et de gemmes (défaut vu sur CADEAUX et MISSIONS).

### 4/6 : route des sommets (« route des trophées » à la SNOW RUSH)

**Logique** (`Simulation/Road.cs`, testée par `RoadTests`) :

- Chaque partie rapporte des **flocons** (`Road.FlakesFor`, appelé par `ApplyRun`) : descente terminée +10, sans chute
  +5, 1 flocon pour 2 figures (10 au plus), combo x5 +3, nouveau record +5 ; en Sans fin, 1 flocon par 100 m (30 au
  plus) à la place de l'arrivée. Une partie quittée garde ses figures. **Les flocons ne se perdent jamais.**
- **30 paliers**, de 25 à 5 000 flocons, récompenses fixées et visibles d'avance : pièces, gemmes, coffres rares et
  épiques, Bonnet Neige, planche Smile, Sac Kaki, Bonnet Glacier, rider Skye, planche Toxique, Sac Glacier, rider
  Blaze et, **au sommet, la planche légendaire Gold Rush**. Un objet déjà possédé devient la moitié de son prix.
- Les paliers se récupèrent dans l'ordre, d'un toucher chacun (`Road.ClaimNext`) ; un coffre va dans CADEAUX avec
  son contenu déjà tiré. Rythme prévu : premier palier en deux parties, dixième vers la 40e partie, sommet vers la
  280e : la route dure, sans saison ni date limite.
- Icône **flocon** (`ico_snowflake`, Material Icons « ac_unit », ajoutée à `Tools/UiArt/make_ui_art.py` et rendue
  seule avec `node Tools/UiArt/render.js ico_snowflake`).

**Écrans** (`UI/RoadScreen.cs`, page `MenuPage.Road`) :

- Accueil : troisième tuile **ROUTE** (image du trophée) à côté de CADEAUX et MISSIONS, pastille rouge = nombre de
  paliers atteints pas encore récupérés.
- Page ROUTE, en haut : **le prochain palier**, toujours visible (sa récompense en grand, « PROCHAIN PALIER : 6 »),
  la **barre de flocons** qui s'en approche, « 230 / 280 » et « encore 50 flocons » ; à droite, le barème « GAGNER
  DES FLOCONS » (les 6 façons d'en gagner). Au sommet : « SOMMET ATTEINT ! » et « Suite de la route : BIENTÔT ».
- En dessous, **la route** : 6 paliers à la fois (flèches pour avancer de 5), chacun avec son numéro, l'image de sa
  récompense (planche couchée, vignette du rider, coffre fermé, pièces, gemmes), son nom et ses flocons. Sous les
  cartes, un **chemin** rempli de flocons jusqu'à la position du joueur, un nœud par palier (coché s'il est récupéré,
  cadeau jaune s'il attend) et un repère flocon « tu es ici ». La page s'ouvre sur le palier qui compte.
- Le palier à récupérer pulse avec un bouton **RÉCUPÉRER** ; les suivants déjà atteints disent « ATTEINT » (ils se
  récupèrent dans l'ordre) ; le prochain dit « encore 50 ». Un objet déjà gagné ailleurs porte « DÉJÀ À TOI ».
- RÉCUPÉRER → plein écran « PALIER 4 ! » (« SOMMET ATTEINT ! » au dernier) ; un coffre s'affiche fermé avec son
  contenu, OUVRIR ou PLUS TARD comme dans CADEAUX.
- Écran de fin : la tuile EXP (déjà écrite en grand au-dessus) laisse sa place à **« +25 flocons »** ; si la partie
  a ouvert un palier, une ligne « Route : palier 2 atteint » avec « À RÉCUPÉRER ».
- Écran 4:3 vérifié : barème lisible, planches et noms qui tiennent dans les cartes.

### 5/6 : collection et sets

**Logique** (`Simulation/Collection.cs`, testée par `CollectionTests`) :

- La collection compte **tous** les objets du jeu, vendus ou non : 4 riders, 11 planches, 6 bonnets, 5 sacs à dos
  (26). Les compteurs par rayon (« 3/11 ») et le total existaient déjà dans PERSONNALISATION.
- **7 sets assortis**, chaque objet dans un set et un seul (vérifié par un test) :

  | Set | Objets | Bonus |
  |---|---|---|
  | NEIGE | planche Mountain Vibes (départ), Bonnet Neige, planche Smile | 300 pièces |
  | FORÊT | rider Chase (départ), planche Forêt, Bonnet Sapin, Sac Kaki | 10 gemmes |
  | GLACIER | rider Skye, planche Glacier, Bonnet Glacier, Sac Glacier | 20 gemmes |
  | BRAISE | rider Blaze, Bonnet de Blaze (offert avec lui), Sac Braise, planche Croix noires | 20 gemmes |
  | AURORE | rider Nova, Sac de Nova (offert avec elle), Bonnet Aurore, planche Aurore | 30 gemmes |
  | NÉON | planches Toxique, Éclair et Minuit, Sac Minuit | coffre épique |
  | OR | planches Gold Rush et Royal, Bonnet Or | 50 gemmes |

- Un set complet garde sa récompense jusqu'à ce qu'on la récupère (`Collection.Claim`, une seule fois, profil :
  `SetsClaimed`). Les objets viennent de la boutique (pièces et gemmes gagnées en jeu), de la route, des coffres et
  des cadeaux : rien ne s'achète avec de l'argent réel.

**Écrans** (`UI/CollectionScreen.cs`, page `MenuPage.Collection`) :

- PERSONNALISATION : la carte COLLECTION (« 15/26 », barre, « SETS COMPLETS : 2/7 ») s'ouvre d'un toucher ; pastille
  rouge quand un bonus de set attend. Même pastille sur le bouton PERSONNALISATION de l'accueil. Retour : la
  personnalisation.
- Page COLLECTION : en haut, les compteurs par rayon (RIDERS 3/4, PLANCHES 8/11, BONNETS 3/6, SACS À DOS 1/5) et
  SETS COMPLETS 2/7 ; dessous, les 7 sets (4 puis 3, centrés). Chaque set : titre et « 3/4 », barre, ses objets
  (possédés : cochés ; manquants : grisés avec un cadenas), le prochain objet et **où le trouver** (« En boutique »,
  « Boutique ou route (palier 22) », « Offert avec le rider Blaze »), le BONUS, puis RÉCUPÉRER (carte dorée qui
  pulse) ou « RÉCUPÉRÉ ».
- Toucher un objet manquant ouvre la BOUTIQUE sur son rayon, l'objet déjà essayé sur le rider (un accessoire offert
  avec un rider ouvre ce rider).
- RÉCUPÉRER → plein écran « SET NEIGE COMPLET ! » ; le set NÉON donne un coffre épique (aperçu du contenu, OUVRIR ou
  PLUS TARD).
- Boutique : un achat qui complète un set l'annonce (« Set Glacier complet : bonus dans PERSONNALISATION >
  COLLECTION »).
- Correction 4:3 (toutes les pages) : un titre trop long (PERSONNALISATION) rétrécit au lieu de passer sous les
  pièces, et le sous-titre disparaît s'il n'a plus la place (COLLECTION).

### 6/6 : le « jus »

**Sons** (`Simulation/SoundSynth.cs`, calculés par code comme tous les sons du jeu, testés) : six nouveaux sons :
récompense (« ta-da » brillant), tic du compteur, coffre qui s'ouvre (couvercle, souffle, accord scintillant), montée
de niveau (fanfare montante), nouveau record (coup de tampon et deux accords), « presque » (deux notes douces qui
montent). Les écrans les demandent par `UiCanvas.PlaySound` ; `GameAudio` les joue (curseur `Reward Volume` dans
l'inspecteur, 0,5, sous le volume général des paramètres). Test : plus le moment est grand, plus le son dure.

**Écran de fin** (`UI/ResultsScreen.cs`), dans l'ordre :

1. Le score défile pendant 1,2 s avec des petits tics de plus en plus aigus.
2. **Nouveau record** (score ; temps de la Descente ; distance du Sans fin) : un tampon jaune « NOUVEAU RECORD ! »
   avec la valeur (« 21 430 POINTS », « TEMPS 1:22,3 », « 2,9 km ») tombe sur le panneau du score ; les panneaux
   tremblent, confettis et étincelles jaillissent de derrière le tampon, fanfare. Il s'en va en 1,5 s (il rapetisse
   en s'effaçant) et laisse le ruban « NOUVEAU RECORD ! » à côté du score.
3. **Record manqué de peu** (au moins 80 % du record, sans le battre) : ruban bleu « PRESQUE ! » avec ce qui
   manquait (« à 2 570 pts du record », « à 225 m du record ») et deux notes douces.
4. **Montée de niveau** : la barre d'XP passe le niveau, le badge grossit et éclate (lueur, confettis), fanfare ;
   tampon bleu « NIVEAU 5 ! / Nouveaux objets en boutique » sous le badge ; étiquette « NIVEAU SUPÉRIEUR ! » ; en tête
   des récompenses, la ligne « Niveau 5 : Rider Nova, Planche Minuit, Sac Minuit » (objets débloqués qu'on n'a pas,
   trois au plus).
5. Une fête à la fois : avec un record, la barre d'XP attend la fin du tampon ; avec une montée de niveau, la fin du
   score qui défile.
6. Rien ne bloque REJOUER : le bouton est là dès l'apparition des panneaux.

**Récompenses plein écran** (`UI/RewardOverlay.cs`) : « ta-da » à la révélation (coffre : son du coffre), tics
pendant que le premier nombre défile, une note plus haute quand le multiplicateur de score monte.

**Déjà en place depuis les étapes 2 à 5** : particules (confettis, étincelles, pièces, gemmes), nombres qui
défilent, cartes qui pulsent, pastilles rouges (CADEAUX, MISSIONS, ROUTE, PERSONNALISATION, carte COLLECTION).

**Bannières** (`UiKit.Banner`) : titre et valeur réduits si besoin pour rester sur le coup de pinceau (ruban étroit
d'un écran 4:3). En 4:3, l'étiquette « NIVEAU SUPÉRIEUR ! » ne chevauche plus l'XP (le niveau est dans le badge).

## P3 : identité, animations d'écran, décor, sons, optimisation

**uGUI à la place de l'IMGUI** : déjà fait la nuit dernière (étape D), vérifié : tout est dessiné par le Canvas uGUI
(`UguiCanvas`) ; l'IMGUI ne reste qu'en secours, à choisir à la main dans l'inspecteur de `GameUi` (`Ui Renderer`),
jamais par défaut.

### 1 : passage d'un écran à l'autre (`UI/ScreenWipe.cs`)

- Entre deux pages du menu, une large bande bleu nuit inclinée balaie l'écran : bande bleue et deux bandes jaunes
  devant, lignes de vitesse et logo SNOW RUSH dedans, deux liserés glace derrière. L'ancienne page part sous la bande
  (sortie) ; la page change à l'image où la bande couvre tout l'écran (0,13 s) ; la nouvelle apparaît derrière elle
  (entrée, avec ses propres animations). 0,28 s en tout : elle accélère en entrant, freine en sortant.
- Sens : de droite à gauche quand on avance (accueil → page → sous-page), de gauche à droite quand on revient.
- Départ d'une course (JOUER, REJOUER, recommencer) et retour au menu : la bande part de l'écran déjà couvert, le logo
  reste visible un instant puis elle s'en va (0,36 s) : elle cache la coupe de caméra. Elle ne retarde rien : la course
  démarre au même moment qu'avant (REJOUER toujours en moins de 2 s). Pas de rideau à l'arrivée (l'écran de fin a son
  entrée « ARRIVÉE ! »).
- Pendant le passage, les boutons ne réagissent pas (pas de double toucher) ; les messages courts restent au-dessus.
- Son : souffle bref qui descend (`SoundId.Swipe`, calculé par code), plus doux au retour.

### 2 : optimisation mobile : allocations de l'interface

L'interface est redessinée à chaque image : tout texte refait à chaque image (« Record : » + nombre, « CARTE » + nom…)
crée un objet que le ramasse-miettes devra libérer, et ses passages font des à-coups sur mobile. Mesure faite dans
l'outil d'aperçu (hors Unity) : octets alloués par image, 240 images par écran, après 1 s d'animation.

| Écran | Avant | Après |
|---|---|---|
| Accueil | 248 | 0 |
| Modes | 648 | 0 |
| Maps | 360 | 0 |
| Personnalisation | 32 | 0 |
| Boutique | 176 | 0 |
| Records | 800 | 0 |
| Succès | 896 | 0 |
| Paramètres | 968 | 0 |
| Crédits, Route, Collection | 32 | 0 |
| Cadeaux | 344 | 0 |
| Missions | 800 | 0 |
| Écran de fin (après les effets) | 416 | 0 |
| Course (Descente / Sans fin) | 46 / 35 | 45 / 25 (temps et distance qui changent vraiment) |

Ce qui a été corrigé :

- **Textes gardés en cache** (`UI/UiFormat.cs`) : `Concat(a, b)` et `Upper(texte)` gardent le résultat tant que les
  textes d'entrée sont les mêmes objets (constantes du code, textes déjà gardés) ; `Join`, `Ratio`, `Number`… servent
  partout où un texte était recollé à chaque image (records, succès, paramètres, missions, cadeaux, écran de fin,
  identifiants de boutons). Le texte d'une mission (`MissionState.Text`) est gardé tant que la mission ne change pas.
- **Caches à deux cases par ensemble** : avant, deux textes du même écran qui tombaient dans la même case se
  chassaient à chaque image (vu sur MODES : 80 puis 128 octets selon le hasard des adresses). Chaque ensemble garde
  maintenant les deux derniers textes servis.
- **Fonctions anonymes sorties des méthodes appelées à chaque image** : en C#, une fonction anonyme qui garde un
  paramètre fait créer son objet dès l'entrée de la méthode, même si elle ne sert pas. C'était le cas de
  `Missions.Refresh` (appelée à chaque image du menu : les 32 octets de toutes les pages) et du bouton ACHETER de la
  boutique (un objet par carte affichée). Elles sont maintenant dans des méthodes à part, appelées seulement quand
  il y a quelque chose à faire.
- Petits restes : tableau des vues de caméra recréé à chaque image (paramètres), « Maintenant : … », compteur de FPS.

Tests : un cache qui garde les textes concaténés et mis en majuscules, deux nombres du même ensemble appelés en
alternance qui restent gardés. L'aspect des écrans ne change pas (rendus d'aperçu comparés).

### 3 : décor : balises de bord de piste sur la piste générée

La piste des Alpes (Descente) a ses balises orange et noires tous les 25 m, ses filets et ses banderoles ; la piste
générée (Sans fin, et Descente des cartes FORÊT et NUIT) n'avait que sapins, rochers, tremplins et mâts. Elle a
maintenant les mêmes balises :

- Simulation (`EndlessCourse.PlaceMarkers`) : une balise tous les 25 m de chaque côté, en quinconce (la droite décalée
  de 12,5 m), à 0,8 m au-delà du bord de la zone praticable ; une balise qui tomberait dans un sapin, un rocher ou un
  mât est sautée ; avec une arrivée, elles s'arrêtent 40 m après l'arche. Aucun tirage au hasard : le reste du contenu
  (obstacles, pièces) est identique avec ou sans balises. Réglables dans le profil de la carte (`MarkerSpacing`,
  `MarkerEdgeOffset`, `MarkerStart`).
- Jeu (`EndlessTrack`) : poteau de 2,1 m à six pans fabriqué par code (`ProceduralMeshes.MarkerPole`, même forme que
  sur les Alpes), matériau `Decor_Marker` des Alpes (texture rayée) ; objets en réserve comme les sapins, rendus avec
  leur segment ; pas de collider (les frôler ne fait pas chuter) ; plus dessinés au-delà de 180 m environ.
- Scène : la génération de la scène les branche ; une scène déjà générée est mise à jour toute seule à son ouverture
  (`TrackMarkerUpgrade`, une seule fois par scène), sans avoir à la régénérer.

Test : balises des deux côtés, à la bonne distance du bord, espacement régulier, jamais dans le décor, contenu
inchangé sans elles, arrêt après l'arrivée.

### 4 : sons

Les sons couvraient déjà la glisse, la carre, le vent, les sauts, les réceptions, les chutes, les pièces, les figures,
le départ, l'arrivée, les boutons, les récompenses et le passage d'écran. Deux moments restaient muets :

- **Rotations en l'air** (`SoundId.AirSwish`, 0,26 s) : un souffle au milieu de chaque demi-tour (90°, 270°…, vrille
  et flip comptés ensemble), plus aigu quand le rider tourne vite. Un ollie sans rotation reste silencieux. Réglage
  `Spin Volume` (0,4) dans `GameAudio`.
- **Nouveau niveau du mode Sans fin** (`SoundId.SpeedUp`, 0,95 s) : un élan qui monte puis mi, la, mi aigu, joué avec
  la bannière « NIVEAU N · JUSQU'À … KM/H » (`UiSound.SpeedUp`, volume des sons des écrans).

Calculés par code comme les autres (aucun fichier audio), vérifiés sur spectrogramme (bande du souffle entre 0,5 et
2,5 kHz, notes nettes, pas d'écrêtage). Test : souffle bref et dans le médium, signal plus long que « presque » et plus
court que la montée de niveau, qui finit sur son mi aigu.

## Décisions

- **Pas de portraits de riders à générer.** Les vignettes actuelles sont des rendus du vrai modèle 3D, fidèles au
  personnage en jeu ; un portrait dessiné ne lui ressemblerait pas exactement (et une image 2D ne remplace pas un
  modèle 3D). Les places vont aux fonds de la boutique et de la personnalisation et aux cartes « BIENTÔT », pour que
  chaque écran reste homogène.
- **Planches** : seules les trois plus rares (Gold Rush, Minuit, Éclair) passent en images ; les autres restent
  dessinées par code.
- **Noms des fichiers** en minuscules sans accent (`ui_…`, `tex_board_…`) ; `.webp` et `.jpg` acceptés et convertis.
- **Images d'origine gardées telles quelles** dans `Incoming/` (`.webp` compris, que Unity ignore) : c'est la source.
  Les versions utilisées par le jeu sont produites à partir d'elles par `Tools/UiArt/import_incoming.py`.
- **Images opaques gardées en `.jpg`** (et non converties en `.png` comme prévu) : copiées octet pour octet, sans
  perte ; Unity les recompresse de toute façon (ASTC sur mobile) ; le dépôt reste léger (0,2 à 0,3 Mo par image au
  lieu de 1,5 Mo en PNG). Les images détourées sont en `.png`.
- **Cartes de l'accueil : une version large par mode**, recadrée sur le rider. Recadrer au centre coupait la tête du
  rider de la Descente et la planche de celui du Sans fin.
- **Texture de planche déroulée sur la forme 3D** plutôt que plaquée : les dessins reçus ont leur propre contour et
  des liserés le long des bords ; plaqués tels quels, ils seraient tombés à côté des carres de la planche du jeu,
  plus fine.
- **Import : type Sprite + ASTC** (demande : « Sprite, compression mobile, tailles »). L'interface charge toujours
  la texture de l'image (un Sprite garde sa texture) ; les textures de planche restent en type Default (c'est une
  texture 3D, vue en biais : filtrage anisotrope).
- **Noms des riders, style américain** (demande de l'utilisateur) : des prénoms et surnoms courts, comme dans Subway
  Surfers, sans reprendre les siens. Kaki → **Chase** (le rider du départ), Glacier → **Skye** (blanc et bleu
  glacier), Braise → **Blaze** (rouge braise et noir), Aurore → **Nova** (violet et turquoise, épique). Les
  identifiants internes (`kaki`, `glacier`…) ne changent pas, pour garder les sauvegardes ; seul le nom affiché
  change. Cela évite aussi le doublon entre le rider et la planche « Aurore ».
- Le journal de la nuit 1 est archivé dans `docs/JOURNAL_NUIT_2026-12-08.md`, pour que celui-ci reste lisible.
- **P1a, immunité de départ : 1,5 s** (la demande disait 1 à 2 s). C'est assez pour la première bosse, sans
  permettre de foncer dans un obstacle juste après une réapparition.
- **P1a, rider passé sous la neige : reposé dessus sans perdre de vie.** Ce n'est jamais la faute du joueur.
- **P1e : laissé tel quel, noté comme bug de Unity.** Aucun code du projet n'en est la cause ; le masquer avec un
  filtre de la Console cacherait aussi de vraies erreurs.
- **P1b, la lumière qui suit le rider n'éclaire que lui.** Éclairer aussi la neige ferait une tache de lumière qui
  glisse avec lui, peu naturelle, et coûterait plus cher.
- **P1b, « de face » compris comme « face au joueur ».** En course, la caméra est derrière le rider : la lumière vient
  du côté de la caméra pour éclairer ce que le joueur voit. Le contour est calculé par rapport au regard, donc il
  souligne toujours la silhouette, de dos comme de face.
- **P1b, lampe frontale activée par défaut**, désactivable dans les paramètres : elle aide à lire la piste devant soi
  la nuit. Faisceau coupé au niveau BASSE (la vitre reste allumée).
- **P1b, contour et bandes par un shader**, pas par de vraies lumières : une seule passe sur le corps, le même coût
  quel que soit le nombre de projecteurs, et un rider qui se détache même hors des flaques de lumière.
- **P1d, accessoires séparés des riders.** La personnalisation demandée parle d'« accessoires » à équiper : il fallait
  de vrais objets, pas seulement des riders. Bonnet et sac à dos existaient déjà en 3D ; leurs couleurs suffisent à
  faire de vraies variantes, sans modèle de plus.
- **P1d, accessoire « signature » mis avec son rider.** Équiper Blaze lui remet son bonnet (comme on l'a vu en
  boutique) ; on peut ensuite le retirer ou le changer. Une seule règle, facile à comprendre.
- **P1d, offres du jour sans compte à rebours** (garde-fou du cahier des charges) : l'écran dit seulement qu'elles
  changent chaque jour. Rien n'est perdu à ne pas revenir, et seuls des objets achetables sont proposés.
- **Noms américains appliqués dès maintenant** (prévus avec les images) : le catalogue des riders était modifié pour
  les accessoires, et cela évite tout de suite le doublon entre le rider et la planche « Aurore ».
- **P1d, la boutique s'ouvre sur les offres du jour**, la première encore à prendre déjà essayée sur le rider : on
  voit tout de suite ce qu'elle donne, sans rien toucher.
- **P1d, acheter n'équipe pas** : la boutique achète, la personnalisation équipe. Pour ne pas obliger à changer de
  page, le bouton devient ÉQUIPER juste après l'achat.
- **P1d, dans la personnalisation, toucher = équiper** : tout ce qui y est montré est à soi, il n'y a rien à
  confirmer. Le reste de la collection est à un toucher (« + N EN BOUTIQUE »).
- **P1d, « + » des pièces et des gemmes** : il n'y a pas de paquets de monnaie à vendre (demande : sans argent réel).
  Le bouton explique donc comment gagner pièces et gemmes, au lieu d'annoncer des packs.
- **P1d, textes neutres** (« À TOI », « Nouveau dans ta collection : Skye ») : les riders ont des prénoms épicènes,
  on n'accorde pas d'adjectif avec eux.
- **P1d, monnaie insuffisante** : le bouton ACHETER reste touchable et dit combien il manque (« Il te manque 50
  pièces : ramasse-les en descente »), sans pression ni minuterie.
- **Images 2/3, fonds derrière le vrai rider 3D** plutôt qu'un portrait : le rider reste celui qu'on habille et qu'on
  fait tourner. L'image se cale sur ses pieds (point d'appui de chaque fond) au lieu de l'inverse : le cadrage de la
  caméra, réglé pour l'interface, ne bouge pas.
- **Images 2/3, la caméra ne voit que le rider pendant les menus** : calque déjà utilisé par sa lumière (aucun calque
  ni objet à changer). Gain : le décor 3D n'est plus dessiné dans les menus (batterie, chauffe).
- **Images 2/3, plaque dessinée avec les objets transparents** (file 2501, profondeur écrite et testée) et caméra sur
  fond uni : en file « Background », le ciel d'URP (dessiné après les objets opaques là où rien n'a été dessiné) et la
  profondeur préparée à l'avance (depth priming) l'auraient recouverte ou écartée.
- **Images 2/3, post-traitement coupé derrière l'image** : les fonds sont déjà étalonnés ; ACES les assombrissait et
  désaturait. Le rider perd l'étalonnage dans les menus seulement (à vérifier : voir « À tester »).
- **Images 2/3, fond de nuit choisi comme l'éclairage du rider** (`DayNightCycle.IsNight`) : un rider éclairé de nuit
  devant un fond de jour (ou l'inverse) se verrait.
- **Images 2/3, toutes les pages du menu ont un fond** (pas seulement l'accueil) : même décor sous les panneaux, et
  le décor 3D n'est jamais dessiné pour rien.
- **Images 2/3, écran de fin** : `bg_results` en fondu par-dessus l'arrivée en 3D, voile bleu nuit à 42 % pour que
  les chiffres restent lisibles (vérifié sur les aperçus, Descente et Sans fin).
- **Images 3/3, pas d'image placée « pour la placer »** : le cadeau, les missions, les coffres et le fond des
  récompenses ont été demandés pour des écrans de P2 ; les mettre avant, sur des boutons qui ne mènent à rien,
  annoncerait de fausses fonctionnalités. Seul le trophée a déjà sa place (page SUCCÈS).
- **P2, départ court de 1 s pour rejouer** (et non 0) : le temps de reprendre le téléphone en main et de voir le
  rider repartir ; le total reste sous les 2 s demandées. Depuis le menu, les 3 s et le rappel des commandes restent
  (première partie, nouveau joueur).
- **P2, coffres : contenu tiré quand on gagne le coffre, pas à l'ouverture.** C'est la seule façon de « montrer le
  contenu avant l'ouverture » honnêtement : l'animation d'ouverture révèle ce qui était annoncé. Aucun hasard
  payant, aucun minuteur d'ouverture.
- **P2, calendrier sans série à perdre** (garde-fou) : pas de « jours consécutifs » ; revenir après une semaine
  donne simplement le cadeau suivant.
- **P2, objet déjà possédé → moitié de son prix** : une récompense n'est jamais « gâchée » ; la moitié évite qu'un
  coffre vaille plus que d'acheter l'objet.
- **P2, missions tirées d'après la date** (comme les offres du jour), sans serveur : pas de « relance payante » ni de
  mission à changer contre des gemmes. Jour = date du téléphone, semaine = du lundi au dimanche.
- **P2, multiplicateur +0,1 par mission, plafond x3** : 20 missions, soit environ une semaine de jeu régulier pour
  le maximum. Au plafond, une mission donne toujours ses pièces. Le multiplicateur ne baisse jamais (garde-fou).
- **P2, les records comptent avec le multiplicateur** : c'est le principe d'un multiplicateur de score ; il ne monte
  qu'en jouant, il est donc juste qu'il serve aux records.
- **P2, route : des « flocons » plutôt que des « trophées »** : la demande cite la route des trophées comme modèle ;
  pour ne pas recopier Brawl Stars et rester dans l'univers de la neige, les points s'appellent des flocons et la
  route mène « aux sommets ». Différence voulue : on ne perd **jamais** de flocons (Brawl Stars en retire après
  une défaite) ; garde-fou « rien qui punit ».
- **P2, flocons gagnés par la façon de jouer** (arrivée, sans chute, figures, combo, record) et plafonnés par partie
  (une partie Sans fin interminable ne rapporte pas sans limite) : on progresse en jouant bien, pas en jouant
  longtemps.
- **P2, sets de la collection : chaque objet dans un seul set**, sets à thème (la tenue d'un rider, un décor, une
  couleur) ; les deux premiers démarrent avec les objets de départ (1 sur 3, 1 sur 4) pour que le premier bonus
  soit proche. Les récompenses de la route (Bonnet Neige, planche Smile) complètent le set NEIGE.
- **P2, la page COLLECTION s'ouvre depuis PERSONNALISATION** (sa carte COLLECTION existait déjà) plutôt que par une
  4e tuile sur l'accueil, déjà bien rempli ; la pastille rouge sur PERSONNALISATION signale un bonus de set.
- **P2, l'objet qui manque à un set dit où le trouver** et s'ouvre en boutique d'un toucher : la collection pousse à
  jouer (route, coffres) ou à dépenser ce qu'on a gagné, jamais à payer.
- **P2, écran de fin : la tuile EXP devient la tuile des flocons.** L'EXP gagnée est déjà écrite en grand en haut du
  même panneau ; quatre tuiles auraient été trop serrées sur un écran 4:3.
- **P2, au sommet de la route : « Suite de la route : BIENTÔT »** plutôt qu'une fausse suite ; les flocons continuent
  de s'accumuler (rien n'est perdu si une suite arrive).
- **P2, l'image « trophée » sert à la route** (sa destination prévue dans la liste des images : « route de
  progression, records et succès »).
- **P2, missions passées regroupées en une bande** : un joueur qui revient après quelques jours retrouve ses
  récompenses (rien de perdu) sans que la page devienne illisible ; un seul toucher pour tout récupérer.
- **P2, la récompense des missions se récupère à la main** (pas d'ajout automatique) : c'est le moment où le
  multiplicateur monte, qui doit se voir ; la pastille rouge le rappelle sans insister.
- **P2, pas de mission « joue N parties »** (garde-fou « pas d'incitation à jouer de façon excessive ») ; les
  missions demandent de bien jouer (figures, combo, descente propre), pas de jouer longtemps.
- **P2, la montée de niveau est un tampon, pas un écran à fermer** : REJOUER reste à un seul geste. Le tampon dure
  1,5 s ; la ligne des objets débloqués reste dans les récompenses.
- **P2, sons des récompenses calculés par code**, comme les autres sons du jeu : aucun fichier audio à créditer,
  timbres accordés entre eux, durée qui grandit avec l'importance du moment.
- **P2, « PRESQUE ! » à partir de 80 % du record**, dit en positif (ce qui manquait), jamais de message qui
  culpabilise ni de compte à rebours ; pas de « presque » quand il n'y a pas encore de record.
- **P2, une fête à la fois** : record d'abord, niveau ensuite ; les particules passent derrière les tampons pour que
  le texte reste lisible.
- **P3, un rideau plutôt qu'une animation de sortie par écran** : l'interface est dessinée en mode immédiat, une
  page à la fois ; redessiner l'ancienne page pendant sa sortie aurait rejoué ses effets (aperçu du rider, essayage).
  Le rideau cache le changement, donne la sortie et l'entrée à toutes les pages d'un coup, et porte l'identité du jeu
  (bleu nuit, jaune, glace, logo). Court (0,28 s) pour ne jamais faire attendre.
- **P3, décor : des balises plutôt que de nouveaux obstacles** : elles donnent la sensation de vitesse (elles
  défilent sur les côtés) et l'identité de la piste des Alpes, sans rien changer au jeu (pas de collision, couloir
  libre et obstacles identiques). Filets et banderoles restent propres à la piste des Alpes : sur la piste générée,
  la berge boisée tient ce rôle.
- **P3, mise à jour automatique de la scène pour les balises** : comme la réparation du rider, une scène déjà générée
  reçoit le matériau des balises à son ouverture (une seule fois) ; régénérer la scène n'est pas nécessaire.
- **P3, sons : le souffle suit les demi-tours, pas le temps passé en l'air** : il rythme la figure (deux pour un
  360, quatre pour un 360 avec flip) et se tait sur un simple saut ; le signal du nouveau niveau passe par
  l'interface pour tomber en même temps que la bannière.
- **P3, optimisation mesurée avant d'être faite** : l'outil d'aperçu compte les octets alloués par image et par écran
  (même code que le jeu) ; seules les causes trouvées ainsi ont été corrigées, sans réécrire l'interface. Les textes qui
  changent vraiment (chrono au dixième, distance, vitesse) restent recréés : quelques dizaines d'octets par image, sans
  effet sensible ; les éviter demanderait de dessiner les chiffres un par un.
- **P1d, sens de rotation** : glisser vers la droite fait passer l'avant du rider vers la droite, comme un plateau
  tournant qu'on pousse du doigt ; 0,3° par unité de glissé (la largeur de la zone fait un demi-tour).

## À tester dans Unity

**P1a, chute au départ (priorité)** :

1. Récupérer la branche, laisser Unity recompiler. Pas besoin de régénérer la scène pour cette correction.
2. Window > General > Test Runner > EditMode > `SnowRush.Unity.Tests` > Run All : les 5 tests
   `Ground_…` doivent être verts. Si l'un est rouge, son message décrit ce que Unity voit du segment : me le copier.
3. Jouer FORÊT en Sans fin (puis NUIT, ALPES Sans fin, et les Descentes FORÊT et NUIT) : le rider part et descend
   normalement, la Console ne doit montrer aucun message « Piste générée : neige de secours utilisée… ». Si ce message
   apparaît, le jeu reste jouable (la neige de secours a servi), mais il faut me copier le message : il dit pourquoi
   le collider n'a pas été trouvé.
4. Réglage : dans `Assets/SnowRush/Settings/Gameplay/SnowboardPhysics_Default`, « Respawn Immunity » doit valoir 1,5.
   S'il vaut 0, le mettre à 1,5.

**P1c, aperçu de Braise** : Personnalisation > Riders > Braise, de jour puis de nuit (Paramètres > Jour / nuit) :
le rider s'affiche normalement, avec son bonnet rouge, sans écran blanc. Test Runner : `AccessoryMeshTests` vert.

**P1b, rider visible la nuit** :

1. Paramètres > Jour / nuit : Nuit. Jouer NUIT en Sans fin, puis une autre carte : le rider se détache nettement
   (dos éclairé, contour bleuté, bandes claires sur les avant-bras, le bas des jambes et le dos, flaque de lumière de
   la lampe frontale sur la neige devant lui). Comparer avec [`RiderNight_Preview.png`](images/RiderNight_Preview.png).
2. Paramètres > Lampe frontale : la désactiver (lampe retirée du casque, plus de faisceau), puis la réactiver.
3. Paramètres > Qualité : BASSE → la vitre de la lampe reste allumée, sans faisceau ; MOYENNE ou HAUTE → faisceau.
4. Personnalisation, de nuit : les 4 riders sont bien éclairés (Blaze : lampe devant le bonnet). De jour : aperçu
   doucement éclairé, pas surexposé. Les vignettes montrent les bandes grises sur les manches.
5. Si la neige autour du rider s'éclaire avec lui, le renderer est en « Forward+ » (voir « Limites connues » de P1b) :
   me le signaler.
6. Console : aucun avertissement « Shader de la lueur du rider introuvable » ni « Masque des bandes réfléchissantes
   introuvable ».
7. Réglages fins pendant une partie, sur le composant `RiderLighting` du joueur : `Key Night` (lumière), `Rim
   Intensity` (contour), `Strip Intensity` (bandes), `Headlamp Intensity` (lampe).

**P1e, erreur de la Console** : cliquer sur l'erreur « BeginImportAsyncTask… » et vérifier que sa pile d'appels ne
cite aucun fichier `Assets/SnowRush/…` (voir la section P1e).

**P1d, BOUTIQUE et PERSONNALISATION** :

1. Menu : BOUTIQUE ouvre la page BOUTIQUE (offres du jour), PERSONNALISATION la page PERSONNALISATION : deux pages
   différentes. Les noms des riders sont Chase, Skye, Blaze et Nova.
2. Boutique > Offres du jour : 3 offres, remise et ancien prix barré ; la première est déjà portée par le rider.
   Toucher une autre carte : le rider la porte. « MA TENUE » remet l'équipement réel.
3. Glisser le doigt (ou la souris) sur le rider, dans la boutique puis dans la personnalisation : il tourne sur
   lui-même et garde un peu d'élan. Vers la droite, l'avant du rider doit partir vers la droite. Si c'est l'inverse,
   me le dire (une ligne : le signe de `step` dans `ShowcaseTurntable.Update`). Le rider doit rester posé sur la neige
   en tournant. En revenant au menu principal, il est de nouveau de face.
4. Acheter une offre : ACHETER → fenêtre avec l'image et le prix → ACHETER : pièces débitées, message « Nouveau dans
   ta collection », le bouton devient ÉQUIPER. Les deux autres offres ne changent pas. Le lendemain (ou en avançant
   la date du PC), trois nouvelles offres.
5. Rayons Riders, Snowboards, Bonnets, Sacs à dos : prix, cadenas de niveau, « À TOI ». Avec peu de pièces, le bouton
   dit combien il manque. Le « + » des pièces et des gemmes explique comment les gagner.
6. Personnalisation : seulement les objets possédés ; toucher équipe (bordure dorée) ; AUCUN retire le bonnet ; Blaze
   équipé remet son bonnet ; « + N EN BOUTIQUE » ouvre la boutique sur le bon rayon ; Effets et Poses : BIENTÔT.
7. Quitter le jeu et le relancer : l'équipement est gardé, et les offres du jour sont les mêmes le même jour. Avec une
   ancienne sauvegarde où Braise était équipé, il garde son bonnet.

**Images 1/3** :

1. Après la récupération, Unity réimporte les images de `Resources/UI` (quelques secondes). Sélectionner
   `Resources/UI/coin` : Texture Type = Sprite (2D and UI) ; onglet Android : Override coché, ASTC 4×4. Sur
   `Resources/UI/bg_shop` : ASTC 6×6.
2. Accueil : nouveau logo ; pièce et gemme dans la barre du haut ; carte du mode avec l'image large (le rider entier
   visible).
3. CHANGER (écran des modes) : quatre images, SNOWPARK et FREERIDE grisées avec un cadenas ; MAPS : quatre images,
   GRAND SOMMET grisée avec un cadenas.
4. Boutique > Snowboards : Gold Rush, Éclair et Minuit avec leurs nouveaux dessins ; en les essayant, la planche 3D
   montre le même dessin, ses liserés le long des bords (nez de la planche = haut du dessin).
5. Console : aucun message « Image d'interface introuvable ».

**Images 2/3, fonds derrière le rider** :

1. Accueil, de jour : la montagne illustrée derrière le rider, qui se tient debout sur la neige du premier plan,
   avec une ombre douce sous la planche. Aucun décor 3D (piste, sapins, ciel) ne doit apparaître autour.
2. Paramètres > Jour / nuit : Nuit → fond de nuit (aurore, lune) ; Jour → fond de jour.
3. BOUTIQUE : le chalet, le rider debout devant le comptoir ; PERSONNALISATION : le rider sur l'estrade, à gauche de
   la grille. En le faisant tourner, le rider reste posé, l'ombre tourne avec la planche. Si les pieds ne tombent
   pas sur l'estrade, me le dire (réglage : `FramingOf` dans `ShowcaseBackdrop.cs`, point d'appui en fraction de
   l'image depuis le coin haut gauche).
4. JOUER : la piste 3D, le ciel et le post-traitement reviennent dès le compte à rebours. Écran de fin : l'image de
   l'arrivée apparaît en fondu, les chiffres restent lisibles. MENU : de nouveau le fond illustré.
5. Couleurs du rider dans les menus : sans post-traitement, il peut paraître un peu plus clair qu'avant. S'il est
   trop clair, me le dire (la lumière de vitrine de `RiderLighting` se règle).
6. Console : aucun « Shader du fond des menus introuvable » ni « Fond des menus introuvable ».
7. Hiérarchie, pendant le menu : la caméra porte un composant `ShowcaseBackdrop` et deux enfants « Fond des menus »
   et « Ombre du rider (menus) », éteints pendant la course.

**Images 3/3** : SUCCÈS → le trophée illustré devant « 5/14 » (pas de chevauchement avec le titre) ; Paramètres >
CRÉDITS → 7 lignes, dont « Illustrations », toutes dans le panneau.

**P2, 1/6 : REJOUER** :

1. Finir une Descente : l'écran de fin montre un très grand bouton REJOUER jaune (MENU plus petit à gauche).
2. Toucher REJOUER : « 1 » puis « GO ! », sans le panneau des commandes ; on dirige le rider environ 1 s après le
   toucher. Même chose avec Pause > RECOMMENCER, et en mode Sans fin.
3. Depuis le menu, JOUER garde le compte à rebours de 3 s avec le rappel des commandes.
4. Réglage : `DescentGame` > « Replay Countdown Seconds » vaut 1 (le mettre à 1 s'il vaut 0).

**P2, 2/6 : cadeaux et coffres** :

1. Premier lancement après la mise à jour : la tuile CADEAUX (au-dessus de la carte du mode) a une pastille rouge
   « 1 ». La toucher : page CADEAUX, jour 1 mis en avant. RÉCUPÉRER : plein écran « CADEAU DU JOUR 1 », +100 pièces
   qui défilent, confettis et pièces ; SUPER ! ; le jour 1 est coché, la pastille disparaît.
2. Changer la date du PC (ou attendre le lendemain), relancer : le jour 2 est disponible. Sauter plusieurs jours : on
   reprend au jour suivant, rien n'est perdu.
3. Jours 6 et 7 (pour tester vite : dans le profil sauvegardé, mettre `GiftStep` à 5 avec un éditeur de PlayerPrefs,
   ou enchaîner les dates) : le coffre apparaît fermé avec son contenu ; PLUS TARD le range dans MES COFFRES ;
   OUVRIR : tremblement, éclair, contenu ; pièces, gemmes et objet ajoutés (l'objet apparaît dans la
   personnalisation).
4. Quitter le jeu pendant l'animation d'un coffre : au retour, le contenu est bien là (donné avant l'animation).
5. Écran de 4:3 (iPad) : la page CADEAUX et le plein écran restent lisibles (cartes plus étroites).

**P2, 3/6 : missions** :

1. Accueil : tuile MISSIONS à côté de CADEAUX. Page MISSIONS : multiplicateur x1 (aucun cran allumé), 3 missions du
   jour et 3 de la semaine, toutes à 0.
2. Faire une Descente : à l'arrivée, les missions terminées apparaissent dans RÉCOMPENSES avec « À RÉCUPÉRER » ; au
   menu, la tuile MISSIONS a une pastille rouge.
3. RÉCUPÉRER : plein écran « MISSION RÉUSSIE ! », pièces, puis x1 → x1,1 ; la carte devient grisée et cochée ; un cran
   jaune s'allume en haut de la page.
4. Partie suivante : étiquette « x1,1 » à côté de SCORE ; chaque figure, pièce et bonus rapporte 10 % de plus ;
   l'écran de fin montre « SCORE x1,1 ».
5. Changer la date du PC au lendemain sans récupérer une mission terminée : elle est dans une bande dorée en haut
   de DU JOUR, à côté de 3 nouvelles missions ; RÉCUPÉRER donne tout d'un coup.
6. Écran 4:3 : l'en-tête MISSIONS ne passe pas sous les pièces ; cartes et bande lisibles.

**P2, 4/6 : route des sommets** :

1. Accueil : tuile ROUTE (trophée) à droite de MISSIONS. Page ROUTE avec un profil neuf : « PROCHAIN PALIER : 1 »,
   150 pièces, barre vide, « 0 / 25 » ; le chemin est vide et le repère flocon est au début du chemin.
2. Faire une Descente propre : à l'arrivée, tuile « +27 flocons » (environ) et ligne « Route : palier 1 atteint ».
   Au menu, pastille rouge sur ROUTE.
3. RÉCUPÉRER sur le palier 1 : « PALIER 1 ! », pièces qui défilent ; la carte est cochée et grisée, le palier
   suivant est mis en avant.
4. Flèches gauche et droite : la route défile jusqu'au SOMMET (planche Gold Rush, cadre doré).
5. Palier à coffre (palier 5) : le coffre s'affiche fermé avec son contenu ; PLUS TARD le range dans CADEAUX.
6. Écran 4:3 : barème et cartes lisibles, la planche ne dépasse pas de sa carte.

**P2, 5/6 : collection et sets** :

1. PERSONNALISATION : carte COLLECTION « 2/26 », « SETS COMPLETS : 0/7 », une flèche ; la toucher ouvre la page
   COLLECTION (compteurs par rayon, 7 sets).
2. Acheter Bonnet Neige et planche Smile (ou les gagner sur la route) : message « Set Neige complet… » ; pastille
   rouge sur PERSONNALISATION (accueil) et sur la carte COLLECTION.
3. Page COLLECTION : SET NEIGE doré avec RÉCUPÉRER → « SET NEIGE COMPLET ! » et +300 pièces ; la carte affiche
   « RÉCUPÉRÉ ».
4. Toucher un objet grisé (ex. Sac Glacier) : la boutique s'ouvre sur SACS À DOS, Sac Glacier essayé sur le rider.
   Retour depuis COLLECTION : la personnalisation.
5. Écran 4:3 : les titres PERSONNALISATION et COLLECTION ne passent plus sous les pièces.

**P2, 6/6 : le « jus »** (son allumé) :

1. Battre le record de la Descente : le score défile avec des tics ; « NOUVEAU RECORD ! 21 430 POINTS » tombe sur
   le panneau, l'écran tremble, confettis, fanfare ; puis le ruban à côté du score.
2. Finir à 80-99 % du record : ruban bleu « PRESQUE ! à … pts du record », deux notes douces. En Sans fin : « à … m
   du record ».
3. Monter de niveau (ex. 4 → 5) : le badge éclate, tampon « NIVEAU 5 ! », ligne « Niveau 5 : … » dans les
   récompenses.
4. Record et niveau dans la même course : le niveau arrive après le tampon du record.
5. Toucher REJOUER pendant les effets : la course repart tout de suite.
6. CADEAUX : récupérer un cadeau (ta-da, tics), ouvrir un coffre (son du coffre) ; MISSIONS : le multiplicateur
   monte (note plus haute).
7. Inspecteur de `GameAudio` : curseur `Reward Volume` (0,5) ; les sons suivent aussi le volume des paramètres.
8. Écran 4:3 : l'étiquette « NIVEAU SUPÉRIEUR ! » ne chevauche plus l'XP ; rubans RECORD et PRESQUE lisibles.

**P3, 1 : rideau entre les écrans** :

1. Accueil → BOUTIQUE : la bande bleu nuit (bandes jaunes devant, logo au centre) passe de droite à gauche, la
   boutique apparaît derrière ; souffle bref. Retour : la bande passe de gauche à droite.
2. Toucher deux fois très vite un bouton du menu : une seule navigation (les boutons sont inactifs pendant le passage).
3. JOUER puis REJOUER : l'écran est bleu nuit avec le logo un instant, puis la bande part vers la gauche et découvre le
   compte à rebours ; la coupe de caméra ne se voit plus. Le départ n'est pas plus lent qu'avant.
4. MENU depuis l'écran de fin, ou QUITTER depuis la pause : la bande découvre l'accueil de gauche à droite.
5. Écran très large (20:9) et 4:3 : la bande couvre bien tout l'écran au moment du changement (aucun coin visible).

**P3, 2 : optimisation mobile** :

1. Fenêtre `Window > Analysis > Profiler`, module CPU, vue `Hierarchy`, colonne `GC Alloc` : sur l'accueil et chaque
   page du menu, rester quelques secondes sans toucher : 0 B par image attendu (hors changement de page, où les
   textes de la nouvelle page sont créés une fois).
2. En course : quelques dizaines d'octets par image au plus (chrono, distance, vitesse qui changent).
3. Rien ne change à l'œil : textes des records, succès (« 5/14 », « 412/1 000 », « 18k/25k »), paramètres (« 100 % »,
   « Maintenant : jour »), cadeaux (« +450 », « Planche « Smile » »), écran de fin.
4. Si `DateTime.Now` (jour des missions, moment jour/nuit) apparaît dans `GC Alloc` sur téléphone, le noter : il n'est
   pas mesurable hors Unity.

**P3, 3 : balises sur la piste générée** :

1. Ouvrir la scène d'essai : la Console dit « Balises de bord de piste ajoutées à la piste générée… » (une seule fois).
   Sinon, régénérer la scène (`Snow Rush > Setup > 2. Générer la scène d'essai`).
2. Mode Sans fin : balises orange et noires des deux côtés de la piste, en quinconce, au bord de la zone praticable ;
   elles défilent sur les côtés à pleine vitesse. Aucune dans un sapin ou un rocher.
3. Descente FORÊT et NUIT : mêmes balises ; elles s'arrêtent peu après l'arche d'arrivée. La nuit, éclairées par les
   projecteurs.
4. Frôler ou toucher une balise : pas de chute.
5. Inspecteur d'`EndlessTrack` : champ `Marker Material` (vide : pas de balises) et `Marker Cull Screen Height`.

**P3, 4 : sons** (son allumé) :

1. Sauter et faire un 360 : deux souffles pendant la rotation ; un backflip : deux aussi ; un 360 + flip : quatre.
   Un ollie sans rotation : aucun souffle.
2. Tourner plus vite (vrille maintenue) : souffles un peu plus aigus.
3. Mode Sans fin : à chaque bannière « NIVEAU N », élan qui monte et trois notes. Rien pendant la pause.
4. Inspecteur de `GameAudio` : curseur `Spin Volume` (0,4) ; le signal de niveau suit `Reward Volume`.

## Bloqué

Rien (voir « Bilan final », « Ce qui bloque »).
