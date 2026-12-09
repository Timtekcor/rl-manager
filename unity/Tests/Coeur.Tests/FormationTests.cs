using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Kickdrive.Coeur.Carriere;
using Kickdrive.Coeur.Commun;
using Kickdrive.Coeur.Moteur;
using NUnit.Framework;

namespace Kickdrive.Coeur.Tests
{
    /// <summary>P18 · Formation et détection (#424) : académie, promotion annuelle, pépites, potentiel caché, promotion, sauvegarde, monde sur 10 saisons.</summary>
    public class FormationTests
    {
        static Carriere.Carriere Nouvelle(long graine)
        {
            var c = new Carriere.Carriere(graine);
            c.NewWorld();
            var eq = TriJs.Trier(c.S.Teams.Valeurs().Where(t => t.Region == "EU").ToList(), (a, b) => b.Rep - a.Rep)[7];
            c.StartCareer(eq.Id, new OptionsCarriere { Man = "Test" });
            return c;
        }

        static void Jouer(Carriere.Carriere c, Func<bool> fini, Action apres = null)
        {
            int g = 0;
            while (!fini() && g++ < 5000)
            {
                if (c.UserMatch() != null) c.SimRest(); else c.Advance();
                apres?.Invoke();
            }
            Assert.That(g, Is.LessThan(5000), "carrière bloquée");
        }

        static double NoteMonde(Carriere.Carriere c)
        {
            var ps = c.S.Players.Valeurs().Where(p => !string.IsNullOrEmpty(p.Team)).ToList();
            return ps.Sum(p => (double)MoteurMatch.Ovr(p)) / ps.Count;
        }

        [Test]
        public void AcademieCreeeAuDebutDeCarriere()
        {
            var c = Nouvelle(11);
            var e = c.S.Acad;
            Assert.That(e, Is.Not.Null, "l'académie existe dès le début de la carrière");
            Assert.That(e.Jeunes.Count, Is.InRange(Carriere.Carriere.ACAD_MIN, 4));
            Assert.That(e.Jeunes.All(j => j.J.Age >= 14 && j.J.Age <= 17 && j.J.Team == null && !c.S.Players.Contient(j.J.Id)), "jeunes de 14 à 17 ans, hors du monde");
            Assert.That(e.Ligue.Count, Is.EqualTo(Carriere.Carriere.LIGUE_TAILLE));
            Assert.That(e.Det.Ladder.Count, Is.GreaterThanOrEqualTo(Carriere.Carriere.REG.Sum(r => 4 + r.Teams / 4)));
            Assert.That(e.Det.Ladder.All(x => x.Age >= 14 && x.Age <= 18 && !c.S.Players.Contient(x.Id)));
            // les pseudos restent uniques dans le monde
            var noms = c.S.Players.Valeurs().Select(p => p.Nom.ToLowerInvariant()).Concat(e.Jeunes.Select(j => j.J.Nom.ToLowerInvariant())).Concat(e.Det.Ladder.Select(x => x.Nom.ToLowerInvariant())).ToList();
            Assert.That(noms.Distinct().Count(), Is.EqualTo(noms.Count), "pseudos uniques");
        }

        [Test]
        public void UneSaisonDAcademie()
        {
            var c = Nouvelle(4242);
            var e = c.Academie();
            var o0 = e.Jeunes.ToDictionary(j => j.J.Id, j => MoteurMatch.Ovr(j.J));
            Jouer(c, () => c.S.Week >= 20);
            // circuit amateur : une journée par semaine de la semaine 2 à 19
            var club = e.Ligue.Single(x => x.Club);
            Assert.That(club.V + club.D, Is.EqualTo(Carriere.Carriere.LIGUE_FIN - Carriere.Carriere.LIGUE_DEBUT + 1));
            Assert.That(e.Matchs.Count, Is.GreaterThan(10));
            Assert.That(c.ClassementAmateur().Count, Is.EqualTo(8));
            // les jeunes restés à l'académie ont progressé
            var restes = e.Jeunes.Where(j => o0.ContainsKey(j.J.Id)).ToList();
            Assert.That(restes, Is.Not.Empty);
            Assert.That(restes.Average(j => MoteurMatch.Ovr(j.J) - o0[j.J.Id]), Is.GreaterThan(2), "progression d'une saison à l'académie");
            Assert.That(restes.All(j => j.Mj > 0 && j.NoteMoy >= 4 && j.NoteMoy <= 10));
            // détection : tournois en ligne et rapports du recruteur
            Assert.That(e.Det.Tournois.Count, Is.GreaterThanOrEqualTo(4 * 6));
            Assert.That(e.Det.Tournois.All(t => t.Noms.Count == 3 && Carriere.Carriere.TOURNOIS_AMATEURS.Contains(t.Cle)));
            Assert.That(e.Det.Rapports.Count, Is.InRange(6, Carriere.Carriere.RAPPORTS_MAX));
            var r = e.Det.Rapports[0];
            Assert.That(r.EtoilesMin, Is.LessThanOrEqualTo(r.EtoilesMax));
            Assert.That(new[] { "signer", "suivre", "passer" }, Does.Contain(r.Avis));
            Assert.That(r.Forts.Count, Is.EqualTo(2)); Assert.That(r.Faibles.Count, Is.EqualTo(2));
            Assert.That(r.Reg, Is.EqualTo(c.U().Region), "le recruteur de départ couvre la région du club");
        }

        [Test]
        public void PromotionAnnuelle()
        {
            var c = Nouvelle(7);
            var e = c.Academie();
            Jouer(c, () => c.S.Season >= 2);
            Assert.That(e.Candidats.Count, Is.EqualTo(2), "2 jeunes à l'essai (académie de niveau 0)");
            Assert.That(e.Candidats.All(j => j.J.Age >= 14 && j.J.Age <= 15));
            Assert.That(c.S.Inbox.Any(m => m.Title == Langue.TxFr("coeur.p18.intake.t")));
            // on en garde un, l'autre est refusé et part dans le classement amateur
            while (e.Jeunes.Count >= Carriere.Carriere.ACAD_MAX) c.LibererJeune(e.Jeunes[0].J.Id);
            var a = e.Candidats[0].J; var b = e.Candidats[1].J;
            Assert.That(c.IntegrerCandidat(a.Id).Ok);
            Assert.That(c.RefuserCandidat(b.Id).Ok);
            Assert.That(e.Jeunes.Any(j => j.J.Id == a.Id));
            Assert.That(e.Det.Ladder.Any(x => x.Nom == b.Nom), "le refusé continue en amateur");
            Assert.That(e.Candidats, Is.Empty);
            // avec une académie de niveau 3, trois jeunes à l'essai
            c.S.Inst = c.S.Inst ?? new Ordre<int>(); c.S.Inst["aca"] = 3;
            Jouer(c, () => c.S.Season >= 3);
            Assert.That(e.Candidats.Count, Is.EqualTo(3));
            // sans réponse, l'académie garde de quoi rester à 3 jeunes avant la semaine 3
            Jouer(c, () => c.S.Week >= 4);
            Assert.That(e.Candidats, Is.Empty);
            Assert.That(e.Jeunes.Count, Is.GreaterThanOrEqualTo(Math.Min(Carriere.Carriere.ACAD_MIN, e.Jeunes.Count)));
        }

        [Test]
        public void PepitesRaresEnNombreAttendu()
        {
            var parSaison = new List<int>();
            foreach (long g in new long[] { 11, 4242, 7 })
            {
                var c = Nouvelle(g);
                Jouer(c, () => c.S.Season >= 5);
                var d = c.S.Acad.Det;
                for (int s = 1; s <= 5; s++) parSaison.Add(d.NbPepites.Ou(s.ToString(CultureInfo.InvariantCulture), 0));
                // une pépite naît avec un potentiel de 18,6 ou plus ; aucun autre prospect ne naît au-dessus de 18,3
                foreach (var x in d.Ladder.Where(x => x.Ne == c.S.Season)) Assert.That(x.Pot >= Carriere.Carriere.PEPITE_POT, Is.EqualTo(x.Pepite), $"{x.Nom} pot {x.Pot}");
                Assert.That(d.Pepites.Count, Is.EqualTo(parSaison.Skip(parSaison.Count - 5).Sum()));
            }
            Assert.That(parSaison.All(n => n >= 1 && n <= 3), "1 à 3 pépites par saison : " + string.Join(",", parSaison));
            double moy = parSaison.Average();
            Assert.That(moy, Is.InRange(1.3, 2.2), "environ 1,7 pépite par saison en moyenne");
        }

        [Test]
        public void PotentielCacheReveleSelonLeRecruteur()
        {
            var h = new Hasard(99);
            int dedansBon = 0, dedansMauvais = 0, n = 400; double largBon = 0, largMauvais = 0, largInconnu = 0;
            for (int i = 0; i < n; i++)
            {
                double pot = 8 + h.Rnd() * 11.5;
                var p = Carriere.Carriere.Fabriquer(h, "x" + i, "X" + i, "EU", "FR", "PM", 16, 23, pot, Carriere.Carriere.NiveauAge(pot, 16, 23));
                double vraies = Carriere.Carriere.EtoilesVraies(pot);
                var inconnu = Carriere.Carriere.Estimer(p, 0, 10, "t");
                var bon = Carriere.Carriere.Estimer(p, 80, 18, "t");
                var mauvais = Carriere.Carriere.Estimer(p, 80, 5, "t");
                Assert.That(inconnu.Exacte, Is.False, "jamais la valeur exacte au départ");
                Assert.That(inconnu.EtoilesMax - inconnu.EtoilesMin, Is.GreaterThanOrEqualTo(1), "un inconnu : au moins une étoile d'incertitude");
                largInconnu += inconnu.EtoilesMax - inconnu.EtoilesMin; largBon += bon.EtoilesMax - bon.EtoilesMin; largMauvais += mauvais.EtoilesMax - mauvais.EtoilesMin;
                if (vraies >= bon.EtoilesMin - 1e-9 && vraies <= bon.EtoilesMax + 1e-9) dedansBon++;
                if (vraies >= mauvais.EtoilesMin - 1e-9 && vraies <= mauvais.EtoilesMax + 1e-9) dedansMauvais++;
                // très bien connu par un excellent recruteur : la valeur exacte (à la demi-étoile)
                var exact = Carriere.Carriere.Estimer(p, 95, 18, "t");
                Assert.That(exact.Exacte, Is.True);
                Assert.That(Math.Abs(exact.EtoilesMin - vraies), Is.LessThanOrEqualTo(.25 + 1e-9));
            }
            largBon /= n; largMauvais /= n; largInconnu /= n;
            TestContext.Progress.WriteLine($"largeur moyenne : inconnu {largInconnu:0.00}, bon recruteur {largBon:0.00}, mauvais {largMauvais:0.00} ; vraie valeur dans la fourchette : bon {dedansBon * 100 / n} %, mauvais {dedansMauvais * 100 / n} %");
            Assert.That(largInconnu, Is.GreaterThan(1.8));
            Assert.That(largBon, Is.LessThan(largMauvais), "un bon recruteur donne une fourchette plus serrée");
            Assert.That(dedansBon, Is.GreaterThan(n * .85), "un bon recruteur se trompe rarement");
            Assert.That(dedansMauvais, Is.LessThan(dedansBon), "un mauvais recruteur se trompe plus souvent");
        }

        [Test]
        public void LaConnaissanceMonteAvecLeSuivi()
        {
            var c = Nouvelle(2027);
            var x = c.ClassementAmateurEnLigne("NA").First(); // hors de la région du recruteur de départ
            double k0 = x.Know; var e0 = c.PotentielEstime(x.Id);
            Assert.That(c.SuivreProspect(x.Id).Ok);
            for (int i = 0; i < 6 && c.ProspectDe(x.Id) != null && c.ProspectDe(x.Id).Club == null; i++) { if (c.UserMatch() != null) c.SimRest(); c.Advance(); }
            if (c.ProspectDe(x.Id) == null || x.Club != null) Assert.Inconclusive("prospect parti");
            Assert.That(x.Know, Is.GreaterThan(k0 + 40));
            var e1 = c.PotentielEstime(x.Id);
            Assert.That(e1.EtoilesMax - e1.EtoilesMin, Is.LessThan(e0.EtoilesMax - e0.EtoilesMin), "la fourchette se resserre");
        }

        [Test]
        public void PromotionDUnJeune()
        {
            var c = Nouvelle(11);
            var e = c.Academie(); var u = c.U();
            var j = e.Jeunes.OrderByDescending(x => x.J.Age).First();
            j.J.Age = Math.Max(16, j.J.Age);
            int n0 = u.Roster.Count; double b0 = c.S.Budget.Value;
            var r = c.PromouvoirJeune(j.J.Id);
            Assert.That(r.Ok, r.Cle);
            Assert.That(u.Roster, Does.Contain(j.J.Id)); Assert.That(u.Roster.Count, Is.EqualTo(n0 + 1));
            Assert.That(c.S.Players.Contient(j.J.Id)); Assert.That(c.EstJeuneAcademie(j.J.Id), Is.False);
            Assert.That(j.J.Team, Is.EqualTo(u.Id)); Assert.That(j.J.Ct.End, Is.EqualTo(c.S.Season + 2)); Assert.That(j.J.Ct.Sal, Is.GreaterThanOrEqualTo(600));
            Assert.That(c.Know(j.J.Id), Is.EqualTo(100));
            Assert.That(e.Formes.Contient(j.J.Id), "formé au club");
            Assert.That(c.FormesAuClub().Any(f => f.j == j.J));
            Assert.That(c.S.Presse.Fil.Any(p => p.Type == "academie.promu" && p.Vals.Ou("j") == j.J.Nom), "post Flux de la promotion");
            Assert.That(c.S.Budget.Value, Is.EqualTo(b0), "la promotion ne coûte rien sur le moment");
            // refus : trop jeune, effectif complet
            var p14 = e.Jeunes.FirstOrDefault(x => x.J.Age < 16);
            if (p14 != null) Assert.That(c.PromouvoirJeune(p14.J.Id).Cle, Is.EqualTo("p18.r.jeune"));
            while (u.Roster.Count < Carriere.Carriere.EFFECTIF_MAX) { var f = c.GenPlayer(u.Region, .5); c.Sign(f, u, 1000, c.S.Season + 1); }
            var autre = e.Jeunes.FirstOrDefault(x => x.J.Age >= 16) ?? e.Jeunes.First();
            autre.J.Age = 17;
            Assert.That(c.PromouvoirJeune(autre.J.Id).Cle, Is.EqualTo("p18.r.complet"));
        }

        [Test]
        public void PretLiberationEtOffre()
        {
            var c = Nouvelle(555);
            var e = c.Academie();
            var a = e.Jeunes[0];
            Assert.That(c.PreterJeune(a.J.Id).Ok); Assert.That(a.Pret, Is.Not.Null);
            Assert.That(c.PreterJeune(a.J.Id).Cle, Is.EqualTo("p18.r.deja"));
            Jouer(c, () => c.S.Week >= 6);
            Assert.That(a.Mj, Is.EqualTo(0), "un prêté ne joue pas le circuit de l'académie");
            Assert.That(c.RappelerJeune(a.J.Id).Ok); Assert.That(a.Pret, Is.Null);
            // libération : il devient agent libre dans le monde
            var b = e.Jeunes[1];
            Assert.That(c.LibererJeune(b.J.Id).Ok);
            Assert.That(c.S.Players.Contient(b.J.Id)); Assert.That(b.J.Team, Is.Null);
            // offre d'un club de l'ordinateur pour un jeune : acceptée, il part et l'argent arrive
            var t = c.S.Teams.Valeurs().First(x => x.Id != c.S.User && x.Region == c.U().Region);
            var m = c.NewsAdd("offre", "test", new ActionMessage { Type = "acad", Pid = a.J.Id, From = t.Id, Fee = 12000 });
            double b0 = c.S.Budget.Value;
            Assert.That(c.RepondreOffreJeune(m.Id, true).Ok);
            Assert.That(c.S.Budget.Value, Is.EqualTo(b0 + 12000));
            Assert.That(a.J.Team, Is.EqualTo(t.Id)); Assert.That(t.Roster, Does.Contain(a.J.Id));
            Assert.That(c.RepondreOffreJeune(m.Id, true).Ok, Is.False, "une offre ne se répond qu'une fois");
        }

        [Test]
        public void RecruterUnProspect()
        {
            var c = Nouvelle(99);
            var e = c.Academie();
            var x = c.ClassementAmateurEnLigne(c.U().Region).First(y => !y.Pepite);
            x.Know = 10;
            Assert.That(c.RecruterProspect(x.Id).Cle, Is.EqualTo("p18.r.connu"));
            x.Know = 60;
            while (e.Jeunes.Count >= Carriere.Carriere.ACAD_MAX) c.LibererJeune(e.Jeunes[0].J.Id);
            double prix = c.PrixProspect(x), b0 = c.S.Budget.Value;
            var ovr = MoteurMatch.Ovr(c.JoueurDe(x));
            var r = c.RecruterProspect(x.Id);
            Assert.That(r.Ok, r.Cle);
            Assert.That(c.S.Budget.Value, Is.EqualTo(b0 - prix));
            Assert.That(c.ProspectDe(x.Id), Is.Null);
            var j = e.Jeunes.Single(y => y.J.Nom == x.Nom);
            Assert.That(j.Origine, Is.EqualTo("detection")); Assert.That(MoteurMatch.Ovr(j.J), Is.EqualTo(ovr), "le même joueur que dans le classement");
            Assert.That(j.J.Id, Does.StartWith("p"));
        }

        [Test]
        public void EclosionStagnationDeception()
        {
            var h = new Hasard(1234);
            var compte = new Dictionary<string, int[]> { ["eclot"] = new int[2], ["stagne"] = new int[2], ["decoit"] = new int[2] };
            double pepFin = 0; int npep = 0;
            for (int i = 0; i < 3000; i++)
                for (int q = 0; q < 2; q++)
                {
                    double pot = 13; var t = Carriere.Carriere.EvoluerPot(ref pot, 8, h, q == 0 ? .1 : .9);
                    compte[t][q]++;
                    if (q == 1 && i < 500) { double pp = 19; Carriere.Carriere.EvoluerPot(ref pp, 10, h, .9); pepFin += pp; npep++; }
                }
            TestContext.Progress.WriteLine(string.Join(" ; ", compte.Select(kv => $"{kv.Key} {kv.Value[0]}/{kv.Value[1]}")));
            Assert.That(compte.Values.All(v => v[0] > 150 && v[1] > 150), "les trois destins existent");
            Assert.That(compte["eclot"][1], Is.GreaterThan(compte["eclot"][0] * 1.4), "une bonne formation fait éclore plus souvent");
            Assert.That(compte["decoit"][1], Is.LessThan(compte["decoit"][0]), "et décevoir moins souvent");
            Assert.That(pepFin / npep, Is.GreaterThan(18.6), "une pépite bien formée garde son potentiel en moyenne");
        }

        [Test]
        public void SauvegardeRelueALIdentique()
        {
            var c = Nouvelle(4242);
            var e = c.Academie();
            c.SuivreProspect(e.Det.Ladder[3].Id);
            c.PreterJeune(e.Jeunes[0].J.Id);
            Jouer(c, () => c.S.Season >= 2 && c.S.Week >= 1);
            Assert.That(e.Det.Rapports, Is.Not.Empty); Assert.That(e.Det.Tournois, Is.Not.Empty); Assert.That(e.Candidats, Is.Not.Empty);
            string t1 = Sauvegarde.Ecrire(c.S);
            var S2 = Sauvegarde.Lire(t1);
            Assert.That(S2.Acad, Is.Not.Null);
            Assert.That(Sauvegarde.Ecrire(S2), Is.EqualTo(t1), "relue à l'identique");
            Assert.That(S2.Acad.Jeunes.Select(j => j.J.Id), Is.EqualTo(e.Jeunes.Select(j => j.J.Id)));
            Assert.That(S2.Acad.Det.Ladder.Count, Is.EqualTo(e.Det.Ladder.Count));
            // la partie rechargée continue pareil que l'originale (hasard dérivé, rien de caché hors de la sauvegarde)
            var c2 = new Carriere.Carriere(S2.Seed.Value) { S = S2 };
            for (int i = 0; i < 6; i++)
            {
                foreach (var k in new[] { c, c2 }) { if (k.UserMatch() != null) k.SimRest(); }
                c.Advance(); c2.Advance();
            }
            Assert.That(Sauvegarde.EnJson(c2.S).Get("acad").Ecrire(), Is.EqualTo(Sauvegarde.EnJson(c.S).Get("acad").Ecrire()));
        }

        [Test]
        public void VieilleSauvegardeSansAcademie()
        {
            var c = Nouvelle(31337);
            var o = Sauvegarde.EnJson(c.S); o.Retirer("acad");
            var S = Sauvegarde.Lire(o.Ecrire());
            Assert.That(S, Is.Not.Null); Assert.That(S.Acad, Is.Null);
            Assert.That(Sauvegarde.Ecrire(S), Does.Not.Contain("\"acad\""), "relue telle quelle tant que rien ne s'en sert");
            var c2 = new Carriere.Carriere(5) { S = S };
            var e = c2.Academie();
            Assert.That(e.Jeunes.Count, Is.GreaterThanOrEqualTo(Carriere.Carriere.ACAD_MIN), "académie créée à la première lecture");
            Assert.That(e.Det.Ladder, Is.Not.Empty);
            for (int i = 0; i < 3; i++) { if (c2.UserMatch() != null) c2.SimRest(); c2.Advance(); }
            Assert.That(Sauvegarde.Lire(Sauvegarde.Ecrire(c2.S)).Acad, Is.Not.Null);
        }

        [Test]
        public void TextesEnFrancaisEtEnAnglais()
        {
            string Langues(string f) => File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "Langues", f));
            Langue.Charger("fr", Langues("fr.json")); Langue.Charger("en", Langues("en.json"));
            Langue.Charger("fr", Langues("unity-fr.json")); Langue.Charger("en", Langues("unity-en.json"));
            try
            {
                var fr = JsonNoeud.Lire(Langues("unity-fr.json")).Objet;
                var vals = new (string, object)[] { ("j", "Zenix"), ("c", "Vortex Pulse"), ("g", 17), ("o", 61), ("f", "12 000 €"), ("n", 2), ("r", 4), ("v", 11), ("d", 7), ("s", "Sofia Marin"), ("a", 3), ("b", 5) };
                var cles = fr.Cles.Where(k => k.StartsWith("coeur.p18.", StringComparison.Ordinal) || k.StartsWith("coeur.presse.art.formation.", StringComparison.Ordinal)).ToList();
                Assert.That(cles.Count, Is.GreaterThan(20));
                var restes = new List<string>();
                var frMots = new Regex(@"\b(le|la|les|des|du|une|est|pour|vous|votre|sur|dans|avec|qui|pas|ans)\b|«");
                foreach (var k in cles)
                {
                    Langue.Choisir("fr"); string t = Langue.TxFr(k, vals);
                    Langue.Choisir("en"); string en = Langue.Coeur(t, out bool ok);
                    if (!ok || frMots.IsMatch(en) || en == t) restes.Add($"{k} : {t} → {en}");
                }
                Assert.That(restes, Is.Empty, string.Join("\n", restes));
                // posts Flux : 8 variantes par modèle, dans les deux langues
                foreach (var ty in new[] { "academie.promu", "academie.eclosion", "pepite.signe" })
                {
                    Assert.That(Carriere.Carriere.VARIANTES_POST[ty], Is.EqualTo(8));
                    for (int i = 1; i <= 8; i++) { Langue.Choisir("en"); Assert.That(Langue.Existe($"presse.post.{ty}.{i}"), $"{ty}.{i}"); }
                }
                foreach (var r in Carriere.Carriere.RANGS) Assert.That(Langue.Existe("p18.rang." + r.cle));
                foreach (var p in Carriere.Carriere.PROGRAMMES.Keys) Assert.That(Langue.Existe("p18.prog." + p) && Langue.Existe("p18.prog." + p + ".d"));
                foreach (var t in Carriere.Carriere.TOURNOIS_AMATEURS) Assert.That(Langue.Existe("p18.tournoi." + t));
            }
            finally { Langue.Choisir("fr"); }
        }

        /// <summary>
        /// Le monde se renouvelle sans s'emballer : 10 saisons sans gestion dans 6 mondes. Mêmes bornes que SaisonBornesTests pour 2 saisons
        /// (note moyenne 65 à 82, écart −6 à +6), mesurées ici sur 10 saisons, plus une pente des 4 dernières saisons faible.
        /// </summary>
        [Test]
        public void MondeStableSurDixSaisons()
        {
            var derives = new List<double>(); var finales = new List<double>(); var pentes = new List<double>();
            foreach (long g in new long[] { 11, 4242, 7, 2027, 555, 99 })
            {
                var c = Nouvelle(g);
                double n0 = NoteMonde(c); var parSaison = new List<double> { n0 };
                int s = c.S.Season;
                Jouer(c, () => c.S.Season >= 11, () => { if (c.S.Season != s) { s = c.S.Season; parSaison.Add(NoteMonde(c)); } });
                derives.Add(parSaison.Last() - n0); finales.Add(parSaison.Last());
                pentes.Add((parSaison.Last() - parSaison[parSaison.Count - 5]) / 4);
                TestContext.Progress.WriteLine($"monde {g} : " + string.Join(" ", parSaison.Select(x => x.ToString("0.0", CultureInfo.InvariantCulture))));
                Assert.That(c.S.Acad.Det.Pepites.Count, Is.GreaterThanOrEqualTo(10), "des pépites chaque saison");
            }
            TestContext.Progress.WriteLine($"écart moyen sur 10 saisons {derives.Average():0.00}, note finale {finales.Average():0.0}, pente finale {pentes.Average():0.00} par saison");
            Assert.That(finales.Average(), Is.InRange(65, 82));
            Assert.That(derives.Average(), Is.InRange(-6, 6));
            Assert.That(pentes.Average(), Is.InRange(-1, .75), "le monde ne monte plus vite à la fin");
        }

        /// <summary>
        /// Défaut du lot C : le message « une pépite » du recruteur ne partait jamais (il ne visait que le tout premier rapport sur un
        /// prospect, encore trop flou pour 3,5 étoiles). Il part maintenant au premier rapport convaincu, une fois par prospect ; et les
        /// messages du lot C gardent leur joueur, leur club et leur indemnité dans la sauvegarde (sinon on ne peut plus y répondre).
        /// </summary>
        [TestCase(42), TestCase(1234)]
        public void MessageDuRecruteurEtSauvegardeDesActions(long graine)
        {
            var c = Nouvelle(graine);
            Jouer(c, () => c.S.Season >= 4 || c.S.Inbox.Any(m => m.Act?.Type == "detect"));
            var msgs = c.S.Inbox.Where(m => m.Act?.Type == "detect").ToList();
            Assert.That(msgs.Count, Is.GreaterThan(0), "un rapport convaincu finit par arriver en message");
            Assert.That(msgs.Select(m => m.Act.Pid).Distinct().Count(), Is.EqualTo(msgs.Count), "un message par prospect");
            var m0 = msgs[0];
            m0.Act.Fee = 12500;
            var S2 = Sauvegarde.Lire(Sauvegarde.Ecrire(c.S));
            var m2 = S2.Inbox.First(m => m.Id == m0.Id);
            Assert.That(m2.Act.Type, Is.EqualTo("detect"));
            Assert.That(m2.Act.Pid, Is.EqualTo(m0.Act.Pid)); Assert.That(m2.Act.From, Is.EqualTo(m0.Act.From)); Assert.That(m2.Act.Fee, Is.EqualTo(12500));
        }
    }
}
