using System;
using UnityEngine;
using UnityEngine.UIElements;
using static Kickdrive.Ecrans.Ui;

namespace Kickdrive.Ecrans
{
    /// <summary>
    /// Passe 7 (finition, expert C) : petits outils propres aux écrans Saison/Club et à l'habillage du match (styles dans
    /// Theme/EcransC.uss, préfixe ec-). Pas dans Composants.cs (fichier commun).
    /// </summary>
    public static class EcC
    {
        /* ---------- couleurs de camp ---------- */
        // RÈGLE DU MATCH (passe 7) : sur le terrain, les voitures de gauche jouent en bleu, celles de droite en orange. Dans tout
        // l'habillage du match et les écrans d'après-match, barres, liserés et chiffres prennent la couleur du CAMP ; l'écusson du
        // club reste tel quel à côté, jamais sa couleur pour une barre ou un chiffre. Même bleu et même orange que la plaque de
        // score et les jauges de boost (Diffusion.uss, Direct.uss : #3d8cff, #ff9233 ; textes clairs #9cc6ff, #ffc184).
        public static readonly Color Bleu = new Color32(0x3d, 0x8c, 0xff, 0xff), Orange = new Color32(0xff, 0x92, 0x33, 0xff);
        public static readonly Color BleuT = new Color32(0x9c, 0xc6, 0xff, 0xff), OrangeT = new Color32(0xff, 0xc1, 0x84, 0xff);
        public const string BleuHex = "#3d8cff", OrangeHex = "#ff9233";

        /// <summary>Couleur du camp : 0 = bleu (gauche, le club du joueur en carrière), 1 = orange (droite).</summary>
        public static Color Camp(int camp) => camp == 1 ? Orange : Bleu;
        /// <summary>Couleur de texte du camp (chiffres sur fond sombre, contraste ≥ 7:1).</summary>
        public static Color CampTexte(int camp) => camp == 1 ? OrangeT : BleuT;
        public static string CampHex(int camp) => camp == 1 ? OrangeHex : BleuHex;

        /* ---------- boutons sur une ligne ---------- */

        /// <summary>
        /// Bouton dont le libellé est une étiquette enfant (ec-bt-t, sur une ligne) : sa largeur suit toujours son texte, même quand
        /// Composants.Desactiver lui ajoute un cadenas (un bouton qui a des enfants n'est plus mesuré sur son propre texte : il
        /// s'écrasait en colonne, « Ac / ha / t »). flex-shrink 0, jamais de retour à la ligne.
        /// </summary>
        public static Button Bouton(VisualElement parent, string texte, Action action, params string[] classes)
        {
            var b = B(parent, "", action, classes);
            b.AddToClassList("ec-bt");
            var l = new Label(Typo(texte)) { pickingMode = PickingMode.Ignore }; l.AddToClassList("ec-bt-t"); b.Add(l);
            return b;
        }

        /// <summary>Même bouton, désactivé avec sa raison (cadenas, infobulle) quand <paramref name="ok"/> est faux.</summary>
        public static Button Bouton(VisualElement parent, string texte, Action action, bool ok, string raison, params string[] classes)
        {
            var b = Bouton(parent, texte, action, classes);
            if (!ok) Composants.Desactiver(b, raison);
            return b;
        }
    }
}
