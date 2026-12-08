using System;
using Kickdrive.Coeur.Commun;
using UnityEngine.UIElements;

namespace Kickdrive.Ecrans
{
    /// <summary>Petits constructeurs d'éléments, pour écrire les écrans comme les gabarits du navigateur.</summary>
    public static class Ui
    {
        public static string T(string cle, params (string, object)[] v) => Langue.Tx(cle, v);

        public static VisualElement El(params string[] classes)
        {
            var e = new VisualElement();
            foreach (var c in classes) e.AddToClassList(c);
            return e;
        }

        public static VisualElement El(VisualElement parent, params string[] classes) { var e = El(classes); parent.Add(e); return e; }

        public static Label L(string texte, params string[] classes)
        {
            var l = new Label(texte);
            foreach (var c in classes) l.AddToClassList(c);
            return l;
        }

        public static Label L(VisualElement parent, string texte, params string[] classes) { var l = L(texte, classes); parent.Add(l); return l; }

        public static Button B(string texte, Action action, params string[] classes)
        {
            // petit son d'interface (SND.ui du navigateur) : valider pour un bouton principal, onglet pour un segment, clic sinon
            string son = Array.IndexOf(classes, "go") >= 0 ? "valider" : Array.IndexOf(classes, "seg-b") >= 0 || Array.IndexOf(classes, "rub") >= 0 ? "onglet" : "clic";
            var b = new Button(() => { Kickdrive.Spectacle.Sons.Ui(son); action?.Invoke(); }) { text = texte };
            b.RemoveFromClassList("unity-button");
            b.RemoveFromClassList("unity-text-element");
            foreach (var c in classes) b.AddToClassList(c);
            return b;
        }

        public static Button B(VisualElement parent, string texte, Action action, params string[] classes) { var b = B(texte, action, classes); parent.Add(b); return b; }

        public static VisualElement Sp(VisualElement parent) => El(parent, "sp");

        /// <summary>Classe de couleur d'une note (obc du navigateur).</summary>
        public static string Obc(int o) => o >= 85 ? "o1" : o >= 72 ? "o2" : "o3";

        public static Label Note(VisualElement parent, int o) { var l = L(parent, o.ToString(), "ovr", Obc(o)); return l; }
    }
}
