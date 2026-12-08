using System.Collections.Generic;
using System.Text;
using Kickdrive.Coeur.Commun;
using UnityEngine;
using UnityEngine.UIElements;

namespace Kickdrive.Ecrans
{
    /// <summary>
    /// Avatar dessiné de la version navigateur (face() de js/commun/visages.js), au tracé près :
    /// traits tirés du hasard de l'id (mêmes que dans le navigateur), remplacés par les réglages du joueur (S.look).
    /// </summary>
    public sealed class VisageDessine : VisualElement
    {
        static readonly string[] SKIN = { "#f5d0b5", "#e9b896", "#d49c78", "#b67b56", "#8c593a", "#5e3a24" };
        static readonly string[] HAIRC = { "#18181d", "#2f2018", "#5a3822", "#8a5a2e", "#caa064", "#e6e0cf", "#a8382a", "#24357f", "#18181d" };

        /// <summary>FOPT : clés des réglages et nombre de choix de chacun (libellés u.visage.*).</summary>
        public static readonly (string k, int n)[] FOPT = { ("sk", 6), ("hc", 9), ("st", 7), ("beard", 2), ("hs", 2), ("gl", 3), ("ey", 3), ("mo", 3), ("nz", 3) };

        readonly string svg;

        public VisageDessine(string id, string c0, string c1)
        {
            svg = Svg(id, c0, c1);
            pickingMode = PickingMode.Ignore;
            generateVisualContent += m =>
            {
                float k = Mathf.Min(contentRect.width, contentRect.height) / 100f;
                if (k > 0) Kickdrive.Ecrans.Svg.Dessiner(m.painter2D, svg, Kickdrive.Ecrans.Svg.Etat.Defaut(k));
            };
        }

        /// <summary>S.look[id] (null si aucun réglage).</summary>
        public static JsonObjet Look(string id, bool creer = false)
        {
            var S = Jeu.I?.C?.S; if (S == null || string.IsNullOrEmpty(id)) return null;
            if (!(S.Autres.Get("look") is JsonObjet T)) { if (!creer) return null; T = new JsonObjet(); S.Autres["look"] = T; }
            if (!(T.Get(id) is JsonObjet L)) { if (!creer) return null; L = new JsonObjet(); T[id] = L; }
            return L;
        }

        /// <summary>Le joueur a-t-il changé au moins un trait de son visage ? (alors le dessin remplace la photo, comme dans le navigateur)</summary>
        public static bool Regle(string id) { var L = Look(id); return L != null && L.Cles.Count > 0; }

        public static int? Valeur(string id, string k) => Look(id)?.Get(k) is JsonNombre n ? n.Entier : (int?)null;

        /// <summary>Le SVG de face(id, col, …), tel que le navigateur le construit.</summary>
        public static string Svg(string id, string c0, string c1)
        {
            uint x = Visages.Hsh(id ?? ""); if (x == 0) x = 7;
            int n(int m) { x ^= x << 13; x ^= x >> 17; x ^= x << 5; return (int)(x % (uint)m); }
            string sk = SKIN[n(6)], hc = HAIRC[n(9)]; int st = n(7); bool beard = n(5) == 0; bool hs = st != 5 && n(4) != 0;
            int ey = n(3), mo = n(3), gl = n(6) == 0 ? 1 : 0, nz = n(3);
            var L = Look(id);
            int? V(string k) => L?.Get(k) is JsonNombre v ? v.Entier : (int?)null;
            if (V("sk") is int a) sk = SKIN[a]; if (V("hc") is int b) hc = HAIRC[b];
            if (V("st") is int c) { st = c; if (st == 5) hs = false; }
            if (V("beard") is int d) beard = d != 0; if (V("hs") is int e) hs = e != 0 && st != 5;
            if (V("ey") is int f) ey = f; if (V("mo") is int g) mo = g; if (V("gl") is int h) gl = h; if (V("nz") is int i) nz = i;

            var HAIR = new List<string>
            {
                $"<path d=\"M29.5 44c-1-17 8-25.5 20.5-25.5S71.5 27 70.5 44c-2-8-6-12-8-13-4 3-15 4-25 1-2 2-6 6-8 12z\" fill=\"{hc}\"/>",
                $"<path d=\"M29.5 42c-1-15 8-23.5 20.5-23.5S71.5 27 70.5 42c-3-7-9-10-20.5-10S32 35 29.5 42z\" fill=\"{hc}\" opacity=\".55\"/>",
                Boucles(hc),
                $"<path d=\"M27 50c-2-22 8-32 23-32s25 10 23 32c0 10 1 16 3 22-6-2-9-8-9-16V42c-4-3-12-6-17-6s-13 3-17 6v14c0 8-3 14-9 16 2-6 3-12 3-22z\" fill=\"{hc}\"/>",
                $"<path d=\"M44 21c2-6 10-6 12 0l1 13H43z\" fill=\"{hc}\"/><path d=\"M31 44c0-9 2-14 6-18M69 44c0-9-2-14-6-18\" stroke=\"{hc}\" stroke-opacity=\".4\" stroke-width=\"4\" fill=\"none\"/>",
                $"<path d=\"M28 40c0-15 9-23 22-23s22 8 22 23z\" fill=\"{c0}\"/><path d=\"M28 40h44c5 0 9 2 11 5H28z\" fill=\"{c1}\"/><circle cx=\"50\" cy=\"18\" r=\"2\" fill=\"{c1}\"/>",
                $"<path d=\"M29 44c-1-16 8-26 21-26s22 9 21 26c-1-5-4-10-7-12-8 4-20 4-30-2-2 3-4 8-5 14z\" fill=\"{hc}\"/>",
            };
            string eyes = ey == 2
                ? "<path d=\"M38 46q4-2.5 8 0M54 46q4-2.5 8 0\" stroke=\"#15151a\" stroke-width=\"2.6\" fill=\"none\" stroke-linecap=\"round\"/>"
                : $"<ellipse cx=\"42\" cy=\"46\" rx=\"4.6\" ry=\"{(ey != 0 ? "3.6" : "4.6")}\" fill=\"#fff\"/><ellipse cx=\"58\" cy=\"46\" rx=\"4.6\" ry=\"{(ey != 0 ? "3.6" : "4.6")}\" fill=\"#fff\"/><ellipse cx=\"42\" cy=\"46\" rx=\"2.4\" ry=\"2.7\" fill=\"#15151a\"/><ellipse cx=\"58\" cy=\"46\" rx=\"2.4\" ry=\"2.7\" fill=\"#15151a\"/><circle cx=\"42.8\" cy=\"45.2\" r=\".8\" fill=\"#fff\"/><circle cx=\"58.8\" cy=\"45.2\" r=\".8\" fill=\"#fff\"/>";
            string mouth = new[] { "M42 58.5q8 7 16 0", "M44 60h12", "M43 59.5q7 3 14-3" }[mo];
            string[] nez =
            {
                "<path d=\"M50 46v8l-3.5 1.5\" stroke=\"#000\" stroke-opacity=\".25\" stroke-width=\"1.8\" fill=\"none\" stroke-linecap=\"round\"/>",
                "<ellipse cx=\"50\" cy=\"53\" rx=\"4.2\" ry=\"3.4\" fill=\"#000\" opacity=\".13\"/>",
                "<path d=\"M49 45q-1 7-4 10q5 2 9 0\" stroke=\"#000\" stroke-opacity=\".22\" stroke-width=\"1.8\" fill=\"none\" stroke-linecap=\"round\"/>",
            };
            var s = new StringBuilder();
            s.Append($"<rect width=\"100\" height=\"100\" fill=\"{c1}\"/><circle cx=\"50\" cy=\"38\" r=\"48\" fill=\"{c0}\" opacity=\".4\"/><path d=\"M0 100V70l100-40v70z\" fill=\"#fff\" opacity=\".04\"/>");
            s.Append($"<path d=\"M14 101c2-19 16-28 36-28s34 9 36 28z\" fill=\"{c0}\"/><path d=\"M14 101c2-19 16-28 36-28\" fill=\"none\" stroke=\"#fff\" stroke-opacity=\".18\" stroke-width=\"2\"/><path d=\"M40 74l10 9 10-9\" fill=\"none\" stroke=\"{c1}\" stroke-width=\"4\"/>");
            s.Append($"<rect x=\"42\" y=\"58\" width=\"16\" height=\"17\" rx=\"5\" fill=\"{sk}\"/><rect x=\"42\" y=\"62\" width=\"16\" height=\"6\" fill=\"#000\" opacity=\".14\"/><g transform=\"translate(50 50) scale(1.2) translate(-50 -47)\">");
            s.Append($"<ellipse cx=\"29.5\" cy=\"47\" rx=\"4\" ry=\"6\" fill=\"{sk}\"/><ellipse cx=\"70.5\" cy=\"47\" rx=\"4\" ry=\"6\" fill=\"{sk}\"/>");
            s.Append($"<ellipse cx=\"50\" cy=\"44\" rx=\"20.5\" ry=\"24\" fill=\"{sk}\"/><ellipse cx=\"44\" cy=\"36\" rx=\"9\" ry=\"6\" fill=\"#fff\" opacity=\".1\"/>");
            if (beard) s.Append($"<path d=\"M30 48c1 14 8 21 20 21s19-7 20-21c-3 9-9 12-20 12s-17-3-20-12z\" fill=\"{hc}\" opacity=\".92\"/>");
            s.Append(eyes).Append($"<path d=\"M37 40q5-3 9 0M54 40q5-3 9 0\" stroke=\"{(hc == "#e6e0cf" ? "#8a7f6a" : hc)}\" stroke-width=\"2.3\" fill=\"none\" stroke-linecap=\"round\"/>");
            s.Append(nez[nz]).Append("<ellipse cx=\"37\" cy=\"54\" rx=\"4\" ry=\"2.5\" fill=\"#ff6a6a\" opacity=\".16\"/><ellipse cx=\"63\" cy=\"54\" rx=\"4\" ry=\"2.5\" fill=\"#ff6a6a\" opacity=\".16\"/>");
            s.Append($"<path d=\"{mouth}\" stroke=\"#5a2a22\" stroke-width=\"2\" fill=\"none\" stroke-linecap=\"round\"/>");
            s.Append(HAIR[st]);
            if (gl == 1) s.Append("<g fill=\"none\" stroke=\"#111\" stroke-width=\"2\"><circle cx=\"42\" cy=\"46\" r=\"6.5\" fill=\"#fff\" fill-opacity=\".12\"/><circle cx=\"58\" cy=\"46\" r=\"6.5\" fill=\"#fff\" fill-opacity=\".12\"/><path d=\"M48.5 46h3M35.5 45l-5-2M64.5 45l5-2\"/></g>");
            else if (gl == 2) s.Append("<g fill=\"none\" stroke=\"#111\" stroke-width=\"2.2\"><rect x=\"34.5\" y=\"41\" width=\"13\" height=\"10\" rx=\"2\" fill=\"#fff\" fill-opacity=\".12\"/><rect x=\"52.5\" y=\"41\" width=\"13\" height=\"10\" rx=\"2\" fill=\"#fff\" fill-opacity=\".12\"/><path d=\"M47.5 45h5M34.5 44l-4-1M65.5 44l4-1\"/></g>");
            if (hs) s.Append($"<path d=\"M27 47c0-20 10-31 23-31s23 11 23 31\" fill=\"none\" stroke=\"#14171d\" stroke-width=\"4.5\"/><rect x=\"21.5\" y=\"40\" width=\"10\" height=\"16\" rx=\"4.5\" fill=\"#14171d\"/><rect x=\"68.5\" y=\"40\" width=\"10\" height=\"16\" rx=\"4.5\" fill=\"#14171d\"/><rect x=\"23.5\" y=\"42.5\" width=\"6\" height=\"11\" rx=\"3\" fill=\"{c0}\"/><rect x=\"70.5\" y=\"42.5\" width=\"6\" height=\"11\" rx=\"3\" fill=\"{c0}\"/><path d=\"M27 55q2 8 12 7\" stroke=\"#14171d\" stroke-width=\"2.2\" fill=\"none\"/><circle cx=\"40\" cy=\"62\" r=\"2.2\" fill=\"#14171d\"/>");
            s.Append("</g>");
            return s.ToString();
        }

        static string Boucles(string hc)
        {
            var s = new StringBuilder();
            foreach (var (a, b) in new[] { (34, 32), (42, 25), (51, 22), (60, 25), (67, 32), (30, 41), (70, 41), (38, 30), (62, 30), (50, 28) })
                s.Append($"<circle cx=\"{a}\" cy=\"{b}\" r=\"7.2\" fill=\"{hc}\"/>");
            return s.ToString();
        }
    }
}
