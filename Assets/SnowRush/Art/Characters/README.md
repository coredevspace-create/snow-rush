# Personnage humanoïde d'essai (Mixamo, gratuit)

> Le jeu utilise par défaut **notre propre rider** (`Assets/SnowRush/Art/Rider`). Ce dossier sert seulement à
> essayer un autre personnage : un modèle déposé ici est prioritaire tant qu'il y reste.

Ce dossier accueille le personnage 3D du rider. Les fichiers ne sont **pas** versionnés : la licence
Mixamo permet de les utiliser dans le jeu, mais pas de redistribuer les fichiers bruts dans un dépôt public.

## Télécharger un personnage
1. Aller sur https://www.mixamo.com et se connecter (compte Adobe gratuit).
2. Onglet **Characters** : choisir un personnage (tenue d'hiver si possible).
3. **Download** avec : Format = **FBX for Unity (.fbx)**, Pose = **T-pose**.
4. Déposer le `.fbx` dans ce dossier (`Assets/SnowRush/Art/Characters`).

## L'utiliser
- Soit relancer **Snow Rush > Setup > 2. Générer la scène d'essai** : le premier modèle de ce dossier est utilisé automatiquement ;
- soit sélectionner le `.fbx` puis **Snow Rush > Personnage > Utiliser le modèle humanoïde sélectionné**.

L'outil règle l'import en *Humanoid*, place le modèle sur la planche, masque le corps provisoire et applique
la pose procédurale (flexion, inclinaison, bras, grabs, chutes) aux os du modèle.
Pour revenir en arrière : **Snow Rush > Personnage > Revenir au personnage provisoire**.

Statut : ce dossier sert aux **essais** (comparer un autre personnage). Le rider du jeu est dans
`Assets/SnowRush/Art/Rider` ; un modèle laissé ici le remplace tant qu'il y reste.
