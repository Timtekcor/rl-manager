using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

namespace Kickdrive.Ecrans
{
    /// <summary>Dessins vectoriels du jeu (Painter2D) : tout est dessiné par le jeu, jamais d'image ou de logo d'un tiers (docs/JURIDIQUE.md).</summary>
    public static class Dessin
    {
        /// <summary>Couleur d'un club : « hsl(287 62% 44%) » ou « #rrggbb ».</summary>
        public static Color Couleur(string c, Color defaut = default)
        {
            if (string.IsNullOrEmpty(c)) return defaut;
            if (c.StartsWith("#") && ColorUtility.TryParseHtmlString(c, out var h)) return h;
            if (c.StartsWith("hsl("))
            {
                var p = c.Substring(4).TrimEnd(')').Replace("%", "").Replace(",", " ").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (p.Length >= 3)
                {
                    float hh = float.Parse(p[0], CultureInfo.InvariantCulture) / 360f, s = float.Parse(p[1], CultureInfo.InvariantCulture) / 100f, l = float.Parse(p[2], CultureInfo.InvariantCulture) / 100f;
                    // HSL → HSV (Color.HSVToRGB)
                    float v = l + s * Mathf.Min(l, 1 - l), sv = v == 0 ? 0 : 2 * (1 - l / v);
                    return Color.HSVToRGB(((hh % 1) + 1) % 1, sv, v);
                }
            }
            return defaut;
        }

        public static Color A(Color c, float a) { c.a = a; return c; }
        public static readonly Color Club = new Color32(0xff, 0x8a, 0x1f, 0xff), Bleu = new Color32(0x2f, 0x80, 0xff, 0xff), Fond0 = new Color32(0x08, 0x0b, 0x11, 0xff);

        /// <summary>Rectangle en dégradé (couleurs aux 4 coins : haut-gauche, haut-droit, bas-droit, bas-gauche).</summary>
        public static void Degrade(MeshGenerationContext mgc, Rect r, Color hg, Color hd, Color bd, Color bg)
        {
            var m = mgc.Allocate(4, 6);
            m.SetNextVertex(new Vertex { position = new Vector3(r.xMin, r.yMin, Vertex.nearZ), tint = hg });
            m.SetNextVertex(new Vertex { position = new Vector3(r.xMax, r.yMin, Vertex.nearZ), tint = hd });
            m.SetNextVertex(new Vertex { position = new Vector3(r.xMax, r.yMax, Vertex.nearZ), tint = bd });
            m.SetNextVertex(new Vertex { position = new Vector3(r.xMin, r.yMax, Vertex.nearZ), tint = bg });
            m.SetNextIndex(0); m.SetNextIndex(1); m.SetNextIndex(2); m.SetNextIndex(0); m.SetNextIndex(2); m.SetNextIndex(3);
        }

        /// <summary>
        /// Halo elliptique (centre <paramref name="c"/>, rayons rx, ry) limité au rectangle <paramref name="zone"/> : grille de sommets dont
        /// l'opacité baisse avec la distance au centre. Rien n'est dessiné hors de la zone (panneaux sans overflow: hidden).
        /// </summary>
        public static void HaloDans(MeshGenerationContext mgc, Rect zone, Vector2 c, float rx, float ry, Color col, int nx = 20, int ny = 12)
        {
            var b = Rect.MinMaxRect(Mathf.Max(zone.xMin, c.x - rx), Mathf.Max(zone.yMin, c.y - ry), Mathf.Min(zone.xMax, c.x + rx), Mathf.Min(zone.yMax, c.y + ry));
            if (b.width < 1 || b.height < 1 || rx <= 0 || ry <= 0) return;
            var m = mgc.Allocate((nx + 1) * (ny + 1), nx * ny * 6);
            for (int j = 0; j <= ny; j++)
                for (int i = 0; i <= nx; i++)
                {
                    float x = b.xMin + b.width * i / nx, y = b.yMin + b.height * j / ny;
                    float d = Mathf.Sqrt(((x - c.x) / rx) * ((x - c.x) / rx) + ((y - c.y) / ry) * ((y - c.y) / ry));
                    float k = Mathf.Clamp01(1 - d); k *= k; // retombée douce
                    m.SetNextVertex(new Vertex { position = new Vector3(x, y, Vertex.nearZ), tint = A(col, col.a * k) });
                }
            for (int j = 0; j < ny; j++)
                for (int i = 0; i < nx; i++)
                {
                    ushort v = (ushort)(j * (nx + 1) + i), w = (ushort)(v + nx + 1);
                    m.SetNextIndex(v); m.SetNextIndex((ushort)(v + 1)); m.SetNextIndex((ushort)(w + 1));
                    m.SetNextIndex(v); m.SetNextIndex((ushort)(w + 1)); m.SetNextIndex(w);
                }
        }

        /// <summary>Triangle plein en dégradé (faisceau de lumière).</summary>
        public static void Triangle(MeshGenerationContext mgc, Vector2 a, Vector2 b, Vector2 c, Color ca, Color cb, Color cc)
        {
            var m = mgc.Allocate(3, 3);
            m.SetNextVertex(new Vertex { position = new Vector3(a.x, a.y, Vertex.nearZ), tint = ca });
            m.SetNextVertex(new Vertex { position = new Vector3(b.x, b.y, Vertex.nearZ), tint = cb });
            m.SetNextVertex(new Vertex { position = new Vector3(c.x, c.y, Vertex.nearZ), tint = cc });
            m.SetNextIndex(0); m.SetNextIndex(1); m.SetNextIndex(2);
        }
    }

    /// <summary>
    /// Fond animé des menus : l'arène la nuit vue depuis la régie. Dégradé de nuit, deux projecteurs qui balaient la salle,
    /// lueur à l'horizon et sol en grille lumineuse qui défile vers le joueur. Calme (pas de clignotement), coupé si les animations sont réduites.
    /// </summary>
    public sealed class FondArene : VisualElement
    {
        float t;
        public static bool Reduit;
        public Color Accent = Dessin.Club;

        public FondArene()
        {
            pickingMode = PickingMode.Ignore; AddToClassList("plein");
            generateVisualContent += Dessiner;
            schedule.Execute(() => { if (Reduit) return; t = Time.unscaledTime; MarkDirtyRepaint(); }).Every(33);
        }

        void Dessiner(MeshGenerationContext mgc)
        {
            var r = contentRect; if (r.width < 2 || r.height < 2) return;
            float w = r.width, h = r.height, hz = h * .58f;
            Dessin.Degrade(mgc, new Rect(0, 0, w, hz), new Color32(0x0d, 0x15, 0x26, 0xff), new Color32(0x10, 0x12, 0x22, 0xff), new Color32(0x0a, 0x0e, 0x18, 0xff), new Color32(0x0b, 0x11, 0x1e, 0xff));
            Dessin.Degrade(mgc, new Rect(0, hz, w, h - hz), new Color32(0x07, 0x0a, 0x10, 0xff), new Color32(0x07, 0x0a, 0x10, 0xff), new Color32(0x04, 0x05, 0x09, 0xff), new Color32(0x04, 0x05, 0x09, 0xff));
            // lueur de l'horizon
            var lueur = Dessin.A(Accent, .16f);
            Dessin.Degrade(mgc, new Rect(0, hz - h * .16f, w, h * .16f), Color.clear, Color.clear, lueur, Dessin.A(Dessin.Bleu, .16f));
            Dessin.Degrade(mgc, new Rect(0, hz, w, h * .10f), Dessin.A(Dessin.Bleu, .12f), lueur, Color.clear, Color.clear);
            // projecteurs
            float a1 = Mathf.Sin(t * .23f) * .22f, a2 = Mathf.Sin(t * .19f + 1.7f) * .22f;
            Faisceau(mgc, new Vector2(w * .12f, -10), a1 + .35f, h * 1.1f, Dessin.A(Dessin.Bleu, .10f));
            Faisceau(mgc, new Vector2(w * .88f, -10), a2 - .35f, h * 1.1f, Dessin.A(Accent, .08f));
            // sol : grille en perspective
            var p = mgc.painter2D; var c = Dessin.A(Accent, .5f);
            Vector2 fuite = new Vector2(w * .5f, hz - h * .05f);
            p.lineWidth = 1.2f;
            for (int i = -14; i <= 14; i++)
            {
                float x = w * .5f + i * w * .11f;
                p.strokeColor = Dessin.A(c, .06f + .06f * (1 - Mathf.Abs(i) / 14f));
                p.BeginPath(); p.MoveTo(Vector2.Lerp(fuite, new Vector2(x, h), (hz - fuite.y) / (h - fuite.y))); p.LineTo(new Vector2(x, h)); p.Stroke();
            }
            float dec = (t * .35f) % 1f;
            for (int k = 0; k < 14; k++)
            {
                float z = (k + 1 - dec) / 14f; float y = hz + (h - hz) * z * z;
                p.strokeColor = Dessin.A(c, .03f + .12f * z * z);
                p.BeginPath(); p.MoveTo(new Vector2(0, y)); p.LineTo(new Vector2(w, y)); p.Stroke();
            }
            // ligne d'horizon nette
            p.strokeColor = Dessin.A(Accent, .45f); p.lineWidth = 2;
            p.BeginPath(); p.MoveTo(new Vector2(0, hz)); p.LineTo(new Vector2(w, hz)); p.Stroke();
        }

        static void Faisceau(MeshGenerationContext mgc, Vector2 o, float angle, float L, Color c)
        {
            var d = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)); var n = new Vector2(d.y, -d.x) * L * .16f;
            Dessin.Triangle(mgc, o, o + d * L + n, o + d * L - n, c, Color.clear, Color.clear);
        }
    }

    /// <summary>Écusson d'un club (js/commun/ecussons.js, forme par défaut) : bouclier aux deux couleurs du club et son sigle.</summary>
    public sealed class Ecusson : VisualElement
    {
        Color c0, c1;
        public Ecusson(string col0, string col1, string sigle, float taille)
        {
            c0 = Dessin.Couleur(col0, Dessin.Club); c1 = Dessin.Couleur(col1, Dessin.Bleu);
            style.width = taille; style.height = taille; style.flexShrink = 0;
            generateVisualContent += Dessiner;
            var l = new Label(sigle ?? "");
            l.style.position = Position.Absolute; l.style.left = 0; l.style.right = 0; l.style.top = taille * .2f; l.style.bottom = taille * .22f;
            l.style.unityTextAlign = TextAnchor.MiddleCenter; l.AddToClassList("ecu"); l.style.color = Color.white;
            l.style.fontSize = Mathf.Max(8, taille * ((sigle ?? "").Length > 3 ? .22f : .27f)); l.style.paddingLeft = 0; l.style.paddingRight = 0;
            l.pickingMode = PickingMode.Ignore;
            // #369 : sous 24 px, le sigle (police de 8 px au moins) ne tient pas dans le bouclier ; le navigateur l'y écrit illisible, ici on ne garde que les couleurs
            if (taille < 24) l.style.display = DisplayStyle.None;
            Add(l);
        }

        void Dessiner(MeshGenerationContext mgc)
        {
            float s = contentRect.width / 40f; var p = mgc.painter2D;
            Vector2 P(float x, float y) => new Vector2(x * s, y * s);
            p.fillColor = c0;
            p.BeginPath(); p.MoveTo(P(20, 2)); p.LineTo(P(36, 8)); p.LineTo(P(36, 20)); p.BezierCurveTo(P(36, 30), P(28, 36), P(20, 39));
            p.BezierCurveTo(P(12, 36), P(4, 30), P(4, 20)); p.LineTo(P(4, 8)); p.ClosePath(); p.Fill();
            p.fillColor = c1;
            p.BeginPath(); p.MoveTo(P(20, 2)); p.LineTo(P(36, 8)); p.LineTo(P(36, 20)); p.BezierCurveTo(P(36, 30), P(28, 36), P(20, 39)); p.ClosePath(); p.Fill();
            // joints arrondis : en onglet (par défaut), les pointes du haut et du bas du bouclier faisaient de longs traits blancs
            p.strokeColor = new Color(1, 1, 1, .25f); p.lineWidth = Mathf.Max(1, s * 1.2f); p.lineJoin = LineJoin.Round;
            p.BeginPath(); p.MoveTo(P(20, 2)); p.LineTo(P(36, 8)); p.LineTo(P(36, 20)); p.BezierCurveTo(P(36, 30), P(28, 36), P(20, 39));
            p.BezierCurveTo(P(12, 36), P(4, 30), P(4, 20)); p.LineTo(P(4, 8)); p.ClosePath(); p.Stroke();
        }
    }

    /// <summary>
    /// Illustrations des tuiles de l'accueil, dessinées par le jeu (aucune image tierce). Refonte « AAA » :
    /// la Carrière est une vraie image (stade la nuit vu du bord du terrain : projecteurs, tribunes, bandeau LED, pelouse en perspective,
    /// ballon sous la lumière) ; les autres tuiles partagent un même gabarit (surface sombre, halo de leur couleur dans le coin,
    /// grand pictogramme au trait en filigrane qui déborde du bord, voile bas pour le texte). Plus de rayures ni de cliparts.
    /// </summary>
    public sealed class ArtTuile : VisualElement
    {
        public enum Sujet { Carriere, Multi, Charger, Profil, Reglages, Defis, Editeur }
        readonly Sujet sujet; readonly Color acc; float t;

        /// <summary>Pictogramme au trait (grille 24 × 24, clés de <see cref="Icone.ICON"/>) de chaque tuile.</summary>
        public static string Picto(Sujet s) => s switch
        {
            Sujet.Carriere => "comp", Sujet.Multi => "versus", Sujet.Charger => "opt", Sujet.Profil => "profil",
            Sujet.Reglages => "reglages", Sujet.Defis => "defi", _ => "crayon",
        };

        /// <param name="accent">couleur de la tuile (halo, filigrane, liseré).</param>
        public ArtTuile(Sujet s, Color accent)
        {
            sujet = s; acc = accent; pickingMode = PickingMode.Ignore; AddToClassList("tu-art");
            generateVisualContent += Dessiner;
            // seule l'image de la Carrière vit (lumières qui balaient, bandeau LED, ballon) ; 30 images/s, coupé si animations réduites
            if (s == Sujet.Carriere) schedule.Execute(() => { if (FondArene.Reduit) return; t = Time.unscaledTime; MarkDirtyRepaint(); }).Every(33);
        }

        void Dessiner(MeshGenerationContext mgc)
        {
            var r = contentRect; float w = r.width, h = r.height; if (w < 2 || h < 2) return;
            if (sujet == Sujet.Carriere) { Stade(mgc, w, h); return; }
            var fond = new Color32(0x0c, 0x11, 0x1b, 0xff);
            Dessin.Degrade(mgc, new Rect(0, 0, w, h), Color.Lerp(fond, acc, .08f), Color.Lerp(fond, acc, .16f), new Color32(0x08, 0x0a, 0x10, 0xff), new Color32(0x08, 0x0a, 0x10, 0xff));
            Halo(mgc, new Vector2(w * .92f, h * .05f), w * .75f, h * .85f, Dessin.A(acc, .26f));
            // grand pictogramme en filigrane, coupé par le bord droit (profondeur sans illustration chargée)
            var cle = Picto(sujet);
            if (Icone.ICON.TryGetValue(cle, out var svg))
            {
                float taille = Mathf.Min(h * 1.05f, w * .9f), k = taille / 24f;
                var e = Svg.Etat.Defaut(k); e.Fond = null; e.Trait = Dessin.A(acc, .16f); e.Largeur = 1.3f; e.Rond = true;
                e.Dep = new Vector2(w - taille * .72f, h * .02f - taille * .06f);
                Svg.Dessiner(mgc.painter2D, svg, e);
            }
            // liseré lumineux en haut à gauche (la « lumière » vient de la régie)
            Dessin.Degrade(mgc, new Rect(0, 0, w * .5f, 2), Dessin.A(acc, .9f), Dessin.A(acc, 0), Dessin.A(acc, 0), Dessin.A(acc, .9f));
            // voile bas : le titre et la description restent lisibles sur le filigrane
            Dessin.Degrade(mgc, new Rect(0, h * .45f, w, h * .55f), Color.clear, Color.clear, new Color(.03f, .04f, .07f, .92f), new Color(.03f, .04f, .07f, .92f));
        }

        /* ---------- image de la Carrière : le stade la nuit ---------- */
        void Stade(MeshGenerationContext mgc, float w, float h)
        {
            var p = mgc.painter2D;
            float hz = h * .46f, vx = w * .64f;
            // ciel de nuit, plus chaud du côté des projecteurs
            Dessin.Degrade(mgc, new Rect(0, 0, w, hz), new Color32(0x08, 0x0c, 0x16, 0xff), Color.Lerp(new Color32(0x10, 0x10, 0x1a, 0xff), acc, .22f), new Color32(0x0c, 0x0e, 0x18, 0xff), new Color32(0x07, 0x0a, 0x12, 0xff));
            Halo(mgc, new Vector2(vx, hz * .55f), w * .62f, h * .62f, Dessin.A(acc, .30f));
            Halo(mgc, new Vector2(w * .08f, 0), w * .45f, h * .55f, Dessin.A(Dessin.Bleu, .16f));
            // tribunes : bande sombre au-dessus de l'horizon, public en points de lumière (flashs qui scintillent)
            float tb = hz - h * .20f;
            Dessin.Degrade(mgc, new Rect(0, tb, w, hz - tb), new Color(.02f, .03f, .05f, .0f), new Color(.02f, .03f, .05f, .0f), new Color(.02f, .03f, .05f, .95f), new Color(.02f, .03f, .05f, .95f));
            uint g = 2166136261;
            for (int i = 0; i < 170; i++)
            {
                g ^= (uint)i; g *= 16777619; float a = (g & 0xffff) / 65535f; g *= 16777619; float b = (g & 0xffff) / 65535f; g *= 16777619; float c = (g & 0xff) / 255f;
                float x = a * w, y = tb + (hz - tb) * (.15f + .8f * b);
                float lum = .10f + .22f * c + (c > .93f ? .5f * Mathf.Max(0, Mathf.Sin(t * 3 + i)) : 0);
                var col = c > .6f ? Dessin.A(acc, lum) : new Color(.75f, .82f, 1f, lum * .8f);
                Dessin.Degrade(mgc, new Rect(x, y, 2, 2), col, col, col, col);
            }
            // rampes de projecteurs : deux grappes de points blancs avec leur halo (on lit « stade » au premier coup d'œil)
            foreach (var (rx, ry) in new[] { (vx - w * .24f, h * .07f), (vx + w * .22f, h * .04f) })
            {
                Halo(mgc, new Vector2(rx + 14, ry + 6), w * .07f, h * .07f, new Color(1, .96f, .88f, .35f));
                for (int i = 0; i < 5; i++) for (int k = 0; k < 2; k++)
                    { var lc = new Color(1, .97f, .9f, .95f); Dessin.Degrade(mgc, new Rect(rx + i * 7, ry + k * 7, 4, 4), lc, lc, lc, lc); }
            }
            // faisceaux des projecteurs (lents, calmes)
            float s1 = Mathf.Sin(t * .31f) * .06f, s2 = Mathf.Sin(t * .27f + 2) * .06f;
            Dessin.Triangle(mgc, new Vector2(vx - w * .24f + 14, h * .07f + 4), new Vector2(vx - w * (.10f + s1), h * .95f), new Vector2(vx + w * (.04f - s1), h * .95f), new Color(1, 1, 1, .07f), Color.clear, Color.clear);
            Dessin.Triangle(mgc, new Vector2(vx + w * .22f + 14, h * .04f + 4), new Vector2(vx - w * (.02f + s2), h * .95f), new Vector2(vx + w * (.12f - s2), h * .95f), Dessin.A(acc, .08f), Color.clear, Color.clear);
            // pelouse en perspective : X ∈ [-1, 1] (largeur), Z ∈ [1, 4] (profondeur) ; point de fuite (vx, hz)
            // f = 0 au fond (sous le bandeau LED), 1 au premier plan : la pelouse part du pied des tribunes
            Vector2 Pr(float X, float Z) { float f = (1f / Z - .25f) / .75f; return new Vector2(vx + X * w * (.30f + .55f * f), hz + h * .80f * f); }
            var gaz1 = new Color32(0x12, 0x34, 0x2e, 0xff); var gaz0 = new Color32(0x07, 0x14, 0x13, 0xff);
            // bandes de tonte (alternées) sur toute la profondeur
            for (int k = 0; k < 8; k++)
            {
                float z0 = 4 - k * 3f / 8f, z1 = 4 - (k + 1) * 3f / 8f;
                var ca = k % 2 == 0 ? (Color)gaz1 : Color.Lerp(gaz1, gaz0, .45f);
                Quad(mgc, Pr(-1.6f, z0), Pr(1.6f, z0), Pr(1.6f, z1), Pr(-1.6f, z1), Color.Lerp(ca, gaz0, .55f), ca);
            }
            // flaque de lumière des projecteurs sur la pelouse
            var bal = Pr(.06f, 2.45f);
            Halo(mgc, bal + new Vector2(0, h * .03f), w * .30f, h * .12f, new Color(.85f, .95f, 1f, .16f));
            // lignes : touches, ligne médiane, rond central
            p.strokeColor = new Color(1, 1, 1, .42f); p.lineWidth = Mathf.Max(1.5f, h * .006f); p.lineCap = LineCap.Round;
            p.BeginPath(); p.MoveTo(Pr(-1, 4)); p.LineTo(Pr(-1, 1)); p.Stroke();
            p.BeginPath(); p.MoveTo(Pr(1, 4)); p.LineTo(Pr(1, 1)); p.Stroke();
            p.BeginPath(); p.MoveTo(Pr(-1, 4)); p.LineTo(Pr(1, 4)); p.Stroke();
            p.BeginPath(); p.MoveTo(Pr(-1, 2.5f)); p.LineTo(Pr(1, 2.5f)); p.Stroke();
            p.BeginPath();
            for (int k = 0; k <= 48; k++) { float a = k / 48f * Mathf.PI * 2; var v = Pr(Mathf.Cos(a) * .30f, 2.5f + Mathf.Sin(a) * .55f); if (k == 0) p.MoveTo(v); else p.LineTo(v); }
            p.Stroke();
            // bandeau LED au pied des tribunes : couleur du club, segments qui défilent
            float lh = Mathf.Max(4, h * .022f);
            Dessin.Degrade(mgc, new Rect(0, hz - lh, w, lh), Dessin.A(acc, .35f), Dessin.A(acc, .55f), Dessin.A(acc, .55f), Dessin.A(acc, .35f));
            float pas = w / 14f, dec = (t * 40f) % pas;
            for (float x = -pas + dec; x < w; x += pas) Dessin.Degrade(mgc, new Rect(x, hz - lh, pas * .45f, lh), new Color(1, 1, 1, .0f), new Color(1, 1, 1, .35f), new Color(1, 1, 1, .35f), new Color(1, 1, 1, .0f));
            // ballon : ombre, halo, sphère éclairée par le haut
            float rb = Mathf.Max(6, h * .045f), bob = Mathf.Sin(t * 2.1f) * h * .006f;
            var cb = bal + new Vector2(0, -rb * 1.6f + bob);
            Halo(mgc, bal, rb * 1.8f, rb * .5f, new Color(0, 0, 0, .55f));
            Halo(mgc, cb, rb * 3.2f, rb * 3.2f, new Color(1, 1, 1, .14f));
            p.fillColor = new Color32(0xd8, 0xe2, 0xf2, 0xff); p.BeginPath(); p.Arc(cb, rb, 0, 360); p.Fill();
            p.fillColor = new Color(.45f, .52f, .66f, .55f); p.BeginPath(); p.Arc(cb, rb, 20, 160); p.ClosePath(); p.Fill();
            p.fillColor = new Color(1, 1, 1, .85f); p.BeginPath(); p.Arc(cb + new Vector2(-rb * .35f, -rb * .4f), rb * .28f, 0, 360); p.Fill();
            // voiles : à gauche et en bas, pour le titre ; vignette légère en haut
            Dessin.Degrade(mgc, new Rect(0, 0, w * .62f, h), new Color(.03f, .04f, .07f, .78f), Color.clear, Color.clear, new Color(.03f, .04f, .07f, .78f));
            Dessin.Degrade(mgc, new Rect(0, h * .5f, w, h * .5f), Color.clear, Color.clear, new Color(.03f, .04f, .07f, .94f), new Color(.03f, .04f, .07f, .94f));
            Dessin.Degrade(mgc, new Rect(0, 0, w, h * .12f), new Color(0, 0, 0, .35f), new Color(0, 0, 0, .35f), Color.clear, Color.clear);
            Dessin.Degrade(mgc, new Rect(0, 0, w * .5f, 2), Dessin.A(acc, 1), Dessin.A(acc, 0), Dessin.A(acc, 0), Dessin.A(acc, 1));
        }

        /// <summary>Halo elliptique : centre coloré, bord transparent (éventail de triangles).</summary>
        public static void Halo(MeshGenerationContext mgc, Vector2 c, float rx, float ry, Color col)
        {
            const int N = 40;
            var m = mgc.Allocate(N + 1, N * 3);
            m.SetNextVertex(new Vertex { position = new Vector3(c.x, c.y, Vertex.nearZ), tint = col });
            var bord = Dessin.A(col, 0);
            for (int i = 0; i < N; i++)
            {
                float a = i * Mathf.PI * 2 / N;
                m.SetNextVertex(new Vertex { position = new Vector3(c.x + Mathf.Cos(a) * rx, c.y + Mathf.Sin(a) * ry, Vertex.nearZ), tint = bord });
            }
            for (int i = 0; i < N; i++) { m.SetNextIndex(0); m.SetNextIndex((ushort)(1 + i)); m.SetNextIndex((ushort)(1 + (i + 1) % N)); }
        }

        /// <summary>Quadrilatère quelconque (a, b en haut ; c, d en bas), dégradé vertical.</summary>
        static void Quad(MeshGenerationContext mgc, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color haut, Color bas)
        {
            var m = mgc.Allocate(4, 6);
            m.SetNextVertex(new Vertex { position = new Vector3(a.x, a.y, Vertex.nearZ), tint = haut });
            m.SetNextVertex(new Vertex { position = new Vector3(b.x, b.y, Vertex.nearZ), tint = haut });
            m.SetNextVertex(new Vertex { position = new Vector3(c.x, c.y, Vertex.nearZ), tint = bas });
            m.SetNextVertex(new Vertex { position = new Vector3(d.x, d.y, Vertex.nearZ), tint = bas });
            m.SetNextIndex(0); m.SetNextIndex(1); m.SetNextIndex(2); m.SetNextIndex(0); m.SetNextIndex(2); m.SetNextIndex(3);
        }
    }

    /// <summary>Étoiles de réputation (n pleines sur total), dessinées : la police n'a pas toujours le glyphe.</summary>
    public sealed class Etoiles : VisualElement
    {
        readonly int n, total; readonly float taille;
        public Etoiles(int n, int total, float taille)
        {
            this.n = n; this.total = total; this.taille = taille;
            style.width = total * (taille + 2); style.height = taille; style.flexShrink = 0;
            generateVisualContent += mgc =>
            {
                var p = mgc.painter2D;
                for (int i = 0; i < total; i++)
                {
                    var c = new Vector2(i * (taille + 2) + taille / 2, taille / 2);
                    p.fillColor = i < n ? new Color32(0xff, 0xc5, 0x3d, 0xff) : new Color(1, 1, 1, .18f);
                    p.BeginPath();
                    for (int k = 0; k < 10; k++) { float a = -Mathf.PI / 2 + k * Mathf.PI / 5, rr = k % 2 == 0 ? taille / 2 : taille * .21f; var v = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rr; if (k == 0) p.MoveTo(v); else p.LineTo(v); }
                    p.ClosePath(); p.Fill();
                }
            };
        }
    }

    /// <summary>Confettis aux couleurs du club, une seule fois (signature du contrat).</summary>
    public sealed class Confettis : VisualElement
    {
        struct Piece { public Vector2 p, v; public float r, vr, t; public Color c; }
        readonly List<Piece> pieces = new List<Piece>(); float debut = -1;

        public Confettis(Color a, Color b)
        {
            pickingMode = PickingMode.Ignore; AddToClassList("plein");
            var cols = new Color[] { a, b, Color.white, new Color32(0xff, 0xc5, 0x3d, 0xff) };
            var rnd = new System.Random(7);
            for (int i = 0; i < 90; i++)
                pieces.Add(new Piece { p = new Vector2((float)rnd.NextDouble(), -(float)rnd.NextDouble() * .3f), v = new Vector2(((float)rnd.NextDouble() - .5f) * .25f, .35f + (float)rnd.NextDouble() * .4f), r = (float)rnd.NextDouble() * 6, vr = ((float)rnd.NextDouble() - .5f) * 10, c = cols[i % 4], t = (float)rnd.NextDouble() * .4f });
            generateVisualContent += Dessiner;
            schedule.Execute(() => { if (debut < 0) debut = Time.unscaledTime; MarkDirtyRepaint(); }).Every(16).Until(() => debut >= 0 && Time.unscaledTime - debut > 4.5f);
        }

        void Dessiner(MeshGenerationContext mgc)
        {
            if (debut < 0 || FondArene.Reduit) return;
            float e = Time.unscaledTime - debut, w = contentRect.width, h = contentRect.height; var p = mgc.painter2D;
            foreach (var q in pieces)
            {
                float tt = e - q.t; if (tt < 0) continue;
                var pos = new Vector2((q.p.x + q.v.x * tt) * w, (q.p.y + q.v.y * tt + .18f * tt * tt) * h); if (pos.y > h + 20) continue;
                float a = q.r + q.vr * tt, l = 7, l2 = 3.5f * Mathf.Abs(Mathf.Cos(a * 1.7f)) + .5f;
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); var n = new Vector2(-d.y, d.x);
                p.fillColor = Dessin.A(q.c, Mathf.Clamp01(4.5f - e));
                p.BeginPath(); p.MoveTo(pos + d * l + n * l2); p.LineTo(pos - d * l + n * l2); p.LineTo(pos - d * l - n * l2); p.LineTo(pos + d * l - n * l2); p.ClosePath(); p.Fill();
            }
        }
    }
}
