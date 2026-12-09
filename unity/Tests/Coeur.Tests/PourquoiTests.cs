using System.Linq;
using Kickdrive.Coeur.Carriere;
using Kickdrive.Coeur.Commun;
using NUnit.Framework;

namespace Kickdrive.Coeur.Tests
{
    /// <summary>P3 « pourquoi on a perdu » : la série gardée par SimRest colle au résultat du tableau, et chaque manche donne 3 raisons
    /// dans le sens du résultat. (Que SimRest tirait exactement comme le navigateur était vérifié par CarriereTests.DeuxSaisonsIdentiques, retiré par P11 #417.)</summary>
    public class PourquoiTests
    {
        [TestCase(11), TestCase(4242)]
        public void TroisRaisonsParManche(long graine)
        {
            var c = new Carriere.Carriere(graine);
            c.NewWorld();
            var eq = TriJs.Trier(c.S.Teams.Valeurs().Where(t => t.Region == "EU").ToList(), (a, b) => b.Rep - a.Rep)[7];
            c.StartCareer(eq.Id, new OptionsCarriere { Man = "Test" });
            int series = 0, manches = 0, g = 0;
            while (c.S.Season == 1 && g++ < 2000)
            {
                var m = c.UserMatch();
                if (m == null) { c.Advance(); continue; }
                var r = c.SimRest();
                series++;
                Assert.That(r.Manches.Count, Is.EqualTo(r.Wa + r.Wb));
                Assert.That(r.Manches.Count(x => x.G.Sc[0] > x.G.Sc[1]), Is.EqualTo(r.Wa));
                Assert.That(m.W, Is.EqualTo(r.Gagne ? eq.Id : r.Adv.Id));
                foreach (var x in r.Manches)
                {
                    manches++;
                    Assert.That(x.Evs.Count(e => e.Kind == "goal" && e.Goal == 0), Is.EqualTo(x.G.Sc[0]));
                    var rs = Pourquoi.Raisons(x.G, x.Evs);
                    Assert.That(rs.Count, Is.EqualTo(3));
                    Assert.That(rs.Select(z => z.F.K).Distinct().Count(), Is.EqualTo(3));
                    bool gagne = x.G.Sc[0] > x.G.Sc[1];
                    var F = Pourquoi.Facteurs(x.G, x.Evs);
                    if (F.Any(f => gagne ? f.D > 0 : f.D < 0)) Assert.That(rs[0].Bon, Is.EqualTo(gagne));
                }
            }
            Assert.That(series, Is.GreaterThan(3));
            TestContext.WriteLine($"{series} séries, {manches} manches");
        }
    }
}

namespace Kickdrive.Coeur.Tests
{
    /// <summary>U4 : la série regardée en direct, pas à pas, se termine et inscrit son résultat dans le tableau.</summary>
    public class DirectTests
    {
        [TestCase(11), TestCase(4242)]
        public void SerieEnDirect(long graine)
        {
            var c = new Carriere.Carriere(graine);
            c.NewWorld();
            var eq = TriJs.Trier(c.S.Teams.Valeurs().Where(t => t.Region == "EU").ToList(), (a, b) => b.Rep - a.Rep)[7];
            c.StartCareer(eq.Id, new OptionsCarriere { Man = "Test" });
            int series = 0, g = 0;
            while (c.S.Season == 1 && g++ < 2000)
            {
                if (c.UserMatch() == null) { c.Advance(); continue; }
                var d = new SerieDirecte(c);
                var m = d.M;
                // première manche regardée pas à pas, la suite simulée
                d.Commencer();
                int pas = 0; while (d.Pas() != null) pas++;
                Assert.That(pas, Is.GreaterThan(20));
                d.FinirManche();
                d.SimulerFin();
                Assert.That(d.Finie);
                var r = d.Terminer();
                Assert.That(r.Manches.Count, Is.EqualTo(d.Wa + d.Wb));
                Assert.That(m.W, Is.EqualTo(r.Gagne ? eq.Id : r.Adv.Id));
                Assert.That(m.Games.Count, Is.EqualTo(r.Manches.Count));
                Assert.That(c.UserMatch(), Is.Not.SameAs(m));
                series++;
            }
            Assert.That(series, Is.GreaterThan(3));
        }
    }
}
