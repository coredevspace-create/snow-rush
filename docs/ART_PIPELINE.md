# Pipeline graphique (passe « réalisme »)

## Ce qui est en place
| Élément | Implémentation | Statut |
|---|---|---|
| Ciel | HDRI Poly Haven sur un skybox *Panoramic*, sans mipmaps (pas de couture) | réel |
| Soleil | Lumière directionnelle alignée sur le soleil de l'HDRI (élévation 47.9°, cap 40°) | réel |
| Ambiance / brouillard | Trilight + brouillard linéaire, couleurs mesurées dans l'HDRI (zénith, horizon) | réel |
| Reflets | Cubemap du ciel calculé par *Generate Lighting*, sans lightmaps, lancé à la génération | réel |
| Neige de la piste | PBR Poly Haven `snow_02` : albédo, normal, carte de lissage (reflets scintillants) | réel |
| Montagnes | Terrain Unity 4.4 × 4.6 km, bruit *ridged*, neige/roche selon la pente, forêt | réel, procédural |
| Sapins | Mesh léger (~350 triangles) en cartes de branches, texture générée par `Tools/ArtGen/generate_fir_branch.py` | réel, procédural |
| Rochers | Modèles Poly Haven `rock_07` / `rock_09` | réel |
| Planche | Mesh généré par code (`BoardMesh` : spatules relevées, ligne de cotes), design appliqué sur le dessus (`BoardSkin`, textures `Resources/UI/Boards/boardtex_*`) | réel, première version |
| Pièces | Modèle doré à emblème montagne généré par code (`CoinMesh`) | réel, première version |
| Interface | Police Barlow Condensed (SIL OFL 1.1), icônes Material Icons (Apache 2.0) ; logo, pinceaux, cartes des modes et des pistes, designs des planches générés par `Tools/UiArt` (SVG → PNG) | réel, première version |
| Tremplins, arche d'arrivée | Formes simples | **provisoire** |
| Rider | **SnowRushRider v2** : modèle généré avec Meshy (CC BY 4.0, attribution obligatoire) depuis notre image de référence, texturé et riggé par `Tools/ArtGen/build_rider_from_meshy.py` ; ~9 800 sommets, 1 matériau (2048² + carte métal/lissage), 22 os ; animé par `HumanoidRiderPose`, taille réelle 1,78 m | réel, première version |

## Alignement ciel / soleil
Le soleil de l'HDRI a été mesuré dans l'image (pixel le plus lumineux) : u = 0.595, élévation 47.9°.
Le shader *Skybox/Panoramic* lit la texture avec la direction tournée de `_Rotation` autour de Y :
`longitude = atan2(z, x) + _Rotation` et `u = 0.5 − longitude / 2π`.
`RealisticArt.SkyRotationForSunYaw(cap)` en déduit la rotation pour placer le soleil au cap voulu, et la
lumière directionnelle prend la même direction. Changer `RealisticEnvironment.SunYaw` déplace les deux.

## Budget mobile (à valider sur appareil)
- Terrain : `heightmapPixelError` 6, sans ombres portées, sans détails. Arbres du terrain jusqu'à 1 100 m (≈ 2 400 instances).
- Sapins : ~350 triangles, alpha-clip et *mipmaps preserve coverage* (évite la « fonte » des branches au loin).
- À faire : réglages de compression par plateforme (ASTC), niveaux de qualité pour la distance des arbres,
  imposteurs pour les arbres lointains si le GPU des appareils d'entrée de gamme le demande.

## Régénérer la texture des branches
```
python3 Tools/ArtGen/generate_fir_branch.py
```

## Régénérer le rider
Entrées : le modèle Meshy exporté en OBJ (non versionné : export du compte Meshy du projet) et l'image de
référence `Tools/ArtGen/RiderSource/SnowRushRider_reference.webp`. Python 3.11 :
```
pip install bpy==4.2.0 scipy pillow xatlas
python Tools/ArtGen/build_rider_from_meshy.py <modele.obj> Tools/ArtGen/RiderSource/SnowRushRider_reference.webp Assets/SnowRush/Art/Rider
```
Le script (≈ 1 min) : soude et met à l'échelle le mesh, crée les UV (xatlas), recale la silhouette du modèle sur
celle de l'image (ajustement affine puis déformation « demons »), projette les couleurs (face nette, dos
reconstitué, flancs moyennés), place le squelette (noms Mixamo → mapping *Humanoid* automatique de Unity),
calcule les poids (*bone heat* de Blender + règles : gants rigides, bottes sur le pied, côtés séparés) et exporte
`SnowRushRider_v2.fbx`, les deux textures et un rendu de contrôle ; la source Blender va dans
`Tools/ArtGen/RiderSource/SnowRushRider_v2.blend` (hors de `Assets` : Unity n'essaie pas de l'importer).

Côté Unity, `RiderCharacterTools` remplace le matériau `Rider_Body` du FBX par un matériau URP Lit
(`Art/Materials/Rider/Rider_Body.mat`, régénéré) : une autre tenue = une autre texture sur le même modèle (Phase 3).
Si le fichier du modèle disparaît ou change de nom (mise à jour du rider), `RiderSceneRepair` réinstalle le rider dans
la scène ouverte, dès le rechargement des scripts. En jeu, un personnage manquant ou inutilisable laisse la place au
corps provisoire, avec un avertissement dans la console : jamais une planche sans rider.

Retouches à la main : ouvrir `Tools/ArtGen/RiderSource/SnowRushRider_v2.blend` dans Blender 4.2, peindre la
texture (Texture Paint) ou corriger des poids (Weight Paint), puis réexporter en FBX avec les réglages de
`export()` dans le script (axes -Z avant / Y haut, sans os terminaux, sans animation).
Budget : < 10 000 sommets et une seule texture 2048 (réduire à 1024 sur les appareils d'entrée de gamme).

Crédits obligatoires dans le jeu : « Modèle 3D du rider créé avec Meshy (meshy.ai), CC BY 4.0 ».
L'écran Crédits (Paramètres → Crédits) affiche aussi Barlow Condensed (SIL OFL 1.1, licence dans
`Resources/UI/Fonts/OFL-Barlow.txt`), Material Icons (Apache 2.0, licence dans `Tools/UiArt/third_party`) et
Poly Haven (CC0).

## Régénérer les images de l'interface
```
python3 Tools/UiArt/make_ui_art.py
node Tools/UiArt/render.js
```
Le premier script dessine chaque élément en SVG dans une page (`Tools/UiArt/build/art.html`, non versionnée) ;
le second la photographie avec Playwright (Chromium) en PNG transparents dans `Assets/SnowRush/Resources/UI`.
