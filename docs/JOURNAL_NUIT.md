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
- **Temps 2 en cours** (autonomie totale). Fait : P1a (chute au départ), P1e (erreur de la Console : bug de Unity,
  pas notre code), P1c (aperçu blanc de Braise : cause trouvée et corrigée). Suivant : P1b (rider visible la nuit,
  qui éclairera aussi l'aperçu de nuit), puis P1d.
- **Demande ajoutée** : donner aux riders des noms dans le style américain, comme dans Subway Surfers (voir
  « Décisions »).
- **Pour reprendre :** `git fetch origin nuit/2026-12-09` puis `git merge --ff-only FETCH_HEAD`, regarder ce qui est
  arrivé dans `Assets/SnowRush/Art/Incoming/` (images envoyées dans la conversation : les y ranger sous leur nom),
  puis suivre le « Plan du Temps 2 » ci-dessous. Une image manquante est remplacée par une version provisoire propre,
  notée ici.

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
| 6 | (ce commit) | P1c : aperçu tout blanc de Braise corrigé (normales nulles du revers du bonnet) + test des accessoires |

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

## Décisions

- **Pas de portraits de riders à générer.** Les vignettes actuelles sont des rendus du vrai modèle 3D, fidèles au
  personnage en jeu ; un portrait dessiné ne lui ressemblerait pas exactement (et une image 2D ne remplace pas un
  modèle 3D). Les places vont aux fonds de la boutique et de la personnalisation et aux cartes « BIENTÔT », pour que
  chaque écran reste homogène.
- **Planches** : seules les trois plus rares (Gold Rush, Minuit, Éclair) passent en images ; les autres restent
  dessinées par code.
- **Noms des fichiers** en minuscules sans accent (`ui_…`, `tex_board_…`) ; `.webp` et `.jpg` acceptés et convertis.
- **Images d'origine gardées telles quelles** dans `Incoming/` (`.webp` compris, que Unity ignore) : c'est la source.
  Les versions utilisées par le jeu seront produites à partir d'elles (recadrées, à la bonne taille, en `.png`).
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

**P1e, erreur de la Console** : cliquer sur l'erreur « BeginImportAsyncTask… » et vérifier que sa pile d'appels ne
cite aucun fichier `Assets/SnowRush/…` (voir la section P1e).

## Bloqué

Rien.
