using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Kickdrive.Coeur.Commun;
using Kickdrive.Coeur.Moteur;
using static Kickdrive.Coeur.Commun.Outils;

namespace Kickdrive.Coeur.Carriere
{
    /* ==========================================================================================================
       P24 · Éditeur de monde (#430) : le « pack de monde ».
       Un pack est un fichier JSON versionné (format « kickdrive-monde », versionFormat 1) qui décrit des clubs, des joueurs et des
       livrées créés par le joueur. Il ne s'applique qu'au début d'une nouvelle carrière, sur le monde inventé tout juste généré
       (jamais en cours de partie) :
         · chaque club du pack remplace un club généré de sa région, au même rang de réputation (le meilleur club du pack prend
           la place du meilleur club généré, etc.) : le nombre de clubs par région, donc les compétitions, ne change pas ;
         · les joueurs du pack rejoignent leur club ; un club du pack qui a moins de 3 joueurs est complété par les joueurs générés
           du club remplacé ; les joueurs sans club deviennent agents libres de leur région (remplacerLibres : les agents libres
           générés partent) ;
         · les livrées du pack habillent les voitures du club en match (couleur principale) ; le motif est gardé avec la carrière.
       Validation stricte : bornes, longueurs, caractères, doublons, références ; chaque erreur dit où elle est et quoi corriger.
       Le hasard de l'application est dérivé (graine du monde + identifiant) : le hasard principal ne bouge pas.
       Le jeu ne livre aucun pack : tout ce qu'un pack contient vient du joueur (voir docs/JURIDIQUE.md, « Workshop et contenus des joueurs »).
       ========================================================================================================== */

    /// <summary>Une erreur de validation d'un pack : la clé de texte (pack.err.*), ses valeurs, et où elle est (club, joueur, livrée).</summary>
    public sealed class ErreurPack
    {
        public string Cle, OuType, OuNom;
        public int OuIndice;
        public (string k, object v)[] V = new (string, object)[0];

        /// <summary>Le message dans la langue choisie, précédé de l'élément concerné : « Joueur n°3 « Zenix » · « age » vaut 52 : … ».</summary>
        public string Texte()
        {
            string m = Langue.Tx(Cle, V);
            if (OuType == null) return m;
            return Langue.Tx("pack.ou." + OuType, ("i", OuIndice), ("n", string.IsNullOrEmpty(OuNom) ? "?" : OuNom)) + " · " + m;
        }

        public override string ToString() => Cle + (OuType != null ? $" [{OuType} {OuIndice}]" : "");
    }

    public sealed class PackLivree
    {
        public string Id, Nom, Motif = "uni";
        /// <summary>2 ou 3 couleurs #rrggbb : carrosserie, seconde couleur, accent (facultatif).</summary>
        public List<string> Couleurs = new List<string>();
    }

    public sealed class PackClub
    {
        public string Id, Nom, Sigle, Region = "EU", C0 = "#2f80ff", C1 = "#151c28", Livree;
        public int Reputation = 50, Budget = 150000;
    }

    public sealed class PackJoueur
    {
        public string Id, Pseudo, Nat = "FR", Role = "PM", Region, Club;
        public int Age = 20;
        public double? Potentiel;
        /// <summary>Attributs 1 à 20 dans l'ordre de Attr.Cles ; null = laissé au jeu (tiré autour des autres attributs).</summary>
        public int?[] A = new int?[Attr.Nombre];
    }

    /// <summary>Le pack choisi pour une carrière, gardé dans la sauvegarde (clé « pack ») : nom, version, livrées par club.</summary>
    public sealed class InfoPack
    {
        public string Id, Nom, Empreinte;
        public int Version;
        /// <summary>Livrée de chaque club (id du club → couleurs et motif).</summary>
        public Ordre<PackLivree> Livrees = new Ordre<PackLivree>();

        /// <summary>Couleur de carrosserie du club (#rrggbb), ou null s'il n'a pas de livrée du pack.</summary>
        public string Carrosserie(string club) => Livrees.Ou(club)?.Couleurs.FirstOrDefault();

        internal static JsonObjet EnJson(InfoPack x)
        {
            var o = new JsonObjet();
            o["id"] = JsonNoeud.De(x.Id); o["nom"] = JsonNoeud.De(x.Nom); o["version"] = JsonNoeud.De(x.Version); o["empreinte"] = JsonNoeud.De(x.Empreinte);
            var l = new JsonObjet();
            foreach (var k in x.Livrees.Cles) l[k] = PackMonde.LivreeJson(x.Livrees[k]);
            o["livrees"] = l;
            return o;
        }

        internal static InfoPack DepuisJson(JsonObjet o)
        {
            var x = new InfoPack
            {
                Id = (o.Get("id") as JsonTexte)?.V, Nom = (o.Get("nom") as JsonTexte)?.V, Empreinte = (o.Get("empreinte") as JsonTexte)?.V,
                Version = o.Get("version") is JsonNombre n ? (int)n.V : 1,
            };
            if (o.Get("livrees") is JsonObjet l)
                foreach (var k in l.Cles)
                    if (l.Get(k) is JsonObjet lo) x.Livrees[k] = new PackLivree
                    {
                        Id = (lo.Get("id") as JsonTexte)?.V, Nom = (lo.Get("nom") as JsonTexte)?.V, Motif = (lo.Get("motif") as JsonTexte)?.V ?? "uni",
                        Couleurs = lo.Get("couleurs") is JsonTableau t ? t.Elements.OfType<JsonTexte>().Select(c => c.V).ToList() : new List<string>(),
                    };
            return x;
        }
    }

    /// <summary>Un pack de monde : en-tête, livrées, clubs, joueurs. Lire/Ecrire pour le fichier, Valider pour les règles.</summary>
    public sealed class PackMonde
    {
        public const string FORMAT = "kickdrive-monde";
        public const int VERSION_FORMAT = 1;
        /// <summary>Bornes du format (docs/GDD.md, « Éditeur de monde »).</summary>
        public const int MAX_CLUBS = 76, MAX_JOUEURS = 800, MAX_LIVREES = 100, TAILLE_MAX_KO = 2048,
            REP_MIN = 5, REP_MAX = 98, BUDGET_MIN = 10000, BUDGET_MAX = 2000000, AGE_MIN = 15, AGE_MAX = 35, ATTR_MIN = 1, ATTR_MAX = 20,
            JOUEURS_PAR_CLUB = 3;
        public const double POT_MIN = 6, POT_MAX = 20;
        public static readonly string[] MOTIFS = { "uni", "bandes", "chevrons", "damier", "degrade" };

        public string Id = "mon-pack", Nom = "Mon monde", Auteur = "", Description = "";
        public int Version = 1;
        public bool RemplacerLibres;
        public List<PackLivree> Livrees = new List<PackLivree>();
        public List<PackClub> Clubs = new List<PackClub>();
        public List<PackJoueur> Joueurs = new List<PackJoueur>();

        /* ---------- écriture ---------- */
        public JsonObjet EnJson()
        {
            var o = new JsonObjet();
            o["format"] = JsonNoeud.De(FORMAT); o["versionFormat"] = JsonNoeud.De(VERSION_FORMAT);
            o["id"] = JsonNoeud.De(Id); o["nom"] = JsonNoeud.De(Nom); o["auteur"] = JsonNoeud.De(Auteur ?? ""); o["description"] = JsonNoeud.De(Description ?? "");
            o["version"] = JsonNoeud.De(Version); o["remplacerLibres"] = JsonNoeud.De(RemplacerLibres);
            var l = new JsonTableau(); foreach (var x in Livrees) l.Add(LivreeJson(x)); o["livrees"] = l;
            var c = new JsonTableau();
            foreach (var x in Clubs)
            {
                var j = new JsonObjet();
                j["id"] = JsonNoeud.De(x.Id); j["nom"] = JsonNoeud.De(x.Nom); j["sigle"] = JsonNoeud.De(x.Sigle); j["region"] = JsonNoeud.De(x.Region);
                var co = new JsonTableau(); co.Add(JsonNoeud.De(x.C0)); co.Add(JsonNoeud.De(x.C1)); j["couleurs"] = co;
                j["reputation"] = JsonNoeud.De(x.Reputation); j["budget"] = JsonNoeud.De(x.Budget);
                if (!string.IsNullOrEmpty(x.Livree)) j["livree"] = JsonNoeud.De(x.Livree);
                c.Add(j);
            }
            o["clubs"] = c;
            var p = new JsonTableau();
            foreach (var x in Joueurs)
            {
                var j = new JsonObjet();
                j["id"] = JsonNoeud.De(x.Id); j["pseudo"] = JsonNoeud.De(x.Pseudo); j["nationalite"] = JsonNoeud.De(x.Nat); j["age"] = JsonNoeud.De(x.Age);
                j["role"] = JsonNoeud.De(x.Role);
                if (!string.IsNullOrEmpty(x.Region)) j["region"] = JsonNoeud.De(x.Region);
                if (!string.IsNullOrEmpty(x.Club)) j["club"] = JsonNoeud.De(x.Club);
                if (x.Potentiel.HasValue) j["potentiel"] = JsonNoeud.De(x.Potentiel.Value);
                var a = new JsonObjet(); for (int k = 0; k < Attr.Nombre; k++) if (x.A[k].HasValue) a[Attr.Cles[k]] = JsonNoeud.De(x.A[k].Value);
                j["attributs"] = a;
                p.Add(j);
            }
            o["joueurs"] = p;
            return o;
        }

        internal static JsonObjet LivreeJson(PackLivree x)
        {
            var j = new JsonObjet();
            j["id"] = JsonNoeud.De(x.Id); j["nom"] = JsonNoeud.De(x.Nom);
            var co = new JsonTableau(); foreach (var c in x.Couleurs) co.Add(JsonNoeud.De(c)); j["couleurs"] = co;
            j["motif"] = JsonNoeud.De(x.Motif);
            return j;
        }

        /// <summary>Le fichier du pack : JSON indenté, lisible et stable (même pack ⇒ même texte).</summary>
        public string Ecrire() { var sb = new StringBuilder(); Joli(sb, EnJson(), 0); sb.Append('\n'); return sb.ToString(); }

        /// <summary>Empreinte courte du contenu (FNV-1a 32 bits du JSON compact), gardée dans la sauvegarde.</summary>
        public string Empreinte()
        {
            uint h = 2166136261; foreach (char ch in EnJson().Ecrire()) { h ^= ch; h *= 16777619; }
            return h.ToString("x8", CultureInfo.InvariantCulture);
        }

        static void Joli(StringBuilder sb, JsonNoeud n, int ind)
        {
            bool simple(JsonNoeud x) => !(x is JsonObjet) && !(x is JsonTableau);
            if (n is JsonObjet o)
            {
                if (o.Cles.Count == 0) { sb.Append("{}"); return; }
                if (o.Cles.All(k => simple(o.Get(k))) && ind >= 4) { o.Ecrire(sb); return; } // attributs : une ligne
                sb.Append("{\n");
                for (int i = 0; i < o.Cles.Count; i++)
                {
                    sb.Append(' ', ind + 2); JsonNoeud.De(o.Cles[i]).Ecrire(sb); sb.Append(": ");
                    Joli(sb, o.Get(o.Cles[i]), ind + 2);
                    if (i < o.Cles.Count - 1) sb.Append(',');
                    sb.Append('\n');
                }
                sb.Append(' ', ind).Append('}');
            }
            else if (n is JsonTableau t)
            {
                if (t.Count == 0) { sb.Append("[]"); return; }
                if (t.Elements.All(simple)) { t.Ecrire(sb); return; }
                sb.Append("[\n");
                for (int i = 0; i < t.Count; i++)
                {
                    sb.Append(' ', ind + 2); Joli(sb, t[i], ind + 2);
                    if (i < t.Count - 1) sb.Append(',');
                    sb.Append('\n');
                }
                sb.Append(' ', ind).Append(']');
            }
            else n.Ecrire(sb);
        }

        /* ---------- lecture ---------- */
        static readonly string[] CHAMPS_PACK = { "format", "versionFormat", "id", "nom", "auteur", "description", "version", "remplacerLibres", "livrees", "clubs", "joueurs" };
        static readonly string[] CHAMPS_LIVREE = { "id", "nom", "couleurs", "motif" };
        static readonly string[] CHAMPS_CLUB = { "id", "nom", "sigle", "region", "couleurs", "reputation", "budget", "livree" };
        static readonly string[] CHAMPS_JOUEUR = { "id", "pseudo", "nationalite", "age", "role", "region", "club", "potentiel", "attributs" };

        /// <summary>Lit un fichier de pack et le valide. Le pack rendu est null si le fichier est illisible ; sinon la liste d'erreurs dit s'il est utilisable (vide).</summary>
        public static PackMonde Lire(string texte, out List<ErreurPack> erreurs)
        {
            erreurs = new List<ErreurPack>();
            if (texte == null) texte = "";
            if (Encoding.UTF8.GetByteCount(texte) > TAILLE_MAX_KO * 1024)
            {
                erreurs.Add(new ErreurPack { Cle = "pack.err.taille", V = new (string, object)[] { ("n", Encoding.UTF8.GetByteCount(texte) / 1024), ("m", TAILLE_MAX_KO) } });
                return null;
            }
            JsonNoeud racine;
            try { racine = JsonNoeud.Lire(texte.TrimStart('﻿')); }
            catch (Exception e) when (e is FormatException || e is IndexOutOfRangeException || e is ArgumentOutOfRangeException || e is OverflowException)
            {
                erreurs.Add(new ErreurPack { Cle = "pack.err.json", V = new (string, object)[] { ("d", e.Message) } });
                return null;
            }
            var o = racine as JsonObjet;
            if (o == null || !(o.Get("format") is JsonTexte f) || f.V != FORMAT) { erreurs.Add(new ErreurPack { Cle = "pack.err.type" }); return null; }
            if (!(o.Get("versionFormat") is JsonNombre vf) || vf.V != Math.Floor(vf.V) || vf.V < 1) { erreurs.Add(new ErreurPack { Cle = "pack.err.type" }); return null; }
            if (vf.V > VERSION_FORMAT) { erreurs.Add(new ErreurPack { Cle = "pack.err.recent", V = new (string, object)[] { ("v", (int)vf.V), ("m", VERSION_FORMAT) } }); return null; }

            var L = new Lecteur(erreurs);
            var p = new PackMonde();
            L.Ou(null, 0, null);
            L.Inconnus(o, CHAMPS_PACK);
            p.Id = L.Texte(o, "id", true); p.Nom = L.Texte(o, "nom", true);
            p.Auteur = L.Texte(o, "auteur", false) ?? ""; p.Description = L.Texte(o, "description", false) ?? "";
            p.Version = L.Entier(o, "version", false) ?? 1; p.RemplacerLibres = L.Booleen(o, "remplacerLibres");

            var lv = L.Liste(o, "livrees");
            for (int i = 0; i < lv.Count; i++)
            {
                var x = new PackLivree(); p.Livrees.Add(x);
                var j = lv[i] as JsonObjet; L.Ou("livree", i + 1, (j?.Get("nom") as JsonTexte)?.V);
                if (j == null) { L.Erreur("pack.err.objet", ("c", "livrees")); continue; }
                L.Inconnus(j, CHAMPS_LIVREE);
                x.Id = L.Texte(j, "id", true); x.Nom = L.Texte(j, "nom", true); x.Motif = L.Texte(j, "motif", false) ?? "uni";
                x.Couleurs = L.Textes(j, "couleurs");
            }
            var lc = L.Liste(o, "clubs");
            for (int i = 0; i < lc.Count; i++)
            {
                var x = new PackClub(); p.Clubs.Add(x);
                var j = lc[i] as JsonObjet; L.Ou("club", i + 1, (j?.Get("nom") as JsonTexte)?.V);
                if (j == null) { L.Erreur("pack.err.objet", ("c", "clubs")); continue; }
                L.Inconnus(j, CHAMPS_CLUB);
                x.Id = L.Texte(j, "id", true); x.Nom = L.Texte(j, "nom", true); x.Sigle = L.Texte(j, "sigle", true); x.Region = L.Texte(j, "region", true);
                var co = L.Textes(j, "couleurs"); x.C0 = co.Count > 0 ? co[0] : null; x.C1 = co.Count > 1 ? co[1] : null;
                if (co.Count != 2) L.Erreur("pack.err.couleurs", ("c", "couleurs"), ("a", 2), ("b", 2));
                x.Reputation = L.Entier(j, "reputation", true) ?? 0; x.Budget = L.Entier(j, "budget", true) ?? 0;
                x.Livree = L.Texte(j, "livree", false);
            }
            var lj = L.Liste(o, "joueurs");
            for (int i = 0; i < lj.Count; i++)
            {
                var x = new PackJoueur(); p.Joueurs.Add(x);
                var j = lj[i] as JsonObjet; L.Ou("joueur", i + 1, (j?.Get("pseudo") as JsonTexte)?.V);
                if (j == null) { L.Erreur("pack.err.objet", ("c", "joueurs")); continue; }
                L.Inconnus(j, CHAMPS_JOUEUR);
                x.Id = L.Texte(j, "id", true); x.Pseudo = L.Texte(j, "pseudo", true); x.Nat = L.Texte(j, "nationalite", true);
                x.Age = L.Entier(j, "age", true) ?? 0; x.Role = L.Texte(j, "role", true);
                x.Region = L.Texte(j, "region", false); x.Club = L.Texte(j, "club", false);
                x.Potentiel = L.Nombre(j, "potentiel", false);
                if (j.Get("attributs") is JsonObjet a)
                {
                    foreach (var k in a.Cles)
                    {
                        int ix = Attr.Indice(k);
                        if (ix < 0) { L.Erreur("pack.err.attr", ("v", k)); continue; }
                        x.A[ix] = L.Entier(a, k, true);
                    }
                }
                else if (j.A("attributs")) L.Erreur("pack.err.objet", ("c", "attributs"));
            }
            erreurs.AddRange(p.Valider());
            return p;
        }

        /// <summary>Lecture d'un objet JSON qui note chaque champ manquant ou du mauvais type, avec l'élément concerné.</summary>
        sealed class Lecteur
        {
            readonly List<ErreurPack> e; string type, nom; int indice;
            public Lecteur(List<ErreurPack> e) { this.e = e; }
            public void Ou(string t, int i, string n) { type = t; indice = i; nom = n; }
            public void Erreur(string cle, params (string, object)[] v) => e.Add(new ErreurPack { Cle = cle, V = v, OuType = type, OuIndice = indice, OuNom = nom });

            public void Inconnus(JsonObjet o, string[] champs) { foreach (var k in o.Cles) if (Array.IndexOf(champs, k) < 0) Erreur("pack.err.champ.inconnu", ("c", k)); }

            public string Texte(JsonObjet o, string k, bool requis)
            {
                var n = o.Get(k);
                if (n == null || n.EstNul) { if (requis) Erreur("pack.err.manque", ("c", k)); return null; }
                if (n is JsonTexte t) return t.V;
                Erreur("pack.err.texte", ("c", k)); return null;
            }

            public double? Nombre(JsonObjet o, string k, bool requis)
            {
                var n = o.Get(k);
                if (n == null || n.EstNul) { if (requis) Erreur("pack.err.manque", ("c", k)); return null; }
                if (n is JsonNombre x && !double.IsNaN(x.V) && !double.IsInfinity(x.V)) return x.V;
                Erreur("pack.err.nombre", ("c", k)); return null;
            }

            public int? Entier(JsonObjet o, string k, bool requis)
            {
                var v = Nombre(o, k, requis); if (v == null) return null;
                if (v.Value != Math.Floor(v.Value) || Math.Abs(v.Value) > int.MaxValue) { Erreur("pack.err.entier", ("c", k)); return null; }
                return (int)v.Value;
            }

            public bool Booleen(JsonObjet o, string k)
            {
                var n = o.Get(k);
                if (n == null || n.EstNul) return false;
                if (n is JsonBool b) return b.V;
                Erreur("pack.err.booleen", ("c", k)); return false;
            }

            public List<JsonNoeud> Liste(JsonObjet o, string k)
            {
                var n = o.Get(k);
                if (n == null || n.EstNul) return new List<JsonNoeud>();
                if (n is JsonTableau t) return t.Elements;
                Erreur("pack.err.liste", ("c", k)); return new List<JsonNoeud>();
            }

            public List<string> Textes(JsonObjet o, string k)
            {
                var r = new List<string>();
                foreach (var x in Liste(o, k)) { if (x is JsonTexte t) r.Add(t.V); else Erreur("pack.err.texte", ("c", k)); }
                return r;
            }
        }

        /* ---------- validation ---------- */
        /// <summary>Toutes les erreurs du pack (vide : le pack est utilisable). L'éditeur l'appelle avant chaque sauvegarde.</summary>
        public List<ErreurPack> Valider()
        {
            var e = new List<ErreurPack>();
            string type = null, nom = null; int ind = 0;
            void Err(string cle, params (string, object)[] v) => e.Add(new ErreurPack { Cle = cle, V = v, OuType = type, OuIndice = ind, OuNom = nom });

            // en-tête
            ValiderId(Id, "id", Err);
            ValiderNom(Nom, "nom", 3, 40, Err);
            if (!string.IsNullOrEmpty(Auteur)) ValiderNom(Auteur, "auteur", 1, 32, Err);
            if (!string.IsNullOrEmpty(Description)) ValiderLibre(Description, "description", 280, Err);
            if (Version < 1 || Version > 9999) Err("pack.err.borne", ("c", "version"), ("v", Version), ("a", 1), ("b", 9999));
            if (Livrees.Count > MAX_LIVREES) Err("pack.err.trop", ("c", "livrees"), ("n", MAX_LIVREES));
            if (Clubs.Count > MAX_CLUBS) Err("pack.err.trop", ("c", "clubs"), ("n", MAX_CLUBS));
            if (Joueurs.Count > MAX_JOUEURS) Err("pack.err.trop", ("c", "joueurs"), ("n", MAX_JOUEURS));

            // livrées
            var idsL = new HashSet<string>();
            for (int i = 0; i < Livrees.Count; i++)
            {
                var x = Livrees[i]; type = "livree"; ind = i + 1; nom = x.Nom;
                if (ValiderId(x.Id, "id", Err) && !idsL.Add(x.Id)) Err("pack.err.doublon.id", ("v", x.Id));
                ValiderNom(x.Nom, "nom", 2, 28, Err);
                if (x.Couleurs == null || x.Couleurs.Count < 2 || x.Couleurs.Count > 3) Err("pack.err.couleurs", ("c", "couleurs"), ("a", 2), ("b", 3));
                else foreach (var c in x.Couleurs) ValiderCouleur(c, "couleurs", Err);
                if (Array.IndexOf(MOTIFS, x.Motif) < 0) Err("pack.err.motif", ("v", x.Motif ?? ""), ("l", string.Join(", ", MOTIFS)));
            }

            // clubs
            var idsC = new Dictionary<string, PackClub>(); var noms = new HashSet<string>();
            for (int i = 0; i < Clubs.Count; i++)
            {
                var x = Clubs[i]; type = "club"; ind = i + 1; nom = x.Nom;
                if (ValiderId(x.Id, "id", Err)) { if (idsC.ContainsKey(x.Id)) Err("pack.err.doublon.id", ("v", x.Id)); else idsC[x.Id] = x; }
                if (ValiderNom(x.Nom, "nom", 3, 28, Err) && !noms.Add(x.Nom.ToLowerInvariant())) Err("pack.err.doublon.nom", ("v", x.Nom));
                if (x.Sigle == null || x.Sigle.Length < 2 || x.Sigle.Length > 4 || !x.Sigle.All(ch => (ch >= 'A' && ch <= 'Z') || (ch >= '0' && ch <= '9'))) Err("pack.err.sigle", ("v", x.Sigle ?? ""));
                if (Carriere.Reg(x.Region) == null) Err("pack.err.region", ("v", x.Region ?? ""), ("l", string.Join(", ", Carriere.REG.Select(r => r.Cle))));
                ValiderCouleur(x.C0, "couleurs", Err); ValiderCouleur(x.C1, "couleurs", Err);
                if (x.Reputation < REP_MIN || x.Reputation > REP_MAX) Err("pack.err.borne", ("c", "reputation"), ("v", x.Reputation), ("a", REP_MIN), ("b", REP_MAX));
                if (x.Budget < BUDGET_MIN || x.Budget > BUDGET_MAX) Err("pack.err.borne", ("c", "budget"), ("v", x.Budget), ("a", BUDGET_MIN), ("b", BUDGET_MAX));
                if (!string.IsNullOrEmpty(x.Livree) && !idsL.Contains(x.Livree)) Err("pack.err.ref.livree", ("v", x.Livree));
            }
            type = null; ind = 0; nom = null;
            foreach (var r in Carriere.REG)
            {
                int n = Clubs.Count(c => c.Region == r.Cle);
                if (n > r.Teams) Err("pack.err.region.pleine", ("r", r.Cle), ("n", n), ("m", r.Teams));
            }

            // joueurs
            var idsJ = new HashSet<string>(); var pseudos = new HashSet<string>();
            for (int i = 0; i < Joueurs.Count; i++)
            {
                var x = Joueurs[i]; type = "joueur"; ind = i + 1; nom = x.Pseudo;
                if (ValiderId(x.Id, "id", Err) && !idsJ.Add(x.Id)) Err("pack.err.doublon.id", ("v", x.Id));
                if (ValiderPseudo(x.Pseudo, Err) && !pseudos.Add(x.Pseudo.ToLowerInvariant())) Err("pack.err.doublon.pseudo", ("v", x.Pseudo));
                if (Array.IndexOf(Carriere.NATIONS, x.Nat) < 0) Err("pack.err.nat", ("v", x.Nat ?? ""), ("l", string.Join(", ", Carriere.NATIONS)));
                if (x.Age < AGE_MIN || x.Age > AGE_MAX) Err("pack.err.borne", ("c", "age"), ("v", x.Age), ("a", AGE_MIN), ("b", AGE_MAX));
                if (Array.IndexOf(Roles.Cles, x.Role) < 0) Err("pack.err.role", ("v", x.Role ?? ""), ("l", string.Join(", ", Roles.Cles)));
                if (!string.IsNullOrEmpty(x.Region) && Carriere.Reg(x.Region) == null) Err("pack.err.region", ("v", x.Region), ("l", string.Join(", ", Carriere.REG.Select(r => r.Cle))));
                if (string.IsNullOrEmpty(x.Club) && string.IsNullOrEmpty(x.Region)) Err("pack.err.libre.region");
                if (!string.IsNullOrEmpty(x.Club) && !idsC.ContainsKey(x.Club)) Err("pack.err.ref.club", ("v", x.Club));
                if (x.Potentiel.HasValue && (x.Potentiel < POT_MIN || x.Potentiel > POT_MAX || Math.Round(x.Potentiel.Value, 1) != x.Potentiel.Value))
                    Err("pack.err.pot", ("v", Carriere.NombreJs(x.Potentiel.Value)), ("a", POT_MIN), ("b", POT_MAX));
                for (int k = 0; k < Attr.Nombre; k++)
                    if (x.A[k].HasValue && (x.A[k] < ATTR_MIN || x.A[k] > ATTR_MAX)) Err("pack.err.borne", ("c", Attr.Cles[k]), ("v", x.A[k].Value), ("a", ATTR_MIN), ("b", ATTR_MAX));
            }

            // effectifs : 5 joueurs au plus par club, 1 joueur d'une autre région au plus
            for (int i = 0; i < Clubs.Count; i++)
            {
                var c = Clubs[i]; if (c.Id == null) continue; type = "club"; ind = i + 1; nom = c.Nom;
                var js = Joueurs.Where(j => j.Club == c.Id).ToList();
                if (js.Count > Carriere.EFFECTIF_MAX) Err("pack.err.effectif", ("n", js.Count), ("m", Carriere.EFFECTIF_MAX));
                int imp = js.Count(j => !string.IsNullOrEmpty(j.Region) && j.Region != c.Region);
                if (imp > Carriere.IMPORTS_MAX) Err("pack.err.imports", ("n", imp), ("m", Carriere.IMPORTS_MAX));
            }
            return e;
        }

        delegate void Rapport(string cle, params (string, object)[] v);

        static bool ValiderId(string v, string champ, Rapport err)
        {
            if (v == null) { err("pack.err.manque", ("c", champ)); return false; }
            bool ok = v.Length >= 1 && v.Length <= 32 && v.All(ch => (ch >= 'a' && ch <= 'z') || (ch >= '0' && ch <= '9') || ch == '-');
            if (!ok) err("pack.err.id", ("v", v));
            return ok;
        }

        /// <summary>Nom de club, de livrée, de pack : lettres (accents compris), chiffres, espace simple, - ' ’ . &amp;.</summary>
        static bool ValiderNom(string v, string champ, int min, int max, Rapport err)
        {
            if (v == null) { err("pack.err.manque", ("c", champ)); return false; }
            if (v.Length < min || v.Length > max) { err("pack.err.longueur", ("c", champ), ("a", min), ("b", max), ("n", v.Length)); return false; }
            foreach (char ch in v)
                if (!(char.IsLetterOrDigit(ch) || ch == ' ' || ch == '-' || ch == '\'' || ch == '’' || ch == '.' || ch == '&'))
                { err("pack.err.car", ("c", champ), ("x", Visible(ch))); return false; }
            if (v.Trim() != v || v.Contains("  ")) { err("pack.err.espaces", ("c", champ)); return false; }
            return true;
        }

        /// <summary>Pseudo : 2 à 16 lettres, chiffres, - _ . (pas d'espace, comme les pseudos du jeu).</summary>
        static bool ValiderPseudo(string v, Rapport err)
        {
            if (v == null) { err("pack.err.manque", ("c", "pseudo")); return false; }
            if (v.Length < 2 || v.Length > 16) { err("pack.err.longueur", ("c", "pseudo"), ("a", 2), ("b", 16), ("n", v.Length)); return false; }
            foreach (char ch in v)
                if (!(char.IsLetterOrDigit(ch) || ch == '-' || ch == '_' || ch == '.')) { err("pack.err.car", ("c", "pseudo"), ("x", Visible(ch))); return false; }
            return true;
        }

        /// <summary>Texte libre (description) : pas de caractère de contrôle ni de balise (&lt; &gt;), 280 caractères au plus.</summary>
        static void ValiderLibre(string v, string champ, int max, Rapport err)
        {
            if (v.Length > max) { err("pack.err.longueur", ("c", champ), ("a", 0), ("b", max), ("n", v.Length)); return; }
            foreach (char ch in v)
                if (char.IsControl(ch) && ch != '\n' || ch == '<' || ch == '>' || char.IsSurrogate(ch)) { err("pack.err.car", ("c", champ), ("x", Visible(ch))); return; }
        }

        static string Visible(char ch) => char.IsControl(ch) || char.IsSurrogate(ch) || ch == ' ' ? "U+" + ((int)ch).ToString("X4", CultureInfo.InvariantCulture) : ch.ToString();

        public static bool CouleurOk(string c) => c != null && c.Length == 7 && c[0] == '#' && c.Skip(1).All(Uri.IsHexDigit);

        static void ValiderCouleur(string c, string champ, Rapport err) { if (!CouleurOk(c)) err("pack.err.couleur", ("c", champ), ("v", c ?? "")); }

        /* ---------- depuis le monde d'origine ---------- */
        /// <summary>
        /// Copie d'un monde inventé (sans carrière) en pack : tous ses clubs, joueurs et agents libres, couleurs converties en #rrggbb.
        /// Point de départ de l'éditeur pour « modifier » des clubs existants ; remplacerLibres est vrai (le pack décrit tout le monde).
        /// </summary>
        public static PackMonde DepuisMonde(Partie S, string id, string nom)
        {
            var p = new PackMonde { Id = id, Nom = nom, RemplacerLibres = true };
            var idClub = new Dictionary<string, string>(); var pris = new HashSet<string>();
            foreach (var t in S.Teams.Valeurs())
            {
                var c = new PackClub
                {
                    Id = Unique(Slug(t.Name, "club"), pris), Nom = t.Name, Sigle = t.Short, Region = t.Region,
                    C0 = EnHex(t.Col[0]) ?? "#2f80ff", C1 = EnHex(t.Col.Length > 1 ? t.Col[1] : null) ?? "#151c28",
                    Reputation = (int)Clamp(RoundJs(t.Rep), REP_MIN, REP_MAX), Budget = (int)Clamp(RoundJs(t.Budget), BUDGET_MIN, BUDGET_MAX),
                };
                idClub[t.Id] = c.Id; p.Clubs.Add(c);
            }
            foreach (var j in S.Players.Valeurs())
            {
                var x = new PackJoueur
                {
                    Id = Unique(Slug(j.Nom, "joueur"), pris), Pseudo = j.Nom, Nat = j.Nat, Age = (int)Clamp(j.Age, AGE_MIN, AGE_MAX), Role = j.Role, Region = j.Region,
                    Club = j.Team != null && idClub.TryGetValue(j.Team, out var ic) ? ic : null,
                    Potentiel = Math.Round(Clamp(j.Pot, POT_MIN, POT_MAX), 1, MidpointRounding.AwayFromZero),
                };
                for (int k = 0; k < Attr.Nombre; k++) x.A[k] = (int)Clamp(RoundJs(j.A[k]), ATTR_MIN, ATTR_MAX);
                p.Joueurs.Add(x);
            }
            return p;
        }

        /// <summary>Identifiant de pack à partir d'un nom : minuscules sans accents, chiffres et tirets.</summary>
        public static string Slug(string s, string defaut)
        {
            var sb = new StringBuilder();
            foreach (char ch in (s ?? "").Normalize(NormalizationForm.FormD).ToLowerInvariant())
            {
                if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
                if ((ch >= 'a' && ch <= 'z') || (ch >= '0' && ch <= '9')) sb.Append(ch);
                else if (sb.Length > 0 && sb[sb.Length - 1] != '-') sb.Append('-');
            }
            var r = sb.ToString().Trim('-');
            if (r.Length > 28) r = r.Substring(0, 28).Trim('-');
            return r.Length > 0 ? r : defaut;
        }

        public static string Unique(string b, HashSet<string> pris)
        {
            string r = b; int n = 2;
            while (!pris.Add(r)) r = b + "-" + n++;
            return r;
        }

        /// <summary>Couleur du jeu (« #rrggbb » ou « hsl(h s% l%) ») en #rrggbb, ou null.</summary>
        public static string EnHex(string c)
        {
            if (string.IsNullOrEmpty(c)) return null;
            if (CouleurOk(c)) return c.ToLowerInvariant();
            if (!c.StartsWith("hsl(", StringComparison.Ordinal)) return null;
            var p = c.Substring(4).TrimEnd(')').Replace("%", "").Replace(",", " ").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (p.Length < 3) return null;
            if (!double.TryParse(p[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var h) || !double.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var s)
                || !double.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var l)) return null;
            s /= 100; l /= 100; h = ((h % 360) + 360) % 360;
            double a = s * Math.Min(l, 1 - l);
            double F(int n) { double k = (n + h / 30) % 12; return l - a * Math.Max(-1, Math.Min(Math.Min(k - 3, 9 - k), 1)); }
            int B(double v) => (int)Math.Round(Clamp(v, 0, 1) * 255);
            return "#" + B(F(0)).ToString("x2", CultureInfo.InvariantCulture) + B(F(8)).ToString("x2", CultureInfo.InvariantCulture) + B(F(4)).ToString("x2", CultureInfo.InvariantCulture);
        }
    }

    /// <summary>Application d'un pack au monde, au début d'une nouvelle carrière.</summary>
    public sealed partial class Carriere
    {
        /// <summary>
        /// Applique un pack au monde tout juste généré (NewWorld), avant StartCareer. Refusé (liste d'erreurs non vide, monde inchangé)
        /// si une carrière est en cours, si un pack est déjà appliqué ou si le pack n'est pas valide.
        /// </summary>
        public List<ErreurPack> AppliquerPack(PackMonde pack)
        {
            var err = new List<ErreurPack>();
            if (S.User != null || S.Pack != null || S.Season != 1 || S.Week != 0) { err.Add(new ErreurPack { Cle = "pack.err.encours" }); return err; }
            err = pack.Valider();
            if (err.Count > 0) return err;

            long g0 = H.Graine;
            Hasard Der(string sel)
            {
                uint h = 2166136261; foreach (char ch in sel) { h ^= ch; h *= 16777619; }
                return new Hasard(1 + Math.Abs((g0 * 31 + h) % 2147483645));
            }

            // 1. les clubs du pack prennent la place des clubs générés de leur région, rang de réputation contre rang de réputation
            var info = new InfoPack { Id = pack.Id, Nom = pack.Nom, Version = pack.Version, Empreinte = pack.Empreinte() };
            var clubDe = new Dictionary<string, Equipe>();
            foreach (var reg in REG)
            {
                var gen = TriJs.Trier(S.Teams.Valeurs().Where(t => t.Region == reg.Cle).ToList(), (a, b) => b.Rep - a.Rep);
                var pc = TriJs.Trier(pack.Clubs.Where(c => c.Region == reg.Cle).ToList(), (a, b) => b.Reputation - a.Reputation);
                for (int i = 0; i < pc.Count && i < gen.Count; i++)
                {
                    var c = pc[i]; var t = gen[i];
                    t.Name = c.Nom; t.Short = c.Sigle; t.Rep = c.Reputation; t.Budget = c.Budget; t.Col = new[] { c.C0, c.C1 };
                    t.StaffQ = Clamp(7 + c.Reputation / 9.0, 4, 19);
                    clubDe[c.Id] = t;
                    var lv = string.IsNullOrEmpty(c.Livree) ? null : pack.Livrees.FirstOrDefault(l => l.Id == c.Livree);
                    if (lv != null) info.Livrees[t.Id] = new PackLivree { Id = lv.Id, Nom = lv.Nom, Motif = lv.Motif, Couleurs = lv.Couleurs.ToList() };
                    // joueurs générés : gardés pour compléter le club à 3, les autres quittent le monde
                    int k = pack.Joueurs.Count(j => j.Club == c.Id);
                    var ids = t.Starters.Concat(t.Roster.Where(x => !t.Starters.Contains(x))).ToList();
                    for (int n = 0; n < ids.Count; n++)
                        if (n >= Math.Max(0, PackMonde.JOUEURS_PAR_CLUB - k)) { var p = Pl(ids[n]); if (p != null) { Release(p); S.Players.Retirer(p.Id); } }
                    foreach (var id in t.Roster) { var p = Pl(id); foreach (var x in p.Chem.Keys.ToList()) if (!S.Players.Contient(x)) p.Chem.Remove(x); }
                }
            }

            // 2. agents libres générés : partent si le pack décrit les siens
            if (pack.RemplacerLibres) foreach (var p in S.Players.Valeurs().Where(p => p.Team == null)) S.Players.Retirer(p.Id);

            // 3. les joueurs du pack ; un joueur généré qui porte le même pseudo en change
            var pseudos = new HashSet<string>(pack.Joueurs.Select(j => j.Pseudo.ToLowerInvariant()));
            foreach (var p in S.Players.Valeurs())
                if (pseudos.Contains(p.Nom.ToLowerInvariant()))
                {
                    string b = p.Nom, n = b; int s = 2;
                    while (pseudos.Contains(n.ToLowerInvariant()) || S.Names.Contient(n.ToLowerInvariant())) n = b + s++;
                    p.Nom = n; S.Names[n.ToLowerInvariant()] = true;
                }
            var nouveaux = new HashSet<string>();
            foreach (var pj in pack.Joueurs)
            {
                var t = pj.Club != null ? clubDe[pj.Club] : null;
                var p = JoueurDuPack(pj, string.IsNullOrEmpty(pj.Region) ? t.Region : pj.Region, Der("j:" + pj.Id));
                nouveaux.Add(p.Id);
                if (t == null) continue;
                var d = Der("c:" + pj.Id);
                foreach (var oid in t.Roster) { double c = d.Ri(40, 75); p.Chem[oid] = c; Pl(oid).Chem[p.Id] = c; }
                Sign(p, t, Ask(p), 1 + d.Ri(0, 2));
            }
            foreach (var t in clubDe.Values) M.FixStarters(t);

            // 4. popularité (comme popOf, avec un hasard dérivé) des joueurs du pack et des clubs touchés
            var touches = new HashSet<string>(clubDe.Values.SelectMany(t => t.Roster)); touches.UnionWith(nouveaux);
            foreach (var p in S.Players.Valeurs())
                if (touches.Contains(p.Id))
                {
                    var t = p.Team != null ? S.Teams.Ou(p.Team) : null;
                    p.Pop = RoundJs(Clamp(MoteurMatch.Ovr(p) * .7 + (t != null ? t.Rep * .35 : 0) - 20 + Der("pop:" + p.Id).Gauss() * 5, 1, 100));
                }
            S.Pack = info;
            return err;
        }

        /// <summary>Un joueur du pack : ses valeurs ; ce qu'il ne dit pas (attributs manquants, caractère, pic de forme) vient d'un hasard dérivé.</summary>
        Joueur JoueurDuPack(PackJoueur pj, string region, Hasard d)
        {
            var p = new Joueur { Id = "p" + S.Nid++ };
            var donnes = Enumerable.Range(0, Attr.Nombre).Where(k => pj.A[k].HasValue).Select(k => (double)pj.A[k].Value).ToList();
            double bas = donnes.Count > 0 ? Avg(donnes) : 10;
            var rw = Roles.Poids[pj.Role];
            for (int k = 0; k < Attr.Nombre; k++)
                p.A[k] = pj.A[k].HasValue ? pj.A[k].Value : Clamp(RoundJs(bas + (rw[k] != 0 ? rw[k] * .75 : -.4) + d.Gauss() * 1.3), 1, 20);
            p.Nom = pj.Pseudo; S.Names[pj.Pseudo.ToLowerInvariant()] = true;
            p.Age = pj.Age; p.Nat = pj.Nat; p.Region = region; p.Role = pj.Role;
            p.Peak = d.Ri(21, 25);
            p.Pot = pj.Potentiel ?? Clamp(Avg(p.A) + (p.Age < p.Peak ? (p.Peak - p.Age) * .5 : 0), 6, 19.6);
            p.Amb = d.Ri(4, 19); p.Loy = d.Ri(3, 19); p.Tilt = d.Ri(2, 18); p.Team = null; p.Ct = null;
            p.Mor = 65; p.Fat = 15; p.Pop = 0;
            for (int k = 0; k < Attr.Nombre; k++) p.Nz[k] = d.Gauss() * .6;
            S.Players[p.Id] = p;
            return p;
        }
    }
}
