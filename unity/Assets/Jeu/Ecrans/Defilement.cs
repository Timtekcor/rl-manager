using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Kickdrive.Ecrans
{
    /// <summary>
    /// Défilement signalé (jury 7 et 8, transversal n° 1 et 2 : « contenu coupé net sans fondu ni barre », « filet vertical sur le bord
    /// des cartes ») : calque posé sur toute la ScrollView verticale, au-dessus du contenu, qui dessine sur la ZONE VISIBLE :
    ///   - un fondu de 72 px vers la couleur du fond, opaque au bord, et un chevron ▼ quand il reste du contenu dessous ; un fondu en
    ///     haut quand on a défilé ;
    ///   - une barre fine (4 px) dans la marge droite de la ScrollView (ou dans une gouttière de 12 px réservée au contenu), seulement
    ///     quand au moins 24 px sont cachés ;
    /// et masque la barre horizontale native (jamais de barre de défilement brute à l'écran).
    /// Automatique : toute ScrollView verticale du panneau en reçoit un (surveillance légère toutes les 400 ms, donc aussi celles
    /// des fenêtres, tiroirs et listes reconstruites après un clic). À la main : Composants.Defilement(parent) ou FonduDefilement.Sur(sv).
    /// </summary>
    public sealed class FonduDefilement : VisualElement
    {
        // passe finition 9 (jury 8, transversal 1 et 2) : le fondu recouvrait une bande de 48 px à 94 % et se perdait sur des cartes
        // sombres ; la barre fine passait sur le bord droit des cartes (« filet » vertical à x = 1568, x = 1207 dans le Profil).
        // Maintenant : fondu de 72 px qui finit OPAQUE (la ligne coupée n'est jamais visible net), chevron ▼ centré tant qu'il reste
        // du contenu, barre de 4 px posée dans la marge de la zone (ou dans une gouttière réservée) et seulement sur une vraie zone
        // qui défile (au moins 24 px de contenu caché).
        const float HAUT = 72, BARRE = 4, GOUTTIERE = 12, CACHE_MIN = 24;
        readonly ScrollView sv;
        Color fond = new Color32(0x08, 0x0b, 0x11, 0xff);
        bool resteBas, resteHaut, deborde, barre, gouttiere;
        float pos, taille; // barre fine : position et taille relatives (0 à 1)
        Rect zone;         // zone visible (contentViewport) dans le repère de ce calque

        FonduDefilement(ScrollView sv)
        {
            this.sv = sv;
            AddToClassList("fondu-defil"); pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute; style.left = 0; style.right = 0; style.top = 0; style.bottom = 0;
            generateVisualContent += Dessiner;
            sv.verticalScroller.valueChanged += _ => Maj();
            sv.RegisterCallback<GeometryChangedEvent>(_ => { Fond(); Maj(); });
            sv.contentContainer.RegisterCallback<GeometryChangedEvent>(_ => Maj());
            sv.contentViewport.RegisterCallback<GeometryChangedEvent>(_ => Maj());
        }

        /// <summary>Pose le signal sur une ScrollView verticale (une seule fois) et masque sa barre horizontale. Rend la ScrollView.</summary>
        public static ScrollView Sur(ScrollView sv)
        {
            if (sv == null || sv.mode != ScrollViewMode.Vertical) return sv;
            if (sv.horizontalScrollerVisibility != ScrollerVisibility.Hidden) sv.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            // la barre fine dessinée ici remplace la barre native (jamais de barre brute à l'écran ; la molette et la manette défilent)
            if (sv.verticalScrollerVisibility != ScrollerVisibility.Hidden) sv.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            foreach (var c in sv.hierarchy.Children()) if (c is FonduDefilement) return sv;
            // calque posé sur TOUTE la ScrollView (au-dessus du contenu) : la barre peut ainsi se loger dans sa marge intérieure
            // (40 px pour une page) au lieu de passer sur le bord des cartes
            sv.hierarchy.Add(new FonduDefilement(sv));
            return sv;
        }

        /// <summary>
        /// Pose le signal sur chaque zone verticale sous <paramref name="racine"/>, puis surveille tout le panneau (une fois) : les
        /// zones créées plus tard (liste reconstruite, fenêtre, tiroir) le reçoivent aussi.
        /// </summary>
        public static void Poser(VisualElement racine)
        {
            if (racine == null) return;
            Tout(racine);
            var arbre = racine.panel?.visualTree;
            if (arbre != null && !surveilles.Contains(arbre))
            {
                surveilles.Add(arbre);
                arbre.schedule.Execute(() => Tout(arbre)).Every(400);
            }
        }

        static readonly HashSet<VisualElement> surveilles = new HashSet<VisualElement>();
        static void Tout(VisualElement racine) => racine.Query<ScrollView>().ForEach(sv => Sur(sv));

        /// <summary>Couleur du fond sur lequel la zone est posée : le premier fond opaque en remontant (la page, une carte, le tiroir).</summary>
        void Fond()
        {
            for (VisualElement e = sv; e != null; e = e.hierarchy.parent)
            {
                var c = e.resolvedStyle.backgroundColor;
                if (c.a > .85f) { if (c != fond) { fond = new Color(c.r, c.g, c.b, 1); MarkDirtyRepaint(); } return; }
            }
        }

        void Maj()
        {
            var vp = sv.contentViewport;
            float vue = vp.layout.height, tout = sv.contentContainer.layout.height, y = sv.scrollOffset.y;
            bool ok = !float.IsNaN(vue) && !float.IsNaN(tout) && vue > 1 && !float.IsNaN(layout.width);
            bool d = ok && tout > vue + 4;
            bool b = d && y < tout - vue - 4, h = d && y > 4;
            bool br = d && tout - vue >= CACHE_MIN;
            float t = d ? Mathf.Clamp01(vue / tout) : 0, p = d ? Mathf.Clamp01(y / Mathf.Max(1, tout - vue)) : 0;
            var z = ok ? this.WorldToLocal(vp.worldBound) : zone;
            if (float.IsNaN(z.width) || float.IsNaN(z.height)) z = new Rect(0, 0, layout.width, layout.height);
            // gouttière : si la zone n'a pas de marge à droite pour loger la barre, le contenu se pousse de 12 px (une fois)
            if (br && !gouttiere && layout.width - z.xMax < GOUTTIERE - 2)
            {
                gouttiere = true;
                var cc = sv.contentContainer;
                float pr = cc.resolvedStyle.paddingRight;
                cc.style.paddingRight = (float.IsNaN(pr) ? 0 : pr) + GOUTTIERE;
            }
            if (b == resteBas && h == resteHaut && d == deborde && br == barre && Mathf.Abs(t - taille) < .002f && Mathf.Abs(p - pos) < .002f
                && Mathf.Abs(z.x - zone.x) < .5f && Mathf.Abs(z.y - zone.y) < .5f && Mathf.Abs(z.width - zone.width) < .5f && Mathf.Abs(z.height - zone.height) < .5f) return;
            resteBas = b; resteHaut = h; deborde = d; barre = br; taille = t; pos = p; zone = z;
            MarkDirtyRepaint();
        }

        void Dessiner(MeshGenerationContext mgc)
        {
            float w = layout.width;
            if (float.IsNaN(w) || w < 1 || !deborde || zone.width < 1 || zone.height < 1) return;
            float hg = zone.height, f = Mathf.Min(HAUT, hg * .3f);
            if (resteBas)
            {
                // deux pentes : on devine encore le contenu en haut du fondu, puis le fond devient plein avant le bord (jamais de coupe nette)
                float y0 = zone.yMax - f;
                Degrade(mgc, y0, f * .55f, 0, .72f);
                Degrade(mgc, y0 + f * .55f, f * .3f, .72f, 1f);
                Degrade(mgc, y0 + f * .85f, f * .15f + .5f, 1f, 1f);
                // chevron ▼ centré : « il y a de la suite » (zones assez hautes seulement)
                if (hg >= 120) Chevron(mgc, zone.center.x, zone.yMax - 13, new Color(1, 1, 1, .55f));
            }
            if (resteHaut) { Degrade(mgc, zone.yMin, f * .45f, 1f, .7f); Degrade(mgc, zone.yMin + f * .45f, f * .35f, .7f, 0); }
            if (!barre) return;
            // barre fine : dans la marge à droite de la zone visible si elle existe (page : marge de 40 px), sinon dans la gouttière
            float place = w - zone.xMax;
            float x = place >= GOUTTIERE - 2 ? zone.xMax + Mathf.Min(14, place * .5f) - BARRE * .5f : zone.xMax - BARRE - 4;
            float haut = hg - 12, hb = Mathf.Max(28, haut * taille), yb = zone.yMin + 6 + (haut - hb) * pos;
            Rect(mgc, new Rect(x, yb, BARRE, hb), new Color(1, 1, 1, .34f));
        }

        void Degrade(MeshGenerationContext mgc, float y, float h, float aHaut, float aBas)
        {
            float x0 = zone.xMin, x1 = zone.xMax;
            var m = mgc.Allocate(4, 6);
            Color32 ch = new Color(fond.r, fond.g, fond.b, aHaut), cb = new Color(fond.r, fond.g, fond.b, aBas);
            m.SetNextVertex(new Vertex { position = new Vector3(x0, y, Vertex.nearZ), tint = ch });
            m.SetNextVertex(new Vertex { position = new Vector3(x1, y, Vertex.nearZ), tint = ch });
            m.SetNextVertex(new Vertex { position = new Vector3(x1, y + h, Vertex.nearZ), tint = cb });
            m.SetNextVertex(new Vertex { position = new Vector3(x0, y + h, Vertex.nearZ), tint = cb });
            m.SetNextIndex(0); m.SetNextIndex(1); m.SetNextIndex(2);
            m.SetNextIndex(0); m.SetNextIndex(2); m.SetNextIndex(3);
        }

        /// <summary>Chevron vers le bas (deux traits de 2 px), pointe en (cx, cy).</summary>
        static void Chevron(MeshGenerationContext mgc, float cx, float cy, Color c)
        {
            const float L = 7, E = 1.4f;
            Trait(mgc, new Vector2(cx - L, cy - L * .6f), new Vector2(cx, cy), E, c);
            Trait(mgc, new Vector2(cx, cy), new Vector2(cx + L, cy - L * .6f), E, c);
        }

        static void Trait(MeshGenerationContext mgc, Vector2 a, Vector2 b, float e, Color c)
        {
            var d = (b - a).normalized; var n = new Vector2(-d.y, d.x) * e;
            a -= d * e * .5f; b += d * e * .5f;
            // ordre des sommets dans le sens horaire (écran, y vers le bas), sinon le triangle n'est pas dessiné
            if ((b - a).x * (-n).y - (b - a).y * (-n).x < 0) n = -n;
            var m = mgc.Allocate(4, 6);
            Color32 k = c;
            m.SetNextVertex(new Vertex { position = new Vector3(a.x + n.x, a.y + n.y, Vertex.nearZ), tint = k });
            m.SetNextVertex(new Vertex { position = new Vector3(b.x + n.x, b.y + n.y, Vertex.nearZ), tint = k });
            m.SetNextVertex(new Vertex { position = new Vector3(b.x - n.x, b.y - n.y, Vertex.nearZ), tint = k });
            m.SetNextVertex(new Vertex { position = new Vector3(a.x - n.x, a.y - n.y, Vertex.nearZ), tint = k });
            m.SetNextIndex(0); m.SetNextIndex(1); m.SetNextIndex(2);
            m.SetNextIndex(0); m.SetNextIndex(2); m.SetNextIndex(3);
        }

        static void Rect(MeshGenerationContext mgc, Rect r, Color c)
        {
            var m = mgc.Allocate(4, 6);
            Color32 k = c;
            m.SetNextVertex(new Vertex { position = new Vector3(r.xMin, r.yMin, Vertex.nearZ), tint = k });
            m.SetNextVertex(new Vertex { position = new Vector3(r.xMax, r.yMin, Vertex.nearZ), tint = k });
            m.SetNextVertex(new Vertex { position = new Vector3(r.xMax, r.yMax, Vertex.nearZ), tint = k });
            m.SetNextVertex(new Vertex { position = new Vector3(r.xMin, r.yMax, Vertex.nearZ), tint = k });
            m.SetNextIndex(0); m.SetNextIndex(1); m.SetNextIndex(2);
            m.SetNextIndex(0); m.SetNextIndex(2); m.SetNextIndex(3);
        }
    }
}
