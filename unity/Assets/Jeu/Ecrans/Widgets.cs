using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Kickdrive.Ecrans
{
    /// <summary>Jauge horizontale (bar du navigateur) : se remplit en douceur à l'affichage.</summary>
    public sealed class Barre : VisualElement
    {
        public Barre(double v, Color? c = null)
        {
            AddToClassList("jauge");
            float p = Mathf.Clamp((float)v, 0, 100);
            var i = new VisualElement(); i.AddToClassList("jauge-i"); Add(i);
            i.style.backgroundColor = c ?? (p > 66 ? new Color32(0x2f, 0xd1, 0x7c, 0xff) : p > 40 ? new Color32(0xff, 0xc5, 0x3d, 0xff) : new Color32(0xff, 0x4d, 0x6a, 0xff));
            if (FondArene.Reduit) { i.style.width = Length.Percent(p); return; }
            i.style.width = Length.Percent(0);
            i.schedule.Execute(() => i.style.width = Length.Percent(p)).StartingIn(80);
        }
    }

    /// <summary>Nombre qui défile de l'ancienne valeur à la nouvelle (countUp du navigateur), 400 ms en décélération.</summary>
    public sealed class Compteur : Label
    {
        static readonly Dictionary<string, double> VU = new Dictionary<string, double>();

        public Compteur(string cle, double v, Func<double, string> fmt = null)
        {
            fmt = fmt ?? (x => Math.Round(x).ToString());
            text = fmt(v);
            bool connu = VU.TryGetValue(cle, out var de); VU[cle] = v;
            if (!connu || de == v || FondArene.Reduit) return;
            AddToClassList(v > de ? "monte" : "baisse");
            float t0 = -1;
            text = fmt(de);
            schedule.Execute(() =>
            {
                if (t0 < 0) t0 = Time.unscaledTime;
                float q = Mathf.Min(1, (Time.unscaledTime - t0) / .4f), e = 1 - Mathf.Pow(1 - q, 3);
                text = fmt(de + (v - de) * e);
                if (q >= 1) { RemoveFromClassList("monte"); RemoveFromClassList("baisse"); }
            }).Every(16).Until(() => t0 >= 0 && Time.unscaledTime - t0 > .45f);
        }
    }

    /// <summary>Anneau de progression (ring du navigateur) : confiance du propriétaire.</summary>
    public sealed class Anneau : VisualElement
    {
        readonly float val; readonly Color col; float aff;

        public Anneau(double v, Color c, float taille = 104)
        {
            val = Mathf.Clamp((float)v, 0, 100); col = c; aff = FondArene.Reduit ? val : 0;
            style.width = taille; style.height = taille; style.flexShrink = 0;
            style.justifyContent = Justify.Center; style.alignItems = Align.Center;
            generateVisualContent += Dessiner;
            var l = new Compteur("anneau", v); l.AddToClassList("anneau-v"); Add(l);
            if (aff < val)
            {
                float t0 = -1;
                schedule.Execute(() =>
                {
                    if (t0 < 0) t0 = Time.unscaledTime;
                    float q = Mathf.Min(1, (Time.unscaledTime - t0) / .7f);
                    aff = val * (1 - Mathf.Pow(1 - q, 3)); MarkDirtyRepaint();
                }).Every(16).Until(() => aff >= val);
            }
        }

        void Dessiner(MeshGenerationContext mgc)
        {
            var r = contentRect; float rayon = Mathf.Min(r.width, r.height) / 2 - 7; var c = r.center; var p = mgc.painter2D;
            p.lineWidth = 9; p.lineCap = LineCap.Round;
            p.strokeColor = new Color(1, 1, 1, .08f);
            p.BeginPath(); p.Arc(c, rayon, Angle.Degrees(0), Angle.Degrees(360)); p.Stroke();
            if (aff <= 0) return;
            p.strokeColor = col;
            p.BeginPath(); p.Arc(c, rayon, Angle.Degrees(-90), Angle.Degrees(-90 + 360 * aff / 100f)); p.Stroke();
        }
    }

    /// <summary>Portrait d'un joueur : médaillon aux couleurs du club et initiales (les visages dessinés arrivent avec l'écran Équipe).</summary>
    public sealed class Portrait : VisualElement
    {
        readonly Color c0, c1;

        public Portrait(string nom, string col0, string col1, float taille)
        {
            c0 = Dessin.Couleur(col0, Dessin.Club); c1 = Dessin.Couleur(col1, Dessin.Bleu);
            style.width = taille; style.height = taille; style.flexShrink = 0;
            style.justifyContent = Justify.Center; style.alignItems = Align.Center;
            generateVisualContent += Dessiner;
            var l = new Label(Initiales(nom)); l.AddToClassList("portrait-i"); l.style.fontSize = taille * .36f; l.pickingMode = PickingMode.Ignore; Add(l);
        }

        static string Initiales(string n)
        {
            if (string.IsNullOrEmpty(n)) return "?";
            var s = n.Trim(); return s.Length >= 2 ? (char.ToUpperInvariant(s[0]).ToString() + char.ToLowerInvariant(s[1])) : s.ToUpperInvariant();
        }

        void Dessiner(MeshGenerationContext mgc)
        {
            var r = contentRect; float ray = Mathf.Min(r.width, r.height) / 2; var p = mgc.painter2D;
            p.fillColor = Color.Lerp(c1, Dessin.Fond0, .45f);
            p.BeginPath(); p.Arc(r.center, ray - 1, Angle.Degrees(0), Angle.Degrees(360)); p.Fill();
            p.strokeColor = c0; p.lineWidth = 2.5f;
            p.BeginPath(); p.Arc(r.center, ray - 2, Angle.Degrees(0), Angle.Degrees(360)); p.Stroke();
        }
    }

    /// <summary>Fond du bandeau du Bureau : lueur aux couleurs du club, rayures de diffusion.</summary>
    public sealed class FondBandeau : VisualElement
    {
        readonly Color club, club2;

        public FondBandeau(string col0, string col1)
        {
            club = Dessin.Couleur(col0, Dessin.Club); club2 = Dessin.Couleur(col1, Dessin.Bleu);
            pickingMode = PickingMode.Ignore; AddToClassList("plein");
            generateVisualContent += Dessiner;
        }

        void Dessiner(MeshGenerationContext mgc)
        {
            var r = contentRect; if (r.width < 2) return; float w = r.width, h = r.height;
            var fond = new Color32(0x12, 0x18, 0x24, 0xff);
            Dessin.Degrade(mgc, new Rect(0, 0, w, h), Color.Lerp(fond, club, .30f), fond, fond, Color.Lerp(fond, club2, .18f));
            var p = mgc.painter2D; p.lineWidth = 1;
            p.strokeColor = new Color(1, 1, 1, .035f);
            for (float x = -h; x < w; x += 14) { p.BeginPath(); p.MoveTo(new Vector2(x, h)); p.LineTo(new Vector2(x + h, 0)); p.Stroke(); }
            // filet du bas aux couleurs du club
            Dessin.Degrade(mgc, new Rect(0, h - 3, w, 3), club, Dessin.A(club, .2f), Dessin.A(club, .2f), club);
        }
    }
}
