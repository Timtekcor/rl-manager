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
        /// Pseudo de la voiture i : sa position à l'écran (0..1, comme Ecran : juste au-dessus du toit), la distance de la caméra à la
        /// voiture (m) et le disque du ballon quand le ballon est DEVANT la voiture (plus près de la caméra) : (centre x, centre y, rayon
        /// en part de la largeur, rayon en part de la hauteur), sinon zéro. Passe 17 (jury 16, n° 8) : la position n'est plus déplacée
        /// au-dessus du ballon (étiquette ~150 px au-dessus du toit) : l'écran garde la plaque à la hauteur du toit et la décale DE CÔTÉ
        /// hors du disque du ballon (MatchDirect).
        /// </summary>
        public bool EcranNom(int i, out Vector2 p, out float distance, out Vector4 balleDevant)
        {
            distance = 0; balleDevant = Vector4.zero;
            if (!Ecran(i, out p) || voitures[i] == null) return false;
            var cp = cam.transform.position;
            distance = Vector3.Distance(cp, voitures[i].position);
            if (balle == null || !balle.gameObject.activeInHierarchy) return true;
            var sb = cam.WorldToScreenPoint(balle.position);
            if (sb.z <= 0 || distance <= Vector3.Distance(cp, balle.position)) return true;
            // rayon du ballon à l'écran (pixels de l'image) : un point du bord, dans le plan de la caméra
            var sr = cam.WorldToScreenPoint(balle.position + cam.transform.up * BR);
            float rayon = Mathf.Abs(sr.y - sb.y) * 1.1f + 6f;
            var px = cam.pixelRect;
            float w = Mathf.Max(1f, px.width), h = Mathf.Max(1f, px.height);
            balleDevant = new Vector4((sb.x - px.x) / w, 1f - (sb.y - px.y) / h, rayon / w, rayon / h);
            return true;
        }
    }
}
