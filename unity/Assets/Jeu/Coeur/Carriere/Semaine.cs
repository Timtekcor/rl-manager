using System;
using System.Collections.Generic;
using System.Linq;
using Kickdrive.Coeur.Commun;
using Kickdrive.Coeur.Moteur;
using static Kickdrive.Coeur.Commun.Outils;

namespace Kickdrive.Coeur.Carriere
{
    /// <summary>Options du début de carrière (startCareer).</summary>
    public sealed class OptionsCarriere { public string Man, Name, Short; public double? Conf; public ContratManager Contrat; }

    /// <summary>La semaine et la saison (js/carriere/semaine.js) : simulation hebdomadaire, mercato de l'ordinateur, nouvelle saison, début de carrière.</summary>
    public sealed partial class Carriere
    {
        /// <summary>Progression (#73) : entraînement de l'ordinateur ralenti, baisse des mécaniques dès 24 ans.</summary>
        const double IA_ENT = 1.5; const int VIEUX = 24;

        static double MoyA(Joueur p) => Avg(p.A);
        static int Ovr(Joueur p) => MoteurMatch.Ovr(p);
        static double AgeF(int age) => age <= 18 ? 1.5 : age <= 21 ? 1.15 : age <= 24 ? .75 : .35;

        /// <summary>weekly : une semaine du monde (entraînement, fatigue, moral, entente, finances, recrutement, événements).</summary>
        void Weekly()
        {
            var u = U(); var info = Wk(S.Week);
            int assist = SkillOf("assistant"), analyst = SkillOf("analyst"), coach = SkillOf("coach"), psy = SkillOf("psy");
            var plan = S.Plan; var cnt = new Dictionary<string, int>();
            foreach (var d in plan) cnt[d] = (cnt.TryGetValue(d, out var c) ? c : 0) + 1;
            int Cnt(string k) => cnt.TryGetValue(k, out var v) ? v : 0;
            foreach (var p in S.Players.Valeurs())
            {
                bool mine = p.Team == S.User;
                double ageF = AgeF(p.Age);
                double gap = p.Pot - MoyA(p); double gapF = Clamp(gap / 3, -.25, 1.3); double proF = .6 + p.A[Attr.Pro] / 20 * .8;
                if (mine)
                {
                    string foc = S.Focus.Ou(p.Id);
                    for (int k = 0; k < Attr.Nombre; k++)
                    {
                        string g = Attr.Groupes[k];
                        double rate = 0; foreach (var d in plan) rate += ACT[d].Groupe(g);
                        double sf = g == "m" ? .7 + assist / 20.0 * .6 : g == "j" ? .7 + (coach + analyst) / 40.0 * .6 : .8 + psy / 20.0 * .4;
                        double ff = foc == Attr.Cles[k] ? 2.2 : foc == g ? 1.5 : 1;
                        p.A[k] = Clamp(p.A[k] + .02 * rate * ageF * gapF * proF * sf * ff * (1 + InstNiv("ent") * .08 + CampProg() / 100 + (g == "m" ? MaisonMeca() : 0)) * (.6 + H.Rnd() * .8), 1, 20);
                    }
                    double fs = 0; foreach (var d in plan) fs += ACT[d].F;
                    double f = fs * (1.25 - p.A[Attr.End] / 20 * .5) * (1.1 - psy / 20.0 * .3); if (info.Ev != null) f += 6;
                    p.Fat = Clamp(p.Fat + f * .4 - 6, 0, 100);
                    p.Mor = Clamp(p.Mor + (62 - p.Mor) * .12 + (p.Fat > 75 ? -4 : 0) + Cnt("repos") * .6 + Cnt("stream") * .4 + psy / 20.0 * 1.5 + (u.Starters.Contains(p.Id) ? 0 : (p.Amb > 13 ? -1.5 : 0)), 5, 100);
                    if (p.Fat > 88 && H.Rnd() < .3)
                    {
                        p.Mor = Clamp(p.Mor - 10, 5, 100);
                        NewsAdd($"{p.Nom} frôle le burn-out", $"Fatigue à {NombreJs(RoundJs(p.Fat))} %. Prévoyez des jours de repos ou baissez l’intensité, sinon ses performances vont chuter.");
                    }
                }
                else if (p.Team != null)
                {
                    var t = S.Teams[p.Team];
                    for (int k = 0; k < Attr.Nombre; k++) p.A[k] = Clamp(p.A[k] + .02 * IA_ENT * ageF * gapF * proF * (.7 + t.StaffQ / 20 * .6) * (.6 + H.Rnd() * .8), 1, 20);
                    p.Fat = Clamp(p.Fat + (info.Ev != null ? 4 : 0) - 3 + H.Gauss(), 0, 60);
                    p.Mor = Clamp(p.Mor + (62 - p.Mor) * .15, 5, 100);
                }
                else
                {
                    for (int k = 0; k < Attr.Nombre; k++) p.A[k] = Clamp(p.A[k] + .02 * 2 * ageF * gapF * proF * (.6 + H.Rnd() * .8), 1, 20);
                    p.Fat = Clamp(p.Fat - 5, 0, 100);
                }
            }
            int sc = Cnt("scrim"); var ids = u.Roster;
            foreach (var a in ids) foreach (var b in ids)
                    if (string.CompareOrdinal(a, b) < 0)
                    {
                        double add = sc * 2.2 * (.7 + coach / 20.0 * .6) * (u.Starters.Contains(a) && u.Starters.Contains(b) ? 1 : .6);
                        double c = Clamp(Chem(Pl(a), b) + add, 0, 100); Pl(a).Chem[b] = c; Pl(b).Chem[a] = c;
                    }
            foreach (var t in S.Teams.Valeurs())
                if (t.Id != S.User)
                    foreach (var a in t.Starters) foreach (var b in t.Starters) if (a != b) Pl(a).Chem[b] = Clamp(Chem(Pl(a), b) + 1.2, 0, 100);
            // finances
            double sal = 0; foreach (var id in u.Roster) sal += Pl(id).Ct.Sal;
            double wages = RoundJs(sal / 4.33);
            double ssal = 0; foreach (var x in StaffList()) ssal += x.Sal;
            double sw = RoundJs(ssal / 4.33);
            double spons = SponsorsSemaine(); // P20 : maillot de la ligue = SPONS(réputation), plus les contrats négociés
            double pops = 0; foreach (var id in u.Roster) pops += Pl(id).Pop * 7;
            double stream = RoundJs(Cnt("stream") * pops * (1 + InstNiv("str") * .15) * MaisonStream()), merch = InstNiv("str") * 250, entr = InstEntretien();
            double fr = FRAIS(u.Rep), aide = AIDE(u.Rep);
            S.Budget += spons + aide + stream + merch - wages - sw - fr - entr;
            if (aide != 0) FinLog("Aide de la ligue", aide);
            if (merch != 0) FinLog("Produits dérivés", merch);
            if (entr != 0) FinLog("Entretien des installations", -entr);
            FinLog("Sponsors", spons); FinLog("Frais du club", -fr);
            if (stream != 0) FinLog("Streams des joueurs", stream);
            FinLog("Salaires joueurs", -wages); FinLog("Salaires staff", -sw);
            ClubSemaine(Cnt("stream")); // P20
            S.Fin.Hist.Add(new LigneHisto { S = S.Season, W = S.Week, B = RoundJs(S.Budget.Value) });
            if (S.Fin.Hist.Count > 63) S.Fin.Hist.RemoveAt(0);
            if (S.Budget < 0)
            {
                S.Board.Conf = Clamp(S.Board.Conf - 4, 0, 100);
                if (S.Week % 3 == 0) NewsAdd("Trésorerie dans le rouge", "Le propriétaire s’inquiète du solde négatif. Réduisez la masse salariale ou vendez un joueur.");
            }
            // recrutement
            int j = ScoutJudge();
            foreach (var pid in S.Watch) { if (!S.Players.Contient(pid)) continue; S.Know[pid] = Clamp(S.Know.Ou(pid, 0) + 8 + j * .9 + InstNiv("ana") * 3, 0, 100); }
            foreach (var sid in u.Staff.Scouts)
            {
                var s = S.Staff[sid]; if (s.Reg == null) continue;
                var pool = S.Players.Valeurs().Where(p => p.Region == s.Reg && p.Team != S.User && S.Know.Ou(p.Id, 0) < 70).ToList();
                for (int i = 0; i < 5 && pool.Count > 0; i++)
                {
                    int k = (int)Math.Floor(H.Rnd() * pool.Count); var p = pool[k]; pool.RemoveAt(k);
                    S.Know[p.Id] = Clamp(S.Know.Ou(p.Id, 0) + 12 + s.Judge, 0, 100);
                }
            }
            if (S.Week == 14)
            {
                var ex = u.Roster.Select(Pl).Where(p => p.Ct.End <= S.Season).ToList();
                if (ex.Count > 0) NewsAdd("Contrats en fin de saison", $"{string.Join(", ", ex.Select(p => p.Nom))} {(ex.Count > 1 ? "arrivent" : "arrive")} en fin de contrat à la fin de la saison. Prolongez depuis la fiche du joueur.");
            }
            if (info.Merc) { var avMerc = MercatoAvant(); AiMarket(); MercatoApres(avMerc); }
            if (S.Week % 2 == 0 && H.Rnd() < .35) RandomEvent();
            VestiaireSemaine();
            MercatoSemaine();
            FormationSemaine();
        }

        static double Chem(Joueur p, string autre) => p.Chem.TryGetValue(autre, out var v) ? v : 15;

        public List<Staff> StaffList()
        {
            var s = U().Staff;
            return new[] { s.Coach, s.Assistant, s.Analyst, s.Psy }.Concat(s.Scouts).Where(x => !string.IsNullOrEmpty(x)).Select(id => S.Staff[id]).ToList();
        }

        void RandomEvent()
        {
            var u = U(); var p = Pl(H.Pick(u.Roster)); double r = H.Rnd();
            if (r < .3) { p.Mor = Clamp(p.Mor + 8, 5, 100); NewsAdd($"{p.Nom} cartonne en ranked", $"{p.Nom} a atteint le top 10 du classement de sa région cette semaine. Moral en hausse."); }
            else if (r < .55)
            {
                var q = Pl(H.Pick(u.Roster.Where(x => x != p.Id).ToList()));
                if (q != null)
                {
                    p.Chem[q.Id] = Clamp(Chem(p, q.Id) - 8, 0, 100); q.Chem[p.Id] = p.Chem[q.Id];
                    NewsAdd($"Tensions entre {p.Nom} et {q.Nom}", "Un désaccord sur les rotations a dégénéré en vocal. Leur entente baisse un peu ; des scrims et un bon psychologue aideront.");
                }
            }
            else if (r < .75) { p.Pop = Clamp(p.Pop + 6, 0, 100); NewsAdd($"Le stream de {p.Nom} explose", $"Un clip de {p.Nom} tourne sur les réseaux. Sa popularité monte, et les revenus de stream avec."); }
            else NewsAdd("Rumeurs du marché", $"Des organisations suivent de près {p.Nom}. Attendez-vous à des offres pendant le prochain mercato.");
        }

        /// <summary>aiPeut (#250) : un an de salaire doit tenir dans 60 % du budget du club.</summary>
        static bool AiPeut(Equipe t, Joueur p) => Ask(p) * 12 < t.Budget * .6;

        List<Joueur> ParNote(IEnumerable<Joueur> l, bool desc) => TriJs.Trier(l.ToList(), desc ? (Func<Joueur, Joueur, double>)((a, b) => Ovr(b) - Ovr(a)) : (a, b) => Ovr(a) - Ovr(b));

        /// <summary>aiMarket : mercato des clubs de l'ordinateur, et offres pour les joueurs du club.</summary>
        void AiMarket()
        {
            List<Joueur> Fas() => S.Players.Valeurs().Where(p => p.Team == null).ToList();
            foreach (var t in S.Teams.Valeurs())
            {
                if (t.Id == S.User) continue;
                var fa = Fas().Where(p => p.Region == t.Region && AiPeut(t, p)).ToList();
                if (t.Roster.Count < 3) { var best = ParNote(fa, true).FirstOrDefault(); if (best != null) Sign(best, t, Ask(best), S.Season + H.Ri(0, 1)); continue; }
                if (H.Rnd() < .3)
                {
                    var weak = ParNote(t.Roster.Select(Pl), false).FirstOrDefault(); var best = ParNote(fa, true).FirstOrDefault();
                    if (best != null && Ovr(best) > Ovr(weak) + 4)
                    {
                        Release(weak); Sign(best, t, Ask(best), S.Season + H.Ri(0, 1));
                        if (Ovr(best) >= 74) NewsMonde($"{t.Name} recrute {best.Nom}", $"{best.Nom} ({best.Age} ans) remplace {weak.Nom}.");
                    }
                }
                if (H.Rnd() < .08)
                {
                    var src = S.Teams.Valeurs().Where(o2 => o2.Id != t.Id && o2.Id != S.User && o2.Region == t.Region && o2.Rep < t.Rep).ToList();
                    var o = H.Pick(src);
                    if (o != null)
                    {
                        var star = ParNote(o.Roster.Select(Pl), true).FirstOrDefault(); var weak = ParNote(t.Roster.Select(Pl), false).FirstOrDefault();
                        double fee = Value(star);
                        if (star != null && Ovr(star) > Ovr(weak) + 5 && t.Budget > fee)
                        {
                            t.Budget -= fee; o.Budget += fee; Release(weak); Sign(star, t, Ask(star), S.Season + H.Ri(1, 2));
                            NewsMonde($"Transfert : {star.Nom} rejoint {t.Name}", $"{o.Name} cède son joueur pour {Eur(fee)}.");
                        }
                    }
                }
                FillAI(t);
            }
            var u = U();
            if (H.Rnd() < .45 && u.Roster.Count > 0)
            {
                var p = TriJs.Trier(u.Roster.Select(Pl).ToList(), (a, b) => Value(b) - Value(a))[0];
                var buyers = S.Teams.Valeurs().Where(t => t.Id != S.User && t.Rep > u.Rep && t.Budget > Value(p)).ToList();
                if (buyers.Count > 0 && Ovr(p) > M.TeamOvr(H.Pick(buyers)) - 6)
                {
                    var b = H.Pick(buyers); double fee = RoundJs(Value(p) * (.9 + H.Rnd() * .5) / 1000) * 1000;
                    NewsAdd($"Offre de {b.Name} pour {p.Nom}", $"{b.Name} propose {Eur(fee)} pour {p.Nom}. Le joueur serait tenté par ce projet.", new ActionMessage { Type = "offer", Pid = p.Id, From = b.Id, Fee = fee });
                }
            }
        }

        /// <summary>newSeason : bilan, réputation, vieillissement, retraites, contrats, jeunes, nouvel objectif.</summary>
        void NewSeason()
        {
            CircuitFinSaison();
            LegendesFinSaison(); // P21 : carnets, records, archive de la saison
            var u = U(); var sb = S.Sb; var o = S.Board.Obj;
            bool ok = ObjAtteint(o, sb); var bilan = ObjBilan(o, sb);
            var B = BilanSaisonDebut(ok, bilan);
            S.Board.Conf = Clamp(S.Board.Conf + bilan.d, 0, 100);
            NewsAdd(ok ? "Objectif de saison atteint" : "Objectif de saison manqué",
                ok ? $"Le propriétaire est satisfait : « {o.Text} » est rempli{(bilan.plus ? ", et même dépassé" : "")}. Confiance +{bilan.d}."
                : bilan.proche ? $"« {o.Text} » n’est pas atteint, mais vous n’êtes pas passé loin. Confiance {bilan.d}." : $"« {o.Text} » n’est pas atteint, et de loin. Confiance {bilan.d}.");
            if (S.Board.Conf < 15 && !S.Fired) { S.Fired = true; NewsAdd("Vous êtes licencié", "Le propriétaire a perdu confiance. Vous pouvez recommencer une carrière ou continuer en mode libre."); }
            ContratFinSaison(ok);
            ManagerFinSaison(ok, bilan); // P19
            foreach (var reg in REG)
            {
                var ts = TriJs.Trier(S.Teams.Valeurs().Where(t => t.Region == reg.Cle).ToList(), (a, b) => { double d = b.Pts.Ss - a.Pts.Ss; return d != 0 ? d : M.TeamOvr(b) - M.TeamOvr(a); });
                for (int i = 0; i < ts.Count; i++)
                {
                    var t = ts[i]; double tgt = 15 + 85 * reg.Str * (1 - (double)i / ts.Count);
                    t.Rep = RoundJs(Clamp(t.Rep * .75 + tgt * .25, 3, 99)); t.Pts = new Points();
                    if (t.Id != S.User) t.Budget = BudgetFor(t.Rep);
                }
            }
            BilanSaisonFin(B);
            S.Season++; S.Year++; S.Week = 0;
            foreach (var p in S.Players.Valeurs())
            {
                p.Age++;
                if (p.Age >= VIEUX)
                    for (int k = 0; k < Attr.Nombre; k++)
                    {
                        if (Attr.Groupes[k] == "m") p.A[k] = Clamp(p.A[k] - H.Rnd() * .5 * (p.Age - VIEUX + 1) * .45, 1, 20);
                        if ((k == Attr.Lec || k == Attr.Rot) && p.Age <= 28) p.A[k] = Clamp(p.A[k] + H.Rnd() * .4, 1, 20);
                    }
                p.Ss = new StatsSaison(); p.Fat = Clamp(p.Fat - 30, 0, 100); p.Mor = Clamp(p.Mor + (65 - p.Mor) * .5, 5, 100);
                bool ret = (p.Age >= 28 && H.Rnd() < .22 * (p.Age - 27)) || (Ovr(p) < 40 && p.Age > 22 && H.Rnd() < .35);
                if (ret)
                {
                    LegendeRetraite(p); // P21
                    if (p.Team == S.User) NewsAdd($"{p.Nom} prend sa retraite", $"À {p.Age} ans, {p.Nom} arrête la compétition pour se consacrer au stream.");
                    Release(p); S.Players.Retirer(p.Id); S.Know.Retirer(p.Id); continue;
                }
                if (p.Ct != null && p.Ct.End < S.Season)
                {
                    if (p.Team == S.User) { NewsAdd($"{p.Nom} quitte le club", $"Son contrat est arrivé à échéance. {p.Nom} est désormais agent libre."); Release(p); }
                    else if (H.Rnd() < .75 && Ovr(p) > 45) p.Ct = new ContratJoueur { Sal = Ask(p), End = S.Season + H.Ri(0, 1) };
                    else Release(p);
                }
                p.Pop = PopOf(p);
            }
            S.Watch = S.Watch.Where(id => S.Players.Contient(id)).ToList();
            VestiaireNettoyer();
            LegendesNouvelleSaison(); // P21 : Hall of Fame, maillots retirés, anciens devenus staff
            FormationFinSaison();
            foreach (var reg in REG) { int n = (int)RoundJs(reg.Teams * .9); for (int i = 0; i < n; i++) { var p = GenPlayer(reg.Cle, H.Rnd() * .75 + .1, H.Ri(15, 17)); p.Pop = PopOf(p); } }
            foreach (var t in S.Teams.Valeurs()) if (t.Id != S.User) FillAI(t);
            {
                var fa = TriJs.Trier(S.Players.Valeurs().Where(p => p.Team == null && !S.Watch.Contains(p.Id)).ToList(), (a, b) =>
                {
                    double d = (a.Age > 22 ? 1 : 0) - (b.Age > 22 ? 1 : 0); return d != 0 ? d : Ovr(b) - Ovr(a);
                });
                foreach (var p in fa.Skip(230)) { S.Players.Retirer(p.Id); S.Know.Retirer(p.Id); }
            }
            ClubNouvelleSaison(); // P20
            EnsureRoster(); M.FixStarters(u); S.Sb = new SaisonBilan(); S.Board.Obj = ObjFor(u); S.Board.C0 = S.Board.Conf;
            NewsAdd($"Saison {S.Season} : nouvel objectif", $"Le propriétaire attend : « {S.Board.Obj.Text} ». Le mercato d’intersaison est ouvert pendant deux semaines.");
        }

        /// <summary>fillAI : un club de l'ordinateur complète son trio (meilleur agent libre de sa région, ou un jeune créé).</summary>
        public void FillAI(Equipe t)
        {
            while (t.Roster.Count < 3)
            {
                var b = ParNote(S.Players.Valeurs().Where(x => x.Team == null && x.Region == t.Region), true).FirstOrDefault();
                if (b == null) { b = GenPlayer(t.Region, .35 + H.Rnd() * .3, H.Ri(17, 21)); b.Pop = PopOf(b); }
                Sign(b, t, Ask(b), S.Season + 1);
            }
        }

        /// <summary>ensureRoster : l'académie promeut des jeunes si le club n'a pas trois joueurs.</summary>
        public void EnsureRoster()
        {
            var u = U();
            while (u.Roster.Count < 3)
            {
                if (PromouvoirPourTrio()) continue; // P18 : un vrai jeune de l'académie
                var p = GenPlayer(u.Region, .3 + H.Rnd() * .25 + InstNiv("aca") * .04, H.Ri(16, 18)); p.Pop = PopOf(p);
                Sign(p, u, Math.Max(600, Ask(p)), S.Season + 1); S.Know[p.Id] = 100;
                NewsAdd($"L’académie promeut {p.Nom}", $"Il manquait des joueurs pour aligner un trio : {p.Nom} ({p.Age} ans) monte de l’académie avec un petit contrat.");
            }
            M.FixStarters(u);
        }

        /// <summary>advance : semaine suivante. Faux si un tournoi est en cours (il faut le finir d'abord).</summary>
        public bool Advance()
        {
            if (S.Event != null) return false;
            Weekly(); S.Week++;
            if (S.Week > 20) NewSeason();
            if (S.Fired && S.Chomage == null) Licencie();
            else if (!S.Fired) { if (S.Week == MI_SAISON) BilanProprio(); ContratAuto(); }
            var info = Wk(S.Week); if (info.Ev != null) StartEvent(info);
            PresseSemaine();
            LegendesSemaine(); // P21 : records en direct
            ManagerSemaine(); // P19
            ScenarioSemaine(); // P22
            Sauver();
            return true;
        }

        /// <summary>Ce que save() change dans S avant d'écrire : la graine du hasard.</summary>
        public void Sauver() { S.Seed = H.Graine; }

        /// <summary>startCareer : le joueur prend la tête du club tid.</summary>
        public void StartCareer(string tid, OptionsCarriere opts)
        {
            S.User = tid; S.Man = string.IsNullOrEmpty(opts.Man) ? "Manager" : opts.Man; var t = U();
            if (!string.IsNullOrEmpty(opts.Name))
            {
                t.Name = opts.Name;
                var court = new string((opts.Short ?? opts.Name).Where(ch => (ch >= 'A' && ch <= 'Z') || (ch >= 'a' && ch <= 'z') || (ch >= '0' && ch <= '9')).ToArray());
                court = (court.Length > 3 ? court.Substring(0, 3) : court).ToUpperInvariant();
                t.Short = court.Length > 0 ? court : "RLM";
            }
            t.Staff = new StaffClub();
            var c = GenStaff("coach", H.Ri(8, 10)); c.Team = t.Id; t.Staff.Coach = c.Id;
            var sc = GenStaff("scout", H.Ri(7, 9)); sc.Team = t.Id; sc.Reg = t.Region; t.Staff.Scouts = new List<string> { sc.Id };
            t.Tac = new Tactique { Tempo = 1, Press = 1, Boost = 1, Style = "mix", Demo = 1, Kick = "std" };
            foreach (var id in t.Roster) { S.Know[id] = 100; foreach (var o in t.Roster) if (o != id) Pl(id).Chem[o] = Clamp((Pl(id).Chem.TryGetValue(o, out var v) ? v : 40) - 5, 0, 100); }
            S.Budget = t.Budget;
            S.Board = new Conseil { Conf = Clamp(opts.Conf ?? 60, 15, 70), Obj = ObjFor(t) }; S.Board.C0 = S.Board.Conf;
            S.Contrat = opts.Contrat ?? new ContratManager { Dur = t.Rep < 30 ? 1 : 2, Sal = SalMgr(t.Rep), S = S.Season };
            S.Sb = new SaisonBilan(); CircuitCreer(); Academie();
            NewsAdd($"Bienvenue chez {t.Name}", $"{(S.Contrat != null ? $"Contrat signé : {S.Contrat.Dur} saison{(S.Contrat.Dur > 1 ? "s" : "")}, {Virgule(S.Contrat.Sal)} k€ par mois. " : "")}Le propriétaire vous confie l’équipe. Objectif de la saison : « {S.Board.Obj.Text} ». Le budget est de {Eur(S.Budget.Value)}. Le premier Open commence dans deux semaines : profitez de l’intersaison pour recruter et régler l’entraînement.");
            NewsAdd("Conseil de votre entraîneur", "Un trio gagne grâce à sa synergie. Les scrims la font monter, chaque changement de joueur la fait baisser. Vérifiez aussi la fatigue : un joueur épuisé perd en constance.");
            var guide = new JsonObjet(); guide["done"] = new JsonObjet(); S.Autres["guide"] = guide;
            var tuto = new JsonObjet(); tuto["e"] = JsonNoeud.De(0); tuto["fini"] = JsonNoeud.De(false); tuto["vus"] = new JsonObjet(); S.Autres["tuto"] = tuto;
            Sauver();
        }

        /* ---------- bilan de fin de saison (#238, js/carriere/bilan-saison.js) ---------- */
        JsonObjet BilanSaisonDebut(bool ok, (int d, bool plus, bool proche) bilan)
        {
            var u = U(); int s = S.Season;
            var rows = TriJs.Trier(S.Teams.Valeurs().Where(t => t.Region == u.Region).ToList(), (a, b) => { double d = b.Pts.Ss - a.Pts.Ss; return d != 0 ? d : b.Rep - a.Rep; });
            var h = S.Hist.Where(x => x.S == s).ToList();
            var best = h.Count > 0 ? TriJs.Trier(h.ToList(), (a, b) => a.Place - b.Place)[0] : null;
            var js = TriJs.Trier(u.Roster.Select(Pl).Where(p => p != null && p.Ss != null && p.Ss.Gp != 0).ToList(), (a, b) =>
            {
                double d = (b.Ss.G + b.Ss.As) - (a.Ss.G + a.Ss.As); return d != 0 ? d : b.Ss.Sv - a.Ss.Sv;
            }).Take(3);
            var fh = S.Fin.Hist.Where(x => x.S == s).ToList();
            var B = new JsonObjet();
            B["s"] = JsonNoeud.De(s); B["rang"] = JsonNoeud.De(rows.IndexOf(u) + 1); B["n"] = JsonNoeud.De(rows.Count); B["pts"] = JsonNoeud.De(u.Pts.Ss);
            B["obj"] = JsonNoeud.De(S.Board.Obj.Text); B["ok"] = JsonNoeud.De(ok); B["d"] = JsonNoeud.De(bilan.d); B["proche"] = JsonNoeud.De(bilan.proche); B["plus"] = JsonNoeud.De(bilan.plus);
            B["c0"] = JsonNoeud.De(RoundJs(S.Board.Conf));
            if (best != null) { var bo = new JsonObjet(); bo["s"] = JsonNoeud.De(best.S); bo["name"] = JsonNoeud.De(best.Name); bo["place"] = JsonNoeud.De(best.Place); B["best"] = bo; } else B["best"] = JsonNul.Valeur;
            B["nT"] = JsonNoeud.De(h.Count);
            var tr = new JsonTableau(); foreach (var t in S.Troph.Where(x => x.EndsWith("saison " + s, StringComparison.Ordinal))) tr.Add(JsonNoeud.De(t)); B["troph"] = tr;
            var jt = new JsonTableau();
            foreach (var p in js)
            {
                var j = new JsonObjet(); j["id"] = JsonNoeud.De(p.Id); j["n"] = JsonNoeud.De(p.Nom); j["g"] = JsonNoeud.De(p.Ss.G); j["as"] = JsonNoeud.De(p.Ss.As); j["sv"] = JsonNoeud.De(p.Ss.Sv);
                j["mvp"] = JsonNoeud.De(p.Ss.Mvp); j["gp"] = JsonNoeud.De(p.Ss.Gp); jt.Add(j);
            }
            B["js"] = jt;
            B["b0"] = JsonNoeud.De(fh.Count > 0 ? fh[0].B : RoundJs(S.Budget.Value)); B["rep0"] = JsonNoeud.De(u.Rep);
            var fin = new JsonObjet(); if (S.FinS != null) foreach (var k in S.FinS.Cles) fin[k] = JsonNoeud.De(S.FinS[k]); B["fin"] = fin;
            return B;
        }

        void BilanSaisonFin(JsonObjet B)
        {
            var u = U();
            B["c1"] = JsonNoeud.De(RoundJs(S.Board.Conf)); B["rep1"] = JsonNoeud.De(u.Rep); B["b1"] = JsonNoeud.De(RoundJs(S.Budget.Value)); B["vire"] = JsonNoeud.De(S.Fired);
            S.FinS = new Ordre<double>(); S.Autres["bilanS"] = B;
        }
    }
}
