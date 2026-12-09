using UnityEngine;

namespace Kickdrive.Spectacle
{
    /// <summary>
    /// TEMPORAIRE (passe AAA 2 de l'interface) : signatures seules de la vitrine 3D de l'accueil (le vrai stade rendu en direct dans une
    /// RenderTexture), pour que l'accueil compile en attendant la version de l'expert 3D, qui remplace ce fichier à l'intégration.
    /// Image reste null : l'accueil garde son dessin.
    /// </summary>
    public static class Vitrine
    {
        /// <summary>Image du stade en direct, null tant qu'elle n'est pas prête.</summary>
        public static Texture Image { get; private set; }

        /// <summary>Lance le rendu de la vitrine aux couleurs du club (principale, secondaire).</summary>
        public static void Demarrer(Color club, Color club2) { }

        /// <summary>Arrête le rendu (l'accueil est quitté).</summary>
        public static void Arreter() { }
    }
}
