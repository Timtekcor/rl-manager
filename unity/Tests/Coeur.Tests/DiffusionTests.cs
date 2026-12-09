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
    /// <summary>P16 · Diffusion de niveau pro (#422) : tirage sans répétition, homme du match, stats télé, élan, duo de casters.</summary>
    public class DiffusionTests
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

        /// <summary>Une carrière arrivée à la première série du club, regardée « en direct » jusqu'au bout.</summary>
        static (Carriere.Carriere c, SerieDirecte d) Serie(long graine)
        {
            var c = new Carriere.Carriere(graine);
            c.NewWorld();
            var eq = c.S.Teams.Valeurs().Where(t => t.Region == "EU").OrderByDescending(t => t.Rep).First();
            c.StartCareer(eq.Id, new OptionsCarriere { Man = "Test" });
            for (int n = 0; n < 80 && c.UserMatch() == null; n++) if (!c.Advance()) break;
            Assert.That(c.UserMatch(), Is.Not.Null, "pas de série pour le club");
            return (c, new SerieDirecte(c));
        }

        [Test]
        public void TirageSansRepetitionRapprochee()
        {
            var t = new Tirage(42, 4);
            var vus = new List<int>();
            for (int i = 0; i < 400; i++)
            {
                int k = t.Choisir("cle", 6);
                Assert.That(k, Is.InRange(0, 5));
                for (int j = Math.Max(0, vus.Count - 4); j < vus.Count; j++) Assert.That(k, Is.Not.EqualTo(vus[j]), $"variante {k} répétée au tirage {i}");
                vus.Add(k);
            }
            // toutes les variantes sortent
            Assert.That(vus.Distinct().Count(), Is.EqualTo(6));
            // une seule variante : toujours elle ; deux : elles alternent
            Assert.That(t.Choisir("une", 1), Is.EqualTo(0));
            int a = t.Choisir("deux", 2);
            for (int i = 0; i < 20; i++) { int b = t.Choisir("deux", 2); Assert.That(b, Is.Not.EqualTo(a)); a = b; }
        }

        [Test]
        public void ElanEtSerieDeButs()
        {
            Assert.That(Diffusion.Elan(new List<Evenement>()), Is.EqualTo(0));
            var bleu = new List<Evenement> { new Evenement { Kind = "save", Side = 0 }, new Evenement { Kind = "goal", Goal = 0 }, new Evenement { Kind = "goal", Goal = 0 } };
            Assert.That(Diffusion.Elan(bleu), Is.GreaterThan(.5));
            var orange = bleu.Select(e => new Evenement { Kind = e.Kind, Side = 1 - e.Side, Goal = e.Goal < 0 ? -1 : 1 - e.Goal }).ToList();
            Assert.That(Diffusion.Elan(orange), Is.EqualTo(-Diffusion.Elan(bleu)).Within(1e-9));
            Assert.That(Diffusion.Elan(bleu), Is.InRange(-1.0, 1.0));
            Assert.That(Diffusion.Serie(bleu), Is.EqualTo((0, 2)));
            bleu.Add(new Evenement { Kind = "goal", Goal = 1 });
            Assert.That(Diffusion.Serie(bleu), Is.EqualTo((1, 1)));
            Assert.That(Diffusion.Serie(new List<Evenement>()), Is.EqualTo((-1, 0)));
        }

        [Test]
        public void HommeDuMatchEtStatsTele([Values(11, 4242, 987654, 77)] long graine)
        {
            var (_, d) = Serie(graine);
            d.SimulerFin();
            Assert.That(d.Finie, Is.True);
            var manches = d.Manches.Select(m => m.G).ToList();
            int gagnant = d.Wa > d.Wb ? 0 : 1;
            var h = Diffusion.Elire(manches, gagnant);
            Assert.That(h, Is.Not.Null);
            // ses stats sont la somme de ses manches
            int buts = 0, arrets = 0, jouees = 0;
            foreach (var g in manches)
                for (int i = 0; i < 2; i++)
                    foreach (var x in g.S[i].Pl.Concat(g.S[i].Sortis)) if (x.P.Id == h.P.Id) { buts += x.St.G; arrets += x.St.Sv; jouees++; }
            Assert.That(h.G, Is.EqualTo(buts)); Assert.That(h.Sv, Is.EqualTo(arrets)); Assert.That(h.Manches, Is.EqualTo(jouees));
            Assert.That(h.Note, Is.InRange(0.0, 10.0));
            // de l'équipe gagnante, sauf exploit en défaite : alors au moins 1,5 point de mieux que le meilleur gagnant
            if (h.Cote != gagnant) Assert.That(h.Score, Is.GreaterThanOrEqualTo(1.5));
            var stats = Diffusion.Stats(d.Manches);
            var b = stats.First(s => s.Cle == "buts");
            Assert.That(b.A, Is.EqualTo(manches.Sum(g => g.Sc[0]))); Assert.That(b.B, Is.EqualTo(manches.Sum(g => g.Sc[1])));
            var p = stats.First(s => s.Cle == "possession");
            Assert.That(p.A + p.B, Is.EqualTo(100)); Assert.That(p.Pourcent, Is.True);
            var bo = stats.FirstOrDefault(s => s.Cle == "boost");
            Assert.That(bo, Is.Not.Null, "boost moyen lu dans les positions");
            Assert.That(bo.A, Is.InRange(0.0, 100.0)); Assert.That(bo.B, Is.InRange(0.0, 100.0));
            Assert.That(stats.Select(s => s.Cle), Is.EquivalentTo(new[] { "buts", "tirs", "arrets", "possession", "boost", "demos" }));
        }

        [Test]
        public void HommeDuMatchSurPlusieursSaisons()
        {
            // sur beaucoup de séries, l'homme du match vient presque toujours de l'équipe gagnante
            int n = 0, gagnants = 0;
            foreach (long graine in new long[] { 3, 5, 8, 13, 21, 34 })
            {
                var c = new Carriere.Carriere(graine); c.NewWorld();
                var eq = c.S.Teams.Valeurs().Where(t => t.Region == "EU").OrderBy(t => t.Rep).First();
                c.StartCareer(eq.Id, new OptionsCarriere { Man = "Test" });
                for (int k = 0; k < 400 && c.S.Season < 3; k++)
                {
                    var r = c.UserMatch() != null ? c.SimRest() : (c.Advance() ? null : c.SimRest());
                    if (r == null || r.Manches.Count == 0) continue;
                    var h = Diffusion.Elire(r.Manches.Select(m => m.G).ToList(), r.Gagne ? 0 : 1);
                    Assert.That(h, Is.Not.Null);
                    n++; if (h.Cote == (r.Gagne ? 0 : 1)) gagnants++;
                }
            }
            Assert.That(n, Is.GreaterThan(20));
            Assert.That(gagnants / (double)n, Is.GreaterThan(.85), $"{gagnants}/{n}");
        }

        [Test]
        public void DuoDeCastersSurUneSerie([Values("fr", "en")] string langue, [Values(11, 4242)] long graine)
        {
            Langue.Choisir(langue);
            var (c, d) = Serie(graine);
            var duo = new DuoCasters(c.S.Seed ?? graine, c.S.Season, c.S.Week) { NomA = d.U.Short, NomB = d.O.Short, Bo = d.Bo, Lan = c.S.Event.Lan, Rival = true };
            Assert.That(Diffusion.DUOS.Any(x => x.action == duo.Action && x.analyste == duo.Analyste));
            int analyste = 0, action = 0; string avant = null;
            while (!d.Finie)
            {
                d.Commencer(); duo.NouvelleManche(d.Games.Count + 1, d.Wa, d.Wb);
                Evenement e;
                while ((e = d.Pas()) != null)
                    foreach (var r in duo.Reagir(d.G, e, d.Feed, d.Manches))
                    {
                        Assert.That(r.Txt, Is.Not.Empty);
                        Assert.That(r.Txt, Does.Not.Contain("{"), r.Txt);
                        Assert.That(r.Txt, Does.Not.StartWith("u.duo."), r.Txt);
                        Assert.That(r.Txt, Is.Not.EqualTo(avant), "même réplique deux fois de suite");
                        avant = r.Txt;
                        if (r.Analyste) analyste++; else action++;
                    }
                d.FinirManche();
            }
            Assert.That(action, Is.GreaterThanOrEqualTo(d.Games.Count), "le commentateur ouvre chaque manche");
            Assert.That(analyste, Is.GreaterThanOrEqualTo(d.Games.Count), "l'analyste parle à chaque manche");
        }

        [Test]
        public void RepliquesDuDuoNombreusesDansLesDeuxLangues()
        {
            var fr = JsonNoeud.Lire(Langues("unity-fr.json")).Objet; var en = JsonNoeud.Lire(Langues("unity-en.json")).Objet;
            var cles = new[] { "u.duo.ouv", "u.duo.ouv.rival", "u.duo.ouv.belle", "u.duo.ouv.balle", "u.duo.ouv.lan", "u.duo.ouv.an", "u.duo.prol", "u.duo.rep",
                "u.duo.feu", "u.duo.feu.serie", "u.duo.elan", "u.duo.rival.but", "u.duo.contre", "u.duo.mur", "u.duo.tend.elan", "u.duo.tend.tirs", "u.duo.tend.poss", "u.duo.rep.tend" };
            foreach (var k in cles)
            {
                Assert.That(fr.A(k) && en.A(k), Is.True, k);
                Langue.Choisir("fr"); int nf = Langue.Tx(k).Split('|').Length;
                Langue.Choisir("en"); int ne = Langue.Tx(k).Split('|').Length;
                Assert.That(nf, Is.GreaterThanOrEqualTo(5), k); Assert.That(ne, Is.EqualTo(nf), k + " : autant de variantes en anglais");
            }
        }
    }
}
