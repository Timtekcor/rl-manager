using System;
using System.Collections.Generic;
using System.Linq;
using Kickdrive.Coeur.Commun;
using Kickdrive.Coeur.Moteur;
using static Kickdrive.Coeur.Commun.Outils;

namespace Kickdrive.Coeur.Carriere
{
    /* =====================================================================================================================
       P22 · Défis et scénarios (#428). Règles chiffrées : docs/GDD.md § 22.
       - 8 scénarios écrits : une situation de départ (région, rang du club, budget, confiance, effectif retouché, durée),
         un récit d'intro, 3 paliers de médaille (bronze, argent, or) et des conditions de défaite (licenciement, faillite…).
       - Graine partageable : un code « KD-XXXX-XXXX » (8 caractères, alphabet sans 0/1/I/O) qui porte le scénario, le modificateur,
         la graine du monde et une clé de contrôle. Le même code recrée exactement le même monde et la même situation.
       - Défi de la semaine : calculé hors ligne depuis la semaine ISO de la date (UTC) → graine + scénario + modificateur.
       - Les retouches du scénario utilisent un hasard dérivé de la graine (jamais H) : le monde lui-même est celui de NewWorld.
       ===================================================================================================================== */

    /// <summary>Un palier de médaille : une mesure et son seuil (« rang » : plus petit = mieux, les autres : plus grand = mieux).</summary>
    public sealed class Palier
    {
        public string Mesure; public double Seuil;
        public Palier(string m, double s) { Mesure = m; Seuil = s; }
    }

    /// <summary>Un scénario écrit. Les textes sont dans les fichiers de langue : « coeur.df.{Id} » (titre), « coeur.df.{Id}.intro » (récit).</summary>
    public sealed class DefScenario
    {
        public string Id, Region;
        /// <summary>Difficulté de 1 à 5.</summary>
        public int Difficulte;
        /// <summary>Rang du club dans sa région, par réputation (0 = le plus réputé).</summary>
        public int RangClub;
        /// <summary>Budget de départ imposé (null = celui du club).</summary>
        public double? Budget;
        /// <summary>Confiance du propriétaire au départ.</summary>
        public double Conf = 60;
        /// <summary>Durée en semaines (20 = une saison, 41 = deux saisons).</summary>
        public int Duree = 20;
        /// <summary>Bronze, argent, or.</summary>
        public Palier[] Medailles;
        /// <summary>Mesure du score (départage deux médailles égales dans les records).</summary>
        public string Score = "pts";
        /// <summary>Défaite : budget sous ce seuil, confiance sous ce seuil, moins de N joueurs de 21 ans ou moins dans l'effectif.</summary>
        public double? BudgetMin, ConfMin;
        public int JeunesMin;
        /// <summary>Retouche de l'effectif : null, « jeunes » (pépites), « crise » (vestiaire en feu), « usure » (cadres fatigués).</summary>
        public string Effectif;
    }

    /// <summary>Code de défi décodé.</summary>
    public sealed class CodeDefi
    {
        public int Scenario, Mod;
        public long Graine;
        public string Texte;
    }

    /// <summary>Défi de la semaine : clé (« 2026-S50 »), année et semaine ISO, code.</summary>
    public sealed class DefiSemaine
    {
        public string Cle; public int Annee, Semaine; public CodeDefi Code;
    }

    /// <summary>État du scénario de la partie (S.Scen, clé « scen » de la sauvegarde) ; null dans une carrière ordinaire.</summary>
    public sealed class EtatScenario
    {
        public string Id, Code, Club;
        /// <summary>Modificateur (0 = aucun) ; clé du défi de la semaine (null sinon).</summary>
        public int Mod;
        public string Hebdo;
        /// <summary>Semaine absolue (saison × 21 + semaine) du départ et de la fin.</summary>
        public int Debut, Fin, S0;
        /// <summary>« encours », « victoire » ou « defaite ».</summary>
        public string Etat = "encours";
        /// <summary>Raison de la défaite : licencie, club, faillite, confiance, jeunes, objectif.</summary>
        public string Raison;
        public int Medaille;
        public double Score;
        /// <summary>L'écran de résultat a été vu.</summary>
        public bool Vu;
        /// <summary>Meilleure valeur vue des mesures cumulées (qualifications, titres) : une saison qui se termine ne les efface pas.</summary>
        public Ordre<double> Cumul = new Ordre<double>();

        public bool EnCours => Etat == "encours";

        static bool Present(JsonObjet o, string k) => o != null && o.A(k) && !o.Get(k).EstNul;
        static string Txt(JsonObjet o, string k) => Present(o, k) && o.Get(k) is JsonTexte t ? t.V : null;
        static double Nb(JsonObjet o, string k, double d = 0) => Present(o, k) && o.Get(k) is JsonNombre n ? n.V : d;

        public static JsonObjet EnJson(EtatScenario e)
        {
            var o = new JsonObjet();
            o["id"] = JsonNoeud.De(e.Id); o["code"] = JsonNoeud.De(e.Code); o["club"] = JsonNoeud.De(e.Club); o["mod"] = JsonNoeud.De(e.Mod);
            if (e.Hebdo != null) o["hebdo"] = JsonNoeud.De(e.Hebdo);
            o["deb"] = JsonNoeud.De(e.Debut); o["fin"] = JsonNoeud.De(e.Fin); o["s0"] = JsonNoeud.De(e.S0);
            o["etat"] = JsonNoeud.De(e.Etat); if (e.Raison != null) o["raison"] = JsonNoeud.De(e.Raison);
            o["med"] = JsonNoeud.De(e.Medaille); o["score"] = JsonNoeud.De(e.Score); o["vu"] = JsonNoeud.De(e.Vu);
            var c = new JsonObjet(); foreach (var k in e.Cumul.Cles) c[k] = JsonNoeud.De(e.Cumul[k]); o["cumul"] = c;
            return o;
        }

        public static EtatScenario DepuisJson(JsonObjet o)
        {
            var e = new EtatScenario
            {
                Id = Txt(o, "id"), Code = Txt(o, "code"), Club = Txt(o, "club"), Mod = (int)Nb(o, "mod"), Hebdo = Txt(o, "hebdo"),
                Debut = (int)Nb(o, "deb"), Fin = (int)Nb(o, "fin"), S0 = (int)Nb(o, "s0", 1), Etat = Txt(o, "etat") ?? "encours", Raison = Txt(o, "raison"),
                Medaille = (int)Nb(o, "med"), Score = Nb(o, "score"), Vu = Present(o, "vu") && o.Get("vu") is JsonBool b && b.V,
            };
            if (Present(o, "cumul") && o.Get("cumul") is JsonObjet c) foreach (var k in c.Cles) e.Cumul[k] = Nb(c, k);
            return e;
        }
    }

    /// <summary>Ligne de suivi d'un palier ou d'une contrainte (Bureau, fiche, résultat).</summary>
    public sealed class SuiviPalier
    {
        public int Niveau; public Palier P; public double Valeur; public bool Ok;
    }

    /// <summary>Un meilleur score local (fichier defis.json, jamais envoyé en ligne).</summary>
    public sealed class RecordDefi
    {
        public int Medaille; public double Score; public string Code;
    }

    /// <summary>Meilleurs scores locaux des défis : un par scénario (clé = id) et un par défi de la semaine (clé = « semaine:2026-S50 »).</summary>
    public sealed class RecordsDefis
    {
        public Ordre<RecordDefi> Par = new Ordre<RecordDefi>();

        public RecordDefi De(string cle) => Par.Ou(cle);

        /// <summary>Propose un résultat ; vrai s'il bat le record (médaille plus haute, ou même médaille et meilleur score). Un défi
        /// perdu (aucune médaille) n'est jamais un record, même le premier essai (5e vérification : « Nouveau record » sur une défaite).</summary>
        public bool Proposer(string cle, int medaille, double score, bool moinsMieux, string code)
        {
            if (medaille <= 0) return false;
            var r = Par.Ou(cle);
            bool mieux = r == null || medaille > r.Medaille || (medaille == r.Medaille && (moinsMieux ? score < r.Score : score > r.Score));
            if (mieux) Par[cle] = new RecordDefi { Medaille = medaille, Score = score, Code = code };
            return mieux;
        }

        public string Ecrire()
        {
            var o = new JsonObjet(); o["v"] = JsonNoeud.De(1);
            var p = new JsonObjet();
            foreach (var k in Par.Cles) { var r = Par[k]; var j = new JsonObjet(); j["m"] = JsonNoeud.De(r.Medaille); j["s"] = JsonNoeud.De(r.Score); j["c"] = JsonNoeud.De(r.Code); p[k] = j; }
            o["records"] = p;
            return o.Ecrire();
        }

        /// <summary>Lit le fichier ; un texte illisible donne des records vides (jamais d'exception).</summary>
        public static RecordsDefis Lire(string texte)
        {
            var R = new RecordsDefis();
            try
            {
                if (string.IsNullOrEmpty(texte) || !(JsonNoeud.Lire(texte) is JsonObjet o) || !(o.Get("records") is JsonObjet p)) return R;
                foreach (var k in p.Cles)
                    if (p.Get(k) is JsonObjet j)
                        R.Par[k] = new RecordDefi
                        {
                            Medaille = j.Get("m") is JsonNombre m ? (int)m.V : 0, Score = j.Get("s") is JsonNombre s ? s.V : 0, Code = j.Get("c") is JsonTexte c ? c.V : null,
                        };
            }
            catch (Exception) { }
            return R;
        }
    }

    public sealed partial class Carriere
    {
        /* ---------- les 8 scénarios (GDD § 22) ---------- */
        public static readonly DefScenario[] SCENARIOS =
        {
            // 1. Premier contrat : un club du milieu de tableau européen, rien d'imposé
            new DefScenario { Id = "premier", Region = "EU", RangClub = 8, Difficulte = 1, Conf = 60,
                Medailles = new[] { new Palier("rang", 10), new Palier("rang", 6), new Palier("rang", 3) } },
            // 2. La remontée : un des derniers d'Europe, propriétaire à bout de patience
            new DefScenario { Id = "remontee", Region = "EU", RangClub = 14, Difficulte = 2, Conf = 38,
                Medailles = new[] { new Palier("rang", 12), new Palier("rang", 8), new Palier("major", 1) } },
            // 3. Caisses vides : Amérique du Nord, 15 000 € en caisse, faillite sous −20 000 €
            new DefScenario { Id = "caisses", Region = "NA", RangClub = 7, Difficulte = 3, Conf = 55, Budget = 15000, BudgetMin = -20000, Score = "budget",
                Medailles = new[] { new Palier("budget", 40000), new Palier("budget", 70000), new Palier("budget", 110000) } },
            // 4. L'académie d'abord : Amérique du Sud, un trio de 17 à 19 ans, au moins 2 jeunes de 21 ans ou moins à garder
            new DefScenario { Id = "pepites", Region = "SAM", RangClub = 5, Difficulte = 3, Conf = 60, JeunesMin = 2, Effectif = "jeunes",
                Medailles = new[] { new Palier("rang", 7), new Palier("rang", 4), new Palier("rang", 2) } },
            // 5. Sprint vers le Major : 9 semaines, jusqu'au Major 1
            new DefScenario { Id = "sprint", Region = "EU", RangClub = 5, Difficulte = 3, Conf = 55, Duree = 9,
                Medailles = new[] { new Palier("major", 1), new Palier("majorTop4", 1), new Palier("majorGagne", 1) } },
            // 6. Vestiaire en feu : le meilleur club d'Océanie, moral au plus bas, confiance du propriétaire fragile (renvoi sous 15 %)
            new DefScenario { Id = "vestiaire", Region = "OCE", RangClub = 0, Difficulte = 4, Conf = 45, ConfMin = 15, Effectif = "crise",
                Medailles = new[] { new Palier("rang", 2), new Palier("mondial", 1), new Palier("majorTop4", 1) } },
            // 7. Le grand favori : le club le plus réputé d'Europe, tout le monde attend un titre majeur
            new DefScenario { Id = "favori", Region = "EU", RangClub = 0, Difficulte = 4, Conf = 50, Score = "titres", Effectif = "usure",
                Medailles = new[] { new Palier("openGagne", 1), new Palier("majorGagne", 1), new Palier("mondialGagne", 1) } },
            // 8. Dynastie express : un club modeste du MENA, deux saisons pour gagner, aller en Major puis au Mondial
            new DefScenario { Id = "dynastie", Region = "MENA", RangClub = 3, Difficulte = 5, Conf = 60, Duree = 41, Score = "titres",
                Medailles = new[] { new Palier("titres", 1), new Palier("major", 1), new Palier("mondial", 1) } },
        };

        /// <summary>Modificateurs du défi de la semaine (indice 1 à 7 ; 0 = aucun). Textes : « coeur.df.mod.{clé} ».</summary>
        public static readonly string[] MODIFICATEURS = { "aucun", "budget", "president", "fatigue", "moral", "chimie", "staff", "sponsor" };

        public static DefScenario Scenario(string id) => SCENARIOS.FirstOrDefault(s => s.Id == id);
        public static int IndexScenario(string id) => Array.FindIndex(SCENARIOS, s => s.Id == id);

        /// <summary>Mesures cumulées (gardées d'une saison à l'autre) et mesure où plus petit = mieux.</summary>
        public static readonly string[] MESURES_CUMUL = { "major", "majorTop4", "majorGagne", "mondial", "mondialGagne", "openGagne" };
        public static bool MoinsMieux(string m) => m == "rang";

        /* ---------- code de défi ---------- */
        public const string ALPHABET = "23456789ABCDEFGHJKLMNPQRSTUVWXYZ";
        const int BITS_GRAINE = 28;
        public const long GRAINE_MAX = 1L << BITS_GRAINE;

        static int Controle(long v)
        {
            uint x = Personnalites.Empreinte("kd|" + v.ToString(System.Globalization.CultureInfo.InvariantCulture));
            return (int)(x % 32);
        }

        /// <summary>Code « KD-XXXX-XXXX » d'un scénario (0 à 7), d'un modificateur (0 à 7) et d'une graine (1 à 2^28).</summary>
        public static string EncoderCode(int scenario, int mod, long graine)
        {
            if (scenario < 0 || scenario >= 16 || mod < 0 || mod >= 8 || graine < 1 || graine > GRAINE_MAX) throw new ArgumentOutOfRangeException();
            long v = ((long)(scenario * 8 + mod) << BITS_GRAINE) | (graine - 1);
            long tout = (v << 5) | (long)Controle(v);
            var c = new char[8];
            for (int i = 7; i >= 0; i--) { c[i] = ALPHABET[(int)(tout & 31)]; tout >>= 5; }
            return "KD-" + new string(c, 0, 4) + "-" + new string(c, 4, 4);
        }

        /// <summary>
        /// Lit un code (majuscules ou minuscules, tirets et espaces libres, préfixe « KD » facultatif). Null si le code n'est pas valide ;
        /// <paramref name="erreur"/> dit pourquoi : « format » (longueur, caractère inconnu), « controle » (faute de frappe), « scenario ».
        /// </summary>
        public static CodeDefi LireCode(string texte, out string erreur)
        {
            erreur = "format";
            if (string.IsNullOrWhiteSpace(texte)) return null;
            var s = new string(texte.ToUpperInvariant().Where(ch => !char.IsWhiteSpace(ch) && ch != '-' && ch != '_').ToArray());
            if (s.StartsWith("KD", StringComparison.Ordinal) && s.Length == 10) s = s.Substring(2);
            if (s.Length != 8) return null;
            long tout = 0;
            foreach (char ch in s) { int k = ALPHABET.IndexOf(ch); if (k < 0) return null; tout = (tout << 5) | (long)k; }
            long v = tout >> 5;
            if ((int)(tout & 31) != Controle(v)) { erreur = "controle"; return null; }
            int sm = (int)(v >> BITS_GRAINE), sc = sm / 8, mod = sm % 8;
            if (sc >= SCENARIOS.Length) { erreur = "scenario"; return null; }
            erreur = null;
            long g = (v & (GRAINE_MAX - 1)) + 1;
            return new CodeDefi { Scenario = sc, Mod = mod, Graine = g, Texte = EncoderCode(sc, mod, g) };
        }

        /// <summary>Un code neuf pour un scénario (graine tirée d'un nombre quelconque, l'heure par exemple), sans modificateur.</summary>
        public static string CodeNeuf(int scenario, long alea)
        {
            uint x = Personnalites.Empreinte("kd|neuf|" + alea.ToString(System.Globalization.CultureInfo.InvariantCulture));
            return EncoderCode(scenario, 0, x % GRAINE_MAX + 1);
        }

        /* ---------- défi de la semaine ---------- */
        /// <summary>Semaine ISO 8601 (semaine du jeudi ; lundi premier jour).</summary>
        public static (int annee, int semaine) SemaineIso(DateTime d)
        {
            d = d.Date; int jour = ((int)d.DayOfWeek + 6) % 7;
            var jeudi = d.AddDays(3 - jour);
            return (jeudi.Year, (jeudi.DayOfYear - 1) / 7 + 1);
        }

        /// <summary>Le défi de la semaine de la date donnée (prendre la date UTC) : même code pour tous, sans réseau.</summary>
        public static DefiSemaine DefiDeLaSemaine(DateTime date)
        {
            var (a, w) = SemaineIso(date);
            string cle = a.ToString(System.Globalization.CultureInfo.InvariantCulture) + "-S" + w.ToString("00", System.Globalization.CultureInfo.InvariantCulture);
            uint h1 = Personnalites.Empreinte("kickdrive|defi|" + cle), h2 = Personnalites.Empreinte("kickdrive|graine|" + cle);
            int sc = (int)(h1 % (uint)SCENARIOS.Length), mod = 1 + (int)(h1 / 8 % (uint)(MODIFICATEURS.Length - 1));
            var code = LireCode(EncoderCode(sc, mod, h2 % GRAINE_MAX + 1), out _);
            return new DefiSemaine { Cle = cle, Annee = a, Semaine = w, Code = code };
        }

        /* ---------- démarrer ---------- */
        /// <summary>
        /// Recrée le monde et la situation d'un code : nouvelle carrière (hasard du jeu = graine du code), club choisi par le scénario,
        /// retouches et modificateur tirés d'un hasard dérivé. Deux appels avec le même code donnent exactement la même partie.
        /// </summary>
        public static Carriere DemarrerScenario(CodeDefi code, string manager, string hebdo = null)
        {
            var def = SCENARIOS[code.Scenario];
            var c = new Carriere(code.Graine);
            c.NewWorld();
            var ts = TriJs.Trier(c.S.Teams.Valeurs().Where(t => t.Region == def.Region).ToList(), (a, b) => b.Rep - a.Rep);
            var club = ts[Math.Max(0, Math.Min(ts.Count - 1, def.RangClub))];
            c.StartCareer(club.Id, new OptionsCarriere { Man = manager, Conf = def.Conf });
            c.PreparerScenario(def, code, hebdo);
            return c;
        }

        Hasard AleaScen(params object[] sels)
        {
            uint x = Personnalites.Empreinte((S.Scen?.Code ?? "") + "|scen|" + string.Join("|", sels));
            var h = new Hasard(x % 2147483646 + 1); h.Rnd();
            return h;
        }

        void PreparerScenario(DefScenario def, CodeDefi code, string hebdo)
        {
            var u = U();
            S.Scen = new EtatScenario { Id = def.Id, Code = code.Texte, Club = u.Id, Mod = code.Mod, Hebdo = hebdo, S0 = S.Season };
            S.Scen.Debut = SemAbsScen(); S.Scen.Fin = S.Scen.Debut + def.Duree;
            S.Board.Conf = Clamp(def.Conf, 5, 95); S.Board.C0 = S.Board.Conf;
            if (def.Budget.HasValue) S.Budget = def.Budget.Value;
            var h = AleaScen("effectif");
            var joueurs = u.Roster.Select(Pl).Where(p => p != null).ToList();
            if (def.Effectif == "jeunes")
                foreach (var p in joueurs)
                {
                    p.Age = h.Ri(17, 19); p.Pot = Clamp(p.Pot + 1.5 + h.Rnd() * 1.5, 6, 19.6);
                    for (int k = 0; k < p.A.Length; k++) if (k != Attr.Pro) p.A[k] = Clamp(p.A[k] * .94, 1, 20);
                }
            else if (def.Effectif == "crise")
            {
                foreach (var p in joueurs) { p.Mor = h.Ri(24, 38); p.Fat = Clamp(p.Fat + 15, 0, 100); }
                foreach (var a in joueurs) foreach (var b in joueurs) if (a != b) a.Chem[b.Id] = Clamp((a.Chem.TryGetValue(b.Id, out var v) ? v : 40) - 25, 0, 100);
            }
            else if (def.Effectif == "usure")
                foreach (var p in joueurs) { p.Fat = Clamp(p.Fat + 20 + h.Ri(0, 10), 0, 100); p.Age = Math.Max(p.Age, h.Ri(25, 28)); }
            switch (MODIFICATEURS[Math.Max(0, Math.Min(MODIFICATEURS.Length - 1, code.Mod))])
            {
                case "budget": S.Budget = RoundJs((S.Budget ?? 0) * .6); break;
                case "president": S.Board.Conf = Clamp(S.Board.Conf - 15, 20, 95); S.Board.C0 = S.Board.Conf; break;
                case "fatigue": foreach (var p in joueurs) p.Fat = Clamp(p.Fat + 25, 0, 100); break;
                case "moral": foreach (var p in joueurs) p.Mor = Clamp(p.Mor - 20, 5, 100); break;
                case "chimie": foreach (var a in joueurs) foreach (var b in joueurs) if (a != b) a.Chem[b.Id] = Clamp((a.Chem.TryGetValue(b.Id, out var v) ? v : 40) - 20, 0, 100); break;
                case "staff": { var co = StaffOf("coach"); if (co != null) co.Team = null; u.Staff.Coach = null; break; }
                case "sponsor": S.Budget = RoundJs((S.Budget ?? 0) * 1.3); break;
            }
            if (S.Fin.Hist.Count > 0) S.Fin.Hist[S.Fin.Hist.Count - 1].B = RoundJs(S.Budget ?? 0);
            string titre = Langue.TxFr("coeur.df." + def.Id);
            NewsAdd(Langue.TxFr("coeur.df.debut.t", ("s", titre)), Langue.TxFr("coeur.df." + def.Id + ".intro", ("c", u.Name)));
            Sauver();
        }

        int SemAbsScen() => S.Season * 21 + S.Week;

        /* ---------- mesures et suivi ---------- */
        /// <summary>Rang du club dans sa région au classement de la saison (points, puis réputation).</summary>
        public int RangRegional()
        {
            var u = U(); if (u == null) return 99;
            var rows = TriJs.Trier(S.Teams.Valeurs().Where(t => t.Region == u.Region).ToList(), (a, b) => { double d = b.Pts.Ss - a.Pts.Ss; return d != 0 ? d : b.Rep - a.Rep; });
            return rows.IndexOf(u) + 1;
        }

        /// <summary>Valeur actuelle d'une mesure (sans le cumul).</summary>
        public double MesureBrute(string m)
        {
            var u = U(); var sb = S.Sb ?? new SaisonBilan(); var sc = S.Scen;
            switch (m)
            {
                case "rang": return RangRegional();
                case "pts": return u?.Pts.Ss ?? 0;
                case "budget": return RoundJs(S.Budget ?? 0);
                case "titres": return S.Hist.Count(r => r.Place == 1 && r.S >= (sc?.S0 ?? 1));
                case "jeunes": return u == null ? 0 : u.Roster.Count(id => Pl(id) is Joueur p && p.Age <= 21);
                case "conf": return RoundJs(S.Board?.Conf ?? 0);
                case "major": return sb.Maj ? 1 : 0;
                case "majorTop4": return (sb.MajP ?? 99) <= 4 ? 1 : 0;
                case "majorGagne": return sb.Mwin ? 1 : 0;
                case "mondial": return sb.Wq ? 1 : 0;
                case "mondialGagne": return sb.Wwin ? 1 : 0;
                case "openGagne": return sb.Open == 1 ? 1 : 0;
                default: return 0;
            }
        }

        /// <summary>Valeur d'une mesure pour le scénario : les mesures cumulées gardent le meilleur de toute la durée.</summary>
        public double Mesure(string m)
        {
            double v = MesureBrute(m);
            if (S.Scen != null && Array.IndexOf(MESURES_CUMUL, m) >= 0) v = Math.Max(v, S.Scen.Cumul.Ou(m, 0));
            return v;
        }

        public static bool Atteint(Palier p, double v) => MoinsMieux(p.Mesure) ? v <= p.Seuil : v >= p.Seuil;

        /// <summary>Les 3 paliers du scénario en cours, avec la valeur actuelle.</summary>
        public List<SuiviPalier> SuiviScenario()
        {
            var l = new List<SuiviPalier>(); var def = S.Scen != null ? Scenario(S.Scen.Id) : null;
            if (def == null) return l;
            for (int i = 0; i < def.Medailles.Length; i++) { var p = def.Medailles[i]; double v = Mesure(p.Mesure); l.Add(new SuiviPalier { Niveau = i + 1, P = p, Valeur = v, Ok = Atteint(p, v) }); }
            return l;
        }

        /// <summary>Médaille actuelle (0 à 3) : les paliers comptent dans l'ordre (pas d'argent sans le bronze).</summary>
        public int MedailleActuelle() { int m = 0; foreach (var s in SuiviScenario()) { if (!s.Ok) break; m = s.Niveau; } return m; }

        /// <summary>Semaines restantes du scénario (0 s'il est fini).</summary>
        public int SemainesRestantes() => S.Scen == null || !S.Scen.EnCours ? 0 : Math.Max(0, S.Scen.Fin - SemAbsScen());

        /// <summary>Contraintes du scénario et leur état : (clé, seuil, valeur, respectée).</summary>
        public List<(string cle, double seuil, double valeur, bool ok)> ContraintesScenario()
        {
            var l = new List<(string, double, double, bool)>(); var def = S.Scen != null ? Scenario(S.Scen.Id) : null;
            if (def == null) return l;
            if (def.BudgetMin.HasValue) l.Add(("faillite", def.BudgetMin.Value, RoundJs(S.Budget ?? 0), (S.Budget ?? 0) >= def.BudgetMin.Value));
            if (def.ConfMin.HasValue) l.Add(("confiance", def.ConfMin.Value, RoundJs(S.Board.Conf), S.Board.Conf >= def.ConfMin.Value));
            if (def.JeunesMin > 0) { double j = MesureBrute("jeunes"); l.Add(("jeunes", def.JeunesMin, j, j >= def.JeunesMin)); }
            return l;
        }

        /// <summary>Chaque semaine (fin d'Advance) : cumul des mesures, défaite immédiate, ou fin du scénario à sa dernière semaine.</summary>
        public void ScenarioSemaine()
        {
            var sc = S.Scen; if (sc == null || !sc.EnCours) return;
            var def = Scenario(sc.Id); if (def == null) return;
            foreach (var m in MESURES_CUMUL) { double v = MesureBrute(m); if (v > sc.Cumul.Ou(m, 0)) sc.Cumul[m] = v; }
            string raison = S.Fired || S.Chomage != null ? "licencie" : S.User != sc.Club ? "club" : null;
            if (raison == null) foreach (var (cle, _, _, ok) in ContraintesScenario()) if (!ok) { raison = cle; break; }
            if (raison != null) { FinirScenario(def, raison); return; }
            if (SemAbsScen() >= sc.Fin) FinirScenario(def, null);
        }

        void FinirScenario(DefScenario def, string raison)
        {
            var sc = S.Scen;
            sc.Medaille = raison == null ? MedailleActuelle() : 0;
            sc.Score = Mesure(def.Score);
            if (raison == null && sc.Medaille == 0) raison = "objectif";
            sc.Etat = raison == null ? "victoire" : "defaite"; sc.Raison = raison;
            string titre = Langue.TxFr("coeur.df." + def.Id);
            if (raison == null) NewsAdd(Langue.TxFr("coeur.df.fin.t", ("s", titre)), Langue.TxFr("coeur.df.fin.med" + sc.Medaille));
            else NewsAdd(Langue.TxFr("coeur.df.perdu.t", ("s", titre)), Langue.TxFr("coeur.df.perdu." + raison));
        }

        /// <summary>Le joueur abandonne le scénario (défaite, la carrière continue librement).</summary>
        public void AbandonnerScenario()
        {
            var sc = S.Scen; if (sc == null || !sc.EnCours) return;
            var def = Scenario(sc.Id); if (def != null) FinirScenario(def, "abandon");
        }
    }
}
