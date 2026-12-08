using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using Kickdrive.Coeur.Carriere;
using Kickdrive.Coeur.Commun;
using Kickdrive.Coeur.Moteur;
using NUnit.Framework;

namespace Kickdrive.Coeur.Tests
{
    /// <summary>
    /// Garde-fou d'équilibrage du jeu Unity (équivalent C# de tests/test-saison.js, tickets #116 et #267).
    /// Depuis le 9 déc. 2026 le jeu Unity peut s'écarter de la version navigateur, mais l'équilibrage doit rester dans ces bornes :
    /// 2 saisons sans aucune gestion dans 12 mondes (graines fixes), bornes vérifiées sur la MOYENNE des mondes
    /// (un monde tiré au sort peut sortir des bornes sans que l'équilibrage soit faux). Le calendrier (saisons jouées,
    /// Opens 2c2 et 1c1) reste vérifié monde par monde.
    /// Mesures du moteur comme dans test-saison.js : 150 manches par format entre équipes d'Europe du monde de départ,
    /// et 150 manches de la meilleure équipe d'Europe (note des titulaires) contre la dernière. Les manches réellement jouées
    /// pendant les 2 saisons (observées par MoteurMatch.ApresManche) sont affichées à titre d'information.
    /// </summary>
    public class SaisonBornesTests
    {
        const int SAISONS = 2;
        static readonly long[] GRAINES = { 11, 4242, 987654, 7, 2027, 31337, 555, 8080, 123456, 99, 64000, 4096 };

        /// <summary>
        /// Bornes vérifiées [min, max], les mêmes que BORNES de tests/test-saison.js.
        /// NE PAS LES CHANGER sans l'accord écrit de Tim (dans la PR ou sur le ticket) : si une PR les fait échouer,
        /// on ajuste le code, pas les bornes.
        /// </summary>
        static readonly Dictionary<string, (double min, double max)> BORNES = new Dictionary<string, (double, double)>
        {
            // Budget de l'équipe du joueur après les saisons, sans aucune gestion, divisé par le budget de départ.
            ["budgetFinSurDebut"] = (0.6, 1.3), // 0,6 : accord de Tim le 7 déc. (#243)
            // Note moyenne des joueurs sous contrat dans le monde, à la fin.
            ["noteMoyenneMonde"] = (65, 82),
            // Écart de note moyenne du monde entre le début et la fin.
            ["derivNoteMonde"] = (-6, 6),
            // Buts par équipe et par manche, pour chaque format (3c3, 2c2, 1c1).
            ["buts"] = (1.5, 3.0),
            // Part des manches qui vont en prolongation, pour chaque format.
            ["prolongations"] = (0.05, 0.32),
            // Victoires de la meilleure équipe d'Europe contre la dernière.
            ["meilleureContreDerniere"] = (0.8, 1.0), // 1,0 : accord de Tim le 7 déc. (#243)
        };

        static readonly int[] FORMATS = { 3, 2, 1 };

        sealed class Format { public double Buts, Prolongations; public int Manches; }

        sealed class Mesures
        {
            public long Graine; public string Equipe;
            public double BudgetDepart, BudgetFin, BudgetFinSurDebut, NoteMoyenneMonde, DerivNoteMonde, MeilleureContreDerniere;
            public int SaisonsFinies, Open2c2, Open1c1, Tournois;
            public Dictionary<int, Format> Moteur = new Dictionary<int, Format>();
            public Dictionary<int, Format> Saison = new Dictionary<int, Format>();
            public double Secondes;
        }

        static string F(double v, string f = "0.00") => v.ToString(f, CultureInfo.InvariantCulture);

        static List<Equipe> EquipesEU(Carriere.Carriere c) =>
            TriJs.Trier(c.S.Teams.Valeurs().Where(t => t.Region == "EU").ToList(), (a, b) => b.Rep - a.Rep);

        static double NoteMonde(Carriere.Carriere c)
        {
            var ps = c.S.Players.Valeurs().Where(p => !string.IsNullOrEmpty(p.Team)).ToList();
            return ps.Sum(p => (double)MoteurMatch.Ovr(p)) / ps.Count;
        }

        /// <summary>Manche jouée en entier sans PostGame (RLM.gameN de js/demarrage.js) : rien ne change chez les joueurs.</summary>
        static Manche Jouer(MoteurMatch m, Equipe a, Equipe b, ContexteMatch ctx)
        {
            var g = m.NouvelleManche(a, b, ctx);
            while (!g.Done) g.Step();
            return g;
        }

        static Mesures Mesurer(long graine)
        {
            var chrono = Stopwatch.StartNew();
            var r = new Mesures { Graine = graine };
            var c = new Carriere.Carriere(graine);
            c.NewWorld();
            var eu = EquipesEU(c);

            // Moteur : 150 manches par format entre équipes d'Europe.
            foreach (int n in FORMATS)
            {
                int buts = 0, ot = 0;
                for (int i = 0; i < 150; i++)
                {
                    var g = Jouer(c.M, eu[i % 16], eu[(i * 7 + 3) % 16], new ContexteMatch { N = n });
                    buts += g.Sc[0] + g.Sc[1]; ot += g.Ot ? 1 : 0;
                }
                r.Moteur[n] = new Format { Buts = buts / 300.0, Prolongations = ot / 150.0, Manches = 150 };
            }

            // Meilleure et dernière équipe d'Europe selon la note de leurs titulaires (pas la réputation).
            var parNote = TriJs.Trier(eu.ToList(), (a, b) => c.M.TeamOvr(b) - c.M.TeamOvr(a));
            int v = 0;
            for (int i = 0; i < 150; i++)
            {
                var g = Jouer(c.M, parNote[0], parNote[parNote.Count - 1], new ContexteMatch());
                if (g.Sc[0] > g.Sc[1]) v++;
            }
            r.MeilleureContreDerniere = v / 150.0;

            // Carrière avec la 8e équipe d'Europe (réputation), saisons simulées sans aucune gestion.
            double note0 = NoteMonde(c);
            var eq = EquipesEU(c)[7];
            r.Equipe = eq.Name;
            c.StartCareer(eq.Id, new OptionsCarriere { Man = "Test" });
            r.BudgetDepart = c.S.Budget.Value;
            int s0 = c.S.Season;

            var saison = FORMATS.ToDictionary(n => n, n => new int[3]); // buts, prolongations, manches
            c.M.ApresManche = (g, ctx) => { if (saison.TryGetValue(g.Np, out var x)) { x[0] += g.Sc[0] + g.Sc[1]; x[1] += g.Ot ? 1 : 0; x[2]++; } };
            int garde = 0;
            while (c.S.Season < s0 + SAISONS && garde++ < 2000)
            {
                if (c.UserMatch() != null) { c.SimRest(); continue; }
                c.Advance();
            }
            c.M.ApresManche = null;
            foreach (var kv in saison)
                r.Saison[kv.Key] = new Format { Manches = kv.Value[2], Buts = kv.Value[0] / Math.Max(1.0, 2.0 * kv.Value[2]), Prolongations = kv.Value[1] / Math.Max(1.0, kv.Value[2]) };

            r.BudgetFin = c.S.Budget.Value;
            r.BudgetFinSurDebut = r.BudgetFin / r.BudgetDepart;
            r.NoteMoyenneMonde = NoteMonde(c);
            r.DerivNoteMonde = r.NoteMoyenneMonde - note0;
            r.SaisonsFinies = c.S.Season - s0;
            var tournois = c.S.Hist.Where(h => h.S < s0 + SAISONS).Select(h => h.Name ?? "").ToList();
            r.Tournois = tournois.Count;
            r.Open2c2 = tournois.Count(x => x.Contains("2c2"));
            r.Open1c1 = tournois.Count(x => x.Contains("1c1"));
            r.Secondes = chrono.Elapsed.TotalSeconds;
            return r;
        }

        static string Formats(Dictionary<int, Format> f, bool manches = false) =>
            string.Join(" / ", FORMATS.Select(n => $"{n}c{n} {F(f[n].Buts)} buts, {F(f[n].Prolongations * 100, "0")} % prol." + (manches ? $" ({f[n].Manches} manches)" : "")));

        [Test]
        public void DeuxSaisonsDansLesBornes()
        {
            var chrono = Stopwatch.StartNew();
            var res = GRAINES.Select(Mesurer).ToList();
            var fautes = new List<string>();

            TestContext.WriteLine($"Équilibrage sur {SAISONS} saisons, {res.Count} mondes :");
            foreach (var r in res)
            {
                TestContext.WriteLine($"• graine {r.Graine} ({r.Equipe}) : budget {F(r.BudgetDepart / 1000, "0")} → {F(r.BudgetFin / 1000, "0")} k (×{F(r.BudgetFinSurDebut)}), " +
                    $"note moyenne {F(r.NoteMoyenneMonde, "0.0")} ({(r.DerivNoteMonde >= 0 ? "+" : "")}{F(r.DerivNoteMonde, "0.0")}), " +
                    $"meilleure contre dernière {F(r.MeilleureContreDerniere * 100, "0")} %, {r.Tournois} tournois, {F(r.Secondes, "0.0")} s");
                TestContext.WriteLine($"    moteur : {Formats(r.Moteur)}");
                TestContext.WriteLine($"    saisons (info) : {Formats(r.Saison, true)}");
                string g = $"graine {r.Graine}";
                if (r.SaisonsFinies < SAISONS) fautes.Add($"{g} : seulement {r.SaisonsFinies} saison(s) sur {SAISONS} jouées (blocage du calendrier ?)");
                if (r.Open2c2 < SAISONS || r.Open1c1 < SAISONS) fautes.Add($"{g} : Open 2c2 ou Open 1c1 absents de l'historique");
            }

            double Moy(Func<Mesures, double> f) => res.Average(f);
            void Verifier(string nom, string cle, double v, double facteur = 1)
            {
                var (a, b) = BORNES[cle];
                if (double.IsNaN(v) || double.IsInfinity(v) || v < a || v > b)
                    fautes.Add($"moyenne : {nom} = {F(v * facteur)}, attendu entre {F(a * facteur)} et {F(b * facteur)}");
            }
            var moy = new Dictionary<string, double>
            {
                ["budgetFinSurDebut"] = Moy(r => r.BudgetFinSurDebut),
                ["noteMoyenneMonde"] = Moy(r => r.NoteMoyenneMonde),
                ["derivNoteMonde"] = Moy(r => r.DerivNoteMonde),
                ["meilleureContreDerniere"] = Moy(r => r.MeilleureContreDerniere),
            };
            foreach (var kv in moy) Verifier(kv.Key, kv.Key, kv.Value);
            var moyMoteur = FORMATS.ToDictionary(n => n, n => new Format { Buts = Moy(r => r.Moteur[n].Buts), Prolongations = Moy(r => r.Moteur[n].Prolongations), Manches = 150 });
            var moySaison = FORMATS.ToDictionary(n => n, n => new Format { Buts = Moy(r => r.Saison[n].Buts), Prolongations = Moy(r => r.Saison[n].Prolongations), Manches = res.Sum(r => r.Saison[n].Manches) });
            foreach (int n in FORMATS)
            {
                Verifier($"{n}c{n}, buts par équipe et par manche", "buts", moyMoteur[n].Buts);
                Verifier($"{n}c{n}, % de prolongations", "prolongations", moyMoteur[n].Prolongations, 100);
            }

            TestContext.WriteLine($"Moyenne : budget ×{F(moy["budgetFinSurDebut"])}, note moyenne {F(moy["noteMoyenneMonde"], "0.0")} " +
                $"({(moy["derivNoteMonde"] >= 0 ? "+" : "")}{F(moy["derivNoteMonde"], "0.0")}), meilleure contre dernière {F(moy["meilleureContreDerniere"] * 100, "0")} %");
            TestContext.WriteLine($"    moteur : {Formats(moyMoteur)}");
            TestContext.WriteLine($"    saisons (info) : {Formats(moySaison, true)}");
            TestContext.WriteLine($"Durée : {F(chrono.Elapsed.TotalSeconds, "0.0")} s");
            if (fautes.Count > 0) TestContext.WriteLine("Hors bornes :\n- " + string.Join("\n- ", fautes));

            Assert.That(fautes, Is.Empty, string.Join("\n", fautes));
        }
    }
}
