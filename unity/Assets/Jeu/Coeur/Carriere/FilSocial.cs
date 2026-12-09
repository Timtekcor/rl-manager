using System;
using System.Collections.Generic;
using System.Linq;
using Kickdrive.Coeur.Commun;
using Kickdrive.Coeur.Moteur;
using static Kickdrive.Coeur.Commun.Outils;

namespace Kickdrive.Coeur.Carriere
{
    /// <summary>P12 · ce qui fait vivre la presse et le fil Flux : chaque semaine (Advance) et après chaque série du joueur
    /// (SimRest, SerieDirecte.Terminer). Règles : docs/GDD.md § 20.</summary>
    public sealed partial class Carriere
    {
        /// <summary>Fil Flux, le plus récent en premier (filtre : club, type d'auteur ; max éléments).</summary>
        public List<PostFlux> Fil(string club = null, string auteur = null, int max = FIL_MAX) =>
            Presse().Fil.Where(p => (club == null || p.Club == club) && (auteur == null || p.Auteur == auteur)).Take(max).ToList();

        /// <summary>Articles, le plus récent en premier (une : seulement ceux à la une).</summary>
        public List<ArticlePresse> Articles(bool une = false, int max = ARTICLES_MAX) => Presse().Articles.Where(a => !une || a.Une).Take(max).ToList();

        public ArticlePresse ArticleDe(string id) => S.Presse?.Articles.FirstOrDefault(a => a.Id == id);

        bool PresseActive => S.User != null && !S.Fired && U() != null;

        /* ---------- la semaine (fin de Advance) ---------- */
        void PresseSemaine()
        {
            if (!PresseActive) return;
            var P = Presse(); int w = SemAbs;
            if (P.DerSem == w) { PresseVerifier(); return; }
            P.DerSem = w;
            var u = U(); var h = Alea("sem", w);

            // une conférence d'une semaine passée n'attend plus
            foreach (var c in P.Confs.Where(x => x.Etat == "attente" && (x.S - 1) * CAL.Length + x.W < w).ToList()) Manquer(c);
            // les fans reviennent lentement vers leur humeur de fond, les rivalités s'apaisent, les rumeurs vieillissent
            P.Fans += (Clamp(45 + u.Rep * .2, 40, 65) - P.Fans) * .05;
            P.Attentes += (Clamp(u.Rep, 10, 90) - P.Attentes) * .04;
            foreach (var k in P.Riv.Cles.ToList()) { var r = P.Riv[k]; r.Score = Math.Max(0, r.Score - .8); if (r.Score < 1 && r.Nee == 0) P.Riv.Retirer(k); }
            foreach (var r in P.Rumeurs.Where(x => x.Etat == "active" && w - ((x.S - 1) * CAL.Length + x.W) > RUMEUR_DUREE)) r.Etat = "expiree";
            foreach (var pid in u.Roster) P.Banc[pid] = u.Starters.Contains(pid) ? 0 : P.Banc.Ou(pid, 0) + 1;
            foreach (var k in P.Banc.Cles.ToList()) if (!u.Roster.Contains(k)) P.Banc.Retirer(k);

            // trophées de la saison passée (P14)
            if (S.Season > 1 && P.TropheesVus < S.Season - 1)
            {
                P.TropheesVus = S.Season - 1;
                var t = DerniersTrophees();
                if (t != null)
                {
                    void Trophee(JoueurClasse j, string cle)
                    {
                        if (j == null) return;
                        string tr = Langue.TxFr(cle);
                        Post("trophee.media", h, DeMedia(MediaAuHasard(h)), "pos", 3, V(("j", j.Nom), ("c", j.NomEquipe), ("t", tr)), j.Equipe);
                        if (j.Equipe == S.User) Article("trophee", h, true, S.User, ("j", j.Nom), ("c", j.NomEquipe), ("t", tr));
                    }
                    Trophee(t.Mvp, "coeur.presse.tr.mvp"); Trophee(t.Revelation, "coeur.presse.tr.rev");
                }
            }

            // promesses rompues (P11) : ça finit toujours par se savoir
            if (S.Vest != null)
                foreach (var pr in S.Vest.Prom.Where(x => x.Etat == "rompue"))
                {
                    string cle = "prom|" + pr.Pid + "|" + pr.Debut; if (DejaVu(cle)) continue; Vu(cle);
                    var p = Pl(pr.Pid); if (p == null || p.Team != S.User) continue;
                    Fans(-1);
                    Post("promesse.media", h, DeMedia(MediaAuHasard(h)), "neg", 1.5, V(("j", p.Nom), ("c", u.Name)), S.User);
                }

            // épreuves internationales jouées (même sans le club du joueur) : un caster en parle
            if (S.Circuit != null)
                foreach (var ep in S.Circuit.Epreuves)
                {
                    string cle = "ep|" + S.Season + "|" + ep.Cle; if (DejaVu(cle)) continue; Vu(cle);
                    if (ep.Vainqueur == S.User || ep.VainqueurNom == null) continue;
                    Post("monde.caster", h, Caster(h), "neu", ep.Cle == "mondial" ? 5 : 3, V(("w", ep.VainqueurNom), ("f", ep.FinalisteNom), ("e", ep.Nom)), ep.Vainqueur);
                }

            // l'Open régional qui vient de finir : un caster et les fans des deux finalistes
            var le = S.LastEvent;
            if (le != null && IsOpen(le.Type) && le.Br?.Rounds.Count > 0 && !DejaVu("le|" + S.Season + "|" + le.Name))
            {
                Vu("le|" + S.Season + "|" + le.Name);
                var f = le.Br.Rounds[le.Br.Rounds.Count - 1][0];
                string perd = f.W == f.A ? f.B : f.A; var tw = Team(f.W); var tp = Team(perd);
                if (f.W != null && f.W != S.User && tw != null && tp != null)
                {
                    string sc = Math.Max(f.Wa, f.Wb) + "-" + Math.Min(f.Wa, f.Wb);
                    Post("monde.caster", h, Caster(h), "neu", 1, V(("w", tw.Name), ("f", tp.Name), ("e", le.Name)), f.W);
                    Post("victoire.fan", h, Fan(h, f.W), "pos", 1, V(("c", tw.Name), ("a", tp.Name), ("s", sc), ("e", le.Name)), f.W);
                    if (perd != S.User && h.Rnd() < .5) Post("defaite.fan", h, Fan(h, perd), "neg", 1, V(("c", tp.Name), ("a", tw.Name), ("s", Math.Min(f.Wa, f.Wb) + "-" + Math.Max(f.Wa, f.Wb)), ("e", le.Name)), perd);
                }
            }

            // rumeurs du marché : fenêtres de mercato et fin des contrats
            var info = Wk(S.Week);
            if (info.Merc || S.Week == 14) RumeursDeLaSemaine(h, u);

            // la vie du fil : un caster sur le classement mondial, les fans selon leur humeur, un joueur selon son caractère
            if (S.Week >= 4 && S.Week <= 19 && S.Week % 4 == 0)
            {
                var top = Top10Mondial().FirstOrDefault();
                if (top != null) Post("top10.caster", h, Caster(h), "pos", 2, V(("j", top.Nom), ("c", top.NomEquipe), ("n", NombreJs(top.Note))), top.Equipe);
            }
            if (P.Fans >= 66 && h.Rnd() < .5) Post("humeur.haut", h, Fan(h, S.User), "pos", 1, V(("c", u.Name)), S.User);
            else if (P.Fans <= 34 && h.Rnd() < .6) Post("humeur.bas", h, Fan(h, S.User), "neg", 1, V(("c", u.Name)), S.User);
            var ps = u.Roster.Select(Pl).Where(p => p != null).OrderBy(p => p.Id, StringComparer.Ordinal).ToList();
            var boude = ps.Where(p => p.Mor < 35 && Personnalites.De(p).Ego >= 13).OrderBy(p => p.Mor).FirstOrDefault();
            var hype = ps.Where(p => p.Mor >= 75).OrderByDescending(p => p.Pop).FirstOrDefault();
            if (boude != null && h.Rnd() < .5) { Post("joueur.boude", h, DeJoueur(boude), "neg", 1, V(("c", u.Name)), S.User); Fans(-1); }
            else if (hype != null && h.Rnd() < .3) Post("joueur.hype", h, DeJoueur(hype), "pos", 1, V(("c", u.Name)), S.User);

            // crise : 4 défaites sur les 5 dernières séries
            if (S.Form != null && S.Form.Take(5).Count(x => x == "D") >= 4 && w - P.DerCrise >= 6)
            {
                P.DerCrise = w; Fans(-3);
                Article("crise", h, true, S.User, ("c", u.Name), ("n", NombreJs(S.Form.Take(5).Count(x => x == "D"))), ("man", S.Man));
            }
            PresseVerifier();
        }

        void RumeursDeLaSemaine(Hasard h, Equipe u)
        {
            // un joueur du club : celui qui vaut le plus, ou celui qui veut partir
            var mien = u.Roster.Select(Pl).Where(p => p != null).OrderByDescending(p => VeutPartir(p.Id) ? 1 : 0).ThenByDescending(Value).ThenBy(p => p.Id, StringComparer.Ordinal).FirstOrDefault();
            if (mien != null && h.Rnd() < .7)
            {
                if (S.Week == 14 && mien.Ct != null && mien.Ct.End <= S.Season) PublierRumeur(mien.Id, h.Rnd() < .5 ? S.User : PlusGrandClub(h, u.Rep, mien.Region), h.Rnd() < .5 ? "prolongation" : "interet");
                else if (VeutPartir(mien.Id)) PublierRumeur(mien.Id, PlusGrandClub(h, u.Rep, mien.Region), "depart");
                else { string v = PlusGrandClub(h, u.Rep, mien.Region); if (v != null) PublierRumeur(mien.Id, v, h.Rnd() < .3 ? "offre" : "interet"); }
            }
            // une star du monde
            if (h.Rnd() < .6)
            {
                var stars = S.Players.Valeurs().Where(p => p.Team != null && p.Team != S.User).OrderByDescending(Ovr).ThenBy(p => p.Id, StringComparer.Ordinal).Take(30).ToList();
                if (stars.Count > 0)
                {
                    var p = stars[(int)Math.Floor(h.Rnd() * stars.Count)];
                    string v = PlusGrandClub(h, Team(p.Team).Rep - 5, null, p.Team);
                    if (v != null) PublierRumeur(p.Id, v, h.Rnd() < .25 ? "offre" : "interet");
                }
            }
        }

        /// <summary>Un club plus réputé (de la région si donnée, sinon du monde), tiré par le hasard dérivé ; null s'il n'y en a pas.</summary>
        string PlusGrandClub(Hasard h, double rep, string region, string sauf = null)
        {
            var l = S.Teams.Valeurs().Where(t => t.Id != S.User && t.Id != sauf && t.Rep > rep && (region == null || t.Region == region)).OrderBy(t => t.Id, StringComparer.Ordinal).ToList();
            if (l.Count == 0) l = S.Teams.Valeurs().Where(t => t.Id != S.User && t.Id != sauf && t.Rep > rep).OrderBy(t => t.Id, StringComparer.Ordinal).ToList();
            return l.Count == 0 ? null : l[(int)Math.Floor(h.Rnd() * l.Count)].Id;
        }

        /* ---------- après chaque série et pendant les tournois ---------- */
        /// <summary>Couvre les séries jouées par le club, la fin d'une épreuve et ouvre les conférences d'avant-match. Appelée par Advance,
        /// SimRest et SerieDirecte.Terminer ; sans effet si rien de neuf (on peut l'appeler plusieurs fois).</summary>
        public void PresseVerifier()
        {
            if (!PresseActive) return;
            var P = Presse(); var ev = S.Event;
            if (ev != null)
            {
                string cle = S.Season + "|" + S.Week + "|" + ev.Name;
                if (P.EvCours != cle) P.EvCours = cle;
                CouvrirSeries(ev.Br, ev.Name, ev.Type);
                ConferencesAvant(ev);
            }
            else if (P.EvCours != null)
            {
                var le = S.LastEvent;
                if (le != null && P.EvCours.EndsWith("|" + le.Name, StringComparison.Ordinal)) { CouvrirSeries(le.Br, le.Name, le.Type); FinEpreuve(le); }
                P.EvCours = null;
            }
        }

        void CouvrirSeries(Tableau br, string name, string type)
        {
            var P = Presse();
            for (int ri = 0; ri < br.Rounds.Count; ri++)
                foreach (var m in br.Rounds[ri])
                {
                    if (m.W == null || (m.A != S.User && m.B != S.User)) continue;
                    string cle = "serie|" + P.EvCours + "|" + ri; if (DejaVu(cle)) continue; Vu(cle);
                    Serie(m, ri, br, name, type);
                }
        }

        /// <summary>Stats de la série pour chaque joueur du club (différence avec le dernier passage) ; met le relevé à jour.</summary>
        Dictionary<string, int[]> StatsSerie()
        {
            var P = Presse(); var d = new Dictionary<string, int[]>();
            foreach (var p in U().Roster.Select(Pl).Where(p => p != null && p.Ss != null))
            {
                int[] now = { p.Ss.Gp, p.Ss.G, p.Ss.As, p.Ss.Sv, p.Ss.Mvp };
                var avant = (P.Snap.Ou(p.Id) ?? "").Split(',').Select(x => int.TryParse(x, out var v) ? v : 0).ToArray();
                if (avant.Length == 5 && now[0] >= avant[0]) d[p.Id] = now.Select((v, i) => v - avant[i]).ToArray();
                P.Snap[p.Id] = string.Join(",", now);
            }
            foreach (var k in P.Snap.Cles.ToList()) if (!U().Roster.Contains(k)) P.Snap.Retirer(k);
            return d;
        }

        void Serie(Rencontre m, int ri, Tableau br, string name, string type)
        {
            var P = Presse(); var u = U(); string advId = m.A == S.User ? m.B : m.A; var adv = Team(advId); if (adv == null) return;
            var h = Alea("serie", P.EvCours, ri);
            foreach (var c in P.Confs.Where(x => x.Etat == "attente" && x.Moment == "avant").ToList()) Manquer(c);
            bool won = m.W == S.User, lan = !IsOpen(type), finale = ri == br.R - 1, mondial = type == "worlds";
            int sw = m.A == S.User ? m.Wa : m.Wb, so = m.A == S.User ? m.Wb : m.Wa;
            string score = sw + "-" + so;
            double ecart = M.TeamOvr(adv) - M.TeamOvr(u);
            bool exploit = won && ecart >= 4, chute = !won && ecart <= -6;
            double poids = (mondial ? 5 : lan ? 3 : 1) * (finale ? 1.5 : 1);
            var st = StatsSerie();
            var vals = V(("c", u.Name), ("a", adv.Name), ("s", score), ("e", name));

            Fans(won ? (lan ? 3 : 1.5) + (exploit ? 3 : 0) + (finale ? 2 : 0) : -(lan ? 2.5 : 1.5) - (chute ? 3 : 0));
            Attentes(won ? 1.5 : -1);
            var r = Riv(advId);
            if (won) { r.Victoires++; RivaliteMonte(advId, r.Nee > 0 || r.Score >= 25 ? 4 : 1, h); }
            else { r.Defaites++; if (finale) r.Finales++; RivaliteMonte(advId, 10 + (finale ? 12 : 0) + (lan ? 4 : 0), h); }

            // les fans, puis un caster pour un exploit
            Post(won ? (exploit ? "exploit.fan" : "victoire.fan") : "defaite.fan", h, Fan(h, S.User), won ? "pos" : "neg", poids, vals, S.User);
            if (exploit) Post("exploit.caster", h, Caster(h), "pos", poids * 1.5, vals, S.User);
            // un joueur du club, selon son caractère
            var ps = u.Starters.Select(Pl).Where(p => p != null).OrderBy(p => p.Id, StringComparer.Ordinal).ToList();
            if (ps.Count > 0 && (lan || finale || h.Rnd() < .5))
            {
                if (won)
                {
                    var best = ps.OrderByDescending(p => st.TryGetValue(p.Id, out var x) ? x[1] * 2 + x[2] + x[4] * 3 : 0).ThenBy(p => p.Id, StringComparer.Ordinal).First();
                    Post("victoire.joueur", h, DeJoueur(best), "pos", poids, vals, S.User);
                }
                else
                {
                    var star = ps.Where(p => { var k = Personnalites.De(p); return k.Ego >= 15 && k.Pro <= 11; }).FirstOrDefault();
                    if (star != null && h.Rnd() < .7) { Post("defaite.star", h, DeJoueur(star), "neg", poids, vals, S.User); Fans(-1); }
                    else if (h.Rnd() < .4)
                    {
                        var calme = ps.OrderByDescending(p => Personnalites.De(p).Leadership).ThenBy(p => p.Id, StringComparer.Ordinal).First();
                        Post("defaite.joueur", h, DeJoueur(calme), "neu", poids, vals, S.User);
                    }
                }
            }
            // l'adversaire qui gagne et qui a de l'ego vient chambrer
            if (!won)
            {
                var chambreur = adv.Starters.Select(Pl).Where(p => p != null && Personnalites.De(p).Ego >= 15).OrderBy(p => p.Id, StringComparer.Ordinal).FirstOrDefault();
                if (chambreur != null && h.Rnd() < .5) { Post("adversaire.joueur", h, DeJoueur(chambreur), "neg", poids, V(("c", u.Name), ("a", adv.Name), ("s", so + "-" + sw), ("e", name)), adv.Id); RivaliteMonte(advId, 3, h); }
            }
            // un jeune qui explose, un remplaçant qui revient : une fois par joueur et par saison
            foreach (var p in ps)
            {
                if (!st.TryGetValue(p.Id, out var x) || x[0] == 0) continue;
                if (p.Age <= 19 && (x[1] + x[2] >= 5 || x[4] >= 2) && !DejaVu("jeune|" + S.Season + "|" + p.Id))
                {
                    Vu("jeune|" + S.Season + "|" + p.Id);
                    Post("jeune.fan", h, Fan(h, S.User), "pos", poids, V(("j", p.Nom), ("c", u.Name), ("g", NombreJs(p.Age))), S.User);
                    Article("jeune", h, lan, S.User, ("j", p.Nom), ("c", u.Name), ("g", NombreJs(p.Age)), ("e", name));
                }
                int banc = P.Banc.Ou(p.Id, 0);
                if (won && banc >= 2 && (x[4] >= 1 || x[1] >= 3) && !DejaVu("retour|" + S.Season + "|" + p.Id))
                {
                    Vu("retour|" + S.Season + "|" + p.Id); P.Banc[p.Id] = 0;
                    Article("retour", h, false, S.User, ("j", p.Nom), ("c", u.Name), ("n", NombreJs(banc)), ("e", name));
                }
            }
            // séries de victoires, exploits
            int suite = S.Form == null ? 0 : S.Form.TakeWhile(x => x == "V").Count();
            if (won && suite >= 4 && SemAbs - P.DerSerie >= 4) { P.DerSerie = SemAbs; Article("serie", h, false, S.User, ("c", u.Name), ("n", NombreJs(suite))); }
            if (exploit && (lan || finale)) Article("exploit", h, lan, S.User, ("c", u.Name), ("a", adv.Name), ("s", score), ("e", name));
        }

        void ConferencesAvant(Tournoi ev)
        {
            bool lan = !IsOpen(ev.Type);
            if (!lan && ev.Type != "open") return;
            var um = UserMatch(); if (um == null) return;
            int ri = ev.Br.Rounds.Count - 1; string adv = um.A == S.User ? um.B : um.A;
            bool finale = ri == ev.Br.R - 1;
            string ctx = lan && ri == 0 ? (ev.Type == "worlds" ? "mondial" : "major") : finale ? "finale" : lan && ri == ev.Br.R - 2 ? "decisive" : EstRival(adv) ? "rivalite" : null;
            if (ctx == null) return;
            string cle = "conf|" + Presse().EvCours + "|" + ri; if (DejaVu(cle)) return; Vu(cle);
            CreerConference("avant", ctx, ev.Name, adv);
        }

        void FinEpreuve(DernierTournoi le)
        {
            var P = Presse(); var u = U();
            var res = S.Hist.FirstOrDefault();
            if (res == null || res.Name != le.Name || res.S != S.Season) return;
            int place = res.Place; bool lan = !IsOpen(le.Type), mondial = le.Type == "worlds";
            var h = Alea("fin", P.EvCours ?? le.Name, S.Season, S.Week);
            var f = le.Br.Rounds[le.Br.Rounds.Count - 1][0];
            // qui nous a sortis (ou le finaliste battu)
            string adv = null;
            foreach (var r in le.Br.Rounds) foreach (var m in r) if (m.W != null && (m.A == S.User || m.B == S.User)) adv = m.A == S.User ? m.B : m.A;
            var a = Team(adv);
            double poids = mondial ? 5 : lan ? 3 : 1;
            if (place == 1)
            {
                Fans(mondial ? 14 : lan ? 10 : 4); Attentes(mondial ? 10 : lan ? 6 : 2);
                Post("titre.fan", h, Fan(h, S.User), "pos", poids * 2, V(("c", u.Name), ("e", le.Name)), S.User);
                var leader = u.Starters.Select(Pl).Where(p => p != null).OrderByDescending(p => Personnalites.De(p).Leadership).ThenBy(p => p.Id, StringComparer.Ordinal).FirstOrDefault();
                if (leader != null) Post("titre.joueur", h, DeJoueur(leader), "pos", poids * 2, V(("c", u.Name), ("e", le.Name)), S.User);
                Article("titre", h, lan, S.User, ("c", u.Name), ("e", le.Name), ("a", a?.Name), ("s", f.Wa + f.Wb > 0 ? Math.Max(f.Wa, f.Wb) + "-" + Math.Min(f.Wa, f.Wb) : null));
            }
            else if (place == 2)
            {
                Fans(lan ? 1 : -1);
                Post("finale.fan", h, Fan(h, S.User), "neg", poids, V(("c", u.Name), ("a", a?.Name), ("e", le.Name)), S.User);
                Article("finale", h, lan, S.User, ("c", u.Name), ("a", a?.Name), ("e", le.Name), ("s", Math.Min(f.Wa, f.Wb) + "-" + Math.Max(f.Wa, f.Wb)));
            }
            // ce qui avait été promis devant la presse
            if (P.AttEvent == le.Name && P.AttPlace > 0)
            {
                if (place <= P.AttPlace) Fans(3);
                else
                {
                    Fans(-Math.Min(8, 2 + (place - P.AttPlace) * .5));
                    if (P.AttPlace == 1 && place >= 5 && S.Board != null) S.Board.Conf = Clamp(S.Board.Conf - 2, 0, 100);
                }
                P.AttPlace = 0; P.AttEvent = null;
            }
            // conférence d'après : toujours après une LAN, après un Open seulement pour une finale
            // après un Open seulement pour une finale, ou quand un rival nous a sortis
            if (lan || place <= 2) CreerConference("apres", place == 1 ? "titre" : "defaite", le.Name, adv);
            else if (le.Type == "open" && adv != null && EstRival(adv)) CreerConference("apres", "rivalite", le.Name, adv);
        }
    }
}
