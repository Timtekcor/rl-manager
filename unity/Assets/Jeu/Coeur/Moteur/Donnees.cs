using System.Collections.Generic;

namespace Kickdrive.Coeur.Moteur
{
    /// <summary>Les 18 attributs d'un joueur, dans l'ordre de ATTR (js/moteur/joueurs.js) : cet ordre compte pour les calculs.</summary>
    public static class Attr
    {
        public const int Aer = 0, Dri = 1, Tir = 2, Kic = 3, Vit = 4, Fla = 5, Rot = 6, Bst = 7, Lec = 8, Pas = 9, Def = 10, Dem = 11,
            Sgf = 12, Com = 13, Ada = 14, Cst = 15, Pro = 16, End = 17, Nombre = 18;

        /// <summary>Clés de la version navigateur (sauvegardes, références).</summary>
        public static readonly string[] Cles = { "aer", "dri", "tir", "kic", "vit", "fla", "rot", "bst", "lec", "pas", "def", "dem", "sgf", "com", "ada", "cst", "pro", "end" };

        /// <summary>Groupe : m = Mécanique, j = Jeu, x = Mental.</summary>
        public static readonly string[] Groupes = { "m", "m", "m", "m", "m", "m", "j", "j", "j", "j", "j", "j", "x", "x", "x", "x", "x", "x" };

        /// <summary>GW : poids de chaque attribut dans la note.</summary>
        public static readonly double[] Poids = { 1.4, 1, 1.2, .5, 1.2, .6, 1.3, 1, 1.3, 1, 1.2, .5, .8, .6, .5, .8, .3, .3 };

        public static int Indice(string cle) => System.Array.IndexOf(Cles, cle);
    }

    /// <summary>Les 5 rôles (ROLES) et leurs poids d'attributs.</summary>
    public static class Roles
    {
        public static readonly string[] Cles = { "PM", "FI", "AN", "EL", "PO" };
        public static readonly Dictionary<string, double[]> Poids = new Dictionary<string, double[]>
        {
            ["PM"] = P((Attr.Dri, 3), (Attr.Pas, 3), (Attr.Lec, 2), (Attr.Vit, 2), (Attr.Aer, 1), (Attr.Rot, 1)),
            ["FI"] = P((Attr.Tir, 3), (Attr.Aer, 3), (Attr.Sgf, 2), (Attr.Vit, 1), (Attr.Fla, 1)),
            ["AN"] = P((Attr.Def, 3), (Attr.Rot, 3), (Attr.Cst, 2), (Attr.Lec, 2), (Attr.Bst, 1)),
            ["EL"] = P((Attr.Dem, 3), (Attr.Bst, 3), (Attr.Vit, 2), (Attr.Kic, 1), (Attr.Aer, 1)),
            ["PO"] = P((Attr.Rot, 2), (Attr.Ada, 2), (Attr.Lec, 2), (Attr.Aer, 1), (Attr.Tir, 1), (Attr.Def, 1), (Attr.Pas, 1)),
        };

        static double[] P(params (int k, double w)[] l)
        {
            var r = new double[Attr.Nombre];
            foreach (var (k, w) in l) r[k] = w;
            return r;
        }
    }

    public sealed class StatsSaison { public int Gp, G, As, Sv, Sh, Mvp; }
    /// <summary>Stats de carrière (car) : manches, buts, titres (T, compté par la carrière).</summary>
    public sealed class StatsCarriere { public int Gp, G, T; }

    /// <summary>Un joueur (p dans la version navigateur).</summary>
    public sealed partial class Joueur
    {
        public string Id, Nom, Role, Region;
        public double[] A = new double[Attr.Nombre];
        public double Mor, Fat, Tilt;
        public int? Vh;
        /// <summary>Entente avec chaque coéquipier (chem) ; absente = 15.</summary>
        public Dictionary<string, double> Chem = new Dictionary<string, double>();
        public StatsSaison Ss = new StatsSaison();
        public StatsCarriere Car = new StatsCarriere();
    }

    /// <summary>Tactique d'équipe (t.tac) : style pass/solo/mix/aer/long, curseurs 0 à 2, engagement classic/cheat/fake.</summary>
    public sealed class Tactique
    {
        public string Style = "mix", Kick = "classic";
        public int Tempo = 1, Press = 1, Boost = 1, Demo = 1;
    }

    /// <summary>Équipe dirigée par un humain : niveau de l'entraîneur et compos choisies en 2c2 / 1c1 (clé = nombre de joueurs).</summary>
    public sealed class Direction
    {
        public double Coach;
        public Dictionary<int, List<string>> Picks = new Dictionary<int, List<string>>();
    }

    /// <summary>Une équipe (t dans la version navigateur).</summary>
    public sealed partial class Equipe
    {
        public string Id, Region;
        public List<string> Roster = new List<string>(), Starters = new List<string>();
        /// <summary>Rôle donné par le manager à un joueur (t.role) ; absent = rôle du joueur.</summary>
        public Dictionary<string, string> Role = new Dictionary<string, string>();
        public double StaffQ;
        public Tactique Tac = new Tactique();
        /// <summary>t.manager : direction humaine portée par l'équipe (mode Cartes), sinon null.</summary>
        public Direction Manager;
        /// <summary>t.joueurs : joueurs portés par l'équipe (mode Cartes), sinon null (les joueurs viennent de Moteur.Pl).</summary>
        public Dictionary<string, Joueur> Joueurs;

        public string RoleDe(string id) => Role.TryGetValue(id, out var r) && !string.IsNullOrEmpty(r) ? r : null;
    }

    /// <summary>Contexte d'une manche (ctx) : nombre de joueurs par équipe, LAN, compos imposées par équipe.</summary>
    public sealed class ContexteMatch
    {
        public int N = 3;
        public bool Lan;
        public Dictionary<string, List<string>> Picks;
    }
}
