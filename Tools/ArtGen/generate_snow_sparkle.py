"""Texture de micro-facettes pour le scintillement de la neige (shader SnowRush/Snow Sparkle Overlay).

Chaque pixel stocke une direction aléatoire (RGB = xyz * 0.5 + 0.5, données linéaires, sans mipmaps) :
le shader allume un pixel quand sa direction est alignée avec la moitié de l'angle soleil/caméra,
ce qui donne des paillettes qui scintillent quand la caméra bouge.

Usage : python3 Tools/ArtGen/generate_snow_sparkle.py
Sortie : Assets/SnowRush/Art/Generated/SnowSparkle_Noise.png (256 x 256, se répète sans couture).
"""
import os

import numpy as np
from PIL import Image

SIZE = 256
OUT = os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "SnowRush", "Art", "Generated", "SnowSparkle_Noise.png")


def main():
    rng = np.random.default_rng(20261208)
    # Directions uniformes sur la sphère : le shader les penche ensuite vers la normale du sol.
    v = rng.normal(size=(SIZE, SIZE, 3))
    v /= np.linalg.norm(v, axis=2, keepdims=True)
    rgb = np.clip(np.round((v * 0.5 + 0.5) * 255.0), 0, 255).astype(np.uint8)
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    Image.fromarray(rgb, "RGB").save(os.path.normpath(OUT), optimize=True)
    print("écrit :", os.path.normpath(OUT))


if __name__ == "__main__":
    main()
