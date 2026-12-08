using System.Collections.Generic;
using System.Linq;
using Kickdrive.Coeur.Commun;
using static Kickdrive.Coeur.Commun.Outils;

namespace Kickdrive.Coeur.Moteur
{
    /// <summary>Résultat d'une série (simSeries) : manches gagnées et score de chaque manche.</summary>
    public sealed class ResultatSerie
    {
        public int Wa, Wb;
        public List<int[]> Games = new List<int[]>();
    }

    public sealed partial class MoteurMatch
    {
        /// <summary>FORME_JOUR : forme collective du jour (écart type de 5 %), tirée par équipe et par manche.</summary>
        public const double FORME_JOUR = .05;
        static readonly string[] Styles = { "pass", "solo", "mix", "aer", "long" };
        static readonly string[] CleTactiques = { "tempo", "press", "demo", "style" };

        /// <summary>lineup(t, n, ctx) : qui joue la manche.</summary>
        List<string> Lineup(Equipe t, int n, ContexteMatch ctx)
        {
            List<string> pk = null;
            if (ctx.Picks != null && ctx.Picks.TryGetValue(t.Id, out var p1) && p1 != null) pk = p1;
            else if (n < 3) { var d = Dirige(t); if (d != null && d.Picks != null && d.Picks.TryGetValue(n, out var p2)) pk = p2; }
            if (pk != null && pk.Count == n && pk.All(id => t.Roster.Contains(id))) return pk.ToList();
            return n >= 3 ? t.Starters.Take(3).ToList()
                : TriJs.Trier(t.Starters.ToList(), (a, b) => Ovr(Jr(t, b), t.RoleDe(b)) - Ovr(Jr(t, a), t.RoleDe(a))).Take(n).ToList();
        }

        /// <summary>synFor(t, ids) : synergie des joueurs sur le terrain.</summary>
        public int SynFor(Equipe t, List<string> ids)
        {
            if (ids.Count >= 3) return TrioSyn(t);
            if (ids.Count == 1) return 50;
            string a = ids[0], b = ids[1];
            double ch = Chem(Jr(t, a), b);
            string r0 = RoleJoue(t, a), r1 = RoleJoue(t, b);
            return (int)RoundJs(Clamp(ch * .75 + (r0 != r1 ? 8 : -4) + Avg(ids.Select(id => Jr(t, id).A[Attr.Com])) * 1.1, 0, 100));
        }

        /// <summary>entree : un joueur tel qu'il joue la manche (forme du jour, moral, fatigue, LAN, entraîneur).</summary>
        public EnJeu Entree(Joueur p, string role, ContexteMatch ctx, double coach, double jour = 1)
        {
            double c = .88 + .12 * Clamp(p.Mor / 100 * .5 + (1 - p.Fat / 100) * .5, 0, 1);
            double form = 1 + H.Gauss() * .05 * (1.4 - p.A[Attr.Cst] / 20);
            double lan = ctx.Lan ? (.965 + p.A[Attr.Sgf] / 20 * .05) : 1;
            double m = c * form * lan * jour * (1 + (coach - 10) / 220);
            var a = new double[Attr.Nombre];
            for (int k = 0; k < Attr.Nombre; k++) a[k] = (p.A[k] + (BonusVehicule != null ? BonusVehicule(p, k) : 0)) * m;
            return new EnJeu { P = p, A = a, Role = role };
        }

        Cote MkSide(Equipe t, ContexteMatch ctx)
        {
            FixStarters(t);
            int n = ctx.N > 0 ? ctx.N : 3;
            var ids = Lineup(t, n, ctx);
            var J = Dirige(t);
            double coach = J != null ? J.Coach : t.StaffQ;
            double jour = 1 + H.Gauss() * FORME_JOUR;
            var sd = new Cote { T = t, N = n, Tac = t.Tac, Ctx = ctx, Coach = coach, Jour = jour, Syn = SynFor(t, ids) };
            sd.Pl = ids.Select(id => { var p = Jr(t, id); return Entree(p, t.RoleDe(id) ?? p.Role, ctx, coach, jour); }).ToList();
            return sd;
        }

        /// <summary>Prépare une manche sans la jouer (pour la jouer pas à pas avec Step, comme l'écran de match).</summary>
        public Manche NouvelleManche(Equipe ta, Equipe tb, ContexteMatch ctx)
        {
            var a = MkSide(ta, ctx);
            var b = MkSide(tb, ctx);
            return new Manche(this, a, b);
        }

        /// <summary>playGame : joue une manche entière puis met à jour les joueurs.</summary>
        public Manche PlayGame(Equipe ta, Equipe tb, ContexteMatch ctx)
        {
            var g = NouvelleManche(ta, tb, ctx);
            while (!g.Done) g.Step();
            PostGame(g, ctx);
            return g;
        }

        /// <summary>postGame : stats, fatigue, notes, MVP et entente après une manche.</summary>
        public void PostGame(Manche g, ContexteMatch ctx)
        {
            int win = g.Sc[0] > g.Sc[1] ? 0 : 1;
            EnJeu mvp = null;
            for (int i = 0; i < 2; i++)
            {
                var sd = g.S[i];
                foreach (var x in sd.Pl.Concat(sd.Sortis))
                {
                    var p = x.P;
                    p.Ss.Gp++; p.Ss.G += x.St.G; p.Ss.As += x.St.As; p.Ss.Sv += x.St.Sv; p.Ss.Sh += x.St.Sh; p.Car.Gp++; p.Car.G += x.St.G;
                    p.Fat = Clamp(p.Fat + .8 * (1.3 - p.A[Attr.End] / 20), 0, 100);
                    x.Rt = Clamp(5.6 + x.St.G * .8 + x.St.As * .5 + x.St.Sv * .45 + x.St.Dm * .15 + x.St.Sh * .08 + (i == win ? .6 : -.3), 1, 10);
                    if (i == win && (mvp == null || x.St.Sc > mvp.St.Sc)) mvp = x;
                }
            }
            if (mvp != null) mvp.P.Ss.Mvp++;
            g.Mvp = mvp;
            foreach (var sd in g.S)
            {
                var ids = sd.Pl.Select(x => x.P.Id).ToList();
                foreach (var a in ids) foreach (var b in ids)
                        if (a != b) { var pa = Jr(sd.T, a); pa.Chem[b] = Clamp(Chem(pa, b) + .5, 0, 100); }
            }
            ApresManche?.Invoke(g, ctx);
        }

        /// <summary>simSeries : série au meilleur des bo manches.</summary>
        public ResultatSerie SimSeries(Equipe ta, Equipe tb, int bo, ContexteMatch ctx)
        {
            var r = new ResultatSerie();
            int need = (bo + 1) / 2;
            while (r.Wa < need && r.Wb < need)
            {
                var g = PlayGame(ta, tb, ctx);
                r.Games.Add((int[])g.Sc.Clone());
                if (g.Sc[0] > g.Sc[1]) r.Wa++; else r.Wb++;
                AiAdjust(ta, g.Sc[0] < g.Sc[1]);
                AiAdjust(tb, g.Sc[1] < g.Sc[0]);
            }
            SeriesAfter(ta, tb, r.Wa > r.Wb);
            return r;
        }

        /// <summary>aiAdjust : après une manche perdue, l'ordinateur change parfois un réglage de sa tactique.</summary>
        public void AiAdjust(Equipe t, bool lost)
        {
            if (Dirige(t) != null || !lost || H.Rnd() > .4) return;
            var k = H.Pick(CleTactiques);
            if (k == "style") t.Tac.Style = H.Pick(Styles);
            else
            {
                int v = H.Ri(0, 2);
                if (k == "tempo") t.Tac.Tempo = v; else if (k == "press") t.Tac.Press = v; else t.Tac.Demo = v;
            }
        }

        /// <summary>seriesAfter : moral des titulaires après la série, puis effets branchés par la carrière.</summary>
        public void SeriesAfter(Equipe ta, Equipe tb, bool aWon)
        {
            foreach (var (t, w) in new[] { (ta, aWon), (tb, !aWon) })
                foreach (var id in t.Starters)
                {
                    var p = Jr(t, id);
                    p.Mor = Clamp(p.Mor + (w ? 4 : -3) - (p.Tilt > 14 && !w ? 2 : 0), 5, 100);
                }
            ApresSerie?.Invoke(ta, tb, aWon);
        }
    }
}
