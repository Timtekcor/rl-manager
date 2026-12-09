using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kickdrive.Coeur.Carriere;
using Kickdrive.Coeur.Commun;
using Kickdrive.Coeur.Moteur;
using NUnit.Framework;

namespace Kickdrive.Coeur.Tests
{
    /// <summary>
    /// P24 (#430) : pack de monde. Un pack valide s'applique au début d'une carrière ; un pack invalide est refusé avec des messages
    /// clairs ; l'export puis l'import rendent le même fichier ; sans pack, rien ne change.
    /// </summary>
    public class PackMondeTests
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

        static Carriere.Carriere Monde(long graine) { var c = new Carriere.Carriere(graine); c.NewWorld(); return c; }

        static int?[] Attributs(int v) { var a = new int?[Attr.Nombre]; for (int k = 0; k < Attr.Nombre; k++) a[k] = v; return a; }

        /// <summary>Un petit pack : 2 clubs d'Europe, une livrée, 3 + 1 joueurs et un agent libre.</summary>
        static PackMonde Petit()
        {
            var p = new PackMonde { Id = "ligue-des-forges", Nom = "Ligue des Forges", Auteur = "Testeur", Description = "Deux clubs inventés." };
            p.Livrees.Add(new PackLivree { Id = "braise", Nom = "Braise", Couleurs = new List<string> { "#ff5a1f", "#1a0b05", "#ffd27a" }, Motif = "chevrons" });
            p.Clubs.Add(new PackClub { Id = "forges", Nom = "Forges de Valdor", Sigle = "FDV", Region = "EU", C0 = "#ff5a1f", C1 = "#1a0b05", Reputation = 90, Budget = 600000, Livree = "braise" });
            p.Clubs.Add(new PackClub { Id = "marais", Nom = "Marais Club", Sigle = "MAR", Region = "EU", C0 = "#2fbf71", C1 = "#0b2416", Reputation = 20, Budget = 40000 });
            p.Joueurs.Add(new PackJoueur { Id = "kalder", Pseudo = "Kalder", Nat = "FR", Age = 21, Role = "FI", Club = "forges", Potentiel = 18.5, A = Attributs(17) });
            p.Joueurs.Add(new PackJoueur { Id = "brume", Pseudo = "Brume", Nat = "BE", Age = 19, Role = "AN", Club = "forges", A = Attributs(16) });
            p.Joueurs.Add(new PackJoueur { Id = "osk", Pseudo = "Osk", Nat = "US", Age = 24, Role = "PM", Region = "NA", Club = "forges", A = Attributs(15) });
            p.Joueurs.Add(new PackJoueur { Id = "tilo", Pseudo = "Tilo", Nat = "DE", Age = 17, Role = "PO", Club = "marais" }); // attributs laissés au jeu
            p.Joueurs.Add(new PackJoueur { Id = "nevra", Pseudo = "Nevra", Nat = "SE", Age = 22, Role = "EL", Region = "EU", A = Attributs(12) });
            return p;
        }

        [Test]
        public void PackValideApplique()
        {
            var c = Monde(11);
            var avant = Carriere.Carriere.REG.ToDictionary(r => r.Cle, r => c.S.Teams.Valeurs().Count(t => t.Region == r.Cle));
            var meilleur = TriJs.Trier(c.S.Teams.Valeurs().Where(t => t.Region == "EU").ToList(), (a, b) => b.Rep - a.Rep)[0];
            var pack = Petit();
            Assert.That(pack.Valider(), Is.Empty);
            var err = c.AppliquerPack(pack);
            Assert.That(err, Is.Empty, string.Join("\n", err.Select(e => e.Texte())));

            // même nombre de clubs par région ; le meilleur club du pack a pris la place du meilleur club généré
            foreach (var r in Carriere.Carriere.REG) Assert.That(c.S.Teams.Valeurs().Count(t => t.Region == r.Cle), Is.EqualTo(avant[r.Cle]));
            var f = c.S.Teams[meilleur.Id];
            Assert.That(f.Name, Is.EqualTo("Forges de Valdor")); Assert.That(f.Short, Is.EqualTo("FDV")); Assert.That(f.Rep, Is.EqualTo(90));
            Assert.That(f.Budget, Is.EqualTo(600000)); Assert.That(f.Col, Is.EqualTo(new[] { "#ff5a1f", "#1a0b05" }));
            Assert.That(f.Roster.Select(id => c.Pl(id).Nom), Is.EquivalentTo(new[] { "Kalder", "Brume", "Osk" }));
            var k = c.Pl(f.Roster.First(id => c.Pl(id).Nom == "Kalder"));
            Assert.That(k.A.All(v => v == 17)); Assert.That(k.Pot, Is.EqualTo(18.5)); Assert.That(k.Age, Is.EqualTo(21)); Assert.That(k.Role, Is.EqualTo("FI")); Assert.That(k.Ct, Is.Not.Null);
            Assert.That(c.Pl(f.Roster.First(id => c.Pl(id).Nom == "Osk")).Region, Is.EqualTo("NA"));

            // le petit club garde 2 joueurs générés pour avoir 3 joueurs
            var m = c.S.Teams.Valeurs().Single(t => t.Name == "Marais Club");
            Assert.That(m.Roster.Count, Is.EqualTo(3)); Assert.That(m.Rep, Is.EqualTo(20));
            var tilo = c.S.Players.Valeurs().Single(p => p.Nom == "Tilo");
            Assert.That(tilo.A.All(v => v >= 1 && v <= 20)); Assert.That(tilo.Team, Is.EqualTo(m.Id));
            var nevra = c.S.Players.Valeurs().Single(p => p.Nom == "Nevra");
            Assert.That(nevra.Team, Is.Null); Assert.That(nevra.Region, Is.EqualTo("EU"));

            // le pack est gardé dans la sauvegarde, avec la livrée du club
            Assert.That(c.S.Pack.Id, Is.EqualTo("ligue-des-forges")); Assert.That(c.S.Pack.Carrosserie(f.Id), Is.EqualTo("#ff5a1f"));
            c.StartCareer(m.Id, new OptionsCarriere { Man = "Test" }); // une sauvegarde n'existe qu'avec une carrière
            var relu = Sauvegarde.Lire(Sauvegarde.Ecrire(c.S));
            Assert.That(relu.Pack.Nom, Is.EqualTo("Ligue des Forges")); Assert.That(relu.Pack.Livrees[f.Id].Motif, Is.EqualTo("chevrons"));
            Assert.That(relu.Pack.Empreinte, Is.EqualTo(pack.Empreinte()));
            Assert.That(Sauvegarde.Ecrire(relu), Is.EqualTo(Sauvegarde.Ecrire(c.S)));

            // un pseudo n'existe qu'une fois dans le monde
            var noms = c.S.Players.Valeurs().Select(p => p.Nom.ToLowerInvariant()).ToList();
            Assert.That(noms.Distinct().Count(), Is.EqualTo(noms.Count));
        }

        /// <summary>Une carrière dans un club du pack, sur 2 saisons : rien ne casse, les clubs du pack jouent leurs compétitions.</summary>
        [TestCase(11), TestCase(4242)]
        public void DeuxSaisonsAvecPack(long graine)
        {
            var c = Monde(graine);
            Assert.That(c.AppliquerPack(Petit()), Is.Empty);
            var m = c.S.Teams.Valeurs().Single(t => t.Name == "Marais Club");
            c.StartCareer(m.Id, new OptionsCarriere { Man = "Test" });
            int g = 0;
            while (c.S.Season < 3 && g++ < 3000) { if (c.UserMatch() == null) c.Advance(); else c.SimRest(); }
            Assert.That(c.S.Season, Is.EqualTo(3));
            Assert.That(c.S.Teams.Valeurs().Single(t => t.Name == "Forges de Valdor").Pts, Is.Not.Null);
            Assert.That(c.S.Pack, Is.Not.Null);
            var relu = Sauvegarde.Lire(Sauvegarde.Ecrire(c.S));
            Assert.That(relu.Pack.Id, Is.EqualTo("ligue-des-forges"));
        }

        [Test]
        public void AucunEffetSansPack()
        {
            var a = Monde(987654); var b = Monde(987654);
            Assert.That(a.S.Pack, Is.Null);
            var eq = TriJs.Trier(a.S.Teams.Valeurs().Where(t => t.Region == "EU").ToList(), (x, y) => y.Rep - x.Rep)[7].Id;
            a.StartCareer(eq, new OptionsCarriere { Man = "Test" }); b.StartCareer(eq, new OptionsCarriere { Man = "Test" });
            for (int i = 0; i < 6; i++) { a.Advance(); b.Advance(); }
            string sa = Sauvegarde.Ecrire(a.S);
            Assert.That(sa, Is.EqualTo(Sauvegarde.Ecrire(b.S)));
            Assert.That(sa, Does.Not.Contain("\"pack\""));
            Assert.That(Sauvegarde.Lire(sa).Pack, Is.Null);
            // un pack vide ne change pas le monde non plus (seulement la trace du pack)
            var v = Monde(55); var w = Monde(55);
            Assert.That(v.AppliquerPack(new PackMonde { Id = "vide", Nom = "Pack vide" }), Is.Empty);
            v.S.Pack = null;
            Assert.That(Sauvegarde.Ecrire(v.S), Is.EqualTo(Sauvegarde.Ecrire(w.S)));
        }

        [Test]
        public void JamaisEnCoursDePartie()
        {
            var c = Monde(7);
            c.StartCareer(c.S.Teams.Valeurs().First(t => t.Region == "EU").Id, new OptionsCarriere { Man = "Test" });
            string avant = Sauvegarde.Ecrire(c.S);
            var err = c.AppliquerPack(Petit());
            Assert.That(err.Select(e => e.Cle), Is.EqualTo(new[] { "pack.err.encours" }));
            Assert.That(Sauvegarde.Ecrire(c.S), Is.EqualTo(avant));
            // ni deux fois de suite
            var d = Monde(7); Assert.That(d.AppliquerPack(Petit()), Is.Empty);
            Assert.That(d.AppliquerPack(Petit()).Select(e => e.Cle), Is.EqualTo(new[] { "pack.err.encours" }));
        }

        [Test]
        public void AllerRetourIdentique()
        {
            var p = Petit();
            string t1 = p.Ecrire();
            var q = PackMonde.Lire(t1, out var err);
            Assert.That(err, Is.Empty, string.Join("\n", err.Select(e => e.Texte())));
            Assert.That(q.Ecrire(), Is.EqualTo(t1));
            Assert.That(q.Empreinte(), Is.EqualTo(p.Empreinte()));

            // le monde d'origine entier, copié en pack : valide et identique après un aller-retour
            var c = Monde(11);
            var o = PackMonde.DepuisMonde(c.S, "origine-11", "Monde d’origine");
            Assert.That(o.Clubs.Count, Is.EqualTo(Carriere.Carriere.REG.Sum(r => r.Teams)));
            Assert.That(o.Valider(), Is.Empty, string.Join("\n", o.Valider().Take(10).Select(e => e.Texte())));
            string t2 = o.Ecrire();
            var o2 = PackMonde.Lire(t2, out var err2);
            Assert.That(err2, Is.Empty); Assert.That(o2.Ecrire(), Is.EqualTo(t2));

            // appliqué à un autre monde, il en remplace tous les clubs et tous les agents libres
            var d = Monde(4242);
            Assert.That(d.AppliquerPack(o2), Is.Empty);
            Assert.That(d.S.Teams.Valeurs().Select(t => t.Name), Is.EquivalentTo(c.S.Teams.Valeurs().Select(t => t.Name)));
            Assert.That(d.S.Players.Count, Is.EqualTo(c.S.Players.Count));
            Assert.That(d.S.Players.Valeurs().Select(x => x.Nom), Is.EquivalentTo(c.S.Players.Valeurs().Select(x => x.Nom)));
        }

        [Test]
        public void CouleursHslConverties()
        {
            Assert.That(PackMonde.EnHex("hsl(0 100% 50%)"), Is.EqualTo("#ff0000"));
            Assert.That(PackMonde.EnHex("hsl(120 100% 25%)"), Is.EqualTo("#008000"));
            Assert.That(PackMonde.EnHex("#AABBCC"), Is.EqualTo("#aabbcc"));
            Assert.That(PackMonde.EnHex("bleu"), Is.Null);
        }

        static List<string> Cles(System.Action<PackMonde> abimer) { var p = Petit(); abimer(p); return p.Valider().Select(e => e.Cle).ToList(); }

        [Test]
        public void PackInvalideRefuse()
        {
            Assert.That(Cles(p => p.Clubs[0].Reputation = 120), Does.Contain("pack.err.borne"));
            Assert.That(Cles(p => p.Clubs[0].Budget = 5), Does.Contain("pack.err.borne"));
            Assert.That(Cles(p => p.Joueurs[0].Age = 52), Does.Contain("pack.err.borne"));
            Assert.That(Cles(p => p.Joueurs[0].A[3] = 25), Does.Contain("pack.err.borne"));
            Assert.That(Cles(p => p.Joueurs[0].Potentiel = 3), Does.Contain("pack.err.pot"));
            Assert.That(Cles(p => p.Clubs[1].Nom = "forges de valdor"), Does.Contain("pack.err.doublon.nom"));
            Assert.That(Cles(p => p.Joueurs[1].Pseudo = "KALDER"), Does.Contain("pack.err.doublon.pseudo"));
            Assert.That(Cles(p => p.Joueurs[1].Id = "kalder"), Does.Contain("pack.err.doublon.id"));
            Assert.That(Cles(p => p.Joueurs[0].Club = "inconnu"), Does.Contain("pack.err.ref.club"));
            Assert.That(Cles(p => p.Clubs[0].Livree = "inconnue"), Does.Contain("pack.err.ref.livree"));
            Assert.That(Cles(p => p.Clubs[0].Sigle = "fdv"), Does.Contain("pack.err.sigle"));
            Assert.That(Cles(p => p.Clubs[0].C0 = "rouge"), Does.Contain("pack.err.couleur"));
            Assert.That(Cles(p => p.Clubs[0].Nom = "<b>Forges</b>"), Does.Contain("pack.err.car"));
            Assert.That(Cles(p => p.Clubs[0].Nom = "Forges  Valdor"), Does.Contain("pack.err.espaces"));
            Assert.That(Cles(p => p.Joueurs[0].Pseudo = "K"), Does.Contain("pack.err.longueur"));
            Assert.That(Cles(p => p.Joueurs[0].Pseudo = "Kal der"), Does.Contain("pack.err.car"));
            Assert.That(Cles(p => p.Joueurs[0].Nat = "XX"), Does.Contain("pack.err.nat"));
            Assert.That(Cles(p => p.Joueurs[0].Role = "GK"), Does.Contain("pack.err.role"));
            Assert.That(Cles(p => p.Clubs[0].Region = "MARS"), Does.Contain("pack.err.region"));
            Assert.That(Cles(p => p.Livrees[0].Motif = "pois"), Does.Contain("pack.err.motif"));
            Assert.That(Cles(p => p.Joueurs[4].Region = null), Does.Contain("pack.err.libre.region"));
            Assert.That(Cles(p => p.Id = "Mon Pack"), Does.Contain("pack.err.id"));
            Assert.That(Cles(p => p.Joueurs[1].Region = "NA"), Does.Contain("pack.err.imports"));
            Assert.That(Cles(p => { for (int i = 0; i < 3; i++) p.Joueurs.Add(new PackJoueur { Id = "x" + i, Pseudo = "Extra" + i, Club = "forges", Nat = "FR", Role = "PM" }); }), Does.Contain("pack.err.effectif"));
            Assert.That(Cles(p => { for (int i = 0; i < 16; i++) p.Clubs.Add(new PackClub { Id = "eu" + i, Nom = "Club Europe " + i, Sigle = "E" + i, Region = "EU", C0 = "#000000", C1 = "#ffffff" }); }), Does.Contain("pack.err.region.pleine"));

            // un pack invalide n'est jamais appliqué : le monde ne bouge pas
            var c = Monde(11); string avant = Sauvegarde.Ecrire(c.S);
            var mauvais = Petit(); mauvais.Joueurs[0].Age = 99;
            var err = c.AppliquerPack(mauvais);
            Assert.That(err, Is.Not.Empty); Assert.That(Sauvegarde.Ecrire(c.S), Is.EqualTo(avant));
            // message clair : où, quoi, la borne
            Assert.That(err[0].Texte(), Is.EqualTo("Joueur n°1 « Kalder » · « age » vaut 99 : il doit être entre 15 et 35."));
            Langue.Choisir("en");
            Assert.That(err[0].Texte(), Is.EqualTo("Player #1 “Kalder” · “age” is 99: it must be between 15 and 35."));
        }

        [Test]
        public void FichiersInvalidesRefuses()
        {
            PackMonde.Lire("{ pas du json", out var e1); Assert.That(e1.Select(e => e.Cle), Is.EqualTo(new[] { "pack.err.json" }));
            PackMonde.Lire("{\"format\":\"autre\"}", out var e2); Assert.That(e2.Select(e => e.Cle), Is.EqualTo(new[] { "pack.err.type" }));
            PackMonde.Lire("{\"format\":\"kickdrive-monde\",\"versionFormat\":9}", out var e3); Assert.That(e3.Select(e => e.Cle), Is.EqualTo(new[] { "pack.err.recent" }));
            var t = Petit().Ecrire();
            PackMonde.Lire(t.Replace("\"age\": 21", "\"age\": \"vingt\"").Replace("\"auteur\"", "\"autheur\""), out var e4);
            Assert.That(e4.Select(e => e.Cle), Does.Contain("pack.err.nombre").And.Contain("pack.err.champ.inconnu"));
            PackMonde.Lire(t.Replace("\"aer\":17", "\"aer\":17.5"), out var e5); Assert.That(e5.Select(e => e.Cle), Does.Contain("pack.err.entier"));
            PackMonde.Lire(t.Replace("\"aer\":16", "\"vol\":16"), out var e6); Assert.That(e6.Select(e => e.Cle), Does.Contain("pack.err.attr"));
            // un fichier coupé n'importe où ne fait jamais planter la lecture
            for (int n = 0; n < t.Length; n += 37) Assert.DoesNotThrow(() => PackMonde.Lire(t.Substring(0, n), out _));
            PackMonde.Lire(new string('x', PackMonde.TAILLE_MAX_KO * 1024 + 1), out var e7); Assert.That(e7.Select(e => e.Cle), Is.EqualTo(new[] { "pack.err.taille" }));
        }

        [Test]
        public void TextesDansLesDeuxLangues()
        {
            var fr = JsonNoeud.Lire(Langues("unity-fr.json")).Objet; var en = JsonNoeud.Lire(Langues("unity-en.json")).Objet;
            var cles = fr.Cles.Where(k => k.StartsWith("pack.") || k.StartsWith("u.ed.")).ToList();
            Assert.That(cles.Count, Is.GreaterThan(40));
            foreach (var k in cles) { Assert.That(en.A(k), Is.True, k); Assert.That(fr.Get(k).Texte, Does.Not.Contain("(s)"), k); }
        }
    }
}
