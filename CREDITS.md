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

- Interface dessinée par code : pinceaux, couronne Premium, dégradés, avatar, designs de 8 planches, icône du bonnet
  (`Tools/UiArt/make_ui_art.py`).
- Images illustrées de l'interface : voir la section suivante.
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

## Images illustrées de l'interface (créées pour le projet)

Générées par IA par le propriétaire du projet, d'après les prompts de `Assets/SnowRush/Art/Incoming/README.md`
(originaux conservés dans ce dossier, jamais chargés par le jeu). Aucune ressource tierce n'y est intégrée ; aucune
attribution demandée. À garder en tête : les conditions d'utilisation de l'outil de génération employé doivent
autoriser l'usage commercial (à vérifier une fois, avec le compte qui a généré les images).

Préparation (marges transparentes retirées, recadrage selon l'usage, tailles mobiles, texture de planche déroulée sur
la forme 3D) : `python3 Tools/UiArt/import_incoming.py`. Réglages d'import Unity (Sprite, ASTC 4×4 ou 6×6 sur
mobile) : `Assets/SnowRush/Editor/UiTextureImporter.cs`.

| Image reçue (`Art/Incoming`) | Fichier du jeu (`Resources/UI`) | Usage |
|---|---|---|
| `ui_logo.webp` | `logo.png` (768 × 691) | Logo : accueil, écran de fin |
| `ui_icon_coin.webp` | `coin.png` (256 × 256) | Pièce : barre du haut, HUD, boutique, récompenses |
| `ui_icon_gem.webp` | `gem.png` (256 × 256) | Gemme : barre du haut, boutique, succès |
| `ui_icon_gift.webp` | `gift.png` (256 × 256) | Récompense du jour |
| `ui_icon_missions.webp` | `missions.png` (256 × 256) | Missions |
| `ui_icon_trophy.webp` | `trophy.png` (256 × 256) | Route de progression, records, succès |
| `ui_chest_closed.webp` | `chest_closed.png` (512 × 512) | Coffre gratuit, fermé |
| `ui_chest_open.webp` | `chest_open.png` (512 × 512, même cadrage que fermé) | Coffre ouvert |
| `ui_bg_menu_day.jpg` | `bg_menu_day.jpg` (copie) | Fond de l'accueil, de jour |
| `ui_bg_menu_night.jpg` | `bg_menu_night.jpg` (copie) | Fond de l'accueil, de nuit |
| `ui_bg_shop.jpg` | `bg_shop.jpg` (copie) | Fond de la boutique |
| `ui_bg_customize.jpg` | `bg_customize.jpg` (copie) | Fond de la personnalisation |
| `ui_bg_results.jpg` | `bg_results.jpg` (copie) | Fond de l'écran de fin |
| `ui_bg_rewards.jpg` | `bg_rewards.jpg` (copie) | Fond des écrans de récompense |
| `ui_map_alpes.jpg` | `map_alpine.jpg` (copie) | Carte ALPES |
| `ui_map_foret.jpg` | `map_forest.jpg` (copie) | Carte FORÊT |
| `ui_map_nuit.jpg` | `map_night.jpg` (copie) | Carte NUIT |
| `ui_map_sommet.jpg` | `map_peak.jpg` (copie) | Carte GRAND SOMMET (BIENTÔT) |
| `ui_mode_descent.jpg` | `card_descente.jpg` (copie), `card_descente_wide.jpg` (recadrée) | Mode DESCENTE : écran des modes, carte de l'accueil |
| `ui_mode_endless.jpg` | `card_endless.jpg` (copie), `card_endless_wide.jpg` (recadrée) | Mode SANS FIN |
| `ui_mode_snowpark.jpg` | `card_snowpark.jpg` (copie), `card_snowpark_wide.jpg` (recadrée) | Mode SNOWPARK (BIENTÔT) |
| `ui_mode_freeride.jpg` | `card_freeride.jpg` (copie), `card_freeride_wide.jpg` (recadrée) | Mode FREERIDE (BIENTÔT) |
| `tex_board_gold_rush.webp` | `Boards/board_gold_rush.png`, `Boards/boardtex_gold_rush.png` | Planche Gold Rush : vignette et dessus de la planche 3D |
| `tex_board_lightning.webp` | `Boards/board_lightning.png`, `Boards/boardtex_lightning.png` | Planche Éclair |
| `tex_board_midnight.webp` | `Boards/board_midnight.png`, `Boards/boardtex_midnight.png` | Planche Minuit |

## Règles

- Uniquement des ressources libres de droits pour un usage commercial (CC0 de préférence : Poly Haven, Kenney,
  Quaternius, ambientCG). Chaque ajout est noté dans ce fichier avec sa source et sa licence.
- Les fichiers Mixamo ne sont jamais versionnés (licence d'usage, pas de redistribution).
