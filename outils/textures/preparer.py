# Matières CC0 du stade (passe 4). Sources : dossier hors dépôt avec manifeste.csv (Poly Haven, ambientCG, CC0 1.0).
# Rejouer : python3 -I outils/textures/preparer.py <sources> unity/Assets/Jeu/Textures/CC0 && python3 -I outils/textures/metas.py unity/Assets/Jeu/Textures
"""Prépare les matières CC0 du stade (passe 4) : redimensionne, neutralise, normalise et range sous unity/Assets/Jeu/Textures/CC0.
usage : python3 -I preparer.py <dossier_sources> <dossier_sortie>"""
import sys, os, json
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
from PIL import Image
import hdr

SRC, OUT = sys.argv[1], sys.argv[2]
stats = {}

def lin(a): return np.where(a <= .04045, a / 12.92, ((a + .055) / 1.055) ** 2.4)
def srgb(a): a = np.clip(a, 0, 1); return np.where(a <= .0031308, a * 12.92, 1.055 * a ** (1 / 2.4) - .055)
def charger(chemin, taille, mode='RGB'):
    im = Image.open(os.path.join(SRC, chemin)).convert(mode)
    if im.size[0] != taille: im = im.resize((taille, taille), Image.LANCZOS)
    return np.asarray(im).astype(np.float32) / 255.
def jpg(nom, a, q=88):
    os.makedirs(os.path.dirname(nom), exist_ok=True)
    a = np.clip(a * 255 + .5, 0, 255).astype(np.uint8)
    if a.ndim == 2: a = np.stack([a] * 3, -1)
    Image.fromarray(a, 'RGB').save(nom, quality=q, subsampling=0 if 'nor' in nom else 2)
def png(nom, a):
    os.makedirs(os.path.dirname(nom), exist_ok=True)
    Image.fromarray(np.clip(a * 255 + .5, 0, 255).astype(np.uint8), 'RGBA').save(nom)
LUM = np.array([.2126, .7152, .0722], np.float32)

def couleur(slug, a_srgb, neutre, nom):
    """Albédo : en linéaire, désaturé si neutre, moyenne de luminance ramenée à 0,5 (la teinte vient du matériau)."""
    l = lin(a_srgb)
    if neutre:
        y = l @ LUM; l = np.repeat(y[..., None], 3, -1)
    m = float((l @ LUM).mean()); l = l * (.5 / m)
    jpg(os.path.join(OUT, slug, nom + '_couleur.jpg'), srgb(l))
    return l

def metal_lisse(slug, rough, metal, nom):
    """MetallicGlossMap d'URP : R = métal, A = lissé (1 − rugosité) ramené à 1 au 99e centile ; _Smoothness du matériau = lissé voulu."""
    s = 1 - rough; q = float(np.percentile(s, 99)); s = np.clip(s / max(q, 1e-3), 0, 1)
    if np.isscalar(metal): metal = np.full(s.shape, metal, np.float32)
    a = np.stack([metal, metal, metal, s], -1)
    png(os.path.join(OUT, slug, nom + '_metal_lisse.png'), a)
    return float(s.mean())

def normales(slug, src, taille, nom, plat=None):
    n = charger(src, taille)
    if plat is not None:  # zones aplanies (trous de la tôle perforée pour la version pleine)
        n = n * (1 - plat[..., None]) + np.array([.5, .5, 1.], np.float32) * plat[..., None]
    jpg(os.path.join(OUT, slug, nom + '_nor_gl.jpg'), n, 92)

# ---------- pelouse : albédo de détail (linéaire, moyenne 0,5 : ×2 dans URP) et normales de détail, 2048
T = 2048
c = charger('Grass005/Grass005_2K-JPG_Color.jpg', T); ao = charger('Grass005/Grass005_2K-JPG_AmbientOcclusion.jpg', T, 'L')
l = lin(c) * (.35 + .65 * ao[..., None])
# surtout la luminance (brins clairs, creux sombres) ; un peu de teinte (brins jaunes ou plus verts), bornée : le bleu, très
# faible dans l'herbe, donnerait sinon des brins violets
y = l @ LUM; ry = y / y.mean()
rc = np.clip(l / np.maximum(y[..., None], 1e-4) / (l.reshape(-1, 3).mean(0) / y.mean()), .85, 1.15)
r = np.repeat(ry[..., None], 3, -1)  # gris : la teinte vient du gazon (essai avec la teinte : brins violets)
k = .8
d = .5 * (1 + k * (r - 1))
d = d * (.5 / d.reshape(-1, 3).mean(0))
jpg(os.path.join(OUT, 'Grass005', 'Grass005_detail.jpg'), np.clip(d, 0, 1), 85)
normales('Grass005', 'Grass005/Grass005_2K-JPG_NormalGL.jpg', 1024, 'Grass005')  # 1,5 mm par texel à la tuile de 1,5 m : 1024 suffit
stats['Grass005'] = {'detail_moy': float(d.mean())}

# ---------- matières du décor et des voitures, 1024
T = 1024
def matiere(slug, cfile, nfile, rfile, metal, neutre, nom=None, plat=None, trous=None):
    nom = nom or slug
    a = charger(cfile, T)
    if trous is not None:
        # trous de la tôle perforée : quasi noirs (on voit le vide derrière), sans reflet
        l = couleur(slug, a, neutre, nom + '_tmp'); os.remove(os.path.join(OUT, slug, nom + '_tmp_couleur.jpg'))
        l = l * (1 - trous[..., None] * .96); trous_pleins = trous
        jpg(os.path.join(OUT, slug, nom + '_couleur.jpg'), srgb(l))
    else:
        l = couleur(slug, a, neutre, nom)
    rough = charger(rfile, T, 'L')
    rough = np.asarray(Image.fromarray((rough * 255).astype(np.uint8)).resize((T // 2, T // 2), Image.LANCZOS)).astype(np.float32) / 255
    if trous is not None: trous = np.asarray(Image.fromarray((trous * 255).astype(np.uint8)).resize((T // 2, T // 2), Image.LANCZOS)).astype(np.float32) / 255
    if trous is not None: rough = rough * (1 - trous) + trous
    m = metal if trous is None else metal * (1 - trous)
    sm = metal_lisse(slug, rough, m, nom)
    normales(slug, nfile, T, nom, plat)
    stats[nom] = {'lisse_moy': round(sm, 3), 'lum_moy': round(float((l @ LUM).mean()), 3)}

matiere('concrete_floor_worn_001', 'concrete_floor_worn_001/concrete_floor_worn_001_diff_2k.jpg', 'concrete_floor_worn_001/concrete_floor_worn_001_nor_gl_2k.jpg',
        'concrete_floor_worn_001/concrete_floor_worn_001_rough_2k.jpg', 0., True, 'beton')
matiere('blue_metal_plate', 'blue_metal_plate/blue_metal_plate_diff_2k.jpg', 'blue_metal_plate/blue_metal_plate_nor_gl_2k.jpg',
        'blue_metal_plate/blue_metal_plate_rough_2k.jpg', 0., True, 'peint')
matiere('rubber_tiles', 'rubber_tiles/rubber_tiles_diff_2k.jpg', 'rubber_tiles/rubber_tiles_nor_gl_2k.jpg',
        'rubber_tiles/rubber_tiles_rough_2k.jpg', 0., True, 'caoutchouc')
matiere('Fabric004', 'Fabric004/Fabric004_2K-JPG_Color.jpg', 'Fabric004/Fabric004_2K-JPG_NormalGL.jpg',
        'Fabric004/Fabric004_2K-JPG_Roughness.jpg', .4, True, 'carbone')
op = charger('SheetMetal002/SheetMetal002_2K-JPG_Opacity.jpg', T, 'L')
trous = np.clip((1 - op), 0, 1)
# version pleine (galvanisé) : normales aplanies sur les trous et leur bord
from PIL import ImageFilter
P = 24  # filtre sur la tuile répétée : pas de bord de trou oublié à la couture
tp = np.pad(trous, P, mode='wrap')
bord = np.asarray(Image.fromarray((tp * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(17)).filter(ImageFilter.GaussianBlur(3))).astype(np.float32)[P:-P, P:-P] / 255
matiere('SheetMetal002', 'SheetMetal002/SheetMetal002_2K-JPG_Color.jpg', 'SheetMetal002/SheetMetal002_2K-JPG_NormalGL.jpg',
        'SheetMetal002/SheetMetal002_2K-JPG_Roughness.jpg', 1., True, 'galva', plat=bord)
matiere('SheetMetal002', 'SheetMetal002/SheetMetal002_2K-JPG_Color.jpg', 'SheetMetal002/SheetMetal002_2K-JPG_NormalGL.jpg',
        'SheetMetal002/SheetMetal002_2K-JPG_Roughness.jpg', 1., True, 'perfore', trous=trous)

# ---------- HDRI : 1024 × 512, moyenne de luminance ramenée à celle des reflets faits par le code
def ciel(slug, cible, desat=0., teinte=(1, 1, 1), nom=None):
    a = hdr.lire(os.path.join(SRC, slug, slug + '_2k.hdr'))
    H, W, _ = a.shape
    a = a.reshape(H // 2, 2, W // 2, 2, 3).mean((1, 3))
    y = a @ LUM
    a = a * (1 - desat) + y[..., None] * desat
    a = a * np.array(teinte, np.float32)
    # moyenne sur la sphère (poids cos de la latitude)
    lat = (np.arange(a.shape[0]) + .5) / a.shape[0] * np.pi - np.pi / 2
    w = np.cos(lat)[:, None]
    m = float(((a @ LUM) * w).sum() / (w.sum() * a.shape[1]))
    a = a * (cible / m)
    # points très brillants (lampadaires, soleil) plafonnés : pas d'étincelles au bloom sur les vernis miroir
    for _ in range(3):
        a = np.minimum(a, 40.)
        m = float(((a @ LUM) * w).sum() / (w.sum() * a.shape[1])); a = a * (cible / m)
    nom = nom or slug
    os.makedirs(os.path.join(OUT, slug), exist_ok=True)
    hdr.ecrire(os.path.join(OUT, slug, nom + '_1k.hdr'), a.astype(np.float32))
    stats[nom] = {'moy': cible, 'max': float(a.max())}
    # aperçu tonemappé
    if os.environ.get('APERCU'): Image.fromarray((srgb(a / (1 + a)) * 255).astype(np.uint8)).save(os.path.join(os.environ['APERCU'], 'apercu_' + nom + '.png'))

ciel('circus_arena', .2, desat=.75, teinte=(.95, 1, 1.08))
ciel('rooftop_night', .4)
ciel('studio_kontrast_04', .06, teinte=(1, .94, 1.08))
print(json.dumps(stats, indent=1))
