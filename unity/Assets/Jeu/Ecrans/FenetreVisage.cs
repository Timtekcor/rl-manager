using System.Collections.Generic;
using Kickdrive.Coeur.Commun;
using UnityEngine.UIElements;
using static Kickdrive.Ecrans.Ui;

namespace Kickdrive.Ecrans
{
    /// <summary>
    /// faceModal de js/commun/visages.js : réglages de l'avatar dessiné (S.look), un choix « Automatique » par trait,
    /// et « Tout remettre en automatique ». Ouverte depuis le visage de la fiche joueur et des cartes du staff (bouton .fedit).
    /// L'import d'une photo (IndexedDB du navigateur) n'est pas repris.
    /// </summary>
    public static class FenetreVisage
    {
        /// <summary>whoOf : nom et couleurs du club du joueur ou du membre du staff.</summary>
        static bool Qui(string id, out string nom, out string c0, out string c1, out bool joueur)
        {
            var C = Jeu.I.C; nom = null; c0 = "#3b4659"; c1 = "#8e9bb1"; joueur = false;
            var p = C.Pl(id);
            string club = null;
            if (p != null) { nom = p.Nom; club = p.Team; joueur = true; }
            else if (C.S.Staff.Contient(id)) { var s = C.S.Staff[id]; nom = s.Name; club = s.Team; }
            else return false;
            var t = club != null ? C.Team(club) : null;
            if (t != null) { c0 = t.Col[0]; c1 = t.Col[1]; }
            return true;
        }

        public static void Ouvrir(string id, string focus = null)
        {
            if (!Qui(id, out var nom, out var c0, out var c1, out bool joueur)) return;
            var box = Fenetre.Ouvrir(() => Ouvrir(id), "in-box", "fen-visage");
            var h = El(box, "ligne");
            h.Add(new Portrait(nom, c0, c1, 120, id, true));
            var hn = El(h, "col"); hn.style.flexGrow = 1; hn.style.marginLeft = 16;
            L(hn, T("fen.visage").ToUpperInvariant(), "b-surtitre"); L(hn, nom, "titre-2");
            B(h, T("fen.fermer"), Fenetre.Fermer, "btn", "g", "s").style.alignSelf = Align.FlexStart;

            var g = El(box, "fv-grille");
            DropdownField cible = null;
            foreach (var (k, n) in VisageDessine.FOPT)
            {
                var choix = new List<string> { T("u.visage.auto") };
                for (int i = 0; i < n; i++) choix.Add(T($"u.visage.{k}.{i}"));
                int? v = VisageDessine.Valeur(id, k);
                var dd = new DropdownField(T("u.visage." + k), choix, v is int x && x < n ? x + 1 : 0);
                dd.AddToClassList("fv-champ"); dd.AddToClassList("tr-focus"); dd.name = "fc-" + k; g.Add(dd);
                string cle = k;
                dd.RegisterValueChangedCallback(e => Changer(id, cle, choix.IndexOf(e.newValue) - 1));
                if (k == focus) cible = dd;
            }

            var bas = El(box, "ligne"); bas.style.marginTop = 16;
            if (joueur) B(bas, T("u.visage.retour"), () => FicheJoueur.Ouvrir(id), "btn", "g", "s");
            Sp(bas);
            B(bas, T("u.visage.reset"), () => Remettre(id), "btn", "g", "s");
            if (cible != null) NavManette.FocusDiffere(cible);
        }

        /// <summary>change sur un select data-fc : « Automatique » retire le réglage ; puis save, render, faceModal.</summary>
        static void Changer(string id, string k, int v)
        {
            var L = VisageDessine.Look(id, true);
            if (v < 0) L.Retirer(k); else L[k] = JsonNoeud.De(v);
            Rafraichir(id, k);
        }

        /// <summary>faceReset</summary>
        static void Remettre(string id)
        {
            if (Jeu.I.C.S.Autres.Get("look") is JsonObjet T) T.Retirer(id);
            Rafraichir(id, null);
        }

        static void Rafraichir(string id, string focus)
        {
            var j = Jeu.I; j.Sauver();
            if (j.Courant != null) j.Afficher(j.Courant, false);
            Ouvrir(id, focus);
        }
    }
}
