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

        ParticleSystem boostPs, confettis, contacts;
        Transform boule, onde, ondeBut;
        Material bouleM, ondeM;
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
            tr.sharedMaterial = Lum(Additif, Color.white); tr.time = .5f; tr.minVertexDistance = .35f; tr.numCapVertices = 2;
            tr.widthCurve = new AnimationCurve(new Keyframe(0, 1.25f), new Keyframe(.25f, .9f), new Keyframe(1, 0));
            var gr = new Gradient();
            gr.SetKeys(new[] { new GradientColorKey(Color.Lerp(c, Color.white, .7f), 0), new GradientColorKey(c, .3f), new GradientColorKey(c * .6f, 1) },
                new[] { new GradientAlphaKey(.75f, 0), new GradientAlphaKey(.4f, .35f), new GradientAlphaKey(0, 1) });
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
            boostPs = Systeme(R, "Braises", Additif, 700, false);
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
                emis.startSize = .12f + .14f * (float)rnd.NextDouble();
                emis.startLifetime = .25f + .3f * (float)rnd.NextDouble();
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
            if (t > 1.6f) { butT = -1; boule.gameObject.SetActive(false); onde.gameObject.SetActive(false); ondeBut.gameObject.SetActive(false); eclairBut.enabled = false; return; }
            float b = Mathf.Clamp01(t / .55f);
            boule.localScale = Vector3.one * Mathf.Lerp(2, 17, 1 - (1 - b) * (1 - b));
            bouleM.SetColor(ID_COULEUR, Color.Lerp(Color.white, butCouleur, b) * (1 - b) * 1.6f * doux);
            float o = Mathf.Clamp01(t / 1.4f);
            float r = Mathf.Lerp(3, 48, 1 - (1 - o) * (1 - o));
            onde.localScale = new Vector3(r, 1, r); ondeBut.localScale = new Vector3(r * .3f, 1, r * .3f);
            ondeM.SetColor(ID_COULEUR, butCouleur * (1 - o) * 1.8f * doux);
            if (eclairBut.enabled) eclairBut.intensity = 14 * Mathf.Exp(-t * 5) * doux;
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
