using System;
using Kickdrive.Coeur.Commun;
using UnityEngine.UIElements;

namespace Kickdrive.Ecrans
{
    /// <summary>Petits constructeurs d'éléments, pour écrire les écrans comme les gabarits du navigateur.</summary>
    public static class Ui
    {
        /// <summary>Texte affiché (formats de jeu en « 2v2 », point décimal en anglais : voir Langue.Affiche).</summary>
        public static string T(string cle, params (string, object)[] v) => Langue.Affiche(Langue.Tx(cle, v));

        public static VisualElement El(params string[] classes)
        {
            var e = new VisualElement();
            foreach (var c in classes) e.AddToClassList(c);
            // système de design : profondeur (liseré, dégradé, ombre) des cartes, verres et fenêtres (Composants.cs, Profondeur)
            int n = Profondeur.Niveau(classes); if (n > 0) Profondeur.Poser(e, n);
            return e;

        }

        public static VisualElement El(VisualElement parent, params string[] classes) { var e = El(classes); parent.Add(e); return e; }

        /// <summary>
        /// Typographie française à l'affichage : espace insécable avant ? ! : ; et » et après «, pour que la ponctuation ne parte pas
        /// seule à la ligne. Seulement pour l'écran (les textes du cœur et la sauvegarde gardent leurs espaces ordinaires).
        /// </summary>
        public static string Typo(string s)
        {
            s = Langue.Affiche(s);
            if (string.IsNullOrEmpty(s) || s.IndexOf(' ') < 0) return s;
            // système de design (jury 5 : « 22 / ans ») : un nombre ne se sépare jamais de son unité (« 22 ans », « 46,5 k€ », « 3 pts »)
            s = NombreUnite.Replace(s, "$1 ");
            if (Langue.Code != "fr") return s;

            return InsecAvant.Replace(s, "\u00A0$1").Replace("« ", "«\u00A0");
        }
        static readonly System.Text.RegularExpressions.Regex NombreUnite = new System.Text.RegularExpressions.Regex(@"(\d) (?=[\p{L}€%$])");
        static readonly System.Text.RegularExpressions.Regex InsecAvant
 = new System.Text.RegularExpressions.Regex(@"(?<=\S) ([?!:;»])");

        public static Label L(string texte, params string[] classes)
        {
            var l = new Label(Typo(texte));
            foreach (var c in classes) l.AddToClassList(c);
            return l;
        }

        public static Label L(VisualElement parent, string texte, params string[] classes) { var l = L(texte, classes); parent.Add(l); return l; }

        public static Button B(string texte, Action action, params string[] classes)
        {
            // petit son d'interface (SND.ui du navigateur) : valider pour un bouton principal, onglet pour un segment, clic sinon
            string son = Array.IndexOf(classes, "go") >= 0 ? "valider" : Array.IndexOf(classes, "seg-b") >= 0 || Array.IndexOf(classes, "rub") >= 0 ? "onglet" : "clic";
            var b = new Button(() => { Kickdrive.Spectacle.Sons.Ui(son); action?.Invoke(); }) { text = Langue.Affiche(texte) };
            b.RemoveFromClassList("unity-button");
            b.RemoveFromClassList("unity-text-element");
            foreach (var c in classes) b.AddToClassList(c);
            b.RegisterCallback(Survol); // P26 : petit son au survol (limité par Sons : pas de rafale sur une liste)
            return b;
        }

        /// <summary>Son de survol d'un bouton actif (délégué unique : aucune allocation par bouton).</summary>
        static readonly EventCallback<PointerEnterEvent> Survol = e => { if (e.currentTarget is VisualElement v && v.enabledInHierarchy) Kickdrive.Spectacle.Sons.Ui("survol"); };

        public static Button B(VisualElement parent, string texte, Action action, params string[] classes) { var b = B(texte, action, classes); parent.Add(b); return b; }

        public static VisualElement Sp(VisualElement parent) => El(parent, "sp");

        /// <summary>Classe de couleur d'une note (obc du navigateur).</summary>
        public static string Obc(int o) => o >= 85 ? "o1" : o >= 72 ? "o2" : "o3";

        public static Label Note(VisualElement parent, int o) { var l = L(parent, o.ToString(), "ovr", Obc(o)); return l; }

        /// <summary>
        /// Passe AAA 3 : échelle fixe des notes de match (sur 10), la même partout (tableaux des joueurs, homme du match) :
        /// 8 et plus or, 7 et plus vert, 5,5 et plus neutre, en dessous rouge. Même logique que les niveaux (Obc) : or l'élite,
        /// vert le bon, neutre le reste ; le bleu reste la couleur de votre équipe, jamais celle d'une note.
        /// </summary>
        public static string ClasseNote(double note) => note >= 8 ? "n-top" : note >= 7 ? "n-bon" : note >= 5.5 ? "n-moy" : "n-faible";

        /// <summary>Colore une note de match selon l'échelle fixe (ClasseNote).</summary>
        public static Label NoteMatch(Label l, double note)
        {
            foreach (var c in new[] { "n-top", "n-bon", "n-moy", "n-faible", "good", "bad" }) l.RemoveFromClassList(c);
            l.AddToClassList("note-m"); l.AddToClassList(ClasseNote(note)); return l;
        }
    }
}
