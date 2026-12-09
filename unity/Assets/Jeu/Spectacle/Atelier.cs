using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Kickdrive.Spectacle
{
    /// <summary>
    /// Atelier des livrées (Boutique, passe 11, jury 10 n° 10 et 11) : le vrai modèle 3D des voitures du match (Stade3D.Modeles, mêmes
    /// masques de matériau Carrosserie, Club, Accent, Ecusson…) peint aux couleurs d'une livrée et à sa finition, rendu hors écran dans
    /// une texture : petite vignette figée de trois quarts avant pour chaque livrée, grand aperçu qui tourne lentement pour la livrée
    /// choisie. Petit studio à part (couche 9, loin sous le stade) : fond neutre, sol sombre, trois lumières (clé, contre, décrochage)
    /// qui n'éclairent que lui ; aucune lumière, aucun effet ni volume du stade n'y entre, et le stade ne le voit pas.
    /// Prudence (vitrine de l'accueil noire en qualité Haut, cause jamais trouvée : texture ARGB32 sRGB avec MSAA) : textures SANS
    /// MSAA (lissage par rendu au double puis réduction bilinéaire), caméra éteinte rendue à la main (Camera.Render), sans
    /// post-traitement ; chaque image lue est contrôlée et une image noire est refusée (null / faux) : l'écran garde alors son dessin 2D.
    /// Tout est détruit par <see cref="Liberer"/>.
    /// </summary>
    public sealed class Atelier
    {
        /// <summary>Couche du studio : ni la caméra du stade (8) ni celle des menus (éteinte) ne la rendent.</summary>
        public const int COUCHE = 9;
        static readonly Vector3 ORIGINE = new Vector3(0, -4000, 0);
        static readonly Color FOND = new Color32(0x16, 0x1a, 0x22, 0xff);

        GameObject racine, voiture;
        Transform pivot;
        Camera cam;
        Light cle;
        readonly Material[] mats = new Material[13];
        readonly List<Object> jetables = new List<Object>();
        int modeleVu = -1;
        Bounds boite;
        float avantSigne = 1;
        RenderTexture rtDouble, rtApercu;

        Atelier() { }

        /// <summary>Ouvre l'atelier ; null s'il n'y a ni carte graphique, ni stade, ni modèle de voiture (l'écran garde son dessin 2D).</summary>
        public static Atelier Ouvrir()
        {
            var st = Stade3D.I;
            if (st == null || st.Lit == null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return null;
            bool modele = st.Modele != null;
            if (st.Modeles != null) foreach (var m in st.Modeles) modele |= m != null;
            if (!modele) return null;
            var a = new Atelier();
            try { a.Construire(st); return a; }
            catch (System.Exception e) { Debug.LogWarning("Atelier des livrées : " + e.Message); a.Liberer(); return null; }
        }

        Material Mat(Material lit, Color c, float metal, float lisse, Color? lueur = null)
        {
            var m = new Material(lit) { name = "Atelier" };
            m.EnableKeyword("_EMISSION");
            m.SetColor("_BaseColor", c); m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", lisse);
            m.SetColor("_EmissionColor", lueur ?? Color.black);
            jetables.Add(m);
            return m;
        }

        void Construire(Stade3D st)
        {
            racine = new GameObject("Atelier des livrées") { layer = COUCHE };
            racine.transform.position = ORIGINE;
            pivot = new GameObject("Plateau tournant") { layer = COUCHE }.transform;
            pivot.SetParent(racine.transform, false);

            // caméra éteinte (rendue à la main), sans post-traitement ni MSAA, fond neutre
            var cg = new GameObject("Caméra de l'atelier") { layer = COUCHE };
            cg.transform.SetParent(racine.transform, false);
            cam = cg.AddComponent<Camera>();
            cam.enabled = false;
            cam.cullingMask = 1 << COUCHE; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = FOND;
            cam.fieldOfView = 24; cam.nearClipPlane = .1f; cam.farClipPlane = 80; cam.allowHDR = false; cam.allowMSAA = false;
            var cd = cam.GetUniversalAdditionalCameraData();
            cd.renderPostProcessing = false; cd.antialiasing = AntialiasingMode.None; cd.renderShadows = true;
            cd.volumeLayerMask = 0; cd.requiresColorTexture = false; cd.requiresDepthTexture = false; cd.stopNaN = true;

            // trois lumières : clé chaude à gauche en hauteur (ombre douce), décrochage froid derrière (le contour sur le fond), débouchage à droite
            cle = Lumiere("Clé", new Vector3(48, 140, 0), 1.7f, new Color(1f, .96f, .9f), true);
            Lumiere("Contre-jour", new Vector3(28, -20, 0), 1.3f, new Color(.75f, .85f, 1f), false);
            Lumiere("Débouchage", new Vector3(14, 60, 0), .55f, new Color(.85f, .9f, 1f), false);

            // sol : disque sombre satiné qui reçoit l'ombre de la voiture
            var sol = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            sol.name = "Sol"; sol.layer = COUCHE;
            Object.Destroy(sol.GetComponent<Collider>());
            sol.transform.SetParent(racine.transform, false);
            sol.transform.localScale = new Vector3(14, .02f, 14);
            sol.GetComponent<MeshRenderer>().sharedMaterial = Mat(st.Lit, new Color32(0x24, 0x29, 0x33, 0xff), 0, .42f);
            sol.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            // matériaux des masques (ordre de Stade3D.Masque), repeints pour chaque livrée par Peindre
            var lit = st.Lit;
            mats[0] = Mat(lit, Color.white, .3f, .85f);                                  // Carrosserie
            mats[1] = Mat(lit, Color.gray, .3f, .82f);                                   // Club
            mats[2] = Mat(lit, Color.black, 0, .5f);                                     // Lueur
            mats[3] = Mat(lit, new Color32(0x14, 0x16, 0x1a, 0xff), .1f, .45f);          // garnitures noires
            mats[4] = Mat(lit, new Color(.07f, .1f, .15f), .45f, .96f, new Color(.03f, .05f, .09f)); // Vitre
            mats[5] = Mat(lit, Color.black, 0, .5f);                                     // Neon
            mats[6] = Mat(lit, Color.gray, .5f, .8f);                                    // Accent
            mats[7] = Mat(lit, new Color32(0x2a, 0x2d, 0x34, 0xff), .4f, .82f);          // Carbone
            mats[8] = Mat(lit, Color.white, .2f, .8f);                                   // Ecusson
            mats[9] = Mat(lit, Color.white, 0, .5f, new Color(4.5f, 4.6f, 5f));          // Phares
            mats[10] = Mat(lit, new Color(.6f, .02f, .02f), 0, .6f, new Color(3f, .12f, .08f)); // Feux
            mats[11] = Mat(lit, new Color32(0x10, 0x10, 0x12, 0xff), 0, .32f);           // Pneu
            mats[12] = Mat(lit, new Color32(0xd0, 0xd4, 0xdc, 0xff), .7f, .78f);         // Jante
            racine.SetActive(false);   // allumé seulement le temps d'un rendu
        }

        Light Lumiere(string nom, Vector3 euler, float force, Color c, bool ombre)
        {
            var g = new GameObject(nom) { layer = COUCHE };
            g.transform.SetParent(racine.transform, false);
            g.transform.localRotation = Quaternion.Euler(euler);
            var l = g.AddComponent<Light>();
            l.type = LightType.Directional; l.intensity = force; l.color = c; l.cullingMask = 1 << COUCHE;
            l.shadows = ombre ? LightShadows.Soft : LightShadows.None; l.shadowStrength = .8f;
            return l;
        }

        Material Masque(string n)
        {
            if (n.StartsWith("Carrosserie")) return mats[0];
            if (n.StartsWith("Club")) return mats[1];
            if (n.StartsWith("Lueur")) return mats[2];
            if (n.StartsWith("Vitre")) return mats[4];
            if (n.StartsWith("Neon")) return mats[5];
            if (n.StartsWith("Accent")) return mats[6];
            if (n.StartsWith("Carbone")) return mats[7];
            if (n.StartsWith("Ecusson")) return mats[8];
            if (n.StartsWith("Phares")) return mats[9];
            if (n.StartsWith("Feux")) return mats[10];
            if (n.StartsWith("Pneu")) return mats[11];
            if (n.StartsWith("Jante")) return mats[12];
            return mats[3];
        }

        /// <summary>Pose le modèle m (index de Stade3D.Modeles) sur le plateau, centré, roues au sol.</summary>
        void Modele(int m)
        {
            if (m == modeleVu && voiture != null) return;
            var st = Stade3D.I;
            GameObject prefab = st != null && st.Modeles != null && m >= 0 && m < st.Modeles.Length ? st.Modeles[m] : null;
            if (prefab == null && st != null && st.Modeles != null) foreach (var x in st.Modeles) if (x != null) { prefab = x; break; }
            if (prefab == null && st != null) prefab = st.Modele;
            if (prefab == null) return;
            // désactivée d'abord : Destroy n'agit qu'en fin d'image, et la vignette suivante est rendue dans la même image
            if (voiture != null) { voiture.SetActive(false); Object.Destroy(voiture); }
            pivot.localRotation = Quaternion.identity;
            voiture = Object.Instantiate(prefab, pivot, false);
            voiture.name = "Livrée " + prefab.name;
            // comme le match (Stade3D.Instancier) : l'avant des modèles Blender est vers −Z une fois importé, retourné vers +Z
            voiture.transform.localRotation = Quaternion.Euler(0, 180, 0);
            voiture.transform.localScale = voiture.transform.localScale * 1.08f;
            foreach (var t in voiture.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = COUCHE;
            var lg = voiture.GetComponent<LODGroup>(); if (lg != null) lg.enabled = false;
            bool premier = true;
            foreach (var rd in voiture.GetComponentsInChildren<MeshRenderer>(true))
            {
                // le modèle léger (_LOD1) n'est pas rendu : le détaillé seul, de près
                if (rd.name.EndsWith("_LOD1", System.StringComparison.Ordinal)) { rd.enabled = false; continue; }
                var ms = rd.sharedMaterials;
                for (int k = 0; k < ms.Length; k++) ms[k] = Masque(ms[k] != null ? ms[k].name : "");
                rd.sharedMaterials = ms;
                rd.shadowCastingMode = ShadowCastingMode.On;
                if (premier) { boite = rd.bounds; premier = false; } else boite.Encapsulate(rd.bounds);
            }
            if (premier) boite = new Bounds(pivot.position + Vector3.up * .6f, new Vector3(2, 1.2f, 4));
            // avant de la voiture : à l'opposé des pots d'échappement (sinon +Z, comme le match)
            avantSigne = 1;
            foreach (var t in voiture.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("Echappement", System.StringComparison.Ordinal)) { avantSigne = pivot.InverseTransformPoint(t.position).z > boite.center.z - pivot.position.z ? -1 : 1; break; }
            // centre de la voiture sur l'axe du plateau, roues sur le sol
            var c = pivot.InverseTransformPoint(boite.center);
            float bas = boite.min.y - pivot.position.y;
            voiture.transform.localPosition -= new Vector3(c.x, bas, c.z);
            boite.center -= pivot.TransformVector(new Vector3(c.x, bas, c.z));
            modeleVu = m;
        }

        /// <summary>Peinture d'une livrée : carrosserie à la couleur principale, bandes et toit à la seconde, accent neutre (règle du match), finition.</summary>
        void Peindre(Color c0, Color c1, Vector2 fin)
        {
            // finition (x = métal, y = lissé) : un métal élevé reflète un studio sombre et s'éteint ; on garde la part diffuse
            float metal = Mathf.Clamp(fin.x * .45f, .08f, .42f), lisse = Mathf.Clamp(fin.y, .55f, .95f);
            var m = mats[0];
            m.SetColor("_BaseColor", c0); m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", lisse);
            m.SetColor("_EmissionColor", (c0.linear * .08f).gamma);
            // seconde couleur : éclaircie si elle est presque noire (elle doit se lire sur le fond sombre)
            Color.RGBToHSV(c1, out var h1, out var s1, out var v1);
            var k1 = Color.HSVToRGB(h1, s1, Mathf.Max(v1, .22f));
            mats[1].SetColor("_BaseColor", k1); mats[1].SetFloat("_Metallic", metal * .8f); mats[1].SetFloat("_Smoothness", lisse);
            mats[6].SetColor("_BaseColor", Stade3D.LivreeNeutre(c1, c0));
            mats[8].SetColor("_BaseColor", Color.Lerp(c0, Color.white, .55f));
            Color.RGBToHSV(c0, out var h0, out var s0, out _);
            var lu = Color.HSVToRGB(h0, Mathf.Min(s0, .85f), 1);
            mats[2].SetColor("_EmissionColor", lu * 2.2f);
            mats[5].SetColor("_EmissionColor", lu * 1.6f);
        }

        /// <summary>Caméra de trois quarts avant (côté droit), un peu au-dessus, toute la voiture dans l'image avec une marge.</summary>
        void Cadrer(float aspect)
        {
            cam.aspect = aspect;
            // la voiture (sa longueur, vue de trois quarts ou de profil en tournant) remplit ~80 % de la largeur ; la hauteur garde de l'air
            float tV = Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad), tH = tV * aspect;
            float lg = Mathf.Max(boite.size.x, boite.size.z) * 1.05f;
            float d = Mathf.Max(lg / .8f / (2 * tH), boite.size.y * 2.4f / (2 * tV));
            var dir = new Vector3(Mathf.Sin(38 * Mathf.Deg2Rad), .36f, Mathf.Cos(38 * Mathf.Deg2Rad) * avantSigne).normalized;
            var c = boite.center + Vector3.down * boite.extents.y * .15f;
            cam.transform.position = c + dir * d;
            cam.transform.LookAt(c);
        }

        RenderTexture Rt(ref RenderTexture rt, int w, int h)
        {
            if (rt != null && (rt.width != w || rt.height != h)) { rt.Release(); Object.Destroy(rt); rt = null; }
            if (rt == null)
            {
                rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "Atelier", antiAliasing = 1, useMipMap = false };
                rt.Create();
            }
            return rt;
        }

        /// <summary>Rend la voiture (plateau à l'angle donné) au double de w × h, puis la réduit dans <paramref name="dest"/>.</summary>
        void Rendre(RenderTexture dest, float angle)
        {
            int w = dest.width, h = dest.height;
            Rt(ref rtDouble, w * 2, h * 2);
            pivot.localRotation = Quaternion.Euler(0, angle, 0);
            racine.SetActive(true);
            Cadrer(w / (float)h);
            cam.targetTexture = rtDouble;
            cam.Render();
            cam.targetTexture = null;
            Graphics.Blit(rtDouble, dest);
            racine.SetActive(false);
        }

        /// <summary>Vrai si l'image est vide (texture noire ou fond seul) : moins de 1 % de pixels nettement plus clairs que le fond.</summary>
        static bool Vide(Texture2D t)
        {
            var px = t.GetPixels32();
            int clairs = 0;
            foreach (var p in px) if (p.r + p.g + p.b > 3 * 70) clairs++;
            return clairs < px.Length / 100;
        }

        static Texture2D Lire(RenderTexture rt)
        {
            var avant = RenderTexture.active;
            var t = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false, false) { name = "Vignette de livrée", wrapMode = TextureWrapMode.Clamp };
            RenderTexture.active = rt;
            t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0, false);
            t.Apply(false, false);
            RenderTexture.active = avant;
            return t;
        }

        /// <summary>
        /// Vignette fixe d'une livrée (w × h), de trois quarts avant. Null si le rendu échoue ou sort noir : l'écran garde son dessin 2D.
        /// La texture appartient à l'appelant (à détruire).
        /// </summary>
        public Texture2D Vignette(int modele, Color c0, Color c1, Vector2 fin, int w, int h)
        {
            if (racine == null) return null;
            RenderTexture tmp = null;
            try
            {
                racine.SetActive(true);   // bornes des maillages : nulles sur un objet inactif
                Modele(modele); Peindre(c0, c1, fin);
                tmp = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                Rendre(tmp, 0);
                var t = Lire(tmp);
                if (Vide(t)) { Object.Destroy(t); return null; }
                return t;
            }
            catch (System.Exception e) { Debug.LogWarning("Atelier des livrées : " + e.Message); return null; }
            finally { if (tmp != null) RenderTexture.ReleaseTemporary(tmp); }
        }

        /// <summary>Texture du grand aperçu (null tant qu'il n'est pas prêt).</summary>
        public RenderTexture Apercu => rtApercu;

        /// <summary>
        /// Prépare le grand aperçu (w × h) d'une livrée et rend sa première image ; faux si elle sort noire (l'écran garde son dessin 2D).
        /// </summary>
        public bool PreparerApercu(int modele, Color c0, Color c1, Vector2 fin, int w, int h)
        {
            if (racine == null) return false;
            try
            {
                racine.SetActive(true);
                Modele(modele); Peindre(c0, c1, fin);
                Rt(ref rtApercu, w, h);
                Rendre(rtApercu, 0);
                var t = Lire(rtApercu);
                bool vide = Vide(t);
                Object.Destroy(t);
                return !vide;
            }
            catch (System.Exception e) { Debug.LogWarning("Atelier des livrées : " + e.Message); return false; }
        }

        /// <summary>Nouvelle image du grand aperçu, plateau tourné de <paramref name="angle"/> degrés (livrée de PreparerApercu).</summary>
        public void Tourner(float angle)
        {
            if (racine == null || rtApercu == null || voiture == null) return;
            try { Rendre(rtApercu, angle); }
            catch (System.Exception e) { Debug.LogWarning("Atelier des livrées : " + e.Message); }
        }

        /// <summary>Détruit le studio, ses matériaux et ses textures.</summary>
        public void Liberer()
        {
            if (cam != null) cam.targetTexture = null;
            if (racine != null) Object.Destroy(racine);
            racine = null; voiture = null; modeleVu = -1;
            foreach (var o in jetables) if (o != null) Object.Destroy(o);
            jetables.Clear();
            if (rtDouble != null) { rtDouble.Release(); Object.Destroy(rtDouble); rtDouble = null; }
            if (rtApercu != null) { rtApercu.Release(); Object.Destroy(rtApercu); rtApercu = null; }
        }
    }
}
