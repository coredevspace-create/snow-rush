#!/usr/bin/env python3
"""
Prépare pour le jeu les images reçues dans Assets/SnowRush/Art/Incoming (liste et usages : README.md de ce dossier)
et les écrit dans Assets/SnowRush/Resources/UI, d'où l'interface les charge :

    python3 Tools/UiArt/import_incoming.py

- Images détourées (.webp) : marges transparentes retirées, recadrage carré pour les icônes et les coffres (le même
  pour le coffre fermé et le coffre ouvert, qui se remplacent sans sauter), réduction aux tailles affichées sur
  mobile, PNG à transparence propre (réduction en alpha prémultiplié : pas de liseré sombre).
- Planches : vignette (forme détourée) et texture du dessus de la planche 3D. La texture est « déroulée » sur la forme
  de la planche du jeu (Scripts/Runtime/Player/BoardMesh.cs) : ligne par ligne, le dessin est étiré d'un bord à
  l'autre de la planche 3D, pour que ses liserés suivent exactement les carres.
- Illustrations opaques (.jpg) : copiées telles quelles (aucune recompression) quand l'interface les recadre
  elle-même (remplissage centré) ; recadrées seulement quand le sujet n'est pas au centre (cartes larges de
  l'accueil).

Les originaux restent dans Art/Incoming : le jeu ne les charge pas (hors de Resources). Les réglages d'import Unity
(Sprite, compression ASTC sur mobile, tailles maximales) sont posés par Editor/UiTextureImporter.cs.
"""
import math
import os
import shutil

import numpy as np
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SRC = os.path.join(ROOT, "Assets/SnowRush/Art/Incoming")
OUT = os.path.join(ROOT, "Assets/SnowRush/Resources/UI")

written = []


def src(name):
    return os.path.join(SRC, name)


def out(name):
    path = os.path.join(OUT, name)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    written.append(os.path.relpath(path, ROOT))
    return path


def alpha_box(im, threshold=8):
    """Boîte englobante des pixels visibles."""
    return im.getchannel("A").point(lambda v: 255 if v > threshold else 0).getbbox()


def union(a, b):
    return min(a[0], b[0]), min(a[1], b[1]), max(a[2], b[2]), max(a[3], b[3])


def resize_rgba(im, size):
    """Réduction en alpha prémultiplié : les bords détourés ne prennent pas la couleur du fond invisible."""
    return im.convert("RGBa").resize(size, Image.LANCZOS).convert("RGBA")


def square_crop(im, box, margin):
    """Carré centré sur la boîte, avec une marge (fraction du plus grand côté), fond transparent."""
    w, h = box[2] - box[0], box[3] - box[1]
    side = int(round(max(w, h) * (1 + 2 * margin)))
    cx, cy = (box[0] + box[2]) / 2, (box[1] + box[3]) / 2
    canvas = Image.new("RGBA", (side, side), (0, 0, 0, 0))
    left, top = int(round(cx - side / 2)), int(round(cy - side / 2))
    canvas.paste(im.crop((left, top, left + side, top + side)), (0, 0))
    return canvas


def save_png(im, name):
    im.save(out(name), optimize=True)


# ----------------------------------------------------------------------------------------------- Icônes et coffres
def icon(source, name, size, margin=0.04, box=None):
    im = Image.open(src(source)).convert("RGBA")
    sq = square_crop(im, box or alpha_box(im), margin)
    save_png(resize_rgba(sq, (size, size)), name)


icon("ui_icon_coin.webp", "coin.png", 256)
icon("ui_icon_gem.webp", "gem.png", 256)
icon("ui_icon_gift.webp", "gift.png", 256)
icon("ui_icon_missions.webp", "missions.png", 256)
icon("ui_icon_trophy.webp", "trophy.png", 256)

closed = Image.open(src("ui_chest_closed.webp")).convert("RGBA")
opened = Image.open(src("ui_chest_open.webp")).convert("RGBA")
chest_box = union(alpha_box(closed), alpha_box(opened))
icon("ui_chest_closed.webp", "chest_closed.png", 512, 0.03, chest_box)
icon("ui_chest_open.webp", "chest_open.png", 512, 0.03, chest_box)

# Logo : marges retirées (la brume de neige du bord reste), 768 px de large au plus.
logo = Image.open(src("ui_logo.webp")).convert("RGBA")
box = alpha_box(logo, 2)
logo = logo.crop((max(0, box[0] - 6), max(0, box[1] - 6), min(logo.width, box[2] + 6), min(logo.height, box[3] + 6)))
scale = min(1.0, 768 / logo.width)
save_png(resize_rgba(logo, (round(logo.width * scale), round(logo.height * scale))), "logo.png")

# ----------------------------------------------------------------------------------------------- Planches
# Forme de la planche 3D (mêmes constantes que BoardMesh.cs).
LENGTH, WIDTH, WAIST, TIP = 1.52, 0.27, 0.25, 0.17
FLAT = LENGTH / 2 - TIP


def mesh_half_width(z):
    az = abs(z)
    if az <= FLAT:
        k = z / FLAT
        return (WAIST + (WIDTH - WAIST) * k * k) / 2
    s = min(1.0, (az - FLAT) / TIP)
    return WIDTH / 2 * math.sqrt(max(0.0, 1 - s * s))


def board_texture(art, w=192, h=1024, inset=1.5):
    """Dessus de la planche 3D : chaque ligne du dessin, de carre à carre, étirée sur la largeur de la planche du jeu
    (UV de BoardMesh : u = 0.5 + x / largeur, v = 0.5 + z / longueur, nez en haut de l'image)."""
    a = np.asarray(art, dtype=np.float32) / 255.0
    alpha = a[..., 3]
    rows = np.where(alpha.max(axis=1) > 0.5)[0]
    top, bottom = int(rows[0]), int(rows[-1])
    left = np.zeros(a.shape[0], np.float32)
    right = np.zeros(a.shape[0], np.float32)
    for y in range(top, bottom + 1):
        xs = np.where(alpha[y] > 0.5)[0]
        left[y], right[y] = xs[0] + 0.5 + inset, xs[-1] + 0.5 - inset
    rgb = a[..., :3]
    result = np.zeros((h, w, 3), np.float32)
    for j in range(h):
        v = 1.0 - (j + 0.5) / h
        hw = max(mesh_half_width((v - 0.5) * LENGTH), 1e-4)
        fy = top + 0.5 + (1.0 - v) * (bottom - top)
        y0 = int(min(max(math.floor(fy), top), bottom - 1))
        ty = min(max(fy - y0, 0.0), 1.0)
        l = left[y0] * (1 - ty) + left[y0 + 1] * ty
        r = right[y0] * (1 - ty) + right[y0 + 1] * ty
        for i in range(w):
            u = (i + 0.5) / w
            t = min(max((u - 0.5) * WIDTH / hw, -1.0), 1.0)
            fx = (l + r) / 2 + t * (r - l) / 2 - 0.5
            x0 = int(min(max(math.floor(fx), 0), a.shape[1] - 2))
            tx = min(max(fx - x0, 0.0), 1.0)
            top_row = rgb[y0, x0] * (1 - tx) + rgb[y0, x0 + 1] * tx
            next_row = rgb[y0 + 1, x0] * (1 - tx) + rgb[y0 + 1, x0 + 1] * tx
            result[j, i] = top_row * (1 - ty) + next_row * ty
    return Image.fromarray(np.clip(result * 255 + 0.5, 0, 255).astype(np.uint8), "RGB")


for board in ("gold_rush", "lightning", "midnight"):
    art = Image.open(src(f"tex_board_{board}.webp")).convert("RGBA")
    trimmed = art.crop(alpha_box(art))
    # Vignette : même cadre que les planches dessinées par make_ui_art.py (200 × 720), planche centrée.
    scale = min(192 / trimmed.width, 712 / trimmed.height)
    thumb = resize_rgba(trimmed, (round(trimmed.width * scale), round(trimmed.height * scale)))
    canvas = Image.new("RGBA", (200, 720), (0, 0, 0, 0))
    canvas.alpha_composite(thumb, ((200 - thumb.width) // 2, (720 - thumb.height) // 2))
    save_png(canvas, f"Boards/board_{board}.png")
    save_png(board_texture(art), f"Boards/boardtex_{board}.png")

# ----------------------------------------------------------------------------------------------- Illustrations opaques
COPIES = {
    "ui_bg_menu_day.jpg": "bg_menu_day.jpg",
    "ui_bg_menu_night.jpg": "bg_menu_night.jpg",
    "ui_bg_shop.jpg": "bg_shop.jpg",
    "ui_bg_customize.jpg": "bg_customize.jpg",
    "ui_bg_results.jpg": "bg_results.jpg",
    "ui_bg_rewards.jpg": "bg_rewards.jpg",
    "ui_map_alpes.jpg": "map_alpine.jpg",
    "ui_map_foret.jpg": "map_forest.jpg",
    "ui_map_nuit.jpg": "map_night.jpg",
    "ui_map_sommet.jpg": "map_peak.jpg",
    "ui_mode_descent.jpg": "card_descente.jpg",
    "ui_mode_endless.jpg": "card_endless.jpg",
    "ui_mode_freeride.jpg": "card_freeride.jpg",
    "ui_mode_snowpark.jpg": "card_snowpark.jpg",
}
for source, name in COPIES.items():
    shutil.copyfile(src(source), out(name))

# Cartes larges de l'accueil (480 × 316) : recadrées sur le rider (position verticale de la fenêtre : 0 = haut).
WIDE = {"descent": ("card_descente_wide.jpg", 0.24), "endless": ("card_endless_wide.jpg", 0.78),
        "freeride": ("card_freeride_wide.jpg", 0.5), "snowpark": ("card_snowpark_wide.jpg", 0.3)}
for mode, (name, focus) in WIDE.items():
    im = Image.open(src(f"ui_mode_{mode}.jpg")).convert("RGB")
    ch = round(im.width / 1.52)
    y0 = round(focus * (im.height - ch))
    crop = im.crop((0, y0, im.width, y0 + ch))
    if crop.width > 960:
        crop = crop.resize((960, round(960 * crop.height / crop.width)), Image.LANCZOS)
    crop.save(out(name), quality=92, subsampling=0, optimize=True)

# Anciennes versions dessinées par code, remplacées par les .jpg ci-dessus (même nom dans Resources : à retirer).
for old in ("card_descente", "card_endless", "card_freeride", "card_snowpark", "map_alpine", "map_forest", "map_night",
            "map_peak"):
    path = os.path.join(OUT, old + ".png")
    if os.path.exists(path):
        os.remove(path)
        print("retiré :", os.path.relpath(path, ROOT))

for path in written:
    print("écrit :", path)
