using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Kickdrive.Ecrans
{
    /* Petites visualisations dessinées (Painter2D) : courbe d'évolution, barres de forme, fourchette de niveau, icône de touche.
       Rien de chargé : tout est tracé à la taille réelle de l'élément, aux couleurs du thème. */

    /// <summary>
    /// Mini-courbe (sparkline) : les dernières valeurs d'une grandeur (moral, fraîcheur…), de la plus ancienne à la plus récente,
    /// entre <c>min</c> et <c>max</c>. Aire légère sous la ligne, point plein sur la dernière valeur ; se trace de gauche à droite à l'affichage.
    /// Moins de deux valeurs : un tiret au milieu (pas encore d'historique).
    /// </summary>
    public sealed class MiniCourbe : VisualElement
    {
        readonly float[] v; readonly float min, max; readonly Color col; float k;

        public MiniCourbe(IList<double> valeurs, double min, double max, Color c, float largeur = 96, float hauteur = 28)
        {
            AddToClassList("mini-courbe"); pickingMode = PickingMode.Ignore;
            v = new float[valeurs?.Count ?? 0];
            for (int i = 0; i < v.Length; i++) v[i] = (float)valeurs[i];
            this.min = (float)min; this.max = (float)System.Math.Max(min + 1e-3, max); col = c;
            // largeur ≤ 0 : toute la largeur du parent (colonne)
            if (largeur > 0) style.width = largeur; else style.alignSelf = Align.Stretch;
            style.height = hauteur; style.flexShrink = 0;
            k = FondArene.Reduit ? 1 : 0;
            generateVisualContent += Dessiner;
            if (k < 1)
            {
                float t0 = -1;
                schedule.Execute(() => { if (t0 < 0) t0 = Time.unscaledTime; float q = Mathf.Min(1, (Time.unscaledTime - t0) / (Anim.DUREE * 1.6f)); k = 1 - Mathf.Pow(1 - q, 3); MarkDirtyRepaint(); }).Every(16).Until(() => k >= 1);
            }
        }

        void Dessiner(MeshGenerationContext mgc)
        {
            var r = contentRect; if (r.width < 4 || r.height < 4) return;
            var p = mgc.painter2D; float m = 3;
            p.lineWidth = 1; p.strokeColor = new Color(1, 1, 1, .07f);
            p.BeginPath(); p.MoveTo(new Vector2(0, r.height / 2)); p.LineTo(new Vector2(r.width, r.height / 2)); p.Stroke();
            if (v.Length < 2)
            {
                p.strokeColor = new Color(1, 1, 1, .25f); p.lineWidth = 2; p.lineCap = LineCap.Round;
                p.BeginPath(); p.MoveTo(new Vector2(r.width * .4f, r.height / 2)); p.LineTo(new Vector2(r.width * .6f, r.height / 2)); p.Stroke();
                return;
            }
            Vector2 Pt(int i) => new Vector2(m + (r.width - 2 * m) * i / (v.Length - 1), m + (r.height - 2 * m) * (1 - Mathf.Clamp01((v[i] - min) / (max - min))));
            // partie visible (tracé progressif) : jusqu'à l'indice fractionnaire n
            float n = (v.Length - 1) * k; int nE = Mathf.FloorToInt(n);
            var pts = new List<Vector2>();
            for (int i = 0; i <= nE; i++) pts.Add(Pt(i));
            if (nE < v.Length - 1) pts.Add(Vector2.Lerp(Pt(nE), Pt(nE + 1), n - nE));
            if (pts.Count < 2) return;
            p.fillColor = Dessin.A(col, .16f);
            p.BeginPath(); p.MoveTo(new Vector2(pts[0].x, r.height)); foreach (var q in pts) p.LineTo(q); p.LineTo(new Vector2(pts[pts.Count - 1].x, r.height)); p.ClosePath(); p.Fill();
            p.strokeColor = col; p.lineWidth = 2; p.lineJoin = LineJoin.Round; p.lineCap = LineCap.Round;
            p.BeginPath(); p.MoveTo(pts[0]); for (int i = 1; i < pts.Count; i++) p.LineTo(pts[i]); p.Stroke();
            var fin = pts[pts.Count - 1];
            p.fillColor = Dessin.A(col, .3f); p.BeginPath(); p.Arc(fin, 5, Angle.Degrees(0), Angle.Degrees(360)); p.Fill();
            p.fillColor = col; p.BeginPath(); p.Arc(fin, 2.6f, Angle.Degrees(0), Angle.Degrees(360)); p.Fill();
        }
    }

    /// <summary>
    /// Forme récente en barres : une barre vers le haut (verte) par victoire, vers le bas (rouge) par défaite, de la plus ancienne
    /// à la plus récente ; la plus récente est pleine, les autres un peu éteintes. Liste vide : rien.
    /// </summary>
    public sealed class BarresForme : VisualElement
    {
        readonly List<bool> res = new List<bool>();

        /// <param name="forme">« V » / « D », la plus récente en premier (S.Form).</param>
        public BarresForme(IList<string> forme, int n = 5, float hauteur = 28)
        {
            AddToClassList("barres-forme"); pickingMode = PickingMode.Ignore;
            if (forme != null) for (int i = Mathf.Min(n, forme.Count) - 1; i >= 0; i--) res.Add(forme[i] == "V");
            style.width = Mathf.Max(1, res.Count) * 12; style.height = hauteur; style.flexShrink = 0;
            generateVisualContent += Dessiner;
        }

        void Dessiner(MeshGenerationContext mgc)
        {
            var r = contentRect; var p = mgc.painter2D; float mid = r.height / 2, w = 7;
            p.lineWidth = 1; p.strokeColor = new Color(1, 1, 1, .12f);
            p.BeginPath(); p.MoveTo(new Vector2(0, mid)); p.LineTo(new Vector2(r.width, mid)); p.Stroke();
            for (int i = 0; i < res.Count; i++)
            {
                float x = i * 12 + 2.5f, h = mid - 2; bool v = res[i];
                var c = v ? Regie.Bon : Regie.Mauvais; if (i < res.Count - 1) c = Dessin.A(c, .55f);
                p.fillColor = c; p.BeginPath();
                var rr = v ? new Rect(x, mid - h, w, h - 1) : new Rect(x, mid + 1, w, h - 1);
                p.MoveTo(rr.min); p.LineTo(new Vector2(rr.xMax, rr.yMin)); p.LineTo(rr.max); p.LineTo(new Vector2(rr.xMin, rr.yMax)); p.ClosePath(); p.Fill();
            }
        }
    }

    /// <summary>
    /// Fourchette de niveau d'un joueur mal connu : une piste de 40 à 99 graduée tous les 10, la bande estimée (bas–haut)
    /// à la couleur de la note, un trait au milieu de la fourchette. Plus la connaissance monte, plus la bande se resserre.
    /// Bas = haut : un seul trait (niveau connu).
    /// </summary>
    public sealed class BarreFourchette : VisualElement
    {
        const float MIN = 40, MAX = 99;
        readonly float lo, hi; readonly Color col;

        public BarreFourchette(int bas, int haut, Color c, float hauteur = 14)
        {
            AddToClassList("barre-fourchette"); pickingMode = PickingMode.Ignore;
            lo = Mathf.Clamp(Mathf.Min(bas, haut), MIN, MAX); hi = Mathf.Clamp(Mathf.Max(bas, haut), MIN, MAX); col = c;
            style.height = hauteur; style.flexShrink = 0; style.flexGrow = 1;
            generateVisualContent += Dessiner;
        }

        void Dessiner(MeshGenerationContext mgc)
        {
            var r = contentRect; if (r.width < 10) return;
            var p = mgc.painter2D; float y = r.height / 2, h = Mathf.Min(8, r.height - 4);
            float X(float v) => (v - MIN) / (MAX - MIN) * r.width;
            void Pilule(float x0, float x1, float ep, Color c)
            {
                float rad = ep / 2; x1 = Mathf.Max(x1, x0 + ep);
                p.fillColor = c; p.BeginPath();
                p.Arc(new Vector2(x0 + rad, y), rad, Angle.Degrees(90), Angle.Degrees(270));
                p.Arc(new Vector2(x1 - rad, y), rad, Angle.Degrees(270), Angle.Degrees(450));
                p.ClosePath(); p.Fill();
            }
            Pilule(0, r.width, h, new Color(1, 1, 1, .07f));
            p.strokeColor = new Color(1, 1, 1, .16f); p.lineWidth = 1;
            for (int g = 50; g <= 90; g += 10) { p.BeginPath(); p.MoveTo(new Vector2(X(g), y - h / 2 - 2)); p.LineTo(new Vector2(X(g), y + h / 2 + 2)); p.Stroke(); }
            Pilule(X(lo), X(hi), h, Dessin.A(col, .55f));
            float mi = X((lo + hi) / 2);
            p.strokeColor = Color.white; p.lineWidth = 2; p.lineCap = LineCap.Round;
            p.BeginPath(); p.MoveTo(new Vector2(mi, y - h / 2 - 3)); p.LineTo(new Vector2(mi, y + h / 2 + 3)); p.Stroke();
        }
    }

    /// <summary>
    /// Icône de touche lisible : une touche de clavier en relief (Q, E, 1…) ou une gâchette / un bouton de tranche de manette
    /// (LT, RT, LB, RB), dessinés, avec la lettre en Barlow grasse (le Q de Chakra Petch se lisait « 0 »). L'icône suit le dernier
    /// périphérique utilisé (Jeu.ManetteActive) et se met à jour d'elle-même ; <c>manette</c> null : rien à la manette (cachée).
    /// Couleurs du thème, sans logo ni forme de bouton d'un fabricant.
    /// </summary>
    public sealed class Touche : VisualElement
    {
        readonly string clavier, manette; readonly Label l; bool enManette;

        public Touche(string clavier, string manette)
        {
            this.clavier = clavier; this.manette = manette;
            AddToClassList("touche"); pickingMode = PickingMode.Ignore;
            l = new Label { pickingMode = PickingMode.Ignore }; l.AddToClassList("touche-l"); Add(l);
            generateVisualContent += Dessiner;
            Maj();
            schedule.Execute(() => { if (enManette != Jeu.ManetteActive) Maj(); }).Every(250);
        }

        void Maj()
        {
            enManette = Jeu.ManetteActive;
            string t = enManette ? manette : clavier;
            style.display = string.IsNullOrEmpty(t) ? DisplayStyle.None : DisplayStyle.Flex;
            l.text = t ?? "";
            EnableInClassList("manette", enManette);
            style.minWidth = enManette ? 34 : 24;
            MarkDirtyRepaint();
        }

        void Dessiner(MeshGenerationContext mgc)
        {
            // toute la boîte de l'élément (marges intérieures comprises) : avec contentRect, la touche n'était dessinée que sur
            // 12 px de large, décalée à gauche, et la lettre débordait (« 0 » et « E » coupés au bout de la barre secondaire)
            var r = new Rect(0, 0, layout.width, layout.height); if (float.IsNaN(r.width) || r.width < 4 || r.height < 4) return;
            var p = mgc.painter2D;
            if (!enManette)
            {
                // touche de clavier : socle plus sombre (relief de 2 px), dessus clair, bord fin
                Arrondi(p, new Rect(0, 1, r.width, r.height - 1), 5, new Color32(0x0b, 0x0e, 0x15, 0xff));
                Arrondi(p, new Rect(0, 0, r.width, r.height - 2.5f), 5, new Color32(0x2a, 0x33, 0x45, 0xff));
                Arrondi(p, new Rect(1, 1, r.width - 2, r.height - 4.5f), 4, new Color32(0x1d, 0x24, 0x33, 0xff));
            }
            else
            {
                // tranche de manette : haut arrondi, bas droit (une gâchette vue de face)
                float R = Mathf.Min(r.height * .55f, r.width / 2);
                p.fillColor = new Color32(0x2a, 0x33, 0x45, 0xff); p.BeginPath();
                p.MoveTo(new Vector2(0, r.height)); p.LineTo(new Vector2(0, R)); p.ArcTo(new Vector2(0, 0), new Vector2(R, 0), R);
                p.LineTo(new Vector2(r.width - R, 0)); p.ArcTo(new Vector2(r.width, 0), new Vector2(r.width, R), R);
                p.LineTo(new Vector2(r.width, r.height)); p.ClosePath(); p.Fill();
                p.strokeColor = new Color(1, 1, 1, .18f); p.lineWidth = 1;
                p.BeginPath(); p.MoveTo(new Vector2(3, r.height - 1)); p.LineTo(new Vector2(r.width - 3, r.height - 1)); p.Stroke();
            }
        }

        static void Arrondi(Painter2D p, Rect r, float rad, Color c)
        {
            rad = Mathf.Min(rad, r.width / 2, r.height / 2);
            p.fillColor = c; p.BeginPath();
            p.MoveTo(new Vector2(r.xMin + rad, r.yMin));
            p.LineTo(new Vector2(r.xMax - rad, r.yMin)); p.ArcTo(new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMin + rad), rad);
            p.LineTo(new Vector2(r.xMax, r.yMax - rad)); p.ArcTo(new Vector2(r.xMax, r.yMax), new Vector2(r.xMax - rad, r.yMax), rad);
            p.LineTo(new Vector2(r.xMin + rad, r.yMax)); p.ArcTo(new Vector2(r.xMin, r.yMax), new Vector2(r.xMin, r.yMax - rad), rad);
            p.LineTo(new Vector2(r.xMin, r.yMin + rad)); p.ArcTo(new Vector2(r.xMin, r.yMin), new Vector2(r.xMin + rad, r.yMin), rad);
            p.ClosePath(); p.Fill();
        }
    }
}
