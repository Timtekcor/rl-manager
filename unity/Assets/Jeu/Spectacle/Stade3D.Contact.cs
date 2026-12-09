using UnityEngine;
using UnityEngine.Rendering;

namespace Kickdrive.Spectacle
{
    /// <summary>
    /// Passe AAA 4 (jury n°3 : « les voitures semblent flotter, ombres détachées ») : ombre de contact sous chaque voiture et sous le
    /// ballon. Un décalque sombre et doux posé à plat sur le gazon (rectangle arrondi à la taille du bas de caisse, plus large que
    /// l'ombre portée), qui s'éclaircit et s'élargit quand la voiture ou le ballon monte. Il ancre les objets au sol dans toutes les
    /// qualités (un quad transparent par objet : rien à craindre pour un GPU intégré), en plus de l'ombre portée du soleil et de
    /// l'occlusion ambiante (SSAO, Moyen et Haut). Présentation seulement.
    /// </summary>
    public sealed partial class Stade3D
    {
        readonly Transform[] ombreVoiture = new Transform[6];
        readonly Material[] ombreVoitureM = new Material[6];
        Transform ombreBalle;
        Material ombreBalleM;
        static Texture2D texContact;
        static readonly Color OMBRE = new Color(.012f, .014f, .02f, 1);

        /// <summary>Crée les décalques (appelé par Construire, après les voitures et le ballon).</summary>
        void CreerOmbresContact(Transform R)
        {
            if (Transparent == null) return;
            if (quad == null) quad = Quad();
            var tex = TextureContact();
            for (int i = 0; i < 6; i++)
            {
                var m = ombreVoitureM[i] = Lum(Transparent, new Color(OMBRE.r, OMBRE.g, OMBRE.b, 0)); m.SetTexture("_BaseMap", tex);
                m.renderQueue = 2991;   // après le voile de brins (2990), avant les autres transparents (halo, traces) : il assombrit, ils éclairent par-dessus
                var g = Forme("Ombre de contact", R, quad, m); g.GetComponent<MeshRenderer>().receiveShadows = false;
                ombreVoiture[i] = g.transform; g.SetActive(false);
            }
            ombreBalleM = Lum(Transparent, new Color(OMBRE.r, OMBRE.g, OMBRE.b, 0)); ombreBalleM.SetTexture("_BaseMap", tex);
            ombreBalleM.renderQueue = 2991;
            var gb = Forme("Ombre du ballon", R, quad, ombreBalleM); gb.GetComponent<MeshRenderer>().receiveShadows = false;
            ombreBalle = gb.transform; gb.SetActive(false);
        }

        /// <summary>À chaque image, après le placement des voitures et du ballon.</summary>
        void MajOmbresContact()
        {
            for (int i = 0; i < 6; i++)
            {
                var o = ombreVoiture[i]; if (o == null) continue;
                var v = voitures[i];
                bool on = v != null && v.gameObject.activeSelf;
                if (o.gameObject.activeSelf != on) o.gameObject.SetActive(on);
                if (!on) continue;
                var p = v.localPosition;
                // hauteur au-dessus du sol : l'ombre pâlit et s'étale (0 au sol, presque rien à 6 m)
                float h = Mathf.Max(0, hauteur[i]), k = Mathf.Clamp01(1 - h / 6f);
                var fwd = v.localRotation * Vector3.forward; fwd.y = 0;
                if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
                o.localPosition = new Vector3(p.x, .035f, p.z);
                o.localRotation = Quaternion.LookRotation(fwd.normalized) * Quaternion.Euler(90, 0, 0);
                float s = 1 + h * .12f;
                o.localScale = new Vector3(3.1f * s, 5.4f * s, 1);
                ombreVoitureM[i].SetColor(ID_COULEUR, new Color(OMBRE.r, OMBRE.g, OMBRE.b, .78f * k * k));
            }
            if (ombreBalle == null) return;
            bool b = balle != null && balle.gameObject.activeSelf;
            if (ombreBalle.gameObject.activeSelf != b) ombreBalle.gameObject.SetActive(b);
            if (!b) return;
            var bp = balle.localPosition;
            float hb = Mathf.Max(0, bp.y - BR), kb = Mathf.Clamp01(1 - hb / 14f);
            ombreBalle.localPosition = new Vector3(bp.x, .04f, bp.z);
            ombreBalle.localRotation = Quaternion.Euler(90, 0, 0);
            float sb = BR * 2.1f * (1 + hb * .08f);
            ombreBalle.localScale = new Vector3(sb, sb, 1);
            ombreBalleM.SetColor(ID_COULEUR, new Color(OMBRE.r, OMBRE.g, OMBRE.b, .7f * kb * kb));
        }

        /// <summary>
        /// Décalque de contact (64 × 64) : rectangle très arrondi (superellipse), cœur presque opaque, bord qui tombe en douceur ;
        /// étiré à la taille d'une voiture, il fait le dessous de caisse ; carré, l'ombre ronde du ballon.
        /// </summary>
        static Texture2D TextureContact()
        {
            if (texContact != null) return texContact;
            const int N = 64;
            var t = new Texture2D(N, N, TextureFormat.RGBA32, true) { name = "Ombre de contact", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = Mathf.Abs((x + .5f) / N * 2 - 1), dy = Mathf.Abs((y + .5f) / N * 2 - 1);
                    float d = Mathf.Pow(Mathf.Pow(dx, 3) + Mathf.Pow(dy, 3), 1 / 3f);
                    float a = Mathf.SmoothStep(1, .3f, d);
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(a * a * 255));
                }
            t.SetPixels32(px); t.Apply(true);
            return texContact = t;
        }
    }
}
