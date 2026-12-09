#!/usr/bin/env python3
"""
Génère les éléments graphiques de l'interface de SNOW RUSH (icônes, logo, pièces, gemmes, bannières « coup de
pinceau », illustrations des modes et des cartes, avatar, designs de planches) sous forme d'une page HTML/SVG,
puis render.js les photographie en PNG transparents dans Assets/SnowRush/Resources/UI.

    python3 Tools/UiArt/make_ui_art.py      # écrit Tools/UiArt/build/art.html
    node Tools/UiArt/render.js              # écrit les PNG

Tout est dessiné ici (formes SVG, dégradés, filtres) : aucune image extérieure. Polices : Barlow Condensed
(SIL OFL 1.1). Icônes : Material Icons (Apache 2.0), rendues en PNG depuis la police.
"""
import math
import os
import random

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT_UI = "Assets/SnowRush/Resources/UI"
FONTS = os.path.join(ROOT, OUT_UI, "Fonts")
ICON_FONT = os.path.join(ROOT, "Tools/UiArt/third_party/MaterialIcons-Regular.ttf")
BUILD = os.path.join(ROOT, "Tools/UiArt/build")

assets = []  # (chemin de sortie relatif, largeur, hauteur, html)


def add(path, w, h, html):
    assets.append((path, w, h, html))


def svg(w, h, body, defs="", extra=""):
    return (f'<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="0 0 {w} {h}" {extra}>'
            f'<defs>{defs}</defs>{body}</svg>')


# ----------------------------------------------------------------------------------------------- Icônes
ICONS = {
    "pause": "e034", "videocam": "e04b", "place": "e55f", "settings": "e8b8", "home": "e88a", "replay": "e042",
    "play": "e037", "chevron_left": "e5cb", "chevron_right": "e5cc", "star": "e838", "trophy": "ea23",
    "leaderboard": "f20c", "groups": "f233", "cart": "e8cc", "hanger": "f19e", "map": "e55b", "landscape": "e3f7",
    "lock": "e897", "check_circle": "e86c", "speed": "e9e4", "flag": "e153", "premium": "e7af", "close": "e5cd",
    "add": "e145", "person": "e7fd", "medal": "ea3f", "backpack": "f19c", "effects": "e65f", "pose": "e92c",
    "snowboard": "e513", "timer": "e425", "bolt": "ea0b", "tune": "e429", "volume": "e050", "info": "e88e",
    "back": "e5c4", "finish": "f06e", "fire": "e80e", "trending": "e8e5", "gift": "e8b1", "unlock": "e898",
    "restart": "f053", "vibration": "e62d", "goggles": "e8f4",
    "favorite": "e87d", "heart_broken": "eac2", "all_inclusive": "eb3d",
    "sell": "f05b", "storefront": "ea12", "rotate": "e577", "swipe": "e9ec",
}
for name, code in ICONS.items():
    add(f"{OUT_UI}/Icons/ico_{name}.png", 128, 128,
        f'<div class="icon">&#x{code};</div>')

# Bonnet à pompon (absent des Material Icons) : formes pleines blanches, même encombrement que les autres icônes.
add(f"{OUT_UI}/Icons/ico_beanie.png", 128, 128, svg(128, 128, """
<g fill="#FFFFFF">
  <circle cx="64" cy="22" r="12"/>
  <path d="M24 75 C24 48 42 36 64 36 C86 36 104 48 104 75 Z"/>
  <rect x="17" y="80" width="94" height="28" rx="9"/>
</g>"""))

# ----------------------------------------------------------------------------------------------- Monnaies
GOLD_DEFS = """
<radialGradient id="cg" cx="38%" cy="32%" r="75%"><stop offset="0" stop-color="#FFF0B0"/>
  <stop offset="0.45" stop-color="#FFC62E"/><stop offset="1" stop-color="#E08A00"/></radialGradient>
<linearGradient id="crim" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#FFF6C9"/>
  <stop offset="0.5" stop-color="#FFC21A"/><stop offset="1" stop-color="#B86A00"/></linearGradient>
<linearGradient id="cface" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#F7A21B"/>
  <stop offset="1" stop-color="#D9780A"/></linearGradient>
"""
add(f"{OUT_UI}/coin.png", 128, 128, svg(128, 128, """
<ellipse cx="64" cy="69" rx="57" ry="56" fill="#8E4F00"/>
<circle cx="64" cy="63" r="57" fill="url(#crim)"/>
<circle cx="64" cy="63" r="45" fill="url(#cface)" stroke="#B96A00" stroke-width="3"/>
<path d="M33 83 L53 52 L61 63 L75 40 L97 83 Z" fill="#FFE9A6" stroke="#B26400" stroke-width="3.5" stroke-linejoin="round"/>
<path d="M69 50 L75 40 L81 51 L77 49 L73 53 Z" fill="#FFFFFF" opacity="0.95"/>
<path d="M24 46 A44 44 0 0 1 58 18" stroke="#FFFFFF" stroke-width="5" fill="none" stroke-linecap="round" opacity="0.55"/>
""", GOLD_DEFS))

add(f"{OUT_UI}/gem.png", 128, 128, svg(128, 128, """
<polygon points="64,118 10,46 32,16 96,16 118,46" fill="#5A0FA8"/>
<polygon points="32,16 96,16 82,46 46,46" fill="#E3B5FF"/>
<polygon points="10,46 32,16 46,46" fill="#C27AF7"/>
<polygon points="96,16 118,46 82,46" fill="#A24DF0"/>
<polygon points="10,46 46,46 64,118" fill="#8A2BE2"/>
<polygon points="46,46 82,46 64,118" fill="#B25CF5"/>
<polygon points="82,46 118,46 64,118" fill="#6E17C9"/>
<polygon points="40,22 60,22 52,38" fill="#FFFFFF" opacity="0.7"/>
<path d="M100 92 l4 -10 l4 10 l10 4 l-10 4 l-4 10 l-4 -10 l-10 -4 z" fill="#FFFFFF" opacity="0.9"/>
"""))

CROWN_DEFS = """
<linearGradient id="kg" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#FFF1A8"/>
  <stop offset="0.55" stop-color="#FFC21A"/><stop offset="1" stop-color="#D08000"/></linearGradient>
"""
add(f"{OUT_UI}/crown.png", 128, 128, svg(128, 128, """
<path d="M14 94 L20 36 L44 62 L64 22 L84 62 L108 36 L114 94 Z" fill="url(#kg)" stroke="#9A5C00" stroke-width="5" stroke-linejoin="round"/>
<rect x="14" y="94" width="100" height="18" rx="5" fill="url(#kg)" stroke="#9A5C00" stroke-width="5"/>
<circle cx="20" cy="34" r="8" fill="#FFE27A" stroke="#9A5C00" stroke-width="3"/>
<circle cx="64" cy="20" r="8" fill="#FFE27A" stroke="#9A5C00" stroke-width="3"/>
<circle cx="108" cy="34" r="8" fill="#FFE27A" stroke="#9A5C00" stroke-width="3"/>
<circle cx="64" cy="76" r="9" fill="#B44BFF" stroke="#7B1FC4" stroke-width="3"/>
<circle cx="38" cy="80" r="6" fill="#3FC6FF" stroke="#1A7DC4" stroke-width="3"/>
<circle cx="90" cy="80" r="6" fill="#3FC6FF" stroke="#1A7DC4" stroke-width="3"/>
""", CROWN_DEFS))

# ----------------------------------------------------------------------------------------------- Logo
add(f"{OUT_UI}/logo.png", 980, 600, svg(980, 600, """
<g filter="url(#rough)">
  <!-- Sommet derrière le titre -->
  <path d="M120 238 L262 70 L318 132 L352 96 L470 238 Z" fill="url(#peak)" stroke="#0A2148" stroke-width="12" stroke-linejoin="round"/>
  <path d="M262 70 L300 112 L276 104 L258 126 L238 100 Z" fill="#FFFFFF"/>
  <text x="70" y="330" class="logo" fill="url(#snow)" stroke="#0A2148" stroke-width="22" paint-order="stroke"
        transform="skewX(-6)">SNOW</text>
  <text x="250" y="545" class="logo" fill="url(#rush)" stroke="#0A2148" stroke-width="22" paint-order="stroke"
        transform="skewX(-6)">RUSH</text>
  <path d="M90 560 L600 512 L640 520 L120 572 Z" fill="#3EC5FF" opacity="0.9"/>
</g>
""", """
<filter id="rough" x="-5%" y="-5%" width="110%" height="110%">
  <feTurbulence type="fractalNoise" baseFrequency="0.04" numOctaves="2" seed="11" result="n"/>
  <feDisplacementMap in="SourceGraphic" in2="n" scale="7" xChannelSelector="R" yChannelSelector="G" result="d"/>
  <feDropShadow dx="0" dy="10" stdDeviation="8" flood-color="#06142E" flood-opacity="0.55"/>
</filter>
<linearGradient id="snow" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#FFFFFF"/>
  <stop offset="0.7" stop-color="#EAF6FF"/><stop offset="1" stop-color="#A9D8FF"/></linearGradient>
<linearGradient id="rush" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#8FE3FF"/>
  <stop offset="0.5" stop-color="#2FB2FF"/><stop offset="1" stop-color="#1468E0"/></linearGradient>
<linearGradient id="peak" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#DFF2FF"/>
  <stop offset="1" stop-color="#4B9BE8"/></linearGradient>
"""))

# ----------------------------------------------------------------------------------------------- Coups de pinceau


def brush(name, c_top, c_bottom, seed, opacity=1.0, w=1200, h=240, streak="#FFFFFF"):
    rnd = random.Random(seed)
    streaks = []
    for i in range(26):
        y = rnd.uniform(48, h - 40)
        x0 = rnd.uniform(10, 300)
        x1 = rnd.uniform(w - 320, w - 20)
        sw = rnd.uniform(1.5, 5)
        op = rnd.uniform(0.05, 0.18)
        col = streak if rnd.random() < 0.6 else "#000000"
        streaks.append(f'<rect x="{x0:.0f}" y="{y:.1f}" width="{x1 - x0:.0f}" height="{sw:.1f}" fill="{col}" opacity="{op:.2f}"/>')
    body = f"""
<g filter="url(#brush{seed})" opacity="{opacity}">
  <path d="M34 62 C 300 40, 800 34, 1176 26 L 1150 204 C 800 206, 300 214, 18 218 Z" fill="url(#bg{seed})"/>
  <g clip-path="url(#clip{seed})">{''.join(streaks)}</g>
</g>"""
    defs = f"""
<linearGradient id="bg{seed}" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="{c_top}"/>
  <stop offset="1" stop-color="{c_bottom}"/></linearGradient>
<clipPath id="clip{seed}"><path d="M34 62 C 300 40, 800 34, 1176 26 L 1150 204 C 800 206, 300 214, 18 218 Z"/></clipPath>
<filter id="brush{seed}" x="-3%" y="-25%" width="106%" height="150%">
  <feTurbulence type="fractalNoise" baseFrequency="0.009 0.11" numOctaves="3" seed="{seed}" result="n"/>
  <feDisplacementMap in="SourceGraphic" in2="n" scale="34" xChannelSelector="R" yChannelSelector="G"/>
</filter>"""
    add(f"{OUT_UI}/{name}.png", w, h, svg(w, h, body, defs))


brush("brush_blue", "#3AB8FF", "#1167E0", 3)
brush("brush_yellow", "#FFE04A", "#F2A400", 5, streak="#FFF6C0")
brush("brush_dark", "#1C2C50", "#0B1530", 9, opacity=0.94)
brush("brush_red", "#FF6A5A", "#C9261C", 13)

# Dégradés et halo
add(f"{OUT_UI}/grad_v.png", 8, 256, svg(8, 256, '<rect width="8" height="256" fill="url(#gv)"/>',
    '<linearGradient id="gv" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#FFFFFF" stop-opacity="0"/>'
    '<stop offset="1" stop-color="#FFFFFF" stop-opacity="1"/></linearGradient>'))
add(f"{OUT_UI}/grad_h.png", 256, 32, svg(256, 32, '<rect width="256" height="32" fill="url(#gh)"/>',
    '<linearGradient id="gh" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="#FFFFFF" stop-opacity="1"/>'
    '<stop offset="1" stop-color="#FFFFFF" stop-opacity="0"/></linearGradient>'))
add(f"{OUT_UI}/glow.png", 256, 256, svg(256, 256, '<circle cx="128" cy="128" r="128" fill="url(#gl)"/>',
    '<radialGradient id="gl"><stop offset="0" stop-color="#FFFFFF" stop-opacity="1"/>'
    '<stop offset="0.35" stop-color="#FFFFFF" stop-opacity="0.45"/><stop offset="1" stop-color="#FFFFFF" stop-opacity="0"/></radialGradient>'))
# Reflet de bouton (haut clair)
add(f"{OUT_UI}/sheen.png", 8, 128, svg(8, 128, '<rect width="8" height="128" fill="url(#sh)"/>',
    '<linearGradient id="sh" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#FFFFFF" stop-opacity="0.55"/>'
    '<stop offset="0.5" stop-color="#FFFFFF" stop-opacity="0.08"/><stop offset="0.5" stop-color="#000000" stop-opacity="0"/>'
    '<stop offset="1" stop-color="#000000" stop-opacity="0.18"/></linearGradient>'))

# ----------------------------------------------------------------------------------------------- Illustrations


def pines(rnd, n, y0, y1, x0, x1, color, scale=1.0):
    out = []
    items = []
    for _ in range(n):
        x = rnd.uniform(x0, x1)
        y = rnd.uniform(y0, y1)
        items.append((y, x))
    items.sort()
    for y, x in items:
        s = (0.6 + (y - y0) / max(1, (y1 - y0)) * 0.8) * scale * rnd.uniform(0.8, 1.2)
        h = 60 * s
        w = 26 * s
        out.append(f'<path d="M{x:.1f} {y - h:.1f} L{x + w * 0.55:.1f} {y - h * 0.55:.1f} L{x + w * 0.3:.1f} {y - h * 0.55:.1f} '
                   f'L{x + w * 0.8:.1f} {y - h * 0.2:.1f} L{x + w * 0.35:.1f} {y - h * 0.2:.1f} L{x + w:.1f} {y:.1f} '
                   f'L{x - w:.1f} {y:.1f} L{x - w * 0.35:.1f} {y - h * 0.2:.1f} L{x - w * 0.8:.1f} {y - h * 0.2:.1f} '
                   f'L{x - w * 0.3:.1f} {y - h * 0.55:.1f} L{x - w * 0.55:.1f} {y - h * 0.55:.1f} Z" fill="{color}"/>'
                   f'<path d="M{x:.1f} {y - h:.1f} L{x + w * 0.25:.1f} {y - h * 0.72:.1f} L{x - w * 0.25:.1f} {y - h * 0.72:.1f} Z" fill="#FFFFFF" opacity="0.8"/>')
    return "".join(out)


def ridge(rnd, w, base, amp, points, jag):
    xs = [i * w / (points - 1) for i in range(points)]
    pts = []
    for i, x in enumerate(xs):
        y = base - amp * (0.5 + 0.5 * math.sin(i * 1.7 + rnd.uniform(0, 2))) - rnd.uniform(0, jag)
        pts.append((x, y))
    return pts


def mountain_layer(rnd, w, h, base, amp, n, fill, snow, jag=40):
    pts = ridge(rnd, w, base, amp, n, jag)
    d = f"M0 {h} L" + " L".join(f"{x:.0f} {y:.0f}" for x, y in pts) + f" L{w} {h} Z"
    caps = []
    for i in range(1, len(pts) - 1):
        x, y = pts[i]
        if y < pts[i - 1][1] and y < pts[i + 1][1]:
            caps.append(f'<path d="M{x:.0f} {y:.0f} L{x + 34:.0f} {y + 36:.0f} L{x + 14:.0f} {y + 30:.0f} L{x:.0f} {y + 44:.0f} '
                        f'L{x - 16:.0f} {y + 30:.0f} L{x - 36:.0f} {y + 38:.0f} Z" fill="{snow}"/>')
    return f'<path d="{d}" fill="{fill}"/>' + "".join(caps)


def rider_glyph(x, y, size, color, rot=0, flip=False):
    sx = -1 if flip else 1
    return (f'<g transform="translate({x},{y}) rotate({rot}) scale({sx},1)"><text x="0" y="0" class="mi" '
            f'font-size="{size}" fill="{color}" text-anchor="middle" dominant-baseline="central">&#xe513;</text></g>')


def scene(name, w, h, sky, sun, layers, seed, extras="", rider=None, stars=False, snowfall=False):
    rnd = random.Random(seed)
    body = [f'<rect width="{w}" height="{h}" fill="url(#sky{seed})"/>']
    if stars:
        for _ in range(70):
            body.append(f'<circle cx="{rnd.uniform(0, w):.0f}" cy="{rnd.uniform(0, h * 0.5):.0f}" r="{rnd.uniform(0.8, 2.2):.1f}" fill="#FFFFFF" opacity="{rnd.uniform(0.4, 1):.2f}"/>')
    if sun:
        sx, sy, sr, scol = sun
        body.append(f'<circle cx="{sx}" cy="{sy}" r="{sr * 3}" fill="url(#sun{seed})"/>')
        body.append(f'<circle cx="{sx}" cy="{sy}" r="{sr}" fill="{scol}"/>')
    for layer in layers:
        kind = layer[0]
        if kind == "m":
            _, base, amp, n, fill, snow = layer
            body.append(mountain_layer(rnd, w, h, base, amp, n, fill, snow))
        elif kind == "p":
            _, n, y0, y1, color, sc = layer
            body.append(pines(rnd, n, y0, y1, -20, w + 20, color, sc))
        elif kind == "slope":
            _, d, fill = layer
            body.append(f'<path d="{d}" fill="{fill}"/>')
    body.append(extras)
    if rider:
        body.append(rider)
    if snowfall:
        for _ in range(60):
            body.append(f'<circle cx="{rnd.uniform(0, w):.0f}" cy="{rnd.uniform(0, h):.0f}" r="{rnd.uniform(1, 3):.1f}" fill="#FFFFFF" opacity="{rnd.uniform(0.3, 0.8):.2f}"/>')
    defs = (f'<linearGradient id="sky{seed}" x1="0" y1="0" x2="0" y2="1">'
            + "".join(f'<stop offset="{o}" stop-color="{c}"/>' for o, c in sky) + '</linearGradient>')
    if sun:
        defs += (f'<radialGradient id="sun{seed}"><stop offset="0" stop-color="{sun[3]}" stop-opacity="0.85"/>'
                 f'<stop offset="1" stop-color="{sun[3]}" stop-opacity="0"/></radialGradient>')
    defs += ('<filter id="spray" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="6"/></filter>')
    add(f"{OUT_UI}/{name}.png", w, h, svg(w, h, "".join(body), defs))


def spray(cx, cy, n, spread, seed, color="#FFFFFF"):
    rnd = random.Random(seed)
    out = [f'<g filter="url(#spray)">']
    for _ in range(n):
        out.append(f'<circle cx="{cx + rnd.uniform(-spread, spread * 0.4):.0f}" cy="{cy + rnd.uniform(-spread * 0.5, spread * 0.2):.0f}" '
                   f'r="{rnd.uniform(6, 18):.0f}" fill="{color}" opacity="{rnd.uniform(0.5, 0.95):.2f}"/>')
    out.append("</g>")
    return "".join(out)


CW, CH = 600, 760
# Descente : grand beau temps, piste qui plonge vers la vallée.
scene("card_descente", CW, CH, [(0, "#2D7FE0"), (0.55, "#9FD3FF"), (1, "#EAF6FF")], (470, 150, 46, "#FFF6D8"),
      [("m", 360, 150, 9, "#7FA8D8", "#F4FAFF"), ("m", 430, 90, 11, "#5E86BC", "#EAF4FF"),
       ("p", 26, 470, 560, "#1F4A3A", 0.9),
       ("slope", f"M0 520 C 200 470, 420 520, {CW} 470 L{CW} {CH} L0 {CH} Z", "#F4F9FF")], 21,
      extras=spray(300, 590, 18, 120, 4), rider=rider_glyph(330, 520, 260, "#0F1C33", rot=-8))
# Endless : coucher de soleil, piste sans fin.
scene("card_endless", CW, CH, [(0, "#2A2E6E"), (0.45, "#C95C8F"), (0.75, "#FF9F6B"), (1, "#FFE0B8")], (300, 330, 60, "#FFE2A8"),
      [("m", 380, 140, 8, "#5A4A8E", "#FFD8E8"), ("m", 450, 80, 12, "#3E3570", "#F6C9DC"),
       ("p", 30, 480, 580, "#21183F", 0.95),
       ("slope", f"M0 560 C 250 500, 380 560, {CW} 520 L{CW} {CH} L0 {CH} Z", "#FFF1EA")], 33,
      extras=spray(280, 610, 16, 110, 8, "#FFF3EA"), rider=rider_glyph(300, 560, 250, "#1A1236", rot=-12))
# Snowpark : modules, drapeaux, rider en l'air.
park = ('<path d="M60 600 L250 600 L250 540 Z" fill="#E6F0FF" stroke="#7C9CC8" stroke-width="4"/>'
        '<path d="M330 610 L560 610 L560 520 Z" fill="#E6F0FF" stroke="#7C9CC8" stroke-width="4"/>'
        '<rect x="90" y="650" width="300" height="12" rx="6" fill="#3A4A66"/>'
        '<rect x="110" y="662" width="8" height="40" fill="#3A4A66"/><rect x="360" y="662" width="8" height="40" fill="#3A4A66"/>'
        '<rect x="470" y="420" width="6" height="110" fill="#26324A"/><path d="M476 420 L540 436 L476 452 Z" fill="#FF3B6B"/>'
        '<rect x="90" y="430" width="6" height="100" fill="#26324A"/><path d="M96 430 L150 444 L96 458 Z" fill="#2FB2FF"/>')
scene("card_snowpark", CW, CH, [(0, "#1E6FD9"), (0.6, "#7EC3FF"), (1, "#E3F3FF")], (120, 140, 40, "#FFF8E0"),
      [("m", 380, 120, 9, "#86A9D6", "#F7FBFF"),
       ("p", 18, 460, 520, "#24476B", 0.8),
       ("slope", f"M0 540 C 200 520, 400 540, {CW} 520 L{CW} {CH} L0 {CH} Z", "#F6FAFF")], 45,
      extras=park, rider=rider_glyph(300, 300, 240, "#0F1C33", rot=-25))
# Freeride : poudreuse, forêt, grosse gerbe.
scene("card_freeride", CW, CH, [(0, "#3C79B8"), (0.6, "#A8CBE8"), (1, "#E8F2FA")], None,
      [("m", 330, 170, 8, "#6F8FB0", "#F2F8FF"), ("p", 34, 380, 470, "#284B44", 1.0),
       ("m", 470, 60, 10, "#C9D9EA", "#FFFFFF"), ("p", 16, 520, 600, "#1E3B36", 1.3),
       ("slope", f"M0 600 C 200 560, 420 610, {CW} 560 L{CW} {CH} L0 {CH} Z", "#F2F7FC")], 57,
      extras=spray(330, 600, 36, 200, 12), rider=rider_glyph(300, 560, 250, "#B3202E", rot=-18), snowfall=True)

MW, MH = 560, 340
scene("map_alpine", MW, MH, [(0, "#2C7DDB"), (0.6, "#9ED0FF"), (1, "#EAF6FF")], (440, 70, 30, "#FFF6D8"),
      [("m", 190, 90, 9, "#7FA8D8", "#F4FAFF"), ("p", 20, 230, 280, "#1F4A3A", 0.6),
       ("slope", f"M0 270 C 200 240, 380 270, {MW} 250 L{MW} {MH} L0 {MH} Z", "#F4F9FF")], 71)
scene("map_forest", MW, MH, [(0, "#264E5E"), (0.6, "#6E9AA6"), (1, "#CFE3E6")], None,
      [("m", 180, 70, 9, "#4E7382", "#E3F0F2"), ("p", 40, 170, 300, "#173A33", 0.9)], 72, snowfall=True)
scene("map_peak", MW, MH, [(0, "#4FA6D8"), (0.6, "#BFE6F7"), (1, "#F0FBFF")], (100, 60, 26, "#FFFFFF"),
      [("m", 210, 170, 6, "#8FBBD8", "#FFFFFF"), ("m", 270, 80, 9, "#B8D7EA", "#FFFFFF")], 73)
scene("map_night", MW, MH, [(0, "#070B22"), (0.7, "#1C2A5A"), (1, "#3A4C82")], (460, 70, 22, "#F4F1DA"),
      [("m", 200, 90, 9, "#26335E", "#8EA2D6"), ("p", 24, 230, 290, "#0C1430", 0.7),
       ("slope", f"M0 280 C 200 250, 380 280, {MW} 260 L{MW} {MH} L0 {MH} Z", "#B9C6E8")], 74, stars=True,
      extras="".join(f'<circle cx="{x}" cy="{y}" r="5" fill="#FFD27A"/>' for x, y in [(120, 255), (200, 248), (290, 252), (380, 246)]))

# Avatar (casque, masque, col de veste).
add(f"{OUT_UI}/avatar.png", 256, 256, svg(256, 256, """
<circle cx="128" cy="128" r="124" fill="url(#avbg)"/>
<clipPath id="avc"><circle cx="128" cy="128" r="120"/></clipPath>
<g clip-path="url(#avc)">
  <path d="M40 256 C 50 190, 206 190, 216 256 Z" fill="#EDEFF3"/>
  <path d="M90 200 L128 236 L166 200 L150 256 L106 256 Z" fill="#1B1D24"/>
  <ellipse cx="128" cy="150" rx="50" ry="56" fill="#E8B48F"/>
  <path d="M70 140 C 66 70, 190 70, 186 140 L176 120 C 160 96, 96 96, 80 120 Z" fill="#15171C"/>
  <path d="M74 132 C 74 70, 182 70, 182 132 C 160 118, 96 118, 74 132 Z" fill="#20232B"/>
  <rect x="76" y="124" width="104" height="38" rx="19" fill="url(#gog)" stroke="#111" stroke-width="5"/>
  <path d="M92 132 L118 132 L108 150 L88 150 Z" fill="#FFFFFF" opacity="0.35"/>
  <path d="M104 182 C 116 194, 140 194, 152 182" stroke="#9A6A4C" stroke-width="5" fill="none" stroke-linecap="round"/>
</g>
<circle cx="128" cy="128" r="122" fill="none" stroke="#FFFFFF" stroke-width="6" opacity="0.9"/>
""", """
<radialGradient id="avbg" cx="50%" cy="35%" r="70%"><stop offset="0" stop-color="#5FC4FF"/><stop offset="1" stop-color="#1A4FA8"/></radialGradient>
<linearGradient id="gog" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#FF8A3D"/><stop offset="0.5" stop-color="#C13DFF"/>
  <stop offset="1" stop-color="#2F7BFF"/></linearGradient>
"""))

# ----------------------------------------------------------------------------------------------- Planches
BW, BH = 200, 720  # espace de dessin des planches (vignettes)


def board_outline(w=BW, h=BH):
    r = w * 0.5
    tip = w * 0.62
    inset = w * 0.08
    return (f"M0 {tip:.1f} Q {inset:.1f} {h / 2:.1f} 0 {h - tip:.1f} "
            f"C 0 {h - tip * 0.25:.1f}, {w * 0.18:.1f} {h:.1f}, {r:.1f} {h:.1f} "
            f"C {w * 0.82:.1f} {h:.1f}, {w:.1f} {h - tip * 0.25:.1f}, {w:.1f} {h - tip:.1f} "
            f"Q {w - inset:.1f} {h / 2:.1f} {w:.1f} {tip:.1f} "
            f"C {w:.1f} {tip * 0.25:.1f}, {w * 0.82:.1f} 0, {r:.1f} 0 "
            f"C {w * 0.18:.1f} 0, 0 {tip * 0.25:.1f}, 0 {tip:.1f} Z")


def splatter(rnd, n, color, x0=0, x1=BW, y0=0, y1=BH, rmin=2, rmax=9):
    return "".join(f'<circle cx="{rnd.uniform(x0, x1):.0f}" cy="{rnd.uniform(y0, y1):.0f}" r="{rnd.uniform(rmin, rmax):.1f}" fill="{color}" opacity="{rnd.uniform(0.6, 1):.2f}"/>'
                   for _ in range(n))


def mountains_band(y, color, snow, scale=1.0, flip=False):
    pts = [(-10, y), (30, y - 70 * scale), (60, y - 40 * scale), (105, y - 120 * scale), (150, y - 60 * scale),
           (175, y - 85 * scale), (215, y)]
    d = "M" + " L".join(f"{x} {yy:.0f}" for x, yy in pts) + " Z"
    caps = (f'<path d="M105 {y - 120 * scale:.0f} L122 {y - 92 * scale:.0f} L112 {y - 96 * scale:.0f} L104 {y - 84 * scale:.0f} '
            f'L95 {y - 96 * scale:.0f} L88 {y - 92 * scale:.0f} Z" fill="{snow}"/>'
            f'<path d="M30 {y - 70 * scale:.0f} L42 {y - 52 * scale:.0f} L30 {y - 56 * scale:.0f} L20 {y - 50 * scale:.0f} Z" fill="{snow}"/>')
    return f'<path d="{d}" fill="{color}"/>' + caps


BOARDS = {}


def board(bid, background, body):
    BOARDS[bid] = (background, body)


rnd = random.Random(5)
board("mountain_vibes", "#11182B",
      mountains_band(470, "#FFFFFF", "#11182B", 1.4) + mountains_band(560, "#C9D6EA", "#11182B", 1.0)
      + splatter(rnd, 40, "#FFFFFF", y0=120, y1=420, rmax=6) + '<rect x="0" y="600" width="200" height="120" fill="#FFFFFF" opacity="0.12"/>')
board("crossbones", "#0E0F12", "".join(
    f'<g transform="translate({x},{y}) rotate({r})" stroke="#FFFFFF" stroke-width="12" stroke-linecap="round">'
    f'<line x1="-26" y1="-26" x2="26" y2="26"/><line x1="26" y1="-26" x2="-26" y2="26"/></g>'
    for x, y, r in [(70, 140, 10), (135, 230, -12), (60, 330, 5), (140, 420, 15), (75, 520, -8), (130, 610, 6)]))
board("aurora", "url(#auroraG)", mountains_band(640, "#2A1C5E", "#FFD1F2", 1.3) + splatter(random.Random(8), 30, "#FFFFFF", y0=60, y1=300, rmax=3))
board("lightning", "#0A0A12", "".join(
    f'<path d="{d}" fill="none" stroke="{c}" stroke-width="{sw}" stroke-linejoin="round" stroke-linecap="round"/>'
    for d, c, sw in [("M120 40 L60 260 L120 250 L50 520 L140 300 L90 310 L150 80", "#B44BFF", 14),
                     ("M120 40 L60 260 L120 250 L50 520 L140 300 L90 310 L150 80", "#FFFFFF", 4),
                     ("M60 420 L150 560 L100 570 L160 700", "#2FE0FF", 10)]))
board("smiley", "#F4F5F7",
      '<circle cx="100" cy="360" r="70" fill="none" stroke="#111" stroke-width="10"/>'
      '<g stroke="#111" stroke-width="9" stroke-linecap="round"><line x1="66" y1="324" x2="86" y2="344"/><line x1="86" y1="324" x2="66" y2="344"/>'
      '<line x1="114" y1="324" x2="134" y2="344"/><line x1="134" y1="324" x2="114" y2="344"/></g>'
      '<path d="M66 384 C 84 410, 116 410, 134 384" stroke="#111" stroke-width="9" fill="none" stroke-linecap="round"/>'
      '<g fill="#111"><circle cx="100" cy="150" r="6"/><circle cx="100" cy="570" r="6"/><circle cx="100" cy="600" r="6"/><circle cx="100" cy="120" r="6"/></g>')
board("toxic", "#D6F12A", splatter(random.Random(3), 26, "#101010", rmin=6, rmax=26)
      + '<path d="M0 300 C 60 260, 120 360, 200 300 L200 340 C 120 400, 60 300, 0 340 Z" fill="#101010"/>')
board("forest", "#E9EDF2", pines(random.Random(4), 18, 300, 700, 0, 200, "#3B4552", 1.2) + '<rect x="0" y="0" width="200" height="200" fill="#C7D0DA"/>'
      + pines(random.Random(9), 8, 120, 200, 0, 200, "#8592A3", 0.9))
board("royal", "url(#royalG)",
      '<g transform="translate(100,360) scale(1.1)"><path d="M-60 30 L-56 -30 L-30 -4 L0 -46 L30 -4 L56 -30 L60 30 Z" fill="#FFC21A" stroke="#7A4A00" stroke-width="5" stroke-linejoin="round"/>'
      '<rect x="-60" y="30" width="120" height="16" rx="4" fill="#FFC21A" stroke="#7A4A00" stroke-width="5"/></g>'
      + "".join(f'<path d="M{x} {y} l5 -12 l5 12 l12 5 l-12 5 l-5 12 l-5 -12 l-12 -5 z" fill="#FFE27A" opacity="0.8"/>'
                for x, y in [(40, 140), (150, 200), (60, 560), (140, 620), (100, 80)]))
board("glacier", "url(#glacierG)", "".join(
    f'<path d="{d}" fill="none" stroke="#FFFFFF" stroke-width="3" opacity="0.75"/>'
    for d in ["M0 200 L60 230 L90 190 L150 260 L200 240", "M20 400 L80 360 L120 420 L200 380", "M0 560 L70 520 L110 580 L170 540 L200 560",
              "M90 190 L100 120", "M120 420 L130 500", "M110 580 L100 650"]))
topo = []
for i in range(14):
    yy = 60 + i * 48
    topo.append(f'<path d="M-10 {yy} C 40 {yy - 30}, 80 {yy + 30}, 110 {yy} S 170 {yy - 26}, 210 {yy + 6}" fill="none" stroke="#E7B53C" stroke-width="3" opacity="0.85"/>')
board("gold_rush", "#0B0B0D", "".join(topo) + '<circle cx="100" cy="360" r="40" fill="none" stroke="#FFD25A" stroke-width="6"/>')
board("midnight", "url(#nightG)", splatter(random.Random(12), 50, "#FFFFFF", rmin=1, rmax=3)
      + '<circle cx="120" cy="230" r="44" fill="#F4F1DA"/><circle cx="140" cy="216" r="40" fill="#141C3E"/>'
      + mountains_band(690, "#0A0F24", "#7F8FC0", 1.2))

BOARD_DEFS = """
<linearGradient id="auroraG" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#FF7EB8"/><stop offset="0.45" stop-color="#A44BFF"/>
  <stop offset="1" stop-color="#2E7BFF"/></linearGradient>
<linearGradient id="royalG" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#6B1FC4"/><stop offset="1" stop-color="#2A0B5E"/></linearGradient>
<linearGradient id="glacierG" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#5FE6F0"/><stop offset="1" stop-color="#127A9E"/></linearGradient>
<linearGradient id="nightG" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#141C3E"/><stop offset="1" stop-color="#2B3A78"/></linearGradient>
<linearGradient id="bsheen" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="#FFFFFF" stop-opacity="0"/>
  <stop offset="0.35" stop-color="#FFFFFF" stop-opacity="0.16"/><stop offset="0.5" stop-color="#FFFFFF" stop-opacity="0"/></linearGradient>
"""

for bid, (bg, body) in BOARDS.items():
    outline = board_outline()
    # Vignette : forme de planche, reflet et liseré.
    thumb = (f'<clipPath id="bc_{bid}"><path d="{outline}"/></clipPath>'
             f'<g clip-path="url(#bc_{bid})"><rect width="{BW}" height="{BH}" fill="{bg}"/>{body}'
             f'<rect width="{BW}" height="{BH}" fill="url(#bsheen)"/></g>'
             f'<path d="{outline}" fill="none" stroke="#FFFFFF" stroke-opacity="0.85" stroke-width="5"/>')
    add(f"{OUT_UI}/Boards/board_{bid}.png", BW, BH, svg(BW, BH, thumb, BOARD_DEFS))
    # Texture de la planche en jeu : même dessin, plein cadre, aux proportions de la planche 3D (recadrée).
    tex = f'<rect width="{BW}" height="{BH}" fill="{bg}"/>{body}'
    add(f"{OUT_UI}/Boards/boardtex_{bid}.png", 192, 1024,
        f'<svg xmlns="http://www.w3.org/2000/svg" width="192" height="1024" viewBox="0 0 {BW} {BH}" '
        f'preserveAspectRatio="xMidYMid slice"><defs>{BOARD_DEFS}</defs>{tex}</svg>')

# ----------------------------------------------------------------------------------------------- Page


def font_face(family, file):
    return f'@font-face {{ font-family: "{family}"; src: url("file://{file}"); }}'


css = "\n".join([
    font_face("BarlowBlackItalic", os.path.join(FONTS, "BarlowCondensed-BlackItalic.ttf")),
    font_face("BarlowXBItalic", os.path.join(FONTS, "BarlowCondensed-ExtraBoldItalic.ttf")),
    font_face("MI", ICON_FONT),
    "html, body { margin: 0; background: transparent; }",
    ".asset { position: relative; overflow: hidden; margin: 4px; display: inline-block; vertical-align: top; }",
    ".icon { font-family: MI; font-size: 108px; width: 128px; height: 128px; line-height: 128px; text-align: center;"
    " color: #FFFFFF; -webkit-font-smoothing: antialiased; }",
    ".logo { font-family: BarlowBlackItalic; font-size: 270px; letter-spacing: 4px; }",
    ".mi { font-family: MI; }",
])

os.makedirs(BUILD, exist_ok=True)
with open(os.path.join(BUILD, "art.html"), "w", encoding="utf-8") as f:
    f.write(f"<!DOCTYPE html><html><head><meta charset='utf-8'><style>{css}</style></head><body>\n")
    for i, (path, w, h, html) in enumerate(assets):
        f.write(f'<div class="asset" id="a{i}" data-out="{path}" style="width:{w}px;height:{h}px">{html}</div>\n')
    f.write("</body></html>\n")
print(f"{len(assets)} éléments -> {os.path.join(BUILD, 'art.html')}")
