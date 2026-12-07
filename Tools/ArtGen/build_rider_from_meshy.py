"""
Construit le rider de SNOW RUSH à partir d'un modèle 3D généré par Meshy (licence CC BY 4.0, sans texture ni
squelette) et de l'image de référence du personnage (vue de face, fond blanc) :
couleurs projetées depuis l'image, squelette humanoïde, poids de skinning, export FBX pour Unity.

Utilisation (Python 3.11 avec : pip install bpy==4.2.0 scipy pillow xatlas) :
    python Tools/ArtGen/build_rider_from_meshy.py <modele.obj> <reference.webp|png> <dossier_sortie>
ou (Blender 4.2 dont le Python a scipy, pillow et xatlas) :
    blender --background --python Tools/ArtGen/build_rider_from_meshy.py -- <modele.obj> <reference> <dossier_sortie>

Sorties (dossier de sortie) : SnowRushRider_v2.fbx, SnowRushRider_v2_Albedo.jpg (couleurs),
SnowRushRider_v2_MetalSmooth.png (R = métal, A = lissage, linéaire), SnowRushRider_v2_Preview.png.
Source Blender : Tools/ArtGen/RiderSource/SnowRushRider_v2.blend (hors de Assets : Unity n'essaie pas de
l'importer quand Blender est installé ; ses textures pointent vers le dossier de sortie).

Étapes :
 1. Mesh : sommets soudés, taille 1,78 m, pieds au sol, face vers -Y (convention Blender, gauche en +X).
 2. UV : xatlas, calculé sur une copie lissée du mesh (la surface Meshy est très plissée : moins de morceaux).
 3. Bake Cycles, dans l'espace UV : position, et orientation "à grande échelle" (normales du mesh lissé) qui
    décide face / flanc / dos sans scintiller d'un pli à l'autre.
 4. Recalage : silhouette de face du mesh sur la silhouette de l'image (ajustement affine, puis champ de
    déformation "demons") pour que chaque couleur tombe au bon endroit.
 5. Couleurs : face = image ; dos = image simplifiée (zip, cordons et patte centrale retirés, arrière du casque,
    sangle du masque, capuche) ; flancs = couleurs moyennes juste à l'intérieur du contour.
    Lissage : verres du masque brillants, casque satiné, cagoule mate, tissu peu brillant.
 6. Squelette aux noms Mixamo (reconnus par le mapping "Humanoid" de Unity) ; poids "bone heat" de Blender
    puis règles : gants rigides sur la main, bottes sur le pied, une jambe/un bras ne tire jamais l'autre côté,
    la veste suit peu les cuisses ; 4 influences maximum par sommet.

Les repères de l'image (REF) sont calibrés sur l'image de référence 1024 x 1536 du dépôt
(Tools/ArtGen/RiderSource/) ; les articulations (JOINTS) sur le modèle de 1,78 m.
"""
import math
import os
import sys
import time

import bpy  # avant bmesh (module bpy hors Blender)
import bmesh
import numpy as np
import xatlas
from mathutils import Matrix, Vector
from PIL import Image, ImageDraw, ImageFilter
from scipy import ndimage as ndi
from scipy import sparse
from scipy.sparse.csgraph import connected_components

NAME = "SnowRushRider_v2"
HEIGHT = 1.78
TEX = 2048

# Repères de l'image de référence (pixels, ligne 0 en haut).
REF = dict(
    center_col=513,
    helmet_shell_rows=(60, 158),     # coque du casque sous les aérations (le dessus garde l'image)
    chin_row=214,                    # bas de la cagoule
    head_half_width=112,
    strap_rows=(92, 126),            # sangle du masque vue de dos
    lens_rows=(72, 150),
    hood=(238, 118.0, 78.0, 168),    # capuche vue de dos : ligne du centre, demi-axes (col, ligne), ligne haute
    placket=((300, 548), (548, 772), 36),   # patte de boutonnage : empiècement kaki puis bas de veste noir
    chest_zip=((352, 520), (548, 578)),
    drawstrings=((215, 340), ((452, 474), (552, 574))),
    boots_row=1362, sole_row=1440,
    sample_helmet=(30, 60, 470, 560), sample_olive=(250, 270, 475, 500), sample_black=(600, 700, 420, 470),
)


def cli_args():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
    if len(argv) < 3:
        raise SystemExit(__doc__)
    return [os.path.abspath(a) for a in argv[:3]]


# --------------------------------------------------------------------------- Outils numpy

def smoothing_operator(n, tris):
    e = np.concatenate([tris[:, [0, 1]], tris[:, [1, 2]], tris[:, [2, 0]]])
    e = np.concatenate([e, e[:, ::-1]])
    a = sparse.coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), shape=(n, n)).tocsr()
    a.data[:] = 1.0
    return sparse.diags(1.0 / np.maximum(np.asarray(a.sum(1)).ravel(), 1)) @ a


def taubin(co, tris, iters, lam=0.5, mu=-0.53):
    w = smoothing_operator(len(co), tris)
    p = co.astype(np.float64).copy()
    for _ in range(iters):
        p = p + lam * (w @ p - p)
        p = p + mu * (w @ p - p)
    return p


def vertex_normals(co, tris):
    fn = np.cross(co[tris[:, 1]] - co[tris[:, 0]], co[tris[:, 2]] - co[tris[:, 0]])
    vn = np.zeros_like(co, dtype=np.float64)
    for k in range(3):
        np.add.at(vn, tris[:, k], fn)
    return vn / np.maximum(np.linalg.norm(vn, axis=1, keepdims=True), 1e-12)


def smoothstep(x, e0, e1):
    t = np.clip((x - e0) / (e1 - e0), 0, 1)
    return t * t * (3 - 2 * t)


def mesh_arrays(me):
    co = np.empty(len(me.vertices) * 3, np.float32)
    me.vertices.foreach_get("co", co)
    tris = np.empty(len(me.polygons) * 3, np.int32)
    me.polygons.foreach_get("vertices", tris)
    return co.reshape(-1, 3), tris.reshape(-1, 3)


# --------------------------------------------------------------------------- 1. Mesh

def import_mesh(obj_path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.wm.obj_import(filepath=obj_path, forward_axis="NEGATIVE_Z", up_axis="Y")
    obj = bpy.context.selected_objects[0]
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    me = obj.data
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)  # l'OBJ (converti d'un GLB) a ses sommets dédoublés
    bm.to_mesh(me)
    bm.free()
    if any(len(p.vertices) != 3 for p in me.polygons):
        bpy.ops.object.mode_set(mode="EDIT")
        bpy.ops.mesh.select_all(action="SELECT")
        bpy.ops.mesh.quads_convert_to_tris()
        bpy.ops.object.mode_set(mode="OBJECT")

    co, tris = mesh_arrays(me)
    co *= HEIGHT / (co[:, 2].max() - co[:, 2].min())
    co[:, 2] -= co[:, 2].min()
    co[:, 0] -= 0.5 * (co[:, 0].min() + co[:, 0].max())
    torso = (co[:, 2] > 0.55 * HEIGHT) & (co[:, 2] < 0.7 * HEIGHT)
    co[:, 1] -= co[torso, 1].mean()
    feet = co[:, 2] < 0.05 * HEIGHT
    if abs(co[feet, 1].min()) < abs(co[feet, 1].max()):
        raise SystemExit("Orientation inattendue : les pointes des bottes devraient être vers -Y (personnage glTF tourné vers +Z).")
    me.vertices.foreach_set("co", co.ravel())
    me.polygons.foreach_set("use_smooth", np.ones(len(me.polygons), bool))
    me.update()
    obj.name = me.name = "RiderMesh"
    print(f"[1] mesh : {len(co)} sommets, {len(tris)} triangles, {HEIGHT} m")
    return obj, co, tris


# --------------------------------------------------------------------------- 2-3. UV et bakes

def unwrap(me, co, tris):
    atlas = xatlas.Atlas()
    atlas.add_mesh(taubin(co, tris, 30).astype(np.float32), tris.astype(np.uint32))
    copt = xatlas.ChartOptions()
    copt.max_iterations = 2
    popt = xatlas.PackOptions()
    popt.resolution = TEX
    popt.padding = 12
    popt.bilinear = True
    atlas.generate(copt, popt)
    vmap, idx, uv = atlas[0]
    if not (vmap[idx] == tris).all():
        raise SystemExit("xatlas a réordonné les triangles : UV inutilisables.")
    layer = me.uv_layers.new(name="UVMap")
    layer.data.foreach_set("uv", uv[idx].reshape(-1).astype(np.float32))
    print(f"[2] UV : {atlas.chart_count} îlots, occupation {atlas.utilization:.0%}")


def bake_maps(obj, co, tris):
    me = obj.data
    sn = vertex_normals(taubin(co, tris, 80), tris)
    attr = me.color_attributes.new(name="snrm", type="FLOAT_COLOR", domain="POINT")
    attr.data.foreach_set("color", np.concatenate([sn * 0.5 + 0.5, np.ones((len(sn), 1))], 1).astype(np.float32).ravel())

    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    sc.cycles.device = "CPU"
    sc.cycles.samples = 1
    sc.render.bake.margin = 32
    sc.render.bake.margin_type = "EXTEND"
    sc.render.bake.use_clear = True
    bbmin = co.min(0) - 0.01
    size = co.max(0) + 0.01 - bbmin

    def bake(kind):
        img = bpy.data.images.new("bake_" + kind, TEX, TEX, alpha=True, float_buffer=True)
        mat = bpy.data.materials.new("bake_" + kind)
        mat.use_nodes = True
        nt = mat.node_tree
        nt.nodes.clear()
        remap = nt.nodes.new("ShaderNodeVectorMath")
        remap.operation = "MULTIPLY_ADD"
        if kind == "pos":
            nt.links.new(nt.nodes.new("ShaderNodeNewGeometry").outputs["Position"], remap.inputs[0])
            remap.inputs[1].default_value = tuple(1.0 / size)
            remap.inputs[2].default_value = tuple(-bbmin / size)
        else:
            src = nt.nodes.new("ShaderNodeAttribute")
            src.attribute_name = "snrm"
            nt.links.new(src.outputs["Color"], remap.inputs[0])
            remap.inputs[1].default_value = (1, 1, 1)
            remap.inputs[2].default_value = (0, 0, 0)
        emit = nt.nodes.new("ShaderNodeEmission")
        out = nt.nodes.new("ShaderNodeOutputMaterial")
        nt.links.new(remap.outputs[0], emit.inputs["Color"])
        nt.links.new(emit.outputs[0], out.inputs["Surface"])
        tex = nt.nodes.new("ShaderNodeTexImage")
        tex.image = img
        nt.nodes.active = tex
        me.materials.clear()
        me.materials.append(mat)
        bpy.ops.object.select_all(action="DESELECT")
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.bake(type="EMIT")
        px = np.empty(TEX * TEX * 4, np.float32)
        img.pixels.foreach_get(px)
        me.materials.clear()
        bpy.data.materials.remove(mat)
        bpy.data.images.remove(img)
        return px.reshape(TEX, TEX, 4)[..., :3]

    pos = bake("pos")
    nrm = bake("snrm")
    me.color_attributes.remove(me.color_attributes["snrm"])
    covered = pos.sum(-1) > 1e-4  # îlots + marges
    print(f"[3] bakes : {covered.mean():.0%} de la texture couverte (marges comprises)")
    return pos * size + bbmin, nrm * 2 - 1, covered


# --------------------------------------------------------------------------- 4. Recalage sur l'image

def foreground_mask(img):
    near_white = (img.min(-1) > 244 / 255) & (img.max(-1) - img.min(-1) < 8 / 255)
    lab, _ = ndi.label(near_white)
    border = np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))
    fg = ~np.isin(lab, border[border > 0])
    fg = ndi.binary_opening(fg, iterations=1)
    lab, n = ndi.label(fg)
    fg = lab == 1 + int(np.argmax(ndi.sum(fg, lab, range(1, n + 1))))
    return ndi.binary_fill_holes(fg)


def front_silhouette(co, tris, p, shape, scale):
    a, b, c, d = p
    im = Image.new("L", (int(shape[1] * scale), int(shape[0] * scale)), 0)
    dr = ImageDraw.Draw(im)
    u = (a * co[:, 0] + b) * scale
    v = (c - d * co[:, 2]) * scale
    for t in tris:
        dr.polygon([(u[t[0]], v[t[0]]), (u[t[1]], v[t[1]]), (u[t[2]], v[t[2]])], fill=255)
    return np.asarray(im).astype(np.float32) / 255.0


def demons(m, f, iters, sigma, alpha=1.0):
    """Champ u tel que f(x + u(x)) ~ m(x) (recalage non rigide de deux silhouettes floutées)."""
    rr, cc = np.mgrid[0:m.shape[0], 0:m.shape[1]].astype(np.float32)
    ur = np.zeros(m.shape, np.float32)
    uc = np.zeros_like(ur)
    gmr, gmc = np.gradient(m)
    for _ in range(iters):
        fw = ndi.map_coordinates(f, [rr + ur, cc + uc], order=1, mode="nearest")
        gfr, gfc = np.gradient(fw)
        gr, gc = 0.5 * (gfr + gmr), 0.5 * (gfc + gmc)
        diff = fw - m
        den = gr * gr + gc * gc + alpha * alpha * diff * diff
        den = np.where(den > 1e-6, den, np.inf)
        ur -= diff * gr / den
        uc -= diff * gc / den
        ur = ndi.gaussian_filter(ur, sigma)
        uc = ndi.gaussian_filter(uc, sigma)
    return ur, uc


def register(co, tris, fg):
    shape = fg.shape
    rows, cols = np.where(fg)
    r0, r1, c0, c1 = rows.min(), rows.max(), cols.min(), cols.max()
    a = (c1 - c0) / (co[:, 0].max() - co[:, 0].min())
    d = (r1 - r0) / (co[:, 2].max() - co[:, 2].min())
    p = np.array([a, c0 - a * co[:, 0].min(), r1 + d * co[:, 2].min(), d], float)
    half = np.asarray(Image.fromarray(fg.astype(np.uint8) * 255).resize((shape[1] // 2, shape[0] // 2), Image.BILINEAR)) > 127

    def iou(q):
        m = front_silhouette(co, tris, q, shape, 0.5) > 0.5
        return (m & half).sum() / (m | half).sum()

    best = iou(p)
    steps = np.array([a * 0.02, 4.0, 4.0, d * 0.02])
    for _ in range(5):
        improved = True
        while improved:
            improved = False
            for k in range(4):
                for sgn in (-1, 1):
                    q = p.copy()
                    q[k] += sgn * steps[k]
                    v = iou(q)
                    if v > best + 1e-5:
                        best, p, improved = v, q, True
        steps *= 0.5
    m = ndi.gaussian_filter(front_silhouette(co, tris, p, shape, 0.5), 1.5)
    f = ndi.gaussian_filter(half.astype(np.float32), 1.5)
    ur, uc = demons(m, f, 250, 5.0)
    rr, cc = np.mgrid[0:m.shape[0], 0:m.shape[1]].astype(np.float32)
    fw = ndi.map_coordinates(f, [rr + ur, cc + uc], order=1)
    after = ((m > 0.5) & (fw > 0.5)).sum() / ((m > 0.5) | (fw > 0.5)).sum()
    print(f"[4] recalage : IoU affine {best:.3f}, après déformation {after:.3f}")
    zoom = (shape[0] / ur.shape[0], shape[1] / ur.shape[1])
    ur = ndi.zoom(ur, zoom, order=1) * zoom[0]
    uc = ndi.zoom(uc, zoom, order=1) * zoom[1]
    return p, ur, uc


# --------------------------------------------------------------------------- 5. Couleurs

def nc_fill(im, mask, sigmas=(1, 2, 4, 8, 16, 32, 64, 128)):
    """Prolonge les couleurs hors du masque (convolution normalisée, échelle la plus fine qui atteint le pixel)."""
    out = im.copy()
    have = mask.copy()
    m = mask.astype(np.float32)
    for s in sigmas:
        den = ndi.gaussian_filter(m, s)
        num = np.stack([ndi.gaussian_filter(im[..., k] * m, s) for k in range(3)], -1)
        sel = ~have & (den > 1e-3)
        out[sel] = (num / np.maximum(den, 1e-6)[..., None])[sel]
        have |= sel
    return out


def nc_blur(im, mask, sigma):
    m = mask.astype(np.float32)
    den = ndi.gaussian_filter(m, sigma)
    num = np.stack([ndi.gaussian_filter(im[..., k] * m, sigma) for k in range(3)], -1)
    return num / np.maximum(den, 1e-6)[..., None]


def inpaint_cols(im, r0, r1, c0, c1):
    """Remplace des colonnes par l'interpolation des couleurs prises juste à gauche et à droite."""
    left = im[r0:r1, c0 - 6:c0 - 2].mean(1, keepdims=True)
    right = im[r0:r1, c1 + 2:c1 + 6].mean(1, keepdims=True)
    t = np.linspace(0, 1, c1 - c0)[None, :, None]
    im[r0:r1, c0:c1] = left * (1 - t) + right * t


def reference_layers(img, fg):
    h, w = fg.shape
    rows, cols = np.mgrid[0:h, 0:w]
    cx = REF["center_col"]
    core = ndi.binary_erosion(fg, iterations=3)  # évite le liseré blanc antialiasé du contour
    front = nc_fill(img, core)
    side = nc_fill(nc_blur(img, core, 9.0), core)

    def median(r):
        return np.median(img[r[0]:r[1], r[2]:r[3]].reshape(-1, 3), axis=0)

    helmet, olive, black = median(REF["sample_helmet"]) * 0.85, median(REF["sample_olive"]), median(REF["sample_black"])
    back = np.asarray(Image.fromarray((front * 255).astype(np.uint8)).filter(ImageFilter.MedianFilter(21))).astype(np.float32) / 255
    med = back.copy()
    (pr0, pr1), (pr2, pr3), pw = REF["placket"]
    inpaint_cols(back, pr0, pr1, cx - pw, cx + pw)
    inpaint_cols(back, pr2, pr3, cx - pw, cx + pw)
    (zr0, zr1), (zc0, zc1) = REF["chest_zip"]
    inpaint_cols(back, zr0, zr1, zc0, zc1)
    (dr0, dr1), cols_list = REF["drawstrings"]
    for c0, c1 in cols_list:
        inpaint_cols(back, dr0, dr1, c0, c1)
    hr, ax, ay, top = REF["hood"]
    e = ((cols - cx) / ax) ** 2 + ((rows - hr) / ay) ** 2
    hood_w = np.clip((1.0 - e) / 0.15, 0, 1) * np.clip((rows - top) / 10.0, 0, 1)
    ref_g = max(med[..., 1][200:300, cx - 93:cx + 87].mean(), 1e-3)
    shade = 0.92 + 0.16 * (ndi.gaussian_filter(med[..., 1], 5) / ref_g - 1)
    back = back * (1 - hood_w[..., None]) + olive[None, None, :] * shade[..., None] * hood_w[..., None]
    head = (rows < REF["chin_row"]) & (np.abs(cols - cx) < REF["head_half_width"]) & (hood_w < 0.5)
    s0, s1 = REF["helmet_shell_rows"]
    grad = np.clip((rows - s0) / 100.0, 0, 1)[..., None]
    shell = head & (rows >= s0) & (rows < s1)
    back[shell] = (helmet[None, None, :] * (1.0 - 0.25 * grad))[shell]
    back[head & (rows >= s1)] = black * 0.55
    t0, t1 = REF["strap_rows"]
    strap = head & (rows > t0) & (rows < t1)
    back[strap] = (0.15, 0.15, 0.16)
    back[head & ((np.abs(rows - t0 - 1) < 1.5) | (np.abs(rows - t1 + 1) < 1.5))] = (0.32, 0.33, 0.30)
    back = ndi.gaussian_filter(back, (1.0, 1.0, 0))

    sat = img.max(-1) - img.min(-1)
    l0, l1 = REF["lens_rows"]
    lens = ndi.binary_closing((rows > l0) & (rows < l1) & (sat > 0.25) & fg, iterations=3)
    sm_front = np.full((h, w), 0.28, np.float32)
    sm_back = sm_front.copy()
    sm_front[(rows < s1) & (np.abs(cols - cx) < 100)] = 0.55
    sm_back[head & (rows < s1)] = 0.55
    sm_back[strap] = 0.3
    sm_front[(rows >= s1 - 8) & (rows < REF["chin_row"]) & (np.abs(cols - cx) < 60)] = 0.12
    sm_front[lens] = 0.93
    boots = rows > REF["boots_row"]
    sm_front[boots] = sm_back[boots] = 0.38
    sm_front[boots & (rows > REF["sole_row"]) & (img.min(-1) > 0.55)] = 0.2
    return dict(front=front, side=side, back=back, sm_front=sm_front, sm_back=sm_back,
                sm_side=0.5 * (sm_front + sm_back), mt_front=np.where(lens, 0.35, 0.0).astype(np.float32))


def build_textures(pos, nrm, covered, fit, ur, uc, layers, out_dir):
    a, b, c, d = fit
    col = a * pos[..., 0] + b
    row = c - d * pos[..., 2]
    col = col + ndi.map_coordinates(uc, [row, col], order=1, mode="nearest")
    row = row + ndi.map_coordinates(ur, [row, col], order=1, mode="nearest")

    def sample(im):
        if im.ndim == 2:
            return ndi.map_coordinates(im, [row, col], order=1, mode="nearest")
        return np.stack([ndi.map_coordinates(im[..., k], [row, col], order=1, mode="nearest") for k in range(3)], -1)

    f = -nrm[..., 1] / np.maximum(np.linalg.norm(nrm, axis=-1), 1e-6)  # > 0 : surface tournée vers l'avant (-Y)
    wf = smoothstep(f, 0.12, 0.42)
    wb = smoothstep(-f, 0.12, 0.42)
    ws = 1.0 - wf - wb
    alb = wf[..., None] * sample(layers["front"]) + wb[..., None] * sample(layers["back"]) + ws[..., None] * sample(layers["side"])
    smo = wf * sample(layers["sm_front"]) + wb * sample(layers["sm_back"]) + ws * sample(layers["sm_side"])
    met = wf * sample(layers["mt_front"])
    _, (jr, jc) = ndi.distance_transform_edt(~covered, return_indices=True)  # texels hors îlots : couleur voisine
    alb, smo, met = alb[jr, jc], smo[jr, jc], met[jr, jc]

    albedo_path = os.path.join(out_dir, NAME + "_Albedo.jpg")
    Image.fromarray((np.flipud(np.clip(alb, 0, 1)) * 255 + 0.5).astype(np.uint8)).save(albedo_path, quality=92, optimize=True)
    ms = np.zeros(alb.shape[:2] + (4,), np.float32)
    ms[..., 0] = met
    ms[..., 3] = smo
    ms_path = os.path.join(out_dir, NAME + "_MetalSmooth.png")
    Image.fromarray((np.flipud(ms) * 255 + 0.5).astype(np.uint8), "RGBA").resize((512, 512), Image.LANCZOS).save(ms_path, optimize=True)
    print("[5] textures :", os.path.basename(albedo_path), os.path.basename(ms_path))
    return albedo_path, ms_path


# --------------------------------------------------------------------------- 6. Squelette et poids

def joints(co, comp):
    sizes = np.bincount(comp)
    boots = [ci for ci in range(len(sizes)) if sizes[ci] > 100 and co[comp == ci, 2].max() < 0.25]
    if not boots:
        raise SystemExit("Botte isolée introuvable : placer les articulations des pieds à la main (JOINTS).")
    pts = co[comp == boots[0]]
    length = pts[:, 1].max() - pts[:, 1].min()
    bx = abs(0.5 * (pts[:, 0].min() + pts[:, 0].max()))
    toe, heel = pts[:, 1].min(), pts[:, 1].max()
    ankle_y, ball_y = heel - 0.30 * length, toe + 0.27 * length

    j = {
        "Hips": ((0, 0.0, 0.93), (0, 0.0, 1.03), None),
        "Spine": ((0, 0.0, 1.03), (0, 0.005, 1.14), "Hips"),
        "Spine1": ((0, 0.005, 1.14), (0, 0.01, 1.26), "Spine"),
        "Spine2": ((0, 0.01, 1.26), (0, 0.02, 1.42), "Spine1"),
        "Neck": ((0, 0.02, 1.42), (0, 0.01, 1.53), "Spine2"),
        "Head": ((0, 0.01, 1.53), (0, 0.0, 1.76), "Neck"),
    }
    for s, n in ((1, "Left"), (-1, "Right")):
        j.update({
            n + "Shoulder": ((s * 0.035, 0.0, 1.385), (s * 0.19, 0.02, 1.39), "Spine2"),
            n + "Arm": ((s * 0.19, 0.02, 1.39), (s * 0.29, 0.03, 1.18), n + "Shoulder"),
            n + "ForeArm": ((s * 0.29, 0.03, 1.18), (s * 0.395, -0.02, 0.995), n + "Arm"),
            n + "Hand": ((s * 0.395, -0.02, 0.995), (s * 0.425, -0.05, 0.885), n + "ForeArm"),
            n + "UpLeg": ((s * 0.09, 0.0, 0.90), (s * 0.148, -0.01, 0.54), "Hips"),
            n + "Leg": ((s * 0.148, -0.01, 0.54), (s * bx, ankle_y, 0.12), n + "UpLeg"),
            n + "Foot": ((s * bx, ankle_y, 0.12), (s * bx, ball_y, 0.035), n + "Leg"),
            n + "ToeBase": ((s * bx, ball_y, 0.035), (s * bx, toe + 0.02, 0.035), n + "Foot"),
        })
    return j


def build_armature(j):
    data = bpy.data.armatures.new("RiderArmature")
    arm = bpy.data.objects.new("SnowRushRider", data)
    bpy.context.scene.collection.objects.link(arm)
    bpy.ops.object.select_all(action="DESELECT")
    bpy.context.view_layer.objects.active = arm
    arm.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")
    for name, (head, tail, parent) in j.items():  # parents d'abord
        bone = data.edit_bones.new(name)
        bone.head, bone.tail = Vector(head), Vector(tail)
        bone.roll = 0.0
        if parent:
            bone.parent = data.edit_bones[parent]
            bone.use_connect = False
    bpy.ops.object.mode_set(mode="OBJECT")
    return arm


def skin(obj, arm, j, co, comp):
    names = list(j)
    idx = {n: k for k, n in enumerate(names)}
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    arm.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.parent_set(type="ARMATURE_AUTO")  # poids "bone heat"

    me = obj.data
    w = np.zeros((len(co), len(names)), np.float32)
    group_name = {g.index: g.name for g in obj.vertex_groups}
    for v in me.vertices:
        for g in v.groups:
            if group_name[g.group] in idx:
                w[v.index, idx[group_name[g.group]]] = g.weight

    def seg_dist(head, tail):
        a, b = np.asarray(head), np.asarray(tail)
        ab = b - a
        t = np.clip(((co - a) @ ab) / max(ab @ ab, 1e-9), 0, 1)
        return np.linalg.norm(co - (a + t[:, None] * ab), axis=1)

    dist = np.stack([seg_dist(j[n][0], j[n][1]) for n in names], 1)
    missed = np.where(w.sum(1) < 1e-4)[0]
    for i in missed:  # sommets que le "bone heat" n'a pas atteints : deux os les plus proches
        order = np.argsort(dist[i])[:2]
        iw = 1 / (dist[i, order] ** 3 + 1e-6)
        w[i, order] = iw / iw.sum()

    x, z = co[:, 0], co[:, 2]
    sizes = np.bincount(comp)
    for ci in np.where(sizes < 1000)[0]:  # petites pièces détachées : rigides
        m = comp == ci
        c = co[m].mean(0)
        side = "Left" if c[0] > 0 else "Right"
        if c[2] < 0.25:
            bone = side + "Foot"
        elif abs(c[0]) > 0.3 and c[2] < 1.08:
            bone = side + "Hand"      # gants, sangles de poignet
        elif c[2] > 1.5:
            bone = "Head"             # attaches du masque
        else:
            bone = "Spine2"           # cordons de capuche, tirettes
        w[m] = 0
        w[m, idx[bone]] = 1
    for s, n in ((1, "Left"), (-1, "Right")):  # bottes et bas de pantalon, même règle des deux côtés
        m = (z < 0.24) & (np.sign(x) == s)
        leg = smoothstep(z[m], 0.12, 0.22)
        w[m] = 0
        w[m, idx[n + "Leg"]] = leg
        w[m, idx[n + "Foot"]] = 1 - leg
    for n, k in idx.items():  # un membre ne tire jamais l'autre côté
        if n.startswith("Left"):
            w[x < -0.02, k] = 0
        if n.startswith("Right"):
            w[x > 0.02, k] = 0
    jacket = comp == comp[np.argmax(z)]  # la veste (avec la tête) suit peu les cuisses
    for n in ("LeftUpLeg", "RightUpLeg"):
        w[jacket, idx[n]] *= 0.45

    order = np.argsort(-w, 1)
    keep = np.zeros_like(w, bool)
    np.put_along_axis(keep, order[:, :4], True, 1)
    w = np.where(keep & (w >= 0.01), w, 0)
    total = w.sum(1)
    for i in np.where(total < 1e-6)[0]:
        w[i, np.argmin(dist[i])] = 1
    w /= w.sum(1, keepdims=True)

    for g in list(obj.vertex_groups):
        obj.vertex_groups.remove(g)
    for n, k in idx.items():
        g = obj.vertex_groups.new(name=n)
        for i in np.where(w[:, k] > 0)[0]:
            g.add([int(i)], float(w[i, k]), "REPLACE")
    print(f"[6] squelette : {len(names)} os, {len(missed)} sommets complétés hors 'bone heat'")


# --------------------------------------------------------------------------- Matériau, export, aperçu

def body_material(obj, albedo_path, ms_path):
    mat = bpy.data.materials.new("Rider_Body")  # nom repris par Unity (RiderCharacterTools)
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    alb = nt.nodes.new("ShaderNodeTexImage")
    alb.image = bpy.data.images.load(albedo_path)
    ms = nt.nodes.new("ShaderNodeTexImage")
    ms.image = bpy.data.images.load(ms_path)
    ms.image.colorspace_settings.name = "Non-Color"
    rough = nt.nodes.new("ShaderNodeMath")
    rough.operation = "SUBTRACT"
    rough.inputs[0].default_value = 1.0
    sep = nt.nodes.new("ShaderNodeSeparateColor")
    nt.links.new(alb.outputs["Color"], bsdf.inputs["Base Color"])
    nt.links.new(ms.outputs["Alpha"], rough.inputs[1])
    nt.links.new(rough.outputs[0], bsdf.inputs["Roughness"])
    nt.links.new(ms.outputs["Color"], sep.inputs[0])
    nt.links.new(sep.outputs[0], bsdf.inputs["Metallic"])
    obj.data.materials.clear()
    obj.data.materials.append(mat)


def export(out_dir):
    blend_dir = os.path.join(os.path.dirname(os.path.abspath(__file__)), "RiderSource")
    os.makedirs(blend_dir, exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(blend_dir, NAME + ".blend"), relative_remap=True)
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(out_dir, NAME + ".fbx"),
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
        path_mode="STRIP",
    )


def rotate_bone(arm, name, axis, degrees):
    pb = arm.pose.bones[name]
    m = pb.matrix.copy()
    head = m.to_translation()
    pb.matrix = Matrix.Translation(head) @ Matrix.Rotation(math.radians(degrees), 4, axis) @ Matrix.Translation(-head) @ m
    bpy.context.view_layer.update()


def preview(arm, out_dir):
    """Rendu de contrôle : pose de référence (face, dos) et posture de ride (flexion, buste tourné, bras ouverts)."""
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    sc.cycles.samples = 32
    sc.cycles.use_denoising = False
    sc.render.resolution_x, sc.render.resolution_y = 520, 820
    sc.view_settings.view_transform = "Standard"
    world = bpy.data.worlds.new("Sky")
    sc.world = world
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.62, 0.7, 0.85, 1)
    world.node_tree.nodes["Background"].inputs[1].default_value = 0.9
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
    sc.collection.objects.link(sun)
    sun.data.energy = 3.5
    sun.rotation_euler = (math.radians(45), 0, math.radians(25))
    cam = bpy.data.objects.new("Camera", bpy.data.cameras.new("Camera"))
    sc.collection.objects.link(cam)
    sc.camera = cam
    cam.data.lens = 60

    def shoot(path, loc, target):
        cam.location = loc
        cam.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
        sc.render.filepath = path
        bpy.ops.render.render(write_still=True)
        return Image.open(path).convert("RGB")

    tmp = os.path.join(bpy.app.tempdir or "/tmp", "rider_preview_")
    shots = [shoot(tmp + "a.png", (3.2, -3.2, 1.45), (0, 0, 0.95)), shoot(tmp + "b.png", (-3.2, 3.2, 1.6), (0, 0, 0.95))]
    pb = arm.pose.bones["Hips"]
    m = pb.matrix.copy()
    m.translation.z -= 0.27
    pb.matrix = m
    bpy.context.view_layer.update()
    for side in ("Left", "Right"):
        rotate_bone(arm, side + "UpLeg", "X", -55)
        rotate_bone(arm, side + "Leg", "X", 100)
        rotate_bone(arm, side + "Foot", "X", -45)
    rotate_bone(arm, "Spine", "X", 14)
    rotate_bone(arm, "Spine1", "X", 10)
    rotate_bone(arm, "Spine2", "Z", 22)
    rotate_bone(arm, "LeftArm", "Y", -45)
    rotate_bone(arm, "RightArm", "Y", 45)
    rotate_bone(arm, "LeftForeArm", "X", -35)
    rotate_bone(arm, "RightForeArm", "X", -35)
    rotate_bone(arm, "Head", "X", -18)
    shots += [shoot(tmp + "c.png", (2.5, -2.5, 1.35), (0, 0, 0.7)), shoot(tmp + "d.png", (0.0, 2.9, 2.6), (0, 0, 0.7))]
    sheet = Image.new("RGB", (520 * len(shots), 820))
    for k, s in enumerate(shots):
        sheet.paste(s, (520 * k, 0))
    sheet.resize((1300, round(820 * 1300 / sheet.width))).save(os.path.join(out_dir, NAME + "_Preview.png"), optimize=True)
    for s in "abcd":
        if os.path.exists(tmp + s + ".png"):
            os.remove(tmp + s + ".png")


def main():
    obj_path, ref_path, out_dir = cli_args()
    os.makedirs(out_dir, exist_ok=True)
    t0 = time.time()
    obj, co, tris = import_mesh(obj_path)
    unwrap(obj.data, co, tris)
    pos, nrm, covered = bake_maps(obj, co, tris)

    img = np.asarray(Image.open(ref_path).convert("RGB")).astype(np.float32) / 255.0
    fg = foreground_mask(img)
    fit, ur, uc = register(co, tris, fg)
    albedo_path, ms_path = build_textures(pos, nrm, covered, fit, ur, uc, reference_layers(img, fg), out_dir)

    n = len(co)
    e = np.concatenate([tris[:, [0, 1]], tris[:, [1, 2]], tris[:, [2, 0]]])
    _, comp = connected_components(sparse.coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), shape=(n, n)), directed=False)
    j = joints(co, comp)
    arm = build_armature(j)
    skin(obj, arm, j, co, comp)
    body_material(obj, albedo_path, ms_path)
    export(out_dir)
    preview(arm, out_dir)
    print(f"Rider exporté dans {out_dir} ({time.time() - t0:.0f} s)")


main()
