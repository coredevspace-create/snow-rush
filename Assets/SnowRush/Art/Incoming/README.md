# Images à générer pour SNOW RUSH (dossier de dépôt)

Déposez ici, sur la branche `nuit/2026-12-09`, les images générées, **avec exactement ces noms** (minuscules, sans accent).
Sur GitHub : ouvrir ce dossier sur la branche `nuit/2026-12-09` → **Add file → Upload files** → glisser les images →
*Commit directly to the `nuit/2026-12-09` branch* → **Commit changes**. Plusieurs envois successifs sont possibles.

- Format : `.png` de préférence. Un `.webp` ou un `.jpg` est accepté avec le même nom (ex. `ui_logo.webp`) : il
  sera converti. Limite GitHub : 25 Mo par fichier.
- Taille : celle indiquée, ou le format le plus proche que l'outil propose (ChatGPT : 1024 × 1024, 1536 × 1024,
  1024 × 1536). Le recadrage est fait ensuite, d'après l'usage de chaque image.
- Fond transparent : demandé dans le prompt (ChatGPT sait le faire). Si l'outil ne sait pas, un fond uni d'une seule
  couleur, sans dégradé ni ombre, convient : il sera détouré.
- Une image manque ou ne plaît pas : pas grave, le jeu garde une version provisoire propre.
- Les images servent à l'interface. Elles ne remplacent pas les personnages en 3D (les vignettes des riders
  restent des rendus du vrai modèle).

Conseils : générer toutes les images dans la même conversation, pour garder le même style ; pour les paires
(jour/nuit, coffre fermé/ouvert), demander la seconde juste après la première (« the same image, but… ») ;
refaire une image qui contient du texte parasite (lettres, chiffres, filigrane), sauf le logo.

## Liste

| # | Priorité | Fichier | Usage | Format |
|---|---|---|---|---|
| 1 | Indispensable | `ui_logo.png` | Logo du jeu : accueil, écran de fin, chargement. Remplace le logo dessiné par code. | 1536 × 1024 (paysage), fond transparent |
| 2 | Indispensable | `ui_bg_menu_day.png` | Fond de l'accueil et des menus, de jour. Le rider 3D se tiendra debout au centre, devant l'image. | Paysage 16:9 (idéal 1920 × 1080 ; 1536 × 1024 accepté), opaque |
| 3 | Indispensable | `ui_bg_menu_night.png` | Le même fond, de nuit (thème nuit et carte NUIT). Doit rester lumineux pour que le rider se détache. | Paysage 16:9 (idéal 1920 × 1080 ; 1536 × 1024 accepté), opaque |
| 4 | Indispensable | `ui_mode_endless.png` | Carte du mode SANS FIN (accueil et écran des modes). Recadrée en carré sur l'écran des modes. | 1536 × 1024 (paysage), opaque |
| 5 | Indispensable | `ui_mode_descent.png` | Carte du mode DESCENTE (figures et pièces jusqu'à l'arrivée). | 1536 × 1024 (paysage), opaque |
| 6 | Indispensable | `ui_map_alpes.png` | Carte ALPES dans MAPS (« Piste du Rocher, grands sauts »). Recadrée en bandeau large. | 1536 × 1024 (paysage), opaque |
| 7 | Indispensable | `ui_map_foret.png` | Carte FORÊT dans MAPS (« Slalom entre les sapins »). | 1536 × 1024 (paysage), opaque |
| 8 | Indispensable | `ui_map_nuit.png` | Carte NUIT dans MAPS (« Sous les projecteurs »). | 1536 × 1024 (paysage), opaque |
| 9 | Indispensable | `ui_icon_coin.png` | Pièce, la monnaie gagnée en jeu : barre du haut, HUD, boutique, récompenses. | 1024 × 1024 (carré), fond transparent |
| 10 | Indispensable | `ui_icon_gem.png` | Gemme, la monnaie rare (gagnée en jeu uniquement). | 1024 × 1024 (carré), fond transparent |
| 11 | Indispensable | `ui_chest_closed.png` | Coffre gratuit gagné en jouant, fermé (avant l'ouverture, contenu affiché à côté). | 1024 × 1024 (carré), fond transparent |
| 12 | Indispensable | `ui_chest_open.png` | Le même coffre, ouvert : fin de l'animation d'ouverture. | 1024 × 1024 (carré), fond transparent |
| 13 | Utile | `ui_bg_results.png` | Fond de l'écran de fin de partie (score, record, bouton REJOUER). | Paysage 16:9 (idéal 1920 × 1080 ; 1536 × 1024 accepté), opaque |
| 14 | Utile | `ui_bg_rewards.png` | Fond des écrans de récompense : coffres, calendrier de 7 jours, montée de niveau, route de progression. | Paysage 16:9 (idéal 1920 × 1080 ; 1536 × 1024 accepté), opaque |
| 15 | Utile | `ui_bg_shop.png` | Fond de la BOUTIQUE (écran séparé de la personnalisation). | Paysage 16:9 (idéal 1920 × 1080 ; 1536 × 1024 accepté), opaque |
| 16 | Utile | `ui_bg_customize.png` | Fond de PERSONNALISATION : le rider 3D tourne sur l'estrade, devant l'image. | Paysage 16:9 (idéal 1920 × 1080 ; 1536 × 1024 accepté), opaque |
| 17 | Utile | `ui_icon_gift.png` | Récompense du jour (calendrier de 7 jours) et pastille sur l'accueil. | 1024 × 1024 (carré), fond transparent |
| 18 | Utile | `ui_icon_missions.png` | Missions quotidiennes et hebdomadaires. | 1024 × 1024 (carré), fond transparent |
| 19 | Utile | `ui_icon_trophy.png` | Route de progression, records et succès. | 1024 × 1024 (carré), fond transparent |
| 20 | Utile | `ui_map_sommet.png` | Carte GRAND SOMMET (marquée BIENTÔT, affichée grisée avec un cadenas). | 1536 × 1024 (paysage), opaque |
| 21 | Bonus | `ui_mode_snowpark.png` | Carte du mode SNOWPARK (marqué BIENTÔT) : l'écran des modes reste homogène. | 1536 × 1024 (paysage), opaque |
| 22 | Bonus | `ui_mode_freeride.png` | Carte du mode FREERIDE (marqué BIENTÔT). | 1536 × 1024 (paysage), opaque |
| 23 | Bonus | `tex_board_gold_rush.png` | Planche « Gold Rush » (légendaire) : vignette et dessus de la planche 3D. | 1024 × 1536 (portrait), fond transparent |
| 24 | Bonus | `tex_board_midnight.png` | Planche « Minuit » (épique). | 1024 × 1536 (portrait), fond transparent |
| 25 | Bonus | `tex_board_lightning.png` | Planche « Éclair » (épique). | 1024 × 1536 (portrait), fond transparent |

## Style commun (déjà inclus dans chaque prompt ci-dessous)

```text
SNOW RUSH mobile game art. Polished semi-realistic stylized illustration, like high-end 3D-rendered game key art with a soft painterly finish. Bold, clean, readable shapes, believable proportions, rich detail without clutter. Colorful mountain world: bright white powder snow with cool blue shadows, glacier blue and deep navy tones, warm golden-orange sunlight accents, touches of pink and violet in the sky. Crisp alpine air, sparkling snow, soft volumetric light, strong depth, warm key light from the upper left. Joyful, energetic, adventurous mood. No text, letters, numbers, logos, watermarks, signatures, UI elements, borders or frames, unless the request below explicitly asks for a title.
```

## Prompts complets (un copier-coller par image)

### Indispensable

**1. `ui_logo.png`** — Logo du jeu : accueil, écran de fin, chargement. Remplace le logo dessiné par code. — 1536 × 1024 (paysage), fond transparent

```text
SNOW RUSH mobile game art. Polished semi-realistic stylized illustration, like high-end 3D-rendered game key art with a soft painterly finish. Bold, clean, readable shapes, believable proportions, rich detail without clutter. Colorful mountain world: bright white powder snow with cool blue shadows, glacier blue and deep navy tones, warm golden-orange sunlight accents, touches of pink and violet in the sky. Crisp alpine air, sparkling snow, soft volumetric light, strong depth, warm key light from the upper left. Joyful, energetic, adventurous mood. No text, letters, numbers, logos, watermarks, signatures, UI elements, borders or frames, unless the request below explicitly asks for a title. Game logo. The title text "SNOW RUSH", spelled exactly, on two lines: "SNOW" on top, "RUSH" below and slightly larger. Heavy bold italic letters slanted forward for speed, icy white-to-glacier-blue gradient, thick deep navy outline, subtle 3D bevel, a thin layer of fresh snow on top of the letters with tiny icicles, a small sharp snowy mountain peak rising behind the word SNOW, a burst of powder snow and speed streaks sweeping out behind the letters, a few sparkles. Compact, centered, readable at small size. No other text. Isolated on a fully transparent background (PNG with alpha).
```

**2. `ui_bg_menu_day.png`** — Fond de l'accueil et des menus, de jour. Le rider 3D se tiendra debout au centre, devant l'image. — Paysage 16:9 (idéal 1920 × 1080 ; 1536 × 1024 accepté), opaque

```text
SNOW RUSH mobile game art. Polished semi-realistic stylized illustration, like high-end 3D-rendered game key art with a soft painterly finish. Bold, clean, readable shapes, believable proportions, rich detail without clutter. Colorful mountain world: bright white powder snow with cool blue shadows, glacier blue and deep navy tones, warm golden-orange sunlight accents, touches of pink and violet in the sky. Crisp alpine air, sparkling snow, soft volumetric light, strong depth, warm key light from the upper left. Joyful, energetic, adventurous mood. No text, letters, numbers, logos, watermarks, signatures, UI elements, borders or frames, unless the request below explicitly asks for a title. Wide panoramic background for the game's main menu, daytime. Eye-level view from a wide, flat snowy plateau at the top of a ski resort. Foreground (bottom quarter): smooth, flat, untouched snow, empty in the center where a 3D character will stand. Middle ground: snow-laden fir trees and a wooden chalet at the far left and far right edges, a chairlift and orange piste poles far away. Background: majestic snowy peaks with one iconic sharp summit exactly in the center, deep blue sky with light wispy clouds, bright late-morning sun from the upper left. The center stays clear and luminous; the left and right thirds are calmer and slightly darker because menu buttons will cover them. Sky and snow extend to the edges so the sides can be cropped.
```

**3. `ui_bg_menu_night.png`** — Le même fond, de nuit (thème nuit et carte NUIT). Doit rester lumineux pour que le rider se détache. — Paysage 16:9 (idéal 1920 × 1080 ; 1536 × 1024 accepté), opaque

```text
SNOW RUSH mobile game art. Polished semi-realistic stylized illustration, like high-end 3D-rendered game key art with a soft painterly finish. Bold, clean, readable shapes, believable proportions, rich detail without clutter. Colorful mountain world: bright white powder snow with cool blue shadows, glacier blue and deep navy tones, warm golden-orange sunlight accents, touches of pink and violet in the sky. Crisp alpine air, sparkling snow, soft volumetric light, strong depth, warm key light from the upper left. Joyful, energetic, adventurous mood. No text, letters, numbers, logos, watermarks, signatures, UI elements, borders or frames, unless the request below explicitly asks for a title. The same main menu background at night: same wide flat snowy plateau in the foreground with an empty center, same trees, chalet and iconic central summit. Clear starry deep-blue sky with a soft teal and violet aurora, a big full moon in the upper right, moonlight making the snow glow pale blue, warm golden light in the chalet windows, a line of warm floodlights along a distant ski slope. The image stays bright and readable, never pitch black: the foreground snow is clearly lit. Left and right thirds calmer for the menus.
```

**4. `ui_mode_endless.png`** — Carte du mode SANS FIN (accueil et écran des modes). Recadrée en carré sur l'écran des modes. — 1536 × 1024 (paysage), opaque

```text
SNOW RUSH mobile game art. Polished semi-realistic stylized illustration, like high-end 3D-rendered game key art with a soft painterly finish. Bold, clean, readable shapes, believable proportions, rich detail without clutter. Colorful mountain world: bright white powder snow with cool blue shadows, glacier blue and deep navy tones, warm golden-orange sunlight accents, touches of pink and violet in the sky. Crisp alpine air, sparkling snow, soft volumetric light, strong depth, warm key light from the upper left. Joyful, energetic, adventurous mood. No text, letters, numbers, logos, watermarks, signatures, UI elements, borders or frames, unless the request below explicitly asks for a title. Illustration for the ENDLESS game mode card. A small snowboarder in a khaki jacket seen from behind, carving down an endless winding slope that snakes far into the distance between rolling snowy hills and fir trees until it disappears at the horizon, under a huge sunset sky in pink, violet and orange. Long blue shadows, a plume of powder behind the board, a feeling of speed and of a ride that never ends. Keep the main subject in the center: the image will also be cropped to a square.
```

**5. `ui_mode_descent.png`** — Carte du mode DESCENTE (figures et pièces jusqu'à l'arrivée). — 1536 × 1024 (paysage), opaque

```text
SNOW RUSH mobile game art. Polished semi-realistic stylized illustration, like high-end 3D-rendered game key art with a soft painterly finish. Bold, clean, readable shapes, believable proportions, rich detail without clutter. Colorful mountain world: bright white powder snow with cool blue shadows, glacier blue and deep navy tones, warm golden-orange sunlight accents, touches of pink and violet in the sky. Crisp alpine air, sparkling snow, soft volumetric light, strong depth, warm key light from the upper left. Joyful, energetic, adventurous mood. No text, letters, numbers, logos, watermarks, signatures, UI elements, borders or frames, unless the request below explicitly asks for a title. Illustration for the DOWNHILL game mode card. A snowboarder in a khaki jacket flying off a snow kicker and grabbing the board, a trail of floating gold coins along a sunny groomed slope, red and blue slalom flags, orange safety nets along the sides, a finish arch with plain blank banners waiting at the bottom, high peaks and deep blue sky. Dynamic and joyful. Keep the main subject in the center: the image will also be cropped to a square.
```

**6. `ui_map_alpes.png`** — Carte ALPES dans MAPS (« Piste du Rocher, grands sauts »). Recadrée en bandeau large. — 1536 × 1024 (paysage), opaque

```text
SNOW RUSH mobile game art. Polished semi-realistic stylized illustration, like high-end 3D-rendered game key art with a soft painterly finish. Bold, clean, readable shapes, believable proportions, rich detail without clutter. Colorful mountain world: bright white powder snow with cool blue shadows, glacier blue and deep navy tones, warm golden-orange sunlight accents, touches of pink and violet in the sky. Crisp alpine air, sparkling snow, soft volumetric light, strong depth, warm key light from the upper left. Joyful, energetic, adventurous mood. No text, letters, numbers, logos, watermarks, signatures, UI elements, borders or frames, unless the request below explicitly asks for a title. Illustration for the ALPS map card: a wide sunny alpine piste dominated by a huge grey granite rock spire on one side, big snow kickers (jump ramps) along the run, a snowboarder flying high over one of them, sharp white peaks, deep blue sky, scattered fir trees, bright midday light. Keep everything important in the middle horizontal band: the top and bottom will be cropped to a wide banner.
```

**7. `ui_map_foret.png`** — Carte FORÊT dans MAPS (« Slalom entre les sapins »). — 1536 × 1024 (paysage), opaque

```text
SNOW RUSH mobile game art. Polished semi-realistic stylized illustration, like high-end 3D-rendered game key art with a soft painterly finish. Bold, clean, readable shapes, believable proportions, rich detail without clutter. Colorful mountain world: bright white powder snow with cool blue shadows, glacier blue and deep navy tones, warm golden-orange sunlight accents, touches of pink and violet in the sky. Crisp alpine air, sparkling snow, soft volumetric light, strong depth, warm key light from the upper left. Joyful, energetic, adventurous mood. No text, letters, numbers, logos, watermarks, signatures, UI elements, borders or frames, unless the request below explicitly asks for a title. Illustration for the FOREST map card: a snowy trail winding through a dense forest of tall snow-laden fir trees, a snowboarder slaloming between the trunks, golden afternoon sunbeams slanting through the branches, snow dust falling from the boughs, cozy and adventurous. Keep everything important in the middle horizontal band: the top and bottom will be cropped to a wide banner.
```

**8. `ui_map_nuit.png`** — Carte NUIT dans MAPS (« Sous les projecteurs »). — 1536 × 1024 (paysage), opaque

```text
SNOW RUSH mobile game art. Polished semi-realistic stylized illustration, like high-end 3D-rendered game key art with a soft painterly finish. Bold, clean, readable shapes, believable proportions, rich detail without clutter. Colorful mountain world: bright white powder snow with cool blue shadows, glacier blue and deep navy tones, warm golden-orange sunlight accents, touches of pink and violet in the sky. Crisp alpine air, sparkling snow, soft volumetric light, strong depth, warm key light from the upper left. Joyful, energetic, adventurous mood. No text, letters, numbers, logos, watermarks, signatures, UI elements, borders or frames, unless the request below explicitly asks for a title. Illustration for the NIGHT map card: a ski slope at night lit by tall floodlight towers casting warm cones of light on the snow, a starry sky with a big bright moon, dark blue mountains and snowy fir trees, a snowboarder in the light leaving a glowing powder trail. The slope stays clearly visible and luminous. Keep everything important in the middle horizontal band: the top and bottom will be cropped to a wide banner.
```

**9. `ui_icon_coin.png`** — Pièce, la monnaie gagnée en jeu : barre du haut, HUD, boutique, récompenses. — 1024 × 1024 (carré), fond transparent

```text
SNOW RUSH mobile game art. Polished semi-realistic stylized illustration, like high-end 3D-rendered game key art with a soft painterly finish. Bold, clean, readable shapes, believable proportions, rich detail without clutter. Colorful mountain world: bright white powder snow with cool blue shadows, glacier blue and deep navy tones, warm golden-orange sunlight accents, touches of pink and violet in the sky. Crisp alpine air, sparkling snow, soft volumetric light, strong depth, warm key light from the upper left. Joyful, energetic, adventurous mood. No text, letters, numbers, logos, watermarks, signatures, UI elements, borders or frames, unless the request below explicitly asks for a title. Game currency icon: one thick, shiny gold coin seen at a slight three-quarter angle, a stylized snowy mountain peak embossed in the center, raised beveled rim, warm orange-gold metal with bright specular highlights and one small sparkle. Single object, centered, filling about 80% of the square, chunky stylized 3D game asset with glossy materials and a subtle cool rim light. Isolated on a fully transparent background (PNG with alpha), no floor, no shadow.
```

**10. `ui_icon_gem.png`** — Gemme, la monnaie rare (gagnée en jeu uniquement). — 1024 × 1024 (carré), fond transparent

```text
SNOW RUSH mobile game art. Polished semi-realistic stylized illustration, like high-end 3D-rendered game key art with a soft painterly finish. Bold, clean, readable shapes, believable proportions, rich detail without clutter. Colorful mountain world: bright white powder snow with cool blue shadows, glacier blue and deep navy tones, warm golden-orange sunlight accents, touches of pink and violet in the sky. Crisp alpine air, sparkling snow, soft volumetric light, strong depth, warm key light from the upper left. Joyful, energetic, adventurous mood. No text, letters, numbers, logos, watermarks, signatures, UI elements, borders or frames, unless the request below explicitly asks for a title. Game premium currency icon: one faceted violet gem cut like a classic brilliant diamond, glowing from inside, crisp facets with icy blue reflections, bright highlights and one small sparkle. Single object, centered, filling about 80% of the square, chunky stylized 3D game asset with glossy materials and a subtle cool rim light. Isolated on a fully transparent background (PNG with alpha), no floor, no shadow.
```

**11. `ui_chest_closed.png`** — Coffre gratuit gagné en jouant, fermé (avant l'ouverture, contenu affiché à côté). — 1024 × 1024 (carré), fond transparent

```text
SNOW RUSH mobile game art. Polished semi-realistic stylized illustration, like high-end 3D-rendered game key art with a soft painterly finish. Bold, clean, readable shapes, believable proportions, rich detail without clutter. Colorful mountain world: bright white powder snow with cool blue shadows, glacier blue and deep navy tones, warm golden-orange sunlight accents, touches of pink and violet in the sky. Crisp alpine air, sparkling snow, soft volumetric light, strong depth, warm key light from the upper left. Joyful, energetic, adventurous mood. No text, letters, numbers, logos, watermarks, signatures, UI elements, borders or frames, unless the request below explicitly asks for a title. Reward chest icon: a sturdy alpine treasure chest made of warm wooden planks with icy blue metal bands and gold corners, a gold lock shaped like a snowflake on the front, a little fresh snow on the lid, closed. Three-quarter front view. Single object, centered, filling about 80% of the square, chunky stylized 3D game asset with glossy materials and a subtle cool rim light. Isolated on a fully transparent background (PNG with alpha), no floor, no shadow.
```

**12. `ui_chest_open.png`** — Le même coffre, ouvert : fin de l'animation d'ouverture. — 1024 × 1024 (carré), fond transparent

```text
SNOW RUSH mobile game art. Polished semi-realistic stylized illustration, like high-end 3D-rendered game key art with a soft painterly finish. Bold, clean, readable shapes, believable proportions, rich detail without clutter. Colorful mountain world: bright white powder snow with cool blue shadows, glacier blue and deep navy tones, warm golden-orange sunlight accents, touches of pink and violet in the sky. Crisp alpine air, sparkling snow, soft volumetric light, strong depth, warm key light from the upper left. Joyful, energetic, adventurous mood. No text, letters, numbers, logos, watermarks, signatures, UI elements, borders or frames, unless the request below explicitly asks for a title. The same alpine treasure chest (warm wooden planks, icy blue metal bands, gold corners, snowflake lock), now wide open: lid thrown back, warm golden-white light and sparkles bursting out, a few gold coins and violet gems popping out. Same three-quarter front view, same size and position as the closed chest. Isolated on a fully transparent background (PNG with alpha), no floor, no shadow.
```

### Utile

**13. `ui_bg_results.png`** — Fond de l'écran de fin de partie (score, record, bouton REJOUER). — Paysage 16:9 (idéal 1920 × 1080 ; 1536 × 1024 accepté), opaque

```text
SNOW RUSH mobile game art. Polished semi-realistic stylized illustration, like high-end 3D-rendered game key art with a soft painterly finish. Bold, clean, readable shapes, believable proportions, rich detail without clutter. Colorful mountain world: bright white powder snow with cool blue shadows, glacier blue and deep navy tones, warm golden-orange sunlight accents, touches of pink and violet in the sky. Crisp alpine air, sparkling snow, soft volumetric light, strong depth, warm key light from the upper left. Joyful, energetic, adventurous mood. No text, letters, numbers, logos, watermarks, signatures, UI elements, borders or frames, unless the request below explicitly asks for a title. Background for the end-of-run results screen: the finish area at the bottom of a ski slope in warm late-afternoon light, a finish arch with plain blank banners, snow fences and colorful flags, a wooden chalet with warmly lit windows on one side, the slope coming down from the mountains behind, long soft shadows, calm and rewarding mood. Soft depth of field. Keep the center uncluttered: score panels will be placed on top.
```

**14. `ui_bg_rewards.png`** — Fond des écrans de récompense : coffres, calendrier de 7 jours, montée de niveau, route de progression. — Paysage 16:9 (idéal 1920 × 1080 ; 1536 × 1024 accepté), opaque

```text
SNOW RUSH mobile game art. Polished semi-realistic stylized illustration, like high-end 3D-rendered game key art with a soft painterly finish. Bold, clean, readable shapes, believable proportions, rich detail without clutter. Colorful mountain world: bright white powder snow with cool blue shadows, glacier blue and deep navy tones, warm golden-orange sunlight accents, touches of pink and violet in the sky. Crisp alpine air, sparkling snow, soft volumetric light, strong depth, warm key light from the upper left. Joyful, energetic, adventurous mood. No text, letters, numbers, logos, watermarks, signatures, UI elements, borders or frames, unless the request below explicitly asks for a title. Celebration background for reward screens: on a snowy mountain summit above a sea of clouds at golden hour, a radiant warm burst of light in the center with soft light rays, glittering snow particles and soft bokeh floating in the air, distant peaks glowing pink and gold. The center is a bright, empty glow where a reward will be displayed. Festive, magical and warm.
```

**15. `ui_bg_shop.png`** — Fond de la BOUTIQUE (écran séparé de la personnalisation). — Paysage 16:9 (idéal 1920 × 1080 ; 1536 × 1024 accepté), opaque

```text
SNOW RUSH mobile game art. Polished semi-realistic stylized illustration, like high-end 3D-rendered game key art with a soft painterly finish. Bold, clean, readable shapes, believable proportions, rich detail without clutter. Colorful mountain world: bright white powder snow with cool blue shadows, glacier blue and deep navy tones, warm golden-orange sunlight accents, touches of pink and violet in the sky. Crisp alpine air, sparkling snow, soft volumetric light, strong depth, warm key light from the upper left. Joyful, energetic, adventurous mood. No text, letters, numbers, logos, watermarks, signatures, UI elements, borders or frames, unless the request below explicitly asks for a title. Background for the in-game shop: a cozy alpine snowboard shop interior, wooden walls with colorful snowboards displayed in rows (no brand names, no text), shelves with helmets, goggles and gloves, warm hanging lamps, a large window showing sunny snowy mountains. Soft depth of field: the whole scene slightly blurred and calm, because item cards will be placed on top. Inviting and warm.
```

**16. `ui_bg_customize.png`** — Fond de PERSONNALISATION : le rider 3D tourne sur l'estrade, devant l'image. — Paysage 16:9 (idéal 1920 × 1080 ; 1536 × 1024 accepté), opaque

```text
SNOW RUSH mobile game art. Polished semi-realistic stylized illustration, like high-end 3D-rendered game key art with a soft painterly finish. Bold, clean, readable shapes, believable proportions, rich detail without clutter. Colorful mountain world: bright white powder snow with cool blue shadows, glacier blue and deep navy tones, warm golden-orange sunlight accents, touches of pink and violet in the sky. Crisp alpine air, sparkling snow, soft volumetric light, strong depth, warm key light from the upper left. Joyful, energetic, adventurous mood. No text, letters, numbers, logos, watermarks, signatures, UI elements, borders or frames, unless the request below explicitly asks for a title. Background for the character customization screen: a stylish gear room in a mountain chalet, racks of jackets and snowboards along the far left and far right walls, a round wooden platform lit by a soft spotlight in the lower center, empty because a 3D character will stand on it, large windows with snowy peaks in daylight, warm interior light mixed with cool daylight. Soft depth of field, center clear and well lit.
```

**17. `ui_icon_gift.png`** — Récompense du jour (calendrier de 7 jours) et pastille sur l'accueil. — 1024 × 1024 (carré), fond transparent

```text
SNOW RUSH mobile game art. Polished semi-realistic stylized illustration, like high-end 3D-rendered game key art with a soft painterly finish. Bold, clean, readable shapes, believable proportions, rich detail without clutter. Colorful mountain world: bright white powder snow with cool blue shadows, glacier blue and deep navy tones, warm golden-orange sunlight accents, touches of pink and violet in the sky. Crisp alpine air, sparkling snow, soft volumetric light, strong depth, warm key light from the upper left. Joyful, energetic, adventurous mood. No text, letters, numbers, logos, watermarks, signatures, UI elements, borders or frames, unless the request below explicitly asks for a title. Daily reward icon: a gift box wrapped in glacier-blue paper with white snowflake patterns, tied with a big glossy golden-yellow ribbon and bow, a little fresh snow on top. Three-quarter front view. Single object, centered, filling about 80% of the square, chunky stylized 3D game asset with glossy materials and a subtle cool rim light. Isolated on a fully transparent background (PNG with alpha), no floor, no shadow.
```

**18. `ui_icon_missions.png`** — Missions quotidiennes et hebdomadaires. — 1024 × 1024 (carré), fond transparent

```text
SNOW RUSH mobile game art. Polished semi-realistic stylized illustration, like high-end 3D-rendered game key art with a soft painterly finish. Bold, clean, readable shapes, believable proportions, rich detail without clutter. Colorful mountain world: bright white powder snow with cool blue shadows, glacier blue and deep navy tones, warm golden-orange sunlight accents, touches of pink and violet in the sky. Crisp alpine air, sparkling snow, soft volumetric light, strong depth, warm key light from the upper left. Joyful, energetic, adventurous mood. No text, letters, numbers, logos, watermarks, signatures, UI elements, borders or frames, unless the request below explicitly asks for a title. Missions icon: a small wooden clipboard holding a sheet of paper with three short blank lines (no writing), the first two lines ticked with bold green check marks, a little red slalom flag clipped to the top corner. Three-quarter front view. Single object, centered, filling about 80% of the square, chunky stylized 3D game asset with glossy materials and a subtle cool rim light. Isolated on a fully transparent background (PNG with alpha), no floor, no shadow.
```

**19. `ui_icon_trophy.png`** — Route de progression, records et succès. — 1024 × 1024 (carré), fond transparent

```text
SNOW RUSH mobile game art. Polished semi-realistic stylized illustration, like high-end 3D-rendered game key art with a soft painterly finish. Bold, clean, readable shapes, believable proportions, rich detail without clutter. Colorful mountain world: bright white powder snow with cool blue shadows, glacier blue and deep navy tones, warm golden-orange sunlight accents, touches of pink and violet in the sky. Crisp alpine air, sparkling snow, soft volumetric light, strong depth, warm key light from the upper left. Joyful, energetic, adventurous mood. No text, letters, numbers, logos, watermarks, signatures, UI elements, borders or frames, unless the request below explicitly asks for a title. Trophy icon: a shiny gold trophy cup with two handles on a short deep navy base, a small snowy mountain peak emblem on the cup, bright highlights and one small sparkle. Three-quarter front view. Single object, centered, filling about 80% of the square, chunky stylized 3D game asset with glossy materials and a subtle cool rim light. Isolated on a fully transparent background (PNG with alpha), no floor, no shadow.
```

**20. `ui_map_sommet.png`** — Carte GRAND SOMMET (marquée BIENTÔT, affichée grisée avec un cadenas). — 1536 × 1024 (paysage), opaque

```text
SNOW RUSH mobile game art. Polished semi-realistic stylized illustration, like high-end 3D-rendered game key art with a soft painterly finish. Bold, clean, readable shapes, believable proportions, rich detail without clutter. Colorful mountain world: bright white powder snow with cool blue shadows, glacier blue and deep navy tones, warm golden-orange sunlight accents, touches of pink and violet in the sky. Crisp alpine air, sparkling snow, soft volumetric light, strong depth, warm key light from the upper left. Joyful, energetic, adventurous mood. No text, letters, numbers, logos, watermarks, signatures, UI elements, borders or frames, unless the request below explicitly asks for a title. Illustration for the GREAT SUMMIT map card: an immense steep mountain face covered in deep untouched powder snow, a jagged summit ridge against a dramatic sky with high clouds, the first golden sunrise light touching only the very top, a tiny snowboarder at the top of the face for scale, cold blue tones, epic and slightly intimidating. Keep everything important in the middle horizontal band: the top and bottom will be cropped to a wide banner.
```

### Bonus

**21. `ui_mode_snowpark.png`** — Carte du mode SNOWPARK (marqué BIENTÔT) : l'écran des modes reste homogène. — 1536 × 1024 (paysage), opaque

```text
SNOW RUSH mobile game art. Polished semi-realistic stylized illustration, like high-end 3D-rendered game key art with a soft painterly finish. Bold, clean, readable shapes, believable proportions, rich detail without clutter. Colorful mountain world: bright white powder snow with cool blue shadows, glacier blue and deep navy tones, warm golden-orange sunlight accents, touches of pink and violet in the sky. Crisp alpine air, sparkling snow, soft volumetric light, strong depth, warm key light from the upper left. Joyful, energetic, adventurous mood. No text, letters, numbers, logos, watermarks, signatures, UI elements, borders or frames, unless the request below explicitly asks for a title. Illustration for the SNOWPARK game mode card: a sunny terrain park with metal rails, boxes and big kickers, a snowboarder sliding down a rail, colorful park features, blue sky and mountains behind. Keep the main subject in the center: the image will also be cropped to a square.
```

**22. `ui_mode_freeride.png`** — Carte du mode FREERIDE (marqué BIENTÔT). — 1536 × 1024 (paysage), opaque

```text
SNOW RUSH mobile game art. Polished semi-realistic stylized illustration, like high-end 3D-rendered game key art with a soft painterly finish. Bold, clean, readable shapes, believable proportions, rich detail without clutter. Colorful mountain world: bright white powder snow with cool blue shadows, glacier blue and deep navy tones, warm golden-orange sunlight accents, touches of pink and violet in the sky. Crisp alpine air, sparkling snow, soft volumetric light, strong depth, warm key light from the upper left. Joyful, energetic, adventurous mood. No text, letters, numbers, logos, watermarks, signatures, UI elements, borders or frames, unless the request below explicitly asks for a title. Illustration for the FREERIDE game mode card: a snowboarder carving a huge powder turn off-piste on a wild untouched mountain face, a massive cloud of powder snow, sparse fir trees and rocks, wild peaks, golden morning light. Keep the main subject in the center: the image will also be cropped to a square.
```

**23. `tex_board_gold_rush.png`** — Planche « Gold Rush » (légendaire) : vignette et dessus de la planche 3D. — 1024 × 1536 (portrait), fond transparent

```text
SNOW RUSH mobile game art. Polished semi-realistic stylized illustration, like high-end 3D-rendered game key art with a soft painterly finish. Bold, clean, readable shapes, believable proportions, rich detail without clutter. Colorful mountain world: bright white powder snow with cool blue shadows, glacier blue and deep navy tones, warm golden-orange sunlight accents, touches of pink and violet in the sky. Crisp alpine air, sparkling snow, soft volumetric light, strong depth, warm key light from the upper left. Joyful, energetic, adventurous mood. No text, letters, numbers, logos, watermarks, signatures, UI elements, borders or frames, unless the request below explicitly asks for a title. A single snowboard seen from directly above in a flat orthographic top view, perfectly vertical and centered, symmetric twin-tip shape with rounded nose and tail, filling the full height of the image, top sheet facing the viewer, no bindings, no stand, no brand name, no text. Top-sheet graphic: glossy black base with flowing gold-leaf mountain ridges, a gold sun emblem in the middle, fine gold pinstripes along the edges, a luxurious legendary look. Isolated on a fully transparent background (PNG with alpha).
```

**24. `tex_board_midnight.png`** — Planche « Minuit » (épique). — 1024 × 1536 (portrait), fond transparent

```text
SNOW RUSH mobile game art. Polished semi-realistic stylized illustration, like high-end 3D-rendered game key art with a soft painterly finish. Bold, clean, readable shapes, believable proportions, rich detail without clutter. Colorful mountain world: bright white powder snow with cool blue shadows, glacier blue and deep navy tones, warm golden-orange sunlight accents, touches of pink and violet in the sky. Crisp alpine air, sparkling snow, soft volumetric light, strong depth, warm key light from the upper left. Joyful, energetic, adventurous mood. No text, letters, numbers, logos, watermarks, signatures, UI elements, borders or frames, unless the request below explicitly asks for a title. A single snowboard seen from directly above in a flat orthographic top view, perfectly vertical and centered, symmetric twin-tip shape with rounded nose and tail, filling the full height of the image, top sheet facing the viewer, no bindings, no stand, no brand name, no text. Top-sheet graphic: a deep midnight-blue gradient, a large glowing crescent moon in the middle, scattered stars, a silhouette of snowy peaks near the tail. Isolated on a fully transparent background (PNG with alpha).
```

**25. `tex_board_lightning.png`** — Planche « Éclair » (épique). — 1024 × 1536 (portrait), fond transparent

```text
SNOW RUSH mobile game art. Polished semi-realistic stylized illustration, like high-end 3D-rendered game key art with a soft painterly finish. Bold, clean, readable shapes, believable proportions, rich detail without clutter. Colorful mountain world: bright white powder snow with cool blue shadows, glacier blue and deep navy tones, warm golden-orange sunlight accents, touches of pink and violet in the sky. Crisp alpine air, sparkling snow, soft volumetric light, strong depth, warm key light from the upper left. Joyful, energetic, adventurous mood. No text, letters, numbers, logos, watermarks, signatures, UI elements, borders or frames, unless the request below explicitly asks for a title. A single snowboard seen from directly above in a flat orthographic top view, perfectly vertical and centered, symmetric twin-tip shape with rounded nose and tail, filling the full height of the image, top sheet facing the viewer, no bindings, no stand, no brand name, no text. Top-sheet graphic: a black base with crackling electric violet and cyan lightning bolts running from nose to tail, glowing energy. Isolated on a fully transparent background (PNG with alpha).
```
