using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Kickdrive.Coeur.Carriere;
using Kickdrive.Coeur.Commun;
using NUnit.Framework;

namespace Kickdrive.Coeur.Tests
{
    /// <summary>
    /// Anglais complet (P2, ticket #413) : tout ce que le cœur écrit en français (messages, objectifs, état de l'objectif, lignes et
    /// catégories de finances, actions du match) est reconnu par un modèle « coeur.* » de Langues/unity-fr.json et rendu en anglais.
    /// Le français reste identique au caractère près.
    /// </summary>
    public class TraductionCoeurTests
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

        /// <summary>Joue 2 saisons et rassemble tous les textes du cœur qui arrivent à l'écran.</summary>
        static HashSet<string> Textes(long graine)
        {
            var T = new HashSet<string>();
            var c = new Carriere.Carriere(graine);
            c.NewWorld();
            foreach (var t in c.S.Teams.Valeurs()) T.Add(c.ObjFor(t).Text);
            var eq = TriJs.Trier(c.S.Teams.Valeurs().Where(t => t.Region == "EU").ToList(), (a, b) => b.Rep - a.Rep)[7];
            c.StartCareer(eq.Id, new OptionsCarriere { Man = "Test" });
            int g = 0;
            while (c.S.Season < 3 && g++ < 3000)
            {
                var e = c.ObjEtat(); T.Add(e.Fait); T.Add(e.Txt); T.Add(c.S.Board.Obj.Text);
                if (c.UserMatch() == null) { c.Advance(); continue; }
                var r = c.SimRest();
                foreach (var m in r.Manches) foreach (var ev in m.Evs) T.Add(ev.Txt);
            }
            foreach (var m in c.S.Inbox) { T.Add(m.Title); T.Add(m.Body); }
            foreach (var l in c.S.Fin.Log) { T.Add(l.Label); T.Add(Carriere.Carriere.FinCat(l.Label)); }
            if (c.S.FinS != null) foreach (var k in c.S.FinS.Cles) T.Add(k);
            for (int p = 1; p <= 16; p *= 2) { T.Add(Carriere.Carriere.PlTxt(p)); T.Add(Carriere.Carriere.PlTxt(p).ToLowerInvariant()); }
            T.RemoveWhere(string.IsNullOrEmpty);
            return T;
        }

        [TestCase(11), TestCase(4242), TestCase(987654)]
        public void ToutEnAnglais(long graine)
        {
            var T = Textes(graine);
            Assert.That(T.Count, Is.GreaterThan(150));
            Langue.Choisir("fr");
            foreach (var t in T) Assert.That(Langue.Coeur(t), Is.EqualTo(t), "le français doit rester tel quel");
            Langue.Choisir("en");
            Assert.That(Langue.Code, Is.EqualTo("en"));
            var restes = new List<string>();
            // mots qui trahissent une phrase restée en français (les noms de joueurs et de clubs sont inventés et sans accents de phrase)
            var fr = new Regex(@"\b(le|la|les|des|du|une|est|pour|vous|votre|sur|dans|avec|qui|pas|encore|saison|joueur|propriétaire|manche|passe|tir|ballon)\b|«");
            foreach (var t in T)
            {
                string en = Langue.Coeur(t, out bool ok);
                if (!ok || fr.IsMatch(en)) restes.Add($"{t}  →  {en}");
            }
            Assert.That(restes, Is.Empty, $"{restes.Count} texte(s) sur {T.Count} pas (entièrement) traduit(s) :\n" + string.Join("\n", restes.Take(40)));
        }

        [Test]
        public void MemesModelesEnFrancaisEtEnAnglais()
        {
            var fr = JsonNoeud.Lire(Langues("unity-fr.json")).Objet; var en = JsonNoeud.Lire(Langues("unity-en.json")).Objet;
            var place = new Regex(@"\{\w+\}");
            string Places(string s) => string.Join(",", place.Matches(s).Select(m => m.Value).Distinct().OrderBy(x => x));
            int n = 0;
            foreach (var k in fr.Cles.Where(k => k.StartsWith("coeur.")))
            {
                n++;
                Assert.That(en.A(k), Is.True, $"{k} manque dans unity-en.json");
                Assert.That(Places(en.Get(k).Texte), Is.EqualTo(Places(fr.Get(k).Texte)), $"{k} : pas les mêmes {{valeurs}}");
            }
            Assert.That(n, Is.GreaterThan(150));
        }

        /// <summary>Élision française devant voyelle : « de Ember » → « d’Ember » dans les modèles, avec Langue.De/Le, et l'anglais reconnaît toujours le texte.</summary>
        [Test]
        public void ElisionDevantVoyelle()
        {
            Langue.Choisir("fr");
            string fr = Langue.Tx("coeur.presse.art.serie.3.t", ("c", "Ember Collective"), ("n", 4));
            Assert.That(fr, Is.EqualTo("La série d’Ember Collective grimpe à 4"));
            Assert.That(Langue.Tx("coeur.presse.art.serie.3.t", ("c", "Cyclone"), ("n", 4)), Is.EqualTo("La série de Cyclone grimpe à 4"));
            Assert.That(Langue.Tx("coeur.presse.art.serie.3.t", ("c", "Hexito"), ("n", 4)), Does.Contain("de Hexito"), "h : pas d'élision");
            Assert.That(Langue.Tx("coeur.presse.art.serie.3.t", ("c", "Yanis"), ("n", 4)), Does.Contain("de Yanis"), "y : pas d'élision");
            Assert.That(Langue.De("Oxyey"), Is.EqualTo("d’Oxyey"));
            Assert.That(Langue.Le("Ember"), Is.EqualTo("l’Ember"));
            Assert.That(Langue.De("Pixel"), Is.EqualTo("de Pixel"));
            // le cœur écrit en français (élidé) : l'anglais retrouve le modèle et le nom entier
            Langue.Choisir("en");
            string en = Langue.Coeur(fr, out bool reconnu);
            Assert.That(reconnu, Is.True, en);
            Assert.That(en, Does.Contain("Ember Collective"));
            Assert.That(Langue.De("Oxyey"), Is.EqualTo("de Oxyey"), "en anglais, rien n'est élidé");
            Assert.That(Langue.Tx("coeur.presse.art.serie.3.t", ("c", "Ember"), ("n", 4)), Does.Not.Contain("’Ember"));
        }
    }
}
