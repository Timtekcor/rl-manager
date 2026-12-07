using System;
using System.Globalization;
using System.IO;
using System.Text.Json;
using Kickdrive.Coeur.Commun;
using NUnit.Framework;

namespace Kickdrive.Coeur.Tests
{
    /// <summary>
    /// Le cœur C# retrouve au bit près les bases de la version navigateur (unity/Tests/Reference/bases.json,
    /// écrit par node outils/exporter-reference.js) : suite du hasard et Math.exp de JavaScript.
    /// </summary>
    public class BasesTests
    {
        static JsonElement Lire(string nom) =>
            JsonDocument.Parse(File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "Reference", nom))).RootElement;

        static double Bits(string hex) => BitConverter.Int64BitsToDouble(long.Parse(hex, NumberStyles.HexNumber));

        [Test]
        public void HasardIdentiqueAuNavigateur()
        {
            foreach (var g in Lire("bases.json").GetProperty("hasard").EnumerateArray())
            {
                var h = new Hasard(g.GetProperty("graine").GetInt64());
                foreach (var v in g.GetProperty("rnd").EnumerateArray()) Assert.That(h.Rnd(), Is.EqualTo(Bits(v.GetString())));
                foreach (var v in g.GetProperty("ri").EnumerateArray()) Assert.That(h.Ri(-5, 12), Is.EqualTo(v.GetInt32()));
                foreach (var v in g.GetProperty("gauss").EnumerateArray()) Assert.That(h.Gauss(), Is.EqualTo(Bits(v.GetString())));
            }
        }

        [Test]
        public void ExpIdentiqueAuNavigateur()
        {
            int n = 0;
            foreach (var p in Lire("bases.json").GetProperty("exp").EnumerateArray())
            {
                double x = Bits(p[0].GetString()), attendu = Bits(p[1].GetString());
                Assert.That(BitConverter.DoubleToInt64Bits(MathsJs.Exp(x)), Is.EqualTo(BitConverter.DoubleToInt64Bits(attendu)), $"exp({x:R})");
                n++;
            }
            Assert.That(n, Is.GreaterThan(2000));
        }

        /// <summary>Math.Pow de .NET donne les mêmes bits que JavaScript pour les puissances qu'utilise la carrière.</summary>
        [Test]
        public void PowIdentiqueAuNavigateur()
        {
            foreach (var p in Lire("bases.json").GetProperty("pow").EnumerateArray())
            {
                double x = Bits(p[0].GetString()), y = Bits(p[1].GetString()), attendu = Bits(p[2].GetString());
                Assert.That(BitConverter.DoubleToInt64Bits(MathsJs.Pow(x, y)), Is.EqualTo(BitConverter.DoubleToInt64Bits(attendu)), $"pow({x:R}, {y:R})");
            }
        }

        /// <summary>L'empreinte des événements (FNV-1a 32 bits) se calcule pareil en C# : la porte de U1 compare ces empreintes.</summary>
        [Test]
        public void EmpreinteIdentiqueAuNavigateur()
        {
            foreach (var graine in new[] { 11, 4242, 987654 })
            {
                foreach (var m in Lire($"matchs-{graine}.json").GetProperty("manches").EnumerateArray())
                {
                    if (!m.TryGetProperty("evenements", out var evs)) continue;
                    uint h = Empreinte.Debut;
                    foreach (var ev in evs.EnumerateArray()) h = Empreinte.Ajouter(h, ev.GetProperty("ligne").GetString() + "\n");
                    Assert.That(h, Is.EqualTo(m.GetProperty("hash").GetUInt32()));
                }
            }
        }
    }

    /// <summary>FNV-1a 32 bits sur les unités UTF-16, comme fnv() dans outils/exporter-reference.js.</summary>
    public static class Empreinte
    {
        public const uint Debut = 2166136261;

        public static uint Ajouter(uint h, string s)
        {
            foreach (char c in s) { h ^= c; h = unchecked(h * 16777619); }
            return h;
        }
    }
}
