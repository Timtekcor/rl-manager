using System.Collections.Generic;
using UnityEngine;

namespace Kickdrive.Spectacle
{
    /// <summary>
    /// Passe 3 (jury : « Studio Glint = mur violet vide », « Grand Dôme : toit = carrés blancs flottants », « immeubles en
    /// boîtes ») : les pièces de décor qui font lire chaque arène comme un vrai lieu de diffusion.
    /// - Charpentes en treillis (membrures et diagonales, fusionnées par arène) : grille d'éclairage du studio, poutres du dôme.
    /// - Studio : mur LED en caissons (montants, chapeau, logo du jeu sur un panneau fixe), plateau des commentateurs (estrade,
    ///   desk à bandeau lumineux, trois commentateurs, moniteurs, totems d'écran).
    /// - Dôme : anneau de treillis sous le toit avec projecteurs modélisés (lyre, visière, lentille), anneau LED, poutres
    ///   rayonnantes, deux poutres maîtresses qui portent un cube vidéo (quatre faces de score) au-dessus du centre, hors du
    ///   cadre de la caméra de diffusion.
    /// - Plein air : silhouette de ville variée (tours à retraits, flèches, barres basses, châteaux d'eau, antennes à feu rouge,
    ///   enseignes lumineuses aux noms inventés, fenêtres décalées d'un immeuble à l'autre).
    /// Tout est statique (aucun coût par image), quelques appels de dessin par arène.
    /// </summary>
    public sealed partial class Stade3D
    {
        /* ---------- treillis ---------- */

        /// <summary>Barre fine : deux plans croisés de a à b (matériau double face), 8 sommets.</summary>
        static void Barre(Lot l, Vector3 a, Vector3 b, float e)
        {
            var d = b - a; if (d.sqrMagnitude < 1e-6f) return;
            var u = Vector3.Cross(d, Mathf.Abs(d.normalized.y) > .9f ? Vector3.right : Vector3.up).normalized * (e / 2);
            var w = Vector3.Cross(d, u).normalized * (e / 2);
            l.Quad(a - u, b - u, b + u, a + u, w);
            l.Quad(a - w, b - w, b + w, a + w, u);
        }

        /// <summary>Boîte allongée de a à b (section e × e).</summary>
        static void Poutre(Lot l, Vector3 a, Vector3 b, float e)
        {
            var d = b - a; if (d.sqrMagnitude < 1e-6f) return;
            l.Boite((a + b) / 2, new Vector3(e, e, d.magnitude), Quaternion.LookRotation(d, Mathf.Abs(d.normalized.y) > .9f ? Vector3.right : Vector3.up));
        }

        /// <summary>
        /// Poutre en treillis carré de a à b (section larg, « haut » donne l'orientation) : quatre membrures et des diagonales en
        /// zigzag sur les quatre faces (pas ≈ larg × 1,4).
        /// </summary>
        static void Treillis(Lot l, Vector3 a, Vector3 b, float larg, Vector3 haut)
        {
            var d = b - a; float lg = d.magnitude; if (lg < .1f) return;
            var s = Vector3.Cross(d, haut); if (s.sqrMagnitude < 1e-4f) s = Vector3.Cross(d, Vector3.right);
            s = s.normalized * (larg / 2);
            var u = Vector3.Cross(s, d).normalized * (larg / 2);
            var coins = new[] { s + u, -s + u, -s - u, s - u };
            foreach (var c in coins) Poutre(l, a + c, b + c, larg * .14f);
            int n = Mathf.Max(1, Mathf.RoundToInt(lg / (larg * 1.4f)));
            for (int i = 0; i < n; i++)
            {
                var p0 = a + d * (i / (float)n); var p1 = a + d * ((i + 1) / (float)n);
                for (int f = 0; f < 4; f++)
                {
                    var c0 = coins[f]; var c1 = coins[(f + 1) % 4];
                    if ((i & 1) == 0) Barre(l, p0 + c0, p1 + c1, larg * .08f); else Barre(l, p0 + c1, p1 + c0, larg * .08f);
                }
            }
        }

        Material MatCharpente()
        {
            var m = Mat(new Color(.12f, .12f, .135f), .55f, .85f);
            m.SetFloat("_Cull", 0);
            return m;
        }

        /* ---------- studio : plateau TV ---------- */

        /// <summary>Grille d'éclairage du studio : poutres en treillis au-dessus du terrain, tours aux quatre coins.</summary>
        void GrilleStudio(Transform T)
        {
            var l = new Lot();
            const float Y = 44;
            foreach (float z in new[] { -46f, -15f, 15f, 46f }) Treillis(l, new Vector3(-76, Y, z), new Vector3(76, Y, z), .9f, Vector3.up);
            foreach (float x in new[] { -74f, -37f, 0f, 37f, 74f }) Treillis(l, new Vector3(x, Y, -47), new Vector3(x, Y, 47), .9f, Vector3.up);
            foreach (float x in new[] { -74f, 74f }) foreach (float z in new[] { -46f, 46f }) Treillis(l, new Vector3(x, 0, z), new Vector3(x, Y + .5f, z), 1.1f, Vector3.forward);
            // élingues vers le plafond
            foreach (float x in new[] { -74f, -37f, 0f, 37f, 74f }) foreach (float z in new[] { -46f, -15f, 15f, 46f }) Poutre(l, new Vector3(x, Y + .45f, z), new Vector3(x, 54, z), .05f);
            Habiller(Piece("Grille d'éclairage", T, l, MatCharpente()), Galva, .55f, 1.5f);
        }

        /// <summary>
        /// Mur LED en caissons : montants entre les panneaux, chapeau et socle ; panneau central fixe avec le logo du jeu
        /// (texture faite par le code), en bas du mur, sous la zone du score TV.
        /// </summary>
        void MurStudio(Transform T, float rayon, float cz, float ang, int pan, Color violet, Color magenta)
        {
            var cadre = new Lot();
            Vector3 Arc(float a) => new Vector3(Mathf.Sin(a) * rayon, 0, cz + Mathf.Cos(a) * rayon);
            for (int i = 0; i <= pan; i++)
            {
                float a = (-ang / 2 + ang * i / pan) * Mathf.Deg2Rad;
                var p = Arc(a); var vers = (new Vector3(0, 0, cz) - p).normalized;
                cadre.Boite(p + vers * .35f + Vector3.up * 20.5f, new Vector3(.55f, 35.6f, .9f), Quaternion.LookRotation(vers));
            }
            for (int i = 0; i < pan; i++)
            {
                float a0 = (-ang / 2 + ang * i / pan) * Mathf.Deg2Rad, a1 = (-ang / 2 + ang * (i + 1) / pan) * Mathf.Deg2Rad;
                var p0 = Arc(a0); var p1 = Arc(a1); var r = Quaternion.LookRotation(p1 - p0);
                cadre.Boite((p0 + p1) / 2 + Vector3.up * 38.6f, new Vector3(1.4f, 1.2f, Vector3.Distance(p0, p1) + .4f), r);
                // joints horizontaux des caissons (tous les ~5 m), très fins
                for (float y = 8; y < 38; y += 5) cadre.Boite((p0 + p1) / 2 + Vector3.up * y + (new Vector3(0, 0, cz) - (p0 + p1) / 2).normalized * .12f,
                    new Vector3(.12f, .12f, Vector3.Distance(p0, p1)), r);
            }
            Habiller(Piece("Caissons du mur LED", T, cadre, Mat(new Color(.02f, .02f, .028f), .45f, .3f)), Peint, .45f, 1.5f);
            // logo du jeu : panneau fixe devant le mur, au centre, en bas
            var tex = TextureLogo(violet, magenta);
            var m = Mat(Color.black, .5f, 0, Color.white * .85f, tex); m.SetTexture("_EmissionMap", tex);
            var q = new Lot();
            var c = new Vector3(0, 10.5f, cz + rayon - 1.1f); float L = 34, H = 8.5f;
            q.Quad(c + new Vector3(-L / 2, -H / 2, 0), c + new Vector3(L / 2, -H / 2, 0), c + new Vector3(L / 2, H / 2, 0), c + new Vector3(-L / 2, H / 2, 0), Vector3.back,
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1));
            Piece("Logo du mur", T, q, m);
        }

        /// <summary>
        /// Façade de bureaux en mur-rideau (256 × 256, 8 étages par tuile) : vitrage sombre à reflet en dégradé, meneaux verticaux
        /// serrés, nez de dalle clairs ; des plateaux entiers allumés en blanc froid (ménage du soir), d'autres à moitié, d'autres
        /// éteints. Se lit autrement que les fenêtres des logements, même de loin.
        /// </summary>
        static Texture2D TextureBureaux()
        {
            const int W = 256, E = 32, N = W / E;
            var t = new Texture2D(W, W, TextureFormat.RGBA32, true) { name = "Bureaux", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8 };
            var px = new Color32[W * W];
            var h = new Hasard01(17);
            for (int e = 0; e < N; e++)
            {
                float r = h.Val();
                // plateau : allumé partout, sur une partie (de x0 à x1), ou éteint
                float force = r < .3f ? .75f + h.Val() * .25f : r < .65f ? .5f + h.Val() * .3f : .04f;
                int x0 = r < .3f ? 0 : (int)(h.Val() * W * .6f), x1 = r < .3f ? W : x0 + 40 + (int)(h.Val() * 120);
                float froid = h.Val();
                var teinte = froid < .8f ? new Color(.82f, .92f, 1f) : new Color(1f, .9f, .7f);
                for (int y = 0; y < E; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float dalle = y < 4 ? 1 : 0;                         // nez de dalle (bande claire, non lumineuse)
                        float meneau = (x % 16) < 2 ? 1 : 0;
                        float dedans = x >= x0 && x < x1 ? force : .04f;
                        float reflet = .03f + .05f * (y / (float)E);
                        float v = dalle > 0 ? 0 : (meneau > 0 ? dedans * .25f : dedans);
                        var c = new Color(reflet * .7f, reflet * .85f, reflet) + teinte * v * .9f + (dalle > 0 ? new Color(.09f, .1f, .11f) : Color.clear);
                        c.a = 1;
                        px[(e * E + y) * W + x] = c;
                    }
            }
            t.SetPixels32(px); t.Apply(true);
            return t;
        }

        /// <summary>Logo du jeu (512 × 128) : nom en police à traits, deux chevrons bleu et orange, fond sombre transparent au mur.</summary>
        static Texture2D TextureLogo(Color violet, Color magenta)
        {
            const int W = 512, H = 128;
            var t = new Texture2D(W, H, TextureFormat.RGBA32, true) { name = "Logo", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float v = y / (float)H, u = x / (float)W;
                    var c = Color.Lerp(violet, magenta, u) * (.05f + .05f * v);
                    px[y * W + x] = c;
                }
            Cadre(px, W, H, 6, 6, W - 7, H - 7, 1.6f, Color.Lerp(violet, Color.white, .3f) * .8f, false);
            // chevrons « >> » aux couleurs des côtés, puis le nom ; passe AAA 4 (jury n°3 : « ICKDRIVI », coupé) : le nom faisait
            // 464 px centré à 290 (de 58 à 522 sur 512, sur les chevrons et hors de la texture) ; à 40 px de haut il fait 357 px,
            // de 124 à 486 (pente comprise), avec une marge de 20 px au cadre et aux chevrons
            for (int k = 0; k < 2; k++)
            {
                float x = 32 + k * 22; var c = k == 0 ? EQ[0] : EQ[1];
                Ligne(px, W, H, x, 88, x + 20, 64, 6, c); Ligne(px, W, H, x + 20, 64, x, 40, 6, c);
            }
            Texte(px, W, H, "KICKDRIVE", 302, 44, 40, 5, new Color(.97f, .96f, 1f), .14f);
            t.SetPixels32(px); t.Apply(true);
            return t;
        }

        /// <summary>
        /// Plateau des commentateurs, entre le terrain et le mur LED : estrade, desk courbe à bandeau lumineux (bandeau du stade),
        /// trois commentateurs assis face au terrain, moniteurs, deux totems d'écran (score) de chaque côté.
        /// </summary>
        void DeskStudio(Decor d, Transform T, Color accent)
        {
            var bois = new Lot(); var gens = new Lot(); var peau = new Lot(); var noir = new Lot(); var bandeau = new Lot();
            var c = new Vector3(0, 0, 50.5f);
            bois.Boite(c + Vector3.up * .4f, new Vector3(20, .8f, 6), Quaternion.identity);
            // desk en trois pans (léger arc), face vers le terrain
            for (int i = -1; i <= 1; i++)
            {
                var r = Quaternion.Euler(0, i * 12, 0);
                var p = c + new Vector3(i * 5.4f, 1.35f, -1.2f + Mathf.Abs(i) * .55f);
                bois.Boite(p, new Vector3(5.6f, 1.1f, 1.1f), r);
                bois.Boite(p + Vector3.up * .6f + r * Vector3.forward * .1f, new Vector3(5.8f, .08f, 1.4f), r);
                var f = p + r * Vector3.back * .56f;
                Vector3 ax = r * Vector3.right * 2.7f;
                bandeau.Quad(f - ax + Vector3.down * .2f, f + ax + Vector3.down * .2f, f + ax + Vector3.up * .2f, f - ax + Vector3.up * .2f, r * Vector3.back,
                    new Vector2(0, 0), new Vector2(1.2f, 0), new Vector2(1.2f, 1), new Vector2(0, 1));
                // commentateur assis derrière le desk (buste, tête, épaules), et son moniteur (dos vers le terrain)
                var s = p + r * Vector3.forward * 1.3f;
                gens.Boite(s + Vector3.up * .55f, new Vector3(.55f, .75f, .32f), r);
                peau.Boite(s + Vector3.up * 1.12f, new Vector3(.24f, .3f, .26f), r);
                noir.Boite(p + Vector3.up * .95f + r * Vector3.forward * .25f, new Vector3(1.1f, .6f, .06f), r);
            }
            Piece("Desk", T, bois, Mat(new Color(.06f, .055f, .07f), .7f, .2f));
            Piece("Commentateurs", T, gens, Mat(new Color(.1f, .1f, .13f), .3f));
            Piece("Commentateurs (têtes)", T, peau, Mat(new Color(.55f, .42f, .34f), .25f));
            Piece("Moniteurs", T, noir, Mat(new Color(.015f, .015f, .02f), .8f, .4f));
            Piece("Bandeau du desk", T, bandeau, ledMat);
            // totems d'écran aux deux bouts de l'estrade (score de l'arène)
            var cadre = new Lot();
            foreach (float sx in new[] { -1f, 1f })
            {
                var pos = c + new Vector3(sx * 12.5f, 4.2f, .5f);
                cadre.Boite(pos + Vector3.down * 2.6f, new Vector3(.6f, 2.4f, .6f), Quaternion.identity);
                TableauEcran(d, T, pos, 0, 6, 3, cadre);
            }
            Habiller(Piece("Totems", T, cadre, Mat(new Color(.02f, .02f, .025f), .4f)), Peint, .4f, 1.5f);
        }

        /* ---------- dôme : charpente, projecteurs, anneau LED, cube vidéo ---------- */

        /// <summary>
        /// Charpente du toit du dôme (au-dessus de l'anneau du haut, contour P/N, de d0 à d1 du bord des tribunes) : membrane du toit,
        /// anneau de treillis au bord intérieur, poutres rayonnantes en treillis, projecteurs modélisés sous l'anneau (étrier,
        /// corps, visière, lentille), anneau LED sur la face intérieure. Les lentilles vont dans <paramref name="lentilles"/>,
        /// le ruban LED dans <paramref name="anneau"/>.
        /// </summary>
        static void Charpente(Lot toit, Lot fer, Lot lentilles, Lot anneau, List<Vector2> P, List<Vector2> N, float d0, float d1, float y0, float y1)
        {
            Vector3 W(int k, float dd, float y) { var p = P[k] + N[k] * dd; return new Vector3(p.x, y, p.y); }
            for (int i = 0; i + 1 < P.Count; i++)
            {
                // membrane (dessus et dessous), bord intérieur
                toit.Quad(W(i, d0, y0), W(i + 1, d0, y0), W(i + 1, d1, y1), W(i, d1, y1), Vector3.down);
                toit.Quad(W(i, d0, y0 + 1.4f), W(i + 1, d0, y0 + 1.4f), W(i + 1, d1, y1 + 1.4f), W(i, d1, y1 + 1.4f), Vector3.up);
                // anneau de treillis sous le bord intérieur
                Treillis(fer, W(i, d0 + 1, y0 - 1.6f), W(i + 1, d0 + 1, y0 - 1.6f), 2.2f, Vector3.up);
                // anneau LED : bande lumineuse sur la face intérieure du treillis
                var a = W(i, d0 - .15f, y0 - 1.6f); var b = W(i + 1, d0 - .15f, y0 - 1.6f); var dedans = -new Vector3(N[i].x, 0, N[i].y);
                float lu = Vector3.Distance(a, b) / 24f;
                anneau.Quad(a + Vector3.down * .55f, b + Vector3.down * .55f, b + Vector3.up * .55f, a + Vector3.up * .55f, dedans,
                    new Vector2(0, 0), new Vector2(lu, 0), new Vector2(lu, 1), new Vector2(0, 1));
                // projecteurs accrochés sous l'anneau, tous les ~9 m, tournés vers le terrain
                var a2 = W(i, d0 + 1, y0 - 3.1f); var b2 = W(i + 1, d0 + 1, y0 - 3.1f);
                float l = Vector3.Distance(a2, b2); int n = Mathf.Max(1, Mathf.RoundToInt(l / 9));
                var rot = Quaternion.LookRotation((dedans + Vector3.down * 1.1f).normalized, Vector3.up);
                for (int k = 0; k < n; k++)
                {
                    var c = Vector3.Lerp(a2, b2, (k + .5f) / n);
                    fer.Boite(c + Vector3.up * .55f, new Vector3(.15f, .9f, .15f), Quaternion.identity);
                    fer.Boite(c + rot * Vector3.right * .75f, new Vector3(.12f, .12f, .9f), rot);
                    fer.Boite(c - rot * Vector3.right * .75f, new Vector3(.12f, .12f, .9f), rot);
                    fer.Boite(c - rot * Vector3.forward * .35f, new Vector3(1.25f, 1.25f, 1.1f), rot);
                    fer.Boite(c + rot * Vector3.forward * .4f + rot * Vector3.up * .55f, new Vector3(1.25f, .08f, .5f), rot);   // visière
                    var f = c + rot * Vector3.forward * .22f; Vector3 ax = rot * Vector3.right * .42f, ay = rot * Vector3.up * .42f;
                    lentilles.Quad(f - ax - ay, f + ax - ay, f + ax + ay, f - ax + ay, rot * Vector3.forward);
                }
                // poutre rayonnante en treillis, une tous les deux points du contour
                if (i % 2 == 0) Treillis(fer, W(i, d0 + 1, y0 - 1.6f), W(i, d1 + 2, y1 - 1.2f), 1.6f, Vector3.up);
            }
        }

        /// <summary>
        /// Cube vidéo au-dessus du centre (bas à 38 m : hors du cadre de la caméra de diffusion, visible des caméras basses et
        /// de l'entrée des équipes) : quatre écrans de score, chapeau et socle à bandeau lumineux, porté par deux poutres
        /// maîtresses en treillis tendues d'un bord à l'autre du toit, élingues.
        /// </summary>
        void CubeVideo(Decor d, Transform T, Lot fer, float bordX, float toitY)
        {
            const float Yb = 38.5f, S = 8.5f, Hc = 8f;
            var cadre = new Lot(); var bande = new Lot();
            var c = new Vector3(0, Yb + Hc / 2, 0);
            TableauEcran(d, T, c + new Vector3(0, 0, -S - .05f), 0, S * 2 - 1, Hc - 1.2f, cadre);
            TableauEcran(d, T, c + new Vector3(0, 0, S + .05f), 180, S * 2 - 1, Hc - 1.2f, cadre);
            TableauEcran(d, T, c + new Vector3(-S - .05f, 0, 0), 90, S * 2 - 1, Hc - 1.2f, cadre);
            TableauEcran(d, T, c + new Vector3(S + .05f, 0, 0), -90, S * 2 - 1, Hc - 1.2f, cadre);
            cadre.Boite(c, new Vector3(S * 2 - .4f, Hc, S * 2 - .4f), Quaternion.identity);
            // socle et chapeau : bandes lumineuses (bandeau du stade) sur les quatre côtés
            foreach (float y in new[] { Yb - .7f, Yb + Hc + .7f })
            {
                cadre.Boite(new Vector3(0, y, 0), new Vector3(S * 2 + .8f, 1.4f, S * 2 + .8f), Quaternion.identity);
                for (int f = 0; f < 4; f++)
                {
                    var r = Quaternion.Euler(0, f * 90, 0); var o = new Vector3(0, y, 0) + r * Vector3.back * (S + .45f); var ax = r * Vector3.right * (S + .4f);
                    bande.Quad(o - ax + Vector3.down * .45f, o + ax + Vector3.down * .45f, o + ax + Vector3.up * .45f, o - ax + Vector3.up * .45f, r * Vector3.back,
                        new Vector2(0, 0), new Vector2(1.4f, 0), new Vector2(1.4f, 1), new Vector2(0, 1));
                }
            }
            Habiller(Piece("Cube vidéo", T, cadre, Mat(new Color(.025f, .025f, .03f), .5f, .4f)), Peint, .5f, 1.5f);
            Piece("Cube vidéo (bandeaux)", T, bande, ledMat);
            // poutres maîtresses et élingues
            const float Yp = 50f;
            // deux poutres parallèles d'un côté du toit à l'autre (axe des buts), sur des mâts posés sur le toit ; rien côté caméra
            foreach (float sz in new[] { -5f, 5f })
            {
                Treillis(fer, new Vector3(-bordX, Yp, sz), new Vector3(bordX, Yp, sz), 2.6f, Vector3.up);
                foreach (float sx in new[] { -1f, 1f }) Treillis(fer, new Vector3(sx * bordX, toitY, sz), new Vector3(sx * bordX, Yp + 1.3f, sz), 2.2f, Vector3.right);
            }
            for (float x = -bordX + 12; x < bordX - 6; x += 12) Treillis(fer, new Vector3(x, Yp, -5), new Vector3(x, Yp, 5), 1.4f, Vector3.up);
            foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f })
                    Poutre(fer, new Vector3(sx * S * .8f, Yb + Hc + 1.4f, sz * S * .8f), new Vector3(sx * 3, Yp - 1.3f, sz * 5), .08f);
        }

        /* ---------- plein air : silhouette de ville ---------- */

        static readonly string[] ENSEIGNES = { "ZYLOR", "KELVA", "TOVRA", "MORAKI", "VEXO", "ORIMA", "SKARN", "DUNEO" };

        /// <summary>
        /// Ville autour de l'arène : tours à retraits, flèches et couronnes, barres basses, châteaux d'eau, antennes à feu rouge,
        /// enseignes lumineuses (noms inventés), fenêtres décalées d'un immeuble à l'autre. Jamais dans l'axe arrière de la caméra
        /// de diffusion.
        /// </summary>
        void Ville(Transform T)
        {
            var h = new Hasard01(31);
            var ville = new Lot(); var toits = new Lot(); var feux = new Lot(); var ens = new Lot();
            // passe AAA 4 (jury n°3 : « immeubles = boîtes à fenêtres répétées ») : trois familles de façades, chacune son matériau
            // (3 appels de dessin au lieu d'un) : logements aux fenêtres chaudes (ville), bureaux en mur-rideau froid à étages
            // allumés (bureaux), brique sombre aux fenêtres rares (brique)
            var bureaux = new Lot(); var brique = new Lot();
            const int NE = 8;
            for (int i = 0; i < 95; i++)
            {
                float a = h.Val() * Mathf.PI * 2, r = 235 + h.Val() * 240;
                var p = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                if (p.z < -150 && Mathf.Abs(p.x) < 160) continue;
                float type = h.Val();
                float lx = 12 + h.Val() * 20, lz = 12 + h.Val() * 20, yaw = h.Val() * 90;
                var q = Quaternion.Euler(0, yaw, 0);
                var dec = new Vector2(Mathf.Floor(h.Val() * 8) / 8f, Mathf.Floor(h.Val() * 8) / 8f);
                float tuile = 20 + h.Val() * 8, sommet;
                float fam = h.Val();
                var facade = type >= .8f || (type >= .35f && fam < .5f) ? bureaux : type < .35f && fam < .45f ? brique : ville;
                if (type < .35f)
                {
                    // barre basse, large
                    float hy = 14 + h.Val() * 18; lx *= 1.8f;
                    facade.Boite(p + Vector3.up * hy / 2, new Vector3(lx, hy, lz), q, null, tuile, dec);
                    sommet = hy;
                    toits.Boite(p + Vector3.up * (hy + .6f), new Vector3(lx + .6f, 1.2f, lz + .6f), q);
                    if (h.Val() < .5f)
                    {
                        // château d'eau sur pieds
                        var w = p + q * new Vector3(lx * .25f, 0, 0) + Vector3.up * hy;
                        toits.Boite(w + Vector3.up * 3.5f, new Vector3(3.2f, 3f, 3.2f), q);
                        toits.Boite(w + Vector3.up * 1f, new Vector3(2.4f, 2f, 2.4f), q);
                    }
                }
                else if (type < .8f)
                {
                    // tour à un ou deux retraits
                    float hy = 40 + h.Val() * h.Val() * 70, y = 0, k = 1;
                    int etages = 1 + (h.Val() < .6f ? 1 : 0) + (h.Val() < .3f ? 1 : 0);
                    for (int e = 0; e < etages; e++)
                    {
                        float he = hy * (e == 0 ? .6f : .4f / (etages - 1));
                        facade.Boite(p + Vector3.up * (y + he / 2), new Vector3(lx * k, he, lz * k), q, null, tuile, dec);
                        y += he; k *= .72f;
                        toits.Boite(p + Vector3.up * (y + .4f), new Vector3(lx * k / .72f + .4f, .8f, lz * k / .72f + .4f), q);
                    }
                    sommet = y;
                    if (h.Val() < .55f)
                    {
                        // flèche ou antenne à feu rouge
                        float fl = 10 + h.Val() * 22;
                        toits.Boite(p + Vector3.up * (y + fl / 2), new Vector3(.8f, fl, .8f), q);
                        feux.Boite(p + Vector3.up * (y + fl + .5f), new Vector3(1.4f, 1.4f, 1.4f), q);
                    }
                }
                else
                {
                    // tour fine à couronne lumineuse
                    float hy = 60 + h.Val() * 60; lx *= .75f; lz *= .75f;
                    facade.Boite(p + Vector3.up * hy / 2, new Vector3(lx, hy, lz), q, null, tuile, dec);
                    toits.Boite(p + Vector3.up * (hy + 2.5f), new Vector3(lx * .8f, 5, lz * .8f), q);
                    var couronne = p + Vector3.up * (hy - 1.5f);
                    ens.Boite(couronne, new Vector3(lx + .3f, 1.2f, lz + .3f), q, null, 0, new Vector2(0, 7.5f / NE));
                    sommet = hy + 5;
                    feux.Boite(p + Vector3.up * (sommet + .7f), new Vector3(1.2f, 1.2f, 1.2f), q);
                }
                // enseigne inventée sur le toit (une sur trois), tournée vers le stade
                if (h.Val() < .34f && sommet < 90)
                {
                    int e = Mathf.FloorToInt(h.Val() * NE) % NE;
                    var vers = Quaternion.LookRotation(new Vector3(p.x, 0, p.z));
                    float le = 16 + h.Val() * 8, he = le / 4.5f;
                    var o = p + Vector3.up * (sommet + he / 2 + 1.4f) - vers * Vector3.forward * (Mathf.Min(lx, lz) * .4f);
                    Vector3 ax = vers * Vector3.right * (le / 2), ay = Vector3.up * (he / 2);
                    float v0 = e / (float)NE, v1 = (e + 1) / (float)NE;
                    ens.Quad(o - ax - ay, o + ax - ay, o + ax + ay, o - ax + ay, vers * Vector3.back, new Vector2(0, v0), new Vector2(1, v0), new Vector2(1, v1), new Vector2(0, v1));
                    toits.Boite(o + Vector3.down * (he / 2 + .7f), new Vector3(le * .8f, 1.4f, .4f), vers);
                }
            }
            var fen = TextureFenetres();
            var villeMat = Mat(new Color(.11f, .095f, .13f), .35f, 0, new Color(1f, .74f, .45f) * 1.2f, fen); villeMat.SetTexture("_EmissionMap", fen);
            Piece("Ville", T, ville, villeMat);
            var tb = TextureBureaux();
            var bureauxMat = Mat(new Color(.07f, .09f, .12f), .8f, .3f, new Color(.78f, .9f, 1.1f) * 1.25f, tb); bureauxMat.SetTexture("_EmissionMap", tb);
            Piece("Bureaux", T, bureaux, bureauxMat);
            // brique : même trame de fenêtres que les logements, décalée d'un demi-étage, mur rouge sombre et lueur plus rare et plus orangée
            var briqueMat = Mat(new Color(.2f, .09f, .07f), .2f, 0, new Color(1f, .6f, .3f) * .6f, fen); briqueMat.SetTexture("_EmissionMap", fen);
            briqueMat.SetTextureOffset("_BaseMap", new Vector2(.5f, .0625f)); briqueMat.SetTextureOffset("_EmissionMap", new Vector2(.5f, .0625f));
            Piece("Brique", T, brique, briqueMat);
            Piece("Toits", T, toits, Mat(new Color(.07f, .06f, .08f), .3f));
            Piece("Feux d'obstacle", T, feux, Mat(Color.black, 0, 0, new Color(2.4f, .25f, .15f)));
            var te = TextureEnseignes(NE);
            var em = Mat(Color.black, .4f, 0, Color.white * 1.5f, te); em.SetTexture("_EmissionMap", te);
            Piece("Enseignes", T, ens, em);
        }

        /// <summary>Enseignes lumineuses (256 × 64·n) : un nom inventé par bande, couleur néon, halo doux ; la dernière bande est un liseré.</summary>
        static Texture2D TextureEnseignes(int n)
        {
            const int W = 256, B = 64; int H = B * n;
            var t = new Texture2D(W, H, TextureFormat.RGBA32, true) { name = "Enseignes", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            var px = new Color32[W * H];
            Color[] neon = { new Color(1f, .3f, .62f), new Color(.3f, .9f, 1f), new Color(1f, .72f, .25f), new Color(.5f, 1f, .62f), new Color(.75f, .45f, 1f) };
            for (int i = 0; i < px.Length; i++) px[i] = new Color(.01f, .01f, .015f);
            for (int e = 0; e < n; e++)
            {
                var c = neon[e % neon.Length];
                if (e == n - 1) { for (int y = e * B; y < (e + 1) * B; y++) for (int x = 0; x < W; x++) px[y * W + x] = c * .9f; continue; }
                var mot = ENSEIGNES[e % ENSEIGNES.Length];
                // halo (trait épais, faible) puis cœur clair
                Texte(px, W, H, mot, W / 2f, e * B + 16, 32, 7, c * .35f, .1f);
                Texte(px, W, H, mot, W / 2f, e * B + 16, 32, 3.2f, c, .1f);
                Texte(px, W, H, mot, W / 2f, e * B + 16, 32, 1.2f, Color.Lerp(c, Color.white, .7f), .1f);
            }
            t.SetPixels32(px); t.Apply(true);
            return t;
        }
    }
}
