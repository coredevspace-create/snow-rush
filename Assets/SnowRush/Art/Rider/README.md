# SnowRushRider (v2) — notre personnage

Rider semi-réaliste stylisé : casque noir, masque à verres irisés, cagoule, veste kaki et noire à capuche,
pantalon cargo noir, gants, boots à semelles blanches. Taille : 1,78 m.

| Fichier | Rôle |
|---|---|
| `SnowRushRider_v2.fbx` | Modèle pour Unity : ~9 800 sommets, 19 200 triangles, 1 matériau `Rider_Body`, squelette humanoïde de 22 os (noms Mixamo), 4 influences max par sommet. Utilisé automatiquement par **Snow Rush > Setup > 2. Générer la scène d'essai** (ou **Snow Rush > Personnage > Utiliser notre rider**). |
| `SnowRushRider_v2_Albedo.jpg` | Couleurs (2048 × 2048, sRGB). |
| `SnowRushRider_v2_MetalSmooth.png` | Carte métal/lissage URP (R = métal, A = lissage, linéaire) : verres brillants, casque satiné, tissu mat. |
| `SnowRushRider_v2_Preview.png` | Rendu de contrôle : pose de référence (face, dos) et posture de ride. |

## Origine et licence
- **Modèle 3D de base** : généré avec [Meshy](https://www.meshy.ai) à partir de notre image de référence,
  sous licence [Creative Commons Attribution 4.0 (CC BY 4.0)](https://creativecommons.org/licenses/by/4.0/).
  **L'attribution est obligatoire** : « Modèle 3D du rider créé avec Meshy (meshy.ai), CC BY 4.0 » doit figurer
  dans les crédits du jeu.
  Modifications apportées : maillage soudé et mis à l'échelle, UV, texture projetée depuis l'image de
  référence, squelette et poids de skinning, export FBX.
- **Image de référence** (`Tools/ArtGen/RiderSource/SnowRushRider_reference.webp`) : créée pour le projet avec ChatGPT.
- **Texture, squelette, poids** : `Tools/ArtGen/build_rider_from_meshy.py` (voir `docs/ART_PIPELINE.md`).
- **Source Blender** (mesh, UV, squelette, poids, matériau) : `Tools/ArtGen/RiderSource/SnowRushRider_v2.blend`,
  hors de `Assets` pour que Unity ne tente pas de l'importer.

## Limites connues (première version)
- Le dos du personnage n'existe pas sur l'image de référence : il est reconstitué (arrière du casque, sangle du
  masque, capuche, empiècement kaki) à partir des couleurs de face.
- L'éclairage de l'image de référence reste en partie dans la texture (ombres douces des plis).
- Pas de doigts articulés (les gants suivent la main d'un bloc) : suffisant pour la pose procédurale actuelle.
