using System;
using System.Collections.Generic;
using System.Linq;
using Kickdrive.Coeur.Commun;
using Kickdrive.Coeur.Moteur;
using static Kickdrive.Coeur.Commun.Outils;

namespace Kickdrive.Coeur.Carriere
{
    /// <summary>Une activité d'entraînement (ACT) : fatigue et progression par groupe d'attributs.</summary>
    public sealed class Activite { public string N; public double F, M, J, X; public double Groupe(string g) => g == "m" ? M : g == "j" ? J : X; }

    /// <summary>Une installation du club (INST).</summary>
    public sealed class Installation { public string K, N, I, D; public double Base; }

    /// <summary>Entraînement (js/carriere/entrainement.js), installations (installations.js), matériel et lieu de vie (basecamp.js).</summary>
    public sealed partial class Carriere
    {
        public static readonly string[] DAYS = { "Lun", "Mar", "Mer", "Jeu", "Ven", "Sam", "Dim" };
        public static readonly Dictionary<string, Activite> ACT = new Dictionary<string, Activite>
        {
            ["meca"] = new Activite { N = "Méca", F = 6, M = 1, J = .2, X = .1 },
            ["scrim"] = new Activite { N = "Scrims", F = 8, M = .4, J = .9, X = .3 },
            ["vod"] = new Activite { N = "VOD review", F = 3, M = 0, J = .6, X = .5 },
            ["ranked"] = new Activite { N = "Ranked", F = 5, M = .5, J = .4, X = .1 },
            ["repos"] = new Activite { N = "Repos", F = -16, M = 0, J = 0, X = 0 },
            ["stream"] = new Activite { N = "Stream", F = 2, M = 0, J = 0, X = 0 },
        };
        public static readonly Dictionary<string, string[]> PRESET = new Dictionary<string, string[]>
        {
            ["Équilibré"] = new[] { "meca", "scrim", "vod", "scrim", "meca", "stream", "repos" },
            ["Intensif"] = new[] { "meca", "scrim", "scrim", "vod", "meca", "scrim", "repos" },
            ["Récupération"] = new[] { "vod", "repos", "meca", "repos", "scrim", "stream", "repos" },
        };

        /* ---------- installations (#236) ---------- */
        public const int INST_MAX = 5, INST_ENTR = 300;
        public static readonly Installation[] INST =
        {
            new Installation { K = "ent", N = "Centre d’entraînement", I = "train", Base = 40000, D = "Les joueurs progressent plus vite à l’entraînement de la semaine. Équipez-le aussi en matériel (onglet Matériel)." },
            new Installation { K = "ana", N = "Salle d’analyse", I = "eye", Base = 30000, D = "Vos joueurs suivis et vos adversaires sont mieux connus, plus vite." },
            new Installation { K = "str", N = "Studio de création", I = "play", Base = 35000, D = "Des streams plus rentables et des produits dérivés vendus chaque semaine." },
            new Installation { K = "aca", N = "Académie", I = "star", Base = 45000, D = "Les jeunes promus de l’académie arrivent avec plus de talent." },
        };
        public int InstNiv(string k) => S?.Inst != null ? S.Inst.Ou(k, 0) : 0;
        public static double InstCout(Installation it, int l) => RoundJs(it.Base * MathsJs.Pow(1.6, l) / 1000) * 1000;
        public double InstEntretien() { double s = 0; foreach (var it in INST) s += InstNiv(it.K) * INST_ENTR; return s; }

        /// <summary>instAmeliorer : construit le niveau suivant ; renvoie le manque d'argent (0 si fait ou impossible).</summary>
        public double InstAmeliorer(string k)
        {
            var it = INST.FirstOrDefault(x => x.K == k); int l = InstNiv(k);
            if (it == null || l >= INST_MAX) return 0;
            double c = InstCout(it, l);
            if (S.Budget < c) return c - S.Budget.Value;
            S.Inst = S.Inst ?? new Ordre<int>(); S.Inst[k] = l + 1; S.Budget -= c; FinLog($"{it.N} niveau {l + 1}", -c);
            return 0;
        }

        /* ---------- matériel (P5) ---------- */
        public const int CAMP_MAX = 40;
        /// <summary>CAMP : clé, nom, pluriel, bonus par rareté, prix par rareté, produits (marques inventées).</summary>
        public static readonly (string k, string n, string pl, int[] bonus, double[] prix, string[] noms)[] CAMP =
        {
            ("pc", "PC", "PC", new[] { 3, 6, 9, 15 }, new double[] { 20000, 60000, 140000, 300000 }, new[] { "Nodex Basic", "Vortan R5", "Cryon X7", "Aurion Titan" }),
            ("ecran", "Écran", "Écrans", new[] { 2, 5, 7, 12 }, new double[] { 12000, 40000, 100000, 220000 }, new[] { "Viewa 24", "Lumio 27 Pro", "Horizon C32", "Prisma Ultra 49" }),
            ("chaise", "Chaise", "Chaises", new[] { 2, 4, 6, 10 }, new double[] { 10000, 30000, 80000, 180000 }, new[] { "Seato Office", "Racer GT", "Apex Cloud", "Monarch Royale" }),
            ("clavier", "Clavier", "Claviers", new[] { 2, 4, 6, 9 }, new double[] { 8000, 25000, 70000, 150000 }, new[] { "Typo K100", "Strikey TKL", "Zenkey Mecha", "Goldkey Legend" }),
            ("souris", "Souris", "Souris", new[] { 2, 4, 6, 9 }, new double[] { 8000, 25000, 70000, 150000 }, new[] { "Clicko M1", "Falkor S2", "Hawkine Pro", "Phantom Aurum" }),
            ("manette", "Manette", "Manettes", new[] { 2, 4, 6, 10 }, new double[] { 9000, 28000, 75000, 170000 }, new[] { "Padix One", "Raptor Pad", "Skyline Elite", "Sovereign Pad" }),
            ("bureau", "Bureau", "Bureaux", new[] { 1, 2, 4, 6 }, new double[] { 6000, 18000, 50000, 110000 }, new[] { "Deskro 120", "Zeta Frame", "Nordik Pro", "Empyre Command" }),
            ("table", "Table", "Tables", new[] { 1, 2, 3, 5 }, new double[] { 5000, 15000, 40000, 90000 }, new[] { "Tactix Board", "Briefing Pro", "Stratos Elite", "War Room Prime" }),
        };
        public int CampNiv(string k) => S?.Camp != null && S.Camp.Contient(k) ? S.Camp[k] : -1;
        public double CampBrut() { double s = 0; foreach (var it in CAMP) { int r = CampNiv(it.k); s += r >= 0 ? it.bonus[r] : 0; } return s; }
        public double CampBonus() => Math.Min(CAMP_MAX, CampBrut());
        /// <summary>campProg : % de progression en plus à l'entraînement.</summary>
        public double CampProg() => CampBonus() / 2;

        /// <summary>campAcheter(k, r) : achète la rareté r de la catégorie k (remplace l'ancienne) ; ok, gain de points ou argent manquant.</summary>
        public (bool ok, double gain, double manque) CampAcheter(string k, int r)
        {
            int i = Array.FindIndex(CAMP, x => x.k == k);
            if (i < 0 || r < 0 || r >= 4 || CampNiv(k) >= r) return (false, 0, 0);
            var it = CAMP[i]; double c = it.prix[r];
            if (S.Budget < c) return (false, 0, c - S.Budget.Value);
            double avant = CampBonus();
            S.Camp = S.Camp ?? new Ordre<int>(); S.Camp[k] = r; S.Budget -= c; FinLog($"Base Camp : {it.noms[r]}", -c);
            return (true, CampBonus() - avant, 0);
        }

        /* ---------- lieu de vie (P5) : S.boot = {own:[clés], on:clé}, gardé dans Partie.Autres ---------- */
        /// <summary>BOOT : clé, nom, quartier, récupération en %, prix, description, position sur la carte (repère 1000 × 520).</summary>
        public static readonly (string k, string n, string q, int recup, double prix, string d, int x, int y)[] BOOT =
        {
            ("garage", "Le Garage", "Banlieue", 0, 0, "Là où tout commence : trois PC, un canapé et beaucoup d’ambition.", 150, 410),
            ("appart", "L’Appartement", "Quartier résidentiel", 10, 80000, "Un vrai trois-pièces : une chambre par joueur et la fibre.", 300, 270),
            ("loft", "Le Loft", "Docks", 20, 200000, "Ancien entrepôt rénové, grande salle de jeu et coin repos.", 520, 400),
            ("villa", "La Villa", "Côte", 30, 450000, "Gaming house en bord de mer : piscine, cuisine, salle de sport.", 850, 350),
            ("immeuble", "L’Immeuble", "Quartier d’affaires", 40, 800000, "Un étage entier : salles d’analyse, studio de stream, staff sur place.", 600, 150),
            ("stade", "Le Stade", "Parc olympique", 60, 1500000, "Le complexe du club : arène d’entraînement, centre médical, hôtel des joueurs.", 270, 110),
        };
        /// <summary>TRN.fat : fraîcheur perdue par un entraînement individuel, avant la récupération du lieu de vie.</summary>
        public const int TRN_FAT = 15;

        /* ---------- entraînement individuel (TRN, trnOf, trnStart, trnFin de js/carriere/entrainement.js) ----------
           Une stat par joueur, dure 24 h en temps réel, coûte de la fraîcheur ; à la fin, +1 sur la stat (ses attributs montent par pas de 0,01,
           plafond 20). Gardé comme dans la sauvegarde du navigateur : S.trn = { idJoueur: { k, t } }, dans Partie.Autres. */
        public const double TRN_DUR = 864e5;
        public const int TRN_GAIN = 1, TRN_MAX = 85;

        /// <summary>STATS de js/moteur/joueurs.js : clé, nom et poids des attributs de Offensif, Défensif, Mécanique.</summary>
        public static readonly (string k, string n, (int a, double w)[] poids)[] STATS =
        {
            ("off", "Offensif", new[] { (Attr.Tir, 3.0), (Attr.Pas, 2.0), (Attr.Sgf, 2.0), (Attr.Dem, 1.0), (Attr.Com, 1.0) }),
            ("def", "Défensif", new[] { (Attr.Def, 3.0), (Attr.Rot, 3.0), (Attr.Lec, 2.0), (Attr.Bst, 1.0), (Attr.Cst, 1.0), (Attr.Ada, 1.0) }),
            ("mec", "Mécanique", new[] { (Attr.Aer, 3.0), (Attr.Dri, 2.0), (Attr.Vit, 2.0), (Attr.Fla, 1.0), (Attr.Kic, 1.0) }),
        };

        /// <summary>stats3 (js/moteur/joueurs.js) : Offensif, Défensif, Mécanique sur 99, recalés sur la note du joueur.</summary>
        public static int[] Stats3(Joueur p, string role)
        {
            var raw = new double[STATS.Length];
            for (int i = 0; i < STATS.Length; i++) { double x = 0, w = 0; foreach (var (a, pw) in STATS[i].poids) { x += p.A[a] * pw; w += pw; } raw[i] = x / w * 5.2 - 2; }
            double d = MoteurMatch.Ovr(p, role) - Avg(raw);
            var r = new int[raw.Length];
            for (int i = 0; i < raw.Length; i++) r[i] = (int)RoundJs(Clamp(raw[i] + d, 1, 99));
            return r;
        }

        /// <summary>Date.now() du navigateur, en millisecondes (remplaçable par les tests).</summary>
        public Func<double> Maintenant = () => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        JsonObjet TrnObj => S?.Autres.Get("trn") as JsonObjet;

        /// <summary>trnOf : l'entraînement en cours du joueur (stat, début en ms), ou null.</summary>
        public (string k, double t)? TrnOf(Joueur p)
        {
            if (!(TrnObj?.Get(p.Id) is JsonObjet e)) return null;
            return (e.Get("k")?.Texte, e.Get("t")?.Nombre ?? 0);
        }

        /// <summary>Temps restant d'un entraînement, en ms (0 s'il est fini).</summary>
        public double TrnReste((string k, double t) e) => Math.Max(0, TRN_DUR - (Maintenant() - e.t));

        /// <summary>trnStart : lance l'entraînement de la stat k ; faux si le joueur s'entraîne déjà, si la stat n'existe pas ou s'il est trop fatigué.</summary>
        public bool TrnStart(Joueur p, string k)
        {
            if (!(S.Autres.Get("trn") is JsonObjet trn)) { trn = new JsonObjet(); S.Autres["trn"] = trn; }
            if (TrnOf(p) != null || !Array.Exists(STATS, s => s.k == k) || p.Fat > TRN_MAX) return false;
            var e = new JsonObjet(); e["k"] = JsonNoeud.De(k); e["t"] = JsonNoeud.De(Maintenant()); trn[p.Id] = e;
            p.Fat = Clamp(p.Fat + TrnFat(), 0, 100);
            return true;
        }

        /// <summary>trnFin : termine les entraînements de plus de 24 h ; renvoie les joueurs du club et la clé de la stat travaillée.</summary>
        public List<(Joueur p, string k)> TrnFin()
        {
            var fin = new List<(Joueur, string)>();
            var trn = TrnObj; if (S == null || trn == null) return fin;
            foreach (var id in trn.Cles.ToList())
            {
                var e = trn.Get(id) as JsonObjet;
                if (e != null && Maintenant() - (e.Get("t")?.Nombre ?? 0) < TRN_DUR) continue;
                trn.Retirer(id);
                var p = S.Players.Ou(id); int i = Array.FindIndex(STATS, s => s.k == e?.Get("k")?.Texte);
                if (p == null || i < 0 || p.Team != S.User) continue;
                var st = STATS[i]; string r = U().RoleDe(p.Id);
                int t = Stats3(p, r)[i] + TRN_GAIN, n = 0;
                while (Stats3(p, r)[i] < t && n++ < 400 && st.poids.Any(w => p.A[w.a] < 20))
                    foreach (var (a, _) in st.poids) p.A[a] = Math.Min(20, p.A[a] + .01);
                fin.Add((p, st.k));
            }
            return fin;
        }

        JsonObjet BootObj => S?.Autres.Get("boot") as JsonObjet;
        public string BootOnCle() { var on = BootObj?.Get("on")?.Texte ?? "garage"; return Array.Exists(BOOT, b => b.k == on) ? on : "garage"; }
        public bool BootOwn(string k)
        {
            if (k == "garage") return true;
            if (!(BootObj?.Get("own") is JsonTableau own)) return false;
            foreach (var x in own.Elements) if (x is JsonTexte t && t.V == k) return true;
            return false;
        }
        public int BootRecup() => Array.Find(BOOT, b => b.k == BootOnCle()).recup;
        /// <summary>trnFat : fraîcheur perdue par entraînement individuel, réduite par le lieu de vie.</summary>
        public int TrnFat() => (int)RoundJs(TRN_FAT * (1 - BootRecup() / 100.0));

        /// <summary>bootAller(k) : achète puis rejoint un lieu, ou y revient gratuitement s'il est déjà acheté ; ok, achat ou argent manquant.</summary>
        public (bool ok, bool achat, double manque) BootAller(string k)
        {
            int i = Array.FindIndex(BOOT, x => x.k == k);
            if (i < 0) return (false, false, 0);
            var b = BOOT[i];
            var B = BootObj;
            if (B == null)
            {
                B = new JsonObjet(); var o = new JsonTableau(); o.Add(JsonNoeud.De("garage")); B["own"] = o; B["on"] = JsonNoeud.De("garage");
                S.Autres["boot"] = B;
            }
            if (!BootOwn(k))
            {
                if (S.Budget < b.prix) return (false, false, b.prix - S.Budget.Value);
                S.Budget -= b.prix; ((JsonTableau)B["own"]).Add(JsonNoeud.De(k)); FinLog($"Bootcamp : {b.n}", -b.prix); B["on"] = JsonNoeud.De(k);
                return (true, true, 0);
            }
            B["on"] = JsonNoeud.De(k);
            return (true, false, 0);
        }
    }
}
