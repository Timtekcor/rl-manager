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

    /// <summary>Illustrations des tuiles de l'accueil, dessinées pour le jeu.</summary>
    public sealed class ArtTuile : VisualElement
    {
        public enum Sujet { Carriere, Multi, Charger, Profil, Reglages, Defis, Editeur }
        readonly Sujet sujet; readonly Color c1, c2; float t;

        public ArtTuile(Sujet s, Color haut, Color bas)
        {
            sujet = s; c1 = haut; c2 = bas; pickingMode = PickingMode.Ignore; AddToClassList("tu-art");
            generateVisualContent += Dessiner;
            if (s == Sujet.Carriere) schedule.Execute(() => { if (FondArene.Reduit) return; t = Time.unscaledTime; MarkDirtyRepaint(); }).Every(33);
        }

        void Dessiner(MeshGenerationContext mgc)
        {
            var r = contentRect; float w = r.width, h = r.height; if (w < 2) return;
            Dessin.Degrade(mgc, new Rect(0, 0, w, h), c1, Dessin.A(c1, .7f), c2, c2);
            var p = mgc.painter2D;
            // rayures diagonales
            p.strokeColor = new Color(1, 1, 1, .06f); p.lineWidth = 2;
            for (float x = -h; x < w + h; x += 26) { p.BeginPath(); p.MoveTo(new Vector2(x, 0)); p.LineTo(new Vector2(x - h * .45f, h)); p.Stroke(); }
            // les dessins sont pensés en 320 × 180 (comme les SVG du navigateur), placés à droite au-dessus du titre de la tuile
            float zh = Mathf.Max(40, h - 84), s = Mathf.Min(w / 320f, zh / 180f) * .95f;
            Vector2 o = new Vector2(w - 320 * s, (zh - 180 * s) / 2 + 4);
            Vector2 V(float x, float y) => o + new Vector2(x, y) * s;
            switch (sujet)
            {
                case Sujet.Carriere:
                    {
                        Coupe(p, V(214, 22), s);
                        float bob = Mathf.Sin(t * 2.4f) * 1.5f * s;
                        Voiture(p, V(40, 92) + new Vector2(0, bob), s, new Color32(0x1a, 0x24, 0x3a, 0xff), Dessin.Club, -.1f, false);
                        p.strokeColor = new Color32(0xff, 0xd2, 0x7a, 0xcc); p.lineWidth = 4 * s; p.lineCap = LineCap.Round;
                        for (int i = 0; i < 3; i++)
                        {
                            float dx = (t * 60 + i * 23) % 40;
                            p.BeginPath(); p.MoveTo(V(14 - dx, 128 + i * 12)); p.LineTo(V(34 - dx, 128 + i * 12)); p.Stroke();
                        }
                        break;
                    }
                case Sujet.Multi:
                    Voiture(p, V(84, 64), s * .7f, new Color32(0x1c, 0x2a, 0x4a, 0xff), new Color32(0x6a, 0xa8, 0xff, 0xff), 0, false);
                    Voiture(p, V(322, 72), s * .7f, new Color32(0x3a, 0x1f, 0x4d, 0xff), new Color32(0xd5, 0x8c, 0xff, 0xff), 0, true);
                    Eclair(p, V(236, 22), s);
                    break;
                case Sujet.Charger: Disquette(p, V(176, 30), s); break;
                case Sujet.Profil: Blason(p, V(170, 22), s * 3.1f / 3.2f); break;
                case Sujet.Reglages:
                    p.strokeColor = new Color(1, 1, 1, .33f); p.lineWidth = 6 * s; p.lineCap = LineCap.Round;
                    foreach (var (y, l) in new[] { (40f, 44f), (70f, 30f), (100f, 56f) }) { p.BeginPath(); p.MoveTo(V(120, y)); p.LineTo(V(120 + l, y)); p.Stroke(); }
                    Engrenage(p, V(236, 82), s);
                    break;
                case Sujet.Defis: Medaille(p, V(232, 18), s); break; // 72 de large et le trait : finit avant le bord droit (320)
                case Sujet.Editeur:
                    {
                        // un écusson à moitié colorié et le crayon qui le dessine
                        Blason(p, V(150, 22), s * 2.6f / 3.2f);
                        p.strokeColor = new Color32(0xff, 0xc5, 0x3d, 0xff); p.lineWidth = 10 * s; p.lineCap = LineCap.Round;
                        p.BeginPath(); p.MoveTo(V(300, 24)); p.LineTo(V(232, 104)); p.Stroke();
                        p.strokeColor = new Color32(0xf4, 0xf4, 0xf4, 0xff); p.lineWidth = 4 * s;
                        p.BeginPath(); p.MoveTo(V(232, 104)); p.LineTo(V(224, 114)); p.Stroke();
                        break;
                    }
            }
        }
        static void Voiture(Painter2D p, Vector2 o, float s, Color corps, Color trait, float rot, bool miroir)
        {
            Vector2 P(float x, float y) { var v = new Vector2(miroir ? -x : x, y) * s; float c = Mathf.Cos(rot), si = Mathf.Sin(rot); return o + new Vector2(v.x * c - v.y * si, v.x * si + v.y * c); }
            p.fillColor = corps; p.strokeColor = trait; p.lineWidth = 2.5f * s; p.lineJoin = LineJoin.Round;
            p.BeginPath(); p.MoveTo(P(6, 46)); p.LineTo(P(18, 22)); p.BezierCurveTo(P(22, 14), P(28, 10), P(38, 9)); p.LineTo(P(96, 5));
            p.BezierCurveTo(P(108, 5), P(118, 9), P(126, 17)); p.LineTo(P(142, 31)); p.BezierCurveTo(P(150, 32), P(156, 37), P(156, 45)); p.LineTo(P(156, 55)); p.LineTo(P(6, 55)); p.ClosePath();
            p.Fill(); p.Stroke();
            p.fillColor = new Color(.62f, .79f, 1f, .5f);
            p.BeginPath(); p.MoveTo(P(44, 14)); p.LineTo(P(94, 11)); p.BezierCurveTo(P(102, 11), P(109, 14), P(114, 20)); p.LineTo(P(122, 29)); p.LineTo(P(34, 29)); p.ClosePath(); p.Fill();
            p.fillColor = new Color32(0xff, 0xd2, 0x7a, 0xff);
            p.BeginPath(); p.MoveTo(P(128, 40)); p.LineTo(P(148, 40)); p.LineTo(P(148, 46)); p.LineTo(P(128, 46)); p.ClosePath(); p.Fill();
            foreach (var x in new[] { 38f, 124f })
            {
                p.fillColor = new Color32(0x0a, 0x0d, 0x14, 0xff);
                p.BeginPath(); p.Arc(P(x, 58), 15 * s, 0, 360); p.Fill(); p.Stroke();
                p.fillColor = Dessin.A(trait, .5f);
                p.BeginPath(); p.Arc(P(x, 58), 5 * s, 0, 360); p.Fill();
            }
        }

        /// <summary>P22 : médaille des défis (ruban, disque, étoile).</summary>
        static void Medaille(Painter2D p, Vector2 o, float s)
        {
            Vector2 P(float x, float y) => o + new Vector2(x, y) * s;
            p.fillColor = new Color32(0x2f, 0x80, 0xff, 0xff);
            p.BeginPath(); p.MoveTo(P(8, 0)); p.LineTo(P(28, 0)); p.LineTo(P(44, 40)); p.LineTo(P(30, 46)); p.ClosePath(); p.Fill();
            p.fillColor = new Color32(0xff, 0x8a, 0x1f, 0xff);
            p.BeginPath(); p.MoveTo(P(72, 0)); p.LineTo(P(52, 0)); p.LineTo(P(36, 40)); p.LineTo(P(50, 46)); p.ClosePath(); p.Fill();
            p.fillColor = new Color32(0xff, 0xc5, 0x3d, 0xff); p.strokeColor = new Color32(0xff, 0xe0, 0x8a, 0xff); p.lineWidth = 4 * s;
            p.BeginPath(); p.Arc(P(40, 76), 32 * s, Angle.Degrees(0), Angle.Degrees(360)); p.Fill(); p.Stroke();
            Etoile(p, P(40, 76), 16 * s, new Color32(0xff, 0xf4, 0xd6, 0xff));
        }

        static void Coupe(Painter2D p, Vector2 o, float s)
        {
            Vector2 P(float x, float y) => o + new Vector2(x, y) * s;
            p.fillColor = new Color32(0xff, 0xb3, 0x47, 0xff);
            p.BeginPath(); p.MoveTo(P(10, 0)); p.LineTo(P(70, 0)); p.LineTo(P(70, 10)); p.BezierCurveTo(P(70, 36), P(56, 52), P(40, 56)); p.BezierCurveTo(P(24, 52), P(10, 36), P(10, 10)); p.ClosePath(); p.Fill();
            p.strokeColor = new Color32(0xff, 0xc7, 0x6b, 0xff); p.lineWidth = 5 * s; p.lineCap = LineCap.Round;
            p.BeginPath(); p.MoveTo(P(10, 8)); p.LineTo(P(0, 8)); p.BezierCurveTo(P(0, 24), P(8, 32), P(16, 34)); p.Stroke();
            p.BeginPath(); p.MoveTo(P(70, 8)); p.LineTo(P(80, 8)); p.BezierCurveTo(P(80, 24), P(72, 32), P(64, 34)); p.Stroke();
            p.fillColor = new Color32(0xff, 0x9a, 0x3c, 0xff);
            p.BeginPath(); p.MoveTo(P(34, 56)); p.LineTo(P(46, 56)); p.LineTo(P(46, 70)); p.LineTo(P(34, 70)); p.ClosePath(); p.Fill();
            p.BeginPath(); p.MoveTo(P(20, 70)); p.LineTo(P(60, 70)); p.LineTo(P(60, 80)); p.LineTo(P(20, 80)); p.ClosePath(); p.Fill();
            Etoile(p, P(40, 26), 12 * s, Color.white);
        }

        static void Etoile(Painter2D p, Vector2 c, float R, Color col)
        {
            p.fillColor = col; p.BeginPath();
            for (int i = 0; i < 10; i++) { float a = -Mathf.PI / 2 + i * Mathf.PI / 5, rr = i % 2 == 0 ? R : R * .45f; var v = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rr; if (i == 0) p.MoveTo(v); else p.LineTo(v); }
            p.ClosePath(); p.Fill();
        }

        static void Eclair(Painter2D p, Vector2 o, float s)
        {
            Vector2 P(float x, float y) => o + new Vector2(x - 236, y - 22) * s;
            p.fillColor = new Color32(0xff, 0xe4, 0x5c, 0xff); p.strokeColor = Color.white; p.lineWidth = 2 * s;
            p.BeginPath(); p.MoveTo(P(236, 22)); p.LineTo(P(218, 68)); p.LineTo(P(234, 68)); p.LineTo(P(222, 108)); p.LineTo(P(256, 54)); p.LineTo(P(238, 54)); p.LineTo(P(252, 22)); p.ClosePath(); p.Fill(); p.Stroke();
        }

        static void Disquette(Painter2D p, Vector2 o, float s)
        {
            Vector2 P(float x, float y) => o + new Vector2(x, y) * s;
            Rond(p, P(0, 10), P(110, 130), 14 * s, new Color32(0x0f, 0x3a, 0x3e, 0xff), new Color32(0x4f, 0xe0, 0xd0, 0xff), 3 * s);
            Rond(p, P(18, 0), P(92, 40), 6 * s, new Color32(0x4f, 0xe0, 0xd0, 0xff), Color.clear, 0);
            Rond(p, P(28, 8), P(42, 32), 3 * s, new Color32(0x0f, 0x3a, 0x3e, 0xff), Color.clear, 0);
            Rond(p, P(16, 64), P(94, 118), 6 * s, new Color(.92f, 1, .98f, .9f), Color.clear, 0);
            p.strokeColor = new Color32(0x0f, 0x3a, 0x3e, 0xff); p.lineWidth = 4 * s; p.lineCap = LineCap.Round;
            foreach (var (y, l) in new[] { (80f, 54f), (92f, 40f), (104f, 48f) }) { p.BeginPath(); p.MoveTo(P(28, y)); p.LineTo(P(28 + l, y)); p.Stroke(); }
            p.strokeColor = new Color32(0x4f, 0xe0, 0xd0, 0x8c); p.lineWidth = 7 * s;
            p.BeginPath(); p.Arc(P(-26, 70), 50 * s, 200, 340); p.Stroke();
        }

        static void Rond(Painter2D p, Vector2 a, Vector2 b, float r, Color fond, Color trait, float lw)
        {
            p.BeginPath();
            p.MoveTo(new Vector2(a.x + r, a.y)); p.LineTo(new Vector2(b.x - r, a.y)); p.ArcTo(new Vector2(b.x, a.y), new Vector2(b.x, a.y + r), r);
            p.LineTo(new Vector2(b.x, b.y - r)); p.ArcTo(new Vector2(b.x, b.y), new Vector2(b.x - r, b.y), r);
            p.LineTo(new Vector2(a.x + r, b.y)); p.ArcTo(new Vector2(a.x, b.y), new Vector2(a.x, b.y - r), r);
            p.LineTo(new Vector2(a.x, a.y + r)); p.ArcTo(new Vector2(a.x, a.y), new Vector2(a.x + r, a.y), r); p.ClosePath();
            p.fillColor = fond; p.Fill();
            if (lw > 0) { p.strokeColor = trait; p.lineWidth = lw; p.Stroke(); }
        }

        static void Blason(Painter2D p, Vector2 o, float s)
        {
            Vector2 P(float x, float y) => o + new Vector2(x, y) * s * 3.2f;
            p.fillColor = new Color32(0x2f, 0x80, 0xff, 0xff); p.strokeColor = Color.white; p.lineWidth = 3 * s;
            p.BeginPath(); p.MoveTo(P(20, 2)); p.LineTo(P(36, 8)); p.LineTo(P(36, 20)); p.BezierCurveTo(P(36, 30), P(28, 36), P(20, 39)); p.BezierCurveTo(P(12, 36), P(4, 30), P(4, 20)); p.LineTo(P(4, 8)); p.ClosePath(); p.Fill(); p.Stroke();
            Etoile(p, P(20, 20), 9 * s * 3.2f / 2.2f, new Color32(0xff, 0xc5, 0x3d, 0xff));
        }

        static void Engrenage(Painter2D p, Vector2 c, float s)
        {
            var vert = new Color32(0xc6, 0xff, 0x5c, 0xff);
            p.strokeColor = vert; p.lineWidth = 16 * s;
            for (int i = 0; i < 10; i++) { float a = i * 36f; p.BeginPath(); p.Arc(c, 34 * s, a, a + 20); p.Stroke(); }
            p.fillColor = new Color32(0x20, 0x30, 0x18, 0xff); p.lineWidth = 6 * s;
            p.BeginPath(); p.Arc(c, 26 * s, 0, 360); p.Fill(); p.Stroke();
            p.fillColor = vert; p.BeginPath(); p.Arc(c, 9 * s, 0, 360); p.Fill();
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
