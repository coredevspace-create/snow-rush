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
| Rider | **SnowRushRider** : notre personnage, généré par `Tools/ArtGen/generate_rider.py` (Blender), squelette humanoïde, ~13 000 sommets, 10 matériaux nommés ; animé par `HumanoidRiderPose` | réel, première version |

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
Avec Blender 4.x installé :
```
blender --background --python Tools/ArtGen/generate_rider.py -- Assets/SnowRush/Art/Rider
```
Sorties : `SnowRushRider.fbx` (utilisé par Unity) et `SnowRushRider.blend` (à ouvrir et retoucher dans Blender).
Les proportions, rayons des volumes (veste, pantalon) et accessoires sont des paramètres en tête de script.
Les couleurs de la tenue sont définies côté Unity (`RiderCharacterTools.RiderLook`), par nom de matériau :
c'est la base de la personnalisation des tenues (Phase 3). Budget à surveiller : viser < 10 000 sommets sur mobile.
