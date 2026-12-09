using UnityEditor;
using UnityEngine;

namespace Kickdrive.Ecrans.Editeur
{
    /// <summary>
    /// Passe 4 : réglages d'import des matières CC0 du stade (Assets/Jeu/Textures/CC0, préparées par outils/textures/preparer.py),
    /// d'après le suffixe du nom de fichier (les .meta du dépôt portent déjà ces réglages ; ce script les impose à chaque import) :
    /// - *_couleur.jpg : albédo sRGB, 1024 ;
    /// - *_nor_gl.jpg : carte normale (OpenGL, vert vers le haut), linéaire, 1024 ;
    /// - *_metal_lisse.png : « MetallicGlossMap » d'URP (R = métal, A = lissé), linéaire, 512 ;
    /// - *_detail.jpg : albédo de détail de la pelouse, linéaire (moyenne 0,5, ×2 dans URP), 2048 ;
    /// - *.hdr : panorama HDR converti en cubemap (faces de 256), convolution spéculaire pour les surfaces mates, sans couture.
    /// Toutes en mipmaps trilinéaires répétées, dans le groupe de mipmaps « CC0 » (demi-résolution en Bas, Spectacle/Qualite.cs).
    /// </summary>
    public sealed class ImportCC0 : AssetPostprocessor
    {
        const string DOSSIER = "Assets/Jeu/Textures/CC0/";

        public override uint GetVersion() => 1;

        /// <summary>
        /// Crée le groupe de mipmaps « CC0 » s'il manque (ProjectSettings/QualitySettings.asset) : à l'ouverture de l'éditeur (hors
        /// import) et par Construire. Une texture importée avant reçoit déjà le nom du groupe et le suit dès qu'il existe.
        /// </summary>
        [InitializeOnLoadMethod]
        static void AuChargement() => EditorApplication.delayCall += Preparer;

        public static void Preparer()
        {
            if (!TextureMipmapLimitGroups.HasGroup(Spectacle.Qualite.GROUPE_CC0)) TextureMipmapLimitGroups.CreateGroup(Spectacle.Qualite.GROUPE_CC0);
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(DOSSIER, System.StringComparison.Ordinal)) return;
            var ti = (TextureImporter)assetImporter;
            string n = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            bool hdr = assetPath.EndsWith(".hdr", System.StringComparison.OrdinalIgnoreCase);
            ti.mipmapEnabled = true;
            ti.isReadable = false;
            ti.filterMode = FilterMode.Trilinear;
            ti.mipmapLimitGroupName = Spectacle.Qualite.GROUPE_CC0;
            ti.textureCompression = TextureImporterCompression.Compressed;
            if (hdr)
            {
                ti.textureType = TextureImporterType.Default;
                ti.textureShape = TextureImporterShape.TextureCube;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.maxTextureSize = 256;
                var s = new TextureImporterSettings(); ti.ReadTextureSettings(s);
                s.cubemapConvolution = TextureImporterCubemapConvolution.Specular;
                s.generateCubemap = TextureImporterGenerateCubemap.AutoCubemap;
                s.seamlessCubemap = true;
                ti.SetTextureSettings(s);
                return;
            }
            ti.textureShape = TextureImporterShape.Texture2D;
            ti.wrapMode = TextureWrapMode.Repeat;
            ti.anisoLevel = 8;
            if (n.EndsWith("_nor_gl", System.StringComparison.Ordinal))
            {
                ti.textureType = TextureImporterType.NormalMap;
                ti.sRGBTexture = false;
                ti.flipGreenChannel = false;
                ti.maxTextureSize = 1024;
            }
            else if (n.EndsWith("_metal_lisse", System.StringComparison.Ordinal))
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = false;
                ti.alphaSource = TextureImporterAlphaSource.FromInput;
                ti.alphaIsTransparency = false;
                ti.maxTextureSize = 512;
            }
            else if (n.EndsWith("_detail", System.StringComparison.Ordinal))
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = false;
                ti.alphaSource = TextureImporterAlphaSource.None;
                ti.anisoLevel = 16;
                ti.maxTextureSize = 2048;
            }
            else
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = true;
                ti.alphaSource = TextureImporterAlphaSource.None;
                ti.maxTextureSize = 1024;
            }
        }
    }
}
