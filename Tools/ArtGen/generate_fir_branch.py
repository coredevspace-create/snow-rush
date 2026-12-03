"""
Génère la texture "carte de branche" des sapins (RGBA) : rameau principal, rameaux secondaires,
aiguilles, et neige accumulée sur le dessus. Utilisée par ProceduralMeshes.FirTree (cartes en
alpha-test, technique standard des arbres de jeux mobiles).

Convention UV : la base du rameau (côté tronc) est en bas (v = 0), la pointe en haut (v = 1).
Sortie : Assets/SnowRush/Art/Generated/FirBranch_Snow.png  (et _Normal.png)
Usage : python3 Tools/ArtGen/generate_fir_branch.py
"""
import math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

SIZE = 512
SS = 3                      # sur-échantillonnage pour l'anticrénelage
S = SIZE * SS
OUT = "Assets/SnowRush/Art/Generated/FirBranch_Snow"
rnd = random.Random(42)

col = Image.new("RGBA", (S, S), (0, 0, 0, 0))
height = Image.new("L", (S, S), 0)          # pour la normal map
d = ImageDraw.Draw(col)
dh = ImageDraw.Draw(height)

def needle_color():
    g = rnd.uniform(0.75, 1.15)
    base = (28, 58, 42)                      # vert sapin sombre, légèrement bleuté
    return tuple(int(min(255, c * g)) for c in base) + (255,)

def twig(x0, y0, angle, length, width, depth):
    """Dessine un rameau et ses aiguilles ; récursif pour les ramifications."""
    steps = max(4, int(length / (6 * SS)))
    pts = []
    x, y, a = x0, y0, angle
    for i in range(steps + 1):
        pts.append((x, y))
        a += rnd.uniform(-0.04, 0.04)
        x += math.cos(a) * length / steps
        y += math.sin(a) * length / steps
    # aiguilles de part et d'autre
    for i, (px, py) in enumerate(pts[:-1]):
        t = i / steps
        n_len = (14 + 10 * (1 - t)) * SS * (0.7 if depth else 1.0)
        for side in (-1, 1):
            for k in range(3):
                na = angle + side * rnd.uniform(0.6, 1.25) - 0.25 * side * t
                l = n_len * rnd.uniform(0.75, 1.15)
                ex, ey = px + math.cos(na) * l, py + math.sin(na) * l
                d.line([(px, py), (ex, ey)], fill=needle_color(), width=max(1, int(2.2 * SS)))
                dh.line([(px, py), (ex, ey)], fill=170, width=max(1, int(2.2 * SS)))
    d.line(pts, fill=(66, 46, 34, 255), width=int(width))
    dh.line(pts, fill=220, width=int(width))
    if depth == 0:
        # rameaux secondaires alternés
        for i in range(2, steps - 1, 2):
            t = i / steps
            px, py = pts[i]
            side = 1 if (i // 2) % 2 == 0 else -1
            twig(px, py, angle + side * rnd.uniform(0.55, 0.8), length * (0.42 * (1 - t) + 0.12), width * 0.5, 1)

# rameau principal : du bas (base) vers le haut (pointe)
twig(S * 0.5, S * 0.98, -math.pi / 2, S * 0.92, 5 * SS, 0)

# --- Neige : amas posés sur le dessus, plus denses près du rameau principal et vers la base.
alpha = np.asarray(col)[..., 3].astype(np.float32) / 255.0
snow = Image.new("L", (S, S), 0)
ds = ImageDraw.Draw(snow)
for _ in range(170):
    v = rnd.random() ** 0.8                 # plus de neige vers la base
    y = S * (0.98 - 0.9 * v)
    spread = S * (0.06 + 0.22 * (1 - v))
    x = S * 0.5 + rnd.gauss(0, spread * 0.55)
    r = SS * rnd.uniform(5, 16) * (1.2 - 0.6 * v)
    ds.ellipse([x - r, y - r * 0.7, x + r, y + r * 0.7], fill=255)
snow = snow.filter(ImageFilter.GaussianBlur(3 * SS))
snow_a = np.clip((np.asarray(snow).astype(np.float32) / 255.0 - 0.35) * 2.2, 0, 1)
snow_a *= np.clip(alpha * 1.5, 0, 1)        # la neige ne déborde pas du feuillage

rgba = np.asarray(col).astype(np.float32) / 255.0
snow_rgb = np.array([0.93, 0.95, 1.0], np.float32)
rgba[..., :3] = rgba[..., :3] * (1 - snow_a[..., None]) + snow_rgb * snow_a[..., None]

img = Image.fromarray((np.clip(rgba, 0, 1) * 255).astype(np.uint8), "RGBA").resize((SIZE, SIZE), Image.LANCZOS)
# Dilatation des couleurs sous les zones transparentes (évite les franges sombres en mipmap).
arr = np.asarray(img).astype(np.float32)
a = arr[..., 3:4] / 255.0
blur = np.asarray(Image.fromarray(arr[..., :3].astype(np.uint8)).filter(ImageFilter.GaussianBlur(6))).astype(np.float32)
wsum = np.asarray(Image.fromarray((a[..., 0] * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(6))).astype(np.float32)[..., None] / 255.0
fill = np.where(wsum > 1e-3, blur / np.maximum(wsum, 1e-3) * 1.0, arr[..., :3])
arr[..., :3] = np.where(a > 0.5, arr[..., :3], np.clip(fill * 0 + blur / np.maximum(wsum, 0.05), 0, 255))
Image.fromarray(arr.astype(np.uint8), "RGBA").save(OUT + ".png")

# --- Normal map (convention OpenGL, comme Unity) à partir de la hauteur.
h = np.asarray(height.resize((SIZE, SIZE), Image.LANCZOS).filter(ImageFilter.GaussianBlur(1))).astype(np.float32) / 255.0
h += np.asarray(snow.resize((SIZE, SIZE))).astype(np.float32) / 255.0 * 0.6
dx = np.roll(h, -1, 1) - np.roll(h, 1, 1)
dy = np.roll(h, 1, 0) - np.roll(h, -1, 0)
n = np.stack([-dx * 3, -dy * 3, np.ones_like(h)], -1)
n /= np.linalg.norm(n, axis=-1, keepdims=True)
Image.fromarray(((n * 0.5 + 0.5) * 255).astype(np.uint8), "RGB").save(OUT + "_Normal.png")
print("OK", OUT)
