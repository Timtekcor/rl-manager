using UnityEngine;

namespace Kickdrive.Spectacle
{
    /// <summary>
    /// Passe 16 (jury 15, image clé n° 11) : plan de « jaquette » pour l'image clé de l'accueil (capture <c>-imagecle</c>).
    /// La caméra du match cadrait large (moitié basse de pelouse vide, voitures coupées aux bords, écran géant et son score dans le
    /// coin). Ici, une mise en scène fixe, comme une photo d'affiche : Grand Dôme plein (foule debout), caméra basse (1 m) et serrée
    /// (31°) sur le ballon en l'air, une voiture bleue qui saute dessus, une orange qui arrive en face, une deuxième bleue derrière,
    /// toutes trois entières dans le cadre (vérifié par projection pour une image 16:9), boost allumé, sans écran géant ni texte.
    /// Présentation seulement : seuls les objets du décor 3D sont posés ; la Lecture et le moteur ne sont jamais touchés.
    /// </summary>
    public sealed partial class Stade3D
    {
        /// <summary>Mode jaquette (capture -imagecle) : posé par Jeu avant le match.</summary>
        public static bool Jaquette;

        /// <summary>Taille de l'image de la jaquette (texture du stade) : 1920 × 1080.</summary>
        public const int JAQUETTE_L = 1920, JAQUETTE_H = 1080;

        // repère du stade (x le long du terrain, vers le but orange ; z vers la tribune du fond ; y en hauteur)
        static readonly Vector3 J_BALLE = new Vector3(14f, 3.2f, 6f);
        static readonly Vector3 J_CAM = new Vector3(5f, 1f, -6.5f), J_VISEE = new Vector3(12.8f, 1.6f, 6.8f);
        const float J_FOV = 31f;

        /// <summary>Les voitures du plan : index (0 à 2 bleues, 3 à 5 orange), position du sol (y : hauteur du saut), cap.</summary>
        static readonly (int i, Vector3 p, Vector3 cap)[] J_VOIT =
        {
            (0, new Vector3(9.6f, 1.2f, 6.6f), new Vector3(1f, 0f, .15f)),    // bleue qui saute sur le ballon (premier plan, à gauche)
            (3, new Vector3(18.2f, 0f, 7.2f), new Vector3(-1f, 0f, -.45f)),   // orange qui arrive en face (à droite)
            (1, new Vector3(15f, 0f, 18f), new Vector3(.6f, 0f, -.8f)),       // bleue en soutien, derrière (au centre)
        };

        /// <summary>Place de la voiture <paramref name="i"/> dans le plan de jaquette ; faux : elle n'y est pas (cachée).</summary>
        bool JaquetteVoiture(int i, out Vector3 p, out Vector3 cap)
        {
            foreach (var v in J_VOIT)
                if (v.i == i) { p = v.p; cap = v.cap.normalized; return true; }
            p = default; cap = Vector3.forward; return false;
        }

        /// <summary>Caméra fixe du plan de jaquette : pas de tremblement ni de fondu, exposition un peu relevée, profondeur de champ du plan rapproché.</summary>
        void CameraJaquette(float dt)
        {
            noir = noirCible = 0; secousse = 0; eclair = 0; couper = false;
            camPos = J_CAM; cible = J_VISEE; camVit = Vector3.zero;
            cam.transform.localPosition = J_CAM;
            cam.transform.LookAt(transform.TransformPoint(J_VISEE));
            cam.fieldOfView = J_FOV;
            reglage.postExposure.value = expoBase + .15f;
            MajObjectif(dt, 3, Vector3.Distance(J_CAM, J_BALLE));
        }
    }
}
