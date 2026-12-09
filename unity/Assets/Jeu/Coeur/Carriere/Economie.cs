using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Kickdrive.Coeur.Commun;
using Kickdrive.Coeur.Moteur;
using static Kickdrive.Coeur.Commun.Outils;

namespace Kickdrive.Coeur.Carriere
{
    /// <summary>Une voiture de la concession (VEH).</summary>
    public sealed class Vehicule { public string N, T, D; public double Prix; public (int k, double v)[] B; }

    /// <summary>Économie (js/carriere/economie.js), zone « majeur » : gains, points, améliorations, voitures, sponsors, salaires, signatures.</summary>
    public sealed partial class Carriere
    {
        public static readonly Dictionary<string, double[]> PTS = new Dictionary<string, double[]>
        {
            ["duo"] = new double[] { 0, 0, 0, 0, 0 }, ["solo"] = new double[] { 0, 0, 0, 0, 0 }, ["open"] = new double[] { 30, 22, 16, 10, 4 },
            ["major"] = new double[] { 120, 90, 70, 45, 20 }, ["worlds"] = new double[] { 0, 0, 0, 0, 0 },
        };
        public static readonly Dictionary<string, double[]> PRIZE = new Dictionary<string, double[]>
        {
            ["duo"] = new double[] { 15000, 7000, 3500, 1500, 500 }, ["solo"] = new double[] { 10000, 5000, 2500, 1000, 500 }, ["open"] = new double[] { 25000, 12000, 6000, 3000, 1000 },
            ["major"] = new double[] { 150000, 75000, 35000, 18000, 8000 }, ["worlds"] = new double[] { 400000, 180000, 90000, 45000, 20000 },
        };
        /// <summary>UPG : +2 de note par palier, coût des 5 paliers.</summary>
        public const int UPG_NOTE = 2;
        public static readonly double[] UPG_COST = { 20000, 32000, 51000, 82000, 131000 };
        public static readonly Vehicule[] VEH =
        {
            new Vehicule { N = "Aster", T = "Polyvalente", D = "Équilibrée, nez plongeant : frappe et passes.", Prix = 10000, B = new[] { (Attr.Tir, 1.0), (Attr.Pas, 1.0) } },
            new Vehicule { N = "Bastion", T = "Costaude", D = "Haute et carrée : défense et démos.", Prix = 10000, B = new[] { (Attr.Def, 1.0), (Attr.Dem, 1.0) } },
            new Vehicule { N = "Dart", T = "Basse et vive", D = "Très basse et longue : vitesse et dribble.", Prix = 12000, B = new[] { (Attr.Vit, 1.0), (Attr.Dri, 1.0) } },
            new Vehicule { N = "Spectre", T = "Aérienne", D = "Roues avant à nu, gros aileron : jeu aérien et mécaniques.", Prix = 14000, B = new[] { (Attr.Aer, 1.0), (Attr.Fla, 1.0) } },
        };

        public static double VehBonus(Joueur p, int k)
        {
            if (p.Vh == null || p.Vh < 0 || p.Vh >= VEH.Length) return 0;
            foreach (var (kk, v) in VEH[p.Vh.Value].B) if (kk == k) return v;
            return 0;
        }

        public static double SPONS(double rep) => RoundJs((500 + rep * rep * .9) * .7);
        public static double FRAIS(double rep) => RoundJs(400 + rep * 22);
        public static double AIDE(double rep) => RoundJs(Math.Max(0, 900 - rep * 12));

        static double MeanA(Joueur p) => Avg(p.A);

        /// <summary>upgApply : +2 de note dans le rôle, tous les attributs sous 20 montent ensemble.</summary>
        public void UpgApply(Joueur p, string role)
        {
            int t = MoteurMatch.Ovr(p, role) + UPG_NOTE; double m = MeanA(p);
            while (MoteurMatch.Ovr(p, role) < t && p.A.Any(v => v < 20)) for (int k = 0; k < Attr.Nombre; k++) p.A[k] = Math.Min(20, p.A[k] + .05);
            p.Pot = Clamp(p.Pot + MeanA(p) - m, 1, 20);
        }

        public double UpgCost(Joueur p) => MoteurMatch.Ovr(p) >= 99 || p.A.All(v => v >= 20) ? 0 : UPG_COST[p.Upg ?? 0];
        public bool UpgAttente(Joueur p) => p.UpgS == S.Season;

        /// <summary>value(p) : valeur marchande.</summary>
        public static double Value(Joueur p)
        {
            int o = MoteurMatch.Ovr(p);
            double v = Math.Max(3000, MathsJs.Pow(Math.Max(o - 50, 1) / 10.0, 3) * 6000);
            if (p.Age <= 20) v *= 1.2 + Clamp(p.Pot * 5 - o, 0, 30) / 25; else if (p.Age >= 26) v *= .7;
            return RoundJs(v / 500) * 500;
        }

        /// <summary>ask(p) : salaire demandé par mois.</summary>
        public static double Ask(Joueur p) => RoundJs((Value(p) * 0.02 + 700) / 50) * 50;

        public static double BudgetFor(double rep) => RoundJs((rep * rep * 55 + 25000) / 1000) * 1000;

        /// <summary>sign(p, t, salaire, fin) : le joueur rejoint le club.</summary>
        public void Sign(Joueur p, Equipe t, double sal, int end)
        {
            if (p.Team != null && S.Teams.Essayer(p.Team, out var o)) { o.Roster.Remove(p.Id); o.Starters.Remove(p.Id); }
            p.Team = t.Id; p.Ct = new ContratJoueur { Sal = sal, End = end };
            if (!t.Roster.Contains(p.Id)) t.Roster.Add(p.Id);
            foreach (var oid in t.Roster.ToList())
                if (oid != p.Id)
                {
                    var q = Pl(oid);
                    if (!p.Chem.ContainsKey(oid)) { double c = t.Id == S.User ? 18 : H.Ri(15, 30); p.Chem[oid] = c; q.Chem[p.Id] = c; }
                }
            M.FixStarters(t);
        }

        /// <summary>release(p) : le joueur quitte son club.</summary>
        public void Release(Joueur p)
        {
            if (p.Team != null && S.Teams.Essayer(p.Team, out var t)) { t.Roster.RemoveAll(x => x == p.Id); t.Starters.RemoveAll(x => x == p.Id); M.FixStarters(t); }
            p.Team = null; p.Ct = null;
        }

        /// <summary>finLog : journal des finances (60 lignes) et cumul de la saison par catégorie.</summary>
        public void FinLog(string label, double amt)
        {
            S.Fin.Log.Insert(0, new LigneFinance { S = S.Season, W = S.Week, Label = label, Amt = amt });
            if (S.Fin.Log.Count > 60) S.Fin.Log.RemoveRange(60, S.Fin.Log.Count - 60);
            var F = S.FinS ?? (S.FinS = new Ordre<double>());
            string k = FinCat(label);
            F[k] = F.Ou(k, 0) + RoundJs(amt);
        }

        static readonly Regex NiveauN = new Regex(@"niveau \d");

        public static string FinCat(string l) =>
            l.StartsWith("Gains ", StringComparison.Ordinal) ? "Gains de tournoi" : l.StartsWith("Gain de match", StringComparison.Ordinal) ? "Gains de match"
            : l.StartsWith("Vente", StringComparison.Ordinal) ? "Ventes de joueurs" : l.StartsWith("Transfert", StringComparison.Ordinal) ? "Recrutement"
            : l.StartsWith("Indemnité", StringComparison.Ordinal) || l.StartsWith("Départ", StringComparison.Ordinal) ? "Indemnités"
            : l.StartsWith("Amélioration", StringComparison.Ordinal) ? "Améliorations"
            : l.StartsWith("Boutique", StringComparison.Ordinal) || l.StartsWith("Concession", StringComparison.Ordinal) ? "Boutique et concession"
            : NiveauN.IsMatch(l) ? "Installations (travaux)" : FinCatClub(l) ?? l;

        /// <summary>Catégories des lignes du club qui grandit (P20) ; null si la ligne n'en est pas.</summary>
        static string FinCatClub(string l) =>
            l.StartsWith("Prime sponsor", StringComparison.Ordinal) || l.StartsWith("Agence de partenariats", StringComparison.Ordinal) ? "Sponsors"
            : l.StartsWith("Créateur", StringComparison.Ordinal) ? "Créateurs de contenu"
            : l.StartsWith("Streams des joueurs", StringComparison.Ordinal) ? "Streams des joueurs"
            : l.StartsWith("Collection du club", StringComparison.Ordinal) ? "Produits dérivés"
            : l.StartsWith("Journée des fans", StringComparison.Ordinal) ? "Journée des fans"
            : l.StartsWith("Entretien de la maison", StringComparison.Ordinal) ? "Entretien des installations" : null;

        /* ---------- argent du club (#268) ---------- */
        public const double SKEUR = 50000;
        public static double MGAIN(bool won, int gw) => (won ? 900 : 400) + gw * 150; // 9 déc. : payé aussi en simulant (#445), donc divisé par 3 ; puis ×0,75 avec les revenus des lots A–D (sponsors P20, mercato P13) pour rester dans les bornes

        public bool Payer(double c, string label) { if (S.Budget < c) return false; S.Budget -= c; FinLog(label, -c); return true; }
        public void Debiter(double c, string label) { S.Budget -= c; FinLog(label, -c); }
        public void Crediter(double c, string label) { S.Budget += c; FinLog(label, c); }

        public bool AcheterVehicule(Joueur p, int i)
        {
            var c = VEH[i];
            if (!Payer(c.Prix, $"Concession : {c.N} pour {p.Nom}")) return false;
            (p.Vg ?? (p.Vg = new List<int>())).Add(i); p.Vh = i;
            return true;
        }

        public bool AcheterAmelioration(Joueur p, string role)
        {
            if (!Payer(UpgCost(p), $"Amélioration de {p.Nom}")) return false;
            UpgApply(p, role); p.Upg = (p.Upg ?? 0) + 1; p.UpgS = S.Season;
            return true;
        }

        public void PayerTransfert(Joueur p, double fee)
        {
            Debiter(fee, $"Transfert de {p.Nom}");
            var o = Team(p.Team); o.Budget += fee; Release(p); FillAI(o);
        }

        public static readonly int[] CLAUSE_IND = { 0, 3, 6 }, CLAUSE_PART = { 0, 5, 10 };
        public static int CtInd(Joueur p) => p.Ct?.Ind ?? 3;
        public static int CtPart(Joueur p) => p.Ct?.Part ?? 0;
        public static double ClauseAttrait(int ind, int part) => (ind - 3) * .06 + part * .05;
        public static double CoutLiberation(Joueur p) => p.Ct.Sal * CtInd(p);

        /// <summary>primesGains : part des gains de tournoi versée aux joueurs qui ont la clause.</summary>
        public double PrimesGains(double pr)
        {
            var u = U();
            double pc = 0; foreach (var id in u.Roster) pc += CtPart(Pl(id));
            if (pc == 0 || pr == 0) return 0;
            double c = RoundJs(pr * pc / 100);
            Debiter(c, "Primes de gains des joueurs");
            foreach (var id in u.Roster) { var p = Pl(id); if (CtPart(p) != 0) p.Mor = Clamp(p.Mor + 2, 5, 100); }
            return c;
        }

        public void LibererJoueur(Joueur p) { Debiter(CoutLiberation(p), $"Indemnité {p.Nom}"); Release(p); }
        public void LicencierStaff(Staff s) => Debiter(s.Sal, $"Départ de {s.Name}");
        /// <summary>Vente directe (le journal du mercato et la presse la voient une fois). Les offres reçues passent par RepondreOffre.</summary>
        public void VendreJoueur(Joueur p, Equipe b, double fee)
        {
            Crediter(fee, $"Vente de {p.Nom}"); b.Budget -= fee; Sign(p, b, Ask(p), S.Season + 2);
            Enregistrer(p, S.User, b.Id, "vente", fee, p.Ct.Sal, 3, false, true, null);
        }
        public double GainSerie(bool won, int gw, Equipe o) { double gp = MGAIN(won, gw); Crediter(gp, $"Gain de match contre {o.Name}"); return gp; }
    }
}
