# Crédits et licences des ressources

Toutes les ressources tierces du projet sont listées ici avec leur source et leur licence. Les ressources sans
source extérieure sont **créées pour le projet** (générées par nos scripts ou modélisées par code) : elles nous
appartiennent et ne demandent aucune attribution.

## Ressources tierces

| Ressource | Où dans le projet | Source | Licence | Attribution |
|---|---|---|---|---|
| Modèle 3D du rider | `Assets/SnowRush/Art/Rider/SnowRushRider_v2.fbx` | Généré avec [Meshy](https://www.meshy.ai) depuis notre image de référence, retexturé et riggé par `Tools/ArtGen/build_rider_from_meshy.py` | CC BY 4.0 | **Obligatoire** : « Modèle 3D du rider créé avec Meshy (meshy.ai), CC BY 4.0 » (écran Crédits du jeu) |
| Tenues des riders (Kaki, Glacier, Braise, Aurore), bandes réfléchissantes et vignettes | `Assets/SnowRush/Resources/Riders` (dont `rider_reflective_mask.png`), `Resources/UI/Riders` | Couleurs modifiées de la texture du rider ci-dessus, bandes réfléchissantes peintes dans ses UV, par `Tools/ArtGen/generate_rider_outfits.py` | CC BY 4.0 (œuvre dérivée) | même mention que le modèle 3D du rider |
| Ciel HDRI `kloofendal_48d_partly_cloudy_puresky` | `Art/ThirdParty/PolyHaven/HDRI` | [Poly Haven](https://polyhaven.com) | CC0 | facultative (créditée) |
| Textures `snow_02`, `rock_face_03`, `pine_bark` | `Art/ThirdParty/PolyHaven/Textures` | Poly Haven | CC0 | facultative (créditée) |
| Modèles `rock_07`, `rock_09` | `Art/ThirdParty/PolyHaven/Models` | Poly Haven | CC0 | facultative (créditée) |
| Police Barlow Condensed (Jeremy Tribby) | `Resources/UI/Fonts` (licence : `OFL-Barlow.txt`) | Google Fonts | SIL OFL 1.1 | licence jointe aux fichiers |
| Icônes Material Icons (Google) | rendues en PNG dans `Resources/UI/Icons` | `Tools/UiArt/third_party` (licence jointe) | Apache 2.0 | licence jointe |

Détail des fichiers Poly Haven et des retouches : `Assets/SnowRush/Art/ThirdParty/PolyHaven/CREDITS.md`.

## Créé pour le projet (aucune licence tierce)

- Interface : logo, pinceaux, cartes des modes et des pistes, avatar, designs des planches, icône du bonnet
  (`Tools/UiArt`).
- Pièces, planche 3D, sapins (texture de branches générée), montagnes, tremplins, décor de piste (filets,
  balises, banderoles, arche de départ, drapeaux) : modélisés par code ; textures du décor générées par
  `Tools/ArtGen/generate_decor_textures.py` (police Barlow, ci-dessus).
- Rendu : shaders `Assets/SnowRush/Shaders` (scintillement de la neige, traces de planche) écrits pour le projet ;
  texture de micro-facettes du scintillement générée par `Tools/ArtGen/generate_snow_sparkle.py` (bruit aléatoire).
- Personnages : le rider de base vient de Meshy (ci-dessus) ; ses tenues sont des recolorations de sa texture
  (ci-dessus) ; bonnet, sac à dos et lampe frontale sont modélisés par code (`Player/RiderAccessoryMeshes.cs`) ;
  vignettes des bonnets et des sacs (`Resources/UI/Accessories`) rendues avec Blender à partir de formes simples, par
  `Tools/ArtGen/generate_rider_outfits.py --accessories` ;
  contour lumineux et bandes réfléchissantes de nuit : shader écrit pour le projet
  (`Resources/Shaders/RiderNightGlow.shader`).
- Ciel de nuit, lune, projecteurs (mâts, halos, faisceaux, flaques de lumière) : shaders et maillages écrits pour le
  projet (`Shaders/SkyDayNight.shader`, `LightCone.shader`, `LampGlow.shader`, `Level/FloodlightMeshes.cs`).
- **Sons** (glisse, carre, vent, saut, réceptions, chute, pièces, figures, compte à rebours, arrivée, boutons) :
  calculés par le code du jeu au lancement (`Scripts/Simulation/SoundSynth.cs` : bruits filtrés et notes), aucun
  fichier audio ni enregistrement extérieur. Pour les écouter : `dotnet run --project Tools/SoundPreview -- dossier`.

## Règles

- Uniquement des ressources libres de droits pour un usage commercial (CC0 de préférence : Poly Haven, Kenney,
  Quaternius, ambientCG). Chaque ajout est noté dans ce fichier avec sa source et sa licence.
- Les fichiers Mixamo ne sont jamais versionnés (licence d'usage, pas de redistribution).
