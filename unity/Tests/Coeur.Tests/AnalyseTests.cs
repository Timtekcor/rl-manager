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
    /// <summary>P17 (#423) : analyse d'après-match (cartes de chaleur, boost, rotations, duels, tirs, enseignements)
    /// et rapport d'avant-match sur l'adversaire. Ni l'une ni l'autre ne change le moindre résultat.</summary>
    public class AnalyseTests
    {
        static Carriere.Carriere Nouvelle(long graine)
        {
            var c = new Carriere.Carriere(graine);
            c.NewWorld();
            var eq = TriJs.Trier(c.S.Teams.Valeurs().Where(t => t.Region == "EU").ToList(), (a, b) => b.Rep - a.Rep)[7];
            c.StartCareer(eq.Id, new OptionsCarriere { Man = "Test" });
            return c;
        }

        static void Coherente(CarteChaleur k)
        {
            double s = 0;
            for (int y = 0; y < CarteChaleur.NY; y++) for (int x = 0; x < CarteChaleur.NX; x++)
                {
                    double p = k.Part(x, y);
                    Assert.That(p, Is.InRange(0, 1));
                    Assert.That(k.V[y * CarteChaleur.NX + x], Is.GreaterThanOrEqualTo(0));
                    s += p;
                }
            if (k.Total > 0) Assert.That(s, Is.EqualTo(1).Within(1e-9));
            Assert.That(k.V.Sum(), Is.EqualTo(k.Total).Within(1e-6));
            Assert.That(k.Tiers(0) + k.Tiers(1) + k.Tiers(2), Is.EqualTo(k.Total > 0 ? 1 : 0).Within(1e-9));
        }

        [Test]
        public void CaseAuxBornes()
        {
            Assert.That(CarteChaleur.Case(-1, 12), Is.EqualTo(0));
            Assert.That(CarteChaleur.Case(-5, 12), Is.EqualTo(0));
            Assert.That(CarteChaleur.Case(1, 12), Is.EqualTo(11));
            Assert.That(CarteChaleur.Case(1.04, 12), Is.EqualTo(11));
            Assert.That(CarteChaleur.Case(0, 8), Is.EqualTo(4));
            var k = new CarteChaleur(); k.Ajouter(.9, 0, 3); k.Ajouter(-.9, -.9, 1); k.Ajouter(0, 0, 0); k.Ajouter(double.NaN, 0, 2);
            Assert.That(k.Total, Is.EqualTo(4));
            Assert.That(k.Tiers(2), Is.EqualTo(.75).Within(1e-9));
            Coherente(k);
        }

        [TestCase(11), TestCase(4242)]
        public void AnalyseCoherenteSurUneSaison(long graine)
        {
            var c = Nouvelle(graine);
            int series = 0, g = 0;
            while (c.S.Season == 1 && g++ < 2000)
            {
                if (c.UserMatch() == null) { c.Advance(); continue; }
                var r = c.SimRest(); series++;
                foreach (var m in r.Manches)
                {
                    var a = Analyse.DeManche(m.G, m.Evs);
                    double duree = m.Evs.Sum(e => e.Dur);
                    for (int i = 0; i < 2; i++)
                    {
                        var q = a.Eq[i];
                        Coherente(q.Carte); Coherente(q.Balle);
                        Assert.That(q.Temps, Is.EqualTo(duree).Within(1e-6));
                        Assert.That(q.Balle.Total, Is.EqualTo(duree).Within(1e-6));
                        Assert.That(q.Possession, Is.EqualTo(m.G.Pt[i]).Within(1e-6), "possession = temps du moteur");
                        Assert.That(q.Buts, Is.EqualTo(m.G.Sc[i]).Or.EqualTo(m.G.Sc[i] - 1), "buts (une manche sans fin donne un but sans événement)");
                        Assert.That(q.Cadres, Is.LessThanOrEqualTo(q.Tirs));
                        Assert.That(q.Buts, Is.LessThanOrEqualTo(q.Cadres));
                        Assert.That(q.PartASec, Is.InRange(0, 1)); Assert.That(q.BoostMoy, Is.InRange(0, 100));
                        Assert.That(q.PartSansCouverture, Is.InRange(0, 1));
                        Assert.That(q.Carte.Total, Is.EqualTo(a.De(i).Sum(j => j.Temps)).Within(1e-6));
                    }
                    Assert.That(a.Eq[0].DuelsG, Is.EqualTo(a.Eq[1].DuelsP), "chaque duel a un gagnant et un perdant");
                    Assert.That(a.Eq[0].Buts, Is.EqualTo(a.De(0).Sum(j => j.Buts)));
                    foreach (var j in a.Joueurs)
                    {
                        Coherente(j.Carte);
                        Assert.That(j.Pid, Is.Not.Null, j.Nom);
                        Assert.That(j.Temps, Is.LessThanOrEqualTo(duree + 1e-6));
                        Assert.That(j.PartDernier + j.PartAttaque, Is.LessThanOrEqualTo(2));
                    }
                    // le dernier défenseur : une voiture par instant et par équipe
                    for (int i = 0; i < 2; i++) Assert.That(a.De(i).Sum(j => j.DernierDef), Is.LessThanOrEqualTo(duree + 1e-6));
                    Assert.That(a.Lecons.Count, Is.EqualTo(3));
                    Assert.That(a.Lecons.Select(l => l.K).Distinct().Count(), Is.EqualTo(3));
                }
                var s = Analyse.DeSerie(r);
                Assert.That(s.Manches, Is.EqualTo(r.Manches.Count));
                Assert.That(s.Eq[0].Buts + s.Eq[1].Buts, Is.LessThanOrEqualTo(r.Manches.Sum(m => m.G.Sc[0] + m.G.Sc[1])));
                Assert.That(s.Lecons.Count, Is.EqualTo(3));
                Assert.That(s.Joueurs.Select(j => j.Cote + j.Pid).Distinct().Count(), Is.EqualTo(s.Joueurs.Count), "un joueur, une ligne sur la série");
                Coherente(s.Eq[0].Carte);
            }
            Assert.That(series, Is.GreaterThan(3));
        }

        /// <summary>
        /// Une seule source de vérité pour le score d'une manche : « Pourquoi ce résultat » et « Analyse du match » lisent g.Sc,
        /// l'analyse de la manche reprend ce score, et les buts du fil d'événements le recomptent à l'identique.
        /// </summary>
        [Test]
        public void ScoreDesManchesUnique()
        {
            var c = Nouvelle(23); int g = 0, manches = 0;
            while (c.S.Season == 1 && g++ < 2000 && manches < 40)
            {
                if (c.UserMatch() == null) { c.Advance(); continue; }
                var r = c.SimRest(); int wa = 0, wb = 0;
                foreach (var m in r.Manches)
                {
                    manches++;
                    var a = Analyse.DeManche(m.G, m.Evs);
                    Assert.That((a.Sa, a.Sb), Is.EqualTo((m.G.Sc[0], m.G.Sc[1])));
                    var buts = m.Evs.Where(e => e.Kind == "goal").ToList();
                    Assert.That(buts.Count(e => e.Goal == 0), Is.EqualTo(m.G.Sc[0]), "buts bleus du fil");
                    Assert.That(buts.Count(e => e.Goal == 1), Is.EqualTo(m.G.Sc[1]), "buts orange du fil");
                    if (m.G.Sc[0] > m.G.Sc[1]) wa++; else wb++;
                }
                Assert.That((wa, wb), Is.EqualTo((r.Wa, r.Wb)));
                var s = Analyse.DeSerie(r);
                Assert.That((s.Sa, s.Sb), Is.EqualTo((r.Wa, r.Wb)));
            }
            Assert.That(manches, Is.GreaterThan(5));
        }

        /// <summary>Les enseignements ont leurs textes dans les deux langues (« bon » et « mal »).</summary>
        [Test]
        public void EnseignementsTraduits()
        {
            string Lire(string f) => File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "Langues", f));
            var fr = JsonNoeud.Lire(Lire("unity-fr.json")).Objet; var en = JsonNoeud.Lire(Lire("unity-en.json")).Objet;
            var c = Nouvelle(11); var cles = new HashSet<string>(); int g = 0;
            while (c.S.Season == 1 && g++ < 2000)
            {
                if (c.UserMatch() == null) { c.Advance(); continue; }
                var r = c.SimRest();
                foreach (var m in r.Manches) foreach (var l in Analyse.Constats(Analyse.DeManche(m.G, m.Evs))) cles.Add(l.K);
            }
            Assert.That(cles.Count, Is.GreaterThanOrEqualTo(8));
            foreach (var k in cles)
                foreach (var s in new[] { "bon", "mal" })
                {
                    Assert.That(fr.Get($"u.an.l.{k}.{s}"), Is.Not.Null, $"u.an.l.{k}.{s} (fr)");
                    Assert.That(en.Get($"u.an.l.{k}.{s}"), Is.Not.Null, $"u.an.l.{k}.{s} (en)");
                }
        }

        /// <summary>Analyser chaque manche et faire un rapport avant chaque série ne change aucun résultat (même graine, même saison).</summary>
        [TestCase(11), TestCase(987654)]
        public void RienNeChangeLesResultats(long graine)
        {
            List<string> Jouer(bool analyser)
            {
                var c = Nouvelle(graine); var res = new List<string>(); int g = 0;
                while (c.S.Season == 1 && g++ < 2000)
                {
                    var m = c.UserMatch();
                    if (m == null) { c.Advance(); continue; }
                    if (analyser) { var o = c.Team(m.A == c.S.User ? m.B : m.A); c.Rapport(o); c.Rapport(o); }
                    var r = c.SimRest();
                    if (analyser) { Analyse.DeSerie(r); foreach (var x in r.Manches) Analyse.DeManche(x.G, x.Evs); }
                    res.Add(string.Join(",", r.Manches.Select(x => x.G.Sc[0] + "-" + x.G.Sc[1])));
                }
                res.Add(c.S.Seed + "|" + c.S.Budget);
                return res;
            }
            Assert.That(Jouer(true), Is.EqualTo(Jouer(false)));
        }

        /// <summary>Un meilleur analyste donne un rapport plus fiable : attributs estimés plus justes, style mieux lu.</summary>
        [Test]
        public void MeilleurAnalystePlusFiable()
        {
            (double err, double style, double fiab) Mesure(int niveau)
            {
                var c = Nouvelle(4242); var u = c.U();
                c.S.Staff["sx"] = new Staff { Id = "sx", Name = "Test", Role = "analyst", Skill = niveau, Team = u.Id };
                u.Staff.Analyst = "sx";
                double e = 0, s = 0, f = 0; int n = 0;
                foreach (var o in c.S.Teams.Valeurs().Where(t => t.Id != u.Id))
                {
                    var r = c.Rapport(o);
                    var ps = o.Starters.Select(id => c.Pl(id)).Where(p => p != null).ToList();
                    if (ps.Count == 0) continue;
                    foreach (var k in Carriere.Carriere.RAP_ATTR) e += Math.Abs(r.Estimes[k] - ps.Average(p => p.A[Attr.Indice(k)]));
                    s += (r.StyleJuste ? 1 : 0) + (r.IntensiteJuste ? 1 : 0); f += r.Fiabilite; n++;
                    Assert.That(r.Fiabilite, Is.InRange(5, 97));
                    Assert.That(r.Faibles.Count, Is.EqualTo(2));
                    Assert.That(ps.Any(p => p.Id == r.Dangereux));
                    Assert.That(r.Reco.Count, Is.LessThanOrEqualTo(2));
                    Assert.That(r.Reco.Select(x => x.K).Distinct().Count(), Is.EqualTo(r.Reco.Count));
                }
                return (e / (6.0 * n), s / (2.0 * n), f / n);
            }
            var faible = Mesure(3); var fort = Mesure(20);
            TestContext.WriteLine($"analyste 3 : erreur {faible.err:0.00}, lecture {faible.style:P0}, fiabilité {faible.fiab:0} ; analyste 20 : erreur {fort.err:0.00}, lecture {fort.style:P0}, fiabilité {fort.fiab:0}");
            Assert.That(fort.fiab, Is.GreaterThan(faible.fiab + 20));
            Assert.That(fort.err, Is.LessThan(faible.err * .8));
            Assert.That(fort.style, Is.GreaterThan(faible.style));
        }

        /// <summary>Le rapport ne change pas dans la semaine, et « Appliquer » met la tactique du club aux réglages conseillés.</summary>
        [Test]
        public void RapportStableEtApplicable()
        {
            var c = Nouvelle(11); int g = 0;
            while (c.UserMatch() == null && g++ < 200) c.Advance();
            var m = c.UserMatch(); Assert.That(m, Is.Not.Null);
            var o = c.Team(m.A == c.S.User ? m.B : m.A);
            var u = c.U(); u.Tac = new Tactique { Tempo = 1, Press = 1, Boost = 1, Demo = 1, Style = "mix", Kick = "std" };
            var r1 = c.Rapport(o); var r2 = c.Rapport(o);
            Assert.That(r2.Style, Is.EqualTo(r1.Style)); Assert.That(r2.Dangereux, Is.EqualTo(r1.Dangereux));
            Assert.That(r2.Estimes["def"], Is.EqualTo(r1.Estimes["def"]));
            Assert.That(r1.Reco.Count, Is.GreaterThan(0));
            c.AppliquerReco(r1);
            foreach (var x in r1.Reco) Assert.That(Carriere.Carriere.ValeurTactique(u.Tac, x.K), Is.EqualTo(x.V));
            Assert.That(c.Rapport(o).Reco.Count, Is.EqualTo(0), "plus rien à changer une fois appliqué");
        }
    }
}
