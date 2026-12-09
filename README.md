# SNOW RUSH

Jeu mobile de snowboard arcade en 3D (Android / iOS) — Unity 6 LTS, URP, C#.

> **État actuel : deux modes jouables — « Descente » et « Sans fin » — sur trois cartes — ALPES, FORÊT et NUIT —,
> avec menus et progression sur l'appareil.**
> Menu principal → **JOUER** → compte à rebours → descente de 1,2 à 1,5 km selon la carte (figures nommées, points,
> combo jusqu'à x10, pièces, chutes, pause) → écran de fin (score, EXP, récompenses, succès) → **MENU** ou **REJOUER**.
> Mode **Sans fin** (carte du mode sur l'accueil → SANS FIN) : piste générée à l'infini par segments, de plus en plus
> rapide et chargée, combo x1/x2/x3/x5/x10, trois vies, record de distance.
> Cycle jour/nuit selon l'heure du téléphone (ou toujours jour / toujours nuit), ciel étoilé et projecteurs de piste
> la nuit ; la carte NUIT est toujours de nuit. Sons provisoires calculés par code (glisse, carre, vent, saut,
> réception, chute, pièces, figures, compte à rebours), volume réglable.
> Autour : choix du mode et de la carte, personnalisation (11 planches à débloquer avec les pièces et gemmes gagnées
> en jeu, essayées sur le rider), records par carte, succès, paramètres, crédits.
> Le rider (modèle 3D texturé et riggé, voir [Art/Rider](Assets/SnowRush/Art/Rider/README.md)), le ciel, la neige,
> les rochers, les montagnes, la planche, les pièces et les éléments graphiques de l'interface sont en première
> version réelle ; les tremplins et l'arche d'arrivée restent **provisoires** (formes simples). L'interface est
> rendue par un Canvas uGUI (l'ancien rendu IMGUI reste en secours, voir [Architecture](docs/ARCHITECTURE.md#interface)).
> Les modes Snowpark / Freeride, la carte GRAND SOMMET, les amis, la boutique payante et le Premium sont
> affichés **« BIENTÔT »** : verrouillés, rien n'est vendu ni simulé.

## Démarrer

1. Installer **Unity 6.6 (6000.6.12f1)** via Unity Hub (passage à la prochaine LTS avant publication), avec les modules *Android Build Support* et/ou *iOS Build Support*.
2. Unity Hub → *Add project from disk* → sélectionner ce dossier.
   Si votre version de Unity 6 diffère de celle indiquée dans `ProjectSettings/ProjectVersion.txt`, acceptez la mise à jour.
3. Une fois le projet ouvert : menu **Snow Rush → Setup → Tout configurer (projet + scène d'essai)**.
   - configure le projet pour le mobile (paysage, IL2CPP/ARM64, espace linéaire) ;
   - crée le pipeline URP avec trois profils de qualité (Low / Medium / High) ;
   - active le nouvel Input System si nécessaire (Unity demande alors un **redémarrage** : acceptez) ;
   - génère la scène `Assets/SnowRush/Scenes/Phase1_Playground.unity`.
4. Appuyer sur **Play**, puis sur **JOUER** dans le menu (clic dans la vue *Game*, ou toucher l'écran).
   Après une mise à jour du projet (`git pull`), relancer **Snow Rush → Setup → 2. Générer la scène d'essai** :
   la scène n'est pas versionnée, c'est cette commande qui ajoute les nouveaux éléments de jeu.
5. Le rider (`Assets/SnowRush/Art/Rider`) est installé automatiquement par la génération de la scène.
   *(Optionnel)* Pour essayer un autre personnage (ex. Mixamo) : le déposer dans `Assets/SnowRush/Art/Characters`
   puis régénérer la scène — voir [Art/Characters/README.md](Assets/SnowRush/Art/Characters/README.md).

### Contrôles

| Action | Téléphone | Éditeur (souris) | Clavier |
|---|---|---|---|
| Diriger | Glisser le doigt à gauche / droite (joystick flottant affiché sous le doigt) | Clic maintenu + glisser | ← → ou Q/A, D |
| Virage serré (dérapage) | Glisser jusqu'au bout de la course | idem | Maj + direction |
| Freiner (planche en travers) | Au sol : glisser franchement vers le bas et garder le doigt | idem | ↓ ou S |
| Sauter | Swipe rapide vers le haut, ou bouton **SAUT** | Glisser vite vers le haut | Espace |
| Spin | En l'air : glisser à gauche / droite | idem | ← → |
| Backflip / frontflip | En l'air : glisser vers le haut / le bas | idem | ↑ ↓ (Z/W, S) |
| Grab | En l'air : maintenir le bouton **GRAB**, ou poser un nouveau doigt et le garder immobile | — | J ou E |
| Pause | Bouton pause (en haut à gauche) ou touche retour d'Android | Clic | Échap |
| Afficher / masquer l'écran de réglage (debug) | Tap à 3 doigts | — | F1 |

- **Flips engagés** : un glissement vers le haut (ou le bas) lance un tour complet qui va jusqu'au bout tout seul ;
  relâcher ou réappuyer ne l'arrête pas. Un nouveau glissement dans le même sens pendant le tour enchaîne un double
  (jusqu'à un triple).
- **Spins** : relâcher près d'un demi-tour, l'assistance termine la rotation.
- **Freinage** : plus le doigt descend, plus on freine ; on ralentit sans jamais s'arrêter net.
- Un grab maintenu à la réception ou une rotation inachevée donne une réception ratée ou une chute.
- Le bouton caméra du HUD alterne vue normale / proche / large (aussi dans les paramètres, avec la sensibilité
  de la direction, l'inversion des flips, la qualité graphique et l'affichage des FPS).

### Score (mode Descente)

- Chaque saut réussi rapporte des points selon le temps de vol, les rotations (spins par demi-tour, flips), les grabs,
  le départ en switch, et la qualité de réception (*Parfait* x1,5 · *Bien* x1 · *Approximative* : moitié des points).
- Combo : chaque figure réussie augmente le multiplicateur (x1 → x10). Il se perd en cas de chute, de réception
  approximative, ou après 7 s au sol sans nouvelle figure (le temps passé en l'air ne compte pas).
- Pièces : 10 points chacune. Arrivée : bonus de 30 points par seconde sous 1 min 40 (ALPES), 2 min 05 (FORÊT) ou
  1 min 55 (NUIT).

### Mode Sans fin

- La piste est générée sans fin autour du rider, par segments de 50 m raccordés sans couture (même graine = même
  piste) : virages de plus en plus marqués, sapins et rochers de plus en plus nombreux, un couloir toujours libre,
  un tremplin un segment sur deux au plus, pièces le long du couloir et au-dessus des tremplins.
- Difficulté (niveau 1 → 10 affiché) selon la distance : vitesse plafond de 72 à 100 km/h, pente de 12° à 19°.
- Score : figures comme en Descente, avec un combo x1 → x2 → x3 → x5 → x10 ; chaque mètre gagné rapporte
  1 point × combo ; pièces 10 points.
- Trois vies : la partie s'arrête à la troisième chute (obstacle, réception ratée ou sortie de piste).
- Records à part : meilleur score et plus longue distance ; succès « Longue route » (3 km d'une traite).

### Cartes et jour / nuit

- **ALPES** : la Descente est la piste faite à la main (1,2 km, grands sauts) ; le Sans fin, la piste générée.
- **FORÊT** : piste étroite qui serpente sous les sapins, un slalom entre les arbres avec toujours un passage libre,
  forêt dense sur les berges, un peu moins rapide. Descente de 1,4 km jusqu'à une arche d'arrivée.
- **NUIT** : toujours de nuit, sous les projecteurs (tous les 40 m), davantage de tremplins. Descente de 1,5 km.
- Sur FORÊT et NUIT, la Descente est le début de la piste générée de la carte ; le Sans fin la continue à l'identique.
  Réglages des cartes : `Assets/SnowRush/Scripts/Simulation/MapCatalog.cs`.
- **GRAND SOMMET** : « BIENTÔT » (aucune piste n'existe encore).
- *Paramètres → Jour / nuit* : AUTO (heure du téléphone : jour, crépuscule, nuit), JOUR ou NUIT. La nuit : ciel étoilé,
  lune, neige bleutée, projecteurs allumés (flaques de lumière sur la neige, sans lumière temps réel).

### Progression (enregistrée sur l'appareil)

- **Pièces** : celles ramassées en descente, plus un bonus à l'arrivée (score / 250). Une descente abandonnée
  (pause → MENU ou RECOMMENCER) garde les pièces ramassées.
- **EXP et niveaux** : 50 + score / 100 à l'arrivée (score / 200 pour une descente abandonnée) ; niveau suivant
  à 400 EXP, puis 200 de plus à chaque niveau.
- **Gemmes** : 10 par niveau gagné, et en récompense des 14 succès. Elles ne s'achètent pas.
- **Planches** : 11 designs ; certaines se débloquent avec un niveau minimum, puis s'achètent avec les pièces ou
  les gemmes gagnées en jeu. La planche équipée apparaît sur le rider.
- **Records** : score et temps (Descente), score et plus longue distance (Sans fin), gardés pour chaque carte ;
  combo, figure, rotation, vitesse, distance totale… (toutes cartes).
- Aucun achat avec de l'argent réel ni publicité pour l'instant : les boutons « + » et PREMIUM l'expliquent.
  Ils arriveront avec une vérification des achats côté serveur (voir [Choix techniques](docs/TECH_CHOICES.md)).
- *Paramètres → Réinitialiser* efface la progression (après confirmation) et garde les réglages.

## Tests

La physique de glisse est un module C# pur (sans dépendance à Unity), testé de deux façons :

- dans Unity : *Window → General → Test Runner → EditMode* ;
- sans Unity (CI, ligne de commande) : `dotnet test Tools/SimulationTests`.

L'interface a ses propres tests (géométrie du rendu `UiMeshBuilder`, formats des nombres `UiFormat`, découpage des
paragraphes `UiTextWrap`, en code pur) : Test Runner de Unity, ou `dotnet test Tools/UiTests` sans Unity.

Vérification rapide de compilation des scripts runtime sans Unity : `dotnet build Tools/RuntimeCompileCheck`
(contre les assemblies de référence UnityEngine 2021.3 ; ne couvre ni URP, ni l'Input System, ni les scripts Editor).

Sons du jeu en fichiers WAV, pour les écouter sans Unity : `dotnet run --project Tools/SoundPreview -- dossier`.

Carte vue de dessus de la piste générée (couloir libre, tremplins, sapins, rochers, pièces, projecteurs, arrivée),
pour régler la génération sans Unity : `dotnet run --project Tools/CoursePreview -- carte.png 0 1500 2 foret descente`
(début et fin en mètres, pixels par mètre, carte `alpes` / `foret` / `nuit` ou une graine, `descente` : ligne
d'arrivée de la carte).

## Documentation

- [Architecture](docs/ARCHITECTURE.md) — organisation du code, flux de données, correspondance avec les managers prévus.
- [Choix techniques](docs/TECH_CHOICES.md) — moteur, rendu, réseau, paiements, publicités, et ce qui devra être fourni.
- [Feuille de route](docs/ROADMAP.md) — phases, avancement, prochaines étapes.
- [Pipeline graphique](docs/ART_PIPELINE.md) — ciel HDRI, terrain, sapins, rochers, personnage ; ressources CC0 et budget mobile.
- [Journal de la nuit en cours](docs/JOURNAL_NUIT.md) — ce qui a été fait commit par commit, ce qu'il faut tester dans
  Unity et comment, ce qui reste à faire de votre côté.
- [Journal de la nuit du 9 décembre 2026](docs/JOURNAL_NUIT_2026-12-09.md) — corrections P1, images, envie de rejouer
  (P2), identité et optimisation (P3).
- [Journal de la nuit du 8 décembre 2026](docs/JOURNAL_NUIT_2026-12-08.md) — étapes A à G.
- [Images à générer](Assets/SnowRush/Art/Incoming/README.md) — liste, formats et prompts des illustrations de
  l'interface, et où les déposer.
