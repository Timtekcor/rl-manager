using System;
using System.Collections.Generic;
using System.Linq;
using Kickdrive.Coeur.Commun;
using Kickdrive.Coeur.Moteur;
using static Kickdrive.Coeur.Commun.Outils;

namespace Kickdrive.Coeur.Carriere
{
    /// <summary>État de l'objectif pour le bureau (objEtat).</summary>
    public sealed class EtatObjectif { public bool Ok, Risque, Fin; public int N; public string Fait, Ench, Txt; }

    /// <summary>Le club et le manager (js/carriere/club.js) : objectifs du propriétaire, contrat du manager, licenciement.</summary>
    public sealed partial class Carriere
    {
        static readonly (string code, string txt)[] OBJ =
        {
            ("manches", ""), ("open8", ""), ("opensf", ""), ("major", "Se qualifier pour un Major"), ("worlds", "Se qualifier pour le Mondial"),
            ("majsf", "Atteindre le dernier carré d’un Major"), ("win", "Gagner un Major ou le Mondial"),
        };
        public const int OBJ_OK = 15, OBJ_PROCHE = -10, OBJ_RATE = -25;
        static int ObjR(string reg) { var r = Reg(reg); return r != null && r.Teams >= 16 ? 4 : 3; }
        static string ObjOpenTxt(int w, int R)
        {
            int tour = R - w;
            return tour <= 0 ? "Gagner un Open" : tour == 1 ? "Atteindre la finale d’un Open" : tour == 2 ? "Atteindre une demi-finale d’Open" : "Atteindre les quarts de finale d’un Open";
        }

        /// <summary>objFor(t) : objectif de saison selon le rang réel du club dans sa région.</summary>
        public Objectif ObjFor(Equipe t)
        {
            t = t ?? U();
            string reg = t.Region; int R = ObjR(reg), Q = Quota(reg); if (Q == 0) Q = 1;
            var ts = TriJs.Trier(S.Teams.Valeurs().Where(x => x.Region == reg).ToList(), (a, b) => M.TeamOvr(b) - M.TeamOvr(a));
            int rk = ts.IndexOf(t) + 1, N = ts.Count;
            int i = rk == 1 && Reg(reg).Str >= .97 ? 5 : rk <= Math.Max(1, (int)Math.Floor(Q * .6)) ? 4 : rk <= Q ? 3 : rk <= Q + 1 ? 2 : rk <= (int)Math.Floor(Math.Min(N, R == 4 ? 16 : 8) * .7) ? 1 : 0;
            if (i == 2 && R == 3) i = 1;
            return ObjDe(i, R, (int)Clamp(N - rk, 1, 4));
        }

        static Objectif ObjDe(int i, int R, int n = 1)
        {
            var (code, txt) = OBJ[i]; if (n == 0) n = 1;
            return new Objectif
            {
                Code = code, I = i, N = n,
                Text = code == "manches" ? $"Gagner au moins {n} manche{(n > 1 ? "s" : "")} en tournoi" : code == "open8" ? ObjOpenTxt(1, R) : code == "opensf" ? ObjOpenTxt(2, R) : txt,
            };
        }

        /// <summary>objWins : séries gagnées dans un Open d'après la place (−1 sans Open).</summary>
        static int ObjWins(int place, int R) => place >= 99 ? -1 : R - Log2Sup(place);
        static int Log2Sup(int n) { int k = 0; while ((1 << k) < n) k++; return k; }

        public const int MI_SAISON = 10, CONF_RENOUV = 30;
        public static double SalMgr(double rep) => RoundJs((1.6 + rep * .05) * 10) / 10;

        public bool ObjAtteint(Objectif o = null, SaisonBilan sb = null)
        {
            o = o ?? S.Board.Obj; sb = sb ?? S.Sb;
            int R = ObjR(U().Region), w = ObjWins(sb.Open, R);
            switch (o.Code)
            {
                case "manches": return (sb.Gw ?? 0) >= (o.N == 0 ? 1 : o.N) || w >= 1;
                case "open8": return w >= 1;
                case "opensf": return w >= 2;
                case "major": return sb.Maj;
                case "worlds": return sb.Wq;
                case "majsf": return (sb.MajP ?? 99) <= 4 || sb.Wwin;
                default: return sb.Mwin || sb.Wwin;
            }
        }

        static int ObjIdx(Objectif o) => o.I;

        /// <summary>objBilan : +15 si atteint (+22 si dépassé de deux crans), −10 si le cran du dessous est atteint, sinon −25.</summary>
        public (int d, bool plus, bool proche) ObjBilan(Objectif o, SaisonBilan sb)
        {
            int i = ObjIdx(o), R = ObjR(U().Region);
            bool At(int k) => ObjAtteint(ObjDe(k, R), sb);
            if (At(i)) { bool plus = i + 2 < OBJ.Length && At(i + 2); return (plus ? OBJ_OK + 7 : OBJ_OK, plus, false); }
            bool proche = i > 0 ? At(i - 1) : (sb.Gw ?? 0) >= (int)Math.Ceiling((o.N == 0 ? 1 : o.N) / 2.0);
            return (proche ? OBJ_PROCHE : OBJ_RATE, false, proche);
        }

        public int ObjChances()
        {
            string c = S.Board.Obj.Code;
            var typ = c == "manches" ? new[] { "open", "duo", "solo" } : c == "open8" || c == "opensf" ? new[] { "open" } : c == "major" || c == "majsf" ? new[] { "major" } : c == "worlds" ? new[] { "worlds" } : new[] { "major", "worlds" };
            int n = 0;
            for (int w = S.Event != null ? S.Week : S.Week + 1; w < CAL.Length; w++) if (typ.Contains(Wk(w).Ev)) n++;
            return n;
        }

        public EtatObjectif ObjEtat()
        {
            var o = S.Board.Obj; var sb = S.Sb; bool ok = ObjAtteint(o, sb); int n = ObjChances(); double c = S.Board.Conf;
            int gw = sb.Gw ?? 0;
            string fait = o.Code == "manches" ? $"{gw} manche{(gw > 1 ? "s" : "")} gagnée{(gw > 1 ? "s" : "")} sur {(o.N == 0 ? 1 : o.N)}"
                : o.Code == "open8" || o.Code == "opensf" ? (sb.Open < 99 ? $"Meilleur Open : {PlTxt(sb.Open).ToLowerInvariant()}" : "Aucun Open terminé")
                : o.Code == "major" ? (sb.Maj ? "Qualifié pour un Major" : "Pas encore de Major")
                : o.Code == "majsf" ? (sb.MajP != null ? $"Meilleur Major : {PlTxt(sb.MajP.Value).ToLowerInvariant()}" : "Pas encore de Major")
                : o.Code == "worlds" ? (sb.Wq ? "Qualifié pour le Mondial" : "Pas encore qualifié")
                : (sb.Mwin || sb.Wwin ? "Titre majeur remporté" : "Pas encore de titre majeur");
            string ench = o.Code == "manches" ? "tournoi" : o.Code == "open8" || o.Code == "opensf" ? "Open" : o.Code == "major" || o.Code == "majsf" ? "Major" : o.Code == "worlds" ? "Mondial" : "grand rendez-vous";
            double pire = c + OBJ_RATE; bool fin = ContratFin() == S.Season, lic = pire < 15, risque = !ok && (lic || (fin && pire < CONF_RENOUV));
            return new EtatObjectif
            {
                Ok = ok, N = n, Fait = fait, Ench = ench, Risque = risque, Fin = fin && !lic,
                Txt = ok ? "objectif atteint" : n > 0 ? $"encore {n} {ench}{(n > 1 && (ench == "Open" || ench == "Major" || ench == "tournoi") ? "s" : "")} pour y arriver" : "plus aucune chance cette saison",
            };
        }

        /// <summary>objVerifier : l'objectif vient d'être atteint (confiance +6, une fois).</summary>
        public void ObjVerifier()
        {
            if (S.Sb == null || S.Sb.ObjOk == true || !ObjAtteint()) return;
            S.Sb.ObjOk = true; S.Board.Conf = Clamp(S.Board.Conf + 6, 0, 100);
            NewsAdd("Objectif de saison atteint !", $"Le propriétaire vous félicite : « {S.Board.Obj.Text} » est rempli. Sa confiance monte, et un bonus vous attend en fin de saison.");
        }

        /// <summary>bilanProprio : bilan de mi-saison du propriétaire.</summary>
        public void BilanProprio()
        {
            var e = ObjEtat(); double c = RoundJs(S.Board.Conf); var u = U(); double tr = c - RoundJs(S.Board.C0 ?? c);
            string cs = NombreJs(c);
            string tend = tr > 0 ? $" Elle a gagné {NombreJs(tr)} points depuis le début de saison." : tr < 0 ? $" Elle a perdu {NombreJs(-tr)} points depuis le début de saison." : "";
            string alerte = e.Risque ? $" Attention : si l’objectif est manqué, {(e.Fin ? "votre contrat ne sera pas renouvelé" : "vous serez licencié")}." : "";
            if (c >= 60 && !e.Risque) NewsAdd("Bilan de mi-saison : le propriétaire est satisfait", $"Confiance : {cs} %.{tend} {(e.Ok ? "L’objectif est déjà atteint, continuez sur cette lancée." : $"Objectif « {S.Board.Obj.Text} » : {e.Txt}.")}");
            else if (c >= 35 || e.Ok) NewsAdd("Bilan de mi-saison : le propriétaire attend mieux", $"Confiance : {cs} %.{tend} {(e.Ok ? "L’objectif est atteint, mais les résultats doivent suivre." : $"Il compte sur vous pour « {S.Board.Obj.Text} » : {e.Txt}.")}{alerte}");
            else NewsAdd("Ultimatum du propriétaire", $"Confiance : {cs} %.{tend} Si « {S.Board.Obj.Text} » n’est pas atteint d’ici la fin de saison, vous serez remplacé à la tête de {u.Name}. {(e.N > 0 ? $"Il vous reste {e.Txt.Replace("encore ", "").Replace(" pour y arriver", "")}." : "")}");
        }

        public int? ContratFin() { var C = S.Contrat; return C != null ? C.S + C.Dur - 1 : (int?)null; }

        static string Virgule(double v) => NombreJs(v).Replace('.', ',');

        void ContratFinSaison(bool ok)
        {
            var C = S.Contrat; var u = U();
            if (C == null) { S.Contrat = new ContratManager { Dur = 2, Sal = SalMgr(u.Rep), S = S.Season + 1 }; return; }
            if (S.Fired || S.Season < ContratFin() || C.Attente == true) return;
            double c = S.Board.Conf;
            if (c < CONF_RENOUV) { S.Fired = true; S.FinContrat = "true"; return; }
            int dur = c >= 75 ? 3 : 2;
            double sal = RoundJs(Math.Max(C.Sal, SalMgr(u.Rep)) * (1 + (c - 50) / 250 + (ok ? .08 : 0)) * 10) / 10;
            C.Attente = true;
            NewsAdd("Le propriétaire veut prolonger votre contrat", $"Votre contrat avec {u.Name} se termine. Le propriétaire propose {dur} saisons de plus à {Virgule(sal)} k€ par mois. Sans réponse d’ici trois semaines, l’offre est acceptée.",
                new ActionMessage { Type = "mgrCtr", Dur = dur, Sal = sal });
        }

        /// <summary>contratRepondre : réponse du joueur à la prolongation proposée.</summary>
        public void ContratRepondre(string id, bool oui)
        {
            var m = S.Inbox.FirstOrDefault(x => x.Id == id);
            if (m == null || m.Act == null || m.Act.Type != "mgrCtr" || m.Act.Done == true) return;
            m.Act.Done = true; m.Read = true; var C = S.Contrat; if (C != null) C.Attente = null;
            if (oui) { S.Contrat = new ContratManager { Dur = m.Act.Dur, Sal = m.Act.Sal, S = S.Season }; S.Board.Conf = Clamp(S.Board.Conf + 3, 0, 100); }
            else { S.Fired = true; S.FinContrat = "refus"; Licencie(); }
        }

        void ContratAuto()
        {
            if (S.Week < 3) return;
            var m = S.Inbox.FirstOrDefault(x => x.Act != null && x.Act.Type == "mgrCtr" && x.Act.Done != true);
            if (m == null) return;
            m.Act.Done = true; var C = S.Contrat; if (C != null) C.Attente = null;
            S.Contrat = new ContratManager { Dur = m.Act.Dur, Sal = m.Act.Sal, S = S.Season };
            NewsAdd("Contrat prolongé", $"Sans réponse de votre part, la prolongation a été signée : {m.Act.Dur} saisons à {Virgule(m.Act.Sal)} k€ par mois, jusqu’à la fin de la saison {ContratFin()}.");
        }

        /* ---------- licenciement (#74) ---------- */
        public void Licencie()
        {
            var u = U(); string fc = S.FinContrat; S.FinContrat = null;
            var autres = S.Teams.Valeurs().Where(t => t.Id != S.User).ToList();
            var pool = fc == "refus"
                ? TriJs.Trier(autres, (a, b) => Math.Abs(a.Rep - u.Rep - 6) - Math.Abs(b.Rep - u.Rep - 6))
                : TriJs.Trier(autres, (a, b) =>
                {
                    double o = (a.Rep > u.Rep ? 1 : 0) - (b.Rep > u.Rep ? 1 : 0);
                    if (o != 0) return o;
                    o = (a.Region != u.Region ? 1 : 0) - (b.Region != u.Region ? 1 : 0);
                    if (o != 0) return o;
                    return a.Rep > u.Rep ? a.Rep - b.Rep : b.Rep - a.Rep;
                });
            var offers = new List<string>();
            foreach (var t in pool) { if (offers.Count >= 3) break; if (H.Rnd() < (fc == "refus" ? .85 : .7)) offers.Add(t.Id); }
            S.Chomage = new Chomage { From = S.User, Offers = offers, Raison = fc }; S.Fired = true;
            var m = S.Inbox.FirstOrDefault(x => x.Title == "Vous êtes licencié");
            string debut = fc == "refus" ? $"Vous avez refusé la prolongation : vous quittez {u.Name}." : fc != null ? $"Votre contrat avec {u.Name} est arrivé à son terme et le propriétaire ne le renouvelle pas." : $"Le propriétaire de {u.Name} a perdu confiance.";
            string suite = offers.Count > 0 ? $"{offers.Count} club{(offers.Count > 1 ? "s vous proposent" : " vous propose")} un poste : choisissez votre prochain défi ou terminez votre carrière." : "Aucun club ne vous propose de poste pour l’instant : votre carrière s’arrête ici.";
            string txt = debut + " " + suite;
            if (m != null && fc == null) m.Body = txt;
            else NewsAdd(fc == "refus" ? "Vous quittez le club" : fc != null ? "Contrat non renouvelé" : "Vous êtes licencié", txt);
        }

        /// <summary>prendrePoste : le manager licencié accepte l'offre d'un autre club.</summary>
        public void PrendrePoste(string tid)
        {
            var old = U(); var t = S.Teams.Ou(tid);
            if (S.Chomage == null || !S.Chomage.Offers.Contains(tid) || t == null) return;
            t.Staff = old.Staff; old.Staff = null;
            foreach (var id in new[] { t.Staff.Coach, t.Staff.Assistant, t.Staff.Analyst, t.Staff.Psy }.Concat(t.Staff.Scouts))
                if (id != null && S.Staff.Contient(id)) S.Staff[id].Team = t.Id;
            t.Tac = t.Tac ?? new Tactique { Tempo = 1, Press = 1, Boost = 1, Style = "mix", Demo = 1, Kick = "std" };
            S.User = tid; S.Budget = t.Budget; S.Board = new Conseil { Conf = 55, C0 = 55, Obj = ObjFor(t) }; S.Chomage = null; S.Fired = false;
            S.Sb = new SaisonBilan(); S.Contrat = new ContratManager { Dur = 2, Sal = SalMgr(t.Rep), S = S.Season };
            foreach (var id in t.Roster) S.Know[id] = 100;
            M.FixStarters(t); FillAI(old);
            NewsAdd($"Bienvenue chez {t.Name}", $"Nouveau départ ! Le propriétaire vous confie l’équipe. Objectif de la saison : « {S.Board.Obj.Text} ». Le budget est de {Eur(S.Budget.Value)}. Contrat de 2 saisons à {Keur(S.Contrat.Sal * 1000)} par mois. Votre staff vous a suivi.");
            ManagerNouveauClub(old, t); // P19
        }

        public void FinCarriere() { if (S.Chomage == null) return; S.Chomage.Fin = true; }

        /// <summary>keur(n) : « 4,6 k€ », « 1,2 M€ ».</summary>
        public static string Keur(double n)
        {
            string Un(double v) => Math.Round((decimal)v, 1, MidpointRounding.AwayFromZero).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');
            return Math.Abs(n) >= 1e6 ? Un(n / 1e6) + " M€" : Math.Abs(n) >= 1e3 ? Un(n / 1e3) + " k€" : NombreJs(RoundJs(n)) + " €";
        }
    }
}
