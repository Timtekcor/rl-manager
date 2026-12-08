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
    /// <summary>P11 · Personnalités et discussions (#417) : caractère, convocations, promesses, mémoire, événements de vestiaire.</summary>
    public class VestiaireTests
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

        static Carriere.Carriere Debut(long graine)
        {
            var c = new Carriere.Carriere(graine);
            c.NewWorld();
            var eq = TriJs.Trier(c.S.Teams.Valeurs().Where(t => t.Region == "EU").ToList(), (a, b) => b.Rep - a.Rep)[7];
            c.StartCareer(eq.Id, new OptionsCarriere { Man = "Test" });
            return c;
        }

        /// <summary>Avance d'une semaine (en jouant les séries du club s'il y a un tournoi) ; garde les titulaires choisis.</summary>
        static void Semaine(Carriere.Carriere c, List<string> titulaires = null)
        {
            int s = c.S.Season, w = c.S.Week, g = 0;
            while (c.S.Season == s && c.S.Week == w && g++ < 50)
            {
                if (titulaires != null) c.U().Starters = titulaires.ToList();
                if (c.UserMatch() != null) { c.SimRest(); continue; }
                c.Advance();
            }
        }

        /// <summary>Ajoute un agent libre local à l'effectif (4e joueur) pour pouvoir le laisser sur le banc.</summary>
        static Joueur Remplacant(Carriere.Carriere c)
        {
            var u = c.U();
            var p = c.S.Players.Valeurs().First(x => x.Team == null && x.Region == u.Region);
            c.Sign(p, u, Carriere.Carriere.Ask(p), c.S.Season + 1);
            return p;
        }

        static string Signature(Caractere k) => $"{k.Ambition},{k.Ego},{k.Loyaute},{k.SangFroid},{k.Pro},{k.Leadership},{k.Archetype},{string.Join("/", k.Tags)}";

        [TestCase(11), TestCase(4242)]
        public void CaractereStableEtVarie(long graine)
        {
            var c = Debut(graine);
            var avant = c.S.Players.Valeurs().ToDictionary(p => p.Id, p => Signature(Personnalites.De(p)));
            long h = c.H.Graine;
            foreach (var p in c.S.Players.Valeurs()) Assert.That(Signature(Personnalites.De(p)), Is.EqualTo(avant[p.Id]), "même joueur, même caractère");
            Assert.That(c.H.Graine, Is.EqualTo(h), "le caractère ne tire rien dans le hasard du jeu");
            // une vieille sauvegarde (sans « vest ») relue donne le même caractère
            var S2 = Sauvegarde.Lire(Sauvegarde.Ecrire(c.S));
            foreach (var p in S2.Players.Valeurs()) Assert.That(Signature(Personnalites.De(p)), Is.EqualTo(avant[p.Id]));
            // assez de variété : au moins 8 portraits, aucun au-dessus de 45 %
            var arch = c.S.Players.Valeurs().GroupBy(p => Personnalites.De(p).Archetype).ToDictionary(g => g.Key, g => g.Count());
            TestContext.WriteLine(string.Join(", ", arch.OrderByDescending(x => x.Value).Select(x => $"{x.Key} {x.Value}")));
            Assert.That(arch.Count, Is.GreaterThanOrEqualTo(8));
            Assert.That(arch.Values.Max(), Is.LessThan(c.S.Players.Count * .45));
            foreach (var p in c.S.Players.Valeurs())
            {
                var k = Personnalites.De(p);
                Assert.That(Langue.Existe("p11.arch." + k.Archetype), Is.True, k.Archetype);
                foreach (var t in k.Tags) Assert.That(Langue.Existe("p11.tag." + t), Is.True, t);
                foreach (var (nom, niv) in Personnalites.Facettes(k)) { Assert.That(Langue.Existe(nom), Is.True); Assert.That(Langue.Existe(niv), Is.True); }
            }
        }

        [Test]
        public void RecadrerUnEgoFortOuUnProCalme()
        {
            var c = Debut(11); var u = c.U();
            var tous = c.S.Players.Valeurs().Where(p => p.Team == null || p.Team == u.Id).ToList();
            var star = tous.OrderByDescending(p => Personnalites.De(p).Ego).First();
            var pro = tous.Where(p => p != star).OrderBy(p => Personnalites.De(p).Ego).First();
            // on fixe le reste du caractère : la star sans rigueur et nerveuse, l'autre pro et calme
            star.A[Attr.Pro] = 5; star.Tilt = 16; pro.A[Attr.Pro] = 17; pro.Tilt = 4;
            foreach (var p in new[] { star, pro }) if (p.Team != u.Id) c.Sign(p, u, Carriere.Carriere.Ask(p), c.S.Season + 1);
            foreach (var p in new[] { star, pro }) { p.Mor = 60; c.Rel(p.Id).Conf = 50; }
            Assert.That(Personnalites.De(star).Ego, Is.GreaterThanOrEqualTo(15));
            Assert.That(Personnalites.De(pro).Ego, Is.LessThanOrEqualTo(8));
            var rs = c.Convoquer(star.Id, "recadrer"); var rp = c.Convoquer(pro.Id, "recadrer");
            Assert.That(rs.Ok && rp.Ok, Is.True);
            Assert.That(rs.Ton, Is.EqualTo("neg"), "la star se braque");
            Assert.That(rp.Ton, Is.Not.EqualTo("neg"), "le pro calme accepte");
            Assert.That(rs.DMor, Is.LessThan(rp.DMor)); Assert.That(rs.DConf, Is.LessThan(rp.DConf));
            Assert.That(c.Rel(star.Id).Rancune, Is.GreaterThan(0));
            Assert.That(Langue.Existe(rs.Cle) && Langue.Existe(rp.Cle), Is.True);
            Assert.That(c.Rel(star.Id).Souv[0].Sujet, Is.EqualTo("recadrer"), "il s'en souvient");
            // une convocation par joueur toutes les 2 semaines
            var again = c.Convoquer(star.Id, "feliciter");
            Assert.That(again.Ok, Is.False); Assert.That(again.Cle, Is.EqualTo("p11.indispo.recent"));
        }

        [Test]
        public void PromesseNonTenueOuTenue()
        {
            var c = Debut(4242); var u = c.U();
            var banc = Remplacant(c); var autre = Remplacant(c);
            Assert.That(u.Roster.Count, Is.GreaterThanOrEqualTo(5));
            var r1 = c.Convoquer(banc.Id, "titulaire"); var r2 = c.Convoquer(autre.Id, "titulaire");
            Assert.That(r1.Promesse, Is.Not.Null); Assert.That(r2.Promesse, Is.Not.Null);
            Assert.That(c.Convoquer(banc.Id, "rotation").Ok, Is.False, "pas deux promesses à la fois");
            double conf0 = c.Rel(banc.Id).Conf, gr0 = c.Rel(autre.Id).Gratitude, conf1 = c.Rel(autre.Id).Conf;
            // « autre » joue chaque semaine, « banc » jamais
            var tit = new List<string> { autre.Id }.Concat(u.Roster.Where(x => x != banc.Id && x != autre.Id).Take(2)).ToList();
            int nb0 = c.S.Inbox.Count;
            double mor = 0;
            for (int i = 0; i < 4; i++) { mor = banc.Mor; Semaine(c, tit); }
            Assert.That(r1.Promesse.Etat, Is.EqualTo("rompue"));
            Assert.That(r2.Promesse.Etat, Is.EqualTo("tenue"));
            var rb = c.Rel(banc.Id);
            Assert.That(rb.Conf, Is.LessThan(conf0 - 10), "confiance en chute");
            Assert.That(rb.Rancune, Is.GreaterThanOrEqualTo(2));
            Assert.That(rb.Souv.Any(s => s.Sujet == "promesse_rompue"));
            Assert.That(c.Rel(autre.Id).Conf, Is.GreaterThan(conf1));
            Assert.That(c.S.Inbox.Any(m => m.Title.Contains(banc.Nom) && (m.Title.Contains("Promesse non tenue") || m.Title.Contains("demande à partir"))), "un message annonce la promesse rompue");
            Assert.That(c.S.Inbox.Any(m => m.Title == "Promesse tenue envers " + autre.Nom));
        }

        [Test]
        public void PromesseRompueAvecUnAmbitieuxDonneUneDemandeDeDepart()
        {
            var c = Debut(11); var u = c.U();
            var p = Remplacant(c); p.Amb = 18; Remplacant(c);
            Assert.That(Personnalites.De(p).Ambition, Is.GreaterThanOrEqualTo(15));
            var pr = c.Convoquer(p.Id, "titulaire").Promesse;
            var tit = u.Roster.Where(x => x != p.Id).Take(3).ToList();
            for (int i = 0; i < 4 && pr.Etat == "cours"; i++) Semaine(c, tit);
            Assert.That(pr.Etat, Is.EqualTo("rompue"), "rompue dès qu'elle ne peut plus être tenue (2 semaines sur le banc)");
            Assert.That(c.VeutPartir(p.Id), Is.True, "demande de départ gardée pour le mercato (P13)");
            var m = c.S.Inbox.FirstOrDefault(x => x.Act != null && x.Act.Type == "vest" && x.Act.Pid == p.Id && x.Act.From == "depart");
            Assert.That(m, Is.Not.Null);
            CollectionAssert.AreEqual(new[] { "rassurer", "ouvrir" }, Carriere.Carriere.ChoixMessage(m));
            var r = c.RepondreVestiaire(m.Id, "ouvrir");
            Assert.That(r.Ok, Is.True); Assert.That(m.Act.Done, Is.True); Assert.That(r.Depart, Is.True);
            Assert.That(Carriere.Carriere.ChoixMessage(m), Is.Empty);
        }

        [Test]
        public void MessageSansReponseEtAugmentation()
        {
            var c = Debut(4242); var u = c.U(); var p = c.Pl(u.Roster[0]);
            var m = c.NewsAdd("t", "b", new ActionMessage { Type = "vest", Pid = p.Id, From = "salaire", Sal = p.Ct.Sal + 500 });
            double sal = p.Ct.Sal;
            var r = c.RepondreVestiaire(m.Id, "augmenter");
            Assert.That(r.Ok, Is.True); Assert.That(p.Ct.Sal, Is.EqualTo(sal + 500)); Assert.That(r.Ton, Is.Not.EqualTo("neg"));
            // un message ignoré deux semaines est classé, et le joueur s'en souvient
            var q = c.Pl(u.Roster[1]); double conf = c.Rel(q.Id).Conf;
            var m2 = c.NewsAdd("t", "b", new ActionMessage { Type = "vest", Pid = q.Id, From = "temps" });
            Semaine(c); Semaine(c);
            Assert.That(m2.Act.Done, Is.Null, "encore 2 semaines pour répondre");
            Semaine(c);
            Assert.That(m2.Act.Done, Is.True);
            Assert.That(c.Rel(q.Id).Souv.Any(s => s.Sujet == "ignore"));
            Assert.That(c.Rel(q.Id).Conf, Is.LessThan(conf));
        }

        [Test]
        public void SauvegardeGardeRelationsEtPromesses()
        {
            var c = Debut(11); var u = c.U();
            var p = Remplacant(c); var q = c.Pl(u.Roster[0]);
            c.Convoquer(p.Id, "rotation"); c.Convoquer(q.Id, "feliciter");
            c.Rel(q.Id).Depart = c.S.Season;
            Semaine(c); Semaine(c);
            string j1 = Sauvegarde.Ecrire(c.S);
            var S2 = Sauvegarde.Lire(j1);
            Assert.That(S2.Vest, Is.Not.Null);
            Assert.That(Sauvegarde.Ecrire(S2), Is.EqualTo(j1), "relue puis réécrite à l'identique");
            var a = c.S.Vest; var b = S2.Vest;
            Assert.That(b.Graine, Is.EqualTo(a.Graine)); Assert.That(b.DerEv, Is.EqualTo(a.DerEv)); CollectionAssert.AreEqual(a.Evs, b.Evs);
            foreach (var id in a.Rel.Cles)
            {
                var x = a.Rel[id]; var y = b.Rel[id];
                Assert.That(y.Conf, Is.EqualTo(x.Conf)); Assert.That(y.Rancune, Is.EqualTo(x.Rancune)); Assert.That(y.Gratitude, Is.EqualTo(x.Gratitude));
                Assert.That(y.Depart, Is.EqualTo(x.Depart)); Assert.That(y.DerDisc, Is.EqualTo(x.DerDisc)); Assert.That(y.Banc, Is.EqualTo(x.Banc));
                Assert.That(y.Souv.Select(s => $"{s.S}/{s.W}/{s.Sujet}/{s.Ton}"), Is.EqualTo(x.Souv.Select(s => $"{s.S}/{s.W}/{s.Sujet}/{s.Ton}")));
            }
            var pa = a.Prom.Single(x => x.Pid == p.Id); var pb = b.Prom.Single(x => x.Pid == p.Id);
            Assert.That($"{pb.Type}/{pb.Etat}/{pb.Debut}/{pb.Duree}/{pb.Seuil}/{pb.Vues}/{pb.Tenues}", Is.EqualTo($"{pa.Type}/{pa.Etat}/{pa.Debut}/{pa.Duree}/{pa.Seuil}/{pa.Vues}/{pa.Tenues}"));
            // une partie sans vestiaire n'écrit pas la clé
            var c2 = Debut(4242);
            Assert.That(Sauvegarde.Ecrire(c2.S).Contains("\"vest\""), Is.False);
        }

        /// <summary>1 à 3 événements de vestiaire par mois de jeu (4,33 semaines) sur 2 saisons, jamais plus de 3 en 4 semaines.</summary>
        [TestCase(11), TestCase(4242), TestCase(987654), TestCase(2027)]
        public void FrequenceDesEvenementsSurDeuxSaisons(long graine)
        {
            var c = Debut(graine);
            int s0 = c.S.Season, actives = 0, g = 0;
            while (c.S.Season < s0 + 2 && g++ < 3000)
            {
                if (c.UserMatch() != null) { c.SimRest(); continue; }
                bool actif = !c.S.Fired; int w = c.S.Week, s = c.S.Season;
                c.Advance();
                if (actif && (c.S.Week != w || c.S.Season != s)) actives++;
            }
            var evs = c.S.Vest.Evs;
            double parMois = evs.Count / (actives / 4.33);
            TestContext.WriteLine($"graine {graine} : {evs.Count} événements en {actives} semaines actives, {parMois:0.00} par mois");
            Assert.That(parMois, Is.InRange(1.0, 3.0));
            foreach (int w in evs) Assert.That(evs.Count(x => x >= w && x < w + 4), Is.LessThanOrEqualTo(3), "pas de rafale");
            foreach (var m in c.S.Inbox.Where(x => x.Act != null && x.Act.Type == "vest")) Assert.That(new[] { "temps", "salaire", "depart" }, Does.Contain(m.Act.From));
        }

        /// <summary>Chaque message de vestiaire écrit en français par le cœur se traduit en anglais (modèles coeur.p11.*).</summary>
        [Test]
        public void MessagesTraduits()
        {
            var fr = JsonNoeud.Lire(Langues("unity-fr.json")).Objet;
            int n = 0;
            foreach (var k in fr.Cles.Where(k => k.StartsWith("coeur.p11.")))
            {
                var v = new (string, object)[] { ("j", "Zenix"), ("k", "Voltaro"), ("n", 4), ("s", "2 400 €") };
                Langue.Choisir("fr"); string f = Langue.TxFr(k, v);
                Langue.Choisir("en"); string e = Langue.Coeur(f, out bool ok);
                Assert.That(ok, Is.True, k); Assert.That(e, Is.EqualTo(Langue.Tx(k, v)), k);
                Assert.That(Langue.TxFr(k, v), Is.EqualTo(f), "le cœur écrit en français quelle que soit la langue");
                n++;
            }
            Assert.That(n, Is.GreaterThan(40));
            // toutes les réponses existent dans les deux langues, 3 variantes par cas
            foreach (var s in Carriere.Carriere.SUJETS.Concat(Carriere.Carriere.SUJETS_MESSAGE))
                foreach (var t in new[] { "pos", "neu", "neg" })
                    for (int i = 1; i <= 3; i++) Assert.That(fr.A($"p11.rep.{s}.{t}.{i}"), Is.True, $"p11.rep.{s}.{t}.{i}");
        }
    }
}
