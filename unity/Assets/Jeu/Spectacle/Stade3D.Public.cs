using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Kickdrive.Spectacle
{
    /// <summary>
    /// P25 (#431) : le public animé des arènes. Chaque spectateur est une silhouette (billboard vertical) d'un seul système de
    /// particules par arène : un appel de dessin pour tout le public, géométrie faite sur les fils de travail d'Unity, couleur de
    /// maillot par spectateur (impossible avec l'instanciation des matériaux URP du jeu, dont les variantes d'instanciation sont
    /// retirées du build). Pose (assis, debout, un bras levé, deux bras levés) et allure (2 coiffures) choisies dans une planche
    /// de 8 images par l'âge de la particule ; le système tourne à vitesse quasi nulle et l'animation est écrite à chaque image
    /// dans des tableaux créés une fois (aucune allocation par image).
    /// Le public rebondit et lève les bras, se lève quand le ballon approche d'un but (surtout les supporters de l'équipe qui
    /// attaque), exulte au but (les supporters de l'équipe qui marque sautent bras levés, les neutres applaudissent, les autres
    /// se rassoient), lance une vague lumineuse aux couleurs de l'équipe qui marque à partir de son but, et une vague « ola » quand
    /// le match est calme. En qualité Moyen et Haut, des points lumineux (bracelets, téléphones) suivent les vagues et la fête.
    /// Densité : 1 400 spectateurs animés en Bas (sans lumières), 4 500 en Moyen, 9 000 en Haut ; en Bas et en Moyen, une moitié
    /// du public est animée à chaque image (l'autre à la suivante) : le travail est le même à chaque image, sans pic une image
    /// sur deux. Les places vides gardent la foule peinte dans la texture des gradins (foule lointaine).
    /// Lisibilité (4e vérification : « bruit de points ») : silhouettes à taille humaine un peu exagérée (1 × 2 m), contour sombre
    /// qui les détache des gradins, gestes amples (rebond, bras qui battent), et spectateurs dessinés du fond vers la caméra de
    /// diffusion (ordre fixé une fois, sans tri par image) pour que les bords adoucis ne se mélangent pas dans le désordre.
    /// 5e vérification (« encore du bruit de points ») : supporters groupés en blocs par camp, maillots surtout aux couleurs des
    /// clubs et neutres sombres (presque plus de blanc pur ni de teintes vives au hasard), visages moins clairs.
    /// </summary>
    public sealed partial class Stade3D
    {
        const int PLANCHE = 8;
        /// <summary>Taille d'une silhouette (m) : largeur, hauteur de l'image (la personne debout en occupe ~85 %).</summary>
        const float FOULE_L = 1f, FOULE_H = 2f;
        /// <summary>Caméra de diffusion de référence (Stade3D.LateUpdate) : ordre de dessin du public, du plus loin au plus proche.</summary>
        static readonly Vector3 CAM_REF = new Vector3(0, 44, -105);
        static Texture2D plancheFoule;

        sealed class Foule
        {
            readonly Vector3[] siege; readonly float[] angle;
            readonly ParticleSystem ps, psL;
            readonly Color teinte;
            readonly float lumiere;
            readonly bool avecLueurs;
            ParticleSystem.Particle[] parts, partsL, partsLImpairs;
            int[] idx; byte[] camp, allure; float[] phase, hasard; Color32[] couleur;
            int n, niveau = -1, image, nlPairs, nlImpairs;
            float remplissage = .85f, ferveur = .5f, exc;
            Color clubA = Color.gray, clubB = Color.gray;
            // fête du but, vague lumineuse (à partir du but) et « ola » (match calme)
            float butT = -99, vagueT = -99, vague0, calme;
            int butCote = -1, vagueSens = 1;
            bool vagueBut;

            public Foule(Stade3D st, Transform p, string nom, List<Siege> sieges, float lumiere, Color teinte, bool lueurs)
            {
                // du plus loin au plus proche de la caméra de diffusion : sans tri à l'image, les silhouettes se recouvrent dans le bon ordre
                var tri = new List<Siege>(sieges);
                tri.Sort((x, y) => (y.Pos - CAM_REF).sqrMagnitude.CompareTo((x.Pos - CAM_REF).sqrMagnitude));
                siege = new Vector3[tri.Count]; angle = new float[tri.Count];
                for (int i = 0; i < tri.Count; i++) { siege[i] = tri[i].Pos; angle[i] = tri[i].Angle; }
                this.lumiere = lumiere; this.teinte = teinte; avecLueurs = lueurs;
                if (plancheFoule == null) plancheFoule = Planche();
                var m = st.Lum(st.Transparent, new Color(teinte.r * lumiere, teinte.g * lumiere, teinte.b * lumiere, 1));
                m.SetTexture("_BaseMap", plancheFoule);
                ps = Systeme(st, p, nom, m, ParticleSystemRenderMode.VerticalBillboard, true);
                var ml = st.Lum(st.Additif, new Color(2.4f, 2.4f, 2.4f, 1)); ml.SetTexture("_BaseMap", TextureNuage());
                psL = Systeme(st, p, nom + " (lumières)", ml, ParticleSystemRenderMode.Billboard, false);
            }

            static ParticleSystem Systeme(Stade3D st, Transform p, string nom, Material m, ParticleSystemRenderMode mode, bool planche)
            {
                var go = st.Groupe(nom, p);
                var ps = go.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = ps.main; main.loop = false; main.playOnAwake = false; main.duration = 1; main.maxParticles = 9000;
                main.simulationSpace = ParticleSystemSimulationSpace.Local; main.startSize3D = true; main.startSpeed = 0; main.gravityModifier = 0;
                // presque à l'arrêt : les particules ne vieillissent pas (l'âge choisit la pose), les bornes restent calculées
                main.simulationSpeed = .0001f; main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
                var em = ps.emission; em.enabled = false;
                var sh = ps.shape; sh.enabled = false;
                if (planche)
                {
                    var ts = ps.textureSheetAnimation; ts.enabled = true; ts.mode = ParticleSystemAnimationMode.Grid;
                    ts.numTilesX = PLANCHE; ts.numTilesY = 1; ts.animation = ParticleSystemAnimationType.WholeSheet; ts.cycleCount = 1;
                    ts.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0, 1, 1));
                }
                var r = go.GetComponent<ParticleSystemRenderer>();
                r.renderMode = mode; r.sharedMaterial = m; r.sortMode = ParticleSystemSortMode.None;
                r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.minParticleSize = 0; r.maxParticleSize = 2;
                return ps;
            }

            /// <summary>Choisit les places occupées (selon le remplissage et la qualité), le camp, le maillot et l'allure de chacun.</summary>
            public void Preparer(float rempl, float ferv, Color a, Color b)
            {
                using var _m = Mesure.Section("public.preparer");
                remplissage = rempl; ferveur = ferv; clubA = a; clubB = b;
                int nq = Spectacle.Qualite.Niveau;
                int cap = nq == Spectacle.Qualite.Bas ? 1400 : nq == Spectacle.Qualite.Moyen ? 4500 : 9000;
                niveau = nq;
                if (parts == null || parts.Length < Mathf.Min(cap, siege.Length))
                {
                    int t = Mathf.Min(9000, siege.Length);
                    parts = new ParticleSystem.Particle[t]; partsL = new ParticleSystem.Particle[t / 2 + 1]; partsLImpairs = new ParticleSystem.Particle[t / 2 + 1];
                    idx = new int[t]; camp = new byte[t]; allure = new byte[t]; phase = new float[t]; hasard = new float[t]; couleur = new Color32[t];
                }
                float prob = Mathf.Min(cap, siege.Length * remplissage) / Mathf.Max(1, siege.Length);
                var h = new Hasard01(911);
                n = 0;
                for (int s = 0; s < siege.Length && n < cap && n < parts.Length; s++)
                {
                    if (h.Val() >= prob) continue;
                    float x = siege[s].x / 70f;
                    // 5e vérification (« bruit de points ») : les camps forment des blocs de supporters (bruit lent sur ~20 m, comme
                    // des tribunes de virage), au lieu d'un tirage par place qui mélangeait toutes les couleurs place à place
                    var sp = siege[s];
                    float bloc = Mathf.Clamp01((Mathf.PerlinNoise(sp.x * .05f + 3.1f, (sp.z + sp.y * .6f) * .05f + 7.7f) - .5f) * 2.4f + .5f);
                    float pb = Mathf.Clamp01(.42f - x * .3f), po = Mathf.Clamp01(.42f + x * .3f), r = Mathf.Lerp(h.Val(), bloc, .7f);
                    byte c = r < pb ? (byte)0 : r < pb + po ? (byte)1 : (byte)2;
                    var col = c == 0 ? Maillot(h, clubA, EQ[0]) : c == 1 ? Maillot(h, clubB, EQ[1]) : Maillot(h, Color.Lerp(clubA, clubB, h.Val()) * .6f, new Color(.5f, .5f, .55f));
                    // perspective aérienne (lot A) : plus loin de la caméra de diffusion, maillots moins saturés et un peu plus sombres ;
                    // les silhouettes lointaines, petites à l'écran, scintillaient de couleurs vives place à place
                    float loin = Mathf.Clamp01(((sp - CAM_REF).magnitude - 85) / 150f);
                    float gris = col.r * .3f + col.g * .59f + col.b * .11f;
                    col = Color.Lerp(col, new Color(gris, gris, gris * 1.08f), loin * .55f) * (1 - loin * .28f);
                    idx[n] = s; camp[n] = c; allure[n] = (byte)(h.Val() < .5f ? 0 : 1); phase[n] = h.Val() * 6.283f; hasard[n] = h.Val();
                    couleur[n] = col;
                    var p = parts[n];
                    p.startLifetime = 1; p.remainingLifetime = .9f; p.startSize3D = new Vector3(FOULE_L, FOULE_H, 1); p.velocity = Vector3.zero; p.rotation = 0;
                    p.position = siege[s] + Vector3.up * (FOULE_H / 2); p.startColor = col;
                    parts[n] = p;
                    n++;
                }
                for (int i = 0; i < partsL.Length; i++) { var q = partsL[i]; q.startLifetime = 1; q.remainingLifetime = .9f; q.startSize3D = new Vector3(.6f, .6f, .6f); q.velocity = Vector3.zero; partsL[i] = q; partsLImpairs[i] = q; }
                nlPairs = nlImpairs = 0;
                butT = vagueT = -99; calme = 0; exc = .2f;
                if (!ps.isPlaying) ps.Play();
                if (!psL.isPlaying) psL.Play();
                ps.SetParticles(parts, n); psL.SetParticles(partsL, 0);
            }

            public void Densite(int q) { if (q != niveau && parts != null) Preparer(remplissage, ferveur, clubA, clubB); psL.gameObject.SetActive(avecLueurs && q != Spectacle.Qualite.Bas); }

            public void But(int cote, float now) { butT = now; butCote = cote; vagueBut = true; vagueT = now; vague0 = cote == 0 ? 0 : Mathf.PI; calme = 0; }

            static float Ecart(float a, float b) => Mathf.Abs(Mathf.Repeat(a - b + Mathf.PI, Mathf.PI * 2) - Mathf.PI);

            public void Animer(float now, float dt, float pres, int attaque, float moment, bool reduit)
            {
                if (parts == null) return;
                bool bas = niveau == Spectacle.Qualite.Bas;
                // Bas et Moyen : une moitié du public par image (pairs, puis impairs), Haut : tout le public à chaque image
                int pas = niveau == Spectacle.Qualite.Haut ? 1 : 2, debut = pas == 1 ? 0 : (image++ & 1);
                if (!ps.isPlaying) ps.Play();
                if (avecLueurs && !bas && !psL.isPlaying) psL.Play();
                float cible = .12f + ferveur * .22f + pres * .45f + moment * .6f;
                exc = Mathf.Lerp(exc, cible, 1 - Mathf.Exp(-dt * 3));
                float tb = now - butT; bool fete = tb >= 0 && tb < 7.5f; float dec = Mathf.Clamp01((7.5f - tb) / 2.5f);
                // « ola » quand le match est calme depuis un moment (jamais avec les animations réduites)
                calme = exc < .32f ? calme + dt : 0;
                if (!reduit && calme > 22 && ferveur > .3f && now - vagueT > 40) { vagueBut = false; vagueT = now; vague0 = Mathf.Repeat(now * 1.7f, Mathf.PI * 2); vagueSens = ((int)now & 1) == 0 ? 1 : -1; calme = 0; }
                float tv = now - vagueT;
                bool vague = !reduit && (vagueBut ? tv < 2.2f : tv * 1.3f < Mathf.PI * 2 + .5f);
                float front = vagueBut ? tv * 1.6f : vague0 + vagueSens * tv * 1.3f;
                Color32 cv = vagueBut && butCote >= 0 ? (Color32)Color.Lerp(EQ[butCote], Color.white, .35f) : new Color32(255, 250, 235, 255);
                bool lueurs = avecLueurs && !bas;
                // lueurs : en mode moitié, celles des impairs dans leur propre tableau, recopiées après celles des pairs (aucune ne clignote)
                var dest = pas == 2 && debut == 1 ? partsLImpairs : partsL;
                int nl = 0, maxL = partsL.Length;
                for (int i = debut; i < n; i += pas)
                {
                    int s = idx[i]; var sp = siege[s]; float ph = phase[i], hz = hasard[i]; byte c = camp[i];
                    float debout = exc * .85f + (c == attaque ? pres * .35f : 0);
                    int f = hz < debout ? 1 : 0;
                    // debout : rebond visible de la caméra de diffusion, et les plus excités battent des bras (un bras levé une demi-seconde)
                    float lift = reduit || f == 0 ? 0 : (Mathf.Sin(now * 3.1f + ph) * .5f + .5f) * (.06f + exc * .14f);
                    // lot A (scintillement) : gestes plus rares et plus lents, sinon des milliers de silhouettes changeaient d'image sans arrêt
                    if (f == 1 && !reduit && hz < exc * .5f && Mathf.Sin(now * 1.8f + ph * 3) > .6f) f = 2;
                    var col = couleur[i];
                    bool lumiere = false;
                    if (fete)
                    {
                        if (c == butCote)
                        {
                            float sa = Mathf.Sin(now * (4.6f + hz * 1.5f) + ph);
                            f = sa > 0 ? 3 : 2; lift = reduit ? 0 : Mathf.Abs(sa) * .5f * dec;
                            lumiere = hz < .55f;
                        }
                        else if (c == 2) f = hz > .45f && Mathf.Sin(now * 5 + ph * 5) > 0 ? 2 : 1;
                        else f = 0;
                    }
                    else if (moment > .3f && hz < moment) f = 2;
                    if (vague)
                    {
                        float k = vagueBut ? 1 - Mathf.Abs(Ecart(angle[s], vague0) - front) / .55f : 1 - Ecart(angle[s], front) / .45f;
                        if (k > 0)
                        {
                            lift += k * .55f; f = k > .4f ? 3 : Mathf.Max(f, 1);
                            col = Color32.Lerp(col, cv, k * .75f);
                            lumiere |= k > .25f;
                        }
                    }
                    else if (!fete && lueurs && Mathf.Sin(now * .9f + ph * 31) > .992f) lumiere = true;   // un téléphone qui s'allume
                    float fr = f + allure[i] * 4;
                    var p = parts[i];
                    p.position = new Vector3(sp.x, sp.y + FOULE_H / 2 + lift, sp.z);
                    p.startColor = col;
                    p.remainingLifetime = 1 - (fr + .5f) / PLANCHE;
                    parts[i] = p;
                    if (lumiere && lueurs && nl < maxL)
                    {
                        var q = dest[nl];
                        q.position = new Vector3(sp.x, sp.y + FOULE_H * .93f + lift, sp.z);
                        q.startColor = vague || !fete ? cv : (Color32)EQ[butCote];
                        dest[nl++] = q;
                    }
                }
                ps.SetParticles(parts, n);
                if (!lueurs) return;
                if (pas == 2)
                {
                    if (debut == 0) nlPairs = nl; else nlImpairs = nl;
                    int k = Mathf.Min(nlImpairs, maxL - nlPairs);
                    if (k > 0) System.Array.Copy(partsLImpairs, 0, partsL, nlPairs, k);
                    nl = nlPairs + Mathf.Max(0, k);
                }
                psL.SetParticles(partsL, nl);
            }

            /// <summary>
            /// Planche des silhouettes (512 × 128, 8 images de 64 × 128) : assis, debout, un bras levé, deux bras levés, pour deux
            /// allures. Maillot blanc (teinté par la couleur de la particule), tête et cheveux plus sombres, contour sombre de 2,5 px
            /// (la silhouette se détache des gradins, même réduite par les mipmaps), bras et tête épais pour rester lisibles de loin.
            /// </summary>
            static Texture2D Planche()
            {
                const int W = 64 * PLANCHE, H = 128;
                const float CONTOUR = 2.5f;
                // lot A (scintillement) : mipmaps un peu plus tôt (biais +0,6) ; une silhouette de 6 à 10 pixels à l'écran est lue dans
                // une image déjà filtrée, au lieu de sauter d'un texel net à l'autre quand la caméra bouge
                var t = new Texture2D(W, H, TextureFormat.RGBA32, true) { name = "Public", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, mipMapBias = .6f };
                var px = new Color32[W * H];
                float Capsule(float x, float y, Vector2 a, Vector2 b, float r)
                {
                    var p = new Vector2(x, y); var ab = b - a; float k = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
                    return Mathf.Clamp01(r - Vector2.Distance(p, a + ab * k) + .5f);
                }
                for (int img = 0; img < PLANCHE; img++)
                {
                    int pose = img % 4, al = img / 4; bool assis = pose == 0;
                    float hy = assis ? 80 : 102, ty0 = assis ? 30 : 52, ty1 = assis ? 52 : 76;   // tête détachée des épaules (le contour fait le cou)
                    Vector2 epG = new Vector2(19, ty1 - 2), epD = new Vector2(45, ty1 - 2);
                    // les parties du corps, grossies de e pixels (e = CONTOUR : le contour)
                    float Corps(float fx, float fy, float e) => Capsule(fx, fy, new Vector2(32, ty0), new Vector2(32, ty1), 14 + e);
                    float Jambes(float fx, float fy, float e) => assis ? 0 : Mathf.Max(Capsule(fx, fy, new Vector2(26, 6), new Vector2(27, 54), 6.5f + e), Capsule(fx, fy, new Vector2(38, 6), new Vector2(37, 54), 6.5f + e));
                    float Bras(float fx, float fy, float e) => Mathf.Max(
                        pose == 3 ? Capsule(fx, fy, epG, new Vector2(10, hy + 16), 5.5f + e) : Capsule(fx, fy, epG, new Vector2(15, ty0 + 2), 5.5f + e),
                        pose >= 2 ? Capsule(fx, fy, epD, new Vector2(54, hy + 16), 5.5f + e) : Capsule(fx, fy, epD, new Vector2(49, ty0 + 2), 5.5f + e));
                    float Tete(float fx, float fy, float e) => Capsule(fx, fy, new Vector2(32, hy), new Vector2(32, hy), 10.5f + e);
                    for (int y = 0; y < H; y++)
                        for (int x = 0; x < 64; x++)
                        {
                            float fx = x + .5f, fy = y + .5f;
                            float corps = Corps(fx, fy, 0), jambes = Jambes(fx, fy, 0), bras = Bras(fx, fy, 0), tete = Tete(fx, fy, 0);
                            float cheveux = al == 0 ? Capsule(fx, fy, new Vector2(32, hy + 4), new Vector2(32, hy + 4), 10) * (fy > hy + 1 ? 1 : 0)
                                : Capsule(fx, fy, new Vector2(32, hy + 2), new Vector2(32, hy - 11), 11.5f) * (Mathf.Abs(fx - 32) > 6 || fy > hy + 3 ? 1 : 0);
                            float a = Mathf.Max(Mathf.Max(corps, jambes), Mathf.Max(Mathf.Max(bras, tete), cheveux));
                            float bord = Mathf.Max(Mathf.Max(Corps(fx, fy, CONTOUR), Jambes(fx, fy, CONTOUR)), Mathf.Max(Bras(fx, fy, CONTOUR), Tete(fx, fy, CONTOUR + .5f)));
                            if (bord <= 0) continue;
                            Color c = new Color(1, 1, 1);
                            if (jambes > corps) c = new Color(.3f, .3f, .34f);
                            // visage moins clair que le maillot : de loin, des têtes très claires faisaient un semis de points
                            if (tete > 0) c = Color.Lerp(c, new Color(.74f, .62f, .52f), tete);
                            if (cheveux > 0) c = Color.Lerp(c, al == 0 ? new Color(.2f, .15f, .12f) : new Color(.28f, .2f, .14f), cheveux);
                            // ombre douce en bas du maillot, lumière en haut : un peu de volume
                            c *= Mathf.Lerp(.78f, 1.05f, Mathf.Clamp01((fy - ty0) / (ty1 - ty0 + 1)));
                            // contour sombre (presque noir : la teinte du maillot ne l'éclaircit pas)
                            c = Color.Lerp(new Color(.09f, .09f, .11f), c, a);
                            c.a = Mathf.Max(a, bord);
                            px[y * W + img * 64 + x] = c;
                        }
                }
                t.SetPixels32(px); t.Apply(true);
                return t;
            }
        }

        /// <summary>
        /// Lot de géométrie : boîtes, quads et triangles fusionnés en un seul maillage (un seul appel de dessin par matériau),
        /// faces à normales plates et ordre des sommets corrigé d'après la normale voulue.
        /// </summary>
        sealed class Lot
        {
            readonly List<Vector3> v = new List<Vector3>(), nr = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly List<Color> co = new List<Color>();
            readonly List<int> t = new List<int>();
            bool couleurs;

            void Sommet(Vector3 p, Vector3 n, Vector2 u, Color c) { v.Add(p); nr.Add(n); uv.Add(u); co.Add(c); }

            void Ordre(int b, Vector3 a0, Vector3 a1, Vector3 a2, Vector3 n, bool quad)
            {
                bool inv = Vector3.Dot(Vector3.Cross(a1 - a0, a2 - a0), n) < 0;
                if (!inv) { t.Add(b); t.Add(b + 1); t.Add(b + 2); if (quad) { t.Add(b); t.Add(b + 2); t.Add(b + 3); } }
                else { t.Add(b); t.Add(b + 2); t.Add(b + 1); if (quad) { t.Add(b); t.Add(b + 3); t.Add(b + 2); } }
            }

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n) => Quad(a, b, c, d, n, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud, Color? col = null)
            {
                int i = v.Count; var k = col ?? Color.white; if (col != null) couleurs = true;
                Sommet(a, n, ua, k); Sommet(b, n, ub, k); Sommet(c, n, uc, k); Sommet(d, n, ud, k);
                Ordre(i, a, b, c, n, true);
            }

            /// <summary>Quad à couleurs de sommet (dégradés de transparence des faisceaux et de la brume).</summary>
            public void QuadCouleurs(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Color ca, Color cb, Color cc, Color cd)
            {
                int i = v.Count; couleurs = true;
                Sommet(a, n, Vector2.zero, ca); Sommet(b, n, Vector2.right, cb); Sommet(c, n, Vector2.one, cc); Sommet(d, n, Vector2.up, cd);
                Ordre(i, a, b, c, n, true);
            }

            public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 n, Vector2 u)
            {
                int i = v.Count;
                Sommet(a, n, u, Color.white); Sommet(b, n, u, Color.white); Sommet(c, n, u, Color.white);
                Ordre(i, a, b, c, n, false);
            }

            /// <summary>Boîte (centre, taille, rotation) ; <paramref name="tuile"/> &gt; 0 : UV en mètres / tuile (façades).</summary>
            public void Boite(Vector3 centre, Vector3 taille, Quaternion rot, Color? col = null, float tuile = 0)
            {
                var h = taille / 2;
                Vector3 P(float x, float y, float z) => centre + rot * new Vector3(x * h.x, y * h.y, z * h.z);
                void F(Vector3 n, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float lu, float lv)
                {
                    float su = tuile > 0 ? lu / tuile : 1, sv = tuile > 0 ? lv / tuile : 1;
                    Quad(a, b, c, d, rot * n, Vector2.zero, new Vector2(su, 0), new Vector2(su, sv), new Vector2(0, sv), col);
                }
                F(Vector3.forward, P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), taille.x, taille.y);
                F(Vector3.back, P(1, -1, -1), P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), taille.x, taille.y);
                F(Vector3.right, P(1, -1, 1), P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), taille.z, taille.y);
                F(Vector3.left, P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), taille.z, taille.y);
                F(Vector3.up, P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), P(-1, 1, -1), taille.x, taille.z);
                F(Vector3.down, P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), P(-1, -1, 1), taille.x, taille.z);
            }

            public Mesh Maillage(string nom)
            {
                var m = new Mesh { name = nom, indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                m.SetVertices(v); m.SetNormals(nr); m.SetUVs(0, uv); if (couleurs) m.SetColors(co);
                m.SetTriangles(t, 0); m.RecalculateBounds();
                return m;
            }
        }
    }
}
