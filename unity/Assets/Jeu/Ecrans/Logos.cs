using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Kickdrive.Ecrans
{
    /// <summary>
    /// Passe AAA 3 (jury 2, point 10) : générateur de logos à partir d'une graine (le nom ou le sigle) : une forme (rond, écu,
    /// hexagone, losange, badge à pointe, bouclier, carré arrondi), un motif découpé dans la forme (parti, bande, chevron, étoile,
    /// éclair, fasce) et le monogramme posé par-dessus. Tout est dessiné (Painter2D), formes géométriques simples et couleurs du club
    /// ou de la catégorie : rien ne reprend le logo d'une vraie marque ou d'un vrai club (docs/JURIDIQUE.md).
    /// </summary>
    public static class Logo
    {
        public enum Forme { Rond, Ecu, Hexagone, Losange, Badge, Bouclier, Carre }
        public enum Motif { Parti, Bande, Chevron, Etoile, Eclair, Fasce, Aucun }

        static readonly Forme[] CLUBS = { Forme.Ecu, Forme.Rond, Forme.Hexagone, Forme.Losange, Forme.Badge, Forme.Bouclier };
        static readonly Forme[] MARQUES = { Forme.Rond, Forme.Hexagone, Forme.Losange, Forme.Carre, Forme.Badge };
        static readonly Motif[] MOTIFS = { Motif.Parti, Motif.Bande, Motif.Chevron, Motif.Etoile, Motif.Eclair, Motif.Fasce };

        /// <summary>Graine stable d'un texte (FNV-1a) : le même club garde le même logo d'une partie à l'autre.</summary>
        public static uint Graine(string s)
        {
            uint h = 2166136261;
            foreach (char c in s ?? "") { h ^= c; h *= 16777619; }
            return h;
        }

        public static (Forme f, Motif m) Tirer(uint g, bool club)
        {
            var fs = club ? CLUBS : MARQUES;
            return (fs[(int)(g % (uint)fs.Length)], MOTIFS[(int)((g / 7) % (uint)MOTIFS.Length)]);
        }

        /// <summary>Place du monogramme dans la forme : décalage vertical et taille relative (les formes pointues en bas le portent plus haut).</summary>
        public static (float dy, float k) Place(Forme f) => f switch
        {
            Forme.Ecu => (-.06f, 1f), Forme.Bouclier => (-.06f, 1f), Forme.Badge => (-.08f, 1f),
            Forme.Losange => (0, .8f), Forme.Hexagone => (0, .95f), _ => (0, 1f),
        };

        /// <summary>Contour de la forme, en unités (−1..1, y vers le bas), convexe et dans le sens horaire à l'écran.</summary>
        public static List<Vector2> Contour(Forme f)
        {
            var l = new List<Vector2>();
            switch (f)
            {
                case Forme.Rond:
                    for (int i = 0; i < 48; i++) { float a = i / 48f * Mathf.PI * 2; l.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * .96f); }
                    break;
                case Forme.Hexagone:
                    for (int i = 0; i < 6; i++) { float a = (-90 + 60 * i) * Mathf.Deg2Rad; l.Add(new Vector2(Mathf.Cos(a) * .98f, Mathf.Sin(a) * .98f)); }
                    break;
                case Forme.Losange:
                    l.Add(new Vector2(0, -1)); l.Add(new Vector2(.94f, 0)); l.Add(new Vector2(0, 1)); l.Add(new Vector2(-.94f, 0));
                    break;
                case Forme.Badge:
                    l.Add(new Vector2(-.86f, -.9f)); l.Add(new Vector2(.86f, -.9f)); l.Add(new Vector2(.86f, .34f)); l.Add(new Vector2(0, .98f)); l.Add(new Vector2(-.86f, .34f));
                    break;
                case Forme.Carre:
                    {
                        const float R = .32f, M = .92f;
                        var cs = new[] { new Vector2(M - R, -M + R), new Vector2(M - R, M - R), new Vector2(-M + R, M - R), new Vector2(-M + R, -M + R) };
                        float[] a0 = { -90, 0, 90, 180 };
                        for (int k = 0; k < 4; k++) for (int i = 0; i <= 6; i++) { float a = (a0[k] + 90f * i / 6) * Mathf.Deg2Rad; l.Add(cs[k] + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * R); }
                    }
                    break;
                case Forme.Bouclier:
                    // bouclier d'origine du jeu (js/commun/ecussons.js), coins hauts en biais
                    l.Add(new Vector2(0, -.9f)); l.Add(new Vector2(.8f, -.6f)); l.Add(new Vector2(.8f, 0));
                    Bezier(l, new Vector2(.8f, 0), new Vector2(.8f, .5f), new Vector2(.4f, .8f), new Vector2(0, .95f));
                    Bezier(l, new Vector2(0, .95f), new Vector2(-.4f, .8f), new Vector2(-.8f, .5f), new Vector2(-.8f, 0));
                    l.Add(new Vector2(-.8f, -.6f));
                    break;
                default: // écu à chef droit
                    l.Add(new Vector2(-.84f, -.9f)); l.Add(new Vector2(.84f, -.9f)); l.Add(new Vector2(.84f, .02f));
                    Bezier(l, new Vector2(.84f, .02f), new Vector2(.84f, .55f), new Vector2(.42f, .82f), new Vector2(0, .98f));
                    Bezier(l, new Vector2(0, .98f), new Vector2(-.42f, .82f), new Vector2(-.84f, .55f), new Vector2(-.84f, .02f));
                    break;
            }
            return l;
        }

        static void Bezier(List<Vector2> l, Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            for (int i = 1; i <= 10; i++)
            {
                float t = i / 10f, u = 1 - t;
                l.Add(u * u * u * a + 3 * u * u * t * b + 3 * u * t * t * c + t * t * t * d);
            }
        }

        /// <summary>Découpe un polygone (quelconque) par une forme convexe (Sutherland-Hodgman).</summary>
        static List<Vector2> Decouper(List<Vector2> sujet, List<Vector2> forme)
        {
            float aire = 0;
            for (int i = 0; i < forme.Count; i++) { var a = forme[i]; var b = forme[(i + 1) % forme.Count]; aire += a.x * b.y - b.x * a.y; }
            float sens = aire >= 0 ? 1 : -1;
            var sortie = sujet;
            for (int i = 0; i < forme.Count && sortie.Count > 0; i++)
            {
                var a = forme[i]; var b = forme[(i + 1) % forme.Count];
                float Cote(Vector2 p) => sens * ((b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x));
                var entree = sortie; sortie = new List<Vector2>();
                for (int j = 0; j < entree.Count; j++)
                {
                    var p = entree[j]; var q = entree[(j + 1) % entree.Count];
                    float cp = Cote(p), cq = Cote(q);
                    if (cp >= 0) sortie.Add(p);
                    if ((cp >= 0) != (cq >= 0)) sortie.Add(Vector2.Lerp(p, q, cp / (cp - cq)));
                }
            }
            return sortie;
        }

        static List<Vector2> Poly(params float[] xy) { var l = new List<Vector2>(); for (int i = 0; i + 1 < xy.Length; i += 2) l.Add(new Vector2(xy[i], xy[i + 1])); return l; }

        /// <summary>Le motif en polygones (unités), avant découpe par la forme.</summary>
        static IEnumerable<List<Vector2>> Pieces(Motif m)
        {
            switch (m)
            {
                case Motif.Parti: yield return Poly(0, -2, 2, -2, 2, 2, 0, 2); break;
                case Motif.Bande: yield return Poly(-2, 1.7f, 1.7f, -2, 2, -1.7f, -1.7f, 2); break;
                case Motif.Chevron:
                    yield return Poly(0, .05f, 2, -1.95f, 2, -1.45f, 0, .55f);
                    yield return Poly(0, .05f, 0, .55f, -2, -1.45f, -2, -1.95f);
                    break;
                case Motif.Fasce: yield return Poly(-2, .3f, 2, .3f, 2, .62f, -2, .62f); break;
                case Motif.Eclair: yield return Poly(.22f, -1.1f, -.42f, .1f, .02f, .1f, -.22f, 1.1f, .46f, -.16f, .02f, -.16f); break;
                case Motif.Etoile:
                    {
                        var e = new List<Vector2>(); var c = new Vector2(0, -.56f);
                        for (int i = 0; i < 10; i++) { float a = (-90 + 36 * i) * Mathf.Deg2Rad, r = i % 2 == 0 ? .22f : .09f; e.Add(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r); }
                        yield return e;
                    }
                    break;
            }
        }

        static void Remplir(Painter2D p, List<Vector2> l, Rect r, Color c)
        {
            if (l.Count < 3) return;
            p.fillColor = c; p.BeginPath(); p.MoveTo(Vers(l[0], r));
            for (int i = 1; i < l.Count; i++) p.LineTo(Vers(l[i], r));
            p.ClosePath(); p.Fill();
        }

        static Vector2 Vers(Vector2 u, Rect r) => new Vector2(r.center.x + u.x * r.width / 2, r.center.y + u.y * r.height / 2);

        /// <summary>Dessine le logo (forme, motif, biseau) dans <paramref name="r"/> ; le monogramme est un Label posé par l'appelant.</summary>
        public static void Dessiner(Painter2D p, Rect r, Forme f, Motif m, Color c0, Color c1)
        {
            if (r.width < 2 || r.height < 2) return;
            var forme = Contour(f);
            // ombre portée légère, puis la forme
            var ombre = new Rect(r.x, r.y + Mathf.Max(1, r.height * .03f), r.width, r.height);
            Remplir(p, forme, ombre, new Color(0, 0, 0, .35f));
            Remplir(p, forme, r, c0);
            foreach (var piece in Pieces(m)) Remplir(p, Decouper(piece, forme), r, c1);
            // biseau : reflet clair sur la moitié haute, liseré intérieur
            Remplir(p, Decouper(Poly(-2, -2, 2, -2, 2, -.15f, -2, .25f), forme), r, new Color(1, 1, 1, .08f));
            var dedans = new List<Vector2>(forme.Count); foreach (var u in forme) dedans.Add(u * .84f);
            p.lineJoin = LineJoin.Round;
            p.strokeColor = new Color(1, 1, 1, .16f); p.lineWidth = Mathf.Max(1, r.width * .025f);
            Contourner(p, dedans, r);
            p.strokeColor = new Color(0, 0, 0, .35f); p.lineWidth = Mathf.Max(1, r.width * .03f);
            Contourner(p, forme, r);
        }

        static void Contourner(Painter2D p, List<Vector2> l, Rect r)
        {
            p.BeginPath(); p.MoveTo(Vers(l[0], r));
            for (int i = 1; i < l.Count; i++) p.LineTo(Vers(l[i], r));
            p.ClosePath(); p.Stroke();
        }

        /// <summary>Seconde couleur lisible : si les deux couleurs sont trop proches, la seconde s'éclaircit ou s'assombrit.</summary>
        public static Color Contraste(Color c0, Color c1)
        {
            float l0 = .3f * c0.r + .59f * c0.g + .11f * c0.b, l1 = .3f * c1.r + .59f * c1.g + .11f * c1.b;
            if (Mathf.Abs(l0 - l1) > .14f || Vector3.Distance(new Vector3(c0.r, c0.g, c0.b), new Vector3(c1.r, c1.g, c1.b)) > .35f) return c1;
            return l0 > .5f ? Color.Lerp(c1, Color.black, .45f) : Color.Lerp(c1, Color.white, .45f);
        }

        /// <summary>Ombre du monogramme : lisible sur les deux couleurs du logo.</summary>
        public static void Monogramme(Label l)
        {
            l.style.color = Color.white;
            l.style.textShadow = new TextShadow { offset = new Vector2(0, 1), blurRadius = 2, color = new Color(0, 0, 0, .7f) };
        }
    }

    /// <summary>
    /// Passe AAA 3 (jury 2, point 6) : le logo du jeu dessiné (et non plus deux mots dans une police) : un emblème oblique (deux
    /// lames qui forment un « K » de vitesse, avec biseau), « KICKDRIVE » sur une plaque oblique sombre à biseau clair et barre
    /// d'accent, « MANAGER » en réserve sur une plaque à la couleur du club. Une seule hauteur à choisir ; tout suit.
    /// </summary>
    public sealed class LogoJeu : VisualElement
    {
        public LogoJeu(float h)
        {
            AddToClassList("logo-jeu"); pickingMode = PickingMode.Ignore;
            style.flexDirection = FlexDirection.Row; style.alignItems = Align.Center; style.flexShrink = 0; style.height = h;
            var em = new VisualElement { pickingMode = PickingMode.Ignore }; em.style.width = h * .95f; em.style.height = h; em.style.marginRight = h * .12f;
            em.generateVisualContent += Embleme; Add(em);
            Add(new Plaque("KICKDRIVE", h, false));
            var b = new Plaque("MANAGER", h * .78f, true); b.style.marginLeft = -h * .14f; b.style.alignSelf = Align.FlexEnd; Add(b);
        }

        static void Embleme(MeshGenerationContext mgc)
        {
            var e = mgc.visualElement; float w = e.layout.width, h = e.layout.height; if (float.IsNaN(w) || w < 2) return;
            var p = mgc.painter2D; float k = h * .26f;
            void Lame(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color col)
            { p.fillColor = col; p.BeginPath(); p.MoveTo(a); p.LineTo(b); p.LineTo(c); p.LineTo(d); p.ClosePath(); p.Fill(); }
            Color club = Dessin.Club, sombre = Color.Lerp(Dessin.Club, Color.black, .35f), clair = Color.Lerp(Dessin.Club, Color.white, .35f);
            // fût oblique, puis les deux lames du « K » ; chaque pièce a son biseau (face claire en haut, face sombre en bas)
            Lame(new Vector2(k, 0), new Vector2(k + h * .22f, 0), new Vector2(h * .22f, h), new Vector2(0, h), sombre);
            Lame(new Vector2(k, 0), new Vector2(k + h * .22f, 0), new Vector2(k + h * .17f, h * .2f), new Vector2(k - h * .05f, h * .2f), clair);
            Lame(new Vector2(w * .56f, 0), new Vector2(w, 0), new Vector2(w * .5f, h * .52f), new Vector2(w * .2f, h * .52f), club);
            Lame(new Vector2(w * .2f, h * .52f), new Vector2(w * .5f, h * .52f), new Vector2(w * .86f, h), new Vector2(w * .5f, h), sombre);
            p.strokeColor = new Color(1, 1, 1, .45f); p.lineWidth = Mathf.Max(1, h * .04f);
            p.BeginPath(); p.MoveTo(new Vector2(w * .58f, h * .03f)); p.LineTo(new Vector2(w * .97f, h * .03f)); p.Stroke();
        }

        /// <summary>Plaque oblique (parallélogramme) avec son mot : sombre à biseau et barre d'accent, ou pleine à la couleur du club.</summary>
        sealed class Plaque : VisualElement
        {
            readonly bool pleine;
            public Plaque(string mot, float h, bool pleine)
            {
                this.pleine = pleine; pickingMode = PickingMode.Ignore;
                style.height = h; style.flexShrink = 0; style.justifyContent = Justify.Center; style.paddingLeft = h * .42f; style.paddingRight = h * .42f;
                generateVisualContent += Dessiner;
                var l = new Label(mot) { pickingMode = PickingMode.Ignore }; l.AddToClassList("logo-jeu-t"); if (pleine) l.AddToClassList("logo-jeu-p");   // (pas « plein » : classe globale en position absolue, le mot sortait de sa plaque)
                l.style.fontSize = h * (pleine ? .5f : .56f); l.style.letterSpacing = h * (pleine ? .1f : .12f);
                l.style.paddingLeft = 0; l.style.paddingRight = 0; l.style.marginLeft = 0; l.style.marginRight = 0;
                Add(l);
            }

            void Dessiner(MeshGenerationContext mgc)
            {
                float w = layout.width, h = layout.height; if (float.IsNaN(w) || w < 2) return;
                var p = mgc.painter2D; float k = h * .3f;
                void Para(float y0, float y1, Color c)
                {
                    float x0 = k * (1 - y0 / h), x1 = k * (1 - y1 / h);
                    p.fillColor = c; p.BeginPath();
                    p.MoveTo(new Vector2(x0, y0)); p.LineTo(new Vector2(w - k + x0, y0)); p.LineTo(new Vector2(w - k + x1, y1)); p.LineTo(new Vector2(x1, y1));
                    p.ClosePath(); p.Fill();
                }
                if (pleine)
                {
                    Para(0, h, Dessin.Club);
                    Para(0, h * .16f, Color.Lerp(Dessin.Club, Color.white, .3f));
                    Para(h * .86f, h, Color.Lerp(Dessin.Club, Color.black, .3f));
                    return;
                }
                Para(0, h, new Color32(0x12, 0x18, 0x24, 0xf2));
                Para(0, h * .5f, new Color(1, 1, 1, .045f));                   // biseau : moitié haute plus claire
                Para(0, Mathf.Max(1, h * .05f), new Color(1, 1, 1, .28f));     // arête claire
                Para(h * .88f, h, Dessin.Club);                                // barre d'accent
            }
        }
    }
}
