using System;
using System.Collections.Generic;
using System.Linq;
using Kickdrive.Coeur.Commun;
using Kickdrive.Coeur.Moteur;
using static Kickdrive.Coeur.Commun.Outils;

namespace Kickdrive.Coeur.Carriere
{
    /// <summary>Création des joueurs et du staff (js/carriere/generation.js), monde inventé (js/carriere/monde.js).</summary>
    public sealed partial class Carriere
    {
        /// <summary>nick : pseudo inventé, unique dans le monde.</summary>
        string Nick()
        {
            for (int i = 0; i < 50; i++)
            {
                string n = H.Pick(SYL1) + H.Pick(SYL2);
                if (H.Rnd() < .12) n += H.Ri(1, 99).ToString(System.Globalization.CultureInfo.InvariantCulture);
                if (H.Rnd() < .15) n = n.ToLowerInvariant();
                string k = n.ToLowerInvariant();
                if (!S.Names.Contient(k)) { S.Names[k] = true; return n; }
            }
            return "Player" + S.Nid;
        }

        static readonly string[] ROLES_TIRAGE = { "PM", "PM", "FI", "FI", "AN", "AN", "EL", "PO", "PO" };

        /// <summary>genPlayer(r, q, age) : nouveau joueur de la région r, de qualité q (0 à 1).</summary>
        public Joueur GenPlayer(string r, double q, int? ageArg = null)
        {
            string id = "p" + S.Nid++;
            int age = ageArg ?? H.Ri(16, 26);
            double pot = Clamp(7 + q * 11 + H.Gauss() * 1.2 + (age < 19 ? H.Rnd() * 1.8 : 0), 6, 19.6);
            int peak = H.Ri(21, 25);
            double f = age >= peak ? 1 : Clamp(.55 + (double)(age - 15) / (peak - 15) * .45, .5, 1);
            double bas = pot * f;
            string role = H.Pick(ROLES_TIRAGE);
            var rw = Roles.Poids[role];
            var p = new Joueur { Id = id };
            for (int k = 0; k < Attr.Nombre; k++)
            {
                double v = bas + (rw[k] != 0 ? rw[k] * .75 : -.4) + H.Gauss() * 1.3;
                if (Attr.Groupes[k] == "x") v = bas * .85 + 2 + H.Gauss() * 2;
                p.A[k] = Clamp(v, 1, 20);
            }
            p.A[Attr.Pro] = Clamp(8 + H.Gauss() * 3.5, 2, 20);
            p.Nom = Nick(); p.Age = age; p.Nat = H.Pick(Reg(r).Nat); p.Region = r; p.Role = role; p.Pot = pot; p.Peak = peak;
            p.Amb = H.Ri(4, 19); p.Loy = H.Ri(3, 19); p.Tilt = H.Ri(2, 18); p.Team = null; p.Ct = null;
            p.Mor = 65 + H.Ri(-10, 10); p.Fat = H.Ri(5, 25); p.Pop = 0;
            for (int k = 0; k < Attr.Nombre; k++) p.Nz[k] = H.Gauss() * .6;
            int nt = H.Rnd() < .35 ? 2 : H.Rnd() < .6 ? 1 : 0;
            for (int i = 0; i < nt; i++) { var t = H.Pick(TRAITS); if (!p.Traits.Contains(t)) p.Traits.Add(t); }
            S.Players[id] = p;
            return p;
        }

        /// <summary>genStaff(role, niveau).</summary>
        public Staff GenStaff(string role, double? lvl = null)
        {
            string id = "s" + S.Nid++;
            int sk = (int)Clamp(RoundJs(lvl ?? H.Ri(5, 17)), 3, 20);
            var s = new Staff { Id = id };
            s.Name = H.Pick(FIRST) + " " + H.Pick(LAST); s.Role = role; s.Skill = sk;
            // en carrière, un nom déjà porté est corrigé (registre commun, sans nouveau tirage de H) ; le monde de départ reste celui du navigateur
            if (S.User != null) s.Name = NomUnique(s.Name, "staff|" + id);
            s.Judge = role == "scout" ? (int)Clamp(sk + H.Ri(-2, 2), 3, 20) : sk;
            s.Sal = RoundJs((350 + sk * sk * 11) / 50.0) * 50; s.Team = null; s.Reg = null; s.Age = H.Ri(24, 52);
            S.Staff[id] = s;
            return s;
        }

        /* ---------- monde ---------- */
        static readonly (string r, int n)[] MONDE_LIBRES = { ("EU", 12), ("NA", 5), ("SAM", 1), ("MENA", 4), ("OCE", 6), ("APAC", 0), ("SSA", 3) };

        /// <summary>formerMonde : 3 joueurs par club, les meilleurs agents libres de chaque région.</summary>
        void FormerMonde()
        {
            foreach (var reg in REG)
            {
                var ts = TriJs.Trier(S.Teams.Valeurs().Where(t => t.Region == reg.Cle && t.Id != S.User).ToList(), (a, b) => b.Rep - a.Rep);
                foreach (var t in ts)
                {
                    var ids = t.Starters.Concat(t.Roster.Where(x => !t.Starters.Contains(x))).ToList();
                    for (int k = 0; k < ids.Count; k++) { var p = Pl(ids[k]); if (p != null && k >= 3) { Release(p); S.Players.Retirer(ids[k]); } }
                    M.FixStarters(t);
                }
            }
            foreach (var (r, n) in MONDE_LIBRES)
            {
                var libres = TriJs.Trier(S.Players.Valeurs().Where(p => p.Team == null && p.Region == r).ToList(), (a, b) => MoteurMatch.Ovr(b) - MoteurMatch.Ovr(a));
                foreach (var p in libres.Skip(n)) S.Players.Retirer(p.Id);
            }
        }

        /// <summary>newWorld : nouveau monde inventé (clubs, joueurs, staff libre).</summary>
        public void NewWorld()
        {
            S = new Partie { Plan = PRESET["Équilibré"].ToList() };
            var used = new HashSet<string>();
            foreach (var reg in REG)
            {
                int n = reg.Teams;
                for (int i = 0; i < n; i++)
                {
                    string nm;
                    do { nm = (H.Pick(TN1) + " " + H.Pick(TN2)).Trim(); } while (used.Contains(nm));
                    used.Add(nm);
                    string id = "t" + S.Nid++;
                    int h = H.Ri(0, 359);
                    double rep = RoundJs(Clamp(reg.Str * (93 - (double)i / (n - 1) * 72) + H.Gauss() * 3, 5, 98));
                    double q = Clamp(reg.Str * (.97 - (double)i / (n - 1) * .36), .1, 1);
                    var premier = nm.Split(' ')[0];
                    var t = new Equipe
                    {
                        Id = id, Name = nm, Short = (premier.Length > 3 ? premier.Substring(0, 3) : premier).ToUpperInvariant(), Region = reg.Cle, Rep = rep, Budget = BudgetFor(rep),
                        Col = new[] { $"hsl({h} 62% 44%)", $"hsl({(h + 28) % 360} 58% 27%)" },
                    };
                    t.Tac = DefTac();
                    t.StaffQ = Clamp(7 + rep / 9 + H.Gauss(), 4, 19);
                    t.Staff = null;
                    S.Teams[id] = t;
                    for (int k = 0; k < 3; k++) { var p = GenPlayer(reg.Cle, Clamp(q + H.Gauss() * .05, .05, 1), H.Ri(17, 26)); Sign(p, t, Ask(p), 1 + H.Ri(0, 2)); }
                    if (H.Rnd() < .45) { var p = GenPlayer(reg.Cle, Clamp(q - .15, .05, 1), H.Ri(16, 22)); Sign(p, t, Ask(p), 1 + H.Ri(0, 1)); }
                    foreach (var a in t.Roster) foreach (var b in t.Roster) if (a != b) { double c = H.Ri(40, 75); Pl(a).Chem[b] = c; Pl(b).Chem[a] = c; }
                }
                int libres = (int)RoundJs(n * 1.6);
                for (int i = 0; i < libres; i++) GenPlayer(reg.Cle, H.Rnd() * .65 + .05, H.Ri(15, 24));
            }
            foreach (var r in new[] { "coach", "coach", "coach", "coach", "assistant", "assistant", "assistant", "assistant", "analyst", "analyst", "analyst", "analyst", "psy", "psy", "psy", "scout", "scout", "scout", "scout", "scout", "scout" })
                GenStaff(r);
            FormerMonde();
            foreach (var p in S.Players.Valeurs()) p.Pop = PopOf(p);
        }

        /// <summary>popOf : popularité d'un joueur.</summary>
        public double PopOf(Joueur p)
        {
            var t = p.Team != null ? S.Teams.Ou(p.Team) : null;
            return RoundJs(Clamp(MoteurMatch.Ovr(p) * .7 + (t != null ? t.Rep * .35 : 0) - 20 + H.Gauss() * 5, 1, 100));
        }
    }
}
