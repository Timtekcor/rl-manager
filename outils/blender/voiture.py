"""Kickdrive Manager · voiture du match, modélisée par script (Blender 5.x, sans interface).

Modèle original (aucune voiture réelle ni d'un autre jeu). Lancer :
  blender --background --factory-startup --python outils/blender/voiture.py -- <sortie.fbx> [rendu.png]

Repère Blender : l'avant de la voiture est vers +Y, le haut vers +Z, les roues sur l'axe X. Dimensions en mètres
(largeur 2,3, longueur 4,4, comme les voitures en boîtes du stade). Les matériaux ont des noms que le stade
remplace au lancement : Carrosserie (couleur du côté), Club (livrée), Vitre, Noir, Neon, Phares, Feux, Pneu, Jante.
Les roues sont des objets à part (Roue_AG, Roue_AD, Roue_RG, Roue_RD), origine au centre du moyeu, pour tourner.
"""
import math
import sys

import bmesh
import bpy
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
SORTIE = argv[0] if argv else "Voiture.fbx"
RENDU = argv[1] if len(argv) > 1 else None

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene

MATS = {}


def mat(nom, couleur, rug=.4, metal=0., emis=None):
    m = bpy.data.materials.new(nom)
    m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*couleur, 1)
    b.inputs["Roughness"].default_value = rug
    b.inputs["Metallic"].default_value = metal
    if emis:
        b.inputs["Emission Color"].default_value = (*emis, 1)
        b.inputs["Emission Strength"].default_value = 4
    MATS[nom] = m
    return m


mat("Carrosserie", (.08, .3, .9), .25, .4)
mat("Club", (.5, .12, .08), .3, .5)
mat("Vitre", (.01, .015, .03), .05, .2)
mat("Noir", (.015, .016, .02), .55, .1)
mat("Neon", (.2, .5, 1), .5, 0, (.2, .5, 1))
mat("Phares", (1, 1, .95), .3, 0, (1, 1, .9))
mat("Feux", (1, .05, .05), .3, 0, (1, .05, .05))
mat("Pneu", (.02, .02, .022), .85, 0)
mat("Jante", (.55, .57, .6), .25, .95)


def objet(nom, bm, mats):
    me = bpy.data.meshes.new(nom)
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new(nom, me)
    scene.collection.objects.link(o)
    for n in mats:
        me.materials.append(MATS[n])
    return o


def lisser(o, angle=35):
    for p in o.data.polygons:
        p.use_smooth = True
    o.data.set_sharp_from_angle(angle=math.radians(angle))


def rect_arrondi(hl, z0, z1, r, n_coin=8, n_bord=6, haut_fixe=None):
    """Contour d'une section (x, z) : rectangle aux coins arrondis, points répartis sur tout le tour (sens direct vu de l'avant)."""
    r = min(r, hl * .95, (z1 - z0) * .48)
    pts = []
    coins = [(hl - r, z1 - r, 0), (-hl + r, z1 - r, 90), (-hl + r, z0 + r, 180), (hl - r, z0 + r, 270)]
    for i, (cx, cz, a0) in enumerate(coins):
        for k in range(n_coin):
            a = math.radians(a0 + 90 * k / n_coin)
            pts.append((cx + r * math.cos(a), cz + r * math.sin(a)))
        # bord droit jusqu'au coin suivant
        nx, nz, na = coins[(i + 1) % 4]
        a = math.radians(a0 + 90)
        x0, zz0 = cx + r * math.cos(a), cz + r * math.sin(a)
        a1 = math.radians(na)
        x1, zz1 = nx + r * math.cos(a1), nz + r * math.sin(a1)
        if i == 0 and haut_fixe:
            # dessus : points à x fixes pour que les bandes de la livrée restent droites
            pts.append((x0, zz0))
            for xx in haut_fixe:
                if x1 < xx < x0:
                    pts.append((xx, zz0))
            continue
        for k in range(n_bord):
            u = k / n_bord
            pts.append((x0 + (x1 - x0) * u, zz0 + (zz1 - zz0) * u))
    return pts


HAUT = None


def lofter(nom, stations, mats, fermer=True):
    """Coque par sections : stations = [(y, demi_largeur, bas, haut, rayon)]."""
    bm = bmesh.new()
    rangs = []
    for (y, hl, z0, z1, r) in stations:
        rangs.append([bm.verts.new((x, y, z)) for (x, z) in rect_arrondi(hl, z0, z1, r, haut_fixe=HAUT)])
    n = len(rangs[0])
    for a, b in zip(rangs, rangs[1:]):
        for i in range(n):
            j = (i + 1) % n
            bm.faces.new((a[i], b[i], b[j], a[j]))
    if fermer:
        bm.faces.new(list(reversed(rangs[0])))
        bm.faces.new(rangs[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return objet(nom, bm, mats)


def courbe(t, pts):
    """Interpolation douce (smoothstep) entre des points (t, valeur)."""
    for (t0, v0), (t1, v1) in zip(pts, pts[1:]):
        if t <= t1:
            u = (t - t0) / max(1e-6, t1 - t0)
            u = u * u * (3 - 2 * u)
            return v0 + (v1 - v0) * u
    return pts[-1][1]


# ---------- coque : basse, nez plongeant, flancs galbés ----------
L0, L1 = -2.2, 2.25
st = []
N = 34
for i in range(N + 1):
    t = i / N
    y = L0 + (L1 - L0) * t
    hl = courbe(t, [(0, .9), (.06, 1.0), (.3, 1.04), (.7, 1.04), (.92, .96), (1, .78)])
    haut = courbe(t, [(0, .86), (.08, 1.02), (.45, 1.04), (.62, 1.0), (.9, .74), (1, .6)])
    bas = courbe(t, [(0, .44), (.1, .34), (.9, .34), (1, .42)])
    r = courbe(t, [(0, .2), (.1, .26), (.9, .26), (1, .2)])
    st.append((y, hl, bas, haut, r))
HAUT = [.5, .42, .4, .34, .22, .16, .14, .07, 0, -.07, -.14, -.16, -.22, -.34, -.4, -.42, -.5]
coque = lofter("Coque", st, ["Carrosserie", "Club", "Noir"])
# livrée peinte par faces : deux bandes sur le dessus, le dessous en noir
for p in coque.data.polygons:
    c, nz = p.center, p.normal.z
    if nz > .55 and .16 < abs(c.x) < .4 and c.y > -2.05:
        p.material_index = 1
    elif nz < -.5:
        p.material_index = 2
lisser(coque, 40)
sub = coque.modifiers.new("Lisse", "SUBSURF")
sub.levels = sub.render_levels = 1

# ---------- cabine vitrée, toit à la couleur du club ----------
st = []
N = 16
for i in range(N + 1):
    t = i / N
    y = -1.45 + 1.95 * t
    hl = courbe(t, [(0, .7), (.3, .8), (.75, .8), (1, .72)])
    haut = courbe(t, [(0, 1.32), (.2, 1.56), (.6, 1.6), (.85, 1.42), (1, 1.06)])
    st.append((y, hl, .9, haut, .22))
HAUT = None
cab = lofter("Cabine", st, ["Vitre", "Club"])
for p in cab.data.polygons:
    if p.normal.z > .8 and p.center.y < .2:
        p.material_index = 1
lisser(cab, 40)
sub = cab.modifiers.new("Lisse", "SUBSURF")
sub.levels = sub.render_levels = 1


# ---------- pièces dures : boîte biseautée ----------
def boite(nom, centre, taille, mat_nom, rot=(0, 0, 0), biseau=.035):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1)
    o = objet(nom, bm, [mat_nom])
    o.location = centre
    o.scale = taille
    o.rotation_euler = [math.radians(a) for a in rot]
    bpy.context.view_layer.objects.active = o
    o.select_set(True)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    o.select_set(False)
    b = o.modifiers.new("Biseau", "BEVEL")
    b.width = biseau
    b.segments = 3
    b.limit_method = "ANGLE"
    b.harden_normals = True
    for p in o.data.polygons:
        p.use_smooth = True
    w = o.modifiers.new("Normales", "WEIGHTED_NORMAL")
    w.keep_sharp = True
    return o


# aileron : lame à la couleur du club sur deux pieds, ailettes latérales
boite("Aileron", (0, -2.05, 1.5), (2.2, .55, .07), "Club", (8, 0, 0), .025)
for x in (-.62, .62):
    boite("Pied", (x, -1.98, 1.22), (.09, .26, .5), "Noir", (-12, 0, 0), .02)
for x in (-1.08, 1.08):
    boite("Ailette", (x, -2.05, 1.46), (.05, .62, .26), "Noir", (8, 0, 0), .015)

# phares et feux encastrés, néons de bas de caisse, diffuseur arrière
for x in (-.62, .62):
    boite("Phare", (x, 2.16, .66), (.5, .08, .12), "Phares", (0, 0, 0), .02)
boite("Feux", (0, -2.19, .86), (1.7, .06, .09), "Feux", (0, 0, 0), .015)
for x in (-1.0, 1.0):
    boite("Neon", (x, 0, .38), (.05, 3.3, .07), "Neon", (0, 0, 0), .01)
boite("Diffuseur", (0, -2.12, .44), (1.6, .2, .14), "Noir", (0, 0, 0), .02)
boite("Prise", (0, 2.2, .45), (1.2, .1, .12), "Noir", (0, 0, 0), .02)


# ---------- ailes au-dessus des roues ----------
def aile(nom, x, y, r=.66, larg=.36, ep=.09):
    bm = bmesh.new()
    n = 24
    prev = None
    rangs = []
    for i in range(n + 1):
        a = math.radians(10 + 160 * i / n)
        cy, cz = math.cos(a), math.sin(a)
        rang = []
        for (dx, dr) in ((-larg / 2, 0), (larg / 2, 0), (larg / 2, ep), (-larg / 2, ep)):
            rr = r + dr
            rang.append(bm.verts.new((x + dx, y + cy * rr, .52 + cz * rr)))
        rangs.append(rang)
    for a_, b_ in zip(rangs, rangs[1:]):
        for k in range(4):
            j = (k + 1) % 4
            bm.faces.new((a_[k], b_[k], b_[j], a_[j]))
    bm.faces.new(list(reversed(rangs[0])))
    bm.faces.new(rangs[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    o = objet(nom, bm, ["Carrosserie"])
    lisser(o, 50)
    b = o.modifiers.new("Biseau", "BEVEL")
    b.width = .02
    b.segments = 2
    b.limit_method = "ANGLE"
    return o


ROUES = {"AG": (-1.12, 1.35), "AD": (1.12, 1.35), "RG": (-1.12, -1.45), "RD": (1.12, -1.45)}
for k, (x, y) in ROUES.items():
    aile("Aile_" + k, x * .99, y)

# fusion de la carrosserie (modificateurs appliqués) en un seul objet
corps = [o for o in scene.objects]
for o in corps:
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    for m in list(o.modifiers):
        bpy.ops.object.modifier_apply(modifier=m.name)
    o.select_set(False)
for o in corps:
    o.select_set(True)
bpy.context.view_layer.objects.active = coque
bpy.ops.object.join()
coque.name = "Carrosserie"
bpy.ops.object.select_all(action="DESELECT")


# ---------- roues : pneu arrondi, jante à cinq branches ----------
def roue(nom, x, y):
    bm = bmesh.new()
    n = 40
    R, w, rb = .52, .38, .07
    # profil du pneu (rayon, x) arrondi aux épaules, tourné autour de l'axe X
    prof = []
    for k in range(7):
        a = math.radians(-90 + 180 * k / 6)
        prof.append((R - rb + rb * math.cos(a), w / 2 * math.sin(a) * 1.0))
    prof = [(.36, -w / 2)] + prof + [(.36, w / 2)]
    rangs = []
    for i in range(n):
        a = 2 * math.pi * i / n
        rangs.append([bm.verts.new((px, math.cos(a) * pr, math.sin(a) * pr)) for (pr, px) in prof])
    for i in range(n):
        a_, b_ = rangs[i], rangs[(i + 1) % n]
        for k in range(len(prof) - 1):
            bm.faces.new((a_[k], a_[k + 1], b_[k + 1], b_[k]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    o = objet(nom, bm, ["Pneu", "Jante"])
    for p in o.data.polygons:
        p.use_smooth = True
    # jante : disque creux et cinq branches, côté extérieur
    s = 1 if x > 0 else -1
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=32, radius1=.36, radius2=.36, depth=.3)
    bmesh.ops.rotate(bm, verts=bm.verts, cent=(0, 0, 0), matrix=__import__("mathutils").Matrix.Rotation(math.radians(90), 3, "Y"))
    j = objet(nom + "_j", bm, ["Jante"])
    for p in j.data.polygons:
        p.use_smooth = p.normal.x == 0
    parts = [j]
    for b in range(5):
        a = 2 * math.pi * b / 5
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1)
        bmesh.ops.scale(bm, vec=(.06, .07, .62), verts=bm.verts)
        bmesh.ops.rotate(bm, verts=bm.verts, cent=(0, 0, 0), matrix=__import__("mathutils").Matrix.Rotation(a, 3, "X"))
        bmesh.ops.translate(bm, verts=bm.verts, vec=(s * .17, 0, 0))
        parts.append(objet(nom + "_b", bm, ["Noir"]))
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=24, radius1=.09, radius2=.07, depth=.06)
    bmesh.ops.rotate(bm, verts=bm.verts, cent=(0, 0, 0), matrix=__import__("mathutils").Matrix.Rotation(math.radians(90 * s), 3, "Y"))
    bmesh.ops.translate(bm, verts=bm.verts, vec=(s * .19, 0, 0))
    parts.append(objet(nom + "_m", bm, ["Club"]))
    for p_ in parts + [o]:
        p_.select_set(True)
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.join()
    bpy.ops.object.select_all(action="DESELECT")
    o.location = (x, y, .52)
    return o


for k, (x, y) in ROUES.items():
    roue("Roue_" + k, x, y)

# ---------- nettoyage ----------
for o in scene.objects:
    bm = bmesh.new()
    bm.from_mesh(o.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.0001)
    bm.to_mesh(o.data)
    bm.free()
    print("objet", o.name, "triangles", sum(len(p.vertices) - 2 for p in o.data.polygons))

bpy.ops.export_scene.fbx(filepath=SORTIE, use_selection=False, object_types={"MESH"}, apply_unit_scale=True,
                         apply_scale_options="FBX_SCALE_UNITS", axis_forward="Z", axis_up="Y", bake_space_transform=True,
                         mesh_smooth_type="FACE", use_mesh_modifiers=True, add_leaf_bones=False, path_mode="STRIP")
print("exporte", SORTIE)

# ---------- rendu de contrôle (EEVEE, lumière clé, remplissage, contre-jour) ----------
if RENDU:
    w = bpy.data.worlds.new("Monde")
    scene.world = w
    w.use_nodes = True
    w.node_tree.nodes["Background"].inputs["Color"].default_value = (.03, .035, .05, 1)
    w.node_tree.nodes["Background"].inputs["Strength"].default_value = .6
    bpy.ops.mesh.primitive_plane_add(size=30)
    sol = bpy.context.object
    sol.data.materials.append(mat("Sol", (.05, .06, .07), .6))

    def lampe(nom, pos, e, taille):
        l = bpy.data.lights.new(nom, "AREA")
        l.energy = e
        l.size = taille
        o = bpy.data.objects.new(nom, l)
        scene.collection.objects.link(o)
        o.location = pos
        o.rotation_euler = (Vector((0, 0, .8)) - Vector(pos)).to_track_quat("-Z", "Y").to_euler()

    lampe("Cle", (5, 5, 6), 2200, 3)
    lampe("Remplissage", (-6, 3, 3), 600, 4)
    lampe("Contre", (0, -7, 4), 1500, 3)
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
    scene.collection.objects.link(cam)
    cam.location = (6.2, 6.8, 3.2)
    cam.rotation_euler = (Vector((0, 0, .75)) - cam.location).to_track_quat("-Z", "Y").to_euler()
    cam.data.lens = 60
    scene.camera = cam
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x, scene.render.resolution_y = 1600, 1000
    scene.view_settings.view_transform = "AgX"
    scene.render.filepath = RENDU
    bpy.ops.render.render(write_still=True)
    print("rendu", RENDU)
