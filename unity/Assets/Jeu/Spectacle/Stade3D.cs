using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Kickdrive.Spectacle
{
    /// <summary>Le stade du match en 3D (U4b, rendu3d.js et stades.js de la version navigateur), construit par le code au premier match :
    /// terrain octogonal, murs vitrés, buts lumineux, pastilles de boost, tribunes et public, bandeaux lumineux, rampe d'éclairage,
    /// voitures et ballon dessinés pour le jeu (aucun modèle d'un jeu existant). Il lit la même Lecture que la vue 2D et se rend
    /// dans une texture que l'écran du match affiche. Tout est sur la couche 8, que la caméra des menus ne voit pas.</summary>
    public sealed partial class Stade3D : MonoBehaviour
    {
        /// <summary>Matériaux de base (URP Lit avec émission, Particules transparentes et additives), donnés par le script de construction
        /// pour que leurs shaders soient dans le jeu.</summary>
        public Material Lit, Transparent, Additif;
        /// <summary>Ancien modèle unique (outils/blender/voiture.py), utilisé seulement sans les six modèles de P25 (Stade3D.Voitures.cs) ; sans aucun, les voitures en boîtes.</summary>
        public GameObject Modele;
        Vector3 axeRoue = Vector3.up;
        public static Stade3D I;

        public const int COUCHE = 8;
        const float FX = 51.2f, FZ = 41f, WH = 20f, GW = 8.9f, GH = 6.6f, GD = 8.8f, BR = 1.45f;
        static readonly Color[] EQ = { new Color32(0x3d, 0x8c, 0xff, 0xff), new Color32(0xff, 0x92, 0x33, 0xff) };

        public Lecture L;
        public RenderTexture Rt;
        /// <summary>« tv » (caméra de diffusion le long du terrain) ou « voiture » (derrière une voiture de votre équipe, vers le ballon).</summary>
        public string Vue = "tv";
        public int CamVoiture = -1;
        public bool Pret { get; private set; }

        GameObject racine;
        Camera cam;
        Transform balle;
        TrailRenderer traineeBalle;
        readonly Transform[] voitures = new Transform[6];
        readonly Transform[] flammes = new Transform[6];
        readonly TrailRenderer[] trainees = new TrailRenderer[6];
        readonly Transform[][] roues = new Transform[6][];
        /// <summary>
        /// Livrée de chaque équipe : <see cref="carrosserie"/> = carrosserie des trois voitures d'un côté, <see cref="livree"/> = masque
        /// « Club » (toit, bandes, aileron), <see cref="livreeLueur"/> = filets lumineux. Deux clubs aux couleurs bien distinctes : la
        /// carrosserie prend la couleur du club, bandes et filets lumineux la couleur du côté (bleu / orange) ; sinon (couleurs proches,
        /// inversées ou inconnues) repli : carrosserie bleue ou orange, livrée du club sur les bandes (voir <see cref="ClubDomine"/>).
        /// </summary>
        readonly Material[] livree = new Material[2], livreeLueur = new Material[2], carrosserie = new Material[2];
        /// <summary>Vrai si la couleur des clubs domine la carrosserie au match en cours.</summary>
        public bool LivreeClub { get; private set; }
        readonly float[] hauteur = new float[6];
        ParticleSystem eclats;
        Material ledMat, butLueur0, butLueur1;
        ColorAdjustments reglage;
        Bloom bloom;
        Light soleil;
        UniversalAdditionalCameraData camDonnees;
        int demW = 1280, demH = 720;
        Vector3 cible, camPos, camVit;
        float secousse, eclair;
        readonly System.Random rnd = new System.Random(77);

        void Awake() { I = this; Qualite.Change += AppliquerQualite; }

        /// <summary>
        /// Réglages du stade selon le niveau de qualité (P8) : résolution de rendu et MSAA de l'image (Taille), anticrénelage d'après-rendu,
        /// ombres douces ou nettes, bloom plein ou allégé. Haut garde le rendu d'origine.
        /// </summary>
        void AppliquerQualite()
        {
            if (!Pret) return;
            int n = Qualite.Niveau;
            camDonnees.antialiasing = n == Qualite.Bas ? AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            camDonnees.antialiasingQuality = n == Qualite.Haut ? AntialiasingQuality.High : AntialiasingQuality.Medium;
            soleil.shadows = n == Qualite.Bas ? LightShadows.Hard : LightShadows.Soft;
            // ombres douces des voitures et du ballon sur tout le terrain (la caméra de diffusion est loin) ; l'URP change avec le niveau
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp) urp.shadowDistance = n == Qualite.Bas ? 200 : 260;
            bloom.highQualityFiltering.Override(n == Qualite.Haut);
            bloom.downscale.Override(n == Qualite.Haut ? BloomDownscaleMode.Half : BloomDownscaleMode.Quarter);
            bloom.maxIterations.Override(n == Qualite.Haut ? 6 : 4);
            int w = demW, h = demH; demW = 0; Taille(w, h);
        }

        /// <summary>
        /// Le stade est prêt à montrer cette Lecture, rendu en w × h pixels. <paramref name="finA"/> : finition de la livrée
        /// achetée en Boutique (x = métal, y = lissé), comme g3Livery de js/spectacle/rendu3d.js.
        /// </summary>
        public void Activer(Lecture l, int w, int h, Color? clubA = null, Color? clubB = null, Vector2? finA = null, Vector2? finB = null)
        {
            using var _m = Mesure.Section("stade.activer");
            if (!Pret) { using (Mesure.Section("stade.construire")) Construire(); }
            LivreeClub = ClubDomine(clubA, clubB);
            Livree(0, clubA, finA); Livree(1, clubB, finB);
            if (L != null) { L.Demo -= SurDemo; L.But -= SurBut; }
            L = l; L.Demo += SurDemo; L.But += SurBut;
            ActiverArene(clubA, clubB);
            Taille(w, h);
            racine.SetActive(true); cam.enabled = true;
            cible = Vector3.zero; camPos = new Vector3(0, 44, -FZ - 64); camVit = Vector3.zero;
        }

        /// <summary>
        /// La couleur des clubs peut-elle habiller la carrosserie ? Il faut deux couleurs connues, bien distinctes (écart perçu, ou
        /// même teinte saturée sans écart de clarté), et pas « inversées » (club bleu du côté orange et club orange du côté bleu) :
        /// sinon les deux équipes se confondraient, et l'on garde les carrosseries bleue et orange.
        /// </summary>
        public static bool ClubDomine(Color? a, Color? b)
        {
            if (a == null || b == null) return false;
            Color x = a.Value, y = b.Value;
            if (Ecart(x, y) < .55f) return false;
            Color.RGBToHSV(x, out var hx, out var sx, out var vx); Color.RGBToHSV(y, out var hy, out var sy, out var vy);
            if (sx > .3f && sy > .3f && Mathf.Abs(Mathf.DeltaAngle(hx * 360, hy * 360)) < 28 && Mathf.Abs(vx - vy) < .4f) return false;
            // « inversées » seulement si chaque club porte vraiment la teinte du côté adverse (orange côté bleu ET bleu côté orange) :
            // l'ancien test (« plus proche de l'orange que du bleu ») classait un vert ou un violet comme bleu, et un club orangé contre
            // un club vert repassait en carrosseries bleue et orange (5e vérification : livrée EMB–CYC invisible)
            bool inverse = TeinteDe(hx, sx, EQ[1]) && TeinteDe(hy, sy, EQ[0]);
            return !inverse;
        }

        /// <summary>La couleur (teinte h, saturation s) a-t-elle la teinte de cette couleur de côté (à 40° près, assez saturée) ?</summary>
        static bool TeinteDe(float h, float s, Color cote)
        {
            Color.RGBToHSV(cote, out var hc, out _, out _);
            return s > .35f && Mathf.Abs(Mathf.DeltaAngle(h * 360, hc * 360)) < 40;
        }

        /// <summary>Écart de couleur perçu (« redmean », 0 à 3 environ) entre deux couleurs.</summary>
        static float Ecart(Color a, Color b)
        {
            float rm = (a.r + b.r) / 2, dr = a.r - b.r, dg = a.g - b.g, db = a.b - b.b;
            return Mathf.Sqrt((2 + rm) * dr * dr + 4 * dg * dg + (3 - rm) * db * db);
        }

        /// <summary>Couleurs du club sur les voitures d'un côté (sans couleur : un gris carbone neutre).</summary>
        void Livree(int team, Color? c, Vector2? fin = null)
        {
            var cote = EQ[team];
            if (LivreeClub && c != null)
            {
                // la couleur du club domine : carrosserie du club (jamais noire d'encre, elle disparaîtrait dans l'arène sombre),
                // bandes et filets lumineux du côté (bleu / orange) pour reconnaître l'équipe d'un coup d'œil
                var kc = c.Value;
                Color.RGBToHSV(kc, out var hc, out var sc, out var vc);
                if (vc < .2f) kc = Color.HSVToRGB(hc, sc, .2f);
                var fc = fin ?? new Vector2(.55f, .88f);   // peinture métallisée vernie (finition d'origine)
                carrosserie[team]?.SetColor("_BaseColor", kc); carrosserie[team]?.SetColor("_EmissionColor", kc * .05f);
                carrosserie[team]?.SetFloat("_Metallic", fc.x); carrosserie[team]?.SetFloat("_Smoothness", fc.y);
                livree[team]?.SetColor("_BaseColor", Color.Lerp(cote, Color.white, .08f));
                livree[team]?.SetFloat("_Metallic", .25f); livree[team]?.SetFloat("_Smoothness", .7f);
                livreeLueur[team]?.SetColor("_EmissionColor", cote * 2.6f);
                LivreeAccent(team, kc);
                return;
            }
            carrosserie[team]?.SetColor("_BaseColor", cote * .85f); carrosserie[team]?.SetColor("_EmissionColor", cote * .08f);
            carrosserie[team]?.SetFloat("_Metallic", .55f); carrosserie[team]?.SetFloat("_Smoothness", .88f);
            var k = c ?? new Color(.16f, .17f, .2f);
            // une couleur trop proche de la carrosserie se voit mal : on l'éclaircit ou on l'assombrit
            Color.RGBToHSV(k, out var h, out var sa, out var v); Color.RGBToHSV(EQ[team], out var he, out _, out _);
            if (Mathf.Abs(Mathf.DeltaAngle(h * 360, he * 360)) < 25 && sa > .3f) k = Color.HSVToRGB(h, sa * .5f, v > .5f ? v * .45f : Mathf.Min(1, v + .45f));
            livree[team]?.SetColor("_BaseColor", k);
            var f = fin ?? new Vector2(.5f, .72f); // sans livrée achetée : la finition d'origine
            livree[team]?.SetFloat("_Metallic", f.x); livree[team]?.SetFloat("_Smoothness", f.y);
            livreeLueur[team]?.SetColor("_EmissionColor", k * 2.2f);
            LivreeAccent(team, k);
        }

        public void Desactiver()
        {
            if (L != null) { L.Demo -= SurDemo; L.But -= SurBut; L = null; }
            DesactiverArene();
            if (racine != null) racine.SetActive(false);
            if (cam != null) cam.enabled = false;
        }

        public void Taille(int w, int h)
        {
            bool force = demW == 0;
            demW = w; demH = h;
            // résolution de rendu selon la qualité (l'écran du match agrandit l'image)
            w = Mathf.Clamp(Mathf.RoundToInt(w * Qualite.Echelle), 64, 3840); h = Mathf.Clamp(Mathf.RoundToInt(h * Qualite.Echelle), 64, 2160);
            if (!force && Rt != null && Rt.width == w && Rt.height == h) return;
            using var _m = Mesure.Section("stade.rendertexture");
            if (Rt != null) { cam.targetTexture = null; Rt.Release(); Destroy(Rt); }
            Rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "Stade", antiAliasing = Qualite.Msaa };
            Rt.Create();
            cam.targetTexture = Rt;
        }

        /// <summary>Position d'une voiture dans l'image (0 à 1, origine en haut à gauche), pour placer son nom ; faux si elle n'est pas visible.</summary>
        public bool Ecran(int i, out Vector2 p)
        {
            p = default;
            if (L == null || cam == null || !L.V[i].vis || L.V[i].absent) return false;
            var v = cam.WorldToViewportPoint(voitures[i].position + Vector3.up * 2.3f);
            if (v.z <= 0 || v.x < -.05f || v.x > 1.05f || v.y < -.05f || v.y > 1.05f) return false;
            p = new Vector2(v.x, 1 - v.y); return true;
        }

        /* ---------- construction ---------- */

        Material Mat(Color c, float lisse = .3f, float metal = 0, Color? emis = null, Texture tex = null)
        {
            var m = new Material(Lit);
            m.SetColor("_BaseColor", c);
            if (tex != null) m.SetTexture("_BaseMap", tex);
            m.SetFloat("_Smoothness", lisse); m.SetFloat("_Metallic", metal);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emis ?? Color.black);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            return m;
        }

        Material Lum(Material b, Color c) { var m = new Material(b); m.SetColor("_BaseColor", c); return m; }

        GameObject Boite(string nom, Transform p, Vector3 pos, Vector3 taille, Material m, Vector3? rot = null)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(g.GetComponent<Collider>());
            g.name = nom; g.layer = COUCHE; g.transform.SetParent(p, false);
            g.transform.localPosition = pos; g.transform.localScale = taille; if (rot != null) g.transform.localEulerAngles = rot.Value;
            var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off;
            return g;
        }

        GameObject Forme(string nom, Transform p, Mesh mesh, Material m)
        {
            var g = new GameObject(nom); g.layer = COUCHE; g.transform.SetParent(p, false);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off;
            return g;
        }

        static Vector2[] Octogone(float sx, float sz) => new[]
        {
            new Vector2(-sx, -.72f * sz), new Vector2(-.9f * sx, -sz), new Vector2(.9f * sx, -sz), new Vector2(sx, -.72f * sz),
            new Vector2(sx, .72f * sz), new Vector2(.9f * sx, sz), new Vector2(-.9f * sx, sz), new Vector2(-sx, .72f * sz),
        };

        void Construire()
        {
            racine = new GameObject("Stade"); racine.layer = COUCHE; racine.transform.SetParent(transform, false);
            var R = racine.transform;

            // caméra, lumière, effets
            var cgo = new GameObject("Caméra du match"); cgo.layer = COUCHE; cgo.transform.SetParent(R, false);
            cam = cgo.AddComponent<Camera>();
            cam.cullingMask = 1 << COUCHE; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color32(0x04, 0x06, 0x0b, 0xff);
            cam.fieldOfView = 36; cam.nearClipPlane = .5f; cam.farClipPlane = 900; cam.depth = -5; cam.allowHDR = true;
            var cd = camDonnees = cam.GetUniversalAdditionalCameraData();
            cd.renderPostProcessing = true; cd.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; cd.volumeLayerMask = 1 << COUCHE; cd.renderShadows = true;

            var lgo = new GameObject("Rampe"); lgo.layer = COUCHE; lgo.transform.SetParent(R, false);
            soleil = lgo.AddComponent<Light>(); soleil.type = LightType.Directional; soleil.intensity = 1.25f; soleil.color = new Color(.92f, .95f, 1f);
            soleil.cullingMask = 1 << COUCHE; soleil.shadows = LightShadows.Soft; soleil.shadowStrength = .72f; soleil.shadowNormalBias = .6f;
            lgo.transform.rotation = Quaternion.Euler(62, -28, 0);
            var l2 = new GameObject("Contre-jour"); l2.layer = COUCHE; l2.transform.SetParent(R, false);
            var cj = l2.AddComponent<Light>(); cj.type = LightType.Directional; cj.intensity = .45f; cj.color = new Color(.55f, .65f, 1f); cj.cullingMask = 1 << COUCHE; cj.shadows = LightShadows.None;
            l2.transform.rotation = Quaternion.Euler(35, 150, 0);
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(.2f, .23f, .3f);

            var vgo = new GameObject("Effets"); vgo.layer = COUCHE; vgo.transform.SetParent(R, false);
            var vol = vgo.AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 10;
            var prof = ScriptableObject.CreateInstance<VolumeProfile>();
            bloom = prof.Add<Bloom>(true); bloom.intensity.Override(1.15f); bloom.threshold.Override(1.05f); bloom.scatter.Override(.72f);
            var tm = prof.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.ACES);
            var vg = prof.Add<Vignette>(true); vg.intensity.Override(.3f); vg.smoothness.Override(.45f);
            reglage = prof.Add<ColorAdjustments>(true); reglage.postExposure.Override(.35f); reglage.contrast.Override(12f); reglage.saturation.Override(-4f);
            vol.sharedProfile = prof;

            // sol autour et terrain
            Boite("Parvis", R, new Vector3(0, -.06f, 0), new Vector3(420, .1f, 420), Mat(new Color32(0x0a, 0x0d, 0x14, 0xff), .15f));
            var oct = Octogone(FX, FZ);
            Forme("Terrain", R, Polygone(oct, 0, true), Mat(Color.white, .32f, 0, null, TextureGazon()));
            var abords = Octogone(FX + 4, FZ + 4);
            Forme("Abords", R, Polygone(abords, -.02f, false), Mat(new Color32(0x10, 0x16, 0x20, 0xff), .4f));

            // murs vitrés, liserés lumineux bleu / orange de chaque côté
            var verre = Lum(Transparent, new Color(.45f, .65f, 1f, .028f));
            var liseres = new[] { Lum(Additif, EQ[0] * .9f), Lum(Additif, EQ[1] * .9f) };
            for (int i = 0; i < 8; i++)
            {
                var a = oct[i]; var b = oct[(i + 1) % 8];
                bool fondBut = Mathf.Abs(a.x - b.x) < .01f && Mathf.Abs(a.x) > FX * .99f;
                if (fondBut)
                {
                    // le mur du fond s'ouvre sur le but
                    float sx = a.x;
                    Mur(R, new Vector2(sx, a.y), new Vector2(sx, Mathf.Sign(a.y) * GW), 0, WH, verre);
                    Mur(R, new Vector2(sx, Mathf.Sign(b.y) * GW), new Vector2(sx, b.y), 0, WH, verre);
                    Mur(R, new Vector2(sx, -GW), new Vector2(sx, GW), GH, WH, verre);
                }
                else Mur(R, a, b, 0, WH, verre);
                int cote = (a.x + b.x) < 0 ? 0 : 1;
                Ligne(R, a, b, .12f, liseres[cote]);
                Ligne(R, a, b, WH, liseres[cote]);
            }

            // buts
            for (int i = 0; i < 2; i++) But(R, i);

            // pastilles de boost
            var pastille = Mat(new Color32(0x33, 0x2a, 0x10, 0xff), .5f, 0, new Color(3.2f, 2.1f, .4f));
            var halo = Lum(Additif, new Color(1, .7f, .2f, .35f));
            foreach (var (x, z) in new[] { (-.75f, -.82f), (-.75f, .82f), (.75f, -.82f), (.75f, .82f), (0f, -.9f), (0f, .9f), (-.95f, 0f), (.95f, 0f) })
            {
                var pg = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(pg.GetComponent<Collider>());
                pg.layer = COUCHE; pg.transform.SetParent(R, false); pg.transform.localPosition = new Vector3(x * FX, .1f, z * FZ); pg.transform.localScale = new Vector3(2.4f, .1f, 2.4f);
                pg.GetComponent<MeshRenderer>().sharedMaterial = pastille;
                var hq = Forme("Halo", R, Disque(3.6f, 24), halo); hq.transform.localPosition = new Vector3(x * FX, .05f, z * FZ);
            }

            // les trois arènes (tribunes, public animé, bandeaux, écrans, lumières : Stade3D.Arenes.cs et Stade3D.Public.cs)
            ConstruireArenes(R);

            // voitures et ballon
            for (int i = 0; i < 6; i++) Voiture(R, i);
            var bgo = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(bgo.GetComponent<Collider>());
            bgo.name = "Ballon"; bgo.layer = COUCHE; bgo.transform.SetParent(R, false); bgo.transform.localScale = Vector3.one * BR * 2;
            bgo.GetComponent<MeshRenderer>().sharedMaterial = Mat(new Color(.82f, .85f, .9f), .62f, .1f, new Color(.25f, .28f, .35f), TextureBallon());
            balle = bgo.transform;
            traineeBalle = bgo.AddComponent<TrailRenderer>();
            // traînée du ballon : ruban étroit au bord adouci (texture en dégradé), qui ne fait plus un cône clair vu de derrière une voiture
            var tbm = Lum(Additif, Color.white); tbm.SetTexture("_BaseMap", TextureTrainee());
            traineeBalle.sharedMaterial = tbm; traineeBalle.time = .28f; traineeBalle.startWidth = 1.1f; traineeBalle.endWidth = 0;
            traineeBalle.startColor = new Color(1, 1, 1, .32f); traineeBalle.endColor = new Color(1, 1, 1, 0); traineeBalle.shadowCastingMode = ShadowCastingMode.Off;
            traineeBalle.minVertexDistance = .4f;

            // étincelles (démos et buts)
            var pgo = new GameObject("Étincelles"); pgo.layer = COUCHE; pgo.transform.SetParent(R, false);
            eclats = pgo.AddComponent<ParticleSystem>();
            eclats.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = eclats.main; main.loop = false; main.playOnAwake = false; main.maxParticles = 2000; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.7f, 1.8f); main.startSpeed = new ParticleSystem.MinMaxCurve(8, 30); main.startSize = new ParticleSystem.MinMaxCurve(.25f, .8f); main.gravityModifier = .9f;
            var em = eclats.emission; em.enabled = false;
            var sh = eclats.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = .6f;
            var col = eclats.colorOverLifetime; col.enabled = true;
            var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, .6f), new GradientAlphaKey(0, 1) });
            col.color = gr;
            var pr = pgo.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = Doux(Lum(Additif, Color.white)); pr.shadowCastingMode = ShadowCastingMode.Off;
            pr.renderMode = ParticleSystemRenderMode.Stretch; pr.velocityScale = .03f; pr.lengthScale = 1.4f;
            CreerEffetsVoitures(R);

            SetCouche(racine);
            racine.SetActive(false);
            Pret = true;
            AppliquerQualite();
        }

        static void SetCouche(GameObject g) { g.layer = COUCHE; foreach (Transform t in g.transform) SetCouche(t.gameObject); }

        void Mur(Transform R, Vector2 a, Vector2 b, float y0, float y1, Material m)
        {
            var mesh = new Mesh();
            mesh.vertices = new[] { new Vector3(a.x, y0, a.y), new Vector3(b.x, y0, b.y), new Vector3(b.x, y1, b.y), new Vector3(a.x, y1, a.y) };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2, 0, 1, 2, 0, 2, 3 };
            mesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            Forme("Mur", R, mesh, m);
        }

        void Ligne(Transform R, Vector2 a, Vector2 b, float y, Material m)
        {
            var mid = (a + b) / 2; var d = b - a;
            var g = Boite("Liseré", R, new Vector3(mid.x, y, mid.y), new Vector3(d.magnitude, .22f, .22f), m);
            g.transform.localRotation = Quaternion.Euler(0, -Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, 0);
        }

        void But(Transform R, int i)
        {
            float sx = i == 0 ? -1 : 1; var c = EQ[i];
            var cadre = Mat(c * .6f, .6f, .3f, c * 4.5f);
            var fond = Mat(new Color32(0x06, 0x08, 0x0d, 0xff), .1f, 0, c * .12f);
            float x0 = sx * FX, x1 = sx * (FX + GD);
            Boite("Poteau", R, new Vector3(x0, GH / 2, -GW), new Vector3(.5f, GH, .5f), cadre);
            Boite("Poteau", R, new Vector3(x0, GH / 2, GW), new Vector3(.5f, GH, .5f), cadre);
            Boite("Barre", R, new Vector3(x0, GH, 0), new Vector3(.5f, .5f, GW * 2 + .5f), cadre);
            // fond sombre (le filet clair s'y détache), toit et côtés en filet : la cage se lit de la caméra de diffusion
            Boite("Fond", R, new Vector3(x1 + sx * .2f, GH / 2, 0), new Vector3(.3f, GH, GW * 2), fond);
            Boite("Sol du but", R, new Vector3((x0 + x1) / 2, .02f, 0), new Vector3(GD, .04f, GW * 2), fond);
            // montants arrière et barres du toit : le filet est tendu sur un cadre
            var tube = Mat(new Color(.75f, .78f, .84f), .6f, .7f, c * .3f);
            foreach (float z in new[] { -GW, GW })
            {
                Boite("Montant", R, new Vector3(x1, GH / 2, z), new Vector3(.22f, GH, .22f), tube);
                Boite("Barre", R, new Vector3((x0 + x1) / 2, GH, z), new Vector3(GD, .22f, .22f), tube);
            }
            Boite("Barre", R, new Vector3(x1, GH, 0), new Vector3(.22f, .22f, GW * 2), tube);
            var lueur = Lum(Additif, new Color(c.r, c.g, c.b, .16f));
            if (i == 0) butLueur0 = lueur; else butLueur1 = lueur;
            var q = Boite("Lueur", R, new Vector3(x0 + sx * .3f, GH / 2, 0), new Vector3(.05f, GH, GW * 2), lueur);
            // filet : mailles en losange (texture alpha à mipmaps, matériau sans élimination des faces : vu des deux côtés)
            if (texFilet == null) texFilet = TextureFilet();
            var filet = Lum(Transparent, new Color(Mathf.Lerp(c.r, 1, .72f), Mathf.Lerp(c.g, 1, .72f), Mathf.Lerp(c.b, 1, .72f), .9f));
            filet.SetTexture("_BaseMap", texFilet);
            Forme("Filet", R, MaillageFilet(x0, x1), filet).GetComponent<MeshRenderer>().receiveShadows = false;
        }

        void Voiture(Transform R, int i)
        {
            int team = i < 3 ? 0 : 1; var c = EQ[team];
            var v = new GameObject("Voiture " + i); v.layer = COUCHE; v.transform.SetParent(R, false);
            if (carrosserie[team] == null) { carrosserie[team] = Mat(c * .85f, .88f, .55f, c * .08f, TexturePaillettes()); carrosserie[team].SetTextureScale("_BaseMap", new Vector2(PAILLETTES, PAILLETTES)); }
            var corps = carrosserie[team];
            var noir = Mat(new Color32(0x12, 0x14, 0x18, 0xff), .55f, .2f);
            var vitre = Mat(new Color32(0x0a, 0x10, 0x1c, 0xff), .95f, .1f, new Color(.02f, .04f, .08f));
            var neon = Mat(c, .5f, 0, c * 5f);
            if (livree[team] == null) { livree[team] = Mat(new Color(.16f, .17f, .2f), .72f, .5f); livreeLueur[team] = Mat(Color.white, .5f, 0, Color.white); }
            var club = livree[team]; var clubL = livreeLueur[team];
            if (AvecModeles || Modele != null) VoitureModele(v, i, corps, club, clubL, noir, vitre, neon);
            else {
            // carrosserie basse et large, capot plongeant, cabine reculée, aileron
            Boite("Châssis", v.transform, new Vector3(0, .72f, -.1f), new Vector3(2.3f, .62f, 4.4f), corps);
            Boite("Capot", v.transform, new Vector3(0, .82f, 1.55f), new Vector3(2.1f, .32f, 1.5f), corps, new Vector3(9, 0, 0));
            Boite("Cabine", v.transform, new Vector3(0, 1.32f, -.55f), new Vector3(1.8f, .62f, 2f), vitre, new Vector3(-4, 0, 0));
            Boite("Toit", v.transform, new Vector3(0, 1.66f, -.75f), new Vector3(1.7f, .1f, 1.4f), club);
            Boite("Aileron", v.transform, new Vector3(0, 1.55f, -2.2f), new Vector3(2.2f, .1f, .55f), club, new Vector3(-8, 0, 0));
            // deux bandes de course sur le capot et l'arrière, et un liseré lumineux sous la vitre
            foreach (var x in new[] { -.32f, .32f })
            {
                Boite("Bande", v.transform, new Vector3(x, .99f, 1.577f), new Vector3(.22f, .02f, 1.46f), club, new Vector3(9, 0, 0));
                Boite("Bande", v.transform, new Vector3(x, 1.04f, -1.9f), new Vector3(.22f, .02f, .58f), club);
            }
            Boite("Liseré", v.transform, new Vector3(0, 1.05f, .47f), new Vector3(1.84f, .05f, .05f), clubL);
            Boite("Pied", v.transform, new Vector3(-.7f, 1.25f, -2.15f), new Vector3(.12f, .5f, .3f), noir);
            Boite("Pied", v.transform, new Vector3(.7f, 1.25f, -2.15f), new Vector3(.12f, .5f, .3f), noir);
            Boite("Néon", v.transform, new Vector3(-1.16f, .75f, -.1f), new Vector3(.06f, .12f, 3.8f), neon);
            Boite("Néon", v.transform, new Vector3(1.16f, .75f, -.1f), new Vector3(.06f, .12f, 3.8f), neon);
            Boite("Phares", v.transform, new Vector3(0, .82f, 2.3f), new Vector3(1.8f, .14f, .06f), Mat(Color.white, .5f, 0, new Color(4, 4, 3.6f)));
            Boite("Feux", v.transform, new Vector3(0, .82f, -2.32f), new Vector3(1.9f, .12f, .06f), Mat(Color.red, .5f, 0, new Color(3, .2f, .2f)));
            roues[i] = new Transform[4];
            int k = 0;
            foreach (var (x, z) in new[] { (-1.12f, 1.35f), (1.12f, 1.35f), (-1.12f, -1.45f), (1.12f, -1.45f) })
            {
                var w = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(w.GetComponent<Collider>());
                w.name = "Roue"; w.layer = COUCHE; w.transform.SetParent(v.transform, false);
                w.transform.localPosition = new Vector3(x, .52f, z); w.transform.localRotation = Quaternion.Euler(0, 0, 90); w.transform.localScale = new Vector3(1.04f, .2f, 1.04f);
                w.GetComponent<MeshRenderer>().sharedMaterial = noir;
                roues[i][k++] = w.transform;
            }
            }
            var lueur = Forme("Lueur", v.transform, Disque(2.8f, 20), Lum(Additif, new Color(c.r, c.g, c.b, .4f)));
            lueur.transform.localPosition = new Vector3(0, .06f, 0); lueur.transform.localScale = new Vector3(1, 1, 1.6f);
            voitures[i] = v.transform;
            // flamme de boost à chaque sortie d'échappement et traînée (P25, Stade3D.Effets.cs)
            CreerBoost(v.transform, i, c);
            trainees[i] = CreerTrainee(v.transform, i, c);
        }

        /* ---------- maillages et textures faits par le code ---------- */

        static Texture2D texFilet;
        /// <summary>Taille d'une maille du filet (m) : assez grande pour se lire de loin sans moirage.</summary>
        const float MAILLE = .85f;

        /// <summary>Filet d'une cage : toit, deux côtés et fond, UV en mailles (la texture se répète).</summary>
        static Mesh MaillageFilet(float x0, float x1)
        {
            float s = Mathf.Sign(x1), xi = x0 + s * .3f, xf = x1 - s * .05f, prof = Mathf.Abs(xf - xi), haut = GH - .05f;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float lu, float lv)
            {
                int i = v.Count; v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                uv.Add(Vector2.zero); uv.Add(new Vector2(lu / MAILLE, 0)); uv.Add(new Vector2(lu / MAILLE, lv / MAILLE)); uv.Add(new Vector2(0, lv / MAILLE));
                t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3);
            }
            Quad(new Vector3(xi, haut, -GW), new Vector3(xf, haut, -GW), new Vector3(xf, haut, GW), new Vector3(xi, haut, GW), prof, GW * 2);
            foreach (float z in new[] { -GW + .05f, GW - .05f })
                Quad(new Vector3(xi, 0, z), new Vector3(xf, 0, z), new Vector3(xf, haut, z), new Vector3(xi, haut, z), prof, haut);
            Quad(new Vector3(xf, 0, -GW), new Vector3(xf, 0, GW), new Vector3(xf, haut, GW), new Vector3(xf, haut, -GW), GW * 2, haut);
            var m = new Mesh { name = "Filet" };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        /// <summary>Maille du filet (64 × 64, répétée) : cordes en losange au bord adouci, transparent entre les cordes.</summary>
        static Texture2D TextureFilet()
        {
            const int W = 64;
            var t = new Texture2D(W, W, TextureFormat.RGBA32, true) { name = "Filet", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8 };
            var px = new Color32[W * W];
            for (int y = 0; y < W; y++)
                for (int x = 0; x < W; x++)
                {
                    float fx = x + .5f, fy = y + .5f;
                    // distance (px) aux deux familles de diagonales x + y = k·W et x − y = k·W
                    float d1 = Mathf.Abs(Mathf.Repeat(fx + fy + W / 2f, W) - W / 2f) * .7071f, d2 = Mathf.Abs(Mathf.Repeat(fx - fy + W / 2f, W) - W / 2f) * .7071f;
                    float a = Mathf.Clamp01(3.4f - Mathf.Min(d1, d2));
                    float k = Mathf.Max(d1, d2) < 4 ? 1 : .9f;   // nœuds un peu plus clairs
                    px[y * W + x] = new Color(k, k, k, a);
                }
            t.SetPixels32(px); t.Apply(true);
            return t;
        }

        static Mesh Polygone(Vector2[] pts, float y, bool uvTerrain)
        {
            var m = new Mesh();
            var v = new Vector3[pts.Length + 1]; var uv = new Vector2[pts.Length + 1];
            v[0] = new Vector3(0, y, 0); uv[0] = new Vector2(.5f, .5f);
            for (int i = 0; i < pts.Length; i++)
            {
                v[i + 1] = new Vector3(pts[i].x, y, pts[i].y);
                uv[i + 1] = uvTerrain ? new Vector2(pts[i].x / (2 * FX) + .5f, pts[i].y / (2 * FZ) + .5f) : new Vector2(pts[i].x / 120, pts[i].y / 120);
            }
            var t = new List<int>();
            for (int i = 0; i < pts.Length; i++) { t.Add(0); t.Add(1 + (i + 1) % pts.Length); t.Add(1 + i); }
            m.vertices = v; m.uv = uv; m.triangles = t.ToArray(); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        static Mesh Disque(float r, int n)
        {
            var pts = new Vector2[n];
            for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n; pts[i] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r); }
            var m = Polygone(pts, 0, false);
            // dégradé : centre opaque, bord transparent
            var c = new Color[n + 1]; c[0] = Color.white; for (int i = 1; i <= n; i++) c[i] = new Color(1, 1, 1, 0);
            m.colors = c;
            return m;
        }

        /// <summary>Gazon à bandes, lignes blanches, moitiés légèrement teintées : 1024 × 820, même dessin que la vue de haut.</summary>
        Texture2D TextureGazon()
        {
            int W = 1024, H = 820;
            var t = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, anisoLevel = 8, name = "Gazon" };
            var px = new Color32[W * H];
            Color g0 = new Color32(0x16, 0x5d, 0x37, 0xff), g1 = new Color32(0x1a, 0x6c, 0x40, 0xff);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float fx = x / (float)W * 2 - 1;
                    int band = Mathf.FloorToInt((fx + 1) * 7);
                    var c = band % 2 == 0 ? g0 : g1;
                    c = Color.Lerp(c, fx < 0 ? EQ[0] : EQ[1], .045f);
                    float n = (float)rnd.NextDouble() * .035f - .017f;
                    px[y * W + x] = new Color(c.r + n, c.g + n, c.b + n, 1);
                }
            void Point(float fx, float fy, float r, Color c)
            {
                int cx = Mathf.RoundToInt((fx + 1) / 2 * (W - 1)), cy = Mathf.RoundToInt((fy + 1) / 2 * (H - 1)); int ri = Mathf.CeilToInt(r);
                for (int dy = -ri; dy <= ri; dy++) for (int dx = -ri; dx <= ri; dx++)
                    {
                        int xx = cx + dx, yy = cy + dy; if (xx < 0 || yy < 0 || xx >= W || yy >= H) continue;
                        float d = Mathf.Sqrt(dx * dx + dy * dy); if (d > r) continue;
                        float a = Mathf.Clamp01(r - d) * c.a; var o = (Color)px[yy * W + xx]; px[yy * W + xx] = Color.Lerp(o, c, a);
                    }
            }
            void Trait(Vector2 a, Vector2 b, float e, Color c) { int n = Mathf.CeilToInt(Vector2.Distance(a, b) * 700); for (int i = 0; i <= n; i++) { var p = Vector2.Lerp(a, b, i / (float)n); Point(p.x, p.y, e, c); } }
            var blanc = new Color(1, 1, 1, .85f); var doux = new Color(1, 1, 1, .5f);
            var oct = Octogone(1, 1);
            for (int i = 0; i < 8; i++) Trait(oct[i] * .985f, oct[(i + 1) % 8] * .985f, 2.2f, blanc);
            Trait(new Vector2(0, -1), new Vector2(0, 1), 1.8f, doux);
            for (int i = 0; i < 160; i++) { float a = i * Mathf.PI * 2 / 160; Point(Mathf.Cos(a) * .2f * FZ / FX, Mathf.Sin(a) * .2f, 1.8f, doux); }
            Point(0, 0, 4, blanc);
            for (int s = -1; s <= 1; s += 2)
            {
                Trait(new Vector2(s, -.42f), new Vector2(s * .8f, -.42f), 1.6f, doux);
                Trait(new Vector2(s * .8f, -.42f), new Vector2(s * .8f, .42f), 1.6f, doux);
                Trait(new Vector2(s * .8f, .42f), new Vector2(s, .42f), 1.6f, doux);
            }
            t.SetPixels32(px); t.Apply(true);
            return t;
        }

        Texture2D TextureBallon()
        {
            int W = 256, H = 128;
            var t = new Texture2D(W, H, TextureFormat.RGBA32, true) { name = "Ballon" };
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = x / (float)W * 8, v = y / (float)H * 4;
                    bool hex = (Mathf.FloorToInt(u) + Mathf.FloorToInt(v)) % 2 == 0;
                    float bord = Mathf.Min(Mathf.Abs(u - Mathf.Round(u)), Mathf.Abs(v - Mathf.Round(v)));
                    var c = hex ? new Color(.92f, .94f, .97f) : new Color(.7f, .74f, .8f);
                    if (bord < .04f) c = new Color(.25f, .28f, .33f);
                    px[y * W + x] = c;
                }
            t.SetPixels32(px); t.Apply(true);
            return t;
        }

        /* ---------- chaque image ---------- */

        static Vector3 Monde(float x, float y, float h = 0) => new Vector3(x * FX, h, -y * FZ);

        void SurDemo(Vector2 p, int i)
        {
            var w = Monde(p.x, p.y, 1);
            Eclater(w, 70, new[] { new Color(1, .55f, .12f), new Color(1, .85f, .35f), new Color(.3f, .32f, .36f), Color.white }, 1);
            Secouer(.4f);
        }

        void SurBut(int cote, Vector2 p)
        {
            if (cote < 0) return;
            var w = new Vector3((cote == 0 ? 1 : -1) * (FX + 2), 3, -p.y * FZ);
            Eclater(w, Particules(320), new[] { EQ[cote] * 1.6f, Color.Lerp(EQ[cote], Color.white, .5f) * 1.4f, Color.white * 1.5f, new Color(1.5f, 1.3f, .5f) }, 1.6f);
            Secouer(.7f); eclair = AnimReduites ? .4f : 1;
            EffetBut(cote, w);
        }

        /// <summary>Ajoute du trauma à la caméra (touche 0,15 ; démo 0,4 ; but 0,7 ; plafond 1).</summary>
        public void Secouer(float t) { if (!SansSecousse) secousse = Mathf.Min(1, secousse + t); }
        /// <summary>Réglage d'accessibilité (#413) : pas de secousse de la caméra.</summary>
        public static bool SansSecousse;

        void Eclater(Vector3 p, int n, Color[] cols, float force)
        {
            var ep = new ParticleSystem.EmitParams();
            for (int i = 0; i < n; i++)
            {
                ep.position = p + UnityEngine.Random.insideUnitSphere * .8f;
                var d = UnityEngine.Random.onUnitSphere; d.y = Mathf.Abs(d.y) * 1.2f + .2f;
                ep.velocity = d * UnityEngine.Random.Range(8f, 28f) * force;
                ep.startColor = cols[i % cols.Length];
                ep.startSize = UnityEngine.Random.Range(.25f, .75f);
                ep.startLifetime = UnityEngine.Random.Range(.7f, 1.8f);
                eclats.Emit(ep, 1);
            }
        }

        void LateUpdate()
        {
            if (!Pret || L == null || !racine.activeSelf) return;
            float now = Time.unscaledTime, dt = Mathf.Min(.05f, Time.unscaledDeltaTime);
            var bw = Monde(L.Balle.x, L.Balle.y, BR + L.Z * 46);
            balle.gameObject.SetActive(!L.CacheBalle);
            if (!L.CacheBalle)
            {
                var avant = balle.localPosition;
                balle.localPosition = bw;
                var dep = bw - avant;
                if (dep.sqrMagnitude > .0001f) balle.Rotate(Vector3.Cross(Vector3.up, dep).normalized, dep.magnitude / BR * Mathf.Rad2Deg, Space.World);
            }
            traineeBalle.emitting = !L.CacheBalle && L.Avance(now) < 1;

            for (int i = 0; i < 6; i++)
            {
                var c = L.V[i]; var t = voitures[i];
                bool on = c.vis && !c.absent;
                if (t.gameObject.activeSelf != on) { t.gameObject.SetActive(on); trainees[i].Clear(); }
                if (!on) continue;
                // saut vers le ballon quand il est en l'air et tout près
                float dbx = c.x - L.Balle.x, dby = c.y - L.Balle.y;
                bool saute = !L.CacheBalle && L.Z > .07f && dbx * dbx + dby * dby < .012f;
                hauteur[i] = Mathf.Lerp(hauteur[i], saute ? (BR + L.Z * 46) * .8f : 0, dt * (saute ? 4 : 6));
                t.localPosition = Monde(c.x, c.y, hauteur[i]);
                var dir = new Vector3(Mathf.Cos(c.a), 0, -Mathf.Sin(c.a));
                var tangage = saute ? -18f : Mathf.Clamp(-c.s * 4, -6, 0);
                t.localRotation = Quaternion.LookRotation(dir) * Quaternion.Euler(tangage, 0, 0);
                MajModele(i, c);
                // vue voiture : la traînée et les braises de la voiture suivie filaient vers la caméra, juste derrière elle, et
                // couvraient le bas de l'image d'une grande nappe bleue (la caméra suit toujours une voiture de votre équipe, côté bleu)
                Boost(i, L.Rapide(c), now, dt, !(Vue == "voiture" && i == CamVoiture));
                foreach (var w in roues[i]) w.Rotate(axeRoue, c.s * FX * dt / .52f * Mathf.Rad2Deg, Space.Self);
            }

            EffetsVoitures(now, dt);
            // bandeaux lumineux qui défilent, lueur des buts qui respire
            ledMat.SetTextureOffset("_BaseMap", new Vector2(now * .18f, 0));
            ledMat.SetTextureOffset("_EmissionMap", new Vector2(now * .18f, 0));
            Lumieres(now, dt);
            MajArene(now, dt);

            // caméra : entrée des équipes et ralenti multi-angles (P16, Stade3D.Realisation.cs), sinon la caméra du match
            if (!Realiser(now, dt, bw)) CameraDuMatch(dt, bw);
            // après toutes les caméras (match, entrée, ralenti) : l'écran géant ne passe jamais sous le bandeau du score TV
            MasquerEcrans();
        }

        /// <summary>Caméra du match : diffusion le long du terrain, ou derrière une voiture de votre équipe ; tremblement « trauma ».</summary>
        void CameraDuMatch(float dt, Vector3 bw)
        {
            Vector3 voulu, pos;
            int suivie = CamVoiture >= 0 && CamVoiture < 6 && L.V[CamVoiture].vis && !L.V[CamVoiture].absent ? CamVoiture : -1;
            if (Vue == "voiture" && suivie >= 0)
            {
                var v = voitures[suivie].localPosition;
                var vb = bw - v; vb.y = 0; if (vb.sqrMagnitude < .01f) vb = voitures[suivie].forward;
                vb.Normalize();
                pos = v - vb * 14 + Vector3.up * 5.5f;
                // reste dans l'arène : derrière une voiture collée à son mur (engagement, gardien), la caméra passait derrière le mur et l'image restait vide (QA #367)
                pos.x = Mathf.Clamp(pos.x, -FX + 2, FX - 2); pos.z = Mathf.Clamp(pos.z, -FZ + 2, FZ - 2);
                pos = DansLesCoins(pos);
                voulu = Vector3.Lerp(v + Vector3.up * 2, bw, .65f);
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 62, dt * 3);
            }
            else
            {
                // panoramique borné : l'image est plus large que l'arène, sans borne elle montrait le vide à côté d'un but
                voulu = new Vector3(Mathf.Clamp(bw.x * .82f, -20f, 20f), 2 + bw.y * .35f, bw.z * .55f);
                pos = new Vector3(voulu.x * .85f, 44, -FZ - 64);
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 36, dt * 3);
            }
            if (couper) { camPos = pos; cible = voulu; camVit = Vector3.zero; couper = false; }
            cible = Vector3.Lerp(cible, voulu, 1 - Mathf.Exp(-dt * 3.2f));
            camPos = Vector3.SmoothDamp(camPos, pos, ref camVit, .35f, Mathf.Infinity, dt);
            // tremblement « trauma » : décalage = trauma² × amplitude, bruit de Perlin continu (pas de saut d'une image à l'autre)
            float tt = Time.unscaledTime * 22, a2 = secousse * secousse * 1.1f;
            var sh = secousse > 0 ? new Vector3(Mathf.PerlinNoise(tt, 1.3f) - .5f, Mathf.PerlinNoise(4.7f, tt) - .5f, Mathf.PerlinNoise(tt, 9.1f) - .5f) * 2 * a2 : Vector3.zero;
            cam.transform.localPosition = camPos + sh;
            cam.transform.LookAt(transform.TransformPoint(cible));
            secousse = Mathf.Max(0, secousse - dt * 1.4f);
            eclair = Mathf.Max(0, eclair - dt * 1.8f);
            reglage.postExposure.value = expoBase + eclair * 1.1f;
        }

        /// <summary>
        /// Garde la caméra dans l'octogone : le rectangle seul la laissait passer derrière les pans coupés des coins, et l'image
        /// était vue à travers la vitre teintée et ses liserés bleus. Bord du pan coupé : |z|/FZ + 2,8·|x|/FX ≤ 3,52 (marge comprise).
        /// </summary>
        static Vector3 DansLesCoins(Vector3 p)
        {
            float u = Mathf.Abs(p.x) / FX, w = Mathf.Abs(p.z) / FZ, e = w + 2.8f * u - 3.38f;
            if (e <= 0) return p;
            u -= 2.8f * e / 8.84f; w -= e / 8.84f;
            return new Vector3(Mathf.Sign(p.x) * u * FX, p.y, Mathf.Sign(p.z) * w * FZ);
        }

        void OnDestroy() { Qualite.Change -= AppliquerQualite; Qualite.Change -= QualiteArene; if (Rt != null) Rt.Release(); }
    }
}
