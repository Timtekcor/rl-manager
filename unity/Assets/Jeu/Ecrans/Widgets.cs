using System;
using System.Collections.Generic;
using Kickdrive.Coeur.Commun;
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

    /// <summary>Nombre qui défile de l'ancienne valeur à la nouvelle (countUp du navigateur), 250 ms en décélération (P26 : Anim.DUREE).</summary>
    public sealed class Compteur : Label
    {
        static readonly Dictionary<string, double> VU = new Dictionary<string, double>();

        public Compteur(string cle, double v, Func<double, string> fmt = null)
        {
            // texte montré : même formatage que Ui.L (« 47,8 k€ » en français, « 47.8 k€ » en anglais)
            var brut = fmt ?? (x => Math.Round(x).ToString());
            fmt = x => Langue.Affiche(brut(x));
            AddToClassList("compteur");
            text = fmt(v);
            bool connu = VU.TryGetValue(cle, out var de); VU[cle] = v;
            if (!connu || de == v || FondArene.Reduit) return;
            AddToClassList(v > de ? "monte" : "baisse");
            float t0 = -1;
            text = fmt(de);
            schedule.Execute(() =>
            {
                if (t0 < 0) t0 = Time.unscaledTime;
                float q = Mathf.Min(1, (Time.unscaledTime - t0) / Anim.DUREE), e = 1 - Mathf.Pow(1 - q, 3);
                text = fmt(de + (v - de) * e);
                if (q >= 1) { RemoveFromClassList("monte"); RemoveFromClassList("baisse"); Anim.Pouls(this); }
            }).Every(16).Until(() => t0 >= 0 && Time.unscaledTime - t0 > Anim.DUREE + .05f);
        }
    }

    /// <summary>Anneau de progression (ring du navigateur) : confiance du propriétaire.</summary>
    public sealed class Anneau : VisualElement
    {
        readonly float val; readonly Color col; float aff;

        public Anneau(double v, Color c, float taille = 104, string cle = "anneau")
        {
            val = Mathf.Clamp((float)v, 0, 100); col = c; aff = FondArene.Reduit ? val : 0;
            style.width = taille; style.height = taille; style.flexShrink = 0;
            style.justifyContent = Justify.Center; style.alignItems = Align.Center;
            generateVisualContent += Dessiner;
            var l = new Compteur(cle, v); l.AddToClassList("anneau-v"); Add(l);
            if (aff < val)
            {
                float t0 = -1;
                schedule.Execute(() =>
                {
                    if (t0 < 0) t0 = Time.unscaledTime;
                    float q = Mathf.Min(1, (Time.unscaledTime - t0) / Anim.DUREE);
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

    /// <summary>
    /// Portrait d'un joueur ou d'un membre du staff (face() de js/commun/visages.js) : son visage (Visages) s'il en reste un libre
    /// et qu'il n'a pas réglé son visage, sinon l'avatar dessiné (VisageDessine) ; sans id, les initiales. Rond, ou carré arrondi (« sq »).
    /// </summary>
    public sealed class Portrait : VisualElement
    {
        readonly Color c0, c1;
        readonly bool plein, carre;
        bool anneauDessus;

        public Portrait(string nom, string col0, string col1, float taille, string id = null, bool carre = false)
        {
            this.carre = carre;
            c0 = Dessin.Couleur(col0, Dessin.Club); c1 = Dessin.Couleur(col1, Dessin.Bleu);
            style.width = taille; style.height = taille; style.flexShrink = 0;
            style.justifyContent = Justify.Center; style.alignItems = Align.Center;
            float r = carre ? Mathf.Min(14, taille / 4) : taille / 2;
            style.borderTopLeftRadius = r; style.borderTopRightRadius = r; style.borderBottomLeftRadius = r; style.borderBottomRightRadius = r;
            generateVisualContent += Dessiner;
            var tex = string.IsNullOrEmpty(id) || VisageDessine.Regle(id) ? null : Visages.Image(Visages.De(id));
            if (tex != null)
            {
                plein = true;
                style.backgroundImage = tex;
                style.overflow = Overflow.Hidden;
                return;
            }
            if (!string.IsNullOrEmpty(id))
            {
                // avatar dessiné, rogné par le médaillon ; l'anneau du club passe par-dessus
                plein = true; style.overflow = Overflow.Hidden;
                // sans club : couleurs par défaut de face() (#3b4659, #1f2735)
                bool neutre = col0 == "#3b4659" && col1 == "#8e9bb1";
                // l'avatar dessiné ne reste que pour un visage réglé par le joueur (FenetreVisage) ; sinon portrait de diffusion
                // dessiné (PortraitDessine), le même pour tout le monde sans photo : pros, jeunes de l'académie, légendes
                VisualElement v = VisageDessine.Regle(id) ? new VisageDessine(id, Hex(c0), neutre ? "#1f2735" : Hex(c1)) : new PortraitDessine(id, c0, c1);
                v.AddToClassList("plein"); Add(v);
                if (!carre) { anneauDessus = true; var anneau = new VisualElement { pickingMode = PickingMode.Ignore }; anneau.AddToClassList("plein"); anneau.generateVisualContent += Anneau; Add(anneau); }
                return;
            }
            var l = new Label(Initiales(nom)); l.AddToClassList("portrait-i"); l.style.fontSize = taille * .36f; l.pickingMode = PickingMode.Ignore; Add(l);
        }

        static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);

        static string Initiales(string n)
        {
            if (string.IsNullOrEmpty(n)) return "?";
            var s = n.Trim(); return s.Length >= 2 ? (char.ToUpperInvariant(s[0]).ToString() + char.ToLowerInvariant(s[1])) : s.ToUpperInvariant();
        }

        void Dessiner(MeshGenerationContext mgc)
        {
            var r = contentRect; float ray = Mathf.Min(r.width, r.height) / 2; var p = mgc.painter2D;
            if (!plein)
            {
                p.fillColor = Color.Lerp(c1, Dessin.Fond0, .45f);
                p.BeginPath(); p.Arc(r.center, ray - 1, Angle.Degrees(0), Angle.Degrees(360)); p.Fill();
            }
            if (!carre && !anneauDessus) Anneau(mgc);
        }

        void Anneau(MeshGenerationContext mgc)
        {
            var r = contentRect; float ray = Mathf.Min(r.width, r.height) / 2; var p = mgc.painter2D;
            p.strokeColor = c0; p.lineWidth = 2.5f;
            p.BeginPath(); p.Arc(r.center, ray - 2, Angle.Degrees(0), Angle.Degrees(360)); p.Stroke();
        }
    }

    /// <summary>Fond du bandeau du Bureau : lueur aux couleurs du club, rayures de diffusion.</summary>
    public sealed class FondBandeau : VisualElement
    {
        readonly Color club, club2;
        /// <summary>Jury 3 : position des trois barres obliques en fraction de la largeur (null : au bord droit, comme avant) ;
        /// les en-têtes qui écrivent à droite (date, compte à rebours) les décalent vers le milieu, là où il n'y a pas de texte.</summary>
        public float? RayuresX;

        public FondBandeau(string col0, string col1, float? rayuresX = null) : this(col0, col1) { RayuresX = rayuresX; }

        public FondBandeau(string col0, string col1) : this(Dessin.Couleur(col0, Dessin.Club), Dessin.Couleur(col1, Dessin.Bleu)) { }

        public FondBandeau(Color col0, Color col1)
        {
            club = col0; club2 = col1;
            pickingMode = PickingMode.Ignore; AddToClassList("plein");
            generateVisualContent += Dessiner;
        }

        /// <summary>
        /// Système de design, règle unique du résultat : bandeau d'une victoire (lumière --victoire, vert ou bleu ciel en mode
        /// daltonien) ou d'une défaite (--defaite, rouge ou orange) ; jamais la couleur d'un club (jury 5 : défaite sur bandeau vert).
        /// </summary>
        public static FondBandeau Resultat(bool gagne) => new FondBandeau(gagne ? Regie.Bon : Regie.Mauvais, new Color32(0x3b, 0x46, 0x59, 0xff));


        void Dessiner(MeshGenerationContext mgc)
        {
            var r = contentRect; if (r.width < 2) return; float w = r.width, h = r.height;
            var fond = new Color32(0x12, 0x18, 0x24, 0xff);
            Dessin.Degrade(mgc, new Rect(0, 0, w, h), Color.Lerp(fond, club, .30f), fond, fond, Color.Lerp(fond, club2, .18f));
            // refonte AAA : plus de rayures sur toute la surface (motif générique) ; une lumière à la couleur du club dans le coin,
            // un contre-jour de la 2e couleur, et un seul groupe de trois barres obliques à droite (signature des habillages TV)
            var zone = new Rect(0, 0, w, h);
            Dessin.HaloDans(mgc, zone, new Vector2(w * .08f, 0), Mathf.Min(w * .7f, 640), Mathf.Min(h * 1.3f, 420), Dessin.A(club, .30f));
            Dessin.HaloDans(mgc, zone, new Vector2(w, h), Mathf.Min(w * .5f, 480), Mathf.Min(h, 300), Dessin.A(club2, .12f));
            float bh = Mathf.Min(h, RayuresX != null ? 170 : 260), pente = bh * .35f, x0 = RayuresX is float fx ? w * fx : w - (44 + 12 + pente) - 24;
            // jury 8 (transversal 3) : les barres passaient sur « ±0 » (Carrière), « Fiche complète » (Recrutement), un nom (Staff).
            // Règle commune : elles ne se posent que sur une bande LIBRE de texte et de boutons, la plus proche de la place voulue ;
            // s'il n'y en a pas, pas de barres.
            x0 = PlaceLibre(x0, 44 + 12 + pente, bh, w);
            for (int i = 0; i < 3 && x0 > w * .5f; i++)
            {
                float x = x0 + i * 22; var c = new Color(1, 1, 1, .045f - i * .012f);
                Quad(mgc, new Vector2(x + pente, 0), new Vector2(x + pente + 12, 0), new Vector2(x + 12, bh), new Vector2(x, bh), c);
            }
            // liseré de lumière en haut
            Dessin.Degrade(mgc, new Rect(0, 0, w, 1), new Color(1, 1, 1, .14f), new Color(1, 1, 1, .04f), new Color(1, 1, 1, .04f), new Color(1, 1, 1, .14f));
            // filet du bas aux couleurs du club
            Dessin.Degrade(mgc, new Rect(0, h - 3, w, 3), club, Dessin.A(club, .2f), Dessin.A(club, .2f), club);
        }

        bool suivi;
        readonly List<Rect> obstacles = new List<Rect>();

        /// <summary>
        /// Abscisse libre la plus proche de <paramref name="voulu"/> pour une bande de <paramref name="larg"/> × <paramref name="haut"/>
        /// px (en haut du bandeau) qui ne touche aucun texte ni bouton du bandeau (12 px de garde) ; −1 si aucune place à droite du milieu.
        /// </summary>
        float PlaceLibre(float voulu, float larg, float haut, float w)
        {
            var hote = hierarchy.parent;
            if (hote == null) return voulu;
            if (!suivi)
            {
                // le texte se pose après le fond : on redessine quand le bandeau (ou son contenu) change de taille
                suivi = true;
                hote.RegisterCallback<GeometryChangedEvent>(_ => MarkDirtyRepaint());
                schedule.Execute(MarkDirtyRepaint).StartingIn(60);
                schedule.Execute(MarkDirtyRepaint).StartingIn(400);
            }
            obstacles.Clear();
            hote.Query<VisualElement>().ForEach(e =>
            {
                if (e == hote || e == this || e.resolvedStyle.display == DisplayStyle.None || e.resolvedStyle.visibility == Visibility.Hidden) return;
                bool texte = e is TextElement t && !string.IsNullOrWhiteSpace(t.text);
                bool bouton = e is Button || e.ClassListContains("btn");
                // jury 9 (transversal 4) : les barres traversaient les carrés de forme récente (Compétition) : un composant Forme
                // (et tout élément marqué « ds-obstacle » : écusson, pastille de note…) est un obstacle entier, comme un texte
                bool bloc = e.ClassListContains("ds-forme") || e.ClassListContains("ds-obstacle") || e is Image;
                if (!texte && !bouton && !bloc) return;
                var r = this.WorldToLocal(e.worldBound);
                if (float.IsNaN(r.width) || r.width < 1 || r.height < 1) return;
                // un libellé étiré (flex-grow) n'occupe que la largeur de son texte, du côté de son alignement
                if (texte && !bouton && !bloc && e is TextElement te)
                {
                    var m = te.MeasureTextSize(te.text, 0, MeasureMode.Undefined, 0, MeasureMode.Undefined);
                    if (!float.IsNaN(m.x) && m.x > 1 && m.x + 4 < r.width)
                    {
                        var al = te.resolvedStyle.unityTextAlign;
                        bool droite = al == TextAnchor.UpperRight || al == TextAnchor.MiddleRight || al == TextAnchor.LowerRight;
                        bool centre = al == TextAnchor.UpperCenter || al == TextAnchor.MiddleCenter || al == TextAnchor.LowerCenter;
                        float x = droite ? r.xMax - m.x - 4 : centre ? r.center.x - m.x * .5f - 2 : r.x;
                        r = new Rect(x, r.y, m.x + 4, r.height);
                    }
                }
                obstacles.Add(r);
            });
            bool Libre(float x)
            {
                var b = new Rect(x - 12, -1, larg + 24, haut + 2);
                foreach (var o in obstacles) if (o.Overlaps(b)) return false;
                return true;
            }
            float max = w - larg - 16, min = w * .5f + 1;
            voulu = Mathf.Clamp(voulu, min, Mathf.Max(min, max));
            for (float d = 0; d <= w; d += 8)
            {
                if (voulu + d <= max && Libre(voulu + d)) return voulu + d;
                if (voulu - d >= min && Libre(voulu - d)) return voulu - d;
                if (voulu + d > max && voulu - d < min) break;
            }
            return -1;
        }

        static void Quad(MeshGenerationContext mgc, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color col)
        {
            var m = mgc.Allocate(4, 6);
            m.SetNextVertex(new Vertex { position = new Vector3(a.x, a.y, Vertex.nearZ), tint = col });
            m.SetNextVertex(new Vertex { position = new Vector3(b.x, b.y, Vertex.nearZ), tint = col });
            m.SetNextVertex(new Vertex { position = new Vector3(c.x, c.y, Vertex.nearZ), tint = col });
            m.SetNextVertex(new Vertex { position = new Vector3(d.x, d.y, Vertex.nearZ), tint = col });
            m.SetNextIndex(0); m.SetNextIndex(1); m.SetNextIndex(2); m.SetNextIndex(0); m.SetNextIndex(2); m.SetNextIndex(3);
        }
    }

    /// <summary>Buste d'un joueur, dessiné pour le jeu : maillot aux couleurs du club, casque-micro, initiales sur le maillot.</summary>
    public sealed class Buste : VisualElement
    {
        readonly Color c0, c1, peau;

        public Buste(string nom, string col0, string col1, float taille, int teinte)
        {
            c0 = Dessin.Couleur(col0, Dessin.Club); c1 = Dessin.Couleur(col1, Dessin.Bleu);
            var peaux = new Color[] { new Color32(0xf1, 0xc2, 0x9a, 0xff), new Color32(0xd9, 0xa0, 0x72, 0xff), new Color32(0xb0, 0x78, 0x50, 0xff), new Color32(0x7a, 0x50, 0x34, 0xff), new Color32(0x5a, 0x3a, 0x26, 0xff) };
            peau = peaux[Mathf.Abs(teinte) % peaux.Length];
            style.width = taille; style.height = taille; style.flexShrink = 0;
            generateVisualContent += Dessiner;
            var l = new Label(string.IsNullOrEmpty(nom) ? "" : nom.Substring(0, Math.Min(2, nom.Length)).ToUpperInvariant());
            l.AddToClassList("buste-i"); l.pickingMode = PickingMode.Ignore;
            l.style.position = Position.Absolute; l.style.left = 0; l.style.right = 0; l.style.top = taille * .72f; l.style.fontSize = taille * .11f;
            l.style.unityTextAlign = TextAnchor.MiddleCenter;
            Add(l);
        }

        void Dessiner(MeshGenerationContext mgc)
        {
            var r = contentRect; float s = r.width / 100f; var p = mgc.painter2D;
            Vector2 P(float x, float y) => new Vector2(x * s, y * s);
            // halo
            p.fillColor = Dessin.A(c0, .18f); p.BeginPath(); p.Arc(P(50, 46), 46 * s, Angle.Degrees(0), Angle.Degrees(360)); p.Fill();
            // épaules et maillot
            p.fillColor = Color.Lerp(c1, Dessin.Fond0, .25f);
            p.BeginPath(); p.MoveTo(P(12, 100)); p.BezierCurveTo(P(12, 78), P(24, 68), P(38, 66)); p.LineTo(P(62, 66)); p.BezierCurveTo(P(76, 68), P(88, 78), P(88, 100)); p.ClosePath(); p.Fill();
            p.fillColor = c0;
            p.BeginPath(); p.MoveTo(P(40, 66)); p.LineTo(P(50, 80)); p.LineTo(P(60, 66)); p.LineTo(P(55, 66)); p.LineTo(P(50, 73)); p.LineTo(P(45, 66)); p.ClosePath(); p.Fill();
            p.BeginPath(); p.MoveTo(P(14, 92)); p.LineTo(P(22, 74)); p.LineTo(P(26, 76)); p.LineTo(P(19, 94)); p.ClosePath(); p.Fill();
            p.BeginPath(); p.MoveTo(P(86, 92)); p.LineTo(P(78, 74)); p.LineTo(P(74, 76)); p.LineTo(P(81, 94)); p.ClosePath(); p.Fill();
            // cou et tête
            p.fillColor = Color.Lerp(peau, Color.black, .12f);
            p.BeginPath(); p.MoveTo(P(43, 54)); p.LineTo(P(57, 54)); p.LineTo(P(58, 68)); p.LineTo(P(42, 68)); p.ClosePath(); p.Fill();
            p.fillColor = peau;
            p.BeginPath(); p.Arc(P(50, 40), 16 * s, Angle.Degrees(0), Angle.Degrees(360)); p.Fill();
            // cheveux
            p.fillColor = new Color32(0x1c, 0x17, 0x14, 0xff);
            p.BeginPath(); p.MoveTo(P(34, 40)); p.BezierCurveTo(P(33, 24), P(46, 20), P(52, 22)); p.BezierCurveTo(P(62, 22), P(68, 28), P(66, 40)); p.BezierCurveTo(P(60, 32), P(46, 30), P(34, 40)); p.ClosePath(); p.Fill();
            // casque-micro
            p.strokeColor = new Color32(0x20, 0x26, 0x33, 0xff); p.lineWidth = 3.2f * s; p.lineCap = LineCap.Round;
            p.BeginPath(); p.Arc(P(50, 40), 18.5f * s, Angle.Degrees(200), Angle.Degrees(340)); p.Stroke();
            p.fillColor = new Color32(0x20, 0x26, 0x33, 0xff);
            p.BeginPath(); p.Arc(P(32, 41), 5 * s, Angle.Degrees(0), Angle.Degrees(360)); p.Fill();
            p.BeginPath(); p.Arc(P(68, 41), 5 * s, Angle.Degrees(0), Angle.Degrees(360)); p.Fill();
            p.fillColor = c0;
            p.BeginPath(); p.Arc(P(32, 41), 2.4f * s, Angle.Degrees(0), Angle.Degrees(360)); p.Fill();
            p.BeginPath(); p.Arc(P(68, 41), 2.4f * s, Angle.Degrees(0), Angle.Degrees(360)); p.Fill();
            p.strokeColor = new Color32(0x20, 0x26, 0x33, 0xff); p.lineWidth = 1.6f * s;
            p.BeginPath(); p.MoveTo(P(32, 45)); p.BezierCurveTo(P(33, 52), P(38, 55), P(44, 54)); p.Stroke();
        }
    }

    /// <summary>Radar d'un profil (six axes de 0 à 20) : se déploie à l'affichage.</summary>
    public sealed class Radar : VisualElement
    {
        readonly double[] v; readonly string[] noms; readonly Color col; float k;

        public Radar(double[] valeurs, string[] axes, Color c, float taille)
        {
            v = valeurs; noms = axes; col = c; k = FondArene.Reduit ? 1 : 0;
            style.width = taille; style.height = taille; style.flexShrink = 0;
            generateVisualContent += Dessiner;
            for (int i = 0; i < axes.Length; i++)
            {
                float a = -Mathf.PI / 2 + i * 2 * Mathf.PI / axes.Length;
                var l = new Label(axes[i]); l.AddToClassList("radar-l"); l.pickingMode = PickingMode.Ignore;
                l.style.position = Position.Absolute; l.style.width = 110; l.style.unityTextAlign = TextAnchor.MiddleCenter;
                l.style.left = taille / 2 + Mathf.Cos(a) * taille * .47f - 55; l.style.top = taille / 2 + Mathf.Sin(a) * taille * .47f - 9;
                Add(l);
            }
            if (k < 1)
            {
                float t0 = -1;
                schedule.Execute(() => { if (t0 < 0) t0 = Time.unscaledTime; float q = Mathf.Min(1, (Time.unscaledTime - t0) / Anim.DUREE); k = 1 - Mathf.Pow(1 - q, 3); MarkDirtyRepaint(); }).Every(16).Until(() => k >= 1);
            }
        }

        void Dessiner(MeshGenerationContext mgc)
        {
            var r = contentRect; var c = r.center; float R = Mathf.Min(r.width, r.height) * .34f; var p = mgc.painter2D; int n = v.Length;
            Vector2 Pt(int i, float f) { float a = -Mathf.PI / 2 + i * 2 * Mathf.PI / n; return c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * R * f; }
            p.lineWidth = 1; p.strokeColor = new Color(1, 1, 1, .08f);
            foreach (var f in new[] { .25f, .5f, .75f, 1f }) { p.BeginPath(); p.MoveTo(Pt(0, f)); for (int i = 1; i < n; i++) p.LineTo(Pt(i, f)); p.ClosePath(); p.Stroke(); }
            for (int i = 0; i < n; i++) { p.BeginPath(); p.MoveTo(c); p.LineTo(Pt(i, 1)); p.Stroke(); }
            p.fillColor = Dessin.A(col, .28f); p.strokeColor = col; p.lineWidth = 2;
            p.BeginPath(); p.MoveTo(Pt(0, (float)v[0] / 20f * k)); for (int i = 1; i < n; i++) p.LineTo(Pt(i, (float)v[i] / 20f * k)); p.ClosePath(); p.Fill(); p.Stroke();
            p.fillColor = col;
            for (int i = 0; i < n; i++) { p.BeginPath(); p.Arc(Pt(i, (float)v[i] / 20f * k), 3, Angle.Degrees(0), Angle.Degrees(360)); p.Fill(); }
        }
    }
}
