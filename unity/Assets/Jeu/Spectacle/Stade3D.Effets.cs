using UnityEngine;
using UnityEngine.Rendering;

namespace Kickdrive.Spectacle
{
    /// <summary>
    /// Effets des voitures et des buts (P25, #431 ; passe 3 AAA) : flamme de boost à chaque sortie d'échappement (cœur blanc-jaune,
    /// flamme chaude, enveloppe à la couleur du camp, halo, battement), double ruban de traînée et braises ; explosion du but (éclair
    /// bref, boule, bulle de choc, ondes, étincelles, éclats, fumée qui retombe, confettis en rectangles éclairés), rejouée au ralenti ;
    /// démolition (éclair, débris, fumée noire, anneau) ; étincelles et traces au sol à l'atterrissage et aux contacts.
    /// Performance : tout est créé une fois (aucune allocation par image), les quantités de particules suivent Qualite (Bas, Moyen, Haut)
    /// et baissent encore quand l'image ralentit sous 40 images/s ; les animations réduites adoucissent l'éclair du but.
    /// </summary>
    public sealed partial class Stade3D
    {
        const int MAX_ECHAP = 4;
        static readonly Vector3 ECHAP_DEFAUT = new Vector3(0, .8f, -2.5f);
        static readonly int ID_COULEUR = Shader.PropertyToID("_BaseColor");

        readonly Vector3[][] echapPos = new Vector3[6][];
        readonly int[] echapN = new int[6];
        readonly Transform[][] flammesN = new Transform[6][];
        readonly Transform[] traineeT = new Transform[6];
        readonly float[] boostDepuis = new float[6], braises = new float[6], hautPrec = new float[6], etincelleA = new float[6];
        readonly float[] contactA = new float[36];
        static Mesh coneFlamme, anneau;

        ParticleSystem boostPs, contacts, fumeeBut, gerbes, fumeeNoire, debris;
        /// <summary>Passe 3 : confettis en vrais rectangles éclairés (maillage, matériau Lit brillant) : un système par camp et un doré.</summary>
        readonly ParticleSystem[] confettisCamp = new ParticleSystem[2];
        ParticleSystem confettisOr;
        Transform boule, onde, ondeBut, ondeFine, flashSol, ondeBulle, ondeDemo;
        Material bouleM, ondeM, ondeFineM, flashSolM, ondeBulleM, ondeDemoM;
        /// <summary>Explosion de but : centre (repère du stade) ; vrai pendant le ralenti (rejouée quand le ballon franchit la ligne).</summary>
        Vector3 butCentre;
        bool butRejoue;
        /// <summary>Instant (Time.unscaledTime) de la dernière explosion de but en direct, −1 avant : pour une capture de l'explosion.</summary>
        public float DernierBut { get; private set; } = -1;
        /// <summary>Démolition (passe 3) : instant, centre, éclair ; visibilité des voitures à l'image précédente (détection).</summary>
        float demoT = -1;
        Vector3 demoCentre;
        Light eclairDemo;
        readonly bool[] visPrec = new bool[6];
        Lecture lecFx;
        int angleFx = -1;
        bool ralentiPrec;
        /// <summary>Traces au sol (atterrissages, démolitions) : petite réserve de disques sombres qui s'effacent.</summary>
        const int NB_TRACES = 12;
        readonly Transform[] traces = new Transform[NB_TRACES];
        readonly Material[] tracesM = new Material[NB_TRACES];
        readonly float[] traceT = new float[NB_TRACES], traceA = new float[NB_TRACES];
        int traceIdx;
        /// <summary>Boost (passe 3) : enveloppe et halo de chaque voiture (couleur pulsée), traînée du cœur chaud, dernière position.</summary>
        readonly Material[] flammeEnvM = new Material[6], flammeHaloM = new Material[6];
        readonly Color[] flammeEnvC = new Color[6];
        readonly Transform[][] halosN = new Transform[6][];
        readonly TrailRenderer[] traineesCoeur = new TrailRenderer[6];
        readonly Vector3[] boostPosPrec = new Vector3[6];
        static Mesh quad, confetti;
        float gerbeA, gerbeSalve;
        int gerbeCote;
        Light eclairBut;
        float butT = -1, fpsLisse = 60;
        Color butCouleur;
        ParticleSystem.EmitParams emis;

        /// <summary>Particules permises : n en qualité Haut, ~45 % en Moyen, ~18 % en Bas ; moitié moins si l'image ralentit.</summary>
        int Particules(int n)
        {
            float k = Qualite.Niveau == Qualite.Haut ? 1 : Qualite.Niveau == Qualite.Moyen ? .45f : .18f;
            if (fpsLisse < 40) k *= .5f;
            return Mathf.Max(1, Mathf.RoundToInt(n * k));
        }

        /* ---------- construction ---------- */

        /// <summary>Flamme de boost d'une voiture : un support (flammes[i]) et une flamme par sortie d'échappement.</summary>
        Transform CreerBoost(Transform v, int i, Color c)
        {
            if (coneFlamme == null) coneFlamme = Cone(12);
            var support = new GameObject("Boost"); support.layer = COUCHE; support.transform.SetParent(v, false);
            // passe 3 (jury : « flamme avec cœur chaud ») : enveloppe à la couleur pure du camp (HDR, prise par le bloom), cœur
            // blanc-jaune plus court, et un halo doux tourné vers la caméra à la sortie (la tuyère « brûle ») ; enveloppe et halo pulsent
            flammeEnvC[i] = new Color(c.r * 2.4f, c.g * 2.4f, c.b * 2.4f, 1);
            var env = flammeEnvM[i] = Lum(Additif, flammeEnvC[i]);
            var chaud = Lum(Additif, new Color(2.1f, 1.45f, .6f, 1));
            var coeur = Lum(Additif, new Color(2.4f, 2.25f, 1.7f, 1));
            var halo = flammeHaloM[i] = Doux(Lum(Additif, new Color(Mathf.Lerp(c.r, 1, .55f), Mathf.Lerp(c.g, 1, .55f), Mathf.Lerp(c.b, 1, .55f), .85f)));
            if (quad == null) quad = Quad();
            flammesN[i] = new Transform[MAX_ECHAP];
            halosN[i] = new Transform[MAX_ECHAP];
            for (int k = 0; k < MAX_ECHAP; k++)
            {
                var f = new GameObject("Flamme"); f.layer = COUCHE; f.transform.SetParent(support.transform, false);
                Forme("Enveloppe", f.transform, coneFlamme, env).transform.localScale = new Vector3(.36f, .36f, 1.75f);
                Forme("Flamme chaude", f.transform, coneFlamme, chaud).transform.localScale = new Vector3(.24f, .24f, 1.05f);
                Forme("Cœur", f.transform, coneFlamme, coeur).transform.localScale = new Vector3(.14f, .14f, .62f);
                flammesN[i][k] = f.transform;
                var h = Forme("Halo", support.transform, quad, halo).transform; h.localScale = Vector3.one * 1.2f;
                halosN[i][k] = h;
            }
            support.SetActive(false);
            flammes[i] = support.transform;
            AppliquerEchappements(i);
            return support.transform;
        }

        /// <summary>Traînée de boost : cœur clair qui vire à la couleur du côté puis s'efface, partant de l'arrière de la voiture.</summary>
        TrailRenderer CreerTrainee(Transform v, int i, Color c)
        {
            var g = new GameObject("Traînée"); g.layer = COUCHE; g.transform.SetParent(v, false); g.transform.localPosition = ECHAP_DEFAUT;
            var tr = g.AddComponent<TrailRenderer>();
            // 5e vérification : la traînée faisait une large bande orange et blanche vue de la caméra voiture. Ruban étroit (0,6 m),
            // court (0,32 s), bord adouci par une texture en dégradé (aucun bord franc), cœur à peine plus clair que la couleur du côté
            // passe 3 (jury : « traînée en ruban ») : le ruban de la voiture suivie est coupé en vue voiture (Boost), donc il peut
            // être plus large et plus long en diffusion : 0,95 m qui s'affine, 0,5 s, couleur du camp en HDR (bloom), bord en dégradé
            var tm = Lum(Additif, Color.white); tm.SetTexture("_BaseMap", TextureTrainee());
            tr.sharedMaterial = tm; tr.time = .5f; tr.minVertexDistance = .35f; tr.numCapVertices = 0;
            tr.textureMode = LineTextureMode.Stretch; tr.alignment = LineAlignment.View;
            tr.widthCurve = new AnimationCurve(new Keyframe(0, .95f), new Keyframe(.25f, .75f), new Keyframe(1, .1f));
            var gr = new Gradient();
            gr.SetKeys(new[] { new GradientColorKey(Color.Lerp(c, Color.white, .45f) * 1.6f, 0), new GradientColorKey(c * 1.5f, .2f), new GradientColorKey(c * .8f, 1) },
                new[] { new GradientAlphaKey(.8f, 0), new GradientAlphaKey(.45f, .35f), new GradientAlphaKey(0, 1) });
            tr.colorGradient = gr;
            tr.shadowCastingMode = ShadowCastingMode.Off; tr.emitting = false;
            // second ruban, fin et court : le cœur chaud blanc-jaune qui sort de la tuyère avant de virer à la couleur du camp
            var gc = new GameObject("Traînée du cœur"); gc.layer = COUCHE; gc.transform.SetParent(g.transform, false);
            var tc = gc.AddComponent<TrailRenderer>();
            tc.sharedMaterial = tm; tc.time = .16f; tc.minVertexDistance = .3f; tc.numCapVertices = 0;
            tc.textureMode = LineTextureMode.Stretch; tc.alignment = LineAlignment.View;
            tc.widthCurve = new AnimationCurve(new Keyframe(0, .34f), new Keyframe(1, .04f));
            var gk = new Gradient();
            gk.SetKeys(new[] { new GradientColorKey(new Color(2.2f, 2f, 1.5f), 0), new GradientColorKey(new Color(2f, 1.4f, .6f), .4f), new GradientColorKey(c * 1.6f, 1) },
                new[] { new GradientAlphaKey(.9f, 0), new GradientAlphaKey(.5f, .5f), new GradientAlphaKey(0, 1) });
            tc.colorGradient = gk;
            tc.shadowCastingMode = ShadowCastingMode.Off; tc.emitting = false;
            traineesCoeur[i] = tc;
            traineeT[i] = g.transform;
            AppliquerEchappements(i);
            return tr;
        }

        /// <summary>Sorties d'échappement du modèle montré (points Echappement_N du FBX), en coordonnées de la voiture.</summary>
        void PlacerFlammes(int i, GameObject modele)
        {
            if (echapPos[i] == null) echapPos[i] = new Vector3[MAX_ECHAP];
            int n = 0;
            var v = voitures[i];
            foreach (var t in modele.GetComponentsInChildren<Transform>(true))
                if (n < MAX_ECHAP && t.name.StartsWith("Echappement", System.StringComparison.Ordinal)) echapPos[i][n++] = v.InverseTransformPoint(t.position);
            if (n == 0) echapPos[i][n++] = ECHAP_DEFAUT;
            echapN[i] = n;
            AppliquerEchappements(i);
        }

        void AppliquerEchappements(int i)
        {
            if (echapPos[i] == null) { echapPos[i] = new Vector3[MAX_ECHAP]; echapPos[i][0] = ECHAP_DEFAUT; echapN[i] = 1; }
            int n = echapN[i];
            if (flammesN[i] != null)
                for (int k = 0; k < MAX_ECHAP; k++)
                {
                    flammesN[i][k].gameObject.SetActive(k < n);
                    if (k < n) flammesN[i][k].localPosition = echapPos[i][k];
                    if (halosN[i] != null && halosN[i][k] != null)
                    {
                        halosN[i][k].gameObject.SetActive(k < n);
                        if (k < n) halosN[i][k].localPosition = echapPos[i][k] + new Vector3(0, 0, -.12f);
                    }
                }
            if (traineeT[i] != null)
            {
                var m = Vector3.zero; for (int k = 0; k < n; k++) m += echapPos[i][k];
                traineeT[i].localPosition = m / Mathf.Max(1, n);
            }
        }

        /// <summary>Systèmes de particules et objets du but, créés une fois avec le stade.</summary>
        void CreerEffetsVoitures(Transform R)
        {
            if (anneau == null) anneau = Anneau(48, .86f);
            boostPs = Systeme(R, "Braises", Additif, 700, true);
            var bz = boostPs.GetComponent<ParticleSystemRenderer>(); bz.velocityScale = .02f; bz.lengthScale = 1.1f;
            var tz = boostPs.sizeOverLifetime; tz.enabled = true; tz.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 1, 1, .2f));
            contacts = Systeme(R, "Étincelles de contact", Additif, 400, true);
            // confettis (passe 3) : vrais rectangles à deux faces rendus en maillage avec un matériau éclairé et brillant ; en tournant
            // sur trois axes, ils passent de la tranche à la face et accrochent les projecteurs (reflets) : ils scintillent
            if (confetti == null) confetti = MaillageConfetti();
            for (int k = 0; k < 2; k++)
                confettisCamp[k] = Confettis(R, k == 0 ? "Confettis bleus" : "Confettis orange", Color.Lerp(EQ[k], Color.white, .1f), EQ[k] * .35f, .55f);
            confettisOr = Confettis(R, "Confettis or", new Color(1, .8f, .32f), new Color(.3f, .22f, .05f), .9f);
            var bm = boostPs.main; bm.gravityModifier = -.05f;
            var km = contacts.main; km.gravityModifier = 1.4f;

            // passe AAA 4 (jury n°3 : « demi-sphère blanche surexposée ») : la boule n'est plus une sphère pleine à bord net, mais un
            // éclair doux tourné vers la caméra (tache gaussienne), très bref, qui vire à la couleur du camp
            if (quad == null) quad = Quad();
            bouleM = Doux(Lum(Additif, Color.white));
            var bg = Forme("Boule du but", R, quad, bouleM);
            bg.GetComponent<MeshRenderer>().receiveShadows = false;
            boule = bg.transform; bg.SetActive(false);
            ondeM = Lum(Additif, Color.white);
            onde = Forme("Onde", R, anneau, ondeM).transform; onde.gameObject.SetActive(false);
            ondeBut = Forme("Onde du but", R, anneau, ondeM).transform; ondeBut.gameObject.SetActive(false);
            // passe 2 : onde de choc fine et rapide, éclair au sol, fumée et gerbes d'étincelles en tribune aux couleurs du camp
            ondeFineM = Lum(Additif, Color.white);
            ondeFine = Forme("Onde de choc", R, Anneau(64, .93f), ondeFineM).transform; ondeFine.gameObject.SetActive(false);
            flashSolM = Lum(Additif, Color.white);
            flashSol = Forme("Éclair au sol", R, Disque(1, 32), flashSolM).transform; flashSol.gameObject.SetActive(false);
            // fumée du but (passe 3) : jaillit de l'explosion, s'étale, puis retombe lentement en nappe (gravité légère, freinée)
            fumeeBut = Systeme(R, "Fumée du but", Transparent, 160, false);
            var fm = fumeeBut.main; fm.gravityModifier = .09f;
            fumeeBut.GetComponent<ParticleSystemRenderer>().sharedMaterial.SetTexture("_BaseMap", TextureNuage());
            var fz = fumeeBut.sizeOverLifetime; fz.enabled = true; fz.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, .4f, 1, 1.9f));
            var ff = fumeeBut.limitVelocityOverLifetime; ff.enabled = true; ff.limit = 1.6f; ff.dampen = .16f;
            // fumée noire de la démolition : monte en colonne épaisse, s'étale
            fumeeNoire = Systeme(R, "Fumée de démolition", Transparent, 90, false);
            var nm = fumeeNoire.main; nm.gravityModifier = -.06f;
            fumeeNoire.GetComponent<ParticleSystemRenderer>().sharedMaterial.SetTexture("_BaseMap", TextureNuage());
            var nz = fumeeNoire.sizeOverLifetime; nz.enabled = true; nz.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, .5f, 1, 2.2f));
            var nf = fumeeNoire.limitVelocityOverLifetime; nf.enabled = true; nf.limit = 2.2f; nf.dampen = .14f;
            // débris solides (éclats de carrosserie, carbone) : petits morceaux pliés, opaques, qui tournent et retombent
            debris = Systeme(R, "Débris", Transparent, 260, false);
            var dm = debris.main; dm.gravityModifier = 1.6f; dm.startRotation3D = true;
            var drot = debris.rotationOverLifetime; drot.enabled = true; drot.separateAxes = true;
            drot.x = new ParticleSystem.MinMaxCurve(-12, 12); drot.y = new ParticleSystem.MinMaxCurve(-12, 12); drot.z = new ParticleSystem.MinMaxCurve(-12, 12);
            var dr = debris.GetComponent<ParticleSystemRenderer>(); dr.renderMode = ParticleSystemRenderMode.Mesh; dr.mesh = confetti; dr.alignment = ParticleSystemRenderSpace.World;
            // onde de choc en bulle : anneau tourné vers la caméra qui s'étend (se lit comme une sphère sous tous les angles)
            if (quad == null) quad = Quad();
            ondeBulleM = Lum(Additif, Color.white);
            ondeBulle = Forme("Onde en bulle", R, Anneau(64, .9f), ondeBulleM).transform; ondeBulle.gameObject.SetActive(false);
            ondeDemoM = Lum(Additif, Color.white);
            ondeDemo = Forme("Onde de démolition", R, anneau, ondeDemoM).transform; ondeDemo.gameObject.SetActive(false);
            var ld = new GameObject("Éclair de démolition"); ld.layer = COUCHE; ld.transform.SetParent(R, false);
            eclairDemo = ld.AddComponent<Light>(); eclairDemo.type = LightType.Point; eclairDemo.range = 26; eclairDemo.intensity = 0;
            eclairDemo.color = new Color(1, .62f, .3f); eclairDemo.cullingMask = 1 << COUCHE; eclairDemo.shadows = LightShadows.None; eclairDemo.enabled = false;
            // traces au sol : disques sombres et doux (brûlure, gomme), posés à plat juste au-dessus du gazon
            var texTrace = TextureDouce();
            for (int k = 0; k < NB_TRACES; k++)
            {
                tracesM[k] = Lum(Transparent, new Color(.05f, .045f, .04f, 0)); tracesM[k].SetTexture("_BaseMap", texTrace);
                var tg = Forme("Trace", R, quad, tracesM[k]); tg.SetActive(false);
                traces[k] = tg.transform; traceT[k] = -99;
            }
            gerbes = Systeme(R, "Gerbes du but", Additif, 900, true);
            var gm = gerbes.main; gm.gravityModifier = 1.1f;
            var lg = new GameObject("Éclair du but"); lg.layer = COUCHE; lg.transform.SetParent(R, false);
            eclairBut = lg.AddComponent<Light>(); eclairBut.type = LightType.Point; eclairBut.range = 70; eclairBut.intensity = 0;
            eclairBut.cullingMask = 1 << COUCHE; eclairBut.shadows = LightShadows.None; eclairBut.enabled = false;
        }

        /// <summary>
        /// Système de confettis en maillage (rectangle plié à deux faces) avec un matériau Lit brillant de la couleur donnée, un peu
        /// émissif pour rester lisible dans une arène sombre ; ils tournent sur trois axes, flottent (freinés) et rapetissent en fin de vie.
        /// </summary>
        ParticleSystem Confettis(Transform R, string nom, Color c, Color emission, float metal)
        {
            var ps = Systeme(R, nom, Transparent, 420, false);
            var m = ps.main; m.gravityModifier = .3f; m.startRotation3D = true;
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.separateAxes = true;
            rot.x = new ParticleSystem.MinMaxCurve(-7, 7); rot.y = new ParticleSystem.MinMaxCurve(-5, 5); rot.z = new ParticleSystem.MinMaxCurve(-6, 6);
            var frein = ps.limitVelocityOverLifetime; frein.enabled = true; frein.limit = 6; frein.dampen = .14f;
            // léger flottement latéral (air brassé) : les confettis ne tombent pas en ligne droite
            var bruit = ps.noise; bruit.enabled = Qualite.Niveau != Qualite.Bas; bruit.strength = .9f; bruit.frequency = .35f; bruit.scrollSpeed = .4f; bruit.quality = ParticleSystemNoiseQuality.Low;
            var taille = ps.sizeOverLifetime; taille.enabled = true; taille.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, 1), new Keyframe(.85f, 1), new Keyframe(1, 0)));
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh; r.mesh = confetti; r.alignment = ParticleSystemRenderSpace.World;
            var mat = new Material(Lit != null ? Lit : Transparent) { name = nom };
            mat.SetColor(ID_COULEUR, c); mat.SetFloat("_Smoothness", .86f); mat.SetFloat("_Metallic", metal);
            mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor", emission);
            r.sharedMaterial = mat; r.receiveShadows = false; r.shadowCastingMode = ShadowCastingMode.Off;
            return ps;
        }

        ParticleSystem Systeme(Transform R, string nom, Material baseM, int max, bool etire)
        {
            var g = new GameObject(nom); g.layer = COUCHE; g.transform.SetParent(R, false);
            var ps = g.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.loop = false; m.playOnAwake = false; m.maxParticles = max; m.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.enabled = false;
            var sh = ps.shape; sh.enabled = false;
            var col = ps.colorOverLifetime; col.enabled = true;
            var gr = new Gradient();
            gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, .7f), new GradientAlphaKey(0, 1) });
            col.color = gr;
            var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Lum(baseM, Color.white); r.shadowCastingMode = ShadowCastingMode.Off;
            // particules lumineuses : tache ronde et douce (sans texture, chaque particule était un carré plein)
            if (baseM == Additif) Doux(r.sharedMaterial);
            if (etire) { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = .045f; r.lengthScale = 1.2f; }
            return ps;
        }

        /* ---------- chaque image ---------- */

        readonly bool[] traineeFace = new bool[6];

        /// <summary>
        /// Passe AAA 4 (jury n°3 : « une tache bleue volumétrique masque le ballon » au ralenti) : une traînée vue dans son axe (caméra
        /// du but face à la voiture qui arrive, caméra derrière le buteur) n'est plus un ruban mais une nappe lumineuse qui couvre
        /// l'image ; on la coupe quand la caméra est proche (&lt; 45 m) et dans l'axe de la voiture (hystérésis : pas de clignotement).
        /// </summary>
        bool TraineeDeFace(int i)
        {
            var t = voitures[i];
            if (cam == null || t == null) return false;
            var vc = cam.transform.position - t.position; float d = vc.magnitude;
            if (d > 45 || d < .01f) return traineeFace[i] = false;
            float k = Mathf.Abs(Vector3.Dot(vc / d, t.forward));
            return traineeFace[i] = traineeFace[i] ? k > .72f : k > .86f;
        }

        /// <summary>Flamme, traînée et braises d'une voiture qui boost.</summary>
        void Boost(int i, bool vite, float now, float dt, bool trainee = true)
        {
            var f = flammes[i];
            if (f.gameObject.activeSelf != vite) { f.gameObject.SetActive(vite); boostDepuis[i] = now; }
            var tc = traineesCoeur[i];
            // saut de position (engagement, coupe du ralenti) : les rubans ne relient pas l'ancienne place à la nouvelle
            var pv = voitures[i].position;
            if ((pv - boostPosPrec[i]).sqrMagnitude > 12 * 12) { trainees[i].Clear(); if (tc != null) tc.Clear(); }
            boostPosPrec[i] = pv;
            trainees[i].emitting = vite && trainee;
            if (tc != null) tc.emitting = vite && trainee;
            if (!trainee && trainees[i].positionCount > 0) { trainees[i].Clear(); if (tc != null) tc.Clear(); }
            if (!vite) return;
            // allumage : la flamme jaillit (plus longue la première demi-seconde), puis pulse (battement ~11 Hz) et scintille
            float jaillit = 1 + .5f * Mathf.Clamp01(1 - (now - boostDepuis[i]) * 2);
            float bat = AnimReduites ? .5f : .5f + .5f * Mathf.Sin(now * 55 + i * 1.7f);
            float s = (.85f + .2f * Mathf.PerlinNoise(now * 14, i * 3.7f) + .12f * bat) * jaillit;
            float l = (.78f + .35f * Mathf.PerlinNoise(i * 5.1f, now * 17) + .18f * bat) * jaillit;
            var fs = new Vector3(s, s, l);
            for (int k = 0; k < echapN[i]; k++) flammesN[i][k].localScale = fs;
            if (flammeEnvM[i] != null) flammeEnvM[i].SetColor(ID_COULEUR, flammeEnvC[i] * (.8f + .45f * bat));
            // halos tournés vers la caméra, qui battent avec la flamme
            if (halosN[i] != null && cam != null)
            {
                var rc = cam.transform.rotation;
                float hs = (1.05f + .35f * bat) * jaillit;
                for (int k = 0; k < echapN[i]; k++) { var h = halosN[i][k]; if (h == null) continue; h.rotation = rc; h.localScale = new Vector3(hs, hs, hs); }
            }
            if (boostPs == null || AnimReduites || !trainee) return;
            braises[i] += dt * Particules(70);
            int n = (int)braises[i];
            if (n <= 0) return;
            braises[i] -= n;
            var v = voitures[i];
            var c = EQ[i < 3 ? 0 : 1];
            for (int k = 0; k < n; k++)
            {
                var p = echapPos[i][k % Mathf.Max(1, echapN[i])];
                emis.position = v.TransformPoint(p + new Vector3(H() * .2f, H() * .2f, -.3f));
                emis.velocity = v.TransformDirection(new Vector3(H() * 2.5f, 1 + H() * 1.5f, -9 - 7 * (float)rnd.NextDouble()));
                emis.startColor = k % 3 == 0 ? new Color(1.6f, 1.2f, .55f) : c * 1.5f;
                emis.startSize = .16f + .16f * (float)rnd.NextDouble();
                emis.startLifetime = .2f + .25f * (float)rnd.NextDouble();
                boostPs.Emit(emis, 1);
            }
        }

        float H() => (float)rnd.NextDouble() * 2 - 1;

        /// <summary>Après le placement des voitures : étincelles d'atterrissage et de contact entre adversaires, et effets du but.</summary>
        void EffetsVoitures(float now, float dt)
        {
            fpsLisse = Mathf.Lerp(fpsLisse, 1 / Mathf.Max(.001f, Time.unscaledDeltaTime), .05f);
            if (contacts != null)
            {
                for (int i = 0; i < 6; i++)
                {
                    var c = L.V[i];
                    bool on = c.vis && !c.absent;
                    // atterrissage : la voiture retombe d'un saut
                    if (on && hautPrec[i] > 1.4f && hauteur[i] < .45f && now > etincelleA[i])
                    {
                        etincelleA[i] = now + .6f;
                        var v = voitures[i];
                        Etincelles(v.TransformPoint(new Vector3(-1, .15f, -1.4f)), Particules(16), 7);
                        Etincelles(v.TransformPoint(new Vector3(1, .15f, -1.4f)), Particules(16), 7);
                        // traces de gomme sous les roues arrière (passe 3)
                        Trace(v.localPosition + v.localRotation * new Vector3(0, 0, -1.2f), v.localRotation, new Vector2(2.6f, 3.2f), .55f);
                    }
                    hautPrec[i] = on ? hauteur[i] : 0;
                }
                Demolitions(now);
                // contact : deux voitures adverses qui se touchent en roulant
                for (int a = 0; a < 3; a++)
                    for (int b = 3; b < 6; b++)
                    {
                        var ca = L.V[a]; var cb = L.V[b];
                        if (!ca.vis || ca.absent || !cb.vis || cb.absent || Mathf.Abs(ca.s) + Mathf.Abs(cb.s) < .25f) continue;
                        var pa = voitures[a].localPosition; var pb = voitures[b].localPosition;
                        float dx = pa.x - pb.x, dz = pa.z - pb.z;
                        if (dx * dx + dz * dz > 3.1f * 3.1f || now < contactA[a * 6 + b]) continue;
                        contactA[a * 6 + b] = now + 1.1f;
                        Etincelles(transform.TransformPoint((pa + pb) * .5f + Vector3.up * .8f), Particules(40), 12);
                        Trace((pa + pb) * .5f, Quaternion.LookRotation(new Vector3(dx, 0, dz).sqrMagnitude > .01f ? new Vector3(-dz, 0, dx) : Vector3.forward), new Vector2(1.6f, 3.6f), .4f);
                    }
            }
            ButAuRalenti();
            MajBut(now, dt);
            MajDemo(now);
            MajTraces(now);
        }

        /// <summary>
        /// Ralenti (passe 3, jury : « aucune explosion de but visible ») : chaque plan rejoue les secondes qui finissent au but ; quand
        /// le ballon rejoué franchit la ligne, l'explosion repart (sans les gerbes en tribune ni la vague du public), pour que chaque
        /// angle — derrière le buteur, latéral, caméra du but — la montre. Une seule fois par plan.
        /// </summary>
        void ButAuRalenti()
        {
            if (L == null || balle == null) return;
            if (L != lecFx) { lecFx = L; angleFx = -1; butRejoue = false; }
            // au ralenti, plus aucun confetti du direct à l'image (ils retombaient encore pendant le premier angle)
            if (L.Ralenti) ViderConfettis();
            if (!L.Ralenti || L.RalentiAngle < 0) { angleFx = -1; return; }
            if (L.RalentiAngle != angleFx) { angleFx = L.RalentiAngle; butRejoue = false; }
            var b = balle.localPosition;
            if (butRejoue || Mathf.Abs(b.x) < FX + BR * .6f || Mathf.Abs(b.z) > GW + 1) return;
            butRejoue = true;
            int cote = L.ButCote >= 0 ? L.ButCote : b.x > 0 ? 0 : 1;
            var w = new Vector3(Mathf.Sign(b.x) * (FX + 2), GH * .95f, b.z);
            Eclater(w, Particules(220), new[] { EQ[cote] * 1.6f, Color.Lerp(EQ[cote], Color.white, .5f) * 1.4f, Color.white * 1.5f, new Color(1.5f, 1.3f, .5f) }, 1.4f);
            Secouer(.45f); eclair = Mathf.Max(eclair, AnimReduites ? .15f : .3f);
            EffetBut(cote, w, true);
        }

        /// <summary>
        /// Préchauffage (passe AAA 5, jury n°4 : saccades isolées en Haut) : <paramref name="on"/> = vrai déclenche une explosion de
        /// but, une démolition, des étincelles et des braises pour que le rendu caché du préchauffage dessine chaque effet au moins
        /// une fois (shaders des particules en maillage éclairé, lumières ponctuelles, ondes) ; faux remet tout à zéro, rien ne reste.
        /// </summary>
        void PrechaufferEffets(bool on)
        {
            if (confettisOr == null || eclairBut == null) return;
            if (on)
            {
                EffetBut(0, new Vector3(FX + 2, GH * .95f, 0));
                Demolition(0, Lecture.Maintenant);
                Etincelles(transform.TransformPoint(new Vector3(0, 1, 0)), 8, 6);
                if (boostPs != null) { emis.position = transform.TransformPoint(new Vector3(4, 1, 0)); emis.startLifetime = .5f; emis.startSize = .3f; boostPs.Emit(emis, 4); }
                return;
            }
            butT = -1; demoT = -1; gerbeA = -1; DernierBut = -1;
            foreach (var t in new[] { boule, onde, ondeBut, ondeFine, flashSol, ondeBulle, ondeDemo }) if (t != null) t.gameObject.SetActive(false);
            eclairBut.enabled = false; if (eclairDemo != null) eclairDemo.enabled = false;
            for (int k = 0; k < NB_TRACES; k++) if (traces[k] != null) traces[k].gameObject.SetActive(false);
            foreach (var ps in new[] { gerbes, debris, fumeeBut, fumeeNoire, contacts, boostPs }) if (ps != null) ps.Clear();
            ViderConfettis();
            emis = new ParticleSystem.EmitParams();
        }

        void ViderConfettis()
        {
            for (int k = 0; k < 2; k++) if (confettisCamp[k] != null && confettisCamp[k].particleCount > 0) confettisCamp[k].Clear();
            if (confettisOr != null && confettisOr.particleCount > 0) confettisOr.Clear();
        }

        /// <summary>
        /// Démolition (passe 3) : une voiture visible qui disparaît sans être retirée du match explose là où elle était — éclair
        /// orangé (pas en Bas), boule de feu, anneau au sol, débris aux couleurs de son camp et carbone, étincelles, fumée noire,
        /// brûlure au sol. Pas à l'image d'une coupe du ralenti (la voiture « disparaît » parce que le plan change de moment).
        /// </summary>
        void Demolitions(float now)
        {
            // début ou fin du ralenti, ou coupe récente : les voitures changent de moment, ce n'est pas une démolition
            bool coupe = Time.frameCount - ImageCoupe < 3 || Time.frameCount - coupeImage < 3 || L.Ralenti != ralentiPrec;
            ralentiPrec = L.Ralenti;
            for (int i = 0; i < 6; i++)
            {
                var c = L.V[i];
                bool vis = c.vis && !c.absent;
                if (visPrec[i] && !c.vis && !c.absent && !coupe && L == lecFx) Demolition(i, now);
                visPrec[i] = vis;
            }
        }

        void Demolition(int i, float now)
        {
            var v = voitures[i];
            var p = v.localPosition + Vector3.up * .9f;
            var w = transform.TransformPoint(p);
            var camp = EQ[i < 3 ? 0 : 1];
            demoT = now; demoCentre = p;
            // débris : éclats lourds (carbone sombre, carrosserie du camp) qui tournent, puis braises et étincelles
            Debris(w, Particules(60), 15, new Color(.1f, .1f, .12f), camp);
            int n = Particules(70);
            for (int k = 0; k < n; k++)
            {
                emis.position = w + new Vector3(H(), H() * .5f, H()) * .8f;
                var d = new Vector3(H(), .4f + (float)rnd.NextDouble(), H());
                emis.velocity = d.normalized * (8 + 18 * (float)rnd.NextDouble());
                emis.startColor = (k & 1) == 0 ? new Color(2f, 1.1f, .35f) : new Color(1.8f, 1.6f, 1.2f);
                emis.startSize = .16f + .18f * (float)rnd.NextDouble();
                emis.startLifetime = .5f + .8f * (float)rnd.NextDouble();
                gerbes.Emit(emis, 1);
            }
            Etincelles(w, Particules(50), 16);
            // fumée noire en colonne
            int nf = Particules(34);
            for (int k = 0; k < nf; k++)
            {
                emis.position = w + new Vector3(H() * 1.2f, (float)rnd.NextDouble() * 1.2f, H() * 1.2f);
                emis.velocity = new Vector3(H() * 1.5f, 1.2f + 2.4f * (float)rnd.NextDouble(), H() * 1.5f);
                float g = .06f + .08f * (float)rnd.NextDouble();
                emis.startColor = new Color(g, g, g * 1.05f, .55f + .25f * (float)rnd.NextDouble());
                emis.startSize = 2.2f + 2.2f * (float)rnd.NextDouble(); emis.startLifetime = 2.2f + 1.6f * (float)rnd.NextDouble();
                emis.rotation = rnd.Next(360);
                fumeeNoire.Emit(emis, 1);
            }
            emis.ResetRotation();
            ondeDemo.localPosition = new Vector3(p.x, .13f, p.z); ondeDemo.localRotation = Quaternion.identity; ondeDemo.gameObject.SetActive(true);
            eclairDemo.transform.localPosition = p + Vector3.up * 1.5f; eclairDemo.enabled = Qualite.Niveau != Qualite.Bas;
            Trace(new Vector3(p.x, 0, p.z), Quaternion.Euler(0, rnd.Next(360), 0), new Vector2(6.5f, 6.5f), .8f);
        }

        /// <summary>Gerbe de <paramref name="n"/> débris solides depuis <paramref name="w"/> (monde), moitié couleur a, moitié b.</summary>
        void Debris(Vector3 w, int n, float force, Color a, Color b)
        {
            if (debris == null) return;
            for (int k = 0; k < n; k++)
            {
                emis.position = w + new Vector3(H(), H() * .5f, H()) * .7f;
                var d = new Vector3(H(), .35f + (float)rnd.NextDouble(), H());
                emis.velocity = d.normalized * force * (.5f + (float)rnd.NextDouble());
                emis.startColor = (k & 1) == 0 ? a : b;
                emis.startSize = .35f + .45f * (float)rnd.NextDouble();
                emis.rotation3D = new Vector3(rnd.Next(360), rnd.Next(360), rnd.Next(360));
                emis.startLifetime = 1.1f + 1.1f * (float)rnd.NextDouble();
                debris.Emit(emis, 1);
            }
            emis.ResetRotation(); emis.ResetStartSize();
        }

        void MajDemo(float now)
        {
            if (demoT < 0) return;
            float t = now - demoT;
            if (t > .9f) { demoT = -1; ondeDemo.gameObject.SetActive(false); eclairDemo.enabled = false; return; }
            float doux = AnimReduites ? .4f : 1;
            float o = Mathf.Clamp01(t / .6f);
            float r = Mathf.Lerp(1.5f, 15, 1 - (1 - o) * (1 - o) * (1 - o));
            ondeDemo.localScale = new Vector3(r, 1, r);
            ondeDemoM.SetColor(ID_COULEUR, new Color(2.2f, 1.3f, .5f) * (1 - o) * doux);
            if (eclairDemo.enabled) eclairDemo.intensity = (t < .06f ? 30 : 30 * Mathf.Exp(-(t - .06f) * 16)) * doux;
        }

        /// <summary>Pose une trace sombre au sol (repère du stade), orientée, de taille (largeur, longueur) et d'opacité données.</summary>
        void Trace(Vector3 p, Quaternion rot, Vector2 taille, float opacite)
        {
            if (traces[0] == null) return;
            int k = traceIdx; traceIdx = (traceIdx + 1) % NB_TRACES;
            var t = traces[k];
            t.localPosition = new Vector3(p.x, .05f + k * .002f, p.z);
            t.localRotation = rot * Quaternion.Euler(90, 0, 0);
            t.localScale = new Vector3(taille.x, taille.y, 1);
            traceT[k] = Lecture.Maintenant; traceA[k] = opacite;
            t.gameObject.SetActive(true);
        }

        /// <summary>Les traces s'effacent en 5 s (les plus récentes d'abord nettes) ; coupées hors de l'image.</summary>
        void MajTraces(float now)
        {
            for (int k = 0; k < NB_TRACES; k++)
            {
                if (traces[k] == null || !traces[k].gameObject.activeSelf) continue;
                float t = now - traceT[k];
                if (t > 5) { traces[k].gameObject.SetActive(false); continue; }
                float a = traceA[k] * Mathf.Clamp01(t / .08f) * Mathf.Clamp01((5 - t) / 2.5f);
                tracesM[k].SetColor(ID_COULEUR, new Color(.05f, .045f, .04f, a));
            }
        }

        void Etincelles(Vector3 p, int n, float force)
        {
            for (int k = 0; k < n; k++)
            {
                emis.position = p;
                emis.velocity = new Vector3(H() * force, (.3f + (float)rnd.NextDouble()) * force * .7f, H() * force);
                emis.startColor = k % 4 == 0 ? new Color(1.8f, 1.8f, 1.6f) : new Color(1.8f, 1.15f, .35f);
                emis.startSize = .08f + .08f * (float)rnd.NextDouble();
                emis.startLifetime = .25f + .35f * (float)rnd.NextDouble();
                contacts.Emit(emis, 1);
            }
        }

        /// <summary>
        /// Explosion du but (passe 3, « signature ») : éclair ponctuel très fort et bref (~0,15 s, pas en Bas), boule de lumière,
        /// onde de choc en bulle tournée vers la caméra, ondes au sol et dans la cage, gerbe d'étincelles et d'éclats aux couleurs du
        /// camp, fumée volumineuse qui jaillit puis retombe, confettis (rectangles éclairés) aux couleurs du camp et or. La secousse de
        /// la caméra vient de SurBut / ButAuRalenti. <paramref name="rejeu"/> : explosion rejouée au ralenti (moins de confettis,
        /// pas de gerbes en tribune). Bas : mêmes éléments, quantités réduites (Particules), lumière ponctuelle comprise (passe AAA 4).
        /// </summary>
        void EffetBut(int cote, Vector3 p, bool rejeu = false)
        {
            if (confettisOr == null || cote < 0 || cote > 1) return;
            butT = Lecture.Maintenant; butCouleur = EQ[cote]; butCentre = p;
            float sx = Mathf.Sign(p.x);
            boule.localPosition = p; onde.localPosition = new Vector3(p.x - sx * 2, .12f, p.z); ondeBut.localPosition = new Vector3(sx * (FX + .4f), GH * .5f, 0);
            onde.localRotation = Quaternion.identity; ondeBut.localRotation = Quaternion.Euler(0, 0, 90);
            boule.gameObject.SetActive(true); onde.gameObject.SetActive(true); ondeBut.gameObject.SetActive(true);
            ondeFine.localPosition = new Vector3(p.x - sx * 2, .14f, p.z); ondeFine.gameObject.SetActive(true);
            flashSol.localPosition = new Vector3(p.x - sx * 3, .1f, p.z); flashSol.gameObject.SetActive(true);
            ondeBulle.localPosition = p; ondeBulle.gameObject.SetActive(true);
            var w = transform.TransformPoint(p);
            var clair = Color.Lerp(butCouleur, Color.white, .55f);
            // étincelles vives en étoile (étirées par la vitesse), surtout vers le terrain et vers le haut
            int ne = Particules(rejeu ? 200 : 280);
            for (int k = 0; k < ne; k++)
            {
                var d = Random.onUnitSphere; d.y = Mathf.Abs(d.y) * 1.1f + .1f; if (d.x * sx > 0) d.x *= -.4f;
                emis.position = w + d * .6f;
                emis.velocity = d.normalized * (18 + 30 * (float)rnd.NextDouble());
                int t = k % 3;
                emis.startColor = t == 0 ? new Color(2.4f, 2.2f, 1.8f) : t == 1 ? butCouleur * 2.6f : clair * 2f;
                emis.startSize = .14f + .16f * (float)rnd.NextDouble();
                emis.startLifetime = .45f + .7f * (float)rnd.NextDouble();
                gerbes.Emit(emis, 1);
            }
            // éclats solides aux couleurs du camp (clair et foncé) qui tournent en retombant
            Debris(w, Particules(rejeu ? 50 : 80), 20, butCouleur * 1.15f, clair);
            // fumée volumineuse : jaillit de l'explosion vers le terrain et vers le haut, s'étale puis retombe (FumeeBut : gravité)
            int nf = Particules(rejeu ? 34 : 52);
            var fc = Color.Lerp(new Color(.58f, .6f, .66f), butCouleur, .4f);
            for (int k = 0; k < nf; k++)
            {
                emis.position = w + new Vector3(H() * 1.5f, H() * 1.2f, H() * GW * .7f);
                emis.velocity = new Vector3(-sx * (2 + 6 * (float)rnd.NextDouble()), 2.5f + 4 * (float)rnd.NextDouble(), H() * 4);
                fc.a = .3f + .18f * (float)rnd.NextDouble();
                emis.startColor = fc; emis.startSize = 3.5f + 3.5f * (float)rnd.NextDouble(); emis.startLifetime = 3f + 1.8f * (float)rnd.NextDouble();
                emis.rotation = rnd.Next(360);
                fumeeBut.Emit(emis, 1);
            }
            emis.ResetRotation();
            if (!rejeu) { gerbeA = Lecture.Maintenant + 1.3f; gerbeSalve = 0; gerbeCote = cote; DernierBut = Lecture.Maintenant; }
            eclairBut.transform.localPosition = new Vector3(p.x - sx * 5, Mathf.Max(6, p.y + 2), p.z); eclairBut.color = Color.Lerp(butCouleur, Color.white, .45f);
            // passe AAA 4 : aussi en Bas (une seule lumière, 1,6 s : rien pour un GPU intégré), c'est elle qui fait lire le but
            eclairBut.enabled = true;
            // confettis : deux canons au-dessus des poteaux, vers le terrain ; 3 sur 5 aux couleurs du camp, 2 sur 5 dorés
            // passe AAA 5 (jury n°4 : « confettis pendant le ralenti ») : aucun confetti rejoué au ralenti (ButAuRalenti vide aussi ceux du direct)
            int n = rejeu ? 0 : Particules(480);
            var camp = confettisCamp[cote];
            for (int k = 0; k < n; k++)
            {
                float cz = (k & 1) == 0 ? -GW : GW;
                emis.position = new Vector3(sx * (FX - 1), GH + 1.5f, cz) + transform.position;
                emis.velocity = new Vector3(-sx * (4 + 10 * (float)rnd.NextDouble()), 9 + 12 * (float)rnd.NextDouble(), -Mathf.Sign(cz) * 3 + H() * 9);
                emis.startSize = .3f + .16f * (float)rnd.NextDouble();
                emis.rotation3D = new Vector3(rnd.Next(360), rnd.Next(360), rnd.Next(360));
                emis.startLifetime = 3 + 2.5f * (float)rnd.NextDouble();
                emis.startColor = Color.white;
                (k % 5 < 3 ? camp : confettisOr).Emit(emis, 1);
            }
            emis.ResetStartSize(); emis.ResetRotation();
        }

        void MajBut(float now, float dt)
        {
            if (butT < 0) return;
            float t = now - butT;
            float doux = AnimReduites ? .4f : 1;
            Gerbes(now);
            if (t > 1.6f) { butT = -1; boule.gameObject.SetActive(false); onde.gameObject.SetActive(false); ondeBut.gameObject.SetActive(false); ondeFine.gameObject.SetActive(false); flashSol.gameObject.SetActive(false); ondeBulle.gameObject.SetActive(false); eclairBut.enabled = false; return; }
            // caméra dans la cage : ni boule ni onde verticale devant l'objectif (l'image entière virait à la couleur du camp)
            bool dansBut = cam != null && Mathf.Abs(cam.transform.localPosition.x) > FX - .5f;
            if (boule.gameObject.activeSelf == dansBut) { boule.gameObject.SetActive(!dansBut); ondeBut.gameObject.SetActive(!dansBut); }
            // éclair : deux ou trois images à pleine force, puis il s'éteint en 0,35 s en virant à la couleur du camp
            float b = Mathf.Clamp01(t / .35f);
            boule.localScale = Vector3.one * Mathf.Lerp(7, 22, 1 - (1 - b) * (1 - b));
            if (cam != null)
            {
                var vc = cam.transform.localPosition - butCentre;
                if (vc.sqrMagnitude > .01f) boule.localRotation = Quaternion.LookRotation(vc.normalized);
            }
            // onde de choc : anneau fin et vif qui part vite ; éclair au sol bref (0,3 s)
            float of = Mathf.Clamp01(t / .7f);
            float rf = Mathf.Lerp(2, 36, 1 - (1 - of) * (1 - of) * (1 - of));
            ondeFine.localScale = new Vector3(rf, 1, rf);
            ondeFineM.SetColor(ID_COULEUR, Color.Lerp(Color.white, butCouleur, .5f) * (1 - of) * 2.4f * doux);
            float fs = Mathf.Clamp01(t / .3f);
            flashSol.localScale = new Vector3(6 + fs * 10, 1, 6 + fs * 10);
            flashSolM.SetColor(ID_COULEUR, new Color(butCouleur.r, butCouleur.g, butCouleur.b, .55f) * (1 - fs) * doux);
            float crete = t < .05f ? 1.6f : 1.6f * Mathf.Exp(-(t - .05f) * 9);
            var cb0 = Color.Lerp(new Color(1, .96f, .9f), butCouleur, Mathf.Clamp01(t / .2f)) * crete * (1 - b) * doux; cb0.a = 1;
            bouleM.SetColor(ID_COULEUR, cb0);
            // bulle de choc : anneau face caméra qui part de la boule et s'étend à ~13 m en 0,5 s, blanc puis couleur du camp
            float ob = Mathf.Clamp01(t / .5f);
            if (ondeBulle.gameObject.activeSelf)
            {
                float rb = Mathf.Lerp(1.5f, 13, 1 - (1 - ob) * (1 - ob) * (1 - ob));
                ondeBulle.localScale = new Vector3(rb, 1, rb);
                if (cam != null)
                {
                    var versCam = cam.transform.localPosition - butCentre;
                    if (versCam.sqrMagnitude > .01f) ondeBulle.localRotation = Quaternion.LookRotation(versCam.normalized) * Quaternion.Euler(90, 0, 0);
                    // trop près de l'objectif (caméra dans la cage) : on l'éteint plutôt que de remplir l'image
                    if (versCam.sqrMagnitude < rb * rb * 1.2f) ob = 1;
                }
                ondeBulleM.SetColor(ID_COULEUR, Color.Lerp(new Color(1.6f, 1.6f, 1.6f), butCouleur * 2.2f, Mathf.Clamp01(ob * 2)) * (1 - ob) * doux);
            }
            float o = Mathf.Clamp01(t / 1.4f);
            float r = Mathf.Lerp(3, 48, 1 - (1 - o) * (1 - o));
            onde.localScale = new Vector3(r, 1, r); ondeBut.localScale = new Vector3(r * .3f, 1, r * .3f);
            ondeM.SetColor(ID_COULEUR, butCouleur * (1 - o) * 1.8f * doux);
            // éclair : crête très forte pendant 0,06 s, presque éteint à 0,15 s, puis une lueur qui meurt
            if (eclairBut.enabled) eclairBut.intensity = (t < .06f ? 55 : 55 * Mathf.Exp(-(t - .06f) * 22) + 6 * Mathf.Exp(-t * 4)) * doux;
        }

        /// <summary>
        /// Pyrotechnie en tribune (passe 2) : gerbes d'étincelles aux couleurs du camp qui marque, tirées du bord des tribunes
        /// derrière son but adverse pendant 1,3 s ; quantités selon la qualité (Particules : très légère en Bas), aucune avec les
        /// animations réduites.
        /// </summary>
        void Gerbes(float now)
        {
            if (gerbes == null || now > gerbeA || now < gerbeSalve || AnimReduites || gerbeCote < 0) return;
            gerbeSalve = now + .06f;   // salves régulières, quelle que soit la cadence d'image
            // le but marqué par le camp 0 est à droite (+x), comme SurBut
            float sx = gerbeCote == 0 ? 1 : -1;
            int n = Particules(5);
            var c = EQ[gerbeCote]; var clair = Color.Lerp(c, Color.white, .45f);
            foreach (float z in new[] { -30f, -12f, 12f, 30f })
            {
                var base0 = transform.TransformPoint(new Vector3(sx * 70.5f, 3.2f, z));
                for (int k = 0; k < n; k++)
                {
                    emis.position = base0;
                    emis.velocity = new Vector3(-sx * (1 + 3 * (float)rnd.NextDouble()) + H() * 1.5f, 19 + 9 * (float)rnd.NextDouble(), H() * 2);
                    emis.startColor = (k & 1) == 0 ? c * 2.2f : clair * 1.8f;
                    emis.startSize = .2f + .15f * (float)rnd.NextDouble();
                    emis.startLifetime = .9f + .6f * (float)rnd.NextDouble();
                    gerbes.Emit(emis, 1);
                }
            }
        }

        /* ---------- textures des effets et des voitures (faites une fois, partagées) ---------- */

        static Texture2D texDouce, texTrainee, texFaisceau, texCarbone, texPaillettes;
        /// <summary>Répétitions de la texture de paillettes et du carbone par mètre (UV des modèles en mètres, outils/blender/voitures.py).</summary>
        const float PAILLETTES = 5, CARBONE = 3.5f;

        /// <summary>Met la tache douce sur un matériau de particules lumineuses et le renvoie.</summary>
        static Material Doux(Material m) { m.SetTexture("_BaseMap", TextureDouce()); return m; }

        /// <summary>Tache ronde (64 × 64) : cœur dense, bord en gaussienne qui tombe à zéro (étincelles, braises, éclats).</summary>
        static Texture2D TextureDouce()
        {
            if (texDouce != null) return texDouce;
            const int N = 64;
            var t = new Texture2D(N, N, TextureFormat.RGBA32, true) { name = "Tache douce", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = (x + .5f) / N * 2 - 1, dy = (y + .5f) / N * 2 - 1, d2 = dx * dx + dy * dy;
                    float a = Mathf.Exp(-d2 * 5.5f) * Mathf.Clamp01((1 - d2) * 4);
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            t.SetPixels32(px); t.Apply(true);
            return texDouce = t;
        }

        /// <summary>Traînées (8 × 64, v en travers du ruban) : gaussienne en travers, aucun bord franc quel que soit l'angle de vue.</summary>
        static Texture2D TextureTrainee()
        {
            if (texTrainee != null) return texTrainee;
            const int W = 8, H = 64;
            var t = new Texture2D(W, H, TextureFormat.RGBA32, true) { name = "Traînée", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
            {
                float v = (y + .5f) / H * 2 - 1, a = Mathf.Exp(-v * v * 6) * Mathf.Clamp01((1 - Mathf.Abs(v)) * 6);
                for (int x = 0; x < W; x++) px[y * W + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            t.SetPixels32(px); t.Apply(true);
            return texTrainee = t;
        }

        /// <summary>
        /// Faisceau de projecteur (32 × 128 ; u en travers, v le long) : gaussienne en travers, montée douce à la lentille, longue
        /// décroissance vers le bout, comme un cône de lumière dans la brume vu de côté.
        /// </summary>
        static Texture2D TextureFaisceau()
        {
            if (texFaisceau != null) return texFaisceau;
            const int W = 32, H = 128;
            var t = new Texture2D(W, H, TextureFormat.RGBA32, true) { name = "Faisceau", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = (x + .5f) / W * 2 - 1, v = (y + .5f) / H;
                    float travers = Mathf.Exp(-u * u * 4.2f) * Mathf.Clamp01((1 - Mathf.Abs(u)) * 5);
                    float le = Mathf.SmoothStep(0, 1, v / .06f) * Mathf.Pow(1 - v, 1.7f);
                    px[y * W + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(travers * le) * 255));
                }
            t.SetPixels32(px); t.Apply(true);
            return texFaisceau = t;
        }

        /// <summary>Carbone sergé 2 × 2 (64 × 64, 8 mèches par côté) : mèches bombées, alternance des sens, à multiplier par la couleur du carbone.</summary>
        static Texture2D TextureCarbone()
        {
            if (texCarbone != null) return texCarbone;
            const int N = 64, S = 8;
            var t = new Texture2D(N, N, TextureFormat.RGBA32, true) { name = "Carbone", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    int cx = x / S, cy = y / S;
                    bool horiz = ((cx + cy) & 3) < 2;
                    float f = horiz ? (y % S + .5f) / S : (x % S + .5f) / S;
                    float k = (horiz ? 1f : .72f) * (.62f + .38f * Mathf.Sin(f * Mathf.PI));
                    byte b = (byte)(Mathf.Clamp01(k) * 255);
                    px[y * N + x] = new Color32(b, b, b, 255);
                }
            t.SetPixels32(px); t.Apply(true);
            return texCarbone = t;
        }

        /// <summary>Paillettes de la peinture métallisée (128 × 128) : grain fin à ±5 %, quelques éclats ; s'efface au loin (mipmaps).</summary>
        static Texture2D TexturePaillettes()
        {
            if (texPaillettes != null) return texPaillettes;
            const int N = 128;
            var t = new Texture2D(N, N, TextureFormat.RGBA32, true) { name = "Paillettes", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            var px = new Color32[N * N];
            uint h = 2463534242;
            for (int i = 0; i < N * N; i++)
            {
                h ^= h << 13; h ^= h >> 17; h ^= h << 5;
                float r = (h & 0xffff) / 65535f;
                float k = .95f + .05f * r + (r > .985f ? .05f : 0);
                byte b = (byte)(Mathf.Clamp01(k) * 255);
                px[i] = new Color32(b, b, b, 255);
            }
            t.SetPixels32(px); t.Apply(true);
            return texPaillettes = t;
        }

        /// <summary>
        /// Faisceau volumétrique : trois plans croisés le long de +Z (largeur r0 à la lentille, r1 au bout), texturés en dégradé
        /// (TextureFaisceau). Vu de côté, il n'a plus d'arête franche (l'ancien cône à 12 faces se lisait en triangles plats).
        /// </summary>
        static Mesh MaillageFaisceau(float longueur, float r0, float r1)
        {
            const int PLANS = 3, SEG = 6;
            var v = new Vector3[PLANS * (SEG + 1) * 2]; var uv = new Vector2[v.Length]; var t = new int[PLANS * SEG * 6];
            int iv = 0, it = 0;
            for (int p = 0; p < PLANS; p++)
            {
                float a = p * Mathf.PI / PLANS; var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                int b = iv;
                for (int s = 0; s <= SEG; s++)
                {
                    float k = s / (float)SEG, w = Mathf.Lerp(r0, r1, k);
                    var c = new Vector3(0, 0, k * longueur);
                    v[iv] = c - dir * w; uv[iv++] = new Vector2(0, k);
                    v[iv] = c + dir * w; uv[iv++] = new Vector2(1, k);
                }
                for (int s = 0; s < SEG; s++)
                {
                    int q = b + s * 2;
                    t[it++] = q; t[it++] = q + 2; t[it++] = q + 1; t[it++] = q + 1; t[it++] = q + 2; t[it++] = q + 3;
                }
            }
            var m = new Mesh { name = "Faisceau", vertices = v, uv = uv, triangles = t };
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        /* ---------- maillages ---------- */

        /// <summary>Cône de flamme le long de -Z (base ronde au point d'origine, pointe à -1), alpha qui s'efface vers la pointe.</summary>
        static Mesh Cone(int n)
        {
            var v = new Vector3[n * 2 + 2]; var col = new Color[v.Length]; var t = new int[n * 6];
            for (int k = 0; k <= n; k++)
            {
                float a = k * Mathf.PI * 2 / n;
                v[k] = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0); col[k] = new Color(1, 1, 1, .9f);
                v[n + 1 + k] = new Vector3(Mathf.Cos(a) * .25f, Mathf.Sin(a) * .25f, -1); col[n + 1 + k] = new Color(1, 1, 1, 0);
            }
            for (int k = 0; k < n; k++)
            {
                int a = k, b = k + 1, c = n + 1 + k, d = n + 2 + k;
                t[k * 6] = a; t[k * 6 + 1] = c; t[k * 6 + 2] = b; t[k * 6 + 3] = b; t[k * 6 + 4] = c; t[k * 6 + 5] = d;
            }
            var m = new Mesh { name = "Flamme", vertices = v, colors = col, triangles = t };
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        /// <summary>Carré de 1 m (plan XY, UV 0 à 1) à deux faces : halos, traces au sol.</summary>
        static Mesh Quad()
        {
            var v = new[] { new Vector3(-.5f, -.5f, 0), new Vector3(.5f, -.5f, 0), new Vector3(.5f, .5f, 0), new Vector3(-.5f, .5f, 0) };
            var uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            var m = new Mesh { name = "Carré", vertices = v, uv = uv, triangles = new[] { 0, 2, 1, 0, 3, 2, 0, 1, 2, 0, 2, 3 } };
            m.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back }; m.RecalculateBounds();
            return m;
        }

        /// <summary>
        /// Confetti : rectangle de 1 × 0,55 plié en son milieu (la lumière n'éclaire pas les deux moitiés pareil : il est ombré),
        /// avec deux faces à normales opposées (éclairé correctement des deux côtés, sans dépendre du mode de culling du shader).
        /// </summary>
        static Mesh MaillageConfetti()
        {
            const float L = .5f, H = .275f, PLI = .07f;
            var p = new[] { new Vector3(-L, -H, 0), new Vector3(0, -H, PLI), new Vector3(L, -H, 0), new Vector3(-L, H, 0), new Vector3(0, H, PLI), new Vector3(L, H, 0) };
            var v = new Vector3[12]; var uv = new Vector2[12];
            for (int k = 0; k < 6; k++) { v[k] = v[k + 6] = p[k]; uv[k] = uv[k + 6] = new Vector2(k % 3 * .5f, k / 3); }
            int[] face = { 0, 3, 1, 1, 3, 4, 1, 4, 2, 2, 4, 5 };
            var t = new int[24];
            for (int k = 0; k < 12; k += 3)
            {
                t[k] = face[k]; t[k + 1] = face[k + 1]; t[k + 2] = face[k + 2];
                t[12 + k] = face[k] + 6; t[12 + k + 1] = face[k + 2] + 6; t[12 + k + 2] = face[k + 1] + 6;
            }
            var m = new Mesh { name = "Confetti", vertices = v, uv = uv, triangles = t };
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        /// <summary>Anneau plat (plan XZ) de rayon 1, épaisseur relative 1 - interieur, bord intérieur transparent.</summary>
        static Mesh Anneau(int n, float interieur)
        {
            var v = new Vector3[(n + 1) * 2]; var col = new Color[v.Length]; var t = new int[n * 6];
            for (int k = 0; k <= n; k++)
            {
                float a = k * Mathf.PI * 2 / n;
                v[k * 2] = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); col[k * 2] = Color.white;
                v[k * 2 + 1] = new Vector3(Mathf.Cos(a) * interieur, 0, Mathf.Sin(a) * interieur); col[k * 2 + 1] = new Color(1, 1, 1, 0);
            }
            for (int k = 0; k < n; k++)
            {
                int a = k * 2, b = a + 1, c = a + 2, d = a + 3;
                t[k * 6] = a; t[k * 6 + 1] = b; t[k * 6 + 2] = c; t[k * 6 + 3] = c; t[k * 6 + 4] = b; t[k * 6 + 5] = d;
            }
            var m = new Mesh { name = "Anneau", vertices = v, colors = col, triangles = t };
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }
    }
}
