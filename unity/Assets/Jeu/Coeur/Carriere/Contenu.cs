using System;
using System.Collections.Generic;
using System.Linq;
using Kickdrive.Coeur.Commun;
using Kickdrive.Coeur.Moteur;
using static Kickdrive.Coeur.Commun.Outils;

namespace Kickdrive.Coeur.Carriere
{
    /* =====================================================================================================================
       P20 · Le club qui grandit (#426), zone « majeur » (économie). Règles chiffrées : docs/GDD.md § 21.
       Ce fichier : l'état du club (S.Club, clé « club »), la base de fans (taille, régions, croissance), les créateurs de
       contenu et les streams Glint des joueurs, la collection de maillots et la journée des fans, et la semaine du club.
       Sponsors : Sponsors.cs ; maison d'équipe : MaisonEquipe.cs.
       - Un club non géré ne gagne rien de plus : le sponsor maillot de la ligue paie exactement l'ancien SPONS(réputation),
         tout le reste (partenaires, créateurs, streams en plus, collection, journée des fans, maison) demande une décision.
       - Hasard : générateur dérivé (EtatClub.Graine, semaine, sujet), jamais H : les tirages du monde ne bougent pas.
       - Argent : uniquement par Debiter / Crediter, avec une ligne de finances lisible (catégories dans FinCat).
       Textes : messages du cœur en français (clés coeur.p20.*), traduits à l'affichage ; clés d'écran p20.*.
       ===================================================================================================================== */

    /// <summary>Un créateur de contenu (plateforme inventée Glint). Style : humour, analyse, freestyle, vlog.</summary>
    public sealed class Createur
    {
        public string Id, Nom, Style;
        /// <summary>Abonnés sur Glint.</summary>
        public double Audience;
        /// <summary>Salaire par semaine (€).</summary>
        public double Sal;
        /// <summary>Fiabilité 40 à 95 : plus elle est basse, plus le risque de polémique est grand.</summary>
        public int Fiab;
        /// <summary>Semaine absolue de signature (0 : pas signé).</summary>
        public int Debut;
    }

    /// <summary>Réponse d'une action du club : Ok, clé de texte p20.* (Langue.Tx(Cle, Vals)) et argent manquant.</summary>
    public sealed class ResultatClub
    {
        public bool Ok;
        public string Cle;
        public double Manque;
        public (string k, object v)[] Vals = new (string, object)[0];
        public static ResultatClub Fait(string cle, params (string k, object v)[] vals) => new ResultatClub { Ok = true, Cle = cle, Vals = vals };
        public static ResultatClub Non(string cle, params (string k, object v)[] vals) => new ResultatClub { Ok = false, Cle = cle, Vals = vals };
    }

    /// <summary>État du club qui grandit (S.Club, clé « club » de la sauvegarde) ; null dans une sauvegarde d'avant P20 (recréé au besoin).</summary>
    public sealed class EtatClub
    {
        public long Graine;
        public int Nid = 1;
        /// <summary>Club auquel cet état appartient (un manager qui change de club repart d'un état neuf).</summary>
        public string Equipe;
        /// <summary>Base de fans : taille, taille au début de la saison, part de chaque région (somme 1), historique (une valeur par semaine, 42 au plus).</summary>
        public double Taille, Taille0;
        public Ordre<double> Regions = new Ordre<double>();
        public List<double> Hist = new List<double>();
        public List<ContratSponsor> Sponsors = new List<ContratSponsor>();
        public List<ContratSponsor> Offres = new List<ContratSponsor>();
        /// <summary>Dernière recherche de sponsors (semaine absolue).</summary>
        public int DerRecherche = -99;
        public List<Createur> Createurs = new List<Createur>();
        public List<Createur> Vivier = new List<Createur>();
        /// <summary>Saison du vivier de créateurs.</summary>
        public int VivierS;
        /// <summary>Sessions de stream Glint en plus par semaine (joueur → 0 à 3).</summary>
        public Ordre<int> Streams = new Ordre<int>();
        /// <summary>Pièces de la maison d'équipe (clé → niveau 0 à 5).</summary>
        public Ordre<int> Maison = new Ordre<int>();
        /// <summary>Collection de maillots : dernière (semaine absolue), nombre cette saison, ventes restantes (semaines) et ventes par semaine.</summary>
        public int DerCollection = -99, Collections, VenteRest;
        public double VenteSem;
        public int DerJournee = -99;
        public int DerSem = -99;

        /* ---------- sauvegarde ---------- */
        static JsonNoeud N(double v) => JsonNoeud.De(v);
        static JsonNoeud T(string v) => JsonNoeud.De(v);
        static bool Present(JsonObjet o, string k) => o != null && o.A(k) && !o.Get(k).EstNul;
        static string Txt(JsonObjet o, string k) => Present(o, k) && o.Get(k) is JsonTexte t ? t.V : null;
        static double Nb(JsonObjet o, string k, double d = 0) => Present(o, k) && o.Get(k) is JsonNombre n ? n.V : d;
        static int Ent(JsonObjet o, string k, int d = 0) => (int)Nb(o, k, d);
        static bool Vrai(JsonObjet o, string k) => Present(o, k) && o.Get(k) is JsonBool b && b.V;
        static JsonObjet Obj(JsonObjet o, string k) => Present(o, k) ? o.Get(k) as JsonObjet : null;
        static IEnumerable<JsonObjet> Tab(JsonObjet o, string k) => Present(o, k) && o.Get(k) is JsonTableau t ? t.Elements.OfType<JsonObjet>() : Enumerable.Empty<JsonObjet>();
        static JsonObjet Carte<T>(Ordre<T> v, Func<T, JsonNoeud> f) { var o = new JsonObjet(); foreach (var k in v.Cles) o[k] = f(v[k]); return o; }

        static JsonObjet SponsorJson(ContratSponsor c)
        {
            var j = new JsonObjet();
            j["id"] = T(c.Id); j["m"] = T(c.Marque); j["cat"] = T(c.Cat); j["pl"] = T(c.Place); j["e"] = T(c.Etat);
            j["fx"] = N(c.Fixe); j["t4"] = N(c.Top4); j["ti"] = N(c.Titre); j["d"] = N(c.Duree); j["deb"] = N(c.Debut); j["fin"] = N(c.Fin);
            if (c.Excl) j["ex"] = JsonNoeud.De(true);
            if (c.Ligue) j["lg"] = JsonNoeud.De(true);
            j["sat"] = N(c.Satis); j["sen"] = N(c.Sensib); j["res"] = N(c.Reserve); j["pat"] = N(c.Patience); j["patM"] = N(c.PatMax); j["exp"] = N(c.Expire);
            j["rep0"] = N(c.Rep0); j["base"] = N(c.Base); j["pd"] = N(c.PrefDuree);
            if (c.PrefExcl) j["pex"] = JsonNoeud.De(true);
            j["av"] = N(c.Averti); j["act"] = N(c.DerActiv); j["tours"] = N(c.Tours);
            if (c.Msg != null) j["msg"] = T(c.Msg);
            return j;
        }

        static ContratSponsor LireSponsor(JsonObjet j) => new ContratSponsor
        {
            Id = Txt(j, "id"), Marque = Txt(j, "m"), Cat = Txt(j, "cat"), Place = Txt(j, "pl") ?? "partenaire", Etat = Txt(j, "e") ?? "actif",
            Fixe = Nb(j, "fx"), Top4 = Nb(j, "t4"), Titre = Nb(j, "ti"), Duree = Ent(j, "d", 1), Debut = Ent(j, "deb"), Fin = Ent(j, "fin"), Excl = Vrai(j, "ex"), Ligue = Vrai(j, "lg"),
            Satis = Nb(j, "sat", 60), Sensib = Nb(j, "sen", 1), Reserve = Nb(j, "res", 1.1), Patience = Ent(j, "pat", 2), PatMax = Ent(j, "patM", 3), Expire = Ent(j, "exp"),
            Rep0 = Nb(j, "rep0"), Base = Nb(j, "base"), PrefDuree = Ent(j, "pd", 1), PrefExcl = Vrai(j, "pex"), Averti = Ent(j, "av"), DerActiv = Ent(j, "act", -99),
            Tours = Ent(j, "tours"), Msg = Txt(j, "msg"),
        };

        static JsonObjet CreateurJson(Createur c)
        {
            var j = new JsonObjet();
            j["id"] = T(c.Id); j["n"] = T(c.Nom); j["st"] = T(c.Style); j["aud"] = N(c.Audience); j["sal"] = N(c.Sal); j["fi"] = N(c.Fiab); j["deb"] = N(c.Debut);
            return j;
        }

        static Createur LireCreateur(JsonObjet j) => new Createur
        {
            Id = Txt(j, "id"), Nom = Txt(j, "n"), Style = Txt(j, "st") ?? "humour", Audience = Nb(j, "aud"), Sal = Nb(j, "sal"), Fiab = Ent(j, "fi", 70), Debut = Ent(j, "deb"),
        };

        public static JsonObjet EnJson(EtatClub e)
        {
            var o = new JsonObjet();
            o["g"] = N(e.Graine); o["nid"] = N(e.Nid); o["eq"] = T(e.Equipe); o["fans"] = N(e.Taille); o["fans0"] = N(e.Taille0);
            o["reg"] = Carte(e.Regions, x => N(x));
            var h = new JsonTableau(); foreach (var x in e.Hist) h.Add(N(x)); o["hist"] = h;
            var sp = new JsonTableau(); foreach (var c in e.Sponsors) sp.Add(SponsorJson(c)); o["sp"] = sp;
            var of = new JsonTableau(); foreach (var c in e.Offres) of.Add(SponsorJson(c)); o["off"] = of;
            o["rech"] = N(e.DerRecherche);
            var cr = new JsonTableau(); foreach (var c in e.Createurs) cr.Add(CreateurJson(c)); o["cr"] = cr;
            var vi = new JsonTableau(); foreach (var c in e.Vivier) vi.Add(CreateurJson(c)); o["viv"] = vi;
            o["vivS"] = N(e.VivierS);
            o["str"] = Carte(e.Streams, x => N(x));
            o["mai"] = Carte(e.Maison, x => N(x));
            o["col"] = N(e.DerCollection); o["coln"] = N(e.Collections); o["vr"] = N(e.VenteRest); o["vs"] = N(e.VenteSem);
            o["jf"] = N(e.DerJournee); o["ds"] = N(e.DerSem);
            return o;
        }

        public static EtatClub DepuisJson(JsonObjet o)
        {
            var e = new EtatClub
            {
                Graine = Math.Max(1, (long)Nb(o, "g", 1)), Nid = Ent(o, "nid", 1), Equipe = Txt(o, "eq"), Taille = Nb(o, "fans"), Taille0 = Nb(o, "fans0"),
                DerRecherche = Ent(o, "rech", -99), VivierS = Ent(o, "vivS"), DerCollection = Ent(o, "col", -99), Collections = Ent(o, "coln"), VenteRest = Ent(o, "vr"),
                VenteSem = Nb(o, "vs"), DerJournee = Ent(o, "jf", -99), DerSem = Ent(o, "ds", -99),
            };
            if (Obj(o, "reg") is JsonObjet r) foreach (var k in r.Cles) e.Regions[k] = Nb(r, k);
            if (Present(o, "hist") && o.Get("hist") is JsonTableau ht) foreach (var x in ht.Elements) if (x is JsonNombre n) e.Hist.Add(n.V);
            foreach (var j in Tab(o, "sp")) e.Sponsors.Add(LireSponsor(j));
            foreach (var j in Tab(o, "off")) e.Offres.Add(LireSponsor(j));
            foreach (var j in Tab(o, "cr")) e.Createurs.Add(LireCreateur(j));
            foreach (var j in Tab(o, "viv")) e.Vivier.Add(LireCreateur(j));
            if (Obj(o, "str") is JsonObjet s) foreach (var k in s.Cles) e.Streams[k] = Ent(s, k);
            if (Obj(o, "mai") is JsonObjet m) foreach (var k in m.Cles) e.Maison[k] = Ent(m, k);
            return e;
        }
    }

    public sealed partial class Carriere
    {
        /* ---------- réglages (GDD § 21) ---------- */
        /// <summary>Base de fans : départ 3 000 + réputation² × 10 ; plafond de croissance 2,5 × ce départ ; plancher 0,3 ×.</summary>
        public static double FansDepart(double rep) => RoundJs(3000 + rep * rep * 10);
        public static double FansPlafond(double rep) => FansDepart(rep) * 2.5;
        public const int STREAMS_MAX = 3, CREATEURS_VIVIER = 5, HIST_FANS = 42;
        public const double STREAM_FAT = 2.5;
        /// <summary>Collection de maillots : 8 semaines entre deux, ventes sur 4 semaines.</summary>
        public const int COLLECTION_ECART = 8, COLLECTION_SEM = 4, JOURNEE_ECART = 8;
        public static readonly string[] STYLES_CREATEUR = { "humour", "analyse", "freestyle", "vlog" };
        static readonly string[] CREA_A = { "Kaz", "Lumo", "Vexi", "Tikka", "Norv", "Pyxe", "Zelo", "Makko", "Rheva", "Blix", "Quorra", "Sylo", "Dravi", "Ombri", "Fenno", "Galvi" };
        static readonly string[] CREA_B = { "rune", "lette", "dash", "boo", "vane", "pix", "mare", "zor", "lia", "quin", "tok", "ella" };

        /* ---------- état et hasard dérivé ---------- */
        /// <summary>L'état du club qui grandit (créé au besoin ; neuf si le manager a changé de club).</summary>
        public EtatClub Club()
        {
            var u = U();
            if (S.Club == null || (u != null && S.Club.Equipe != u.Id))
            {
                double rep = u?.Rep ?? 40;
                var e = new EtatClub { Graine = (S.Seed ?? H.Graine) % 2147483646 + 1 + (S.Club != null ? 7919 : 0), Equipe = u?.Id };
                e.Taille = e.Taille0 = FansDepart(rep);
                double autres = REG.Where(r => r.Cle != u?.Region).Sum(r => (double)r.Teams);
                foreach (var r in REG) e.Regions[r.Cle] = r.Cle == u?.Region ? .85 : .15 * r.Teams / Math.Max(1, autres);
                S.Club = e;
                SponsorLigue(e);
            }
            return S.Club;
        }

        Hasard AleaClub(params object[] sels)
        {
            uint x = Personnalites.Empreinte(Club().Graine + "|club|" + string.Join("|", sels));
            var h = new Hasard(x % 2147483646 + 1); h.Rnd();
            return h;
        }

        string IdClub(string pre) { var e = Club(); return pre + e.Nid++; }

        /// <summary>Humeur des fans P12 (0 à 100), 50 sans presse ; lue sans créer l'état de la presse.</summary>
        public double HumeurFans() => S.Presse?.Fans ?? 50;

        static string TxC(string cle, params (string k, object v)[] vals) => Langue.TxFr(cle, vals);

        /* ---------- base de fans ---------- */
        public double FansTaille() => Club().Taille;
        /// <summary>Croissance depuis le début de la saison, en % (peut être négative).</summary>
        public double FansCroissance() { var e = Club(); return e.Taille0 > 0 ? (e.Taille / e.Taille0 - 1) * 100 : 0; }
        /// <summary>Fans par région (clé REG, nombre), la plus grande en tête.</summary>
        public List<(string reg, double fans)> FansParRegion()
        {
            var e = Club();
            return e.Regions.Cles.Select(k => (k, RoundJs(e.Taille * e.Regions[k]))).OrderByDescending(x => x.Item2).ToList();
        }
        /// <summary>Historique de la taille (une valeur par semaine, 42 au plus, la plus ancienne en tête).</summary>
        public IReadOnlyList<double> FansHistorique() => Club().Hist;

        /// <summary>Déplace une part x de la région du club vers les autres régions (résultats internationaux, créateurs freestyle).</summary>
        void FansDiversifier(double x)
        {
            var e = Club(); var u = U(); if (u == null || !e.Regions.Contient(u.Region)) return;
            double s = e.Regions[u.Region], d = s * x; if (s - d < .3) return;
            double autres = e.Regions.Cles.Where(k => k != u.Region).Sum(k => e.Regions[k]);
            e.Regions[u.Region] = s - d;
            foreach (var k in e.Regions.Cles.Where(k => k != u.Region).ToList()) e.Regions[k] += autres > 0 ? d * e.Regions[k] / autres : d / (e.Regions.Count - 1);
        }

        /// <summary>Fans gagnés d'un coup (résultats, journée des fans) : jamais au-delà du plafond.</summary>
        void FansGagner(double pct)
        {
            var e = Club(); double cap = FansPlafond(U().Rep);
            e.Taille = RoundJs(Math.Max(FansDepart(U().Rep) * .3, Math.Max(e.Taille, Math.Min(cap, e.Taille * (1 + pct)))));
        }

        /* ---------- streams Glint des joueurs ---------- */
        public int StreamsDe(string pid) => S.Club?.Streams.Ou(pid, 0) ?? 0;

        /// <summary>Sessions de stream Glint en plus par semaine pour un joueur du club (0 à 3) : revenus et fans, au prix de la fatigue.</summary>
        public ResultatClub ProgrammerStreams(string pid, int sessions)
        {
            var p = S.Players.Ou(pid);
            if (p == null || p.Team != S.User) return ResultatClub.Non("p20.err.joueur");
            int n = (int)Clamp(sessions, 0, STREAMS_MAX);
            var e = Club();
            if (n == 0) e.Streams.Retirer(pid); else e.Streams[pid] = n;
            return ResultatClub.Fait("p20.stream.ok", ("j", p.Nom), ("n", n));
        }

        /// <summary>Revenu d'une session de stream d'un joueur (€), comme un jour « stream » du planning × studio de stream de la maison.</summary>
        public double RevenuSession(Joueur p) => RoundJs(p.Pop * 7 * (1 + InstNiv("str") * .15) * MaisonStream());
        /// <summary>Estimation des revenus de stream de la semaine (planning et sessions en plus), pour l'écran.</summary>
        public double StreamsParSemaine()
        {
            var u = U(); double s = 0; int jours = S.Plan?.Count(x => x == "stream") ?? 0;
            foreach (var id in u.Roster) { var p = Pl(id); s += jours * p.Pop * 7 * (1 + InstNiv("str") * .15) + StreamsDe(id) * RevenuSession(p); }
            return RoundJs(s);
        }

        /* ---------- créateurs de contenu ---------- */
        public IReadOnlyList<Createur> Createurs() => Club().Createurs;
        /// <summary>Créateurs libres cette saison (5, renouvelés à chaque saison).</summary>
        public IReadOnlyList<Createur> VivierCreateurs() { VivierRemplir(); return Club().Vivier; }

        /// <summary>Revenu Glint d'un créateur par semaine (€) : audience × 0,0095 × studio × humeur des fans (0,7 à 1,3) ; « analyse » × 0,8.</summary>
        public double RevenuCreateur(Createur c) => RoundJs(c.Audience * .0095 * MaisonStream() * (.7 + HumeurFans() / 100 * .6) * (c.Style == "analyse" ? .8 : 1));
        /// <summary>Fans gagnés par semaine grâce au créateur (avant le plafond) : audience × 0,4 % ; « humour » × 1,3.</summary>
        public double FansCreateur(Createur c) => c.Audience * .004 * (c.Style == "humour" ? 1.3 : 1) * (1 + MaisonNiv("studio") * .15);

        void VivierRemplir()
        {
            var e = Club();
            if (e.VivierS == S.Season && e.Vivier.Count > 0) return;
            e.VivierS = S.Season; e.Vivier.Clear();
            var h = AleaClub("vivier", S.Season); double a = Attrait();
            var pris = new HashSet<string>(e.Createurs.Select(c => c.Nom));
            for (int i = 0; i < CREATEURS_VIVIER; i++)
            {
                string nom; int g = 0;
                do nom = h.Pick(CREA_A) + h.Pick(CREA_B) + (h.Rnd() < .3 ? h.Ri(2, 99).ToString() : ""); while (pris.Contains(nom) && g++ < 20);
                pris.Add(nom);
                double aud = RoundJs(Math.Exp(Math.Log(8000) + h.Rnd() * (Math.Log(150000) - Math.Log(8000))) * (.6 + a * .4) / 100) * 100;
                e.Vivier.Add(new Createur
                {
                    Id = IdClub("cr"), Nom = nom, Style = STYLES_CREATEUR[h.Ri(0, STYLES_CREATEUR.Length - 1)], Audience = aud,
                    Sal = RoundJs((300 + aud * .008) / 50) * 50, Fiab = h.Ri(40, 95),
                });
            }
        }

        /// <summary>Recrute un créateur du vivier : prime de signature = 2 semaines de salaire ; places = 1 + niveau du studio de stream.</summary>
        public ResultatClub RecruterCreateur(string id)
        {
            var e = Club(); VivierRemplir();
            var c = e.Vivier.FirstOrDefault(x => x.Id == id);
            if (c == null) return ResultatClub.Non("p20.err.createur");
            if (S.Fired) return ResultatClub.Non("p20.err.fired");
            if (e.Createurs.Count >= CreateursMax()) return ResultatClub.Non("p20.crea.plein", ("n", CreateursMax()));
            double prime = c.Sal * 2;
            if (S.Budget < prime) return new ResultatClub { Cle = "p20.err.argent", Manque = prime - S.Budget.Value };
            Debiter(prime, TxC("coeur.p20.f.crea.signe", ("a", c.Nom)));
            e.Vivier.Remove(c); c.Debut = SemAbs; e.Createurs.Add(c);
            var h = AleaClub("crea", c.Id);
            if (PresseActive) Post("club.createur", h, Fan(h, S.User), "pos", 2, V(("c", U().Name), ("j", c.Nom)), S.User);
            return ResultatClub.Fait("p20.crea.signe", ("j", c.Nom));
        }

        /// <summary>Se sépare d'un créateur : indemnité de 4 semaines de salaire.</summary>
        public ResultatClub LibererCreateur(string id)
        {
            var e = Club(); var c = e.Createurs.FirstOrDefault(x => x.Id == id);
            if (c == null) return ResultatClub.Non("p20.err.createur");
            Debiter(c.Sal * 4, TxC("coeur.p20.f.crea.libere", ("a", c.Nom)));
            e.Createurs.Remove(c);
            return ResultatClub.Fait("p20.crea.libere", ("j", c.Nom));
        }

        /* ---------- collection de maillots et journée des fans ---------- */
        /// <summary>Coût de production d'une collection : 12 000 € + 0,15 € par fan.</summary>
        public double CollectionCout() => RoundJs((12000 + Club().Taille * .15) / 500) * 500;
        /// <summary>Ventes attendues : fans × 0,5 € × (0,4 + humeur × 1,2 / 100) × 0,7 par collection déjà lancée cette saison × (1 + studio × 5 %).</summary>
        public double CollectionVentes()
        {
            var e = Club();
            return RoundJs(e.Taille * .5 * (.4 + HumeurFans() / 100 * 1.2) * Math.Pow(.7, e.Collections) * (1 + MaisonNiv("studio") * .05) / 100) * 100;
        }
        public int CollectionDans() { var e = Club(); return Math.Max(0, e.DerCollection + COLLECTION_ECART - SemAbs); }

        /// <summary>Lance une collection de maillots (production payée tout de suite, ventes sur 4 semaines) ; humeur des fans +1.</summary>
        public ResultatClub LancerCollection()
        {
            var e = Club();
            if (S.Fired) return ResultatClub.Non("p20.err.fired");
            if (e.VenteRest > 0 || CollectionDans() > 0) return ResultatClub.Non("p20.col.attente", ("n", Math.Max(CollectionDans(), e.VenteRest)));
            double c = CollectionCout(), v = CollectionVentes();
            if (!Payer(c, TxC("coeur.p20.f.col.prod"))) return new ResultatClub { Cle = "p20.err.argent", Manque = c - S.Budget.Value };
            e.DerCollection = SemAbs; e.Collections++; e.VenteRest = COLLECTION_SEM; e.VenteSem = RoundJs(v / COLLECTION_SEM);
            if (S.Presse != null) Fans(1);
            var h = AleaClub("col", SemAbs);
            if (PresseActive) Post("club.collection", h, Fan(h, S.User), "pos", 2, V(("c", U().Name)), S.User);
            return ResultatClub.Fait("p20.col.ok", ("v", Eur(v)));
        }

        /// <summary>Spectateurs attendus à une journée des fans : min(500 + réputation × 30, fans × 5 % × (0,5 + humeur / 100)).</summary>
        public double JourneeSpectateurs() => RoundJs(Math.Min(500 + U().Rep * 30, Club().Taille * .05 * (.5 + HumeurFans() / 100)));
        public const double JOURNEE_PRIX = 15, JOURNEE_FIXE = 6000, JOURNEE_PAR_FAN = 4;
        public double JourneeCout() => RoundJs(JOURNEE_FIXE + JourneeSpectateurs() * JOURNEE_PAR_FAN);
        public double JourneeRecette() => RoundJs(JourneeSpectateurs() * JOURNEE_PRIX);
        public int JourneeDans() => Math.Max(0, Club().DerJournee + JOURNEE_ECART - SemAbs);

        /// <summary>Organise une journée des fans (pas pendant un tournoi) : billetterie, humeur +4, fans +1,5 %, sponsors +5, joueurs fatigue +4 et moral +2.</summary>
        public ResultatClub OrganiserJourneeFans()
        {
            var e = Club();
            if (S.Fired) return ResultatClub.Non("p20.err.fired");
            if (S.Event != null) return ResultatClub.Non("p20.jf.tournoi");
            if (JourneeDans() > 0) return ResultatClub.Non("p20.jf.attente", ("n", JourneeDans()));
            double c = JourneeCout(), r = JourneeRecette(), n = JourneeSpectateurs();
            if (!Payer(c, TxC("coeur.p20.f.jf.cout"))) return new ResultatClub { Cle = "p20.err.argent", Manque = c - S.Budget.Value };
            Crediter(r, TxC("coeur.p20.f.jf.billets"));
            e.DerJournee = SemAbs;
            if (S.Presse != null) Fans(4);
            FansGagner(.015);
            foreach (var s in e.Sponsors.Where(x => !x.Ligue)) s.Satis = Clamp(s.Satis + 5, 0, 100);
            foreach (var id in U().Roster) { var p = Pl(id); p.Fat = Clamp(p.Fat + 4, 0, 100); p.Mor = Clamp(p.Mor + 2, 5, 100); }
            var h = AleaClub("jf", SemAbs);
            if (PresseActive) Post("club.journee", h, Fan(h, S.User), "pos", 2, V(("c", U().Name), ("n", NombreJs(n))), S.User);
            return ResultatClub.Fait("p20.jf.ok", ("n", NombreJs(n)), ("v", Eur(r - c)));
        }

        /* ---------- la semaine du club (appelée par Weekly, après les salaires) ---------- */
        void ClubSemaine(int joursStream)
        {
            var u = U(); if (u == null) return;
            var e = Club(); int w = SemAbs;
            if (e.DerSem == w) return;
            e.DerSem = w;
            var h = AleaClub("sem", w);
            double humeur = HumeurFans();

            // maison d'équipe : moral, récupération, entretien
            double mor = MaisonMoral(), rec = MaisonRecup();
            if (mor != 0 || rec != 0) foreach (var id in u.Roster) { var p = Pl(id); p.Mor = Clamp(p.Mor + mor, 5, 100); p.Fat = Clamp(p.Fat - rec, 0, 100); }
            double entr = MaisonEntretien();
            if (entr > 0) Debiter(entr, TxC("coeur.p20.f.maison.entr"));

            // streams Glint des joueurs
            double revS = 0, gStream = joursStream * .002 * (1 + MaisonNiv("studio") * .15);
            foreach (var pid in e.Streams.Cles.ToList())
            {
                var p = S.Players.Ou(pid); int n = e.Streams[pid];
                if (p == null || p.Team != S.User || n <= 0) { e.Streams.Retirer(pid); continue; }
                revS += n * RevenuSession(p);
                gStream += n * p.Pop / 100 * .0015 * (1 + MaisonNiv("studio") * .15);
                var c = Personnalites.De(p);
                p.Fat = Clamp(p.Fat + n * STREAM_FAT, 0, 100);
                p.Pop = Clamp(p.Pop + n * .25, 0, 100);
                p.Mor = Clamp(p.Mor + (c.Ego >= 13 ? .5 * n : c.Pro >= 14 ? -.7 * n : n >= 3 ? -.6 : 0), 5, 100);
            }
            if (revS > 0) Crediter(RoundJs(revS), TxC("coeur.p20.f.streams"));

            // créateurs de contenu
            double revC = 0, salC = 0, fansC = 0;
            foreach (var c in e.Createurs.ToList())
            {
                revC += RevenuCreateur(c); salC += c.Sal; fansC += FansCreateur(c);
                if (c.Style == "freestyle") FansDiversifier(.002);
                if (c.Style == "vlog") foreach (var id in u.Roster) { var p = Pl(id); p.Pop = Clamp(p.Pop + .1, 0, 100); p.Mor = Clamp(p.Mor + .2, 5, 100); }
                if (c.Style == "analyse") foreach (var s in e.Sponsors.Where(x => !x.Ligue)) s.Satis = Clamp(s.Satis + .5, 0, 100);
                if (h.Rnd() < (100 - c.Fiab) / 100.0 * .03)
                {
                    if (S.Presse != null) Fans(-3);
                    e.Taille *= .995;
                    foreach (var s in e.Sponsors.Where(x => !x.Ligue)) s.Satis = Clamp(s.Satis - 6, 0, 100);
                    NewsAdd(TxC("coeur.p20.crea.polemique.t", ("a", c.Nom)), TxC("coeur.p20.crea.polemique.d", ("a", c.Nom)), new ActionMessage { Type = "createur", Pid = c.Id });
                }
                else if (humeur < 25 && h.Rnd() < .1)
                {
                    e.Createurs.Remove(c);
                    NewsAdd(TxC("coeur.p20.crea.part.t", ("a", c.Nom)), TxC("coeur.p20.crea.part.d", ("a", c.Nom), ("b", u.Name)));
                }
            }
            if (revC > 0) Crediter(RoundJs(revC), TxC("coeur.p20.f.crea.rev"));
            if (salC > 0) Debiter(RoundJs(salC), TxC("coeur.p20.f.crea.sal"));

            // collection de maillots
            if (e.VenteRest > 0) { Crediter(e.VenteSem, TxC("coeur.p20.f.col.ventes")); e.VenteRest--; }

            // base de fans : humeur P12, streams, créateurs, plafond selon la réputation
            double cap = FansPlafond(u.Rep), F = e.Taille;
            double g = (humeur - 50) * .0002 + gStream;
            double place = 1 - F / cap;
            double dF = F * g * (g > 0 ? place : 1) + fansC * place - (F > cap ? (F - cap) * .05 : 0);
            e.Taille = RoundJs(Math.Max(FansDepart(u.Rep) * .3, F + dF));
            e.Hist.Add(e.Taille); if (e.Hist.Count > HIST_FANS) e.Hist.RemoveAt(0);

            // sponsors : satisfaction, départs, offres
            SponsorsSemaineClub(h);
        }

        /// <summary>Fin de saison du club (appelée par NewSeason, saison déjà avancée) : contrats de sponsors, vivier de créateurs, collections.</summary>
        void ClubNouvelleSaison()
        {
            if (S.Club == null || U() == null) return;
            var e = Club();
            e.Taille0 = e.Taille; e.Collections = 0;
            SponsorsFinSaison();
            VivierRemplir();
        }

        /// <summary>Résultat du club dans une épreuve (RecordUser) : primes des sponsors, fans et rayonnement à l'étranger.</summary>
        void ClubResultat(string type, int place)
        {
            if (S.User == null || U() == null) return;
            bool lan = type == "major" || type == "worlds";
            if (lan && place <= 4)
            {
                FansGagner(place == 1 ? (type == "worlds" ? .08 : .05) : .02);
                FansDiversifier(place == 1 ? .06 : .03);
                SponsorsPrimes(type, place);
            }
            else if (type == "open" && place == 1) FansGagner(.01);
        }
    }
}
