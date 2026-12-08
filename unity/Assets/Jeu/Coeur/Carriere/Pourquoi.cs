using System;
using System.Collections.Generic;
using System.Linq;
using Kickdrive.Coeur.Moteur;

namespace Kickdrive.Coeur.Carriere
{
    /// <summary>Un facteur du résultat d'une manche : D en « buts à peu près », positif = en faveur de votre équipe (côté 0).
    /// N garde les nombres que le texte affiche ; le texte lui-même est écrit par l'écran (clés u.pq.*).</summary>
    public sealed class Facteur
    {
        public string K, Icone;
        public double D;
        public Dictionary<string, double> N = new Dictionary<string, double>();
    }

    /// <summary>Une raison montrée au joueur : le facteur, et s'il joue pour (Bon) ou contre votre équipe.</summary>
    public sealed class Raison { public Facteur F; public bool Bon; }

    /// <summary>« Pourquoi on a perdu (ou gagné) » (P3, pqFacteurs et pqRaisons de js/ecrans/pourquoi.js) : 3 raisons lisibles par manche.
    /// Lecture seule : on relit les événements et les compteurs de la manche, sans aucun tirage ni changement du match.</summary>
    public static class Pourquoi
    {
        public static List<Facteur> Facteurs(Manche g, List<Evenement> evs)
        {
            evs = evs ?? new List<Evenement>();
            var F = new List<Facteur>();
            Facteur Ajoute(string k, string i, double d) { var f = new Facteur { K = k, Icone = i, D = d }; F.Add(f); return f; }
            int But(int i, Func<Evenement, bool> f) => evs.Count(e => e.Kind == "goal" && e.Goal == i && f(e));

            // Rotation : buts marqués dans un trou de la rotation adverse
            int[] trou = { But(0, e => e.Sub == "open"), But(1, e => e.Sub == "open") };
            var rot = Ajoute("rot", "swap", trou[0] - trou[1]); rot.N["a"] = trou[0]; rot.N["b"] = trou[1];

            // Contre-attaques : nées d'une perte de balle quand l'équipe presse haut ou joue vite
            int[] ctr = { But(0, e => e.Ctr), But(1, e => e.Ctr) };
            var c = Ajoute("ctr", "arrow", ctr[0] - ctr[1]); c.N["a"] = ctr[0]; c.N["b"] = ctr[1];

            // Démos : nombre, et buts marqués pendant que l'adversaire est en infériorité (une démo dure 4 s de jeu)
            int[] sup = { 0, 0 }; double[] dem = { -99, -99 };
            foreach (var e in evs)
            {
                if (e.Kind == "demo") dem[e.Side] = e.T;
                if (e.Kind == "goal" && e.T - dem[e.Goal] <= 4) sup[e.Goal]++;
            }
            var d = Ajoute("dem", "target", (g.Dm[0] - g.Dm[1]) * .18 + sup[0] - sup[1]);
            d.N["da"] = g.Dm[0]; d.N["db"] = g.Dm[1]; d.N["a"] = sup[0]; d.N["b"] = sup[1]; d.N["np"] = g.Np;

            // Boost : réserve moyenne des voitures sur le terrain pendant la manche
            var bst = new double[2];
            for (int i = 0; i < 2; i++)
            {
                double s = 0; int n = 0;
                foreach (var e in evs)
                {
                    if (e.Pos == null) continue;
                    for (int k = i * 3; k < i * 3 + 3; k++) { var p = e.Pos[k]; if (p != null && p.Vis && !p.Absent) { s += p.Boost; n++; } }
                }
                bst[i] = n > 0 ? s / n : 0;
            }
            var b = Ajoute("bst", "bolt", (bst[0] - bst[1]) / 16); b.N["a"] = Math.Round(bst[0]); b.N["b"] = Math.Round(bst[1]);

            // Duels : ballons récupérés au contact
            int[] rec = { evs.Count(e => e.Kind == "lost" && e.Side == 0 && e.Act != null), evs.Count(e => e.Kind == "lost" && e.Side == 1 && e.Act != null) };
            var du = Ajoute("due", "squad", (rec[0] - rec[1]) / 6.0); du.N["a"] = rec[0]; du.N["b"] = rec[1];

            // Engagements : buts marqués juste après un engagement gagné
            int[] kw = { 0, 0 }, kb = { 0, 0 }; int last = -1, dep = 0;
            foreach (var e in evs)
            {
                if (e.Kind == "kick") { last = e.Side; if (e.Side >= 0) kw[e.Side]++; dep = 0; continue; }
                dep++;
                if (e.Kind == "goal" && last == e.Goal && dep <= 2) kb[e.Goal]++;
            }
            var en = Ajoute("eng", "play", (kw[0] - kw[1]) / 8.0 + kb[0] - kb[1]);
            en.N["ka"] = kw[0]; en.N["kb"] = kw[1]; en.N["a"] = kb[0]; en.N["b"] = kb[1];

            // Finition et arrêts : arrêts des deux défenses
            var arr = new int[2];
            for (int i = 0; i < 2; i++) arr[i] = g.S[i].Pl.Concat(g.S[i].Sortis).Sum(x => x.St.Sv);
            var fi = Ajoute("fin", "target", (arr[0] - arr[1]) * .35); fi.N["a"] = arr[0]; fi.N["b"] = arr[1];

            // Possession
            double pos = g.Pt[0] / Math.Max(1, g.Pt[0] + g.Pt[1]);
            var po = Ajoute("pos", "tac", (pos - .5) * 6); po.N["a"] = Math.Round(pos * 100); po.N["b"] = Math.Round((1 - pos) * 100);
            return F;
        }

        /// <summary>Après une défaite, les 3 facteurs les plus défavorables ; après une victoire, les 3 plus favorables.
        /// S'il en manque, on complète par les plus marquants (« Point positif » ou « À corriger »).</summary>
        public static List<Raison> Raisons(Manche g, List<Evenement> evs)
        {
            bool gagne = g.Sc[0] > g.Sc[1];
            var F = Facteurs(g, evs);
            // tri stable, comme Array.prototype.sort de JS
            var tri = F.Where(f => gagne ? f.D > 0 : f.D < 0).OrderBy(f => gagne ? -f.D : f.D).ToList();
            foreach (var f in F.OrderByDescending(f => Math.Abs(f.D)))
                if (tri.Count < 3 && !tri.Contains(f)) tri.Add(f);
            return tri.Take(3).Select(f => new Raison { F = f, Bon = f.D >= 0 }).ToList();
        }
    }
}
