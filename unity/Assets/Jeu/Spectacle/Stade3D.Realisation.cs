using UnityEngine;
using UnityEngine.Rendering;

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
            PlanEntree = phase; entreeLan = lan; planDebut = Time.unscaledTime; couper = true; prochainJet = 0;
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
            var plans = new[] { (new Vector3(0, 46, -110), 46f), (new Vector3(-12, 3.4f, 6), 46f), (new Vector3(0, 44, -FZ - 64), 36f) };
            void Rendre()
            {
                foreach (var (pos, fov) in plans)
                {
                    cam.transform.localPosition = pos; cam.fieldOfView = fov;
                    cam.transform.LookAt(transform.TransformPoint(Vector3.up * 2));
                    cam.Render();
                }
            }
            Rendre();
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
            Vector3 pos, voulu; float fov; bool entree = PlanEntree >= 0;
            if (entree) CamEntree(AnimReduites ? 0 : now - planDebut, out pos, out voulu, out fov);
            else if (L.Ralenti && L.RalentiAngle >= 0)
            {
                if (L.RalentiAngle != angleVu) { angleVu = L.RalentiAngle; couper = true; ImageCoupe = Time.frameCount; }
                CamRalenti(bw, out pos, out voulu, out fov);
            }
            else { if (special) { special = false; couper = true; angleVu = -1; BloomCamBut(false); } return false; }
            special = true;
            // caméra du but (tout près des effets du but) : bloom et flash d'exposition adoucis, l'image n'est plus délavée
            bool camBut = !entree && L.RalentiAngle == 2;
            BloomCamBut(camBut);
            if (couper) { camPos = pos; cible = voulu; camVit = Vector3.zero; cam.fieldOfView = fov; couper = false; }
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
            reglage.postExposure.value = expoBase + eclair * (camBut ? .35f : 1.1f) + (entree && entreeLan && !AnimReduites ? .12f * Mathf.Sin(now * 2.2f) : 0);
            return true;
        }

        bool bloomBut;

        /// <summary>Bloom de l'arène, réduit de moitié et plus sélectif pendant la caméra du but.</summary>
        void BloomCamBut(bool but)
        {
            if (but == bloomBut) return;
            bloomBut = but;
            float force = decor?.BloomForce ?? 1.15f, seuil = decor?.BloomSeuil ?? 1.05f;
            bloom.intensity.Override(but ? force * .45f : force);
            bloom.threshold.Override(but ? seuil + .45f : seuil);
        }

        /// <summary>Plans de l'entrée : vue d'ensemble qui tourne, travelling devant chaque équipe, grue sur le face-à-face.</summary>
        void CamEntree(float t, out Vector3 pos, out Vector3 voulu, out float fov)
        {
            switch (PlanEntree)
            {
                case 1:
                    pos = new Vector3(-12 + t * .8f, 3.4f + t * .12f, 6 - t * .4f); voulu = new Vector3(-36, 1.6f, -6); fov = 46; break;
                case 2:
                    pos = new Vector3(12 - t * .8f, 3.4f + t * .12f, -6 + t * .4f); voulu = new Vector3(36, 1.6f, 6); fov = 46; break;
                case 3:
                    pos = new Vector3(0, 14 + t * .9f, -54 + t * .7f); voulu = new Vector3(0, 2, 0); fov = 55; break;
                default:
                    float a = -1.9f + t * .16f;
                    pos = new Vector3(Mathf.Cos(a) * 110, 46 - t * 1.2f, Mathf.Sin(a) * 92); voulu = new Vector3(0, 2, 0); fov = 46; break;
            }
        }

        /// <summary>Les trois angles du ralenti : derrière le buteur (vers le but), au ras du mur latéral, depuis le fond du but.</summary>
        void CamRalenti(Vector3 bw, out Vector3 pos, out Vector3 voulu, out float fov)
        {
            float sgn = L.ButCote == 0 ? 1 : L.ButCote == 1 ? -1 : (bw.x >= 0 ? 1 : -1);
            switch (L.RalentiAngle)
            {
                case 1:
                    pos = new Vector3(Mathf.Clamp(bw.x - sgn * 9, -FX + 3, FX - 3), 4.5f, -FZ + 3.5f); voulu = bw; fov = 40; break;
                case 2:
                    pos = new Vector3(sgn * (FX + GD - 1.6f), GH * .5f, Mathf.Clamp(bw.z * .25f, -GW + 1.5f, GW - 1.5f));
                    voulu = Vector3.Lerp(bw, new Vector3(0, 2, 0), .1f); fov = 70; break;
                default:
                {
                    int k = L.Buteur;
                    if (k >= 0 && k < 6 && voitures[k].gameObject.activeSelf)
                    {
                        var v = voitures[k].localPosition;
                        var dir = new Vector3(sgn * FX, 0, 0) - v; dir.y = 0; if (dir.sqrMagnitude < .01f) dir = Vector3.right * sgn; dir.Normalize();
                        pos = v - dir * 12 + Vector3.up * 4.2f;
                        voulu = Vector3.Lerp(v + Vector3.up * 1.5f, bw, .55f);
                    }
                    else { pos = bw - new Vector3(sgn * 16, 0, 0) + Vector3.up * 5; voulu = bw; }
                    pos.x = Mathf.Clamp(pos.x, -FX + 2, FX - 2); pos.z = Mathf.Clamp(pos.z, -FZ + 2, FZ - 2); pos.y = Mathf.Max(pos.y, 2);
                    fov = 56; break;
                }
            }
        }
    }
}
