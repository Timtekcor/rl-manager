"""Écrit les .meta Unity des matières CC0 (réglages d'import ; ImportCC0.cs les impose aussi à l'import)."""
import sys, os, uuid
R = sys.argv[1]  # .../Assets/Jeu/Textures
def guid(): return uuid.uuid4().hex
DOSSIER = """fileFormatVersion: 2
guid: {g}
folderAsset: yes
DefaultImporter:
  externalObjects: {{}}
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""
TEX = """fileFormatVersion: 2
guid: {g}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 1
    sRGBTexture: {srgb}
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
    flipGreenChannel: 0
  isReadable: 0
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMipmapLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: {gen}
  cubemapConvolution: {conv}
  seamlessCubemap: {seam}
  textureFormat: 1
  maxTextureSize: {max}
  textureSettings:
    serializedVersion: 2
    filterMode: 2
    aniso: {aniso}
    mipBias: 0
    wrapU: {wrap}
    wrapV: {wrap}
    wrapW: {wrap}
  nPOTScale: 1
  lightmap: 0
  compressionQuality: 50
  spriteMode: 0
  spriteExtrude: 1
  spriteMeshType: 1
  alignment: 0
  spritePivot: {{x: 0.5, y: 0.5}}
  spritePixelsToUnits: 100
  spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
  spriteGenerateFallbackPhysicsShape: 1
  alphaUsage: {alpha}
  alphaIsTransparency: 0
  spriteTessellationDetail: -1
  textureType: {type}
  textureShape: {shape}
  singleChannelComponent: 0
  flipbookRows: 1
  flipbookColumns: 1
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  ignorePngGamma: 0
  applyGammaDecoding: 0
  swizzle: 50462976
  cookieLightType: 0
  platformSettings:
  - serializedVersion: 4
    buildTarget: DefaultTexturePlatform
    maxTextureSize: {max}
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 1
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    customData: 
    physicsShape: []
    bones: []
    spriteID: 
    internalID: 0
    vertices: []
    indices: 
    edges: []
    weights: []
    secondaryTextures: []
    spriteCustomMetadata:
      entries: []
    nameFileIdTable: {{}}
  mipmapLimitGroupName: CC0
  pSDRemoveMatte: 0
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""
def ecrire(chemin, texte):
    if os.path.exists(chemin):  # garder le guid existant
        for l in open(chemin):
            if l.startswith('guid: '): texte = texte.replace(texte.split('\n')[1], l.strip()); break
    open(chemin, 'w').write(texte)
for racine, dossiers, fichiers in os.walk(R):
    for d in dossiers: ecrire(os.path.join(racine, d) + '.meta', DOSSIER.format(g=guid()))
    for f in fichiers:
        if f.endswith('.meta'): continue
        p = os.path.join(racine, f)
        k = dict(g=guid(), srgb=1, gen=6, conv=0, seam=0, max=1024, aniso=8, wrap=0, alpha=1, type=0, shape=1)
        if f.endswith('.hdr'): k.update(srgb=0, conv=1, seam=1, max=256, aniso=0, wrap=1, alpha=0, shape=2)
        elif '_nor_gl' in f: k.update(srgb=0, type=1, alpha=0)
        elif '_metal_lisse' in f: k.update(srgb=0, max=512, alpha=1)
        elif '_detail' in f: k.update(srgb=0, max=2048, alpha=0, aniso=16)
        else: k.update(alpha=0)
        ecrire(p + '.meta', TEX.format(**k))
ecrire(R + '.meta', DOSSIER.format(g=guid()))
