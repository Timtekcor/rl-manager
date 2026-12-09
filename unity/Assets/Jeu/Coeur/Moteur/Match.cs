using System;
using System.Collections.Generic;
using System.Linq;
using Kickdrive.Coeur.Commun;
using static Kickdrive.Coeur.Commun.Outils;

namespace Kickdrive.Coeur.Moteur
{
    /// <summary>Stats d'un joueur sur une manche (st).</summary>
    public sealed class StatsManche { public int G, As, Sv, Sh, Dm, Sc; }

    /// <summary>Un joueur tel qu'il joue la manche (entree) : attributs du jour, boost, démo, stats.</summary>
    public sealed class EnJeu
    {
        public Joueur P;
        public double[] A;
        public string Role;
        public double Boost = 33, Demo = -1;
        public StatsManche St = new StatsManche();
        public double? Sortie, Entree;
        /// <summary>Note de la manche (x.rt), calculée par PostGame.</summary>
        public double Rt;
        /// <summary>Consigne individuelle du direct (P15) : multiplicateurs des poids de rôle, dans l'ordre de Manche.TABLES
        /// (progression, tir, duel, démo, arrêt). null = aucune consigne : le moteur tire exactement comme avant.</summary>
        public double[] Poids;
    }

    /// <summary>Une équipe sur le terrain (side).</summary>
    public sealed class Cote
    {
        public Equipe T;
        public int N;
        public Tactique Tac;
        public ContexteMatch Ctx;
        public double Coach, Jour, Syn;
        public List<EnJeu> Pl;
        public List<EnJeu> Sortis = new List<EnJeu>();
    }

    public struct Point { public double X, Y; }

    /// <summary>Place d'une voiture sur le terrain pour l'affichage (ev.pos).</summary>
    public sealed class Place
    {
        public double X, Y, Boost;
        public bool Vis, Absent;
        public int Team;
        public string Name = "";
    }

    public sealed class Changement { public int Side; public EnJeu Out, In; }

    /// <summary>Un événement de la manche (ev) : action, texte, score, positions.</summary>
    public sealed class Evenement
    {
        public double T, Dur, TEnd, Xg;
        public string Kind = "", Txt = "", Sub;
        public int Goal = -1, Side = -1, Poss, Z;
        public long Vs;
        public EnJeu Act, Opp, Target, From, Ch, Steal, Assist, Keeper, Shooter;
        public bool Far, Ctr, Contre, Cadre, Reb, Long, Aer, Ot, WasOT, Buzzer;
        public List<Changement> Chg;
        public int[] Sc;
        public Point Ball;
        public Place[] Pos;
    }

    /// <summary>Une manche (classe Game de js/moteur/match.js).</summary>
    public sealed class Manche
    {
        sealed class Format { public double Trou, Dur, Ecart; public Format(double t, double d, double e) { Trou = t; Dur = d; Ecart = e; } }
        static readonly Dictionary<int, Format> FMT = new Dictionary<int, Format> { [3] = new Format(.07, 1, 8), [2] = new Format(.07, 1.05, 7), [1] = new Format(.07, 1.12, 6) };
        static readonly Dictionary<string, double> PROG_W = new Dictionary<string, double> { ["PM"] = 3, ["PO"] = 2, ["FI"] = 2, ["EL"] = 1.6, ["AN"] = 1 };
        static readonly Dictionary<string, double> SHOT_W = new Dictionary<string, double> { ["FI"] = 3.2, ["PM"] = 2, ["EL"] = 1.5, ["PO"] = 1.5, ["AN"] = .7 };
        static readonly Dictionary<string, double> CHAL_W = new Dictionary<string, double> { ["EL"] = 3, ["PO"] = 2, ["PM"] = 2, ["FI"] = 1.5, ["AN"] = .8 };
        static readonly Dictionary<string, double> DEMO_W = new Dictionary<string, double> { ["EL"] = 3, ["PO"] = 1.5, ["PM"] = 1, ["FI"] = 1, ["AN"] = .6 };
        static readonly Dictionary<string, double> SAVE_W = new Dictionary<string, double> { ["AN"] = 2, ["PO"] = 1.5, ["PM"] = 1.2, ["FI"] = 1, ["EL"] = 1 };
        static readonly double[] DEMO_R = { .04, .09, .17 };
        const double DEMO_K = .95, DEMO_P = .85, DEMO_DUR = 1.5, STAT_CADRE = .42;
        static readonly double[] STAT_AST = { .8, .5 };
        public const double RESSERRE = .55;
        /// <summary>Indices de EnJeu.Poids (P15).</summary>
        public const int PROG = 0, TIR = 1, DUEL = 2, DEMO = 3, ARRET = 4;

        readonly MoteurMatch M;
        readonly Hasard H;
        public Hasard Hasard => H;
        public readonly double[] Moy;
        public readonly Cote[] S;
        public readonly int Np;
        readonly Format F;
        public double T;
        public int[] Sc = { 0, 0 };
        public bool Kick = true, Ot, Done, Ctr;
        public int Poss, Z = 1, N;
        EnJeu lpPl, lpTo; bool lp;
        public EnJeu[] Lt = { null, null };
        public double[] Pt = { 0, 0 };
        public int[] Shots = { 0, 0 }, Dm = { 0, 0 };
        long vs;
        List<(int i, int k, string id)> chg;
        public EnJeu Mvp;

        public Manche(MoteurMatch m, Cote a, Cote b)
        {
            M = m; H = m.H;
            Moy = Resserrer(a, b);
            S = new[] { a, b };
            Np = a.Pl.Count;
            F = FMT.TryGetValue(Np, out var f) ? f : FMT[3];
            vs = H.Graine % 2147483646 + 1;
        }

        static double[] Resserrer(Cote a, Cote b)
        {
            var all = a.Pl.Concat(b.Pl).ToList();
            var moy = new double[Attr.Nombre];
            for (int k = 0; k < Attr.Nombre; k++)
            {
                double m = moy[k] = Avg(all.Select(x => x.A[k]));
                foreach (var x in all) x.A[k] = m + (x.A[k] - m) * RESSERRE;
            }
            return moy;
        }

        /// <summary>Demande de faire entrer le joueur id à la place k de l'équipe i, au prochain engagement (#266).</summary>
        public bool Remplacer(int i, int k, string id)
        {
            if (Done || i < 0 || i > 1) return false;
            var sd = S[i];
            if (k < 0 || k >= sd.Pl.Count || !sd.T.Roster.Contains(id) || sd.Pl.Any(x => x.P.Id == id)) return false;
            chg = (chg ?? new List<(int, int, string)>()).Where(c => !(c.i == i && (c.k == k || c.id == id))).ToList();
            chg.Add((i, k, id));
            return true;
        }

        public void AnnulerRemplacement(int i, int k) { if (chg != null) chg = chg.Where(c => !(c.i == i && c.k == k)).ToList(); }

        void FaireEntrer(Evenement ev)
        {
            var fait = new List<Changement>();
            foreach (var (i, k, id) in chg)
            {
                var sd = S[i];
                var x = k < sd.Pl.Count ? sd.Pl[k] : null;
                if (x == null || sd.Pl.Any(y => y.P.Id == id)) continue;
                var p = M.Jr(sd.T, id);
                var n = M.Entree(p, sd.T.RoleDe(id) ?? p.Role, sd.Ctx, sd.Coach, sd.Jour);
                for (int a = 0; a < Attr.Nombre; a++) n.A[a] = Moy[a] + (n.A[a] - Moy[a]) * RESSERRE;
                x.Sortie = T; n.Entree = T; sd.Sortis.Add(x); sd.Pl[k] = n;
                fait.Add(new Changement { Side = i, Out = x, In = n });
            }
            chg = null;
            if (fait.Count == 0) return;
            for (int i = 0; i < 2; i++)
                if (fait.Any(f => f.Side == i)) { var sd = S[i]; sd.Syn = M.SynFor(sd.T, sd.Pl.Select(y => y.P.Id).ToList()); }
            ev.Chg = fait; lp = false; lpPl = lpTo = null; Lt = new EnJeu[] { null, null };
        }

        double Vr() { vs = vs * 48271 % 2147483647; return vs / 2147483647.0; }

        List<EnJeu> Alive(int i) => S[i].Pl.Where(x => x.Demo <= T).ToList();

        EnJeu PickW(List<EnJeu> arr, Dictionary<string, double> w)
        {
            int t = w == PROG_W ? PROG : w == SHOT_W ? TIR : w == CHAL_W ? DUEL : w == DEMO_W ? DEMO : ARRET;
            double W(EnJeu x) { double b = w.TryGetValue(x.Role ?? "", out var v) && v != 0 ? v : 1; return x.Poids == null ? b : b * x.Poids[t]; }
            double tot = 0;
            foreach (var x in arr) tot += W(x);
            double r = H.Rnd() * tot;
            foreach (var x in arr) { r -= W(x); if (r <= 0) return x; }
            return arr[arr.Count - 1];
        }

        static string Pick3(Hasard h, string a, string b, string c) => h.Pick(new[] { a, b, c });

        /// <summary>Choix pondéré dans l'ordre des clés, avec un tirage donné (r déjà multiplié par la somme).</summary>
        static string Pondere((string k, double w)[] l, Func<double> tirage, string defaut)
        {
            double sm = 0;
            foreach (var x in l) sm += x.w;
            double r = tirage() * sm;
            foreach (var x in l) { r -= x.w; if (r <= 0) return x.k; }
            return defaut;
        }

        public Evenement Step()
        {
            if (Done) return null;
            var ev = new Evenement { T = T, Vs = (long)Math.Floor(Vr() * 2147483646) + 1 };
            double dur = (3.4 + H.Rnd() * 2.4) * F.Dur;
            for (int i = 0; i < 2; i++)
            {
                var sd = S[i]; var op = S[1 - i];
                foreach (var x in sd.Pl)
                    x.Boost = Clamp(x.Boost - (5 + H.Rnd() * 7) * (sd.Tac.Boost == 0 ? .72 : 1) + (4 + H.Rnd() * 8) * (.7 + x.A[Attr.Bst] / 20 * .6) - (op.Tac.Boost == 2 ? 2.5 : 0), 0, 100);
            }
            if (Kick && chg != null) FaireEntrer(ev);
            if (Kick)
            {
                var k = new EnJeu[2];
                for (int i = 0; i < 2; i++)
                {
                    var al = Alive(i);
                    if (al.Count == 0) { foreach (var x in S[i].Pl) x.Demo = -1; al = S[i].Pl; }
                    var b = al[0];
                    foreach (var x in al) if (x.A[Attr.Kic] + x.A[Attr.Vit] * .4 > b.A[Attr.Kic] + b.A[Attr.Vit] * .4) b = x;
                    k[i] = b;
                }
                var ks = new double[2];
                for (int i = 0; i < 2; i++) ks[i] = k[i].A[Attr.Kic] + k[i].A[Attr.Vit] * .4 + (S[i].Tac.Kick == "cheat" ? .6 : S[i].Tac.Kick == "fake" ? .3 : 0);
                int w = H.Rnd() < Sig((ks[0] - ks[1]) / 2.5) ? 0 : 1; Poss = w; Z = 1; Kick = false;
                ev.Kind = "kick"; ev.Side = w; ev.Act = k[w]; ev.Txt = $"{k[w].P.Nom} remporte l’engagement"; dur = 2.5;
                if (S[1 - w].Tac.Kick == "cheat" && H.Rnd() < .25) { Z = 2; ev.Txt += ", le cheat adverse est puni"; }
                else if (H.Rnd() < .05) { Z = 2; ev.Txt += " et file vers le but"; }
                ev.Sub = S[w].Tac.Kick == "fake" ? "fake" : k[w].A[Attr.Kic] > 14 && H.Rnd() < .6 ? "speedflip" : "classic"; ev.Opp = k[1 - w]; ev.Far = Z == 2;
            }
            else
            {
                var A = S[Poss]; var D = S[1 - Poss]; int ai = Poss;
                var alA = Alive(ai); var alD = Alive(1 - ai);
                var dr = DEMO_R; double dp = dr[A.Tac.Demo] + dr[D.Tac.Demo];
                if (alA.Count == 0) { Poss = 1 - ai; Z = 1; ev.Kind = "lost"; ev.Side = 1 - ai; ev.Txt = "Plus personne en vie, le ballon change de camp"; }
                else if (H.Rnd() < dp * DEMO_K && alA.Count > 0 && alD.Count > 0)
                {
                    int by = H.Rnd() * dp < dr[D.Tac.Demo] ? 1 - ai : ai; var atkL = by == ai ? alA : alD; var tgL = by == ai ? alD : alA;
                    var at = PickW(atkL, DEMO_W); var tg = H.Pick(tgL);
                    double ps = Sig((at.A[Attr.Dem] - tg.A[Attr.Vit] * .6 - tg.A[Attr.Lec] * .4) / 2.5) * DEMO_P;
                    ev.Side = by; ev.Act = at;
                    if (H.Rnd() < ps)
                    {
                        tg.Demo = T + 4; at.St.Dm++; at.St.Sc += 25; Dm[by]++; ev.Kind = "demo"; ev.Target = tg; ev.Txt = $"{at.P.Nom} démolit {tg.P.Nom} !";
                        if (by != ai && H.Rnd() < .5) { Poss = by; Z = 1; ev.Txt += " Ballon récupéré."; }
                    }
                    else
                    {
                        ev.Kind = "miss"; ev.Target = tg; ev.Txt = $"{at.P.Nom} rate sa tentative de démo sur {tg.P.Nom}";
                        if (by != ai) Z = Math.Min(2, Z + (H.Rnd() < .4 ? 1 : 0));
                        else if (H.Rnd() < .35) { Poss = 1 - ai; Z = 1; lp = false; lpPl = lpTo = null; Lt = new EnJeu[] { null, null }; ev.Txt += ", le ballon est perdu"; }
                    }
                    dur = DEMO_DUR;
                }
                else if (Z < 2)
                {
                    string st = A.Tac.Style;
                    if (st == "long" && Z == 1 && H.Rnd() < .33) Shoot(ev, alA, alD, "long");
                    else
                    {
                        var car = PickW(alA, PROG_W); var ch = alD.Count > 0 ? PickW(alD, CHAL_W) : null;
                        var c = car.A;
                        double at = st == "pass" ? c[Attr.Pas] * .45 + c[Attr.Lec] * .25 + c[Attr.Vit] * .3
                            : st == "solo" ? c[Attr.Dri] * .55 + c[Attr.Vit] * .3 + c[Attr.Fla] * .15
                            : st == "aer" ? c[Attr.Aer] * .5 + c[Attr.Pas] * .2 + c[Attr.Vit] * .3
                            : c[Attr.Dri] * .35 + c[Attr.Pas] * .35 + c[Attr.Vit] * .3;
                        at *= .92 + A.Syn / 100 * .16; if (car.Boost < 15) at -= 1.4; if (A.Tac.Tempo == 2) at -= .35; if (A.Tac.Tempo == 0) at += .25;
                        double df = ch != null ? ch.A[Attr.Def] * .35 + ch.A[Attr.Lec] * .35 + ch.A[Attr.Vit] * .3 : 0;
                        df *= Z == 0 ? new[] { .88, 1, 1.12 }[D.Tac.Press] : new[] { .97, 1, 1.03 }[D.Tac.Press];
                        df *= .93 + Avg(alD.Select(x => x.A[Attr.Rot])) / 20 * .12; if (ch != null && ch.Boost < 15) df -= 1.2;
                        double P = Sig((at - df) / F.Ecart + (Z == 0 ? .55 : .05) + (alA.Count - alD.Count) * .6);
                        if (H.Rnd() < P)
                        {
                            Z++; bool pass = st == "pass" || (st != "solo" && H.Rnd() < .45); var mates = alA.Where(x => x != car).ToList();
                            var to = pass && mates.Count > 0 ? H.Pick(mates) : null; lp = true; lpPl = to != null ? car : null; lpTo = to; Lt[ai] = car; car.St.Sc += 4;
                            ev.Kind = "prog"; ev.Side = ai; ev.Act = to ?? car;
                            ev.Txt = to != null ? Pick3(H, $"{car.P.Nom} trouve {to.P.Nom} d’une passe", $"Belle remise de {car.P.Nom} pour {to.P.Nom}", $"{car.P.Nom} centre vers {to.P.Nom}")
                                : st == "aer" ? $"{car.P.Nom} lance une action aérienne"
                                : Pick3(H, $"{car.P.Nom} part en dribble", $"{car.P.Nom} remonte le ballon", $"{car.P.Nom} élimine {(ch != null ? ch.P.Nom : "son vis-à-vis")}");
                            if (Z == 2) ev.Txt += Pick3(H, ", danger !", " dans la zone de tir", "");
                            {
                                double Pz(double x) => Math.Max(0, x);
                                var w = to != null
                                    ? new[] { ("airpass", (st == "aer" ? 4 : .5) + Pz(c[Attr.Aer] - 9) * .28), ("wallpass", .9 + Pz(c[Attr.Aer] - 11) * .1), ("pass", 2.2) }
                                    : new[] { ("dribble", .7 + c[Attr.Dri] / 10), ("flick", Pz(c[Attr.Fla] - 9) * .24 + Pz(c[Attr.Dri] - 11) * .08), ("aerial", .35 + Pz(c[Attr.Aer] - 8) * .16 + (st == "aer" ? 2 : 0)), ("wall", .9), ("ceiling", c[Attr.Aer] > 13 && c[Attr.Fla] > 12 ? (c[Attr.Aer] + c[Attr.Fla] - 24) * .12 : 0) };
                                ev.Sub = Pondere(w, Vr, to != null ? "pass" : "dribble");
                            }
                            ev.From = car; ev.Ch = ch; if (D.Tac.Boost == 2 && alD.Count > 0 && H.Rnd() < .14) ev.Steal = H.Pick(alD);
                        }
                        else
                        {
                            bool press = (A.Tac.Press == 2 || A.Tac.Tempo == 2) && Z >= 1;
                            Poss = 1 - ai; Z = Z == 0 ? 2 : 1; Ctr = press && H.Rnd() < .5; lp = false; lpPl = lpTo = null; Lt = new EnJeu[] { null, null }; if (ch != null) ch.St.Sc += 8;
                            ev.Kind = "lost"; ev.Side = 1 - ai; ev.Act = ch;
                            ev.Txt = ch != null ? Pick3(H, $"{ch.P.Nom} récupère devant {car.P.Nom}", $"Challenge gagné par {ch.P.Nom}", $"{ch.P.Nom} coupe la trajectoire") : $"{car.P.Nom} perd le ballon";
                            if (Ctr) ev.Txt += ", contre-attaque !";
                            ev.Sub = H.Rnd() < .35 ? "fifty" : H.Rnd() < .5 ? "intercept" : "challenge"; ev.From = car; ev.Ctr = Ctr;
                        }
                        if (A.Tac.Tempo == 2) dur *= .82; else if (A.Tac.Tempo == 0) dur *= 1.2;
                    }
                }
                else Shoot(ev, alA, alD, null);
            }
            Pt[Poss] += dur; T += dur; N++;
            if (ev.Goal >= 0 && Ot) Done = true;
            else if (!Ot && T >= 300)
            {
                if (Sc[0] == Sc[1]) { Ot = true; Kick = true; ev.Txt += (ev.Txt.Length > 0 ? " · " : "") + "Égalité au buzzer, prolongation !"; ev.Ot = true; }
                else { Done = true; T = 300; }
            }
            if (T > 900 && !Done) { Done = true; Sc[Shots[0] >= Shots[1] ? 0 : 1]++; }
            ev.WasOT = Ot && !ev.Ot; ev.Buzzer = ev.Goal >= 0 && !ev.WasOT && T >= 300; ev.Dur = dur; ev.Poss = Poss; ev.Z = Z; ev.Sc = (int[])Sc.Clone(); ev.TEnd = Math.Min(T, Ot ? T : 300);
            if (ev.Chg != null) ev.Txt = string.Join(" · ", ev.Chg.Select(f => $"Changement : {f.In.P.Nom} remplace {f.Out.P.Nom}")) + " · " + ev.Txt;
            Placement.Layout(this, ev);
            return ev;
        }

        void Shoot(Evenement ev, List<EnJeu> alA, List<EnJeu> alD, string kind)
        {
            int ai = Poss; var A = S[ai]; var D = S[1 - ai];
            EnJeu sh;
            if (A.Tac.Style == "aer") { sh = PickW(alA, SHOT_W); foreach (var x in alA) if (x.A[Attr.Aer] > sh.A[Attr.Aer] && H.Rnd() < .6) sh = x; }
            else sh = PickW(alA, SHOT_W);
            bool aerial = kind != "long" && H.Rnd() < (A.Tac.Style == "aer" ? .45 : .22);
            double xg = kind == "long" ? .05 : aerial ? .18 : .155;
            if (Ctr) xg += .07;
            var assist = lp && lpTo == sh ? lpPl : null; if (assist != null) xg += .04;
            double pDC = F.Trou * (1.5 - Avg(alD.Select(x => x.A[Attr.Rot])) / 20) * (1.25 - D.Syn / 100 * .5) * (D.Tac.Boost == 2 ? 1.2 : 1);
            if (alD.Count < Np) pDC += .13 * (Np - alD.Count) * 3 / Np;
            bool open = kind != "long" && (alD.Count == 0 || H.Rnd() < pDC);
            var s = sh.A;
            double sk = aerial ? s[Attr.Aer] * .6 + s[Attr.Fla] * .2 + s[Attr.Tir] * .2 : s[Attr.Tir] * .6 + s[Attr.Dri] * .15 + s[Attr.Sgf] * .25;
            EnJeu kp = null;
            if (alD.Count > 0) { kp = alD[0]; foreach (var x in alD) if (x.A[Attr.Def] + x.A[Attr.Lec] * .5 > kp.A[Attr.Def] + kp.A[Attr.Lec] * .5) kp = x; }
            EnJeu Gard()
            {
                if (alD.Count < 2) return kp;
                var w = alD.Select(x => (SAVE_W.TryGetValue(x.Role ?? "", out var v) ? v : 1) * x.A[Attr.Def] * (x == kp ? 1.2 : 1) * (x.Poids == null ? 1 : x.Poids[ARRET])).ToList();
                double tot = 0; foreach (var v in w) tot += v;
                double r = Vr() * tot;
                for (int i = 0; i < alD.Count; i++) { r -= w[i]; if (r <= 0) return alD[i]; }
                return kp;
            }
            double pg;
            if (open || kp == null) pg = Clamp(.55 * MathsJs.Exp((sk - 10) / 12), .3, .85);
            else
            {
                double kv = kp.A[Attr.Def] * .5 + kp.A[Attr.Lec] * .3 + kp.A[Attr.Rot] * .2 - (kp.Boost < 10 ? 1 : 0);
                pg = Clamp(xg * MathsJs.Exp((sk - kv) / 14), .02, .85);
            }
            sh.St.Sc += 15; ev.Side = ai; ev.Act = sh;
            if (H.Rnd() < pg)
            {
                Sc[ai]++; sh.St.G++; sh.St.Sh++; Shots[ai]++; sh.St.Sc += 100;
                var lt = Lt[ai]; var mates = alA.Where(x => x != sh).ToList(); bool bon = lt != null && lt != sh && alA.Contains(lt);
                var ast = assist ?? (mates.Count > 0 && H.Rnd() < (bon ? STAT_AST[0] : STAT_AST[1]) * (Np >= 3 ? 1 : .8) ? (bon ? lt : H.Pick(mates)) : null);
                if (ast != null) { ast.St.As++; ast.St.Sc += 50; }
                ev.Kind = "goal"; ev.Goal = ai; Kick = true; Z = 1;
                string n = sh.P.Nom;
                ev.Txt = open ? $"BUT ! {n} profite d’un trou dans la rotation"
                    : kind == "long" ? $"BUT ! Frappe lointaine de {n}"
                    : aerial ? Pick3(H, $"BUT ! {n} conclut en aérien", $"BUT ! Double touche de {n}", $"BUT ! {n} reprend de volée en l’air")
                    : Pick3(H, $"BUT ! {n} trompe la défense", $"BUT ! Tir puissant de {n}", $"BUT ! {n} place le ballon au fond");
                if (ast != null) ev.Txt += $" (passe de {ast.P.Nom})";
                if (open) ev.Sub = "open";
                else if (kind == "long") ev.Sub = "long";
                else if (aerial) ev.Sub = s[Attr.Aer] > 14 && s[Attr.Fla] > 13 && H.Rnd() < .3 ? "airdribble" : H.Rnd() < .15 ? "ceiling" : Pick3(H, "aerial", "double", "redirect");
                else
                {
                    double Pz(double x) => Math.Max(0, x);
                    ev.Sub = Pondere(new[] { ("power", .4 + s[Attr.Tir] / 12), ("flick", .15 + Pz(s[Attr.Fla] - 10) * .25), ("placed", 1.0), ("redirect", .3 + Pz(s[Attr.Aer] - 10) * .12), ("pinch", .35) }, H.Rnd, "placed");
                }
                ev.Assist = ast; ev.Xg = pg; ev.Ctr = Ctr; Lt = new EnJeu[] { null, null };
            }
            else
            {
                ev.Kind = "save";
                bool cadre = kp != null && !open && H.Rnd() < (kind == "long" ? STAT_CADRE * .6 : STAT_CADRE); ev.Cadre = cadre;
                if (cadre)
                {
                    var g = Gard(); g.St.Sv++; g.St.Sc += 50; sh.St.Sh++; Shots[ai]++;
                    ev.Txt = Pick3(H, $"Arrêt de {g.P.Nom} devant {sh.P.Nom}", $"{g.P.Nom} sort le tir de {sh.P.Nom}", $"Parade de {g.P.Nom}"); ev.Keeper = g;
                }
                else if (kp != null && !open && kind != "long" && H.Rnd() < .5)
                {
                    var g = Gard(); g.St.Sc += 15;
                    ev.Txt = H.Pick(new[] { $"{g.P.Nom} contre la frappe de {sh.P.Nom}", $"Tir de {sh.P.Nom} contré par {g.P.Nom}" }); ev.Keeper = g; ev.Contre = true;
                }
                else ev.Txt = $"{sh.P.Nom} manque le cadre";
                if (kind == "long") ev.Txt = $"{sh.P.Nom} tente sa chance de loin, " + (cadre ? $"{ev.Keeper.P.Nom} capte" : "à côté");
                if (H.Rnd() < .22) { Z = 2; ev.Txt += ", le rebond reste chaud"; }
                else { Poss = 1 - ai; Z = H.Rnd() < .5 ? 0 : 1; Lt = new EnJeu[] { null, null }; }
                ev.Sub = cadre ? (aerial ? "airsave" : pg > .42 ? "bigsave" : Pick3Two(H, "save", "block")) : ev.Contre ? "block" : "miss";
                ev.Shooter = sh; ev.Reb = Z == 2 && Poss == ai; ev.Xg = pg; ev.Long = kind == "long"; ev.Aer = aerial;
            }
            Ctr = false; lp = false; lpPl = lpTo = null;
        }

        static string Pick3Two(Hasard h, string a, string b) => h.Pick(new[] { a, b });
    }
}
