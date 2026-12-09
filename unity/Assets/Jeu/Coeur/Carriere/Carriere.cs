using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Kickdrive.Coeur.Commun;
using Kickdrive.Coeur.Moteur;
using static Kickdrive.Coeur.Commun.Outils;

namespace Kickdrive.Coeur.Carriere
{
    /// <summary>Une région (REG).</summary>
    public sealed class Region
    {
        public string Cle, Nom;
        public double Str;
        public int Teams;
        public string[] Nat;
    }

    /// <summary>Une semaine du calendrier (wk).</summary>
    public sealed class Semaine
    {
        public string L, Ev;
        public int N;
        public bool Merc;
    }

    /// <summary>
    /// La carrière, portage de js/carriere/ : l'état S (Partie), le hasard du jeu et le moteur de match branché dessus.
    /// Aucune règle ne change pendant le portage (docs/MIGRATION-UNITY.md) : la référence est unity/Tests/Reference/carriere-*.json.
    /// Les fonctions gardent le nom de la version navigateur dans leur résumé pour s'y retrouver.
    /// </summary>
    public sealed partial class Carriere
    {
        public Partie S;
        public readonly Hasard H;
        public readonly MoteurMatch M;

        public Carriere(long graine)
        {
            H = new Hasard(graine);
            M = new MoteurMatch(H)
            {
                Pl = id => S.Players[id],
                EstImport = IsImport,
                ImportsMax = IMPORTS_MAX,
                BonusVehicule = VehBonus,
                JoueurHumain = t => S != null && S.User != null && t.Id == S.User ? new Direction { Coach = SkillOf("coach"), Picks = S.Picks ?? new Dictionary<int, List<string>>() } : null,
                ApresSerie = ApresSerie,
                ApresManche = (g, ctx) => LegendesManche(g, ctx), // P21/P22 : stats de la scène internationale pour les records
            };
            EcouteursMercato.Add(new PresseMercato(this)); // P12 ↔ P13 : la presse publie rumeurs et transferts du mercato
            EcouteursMercato.Add(new LegendesMercato(this)); // P21 : records de transfert
        }

        /* ---------- données (js/carriere/donnees.js) ---------- */
        public static readonly string[] TRAITS = { "Démo dès le kickoff", "Joue tout en l’air", "Leader vocal", "Tireur de loin", "Gardien né", "Voleur de boost", "Joueur de grands matchs", "Sujet au tilt", "Bourreau de travail", "Créatif imprévisible" };
        public static readonly Region[] REG =
        {
            new Region { Cle = "EU", Nom = "Europe", Str = 1, Teams = 16, Nat = new[] { "FR", "DE", "ES", "GB", "NL", "DK", "IT", "PL", "SE", "BE", "PT", "NO" } },
            new Region { Cle = "NA", Nom = "Amérique du Nord", Str = .97, Teams = 16, Nat = new[] { "US", "US", "US", "CA" } },
            new Region { Cle = "SAM", Nom = "Amérique du Sud", Str = .9, Teams = 12, Nat = new[] { "BR", "BR", "AR", "CL" } },
            new Region { Cle = "MENA", Nom = "MENA", Str = .89, Teams = 8, Nat = new[] { "SA", "MA", "AE", "EG", "KW" } },
            new Region { Cle = "OCE", Nom = "Océanie", Str = .82, Teams = 8, Nat = new[] { "AU", "AU", "NZ" } },
            new Region { Cle = "APAC", Nom = "Asie-Pacifique", Str = .78, Teams = 8, Nat = new[] { "JP", "KR", "SG", "TH" } },
            new Region { Cle = "SSA", Nom = "Afrique subsaharienne", Str = .72, Teams = 8, Nat = new[] { "ZA", "ZA", "NG", "KE" } },
        };
        public static Region Reg(string cle) => REG.FirstOrDefault(r => r.Cle == cle);
        public static readonly (string r, int q)[] QUOTA = { ("EU", 5), ("NA", 4), ("SAM", 2), ("MENA", 2), ("OCE", 1), ("APAC", 1), ("SSA", 1) };
        public static int Quota(string r) { foreach (var x in QUOTA) if (x.r == r) return x.q; return 0; }
        public static readonly string[] CAL = { "Intersaison", "Intersaison", "Open 1", "Entraînement", "Open 2", "Entraînement", "Open 3", "Open 2c2", "Major 1", "Mercato", "Open 4", "Entraînement", "Open 5", "Open 1c1", "Open 6", "Entraînement", "Major 2", "Été", "Été", "Mondial", "Fin de saison" };
        /// <summary>EVFMT : formats des Opens en duo et en solo.</summary>
        public static int? EvFmt(string type) => type == "duo" ? 2 : type == "solo" ? 1 : (int?)null;
        public static bool IsOpen(string t) => t == "open" || EvFmt(t) != null;

        public static Semaine Wk(int w)
        {
            string l = CAL[w];
            var parts = l.Split(' ');
            int n = 0;
            if (parts.Length > 1) { var d = new string(parts[1].TakeWhile(char.IsDigit).ToArray()); if (d.Length > 0) n = int.Parse(d, CultureInfo.InvariantCulture); }
            return new Semaine
            {
                L = l,
                Ev = l == "Open 2c2" ? "duo" : l == "Open 1c1" ? "solo" : l.StartsWith("Open", StringComparison.Ordinal) ? "open" : l.StartsWith("Major", StringComparison.Ordinal) ? "major" : l == "Mondial" ? "worlds" : null,
                N = n,
                Merc = w == 0 || w == 1 || w == 9 || w == 20,
            };
        }

        public static readonly Dictionary<string, string> STAFFR = new Dictionary<string, string> { ["coach"] = "Entraîneur principal", ["assistant"] = "Entraîneur assistant", ["analyst"] = "Analyste", ["psy"] = "Psychologue", ["scout"] = "Recruteur" };
        static readonly string[] SYL1 = { "Zen", "Vat", "Kai", "Rix", "Mon", "Atow", "Joy", "Fly", "Nyx", "Sky", "Volt", "Drak", "Lum", "Kro", "Tyr", "Ax", "Jui", "Rapt", "Seb", "Ost", "Nov", "Bram", "Ech", "Vex", "Kur", "Fiz", "Hex", "Lyn", "Puls", "Zyph", "Mar", "Ret", "Sol", "Daw", "Kin", "Gal", "Oxy", "Tox", "Ryz", "Vel", "Arc", "Bly", "Cyr", "Dex", "Fen", "Gho", "Ivo", "Jax", "Kev", "Lio" };
        static readonly string[] SYL2 = { "", "y", "ix", "o", "er", "zz", "ka", "on", "ito", "ar", "us", "ae", "ey", "iq", "ek", "is", "ow", "ux", "en", "ai" };
        static readonly string[] FIRST = { "Lucas", "Hugo", "Mehdi", "Sofia", "Nina", "Jonas", "Erik", "Marco", "Lena", "Yanis", "Tom", "Inès", "Kevin", "Sara", "Léo", "Noah", "Amir", "Clara", "Mats", "Ruben", "Alex", "Diego", "Jade", "Théo", "Omar", "Eva", "Kenji", "Lars", "Paula", "Victor" };
        static readonly string[] LAST = { "Martin", "Bernard", "Dubois", "Moreau", "Laurent", "Müller", "Schmidt", "Garcia", "Rossi", "Jansen", "Nielsen", "Novak", "Silva", "Haddad", "Kowalski", "Andersson", "Lefèvre", "Castel", "Weber", "Fontaine", "Ibrahim", "Moretti", "Vidal", "Okafor", "Tanaka", "Kim", "Petit", "Roux" };
        static readonly string[] TN1 = { "Vortex", "Nova", "Apex", "Kraken", "Titan", "Pulse", "Orbit", "Rift", "Falcon", "Wolves", "Hydra", "Phoenix", "Lynx", "Cobalt", "Zenith", "Storm", "Atlas", "Vanguard", "Echo", "Blaze", "Onyx", "Nebula", "Riptide", "Spectre", "Raptor", "Aurora", "Comet", "Fury", "Valor", "Quantum", "Ember", "Glacier", "Mirage", "Saber", "Tempest", "Volt", "Horizon", "Inferno", "Nomad", "Pixel", "Monarch", "Solstice", "Granite", "Cyclone", "Redline", "Halcyon", "Sentinel", "Outlaws", "Drift", "Turbo" };
        static readonly string[] TN2 = { "Esports", "Gaming", "Club", "Squad", "Collective", "", "Academy", "Team", "RC" };

        public Equipe Team(string id) => S.Teams.Ou(id);
        public Equipe U() => S.Teams.Ou(S.User);
        public Joueur Pl(string id) => S.Players.Ou(id);

        /// <summary>know : connaissance d'un joueur (100 pour ceux du club).</summary>
        public double Know(string pid) { var p = Pl(pid); if (p != null && p.Team == S.User) return 100; return S.Know.Ou(pid, 0); }

        static readonly string[] STYLES = { "pass", "solo", "mix", "aer", "long" };

        /// <summary>defTac : tactique de départ d'un club de l'ordinateur.</summary>
        Tactique DefTac()
        {
            var t = new Tactique { Tempo = 1, Press = 1, Boost = 1 };
            t.Style = H.Pick(STYLES); t.Demo = H.Ri(0, 2); t.Kick = "std";
            return t;
        }

        /// <summary>newsAdd : message en tête de la boîte (80 au plus).</summary>
        public Message NewsAdd(string title, string body, ActionMessage act = null)
        {
            var m = new Message { Id = "m" + S.Nid++, S = S.Season, W = Math.Min(S.Week, CAL.Length - 1), Title = title, Body = body, Read = false, Act = act };
            S.Inbox.Insert(0, m);
            if (S.Inbox.Count > 80) S.Inbox.RemoveRange(80, S.Inbox.Count - 80);
            return m;
        }

        /// <summary>newsMonde : actu du monde, rangée à part et déjà lue.</summary>
        public void NewsMonde(string title, string body) { NewsAdd(title, body); var m = S.Inbox[0]; m.Read = true; m.Monde = true; }

        public Staff StaffOf(string role)
        {
            var t = U(); if (t?.Staff == null) return null;
            string id = role == "coach" ? t.Staff.Coach : role == "assistant" ? t.Staff.Assistant : role == "analyst" ? t.Staff.Analyst : role == "psy" ? t.Staff.Psy : null;
            return id != null ? S.Staff.Ou(id) : null;
        }

        public int SkillOf(string r) { var s = StaffOf(r); return s != null ? s.Skill : 4; }

        public int ScoutJudge()
        {
            var sc = U().Staff.Scouts.Select(id => S.Staff[id]).ToList();
            return sc.Count > 0 ? sc.Max(s => s.Judge) : 5;
        }

        public static bool IsImport(Joueur p, Equipe t) => p.Region != t.Region;
        public const int IMPORTS_MAX = 1, LOCAUX_MIN = 2;
        public int NbLocaux(Equipe t, string sans = null) => t.Roster.Count(id => id != sans && !IsImport(M.Jr(t, id), t));

        /// <summary>MOTEUR.apresSerie : forme du club et connaissance de l'adversaire (analyste) après une série du joueur.</summary>
        void ApresSerie(Equipe ta, Equipe tb, bool aWon)
        {
            string u = S.User;
            if (ta.Id != u && tb.Id != u) return;
            var o = ta.Id == u ? tb : ta;
            S.Form = S.Form ?? new List<string>();
            S.Form.Insert(0, (ta.Id == u) == aWon ? "V" : "D");
            if (S.Form.Count > 10) S.Form.RemoveRange(10, S.Form.Count - 10);
            int bonus = 22 + SkillOf("analyst");
            foreach (var id in o.Roster) S.Know[id] = Clamp(S.Know.Ou(id, 0) + bonus, 0, 100);
            ManagerSerie(o, (ta.Id == u) == aWon); // P19
        }

        /* ---------- textes ---------- */
        /// <summary>eur(n) : « 12 000 € » comme toLocaleString('fr-FR') (espace fine insécable U+202F).</summary>
        public static string Eur(double n) => Milliers((long)RoundJs(n)) + " €";

        public static string Milliers(long v)
        {
            string s = Math.Abs(v).ToString(CultureInfo.InvariantCulture);
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < s.Length; i++) { if (i > 0 && (s.Length - i) % 3 == 0) sb.Append(' '); sb.Append(s[i]); }
            return (v < 0 ? "-" : "") + sb;
        }

        /// <summary>String(n) de JavaScript pour un nombre court (salaire du manager : « 4.6 »).</summary>
        public static string NombreJs(double v) => JsonNombre.EnTexte(v);
    }
}
