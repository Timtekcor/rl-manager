using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kickdrive.Coeur.Carriere;
using Kickdrive.Coeur.Commun;
using Kickdrive.Coeur.Moteur;
using NUnit.Framework;

namespace Kickdrive.Coeur.Tests
{
    /// <summary>P14 · Saison e-sport complète (#420) : calendrier du Circuit Kickdrive, points, trophées, classement mondial, sauvegardes.</summary>
    public class CircuitTests
    {
        static Carriere.Carriere Nouvelle(long graine)
        {
            var c = new Carriere.Carriere(graine);
            c.NewWorld();
            var eq = TriJs.Trier(c.S.Teams.Valeurs().Where(t => t.Region == "EU").ToList(), (a, b) => b.Rep - a.Rep)[7];
            c.StartCareer(eq.Id, new OptionsCarriere { Man = "Test" });
            return c;
        }

        /// <summary>Joue sans gestion jusqu'à la saison s (ou la semaine w de la saison en cours) ; apres est appelé après chaque pas.</summary>
        static void Jouer(Carriere.Carriere c, Func<bool> fini, Action apres = null)
        {
            int g = 0;
            while (!fini() && g++ < 3000)
            {
                if (c.UserMatch() != null) c.SimRest(); else c.Advance();
                apres?.Invoke();
            }
            Assert.That(g, Is.LessThan(3000), "carrière bloquée");
        }

        [Test]
        public void CalendrierDuneSaison()
        {
            var c = Nouvelle(11);
            var cal = c.CalendrierSaison();
            Assert.That(cal.Count, Is.EqualTo(Carriere.Carriere.CAL.Length), "la saison ne s'allonge pas");
            var ev = cal.Where(x => x.Cle != null).ToList();
            Assert.That(ev.Select(x => x.Cle), Is.EqualTo(new[] { "open1", "open2", "open3", "duo", "major1", "open4", "open5", "solo", "open6", "major2", "mondial" }));
            // split 1 : Opens 1 à 3 puis le Major de printemps ; split 2 : Opens 4 à 6 puis le Major d'été ; puis le Mondial
            Assert.That(ev.Where(x => x.Split == 1 && x.Ev == "open").Count(), Is.EqualTo(3));
            Assert.That(ev.Where(x => x.Split == 2 && x.Ev == "open").Count(), Is.EqualTo(3));
            Assert.That(ev.Single(x => x.Cle == "major1").Split, Is.EqualTo(1));
            Assert.That(ev.Single(x => x.Cle == "major2").Split, Is.EqualTo(2));
            Assert.That(ev.Single(x => x.Cle == "mondial").Phase, Is.EqualTo("mondial"));
            Assert.That(ev.Single(x => x.Cle == "major1").Nom, Is.EqualTo(Carriere.Carriere.NOM_MAJOR1));
            Assert.That(ev.Single(x => x.Cle == "major2").Nom, Is.EqualTo(Carriere.Carriere.NOM_MAJOR2));
            foreach (var x in ev)
            {
                bool lan = x.Ev == "major" || x.Ev == "worlds";
                Assert.That(x.Lan, Is.EqualTo(lan), x.Cle);
                Assert.That(x.Lieu != null, Is.EqualTo(lan), x.Cle);
                Assert.That(x.Points, Is.EqualTo(x.Ev == "open" || x.Ev == "major"), x.Cle);
                Assert.That(x.NomCle, Is.Not.Null.And.Not.Empty);
            }
            var lieux = ev.Where(x => x.Lan).Select(x => x.Lieu).ToList();
            Assert.That(lieux.Select(l => l.Ville).Distinct().Count(), Is.EqualTo(3), "trois villes hôtes différentes");
            Assert.That(lieux.All(l => l.Capacite >= 7000 && l.Public > 0 && l.Public <= l.Capacite && l.Ambiance > 0 && l.Ambiance <= 1));
            Assert.That(lieux[2].Capacite, Is.GreaterThan(lieux[0].Capacite), "le Mondial a la plus grande salle");
            // même monde, mêmes villes (le circuit a sa propre graine)
            Assert.That(Nouvelle(11).CalendrierSaison().Where(x => x.Lan).Select(x => x.Lieu.Ville), Is.EqualTo(lieux.Select(l => l.Ville)));
        }

        /// <summary>Places finales d'un tableau (comme Carriere.Places).</summary>
        static Dictionary<string, int> Places(Tableau br)
        {
            var o = new Dictionary<string, int>();
            for (int i = 0; i < br.Rounds.Count; i++)
                foreach (var m in br.Rounds[i]) o[m.W == m.A ? m.B : m.A] = (1 << (br.R - i - 1)) + 1;
            o[br.Rounds[br.Rounds.Count - 1][0].W] = 1;
            return o;
        }

        [TestCase(11), TestCase(4242)]
        public void PointsDuCircuitCumules(long graine)
        {
            var c = Nouvelle(graine);
            int s0 = c.S.Season;
            Dictionary<string, (double sp, double ss)> snap = null;
            DernierTournoi vu = null; int opens = 0, majors = 0, verifies = 0;
            void Photo() => snap = c.S.Teams.Valeurs().ToDictionary(t => t.Id, t => (t.Pts.Sp, t.Pts.Ss));
            Photo();
            int g = 0;
            while (c.S.Season == s0 && g++ < 3000)
            {
                if (c.S.Event == null) Photo();
                if (c.UserMatch() != null) c.SimRest(); else c.Advance();
                if (c.S.Season != s0 || c.S.Event != null || c.S.LastEvent == null || c.S.LastEvent == vu) continue;
                var le = vu = c.S.LastEvent;
                if (le.Type != "open" && le.Type != "major") continue;
                var pl = Places(le.Br);
                string reg = c.U().Region;
                foreach (var t in c.S.Teams.Valeurs())
                {
                    if (le.Type == "open" && t.Region != reg) continue; // les Opens des autres régions se jouent la même semaine
                    double pts = pl.TryGetValue(t.Id, out int p) ? Carriere.Carriere.PTS[le.Type][Carriere.Carriere.PlIdx(p)] : 0;
                    Assert.That(t.Pts.Ss, Is.EqualTo(snap[t.Id].ss + pts).Within(1e-9), $"{le.Name} : points du circuit de {t.Name}");
                    if (le.Type == "open") Assert.That(t.Pts.Sp, Is.EqualTo(snap[t.Id].sp + pts).Within(1e-9), $"{le.Name} : points du split de {t.Name}");
                    else Assert.That(t.Pts.Sp, Is.EqualTo(0), "les points du split repartent de zéro après le Major");
                    verifies++;
                }
                if (le.Type == "open") opens++; else majors++;
            }
            Assert.That(opens, Is.EqualTo(6)); Assert.That(majors, Is.EqualTo(2)); Assert.That(verifies, Is.GreaterThan(100));
        }

        [TestCase(11), TestCase(987654)]
        public void TropheesSurDeuxSaisons(long graine)
        {
            var c = Nouvelle(graine);
            Jouer(c, () => c.S.Season >= 2);
            // vérifié tout de suite : la boîte garde 80 messages, celui de la saison 1 peut en être sorti à la fin de la saison 2
            Assert.That(c.S.Inbox.Any(m => m.Title == "Trophées de la saison 1"), "message des trophées de la saison 1");
            Jouer(c, () => c.S.Season >= 3);
            var pal = c.Palmares();
            Assert.That(pal.Select(p => p.Saison), Is.EqualTo(new[] { 2, 1 }), "un palmarès par saison, le plus récent en premier");
            foreach (var t in pal)
            {
                Assert.That(t.Epreuves.Select(e => e.Cle), Is.EquivalentTo(new[] { "major1", "major2", "mondial" }), $"saison {t.Saison}");
                Assert.That(t.Epreuves.All(e => e.Vainqueur != null && e.Finaliste != null && e.Ville != null && e.Public > 0 && e.Places.Count == 16));
                Assert.That(t.Champion, Is.EqualTo(t.Epreuves.Single(e => e.Cle == "mondial").Vainqueur));
                Assert.That(t.Mvp, Is.Not.Null); Assert.That(t.Mvp.Rang, Is.EqualTo(1));
                Assert.That(t.Revelation, Is.Not.Null); Assert.That(t.Revelation.Age, Is.LessThanOrEqualTo(Carriere.Carriere.REVELATION_AGE));
                Assert.That(t.Revelation.Pid, Is.Not.EqualTo(t.Mvp.Pid));
                Assert.That(t.Manager, Is.Not.Null); Assert.That(t.Manager.Nom, Is.Not.Empty);
                Assert.That(t.Manager.Obtenu, Is.LessThanOrEqualTo(16));
                Assert.That(t.EquipeType.Count, Is.EqualTo(3)); Assert.That(t.EquipeType.Select(j => j.Equipe).Distinct().Count(), Is.EqualTo(3));
                Assert.That(t.Top10.Count, Is.EqualTo(10)); Assert.That(t.Top10.Select(j => j.Rang), Is.EqualTo(Enumerable.Range(1, 10)));
                if (t.Saison == 2) Assert.That(c.S.Inbox.Any(m => m.Title == $"Trophées de la saison {t.Saison}"), $"message des trophées de la saison {t.Saison}");
            }
            // les noms des Majors sont ceux du circuit dans l'historique (s'il s'est qualifié)
            Assert.That(c.S.Hist.Any(h => h.Name == "Major 1" || h.Name == "Major 2"), Is.False);
            // le manager de l'ordinateur garde son nom
            var m0 = pal[0].Manager; if (!m0.EstJoueur) Assert.That(c.ManagerDe(m0.Equipe), Is.EqualTo(m0.Nom));
            // le palmarès survit à la sauvegarde
            var relu = Sauvegarde.Lire(Sauvegarde.Ecrire(c.S));
            Assert.That(Sauvegarde.Ecrire(relu), Is.EqualTo(Sauvegarde.Ecrire(c.S)));
            Assert.That(relu.Circuit.Palmares.Count, Is.EqualTo(2));
            Assert.That(relu.Circuit.Palmares[1].Top10[3].Nom, Is.EqualTo(pal[1].Top10[3].Nom));
        }

        [TestCase(11), TestCase(4242), TestCase(987654)]
        public void Top10StableEtPlausible(long graine)
        {
            var c = Nouvelle(graine);
            List<JoueurClasse> avantMondial = null;
            Jouer(c, () => c.S.Season >= 2, () => { if (c.S.Season == 1 && c.S.Week == 18 && avantMondial == null) avantMondial = c.Top10Mondial(); });
            var top = c.Palmares()[0].Top10;
            // le même monde donne le même classement
            var c2 = Nouvelle(graine); Jouer(c2, () => c2.S.Season >= 2);
            Assert.That(c2.Palmares()[0].Top10.Select(j => j.Pid), Is.EqualTo(top.Select(j => j.Pid)));
            // notes décroissantes, assez de manches jouées
            for (int i = 1; i < top.Count; i++) Assert.That(top[i].Score, Is.LessThanOrEqualTo(top[i - 1].Score));
            Assert.That(top.All(j => j.Gp >= Carriere.Carriere.CLASSEMENT_GP_MIN));
            // plausible : bien meilleurs que la moyenne, surtout des régions fortes
            var sousContrat = c.S.Players.Valeurs().Where(p => p.Team != null).ToList();
            double moy = sousContrat.Average(p => (double)MoteurMatch.Ovr(p));
            TestContext.WriteLine($"graine {graine} : top 10 = {string.Join(", ", top.Select(j => $"{j.Nom} ({j.Region}, {j.Note}, {j.Score})"))} ; note moyenne du monde {moy:0.0}");
            Assert.That(top.Average(j => (double)j.Note), Is.GreaterThan(moy + 5));
            Assert.That(top.Count(j => j.Region == "EU" || j.Region == "NA"), Is.GreaterThanOrEqualTo(5));
            // stable : le Mondial compte, mais ne bouleverse pas tout le classement
            Assert.That(avantMondial, Is.Not.Null);
            int communs = avantMondial.Select(j => j.Pid).Intersect(top.Select(j => j.Pid)).Count();
            TestContext.WriteLine($"    avant le Mondial : {string.Join(", ", avantMondial.Select(j => $"{j.Nom} ({j.Region}, {j.Note}, {j.Score})"))}");
            TestContext.WriteLine($"    {communs} joueurs communs avec le top 10 d'avant le Mondial");
            Assert.That(communs, Is.GreaterThanOrEqualTo(5));
        }

        [Test]
        public void ClassementDuCircuitEtQualifies()
        {
            var c = Nouvelle(4242);
            Jouer(c, () => c.S.Week >= 7);
            var l = c.ClassementCircuit(split: true);
            Assert.That(l.Count, Is.EqualTo(c.S.Teams.Valeurs().Count(t => t.Region == "EU")));
            Assert.That(l.Count(x => x.Qualifie), Is.EqualTo(Carriere.Carriere.Quota("EU")));
            for (int i = 1; i < l.Count; i++) Assert.That(l[i].PtsSplit, Is.LessThanOrEqualTo(l[i - 1].PtsSplit));
            Assert.That(l.Count(x => x.EstJoueur), Is.EqualTo(1));
            var q = c.QualifiesProvisoires("major");
            Assert.That(q.Count, Is.EqualTo(16));
            Assert.That(l.Where(x => x.Qualifie).Select(x => x.Equipe), Is.SubsetOf(q.Select(x => x.Equipe)));
        }

        static string Reference(long graine) =>
            JsonNoeud.Lire(File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "Reference", $"carriere-{graine}.json"))).Objet.Get("fin").Ecrire();

        [Test]
        public void SauvegardeDuNavigateurPasseAuCircuit()
        {
            // sauvegarde d'avant P14 en début de saison : le circuit commence tout de suite
            var S = Sauvegarde.Lire(Reference(11));
            Assert.That(S.Circuit, Is.Null);
            var c = new Carriere.Carriere(S.Seed ?? 1) { S = S };
            int s0 = S.Season;
            Jouer(c, () => c.S.Season > s0);
            Assert.That(c.Palmares().Select(p => p.Saison), Is.EqualTo(new[] { s0 }));
            Assert.That(Sauvegarde.Ecrire(c.S), Does.Contain("\"circuit\":"));
        }

        [Test]
        public void AncienneSauvegardeEnCoursDeSaison()
        {
            // une partie d'avant P14 arrêtée en semaine 5 : la saison en cours garde l'ancien format (Major 1, pas de trophées)
            var c0 = Nouvelle(4242);
            Jouer(c0, () => c0.S.Week >= 5 && c0.S.Event == null);
            c0.S.Circuit = null; c0.Sauver();
            string vieux = Sauvegarde.Ecrire(c0.S);
            Assert.That(vieux, Does.Not.Contain("\"circuit\""));

            var S = Sauvegarde.Lire(vieux);
            var c = new Carriere.Carriere(S.Seed ?? 1) { S = S };
            int s0 = S.Season;
            Assert.That(c.FormatCircuit(s0), Is.False);
            Assert.That(c.FormatCircuit(s0 + 1), Is.True);
            Assert.That(c.CalendrierSaison().Single(x => x.Cle == "major1").Nom, Is.EqualTo("Major 1"));
            Jouer(c, () => c.S.Season > s0);
            Assert.That(c.Palmares(), Is.Empty, "pas de trophées pour la saison commencée à l'ancien format");
            Assert.That(c.CalendrierSaison().Single(x => x.Cle == "major1").Nom, Is.EqualTo(Carriere.Carriere.NOM_MAJOR1));
            Jouer(c, () => c.S.Season > s0 + 1);
            Assert.That(c.Palmares().Select(p => p.Saison), Is.EqualTo(new[] { s0 + 1 }), "la saison suivante est au format circuit");
            Assert.That(c.Palmares()[0].Epreuves.Select(e => e.Nom), Is.EquivalentTo(new[] { Carriere.Carriere.NOM_MAJOR1, Carriere.Carriere.NOM_MAJOR2, Carriere.Carriere.NOM_MONDIAL }));
        }
    }
}
