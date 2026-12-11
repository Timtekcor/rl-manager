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
        /// Livrée de chaque équipe (règle AAA de lisibilité, passes 2 et 3) : <see cref="carrosserie"/> = carrosserie des trois voitures
        /// d'un côté, TOUJOURS bleu électrique (côté 0) ou orange franc (côté 1), quelles que soient les couleurs des clubs ;
        /// <see cref="livree"/> = masque « Club » (toit, bandes, aileron) : un neutre (perle, graphite, noir) ou une nuance de la couleur
        /// du côté, jamais une couleur concurrente (<see cref="LivreeNeutre"/>) ; la couleur propre du club n'apparaît qu'en petit,
        /// sur l'écusson du toit et le filet de l'aileron (masque « Ecusson ») ; <see cref="livreeLueur"/> = filets lumineux et liseré
        /// des pneus, couleur du côté. Voir <see cref="Livree"/>.
        /// </summary>
        readonly Material[] livree = new Material[2], livreeLueur = new Material[2], carrosserie = new Material[2];
        /// <summary>
        /// Peinture de carrosserie de chaque côté (albédo, sRGB). Passe 3 (jury : « l'orange vire au rouge foncé ») : l'orange visé à
        /// l'écran est ~#FF7A1A ; l'albédo est plus jaune (#FF8422) parce que le tonemapping ACES et le contraste écrasent le canal vert
        /// dans les tons moyens et sombres d'une arène de nuit (un #FF660A sortait #B00000 à #CE2700). Le bleu est tiré vers le cyan
        /// (#1466FF au lieu de #125AFF) pour ne pas virer au violet sous la lumière magenta du studio.
        /// </summary>
        static readonly Color[] PEINTURE = { new Color32(0x14, 0x66, 0xff, 0xff), new Color32(0xff, 0x84, 0x22, 0xff) };
        /// <summary>
        /// Métal et lueur propre (part de l'albédo, en linéaire) de la peinture des côtés : peu de métal (la part diffuse porte la teinte,
        /// un métal reflète l'arène sombre et la teinte s'éteint), une lueur qui ancre la teinte quand l'éclairage est faible ou coloré.
        /// </summary>
        const float METAL_PEINTURE = .12f, LUEUR_PEINTURE = .22f;
        /// <summary>Toujours faux depuis la passe 2 (la carrosserie garde la couleur du côté) ; gardé pour les appels existants.</summary>
        public bool LivreeClub { get; private set; }
        readonly float[] hauteur = new float[6];
        ParticleSystem eclats;
        ReflectionProbe sonde;
        /// <summary>Images à attendre avant de rendre la sonde de reflets (0 : rien à faire) : les voitures doivent être placées.</summary>
        int sondeA;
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
        /// ombres douces ou nettes, bloom plein ou allégé. Lumière, reflets du sol et gazon par niveau : QualiteLumiere (Stade3D.Lumiere.cs).
        /// </summary>
        void AppliquerQualite()
        {
            if (!Pret) return;
            int n = Qualite.Niveau;
            camDonnees.antialiasing = n == Qualite.Bas ? AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            camDonnees.antialiasingQuality = n == Qualite.Haut ? AntialiasingQuality.High : AntialiasingQuality.Medium;
            soleil.shadows = n == Qualite.Bas ? LightShadows.Hard : LightShadows.Soft;
            // ombres des voitures et du ballon : distance et cascades suivent ensuite le cadrage (MajLumiere) ; carte d'ombre 1024 /
            // 1 cascade en Bas, 2048 / 2 en Moyen, 4096 / 4 en Haut (Assets/Settings/*_RPAsset) ; l'URP change avec le niveau
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                urp.shadowDistance = n == Qualite.Bas ? 200 : 220;
                // passe 2 (jury : « Bas très flou ») : la résolution réduite n'est plus agrandie en bilinéaire par l'interface, mais
                // par URP avec FSR 1 (reconstruction des contours + netteté RCAS), dans la texture du stade à la taille de l'écran ;
                // même nombre de pixels ombrés qu'avant, une passe plein écran de plus (bon marché, même sur un GPU intégré)
                urp.renderScale = Qualite.Echelle;
                urp.upscalingFilter = Qualite.Echelle < .99f ? UpscalingFilterSelection.FSR : UpscalingFilterSelection.Auto;
                urp.fsrOverrideSharpness = true; urp.fsrSharpness = n == Qualite.Bas ? .9f : .8f;
            }
            bloom.highQualityFiltering.Override(n == Qualite.Haut);
            bloom.downscale.Override(n == Qualite.Haut ? BloomDownscaleMode.Half : BloomDownscaleMode.Quarter);
            bloom.maxIterations.Override(n == Qualite.Haut ? 6 : 4);
            // sonde de reflets de l'arène : plus fine en Haut (reflets nets sur les carrosseries)
            if (sonde != null) { sonde.resolution = n == Qualite.Haut ? 256 : n == Qualite.Moyen ? 128 : 64; sondeA = Mathf.Max(sondeA, 1); }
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
            LivreeClub = false;
            if (L != null) { L.Demo -= SurDemo; L.But -= SurBut; }
            L = l; L.Demo += SurDemo; L.But += SurBut;
            if (Jaquette) { Remplissage = 1; Ferveur = 1; } // jaquette : Grand Dôme plein, public debout
            ActiverArene(clubA, clubB);
            Etalonner();
            // livrée après l'arène et son étalonnage : la peinture compense l'étalonnage de l'arène choisie (PeintureCompensee)
            Livree(0, clubA, finA); Livree(1, clubB, finB);
            Taille(w, h);
            racine.SetActive(true); cam.enabled = true;
            if (sonde != null) { sonde.backgroundColor = cam.backgroundColor; sondeA = 3; }
            cible = Vector3.zero; camPos = new Vector3(0, 44, -FZ - 64); camVit = Vector3.zero;
        }

        /// <summary>La couleur (teinte h, saturation s) a-t-elle la teinte de cette couleur de côté (à 40° près, assez saturée) ?</summary>
        static bool TeinteDe(float h, float s, Color cote)
        {
            Color.RGBToHSV(cote, out var hc, out _, out _);
            return s > .35f && Mathf.Abs(Mathf.DeltaAngle(h * 360, hc * 360)) < 40;
        }

        /// <summary>
        /// Couleurs des voitures d'un côté. La carrosserie ne change jamais : bleu électrique ou orange franc (<see cref="PEINTURE"/>,
        /// compensée selon l'étalonnage de l'arène), peinture vernie à paillettes, peu de métal et une lueur propre qui garde la teinte
        /// dans l'ombre. Le masque Club (bandes, toit, aileron) prend un neutre ou une nuance du côté tiré de la couleur du club
        /// (<see cref="LivreeNeutre"/>) ; la couleur du club elle-même va sur l'écusson et le filet (<see cref="LivreeLisible"/>, qui
        /// neutralise une teinte du camp adverse) ; filets lumineux et liseré des pneus à la couleur du côté.
        /// La finition achetée (<paramref name="fin"/> : x = métal, y = lissé) s'applique entière à la livrée, bornée sur la carrosserie.
        /// </summary>
        void Livree(int team, Color? c, Vector2? fin = null)
        {
            var cote = EQ[team];
            var f = fin ?? new Vector2(.5f, .72f); // sans livrée achetée : la finition d'origine
            Peindre(carrosserie[team], PeintureCompensee(PEINTURE[team]), fin == null ? METAL_PEINTURE : Mathf.Clamp(f.x, .05f, .3f),
                fin == null ? .86f : Mathf.Clamp(f.y, .62f, .94f), LUEUR_PEINTURE);
            var club0 = c ?? new Color(.16f, .17f, .2f);
            var k = LivreeNeutre(club0, PEINTURE[team]);
            livree[team]?.SetColor("_BaseColor", k);
            livree[team]?.SetFloat("_Metallic", Mathf.Min(f.x, .45f)); livree[team]?.SetFloat("_Smoothness", f.y);
            livreeLueur[team]?.SetColor("_EmissionColor", cote * 2.6f);
            clubVu[team] = c != null ? LivreeLisible(club0, team) : (Color?)null;
            LivreeAccent(team, k);
        }

        /// <summary>
        /// Couleur de livrée (club, accent) lisible sur la carrosserie de ce côté : une teinte proche du camp adverse (club orangé,
        /// bronze ou rouge chez les bleus ; club bleu chez les orange) devient un neutre perle ou graphite à peine teinté, pour ne
        /// jamais faire croire à l'autre équipe ; une teinte proche de la carrosserie est éclaircie ou assombrie pour rester visible.
        /// </summary>
        static Color LivreeLisible(Color k, int team)
        {
            Color.RGBToHSV(k, out var h, out var s, out var v);
            if (TeinteDe(h, s, EQ[1 - team])) return Color.HSVToRGB(h, s * .12f, v > .45f ? .9f : .16f);
            Color.RGBToHSV(EQ[team], out var he, out _, out _);
            if (Mathf.Abs(Mathf.DeltaAngle(h * 360, he * 360)) < 25 && s > .3f) return Color.HSVToRGB(h, s * .5f, v > .5f ? v * .45f : Mathf.Min(1, v + .45f));
            return k;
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
            // texture à la taille de l'image affichée : la résolution réduite de Bas et Moyen est faite par URP (renderScale + FSR 1,
            // AppliquerQualite), plus par un agrandissement bilinéaire de l'interface
            w = Mathf.Clamp(w, 64, 3840); h = Mathf.Clamp(h, 64, 2160);
            // passe 26 (vitrine noire) : la vitrine de l'accueil rend dans une texture SANS MSAA (lissage par le SMAA de la caméra) ; une
            // texture MSAA copiée par Graphics.Blit puis relue n'est pas résolue sur toutes les cartes (image à 0). Le match garde son MSAA.
            int aa = lecVitrine != null && L == lecVitrine ? 1 : Qualite.Msaa;
            if (!force && Rt != null && Rt.width == w && Rt.height == h && Rt.antiAliasing == aa) return;
            using var _m = Mesure.Section("stade.rendertexture");
            if (Rt != null) { cam.targetTexture = null; Rt.Release(); Destroy(Rt); }
            Rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = L != null && L == lecVitrine ? "Stade (vitrine)" : "Stade", antiAliasing = aa };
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
            cd.stopNaN = true; // un NaN (reflet HDR, projecteur très fort) étalé par le bloom rendait l'image noire (tuile Carrière en Haut)

            var lgo = new GameObject("Rampe"); lgo.layer = COUCHE; lgo.transform.SetParent(R, false);
            soleil = lgo.AddComponent<Light>(); soleil.type = LightType.Directional; soleil.intensity = 1.25f; soleil.color = new Color(.92f, .95f, 1f);
            soleil.cullingMask = 1 << COUCHE; soleil.shadows = LightShadows.Soft; soleil.shadowStrength = .72f; soleil.shadowNormalBias = .6f;
            lgo.transform.rotation = Quaternion.Euler(62, -28, 0);
            // passe AAA 4 (jury : « ombres détachées ») : biais propres à la rampe (ceux de l'URP, 0,1 / 0,5, décollaient l'ombre des
            // roues sur les grandes cascades de la vue de diffusion) ; l'ombre de contact (Stade3D.Contact.cs) fait le reste
            var sld = soleil.GetUniversalAdditionalLightData();
            if (sld != null) { sld.usePipelineSettings = false; soleil.shadowBias = .06f; soleil.shadowNormalBias = .35f; }
            var l2 = new GameObject("Contre-jour"); l2.layer = COUCHE; l2.transform.SetParent(R, false);
            var cj = l2.AddComponent<Light>(); cj.type = LightType.Directional; cj.intensity = .45f; cj.color = new Color(.55f, .65f, 1f); cj.cullingMask = 1 << COUCHE; cj.shadows = LightShadows.None;
            l2.transform.rotation = Quaternion.Euler(35, 150, 0);
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(.2f, .23f, .3f);

            var vgo = new GameObject("Effets"); vgo.layer = COUCHE; vgo.transform.SetParent(R, false);
            var vol = vgo.AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 10;
            var prof = ScriptableObject.CreateInstance<VolumeProfile>();
            bloom = prof.Add<Bloom>(true); bloom.intensity.Override(1.15f); bloom.threshold.Override(1.1f); bloom.scatter.Override(.62f);
            var tm = prof.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.ACES);
            // vignette légère et ronde (cadre « caméra de diffusion », pas un tunnel)
            var vg = prof.Add<Vignette>(true); vg.intensity.Override(.24f); vg.smoothness.Override(.38f); vg.rounded.Override(false);
            // noirs un peu plus profonds et légèrement froids (contraste de stade de nuit), sans toucher aux hautes lumières
            lgg = prof.Add<LiftGammaGain>(true); lgg.lift.Override(new Vector4(.985f, 1f, 1.03f, -.018f));
            // ombres / tons moyens / hautes lumières : étalonnage par arène (Stade3D.Lumiere.cs, Etalonner)
            smh = prof.Add<ShadowsMidtonesHighlights>(true);
            reglage = prof.Add<ColorAdjustments>(true); reglage.postExposure.Override(.35f); reglage.contrast.Override(12f); reglage.saturation.Override(-4f);
            vol.sharedProfile = prof;

            // sonde de reflets en temps réel (rendue une fois par match, quand les voitures sont à l'engagement) : carrosseries,
            // sol brillant et poteaux reflètent l'arène réelle (projecteurs, écrans, rubans LED, public) au lieu d'un ciel peint
            var sgo = new GameObject("Sonde de reflets"); sgo.layer = COUCHE; sgo.transform.SetParent(R, false); sgo.transform.localPosition = new Vector3(0, 12, -6);
            sonde = sgo.AddComponent<ReflectionProbe>();
            sonde.mode = ReflectionProbeMode.Realtime; sonde.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            sonde.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing; sonde.hdr = true; sonde.resolution = 128;
            sonde.size = new Vector3(1500, 800, 1500); sonde.boxProjection = false; sonde.importance = 1; sonde.intensity = 1;
            sonde.cullingMask = 1 << COUCHE; sonde.clearFlags = ReflectionProbeClearFlags.SolidColor; sonde.backgroundColor = Color.black;
            sonde.nearClipPlane = .5f; sonde.farClipPlane = 1500; sonde.shadowDistance = 0;

            // sol autour et terrain
            Boite("Parvis", R, new Vector3(0, -.06f, 0), new Vector3(420, .1f, 420), Mat(new Color32(0x0a, 0x0d, 0x14, 0xff), .15f));
            var oct = Octogone(FX, FZ);
            // gazon synthétique : peu brillant (un léger lustre sous les projecteurs), toute la matière est dans la texture
            // passe 3 : relief (touffes, sens de tonte, lignes) et voile de brins en Moyen et Haut (Stade3D.Lumiere.cs, ReliefGazon)
            gazonMaillage = Polygone(oct, 0, true);
            gazonMat = Mat(Color.white, .24f, 0, null, TextureGazon());
            Forme("Terrain", R, gazonMaillage, gazonMat);
            var abords = Octogone(FX + 4, FZ + 4);
            // bord du terrain en résine sombre lustrée : il reflète bandeaux et liserés (sonde du sol en Haut)
            Forme("Abords", R, Polygone(abords, -.02f, false), Mat(new Color32(0x0e, 0x13, 0x1c, 0xff), .68f, .1f));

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

            // pastilles de boost (lot A) : socle de métal sombre, plateau gravé à anneau et cœur lumineux (texture d'émission),
            // halo doux au sol ; l'ancien cylindre à émission pleine devenait un disque blanc saturé une fois passé au bloom
            var texPast = TexturePastille();
            var socle = Mat(new Color(.07f, .07f, .08f), .55f, .75f);
            var plateau = Mat(new Color(.5f, .42f, .26f), .7f, .4f, new Color(2.1f, 1.3f, .32f), texPast);
            plateau.SetTexture("_EmissionMap", texPast);
            var halo = Lum(Additif, new Color(1, .68f, .22f, .2f));
            var disquePast = DisqueUV(1.18f, 32);
            foreach (var (x, z) in PASTILLES)
            {
                var pg = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(pg.GetComponent<Collider>());
                pg.name = "Pastille"; pg.layer = COUCHE; pg.transform.SetParent(R, false); pg.transform.localPosition = new Vector3(x * FX, .06f, z * FZ); pg.transform.localScale = new Vector3(2.7f, .06f, 2.7f);
                var pr0 = pg.GetComponent<MeshRenderer>(); pr0.sharedMaterial = socle; pr0.shadowCastingMode = ShadowCastingMode.Off;
                var dq = Forme("Plateau", R, disquePast, plateau); dq.transform.localPosition = new Vector3(x * FX, .14f, z * FZ);
                var hq = Forme("Halo", R, Disque(3.4f, 32), halo); hq.transform.localPosition = new Vector3(x * FX, .04f, z * FZ);
            }

            // les trois arènes (tribunes, public animé, bandeaux, écrans, lumières : Stade3D.Arenes.cs et Stade3D.Public.cs)
            ConstruireArenes(R);
            // lumières des LED, sonde du sol (Stade3D.Lumiere.cs)
            ConstruireLumiere(R);

            // voitures et ballon
            for (int i = 0; i < 6; i++) Voiture(R, i);
            var bgo = CreerBallon(R);   // panneaux, coutures et liseré : Stade3D.Ballon.cs
            balle = bgo.transform;
            traineeBalle = bgo.AddComponent<TrailRenderer>();
            // traînée du ballon : ruban étroit au bord adouci (texture en dégradé), qui ne fait plus un cône clair vu de derrière une voiture
            // passe 3 : ruban blanc chaud au-dessus du seuil du bloom (lueur), qui n'apparaît qu'au-delà d'une certaine vitesse
            // (largeur, durée et intensité suivent la vitesse : MajTraineeBalle, Stade3D.Ballon.cs)
            var tbm = Lum(Additif, new Color(1.8f, 1.62f, 1.36f)); tbm.SetTexture("_BaseMap", TextureTrainee());
            traineeBalle.sharedMaterial = tbm; traineeBalle.time = .28f; traineeBalle.startWidth = 1.5f; traineeBalle.endWidth = 0;
            traineeBalle.widthCurve = new AnimationCurve(new Keyframe(0, 1), new Keyframe(.25f, .7f), new Keyframe(1, 0));
            traineeBalle.startColor = new Color(1, .93f, .8f, 0); traineeBalle.endColor = new Color(1, .85f, .62f, 0); traineeBalle.shadowCastingMode = ShadowCastingMode.Off;
            traineeBalle.minVertexDistance = .4f; traineeBalle.numCapVertices = 2; traineeBalle.emitting = false;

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
            CreerOmbresContact(R);

            SetCouche(racine);
            racine.SetActive(false);
            Pret = true;
            AppliquerQualite();
            // relief du gazon fait pendant le chargement (préchauffage), pas à la première image du match
            ReliefGazon(Qualite.Niveau != Qualite.Bas);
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

        /// <summary>
        /// Une cage (passe 2, jury : « caissons blancs épais, filet en damier moiré ») : poteaux et barre fins, ronds à 16 pans et
        /// chanfreinés (métal clair qui prend les reflets de l'arène, à peine teinté), filet de LED à la couleur du camp sur la face
        /// avant (une ligne fine que le bloom fait briller, plus un gros pavé blanc saturé), cadre arrière en tubes fins, fond sombre
        /// éclairé de l'intérieur à la couleur du camp (bandes de LED au pied et en haut du fond, flaque de lumière au sol de la
        /// cage). Plus aucun plan lumineux en travers de l'entrée du but : vu de la caméra du ralenti placée dans la cage, il teignait
        /// toute l'image en orange (ralenti-2).
        /// </summary>
        void But(Transform R, int i)
        {
            float sx = i == 0 ? -1 : 1; var c = EQ[i];
            float x0 = sx * FX, x1 = sx * (FX + GD);
            const float RP = .19f, RT = .085f;
            // poteaux et barre : un seul maillage, métal clair verni
            var cadre = Mat(new Color(.8f, .82f, .86f), .82f, .75f, c * .16f);
            var mc = new MaillageTubes();
            mc.Tube(new Vector3(x0, 0, -GW), new Vector3(x0, GH + RP, -GW), RP);
            mc.Tube(new Vector3(x0, 0, GW), new Vector3(x0, GH + RP, GW), RP);
            mc.Tube(new Vector3(x0, GH, -GW - RP), new Vector3(x0, GH, GW + RP), RP);
            Forme("Cadre du but", R, mc.Maillage("Cadre du but"), cadre).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
            // filets de LED à la couleur du camp, sur la face intérieure des poteaux et sous la barre
            var led = Mat(c * .4f, .5f, 0, c * 3.4f);
            float xi = x0 + sx * .02f;
            Boite("LED du but", R, new Vector3(xi, GH / 2, -GW + RP * .92f), new Vector3(.07f, GH - .1f, .05f), led);
            Boite("LED du but", R, new Vector3(xi, GH / 2, GW - RP * .92f), new Vector3(.07f, GH - .1f, .05f), led);
            Boite("LED du but", R, new Vector3(xi, GH - RP * .92f, 0), new Vector3(.07f, .05f, GW * 2 - RP * 2), led);
            // passe AAA 5 (jury n°4 : « but posé sur le gazon comme une cage de foot ») : le but est encastré dans le mur de l'arène.
            // Portique en métal sombre dans le plan du mur (montants de 1,2 m et linteau, en retrait derrière la ligne), filet de LED
            // à la couleur du camp sur son bord extérieur, et un caisson opaque (côtés et plafond, juste derrière le filet) : le but
            // se lit comme une niche dans le mur, plus comme une cage posée devant le public. Le fond, lui, s'éclaire (couleur du camp).
            const float MONTANT = 1.2f, PROF_PORTIQUE = .6f, LINTEAU = 1.1f;
            var portique = Mat(new Color(.075f, .082f, .1f), .78f, .75f);
            float xp = x0 + sx * PROF_PORTIQUE / 2, zm = GW + RP + MONTANT / 2, hp = GH + RP + LINTEAU;
            foreach (float s in new[] { -1f, 1f })
                Boite("Portique", R, new Vector3(xp, hp / 2, s * zm), new Vector3(PROF_PORTIQUE, hp, MONTANT), portique).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
            Boite("Portique", R, new Vector3(xp, GH + RP + LINTEAU / 2, 0), new Vector3(PROF_PORTIQUE, LINTEAU, 2 * (GW + RP + MONTANT)), portique).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
            var ledPortique = Mat(c * .4f, .5f, 0, c * 2.8f);
            float xl = x0 - sx * .02f, zl = GW + RP + MONTANT - .07f;
            foreach (float s in new[] { -1f, 1f }) Boite("LED du portique", R, new Vector3(xl, hp / 2, s * zl), new Vector3(.05f, hp, .07f), ledPortique);
            Boite("LED du portique", R, new Vector3(xl, hp - .07f, 0), new Vector3(.05f, .07f, 2 * zl), ledPortique);
            // trait fin sous le linteau, au-dessus de la barre : la bouche du but est soulignée de lumière
            Boite("LED du portique", R, new Vector3(xl, GH + RP + .06f, 0), new Vector3(.05f, .04f, 2 * (GW + RP)), ledPortique);
            var caisson = Mat(new Color(.028f, .032f, .045f), .45f, .3f, c * .05f);
            float xc = (x0 + x1) / 2 + sx * PROF_PORTIQUE / 2, lc = GD - PROF_PORTIQUE + .25f;
            foreach (float s in new[] { -1f, 1f }) Boite("Caisson du but", R, new Vector3(xc, (GH + .4f) / 2, s * (GW + .35f)), new Vector3(lc, GH + .4f, .1f), caisson);
            Boite("Caisson du but", R, new Vector3(xc, GH + .4f, 0), new Vector3(lc, .1f, 2 * GW + .8f), caisson).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
            // fond lumineux (passe AAA 5 : plus fort, sous le seuil du bloom) ; le filet clair s'y détache ; sol du but
            var fond = Mat(new Color32(0x06, 0x08, 0x0d, 0xff), .25f, 0, c * .38f);
            Boite("Fond", R, new Vector3(x1 + sx * .2f, GH / 2, 0), new Vector3(.3f, GH, GW * 2), fond);
            Boite("Sol du but", R, new Vector3((x0 + x1) / 2, .02f, 0), new Vector3(GD, .04f, GW * 2), Mat(new Color32(0x08, 0x0a, 0x10, 0xff), .55f, .2f, c * .05f));
            // lumière intérieure : deux bandes de LED sur le fond (pied et haut), qui éclairent la cage à la couleur du camp
            var ledFond = Mat(c * .3f, .5f, 0, c * 1.8f);
            Boite("LED du fond", R, new Vector3(x1 + sx * .02f, .25f, 0), new Vector3(.06f, .12f, GW * 2 - .4f), ledFond);
            Boite("LED du fond", R, new Vector3(x1 + sx * .02f, GH - .3f, 0), new Vector3(.06f, .08f, GW * 2 - .4f), ledFond);
            // cadre arrière en tubes fins : le filet est tendu dessus
            var tube = Mat(new Color(.7f, .73f, .78f), .7f, .75f, c * .08f);
            var mt = new MaillageTubes();
            foreach (float z in new[] { -GW, GW })
            {
                mt.Tube(new Vector3(x1, 0, z), new Vector3(x1, GH, z), RT);
                mt.Tube(new Vector3(x0, GH, z), new Vector3(x1, GH, z), RT);
            }
            mt.Tube(new Vector3(x1, GH, -GW), new Vector3(x1, GH, GW), RT);
            Forme("Tubes du but", R, mt.Maillage("Tubes du but"), tube);
            // flaque de lumière au sol de la cage (additive, horizontale : jamais en travers de la vue)
            var lueur = Lum(Additif, new Color(c.r, c.g, c.b, .22f));
            if (i == 0) butLueur0 = lueur; else butLueur1 = lueur;
            var fl = Forme("Lueur du but", R, Disque(1, 24), lueur);
            fl.transform.localPosition = new Vector3((x0 + x1) / 2 + sx * .6f, .06f, 0); fl.transform.localScale = new Vector3(GD * .62f, 1, GW * 1.05f);
            // filet : mailles hexagonales fines (texture alpha à mipmaps, vue des deux côtés), voile léger presque blanc
            if (texFilet == null) texFilet = TextureFilet();
            // passe AAA 5 : voile plus léger (le motif chargeait l'image de près)
            var filet = Lum(Transparent, new Color(Mathf.Lerp(c.r, 1, .82f), Mathf.Lerp(c.g, 1, .82f), Mathf.Lerp(c.b, 1, .82f), .55f));
            filet.SetTexture("_BaseMap", texFilet);
            Forme("Filet", R, MaillageFilet(x0, x1), filet).GetComponent<MeshRenderer>().receiveShadows = false;
        }

        /// <summary>Tubes ronds (16 pans, normales lisses) à bouts chanfreinés, fusionnés en un maillage (poteaux, barres, rampes).</summary>
        sealed class MaillageTubes
        {
            readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
            readonly List<int> t = new List<int>();

            public void Tube(Vector3 a, Vector3 b, float r, int pans = 16)
            {
                var ax = b - a; float l = ax.magnitude; if (l < 1e-4f) return; ax /= l;
                var u = Vector3.Cross(ax, Mathf.Abs(ax.y) < .9f ? Vector3.up : Vector3.right).normalized; var w = Vector3.Cross(ax, u);
                float ch = Mathf.Min(r * .35f, l * .25f);
                // anneaux : bout a (rayon réduit, chanfrein), corps, bout b
                var anneaux = new[] { (0f, r - ch), (ch, r), (l - ch, r), (l, r - ch) };
                int b0 = v.Count;
                foreach (var (d, rr) in anneaux)
                    for (int k = 0; k < pans; k++)
                    {
                        float ang = k * Mathf.PI * 2 / pans; var dir = u * Mathf.Cos(ang) + w * Mathf.Sin(ang);
                        v.Add(a + ax * d + dir * rr);
                        // normales : radiales au corps, inclinées sur les chanfreins (le reflet glisse sur l'arête)
                        n.Add(d <= 0 || d >= l ? (dir - ax * (d <= 0 ? 1 : -1)).normalized : dir);
                    }
                for (int s = 0; s < 3; s++)
                    for (int k = 0; k < pans; k++)
                    {
                        int k1 = (k + 1) % pans, p0 = b0 + s * pans, p1 = p0 + pans;
                        t.Add(p0 + k); t.Add(p1 + k); t.Add(p0 + k1); t.Add(p0 + k1); t.Add(p1 + k); t.Add(p1 + k1);
                    }
                // bouchons plats
                for (int e = 0; e < 2; e++)
                {
                    int c0 = v.Count; var cn = e == 0 ? -ax : ax;
                    v.Add(e == 0 ? a : b); n.Add(cn);
                    int ring = b0 + (e == 0 ? 0 : 3 * pans);
                    for (int k = 0; k < pans; k++) { v.Add(v[ring + k]); n.Add(cn); }
                    for (int k = 0; k < pans; k++)
                    {
                        int k1 = (k + 1) % pans;
                        if (e == 0) { t.Add(c0); t.Add(c0 + 1 + k); t.Add(c0 + 1 + k1); } else { t.Add(c0); t.Add(c0 + 1 + k1); t.Add(c0 + 1 + k); }
                    }
                }
            }

            public Mesh Maillage(string nom)
            {
                var m = new Mesh { name = nom }; m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0); m.RecalculateBounds(); return m;
            }
        }

        void Voiture(Transform R, int i)
        {
            int team = i < 3 ? 0 : 1; var c = EQ[team];
            var v = new GameObject("Voiture " + i); v.layer = COUCHE; v.transform.SetParent(R, false);
            // carrosserie toujours à la couleur du côté (Livree) : bleu électrique ou orange vif, jamais la couleur du club
            if (carrosserie[team] == null)
            {
                carrosserie[team] = Mat(PEINTURE[team], .86f, METAL_PEINTURE, null, TexturePaillettes());
                carrosserie[team].SetTextureScale("_BaseMap", new Vector2(PAILLETTES, PAILLETTES));
                Peindre(carrosserie[team], PEINTURE[team], METAL_PEINTURE, .86f, LUEUR_PEINTURE);
            }
            var corps = carrosserie[team];
            var noir = Mat(new Color32(0x12, 0x14, 0x18, 0xff), .55f, .2f);
            var vitre = Mat(new Color32(0x0a, 0x10, 0x1c, 0xff), .95f, .1f, new Color(.02f, .04f, .08f));
            var neon = Mat(c, .5f, 0, c * 5f);
            if (livree[team] == null) { livree[team] = Mat(new Color(.16f, .17f, .2f), .72f, .5f); livreeLueur[team] = Mat(c, .5f, 0, c * 2.6f); }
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
            // halo au sol à la couleur du côté (lecture des équipes en vue large), un peu plus présent depuis la passe 2
            var lueur = Forme("Lueur", v.transform, Disque(2.9f, 20), Lum(Additif, new Color(c.r, c.g, c.b, .48f)));
            lueur.transform.localPosition = new Vector3(0, .06f, 0); lueur.transform.localScale = new Vector3(1, 1, 1.6f);
            voitures[i] = v.transform;
            // flamme de boost à chaque sortie d'échappement et traînée (P25, Stade3D.Effets.cs)
            CreerBoost(v.transform, i, c);
            trainees[i] = CreerTrainee(v.transform, i, c);
        }

        /* ---------- maillages et textures faits par le code ---------- */

        /// <summary>Places des pastilles de boost (fractions de FX, FZ).</summary>
        static readonly (float, float)[] PASTILLES = { (-.75f, -.82f), (-.75f, .82f), (.75f, -.82f), (.75f, .82f), (0f, -.9f), (0f, .9f), (-.95f, 0f), (.95f, 0f) };

        static Texture2D texFilet;
        /// <summary>Largeur d'une maille hexagonale du filet (m, d'un plat à l'autre) ; la texture en montre 2 × 2 en largeur.</summary>
        const float MAILLE = .68f;
        /// <summary>Hauteur de la tuile de texture rapportée à sa largeur (réseau hexagonal : √3, arrondi à la texture 128 × 224).</summary>
        const float HEX_V = 1.75f;

        /// <summary>Filet d'une cage : toit, deux côtés et fond, UV en mailles (la texture se répète).</summary>
        static Mesh MaillageFilet(float x0, float x1)
        {
            float s = Mathf.Sign(x1), xi = x0 + s * .3f, xf = x1 - s * .05f, prof = Mathf.Abs(xf - xi), haut = GH - .05f;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            float mu = MAILLE * 2, mv = MAILLE * 2 * HEX_V;
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float lu, float lv)
            {
                int i = v.Count; v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                uv.Add(Vector2.zero); uv.Add(new Vector2(lu / mu, 0)); uv.Add(new Vector2(lu / mu, lv / mv)); uv.Add(new Vector2(0, lv / mv));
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

        /// <summary>
        /// Maille du filet (passe 2) : réseau hexagonal fin (128 × 224, 2 × 2 mailles en largeur), cordes de 7 px au bord adouci
        /// (≈ 5 cm), blanches partout (pas de frange sombre dans les mipmaps), transparent entre les cordes. Les cordes ne sont pas alignées sur une grille carrée (plus de
        /// damier) ; mipmaps filtrées en moyenne de couverture, biais +0,5 et anisotropie 4 : au loin le filet devient un voile
        /// régulier, sans moiré avec la grille des pixels.
        /// </summary>
        static Texture2D TextureFilet()
        {
            const int W = 128, H = 224;
            var t = new Texture2D(W, H, TextureFormat.RGBA32, true) { name = "Filet", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4, mipMapBias = .5f };
            var px = new Color32[W * H];
            // unités : largeur d'une maille (plat à plat) = 1 ; la tuile fait 2 × 2·HEX_V
            // passe AAA 5 : fils plus fins (moins denses de près), mailles plus grandes (MAILLE)
            float sx = 2f / W, sy = 2f * HEX_V / H, ep = .032f;
            float Hex(float x, float y) { x = Mathf.Abs(x); y = Mathf.Abs(y); return Mathf.Max(x, x * .5f + y * .866f); }
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float px0 = (x + .5f) * sx, py0 = (y + .5f) * sy, dmin = 9;
                    // centres du réseau (deux grilles décalées), voisins de la tuile compris (texture répétée sans couture)
                    for (int j = -1; j <= 3; j++)
                        for (int i = -1; i <= 3; i++)
                        {
                            dmin = Mathf.Min(dmin, Hex(px0 - i, py0 - j * HEX_V));
                            dmin = Mathf.Min(dmin, Hex(px0 - i - .5f, py0 - (j + .5f) * HEX_V));
                        }
                    float e = .5f - dmin;                     // distance au bord de la maille
                    float a = Mathf.Clamp01((ep - e) / sx + .5f);
                    px[y * W + x] = new Color(1, 1, 1, a * .85f);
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

        /// <summary>Disque plat (normale vers le haut) à UV carrées : la texture couvre le disque (pastilles de boost).</summary>
        static Mesh DisqueUV(float r, int n)
        {
            var pts = new Vector2[n];
            for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n; pts[i] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r); }
            var m = Polygone(pts, 0, false);
            var uv = new Vector2[n + 1]; uv[0] = new Vector2(.5f, .5f);
            for (int i = 0; i < n; i++) uv[i + 1] = new Vector2(pts[i].x / (2 * r) + .5f, pts[i].y / (2 * r) + .5f);
            m.uv = uv;
            return m;
        }

        /// <summary>
        /// Plateau d'une pastille de boost (128 × 128, émission) : anneau extérieur lumineux, six rainures rayonnantes à peine
        /// allumées, cœur hexagonal vif ; le reste sombre (le métal du plateau). Bords adoucis d'un pixel, mipmaps.
        /// </summary>
        static Texture2D TexturePastille()
        {
            const int W = 128;
            var t = new Texture2D(W, W, TextureFormat.RGBA32, true) { name = "Pastille", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 8 };
            var px = new Color32[W * W];
            for (int y = 0; y < W; y++)
                for (int x = 0; x < W; x++)
                {
                    float dx = (x + .5f) / W * 2 - 1, dy = (y + .5f) / W * 2 - 1, r = Mathf.Sqrt(dx * dx + dy * dy), px1 = 2f / W;
                    float Bande(float r0, float r1) => Mathf.Clamp01((r - r0) / px1 + .5f) * Mathf.Clamp01((r1 - r) / px1 + .5f);
                    // anneau extérieur, filet intérieur plus fin
                    float v = Bande(.8f, .93f) * 1f + Bande(.66f, .7f) * .45f;
                    // cœur hexagonal (distance « hexagone » : max des trois projections)
                    float ax = Mathf.Abs(dx), ay = Mathf.Abs(dy);
                    float hex = Mathf.Max(ay * .866f + ax * .5f, ax);
                    v = Mathf.Max(v, Mathf.Clamp01((.3f - hex) / px1 + .5f) * .95f);
                    // six rainures rayonnantes entre le cœur et l'anneau
                    float ang = Mathf.Atan2(dy, dx), sect = Mathf.Abs(Mathf.Repeat(ang / (Mathf.PI / 3) + .5f, 1) - .5f) * (Mathf.PI / 3) * r;
                    if (r > .36f && r < .64f) v = Mathf.Max(v, Mathf.Clamp01((.022f - sect) / px1 + .5f) * .35f);
                    // halo intérieur très doux autour du cœur : le plateau semble éclairé par dessous
                    v = Mathf.Max(v, Mathf.Exp(-r * r * 9) * .25f);
                    float k = Mathf.Lerp(.06f, 1, v);
                    px[y * W + x] = new Color(k, k, k, 1);
                }
            t.SetPixels32(px); t.Apply(true);
            return t;
        }

        /// <summary>
        /// Gazon synthétique de stade (lot A), 2048 × 1640, même dessin que la vue de haut : 16 bandes de tonte en long et un damier
        /// léger en travers, fibres (bruit fin, que les mipmaps fondent au loin), variations lentes de teinte, usure devant les
        /// buts et au rond central, flaques de lumière des projecteurs « cuites » (centre plus clair, coins plus sombres : la
        /// hiérarchie de lumière tient même en qualité Bas, sans lumière en plus), lignes blanches nettes tracées à la distance
        /// exacte du trait (bord adouci d'un pixel : pas d'escalier). Filtrage trilinéaire et anisotrope 16× : les lignes
        /// restent fines et nettes en vue rasante.
        /// </summary>
        Texture2D TextureGazon()
        {
            const int W = 2048, H = 1640, G = 8;
            var t = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, anisoLevel = 16, filterMode = FilterMode.Trilinear, name = "Gazon" };
            var px = new Color32[W * H];
            var lignes = gazonLignes = new byte[W * H];
            Color g0 = new Color32(0x1a, 0x58, 0x30, 0xff), g1 = new Color32(0x22, 0x6a, 0x3a, 0xff), use = new Color(.34f, .42f, .22f);
            // termes séparables (x, y), calculés une fois par colonne et par ligne
            var fxA = new float[W]; var poolX = new float[W]; var useX = new float[W]; var bandeX = new float[W];
            for (int x = 0; x < W; x++)
            {
                float fx = (x + .5f) / W * 2 - 1; fxA[x] = fx;
                poolX[x] = Mathf.Exp(-fx * fx * .75f);
                useX[x] = Mathf.Exp(-(Mathf.Abs(fx) - .9f) * (Mathf.Abs(fx) - .9f) / .004f) + Mathf.Exp(-fx * fx / .01f) * .6f;
                bandeX[x] = Mathf.FloorToInt((fx + 1) * 8) % 2;
            }
            var poolY = new float[H]; var useY = new float[H]; var travY = new float[H];
            for (int y = 0; y < H; y++)
            {
                float fy = (y + .5f) / H * 2 - 1;
                poolY[y] = Mathf.Exp(-fy * fy * 1.1f);
                useY[y] = Mathf.Exp(-fy * fy / .06f);
                travY[y] = Mathf.FloorToInt((fy + 1) * 5) % 2 == 0 ? -1 : 1;
            }
            // variations lentes (bruit de Perlin sur une grille grossière, interpolée)
            int gw = W / G + 2, gh = H / G + 2; var lent = new float[gw * gh];
            for (int j = 0; j < gh; j++) for (int i = 0; i < gw; i++) lent[j * gw + i] = Mathf.PerlinNoise(i * .055f + 11.3f, j * .055f + 4.1f) - .5f + (Mathf.PerlinNoise(i * .21f + 3, j * .21f + 9) - .5f) * .5f;
            uint graine = 2463534242u;
            for (int y = 0; y < H; y++)
            {
                int j = y / G; float ty = (y % G) / (float)G;
                for (int x = 0; x < W; x++)
                {
                    int i = x / G; float tx = (x % G) / (float)G;
                    float l = Mathf.Lerp(Mathf.Lerp(lent[j * gw + i], lent[j * gw + i + 1], tx), Mathf.Lerp(lent[(j + 1) * gw + i], lent[(j + 1) * gw + i + 1], tx), ty);
                    graine ^= graine << 13; graine ^= graine >> 17; graine ^= graine << 5;
                    float fibre = ((graine & 0xFFFF) / 65535f - .5f);
                    float fx = fxA[x];
                    var c = bandeX[x] == 0 ? g0 : g1;
                    c *= 1 + travY[y] * .028f;
                    c = Color.Lerp(c, fx < 0 ? EQ[0] : EQ[1], .03f);
                    float u = Mathf.Clamp01(useX[x] * useY[y]) * (.55f + l);
                    c = Color.Lerp(c, use, Mathf.Clamp01(u) * .22f);
                    // passe 3 : flaque des projecteurs plus marquée (centre plus clair, bords plus sombres), variations lentes plus
                    // visibles (teinte et valeur : un gazon vivant, pas une moquette)
                    float pool = .78f + .3f * poolX[x] * poolY[y];
                    c = Color.Lerp(c, l > 0 ? new Color(.16f, .36f, .17f) : new Color(.12f, .34f, .24f), Mathf.Abs(l) * .35f);
                    float k = pool * (1 + l * .14f) * (1 + fibre * .11f);
                    px[y * W + x] = new Color(c.r * k, c.g * k, c.b * k, 1);
                }
            }
            Vector2 Px(Vector2 f) => new Vector2((f.x + 1) / 2 * W, (f.y + 1) / 2 * H);
            void Peindre(int xx, int yy, float a, Color c)
            {
                if (a <= 0) return;
                var o = (Color)px[yy * W + xx]; px[yy * W + xx] = Color.Lerp(o, new Color(c.r, c.g, c.b, 1), a * c.a);
                // couverture des lignes, pour leur relief (Stade3D.Lumiere.cs)
                byte b = (byte)(Mathf.Clamp01(a) * 255); if (b > lignes[yy * W + xx]) lignes[yy * W + xx] = b;
            }
            // trait (a → b, coordonnées terrain −1..1), demi-largeur e en pixels, couverture exacte au pixel
            void Trait(Vector2 fa, Vector2 fb, float e, Color c)
            {
                Vector2 A = Px(fa), B = Px(fb), AB = B - A; float l2 = Mathf.Max(1e-4f, AB.sqrMagnitude);
                int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(A.x, B.x) - e - 2)), x1 = Mathf.Min(W - 1, Mathf.CeilToInt(Mathf.Max(A.x, B.x) + e + 2));
                int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(A.y, B.y) - e - 2)), y1 = Mathf.Min(H - 1, Mathf.CeilToInt(Mathf.Max(A.y, B.y) + e + 2));
                for (int yy = y0; yy <= y1; yy++)
                    for (int xx = x0; xx <= x1; xx++)
                    {
                        var p = new Vector2(xx + .5f, yy + .5f); float k = Mathf.Clamp01(Vector2.Dot(p - A, AB) / l2);
                        Peindre(xx, yy, Mathf.Clamp01(e + .5f - Vector2.Distance(p, A + AB * k)), c);
                    }
            }
            void Cercle(Vector2 fc, float rx, float ry, float e, Color c)
            {
                Vector2 C = Px(fc); float rpx = rx / 2 * W, rpy = ry / 2 * H;
                int x0 = Mathf.Max(0, Mathf.FloorToInt(C.x - rpx - e - 2)), x1 = Mathf.Min(W - 1, Mathf.CeilToInt(C.x + rpx + e + 2));
                int y0 = Mathf.Max(0, Mathf.FloorToInt(C.y - rpy - e - 2)), y1 = Mathf.Min(H - 1, Mathf.CeilToInt(C.y + rpy + e + 2));
                for (int yy = y0; yy <= y1; yy++)
                    for (int xx = x0; xx <= x1; xx++)
                    {
                        float dx = xx + .5f - C.x, dy = (yy + .5f - C.y) * rpx / Mathf.Max(1, rpy), d = Mathf.Sqrt(dx * dx + dy * dy);
                        Peindre(xx, yy, Mathf.Clamp01(e + .5f - Mathf.Abs(d - rpx)), c);
                    }
            }
            void Point(Vector2 fc, float r, Color c)
            {
                Vector2 C = Px(fc);
                for (int yy = Mathf.Max(0, (int)(C.y - r - 2)); yy <= Mathf.Min(H - 1, (int)(C.y + r + 2)); yy++)
                    for (int xx = Mathf.Max(0, (int)(C.x - r - 2)); xx <= Mathf.Min(W - 1, (int)(C.x + r + 2)); xx++)
                        Peindre(xx, yy, Mathf.Clamp01(r + .5f - Vector2.Distance(new Vector2(xx + .5f, yy + .5f), C)), c);
            }
            // usure autour des pastilles de boost (passages répétés) : anneau plus terne et jaunâtre, plus marqué près du socle
            foreach (var (bx, bz) in PASTILLES)
            {
                Vector2 C = Px(new Vector2(bx, bz)); float rm = 5.2f * W / (2 * FX);
                for (int yy = Mathf.Max(0, (int)(C.y - rm)); yy <= Mathf.Min(H - 1, (int)(C.y + rm)); yy++)
                    for (int xx = Mathf.Max(0, (int)(C.x - rm)); xx <= Mathf.Min(W - 1, (int)(C.x + rm)); xx++)
                    {
                        float d = Vector2.Distance(new Vector2(xx + .5f, yy + .5f), C) / rm;
                        if (d >= 1) continue;
                        float a = Mathf.SmoothStep(0, 1, 1 - d) * .32f;
                        var o = (Color)px[yy * W + xx]; px[yy * W + xx] = Color.Lerp(o, new Color(o.r * .9f + .045f, o.g * .82f + .03f, o.b * .7f, 1), a);
                    }
            }
            // 20 px par mètre : bord du terrain 0,4 m, autres lignes 0,3 m (lisibles depuis la caméra de diffusion)
            var blanc = new Color(.93f, .95f, .93f, .92f); var doux = new Color(.9f, .93f, .9f, .62f);
            var oct = Octogone(1, 1);
            for (int i = 0; i < 8; i++) Trait(oct[i] * .985f, oct[(i + 1) % 8] * .985f, 4f, blanc);
            Trait(new Vector2(0, -1), new Vector2(0, 1), 3f, doux);
            Cercle(Vector2.zero, .2f * FZ / FX, .2f, 3f, doux);
            Point(Vector2.zero, 7, blanc);
            for (int s = -1; s <= 1; s += 2)
            {
                Trait(new Vector2(s, -.42f), new Vector2(s * .8f, -.42f), 3f, doux);
                Trait(new Vector2(s * .8f, -.42f), new Vector2(s * .8f, .42f), 3f, doux);
                Trait(new Vector2(s * .8f, .42f), new Vector2(s, .42f), 3f, doux);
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
            // passe AAA 5 (jury n°4 : « le bandeau BUT cache l'explosion ») : explosion centrée à hauteur de la barre (et non à 3 m) :
            // la boule, la bulle et les gerbes montent dans le haut de l'image, au-dessus du bandeau
            var w = new Vector3((cote == 0 ? 1 : -1) * (FX + 2), GH * .95f, -p.y * FZ);
            Eclater(w, Particules(320), new[] { EQ[cote] * 1.6f, Color.Lerp(EQ[cote], Color.white, .5f) * 1.4f, Color.white * 1.5f, new Color(1.5f, 1.3f, .5f) }, 1.6f);
            // flash bref et neutre (passe 2 : jamais toute l'image d'une couleur)
            Secouer(.7f); eclair = AnimReduites ? .2f : .45f;   // passe AAA 4 : flash d'exposition plus court et moins blanc (l'éclair est dans la boule et la lumière)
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
            float now = Lecture.Maintenant, dt = Mathf.Min(.05f, Time.unscaledDeltaTime);
            var bw = Monde(L.Balle.x, L.Balle.y, BR + L.Z * 46);
            if (Jaquette) bw = J_BALLE; // passe 16 : plan de jaquette (-imagecle, Stade3D.Jaquette.cs), présentation seulement
            bool balleVue = !L.CacheBalle || Jaquette;
            balle.gameObject.SetActive(balleVue);
            var dep = Vector3.zero;
            if (balleVue)
            {
                var avant = balle.localPosition;
                balle.localPosition = bw;
                dep = bw - avant;
                if (dep.sqrMagnitude > .0001f) balle.Rotate(Vector3.Cross(Vector3.up, dep).normalized, dep.magnitude / BR * Mathf.Rad2Deg, Space.World);
            }
            MajTraineeBalle(dep, balleVue, dt, now);   // selon la vitesse : Stade3D.Ballon.cs

            for (int i = 0; i < 6; i++)
            {
                var c = L.V[i]; var t = voitures[i];
                bool on = c.vis && !c.absent;
                Vector3 jp = default, jc = default;
                if (Jaquette) on = JaquetteVoiture(i, out jp, out jc);
                if (t.gameObject.activeSelf != on) { t.gameObject.SetActive(on); trainees[i].Clear(); }
                if (!on) continue;
                if (Jaquette)
                {
                    // plan de jaquette : la voiture à sa place du plan, boost allumé (flammes sans ruban), roues immobiles
                    hauteur[i] = jp.y;
                    Poser(i, t, jp, jc, jp.y > .5f, dt);
                    MajModele(i, c);
                    Boost(i, true, now, dt, false);
                    continue;
                }
                // saut vers le ballon quand il est en l'air et tout près
                float dbx = c.x - L.Balle.x, dby = c.y - L.Balle.y;
                bool saute = !L.CacheBalle && L.Z > .07f && dbx * dbx + dby * dby < .012f;
                hauteur[i] = Mathf.Lerp(hauteur[i], saute ? (BR + L.Z * 46) * .8f : 0, dt * (saute ? 4 : 6));
                // passe 12 (jury 11, n° 46) : devant un but, le saut s'arrête sous la barre transversale (la voiture ne la traverse plus)
                hauteur[i] = Mathf.Min(hauteur[i], Lecture.HauteurMax(c.x, c.y));
                // position du moteur, puis assiette (roulis, tangage, suspension : Stade3D.Camera.cs, présentation seulement)
                Poser(i, t, Monde(c.x, c.y, hauteur[i]), new Vector3(Mathf.Cos(c.a), 0, -Mathf.Sin(c.a)), saute, dt);
                MajModele(i, c);
                // vue voiture : la traînée et les braises de la voiture suivie filaient vers la caméra, juste derrière elle, et
                // couvraient le bas de l'image d'une grande nappe bleue (la caméra suit toujours une voiture de votre équipe, côté bleu)
                Boost(i, L.Rapide(c), now, dt, !(Vue == "voiture" && i == CamVoiture) && !TraineeDeFace(i));
                foreach (var w in roues[i]) w.Rotate(axeRoue, c.s * FX * dt / .52f * Mathf.Rad2Deg, Space.Self);
            }

            DiagVoitures(now);
            MajOmbresContact();
            EffetsVoitures(now, dt);
            // sonde de reflets : rendue une fois, quelques images après l'activation (voitures et public en place)
            if (sondeA > 0 && --sondeA == 0 && sonde != null && sonde.isActiveAndEnabled) { using (Mesure.Section("stade.sonde")) sonde.RenderProbe(); }
            // bandeaux lumineux qui défilent, lueur des buts qui respire
            ledMat.SetTextureOffset("_BaseMap", new Vector2(now * .18f, 0));
            ledMat.SetTextureOffset("_EmissionMap", new Vector2(now * .18f, 0));
            Lumieres(now, dt);
            MajArene(now, dt);

            // caméra : entrée des équipes et ralenti multi-angles (P16, Stade3D.Realisation.cs), sinon la caméra du match
            if (Jaquette) CameraJaquette(dt);
            else if (!Realiser(now, dt, bw)) CameraDuMatch(dt, bw);
            // après toutes les caméras (match, entrée, ralenti) : l'écran géant ne passe jamais sous le bandeau du score TV
            MasquerEcrans();
            MajHaloBalle(dt);
            // ombres adaptées au cadrage, lumières des LED, sonde du sol (Stade3D.Lumiere.cs)
            MajLumiere(now);
        }

        // CameraDuMatch et DansLesCoins : Stade3D.Camera.cs

        /* ---------- contrôle de non-régression : voitures qui se traversent (passe 13, jury 12 n° 1 à 4) ---------- */
        static System.IO.StreamWriter diag;
        static bool diagLu;
        static int diagImages, diagFautes;
        static float diagMinV = float.MaxValue, diagMinC = float.MaxValue, diagMinM = float.MaxValue;

        /// <summary>
        /// Option de la ligne de commande <c>-diagvoitures [fichier]</c> (mode capture, défaut diag-voitures.csv dans le dossier de
        /// travail) : à chaque image du match, écrit l'écart le plus petit entre deux voitures posées (mètres, rectangles du gabarit
        /// réel, négatif = recouvrement), la distance la plus petite entre deux centres (au moins <see cref="Lecture.LONGUEUR"/>) et
        /// l'écart le plus petit aux montants des buts, puis la marge la plus petite entre un toit et la barre transversale.
        /// Une ligne « FAUTE » marque chaque image hors règle ; la dernière ligne (« BILAN ») est réécrite toutes les 60 images.
        /// </summary>
        void DiagVoitures(float now)
        {
            if (!diagLu)
            {
                diagLu = true;
                var args = System.Environment.GetCommandLineArgs();
                for (int i = 0; i < args.Length; i++)
                    if (args[i] == "-diagvoitures")
                    {
                        string f = i + 1 < args.Length && !args[i + 1].StartsWith("-") ? args[i + 1] : "diag-voitures.csv";
                        try { diag = new System.IO.StreamWriter(f, false); diag.WriteLine("image;t;ralenti;angle;ecart_voitures_m;centres_m;montants_m;barre_m;etat"); }
                        catch (System.Exception e) { Debug.LogWarning("diagvoitures : " + e.Message); }
                    }
            }
            if (diag == null) return;
            L.Ecarts(out var ev, out var ec, out var em);
            // barre : marge entre le toit le plus haut (sol + caisse 1,9 m + nez cabré 0,85 m) et le dessous de la barre, pour les
            // voitures dont la caisse passe la ligne d'un but dans sa largeur
            float barre = float.MaxValue;
            for (int i = 0; i < 6; i++)
            {
                var c = L.V[i]; if (!c.vis || c.absent) continue;
                if (Lecture.HauteurMax(c.x, c.y) < float.MaxValue) barre = Mathf.Min(barre, GH - .19f - (hauteur[i] + 1.9f + .85f));
            }
            bool faute = ev < -.02f || ec < Lecture.LONGUEUR - .05f || em < -.02f || barre < -.02f;
            diagImages++; if (faute) diagFautes++;
            if (ev < float.MaxValue) diagMinV = Mathf.Min(diagMinV, ev);
            if (ec < float.MaxValue) diagMinC = Mathf.Min(diagMinC, ec);
            if (em < float.MaxValue) diagMinM = Mathf.Min(diagMinM, em);
            string F(float v) => v == float.MaxValue ? "" : v.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture);
            diag.WriteLine($"{Time.frameCount};{F(now)};{(L.Ralenti ? 1 : 0)};{L.RalentiAngle};{F(ev)};{F(ec)};{F(em)};{F(barre)};{(faute ? "FAUTE" : "ok")}");
            if (diagImages % 60 == 0)
            {
                diag.WriteLine($"BILAN;{diagImages} images;{diagFautes} fautes;ecart min {F(diagMinV)} m;centres min {F(diagMinC)} m (longueur {F(Lecture.LONGUEUR)});montants min {F(diagMinM)} m");
                diag.Flush();
            }
        }

        void OnApplicationQuit()
        {
            if (diag == null) return;
            string F(float v) => v == float.MaxValue ? "" : v.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture);
            diag.WriteLine($"BILAN;{diagImages} images;{diagFautes} fautes;ecart min {F(diagMinV)} m;centres min {F(diagMinC)} m (longueur {F(Lecture.LONGUEUR)});montants min {F(diagMinM)} m");
            diag.Dispose(); diag = null;
        }

        void OnDestroy() { Qualite.Change -= AppliquerQualite; Qualite.Change -= QualiteArene; Qualite.Change -= QualiteLumiere; if (Rt != null) Rt.Release(); }
    }
}
