using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kickdrive.Coeur.Carriere;
using Kickdrive.Coeur.Commun;
using NUnit.Framework;

namespace Kickdrive.Coeur.Tests
{
    /// <summary>
    /// Registre commun des noms (défaut de la 3e vérification : un journaliste et un manager du même nom) et affichage des formats
    /// (« 2v2 ») et des nombres anglais (point décimal).
    /// </summary>
    public class NomsTests
    {
        static string Langues(string f) => File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "Langues", f));

        [OneTimeSetUp]
        public void Charger()
        {
            Langue.Charger("fr", Langues("fr.json")); Langue.Charger("en", Langues("en.json"));
            Langue.Charger("fr", Langues("unity-fr.json")); Langue.Charger("en", Langues("unity-en.json"));
        }

        [TearDown]
        public void Francais() => Langue.Choisir("fr");

        [TestCase(11), TestCase(2026)]
        public void PersonnesInventees_SansHomonymes_EnDeuxSaisons(long graine)
        {
            var c = new Carriere.Carriere(graine); c.NewWorld();
            var eq = TriJs.Trier(c.S.Teams.Valeurs().Where(t => t.Region == "EU").ToList(), (a, b) => b.Rep - a.Rep)[3];
            c.StartCareer(eq.Id, new OptionsCarriere { Man = "Test" });
            int g = 0;
            while (c.S.Season < 3 && g++ < 20000) { if (c.UserMatch() != null) c.SimRest(); else c.Advance(); }
            foreach (var t in c.S.Teams.Valeurs()) c.ManagerDe(t.Id);
            // chaque nom désigne une seule personne : un manager de club (circuit et IA sont la même personne), un membre du staff
            // recruté en carrière, un journaliste, un sélectionneur
            var qui = new Dictionary<string, HashSet<string>>();
            void Ajouter(string nom, string personne) { if (nom == null) return; if (!qui.TryGetValue(nom, out var l)) qui[nom] = l = new HashSet<string>(); l.Add(personne); }
            var depart = new Carriere.Carriere(graine); depart.NewWorld();
            var staffDepart = new HashSet<string>(depart.S.Staff.Cles);
            foreach (var s in c.S.Staff.Valeurs()) if (!staffDepart.Contains(s.Id)) Ajouter(s.Name, "staff:" + s.Id);
            foreach (var m in c.S.Mgr.Ia.Valeurs()) Ajouter(m.Nom, "mgr:" + (m.Club ?? m.Id));
            foreach (var k in c.S.Circuit.Managers.Cles) Ajouter(c.S.Circuit.Managers[k], "mgr:" + k);
            foreach (var conf in c.S.Presse.Confs) Ajouter(conf.Journaliste, "journaliste");
            var doubles = qui.Where(kv => kv.Value.Count > 1 && !(kv.Value.All(x => x.StartsWith("mgr:")) && kv.Value.Count == 1)).ToList();
            // un manager IA qui a changé de club garde son nom : même personne, deux clubs dans l'historique du circuit
            doubles = doubles.Where(kv => kv.Value.Any(x => !x.StartsWith("mgr:"))).ToList();
            Assert.That(doubles.Select(kv => kv.Key + " = " + string.Join(", ", kv.Value)), Is.Empty);
            Assert.That(c.S.Presse.Confs.Count, Is.GreaterThan(0), "au moins une conférence");
        }

        [Test]
        public void Formats_Et_NombresAnglais_ALAffichage()
        {
            Assert.That(Langue.Formats("Open 2c2 · 1c1 et 3c3"), Is.EqualTo("Open 2v2 · 1v1 et 3v3"));
            Assert.That(Langue.Formats("x2c2 2c22 4c4 2c3"), Is.EqualTo("x2c2 2c22 4c4 2c3"), "seulement les formats isolés");
            Langue.Choisir("en");
            Assert.That(Langue.Affiche("2,6 k€ per month, 1,5 M€; a, b"), Is.EqualTo("2.6 k€ per month, 1.5 M€; a, b"));
            Langue.Choisir("fr");
            Assert.That(Langue.Affiche("2,6 k€"), Is.EqualTo("2,6 k€"));
            Assert.That(Langue.Coeur("Open 2c2"), Is.EqualTo("Open 2c2"), "le cœur reste en français ; la conversion se fait à l’affichage");
            Assert.That(Langue.Affiche(Langue.Coeur("Open 2c2")), Is.EqualTo("Open 2v2"));
        }

        /// <summary>4e vérification : montants du bandeau et des compteurs à l'anglaise (« 47.8 k€ », « 1,250,000 € ») ; pluriels des
        /// modèles du cœur (« 1 saison ») reconnus et traduits.</summary>
        [Test]
        public void Montants_Anglais_Et_Pluriels_Du_Coeur()
        {
            string E(string t) => t.Replace('\u00A0', ' ').Replace('\u202F', ' ');
            Langue.Choisir("en");
            Assert.That(E(Langue.Affiche(Carriere.Carriere.Keur(47800))), Is.EqualTo("47.8 k€"));
            Assert.That(E(Langue.Affiche(Carriere.Carriere.Eur(1250000))), Is.EqualTo("1,250,000 €"));
            Assert.That(Langue.Affiche("Budget : 12 500 € · semaine 3 120 joueurs"), Is.EqualTo("Budget : 12,500 € · semaine 3 120 joueurs"), "seuls les montants en euros");
            Assert.That(Langue.Affiche("-2 500 €, 999 €"), Is.EqualTo("-2,500 €, 999 €"));
            // 5e vérification : « 1.150 €/month », « 382.500 € » venaient d'un second passage (T puis L) : Affiche est idempotent
            foreach (var x in new[] { Carriere.Carriere.Eur(1150) + "/mois", Carriere.Carriere.Eur(382500), Carriere.Carriere.Eur(1250000), "2,6 k€ et 1,5 M€", "12,500 € · 3,14" })
                Assert.That(E(Langue.Affiche(Langue.Affiche(x))), Is.EqualTo(E(Langue.Affiche(x))), x);
            Assert.That(E(Langue.Affiche(Langue.Affiche(Carriere.Carriere.Eur(1150) + "/mois"))), Is.EqualTo("1,150 €/mois"));
            Assert.That(E(Langue.Affiche(Langue.Affiche(Carriere.Carriere.Eur(382500)))), Is.EqualTo("382,500 €"));
            Assert.That(Langue.Affiche("2,6 k€ per month"), Is.EqualTo("2.6 k€ per month"), "les décimales françaises restent converties");
            Langue.Choisir("fr");
            Assert.That(Langue.Affiche(Carriere.Carriere.Eur(1250000)), Is.EqualTo(Carriere.Carriere.Eur(1250000)), "le français garde ses espaces");
            string un = Langue.TxFr("coeur.leg.ret.1", ("j", "Nox"), ("c", "Ember"), ("g", 24), ("n", "1"), ("b", "1"), ("t", "0"));
            string deux = Langue.TxFr("coeur.leg.ret.1", ("j", "Nox"), ("c", "Ember"), ("g", 31), ("n", "9"), ("b", "120"), ("t", "4"));
            Assert.That(un, Does.Contain("1 saison, 1 but,")); Assert.That(deux, Does.Contain("9 saisons, 120 buts,"));
            Langue.Choisir("en");
            Assert.That(Langue.Coeur(un, out bool ok1), Does.Contain("1 season, 1 goal,")); Assert.That(ok1);
            Assert.That(Langue.Coeur(deux, out bool ok2), Does.Contain("9 seasons, 120 goals,")); Assert.That(ok2);
            // 5e vérification : le palmarès d'une légende compte ses Majors et Mondiaux (comme les records), et ses buts avec les manches
            Assert.That(Langue.Tx("u.hi.palmares", ("s", 1), ("m", 1), ("w", 0), ("g", 2), ("gp", 1)), Is.EqualTo("1 season · 1 Major · 0 Worlds · 2 goals in 1 game"));
            Langue.Choisir("fr");
            Assert.That(Langue.Tx("u.hi.palmares", ("s", 1), ("m", 1), ("w", 0), ("g", 2), ("gp", 1)), Is.EqualTo("1 saison · 1 Major · 0 Mondial · 2 buts en 1 manche"));
        }
    }
}
