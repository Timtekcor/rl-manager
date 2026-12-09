using System.Collections.Generic;
using System.Linq;
using Kickdrive.Coeur.Carriere;
using Kickdrive.Coeur.Commun;
using NUnit.Framework;

namespace Kickdrive.Coeur.Tests
{
    /// <summary>P25 · Arènes du match 3D (#431) : choix de l'arène selon l'épreuve, public et ferveur, sur deux saisons simulées.</summary>
    public class ArenesTests
    {
        [Test]
        public void ArenesSelonLEpreuve()
        {
            Assert.That(Arenes.Pour("worlds"), Is.EqualTo(Arenes.Finale));
            Assert.That(Arenes.Pour("major"), Is.EqualTo(Arenes.PleinAir));
            foreach (var t in new[] { "open", "duo", "solo", null, "" }) Assert.That(Arenes.Pour(t), Is.EqualTo(Arenes.Studio), t ?? "null");
            Assert.That(Arenes.Toutes.Distinct().Count(), Is.EqualTo(3));
            Assert.That(Arenes.Normaliser("lan"), Is.EqualTo(Arenes.Studio));
            Assert.That(Arenes.Normaliser("Exterieur"), Is.EqualTo(Arenes.PleinAir));
            Assert.That(Arenes.Normaliser("finale"), Is.EqualTo(Arenes.Finale));
            Assert.That(Arenes.Normaliser("mondial"), Is.EqualTo(Arenes.Finale));
            Assert.That(Arenes.Normaliser("inconnue"), Is.Null);
            Assert.That(Arenes.Remplissage(null), Is.EqualTo(.85));
            Assert.That(Arenes.Remplissage(new LieuEpreuve { Lan = true, Capacite = 20000, Public = 2000 }), Is.EqualTo(.35));
            Assert.That(Arenes.Remplissage(new LieuEpreuve { Lan = true, Capacite = 20000, Public = 30000 }), Is.EqualTo(1));
            Assert.That(Arenes.Ferveur(new LieuEpreuve { Lan = true, Ambiance = 1.4 }), Is.EqualTo(1));
        }

        [Test]
        public void DeuxSaisonsTroisArenes()
        {
            var c = new Carriere.Carriere(23);
            c.NewWorld();
            var eq = TriJs.Trier(c.S.Teams.Valeurs().Where(t => t.Region == "EU").ToList(), (a, b) => b.Rep - a.Rep)[0];
            c.StartCareer(eq.Id, new OptionsCarriere { Man = "Test" });
            var vues = new Dictionary<string, int>();
            int g = 0;
            while (c.S.Season < 3 && g++ < 3000)
            {
                if (c.S.Event != null && !c.S.Event.Done)
                {
                    var a = Arenes.EnCours(c);
                    vues[a] = vues.TryGetValue(a, out var n) ? n + 1 : 1;
                    // le Mondial est toujours la finale, un Major toujours en plein air, un Open au studio
                    Assert.That(a, Is.EqualTo(c.S.Event.Type == "worlds" ? Arenes.Finale : c.S.Event.Type == "major" ? Arenes.PleinAir : Arenes.Studio));
                    var l = c.LieuEnCours();
                    double r = Arenes.Remplissage(l), f = Arenes.Ferveur(l);
                    Assert.That(r, Is.InRange(.35, 1)); Assert.That(f, Is.InRange(0, 1));
                    Assert.That(l != null && l.Lan, Is.EqualTo(a != Arenes.Studio), "seules les LAN sortent du studio");
                }
                if (c.UserMatch() != null) c.SimRest(); else c.Advance();
            }
            Assert.That(g, Is.LessThan(3000), "carrière bloquée");
            Assert.That(vues.ContainsKey(Arenes.Studio) && vues.ContainsKey(Arenes.PleinAir), "Opens et Majors vus en deux saisons");
        }
    }
}
