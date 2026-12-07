#!/usr/bin/env python3
"""
Textures du décor de piste (créées pour le projet, aucune ressource extérieure) :
banderoles « SNOW RUSH », banderole de départ, flèches, filet orange de bord de piste, balise rayée.

    python3 Tools/ArtGen/generate_decor_textures.py

Écrit les PNG dans Assets/SnowRush/Art/Generated/Decor. Police : Barlow Condensed (SIL OFL 1.1).
"""
import math
import os

from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Assets/SnowRush/Art/Generated/Decor")
FONT = os.path.join(ROOT, "Assets/SnowRush/Resources/UI/Fonts/BarlowCondensed-BlackItalic.ttf")

BLUE = (27, 74, 170)
NAVY = (10, 24, 64)
SKY = (82, 190, 255)
YELLOW = (255, 197, 49)
RED = (226, 40, 52)
ORANGE = (255, 106, 0)
WHITE = (255, 255, 255)
INK = (14, 20, 36)


def font(size):
    return ImageFont.truetype(FONT, size)


def centered_text(draw, box, text, size, fill, stroke=0, stroke_fill=None, shadow=None):
    # Réduit la taille jusqu'à ce que le texte tienne dans la boîte (marge pour l'ombre).
    while size > 20:
        f = font(size)
        l, t, r, b = draw.textbbox((0, 0), text, font=f, stroke_width=stroke)
        if r - l + (shadow[0] if shadow else 0) <= box[2] - box[0] and b - t <= box[3] - box[1]:
            break
        size -= 4
    f = font(size)
    l, t, r, b = draw.textbbox((0, 0), text, font=f, stroke_width=stroke)
    x = box[0] + (box[2] - box[0] - (r - l)) / 2 - l
    y = box[1] + (box[3] - box[1] - (b - t)) / 2 - t
    if shadow:
        draw.text((x + shadow[0], y + shadow[1]), text, font=f, fill=shadow[2], stroke_width=stroke, stroke_fill=shadow[2])
    draw.text((x, y), text, font=f, fill=fill, stroke_width=stroke, stroke_fill=stroke_fill)


def mountain_logo(draw, cx, cy, s, color, snow):
    draw.polygon([(cx - s, cy + s * 0.55), (cx - s * 0.25, cy - s * 0.6), (cx + s * 0.15, cy - s * 0.05),
                  (cx + s * 0.45, cy - s * 0.35), (cx + s, cy + s * 0.55)], fill=color)
    draw.polygon([(cx - s * 0.25, cy - s * 0.6), (cx - s * 0.48, cy - s * 0.28), (cx - s * 0.3, cy - s * 0.33),
                  (cx - s * 0.18, cy - s * 0.22), (cx - s * 0.02, cy - s * 0.32)], fill=snow)


def stripes(draw, x0, x1, h, color, step=46, width=18):
    for x in range(x0 - h, x1 + h, step):
        draw.polygon([(x, h), (x + width, h), (x + width + h * 0.5, 0), (x + h * 0.5, 0)], fill=color)


def banner_snowrush():
    w, h = 1024, 256
    img = Image.new("RGB", (w, h), BLUE)
    d = ImageDraw.Draw(img)
    stripes(d, 760, w, h, (40, 104, 214))
    d.rectangle([0, 0, w, 14], fill=NAVY)
    d.rectangle([0, h - 14, w, h], fill=NAVY)
    mountain_logo(d, 104, 136, 66, WHITE, SKY)
    centered_text(d, (200, 30, 900, h - 30), "SNOW RUSH", 176, WHITE, stroke=0, shadow=(8, 8, NAVY))
    return img


def banner_descente():
    w, h = 1024, 256
    img = Image.new("RGB", (w, h), YELLOW)
    d = ImageDraw.Draw(img)
    d.rectangle([0, 0, w, 14], fill=INK)
    d.rectangle([0, h - 14, w, h], fill=INK)
    centered_text(d, (50, 36, w - 50, h - 36), "DESCENTE  ·  SNOW RUSH", 132, INK)
    return img


def banner_chevrons():
    w, h = 1024, 256
    img = Image.new("RGB", (w, h), RED)
    d = ImageDraw.Draw(img)
    for i in range(8):
        x = 40 + i * 124
        d.polygon([(x, 40), (x + 46, 40), (x + 106, 128), (x + 46, 216), (x, 216), (x + 60, 128)], fill=WHITE)
    return img


def banner_start():
    w, h = 1024, 256
    img = Image.new("RGB", (w, h), NAVY)
    d = ImageDraw.Draw(img)
    stripes(d, 0, 210, h, (26, 52, 120))
    stripes(d, 814, w, h, (26, 52, 120))
    centered_text(d, (0, 10, w, h - 10), "DÉPART", 196, YELLOW, shadow=(8, 8, (0, 0, 0)))
    return img


def net_orange():
    """Filet de bord de piste : mailles en losange orange, fond transparent, bandes pleines en haut et en bas."""
    s = 256
    img = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    cell = 32
    for k in range(-s, 2 * s, cell):
        d.line([(k, 0), (k + s, s)], fill=ORANGE + (255,), width=4)
        d.line([(k, s), (k + s, 0)], fill=ORANGE + (255,), width=4)
    d.rectangle([0, 0, s, 18], fill=ORANGE + (255,))
    d.rectangle([0, s - 12, s, s], fill=ORANGE + (255,))
    return img


def marker_pole():
    """Balise de bord de piste : bandes orange et noires, sommet orange vif."""
    w, h = 32, 256
    img = Image.new("RGB", (w, h), ORANGE)
    d = ImageDraw.Draw(img)
    for i, y in enumerate(range(48, h, 52)):
        d.rectangle([0, y, w, y + 22], fill=INK)
    return img


def save(img, name):
    path = os.path.join(OUT, name)
    img.save(path, optimize=True)
    print("écrit", os.path.relpath(path, ROOT), img.size)


def main():
    os.makedirs(OUT, exist_ok=True)
    save(banner_snowrush(), "Banner_SnowRush.png")
    save(banner_descente(), "Banner_Descente.png")
    save(banner_chevrons(), "Banner_Chevrons.png")
    save(banner_start(), "Banner_Depart.png")
    save(net_orange(), "Net_Orange.png")
    save(marker_pole(), "MarkerPole.png")


if __name__ == "__main__":
    main()
