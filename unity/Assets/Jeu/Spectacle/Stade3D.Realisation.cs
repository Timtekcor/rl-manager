using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Kickdrive.Spectacle
{
    /// <summary>
    /// Réalisation TV du stade (P16, #422) : les plans de l'entrée des équipes (vue d'ensemble, équipe bleue, équipe orange,
    /// face-à-face), les trois angles du ralenti d'un but (derrière le buteur, latéral, caméra du but) et, en LAN, le show
    /// lumière : faisceaux qui balaient la salle, bandeaux aux couleurs des équipes, fumée au sol et jets d'étincelles.
    /// Les effets coûteux (fumée, faisceaux, étincelles) sont coupés en qualité Bas ; avec les animations réduites,
    /// les caméras ne bougent pas (coupes seulement) et rien ne clignote.
    /// </summary>
    public sealed partial class Stade3D
    {
        /// <summary>Réglage d'accessibilité « animations réduites » (donné par l'écran du match).</summary>
        public static bool AnimReduites;
        /// <summary>Plan de l'entrée des équipes : −1 aucun, 0 vue d'ensemble, 1 équipe bleue, 2 équipe orange, 3 face-à-face.</summary>
        public int PlanEntree { get; private set; } = -1;

        float planDebut, prochainJet;
        bool couper, entreeLan, special;
        int angleVu = -1;
        GameObject faisceaux;
        ParticleSystem fumee;

        bool Effets => entreeLan && Qualite.Niveau != Qualite.Bas;

        /// <summary>Angle du ralenti que la caméra montre (−1 hors ralenti) et image de la dernière coupe : le clip GIF part après elle.</summary>
        public int AngleRendu => special && PlanEntree < 0 ? angleVu : -1;
        public int ImageCoupe { get; private set; } = -1;

        /// <summary>Passe au plan <paramref name="phase"/> de l'entrée des équipes (−1 : fin, retour à la caméra du match).</summary>
        public void Entree(int phase, bool lan)
        {
            if (!Pret || (phase == PlanEntree && lan == entreeLan)) return;
            PlanEntree = phase; entreeLan = lan; planDebut = Time.unscaledTime; prochainJet = 0;
            // chaque plan de l'entrée, et le retour au match, repartent d'un noir (coupe au noir, jamais de saut)
            CoupeAuNoir();
            bool fx = phase >= 0 && Effets;
            if (fx) CreerEffets();
            if (faisceaux != null) faisceaux.SetActive(fx);
            if (fumee != null) { if (fx) { if (!fumee.isEmitting) fumee.Play(); } else fumee.Stop(true, ParticleSystemStopBehavior.StopEmitting); }
            if (phase < 0) ledMat.SetColor("_EmissionColor", Color.white);
        }

        /// <summary>
        /// Préchauffage au lancement du jeu (saccade de 865 ms au début de l'entrée des équipes en qualité Haut) : construit le stade
        /// et ses effets, puis le rend une fois hors écran sous plusieurs angles, effets allumés (voitures, flammes, étincelles, fumée,
        /// faisceaux), dans une image au même anticrénelage que le match. Unity compile alors les shaders et leurs variantes (ombres,
        /// SMAA, bloom) et crée les textures du rendu pendant le chargement, et plus à la première image du direct. Rien n'est visible.
        /// </summary>
        public void Prechauffer()
        {
            using var _m = Mesure.Section("stade.prechauffage");
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || (Pret && L != null)) return;
            if (!Pret) Construire();
            racine.SetActive(true);
            bool camAvant = cam.enabled; cam.enabled = false;
            int w0 = demW, h0 = demH;
            Taille(480, 270);
            if (Qualite.Niveau != Qualite.Bas) CreerEffets();
            if (faisceaux != null) faisceaux.SetActive(true);
            for (int i = 0; i < 6; i++) { voitures[i].gameObject.SetActive(true); flammes[i].gameObject.SetActive(true); voitures[i].localPosition = new Vector3(-30 + i * 12, 0, (i % 2) * 8 - 4); }
            if (fumee != null) fumee.Emit(4);
            var ep = new ParticleSystem.EmitParams { position = new Vector3(0, 2, 0), startSize = .5f, startLifetime = .5f, startColor = Color.white };
            eclats.Emit(ep, 4);
            // vue d'ensemble, plan d'équipe (voitures de près) et caméra de diffusion
            var plans = new[] { (new Vector3(0, 46, -110), 46f), (new Vector3(-12, 3.4f, 6), 46f), (new Vector3(0, RAIL_Y, RAIL_Z), 30f) };
            void Rendre()
            {
                foreach (var (pos, fov) in plans)
                {
                    cam.transform.localPosition = pos; cam.fieldOfView = fov;
                    cam.transform.LookAt(transform.TransformPoint(Vector3.up * 2));
                    cam.Render();
                }
            }
            // profondeur de champ et flou de mouvement : leurs shaders sont compilés ici aussi (Moyen et Haut)
            PrechaufferObjectif(true);
            Rendre();
            PrechaufferObjectif(false);
            // P25 : chaque arène aussi (décor, public, jets du but, reflets) : ses textures montent sur la carte graphique et les
            // shaders des particules du public et des effets sont compilés ici. Avant, les arènes restaient éteintes au préchauffage
            // et la première image du direct les rendait pour la première fois.
            PrechaufferArenes(Rendre);
            for (int i = 0; i < 6; i++) { flammes[i].gameObject.SetActive(false); trainees[i].Clear(); }
            eclats.Clear(true);
            if (fumee != null) fumee.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (faisceaux != null) faisceaux.SetActive(false);
            racine.SetActive(false);
            cam.enabled = camAvant;
            Taille(w0, h0);
        }

        /// <summary>Faisceaux et fumée, construits au premier show lumière (jamais en qualité Bas).</summary>
        void CreerEffets()
        {
            if (faisceaux != null) return;
            faisceaux = new GameObject("Faisceaux"); faisceaux.layer = COUCHE; faisceaux.transform.SetParent(racine.transform, false);
            faisceaux.transform.localPosition = new Vector3(0, WH + 34, 0);
            // faisceaux volumétriques doux (plans croisés en dégradé, comme les lyres des arènes), plus des barres à arêtes franches
            var lum = Lum(Additif, new Color(.55f, .7f, 1f, .16f)); lum.SetTexture("_BaseMap", TextureFaisceau());
            var mf = MaillageFaisceau(96, .6f, 6.5f);
            for (int i = 0; i < 4; i++)
            {
                var n = new GameObject("Faisceau"); n.layer = COUCHE; n.transform.SetParent(faisceaux.transform, false);
                n.transform.localRotation = Quaternion.Euler(58 + 8 * (i % 2), i * 90 + 45, 0);
                Forme("Lumière", n.transform, mf, lum);
            }

            var go = new GameObject("Fumée"); go.layer = COUCHE; go.transform.SetParent(racine.transform, false);
            go.transform.localPosition = new Vector3(0, .5f, 0);
            fumee = go.AddComponent<ParticleSystem>();
            fumee.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = fumee.main; m.loop = true; m.playOnAwake = false; m.maxParticles = Qualite.Niveau == Qualite.Haut ? 90 : 50;
            m.startLifetime = new ParticleSystem.MinMaxCurve(4.5f, 7f); m.startSpeed = new ParticleSystem.MinMaxCurve(.4f, 1.6f);
            m.startSize = new ParticleSystem.MinMaxCurve(9, 17); m.gravityModifier = -.015f; m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.startColor = new Color(.62f, .66f, .78f, .16f);
            var em = fumee.emission; em.rateOverTime = Qualite.Niveau == Qualite.Haut ? 14 : 8;
            var sh = fumee.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(FX * 1.9f, .4f, FZ * 1.9f);
            var col = fumee.colorOverLifetime; col.enabled = true;
            var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .25f), new GradientAlphaKey(0, 1) });
            col.color = gr;
            var r = go.GetComponent<ParticleSystemRenderer>();
            var mat = Lum(Transparent, Color.white); mat.SetTexture("_BaseMap", TextureNuage());
            r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off;
            SetCouche(faisceaux); SetCouche(go);
        }

        /// <summary>Tache ronde et douce pour la fumée.</summary>
        static Texture2D TextureNuage()
        {
            const int N = 64;
            var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = (x + .5f) / N * 2 - 1, dy = (y + .5f) / N * 2 - 1, d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1 - d); a = a * a * (3 - 2 * a);
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            t.SetPixels32(px); t.Apply(false);
            return t;
        }

        /// <summary>Le show lumière de l'entrée en LAN : bandeaux aux couleurs des équipes, faisceaux qui tournent, jets d'étincelles.</summary>
        void Lumieres(float now, float dt)
        {
            if (PlanEntree < 0 || !entreeLan) return;
            float k = AnimReduites ? .5f : .5f + .5f * Mathf.Sin(now * 1.6f);
            ledMat.SetColor("_EmissionColor", Color.Lerp(EQ[0], EQ[1], k) * 1.8f);
            if (!Effets) return;
            if (faisceaux != null && !AnimReduites) faisceaux.transform.localRotation = Quaternion.Euler(0, now * 24, 0);
            // jets d'étincelles du côté de l'équipe présentée, pendant ses deux premières secondes
            if (AnimReduites || (PlanEntree != 1 && PlanEntree != 2) || now - planDebut > 2.2f || now < prochainJet) return;
            prochainJet = now + .07f;
            float sx = PlanEntree == 1 ? -1 : 1;
            var ep = new ParticleSystem.EmitParams();
            foreach (float sz in new[] { -1f, 1f })
                for (int i = 0; i < 6; i++)
                {
                    ep.position = new Vector3(sx * FX * .82f, .4f, sz * FZ * .55f);
                    ep.velocity = new Vector3((float)(rnd.NextDouble() - .5) * 4, 22 + (float)rnd.NextDouble() * 12, (float)(rnd.NextDouble() - .5) * 4);
                    ep.startColor = Color.Lerp(new Color(1.6f, 1.2f, .5f), EQ[PlanEntree - 1] * 1.6f, (float)rnd.NextDouble() * .5f);
                    ep.startSize = .35f + (float)rnd.NextDouble() * .3f;
                    ep.startLifetime = .9f + (float)rnd.NextDouble() * .6f;
                    eclats.Emit(ep, 1);
                }
        }

        /// <summary>Caméra de l'entrée ou du ralenti, à la place de celle du match ; faux s'il n'y en a pas.</summary>
        bool Realiser(float now, float dt, Vector3 bw)
        {
            // vitrine de l'accueil (Stade3D.Vitrine.cs) : sa caméra ; un match qui a pris le stade y met fin
            if (vitrine) { if (L == lecVitrine) { CamVitrine(now, dt); return true; } FinVitrine(); }
            Vector3 pos, voulu; float fov; bool entree = PlanEntree >= 0;
            if (entree) CamEntree(AnimReduites ? 0 : now - planDebut, out pos, out voulu, out fov);
            else if (L.Ralenti && L.RalentiAngle >= 0)
            {
                if (L.RalentiAngle != angleVu) { angleVu = L.RalentiAngle; couper = true; ImageCoupe = Time.frameCount; angleDebut = now; ralCote = bw.z >= 0 ? -1 : 1; }
                CamRalenti(bw, out pos, out voulu, out fov);
            }
            else { if (special) { special = false; couper = true; angleVu = -1; BloomCamBut(false); } return false; }
            special = true;
            // un changement de caméra demandé juste avant : le ralenti ou l'entrée le recouvre, il sera pris au retour du match
            if (bascule) { vueAppliquee = Vue; voitureAppliquee = CamVoiture; bascule = false; noirCible = 0; }
            MajNoir(dt);
            // caméra à l'épaule très légère sur les plans rapprochés (pas avec les animations réduites)
            if (!AnimReduites && !(entree && PlanEntree == 0))
            {
                float u = now * .45f;
                voulu += new Vector3(Mathf.PerlinNoise(u, 5.3f) - .5f, Mathf.PerlinNoise(2.9f, u) - .5f, Mathf.PerlinNoise(u, 8.7f) - .5f) * (entree ? .5f : .7f);
            }
            // caméra du but (tout près des effets du but) : bloom et flash d'exposition adoucis, l'image n'est plus délavée
            bool camBut = !entree && L.RalentiAngle == 2;
            BloomCamBut(camBut);
            if (couper) { camPos = pos; cible = voulu; camVit = Vector3.zero; cam.fieldOfView = fov; couper = false; coupeImage = Time.frameCount; }
            else
            {
                camPos = Vector3.SmoothDamp(camPos, pos, ref camVit, entree ? .5f : .12f, Mathf.Infinity, dt);
                cible = Vector3.Lerp(cible, voulu, 1 - Mathf.Exp(-dt * (entree ? 2.5f : 7f)));
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fov, dt * 3);
            }
            cam.transform.localPosition = camPos;
            cam.transform.LookAt(transform.TransformPoint(cible));
            secousse = Mathf.Max(0, secousse - dt * 1.4f);
            eclair = Mathf.Max(0, eclair - dt * 1.8f);
            reglage.postExposure.value = expoBase + eclair * (camBut ? .35f : 1.1f) + (entree && entreeLan && !AnimReduites ? .12f * Mathf.Sin(now * 2.2f) : 0) + ExpoNoir;
            // profondeur de champ sur le sujet (Moyen, Haut), flou de mouvement léger
            MajObjectif(dt, entree ? 4 : 3, Vector3.Distance(camPos, voulu));
            return true;
        }

        bool bloomBut;
        float angleDebut;
        /// <summary>Caméra du but : coin de la cage où elle se place (−1 / 1 en z), opposé au côté d'où vient le ballon au début du plan.</summary>
        float ralCote = 1;

        /// <summary>Bloom de l'arène, réduit de moitié et plus sélectif pendant la caméra du but.</summary>
        void BloomCamBut(bool but)
        {
            if (but == bloomBut) return;
            bloomBut = but;
            float force = decor?.BloomForce ?? 1.15f, seuil = decor?.BloomSeuil ?? 1.05f;
            bloom.intensity.Override(but ? force * .45f : force);
            bloom.threshold.Override(but ? seuil + .45f : seuil);
        }

        /// <summary>
        /// Plans de l'entrée : vue d'ensemble en grue qui tourne et descend, puis chaque équipe de face, au ras du sol, en travelling
        /// latéral lent (les trois voitures cadrées d'après leurs vraies places), grue sur le face-à-face.
        /// </summary>
        void CamEntree(float t, out Vector3 pos, out Vector3 voulu, out float fov)
        {
            switch (PlanEntree)
            {
                case 1:
                case 2:
                    if (PlanEquipe(PlanEntree - 1, t, out pos, out voulu, out fov)) break;
                    // repli (voitures pas encore placées) : l'ancien travelling
                    float s = PlanEntree == 1 ? 1 : -1;
                    pos = new Vector3(s * (-12 + t * .8f), 3.4f + t * .12f, s * (6 - t * .4f)); voulu = new Vector3(s * -36, 1.6f, s * -6); fov = 46; break;
                case 3:
                    pos = new Vector3(0, 14 + t * .9f, -54 + t * .7f); voulu = new Vector3(0, 2, 0); fov = 55; break;
                default:
                    float a = -1.9f + t * .16f;
                    pos = new Vector3(Mathf.Cos(a) * 110, 44 - t * 3f, Mathf.Sin(a) * 92); voulu = new Vector3(0, 2, 0); fov = 46; break;
            }
        }

        /// <summary>
        /// Plan d'une équipe à l'entrée : caméra basse (2,4 m qui monte à 3,4 m) devant ses trois voitures, tournée vers son but (les
        /// voitures regardent le centre, donc la caméra), à une distance qui les cadre toutes, en glissant de côté. Faux sans voiture.
        /// </summary>
        bool PlanEquipe(int eq, float t, out Vector3 pos, out Vector3 voulu, out float fov)
        {
            pos = voulu = Vector3.zero; fov = 42;
            var c = Vector3.zero; int n = 0;
            for (int i = eq * 3; i < eq * 3 + 3; i++) if (voitures[i].gameObject.activeSelf) { c += voitures[i].localPosition; n++; }
            if (n == 0) return false;
            c /= n;
            float r = 0;
            for (int i = eq * 3; i < eq * 3 + 3; i++) if (voitures[i].gameObject.activeSelf) { var d = voitures[i].localPosition - c; d.y = 0; r = Mathf.Max(r, d.magnitude); }
            float vers = eq == 0 ? 1 : -1;                      // du but de l'équipe vers le centre
            float dist = Mathf.Clamp(r * 1.5f + 9, 15, 38);
            float glisse = (t - 2.2f) * 1.6f * vers;           // travelling latéral lent, centré au milieu du plan
            pos = new Vector3(c.x + vers * dist, 2.4f + Mathf.Min(t, 4.4f) * .22f, Mathf.Clamp(c.z + glisse, -FZ + 3, FZ - 3));
            pos.x = Mathf.Clamp(pos.x, -FX + 3, FX - 3);
            voulu = c + Vector3.up * 1.3f;
            fov = Mathf.Clamp(2 * Mathf.Atan((r + 4) / Mathf.Max(8, Mathf.Abs(pos.x - c.x)) / 1.6f) * Mathf.Rad2Deg, 30, 50);
            return true;
        }

        /// <summary>
        /// Les trois angles du ralenti : derrière le buteur (bas, qui pousse lentement), au ras du mur latéral en longue focale, depuis
        /// le fond du but (au ras du sol, sous le toit du filet).
        /// </summary>
        void CamRalenti(Vector3 bw, out Vector3 pos, out Vector3 voulu, out float fov)
        {
            float sgn = L.ButCote == 0 ? 1 : L.ButCote == 1 ? -1 : (bw.x >= 0 ? 1 : -1);
            float t = AnimReduites ? 0 : Mathf.Clamp(Time.unscaledTime - angleDebut, 0, 6);
            switch (L.RalentiAngle)
            {
                case 1:
                    pos = new Vector3(Mathf.Clamp(bw.x - sgn * 9, -FX + 3, FX - 3), 3.2f, -FZ + 3.5f); voulu = bw; fov = 34 - t * .8f; break;
                case 2:
                {
                    // caméra du but (passe 2, jury : « ballon énorme au premier plan ») : dans le coin haut du fond de la cage, sous la
                    // barre, du côté opposé à l'arrivée du ballon ; le ballon entre en diagonale à ~10 m au lieu de foncer dans l'objectif.
                    // S'il s'approche quand même à moins de ~11 m, la visée glisse vers le jeu et la focale s'ouvre : il sort du cadre
                    // par le côté au lieu de le remplir.
                    pos = new Vector3(sgn * (FX + GD - 1.5f), GH - 1.4f, ralCote * (GW - 1.6f));
                    float d = Vector3.Distance(pos, bw), pres = Mathf.Clamp01((11f - d) / 5f);
                    var jeu = new Vector3(sgn * (FX - 16f), 2.2f, bw.z * .5f);
                    voulu = Vector3.Lerp(Vector3.Lerp(bw, new Vector3(0, 2, 0), .1f), jeu, pres * .6f);
                    fov = Mathf.Lerp(54f, 64f, pres); break;
                }
                default:
                {
                    int k = L.Buteur;
                    if (k >= 0 && k < 6 && voitures[k].gameObject.activeSelf)
                    {
                        var v = voitures[k].localPosition;
                        var dir = new Vector3(sgn * FX, 0, 0) - v; dir.y = 0; if (dir.sqrMagnitude < .01f) dir = Vector3.right * sgn; dir.Normalize();
                        pos = v - dir * (11.5f - t * .6f) + Vector3.up * 3.4f;
                        voulu = Vector3.Lerp(v + Vector3.up * 1.5f, bw, .55f);
                    }
                    else { pos = bw - new Vector3(sgn * 16, 0, 0) + Vector3.up * 5; voulu = bw; }
                    pos.x = Mathf.Clamp(pos.x, -FX + 2, FX - 2); pos.z = Mathf.Clamp(pos.z, -FZ + 2, FZ - 2); pos.y = Mathf.Max(pos.y, 2);
                    pos = DansLesCoins(pos);
                    fov = 50; break;
                }
            }
        }

        /* ---------- objectif : profondeur de champ et flou de mouvement (Moyen et Haut) ---------- */

        DepthOfField pdc;
        MotionBlur flou;
        bool objectifPret;
        float mise;

        /// <summary>Ajoute la profondeur de champ et le flou de mouvement au profil du stade (éteints), une seule fois.</summary>
        void PreparerObjectif()
        {
            if (objectifPret || racine == null) return;
            objectifPret = true;
            var vol = racine.GetComponentInChildren<Volume>(true);
            var prof = vol != null ? vol.sharedProfile : null;
            if (prof == null) return;
            if (!prof.TryGet(out pdc)) pdc = prof.Add<DepthOfField>(true);
            pdc.mode.Override(DepthOfFieldMode.Off); pdc.active = false;
            if (!prof.TryGet(out flou)) flou = prof.Add<MotionBlur>(true);
            flou.mode.Override(MotionBlurMode.CameraOnly); flou.intensity.Override(0); flou.clamp.Override(.04f); flou.active = false;
        }

        /// <summary>
        /// Réglage de l'objectif à chaque image. <paramref name="plan"/> : 1 diffusion, 2 voiture, 3 ralenti, 4 entrée.
        /// Profondeur de champ seulement au ralenti et à l'entrée (plans rapprochés), mise au point sur le sujet à
        /// <paramref name="dist"/> m : bokeh en Haut, gaussien (arrière-plan seul, peu coûteux) en Moyen, rien en Bas.
        /// Flou de mouvement de la caméra, léger, en Moyen et Haut ; coupé à l'image d'une coupe (sinon tout file d'un coup).
        /// </summary>
        void MajObjectif(float dt, int plan, float dist)
        {
            PreparerObjectif();
            int q = Qualite.Niveau;
            bool coupe = Time.frameCount - coupeImage < 3;
            if (pdc != null)
            {
                bool on = plan >= 3 && q != Qualite.Bas;
                if (on)
                {
                    mise = coupe || mise <= 0 ? dist : Mathf.Lerp(mise, dist, 1 - Mathf.Exp(-dt * 6));
                    if (q == Qualite.Haut)
                    {
                        pdc.mode.Override(DepthOfFieldMode.Bokeh);
                        pdc.focusDistance.Override(Mathf.Max(1, mise)); pdc.focalLength.Override(85); pdc.aperture.Override(2.8f);
                    }
                    else
                    {
                        pdc.mode.Override(DepthOfFieldMode.Gaussian);
                        pdc.gaussianStart.Override(mise + 6); pdc.gaussianEnd.Override(mise + 40); pdc.gaussianMaxRadius.Override(1f);
                    }
                }
                else pdc.mode.Override(DepthOfFieldMode.Off);
                pdc.active = on;
            }
            if (flou != null)
            {
                float f = q == Qualite.Bas || AnimReduites || coupe ? 0 : plan == 2 ? .35f : plan == 1 ? .15f : .2f;
                flou.quality.Override(q == Qualite.Haut ? MotionBlurQuality.Medium : MotionBlurQuality.Low);
                flou.intensity.Override(f); flou.active = f > 0;
            }
        }

        /// <summary>Préchauffage : profondeur de champ et flou allumés le temps de rendre les plans (compilation des shaders), puis éteints.</summary>
        void PrechaufferObjectif(bool on)
        {
            PreparerObjectif();
            if (pdc == null || flou == null) return;
            bool fx = on && Qualite.Niveau != Qualite.Bas;
            pdc.mode.Override(fx ? (Qualite.Niveau == Qualite.Haut ? DepthOfFieldMode.Bokeh : DepthOfFieldMode.Gaussian) : DepthOfFieldMode.Off);
            pdc.focusDistance.Override(20); pdc.active = fx;
            flou.intensity.Override(fx ? .2f : 0); flou.active = fx;
        }
    }
}
