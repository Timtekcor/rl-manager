using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kickdrive.Coeur.Carriere;
using Kickdrive.Coeur.Commun;
using Kickdrive.Coeur.Partage;
using NUnit.Framework;

namespace Kickdrive.Coeur.Tests
{
    /// <summary>P23 · Images et clips à partager (#429) : encodeur GIF (relu par un décodeur indépendant), filigrane, noms de fichiers,
    /// carte de fin de saison (données sur plusieurs saisons simulées, mise en page, note du manager).</summary>
    public class PartageTests
    {
        static string Langues(string f) => File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "Langues", f));

        [OneTimeSetUp]
        public void Charger()
        {
            Langue.Charger("fr", Langues("fr.json")); Langue.Charger("en", Langues("en.json"));
            Langue.Charger("fr", Langues("unity-fr.json")); Langue.Charger("en", Langues("unity-en.json"));
            Langue.Choisir("fr");
        }

        /* ---------- décodeur GIF minimal (pour relire ce que l'encodeur écrit) ---------- */
        sealed class GifLu { public int L, H; public byte[] Palette; public List<byte[]> Images = new List<byte[]>(); public List<int> Delais = new List<int>(); public List<int> Transparents = new List<int>(); public bool Boucle; }

        static GifLu Decoder(byte[] f)
        {
            int p = 0;
            int Mot() { int v = f[p] | (f[p + 1] << 8); p += 2; return v; }
            Assert.That(System.Text.Encoding.ASCII.GetString(f, 0, 6), Is.EqualTo("GIF89a"));
            p = 6;
            var g = new GifLu { L = Mot(), H = Mot() };
            int drapeaux = f[p]; p += 3;
            Assert.That(drapeaux & 0x80, Is.Not.Zero, "table de couleurs globale");
            int n = 1 << ((drapeaux & 7) + 1);
            g.Palette = f.Skip(p).Take(n * 3).ToArray(); p += n * 3;
            while (true)
            {
                int b = f[p++];
                if (b == 0x3B) break;
                if (b == 0x21)
                {
                    int lab = f[p++];
                    var donnees = new List<byte>();
                    while (f[p] != 0) { int t = f[p++]; donnees.AddRange(f.Skip(p).Take(t)); p += t; }
                    p++;
                    if (lab == 0xF9) { g.Delais.Add(donnees[1] | (donnees[2] << 8)); g.Transparents.Add((donnees[0] & 1) != 0 ? donnees[3] : -1); }
                    if (lab == 0xFF && System.Text.Encoding.ASCII.GetString(donnees.Take(11).ToArray()) == "NETSCAPE2.0") g.Boucle = true;
                    continue;
                }
                Assert.That(b, Is.EqualTo(0x2C), "descripteur d'image attendu");
                p += 4; int l = Mot(), h = Mot(); int fl = f[p++];
                Assert.That(fl & 0x80, Is.Zero, "pas de table locale");
                int min = f[p++];
                var lzw = new List<byte>();
                while (f[p] != 0) { int t = f[p++]; lzw.AddRange(f.Skip(p).Take(t)); p += t; }
                p++;
                g.Images.Add(DecoderLzw(lzw.ToArray(), min, l * h));
            }
            return g;
        }

        static byte[] DecoderLzw(byte[] d, int min, int n)
        {
            int clear = 1 << min, fin = clear + 1;
            var pre = new int[4096]; var suf = new byte[4096]; var lon = new int[4096];
            for (int i = 0; i < clear; i++) { pre[i] = -1; suf[i] = (byte)i; lon[i] = 1; }
            int taille = min + 1, libre = fin + 1, prec = -1;
            var sortie = new List<byte>(n);
            int acc = 0, nacc = 0, pos = 0;
            byte Premier(int c) { while (pre[c] >= 0) c = pre[c]; return suf[c]; }
            void Sortir(int c) { var t = new byte[lon[c]]; for (int i = lon[c] - 1; i >= 0; i--) { t[i] = suf[c]; c = pre[c]; } sortie.AddRange(t); }
            while (true)
            {
                while (nacc < taille) { Assert.That(pos, Is.LessThan(d.Length), "flux LZW tronqué"); acc |= d[pos++] << nacc; nacc += 8; }
                int code = acc & ((1 << taille) - 1); acc >>= taille; nacc -= taille;
                if (code == clear) { taille = min + 1; libre = fin + 1; prec = -1; continue; }
                if (code == fin) break;
                if (prec < 0) { Sortir(code); prec = code; continue; }
                if (libre < 4096)
                {
                    byte k = code < libre ? Premier(code) : Premier(prec);
                    pre[libre] = prec; suf[libre] = k; lon[libre] = lon[prec] + 1; libre++;
                }
                Assert.That(code, Is.LessThan(libre), "code inconnu");
                Sortir(code);
                if (libre == (1 << taille) && taille < 12) taille++;
                prec = code;
            }
            Assert.That(sortie.Count, Is.EqualTo(n), "nombre de pixels");
            return sortie.ToArray();
        }

        static byte[] Image(int l, int h, Func<int, int, (int r, int g, int b)> f)
        {
            var px = new byte[l * h * 4];
            for (int y = 0; y < h; y++) for (int x = 0; x < l; x++) { var (r, g, b) = f(x, y); int o = (y * l + x) * 4; px[o] = (byte)r; px[o + 1] = (byte)g; px[o + 2] = (byte)b; px[o + 3] = 255; }
            return px;
        }

        [Test]
        public void GifRelu_PeuDeCouleurs_Exact()
        {
            // 4 couleurs franches : la palette les garde exactement, chaque pixel est relu à sa couleur
            var cols = new[] { (255, 0, 0), (0, 255, 0), (0, 0, 255), (250, 250, 250) };
            var imgs = Enumerable.Range(0, 3).Select(k => Image(37, 23, (x, y) => cols[(x / 5 + y / 3 + k) % 4])).ToList();
            var ms = new MemoryStream();
            int n = EncodeurGif.Ecrire(ms, imgs, 37, 23, 5, basEnHaut: false);
            Assert.That(n, Is.EqualTo(3));
            var g = Decoder(ms.ToArray());
            Assert.That((g.L, g.H), Is.EqualTo((37, 23)));
            Assert.That(g.Boucle, Is.True);
            Assert.That(g.Images.Count, Is.EqualTo(3));
            Assert.That(g.Delais, Is.All.EqualTo(5));
            for (int k = 0; k < 3; k++)
                for (int i = 0; i < 37 * 23; i++)
                {
                    int ix = g.Images[k][i];
                    var (r, gg, b) = cols[(i % 37 / 5 + i / 37 / 3 + k) % 4];
                    Assert.That((g.Palette[ix * 3], g.Palette[ix * 3 + 1], g.Palette[ix * 3 + 2]), Is.EqualTo(((byte)r, (byte)gg, (byte)b)), $"image {k} pixel {i}");
                }
        }

        [Test]
        public void GifRelu_Degrade_TableLzwPleine_EtCouleursProches()
        {
            // un dégradé bruité de 320×180 : beaucoup de couleurs (coupe médiane à 256), la table LZW se remplit et se vide plusieurs fois
            var h = new Hasard(42);
            var imgs = Enumerable.Range(0, 4).Select(k => Image(320, 180, (x, y) => (x * 255 / 319, y * 255 / 179, (int)(h.Rnd() * 256)))).ToList();
            var ms = new MemoryStream();
            EncodeurGif.Ecrire(ms, imgs, 320, 180, 4, basEnHaut: false, tramage: 8);
            var g = Decoder(ms.ToArray());
            Assert.That(g.Images.Count, Is.EqualTo(4));
            double ecart = 0;
            for (int i = 0; i < 320 * 180; i++)
            {
                int ix = g.Images[0][i]; int o = i * 4;
                ecart += Math.Abs(g.Palette[ix * 3] - imgs[0][o]) + Math.Abs(g.Palette[ix * 3 + 1] - imgs[0][o + 1]);
            }
            Assert.That(ecart / (320 * 180 * 2), Is.LessThan(14), "écart moyen rouge/vert par pixel");
        }

        [Test]
        public void Gif_BasEnHaut_RetourneLesLignes()
        {
            // ligne du bas rouge dans le tableau Unity (première ligne) : en haut du GIF elle doit être en bas
            var img = Image(8, 4, (x, y) => y == 0 ? (255, 0, 0) : (0, 0, 0));
            var ms = new MemoryStream();
            EncodeurGif.Ecrire(ms, new[] { img }, 8, 4, 10, basEnHaut: true);
            var g = Decoder(ms.ToArray());
            int bas = g.Images[0][3 * 8], haut = g.Images[0][0];
            Assert.That(g.Palette[bas * 3], Is.EqualTo(255));
            Assert.That(g.Palette[haut * 3], Is.EqualTo(0));
        }

        [Test]
        public void Gif_ImagesRvb_CommeRvba()
        {
            // le clip garde ses images en RVB (3 octets) pour la mémoire : même GIF qu'en RVBA
            var rgba = Image(64, 36, (x, y) => (x * 4, y * 7, (x ^ y) * 3));
            var rgb = new byte[64 * 36 * 3];
            for (int i = 0; i < 64 * 36; i++) { rgb[i * 3] = rgba[i * 4]; rgb[i * 3 + 1] = rgba[i * 4 + 1]; rgb[i * 3 + 2] = rgba[i * 4 + 2]; }
            Filigrane.Dessiner(rgba, 64, 36, true, "AB", 1); Filigrane.Dessiner(rgb, 64, 36, true, "AB", 1, octets: 3);
            var m4 = new MemoryStream(); var m3 = new MemoryStream();
            EncodeurGif.Ecrire(m4, new[] { rgba }, 64, 36, 5, true, 6);
            EncodeurGif.Ecrire(m3, new[] { rgb }, 64, 36, 5, true, 6, octets: 3);
            Assert.That(m3.ToArray(), Is.EqualTo(m4.ToArray()));
        }

        [Test]
        public void Gif_ImageUnie_UneSeuleCouleur()
        {
            var ms = new MemoryStream();
            EncodeurGif.Ecrire(ms, new[] { Image(1, 1, (x, y) => (10, 20, 30)) }, 1, 1, 10, false);
            var g = Decoder(ms.ToArray());
            Assert.That(g.Images[0].Length, Is.EqualTo(1));
            Assert.That(g.Palette.Take(3), Is.EqualTo(new byte[] { 10, 20, 30 }));
        }

        [Test]
        public void Gif_Differences_RecomposeLesMemesImages()
        {
            // pixels inchangés transparents : une fois recomposées (méthode 1), les images sont celles d'un GIF sans différences
            var imgs = Enumerable.Range(0, 5).Select(k => Image(48, 27, (x, y) => x < 10 + k * 6 ? (200, 40, 40) : ((x + y) % 7 == 0 ? (20, 20, 220) : (30, 160, 60)))).ToList();
            var m0 = new MemoryStream(); var m1 = new MemoryStream();
            EncodeurGif.Ecrire(m0, imgs, 48, 27, 5, false, 0, 255);
            EncodeurGif.Ecrire(m1, imgs, 48, 27, 5, false, 0, 255, differences: true);
            var a = Decoder(m0.ToArray()); var b = Decoder(m1.ToArray());
            Assert.That(b.Transparents.Skip(1), Is.All.GreaterThanOrEqualTo(0));
            byte[] vu = null;
            for (int k = 0; k < 5; k++)
            {
                var img = b.Images[k]; int tr = b.Transparents[k];
                var comp = new byte[img.Length];
                for (int i = 0; i < img.Length; i++) comp[i] = tr >= 0 && img[i] == tr ? vu[i] : img[i];
                vu = comp;
                for (int i = 0; i < img.Length; i++)
                {
                    int p0 = a.Images[k][i] * 3, p1 = comp[i] * 3;
                    Assert.That((b.Palette[p1], b.Palette[p1 + 1], b.Palette[p1 + 2]), Is.EqualTo((a.Palette[p0], a.Palette[p0 + 1], a.Palette[p0 + 2])), $"image {k} pixel {i}");
                }
            }
            Assert.That(m1.Length, Is.LessThan(m0.Length), "plus petit");
        }

        [Test]
        public void Gif_SousBudget_ReduitCadencePuisTaille()
        {
            // 30 images de bruit 160×90 : trop lourd en entier, l'encodeur saute des images puis réduit la taille pour tenir le budget
            var h = new Hasard(7);
            var imgs = Enumerable.Range(0, 30).Select(k => Image(160, 90, (x, y) => ((int)(h.Rnd() * 256), (int)(h.Rnd() * 256), (int)(h.Rnd() * 256)))).ToList();
            var (gif, l, hh, n) = EncodeurGif.SousBudget(imgs, 160, 90, 5, false, 6, 4, 120_000);
            Assert.That(gif.Length, Is.LessThanOrEqualTo(120_000));
            Assert.That(n, Is.LessThan(30));
            var g = Decoder(gif);
            Assert.That((g.L, g.H), Is.EqualTo((l, hh)));
            Assert.That(l * 9, Is.EqualTo(hh * 16), "16:9 gardé");
            // un clip léger reste entier
            var uni = Enumerable.Range(0, 10).Select(k => Image(64, 36, (x, y) => (10, 20, 30 + k))).ToList();
            var r = EncodeurGif.SousBudget(uni, 64, 36, 5, false, 0, 4, 5_000_000);
            Assert.That((r.n, r.l, r.h), Is.EqualTo((10, 64, 36)));
        }

        [Test]
        public void Filigrane_DessineEnBasADroite_SansDeborder()
        {
            int l = 640, h = 360;
            var img = Image(l, h, (x, y) => (40, 120, 60));
            var avant = (byte[])img.Clone();
            Filigrane.Dessiner(img, l, h, basEnHaut: false);
            int changes = 0, minX = l, minY = h;
            for (int y = 0; y < h; y++) for (int x = 0; x < l; x++)
                {
                    int o = (y * l + x) * 4;
                    if (img[o] != avant[o] || img[o + 1] != avant[o + 1]) { changes++; minX = Math.Min(minX, x); minY = Math.Min(minY, y); }
                    Assert.That(img[o + 3], Is.EqualTo(255), "alpha intact");
                }
            Assert.That(changes, Is.GreaterThan(200));
            Assert.That(minX, Is.GreaterThan(l / 3), "à droite");
            Assert.That(minY, Is.GreaterThan(h * 3 / 4), "en bas");
            foreach (char c in Filigrane.TEXTE) Assert.That(Filigrane.Connu(c), Is.True, c.ToString());
            // trop petite : rien n'est dessiné, aucune exception
            var mini = Image(10, 10, (x, y) => (0, 0, 0));
            Filigrane.Dessiner(mini, 10, 10, false);
            Assert.That(mini.Where((v, i) => i % 4 != 3).All(v => v == 0), Is.True);
        }

        [Test]
        public void NomsDeFichiers_LisiblesUniquesEtSansCaracteresInterdits()
        {
            var t = new DateTime(2027, 3, 9, 14, 5, 7);
            Assert.That(NomsFichiers.Propre("Les Éclairs d’Orléans / Œuvre"), Is.EqualTo("les-eclairs-d-orleans-oe"));
            Assert.That(NomsFichiers.Nom("carte", "Nébuleuse FC", 3, t, "png", "1080x1350"), Is.EqualTo("kickdrive-carte-nebuleuse-fc-s3-20270309-140507-1080x1350.png"));
            Assert.That(NomsFichiers.Nom("capture", null, 0, t, "png"), Is.EqualTo("kickdrive-capture-20270309-140507.png"));
            Assert.That(NomsFichiers.Nom("clip", "***", 2, t, "gif"), Is.EqualTo("kickdrive-clip-s2-20270309-140507.gif"));
            var nom = NomsFichiers.Nom("clip", new string('x', 80), 1, t, "gif");
            Assert.That(nom.Length, Is.LessThan(70));
            foreach (char c in Path.GetInvalidFileNameChars().Concat(new[] { '<', '>', ':', '"', '|', '?', '*', ' ' })) Assert.That(nom.Contains(c), Is.False);
            var pris = new HashSet<string> { Path.Combine("d", "a.png"), Path.Combine("d", "a-2.png") };
            Assert.That(NomsFichiers.Unique("d", "a.png", pris.Contains), Is.EqualTo(Path.Combine("d", "a-3.png")));
            Assert.That(NomsFichiers.Unique("d", "b.png", pris.Contains), Is.EqualTo(Path.Combine("d", "b.png")));
        }

        [Test]
        public void Disposition_DansLeCadre_SansRecouvrement()
        {
            foreach (FormatCarte f in Enum.GetValues(typeof(FormatCarte)))
            {
                var (l, h) = CarteSaison.Taille(f);
                var blocs = CarteSaison.Disposition(f);
                Assert.That(blocs.Select(b => b.Cle), Is.EquivalentTo(new[] { "tete", "note", "joueur", "classement", "palmares", "stats", "pied" }), f.ToString());
                foreach (var b in blocs)
                {
                    Assert.That(b.X >= 48 && b.Y >= 48 && b.X + b.L <= l - 48 && b.Y + b.H <= h - 48, Is.True, $"{f} {b.Cle} dans la marge");
                    Assert.That(b.L >= 200 && b.H >= 44, Is.True, $"{f} {b.Cle} assez grand");
                }
                for (int i = 0; i < blocs.Count; i++) for (int j = i + 1; j < blocs.Count; j++)
                        Assert.That(blocs[i].Recouvre(blocs[j]), Is.False, $"{f} {blocs[i].Cle} / {blocs[j].Cle}");
            }
        }

        [Test]
        public void NoteManager_BorneeEtOrdonnee()
        {
            double top = CarteSaison.NoteManager(true, 20, 2, 1, 3, true, true), rate = CarteSaison.NoteManager(false, 2, 14, 12, 0, false, false);
            Assert.That(top, Is.EqualTo(10));
            Assert.That(rate, Is.EqualTo(2.5));
            Assert.That(CarteSaison.NoteManager(null, 0, 0, 0, 0, false, false), Is.EqualTo(5));
            Assert.That(CarteSaison.NoteManager(true, 8, 8, 5, 0, false, false), Is.GreaterThan(CarteSaison.NoteManager(false, 8, 8, 5, 0, false, false)));
            for (int v = 0; v < 15; v++) { double n = CarteSaison.NoteManager(v % 2 == 0, v, 14 - v, v % 12, v % 3, false, false); Assert.That(n * 2, Is.EqualTo(Math.Round(n * 2))); Assert.That(n, Is.InRange(1, 10)); }
            Assert.That(CarteSaison.Couper("Un nom de club vraiment très long", 12), Is.EqualTo("Un nom de c…"));
            Assert.That(CarteSaison.Couper("Court", 12), Is.EqualTo("Court"));
        }

        [Test]
        public void CarteDeSaison_SurTroisSaisonsSimulees()
        {
            var c = new Carriere.Carriere(77);
            c.NewWorld();
            var eq = TriJs.Trier(c.S.Teams.Valeurs().Where(t => t.Region == "EU").ToList(), (a, b) => b.Rep - a.Rep)[2];
            c.StartCareer(eq.Id, new OptionsCarriere { Man = "Test" });
            Assert.That(c.DerniereSaisonCarte(), Is.EqualTo(0));
            Assert.That(c.CarteDeSaison(1), Is.Null, "pas de carte avant la fin de la saison");
            int g = 0;
            while (c.S.Season < 4 && g++ < 30000) { if (c.UserMatch() != null) c.SimRest(); else c.Advance(); if (c.S.Chomage != null) break; }
            int fin = c.S.Season - 1;
            Assert.That(fin, Is.GreaterThanOrEqualTo(1));
            Assert.That(c.DerniereSaisonCarte(), Is.EqualTo(fin));
            for (int s = 1; s <= fin; s++)
            {
                var d = c.CarteDeSaison(s);
                Assert.That(d, Is.Not.Null, "saison " + s);
                Assert.That(d.Saison, Is.EqualTo(s));
                Assert.That(d.NomClub, Is.Not.Empty);
                Assert.That(d.Couleur0, Is.Not.Empty); Assert.That(d.Couleur1, Is.Not.Empty);
                Assert.That(d.V + d.D, Is.GreaterThan(0), "séries jouées");
                Assert.That(d.Note, Is.InRange(1, 10));
                Assert.That(d.Classement.Count, Is.InRange(1, CarteSaison.CLASSEMENT + 1));
                if (d.Rang > 0) Assert.That(d.Classement.Any(x => x.Nom == d.NomClub), Is.True, "le club est dans le classement de la carte");
                Assert.That(d.Joueur, Is.Not.Null, "joueur de la saison");
                Assert.That(new[] { "mvp", "top", "buteur" }, Does.Contain(d.JoueurRaison));
                if (d.Titres.Count == 0 && d.MeilleurResultat != null) Assert.That(d.MeilleurResultat.V, Is.GreaterThan(1));
                Assert.That(d.Note, Is.EqualTo(CarteSaison.NoteManager(d.ObjectifAtteint, d.V, d.D, d.Rang, d.Titres.Count, d.ChampionDuMonde, d.MeilleurManager)));
            }
            // la carte ne touche pas à la partie : la sauvegarde est la même avant et après
            string avant = Sauvegarde.Ecrire(c.S);
            c.CarteDeSaison(fin);
            Assert.That(Sauvegarde.Ecrire(c.S), Is.EqualTo(avant));
        }

        [Test]
        public void TextesDuPartage_DansLesDeuxLangues()
        {
            var fr = JsonNoeud.Lire(Langues("unity-fr.json")).Objet; var en = JsonNoeud.Lire(Langues("unity-en.json")).Objet;
            var cles = fr.Cles.Where(k => k.StartsWith("partage.", StringComparison.Ordinal)).ToList();
            Assert.That(cles.Count, Is.GreaterThan(20));
            foreach (var k in cles)
            {
                Assert.That(en.A(k), Is.True, k + " (en)");
                foreach (var t in new[] { ((JsonTexte)fr.Get(k)).V, ((JsonTexte)en.Get(k)).V }) Assert.That(t.Contains("(s)"), Is.False, k + " : pluriel en « (s) »");
            }
            Assert.That(en.Cles.Count(k => k.StartsWith("partage.", StringComparison.Ordinal)), Is.EqualTo(cles.Count));
            foreach (var r in new[] { "mvp", "top", "buteur" }) Assert.That(fr.A("partage.carte.joueur." + r), Is.True, r);
        }
    }
}
