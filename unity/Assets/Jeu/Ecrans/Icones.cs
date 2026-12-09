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
            // P12 : fil Flux, j'aime, partages, micro de conférence de presse
            ["journal"] = "<path d=\"M4 5h13v14H6a2 2 0 0 1-2-2z\"/><path d=\"M17 9h3v8a2 2 0 0 1-2 2\"/><path d=\"M7 8h7M7 11h7M7 14h4\"/>",   // passe finition 8 : rédaction (journal plié)
            ["duel"] = "<path d=\"M3 8h10M10 5l3 3-3 3\"/><path d=\"M21 16H11M14 13l-3 3 3 3\"/>",   // passe finition 8 : rivalité (deux flèches face à face)
            ["flux"] = "<path d=\"M4 5h16v11H9l-5 4z\"/><path d=\"M8 9h8M8 12h5\"/>",
            ["jaime"] = "<path d=\"M12 20s-7-4.4-9-9.2C1.8 7.6 3.8 4.5 7 4.5c2 0 3.4 1.1 5 3 1.6-1.9 3-3 5-3 3.2 0 5.2 3.1 4 6.3C19 15.6 12 20 12 20z\"/>",
            ["partage"] = "<path d=\"M4 9l3-3 3 3M7 6v9a2 2 0 0 0 2 2h6M20 15l-3 3-3-3M17 18V9a2 2 0 0 0-2-2H9\"/>",
            // lot C : académie (toque), carrière (porte-documents), commercial (poignée de main stylisée), histoire (laurier)
            ["acad"] = "<path d=\"M2.5 9L12 4.5 21.5 9 12 13.5z\"/><path d=\"M6.5 11v4.5c1.5 1.5 3.4 2.2 5.5 2.2s4-.7 5.5-2.2V11M21.5 9v5\"/>",
            ["carr"] = "<rect x=\"3\" y=\"7.5\" width=\"18\" height=\"12\" rx=\"2\"/><path d=\"M9 7.5V5.5a1.5 1.5 0 0 1 1.5-1.5h3A1.5 1.5 0 0 1 15 5.5v2M3 12.5h18M12 11.5v2\"/>",
            ["com"] = "<path d=\"M3 11l4-4 4 2 3-2 7 5M7 7l-4 4 5 5 2-1 3 2 4-3M10 15l2-2M12 17l2-2\"/>",
            ["hist"] = "<path d=\"M12 20V9M8 20h8M12 9a4 4 0 0 1 4-4M12 9a4 4 0 0 0-4-4M6 14c-2-1-3-3-3-5M18 14c2-1 3-3 3-5M7 17c-2 0-3.5-1-4.5-2.5M17 17c2 0 3.5-1 4.5-2.5\"/>",
            // accueil (refonte AAA) : multijoueur (« VS »), profil, réglages (curseurs), défis (médaille), éditeur (crayon)
            ["versus"] = "<path d=\"M2.5 6.5l4 11 4-11\"/><path d=\"M21 8c-.8-1-2-1.5-3.4-1.5-1.8 0-3.1 1-3.1 2.4 0 3.2 6.6 1.8 6.6 5.2 0 1.5-1.4 2.4-3.3 2.4-1.5 0-2.8-.5-3.6-1.5\"/>",
            ["profil"] = "<circle cx=\"12\" cy=\"8\" r=\"4\"/><path d=\"M4 20.5c1-4.2 4.2-6.5 8-6.5s7 2.3 8 6.5\"/>",
            ["reglages"] = "<path d=\"M4 6h9M17 6h3M4 12h3M11 12h9M4 18h11M19 18h1\"/><circle cx=\"15\" cy=\"6\" r=\"2\"/><circle cx=\"9\" cy=\"12\" r=\"2\"/><circle cx=\"17\" cy=\"18\" r=\"2\"/>",
            ["defi"] = "<path d=\"M7.5 3h3l2.5 6M16.5 3h-3l-1.2 3\"/><circle cx=\"12\" cy=\"15\" r=\"6\"/><path d=\"M12 12v6M9.5 14.5L12 12\"/>",
            ["crayon"] = "<path d=\"M4 20l1.2-4.4L15.8 5a2 2 0 0 1 2.8 0l.4.4a2 2 0 0 1 0 2.8L8.4 18.8z\"/><path d=\"M14 7l3 3M4 20h16\"/>",
            // match en direct : capture d'écran (appareil photo)
            ["photo"] = "<rect x=\"3\" y=\"7\" width=\"18\" height=\"13\" rx=\"2\"/><path d=\"M8.5 7l1.5-3h4l1.5 3\"/><circle cx=\"12\" cy=\"13.5\" r=\"3.5\"/>",
            ["micro"] = "<rect x=\"9\" y=\"3\" width=\"6\" height=\"11\" rx=\"3\"/><path d=\"M5.5 11a6.5 6.5 0 0 0 13 0M12 17.5V21M8.5 21h7\"/>",
            // jury 4 : pictogrammes des consignes du direct (tiroir) : consignes individuelles, niveaux (1 à 3 barres), styles d'attaque
            ["c-libre"] = "<circle cx=\"12\" cy=\"12\" r=\"2.5\"/><path d=\"M12 3v4M12 17v4M3 12h4M17 12h4M10 5l2-2 2 2M10 19l2 2 2-2M5 10l-2 2 2 2M19 10l2 2-2 2\"/>",
            ["c-att"] = "<path d=\"M12 20V5M6 11l6-6 6 6M4 21h16\"/>",
            ["c-def"] = "<path d=\"M12 3l7 3v5c0 4.5-3 8-7 10-4-2-7-5.5-7-10V6z\"/>",
            ["c-demo"] = "<path d=\"M13 2L5 13h6l-1 9 8-11h-6z\"/>",
            ["c-rec"] = "<path d=\"M4 10v4h3l7 4V6l-7 4zM18 9a4 4 0 0 1 0 6M20.5 7a7 7 0 0 1 0 10\"/>",
            ["niv0"] = "<path d=\"M6 20v-5\"/><path d=\"M12 20v-1M18 20v-1\"/>",
            ["niv1"] = "<path d=\"M6 20v-5M12 20v-9\"/><path d=\"M18 20v-1\"/>",
            ["niv2"] = "<path d=\"M6 20v-5M12 20v-9M18 20v-14\"/>",
            ["s-pass"] = "<circle cx=\"5\" cy=\"18\" r=\"2\"/><circle cx=\"12\" cy=\"6\" r=\"2\"/><circle cx=\"19\" cy=\"18\" r=\"2\"/><path d=\"M6.5 16l4.5-8M13 8l4.5 8\"/>",
            ["s-solo"] = "<circle cx=\"6\" cy=\"18\" r=\"2\"/><path d=\"M7.5 16.5c3-1 2-6 5-7s4 2 6.5-4M16 5.5h3.5V9\"/>",
            ["s-mix"] = "<path d=\"M4 8h12l-3-3M20 16H8l3 3\"/>",
            ["s-aer"] = "<path d=\"M4 20c2-9 5-12 8-12s6 3 8 12\"/><circle cx=\"12\" cy=\"5\" r=\"2\"/>",
            ["s-long"] = "<circle cx=\"5\" cy=\"18\" r=\"2\"/><path d=\"M7 16L19 5M14 5h5v5\"/>",
            // système de design (Composants) : désactivé, état vide, non observé, information
            ["cadenas"] = "<rect x=\"5\" y=\"11\" width=\"14\" height=\"10\" rx=\"2\"/><path d=\"M8 11V8a4 4 0 0 1 8 0v3M12 15v2\"/>",
            ["vide"] = "<path d=\"M3 13l3-8h12l3 8v6a1 1 0 0 1-1 1H4a1 1 0 0 1-1-1z\"/><path d=\"M3 13h5l1.5 3h5L16 13h5\"/>",
            ["oeil-barre"] = "<path d=\"M2.5 12S6 5.5 12 5.5 21.5 12 21.5 12 18 18.5 12 18.5 2.5 12 2.5 12z\"/><circle cx=\"12\" cy=\"12\" r=\"3\"/><path d=\"M4 20L20 4\"/>",
            ["info"] = "<circle cx=\"12\" cy=\"12\" r=\"8.5\"/><path d=\"M12 11v6M12 7.5v.5\"/>",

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
