using System;
using System.Collections.Generic;
using System.Linq;
using Kickdrive.Coeur.Commun;
using Kickdrive.Coeur.Moteur;
using static Kickdrive.Coeur.Commun.Outils;

namespace Kickdrive.Coeur.Carriere
{
    /// <summary>Tournois (js/carriere/competitions.js) : tableaux, tours, résultats, qualifications, bilan par format.</summary>
    public sealed partial class Carriere
    {
        static readonly int[] SEED16 = { 1, 16, 8, 9, 4, 13, 5, 12, 2, 15, 7, 10, 3, 14, 6, 11 }, SEED8 = { 1, 8, 4, 5, 2, 7, 3, 6 };

        public static Tableau MakeBracket(List<string> ids, string type)
        {
            int n = ids.Count; var sd = n == 16 ? SEED16 : SEED8;
            var r0 = new List<Rencontre>();
            for (int i = 0; i < n; i += 2) r0.Add(new Rencontre { A = ids[sd[i] - 1], B = ids[sd[i + 1] - 1] });
            return new Tableau { Rounds = new List<List<Rencontre>> { r0 }, R = Log2Sup(n), Type = type, N = EvFmt(type) ?? 3 };
        }

        public static int BoFor(Tableau br, int r)
        {
            bool last = r == br.R - 1;
            if (IsOpen(br.Type)) return last ? 7 : 5;
            return r >= br.R - 2 ? 7 : 5;
        }

        void SimRound(Tableau br, bool lan, bool skipUser)
        {
            int r = br.Rounds.Count - 1;
            foreach (var m in br.Rounds[r])
            {
                if (m.W != null) continue;
                if (skipUser && (m.A == S.User || m.B == S.User)) continue;
                var res = M.SimSeries(Team(m.A), Team(m.B), BoFor(br, r), new ContexteMatch { Lan = lan, N = br.N == 0 ? 3 : br.N });
                m.Wa = res.Wa; m.Wb = res.Wb; m.Games = res.Games; m.W = res.Wa > res.Wb ? m.A : m.B;
            }
        }

        /// <summary>nextRound : "done" si la finale est jouée, "oui" si un tour est ajouté, "non" s'il reste des séries.</summary>
        static string NextRound(Tableau br)
        {
            var r = br.Rounds[br.Rounds.Count - 1];
            if (r.Any(m => m.W == null)) return "non";
            if (r.Count == 1) return "done";
            var nr = new List<Rencontre>();
            for (int i = 0; i < r.Count; i += 2) nr.Add(new Rencontre { A = r[i].W, B = r[i + 1].W });
            br.Rounds.Add(nr);
            return "oui";
        }

        void SimAll(Tableau br, bool lan) { string k; do { SimRound(br, lan, false); k = NextRound(br); } while (k == "oui"); }

        /// <summary>places : place finale de chaque équipe (1, 2, 3, 5, 9…), dans l'ordre où elles sont éliminées.</summary>
        static Ordre<int> Places(Tableau br)
        {
            var o = new Ordre<int>();
            for (int i = 0; i < br.Rounds.Count; i++)
                foreach (var m in br.Rounds[i]) { string lo = m.W == m.A ? m.B : m.A; o[lo] = (1 << (br.R - i - 1)) + 1; }
            var f = br.Rounds[br.Rounds.Count - 1][0]; o[f.W] = 1;
            return o;
        }

        public static int PlIdx(int p) => p == 1 ? 0 : p == 2 ? 1 : p <= 4 ? 2 : p <= 8 ? 3 : 4;
        public static string PlTxt(int p) => p == 1 ? "Vainqueur" : p == 2 ? "Finaliste" : p <= 4 ? "Demi-finaliste" : p <= 8 ? "Quart de finaliste" : "Top 16";

        Ordre<int> ApplyResults(Tableau br, string type, string name)
        {
            var pls = Places(br);
            foreach (var id in pls.Cles.ToList())
            {
                var t = Team(id); int i = PlIdx(pls[id]);
                t.Pts.Sp += PTS[type][i]; t.Pts.Ss += PTS[type][i];
                double pr = PRIZE[type][i] * (IsOpen(type) && br.R == 3 ? .6 : 1);
                if (id == S.User)
                {
                    S.Budget += pr; FinLog($"Gains {name}", pr); PrimesGains(pr);
                    if (S.Sb != null)
                    {
                        int g = 0;
                        foreach (var r in br.Rounds) foreach (var m in r) if (m.W != null && (m.A == id || m.B == id)) g += m.A == id ? m.Wa : m.Wb;
                        S.Sb.Gw = (S.Sb.Gw ?? 0) + g;
                    }
                    RecordUser(type, name, pls[id], br.R);
                }
                else t.Budget += pr * .6;
                if (pls[id] == 1)
                {
                    t.Rep = Clamp(t.Rep + (EvFmt(type) != null ? 1 : type == "open" ? 2 : type == "major" ? 5 : 8), 1, 99);
                    foreach (var pid in t.Starters) Pl(pid).Car.T++;
                }
            }
            LegendesTournoi(br, type, pls); // P21 : séries, Majors et Mondiaux, plus jeune vainqueur
            return pls;
        }

        void RecordUser(string type, string name, int place, int R)
        {
            S.Hist.Insert(0, new Resultat { S = S.Season, Name = name, Place = place });
            var sb = S.Sb;
            if (type == "open") sb.Open = Math.Min(sb.Open, place);
            if (type == "major") { sb.Maj = true; sb.MajP = Math.Min(sb.MajP ?? 99, place); if (place == 1) sb.Mwin = true; }
            if (type == "worlds") { sb.Wq = true; if (place == 1) sb.Wwin = true; }
            ObjVerifier(); ClubResultat(type, place); ManagerResultat(type, name, place); // P20, P19
            if (place == 1) { S.Troph.Add($"{name} · saison {S.Season}"); S.Board.Conf = Clamp(S.Board.Conf + (EvFmt(type) != null ? 3 : type == "open" ? 8 : 20), 0, 100); }
            else if (place <= 4) S.Board.Conf = Clamp(S.Board.Conf + 3, 0, 100);
        }

        /// <summary>qualified : les qualifiés d'un Major (points de la période) ou du Mondial (points de la saison).</summary>
        List<string> Qualified(string type)
        {
            bool sp = type == "major";
            double Pt(Equipe t) => sp ? t.Pts.Sp : t.Pts.Ss;
            var o = new List<Equipe>();
            foreach (var (r, q) in QUOTA)
            {
                var ts = TriJs.Trier(S.Teams.Valeurs().Where(t => t.Region == r).ToList(), (a, b) => { double d = Pt(b) - Pt(a); return d != 0 ? d : b.Rep - a.Rep; });
                o.AddRange(ts.Take(q));
            }
            return TriJs.Trier(o, (a, b) => Pt(b) * Reg(b.Region).Str - Pt(a) * Reg(a.Region).Str).Select(t => t.Id).ToList();
        }

        /// <summary>startEvent : début d'un tournoi de la semaine.</summary>
        void StartEvent(Semaine info)
        {
            EnsureRoster(); Circuit();
            string type = info.Ev;
            string name = NomEpreuve(info);
            bool lan = !IsOpen(type);
            if (IsOpen(type))
            {
                foreach (var reg in REG)
                {
                    var ids = TriJs.Trier(S.Teams.Valeurs().Where(t => t.Region == reg.Cle).ToList(), (a, b) => { double d = b.Pts.Sp - a.Pts.Sp; return d != 0 ? d : b.Rep - a.Rep; }).Select(t => t.Id).ToList();
                    var pris = ids.Take(ids.Count >= 16 ? 16 : 8).ToList();
                    if (reg.Cle == U().Region && !pris.Contains(S.User)) pris[pris.Count - 1] = S.User;
                    var br = MakeBracket(pris, type);
                    if (reg.Cle == U().Region) S.Event = new Tournoi { Type = type, Name = name, Lan = lan, Br = br, Done = false, N = br.N };
                    else { SimAll(br, lan); ApplyResults(br, type, name); }
                }
                if (!S.Event.Br.Rounds[0].Any(m => m.A == S.User || m.B == S.User)) { SimAll(S.Event.Br, lan); FinishEvent(true); }
            }
            else
            {
                var q = Qualified(type); var br = MakeBracket(q, type);
                S.Event = new Tournoi { Type = type, Name = name, Lan = lan, Br = br, Done = false };
                if (!q.Contains(S.User))
                {
                    SimAll(br, lan); FinishEvent(true);
                    NewsMonde($"Pas de {name} cette fois", $"{U().Name} n’est pas qualifiée pour le {name}. Vous pouvez suivre les résultats dans l’onglet Compétition.");
                }
                else NewsAdd($"Qualifiés pour le {name} !", $"{U().Name} fait partie des 16 meilleures équipes du monde pour ce {name}. La pression d’une LAN pèse sur le sang-froid de vos joueurs." + PhraseLieu(info));
            }
            BilanDebut();
        }

        void FinishEvent(bool silent)
        {
            var e = S.Event; var pls = ApplyResults(e.Br, e.Type, e.Name); var f = e.Br.Rounds[e.Br.Rounds.Count - 1][0]; var wt = Team(f.W);
            int up = pls.Ou(S.User, 0);
            if (!silent || up != 0)
                NewsAdd($"{e.Name} : {wt.Name} s’impose", $"{wt.Name} bat {Team(f.W == f.A ? f.B : f.A).Name} {Math.Max(f.Wa, f.Wb)}-{Math.Min(f.Wa, f.Wb)} en finale."
                    + (up != 0 ? $" {U().Name} termine {PlTxt(up).ToLowerInvariant()} et gagne {Eur(PRIZE[e.Type][PlIdx(up)] * (IsOpen(e.Type) && e.Br.R == 3 ? .6 : 1))}." : ""));
            CircuitEpreuveFinie(e, pls);
            if (e.Type == "major") foreach (var t in S.Teams.Valeurs()) t.Pts.Sp = 0;
            BilanFin(e);
            S.LastEvent = new DernierTournoi { Name = e.Name, Br = e.Br, Type = e.Type }; S.Event = null;
        }

        /* ---------- bilan par format (#128) ---------- */
        public static string FmtNom(int n) => n == 2 ? "2c2" : n == 1 ? "1c1" : "3c3";

        void BilanDebut()
        {
            var e = S.Event;
            if (e == null || e.Ss0 != null) return;
            e.Ss0 = new Ordre<StatsSaison>();
            foreach (var id in U().Roster) { var s = Pl(id).Ss; e.Ss0[id] = new StatsSaison { Gp = s.Gp, G = s.G, As = s.As, Sv = s.Sv, Sh = s.Sh, Mvp = s.Mvp }; }
        }

        void BilanFin(Tournoi e)
        {
            if (e.Ss0 == null) return;
            int n = e.N ?? EvFmt(e.Type) ?? 3;
            var B = S.Bilan ?? (S.Bilan = new SortedDictionary<int, BilanFormat>());
            if (!B.TryGetValue(n, out var b)) B[n] = b = new BilanFormat();
            foreach (var r in e.Br.Rounds)
                foreach (var m in r)
                {
                    if (m.W == null || (m.A != S.User && m.B != S.User)) continue;
                    bool uA = m.A == S.User;
                    if (m.W == S.User) b.W++; else b.L++;
                    b.Gw += uA ? m.Wa : m.Wb; b.Gl += uA ? m.Wb : m.Wa;
                }
            foreach (var id in e.Ss0.Cles)
            {
                var s0 = e.Ss0[id]; var p = S.Players.Ou(id);
                if (p == null || p.Ss == null) continue;
                int gp = p.Ss.Gp - s0.Gp;
                if (gp <= 0) continue;
                if (!b.J.Essayer(id, out var j)) b.J[id] = j = new BilanJoueur { Nm = p.Nom };
                j.Nm = p.Nom; j.Gp += gp; j.G += p.Ss.G - s0.G; j.As += p.Ss.As - s0.As; j.Sv += p.Ss.Sv - s0.Sv; j.Mvp += p.Ss.Mvp - s0.Mvp;
            }
        }

        /// <summary>userMatch : la série du joueur à jouer dans le tour en cours, sinon null.</summary>
        public Rencontre UserMatch()
        {
            var e = S.Event; if (e == null) return null;
            var r = e.Br.Rounds[e.Br.Rounds.Count - 1];
            return r.FirstOrDefault(m => m.W == null && (m.A == S.User || m.B == S.User));
        }

        /// <summary>progressEvent : simule le reste du tour, puis les tours suivants tant que le joueur n'a pas de série.</summary>
        public void ProgressEvent()
        {
            var e = S.Event; SimRound(e.Br, e.Lan, true);
            if (UserMatch() != null) return;
            var k = NextRound(e.Br);
            if (k == "done") { FinishEvent(false); return; }
            if (UserMatch() == null) ProgressEvent();
        }

        /// <summary>Série du joueur simulée comme celles de l'ordinateur (RLM.simRest de js/demarrage.js), puis la suite du tournoi.
        /// Même suite de tirages que MoteurMatch.SimSeries (PlayGame puis AiAdjust des deux côtés, SeriesAfter), mais on garde chaque manche
        /// et ses événements pour l'écran « pourquoi on a perdu » (P3). Renvoie null s'il n'y avait pas de série à jouer.</summary>
        public SerieJouee SimRest()
        {
            var m = UserMatch(); if (m == null) return null;
            var u = U(); var o = Team(m.A == S.User ? m.B : m.A);
            int bo = BoFor(S.Event.Br, S.Event.Br.Rounds.Count - 1), need = (bo + 1) / 2;
            var ctx = new ContexteMatch { Lan = S.Event.Lan, N = S.Event.N ?? 3 }; // 2c2 / 1c1 aussi quand on simule depuis le Bureau
            var r = new SerieJouee { Adv = o, Event = S.Event.Name, Bo = bo, Tac = new Tactique { Style = u.Tac.Style, Kick = u.Tac.Kick, Tempo = u.Tac.Tempo, Press = u.Tac.Press, Boost = u.Tac.Boost, Demo = u.Tac.Demo } };
            while (r.Wa < need && r.Wb < need)
            {
                var g = M.NouvelleManche(u, o, ctx);
                var evs = new List<Evenement>();
                while (!g.Done) { var ev = g.Step(); if (ev != null) evs.Add(ev); }
                M.PostGame(g, ctx);
                r.Manches.Add(new MancheJouee { G = g, Evs = evs });
                if (g.Sc[0] > g.Sc[1]) r.Wa++; else r.Wb++;
                M.AiAdjust(u, g.Sc[0] < g.Sc[1]);
                M.AiAdjust(o, g.Sc[1] < g.Sc[0]);
            }
            M.SeriesAfter(u, o, r.Wa > r.Wb);
            GainSerie(r.Wa > r.Wb, r.Wa, o); // gain du match, comme une série regardée (SerieDirecte.Terminer)
            bool uA = m.A == S.User;
            m.Wa = uA ? r.Wa : r.Wb; m.Wb = uA ? r.Wb : r.Wa; m.W = r.Wa > r.Wb ? S.User : o.Id;
            ProgressEvent();
            PresseVerifier();
            return r;
        }
    }

    /// <summary>Une manche jouée par le joueur : la partie (score, démos, possession, stats) et ses événements dans l'ordre.</summary>
    public sealed class MancheJouee { public Manche G; public List<Evenement> Evs; }

    /// <summary>La série du joueur telle qu'elle vient d'être simulée (votre équipe est toujours le côté 0).</summary>
    public sealed class SerieJouee
    {
        public Equipe Adv; public string Event; public int Bo, Wa, Wb; public Tactique Tac;
        public List<MancheJouee> Manches = new List<MancheJouee>();
        /// <summary>Décisions prises en direct (P15), vide pour une série simulée.</summary>
        public List<DecisionDirect> Decisions = new List<DecisionDirect>();
        public bool Gagne => Wa > Wb;
    }
}
