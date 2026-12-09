using System;
using System.Collections.Generic;
using System.Linq;
using Kickdrive.Coeur.Commun;
using Kickdrive.Coeur.Moteur;
using static Kickdrive.Coeur.Commun.Outils;

namespace Kickdrive.Coeur.Carriere
{
    /* ==========================================================================================================
       P19 · Carrière du manager (#425) : la carrière « journeyman » du joueur.
       - Réputation du manager (0 à 100, en mots de « inconnu » à « légende »), distincte de celle du club : titres, exploits,
         trophées du circuit (P14), conférences de presse (P12), objectifs du propriétaire ; baisse avec les échecs.
       - Offres d'autres clubs selon la réputation : approche discrète, entretien (3 questions), offre de contrat ;
         démission à tout moment ; changement de club dans le même monde (effectif, budget, objectifs du nouveau propriétaire).
       - Palmarès personnel : clubs entraînés, titres, distinctions, records (servira à P21 Légendes et au partage P23).
       - Managers de l'ordinateur : carrière simplifiée (licenciés, recrutés par un plus grand club) ; la scène bouge.
       - Sélection nationale et Coupe des nations : Nations.cs.
       Hasard : générateur dérivé (graine de l'état + sels), jamais le hasard principal H : les séquences d'avant P19 ne bougent pas.
       Sauvegarde : clé « mgr », absente tant que la carrière n'en a pas eu besoin ; une vieille sauvegarde la crée au premier
       accès, réputation et palmarès reconstruits depuis l'historique (S.Hist, palmarès du circuit).
       API pour les écrans : voir le résumé de chaque méthode publique (« API UI »).
       ========================================================================================================== */

    /// <summary>Un club entraîné par le joueur (une ligne du palmarès personnel).</summary>
    public sealed class PassageClub
    {
        public string Club, Nom;
        /// <summary>Saison d'arrivée et de départ (Fin = 0 : en poste).</summary>
        public int Debut, Fin;
        /// <summary>Raison du départ : licencie, contrat (non renouvelé), refus (prolongation refusée), demission, depart (offre acceptée) ; null en poste.</summary>
        public string Sortie;
        /// <summary>Séries gagnées et perdues, titres, objectifs atteints sur objectifs jugés.</summary>
        public int V, D, Titres, ObjOk, ObjN;
    }

    /// <summary>Un titre du manager. Type : open, duo, solo, major, worlds, nations.</summary>
    public sealed class TitreManager { public int S; public string Nom, Type, Club, NomClub; }

    /// <summary>Une distinction : manager (meilleur manager de la saison), selection (nommé sélectionneur), nations (Coupe des nations gagnée).</summary>
    public sealed class DistinctionManager { public int S; public string Cle, Club, NomClub, Nat; }

    /// <summary>Un changement de réputation : D (points), Cle = clé de texte de la raison (mgr.raison.*).</summary>
    public sealed class LigneRep { public int S, W; public double D; public string Cle; }

    public sealed class PointRep { public int S; public double Rep; }

    /// <summary>Offre d'emploi d'un autre club. Etape : approche → entretien → offre → acceptee ; ou declinee, refusee (par le club), expiree.</summary>
    public sealed class OffreEmploi
    {
        public string Id, Club, Etape, Msg;
        /// <summary>Saison et semaine de l'approche ; Expire = semaine absolue (SemAbs) limite de la réponse.</summary>
        public int S, W, Expire;
        /// <summary>Réponses de l'entretien (clés mgr.ent.r.*) et score (0 à 9).</summary>
        public List<string> Reponses = new List<string>();
        public int Score;
        /// <summary>Contrat proposé : durée, salaire (k€ par mois), confiance de départ du propriétaire, objectif (indice OBJ).</summary>
        public int Dur, ObjI = -1;
        public double Sal, Conf;
        public string Obj;
    }

    /// <summary>Manager de l'ordinateur : carrière simplifiée (club, réputation, titres). Club = null : sans poste.</summary>
    public sealed class ManagerIA { public string Id, Nom, Club; public double Rep; public int Titres, Clubs = 1, Debut; }

    /// <summary>Mouvement d'un manager de l'ordinateur. Type : licencie, recrute (par un club plus grand), nomme (poste libre), remplace (club quitté par le joueur).</summary>
    public sealed class MouvementManager { public int S; public string Nom, De, Vers, Type; }

    /// <summary>Question de l'entretien : Cle = mgr.ent.q.*, réponses = clés mgr.ent.r.*.</summary>
    public sealed class QuestionEntretien { public string Sujet, Cle; public List<string> Reponses = new List<string>(); }

    /// <summary>Réponse du cœur à une action du joueur. Raison : clé de texte mgr.err.* quand Ok est faux.</summary>
    public sealed class ResultatManager { public bool Ok; public string Raison; public OffreEmploi Offre; public double DRep; }

    /// <summary>Records du manager (palmarès).</summary>
    public sealed class RecordsManager
    {
        public int MeilleureSerie, MeilleureSerieS, SeriesJouees, SeriesGagnees, Exploits, Saisons, Clubs, Titres, Majors, Mondiaux, MeilleurManager, CoupesNations;
        public string MeilleureSerieClub, ExploitAdv, ExploitClub;
        public int ExploitS, ExploitEcart;
        public double PctVictoires, RepMax;
    }

    /// <summary>Palmarès personnel du manager, prêt pour l'écran Carrière (et P21 Légendes, P23 partage).</summary>
    public sealed class PalmaresManager
    {
        public string Nom, NiveauCle, Club, NomClub;
        public double Rep;
        public bool SansClub;
        public List<PassageClub> Clubs = new List<PassageClub>();
        public List<TitreManager> Titres = new List<TitreManager>();
        public List<DistinctionManager> Distinctions = new List<DistinctionManager>();
        public List<PointRep> Courbe = new List<PointRep>();
        public List<LigneRep> Journal = new List<LigneRep>();
        public List<CoupeNations> Selections = new List<CoupeNations>();
        public RecordsManager Records = new RecordsManager();
    }

    /// <summary>État de la carrière du manager (S.Mgr, clé « mgr »).</summary>
    public sealed class EtatManager
    {
        public long Graine;
        public int Nid = 1;
        public double Rep, Rep0, RepMax;
        public List<PointRep> Courbe = new List<PointRep>();
        public List<LigneRep> Journal = new List<LigneRep>();
        public List<PassageClub> Clubs = new List<PassageClub>();
        public List<TitreManager> Titres = new List<TitreManager>();
        public List<DistinctionManager> Distinctions = new List<DistinctionManager>();
        public List<OffreEmploi> Offres = new List<OffreEmploi>();
        /// <summary>Série de victoires en cours et records.</summary>
        public int Serie, MeilleureSerie, MeilleureSerieS, SeriesJ, SeriesG, Exploits, ExploitS, ExploitEcart, Saisons;
        public string MeilleureSerieClub, ExploitAdv, ExploitClub;
        /// <summary>Conférences de presse déjà comptées (identifiants).</summary>
        public List<string> ConfsVues = new List<string>();
        /// <summary>Chômage déjà traité (club quitté | saison).</summary>
        public string ChomageVu;
        /// <summary>Installations et matériel laissés dans chaque club quitté (retrouvés si le manager y revient).</summary>
        public Ordre<Ordre<int>> InstClubs = new Ordre<Ordre<int>>(), CampClubs = new Ordre<Ordre<int>>();
        public Ordre<ManagerIA> Ia = new Ordre<ManagerIA>();
        public List<MouvementManager> Mouv = new List<MouvementManager>();
        public Selection Sel;
        public List<CoupeNations> Coupes = new List<CoupeNations>();
        public const int JOURNAL_MAX = 40, MOUV_MAX = 80, OFFRES_MAX = 30, CONFS_MAX = 60;

        /* ---------- sauvegarde ---------- */
        internal static JsonNoeud N(double v) => JsonNoeud.De(v);
        internal static JsonNoeud T(string v) => JsonNoeud.De(v);
        internal static bool Present(JsonObjet o, string k) => o != null && o.A(k) && !o.Get(k).EstNul;
        internal static string Txt(JsonObjet o, string k) => Present(o, k) && o.Get(k) is JsonTexte t ? t.V : null;
        internal static double Nb(JsonObjet o, string k) => Present(o, k) && o.Get(k) is JsonNombre n ? n.V : 0;
        internal static int Ent(JsonObjet o, string k) => (int)Nb(o, k);
        internal static JsonObjet Obj(JsonObjet o, string k) => Present(o, k) ? o.Get(k) as JsonObjet : null;
        internal static IEnumerable<JsonObjet> Objets(JsonObjet o, string k) => Present(o, k) && o.Get(k) is JsonTableau t ? t.Elements.OfType<JsonObjet>() : Enumerable.Empty<JsonObjet>();
        internal static JsonTableau Textes(IEnumerable<string> l) { var t = new JsonTableau(); foreach (var x in l) t.Add(T(x)); return t; }
        internal static List<string> Liste(JsonObjet o, string k) => Present(o, k) && o.Get(k) is JsonTableau t ? t.Elements.Select(x => x.Texte).ToList() : new List<string>();
        internal static JsonTableau Tableau<X>(IEnumerable<X> l, Func<X, JsonObjet> f) { var t = new JsonTableau(); foreach (var x in l) t.Add(f(x)); return t; }
        static JsonObjet Carte(Ordre<int> c) { var o = new JsonObjet(); foreach (var k in c.Cles) o[k] = N(c[k]); return o; }
        static Ordre<int> LireCarte(JsonObjet o) { var c = new Ordre<int>(); foreach (var k in o.Cles) c[k] = Ent(o, k); return c; }

        public static JsonObjet EnJson(EtatManager e)
        {
            var o = new JsonObjet();
            o["graine"] = N(e.Graine); o["nid"] = N(e.Nid); o["rep"] = N(e.Rep); o["rep0"] = N(e.Rep0); o["repMax"] = N(e.RepMax);
            o["courbe"] = Tableau(e.Courbe, x => { var j = new JsonObjet(); j["s"] = N(x.S); j["r"] = N(x.Rep); return j; });
            o["journal"] = Tableau(e.Journal, x => { var j = new JsonObjet(); j["s"] = N(x.S); j["w"] = N(x.W); j["d"] = N(x.D); j["cle"] = T(x.Cle); return j; });
            o["clubs"] = Tableau(e.Clubs, x =>
            {
                var j = new JsonObjet(); j["club"] = T(x.Club); j["nom"] = T(x.Nom); j["debut"] = N(x.Debut); j["fin"] = N(x.Fin); j["sortie"] = T(x.Sortie);
                j["v"] = N(x.V); j["d"] = N(x.D); j["titres"] = N(x.Titres); j["objOk"] = N(x.ObjOk); j["objN"] = N(x.ObjN); return j;
            });
            o["titres"] = Tableau(e.Titres, x => { var j = new JsonObjet(); j["s"] = N(x.S); j["nom"] = T(x.Nom); j["type"] = T(x.Type); j["club"] = T(x.Club); j["nclub"] = T(x.NomClub); return j; });
            o["dist"] = Tableau(e.Distinctions, x => { var j = new JsonObjet(); j["s"] = N(x.S); j["cle"] = T(x.Cle); j["club"] = T(x.Club); j["nclub"] = T(x.NomClub); j["nat"] = T(x.Nat); return j; });
            o["offres"] = Tableau(e.Offres, x =>
            {
                var j = new JsonObjet(); j["id"] = T(x.Id); j["club"] = T(x.Club); j["etape"] = T(x.Etape); j["msg"] = T(x.Msg); j["s"] = N(x.S); j["w"] = N(x.W); j["exp"] = N(x.Expire);
                j["rep"] = Textes(x.Reponses); j["score"] = N(x.Score); j["dur"] = N(x.Dur); j["objI"] = N(x.ObjI); j["sal"] = N(x.Sal); j["conf"] = N(x.Conf); j["obj"] = T(x.Obj); return j;
            });
            var r = new JsonObjet();
            r["serie"] = N(e.Serie); r["best"] = N(e.MeilleureSerie); r["bestS"] = N(e.MeilleureSerieS); r["bestC"] = T(e.MeilleureSerieClub); r["j"] = N(e.SeriesJ); r["g"] = N(e.SeriesG);
            r["exp"] = N(e.Exploits); r["expS"] = N(e.ExploitS); r["expE"] = N(e.ExploitEcart); r["expA"] = T(e.ExploitAdv); r["expC"] = T(e.ExploitClub); r["saisons"] = N(e.Saisons);
            o["records"] = r;
            o["confs"] = Textes(e.ConfsVues); o["chom"] = T(e.ChomageVu);
            var ic = new JsonObjet(); foreach (var k in e.InstClubs.Cles) ic[k] = Carte(e.InstClubs[k]); o["instClubs"] = ic;
            var cc = new JsonObjet(); foreach (var k in e.CampClubs.Cles) cc[k] = Carte(e.CampClubs[k]); o["campClubs"] = cc;
            o["ia"] = Tableau(e.Ia.Valeurs(), x =>
            {
                var j = new JsonObjet(); j["id"] = T(x.Id); j["nom"] = T(x.Nom); j["club"] = T(x.Club); j["rep"] = N(x.Rep); j["titres"] = N(x.Titres); j["clubs"] = N(x.Clubs); j["debut"] = N(x.Debut); return j;
            });
            o["mouv"] = Tableau(e.Mouv, x => { var j = new JsonObjet(); j["s"] = N(x.S); j["nom"] = T(x.Nom); j["de"] = T(x.De); j["vers"] = T(x.Vers); j["type"] = T(x.Type); return j; });
            if (e.Sel != null) o["sel"] = Selection.EnJson(e.Sel);
            o["coupes"] = Tableau(e.Coupes, CoupeNations.EnJson);
            return o;
        }

        public static EtatManager DepuisJson(JsonObjet o)
        {
            var e = new EtatManager { Graine = (long)Nb(o, "graine"), Nid = Math.Max(1, Ent(o, "nid")), Rep = Nb(o, "rep"), Rep0 = Nb(o, "rep0"), RepMax = Nb(o, "repMax") };
            foreach (var j in Objets(o, "courbe")) e.Courbe.Add(new PointRep { S = Ent(j, "s"), Rep = Nb(j, "r") });
            foreach (var j in Objets(o, "journal")) e.Journal.Add(new LigneRep { S = Ent(j, "s"), W = Ent(j, "w"), D = Nb(j, "d"), Cle = Txt(j, "cle") });
            foreach (var j in Objets(o, "clubs"))
                e.Clubs.Add(new PassageClub { Club = Txt(j, "club"), Nom = Txt(j, "nom"), Debut = Ent(j, "debut"), Fin = Ent(j, "fin"), Sortie = Txt(j, "sortie"), V = Ent(j, "v"), D = Ent(j, "d"), Titres = Ent(j, "titres"), ObjOk = Ent(j, "objOk"), ObjN = Ent(j, "objN") });
            foreach (var j in Objets(o, "titres")) e.Titres.Add(new TitreManager { S = Ent(j, "s"), Nom = Txt(j, "nom"), Type = Txt(j, "type"), Club = Txt(j, "club"), NomClub = Txt(j, "nclub") });
            foreach (var j in Objets(o, "dist")) e.Distinctions.Add(new DistinctionManager { S = Ent(j, "s"), Cle = Txt(j, "cle"), Club = Txt(j, "club"), NomClub = Txt(j, "nclub"), Nat = Txt(j, "nat") });
            foreach (var j in Objets(o, "offres"))
                e.Offres.Add(new OffreEmploi
                {
                    Id = Txt(j, "id"), Club = Txt(j, "club"), Etape = Txt(j, "etape"), Msg = Txt(j, "msg"), S = Ent(j, "s"), W = Ent(j, "w"), Expire = Ent(j, "exp"), Reponses = Liste(j, "rep"),
                    Score = Ent(j, "score"), Dur = Ent(j, "dur"), ObjI = Present(j, "objI") ? Ent(j, "objI") : -1, Sal = Nb(j, "sal"), Conf = Nb(j, "conf"), Obj = Txt(j, "obj"),
                });
            if (Obj(o, "records") is JsonObjet r)
            {
                e.Serie = Ent(r, "serie"); e.MeilleureSerie = Ent(r, "best"); e.MeilleureSerieS = Ent(r, "bestS"); e.MeilleureSerieClub = Txt(r, "bestC"); e.SeriesJ = Ent(r, "j"); e.SeriesG = Ent(r, "g");
                e.Exploits = Ent(r, "exp"); e.ExploitS = Ent(r, "expS"); e.ExploitEcart = Ent(r, "expE"); e.ExploitAdv = Txt(r, "expA"); e.ExploitClub = Txt(r, "expC"); e.Saisons = Ent(r, "saisons");
            }
            e.ConfsVues = Liste(o, "confs"); e.ChomageVu = Txt(o, "chom");
            if (Obj(o, "instClubs") is JsonObjet ic) foreach (var k in ic.Cles) e.InstClubs[k] = LireCarte(ic.Get(k).Objet);
            if (Obj(o, "campClubs") is JsonObjet cc) foreach (var k in cc.Cles) e.CampClubs[k] = LireCarte(cc.Get(k).Objet);
            foreach (var j in Objets(o, "ia"))
            {
                var m = new ManagerIA { Id = Txt(j, "id"), Nom = Txt(j, "nom"), Club = Txt(j, "club"), Rep = Nb(j, "rep"), Titres = Ent(j, "titres"), Clubs = Ent(j, "clubs"), Debut = Ent(j, "debut") };
                if (m.Id != null) e.Ia[m.Id] = m;
            }
            foreach (var j in Objets(o, "mouv")) e.Mouv.Add(new MouvementManager { S = Ent(j, "s"), Nom = Txt(j, "nom"), De = Txt(j, "de"), Vers = Txt(j, "vers"), Type = Txt(j, "type") });
            if (Obj(o, "sel") is JsonObjet se) e.Sel = Selection.DepuisJson(se);
            foreach (var j in Objets(o, "coupes")) e.Coupes.Add(CoupeNations.DepuisJson(j));
            return e;
        }
    }

    public sealed partial class Carriere
    {
        /* ---------- réglages ---------- */
        /// <summary>Paliers de réputation (mgr.rep.1 inconnu … mgr.rep.7 légende).</summary>
        public static readonly int[] PALIERS_REP = { 15, 30, 45, 60, 75, 90 };
        /// <summary>Réputation minimale pour recevoir des approches d'autres clubs et pour être appelé en sélection.</summary>
        public const double REP_OFFRES = 25, REP_SELECTION = 45;
        /// <summary>Semaines où un club peut approcher le manager (en saison, au mercato d'été, en fin de saison).</summary>
        public static readonly int[] SEMAINES_OFFRES = { 5, 12, 18 };
        public const int OFFRES_PAR_SAISON = 2, DELAI_REPONSE = 2;
        /// <summary>Gains de réputation : titres (Open, 2c2/1c1, Major, Mondial), finale de LAN, exploit, meilleur manager, MVP du club.</summary>
        public const double REP_OPEN = 2, REP_PETIT = 1.5, REP_MAJOR = 6, REP_MONDIAL = 10, REP_FINALE_LAN = 1.5, REP_EXPLOIT = 1, REP_MANAGER = 6, REP_MVP = 1.5;
        /// <summary>Objectif du propriétaire (atteint, dépassé, manqué de peu, manqué), conférences (faite, manquée).</summary>
        public const double REP_OBJ = 3, REP_OBJ_PLUS = 5, REP_OBJ_PROCHE = -1.5, REP_OBJ_RATE = -4, REP_CONF = .4, REP_CONF_MANQUEE = -1;
        /// <summary>Départs : licenciement, contrat non renouvelé, démission (en pleine saison / à l'intersaison), oubli d'une saison sans titre au-dessus de 50.</summary>
        public const double REP_LICENCIE = -8, REP_CONTRAT = -3, REP_DEMISSION = -5, REP_DEMISSION_PROPRE = -2, REP_OUBLI = -1.5, REP_PROMOTION = 1;
        /// <summary>Écart de note des titulaires pour qu'une victoire soit un exploit.</summary>
        public const int ECART_EXPLOIT = 4;

        public static string NiveauRepCle(double rep) { int i = 0; while (i < PALIERS_REP.Length && rep >= PALIERS_REP[i]) i++; return "mgr.rep." + (i + 1); }

        /* ---------- état et hasard dérivé ---------- */
        /// <summary>API UI : état de la carrière du manager (créé au besoin ; null sans carrière). Une vieille sauvegarde est reconstruite ici.</summary>
        public EtatManager Mgr()
        {
            if (S.Mgr != null) return S.Mgr;
            if (S.User == null || U() == null) return null;
            var e = new EtatManager { Graine = Math.Abs((S.Seed ?? H.Graine) % 2147483646) + 7 };
            S.Mgr = e;
            Reconstruire(e);
            return e;
        }

        Hasard AleaMgr(params object[] sels)
        {
            uint x = Personnalites.Empreinte(Mgr().Graine + "|mgr|" + string.Join("|", sels));
            var h = new Hasard(x % 2147483646 + 1); h.Rnd();
            return h;
        }

        /// <summary>Réputation de départ : prestige du club, saisons déjà jouées, titres de S.Hist, finales de LAN, trophées de meilleur manager.</summary>
        void Reconstruire(EtatManager e)
        {
            var u = U(); int deb = S.Hist.Count > 0 ? Math.Min(S.Season, S.Hist.Min(h => h.S)) : S.Season;
            if (S.Hist.Count > 0 || S.Season > 1) deb = Math.Min(deb, 1);
            var p = new PassageClub { Club = u.Id, Nom = u.Name, Debut = deb };
            double rep = 8 + u.Rep * .12 + Math.Min(20, (S.Season - deb) * 2.5);
            foreach (var h in S.Hist.OrderBy(x => x.S))
            {
                string type = TypeDeNom(h.Name);
                if (h.Place == 1)
                {
                    rep += GainTitre(type); p.Titres++;
                    e.Titres.Add(new TitreManager { S = h.S, Nom = h.Name, Type = type, Club = u.Id, NomClub = u.Name });
                }
                else if (h.Place == 2 && (type == "major" || type == "worlds")) rep += REP_FINALE_LAN;
            }
            if (S.Circuit != null)
                foreach (var t in S.Circuit.Palmares.OrderBy(x => x.Saison))
                    if (t.Manager != null && t.Manager.EstJoueur)
                    {
                        rep += REP_MANAGER;
                        e.Distinctions.Add(new DistinctionManager { S = t.Saison, Cle = "manager", Club = t.Manager.Equipe, NomClub = t.Manager.NomEquipe });
                    }
            e.Rep = e.Rep0 = e.RepMax = RoundJs(Clamp(rep, 5, 90) * 10) / 10;
            e.Saisons = Math.Max(0, S.Season - deb);
            if (S.Chomage != null)
            {
                p.Fin = S.Season; p.Sortie = SortieDe(S.Chomage.Raison);
                e.ChomageVu = S.Chomage.From + "|" + S.Season;
            }
            e.Clubs.Add(p);
            e.Courbe.Add(new PointRep { S = S.Season, Rep = e.Rep });
        }

        static string SortieDe(string raison) => raison == "refus" ? "refus" : raison == "demission" ? "demission" : raison != null ? "contrat" : "licencie";

        /// <summary>Type d'épreuve d'après son nom dans S.Hist (« Open 3 », « Open 2c2 », « Major d’été », « Mondial »).</summary>
        static string TypeDeNom(string nom)
        {
            nom = nom ?? "";
            if (nom.Contains(NOM_MONDIAL)) return "worlds";
            if (nom.StartsWith("Major", StringComparison.Ordinal)) return "major";
            if (nom.Contains("2c2")) return "duo";
            if (nom.Contains("1c1")) return "solo";
            return "open";
        }

        static double GainTitre(string type) => type == "worlds" ? REP_MONDIAL : type == "major" ? REP_MAJOR : type == "open" ? REP_OPEN : REP_PETIT;

        /// <summary>Change la réputation : les gains rapetissent près du sommet (une légende se mérite), les pertes grandissent avec elle.</summary>
        double RepAjouter(double d, string raison)
        {
            var e = Mgr(); if (e == null || d == 0) return 0;
            double f = d > 0 ? Clamp(1.15 - e.Rep / 100, .25, 1.1) : .6 + e.Rep / 200;
            double avant = e.Rep;
            e.Rep = RoundJs(Clamp(e.Rep + d * f, 0, 100) * 10) / 10;
            e.RepMax = Math.Max(e.RepMax, e.Rep);
            double reel = RoundJs((e.Rep - avant) * 10) / 10;
            if (reel != 0)
            {
                e.Journal.Insert(0, new LigneRep { S = S.Season, W = S.Week, D = reel, Cle = "mgr.raison." + raison });
                if (e.Journal.Count > EtatManager.JOURNAL_MAX) e.Journal.RemoveRange(EtatManager.JOURNAL_MAX, e.Journal.Count - EtatManager.JOURNAL_MAX);
            }
            return reel;
        }

        PassageClub PassageEnCours() { var e = Mgr(); return e?.Clubs.LastOrDefault(c => c.Fin == 0); }

        /* ---------- API UI : lecture ---------- */
        /// <summary>API UI : réputation du manager (0 à 100).</summary>
        public double ReputationManager() => Mgr()?.Rep ?? 0;
        /// <summary>API UI : réputation en mots (clé mgr.rep.1 inconnu … mgr.rep.7 légende).</summary>
        public string ReputationManagerCle() => NiveauRepCle(ReputationManager());

        /// <summary>API UI : palmarès personnel (écran Carrière du manager).</summary>
        public PalmaresManager PalmaresDuManager()
        {
            var e = Mgr(); var pm = new PalmaresManager { Nom = S.Man };
            if (e == null) return pm;
            pm.Rep = e.Rep; pm.NiveauCle = NiveauRepCle(e.Rep); pm.SansClub = S.Chomage != null || S.Fired;
            pm.Club = pm.SansClub ? null : S.User; pm.NomClub = pm.SansClub ? null : U()?.Name;
            pm.Clubs = e.Clubs.ToList(); pm.Titres = e.Titres.OrderByDescending(t => t.S).ToList(); pm.Distinctions = e.Distinctions.OrderByDescending(d => d.S).ToList();
            pm.Courbe = e.Courbe.ToList(); pm.Journal = e.Journal.ToList();
            pm.Selections = e.Coupes.Where(c => c.NatJoueur != null).ToList();
            var r = pm.Records;
            r.MeilleureSerie = e.MeilleureSerie; r.MeilleureSerieS = e.MeilleureSerieS; r.MeilleureSerieClub = e.MeilleureSerieClub;
            r.SeriesJouees = e.SeriesJ; r.SeriesGagnees = e.SeriesG; r.PctVictoires = e.SeriesJ > 0 ? RoundJs(1000.0 * e.SeriesG / e.SeriesJ) / 10 : 0;
            r.Exploits = e.Exploits; r.ExploitS = e.ExploitS; r.ExploitEcart = e.ExploitEcart; r.ExploitAdv = e.ExploitAdv; r.ExploitClub = e.ExploitClub;
            r.Saisons = e.Saisons; r.Clubs = e.Clubs.Select(c => c.Club).Distinct().Count(); r.Titres = e.Titres.Count;
            r.Majors = e.Titres.Count(t => t.Type == "major"); r.Mondiaux = e.Titres.Count(t => t.Type == "worlds");
            r.MeilleurManager = e.Distinctions.Count(d => d.Cle == "manager"); r.CoupesNations = e.Titres.Count(t => t.Type == "nations"); r.RepMax = e.RepMax;
            return pm;
        }

        /// <summary>API UI : offres d'emploi en cours (approche, entretien, offre), la plus récente en premier.</summary>
        public List<OffreEmploi> OffresEnCours() => Mgr()?.Offres.Where(EstActive).Reverse().ToList() ?? new List<OffreEmploi>();
        /// <summary>API UI : toutes les offres reçues (historique).</summary>
        public List<OffreEmploi> OffresRecues() => Mgr()?.Offres.AsEnumerable().Reverse().ToList() ?? new List<OffreEmploi>();
        public OffreEmploi OffreDe(string id) => Mgr()?.Offres.FirstOrDefault(o => o.Id == id);
        /// <summary>API UI : offre liée à un message de la boîte (Act.Type « mgrOffre », Act.Pid = identifiant de l'offre).</summary>
        public OffreEmploi OffreDuMessage(string msgId) { var m = S.Inbox.FirstOrDefault(x => x.Id == msgId); return m?.Act?.Type == "mgrOffre" ? OffreDe(m.Act.Pid) : null; }
        static bool EstActive(OffreEmploi o) => o.Etape == "approche" || o.Etape == "entretien" || o.Etape == "offre";

        /// <summary>API UI : managers du monde (ordinateur), le plus réputé en premier ; sansPoste = aussi ceux qui sont sans club.</summary>
        public List<ManagerIA> ManagersDuMonde(bool sansPoste = true) { AssurerIA(); return Mgr()?.Ia.Valeurs().Where(m => sansPoste || m.Club != null).OrderByDescending(m => m.Rep).ToList() ?? new List<ManagerIA>(); }
        /// <summary>API UI : derniers mouvements de managers (le plus récent en premier).</summary>
        public List<MouvementManager> MouvementsManagers(int max = 20) => Mgr()?.Mouv.Take(max).ToList() ?? new List<MouvementManager>();

        /* ---------- crochets (une ligne dans les fichiers partagés) ---------- */
        /// <summary>Après chaque série du club du joueur (ApresSerie) : bilan, série de victoires, exploits.</summary>
        void ManagerSerie(Equipe adv, bool gagne)
        {
            var e = Mgr(); var p = PassageEnCours(); var u = U(); if (e == null || u == null || adv == null) return;
            e.SeriesJ++; if (p != null) { if (gagne) p.V++; else p.D++; }
            if (!gagne) { e.Serie = 0; return; }
            e.SeriesG++; e.Serie++;
            if (e.Serie > e.MeilleureSerie) { e.MeilleureSerie = e.Serie; e.MeilleureSerieS = S.Season; e.MeilleureSerieClub = u.Name; }
            int ecart = M.TeamOvr(adv) - M.TeamOvr(u);
            if (ecart >= ECART_EXPLOIT)
            {
                e.Exploits++; RepAjouter(REP_EXPLOIT, "exploit");
                if (ecart > e.ExploitEcart) { e.ExploitEcart = ecart; e.ExploitAdv = adv.Name; e.ExploitClub = u.Name; e.ExploitS = S.Season; }
            }
        }

        /// <summary>Fin d'une épreuve du club du joueur (RecordUser) : titres et finales de LAN.</summary>
        void ManagerResultat(string type, string nom, int place)
        {
            var e = Mgr(); var u = U(); if (e == null || u == null) return;
            if (place == 1)
            {
                e.Titres.Add(new TitreManager { S = S.Season, Nom = nom, Type = type, Club = u.Id, NomClub = u.Name });
                var p = PassageEnCours(); if (p != null) p.Titres++;
                RepAjouter(GainTitre(type), "titre." + type);
            }
            else if (place == 2 && (type == "major" || type == "worlds")) RepAjouter(REP_FINALE_LAN, "finale");
        }

        /// <summary>Fin de saison (NewSeason, avant le changement de saison) : objectif, trophées, oubli, carrousel des managers, bilan.</summary>
        void ManagerFinSaison(bool ok, (int d, bool plus, bool proche) bilan)
        {
            var e = Mgr(); if (e == null) return;
            var p = PassageEnCours();
            if (p != null && S.Chomage == null)
            {
                p.ObjN++; if (ok) p.ObjOk++;
                RepAjouter(ok ? (bilan.plus ? REP_OBJ_PLUS : REP_OBJ) : bilan.proche ? REP_OBJ_PROCHE : REP_OBJ_RATE, ok ? "objectif" : "objectif.rate");
                e.Saisons++;
            }
            var t = S.Circuit?.Palmares.FirstOrDefault(x => x.Saison == S.Season);
            if (t != null && p != null)
            {
                if (t.Manager != null && t.Manager.EstJoueur && !e.Distinctions.Any(d => d.Cle == "manager" && d.S == S.Season))
                {
                    e.Distinctions.Add(new DistinctionManager { S = S.Season, Cle = "manager", Club = t.Manager.Equipe, NomClub = t.Manager.NomEquipe });
                    RepAjouter(REP_MANAGER, "manager");
                }
                if (t.Mvp != null && t.Mvp.Equipe == S.User) RepAjouter(REP_MVP, "mvp");
            }
            if (e.Rep > 50 && !e.Titres.Any(x => x.S == S.Season)) RepAjouter(REP_OUBLI, "oubli");
            CarrouselManagers();
            e.Courbe.Add(new PointRep { S = S.Season, Rep = e.Rep });
            e.Rep0 = e.Rep;
        }

        /// <summary>Chaque semaine (Advance, après la presse) : licenciement relié, conférences, offres, sélection nationale.</summary>
        void ManagerSemaine()
        {
            if (S.User == null) return;
            var e = Mgr(); if (e == null) return;
            ChomageTraiter(e);
            ConferencesCompter(e);
            OffresSemaine(e);
            NationsSemaine(e);
        }

        /// <summary>Le joueur a pris un poste depuis le chômage (PrendrePoste) : palmarès, managers de l'ordinateur, vestiaire.</summary>
        void ManagerNouveauClub(Equipe old, Equipe t)
        {
            if (Mgr() == null) return;
            ApresChangementClub(old, t, null);
        }

        /* ---------- licenciement relié à la réputation ---------- */
        void ChomageTraiter(EtatManager e)
        {
            var ch = S.Chomage; if (ch == null || ch.Fin == true) return;
            string cle = ch.From + "|" + S.Season;
            if (e.ChomageVu == cle) return;
            e.ChomageVu = cle;
            string sortie = SortieDe(ch.Raison);
            var p = PassageEnCours(); if (p != null) { p.Fin = S.Season; p.Sortie = sortie; }
            if (sortie == "licencie") RepAjouter(REP_LICENCIE, "licencie"); else if (sortie == "contrat") RepAjouter(REP_CONTRAT, "contrat");
            foreach (var o in e.Offres.Where(EstActive)) { if (o.Etape == "offre" && !ch.Offers.Contains(o.Club)) ch.Offers.Add(o.Club); o.Etape = "expiree"; }
            var plus = OffresSelonReputation(ch.Offers, e.Rep >= 60 ? 2 : e.Rep >= 35 ? 1 : 0, "chomage");
            if (plus.Count > 0)
            {
                ch.Offers.AddRange(plus);
                NewsAdd(Langue.TxFr("coeur.mgr.tel.t"), plus.Count > 1 ? Langue.TxFr("coeur.mgr.chomage.rep.n", ("n", plus.Count)) : Langue.TxFr("coeur.mgr.chomage.rep.1"));
            }
        }

        /// <summary>Clubs qui proposent un poste selon la réputation (proches de ce que le manager peut viser), hors club quitté et offres déjà là.</summary>
        List<string> OffresSelonReputation(List<string> deja, int n, string sel)
        {
            var l = new List<string>(); if (n <= 0) return l;
            double rep = Mgr().Rep; var h = AleaMgr(sel, S.Season, S.Week);
            var pool = S.Teams.Valeurs().Where(t => t.Id != S.User && !deja.Contains(t.Id) && t.Rep <= rep + 12).ToList();
            pool = TriJs.Trier(pool, (a, b) => { double d = Math.Abs(a.Rep - rep * .9) - Math.Abs(b.Rep - rep * .9); return d != 0 ? d : string.CompareOrdinal(a.Id, b.Id); });
            foreach (var t in pool.Take(8)) { if (l.Count >= n) break; if (h.Rnd() < .6) l.Add(t.Id); }
            return l;
        }

        /* ---------- presse (P12) ---------- */
        void ConferencesCompter(EtatManager e)
        {
            if (S.Presse == null) return;
            foreach (var c in S.Presse.Confs)
            {
                if (c.Id == null || c.Etat == "attente" || e.ConfsVues.Contains(c.Id)) continue;
                e.ConfsVues.Add(c.Id);
                RepAjouter(c.Etat == "faite" ? REP_CONF : REP_CONF_MANQUEE, c.Etat == "faite" ? "conference" : "conference.manquee");
            }
            if (e.ConfsVues.Count > EtatManager.CONFS_MAX) e.ConfsVues.RemoveRange(0, e.ConfsVues.Count - EtatManager.CONFS_MAX);
        }

        /// <summary>Post Flux d'un média ou d'un fan sur la carrière du manager (variantes presse.post.mgr.*).</summary>
        void PostManager(string type, string ton, double poids, string club, params (string k, string v)[] vals)
        {
            if (S.Fired && club == S.User) return;
            var h = AleaMgr("post", type, S.Season, S.Week, Mgr().Nid++);
            var a = type.EndsWith(".fan", StringComparison.Ordinal) ? Fan(h, club) : type.EndsWith(".caster", StringComparison.Ordinal) ? Caster(h) : DeMedia(MediaAuHasard(h));
            Post(type, h, a, ton, poids, V(vals), club);
        }

        /* ---------- offres d'emploi ---------- */
        void OffresSemaine(EtatManager e)
        {
            foreach (var o in e.Offres.Where(EstActive).ToList())
                if (SemAbs > o.Expire)
                {
                    o.Etape = "expiree"; FermerMessage(o);
                    NewsAdd(Langue.TxFr("coeur.mgr.expire.t", ("c", Team(o.Club)?.Name ?? "")), Langue.TxFr("coeur.mgr.expire.1", ("c", Team(o.Club)?.Name ?? "")));
                }
            if (S.Fired || S.Chomage != null || S.Event != null && !S.Event.Done) return;
            if (Array.IndexOf(SEMAINES_OFFRES, S.Week) < 0 || e.Offres.Any(EstActive)) return;
            if (e.Offres.Count(o => o.S == S.Season) >= OFFRES_PAR_SAISON || e.Rep < REP_OFFRES) return;
            var h = AleaMgr("offre", S.Season, S.Week);
            if (h.Rnd() >= ChanceOffre(e.Rep)) return;
            var t = ClubInteresse(h);
            if (t != null) Approcher(t);
        }

        /// <summary>Chance qu'un club approche le manager à une fenêtre (0 sous 25 de réputation, 75 % au plus).</summary>
        public static double ChanceOffre(double rep) => Clamp((rep - 20) / 55, 0, .75);

        /// <summary>Un club qui peut viser ce manager : pas plus de 15 points au-dessus de sa réputation, pas nettement plus petit que son club.</summary>
        Equipe ClubInteresse(Hasard h)
        {
            var e = Mgr(); var u = U();
            var deja = e.Offres.Where(o => o.S == S.Season).Select(o => o.Club).ToList();
            var pool = S.Teams.Valeurs().Where(t => t.Id != S.User && !deja.Contains(t.Id) && t.Rep <= e.Rep + 15 && t.Rep >= u.Rep - 8).ToList();
            pool = TriJs.Trier(pool, (a, b) => { double d = b.Rep - a.Rep; return d != 0 ? d : string.CompareOrdinal(a.Id, b.Id); }).Take(5).ToList();
            return pool.Count == 0 ? null : pool[(int)Math.Floor(h.Rnd() * pool.Count)];
        }

        /// <summary>Approche discrète d'un club (aussi pour les tests et les captures). Aucun club n'approche un manager sous
        /// <see cref="REP_OFFRES"/> de réputation : le seuil affiché par l'écran Carrière vaut pour tous les chemins.</summary>
        public OffreEmploi Approcher(Equipe t)
        {
            var e = Mgr(); if (e == null || t == null || t.Id == S.User || e.Rep < REP_OFFRES) return null;
            var o = new OffreEmploi { Id = "o" + e.Nid++, Club = t.Id, Etape = "approche", S = S.Season, W = S.Week, Expire = SemAbs + DELAI_REPONSE };
            e.Offres.Add(o);
            if (e.Offres.Count > EtatManager.OFFRES_MAX) e.Offres.RemoveRange(0, e.Offres.Count - EtatManager.OFFRES_MAX);
            o.Msg = NewsAdd(Langue.TxFr("coeur.mgr.approche.t", ("c", t.Name)), Langue.TxFr("coeur.mgr.approche.1", ("c", t.Name)), new ActionMessage { Type = "mgrOffre", Pid = o.Id, From = t.Id }).Id;
            return o;
        }

        void FermerMessage(OffreEmploi o) { var m = S.Inbox.FirstOrDefault(x => x.Id == o.Msg); if (m?.Act != null) { m.Act.Done = true; m.Read = true; } }

        ResultatManager Refus(string raison) => new ResultatManager { Ok = false, Raison = "mgr.err." + raison };

        /// <summary>API UI : réponse à l'approche discrète (oui = accepter l'entretien). Une fuite peut fâcher le propriétaire et le vestiaire.</summary>
        public ResultatManager RepondreApproche(string id, bool oui)
        {
            var o = OffreDe(id); var t = o != null ? Team(o.Club) : null;
            if (o == null || t == null || o.Etape != "approche") return Refus("offre");
            FermerMessage(o);
            if (!oui) { o.Etape = "declinee"; return new ResultatManager { Ok = true, Offre = o }; }
            o.Etape = "entretien"; o.Expire = SemAbs + DELAI_REPONSE;
            o.Msg = NewsAdd(Langue.TxFr("coeur.mgr.entretien.t", ("c", t.Name)), Langue.TxFr("coeur.mgr.entretien.1", ("c", t.Name)), new ActionMessage { Type = "mgrOffre", Pid = o.Id, From = t.Id }).Id;
            var h = AleaMgr("fuite", o.Id);
            if (S.Week >= 2 && S.Week <= 19 && h.Rnd() < .3 && !S.Fired)
            {
                var u = U();
                S.Board.Conf = Clamp(S.Board.Conf - 4, 0, 100);
                foreach (var pid in u.Roster) { var r = Rel(pid); r.Conf = Clamp(r.Conf - 3, 0, 100); }
                NewsAdd(Langue.TxFr("coeur.mgr.fuite.t", ("c", t.Name)), Langue.TxFr("coeur.mgr.fuite.1", ("c", t.Name), ("u", u.Name)));
                PostManager("mgr.fuite.media", "neg", 2, S.User, ("man", S.Man), ("c", t.Name), ("u", u.Name));
            }
            return new ResultatManager { Ok = true, Offre = o };
        }

        /// <summary>Profil du propriétaire : ambition (grand club, veut des titres), projet (club moyen, veut progresser), modeste (petit budget).</summary>
        public static string ProfilClub(Equipe t) => t.Rep >= 70 ? "ambition" : t.Rep >= 40 ? "projet" : "modeste";
        static readonly string[] SUJETS_ENTRETIEN = { "objectif", "effectif", "budget" };
        static readonly Dictionary<string, string[]> REPONSES_ENTRETIEN = new Dictionary<string, string[]>
        {
            ["objectif"] = new[] { "titre", "progresser", "stabilite" }, ["effectif"] = new[] { "stars", "jeunes", "garder" }, ["budget"] = new[] { "investir", "equilibre", "economies" },
        };
        /// <summary>Ce que chaque profil de propriétaire pense de chaque réponse (0 à 3).</summary>
        static readonly Dictionary<string, Dictionary<string, int>> GOUTS = new Dictionary<string, Dictionary<string, int>>
        {
            ["ambition"] = new Dictionary<string, int> { ["titre"] = 3, ["progresser"] = 2, ["stabilite"] = 0, ["stars"] = 3, ["garder"] = 2, ["jeunes"] = 1, ["investir"] = 3, ["equilibre"] = 2, ["economies"] = 0 },
            ["projet"] = new Dictionary<string, int> { ["titre"] = 1, ["progresser"] = 3, ["stabilite"] = 1, ["stars"] = 1, ["garder"] = 2, ["jeunes"] = 3, ["investir"] = 1, ["equilibre"] = 3, ["economies"] = 2 },
            ["modeste"] = new Dictionary<string, int> { ["titre"] = 0, ["progresser"] = 2, ["stabilite"] = 3, ["stars"] = 0, ["garder"] = 2, ["jeunes"] = 3, ["investir"] = 0, ["equilibre"] = 2, ["economies"] = 3 },
        };

        /// <summary>API UI : les 3 questions de l'entretien (texte T(q.Cle, ("c", club)) ; réponses T("mgr.ent.r." + r)). Profil : T("mgr.profil." + ProfilClub(t)).</summary>
        public List<QuestionEntretien> Entretien(string id)
        {
            var o = OffreDe(id); if (o == null || o.Etape != "entretien") return new List<QuestionEntretien>();
            return SUJETS_ENTRETIEN.Select(s => new QuestionEntretien { Sujet = s, Cle = "mgr.ent.q." + s, Reponses = REPONSES_ENTRETIEN[s].Select(r => "mgr.ent.r." + r).ToList() }).ToList();
        }

        /// <summary>API UI : réponses à l'entretien, une par question, dans l'ordre (« titre », « jeunes »… ou « mgr.ent.r.titre »).
        /// Score 0 à 9 selon le profil du propriétaire ; succès si score + (réputation − réputation du club) / 10 + hasard × 2 ≥ 5.
        /// Promettre un titre relève l'objectif d'un cran, promettre la stabilité le baisse d'un cran.</summary>
        public ResultatManager RepondreEntretien(string id, IList<string> reponses)
        {
            var o = OffreDe(id); var t = o != null ? Team(o.Club) : null; var e = Mgr();
            if (o == null || t == null || o.Etape != "entretien") return Refus("offre");
            var rs = (reponses ?? new List<string>()).Select(r => r == null ? null : r.StartsWith("mgr.ent.r.", StringComparison.Ordinal) ? r.Substring(10) : r).ToList();
            if (rs.Count != 3) return Refus("entretien");
            for (int i = 0; i < 3; i++) if (!REPONSES_ENTRETIEN[SUJETS_ENTRETIEN[i]].Contains(rs[i])) return Refus("entretien");
            FermerMessage(o);
            var gout = GOUTS[ProfilClub(t)];
            o.Reponses = rs; o.Score = rs.Sum(r => gout[r]);
            var h = AleaMgr("entretien", o.Id);
            double note = o.Score + (e.Rep - t.Rep) / 10 + h.Rnd() * 2;
            if (note < 5)
            {
                o.Etape = "refusee";
                NewsAdd(Langue.TxFr("coeur.mgr.refus.t", ("c", t.Name)), Langue.TxFr("coeur.mgr.refus.1", ("c", t.Name)));
                return new ResultatManager { Ok = true, Offre = o };
            }
            var obj = ObjFor(t); int i0 = obj.I + (rs[0] == "titre" ? 1 : rs[0] == "stabilite" ? -1 : 0);
            obj = ObjDe((int)Clamp(i0, 0, OBJ.Length - 1), ObjR(t.Region), obj.N);
            o.ObjI = obj.I; o.Obj = obj.Text; o.Dur = o.Score >= 7 ? 3 : 2;
            o.Sal = RoundJs(SalMgr(t.Rep) * (1 + Math.Max(0, e.Rep - 40) / 200 + o.Score * .02) * 10) / 10;
            o.Conf = Clamp(48 + o.Score * 2, 45, 70);
            o.Etape = "offre"; o.Expire = SemAbs + DELAI_REPONSE;
            o.Msg = NewsAdd(Langue.TxFr("coeur.mgr.offre.t", ("c", t.Name)), Langue.TxFr("coeur.mgr.offre.1", ("c", t.Name), ("d", o.Dur), ("s", Virgule(o.Sal)), ("o", o.Obj)),
                new ActionMessage { Type = "mgrOffre", Pid = o.Id, From = t.Id }).Id;
            return new ResultatManager { Ok = true, Offre = o };
        }

        /// <summary>API UI : pourquoi on ne peut pas changer de club maintenant (clé mgr.err.*), null si c'est possible.</summary>
        public string BlocageChangement()
        {
            if (S.Chomage != null || S.Fired) return "mgr.err.sansclub";
            if (S.Event != null && !S.Event.Done) return "mgr.err.tournoi";
            return null;
        }

        /// <summary>API UI : réponse à l'offre de contrat. Oui = changement de club immédiat (impossible pendant un tournoi).</summary>
        public ResultatManager RepondreOffreEmploi(string id, bool oui)
        {
            var o = OffreDe(id); var t = o != null ? Team(o.Club) : null;
            if (o == null || t == null || o.Etape != "offre") return Refus("offre");
            if (!oui) { o.Etape = "declinee"; FermerMessage(o); return new ResultatManager { Ok = true, Offre = o }; }
            string b = BlocageChangement(); if (b != null) return new ResultatManager { Ok = false, Raison = b, Offre = o };
            FermerMessage(o); o.Etape = "acceptee";
            var old = U(); double d0 = Mgr().Rep;
            ChangerDeClub(old, t, o);
            return new ResultatManager { Ok = true, Offre = o, DRep = RoundJs((Mgr().Rep - d0) * 10) / 10 };
        }

        /// <summary>Le manager quitte old pour t avec le contrat de l'offre : staff, budget, objectifs du nouveau propriétaire, effectif.</summary>
        void ChangerDeClub(Equipe old, Equipe t, OffreEmploi o)
        {
            var p = PassageEnCours(); if (p != null) { p.Fin = S.Season; p.Sortie = "depart"; }
            bool enSaison = S.Week >= 2 && S.Week <= 19;
            if (enSaison) PostManager("mgr.depart.fan", "neg", 2, old.Id, ("man", S.Man), ("c", t.Name), ("u", old.Name));
            old.Budget = S.Budget ?? old.Budget;
            t.Staff = old.Staff; old.Staff = null;
            foreach (var id in new[] { t.Staff.Coach, t.Staff.Assistant, t.Staff.Analyst, t.Staff.Psy }.Concat(t.Staff.Scouts))
                if (id != null && S.Staff.Contient(id)) S.Staff[id].Team = t.Id;
            t.Tac = t.Tac ?? new Tactique { Tempo = 1, Press = 1, Boost = 1, Style = "mix", Demo = 1, Kick = "std" };
            foreach (var m in S.Inbox.Where(x => x.Act != null && x.Act.Type == "mgrCtr" && x.Act.Done != true)) m.Act.Done = true;
            S.User = t.Id; S.Budget = t.Budget; S.Fired = false; S.FinContrat = null;
            var obj = ObjDe(o.ObjI >= 0 ? o.ObjI : ObjFor(t).I, ObjR(t.Region), ObjFor(t).N);
            S.Board = new Conseil { Conf = o.Conf, C0 = o.Conf, Obj = obj };
            S.Sb = new SaisonBilan(); S.Contrat = new ContratManager { Dur = o.Dur, Sal = o.Sal, S = S.Season };
            foreach (var id in t.Roster) S.Know[id] = 100;
            M.FixStarters(t); FillAI(old);
            if (t.Rep > old.Rep + 5) RepAjouter(REP_PROMOTION, "promotion");
            ApresChangementClub(old, t, o);
            NewsAdd(Langue.TxFr("coeur.m.bienvenue", ("a", t.Name)), Langue.TxFr("coeur.mgr.arrivee.1", ("d", o.Dur), ("s", Virgule(o.Sal)), ("o", obj.Text), ("b", Eur(S.Budget.Value)), ("c", t.Name)));
        }

        /// <summary>Commun aux changements de club (offre acceptée ou poste pris au chômage) : installations du club, vestiaire,
        /// négociations, presse, palmarès, managers de l'ordinateur.</summary>
        void ApresChangementClub(Equipe old, Equipe t, OffreEmploi o)
        {
            var e = Mgr();
            if (S.Inst != null) e.InstClubs[old.Id] = S.Inst;
            if (S.Camp != null) e.CampClubs[old.Id] = S.Camp;
            S.Inst = e.InstClubs.Ou(t.Id); S.Camp = e.CampClubs.Ou(t.Id);
            e.InstClubs.Retirer(t.Id); e.CampClubs.Retirer(t.Id);
            S.Picks = null; S.Form = new List<string>(); S.Focus = new Ordre<string>();
            if (S.Merc != null) S.Merc.Negos.Clear();
            if (S.Vest != null)
            {
                foreach (var id in old.Roster) S.Vest.Rel.Retirer(id);
                S.Vest.Prom.RemoveAll(x => old.Roster.Contains(x.Pid));
            }
            // la réputation précède le manager : confiance de départ du nouveau vestiaire
            foreach (var id in t.Roster) { var r = Rel(id); r.Conf = Clamp(r.Conf + (e.Rep - 40) / 5, 0, 100); }
            if (S.Presse != null)
            {
                S.Presse.Fans = Clamp(50 + (t.Rep - 50) * .2, 30, 70); S.Presse.Attentes = Clamp(t.Rep, 10, 90);
                S.Presse.Riv = new Ordre<Rivalite>(); S.Presse.AttPlace = 0; S.Presse.AttEvent = null;
            }
            foreach (var x in e.Clubs.Where(c => c.Fin == 0)) { x.Fin = S.Season; x.Sortie = x.Sortie ?? "depart"; }
            e.Clubs.Add(new PassageClub { Club = t.Id, Nom = t.Name, Debut = S.Season });
            e.Serie = 0;
            foreach (var x in e.Offres.Where(EstActive)) { x.Etape = "expiree"; FermerMessage(x); }
            // managers de l'ordinateur : celui du nouveau club perd sa place, l'ancien club en nomme un
            AssurerIA(old.Id);
            var chasse = IaDe(t);
            if (chasse != null) { chasse.Club = null; Mouvement(chasse.Nom, t.Id, null, "licencie"); }
            var rempl = Nommer(old, chasse?.Id);
            Mouvement(rempl.Nom, null, old.Id, "remplace");
            NewsMonde(Langue.TxFr("coeur.mgr.ia.remplace.t", ("c", old.Name), ("m", rempl.Nom)), Langue.TxFr("coeur.mgr.ia.remplace.1", ("m", rempl.Nom), ("man", S.Man), ("c", old.Name)));
            PostManager("mgr.arrivee.media", "neu", 2, t.Id, ("man", S.Man), ("c", t.Name), ("u", old.Name));
        }

        /// <summary>API UI : démission, possible à tout moment hors tournoi en cours. Réputation −5 en pleine saison (−2 à l'intersaison
        /// ou en fin de contrat), moral du vestiaire quitté en baisse ; des clubs proposent un poste selon la réputation.</summary>
        public ResultatManager Demissionner()
        {
            var e = Mgr(); var u = U();
            if (e == null || u == null) return Refus("sansclub");
            string b = BlocageChangement(); if (b != null) return new ResultatManager { Ok = false, Raison = b };
            bool propre = S.Week <= 1 || S.Week >= 18 || ContratFin() == S.Season && S.Week >= 14;
            double d = RepAjouter(propre ? REP_DEMISSION_PROPRE : REP_DEMISSION, "demission");
            foreach (var pid in u.Roster) { var p = Pl(pid); if (p != null) p.Mor = Clamp(p.Mor - (propre ? 2 : 5), 5, 100); }
            var pa = PassageEnCours(); if (pa != null) { pa.Fin = S.Season; pa.Sortie = "demission"; }
            foreach (var m in S.Inbox.Where(x => x.Act != null && x.Act.Type == "mgrCtr" && x.Act.Done != true)) m.Act.Done = true;
            if (S.Contrat != null) S.Contrat.Attente = null;
            var offres = e.Offres.Where(o => o.Etape == "offre").Select(o => o.Club).ToList();
            foreach (var o in e.Offres.Where(EstActive)) { o.Etape = "expiree"; FermerMessage(o); }
            offres.AddRange(OffresSelonReputation(offres, e.Rep >= 60 ? 3 : e.Rep >= 35 ? 2 : 1, "demission"));
            // chômage : l'écran SansClub montre « Nouveau départ » pour la raison « refus »
            S.Chomage = new Chomage { From = u.Id, Offers = offres, Raison = "refus" }; S.Fired = true; S.FinContrat = null;
            e.ChomageVu = u.Id + "|" + S.Season;
            string suite = offres.Count == 0 ? Langue.TxFr("coeur.mgr.chomage.0") : offres.Count == 1 ? Langue.TxFr("coeur.mgr.chomage.1") : Langue.TxFr("coeur.mgr.chomage.n", ("n", offres.Count));
            NewsAdd(Langue.TxFr("coeur.mgr.demission.t", ("c", u.Name)), Langue.TxFr("coeur.mgr.demission.1", ("c", u.Name)) + " " + suite);
            PostManager("mgr.demission.media", "neg", 2, null, ("man", S.Man), ("c", u.Name));
            return new ResultatManager { Ok = true, DRep = d };
        }

        /* ---------- managers de l'ordinateur ---------- */
        /// <summary>Crée les managers de l'ordinateur au besoin (un par club, noms du circuit : ManagerDe).</summary>
        void AssurerIA(string sauf = null)
        {
            var e = Mgr(); if (e == null) return;
            foreach (var t in S.Teams.Valeurs())
                if (t.Id != S.User && t.Id != sauf) IaDe(t);
        }

        /// <summary>Manager de l'ordinateur d'un club (créé avec le nom du circuit s'il n'existe pas encore).</summary>
        ManagerIA IaDe(Equipe t)
        {
            var e = Mgr(); var m = e.Ia.Valeurs().FirstOrDefault(x => x.Club == t.Id);
            if (m != null) return m;
            var c = Circuit(); string nom;
            if (!c.Managers.Essayer(t.Id, out nom)) nom = t.Id == S.User ? null : ManagerDe(t.Id);
            if (nom == null) return null;
            // un nom déjà porté (autre manager, staff, journaliste) : on en invente un autre, le circuit le reprend
            if (NomsPortes(sansCircuit: t.Id).Contains(nom)) { nom = NomLibre(AleaMgr("ia-nom", t.Id)); c.Managers[t.Id] = nom; }
            var h = AleaMgr("ia", t.Id);
            m = new ManagerIA { Id = "mi" + e.Nid++, Nom = nom, Club = t.Id, Rep = RoundJs(Clamp(t.Rep * .8 + (h.Rnd() - .5) * 16, 5, 95)), Debut = S.Season };
            e.Ia[m.Id] = m;
            return m;
        }

        /// <summary>Nom déjà porté dans le monde : un autre manager, un membre du staff, un journaliste des conférences, vous.</summary>
        bool NomPris(string nom) => NomsPortes().Contains(nom);

        /// <summary>Un nom de manager inventé que personne ne porte encore (12 essais, puis le dernier tiré).</summary>
        string NomLibre(Hasard h)
        {
            string nom = h.Pick(FIRST) + " " + h.Pick(LAST);
            for (int i = 0; i < 12 && NomPris(nom); i++) nom = h.Pick(FIRST) + " " + h.Pick(LAST);
            return NomUnique(nom, "mgr");
        }

        /// <summary>Nomme un manager à la tête d'un club : le meilleur sans poste à la hauteur, sinon un nouveau nom inventé.</summary>
        ManagerIA Nommer(Equipe t, string sauf = null)
        {
            var e = Mgr();
            var libre = e.Ia.Valeurs().Where(m => m.Club == null && m.Id != sauf && m.Rep >= t.Rep * .5).OrderByDescending(m => m.Rep).FirstOrDefault();
            if (libre == null)
            {
                var h = AleaMgr("nom", e.Nid);
                string nom = NomLibre(h);
                libre = new ManagerIA { Id = "mi" + e.Nid++, Nom = nom, Rep = RoundJs(Clamp(t.Rep * .6, 5, 80)), Debut = S.Season, Clubs = 0 };
                e.Ia[libre.Id] = libre;
            }
            libre.Club = t.Id; libre.Clubs++;
            Circuit().Managers[t.Id] = libre.Nom;
            return libre;
        }

        void Mouvement(string nom, string de, string vers, string type)
        {
            var e = Mgr();
            e.Mouv.Insert(0, new MouvementManager { S = S.Season, Nom = nom, De = de, Vers = vers, Type = type });
            if (e.Mouv.Count > EtatManager.MOUV_MAX) e.Mouv.RemoveRange(EtatManager.MOUV_MAX, e.Mouv.Count - EtatManager.MOUV_MAX);
        }

        /// <summary>Fin de saison : les managers de l'ordinateur qui ont déçu (3 places ou plus sous leur rang attendu dans la région : 45 %, 5 places : 75 % ;
        /// un peu sous le rang : 6 %) sont remerciés ; ceux qui ont brillé (2 places au-dessus) peuvent être recrutés par un club plus grand. Deux posts Flux par saison au plus (les plus grands clubs) ; tout est dans MouvementsManagers().</summary>
        void CarrouselManagers()
        {
            var e = Mgr(); AssurerIA();
            var h = AleaMgr("carrousel", S.Season);
            var rep0 = S.Circuit?.Rep0; var deltas = new Ordre<int>();
            foreach (var reg in REG)
            {
                var ts = S.Teams.Valeurs().Where(t => t.Region == reg.Cle).ToList();
                var att = TriJs.Trier(ts.ToList(), (a, b) => { double d = (rep0?.Ou(b.Id, b.Rep) ?? b.Rep) - (rep0?.Ou(a.Id, a.Rep) ?? a.Rep); return d != 0 ? d : string.CompareOrdinal(a.Id, b.Id); });
                var obt = TriJs.Trier(ts.ToList(), (a, b) => { double d = b.Pts.Ss - a.Pts.Ss; return d != 0 ? d : string.CompareOrdinal(a.Id, b.Id); });
                foreach (var t in ts) deltas[t.Id] = obt.IndexOf(t) - att.IndexOf(t);
            }
            var champions = new HashSet<string>((S.Circuit?.Epreuves ?? new List<EpreuveJouee>()).Where(x => x.Vainqueur != null).Select(x => x.Vainqueur));
            var vires = new List<Equipe>(); var brillants = new List<ManagerIA>();
            string prime = S.Circuit?.Palmares.FirstOrDefault(x => x.Saison == S.Season)?.Manager?.Equipe; // le meilleur manager de la saison prolonge
            foreach (var m in e.Ia.Valeurs())
            {
                if (m.Club == null) { m.Rep = Math.Max(5, m.Rep - 2); continue; }
                var t = Team(m.Club); if (t == null || t.Id == S.User) { m.Club = null; continue; }
                int dl = deltas.Ou(t.Id, 0);
                if (champions.Contains(t.Id)) { m.Titres++; m.Rep += 5; }
                m.Rep = RoundJs(Clamp(m.Rep * .85 + t.Rep * .15 - dl * 1.5, 5, 99));
                double x = h.Rnd();
                if (t.Id == prime) continue;
                if (dl >= 3 && x < (dl >= 5 ? .75 : .45) || dl >= 1 && x < .06) vires.Add(t);
                else if (dl <= -2) brillants.Add(m);
            }
            int annonces = 0;
            foreach (var t in TriJs.Trier(vires, (a, b) => { double d = b.Rep - a.Rep; return d != 0 ? d : string.CompareOrdinal(a.Id, b.Id); }))
            {
                var parti = e.Ia.Valeurs().First(m => m.Club == t.Id);
                parti.Club = null; parti.Rep = Math.Max(5, parti.Rep - 6);
                Mouvement(parti.Nom, t.Id, null, "licencie");
                var star = brillants.Where(m => m.Club != null && Team(m.Club) != null && Team(m.Club).Rep < t.Rep).OrderByDescending(m => m.Rep).FirstOrDefault();
                ManagerIA nouveau;
                if (star != null && h.Rnd() < .6)
                {
                    var de = Team(star.Club); brillants.Remove(star);
                    star.Club = t.Id; star.Clubs++; Circuit().Managers[t.Id] = star.Nom; nouveau = star;
                    Mouvement(star.Nom, de.Id, t.Id, "recrute");
                    var r = Nommer(de, parti.Id); Mouvement(r.Nom, null, de.Id, "nomme");
                    if (annonces < 2 && S.Presse != null && !S.Fired) { annonces++; PostManager("mgr.ia.recrute.media", "neu", 2, t.Id, ("man", star.Nom), ("c", t.Name), ("u", de.Name)); }
                }
                else { nouveau = Nommer(t, parti.Id); Mouvement(nouveau.Nom, null, t.Id, "nomme"); }
                if (annonces < 2 && S.Presse != null && !S.Fired) { annonces++; PostManager("mgr.ia.vire.media", "neu", 2, t.Id, ("man", parti.Nom), ("c", t.Name), ("u", nouveau.Nom)); }
            }
        }
    }
}
