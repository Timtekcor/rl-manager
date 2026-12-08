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
        /// bouger rend false au bout de la liste : la flèche entre alors aussi dans l'écran, au lieu de ne rien faire (#385).
        /// </summary>
        public static void Liste(VisualElement racine, Func<int, bool> bouger)
        {
            // depuis un bouton de la page, la navigation d'UI Toolkit choisissait parfois la racine elle-même (elle peut prendre le focus et couvre
            // tout l'écran) : on choisit nous-mêmes le bouton le plus proche dans la direction, jamais la racine (#385)
            racine.RegisterCallback<NavigationMoveEvent>(e =>
            {
                if (e.target == racine || e.isPropagationStopped || !(e.target is VisualElement de) || de is TextField || de.GetFirstAncestorOfType<TextField>() != null) return;
                var b = Voisin(racine, de, e.direction);
                if (b == null) return;
                e.StopPropagation(); racine.focusController?.IgnoreEvent(e);
                b.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(b);
                b.Focus();
            }, TrickleDown.TrickleDown);
            racine.RegisterCallback<NavigationMoveEvent>(e =>
            {
                if (e.target != racine) return;
                var d = e.direction;
                bool vert = d == NavigationMoveEvent.Direction.Up || d == NavigationMoveEvent.Direction.Down;
                if (vert && bouger(d == NavigationMoveEvent.Direction.Up ? -1 : 1))
                {
                    e.StopPropagation(); racine.focusController?.IgnoreEvent(e);
                }
                else if (vert || d == NavigationMoveEvent.Direction.Left || d == NavigationMoveEvent.Direction.Right)
                {
                    var b = PremierBouton(racine);
                    if (b == null) return;
                    e.StopPropagation(); racine.focusController?.IgnoreEvent(e);
                    b.Focus();
                }
            }, TrickleDown.TrickleDown);
        }

        /// <summary>
        /// Sous-onglets (.seg) : gauche/droite passent au bouton voisin du même sélecteur, sans laisser la navigation spatiale
        /// partir ailleurs dans l'écran (Garage › Liste, Recrutement › Suivis, Compétition › Classement étaient inatteignables, #385).
        /// Appelé une fois par écran de la Régie (Regie.Entete).
        /// </summary>
        public static void Segments(VisualElement racine)
        {
            racine.RegisterCallback<NavigationMoveEvent>(e =>
            {
                if (!(e.target is Button b) || !b.ClassListContains("seg-b") || b.parent == null || !b.parent.ClassListContains("seg")) return;
                bool gauche = e.direction == NavigationMoveEvent.Direction.Left;
                if (!gauche && e.direction != NavigationMoveEvent.Direction.Right) return;
                var voisins = b.parent.Query<Button>().ToList().Where(x => x.parent == b.parent && x.enabledInHierarchy && x.canGrabFocus).ToList();
                int i = voisins.IndexOf(b) + (gauche ? -1 : 1);
                if (i < 0 || i >= voisins.Count) return; // au bout du sélecteur : navigation normale
                e.StopPropagation(); racine.focusController?.IgnoreEvent(e);
                voisins[i].Focus();
            }, TrickleDown.TrickleDown);
        }

        /// <summary>Le sous-onglet actif du premier sélecteur de la page (là où un joueur sans souris commence), ou null.</summary>
        public static Button SousOngletActif(VisualElement racine)
        {
            var page = racine.Query<ScrollView>().First() ?? racine;
            var seg = page.Query(className: "seg").First();
            return seg?.Query<Button>().ToList().FirstOrDefault(b => b.ClassListContains("on")) ?? seg?.Query<Button>().First();
        }

        /// <summary>Champ de texte : bas (flèche ou croix) en sort vers le bouton donné, haut vers celui du dessus s'il y en a un, au lieu de rester bloqué dans le champ.</summary>
        public static void SortieChamp(TextField champ, VisualElement bas, VisualElement haut = null)
        {
            champ.RegisterCallback<NavigationMoveEvent>(e =>
            {
                var vers = e.direction == NavigationMoveEvent.Direction.Down ? bas : e.direction == NavigationMoveEvent.Direction.Up ? haut : null;
                if (vers == null) return;
                e.StopPropagation(); champ.focusController?.IgnoreEvent(e);
                vers.Focus();
            }, TrickleDown.TrickleDown);
        }

        /// <summary>Donne le focus après l'arrivée à l'écran (Focus() avant que l'élément soit affiché ne fait rien).</summary>
        public static void FocusDiffere(VisualElement e, long ms = 50) => e.schedule.Execute(() => e.Focus()).StartingIn(ms);

        /// <summary>Le bouton visible le plus proche de « de » dans la direction donnée (écart sur l'axe + 2 × décalage sur l'autre axe), ou null.</summary>
        internal static Button Voisin(VisualElement racine, VisualElement de, NavigationMoveEvent.Direction d)
        {
            var c = de.worldBound.center; Button mieux = null; float best = float.MaxValue;
            foreach (var b in racine.Query<Button>().ToList())
            {
                if (b == de || !b.enabledInHierarchy || !b.canGrabFocus || b.resolvedStyle.display == DisplayStyle.None || b.worldBound.width <= 0) continue;
                var sv = b.GetFirstAncestorOfType<ScrollView>();
                if (sv != null && sv != de.GetFirstAncestorOfType<ScrollView>() && !sv.worldBound.Overlaps(b.worldBound)) continue; // caché dans une autre liste
                var v = b.worldBound.center - c;
                float av, at;
                if (d == NavigationMoveEvent.Direction.Up) { av = -v.y; at = v.x; }
                else if (d == NavigationMoveEvent.Direction.Down) { av = v.y; at = v.x; }
                else if (d == NavigationMoveEvent.Direction.Left) { av = -v.x; at = v.y; }
                else if (d == NavigationMoveEvent.Direction.Right) { av = v.x; at = v.y; }
                else return null;
                if (av < 4) continue;
                float score = av + 2 * Math.Abs(at);
                if (score < best) { best = score; mieux = b; }
            }
            return mieux;
        }

        static Button PremierBouton(VisualElement racine)
        {
            // d'abord le sous-onglet actif : gauche/droite y changent de vue (Segments)
            var so = SousOngletActif(racine);
            if (so != null && so.enabledInHierarchy && so.canGrabFocus) return so;
            // puis le premier bouton de la page sous l'en-tête (Messages : « Tout marquer lu » ou les filtres, d'où haut mène à l'en-tête)
            var page = racine.Query(className: "ecran").First() ?? racine.Query<ScrollView>().First() ?? racine;
            return page.Query<Button>().ToList().FirstOrDefault(b => b.enabledInHierarchy && b.canGrabFocus && b.resolvedStyle.display != DisplayStyle.None && b.worldBound.width > 0);
        }
    }
}
