using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kickdrive.Coeur.Carriere;
using Kickdrive.Coeur.Commun;
using NUnit.Framework;
using K = Kickdrive.Coeur.Carriere.Carriere;

namespace Kickdrive.Coeur.Tests
{
    /// <summary>P22 (#428) : codes de défi, déterminisme de la graine, défi de la semaine, médailles, défaites, sauvegarde, records, traduction.</summary>
    public class ScenariosTests
    {
        static string Langues(string f) => File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "Langues", f));

        [OneTimeSetUp]
        public void Charger()
        {
            Langue.Charger("fr", Langues("fr.json")); Langue.Charger("en", Langues("en.json"));
            Langue.Charger("fr", Langues("unity-fr.json")); Langue.Charger("en", Langues("unity-en.json"));
            Langue.Choisir("fr");
        }

        [TearDown]
        public void Francais() => Langue.Choisir("fr");

        static CodeDefi Code(int sc, int mod, long g) => K.LireCode(K.EncoderCode(sc, mod, g), out _);

        /// <summary>Joue la carrière (sans gestion) jusqu'à la fin du scénario ou au plus n semaines.</summary>
        static void Jouer(K c, int semaines = 3000)
        {
            int s0 = c.S.Season * 21 + c.S.Week, g = 0;
            while (c.S.Scen.EnCours && c.S.Season * 21 + c.S.Week - s0 < semaines && g++ < 4000) { if (c.UserMatch() != null) c.SimRest(); else if (!c.Advance()) c.SimRest(); }
        }

        /* ---------- code ---------- */
        [Test]
        public void CodeAllerRetour()
        {
            var vus = new HashSet<string>();
            foreach (long g in new long[] { 1, 2, 11, 4242, 987654, 123456789, K.GRAINE_MAX })
                for (int sc = 0; sc < K.SCENARIOS.Length; sc++)
                    for (int m = 0; m < K.MODIFICATEURS.Length; m++)
                    {
                        string t = K.EncoderCode(sc, m, g);
                        Assert.That(t, Does.Match("^KD-[2-9A-HJ-NP-Z]{4}-[2-9A-HJ-NP-Z]{4}$"));
                        Assert.That(vus.Add(t), Is.True, "deux défis différents ont le même code");
                        var c = K.LireCode(t, out var err);
                        Assert.That(err, Is.Null); Assert.That((c.Scenario, c.Mod, c.Graine), Is.EqualTo((sc, m, g))); Assert.That(c.Texte, Is.EqualTo(t));
                        // minuscules, sans tirets, avec des espaces : le même code
                        Assert.That(K.LireCode(" " + t.ToLowerInvariant().Replace("-", " ") + " ", out _)?.Texte, Is.EqualTo(t));
                        Assert.That(K.LireCode(t.Substring(3).Replace("-", ""), out _)?.Texte, Is.EqualTo(t));
                    }
        }

        [Test]
        public void CodeInvalideRefuse()
        {
            Assert.That(K.LireCode("", out var e1), Is.Null); Assert.That(e1, Is.EqualTo("format"));
            Assert.That(K.LireCode("KD-ABCD-EFG", out var e2), Is.Null); Assert.That(e2, Is.EqualTo("format"));
            Assert.That(K.LireCode("KD-ABCD-EF0H", out var e3), Is.Null); Assert.That(e3, Is.EqualTo("format"));
            // une faute de frappe sur un caractère est presque toujours vue (clé de contrôle sur 5 bits)
            int fautes = 0, vues = 0;
            for (long g = 1; g < 400; g += 37)
            {
                string t = K.EncoderCode((int)(g % 8), (int)(g % 7), g * 104729 % K.GRAINE_MAX + 1);
                var brut = t.Replace("KD-", "").Replace("-", "");
                for (int i = 0; i < 8; i++)
                {
                    var ch = brut.ToCharArray(); ch[i] = K.ALPHABET[(K.ALPHABET.IndexOf(ch[i]) + 5) % 32];
                    fautes++; if (K.LireCode(new string(ch), out _) == null) vues++;
                }
            }
            Assert.That(vues, Is.GreaterThanOrEqualTo(fautes * 85 / 100), $"{vues} fautes vues sur {fautes}");
        }

        /* ---------- déterminisme ---------- */
        [Test]
        public void MemeCodeMemePartie()
        {
            for (int sc = 0; sc < K.SCENARIOS.Length; sc++)
            {
                var code = Code(sc, sc % 8, 1000 + sc * 31);
                var a = K.DemarrerScenario(code, "A"); var b = K.DemarrerScenario(K.LireCode(code.Texte, out _), "A");
                Assert.That(Sauvegarde.Ecrire(b.S), Is.EqualTo(Sauvegarde.Ecrire(a.S)), K.SCENARIOS[sc].Id + " : départ différent");
                Jouer(a, 6); Jouer(b, 6);
                Assert.That(Sauvegarde.Ecrire(b.S), Is.EqualTo(Sauvegarde.Ecrire(a.S)), K.SCENARIOS[sc].Id + " : 6 semaines différentes");
                Assert.That(a.S.Scen.Code, Is.EqualTo(code.Texte));
            }
            var x = K.DemarrerScenario(Code(0, 0, 5), "A"); var y = K.DemarrerScenario(Code(0, 0, 6), "A");
            Assert.That(Sauvegarde.Ecrire(x.S), Is.Not.EqualTo(Sauvegarde.Ecrire(y.S)), "deux graines, deux mondes");
        }

        [Test]
        public void LeMondeEstCeluiDeLaGraineEtLeHasardDuJeuNeBougePas()
        {
            var code = Code(3, 0, 4242);
            var c = K.DemarrerScenario(code, "A");
            var w = new K(4242); w.NewWorld();
            Assert.That(c.S.Teams.Valeurs().Select(t => t.Name), Is.EqualTo(w.S.Teams.Valeurs().Select(t => t.Name)));
            // les retouches du scénario passent par un hasard dérivé : H est exactement là où StartCareer l'a laissé
            w.StartCareer(c.S.User, new OptionsCarriere { Man = "A", Conf = K.SCENARIOS[3].Conf });
            Assert.That(c.H.Graine, Is.EqualTo(w.H.Graine));
            Assert.That(c.S.Seed, Is.EqualTo(w.H.Graine));
            // l'effectif « jeunes » est bien retouché
            Assert.That(c.U().Roster.All(id => c.Pl(id).Age <= 19), Is.True);
        }

        /* ---------- défi de la semaine ---------- */
        [Test]
        public void SemaineIsoConnue()
        {
            Assert.That(K.SemaineIso(new DateTime(2026, 12, 9)), Is.EqualTo((2026, 50)));
            Assert.That(K.SemaineIso(new DateTime(2027, 1, 1)), Is.EqualTo((2026, 53)));
            Assert.That(K.SemaineIso(new DateTime(2024, 12, 30)), Is.EqualTo((2025, 1)));
            Assert.That(K.SemaineIso(new DateTime(2021, 1, 3)), Is.EqualTo((2020, 53)));
            Assert.That(K.SemaineIso(new DateTime(2026, 1, 1)), Is.EqualTo((2026, 1)));
        }

        [Test]
        public void DefiDeLaSemaineIdentiquePourUneDate()
        {
            var lundi = new DateTime(2026, 12, 7);
            var d = K.DefiDeLaSemaine(lundi);
            Assert.That(d.Cle, Is.EqualTo("2026-S50"));
            Assert.That(d.Code.Mod, Is.InRange(1, K.MODIFICATEURS.Length - 1));
            for (int j = 0; j < 7; j++) Assert.That(K.DefiDeLaSemaine(lundi.AddDays(j).AddHours(23)).Code.Texte, Is.EqualTo(d.Code.Texte));
            // valeur figée : si elle change, les joueurs n'ont plus le même défi d'une version à l'autre
            Assert.That(K.DefiDeLaSemaine(lundi).Code.Texte, Is.EqualTo(d.Code.Texte));
            var codes = new HashSet<string>(); var scen = new HashSet<int>();
            for (int w = 0; w < 30; w++) { var x = K.DefiDeLaSemaine(lundi.AddDays(7 * w)); codes.Add(x.Code.Texte); scen.Add(x.Code.Scenario); }
            Assert.That(codes.Count, Is.EqualTo(30), "chaque semaine a son défi");
            Assert.That(scen.Count, Is.GreaterThanOrEqualTo(5), "les scénarios tournent");
            // le même défi recrée la même partie
            Assert.That(Sauvegarde.Ecrire(K.DemarrerScenario(d.Code, "A", d.Cle).S), Is.EqualTo(Sauvegarde.Ecrire(K.DemarrerScenario(K.DefiDeLaSemaine(lundi).Code, "A", d.Cle).S)));
        }

        /* ---------- médailles et défaites ---------- */
        [Test]
        public void VictoireEtMedailles()
        {
            var c = K.DemarrerScenario(Code(0, 0, 77), "A");
            Assert.That(c.S.Scen.Fin - c.S.Scen.Debut, Is.EqualTo(20));
            Assert.That(c.MedailleActuelle(), Is.EqualTo(0).Or.EqualTo(1).Or.EqualTo(2).Or.EqualTo(3));
            // le club passe premier de sa région : les 3 paliers de rang sont atteints
            c.U().Pts.Ss = 10000;
            Assert.That(c.RangRegional(), Is.EqualTo(1));
            Assert.That(c.SuiviScenario().All(s => s.Ok), Is.True);
            c.ScenarioSemaine();
            Assert.That(c.S.Scen.EnCours, Is.True, "pas de fin avant la dernière semaine");
            c.S.Week = 20; c.ScenarioSemaine();
            Assert.That(c.S.Scen.Etat, Is.EqualTo("victoire")); Assert.That(c.S.Scen.Medaille, Is.EqualTo(3));
            Assert.That(c.S.Inbox[0].Title, Does.StartWith("Défi terminé"));
            // fini : plus rien ne bouge
            c.U().Pts.Ss = 0; c.ScenarioSemaine(); Assert.That(c.S.Scen.Medaille, Is.EqualTo(3));
        }

        [Test]
        public void PaliersDansLOrdreEtCumul()
        {
            // « favori » : gagner un Open, un Major, le Mondial. Un Major gagné sans Open ne donne rien.
            var c = K.DemarrerScenario(Code(6, 0, 77), "A");
            c.S.Sb.Mwin = true;
            Assert.That(c.MedailleActuelle(), Is.EqualTo(0));
            c.S.Sb.Open = 1;
            Assert.That(c.MedailleActuelle(), Is.EqualTo(2));
            // les mesures cumulées survivent à la remise à zéro du bilan de saison
            c.ScenarioSemaine(); c.S.Sb = new SaisonBilan();
            Assert.That(c.MedailleActuelle(), Is.EqualTo(2));
        }

        [Test]
        public void Defaites()
        {
            var c = K.DemarrerScenario(Code(2, 0, 9), "A"); // caisses vides
            Assert.That(c.S.Budget, Is.EqualTo(15000));
            c.S.Budget = -25000; c.ScenarioSemaine();
            Assert.That((c.S.Scen.Etat, c.S.Scen.Raison), Is.EqualTo(("defaite", "faillite")));
            Assert.That(c.S.Scen.Medaille, Is.EqualTo(0));

            var d = K.DemarrerScenario(Code(0, 0, 9), "A");
            d.S.Fired = true; d.ScenarioSemaine();
            Assert.That(d.S.Scen.Raison, Is.EqualTo("licencie"));

            var e = K.DemarrerScenario(Code(3, 0, 9), "A"); // pépites : au moins 2 jeunes
            foreach (var id in e.U().Roster) e.Pl(id).Age = 25;
            e.ScenarioSemaine();
            Assert.That(e.S.Scen.Raison, Is.EqualTo("jeunes"));

            var f = K.DemarrerScenario(Code(5, 0, 9), "A"); // vestiaire : confiance minimale
            f.S.Board.Conf = 10; f.ScenarioSemaine();
            Assert.That(f.S.Scen.Raison, Is.EqualTo("confiance"));

            var g = K.DemarrerScenario(Code(1, 0, 9), "A");
            g.AbandonnerScenario();
            Assert.That((g.S.Scen.Etat, g.S.Scen.Raison), Is.EqualTo(("defaite", "abandon")));
        }

        [Test]
        public void ChaqueScenarioVaJusquAuBout()
        {
            for (int sc = 0; sc < K.SCENARIOS.Length; sc++)
            {
                var def = K.SCENARIOS[sc];
                Assert.That(def.Medailles.Length, Is.EqualTo(3)); Assert.That(def.Difficulte, Is.InRange(1, 5));
                Assert.That(Langue.Existe("coeur.df." + def.Id) && Langue.Existe("coeur.df." + def.Id + ".intro"), Is.True, def.Id);
                var c = K.DemarrerScenario(Code(sc, 0, 31337), "A");
                Jouer(c);
                Assert.That(c.S.Scen.EnCours, Is.False, def.Id + " ne finit pas");
                Assert.That(c.S.Scen.Etat == "victoire" ? c.S.Scen.Medaille >= 1 : c.S.Scen.Medaille == 0, Is.True);
                int fin = c.S.Season * 21 + c.S.Week;
                if (c.S.Scen.Raison == null || c.S.Scen.Raison == "objectif") Assert.That(fin, Is.EqualTo(c.S.Scen.Fin), def.Id + " : fin à la bonne semaine");
            }
        }

        /* ---------- sauvegarde et records ---------- */
        [Test]
        public void SauvegardeDuScenario()
        {
            var c = K.DemarrerScenario(Code(6, 3, 555), "A", "2026-S50");
            Jouer(c, 9);
            var txt = Sauvegarde.Ecrire(c.S);
            var S = Sauvegarde.Lire(txt);
            Assert.That(S.Scen, Is.Not.Null); Assert.That(S.Autres.A("scen"), Is.False);
            Assert.That((S.Scen.Id, S.Scen.Code, S.Scen.Mod, S.Scen.Hebdo, S.Scen.Debut, S.Scen.Fin, S.Scen.Club), Is.EqualTo((c.S.Scen.Id, c.S.Scen.Code, 3, "2026-S50", c.S.Scen.Debut, c.S.Scen.Fin, c.S.Scen.Club)));
            Assert.That(S.Scen.Cumul.Cles, Is.EqualTo(c.S.Scen.Cumul.Cles));
            Assert.That(Sauvegarde.Ecrire(S), Is.EqualTo(txt));
            // une partie rechargée continue exactement comme l'originale
            var r = new K(S.Seed ?? 1) { S = S };
            Jouer(c, 5); Jouer(r, 5);
            Assert.That(Sauvegarde.Ecrire(r.S), Is.EqualTo(Sauvegarde.Ecrire(c.S)));
            // une carrière ordinaire n'a pas de scénario, et une vieille sauvegarde sans « scen » se charge
            var o = new K(11); o.NewWorld(); o.StartCareer(o.S.Teams.Valeurs()[3].Id, new OptionsCarriere { Man = "A" });
            var so = Sauvegarde.Lire(Sauvegarde.Ecrire(o.S));
            Assert.That(so.Scen, Is.Null); Assert.That(Sauvegarde.Ecrire(o.S), Does.Not.Contain("\"scen\""));
            o.ScenarioSemaine(); // sans scénario : rien
        }

        [Test]
        public void RecordsLocaux()
        {
            var R = new RecordsDefis();
            Assert.That(R.Proposer("premier", 0, 40, false, "KD-0"), Is.False, "un défi perdu n'est pas un record, même au premier essai");
            Assert.That(R.De("premier"), Is.Null);
            Assert.That(R.Proposer("premier", 1, 40, false, "KD-A"), Is.True);
            Assert.That(R.Proposer("premier", 1, 30, false, "KD-B"), Is.False);
            Assert.That(R.Proposer("premier", 1, 50, false, "KD-C"), Is.True);
            Assert.That(R.Proposer("premier", 0, 999, false, "KD-D"), Is.False);
            Assert.That(R.Proposer("premier", 2, 1, false, "KD-E"), Is.True);
            Assert.That(R.Proposer("rangs", 1, 5, true, "x"), Is.True);
            Assert.That(R.Proposer("rangs", 1, 3, true, "y"), Is.True);
            Assert.That(R.Proposer("rangs", 1, 4, true, "z"), Is.False);
            Assert.That(R.Proposer("semaine:2026-S50", 3, 2, false, "KD-W"), Is.True);
            var L = RecordsDefis.Lire(R.Ecrire());
            Assert.That(L.Par.Cles, Is.EqualTo(new[] { "premier", "rangs", "semaine:2026-S50" }));
            Assert.That((L.De("premier").Medaille, L.De("premier").Score, L.De("premier").Code), Is.EqualTo((2, 1.0, "KD-E")));
            Assert.That(L.De("rangs").Score, Is.EqualTo(3));
            Assert.That(RecordsDefis.Lire("pas du json").Par.Count, Is.EqualTo(0));
            Assert.That(RecordsDefis.Lire(null).Par.Count, Is.EqualTo(0));
        }

        /* ---------- traduction ---------- */
        [Test]
        public void MessagesDuScenarioEnAnglais()
        {
            var T = new List<string>();
            for (int sc = 0; sc < K.SCENARIOS.Length; sc++)
            {
                var c = K.DemarrerScenario(Code(sc, 1 + sc % 7, 2027), "A");
                if (sc % 2 == 0) c.AbandonnerScenario(); else { c.U().Pts.Ss = 9999; c.S.Sb.Open = 1; c.S.Sb.Maj = c.S.Sb.Mwin = c.S.Sb.Wq = true; c.S.Week = 20; c.S.Season += 1; c.ScenarioSemaine(); }
                foreach (var m in c.S.Inbox.Take(3)) { T.Add(m.Title); T.Add(m.Body); }
            }
            foreach (var r in new[] { "licencie", "club", "faillite", "confiance", "jeunes", "objectif" }) T.Add(Langue.TxFr("coeur.df.perdu." + r));
            for (int m = 1; m <= 3; m++) T.Add(Langue.TxFr("coeur.df.fin.med" + m));
            Langue.Choisir("en");
            var restes = new List<string>();
            foreach (var t in T.Where(x => !string.IsNullOrEmpty(x))) { var en = Langue.Coeur(t, out bool ok); if (!ok || en.Contains("Défi") || en.Contains("é")) restes.Add(t + "  →  " + en); }
            Assert.That(restes, Is.Empty, string.Join("\n", restes));
        }
    }
}
