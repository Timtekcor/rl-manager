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
            Fermer();
            rouvrir = refaire;
            voile = El("fen-voile");
            voile.RegisterCallback<PointerDownEvent>(e => { if (e.target == voile) Fermer(); });
            var box = El(voile, "fen-box");
            foreach (var c in classes) box.AddToClassList(c);
            var cq = Jeu.I.Calque; cq.Insert(Math.Max(0, cq.childCount - 1), voile); // sous la bulle d'info (dernier enfant)
            box.schedule.Execute(() => box.Q<Button>()?.Focus()).StartingIn(30);
            return box;
        }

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
