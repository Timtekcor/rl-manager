"""Kickdrive Manager · les 6 voitures du match (P25, #431), modélisées par script (Blender 4.0 et plus, sans interface).

Six silhouettes inventées (aucune voiture réelle ni d'un autre jeu) :
  lame     coupé bas en coin, capot très long            (voiture « Dart » de la Concession)
  comete   fastback, toit fuyant jusqu'à la queue        (« Aster »)
  grillon  buggy, roues avant à nu, arceau, gros aileron (« Spectre »)
  bison    pick-up court et carré, benne, arceau         (« Bastion »)
  vortex   hypercar, bulle avancée, aileron de requin
  puce     compacte, toit haut, hayon presque droit

Lancer (un FBX par voiture dans le dossier de sortie ; rendus de contrôle facultatifs, en Cycles) :
  blender -b --factory-startup -P outils/blender/voitures.py -- unity/Assets/Jeu/Spectacle/Modeles [dossier_rendus|-] [nom... | alignement]
(le rendu Cycles sur processeur prend 1 à 2 minutes par voiture ; « - » = sans rendu)

Finition (lot « triple A ») : ailes galbées dans la coque (hanches au droit des roues, bosses d'aile calculées pour couvrir
le passage de roue), ligne de caisse sur le flanc, optiques à diodes plaquées sur la coque par lancer de rayon (boîtier noir,
feu de jour, projecteurs cerclés ; feux arrière en double filet), pneus à flanc bas marqué (bourrelet et filet Accent) et
rainures, jantes à branches effilées et voile creusé, écrous. Budget : LOD0 13 à 16 k triangles roues comprises, LOD1 3 à 4 k.

Repère Blender : avant vers +Y, haut +Z, roues sur l'axe X, sol à z = 0, origine au centre de la voiture au sol ; mètres.
Gabarit commun (comme Voiture.fbx) : 2,1 à 2,4 m de large, 3,9 à 4,7 m de long. Export comme voiture.py : dans Unity l'avant est
vers -Z, le stade fait le demi-tour.

Chaque FBX contient deux niveaux de détail, nommés pour le LODGroup d'Unity : Carrosserie_LOD0/_LOD1 et Roue_XX_LOD0/_LOD1
(XX = AG, AD, RG, RD ; origine au moyeu, pour tourner), et des points vides Echappement_N (sortie du boost, flamme vers -Y).
Passe 2 (jury « triple A ») : arêtes plus franches (rayons de coin de coque à 70 / 60 %, ligne de caisse marquée), Bison abaissé
(1,75 m hors tout au lieu de 2,1 m), empattements rapprochés (2,6 à 3 m), branches de jantes plus larges (lisibles de loin),
liseré du flanc des pneus en Lueur (couleur du côté), vitrage fumé plus clair que les garnitures, phares plus lumineux.
Masques de livrée = noms des matériaux, remplacés par le stade au lancement :
  Carrosserie (couleur principale, TOUJOURS celle du côté : bleu électrique / orange vif), Club (secondaire, livrée du club),
  Accent (troisième couleur), Lueur (filets lumineux et liseré des pneus, couleur du côté), Neon (néons de bas de caisse, couleur du côté),
  Vitre, Noir, Carbone, Phares, Feux, Pneu, Jante, Echappement (intérieur des sorties, lumineux).
Passe 3 (jury : « bandes vertes du club sur des voitures orange ») : Club et Accent ne reçoivent plus dans le jeu qu'un neutre ou une
nuance du côté ; la couleur propre du club va sur le nouveau masque Ecusson, en petit : écusson en blason sur le toit (ou le capot),
cerclé d'Accent, et filet fin au bord de fuite de l'aileron. Bison retravaillé (« camion en blocs ») : arêtes de caisse et de cabine
plus rondes, carrosserie rentrante, couvre-benne, bas de caisse, diffuseur à ailettes, sabot alu, pare-chocs arrondis, rampe de
feu de jour, barre de feux arrière, feu stop haut, feux de gabarit.
"""
import math
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
SORTIE = argv[0] if argv else "."
RENDUS = argv[1] if len(argv) > 1 and argv[1] != "-" else None
CHOIX = argv[2:]

MATS = ["Carrosserie", "Club", "Accent", "Lueur", "Neon", "Vitre", "Noir", "Carbone", "Phares", "Feux", "Pneu", "Jante", "Echappement",
        "Ecusson"]
MI = {n: i for i, n in enumerate(MATS)}
# couleurs des rendus de contrôle seulement (le jeu remplace tous ces matériaux)
APERCU = {
    "Carrosserie": ((.007, .133, 1.0), .25, .12, None), "Club": ((.72, .73, .76), .3, .5, None), "Accent": ((.92, .93, .96), .3, .2, None),
    "Lueur": ((.05, .26, 1), .4, 0, (.05, .26, 1)), "Neon": ((.05, .26, 1), .5, 0, (.05, .26, 1)), "Vitre": ((.035, .055, .09), .04, .45, None),
    "Noir": ((.018, .019, .022), .55, .1, None), "Carbone": ((.035, .037, .042), .3, .3, None), "Phares": ((1, 1, .95), .3, 0, (1, 1, .95)),
    "Feux": ((1, .05, .05), .3, 0, (1, .05, .05)), "Pneu": ((.012, .012, .014), .7, 0, None), "Jante": ((.64, .66, .72), .22, .7, None),
    "Echappement": ((1, .45, .1), .4, 0, (1, .45, .1)),
    # passe 3 : couleur propre du club, en petit seulement (écusson du toit, filet d'aileron) ; vert d'un club imaginaire
    "Ecusson": ((.02, .32, .09), .25, .2, None),
}


def materiaux():
    for n in MATS:
        c, rug, met, em = APERCU[n]
        m = bpy.data.materials.new(n)
        m.use_nodes = True
        b = m.node_tree.nodes["Principled BSDF"]
        b.inputs["Base Color"].default_value = (*c, 1)
        b.inputs["Roughness"].default_value = rug
        b.inputs["Metallic"].default_value = met
        if em:
            b.inputs["Emission Color"].default_value = (*em, 1)
            b.inputs["Emission Strength"].default_value = 14 if n == "Phares" else 5


def scene():
    return bpy.context.scene


def piece(nom, bm, mat=None, angle=35):
    """Objet à partir d'un bmesh ; tous les matériaux dans le même ordre (indices globaux) ; mat=None garde les indices du bmesh."""
    if mat is not None:
        for f in bm.faces:
            f.material_index = MI[mat]
    me = bpy.data.meshes.new(nom)
    bm.normal_update()
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new(nom, me)
    scene().collection.objects.link(o)
    for n in MATS:
        me.materials.append(bpy.data.materials[n])
    for p in me.polygons:
        p.use_smooth = True
    me.use_auto_smooth = True
    me.auto_smooth_angle = math.radians(angle)
    return o


def appliquer(o):
    with bpy.context.temp_override(object=o, active_object=o, selected_objects=[o]):
        for m in list(o.modifiers):
            bpy.ops.object.modifier_apply(modifier=m.name)


def courbe(t, pts):
    """Interpolation douce (smoothstep) entre des clés (t, valeur) ; une valeur seule = constante."""
    if not isinstance(pts, (list, tuple)):
        return pts
    if t <= pts[0][0]:
        return pts[0][1]
    for (t0, v0), (t1, v1) in zip(pts, pts[1:]):
        if t <= t1:
            u = (t - t0) / max(1e-6, t1 - t0)
            u = u * u * (3 - 2 * u)
            return v0 + (v1 - v0) * u
    return pts[-1][1]


# ---------------------------------------------------------------- coques par sections

def section(hl, z0, z1, rb, rt, ks, d, ai=0.0):
    """Section (x, z) d'une coque, du bas au centre, côté droit puis côté gauche ; chaque segment a une étiquette
    (bas, coinb, flanc, coinh, dessus) et sa place dans l'étiquette, pour peindre la livrée par bandes.
    ai : bosse d'aile (m), levée du haut de la section vers l'extérieur seulement (ailes galbées au-dessus des roues,
    le capot reste creux au milieu)."""
    nb, ns, nt, top = (3, 5, 5, (.78, .56, .3)) if d == 0 else (1, 2, 3, (.62, .3))
    h = z1 - z0
    rb = min(rb, hl * .9, h * .45)
    xs = hl * ks
    rt = min(rt, xs * .9, h * .45)
    pts, lab = [(0, z0)], []

    def aj(p, l):
        pts.append(p)
        lab.append(l)

    aj((.5 * (hl - rb), z0), "bas")
    aj((hl - rb, z0), "bas")
    for k in range(1, nb + 1):
        a = math.radians(-90 + 90 * k / nb)
        aj((hl - rb + rb * math.cos(a), z0 + rb + rb * math.sin(a)), "coinb")
    p0, p1 = (hl, z0 + rb), (xs, z1 - rt)
    for k in range(1, ns + 2):
        u = k / (ns + 1)
        bombe = math.sin(u * math.pi) * .025 * hl  # flanc légèrement galbé
        if d == 0:
            bombe += .024 * math.exp(-((u - .62) / .06) ** 2)  # ligne de caisse : arête marquée qui accroche un reflet net
        aj((p0[0] + (p1[0] - p0[0]) * u + bombe, p0[1] + (p1[1] - p0[1]) * u), "flanc")
    for k in range(1, nt + 1):
        a = math.radians(90 * k / nt)
        aj((xs - rt + rt * math.cos(a), z1 - rt + rt * math.sin(a)), "coinh")
    for f in top:
        aj((f * (xs - rt), z1), "dessus")
    aj((0, z1), "dessus")
    if ai > 1e-4:
        # bosse d'aile : pondérée par la hauteur (le bas de caisse ne bouge pas) et par l'écart au centre (capot creux)
        def lisse(a, b, v):
            u = min(1, max(0, (v - a) / (b - a)))
            return u * u * (3 - 2 * u)
        pts = [(x, z + ai * lisse(.22, .68, x / hl) * lisse(.35, 1.0, (z - z0) / max(1e-3, h))) for (x, z) in pts]
    # place de chaque segment dans son étiquette (0 en bas / à l'extérieur, 1 en haut / au centre)
    place = []
    for i, l in enumerate(lab):
        idx = [j for j, m in enumerate(lab) if m == l]
        place.append((idx.index(i) + .5) / len(idx))
    anneau = pts + [(-x, z) for (x, z) in reversed(pts[1:-1])]
    segs = [(l, p, 1) for l, p in zip(lab, place)] + [(l, p, -1) for l, p in reversed(list(zip(lab, place)))]
    return anneau, segs


def lofter(nom, y0, y1, n, prof, peindre, d, angle=38):
    """Coque fermée : n sections de y0 (t = 0, arrière) à y1 (t = 1, avant) ; prof(t) = (hl, z0, z1, rb, rt, ks) ;
    peindre(étiquette, place, côté, t, normale) = nom de matériau."""
    bm = bmesh.new()
    rangs, segs = [], None
    for i in range(n + 1):
        t = i / n
        t = .5 - .5 * math.cos(t * math.pi)  # sections resserrées aux bouts, où la forme tourne
        pr = prof(t)
        pts, segs = section(*pr[:6], d, pr[6] if len(pr) > 6 else 0)
        y = y0 + (y1 - y0) * t
        rangs.append((t, [bm.verts.new((x, y, z)) for (x, z) in pts]))
    m = len(rangs[0][1])
    infos = []
    for (ta, a), (tb, b) in zip(rangs, rangs[1:]):
        for i in range(m):
            j = (i + 1) % m
            f = bm.faces.new((a[i], a[j], b[j], b[i]))
            l, p, cote = segs[i]
            infos.append((f, l, p, cote, (ta + tb) / 2))
    for (t, r), sens in ((rangs[0], True), (rangs[-1], False)):
        f = bm.faces.new(list(reversed(r)) if sens else r)
        infos.append((f, "bout", .5, 0, t))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    for f, l, p, cote, t in infos:
        f.normal_update()
        f.material_index = MI[peindre(l, p, cote, t, f.normal)]
    return piece(nom, bm, None, angle)


# ---------------------------------------------------------------- pièces dures

def boite(nom, centre, taille, mat, rot=(0, 0, 0), biseau=.03, d=0):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1)
    bmesh.ops.scale(bm, vec=taille, verts=bm.verts)
    o = piece(nom, bm, mat, 30)
    o.rotation_euler = [math.radians(a) for a in rot]
    o.location = centre
    if biseau > 0:
        b = o.modifiers.new("Biseau", "BEVEL")
        b.width = min(biseau, min(taille) * .45)
        b.segments = 2 if d == 0 else 1
        b.limit_method = "ANGLE"
        b.harden_normals = True
        w = o.modifiers.new("Normales", "WEIGHTED_NORMAL")
        w.keep_sharp = True
    return o


def cylindre(nom, p0, p1, r, mat, segs=16, r1=None, biseau=0):
    """Cylindre (ou tronc de cône) de p0 à p1."""
    p0, p1 = Vector(p0), Vector(p1)
    v = p1 - p0
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=segs, radius1=r, radius2=r if r1 is None else r1, depth=v.length)
    q = Vector((0, 0, 1)).rotation_difference(v.normalized())
    bmesh.ops.rotate(bm, verts=bm.verts, cent=(0, 0, 0), matrix=q.to_matrix())
    bmesh.ops.translate(bm, verts=bm.verts, vec=(p0 + p1) / 2)
    o = piece(nom, bm, mat, 40)
    if biseau:
        b = o.modifiers.new("Biseau", "BEVEL")
        b.width = biseau
        b.segments = 1
        b.limit_method = "ANGLE"
        b.harden_normals = True
    return o


def tube(nom, pts, r, mat, d):
    """Tube soudé le long d'une ligne brisée (arceaux, bras de suspension)."""
    segs = 8 if d == 0 else 5
    for a, b in zip(pts, pts[1:]):
        cylindre(nom, a, b, r, mat, segs)
    if d == 0:
        for p in pts[1:-1]:
            bm = bmesh.new()
            bmesh.ops.create_uvsphere(bm, u_segments=8, v_segments=5, radius=r * 1.02)
            bmesh.ops.translate(bm, verts=bm.verts, vec=p)
            piece(nom + "_n", bm, mat, 60)


def arche(nom, x, y, zc, r, larg, ep, mat, a0=8, a1=172, d=0, dx=0):
    """Passage de roue en bandeau (élargisseur), centré sur l'axe de la roue."""
    bm = bmesh.new()
    n = 12 if d == 0 else 6
    rangs = []
    for i in range(n + 1):
        a = math.radians(a0 + (a1 - a0) * i / n)
        cy, cz = math.cos(a), math.sin(a)
        rang = []
        for (ddx, dr) in ((-larg / 2, 0), (larg / 2, 0), (larg / 2 + dx, ep), (-larg / 2, ep)):
            rang.append(bm.verts.new((x + ddx, y + cy * (r + dr), zc + cz * (r + dr))))
        rangs.append(rang)
    for a_, b_ in zip(rangs, rangs[1:]):
        for k in range(4):
            j = (k + 1) % 4
            bm.faces.new((a_[k], b_[k], b_[j], a_[j]))
    bm.faces.new(list(reversed(rangs[0])))
    bm.faces.new(rangs[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    o = piece(nom, bm, mat, 45)
    b = o.modifiers.new("Biseau", "BEVEL")
    b.width = min(.02, ep * .3)
    b.segments = 1
    b.limit_method = "ANGLE"
    b.harden_normals = True
    return o


def echappement(i, x, y, z, r, d, incl=0):
    """Sortie d'échappement : canule chromée, fond lumineux, et le point Echappement_i d'où sort la flamme du boost."""
    segs = 16 if d == 0 else 8
    dz = math.sin(math.radians(incl)) * .25
    cylindre("Echap", (x, y + .22, z - dz), (x, y, z), r, "Jante", segs)
    cylindre("Echap_in", (x, y + .02, z), (x, y - .005, z), r * .78, "Echappement", segs)
    if d == 0:
        e = bpy.data.objects.new("Echappement_%d" % i, None)
        e.empty_display_size = .2
        e.location = (x, y - .05, z)
        scene().collection.objects.link(e)


COQUE = [None]  # coque en cours (posée par construire) : les optiques se plaquent sur sa surface


def surface(x, y, z, sens):
    """Point et normale de la coque devant (x, y, z) le long de l'axe Y (sens +1 : avant, −1 : arrière) ; None si rien à moins de 35 cm."""
    o = COQUE[0]
    if o is None:
        return None
    ok, p, nrm, _ = o.ray_cast(Vector((x, y + sens * 1.2, z)), Vector((0, -sens, 0)), distance=2.4)
    if not ok or abs(p.y - y) > .35 or nrm.y * sens < .25:
        return None
    return p, nrm


def phare(nom, x, y, z, larg, haut, prof, mat, rot=(0, 0, 0), d=0):
    """Optique : boîtier noir plaqué sur la coque (orienté par sa normale) et diodes : feu de jour en filet et deux projecteurs
    cerclés de chrome pour les phares, double filet pour les feux arrière. Sans coque devant (arceau, pare-chocs), à la place donnée."""
    sens = 1 if y > 0 else -1
    hit = surface(x, y, z, sens)
    if hit:
        p, nrm = hit
        q = nrm.to_track_quat("Y", "Z")
        base = Matrix.Translation(p - nrm * .012) @ q.to_matrix().to_4x4()
    else:
        e = [math.radians(a) for a in rot]
        from mathutils import Euler
        base = Matrix.Translation((x, y + sens * prof / 2 - sens * .02, z)) @ Euler(e).to_matrix().to_4x4()
        if sens < 0:
            base = base @ Matrix.Rotation(math.pi, 4, "Z")
    pieces = []

    def poser(o, loc):
        o.matrix_world = base @ Matrix.Translation(loc) @ o.matrix_world
        pieces.append(o)

    # boîtier (dépasse de 2 cm de la coque, chanfreiné)
    b = boite(nom + "_b", (0, 0, 0), (larg + .04, .04, haut + .04), "Noir", (0, 0, 0), min(larg, haut) * .2, d)
    poser(b, (0, 0, 0))
    if d or haut < .1:
        poser(boite(nom, (0, 0, 0), (larg * .94, .02, haut * (.55 if mat == "Phares" else .45)), mat, (0, 0, 0), 0), (0, .02, 0))
        if mat == "Feux" and d == 0 and haut >= .05:
            poser(boite(nom, (0, 0, 0), (larg * .94, .02, haut * .14), mat, (0, 0, 0), 0), (0, .02, -haut * .42))
        return
    if mat == "Phares":
        # feu de jour : filet fin sur le haut du boîtier
        poser(boite(nom, (0, 0, 0), (larg * .92, .02, max(.018, haut * .14)), mat, (0, 0, 0), 0), (0, .02, haut * .38))
        nl = 2 if larg > haut * 1.6 else 1
        r = min(haut * .3, larg / (nl * 2) * .7)
        for k in range(nl):
            xx = (k - (nl - 1) / 2) * larg / nl
            poser(cylindre(nom + "_c", (0, 0, 0), (0, .03, 0), r * 1.25, "Jante", 16), (xx, 0, -haut * .08))
            poser(cylindre(nom, (0, 0, 0), (0, .036, 0), r, mat, 16), (xx, 0, -haut * .08))
    else:
        # feux arrière : deux filets lumineux et une bande sombre entre eux
        for zz in (haut * .3, -haut * .3):
            poser(boite(nom, (0, 0, 0), (larg * .94, .02, haut * .16), mat, (0, 0, 0), 0), (0, .02, zz))


# ---------------------------------------------------------------- écusson et filet du club (passe 3)

# place de l'écusson (y en m, le long de l'axe de la voiture) : sur le pavillon, ou sur le capot si le toit est une bulle ou un arceau
ECUSSON_Y = {"lame": -.35, "comete": -.4, "grillon": 1.2, "bison": .12, "vortex": 1.6, "puce": -.45}


def blason(nom, larg, ep, mat):
    """Blason plat (haut droit, flancs, pointe vers l'arrière), centré, à plat dans le plan XY, haut vers +Y, épaisseur vers +Z."""
    w = larg / 2
    contour = [(-w, .55 * larg), (w, .55 * larg), (w, -.05 * larg), (0, -.62 * larg), (-w, -.05 * larg)]
    bm = bmesh.new()
    bas = [bm.verts.new((x, y, 0)) for (x, y) in contour]
    f = bm.faces.new(bas)
    ext = bmesh.ops.extrude_face_region(bm, geom=[f])
    haut = [e for e in ext["geom"] if isinstance(e, bmesh.types.BMVert)]
    bmesh.ops.translate(bm, verts=haut, vec=(0, 0, ep))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return piece(nom, bm, mat, 30)


def ecusson(coque, nom, d, cerclage="Accent"):
    """Écusson du club posé sur la coque assemblée (lancer de rayon vers le bas) : blason à la couleur du club (Ecusson) sur un
    fond cerclé d'Accent un peu plus grand, orienté par la normale, haut vers l'avant. Renvoie les pièces (à joindre)."""
    y = ECUSSON_Y.get(nom, 0)
    ok, p, n, _ = coque.ray_cast(Vector((0, y, 5)), Vector((0, 0, -1)), distance=8)
    if not ok:
        return []
    av = Vector((0, 1, 0))
    av = (av - n * av.dot(n)).normalized()
    cote = av.cross(n)
    rot = Matrix((cote, av, n)).transposed().to_4x4()
    pieces = []
    for larg, ep, mat, dz in ((.5, .012, cerclage, -.004), (.42, .018, "Ecusson", -.002)):
        o = blason("Ecusson", larg, ep, mat)
        o.matrix_world = Matrix.Translation(p + n * dz) @ rot
        if d == 0:
            b = o.modifiers.new("Biseau", "BEVEL")
            b.width = .004
            b.segments = 1
            b.harden_normals = True
        pieces.append(o)
    return pieces


def filet(centre, taille, rot):
    """Filet fin à la couleur du club sur le dessus d'un aileron (boîte centre, taille, rot en degrés), le long de son bord de fuite."""
    from mathutils import Euler
    e = Euler([math.radians(a) for a in rot])
    off = e.to_matrix() @ Vector((0, -taille[1] / 2 + .05, taille[2] / 2 + .004))
    return boite("Filet_club", tuple(Vector(centre) + off), (taille[0] * .94, .035, .01), "Ecusson", rot, 0)


# ---------------------------------------------------------------- roues

def tour(bm, prof, n, mats, dents=0.0):
    """Révolution d'un profil (x, r) autour de l'axe X ; mats[k] = matériau du segment k ; dents : creux des crampons (un segment sur deux)."""
    rangs = []
    for i in range(n):
        a = 2 * math.pi * i / n
        creux = dents if i % 2 else 0
        rang = []
        for k, (x, r) in enumerate(prof):
            rr = r - (creux if 0 < k < len(prof) - 1 and r > prof[0][1] + .08 else 0)
            rang.append(bm.verts.new((x, math.cos(a) * rr, math.sin(a) * rr)))
        rangs.append(rang)
    for i in range(n):
        a_, b_ = rangs[i], rangs[(i + 1) % n]
        for k in range(len(prof) - 1):
            f = bm.faces.new((a_[k], a_[k + 1], b_[k + 1], b_[k]))
            f.material_index = MI[mats[k]]


def roue(nom, x, y, R, w, style, d, crampons=False):
    s = 1 if x > 0 else -1
    n = 24 if d == 0 else 12
    Rr = R * .72  # rayon de la jante (pneu à flanc bas, plus sportif)
    h = w / 2
    fl = R - Rr  # hauteur du flanc
    bm = bmesh.new()
    if d == 0:
        # pneu : épaulements arrondis, deux rainures sur la bande de roulement, flanc extérieur marqué (bourrelet de
        # protection de jante et liseré lumineux à la couleur du côté, qui se lit quand la roue tourne)
        prof = [(-h + .03, Rr - .02), (-h, Rr + .03), (-h - .012, Rr + .5 * fl), (-h - .004, R - .07), (-h + .02, R - .025), (-h + .06, R),
                (-.11, R), (-.1, R - .018), (-.075, R - .018), (-.065, R),
                (.065, R), (.075, R - .018), (.1, R - .018), (.11, R),
                (h - .06, R), (h - .02, R - .025), (h + .004, R - .07), (h + .014, Rr + .6 * fl), (h + .02, Rr + .5 * fl),
                (h + .02, Rr + .4 * fl), (h + .012, Rr + .32 * fl), (h + .016, Rr + .14 * fl), (h, Rr + .03), (h - .03, Rr - .02)]
        if crampons:
            # pneu à crampons : pas de rainures (les crampons font la bande de roulement), plus de côtés pour un rond net
            prof = prof[:6] + prof[14:]
            n = 32
        mp = ["Pneu"] * (len(prof) - 1)
        mp[len(prof) - 6] = "Lueur"  # liseré du flanc à la couleur du côté (lumineux) : l'équipe se lit aussi aux roues
    else:
        prof = [(-h, Rr), (-h, R - .08), (-h + .06, R), (h - .06, R), (h, R - .08), (h, Rr)]
        mp = ["Pneu"] * (len(prof) - 1)
    tour(bm, prof, n, mp, .022 if crampons else 0)
    # jante : tambour, rebord chanfreiné (reflet net), voile en retrait (sombre) pour que les branches ressortent
    jp = [(-h + .03, Rr - .03), (h - .03, Rr - .03), (h - .008, Rr - .012), (h - .004, Rr - .035), (h - .02, Rr - .05),
          (h - .12, Rr - .07), (h - .15, .1), (h - .15, 0.001)]
    jm = ["Jante", "Jante", "Jante", "Jante", "Carbone", "Carbone", "Carbone"]
    if d:
        jp = [(-h + .03, Rr - .03), (h - .02, Rr - .03), (h - .03, Rr - .08), (h - .15, .001)]
        jm = ["Jante", "Jante", "Carbone"]
    tour(bm, jp, n, jm)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    o = piece(nom, bm, None, 40)
    parts = [o]
    xb = h - .06
    creux = .045 if d == 0 else 0  # voile concave : le moyeu est en retrait, les branches plongent vers lui
    # disque de frein (vu entre les branches)
    parts.append(cylindre(nom + "_d", (h - .2, 0, 0), (h - .17, 0, 0), Rr * .8, "Jante", 20 if d == 0 else 8))
    # branches selon le style : effilées vers le moyeu et creusées
    def branche(a, larg, ep, r0, r1, vrille=0):
        b = boite(nom + "_b", (xb, 0, 0), (ep, larg, r1 - r0), "Jante", (0, 0, 0), .01 if d == 0 else 0, 1)
        appliquer(b)
        me = b.data
        for v in me.vertices:
            v.co.z += (r0 + r1) / 2
            u = min(1, max(0, (v.co.z - r0) / max(1e-3, r1 - r0)))
            v.co.y *= .7 + .5 * u
            v.co.x -= creux * (1 - u) ** 1.5
        me.transform(Matrix.Rotation(math.radians(vrille), 4, "Z") if vrille else Matrix.Identity(4))
        me.transform(Matrix.Rotation(a, 4, "X"))
        b.location = (0, 0, 0)
        parts.append(b)
        # boite() pose la position : la remettre au moyeu
        for v in me.vertices:
            v.co.x += xb
        return b

    if style == "etoile5":
        for k in range(5):
            branche(2 * math.pi * k / 5, .095, .05, .06, Rr - .035)
    elif style == "double6":
        for k in range(5):
            for e in (-.12, .12):
                branche(2 * math.pi * k / 5 + e, .048, .045, .07, Rr - .035)
    elif style == "turbine":
        for k in range(6 if d == 0 else 5):
            branche(2 * math.pi * k / (6 if d == 0 else 5), .08, .035, .06, Rr - .035, 28)
    elif style == "beadlock":
        for k in range(6):
            branche(2 * math.pi * k / 6, .12, .06, .06, Rr - .06)
        if d == 0:
            for k in range(8):
                a = 2 * math.pi * k / 8
                parts.append(cylindre(nom + "_v", (h - .02, math.cos(a) * (Rr - .02), math.sin(a) * (Rr - .02)),
                                      (h + .005, math.cos(a) * (Rr - .02), math.sin(a) * (Rr - .02)), .014, "Carbone", 6))
    elif style == "plein":
        parts.append(cylindre(nom + "_p", (xb - .02, 0, 0), (xb + .015, 0, 0), Rr - .05, "Jante", n, Rr - .09))
        for k in range(3):
            branche(2 * math.pi * k / 3, .06, .03, .1, Rr - .1, 0)
    # cache-moyeu à la troisième couleur et écrous
    xm = xb - creux
    parts.append(cylindre(nom + "_m", (xm - .02, 0, 0), (xm + .035, 0, 0), .075, "Accent", 16 if d == 0 else 8, .05))
    if d == 0:
        for k in range(5):
            a = 2 * math.pi * (k + .5) / 5
            parts.append(cylindre(nom + "_e", (xm - .01, math.cos(a) * .1, math.sin(a) * .1), (xm + .022, math.cos(a) * .1, math.sin(a) * .1),
                                  .014, "Jante", 6))
    for p in parts[1:]:
        appliquer(p)
    with bpy.context.temp_override(active_object=o, selected_editable_objects=parts, selected_objects=parts):
        bpy.ops.object.join()
    if s < 0:
        # roue gauche = roue droite en miroir (normales recalculées par l'angle de lissage)
        with bpy.context.temp_override(object=o, active_object=o):
            bpy.ops.mesh.customdata_custom_splitnormals_clear()
        bm = bmesh.new()
        bm.from_mesh(o.data)
        bmesh.ops.scale(bm, vec=(-1, 1, 1), verts=bm.verts)
        bmesh.ops.reverse_faces(bm, faces=bm.faces)
        bm.to_mesh(o.data)
        bm.free()
    o.location = (x, y, R)
    return o


# ---------------------------------------------------------------- les six voitures

def peinture(regles):
    """Livrée par règles : liste de (fonction(étiquette, place, t, n) -> bool, matériau) ; sinon Carrosserie.
    Bas de caisse et dessous toujours en noir."""
    def p(l, pl, cote, t, n):
        if l == "bas" or (l == "coinb" and pl < .5) or n.z < -.6:
            return "Noir"
        for f, m in regles:
            if f(l, pl, t, n):
                return m
        return "Carrosserie"
    return p


def habitacle(pavillon, montants=(), bas="Noir"):
    """Peinture d'une cabine : vitres sur les flancs et le pare-brise, arceau de toit (coins hauts) à la carrosserie,
    pavillon (dessus plat) au matériau donné, montants B noirs aux t indiqués."""
    def p(l, pl, cote, t, n):
        if l == "bout":
            return "Carrosserie"
        if l in ("bas", "coinb"):
            return bas
        if l == "coinh":
            return "Carrosserie"
        if l == "dessus" and n.z > .93:
            return pavillon
        if l == "flanc":
            for (a, b) in montants:
                if a <= t <= b:
                    return "Noir"
            if pl < .2:
                return "Carrosserie"
        return "Vitre"
    return p


def cles(*kv):
    return list(kv)


def prof_de(sp):
    """Profil de la coque (hl, z0, z1, rb, rt, ks, ai) : avec des hanches (élargissement en ellipse au droit de chaque roue,
    pour que les ailes couvrent le pneu) et des bosses d'aile assez hautes pour couvrir le passage de roue, sauf si la
    voiture n'a pas de passages (grillon) ou a ses propres élargisseurs (bison)."""
    y0, y1 = sp["y"]
    roues = []
    if sp.get("puits", True) and not sp.get("elargisseurs"):
        for yw in (sp["yav"], sp["yar"]):
            tw = (yw - y0) / (y1 - y0)
            hl_w = courbe(tw, sp["hl"])
            z1_w = courbe(tw, sp["z1"])
            hanche = max(0.0, sp["voie"] + sp["w"] / 2 + .02 - hl_w)
            sig = (sp["R"] + .42) / (y1 - y0)
            # bosse : assez haute partout au-dessus du passage de roue (cercle de rayon R + 0,08 centré à R + 0,02, voir
            # construire), avec 10 cm de marge, en tenant compte de la chute du capot devant et derrière la roue
            bosse, rc = .06, sp["R"] + .08
            for k in range(-8, 9):
                dy = rc * k / 8.5
                t = tw + dy / (y1 - y0)
                if not 0 <= t <= 1:
                    continue
                g = math.exp(-((t - tw) / sig) ** 2 * 1.6)
                haut = sp["R"] + .02 + math.sqrt(max(0, rc * rc - dy * dy)) + .1
                bosse = max(bosse, (haut - courbe(t, sp["z1"])) / max(g, .35) / .92)
            roues.append((tw, sig, hanche, bosse))

    def prof(t):
        hl = courbe(t, sp["hl"])
        ai = 0.0
        for tw, sig, hanche, bosse in roues:
            g = math.exp(-((t - tw) / sig) ** 2 * 1.6)
            hl += hanche * g
            ai = max(ai, bosse * g)
        # passe 2 : arêtes plus nettes (rayons de coin réduits : chanfrein serré, reflet fin et franc au lieu d'un arrondi mou)
        return (hl, courbe(t, sp["z0"]), courbe(t, sp["z1"]), courbe(t, sp["rb"]) * ARETE_B, courbe(t, sp["rt"]) * ARETE_H,
                courbe(t, sp["ks"]), ai)
    return prof


SPECS = {}
# rayons des coins bas et hauts de la coque, en fraction des valeurs des fiches (passe 2 : arêtes plus franches)
ARETE_B, ARETE_H = .7, .6

# 1. LAME : coupé bas en coin, capot très long, petite cabine reculée, aileron bas
SPECS["lame"] = dict(
    y=(-2.3, 2.35), hl=cles((0, .93), (.06, 1.01), (.25, 1.07), (.75, 1.05), (.93, .97), (1, .78)),
    z0=cles((0, .42), (.08, .3), (.92, .3), (1, .36)), z1=cles((0, .8), (.07, .9), (.3, .92), (.55, .86), (.85, .68), (1, .48)),
    rb=.17, rt=cles((0, .22), (1, .15)), ks=.9,
    cab=dict(y=(-1.4, .55), hl=cles((0, .64), (.4, .74), (1, .64)), z0=.72, z1=cles((0, .92), (.25, 1.3), (.6, 1.34), (1, .9)),
             rb=.1, rt=.22, ks=.78, pav="Club", montants=((.48, .54),)),
    R=.5, w=.4, voie=.94, yav=1.45, yar=-1.5, jante="turbine",
    livree=[(lambda l, p, t, n: l == "dessus" and p > .5 and .03 < t < .97, "Club"),
            (lambda l, p, t, n: l == "flanc" and .5 < p < .75 and .12 < t < .9, "Accent")],
)

# 2. COMETE : fastback, toit qui file jusqu'à la queue, becquet intégré
SPECS["comete"] = dict(
    y=(-2.25, 2.3), hl=cles((0, .9), (.08, 1.02), (.3, 1.06), (.7, 1.04), (.92, .95), (1, .8)),
    z0=cles((0, .44), (.08, .34), (.92, .34), (1, .4)), z1=cles((0, .92), (.1, .98), (.4, 1.0), (.8, .84), (1, .62)),
    rb=.2, rt=cles((0, .26), (1, .2)), ks=.9,
    cab=dict(y=(-2.05, .6), hl=cles((0, .58), (.45, .8), (1, .7)), z0=.84, z1=cles((0, 1.0), (.2, 1.22), (.6, 1.5), (.78, 1.5), (1, 1.0)),
             rb=.1, rt=.26, ks=.8, pav="Club", montants=((.62, .67),)),
    R=.52, w=.4, voie=.92, yav=1.4, yar=-1.42, jante="etoile5",
    livree=[(lambda l, p, t, n: l == "flanc" and p > .5 and .25 < t < .95, "Club"),
            (lambda l, p, t, n: l == "coinh" and p < .3 and t > .55, "Accent")],
)

# 3. GRILLON : buggy, coque étroite et haute, roues à nu, arceau, gros aileron perché
SPECS["grillon"] = dict(
    y=(-1.75, 1.95), hl=cles((0, .56), (.2, .68), (.7, .66), (1, .42)),
    z0=cles((0, .62), (.5, .56), (1, .64)), z1=cles((0, 1.05), (.3, 1.08), (.6, 1.0), (.95, .86), (1, .78)),
    rb=.16, rt=.2, ks=.86, cab=None, puits=False,
    R=.6, w=.44, voie=.93, yav=1.5, yar=-1.42, jante="beadlock", crampons=True,
    livree=[(lambda l, p, t, n: l == "dessus" and p > .6 and t > .55, "Club"),
            (lambda l, p, t, n: l == "flanc" and p < .5 and .2 < t < .8, "Accent")],
)

# 4. BISON : pick-up court, carré, benne, élargisseurs, arceau à projecteurs ; passe 2 : caisse et cabine abaissées (hauteur
#    totale 1,8 m au lieu de 2,1 m, cabine 1,62 m, garde au sol 0,37 m, roues de 0,5 m comme les autres), même empattement que les autres, pour une famille de gabarits cohérente
SPECS["bison"] = dict(
    y=(-2.25, 2.25), hl=cles((0, .98), (.06, 1.06), (.94, 1.06), (1, .95)),
    z0=cles((0, .42), (.06, .37), (.94, .37), (1, .44)), z1=cles((0, .96), (.06, 1.03), (.55, 1.04), (.9, 1.02), (1, .86)),
    # passe 3 (jury : « camion en blocs » en gros plan) : coins de caisse deux fois plus ronds et flancs rentrants (ks), le reflet
    # du capot et des flancs tourne au lieu de casser sur une arête vive
    rb=.2, rt=.26, ks=.92, elargisseurs=True,
    cab=dict(y=(-.62, .78), hl=cles((0, .9), (1, .86)), z0=.92, z1=cles((0, 1.6), (.7, 1.62), (1, 1.4)),
             rb=.08, rt=.26, ks=.88, pav="Accent", montants=((.38, .46),)),
    R=.5, w=.46, voie=.98, yav=1.45, yar=-1.45, jante="beadlock", crampons=True,
    livree=[(lambda l, p, t, n: l == "flanc" and p < .5 and .1 < t < .9, "Club"),
            (lambda l, p, t, n: l == "dessus" and t > .68 and p > .5, "Club")],
)

# 5. VORTEX : hypercar, taille de guêpe, bulle vitrée avancée, aileron de requin, grande aile
SPECS["vortex"] = dict(
    y=(-2.35, 2.35), hl=cles((0, 1.0), (.1, 1.1), (.3, 1.08), (.5, .96), (.7, 1.08), (.88, 1.05), (1, .76)),
    z0=cles((0, .34), (.08, .28), (.92, .28), (1, .3)), z1=cles((0, .86), (.12, .9), (.3, .78), (.5, .74), (.75, .7), (.9, .56), (1, .38)),
    rb=.14, rt=cles((0, .22), (.5, .26), (1, .16)), ks=.88,
    cab=dict(y=(-.95, 1.05), hl=cles((0, .5), (.4, .66), (1, .5)), z0=.55, z1=cles((0, .86), (.3, 1.2), (.62, 1.2), (1, .66)),
             rb=.1, rt=.32, ks=.72, pav="Vitre", montants=()),
    R=.5, w=.42, voie=.96, yav=1.5, yar=-1.5, jante="double6",
    livree=[(lambda l, p, t, n: l == "dessus" and p > .66 and t < .45, "Club"),
            (lambda l, p, t, n: l == "flanc" and p > .5 and .38 < t < .62, "Accent"),
            (lambda l, p, t, n: l == "coinh" and t > .72, "Club")],
)

# 6. PUCE : compacte, courte et haute, hayon presque droit, becquet de toit
SPECS["puce"] = dict(
    y=(-1.95, 1.95), hl=cles((0, .96), (.08, 1.02), (.9, 1.02), (1, .9)),
    z0=cles((0, .4), (.08, .34), (.92, .34), (1, .4)), z1=cles((0, 1.0), (.1, 1.03), (.75, .98), (.92, .86), (1, .68)),
    rb=.22, rt=.24, ks=.93,
    cab=dict(y=(-1.86, .72), hl=cles((0, .82), (.5, .86), (1, .78)), z0=.9, z1=cles((0, 1.6), (.08, 1.7), (.72, 1.72), (1, 1.06)),
             rb=.1, rt=.24, ks=.86, pav="Accent", montants=((.48, .54),)),
    R=.47, w=.38, voie=.92, yav=1.3, yar=-1.32, jante="plein",
    livree=[(lambda l, p, t, n: l == "flanc" and .25 < p < .75 and .15 < t < .88, "Club")],
)


def details(nom, sp, d):
    """Pièces propres à chaque modèle : ailerons, prises d'air, phares, feux, néons, échappements."""
    hl, z0, z1, rb, rt, ks = prof_de(sp)(1)[:6]
    y0, y1 = sp["y"]
    L = y1 - y0
    Y = lambda t: y0 + L * t
    P = prof_de(sp)
    # néons de bas de caisse (couleur du côté) entre les roues
    for s in (-1, 1):
        hlm = P(.5)[0]
        if sp.get("puits", True):
            boite("Neon", (s * (hlm - .1), (sp["yav"] + sp["yar"]) / 2, P(.5)[1] + .02), (.05, sp["yav"] - sp["yar"] - 2 * sp["R"] - .3, .05), "Neon", biseau=0)

    # (les ailes font partie de la coque : hanches et bosses d'aile de prof_de, plus de bandeaux rapportés)
    if nom == "lame":
        boite("Aileron", (0, Y(.03), 1.08), (2.0, .42, .05), "Club", (6, 0, 0), .02, d)
        filet((0, Y(.03), 1.08), (2.0, .42, .05), (6, 0, 0))
        for x in (-.55, .55):
            boite("Pied", (x, Y(.06), .95), (.06, .22, .28), "Carbone", (-15, 0, 0), .015, d)
        for x in (-.98, .98):
            boite("Derive", (x, Y(.03), 1.04), (.04, .5, .18), "Carbone", (6, 0, 0), .012, d)
        boite("Diffuseur", (0, Y(.015), .36), (1.6, .3, .14), "Carbone", (0, 0, 0), .02, d)
        for x in (-.5, 0, .5):
            boite("Ailette", (x, Y(.02), .36), (.03, .32, .2), "Carbone", (0, 0, 0), .008, d)
        for x in (-.36, .36):
            boite("Ecope", (x, Y(.72), .9), (.26, .5, .06), "Carbone", (-6, 0, 0), .02, d)
        for x in (-1.0, 1.0):
            boite("Prise", (x * 1.02, Y(.32), .66), (.1, .5, .2), "Carbone", (0, 0, 0), .03, d)
        for x in (-.62, .62):
            phare("Phare", x, Y(.965), .5, .42, .06, .3, "Phares", (-18, 0, x * 18), d)
        phare("Feux", 0, Y(.006), .78, 1.6, .06, .14, "Feux", (0, 0, 0), d)
        boite("Lame", (0, Y(.99), .33), (1.5, .2, .04), "Lueur", biseau=.01, d=d)
        for i, x in enumerate((-.14, .14)):
            echappement(i, x, Y(.0) - .02, .48, .07, d)
    elif nom == "comete":
        boite("Becquet", (0, Y(.03), .99), (1.7, .3, .06), "Club", (-10, 0, 0), .02, d)
        filet((0, Y(.03), .99), (1.7, .3, .06), (-10, 0, 0))
        boite("Diffuseur", (0, Y(.015), .42), (1.5, .3, .16), "Carbone", (0, 0, 0), .02, d)
        for x in (-1.0, 1.0):
            boite("Ouie", (x * 1.04, Y(.7), .74), (.06, .4, .12), "Carbone", (0, 0, 0), .02, d)
            boite("Retro", (x * .82, Y(.66), 1.08), (.22, .1, .1), "Carbone", (0, 0, 0), .03, d)
        for x in (-.6, .6):
            phare("Phare", x * .92, Y(.962), .6, .42, .07, .3, "Phares", (-10, 0, x * 22), d)
        for x in (-.62, .62):
            phare("Feux", x, Y(.008), .84, .6, .07, .14, "Feux", (0, 0, 0), d)
        boite("Filet", (0, Y(.008), .84), (.5, .1, .03), "Lueur", biseau=0)
        for i, x in enumerate((-.7, -.56, .56, .7)):
            echappement(i, x, Y(0) - .02, .5, .055, d)
    elif nom == "grillon":
        yc = .1
        # habitacle ouvert : baquet, pare-brise, arceau
        boite("Baquet", (0, -.15, 1.05), (.7, .7, .5), "Carbone", (-8, 0, 0), .06, d)
        boite("Parebrise", (0, .75, 1.22), (1.0, .05, .34), "Vitre", (-28, 0, 0), .02, d)
        arc = [(-.6, -1.0, .95), (-.55, -.85, 1.85), (-.45, .1, 1.92), (-.6, .7, 1.12)]
        tube("Arceau", arc, .05, "Club", d)
        tube("Arceau", [(-x, y, z) for (x, y, z) in arc], .05, "Club", d)
        tube("Arceau", [(-.55, -.85, 1.85), (.55, -.85, 1.85)], .05, "Club", d)
        tube("Arceau", [(-.45, .1, 1.92), (.45, .1, 1.92)], .05, "Club", d)
        tube("Arceau", [(-.55, -.85, 1.85), (0, -1.55, 1.0), (.55, -.85, 1.85)], .04, "Club", d)
        # bras de suspension vers les moyeux
        for s in (-1, 1):
            for yy, R in ((sp["yav"], sp["R"]), (sp["yar"], sp["R"])):
                tube("Bras", [(s * .5, yy - .18, .72), (s * (sp["voie"] - .2), yy, R)], .035, "Carbone", d)
                tube("Bras", [(s * .5, yy + .18, .82), (s * (sp["voie"] - .2), yy, R + .06)], .035, "Carbone", d)
                cylindre("Amorti", (s * .42, yy, 1.0), (s * (sp["voie"] - .25), yy, R + .14), .05, "Accent", 10 if d == 0 else 6)
            # garde-boue arrière seulement : roues avant à nu
            arche("Garde", s * sp["voie"], sp["yar"], sp["R"], sp["R"] + .08, sp["w"] + .14, .06, "Carrosserie", 15, 165, d)
        # gros aileron perché
        boite("Aileron", (0, -1.75, 1.72), (1.9, .62, .06), "Club", (10, 0, 0), .02, d)
        filet((0, -1.75, 1.72), (1.9, .62, .06), (10, 0, 0))
        for x in (-.96, .96):
            boite("Flasque", (x, -1.75, 1.7), (.04, .7, .34), "Accent", (10, 0, 0), .012, d)
        for x in (-.4, .4):
            boite("Mat", (x, -1.62, 1.35), (.06, .14, .72), "Carbone", (-12, 0, 0), .015, d)
        # moteur arrière à nu, pare-chocs tubulaire, rampe de phares
        boite("Moteur", (0, -1.35, 1.08), (.8, .6, .36), "Carbone", (0, 0, 0), .05, d)
        tube("Parechoc", [(-.55, 2.05, .7), (-.35, 2.18, .58), (.35, 2.18, .58), (.55, 2.05, .7)], .04, "Carbone", d)
        for x in (-.22, .22):
            phare("Phare", x, 1.9, .9, .22, .1, .12, "Phares", (0, 0, 0), d)
        for x in (-.4, .4):
            phare("Feux", x, -1.76, .92, .18, .1, .1, "Feux", (0, 0, 0), d)
        boite("Filet", (0, 1.96, .76), (.5, .06, .03), "Lueur", biseau=0)
        for i, x in enumerate((-.2, .2)):
            echappement(i, x, -1.7, 1.28, .075, d, 25)
    elif nom == "bison":
        # benne : creusée dans la coque (booléen dans construire), couvre-benne, arceau à projecteurs
        tube("Arceau", [(-.92, -.72, .98), (-.82, -.72, 1.64), (.82, -.72, 1.64), (.92, -.72, .98)], .055, "Carbone", d)
        for x in (-.5, -.17, .17, .5):
            phare("Phare", x, -.66, 1.73, .24, .14, .12, "Phares", (0, 0, 0), d)
        # couvre-benne souple tendu un peu sous les ridelles (le trou noir de la benne vide disparaît), avec sa barre de fixation
        boite("Couvre", (0, -1.5, .93), (1.74, 1.42, .05), "Noir", (0, 0, 0), .02, d)
        boite("Barre_couvre", (0, -.82, .965), (1.74, .05, .04), "Jante", (0, 0, 0), .015, d)
        for s in (-1, 1):
            for yy in (sp["yav"], sp["yar"]):
                arche("Elargisseur", s * (1.04), yy, sp["R"], sp["R"] + .1, .2, .07, "Carbone", 5, 175, d, .05 * s)
            # bas de caisse continu entre les élargisseurs (au lieu d'un marchepied isolé) : il pose la caisse au sol
            boite("Bas_de_caisse", (s * 1.03, 0, .43), (.16, 1.72, .16), "Carbone", (0, 0, 0), .05, d)
            boite("Marchepied", (s * 1.11, .1, .38), (.1, 1.1, .04), "Jante", (0, 0, 0), .015, d)
            boite("Retro", (s * .98, .72, 1.2), (.12, .12, .2), "Carbone", (0, 0, 0), .04, d)
            # feux de gabarit : petite diode à l'avant de chaque flanc
            boite("Gabarit", (s * 1.065, 2.02, .78), (.02, .12, .04), "Phares", (0, 0, 0), 0)
            boite("Gabarit", (s * 1.065, -2.05, .8), (.02, .12, .04), "Feux", (0, 0, 0), 0)
        # pare-chocs arrondis (biseau large), sabot alu sous l'avant, diffuseur à ailettes à l'arrière
        boite("Parechoc", (0, 2.2, .5), (2.06, .26, .24), "Carbone", (0, 0, 0), .1, d)
        boite("Sabot", (0, 2.2, .34), (1.2, .3, .05), "Jante", (-14, 0, 0), .02, d)
        boite("Parechoc", (0, -2.2, .55), (2.06, .22, .2), "Carbone", (0, 0, 0), .09, d)
        boite("Diffuseur", (0, -2.18, .36), (1.5, .34, .14), "Carbone", (0, 0, 0), .03, d)
        for x in (-.54, -.18, .18, .54):
            boite("Ailette", (x, -2.2, .37), (.03, .36, .18), "Carbone", (0, 0, 0), .008, d)
        boite("Calandre", (0, 2.215, .76), (1.3, .06, .26), "Carbone", (0, 0, 0), .03, d)
        for x in (-.3, 0, .3):
            boite("Barre", (x, 2.235, .76), (.24, .04, .04), "Lueur", biseau=0)
        # rampe de feu de jour au-dessus de la calandre, phares cerclés aux coins
        boite("Feu_de_jour", (0, 2.25, .865), (1.2, .03, .025), "Phares", (0, 0, 0), 0)
        for x in (-.82, .82):
            phare("Phare", x, 2.21, .76, .34, .2, .1, "Phares", (0, 0, 0), d)
            phare("Feux", x, -2.235, .76, .16, .34, .06, "Feux", (0, 0, 0), d)
        # barre de feux arrière sur toute la largeur du hayon, filet du club au-dessus, feu stop haut sur la cabine
        boite("Barre_feux", (0, -2.25, .82), (1.3, .02, .045), "Feux", (0, 0, 0), 0)
        boite("Filet_club", (0, -2.252, .9), (1.3, .015, .02), "Ecusson", (0, 0, 0), 0)
        boite("Stop", (0, -.63, 1.56), (.5, .03, .04), "Feux", (0, 0, 0), 0)
        for i, x in enumerate((-.75,)):
            echappement(i, x, -2.28, .42, .07, d)
    elif nom == "vortex":
        # aileron de requin, ailes, prises d'air, phares en lame
        bm = bmesh.new()
        prof = [(-.95, 1.12), (-2.2, .92), (-2.3, .82), (-1.0, .86)]
        vs = [bm.verts.new((x, y, z)) for (y, z) in prof for x in (-.025, .025)]
        for a, b, c, e in ((0, 2, 4, 6),):
            pass
        g = [vs[i] for i in (0, 2, 4, 6)]
        dr = [vs[i] for i in (1, 3, 5, 7)]
        bm.faces.new(list(reversed(g)))
        bm.faces.new(dr)
        for i in range(4):
            j = (i + 1) % 4
            bm.faces.new((g[i], g[j], dr[j], dr[i]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        o = piece("Requin", bm, "Club", 30)
        b = o.modifiers.new("Biseau", "BEVEL")
        b.width = .012
        b.segments = 2 if d == 0 else 1
        b.harden_normals = True
        boite("Aile", (0, -2.2, 1.28), (2.15, .48, .05), "Club", (8, 0, 0), .02, d)
        filet((0, -2.2, 1.28), (2.15, .48, .05), (8, 0, 0))
        for x in (-1.06, 1.06):
            boite("Flasque", (x, -2.2, 1.18), (.04, .58, .38), "Carbone", (8, 0, 0), .012, d)
        for x in (-.35, .35):
            tube("Col", [(x, -1.86, .82), (x, -2.0, 1.2), (x, -2.16, 1.24)], .03, "Carbone", d)
        boite("Diffuseur", (0, -2.3, .34), (1.9, .4, .2), "Carbone", (0, 0, 0), .02, d)
        for x in (-.7, -.35, 0, .35, .7):
            boite("Ailette", (x, -2.3, .36), (.03, .42, .26), "Carbone", (0, 0, 0), .008, d)
        for s in (-1, 1):
            boite("Prise", (s * .99, -.2, .62), (.14, .7, .26), "Carbone", (0, 0, s * 6), .05, d)
            phare("Phare", s * .6, 2.2, .44, .46, .07, .1, "Phares", (-20, 0, s * 26), d)
            boite("Retro", (s * .72, .65, .93), (.2, .08, .08), "Carbone", (0, 0, 0), .025, d)
        phare("Feux", 0, -2.345, .8, 1.9, .05, .06, "Feux", (0, 0, 0), d)
        boite("Filet", (0, 2.3, .3), (1.2, .1, .03), "Lueur", biseau=0)
        echappement(0, 0, -2.34, .56, .09, d)
    elif nom == "puce":
        boite("Becquet", (0, -1.8, 1.66), (1.5, .34, .05), "Club", (-6, 0, 0), .02, d)
        filet((0, -1.8, 1.66), (1.5, .34, .05), (-6, 0, 0))
        boite("Diffuseur", (0, -1.94, .42), (1.4, .16, .14), "Carbone", (0, 0, 0), .02, d)
        for s in (-1, 1):
            cylindre("Phare", (s * .62, 1.82, .76), (s * .62, 1.94, .76), .15, "Phares", 16 if d == 0 else 8)
            cylindre("Cerclage", (s * .62, 1.8, .76), (s * .62, 1.9, .76), .18, "Carbone", 16 if d == 0 else 8)
            phare("Feux", s * .78, -1.94, 1.0, .16, .34, .06, "Feux", (0, 0, 0), d)
            boite("Retro", (s * .92, .52, 1.12), (.18, .1, .12), "Carbone", (0, 0, 0), .03, d)
            boite("Bavette", (s * 1.0, -.0, .5), (.06, 1.2, .1), "Accent", (0, 0, 0), .02, d)
        boite("Calandre", (0, 1.94, .58), (.8, .06, .16), "Carbone", (0, 0, 0), .02, d)
        boite("Filet", (0, 1.965, .58), (.6, .02, .03), "Lueur", biseau=0)
        echappement(0, .55, -1.98, .42, .065, d)


def construire(nom, d):
    """Une voiture à un niveau de détail : coque, cabine, détails, roues ; renvoie (carrosserie, roues)."""
    sp = SPECS[nom]
    avant = set(scene().objects)
    n = 34 if d == 0 else 18
    y0, y1 = sp["y"]
    coque = lofter("Coque", y0, y1, n, prof_de(sp), peinture(sp["livree"]), d)
    COQUE[0] = None
    if sp.get("puits", True) or nom == "bison":
        # passages de roue et benne creusés par booléen ; le creux prend le noir du coupeur
        coupe = []
        for s in (-1, 1):
            for yy in (sp["yav"], sp["yar"]):
                if not sp.get("puits", True):
                    continue
                # LOD1 : passage un peu plus bas (sa coque plus grossière suit moins bien la bosse d'aile)
                zc = sp["R"] + (.02 if d == 0 else -.03)
                c = cylindre("Puits", (s * (sp["voie"] - sp["w"] / 2 - .07), yy, zc), (s * 2, yy, zc),
                             sp["R"] + .08, "Noir", 32 if d == 0 else 16)
                coupe.append(c)
        if nom == "bison":
            coupe.append(boite("Benne", (0, -1.46, 1.38), (1.8, 1.55, 1.2), "Carbone", biseau=0))
        for c in coupe:
            appliquer(c)
            m = coque.modifiers.new("Coupe", "BOOLEAN")
            m.operation = "DIFFERENCE"
            m.solver = "EXACT"
            m.object = c
            m.material_mode = "TRANSFER"
            appliquer(coque)
            bpy.data.objects.remove(c)
    if sp.get("cab"):
        c = sp["cab"]
        pc = lambda t: (courbe(t, c["hl"]), courbe(t, c["z0"]), courbe(t, c["z1"]), courbe(t, c["rb"]), courbe(t, c["rt"]) * .75, courbe(t, c["ks"]))
        lofter("Cabine", c["y"][0], c["y"][1], 12 if d == 0 else 7, pc, habitacle(c["pav"], c["montants"]), d, 40)
    bpy.context.view_layer.update()
    COQUE[0] = coque
    details(nom, sp, d)
    COQUE[0] = None
    corps = [o for o in scene().objects if o not in avant and o.type == "MESH"]
    for o in corps:
        appliquer(o)
    # écusson du club : lancer de rayon sur la coque et la cabine (déjà pleines), avant l'assemblage
    bpy.context.view_layer.update()
    cible, cerclage = coque, "Accent"
    if sp.get("cab"):
        cab = [o for o in corps if o.name.startswith("Cabine")]
        ys = ECUSSON_Y.get(nom, 0)
        if cab and sp["cab"]["y"][0] < ys < sp["cab"]["y"][1] and sp["cab"]["pav"] != "Vitre":
            cible = cab[0]
            cerclage = "Club" if sp["cab"]["pav"] == "Accent" else "Accent"
    for o in ecusson(cible, nom, d, cerclage):
        appliquer(o)
        corps.append(o)
    with bpy.context.temp_override(active_object=coque, selected_editable_objects=corps, selected_objects=corps):
        bpy.ops.object.join()
    with bpy.context.temp_override(object=coque, active_object=coque):
        bpy.ops.object.material_slot_remove_unused()
    coque.name = "Carrosserie_LOD%d" % d
    roues = []
    for k, x, y in (("AG", -1, sp["yav"]), ("AD", 1, sp["yav"]), ("RG", -1, sp["yar"]), ("RD", 1, sp["yar"])):
        r = roue("Roue_%s_LOD%d" % (k, d), x * sp["voie"], y, sp["R"], sp["w"], sp["jante"], d, sp.get("crampons", False))
        with bpy.context.temp_override(object=r, active_object=r):
            bpy.ops.object.material_slot_remove_unused()
        roues.append(r)
    return coque, roues


def nettoyer(o):
    bm = bmesh.new()
    bm.from_mesh(o.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.0001)
    bmesh.ops.dissolve_degenerate(bm, dist=.0001, edges=bm.edges)
    bm.to_mesh(o.data)
    bm.free()


def uv_metres(o):
    """UV en mètres par projection sur la face dominante (boîte) : le stade y pose le carbone sergé et les paillettes de la
    peinture (Stade3D.Effets.cs, TextureCarbone / TexturePaillettes, répétées par mètre)."""
    bm = bmesh.new()
    bm.from_mesh(o.data)
    uv = bm.loops.layers.uv.verify()
    for f in bm.faces:
        n = f.normal
        ax = max(range(3), key=lambda i: abs(n[i]))
        a, b = ((1, 2), (0, 2), (0, 1))[ax]
        for l in f.loops:
            l[uv].uv = (l.vert.co[a], l.vert.co[b])
    bm.to_mesh(o.data)
    bm.free()


def apercu_finition():
    """Rendus de contrôle seulement (après l'export) : peinture vernie à paillettes, carbone sergé, comme les matériaux du stade."""
    import numpy as np
    N, S = 64, 8
    px = np.zeros((N, N, 4), np.float32)
    for y in range(N):
        for x in range(N):
            cx, cy = x // S, y // S
            horiz = ((cx + cy) & 3) < 2
            f = ((y % S) + .5) / S if horiz else ((x % S) + .5) / S
            k = (1 if horiz else .72) * (.62 + .38 * math.sin(f * math.pi))
            px[y, x] = (k, k, k, 1)
    img = bpy.data.images.new("Carbone", N, N)
    img.pixels[:] = px.ravel().tolist()
    for nom in ("Carrosserie", "Club", "Accent"):
        b = bpy.data.materials[nom].node_tree.nodes["Principled BSDF"]
        b.inputs["Roughness"].default_value = .14
        b.inputs["Metallic"].default_value = .12 if nom == "Carrosserie" else .35  # comme le jeu : peu de métal, la teinte du côté reste franche
        b.inputs["Coat Weight"].default_value = 1
        b.inputs["Coat Roughness"].default_value = .03
    m = bpy.data.materials["Carbone"]
    nt = m.node_tree
    b = nt.nodes["Principled BSDF"]
    t = nt.nodes.new("ShaderNodeTexImage")
    t.image = img
    t.interpolation = "Linear"
    mp = nt.nodes.new("ShaderNodeMapping")
    mp.inputs["Scale"].default_value = (3.5, 3.5, 1)
    uvn = nt.nodes.new("ShaderNodeUVMap")
    nt.links.new(uvn.outputs["UV"], mp.inputs["Vector"])
    nt.links.new(mp.outputs["Vector"], t.inputs["Vector"])
    mix = nt.nodes.new("ShaderNodeMixRGB")
    mix.blend_type = "MULTIPLY"
    mix.inputs["Fac"].default_value = 1
    mix.inputs["Color1"].default_value = (.026, .028, .034, 1)
    nt.links.new(t.outputs["Color"], mix.inputs["Color2"])
    nt.links.new(mix.outputs["Color"], b.inputs["Base Color"])
    b.inputs["Roughness"].default_value = .2
    b.inputs["Metallic"].default_value = .4
    b.inputs["Coat Weight"].default_value = 1
    b.inputs["Coat Roughness"].default_value = .03
    j = bpy.data.materials["Jante"].node_tree.nodes["Principled BSDF"]
    j.inputs["Roughness"].default_value = .14


def triangles(o):
    return sum(len(p.vertices) - 2 for p in o.data.polygons)


def studio():
    sc = scene()
    w = bpy.data.worlds.new("Monde")
    sc.world = w
    w.use_nodes = True
    w.node_tree.nodes["Background"].inputs["Color"].default_value = (.05, .06, .08, 1)
    w.node_tree.nodes["Background"].inputs["Strength"].default_value = .5
    bpy.ops.mesh.primitive_plane_add(size=40)
    sol = bpy.context.object
    sol.name = "Sol"
    m = bpy.data.materials.new("Sol")
    m.use_nodes = True
    m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (.06, .065, .075, 1)
    m.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = .55
    sol.data.materials.append(m)

    def lampe(nom, pos, e, taille):
        l = bpy.data.lights.new(nom, "AREA")
        l.energy = e
        l.size = taille
        o = bpy.data.objects.new(nom, l)
        sc.collection.objects.link(o)
        o.location = pos
        o.rotation_euler = (Vector((0, 0, .8)) - Vector(pos)).to_track_quat("-Z", "Y").to_euler()

    lampe("Cle", (5, 5, 6), 2400, 3)
    lampe("Remplissage", (-6, 3, 3), 700, 4)
    lampe("Contre", (0, -7, 4), 1600, 3)
    lampe("Plafond", (0, 0, 7), 900, 6)  # grand softbox : long reflet sur le capot et le toit, comme un studio auto
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
    sc.collection.objects.link(cam)
    sc.camera = cam
    sc.render.engine = "CYCLES"
    rapide = os.environ.get("RAPIDE")
    sc.cycles.samples = 24 if rapide else 64
    sc.cycles.use_denoising = True
    try:
        sc.cycles.denoiser = "OPENIMAGEDENOISE"
    except Exception:
        sc.cycles.use_denoising = False
    sc.cycles.max_bounces = 6
    sc.render.resolution_x, sc.render.resolution_y = (700, 434) if rapide else (1000, 620)
    sc.view_settings.view_transform = "AgX"
    try:
        sc.view_settings.look = "AgX - Medium High Contrast"
    except Exception:
        pass
    return cam


def rendre(cam, pos, chemin, lens=55, cible=(0, 0, .7)):
    cam.location = pos
    cam.rotation_euler = (Vector(cible) - Vector(pos)).to_track_quat("-Z", "Y").to_euler()
    cam.data.lens = lens
    scene().render.filepath = chemin
    bpy.ops.render.render(write_still=True)
    print("rendu", chemin)


def exporter(nom):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    materiaux()
    bilan = {}
    for d in (0, 1):
        coque, roues = construire(nom, d)
        objs = [coque] + roues
        for o in objs:
            nettoyer(o)
            uv_metres(o)
        bilan[d] = (triangles(coque), sum(triangles(r) for r in roues))
    chemin = os.path.join(SORTIE, "Voiture_%s.fbx" % nom.capitalize())
    bpy.ops.export_scene.fbx(filepath=chemin, use_selection=False, object_types={"MESH", "EMPTY"}, apply_unit_scale=True,
                             apply_scale_options="FBX_SCALE_UNITS", axis_forward="Z", axis_up="Y", bake_space_transform=True,
                             mesh_smooth_type="FACE", use_mesh_modifiers=True, add_leaf_bones=False, path_mode="STRIP")
    dims = [o for o in scene().objects if o.name.endswith("LOD0")]
    xs = [(o.matrix_world @ Vector(c)) for o in dims for c in o.bound_box]
    taille = tuple(round(max(v[i] for v in xs) - min(v[i] for v in xs), 2) for i in range(3))
    print("BILAN %s : LOD0 %d tris (coque %d + roues %d), LOD1 %d tris (coque %d + roues %d), taille %s, %s" % (
        nom, sum(bilan[0]), bilan[0][0], bilan[0][1], sum(bilan[1]), bilan[1][0], bilan[1][1], taille, chemin))
    if RENDUS:
        apercu_finition()
        cam = studio()
        lod1 = [o for o in scene().objects if o.name.endswith("LOD1")]
        for o in lod1:
            o.hide_render = True
        rendre(cam, (6.4, 7.2, 3.0), os.path.join(RENDUS, "%s_avant.png" % nom))
        rendre(cam, (-6.0, -7.0, 3.4), os.path.join(RENDUS, "%s_arriere.png" % nom))
        rendre(cam, (10.5, 0, 1.2), os.path.join(RENDUS, "%s_profil.png" % nom), 50, (0, 0, .8))
        rendre(cam, (.01, .5, 12), os.path.join(RENDUS, "%s_dessus.png" % nom), 50, (0, 0, 0))
        rendre(cam, (2.6, 3.4, .75), os.path.join(RENDUS, "%s_detail.png" % nom), 50, (.9, 1.6, .55))
        for o in lod1:
            o.hide_render = False
        for o in dims:
            o.hide_render = True
        rendre(cam, (6.4, 7.2, 3.0), os.path.join(RENDUS, "%s_lod1.png" % nom))


# côté orange des rendus de contrôle (les trois dernières voitures de l'alignement), comme Stade3D.PEINTURE (#FF8422) / EQ ;
# passe 3 : la livrée d'un club vert foncé côté orange devient graphite (LivreeNeutre), son vert ne reste que sur l'écusson
ORANGE = {"Carrosserie": (1.0, .235, .016), "Lueur": (1.0, .29, .03), "Neon": (1.0, .29, .03), "Club": (.033, .036, .045)}


def peindre_orange(objs):
    """Remplace sur ces objets les masques du côté par leur variante orange (matériaux copiés, suffixe _O)."""
    for n, c in ORANGE.items():
        if n + "_O" in bpy.data.materials:
            continue
        m = bpy.data.materials[n].copy()
        m.name = n + "_O"
        b = m.node_tree.nodes["Principled BSDF"]
        b.inputs["Base Color"].default_value = (*c, 1)
        if n in ("Lueur", "Neon"):
            b.inputs["Emission Color"].default_value = (*c, 1)
    for o in objs:
        if o.type != "MESH":
            continue
        for i, m in enumerate(o.data.materials):
            if m and m.name in ORANGE:
                o.data.materials[i] = bpy.data.materials[m.name + "_O"]


def ballon_apercu(loc):
    """Ballon du jeu pour l'échelle (1,45 m de rayon) : perle satiné, coutures fines sombres et liseré blanc chaud (comme
    Stade3D.Ballon.cs, cube gonflé en sphère : six panneaux)."""
    bpy.ops.mesh.primitive_cube_add(size=2, location=loc)
    balle = bpy.context.object
    sub = balle.modifiers.new("Sub", "SUBSURF")
    sub.levels = sub.render_levels = 5
    cast = balle.modifiers.new("Rond", "CAST")
    cast.factor = 1
    bpy.ops.object.shade_smooth()
    bpy.context.view_layer.update()
    balle.dimensions = (2.9, 2.9, 2.9)
    m = bpy.data.materials.new("BallonApercu")
    m.use_nodes = True
    nt = m.node_tree
    b = nt.nodes["Principled BSDF"]
    b.inputs["Roughness"].default_value = .45
    # coordonnées d'objet : distance au bord du panneau = 1 − max(|x|, |y|, |z|) hors de l'axe dominant (approché par
    # la médiane des trois valeurs absolues), couture sombre fine et liseré lumineux un peu en retrait
    tc = nt.nodes.new("ShaderNodeTexCoord")
    sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    nt.links.new(tc.outputs["Object"], sep.inputs["Vector"])
    ab = []
    for k in ("X", "Y", "Z"):
        a = nt.nodes.new("ShaderNodeMath")
        a.operation = "ABSOLUTE"
        nt.links.new(sep.outputs[k], a.inputs[0])
        ab.append(a)
    def op(o, x, y):
        n = nt.nodes.new("ShaderNodeMath")
        n.operation = o
        for i, v in enumerate((x, y)):
            if isinstance(v, (int, float)):
                n.inputs[i].default_value = v
            else:
                nt.links.new(v.outputs[0], n.inputs[i])
        return n
    mx = op("MAXIMUM", op("MAXIMUM", ab[0], ab[1]), ab[2])
    mn = op("MINIMUM", op("MINIMUM", ab[0], ab[1]), ab[2])
    somme = op("ADD", op("ADD", ab[0], ab[1]), ab[2])
    med = op("SUBTRACT", op("SUBTRACT", somme, mx), mn)
    # rapport médiane / max : proche de 1 sur une arête de panneau
    r = op("DIVIDE", med, mx)
    couture = op("GREATER_THAN", r, .955)
    lis = op("MULTIPLY", op("GREATER_THAN", r, .905), op("LESS_THAN", r, .925))
    mix = nt.nodes.new("ShaderNodeMix")
    mix.data_type = "RGBA"
    mix.inputs["A"].default_value = (.69, .7, .72, 1)  # perle (≈ 0,86 en sRGB)
    mix.inputs["B"].default_value = (.004, .005, .006, 1)
    nt.links.new(couture.outputs[0], mix.inputs["Factor"])
    nt.links.new(mix.outputs["Result"], b.inputs["Base Color"])
    b.inputs["Emission Color"].default_value = (1.05, .93, .76, 1)
    nt.links.new(lis.outputs[0], b.inputs["Emission Strength"])
    balle.data.materials.append(m)
    return balle


def alignement():
    """Rendus de contrôle : les six silhouettes côte à côte (LOD0) avec le ballon du jeu (1,45 m de rayon) pour l'échelle,
    de trois quarts face, puis de profil (chaque voiture tournée d'un quart de tour sur son pivot). Les trois premières au
    côté bleu, les trois dernières au côté orange (lisibilité des équipes)."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    materiaux()
    pivots = []
    for k, nom in enumerate(SPECS):
        avant = set(scene().objects)
        construire(nom, 0)
        piv = bpy.data.objects.new("Pivot_" + nom, None)
        scene().collection.objects.link(piv)
        neufs = [o for o in scene().objects if o not in avant and o.parent is None and o is not piv]
        for o in neufs:
            o.parent = piv
        if k >= 3:
            peindre_orange(neufs)
        piv.location.x = (k - 2.5) * 3.2
        pivots.append(piv)
    apercu_finition()
    cam = studio()
    scene().render.resolution_x, scene().render.resolution_y = 1600, 600
    # échelle commune : le ballon du jeu (1,45 m de rayon) au bout de la rangée
    balle = ballon_apercu((3.5 * 3.2, 0, 1.45))
    rendre(cam, (3, 24, 8), os.path.join(RENDUS, "alignement.png"), 30, (1.6, 0, .6))
    for k, piv in enumerate(pivots):
        piv.rotation_euler.z = math.radians(-90)
        piv.location.x = (k - 2.5) * 5.4
    balle.location.x = 3.5 * 5.4
    bpy.data.objects["Plafond"].data.energy = 3000
    bpy.data.objects["Plafond"].data.size = 20
    rendre(cam, (1.6, 40, 2.4), os.path.join(RENDUS, "alignement_profil.png"), 30, (1.6, 0, 1.1))


for nom in [n for n in (CHOIX or list(SPECS)) if n in SPECS]:
    exporter(nom)
if RENDUS and (not CHOIX or "alignement" in CHOIX):
    alignement()
