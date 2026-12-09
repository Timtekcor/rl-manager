using System;
using System.Collections.Generic;
using System.Linq;
using Kickdrive.Coeur.Commun;
using Kickdrive.Coeur.Moteur;
using static Kickdrive.Coeur.Commun.Outils;

namespace Kickdrive.Coeur.Carriere
{
    /* ==========================================================================================================
       P14 · Saison e-sport complète (#420) : le « Circuit Kickdrive ».
       Une saison = 2 splits (3 Opens régionaux en ligne + un Major en LAN chacun), puis le Mondial en LAN.
       Les points du split (Pts.Sp) qualifient pour le Major, les points du circuit (Pts.Ss, Opens + Majors) pour le Mondial,
       avec des places par région (QUOTA). Fin de saison : trophées (MVP, révélation, meilleur manager, équipe-type,
       top 10 mondial des joueurs) et palmarès gardé saison après saison (servira à P21 Légendes).
       Le calendrier garde ses 21 semaines (CAL) : le circuit habille et prolonge l'existant, il n'ajoute aucun match.
       Une sauvegarde d'avant P14 garde l'ancien format pour la saison en cours ; le circuit commence à la saison suivante.
       ========================================================================================================== */

    /// <summary>Salle d'une épreuve : ville hôte (clé de texte « coeur.ville.* »), places, public et ambiance (pour le match 3D).</summary>
    public sealed class LieuEpreuve
    {
        /// <summary>Clé courte de la ville (« lyon ») ; null pour une épreuve en ligne.</summary>
        public string Ville;
        /// <summary>Nom français de la ville, tel qu'il apparaît dans les messages.</summary>
        public string VilleNom;
        /// <summary>Clé de texte du nom de la ville : T(VilleCle).</summary>
        public string VilleCle => Ville == null ? null : "coeur.ville." + Ville;
        public int Capacite, Public;
        /// <summary>Ambiance de 0 (salle froide) à 1 (salle en feu) : monte avec les tours et quand une équipe locale est encore là.</summary>
        public double Ambiance;
        public bool Lan;
    }

    /// <summary>Une semaine du calendrier de la saison, vue par le circuit.</summary>
    public sealed class EtapeCalendrier
    {
        public int Semaine;
        /// <summary>Libellé brut de CAL (« Open 3 », « Major 1 », « Été »…), traduit par les clés « u.cal.* ».</summary>
        public string Label;
        /// <summary>Type d'épreuve du cœur : open, duo, solo, major, worlds ; null sans épreuve.</summary>
        public string Ev;
        /// <summary>Clé de l'épreuve : open1…open6, duo, solo, major1, major2, mondial ; null sans épreuve.</summary>
        public string Cle;
        /// <summary>Phase : intersaison, split1, split2, mondial, fin.</summary>
        public string Phase;
        /// <summary>1 ou 2 pendant un split, 0 sinon.</summary>
        public int Split;
        /// <summary>Nom affiché : T(NomCle, ("n", N)). Sans épreuve : T("u.cal." + Label).</summary>
        public string NomCle;
        public int N;
        /// <summary>Nom français de l'épreuve tel qu'il est écrit dans l'historique (S.Hist) et les messages.</summary>
        public string Nom;
        /// <summary>Clé du texte « comment on s'y qualifie » (« circuit.qualif.* », avec {n} = places de la région du joueur).</summary>
        public string QualifCle;
        public int Places;
        public bool Lan, Points, Mercato, NouveauFormat;
        /// <summary>Semaine passée (ou épreuve de la semaine déjà finie), semaine en cours, épreuve en train de se jouer.</summary>
        public bool Passee, Actuelle, EnCours;
        /// <summary>Salle (Majors et Mondial) ; null en ligne.</summary>
        public LieuEpreuve Lieu;
        /// <summary>Résultat d'une épreuve internationale finie (vainqueur, finaliste, public), sinon null.</summary>
        public EpreuveJouee Resultat;
    }

    /// <summary>Une ligne du classement du circuit d'une région.</summary>
    public sealed class LigneCircuit
    {
        public string Equipe, Nom, Court, Region;
        public double PtsSplit, PtsCircuit;
        /// <summary>Rang dans la région (1 = premier).</summary>
        public int Rang;
        /// <summary>Dans les places qualificatives de la région (QUOTA) pour le prochain Major (split) ou le Mondial (circuit).</summary>
        public bool Qualifie, EstJoueur;
    }

    /// <summary>Un joueur du classement mondial (top 10) ou d'un trophée. Les noms sont copiés : le palmarès survit aux retraites.</summary>
    public sealed class JoueurClasse
    {
        public string Pid, Nom, Equipe, NomEquipe, Region, Role;
        public int Rang, Age, Note, Gp, G, As, Sv, Mvp;
        /// <summary>Note du classement (0 à 100) et ses trois parts (0 à 100) : stats par manche, résultats de l'équipe, niveau.</summary>
        public double Score, Stats, Resultats, Niveau;
    }

    /// <summary>Le meilleur manager de la saison : l'équipe qui a le plus dépassé ce qu'on attendait d'elle.</summary>
    public sealed class ManagerPrime
    {
        public string Nom, Equipe, NomEquipe;
        public bool EstJoueur;
        /// <summary>Rang mondial attendu (réputation au début de la saison) et rang obtenu (résultats).</summary>
        public int Attendu, Obtenu;
    }

    /// <summary>Une épreuve internationale jouée (Major, Mondial).</summary>
    public sealed class EpreuveJouee
    {
        public string Cle, Nom, Ville, Vainqueur, VainqueurNom, Finaliste, FinalisteNom;
        public int Split, Capacite, Public;
        /// <summary>Place finale de chaque équipe (1, 2, 3, 5, 9).</summary>
        public Ordre<int> Places = new Ordre<int>();
    }

    /// <summary>Les trophées d'une saison (une ligne du palmarès).</summary>
    public sealed class TropheesSaison
    {
        public int Saison, Annee;
        public string Champion, ChampionNom;
        public List<EpreuveJouee> Epreuves = new List<EpreuveJouee>();
        public JoueurClasse Mvp, Revelation;
        public ManagerPrime Manager;
        public List<JoueurClasse> EquipeType = new List<JoueurClasse>();
        public List<JoueurClasse> Top10 = new List<JoueurClasse>();
    }

    /// <summary>État du circuit, sauvegardé sous la clé « circuit ».</summary>
    public sealed class EtatCircuit
    {
        /// <summary>Première saison au format circuit (une sauvegarde plus ancienne finit sa saison à l'ancien format).</summary>
        public int Debut;
        /// <summary>Saison préparée (villes, réputations de départ).</summary>
        public int Saison;
        /// <summary>Graine fixée à la création : les tirages du circuit ne touchent pas au hasard principal.</summary>
        public long Graine;
        public Ordre<double> Rep0 = new Ordre<double>();
        /// <summary>Villes hôtes et capacités : Major 1, Major 2, Mondial.</summary>
        public List<string> Villes = new List<string>();
        public List<int> Capacites = new List<int>();
        public List<EpreuveJouee> Epreuves = new List<EpreuveJouee>();
        /// <summary>Palmarès, la saison la plus récente en premier.</summary>
        public List<TropheesSaison> Palmares = new List<TropheesSaison>();
        /// <summary>Managers (inventés) des clubs de l'ordinateur.</summary>
        public Ordre<string> Managers = new Ordre<string>();

        /* ---------- sauvegarde ---------- */
        static JsonNoeud N(double v) => JsonNoeud.De(v);
        static JsonNoeud T(string v) => JsonNoeud.De(v);
        static bool Present(JsonObjet o, string k) => o != null && o.A(k) && !o.Get(k).EstNul;
        static string Txt(JsonObjet o, string k) => Present(o, k) && o.Get(k) is JsonTexte t ? t.V : null;
        static double Nb(JsonObjet o, string k) => Present(o, k) && o.Get(k) is JsonNombre n ? n.V : 0;
        static int Ent(JsonObjet o, string k) => (int)Nb(o, k);
        static JsonObjet Obj(JsonObjet o, string k) => Present(o, k) ? o.Get(k) as JsonObjet : null;
        static IEnumerable<JsonNoeud> Tab(JsonObjet o, string k) => Present(o, k) && o.Get(k) is JsonTableau t ? t.Elements : Enumerable.Empty<JsonNoeud>();

        public static JsonObjet EnJson(EtatCircuit e)
        {
            var o = new JsonObjet();
            o["debut"] = N(e.Debut); o["saison"] = N(e.Saison); o["graine"] = N(e.Graine);
            var r = new JsonObjet(); foreach (var k in e.Rep0.Cles) r[k] = N(e.Rep0[k]); o["rep0"] = r;
            var v = new JsonTableau(); foreach (var x in e.Villes) v.Add(T(x)); o["villes"] = v;
            var c = new JsonTableau(); foreach (var x in e.Capacites) c.Add(N(x)); o["cap"] = c;
            var ep = new JsonTableau(); foreach (var x in e.Epreuves) ep.Add(EpreuveJson(x)); o["epreuves"] = ep;
            var pa = new JsonTableau(); foreach (var x in e.Palmares) pa.Add(TropheesJson(x)); o["palmares"] = pa;
            var m = new JsonObjet(); foreach (var k in e.Managers.Cles) m[k] = T(e.Managers[k]); o["managers"] = m;
            return o;
        }

        public static EtatCircuit DepuisJson(JsonObjet o)
        {
            var e = new EtatCircuit { Debut = Ent(o, "debut"), Saison = Ent(o, "saison"), Graine = (long)Nb(o, "graine") };
            if (Obj(o, "rep0") is JsonObjet r) foreach (var k in r.Cles) e.Rep0[k] = Nb(r, k);
            foreach (var x in Tab(o, "villes")) e.Villes.Add(x.Texte);
            foreach (var x in Tab(o, "cap")) e.Capacites.Add(x.Entier);
            foreach (var x in Tab(o, "epreuves")) if (x is JsonObjet j) e.Epreuves.Add(LireEpreuve(j));
            foreach (var x in Tab(o, "palmares")) if (x is JsonObjet j) e.Palmares.Add(LireTrophees(j));
            if (Obj(o, "managers") is JsonObjet m) foreach (var k in m.Cles) e.Managers[k] = Txt(m, k);
            return e;
        }

        static JsonObjet EpreuveJson(EpreuveJouee x)
        {
            var o = new JsonObjet();
            o["cle"] = T(x.Cle); o["nom"] = T(x.Nom); o["split"] = N(x.Split); o["ville"] = T(x.Ville); o["cap"] = N(x.Capacite); o["public"] = N(x.Public);
            o["v"] = T(x.Vainqueur); o["vn"] = T(x.VainqueurNom); o["f"] = T(x.Finaliste); o["fn"] = T(x.FinalisteNom);
            var p = new JsonObjet(); foreach (var k in x.Places.Cles) p[k] = N(x.Places[k]); o["places"] = p;
            return o;
        }

        static EpreuveJouee LireEpreuve(JsonObjet o)
        {
            var x = new EpreuveJouee
            {
                Cle = Txt(o, "cle"), Nom = Txt(o, "nom"), Split = Ent(o, "split"), Ville = Txt(o, "ville"), Capacite = Ent(o, "cap"), Public = Ent(o, "public"),
                Vainqueur = Txt(o, "v"), VainqueurNom = Txt(o, "vn"), Finaliste = Txt(o, "f"), FinalisteNom = Txt(o, "fn"),
            };
            if (Obj(o, "places") is JsonObjet p) foreach (var k in p.Cles) x.Places[k] = Ent(p, k);
            return x;
        }

        static JsonNoeud JoueurJson(JoueurClasse j)
        {
            if (j == null) return JsonNul.Valeur;
            var o = new JsonObjet();
            o["pid"] = T(j.Pid); o["nom"] = T(j.Nom); o["eq"] = T(j.Equipe); o["neq"] = T(j.NomEquipe); o["reg"] = T(j.Region); o["role"] = T(j.Role);
            o["rang"] = N(j.Rang); o["age"] = N(j.Age); o["note"] = N(j.Note); o["gp"] = N(j.Gp); o["g"] = N(j.G); o["as"] = N(j.As); o["sv"] = N(j.Sv); o["mvp"] = N(j.Mvp);
            o["score"] = N(j.Score); o["st"] = N(j.Stats); o["res"] = N(j.Resultats); o["niv"] = N(j.Niveau);
            return o;
        }

        static JoueurClasse LireJoueur(JsonObjet o) => o == null ? null : new JoueurClasse
        {
            Pid = Txt(o, "pid"), Nom = Txt(o, "nom"), Equipe = Txt(o, "eq"), NomEquipe = Txt(o, "neq"), Region = Txt(o, "reg"), Role = Txt(o, "role"),
            Rang = Ent(o, "rang"), Age = Ent(o, "age"), Note = Ent(o, "note"), Gp = Ent(o, "gp"), G = Ent(o, "g"), As = Ent(o, "as"), Sv = Ent(o, "sv"), Mvp = Ent(o, "mvp"),
            Score = Nb(o, "score"), Stats = Nb(o, "st"), Resultats = Nb(o, "res"), Niveau = Nb(o, "niv"),
        };

        static JsonObjet TropheesJson(TropheesSaison t)
        {
            var o = new JsonObjet();
            o["s"] = N(t.Saison); o["an"] = N(t.Annee); o["champ"] = T(t.Champion); o["champN"] = T(t.ChampionNom);
            var ep = new JsonTableau(); foreach (var x in t.Epreuves) ep.Add(EpreuveJson(x)); o["epreuves"] = ep;
            o["mvp"] = JoueurJson(t.Mvp); o["rev"] = JoueurJson(t.Revelation);
            if (t.Manager == null) o["man"] = JsonNul.Valeur;
            else
            {
                var m = new JsonObjet(); m["nom"] = T(t.Manager.Nom); m["eq"] = T(t.Manager.Equipe); m["neq"] = T(t.Manager.NomEquipe);
                m["moi"] = JsonNoeud.De(t.Manager.EstJoueur); m["att"] = N(t.Manager.Attendu); m["obt"] = N(t.Manager.Obtenu); o["man"] = m;
            }
            var et = new JsonTableau(); foreach (var x in t.EquipeType) et.Add(JoueurJson(x)); o["type"] = et;
            var tp = new JsonTableau(); foreach (var x in t.Top10) tp.Add(JoueurJson(x)); o["top10"] = tp;
            return o;
        }

        static TropheesSaison LireTrophees(JsonObjet o)
        {
            var t = new TropheesSaison { Saison = Ent(o, "s"), Annee = Ent(o, "an"), Champion = Txt(o, "champ"), ChampionNom = Txt(o, "champN") };
            foreach (var x in Tab(o, "epreuves")) if (x is JsonObjet j) t.Epreuves.Add(LireEpreuve(j));
            t.Mvp = LireJoueur(Obj(o, "mvp")); t.Revelation = LireJoueur(Obj(o, "rev"));
            if (Obj(o, "man") is JsonObjet m)
                t.Manager = new ManagerPrime { Nom = Txt(m, "nom"), Equipe = Txt(m, "eq"), NomEquipe = Txt(m, "neq"), EstJoueur = Present(m, "moi") && m.Get("moi") is JsonBool b && b.V, Attendu = Ent(m, "att"), Obtenu = Ent(m, "obt") };
            foreach (var x in Tab(o, "type")) if (x is JsonObjet j) t.EquipeType.Add(LireJoueur(j));
            foreach (var x in Tab(o, "top10")) if (x is JsonObjet j) t.Top10.Add(LireJoueur(j));
            return t;
        }
    }

    public sealed partial class Carriere
    {
        /* ---------- données du circuit ---------- */
        /// <summary>Villes hôtes possibles des LAN : clé, nom français (le texte affiché vient de « coeur.ville.clé »), région.</summary>
        static readonly (string cle, string nom, string reg)[] VILLES =
        {
            ("lyon", "Lyon", "EU"), ("rotterdam", "Rotterdam", "EU"), ("goteborg", "Göteborg", "EU"), ("porto", "Porto", "EU"), ("turin", "Turin", "EU"), ("cracovie", "Cracovie", "EU"),
            ("montreal", "Montréal", "NA"), ("denver", "Denver", "NA"), ("atlanta", "Atlanta", "NA"), ("vancouver", "Vancouver", "NA"),
            ("santiago", "Santiago", "SAM"), ("curitiba", "Curitiba", "SAM"),
            ("casablanca", "Casablanca", "MENA"), ("mascate", "Mascate", "MENA"),
            ("auckland", "Auckland", "OCE"), ("perth", "Perth", "OCE"),
            ("osaka", "Osaka", "APAC"), ("busan", "Busan", "APAC"),
            ("nairobi", "Nairobi", "SSA"), ("durban", "Durban", "SSA"),
        };
        /// <summary>Noms français des épreuves du circuit (les clés « coeur.ev.* » les traduisent).</summary>
        public const string NOM_MAJOR1 = "Major de printemps", NOM_MAJOR2 = "Major d’été", NOM_MONDIAL = "Mondial";
        /// <summary>Manches jouées au minimum pour entrer au classement mondial des joueurs.</summary>
        public const int CLASSEMENT_GP_MIN = 6;
        /// <summary>Âge maximum (en fin de saison) pour le trophée de la révélation.</summary>
        public const int REVELATION_AGE = 20;
        /// <summary>Effets des trophées sur le club du joueur : moral (MVP, révélation, équipe-type) et confiance du propriétaire (manager).</summary>
        const double MOR_MVP = 12, MOR_REV = 10, MOR_TYPE = 6, CONF_MANAGER = 5;

        /// <summary>Phase d'une semaine du calendrier (21 semaines).</summary>
        public static string PhaseDe(int w) => w <= 1 ? "intersaison" : w <= 8 ? "split1" : w <= 16 ? "split2" : w <= 19 ? "mondial" : "fin";
        public static int SplitDe(int w) => w >= 2 && w <= 8 ? 1 : w >= 9 && w <= 16 ? 2 : 0;

        static long GraineDerivee(long g, int a, int b, int sel)
        {
            long x = Math.Abs(g % 2147483629) + 1;
            x = (x * 31 + a * 7919L + b * 104729L + sel * 15485863L) % 2147483646;
            return x <= 0 ? x + 2147483646 : x;
        }

        /* ---------- état ---------- */
        /// <summary>État du circuit, créé au besoin. Une sauvegarde d'avant P14 chargée en cours de saison commence le circuit à la saison suivante.</summary>
        public EtatCircuit Circuit()
        {
            if (S.Circuit == null)
                S.Circuit = new EtatCircuit { Debut = S.Week <= 2 && S.Event == null ? S.Season : S.Season + 1, Graine = S.Seed ?? H.Graine, Saison = 0 };
            if (S.Circuit.Saison != S.Season) PreparerSaison(S.Circuit);
            return S.Circuit;
        }

        /// <summary>Début de carrière : le circuit commence tout de suite.</summary>
        void CircuitCreer() { S.Circuit = null; Circuit().Debut = S.Season; }

        /// <summary>La saison s se joue au format circuit (noms des Majors, trophées).</summary>
        public bool FormatCircuit(int s) => s >= Circuit().Debut;

        /// <summary>Prépare une saison : réputation de départ de chaque club (meilleur manager) et villes hôtes des 3 LAN.</summary>
        void PreparerSaison(EtatCircuit e)
        {
            e.Saison = S.Season; e.Epreuves.Clear(); e.Rep0 = new Ordre<double>();
            foreach (var t in S.Teams.Valeurs()) e.Rep0[t.Id] = t.Rep;
            var h = new Hasard(GraineDerivee(e.Graine, S.Season, 0, 14));
            e.Villes.Clear(); e.Capacites.Clear();
            for (int i = 0; i < 3; i++)
            {
                // région hôte tirée selon sa force (l'Europe et l'Amérique du Nord accueillent le plus souvent), une ville par LAN
                var pool = VILLES.Where(v => !e.Villes.Contains(v.cle)).ToList();
                double tot = pool.Sum(v => Math.Pow(Reg(v.reg).Str, 6)), x = h.Rnd() * tot;
                var choix = pool[pool.Count - 1];
                foreach (var v in pool) { x -= Math.Pow(Reg(v.reg).Str, 6); if (x <= 0) { choix = v; break; } }
                e.Villes.Add(choix.cle);
                e.Capacites.Add(i < 2 ? h.Ri(14, 28) * 500 : h.Ri(32, 48) * 500);
            }
        }

        /// <summary>Nom d'un tournoi au moment où il commence (startEvent) : « Open 3 », « Open 2c2 », « Major de printemps », « Mondial »…
        /// À l'ancien format (sauvegarde d'avant P14, saison en cours) : « Major 1 », « Major 2 ».</summary>
        string NomEpreuve(Semaine info)
        {
            string type = info.Ev;
            if (EvFmt(type) != null) return info.L;
            if (type == "open") return $"Open {info.N}";
            if (type == "major") return FormatCircuit(S.Season) ? (info.N == 1 ? NOM_MAJOR1 : NOM_MAJOR2) : $"Major {info.N}";
            return NOM_MONDIAL;
        }

        static string CleEpreuve(Semaine info) =>
            info.Ev == "open" ? "open" + info.N : info.Ev == "duo" ? "duo" : info.Ev == "solo" ? "solo" : info.Ev == "major" ? "major" + info.N : info.Ev == "worlds" ? "mondial" : null;

        /// <summary>Index de la salle (0 : Major 1, 1 : Major 2, 2 : Mondial), -1 pour une épreuve en ligne.</summary>
        static int IndexLieu(Semaine info) => info.Ev == "major" ? Math.Max(0, Math.Min(1, info.N - 1)) : info.Ev == "worlds" ? 2 : -1;

        static string NomVille(string cle) { foreach (var v in VILLES) if (v.cle == cle) return v.nom; return cle; }
        static string RegionVille(string cle) { foreach (var v in VILLES) if (v.cle == cle) return v.reg; return null; }

        /// <summary>Salle d'une semaine du calendrier ; br et tour (optionnels) règlent le public et l'ambiance du moment.</summary>
        LieuEpreuve Lieu(Semaine info, Tableau br, int tour)
        {
            int i = IndexLieu(info);
            if (i < 0) return new LieuEpreuve { Lan = false };
            var e = Circuit();
            string ville = e.Villes[i]; int cap = e.Capacites[i];
            string reg = RegionVille(ville);
            int R = br?.R ?? 4;
            double prog = R > 1 ? Clamp((double)tour / (R - 1), 0, 1) : 1;
            // une équipe de la région hôte encore en lice remplit la salle
            bool local = false;
            if (br != null && br.Rounds.Count > 0)
            {
                var r = br.Rounds[Math.Min(tour, br.Rounds.Count - 1)];
                foreach (var m in r) { if (Team(m.A)?.Region == reg || Team(m.B)?.Region == reg) { local = true; break; } }
            }
            double fill = Clamp(.58 + .3 * prog + (local ? .1 : 0) + (i == 2 ? .05 : 0), .4, 1);
            return new LieuEpreuve
            {
                Lan = true, Ville = ville, VilleNom = NomVille(ville), Capacite = cap, Public = (int)(RoundJs(cap * fill / 100) * 100),
                Ambiance = Clamp(fill * .85 + (prog >= 1 ? .15 : 0), 0, 1),
            };
        }

        /// <summary>Salle du tournoi en cours (pour le match 3D) : ville, public, ambiance du tour joué. En ligne (Lan faux) pour un Open ; null sans tournoi.</summary>
        public LieuEpreuve LieuEnCours()
        {
            if (S.Event == null) return null;
            var info = Wk(Math.Min(S.Week, CAL.Length - 1));
            if (!S.Event.Lan) return new LieuEpreuve { Lan = false };
            return Lieu(info, S.Event.Br, S.Event.Br.Rounds.Count - 1);
        }

        /// <summary>Phrase ajoutée au message de qualification d'une LAN (ville et public attendu).</summary>
        string PhraseLieu(Semaine info)
        {
            var l = Lieu(info, null, 0);
            return l.Lan ? $" Rendez-vous à {l.VilleNom}, dans une salle de {Milliers(l.Capacite)} places." : "";
        }

        /* ---------- calendrier ---------- */
        /// <summary>Calendrier de la saison en cours, semaine par semaine (21 semaines), avec l'état de chaque épreuve.</summary>
        public List<EtapeCalendrier> CalendrierSaison()
        {
            var e = Circuit(); bool nf = FormatCircuit(S.Season); var u = U(); int q = u != null ? Quota(u.Region) : 0;
            var l = new List<EtapeCalendrier>();
            for (int w = 0; w < CAL.Length; w++)
            {
                var info = Wk(w);
                var x = new EtapeCalendrier
                {
                    Semaine = w, Label = info.L, Ev = info.Ev, Cle = CleEpreuve(info), Phase = PhaseDe(w), Split = SplitDe(w), N = info.N, Mercato = info.Merc, NouveauFormat = nf,
                    Actuelle = w == S.Week, EnCours = w == S.Week && S.Event != null,
                    Passee = w < S.Week || (w == S.Week && info.Ev != null && S.Event == null),
                };
                if (info.Ev != null)
                {
                    x.Nom = NomEpreuve(info);
                    x.Lan = !IsOpen(info.Ev); x.Points = PTS[info.Ev][0] > 0;
                    x.NomCle = info.Ev == "open" ? "circuit.ev.open" : info.Ev == "duo" ? "circuit.ev.duo" : info.Ev == "solo" ? "circuit.ev.solo"
                        : info.Ev == "major" ? (nf ? "coeur.ev.major" + info.N : "circuit.ev.major") : "coeur.ev.mondial";
                    x.QualifCle = info.Ev == "open" ? "circuit.qualif.open" : EvFmt(info.Ev) != null ? "circuit.qualif.format" : info.Ev == "major" ? "circuit.qualif.major" : "circuit.qualif.mondial";
                    x.Places = info.Ev == "major" || info.Ev == "worlds" ? q : 0;
                    if (x.Lan) x.Lieu = x.EnCours ? LieuEnCours() : Lieu(info, null, 0);
                    x.Resultat = e.Epreuves.FirstOrDefault(r => r.Cle == x.Cle);
                }
                l.Add(x);
            }
            return l;
        }

        /* ---------- classement du circuit ---------- */
        /// <summary>Classement du circuit d'une région (celle du joueur par défaut) : points du split (qualification au Major)
        /// ou points du circuit (qualification au Mondial), même ordre que les qualifications (points, puis réputation).</summary>
        public List<LigneCircuit> ClassementCircuit(string region = null, bool split = false)
        {
            region = region ?? U()?.Region;
            int q = Quota(region);
            var ts = TriJs.Trier(S.Teams.Valeurs().Where(t => t.Region == region).ToList(), (a, b) =>
            {
                double d = split ? b.Pts.Sp - a.Pts.Sp : b.Pts.Ss - a.Pts.Ss; return d != 0 ? d : b.Rep - a.Rep;
            });
            return ts.Select((t, i) => new LigneCircuit
            {
                Equipe = t.Id, Nom = t.Name, Court = t.Short, Region = t.Region, PtsSplit = t.Pts.Sp, PtsCircuit = t.Pts.Ss, Rang = i + 1, Qualifie = i < q, EstJoueur = t.Id == S.User,
            }).ToList();
        }

        /// <summary>Les 16 équipes qui seraient qualifiées aujourd'hui pour le prochain Major (« major ») ou le Mondial (« worlds »), têtes de série d'abord.</summary>
        public List<LigneCircuit> QualifiesProvisoires(string type)
        {
            var ids = Qualified(type == "major" ? "major" : "worlds");
            return ids.Select((id, i) => { var t = Team(id); return new LigneCircuit { Equipe = id, Nom = t.Name, Court = t.Short, Region = t.Region, PtsSplit = t.Pts.Sp, PtsCircuit = t.Pts.Ss, Rang = i + 1, Qualifie = true, EstJoueur = id == S.User }; }).ToList();
        }

        /* ---------- résultats des épreuves internationales ---------- */
        /// <summary>Fin d'un tournoi (finishEvent) : un Major ou le Mondial entre dans les épreuves de la saison.</summary>
        void CircuitEpreuveFinie(Tournoi ev, Ordre<int> pls)
        {
            if (ev.Type != "major" && ev.Type != "worlds") return;
            var info = Wk(Math.Min(S.Week, CAL.Length - 1));
            var e = Circuit();
            var f = ev.Br.Rounds[ev.Br.Rounds.Count - 1][0];
            string fin = f.W == f.A ? f.B : f.A;
            var l = Lieu(info, ev.Br, ev.Br.R - 1);
            var x = new EpreuveJouee
            {
                Cle = CleEpreuve(info) ?? (ev.Type == "worlds" ? "mondial" : "major"), Nom = ev.Name, Split = SplitDe(S.Week), Ville = l.Ville, Capacite = l.Capacite, Public = l.Public,
                Vainqueur = f.W, VainqueurNom = Team(f.W)?.Name, Finaliste = fin, FinalisteNom = Team(fin)?.Name,
            };
            foreach (var k in pls.Cles) x.Places[k] = pls[k];
            e.Epreuves.RemoveAll(r => r.Cle == x.Cle);
            e.Epreuves.Add(x);
        }

        /* ---------- classement mondial des joueurs ---------- */
        /// <summary>Résultats de chaque club sur la saison, de 0 à 1 : points du circuit pondérés par la force de la région,
        /// plus les Majors et le Mondial (titre, finale, demi-finale).</summary>
        Ordre<double> ResultatsEquipes()
        {
            var e = Circuit(); var o = new Ordre<double>();
            double max = 1;
            foreach (var t in S.Teams.Valeurs()) max = Math.Max(max, t.Pts.Ss * Math.Pow(Reg(t.Region)?.Str ?? 1, 2));
            foreach (var t in S.Teams.Valeurs())
            {
                double v = .7 * t.Pts.Ss * Math.Pow(Reg(t.Region)?.Str ?? 1, 2) / max;
                foreach (var ep in e.Epreuves)
                {
                    int p = ep.Places.Ou(t.Id, 0); if (p == 0) continue;
                    bool m = ep.Cle == "mondial";
                    v += p == 1 ? (m ? .35 : .15) : p == 2 ? (m ? .18 : .07) : p <= 4 ? (m ? .08 : .03) : 0;
                }
                o[t.Id] = Clamp(v, 0, 1);
            }
            return o;
        }

        /// <summary>Classement mondial des joueurs de la saison en cours (tous les joueurs classés, le meilleur en premier).
        /// Note sur 100 : 40 % stats par manche (buts, passes, arrêts, tirs, MVP de manche, pondérées par la force de la région),
        /// 35 % résultats de l'équipe (points du circuit, Majors, Mondial), 25 % niveau du joueur. Il faut au moins CLASSEMENT_GP_MIN manches.</summary>
        public List<JoueurClasse> ClassementJoueurs()
        {
            var res = ResultatsEquipes();
            var cand = S.Players.Valeurs().Where(p => p.Team != null && S.Teams.Contient(p.Team) && p.Ss != null && p.Ss.Gp >= CLASSEMENT_GP_MIN).ToList();
            if (cand.Count == 0) return new List<JoueurClasse>();
            double Prod(Joueur p) => (p.Ss.G + p.Ss.As * .75 + p.Ss.Sv * .6 + p.Ss.Sh * .1 + p.Ss.Mvp * 1.2) / p.Ss.Gp * Math.Pow(Reg(S.Teams[p.Team].Region)?.Str ?? 1, 3);
            double pmax = Math.Max(1e-9, cand.Max(Prod));
            var l = cand.Select(p =>
            {
                var t = S.Teams[p.Team];
                double st = Prod(p) / pmax, rs = res.Ou(t.Id, 0), nv = Clamp(Ovr(p) / 99.0, 0, 1);
                return new JoueurClasse
                {
                    Pid = p.Id, Nom = p.Nom, Equipe = t.Id, NomEquipe = t.Name, Region = t.Region, Role = p.Role, Age = p.Age, Note = Ovr(p),
                    Gp = p.Ss.Gp, G = p.Ss.G, As = p.Ss.As, Sv = p.Ss.Sv, Mvp = p.Ss.Mvp,
                    Stats = RoundJs(st * 1000) / 10, Resultats = RoundJs(rs * 1000) / 10, Niveau = RoundJs(nv * 1000) / 10,
                    Score = RoundJs((.40 * st + .35 * rs + .25 * nv) * 1000) / 10,
                };
            }).ToList();
            l = TriJs.Trier(l, (a, b) => { double d = b.Score - a.Score; if (d != 0) return d; d = b.Note - a.Note; return d != 0 ? d : string.CompareOrdinal(a.Pid, b.Pid); });
            for (int i = 0; i < l.Count; i++) l[i].Rang = i + 1;
            return l;
        }

        /// <summary>Top 10 mondial des joueurs, en direct (classement de la saison en cours).</summary>
        public List<JoueurClasse> Top10Mondial() => ClassementJoueurs().Take(10).ToList();

        /// <summary>Manager (inventé) d'un club de l'ordinateur, tiré une fois puis gardé ; le joueur pour son club.</summary>
        public string ManagerDe(string equipe)
        {
            if (equipe == S.User) return S.Man;
            var e = Circuit();
            if (!e.Managers.Essayer(equipe, out var n))
            {
                int k = 0; foreach (var ch in equipe ?? "") k = k * 31 + ch;
                var h = new Hasard(GraineDerivee(e.Graine, k & 0xFFFFF, e.Managers.Count, 21));
                e.Managers[equipe] = n = NomUnique(h.Pick(FIRST) + " " + h.Pick(LAST), "circuit|" + equipe);
            }
            return n;
        }

        /// <summary>Meilleur manager : le plus grand écart entre le rang mondial attendu (réputation au début de la saison)
        /// et le rang obtenu (résultats), parmi les 16 meilleurs clubs de la saison.</summary>
        ManagerPrime ManagerDeLaSaison(Ordre<double> res)
        {
            var e = Circuit(); var ts = S.Teams.Valeurs();
            var att = TriJs.Trier(ts.ToList(), (a, b) => { double d = e.Rep0.Ou(b.Id, b.Rep) - e.Rep0.Ou(a.Id, a.Rep); return d != 0 ? d : string.CompareOrdinal(a.Id, b.Id); });
            var obt = TriJs.Trier(ts.ToList(), (a, b) => { double d = res.Ou(b.Id, 0) - res.Ou(a.Id, 0); if (d != 0) return d; d = b.Pts.Ss - a.Pts.Ss; return d != 0 ? d : string.CompareOrdinal(a.Id, b.Id); });
            Equipe best = null; int bestGain = int.MinValue, bestObt = 0, bestAtt = 0;
            for (int i = 0; i < Math.Min(16, obt.Count); i++)
            {
                var t = obt[i]; int a = att.IndexOf(t) + 1, gain = a - (i + 1);
                if (gain > bestGain) { best = t; bestGain = gain; bestObt = i + 1; bestAtt = a; }
            }
            if (best == null) return null;
            return new ManagerPrime { Nom = ManagerDe(best.Id), Equipe = best.Id, NomEquipe = best.Name, EstJoueur = best.Id == S.User, Attendu = bestAtt, Obtenu = bestObt };
        }

        /// <summary>Trophées de la saison en cours, calculés maintenant (provisoires en cours de saison, définitifs à la fin).</summary>
        public TropheesSaison TropheesSaisonEnCours()
        {
            var e = Circuit(); var cl = ClassementJoueurs(); var res = ResultatsEquipes();
            var t = new TropheesSaison { Saison = S.Season, Annee = S.Year };
            t.Epreuves.AddRange(e.Epreuves);
            var m = e.Epreuves.FirstOrDefault(x => x.Cle == "mondial");
            if (m != null) { t.Champion = m.Vainqueur; t.ChampionNom = m.VainqueurNom; }
            t.Top10 = cl.Take(10).ToList();
            t.Mvp = cl.FirstOrDefault();
            t.Revelation = cl.FirstOrDefault(j => j.Age <= REVELATION_AGE && j != t.Mvp);
            var eqs = new HashSet<string>();
            foreach (var j in cl) { if (t.EquipeType.Count >= 3) break; if (eqs.Add(j.Equipe)) t.EquipeType.Add(j); }
            t.Manager = ManagerDeLaSaison(res);
            return t;
        }

        /// <summary>Palmarès du circuit, la saison la plus récente en premier.</summary>
        public IReadOnlyList<TropheesSaison> Palmares() => Circuit().Palmares;

        /// <summary>Trophées de la saison qui vient de finir (pour la cérémonie de fin de saison), sinon null.</summary>
        public TropheesSaison DerniersTrophees() => Circuit().Palmares.FirstOrDefault(p => p.Saison == S.Season - 1);

        /// <summary>Début de newSeason : remise des trophées de la saison qui finit, palmarès, messages et effets sur le club du joueur.</summary>
        void CircuitFinSaison()
        {
            var e = Circuit();
            if (!FormatCircuit(S.Season)) return;
            var t = TropheesSaisonEnCours();
            e.Palmares.RemoveAll(p => p.Saison == t.Saison);
            e.Palmares.Insert(0, t);

            var u = U(); var phr = new List<string>();
            if (t.ChampionNom != null) phr.Add($"Champion du monde : {t.ChampionNom}.");
            if (t.Mvp != null) phr.Add($"MVP de la saison : {t.Mvp.Nom} ({t.Mvp.NomEquipe}).");
            if (t.Revelation != null) phr.Add($"Révélation de l’année : {t.Revelation.Nom} ({t.Revelation.NomEquipe}, {t.Revelation.Age} ans).");
            if (t.Manager != null) phr.Add($"Meilleur manager : {t.Manager.Nom} ({t.Manager.NomEquipe}).");
            if (t.EquipeType.Count == 3) phr.Add($"Équipe-type : {t.EquipeType[0].Nom}, {t.EquipeType[1].Nom} et {t.EquipeType[2].Nom}.");
            var mien = t.Top10.FirstOrDefault(j => j.Equipe == S.User);
            if (mien != null) phr.Add($"Votre meilleur joueur au classement mondial : {mien.Nom}, {mien.Rang}e.");

            // effets sur le club du joueur
            var primes = new Dictionary<string, double>();
            void Prime(JoueurClasse j, double m) { if (j != null && j.Equipe == S.User && S.Players.Contient(j.Pid)) primes[j.Pid] = Math.Max(primes.TryGetValue(j.Pid, out var v) ? v : 0, m); }
            Prime(t.Mvp, MOR_MVP); Prime(t.Revelation, MOR_REV); foreach (var j in t.EquipeType) Prime(j, MOR_TYPE);
            foreach (var kv in primes) { var p = Pl(kv.Key); p.Mor = Clamp(p.Mor + kv.Value, 5, 100); phr.Add($"{p.Nom} est récompensé : son moral s’envole."); }
            if (t.Manager != null && t.Manager.EstJoueur && S.Board != null)
            {
                S.Board.Conf = Clamp(S.Board.Conf + CONF_MANAGER, 0, 100);
                phr.Add($"Le propriétaire salue votre titre de meilleur manager : confiance +{NombreJs(CONF_MANAGER)}.");
            }
            if (u != null && phr.Count > 0) NewsAdd($"Trophées de la saison {S.Season}", string.Join(" ", phr));
        }
    }
}
