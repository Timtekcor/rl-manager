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
    /// <summary>P21 · Histoire et légendes (#427) : records, Hall of Fame, retraites, anciens devenus staff, archives, sauvegarde.</summary>
    public class LegendesTests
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

        static Carriere.Carriere Debut(long graine, int rang = 3)
        {
            var c = new Carriere.Carriere(graine);
            c.NewWorld();
            var eq = TriJs.Trier(c.S.Teams.Valeurs().Where(t => t.Region == "EU").ToList(), (a, b) => b.Rep - a.Rep)[rang];
            c.StartCareer(eq.Id, new OptionsCarriere { Man = "Test" });
            return c;
        }

        static void Pas(Carriere.Carriere c) { if (c.UserMatch() != null) c.SimRest(); else c.Advance(); }

        static void Jusqua(Carriere.Carriere c, int saison, Action<Carriere.Carriere> apres = null)
        {
            int g = 0;
            while (c.S.Season < saison && g++ < 20000) { Pas(c); apres?.Invoke(c); }
            Assert.That(c.S.Season, Is.EqualTo(saison), "carrière bloquée");
        }

        [Test]
        public void TousLesTextesExistent()
        {
            var fr = JsonNoeud.Lire(Langues("unity-fr.json")).Objet; var en = JsonNoeud.Lire(Langues("unity-en.json")).Objet;
            void Existe(string k) { Assert.That(fr.A(k), Is.True, k + " (fr)"); Assert.That(en.A(k), Is.True, k + " (en)"); }
            foreach (var d in Carriere.Carriere.RECORDS) { Existe("coeur.leg.rec." + d.cle); Existe("leg.u." + d.unite); }
            foreach (var cat in Carriere.Carriere.CATEGORIES_RECORDS) Existe("leg.cat." + cat);
            foreach (var t in new[] { "record.media", "record.fan", "hof.media", "retraite.media", "maillot.fan", "staff.media" })
                for (int i = 1; i <= 6; i++) Existe($"leg.post.{t}.{i}");
            foreach (var g in new[] { "gagneur", "star", "leader", "fidele", "mercenaire", "feu", "pro", "discret" })
                for (int i = 1; i <= Carriere.Carriere.VARIANTES_ADIEU; i++) Existe($"leg.cit.{g}.{i}");
            foreach (var a in new[] { "star_capricieuse", "leader_calme", "leader_volcanique", "gagneur", "fidele", "mercenaire", "tete_brulee", "pro", "ambitieux", "discret", "imperturbable", "equilibre" })
                Existe($"leg.cit.{Carriere.Carriere.GroupeAdieu(a)}.1");
            foreach (var t in new[] { "record", "hof", "hommage" })
                for (int i = 1; i <= 4; i++) { Existe($"coeur.leg.art.{t}.{i}.t"); Existe($"coeur.leg.art.{t}.{i}.c"); }
            foreach (var r in new[] { "coach", "analyst", "assistant", "scout" }) { Existe("coeur.leg.staff." + r); Existe("coeur.leg.role." + r); Existe("leg.role." + r); }
            var interdits = new System.Text.RegularExpressions.Regex(@"(?i)twitter|twitch|reddit|youtube|tiktok|instagram|facebook|discord|rocket league|rlcs|psyonix|epic games");
            foreach (var o in new[] { fr, en })
                foreach (var k in o.Cles.Where(k => k.StartsWith("leg.") || k.StartsWith("coeur.leg.")))
                    Assert.That(interdits.IsMatch(o.Get(k).Texte), Is.False, k);
        }

        [Test]
        public void NoteDeCarriere()
        {
            var obscur = new Legende { Saisons = 3, Gp = 60, G = 20, As = 10, Sv = 15, Pic = 66, Titres = 1 };
            var legende = new Legende { Saisons = 11, Gp = 700, G = 420, As = 260, Sv = 300, Pic = 88, Titres = 14, Majors = 3, Mondiaux = 2, TrMvp = 2, TrType = 3, Top10 = 6, MeilleurRang = 1 };
            Carriere.Carriere.NoterCarriere(obscur); Carriere.Carriere.NoterCarriere(legende);
            Assert.That(obscur.Note, Is.LessThan(Carriere.Carriere.SEUIL_MARQUANTE));
            Assert.That(legende.Note, Is.GreaterThanOrEqualTo(Carriere.Carriere.SEUIL_HOF));
            Assert.That(legende.Note, Is.LessThanOrEqualTo(100));
            Assert.That(legende.Note, Is.EqualTo(legende.NTitres + legende.NTrophees + legende.NLongevite + legende.NStats + legende.NNiveau).Within(.2));
            Assert.That(legende.NTitres, Is.LessThanOrEqualTo(35)); Assert.That(legende.NTrophees, Is.LessThanOrEqualTo(25));
        }

        [Test]
        public void SauvegardeRelueEtAncienneSauvegardeReconstruite()
        {
            var c = Debut(77);
            Jusqua(c, 3);
            for (int i = 0; i < 5; i++) Pas(c);
            var L = c.Legendes();
            Assert.That(L.Archives.Select(a => a.S), Is.EqualTo(new[] { 2, 1 }), "une archive par saison finie, la plus récente en tête");
            Assert.That(L.Archives.All(a => !a.Reconstruite && a.Parcours != null && a.Parcours.Resultats.Count > 0));
            Assert.That(L.Archives.All(a => a.ChampionNom != null && a.Mvp != null), "le palmarès du circuit est copié");
            string j1 = Sauvegarde.Ecrire(c.S);
            var S2 = Sauvegarde.Lire(j1);
            Assert.That(Sauvegarde.Ecrire(S2), Is.EqualTo(j1), "relue puis réécrite à l'identique");
            var c2 = new Carriere.Carriere(c.S.Seed.Value) { S = S2 };
            for (int i = 0; i < 8; i++) { Pas(c); Pas(c2); }
            Assert.That(Sauvegarde.Ecrire(c2.S), Is.EqualTo(Sauvegarde.Ecrire(c.S)), "la partie relue continue pareil");
            // sauvegarde d'avant la base internationale des records (4e vérification) : ses records de joueur (cumul de toutes les manches)
            // sont retirés et se réinstallent ; les autres restent
            var ob = Sauvegarde.EnJson(c.S); ((JsonObjet)ob.Get("leg")).Retirer("base");
            var Sb = Sauvegarde.Lire(ob.Ecrire());
            Assert.That(Sb.Leg.Records.Cles.Any(k => k.StartsWith("j.buts_") || k.StartsWith("j.titres_carriere") || k.StartsWith("c.buts_saison")), Is.False);
            Assert.That(Sb.Leg.Records.Ou("j.note"), Is.Not.Null);
            // sauvegarde d'avant P21 : les archives sont reconstruites depuis S.Hist et le palmarès
            var o = Sauvegarde.EnJson(c.S); o.Retirer("leg");
            var S3 = Sauvegarde.Lire(o.Ecrire());
            Assert.That(S3.Leg, Is.Null);
            var c3 = new Carriere.Carriere(c.S.Seed.Value) { S = S3 };
            var L3 = c3.Legendes();
            Assert.That(L3.Archives.Select(a => a.S), Is.EqualTo(new[] { 2, 1 }));
            Assert.That(L3.Archives.All(a => a.Reconstruite && a.Parcours.Resultats.Count > 0 && a.ChampionNom != null));
            Assert.That(c3.Record("m.titres") != null || c3.S.Troph.Count == 0);
            Assert.That(c3.Record("j.note"), Is.Not.Null, "records du moment repris");
            for (int i = 0; i < 4; i++) Pas(c3);
            Assert.That(Sauvegarde.Lire(Sauvegarde.Ecrire(c3.S)).Leg, Is.Not.Null);
        }

        /// <summary>
        /// Records d'une saison bornés (défaut du lot C : « 309 arrêts, ancien record 31 ») : ils sont suivis chaque semaine, mais un
        /// dépassement en cours de saison ne compte pas comme un record battu ; l'ancien record est celui de la fin d'une saison passée,
        /// la première saison n'en bat aucun, et la valeur reste celle d'un joueur réel (pas un cumul) : au plus 4 buts ou 5 arrêts par manche.
        /// </summary>
        [TestCase(77), TestCase(2026)]
        public void RecordsDUneSaisonBornes(long graine)
        {
            var c = Debut(graine);
            string[] saison = { "j.buts_saison", "j.passes_saison", "j.arrets_saison", "j.mvp_saison" };
            var fin = new Dictionary<int, Dictionary<string, double>>();
            int s0 = c.S.Season; var maxG = new Dictionary<int, int>(); var maxSv = new Dictionary<int, int>(); var maxGp = new Dictionary<int, int>();
            Jusqua(c, 3, x =>
            {
                if (x.S.Season != s0)
                {
                    // fin de la saison s0 : ce que les records de saison valent alors
                    fin[s0] = saison.Where(k => x.Record(k) != null).ToDictionary(k => k, k => x.Record(k).Val);
                    s0 = x.S.Season;
                }
                foreach (var p in x.S.Players.Valeurs())
                {
                    var k = x.Carnet(p.Id); if (k == null) continue; // stats de la scène internationale (Majors et Mondial, 3c3)
                    maxG[s0] = Math.Max(maxG.TryGetValue(s0, out var a) ? a : 0, k.IG); maxSv[s0] = Math.Max(maxSv.TryGetValue(s0, out var b) ? b : 0, k.ISv);
                    maxGp[s0] = Math.Max(maxGp.TryGetValue(s0, out var d) ? d : 0, k.IGp);
                }
            });
            Assert.That(fin.Keys, Is.EquivalentTo(new[] { 1, 2 }));
            foreach (var k in saison)
            {
                var r = c.Record(k); Assert.That(r, Is.Not.Null, k);
                TestContext.WriteLine($"{k} : {r.Val} {r.Nom} S{r.S}, ancien {r.Prec} ({r.PrecNom}), battu {r.Battu} fois ; fin S1 {fin[1].GetValueOrDefault(k)}, fin S2 {fin[2].GetValueOrDefault(k)}");
                Assert.That(r.Battu, Is.LessThanOrEqualTo(1), k + " : battu au plus une fois en deux saisons (la première l'installe)");
                if (r.S == 1) Assert.That(r.Battu, Is.EqualTo(0), k + " : la première saison ne bat aucun record");
                if (r.Battu > 0) Assert.That(r.Prec, Is.EqualTo(fin[1][k]), k + " : l'ancien record est celui de la fin de la saison 1, pas un chiffre du milieu de saison");
                Assert.That(r.Val, Is.EqualTo(Math.Max(fin[1][k], fin[2][k])), k + " : le record est la meilleure fin de saison");
            }
            for (int s = 1; s <= 2; s++)
            {
                // la dernière semaine (fin de saison, Mondial) se joue dans le même pas que la remise à zéro : jusqu'à 40 manches non vues
                Assert.That(fin[s]["j.buts_saison"], Is.GreaterThanOrEqualTo(maxG[s]), "buts : au moins le meilleur joueur vu en saison " + s);
                Assert.That(fin[s]["j.arrets_saison"], Is.GreaterThanOrEqualTo(maxSv[s]), "arrêts : au moins le meilleur joueur vu en saison " + s);
                Assert.That(fin[s]["j.buts_saison"], Is.LessThanOrEqualTo(4 * (maxGp[s] + 40)), "au plus 4 buts par manche jouée (pas de cumul)");
                Assert.That(fin[s]["j.arrets_saison"], Is.LessThanOrEqualTo(5 * (maxGp[s] + 40)), "au plus 5 arrêts par manche jouée (pas de cumul)");
            }
        }

        /// <summary>
        /// Périmètre des records (défaut de la 3e vérification : « 304 buts en une saison » contre « record du club 25 », « 16 RECORDS »
        /// pour une saison 0–8) : les stats de saison comptent toutes les manches officielles, tous clubs ; un record du club ne dépasse
        /// jamais le record du monde de même nature ; les archives (et la carte de saison) ne comptent que les records battus par le club,
        /// ses joueurs ou le manager — aucun la première saison, qui installe les records.
        /// </summary>
        [TestCase(77)]
        public void RecordsCoherents_ClubSousMonde_ArchivesDuClub(long graine)
        {
            var c = Debut(graine);
            int maxGp = 0;
            Jusqua(c, 3, x =>
            {
                foreach (var p in x.S.Players.Valeurs()) if (p.Ss != null) maxGp = Math.Max(maxGp, p.Ss.Gp);
                foreach (var (club, monde) in new[] { ("c.buts_saison", "j.buts_saison"), ("c.serie", "w.serie"), ("c.points", "w.points") })
                {
                    var rc = x.Record(club); var rm = x.Record(monde);
                    if (rc != null) Assert.That(rm, Is.Not.Null, monde);
                    if (rc != null) Assert.That(rc.Val, Is.LessThanOrEqualTo(rm.Val), club + " ≤ " + monde);
                }
            });
            var rb = c.Record("j.buts_saison");
            Assert.That(rb.Val, Is.LessThanOrEqualTo(4 * (maxGp + 40)), "buts de saison : au plus 4 par manche officielle");
            var L = c.Legendes();
            var a1 = L.Archives.First(a => a.S == 1); var a2 = L.Archives.First(a => a.S == 2);
            Assert.That(a1.Records, Is.Empty, "la première saison installe les records sans en battre");
            Assert.That(c.CarteDeSaison(1).Records, Is.EqualTo(0));
            Assert.That(a2.Records.Count, Is.LessThanOrEqualTo(Carriere.Carriere.RECORDS.Length));
            Assert.That(c.CarteDeSaison(2).Records, Is.EqualTo(a2.Records.Count));
            foreach (var k in a2.Records)
            {
                // la clé est un record du club, du manager, ou d'un joueur (club du joueur) : jamais un record tombé chez un autre club seul
                var r = c.Legendes().Records.Valeurs().Where(x => x.Cle == k).ToList();
                Assert.That(r.Any(c.RecordDuClub), Is.True, k);
            }
            TestContext.WriteLine($"buts saison {rb.Val} ({rb.Nom}), club {c.Record("c.buts_saison")?.Val}, manches max {maxGp}, records S2 {a2.Records.Count}");
        }

        /// <summary>
        /// Records crédibles pour un fan d'e-sport (4e vérification : « 304 buts en une saison, 791 buts et 16 titres en carrière dès la
        /// saison 3 »). Les records de joueur comptent la scène internationale (manches 3c3 des Majors et du Mondial) et les titres en
        /// carrière sont les Majors et Mondiaux : ordres de grandeur bornés sur six saisons, et après deux saisons seulement.
        /// </summary>
        [TestCase(77), TestCase(2026)]
        public void RecordsCredibles_OrdresDeGrandeur(long graine)
        {
            var c = Debut(graine);
            int maxIGp = 0;
            Jusqua(c, 3, x => { foreach (var p in x.S.Players.Valeurs()) maxIGp = Math.Max(maxIGp, x.Carnet(p.Id)?.IGp ?? 0); });
            // deux saisons jouées : 3 épreuves internationales par saison au plus (2 Majors, 1 Mondial) → 6 titres au plus
            var t3 = c.Record("j.titres_carriere"); var bc3 = c.Record("j.buts_carriere");
            Assert.That(t3?.Val ?? 0, Is.LessThanOrEqualTo(6), "titres en carrière après deux saisons : Majors et Mondiaux seulement");
            Assert.That(bc3?.Val ?? 0, Is.LessThanOrEqualTo(260), "buts en carrière après deux saisons");
            Jusqua(c, 7, x => { foreach (var p in x.S.Players.Valeurs()) maxIGp = Math.Max(maxIGp, x.Carnet(p.Id)?.IGp ?? 0); });
            double V(string k) => c.Record(k)?.Val ?? 0;
            TestContext.WriteLine($"6 saisons : buts {V("j.buts_saison")}, passes {V("j.passes_saison")}, arrêts {V("j.arrets_saison")}, MVP {V("j.mvp_saison")}, "
                + $"buts carrière {V("j.buts_carriere")}, titres carrière {V("j.titres_carriere")}, club {V("c.buts_saison")}, manches internationales max {maxIGp}");
            Assert.That(maxIGp, Is.InRange(10, 3 * 4 * 7), "manches internationales d'un joueur en une saison : 3 LAN de 4 tours au plus, séries au meilleur des 7");
            Assert.That(V("j.buts_saison"), Is.InRange(20, 150), "buts en une saison (Majors et Mondial)");
            Assert.That(V("j.passes_saison"), Is.InRange(5, 110), "passes en une saison");
            Assert.That(V("j.arrets_saison"), Is.InRange(10, 200), "arrêts en une saison");
            Assert.That(V("j.mvp_saison"), Is.InRange(3, 60), "MVP de manche en une saison");
            Assert.That(V("j.buts_carriere"), Is.InRange(V("j.buts_saison"), 6 * 110), "buts en carrière en six saisons");
            Assert.That(V("j.titres_carriere"), Is.InRange(1, 3 * 6), "Majors et Mondiaux en carrière en six saisons");
            Assert.That(V("c.buts_saison"), Is.LessThanOrEqualTo(V("j.buts_saison")), "record du club sous le record du monde");
            // moyenne du détenteur : moins de 3 buts par manche internationale
            var rb = c.Record("j.buts_saison");
            Assert.That(rb.Val / Math.Max(1, maxIGp), Is.LessThanOrEqualTo(3));
        }

        /// <summary>Dix saisons : records cohérents, Hall of Fame peuplé raisonnablement, anciens devenus staff, archives, taille bornée.</summary>
        [TestCase(2027), TestCase(31)]
        public void DixSaisons(long graine)
        {
            var debut = DateTime.Now;
            var c = Debut(graine);
            int maxButsSaison = 0, maxButsCarriere = 0;
            var vusEnRetraite = new HashSet<string>();
            Jusqua(c, 11, x =>
            {
                foreach (var p in x.S.Players.Valeurs()) { var k = x.Carnet(p.Id); if (k == null || p.Team == null) continue; maxButsSaison = Math.Max(maxButsSaison, k.IG); maxButsCarriere = Math.Max(maxButsCarriere, k.IGc); }
            });
            var L = c.Legendes();
            TestContext.WriteLine($"10 saisons en {(DateTime.Now - debut).TotalSeconds:F0} s");
            // records
            var bs = c.Record("j.buts_saison"); var bc = c.Record("j.buts_carriere");
            Assert.That(bs, Is.Not.Null); Assert.That(bc, Is.Not.Null);
            Assert.That(bs.Val, Is.EqualTo(maxButsSaison), "le record de buts en une saison est le maximum vu");
            Assert.That(bc.Val, Is.EqualTo(maxButsCarriere), "le record de buts en carrière est le maximum vu");
            Assert.That(bc.Val, Is.GreaterThanOrEqualTo(bs.Val));
            foreach (var cat in Carriere.Carriere.CATEGORIES_RECORDS)
                foreach (var r in c.Records(cat))
                {
                    Assert.That(r.Val, Is.GreaterThan(0), r.Cle); Assert.That(r.Nom, Is.Not.Null.And.Not.Empty, r.Cle);
                    Assert.That(r.S, Is.InRange(1, 11), r.Cle);
                    if (r.Battu > 0 && r.Prec > 0) Assert.That(r.Bas ? r.Val < r.Prec : r.Val > r.Prec, Is.True, r.Cle + " bat l'ancien");
                    TestContext.WriteLine($"{r.Cle} : {r.Val} {r.Nom} ({r.NomClub}) S{r.S}, battu {r.Battu} fois");
                }
            Assert.That(c.Records("joueur").Count, Is.GreaterThanOrEqualTo(8));
            Assert.That(c.Records("monde").Count, Is.GreaterThanOrEqualTo(4));
            Assert.That(c.Records("club").Count, Is.GreaterThanOrEqualTo(3));
            Assert.That(c.RecordsRecents().Count, Is.GreaterThan(0), "des records sont tombés en dix saisons");
            var jeune = c.Record("j.jeune_vainqueur"); Assert.That(jeune, Is.Not.Null); Assert.That(jeune.Val, Is.InRange(15, 30));
            Assert.That(c.S.Presse.Fil.Any(p => p.Type == "leg.record.media") || c.S.Presse.Fil.Count >= Carriere.Carriere.FIL_MAX, "un record battu fait un post");
            // Hall of Fame : au plus 4 par saison, une promotion régulière après quelques saisons
            var hof = c.HallOfFame();
            var parSaison = Enumerable.Range(1, 10).Select(s => hof.Count(h => h.Retraite == s)).ToList();
            TestContext.WriteLine("Hall of Fame par saison : " + string.Join(", ", parSaison) + " ; retraites gardées : " + L.Anciens.Count);
            foreach (var h in L.Anciens.Take(30)) TestContext.WriteLine($"  [gp {h.Gp} g {h.G} as {h.As} sv {h.Sv} sa {h.Saisons} ti {h.Titres} maj {h.Majors} mon {h.Mondiaux} pic {h.Pic} hof {h.Hof}]");
            foreach (var h in hof) TestContext.WriteLine($"  S{h.Retraite} {h.Nom} {h.Note} (titres {h.NTitres}, trophées {h.NTrophees}, longévité {h.NLongevite}, stats {h.NStats}, niveau {h.NNiveau}) {h.Age} ans");
            Assert.That(parSaison.All(n => n <= Carriere.Carriere.HOF_MAX_SAISON));
            Assert.That(hof.Count, Is.InRange(5, 30), "Hall of Fame peuplé raisonnablement");
            Assert.That(parSaison.Skip(4).Count(n => n >= 1), Is.GreaterThanOrEqualTo(3), "des intronisés la plupart des saisons après quelques saisons");
            Assert.That(hof.All(h => h.Note >= Carriere.Carriere.SEUIL_HOF && h.Citation != null && h.Nom != null));
            Assert.That(c.Promotion(hof[0].Retraite).Intronises.Count, Is.GreaterThan(0));
            Assert.That(c.S.Inbox.Any(m => m.Title.StartsWith("Hall of Fame")) || c.S.Inbox.Count >= 80);
            // anciens devenus staff
            var staff = L.Anciens.Where(a => a.StaffRole != null).ToList();
            TestContext.WriteLine("Anciens devenus staff : " + string.Join(", ", staff.Select(a => $"{a.Nom} {a.StaffRole} {a.StaffNiveau}")));
            Assert.That(staff.Count, Is.GreaterThanOrEqualTo(2));
            Assert.That(staff.All(a => a.StaffNiveau >= 5 && a.StaffNiveau <= 18));
            Assert.That(staff.Select(a => a.StaffRole).Distinct().Count(), Is.GreaterThanOrEqualTo(2), "des reconversions variées");
            var libres = c.AnciensDevenusStaff();
            Assert.That(libres.All(a => c.S.Staff[a.Staff].Name == a.Nom));
            Assert.That(c.S.Staff.Valeurs().Count(s => s.Team == null && c.LegendeDuStaff(s.Id) != null), Is.LessThanOrEqualTo(Carriere.Carriere.STAFF_ANCIENS_LIBRES));
            // archives : 10 saisons, les plus récentes en tête
            Assert.That(L.Archives.Select(a => a.S), Is.EqualTo(Enumerable.Range(1, 10).Reverse()));
            foreach (var a in L.Archives)
            {
                Assert.That(a.Parcours, Is.Not.Null); Assert.That(a.Parcours.Resultats.Count, Is.GreaterThan(0));
                Assert.That(a.ChampionNom, Is.Not.Null); Assert.That(a.Classement.Count, Is.InRange(8, 9)); Assert.That(a.Meilleurs.Count, Is.EqualTo(5));
                Assert.That(a.Parcours.V + a.Parcours.D, Is.GreaterThan(0));
            }
            Assert.That(L.Archives.SelectMany(a => a.Intronises).Count(), Is.EqualTo(hof.Count));
            // taille de la sauvegarde
            string j = Sauvegarde.Ecrire(c.S);
            int taille = Sauvegarde.EnJson(c.S).Get("leg").Ecrire().Length;
            int arch = L.Archives.Sum(a => ArchiveSaison.EnJson(a).Ecrire().Length);
            TestContext.WriteLine($"leg : {taille} caractères (archives {arch}, {L.Carnets.Count} carnets) sur {j.Length}");
            Assert.That(taille, Is.LessThan(70000), "les légendes restent petites dans la sauvegarde");
            Assert.That(arch / L.Archives.Count, Is.LessThan(2500), "une archive est un résumé compact");
            Assert.That(L.Carnets.Cles.All(k => c.S.Players.Contient(k)), "pas de carnet pour un joueur parti");
            var S2 = Sauvegarde.Lire(j);
            Assert.That(Sauvegarde.Ecrire(S2), Is.EqualTo(j), "relue à l'identique");
            // textes rendus en anglais
            Langue.Choisir("en");
            foreach (var r in c.Records("joueur")) { Assert.That(Carriere.Carriere.NomRecord(r.Cle), Does.Not.StartWith("coeur.")); Assert.That(Carriere.Carriere.ValeurRecord(r), Does.Not.Contain("{")); }
            foreach (var h in hof) Assert.That(Carriere.Carriere.CitationTexte(h), Does.Not.Contain("{").And.Not.StartWith("leg."));
            foreach (var m in c.S.Inbox)
            {
                string t = Langue.Coeur(m.Title, out bool ok1), b = Langue.Coeur(m.Body, out bool ok2);
                Assert.That(ok1 && ok2, Is.True, m.Title + " / " + m.Body + " → " + t + " / " + b);
            }
        }
    }
}
