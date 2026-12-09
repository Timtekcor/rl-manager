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
    /// <summary>P19 · Carrière du manager (#425) : réputation, offres d'emploi, changement de club, démission, Coupe des nations,
    /// palmarès personnel, managers de l'ordinateur, sauvegardes.</summary>
    public class CarriereManagerTests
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

        static Carriere.Carriere Debut(long graine, int rang = 7)
        {
            var c = new Carriere.Carriere(graine);
            c.NewWorld();
            var eq = TriJs.Trier(c.S.Teams.Valeurs().Where(t => t.Region == "EU").ToList(), (a, b) => b.Rep - a.Rep)[rang];
            c.StartCareer(eq.Id, new OptionsCarriere { Man = "Test" });
            return c;
        }

        static void Pas(Carriere.Carriere c) { if (c.UserMatch() != null) c.SimRest(); else c.Advance(); }

        static void Jusqua(Carriere.Carriere c, int saison, int semaine = 0, Action apres = null)
        {
            int g = 0;
            while ((c.S.Season < saison || c.S.Season == saison && c.S.Week < semaine) && g++ < 6000) { Pas(c); apres?.Invoke(); }
            Assert.That(g, Is.LessThan(6000), "carrière bloquée");
        }

        static void Niveau(Carriere.Carriere c, double v) { foreach (var id in c.U().Roster) { var p = c.Pl(id); for (int k = 0; k < p.A.Length; k++) p.A[k] = v; } }

        [TestCase(11), TestCase(4242)]
        public void ReputationSelonResultats(long graine)
        {
            // un club dominant gagne des titres : la réputation monte ; un club à la dérive la fait baisser
            var fort = Debut(graine); var faible = Debut(graine);
            faible.S.Board.Obj = new Objectif { Code = "win", I = 6, N = 1, Text = "Gagner un Major ou le Mondial" }; // propriétaire très exigeant
            double r0 = fort.Mgr().Rep;
            Assert.That(r0, Is.InRange(5, 30), "un manager débutant est peu connu");
            Assert.That(fort.ReputationManagerCle(), Is.EqualTo(Carriere.Carriere.NiveauRepCle(r0)));
            Jusqua(fort, 2, 0, () => { if (fort.S.Week % 4 == 0) Niveau(fort, 20); });
            Jusqua(faible, 2, 0, () => { if (faible.S.Week % 4 == 0) Niveau(faible, 1); });
            var ef = fort.Mgr(); var eb = faible.Mgr();
            foreach (var l in eb.Journal) TestContext.WriteLine($"{l.S}/{l.W} {l.Cle} {l.D}");
            TestContext.WriteLine($"fort {r0} → {ef.Rep} ({ef.Titres.Count} titres), faible {r0} → {eb.Rep}");
            Assert.That(ef.Rep, Is.GreaterThan(r0 + 8)); // +8 : avec la formation P18 le monde change un peu (15,2 → 25 avec 3 titres)
            Assert.That(ef.Titres.Count, Is.GreaterThan(0));
            Assert.That(ef.Journal.Any(l => l.Cle.StartsWith("mgr.raison.titre.")), Is.True);
            Assert.That(eb.Rep, Is.LessThan(r0));
            Assert.That(eb.Journal.Any(l => l.D < 0), Is.True);
            // chaque raison du journal a son texte dans les deux langues
            foreach (var l in ef.Journal.Concat(eb.Journal)) Assert.That(Langue.Existe(l.Cle), Is.True, l.Cle);
            Assert.That(ef.Courbe.Count, Is.EqualTo(2), "un point au départ et un par fin de saison");
            Assert.That(Carriere.Carriere.NiveauRepCle(0), Is.EqualTo("mgr.rep.1"));
            Assert.That(Carriere.Carriere.NiveauRepCle(95), Is.EqualTo("mgr.rep.7"));
        }

        [TestCase(11), TestCase(4242), TestCase(987654)]
        public void OffreRecueAReputationSuffisante(long graine)
        {
            var c = Debut(graine);
            c.Mgr().Rep = 72;
            Jusqua(c, 1, 19);
            var o = c.OffresRecues();
            Assert.That(o.Count, Is.InRange(1, Carriere.Carriere.OFFRES_PAR_SAISON), "un manager renommé est approché");
            Assert.That(o.All(x => x.Club != c.S.User && x.W == 5 || x.W == 12 || x.W == 18), "aux fenêtres d'offres seulement");
            var m = c.S.Inbox.First(x => x.Act?.Type == "mgrOffre");
            Assert.That(c.OffreDuMessage(m.Id), Is.Not.Null);
            // sans réponse, l'approche expire
            Assert.That(o.All(x => x.Etape == "expiree" || x.Etape == "approche"), Is.True);
            Jusqua(c, 2, 1);
            Assert.That(c.OffresRecues().Where(x => x.S == 1).All(x => x.Etape == "expiree"), Is.True);
            // un inconnu n'est jamais approché
            var d = Debut(graine); d.Mgr().Rep = 10;
            Jusqua(d, 2, 0, () => d.Mgr().Rep = 10);
            Assert.That(d.OffresRecues(), Is.Empty);
            Assert.That(Carriere.Carriere.ChanceOffre(10), Is.EqualTo(0));
        }

        [TestCase(11), TestCase(2027)]
        public void SeuilsDeReputationAppliquesPartout(long graine)
        {
            // 5e vérification : un club approchait un manager de réputation 9 et deux fédérations l'appelaient, alors que
            // l'écran annonce « à partir de 25 » (offres) et 45 (sélection). Le cœur applique les seuils sur tous les chemins.
            var c = Debut(graine);
            c.Mgr().Rep = 9;
            var t = TriJs.Trier(c.S.Teams.Valeurs().Where(x => x.Id != c.S.User).ToList(), (a, b) => a.Rep - b.Rep)[0];
            Assert.That(c.Approcher(t), Is.Null, "approche refusée sous le seuil");
            var nat = c.ClassementNations().Last().Code;
            Assert.That(c.RepPourDiriger(nat), Is.GreaterThanOrEqualTo(Carriere.Carriere.REP_SELECTION));
            Assert.That(c.NommerSelection(nat, c.ProchaineCoupe(), true), Is.Null, "nomination refusée sous le seuil");
            Assert.That(c.SelectionDuManager(), Is.Null);
            // deux saisons (une Coupe des nations proposée en semaine 18) : ni approche ni sélection, et aucun message
            Jusqua(c, 3, 0, () => c.Mgr().Rep = Math.Min(c.Mgr().Rep, Carriere.Carriere.REP_OFFRES - 1));
            Assert.That(c.OffresRecues(), Is.Empty);
            Assert.That(c.Mgr().Coupes.All(x => x.NatJoueur == null), Is.True);
            Assert.That(c.S.Inbox.Any(m => m.Act?.Type == "mgrOffre" || m.Act?.Type == "mgrNat"), Is.False);
            // au-dessus des seuils, les mêmes appels réussissent
            c.Mgr().Rep = Carriere.Carriere.REP_OFFRES;
            Assert.That(c.Approcher(t), Is.Not.Null);
            c.Mgr().Rep = c.RepPourDiriger(nat);
            Assert.That(c.NommerSelection(nat, c.ProchaineCoupe(), true), Is.Not.Null);
        }

        /// <summary>Meilleures réponses de l'entretien pour un profil de propriétaire.</summary>
        static string[] Bonnes(Equipe t) => Carriere.Carriere.ProfilClub(t) == "ambition" ? new[] { "titre", "stars", "investir" }
            : Carriere.Carriere.ProfilClub(t) == "projet" ? new[] { "progresser", "jeunes", "equilibre" } : new[] { "stabilite", "jeunes", "economies" };

        [TestCase(11), TestCase(4242)]
        public void ChangementDeClubComplet(long graine)
        {
            var c = Debut(graine);
            Jusqua(c, 1, 3);
            c.Mgr().Rep = 80;
            var old = c.U(); var staff = old.Staff;
            var t = TriJs.Trier(c.S.Teams.Valeurs().Where(x => x.Id != old.Id && x.Region == "NA").ToList(), (a, b) => b.Rep - a.Rep)[0];
            string mgrAvant = c.ManagerDe(t.Id);
            var o = c.Approcher(t);
            Assert.That(o.Etape, Is.EqualTo("approche"));
            Assert.That(c.RepondreApproche(o.Id, true).Ok, Is.True);
            Assert.That(c.Entretien(o.Id).Count, Is.EqualTo(3));
            Assert.That(c.RepondreEntretien(o.Id, new[] { "titre" }).Ok, Is.False, "trois réponses");
            var r = c.RepondreEntretien(o.Id, Bonnes(t));
            Assert.That(r.Ok && o.Etape == "offre", Is.True);
            Assert.That(o.Score, Is.EqualTo(9));
            Assert.That(o.Dur, Is.EqualTo(3)); Assert.That(o.Sal, Is.GreaterThan(0));
            if (c.S.Event != null && !c.S.Event.Done) { Assert.That(c.RepondreOffreEmploi(o.Id, true).Raison, Is.EqualTo("mgr.err.tournoi")); c.SimRest(); }
            double budget = t.Budget;
            Assert.That(c.RepondreOffreEmploi(o.Id, true).Ok, Is.True);
            // effectif, budget, objectifs, contrat, staff
            Assert.That(c.S.User, Is.EqualTo(t.Id));
            Assert.That(c.S.Budget, Is.EqualTo(budget));
            Assert.That(c.U().Staff, Is.SameAs(staff)); Assert.That(old.Staff, Is.Null);
            Assert.That(c.S.Contrat.Dur, Is.EqualTo(o.Dur)); Assert.That(c.S.Contrat.Sal, Is.EqualTo(o.Sal));
            Assert.That(c.S.Board.Obj.I, Is.EqualTo(o.ObjI)); Assert.That(c.S.Board.Conf, Is.EqualTo(o.Conf));
            Assert.That(c.S.Fired, Is.False);
            foreach (var id in t.Roster) Assert.That(c.Know(id), Is.EqualTo(100));
            Assert.That(c.ManagerDe(t.Id), Is.EqualTo("Test"));
            Assert.That(c.ManagerDe(old.Id), Is.Not.EqualTo("Test"));
            var e = c.Mgr();
            Assert.That(e.Clubs.Count, Is.EqualTo(2));
            Assert.That(e.Clubs[0].Sortie, Is.EqualTo("depart")); Assert.That(e.Clubs[1].Club, Is.EqualTo(t.Id)); Assert.That(e.Clubs[1].Fin, Is.EqualTo(0));
            Assert.That(e.Ia.Valeurs().Count(m => m.Club == t.Id), Is.EqualTo(0), "le manager de l'ordinateur a perdu sa place");
            Assert.That(e.Ia.Valeurs().Single(m => m.Club == old.Id).Nom, Is.EqualTo(c.ManagerDe(old.Id)));
            Assert.That(e.Ia.Valeurs().Any(m => m.Nom == mgrAvant && m.Club == null), Is.True);
            // sauvegarde : relue à l'identique, et la partie continue pareil
            string j1 = Sauvegarde.Ecrire(c.S);
            var S2 = Sauvegarde.Lire(j1);
            Assert.That(Sauvegarde.Ecrire(S2), Is.EqualTo(j1));
            Assert.That(S2.Mgr.Clubs.Count, Is.EqualTo(2)); Assert.That(S2.User, Is.EqualTo(t.Id));
            var c2 = new Carriere.Carriere(c.S.Seed.Value) { S = S2 };
            for (int i = 0; i < 12; i++) { Pas(c); Pas(c2); }
            Assert.That(Sauvegarde.Ecrire(c2.S), Is.EqualTo(Sauvegarde.Ecrire(c.S)));
            // la saison se termine avec le nouveau club
            Jusqua(c, 2, 1);
            Assert.That(c.Mgr().Clubs[1].ObjN + (c.S.Chomage != null ? 1 : 0), Is.GreaterThanOrEqualTo(1));
        }

        [TestCase(11)]
        public void EntretienRateEtDemission(long graine)
        {
            var c = Debut(graine);
            c.Mgr().Rep = 30;
            var t = TriJs.Trier(c.S.Teams.Valeurs().Where(x => x.Id != c.S.User).ToList(), (a, b) => b.Rep - a.Rep)[0];
            var o = c.Approcher(t); c.RepondreApproche(o.Id, true);
            var mauvaises = Carriere.Carriere.ProfilClub(t) == "ambition" ? new[] { "stabilite", "jeunes", "economies" } : new[] { "titre", "stars", "investir" };
            c.RepondreEntretien(o.Id, mauvaises);
            Assert.That(o.Etape, Is.EqualTo("refusee"), "un grand club ne prend pas un manager peu connu qui le contredit");
            // démission à l'intersaison : petite perte, chômage avec offres selon la réputation, puis nouveau poste
            c.Mgr().Rep = 50; var old = c.U();
            var r = c.Demissionner();
            Assert.That(r.Ok, Is.True); Assert.That(r.DRep, Is.LessThan(0));
            Assert.That(c.S.Fired && c.S.Chomage != null, Is.True);
            Assert.That(c.S.Chomage.Offers.Count, Is.GreaterThanOrEqualTo(1));
            Assert.That(c.Mgr().Clubs[0].Sortie, Is.EqualTo("demission"));
            Assert.That(c.Demissionner().Ok, Is.False, "on ne démissionne pas deux fois");
            c.PrendrePoste(c.S.Chomage.Offers[0]);
            Assert.That(c.S.Fired, Is.False);
            Assert.That(c.Mgr().Clubs.Count, Is.EqualTo(2)); Assert.That(c.Mgr().Clubs[1].Club, Is.EqualTo(c.S.User));
            Assert.That(c.ManagerDe(old.Id), Is.Not.EqualTo("Test"));
            Jusqua(c, 1, 6);
        }

        [Test]
        public void LicenciementRelieALaReputation()
        {
            var c = Debut(4242);
            c.Mgr().Rep = 64;
            c.S.Board.Conf = 0; c.S.FinContrat = null; c.S.Fired = true;
            Pas(c);
            if (c.UserMatch() != null) c.SimRest();
            Assert.That(c.S.Chomage, Is.Not.Null);
            var e = c.Mgr();
            Assert.That(e.Clubs[0].Sortie, Is.EqualTo("licencie"));
            Assert.That(e.Journal.Any(l => l.Cle == "mgr.raison.licencie"), Is.True);
            Assert.That(e.Rep, Is.LessThan(64));
        }

        [TestCase(11), TestCase(2027)]
        public void CoupeDesNationsTousLesDeuxAns(long graine)
        {
            var c = Debut(graine);
            c.Mgr().Rep = 88; // reconnu : la fédération l'appelle en semaine 18
            Jusqua(c, 1, 19);
            var sel = c.SelectionDuManager();
            Assert.That(sel, Is.Not.Null, "proposition de sélection");
            Assert.That(sel.Attente && sel.Saison == 2, Is.True);
            Assert.That(c.RepondreSelection(true).Ok, Is.True);
            var js = c.JoueursDuPays(sel.Nat);
            Assert.That(c.ChoisirSelection(js.Take(2).Select(p => p.Id).ToList()).Ok, Is.False);
            var choix = js.Skip(1).Take(3).Select(p => p.Id).ToList();
            Assert.That(c.ChoisirSelection(choix).Ok, Is.True);
            Jusqua(c, 2, 0);
            Assert.That(c.CoupesDesNations(), Is.Empty, "convocation en semaine 0, Coupe au passage à la semaine 1");
            var ss = c.S.Players.Valeurs().Where(p => choix.Contains(p.Id)).Select(p => p.Ss.Gp + p.Car.Gp * 1000).ToList();
            var coupe = c.JouerCoupeDesNations();
            Assert.That(coupe, Is.Not.Null);
            Assert.That(c.JouerCoupeDesNations(), Is.Null, "une seule par saison");
            Assert.That(coupe.Nations.Count, Is.EqualTo(Carriere.Carriere.NATIONS_COUPE));
            Assert.That(coupe.Series.Count, Is.EqualTo(7));
            Assert.That(coupe.Series.Last().Wa == 3 || coupe.Series.Last().Wb == 3, Is.True, "finale au meilleur des 5");
            Assert.That(coupe.Series.Take(6).All(x => Math.Max(x.Wa, x.Wb) == 2), Is.True);
            Assert.That(coupe.NatJoueur, Is.EqualTo(sel.Nat)); Assert.That(coupe.PlaceJoueur, Is.AnyOf(1, 2, 4, 8));
            Assert.That(coupe.Selectionneurs[sel.Nat], Is.EqualTo("Test"));
            Assert.That(coupe.Joueurs.Where(j => j.Nat == sel.Nat).Select(j => j.Pid), Is.EquivalentTo(choix));
            Assert.That(coupe.Joueurs.Sum(j => j.Gp), Is.GreaterThan(0));
            Assert.That(c.S.Players.Valeurs().Where(p => choix.Contains(p.Id)).Select(p => p.Ss.Gp + p.Car.Gp * 1000), Is.EqualTo(ss), "les stats du club ne bougent pas");
            Assert.That(c.PalmaresDuManager().Selections.Count, Is.EqualTo(1));
            // les saisons impaires n'ont pas de Coupe, la suivante se joue toute seule en saison 4
            Jusqua(c, 4, 2);
            Assert.That(c.CoupesDesNations().Select(x => x.S), Is.EqualTo(new[] { 4, 2 }));
            Assert.That(c.ProchaineCoupe(), Is.EqualTo(6));
            var j1 = Sauvegarde.Ecrire(c.S);
            Assert.That(Sauvegarde.Ecrire(Sauvegarde.Lire(j1)), Is.EqualTo(j1));
            Assert.That(Sauvegarde.Lire(j1).Mgr.Coupes[1].Series.Count, Is.EqualTo(7));
        }

        [TestCase(11), TestCase(987654)]
        public void PalmaresCoherentSurTroisSaisons(long graine)
        {
            var c = Debut(graine, 2);
            Jusqua(c, 4, 0, () => { if (c.S.Week == 20) TestContext.WriteLine(string.Join(" ", c.S.Teams.Valeurs().Where(t => t.Region == "EU").Select(t => t.Pts.Ss))); });
            var e = c.Mgr(); var pm = c.PalmaresDuManager();
            Assert.That(pm.Nom, Is.EqualTo("Test"));
            Assert.That(pm.Rep, Is.EqualTo(e.Rep)); Assert.That(pm.NiveauCle, Is.EqualTo(Carriere.Carriere.NiveauRepCle(e.Rep)));
            Assert.That(e.Courbe.Count, Is.EqualTo(4));
            int clubs = e.Clubs.Count;
            Assert.That(clubs, Is.GreaterThanOrEqualTo(1));
            Assert.That(e.Clubs.Sum(p => p.V + p.D), Is.EqualTo(pm.Records.SeriesJouees));
            Assert.That(e.Clubs.Sum(p => p.V), Is.EqualTo(pm.Records.SeriesGagnees));
            Assert.That(pm.Records.MeilleureSerie, Is.InRange(0, pm.Records.SeriesGagnees));
            Assert.That(e.Clubs.Sum(p => p.Titres), Is.EqualTo(e.Titres.Count(t => t.Type != "nations")));
            if (clubs == 1 && c.S.Chomage == null)
            {
                Assert.That(e.Titres.Count(t => t.Type != "nations"), Is.EqualTo(c.S.Hist.Count(h => h.Place == 1)));
                Assert.That(e.Saisons, Is.EqualTo(3)); Assert.That(e.Clubs[0].ObjN, Is.EqualTo(3));
            }
            int mgrCircuit = c.Palmares().Count(t => t.Manager != null && t.Manager.EstJoueur);
            Assert.That(pm.Records.MeilleurManager, Is.EqualTo(mgrCircuit));
            // réputation = départ + somme du journal (tant que le journal n'a pas débordé)
            if (e.Journal.Count < EtatManager.JOURNAL_MAX)
                Assert.That(e.Courbe[0].Rep + e.Journal.Sum(l => l.D), Is.EqualTo(e.Rep).Within(.5));
            // managers de l'ordinateur : un par club, la scène a bougé
            var ia = c.ManagersDuMonde(false);
            Assert.That(ia.Select(m => m.Club).Distinct().Count(), Is.EqualTo(ia.Count));
            Assert.That(ia.Count, Is.EqualTo(c.S.Teams.Count - (c.S.Chomage == null ? 1 : 0)).Or.EqualTo(c.S.Teams.Count - 1));
            foreach (var m in ia) Assert.That(c.ManagerDe(m.Club), Is.EqualTo(m.Nom));
            foreach (var mv in c.MouvementsManagers(80)) TestContext.WriteLine($"{mv.S} {mv.Type} {mv.Nom} {mv.De}->{mv.Vers}");
            Assert.That(c.MouvementsManagers().Count, Is.GreaterThan(0));
            TestContext.WriteLine($"rep {e.Rep}, titres {e.Titres.Count}, séries {pm.Records.SeriesGagnees}/{pm.Records.SeriesJouees}, mouvements {e.Mouv.Count}");
            // textes du cœur en anglais
            Langue.Choisir("en");
            foreach (var m in c.S.Inbox.Where(x => x.Title.Contains("Coupe des nations") || x.Title.Contains("éputation") || x.Title.Contains("se sépare") || x.Title.Contains("débarque") || x.Title.Contains("rênes")))
            {
                Langue.Coeur(m.Title, out bool a); Langue.Coeur(m.Body, out bool b);
                Assert.That(a && b, Is.True, m.Title + " / " + m.Body);
            }
        }

        [TestCase(11), TestCase(4242)]
        public void VieilleSauvegardeReconstruite(long graine)
        {
            // fin des 2 saisons de la référence navigateur : aucun champ « mgr »
            var fin = JsonNoeud.Lire(File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "Reference", $"carriere-{graine}.json"))).Objet.Get("fin");
            var S = Sauvegarde.Lire(fin.Ecrire());
            Assert.That(S.Mgr, Is.Null);
            var c = new Carriere.Carriere(S.Seed.Value) { S = S };
            var e = c.Mgr();
            Assert.That(e, Is.Not.Null);
            Assert.That(e.Rep, Is.InRange(5, 90));
            Assert.That(e.Titres.Count, Is.EqualTo(S.Hist.Count(h => h.Place == 1)));
            Assert.That(e.Clubs.Count, Is.EqualTo(1)); Assert.That(e.Clubs[0].Debut, Is.EqualTo(1));
            Assert.That(e.Saisons, Is.EqualTo(S.Season - 1));
            for (int i = 0; i < 8; i++) Pas(c);
            var j = Sauvegarde.Ecrire(c.S);
            Assert.That(Sauvegarde.Ecrire(Sauvegarde.Lire(j)), Is.EqualTo(j));
        }
    }
}
