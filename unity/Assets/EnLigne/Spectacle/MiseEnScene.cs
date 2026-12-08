using System;
using System.Collections.Generic;
using System.Linq;

namespace Kickdrive.EnLigne.Spectacle
{
    using VueEv = Kickdrive.Coeur.Moteur.Evenement;
    using Place = Kickdrive.Coeur.Moteur.Place;
    using Point = Kickdrive.Coeur.Moteur.Point;

    /// <summary>
    /// Transforme chaque action du moteur en ligne (tir, arrêt, but, démo, ou rien) en images pour la vue 3D et la vue de haut :
    /// où va le ballon, où va chaque voiture (mêmes règles de placement que le jeu : Placement.RotSpot et Layout).
    /// Le côté du joueur est toujours en bleu (côté 0 à l'écran). Les tirages d'ici servent seulement à l'affichage,
    /// avec une graine tirée de celle du match : les deux joueurs voient le même film, et le résultat ne change jamais.
    /// </summary>
    public sealed class MiseEnScene
    {
        static readonly double[][] BIGPADS = { new[] { -.86, -.82 }, new[] { -.86, .82 }, new[] { .86, -.82 }, new[] { .86, .82 }, new[] { 0, -.92 }, new[] { 0, .92 } };
        static readonly double[] KX = { .5, .75, .92 };

        readonly string[][] _noms = new string[2][];
        readonly long _graine;
        readonly int _monCote;
        readonly double[] _boost = { 33, 33, 33, 33, 33, 33 };
        readonly int[] _demoFin = new int[6];
        bool _engagement = true;
        int _poss;

        /// <param name="a">Équipe de l'hôte (côté 0 du moteur).</param>
        /// <param name="b">Équipe de l'invité (côté 1 du moteur).</param>
        /// <param name="monCote">0 si je suis l'hôte, 1 si je suis l'invité : mon équipe est affichée en bleu.</param>
        public MiseEnScene(EquipePubliee a, EquipePubliee b, long graine, int monCote)
        {
            _graine = graine; _monCote = monCote;
            var moi = monCote == 0 ? a : b; var lui = monCote == 0 ? b : a;
            _noms[0] = Noms(moi); _noms[1] = Noms(lui);
        }

        static string[] Noms(EquipePubliee e) =>
            (e?.Joueurs ?? new List<JoueurCarte>()).Take(3).Select(j => j?.Nom ?? "").DefaultIfEmpty("Joueur").ToArray();

        /// <summary>Noms des voitures à l'écran (0–2 bleus = mon équipe, 3–5 orange).</summary>
        public string[] NomsEcran(int cote) => _noms[cote];

        /// <summary>Côté affiché (0 = bleu = moi) d'un côté du moteur.</summary>
        public int Ecran(int coteMoteur) => coteMoteur ^ _monCote;

        /// <summary>Placement de l'engagement (avant le coup d'envoi et après chaque but).</summary>
        public Place[] Engagement()
        {
            var pos = new Place[6];
            for (int i = 0; i < 2; i++)
            {
                int si = i == 0 ? 1 : -1;
                for (int k = 0; k < _noms[i].Length; k++)
                    pos[i * 3 + k] = new Place { X = -si * KX[k], Y = new[] { .5 * si, -.07 * si, 0 }[k], Vis = true, Team = i, Name = _noms[i][k], Boost = 33 };
            }
            return Remplir(pos);
        }

        /// <summary>Une ligne du fil du match pour cette action (null si rien à dire), et son côté affiché.</summary>
        public sealed class Ligne { public string Texte; public int Cote = -1; public bool But; }

        /// <summary>Les images d'une action : une, ou deux quand il faut d'abord remettre en jeu (après un but).</summary>
        public List<VueEv> Action(int k, IList<Evenement> evs, out Ligne ligne)
        {
            var rnd = new Random(unchecked((int)(_graine * 31 + k * 7919 + 17)));
            var r = new List<VueEv>();
            ligne = null;
            var but = evs.Where(e => e.Type == TypeEvenement.But).Select(e => (Evenement?)e).FirstOrDefault();
            var arret = evs.Where(e => e.Type == TypeEvenement.Arret).Select(e => (Evenement?)e).FirstOrDefault();
            var demo = evs.Where(e => e.Type == TypeEvenement.Demo).Select(e => (Evenement?)e).FirstOrDefault();

            if (_engagement)
            {
                _engagement = false;
                for (int i = 0; i < 6; i++) { _boost[i] = 33; _demoFin[i] = 0; }
                r.Add(new VueEv { Kind = "kick", Ball = new Point(), Pos = Engagement() });
                if (but == null && arret == null && demo == null) return r;   // l'action entière sert au coup d'envoi
            }

            var ev = new VueEv();
            int att; double bx, by = Borne(Gauss(rnd) * .35, -.85, .85);
            if (but != null)
            {
                att = Ecran(but.Value.Cote);
                ev.Kind = "goal"; ev.Goal = att; ev.Aer = rnd.NextDouble() < .3;
                bx = (att == 0 ? 1 : -1) * 1.04; by = Borne(Gauss(rnd) * .12, -.2, .2);
                _engagement = true;
            }
            else if (arret != null)
            {
                int gardien = Ecran(arret.Value.Cote); att = 1 - gardien;
                ev.Kind = "save"; ev.Sub = rnd.NextDouble() < .3 ? "bigsave" : null; ev.Aer = rnd.NextDouble() < .3;
                bx = (gardien == 0 ? -1 : 1) * .82;
            }
            else
            {
                if (demo != null) att = 1 - Ecran(demo.Value.Cote);
                else att = rnd.NextDouble() < .65 ? _poss : 1 - _poss;
                ev.Kind = "prog"; ev.Aer = rnd.NextDouble() < .2;
                int z = demo != null ? 1 + rnd.Next(2) : new[] { 0, 1, 1, 2 }[rnd.Next(4)];
                bx = (att == 0 ? 1 : -1) * new[] { -.5, .08, .62 }[z];
            }
            _poss = att;
            ev.Ball = new Point { X = bx, Y = by };

            var pos = new Place[6];
            var ordres = new int[2][];
            for (int i = 0; i < 2; i++)
            {
                int si = i == 0 ? 1 : -1, n = _noms[i].Length, d0 = rnd.Next(n);
                var ordre = Enumerable.Range(0, n).Select(j => (j + d0) % n).ToArray();
                ordres[i] = ordre;
                for (int kk = 0; kk < n; kk++)
                {
                    int idx = ordre[kk], v = i * 3 + idx;
                    _boost[v] = Borne(_boost[v] + rnd.Next(-28, 22), 0, 100);
                    double px, py;
                    if (ev.Kind == "goal") { px = -si * KX[kk]; py = new[] { .5 * si, -.07 * si, 0 }[kk]; if (ev.Goal == i && kk == 0) { px = si * .8; py = by; } }
                    else { var p = RotSpot(i == att, kk, bx, by, si, _boost[v]); px = p.X; py = p.Y; }
                    pos[v] = new Place { X = Borne(px, -.97, .97), Y = Borne(py + (rnd.NextDouble() - .5) * .1, -.92, .92), Team = i, Name = _noms[i][idx], Boost = _boost[v] };
                }
            }
            // démo : le porteur du ballon (1er de l'équipe qui attaque) saute pour deux actions
            if (demo != null)
            {
                int victime = att * 3 + ordres[att][0];
                _demoFin[victime] = k + 3;
                ligne = new Ligne { Texte = $"{_noms[1 - att][ordres[1 - att][0]]} démolit {_noms[att][ordres[att][0]]}", Cote = 1 - att };
            }
            for (int v = 0; v < 6; v++) if (pos[v] != null) pos[v].Vis = k >= _demoFin[v];
            ev.Pos = Remplir(pos);

            if (but != null) ligne = new Ligne { Texte = $"BUT de {_noms[att][ordres[att][0]]} !", Cote = att, But = true };
            else if (arret != null) ligne = new Ligne { Texte = $"Arrêt de {_noms[1 - att][ordres[1 - att][ordres[1 - att].Length - 1]]} devant {_noms[att][ordres[att][0]]}", Cote = 1 - att };
            r.Add(ev);
            return r;
        }

        static Place[] Remplir(Place[] pos)
        {
            for (int i = 0; i < 6; i++)
                if (pos[i] == null) { int t = i < 3 ? 0 : 1, si = t == 0 ? 1 : -1; pos[i] = new Place { X = -si * .97, Y = .9 * si, Vis = false, Absent = true, Team = t }; }
            return pos;
        }

        /// <summary>Place d'une voiture selon son rôle (rotSpot du jeu) : attaque = 1er sur le ballon, 2e en soutien, 3e au milieu ;
        /// défense = 1er entre ballon et but, 2e second poteau, 3e dans le but. Peu de boost en soutien = détour par un gros boost.</summary>
        static Point RotSpot(bool att, int k, double bx, double by, int si, double boost)
        {
            double b = bx * si; int side = by >= 0 ? 1 : -1; double d, y;
            if (att)
            {
                if (k == 0) { d = b - .05; y = by + .04; }
                else if (k == 1) { d = b > .45 ? Borne(b - .22, .25, .7) : Borne(b - .32, -.5, .6); y = b > .45 ? -side * Borne(.25 + Math.Abs(by) * .2, .2, .5) : -by * .55; }
                else { d = Borne(b - .72, -.82, b > .5 ? .05 : -.15); y = by * .25; }
            }
            else
            {
                if (k == 0) { d = b - .1; y = by * .85; }
                else if (k == 1) { d = Borne(b - .38, -.86, .25); y = -side * Borne(.18 + Math.Abs(by) * .25, .15, .45); }
                else { d = b < -.25 ? -.9 : Borne(b - .62, -.88, -.25); y = b < -.25 ? by * .18 : by * .3; }
            }
            if (k > 0 && boost < 25)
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

        static double Gauss(Random r) { double u = 1 - r.NextDouble(), v = r.NextDouble(); return Math.Sqrt(-2 * Math.Log(u)) * Math.Cos(2 * Math.PI * v); }
        static double Borne(double v, double a, double c) => Math.Max(a, Math.Min(c, v));
    }
}
