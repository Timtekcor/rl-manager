using System;
using System.Collections.Generic;
using System.Linq;
using Kickdrive.Coeur.Moteur;
using static Kickdrive.Coeur.Commun.Outils;

namespace Kickdrive.Coeur.Carriere
{
    /* =====================================================================================================================
       P15 · Direct interactif (#421). Règles : docs/GDD.md § 4 bis.
       - L'élan (momentum) se lit dans les événements, sans tirage et sans rien changer au match : c'est un affichage,
         et le déclencheur des « moments clés ».
       - Les décisions du manager (temps mort, moment clé, consigne à un joueur, recadrage) changent pour un temps les attributs
         du jour (EnJeu.A) et les poids de rôle (EnJeu.Poids) des joueurs de VOTRE équipe seulement (côté 0). Sans décision,
         rien n'est touché : la manche tire exactement comme SimRest, l'ordinateur et la simulation ne bougent pas.
       - L'effet dépend du caractère (P11, Personnalites.De) : sang-froid, ego, professionnalisme, leadership.
       - Aucun tirage nouveau : les décisions sont déterministes, le hasard du match reste celui du moteur.
       ===================================================================================================================== */

    /// <summary>Élan du match, de −100 (tout pour l'adversaire) à +100 (tout pour votre équipe, côté 0).
    /// Chaque événement pousse la barre vers celui qu'il favorise ; l'élan retombe tout seul (demi-vie ≈ 21 s de jeu).</summary>
    public sealed class Elan
    {
        public const double TAU = 30, MAX = 100;
        public double V;
        double t;
        /// <summary>(temps de jeu, élan) après chaque événement, pour la courbe et la détection des bascules.</summary>
        public readonly List<(double T, double V)> Histo = new List<(double, double)>();

        /// <summary>Poussée d'un événement, du point de vue du côté 0 (positive = pour vous).</summary>
        public static double Poussee(Evenement e)
        {
            if (e == null || e.Side < 0) return 0;
            double s = e.Side == 0 ? 1 : -1;
            switch (e.Kind)
            {
                case "goal": return (e.Goal == 0 ? 1 : -1) * 40;
                case "save": return s * (e.Cadre ? 6 : 3) - s * (e.Sub == "bigsave" ? 7 : e.Cadre ? 3 : 0);
                case "demo": return s * 9;
                case "miss": return -s * 2;
                case "prog": return s * (e.Z >= 2 ? 5 : 2);
                case "lost": return s * (e.Ctr ? 7 : 3);
                case "kick": return s * 2;
                default: return 0;
            }
        }

        public void Ajouter(Evenement e)
        {
            double fin = e.T + e.Dur;
            V *= Math.Exp(-Math.Max(0, fin - t) / TAU);
            t = fin;
            V = Clamp(V + Poussee(e), -MAX, MAX);
            Histo.Add((fin, V));
        }

        /// <summary>Après un temps mort ou un moment clé : l'élan adverse est cassé (part gardée k).</summary>
        public void Casser(double k) { if (V < 0) V *= k; if (Histo.Count > 0) Histo[Histo.Count - 1] = (Histo[Histo.Count - 1].T, V); }

        /// <summary>Plus grand écart entre l'élan actuel et l'extrême opposé des fen dernières secondes de jeu.</summary>
        public double Bascule(double fen)
        {
            if (Histo.Count == 0) return 0;
            double lo = V, hi = V;
            for (int i = Histo.Count - 1; i >= 0 && Histo[i].T >= t - fen; i--) { lo = Math.Min(lo, Histo[i].V); hi = Math.Max(hi, Histo[i].V); }
            return V >= 0 ? V - lo : V - hi;
        }
    }

    /// <summary>Un effet en cours sur vos joueurs : multiplicateurs d'attributs (par joueur), jusqu'au temps de jeu Fin.</summary>
    public sealed class EffetDirect
    {
        public string Source;
        public double Fin;
        public Dictionary<string, double[]> Mult = new Dictionary<string, double[]>();
    }

    /// <summary>Une décision prise pendant la série (montrée dans le bilan, BilanSerie) : quand, à quel score, laquelle, et ce qu'il s'est passé ensuite.</summary>
    public sealed class DecisionDirect
    {
        /// <summary>tm = temps mort, mc = moment clé, rec = recadrage, cj = consigne à un joueur.</summary>
        public string Type, Choix, Pid, Nom, Detail;
        public int Manche, A, B;
        public double T, ElanAvant;
        /// <summary>Réaction du ou des joueurs : bien, moyen, mal.</summary>
        public string Reaction;
        /// <summary>Rempli à la fin de la manche : buts marqués et encaissés après la décision, manche gagnée.</summary>
        public int Pour, Contre;
        public bool Finie, Gagnee;

        /// <summary>Verdict pour le bilan (clé u.dx.v.*) : renverse, tenu, bascule, pas_suffi, rate.</summary>
        public string Verdict => !Finie ? "" : A < B ? (Gagnee ? "renverse" : "pas_suffi") : A == B ? (Gagnee ? "bascule" : "pas_suffi") : (Gagnee ? "tenu" : "rate");
    }

    /// <summary>Un moment clé : la manche se met en pause et demande une décision (2 ou 3 choix).</summary>
    public sealed class MomentCle
    {
        /// <summary>contre = l'élan bascule pour l'adversaire, pour = il bascule pour vous.</summary>
        public string Sens;
        public double T, Elan;
        public int A, B;
        /// <summary>Clés des choix : approche, replacer, laisser (contre) ; enfoncer, gerer, laisser (pour).</summary>
        public List<string> Choix = new List<string>();
        /// <summary>Joueur visé par « replacer » (le plus en difficulté), sinon null.</summary>
        public string Pid, Nom;
        /// <summary>Réglage proposé par « changer d'approche » : clé de tactique et valeur.</summary>
        public string TacK, TacV;
    }

    /// <summary>Ce que le manager peut faire pendant UNE manche (le « bord du terrain ») : élan, effets, consignes, moments clés.
    /// Branché sur une Manche, il ne lit que les événements qu'on lui donne (Apres) : il sert au direct et aux tests.</summary>
    public sealed class BordTerrain
    {
        public const double DUREE_TM = 90, DUREE_MC = 60, DUREE_REC = 60;
        /// <summary>Force des effets (part d'attribut gagnée pour une réaction de 1).</summary>
        public const double K_POUSSER = .13, K_CALMER = .10, K_PLAN = .065, K_MC = .06, K_LAISSER = .03, K_REC = .07, K_CONS = .05;
        /// <summary>Moment clé : l'élan dépasse SEUIL et a basculé d'au moins BASCULE en FENETRE secondes de jeu.</summary>
        public const double SEUIL = 55, BASCULE = 75, FENETRE = 40, T_MIN = 25;

        public readonly Manche G;
        public readonly Elan Elan = new Elan();
        public readonly List<EffetDirect> Effets = new List<EffetDirect>();
        /// <summary>Consigne de chaque joueur (att, def, demo), partagée avec la série.</summary>
        public readonly Dictionary<string, string> Consignes;
        public readonly Func<Joueur, Caractere> Car;
        public readonly List<Evenement> Evs = new List<Evenement>();
        public MomentCle Moment;
        public bool MomentVu, TempsMortPris;
        public readonly HashSet<string> Recadres = new HashSet<string>();
        /// <summary>Autorise un moment clé (la série en limite le nombre) ; null = jamais.</summary>
        public Func<bool> PeutMoment;
        readonly Dictionary<EnJeu, double[]> bases = new Dictionary<EnJeu, double[]>();

        public BordTerrain(Manche g, Dictionary<string, string> consignes = null, Func<Joueur, Caractere> car = null)
        {
            G = g; Consignes = consignes ?? new Dictionary<string, string>(); Car = car ?? Personnalites.De;
            if (Consignes.Count > 0) Recalculer();
        }

        IEnumerable<EnJeu> Nous => G.S[0].Pl;

        /// <summary>Après chaque pas du moteur : élan, fin des effets, joueurs entrés, moment clé.</summary>
        public void Apres(Evenement e)
        {
            if (e == null) return;
            Evs.Add(e);
            Elan.Ajouter(e);
            if (Effets.Count > 0 || Consignes.Count > 0 || bases.Count > 0)
            {
                int n = Effets.RemoveAll(x => x.Fin <= G.T);
                if (n > 0 || e.Chg != null || Effets.Count > 0) Recalculer();
            }
            if (Moment == null && !MomentVu && !G.Done && G.T >= T_MIN && PeutMoment != null)
            {
                double b = Elan.Bascule(FENETRE);
                if (Math.Abs(Elan.V) >= SEUIL && Math.Abs(b) >= BASCULE && PeutMoment()) Moment = Creer(Elan.V < 0 ? "contre" : "pour");
            }
        }

        MomentCle Creer(string sens)
        {
            var m = new MomentCle { Sens = sens, T = G.T, Elan = Elan.V, A = G.Sc[0], B = G.Sc[1] };
            if (sens == "contre")
            {
                var (k, v) = PlanPropose();
                m.TacK = k; m.TacV = v;
                if (k != null) m.Choix.Add("approche");
                var x = Nous.Where(y => !(Consignes.TryGetValue(y.P.Id, out var c) && c == "def")).OrderBy(y => y.St.Sc).ThenBy(y => y.P.Id, StringComparer.Ordinal).FirstOrDefault();
                if (x != null) { m.Pid = x.P.Id; m.Nom = x.P.Nom; m.Choix.Add("replacer"); }
            }
            else { m.Choix.Add("enfoncer"); m.Choix.Add("gerer"); }
            m.Choix.Add("laisser");
            return m;
        }

        /* ---------- réaction des joueurs selon leur caractère ---------- */

        /// <summary>Réaction d'un joueur à une consigne d'équipe (1 = normale, plus = mieux, négative = contre-productive).</summary>
        public double Reaction(Joueur p, string choix)
        {
            var c = Car(p); double cap = Capitaine();
            switch (choix)
            {
                case "calmer": case "gerer": return Clamp(1 + (10 - c.SangFroid) * .05 + cap, .5, 1.6);
                case "pousser": case "enfoncer": return c.SangFroid <= 5 ? -.4 : Clamp(1 + (c.Ego - 10) * .03 + (c.SangFroid - 10) * .02 + cap, .3, 1.5);
                case "plan": case "approche": return Clamp(1 + (c.Pro - 10) * .04 + cap, .4, 1.5);
                case "laisser": return c.SangFroid >= 12 ? 1 : c.SangFroid <= 7 ? -1 : 0;
                default: return 1;
            }
        }

        /// <summary>Un leader (leadership ≥ 15) sur le terrain relaie le message : +0,15 à chaque réaction.</summary>
        double Capitaine() => Nous.Any(x => Car(x.P).Leadership >= 15) ? .15 : 0;

        static readonly int[] ATTAQUE = { Attr.Tir, Attr.Dri, Attr.Vit, Attr.Aer, Attr.Pas, Attr.Fla };
        static readonly int[] DEFENSE = { Attr.Def, Attr.Rot, Attr.Lec, Attr.Sgf };

        static double[] Un() { var m = new double[Attr.Nombre]; for (int k = 0; k < m.Length; k++) m[k] = 1; return m; }

        /// <summary>Multiplicateurs d'un choix pour une réaction r.</summary>
        static double[] Profil(string choix, double k, double r)
        {
            var m = Un();
            switch (choix)
            {
                case "pousser": case "enfoncer":
                    foreach (var a in ATTAQUE) m[a] = 1 + k * r;
                    m[Attr.Def] = m[Attr.Rot] = 1 - k * .25 * Math.Abs(r);
                    break;
                case "calmer": case "gerer":
                    foreach (var a in DEFENSE) m[a] = 1 + k * r;
                    m[Attr.Tir] = 1 + k * .3 * r;
                    break;
                default:
                    for (int a = 0; a < Attr.Nombre; a++) m[a] = 1 + k * r;
                    break;
            }
            return m;
        }

        EffetDirect Equipe(string source, string choix, double k, double duree, out string reaction)
        {
            var ef = new EffetDirect { Source = source, Fin = G.T + duree };
            double s = 0; int n = 0;
            foreach (var x in Nous) { double r = Reaction(x.P, choix); s += r; n++; ef.Mult[x.P.Id] = Profil(choix, k, r); }
            reaction = Niveau(choix, n > 0 ? s / n : 0);
            Effets.Add(ef); Recalculer();
            return ef;
        }

        static string Niveau(string choix, double moy) => choix == "laisser"
            ? (moy >= .34 ? "bien" : moy >= -.34 ? "moyen" : "mal")
            : (moy >= .95 ? "bien" : moy >= .4 ? "moyen" : "mal");

        /// <summary>Réaction attendue de vos joueurs sur le terrain à un choix (bien, moyen, mal), à montrer avant de décider.</summary>
        public string Attendu(string choix)
        {
            double s = 0; int n = 0;
            foreach (var x in Nous) { s += Reaction(x.P, choix); n++; }
            return Niveau(choix, n > 0 ? s / n : 0);
        }

        /// <summary>Déclenche un moment clé tout de suite (captures d'écran, autopilote) ; false si la manche est finie ou un moment attend déjà.</summary>
        public bool ForcerMoment(string sens = "contre")
        {
            if (G.Done || Moment != null) return false;
            Moment = Creer(sens == "pour" ? "pour" : "contre");
            return true;
        }

        /* ---------- les décisions ---------- */

        public bool PeutTempsMort => !G.Done && !TempsMortPris && Moment == null;

        /// <summary>Temps mort : calmer, pousser ou plan (changer le plan de jeu). Rend la réaction (bien, moyen, mal) ou null si impossible.
        /// Le plan change aussi un réglage de la tactique de l'équipe (t), comme les consignes en direct.</summary>
        public string TempsMort(string choix, Tactique t, out string tacK, out string tacV)
        {
            tacK = tacV = null;
            if (!PeutTempsMort || (choix != "calmer" && choix != "pousser" && choix != "plan")) return null;
            TempsMortPris = true;
            if (choix == "plan") { (tacK, tacV) = PlanPropose(); if (tacK != null) FixerTac(t, tacK, tacV); }
            Equipe("tm", choix, choix == "pousser" ? K_POUSSER : choix == "calmer" ? K_CALMER : K_PLAN, DUREE_TM, out var rea);
            Elan.Casser(.3);
            return rea;
        }

        /// <summary>Réponse au moment clé en cours. Rend la réaction ; null si le choix n'est pas proposé.</summary>
        public string Repondre(string choix, Tactique t)
        {
            var m = Moment; if (m == null || !m.Choix.Contains(choix)) return null;
            Moment = null; MomentVu = true;
            string rea = "moyen";
            switch (choix)
            {
                case "approche":
                    FixerTac(t, m.TacK, m.TacV);
                    Equipe("mc", "approche", K_MC * .5, DUREE_MC, out rea); Elan.Casser(.5); break;
                case "replacer":
                    Consignes[m.Pid] = "def";
                    Equipe("mc", "calmer", K_MC * .5, DUREE_MC, out rea); Elan.Casser(.5); break;
                case "enfoncer": Equipe("mc", "enfoncer", K_MC, DUREE_MC * .75, out rea); break;
                case "gerer": Equipe("mc", "gerer", K_MC, DUREE_MC, out rea); break;
                default: Equipe("mc", "laisser", K_LAISSER, DUREE_MC * .75, out rea); break;
            }
            return rea;
        }

        /// <summary>Moment clé passé sans décision (simulation, « finir la manche ») : aucun effet.</summary>
        public void Ignorer() { if (Moment != null) { Moment = null; MomentVu = true; } }

        /// <summary>Recadrer un joueur en plein match (une fois par joueur et par manche). Sang-froid haut : il se reprend ;
        /// sang-froid bas (≤ 6) ou grosse tête qui le prend mal : il joue moins bien un moment et perd du moral.</summary>
        public string Recadrer(string pid)
        {
            var x = Nous.FirstOrDefault(y => y.P.Id == pid);
            if (x == null || G.Done || Recadres.Contains(pid) || Moment != null) return null;
            Recadres.Add(pid);
            var c = Car(x.P);
            double r; string rea;
            if (c.SangFroid <= 6) { r = -.75; rea = "mal"; }
            else if (c.Ego >= 15 && c.SangFroid <= 10) { r = -.45; rea = "mal"; }
            else if (c.SangFroid >= 12 || c.Pro >= 15) { r = 1; rea = "bien"; }
            else { r = .4; rea = "moyen"; }
            if (rea == "mal") x.P.Mor = Clamp(x.P.Mor - 3, 5, 100);
            var ef = new EffetDirect { Source = "rec", Fin = G.T + DUREE_REC };
            ef.Mult[pid] = Profil("tout", K_REC, r);
            Effets.Add(ef); Recalculer();
            return rea;
        }

        /// <summary>Consigne à un joueur (att = plus agressif, def = rester en défense, demo = chercher les démos, null = libre).
        /// Rend l'adhésion (bien, moyen, mal) : un joueur à fort ego n'aime pas qu'on le cantonne en défense.</summary>
        public string Consigne(string pid, string cons)
        {
            if (cons == null) Consignes.Remove(pid); else Consignes[pid] = cons;
            Recalculer();
            var x = Nous.FirstOrDefault(y => y.P.Id == pid);
            if (x == null || cons == null) return "bien";
            double a = Adhesion(x.P, cons, x.Role);
            return a >= .95 ? "bien" : a >= .6 ? "moyen" : "mal";
        }

        /// <summary>Adhésion à une consigne (0,3 à 1,3) : professionnalisme, ego, et rôle (un ailier qui reste en défense, ça se discute).</summary>
        public double Adhesion(Joueur p, string cons, string role)
        {
            var c = Car(p);
            double a = 1 + (c.Pro - 10) * .03;
            if (cons == "def") a -= Math.Max(0, c.Ego - 11) * .06 + (role == "FI" || role == "EL" ? .15 : 0) - (role == "AN" ? .15 : 0);
            if (cons == "att") a += (role == "FI" || role == "PM" ? .1 : 0) - (role == "AN" ? .2 : 0);
            if (cons == "demo") a += role == "EL" ? .2 : role == "AN" ? -.2 : 0;
            return Clamp(a, .3, 1.3);
        }

        /// <summary>Poids de rôle d'une consigne (progression, tir, duel, démo, arrêt) avant adhésion.</summary>
        public static readonly Dictionary<string, double[]> POIDS = new Dictionary<string, double[]>
        {
            ["att"] = new[] { 1.5, 1.6, .8, 1, .6 },
            ["def"] = new[] { .6, .5, 1.4, .8, 1.8 },
            ["demo"] = new[] { .8, .8, 1, 2.6, .8 },
        };

        static double[] Tweak(string cons, double a)
        {
            var m = Un();
            if (cons == "att") { m[Attr.Tir] = m[Attr.Dri] = 1 + K_CONS * a; m[Attr.Def] = m[Attr.Rot] = 1 - K_CONS * .6; }
            else if (cons == "def") { m[Attr.Def] = m[Attr.Rot] = m[Attr.Lec] = 1 + K_CONS * a; m[Attr.Tir] = 1 - K_CONS * .6; }
            else if (cons == "demo") { m[Attr.Dem] = 1 + K_CONS * 2 * a; m[Attr.Pas] = 1 - K_CONS * .4; }
            return m;
        }

        /// <summary>Remet les attributs et les poids de vos joueurs selon les effets et consignes en cours (à partir des attributs du jour).</summary>
        public void Recalculer()
        {
            foreach (var x in Nous)
            {
                string id = x.P.Id;
                double[] mult = null;
                Consignes.TryGetValue(id, out var cons);
                if (cons != null && POIDS.TryGetValue(cons, out var pw))
                {
                    double a = Adhesion(x.P, cons, x.Role);
                    x.Poids = pw.Select(v => 1 + (v - 1) * a).ToArray();
                    mult = Tweak(cons, a);
                }
                else x.Poids = null;
                foreach (var ef in Effets)
                    if (ef.Mult.TryGetValue(id, out var m)) { mult = mult ?? Un(); for (int k = 0; k < mult.Length; k++) mult[k] *= m[k]; }
                if (mult == null && !bases.ContainsKey(x)) continue;
                if (!bases.TryGetValue(x, out var b)) bases[x] = b = (double[])x.A.Clone();
                for (int k = 0; k < x.A.Length; k++) x.A[k] = mult == null ? b[k] : b[k] * mult[k];
                if (mult == null) bases.Remove(x);
            }
        }

        /// <summary>Le réglage de tactique qui répond le mieux à ce qui coûte le plus depuis le début de la manche (Pourquoi, P3).</summary>
        public (string k, string v) PlanPropose()
        {
            var t = G.S[0].Tac;
            foreach (var f in Pourquoi.Facteurs(G, Evs).OrderBy(f => f.D))
            {
                (string, string) p;
                switch (f.K)
                {
                    case "ctr": p = t.Press == 2 || t.Tempo == 2 ? (t.Press == 2 ? ("press", "1") : ("tempo", "1")) : ("press", "0"); break;
                    case "rot": p = t.Boost == 2 ? ("boost", "1") : ("tempo", "0"); break;
                    case "dem": p = ("demo", t.Demo < 2 ? "2" : "1"); break;
                    case "bst": p = ("boost", t.Boost == 0 ? "1" : "0"); break;
                    case "due": p = ("press", t.Press < 2 ? "2" : "1"); break;
                    case "fin": p = ("style", t.Style == "pass" ? "mix" : "pass"); break;
                    case "pos": p = ("tempo", t.Tempo == 0 ? "1" : "0"); break;
                    default: p = ("press", t.Press == 1 ? "2" : "1"); break;
                }
                if (Valeur(t, p.Item1) != p.Item2) return p;
            }
            return ("tempo", t.Tempo == 1 ? "0" : "1");
        }

        public static string Valeur(Tactique t, string k) =>
            k == "style" ? t.Style : k == "kick" ? t.Kick : (k == "tempo" ? t.Tempo : k == "press" ? t.Press : k == "boost" ? t.Boost : t.Demo).ToString();

        public static void FixerTac(Tactique t, string k, string v)
        {
            if (t == null || k == null) return;
            if (k == "style") t.Style = v;
            else if (k == "kick") t.Kick = v;
            else
            {
                int n = int.Parse(v, System.Globalization.CultureInfo.InvariantCulture);
                if (k == "tempo") t.Tempo = n; else if (k == "press") t.Press = n; else if (k == "boost") t.Boost = n; else t.Demo = n;
            }
        }
    }

    /// <summary>La série en direct, avec le bord du terrain (P15).</summary>
    public sealed partial class SerieDirecte
    {
        /// <summary>Au plus 2 moments clés par série, 1 par manche.</summary>
        public const int MOMENTS_MAX = 2;
        public BordTerrain Bord;
        public readonly Dictionary<string, string> Consignes = new Dictionary<string, string>();
        public readonly List<DecisionDirect> Decisions = new List<DecisionDirect>();
        public int MomentsVus;
        /// <summary>false : pas de moment clé (simulation de la série).</summary>
        public bool MomentsActifs = true;

        public MomentCle Moment => Bord?.Moment;
        public Elan ElanDirect => Bord?.Elan;

        void Brancher()
        {
            Bord = new BordTerrain(G, Consignes, Personnalites.De);
            Bord.PeutMoment = () => MomentsActifs && MomentsVus < MOMENTS_MAX;
        }

        void Noter(Evenement ev)
        {
            if (Bord == null || ev == null) return;
            bool avant = Bord.Moment != null;
            Bord.Apres(ev);
            if (!avant && Bord.Moment != null) MomentsVus++;
        }

        DecisionDirect Decision(string type, string choix, string rea)
        {
            var d = new DecisionDirect { Type = type, Choix = choix, Reaction = rea, Manche = Games.Count + 1, T = G.T, A = G.Sc[0], B = G.Sc[1], ElanAvant = Bord.Elan.V };
            Decisions.Add(d);
            return d;
        }

        /// <summary>Temps mort (un par manche) : calmer, pousser, plan.</summary>
        public DecisionDirect TempsMort(string choix)
        {
            if (G == null || Bord == null) return null;
            double el = Bord.Elan.V;
            var rea = Bord.TempsMort(choix, U.Tac, out var k, out var v);
            if (rea == null) return null;
            var d = Decision("tm", choix, rea); d.ElanAvant = el;
            if (k != null) d.Detail = k + ":" + v;
            return d;
        }

        public bool PeutTempsMort => G != null && Bord != null && Bord.PeutTempsMort;

        /// <summary>Réponse au moment clé en cours.</summary>
        public DecisionDirect Repondre(string choix)
        {
            var m = Moment; if (m == null) return null;
            double el = Bord.Elan.V;
            var rea = Bord.Repondre(choix, U.Tac);
            if (rea == null) return null;
            var d = Decision("mc", choix, rea); d.ElanAvant = el; d.A = m.A; d.B = m.B;
            if (choix == "approche") d.Detail = m.TacK + ":" + m.TacV;
            if (choix == "replacer") { d.Pid = m.Pid; d.Nom = m.Nom; }
            return d;
        }

        public DecisionDirect Recadrer(string pid)
        {
            if (G == null || Bord == null) return null;
            var rea = Bord.Recadrer(pid);
            if (rea == null) return null;
            var d = Decision("rec", null, rea); d.Pid = pid; d.Nom = C.Pl(pid)?.Nom;
            return d;
        }

        /// <summary>Consigne à un joueur (att, def, demo ; null = libre), gardée pour toute la série. Rend l'adhésion.</summary>
        public string Consigne(string pid, string cons)
        {
            string rea;
            if (Bord != null && G != null) rea = Bord.Consigne(pid, cons);
            else { if (cons == null) Consignes.Remove(pid); else Consignes[pid] = cons; rea = "bien"; }
            if (G != null && cons != null) { var d = Decision("cj", cons, rea); d.Pid = pid; d.Nom = C.Pl(pid)?.Nom; }
            return rea;
        }

        /// <summary>« Moments clés seulement » : joue sans s'arrêter jusqu'au prochain but, moment clé, prolongation ou fin de manche.
        /// Rend les événements passés (le dernier est celui à montrer).</summary>
        public List<Evenement> Sauter()
        {
            var l = new List<Evenement>();
            if (G == null) return l;
            if (Moment != null) return l;
            while (!G.Done)
            {
                var e = Pas(); if (e == null) break;
                l.Add(e);
                if (e.Kind == "goal" || e.Ot || Moment != null) break;
            }
            return l;
        }

        /// <summary>Fin de manche : bilan des décisions de la manche (buts après la décision, manche gagnée).</summary>
        void Clore(Manche g)
        {
            int n = Games.Count;
            foreach (var d in Decisions.Where(x => x.Manche == n && !x.Finie))
            {
                d.Finie = true; d.Gagnee = g.Sc[0] > g.Sc[1];
                d.Pour = g.Sc[0] - d.A; d.Contre = g.Sc[1] - d.B;
            }
        }
    }
}
