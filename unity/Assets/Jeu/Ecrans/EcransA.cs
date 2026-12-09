using System;
using Kickdrive.Coeur.Commun;
using UnityEngine;
using UnityEngine.UIElements;
using static Kickdrive.Ecrans.Ui;

namespace Kickdrive.Ecrans
{
    /// <summary>
    /// Passe interface 6, écrans de la mission A (accueil, création, bureau, messages, réglages, défis…) : petits composants qui
    /// manquaient au système de design commun (Composants.cs), styles dans Theme/EcransA.uss (préfixe « ea- »).
    /// - pictogrammes de plus (sauvegarde, secours, code, dossier, copier, écran, son, accessibilité), ajoutés au jeu d'icônes au
    ///   premier usage (même grille 24 × 24, trait de 2 px, sans toucher Icones.cs) ;
    /// - carte d'action (pictogramme de 32 px dans sa pastille, titre, phrase ; cliquable, sélection distincte du focus) ;
    /// - date relative (« il y a 3 min ») et taille de fichier.
    /// </summary>
    public static class EcransA
    {
        static bool icones;

        /// <summary>Ajoute les pictogrammes de la mission au jeu d'icônes (une fois).</summary>
        public static void Icones()
        {
            if (icones) return; icones = true;
            void Ajouter(string k, string svg) { if (!Icone.ICON.ContainsKey(k)) Icone.ICON[k] = svg; }
            Ajouter("ea-disque", "<path d=\"M5 3h11l4 4v12a2 2 0 0 1-2 2H6a2 2 0 0 1-2-2V5a2 2 0 0 1 1-2z\"/><path d=\"M8 3v5h7V3M8 21v-7h8v7\"/>");
            Ajouter("ea-secours", "<path d=\"M4 12a8 8 0 1 0 2.4-5.7\"/><path d=\"M4 4v4h4\"/><path d=\"M12 8v4l3 2\"/>");
            Ajouter("ea-code", "<path d=\"M8 7l-5 5 5 5M16 7l5 5-5 5M14 4l-4 16\"/>");
            Ajouter("ea-nouveau", "<circle cx=\"12\" cy=\"12\" r=\"8.5\"/><path d=\"M12 8v8M8 12h8\"/>");
            Ajouter("ea-dossier", "<path d=\"M3 6a1 1 0 0 1 1-1h5l2 2h9a1 1 0 0 1 1 1v10a1 1 0 0 1-1 1H4a1 1 0 0 1-1-1z\"/>");
            Ajouter("ea-copier", "<rect x=\"8\" y=\"8\" width=\"12\" height=\"12\" rx=\"2\"/><path d=\"M16 8V5a1 1 0 0 0-1-1H5a1 1 0 0 0-1 1v10a1 1 0 0 0 1 1h3\"/>");
            Ajouter("ea-ecran", "<rect x=\"3\" y=\"4\" width=\"18\" height=\"12\" rx=\"2\"/><path d=\"M9 20h6M12 16v4\"/>");
            Ajouter("ea-son", "<path d=\"M4 9h4l5-4v14l-5-4H4z\"/><path d=\"M16.5 9a4 4 0 0 1 0 6M19 6.5a7.5 7.5 0 0 1 0 11\"/>");
            Ajouter("ea-acces", "<circle cx=\"12\" cy=\"4.5\" r=\"1.8\"/><path d=\"M5 8.5l7 1.5 7-1.5M12 10v4.5M12 14.5L9 21M12 14.5l3 6.5\"/>");
            Ajouter("ea-chev-g", "<path d=\"M15 5l-7 7 7 7\"/>");
            Ajouter("ea-chev-d", "<path d=\"M9 5l7 7-7 7\"/>");
            Ajouter("ea-licence", "<path d=\"M6 3h9l4 4v13a1 1 0 0 1-1 1H6a1 1 0 0 1-1-1V4a1 1 0 0 1 1-1z\"/><path d=\"M9 11h6M9 15h6M9 7h3\"/>");
        }

        /// <summary>
        /// Carte d'action (« Que voulez-vous faire ? ») : pictogramme de 32 px dans une pastille, titre et phrase ; cliquable
        /// (survol, focus, appui communs), <paramref name="choisi"/> = sélection (barre --club, Composants.Choisir).
        /// </summary>
        public static VisualElement CarteAction(VisualElement parent, string icone, string titre, string phrase, bool choisi, Action action, bool danger = false)
        {
            Icones();
            var c = El(parent, "carte", "ea-action");
            if (danger) c.AddToClassList("ea-danger");
            Composants.Cliquable(c, action);
            Composants.Choisir(c, choisi);
            var p = El(c, "ea-action-ic"); p.Add(new Icone(icone, 32));
            var t = El(c, "col", "ea-action-t");
            Composants.Ellipse(L(t, titre, "t-corps", "t-fort"));
            L(t, phrase, "t-legende", "t-retour");
            return c;
        }

        /// <summary>Date relative (« à l'instant », « il y a 3 min », « il y a 2 h », « il y a 4 j ») ; la date complète va en infobulle.</summary>
        public static string IlYA(DateTime quand)
        {
            var d = DateTime.Now - quand;
            if (d.TotalMinutes < 1) return T("u.ea.ilya.0");
            if (d.TotalHours < 1) return T("u.ea.ilya.min", ("n", (int)d.TotalMinutes));
            if (d.TotalDays < 1) return T("u.ea.ilya.h", ("n", (int)d.TotalHours));
            return T("u.ea.ilya.j", ("n", (int)d.TotalDays));
        }

        /// <summary>Taille de fichier lisible (Ko, Mo), chiffres à la française.</summary>
        public static string Taille(long octets) => octets < 1024 * 1024
            ? Langue.Nombre(Math.Max(1, octets / 1024), 0) + (Langue.Code == "fr" ? " Ko" : " KB")
            : Langue.Nombre(octets / 1048576.0, 1) + (Langue.Code == "fr" ? " Mo" : " MB");
    }

    /// <summary>
    /// Avatar généré d'un compte du Flux (fan, caster, journaliste sans logo) : disque partagé en biais aux deux couleurs du club (ou
    /// à une teinte tirée du pseudo), motif propre au compte (bandes, damier ou chevrons, tiré du pseudo) et pictogramme du rôle au
    /// centre. Remplace les médaillons à initiales (jury 5 : « font prototype »). Dessiné par le code, rien de tiers.
    /// </summary>
    public sealed class AvatarFlux : VisualElement
    {
        readonly Color c0, c1; readonly int motif;

        public AvatarFlux(string pseudo, string col0, string col1, string role, float taille)
        {
            uint h = 2166136261; foreach (char ch in pseudo ?? "") { h ^= ch; h *= 16777619; }
            motif = (int)(h % 3);
            c0 = col0 != null ? Dessin.Couleur(col0, Dessin.Bleu) : Color.HSVToRGB((h & 0xff) / 255f, .55f, .75f);
            c1 = col1 != null ? Dessin.Couleur(col1, Dessin.Club) : Color.HSVToRGB(((h >> 8) & 0xff) / 255f, .45f, .35f);
            style.width = taille; style.height = taille; style.flexShrink = 0;
            pickingMode = PickingMode.Ignore; AddToClassList("ea-avatar");
            generateVisualContent += Dessiner;
            EcransA.Icones();
            var ic = new Icone(role, Mathf.Round(taille * .46f)); ic.AddToClassList("ea-avatar-i"); Add(ic);
        }

        void Dessiner(MeshGenerationContext mgc)
        {
            var r = contentRect; float w = r.width; if (w < 4) return;
            var p = mgc.painter2D; var c = r.center; float R = w / 2;
            p.fillColor = Color.Lerp(c1, Color.black, .35f); p.BeginPath(); p.Arc(c, R, 0, 360); p.Fill();
            // moitié en biais à la couleur principale
            p.fillColor = Color.Lerp(c0, Color.black, .2f);
            p.BeginPath(); p.Arc(c, R, 135, 315); p.ClosePath(); p.Fill();
            // motif léger propre au compte
            p.strokeColor = new Color(1, 1, 1, .12f); p.lineWidth = Mathf.Max(1, w * .04f);
            for (int i = -2; i <= 2; i++)
            {
                float d = i * w * .22f;
                if (motif == 0) { p.BeginPath(); p.MoveTo(c + new Vector2(d - R * .6f, -R * .6f)); p.LineTo(c + new Vector2(d + R * .6f, R * .6f)); p.Stroke(); }
                else if (motif == 1) { p.BeginPath(); p.MoveTo(c + new Vector2(-R * .7f, d)); p.LineTo(c + new Vector2(R * .7f, d)); p.Stroke(); }
                else { p.BeginPath(); p.MoveTo(c + new Vector2(d - R * .25f, -R * .3f)); p.LineTo(c + new Vector2(d, 0)); p.LineTo(c + new Vector2(d - R * .25f, R * .3f)); p.Stroke(); }
            }
            p.strokeColor = new Color(1, 1, 1, .28f); p.lineWidth = 2; p.BeginPath(); p.Arc(c, R - 1, 0, 360); p.Stroke();
        }
    }
}
