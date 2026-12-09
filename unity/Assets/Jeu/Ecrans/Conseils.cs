using System;
using Kickdrive.Coeur.Carriere;
using Kickdrive.Coeur.Commun;
using UnityEngine.UIElements;
using static Kickdrive.Ecrans.Ui;

namespace Kickdrive.Ecrans
{
    /// <summary>
    /// Tutoriel en jouant (P27, #433) : la première fois qu'on ouvre un écran du club dans une nouvelle carrière, l'entraîneur
    /// laisse un conseil court en bas de l'écran (ce que l'écran sert à faire, et le geste utile). « Compris » le range pour cet
    /// écran, « Plus de conseils » les coupe tous. Gardé dans la sauvegarde : S.conseils = {vus:{Garage:1,…}, off:true}.
    /// Seulement pour les carrières qui ont les « Premiers pas » (nouvelles carrières), comme le tutoriel du navigateur.
    /// </summary>
    public static class Conseils
    {
        static readonly string[] ECRANS = { "Garage", "Tactique", "Entrainement", "Encadrement", "Recrutement", "Competition", "Finances", "Messages", "Installations", "MatchDirect" };

        static JsonObjet Obj(Carriere C)
        {
            var S = C?.S; if (S == null || !(S.Autres.Get("guide") is JsonObjet)) return null; // ancienne carrière : pas de conseils
            if (!(S.Autres.Get("conseils") is JsonObjet o)) { o = new JsonObjet(); o["vus"] = new JsonObjet(); S.Autres["conseils"] = o; }
            if (!(o.Get("vus") is JsonObjet)) o["vus"] = new JsonObjet();
            return o;
        }

        static bool Vrai(JsonNoeud n) => n != null && !n.EstNul && (n is JsonBool ? n.Booleen : !(n is JsonNombre) || n.Nombre != 0);

        /// <summary>Appelé par Jeu.Afficher après la construction de l'écran.</summary>
        public static void Montrer(Ecran e, VisualElement ecran)
        {
            var j = Jeu.I; var C = j?.C; if (e == null || C == null || j.SansConseils) return;
            string k = e.GetType().Name; if (Array.IndexOf(ECRANS, k) < 0) return;
            var o = Obj(C); if (o == null || Vrai(o.Get("off"))) return;
            var vus = (JsonObjet)o.Get("vus"); if (Vrai(vus.Get(k))) return;

            var c = El(ecran, "conseil");
            var h = El(c, "ligne");
            L(h, T("u.tuto.coach"), "tiny", "conseil-de");
            L(c, T("u.tuto." + k + ".t"), "gras", "conseil-t");
            L(c, T("u.tuto." + k), "petit", "conseil-d");
            var bs = El(c, "ligne"); bs.style.marginTop = 10;
            B(bs, T("u.tuto.ok"), () => { vus[k] = JsonNoeud.De(1); j.Sauver(); c.RemoveFromHierarchy(); }, "btn", "s", "conseil-ok");
            B(bs, T("u.tuto.off"), () => { o["off"] = JsonNoeud.De(true); j.Sauver(); c.RemoveFromHierarchy(); }, "btn", "g", "s").style.marginLeft = 8;
        }

        /// <summary>Réglages : « Revoir les conseils » remet tous les écrans à zéro.</summary>
        public static void Revoir(Carriere C)
        {
            var o = Obj(C); if (o == null) return;
            o["vus"] = new JsonObjet(); o["off"] = JsonNoeud.De(false); Jeu.I.Sauver();
        }

        public static bool Possible(Carriere C) => Obj(C) != null;
    }
}
