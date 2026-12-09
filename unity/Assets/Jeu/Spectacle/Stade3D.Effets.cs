using UnityEngine;
using UnityEngine.Rendering;

namespace Kickdrive.Spectacle
{
    /// <summary>
    /// Effets des voitures et des buts (P25, #431) : flamme de boost à chaque sortie d'échappement (cœur blanc, enveloppe à la couleur
    /// du côté, scintillement), traînée de boost et braises, explosion lumineuse du but (éclair, boule, onde au sol et dans le but,
    /// confettis aux couleurs de l'équipe), étincelles d'atterrissage et de contact entre voitures adverses.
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

        ParticleSystem boostPs, confettis, contacts, fumeeBut, gerbes;
        Transform boule, onde, ondeBut, ondeFine, flashSol;
        Material bouleM, ondeM, ondeFineM, flashSolM;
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
            var env = Lum(Additif, Color.Lerp(c, new Color(1, .55f, .15f), .45f) * 1.6f);
            var coeur = Lum(Additif, new Color(1.6f, 1.45f, 1.1f, 1));
            flammesN[i] = new Transform[MAX_ECHAP];
            for (int k = 0; k < MAX_ECHAP; k++)
            {
                var f = new GameObject("Flamme"); f.layer = COUCHE; f.transform.SetParent(support.transform, false);
                Forme("Enveloppe", f.transform, coneFlamme, env).transform.localScale = new Vector3(.34f, .34f, 1.6f);
                Forme("Cœur", f.transform, coneFlamme, coeur).transform.localScale = new Vector3(.17f, .17f, .9f);
                flammesN[i][k] = f.transform;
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
            var tm = Lum(Additif, Color.white); tm.SetTexture("_BaseMap", TextureTrainee());
            tr.sharedMaterial = tm; tr.time = .32f; tr.minVertexDistance = .4f; tr.numCapVertices = 0;
            tr.textureMode = LineTextureMode.Stretch;
            tr.widthCurve = new AnimationCurve(new Keyframe(0, .62f), new Keyframe(.3f, .5f), new Keyframe(1, .08f));
            var gr = new Gradient();
            gr.SetKeys(new[] { new GradientColorKey(Color.Lerp(c, Color.white, .35f), 0), new GradientColorKey(c, .25f), new GradientColorKey(c * .7f, 1) },
                new[] { new GradientAlphaKey(.55f, 0), new GradientAlphaKey(.3f, .35f), new GradientAlphaKey(0, 1) });
            tr.colorGradient = gr;
            tr.shadowCastingMode = ShadowCastingMode.Off; tr.emitting = false;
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
            confettis = Systeme(R, "Confettis", Transparent, 900, false);
            var cm = confettis.main; cm.gravityModifier = .28f; cm.startRotation3D = true;
            var rot = confettis.rotationOverLifetime; rot.enabled = true; rot.separateAxes = true;
            rot.x = new ParticleSystem.MinMaxCurve(-6, 6); rot.y = new ParticleSystem.MinMaxCurve(-6, 6); rot.z = new ParticleSystem.MinMaxCurve(-4, 4);
            var frein = confettis.limitVelocityOverLifetime; frein.enabled = true; frein.limit = 7; frein.dampen = .12f;
            var cr = confettis.GetComponent<ParticleSystemRenderer>(); cr.alignment = ParticleSystemRenderSpace.World;
            var bm = boostPs.main; bm.gravityModifier = -.05f;
            var km = contacts.main; km.gravityModifier = 1.4f;

            bouleM = Lum(Additif, Color.white);
            var bg = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(bg.GetComponent<Collider>());
            bg.name = "Boule du but"; bg.layer = COUCHE; bg.transform.SetParent(R, false);
            var br = bg.GetComponent<MeshRenderer>(); br.sharedMaterial = bouleM; br.shadowCastingMode = ShadowCastingMode.Off;
            boule = bg.transform; bg.SetActive(false);
            ondeM = Lum(Additif, Color.white);
            onde = Forme("Onde", R, anneau, ondeM).transform; onde.gameObject.SetActive(false);
            ondeBut = Forme("Onde du but", R, anneau, ondeM).transform; ondeBut.gameObject.SetActive(false);
            // passe 2 : onde de choc fine et rapide, éclair au sol, fumée et gerbes d'étincelles en tribune aux couleurs du camp
            ondeFineM = Lum(Additif, Color.white);
            ondeFine = Forme("Onde de choc", R, Anneau(64, .93f), ondeFineM).transform; ondeFine.gameObject.SetActive(false);
            flashSolM = Lum(Additif, Color.white);
            flashSol = Forme("Éclair au sol", R, Disque(1, 32), flashSolM).transform; flashSol.gameObject.SetActive(false);
            fumeeBut = Systeme(R, "Fumée du but", Transparent, 160, false);
            var fm = fumeeBut.main; fm.gravityModifier = -.03f;
            fumeeBut.GetComponent<ParticleSystemRenderer>().sharedMaterial.SetTexture("_BaseMap", TextureNuage());
            var fz = fumeeBut.sizeOverLifetime; fz.enabled = true; fz.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, .45f, 1, 1.6f));
            var ff = fumeeBut.limitVelocityOverLifetime; ff.enabled = true; ff.limit = 2.5f; ff.dampen = .1f;
            gerbes = Systeme(R, "Gerbes du but", Additif, 900, true);
            var gm = gerbes.main; gm.gravityModifier = 1.1f;
            var lg = new GameObject("Éclair du but"); lg.layer = COUCHE; lg.transform.SetParent(R, false);
            eclairBut = lg.AddComponent<Light>(); eclairBut.type = LightType.Point; eclairBut.range = 70; eclairBut.intensity = 0;
            eclairBut.cullingMask = 1 << COUCHE; eclairBut.shadows = LightShadows.None; eclairBut.enabled = false;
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

        /// <summary>Flamme, traînée et braises d'une voiture qui boost.</summary>
        void Boost(int i, bool vite, float now, float dt, bool trainee = true)
        {
            var f = flammes[i];
            if (f.gameObject.activeSelf != vite) { f.gameObject.SetActive(vite); boostDepuis[i] = now; }
            trainees[i].emitting = vite && trainee;
            if (!trainee && trainees[i].positionCount > 0) trainees[i].Clear();
            if (!vite) return;
            // allumage : la flamme jaillit (plus longue la première demi-seconde), puis scintille
            float jaillit = 1 + .5f * Mathf.Clamp01(1 - (now - boostDepuis[i]) * 2);
            float s = (.85f + .3f * Mathf.PerlinNoise(now * 14, i * 3.7f)) * jaillit;
            float l = (.8f + .45f * Mathf.PerlinNoise(i * 5.1f, now * 17)) * jaillit;
            var fs = new Vector3(s, s, l);
            for (int k = 0; k < echapN[i]; k++) flammesN[i][k].localScale = fs;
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
                    }
                    hautPrec[i] = on ? hauteur[i] : 0;
                }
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
                    }
            }
            MajBut(now, dt);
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

        /// <summary>Explosion du but : éclair, boule lumineuse, onde au sol et dans la cage, confettis aux couleurs de l'équipe qui marque.</summary>
        void EffetBut(int cote, Vector3 p)
        {
            if (confettis == null) return;
            butT = Time.unscaledTime; butCouleur = EQ[cote];
            float sx = Mathf.Sign(p.x);
            boule.localPosition = p; onde.localPosition = new Vector3(p.x - sx * 2, .12f, p.z); ondeBut.localPosition = new Vector3(sx * (FX + .4f), GH * .5f, 0);
            onde.localRotation = Quaternion.identity; ondeBut.localRotation = Quaternion.Euler(0, 0, 90);
            boule.gameObject.SetActive(true); onde.gameObject.SetActive(true); ondeBut.gameObject.SetActive(true);
            ondeFine.localPosition = new Vector3(p.x - sx * 2, .14f, p.z); ondeFine.gameObject.SetActive(true);
            flashSol.localPosition = new Vector3(p.x - sx * 3, .1f, p.z); flashSol.gameObject.SetActive(true);
            // fumée aux couleurs du camp, roulée à l'entrée du but (version légère en Bas)
            int nf = Particules(46);
            var fc = Color.Lerp(new Color(.55f, .58f, .64f), butCouleur, .45f);
            for (int k = 0; k < nf; k++)
            {
                emis.position = transform.TransformPoint(new Vector3(sx * (FX - 1.5f) + H() * 1.5f, .8f + (float)rnd.NextDouble() * 2.5f, H() * GW));
                emis.velocity = new Vector3(-sx * (1 + 3 * (float)rnd.NextDouble()), .6f + (float)rnd.NextDouble(), H() * 2);
                fc.a = .26f + .14f * (float)rnd.NextDouble();
                emis.startColor = fc; emis.startSize = 3.5f + 3 * (float)rnd.NextDouble(); emis.startLifetime = 2.6f + 1.6f * (float)rnd.NextDouble();
                emis.rotation = rnd.Next(360);
                fumeeBut.Emit(emis, 1);
            }
            emis.ResetRotation();
            gerbeA = Time.unscaledTime + 1.3f; gerbeSalve = 0; gerbeCote = cote;
            eclairBut.transform.localPosition = new Vector3(p.x - sx * 6, 8, p.z); eclairBut.color = Color.Lerp(butCouleur, Color.white, .35f);
            eclairBut.enabled = Qualite.Niveau != Qualite.Bas;
            // confettis : deux canons au-dessus des poteaux, vers le terrain
            var clair = Color.Lerp(butCouleur, Color.white, .55f);
            int n = Particules(520);
            for (int k = 0; k < n; k++)
            {
                float cz = (k & 1) == 0 ? -GW : GW;
                emis.position = new Vector3(sx * (FX - 1), GH + 1.5f, cz) + transform.position;
                emis.velocity = new Vector3(-sx * (4 + 10 * (float)rnd.NextDouble()), 9 + 12 * (float)rnd.NextDouble(), -Mathf.Sign(cz) * 3 + H() * 9);
                int t = k % 5;
                emis.startColor = t < 2 ? butCouleur : t < 4 ? clair : new Color(1, .86f, .35f);
                emis.startSize3D = new Vector3(.32f, .18f, 1);
                emis.rotation3D = new Vector3(rnd.Next(360), rnd.Next(360), rnd.Next(360));
                emis.startLifetime = 3 + 2.5f * (float)rnd.NextDouble();
                confettis.Emit(emis, 1);
            }
            emis.ResetStartSize(); emis.ResetRotation();
        }

        void MajBut(float now, float dt)
        {
            if (butT < 0) return;
            float t = now - butT;
            float doux = AnimReduites ? .4f : 1;
            Gerbes(now);
            if (t > 1.6f) { butT = -1; boule.gameObject.SetActive(false); onde.gameObject.SetActive(false); ondeBut.gameObject.SetActive(false); ondeFine.gameObject.SetActive(false); flashSol.gameObject.SetActive(false); eclairBut.enabled = false; return; }
            // caméra dans la cage (ralenti, angle du but) : ni boule ni onde verticale devant l'objectif (l'image entière virait à la couleur du camp)
            bool dansBut = cam != null && Mathf.Abs(cam.transform.localPosition.x) > FX - .5f;
            if (boule.gameObject.activeSelf == dansBut) { boule.gameObject.SetActive(!dansBut); ondeBut.gameObject.SetActive(!dansBut); }
            float b = Mathf.Clamp01(t / .55f);
            boule.localScale = Vector3.one * Mathf.Lerp(2, 10, 1 - (1 - b) * (1 - b));
            // onde de choc : anneau fin et vif qui part vite ; éclair au sol bref (0,3 s)
            float of = Mathf.Clamp01(t / .7f);
            float rf = Mathf.Lerp(2, 36, 1 - (1 - of) * (1 - of) * (1 - of));
            ondeFine.localScale = new Vector3(rf, 1, rf);
            ondeFineM.SetColor(ID_COULEUR, Color.Lerp(Color.white, butCouleur, .5f) * (1 - of) * 2.4f * doux);
            float fs = Mathf.Clamp01(t / .3f);
            flashSol.localScale = new Vector3(6 + fs * 10, 1, 6 + fs * 10);
            flashSolM.SetColor(ID_COULEUR, new Color(butCouleur.r, butCouleur.g, butCouleur.b, .55f) * (1 - fs) * doux);
            bouleM.SetColor(ID_COULEUR, Color.Lerp(Color.white, butCouleur, b) * (1 - b) * 1.6f * doux);
            float o = Mathf.Clamp01(t / 1.4f);
            float r = Mathf.Lerp(3, 48, 1 - (1 - o) * (1 - o));
            onde.localScale = new Vector3(r, 1, r); ondeBut.localScale = new Vector3(r * .3f, 1, r * .3f);
            ondeM.SetColor(ID_COULEUR, butCouleur * (1 - o) * 1.8f * doux);
            if (eclairBut.enabled) eclairBut.intensity = 14 * Mathf.Exp(-t * 5) * doux;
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
