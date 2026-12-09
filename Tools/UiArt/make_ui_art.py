#!/usr/bin/env python3
"""
Génère les éléments graphiques dessinés de l'interface de SNOW RUSH (icônes, couronne, bannières « coup de
pinceau », dégradés, avatar, designs de planches) sous forme d'une page HTML/SVG, puis render.js les photographie en
PNG transparents dans Assets/SnowRush/Resources/UI. Les images illustrées (logo, pièce, gemme, coffres, fonds,
cartes des modes et des pistes, planches Gold Rush, Éclair et Minuit) sont reçues dans Art/Incoming et préparées par
import_incoming.py.

    python3 Tools/UiArt/make_ui_art.py      # écrit Tools/UiArt/build/art.html
    node Tools/UiArt/render.js              # écrit les PNG

Ce qui est généré ici est dessiné ici (formes SVG, dégradés, filtres) : aucune image extérieure. Polices : Barlow Condensed
(SIL OFL 1.1). Icônes : Material Icons (Apache 2.0), rendues en PNG depuis la police.
"""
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
    "sell": "f05b", "storefront": "ea12", "rotate": "e577", "swipe": "e9ec", "snowflake": "eb3b",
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

# ----------------------------------------------------------------------------------------------- Couronne (Premium)
# Pièce, gemme, logo, cartes des modes et des pistes, coffres : images illustrées reçues, préparées par
# import_incoming.py (plus dessinées ici).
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

# ----------------------------------------------------------------------------------------------- Sapins (planche Forest) et avatar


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


# Gold Rush, Éclair et Minuit : dessins reçus (Art/Incoming), préparés par import_incoming.py.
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
BOARD_DEFS = """
<linearGradient id="auroraG" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#FF7EB8"/><stop offset="0.45" stop-color="#A44BFF"/>
  <stop offset="1" stop-color="#2E7BFF"/></linearGradient>
<linearGradient id="royalG" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#6B1FC4"/><stop offset="1" stop-color="#2A0B5E"/></linearGradient>
<linearGradient id="glacierG" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#5FE6F0"/><stop offset="1" stop-color="#127A9E"/></linearGradient>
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
])

os.makedirs(BUILD, exist_ok=True)
with open(os.path.join(BUILD, "art.html"), "w", encoding="utf-8") as f:
    f.write(f"<!DOCTYPE html><html><head><meta charset='utf-8'><style>{css}</style></head><body>\n")
    for i, (path, w, h, html) in enumerate(assets):
        f.write(f'<div class="asset" id="a{i}" data-out="{path}" style="width:{w}px;height:{h}px">{html}</div>\n')
    f.write("</body></html>\n")
print(f"{len(assets)} éléments -> {os.path.join(BUILD, 'art.html')}")
