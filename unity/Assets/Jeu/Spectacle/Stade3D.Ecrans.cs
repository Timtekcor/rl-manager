using UnityEngine;

namespace Kickdrive.Spectacle
{
    /// <summary>
    /// Passe 3 (jury : « écrans géants : chiffres 7 segments coupés par le cadre ») : la page des écrans géants des arènes.
    /// Mise en page de régie TV avec de vraies marges (tout le contenu à 20 px du bord, cadre fin à la couleur de l'arène) :
    /// logo du jeu en haut, blason et sigle de chaque équipe sur les côtés, score en chiffres à segments au centre, barres
    /// de couleur des côtés en bas (celle de l'équipe qui vient de marquer s'allume). Lettres tracées par le code (police
    /// « techno » à traits, distance exacte et bords adoucis) : aucune police ni image d'un tiers. Les sigles viennent de
    /// SigleA / SigleB (donnés par l'écran du match) ; sans sigle, le blason reste seul.
    /// </summary>
    public sealed partial class Stade3D
    {
        /// <summary>Sigles des deux équipes (3 lettres, comme le bandeau TV), écrits sur les écrans géants ; null : blason seul.</summary>
        public string SigleA, SigleB;

        const int ECRAN_L = 512, ECRAN_H = 256;

        void PeindreEcran(Decor d, int a, int b, bool ralenti, int dernier)
        {
            const int W = ECRAN_L, H = ECRAN_H;
            var px = d.EcranPx;
            if (px == null || px.Length < W * H) return;
            Color bleu = EQ[0], orange = EQ[1];
            // passe AAA 4 (saccades) : le fond (dégradé, halos, cadre, logo, blasons, sigles) ne change qu'avec les sigles et le
            // ralenti ; il est peint une fois et recopié, seuls le score et les barres sont redessinés quand le score change
            string sig = (SigleA ?? "") + "|" + (SigleB ?? "") + "|" + (ralenti ? "r" : "");
            var fond = ralenti ? d.EcranFondRal : d.EcranFond;
            if (fond != null && fond.Length == W * H && (ralenti ? d.EcranSigRal : d.EcranSig) == sig)
            {
                System.Array.Copy(fond, px, W * H);
                ScoreEcran(px, a, b, dernier);
                d.EcranTex.SetPixels32(px); d.EcranTex.Apply(true);
                return;
            }
            for (int y = 0; y < H; y++)
            {
                var f = new Color(.016f, .022f, .045f) * (.75f + .35f * y / H);
                for (int x = 0; x < W; x++) px[y * W + x] = f;
            }
            // halos des côtés (dégradé horizontal très doux)
            for (int y = 16; y < H - 16; y++)
                for (int x = 16; x < W - 16; x++)
                {
                    float u = (x - W / 2f) / (W / 2f);
                    var c = (Color)px[y * W + x] + (u < 0 ? bleu : orange) * (.09f * u * u);
                    px[y * W + x] = c;
                }
            // cadre fin à la couleur de l'arène, en retrait du bord (le cadre physique ne le mange pas)
            Color acc = d.Accent;
            Cadre(px, W, H, 8, 8, W - 9, H - 9, 2.2f, acc * .85f, false);
            // logo du jeu (ou triangle « lecture » pendant un ralenti)
            if (ralenti) Triangle(px, W, H, W / 2f - 9, 212, 22, Color.white);
            else Texte(px, W, H, "KICKDRIVE", W / 2f, 205, 17, 2.6f, new Color(.86f, .9f, 1f), .14f);
            Ligne(px, W, H, 150, 196, 362, 196, .8f, acc * .6f);
            // blasons et sigles
            Blason(px, W, H, 78, 86, 34, 84, bleu);
            Blason(px, W, H, W - 78, 86, 34, 84, orange);
            if (!string.IsNullOrEmpty(SigleA)) Texte(px, W, H, SigleA, 78, 48, 22, 3.2f, Color.white, .1f);
            if (!string.IsNullOrEmpty(SigleB)) Texte(px, W, H, SigleB, W - 78, 48, 22, 3.2f, Color.white, .1f);
            if (fond == null || fond.Length != W * H) { fond = new Color32[W * H]; if (ralenti) d.EcranFondRal = fond; else d.EcranFond = fond; }
            System.Array.Copy(px, fond, W * H);
            if (ralenti) d.EcranSigRal = sig; else d.EcranSig = sig;
            ScoreEcran(px, a, b, dernier);
            d.EcranTex.SetPixels32(px); d.EcranTex.Apply(true);
        }

        /// <summary>Score en chiffres à segments et barres des côtés, par-dessus le fond de l'écran.</summary>
        static void ScoreEcran(Color32[] px, int a, int b, int dernier)
        {
            const int W = ECRAN_L, H = ECRAN_H;
            Color bleu = EQ[0], orange = EQ[1];
            // score
            var blanc = new Color(.95f, .97f, 1f);
            Nombre(px, W, H, Mathf.Clamp(a, 0, 99), 190, 72, blanc);
            Nombre(px, W, H, Mathf.Clamp(b, 0, 99), 322, 72, blanc);
            Ligne(px, W, H, 249, 122, 263, 122, 3.2f, new Color(.7f, .74f, .82f));
            // barres des côtés ; celle de la dernière équipe qui a marqué, plus épaisse et plus vive
            float eA = dernier == 0 ? 4.5f : 2.2f, eB = dernier == 1 ? 4.5f : 2.2f;
            Ligne(px, W, H, 140, 40, 240, 40, eA, bleu * (dernier == 0 ? 1.15f : .8f));
            Ligne(px, W, H, 272, 40, 372, 40, eB, orange * (dernier == 1 ? 1.15f : .8f));
        }

        static void Melange(Color32[] px, int W, int H, int x, int y, Color c, float k)
        {
            if (k <= 0 || x < 0 || y < 0 || x >= W || y >= H) return;
            px[y * W + x] = Color.Lerp(px[y * W + x], c, Mathf.Min(1, k));
        }

        static float DistSeg(float px, float py, float ax, float ay, float bx, float by)
        {
            float dx = bx - ax, dy = by - ay;
            float t = Mathf.Clamp01(((px - ax) * dx + (py - ay) * dy) / Mathf.Max(1e-4f, dx * dx + dy * dy));
            float ex = px - ax - dx * t, ey = py - ay - dy * t;
            return Mathf.Sqrt(ex * ex + ey * ey);
        }

        /// <summary>Trait de demi-épaisseur r (bouts arrondis), bords adoucis d'un pixel.</summary>
        static void Ligne(Color32[] px, int W, int H, float ax, float ay, float bx, float by, float r, Color c)
        {
            int x0 = Mathf.FloorToInt(Mathf.Min(ax, bx) - r - 1), x1 = Mathf.CeilToInt(Mathf.Max(ax, bx) + r + 1);
            int y0 = Mathf.FloorToInt(Mathf.Min(ay, by) - r - 1), y1 = Mathf.CeilToInt(Mathf.Max(ay, by) + r + 1);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    Melange(px, W, H, x, y, c, Mathf.Clamp01(r + .5f - DistSeg(x + .5f, y + .5f, ax, ay, bx, by)));
        }

        /// <summary>Contour d'un rectangle (traits de demi-épaisseur r).</summary>
        static void Cadre(Color32[] px, int W, int H, float x0, float y0, float x1, float y1, float r, Color c, bool plein)
        {
            Ligne(px, W, H, x0, y0, x1, y0, r, c); Ligne(px, W, H, x1, y0, x1, y1, r, c);
            Ligne(px, W, H, x1, y1, x0, y1, r, c); Ligne(px, W, H, x0, y1, x0, y0, r, c);
        }

        /// <summary>Triangle « lecture » (pointe à droite), de côté s, coin bas gauche en (x, y - s/2).</summary>
        static void Triangle(Color32[] px, int W, int H, float x, float y, float s, Color c)
        {
            for (int j = Mathf.FloorToInt(y - s / 2 - 1); j <= y + s / 2 + 1; j++)
                for (int i = Mathf.FloorToInt(x - 1); i <= x + s + 1; i++)
                {
                    float fx = i + .5f - x, fy = j + .5f - y;
                    float dd = Mathf.Max(-fx, (Mathf.Abs(fy) * .866f + fx * .5f) - s * .433f);
                    Melange(px, W, H, i, j, c, Mathf.Clamp01(.5f - dd));
                }
        }

        /// <summary>
        /// Blason (écu à pointe) de demi-largeur hl et de hauteur h, bas en y0 : dégradé de la couleur du côté, bord clair, bande
        /// diagonale et chevron sombres (motif générique, aucun blason réel). Bords adoucis par sur-échantillonnage 3 × 3.
        /// </summary>
        static void Blason(Color32[] px, int W, int H, float cx, float y0, float hl, float h, Color c)
        {
            bool Dans(float x, float y, float marge)
            {
                float u = (x - cx) / (hl - marge), v = (y - y0 - marge) / (h - 2 * marge);
                if (v < 0 || v > 1 || Mathf.Abs(u) > 1) return false;
                // haut droit (v > 0,42), pointe arrondie en dessous
                return v > .42f || Mathf.Abs(u) < Mathf.Sqrt(Mathf.Clamp01(v / .42f)) * (1 - .1f * (1 - v / .42f));
            }
            for (int y = Mathf.FloorToInt(y0 - 1); y <= y0 + h + 1; y++)
                for (int x = Mathf.FloorToInt(cx - hl - 1); x <= cx + hl + 1; x++)
                {
                    float ext = 0, inter = 0;
                    for (int sy = 0; sy < 3; sy++)
                        for (int sx = 0; sx < 3; sx++)
                        {
                            float fx = x + (sx + .5f) / 3, fy = y + (sy + .5f) / 3;
                            if (Dans(fx, fy, 0)) ext++;
                            if (Dans(fx, fy, 3.5f)) inter++;
                        }
                    if (ext <= 0) continue;
                    float v = (y - y0) / h;
                    var fond = Color.Lerp(c * .45f, c * 1.05f, v);
                    // bande diagonale et chevron
                    float diag = Mathf.Abs((x - cx) * .8f + (y - y0 - h * .55f));
                    if (diag < 6) fond = Color.Lerp(fond, Color.white * .9f, .55f * Mathf.Clamp01(6 - diag));
                    float chev = Mathf.Abs(y - y0 - h * .3f - Mathf.Abs(x - cx) * .55f);
                    if (chev < 3.5f && v < .6f) fond = Color.Lerp(fond, c * .25f, Mathf.Clamp01(3.5f - chev));
                    var bord = Color.Lerp(c, Color.white, .55f);
                    Melange(px, W, H, x, y, Color.Lerp(bord, fond, inter / 9f), ext / 9f);
                }
        }

        /* ---------- police à traits ---------- */

        /// <summary>
        /// Police « techno » carrée : chaque glyphe en segments sur une grille 4 × 6 (x puis y, y vers le haut), 4 chiffres par
        /// segment. Lettres majuscules et chiffres ; un caractère inconnu laisse un blanc.
        /// </summary>
        static readonly string[] GLYPHES = BuildGlyphes();

        static string[] BuildGlyphes()
        {
            var g = new string[128];
            g['A'] = "0004 0426 2644 4440 0343"; g['B'] = "0006 0636 3645 4544 4433 0333 3342 4241 4130 3000";
            g['C'] = "4606 0600 0040"; g['D'] = "0006 0626 2644 4442 4220 2000"; g['E'] = "4606 0600 0040 0333";
            g['F'] = "4606 0600 0333"; g['G'] = "4606 0600 0040 4043 4323"; g['H'] = "0006 4046 0343";
            g['I'] = "2026 1636 1030"; g['J'] = "4640 4000 0002"; g['K'] = "0006 0346 0340"; g['L'] = "0600 0040";
            g['M'] = "0006 0623 2346 4640"; g['N'] = "0006 0640 4046"; g['O'] = "0006 0646 4640 4000";
            g['P'] = "0006 0646 4643 4303"; g['Q'] = "0006 0646 4640 4000 2240"; g['R'] = "0006 0646 4643 4303 1340";
            g['S'] = "4606 0603 0343 4340 4000"; g['T'] = "0646 2620"; g['U'] = "0600 0040 4046"; g['V'] = "0620 2046";
            g['W'] = "0610 1023 2330 3046"; g['X'] = "0640 0046"; g['Y'] = "0623 4623 2320"; g['Z'] = "0646 4600 0040";
            g['0'] = "0006 0646 4640 4000"; g['1'] = "2026 2615 1030"; g['2'] = "0646 4643 4303 0300 0040";
            g['3'] = "0646 4640 4000 1343"; g['4'] = "0603 0343 4640"; g['5'] = "4606 0603 0343 4340 4000";
            g['6'] = "4606 0600 0040 4043 4303"; g['7'] = "0646 4610"; g['8'] = "0006 0646 4640 4000 0343";
            g['9'] = "4303 0306 0646 4640 4000"; g['-'] = "1333";
            return g;
        }

        /// <summary>Texte centré en cx, bas en y0, hauteur de capitale h, demi-épaisseur de trait r, pente (italique).</summary>
        static void Texte(Color32[] px, int W, int H, string s, float cx, float y0, float h, float r, Color c, float pente)
        {
            if (string.IsNullOrEmpty(s)) return;
            s = s.ToUpperInvariant();
            float k = h / 6f, l = 4 * k, esp = l * .55f;
            int n = Mathf.Min(s.Length, 12);
            float total = n * l + (n - 1) * esp, x = cx - total / 2;
            for (int i = 0; i < n; i++, x += l + esp)
            {
                char ch = s[i];
                var gl = ch < 128 ? GLYPHES[ch] : null;
                if (gl == null) continue;
                var segs = gl.Split(' ');
                foreach (var sg in segs)
                {
                    if (sg.Length != 4) continue;
                    float ax = (sg[0] - '0') * k, ay = (sg[1] - '0') * k, bx = (sg[2] - '0') * k, by = (sg[3] - '0') * k;
                    Ligne(px, W, H, x + ax + ay * pente, y0 + ay, x + bx + by * pente, y0 + by, r, c);
                }
            }
        }

        /* ---------- chiffres à segments ---------- */

        const float CH_L = 50, CH_H = 98, CH_E = 13;

        /// <summary>Nombre en chiffres à segments (1 ou 2 chiffres), centré en cx, bas à y0 ; chiffre de 50 × 98 px.</summary>
        static void Nombre(Color32[] px, int W, int H, int n, int cx, int y0, Color c)
        {
            const float ESP = 10;
            if (n >= 10) { Chiffre(px, W, H, n / 10, cx - CH_L - ESP / 2, y0, c); Chiffre(px, W, H, n % 10, cx + ESP / 2, y0, c); }
            else Chiffre(px, W, H, n, cx - CH_L / 2, y0, c);
        }

        static readonly byte[] SEG = { 0x3F, 0x06, 0x5B, 0x4F, 0x66, 0x6D, 0x7D, 0x07, 0x7F, 0x6F };

        /// <summary>Un chiffre à 7 segments (capsules espacées, italique 8 %), segments éteints à 7 %, bords adoucis d'un pixel.</summary>
        static void Chiffre(Color32[] px, int W, int H, int k, float x0, int y0, Color c)
        {
            const float L = CH_L, Hh = CH_H, E = CH_E, r = E / 2, g = E * .62f, PENTE = .08f;
            int m = SEG[Mathf.Clamp(k, 0, 9)];
            var s = new[]
            {
                new Vector4(r + g, Hh - r, L - r - g, Hh - r), new Vector4(L - r, Hh - r - g, L - r, Hh / 2 + g * .6f), new Vector4(L - r, Hh / 2 - g * .6f, L - r, r + g),
                new Vector4(r + g, r, L - r - g, r), new Vector4(r, Hh / 2 - g * .6f, r, r + g), new Vector4(r, Hh - r - g, r, Hh / 2 + g * .6f),
                new Vector4(r + g, Hh / 2, L - r - g, Hh / 2),
            };
            for (int y = y0 - 2; y < y0 + Hh + 2; y++)
                for (int x = Mathf.FloorToInt(x0) - 4; x < x0 + L + Hh * PENTE + 4; x++)
                {
                    if (x < 0 || y < 0 || x >= W || y >= H) continue;
                    float lx = x + .5f - x0 - (y + .5f - y0) * PENTE, ly = y + .5f - y0;
                    float allume = 0, eteint = 0;
                    for (int i = 0; i < 7; i++)
                    {
                        var v = s[i];
                        float cov = Mathf.Clamp01(r + .5f - DistSeg(lx, ly, v.x, v.y, v.z, v.w));
                        if ((m & (1 << i)) != 0) allume = Mathf.Max(allume, cov); else eteint = Mathf.Max(eteint, cov);
                    }
                    if (allume <= 0 && eteint <= 0) continue;
                    var o = (Color)px[y * W + x];
                    o = Color.Lerp(o, c, eteint * .07f);
                    px[y * W + x] = Color.Lerp(o, c, allume);
                }
        }
    }
}
