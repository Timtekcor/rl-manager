using System;
using System.Collections.Generic;
using System.IO;

namespace Kickdrive.Coeur.Partage
{
    /* =====================================================================================================================
       P23 · Images et clips à partager (#429, docs/GDD.md § 22) : encodeur GIF animé écrit pour le jeu (aucune bibliothèque
       tierce). Les images arrivent en RGBA 8 bits (ordre d'Unity : première ligne en bas, ou en haut avec basEnHaut = false).
       Une seule palette de 256 couleurs au plus pour tout le clip (coupe médiane sur un histogramme 5-5-5 de toutes les images) :
       pas de scintillement d'une image à l'autre et un fichier plus petit qu'une palette par image. Tramage ordonné (Bayer 4×4)
       au choix : stable d'une image à l'autre, contrairement à la diffusion d'erreur. Compression LZW à longueur de code variable
       (2 à 12 bits), réinitialisée quand la table est pleine, comme le format GIF89a le prévoit. Pur C# : tourne sur un fil de fond.
       ===================================================================================================================== */

    /// <summary>Palette d'au plus 256 couleurs et table de correspondance des 32 768 teintes 5-5-5 vers leur couleur la plus proche.</summary>
    public sealed class Palette
    {
        /// <summary>Couleurs à la suite : r, g, b (3 octets par couleur).</summary>
        public readonly byte[] Rvb;
        public int Nombre => Rvb.Length / 3;
        readonly short[] proche = new short[32768];

        public Palette(byte[] rvb)
        {
            if (rvb == null || rvb.Length < 3 || rvb.Length % 3 != 0 || rvb.Length > 768) throw new ArgumentException("palette de 1 à 256 couleurs");
            Rvb = rvb;
            for (int i = 0; i < proche.Length; i++) proche[i] = -1;
        }

        /// <summary>Indice de la couleur la plus proche (distance pondérée 2-4-3, proche de la perception) ; mémorisé par teinte 5-5-5.</summary>
        public byte Indice(int r, int g, int b)
        {
            int k = ((r >> 3) << 10) | ((g >> 3) << 5) | (b >> 3);
            int p = proche[k];
            if (p >= 0) return (byte)p;
            // on cherche depuis le centre de la case, pour que la réponse ne dépende pas du premier pixel rencontré
            int cr = (r & ~7) | 4, cg = (g & ~7) | 4, cb = (b & ~7) | 4;
            int meilleur = 0, dmin = int.MaxValue;
            for (int i = 0, n = Nombre; i < n; i++)
            {
                int dr = cr - Rvb[i * 3], dg = cg - Rvb[i * 3 + 1], db = cb - Rvb[i * 3 + 2];
                int d = 2 * dr * dr + 4 * dg * dg + 3 * db * db;
                if (d < dmin) { dmin = d; meilleur = i; if (d == 0) break; }
            }
            proche[k] = (short)meilleur;
            return (byte)meilleur;
        }
    }

    public static class Quantification
    {
        /// <summary>
        /// Palette d'au plus <paramref name="max"/> couleurs pour un ensemble d'images RGBA ou RGB (<paramref name="octets"/> = 4 ou 3) (coupe médiane). <paramref name="pas"/> : un pixel
        /// sur <paramref name="pas"/> est compté (l'histogramme d'un clip de 120 images n'a pas besoin de tous les pixels).
        /// </summary>
        public static Palette Construire(IEnumerable<byte[]> imagesRgba, int pas = 1, int max = 256, int octets = 4)
        {
            if (max < 2 || max > 256) throw new ArgumentOutOfRangeException(nameof(max));
            pas = Math.Max(1, pas);
            if (octets != 3 && octets != 4) throw new ArgumentOutOfRangeException(nameof(octets));
            var nb = new long[32768]; var sr = new long[32768]; var sg = new long[32768]; var sb = new long[32768];
            foreach (var img in imagesRgba)
            {
                if (img == null) continue;
                for (int i = 0; i + 2 < img.Length; i += octets * pas)
                {
                    int r = img[i], g = img[i + 1], b = img[i + 2];
                    int k = ((r >> 3) << 10) | ((g >> 3) << 5) | (b >> 3);
                    nb[k]++; sr[k] += r; sg[k] += g; sb[k] += b;
                }
            }
            var teintes = new List<int>();
            for (int k = 0; k < 32768; k++) if (nb[k] > 0) teintes.Add(k);
            if (teintes.Count == 0) return new Palette(new byte[] { 0, 0, 0, 255, 255, 255 });
            var cases = teintes.ToArray();

            // coupe médiane : on coupe la boîte qui a le plus de pixels (et plus d'une teinte) selon son axe le plus long
            var boites = new List<(int debut, int fin)> { (0, cases.Length) };
            while (boites.Count < max)
            {
                int choisie = -1; long plus = -1;
                for (int i = 0; i < boites.Count; i++)
                {
                    var (d, f) = boites[i]; if (f - d < 2) continue;
                    long n = 0; for (int j = d; j < f; j++) n += nb[cases[j]];
                    if (n > plus) { plus = n; choisie = i; }
                }
                if (choisie < 0) break;
                var (deb, fin) = boites[choisie];
                int[] mn = { 31, 31, 31 }, mx = { 0, 0, 0 };
                for (int j = deb; j < fin; j++)
                    for (int c = 0; c < 3; c++) { int v = Canal(cases[j], c); if (v < mn[c]) mn[c] = v; if (v > mx[c]) mx[c] = v; }
                // l'œil est plus sensible au vert, puis au rouge : on pondère l'étendue comme la distance de Palette.Indice
                int axe = 0; int[] poids = { 2, 4, 3 }; long etendue = -1;
                for (int c = 0; c < 3; c++) { long e = (long)(mx[c] - mn[c]) * poids[c]; if (e > etendue) { etendue = e; axe = c; } }
                int a = axe;
                Array.Sort(cases, deb, fin - deb, Comparer<int>.Create((x, y) => { int d = Canal(x, a) - Canal(y, a); return d != 0 ? d : x - y; }));
                long total = 0; for (int j = deb; j < fin; j++) total += nb[cases[j]];
                long cumul = 0; int coupe = deb + 1;
                for (int j = deb; j < fin - 1; j++) { cumul += nb[cases[j]]; if (cumul * 2 >= total) { coupe = j + 1; break; } coupe = j + 2; }
                coupe = Math.Max(deb + 1, Math.Min(fin - 1, coupe));
                boites[choisie] = (deb, coupe); boites.Add((coupe, fin));
            }

            var rvb = new byte[boites.Count * 3];
            for (int i = 0; i < boites.Count; i++)
            {
                long n = 0, r = 0, g = 0, b = 0;
                for (int j = boites[i].debut; j < boites[i].fin; j++) { int k = cases[j]; n += nb[k]; r += sr[k]; g += sg[k]; b += sb[k]; }
                n = Math.Max(1, n);
                rvb[i * 3] = (byte)((r + n / 2) / n); rvb[i * 3 + 1] = (byte)((g + n / 2) / n); rvb[i * 3 + 2] = (byte)((b + n / 2) / n);
            }
            return new Palette(rvb);
        }

        static int Canal(int k, int c) => c == 0 ? (k >> 10) & 31 : c == 1 ? (k >> 5) & 31 : k & 31;

        /// <summary>Matrice de Bayer 4×4 (0 à 15).</summary>
        static readonly int[] BAYER = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

        /// <summary>
        /// Indices de palette d'une image RGBA, ligne du haut d'abord (l'ordre du GIF). <paramref name="basEnHaut"/> : l'image arrive
        /// ligne du bas d'abord (textures d'Unity). <paramref name="tramage"/> : amplitude du tramage ordonné (0 : aucun, 8 conseillé).
        /// </summary>
        public static byte[] Indexer(byte[] rgba, int l, int h, Palette pal, bool basEnHaut, int tramage = 0, int octets = 4)
        {
            if (octets != 3 && octets != 4) throw new ArgumentOutOfRangeException(nameof(octets));
            if (rgba == null || rgba.Length < l * h * octets) throw new ArgumentException("image trop courte");
            var idx = new byte[l * h];
            for (int y = 0; y < h; y++)
            {
                int src = (basEnHaut ? h - 1 - y : y) * l * octets, dst = y * l;
                for (int x = 0; x < l; x++, src += octets)
                {
                    int r = rgba[src], g = rgba[src + 1], b = rgba[src + 2];
                    if (tramage > 0)
                    {
                        int t = (BAYER[((y & 3) << 2) | (x & 3)] * 2 - 15) * tramage / 30;
                        r = Borne(r + t); g = Borne(g + t); b = Borne(b + t);
                    }
                    idx[dst + x] = pal.Indice(r, g, b);
                }
            }
            return idx;
        }

        static int Borne(int v) => v < 0 ? 0 : v > 255 ? 255 : v;
    }

    /// <summary>Écrit un GIF89a animé (boucle infinie) : palette commune, une image par trame, délai en centièmes de seconde.</summary>
    public sealed class EncodeurGif
    {
        readonly Stream sortie;
        readonly int l, h;
        readonly Palette pal;
        readonly int bits;
        bool ferme;
        /// <summary>Nombre d'images écrites.</summary>
        public int Images { get; private set; }

        /// <summary>Indice réservé à la transparence (pixel inchangé depuis l'image précédente), −1 sans transparence.</summary>
        readonly int transparent = -1;

        public EncodeurGif(Stream sortie, int largeur, int hauteur, Palette palette, bool boucle = true, int indiceTransparent = -1)
        {
            transparent = indiceTransparent;
            if (largeur < 1 || hauteur < 1 || largeur > 65535 || hauteur > 65535) throw new ArgumentOutOfRangeException(nameof(largeur));
            this.sortie = sortie ?? throw new ArgumentNullException(nameof(sortie));
            l = largeur; h = hauteur; pal = palette ?? throw new ArgumentNullException(nameof(palette));
            bits = 1; while ((1 << bits) < Math.Max(pal.Nombre, transparent + 1)) bits++;
            // en-tête, écran logique avec la table de couleurs globale (2^bits entrées, complétée de noir)
            Octets((byte)'G', (byte)'I', (byte)'F', (byte)'8', (byte)'9', (byte)'a');
            Mot(l); Mot(h);
            sortie.WriteByte((byte)(0x80 | ((bits - 1) << 4) | (bits - 1)));
            sortie.WriteByte(0); sortie.WriteByte(0);
            for (int i = 0; i < (1 << bits); i++)
                for (int c = 0; c < 3; c++) sortie.WriteByte(i < pal.Nombre ? pal.Rvb[i * 3 + c] : (byte)0);
            if (boucle)
            {
                // extension NETSCAPE2.0 : rejouer sans fin
                Octets(0x21, 0xFF, 11);
                foreach (char ch in "NETSCAPE2.0") sortie.WriteByte((byte)ch);
                Octets(3, 1, 0, 0, 0);
            }
        }

        /// <summary>Ajoute une image (indices de palette, ligne du haut d'abord) affichée <paramref name="delaiCs"/> centièmes de seconde.</summary>
        public void Ajouter(byte[] indices, int delaiCs)
        {
            if (ferme) throw new InvalidOperationException("GIF déjà fermé");
            if (indices == null || indices.Length < l * h) throw new ArgumentException("image trop courte");
            // contrôle graphique : l'image reste en place (méthode 1), délai ; avec transparence, les pixels inchangés laissent voir l'image d'avant
            Octets(0x21, 0xF9, 4, (byte)(transparent >= 0 ? 0x05 : 0x04)); Mot(Math.Max(2, Math.Min(65535, delaiCs))); Octets((byte)Math.Max(0, transparent), 0);
            // descripteur d'image : tout l'écran, sans table locale
            sortie.WriteByte(0x2C); Mot(0); Mot(0); Mot(l); Mot(h); sortie.WriteByte(0);
            int taille = Math.Max(2, bits);
            sortie.WriteByte((byte)taille);
            Lzw.Compresser(indices, l * h, taille, sortie);
            sortie.WriteByte(0);
            Images++;
        }

        /// <summary>Termine le fichier (octet de fin) ; le flux reste ouvert.</summary>
        public void Fermer()
        {
            if (ferme) return;
            ferme = true; sortie.WriteByte(0x3B); sortie.Flush();
        }

        void Mot(int v) { sortie.WriteByte((byte)(v & 0xFF)); sortie.WriteByte((byte)((v >> 8) & 0xFF)); }
        void Octets(params byte[] o) => sortie.Write(o, 0, o.Length);

        /// <summary>
        /// Tout le clip d'un coup : palette commune, indexation, écriture. <paramref name="images"/> en RGBA (ou RGB, <paramref name="octets"/> = 3) (ligne du bas d'abord si
        /// <paramref name="basEnHaut"/>). Renvoie le nombre d'images écrites.
        /// </summary>
        public static int Ecrire(Stream sortie, IList<byte[]> images, int largeur, int hauteur, int delaiCs, bool basEnHaut, int tramage = 0, int couleurs = 256, int octets = 4, bool differences = false)
        {
            if (images == null || images.Count == 0) throw new ArgumentException("aucune image");
            // histogramme : environ 40 000 pixels par image suffisent
            int pas = Math.Max(1, largeur * hauteur * images.Count / 4_000_000);
            // différences : une entrée de la palette est gardée pour la transparence (255 couleurs au plus)
            var pal = Quantification.Construire(images, pas, differences ? Math.Min(couleurs, 255) : couleurs, octets);
            int tr = differences && images.Count > 1 ? pal.Nombre : -1;
            var gif = new EncodeurGif(sortie, largeur, hauteur, pal, true, tr);
            byte[] avant = null;
            foreach (var img in images)
            {
                var ix = Quantification.Indexer(img, largeur, hauteur, pal, basEnHaut, tramage, octets);
                if (tr >= 0 && avant != null)
                {
                    // pixel identique à l'image affichée : transparent (de longues suites du même code, que le LZW compresse très bien)
                    var o = new byte[ix.Length];
                    for (int i = 0; i < ix.Length; i++) o[i] = ix[i] == avant[i] ? (byte)tr : ix[i];
                    gif.Ajouter(o, delaiCs);
                }
                else gif.Ajouter(ix, delaiCs);
                avant = ix;
            }
            gif.Fermer();
            return gif.Images;
        }

        /// <summary>
        /// Clip sous un poids maximal (<paramref name="budget"/> octets) : essai à pleine cadence et pleine taille, puis une image sur
        /// deux (délai doublé), puis une sur trois, puis à demi-taille. <paramref name="preparer"/> (filigrane) est appliqué à chaque
        /// image à la taille finale, sur une copie. Rend (octets du GIF, largeur, hauteur, images).
        /// </summary>
        public static (byte[] gif, int l, int h, int n) SousBudget(IList<byte[]> images, int largeur, int hauteur, int delaiCs, bool basEnHaut, int tramage, int octets, long budget, Action<byte[], int, int> preparer = null)
        {
            if (images == null || images.Count == 0) throw new ArgumentException("aucune image");
            var essais = new[] { (1, 1), (2, 1), (3, 1), (2, 2), (3, 2) };
            byte[] dernier = null; int dl = largeur, dh = hauteur, dn = 0;
            foreach (var (pasImg, reduction) in essais)
            {
                int l = largeur / reduction, h = hauteur / reduction;
                var lot = new List<byte[]>();
                for (int i = 0; i < images.Count; i += pasImg)
                {
                    var img = reduction == 1 ? (byte[])images[i].Clone() : Reduire(images[i], largeur, hauteur, reduction, octets);
                    preparer?.Invoke(img, l, h);
                    lot.Add(img);
                }
                using (var ms = new MemoryStream())
                {
                    Ecrire(ms, lot, l, h, delaiCs * pasImg, basEnHaut, tramage, 256, octets, differences: true);
                    dernier = ms.ToArray(); dl = l; dh = h; dn = lot.Count;
                }
                if (dernier.Length <= budget) break;
            }
            return (dernier, dl, dh, dn);
        }

        /// <summary>Image réduite d'un facteur entier (moyenne de chaque carré de pixels).</summary>
        public static byte[] Reduire(byte[] img, int l, int h, int k, int octets)
        {
            int nl = l / k, nh = h / k; var o = new byte[nl * nh * octets];
            for (int y = 0; y < nh; y++)
                for (int x = 0; x < nl; x++)
                    for (int c = 0; c < octets; c++)
                    {
                        int s = 0;
                        for (int dy = 0; dy < k; dy++) for (int dx = 0; dx < k; dx++) s += img[((y * k + dy) * l + x * k + dx) * octets + c];
                        o[(y * nl + x) * octets + c] = (byte)(s / (k * k));
                    }
            return o;
        }
    }

    /// <summary>Compression LZW du GIF (codes de taille variable, octets par sous-blocs de 255 au plus).</summary>
    static class Lzw
    {
        const int MAX_BITS = 12, MAX_CODES = 1 << MAX_BITS, HTAILLE = 5003;

        public static void Compresser(byte[] pix, int n, int tailleMin, Stream sortie)
        {
            int clear = 1 << tailleMin, fin = clear + 1;
            int nbits = tailleMin + 1, maxcode = (1 << nbits) - 1, libre = clear + 2;
            var cles = new int[HTAILLE]; var codes = new int[HTAILLE];
            for (int i = 0; i < HTAILLE; i++) cles[i] = -1;
            var bloc = new byte[256]; int nbloc = 0;
            int acc = 0, nacc = 0;
            bool aVider = false;

            void Emettre(int code)
            {
                acc |= code << nacc; nacc += nbits;
                while (nacc >= 8)
                {
                    bloc[++nbloc] = (byte)(acc & 0xFF); acc >>= 8; nacc -= 8;
                    if (nbloc == 255) { bloc[0] = 255; sortie.Write(bloc, 0, 256); nbloc = 0; }
                }
                // la taille des codes grandit quand le prochain code libre ne tient plus (comme le décodeur)
                if (aVider) { nbits = tailleMin + 1; maxcode = (1 << nbits) - 1; aVider = false; }
                else if (libre > maxcode && nbits < MAX_BITS) { nbits++; maxcode = (1 << nbits) - 1; }
            }

            Emettre(clear);
            if (n <= 0) { Emettre(fin); Vider(); return; }
            int prefixe = pix[0];
            for (int i = 1; i < n; i++)
            {
                int c = pix[i];
                int cle = (c << MAX_BITS) + prefixe;
                int h = ((c << 4) ^ prefixe) % HTAILLE; if (h < 0) h += HTAILLE;
                int saut = h == 0 ? 1 : HTAILLE - h;
                bool trouve = false;
                while (cles[h] >= 0)
                {
                    if (cles[h] == cle) { prefixe = codes[h]; trouve = true; break; }
                    h -= saut; if (h < 0) h += HTAILLE;
                }
                if (trouve) continue;
                Emettre(prefixe);
                if (libre < MAX_CODES) { codes[h] = libre++; cles[h] = cle; }
                else
                {
                    // table pleine : code d'effacement et nouvelle table
                    for (int k = 0; k < HTAILLE; k++) cles[k] = -1;
                    libre = clear + 2; aVider = true; Emettre(clear);
                }
                prefixe = c;
            }
            Emettre(prefixe);
            Emettre(fin);
            Vider();

            void Vider()
            {
                if (nacc > 0) { bloc[++nbloc] = (byte)(acc & 0xFF); acc = 0; nacc = 0; if (nbloc == 255) { bloc[0] = 255; sortie.Write(bloc, 0, 256); nbloc = 0; } }
                if (nbloc > 0) { bloc[0] = (byte)nbloc; sortie.Write(bloc, 0, nbloc + 1); nbloc = 0; }
            }
        }
    }
}
