using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Kickdrive.Ecrans
{
    /// <summary>
    /// Icônes au trait du navigateur (ICON et ic() de js/ecrans/base.js : grille 24 × 24, trait 1,8, bouts et angles ronds, couleur du texte),
    /// dessinées à partir des mêmes tracés SVG (rendu <see cref="Svg"/>).
    /// </summary>
    public sealed class Icone : VisualElement
    {
        /// <summary>Tracés copiés de ICON (js/ecrans/base.js), clés des onglets (et opt, bouton « Visage » de la fiche) ; msg = mail.</summary>
        public static readonly Dictionary<string, string> ICON = new Dictionary<string, string>
        {
            ["home"] = "<path d=\"M3 11l9-8 9 8v9a1 1 0 0 1-1 1h-5v-6H9v6H4a1 1 0 0 1-1-1z\"/>",
            ["squad"] = "<circle cx=\"9\" cy=\"8\" r=\"3.5\"/><path d=\"M2.5 20c.8-3.6 3.4-5.5 6.5-5.5s5.7 1.9 6.5 5.5\"/><circle cx=\"17\" cy=\"9\" r=\"2.6\"/><path d=\"M16 14.6c2.6.2 4.6 1.9 5.4 5.4\"/>",
            ["tac"] = "<rect x=\"4\" y=\"3\" width=\"16\" height=\"18\" rx=\"2\"/><path d=\"M9 3v3h6V3M8 11h8M8 15h5\"/>",
            ["train"] = "<path d=\"M6.5 6.5v11M17.5 6.5v11M3.5 9v6M20.5 9v6M6.5 12h11\"/>",
            ["rec"] = "<circle cx=\"11\" cy=\"11\" r=\"6.5\"/><path d=\"M16 16l5 5\"/>",
            ["staff"] = "<rect x=\"3\" y=\"7\" width=\"18\" height=\"13\" rx=\"2\"/><path d=\"M8 7V5a2 2 0 0 1 2-2h4a2 2 0 0 1 2 2v2M3 13h18\"/>",
            ["comp"] = "<path d=\"M7 4h10v5a5 5 0 0 1-10 0z\"/><path d=\"M7 6H4v2a3 3 0 0 0 3 3M17 6h3v2a3 3 0 0 1-3 3M12 14v4M8 21h8\"/>",
            ["fin"] = "<circle cx=\"12\" cy=\"12\" r=\"8.5\"/><path d=\"M15 8.5c-.8-.7-1.8-1-3-1-2 0-3.3 1-3.3 2.4 0 3.3 6.6 1.7 6.6 5 0 1.4-1.4 2.6-3.3 2.6-1.3 0-2.6-.4-3.3-1.2M12 5.5v13\"/>",
            ["world"] = "<circle cx=\"12\" cy=\"12\" r=\"8.5\"/><path d=\"M3.5 12h17M12 3.5c2.5 2.6 3.5 5.4 3.5 8.5s-1 5.9-3.5 8.5c-2.5-2.6-3.5-5.4-3.5-8.5s1-5.9 3.5-8.5z\"/>",
            ["opt"] = "<path d=\"M5 4h11l3 3v13H5z\"/><path d=\"M8 4v5h7V4M8 20v-6h8v6\"/>",
            ["msg"] = "<rect x=\"3\" y=\"5\" width=\"18\" height=\"14\" rx=\"2\"/><path d=\"M3 7l9 6 9-6\"/>",
        };

        readonly string svg;

        public Icone(string cle, float taille = 18)
        {
            ICON.TryGetValue(cle, out svg);
            AddToClassList("icone");
            pickingMode = PickingMode.Ignore;
            style.width = taille; style.height = taille; style.flexShrink = 0;
            generateVisualContent += Dessiner;
            // la couleur suit celle du bouton (survol, onglet actif)
            RegisterCallback<CustomStyleResolvedEvent>(_ => MarkDirtyRepaint());
        }

        void Dessiner(MeshGenerationContext mgc)
        {
            if (svg == null) return;
            var r = contentRect; float k = Mathf.Min(r.width, r.height) / 24f;
            if (k <= 0) return;
            var e = Svg.Etat.Defaut(k); e.Fond = null; e.Trait = resolvedStyle.color; e.Largeur = 1.8f; e.Rond = true;
            Svg.Dessiner(mgc.painter2D, svg, e);
        }
    }
}
