using System;
using System.Collections.Generic;

namespace Kickdrive.Coeur.Partage
{
    /// <summary>
    /// P23 : petit filigrane « KICKDRIVE MANAGER » incrusté dans les pixels d'un clip GIF (police matricielle 5×7 dessinée pour le jeu,
    /// agrandie, avec une ombre d'un pixel pour rester lisible sur la pelouse comme sur la tribune). Pur C# : tourne sur un fil de fond.
    /// Les captures d'écran, elles, ont un filigrane dessiné par l'interface (police du jeu).
    /// </summary>
    public static class Filigrane
    {
        public const string TEXTE = "KICKDRIVE MANAGER";
        const int GL = 5, GH = 7;
        /// <summary>Glyphes 5×7 : 35 bits, ligne du haut en premier, bit de poids fort à gauche.</summary>
        static readonly Dictionary<char, long> GLYPHES = new Dictionary<char, long>();
        static Filigrane() { foreach (var (c, b) in new[] { ('A', 0x3A31FC631L), ('B', 0x7A31F463EL), ('C', 0x3A308422EL), ('D', 0x7A318C63EL), ('E', 0x7E10F421FL), ('F', 0x7E10F4210L), ('G', 0x3A30BC62FL), ('H', 0x4631FC631L), ('I', 0x38842108EL), ('J', 0x1C4210A4CL), ('K', 0x4654C5251L), ('L', 0x42108421FL), ('M', 0x4775AC631L), ('N', 0x4639ACE31L), ('O', 0x3A318C62EL), ('P', 0x7A31F4210L), ('Q', 0x3A318D64DL), ('R', 0x7A31F5251L), ('S', 0x3E107043EL), ('T', 0x7C8421084L), ('U', 0x46318C62EL), ('V', 0x46318C544L), ('W', 0x4631AD6AAL), ('X', 0x462A22A31L), ('Y', 0x462A21084L), ('Z', 0x7C222221FL), ('0', 0x3A33AE62EL), ('1', 0x11842108EL), ('2', 0x3A211111FL), ('3', 0x7C441062EL), ('4', 0x08CA97C42L), ('5', 0x7E1E0862EL), ('6', 0x1910F462EL), ('7', 0x7C2222108L), ('8', 0x3A317462EL), ('9', 0x3A317844CL), ('-', 0x0000F8000L), ('.', 0x00000018CL), (':', 0x018C03180L), (' ', 0x000000000L) }) GLYPHES[c] = b; }

        public static bool Connu(char c) => GLYPHES.ContainsKey(char.ToUpperInvariant(c));

        /// <summary>Taille du texte dessiné à l'échelle <paramref name="e"/> (ombre comprise).</summary>
        public static (int l, int h) Taille(string texte, int e) => (texte.Length * (GL + 1) * e, (GH + 1) * e);

        /// <summary>Échelle conseillée pour une image de <paramref name="hauteur"/> pixels (1 jusqu'à 300, puis environ 1/250 de la hauteur).</summary>
        public static int Echelle(int hauteur) => Math.Max(1, (int)Math.Round(hauteur / 250.0));

        /// <summary>
        /// Dessine <paramref name="texte"/> en bas à droite d'une image RGBA (ou RGB, <paramref name="octets"/> = 3) (marge de 2 glyphes), opacité <paramref name="opacite"/> (0 à 1).
        /// <paramref name="basEnHaut"/> : la première ligne du tableau est le bas de l'image (textures d'Unity).
        /// </summary>
        public static void Dessiner(byte[] rgba, int l, int h, bool basEnHaut, string texte = TEXTE, int echelle = 0, double opacite = .8, int octets = 4)
        {
            if ((octets != 3 && octets != 4) || rgba == null || rgba.Length < l * h * octets || string.IsNullOrEmpty(texte)) return;
            int e = echelle > 0 ? echelle : Echelle(h);
            texte = texte.ToUpperInvariant();
            var (tl, th) = Taille(texte, e);
            int marge = 2 * e + 2;
            int x0 = l - tl - marge, y0 = h - th - marge;
            if (x0 < 0 || y0 < 0) return;
            int a = (int)Math.Round(Math.Max(0, Math.Min(1, opacite)) * 255);
            // ombre d'abord (décalée d'un cran en bas à droite), puis le texte
            for (int passe = 0; passe < 2; passe++)
            {
                int d = passe == 0 ? e : 0; byte v = passe == 0 ? (byte)0 : (byte)255; int aa = passe == 0 ? a * 3 / 4 : a;
                for (int i = 0; i < texte.Length; i++)
                {
                    if (!GLYPHES.TryGetValue(texte[i], out var g) || g == 0) continue;
                    for (int gy = 0; gy < GH; gy++)
                        for (int gx = 0; gx < GL; gx++)
                        {
                            if (((g >> ((GH - 1 - gy) * GL + (GL - 1 - gx))) & 1) == 0) continue;
                            int px = x0 + i * (GL + 1) * e + gx * e + d, py = y0 + gy * e + d;
                            for (int yy = 0; yy < e; yy++)
                                for (int xx = 0; xx < e; xx++)
                                    Melanger(rgba, l, h, px + xx, py + yy, basEnHaut, v, aa, octets);
                        }
                }
            }
        }

        static void Melanger(byte[] rgba, int l, int h, int x, int y, bool basEnHaut, byte v, int a, int octets)
        {
            if (x < 0 || y < 0 || x >= l || y >= h) return;
            int ry = basEnHaut ? h - 1 - y : y;
            int o = (ry * l + x) * octets;
            for (int c = 0; c < 3; c++) rgba[o + c] = (byte)((rgba[o + c] * (255 - a) + v * a + 127) / 255);
        }
    }
}
