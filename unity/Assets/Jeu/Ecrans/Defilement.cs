using UnityEngine;
using UnityEngine.UIElements;

namespace Kickdrive.Ecrans
{
    /// <summary>
    /// Passe AAA 3 (jury 2, point 9 et 13) : un contenu qui continue sous le bas d'une zone qui défile ne s'arrête plus net sur un
    /// bouton coupé (« Fiche complète », « Signer ») : un fondu vers la couleur du fond couvre les derniers pixels et annonce la suite ;
    /// il disparaît en bas de la liste. Posé sur toutes les zones verticales d'un écran quand il s'affiche (Jeu.Afficher).
    /// </summary>
    public sealed class FonduDefilement : VisualElement
    {
        const float HAUT = 56;
        readonly ScrollView sv;
        Color fond = new Color32(0x08, 0x0b, 0x11, 0xff);

        FonduDefilement(ScrollView sv)
        {
            this.sv = sv;
            AddToClassList("fondu-defil"); pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute; style.left = 0; style.right = 0; style.bottom = 0; style.height = HAUT;
            style.display = DisplayStyle.None;
            generateVisualContent += Dessiner;
            sv.verticalScroller.valueChanged += _ => Maj();
            sv.RegisterCallback<GeometryChangedEvent>(_ => { Fond(); Maj(); });
            sv.contentContainer.RegisterCallback<GeometryChangedEvent>(_ => Maj());
        }

        /// <summary>Pose un fondu au bas de chaque zone qui défile verticalement sous <paramref name="racine"/> (une seule fois par zone).</summary>
        public static void Poser(VisualElement racine)
        {
            if (racine == null) return;
            racine.Query<ScrollView>().ForEach(sv =>
            {
                if (sv.mode != ScrollViewMode.Vertical) return;
                foreach (var c in sv.hierarchy.Children()) if (c is FonduDefilement) return;
                sv.hierarchy.Add(new FonduDefilement(sv));
            });
        }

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
            float vue = sv.contentViewport.layout.height, tout = sv.contentContainer.layout.height;
            bool reste = !float.IsNaN(vue) && !float.IsNaN(tout) && tout > vue + 4 && sv.scrollOffset.y < tout - vue - 4;
            var d = reste ? DisplayStyle.Flex : DisplayStyle.None;
            if (style.display != d) style.display = d;
        }

        void Dessiner(MeshGenerationContext mgc)
        {
            var r = new Rect(0, 0, layout.width, layout.height);
            if (float.IsNaN(r.width) || r.width < 1 || r.height < 1) return;
            var m = mgc.Allocate(4, 6);
            Color32 haut = new Color(fond.r, fond.g, fond.b, 0), bas = new Color(fond.r, fond.g, fond.b, .94f);
            m.SetNextVertex(new Vertex { position = new Vector3(0, 0, Vertex.nearZ), tint = haut });
            m.SetNextVertex(new Vertex { position = new Vector3(r.width, 0, Vertex.nearZ), tint = haut });
            m.SetNextVertex(new Vertex { position = new Vector3(r.width, r.height, Vertex.nearZ), tint = bas });
            m.SetNextVertex(new Vertex { position = new Vector3(0, r.height, Vertex.nearZ), tint = bas });
            m.SetNextIndex(0); m.SetNextIndex(1); m.SetNextIndex(2);
            m.SetNextIndex(0); m.SetNextIndex(2); m.SetNextIndex(3);
        }
    }
}
