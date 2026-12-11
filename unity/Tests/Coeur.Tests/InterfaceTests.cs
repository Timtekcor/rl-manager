using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Kickdrive.Coeur.Commun;
using NUnit.Framework;

namespace Kickdrive.Coeur.Tests
{
    /// <summary>P26 (#432) : textes de l'interface triple A (questions des écrans, mises en scène, volume de l'interface) et thème accepté par Unity.</summary>
    public class InterfaceTests
    {
        static string Langues(string f) => File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "Langues", f));

        /// <summary>Sous-onglets des rubriques (Regie.RUBS) : chacun a sa question.</summary>
        static readonly string[] ONGLETS = { "home", "msg", "flux", "carr", "squad", "tac", "train", "staff", "acad", "rec", "ctr", "comp", "world", "hist", "fin", "inst", "com", "shop", "dealer" };
        static readonly string[] GENRES = { "signature", "titre", "promotion", "licenciement", "record" };

        [Test]
        public void ChaqueEcranASaQuestionEtChaqueMomentSonTitre()
        {
            foreach (var code in new[] { "fr", "en" })
            {
                Langue.Charger(code, Langues("unity-" + code + ".json")); Langue.Choisir(code);
                foreach (var o in ONGLETS) { Assert.IsTrue(Langue.Existe("u.q." + o), $"u.q.{o} ({code})"); StringAssert.EndsWith("?", Langue.Tx("u.q." + o).Trim(), $"u.q.{o} ({code}) est une question"); }
                foreach (var g in GENRES) Assert.IsTrue(Langue.Existe("u.mes." + g), $"u.mes.{g} ({code})");
                foreach (var k in new[] { "u.mes.continuer", "u.mes.suivant", "u.opt.interface", "u.opt.volui", "u.opt.volui.d", "u.mes.signature.d", "u.mes.titre.d", "u.mes.palier.d", "u.mes.poste.d", "u.mes.licenciement.d", "u.mes.record.avant" })
                    Assert.IsTrue(Langue.Existe(k), $"{k} ({code})");
            }
            Langue.Choisir("fr");
        }

        static string Theme()
        {
            var d = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (d != null && !Directory.Exists(Path.Combine(d.FullName, "Assets", "Jeu", "Ecrans", "Theme"))) d = d.Parent;
            return d == null ? null : Path.Combine(d.FullName, "Assets", "Jeu", "Ecrans", "Theme");
        }

        [Test]
        public void LeThemeNUtiliseQueCeQuUnityAccepte()
        {
            var dossier = Theme();
            if (dossier == null) Assert.Ignore("dossier du thème introuvable depuis le dossier des tests");
            foreach (var f in Directory.GetFiles(dossier, "*.uss"))
            {
                var s = Regex.Replace(File.ReadAllText(f), @"/\*.*?\*/", "", RegexOptions.Singleline);
                foreach (var interdit in new[] { "cubic-bezier", "line-height", ":last-child", "align-content: space-between" })
                    Assert.IsFalse(s.Contains(interdit), $"{Path.GetFileName(f)} : « {interdit} » est refusé par Unity");
            }
            // les transitions de l'interface P26 restent entre 150 et 250 ms (0 s : animations réduites)
            var p26 = File.ReadAllText(Path.Combine(dossier, "Interface.uss"));
            foreach (Match m in Regex.Matches(p26, @"transition-duration:\s*(\d+)(ms|s)"))
            {
                int ms = int.Parse(m.Groups[1].Value) * (m.Groups[2].Value == "s" ? 1000 : 1);
                Assert.IsTrue(ms == 0 || (ms >= 150 && ms <= 250), $"Interface.uss : {m.Value} hors de 150–250 ms");
            }
        }

        /// <summary>P26 (non-régression passe 25) : .eb-role est partagée par le Garage (pastilles .tag) et le sélecteur de la Tactique (.tx-role) ;
        /// une règle de EcransB.uss ne la stylise jamais seule (« .eb-role {… » ou « , .eb-role {… ») mais toujours précédée d'une autre classe (.tag.eb-role, .tx-role.eb-role).</summary>
        [Test]
        public void LaClassePartageeEbRoleEstToujoursPrefixee()
        {
            var dossier = Theme();
            if (dossier == null) Assert.Ignore("dossier du thème introuvable depuis le dossier des tests");
            var s = Regex.Replace(File.ReadAllText(Path.Combine(dossier, "EcransB.uss")), @"/\*.*?\*/", "", RegexOptions.Singleline);
            foreach (Match regle in Regex.Matches(s, @"([^{}]+)\{"))
                foreach (var sel in regle.Groups[1].Value.Split(','))
                    // refusé : le sélecteur commence par .eb-role (« .eb-role {… », « , .eb-role:hover {… ») ; accepté : « .tag.eb-role », « .eb-garage .eb-role »
                    Assert.IsFalse(Regex.IsMatch(sel.Trim(), @"^\.eb-role(?![\w-])"),
                        $"EcransB.uss : « {sel.Trim()} » stylise .eb-role sans classe devant (classe partagée Garage/Tactique) : écris .tag.eb-role ou .tx-role.eb-role");
        }
    }
}
