"""
Génère le rider de SNOW RUSH (style semi-réaliste stylisé) avec Blender, sans intervention manuelle :
corps en tenue de snowboard (veste, pantalon), cache-cou, casque, masque, gants, boots, sac à dos,
squelette humanoïde (noms compatibles avec le mapping automatique "Humanoid" de Unity) et poids de skinning.

Utilisation (Blender 4.x, en ligne de commande ou via le module Python "bpy") :
    blender --background --python Tools/ArtGen/generate_rider.py -- <dossier_sortie>
    python generate_rider.py <dossier_sortie>          # si le module bpy est installé

Sorties : SnowRushRider.fbx (pour Unity) et SnowRushRider.blend (à ouvrir/retoucher dans Blender).

Repères Blender : Z vers le haut, le personnage regarde vers -Y, son côté gauche est en +X. Pose en T.
Le visage est entièrement couvert (casque + masque + cache-cou) : crédible sans modéliser de visage.
Les matériaux portent des noms stables (Rider_Jacket, Rider_Pants…) : Unity les remplace par ses propres
matériaux URP, base de la personnalisation des tenues (Phase 3).
"""
import math
import os
import sys

import bpy  # avant bmesh (module bpy hors Blender)
import bmesh
from mathutils import Vector

# --------------------------------------------------------------------------- Paramètres

OUT_DIR = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else (sys.argv[1] if len(sys.argv) > 1 else ".")

# Couleurs de prévisualisation (Unity applique ses propres matériaux par nom).
MATERIALS = {
    "Rider_Jacket": (0.92, 0.93, 0.95, 0.25),
    "Rider_JacketAccent": (0.05, 0.55, 0.62, 0.3),
    "Rider_Pants": (0.10, 0.11, 0.13, 0.2),
    "Rider_Gaiter": (0.06, 0.06, 0.07, 0.15),
    "Rider_Helmet": (0.04, 0.04, 0.05, 0.75),
    "Rider_Lens": (0.35, 0.22, 0.85, 0.95),
    "Rider_Strap": (0.05, 0.55, 0.62, 0.3),
    "Rider_Gloves": (0.07, 0.07, 0.08, 0.3),
    "Rider_Boots": (0.12, 0.12, 0.14, 0.35),
    "Rider_Backpack": (0.08, 0.09, 0.11, 0.3),
}

# Squelette (positions en mètres). (nom, parent, tête, queue)
L, R = 1.0, -1.0
def side(s, x, y, z):
    return (s * x, y, z)

BONES = [
    ("Hips", None, (0, 0, 0.97), (0, 0, 1.08)),
    ("Spine", "Hips", (0, 0, 1.08), (0, 0, 1.20)),
    ("Spine1", "Spine", (0, 0, 1.20), (0, 0, 1.32)),
    ("Spine2", "Spine1", (0, 0, 1.32), (0, 0, 1.45)),
    ("Neck", "Spine2", (0, 0, 1.47), (0, 0, 1.57)),
    ("Head", "Neck", (0, 0, 1.57), (0, 0, 1.82)),
]
for s, n in ((L, "Left"), (R, "Right")):
    BONES += [
        (f"{n}Shoulder", "Spine2", side(s, 0.04, 0, 1.43), side(s, 0.16, 0, 1.44)),
        (f"{n}Arm", f"{n}Shoulder", side(s, 0.16, 0, 1.44), side(s, 0.44, 0, 1.44)),
        (f"{n}ForeArm", f"{n}Arm", side(s, 0.44, 0, 1.44), side(s, 0.70, 0, 1.44)),
        (f"{n}Hand", f"{n}ForeArm", side(s, 0.70, 0, 1.44), side(s, 0.83, 0, 1.44)),
        (f"{n}UpLeg", "Hips", side(s, 0.10, 0, 0.93), side(s, 0.10, -0.01, 0.51)),
        (f"{n}Leg", f"{n}UpLeg", side(s, 0.10, -0.01, 0.51), side(s, 0.10, 0.01, 0.10)),
        (f"{n}Foot", f"{n}Leg", side(s, 0.10, 0.01, 0.10), side(s, 0.10, -0.12, 0.035)),
        (f"{n}ToeBase", f"{n}Foot", side(s, 0.10, -0.12, 0.035), side(s, 0.10, -0.22, 0.035)),
    ]
BONE_SEG = {b[0]: (Vector(b[2]), Vector(b[3])) for b in BONES}


# --------------------------------------------------------------------------- Outils

def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def material(name):
    mat = bpy.data.materials.get(name)
    if mat is None:
        r, g, b, smooth = MATERIALS[name]
        mat = bpy.data.materials.new(name)
        mat.use_nodes = True
        bsdf = mat.node_tree.nodes.get("Principled BSDF")
        bsdf.inputs["Base Color"].default_value = (r, g, b, 1)
        bsdf.inputs["Roughness"].default_value = 1 - smooth
        mat.diffuse_color = (r, g, b, 1)
    return mat


def activate(obj):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj


def apply_modifiers(obj):
    activate(obj)
    for m in list(obj.modifiers):
        bpy.ops.object.modifier_apply(modifier=m.name)


def new_object(name, mesh):
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    return obj


def set_material(obj, mat_name):
    obj.data.materials.clear()
    obj.data.materials.append(material(mat_name))


def rounded_box(name, center, size, mat_name, bevel=0.3, subdiv=2):
    """Boîte arrondie (bevel + subdivision) : gants, boots, sac."""
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co = Vector((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2]))
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = new_object(name, mesh)
    obj.location = center
    bev = obj.modifiers.new("Bevel", "BEVEL")
    bev.width = min(size) * bevel
    bev.segments = 2
    sub = obj.modifiers.new("Subsurf", "SUBSURF")
    sub.levels = subdiv
    apply_modifiers(obj)
    set_material(obj, mat_name)
    return obj


def ellipsoid(name, center, radii, mat_name, segments=24, rings=14):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=segments, v_segments=rings, radius=1.0)
    for v in bm.verts:
        v.co = Vector((v.co.x * radii[0], v.co.y * radii[1], v.co.z * radii[2]))
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = new_object(name, mesh)
    obj.location = center
    set_material(obj, mat_name)
    return obj


def torus(name, center, major, minor, mat_name, scale=(1, 1, 1)):
    bm = bmesh.new()
    seg, ring = 32, 10
    verts = []
    for i in range(seg):
        a = i / seg * 2 * math.pi
        row = []
        for j in range(ring):
            b = j / ring * 2 * math.pi
            r = major + minor * math.cos(b)
            row.append(bm.verts.new((r * math.cos(a) * scale[0], r * math.sin(a) * scale[1], minor * math.sin(b) * scale[2])))
        verts.append(row)
    for i in range(seg):
        for j in range(ring):
            a, b = verts[i][j], verts[(i + 1) % seg][j]
            c, d = verts[(i + 1) % seg][(j + 1) % ring], verts[i][(j + 1) % ring]
            bm.faces.new((a, b, c, d))
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = new_object(name, mesh)
    obj.location = center
    set_material(obj, mat_name)
    return obj


# --------------------------------------------------------------------------- Corps (veste + pantalon)

def build_skin(name, nodes, edges, root, mat_name, subdiv=1):
    """Volume continu par modificateur Skin : un graphe de points avec un rayon (x, y) chacun, puis lissé."""
    names = list(nodes)
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata([nodes[k][0] for k in names], [(names.index(a), names.index(b)) for a, b in edges], [])
    obj = new_object(name, mesh)
    skin = obj.modifiers.new("Skin", "SKIN")
    skin.branch_smoothing = 0.6
    skin.use_smooth_shade = True
    for i, k in enumerate(names):
        sv = mesh.skin_vertices[0].data[i]
        sv.radius = nodes[k][1]
        sv.use_root = k == root
    sub = obj.modifiers.new("Subsurf", "SUBSURF")
    sub.levels = subdiv
    apply_modifiers(obj)
    set_material(obj, mat_name)
    return obj


def build_body():
    """Veste (buste + manches) et pantalon (bassin + jambes) : deux volumes, la veste recouvre le haut du pantalon."""
    jacket = {
        "hem": ((0, 0, 0.86), (0.2, 0.155)),
        "waist": ((0, 0, 1.08), (0.175, 0.135)),
        "chest": ((0, 0, 1.27), (0.195, 0.145)),
        "upper": ((0, 0, 1.39), (0.2, 0.135)),
        "neck": ((0, 0, 1.50), (0.075, 0.075)),
    }
    jedges = [("hem", "waist"), ("waist", "chest"), ("chest", "upper"), ("upper", "neck")]
    pants = {"pelvis": ((0, 0, 0.98), (0.14, 0.11))}
    pedges = []
    for s, n in ((L, "l"), (R, "r")):
        jacket[f"sh_{n}"] = (side(s, 0.17, 0, 1.42), (0.095, 0.095))
        jacket[f"el_{n}"] = (side(s, 0.44, 0, 1.44), (0.08, 0.08))
        jacket[f"wr_{n}"] = (side(s, 0.67, 0, 1.44), (0.07, 0.07))
        jedges += [("upper", f"sh_{n}"), (f"sh_{n}", f"el_{n}"), (f"el_{n}", f"wr_{n}")]
        pants[f"hip_{n}"] = (side(s, 0.095, 0, 0.84), (0.11, 0.11))
        pants[f"kn_{n}"] = (side(s, 0.10, -0.01, 0.51), (0.1, 0.1))
        pants[f"an_{n}"] = (side(s, 0.10, 0.0, 0.17), (0.092, 0.092))
        pedges += [("pelvis", f"hip_{n}"), (f"hip_{n}", f"kn_{n}"), (f"kn_{n}", f"an_{n}")]
    j = build_skin("Jacket", jacket, jedges, "waist", "Rider_Jacket", subdiv=2)
    p = build_skin("Pants", pants, pedges, "pelvis", "Rider_Pants", subdiv=2)
    return j, p


def build_accessories():
    parts = []
    # Tête : cache-cou + bas du visage, casque, masque, sangle.
    parts.append(("Neck", ellipsoid("Gaiter", (0, -0.005, 1.585), (0.085, 0.095, 0.11), "Rider_Gaiter")))
    parts.append(("Head", ellipsoid("Face", (0, -0.01, 1.655), (0.105, 0.115, 0.115), "Rider_Gaiter")))
    parts.append(("Head", ellipsoid("Helmet", (0, 0.01, 1.715), (0.135, 0.152, 0.125), "Rider_Helmet", 28, 16)))
    parts.append(("Head", ellipsoid("Visor", (0, -0.13, 1.775), (0.07, 0.03, 0.012), "Rider_Helmet")))
    goggles = rounded_box("Goggles", (0, -0.115, 1.675), (0.2, 0.05, 0.075), "Rider_Lens", bevel=0.35)
    # Masque courbé autour du visage.
    for v in goggles.data.vertices:
        v.co.y += (v.co.x / 0.1) ** 2 * 0.035
    parts.append(("Head", goggles))
    parts.append(("Head", torus("Strap", (0, 0.012, 1.675), 0.128, 0.012, "Rider_Strap", scale=(1.05, 1.18, 1.4))))
    parts.append(("Spine2", torus("Collar", (0, 0, 1.49), 0.085, 0.03, "Rider_Jacket", scale=(1, 1.05, 1))))
    # Mains (gants épais) et pieds (boots), un peu surdimensionnés : lisibles sur mobile.
    for s, n in ((L, "Left"), (R, "Right")):
        parts.append((f"{n}Hand", rounded_box(f"Glove{n}", side(s, 0.765, -0.005, 1.44), (0.15, 0.1, 0.115), "Rider_Gloves")))
        parts.append((f"{n}Hand", rounded_box(f"Thumb{n}", side(s, 0.735, -0.06, 1.445), (0.06, 0.05, 0.045), "Rider_Gloves")))
        parts.append((f"{n}ForeArm", torus(f"Cuff{n}", side(s, 0.67, 0, 1.44), 0.062, 0.02, "Rider_JacketAccent", scale=(1, 1, 1))))
        cuff = parts[-1][1]
        cuff.rotation_euler = (0, math.radians(90), 0)
        parts.append((f"{n}Foot", rounded_box(f"Boot{n}", side(s, 0.10, -0.045, 0.075), (0.135, 0.32, 0.15), "Rider_Boots", bevel=0.35)))
        parts.append((f"{n}Leg", rounded_box(f"BootShaft{n}", side(s, 0.10, 0.0, 0.19), (0.15, 0.17, 0.2), "Rider_Boots", bevel=0.4)))
    parts.append(("Spine1", rounded_box("Backpack", (0, 0.2, 1.24), (0.27, 0.12, 0.36), "Rider_Backpack", bevel=0.35)))
    # Bande d'accent sur la poitrine (couleur personnalisable).
    parts.append(("Spine1", torus("ChestBand", (0, 0.0, 1.31), 0.15, 0.016, "Rider_JacketAccent", scale=(1.27, 0.96, 1.0))))
    for _, obj in parts:
        activate(obj)
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    return parts


# --------------------------------------------------------------------------- Squelette et poids

def build_armature():
    arm_data = bpy.data.armatures.new("RiderArmature")
    arm = new_object("SnowRushRider", arm_data)
    activate(arm)
    bpy.ops.object.mode_set(mode="EDIT")
    for name, parent, head, tail in BONES:
        b = arm_data.edit_bones.new(name)
        b.head, b.tail = head, tail
        if parent:
            b.parent = arm_data.edit_bones[parent]
            b.use_connect = False
    bpy.ops.object.mode_set(mode="OBJECT")
    return arm


def seg_dist(p, a, b):
    ab = b - a
    t = max(0.0, min(1.0, (p - a).dot(ab) / max(ab.length_squared, 1e-9)))
    return (p - (a + ab * t)).length


def candidates(part, p):
    """Os pouvant influencer un point, selon la pièce et la zone (un bras ne tire jamais sur une jambe)."""
    sname = "Left" if p.x > 0 else "Right"
    if part == "Jacket":
        if abs(p.x) > 0.21 and p.z > 1.25:
            return ["Spine2", f"{sname}Shoulder", f"{sname}Arm", f"{sname}ForeArm", f"{sname}Hand"]
        return ["Hips", "Spine", "Spine1", "Spine2", "Neck", "LeftShoulder", "RightShoulder"]
    # Pantalon
    if p.z > 0.95 or abs(p.x) < 0.035:
        return ["Hips", "LeftUpLeg", "RightUpLeg"]
    return ["Hips", f"{sname}UpLeg", f"{sname}Leg", f"{sname}Foot"]


def weight_skin(obj, part):
    groups = {name: obj.vertex_groups.new(name=name) for name, *_ in BONES}
    for v in obj.data.vertices:
        p = v.co
        ws = []
        for name in candidates(part, p):
            a, b = BONE_SEG[name]
            d = seg_dist(p, a, b)
            w = 1.0 / (d ** 3 + 1e-6)
            # Haut du pantalon : le bassin domine (évite qu'une fesse suive la cuisse et forme une pointe).
            if part == "Pants" and name == "Hips":
                w *= 1.0 + 6.0 * max(0.0, min(1.0, (p.z - 0.72) / 0.2))
            ws.append((w, name))
        ws.sort(reverse=True)
        ws = ws[:3]
        total = sum(w for w, _ in ws)
        for w, name in ws:
            if w / total > 0.02:
                groups[name].add([v.index], w / total, "REPLACE")


def rigid_weight(obj, bone):
    g = obj.vertex_groups.new(name=bone)
    g.add([v.index for v in obj.data.vertices], 1.0, "REPLACE")


# --------------------------------------------------------------------------- Assemblage

def main():
    reset_scene()
    body, pants = build_body()
    weight_skin(body, "Jacket")
    weight_skin(pants, "Pants")
    parts = build_accessories() + [(None, pants)]
    for bone, obj in parts:
        if bone is not None:
            rigid_weight(obj, bone)

    # Un seul mesh (un seul SkinnedMeshRenderer dans Unity).
    activate(body)
    for _, obj in parts:
        obj.select_set(True)
    bpy.ops.object.join()
    body.name = "RiderMesh"
    body.data.name = "RiderMesh"
    for poly in body.data.polygons:
        poly.use_smooth = True
    activate(body)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.02)
    bpy.ops.object.mode_set(mode="OBJECT")

    arm = build_armature()
    body.parent = arm
    mod = body.modifiers.new("Armature", "ARMATURE")
    mod.object = arm

    os.makedirs(OUT_DIR, exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(os.path.join(OUT_DIR, "SnowRushRider.blend")))
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(OUT_DIR, "SnowRushRider.fbx"),
        object_types={"ARMATURE", "MESH"},
        use_mesh_modifiers=False,
        add_leaf_bones=False,
        use_armature_deform_only=True,
        bake_anim=False,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        mesh_smooth_type="FACE",
        primary_bone_axis="Y",
        secondary_bone_axis="X",
    )
    print("Rider exporté :", os.path.abspath(OUT_DIR), "-", len(body.data.vertices), "sommets,",
          len(body.data.polygons), "faces")


main()
