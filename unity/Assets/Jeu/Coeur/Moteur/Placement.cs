using System;
using System.Linq;
using Kickdrive.Coeur.Commun;
using static Kickdrive.Coeur.Commun.Outils;

namespace Kickdrive.Coeur.Moteur
{
    /// <summary>
    /// Placement des voitures et du ballon après chaque action (layout, rotSpot, fillPos de js/moteur/match.js).
    /// Sert à l'affichage, mais tire au hasard : il fait partie du moteur pour garder la même suite de tirages.
    /// Repère d'attaque : +1 = but adverse. Attaque : 1er homme sur le ballon, 2e en soutien côté opposé, 3e au milieu.
    /// Défense : 1er entre ballon et but, 2e second poteau, 3e dans le but. Peu de boost en soutien = détour par un gros boost.
    /// </summary>
    public static class Placement
    {
        static readonly double[][] BIGPADS = { new[] { -.86, -.82 }, new[] { -.86, .82 }, new[] { .86, -.82 }, new[] { .86, .82 }, new[] { 0, -.92 }, new[] { 0, .92 } };

        static double Cl(double v, double a, double c) => Math.Max(a, Math.Min(c, v));

        public static Point RotSpot(bool att, int k, double bx, double by, int si, double? boost)
        {
            double b = bx * si; int side = by >= 0 ? 1 : -1; double d, y;
            if (att)
            {
                if (k == 0) { d = b - .05; y = by + .04; }
                else if (k == 1) { d = b > .45 ? Cl(b - .22, .25, .7) : Cl(b - .32, -.5, .6); y = b > .45 ? -side * Cl(.25 + Math.Abs(by) * .2, .2, .5) : -by * .55; }
                else { d = Cl(b - .72, -.82, b > .5 ? .05 : -.15); y = by * .25; }
            }
            else
            {
                if (k == 0) { d = b - .1; y = by * .85; }
                else if (k == 1) { d = Cl(b - .38, -.86, .25); y = -side * Cl(.18 + Math.Abs(by) * .25, .15, .45); }
                else { d = b < -.25 ? -.9 : Cl(b - .62, -.88, -.25); y = b < -.25 ? by * .18 : by * .3; }
            }
            if (k > 0 && boost.HasValue && boost.Value < 25)
            {
                double[] best = null; double bd = 9;
                foreach (var q in BIGPADS)
                {
                    double qa = q[0] * si;
                    if (qa > b - .15) continue;
                    double dx = qa - d, dy = q[1] - y, dd = Math.Sqrt(dx * dx + dy * dy);
                    if (dd < bd && dd < .75) { bd = dd; best = q; }
                }
                if (best != null) { d = best[0] * si; y = best[1] * .98; }
            }
            return new Point { X = d * si, Y = y };
        }

        /// <summary>6 places (0–2 bleus, 3–5 orange) même en 2c2 / 1c1 : les places vides restent cachées.</summary>
        static Place[] FillPos(Place[] pos)
        {
            for (int i = 0; i < 6; i++)
                if (pos[i] == null) { int t = i < 3 ? 0 : 1, si = t == 0 ? 1 : -1; pos[i] = new Place { X = -si * .97, Y = .9 * si, Vis = false, Absent = true, Team = t }; }
            return pos;
        }

        public static void Layout(Manche g, Evenement ev)
        {
            var rnd = g.Hasard;
            var pos = new Place[6];
            double bx, by = Clamp(rnd.Gauss() * .35, -.85, .85);
            int s = g.Poss == 0 ? 1 : -1;
            if (ev.Kind == "goal") { int ss = ev.Goal == 0 ? 1 : -1; bx = ss * 1.04; by = Clamp(rnd.Gauss() * .12, -.2, .2); }
            else if (g.Kick && ev.Kind != "save") { bx = 0; by = 0; }
            else { bx = s * new[] { -.5, .08, .62 }[g.Z]; if (ev.Kind == "save" && g.Z != 2) bx = -s * .82; }
            ev.Ball = new Point { X = bx, Y = by };
            for (int i = 0; i < 2; i++)
            {
                int si = i == 0 ? 1 : -1; var al = g.S[i].Pl;
                var order = TriJs.Trier(al.ToList(), (a, b) =>
                {
                    double o = a == ev.Act || a == ev.Opp ? -1 : b == ev.Act || b == ev.Opp ? 1 : 0;
                    return o != 0 ? o : (a.Role == "AN" ? 1 : 0) - (b.Role == "AN" ? 1 : 0);
                });
                for (int k = 0; k < order.Count; k++)
                {
                    var x = order[k]; int idx = al.IndexOf(x); double px, py;
                    if (ev.Kind == "goal" || (g.Kick && ev.Kind != "save" && ev.Kind != "goal")) { px = -si * new[] { .5, .75, .92 }[k]; py = new[] { .5 * si, -.07 * si, 0 }[k]; }
                    else { var r = RotSpot(i == g.Poss, k, bx, by, si, x.Boost); px = r.X; py = r.Y; }
                    if (ev.Kind == "goal" && ev.Goal == i && k == 0) { px = si * .8; py = by; }
                    pos[i * 3 + idx] = new Place { X = Clamp(px, -.97, .97), Y = Clamp(py + (rnd.Rnd() - .5) * .1, -.92, .92), Vis = x.Demo <= g.T, Team = i, Name = x.P.Nom, Boost = x.Boost };
                }
            }
            ev.Pos = FillPos(pos);
        }
    }
}
