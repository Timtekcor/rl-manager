using System;
using System.Collections.Generic;
using System.Linq;
using Kickdrive.Coeur.Commun;
using Kickdrive.Coeur.Moteur;
using static Kickdrive.Coeur.Commun.Outils;

namespace Kickdrive.Coeur.Carriere
{
    /* =====================================================================================================================
       P21 · Histoire et légendes (#427). Règles chiffrées : docs/GDD.md § 21. Archives des saisons : Archives.cs.
       - Records (joueur, monde, club du joueur, manager) suivis en direct : chaque semaine (LegendesSemaine), à la fin de chaque
         tournoi (LegendesTournoi, depuis ApplyResults) et à chaque transfert (écoute du mercato). Un record d'une saison
         passée qui tombe fait un post Flux (et un article à la une s'il concerne le club du joueur).
       - Carnet de carrière de chaque joueur actif (saisons, passes, arrêts, MVP, note maximale, Majors et Mondiaux gagnés,
         saisons et titres avec le club du joueur) : sert à la note de carrière quand il prend sa retraite.
       - Retraites (LegendeRetraite, dans la boucle de newSeason) : note de carrière sur 100 (titres, trophées, longévité, stats,
         niveau). Les retraites marquantes sont gardées avec un hommage et une citation selon le caractère (P11) ; le Hall of
         Fame accueille au plus HOF_MAX_SAISON joueurs par saison (note ≥ SEUIL_HOF), annoncés par une cérémonie.
       - Anciens joueurs devenus staff (coach, analyste, assistant, recruteur), niveau tiré de leur carrière ; ils arrivent
         libres sur le marché du staff. Légende du club : maillot retiré pour un fidèle du club du joueur.
       - Hasard : générateur dérivé (EtatLegendes.Graine, sujet), jamais H : les tirages du monde ne bougent pas.
       - Taille bornée : carnets des seuls joueurs présents, ANCIENS_MAX retraités marquants (le Hall of Fame est gardé, au plus
         HOF_MAX), ARCHIVES_MAX saisons, VUS_LEG_MAX clés.
       ===================================================================================================================== */

    /// <summary>Un record. Nom : Carriere.NomRecord(Cle) ; valeur : Carriere.ValeurRecord(r). Détenteur : Nom (joueur, club ou
    /// épreuve), NomClub (club ; ville pour le record d'affluence), Detail (club vendeur d'un transfert). Prec* : ancien record.</summary>
    public sealed class RecordLegende
    {
        public string Cle, Cat, Unite, Portee, Pid, Nom, Club, NomClub, Detail, PrecNom, PrecClub;
        public double Val, Prec;
        /// <summary>Saison, semaine et année où il a été établi ; Battu : nombre de fois où il est tombé.</summary>
        public int S, W, Annee, Battu;
        /// <summary>Manches jouées par le détenteur pour l'établir (stats de saison de la scène internationale), 0 sinon.</summary>
        public int Gp;
        /// <summary>Le plus petit gagne (plus jeune vainqueur).</summary>
        public bool Bas;
    }

    /// <summary>Carnet de carrière d'un joueur actif (gardé tant qu'il est dans le monde).</summary>
    public sealed class Carnet
    {
        /// <summary>Sa : saisons jouées suivies ; Pre : saisons estimées avant le suivi (monde de départ, vieille sauvegarde).</summary>
        public int Sa, Pre, As, Sv, Mvp, Pic, Maj, Mon;
        /// <summary>Avec le club du joueur (UClub) : saisons, manches, buts, titres.</summary>
        public int Su, Gu, Bu, Tu;
        /// <summary>Passage en cours (Cur, Stint saisons) et le plus long (BestClub, Best saisons).</summary>
        public int Stint, Best;
        public string Cur, BestClub, UClub;
        /// <summary>Scène internationale (Majors et Mondial, 3c3), base des records de joueur (GDD § 21) : manches, buts, passes, arrêts
        /// et MVP de la saison en cours (remis à zéro en fin de saison), buts internationaux en carrière (depuis le début du suivi).</summary>
        public int IGp, IG, IAs, ISv, IMvp, IGc;
    }

    /// <summary>Un joueur retraité marquant (et peut-être au Hall of Fame). Les noms sont copiés : il survit à sa disparition du monde.</summary>
    public sealed class Legende
    {
        public string Pid, Nom, Role, Region, Nat, Club, NomClub, ClubPrincipal, NomClubPrincipal, Archetype;
        /// <summary>Citation d'adieu : clé leg.cit.&lt;groupe&gt;.&lt;n&gt;, texte Carriere.CitationTexte(l) ({c} = dernier club).</summary>
        public string Citation;
        /// <summary>Reconverti dans le staff : id du membre (S.Staff, tant qu'il existe), rôle (coach, assistant, analyst, scout) et niveau.</summary>
        public string Staff, StaffRole;
        public int StaffNiveau;
        /// <summary>Légende du club : club qui a retiré son maillot (ClubLegende, NomClubLegende) et numéro retiré.</summary>
        public string ClubLegende, NomClubLegende;
        public int Numero;
        /// <summary>Retraite : dernière saison jouée (et son année).</summary>
        public int Retraite, Annee, Age, Saisons, Gp, G, As, Sv, Titres, Majors, Mondiaux, TrMvp, TrRev, TrType, Top10, MeilleurRang, Pic, SaisonsClub;
        /// <summary>Note de carrière sur 100 et ses cinq parts : titres (35), trophées (25), longévité (15), stats (10), niveau (15).</summary>
        public double Note, NTitres, NTrophees, NLongevite, NStats, NNiveau;
        public bool Hof;
    }

    /// <summary>Une promotion du Hall of Fame (cérémonie de fin de saison).</summary>
    public sealed class PromotionHof
    {
        public int Saison, Annee;
        public List<Legende> Intronises = new List<Legende>();
        /// <summary>Les autres retraites marquantes de la saison (hommages).</summary>
        public List<Legende> Retraites = new List<Legende>();
        public bool Vue;
    }

    /// <summary>État de P21 (S.Leg, clé « leg » de la sauvegarde) ; null tant que la carrière n'en a pas eu besoin.</summary>
    public sealed class EtatLegendes
    {
        public long Graine;
        /// <summary>Première saison suivie (les records de cette saison s'installent sans annonce).</summary>
        public int Debut;
        public int SemVue = -99, CeremonieVue;
        /// <summary>Manager : série en cours, séries gagnées, Mondiaux ; saison en cours : séries gagnées et perdues par le club.</summary>
        public int SerieMan, VictMan, MondMan, SaisonV, SaisonD;
        public Ordre<RecordLegende> Records = new Ordre<RecordLegende>();
        public Ordre<Carnet> Carnets = new Ordre<Carnet>();
        /// <summary>Série de victoires en cours de chaque club (absente = 0).</summary>
        public Ordre<int> Series = new Ordre<int>();
        /// <summary>Retraités marquants, le plus récent en tête (Hall of Fame compris).</summary>
        public List<Legende> Anciens = new List<Legende>();
        /// <summary>Archives, la saison la plus récente en tête.</summary>
        public List<ArchiveSaison> Archives = new List<ArchiveSaison>();
        public List<string> Vus = new List<string>();
        /// <summary>Base des records de joueur : 2 = scène internationale (P22, 4e vérification). Une sauvegarde plus ancienne (cumul de
        /// toutes les manches de tous les circuits) perd ses records de joueur, qui se réinstallent sur la nouvelle base.</summary>
        public const int BASE_RECORDS = 2;
        static readonly string[] RECORDS_ANCIENNE_BASE = { "j.buts_saison", "j.passes_saison", "j.arrets_saison", "j.mvp_saison", "j.buts_carriere", "j.titres_carriere", "c.buts_saison" };

        /* ---------- sauvegarde ---------- */
        public static JsonObjet EnJson(EtatLegendes e)
        {
            var o = new JsonObjet();
            o["graine"] = JL.N(e.Graine); o["debut"] = JL.N(e.Debut); o["sem"] = JL.N(e.SemVue); o["cer"] = JL.N(e.CeremonieVue);
            o["sm"] = JL.N(e.SerieMan); o["vm"] = JL.N(e.VictMan); o["mm"] = JL.N(e.MondMan); o["sv"] = JL.N(e.SaisonV); o["sd"] = JL.N(e.SaisonD);
            var r = new JsonObjet(); foreach (var k in e.Records.Cles) r[k] = RecordJson(e.Records[k]); o["rec"] = r;
            var c = new JsonObjet(); foreach (var k in e.Carnets.Cles) c[k] = CarnetJson(e.Carnets[k]); o["car"] = c;
            var s = new JsonObjet(); foreach (var k in e.Series.Cles) s[k] = JL.N(e.Series[k]); o["ser"] = s;
            var a = new JsonTableau(); foreach (var x in e.Anciens) a.Add(LegendeJson(x)); o["anc"] = a;
            var ar = new JsonTableau(); foreach (var x in e.Archives) ar.Add(ArchiveSaison.EnJson(x)); o["arch"] = ar;
            o["vus"] = JL.Textes(e.Vus);
            o["base"] = JL.N(BASE_RECORDS);
            return o;
        }

        public static EtatLegendes DepuisJson(JsonObjet o)
        {
            var e = new EtatLegendes
            {
                Graine = (long)JL.Nb(o, "graine"), Debut = JL.Ent(o, "debut"), SemVue = JL.Ent(o, "sem", -99), CeremonieVue = JL.Ent(o, "cer"),
                SerieMan = JL.Ent(o, "sm"), VictMan = JL.Ent(o, "vm"), MondMan = JL.Ent(o, "mm"), SaisonV = JL.Ent(o, "sv"), SaisonD = JL.Ent(o, "sd"),
            };
            if (JL.Obj(o, "rec") is JsonObjet r) foreach (var k in r.Cles) if (r.Get(k) is JsonObjet x) e.Records[k] = LireRecord(x);
            if (JL.Obj(o, "car") is JsonObjet c) foreach (var k in c.Cles) if (c.Get(k) is JsonTableau x) e.Carnets[k] = LireCarnet(x);
            if (JL.Obj(o, "ser") is JsonObjet s) foreach (var k in s.Cles) e.Series[k] = JL.Ent(s, k);
            foreach (var x in JL.Tab(o, "anc")) e.Anciens.Add(LireLegende(x));
            foreach (var x in JL.Tab(o, "arch")) e.Archives.Add(ArchiveSaison.DepuisJson(x));
            e.Vus = JL.ListeTextes(o, "vus");
            if (JL.Ent(o, "base") < BASE_RECORDS)
                foreach (var k in e.Records.Cles.ToList())
                    if (RECORDS_ANCIENNE_BASE.Contains(k.Split('@')[0])) e.Records.Retirer(k);
            return e;
        }

        static JsonObjet RecordJson(RecordLegende r)
        {
            var o = new JsonObjet();
            JL.T(o, "cle", r.Cle); JL.T(o, "cat", r.Cat); JL.T(o, "u", r.Unite); JL.T(o, "po", r.Portee); JL.T(o, "pid", r.Pid); JL.T(o, "nom", r.Nom);
            JL.T(o, "club", r.Club); JL.T(o, "nc", r.NomClub); JL.T(o, "det", r.Detail); JL.T(o, "pn", r.PrecNom); JL.T(o, "pc", r.PrecClub);
            o["v"] = JL.N(r.Val); o["p"] = JL.N(r.Prec); o["s"] = JL.N(r.S); o["w"] = JL.N(r.W); o["an"] = JL.N(r.Annee); o["b"] = JL.N(r.Battu);
            if (r.Bas) o["bas"] = JsonNoeud.De(true);
            if (r.Gp > 0) o["gp"] = JL.N(r.Gp);
            return o;
        }

        static RecordLegende LireRecord(JsonObjet o) => new RecordLegende
        {
            Cle = JL.Txt(o, "cle"), Cat = JL.Txt(o, "cat"), Unite = JL.Txt(o, "u"), Portee = JL.Txt(o, "po"), Pid = JL.Txt(o, "pid"), Nom = JL.Txt(o, "nom"),
            Club = JL.Txt(o, "club"), NomClub = JL.Txt(o, "nc"), Detail = JL.Txt(o, "det"), PrecNom = JL.Txt(o, "pn"), PrecClub = JL.Txt(o, "pc"),
            Val = JL.Nb(o, "v"), Prec = JL.Nb(o, "p"), S = JL.Ent(o, "s"), W = JL.Ent(o, "w"), Annee = JL.Ent(o, "an"), Battu = JL.Ent(o, "b"), Bas = JL.Vrai(o, "bas"), Gp = JL.Ent(o, "gp"),
        };

        /// <summary>Carnet en tableau compact : 15 nombres, 3 textes, puis les 6 nombres de la scène internationale.</summary>
        static JsonTableau CarnetJson(Carnet c)
        {
            var t = new JsonTableau();
            foreach (var v in new[] { c.Sa, c.Pre, c.As, c.Sv, c.Mvp, c.Pic, c.Maj, c.Mon, c.Su, c.Gu, c.Bu, c.Tu, c.Stint, c.Best, 0 }) t.Add(JL.N(v));
            t.Add(JsonNoeud.De(c.Cur)); t.Add(JsonNoeud.De(c.BestClub)); t.Add(JsonNoeud.De(c.UClub));
            foreach (var v in new[] { c.IGp, c.IG, c.IAs, c.ISv, c.IMvp, c.IGc }) t.Add(JL.N(v));
            return t;
        }

        static Carnet LireCarnet(JsonTableau t)
        {
            var l = t.Elements.ToList();
            int I(int i) => i < l.Count && l[i] is JsonNombre n ? (int)n.V : 0;
            string S(int i) => i < l.Count && l[i] is JsonTexte x ? x.V : null;
            return new Carnet
            {
                Sa = I(0), Pre = I(1), As = I(2), Sv = I(3), Mvp = I(4), Pic = I(5), Maj = I(6), Mon = I(7), Su = I(8), Gu = I(9), Bu = I(10), Tu = I(11), Stint = I(12), Best = I(13),
                Cur = S(15), BestClub = S(16), UClub = S(17),
                IGp = I(18), IG = I(19), IAs = I(20), ISv = I(21), IMvp = I(22), IGc = I(23),
            };
        }

        static readonly string[] CHAMPS_LEG = { "ret", "an", "age", "sa", "gp", "g", "as", "sv", "ti", "maj", "mon", "mvp", "rev", "typ", "top", "rang", "pic", "sc", "num", "sn" };

        static JsonObjet LegendeJson(Legende l)
        {
            var o = new JsonObjet();
            JL.T(o, "pid", l.Pid); JL.T(o, "nom", l.Nom); JL.T(o, "role", l.Role); JL.T(o, "reg", l.Region); JL.T(o, "nat", l.Nat); JL.T(o, "club", l.Club); JL.T(o, "nc", l.NomClub);
            JL.T(o, "cp", l.ClubPrincipal); JL.T(o, "ncp", l.NomClubPrincipal); JL.T(o, "arch", l.Archetype); JL.T(o, "cit", l.Citation);
            JL.T(o, "st", l.Staff); JL.T(o, "sr", l.StaffRole); JL.T(o, "cl", l.ClubLegende); JL.T(o, "ncl", l.NomClubLegende);
            int[] v = { l.Retraite, l.Annee, l.Age, l.Saisons, l.Gp, l.G, l.As, l.Sv, l.Titres, l.Majors, l.Mondiaux, l.TrMvp, l.TrRev, l.TrType, l.Top10, l.MeilleurRang, l.Pic, l.SaisonsClub, l.Numero, l.StaffNiveau };
            for (int i = 0; i < v.Length; i++) if (v[i] != 0) o[CHAMPS_LEG[i]] = JL.N(v[i]);
            o["note"] = JL.N(l.Note); o["n1"] = JL.N(l.NTitres); o["n2"] = JL.N(l.NTrophees); o["n3"] = JL.N(l.NLongevite); o["n4"] = JL.N(l.NStats); o["n5"] = JL.N(l.NNiveau);
            if (l.Hof) o["hof"] = JsonNoeud.De(true);
            return o;
        }

        static Legende LireLegende(JsonObjet o)
        {
            int I(int i) => JL.Ent(o, CHAMPS_LEG[i]);
            return new Legende
            {
                Pid = JL.Txt(o, "pid"), Nom = JL.Txt(o, "nom"), Role = JL.Txt(o, "role"), Region = JL.Txt(o, "reg"), Nat = JL.Txt(o, "nat"), Club = JL.Txt(o, "club"), NomClub = JL.Txt(o, "nc"),
                ClubPrincipal = JL.Txt(o, "cp"), NomClubPrincipal = JL.Txt(o, "ncp"), Archetype = JL.Txt(o, "arch"), Citation = JL.Txt(o, "cit"),
                Staff = JL.Txt(o, "st"), StaffRole = JL.Txt(o, "sr"), ClubLegende = JL.Txt(o, "cl"), NomClubLegende = JL.Txt(o, "ncl"),
                Retraite = I(0), Annee = I(1), Age = I(2), Saisons = I(3), Gp = I(4), G = I(5), As = I(6), Sv = I(7), Titres = I(8), Majors = I(9), Mondiaux = I(10),
                TrMvp = I(11), TrRev = I(12), TrType = I(13), Top10 = I(14), MeilleurRang = I(15), Pic = I(16), SaisonsClub = I(17), Numero = I(18), StaffNiveau = I(19),
                Note = JL.Nb(o, "note"), NTitres = JL.Nb(o, "n1"), NTrophees = JL.Nb(o, "n2"), NLongevite = JL.Nb(o, "n3"), NStats = JL.Nb(o, "n4"), NNiveau = JL.Nb(o, "n5"),
                Hof = JL.Vrai(o, "hof"),
            };
        }
    }

    /// <summary>Écoute du mercato par les légendes : record de transfert (monde) et records d'achat et de vente du club.</summary>
    public sealed class LegendesMercato : IEcouteMercato
    {
        readonly Carriere C;
        public LegendesMercato(Carriere c) { C = c; }
        public void Rumeur(RumeurMercato r) { }
        public void Transfert(LigneJournal l, AnnonceOfficielle a) => C.LegendesTransfert(l);
    }

    public sealed partial class Carriere
    {
        /* ---------- réglages (GDD § 21) ---------- */
        public const int HOF_MAX_SAISON = 4, HOF_MAX = 200, ANCIENS_MAX = 40, ARCHIVES_MAX = 60, VUS_LEG_MAX = 60;
        public const int STAFF_PAR_SAISON = 3, STAFF_ANCIENS_LIBRES = 8, STAFF_AGE_MAX = 40, RETRAITES_ANNONCEES = 3;
        /// <summary>Légende du club : au moins 3 saisons au club, et un titre avec lui, 90 manches ou le Hall of Fame.</summary>
        public const int LEGENDE_CLUB_SAISONS = 3, LEGENDE_CLUB_GP = 90;
        /// <summary>Note de carrière : Hall of Fame, retraite marquante (hommage gardé), reconversion dans le staff possible.</summary>
        public const double SEUIL_HOF = 50, SEUIL_MARQUANTE = 24, SEUIL_STAFF = 20;

        /// <summary>Les records suivis : clé, catégorie (joueur, monde, club, manager), unité (texte leg.u.*), le plus petit gagne.</summary>
        public static readonly (string cle, string cat, string unite, bool bas)[] RECORDS =
        {
            ("j.buts_saison", "joueur", "buts", false), ("j.passes_saison", "joueur", "passes", false), ("j.arrets_saison", "joueur", "arrets", false),
            ("j.mvp_saison", "joueur", "mvp", false), ("j.buts_carriere", "joueur", "buts", false), ("j.titres_carriere", "joueur", "titres", false),
            ("j.trophees_mvp", "joueur", "trophees", false), ("j.jeune_vainqueur", "joueur", "ans", true), ("j.note", "joueur", "note", false),
            ("w.serie", "monde", "series", false), ("w.mondiaux", "monde", "titres", false), ("w.transfert", "monde", "eur", false),
            ("w.public", "monde", "public", false), ("w.points", "monde", "pts", false),
            ("c.buts_saison", "club", "buts", false), ("c.serie", "club", "series", false), ("c.titres_saison", "club", "titres", false),
            ("c.points", "club", "pts", false), ("c.achat", "club", "eur", false), ("c.vente", "club", "eur", false),
            ("m.titres", "manager", "titres", false), ("m.mondiaux", "manager", "titres", false), ("m.serie", "manager", "series", false),
            ("m.victoires", "manager", "series", false), ("m.meilleur_manager", "manager", "trophees", false),
        };
        public static readonly string[] CATEGORIES_RECORDS = { "joueur", "monde", "club", "manager" };

        /// <summary>Retraités de la saison en cours de traitement (entre LegendeRetraite et LegendesNouvelleSaison, jamais sauvegardé).</summary>
        readonly List<(Legende l, Carnet c, Caractere k, double[] a)> retraitesSaison = new List<(Legende, Carnet, Caractere, double[])>();

        /* ---------- état ---------- */
        /// <summary>État des légendes, créé au besoin ; une sauvegarde plus ancienne reconstruit ce qu'elle peut (archives, records).</summary>
        public EtatLegendes Legendes()
        {
            if (S.Leg == null)
            {
                S.Leg = new EtatLegendes { Graine = (S.Seed ?? H.Graine) % 2147483629 + 7, Debut = S.Season };
                if (S.Season > 1) Reconstruire(S.Leg);
            }
            return S.Leg;
        }

        Hasard AleaLeg(params object[] sels)
        {
            uint x = Personnalites.Empreinte(Legendes().Graine + "|leg|" + string.Join("|", sels));
            var h = new Hasard(x % 2147483646 + 1); h.Rnd();
            return h;
        }

        void VuLeg(string cle) { var L = Legendes(); L.Vus.Add(cle); if (L.Vus.Count > VUS_LEG_MAX) L.Vus.RemoveRange(0, L.Vus.Count - VUS_LEG_MAX); }
        bool DejaVuLeg(string cle) => Legendes().Vus.Contains(cle);

        static (string cle, string cat, string unite, bool bas) DefRecord(string cle) { foreach (var d in RECORDS) if (d.cle == cle) return d; return (cle, "monde", "nb", false); }

        Carnet CarnetDe(Joueur p, bool creer)
        {
            var L = Legendes();
            if (L.Carnets.Essayer(p.Id, out var c)) return c;
            if (!creer) return null;
            c = new Carnet { Pre = S.Season <= L.Debut ? Math.Max(0, p.Age - 19) : 0, Pic = Ovr(p) };
            L.Carnets[p.Id] = c;
            return c;
        }

        /// <summary>Carnet de carrière d'un joueur actif (null s'il n'a pas encore de saison suivie).</summary>
        public Carnet Carnet(string pid) => S.Leg?.Carnets.Ou(pid);

        /* ---------- records ---------- */
        /// <summary>Propose une valeur pour un record ; vrai s'il tombe (ou s'installe). Un record d'une saison passée battu par un autre
        /// détenteur est annoncé (post Flux, article à la une si le club du joueur est concerné), une fois par détenteur et par saison.</summary>
        bool Proposer(string cle, double val, string pid, string nom, string club, bool annoncer, string portee = null, string detail = null, string nomClub = null, int gp = 0)
        {
            var d = DefRecord(cle); var L = Legendes();
            if (!d.bas && val <= 0) return false;
            if (d.bas && val <= 0) return false;
            string k = portee == null ? cle : cle + "@" + portee;
            var r = L.Records.Ou(k);
            bool meme = r != null && (pid != null ? r.Pid == pid : r.Club == club && r.Nom == nom);
            if (r != null && (d.bas ? val >= r.Val : val <= r.Val)) return false;
            string nc = nomClub ?? Team(club)?.Name;
            if (meme && r.S == S.Season)
            {
                r.Val = val; r.W = Math.Min(S.Week, CAL.Length - 1); r.NomClub = nc ?? r.NomClub; r.Club = club ?? r.Club; r.Detail = detail ?? r.Detail; r.Gp = gp;
                return true;
            }
            var n = new RecordLegende
            {
                Cle = cle, Cat = d.cat, Unite = d.unite, Bas = d.bas, Portee = portee, Pid = pid, Nom = nom, Club = club, NomClub = nc, Detail = detail, Gp = gp,
                Val = val, S = S.Season, W = Math.Min(S.Week, CAL.Length - 1), Annee = S.Year,
                Prec = r?.Val ?? 0, PrecNom = r?.Nom, PrecClub = r?.NomClub, Battu = r == null ? 0 : r.Battu + 1,
            };
            // même détenteur, ou record pris cette saison à quelqu'un qui ne l'avait que depuis quelques semaines (dépassements en cours de
            // saison, suivis chaque semaine) : l'ancien record reste celui d'avant la saison, et il n'est battu qu'une fois
            if (r != null && (meme || r.S == S.Season)) { n.Prec = r.Prec; n.PrecNom = r.PrecNom; n.PrecClub = r.PrecClub; n.Battu = r.Battu; }
            L.Records[k] = n;
            string vu = "rec|" + k + "|" + (pid ?? club ?? nom) + "|" + S.Season;
            if (annoncer && n.PrecNom != null && n.Battu > 0 && !meme && S.Season > L.Debut && PresseActive && !DejaVuLeg(vu)) { VuLeg(vu); AnnoncerRecord(n); }
            return true;
        }

        /// <summary>Valeur affichable (nombre ou montant), la même dans les deux langues.</summary>
        static string ValeurBrute(RecordLegende r) => r.Unite == "eur" ? Eur(r.Val) : r.Unite == "public" ? Milliers((long)r.Val) : NombreJs(r.Val);

        void AnnoncerRecord(RecordLegende r)
        {
            var h = AleaLeg("rec", r.Cle, r.Portee ?? "", r.Pid ?? r.Club ?? "", SemAbs);
            string t = Langue.TxFr("coeur.leg.rec." + r.Cle);
            var vals = V(("t", t), ("j", r.Nom), ("c", r.NomClub ?? Langue.TxFr("coeur.presse.libre")), ("v", ValeurBrute(r)), ("p", r.PrecNom ?? "—"), ("w", NombreJs(r.Prec)));
            bool nous = r.Club == S.User || r.Portee == S.User;
            if (r.Cat == "club") { PostLeg("record.fan", VARIANTES_LEG, h, Fan(h, S.User), "pos", 1.5, vals, S.User); return; }
            PostLeg("record.media", VARIANTES_LEG, h, DeMedia(MediaAuHasard(h)), "pos", 3, vals, r.Club);
            if (nous) ArticleLeg("record", 4, h, true, S.User, ("t", t), ("j", r.Nom), ("c", r.NomClub), ("v", ValeurBrute(r)));
        }

        /// <summary>Records d'une catégorie (joueur, monde, club, manager), dans l'ordre de RECORDS. Club : celui du joueur (ou club).</summary>
        public List<RecordLegende> Records(string cat, string club = null)
        {
            var L = Legendes(); club = club ?? S.User; var l = new List<RecordLegende>();
            foreach (var d in RECORDS)
            {
                if (d.cat != cat) continue;
                var r = L.Records.Ou(cat == "club" ? d.cle + "@" + club : d.cle);
                if (r != null) l.Add(r);
            }
            return l;
        }

        /// <summary>Un record (clé de RECORDS ; club pour un record du club), null s'il n'est pas encore établi.</summary>
        public RecordLegende Record(string cle, string club = null) => Legendes().Records.Ou(DefRecord(cle).cat == "club" ? cle + "@" + (club ?? S.User) : cle);

        /// <summary>Record qui appartient au club du joueur : record du club, record du manager, ou record détenu par le club ou un de ses joueurs.</summary>
        public bool RecordDuClub(RecordLegende r) => r != null && (r.Portee == S.User || r.Cat == "manager" || r.Club == S.User);

        /// <summary>Les derniers records tombés (pas ceux qui se sont installés), le plus récent en tête.</summary>
        public List<RecordLegende> RecordsRecents(int max = 10) =>
            Legendes().Records.Valeurs().Where(r => r.Battu > 0 && (r.Portee == null || r.Portee == S.User)).OrderByDescending(r => r.S).ThenByDescending(r => r.W).ThenBy(r => r.Cle, StringComparer.Ordinal).Take(max).ToList();

        /// <summary>Nom d'un record dans la langue choisie.</summary>
        public static string NomRecord(string cle) => Langue.Tx("coeur.leg.rec." + cle);
        /// <summary>Valeur d'un record avec son unité, dans la langue choisie (« 41 buts », « 17 ans », « 250 000 € »).</summary>
        public static string ValeurRecord(RecordLegende r) => r == null ? "" : Langue.Tx("leg.u." + r.Unite, ("v", ValeurBrute(r)));
        /// <summary>Contexte d'un record de saison (« en 58 manches · 1,53 par manche »), vide s'il n'a pas de manches.</summary>
        public static string MancheRecord(RecordLegende r) => r == null || r.Gp <= 0 ? "" : Langue.Tx("leg.manches", ("n", r.Gp), ("m", Langue.Nombre(r.Val / r.Gp, 2)));

        /// <summary>Chaque semaine (fin de Advance) : records de saison et de carrière en direct.</summary>
        void LegendesSemaine()
        {
            if (S.User == null || U() == null) return;
            var L = Legendes(); int w = SemAbs;
            if (L.SemVue == w) return;
            L.SemVue = w;
            foreach (var k in L.Carnets.Cles.ToList()) if (!S.Players.Contient(k)) L.Carnets.Retirer(k);
            RecordsDuMoment(true);
        }

        void RecordsDuMoment(bool annoncer)
        {
            var actifs = S.Players.Valeurs().Where(p => p.Team != null && S.Teams.Contient(p.Team)).OrderBy(p => p.Id, StringComparer.Ordinal).ToList();
            void Meilleur(string cle, Func<Joueur, double> f, IEnumerable<Joueur> l, string portee = null, Func<Joueur, int> gp = null)
            {
                Joueur b = null; double bv = 0;
                foreach (var p in l) { double v = f(p); if (v > bv) { bv = v; b = p; } }
                if (b != null) Proposer(cle, bv, b.Id, b.Nom, b.Team, annoncer, portee, null, null, gp?.Invoke(b) ?? 0);
            }
            // stats de joueur : scène internationale seulement (Majors et Mondial, 3c3) ; titres : Majors et Mondiaux (GDD § 21)
            Carnet K(Joueur p) => Legendes().Carnets.Ou(p.Id);
            // avec les manches jouées : « 89 buts en 58 manches » se lit (1,5 par manche), « 89 buts » seul paraît énorme (5e vérification)
            int Gp(Joueur p) => K(p)?.IGp ?? 0;
            Meilleur("j.buts_saison", p => K(p)?.IG ?? 0, actifs, null, Gp); Meilleur("j.passes_saison", p => K(p)?.IAs ?? 0, actifs, null, Gp);
            Meilleur("j.arrets_saison", p => K(p)?.ISv ?? 0, actifs, null, Gp); Meilleur("j.mvp_saison", p => K(p)?.IMvp ?? 0, actifs, null, Gp);
            Meilleur("j.buts_carriere", p => K(p)?.IGc ?? 0, actifs); Meilleur("j.titres_carriere", p => (K(p)?.Maj ?? 0) + (K(p)?.Mon ?? 0), actifs);
            Meilleur("j.note", p => Ovr(p), actifs);
            var u = U();
            Meilleur("c.buts_saison", p => K(p)?.IG ?? 0, actifs.Where(p => p.Team == S.User), S.User, Gp);
            Proposer("c.points", u.Pts.Ss, null, u.Name, u.Id, annoncer, S.User);
            Proposer("c.titres_saison", S.Hist.Count(x => x.S == S.Season && x.Place == 1), null, u.Name, u.Id, annoncer, S.User);
            var top = S.Teams.Valeurs().OrderByDescending(t => t.Pts.Ss).ThenBy(t => t.Id, StringComparer.Ordinal).FirstOrDefault();
            if (top != null) Proposer("w.points", top.Pts.Ss, null, top.Name, top.Id, annoncer);
            if (S.Circuit != null)
                foreach (var ep in S.Circuit.Epreuves.OrderBy(x => x.Cle, StringComparer.Ordinal))
                    Proposer("w.public", ep.Public, null, ep.Nom, ep.Vainqueur, false, null, null, ep.Ville != null ? NomVille(ep.Ville) : null);
            Proposer("m.titres", S.Troph.Count, null, S.Man, u.Id, false);
        }

        /// <summary>Après chaque manche officielle (MoteurMatch.ApresManche) : stats de la scène internationale (Majors et Mondial, 3c3)
        /// dans le carnet de chaque joueur. Les Opens régionaux, le 2c2, le 1c1 et la Coupe des nations (moteur à part) n'y entrent pas.</summary>
        void LegendesManche(Manche g, ContexteMatch ctx)
        {
            if (g == null || ctx == null || !ctx.Lan || ctx.N != 3 || S?.User == null || S.Event == null || IsOpen(S.Event.Type)) return;
            foreach (var sd in g.S)
                foreach (var x in sd.Pl.Concat(sd.Sortis))
                {
                    if (x.P == null || !S.Players.Contient(x.P.Id)) continue;
                    var c = CarnetDe(x.P, true);
                    c.IGp++; c.IG += x.St.G; c.IAs += x.St.As; c.ISv += x.St.Sv; c.IGc += x.St.G;
                    if (g.Mvp == x) c.IMvp++;
                }
        }

        /// <summary>Fin d'un tournoi (ApplyResults) : séries de victoires, Majors et Mondiaux des joueurs, plus jeune vainqueur.</summary>
        void LegendesTournoi(Tableau br, string type, Ordre<int> pls)
        {
            if (S.User == null || br == null || U() == null) return;
            var L = Legendes();
            foreach (var r in br.Rounds)
                foreach (var m in r)
                {
                    if (m.W == null) continue;
                    string lo = m.W == m.A ? m.B : m.A;
                    int s = L.Series.Ou(m.W, 0) + 1; L.Series[m.W] = s; if (lo != null) L.Series.Retirer(lo);
                    Proposer("w.serie", s, null, Team(m.W)?.Name, m.W, true);
                    if (m.W == S.User)
                    {
                        L.SerieMan++; L.VictMan++; L.SaisonV++;
                        Proposer("c.serie", s, null, U().Name, S.User, true, S.User);
                        Proposer("m.serie", L.SerieMan, null, S.Man, S.User, false); Proposer("m.victoires", L.VictMan, null, S.Man, S.User, false);
                    }
                    else if (lo == S.User) { L.SerieMan = 0; L.SaisonD++; }
                }
            string w = pls.Cles.FirstOrDefault(k => pls[k] == 1); var tw = Team(w);
            if (tw == null) return;
            bool grand = type == "major" || type == "worlds";
            Joueur jeune = null;
            foreach (var pid in tw.Starters)
            {
                var p = Pl(pid); if (p == null) continue;
                var c = CarnetDe(p, true);
                if (type == "major") c.Maj++; else if (type == "worlds") c.Mon++;
                if (w == S.User) { ClubDuCarnet(c); c.Tu++; }
                if (grand && (jeune == null || p.Age < jeune.Age)) jeune = p;
            }
            if (jeune != null) Proposer("j.jeune_vainqueur", jeune.Age, jeune.Id, jeune.Nom, w, true);
            if (type == "worlds" && w == S.User) { L.MondMan++; Proposer("m.mondiaux", L.MondMan, null, S.Man, S.User, false); }
        }

        /// <summary>Le carnet compte les saisons avec le club actuel du joueur : il repart de zéro si le manager a changé de club.</summary>
        void ClubDuCarnet(Carnet c) { if (c.UClub != S.User) { c.UClub = S.User; c.Su = c.Gu = c.Bu = c.Tu = 0; } }

        /// <summary>Un transfert du journal du mercato (écoute LegendesMercato).</summary>
        internal void LegendesTransfert(LigneJournal l)
        {
            if (S.User == null || l == null || l.Fee <= 0 || l.Type == "prolong") return;
            string de = Team(l.De)?.Name;
            Proposer("w.transfert", l.Fee, l.Pid, l.Joueur, l.Vers, true, null, de);
            if (l.Vers == S.User) Proposer("c.achat", l.Fee, l.Pid, l.Joueur, l.Vers, true, S.User, de);
            if (l.De == S.User) Proposer("c.vente", l.Fee, l.Pid, l.Joueur, l.Vers, true, S.User, de);
        }

        /* ---------- fin de saison ---------- */
        /// <summary>Début de newSeason (après les trophées du circuit, avant la remise à zéro des points et des stats) :
        /// carnets, records de la saison, archives.</summary>
        void LegendesFinSaison()
        {
            if (S.User == null || U() == null) return;
            var L = Legendes();
            foreach (var p in S.Players.Valeurs())
            {
                if (p.Ss == null || p.Ss.Gp == 0) continue;
                var c = CarnetDe(p, true);
                c.Sa++; c.As += p.Ss.As; c.Sv += p.Ss.Sv; c.Mvp += p.Ss.Mvp; c.Pic = Math.Max(c.Pic, Ovr(p));
                if (p.Team != null)
                {
                    if (c.Cur == p.Team) c.Stint++; else { c.Cur = p.Team; c.Stint = 1; }
                    if (c.Stint > c.Best) { c.Best = c.Stint; c.BestClub = p.Team; }
                }
                if (p.Team == S.User) { ClubDuCarnet(c); c.Su++; c.Gu += p.Ss.Gp; c.Bu += p.Ss.G; }
            }
            RecordsDuMoment(true);
            RecordsDuPalmares(true);
            ArchiverSaison();
            L.SaisonV = L.SaisonD = 0;
            foreach (var c in L.Carnets.Valeurs()) c.IGp = c.IG = c.IAs = c.ISv = c.IMvp = 0;
        }

        /// <summary>Records tirés du palmarès du circuit : trophées de MVP (joueur), titres mondiaux (club), meilleur manager.</summary>
        void RecordsDuPalmares(bool annoncer)
        {
            if (S.Circuit == null) return;
            var pal = S.Circuit.Palmares;
            var mvp = pal.Where(t => t.Mvp != null).GroupBy(t => t.Mvp.Pid).Select(g => (g.First().Mvp, n: g.Count(), s: g.Min(x => x.Saison))).OrderByDescending(x => x.n).ThenBy(x => x.s).FirstOrDefault();
            if (mvp.Mvp != null) Proposer("j.trophees_mvp", mvp.n, mvp.Mvp.Pid, mvp.Mvp.Nom, mvp.Mvp.Equipe, annoncer, null, null, mvp.Mvp.NomEquipe);
            var ch = pal.Where(t => t.Champion != null).GroupBy(t => t.Champion).Select(g => (id: g.Key, nom: g.First().ChampionNom, n: g.Count(), s: g.Min(x => x.Saison))).OrderByDescending(x => x.n).ThenBy(x => x.s).FirstOrDefault();
            if (ch.id != null) Proposer("w.mondiaux", ch.n, null, Team(ch.id)?.Name ?? ch.nom, ch.id, annoncer);
            int mm = pal.Count(t => t.Manager != null && t.Manager.EstJoueur);
            if (mm > 0) Proposer("m.meilleur_manager", mm, null, S.Man, S.User, false);
        }

        /* ---------- note de carrière ---------- */
        /// <summary>Note de carrière sur 100 (GDD § 21) : remplit les parts de l. Titres 35 (Mondial 10, Major 5, autre titre 0,5 jusqu'à 12),
        /// trophées 25, longévité 15 (2,5 par saison au-delà de 6), stats 10 (volume de manches et production par manche), niveau 15 (note maximale au-delà de 78).</summary>
        public static void NoterCarriere(Legende l)
        {
            int autres = Math.Max(0, l.Titres - l.Majors - l.Mondiaux);
            l.NTitres = Arr(Math.Min(35, l.Mondiaux * 10 + l.Majors * 5 + Math.Min(12, autres * .5)));
            l.NTrophees = Arr(Math.Min(25, l.TrMvp * 10 + l.TrRev * 3 + l.TrType * 4 + l.Top10 * 1.5 + (l.MeilleurRang == 1 ? 2 : l.MeilleurRang > 0 && l.MeilleurRang <= 3 ? 1 : 0)));
            l.NLongevite = Arr(Clamp((l.Saisons - 6) * 2.5, 0, 15));
            double prod = l.Gp > 0 ? (l.G + l.As * .75 + l.Sv * .6) / l.Gp : 0;
            l.NStats = Arr(Clamp(l.Gp / 200.0, 0, 6) + Clamp((prod - 1.5) * 8, 0, 4));
            l.NNiveau = Arr(Clamp((l.Pic - 78) * .75, 0, 15));
            l.Note = Arr(l.NTitres + l.NTrophees + l.NLongevite + l.NStats + l.NNiveau);
        }

        static double Arr(double v) => RoundJs(v * 10) / 10;

        /// <summary>Fiche de carrière d'un joueur (actif ou au moment de sa retraite) : stats, titres, trophées du palmarès, note.</summary>
        public Legende FicheCarriere(Joueur p)
        {
            var c = Legendes().Carnets.Ou(p.Id);
            int sa = (c?.Sa ?? 0) + (c?.Pre ?? Math.Max(0, p.Age - 19));
            var l = new Legende
            {
                Pid = p.Id, Nom = p.Nom, Role = p.Role, Region = p.Region, Nat = p.Nat, Club = p.Team, NomClub = Team(p.Team)?.Name, Age = p.Age,
                Saisons = Math.Max(1, sa), Gp = p.Car.Gp, G = p.Car.G, As = c?.As ?? 0, Sv = c?.Sv ?? 0, Titres = p.Car.T, Majors = c?.Maj ?? 0, Mondiaux = c?.Mon ?? 0,
                Pic = Math.Max(c?.Pic ?? 0, Ovr(p)), SaisonsClub = c != null && c.UClub == S.User ? c.Su : 0,
                Archetype = Personnalites.De(p).Archetype,
            };
            string cp = c?.BestClub ?? p.Team; l.ClubPrincipal = cp; l.NomClubPrincipal = Team(cp)?.Name;
            if (S.Circuit != null)
                foreach (var t in S.Circuit.Palmares)
                {
                    if (t.Mvp?.Pid == p.Id) l.TrMvp++;
                    if (t.Revelation?.Pid == p.Id) l.TrRev++;
                    if (t.EquipeType.Any(j => j?.Pid == p.Id)) l.TrType++;
                    var j10 = t.Top10.FirstOrDefault(j => j?.Pid == p.Id);
                    if (j10 != null) { l.Top10++; if (l.MeilleurRang == 0 || j10.Rang < l.MeilleurRang) l.MeilleurRang = j10.Rang; }
                }
            NoterCarriere(l);
            return l;
        }

        /// <summary>Note de carrière d'un joueur encore actif (pour sa fiche : « en route pour le Hall of Fame » au-dessus de SEUIL_HOF).</summary>
        public double NoteCarriere(Joueur p) => p == null ? 0 : FicheCarriere(p).Note;

        /// <summary>Groupe de citation d'adieu selon le caractère (P11).</summary>
        public static string GroupeAdieu(string arch)
        {
            switch (arch)
            {
                case "gagneur": case "ambitieux": return "gagneur";
                case "star_capricieuse": return "star";
                case "leader_calme": case "leader_volcanique": return "leader";
                case "fidele": return "fidele";
                case "mercenaire": return "mercenaire";
                case "tete_brulee": return "feu";
                case "pro": case "imperturbable": return "pro";
                default: return "discret";
            }
        }
        public const int VARIANTES_ADIEU = 3;

        /// <summary>Dans la boucle de newSeason, juste avant qu'un joueur parte à la retraite (il est encore dans son club).</summary>
        void LegendeRetraite(Joueur p)
        {
            if (S.User == null || U() == null) return;
            var c = Legendes().Carnets.Ou(p.Id);
            var l = FicheCarriere(p);
            l.Retraite = S.Season - 1; l.Annee = S.Year - 1;
            var k = Personnalites.De(p);
            var h = AleaLeg("adieu", p.Id);
            l.Citation = "leg.cit." + GroupeAdieu(k.Archetype) + "." + h.Ri(1, VARIANTES_ADIEU);
            bool nous = c != null && c.UClub == S.User && c.Su > 0;
            if (l.Note >= SEUIL_MARQUANTE || nous || p.Team == S.User) retraitesSaison.Add((l, c, k, (double[])p.A.Clone()));
        }

        /// <summary>Fin de newSeason (après les retraites) : Hall of Fame, légendes du club, reconversions dans le staff, messages, nettoyage.</summary>
        void LegendesNouvelleSaison()
        {
            if (S.User == null || U() == null) { retraitesSaison.Clear(); return; }
            var L = Legendes(); var u = U();
            var liste = retraitesSaison.OrderByDescending(x => x.l.Note).ThenBy(x => x.l.Pid, StringComparer.Ordinal).ToList();
            retraitesSaison.Clear();
            // Hall of Fame : les meilleures notes au-dessus du seuil
            var hof = liste.Where(x => x.l.Note >= SEUIL_HOF).Take(HOF_MAX_SAISON).ToList();
            foreach (var x in hof) x.l.Hof = true;
            // légendes du club : maillot retiré
            var legClub = new List<Legende>();
            foreach (var (l, c, _, _) in liste)
            {
                if (c == null || c.UClub != S.User || c.Su < LEGENDE_CLUB_SAISONS) continue;
                if (c.Tu < 1 && c.Gu < LEGENDE_CLUB_GP && !l.Hof) continue;
                l.ClubLegende = S.User; l.NomClubLegende = u.Name;
                var pris = new HashSet<int>(L.Anciens.Where(a => a.ClubLegende == S.User).Select(a => a.Numero).Concat(legClub.Select(a => a.Numero)));
                int n = 1 + (int)(Personnalites.Empreinte(l.Pid + "#num") % 99);
                for (int i = 0; i < 99 && pris.Contains(n); i++) n = n % 99 + 1;
                l.Numero = n; legClub.Add(l);
            }
            // reconversions dans le staff
            int nStaff = 0;
            foreach (var (l, c, k, a) in liste)
            {
                if (nStaff >= STAFF_PAR_SAISON || l.Age > STAFF_AGE_MAX) continue;
                bool nous = c != null && c.UClub == S.User && c.Su >= 2;
                if (l.Note < SEUIL_STAFF && !nous) continue;
                double chance = .3 + (l.Hof ? .3 : 0) + (nous ? .25 : 0) + (k.Leadership >= 14 ? .1 : 0);
                if (AleaLeg("staff", l.Pid).Rnd() >= chance) continue;
                Reconvertir(l, k, a, nous); nStaff++;
            }
            // annonces
            var ann = L.Archives.FirstOrDefault(a => a.S == S.Season - 1);
            bool presse = PresseActive;
            if (hof.Count > 0)
            {
                string noms = string.Join(", ", hof.Select(x => $"{x.l.Nom} ({x.l.NomClubPrincipal ?? x.l.NomClub ?? "—"})"));
                NewsAdd(Langue.TxFr("coeur.leg.hof.t", ("a", NombreJs(S.Year - 1))), Langue.TxFr(hof.Count > 1 ? "coeur.leg.hof.n" : "coeur.leg.hof.1", ("l", noms), ("n", NombreJs(hof.Count))));
                if (presse)
                    foreach (var (l, c, _, _) in hof)
                    {
                        var h = AleaLeg("hof", l.Pid);
                        PostLeg("hof.media", VARIANTES_LEG, h, DeMedia(MediaAuHasard(h)), "pos", 3, V(("j", l.Nom), ("c", l.NomClubPrincipal ?? l.NomClub), ("a", NombreJs(S.Year - 1)), ("n", NombreJs(l.Note))), l.ClubPrincipal);
                        if (c != null && c.UClub == S.User && c.Su > 0) ArticleLeg("hof", 4, h, true, S.User, ("j", l.Nom), ("c", u.Name), ("a", NombreJs(S.Year - 1)));
                    }
            }
            int nRet = 0;
            foreach (var (l, c, _, _) in liste)
            {
                bool nous = c != null && c.UClub == S.User && c.Su > 0;
                if (l.Note < SEUIL_MARQUANTE && !nous) continue;
                var h = AleaLeg("ret", l.Pid);
                bool annoncee = !nous && nRet < RETRAITES_ANNONCEES;
                if (annoncee)
                {
                    nRet++;
                    NewsMonde(Langue.TxFr("coeur.leg.ret.t", ("j", l.Nom)), Langue.TxFr("coeur.leg.ret.1", ("j", l.Nom), ("c", l.NomClub ?? l.NomClubPrincipal ?? "—"), ("g", NombreJs(l.Age)), ("n", NombreJs(l.Saisons)), ("b", NombreJs(l.G)), ("t", NombreJs(l.Titres))));
                }
                if (!presse) continue;
                if (nous || annoncee)
                {
                    PostLeg("retraite.media", VARIANTES_LEG, h, DeMedia(MediaAuHasard(h)), "neu", nous ? 2 : 1.5, V(("j", l.Nom), ("c", l.NomClub ?? l.NomClubPrincipal), ("g", NombreJs(l.Age)), ("n", NombreJs(l.Saisons))), l.Club);
                    PostLeg(l.Citation, 0, h, new Auteur { Type = "joueur", Nom = l.Nom, Handle = "@" + l.Nom, Pid = l.Pid, Certifie = true, Audience = 300 + l.Note * 30 }, "pos", 1.5, V(("c", l.NomClub ?? l.NomClubPrincipal ?? "—")), l.Club);
                }
                if (nous) ArticleLeg("hommage", 4, h, true, S.User, ("j", l.Nom), ("c", u.Name), ("n", NombreJs(c.Su)), ("g", NombreJs(l.Age)));
            }
            foreach (var l in legClub)
            {
                NewsAdd(Langue.TxFr("coeur.leg.maillot.t", ("j", l.Nom)), Langue.TxFr("coeur.leg.maillot.1", ("j", l.Nom), ("c", u.Name), ("n", NombreJs(l.Numero)), ("s", NombreJs(l.SaisonsClub))));
                if (presse) { var h = AleaLeg("maillot", l.Pid); PostLeg("maillot.fan", VARIANTES_LEG, h, Fan(h, S.User), "pos", 2, V(("j", l.Nom), ("c", u.Name), ("n", NombreJs(l.Numero))), S.User); }
            }
            // garder : les retraites marquantes et celles du club
            foreach (var (l, c, _, _) in liste.AsEnumerable().Reverse())
            {
                bool nous = c != null && c.UClub == S.User && c.Su > 0;
                if (l.Note >= SEUIL_MARQUANTE || nous || l.Staff != null) L.Anciens.Insert(0, l);
            }
            ElaguerAnciens(L);
            if (ann != null)
            {
                ann.Intronises = hof.Select(x => x.l.Nom).ToList();
                ann.Retraites = liste.Where(x => x.l.Note >= SEUIL_MARQUANTE).Take(6).Select(x => x.l.Nom).ToList();
            }
            // nettoyage : carnets et séries des absents, staff ancien joueur jamais engagé
            foreach (var k in L.Carnets.Cles.ToList()) if (!S.Players.Contient(k)) L.Carnets.Retirer(k);
            foreach (var k in L.Series.Cles.ToList()) if (!S.Teams.Contient(k)) L.Series.Retirer(k);
            var libres = L.Anciens.Where(a => a.Staff != null && S.Staff.Contient(a.Staff) && S.Staff[a.Staff].Team == null).ToList();
            foreach (var a in libres.Skip(STAFF_ANCIENS_LIBRES)) { S.Staff.Retirer(a.Staff); a.Staff = null; }
        }

        static void ElaguerAnciens(EtatLegendes L)
        {
            int nonHof = 0, nHof = 0;
            for (int i = 0; i < L.Anciens.Count; i++)
            {
                var a = L.Anciens[i]; bool garde = a.Hof || a.ClubLegende != null ? ++nHof <= HOF_MAX : ++nonHof <= ANCIENS_MAX;
                if (!garde) { L.Anciens.RemoveAt(i); i--; }
            }
        }

        /// <summary>Un retraité devient membre du staff (libre sur le marché) : rôle et niveau tirés de sa carrière et de son caractère.</summary>
        void Reconvertir(Legende l, Caractere k, double[] A, bool nous)
        {
            double Moy(params int[] a) => a.Average(i => A[i]);
            // le rôle suit ce qui distinguait le joueur (attributs par rapport à sa moyenne, caractère) ; le niveau, sa carrière
            double moy = A.Average();
            var scores = new List<(string role, double v)>
            {
                ("coach", (k.Leadership - 12) * .35 + Math.Min(1, l.Titres * .05)),
                ("analyst", Moy(Attr.Lec, Attr.Rot, Attr.Ada, Attr.Def) - moy),
                ("assistant", Moy(Attr.Aer, Attr.Dri, Attr.Tir, Attr.Vit, Attr.Fla) - moy + 1.6),
                ("scout", (A[Attr.Lec] + k.Pro) / 2 - moy + .2),
            };
            var best = scores.OrderByDescending(x => x.v).First();
            var h = AleaLeg("reconv", l.Pid);
            int sk = (int)Clamp(RoundJs(4 + (moy - 10) * .5 + l.Note / 12 + h.Ri(-1, 1)), 5, 18);
            var s = new Staff
            {
                Id = "s" + S.Nid++, Name = l.Nom, Role = best.role, Skill = sk, Judge = best.role == "scout" ? (int)Clamp(sk + h.Ri(-1, 2), 3, 20) : sk,
                Sal = RoundJs((350 + sk * sk * 11) / 50.0) * 50, Team = null, Reg = best.role == "scout" ? l.Region : null, Age = l.Age,
            };
            S.Staff[s.Id] = s;
            l.Staff = s.Id; l.StaffRole = s.Role; l.StaffNiveau = sk;
            string t = Langue.TxFr("coeur.leg.staff.t", ("j", l.Nom)), b = Langue.TxFr("coeur.leg.staff." + s.Role, ("j", l.Nom), ("n", NombreJs(sk)));
            if (nous) NewsAdd(t, b); else NewsMonde(t, b);
            if (PresseActive) PostLeg("staff.media", VARIANTES_LEG, h, DeMedia(MediaAuHasard(h)), "neu", 1, V(("j", l.Nom), ("t", Langue.TxFr("coeur.leg.role." + s.Role))), l.Club);
        }

        /// <summary>Nombre de variantes d'un type de post des légendes (PostFlux.Type « leg.* ») ; une citation d'adieu est propre au joueur (pas de rotation).</summary>
        public static int VariantesPostLeg(string type) => type == "leg.adieu" ? 2 : VARIANTES_LEG;
        public const int VARIANTES_LEG = 6;

        /* ---------- posts et articles des légendes (mêmes règles que la presse P12, modèles leg.post.* et coeur.leg.art.*) ---------- */
        /// <summary>Post Flux d'un modèle leg.post.&lt;type&gt;.1..n (n = 0 : type est déjà la clé complète, ex. une citation d'adieu).</summary>
        PostFlux PostLeg(string type, int n, Hasard h, Auteur a, string ton, double poids, Ordre<string> vals, string club = null)
        {
            var P = Presse();
            string cle = n > 0 ? Variante(h, "leg.post." + type, n) : type;
            double rep = club != null && Team(club) != null ? Team(club).Rep : 40;
            double v = a.Audience * poids * (.45 + h.Rnd() * 1.1) * (.6 + rep / 100) * (club == S.User ? .7 + P.Fans / 100 * .6 : 1);
            var p = new PostFlux
            {
                Id = NouvelId("f"), S = S.Season, W = S.Week, Type = "leg." + (n > 0 ? type : "adieu"), Auteur = a.Type, Nom = a.Nom, Handle = a.Handle, Pid = a.Pid, Club = club, Cle = cle, Ton = ton,
                Certifie = a.Certifie, Jaime = (int)RoundJs(v), Partages = (int)RoundJs(v * (.06 + h.Rnd() * .14)), Vals = vals,
            };
            P.Fil.Insert(0, p);
            if (P.Fil.Count > FIL_MAX) P.Fil.RemoveRange(FIL_MAX, P.Fil.Count - FIL_MAX);
            return p;
        }

        /// <summary>Article d'un modèle coeur.leg.art.&lt;type&gt;.1..n (titre .t, chapeau .c) ; à la une, il arrive aussi dans la boîte.</summary>
        ArticlePresse ArticleLeg(string type, int n, Hasard h, bool une, string club, params (string k, string v)[] vals)
        {
            var P = Presse();
            string cle = Variante(h, "coeur.leg.art." + type, n);
            var a = new ArticlePresse { Id = NouvelId("a"), S = S.Season, W = S.Week, Type = "leg." + type, Media = MediaAuHasard(h), Club = club, Cle = cle, Une = une, Vals = V(vals) };
            P.Articles.Insert(0, a);
            if (P.Articles.Count > ARTICLES_MAX) P.Articles.RemoveRange(ARTICLES_MAX, P.Articles.Count - ARTICLES_MAX);
            if (une)
            {
                var m = NewsAdd(Langue.TxFr(cle + ".t", Fr(a.Vals)), Langue.TxFr(cle + ".c", Fr(a.Vals)), new ActionMessage { Type = "presse", From = "article", Pid = a.Id });
                a.Msg = m.Id;
            }
            Post("article.media", h, DeMedia(a.Media), "neu", 1, V(("t", Langue.TxFr(cle + ".t", Fr(a.Vals)))), club);
            return a;
        }

        /* ---------- lecture pour les écrans ---------- */
        /// <summary>Hall of Fame, la promotion la plus récente en tête (meilleure note d'abord dans une promotion).</summary>
        public List<Legende> HallOfFame() => Legendes().Anciens.Where(a => a.Hof).OrderByDescending(a => a.Retraite).ThenByDescending(a => a.Note).ThenBy(a => a.Pid, StringComparer.Ordinal).ToList();

        /// <summary>Retraites marquantes (Hall of Fame compris), la plus récente en tête.</summary>
        public List<Legende> Retraites(int max = ANCIENS_MAX) => Legendes().Anciens.Take(max).ToList();

        /// <summary>Légendes d'un club (maillots retirés), celui du joueur par défaut.</summary>
        public List<Legende> LegendesDuClub(string club = null) { club = club ?? S.User; return Legendes().Anciens.Where(a => a.ClubLegende == club).OrderBy(a => a.Retraite).ToList(); }

        /// <summary>Anciens joueurs devenus staff (encore dans S.Staff : libres ou engagés).</summary>
        public List<Legende> AnciensDevenusStaff() => Legendes().Anciens.Where(a => a.Staff != null && S.Staff.Contient(a.Staff)).ToList();

        /// <summary>L'ancien joueur derrière un membre du staff (null s'il n'en est pas un).</summary>
        public Legende LegendeDuStaff(string staffId) => staffId == null ? null : Legendes().Anciens.FirstOrDefault(a => a.Staff == staffId);

        /// <summary>Promotion d'une saison (retraites de la fin de cette saison).</summary>
        public PromotionHof Promotion(int saison)
        {
            var L = Legendes(); var a = L.Anciens.Where(x => x.Retraite == saison).OrderByDescending(x => x.Note).ThenBy(x => x.Pid, StringComparer.Ordinal).ToList();
            var y = L.Archives.FirstOrDefault(x => x.S == saison);
            return new PromotionHof { Saison = saison, Annee = y?.Annee ?? S.Year - (S.Season - saison), Intronises = a.Where(x => x.Hof).ToList(), Retraites = a.Where(x => !x.Hof).ToList(), Vue = L.CeremonieVue >= saison };
        }

        /// <summary>Cérémonie du Hall of Fame à montrer (promotion de la saison qui vient de finir, pas encore vue, avec au moins un intronisé), sinon null.</summary>
        public PromotionHof CeremonieHallOfFame()
        {
            if (S.Season <= 1) return null;
            var p = Promotion(S.Season - 1);
            return p.Vue || p.Intronises.Count == 0 ? null : p;
        }

        /// <summary>La cérémonie de la saison qui vient de finir a été vue.</summary>
        public void CeremonieHallOfFameVue() { var L = Legendes(); L.CeremonieVue = Math.Max(L.CeremonieVue, S.Season - 1); }

        /// <summary>Citation d'adieu dans la langue choisie.</summary>
        public static string CitationTexte(Legende l) => l?.Citation == null ? "" : Langue.Tx(l.Citation, ("c", l.NomClub ?? l.NomClubPrincipal ?? ""));
    }

    /// <summary>Petits outils JSON des légendes et des archives (textes nuls omis).</summary>
    static class JL
    {
        public static JsonNoeud N(double v) => JsonNoeud.De(v);
        public static void T(JsonObjet o, string k, string v) { if (v != null) o[k] = JsonNoeud.De(v); }
        static bool Present(JsonObjet o, string k) => o != null && o.A(k) && !o.Get(k).EstNul;
        public static string Txt(JsonObjet o, string k) => Present(o, k) && o.Get(k) is JsonTexte t ? t.V : null;
        public static double Nb(JsonObjet o, string k, double d = 0) => Present(o, k) && o.Get(k) is JsonNombre n ? n.V : d;
        public static int Ent(JsonObjet o, string k, int d = 0) => (int)Nb(o, k, d);
        public static bool Vrai(JsonObjet o, string k) => Present(o, k) && o.Get(k) is JsonBool b && b.V;
        public static JsonObjet Obj(JsonObjet o, string k) => Present(o, k) ? o.Get(k) as JsonObjet : null;
        public static IEnumerable<JsonObjet> Tab(JsonObjet o, string k) => Present(o, k) && o.Get(k) is JsonTableau t ? t.Elements.OfType<JsonObjet>() : Enumerable.Empty<JsonObjet>();
        public static JsonTableau Textes(IEnumerable<string> l) { var t = new JsonTableau(); foreach (var x in l) t.Add(JsonNoeud.De(x ?? "")); return t; }
        public static List<string> ListeTextes(JsonObjet o, string k) => Present(o, k) && o.Get(k) is JsonTableau t ? t.Elements.Select(x => x is JsonTexte s ? s.V : null).Where(x => x != null).ToList() : new List<string>();
    }
}
