using UnityEngine;

namespace Kickdrive.Spectacle
{
    /// <summary>
    /// Vitrine de l'accueil : le stade 3D rend en direct un plan d'ambiance (Grand Dôme vide la nuit, deux voitures du club sous un
    /// projecteur, ballon posé, caméra de cinéma lente ; Stade3D.Vitrine.cs) dans une texture que l'accueil affiche en fond.
    /// Utilisation : Demarrer à l'affichage de l'accueil, lire <see cref="Image"/> à chaque image (null tant qu'elle n'est pas prête ;
    /// la texture change si la qualité change), Arreter en quittant l'accueil. Un match qui commence reprend le stade de lui-même.
    /// </summary>
    public static class Vitrine
    {
        static bool voulue;
        static Color club = new Color(.24f, .55f, 1f), club2 = Color.white;

        /// <summary>Image de la vitrine (texture de rendu du stade), null tant qu'elle n'est pas prête ou si le stade est pris par un match.</summary>
        public static Texture Image
        {
            get
            {
                var st = Stade3D.I;
                if (st == null) return null;
                // demandée mais pas encore lancée (le stade était encore celui du match qu'on quittait) : on réessaie dès qu'il est libre
                if (voulue && !st.VitrineActive && st.L == null) Lancer(st);
                return st.VitrinePrete ? st.Rt : null;
            }
        }

        /// <summary>Lance la vitrine aux couleurs du club (couleur principale de la carrosserie, seconde couleur des bandes et néons).</summary>
        public static void Demarrer(Color club, Color club2)
        {
            Vitrine.club = club; Vitrine.club2 = club2; voulue = true;
            var st = Stade3D.I;
            if (st != null) Lancer(st);
        }

        /// <summary>Arrête la vitrine et éteint le stade (rien si un match l'a déjà pris).</summary>
        public static void Arreter()
        {
            voulue = false;
            Stade3D.I?.ArreterVitrine();
        }

        /// <summary>Résolution modérée : 1280 × 720 en Moyen et Haut, 960 × 540 en Bas (avant l'échelle de rendu de la qualité).</summary>
        static void Lancer(Stade3D st)
        {
            bool bas = Qualite.Niveau == Qualite.Bas;
            // échec sans match en cours (pas de carte graphique, erreur) : on n'insiste pas à chaque image
            if (!st.DemarrerVitrine(club, club2, bas ? 960 : 1280, bas ? 540 : 720) && st.L == null) voulue = false;
        }
    }
}
