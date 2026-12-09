# Journal de la mission de nuit — 10 décembre 2026

Branche de travail : **`nuit/2026-12-10`**, créée depuis `nuit/2026-12-09` (commit `31179b3`, fin de la nuit
précédente). Les branches `nuit/2026-12-09`, `nuit/2026-12-08` et `claude/admiring-cerf-g1crs1` ne sont pas touchées.
Journaux des nuits précédentes : [9 décembre](JOURNAL_NUIT_2026-12-09.md) (P1 à P3, images),
[8 décembre](JOURNAL_NUIT_2026-12-08.md) (étapes A à G).

## Où en est-on (à lire en premier pour reprendre)

- **N0 en cours** : branche créée, journal de la nuit précédente archivé, demande recopiée, plan ci-dessous.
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
| N0 | Branche, journal archivé, demande recopiée, plan | en cours |
| N1 | Caméra des sauts : le rider reste au centre de l'écran en l'air (il sortait par le bas) | à faire |
| N2 | Rider de l'accueil : le faire tourner dans tous les sens au doigt, zoom, retour de face | à faire |
| N3 | Rider plus animé en course (bras, flexion, grabs, réceptions, regard…) | à faire |
| N4 | Pistes : niveaux verte, bleue, rouge, noire ; petites pistes à virages, toutes différentes | à faire |
| N5 | Plan des pistes : choisir sa piste sur un plan de station, étoiles et records par piste | à faire |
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
| 1 | (ce commit) | N0 : branche créée, journal du 9 décembre archivé, demande recopiée, règles et plan |

## Décisions

- **« Que ça rende accro »** est compris avec les garde-fous du cahier des charges (règle 7) : une interface qui donne
  envie de jouer (objectifs clairs, récompenses visibles, belles animations, progression qu'on voit avancer), sans
  pression : pas de compte à rebours, rien de perdu si l'on ne revient pas, pas de mission « joue N parties ».
- **Premium** : la page est réelle (offre, prix, avantages), mais aucun paiement n'existe dans le jeu (aucune boutique
  d'applications n'est branchée) : le bouton d'abonnement reste marqué « BIENTÔT » (règle 5).

## À tester dans Unity

Rien encore pour cette nuit.

## Bloqué

Rien pour l'instant.
