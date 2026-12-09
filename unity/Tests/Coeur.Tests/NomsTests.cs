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
    }
}
