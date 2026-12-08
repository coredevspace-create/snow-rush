"""Aperçu de nuit du rider (docs/images/RiderNight_Preview.png) : imite l'éclairage du jeu (URP) dans Cycles pour comparer le rider sans et avec les aides de nuit.
À gauche sans les aides de nuit, à droite avec (RiderLighting : lumière qui suit le rider, contour, bandes
réfléchissantes, lampe frontale) ; en haut vue de jeu (de dos), en bas vue des menus (de trois quarts).
Usage (Python de Blender, module bpy, avec numpy et Pillow) : python Tools/ArtGen/render_night_preview.py
Conversions : directionnelle Unity I -> soleil Blender pi*I ; ponctuelle Unity I -> puissance 4*pi^2*I W ;
ambiance Unity (linéaire) -> couleur du monde ; lueur additive -> émission."""
import bpy, sys, os, math
import numpy as np
from mathutils import Vector
ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "_night_preview")
bpy.ops.wm.open_mainfile(filepath=ROOT + "/Tools/ArtGen/RiderSource/SnowRushRider_v2.blend")
sc = bpy.context.scene
sc.render.engine = "CYCLES"; sc.cycles.device = "CPU"; sc.cycles.samples = 48
try: sc.cycles.use_denoising = True
except Exception: pass
sc.render.resolution_x, sc.render.resolution_y = 560, 400
sc.view_settings.view_transform = "AgX"; sc.view_settings.exposure = 0.35

def lin(c): c=np.array(c,float); return tuple(np.where(c<=0.04045,c/12.92,((c+0.055)/1.055)**2.4))
rider = bpy.data.objects["RiderMesh"]
mat = rider.active_material
nt = mat.node_tree
tex = next(n for n in nt.nodes if n.type=="TEX_IMAGE" and n.image and "albedo" in n.image.name.lower())
tex.image = bpy.data.images.load(ROOT + "/Assets/SnowRush/Resources/Riders/rider_kaki_albedo.jpg")
out = next(n for n in nt.nodes if n.type=="OUTPUT_MATERIAL")
bsdf_link = out.inputs["Surface"].links[0]; bsdf_socket = bsdf_link.from_socket
# Lueur (contour + bandes) en émission additive.
mask = nt.nodes.new("ShaderNodeTexImage"); mask.image = bpy.data.images.load(ROOT + "/Assets/SnowRush/Resources/Riders/rider_reflective_mask.png")
mask.image.colorspace_settings.name = "Non-Color"
uvn = next((n for n in nt.nodes if n.type=="UVMAP"), None)
if uvn: nt.links.new(uvn.outputs[0], mask.inputs[0])
lw = nt.nodes.new("ShaderNodeLayerWeight"); lw.inputs["Blend"].default_value = 0.5
def math_node(op, a=None, b=None):
    m = nt.nodes.new("ShaderNodeMath"); m.operation = op
    if a is not None:
        if isinstance(a,(int,float)): m.inputs[0].default_value=a
        else: nt.links.new(a, m.inputs[0])
    if b is not None:
        if isinstance(b,(int,float)): m.inputs[1].default_value=b
        else: nt.links.new(b, m.inputs[1])
    return m.outputs[0]
facing_grazing = lw.outputs["Facing"]               # 0 de face, 1 au bord
rim = math_node("POWER", facing_grazing, 3.0)
facing = math_node("SUBTRACT", 1.0, facing_grazing)
strip = math_node("MULTIPLY", mask.outputs["Color"], math_node("ADD", 0.4, math_node("MULTIPLY", facing, 0.6)))
glow_k = nt.nodes.new("ShaderNodeValue"); glow_k.outputs[0].default_value = 0.0
rimc = lin((0.42,0.68,1.0)); stripc = lin((0.92,0.96,1.0))
def rgb_scale(scalar_socket, color, k):
    mix = nt.nodes.new("ShaderNodeVectorMath"); mix.operation = "SCALE"
    mix.inputs[0].default_value = tuple(c*k for c in color)
    nt.links.new(scalar_socket, mix.inputs["Scale"]); return mix.outputs[0]
addv = nt.nodes.new("ShaderNodeVectorMath"); addv.operation = "ADD"
nt.links.new(rgb_scale(rim, rimc, 1.0), addv.inputs[0]); nt.links.new(rgb_scale(strip, stripc, 2.0), addv.inputs[1])
gate = nt.nodes.new("ShaderNodeVectorMath"); gate.operation = "SCALE"
nt.links.new(addv.outputs[0], gate.inputs[0]); nt.links.new(glow_k.outputs[0], gate.inputs["Scale"])
em = nt.nodes.new("ShaderNodeEmission"); nt.links.new(gate.outputs[0], em.inputs["Color"]); em.inputs["Strength"].default_value = 1.0
add = nt.nodes.new("ShaderNodeAddShader"); nt.links.new(bsdf_socket, add.inputs[0]); nt.links.new(em.outputs[0], add.inputs[1])
nt.links.new(add.outputs[0], out.inputs["Surface"])

for o in list(bpy.data.objects):
    if o.type in ("LIGHT","CAMERA"): bpy.data.objects.remove(o)
world = bpy.data.worlds.new("nuit"); sc.world = world; world.use_nodes = True
world.node_tree.nodes["Background"].inputs[0].default_value = (0.012, 0.019, 0.052, 1)
# Neige.
bpy.ops.mesh.primitive_plane_add(size=400, location=(0, -150, 0)); ground = bpy.context.object
gm = bpy.data.materials.new("neige"); gm.use_nodes = True
gm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = lin((0.93,0.95,0.99)) + (1,)
gm.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.6
ground.data.materials.append(gm)
rider_col = bpy.data.collections.new("rider_only"); sc.collection.children.link(rider_col)
ground_col = bpy.data.collections.new("ground_only"); sc.collection.children.link(ground_col)
# Le rider est lié à la collection « rider_only » par référence (light linking : récepteurs).
rider_col.objects.link(rider); ground_col.objects.link(ground)
def light(name, kind, loc, energy, color, direction=None, receivers=None, size=None):
    L = bpy.data.lights.new(name, kind); L.energy = energy; L.color = color
    if kind == "SPOT": L.spot_size = math.radians(size or 60); L.spot_blend = 0.5
    o = bpy.data.objects.new(name, L); sc.collection.objects.link(o); o.location = loc
    if direction is not None: o.rotation_euler = Vector(direction).to_track_quat("-Z", "Y").to_euler()
    if receivers is not None: o.light_linking.receiver_collection = receivers
    return o
# Lune : Euler(30, 70) Unity -> direction Blender (-0.814, -0.296, -0.5).
light("lune", "SUN", (0,0,10), math.pi*0.4, lin((0.55,0.66,1.0)), (-0.814,-0.296,-0.5))
# Projecteurs : flaques sur la neige seulement (dans le jeu, ils n'éclairent que la neige).
for y in (-8, -30, -55):
    light("projo", "SPOT", (4.5, y, 12), 8000, lin((1.0,0.88,0.7)), (-0.25,0,-1), ground_col, 80)
cam_d = bpy.data.cameras.new("cam"); cam_d.sensor_fit = "VERTICAL"; cam_d.angle = math.radians(60)
cam = bpy.data.objects.new("cam", cam_d); sc.collection.objects.link(cam); sc.camera = cam

def render(name, cam_loc, aids, key_toward):
    cam.location = Vector(cam_loc); target = Vector((0, 0, 1.0))
    cam.rotation_euler = (target - cam.location).to_track_quat("-Z", "Y").to_euler()
    for o in [o for o in bpy.data.objects if o.name.startswith(("key","lampe"))]: bpy.data.objects.remove(o)
    glow_k.outputs[0].default_value = 1.0 if aids else 0.0
    if aids:
        chest = Vector((0, 0, 1.25))
        to_cam = Vector((cam_loc[0], cam_loc[1], 0)).normalized()
        side = Vector((0,0,1)).cross(to_cam)
        key_pos = chest + to_cam*1.8 + Vector((0,0,0.9)) - side*0.5
        light("key", "POINT", key_pos, 39.48*5, lin((0.86,0.9,1.0)), None, rider_col)
        # Lampe frontale : faisceau vers l'avant (-y), 12° vers le bas, sur la neige seulement.
        light("lampe", "SPOT", (0, -0.17, 1.715), 39.48*28, lin((1.0,0.95,0.86)), (0, -math.cos(math.radians(12)), -math.sin(math.radians(12))), ground_col, 64)
    sc.render.filepath = os.path.join(OUT, name + ".png")
    bpy.ops.render.render(write_still=True)

os.makedirs(OUT, exist_ok=True)
names = ["jeu_avant", "jeu_apres", "menu_avant", "menu_apres"]
render(names[0], (0.6, 3.4, 1.7), False, None)
render(names[1], (0.6, 3.4, 1.7), True, None)
render(names[2], (-2.6, -0.9, 1.3), False, None)
render(names[3], (-2.6, -0.9, 1.3), True, None)
from PIL import Image
tiles = [Image.open(os.path.join(OUT, n + ".png")).convert("RGB") for n in names]
w, h = tiles[0].size
sheet = Image.new("RGB", (w * 2, h * 2))
for i, t in enumerate(tiles):
    sheet.paste(t, ((i % 2) * w, (i // 2) * h))
    os.remove(os.path.join(OUT, names[i] + ".png"))
os.rmdir(OUT)
path = os.path.join(ROOT, "docs", "images", "RiderNight_Preview.png")
sheet.save(path, optimize=True)
print("aperçu :", path)
