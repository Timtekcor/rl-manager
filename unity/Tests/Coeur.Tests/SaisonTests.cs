using System;
using System.Collections.Generic;
using System.Linq;
using Kickdrive.Coeur.Carriere;
using Kickdrive.Coeur.Commun;
using Kickdrive.Coeur.Moteur;
using NUnit.Framework;

namespace Kickdrive.Coeur.Tests
{
    /// <summary>
    /// Équilibrage de la version Unity (qualité transverse, #413) : le test de saison du navigateur (tests/test-saison.js) porté en C#,
    /// avec les mêmes BORNES. Depuis le 9 déc. 2026 la version Unity est la référence et son moteur peut évoluer : ces bornes, elles,
    /// restent (CLAUDE.md). 12 mondes, 2 saisons sans aucune gestion ; les bornes portent sur la moyenne des mondes.
    /// </summary>
    public class SaisonTests
    {
        const int SAISONS = 2;
        static readonly long[] GRAINES = { 11, 4242, 987654, 7, 2027, 31337, 555, 8080, 123456, 99, 64000, 4096 };

        /// <summary>Les bornes de tests/test-saison.js (changer une borne demande l'accord de Tim).</summary>
        static readonly Dictionary<string, (double min, double max)> BORNES = new Dictionary<string, (double, double)>
        {
            ["budgetFinSurDebut"] = (0.6, 1.3),
            ["noteMoyenneMonde"] = (65, 82),
            ["derivNoteMonde"] = (-6, 6),
            ["buts"] = (1.5, 3.0),
            ["prolongations"] = (0.05, 0.32),
            ["meilleureContreDerniere"] = (0.8, 1.0),
        };

        sealed class Mesure
        {
            public long Graine; public double BudgetFinSurDebut, NoteMoyenneMonde, DerivNoteMonde, MeilleureContreDerniere;
            public Dictionary<int, (double buts, double ot)> Formats = new Dictionary<int, (double, double)>();
            public int SaisonsFinies, Open2c2, Open1c1;
        }

        static double Note(Carriere.Carriere c)
        {
            var ps = c.S.Players.Valeurs().Where(p => p.Team != null).ToList();
            return ps.Average(p => (double)MoteurMatch.Ovr(p));
        }

        static Mesure Mesurer(long graine)
        {
            var c = new Carriere.Carriere(graine);
            c.NewWorld();
            var r = new Mesure { Graine = graine };
            var eu = TriJs.Trier(c.S.Teams.Valeurs().Where(t => t.Region == "EU").ToList(), (a, b) => b.Rep - a.Rep);
            // moteur : 150 manches par format entre équipes EU
            foreach (int n in new[] { 3, 2, 1 })
            {
                int buts = 0, ot = 0;
                for (int i = 0; i < 150; i++)
                {
                    var g = c.M.PlayGame(eu[i % 16], eu[(i * 7 + 3) % 16], new ContexteMatch { N = n });
                    buts += g.Sc[0] + g.Sc[1]; if (g.Ot) ot++;
                }
                r.Formats[n] = (buts / 300.0, ot / 150.0);
            }
            // meilleure et dernière équipe EU selon la note de leurs titulaires
            var parNote = TriJs.Trier(eu.ToList(), (a, b) => c.M.TeamOvr(b) - c.M.TeamOvr(a));
            int v = 0;
            for (int i = 0; i < 150; i++) { var g = c.M.PlayGame(parNote[0], parNote[parNote.Count - 1], new ContexteMatch()); if (g.Sc[0] > g.Sc[1]) v++; }
            r.MeilleureContreDerniere = v / 150.0;
            // carrière avec la 8e équipe EU, sans aucune gestion
            double note0 = Note(c);
            var eq = TriJs.Trier(c.S.Teams.Valeurs().Where(t => t.Region == "EU").ToList(), (a, b) => b.Rep - a.Rep)[7];
            c.StartCareer(eq.Id, new OptionsCarriere { Man = "Test" });
            double budget0 = c.S.Budget.Value; int s0 = c.S.Season, garde = 0;
            while (c.S.Season < s0 + SAISONS && garde++ < 2000)
            {
                if (c.UserMatch() != null) { c.SimRest(); continue; }
                c.Advance();
            }
            r.BudgetFinSurDebut = c.S.Budget.Value / budget0;
            r.NoteMoyenneMonde = Note(c); r.DerivNoteMonde = r.NoteMoyenneMonde - note0;
            r.SaisonsFinies = c.S.Season - s0;
            var tournois = c.S.Hist.Where(h => h.S < s0 + SAISONS).Select(h => h.Name).ToList();
            r.Open2c2 = tournois.Count(x => x.Contains("2c2")); r.Open1c1 = tournois.Count(x => x.Contains("1c1"));
            return r;
        }

        [Test]
        public void BornesDEquilibrage()
        {
            var res = GRAINES.Select(Mesurer).ToList();
            var fautes = new List<string>();
            foreach (var r in res)
            {
                if (r.SaisonsFinies < SAISONS) fautes.Add($"graine {r.Graine} : seulement {r.SaisonsFinies} saison(s) sur {SAISONS} jouées");
                if (r.Open2c2 < SAISONS || r.Open1c1 < SAISONS) fautes.Add($"graine {r.Graine} : Open 2c2 ou Open 1c1 absents de l'historique");
            }
            void Borne(string k, double m, string quoi = null)
            {
                var (a, b) = BORNES[k];
                TestContext.WriteLine($"{quoi ?? k} = {m:0.###} (bornes {a} à {b})");
                if (double.IsNaN(m) || m < a || m > b) fautes.Add($"moyenne : {quoi ?? k} = {m:0.##}, attendu entre {a} et {b}");
            }
            Borne("budgetFinSurDebut", res.Average(r => r.BudgetFinSurDebut));
            Borne("noteMoyenneMonde", res.Average(r => r.NoteMoyenneMonde));
            Borne("derivNoteMonde", res.Average(r => r.DerivNoteMonde));
            Borne("meilleureContreDerniere", res.Average(r => r.MeilleureContreDerniere));
            foreach (int n in new[] { 3, 2, 1 })
            {
                Borne("buts", res.Average(r => r.Formats[n].buts), $"{n}c{n} buts par équipe et par manche");
                Borne("prolongations", res.Average(r => r.Formats[n].ot), $"{n}c{n} part de prolongations");
            }
            Assert.That(fautes, Is.Empty, string.Join("\n", fautes));
        }
    }
}
