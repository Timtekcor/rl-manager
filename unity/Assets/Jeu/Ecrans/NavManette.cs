using System;
using System.Linq;
using UnityEngine.UIElements;

namespace Kickdrive.Ecrans
{
    /// <summary>
    /// Navigation sans souris (manette et flèches du clavier) sur les écrans à liste et dans les champs de texte.
    /// Trouvé par les testeurs simulés (#375) : au Garage, au Recrutement et aux Messages, la racine prend le focus pour que haut/bas changent
    /// la ligne choisie, mais rien ne permettait d'en sortir ; dans la création de carrière, un champ de texte gardait le focus.
    /// </summary>
    public static class NavManette
    {
        /// <summary>
        /// Écran à liste : quand la racine a le focus, haut/bas (flèches ou croix) choisissent la ligne précédente ou suivante,
        /// gauche/droite entrent dans l'écran (premier bouton de la page) pour atteindre ses boutons.
        /// </summary>
        public static void Liste(VisualElement racine, Action<int> bouger)
        {
            racine.RegisterCallback<NavigationMoveEvent>(e =>
            {
                if (e.target != racine) return;
                var d = e.direction;
                if (d == NavigationMoveEvent.Direction.Up || d == NavigationMoveEvent.Direction.Down)
                {
                    e.StopPropagation(); racine.focusController?.IgnoreEvent(e);
                    bouger(d == NavigationMoveEvent.Direction.Up ? -1 : 1);
                }
                else if (d == NavigationMoveEvent.Direction.Left || d == NavigationMoveEvent.Direction.Right)
                {
                    var b = PremierBouton(racine);
                    if (b == null) return;
                    e.StopPropagation(); racine.focusController?.IgnoreEvent(e);
                    b.Focus();
                }
            }, TrickleDown.TrickleDown);
        }

        /// <summary>Champ de texte : bas (flèche ou croix) en sort vers le bouton donné, au lieu de rester bloqué dans le champ.</summary>
        public static void SortieChamp(TextField champ, VisualElement bas)
        {
            champ.RegisterCallback<NavigationMoveEvent>(e =>
            {
                if (e.direction != NavigationMoveEvent.Direction.Down || bas == null) return;
                e.StopPropagation(); champ.focusController?.IgnoreEvent(e);
                bas.Focus();
            }, TrickleDown.TrickleDown);
        }

        /// <summary>Donne le focus après l'arrivée à l'écran (Focus() avant que l'élément soit affiché ne fait rien).</summary>
        public static void FocusDiffere(VisualElement e, long ms = 50) => e.schedule.Execute(() => e.Focus()).StartingIn(ms);

        static Button PremierBouton(VisualElement racine)
        {
            var page = racine.Query<ScrollView>().First() ?? racine;
            return page.Query<Button>().ToList().FirstOrDefault(b => b.enabledInHierarchy && b.canGrabFocus && b.resolvedStyle.display != DisplayStyle.None && b.worldBound.width > 0);
        }
    }
}
