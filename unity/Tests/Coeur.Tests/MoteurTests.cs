using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using Kickdrive.Coeur.Commun;
using Kickdrive.Coeur.Moteur;
using NUnit.Framework;

namespace Kickdrive.Coeur.Tests
{
    /// <summary>
    /// Porte de U1 (docs/MIGRATION-UNITY.md) : le moteur C# rejoue les 3 × 334 manches de référence de la version navigateur
    /// (unity/Tests/Reference/matchs-*.json) et doit retrouver les mêmes scores, les mêmes événements et le même état final des joueurs.
    /// La boucle reprend celle de outils/exporter-reference.js.
    /// Test d'identité avec la référence navigateur : une PR de Production 2 qui change volontairement le moteur peut le retirer
    /// en le disant dans sa description (le garde-fou d'équilibrage est SaisonBornesTests).
    /// </summary>
    [Category("ReferenceNavigateur")]
    public class MoteurTests
    {
        static JsonElement Lire(string nom) =>
            JsonDocument.Parse(File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "Reference", nom))).RootElement;

        static List<string> Liste(JsonElement e) => e.EnumerateArray().Select(x => x.GetString()).ToList();

        static Joueur LireJoueur(JsonElement j)
        {
            var p = new Joueur
            {
                Id = j.GetProperty("id").GetString(), Nom = j.GetProperty("name").GetString(), Role = j.GetProperty("role").GetString(),
                Region = j.GetProperty("region").GetString(), Mor = j.GetProperty("mor").GetDouble(), Fat = j.GetProperty("fat").GetDouble(),
                Tilt = j.GetProperty("tilt").GetDouble(),
            };
            foreach (var a in j.GetProperty("a").EnumerateObject()) p.A[Attr.Indice(a.Name)] = a.Value.GetDouble();
            foreach (var c in j.GetProperty("chem").EnumerateObject()) p.Chem[c.Name] = c.Value.GetDouble();
            return p;
        }

        static Equipe LireEquipe(JsonElement e)
        {
            var t = new Equipe
            {
                Id = e.GetProperty("id").GetString(), Region = e.GetProperty("region").GetString(), Roster = Liste(e.GetProperty("roster")),
                Starters = Liste(e.GetProperty("starters")), StaffQ = e.GetProperty("staffQ").GetDouble(),
            };
            foreach (var r in e.GetProperty("role").EnumerateObject()) t.Role[r.Name] = r.Value.GetString();
            var tac = e.GetProperty("tac");
            t.Tac = new Tactique
            {
                Style = tac.GetProperty("style").GetString(), Kick = tac.GetProperty("kick").GetString(), Tempo = tac.GetProperty("tempo").GetInt32(),
                Press = tac.GetProperty("press").GetInt32(), Boost = tac.GetProperty("boost").GetInt32(), Demo = tac.GetProperty("demo").GetInt32(),
            };
            if (e.TryGetProperty("manager", out var m))
            {
                t.Manager = new Direction { Coach = m.GetProperty("coach").GetDouble() };
                foreach (var pk in m.GetProperty("picks").EnumerateObject()) t.Manager.Picks[int.Parse(pk.Name)] = Liste(pk.Value);
            }
            return t;
        }

        static string Ligne(Evenement ev) => string.Join("|", ev.Kind, ev.Side.ToString(CultureInfo.InvariantCulture), ev.Goal.ToString(CultureInfo.InvariantCulture),
            ev.Act != null ? ev.Act.P.Id : "", ev.Sub ?? "", string.Join("-", ev.Sc), ((long)Outils.RoundJs(ev.T * 1e6)).ToString(CultureInfo.InvariantCulture),
            ((long)Outils.RoundJs(ev.Dur * 1e6)).ToString(CultureInfo.InvariantCulture));

        [TestCase(11)]
        [TestCase(4242)]
        [TestCase(987654)]
        public void MemesManchesQueLeNavigateur(int graine)
        {
            var r = Lire($"matchs-{graine}.json");
            var entree = r.GetProperty("entree");
            var T = entree.GetProperty("equipes").EnumerateArray().Select(LireEquipe).ToList();
            var P = entree.GetProperty("joueurs").EnumerateObject().ToDictionary(x => x.Name, x => LireJoueur(x.Value));
            var m = new MoteurMatch(new Hasard(graine)) { Pl = id => P[id], EstImport = (p, t) => p.Region != t.Region, ImportsMax = 1 };
            var attendues = r.GetProperty("manches").EnumerateArray().ToList();
            int j = 0, E = T.Count;
            for (int k = 0; j < attendues.Count; k++)
            {
                var ta = T[k % E]; var tb = T[(k * 3 + 1 + k / E) % E];
                if (ta == tb) continue;
                var ctx = new ContexteMatch { N = new[] { 3, 3, 2, 1 }[k % 4], Lan = k % 5 == 0 };
                int wa = 0, wb = 0;
                while (wa < 2 && wb < 2)
                {
                    var g = m.NouvelleManche(ta, tb, ctx);
                    var evs = new List<Evenement>();
                    while (!g.Done) evs.Add(g.Step());
                    m.PostGame(g, ctx);
                    var a = attendues[j]; string ou = $"graine {graine}, manche {j} ({ta.Id}-{tb.Id}, {ctx.N}c{ctx.N})";
                    if (a.TryGetProperty("evenements", out var det))
                    {
                        var dl = det.EnumerateArray().ToList();
                        for (int i = 0; i < Math.Min(dl.Count, evs.Count); i++)
                        {
                            Assert.That(Ligne(evs[i]), Is.EqualTo(dl[i].GetProperty("ligne").GetString()), $"{ou}, événement {i}");
                            Assert.That(evs[i].Txt, Is.EqualTo(dl[i].GetProperty("txt").GetString()), $"{ou}, texte {i}");
                        }
                    }
                    uint h = Empreinte.Debut;
                    foreach (var ev in evs) h = Empreinte.Ajouter(h, Ligne(ev) + "\n");
                    Assert.That(g.Sc, Is.EqualTo(a.GetProperty("sc").EnumerateArray().Select(x => x.GetInt32()).ToArray()), $"{ou} : score");
                    Assert.That(g.Ot, Is.EqualTo(a.GetProperty("ot").GetBoolean()), $"{ou} : prolongation");
                    Assert.That(evs.Count, Is.EqualTo(a.GetProperty("pas").GetInt32()), $"{ou} : nombre d'événements");
                    Assert.That((long)Outils.RoundJs(g.T * 1e6), Is.EqualTo(a.GetProperty("t").GetInt64()), $"{ou} : durée");
                    var mvp = a.GetProperty("mvp");
                    Assert.That(g.Mvp?.P.Id, Is.EqualTo(mvp.ValueKind == JsonValueKind.Null ? null : mvp.GetString()), $"{ou} : MVP");
                    Assert.That(h, Is.EqualTo(a.GetProperty("hash").GetUInt32()), $"{ou} : empreinte des événements");
                    j++;
                    if (g.Sc[0] > g.Sc[1]) wa++; else wb++;
                    m.AiAdjust(ta, g.Sc[0] < g.Sc[1]);
                    m.AiAdjust(tb, g.Sc[1] < g.Sc[0]);
                }
                m.SeriesAfter(ta, tb, wa > wb);
            }

            Assert.That(m.H.Graine, Is.EqualTo(r.GetProperty("graineFin").GetInt64()), "graine finale");
            var fin = r.GetProperty("fin");
            foreach (var e in fin.GetProperty("equipes").EnumerateArray())
            {
                var t = T.First(x => x.Id == e.GetProperty("id").GetString());
                Assert.That(t.Starters, Is.EqualTo(Liste(e.GetProperty("starters"))), $"{t.Id} : titulaires");
                var tac = e.GetProperty("tac");
                Assert.That((t.Tac.Style, t.Tac.Tempo, t.Tac.Press, t.Tac.Demo),
                    Is.EqualTo((tac.GetProperty("style").GetString(), tac.GetProperty("tempo").GetInt32(), tac.GetProperty("press").GetInt32(), tac.GetProperty("demo").GetInt32())), $"{t.Id} : tactique");
            }
            foreach (var x in fin.GetProperty("joueurs").EnumerateObject())
            {
                var p = P[x.Name]; var j2 = x.Value; var ss = j2.GetProperty("ss");
                Assert.That(p.Mor, Is.EqualTo(j2.GetProperty("mor").GetDouble()), $"{p.Id} : moral");
                Assert.That(p.Fat, Is.EqualTo(j2.GetProperty("fat").GetDouble()), $"{p.Id} : fatigue");
                Assert.That(new[] { p.Ss.Gp, p.Ss.G, p.Ss.As, p.Ss.Sv, p.Ss.Sh, p.Ss.Mvp, p.Car.Gp, p.Car.G },
                    Is.EqualTo(new[] { ss.GetProperty("gp").GetInt32(), ss.GetProperty("g").GetInt32(), ss.GetProperty("as").GetInt32(), ss.GetProperty("sv").GetInt32(),
                        ss.GetProperty("sh").GetInt32(), ss.GetProperty("mvp").GetInt32(), j2.GetProperty("car").GetProperty("gp").GetInt32(), j2.GetProperty("car").GetProperty("g").GetInt32() }), $"{p.Id} : stats");
                var chem = j2.GetProperty("chem").EnumerateObject().ToDictionary(c => c.Name, c => c.Value.GetDouble());
                Assert.That(p.Chem, Is.EquivalentTo(chem), $"{p.Id} : entente");
            }
        }
    }
}
