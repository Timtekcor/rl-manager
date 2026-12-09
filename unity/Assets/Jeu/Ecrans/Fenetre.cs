using System;
using UnityEngine.UIElements;
using static Kickdrive.Ecrans.Ui;

namespace Kickdrive.Ecrans
{
    /// <summary>
    /// Fenêtre par-dessus l'écran (modal() de js/ecrans/fenetres.js) : fiche joueur, profil, confirmation d'achat.
    /// Un clic sur le voile, Échap ou B la ferment ; changer d'écran aussi. Le focus va au premier bouton de la fenêtre.
    /// </summary>
    public static class Fenetre
    {
        static VisualElement voile;
        static Action rouvrir;

        public static bool Ouverte => voile?.parent != null;

        /// <summary>Ouvre une fenêtre vide et renvoie sa boîte ; <paramref name="refaire"/> la reconstruit après un clic qui change l'état.</summary>
        public static VisualElement Ouvrir(Action refaire = null, params string[] classes)
        {
            bool deja = Ouverte; // reconstruite après un clic : pas de nouvelle entrée
            Fermer();
            rouvrir = refaire;
            voile = El("fen-voile");
            voile.RegisterCallback<PointerDownEvent>(e => { if (e.target == voile) Fermer(); });
            // jury 8 (transversal 5) : voile à 50 % perçu (l'écran du dessous restait lisible) et fenêtre sur la barre de navigation.
            // Le panneau mélange les couleurs en espace linéaire : 0,84 d'opacité ne donnait qu'environ 55 % d'assombrissement à
            // l'œil ; 0,965 donne environ 85 %. Le même voile pour toutes les fenêtres (les classes d'écran ne l'allègent plus).
            voile.style.backgroundColor = new UnityEngine.Color(4 / 255f, 6 / 255f, 10 / 255f, VOILE);
            // la fenêtre se pose SOUS la barre de navigation (le voile la couvre, la fenêtre ne la chevauche jamais)
            var vv = voile; vv.RegisterCallback<GeometryChangedEvent>(_ => SousNav(vv));
            var box = El(voile, "fen-box");
            foreach (var c in classes) box.AddToClassList(c);
            var cq = Jeu.I.Calque; cq.Insert(Math.Max(0, cq.childCount - 1), voile); // sous la bulle d'info (dernier enfant)
            box.schedule.Execute(() => box.Q<Button>()?.Focus()).StartingIn(30);
            // P26 : entrée en fondu, la boîte monte de quelques pixels et grandit à peine (200 ms, Theme/Interface.uss)
            if (!deja && !FondArene.Reduit) { var v = voile; v.AddToClassList("fen-entree"); v.schedule.Execute(() => v.AddToClassList("vu")).StartingIn(16); }
            return box;
        }

        /// <summary>Opacité du voile des fenêtres (espace linéaire : 0,965 ≈ 85 % d'assombrissement perçu).</summary>
        public const float VOILE = .965f;

        /// <summary>Opacité du voile derrière un tiroir latéral (espace linéaire : 0,55 ≈ 30 % d'assombrissement perçu).</summary>
        public const float VOILE_TIROIR = .62f; // jury 10 (transversal 3) : le dessous restait à pleine luminosité à .55

        /// <summary>
        /// Décale le contenu du voile sous la barre de navigation de l'écran (classe « entete »), avec 16 px d'air.
        /// Tiroir latéral (classe « fen-droite ») : il commence SOUS toute la navigation, fil d'Ariane et sous-onglets compris (classe
        /// « sous », mesure réelle) : jury 9 (transversal n° 3), il recouvrait la ligne « ÉQUIPE · ACADÉMIE » dès y = 88. Le voile y est
        /// plus léger : le tableau de l'écran reste lisible à gauche du tiroir.
        /// </summary>
        public static void SousNav(VisualElement v)
        {
            if (v?.panel == null) return;
            var ent = Barre(v, "entete");
            if (ent == null) return;
            float y = ent.worldBound.yMax - v.worldBound.y;
            if (float.IsNaN(y) || y < 0 || y > v.worldBound.height * .5f) return;
            bool tiroir = v.ClassListContains("fen-droite");
            float haut = tiroir ? y : y + 16, bas = tiroir ? 0 : 16;
            if (Math.Abs(v.resolvedStyle.paddingTop - haut) > .5f) v.style.paddingTop = haut;
            if (Math.Abs(v.resolvedStyle.paddingBottom - bas) > .5f) v.style.paddingBottom = bas;
            if (!tiroir) return;
            // la boîte (seul enfant du voile) descend sous la ligne des sous-onglets ; la marge s'ajoute au padding du voile (posé
            // aussi par Eb.Tiroir à la hauteur de l'en-tête : les deux mesures restent d'accord, rien ne se renvoie la balle)
            var sous = Barre(v, "sous");
            float extra = 0;
            if (sous != null)
            {
                float ys = sous.worldBound.yMax - ent.worldBound.yMax;
                if (!float.IsNaN(ys) && ys > 0 && ys < 120) extra = ys;
            }
            var voileCoul = new UnityEngine.Color(4 / 255f, 6 / 255f, 10 / 255f, VOILE_TIROIR);
            if (v.style.backgroundColor.value != voileCoul) v.style.backgroundColor = voileCoul;
            // jury 10 (transversal 3) : bord gauche du tiroir sans ombre : une ombre portée de 24 px (40 % au bord) dessinée sur le
            // voile, collée au bord gauche de la boîte (pas de box-shadow en UI Toolkit)
            if (!v.ClassListContains("ds-ombre-tiroir"))
            {
                v.AddToClassList("ds-ombre-tiroir");
                v.generateVisualContent += mgc =>
                {
                    foreach (var b in v.Children())
                    {
                        if (!b.ClassListContains("fen-box")) continue;
                        var l = b.layout; if (float.IsNaN(l.width) || l.width < 2) continue;
                        var noir = new UnityEngine.Color(0, 0, 0, 0);
                        Dessin.Degrade(mgc, new UnityEngine.Rect(l.xMin - 24, l.yMin, 24, l.height), noir, Dessin.A(noir, .4f), Dessin.A(noir, .4f), noir);
                    }
                };
                foreach (var b in v.Children()) b.RegisterCallback<GeometryChangedEvent>(_ => v.MarkDirtyRepaint());
            }
            foreach (var box in v.Children())
            {
                if (!box.ClassListContains("fen-box")) continue;
                if (Math.Abs(box.resolvedStyle.marginTop - extra) > .5f) box.style.marginTop = extra;
                // hauteur : le reste de la page sous la navigation (jamais plus : pas de débordement sous l'écran)
                box.style.flexGrow = 1; box.style.flexShrink = 1; box.style.maxHeight = StyleKeyword.None;
                if (box.style.height.keyword != StyleKeyword.Auto) box.style.height = StyleKeyword.Auto;
            }
        }

        /// <summary>Premier élément visible de la classe donnée hors du voile (barre de navigation de l'écran courant).</summary>
        static VisualElement Barre(VisualElement v, string classe)
        {
            VisualElement r = null;
            v.panel.visualTree.Query(className: classe).ForEach(e =>
            {
                if (r == null && e.resolvedStyle.display != DisplayStyle.None && e.worldBound.height > 0 && !EstDans(e, v)) r = e;
            });
            return r;
        }

        static bool EstDans(VisualElement e, VisualElement p) { for (var x = e; x != null; x = x.hierarchy.parent) if (x == p) return true; return false; }

        /// <summary>Reconstruit la fenêtre ouverte (après un clic qui change l'état).</summary>
        public static void Refaire() { var r = rouvrir; if (r != null && Ouverte) r(); }

        public static void Fermer()
        {
            voile?.RemoveFromHierarchy();
            voile = null; rouvrir = null;
        }

        /// <summary>En-tête de fenêtre : titre et bouton Fermer.</summary>
        public static VisualElement Tete(VisualElement box, string titre)
        {
            var t = El(box, "ligne", "fen-tete");
            L(t, titre, "titre-2").style.flexGrow = 1;
            B(t, T("fen.fermer"), Fermer, "btn", "g", "s");
            return t;
        }
    }
}
