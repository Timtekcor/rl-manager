using System;
using System.Collections.Generic;
using System.Linq;
using Kickdrive.Coeur.Carriere;
using Kickdrive.Coeur.Commun;
using Kickdrive.Coeur.Moteur;
using NUnit.Framework;

namespace Kickdrive.Coeur.Tests
{
    /// <summary>P15 · direct interactif (#421) : élan, moments clés, temps morts, consignes, recadrage, « moments clés seulement »,
    /// simulation instantanée identique à SimRest, sauvegarde inchangée. Règles : docs/GDD.md § 4 bis.</summary>
    public class DirectInteractifTests
    {
        static Carriere.Carriere Nouvelle(long graine, int rang = 7)
        {
            var c = new Carriere.Carriere(graine);
            c.NewWorld();
            var eq = TriJs.Trier(c.S.Teams.Valeurs().Where(t => t.Region == "EU").ToList(), (a, b) => b.Rep - a.Rep)[rang];
            c.StartCareer(eq.Id, new OptionsCarriere { Man = "Test" });
            return c;
        }

        /// <summary>Votre équipe et l'équipe d'Europe la plus proche en niveau (manches équilibrées).</summary>
        static (Equipe u, Equipe o) Duel(Carriere.Carriere c)
        {
            var u = c.U(); int nu = c.M.TeamOvr(u);
            var o = c.S.Teams.Valeurs().Where(t => t.Region == "EU" && t.Id != u.Id).OrderBy(t => Math.Abs(c.M.TeamOvr(t) - nu)).ThenBy(t => t.Id, StringComparer.Ordinal).First();
            return (u, o);
        }

        /// <summary>Une manche jouée sans PostGame (rien ne change chez les joueurs), avec le bord du terrain.
        /// decide(bord) est appelé après chaque pas ; il rend true quand il a pris sa décision (une seule fois).</summary>
        static (Manche g, BordTerrain b, bool decide) Jouer(MoteurMatch m, Equipe u, Equipe o, long graine, Func<BordTerrain, bool> decide, bool moments = false)
        {
            m.H.Graine = graine;
            var g = m.NouvelleManche(u, o, new ContexteMatch());
            var b = new BordTerrain(g);
            int vus = 0;
            if (moments) b.PeutMoment = () => vus++ < 1;
            bool fait = false;
            while (!g.Done)
            {
                b.Ignorer();
                var e = g.Step(); b.Apres(e);
                if (!fait && decide != null && decide(b)) fait = true;
            }
            return (g, b, fait);
        }

        static bool Situation(BordTerrain b) => b.G.T >= 120 && b.G.T <= 210 && b.G.Sc[0] - b.G.Sc[1] == -1;

        static double Ecart(MoteurMatch m, Equipe u, Equipe o, int n, Func<BordTerrain, bool> situation, Func<BordTerrain, bool> decision, out int vues)
        {
            var t = u.Tac; var tac0 = new Tactique { Style = t.Style, Kick = t.Kick, Tempo = t.Tempo, Press = t.Press, Boost = t.Boost, Demo = t.Demo };
            int k = 0, gA = 0, gB = 0; vues = 0;
            for (long s = 1; k < n && s < 100000; s++)
            {
                var a = Jouer(m, u, o, s * 7919, situation);
                vues++;
                if (!a.decide) continue;
                k++; if (a.g.Sc[0] > a.g.Sc[1]) gA++;
                var b = Jouer(m, u, o, s * 7919, x => situation(x) && decision(x));
                Assert.That(b.decide, Is.True);
                u.Tac = new Tactique { Style = tac0.Style, Kick = tac0.Kick, Tempo = tac0.Tempo, Press = tac0.Press, Boost = tac0.Boost, Demo = tac0.Demo };
                if (b.g.Sc[0] > b.g.Sc[1]) gB++;
            }
            Assert.That(k, Is.EqualTo(n));
            return (gB - gA) / (double)n;
        }

        [TestCase(11), TestCase(4242)]
        public void TempsMortMesurableEtBorne(long graine)
        {
            var c = Nouvelle(graine); var (u, o) = Duel(c);
            // situation visée : mené d'un but entre 3:00 et 1:30 du terme, on pousse
            double pousser = Ecart(c.M, u, o, 1000, Situation, b => b.TempsMort("pousser", u.Tac, out _, out _) != null, out int vues);
            // situation visée : devant d'un but dans la dernière minute et demie, on calme le jeu
            double calmer = Ecart(c.M, u, o, 1000, b => b.G.T >= 210 && b.G.T <= 270 && b.G.Sc[0] - b.G.Sc[1] == 1, b => b.TempsMort("calmer", u.Tac, out _, out _) != null, out _);
            double plan = Ecart(c.M, u, o, 1000, Situation, b => b.TempsMort("plan", u.Tac, out _, out _) != null, out _);
            TestContext.WriteLine($"graine {graine} ({vues} manches) : pousser {pousser:P1}, calmer {calmer:P1}, plan {plan:P1}");
            Assert.That(pousser, Is.InRange(.03, .08), "pousser quand on est mené");
            Assert.That(plan, Is.InRange(.02, .08), "changer le plan quand on est mené");
            Assert.That(calmer, Is.InRange(0.0, .08), "calmer quand on mène");
        }

        [Test]
        public void SansDecisionLeMatchNeBougePas()
        {
            var c = Nouvelle(11); var (u, o) = Duel(c); var m = c.M;
            for (long s = 1; s <= 150; s++)
            {
                m.H.Graine = s * 31; var g1 = m.NouvelleManche(u, o, new ContexteMatch()); var e1 = new List<string>();
                while (!g1.Done) e1.Add(g1.Step().Txt);
                long fin1 = m.H.Graine;
                var r = Jouer(m, u, o, s * 31, null, true);
                Assert.That(r.g.Sc, Is.EqualTo(g1.Sc));
                Assert.That(r.b.Evs.Select(e => e.Txt), Is.EqualTo(e1));
                Assert.That(m.H.Graine, Is.EqualTo(fin1), "le bord du terrain ne tire rien");
            }
        }

        [Test]
        public void ElanSuitLesEvenements()
        {
            var el = new Elan();
            el.Ajouter(new Evenement { Kind = "goal", Goal = 0, Side = 0, T = 10, Dur = 3 });
            Assert.That(el.V, Is.EqualTo(40).Within(1e-9));
            el.Ajouter(new Evenement { Kind = "kick", Side = 1, T = 43, Dur = 0 });
            Assert.That(el.V, Is.LessThan(40 * Math.Exp(-1) + 1e-9).And.GreaterThan(0), "l'élan retombe");
            for (int i = 0; i < 10; i++) el.Ajouter(new Evenement { Kind = "goal", Goal = 1, Side = 1, T = 50 + i, Dur = 1 });
            Assert.That(el.V, Is.EqualTo(-100), "borné à −100");
            Assert.That(el.Bascule(40), Is.LessThan(-100), "la bascule mesure l'écart avec le haut de la fenêtre");

            // sur de vraies manches : l'élan penche du côté de qui marque
            var c = Nouvelle(4242); var (u, o) = Duel(c);
            int pour = 0, buts = 0;
            for (long s = 1; s <= 200; s++)
            {
                var r = Jouer(c.M, u, o, s * 13, null);
                var e = r.b.Evs; var h = r.b.Elan.Histo;
                for (int i = 1; i < e.Count; i++) if (e[i].Kind == "goal") { buts++; if ((h[i].V > h[i - 1].V) == (e[i].Goal == 0)) pour++; }
                Assert.That(h.All(x => Math.Abs(x.V) <= 100));
            }
            Assert.That(pour, Is.EqualTo(buts));
        }

        [TestCase(11), TestCase(4242), TestCase(2027)]
        public void MomentsClesAvecMesure(long graine)
        {
            var c = Nouvelle(graine);
            int series = 0, moments = 0, max = 0, g = 0, decisions = 0;
            while (c.S.Season == 1 && g++ < 3000)
            {
                if (c.UserMatch() == null) { c.Advance(); continue; }
                var d = new SerieDirecte(c);
                int n0 = 0;
                while (!d.Finie)
                {
                    d.Commencer();
                    int vus = 0;
                    while (d.Pas() != null)
                        if (d.Moment != null)
                        {
                            var m = d.Moment; vus++; n0++;
                            Assert.That(Math.Abs(m.Elan), Is.GreaterThanOrEqualTo(BordTerrain.SEUIL));
                            Assert.That(m.Choix.Count, Is.InRange(2, 3));
                            Assert.That(m.Choix.Last(), Is.EqualTo("laisser"));
                            Assert.That(d.Repondre(m.Choix[n0 % m.Choix.Count]), Is.Not.Null); decisions++;
                        }
                    Assert.That(vus, Is.LessThanOrEqualTo(1), "au plus un moment clé par manche");
                    d.FinirManche();
                }
                d.Terminer();
                series++; moments += n0; max = Math.Max(max, n0);
            }
            double moy = moments / (double)series;
            TestContext.WriteLine($"graine {graine} : {series} séries, {moments} moments clés ({moy:0.00} par série, max {max})");
            Assert.That(max, Is.LessThanOrEqualTo(SerieDirecte.MOMENTS_MAX));
            Assert.That(moy, Is.InRange(.3, 1.6));
        }

        [TestCase(11), TestCase(4242), TestCase(2027)]
        public void SimulationInstantaneeIdentiqueASimRest(long graine)
        {
            var a = Nouvelle(graine); var b = Nouvelle(graine);
            int g = 0;
            while (g++ < 200 && (a.UserMatch() == null || (a.S.Event.N ?? 3) != 3)) { if (a.UserMatch() != null) { a.SimRest(); b.SimRest(); } else { a.Advance(); b.Advance(); } }
            Assert.That(a.UserMatch(), Is.Not.Null);
            var r1 = a.SimRest();
            var d = new SerieDirecte(b);
            d.SimulerFin();
            var r2 = d.Terminer();
            Assert.That(r2.Manches.Select(x => x.G.Sc[0] + "-" + x.G.Sc[1]), Is.EqualTo(r1.Manches.Select(x => x.G.Sc[0] + "-" + x.G.Sc[1])));
            Assert.That(r2.Manches.Select(x => x.Evs.Count), Is.EqualTo(r1.Manches.Select(x => x.Evs.Count)));
            Assert.That(r2.Decisions, Is.Empty);
            Assert.That(d.MomentsVus, Is.EqualTo(0));
        }

        [Test]
        public void SauvegardeInchangee()
        {
            // même partie, série simulée sans décision : mêmes clés de sauvegarde attendues
            var t = Nouvelle(11);
            int g = 0;
            while (t.UserMatch() == null && g++ < 200) t.Advance();
            var dt = new SerieDirecte(t); dt.SimulerFin(); dt.Terminer();
            var cles0 = Sauvegarde.EnJson(t.S).Cles.OrderBy(x => x, StringComparer.Ordinal).ToList();
            var c = Nouvelle(11);
            g = 0;
            while (c.UserMatch() == null && g++ < 200) c.Advance();
            var d = new SerieDirecte(c);
            d.Consigne(d.U.Starters[0], "def");
            d.Commencer();
            for (int i = 0; i < 40; i++) d.Pas();
            Assert.That(d.TempsMort("pousser"), Is.Not.Null);
            Assert.That(d.TempsMort("calmer"), Is.Null, "un seul temps mort par manche");
            Assert.That(d.Recadrer(d.U.Starters[1]), Is.Not.Null);
            d.SimulerFin();
            var r = d.Terminer();
            Assert.That(r.Decisions.Count, Is.GreaterThanOrEqualTo(2));
            Assert.That(r.Decisions.All(x => x.Finie));
            var texte = Sauvegarde.Ecrire(c.S);
            var cles = Sauvegarde.EnJson(c.S).Cles.OrderBy(x => x, StringComparer.Ordinal).ToList();
            Assert.That(cles, Is.EqualTo(cles0), "aucune clé de sauvegarde nouvelle");
            Assert.That(texte, Does.Not.Contain("\"elan\"").And.Not.Contain("\"decisions\""));
            Assert.That(Sauvegarde.Ecrire(Sauvegarde.Lire(texte)), Is.EqualTo(texte));
        }

        static Caractere Car(int sf, int ego = 10, int pro = 10, int lead = 8) => new Caractere { SangFroid = sf, Ego = ego, Pro = pro, Leadership = lead, Ambition = 10, Loyaute = 10 };

        [Test]
        public void LeCaractereDecideDeLaReaction()
        {
            var c = Nouvelle(11); var (u, o) = Duel(c); var m = c.M;
            m.H.Graine = 99;
            var g = m.NouvelleManche(u, o, new ContexteMatch());
            for (int i = 0; i < 10; i++) g.Step();
            var x0 = g.S[0].Pl[0]; var x1 = g.S[0].Pl[1];
            var b = new BordTerrain(g, null, p => p == x0.P ? Car(4) : Car(15));
            double a0 = x0.A[Attr.Tir], a1 = x1.A[Attr.Tir], mor = x0.P.Mor;
            Assert.That(b.Recadrer(x0.P.Id), Is.EqualTo("mal"), "faible maîtrise de soi : il prend mal le recadrage");
            Assert.That(b.Recadrer(x1.P.Id), Is.EqualTo("bien"));
            Assert.That(x0.A[Attr.Tir], Is.LessThan(a0));
            Assert.That(x1.A[Attr.Tir], Is.GreaterThan(a1));
            Assert.That(x0.P.Mor, Is.LessThan(mor));
            x0.P.Mor = mor;
            Assert.That(b.Recadrer(x1.P.Id), Is.Null, "un recadrage par joueur et par manche");
            Assert.That(b.Reaction(x0.P, "pousser"), Is.LessThan(0), "un nerveux s'emballe quand on pousse");
            Assert.That(b.Reaction(x0.P, "calmer"), Is.GreaterThan(b.Reaction(x1.P, "calmer")), "calmer aide surtout les nerveux");
            // l'effet s'arrête : attributs du jour rendus à l'identique
            while (!g.Done && g.T < 300) b.Apres(g.Step());
            if (!g.Done) { Assert.That(x0.A[Attr.Tir], Is.EqualTo(a0)); Assert.That(x1.A[Attr.Tir], Is.EqualTo(a1)); }
        }

        [Test]
        public void ConsigneAUnJoueur()
        {
            var c = Nouvelle(4242); var (u, o) = Duel(c); var m = c.M;
            var b0 = new BordTerrain(m.NouvelleManche(u, o, new ContexteMatch()), null, p => Car(10, ego: 17, pro: 8));
            var fi = b0.G.S[0].Pl[0];
            Assert.That(b0.Adhesion(fi.P, "def", "FI"), Is.LessThan(b0.Adhesion(fi.P, "def", "AN")));
            Assert.That(b0.Consigne(fi.P.Id, "def"), Is.EqualTo("mal").Or.EqualTo("moyen"));
            // rester en défense : moins de tirs et plus d'arrêts pour ce joueur, sur 600 manches
            string pid = u.Starters[0];
            int tirsL = 0, tirsD = 0, arrL = 0, arrD = 0;
            for (long s = 1; s <= 600; s++)
            {
                var l = Jouer(m, u, o, s * 17, null).g.S[0].Pl.First(x => x.P.Id == pid);
                tirsL += l.St.Sh; arrL += l.St.Sv;
                m.H.Graine = s * 17;
                var g = m.NouvelleManche(u, o, new ContexteMatch());
                var bd = new BordTerrain(g, new Dictionary<string, string> { [pid] = "def" });
                while (!g.Done) bd.Apres(g.Step());
                var x = g.S[0].Pl.First(y => y.P.Id == pid); tirsD += x.St.Sh; arrD += x.St.Sv;
            }
            TestContext.WriteLine($"tirs {tirsL} → {tirsD}, arrêts {arrL} → {arrD}");
            Assert.That(tirsD, Is.LessThan(tirsL * .85));
            Assert.That(arrD, Is.GreaterThan(arrL * 1.1));
        }

        [Test]
        public void MomentsClesSeulementEtVerdict()
        {
            var c = Nouvelle(11);
            int g = 0; while (c.UserMatch() == null && g++ < 200) c.Advance();
            var d = new SerieDirecte(c);
            d.Commencer();
            int sauts = 0;
            while (d.G != null && !d.G.Done && sauts++ < 200)
            {
                var l = d.Sauter();
                if (d.Moment != null) { d.Repondre("laisser"); continue; }
                if (l.Count == 0) break;
                var e = l.Last();
                Assert.That(e.Kind == "goal" || e.Ot || d.G.Done, Is.True);
            }
            Assert.That(d.G.Done);
            d.FinirManche();
            var dec = new DecisionDirect { A = 1, B = 2, Finie = true, Gagnee = true };
            Assert.That(dec.Verdict, Is.EqualTo("renverse"));
            dec.Gagnee = false; Assert.That(dec.Verdict, Is.EqualTo("pas_suffi"));
            dec.A = 2; dec.B = 1; Assert.That(dec.Verdict, Is.EqualTo("rate"));
        }
    }
}
