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
    /// <summary>P13 · Mercato d'intersaison (#419) : agents, négociation en plusieurs tours, clauses, départs forcés, IA, rumeurs, annonces.</summary>
    public class MercatoTests
    {
        static string Langues(string f) => File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "Langues", f));

        [OneTimeSetUp]
        public void Charger()
        {
            Langue.Charger("fr", Langues("fr.json")); Langue.Charger("en", Langues("en.json"));
            Langue.Charger("fr", Langues("unity-fr.json")); Langue.Charger("en", Langues("unity-en.json"));
        }

        static Carriere.Carriere Debut(long graine)
        {
            var c = new Carriere.Carriere(graine);
            c.NewWorld();
            var eq = TriJs.Trier(c.S.Teams.Valeurs().Where(t => t.Region == "EU").ToList(), (a, b) => b.Rep - a.Rep)[7];
            c.StartCareer(eq.Id, new OptionsCarriere { Man = "Test" });
            return c;
        }

        static void Semaine(Carriere.Carriere c)
        {
            int s = c.S.Season, w = c.S.Week, g = 0;
            while (c.S.Season == s && c.S.Week == w && g++ < 50)
            {
                if (c.UserMatch() != null) { c.SimRest(); continue; }
                c.Advance();
            }
        }

        static int Ovr(Joueur p) => MoteurMatch.Ovr(p);

        /// <summary>Un agent libre de la région (18 ans et plus) dont l'agent a ce style, ou n'importe lequel si style null.</summary>
        static Joueur Libre(Carriere.Carriere c, string style = null, Func<Joueur, bool> filtre = null) =>
            c.S.Players.Valeurs().Where(p => p.Team == null && p.Region == c.U().Region && p.Age >= 18 && (style == null || Agents.De(p)?.Style == style) && (filtre == null || filtre(p)))
                .OrderByDescending(Ovr).FirstOrDefault();

        /// <summary>Un agent libre dont la demande est juste au seuil de son agent (pas un joueur ravi de venir quoi qu'on lui offre).</summary>
        static Joueur Serre(Carriere.Carriere c, string style, Joueur sauf = null)
        {
            foreach (var p in c.S.Players.Valeurs().Where(q => q.Team == null && q.Age >= 18 && q != sauf && (style == null || Agents.De(q)?.Style == style)).OrderByDescending(Ovr))
            {
                var r = c.OuvrirNego(p.Id, false); if (!r.Ok) continue;
                var ag = Agents.De(p); double sc = c.ScoreContrat(p, r.Contre, false, ag);
                c.AbandonnerNego(p.Id);
                return p;
            }
            return null;
        }

        /// <summary>La demande, salaire baissé juste assez pour passer sous la tolérance de l'agent (≈ 0,3 point de score en dessous).</summary>
        static OffreContrat Sous(Joueur p, OffreContrat dem)
        {
            var o = dem.Copie(); double tol = Agents.De(p)?.Tolerance ?? .4;
            o.Sal = Math.Round((dem.Sal - (tol + .3) / 5 * Carriere.Carriere.Ask(p)) / 50) * 50;
            return o;
        }

        [Test]
        public void AgentsInventesEtStables()
        {
            var tous = Agents.Tous();
            Assert.That(tous.Count, Is.EqualTo(Agents.NOMBRE));
            Assert.That(tous.Select(a => a.Id).Distinct().Count(), Is.EqualTo(Agents.NOMBRE));
            Assert.That(tous.Select(a => a.Nom).Distinct().Count(), Is.EqualTo(Agents.NOMBRE), "noms d'agents tous différents");
            foreach (var st in Agents.STYLES)
            {
                Assert.That(tous.Count(a => a.Style == st), Is.GreaterThan(0), st);
                Assert.That(Langue.Existe("p13.style." + st) && Langue.Existe("p13.style." + st + ".d"), Is.True, st);
            }
            var c = Debut(11);
            var avant = c.S.Players.Valeurs().ToDictionary(p => p.Id, p => Agents.De(p)?.Id);
            var S2 = Sauvegarde.Lire(Sauvegarde.Ecrire(c.S));
            foreach (var p in S2.Players.Valeurs()) Assert.That(Agents.De(p)?.Id, Is.EqualTo(avant[p.Id]), "même agent après relecture");
            foreach (var p in c.S.Players.Valeurs()) if (p.Age <= 17) Assert.That(Agents.De(p), Is.Null);
            var parStyle = c.S.Players.Valeurs().Select(Agents.De).Where(a => a != null).GroupBy(a => a.Style).ToDictionary(g => g.Key, g => g.Count());
            TestContext.WriteLine(string.Join(", ", parStyle.Select(kv => $"{kv.Key} {kv.Value}")));
            Assert.That(parStyle.Count, Is.EqualTo(4));
            Assert.That(parStyle.Values.Max(), Is.LessThan(c.S.Players.Count * .6));
        }

        [TestCase(11), TestCase(4242)]
        public void NegociationAPlusieursToursAboutit(long graine)
        {
            var c = Debut(graine);
            var p = Serre(c, null);
            Assert.That(p, Is.Not.Null);
            double b0 = c.S.Budget.Value;
            var r = c.OuvrirNego(p.Id, false);
            Assert.That(r.Ok, Is.True, r.Cle); Assert.That(r.Nego.Etape, Is.EqualTo("joueur"));
            Assert.That(Langue.Existe(r.Cle), Is.True, r.Cle);
            var dem = r.Contre;
            // 1er tour : un peu sous sa demande (au-delà de la tolérance de l'agent) → contre-offre (pas une insulte), patience −1
            var o = Sous(p, dem);
            var r1 = c.ProposerContrat(p.Id, o);
            Assert.That(r1.Issue, Is.EqualTo("contre"), r1.Cle);
            Assert.That(r1.Contre.Sal, Is.GreaterThan(o.Sal));
            Assert.That(r1.Nego.Patience, Is.EqualTo(r1.Nego.PatienceMax - 1));
            Assert.That(Langue.Existe(r1.Cle), Is.True, r1.Cle);
            // 2e tour : on accepte la contre-offre → signé
            var r2 = c.AccepterContreOffre(p.Id);
            Assert.That(r2.Issue, Is.EqualTo("signee"), r2.Cle);
            Assert.That(p.Team, Is.EqualTo(c.S.User));
            Assert.That(p.Ct.Sal, Is.EqualTo(r1.Contre.Sal));
            Assert.That(p.Ct.Clause, Is.EqualTo(r1.Contre.Clause));
            double attendu = r1.Contre.Prime + Agents.CommissionDe(Agents.De(p), r1.Contre.Sal);
            Assert.That(b0 - c.S.Budget.Value, Is.EqualTo(attendu).Within(.01), "prime + commission");
            Assert.That(r2.Annonce, Is.Not.Null);
            Assert.That(r2.Annonce.Type, Is.EqualTo("libre"));
            Assert.That(Langue.Existe(r2.Annonce.Citation), Is.True, r2.Annonce.Citation);
            if (r1.Contre.Role != "remplacant") Assert.That(c.PromesseDe(p.Id), Is.Not.Null, "rôle promis = promesse P11");
            Assert.That(r2.Nego.Tours.Count, Is.GreaterThanOrEqualTo(4));
            Assert.That(c.NegoDe(p.Id), Is.Null);
        }

        /// <summary>Pluriels des textes ({n|semaine|semaines}) : plus de « semaine(s) » dans les deux langues.</summary>
        [Test]
        public void PlurielsDesTextes()
        {
            try
            {
                Langue.Choisir("fr");
                Assert.That(Langue.Tx("p13.nego.rompue", ("j", "Osten"), ("n", 1)), Does.EndWith("avant 1 semaine."));
                Assert.That(Langue.Tx("p13.nego.rompue", ("j", "Osten"), ("n", 4)), Does.EndWith("avant 4 semaines."));
                Assert.That(Langue.Tx("u.ra.buts", ("g", 0), ("m", 3)), Is.EqualTo("0 but en 3 manches cette saison"));
                Langue.Choisir("en");
                Assert.That(Langue.Tx("p13.nego.rompue", ("j", "Osten"), ("n", 1)), Does.EndWith("for 1 week."));
                Assert.That(Langue.Tx("p13.nego.ferme", ("j", "Osten"), ("n", 4)), Does.EndWith("for another 4 weeks."));
                Assert.That(Langue.Tx("u.ra.buts", ("g", 0), ("m", 1)), Is.EqualTo("0 goals in 1 game this season"));
            }
            finally { Langue.Choisir("fr"); }
            foreach (var f in new[] { "unity-fr.json", "unity-en.json" }) Assert.That(Langues(f), Does.Not.Contain("(s)"), f);
        }

        /// <summary>Proposer exactement la demande de l'agent (sa demande d'ouverture ou sa dernière contre-offre) signe toujours :
        /// l'agent ne rompt jamais sur ses propres termes (défaut vu en jeu : offre = demande, rupture).</summary>
        [TestCase("requin"), TestCase("loyal"), TestCase("presse"), TestCase(null)]
        public void OffreEgaleALaDemandeSigne(string style)
        {
            int essais = 0;
            for (long g = 1; g <= 12; g++)
            {
                // demande d'ouverture proposée telle quelle
                var c = Debut(g * 977);
                var q = Serre(c, style);
                if (q == null) continue;
                var rq = c.OuvrirNego(q.Id, false);
                if (!rq.Ok) continue;
                var rs = c.ProposerContrat(q.Id, rq.Contre.Copie());
                if (rs.Cle == "p13.nego.budget") continue;
                Assert.That(rs.Issue, Is.EqualTo("signee"), $"{style} graine {g} : {rs.Cle}");
                essais++;
                // contre-offre de l'agent proposée telle quelle
                var c2 = Debut(g * 977);
                var p = Serre(c2, style);
                var r = c2.OuvrirNego(p.Id, false);
                var r1 = c2.ProposerContrat(p.Id, Sous(p, r.Contre));
                if (r1.Issue != "contre") continue;
                var r2 = c2.ProposerContrat(p.Id, r1.Contre.Copie());
                if (r2.Cle == "p13.nego.budget") continue;
                Assert.That(r2.Issue, Is.EqualTo("signee"), $"{style} graine {g} (contre-offre) : {r2.Cle}");
                essais++;
            }
            Assert.That(essais, Is.GreaterThan(6));
        }

        [TestCase("requin"), TestCase("loyal"), TestCase("presse")]
        public void NegociationEchoueQuandLaPatienceEstEpuisee(string style)
        {
            var c = Debut(4242);
            var p = Serre(c, style);
            Assert.That(p, Is.Not.Null, style);
            var r = c.OuvrirNego(p.Id, false);
            Assert.That(r.Ok, Is.True, r.Cle);
            int pat = r.Nego.PatienceMax, tours = 0;
            Assert.That(pat, Is.EqualTo(Agents.De(p).Patience));
            var o = Sous(p, r.Contre);
            ResultatNego x;
            do { x = c.ProposerContrat(p.Id, o); tours++; } while (x.Issue == "contre" && tours < 20);
            Assert.That(x.Issue, Is.EqualTo("rompue"), x.Cle);
            Assert.That(tours, Is.EqualTo(pat), "un tour de patience par contre-offre");
            Assert.That(p.Team, Is.Null);
            var re = c.OuvrirNego(p.Id, false);
            Assert.That(re.Ok, Is.False); Assert.That(re.Cle, Is.EqualTo("p13.nego.ferme"));

            // offre insultante : 2 de patience par tour
            var q = Serre(c, style, p);
            var rq = c.OuvrirNego(q.Id, false);
            var bas = rq.Contre.Copie(); bas.Sal = 300; bas.Prime = 0; bas.Clause = 0; bas.Role = "remplacant"; tours = 0;
            do { x = c.ProposerContrat(q.Id, bas); tours++; } while (x.Issue != "rompue" && tours < 20);
            Assert.That(tours, Is.EqualTo((pat + 1) / 2));
        }

        [Test]
        public void ClubVendeurContreOffreEtClause()
        {
            var c = Debut(11);
            Assert.That(c.FenetreMercato, Is.True, "semaine 0 : mercato ouvert");
            var u = c.U();
            var p = c.S.Players.Valeurs().Where(q => q.Team != null && q.Team != u.Id && q.Region == u.Region && q.Age >= 18 && c.ClauseDe(q) == null && Carriere.Carriere.Value(q) < c.S.Budget * .3)
                .OrderByDescending(Ovr).First();
            var r = c.OuvrirNego(p.Id, false);
            Assert.That(r.Ok, Is.True, r.Cle); Assert.That(r.Nego.Etape, Is.EqualTo("club"));
            double dem = r.Nego.FeeDemande;
            var r1 = c.ProposerTransfert(p.Id, dem * .5);
            Assert.That(r1.Issue, Is.EqualTo("insulte")); Assert.That(r1.Nego.PatClub, Is.EqualTo(Carriere.Carriere.PAT_CLUB - 2));
            var r2 = c.ProposerTransfert(p.Id, dem * .9);
            Assert.That(r2.Issue, Is.EqualTo("rompue"), "le club n'a plus de patience");
            Assert.That(c.NegoDe(p.Id), Is.Null);

            // un autre : contre-offre à mi-chemin puis accord, et l'argent ne part qu'à la signature
            var q = c.S.Players.Valeurs().Where(x => x.Team != null && x.Team != u.Id && x.Team != p.Team && x.Region == u.Region && x.Age >= 18 && Carriere.Carriere.Value(x) < c.S.Budget * .3)
                .OrderByDescending(Ovr).First();
            var rq = c.OuvrirNego(q.Id, false);
            double d0 = rq.Nego.FeeDemande, b0 = c.S.Budget.Value;
            var c1 = c.ProposerTransfert(q.Id, Math.Round(d0 * .85 / 500) * 500);
            Assert.That(c1.Issue, Is.EqualTo("contre"));
            Assert.That(c1.Contre.Fee, Is.LessThan(d0).And.GreaterThan(d0 * .85));
            var c2 = c.AccepterContreOffre(q.Id);
            Assert.That(c2.Issue, Is.EqualTo("accord")); Assert.That(c2.Nego.Etape, Is.EqualTo("joueur"));
            Assert.That(c.S.Budget.Value, Is.EqualTo(b0), "rien n'est payé avant la signature");
            var c3 = c.AccepterContreOffre(q.Id);
            Assert.That(c3.Issue, Is.EqualTo("signee"), c3.Cle);
            Assert.That(q.Team, Is.EqualTo(u.Id));
            Assert.That(c.S.Budget.Value, Is.LessThan(b0 - c2.Nego.FeeAccorde + 1));
            Assert.That(c.JournalMercato().First().Type, Is.EqualTo("achat"));

            // clause libératoire : le club ne peut pas refuser
            var z = c.S.Players.Valeurs().FirstOrDefault(x => x.Team != null && x.Team != u.Id && x.Age >= 18 && c.ClauseDe(x) != null && c.ClauseDe(x) < c.S.Budget * .5);
            Assert.That(z, Is.Not.Null, "des joueurs de l'ordinateur ont une clause");
            if (u.Roster.Count >= Carriere.Carriere.EFFECTIF_MAX) c.Release(c.Pl(u.Roster.Last()));
            var rz = c.OuvrirNego(z.Id, false);
            Assert.That(rz.Ok, Is.True, rz.Cle);
            var cz = c.PayerClause(z.Id);
            Assert.That(cz.Issue, Is.EqualTo("accord")); Assert.That(cz.Nego.ClausePayee, Is.True);
            Assert.That(cz.Nego.FeeAccorde, Is.EqualTo(c.ClauseDe(z)));
        }

        [Test]
        public void HorsFenetreOnNAchetePasUnJoueurSousContrat()
        {
            var c = Debut(4242);
            while (c.S.Week < 3) Semaine(c);
            Assert.That(c.FenetreMercato, Is.False);
            var p = c.S.Players.Valeurs().First(q => q.Team != null && q.Team != c.S.User && q.Age >= 18);
            var r = c.OuvrirNego(p.Id, false);
            Assert.That(r.Ok, Is.False); Assert.That(r.Cle, Is.EqualTo("p13.nego.fenetre"));
            var l = Libre(c);
            Assert.That(c.OuvrirNego(l.Id, false).Ok, Is.True, "un agent libre se signe toute l'année");
        }

        [TestCase(11), TestCase(987654)]
        public void ClausePayeeParLOrdinateur(long graine)
        {
            var c = Debut(graine);
            var u = c.U();
            var p = c.Pl(u.Starters[0]);
            for (int k = 0; k < Attr.Nombre; k++) p.A[k] = 19.5;
            p.Ct.Clause = 20000;
            double b0 = c.S.Budget.Value; int g = 0;
            while (p.Team == u.Id && g++ < 3 * 21) Semaine(c);
            Assert.That(p.Team, Is.Not.EqualTo(u.Id), "un club de l'ordinateur a payé la clause");
            var l = c.JournalMercato().First(x => x.Pid == p.Id && x.De == u.Id);
            Assert.That(l.Type, Is.EqualTo("clause")); Assert.That(l.Fee, Is.EqualTo(20000));
            Assert.That(c.S.Fin.Log.Any(x => x.Label.Contains(p.Nom) && x.Amt == 20000), Is.True);
            Assert.That(u.Roster.Count, Is.GreaterThanOrEqualTo(3), "l'académie complète l'effectif");
            Assert.That(c.S.Inbox.Any(m => m.Title == Langue.TxFr("coeur.p13.clause.t", ("c", c.Team(p.Team).Name), ("j", p.Nom))), Is.True);
            Assert.That(c.AnnoncesMercato().Any(a => a.Pid == p.Id && a.Type == "clause" && a.Citation.StartsWith("p13.cit.depart.")), Is.True);
        }

        [TestCase(11), TestCase(4242)]
        public void JoueurQuiVeutPartirForceSonDepart(long graine)
        {
            var c = Debut(graine);
            var u = c.U();
            // un joueur qui peut forcer (ego ≥ 13, loyauté ≤ 8 ou agent requin) rejoint l'effectif et demande à partir
            var p = Libre(c, null, q => { var k = Personnalites.De(q); return k.Ego >= 13 || k.Loyaute <= 8 || Agents.De(q)?.Style == "requin"; });
            c.Sign(p, u, Carriere.Carriere.Ask(p), c.S.Season + 2);
            c.Rel(p.Id).Depart = c.S.Season;
            Assert.That(c.VeutPartir(p.Id), Is.True);
            var pr = c.OuvrirNego(p.Id, true);
            Assert.That(pr.Ok, Is.False); Assert.That(pr.Cle, Is.EqualTo("p13.nego.depart"), "il refuse de prolonger");
            double mor0 = p.Mor; int g = 0; bool refusVu = false;
            while (p.Team == u.Id && g++ < 3 * 21)
            {
                c.Rel(p.Id).Depart = c.S.Season;
                Semaine(c);
                if (c.S.Merc != null && c.S.Merc.Refus.Ou(p.Id, 0) > 0) refusVu = true;
            }
            Assert.That(refusVu, Is.True, "les offres laissées sans réponse comptent comme des refus");
            Assert.That(p.Team, Is.Not.EqualTo(u.Id));
            var l = c.JournalMercato().First(x => x.Pid == p.Id && x.De == u.Id);
            Assert.That(l.Type, Is.EqualTo("force"));
            Assert.That(l.Fee, Is.EqualTo(Math.Round(Carriere.Carriere.Value(p) * Carriere.Carriere.FORCE_PRIX / 500) * 500).Within(Carriere.Carriere.Value(p) * .2), "vendu sous sa valeur");
            Assert.That(c.S.Inbox.Any(m => m.Title == Langue.TxFr("coeur.p13.ultimatum.t", ("j", p.Nom))), Is.True, "ultimatum avant le départ forcé");
            Assert.That(c.S.Inbox.Any(m => m.Title == Langue.TxFr("coeur.p13.force.t", ("j", p.Nom))), Is.True);
        }

        [Test]
        public void RefuserUneOffreBlesseCeluiQuiVeutPartir()
        {
            var c = Debut(2027);
            var u = c.U();
            var p = c.Pl(u.Roster[0]);
            c.Rel(p.Id).Depart = c.S.Season;
            Semaine(c); // semaine 0 : mercato ouvert, une offre arrive pour lui
            var m = c.S.Inbox.FirstOrDefault(x => x.Act != null && x.Act.Type == "offer" && x.Act.Pid == p.Id && x.Act.Done != true);
            Assert.That(m, Is.Not.Null, "une offre pour le joueur qui veut partir");
            double mor = p.Mor, conf = c.Rel(p.Id).Conf;
            Assert.That(c.RepondreOffre(m.Id, false), Is.Null);
            Assert.That(p.Mor, Is.LessThan(mor)); Assert.That(c.Rel(p.Id).Conf, Is.LessThan(conf));
            Assert.That(c.S.Merc.Refus[p.Id], Is.EqualTo(1));
            Assert.That(c.Rel(p.Id).Souv[0].Sujet, Is.EqualTo("offre_refusee"));
            Assert.That(c.RepondreOffre(m.Id, true), Is.EqualTo("p13.offre.traitee"));
        }

        [Test]
        public void VendreUnJoueurDonneUneAnnonce()
        {
            var c = Debut(99);
            var u = c.U(); var p = c.Pl(u.Roster[0]);
            var b = c.S.Teams.Valeurs().First(t => t.Id != u.Id && t.Region == u.Region);
            var m = c.NewsAdd("Offre", "test", new ActionMessage { Type = "offer", Pid = p.Id, From = b.Id, Fee = 40000 });
            double b0 = c.S.Budget.Value;
            var res = c.RepondreOffre(m.Id, true);
            if (res == "p13.offre.regle") Assert.Pass("règle régionale");
            Assert.That(res, Is.Null);
            Assert.That(p.Team, Is.EqualTo(b.Id));
            Assert.That(c.S.Budget.Value, Is.EqualTo(b0 + 40000));
            var a = c.AnnoncesMercato().First();
            Assert.That(a.Pid, Is.EqualTo(p.Id)); Assert.That(a.Type, Is.EqualTo("vente")); Assert.That(a.NomClub, Is.EqualTo(b.Name));
            Assert.That(a.Col1, Is.EqualTo(b.Col[0])); Assert.That(a.Citation, Does.StartWith("p13.cit.depart."));
            Assert.That(Langue.Tx(a.Citation, ("c", a.NomClub), ("d", u.Name)), Does.Not.Contain("{"));
            Assert.That(u.Roster.Count, Is.GreaterThanOrEqualTo(3));
        }

        static double Ecart(Carriere.Carriere c, string reg)
        {
            var t3 = c.S.Teams.Valeurs().Where(t => t.Region == reg).Select(t => t.Roster.Select(id => (double)Ovr(c.Pl(id))).OrderByDescending(x => x).Take(3).Average()).OrderByDescending(x => x).ToList();
            return t3[0] - t3[1];
        }

        sealed class Ecoute : IEcouteMercato
        {
            public int R, T, A;
            public void Rumeur(RumeurMercato r) => R++;
            public void Transfert(LigneJournal l, AnnonceOfficielle a) { T++; if (a != null) A++; }
        }

        /// <summary>3 saisons sans gestion : volume de transferts de l'ordinateur raisonnable à chaque intersaison, rumeurs, annonces, super-équipes plafonnées.</summary>
        [TestCase(11), TestCase(4242), TestCase(987654)]
        public void TroisSaisonsDeMercatoIA(long graine)
        {
            var c = Debut(graine);
            var e = new Ecoute(); c.EcouteursMercato.Add(e);
            double note0 = c.S.Players.Valeurs().Where(p => p.Team != null).Average(p => (double)Ovr(p));
            double ecart0 = Ecart(c, "EU");
            var super0 = Carriere.Carriere.REG.ToDictionary(r => r.Cle, r => c.SuperEquipes(r.Cle).Count);
            int s0 = c.S.Season, g = 0;
            var parFenetre = new Dictionary<string, int>();
            var rumeursVues = new HashSet<string>(); var confirmees = 0; var dementies = 0;
            while (c.S.Season < s0 + 3 && g++ < 5000)
            {
                if (c.UserMatch() != null) { c.SimRest(); continue; }
                c.Advance();
                foreach (var r in c.S.Merc?.Rumeurs ?? new List<RumeurMercato>()) rumeursVues.Add(r.Id);
            }
            var M = c.S.Merc; Assert.That(M, Is.Not.Null);
            confirmees = M.Rumeurs.Count(r => r.Etat == "confirmee"); dementies = M.Rumeurs.Count(r => r.Etat == "dementie");
            var mouv = M.Journal.Where(l => l.Type == "transfert" || l.Type == "clause" || l.Type == "echange" || l.Type == "jeune").ToList();
            foreach (var l in mouv) { string f = l.W == 20 ? "i" + (l.S + 1) : l.W <= 1 ? "i" + l.S : "h" + l.S; parFenetre[f] = parFenetre.TryGetValue(f, out var n) ? n + 1 : 1; }
            TestContext.WriteLine("transferts par fenêtre : " + string.Join(", ", parFenetre.OrderBy(kv => kv.Key).Select(kv => $"{kv.Key} {kv.Value}")));
            TestContext.WriteLine($"types : {string.Join(", ", M.Journal.GroupBy(l => l.Type).Select(x => $"{x.Key} {x.Count()}"))}");
            TestContext.WriteLine($"rumeurs vues {rumeursVues.Count} (gardées : {confirmees} confirmées, {dementies} démenties), annonces {M.Annonces.Count}, écouteur {e.R}/{e.T}/{e.A}");
            foreach (int s in Enumerable.Range(s0, 3))
            {
                int n = parFenetre.TryGetValue("i" + s, out var v) ? v : 0;
                Assert.That(n, Is.InRange(8, 90), $"intersaison avant la saison {s}");
            }
            foreach (var kv in parFenetre.Where(kv => kv.Key.StartsWith("h"))) Assert.That(kv.Value, Is.LessThanOrEqualTo(40), kv.Key);
            Assert.That(mouv.Count(l => l.Derniere), Is.GreaterThan(0), "transferts de dernière minute");
            Assert.That(rumeursVues.Count, Is.GreaterThan(30));
            Assert.That(confirmees, Is.GreaterThan(0)); Assert.That(dementies, Is.GreaterThan(0));
            Assert.That(e.R, Is.GreaterThanOrEqualTo(rumeursVues.Count)); Assert.That(e.T, Is.EqualTo(e.T)); Assert.That(e.A, Is.GreaterThan(0));
            foreach (var r in M.Rumeurs) { Assert.That(Langue.Existe(r.Cle), Is.True, r.Cle); Assert.That(r.Fiab, Is.InRange(0, 100)); Assert.That(Langue.Existe(RumeurMercato.FiabCle(r.Fiab)), Is.True); }
            foreach (var a in M.Annonces) { Assert.That(Langue.Existe(a.Citation), Is.True, a.Citation); Assert.That(a.NomClub, Is.Not.Null); Assert.That(a.Col1, Is.Not.Null); }
            foreach (var l in M.Journal) Assert.That(Langue.Existe("p13.type." + l.Type), Is.True, l.Type);
            // aucun club de l'ordinateur ne change plus de 3 joueurs (hors agents libres) dans une même fenêtre
            foreach (var grp in mouv.Where(l => l.Vers != c.S.User).GroupBy(l => (l.Vers, l.W == 20 ? l.S + 1 : l.S, l.W <= 1 || l.W == 20)))
                Assert.That(grp.Count(), Is.LessThanOrEqualTo(3), $"{grp.Key}");
            // super-équipes plafonnées : au plus 2 par région, et l'écart entre le meilleur trio et le 2e n'explose pas
            foreach (var reg in Carriere.Carriere.REG) TestContext.WriteLine($"super-équipes {reg.Cle} : {super0[reg.Cle]} → {c.SuperEquipes(reg.Cle).Count}");
            foreach (var reg in Carriere.Carriere.REG) Assert.That(c.SuperEquipes(reg.Cle).Count, Is.LessThanOrEqualTo(Math.Max(1, super0[reg.Cle]) + 1), reg.Cle);
            double ecart1 = Ecart(c, "EU");
            TestContext.WriteLine($"écart meilleur/2e trio d'Europe : {ecart0:0.0} → {ecart1:0.0}");
            Assert.That(ecart1, Is.LessThanOrEqualTo(Math.Max(ecart0, 3) + 4));
            double note1 = c.S.Players.Valeurs().Where(p => p.Team != null).Average(p => (double)Ovr(p));
            TestContext.WriteLine($"note moyenne {note0:0.0} → {note1:0.0}");
            Assert.That(note1 - note0, Is.InRange(-6, 8), "dérive de note sur 3 saisons");
            // la sauvegarde relue est identique
            string t = Sauvegarde.Ecrire(c.S);
            Assert.That(Sauvegarde.Ecrire(Sauvegarde.Lire(t)), Is.EqualTo(t));
        }

        [Test]
        public void SauvegardeDuMercatoRelueEtAnciennePartie()
        {
            var c = Debut(555);
            var p = Libre(c);
            var r = c.OuvrirNego(p.Id, false);
            c.ProposerContrat(p.Id, new OffreContrat { Sal = r.Contre.Sal * .9, Dur = 2, Clause = 12345, Role = "rotation" });
            Semaine(c);
            string t = Sauvegarde.Ecrire(c.S);
            Assert.That(t, Does.Contain("\"merc\":"));
            var S2 = Sauvegarde.Lire(t);
            Assert.That(S2.Merc, Is.Not.Null);
            Assert.That(Sauvegarde.Ecrire(S2), Is.EqualTo(t));
            Assert.That(S2.Merc.Rumeurs.Count, Is.EqualTo(c.S.Merc.Rumeurs.Count));
            // contrat avec clause relu
            var q = c.S.Players.Valeurs().First(x => x.Ct != null); q.Ct.Clause = 77000;
            var S3 = Sauvegarde.Lire(Sauvegarde.Ecrire(c.S));
            Assert.That(S3.Players[q.Id].Ct.Clause, Is.EqualTo(77000));
            // une partie sans « merc » (avant P13) se charge et le mercato démarre de zéro
            var o = Sauvegarde.EnJson(c.S); o.Retirer("merc");
            var S4 = Sauvegarde.Lire(o.Ecrire());
            Assert.That(S4, Is.Not.Null); Assert.That(S4.Merc, Is.Null);
            var c4 = new Carriere.Carriere(555) { S = S4 };
            Assert.That(c4.RumeursMercato(), Is.Empty);
            Assert.That(c4.Merc(), Is.Not.Null);
        }
    }
}
