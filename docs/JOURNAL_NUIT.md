# Journal de la mission de nuit — 9 décembre 2026

Branche de travail : **`nuit/2026-12-09`**, créée depuis `nuit/2026-12-08` (commit `ef082e4`, fin de la nuit
précédente). Les branches `nuit/2026-12-08` et `claude/admiring-cerf-g1crs1` ne sont pas touchées.
Journal de la nuit précédente (étapes A à G) : [JOURNAL_NUIT_2026-12-08.md](JOURNAL_NUIT_2026-12-08.md).

## Où en est-on (à lire en premier pour reprendre)

- **Temps 1 : fait.** La liste des 25 images à générer a été donnée à l'utilisateur : noms exacts, usages, formats et
  prompts. Elle est rangée dans [`Assets/SnowRush/Art/Incoming/README.md`](../Assets/SnowRush/Art/Incoming/README.md).
- **Images reçues : 20 sur 25.** L'utilisateur les a envoyées dans la conversation ; elles sont rangées telles
  quelles (`.webp` ou `.jpg`, octets d'origine) dans `Assets/SnowRush/Art/Incoming/` sous les noms de la liste.
  Icônes, coffres et planches ont déjà un vrai fond transparent ; les fonds font 1344 × 756, les cartes FREERIDE et
  SNOWPARK 1152 × 864.
- **Manquent encore 5 images** : `ui_logo`, `ui_bg_menu_day`, `ui_bg_menu_night`, `ui_mode_endless`,
  `ui_mode_descent`. L'utilisateur a demandé d'**attendre ces 5 images avant de commencer** le Temps 2.
- **Demande ajoutée** : donner aux riders des noms dans le style américain, comme dans Subway Surfers (voir
  « Décisions »). À appliquer au début du Temps 2.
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
| 2 | (ce commit) | 20 images reçues rangées dans le dossier de dépôt ; noms des riders prévus |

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

## À tester dans Unity

Rien pour l'instant : aucun changement de code.

## Bloqué

Rien.
