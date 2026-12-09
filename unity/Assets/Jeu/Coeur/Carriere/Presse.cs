using System;
using System.Collections.Generic;
using System.Linq;
using Kickdrive.Coeur.Commun;
using Kickdrive.Coeur.Moteur;
using static Kickdrive.Coeur.Commun.Outils;

namespace Kickdrive.Coeur.Carriere
{
    /* =====================================================================================================================
       P12 · Presse et fil social inventé (#418). Règles chiffrées : docs/GDD.md § 20.
       - Conférences de presse avant et après les grands matchs (Majors, Mondial, finales, rivalités) : 2 à 4 questions d'un
         journaliste inventé, 3 tons de réponse (confiant, prudent, piquant) aux effets différents selon le caractère (P11).
       - Fil « Flux » (réseau inventé) : posts de fans, de joueurs, de journalistes, de casters, avec j'aime et partages inventés.
         C'est un flux à consulter : seules les conférences et quelques articles « à la une » arrivent dans la boîte.
       - Rumeurs : celles du mercato P13 (seule source), publiées sur Flux par PresseMercato.cs ; articles générés par modèles, rivalités entre clubs, humeur et attentes des fans.
       - Hasard : un générateur dérivé (EtatPresse.Graine, semaine, sujet), jamais H : les tirages du monde ne bougent pas.
       - Tout est borné : FIL_MAX posts, ARTICLES_MAX articles, RUMEURS_MAX rumeurs, CONFS_MAX conférences dans la sauvegarde.
       Textes : un post ou un article garde sa clé de modèle et ses valeurs ; l'écran l'affiche dans la langue choisie avec
       Carriere.Rendu(cle, vals). Les modèles d'articles sont des clés « coeur.presse.art.* » : ceux qui vont dans la boîte
       (à la une) sont écrits en français et traduits à l'affichage comme les autres messages du cœur.
       ===================================================================================================================== */

    /// <summary>Un post du fil Flux. Texte : Carriere.Rendu(Cle, Vals). Auteur : fan, joueur, journaliste, caster, media, club.</summary>
    public sealed class PostFlux
    {
        public string Id, Type, Auteur, Nom, Handle, Pid, Club, Cle, Ton;
        public int S, W, Jaime, Partages;
        /// <summary>Compte certifié (médias, casters, joueurs populaires).</summary>
        public bool Certifie;
        public Ordre<string> Vals = new Ordre<string>();
    }

    /// <summary>Un article. Titre : Carriere.Rendu(Cle + ".t", Vals) ; chapeau : Carriere.Rendu(Cle + ".c", Vals). Une : il est aussi dans la boîte.</summary>
    public sealed class ArticlePresse
    {
        public string Id, Type, Media, Club, Cle, Msg;
        public int S, W;
        public bool Une;
        public Ordre<string> Vals = new Ordre<string>();
    }

    /// <summary>Ancienne rumeur de P12, gardée pour relire les sauvegardes d'avant le lien presse–mercato : elle est versée dans
    /// S.Merc.Rumeurs au chargement (Carriere.RumeursPresseVersMercato) et la liste EtatPresse.Rumeurs reste vide ensuite.</summary>
    public sealed class Rumeur
    {
        public string Id, Pid, Nom, Club, Vers, Type, Media, Etat = "active";
        public int S, W;
        /// <summary>Fiabilité de 0 à 100 (dépend du média).</summary>
        public int Fiabilite;
    }

    /// <summary>Question d'une conférence : texte Carriere.Rendu(Cle, Vals) ; Choix = ton choisi (null tant qu'elle n'a pas de réponse),
    /// Reponse = clé de la phrase du manager.</summary>
    public sealed class QuestionPresse
    {
        public string Sujet, Cle, Pid, Choix, Reponse;
        public Ordre<string> Vals = new Ordre<string>();
    }

    /// <summary>Conférence de presse. Moment avant/apres ; Contexte major, mondial, decisive (demi-finale de LAN), finale, rivalite (avant) ; titre, defaite, rivalite (après) ;
    /// Etat attente, faite, manquee.</summary>
    public sealed class ConferencePresse
    {
        public string Id, Moment, Contexte, Event, Adv, Media, Journaliste, Msg, Etat = "attente";
        public int S, W;
        public List<QuestionPresse> Q = new List<QuestionPresse>();
    }

    /// <summary>Rivalité du club du joueur avec un autre club (score 0 à 100 ; née à 45).</summary>
    public sealed class Rivalite
    {
        public double Score;
        public int Defaites, Victoires, Finales, Transferts;
        /// <summary>Saison où la rivalité est née (0 : pas encore).</summary>
        public int Nee;
    }

    /// <summary>État de la presse (S.Presse, clé « presse » de la sauvegarde) ; null dans une sauvegarde d'avant P12.</summary>
    public sealed class EtatPresse
    {
        public long Graine;
        public int Nid = 1, DerSem = -99, DerCrise = -99, DerSerie = -99, TropheesVus;
        /// <summary>Humeur des fans du club (0 à 100) et leurs attentes (0 à 100).</summary>
        public double Fans = 55, Attentes = 50;
        /// <summary>Place promise devant la presse pour l'épreuve AttEvent (0 : rien de promis).</summary>
        public int AttPlace;
        public string AttEvent, EvCours;
        public List<PostFlux> Fil = new List<PostFlux>();
        public List<ArticlePresse> Articles = new List<ArticlePresse>();
        public List<Rumeur> Rumeurs = new List<Rumeur>();
        public List<ConferencePresse> Confs = new List<ConferencePresse>();
        public Ordre<Rivalite> Riv = new Ordre<Rivalite>();
        /// <summary>Ce qui a déjà été couvert (séries, conférences, épreuves, promesses), VUES_MAX au plus.</summary>
        public List<string> Vues = new List<string>();
        /// <summary>Stats de saison de l'effectif au dernier passage (« gp,g,as,sv,mvp ») et semaines de banc, pour les articles.</summary>
        public Ordre<string> Snap = new Ordre<string>();
        public Ordre<int> Banc = new Ordre<int>();
        /// <summary>Dernières variantes utilisées par modèle (préfixe → clés séparées par des virgules, la plus récente en tête).</summary>
        public Ordre<string> Recents = new Ordre<string>();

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
        static JsonObjet Vals(Ordre<string> v) { var o = new JsonObjet(); foreach (var k in v.Cles) o[k] = T(v[k]); return o; }
        static Ordre<string> LireVals(JsonObjet o) { var v = new Ordre<string>(); if (o != null) foreach (var k in o.Cles) v[k] = Txt(o, k); return v; }

        public static JsonObjet EnJson(EtatPresse e)
        {
            var o = new JsonObjet();
            o["g"] = N(e.Graine); o["nid"] = N(e.Nid); o["ds"] = N(e.DerSem); o["dc"] = N(e.DerCrise); o["dse"] = N(e.DerSerie); o["tv"] = N(e.TropheesVus);
            o["fans"] = N(e.Fans); o["att"] = N(e.Attentes); o["attP"] = N(e.AttPlace); o["attE"] = T(e.AttEvent); o["ev"] = T(e.EvCours);
            var fil = new JsonTableau();
            foreach (var p in e.Fil)
            {
                var j = new JsonObjet();
                j["id"] = T(p.Id); j["s"] = N(p.S); j["w"] = N(p.W); j["ty"] = T(p.Type); j["au"] = T(p.Auteur); j["n"] = T(p.Nom); j["h"] = T(p.Handle);
                if (p.Pid != null) j["pid"] = T(p.Pid);
                if (p.Club != null) j["c"] = T(p.Club);
                j["k"] = T(p.Cle); j["t"] = T(p.Ton); j["l"] = N(p.Jaime); j["p"] = N(p.Partages);
                if (p.Certifie) j["ok"] = JsonNoeud.De(true);
                j["v"] = Vals(p.Vals); fil.Add(j);
            }
            o["fil"] = fil;
            var ar = new JsonTableau();
            foreach (var a in e.Articles)
            {
                var j = new JsonObjet();
                j["id"] = T(a.Id); j["s"] = N(a.S); j["w"] = N(a.W); j["ty"] = T(a.Type); j["m"] = T(a.Media); j["c"] = T(a.Club); j["k"] = T(a.Cle);
                if (a.Une) j["une"] = JsonNoeud.De(true);
                if (a.Msg != null) j["msg"] = T(a.Msg);
                j["v"] = Vals(a.Vals); ar.Add(j);
            }
            o["art"] = ar;
            var ru = new JsonTableau();
            foreach (var r in e.Rumeurs)
            {
                var j = new JsonObjet();
                j["id"] = T(r.Id); j["s"] = N(r.S); j["w"] = N(r.W); j["pid"] = T(r.Pid); j["n"] = T(r.Nom); j["c"] = T(r.Club); j["vers"] = T(r.Vers);
                j["ty"] = T(r.Type); j["m"] = T(r.Media); j["e"] = T(r.Etat); j["f"] = N(r.Fiabilite); ru.Add(j);
            }
            o["rum"] = ru;
            var cf = new JsonTableau();
            foreach (var c in e.Confs)
            {
                var j = new JsonObjet();
                j["id"] = T(c.Id); j["s"] = N(c.S); j["w"] = N(c.W); j["mo"] = T(c.Moment); j["cx"] = T(c.Contexte); j["ev"] = T(c.Event); j["adv"] = T(c.Adv);
                j["m"] = T(c.Media); j["jo"] = T(c.Journaliste); j["msg"] = T(c.Msg); j["e"] = T(c.Etat);
                var q = new JsonTableau();
                foreach (var x in c.Q)
                {
                    var y = new JsonObjet(); y["su"] = T(x.Sujet); y["k"] = T(x.Cle); y["pid"] = T(x.Pid); y["ch"] = T(x.Choix); y["r"] = T(x.Reponse); y["v"] = Vals(x.Vals);
                    q.Add(y);
                }
                j["q"] = q; cf.Add(j);
            }
            o["conf"] = cf;
            var rv = new JsonObjet();
            foreach (var k in e.Riv.Cles)
            {
                var r = e.Riv[k]; var j = new JsonObjet();
                j["sc"] = N(r.Score); j["d"] = N(r.Defaites); j["v"] = N(r.Victoires); j["f"] = N(r.Finales); j["t"] = N(r.Transferts); j["nee"] = N(r.Nee);
                rv[k] = j;
            }
            o["riv"] = rv;
            var vu = new JsonTableau(); foreach (var x in e.Vues) vu.Add(T(x)); o["vues"] = vu;
            o["snap"] = Vals(e.Snap);
            var bc = new JsonObjet(); foreach (var k in e.Banc.Cles) bc[k] = N(e.Banc[k]); o["banc"] = bc;
            o["rec"] = Vals(e.Recents);
            return o;
        }

        public static EtatPresse DepuisJson(JsonObjet o)
        {
            var e = new EtatPresse
            {
                Graine = Math.Max(1, (long)Nb(o, "g", 1)), Nid = Ent(o, "nid", 1), DerSem = Ent(o, "ds", -99), DerCrise = Ent(o, "dc", -99), DerSerie = Ent(o, "dse", -99),
                TropheesVus = Ent(o, "tv"), Fans = Nb(o, "fans", 55), Attentes = Nb(o, "att", 50), AttPlace = Ent(o, "attP"), AttEvent = Txt(o, "attE"), EvCours = Txt(o, "ev"),
            };
            foreach (var j in Tab(o, "fil"))
                e.Fil.Add(new PostFlux
                {
                    Id = Txt(j, "id"), S = Ent(j, "s"), W = Ent(j, "w"), Type = Txt(j, "ty"), Auteur = Txt(j, "au"), Nom = Txt(j, "n"), Handle = Txt(j, "h"), Pid = Txt(j, "pid"),
                    Club = Txt(j, "c"), Cle = Txt(j, "k"), Ton = Txt(j, "t"), Jaime = Ent(j, "l"), Partages = Ent(j, "p"), Certifie = Vrai(j, "ok"), Vals = LireVals(Obj(j, "v")),
                });
            foreach (var j in Tab(o, "art"))
                e.Articles.Add(new ArticlePresse
                {
                    Id = Txt(j, "id"), S = Ent(j, "s"), W = Ent(j, "w"), Type = Txt(j, "ty"), Media = Txt(j, "m"), Club = Txt(j, "c"), Cle = Txt(j, "k"), Une = Vrai(j, "une"),
                    Msg = Txt(j, "msg"), Vals = LireVals(Obj(j, "v")),
                });
            foreach (var j in Tab(o, "rum"))
                e.Rumeurs.Add(new Rumeur
                {
                    Id = Txt(j, "id"), S = Ent(j, "s"), W = Ent(j, "w"), Pid = Txt(j, "pid"), Nom = Txt(j, "n"), Club = Txt(j, "c"), Vers = Txt(j, "vers"), Type = Txt(j, "ty"),
                    Media = Txt(j, "m"), Etat = Txt(j, "e") ?? "active", Fiabilite = Ent(j, "f"),
                });
            foreach (var j in Tab(o, "conf"))
            {
                var c = new ConferencePresse
                {
                    Id = Txt(j, "id"), S = Ent(j, "s"), W = Ent(j, "w"), Moment = Txt(j, "mo"), Contexte = Txt(j, "cx"), Event = Txt(j, "ev"), Adv = Txt(j, "adv"),
                    Media = Txt(j, "m"), Journaliste = Txt(j, "jo"), Msg = Txt(j, "msg"), Etat = Txt(j, "e") ?? "manquee",
                };
                foreach (var y in Tab(j, "q"))
                    c.Q.Add(new QuestionPresse { Sujet = Txt(y, "su"), Cle = Txt(y, "k"), Pid = Txt(y, "pid"), Choix = Txt(y, "ch"), Reponse = Txt(y, "r"), Vals = LireVals(Obj(y, "v")) });
                e.Confs.Add(c);
            }
            if (Obj(o, "riv") is JsonObjet rv)
                foreach (var k in rv.Cles)
                {
                    var j = Obj(rv, k); if (j == null) continue;
                    e.Riv[k] = new Rivalite { Score = Nb(j, "sc"), Defaites = Ent(j, "d"), Victoires = Ent(j, "v"), Finales = Ent(j, "f"), Transferts = Ent(j, "t"), Nee = Ent(j, "nee") };
                }
            if (Present(o, "vues") && o.Get("vues") is JsonTableau vu) foreach (var x in vu.Elements) if (x is JsonTexte t) e.Vues.Add(t.V);
            e.Snap = LireVals(Obj(o, "snap"));
            if (Obj(o, "banc") is JsonObjet bc) foreach (var k in bc.Cles) e.Banc[k] = Ent(bc, k);
            e.Recents = LireVals(Obj(o, "rec"));
            return e;
        }
    }

    /// <summary>Effets d'une réponse en conférence, pour l'écran : moral de chaque joueur touché, fans, propriétaire, rivalité, adversaire.</summary>
    public sealed class ReponsePresse
    {
        public bool Ok;
        /// <summary>Ok faux : pourquoi (clé presse.indispo.*).</summary>
        public string Raison;
        /// <summary>Phrase du manager (clé presse.conf.r.*) et relance du journaliste (clé presse.conf.reac.*).</summary>
        public string Cle, Reaction;
        public string Ton, Sujet;
        /// <summary>Moral gagné ou perdu par joueur (id → points).</summary>
        public Ordre<double> Moral = new Ordre<double>();
        public double Fans, Proprio, Rivalite, Motivation;
        /// <summary>Toutes les questions ont une réponse : la conférence est finie (article et réactions publiés).</summary>
        public bool Finie;
    }

    public sealed partial class Carriere
    {
        public const int FIL_MAX = 150, ARTICLES_MAX = 40, RUMEURS_MAX = 40, CONFS_MAX = 6, VUES_MAX = 80;
        /// <summary>Tons de réponse en conférence (texte presse.ton.*, bulle presse.ton.*.d).</summary>
        public static readonly string[] TONS = { "confiant", "prudent", "piquant" };
        /// <summary>Rivalité : née à ce score (sur 100).</summary>
        public const double RIVALITE_NEE = 45;

        /// <summary>Médias inventés : clé, nom (nom propre, le même dans toutes les langues), fiabilité des rumeurs.</summary>
        public static readonly (string cle, string nom, int fiab)[] MEDIAS =
        {
            ("kickoff", "Kickoff Daily", 75), ("cercle", "Le Cercle Turbo", 85), ("boosthebdo", "Boost Hebdo", 55), ("overtime", "Overtime Report", 70),
            ("pleinboost", "Plein Boost", 40), ("aerial", "Aerial Weekly", 65), ("midfield", "Midfield Pulse", 60), ("tribune", "Tribune Nitro", 80),
        };
        /// <summary>Casters inventés de la plateforme de stream « Glint » (pseudos).</summary>
        static readonly string[] CASTERS = { "Rafale", "OvertimeOllie", "KenzaKickoff", "Bramwell", "LaVoixTurbo", "AirtimeAmara", "Dex Halloran", "Nyla Voss" };
        static readonly string[] FAN_A = { "turbo", "nitro", "flip", "boost", "kick", "drift", "aerial", "goal", "demo", "rush", "hype", "volley" };
        static readonly string[] FAN_B = { "fan", "ultra", "addict", "kid", "army", "nation", "crew", "zone" };

        public static string MediaNom(string cle) { foreach (var m in MEDIAS) if (m.cle == cle) return m.nom; return cle; }
        static int MediaFiab(string cle) { foreach (var m in MEDIAS) if (m.cle == cle) return m.fiab; return 50; }

        /// <summary>Nombre de variantes de chaque modèle de post (presse.post.&lt;type&gt;.1..n) et d'article (coeur.presse.art.&lt;type&gt;.1..n).</summary>
        public static readonly Dictionary<string, int> VARIANTES_POST = new Dictionary<string, int>
        {
            ["victoire.fan"] = 10, ["defaite.fan"] = 10, ["exploit.fan"] = 8, ["exploit.caster"] = 8, ["victoire.joueur"] = 8, ["defaite.joueur"] = 8, ["defaite.star"] = 8,
            ["titre.fan"] = 8, ["titre.joueur"] = 8, ["finale.fan"] = 8, ["monde.caster"] = 8, ["transfert.media"] = 8, ["trophee.media"] = 8, ["promesse.media"] = 8,
            ["signature.media"] = 8, ["rumeur.interet"] = 8, ["rumeur.offre"] = 8, ["rumeur.depart"] = 8, ["rumeur.prolongation"] = 8, ["rivalite.fan"] = 8,
            ["conf.confiant"] = 8, ["conf.prudent"] = 8, ["conf.piquant"] = 8, ["conf.absent"] = 8, ["humeur.haut"] = 8, ["humeur.bas"] = 8,
            ["joueur.hype"] = 8, ["joueur.boude"] = 8, ["top10.caster"] = 8, ["jeune.fan"] = 8, ["adversaire.joueur"] = 8, ["article.media"] = 8,
            ["club.sponsor"] = 8, ["club.sponsor.depart"] = 8, ["club.createur"] = 8, ["club.collection"] = 8, ["club.journee"] = 8, ["club.maison"] = 8, // P20
            ["mgr.fuite.media"] = 8, ["mgr.depart.fan"] = 8, ["mgr.arrivee.media"] = 8, ["mgr.demission.media"] = 8, ["mgr.nations.caster"] = 8, ["mgr.ia.vire.media"] = 8, ["mgr.ia.recrute.media"] = 8, // P19
            ["academie.promu"] = 8, ["academie.eclosion"] = 8, ["pepite.signe"] = 8, // P18
        };
        public static readonly Dictionary<string, int> VARIANTES_ART = new Dictionary<string, int>
        {
            ["serie"] = 6, ["exploit"] = 6, ["retour"] = 6, ["jeune"] = 6, ["crise"] = 6, ["titre"] = 6, ["finale"] = 6, ["rivalite"] = 6,
            ["conf_confiant"] = 6, ["conf_prudent"] = 6, ["conf_piquant"] = 6, ["trophee"] = 6, ["formation"] = 6,
        };
        /// <summary>Sujets de questions (presse.conf.q.&lt;sujet&gt;.1..3) ; réponses presse.conf.r.&lt;sujet&gt;.&lt;ton&gt;.1..2.</summary>
        public static readonly string[] SUJETS_PRESSE = { "objectif", "adversaire", "pression", "joueur", "rivalite", "finale", "defaite", "titre", "avenir", "proprio" };
        public const int VARIANTES_QUESTION = 3, VARIANTES_REPONSE = 2, VARIANTES_REACTION = 3, VARIANTES_CONF_MSG = 3;

        /* ---------- état et hasard dérivé ---------- */
        public EtatPresse Presse()
        {
            if (S.Presse == null)
            {
                var u = U();
                S.Presse = new EtatPresse { Graine = (S.Seed ?? H.Graine) % 2147483646 + 1, Fans = u != null ? Clamp(50 + (u.Rep - 50) * .2, 30, 70) : 55 };
                S.Presse.Attentes = u != null ? Clamp(u.Rep, 10, 90) : 50;
            }
            return S.Presse;
        }

        Hasard Alea(params object[] sels)
        {
            uint x = Personnalites.Empreinte(Presse().Graine + "|" + string.Join("|", sels));
            var h = new Hasard(x % 2147483646 + 1); h.Rnd();
            return h;
        }

        string NouvelId(string pre) { var P = Presse(); return pre + P.Nid++; }

        void Vu(string cle) { var P = Presse(); P.Vues.Add(cle); if (P.Vues.Count > VUES_MAX) P.Vues.RemoveRange(0, P.Vues.Count - VUES_MAX); }
        bool DejaVu(string cle) => Presse().Vues.Contains(cle);

        /// <summary>Texte d'un post, d'un article ou d'une question dans la langue choisie : les valeurs écrites en français par le cœur
        /// (nom d'épreuve {e}, titre d'article ou de trophée {t}, « sans club ») sont traduites aussi ; les noms restent tels quels.</summary>
        public static string Rendu(string cle, Ordre<string> vals)
        {
            var v = new List<(string, object)>();
            if (vals != null)
                foreach (var k in vals.Cles)
                {
                    string x = vals[k];
                    v.Add((k, k == "e" || k == "t" || x == Langue.TxFr("coeur.presse.libre") ? Langue.Coeur(x) : x));
                }
            return Langue.Tx(cle, v.ToArray());
        }

        static Ordre<string> V(params (string k, string v)[] vals) { var o = new Ordre<string>(); foreach (var (k, x) in vals) if (x != null) o[k] = x; return o; }
        static (string, object)[] Fr(Ordre<string> v) => v.Cles.Select(k => (k, (object)v[k])).ToArray();

        /// <summary>Choisit une variante d'un modèle sans reprendre les n − 2 dernières utilisées (gardées dans EtatPresse.Recents).</summary>
        string Variante(Hasard h, string prefixe, int n)
        {
            var P = Presse();
            var deja = (P.Recents.Ou(prefixe) ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(x => int.TryParse(x, out var v) ? v : 0).Take(Math.Max(0, n - 2)).ToList();
            var libres = new List<int>();
            for (int i = 1; i <= n; i++) if (!deja.Contains(i)) libres.Add(i);
            int c = libres[Math.Min(libres.Count - 1, (int)Math.Floor(h.Rnd() * libres.Count))];
            deja.Insert(0, c); P.Recents[prefixe] = string.Join(",", deja.Take(Math.Max(1, n - 2)));
            return prefixe + "." + c;
        }

        /* ---------- fans, attentes, rivalités ---------- */
        /// <summary>Humeur des fans en mots : clé presse.fans.1 (furieux) à presse.fans.5 (euphoriques).</summary>
        public string HumeurFansCle() { double f = Presse().Fans; return "presse.fans." + (f >= 80 ? 5 : f >= 62 ? 4 : f >= 40 ? 3 : f >= 22 ? 2 : 1); }
        /// <summary>Attentes des fans en mots : clé presse.att.1 (aucune pression) à presse.att.5 (titre exigé).</summary>
        public string AttentesCle() { double a = Presse().Attentes; return "presse.att." + (a >= 80 ? 5 : a >= 62 ? 4 : a >= 40 ? 3 : a >= 22 ? 2 : 1); }

        void Fans(double d) { var P = Presse(); P.Fans = Clamp(P.Fans + d, 0, 100); }
        void Attentes(double d) { var P = Presse(); P.Attentes = Clamp(P.Attentes + d, 0, 100); }

        /// <summary>Rivalité du club du joueur avec ce club (créée au besoin).</summary>
        public Rivalite Riv(string club)
        {
            var P = Presse(); var r = P.Riv.Ou(club);
            if (r == null) { r = new Rivalite(); P.Riv[club] = r; }
            return r;
        }

        /// <summary>Rivalités nées (score ≥ RIVALITE_NEE ou déjà nées), la plus forte en premier.</summary>
        public List<(string club, Rivalite r)> Rivalites() => Presse().Riv.Cles.Where(k => S.Teams.Contient(k)).Select(k => (k, Presse().Riv[k]))
            .Where(x => x.Item2.Nee > 0).OrderByDescending(x => x.Item2.Score).ThenBy(x => x.k, StringComparer.Ordinal).ToList();

        public bool EstRival(string club) { var r = S.Presse?.Riv.Ou(club); return r != null && r.Nee > 0 && r.Score >= 25; }

        void RivaliteMonte(string club, double d, Hasard h)
        {
            if (club == null || club == S.User || !S.Teams.Contient(club)) return;
            var r = Riv(club); r.Score = Clamp(r.Score + d, 0, 100);
            if (r.Nee == 0 && r.Score >= RIVALITE_NEE)
            {
                r.Nee = S.Season; var a = Team(club);
                Post("rivalite.fan", h, Fan(h, S.User), "neg", 1.5, V(("c", U().Name), ("a", a.Name)), club: club);
                Article("rivalite", h, true, club, ("c", U().Name), ("a", a.Name));
            }
        }

        /* ---------- auteurs et posts ---------- */
        sealed class Auteur { public string Type, Nom, Handle, Pid; public bool Certifie; public double Audience; }

        Auteur Fan(Hasard h, string club)
        {
            string co = Team(club)?.Short ?? "";
            string nom = h.Pick(FAN_A) + (h.Rnd() < .5 ? "_" + co : h.Pick(FAN_B)) + (h.Rnd() < .6 ? ((int)Math.Floor(h.Rnd() * 99) + 1).ToString() : "");
            return new Auteur { Type = "fan", Nom = nom, Handle = "@" + nom, Audience = 30 };
        }
        Auteur DeJoueur(Joueur p) => new Auteur { Type = "joueur", Nom = p.Nom, Handle = "@" + p.Nom, Pid = p.Id, Certifie = p.Pop >= 45, Audience = 80 + p.Pop * 20 };
        Auteur Caster(Hasard h) { string n = h.Pick(CASTERS); return new Auteur { Type = "caster", Nom = n, Handle = "@" + n.Replace(" ", ""), Certifie = true, Audience = 900 }; }
        string MediaAuHasard(Hasard h) => MEDIAS[(int)Math.Floor(h.Rnd() * MEDIAS.Length)].cle;
        Auteur DeMedia(string media) => new Auteur { Type = "media", Nom = MediaNom(media), Handle = "@" + MediaNom(media).Replace(" ", ""), Certifie = true, Audience = 700 };
        /// <summary>Journaliste d'une conférence : jamais le nom d'un manager, d'un membre du staff ou d'un sélectionneur (un même
        /// journaliste peut revenir d'une conférence à l'autre).</summary>
        string Journaliste(Hasard h) => NomUnique(h.Pick(FIRST) + " " + h.Pick(LAST), "journaliste", NomsPortes(sansJournalistes: true));

        /// <summary>Publie un post dans le fil (le plus récent en tête, FIL_MAX au plus). Poids : 1 Open, 3 LAN, 5 Mondial ou titre.</summary>
        PostFlux Post(string type, Hasard h, Auteur a, string ton, double poids, Ordre<string> vals, string club = null)
        {
            var P = Presse();
            string cle = Variante(h, "presse.post." + type, VARIANTES_POST[type]);
            double rep = club != null && Team(club) != null ? Team(club).Rep : 40;
            double v = a.Audience * poids * (.45 + h.Rnd() * 1.1) * (.6 + rep / 100) * (club == S.User ? .7 + P.Fans / 100 * .6 : 1);
            var p = new PostFlux
            {
                Id = NouvelId("f"), S = S.Season, W = S.Week, Type = type, Auteur = a.Type, Nom = a.Nom, Handle = a.Handle, Pid = a.Pid, Club = club, Cle = cle, Ton = ton,
                Certifie = a.Certifie, Jaime = (int)RoundJs(v), Partages = (int)RoundJs(v * (.06 + h.Rnd() * .14)), Vals = vals,
            };
            P.Fil.Insert(0, p);
            if (P.Fil.Count > FIL_MAX) P.Fil.RemoveRange(FIL_MAX, P.Fil.Count - FIL_MAX);
            return p;
        }

        /// <summary>Publie un article (ARTICLES_MAX au plus). Une : il arrive aussi dans la boîte (titre et chapeau en français, traduits à l'affichage).</summary>
        ArticlePresse Article(string type, Hasard h, bool une, string club, params (string k, string v)[] vals)
        {
            var P = Presse();
            string cle = Variante(h, "coeur.presse.art." + type, VARIANTES_ART[type]);
            var a = new ArticlePresse { Id = NouvelId("a"), S = S.Season, W = S.Week, Type = type, Media = MediaAuHasard(h), Club = club, Cle = cle, Une = une, Vals = V(vals) };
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
    
        /* =================================================================================================================
           Conférences de presse
           ================================================================================================================= */

        /// <summary>Effets de base d'une réponse (sujet.ton) : moral de l'équipe, fans, propriétaire, place promise (0 : rien),
        /// motivation de l'adversaire (moral de ses titulaires), rivalité, confiance des joueurs envers le manager (P11).</summary>
        public static readonly Dictionary<string, (double eq, double fans, double proprio, int place, double motiv, double riv, double rel)> EFFETS_PRESSE =
            new Dictionary<string, (double, double, double, int, double, double, double)>
            {
                ["objectif.confiant"] = (1, 3, 1, 1, 2, 0, 0), ["objectif.prudent"] = (0, -1, 0, 8, 0, 0, 0), ["objectif.piquant"] = (1, 4, -1, 2, 4, 0, 0),
                ["adversaire.confiant"] = (1, 2, 0, 0, 3, 4, 0), ["adversaire.prudent"] = (0, 0, 1, 0, -1, 0, 0), ["adversaire.piquant"] = (1, 3, -1, 0, 6, 12, 0),
                ["pression.confiant"] = (1, 1, 0, 0, 0, 0, 0), ["pression.prudent"] = (1, 0, 0, 0, 0, 0, 1), ["pression.piquant"] = (0, 2, -1, 0, 2, 0, 0),
                ["joueur.confiant"] = (0, 1, 0, 0, 0, 0, 0), ["joueur.prudent"] = (0, 0, 0, 0, 0, 0, 0), ["joueur.piquant"] = (-1, -1, -1, 0, 0, 0, 0),
                ["rivalite.confiant"] = (1, 3, 0, 0, 3, 6, 0), ["rivalite.prudent"] = (0, -1, 1, 0, -1, -4, 0), ["rivalite.piquant"] = (1, 5, -2, 0, 6, 15, 0),
                ["finale.confiant"] = (1, 3, 1, 1, 2, 0, 0), ["finale.prudent"] = (1, 0, 0, 2, 0, 0, 0), ["finale.piquant"] = (1, 4, -1, 1, 5, 6, 0),
                ["defaite.confiant"] = (1, 1, 0, 0, 0, 0, 0), ["defaite.prudent"] = (2, 1, 0, 0, 0, 0, 2), ["defaite.piquant"] = (-3, -2, -1, 0, 0, 0, -4),
                ["titre.confiant"] = (2, 4, 1, 0, 0, 0, 0), ["titre.prudent"] = (1, 1, 1, 0, 0, 0, 1), ["titre.piquant"] = (1, 5, -1, 0, 3, 8, 0),
                ["avenir.confiant"] = (0, 2, 0, 0, 0, 0, 0), ["avenir.prudent"] = (0, -1, 0, 0, 0, 0, 0), ["avenir.piquant"] = (-1, -2, 0, 0, 0, 0, -1),
                ["proprio.confiant"] = (0, 2, -1, 0, 0, 0, 0), ["proprio.prudent"] = (0, 0, 2, 0, 0, 0, 0), ["proprio.piquant"] = (1, 3, -2, 0, 0, 0, 0),
            };

        /// <summary>Moral gagné par un joueur qui n'est pas visé par la question, selon son caractère (GDD § 20).</summary>
        public static double EffetEquipe(Caractere c, string sujet, string ton)
        {
            double m = EFFETS_PRESSE.TryGetValue(sujet + "." + ton, out var e) ? e.eq : 0;
            if (ton == "confiant") { if (c.Ego >= 13) m += 1; if (c.SangFroid <= 7) m -= 1.5; }
            else if (ton == "prudent") { if (c.Pro >= 14) m += 1; if (c.Ambition >= 15) m -= 1; }
            else if (ton == "piquant") { if (c.Ego >= 13) m += 1.5; if (c.SangFroid <= 7) m -= 1; if (c.Pro >= 14) m -= 1; }
            if (sujet == "defaite" && ton == "piquant") { if (c.Ego >= 15) m -= 4; if (c.Pro >= 14) m += 1.5; }
            if (sujet == "defaite" && ton == "prudent" && c.Loyaute >= 14) m += 1;
            if (sujet == "joueur" && ton == "confiant" && c.Ego >= 15) m -= 1.5;
            return m;
        }

        /// <summary>Moral gagné par le joueur visé par la question (sujets joueur et avenir), selon son caractère (GDD § 20).</summary>
        public static double EffetCible(Caractere c, string sujet, string ton)
        {
            if (sujet == "joueur")
            {
                if (ton == "confiant") return 4 + Math.Max(0, c.Ego - 10) * .4;
                if (ton == "prudent") return (c.Ambition >= 14 ? 1.5 : 0) - (c.Ego >= 15 ? 2.5 : 0);
                return -5 - Math.Max(0, c.Ego - 10) * .6 + (c.Pro >= 14 ? 3 : 0) + (c.SangFroid >= 15 ? 1 : 0);
            }
            if (sujet == "avenir")
            {
                if (ton == "confiant") return c.Loyaute >= 14 ? 3 : c.Loyaute <= 6 && c.Ambition >= 13 ? -2 : 1;
                if (ton == "prudent") return c.Loyaute >= 14 ? -1.5 : 0;
                return -4 - (c.Loyaute >= 14 ? 2 : 0) - (c.Ego >= 15 ? 1 : 0);
            }
            return 0;
        }

        /// <summary>Conférence qui attend les réponses du manager, sinon null.</summary>
        public ConferencePresse ConferenceEnAttente() => S.Presse?.Confs.FirstOrDefault(c => c.Etat == "attente");

        /// <summary>Une conférence par son id (aussi celui de Message.Act.Pid quand Act.Type == "presse" et Act.From == "conf").</summary>
        public ConferencePresse Conference(string id) => S.Presse?.Confs.FirstOrDefault(c => c.Id == id);

        /// <summary>Conférences gardées (CONFS_MAX), la plus récente en premier.</summary>
        public IReadOnlyList<ConferencePresse> Conferences() => Presse().Confs;

        List<string> SujetsConference(string moment, string ctx, string adv, Hasard h)
        {
            var l = new List<string>(); bool rival = adv != null && EstRival(adv);
            bool avenir = U().Roster.Any(pid => VeutPartir(pid) || RumeursSurJoueur(pid).Any(r => r.Type != "prolongation"));
            if (moment == "avant")
            {
                if (ctx == "major" || ctx == "mondial") { l.Add("objectif"); l.Add(h.Rnd() < .5 ? "adversaire" : "pression"); l.Add("joueur"); }
                else if (ctx == "decisive") { l.Add("pression"); l.Add("adversaire"); if (h.Rnd() < .5) l.Add("joueur"); }
                else if (ctx == "finale") { l.Add("finale"); l.Add("adversaire"); l.Add(h.Rnd() < .6 ? "joueur" : "pression"); }
                else { l.Add("rivalite"); l.Add("objectif"); }
                if (rival && !l.Contains("rivalite")) l.Add("rivalite");
            }
            else
            {
                if (ctx == "titre") { l.Add("titre"); l.Add("joueur"); if (avenir) l.Add("avenir"); }
                else
                {
                    l.Add("defaite");
                    if (S.Board != null && S.Board.Conf < 40) l.Add("proprio");
                    l.Add("joueur");
                    if (avenir) l.Add("avenir");
                    if (ctx == "rivalite") l.Add("rivalite");
                }
                if (rival && !l.Contains("rivalite") && l.Count < 4) l.Add("rivalite");
            }
            return l.Take(4).ToList();
        }

        string CibleJoueur(string moment, string ctx, Hasard h)
        {
            var u = U(); var tit = u.Starters.Select(Pl).Where(p => p != null).ToList();
            if (tit.Count == 0) return null;
            if (moment == "avant")
            {
                var jeune = tit.Where(p => p.Age <= 19).OrderByDescending(p => p.Pot).ThenBy(p => p.Id, StringComparer.Ordinal).FirstOrDefault();
                if (jeune != null && h.Rnd() < .4) return jeune.Id;
                return tit.OrderByDescending(Ovr).ThenBy(p => p.Id, StringComparer.Ordinal).First().Id;
            }
            var parForme = tit.OrderByDescending(p => FormeRecente(p.Id)).ThenBy(p => p.Id, StringComparer.Ordinal).ToList();
            return ctx == "titre" ? parForme[0].Id : parForme[parForme.Count - 1].Id;
        }

        string CibleAvenir() => U().Roster.Where(pid => VeutPartir(pid) || RumeursSurJoueur(pid).Any(r => r.Type != "prolongation")).OrderBy(x => x, StringComparer.Ordinal).FirstOrDefault();

        /// <summary>Crée une conférence (une seule en attente : la précédente est manquée) et l'annonce dans la boîte.</summary>
        ConferencePresse CreerConference(string moment, string ctx, string evName, string adv)
        {
            var P = Presse(); var u = U();
            foreach (var c in P.Confs.Where(x => x.Etat == "attente").ToList()) Manquer(c);
            var h = Alea("conf", SemAbs, moment, ctx, evName ?? "", adv ?? "", P.Nid);
            string media = MediaAuHasard(h);
            var conf = new ConferencePresse { Id = NouvelId("c"), S = S.Season, W = S.Week, Moment = moment, Contexte = ctx, Event = evName, Adv = adv, Media = media, Journaliste = Journaliste(h) };
            var sujets = SujetsConference(moment, ctx, adv, h);
            foreach (var x in new[] { "pression", "objectif" }) if (sujets.Count < 2 && !sujets.Contains(x)) sujets.Add(x);
            foreach (var su in sujets)
            {
                string pid = su == "joueur" ? CibleJoueur(moment, ctx, h) : su == "avenir" ? CibleAvenir() : null;
                if ((su == "joueur" || su == "avenir") && pid == null) continue;
                if ((su == "adversaire" || su == "rivalite") && adv == null) continue;
                conf.Q.Add(new QuestionPresse
                {
                    Sujet = su, Pid = pid, Cle = $"presse.conf.q.{su}.{1 + (int)Math.Floor(h.Rnd() * VARIANTES_QUESTION)}",
                    Vals = V(("c", u.Name), ("a", Team(adv)?.Name), ("e", evName), ("j", Pl(pid)?.Nom), ("m", MediaNom(media)), ("man", S.Man)),
                });
            }
            P.Confs.Insert(0, conf);
            while (P.Confs.Count > CONFS_MAX) P.Confs.RemoveAt(P.Confs.Count - 1);
            int i = 1 + (int)Math.Floor(h.Rnd() * VARIANTES_CONF_MSG);
            var m = NewsAdd(Langue.TxFr("coeur.presse.conf.t", ("e", evName)),
                Langue.TxFr($"coeur.presse.conf.{moment}.{i}", ("m", MediaNom(media)), ("j", conf.Journaliste), ("e", evName)),
                new ActionMessage { Type = "presse", From = "conf", Pid = conf.Id });
            conf.Msg = m.Id;
            return conf;
        }

        void ClasserMessage(string id) { var m = id == null ? null : S.Inbox.FirstOrDefault(x => x.Id == id); if (m?.Act != null) m.Act.Done = true; }

        /// <summary>Le manager n'est pas venu : chaise vide, les fans et la presse le notent.</summary>
        void Manquer(ConferencePresse c)
        {
            if (c.Etat != "attente") return;
            bool aucune = c.Q.All(q => q.Choix == null);
            c.Etat = aucune ? "manquee" : "faite";
            ClasserMessage(c.Msg);
            if (!aucune) { FinirConference(c); return; }
            Fans(-2);
            var h = Alea("absent", c.Id);
            Post("conf.absent", h, DeMedia(c.Media), "neg", 1, V(("c", U().Name), ("man", S.Man), ("e", c.Event), ("m", MediaNom(c.Media))), S.User);
        }

        /// <summary>Répond à la question i (0 à Q.Count − 1) d'une conférence, sur un ton de TONS. Les effets sont appliqués tout de suite.</summary>
        public ReponsePresse RepondreConference(string confId, int i, string ton)
        {
            var c = Conference(confId);
            if (c == null || c.Etat != "attente") return new ReponsePresse { Ok = false, Raison = "presse.indispo.conf" };
            if (i < 0 || i >= c.Q.Count || c.Q[i].Choix != null) return new ReponsePresse { Ok = false, Raison = "presse.indispo.question" };
            if (!TONS.Contains(ton)) return new ReponsePresse { Ok = false, Raison = "presse.indispo.ton" };
            if (S.User == null || S.Fired || U() == null) return new ReponsePresse { Ok = false, Raison = "presse.indispo.club" };
            var q = c.Q[i]; var P = Presse(); var u = U();
            var h = Alea("rep", c.Id, i, ton);
            var e = EFFETS_PRESSE[q.Sujet + "." + ton];
            var rep = new ReponsePresse { Ok = true, Ton = ton, Sujet = q.Sujet };
            q.Choix = ton;
            q.Reponse = rep.Cle = $"presse.conf.r.{q.Sujet}.{ton}.{1 + (int)Math.Floor(h.Rnd() * VARIANTES_REPONSE)}";
            rep.Reaction = $"presse.conf.reac.{ton}.{1 + (int)Math.Floor(h.Rnd() * VARIANTES_REACTION)}";
            foreach (var p in u.Roster.Select(Pl).Where(p => p != null))
            {
                var k = Personnalites.De(p); bool cible = q.Pid == p.Id;
                double d = cible ? EffetCible(k, q.Sujet, ton) : EffetEquipe(k, q.Sujet, ton);
                if (d != 0) { p.Mor = Clamp(p.Mor + d, 5, 100); rep.Moral[p.Id] = d; }
                double dr = cible ? d * 1.2 : e.rel;
                if (dr != 0) { var r = Rel(p.Id); r.Conf = Clamp(r.Conf + dr, 0, 100); }
            }
            if (S.Board != null && e.proprio != 0) { S.Board.Conf = Clamp(S.Board.Conf + e.proprio, 0, 100); rep.Proprio = e.proprio; }
            if (e.fans != 0) { Fans(e.fans); rep.Fans = e.fans; }
            if (e.place > 0) { P.AttPlace = e.place; P.AttEvent = c.Event; Attentes(e.place == 1 ? 12 : e.place == 2 ? 6 : -8); }
            var adv = Team(c.Adv);
            if (adv != null && e.motiv != 0)
            {
                foreach (var p in adv.Starters.Select(Pl).Where(p => p != null)) p.Mor = Clamp(p.Mor + e.motiv, 5, 100);
                rep.Motivation = e.motiv;
            }
            if (adv != null && e.riv != 0)
            {
                if (e.riv > 0) RivaliteMonte(adv.Id, e.riv, h); else { var r = Riv(adv.Id); r.Score = Clamp(r.Score + e.riv, 0, 100); }
                rep.Rivalite = e.riv;
            }
            if (c.Q.All(x => x.Choix != null)) { c.Etat = "faite"; ClasserMessage(c.Msg); FinirConference(c); rep.Finie = true; }
            return rep;
        }

        /// <summary>Fin d'une conférence : article sur le ton dominant, réaction des fans sur Flux.</summary>
        void FinirConference(ConferencePresse c)
        {
            var tons = c.Q.Where(q => q.Choix != null).Select(q => q.Choix).ToList(); if (tons.Count == 0) return;
            string ton = TONS.OrderByDescending(t => tons.Count(x => x == t)).ThenByDescending(t => tons.LastIndexOf(t)).First();
            var h = Alea("fin", c.Id);
            double poids = c.Contexte == "mondial" ? 4 : c.Contexte == "major" || c.Contexte == "finale" || c.Contexte == "titre" ? 2.5 : 1.5;
            Article("conf_" + ton, h, false, S.User, ("c", U().Name), ("man", S.Man), ("e", c.Event), ("a", Team(c.Adv)?.Name));
            Post("conf." + ton, h, Fan(h, S.User), ton == "piquant" ? "neg" : "pos", poids, V(("c", U().Name), ("man", S.Man), ("e", c.Event), ("a", Team(c.Adv)?.Name)), S.User);
        }

        /* =================================================================================================================
           Rumeurs : la source de vérité est le mercato P13 (S.Merc.Rumeurs, RumeurMercato). La presse les publie sur Flux par son
           écoute du mercato (PresseMercato.cs) ; ces méthodes gardent l'API de P12 pour les écrans, les conférences et les tests.
           ================================================================================================================= */
        /// <summary>Types qu'accepte PublierRumeur (ceux de RumeurMercato, sauf « super » qui n'est créée que par le mercato).</summary>
        public static readonly string[] TYPES_RUMEUR = { "interet", "offre", "depart", "prolongation", "transfert", "star", "clause", "jeune" };

        /// <summary>Publie une rumeur sur un joueur (type de TYPES_RUMEUR ; vers = club intéressé, ou son club pour une prolongation).
        /// Elle entre dans le mercato (RumeurMercato) et la presse la publie sur Flux. Fiabilité : celle du média si −1.
        /// Une rumeur active identique (joueur, club, type) est rafraîchie au lieu d'être doublée. Rend null si le joueur n'existe pas.</summary>
        public RumeurMercato PublierRumeur(string pid, string vers, string type = "interet", int fiabilite = -1, string media = null)
        {
            var p = Pl(pid); if (p == null || !TYPES_RUMEUR.Contains(type)) return null;
            var h = Alea("rum", SemAbs, pid, vers ?? "", type, Presse().Nid);
            media = media ?? MediaAuHasard(h);
            int f = fiabilite >= 0 ? (int)Clamp(fiabilite, 0, 100) : (int)Clamp(MediaFiab(media) + (h.Rnd() - .5) * 20, 5, 95);
            return NouvelleRumeur(type, p, Team(vers), Team(p.Team), f, p.Team != null && p.Team == S.User, h, media);
        }

        /// <summary>Rumeurs sur un joueur, la plus récente en premier (actives seulement par défaut).</summary>
        public List<RumeurMercato> RumeursSurJoueur(string pid, bool actives = true) =>
            S.Merc == null ? new List<RumeurMercato>() : S.Merc.Rumeurs.Where(r => r.Pid == pid && (!actives || r.Etat == "active")).Reverse().ToList();

        /// <summary>Toutes les rumeurs actives, la plus récente en premier (comme RumeursMercato()).</summary>
        public List<RumeurMercato> RumeursActives() => RumeursMercato();

        /// <summary>Clôt une rumeur : confirmée (le transfert ou la prolongation a eu lieu) ou démentie.</summary>
        public bool ResoudreRumeur(string id, bool confirmee)
        {
            var r = S.Merc?.Rumeurs.FirstOrDefault(x => x.Id == id && x.Etat == "active"); if (r == null) return false;
            r.Etat = confirmee ? "confirmee" : "dementie"; return true;
        }

        /// <summary>
        /// Un transfert a eu lieu : post d'un média, rivalité si le club du joueur est concerné. Appelée une fois par ligne du journal
        /// du mercato, par l'écoute de la presse (PresseMercato) : ne pas l'appeler à côté d'un mouvement journalisé (double post).
        /// Montant nul (agent libre, pépite, échange) : post « signature » sans montant. Les rumeurs sont tranchées par le mercato.
        /// </summary>
        public void PresseTransfert(string pid, string de, string vers, double montant)
        {
            if (S.User == null) return;
            var p = Pl(pid);
            var h = Alea("transf", SemAbs, pid, vers ?? "");
            string libre = Langue.TxFr("coeur.presse.libre");
            Post(montant > 0 ? "transfert.media" : "signature.media", h, DeMedia(MediaAuHasard(h)), "neu", vers == S.User || de == S.User ? 2 : 1,
                V(("j", p?.Nom ?? pid), ("c", Team(vers)?.Name ?? libre), ("d", Team(de)?.Name ?? libre), ("f", montant > 0 ? Eur(montant) : null)), vers);
            if (de == S.User && vers != null) { Riv(vers).Transferts++; RivaliteMonte(vers, 10, h); }
            else if (vers == S.User && de != null) { Riv(de).Transferts++; RivaliteMonte(de, 8, h); }
        }
    }
}
