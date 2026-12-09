using System;
using System.Collections.Generic;
using System.Linq;
using Kickdrive.Coeur.Commun;
using Kickdrive.Coeur.Moteur;
using static Kickdrive.Coeur.Commun.Outils;

namespace Kickdrive.Coeur.Carriere
{
    /* =====================================================================================================================
       P18 · Formation et détection (#424), partie « formation ». Règles chiffrées : docs/GDD.md § 21.
       - Équipe académie du club (3 à 6 jeunes de 14 à 18 ans), hors de S.Players : ils ne comptent ni dans le monde ni dans
         l'effectif tant qu'ils ne sont pas promus. Ils progressent chaque semaine selon le programme de l'académie, le formateur
         (l'entraîneur assistant) et le niveau de l'installation « Académie ». Ils jouent un circuit amateur inventé (résultats simulés).
       - Promotion dans l'équipe pro, prêt à un club amateur, libération ; offres des clubs de l'ordinateur pour vos jeunes (P13) ;
         un jeune ambitieux (P11) réclame sa chance et peut partir ; les jeunes qui éclosent font parler d'eux sur Flux (P12).
       - Variance réelle : chaque intersaison, le potentiel caché d’un jeune (21 ans ou moins, dans le monde entier) peut monter
         (éclosion), stagner ou baisser (déception) ; un environnement de qualité fait éclore plus souvent. Les potentiels très hauts
         déçoivent plus souvent (retour vers la moyenne) ; après le pic, le potentiel s’érode.
       - Les clubs de l'ordinateur ont une formation simplifiée : un jeune formé au club remplace parfois un vétéran.
       - Hasard : un générateur dérivé (EtatFormation.Graine, saison, semaine, sel), jamais H.
       - Sauvegarde : clé « acad » (absente des vieilles parties : l'académie est créée à la première lecture, Academie()).

       API pour les écrans (méthodes publiques de cette classe partielle et de Detection.cs) :
         Académie  : Academie, JeunesAcademie, JeuneDe, EstJeuneAcademie, Programme/ChoisirProgramme, PROGRAMMES, ACAD_MIN/ACAD_MAX,
                     PromouvoirJeune, PreterJeune, RappelerJeune, LibererJeune, Candidats, IntegrerCandidat, RefuserCandidat,
                     ClassementAmateur, MatchsAmateurs, FormateurNiveau, QualiteFormation, FormesAuClub, RepondreOffreJeune
         Détection : voir Detection.cs (classement amateur, tournois, rapports, potentiel estimé, recrutement d'un prospect)
       ===================================================================================================================== */

    /// <summary>Un jeune de l'académie du club (le joueur lui-même est dans J, hors de S.Players).</summary>
    public sealed class JeuneAcademie
    {
        public Joueur J;
        /// <summary>Saison d'arrivée ; origine : « intake » (promotion annuelle), « detection » (prospect recruté), « creation ».</summary>
        public int Arrivee;
        public string Origine = "intake";
        /// <summary>Circuit amateur de la saison : matchs, victoires, buts, passes, somme des notes (4 à 10).</summary>
        public int Mj, V, Buts, Passes;
        public double Notes;
        /// <summary>Connaissance de son potentiel par le formateur (0 à 100) : fixe la largeur de la fourchette d'étoiles.</summary>
        public double Know = 40;
        /// <summary>Club amateur où il est prêté (null : à l'académie). Le prêt finit à l'intersaison.</summary>
        public string Pret;
        /// <summary>Tendance de la dernière intersaison : « eclot », « stagne », « decoit » (vide la première saison).</summary>
        public string Tendance = "";
        /// <summary>Semaine absolue de sa dernière demande de promotion (P11), note à l'arrivée.</summary>
        public int DerDemande = -99, OvrArrivee;
        public double NoteMoy => Mj > 0 ? Notes / Mj : 0;
    }

    /// <summary>Une équipe du circuit amateur (celle du club : Club = true).</summary>
    public sealed class EquipeAmateur
    {
        public string Nom;
        public bool Club;
        public double Force;
        public int Pts, V, D, Gp, Gc;
    }

    /// <summary>Un match de l'académie dans le circuit amateur (score en manches, au meilleur des 5).</summary>
    public sealed class MatchAmateur
    {
        public int S, W, Pour, Contre;
        public string Adv, Meilleur;
    }

    /// <summary>État de la formation et de la détection, sauvegardé sous la clé « acad ».</summary>
    public sealed class EtatFormation
    {
        public long Graine;
        public string Programme = "equilibre";
        public List<JeuneAcademie> Jeunes = new List<JeuneAcademie>();
        /// <summary>Promotion annuelle en attente de votre choix (jusqu'à la semaine CandFin, absolue).</summary>
        public List<JeuneAcademie> Candidats = new List<JeuneAcademie>();
        public int CandFin = -99, LigueSaison, DerPost = -99, DerOffre = -99;
        public List<EquipeAmateur> Ligue = new List<EquipeAmateur>();
        public List<MatchAmateur> Matchs = new List<MatchAmateur>();
        /// <summary>Joueurs formés au club (id → saison de la promotion), pour les récits (révélation, transferts).</summary>
        public Ordre<int> Formes = new Ordre<int>();
        public EtatDetection Det = new EtatDetection();

        /* ---------- sauvegarde ---------- */
        static JsonNoeud N(double v) => JsonNoeud.De(v);
        static JsonNoeud T(string v) => JsonNoeud.De(v);
        internal static bool Present(JsonObjet o, string k) => o != null && o.A(k) && !o.Get(k).EstNul;
        internal static string Txt(JsonObjet o, string k) => Present(o, k) && o.Get(k) is JsonTexte t ? t.V : null;
        internal static double Nb(JsonObjet o, string k, double d = 0) => Present(o, k) && o.Get(k) is JsonNombre n ? n.V : d;
        internal static int Ent(JsonObjet o, string k, int d = 0) => (int)Nb(o, k, d);
        internal static bool Vrai(JsonObjet o, string k) => Present(o, k) && o.Get(k) is JsonBool b && b.V;
        internal static JsonObjet Obj(JsonObjet o, string k) => Present(o, k) ? o.Get(k) as JsonObjet : null;
        internal static IEnumerable<JsonObjet> Tab(JsonObjet o, string k) => Present(o, k) && o.Get(k) is JsonTableau t ? t.Elements.OfType<JsonObjet>() : Enumerable.Empty<JsonObjet>();
        internal static JsonTableau Textes(IEnumerable<string> l) { var t = new JsonTableau(); foreach (var x in l) t.Add(T(x)); return t; }
        internal static List<string> Liste(JsonObjet o, string k) => Present(o, k) && o.Get(k) is JsonTableau t ? t.Elements.OfType<JsonTexte>().Select(x => x.V).ToList() : new List<string>();

        static JsonObjet JeuneJson(JeuneAcademie j)
        {
            var o = new JsonObjet();
            o["j"] = Sauvegarde.JoueurJson(j.J); o["arr"] = N(j.Arrivee); o["or"] = T(j.Origine); o["mj"] = N(j.Mj); o["v"] = N(j.V); o["b"] = N(j.Buts); o["pa"] = N(j.Passes);
            o["no"] = N(j.Notes); o["k"] = N(j.Know); o["pr"] = T(j.Pret); o["te"] = T(j.Tendance); o["dd"] = N(j.DerDemande); o["o0"] = N(j.OvrArrivee);
            return o;
        }

        static JeuneAcademie LireJeune(JsonObjet o)
        {
            var jo = Obj(o, "j"); if (jo == null) return null;
            return new JeuneAcademie
            {
                J = Sauvegarde.LireJoueur(jo), Arrivee = Ent(o, "arr"), Origine = Txt(o, "or") ?? "intake", Mj = Ent(o, "mj"), V = Ent(o, "v"), Buts = Ent(o, "b"), Passes = Ent(o, "pa"),
                Notes = Nb(o, "no"), Know = Nb(o, "k", 40), Pret = Txt(o, "pr"), Tendance = Txt(o, "te") ?? "", DerDemande = Ent(o, "dd", -99), OvrArrivee = Ent(o, "o0"),
            };
        }

        public static JsonObjet EnJson(EtatFormation e)
        {
            var o = new JsonObjet();
            o["g"] = N(e.Graine); o["prog"] = T(e.Programme); o["cf"] = N(e.CandFin); o["ls"] = N(e.LigueSaison); o["dp"] = N(e.DerPost); o["do"] = N(e.DerOffre);
            var j = new JsonTableau(); foreach (var x in e.Jeunes) j.Add(JeuneJson(x)); o["jeunes"] = j;
            var c = new JsonTableau(); foreach (var x in e.Candidats) c.Add(JeuneJson(x)); o["cand"] = c;
            var l = new JsonTableau();
            foreach (var x in e.Ligue)
            {
                var y = new JsonObjet(); y["n"] = T(x.Nom); y["c"] = JsonNoeud.De(x.Club); y["f"] = N(x.Force); y["p"] = N(x.Pts); y["v"] = N(x.V); y["d"] = N(x.D); y["gp"] = N(x.Gp); y["gc"] = N(x.Gc);
                l.Add(y);
            }
            o["ligue"] = l;
            var m = new JsonTableau();
            foreach (var x in e.Matchs) { var y = new JsonObjet(); y["s"] = N(x.S); y["w"] = N(x.W); y["p"] = N(x.Pour); y["c"] = N(x.Contre); y["a"] = T(x.Adv); y["m"] = T(x.Meilleur); m.Add(y); }
            o["matchs"] = m;
            var f = new JsonObjet(); foreach (var k in e.Formes.Cles) f[k] = N(e.Formes[k]); o["formes"] = f;
            o["det"] = EtatDetection.EnJson(e.Det);
            return o;
        }

        public static EtatFormation DepuisJson(JsonObjet o)
        {
            var e = new EtatFormation
            {
                Graine = Math.Max(1, (long)Nb(o, "g", 1)), Programme = Txt(o, "prog") ?? "equilibre", CandFin = Ent(o, "cf", -99), LigueSaison = Ent(o, "ls"),
                DerPost = Ent(o, "dp", -99), DerOffre = Ent(o, "do", -99),
            };
            foreach (var x in Tab(o, "jeunes")) { var j = LireJeune(x); if (j != null) e.Jeunes.Add(j); }
            foreach (var x in Tab(o, "cand")) { var j = LireJeune(x); if (j != null) e.Candidats.Add(j); }
            foreach (var y in Tab(o, "ligue"))
                e.Ligue.Add(new EquipeAmateur { Nom = Txt(y, "n"), Club = Vrai(y, "c"), Force = Nb(y, "f"), Pts = Ent(y, "p"), V = Ent(y, "v"), D = Ent(y, "d"), Gp = Ent(y, "gp"), Gc = Ent(y, "gc") });
            foreach (var y in Tab(o, "matchs"))
                e.Matchs.Add(new MatchAmateur { S = Ent(y, "s"), W = Ent(y, "w"), Pour = Ent(y, "p"), Contre = Ent(y, "c"), Adv = Txt(y, "a"), Meilleur = Txt(y, "m") });
            if (Obj(o, "formes") is JsonObjet f) foreach (var k in f.Cles) e.Formes[k] = Ent(f, k);
            e.Det = Obj(o, "det") is JsonObjet d ? EtatDetection.DepuisJson(d) : new EtatDetection();
            return e;
        }
    }

    /// <summary>Réponse d'une action de l'académie ou de la détection : Ok, ou la clé du refus (texte p18.r.*) et ses valeurs.</summary>
    public sealed class ResultatFormation
    {
        public bool Ok;
        public string Cle;
        public (string k, object v)[] Vals = new (string, object)[0];
        public Joueur Joueur;
        public static ResultatFormation Oui(Joueur j = null) => new ResultatFormation { Ok = true, Joueur = j };
        public static ResultatFormation Non(string cle, params (string k, object v)[] v) => new ResultatFormation { Cle = cle, Vals = v };
    }

    public sealed partial class Carriere
    {
        public const int ACAD_MIN = 3, ACAD_MAX = 6, ACAD_AGE_MIN = 14, ACAD_AGE_MAX = 18, LIGUE_TAILLE = 8, MATCHS_MAX = 20;
        /// <summary>Programmes de l'académie : vitesse de progression par famille d'attributs (méca, jeu, mental) chaque semaine.</summary>
        public static readonly Dictionary<string, (double m, double j, double x)> PROGRAMMES = new Dictionary<string, (double, double, double)>
        {
            ["equilibre"] = (2.6, 2.6, 1.6), ["meca"] = (4.0, 1.6, 1.0), ["jeu"] = (1.6, 4.0, 1.0), ["mental"] = (1.6, 1.6, 3.2),
        };
        /// <summary>Semaines où l'académie joue le circuit amateur (une journée chaque semaine).</summary>
        public const int LIGUE_DEBUT = 2, LIGUE_FIN = 19;
        static readonly string[] AMA_FIN = { "Academy", "Juniors", "Youth", "U18", "Rookies", "Prospects" };

        /* ---------- état et hasard dérivé ---------- */

        /// <summary>L'académie et la détection, créées à la première lecture (nouvelle carrière ou vieille sauvegarde).</summary>
        public EtatFormation Academie()
        {
            if (S.Acad != null) return S.Acad;
            var e = S.Acad = new EtatFormation { Graine = (S.Seed ?? H.Graine) % 2147483645 + 2 };
            DetectionCreer();
            if (S.User != null && U() != null)
            {
                var h = AleaF("creation");
                int n = 3 + (h.Rnd() < .5 ? 1 : 0);
                for (int i = 0; i < n; i++)
                {
                    var j = NouveauJeune(h, U().Region, QualiteIntake(h), h.Ri(ACAD_AGE_MIN, 17), false);
                    j.Origine = "creation"; j.Arrivee = S.Season; e.Jeunes.Add(j);
                }
                LigueCreer(h);
            }
            return e;
        }

        Hasard AleaF(params object[] sels)
        {
            uint x = Personnalites.Empreinte(Academie().Graine + "|" + string.Join("|", sels));
            var h = new Hasard(x % 2147483646 + 1); h.Rnd();
            return h;
        }

        /// <summary>Pseudo inventé, unique dans le monde, tiré avec un hasard dérivé.</summary>
        string NickF(Hasard h)
        {
            for (int i = 0; i < 50; i++)
            {
                string n = h.Pick(SYL1) + h.Pick(SYL2);
                if (h.Rnd() < .15) n += h.Ri(1, 99).ToString(System.Globalization.CultureInfo.InvariantCulture);
                if (h.Rnd() < .12) n = n.ToLowerInvariant();
                string k = n.ToLowerInvariant();
                if (!S.Names.Contient(k)) { S.Names[k] = true; return n; }
            }
            return "Rookie" + S.Nid;
        }

        /// <summary>Fabrique un joueur (attributs autour du niveau niv, rôle donné), sans l'ajouter au monde. Même tirage pour la même graine.</summary>
        internal static Joueur Fabriquer(Hasard h, string id, string nom, string reg, string nat, string role, int age, int peak, double pot, double niv)
        {
            var rw = Roles.Poids[role];
            var p = new Joueur { Id = id };
            for (int k = 0; k < Attr.Nombre; k++)
            {
                double v = niv + (rw[k] != 0 ? rw[k] * .75 : -.4) + h.Gauss() * 1.3;
                if (Attr.Groupes[k] == "x") v = niv * .85 + 2 + h.Gauss() * 2;
                p.A[k] = Clamp(v, 1, 20);
            }
            p.A[Attr.Pro] = Clamp(8 + h.Gauss() * 3.5, 2, 20);
            p.Nom = nom; p.Age = age; p.Nat = nat; p.Region = reg; p.Role = role; p.Pot = pot; p.Peak = peak;
            p.Amb = h.Ri(4, 19); p.Loy = h.Ri(3, 19); p.Tilt = h.Ri(2, 18); p.Team = null; p.Ct = null;
            p.Mor = 65 + h.Ri(-10, 10); p.Fat = h.Ri(5, 25); p.Pop = 0;
            for (int k = 0; k < Attr.Nombre; k++) p.Nz[k] = h.Gauss() * .6;
            int nt = h.Rnd() < .35 ? 2 : h.Rnd() < .6 ? 1 : 0;
            for (int i = 0; i < nt; i++) { var t = h.Pick(TRAITS); if (!p.Traits.Contains(t)) p.Traits.Add(t); }
            return p;
        }

        /// <summary>Niveau moyen des attributs d'un jeune de cet âge (même courbe que genPlayer).</summary>
        internal static double NiveauAge(double pot, int age, int peak) => pot * (age >= peak ? 1 : Clamp(.55 + (double)(age - 15) / (peak - 15) * .45, .5, 1));

        /// <summary>Potentiel tiré pour une qualité q (0 à 1), comme genPlayer ; une pépite a 18,6 à 19,6.</summary>
        internal static double PotentielTire(Hasard h, double q, bool pepite) =>
            pepite ? PEPITE_POT + h.Rnd() * 1.0 : Clamp(7 + q * 11 + h.Gauss() * 1.2 + h.Rnd() * 1.8, 6, PEPITE_POT - .3);

        JeuneAcademie NouveauJeune(Hasard h, string reg, double q, int age, bool pepite)
        {
            double pot = PotentielTire(h, q, pepite); int peak = h.Ri(21, 25);
            var p = Fabriquer(h, "p" + S.Nid++, NickF(h), reg, h.Pick(Reg(reg).Nat), h.Pick(ROLES_TIRAGE), age, peak, pot, NiveauAge(pot, age, peak));
            return new JeuneAcademie { J = p, Arrivee = S.Season, Know = 30 + FormateurNiveau() * 1.5, OvrArrivee = Ovr(p) };
        }

        /* ---------- lecture pour les écrans ---------- */

        /// <summary>Les jeunes de l'académie (prêtés compris), du meilleur au moins bon.</summary>
        public List<JeuneAcademie> JeunesAcademie() => Academie().Jeunes.OrderByDescending(j => Ovr(j.J)).ThenBy(j => j.J.Id, StringComparer.Ordinal).ToList();
        public JeuneAcademie JeuneDe(string pid) => Academie().Jeunes.FirstOrDefault(j => j.J.Id == pid) ?? Academie().Candidats.FirstOrDefault(j => j.J.Id == pid);
        public bool EstJeuneAcademie(string pid) => S.Acad != null && S.Acad.Jeunes.Any(j => j.J.Id == pid);
        public List<JeuneAcademie> Candidats() => Academie().Candidats.ToList();
        public string Programme => Academie().Programme;
        /// <summary>Niveau du formateur (l'entraîneur assistant, 1 à 20 ; 4 sans assistant).</summary>
        public int FormateurNiveau() => S.User != null && U()?.Staff != null ? SkillOf("assistant") : 4;
        /// <summary>Qualité de la formation du club (0 à 1) : formateur, installation Académie, réputation. Sert à l'éclosion des jeunes.</summary>
        public double QualiteFormation() => Clamp(.15 + FormateurNiveau() / 20.0 * .45 + InstNiv("aca") * .07, 0, 1);
        /// <summary>Joueurs formés au club encore dans le monde (id → saison de promotion).</summary>
        public List<(Joueur j, int saison)> FormesAuClub() => Academie().Formes.Cles.Where(k => S.Players.Contient(k)).Select(k => (Pl(k), Academie().Formes[k])).ToList();
        /// <summary>Classement du circuit amateur (points, puis différence de manches).</summary>
        public List<EquipeAmateur> ClassementAmateur() => Academie().Ligue.OrderByDescending(x => x.Pts).ThenByDescending(x => x.Gp - x.Gc).ThenBy(x => x.Nom, StringComparer.Ordinal).ToList();
        /// <summary>Derniers matchs de l'académie, le plus récent en tête.</summary>
        public List<MatchAmateur> MatchsAmateurs() => Academie().Matchs.ToList();

        /* ---------- actions ---------- */

        public ResultatFormation ChoisirProgramme(string cle)
        {
            if (!PROGRAMMES.ContainsKey(cle)) return ResultatFormation.Non("p18.r.programme");
            Academie().Programme = cle; return ResultatFormation.Oui();
        }

        /// <summary>Promotion dans l'équipe pro : premier contrat (salaire demandé, au moins 600 €), 3 saisons. Effectif pro de 5 au plus.</summary>
        public ResultatFormation PromouvoirJeune(string pid)
        {
            var j = Academie().Jeunes.FirstOrDefault(x => x.J.Id == pid); var u = U();
            if (j == null) return ResultatFormation.Non("p18.r.inconnu");
            if (u.Roster.Count >= EFFECTIF_MAX) return ResultatFormation.Non("p18.r.complet", ("n", EFFECTIF_MAX));
            if (j.J.Age < 16) return ResultatFormation.Non("p18.r.jeune", ("n", 16));
            Promouvoir(j, S.Season + 2);
            var h = AleaF("promu", SemAbs, pid);
            Post("academie.promu", h, DeMedia(MediaAuHasard(h)), "pos", 1, V(("j", j.J.Nom), ("c", u.Name), ("g", NombreJs(j.J.Age))), S.User);
            return ResultatFormation.Oui(j.J);
        }

        void Promouvoir(JeuneAcademie j, int fin)
        {
            var e = Academie(); var u = U(); var p = j.J;
            e.Jeunes.Remove(j); p.Ss = new StatsSaison(); p.Pop = PopOf0(p);
            foreach (var oid in u.Roster) if (!p.Chem.ContainsKey(oid)) { p.Chem[oid] = 30; Pl(oid).Chem[p.Id] = 30; } // ils se connaissent déjà un peu
            S.Players[p.Id] = p;
            Sign(p, u, Math.Max(600, Ask(p)), fin); S.Know[p.Id] = 100;
            e.Formes[p.Id] = S.Season;
            if (Personnalites.De(p).Ambition >= 15) p.Mor = Clamp(p.Mor + 10, 5, 100);
        }

        /// <summary>popOf sans hasard (le jeune n'a encore aucune popularité).</summary>
        static double PopOf0(Joueur p) => Clamp(MoteurMatch.Ovr(p) * .3 - 10, 1, 100);

        /// <summary>EnsureRoster (P18) : il manque un joueur pour aligner un trio, le meilleur jeune présent de l'académie (16 ans ou plus) est promu.</summary>
        bool PromouvoirPourTrio()
        {
            if (S.Acad == null || U() == null) return false;
            var j = S.Acad.Jeunes.Where(x => x.Pret == null && x.J.Age >= 16).OrderByDescending(x => Ovr(x.J)).ThenBy(x => x.J.Id, StringComparer.Ordinal).FirstOrDefault();
            if (j == null) return false;
            Promouvoir(j, S.Season + 1);
            NewsAdd($"L’académie promeut {j.J.Nom}", $"Il manquait des joueurs pour aligner un trio : {j.J.Nom} ({j.J.Age} ans) monte de l’académie avec un petit contrat.");
            return true;
        }

        /// <summary>Prêt à un club amateur jusqu'à l'intersaison : il joue plus (progression +20 %), mais ne joue plus le circuit de l'académie.</summary>
        public ResultatFormation PreterJeune(string pid)
        {
            var j = Academie().Jeunes.FirstOrDefault(x => x.J.Id == pid);
            if (j == null) return ResultatFormation.Non("p18.r.inconnu");
            if (j.Pret != null) return ResultatFormation.Non("p18.r.deja");
            if (S.Week >= LIGUE_FIN) return ResultatFormation.Non("p18.r.tard");
            var h = AleaF("pret", SemAbs, pid);
            j.Pret = NomAmateur(h);
            return ResultatFormation.Oui(j.J);
        }

        public ResultatFormation RappelerJeune(string pid)
        {
            var j = Academie().Jeunes.FirstOrDefault(x => x.J.Id == pid);
            if (j == null || j.Pret == null) return ResultatFormation.Non("p18.r.inconnu");
            j.Pret = null; return ResultatFormation.Oui(j.J);
        }

        /// <summary>Libération : il devient agent libre dans le monde (les autres clubs peuvent le signer).</summary>
        public ResultatFormation LibererJeune(string pid)
        {
            var j = Academie().Jeunes.FirstOrDefault(x => x.J.Id == pid);
            if (j == null) return ResultatFormation.Non("p18.r.inconnu");
            VersLeMonde(j); return ResultatFormation.Oui(j.J);
        }

        void VersLeMonde(JeuneAcademie j)
        {
            Academie().Jeunes.Remove(j); var p = j.J;
            p.Team = null; p.Ct = null; p.Ss = new StatsSaison(); p.Pop = PopOf0(p);
            S.Players[p.Id] = p; S.Know[p.Id] = 100;
        }

        /// <summary>Accepte un jeune de la promotion annuelle (académie de 6 au plus).</summary>
        public ResultatFormation IntegrerCandidat(string pid)
        {
            var e = Academie(); var j = e.Candidats.FirstOrDefault(x => x.J.Id == pid);
            if (j == null) return ResultatFormation.Non("p18.r.inconnu");
            if (e.Jeunes.Count >= ACAD_MAX) return ResultatFormation.Non("p18.r.plein", ("n", ACAD_MAX));
            e.Candidats.Remove(j); e.Jeunes.Add(j); j.Arrivee = S.Season;
            return ResultatFormation.Oui(j.J);
        }

        /// <summary>Refuse un jeune de la promotion annuelle : il part jouer dans le classement amateur (il peut éclore ailleurs).</summary>
        public ResultatFormation RefuserCandidat(string pid)
        {
            var e = Academie(); var j = e.Candidats.FirstOrDefault(x => x.J.Id == pid);
            if (j == null) return ResultatFormation.Non("p18.r.inconnu");
            e.Candidats.Remove(j); VersLeClassement(j); return ResultatFormation.Oui(j.J);
        }

        /// <summary>Réponse à une offre d'un club pour un jeune de l'académie (message Act.Type == "acad").</summary>
        public ResultatFormation RepondreOffreJeune(string msgId, bool oui)
        {
            var m = S.Inbox.FirstOrDefault(x => x.Id == msgId);
            if (m?.Act == null || m.Act.Type != "acad" || m.Act.Done == true) return ResultatFormation.Non("p18.r.offre");
            m.Act.Done = true; m.Read = true;
            var j = Academie().Jeunes.FirstOrDefault(x => x.J.Id == m.Act.Pid); var t = Team(m.Act.From);
            if (j == null || t == null) return ResultatFormation.Non("p18.r.offre");
            if (!oui)
            {
                if (Personnalites.De(j.J).Ambition >= 15) j.J.Mor = Clamp(j.J.Mor - 8, 5, 100);
                return ResultatFormation.Oui(j.J);
            }
            Academie().Jeunes.Remove(j); var p = j.J; p.Ss = new StatsSaison(); p.Pop = PopOf0(p);
            S.Players[p.Id] = p;
            foreach (var oid in t.Roster) if (!p.Chem.ContainsKey(oid)) { p.Chem[oid] = 20; Pl(oid).Chem[p.Id] = 20; }
            if (t.Roster.Count >= 4) { var w = ParNote(t.Roster.Select(Pl), false).FirstOrDefault(); if (w != null) Release(w); }
            Sign(p, t, Ask(p), S.Season + 2); t.Budget -= m.Act.Fee;
            Crediter(m.Act.Fee, $"Vente de {p.Nom}");
            Academie().Formes[p.Id] = S.Season;
            return ResultatFormation.Oui(p);
        }

        /* ---------- la semaine ---------- */

        /// <summary>Appelée à la fin de Weekly : progression, circuit amateur, demandes et offres, puis la détection (Detection.cs).</summary>
        void FormationSemaine()
        {
            if (S.User == null || U() == null) return;
            var e = Academie(); int w = S.Week;
            if (e.LigueSaison != S.Season) LigueCreer(AleaF("ligue", S.Season));
            var h = AleaF("sem", SemAbs);
            // promotion annuelle : sans choix, l'académie garde les meilleurs pour rester à 3 jeunes, les autres vont au classement amateur
            if (e.Candidats.Count > 0 && SemAbs >= e.CandFin)
            {
                foreach (var c in e.Candidats.OrderByDescending(x => x.J.Pot).ThenBy(x => x.J.Id, StringComparer.Ordinal).ToList())
                    if (e.Jeunes.Count < ACAD_MIN) { e.Jeunes.Add(c); c.Arrivee = S.Season; } else VersLeClassement(c);
                e.Candidats.Clear();
            }
            ProgressionAcademie(h);
            if (w >= LIGUE_DEBUT && w <= LIGUE_FIN) JourneeAmateur(h);
            if (w == LIGUE_FIN + 1) FinLigue();
            DemandesJeunes(h);
            if (FenetreMercato && !S.Fired) OffresJeunes(h);
            if (w == 16) AvertirDix9ans();
            DetectionSemaine();
        }

        void ProgressionAcademie(Hasard h)
        {
            var e = Academie(); var pr = PROGRAMMES.TryGetValue(e.Programme, out var x) ? x : PROGRAMMES["equilibre"];
            int f = FormateurNiveau(); double inst = 1 + InstNiv("aca") * .08;
            foreach (var j in e.Jeunes)
            {
                var p = j.J; bool pret = j.Pret != null;
                double ageF = AgeF(p.Age), gapF = Clamp((p.Pot - MoyA(p)) / 3, -.25, 1.3), proF = .6 + p.A[Attr.Pro] / 20 * .8;
                double sf = pret ? .95 : .7 + f / 20.0 * .6;
                for (int k = 0; k < Attr.Nombre; k++)
                {
                    string g = Attr.Groupes[k];
                    double rate = pret ? 2.6 * 1.2 : g == "m" ? pr.m : g == "j" ? pr.j : pr.x;
                    if (pret && g == "x") rate = 1.6 * 1.2;
                    p.A[k] = Clamp(p.A[k] + .02 * rate * ageF * gapF * proF * sf * inst * (.6 + h.Rnd() * .8), 1, 20);
                }
                p.Mor = Clamp(p.Mor + (64 - p.Mor) * .1, 5, 100);
                j.Know = Clamp(j.Know + (pret ? 1 : 2 + f * .2), 0, 100);
            }
        }

        static string NomAmateur(Hasard h)
        {
            string n = h.Pick(SYL1) + h.Pick(SYL2);
            return n + " " + h.Pick(AMA_FIN);
        }

        /// <summary>Nouvelle saison du circuit amateur : l'académie et 7 clubs amateurs inventés (force 44 à 62 environ).</summary>
        void LigueCreer(Hasard h)
        {
            var e = Academie(); e.Ligue.Clear(); e.LigueSaison = S.Season;
            e.Ligue.Add(new EquipeAmateur { Nom = U().Name, Club = true });
            var vus = new HashSet<string> { U().Name };
            while (e.Ligue.Count < LIGUE_TAILLE)
            {
                string n = NomAmateur(h); if (!vus.Add(n)) continue;
                e.Ligue.Add(new EquipeAmateur { Nom = n, Force = RoundJs(Clamp(53 + h.Gauss() * 5, 40, 66)) });
            }
        }

        /// <summary>Force de l'académie : moyenne des 3 meilleurs jeunes présents (35 pour une place vide).</summary>
        public double ForceAcademie()
        {
            var l = Academie().Jeunes.Where(j => j.Pret == null).Select(j => (double)Ovr(j.J)).OrderByDescending(v => v).Take(3).ToList();
            while (l.Count < 3) l.Add(35);
            return l.Average();
        }

        static (int a, int b) Bo5(Hasard h, double fa, double fb)
        {
            double pa = Sig((fa - fb) / 5); int a = 0, b = 0;
            while (a < 3 && b < 3) { if (h.Rnd() < pa) a++; else b++; }
            return (a, b);
        }

        static void Score(EquipeAmateur x, int pour, int contre)
        {
            x.Gp += pour; x.Gc += contre;
            if (pour > contre) { x.V++; x.Pts += 3; } else x.D++;
        }

        void JourneeAmateur(Hasard h)
        {
            var e = Academie(); if (e.Ligue.Count < 2) return;
            var club = e.Ligue.First(x => x.Club); club.Force = ForceAcademie();
            var autres = e.Ligue.Where(x => !x.Club).ToList();
            int jn = S.Week - LIGUE_DEBUT;
            var adv = autres[jn % autres.Count];
            var (a, b) = Bo5(h, club.Force, adv.Force);
            Score(club, a, b); Score(adv, b, a);
            var reste = autres.Where(x => x != adv).ToList();
            reste = reste.Skip(jn % Math.Max(1, reste.Count)).Concat(reste.Take(jn % Math.Max(1, reste.Count))).ToList();
            for (int i = 0; i + 1 < reste.Count; i += 2) { var (c, d) = Bo5(h, reste[i].Force, reste[i + 1].Force); Score(reste[i], c, d); Score(reste[i + 1], d, c); }
            // les trois meilleurs jeunes présents jouent : note de 4 à 10, buts et passes
            var trio = e.Jeunes.Where(j => j.Pret == null).OrderByDescending(j => Ovr(j.J)).ThenBy(j => j.J.Id, StringComparer.Ordinal).Take(3).ToList();
            JeuneAcademie top = null; double best = -1;
            foreach (var j in trio)
            {
                double note = Clamp(6 + (a > b ? .8 : -.4) + (Ovr(j.J) - adv.Force) / 10 + h.Gauss() * .9, 4, 10);
                j.Mj++; if (a > b) j.V++; j.Notes += note;
                j.Buts += (int)Math.Floor(h.Rnd() * (a + 1) * (.6 + (Ovr(j.J) - club.Force) / 30 + (j.J.Role == "FI" ? .4 : 0)));
                j.Passes += (int)Math.Floor(h.Rnd() * (a + 1) * (j.J.Role == "PM" ? .9 : .5));
                // l'expérience du match : un peu de jeu et de mental
                for (int k = 0; k < Attr.Nombre; k++) if (Attr.Groupes[k] != "m") j.J.A[k] = Clamp(j.J.A[k] + .015 * AgeF(j.J.Age) * Clamp((j.J.Pot - MoyA(j.J)) / 3, 0, 1.3), 1, 20);
                if (note > best) { best = note; top = j; }
            }
            e.Matchs.Insert(0, new MatchAmateur { S = S.Season, W = S.Week, Pour = a, Contre = b, Adv = adv.Nom, Meilleur = top?.J.Id });
            if (e.Matchs.Count > MATCHS_MAX) e.Matchs.RemoveRange(MATCHS_MAX, e.Matchs.Count - MATCHS_MAX);
            // un jeune qui éclabousse le circuit fait parler de lui sur Flux (au plus une fois toutes les 4 semaines)
            if (top != null && best >= 8.8 && top.Mj >= 4 && top.NoteMoy >= 7 && SemAbs - e.DerPost >= 4)
            {
                e.DerPost = SemAbs;
                Post("academie.eclosion", h, Fan(h, S.User), "pos", .6, V(("j", top.J.Nom), ("c", U().Name), ("g", NombreJs(top.J.Age))), S.User);
            }
        }

        void FinLigue()
        {
            var cl = ClassementAmateur(); int r = cl.FindIndex(x => x.Club) + 1; if (r <= 0) return;
            var c = cl[r - 1];
            NewsAdd(Langue.TxFr("coeur.p18.ligue.t"), Langue.TxFr("coeur.p18.ligue." + (r == 1 ? 1 : r <= 3 ? 2 : 3), ("r", r), ("v", c.V), ("d", c.D), ("n", cl.Count)));
        }

        /// <summary>P11 : un jeune ambitieux (ambition 15 ou plus, 17 ans ou plus) proche du niveau pro réclame sa promotion (une fois par saison).</summary>
        void DemandesJeunes(Hasard h)
        {
            var u = U(); if (u.Roster.Count == 0) return;
            int seuil = u.Roster.Select(Pl).Where(p => p != null).Min(p => Ovr(p)) - 8;
            foreach (var j in Academie().Jeunes)
            {
                if (j.Pret != null || j.J.Age < 17 || Ovr(j.J) < seuil || SemAbs - j.DerDemande < CAL.Length) continue;
                if (Personnalites.De(j.J).Ambition < 15 || h.Rnd() > .25) continue;
                j.DerDemande = SemAbs; j.J.Mor = Clamp(j.J.Mor - 4, 5, 100);
                NewsAdd(Langue.TxFr("coeur.p18.demande.t", ("j", j.J.Nom)), Langue.TxFr("coeur.p18.demande", ("j", j.J.Nom), ("g", j.J.Age), ("o", Ovr(j.J))));
                return;
            }
        }

        /// <summary>P13 : pendant le mercato, un club plus réputé de la région peut proposer une indemnité pour un jeune qui se montre.</summary>
        void OffresJeunes(Hasard h)
        {
            var e = Academie(); if (SemAbs - e.DerOffre < 3 || h.Rnd() > .2) return;
            var j = e.Jeunes.Where(x => x.J.Age >= 16 && (Ovr(x.J) >= 58 || x.J.Pot >= 17 || (x.Mj >= 6 && x.NoteMoy >= 7.4)))
                .OrderByDescending(x => x.J.Pot).ThenBy(x => x.J.Id, StringComparer.Ordinal).FirstOrDefault();
            if (j == null) return;
            var u = U();
            var clubs = S.Teams.Valeurs().Where(t => t.Id != S.User && t.Region == u.Region && t.Rep > u.Rep && t.Budget > 20000).OrderBy(t => t.Id, StringComparer.Ordinal).ToList();
            var t = h.Pick(clubs); if (t == null) return;
            double fee = RoundJs(Value(j.J) * (1.1 + h.Rnd() * .6) / 500) * 500;
            e.DerOffre = SemAbs;
            NewsAdd(Langue.TxFr("coeur.p18.offre.t", ("c", t.Name), ("j", j.J.Nom)), Langue.TxFr("coeur.p18.offre", ("c", t.Name), ("j", j.J.Nom), ("g", j.J.Age), ("f", Eur(fee))),
                new ActionMessage { Type = "acad", Pid = j.J.Id, From = t.Id, Fee = fee });
        }

        void AvertirDix9ans()
        {
            foreach (var j in Academie().Jeunes.Where(x => x.J.Age >= ACAD_AGE_MAX))
                NewsAdd(Langue.TxFr("coeur.p18.avert.t", ("j", j.J.Nom)), Langue.TxFr("coeur.p18.avert", ("j", j.J.Nom), ("g", j.J.Age)));
        }

        /* ---------- l'intersaison (dans NewSeason, après le vieillissement) ---------- */

        /// <summary>Appelée par NewSeason après le vieillissement et les retraites : éclosions, formation de l'ordinateur, académie, détection.</summary>
        void FormationFinSaison()
        {
            if (S.User == null || U() == null) return;
            var e = Academie();
            EvolutionJeunesMonde();
            FormationIA();
            var h = AleaF("fin", S.Season);
            // les jeunes de l'académie : un an de plus, tendance de la saison, fin des prêts, départs
            foreach (var j in e.Jeunes.ToList())
            {
                var p = j.J; p.Age++; j.Pret = null; j.Mj = 0; j.V = 0; j.Buts = 0; j.Passes = 0; j.Notes = 0; p.Fat = 10; p.Mor = Clamp(p.Mor + (65 - p.Mor) * .5, 5, 100);
                j.Tendance = Evoluer(p, h, QualiteFormation());
                if (j.Tendance == "eclot") j.Know = Clamp(j.Know + 10, 0, 100);
                bool ambitieux = Personnalites.De(p).Ambition >= 15 && j.DerDemande > SemAbs - CAL.Length * 2 && p.Age >= 18;
                if (p.Age > ACAD_AGE_MAX || (ambitieux && h.Rnd() < .5))
                {
                    NewsAdd(Langue.TxFr("coeur.p18.depart.t", ("j", p.Nom)), Langue.TxFr(p.Age > ACAD_AGE_MAX ? "coeur.p18.depart.age" : "coeur.p18.depart.ambition", ("j", p.Nom), ("g", p.Age)));
                    VersLeMonde(j);
                }
            }
            foreach (var c in e.Candidats) VersLeClassement(c);
            e.Candidats.Clear();
            var pep = TirerPepites(h);
            IntakeAcademie(h, pep.acad);
            RevelationFormee(h);
            DetectionFinSaison(pep.regions);
        }

        /// <summary>Promotion annuelle : 2 jeunes (3 avec une académie de niveau 3 ou plus) de 14 à 15 ans à accepter avant la semaine 2.</summary>
        void IntakeAcademie(Hasard h, bool pep)
        {
            var e = Academie(); var u = U();
            int n = 2 + (InstNiv("aca") >= 3 ? 1 : 0);
            for (int i = 0; i < n; i++)
            {
                var j = NouveauJeune(h, u.Region, QualiteIntake(h), h.Rnd() < .7 ? 14 : 15, pep && i == 0);
                if (pep && i == 0) PepiteNee(j.J.Id, j.J.Nom, u.Region, S.User);
                e.Candidats.Add(j);
            }
            e.CandFin = SemAbs + 3;
            NewsAdd(Langue.TxFr("coeur.p18.intake.t"), Langue.TxFr("coeur.p18.intake", ("n", n), ("j", string.Join(", ", e.Candidats.Select(c => c.J.Nom)))));
        }

        /// <summary>Qualité d'un jeune de la promotion annuelle (0 à 1) : réputation, formateur, installation, avec du hasard.</summary>
        double QualiteIntake(Hasard h) => Clamp(.2 + (U()?.Rep ?? 40) / 100 * .2 + FormateurNiveau() / 20.0 * .12 + InstNiv("aca") * .05 + h.Gauss() * .12, .05, .95);

        /// <summary>Un jeune refusé, ou parti de l'académie trop tôt, continue dans le classement amateur.</summary>
        void VersLeClassement(JeuneAcademie j)
        {
            var p = j.J; var d = Academie().Det; S.Names[p.Nom.ToLowerInvariant()] = true;
            d.Ladder.Add(new Prospect
            {
                Id = "y" + d.Nid++, Nom = p.Nom, Reg = p.Region, Nat = p.Nat, Role = p.Role, Age = p.Age, Peak = p.Peak, Pot = p.Pot, Niv = MoyA(p), Graine = (int)(Personnalites.Empreinte(p.Id) % 2000000000) + 1,
                Cote = (int)RoundJs(1000 + MoyA(p) * 80), Ne = S.Season, Pepite = d.Pepites.Any(x => x.Id == p.Id),
            });
        }

        /// <summary>Le trophée de la révélation (P14) revient à un joueur formé au club : article à la une.</summary>
        void RevelationFormee(Hasard h)
        {
            var t = DerniersTrophees(); var r = t?.Revelation; if (r == null || !Academie().Formes.Contient(r.Pid)) return;
            Article("formation", h, true, r.Equipe, ("j", r.Nom), ("c", U().Name), ("g", NombreJs(r.Age)));
        }

        /// <summary>
        /// Éclore, stagner ou décevoir (variance réelle) : le potentiel caché d'un jeune bouge à chaque intersaison.
        /// q = qualité de l'environnement (0 à 1). Rend « eclot », « stagne » ou « decoit ».
        /// </summary>
        internal static string Evoluer(Joueur p, Hasard h, double q) { double pot = p.Pot; var t = EvoluerPot(ref pot, MoyA(p), h, q); p.Pot = pot; return t; }

        internal static string EvoluerPot(ref double pot, double niv, Hasard h, double q)
        {
            // les pépites (potentiel 18,6 ou plus) échappent au retour vers la moyenne : leur sort dépend surtout de la formation
            double surplus = pot >= PEPITE_POT ? 0 : Math.Max(0, pot - DECOIT_SEUIL);
            double eclot = ECLOT + .12 * q, decoit = DECOIT - .08 * q + surplus * DECOIT_PENTE * (1.3 - q);
            double r = h.Rnd(), d;
            string t;
            if (r < eclot) { d = .8 + h.Rnd() * 1.7; t = "eclot"; }
            else if (r < eclot + decoit) { d = -(.8 + h.Rnd() * 1.7); t = "decoit"; }
            else { d = (h.Rnd() - .5) * .6; t = "stagne"; }
            pot = Clamp(pot + d, Math.Max(6, niv), 19.8);
            return t;
        }

        /// <summary>Chances de base d'éclore et de décevoir chaque intersaison ; au-dessus du seuil de potentiel, la déception monte de la pente par point.</summary>
        public const double ECLOT = .12, DECOIT = .16, DECOIT_SEUIL = 13, DECOIT_PENTE = .14;

        /// <summary>Tous les jeunes du monde (20 ans ou moins) : environnement = staff du club (ordinateur), du vôtre, ou faible (agent libre).</summary>
        void EvolutionJeunesMonde()
        {
            var h = AleaF("monde", S.Season);
            double qu = Clamp(.15 + (SkillOf("coach") + FormateurNiveau()) / 40.0 * .45 + InstNiv("ent") * .05, 0, 1);
            foreach (var p in S.Players.Valeurs())
            {
                // après le pic, le plafond s'érode : la place se libère pour les jeunes (renouvellement du monde)
                if (p.Age > p.Peak) p.Pot = Clamp(p.Pot - Math.Min(EROSION_MAX, EROSION * (p.Age - p.Peak)), 6, 20);
                if (p.Age > AGE_EVOLUTION) continue;
                double q = p.Team == null ? .2 : p.Team == S.User ? qu : Clamp((S.Teams[p.Team].StaffQ - 4) / 16, 0, 1);
                Evoluer(p, h, q);
            }
        }

        /// <summary>
        /// Formation simplifiée des clubs de l'ordinateur : chaque intersaison, un club peut lancer un jeune formé chez lui (17 à 18 ans) à la
        /// place de son plus vieux joueur de 27 ans ou plus, qui quitte le club. Plus le staff du club est bon, plus le jeune est doué.
        /// </summary>
        void FormationIA()
        {
            var h = AleaF("ia", S.Season);
            foreach (var t in S.Teams.Valeurs().OrderBy(x => x.Id, StringComparer.Ordinal).ToList())
            {
                if (t.Id == S.User) continue;
                double qa = Clamp((t.StaffQ - 4) / 16, 0, 1);
                if (h.Rnd() > FORMATION_IA + .1 * qa) continue;
                var vieux = t.Roster.Select(Pl).Where(p => p != null && p.Age >= FORMATION_IA_AGE).OrderByDescending(p => p.Age).ThenBy(p => p.Id, StringComparer.Ordinal).FirstOrDefault();
                if (vieux == null) continue;
                var r = Reg(t.Region); double q = Clamp(.3 + qa * .35 + h.Gauss() * .12, .05, .95) * Math.Sqrt(r.Str);
                int age = h.Ri(17, 18);
                var j = NouveauJeune(h, t.Region, q, age, false).J;
                Release(vieux);
                foreach (var oid in t.Roster) if (!j.Chem.ContainsKey(oid)) { j.Chem[oid] = 35; Pl(oid).Chem[j.Id] = 35; }
                S.Players[j.Id] = j; j.Pop = PopOf0(j);
                Sign(j, t, Ask(j), S.Season + 1);
            }
        }

        /// <summary>Part des clubs de l'ordinateur qui lancent un jeune chaque intersaison (+10 % avec le meilleur staff), âge du vétéran remplacé.</summary>
        public const double FORMATION_IA = .65;
        public const int FORMATION_IA_AGE = 26, AGE_EVOLUTION = 21;
        /// <summary>Érosion du potentiel après le pic : 0,25 par saison au-delà du pic, 1 au plus par saison.</summary>
        public const double EROSION = .45, EROSION_MAX = 1.2;
    }
}
