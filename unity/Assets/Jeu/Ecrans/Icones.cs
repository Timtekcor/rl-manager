using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UIElements;

namespace Kickdrive.Ecrans
{
    /// <summary>
    /// Icônes au trait du navigateur (ICON et ic() de js/ecrans/base.js : grille 24 × 24, trait 1,8, bouts et angles ronds, couleur du texte),
    /// dessinées avec Painter2D à partir des mêmes tracés SVG (path, circle, rect).
    /// </summary>
    public sealed class Icone : VisualElement
    {
        /// <summary>Tracés copiés de ICON (js/ecrans/base.js), clés des onglets ; msg = mail.</summary>
        public static readonly Dictionary<string, string> ICON = new Dictionary<string, string>
        {
            ["home"] = "<path d=\"M3 11l9-8 9 8v9a1 1 0 0 1-1 1h-5v-6H9v6H4a1 1 0 0 1-1-1z\"/>",
            ["squad"] = "<circle cx=\"9\" cy=\"8\" r=\"3.5\"/><path d=\"M2.5 20c.8-3.6 3.4-5.5 6.5-5.5s5.7 1.9 6.5 5.5\"/><circle cx=\"17\" cy=\"9\" r=\"2.6\"/><path d=\"M16 14.6c2.6.2 4.6 1.9 5.4 5.4\"/>",
            ["tac"] = "<rect x=\"4\" y=\"3\" width=\"16\" height=\"18\" rx=\"2\"/><path d=\"M9 3v3h6V3M8 11h8M8 15h5\"/>",
            ["train"] = "<path d=\"M6.5 6.5v11M17.5 6.5v11M3.5 9v6M20.5 9v6M6.5 12h11\"/>",
            ["rec"] = "<circle cx=\"11\" cy=\"11\" r=\"6.5\"/><path d=\"M16 16l5 5\"/>",
            ["staff"] = "<rect x=\"3\" y=\"7\" width=\"18\" height=\"13\" rx=\"2\"/><path d=\"M8 7V5a2 2 0 0 1 2-2h4a2 2 0 0 1 2 2v2M3 13h18\"/>",
            ["comp"] = "<path d=\"M7 4h10v5a5 5 0 0 1-10 0z\"/><path d=\"M7 6H4v2a3 3 0 0 0 3 3M17 6h3v2a3 3 0 0 1-3 3M12 14v4M8 21h8\"/>",
            ["fin"] = "<circle cx=\"12\" cy=\"12\" r=\"8.5\"/><path d=\"M15 8.5c-.8-.7-1.8-1-3-1-2 0-3.3 1-3.3 2.4 0 3.3 6.6 1.7 6.6 5 0 1.4-1.4 2.6-3.3 2.6-1.3 0-2.6-.4-3.3-1.2M12 5.5v13\"/>",
            ["world"] = "<circle cx=\"12\" cy=\"12\" r=\"8.5\"/><path d=\"M3.5 12h17M12 3.5c2.5 2.6 3.5 5.4 3.5 8.5s-1 5.9-3.5 8.5c-2.5-2.6-3.5-5.4-3.5-8.5s1-5.9 3.5-8.5z\"/>",
            ["msg"] = "<rect x=\"3\" y=\"5\" width=\"18\" height=\"14\" rx=\"2\"/><path d=\"M3 7l9 6 9-6\"/>",
        };

        readonly string svg;

        public Icone(string cle, float taille = 18)
        {
            ICON.TryGetValue(cle, out svg);
            AddToClassList("icone");
            pickingMode = PickingMode.Ignore;
            style.width = taille; style.height = taille; style.flexShrink = 0;
            generateVisualContent += Dessiner;
            // la couleur suit celle du bouton (survol, onglet actif)
            RegisterCallback<CustomStyleResolvedEvent>(_ => MarkDirtyRepaint());
        }

        static readonly Regex Element = new Regex("<(path|circle|rect)([^>]*)/>");
        static readonly Regex Attribut = new Regex("([a-z]+)=\"([^\"]*)\"");
        static readonly Regex Jeton = new Regex(@"[A-Za-z]|-?(?:\d+\.?\d*|\.\d+)(?:e-?\d+)?");

        void Dessiner(MeshGenerationContext mgc)
        {
            if (svg == null) return;
            var r = contentRect; float k = Mathf.Min(r.width, r.height) / 24f;
            if (k <= 0) return;
            var p = mgc.painter2D;
            p.strokeColor = resolvedStyle.color; p.lineWidth = 1.8f * k; p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round;
            Vector2 P(float x, float y) => new Vector2(x * k, y * k);
            foreach (Match m in Element.Matches(svg))
            {
                var a = new Dictionary<string, string>();
                foreach (Match t in Attribut.Matches(m.Groups[2].Value)) a[t.Groups[1].Value] = t.Groups[2].Value;
                float F(string n) => a.TryGetValue(n, out var v) ? float.Parse(v, CultureInfo.InvariantCulture) : 0;
                p.BeginPath();
                if (m.Groups[1].Value == "circle") { p.Arc(P(F("cx"), F("cy")), F("r") * k, 0, 360); p.ClosePath(); }
                else if (m.Groups[1].Value == "rect")
                {
                    float x = F("x"), y = F("y"), w = F("width"), h = F("height"), rr = F("rx");
                    p.MoveTo(P(x + rr, y)); p.LineTo(P(x + w - rr, y)); p.ArcTo(P(x + w, y), P(x + w, y + rr), rr * k);
                    p.LineTo(P(x + w, y + h - rr)); p.ArcTo(P(x + w, y + h), P(x + w - rr, y + h), rr * k);
                    p.LineTo(P(x + rr, y + h)); p.ArcTo(P(x, y + h), P(x, y + h - rr), rr * k);
                    p.LineTo(P(x, y + rr)); p.ArcTo(P(x, y), P(x + rr, y), rr * k); p.ClosePath();
                }
                else Chemin(p, a.TryGetValue("d", out var d) ? d : "", k);
                p.Stroke();
            }
        }

        /// <summary>Tracé SVG (M L H V C S Q A Z, absolus et relatifs) en Painter2D, à l'échelle k.</summary>
        static void Chemin(Painter2D p, string d, float k)
        {
            var j = new List<string>(); foreach (Match t in Jeton.Matches(d)) j.Add(t.Value);
            int i = 0; char cmd = 'M'; Vector2 c = Vector2.zero, depart = Vector2.zero, ctrl = Vector2.zero; char prec = ' ';
            float N() => float.Parse(j[i++], CultureInfo.InvariantCulture);
            Vector2 S(Vector2 v) => v * k;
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
                            Arc(p, c, fin, (rx + ry) / 2, grand, horaire, k); c = fin; break;
                        }
                    case 'Z': c = depart; p.ClosePath(); break;
                    default: i++; break;
                }
                prec = cmd;
            }
        }

        /// <summary>Arc SVG circulaire (rayon r) de a à b, converti en centre et angles pour Painter2D.Arc.</summary>
        static void Arc(Painter2D p, Vector2 a, Vector2 b, float r, bool grand, bool horaire, float k)
        {
            var m = (a + b) / 2; var dv = b - a; float dist = dv.magnitude;
            if (dist < 1e-5f) return;
            r = Mathf.Max(r, dist / 2);
            float h = Mathf.Sqrt(Mathf.Max(0, r * r - dist * dist / 4));
            var n = new Vector2(-dv.y, dv.x) / dist;
            // y vers le bas : « horaire » à l'écran ; centre du côté qui donne le bon sens et la bonne taille d'arc
            var centre = m + n * h * (grand == horaire ? -1 : 1);
            float a0 = Mathf.Atan2(a.y - centre.y, a.x - centre.x) * Mathf.Rad2Deg, a1 = Mathf.Atan2(b.y - centre.y, b.x - centre.x) * Mathf.Rad2Deg;
            p.Arc(centre * k, r * k, a0, a1, horaire ? ArcDirection.Clockwise : ArcDirection.CounterClockwise);
        }
    }
}
