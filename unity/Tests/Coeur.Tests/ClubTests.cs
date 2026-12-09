using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Kickdrive.Coeur.Carriere;
using Kickdrive.Coeur.Commun;
using NUnit.Framework;

namespace Kickdrive.Coeur.Tests
{
    /// <summary>P20 · Le club qui grandit (#426) : sponsors à négocier, créateurs et streams, base de fans, maison d'équipe (GDD § 21).</summary>
    public class ClubTests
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

        static Carriere.Carriere Nouvelle(long graine)
        {
            var c = new Carriere.Carriere(graine);
            c.NewWorld();
            var eq = TriJs.Trier(c.S.Teams.Valeurs().Where(t => t.Region == "EU").ToList(), (a, b) => b.Rep - a.Rep)[7];
            c.StartCareer(eq.Id, new OptionsCarriere { Man = "Test" });
            return c;
        }

        static void Pas(Carriere.Carriere c) { if (c.UserMatch() != null) c.SimRest(); else c.Advance(); }

        static void Jouer(Carriere.Carriere c, Func<bool> fini, Action apres = null)
        {
            int g = 0;
            while (!fini() && g++ < 5000) { Pas(c); apres?.Invoke(); }
            Assert.That(g, Is.LessThan(5000), "carrière bloquée");
        }

        static readonly string[] CATS_P20 = { "Créateurs de contenu", "Journée des fans" };

        [TestCase(11), TestCase(4242)]
        public void SansGestionLeClubNeGagneRienDePlus(long graine)
        {
            var c = Nouvelle(graine);
            Jouer(c, () => c.S.Season >= 3, () =>
            {
                Assert.That(c.SponsorsParSemaine(), Is.EqualTo(Carriere.Carriere.SPONS(c.U().Rep)), "le maillot de la ligue paie SPONS(réputation)");
                Assert.That(c.SponsorsActifs().Count, Is.EqualTo(1));
            });
            var labels = c.S.Fin.Log.Select(l => l.Label).ToList();
            Assert.That(labels.Any(l => l.StartsWith("Prime sponsor") || l.StartsWith("Créateur") || l.StartsWith("Collection") || l.StartsWith("Journée") || l.StartsWith("Entretien de la maison") || l.StartsWith("Streams des joueurs :")), Is.False);
            Assert.That(c.FansTaille(), Is.GreaterThan(0));
            Assert.That(c.Club().Hist.Count, Is.EqualTo(Carriere.Carriere.HIST_FANS));
            // les offres non traitées quittent la boîte en expirant
            Assert.That(c.S.Inbox.Count(m => m.Act?.Type == "sponsor"), Is.LessThanOrEqualTo(Carriere.Carriere.OFFRES_MAX + 2));
        }

        [Test]
        public void NegociationDunSponsor()
        {
            var c = Nouvelle(11);
            c.S.Budget = 500000;
            var r = c.ChercherSponsors();
            Assert.That(r.Ok, Is.True, r.Cle);
            Assert.That(c.ChercherSponsors().Cle, Is.EqualTo("p20.sp.recherche.attente"));
            var offres = c.OffresSponsors();
            Assert.That(offres.Count, Is.GreaterThanOrEqualTo(2));
            var o = offres.First(x => x.Place == "partenaire");
            Assert.That(o.Marque, Is.Not.Empty);
            Assert.That(c.S.Inbox.Any(m => m.Act?.Type == "sponsor" && m.Act.Pid == o.Id));
            // trop gourmand (× 3) : la marque perd 2 de patience, contre-propose ou se retire
            double f0 = o.Fixe;
            var rep = c.ProposerSponsor(o.Id, f0 * 3, o.Duree, o.Top4, o.Titre, o.Excl);
            Assert.That(rep.Issue, Is.AnyOf("contre", "rompu"));
            if (rep.Issue == "contre")
            {
                Assert.That(o.Fixe, Is.GreaterThanOrEqualTo(f0 - 50).And.LessThan(f0 * 3));
                var s = c.SignerSponsor(o.Id);
                Assert.That(s.Issue, Is.EqualTo("signe"));
                Assert.That(c.SponsorsActifs().Any(x => x.Id == o.Id && x.Etat == "actif" && x.Fin == c.S.Season + x.Duree - 1));
                Assert.That(c.SponsorsParSemaine(), Is.EqualTo(Carriere.Carriere.SPONS(c.U().Rep) + o.Fixe));
            }
            else Assert.That(c.OffresSponsors().Any(x => x.Id == o.Id), Is.False);
        }

        [Test]
        public void UnPrixRaisonnableEstAccepteEtLeMaillotRemplaceLaLigue()
        {
            var c = Nouvelle(4242);
            c.S.Budget = 500000;
            c.ChercherSponsors();
            var o = c.OffresSponsors().FirstOrDefault(x => x.Place == "maillot");
            Assert.That(o, Is.Not.Null);
            var r = c.ProposerSponsor(o.Id, o.Fixe * 1.03, o.Duree, o.Top4, o.Titre, o.Excl);
            Assert.That(r.Issue, Is.EqualTo("signe"), "3 % de plus tient toujours dans la réserve (5 à 25 %)");
            Assert.That(c.SponsorMaillot().Id, Is.EqualTo(o.Id));
            Assert.That(c.SponsorsActifs().Any(x => x.Ligue), Is.False);
            Assert.That(c.S.Inbox.First(m => m.Act?.Pid == o.Id).Act.Done, Is.True);
            // rompre : indemnité de 6 semaines, le maillot revient à la ligue
            double b = c.S.Budget.Value;
            Assert.That(c.RompreSponsor(o.Id).Ok);
            Assert.That(c.S.Budget.Value, Is.EqualTo(b - o.Fixe * 6).Within(.01));
            Assert.That(c.SponsorMaillot().Ligue, Is.True);
            Assert.That(c.S.Fin.Log[0].Label, Does.StartWith("Indemnité de rupture"));
            Assert.That(Carriere.Carriere.FinCat(c.S.Fin.Log[0].Label), Is.EqualTo("Indemnités"));
        }

        [Test]
        public void ExclusiviteDeCategorie()
        {
            var c = Nouvelle(11);
            c.S.Budget = 500000;
            c.ChercherSponsors();
            var o = c.OffresSponsors().First(x => x.Place == "partenaire");
            Assert.That(c.ProposerSponsor(o.Id, o.Fixe * .9, o.Duree, o.Top4, o.Titre, true).Issue, Is.EqualTo("signe"));
            // une offre de la même catégorie est bloquée
            var autre = new ContratSponsor { Id = "spX", Marque = "Test", Cat = o.Cat, Place = "partenaire", Etat = "offre", Fixe = 100, Base = 5000, Reserve = 1.2, Expire = c.SemAbs + 3 };
            c.Club().Offres.Add(autre);
            Assert.That(c.SignerSponsor("spX").Cle, Is.EqualTo("p20.sp.exclu"));
        }

        [Test]
        public void PrimesDeResultatsEtDepartDunSponsorMecontent()
        {
            var c = Nouvelle(11);
            c.S.Budget = 500000;
            var s = new ContratSponsor { Id = "spT", Marque = "Zestrix", Cat = "boisson", Place = "partenaire", Etat = "offre", Fixe = 500, Top4 = 3000, Titre = 9000, Duree = 2, Base = 1e6, Reserve = 1.2, Expire = c.SemAbs + 3, PrefDuree = 2 };
            c.Club().Offres.Add(s);
            Assert.That(c.SignerSponsor("spT").Issue, Is.EqualTo("signe"));
            // un titre de Major : prime du dernier carré et du titre
            double b = c.S.Budget.Value;
            typeof(Carriere.Carriere).GetMethod("ClubResultat", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(c, new object[] { "major", 1 });
            Assert.That(c.S.Budget.Value - b, Is.EqualTo(12000));
            Assert.That(c.S.Fin.Log.Take(2).All(l => Carriere.Carriere.FinCat(l.Label) == "Sponsors"));
            // fans furieux et réputation en chute : il finit par partir, le message arrive
            c.Presse().Fans = 0; s.Satis = 10; s.Sensib = 1.3; s.Rep0 = c.U().Rep + 30;
            Jouer(c, () => s.Etat != "actif" || c.S.Season >= 2, () => { c.Presse().Fans = 0; });
            Assert.That(s.Etat, Is.EqualTo("parti"));
            Assert.That(c.S.Inbox.Any(m => m.Title == "Zestrix met fin au partenariat"));
        }

        [Test]
        public void CreateursStreamsEtFans()
        {
            var c = Nouvelle(987654);
            c.S.Budget = 500000;
            var v = c.VivierCreateurs();
            Assert.That(v.Count, Is.EqualTo(Carriere.Carriere.CREATEURS_VIVIER));
            Assert.That(v.All(x => x.Audience >= 4000 && x.Sal >= 300 && x.Fiab >= 40 && x.Fiab <= 95));
            Assert.That(c.RecruterCreateur(v[0].Id).Ok);
            Assert.That(c.RecruterCreateur(c.VivierCreateurs()[0].Id).Cle, Is.EqualTo("p20.crea.plein"), "une place sans studio de stream");
            var u = c.U(); var p = c.Pl(u.Roster[0]);
            Assert.That(c.ProgrammerStreams(p.Id, 5).Ok);
            Assert.That(c.StreamsDe(p.Id), Is.EqualTo(3));
            Assert.That(c.ProgrammerStreams("inconnu", 1).Ok, Is.False);
            double f0 = c.FansTaille();
            c.Advance();
            var labels = c.S.Fin.Log.Select(l => l.Label).ToList();
            Assert.That(labels, Does.Contain("Créateurs : revenus Glint"));
            Assert.That(labels, Does.Contain("Créateurs : salaires"));
            Assert.That(labels, Does.Contain("Streams des joueurs : sessions Glint"));
            Assert.That(Carriere.Carriere.FinCat("Créateurs : salaires"), Is.EqualTo("Créateurs de contenu"));
            Assert.That(Carriere.Carriere.FinCat("Streams des joueurs : sessions Glint"), Is.EqualTo("Streams des joueurs"));
            Assert.That(c.FansTaille(), Is.GreaterThan(f0));
            Assert.That(c.FansParRegion().Sum(x => x.fans), Is.EqualTo(c.FansTaille()).Within(10));
            Assert.That(c.FansParRegion()[0].reg, Is.EqualTo(u.Region));
        }

        [Test]
        public void CollectionEtJourneeDesFans()
        {
            var c = Nouvelle(11);
            c.S.Budget = 500000;
            double v = c.CollectionVentes(), cout = c.CollectionCout();
            Assert.That(v, Is.GreaterThan(0)); Assert.That(cout, Is.GreaterThanOrEqualTo(12000));
            Assert.That(c.LancerCollection().Ok);
            Assert.That(c.LancerCollection().Cle, Is.EqualTo("p20.col.attente"));
            double b = c.S.Budget.Value; int n = 0;
            while (c.Club().VenteRest > 0 && n++ < 10) Pas(c);
            Assert.That(c.S.Fin.Log.Count(l => l.Label == "Collection du club : ventes" ), Is.GreaterThanOrEqualTo(1));
            Assert.That(Carriere.Carriere.FinCat("Collection du club : ventes"), Is.EqualTo("Produits dérivés"));
            Jouer(c, () => c.S.Event == null && c.JourneeDans() == 0);
            double r = c.JourneeRecette(), k = c.JourneeCout(), f = c.FansTaille();
            Assert.That(c.OrganiserJourneeFans().Ok);
            Assert.That(c.FansTaille(), Is.GreaterThan(f));
            Assert.That(c.S.Fin.Log[0].Amt, Is.EqualTo(r)); Assert.That(c.S.Fin.Log[1].Amt, Is.EqualTo(-k));
            Assert.That(c.OrganiserJourneeFans().Cle, Is.EqualTo("p20.jf.attente"));
        }

        [Test]
        public void MaisonDEquipe()
        {
            var c = Nouvelle(11);
            c.S.Budget = 2000000;
            Assert.That(c.MaisonPlafond(), Is.EqualTo(1), "garage : niveau 1");
            Assert.That(c.AmeliorerMaison("studio").Ok);
            Assert.That(c.S.Fin.Log[0].Label, Is.EqualTo("Maison d’équipe : studio de stream niveau 1"));
            Assert.That(Carriere.Carriere.FinCat(c.S.Fin.Log[0].Label), Is.EqualTo("Installations (travaux)"));
            Assert.That(c.AmeliorerMaison("studio").Cle, Is.EqualTo("p20.maison.plafond"));
            Assert.That(c.CreateursMax(), Is.EqualTo(2));
            Assert.That(c.BootAller("villa").ok);
            Assert.That(c.MaisonPlafond(), Is.EqualTo(4));
            for (int i = 0; i < 4; i++) Assert.That(c.AmeliorerMaison("chambres").Ok);
            Assert.That(c.AmeliorerMaison("chambres").Cle, Is.EqualTo("p20.maison.plafond"));
            Assert.That(Carriere.Carriere.MaisonCout("chambres", 1), Is.EqualTo(40000));
            Assert.That(c.MaisonMoral(), Is.EqualTo(1.4).Within(1e-9));
            Assert.That(c.MaisonEntretien(), Is.EqualTo(5 * Carriere.Carriere.MAISON_ENTR));
            Assert.That(c.AmeliorerMaison("inconnue").Cle, Is.EqualTo("p20.err.piece"));
            // l'entretien est payé chaque semaine, le moral monte
            var u = c.U(); foreach (var id in u.Roster) c.Pl(id).Mor = 40;
            c.Advance();
            Assert.That(c.S.Fin.Log.Any(l => l.Label == "Entretien de la maison d’équipe" && l.Amt == -750));
        }

        [Test]
        public void SauvegardeEtVieillesSauvegardes()
        {
            var c = Nouvelle(11);
            c.S.Budget = 900000;
            c.ChercherSponsors(); c.SignerSponsor(c.OffresSponsors()[0].Id);
            c.RecruterCreateur(c.VivierCreateurs()[0].Id); c.AmeliorerMaison("sport");
            c.ProgrammerStreams(c.U().Roster[0], 2); c.LancerCollection();
            for (int i = 0; i < 3; i++) Pas(c);
            string txt = Sauvegarde.Ecrire(c.S);
            var S2 = Sauvegarde.Lire(txt);
            Assert.That(S2.Club, Is.Not.Null);
            Assert.That(Sauvegarde.Ecrire(S2), Is.EqualTo(txt), "relue à l'identique");
            Assert.That(S2.Club.Sponsors.Count, Is.EqualTo(c.S.Club.Sponsors.Count));
            Assert.That(S2.Club.Createurs[0].Nom, Is.EqualTo(c.S.Club.Createurs[0].Nom));
            Assert.That(S2.Autres.A("club"), Is.False);
            // une sauvegarde d'avant P20 : pas de clé « club », l'état se recrée avec le contrat de la ligue
            var o = JsonNoeud.Lire(txt).Objet; o.Retirer("club");
            var S3 = Sauvegarde.Lire(o.Ecrire());
            Assert.That(S3.Club, Is.Null);
            var c3 = new Carriere.Carriere(11) { S = S3 };
            Assert.That(c3.SponsorsParSemaine(), Is.EqualTo(Carriere.Carriere.SPONS(c3.U().Rep)));
            Assert.That(c3.FansTaille(), Is.EqualTo(Carriere.Carriere.FansDepart(c3.U().Rep)));
        }

        [Test]
        public void LeHasardDuMondeNeBougePas()
        {
            var c = Nouvelle(4242);
            c.S.Budget = 900000;
            long g = c.H.Graine;
            c.ChercherSponsors(); c.VivierCreateurs(); c.RecruterCreateur(c.VivierCreateurs()[0].Id);
            c.AmeliorerMaison("salle"); c.LancerCollection(); c.OrganiserJourneeFans();
            foreach (var o in c.OffresSponsors()) c.ProposerSponsor(o.Id, o.Fixe * 1.5, o.Duree, o.Top4, o.Titre, o.Excl);
            Assert.That(c.H.Graine, Is.EqualTo(g));
        }

        [Test]
        public void TextesTraduits()
        {
            var c = Nouvelle(11);
            c.S.Budget = 2000000;
            c.ChercherSponsors();
            foreach (var o in c.OffresSponsors().ToList()) c.SignerSponsor(o.Id);
            c.RecruterCreateur(c.VivierCreateurs()[0].Id); c.AmeliorerMaison("studio"); c.AmeliorerMaison("sport");
            c.ProgrammerStreams(c.U().Roster[0], 1); c.LancerCollection(); c.OrganiserJourneeFans();
            var cr = c.Createurs()[0];
            c.NewsAdd(Langue.TxFr("coeur.p20.crea.polemique.t", ("a", cr.Nom)), Langue.TxFr("coeur.p20.crea.polemique.d", ("a", cr.Nom)));
            c.NewsAdd(Langue.TxFr("coeur.p20.sp.inquiet.t", ("a", "Zestrix")), Langue.TxFr("coeur.p20.sp.inquiet.d", ("a", "Zestrix")));
            c.NewsAdd(Langue.TxFr("coeur.p20.sp.parti.t", ("a", "Zestrix")), Langue.TxFr("coeur.p20.sp.parti.d", ("a", "Zestrix"), ("b", c.U().Name)));
            c.NewsAdd(Langue.TxFr("coeur.p20.sp.prolonge.t", ("a", "Zestrix")), Langue.TxFr("coeur.p20.sp.prolonge.d", ("a", "Zestrix"), ("c", "1 000 €"), ("d", 2)));
            c.NewsAdd(Langue.TxFr("coeur.p20.sp.fin.t", ("a", "Zestrix")), Langue.TxFr("coeur.p20.sp.fin.d", ("a", "Zestrix")));
            c.NewsAdd(Langue.TxFr("coeur.p20.crea.part.t", ("a", cr.Nom)), Langue.TxFr("coeur.p20.crea.part.d", ("a", cr.Nom), ("b", c.U().Name)));
            c.Crediter(1, Langue.TxFr("coeur.p20.f.sp.top4", ("a", "Zestrix"))); c.Crediter(1, Langue.TxFr("coeur.p20.f.sp.titre", ("a", "Zestrix")));
            c.Debiter(1, Langue.TxFr("coeur.p20.f.sp.rupture", ("a", "Zestrix"))); c.Debiter(1, Langue.TxFr("coeur.p20.f.crea.libere", ("a", cr.Nom)));
            for (int i = 0; i < 2; i++) Pas(c);
            var T = new HashSet<string>();
            foreach (var m in c.S.Inbox) { T.Add(m.Title); T.Add(m.Body); }
            foreach (var l in c.S.Fin.Log) { T.Add(l.Label); T.Add(Carriere.Carriere.FinCat(l.Label)); }
            foreach (var k in Carriere.Carriere.MAISON) T.Add(Langue.TxFr("coeur.p20.f.maison", ("a", Langue.TxFr("coeur.p20.pieceF." + k.k)), ("b", 3)));
            Langue.Choisir("en");
            var restes = new List<string>();
            foreach (var t in T.Where(x => !string.IsNullOrEmpty(x)))
            {
                string en = Langue.Coeur(t, out bool ok);
                if (!ok || en == t && t.Any(ch => "éèàùç’".Contains(ch))) restes.Add($"{t} → {en}");
            }
            Assert.That(restes, Is.Empty, string.Join("\n", restes));
            // les posts Flux du club existent dans les deux langues
            foreach (var p in c.Presse().Fil.Where(x => x.Type.StartsWith("club.")))
                Assert.That(Carriere.Carriere.Rendu(p.Cle, p.Vals), Does.Not.Contain("{"), p.Cle);
        }

        /* ---------- croissance sur 5 saisons ---------- */

        /// <summary>Un manager attentif : il négocie (+10 %), remplit ses places de sponsors, recrute des créateurs, fait streamer avec mesure,
        /// lance des collections, organise des journées des fans, construit la maison, rassure ses sponsors.</summary>
        static void Gerer(Carriere.Carriere c)
        {
            if (c.S.Fired) return;
            double B() => c.S.Budget ?? 0;
            foreach (var o in c.OffresSponsors().ToList())
            {
                if (o.Place == "maillot" && o.Fixe < Carriere.Carriere.SPONS(c.U().Rep)) { c.RefuserSponsor(o.Id); continue; }
                var r = c.ProposerSponsor(o.Id, o.Fixe * 1.1, o.Duree, o.Top4, o.Titre, o.Excl);
                if (r.Issue == "contre") c.SignerSponsor(o.Id);
            }
            if (B() > 80000 && c.OffresSponsors().Count == 0) c.ChercherSponsors();
            foreach (var s in c.SponsorsActifs().Where(x => !x.Ligue && x.Satis < 45)) c.ActiverSponsor(s.Id);
            if (c.Createurs().Count < c.CreateursMax() && B() > 100000)
            {
                var best = c.VivierCreateurs().OrderByDescending(x => c.RevenuCreateur(x) - x.Sal + x.Fiab * 5).FirstOrDefault();
                if (best != null) c.RecruterCreateur(best.Id);
            }
            foreach (var id in c.U().Roster) c.ProgrammerStreams(id, c.Pl(id).Fat < 55 ? 1 : 0);
            if (c.HumeurFans() >= 40 && B() > c.CollectionCout() * 3) c.LancerCollection();
            if (c.S.Event == null && B() > 60000) c.OrganiserJourneeFans();
            foreach (var k in new[] { "studio", "chambres", "sport", "salle" })
            {
                int l = c.MaisonNiv(k);
                if (l < c.MaisonPlafond() && B() > Carriere.Carriere.MaisonCout(k, l) * 4) c.AmeliorerMaison(k);
            }
            if (c.BootOnCle() == "garage" && B() > 400000) c.BootAller("appart");
        }

        sealed class Run { public double Ratio, Fans0, Fans, CapMax; public int Sponsors; public bool Vire; }

        static Run Saisons(long graine, int n, bool gere)
        {
            var c = Nouvelle(graine);
            var r = new Run { Fans0 = c.FansTaille() };
            double b0 = c.S.Budget.Value;
            int s0 = c.S.Season, g = 0;
            while (c.S.Season < s0 + n && g++ < 6000)
            {
                if (gere) Gerer(c);
                Pas(c);
                r.Vire |= c.S.Fired;
                r.CapMax = Math.Max(r.CapMax, Carriere.Carriere.FansPlafond(c.U().Rep));
            }
            r.Ratio = c.S.Budget.Value / b0; r.Fans = c.FansTaille(); r.Sponsors = c.SponsorsActifs().Count(x => !x.Ligue);
            return r;
        }

        static readonly long[] GRAINES_LONG = { 11, 4242, 987654, 7, 2027, 31337 };
        static string F2(double v) => v.ToString("0.00", CultureInfo.InvariantCulture);

        /// <summary>Test long : 5 saisons dans 6 mondes, géré (Gerer) et non géré. Le club géré gagne des fans sans dépasser le plafond
        /// et finit plus riche que le non géré, sans exploser (moins de 2,5 fois le ratio non géré en moyenne).
        /// Les mondes où le manager est licencié (résultats sportifs) sont affichés mais pas comptés.</summary>
        [Test]
        public void CinqSaisonsUnClubBienGereGranditSansExploser()
        {
            var gere = new List<double>(); var nonGere = new List<double>();
            foreach (var g in GRAINES_LONG)
            {
                var a = Saisons(g, 5, true); var b = Saisons(g, 5, false);
                TestContext.WriteLine($"graine {g} : géré ×{F2(a.Ratio)} (fans {a.Fans0:0} → {a.Fans:0}, plafond max {a.CapMax:0}, {a.Sponsors} sponsors négociés{(a.Vire ? ", licencié" : "")}) ; " +
                    $"non géré ×{F2(b.Ratio)} (fans {b.Fans0:0} → {b.Fans:0}{(b.Vire ? ", licencié" : "")})");
                Assert.That(a.Fans, Is.LessThanOrEqualTo(a.CapMax * 1.02), "la base de fans reste sous son plafond");
                if (a.Vire || b.Vire) continue;
                Assert.That(a.Fans, Is.GreaterThan(a.Fans0), "un club géré gagne des fans");
                gere.Add(a.Ratio); nonGere.Add(b.Ratio);
            }
            Assert.That(gere.Count, Is.GreaterThanOrEqualTo(3));
            double mg = gere.Average(), mn = nonGere.Average();
            TestContext.WriteLine($"Moyenne sur 5 saisons ({gere.Count} mondes) : géré ×{F2(mg)}, non géré ×{F2(mn)}");
            Assert.That(mg, Is.GreaterThan(mn + .3), "les décisions du club rapportent");
            Assert.That(mg, Is.LessThan(mn * 2.5), "sans exploser");
        }
    }
}
