using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Kickdrive.Coeur.Carriere;
using Kickdrive.Coeur.Commun;
using Kickdrive.Coeur.Moteur;
using NUnit.Framework;

namespace Kickdrive.Coeur.Tests
{
    /// <summary>P12 · Presse et fil social inventé (#418) : conférences, effets selon le caractère, fil Flux, rumeurs, articles, sauvegarde.</summary>
    public class PresseTests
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

        /// <summary>Carrière avec le club de rang r (0 = le meilleur) d'Europe.</summary>
        static Carriere.Carriere Debut(long graine, int rang = 0)
        {
            var c = new Carriere.Carriere(graine);
            c.NewWorld();
            var eq = TriJs.Trier(c.S.Teams.Valeurs().Where(t => t.Region == "EU").ToList(), (a, b) => b.Rep - a.Rep)[rang];
            c.StartCareer(eq.Id, new OptionsCarriere { Man = "Test" });
            return c;
        }

        /// <summary>Un pas de jeu : la série du club s'il y en a une, sinon la semaine suivante.</summary>
        static void Pas(Carriere.Carriere c) { if (c.UserMatch() != null) c.SimRest(); else c.Advance(); }

        static void Saisons(Carriere.Carriere c, int fin, Action<Carriere.Carriere> apres = null)
        {
            int g = 0;
            while (c.S.Season < fin && g++ < 4000) { Pas(c); apres?.Invoke(c); }
        }

        static void SansAccolade(string t, string ou) { Assert.That(t, Does.Not.Contain("{"), ou); Assert.That(t, Does.Not.StartWith("presse."), ou); Assert.That(t, Does.Not.StartWith("coeur."), ou); }

        [Test]
        public void TousLesTextesExistentEnFrancaisEtEnAnglais()
        {
            var fr = JsonNoeud.Lire(Langues("unity-fr.json")).Objet; var en = JsonNoeud.Lire(Langues("unity-en.json")).Objet;
            void Existe(string k) { Assert.That(fr.A(k), Is.True, k + " (fr)"); Assert.That(en.A(k), Is.True, k + " (en)"); }
            foreach (var kv in Carriere.Carriere.VARIANTES_POST)
            {
                Assert.That(kv.Value, Is.GreaterThanOrEqualTo(8), kv.Key);
                for (int i = 1; i <= kv.Value; i++) Existe($"presse.post.{kv.Key}.{i}");
                Assert.That(fr.A($"presse.post.{kv.Key}.{kv.Value + 1}"), Is.False, kv.Key + " : variantes en trop non utilisées");
            }
            foreach (var kv in Carriere.Carriere.VARIANTES_ART)
            {
                Assert.That(kv.Value, Is.GreaterThanOrEqualTo(6), kv.Key);
                for (int i = 1; i <= kv.Value; i++) { Existe($"coeur.presse.art.{kv.Key}.{i}.t"); Existe($"coeur.presse.art.{kv.Key}.{i}.c"); }
            }
            foreach (var su in Carriere.Carriere.SUJETS_PRESSE)
            {
                for (int i = 1; i <= Carriere.Carriere.VARIANTES_QUESTION; i++) Existe($"presse.conf.q.{su}.{i}");
                foreach (var ton in Carriere.Carriere.TONS)
                {
                    Assert.That(Carriere.Carriere.EFFETS_PRESSE.ContainsKey(su + "." + ton), su + "." + ton);
                    for (int i = 1; i <= Carriere.Carriere.VARIANTES_REPONSE; i++) Existe($"presse.conf.r.{su}.{ton}.{i}");
                }
            }
            foreach (var ton in Carriere.Carriere.TONS) { Existe("presse.ton." + ton); Existe("presse.ton." + ton + ".d"); for (int i = 1; i <= 3; i++) Existe($"presse.conf.reac.{ton}.{i}"); }
            for (int i = 1; i <= 5; i++) { Existe("presse.fans." + i); Existe("presse.att." + i); }
            // aucune vraie marque ni réseau réel dans les textes de la presse
            var interdits = new Regex(@"(?i)twitter|twitch|reddit|youtube|tiktok|instagram|facebook|discord|rocket league|rlcs|psyonix|epic games|\bx\.com");
            foreach (var o in new[] { fr, en })
                foreach (var k in o.Cles.Where(k => k.StartsWith("presse.") || k.StartsWith("coeur.presse.")))
                    Assert.That(interdits.IsMatch(o.Get(k).Texte), Is.False, k);
        }

        [Test]
        public void ConferenceAvantUnMajor()
        {
            var c = Debut(11);
            ConferencePresse conf = null; int g = 0;
            while (conf == null && g++ < 400)
            {
                Pas(c);
                conf = c.ConferenceEnAttente();
                if (conf != null && conf.Contexte != "major") conf = null;
            }
            Assert.That(conf, Is.Not.Null, "une conférence avant le Major de printemps");
            Assert.That(conf.Moment, Is.EqualTo("avant"));
            Assert.That(conf.Q.Count, Is.InRange(2, 4));
            Assert.That(conf.Q[0].Sujet, Is.EqualTo("objectif"));
            Assert.That(Carriere.Carriere.MEDIAS.Any(m => m.cle == conf.Media), Is.True);
            var msg = c.S.Inbox.First(m => m.Id == conf.Msg);
            Assert.That(msg.Act.Type, Is.EqualTo("presse")); Assert.That(msg.Act.From, Is.EqualTo("conf")); Assert.That(msg.Act.Pid, Is.EqualTo(conf.Id));
            Assert.That(msg.Act.Done, Is.Not.True);
            foreach (var lg in new[] { "fr", "en" })
            {
                Langue.Choisir(lg);
                foreach (var q in conf.Q) SansAccolade(Carriere.Carriere.Rendu(q.Cle, q.Vals), q.Cle);
                SansAccolade(Langue.Coeur(msg.Title), msg.Title); SansAccolade(Langue.Coeur(msg.Body), msg.Body);
            }
            Langue.Choisir("fr");
            // le message et la conférence survivent à une sauvegarde
            var S2 = Sauvegarde.Lire(Sauvegarde.Ecrire(c.S));
            Assert.That(S2.Inbox.First(m => m.Id == conf.Msg).Act.Pid, Is.EqualTo(conf.Id));
            Assert.That(S2.Presse.Confs.First(x => x.Id == conf.Id).Q.Count, Is.EqualTo(conf.Q.Count));
            // on répond à tout : la conférence se ferme, un article et une réaction des fans paraissent
            int articles = c.Articles().Count; var refus = c.RepondreConference(conf.Id, 0, "arrogant");
            Assert.That(refus.Ok, Is.False);
            for (int i = 0; i < conf.Q.Count; i++)
            {
                var r = c.RepondreConference(conf.Id, i, Carriere.Carriere.TONS[i % 3]);
                Assert.That(r.Ok, Is.True); SansAccolade(Carriere.Carriere.Rendu(r.Cle, conf.Q[i].Vals), r.Cle); SansAccolade(Langue.Tx(r.Reaction), r.Reaction);
                Assert.That(r.Finie, Is.EqualTo(i == conf.Q.Count - 1));
            }
            Assert.That(c.RepondreConference(conf.Id, 0, "prudent").Ok, Is.False, "on ne répond pas deux fois");
            Assert.That(conf.Etat, Is.EqualTo("faite"));
            Assert.That(msg.Act.Done, Is.True);
            Assert.That(c.Articles().Count, Is.EqualTo(articles + 1));
            Assert.That(c.Articles()[0].Type, Does.StartWith("conf_"));
            Assert.That(c.S.Presse.AttEvent, Is.EqualTo(conf.Event), "l'objectif annoncé devient une attente des fans");
        }

        static Caractere K(int amb, int ego, int loy, int sf, int pro, int lead) => new Caractere { Ambition = amb, Ego = ego, Loyaute = loy, SangFroid = sf, Pro = pro, Leadership = lead };

        [Test]
        public void ConsequencesSelonLeCaractere()
        {
            var star = K(16, 18, 6, 6, 8, 9);     // star capricieuse, nerveuse
            var pro = K(10, 5, 16, 16, 17, 12);   // pro modeste et calme
            // accuser les joueurs après une défaite : la star le vit très mal, le pro l'encaisse
            double s = Carriere.Carriere.EffetEquipe(star, "defaite", "piquant"), p = Carriere.Carriere.EffetEquipe(pro, "defaite", "piquant");
            Assert.That(s, Is.LessThan(-5)); Assert.That(p, Is.GreaterThan(s + 3));
            // tout prendre sur soi : le groupe apprécie, surtout les fidèles
            Assert.That(Carriere.Carriere.EffetEquipe(pro, "defaite", "prudent"), Is.GreaterThan(Carriere.Carriere.EffetEquipe(star, "defaite", "prudent")));
            // critiquer un joueur en public : l'ego blessé chute, le pro se remet au travail
            Assert.That(Carriere.Carriere.EffetCible(star, "joueur", "piquant"), Is.LessThan(Carriere.Carriere.EffetCible(pro, "joueur", "piquant") - 4));
            // l'encenser : l'ego adore
            Assert.That(Carriere.Carriere.EffetCible(star, "joueur", "confiant"), Is.GreaterThan(Carriere.Carriere.EffetCible(pro, "joueur", "confiant")));
            // l'ambition annoncée met la pression sur les nerveux
            Assert.That(Carriere.Carriere.EffetEquipe(K(10, 10, 10, 4, 10, 10), "objectif", "confiant"), Is.LessThan(Carriere.Carriere.EffetEquipe(K(10, 10, 10, 14, 10, 10), "objectif", "confiant")));
            // « personne n'est intouchable » blesse le fidèle plus que le mercenaire
            Assert.That(Carriere.Carriere.EffetCible(pro, "avenir", "piquant"), Is.LessThan(Carriere.Carriere.EffetCible(K(15, 10, 5, 10, 10, 10), "avenir", "piquant")));

            // dans une vraie conférence, chaque joueur reçoit l'effet de son caractère ; fans, propriétaire et adversaire bougent
            var c = Debut(4242); int g = 0;
            while (c.ConferenceEnAttente() == null && g++ < 400) Pas(c);
            var conf = c.ConferenceEnAttente(); Assert.That(conf, Is.Not.Null);
            var u = c.U(); var mor = u.Roster.ToDictionary(id => id, id => c.Pl(id).Mor);
            double fans = c.S.Presse.Fans, prop = c.S.Board.Conf;
            var adv = c.Team(conf.Adv); var advMor = adv?.Starters.ToDictionary(id => id, id => c.Pl(id).Mor);
            var q = conf.Q[0];
            var r = c.RepondreConference(conf.Id, 0, "piquant");
            Assert.That(r.Ok, Is.True);
            foreach (var id in u.Roster)
            {
                var k = Personnalites.De(c.Pl(id));
                double att = q.Pid == id ? Carriere.Carriere.EffetCible(k, q.Sujet, "piquant") : Carriere.Carriere.EffetEquipe(k, q.Sujet, "piquant");
                Assert.That(c.Pl(id).Mor, Is.EqualTo(Math.Max(5, Math.Min(100, mor[id] + att))).Within(1e-9), id);
            }
            var e = Carriere.Carriere.EFFETS_PRESSE[q.Sujet + ".piquant"];
            Assert.That(c.S.Presse.Fans, Is.EqualTo(Math.Max(0, Math.Min(100, fans + e.fans))).Within(1e-9));
            Assert.That(c.S.Board.Conf, Is.EqualTo(Math.Max(0, Math.Min(100, prop + e.proprio))).Within(1e-9));
            if (adv != null && e.motiv != 0) foreach (var id in adv.Starters) Assert.That(c.Pl(id).Mor, Is.GreaterThanOrEqualTo(advMor[id]), "l'adversaire est piqué au vif");
        }

        /// <summary>Fil sur 2 saisons : assez vivant, varié (pas deux textes identiques d'affilée, aucune variante reprise avant d'avoir
        /// fait le tour), rendu sans trou en français et en anglais, et le hasard du monde n'est pas touché.</summary>
        [TestCase(11), TestCase(4242), TestCase(987654)]
        public void FilSurDeuxSaisonsNonRepetitif(long graine)
        {
            var c = Debut(graine, 1);
            var vus = new HashSet<string>(); var posts = new List<PostFlux>(); var arts = new List<ArticlePresse>();
            var vusA = new HashSet<string>(); var confs = new Dictionary<string, string>();
            Saisons(c, 3, cc =>
            {
                if (cc.S.Presse == null) return;
                foreach (var p in cc.S.Presse.Fil.AsEnumerable().Reverse()) if (vus.Add(p.Id)) posts.Add(p);
                foreach (var a in cc.S.Presse.Articles.AsEnumerable().Reverse()) if (vusA.Add(a.Id)) arts.Add(a);
                foreach (var x in cc.S.Presse.Confs) confs[x.Id] = x.Moment + "/" + x.Contexte + "/" + x.Q.Count;
            });
            Assert.That(c.S.Season, Is.EqualTo(3));
            TestContext.WriteLine($"{posts.Count} posts, {arts.Count} articles, {c.S.Presse.Rumeurs.Count} rumeurs, {posts.Select(p => p.Type).Distinct().Count()} types de posts");
            TestContext.WriteLine("conférences : " + string.Join(", ", confs.Values));
            Assert.That(confs.Count, Is.InRange(2, 30), "des conférences pour les grands rendez-vous, pas à chaque match");
            Assert.That(posts.Count, Is.InRange(100, 1200), "un fil vivant mais pas envahissant (≈ 3 à 30 posts par semaine)");
            Assert.That(posts.Select(p => p.Type).Distinct().Count(), Is.GreaterThanOrEqualTo(12));
            Assert.That(arts.Count, Is.GreaterThanOrEqualTo(4));
            // textes identiques consécutifs (en français, valeurs comprises)
            var txt = posts.Select(p => Carriere.Carriere.Rendu(p.Cle, p.Vals)).ToList();
            int pareils = 0; for (int i = 1; i < txt.Count; i++) if (txt[i] == txt[i - 1]) pareils++;
            double taux = pareils / (double)Math.Max(1, txt.Count - 1);
            TestContext.WriteLine($"textes identiques consécutifs : {pareils} ({taux:P1}) ; textes distincts : {txt.Distinct().Count()} sur {txt.Count}");
            Assert.That(taux, Is.LessThan(.01));
            Assert.That(txt.Distinct().Count(), Is.GreaterThan(txt.Count * .8));
            // pour un même type, une variante n'est jamais reprise dans les n − 2 utilisations suivantes
            foreach (var grp in posts.GroupBy(p => p.Type))
            {
                var l = grp.Select(p => p.Cle).ToList(); int n = grp.Key.StartsWith("leg.") ? Carriere.Carriere.VariantesPostLeg(grp.Key) : Carriere.Carriere.VARIANTES_POST[grp.Key];
                for (int i = 0; i < l.Count; i++) for (int j = i + 1; j < Math.Min(l.Count, i + n - 1); j++) Assert.That(l[j], Is.Not.EqualTo(l[i]), $"{grp.Key} reprise trop tôt");
            }
            // tout s'affiche dans les deux langues
            foreach (var lg in new[] { "fr", "en" })
            {
                Langue.Choisir(lg);
                foreach (var p in posts) SansAccolade(Carriere.Carriere.Rendu(p.Cle, p.Vals), p.Cle);
                foreach (var a in arts) { SansAccolade(Carriere.Carriere.Rendu(a.Cle + ".t", a.Vals), a.Cle); SansAccolade(Carriere.Carriere.Rendu(a.Cle + ".c", a.Vals), a.Cle); }
            }
            // les messages de presse de la boîte (écrits en français par le cœur) sont entièrement traduits
            Langue.Choisir("en");
            foreach (var m in c.S.Inbox.Where(m => m.Act?.Type == "presse"))
                foreach (var t in new[] { m.Title, m.Body }) { string en = Langue.Coeur(t, out bool ok); Assert.That(ok, Is.True, t); Assert.That(en, Is.Not.EqualTo(t), t); }
            Langue.Choisir("fr");
            // la boîte reste calme : conférences et articles à la une seulement, une poignée par saison
            int boite = c.S.Inbox.Count(m => m.Act?.Type == "presse");
            Assert.That(arts.Count(a => a.Une), Is.LessThan(30));
            TestContext.WriteLine($"messages de presse dans la boîte : {boite}, à la une : {arts.Count(a => a.Une)}");
            // même graine, même presse
            var c2 = Debut(graine, 1); Saisons(c2, 3);
            Assert.That(c2.S.Presse.Fil.Select(p => p.Cle + Carriere.Carriere.Rendu(p.Cle, p.Vals)), Is.EqualTo(c.S.Presse.Fil.Select(p => p.Cle + Carriere.Carriere.Rendu(p.Cle, p.Vals))));
            Assert.That(c2.H.Graine, Is.EqualTo(c.H.Graine));
        }

        [Test]
        public void RumeursApi()
        {
            var c = Debut(11, 5); c.Advance();
            var u = c.U(); var p = c.Pl(u.Roster[0]);
            var grand = c.S.Teams.Valeurs().Where(t => t.Id != u.Id).OrderByDescending(t => t.Rep).First();
            int fil = c.Presse().Fil.Count;
            var r = c.PublierRumeur(p.Id, grand.Id, "offre", 77, "cercle");
            Assert.That(r, Is.Not.Null);
            Assert.That(r.Fiab, Is.EqualTo(77)); Assert.That(r.Media, Is.EqualTo("cercle")); Assert.That(r.Etat, Is.EqualTo("active"));
            Assert.That(r.De, Is.EqualTo(u.Id)); Assert.That(r.Club, Is.True); Assert.That(r.Vers, Is.EqualTo(grand.Id));
            Assert.That(c.RumeursMercato().Select(x => x.Id), Does.Contain(r.Id), "une seule source : la rumeur est celle du mercato");
            Assert.That(c.Presse().Fil.Count, Is.EqualTo(fil + 1), "un post du média");
            Assert.That(c.Presse().Fil[0].Type, Is.EqualTo("rumeur.offre"));
            Assert.That(c.RumeursSurJoueur(p.Id).Select(x => x.Id), Does.Contain(r.Id));
            Assert.That(c.PublierRumeur(p.Id, grand.Id, "offre").Id, Is.EqualTo(r.Id), "pas de doublon");
            Assert.That(c.PublierRumeur("inconnu", grand.Id), Is.Null);
            Assert.That(c.PublierRumeur(p.Id, grand.Id, "nimporte"), Is.Null);
            var r2 = c.PublierRumeur(p.Id, null, "depart");
            Assert.That(r2.Fiab, Is.InRange(5, 95));
            Assert.That(c.RumeursActives().Count, Is.GreaterThanOrEqualTo(2));
            Assert.That(c.ResoudreRumeur(r2.Id, false), Is.True); Assert.That(r2.Etat, Is.EqualTo("dementie"));
            Assert.That(c.ResoudreRumeur(r2.Id, true), Is.False, "déjà close");
            Assert.That(c.RumeursSurJoueur(p.Id).Count, Is.EqualTo(1)); Assert.That(c.RumeursSurJoueur(p.Id, false).Count, Is.EqualTo(2));
            // une vente confirme la rumeur qui allait dans ce sens (journal du mercato), un seul post, et crée une rivalité avec le club acheteur
            int posts = c.Presse().Fil.Count;
            c.VendreJoueur(p, grand, 250000);
            Assert.That(r.Etat, Is.EqualTo("confirmee"));
            Assert.That(c.Riv(grand.Id).Transferts, Is.EqualTo(1));
            Assert.That(c.Presse().Fil[0].Type, Is.EqualTo("transfert.media"));
            Assert.That(c.Presse().Fil.Count, Is.EqualTo(posts + 1));
            foreach (var lg in new[] { "fr", "en" }) { Langue.Choisir(lg); foreach (var x in c.Presse().Fil) SansAccolade(Carriere.Carriere.Rendu(x.Cle, x.Vals), x.Cle); }
        }

        [Test]
        public void SauvegardeBorneeEtRelueALIdentique()
        {
            var c = Debut(987654, 2);
            Saisons(c, 3);
            var P = c.S.Presse;
            Assert.That(P.Fil.Count, Is.LessThanOrEqualTo(Carriere.Carriere.FIL_MAX));
            Assert.That(P.Articles.Count, Is.LessThanOrEqualTo(Carriere.Carriere.ARTICLES_MAX));
            Assert.That(P.Rumeurs.Count, Is.LessThanOrEqualTo(Carriere.Carriere.RUMEURS_MAX));
            Assert.That(P.Confs.Count, Is.LessThanOrEqualTo(Carriere.Carriere.CONFS_MAX));
            Assert.That(P.Vues.Count, Is.LessThanOrEqualTo(Carriere.Carriere.VUES_MAX));
            string j1 = Sauvegarde.Ecrire(c.S);
            int taille = Sauvegarde.EnJson(c.S).Get("presse").Ecrire().Length;
            TestContext.WriteLine($"presse : {taille} caractères sur {j1.Length} ({taille * 100.0 / j1.Length:F1} %)");
            Assert.That(taille, Is.LessThan(90000), "la presse reste petite dans la sauvegarde");
            var S2 = Sauvegarde.Lire(j1);
            Assert.That(Sauvegarde.Ecrire(S2), Is.EqualTo(j1), "relue puis réécrite à l'identique");
            // la partie relue continue pareil
            var c2 = new Carriere.Carriere(c.S.Seed.Value) { S = S2 };
            for (int i = 0; i < 6; i++) { Pas(c); Pas(c2); }
            Assert.That(Sauvegarde.Ecrire(c2.S), Is.EqualTo(Sauvegarde.Ecrire(c.S)));
            // une sauvegarde d'avant P12 (sans « presse ») se charge et la presse démarre à la semaine suivante
            var o = Sauvegarde.EnJson(c.S); o.Retirer("presse");
            var S3 = Sauvegarde.Lire(o.Ecrire());
            Assert.That(S3.Presse, Is.Null);
            var c3 = new Carriere.Carriere(c.S.Seed.Value) { S = S3 };
            for (int i = 0; i < 3; i++) Pas(c3);
            Assert.That(c3.S.Presse, Is.Not.Null);
        }
    }
}
