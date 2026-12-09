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

        /// <summary>Décale le contenu du voile sous la barre de navigation de l'écran (classe « entete »), avec 16 px d'air.</summary>
        public static void SousNav(VisualElement v)
        {
            if (v?.panel == null) return;
            VisualElement ent = null;
            v.panel.visualTree.Query(className: "entete").ForEach(e =>
            {
                if (ent == null && e.resolvedStyle.display != DisplayStyle.None && e.worldBound.height > 0 && !EstDans(e, v)) ent = e;
            });
            if (ent == null) return;
            float y = ent.worldBound.yMax - v.worldBound.y;
            if (float.IsNaN(y) || y < 0 || y > v.worldBound.height * .5f) return;
            bool tiroir = v.ClassListContains("fen-droite");
            float haut = tiroir ? y : y + 16, bas = tiroir ? 0 : 16;
            if (Math.Abs(v.resolvedStyle.paddingTop - haut) > .5f) v.style.paddingTop = haut;
            if (Math.Abs(v.resolvedStyle.paddingBottom - bas) > .5f) v.style.paddingBottom = bas;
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
