using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Kickdrive.Coeur.Carriere;
using Kickdrive.Coeur.Commun;
using NUnit.Framework;
using static Kickdrive.Coeur.Commun.Outils;

namespace Kickdrive.Coeur.Tests
{
    /// <summary>
    /// Porte de U2 (docs/MIGRATION-UNITY.md) : la carrière C# refait les 3 carrières de référence de la version navigateur
    /// (unity/Tests/Reference/carriere-*.json, 2 saisons sans aucune gestion) et doit retrouver le même monde au départ,
    /// la même graine du hasard après chaque pas et exactement le même état S à la fin. La boucle reprend outils/exporter-reference.js.
    /// </summary>
    public class CarriereTests
    {
        static JsonObjet Lire(string nom) =>
            JsonNoeud.Lire(File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "Reference", nom))).Objet;

        /// <summary>Compare deux arbres JSON : les nombres exactement, les clés des objets dans le même ordre. Renvoie les premiers écarts.</summary>
        static void Comparer(JsonNoeud a, JsonNoeud b, string chemin, List<string> ecarts)
        {
            if (ecarts.Count >= 25) return;
            if (a == null || b == null) { if (a != b) ecarts.Add($"{chemin} : {(a == null ? "absent" : a.Ecrire())} au lieu de {(b == null ? "absent" : b.Ecrire())}"); return; }
            if (a.GetType() != b.GetType()) { ecarts.Add($"{chemin} : {Court(a)} au lieu de {Court(b)}"); return; }
            switch (a)
            {
                case JsonObjet oa:
                    var ob = (JsonObjet)b;
                    foreach (var k in ob.Cles) Comparer(oa.Get(k), ob.Get(k), chemin + "." + k, ecarts);
                    foreach (var k in oa.Cles) if (!ob.A(k)) ecarts.Add($"{chemin}.{k} : en trop ({Court(oa.Get(k))})");
                    if (ecarts.Count == 0 && !oa.Cles.SequenceEqual(ob.Cles)) ecarts.Add($"{chemin} : ordre des clés {string.Join(",", oa.Cles.Take(12))}… au lieu de {string.Join(",", ob.Cles.Take(12))}…");
                    break;
                case JsonTableau ta:
                    var tb = (JsonTableau)b;
                    if (ta.Count != tb.Count) ecarts.Add($"{chemin} : {ta.Count} éléments au lieu de {tb.Count}");
                    for (int i = 0; i < Math.Min(ta.Count, tb.Count); i++) Comparer(ta[i], tb[i], $"{chemin}[{i}]", ecarts);
                    break;
                default:
                    if (a.Ecrire() != b.Ecrire() && !(a is JsonNombre na && b is JsonNombre nb && na.V == nb.V)) ecarts.Add($"{chemin} : {Court(a)} au lieu de {Court(b)}");
                    break;
            }
        }

        static string Court(JsonNoeud n) { var s = n.Ecrire(); return s.Length > 160 ? s.Substring(0, 160) + "…" : s; }

        static void Pareil(JsonNoeud obtenu, JsonNoeud attendu, string quoi)
        {
            var ecarts = new List<string>();
            Comparer(obtenu, attendu, quoi, ecarts);
            Assert.That(ecarts, Is.Empty, string.Join("\n", ecarts));
        }

        /// <summary>Test d'identité avec la référence navigateur : une PR de Production 2 qui change volontairement la simulation
        /// peut le retirer en le disant dans sa description (le garde-fou d'équilibrage est SaisonBornesTests).</summary>
        [TestCase(11), TestCase(4242), TestCase(987654)]
        [Category("ReferenceNavigateur")]
        public void DeuxSaisonsIdentiques(long graine)
        {
            var R = Lire($"carriere-{graine}.json");
            Assert.That((long)R.Get("graine").Nombre, Is.EqualTo(graine));

            var c = new Carriere.Carriere(graine);
            c.NewWorld(); c.S.Seed = c.H.Graine;
            Pareil(Sauvegarde.EnJson(c.S), R.Get("monde"), "monde");

            var eq = TriJs.Trier(c.S.Teams.Valeurs().Where(t => t.Region == "EU").ToList(), (a, b) => b.Rep - a.Rep)[7];
            Assert.That(eq.Id, Is.EqualTo(R.Get("equipe").Texte));
            c.StartCareer(eq.Id, new OptionsCarriere { Man = "Test" });

            var pas = R.Get("pas").Tableau;
            string Pas(int k) => $"[{k},{c.S.Season},{c.S.Week},{c.H.Graine},{Carriere.Carriere.NombreJs(RoundJs(c.S.Budget.Value))}]";
            int i = 0;
            void Verifier(int k)
            {
                Assert.That(i, Is.LessThan(pas.Count), "plus de pas que la référence");
                Assert.That(Pas(k), Is.EqualTo(pas[i].Ecrire()), $"pas {i} : écart avec la référence (le précédent était {(i > 0 ? pas[i - 1].Ecrire() : "-")})");
                i++;
            }
            Verifier(0);
            int s0 = c.S.Season, g = 0;
            while (c.S.Season < s0 + 2 && g++ < 2000)
            {
                if (c.UserMatch() != null) { c.SimRest(); Verifier(1); continue; }
                c.Advance(); Verifier(2);
            }
            Assert.That(i, Is.EqualTo(pas.Count), "moins de pas que la référence");
            c.S.Seed = c.H.Graine;
            Pareil(Sauvegarde.EnJson(c.S), R.Get("fin"), "fin");
        }

        [TestCase(11), TestCase(4242), TestCase(987654)]
        public void SauvegardeDuNavigateurRelue(long graine)
        {
            var fin = Lire($"carriere-{graine}.json").Get("fin");
            var S = Sauvegarde.Lire(fin.Ecrire());
            Assert.That(S, Is.Not.Null);
            Pareil(Sauvegarde.EnJson(S), fin, "relue");
            // au caractère près : même texte que JSON.stringify(S) du navigateur (nombres, échappements, ordre des clés)
            var brut = File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "Reference", $"carriere-{graine}.json")).TrimEnd();
            int i = brut.LastIndexOf("\"fin\":{\"v\":", StringComparison.Ordinal);
            Assert.That(Sauvegarde.Ecrire(S), Is.EqualTo(brut.Substring(i + 6, brut.Length - i - 7)));
        }
    }
}
