using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kickdrive.Coeur.Carriere;
using Kickdrive.Coeur.Commun;
using NUnit.Framework;

namespace Kickdrive.Coeur.Tests
{
    /// <summary>Lien presse (P12) – mercato (P13) : une seule source de rumeurs, un seul post et une seule ligne de journal par transfert.</summary>
    public class PresseMercatoTests
    {
        static string Langues(string f) => File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "Langues", f));

        [OneTimeSetUp]
        public void Charger()
        {
            Langue.Charger("fr", Langues("fr.json")); Langue.Charger("en", Langues("en.json"));
            Langue.Charger("fr", Langues("unity-fr.json")); Langue.Charger("en", Langues("unity-en.json"));
        }

        static Carriere.Carriere Debut(long graine, int rang)
        {
            var c = new Carriere.Carriere(graine);
            c.NewWorld();
            var eq = TriJs.Trier(c.S.Teams.Valeurs().Where(t => t.Region == "EU").ToList(), (a, b) => b.Rep - a.Rep)[rang];
            c.StartCareer(eq.Id, new OptionsCarriere { Man = "Test" });
            return c;
        }

        static void Pas(Carriere.Carriere c) { if (c.UserMatch() != null) c.SimRest(); else c.Advance(); }

        sealed class Ecoute : IEcouteMercato
        {
            public readonly List<RumeurMercato> R = new List<RumeurMercato>();
            public readonly List<LigneJournal> T = new List<LigneJournal>();
            public void Rumeur(RumeurMercato r) => R.Add(r);
            public void Transfert(LigneJournal l, AnnonceOfficielle a) => T.Add(l);
        }

        static int Num(string id) => int.Parse(id.Substring(1));

        /// <summary>2 saisons sans gestion : chaque transfert couvert = un post et une ligne de journal ; chaque rumeur = un post
        /// signé par un média ; jamais deux rumeurs actives identiques ; un seul « départ » par joueur et par saison.</summary>
        [TestCase(11, 3), TestCase(4242, 9)]
        public void DeuxSaisonsSansDoublon(long graine, int rang)
        {
            var c = Debut(graine, rang);
            Assert.That(c.EcouteursMercato.OfType<PresseMercato>().Count(), Is.EqualTo(1), "la presse écoute le mercato dès la création");
            var e = new Ecoute(); c.EcouteursMercato.Add(e);
            int s0 = c.S.Season, g = 0, transferts = 0, rumeurs = 0;
            var departs = new HashSet<string>();
            while (c.S.Season < s0 + 2 && g++ < 5000)
            {
                int nid = c.Presse().Nid, nl = e.T.Count, nr = e.R.Count, journal = c.S.Merc?.Journal.Count ?? 0;
                bool actif = !c.S.Fired;
                Pas(c);
                var neufs = c.Presse().Fil.Where(p => Num(p.Id) >= nid).ToList();
                var lignes = e.T.Skip(nl).ToList(); var rums = e.R.Skip(nr).ToList();
                if (journal + lignes.Count <= EtatMercato.MAX_JOURNAL) Assert.That(c.S.Merc?.Journal.Count ?? 0, Is.EqualTo(journal + lignes.Count), "une ligne de journal par mouvement");
                if (actif && !c.S.Fired)
                {
                    // transferts : un post par ligne couverte, pas un de plus
                    var couverts = lignes.Where(Carriere.Carriere.PresseCouvre).Select(l => l.Joueur).OrderBy(x => x).ToList();
                    var posts = neufs.Where(p => p.Type == "transfert.media" || p.Type == "signature.media").Select(p => p.Vals["j"]).OrderBy(x => x).ToList();
                    Assert.That(posts, Is.EqualTo(couverts), $"S{c.S.Season} W{c.S.Week} : un post par transfert");
                    transferts += couverts.Count;
                    // rumeurs : un post du média qui la signe
                    var avecPost = rums.Where(r => Carriere.Carriere.PostDeRumeur(r.Type) != null).ToList();
                    var postsR = neufs.Where(p => p.Type.StartsWith("rumeur.")).ToList();
                    Assert.That(postsR.Count, Is.EqualTo(avecPost.Count), $"S{c.S.Season} W{c.S.Week} : un post par rumeur");
                    foreach (var r in avecPost)
                    {
                        Assert.That(r.Media, Is.Not.Null);
                        Assert.That(postsR.Count(p => p.Vals["j"] == r.Joueur && p.Vals["m"] == Carriere.Carriere.MediaNom(r.Media) && p.Type == "rumeur." + Carriere.Carriere.PostDeRumeur(r.Type)), Is.GreaterThanOrEqualTo(1), r.Id);
                    }
                    rumeurs += avecPost.Count;
                }
                foreach (var r in rums.Where(x => x.Type == "depart")) Assert.That(departs.Add(r.Pid + "|" + r.S), Is.True, "un seul départ par joueur et par saison");
                var actives = c.RumeursMercato();
                Assert.That(actives.GroupBy(r => (r.Pid, r.Vers, r.Type)).All(x => x.Count() == 1), Is.True, "pas de rumeur active en double");
                Assert.That(e.R.Select(r => r.Id).Distinct().Count(), Is.EqualTo(e.R.Count), "chaque rumeur n'est publiée qu'une fois");
                Assert.That(c.S.Presse == null || c.S.Presse.Rumeurs.Count == 0, Is.True, "la presse n'a plus de liste à elle");
            }
            TestContext.WriteLine($"{transferts} transferts couverts, {rumeurs} rumeurs publiées, {departs.Count} départs, {c.RumeursActives().Count} actives");
            Assert.That(transferts, Is.GreaterThan(10)); Assert.That(rumeurs, Is.GreaterThan(10));
            // la presse (conférences) et l'écran du mercato lisent les mêmes rumeurs
            Assert.That(c.RumeursActives().Select(r => r.Id), Is.EqualTo(c.RumeursMercato().Select(r => r.Id)));
            // sauvegarde relue à l'identique (média de chaque rumeur compris)
            string t = Sauvegarde.Ecrire(c.S);
            var S2 = Sauvegarde.Lire(t);
            Assert.That(Sauvegarde.Ecrire(S2), Is.EqualTo(t));
            Assert.That(S2.Merc.Rumeurs.Select(r => r.Media), Is.EqualTo(c.S.Merc.Rumeurs.Select(r => r.Media)));
        }

        /// <summary>Le joueur qui veut partir (P11) : la presse sort l'histoire du départ une fois par saison, et son départ fait un seul post.</summary>
        [TestCase(11), TestCase(4242)]
        public void DepartRaconteUneFois(long graine)
        {
            var c = Debut(graine, 7);
            var e = new Ecoute(); c.EcouteursMercato.Add(e);
            var u = c.U();
            var p = u.Roster.Select(c.Pl).OrderByDescending(Carriere.Carriere.Value).First();
            int s0 = c.S.Season, g = 0, postsDepart = 0, postsTransfert = 0;
            while (c.S.Season < s0 + 2 && g++ < 5000)
            {
                if (p.Team == u.Id) c.Rel(p.Id).Depart = c.S.Season;
                int nid = c.Presse().Nid;
                Pas(c);
                var neufs = c.Presse().Fil.Where(x => Num(x.Id) >= nid).ToList();
                postsDepart += neufs.Count(x => x.Type == "rumeur.depart" && x.Vals["j"] == p.Nom);
                postsTransfert += neufs.Count(x => (x.Type == "transfert.media" || x.Type == "signature.media") && x.Vals["j"] == p.Nom);
            }
            var deps = e.R.Where(r => r.Type == "depart" && r.Pid == p.Id).ToList();
            var lignes = e.T.Where(l => l.Pid == p.Id).ToList();
            TestContext.WriteLine($"{p.Nom} : {deps.Count} rumeurs de départ, {postsDepart} posts ; {lignes.Count} mouvements ({string.Join(", ", lignes.Select(l => l.Type))}), {postsTransfert} posts");
            Assert.That(deps.Count, Is.GreaterThanOrEqualTo(1), "la presse parle du départ");
            Assert.That(deps.GroupBy(r => r.S).All(x => x.Count() == 1), Is.True, "une seule fois par saison");
            Assert.That(postsDepart, Is.EqualTo(deps.Count));
            Assert.That(postsTransfert, Is.EqualTo(lignes.Count(Carriere.Carriere.PresseCouvre)), "un post par mouvement");
        }

        /// <summary>Une sauvegarde d'avant le lien (rumeurs dans « presse ») : elles passent dans le mercato, rien n'est perdu ni doublé.</summary>
        [Test]
        public void VieilleSauvegardeDePresseMigree()
        {
            var c = Debut(77, 2);
            for (int i = 0; i < 3; i++) Pas(c);
            var u = c.U(); var p = c.Pl(u.Roster[0]);
            var o = Sauvegarde.EnJson(c.S);
            o.Retirer("merc");
            var pr = o.Get("presse").Objet;
            var rum = new JsonTableau();
            JsonObjet R(string id, string ty, string etat)
            {
                var j = new JsonObjet();
                j["id"] = JsonNoeud.De(id); j["s"] = JsonNoeud.De(1); j["w"] = JsonNoeud.De(2); j["pid"] = JsonNoeud.De(p.Id); j["n"] = JsonNoeud.De(p.Nom);
                j["c"] = JsonNoeud.De(u.Id); j["vers"] = JsonNoeud.De("autre"); j["ty"] = JsonNoeud.De(ty); j["m"] = JsonNoeud.De("cercle"); j["e"] = JsonNoeud.De(etat); j["f"] = JsonNoeud.De(81);
                return j;
            }
            rum.Add(R("r9", "offre", "active")); rum.Add(R("r4", "depart", "expiree"));
            pr["rum"] = rum;
            var S = Sauvegarde.Lire(o.Ecrire());
            Assert.That(S.Presse.Rumeurs, Is.Empty);
            Assert.That(S.Merc, Is.Not.Null);
            Assert.That(S.Merc.Rumeurs.Count, Is.EqualTo(2));
            var a = S.Merc.Rumeurs.Last();
            Assert.That(a.Type, Is.EqualTo("offre")); Assert.That(a.Etat, Is.EqualTo("active")); Assert.That(a.Club, Is.True);
            Assert.That(a.Fiab, Is.EqualTo(81)); Assert.That(a.Media, Is.EqualTo("cercle")); Assert.That(Langue.Existe(a.Cle), Is.True, a.Cle);
            Assert.That(S.Merc.Rumeurs[0].Etat, Is.EqualTo("dementie"));
            string t = Sauvegarde.Ecrire(S);
            Assert.That(Sauvegarde.Ecrire(Sauvegarde.Lire(t)), Is.EqualTo(t));
            var c2 = new Carriere.Carriere(77) { S = S };
            Assert.That(c2.RumeursSurJoueur(p.Id).Select(r => r.Id), Does.Contain(a.Id));
        }
    }
}
