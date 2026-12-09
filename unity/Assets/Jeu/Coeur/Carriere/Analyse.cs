using System;
using System.Collections.Generic;
using System.Linq;
using Kickdrive.Coeur.Moteur;

namespace Kickdrive.Coeur.Carriere
{
    /// <summary>Carte de chaleur (P17) : temps passé dans chaque case du terrain, dans le sens de l'attaque de l'équipe
    /// (à droite = but adverse). 12 cases dans la longueur, 8 dans la largeur ; V en secondes de jeu.</summary>
    public sealed class CarteChaleur
    {
        public const int NX = 12, NY = 8;
        public readonly double[] V = new double[NX * NY];
        public double Total;

        /// <summary>Case d'une coordonnée du moteur (de -1 à 1, au-delà rabattu sur le bord).</summary>
        public static int Case(double v, int n) => Math.Max(0, Math.Min(n - 1, (int)Math.Floor((v + 1) / 2 * n)));

        public void Ajouter(double x, double y, double w)
        {
            if (w <= 0 || double.IsNaN(x) || double.IsNaN(y)) return;
            V[Case(y, NY) * NX + Case(x, NX)] += w; Total += w;
        }

        public void Fusionner(CarteChaleur o) { for (int i = 0; i < V.Length; i++) V[i] += o.V[i]; Total += o.Total; }

        /// <summary>Part du temps dans la case (cx, cy), de 0 à 1 ; la somme des parts vaut 1 (0 pour une carte vide).</summary>
        public double Part(int cx, int cy) => Total > 0 ? V[cy * NX + cx] / Total : 0;

        /// <summary>Part du temps dans un tiers du terrain : 0 = sa défense, 1 = le milieu, 2 = l'attaque.</summary>
        public double Tiers(int t)
        {
            if (Total <= 0) return 0;
            double s = 0; int a = t * NX / 3, b = (t + 1) * NX / 3;
            for (int cy = 0; cy < NY; cy++) for (int cx = a; cx < b; cx++) s += V[cy * NX + cx];
            return s / Total;
        }

        /// <summary>Plus grande part d'une case (pour l'échelle des couleurs).</summary>
        public double PartMax() { double m = 0; for (int i = 0; i < V.Length; i++) m = Math.Max(m, V[i]); return Total > 0 ? m / Total : 0; }
    }

    /// <summary>Ce qu'a fait un joueur pendant la manche ou la série (P17), lu dans les événements du moteur.</summary>
    public sealed class AnalyseJoueur
    {
        public string Pid, Nom, Role;
        public int Cote;
        public CarteChaleur Carte = new CarteChaleur();
        /// <summary>Secondes sur le terrain (hors démo), somme du boost × secondes, secondes à moins de 15 de boost
        /// (seuil où le moteur pénalise le porteur et le défenseur), secondes en dernier défenseur, secondes dans la moitié adverse.</summary>
        public double Temps, BoostS, ASec, DernierDef, Attaque;
        public int DuelsG, DuelsP, Tirs, Cadres, Buts, Demos;
        /// <summary>Somme des chances de but des tirs (probabilité calculée par le moteur au moment du tir).</summary>
        public double Xg;

        public double BoostMoy => Temps > 0 ? BoostS / Temps : 0;
        public double PartASec => Temps > 0 ? ASec / Temps : 0;
        public double PartDernier => Temps > 0 ? DernierDef / Temps : 0;
        public double PartAttaque => Temps > 0 ? Attaque / Temps : 0;
    }

    /// <summary>Ce qu'a fait une équipe (P17) : carte de chaleur des joueurs et du ballon, possession, tirs, duels, boost, couverture.</summary>
    public sealed class AnalyseEquipe
    {
        public CarteChaleur Carte = new CarteChaleur(), Balle = new CarteChaleur();
        public double Temps, Possession, Territoire, Xg;
        /// <summary>Secondes (somme sur les joueurs) : boost × s, à sec ; secondes où toute l'équipe est dans la moitié adverse.</summary>
        public double BoostS, TempsJoueurs, ASec, SansCouverture;
        public int Tirs, Cadres, Buts, Occasions, GrossesOcc, DuelsG, DuelsP, Demos;
        /// <summary>Possession minute par minute (secondes avec le ballon / secondes jouées), indice 5 = prolongation.</summary>
        public double[] PossMin = new double[6], DurMin = new double[6];

        public double BoostMoy => TempsJoueurs > 0 ? BoostS / TempsJoueurs : 0;
        public double PartASec => TempsJoueurs > 0 ? ASec / TempsJoueurs : 0;
        public double PartPossession => Temps > 0 ? Possession / Temps : 0;
        public double PartTerritoire => Temps > 0 ? Territoire / Temps : 0;
        public double PartSansCouverture => Temps > 0 ? SansCouverture / Temps : 0;
        public double PartDuels => DuelsG + DuelsP > 0 ? (double)DuelsG / (DuelsG + DuelsP) : .5;
    }

    /// <summary>Un enseignement en mots (P17) : la clé du constat (texte écrit par l'écran, clés u.an.l.*), s'il joue pour vous,
    /// son poids (plus il est grand, plus il a compté) et les nombres que le texte affiche.</summary>
    public sealed class Enseignement
    {
        public string K, Nom;
        public bool Bon;
        public double Poids;
        public Dictionary<string, double> N = new Dictionary<string, double>();
    }

    /// <summary>L'analyse d'une manche ou d'une série : votre équipe est le côté 0.</summary>
    public sealed class AnalyseMatch
    {
        public AnalyseEquipe[] Eq = { new AnalyseEquipe(), new AnalyseEquipe() };
        public List<AnalyseJoueur> Joueurs = new List<AnalyseJoueur>();
        public int Np = 3, Manches, Sa, Sb;
        public bool Gagne;
        public List<Enseignement> Lecons = new List<Enseignement>();
        public IEnumerable<AnalyseJoueur> De(int cote) => Joueurs.Where(j => j.Cote == cote);
    }

    /// <summary>
    /// Analyse d'après-match (P17, prolonge P3) : cartes de chaleur, boost, rotations, duels, tirs et occasions, 3 enseignements.
    /// Lecture seule des événements déjà produits par le moteur (positions de Placement, boost des voitures, acteurs des actions) :
    /// aucun tirage, rien n'est écrit dans la manche, le résultat ne peut pas changer.
    /// Les positions sont celles que le moteur donne après chaque action, tenues pendant la durée de l'action : c'est le placement
    /// tactique (rotation, soutien, couverture), pas une trajectoire continue.
    /// </summary>
    public static class Analyse
    {
        /// <summary>Boost sous lequel le moteur pénalise le porteur et le défenseur (Manche.Step : « Boost &lt; 15 »).</summary>
        public const double A_SEC = 15;

        public static AnalyseMatch DeManche(Manche g, List<Evenement> evs)
        {
            var a = new AnalyseMatch { Np = g.Np, Manches = 1, Sa = g.Sc[0], Sb = g.Sc[1], Gagne = g.Sc[0] > g.Sc[1] };
            Remplir(a, g, evs ?? new List<Evenement>());
            a.Lecons = Enseignements(a);
            return a;
        }

        /// <summary>La série entière : manches additionnées (temps, cartes, compteurs), joueurs réunis par identifiant.</summary>
        public static AnalyseMatch DeSerie(SerieJouee r)
        {
            var a = new AnalyseMatch { Manches = r.Manches.Count, Sa = r.Wa, Sb = r.Wb, Gagne = r.Gagne };
            foreach (var m in r.Manches) { a.Np = m.G.Np; Remplir(a, m.G, m.Evs ?? new List<Evenement>()); }
            a.Lecons = Enseignements(a);
            return a;
        }

        static AnalyseJoueur Joueur(AnalyseMatch a, Manche g, int cote, string nom)
        {
            var j = a.Joueurs.FirstOrDefault(x => x.Cote == cote && x.Nom == nom);
            if (j != null) return j;
            var e = g.S[cote].Pl.Concat(g.S[cote].Sortis).FirstOrDefault(x => x.P.Nom == nom);
            j = new AnalyseJoueur { Cote = cote, Nom = nom, Pid = e?.P.Id, Role = e?.Role };
            if (j.Pid != null) { var m = a.Joueurs.FirstOrDefault(x => x.Cote == cote && x.Pid == j.Pid); if (m != null) return m; }
            a.Joueurs.Add(j);
            return j;
        }

        static AnalyseJoueur De(AnalyseMatch a, Manche g, int cote, EnJeu x) => x == null ? null : Joueur(a, g, cote, x.P.Nom);

        static int CoteDe(Manche g, EnJeu x)
        {
            if (x == null) return -1;
            for (int i = 0; i < 2; i++) if (g.S[i].Pl.Contains(x) || g.S[i].Sortis.Contains(x)) return i;
            return -1;
        }

        static void Duel(AnalyseMatch a, Manche g, EnJeu gagnant, EnJeu perdant)
        {
            if (gagnant == null || perdant == null) return;
            int cg = CoteDe(g, gagnant), cp = CoteDe(g, perdant);
            if (cg < 0 || cp < 0 || cg == cp) return;
            De(a, g, cg, gagnant).DuelsG++; a.Eq[cg].DuelsG++;
            De(a, g, cp, perdant).DuelsP++; a.Eq[cp].DuelsP++;
        }

        static void Remplir(AnalyseMatch a, Manche g, List<Evenement> evs)
        {
            Evenement prec = null;
            foreach (var e in evs)
            {
                double w = e.Dur;
                int min = Math.Min(5, Math.Max(0, (int)(e.T / 60)));
                for (int i = 0; i < 2; i++)
                {
                    var q = a.Eq[i]; int si = i == 0 ? 1 : -1;
                    q.Temps += w; q.DurMin[min] += w;
                    if (e.Poss == i) { q.Possession += w; q.PossMin[min] += w; }
                    q.Balle.Ajouter(e.Ball.X * si, e.Ball.Y * si, w);
                    if (e.Ball.X * si > 0) q.Territoire += w;
                    if (e.Pos == null) continue;
                    // le dernier défenseur : la voiture la plus proche de son but ; sans couverture : toute l'équipe dans la moitié adverse
                    AnalyseJoueur dernier = null; double dx = 9; int presents = 0, devant = 0;
                    for (int k = i * 3; k < i * 3 + 3; k++)
                    {
                        var p = e.Pos[k];
                        if (p == null || p.Absent || !p.Vis || string.IsNullOrEmpty(p.Name)) continue;
                        var j = Joueur(a, g, i, p.Name);
                        double x = p.X * si, y = p.Y * si;
                        j.Carte.Ajouter(x, y, w); q.Carte.Ajouter(x, y, w);
                        j.Temps += w; j.BoostS += p.Boost * w; q.TempsJoueurs += w; q.BoostS += p.Boost * w;
                        if (p.Boost < A_SEC) { j.ASec += w; q.ASec += w; }
                        if (x > 0) { j.Attaque += w; devant++; }
                        presents++;
                        if (x < dx) { dx = x; dernier = j; }
                    }
                    if (dernier != null) dernier.DernierDef += w;
                    if (presents > 0 && devant == presents) q.SansCouverture += w;
                }
                // occasions : une possession qui arrive dans la zone de tir
                if (e.Z == 2 && (e.Poss == 0 || e.Poss == 1) && !(prec != null && prec.Z == 2 && prec.Poss == e.Poss)) a.Eq[e.Poss].Occasions++;
                switch (e.Kind)
                {
                    case "kick": Duel(a, g, e.Act, e.Opp); break;
                    case "prog": Duel(a, g, e.From, e.Ch); break;
                    case "lost": Duel(a, g, e.Act, e.From); break;
                    case "demo":
                        if (e.Side >= 0) { a.Eq[e.Side].Demos++; var d = De(a, g, e.Side, e.Act); if (d != null) d.Demos++; }
                        break;
                    case "goal":
                    case "save":
                        {
                            var sh = e.Kind == "goal" ? e.Act : e.Shooter; int c = e.Side;
                            if (sh == null || c < 0) break;
                            var q = a.Eq[c]; var j = De(a, g, c, sh);
                            bool but = e.Kind == "goal", cadre = but || e.Cadre;
                            q.Tirs++; j.Tirs++; q.Xg += e.Xg; j.Xg += e.Xg;
                            if (cadre) { q.Cadres++; j.Cadres++; }
                            if (but) { q.Buts++; j.Buts++; }
                            if (e.Xg >= .3) q.GrossesOcc++;
                            break;
                        }
                }
                prec = e;
            }
        }

        /* ---------- enseignements ---------- */

        /// <summary>Les 3 enseignements : après une défaite les 3 constats les plus défavorables, après une victoire les plus favorables,
        /// complétés par les plus marquants. Toujours 3 clés différentes.</summary>
        public static List<Enseignement> Enseignements(AnalyseMatch a)
        {
            var L = Constats(a);
            var tri = L.Where(f => a.Gagne ? f.Poids > 0 : f.Poids < 0).OrderBy(f => a.Gagne ? -f.Poids : f.Poids).ToList();
            foreach (var f in L.OrderByDescending(f => Math.Abs(f.Poids)))
                if (tri.Count < 3 && !tri.Contains(f)) tri.Add(f);
            return tri.Take(3).ToList();
        }

        static double Pc(double v) => Math.Round(v * 100);

        /// <summary>Tous les constats possibles, chacun avec son poids (positif = en votre faveur).</summary>
        public static List<Enseignement> Constats(AnalyseMatch a)
        {
            var L = new List<Enseignement>();
            var u = a.Eq[0]; var o = a.Eq[1];
            double nm = Math.Max(1, a.Manches);
            Enseignement Aj(string k, double p) { var f = new Enseignement { K = k, Poids = p, Bon = p >= 0 }; L.Add(f); return f; }

            // le tournant : la minute après laquelle votre possession a le plus changé (moyenne des manches)
            {
                int n = 0; while (n < 5 && u.DurMin[n] > 0) n++;
                int best = -1; double bd = 0, av = 0, ap = 0;
                for (int m = 1; m < n; m++)
                {
                    double t0 = 0, p0 = 0, t1 = 0, p1 = 0;
                    for (int k = 0; k < n; k++) { if (k < m) { t0 += u.DurMin[k]; p0 += u.PossMin[k]; } else { t1 += u.DurMin[k]; p1 += u.PossMin[k]; } }
                    if (t0 <= 0 || t1 <= 0) continue;
                    double d = p1 / t1 - p0 / t0;
                    if (Math.Abs(d) > Math.Abs(bd)) { bd = d; best = m; av = p0 / t0; ap = p1 / t1; }
                }
                var f = Aj("tournant", best < 0 ? 0 : bd * 5);
                f.N["m"] = Math.Max(1, best); f.N["a"] = Pc(av); f.N["b"] = Pc(ap);
            }

            // boost : temps à sec (sous le seuil où le moteur pénalise), votre joueur le plus souvent à sec
            {
                var f = Aj("boost", (o.PartASec - u.PartASec) * 6);
                f.N["a"] = Pc(u.PartASec); f.N["b"] = Pc(o.PartASec); f.N["ma"] = Math.Round(u.BoostMoy); f.N["mb"] = Math.Round(o.BoostMoy);
                var pire = f.Bon ? null : a.De(0).Where(j => j.Temps > 0).OrderByDescending(j => j.PartASec).FirstOrDefault();
                f.Nom = pire?.Nom; if (pire != null) f.N["pj"] = Pc(pire.PartASec);
            }

            if (a.Np >= 2)
            {
                // rotation : le moteur place l'ancre (rôle AN) en dernier défenseur ; un autre joueur bloqué derrière, c'est la rotation qui coince
                var dj = a.De(0).Where(j => j.Temps > 0).OrderByDescending(j => j.PartDernier).FirstOrDefault();
                if (dj != null && dj.Role == "AN")
                {
                    var f = Aj("ancre", dj.PartDernier < .45 ? -(.45 - dj.PartDernier) * 3 : .1);
                    f.Nom = dj.Nom; f.N["p"] = Pc(dj.PartDernier);
                }
                else if (dj != null)
                {
                    double att = 1.0 / a.Np, ex = dj.PartDernier - att;
                    var f = Aj("rotation", ex > .12 ? -(ex - .12) * 4 : (.12 - ex) * 1.5);
                    f.Nom = dj.Nom; f.N["p"] = Pc(dj.PartDernier);
                }
                // couverture : toute l'équipe devant le ballon, personne derrière
                // (le moteur garde presque toujours un joueur derrière : le constat ne compte que s'il arrive vraiment)
                var c = Aj("couverture", Math.Max(u.PartSansCouverture, o.PartSansCouverture) > .02 ? (o.PartSansCouverture - u.PartSansCouverture) * 8 : 0);
                c.N["a"] = Pc(u.PartSansCouverture); c.N["b"] = Pc(o.PartSansCouverture);
            }

            // duels : ballons gagnés au contact (engagements, dribbles, interceptions)
            {
                var f = Aj("duels", (u.PartDuels - .5) * 5);
                f.N["a"] = u.DuelsG; f.N["b"] = u.DuelsP; f.N["p"] = Pc(u.PartDuels);
            }

            // finition : buts marqués face aux chances de but des tirs
            {
                var f = Aj("finition", (u.Buts - u.Xg) * .45 / nm);
                f.N["a"] = u.Buts; f.N["x"] = Math.Round(u.Xg, 1); f.N["t"] = u.Tirs;
            }

            // occasions : arrivées dans la zone de tir et tirs
            {
                double s = u.Occasions + o.Occasions;
                var f = Aj("occasions", s > 0 ? (u.Occasions - o.Occasions) / s * 2.5 : 0);
                f.N["a"] = u.Occasions; f.N["b"] = o.Occasions; f.N["ta"] = u.Tirs; f.N["tb"] = o.Tirs;
            }

            // territoire : le ballon dans leur moitié
            {
                var f = Aj("territoire", (u.PartTerritoire - .5) * 4);
                f.N["a"] = Pc(u.PartTerritoire);
            }

            // le joueur adverse qui a fait mal, et le vôtre qui a porté l'équipe
            {
                var dang = a.De(1).OrderByDescending(j => j.Buts + j.Xg).FirstOrDefault();
                if (dang != null && dang.Tirs > 0)
                {
                    var f = Aj("danger", -(dang.Buts * .2 + dang.Xg * .15) / nm);
                    f.Nom = dang.Nom; f.N["g"] = dang.Buts; f.N["t"] = dang.Tirs;
                }
                var star = a.De(0).OrderByDescending(j => j.Buts + j.Xg).FirstOrDefault();
                if (star != null && star.Tirs > 0)
                {
                    var f = Aj("star", (star.Buts * .2 + star.Xg * .15) / nm);
                    f.Nom = star.Nom; f.N["g"] = star.Buts; f.N["t"] = star.Tirs;
                }
            }
            return L;
        }
    }
}
