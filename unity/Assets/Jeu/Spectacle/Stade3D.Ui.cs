using UnityEngine;

namespace Kickdrive.Spectacle
{
    /// <summary>
    /// Passe AAA 3 (interface) : ce que l'écran du direct demande au stade pour poser ses étiquettes sur l'image, sans rien changer
    /// au rendu ni à la simulation (lecture seule de la caméra, des voitures et du ballon).
    /// </summary>
    public sealed partial class Stade3D
    {
        /// <summary>
        /// Pseudo de la voiture i : sa position à l'écran (0..1, comme Ecran), la distance de la caméra à la voiture (m) et s'il passe
        /// derrière le ballon (l'étiquette tombe dans le disque du ballon vu de la caméra et la voiture est plus loin que lui).
        /// </summary>
        public bool EcranNom(int i, out Vector2 p, out float distance, out bool derriereBalle)
        {
            distance = 0; derriereBalle = false;
            if (!Ecran(i, out p) || voitures[i] == null) return false;
            var cp = cam.transform.position;
            distance = Vector3.Distance(cp, voitures[i].position);
            if (balle == null || !balle.gameObject.activeInHierarchy) return true;
            var sb = cam.WorldToScreenPoint(balle.position);
            if (sb.z <= 0) return true;
            // rayon du ballon à l'écran (pixels de l'image) : un point du bord, dans le plan de la caméra
            var sr = cam.WorldToScreenPoint(balle.position + cam.transform.up * BR);
            float rayon = Mathf.Abs(sr.y - sb.y) * 1.1f + 6f;
            var sn = cam.WorldToScreenPoint(voitures[i].position + Vector3.up * 2.3f);
            float dx = sn.x - sb.x, dy = sn.y - sb.y;
            float dv = Vector3.Distance(cp, voitures[i].position), db = Vector3.Distance(cp, balle.position);
            derriereBalle = dx * dx + dy * dy < rayon * rayon && dv > db;
            return true;
        }
    }
}
