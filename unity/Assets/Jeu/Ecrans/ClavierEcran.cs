using System.Collections.Generic;
using Kickdrive.Coeur.Commun;
using UnityEngine.UIElements;
using static Kickdrive.Ecrans.Ui;

namespace Kickdrive.Ecrans
{
    /// <summary>
    /// Clavier à l'écran pour la manette : A sur un champ de texte l'ouvre (Jeu.Update). Les touches se choisissent à la croix et se
    /// tapent avec A ; X espace, Y efface, Start ou « OK » valide, B ferme en gardant le texte. Disposition AZERTY en français,
    /// QWERTY en anglais. Seul moyen de taper le nom du manager ou du club sans clavier (blocage du testeur manette, #375).
    /// </summary>
    public static class ClavierEcran
    {
        static VisualElement voile;
        static TextField champ;
        static Label apercu;
        static bool maj = true;
        static readonly List<Button> lettres = new List<Button>();

        public static bool Ouvert => voile?.parent != null;

        static string[] Rangees() => Langue.Code == "en"
            ? new[] { "1234567890", "QWERTYUIOP", "ASDFGHJKL'", "ZXCVBNM-._" }
            : new[] { "1234567890", "AZERTYUIOP", "QSDFGHJKLM", "WXCVBN'-.é", "èàçêëïôù_" };

        public static void Ouvrir(TextField f)
        {
            if (f == null) return;
            Fermer(false);
            champ = f; maj = string.IsNullOrEmpty(f.value);
            voile = El("fen-voile", "kb-voile");
            var box = El(voile, "fen-box", "kb-box");
            L(box, T("u.kb.titre"), "b-surtitre");
            apercu = L(box, "", "kb-apercu");
            lettres.Clear();
            Button premier = null;
            foreach (var r in Rangees())
            {
                var l = El(box, "ligne", "kb-rang");
                foreach (char c in r)
                {
                    var b = B(l, "", null, "btn", "g", "kb-t"); char k = c;
                    b.clicked += () => Taper(k);
                    b.userData = c; lettres.Add(b); premier ??= b;
                }
            }
            var bas = El(box, "ligne", "kb-rang");
            B(bas, T("u.kb.maj"), () => { maj = !maj; Majuscules(); }, "btn", "g", "kb-t", "kb-l");
            B(bas, T("u.kb.espace"), () => Taper(' '), "btn", "g", "kb-t", "kb-esp");
            B(bas, T("u.kb.effacer"), Effacer, "btn", "g", "kb-t", "kb-l");
            B(bas, T("u.kb.ok"), () => Fermer(true), "btn", "kb-t", "kb-l", "kb-ok");
            L(box, T("u.kb.aide"), "tiny", "kb-aide");
            // la croix reste dans le clavier (sinon la navigation spatiale part vers l'écran du dessous)
            voile.RegisterCallback<NavigationMoveEvent>(e =>
            {
                if (!(e.target is VisualElement de)) return;
                var b = NavManette.Voisin(voile, de, e.direction);
                e.StopPropagation(); voile.focusController?.IgnoreEvent(e);
                b?.Focus();
            }, TrickleDown.TrickleDown);
            var cq = Jeu.I.Calque; cq.Insert(System.Math.Max(0, cq.childCount - 1), voile);
            Majuscules(); Apercu();
            NavManette.FocusDiffere(premier);
        }

        static void Majuscules()
        {
            foreach (var b in lettres) { char c = (char)b.userData; b.text = (maj ? char.ToUpperInvariant(c) : char.ToLowerInvariant(c)).ToString(); }
        }

        static void Apercu() { if (apercu != null) apercu.text = (champ?.value ?? "") + "▏"; }

        /// <summary>Ajoute un caractère (dans la limite du champ) ; la majuscule ne vaut que pour la lettre suivante, comme sur une console.</summary>
        public static void Taper(char c)
        {
            if (champ == null) return;
            string v = champ.value ?? "";
            if (champ.maxLength > 0 && v.Length >= champ.maxLength) return;
            if (char.IsLetter(c)) c = maj ? char.ToUpperInvariant(c) : char.ToLowerInvariant(c);
            champ.value = v + c;
            if (maj && char.IsLetter(c)) { maj = false; Majuscules(); }
            if (c == ' ' || c == '-') { maj = true; Majuscules(); }
            Apercu();
        }

        public static void Effacer()
        {
            if (champ == null || string.IsNullOrEmpty(champ.value)) return;
            champ.value = champ.value.Substring(0, champ.value.Length - 1);
            Apercu();
        }

        /// <summary>Ferme le clavier ; le texte tapé reste dans le champ, qui reprend le focus.</summary>
        public static void Fermer(bool rendreFocus = true)
        {
            var f = champ;
            voile?.RemoveFromHierarchy(); voile = null; champ = null; apercu = null; lettres.Clear();
            if (rendreFocus && f?.panel != null) NavManette.FocusDiffere(f);
        }
    }
}
