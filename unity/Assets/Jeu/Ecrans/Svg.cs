using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UIElements;

namespace Kickdrive.Ecrans
{
    /// <summary>
    /// Petit rendu SVG en Painter2D, pour reprendre tels quels les dessins de la version navigateur
    /// (icônes de base.js, visages de visages.js) : path (M L H V C S Q A Z, absolus et relatifs),
    /// circle, ellipse, rect (rx), groupes g ; fill, stroke, stroke-width, opacity, fill-opacity,
    /// stroke-opacity, stroke-linecap, et transform translate/scale (uniforme) sur g.
    /// </summary>
    public static class Svg
    {
        /// <summary>Style hérité : ce que les éléments reçoivent quand ils ne disent rien (fill noir, pas de trait, comme en SVG).</summary>
        public struct Etat
        {
            public Color? Fond, Trait;
            public float Largeur, Opacite, OpFond, OpTrait;
            public bool Rond;
            public float Ech; public Vector2 Dep; // transformation : point × Ech + Dep (unités SVG → pixels)

            public static Etat Defaut(float k) => new Etat { Fond = Color.black, Trait = null, Largeur = 1, Opacite = 1, OpFond = 1, OpTrait = 1, Ech = k };
        }

        static readonly Regex Balise = new Regex("<(/?)(path|circle|ellipse|rect|g|svg)\\b([^>]*?)(/?)>");
        static readonly Regex Attribut = new Regex("([a-z-]+)=\"([^\"]*)\"");
        static readonly Regex Jeton = new Regex(@"[A-Za-z]|-?(?:\d+\.?\d*|\.\d+)(?:e-?\d+)?");
        static readonly Regex Transfo = new Regex(@"(translate|scale)\(([^)]*)\)");

        static float Nb(string v) => float.Parse(v, CultureInfo.InvariantCulture);

        /// <summary>Dessine le fragment <paramref name="svg"/> avec le style de départ <paramref name="e"/>.</summary>
        public static void Dessiner(Painter2D p, string svg, Etat e)
        {
            var pile = new Stack<Etat>();
            foreach (Match m in Balise.Matches(svg))
            {
                if (m.Groups[1].Value == "/") { if (pile.Count > 0) e = pile.Pop(); continue; }
                string nom = m.Groups[2].Value;
                var a = new Dictionary<string, string>();
                foreach (Match t in Attribut.Matches(m.Groups[3].Value)) a[t.Groups[1].Value] = t.Groups[2].Value;
                var s = Appliquer(e, a);
                if (nom == "g" || nom == "svg")
                {
                    if (m.Groups[4].Value != "/") { pile.Push(e); e = s; }
                    continue;
                }
                Forme(p, nom, a, s);
            }
        }

        static Etat Appliquer(Etat e, Dictionary<string, string> a)
        {
            if (a.TryGetValue("fill", out var f)) e.Fond = f == "none" ? (Color?)null : Coul(f);
            if (a.TryGetValue("stroke", out var st)) e.Trait = st == "none" ? (Color?)null : Coul(st);
            if (a.TryGetValue("stroke-width", out var w)) e.Largeur = Nb(w);
            if (a.TryGetValue("opacity", out var o)) e.Opacite *= Nb(o);
            if (a.TryGetValue("fill-opacity", out var fo)) e.OpFond = Nb(fo);
            if (a.TryGetValue("stroke-opacity", out var so)) e.OpTrait = Nb(so);
            if (a.TryGetValue("stroke-linecap", out var lc)) e.Rond = lc == "round";
            if (a.TryGetValue("transform", out var tr))
                foreach (Match t in Transfo.Matches(tr))
                {
                    var v = t.Groups[2].Value.Split(new[] { ' ', ',' }, System.StringSplitOptions.RemoveEmptyEntries);
                    if (t.Groups[1].Value == "translate") e.Dep += e.Ech * new Vector2(Nb(v[0]), v.Length > 1 ? Nb(v[1]) : 0);
                    else e.Ech *= Nb(v[0]);
                }
            return e;
        }

        static Color Coul(string c) => ColorUtility.TryParseHtmlString(c, out var r) ? r : Color.black;

        static void Forme(Painter2D p, string nom, Dictionary<string, string> a, Etat e)
        {
            float F(string n) => a.TryGetValue(n, out var v) ? Nb(v) : 0;
            Vector2 P(float x, float y) => new Vector2(x, y) * e.Ech + e.Dep;
            p.BeginPath();
            switch (nom)
            {
                case "circle": p.Arc(P(F("cx"), F("cy")), F("r") * e.Ech, 0, 360); p.ClosePath(); break;
                case "ellipse": Ellipse(p, P(F("cx"), F("cy")), F("rx") * e.Ech, F("ry") * e.Ech); break;
                case "rect":
                    {
                        float x = F("x"), y = F("y"), w = F("width"), h = F("height"), rr = Mathf.Min(F("rx"), Mathf.Min(w, h) / 2);
                        if (rr <= 0) { p.MoveTo(P(x, y)); p.LineTo(P(x + w, y)); p.LineTo(P(x + w, y + h)); p.LineTo(P(x, y + h)); p.ClosePath(); break; }
                        float r = rr * e.Ech;
                        p.MoveTo(P(x + rr, y)); p.LineTo(P(x + w - rr, y)); p.ArcTo(P(x + w, y), P(x + w, y + rr), r);
                        p.LineTo(P(x + w, y + h - rr)); p.ArcTo(P(x + w, y + h), P(x + w - rr, y + h), r);
                        p.LineTo(P(x + rr, y + h)); p.ArcTo(P(x, y + h), P(x, y + h - rr), r);
                        p.LineTo(P(x, y + rr)); p.ArcTo(P(x, y), P(x + rr, y), r); p.ClosePath();
                        break;
                    }
                default: Chemin(p, a.TryGetValue("d", out var d) ? d : "", e); break;
            }
            if (e.Fond is Color cf) { cf.a *= e.Opacite * e.OpFond; p.fillColor = cf; p.Fill(); }
            if (e.Trait is Color ct && e.Largeur > 0)
            {
                ct.a *= e.Opacite * e.OpTrait; p.strokeColor = ct; p.lineWidth = e.Largeur * e.Ech;
                p.lineCap = e.Rond ? LineCap.Round : LineCap.Butt; p.lineJoin = e.Rond ? LineJoin.Round : LineJoin.Miter;
                p.Stroke();
            }
        }

        /// <summary>Ellipse en quatre courbes de Bézier.</summary>
        static void Ellipse(Painter2D p, Vector2 c, float rx, float ry)
        {
            const float K = .5523f; float kx = rx * K, ky = ry * K;
            p.MoveTo(c + new Vector2(rx, 0));
            p.BezierCurveTo(c + new Vector2(rx, ky), c + new Vector2(kx, ry), c + new Vector2(0, ry));
            p.BezierCurveTo(c + new Vector2(-kx, ry), c + new Vector2(-rx, ky), c + new Vector2(-rx, 0));
            p.BezierCurveTo(c + new Vector2(-rx, -ky), c + new Vector2(-kx, -ry), c + new Vector2(0, -ry));
            p.BezierCurveTo(c + new Vector2(kx, -ry), c + new Vector2(rx, -ky), c + new Vector2(rx, 0));
            p.ClosePath();
        }

        /// <summary>Tracé SVG (M L H V C S Q A Z, absolus et relatifs) en Painter2D.</summary>
        static void Chemin(Painter2D p, string d, Etat e)
        {
            var j = new List<string>(); foreach (Match t in Jeton.Matches(d)) j.Add(t.Value);
            int i = 0; char cmd = 'M'; Vector2 c = Vector2.zero, depart = Vector2.zero, ctrl = Vector2.zero; char prec = ' ';
            float N() => Nb(j[i++]);
            Vector2 S(Vector2 v) => v * e.Ech + e.Dep;
            while (i < j.Count)
            {
                if (char.IsLetter(j[i][0])) cmd = j[i++][0];
                bool rel = char.IsLower(cmd); Vector2 o = rel ? c : Vector2.zero;
                switch (char.ToUpper(cmd))
                {
                    case 'M': c = o + new Vector2(N(), N()); depart = c; p.MoveTo(S(c)); cmd = rel ? 'l' : 'L'; break;
                    case 'L': c = o + new Vector2(N(), N()); p.LineTo(S(c)); break;
                    case 'H': c = new Vector2((rel ? c.x : 0) + N(), c.y); p.LineTo(S(c)); break;
                    case 'V': c = new Vector2(c.x, (rel ? c.y : 0) + N()); p.LineTo(S(c)); break;
                    case 'C': { var c1 = o + new Vector2(N(), N()); var c2 = o + new Vector2(N(), N()); c = o + new Vector2(N(), N()); p.BezierCurveTo(S(c1), S(c2), S(c)); ctrl = c2; break; }
                    case 'S':
                        {
                            var c1 = "CcSs".IndexOf(prec) >= 0 ? 2 * c - ctrl : c;
                            var c2 = o + new Vector2(N(), N()); c = o + new Vector2(N(), N()); p.BezierCurveTo(S(c1), S(c2), S(c)); ctrl = c2; break;
                        }
                    case 'Q': { var q = o + new Vector2(N(), N()); c = o + new Vector2(N(), N()); p.QuadraticCurveTo(S(q), S(c)); ctrl = q; break; }
                    case 'A':
                        {
                            float rx = N(), ry = N(); N(); bool grand = N() != 0, horaire = N() != 0; var fin = o + new Vector2(N(), N());
                            Arc(p, c, fin, (rx + ry) / 2, grand, horaire, e); c = fin; break;
                        }
                    case 'Z': c = depart; p.ClosePath(); break;
                    default: i++; break;
                }
                prec = cmd;
            }
        }

        /// <summary>Arc SVG circulaire (rayon r) de a à b, converti en centre et angles pour Painter2D.Arc.</summary>
        static void Arc(Painter2D p, Vector2 a, Vector2 b, float r, bool grand, bool horaire, Etat e)
        {
            var m = (a + b) / 2; var dv = b - a; float dist = dv.magnitude;
            if (dist < 1e-5f) return;
            r = Mathf.Max(r, dist / 2);
            float h = Mathf.Sqrt(Mathf.Max(0, r * r - dist * dist / 4));
            var n = new Vector2(-dv.y, dv.x) / dist;
            // y vers le bas : « horaire » à l'écran ; centre du côté qui donne le bon sens et la bonne taille d'arc
            var centre = m + n * h * (grand == horaire ? -1 : 1);
            float a0 = Mathf.Atan2(a.y - centre.y, a.x - centre.x) * Mathf.Rad2Deg, a1 = Mathf.Atan2(b.y - centre.y, b.x - centre.x) * Mathf.Rad2Deg;
            p.Arc(centre * e.Ech + e.Dep, r * e.Ech, a0, a1, horaire ? ArcDirection.Clockwise : ArcDirection.CounterClockwise);
        }
    }
}
