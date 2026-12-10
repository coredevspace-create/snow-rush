# Journal de la mission de nuit — 10 décembre 2026

Branche de travail : **`nuit/2026-12-10`**, créée depuis `nuit/2026-12-09` (commit `31179b3`, fin de la nuit
précédente). Les branches `nuit/2026-12-09`, `nuit/2026-12-08` et `claude/admiring-cerf-g1crs1` ne sont pas touchées.
Journaux des nuits précédentes : [9 décembre](JOURNAL_NUIT_2026-12-09.md) (P1 à P3, images),
[8 décembre](JOURNAL_NUIT_2026-12-08.md) (étapes A à G).

## Où en est-on (à lire en premier pour reprendre)

- **N0 fait** : branche créée, journal de la nuit précédente archivé, demande recopiée, plan ci-dessous.
- **N1 fait** : caméra des sauts, le rider reste cadré près du centre de l'écran pendant tout le saut.
- **N2 fait** : sur l'accueil (et en boutique, personnalisation), on fait tourner le rider dans tous les sens au doigt,
  on zoome en pinçant (ou à la molette), un double toucher le remet de face.
- **N3 fait** : le rider bouge beaucoup plus en course (bras dans les virages, appuis sur le nez ou la queue, rebonds,
  coup d'œil en arrière, shifty et bras écartés en l'air, nez relevé à l'ollie, main posée aux grosses réceptions,
  célébration après une figure parfaite, charge avant un tremplin, vibrations à grande vitesse).
- **N4 fait** : quatre petites pistes qui tournent comme en montagne, une par niveau (verte LES MARMOTTES, bleue LE
  GRAND LACET, rouge LA COMBE AUX SAPINS, noire LE MUR) ; niveaux des cartes, balises aux couleurs du niveau.
- **N5 fait** : le bouton MAPS ouvre un plan des pistes (les 8 pistes tracées à leur couleur sur l'image du massif,
  numérotées de la plus facile à la plus dure, avec une fiche à droite). Trois étoiles par piste en Descente
  (ARRIVÉE, CHRONO, SANS CHUTE), qui tombent à l'écran d'arrivée ; une étoile neuve rapporte 5 gemmes.
- **Pour reprendre :** `git fetch origin nuit/2026-12-10` puis `git checkout nuit/2026-12-10`, lire « Plan », puis
  « Fait, commit par commit » et la partie de l'étape en cours.
- **Pour tester dans Unity :** passer d'abord sur la branche `nuit/2026-12-10` (un `git pull` sur une autre branche
  n'apporte rien), puis suivre « À tester dans Unity ».

## La demande (recopiée telle quelle)

> Ok. Le personnage dans le menu, je voudrais qu'on puisse le bouger dans tous les sens comme on veut. Enfin, tourner
> pour le voir en gros. Ensuite, quand on est en pleine partie, le personnage, il est trop stagné, je trouve. Il
> faudrait qu'il y ait plus d'animation pour que ce soit plus cool. Aussi, pour les pistes, c'est chiant, c'est
> toujours la même. Je voudrais aussi des petites pistes. Avec des virages, mais des pistes qui ne sont pas pareilles,
> genre des pistes qu'on peut voir en montagne, parce que là c'est toujours tout droit. Je voudrais des courbes, plein
> de choses en gros. Donc tu réfléchis, tu m'en fais là environ 2 ou 3. Et tu peux peut-être essayer de faire un truc
> avec les niveaux des pistes, avec genre piste verte, piste bleue, piste rouge, piste noire. Aussi, quand on est dans
> le menu, Tu peux créer une page profil, et aussi la page premium, donc avec l'abonnement qu'on peut proposer Je te
> laisse définir les prix. et aussi quand on est en pleine game et que par exemple je prends un tremplin, je vais faire
> un saut ou quelque chose et le personnage il descend et on le voit plus au centre de l'écran. Du coup on voit pas ce
> qu'il fait. Donc règle ça. Et surtout, je veux un UI vraiment beaucoup plus développé pour les utilisateurs, pour
> vraiment que ça donne tellement envie, comme tous les jeux, que ça rend accro. Inspire-toi des jeux connus. Donc
> voilà, tu me fais tout ça de toute la nuit. On fait une nouvelle nuit.

## Règles reprises des nuits précédentes

La demande dit « On fait une nouvelle nuit » : les règles des nuits précédentes s'appliquent.

1. Branche `nuit/2026-12-10`, créée à partir de la dernière branche de nuit ; les autres branches ne sont pas touchées.
2. Petites étapes : vérifier que le code compile, lancer les tests, faire un commit et le pousser après chaque
   amélioration. Ne jamais laisser le projet dans un état qui ne compile pas.
3. Une tâche qui échoue 3 fois est annulée proprement, notée ici, et on passe à la suivante.
4. Ce journal est tenu à jour après chaque commit (fait / reste / décisions / à tester dans Unity), pour qu'une autre
   session puisse reprendre.
5. Aucune fausse fonctionnalité : pas de vrai paiement, pas de pub, pas de multijoueur simulé. Ce qui n'est pas réel
   reste marqué « BIENTÔT ».
6. Chaque asset ajouté (image, son, modèle) a des réglages d'import mobiles et est noté dans `CREDITS.md` ; libre de
   droits uniquement (CC0 de préférence).
7. Garde-fous du cahier des charges : pas de mécanique qui punit le joueur s'il ne revient pas, pas de compte à rebours
   anxiogène, pas d'incitation à jouer de façon excessive. L'envie de revenir doit venir du plaisir, pas de la pression.

## Plan de la nuit (ordre prévu)

| Étape | Contenu | État |
|---|---|---|
| N0 | Branche, journal archivé, demande recopiée, plan | fait |
| N1 | Caméra des sauts : le rider reste au centre de l'écran en l'air (il sortait par le bas) | fait |
| N2 | Rider de l'accueil : le faire tourner dans tous les sens au doigt, zoom, retour de face | fait |
| N3 | Rider plus animé en course (bras, flexion, grabs, réceptions, regard…) | fait |
| N4 | Pistes : niveaux verte, bleue, rouge, noire ; petites pistes à virages, toutes différentes | fait |
| N5 | Plan des pistes : choisir sa piste sur un plan de station, étoiles et records par piste | fait |
| N6 | Page PROFIL | à faire |
| N7 | Page PREMIUM : abonnement et prix ; souscription « BIENTÔT » (aucun paiement réel) | à faire |
| N8 | Interface beaucoup plus développée, inspirée des jeux connus | à faire |
| N9 | Bilan final | à faire |

Ordre choisi : d'abord les deux corrections courtes et sûres (caméra, rider qu'on fait tourner), puis l'animation,
puis les pistes (le plan des pistes en dépend), enfin les pages et l'interface. L'interface, « surtout » dans la
demande, reçoit la plus grande part de la fin de nuit.

## Fait, commit par commit

| # | Commit | Contenu |
|---|---|---|
| 1 | `5efecb5` | N0 : branche créée, journal du 9 décembre archivé, demande recopiée, règles et plan |
| 2 | `4d30d03` | N1 : caméra des sauts, retard vertical borné, rider visé et recentré en l'air, 3 tests |
| 3 | `39fe84e` | N2 : rider de l'accueil manipulable (tourner, vue d'au-dessus, zoom, double toucher), 6 tests |
| 4 | `0bc8c20` | N3 : rider plus animé en course, couche de style déterministe (`RiderStyle`), 13 tests |
| 5 | `4e22f45` | N4 : 4 petites pistes à virages (verte à noire), niveaux des cartes, balises colorées, 47 tests |
| 6 | (ce commit) | N5 : plan des pistes, 3 étoiles par piste (arrivée, chrono, sans chute), étoiles à l'arrivée, 6 tests |

## N1 : caméra des sauts

**Cause.** En l'air, la hauteur suivie par la caméra était lissée en 0,3 s (pour une caméra souple), sans limite. Un
rider qui retombe d'un tremplin à 8 à 15 m/s laissait la caméra 2,5 à 4 m plus haut que lui (retard ≈ vitesse × 0,3 s).
Le rider, déjà placé aux trois quarts de la hauteur de l'écran, descendait encore de 25° environ : il sortait par le bas
de l'image. Le test le mesure : plus de 2,5 m de retard sur un saut type avec l'ancien calcul.

**Correction** (`Simulation/VerticalFollow.cs`, `Camera/RiderCameraController.cs`) :

- la hauteur suivie reste lissée, mais ne s'écarte jamais de plus de 0,35 m du rider au sol et de 0,6 m en l'air
  (1,2 m pendant une chute) : quand l'écart atteint la borne, la caméra accompagne la chute à la vitesse du rider ;
- si la borne se resserre d'un coup (réception), l'écart se réduit à 2 m/s au plus : aucun saut d'image ;
- en l'air, la caméra vise le rider lui-même et le remonte vers le centre de l'écran (56 % de la hauteur au lieu de
  72 %) : on voit ses rotations et ses grabs ; le regard le suit de plus près ;
- au sol, rien ne change (mêmes lissages, même cadrage dans le bas de l'écran).

Réglages nouveaux dans `Camera_Default` (section « Virages et sauts ») : `Air Screen Y`, `Max Vertical Lag Ground`,
`Max Vertical Lag Air` ; section « Chute » : `Crash Max Vertical Lag`. Les réglages caméra passent en version 4 :
l'asset existant reprend les valeurs de référence tout seul à l'ouverture du projet (message dans la Console).

Tests (`VerticalFollowTests`, 3) : sur un saut type (départ à +5 m/s, réception 8 m plus bas), le retard reste sous
0,6 m et la caméra ne bouge jamais plus vite que le rider ; des bosses de 20 cm restent lissées (la borne ne rend pas la
caméra raide) ; le ressort atteint sa cible sans la dépasser.

## N2 : le rider de l'accueil, qu'on fait tourner dans tous les sens

Sur l'accueil, la zone libre au centre (entre les deux colonnes de boutons, au-dessus de la rangée du bas) fait
maintenant comme la boutique et la personnalisation, en plus complet (`UI/ShowcaseTurntable.cs`) :

- **glisser à gauche ou à droite** : le rider tourne sur lui-même (tour complet), avec un élan qui s'éteint au lâcher ;
- **glisser vers le haut ou le bas** : la caméra monte autour de lui jusqu'à une vue plongeante de 55° (on voit le
  dessus du casque et de la planche) ou descend en légère contre-plongée (8°) ;
- **pincer à deux doigts** (ou la molette sur ordinateur) : gros plan jusqu'à 0,55 fois la distance normale (la caméra
  vise alors le buste plutôt que le bassin), recul jusqu'à 1,45 fois ;
- **double toucher** : retour en douceur de face, à la distance normale ;
- en quittant la page ou au retour d'une course, le rider se représente de face.

Les boutons gardent la priorité : un doigt posé sur un bouton ne fait pas tourner le rider. L'aide « Glisse pour faire
tourner · pince pour zoomer » ne s'affiche sur l'accueil qu'au début (après 1,5 s), tant qu'on n'a jamais manipulé
d'aperçu ; elle disparaît dès le premier geste.

Technique : `UiCanvas.Drag` gère un second doigt (pincement, sans rotation pendant qu'on pince) et les touchers très
brefs (posés et levés dans la même image, pour le double toucher) ; la molette est lue par `UnityUiCanvas`. La caméra
des menus (`RiderCameraController.SetShowcaseOrbit`) applique l'élévation et la distance, lissées ; le fond illustré,
attaché à la caméra, suit. Tests : 4 sur l'aperçu (`ShowcaseTurntableTests` : rotation et bornes, élan, pincement et
molette, double toucher), 2 sur les doigts (`UiCanvasInputTests` : pincement, toucher bref). Les tests de l'interface
compilent désormais aussi `UiKit` et la simulation, dont l'aperçu dépend (quelques fonctions ajoutées aux remplaçants
de Unity de `Tools/UiTests`).

## N3 : un rider plus animé en course

Le rider avait déjà une animation procédurale (flexion, inclinaison, bras d'équilibre, grabs, chute), mais en ligne
droite ou sur un saut sans figure il restait presque immobile : c'est ce qui donnait l'impression d'un rider « stagné ».
Une couche de style s'ajoute (`Simulation/RiderStyle.cs`, appliquée par `Player/RiderPoseAnimator.cs`). Tout est
purement visuel : la physique, le score et la caméra n'en savent rien.

- **En ligne droite**, après 2 à 6 s sans virage, un mouvement au hasard, jamais deux fois le même de suite :
  - un appui sur le nez (la queue se lève, la planche pivote autour du nez resté sur la neige) ;
  - un appui sur la queue ;
  - deux rebonds sur les genoux ;
  - un coup d'œil en arrière par-dessus l'épaule (vers la caméra).

  Ces mouvements se font entre 11 et 86 km/h. Au-delà, le rider se groupe et ils s'atténuent. Toute commande (virage,
  frein, saut) les relâche en 0,2 s, et aucun n'arrive dans les 1,2 s qui suivent une réception.
- **Dans les virages**, les bras accompagnent le mouvement. Côté pointes, ils « conduisent » le virage devant soi, vers
  la neige. Côté talons, le bras arrière s'ouvre vers l'arrière et le bras avant se lève. Les bras montent davantage
  quand on tourne.
- **En montant un tremplin**, le rider se charge sur ses jambes, bras en arrière, puis se détend au décollage.
  **À l'ollie**, la queue claque et le nez se lève (14°) avant que la planche se remette à plat.
- **Pendant un saut sans figure**, un style au hasard. Toute commande de figure l'annule aussitôt, pour tout le saut.
  - Shifty : la planche pivote de 32° sous le buste puis revient dans l'axe avant la réception.
  - Genoux groupés au sommet, jambes tendues pour la réception.
  - Bras grands ouverts.
- **Aux grosses réceptions** (impact ≥ 4,5 m/s ou plus de 1,2 s de vol, réception propre), une main se pose sur la neige.
  Le plus souvent derrière soi, parfois devant. Le corps bascule vers elle, puis se relève en 0,7 s.
- **Après une figure posée parfaitement** (rotation d'au moins 360°, flip, grab tenu, ou très gros saut), une courte
  célébration (1,15 s) : poing levé deux fois, bras tendu vers la suite de la piste, ou bras en V pour les grosses
  figures (720° et plus, flips). Rien après une réception ratée ou un petit saut. Un nouveau saut ou une chute
  l'arrête.
- **À grande vitesse** (plus de 50 km/h environ), de petites vibrations du bassin et de l'inclinaison font sentir la
  neige.

Réglages, dans l'inspecteur du rider (`RiderPoseAnimator`, section « Style ») : `Style Moves` (tout couper),
`Press Angle`, `Shifty Angle`, `Ollie Tilt`, `Speed Chatter`. Le rider est créé par le code, donc les nouvelles valeurs
s'appliquent sans rien régénérer. Le personnage humanoïde suit ces poses comme les autres (mêmes cibles).

Tests (`RiderStyleTests`, 13) :

- mouvements variés en ligne droite, jamais deux fois le même de suite, tous terminés proprement ;
- rien pendant un virage, un freinage, un dérapage, en l'air, trop lent ou trop vite ;
- relâchement en 0,2 s sur une commande ou un saut ;
- calme après une réception ;
- styles de vol variés, effacés à la réception ; le shifty revient avant une réception normale ; annulation par une
  figure ;
- célébration seulement après une vraie figure parfaite, après la main posée, arrêtée par un saut ou une chute ;
- main posée seulement aux grosses réceptions ;
- charge sur un tremplin seulement ;
- même course, mêmes mouvements (déterministe).

## N4 : des pistes avec des virages, de la verte à la noire

Avant, toutes les cartes générées étaient une longue piste presque droite (de légers méandres). Quatre petites pistes
dessinées s'ajoutent, chacune avec son niveau, comme dans une station :

| Piste | Niveau | Longueur | Vitesse max | Caractère |
|---|---|---|---|---|
| LES MARMOTTES | verte | 900 m (≈ 1 min) | 55 km/h | large (48 m), douce (11° au plus), trois grands virages, 3 petits tremplins (1,2 m), presque aucun obstacle |
| LE GRAND LACET | bleue | 1,1 km | 66 km/h | un grand S (40° à droite puis 42° à gauche), 3 tremplins (2 m), bosses avant l'arrivée |
| LA COMBE AUX SAPINS | rouge | 1,1 km | 76 km/h | étroite (32 m), deux S serrés dans une forêt dense, sapins sur la piste, 3 tremplins (2,5 m) |
| LE MUR | noire | 1,2 km | 86 km/h | très étroite (26 m), raide (jusqu'à 29°), virages secs, mur couvert de bosses, rochers, 3 gros tremplins (3 à 3,8 m) |

Comment c'est fait :

- **Le tracé** (`Simulation/PisteLayout.cs`) : une piste est une suite de tronçons (longueur, cap en fin de tronçon,
  pente, tremplins, obstacles, forêt, bosses). Le cap et la pente passent en douceur d'un tronçon à l'autre ; l'axe et
  l'altitude sont leurs intégrales exactes (tabulées au mètre). Les pistes sont décrites dans `MapCatalog`.
- **La neige** (`EndlessCourse`, seulement pour ces pistes : les autres cartes ne changent pas) : l'altitude d'un point
  est celle de l'axe au pied de la perpendiculaire. La neige descend donc dans le sens de la piste et reste à plat en
  travers, même dans un virage. Les largeurs (zone praticable, berges) sont mesurées en travers de la piste, et les
  bosses ont leurs crêtes en travers.
- **Les virages** ont un rayon d'au moins deux demi-largeurs de piste, berges comprises (70 m au plus serré, sur la
  noire).
- **Les tremplins** ne sont que dans les lignes droites prévues pour eux, 16 m après le début du tronçon. Leur élan et
  leur réception sont dégagés, berges comprises : sur une piste étroite, ils débordent sur les berges.
- **L'arrivée** est 30 m après la fin du tracé, en ligne droite. L'arche est perpendiculaire à la piste.
- **Le guidage de la glisse** vise le cap de la piste 0,8 s plus loin : le rider entame les virages comme un vrai
  rider. Sans rien toucher, il dérive vers l'extérieur des virages de 7 m (verte), 12 m (bleue) ou 15 m (rouge) et
  reste sur la piste. Sur la noire, il faut tourner.
- **La sortie de piste** est mesurée en travers de la piste.
- **Les balises** prennent la couleur du niveau, avec deux bandes blanches. Celles de droite (dans le sens de la
  descente) ont un sommet orange, comme les jalons des stations. C'est aussi le cas sur FORÊT (bleue), NUIT (rouge) et
  ALPES en Sans fin (rouge).
- **Les cartes existantes** reçoivent un niveau : ALPES rouge, FORÊT bleue, NUIT rouge, GRAND SOMMET noire.
- **Sans fin sur une petite piste** : le tracé se répète et se charge avec la distance (obstacles, couloir plus
  étroit, tremplins plus hauts, vitesse).
- **Interface** :
  - écran MAPS sur 4 colonnes (les grandes cartes en haut, les petites pistes en dessous), avec la pastille du niveau
    sur chaque carte ;
  - au départ, un panneau « ● ROUGE  LA COMBE AUX SAPINS » au-dessus du compte à rebours ;
  - sur l'accueil, la pastille du niveau à côté du nom de la carte.

  Le vrai plan des pistes vient à l'étape N5.
- **Le relief lointain** reste sous la piste dans les virages serrés : sommets supplémentaires sur les berges, rangées
  tous les 15 m au lieu de 30 m.
- **Le temps de référence** (bonus de temps) vaut environ 1,6 fois le temps d'un rider qui suit l'axe sans figure,
  comme FORÊT et NUIT : 95 s, 95 s, 85 s et 85 s.

Tests (`PisteLayoutTests`, 39 cas, plus 8 cas de départ ajoutés d'eux-mêmes aux `StartGroundingTests`), pour chaque
piste :

- tracé exact (axe, altitude, longueur parcourue contre une somme pas à pas), bouclage sans à-coup ;
- virages assez larges ;
- neige qui descend dans le sens de la piste (à moins de 3°) et à plat en travers ;
- largeurs mesurées en travers ;
- tremplins dans les lignes droites, élan et réception dégagés, trois par piste ;
- couloir libre ;
- balises au bord, régulières le long de la piste ;
- relief lointain sous la piste (toutes les cartes) ;
- quatre pistes différentes, de plus en plus raides, rapides et étroites ;
- autres cartes inchangées ;
- un rider qui suit l'axe arrive sans chute ni sortie, avant le temps de référence.

## N5 : le plan des pistes et les étoiles

Le bouton MAPS de l'accueil ouvrait une grille de huit cartes. Il ouvre maintenant un **plan des pistes**, comme le
plan d'une station de ski, et chaque piste a **trois étoiles** à gagner, comme dans les jeux à niveaux connus (trois
étoiles par niveau).

**Le plan** (`Runtime/UI/PisteMapScreen.cs`) :

- Les pistes sont tracées sur l'image du massif (`map_peak`, déjà dans le projet), chacune à la couleur de son niveau,
  avec un liseré blanc. Elles sont numérotées de 1 à 8, de la plus facile à la plus dure :

  | N° | Piste | Niveau |
  |---|---|---|
  | 1 | LES MARMOTTES | verte |
  | 2 | FORÊT | bleue |
  | 3 | LE GRAND LACET | bleue |
  | 4 | ALPES | rouge |
  | 5 | NUIT | rouge |
  | 6 | LA COMBE AUX SAPINS | rouge |
  | 7 | LE MUR | noire |
  | 8 | GRAND SOMMET | noire, en pointillés, « BIENTÔT » |

- Le tracé vient de la vraie forme de la piste : on relève l'axe de la piste générée, sans sa pente générale, et on
  l'exagère pour qu'il se lise sur le plan. Les virages d'une piste sur le plan sont donc ceux qu'on descend.
- À l'ouverture, les pistes se dessinent une à une. Sous chaque départ, une pastille montre les étoiles gagnées.
- Toucher une piste (son départ ou son tracé) la met en avant : trait plus épais et blanc autour, halo sur le départ,
  un petit point qui la descend toutes les 7 s. GRAND SOMMET répond « piste en préparation ».
- Sous le plan, la légende des niveaux et le compteur d'étoiles (« 6/21 »).
- La fiche à droite :
  - en-tête : image, numéro, niveau, « NUIT » s'il y a lieu, nom ;
  - difficulté et description ;
  - les 3 étoiles avec leur condition (« Moins de 1:25 ») ;
  - l'objectif suivant (« Objectif : finir sans chute »), ou « PISTE MAÎTRISÉE : 3 ÉTOILES ! » ;
  - le choix du mode (DESCENTE ou SANS FIN) ;
  - les records Descente (score, temps) et Sans fin (score, distance) ;
  - deux boutons :
    - CHOISIR : retour à l'accueil avec cette piste ;
    - JOUER : la course part tout de suite.
- Écrans étroits (4:3) : le plan garde ses proportions, se centre face à la fiche, la légende raccourcit.

**Les étoiles** (`Simulation/PisteStars.cs`), en Descente seulement (le Sans fin n'a pas d'arrivée) :

| Étoile | Condition |
|---|---|
| ARRIVÉE | finir la descente |
| CHRONO | finir en moins que le temps de référence de la piste (celui du bonus de temps) |
| SANS CHUTE | finir sans aucune chute |

Les temps de référence sont ceux des cartes :

| Piste | Temps de référence |
|---|---|
| ALPES | 1:40 |
| FORÊT | 2:05 |
| NUIT | 1:55 |
| LES MARMOTTES, LE GRAND LACET | 1:35 |
| LA COMBE AUX SAPINS, LE MUR | 1:25 |

Règles des étoiles :

- **Gagnées pour toujours**, même si l'on rejoue moins bien.
- **Gemmes** : une étoile gagnée pour la première fois rapporte 5 gemmes. 21 étoiles possibles, soit 105 gemmes.
- **Deux succès** :
  - « Trois étoiles » : les 3 étoiles d'une piste, 10 gemmes ;
  - « Étoile des neiges » : 15 étoiles, 20 gemmes.
- **Sauvegarde** : avec les records de chaque carte, et un champ à part pour ALPES (dont les records sont ailleurs).
  Les anciennes sauvegardes commencent à 0 étoile. Une valeur abîmée est nettoyée au chargement.

**À l'arrivée** (`ResultsScreen`), en Descente :

- Les trois places d'étoiles s'affichent à droite du titre, sous la barre des monnaies. Les étoiles gagnées tombent
  une à une en tournant, avec un son qui monte d'une note à chaque étoile et des éclats dorés. « NOUVELLE » s'affiche
  sur celles gagnées pour la première fois.
- Dans les récompenses, une ligne « Étoile CHRONO gagnée » (ou « 3 nouvelles étoiles ») avec ses gemmes.

Le temps de référence de la course est transmis au profil avec le résultat. Le bonus de temps et l'étoile CHRONO
comparent donc au même temps.

Tests (`PisteStarsTests`, 6 cas) :

- les trois étoiles se gagnent chacune de leur côté ;
- elles s'ajoutent d'une course à l'autre sans jamais se perdre ;
- les gemmes ne sont données qu'une fois ;
- les étoiles sont gardées par carte, ALPES compris ;
- le nettoyage d'une sauvegarde abîmée ;
- chaque carte jouable a un temps de référence. Sur les petites pistes, les tests de N4 vérifient déjà qu'un rider
  qui suit l'axe arrive avant ce temps.

## Décisions

- **« Que ça rende accro »** est compris avec les garde-fous du cahier des charges (règle 7) : une interface qui donne
  envie de jouer (objectifs clairs, récompenses visibles, belles animations, progression qu'on voit avancer), sans
  pression : pas de compte à rebours, rien de perdu si l'on ne revient pas, pas de mission « joue N parties ».
- **Premium** : la page est réelle (offre, prix, avantages), mais aucun paiement n'existe dans le jeu (aucune boutique
  d'applications n'est branchée) : le bouton d'abonnement reste marqué « BIENTÔT » (règle 5).
- **« Petites pistes »** : des pistes plus courtes (0,9 à 1,2 km, environ une minute) et plus étroites que les grandes
  cartes, qui tournent comme en montagne. Quatre plutôt que « 2 ou 3 » : une par niveau. Elles reprennent les images
  des cartes existantes (aucune nouvelle image).
- **Tremplins sur les pistes** : trois par piste, toujours au même endroit (une piste dessinée se rejoue et
  s'apprend), dans les lignes droites seulement.
- **Étoiles** : trois conditions simples, lisibles d'avance sur la fiche, gagnées pour toujours. Elles donnent un but
  à chaque piste sans pression : rien ne se perd, aucun délai. Seule une étoile neuve rapporte des gemmes.
- **Numéros du plan** : de 1 à 8 dans l'ordre de difficulté, pour que le plan se lise comme une progression.
- **Accueil** : le bouton garde son nom « MAPS » (celui des maquettes) ; la page s'appelle PLAN DES PISTES.

## À tester dans Unity

**N1, caméra des sauts** :

1. À l'ouverture du projet, la Console affiche une fois « Réglages caméra « Camera_Default » mis à jour (v4) ».
2. Jouer ALPES en Descente (grands tremplins) : pendant le saut, le rider monte vers le centre de l'écran et y reste,
   y compris quand il retombe ; on voit ses rotations ; la réception reste visible, sans à-coup de caméra.
3. Petits sauts et bosses : la caméra reste aussi calme qu'avant.
4. Réglages fins, en Play Mode, dans `Camera_Default` : `Air Screen Y` (0,5 = centre exact), `Max Vertical Lag Air`
   (plus petit = caméra qui colle davantage au rider).

**N2, rider de l'accueil** :

1. Sur l'accueil, attendre 2 s : l'aide « Glisse pour faire tourner · pince pour zoomer » apparaît sous le rider.
2. Glisser horizontalement au centre : le rider tourne, garde un peu d'élan au lâcher. Glisser vers le bas : la caméra
   monte (vue d'au-dessus) ; vers le haut : elle redescend. Le fond illustré reste en place derrière.
3. Molette (ordinateur) ou pincement (téléphone, Unity Remote) : gros plan sur le buste, puis recul.
4. Double clic ou double toucher : le rider revient de face. JOUER, puis retour au menu : il est de face.
5. Partir d'un bouton (BOUTIQUE, JOUER…) et glisser : le rider ne tourne pas, le bouton n'est pas déclenché si l'on
   sort du bouton.
6. Même chose en BOUTIQUE et en PERSONNALISATION (l'élévation et le zoom y marchent aussi).

**N3, rider plus animé** :

1. Descendre tout droit sans toucher aux commandes pendant 3 s. Toutes les 3 à 6 s, le rider fait l'un des mouvements
   suivants :
   - un appui sur le nez (la queue se lève) ;
   - un appui sur la queue (le nez se lève) ;
   - deux rebonds ;
   - un coup d'œil en arrière vers la caméra.

   Tourner pendant un de ces mouvements : il s'arrête aussitôt.
2. Enchaîner des virages : les bras bougent avec les virages (devant soi côté pointes, bras arrière ouvert côté talons).
3. Ollie : le nez se lève au décollage. Sauter sans figure : shifty, genoux groupés ou bras écartés selon le saut.
   Lancer une rotation ou un grab : le style s'efface.
4. Grand tremplin d'ALPES : en montant, le rider se charge sur ses jambes ; à une grosse réception, une main touche la
   neige.
5. Réussir un 360 (ou un flip, un grab tenu) avec une réception parfaite : poing levé, bras tendu ou bras en V
   (720°, flip). Rien après une réception ratée.
6. Vérifier que la planche ne s'enfonce pas dans la neige pendant les appuis (elle pivote autour de l'extrémité au
   sol) ; sinon réduire `Press Angle`. Tout couper : décocher `Style Moves`.

**N4, petites pistes** :

1. Menu, MAPS : 8 cartes. En bas : LES MARMOTTES (pastille VERTE), LE GRAND LACET (BLEUE), LA COMBE AUX SAPINS
   (ROUGE), LE MUR (NOIRE). Choisir LES MARMOTTES, mode Descente, JOUER.
2. Au départ, le panneau « ● VERTE  LES MARMOTTES » s'affiche au-dessus du compte à rebours. La piste tourne : trois
   grands virages, balises vertes (sommet orange à droite), trois petits tremplins dans les lignes droites.
3. Sans toucher aux commandes, le rider suit à peu près les virages. L'arrivée est en ligne droite, sous l'arche.
4. LE MUR : très raide, il faut tourner. Sortir de la piste fait chuter.
5. Dans les virages serrés (LA COMBE AUX SAPINS, LE MUR), vérifier :
   - pas de trou ni de marche dans la neige ;
   - le relief lointain ne traverse pas les berges ;
   - aucun sapin sur la réception d'un tremplin ;
   - la neige n'est pas penchée en travers de la piste.
6. Sans fin sur une petite piste : la piste continue (le tracé se répète).
7. FORÊT et NUIT : les balises sont maintenant bleues et rouges.
8. Sur téléphone, vérifier que la construction des segments ne fait pas d'à-coups : les petites pistes demandent un peu
   plus de calcul par sommet.

**N5, plan des pistes et étoiles** :

1. Accueil, MAPS : le plan des pistes s'ouvre et les huit pistes se dessinent une à une, chacune à sa couleur. La piste
   choisie est en avant, un point blanc la descend.
2. Toucher le départ ou le tracé d'une autre piste : la fiche change. Toucher la 8 (pointillés) : « GRAND SOMMET :
   piste en préparation ».
3. Choisir LE MUR, CHOISIR : retour à l'accueil, message « Piste LE MUR choisie », la carte de l'accueil montre LE MUR
   et NOIRE. Rouvrir MAPS, choisir une piste, JOUER : la course part directement.
4. Finir LES MARMOTTES en Descente sans chute et en moins de 1:35. À l'arrivée :
   - les trois étoiles tombent une à une, avec « NOUVELLE » ;
   - les récompenses indiquent « 3 nouvelles étoiles » et +15 gemmes ;
   - le succès « Trois étoiles » est obtenu.
5. Refaire la même piste : les étoiles tombent encore, sans « NOUVELLE » ni gemmes. Le plan affiche 3 étoiles sous le
   départ 1, et la fiche « PISTE MAÎTRISÉE : 3 ÉTOILES ! ».
6. Finir une course avec une chute : la place SANS CHUTE reste vide.
7. Sur la fiche, passer en SANS FIN : « Les étoiles se gagnent en mode DESCENTE ». En Sans fin, l'écran d'arrivée n'a
   pas d'étoiles.
8. Écran 4:3 (iPad, ou Game view en 4:3) : le plan est centré face à la fiche, rien ne se chevauche.

## Bloqué

Rien pour l'instant.
