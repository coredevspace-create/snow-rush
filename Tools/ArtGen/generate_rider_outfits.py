"""Tenues des riders : variantes de couleur de la texture du rider (veste, pantalon, casque, verres du masque).

Le modèle 3D reste le même (rider Meshy riggé, CC BY 4.0) : seules ses couleurs changent. Pour savoir quelle partie
du corps occupe chaque pixel de la texture, le script relit le maillage dans la source Blender
(Tools/ArtGen/RiderSource/SnowRushRider_v2.blend) et « dessine » chaque triangle dans l'espace UV avec l'os qui le
porte (tête, buste, bras, mains, jambes, pieds). Les couleurs d'origine servent ensuite à séparer les empiècements
kaki des parties noires et à trouver les verres irisés. Chaque zone est recolorée en gardant ses plis et ses ombres.

Usage (Python de Blender, module bpy 4.x, avec numpy, scipy et Pillow) :
    python Tools/ArtGen/generate_rider_outfits.py            # écrit les textures
    python Tools/ArtGen/generate_rider_outfits.py --preview  # + planche de contrôle (rendu Cycles, lent)
    python Tools/ArtGen/generate_rider_outfits.py --portraits  # + vignettes de l'interface (Resources/UI/Riders)
    python Tools/ArtGen/generate_rider_outfits.py --accessories  # + vignettes des accessoires (Resources/UI/Accessories)
    ... --renders-only  # rendus seuls, avec les textures déjà écrites
Accessoires (bonnets, sacs à dos) : formes approchées de celles du jeu (RiderAccessoryMeshes.cs), couleurs lues dans
Assets/SnowRush/Scripts/Simulation/AccessoryCatalog.cs (une seule source). Le rider porte son accessoire « signature »
sur sa vignette (Blaze son bonnet, Nova son sac).
Bandes réfléchissantes : rubans gris argent autour des avant-bras et des tibias, en travers du dos et à l'arrière du
casque, peints sur toutes les tenues (le rider « kaki » compris). Leur masque (rider_reflective_mask.png, mêmes UV)
les fait briller la nuit en jeu (shader SnowRush/Rider Night Glow).

Sortie : Assets/SnowRush/Resources/Riders/rider_<id>_albedo.jpg (les quatre riders) et rider_reflective_mask.png ;
aperçu : docs/images/RiderOutfits_Preview.png.
"""
import os
import re
import sys

import numpy as np
from PIL import Image
from scipy import ndimage

import bpy

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
BLEND = os.path.join(ROOT, "Tools", "ArtGen", "RiderSource", "SnowRushRider_v2.blend")
ALBEDO = os.path.join(ROOT, "Assets", "SnowRush", "Art", "Rider", "SnowRushRider_v2_Albedo.jpg")
OUT_DIR = os.path.join(ROOT, "Assets", "SnowRush", "Resources", "Riders")
ACCESSORY_SOURCE = os.path.join(ROOT, "Assets", "SnowRush", "Scripts", "Simulation", "AccessoryCatalog.cs")
ACCESSORY_DIR = os.path.join(ROOT, "Assets", "SnowRush", "Resources", "UI", "Accessories")

# Zones du corps (valeurs de la carte des zones).
HEAD, JACKET, GLOVES, PANTS, BOOTS = 1, 2, 3, 4, 5
BONE_ZONE = {
    "Head": HEAD, "Neck": HEAD,
    "Spine": JACKET, "Spine1": JACKET, "Spine2": JACKET,
    "LeftShoulder": JACKET, "LeftArm": JACKET, "LeftForeArm": JACKET,
    "RightShoulder": JACKET, "RightArm": JACKET, "RightForeArm": JACKET,
    "LeftHand": GLOVES, "RightHand": GLOVES,
    "LeftUpLeg": PANTS, "LeftLeg": PANTS, "RightUpLeg": PANTS, "RightLeg": PANTS,
    "LeftFoot": BOOTS, "LeftToeBase": BOOTS, "RightFoot": BOOTS, "RightToeBase": BOOTS,
    "Hips": 0,  # bas de veste ou haut du pantalon : décidé par la hauteur
}
BELT_HEIGHT = 0.97      # m : au-dessus, le bassin porte la veste
HELMET_HEIGHT = 1.615   # m : au-dessus, la tête est le casque (en dessous : masque, cagoule, col)

# Bandes réfléchissantes. Autour des membres : os, position le long de l'os (0 = articulation du haut, 1 = du bas),
# largeur (m). En travers du dos et de l'arrière du casque : zone, hauteur du milieu (m), largeur (m), demi-longueur
# en x (m) ; seulement sur les faces tournées vers l'arrière (+y dans la source Blender, le rider regarde vers -y).
LIMB_BANDS = [("LeftForeArm", 0.55, 0.045), ("RightForeArm", 0.55, 0.045),
              ("LeftLeg", 0.36, 0.05), ("RightLeg", 0.36, 0.05)]
BACK_BANDS = [("jacket", 1.265, 0.045, 0.17), ("helmet", 1.675, 0.03, 0.09)]
TAPE = (198, 204, 212)  # sRGB : gris argent du ruban (plis gardés)
MASK_SIZE = 1024

# Tenues : couleurs sRGB des zones (None = inchangé). « lens_hue » : rotation de teinte des verres (degrés).
OUTFITS = {
    "glacier": dict(accent=(96, 168, 222), base=(230, 237, 243), pants=(30, 46, 80), helmet=(236, 240, 244),
                    gloves=(30, 46, 80), lens_hue=180),
    "braise": dict(accent=(200, 48, 40), base=(44, 42, 46), pants=(78, 80, 86), helmet=None,
                   gloves=None, lens_hue=40),
    "aurore": dict(accent=(48, 182, 166), base=(62, 44, 104), pants=(186, 190, 198), helmet=(48, 182, 166),
                   gloves=(62, 44, 104), lens_hue=120),
}


def load_mesh():
    """Sommets, zone et os dominant de chaque sommet, normales, triangles et UV ; position des os au repos."""
    bpy.ops.wm.open_mainfile(filepath=BLEND)
    obj = bpy.data.objects["RiderMesh"]
    me = obj.data
    co = np.array([v.co[:] for v in me.vertices], dtype=np.float64)
    normals = np.array([v.normal[:] for v in me.vertices], dtype=np.float64)
    names = [g.name for g in obj.vertex_groups]
    weights = np.zeros((len(me.vertices), len(names)))
    for v in me.vertices:
        for g in v.groups:
            weights[v.index, g.group] = g.weight
    dominant = weights.argmax(1)
    zone = np.array([BONE_ZONE[names[i]] for i in dominant])
    hips = zone == 0
    zone[hips] = np.where(co[hips, 2] > BELT_HEIGHT, JACKET, PANTS)
    uv = me.uv_layers.active.data
    tris, tri_uv = [], []
    for p in me.polygons:
        if len(p.vertices) != 3:
            continue
        tris.append(list(p.vertices))
        tri_uv.append([uv[i].uv[:] for i in p.loop_indices])
    arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
    bones = {b.name: (np.array((arm.matrix_world @ b.head_local)[:]), np.array((arm.matrix_world @ b.tail_local)[:]))
             for b in arm.data.bones}
    return dict(co=co, normals=normals, zone=zone, bone=dominant, bone_names=names,
                tris=np.array(tris), tri_uv=np.array(tri_uv), bones=bones)


def rasterize(mesh, size):
    """Pour chaque pixel de la texture, marges comprises : zone, os dominant, position (m) et normale du point du
    corps qu'il habille."""
    co, zone, bone, normals = mesh["co"], mesh["zone"], mesh["bone"], mesh["normals"]
    zmap = np.zeros((size, size), np.uint8)
    bmap = np.zeros((size, size), np.int16)
    pos = np.zeros((size, size, 3), np.float32)
    nrm = np.zeros((size, size, 3), np.float32)
    for t, uvs in zip(mesh["tris"], mesh["tri_uv"]):
        px = uvs * size - 0.5
        px[:, 1] = size - 1 - px[:, 1]  # V vers le haut, lignes de l'image vers le bas
        x0, y0 = np.floor(px.min(0)).astype(int)
        x1, y1 = np.ceil(px.max(0)).astype(int)
        x0, y0, x1, y1 = max(x0, 0), max(y0, 0), min(x1, size - 1), min(y1, size - 1)
        if x1 < x0 or y1 < y0:
            continue
        gx, gy = np.meshgrid(np.arange(x0, x1 + 1), np.arange(y0, y1 + 1))
        (ax, ay), (bx, by), (cx, cy) = px
        det = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy)
        if abs(det) < 1e-12:
            continue
        l1 = ((by - cy) * (gx - cx) + (cx - bx) * (gy - cy)) / det
        l2 = ((cy - ay) * (gx - cx) + (ax - cx) * (gy - cy)) / det
        l3 = 1.0 - l1 - l2
        inside = (l1 >= -0.02) & (l2 >= -0.02) & (l3 >= -0.02)
        if not inside.any():
            continue
        lam = np.stack([l1, l2, l3], -1)[inside]
        nearest = lam.argmax(1)
        ys, xs = gy[inside], gx[inside]
        zmap[ys, xs] = zone[t][nearest]
        bmap[ys, xs] = bone[t][nearest]
        pos[ys, xs] = lam @ co[t]
        nrm[ys, xs] = lam @ normals[t]
    # Marges autour des îlots UV : valeurs du pixel couvert le plus proche.
    missing = zmap == 0
    _, (iy, ix) = ndimage.distance_transform_edt(missing, return_indices=True)
    nrm = nrm[iy, ix]
    nrm /= np.maximum(np.linalg.norm(nrm, axis=-1, keepdims=True), 1e-6)
    return dict(zone=zmap[iy, ix], bone=bmap[iy, ix], pos=pos[iy, ix], nrm=nrm)


def to_linear(c):
    c = c / 255.0
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def to_srgb(c):
    c = np.clip(c, 0.0, 1.0)
    return np.where(c <= 0.0031308, c * 12.92, 1.055 * np.power(c, 1 / 2.4) - 0.055) * 255.0


def hsv(img):
    rgb = img / 255.0
    mx, mn = rgb.max(-1), rgb.min(-1)
    sat = np.where(mx > 1e-6, (mx - mn) / np.maximum(mx, 1e-6), 0)
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    d = np.maximum(mx - mn, 1e-6)
    hue = np.where(mx == r, (g - b) / d % 6, np.where(mx == g, (b - r) / d + 2, (r - g) / d + 4)) * 60.0
    return hue, sat, mx


def recolor(lin, mask, target, contrast):
    """Zone recolorée : couleur cible en moyenne, plis et ombres d'origine (contraste ramené à « contrast »)."""
    lum = lin @ np.array([0.2126, 0.7152, 0.0722])
    ref = np.median(lum[mask > 0.5]) if (mask > 0.5).any() else 0.1
    shade = 1.0 + contrast * (lum / max(ref, 1e-4) - 1.0)
    shade = np.clip(shade, 0.25, 1.8)
    new = to_linear(np.array(target, np.float64))[None, None, :] * shade[..., None]
    return lin * (1 - mask[..., None]) + new * mask[..., None]


def apply_tape(lin, mask, contrast=0.4):
    """Ruban réfléchissant par-dessus la tenue : couleur TAPE, plis du tissu dessous gardés (relief local seulement,
    pour qu'un ruban sur la veste sombre et un autre sur le casque clair aient la même teinte)."""
    lum = lin @ np.array([0.2126, 0.7152, 0.0722])
    local = ndimage.gaussian_filter(lum, 6.0)
    shade = np.clip(1.0 + contrast * (lum / np.maximum(local, 1e-4) - 1.0), 0.65, 1.25)
    new = to_linear(np.array(TAPE, np.float64))[None, None, :] * shade[..., None]
    return lin * (1 - mask[..., None]) + new * mask[..., None]


def rotate_hue(img, mask, degrees):
    """Rotation de teinte (verres du masque) en gardant luminosité et saturation."""
    theta = np.radians(degrees)
    c, s = np.cos(theta), np.sin(theta)
    k = 1.0 / 3.0
    sq = np.sqrt(k)
    m = np.array([
        [c + (1 - c) * k, k * (1 - c) - sq * s, k * (1 - c) + sq * s],
        [k * (1 - c) + sq * s, c + k * (1 - c), k * (1 - c) - sq * s],
        [k * (1 - c) - sq * s, k * (1 - c) + sq * s, c + k * (1 - c)],
    ])
    rotated = np.clip(img @ m.T, 0, 255)
    return img * (1 - mask[..., None]) + rotated * mask[..., None]


def soft(mask, sigma=1.2):
    return np.clip(ndimage.gaussian_filter(mask.astype(np.float32), sigma), 0, 1)


def fill_small_holes(mask, max_area):
    """Bouche les trous de moins de max_area pixels (plis sombres), garde les grands (fermeture, poches)."""
    holes = ndimage.binary_fill_holes(mask) & ~mask
    labels, n = ndimage.label(holes)
    if n == 0:
        return mask
    areas = ndimage.sum(holes, labels, index=np.arange(1, n + 1))
    small = np.zeros(n + 1, bool)
    small[1:] = areas < max_area
    return mask | small[labels]


def band(distance, half_width, feather=0.004):
    """1 au milieu d'une bande de demi-largeur donnée (m), 0 au-delà, bords adoucis (anti-crénelage)."""
    return np.clip((half_width - np.abs(distance)) / feather + 0.5, 0.0, 1.0)


def reflective_mask(mesh, raster):
    """Bandes réfléchissantes : 1 sur le ruban, 0 ailleurs (voir LIMB_BANDS et BACK_BANDS)."""
    pos, nrm, zone, bone = raster["pos"], raster["nrm"], raster["zone"], raster["bone"]
    mask = np.zeros(zone.shape, np.float32)
    for name, t, width in LIMB_BANDS:
        head, tail = mesh["bones"][name]
        axis = tail - head
        length = np.linalg.norm(axis)
        along = (pos - head) @ (axis / length) - t * length
        sel = bone == mesh["bone_names"].index(name)
        mask = np.maximum(mask, band(along, width / 2) * sel)
    helmet = (zone == HEAD) & (pos[..., 2] > HELMET_HEIGHT)
    areas = {"jacket": zone == JACKET, "helmet": helmet}
    for area, z, width, half_x in BACK_BANDS:
        back = np.clip((nrm[..., 1] - 0.15) / 0.2, 0.0, 1.0)  # faces tournées vers l'arrière
        across = band(pos[..., 0], half_x, feather=0.03)
        mask = np.maximum(mask, band(pos[..., 2] - z, width / 2) * across * back * areas[area])
    return mask


def build_masks(img, zmap, height):
    hue, sat, val = hsv(img)
    # Couleurs lissées (bruit JPEG et plis) pour séparer le kaki du noir : le kaki dans l'ombre reste kaki.
    blurred = np.stack([ndimage.gaussian_filter(img[..., c], 2.0) for c in range(3)], -1)
    bhue, bsat, bval = hsv(blurred)
    khaki_color = (bhue > 40) & (bhue < 140) & (bsat > 0.1) & (bval > 0.07)

    head = zmap == HEAD
    lens = head & (sat > 0.42) & (val > 0.3)
    lens = ndimage.binary_opening(lens, iterations=1)
    lens = ndimage.binary_dilation(lens, iterations=2) & head & (sat > 0.25)
    helmet = head & ~lens & (height > HELMET_HEIGHT)
    # Capuche et col (tête, sous le casque) : kaki d'origine, donc couleur d'accent comme la veste.
    hood = head & ~lens & ~helmet & khaki_color & (bsat < 0.4)
    jacket = zmap == JACKET
    khaki = (jacket | hood) & khaki_color
    khaki = ndimage.binary_closing(ndimage.binary_opening(khaki, iterations=1), iterations=3) & (jacket | head) & ~lens & ~helmet
    khaki = fill_small_holes(khaki, 400)
    dark = jacket & ~khaki
    return dict(lens=soft(lens), helmet=soft(helmet), accent=soft(khaki), base=soft(dark),
                pants=soft(zmap == PANTS), gloves=soft(zmap == GLOVES))


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    if "--renders-only" in sys.argv:
        bpy.ops.wm.open_mainfile(filepath=BLEND)  # textures déjà écrites : seulement les rendus
    else:
        write_textures()

    if "--preview" in sys.argv or "--portraits" in sys.argv or "--accessories" in sys.argv:
        setup_scene()
        accessories = build_accessories()
        if "--preview" in sys.argv:
            render_preview(accessories)
        if "--portraits" in sys.argv:
            render_portraits(accessories)
        if "--accessories" in sys.argv:
            render_accessories(accessories)


def write_textures():
    """Masque des bandes réfléchissantes et texture de chaque tenue (Resources/Riders)."""
    img = np.asarray(Image.open(ALBEDO).convert("RGB"), dtype=np.float64)
    size = img.shape[0]
    mesh = load_mesh()
    raster = rasterize(mesh, size)
    zmap, height = raster["zone"], raster["pos"][..., 2]
    masks = build_masks(img, zmap, height)
    for name, m in masks.items():
        print(f"zone {name:7s}: {100.0 * (m > 0.5).mean():5.1f} % de la texture")
    tape = reflective_mask(mesh, raster)
    print(f"bandes réfléchissantes : {100.0 * (tape > 0.5).mean():5.2f} % de la texture")
    small = Image.fromarray((tape * 255).round().astype(np.uint8)).resize((MASK_SIZE, MASK_SIZE), Image.LANCZOS)
    small.convert("RGB").save(os.path.join(OUT_DIR, "rider_reflective_mask.png"), optimize=True)
    print("écrit :", os.path.join(OUT_DIR, "rider_reflective_mask.png"))

    for outfit_id, spec in [("kaki", {})] + list(OUTFITS.items()):
        lin = to_linear(img)
        # Les parties sombres passées en clair gardent moins de contraste (sinon le moindre pli devient une tache).
        for zone_name in ("accent", "base", "pants", "helmet", "gloves"):
            target = spec.get(zone_name)
            if target is None:
                continue
            bright = sum(target) / 3 > 140
            lin = recolor(lin, masks[zone_name], target, contrast=0.55 if bright else 0.85)
        lin = apply_tape(lin, tape)
        out = to_srgb(lin)
        if spec.get("lens_hue"):
            out = rotate_hue(out, masks["lens"], spec["lens_hue"])
        path = os.path.join(OUT_DIR, f"rider_{outfit_id}_albedo.jpg")
        Image.fromarray(out.round().astype(np.uint8)).save(path, quality=90, optimize=True)
        print("écrit :", path)


def load_accessories():
    """Accessoires du jeu, relus dans AccessoryCatalog.cs : identifiant, emplacement, rider d'origine, couleurs."""
    text = open(ACCESSORY_SOURCE, encoding="utf-8").read()
    items = []
    for block in re.findall(r"new AccessoryDef\s*\{(.*?)\}", text, re.S):
        def field(pattern):
            m = re.search(pattern, block)
            return m.group(1) if m else None
        if field(r'Id\s*=\s*"([^"]+)"') is None:
            continue  # « new AccessoryDef { … } » cité dans un commentaire
        colors = [int(field(name + r"\s*=\s*0x([0-9A-Fa-f]{6})"), 16) for name in ("MainColor", "AccentColor", "DetailColor")]
        items.append(dict(id=field(r'Id\s*=\s*"([^"]+)"'), slot=field(r"Slot\s*=\s*AccessorySlot\.(\w+)"),
                          signature_of=field(r'SignatureOf\s*=\s*"([^"]+)"'), colors=colors))
    if not items:
        raise SystemExit("aucun accessoire lu dans " + ACCESSORY_SOURCE)
    return items


# Accessoires (mêmes formes que le jeu : RiderAccessoryMeshes.cs ; couleurs : AccessoryCatalog.cs).
ACCESSORIES = load_accessories()


def hex_color(rgb):
    c = np.array([(rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255], np.float64)
    return tuple(to_linear(c)) + (1.0,)


def plain_material(name, rgb, roughness):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    bsdf = m.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = hex_color(rgb)
    bsdf.inputs["Roughness"].default_value = roughness
    return m


def smooth(obj, angle=None):
    """Ombrage lisse d'un objet ; avec un angle, les arêtes plus vives que lui restent nettes."""
    for o in bpy.context.selected_objects:
        o.select_set(False)
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    if angle is not None and hasattr(bpy.ops.object, "shade_smooth_by_angle"):
        bpy.ops.object.shade_smooth_by_angle(angle=angle)
    else:
        bpy.ops.object.shade_smooth()


def build_accessories():
    """Bonnets et sacs à dos approchés avec des primitives Blender (coordonnées du modèle : devant = -y), cachés.
    Renvoie {identifiant de l'accessoire: [objets]}."""
    import bmesh
    import math
    from mathutils import Vector
    objects = {}
    for acc in ACCESSORIES:
        outfit_id = acc["id"]
        parts = []
        if acc["slot"] == "Hat":
            main, cuff, pompom = acc["colors"]
            tilt = -math.atan2(0.055, 0.28)  # bord plus haut devant (au-dessus du masque)
            bpy.ops.mesh.primitive_uv_sphere_add(segments=40, ring_count=20, radius=1, location=(0, -0.02, 1.66))
            dome = bpy.context.object
            dome.scale = (0.112, 0.14, 0.14)
            bpy.ops.object.transform_apply(scale=True)
            bm = bmesh.new()
            bm.from_mesh(dome.data)
            normal = Vector((0, math.sin(-tilt), math.cos(-tilt)))
            bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=Vector((0, -0.02, 1.6725)),
                                   plane_no=normal, clear_inner=True)
            bm.to_mesh(dome.data)
            bm.free()
            dome.data.materials.append(plain_material(outfit_id + "_bonnet", main, 0.9))
            bpy.ops.mesh.primitive_cylinder_add(vertices=40, radius=1, depth=0.05, location=(0, -0.02, 1.695),
                                                rotation=(tilt, 0, 0))
            band = bpy.context.object
            band.scale = (0.119, 0.149, 1)
            band.modifiers.new("arrondi", "BEVEL").width = 0.012
            band.data.materials.append(plain_material(outfit_id + "_revers", cuff, 0.9))
            bpy.ops.mesh.primitive_uv_sphere_add(segments=20, ring_count=12, radius=0.045, location=(0, -0.02, 1.828))
            ball = bpy.context.object
            ball.data.materials.append(plain_material(outfit_id + "_pompon", pompom, 1.0))
            parts += [dome, band, ball]
            # Laine lisse comme dans le jeu (normales calculées) : pas de facettes, arêtes du revers gardées.
            smooth(dome)
            smooth(ball)
            smooth(band, angle=0.7)
        else:
            body, accent, strap = acc["colors"]
            tilt = math.radians(5.3)  # le haut du sac vient vers le dos
            pivot = Vector((0, 0.238, 1.17))
            rot = Vector((tilt, 0, 0))

            def box(name, local, size, bevel, rgb, roughness):
                from mathutils import Euler
                offset = Vector(local)
                offset.rotate(Euler(rot))
                bpy.ops.mesh.primitive_cube_add(size=1, location=pivot + offset, rotation=rot)
                o = bpy.context.object
                o.scale = size
                o.modifiers.new("arrondi", "BEVEL").width = bevel
                o.modifiers["arrondi"].segments = 3
                o.data.materials.append(plain_material(name, rgb, roughness))
                return o

            # x = largeur, y = épaisseur (vers l'arrière), z = hauteur.
            parts.append(box(outfit_id + "_sac", (0, 0, 0), (0.30, 0.13, 0.40), 0.04, body, 0.7))
            parts.append(box(outfit_id + "_rabat", (0, 0.006, 0.165), (0.305, 0.145, 0.10), 0.03, accent, 0.65))
            parts.append(box(outfit_id + "_poche", (0, 0.077, -0.075), (0.2, 0.05, 0.17), 0.02, accent, 0.65))
            for x in (-0.118, 0.118):
                parts.append(box(outfit_id + "_sangle", (x, 0.069, -0.01), (0.026, 0.014, 0.36), 0.005, strap, 0.8))
        objects[outfit_id] = parts
        for o in parts:
            o.hide_render = True
    return objects


def show_outfit(outfit_id, accessories, tex):
    """Tenue d'un rider, avec ses accessoires d'origine (ceux dont il est le rider « signature »)."""
    path = os.path.join(OUT_DIR, f"rider_{outfit_id}_albedo.jpg")
    tex.image = bpy.data.images.load(path)
    worn = {a["id"] for a in ACCESSORIES if a["signature_of"] == outfit_id}
    for acc_id, parts in accessories.items():
        for o in parts:
            o.hide_render = acc_id not in worn


def render_accessories(accessories):
    """Vignettes des accessoires seuls, de trois quarts, fond transparent (Resources/UI/Accessories/acc_<id>.png)."""
    import math
    from mathutils import Vector
    sc = bpy.context.scene
    cam = sc.camera
    sun = bpy.data.objects["sun"]
    sc.cycles.samples = 64
    sc.render.film_transparent = True
    sc.render.image_settings.color_mode = "RGBA"
    sc.render.resolution_x = sc.render.resolution_y = 256
    cam.data.lens = 70
    cam.data.sensor_fit = "VERTICAL"
    bpy.data.objects["RiderMesh"].hide_render = True
    os.makedirs(ACCESSORY_DIR, exist_ok=True)
    half_fov = math.atan(cam.data.sensor_height / 2 / cam.data.lens)
    for acc in ACCESSORIES:
        for acc_id, parts in accessories.items():
            for o in parts:
                o.hide_render = acc_id != acc["id"]
        if acc["slot"] == "Hat":
            # Bonnet vu de devant, de côté et un peu d'au-dessus (le pompon dépasse).
            target, view, frame = Vector((0, -0.02, 1.755)), Vector((0.55, -0.75, 0.42)), 0.34
        else:
            # Sac vu de dos (le rider regarde vers -y), de côté et un peu d'au-dessus : rabat, poche et sangles.
            target, view, frame = Vector((0, 0.25, 1.17)), Vector((-0.6, 0.8, 0.3)), 0.6
        view.normalize()
        cam.location = target + view * (frame / 2 / math.tan(half_fov))
        cam.rotation_euler = (target - cam.location).to_track_quat("-Z", "Y").to_euler()
        # Soleil du côté de la caméra, plus haut et décalé : volumes lisibles, pas de contre-jour.
        light = (view + Vector((0, 0, 0.9)) + view.cross(Vector((0, 0, 1))) * 0.5).normalized()
        sun.rotation_euler = light.to_track_quat("Z", "Y").to_euler()
        sc.render.filepath = os.path.join(ACCESSORY_DIR, f"acc_{acc['id']}.png")
        bpy.ops.render.render(write_still=True)
        print("vignette :", sc.render.filepath)
    bpy.data.objects["RiderMesh"].hide_render = False


def setup_scene():
    import math
    from mathutils import Euler
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    sc.cycles.device = "CPU"
    world = bpy.data.worlds.new("w")
    sc.world = world
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.62, 0.7, 0.85, 1)
    sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN"))
    sc.collection.objects.link(sun)
    sun.data.energy = 4
    sun.rotation_euler = Euler((math.radians(50), 0, math.radians(30)))
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    sc.collection.objects.link(cam)
    sc.camera = cam


def body_texture_node():
    mat = bpy.data.objects["RiderMesh"].active_material
    return next(n for n in mat.node_tree.nodes if n.type == "TEX_IMAGE" and n.image and "albedo" in n.image.name.lower())


def render_preview(accessories):
    """Planche de contrôle : chaque tenue de face et de dos (Cycles, processeur)."""
    from mathutils import Vector
    sc = bpy.context.scene
    cam = sc.camera
    sc.cycles.samples = 16
    sc.render.film_transparent = False
    sc.render.resolution_x, sc.render.resolution_y = 360, 520
    cam.data.lens = 50
    tex = body_texture_node()
    tiles = []
    for outfit_id in ["kaki"] + list(OUTFITS):
        show_outfit(outfit_id, accessories, tex)
        for view, loc in (("face", (0.5, -4.0, 1.25)), ("dos", (-0.5, 4.0, 1.35))):
            cam.location = loc
            cam.rotation_euler = (Vector((0, 0, 0.92)) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
            sc.render.filepath = os.path.join(bpy.app.tempdir or "/tmp", f"_preview_{outfit_id}_{view}.png")
            bpy.ops.render.render(write_still=True)
            tiles.append(Image.open(sc.render.filepath).convert("RGB"))
            os.remove(sc.render.filepath)
    w, h = tiles[0].size
    sheet = Image.new("RGB", (w * len(tiles), h))
    for i, t in enumerate(tiles):
        sheet.paste(t, (i * w, 0))
    preview = os.path.join(ROOT, "docs", "images", "RiderOutfits_Preview.png")
    os.makedirs(os.path.dirname(preview), exist_ok=True)
    sheet.save(preview, optimize=True)
    print("aperçu :", preview)


def render_portraits(accessories):
    """Vignettes de l'écran Personnalisation : buste de trois quarts, fond transparent (Resources/UI/Riders)."""
    from mathutils import Vector
    sc = bpy.context.scene
    cam = sc.camera
    sc.cycles.samples = 48
    sc.render.film_transparent = True
    sc.render.image_settings.color_mode = "RGBA"
    sc.render.resolution_x, sc.render.resolution_y = 320, 400
    cam.data.lens = 85
    cam.data.sensor_fit = "VERTICAL"
    target = Vector((0, 0.02, 1.47))
    cam.location = Vector((0.85, -2.8, 1.58))
    cam.rotation_euler = (target - cam.location).to_track_quat("-Z", "Y").to_euler()
    out_dir = os.path.join(ROOT, "Assets", "SnowRush", "Resources", "UI", "Riders")
    os.makedirs(out_dir, exist_ok=True)
    tex = body_texture_node()
    for outfit_id in ["kaki"] + list(OUTFITS):
        show_outfit(outfit_id, accessories, tex)
        sc.render.filepath = os.path.join(out_dir, f"rider_{outfit_id}.png")
        bpy.ops.render.render(write_still=True)
        print("vignette :", sc.render.filepath)


if __name__ == "__main__":
    main()
