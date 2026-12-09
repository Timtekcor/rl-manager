using System.Collections.Generic;
using Kickdrive.Coeur.Carriere;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Kickdrive.Spectacle
{
    /// <summary>
    /// P25 (#431) : les trois arènes inventées du match 3D, autour du même terrain (dimensions, murs, buts et caméras inchangés) :
    /// - « studio » : salle de diffusion néon intimiste (Opens) — boîte noire, mur LED géant derrière le terrain, petites tribunes
    ///   derrière les buts, ponts lumineux et lyres, sol noir brillant, néons violet et magenta ; jets de CO2 au but.
    /// - « pleinair » : arène extérieure au coucher du soleil (Majors) — ciel, soleil rasant et ombres longues, tribunes basses,
    ///   mâts d'éclairage, silhouettes de ville et collines dans la brume chaude, tableau d'affichage ; canons à confettis au but.
    /// - « finale » : grand stade couvert du Mondial — deux anneaux de tribunes, ruban LED entre les anneaux, écran géant,
    ///   couronne de projecteurs sous le toit, lyres ; pyrotechnie (flammes et éclairs) au but.
    /// Chaque arène a sa lumière (soleil, contre-jour, ambiance), ses reflets (cubemap fait par le code), son fond et un réglage
    /// d'image URP léger (exposition, contraste, balance des blancs, bloom, vignette). Tout est construit une fois (au préchauffage),
    /// les deux autres arènes sont éteintes. Budgets en qualité Moyen : ~20 appels de dessin par arène, aucune ombre portée par
    /// le décor, aucune allocation par image (tableaux et textures créés à la construction).
    /// </summary>
    public sealed partial class Stade3D
    {
        /// <summary>Arène voulue par l'écran du match (Arenes.Studio, PleinAir, Finale), lue à Activer.</summary>
        public string Arene = Arenes.Studio;
        /// <summary>Arène imposée par la ligne de commande (-arene, captures) : passe avant Arene.</summary>
        public static string AreneForcee;
        /// <summary>Part des places occupées (0,35 à 1) et ferveur du public (0 à 1), lues à Activer (Arenes.Remplissage / Ferveur).</summary>
        public float Remplissage = .85f, Ferveur = .5f;
        /// <summary>Arène affichée.</summary>
        public string AreneVue => decor?.Cle;

        static readonly int ID_EMIS = Shader.PropertyToID("_EmissionColor"), ID_BASE = Shader.PropertyToID("_BaseColor"),
            ID_MAP = Shader.PropertyToID("_BaseMap"), ID_EMAP = Shader.PropertyToID("_EmissionMap");

        /// <summary>Tout ce qui change d'une arène à l'autre.</summary>
        sealed class Decor
        {
            public string Cle;
            public GameObject Racine;
            public Color Fond = Color.black;
            public Color SolCouleur; public float SolForce; public Vector3 SolAngles;
            public Color CjCouleur; public float CjForce; public Vector3 CjAngles;
            public Color AmbCiel, AmbHorizon, AmbSol;
            public float Expo, Contraste, Saturation, Temperature, Teinte, BloomForce, BloomSeuil, Vignette;
            public Color Filtre = Color.white, BloomTeinte = Color.white;
            public Cubemap Reflet; public float RefletForce = 1;
            public Material Parvis;
            public Foule Public;
            // écran du score
            public Material Ecran; public Texture2D EcranTex; public Color32[] EcranPx; public float EcranForce = 1.6f;
            public readonly List<Renderer> Ecrans = new List<Renderer>();
            // couleur d'habillage de l'arène (filets de l'écran du score ; la même que l'habillage TV, Diffusion.uss .tv-a-*)
            public Color32 Accent = new Color32(200, 205, 220, 255);
            // mur LED (studio) ou ruban LED entre les anneaux (finale)
            public Material Ruban; public Color RubanRepos; public float RubanVitesse;
            // lyres : faisceaux qui balaient, couleur de repos
            public Transform[] Lyres; public Vector2[] LyresBase; public Material LyreMat; public Color LyreRepos;
            // effet de but de l'arène (CO2, confettis, flammes) et ses éclairs
            public ParticleSystem Jets; public Vector3[] Buses; public int JetsType; public Light[] Eclairs;
            // projecteurs (lot A) : spots sans ombre qui font la hiérarchie de lumière (terrain plus clair que les tribunes, reflets
            // multiples sur les carrosseries) ; en Moyen et Haut seulement, la lumière principale baisse d'autant (SolProjos)
            public Light[] Projos; public float[] ProjosForce; public float SolProjos = .62f;
            // passe 2 : faisceau additif discret de chaque projecteur (faux volumétrique), allumé avec sa lumière, jamais en Bas
            public GameObject[] Cones;
        }

        readonly Dictionary<string, Decor> decors = new Dictionary<string, Decor>();
        Decor decor;
        Light contreJour;
        Volume volume;
        Vignette vignette;
        WhiteBalance balance;
        float expoBase = .35f;
        Lecture lecArene;
        Color clubA0 = Color.gray, clubB0 = Color.gray;

        // tableau d'affichage et effets du but
        int scoreA, scoreB, scoreVu = -1, butEquipe = -1;
        bool ralentiVu;
        float areneButT = -99, jetsFin = -1, prochaineSalve, momentT = -99, momentForce;
        bool ledTeinte;

        // réglages d'avant le stade (rendus aux menus à la sortie du match)
        bool rendu0Lu;
        AmbientMode amb0; Color ambC0, ambE0, ambS0, ambL0; DefaultReflectionMode refl0; Texture reflT0; float reflI0;

        /* ---------- construction ---------- */

        /// <summary>Construit les trois arènes (éteintes) et le bandeau lumineux commun ; appelé par Construire.</summary>
        void ConstruireArenes(Transform R)
        {
            ledMat = Mat(Color.black, .5f, 0, Color.white, TextureLed());
            ledMat.SetTexture("_EmissionMap", ledMat.GetTexture("_BaseMap"));
            contreJour = R.Find("Contre-jour")?.GetComponent<Light>();
            volume = R.GetComponentInChildren<Volume>();
            var prof = volume.sharedProfile;
            if (!prof.TryGet(out vignette)) vignette = prof.Add<Vignette>(true);
            if (!prof.TryGet(out balance)) balance = prof.Add<WhiteBalance>(true);
            decors[Arenes.Studio] = Studio(R);
            decors[Arenes.PleinAir] = PleinAir(R);
            decors[Arenes.Finale] = Finale(R);
            foreach (var d in decors.Values) { SetCouche(d.Racine); d.Racine.SetActive(false); }
            Qualite.Change += QualiteArene;
        }

        GameObject Groupe(string nom, Transform p)
        {
            var g = new GameObject(nom); g.layer = COUCHE; g.transform.SetParent(p, false); return g;
        }

        GameObject Piece(string nom, Transform p, Lot lot, Material m) => Forme(nom, p, lot.Maillage(nom), m);

        /// <summary>
        /// Tableau d'affichage : quad émissif (texture du score) dans un cadre sombre. Plusieurs écrans d'une arène partagent la même
        /// texture et le même matériau. Jamais au centre du haut de l'image de diffusion : l'habillage TV (score, élan) y est déjà.
        /// </summary>
        void TableauEcran(Decor d, Transform p, Vector3 pos, float yaw, float l, float h, Lot cadre)
        {
            bool premier = d.EcranTex == null;
            if (premier)
            {
                d.EcranTex = new Texture2D(ECRAN_L, ECRAN_H, TextureFormat.RGBA32, true) { name = "Score", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
                d.EcranPx = new Color32[ECRAN_L * ECRAN_H];
                d.Ecran = Mat(Color.black, .6f, 0, Color.white * d.EcranForce, d.EcranTex);
                d.Ecran.SetTexture("_EmissionMap", d.EcranTex);
            }
            var q = new Lot();
            var rot = Quaternion.Euler(0, yaw, 0);
            Vector3 dx = rot * Vector3.right * (l / 2), dy = Vector3.up * (h / 2), av = rot * Vector3.back;
            q.Quad(pos - dx - dy, pos + dx - dy, pos + dx + dy, pos - dx + dy, av, new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1));
            d.Ecrans.Add(Piece("Écran", p, q, d.Ecran).GetComponent<Renderer>());
            cadre.Boite(pos - av * .5f, new Vector3(l + 1.6f, h + 1.6f, .8f), rot);
            if (premier) PeindreEcran(d, 0, 0, false, -1);
        }

        /* ---------- le studio (Opens) ---------- */

        Decor Studio(Transform R)
        {
            var d = new Decor
            {
                Cle = Arenes.Studio, Fond = new Color(.012f, .008f, .025f), Accent = new Color32(0xb0, 0x5c, 0xff, 0xff), EcranForce = 1.3f,
                SolCouleur = new Color(.86f, .82f, 1f), SolForce = 1.05f, SolAngles = new Vector3(76, 18, 0),
                CjCouleur = new Color(.82f, .5f, 1f), CjForce = .45f, CjAngles = new Vector3(22, 200, 0),
                AmbCiel = new Color(.095f, .065f, .16f), AmbHorizon = new Color(.085f, .058f, .12f), AmbSol = new Color(.028f, .022f, .04f),
                Expo = .2f, Contraste = 20, Saturation = -2, Temperature = -8, Teinte = 6, BloomForce = .95f, BloomSeuil = 1.12f, Vignette = .28f,
                Filtre = new Color(1f, .97f, 1.03f), BloomTeinte = new Color(1f, .85f, 1f), RefletForce = 1.1f,
            };
            d.Racine = Groupe("Arène studio", R); var T = d.Racine.transform;
            Color violet = new Color(.54f, .24f, 1f), magenta = new Color(1f, .17f, .84f);
            d.Parvis = Mat(new Color(.03f, .03f, .045f), .66f, .2f);
            d.Reflet = Reflet(dir =>
            {
                // boîte noire, bandes de néon violettes et magenta à hauteur de tribune, mur LED devant
                float e = dir.y; var c = new Color(.01f, .008f, .02f);
                float bande = Mathf.Exp(-Mathf.Pow((e - .18f) / .05f, 2)) * 1.1f;
                c += Color.Lerp(violet, magenta, .5f + .5f * Mathf.Sin(Mathf.Atan2(dir.z, dir.x) * 4)) * bande;
                if (dir.z > .5f && e > -.05f && e < .45f) c += Color.Lerp(violet, magenta, .5f) * .28f;
                if (e > .8f) c += new Color(.6f, .55f, .8f) * (e - .8f) * 3;
                return c;
            });

            // tribunes derrière les buts et petite tribune proche (12 et 7 rangs)
            const float A = 70, B = 49, Rc = 12;
            var gradins = new Lot(); var bande = new Lot(); var sieges = new List<Siege>();
            var P = new List<Vector2>(); var N = new List<Vector2>();
            foreach (float s in new[] { -1f, 1f })
            {
                P.Clear(); N.Clear();
                AjoutLigne(P, N, new Vector2(s * A, -(B - Rc)), new Vector2(s * A, 36), new Vector2(s, 0));
                Gradin(gradins, bande, P, N, 0, 0, 2.6f, 12, .9f, .55f, true, sieges, .72f);
            }
            P.Clear(); N.Clear();
            AjoutArc(P, N, new Vector2(-(A - Rc), -(B - Rc)), Rc, 180, 270, 8);
            AjoutLigne(P, N, new Vector2(-(A - Rc), -B), new Vector2(A - Rc, -B), new Vector2(0, -1));
            AjoutArc(P, N, new Vector2(A - Rc, -(B - Rc)), Rc, 270, 360, 8);
            Gradin(gradins, bande, P, N, 0, 0, 2.6f, 7, .9f, .55f, true, sieges, .72f);
            Piece("Gradins", T, gradins, Mat(Color.white, .35f, 0, null, TextureSieges(new Color(.09f, .07f, .12f), new Color(.05f, .045f, .06f), .5f)));
            Piece("Bandeaux", T, bande, ledMat);

            // boîte noire : murs, plafond, sol de scène
            var boite = new Lot();
            boite.Boite(new Vector3(0, 27, 74), new Vector3(240, 56, 2), Quaternion.identity);
            boite.Boite(new Vector3(0, 27, -112), new Vector3(240, 56, 2), Quaternion.identity);
            boite.Boite(new Vector3(-118, 27, -19), new Vector3(2, 56, 186), Quaternion.identity);
            boite.Boite(new Vector3(118, 27, -19), new Vector3(2, 56, 186), Quaternion.identity);
            boite.Boite(new Vector3(0, 55, -19), new Vector3(240, 2, 186), Quaternion.identity);
            Piece("Salle", T, boite, Mat(new Color(.025f, .022f, .035f), .3f));

            // mur LED en arc derrière le terrain (9 panneaux), écran du score au centre
            // passe 2 (jury : « mur de vagues violettes saturé qui écrase la lecture ») : luminance plafonnée, couleurs moins
            // saturées, motif trois fois plus lent ; le mur reste un fond, le terrain reste la zone la plus claire de l'image
            d.Ruban = Mat(Color.black, .55f, 0, Color.white * .42f, TextureMurLed(violet, magenta));
            d.Ruban.SetTexture("_EmissionMap", d.Ruban.GetTexture("_BaseMap"));
            d.RubanRepos = Color.white * .42f; d.RubanVitesse = .012f;
            var mur = new Lot(); var cadre = new Lot();
            const int PAN = 9; float rayon = 140, cz = 58 - rayon, ang = 60;
            for (int i = 0; i < PAN; i++)
            {
                float a0 = (-ang / 2 + ang * i / PAN) * Mathf.Deg2Rad, a1 = (-ang / 2 + ang * (i + 1) / PAN) * Mathf.Deg2Rad;
                var p0 = new Vector3(Mathf.Sin(a0) * rayon, 0, cz + Mathf.Cos(a0) * rayon); var p1 = new Vector3(Mathf.Sin(a1) * rayon, 0, cz + Mathf.Cos(a1) * rayon);
                float u0 = i / (float)PAN * 6, u1 = (i + 1) / (float)PAN * 6;
                mur.Quad(p0 + Vector3.up * 3, p1 + Vector3.up * 3, p1 + Vector3.up * 38, p0 + Vector3.up * 38, -(p0 + p1 - 2 * new Vector3(0, 0, cz)).normalized,
                    new Vector2(u0, 0), new Vector2(u1, 0), new Vector2(u1, 1), new Vector2(u0, 1));
                cadre.Boite((p0 + p1) / 2 + Vector3.up * 1.5f, new Vector3(Vector3.Distance(p0, p1) + .2f, 3, 2), Quaternion.LookRotation(p1 - p0) * Quaternion.Euler(0, 90, 0));
            }
            Piece("Mur LED", T, mur, d.Ruban);
            // deux écrans du score sur le mur LED, de part et d'autre du centre (le centre du haut de l'image est au score du bandeau TV)
            foreach (float sg in new[] { -1f, 1f })
            {
                // 21° (au lieu de 18,3°) : hors de la zone du score TV dans la caméra de diffusion centrée (5e vérification)
                float ae = sg * 21f * Mathf.Deg2Rad;
                TableauEcran(d, T, new Vector3(Mathf.Sin(ae) * (rayon - 1.8f), 20.5f, cz + Mathf.Cos(ae) * (rayon - 1.8f)), sg * 21f, 28, 14, cadre);
            }

            // ponts lumineux au-dessus du terrain, lyres accrochées dessous
            var pont = new Lot();
            foreach (float z in new[] { -46f, 0f, 46f }) pont.Boite(new Vector3(0, 44, z), new Vector3(150, 1.2f, 1.2f), Quaternion.identity);
            foreach (float x in new[] { -74f, 74f }) pont.Boite(new Vector3(x, 44, 0), new Vector3(1.2f, 1.2f, 94), Quaternion.identity);
            foreach (float x in new[] { -74f, 74f }) foreach (float z in new[] { -46f, 46f }) pont.Boite(new Vector3(x, 22, z), new Vector3(1, 44, 1), Quaternion.identity);
            Piece("Ponts", T, pont, Mat(new Color(.12f, .12f, .14f), .6f, .8f));
            Piece("Ponts", T, cadre, Mat(new Color(.02f, .02f, .025f), .4f));

            // néons : liserés verticaux sur les murs, ligne au pied et au sommet du mur LED
            var neon = new Lot();
            for (int i = 0; i < 14; i++)
            {
                float x = -110 + i * 220 / 13f;
                neon.Boite(new Vector3(x, 24, 72.6f), new Vector3(.35f, 44, .35f), Quaternion.identity, i % 2 == 0 ? violet : magenta);
            }
            for (int i = 0; i < 8; i++)
            {
                float z = -95 + i * 22;
                neon.Boite(new Vector3(-116.6f, 24, z), new Vector3(.35f, 44, .35f), Quaternion.identity, i % 2 == 0 ? magenta : violet);
                neon.Boite(new Vector3(116.6f, 24, z), new Vector3(.35f, 44, .35f), Quaternion.identity, i % 2 == 0 ? violet : magenta);
            }
            Piece("Néons", T, neon, Lum(Additif, new Color(1, 1, 1, .6f)));

            // lyres du pont opposé à la caméra et des ponts latéraux, tournées vers le mur LED et les tribunes (jamais en travers du jeu)
            d.LyreRepos = new Color(.7f, .35f, 1f, .045f);
            Lyres(d, T, new[] { new Vector3(-50, 43, 46), new Vector3(-17, 43, 46), new Vector3(17, 43, 46), new Vector3(50, 43, 46),
                new Vector3(-74, 43, 10), new Vector3(74, 43, 10) }, 58, 4f);

            // projecteurs accrochés aux ponts : quatre côté mur LED (contre-jour), deux de chaque côté et deux derrière la caméra
            Projecteurs(d, T, new[] { new Vector3(-60, 43, 46), new Vector3(-20, 43, 46), new Vector3(40, 43, -46), new Vector3(-74, 43, 0),
                new Vector3(60, 43, 46), new Vector3(20, 43, 46), new Vector3(-40, 43, -46), new Vector3(74, 43, 0) }, new Color(.93f, .88f, 1f), .17f);

            // CO2 : jets blancs au pied des tribunes et du mur LED
            d.JetsType = 0;
            d.Buses = new[] { new Vector3(-70, 2.4f, -20), new Vector3(-70, 2.4f, 20), new Vector3(70, 2.4f, -20), new Vector3(70, 2.4f, 20),
                new Vector3(-40, 3, 55), new Vector3(0, 3, 56), new Vector3(40, 3, 55) };
            d.Jets = Jets(T, "CO2", Lum(Transparent, new Color(.92f, .9f, 1f, .55f)), 400, true);

            d.Public = new Foule(this, T, "Public", sieges, .54f, new Color(1f, .9f, 1.05f), true);
            return d;
        }

        /* ---------- l'arène en plein air (Majors) ---------- */

        Decor PleinAir(Transform R)
        {
            var sol = new Vector3(28, 115, 0);
            var soleilDir = -(Quaternion.Euler(sol) * Vector3.forward);
            var d = new Decor
            {
                Cle = Arenes.PleinAir, Fond = new Color(.9f, .5f, .35f), Accent = new Color32(0xff, 0x6f, 0x91, 0xff),
                SolCouleur = new Color(1f, .66f, .4f), SolForce = 2.05f, SolAngles = sol,
                CjCouleur = new Color(.45f, .5f, .9f), CjForce = .38f, CjAngles = new Vector3(48, -70, 0),
                AmbCiel = new Color(.3f, .27f, .43f), AmbHorizon = new Color(.5f, .35f, .3f), AmbSol = new Color(.12f, .09f, .075f),
                Expo = .12f, Contraste = 15, Saturation = 6, Temperature = 16, Teinte = 4, BloomForce = .8f, BloomSeuil = 1.12f, Vignette = .22f,
                Filtre = new Color(1f, .96f, .92f), BloomTeinte = new Color(1f, .82f, .62f), RefletForce = 1,
            };
            d.Racine = Groupe("Arène plein air", R); var T = d.Racine.transform;
            d.Parvis = Mat(new Color(.25f, .2f, .17f), .22f);
            System.Func<Vector3, Color> ciel = dir => Ciel(dir, soleilDir);
            d.Reflet = Reflet(ciel);

            // ciel (dôme), soleil, collines, ville, brume chaude
            var dome = new Lot();
            const int AZ = 32, EL = 12;
            Vector3 D(float a, float e) => new Vector3(Mathf.Cos(a) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Sin(a) * Mathf.Cos(e));
            for (int j = 0; j < EL; j++)
                for (int i = 0; i < AZ; i++)
                {
                    float e0 = Mathf.Lerp(-15, 90, j / (float)EL) * Mathf.Deg2Rad, e1 = Mathf.Lerp(-15, 90, (j + 1) / (float)EL) * Mathf.Deg2Rad;
                    float a0 = i * Mathf.PI * 2 / AZ, a1 = (i + 1) * Mathf.PI * 2 / AZ;
                    var c0 = D(a0, e0); var c1 = D(a1, e0); var c2 = D(a1, e1); var c3 = D(a0, e1);
                    dome.Quad(c0 * 700, c1 * 700, c2 * 700, c3 * 700, -(c0 + c2).normalized,
                        new Vector2(i / (float)AZ, j / (float)EL), new Vector2((i + 1) / (float)AZ, j / (float)EL), new Vector2((i + 1) / (float)AZ, (j + 1) / (float)EL), new Vector2(i / (float)AZ, (j + 1) / (float)EL));
                }
            var cielTex = TextureCiel(ciel);
            var cielMat = Mat(Color.black, 0, 0, Color.white * 1.25f, cielTex); cielMat.SetTexture("_EmissionMap", cielTex);
            var dg = Piece("Ciel", T, dome, cielMat); dg.GetComponent<MeshRenderer>().receiveShadows = false;
            var astre = new Lot(); var sp = soleilDir * 640; var sr = Vector3.Cross(soleilDir, Vector3.up).normalized * 70; var su = Vector3.Cross(sr, soleilDir).normalized * 70;
            astre.Quad(sp - sr - su, sp + sr - su, sp + sr + su, sp - sr + su, -soleilDir, new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1));
            var astreMat = Lum(Additif, new Color(3.2f, 2.1f, 1.2f, 1)); astreMat.SetTexture("_BaseMap", TextureNuage());
            Piece("Soleil", T, astre, astreMat);

            var h = new Hasard01(31);
            var collines = new Lot();
            const int CN = 72;
            float Haut(int i) { float a = i * Mathf.PI * 2 / CN; return 26 + 34 * Mathf.PerlinNoise(Mathf.Cos(a) * 2.2f + 5, Mathf.Sin(a) * 2.2f + 5) + 10 * Mathf.PerlinNoise(a * 3, 1.7f); }
            for (int i = 0; i < CN; i++)
            {
                float a0 = i * Mathf.PI * 2 / CN, a1 = (i + 1) * Mathf.PI * 2 / CN;
                var p0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * 620; var p1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * 620;
                collines.Quad(p0 + Vector3.down * 5, p1 + Vector3.down * 5, p1 + Vector3.up * Haut(i + 1), p0 + Vector3.up * Haut(i), -(p0 + p1).normalized, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            }
            Piece("Collines", T, collines, Mat(Color.black, 0, 0, new Color(.24f, .14f, .2f)));

            var ville = new Lot();
            for (int i = 0; i < 70; i++)
            {
                float a = h.Val() * Mathf.PI * 2, r = 240 + h.Val() * 220;
                var p = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                // pas d'immeuble dans l'axe de la caméra de diffusion (derrière elle) : rien à voir
                if (p.z < -150 && Mathf.Abs(p.x) < 160) continue;
                float lx = 14 + h.Val() * 22, lz = 14 + h.Val() * 22, hy = 18 + h.Val() * h.Val() * 80;
                ville.Boite(p + Vector3.up * hy / 2, new Vector3(lx, hy, lz), Quaternion.Euler(0, h.Val() * 90, 0), null, 12);
            }
            var fen = TextureFenetres();
            var villeMat = Mat(new Color(.12f, .1f, .14f), .35f, 0, new Color(1f, .74f, .45f) * 1.2f, fen); villeMat.SetTexture("_EmissionMap", fen);
            Piece("Ville", T, ville, villeMat);

            var terre = new Lot();
            terre.Quad(new Vector3(-650, -.25f, -650), new Vector3(650, -.25f, -650), new Vector3(650, -.25f, 650), new Vector3(-650, -.25f, 650), Vector3.up);
            Piece("Terre", T, terre, Mat(new Color(.1f, .085f, .07f), .15f));
            Brume(T, 205, 40, new Color(1f, .45f, .25f, .3f), 2950);
            Brume(T, 470, 120, new Color(1f, .55f, .32f, .8f), 2940);

            // tribunes basses : un « U » (16 rangs) et la tribune proche (8 rangs)
            const float A = 70, B = 49, Rc = 16;
            var gradins = new Lot(); var bande = new Lot(); var sieges = new List<Siege>();
            var P = new List<Vector2>(); var N = new List<Vector2>();
            AjoutU(P, N, A, B, Rc);
            Gradin(gradins, bande, P, N, 0, 0, 3.2f, 16, .9f, .55f, true, sieges, .72f);
            P.Clear(); N.Clear(); AjoutProche(P, N, A, B, Rc);
            Gradin(gradins, bande, P, N, 0, 0, 3.2f, 8, .9f, .55f, true, sieges, .72f);
            Piece("Gradins", T, gradins, Mat(Color.white, .25f, 0, null, TextureSieges(new Color(.78f, .42f, .26f), new Color(.55f, .5f, .46f), .55f)));
            Piece("Bandeaux", T, bande, ledMat);

            // mâts d'éclairage aux quatre coins, rampes allumées ; tableau d'affichage sur pied derrière le coin droit
            var mats = new Lot(); var lampes = new Lot();
            foreach (float sx in new[] { -1f, 1f })
                foreach (float sz in new[] { -1f, 1f })
                {
                    var b = new Vector3(sx * 104, 0, sz * 86);
                    mats.Boite(b + Vector3.up * 30, new Vector3(2.2f, 60, 2.2f), Quaternion.identity);
                    var tete = b + Vector3.up * 61;
                    var rot = Quaternion.LookRotation(new Vector3(-b.x, -40, -b.z));
                    mats.Boite(tete, new Vector3(14, 7, 1.2f), rot);
                    for (int i = 0; i < 4; i++)
                        for (int j = 0; j < 2; j++)
                            lampes.Boite(tete + rot * new Vector3(-5.1f + i * 3.4f, -1.6f + j * 3.2f, .7f), new Vector3(2.6f, 2.4f, .2f), rot);
                }
            var cadre = new Lot();
            var ecranPos = new Vector3(60, 22, 84);
            float yaw = Mathf.Atan2(-ecranPos.x, -ecranPos.z) * Mathf.Rad2Deg + 180;
            var ry = Quaternion.Euler(0, yaw, 0);
            foreach (float lx in new[] { -8f, 8f }) mats.Boite(new Vector3(ecranPos.x, 7.5f, ecranPos.z) + ry * new Vector3(lx, 0, 1.5f), new Vector3(1.4f, 15, 1.4f), ry);
            d.EcranForce = 1.15f;
            TableauEcran(d, T, ecranPos, yaw, 26, 13, cadre);
            Piece("Mâts", T, mats, Mat(new Color(.3f, .3f, .33f), .5f, .7f));
            Piece("Cadre", T, cadre, Mat(new Color(.05f, .05f, .06f), .4f));
            Piece("Rampes", T, lampes, Mat(Color.white, .5f, 0, new Color(2.4f, 2.2f, 1.9f)));

            // les rampes des quatre mâts éclairent vraiment le terrain (deux spots par mât, blanc chaud) ; le soleil rasant reste la lumière principale
            var projos = new List<Vector3>();
            foreach (var (sx, sz) in new[] { (-1f, 1f), (1f, -1f), (1f, 1f), (-1f, -1f) })
                foreach (float k in new[] { -4f, 4f }) projos.Add(new Vector3(sx * 104 + k, 60, sz * 86));
            Projecteurs(d, T, projos.ToArray(), new Color(1f, .9f, .76f), .13f, false);
            d.SolProjos = .8f;

            // confettis aux couleurs de l'équipe qui marque, tirés du bord des tribunes
            d.JetsType = 1;
            d.Buses = new[] { new Vector3(-45, 3.4f, 50), new Vector3(-15, 3.4f, 50), new Vector3(15, 3.4f, 50), new Vector3(45, 3.4f, 50),
                new Vector3(-71, 3.4f, -10), new Vector3(-71, 3.4f, 18), new Vector3(71, 3.4f, -10), new Vector3(71, 3.4f, 18) };
            d.Jets = Jets(T, "Confettis", Lum(Transparent, Color.white), 1400, false);

            d.Public = new Foule(this, T, "Public", sieges, 1f, new Color(1.05f, .92f, .82f), false);
            return d;
        }

        /* ---------- le grand stade du Mondial ---------- */

        Decor Finale(Transform R)
        {
            var d = new Decor
            {
                Cle = Arenes.Finale, Fond = new Color(.01f, .015f, .03f), Accent = new Color32(0xe8, 0xc4, 0x67, 0xff),
                SolCouleur = new Color(.9f, .95f, 1f), SolForce = 1.35f, SolAngles = new Vector3(66, -24, 0),
                CjCouleur = new Color(.45f, .6f, 1f), CjForce = .55f, CjAngles = new Vector3(32, 160, 0),
                AmbCiel = new Color(.105f, .12f, .19f), AmbHorizon = new Color(.1f, .11f, .16f), AmbSol = new Color(.035f, .035f, .055f),
                Expo = .26f, Contraste = 21, Saturation = 3, Temperature = -6, Teinte = 0, BloomForce = .95f, BloomSeuil = 1.12f, Vignette = .26f,
                Filtre = Color.white, BloomTeinte = new Color(.9f, .95f, 1f), RefletForce = 1.15f,
            };
            d.Racine = Groupe("Arène finale", R); var T = d.Racine.transform;
            d.Parvis = Mat(new Color(.05f, .06f, .08f), .55f, .1f);
            d.Reflet = Reflet(dir =>
            {
                // cuvette sombre, couronne de projecteurs sous le toit, ruban LED entre les anneaux
                float e = dir.y; var c = new Color(.012f, .015f, .03f);
                c += new Color(1f, 1f, .95f) * Mathf.Exp(-Mathf.Pow((e - .5f) / .04f, 2)) * 5f * (.6f + .4f * Mathf.Abs(Mathf.Sin(Mathf.Atan2(dir.z, dir.x) * 18)));
                c += new Color(.4f, .55f, 1f) * Mathf.Exp(-Mathf.Pow((e - .16f) / .025f, 2)) * 1.4f;
                if (e > .62f) c += new Color(.05f, .06f, .1f);
                return c;
            });

            // deux anneaux : le bas (20 rangs) tout autour, le haut (18 rangs) en « U » ; un toit au-dessus
            const float A = 70, B = 49, Rc = 18;
            var bas = new Lot(); var haut = new Lot(); var bande = new Lot(); var ruban = new Lot(); var sieges = new List<Siege>();
            var P = new List<Vector2>(); var N = new List<Vector2>();
            AjoutU(P, N, A, B, Rc);
            // anneau du haut d'abord : ses spectateurs sont derrière ceux du bas (ordre de dessin)
            Gradin(haut, ruban, P, N, 15, 15.4f, 19.2f, 18, .92f, .64f, true, sieges, .74f, p => p.y > B && Mathf.Abs(Mathf.Abs(p.x) - 44) < 20);
            Gradin(bas, bande, P, N, 0, 0, 3.4f, 20, .85f, .5f, true, sieges, .72f);
            var toit = new Lot(); var couronne = new Lot();
            Toit(toit, couronne, P, N, 29, 46, 33.5f, 41f);
            P.Clear(); N.Clear(); AjoutProche(P, N, A, B, Rc);
            Gradin(bas, bande, P, N, 0, 0, 3.4f, 16, .85f, .5f, true, sieges, .72f);
            var siegeMat = Mat(Color.white, .3f, 0, null, TextureSieges(new Color(.12f, .16f, .3f), new Color(.07f, .08f, .11f), .62f));
            Piece("Anneau bas", T, bas, siegeMat);
            Piece("Anneau haut", T, haut, siegeMat);
            Piece("Bandeaux", T, bande, ledMat);
            d.Ruban = Mat(Color.black, .5f, 0, new Color(.5f, .7f, 1.6f), TextureRuban());
            d.Ruban.SetTexture("_EmissionMap", d.Ruban.GetTexture("_BaseMap"));
            d.RubanRepos = new Color(.5f, .7f, 1.6f); d.RubanVitesse = .06f;
            Piece("Ruban", T, ruban, d.Ruban);
            Piece("Toit", T, toit, Mat(new Color(.05f, .055f, .07f), .35f, .3f));
            Piece("Couronne", T, couronne, Mat(Color.white, .5f, 0, new Color(2.2f, 2.2f, 2.05f)));

            // deux écrans géants dans l'anneau du haut, face à la caméra de diffusion, de part et d'autre du score du bandeau TV
            var cadre = new Lot();
            d.EcranForce = 1.35f;
            // écartés et un peu moins larges (bord intérieur à 37 m du centre au lieu de 26) : hors de la zone du score quand la
            // caméra de diffusion est centrée ; quand elle suit le jeu d'un côté, l'écran qui passe sous le score s'éteint (MasquerEcrans)
            foreach (float sg in new[] { -1f, 1f }) TableauEcran(d, T, new Vector3(sg * 52, 23.4f, B + 14.4f), 0, 30, 14f, cadre);
            Piece("Cadre", T, cadre, Mat(new Color(.03f, .03f, .04f), .5f, .4f));

            d.LyreRepos = new Color(.6f, .75f, 1f, .04f);
            var lyres = new List<Vector3>();
            // demi-couronne opposée à la caméra : les faisceaux tombent sur les tribunes, pas en travers de l'image
            for (int i = 0; i < 7; i++) { float a = (i + .5f) * Mathf.PI / 7; lyres.Add(new Vector3(Mathf.Cos(a) * 92, 44, Mathf.Sin(a) * 74)); }
            Lyres(d, T, lyres.ToArray(), 80, 5.5f);

            // couronne de projecteurs sous le toit : contre-jour depuis le fond et les côtés, face depuis le côté de la caméra
            Projecteurs(d, T, new[] { new Vector3(-60, 36, 80), new Vector3(-20, 37, 82), new Vector3(40, 40, -82), new Vector3(-100, 36, 10),
                new Vector3(60, 36, 80), new Vector3(20, 37, 82), new Vector3(-40, 40, -82), new Vector3(100, 36, 10) }, new Color(.95f, .97f, 1f), .17f);
            // passe 2 : hiérarchie plus nette (terrain éclairé par les projecteurs, cuvette plus sombre) : la lumière d'ensemble baisse un peu
            d.SolProjos = .55f;

            // pyrotechnie : flammes au bord de l'anneau bas (côté opposé et derrière les buts), éclairs orange
            d.JetsType = 2;
            d.Buses = new[] { new Vector3(-52, 3.6f, 49.6f), new Vector3(-26, 3.6f, 49.6f), new Vector3(26, 3.6f, 49.6f), new Vector3(52, 3.6f, 49.6f),
                new Vector3(-70.6f, 3.6f, -16), new Vector3(-70.6f, 3.6f, 16), new Vector3(70.6f, 3.6f, -16), new Vector3(70.6f, 3.6f, 16) };
            var flamme = Lum(Additif, new Color(2.6f, 1.7f, .9f, 1)); flamme.SetTexture("_BaseMap", TextureNuage());
            d.Jets = Jets(T, "Flammes", flamme, 600, false);
            d.Eclairs = new Light[2];
            for (int i = 0; i < 2; i++)
            {
                var lg = Groupe("Éclair", T); lg.transform.localPosition = new Vector3(i == 0 ? -40 : 40, 12, 46);
                var l = d.Eclairs[i] = lg.AddComponent<Light>(); l.type = LightType.Point; l.range = 55; l.color = new Color(1f, .72f, .45f); l.intensity = 0;
                l.shadows = LightShadows.None; l.cullingMask = 1 << COUCHE; l.enabled = false;
            }

            d.Public = new Foule(this, T, "Public", sieges, .66f, new Color(.92f, .96f, 1.05f), true);
            return d;
        }

        /* ---------- éléments communs ---------- */

        /// <summary>
        /// Lyres : faisceaux volumétriques doux (plans croisés en dégradé, MaillageFaisceau) qui balaient la salle ; une seule matière
        /// par arène. 5e vérification : l'ancien cône à 12 faces se lisait en triangles plats aux arêtes franches.
        /// </summary>
        void Lyres(Decor d, Transform T, Vector3[] pos, float longueur, float rayon)
        {
            var mesh = MaillageFaisceau(longueur, .5f, rayon * 1.5f);
            d.LyreMat = Lum(Additif, d.LyreRepos); d.LyreMat.SetTexture(ID_MAP, TextureFaisceau());
            d.Lyres = new Transform[pos.Length]; d.LyresBase = new Vector2[pos.Length];
            var corps = new Lot();
            for (int i = 0; i < pos.Length; i++)
            {
                var g = Forme("Lyre", T, mesh, d.LyreMat);
                g.transform.localPosition = pos[i];
                // vers l'extérieur et le bas : le faisceau tombe sur les tribunes ou le mur LED derrière lui
                var vers = new Vector3(pos[i].x * .45f, -pos[i].y * .8f, pos[i].z * .55f);
                var q = Quaternion.LookRotation(vers);
                g.transform.localRotation = q;
                var e = q.eulerAngles; d.LyresBase[i] = new Vector2(e.x, e.y);
                d.Lyres[i] = g.transform;
                corps.Boite(pos[i] + Vector3.up * .8f, new Vector3(1.4f, 1.6f, 1.4f), Quaternion.identity);
            }
            Piece("Lyres", T, corps, Mat(new Color(.06f, .06f, .07f), .5f, .5f));
        }

        /// <summary>
        /// Projecteurs d'une arène (lot A) : spots sans ombre portée, chacun visé sur un point du terrain (vers le centre), réglés
        /// pour donner l'éclairement <paramref name="e"/> à leur point visé (intensité = e × distance², l'atténuation d'URP en 1/d²).
        /// Ils font la flaque de lumière du terrain (plus clair au centre que les tribunes) et les reflets multiples sur les
        /// carrosseries. Éteints en Bas ; en Moyen un sur deux (ordre choisi pour rester équilibré), deux fois plus fort.
        /// Passe 2 (jury : « points blancs flottants ») : chaque spot est une vraie rampe modélisée (barre, étrier, trois têtes
        /// sombres à lentille lumineuse, orientées vers le point visé), avec un faisceau additif très discret (plans croisés en
        /// dégradé, comme les lyres) qui part des lentilles : la lumière du terrain a une source visible et cohérente.
        /// <paramref name="corps"/> faux : la rampe existe déjà dans le décor (mâts du plein air), seul le faisceau est ajouté.
        /// </summary>
        void Projecteurs(Decor d, Transform T, Vector3[] pos, Color c, float e, bool corps = true)
        {
            d.Projos = new Light[pos.Length]; d.ProjosForce = new float[pos.Length]; d.Cones = new GameObject[pos.Length];
            var boitiers = new Lot(); var lentilles = new Lot();
            var faisceau = Lum(Additif, new Color(c.r, c.g, c.b, .028f)); faisceau.SetTexture(ID_MAP, TextureFaisceau());
            for (int i = 0; i < pos.Length; i++)
            {
                var p = pos[i];
                var vise = new Vector3(p.x * .32f, 0, p.z * .22f);
                var rot = Quaternion.LookRotation(vise - p);
                var g = Groupe("Projecteur", T); g.transform.localPosition = p; g.transform.localRotation = rot;
                var l = g.AddComponent<Light>(); l.type = LightType.Spot; l.color = c; l.range = 320; l.spotAngle = 70; l.innerSpotAngle = 24;
                l.shadows = LightShadows.None; l.cullingMask = 1 << COUCHE; l.renderMode = LightRenderMode.ForcePixel; l.enabled = false;
                d.ProjosForce[i] = e * (vise - p).sqrMagnitude; l.intensity = d.ProjosForce[i];
                d.Projos[i] = l;
                // la rampe : barre horizontale en travers du faisceau, trois têtes orientées vers le point visé
                var lat = Vector3.Cross(Vector3.up, rot * Vector3.forward); if (lat.sqrMagnitude < 1e-4f) lat = Vector3.right; lat.Normalize();
                var rotBarre = Quaternion.LookRotation(lat);
                if (corps)
                {
                    boitiers.Boite(p + Vector3.up * .9f, new Vector3(.25f, .25f, 7.4f), rotBarre);
                    boitiers.Boite(p + Vector3.up * .45f, new Vector3(.18f, .9f, .18f), Quaternion.identity);
                }
                for (int k = -1; k <= 1; k++)
                {
                    var tete = p + lat * (k * 2.4f);
                    if (corps)
                    {
                        boitiers.Boite(tete - rot * Vector3.forward * .35f, new Vector3(1.5f, 1.5f, 1.1f), rot);
                        boitiers.Boite(tete + Vector3.up * .55f, new Vector3(.12f, .8f, .12f), Quaternion.identity);
                        // lentille (un peu en retrait de la face avant : visible de face, pas de côté)
                        var f = tete + rot * Vector3.forward * .2f; Vector3 ax = rot * Vector3.right * .58f, ay = rot * Vector3.up * .58f;
                        lentilles.Quad(f - ax - ay, f + ax - ay, f + ax + ay, f - ax + ay, rot * Vector3.forward);
                    }
                }
                // faisceau : du projecteur vers le point visé, s'arrête avant le sol (pas de raccord visible sur le terrain)
                float lg = Vector3.Distance(vise, p) * .82f;
                var cone = Forme("Faisceau du projecteur", T, MaillageFaisceau(lg, 1.6f, lg * .3f), faisceau);
                cone.transform.localPosition = p; cone.transform.localRotation = rot; cone.SetActive(false);
                d.Cones[i] = cone;
            }
            if (corps)
            {
                Piece("Rampes de projecteurs", T, boitiers, Mat(new Color(.05f, .05f, .06f), .55f, .6f));
                Piece("Lentilles", T, lentilles, Mat(Color.white, .9f, 0, new Color(c.r, c.g, c.b) * 2.6f));
            }
        }

        /// <summary>Système de particules d'un effet de but de l'arène (émis à la main, jamais en boucle).</summary>
        ParticleSystem Jets(Transform T, string nom, Material m, int max, bool fumee)
        {
            var go = Groupe(nom, T);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = false; main.playOnAwake = false; main.maxParticles = max; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = fumee ? -.05f : 0;
            var em = ps.emission; em.enabled = false;
            var sh = ps.shape; sh.enabled = false;
            var col = ps.colorOverLifetime; col.enabled = true;
            var gr = new Gradient();
            gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(fumee ? .9f : 1, 0), new GradientAlphaKey(fumee ? .5f : 1, .55f), new GradientAlphaKey(0, 1) });
            col.color = gr;
            var sz = ps.sizeOverLifetime; sz.enabled = fumee || m.GetTexture("_BaseMap") != null;
            sz.size = new ParticleSystem.MinMaxCurve(1, fumee ? AnimationCurve.Linear(0, .5f, 1, 2.6f) : AnimationCurve.EaseInOut(0, .6f, 1, 1.4f));
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            if (fumee) { m.SetTexture("_BaseMap", TextureNuage()); }
            return ps;
        }

        /// <summary>Anneau de brume (unlit, transparent) : bas opaque, haut transparent ; perspective aérienne sans brouillard.</summary>
        void Brume(Transform T, float rayon, float haut, Color c, int file)
        {
            var b = new Lot();
            const int S = 48;
            for (int i = 0; i < S; i++)
            {
                float a0 = i * Mathf.PI * 2 / S, a1 = (i + 1) * Mathf.PI * 2 / S;
                var p0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * rayon; var p1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * rayon;
                b.QuadCouleurs(p0, p1, p1 + Vector3.up * haut, p0 + Vector3.up * haut, -(p0 + p1).normalized, Color.white, Color.white, new Color(1, 1, 1, 0), new Color(1, 1, 1, 0));
            }
            var m = Lum(Transparent, c); m.renderQueue = file;
            Piece("Brume", T, b, m);
        }

        /// <summary>Toit annulaire au-dessus de l'anneau du haut (de d0 à d1 du bord des tribunes, à la hauteur y), couronne de projecteurs au bord intérieur.</summary>
        static void Toit(Lot toit, Lot couronne, List<Vector2> P, List<Vector2> N, float d0, float d1, float y0, float y1)
        {
            for (int i = 0; i + 1 < P.Count; i++)
            {
                Vector3 W(int k, float dd, float y) { var p = P[k] + N[k] * dd; return new Vector3(p.x, y, p.y); }
                toit.Quad(W(i, d0, y0), W(i + 1, d0, y0), W(i + 1, d1, y1), W(i, d1, y1), Vector3.down);
                toit.Quad(W(i, d0, y0 + 1.4f), W(i + 1, d0, y0 + 1.4f), W(i + 1, d1, y1 + 1.4f), W(i, d1, y1 + 1.4f), Vector3.up);
                toit.Quad(W(i, d0, y0), W(i + 1, d0, y0), W(i + 1, d0, y0 + 1.4f), W(i, d0, y0 + 1.4f), -new Vector3(N[i].x, 0, N[i].y));
                // passe 2 : des projecteurs (boîtier sombre et lentille tournée vers le terrain), plus des pavés blancs (« points flottants »)
                var a = W(i, d0 + .6f, y0 - .7f); var b = W(i + 1, d0 + .6f, y0 - .7f);
                float l = Vector3.Distance(a, b); int n = Mathf.Max(1, Mathf.RoundToInt(l / 6));
                var dedans = -new Vector3(N[i].x, 0, N[i].y);
                var rot = Quaternion.LookRotation((dedans + Vector3.down * 1.1f).normalized, Vector3.up);
                for (int k = 0; k < n; k++)
                {
                    var c = Vector3.Lerp(a, b, (k + .5f) / n);
                    toit.Boite(c + Vector3.up * .45f, new Vector3(.15f, .6f, .15f), Quaternion.identity);
                    toit.Boite(c - rot * Vector3.forward * .3f, new Vector3(1.2f, 1.2f, .9f), rot);
                    var f = c + rot * Vector3.forward * .17f; Vector3 ax = rot * Vector3.right * .46f, ay = rot * Vector3.up * .46f;
                    couronne.Quad(f - ax - ay, f + ax - ay, f + ax + ay, f - ax + ay, rot * Vector3.forward);
                }
            }
        }

        /* ---------- tribunes : contour et gradins ---------- */

        struct Siege { public Vector3 Pos; public float Angle; public int Rang; }

        static void Ajout(List<Vector2> P, List<Vector2> N, Vector2 p, Vector2 n)
        {
            if (P.Count > 0 && (P[P.Count - 1] - p).sqrMagnitude < 1e-4f) { N[N.Count - 1] = (N[N.Count - 1] + n).normalized; return; }
            P.Add(p); N.Add(n);
        }
        static void AjoutLigne(List<Vector2> P, List<Vector2> N, Vector2 a, Vector2 b, Vector2 n) { Ajout(P, N, a, n); Ajout(P, N, b, n); }
        static void AjoutArc(List<Vector2> P, List<Vector2> N, Vector2 c, float r, float a0, float a1, int seg)
        {
            for (int i = 0; i <= seg; i++)
            {
                float a = Mathf.Lerp(a0, a1, i / (float)seg) * Mathf.Deg2Rad; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Ajout(P, N, c + d * r, d);
            }
        }
        /// <summary>Bord avant des tribunes en « U » : côté droit, coin, côté opposé à la caméra, coin, côté gauche.</summary>
        static void AjoutU(List<Vector2> P, List<Vector2> N, float A, float B, float Rc)
        {
            AjoutLigne(P, N, new Vector2(A, -(B - Rc)), new Vector2(A, B - Rc), new Vector2(1, 0));
            AjoutArc(P, N, new Vector2(A - Rc, B - Rc), Rc, 0, 90, 10);
            AjoutLigne(P, N, new Vector2(A - Rc, B), new Vector2(-(A - Rc), B), new Vector2(0, 1));
            AjoutArc(P, N, new Vector2(-(A - Rc), B - Rc), Rc, 90, 180, 10);
            AjoutLigne(P, N, new Vector2(-A, B - Rc), new Vector2(-A, -(B - Rc)), new Vector2(-1, 0));
        }
        /// <summary>Bord avant de la tribune du côté de la caméra de diffusion (plus basse : la caméra regarde par-dessus).</summary>
        static void AjoutProche(List<Vector2> P, List<Vector2> N, float A, float B, float Rc)
        {
            AjoutArc(P, N, new Vector2(-(A - Rc), -(B - Rc)), Rc, 180, 270, 10);
            AjoutLigne(P, N, new Vector2(-(A - Rc), -B), new Vector2(A - Rc, -B), new Vector2(0, -1));
            AjoutArc(P, N, new Vector2(A - Rc, -(B - Rc)), Rc, 270, 360, 10);
        }

        /// <summary>
        /// Gradins le long d'un bord (P, normales N vers l'extérieur) : rangée r = marche à y0 + r·h, de d0 + r·pas à d0 + (r+1)·pas.
        /// Façade avant (avec le bandeau lumineux), dos, dessous si l'anneau est suspendu (yBase > 0), et les deux bouts fermés.
        /// Les sièges (pour le public animé) sont ajoutés du dernier rang au premier : les rangs du fond sont dessinés d'abord.
        /// </summary>
        static void Gradin(Lot lot, Lot bande, List<Vector2> P, List<Vector2> N, float d0, float yBase, float y0, int rangs, float pas, float h,
            bool fermer, List<Siege> sieges, float esp, System.Func<Vector2, bool> sansSiege = null)
        {
            int M = P.Count; float dFin = d0 + rangs * pas, yHaut = y0 + (rangs - 1) * h;
            Vector3 W(int i, float d, float y) { var p = P[i] + N[i] * d; return new Vector3(p.x, y, p.y); }
            Vector3 Dehors(int i) => (new Vector3(N[i].x, 0, N[i].y) + new Vector3(N[i + 1].x, 0, N[i + 1].y)).normalized;
            const float TUILE = .75f * 16;   // la texture des sièges montre 16 places
            for (int r = 0; r < rangs; r++)
            {
                float da = d0 + r * pas, db = da + pas, y = y0 + r * h, yb = r == 0 ? yBase : y - h;
                float u = 0;
                for (int i = 0; i + 1 < M; i++)
                {
                    float l = Vector3.Distance(W(i, da, y), W(i + 1, da, y)), u1 = u + l / TUILE;
                    lot.Quad(W(i, da, y), W(i + 1, da, y), W(i + 1, db, y), W(i, db, y), Vector3.up, new Vector2(u, 0), new Vector2(u1, 0), new Vector2(u1, .5f), new Vector2(u, .5f));
                    lot.Quad(W(i, da, yb), W(i + 1, da, yb), W(i + 1, da, y), W(i, da, y), -Dehors(i), new Vector2(u, .5f), new Vector2(u1, .5f), new Vector2(u1, 1), new Vector2(u, 1));
                    if (r == 0 && y0 - yBase > 2.4f)
                    {
                        float ub = u * TUILE / 24, ub1 = u1 * TUILE / 24;
                        bande.Quad(W(i, da - .06f, y0 - 2.5f), W(i + 1, da - .06f, y0 - 2.5f), W(i + 1, da - .06f, y0 - .35f), W(i, da - .06f, y0 - .35f), -Dehors(i),
                            new Vector2(ub, 0), new Vector2(ub1, 0), new Vector2(ub1, 1), new Vector2(ub, 1));
                    }
                    u = u1;
                }
            }
            for (int i = 0; i + 1 < M; i++)
            {
                lot.Quad(W(i, dFin, yBase), W(i + 1, dFin, yBase), W(i + 1, dFin, yHaut), W(i, dFin, yHaut), Dehors(i), Vector2.one * .75f, Vector2.one * .75f, Vector2.one * .75f, Vector2.one * .75f);
                if (yBase > 0) lot.Quad(W(i, d0, yBase), W(i + 1, d0, yBase), W(i + 1, dFin, yBase), W(i, dFin, yBase), Vector3.down, Vector2.one * .75f, Vector2.one * .75f, Vector2.one * .75f, Vector2.one * .75f);
            }
            if (fermer)
                foreach (int i in new[] { 0, M - 1 })
                {
                    var t = i == 0 ? P[0] - P[1] : P[M - 1] - P[M - 2]; var nt = new Vector3(t.x, 0, t.y).normalized;
                    var bout = W(i, dFin, yBase);
                    var prof = new List<Vector3> { W(i, d0, yBase), W(i, d0, y0) };
                    for (int r = 0; r < rangs; r++) { float y = y0 + r * h; prof.Add(W(i, d0 + (r + 1) * pas, y)); if (r + 1 < rangs) prof.Add(W(i, d0 + (r + 1) * pas, y + h)); }
                    for (int k = 0; k + 1 < prof.Count; k++) lot.Tri(bout, prof[k], prof[k + 1], nt, new Vector2(.75f, .75f));
                }
            if (sieges == null) return;
            for (int r = rangs - 1; r >= 0; r--)
            {
                float d = d0 + (r + .55f) * pas, y = y0 + r * h, reste = esp * .5f;
                for (int i = 0; i + 1 < M; i++)
                {
                    var a = W(i, d, y); var b = W(i + 1, d, y); float l = Vector3.Distance(a, b);
                    while (reste <= l)
                    {
                        var p = Vector3.Lerp(a, b, reste / l);
                        if (sansSiege == null || !sansSiege(new Vector2(p.x, p.z))) sieges.Add(new Siege { Pos = p, Angle = Mathf.Atan2(p.z, p.x), Rang = r });
                        reste += esp;
                    }
                    reste -= l;
                }
            }
        }

        /* ---------- choix de l'arène, lumière et image ---------- */

        /// <summary>À chaque Activer : l'arène voulue (ou imposée), ses lumières, ses reflets et son public.</summary>
        void ActiverArene(Color? clubA, Color? clubB)
        {
            if (decors.Count == 0) return;
            using var _m = Mesure.Section("arene.activer");
            if (lecArene != null) { lecArene.But -= SurButArene; lecArene.Demo -= SurDemoArene; }
            lecArene = L; L.But += SurButArene; L.Demo += SurDemoArene;
            clubA0 = clubA ?? EQ[0]; clubB0 = clubB ?? EQ[1];
            var cle = AreneForcee ?? Arene;
            if (!decors.TryGetValue(cle ?? "", out var d)) d = decors[Arenes.Studio];
            foreach (var x in decors.Values) if (x != d) x.Racine.SetActive(false);
            decor = d; d.Racine.SetActive(true);
            foreach (var r in d.Ecrans) r.enabled = true;
            scoreA = scoreB = 0; scoreVu = -1; butEquipe = -1; areneButT = -99; jetsFin = -1; momentT = -99;
            d.Jets.Clear(true);
            AppliquerRendu(d);
            d.Public.Preparer(Remplissage, Ferveur, clubA0, clubB0);
            QualiteArene();
        }

        /// <summary>Préchauffage : chaque arène allumée à tour de rôle avec son public et ses jets, rendue, puis éteinte.</summary>
        void PrechaufferArenes(System.Action rendre)
        {
            if (decors.Count == 0) return;
            var avant = decor;
            foreach (var d in decors.Values)
            {
                foreach (var x in decors.Values) x.Racine.SetActive(x == d);
                decor = d;
                AppliquerRendu(d);
                d.Public.Preparer(Remplissage, Ferveur, EQ[0], EQ[1]);
                if (d.Jets != null) d.Jets.Emit(6);
                rendre();
                if (d.Jets != null) d.Jets.Clear(true);
                d.Racine.SetActive(false);
            }
            decor = avant;
            if (avant != null) avant.Racine.SetActive(true);
            DesactiverArene();
        }

        void DesactiverArene()
        {
            if (lecArene != null) { lecArene.But -= SurButArene; lecArene.Demo -= SurDemoArene; lecArene = null; }
            if (!rendu0Lu) return;
            RenderSettings.ambientMode = amb0; RenderSettings.ambientSkyColor = ambC0; RenderSettings.ambientEquatorColor = ambE0; RenderSettings.ambientGroundColor = ambS0;
            RenderSettings.ambientLight = ambL0; RenderSettings.defaultReflectionMode = refl0; RenderSettings.customReflectionTexture = reflT0; RenderSettings.reflectionIntensity = reflI0;
        }

        void AppliquerRendu(Decor d)
        {
            if (!rendu0Lu)
            {
                rendu0Lu = true;
                amb0 = RenderSettings.ambientMode; ambC0 = RenderSettings.ambientSkyColor; ambE0 = RenderSettings.ambientEquatorColor; ambS0 = RenderSettings.ambientGroundColor;
                ambL0 = RenderSettings.ambientLight; refl0 = RenderSettings.defaultReflectionMode; reflT0 = RenderSettings.customReflectionTexture; reflI0 = RenderSettings.reflectionIntensity;
            }
            cam.backgroundColor = d.Fond;
            soleil.color = d.SolCouleur; soleil.intensity = d.SolForce; soleil.transform.localRotation = Quaternion.Euler(d.SolAngles);
            if (contreJour != null) { contreJour.color = d.CjCouleur; contreJour.intensity = d.CjForce; contreJour.transform.localRotation = Quaternion.Euler(d.CjAngles); }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = d.AmbCiel; RenderSettings.ambientEquatorColor = d.AmbHorizon; RenderSettings.ambientGroundColor = d.AmbSol;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.customReflectionTexture = d.Reflet; RenderSettings.reflectionIntensity = d.RefletForce;
            expoBase = d.Expo;
            reglage.postExposure.value = expoBase; reglage.contrast.Override(d.Contraste); reglage.saturation.Override(d.Saturation); reglage.colorFilter.Override(d.Filtre);
            balance.temperature.Override(d.Temperature); balance.tint.Override(d.Teinte);
            bloom.intensity.Override(d.BloomForce); bloom.threshold.Override(d.BloomSeuil); bloom.tint.Override(d.BloomTeinte);
            vignette.intensity.Override(d.Vignette);
            var parvis = racine.transform.Find("Parvis")?.GetComponent<MeshRenderer>();
            if (parvis != null) parvis.sharedMaterial = d.Parvis;
            if (d.Ruban != null) d.Ruban.SetColor(ID_EMIS, d.RubanRepos);
            if (d.LyreMat != null) d.LyreMat.SetColor(ID_BASE, d.LyreRepos);
        }

        /// <summary>Qualité : densité du public, lyres et éclairs coupés en Bas.</summary>
        void QualiteArene()
        {
            if (decor == null) return;
            bool bas = Qualite.Niveau == Qualite.Bas;
            if (decor.Lyres != null) foreach (var t in decor.Lyres) t.gameObject.SetActive(!bas);
            if (decor.Eclairs != null) foreach (var l in decor.Eclairs) { l.intensity = 0; l.enabled = false; }   // rallumés par MajArene selon la qualité
            // projecteurs : aucun en Bas (la lumière principale seule, à pleine force), un sur deux en Moyen, tous en Haut
            bool haut = Qualite.Niveau == Qualite.Haut, avecProjos = !bas && decor.Projos != null;
            if (decor.Projos != null)
                for (int i = 0; i < decor.Projos.Length; i++)
                {
                    var l = decor.Projos[i]; if (l == null) continue;
                    l.enabled = avecProjos && (haut || i % 2 == 0);
                    l.intensity = decor.ProjosForce[i] * (haut ? 1 : 2);
                    if (decor.Cones != null && i < decor.Cones.Length && decor.Cones[i] != null) decor.Cones[i].SetActive(l.enabled);
                }
            if (soleil != null) soleil.intensity = decor.SolForce * (avecProjos ? decor.SolProjos : 1);
            decor.Public.Densite(Qualite.Niveau);
        }

        /* ---------- écran géant et bandeau du score TV ---------- */

        /// <summary>
        /// Zone du bandeau du score TV dans l'image (0 à 1, origine en haut à gauche ; vide = pas de bandeau), donnée par l'habillage
        /// TV (Ecrans/DiffusionTV.cs) quand sa mise en page change.
        /// </summary>
        public Rect ZoneScore;

        /// <summary>
        /// 5e vérification : l'écran géant passait encore derrière le score TV (caméra de diffusion en studio et en finale, ralenti en
        /// caméra latérale). À chaque image, après toutes les caméras, un écran dont l'image touche la zone du bandeau est éteint (son
        /// cadre sombre reste) ; rallumé quand il en sort avec une marge, pour ne pas clignoter au bord. Aucune allocation.
        /// </summary>
        void MasquerEcrans()
        {
            var d = decor; if (d == null || cam == null) return;
            bool zone = ZoneScore.width > 0 && ZoneScore.height > 0;
            for (int k = 0; k < d.Ecrans.Count; k++)
            {
                var r = d.Ecrans[k];
                bool cache = zone && DansLaZone(r.bounds, r.enabled ? .01f : .03f);
                if (r.enabled == cache) r.enabled = !cache;
            }
        }

        /// <summary>Le rectangle de l'image d'une boîte (ses 8 coins devant la caméra) touche-t-il la zone du score, agrandie de la marge ?</summary>
        bool DansLaZone(Bounds b, float marge)
        {
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            bool devant = false;
            var c = b.center; var e = b.extents;
            for (int i = 0; i < 8; i++)
            {
                var p = new Vector3(c.x + ((i & 1) == 0 ? -e.x : e.x), c.y + ((i & 2) == 0 ? -e.y : e.y), c.z + ((i & 4) == 0 ? -e.z : e.z));
                var v = cam.WorldToViewportPoint(p);
                if (v.z <= 0) continue;
                devant = true;
                float y = 1 - v.y;
                if (v.x < x0) x0 = v.x; if (v.x > x1) x1 = v.x; if (y < y0) y0 = y; if (y > y1) y1 = y;
            }
            if (!devant) return false;
            var z = ZoneScore;
            return x1 > z.xMin - marge && x0 < z.xMax + marge && y1 > z.yMin - marge && y0 < z.yMax + marge;
        }

        /* ---------- événements du match ---------- */

        /// <summary>Score du tableau d'affichage (donné par l'écran du match à chaque événement).</summary>
        public void Tableau(int a, int b) { scoreA = a; scoreB = b; }

        /// <summary>Grand moment (gros arrêt, démo, prolongation) : le public se lève un instant (force 0 à 1).</summary>
        public void Moment(float force) { momentT = Time.unscaledTime; momentForce = Mathf.Clamp01(force); }

        void SurDemoArene(Vector2 p, int i) => Moment(.5f);

        void SurButArene(int cote, Vector2 p)
        {
            if (cote < 0 || decor == null) return;
            float now = Time.unscaledTime;
            butEquipe = cote; areneButT = now;
            jetsFin = now + (decor.JetsType == 1 ? .5f : 1.4f); prochaineSalve = now;
            decor.Public.But(cote, now);
        }

        /* ---------- chaque image ---------- */

        void MajArene(float now, float dt)
        {
            var d = decor; if (d == null) return;
            bool reduit = AnimReduites;
            float tb = now - areneButT; bool fete = tb >= 0 && tb < 7;
            var eqc = butEquipe >= 0 ? EQ[butEquipe] : Color.white;
            float pouls = fete ? Mathf.Clamp01(1 - (tb - 3.5f) / 3.5f) * (reduit ? 1 : .65f + .35f * Mathf.Abs(Mathf.Sin(tb * 6))) : 0;

            // tableau d'affichage : repeint seulement quand le score ou le ralenti change
            bool ral = L.Ralenti;
            int sc = scoreA * 100 + scoreB;
            if (sc != scoreVu || ral != ralentiVu) { scoreVu = sc; ralentiVu = ral; PeindreEcran(d, scoreA, scoreB, ral, butEquipe); }
            d.Ecran.SetColor(ID_EMIS, Color.Lerp(Color.white * d.EcranForce, eqc * d.EcranForce * 1.8f, pouls * .55f));

            // mur ou ruban LED : défile, prend la couleur de l'équipe qui marque
            if (d.Ruban != null)
            {
                d.Ruban.SetTextureOffset(ID_MAP, new Vector2(reduit ? 0 : now * d.RubanVitesse, 0));
                d.Ruban.SetTextureOffset(ID_EMAP, new Vector2(reduit ? 0 : now * d.RubanVitesse, 0));
                // passe 2 : la couleur du but s'ajoute au repos (le motif reste lisible), plafonnée
                d.Ruban.SetColor(ID_EMIS, d.RubanRepos + eqc * (.6f * pouls));
            }
            // bandeaux du bord des tribunes (le show de l'entrée des équipes passe avant)
            if (PlanEntree < 0)
            {
                if (fete) { ledMat.SetColor(ID_EMIS, Color.white * (1 - .45f * pouls) + eqc * (1.1f * pouls)); ledTeinte = true; }
                else if (ledTeinte) { ledMat.SetColor(ID_EMIS, Color.white); ledTeinte = false; }
            }

            // lyres : balayage lent, vers le but marqué pendant la fête
            if (d.Lyres != null && Qualite.Niveau != Qualite.Bas)
            {
                var lc = d.LyreRepos;
                if (fete) { var t = eqc; t.a = d.LyreRepos.a * 1.8f; lc = Color.Lerp(d.LyreRepos, t, Mathf.Clamp01(pouls * 1.5f)); }
                d.LyreMat.SetColor(ID_BASE, lc);
                if (!reduit)
                    for (int i = 0; i < d.Lyres.Length; i++)
                    {
                        var b = d.LyresBase[i];
                        float k = fete ? Mathf.Clamp01(tb * 2) * Mathf.Clamp01((7 - tb) / 1.5f) : 0;
                        float yaw = b.y + Mathf.Sin(now * .35f + i * 1.3f) * 24 * (1 - k), pitch = b.x + Mathf.Sin(now * .27f + i * 2.1f) * 9 * (1 - k);
                        if (k > 0)
                        {
                            var but = new Vector3(butEquipe == 0 ? FX : -FX, 2, 0) - d.Lyres[i].localPosition;
                            var e = Quaternion.LookRotation(but).eulerAngles;
                            yaw = Mathf.LerpAngle(yaw, e.y + Mathf.Sin(now * 3 + i) * 6, k); pitch = Mathf.LerpAngle(pitch, e.x, k);
                        }
                        d.Lyres[i].localRotation = Quaternion.Euler(pitch, yaw, 0);
                    }
            }

            // effet de but de l'arène : jets de CO2, confettis ou flammes, émis à la main pendant la fête
            if (now < jetsFin && now >= prochaineSalve) { prochaineSalve = now + (d.JetsType == 1 ? .1f : .06f); Jet(d, butEquipe, now); }
            if (d.Eclairs != null)
                for (int i = 0; i < d.Eclairs.Length; i++)
                {
                    var l = d.Eclairs[i];
                    bool permis = Qualite.Niveau == Qualite.Haut || (i == 0 && Qualite.Niveau == Qualite.Moyen);
                    // passe 2 : éclairs de la pyrotechnie plus courts et moins forts (ils teignaient toute la cuvette)
                    float f = permis && now < jetsFin && fete ? (reduit ? 2.5f : 2.5f + 2.5f * Mathf.PerlinNoise(now * 14, i * 3.1f)) : 0;
                    if (l.enabled != f > 0) l.enabled = f > 0;
                    l.intensity = f;
                }

            // public : ferveur selon le ballon près d'un but, les grands moments et le but
            float pres = Mathf.Clamp01((Mathf.Abs(L.Balle.x) - .55f) / .4f);
            int attaque = L.Balle.x > 0 ? 0 : 1;   // l'équipe bleue attaque le but de droite
            float moment = Mathf.Clamp01(1 - (now - momentT) / 2.5f) * momentForce;
            d.Public.Animer(now, dt, pres, attaque, moment, reduit);
        }

        /// <summary>Une salve de l'effet de but, de chaque buse (moins de particules en qualité Bas).</summary>
        void Jet(Decor d, int equipe, float now)
        {
            var ep = new ParticleSystem.EmitParams();
            int n = Qualite.Niveau == Qualite.Bas ? 1 : Qualite.Niveau == Qualite.Moyen ? 2 : 3;
            var eqc = equipe >= 0 ? EQ[equipe] : Color.white;
            for (int b = 0; b < d.Buses.Length; b++)
            {
                var p = d.Buses[b];
                var vers = new Vector3(-p.x, 0, -p.z).normalized;
                for (int k = 0; k < n * (d.JetsType == 1 ? 6 : 2); k++)
                {
                    float r1 = (float)rnd.NextDouble(), r2 = (float)rnd.NextDouble(), r3 = (float)rnd.NextDouble();
                    ep.position = p + new Vector3(r1 - .5f, 0, r2 - .5f) * .8f;
                    switch (d.JetsType)
                    {
                        case 0:   // CO2 : jet blanc vertical, qui s'évase
                            ep.velocity = Vector3.up * (20 + r3 * 8) + vers * 2 + new Vector3(r1 - .5f, 0, r2 - .5f) * 3;
                            ep.startSize = 2.2f + r3 * 1.4f; ep.startLifetime = .9f + r1 * .6f; ep.startColor = new Color(1, 1, 1, .8f);
                            break;
                        case 1:   // confettis : gerbe en éventail, couleurs de l'équipe, blanc et or
                            ep.velocity = Vector3.up * (16 + r3 * 12) + vers * (6 + r1 * 6) + new Vector3(r2 - .5f, 0, r1 - .5f) * 10;
                            ep.startSize = .38f + r2 * .25f; ep.startLifetime = 4.5f + r3 * 2.5f; ep.rotation = r1 * 360; ep.angularVelocity = (r2 - .5f) * 900;
                            ep.startColor = k % 3 == 0 ? Color.white : k % 3 == 1 ? eqc : new Color(1f, .82f, .3f);
                            break;
                        default:  // flammes : colonne courte et violente, du jaune au rouge
                            ep.velocity = Vector3.up * (16 + r3 * 10) + new Vector3(r1 - .5f, 0, r2 - .5f) * 2.5f;
                            ep.startSize = 2.4f + r3 * 2.2f; ep.startLifetime = .45f + r1 * .35f; ep.startColor = Color.Lerp(new Color(1f, .85f, .4f), new Color(1f, .35f, .1f), r2);
                            break;
                    }
                    d.Jets.Emit(ep, 1);
                }
            }
            if (d.JetsType == 1)
            {
                // les confettis flottent : la gravité les ramène doucement, la traînée les freine
                var lim = d.Jets.limitVelocityOverLifetime;
                if (!lim.enabled) { lim.enabled = true; lim.limit = 3.2f; lim.dampen = .08f; var m = d.Jets.main; m.gravityModifier = .12f; }
            }
        }

        /* ---------- textures et reflets faits par le code ---------- */

        /// <summary>Reflets de l'arène : cubemap 32 px (HDR) peinte d'après une fonction direction → couleur, mipmaps pour les surfaces mates.</summary>
        static Cubemap Reflet(System.Func<Vector3, Color> f)
        {
            const int S = 32;
            var cm = new Cubemap(S, TextureFormat.RGBAHalf, true) { name = "Reflets" };
            var px = new Color[S * S];
            foreach (CubemapFace face in new[] { CubemapFace.PositiveX, CubemapFace.NegativeX, CubemapFace.PositiveY, CubemapFace.NegativeY, CubemapFace.PositiveZ, CubemapFace.NegativeZ })
            {
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        // conventions des faces (lignes de haut en bas)
                        float s = 2 * (x + .5f) / S - 1, t = 2 * (y + .5f) / S - 1;
                        Vector3 d = face == CubemapFace.PositiveX ? new Vector3(1, -t, -s) : face == CubemapFace.NegativeX ? new Vector3(-1, -t, s)
                            : face == CubemapFace.PositiveY ? new Vector3(s, 1, t) : face == CubemapFace.NegativeY ? new Vector3(s, -1, -t)
                            : face == CubemapFace.PositiveZ ? new Vector3(s, -t, 1) : new Vector3(-s, -t, -1);
                        px[y * S + x] = f(d.normalized);
                    }
                cm.SetPixels(px, face);
            }
            cm.Apply(true, true);
            return cm;
        }

        /// <summary>Ciel du couchant : horizon orange, rose puis bleu nuit au zénith, halo autour du soleil, bancs de nuages éclairés par dessous.</summary>
        static Color Ciel(Vector3 dir, Vector3 soleilDir)
        {
            float e = dir.y;
            if (e < 0) return Color.Lerp(new Color(.62f, .36f, .3f), new Color(.2f, .14f, .16f), Mathf.Clamp01(-e * 6));
            Color horizon = new Color(1f, .58f, .3f), rose = new Color(.86f, .42f, .52f), zenith = new Color(.13f, .15f, .38f);
            var c = e < .18f ? Color.Lerp(horizon, rose, e / .18f) : Color.Lerp(rose, zenith, Mathf.Pow(Mathf.Clamp01((e - .18f) / .7f), .7f));
            float s = Mathf.Max(0, Vector3.Dot(dir, soleilDir));
            c += new Color(1f, .62f, .3f) * (Mathf.Pow(s, 6) * .55f + Mathf.Pow(s, 40) * .6f);
            float az = Mathf.Atan2(dir.z, dir.x);
            float n = Mathf.PerlinNoise(az * 2.6f + 10, e * 22) * Mathf.PerlinNoise(az * 7, e * 9 + 3);
            float bande = Mathf.Clamp01(1 - Mathf.Abs(e - .14f) / .1f);
            c = Color.Lerp(c, Color.Lerp(new Color(1f, .5f, .45f), new Color(1f, .78f, .5f), s), Mathf.Clamp01((n - .22f) * 3) * bande * .7f);
            c.a = 1;
            return c;
        }

        static Texture2D TextureCiel(System.Func<Vector3, Color> ciel)
        {
            const int W = 256, H = 128;
            var t = new Texture2D(W, H, TextureFormat.RGBA32, true) { name = "Ciel", wrapMode = TextureWrapMode.Clamp };
            t.wrapModeU = TextureWrapMode.Repeat;
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float a = (x + .5f) / W * Mathf.PI * 2, e = Mathf.Lerp(-15, 90, (y + .5f) / H) * Mathf.Deg2Rad;
                    px[y * W + x] = ciel(new Vector3(Mathf.Cos(a) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Sin(a) * Mathf.Cos(e)));
                }
            t.SetPixels32(px); t.Apply(true);
            return t;
        }

        /// <summary>
        /// Sièges des tribunes, 16 places par tuile : le bas de la texture (v &lt; 0,5) couvre la marche (assise, dossier, et des
        /// silhouettes de spectateurs peintes, part <paramref name="occupe"/>, qui font la foule lointaine), le haut la contremarche.
        /// </summary>
        Texture2D TextureSieges(Color siege, Color beton, float occupe)
        {
            const int W = 512, H = 64, P = W / 16;
            // lot A (moiré des tribunes) : la rangée de sièges est un motif régulier de 0,75 m ; anisotropie modérée et mipmaps un
            // peu plus tôt, pour que les rangs lointains se fondent en matière au lieu de battre avec la grille des pixels
            var t = new Texture2D(W, H, TextureFormat.RGBA32, true) { name = "Sièges", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4, mipMapBias = .5f };
            var px = new Color32[W * H];
            var h = new Hasard01(7 + (int)(occupe * 100));
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    Color c;
                    if (y >= H / 2) c = beton * (.85f + .15f * Mathf.PerlinNoise(x * .2f, y * .2f)) * (y > H - 3 ? .6f : 1);
                    else
                    {
                        int xs = x % P; float v = y / (H / 2f);
                        c = beton * .7f;
                        if (xs > 2 && xs < P - 2 && v > .15f && v < .85f) c = siege * (v > .6f ? 1.15f : .85f);
                    }
                    px[y * W + x] = c;
                }
            // silhouettes peintes (épaules et têtes vues d'en haut) sur une partie des places
            for (int s = 0; s < 16; s++)
            {
                if (h.Val() > occupe) continue;
                var maillot = Maillot(h, Color.gray, Color.gray);
                int x0 = s * P + P / 2;
                for (int y = 4; y < H / 2 - 2; y++)
                    for (int x = x0 - P / 2 + 3; x < x0 + P / 2 - 3; x++)
                    {
                        float dx = (x - x0) / (P * .4f), dy = (y - 12) / 9f;
                        if (dx * dx + dy * dy < 1) px[y * W + x] = maillot * .8f;
                        float tx = (x - x0) / (P * .2f), ty = (y - 23) / 5f;
                        if (tx * tx + ty * ty < 1) px[y * W + x] = new Color(.2f, .15f, .12f);
                    }
            }
            t.SetPixels32(px); t.Apply(true);
            return t;
        }

        /// <summary>Bandeau lumineux : chevrons et dégradés bleu et orange (aucune marque), qui défilent.</summary>
        Texture2D TextureLed()
        {
            int W = 256, H = 32;
            // lot A : mipmaps et filtrage trilinéaire (sans eux, les chevrons qui défilent crénelaient et scintillaient tout autour des tribunes)
            var t = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, name = "Bandeau", filterMode = FilterMode.Trilinear, anisoLevel = 4, mipMapBias = .3f };
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = x / (float)W; var c = u < .5f ? EQ[0] : EQ[1];
                    float chev = Mathf.Repeat((x + Mathf.Abs(y - H / 2f)) / 16f, 1);
                    // bord du chevron adouci sur un pixel et demi (moins d'escalier sur les obliques)
                    float ds = (chev < .5f ? Mathf.Min(chev, .5f - chev) : -Mathf.Min(chev - .5f, 1 - chev)) * 16;
                    float k = Mathf.Lerp(.25f, .9f, Mathf.Clamp01(.5f + ds / 1.5f));
                    if (y < 3 || y > H - 4) k = .1f;
                    px[y * W + x] = c * k * 1.2f;
                }
            t.SetPixels32(px); t.Apply(true);
            return t;
        }

        /// <summary>
        /// Mur LED du studio : vagues douces violettes et magenta sur fond sombre, grille de pixels visible. Passe 2 : teintes
        /// ramenées vers le gris (−35 % de saturation), lignes plus larges et moins contrastées, luminance plafonnée (aucun texel au
        /// dessus de 0,55) : un fond qui vit sans écraser la lecture du jeu.
        /// </summary>
        static Texture2D TextureMurLed(Color a, Color b)
        {
            const int W = 512, H = 128;
            var t = new Texture2D(W, H, TextureFormat.RGBA32, true) { name = "Mur LED", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4, mipMapBias = .4f };
            var px = new Color32[W * H];
            Color Doux(Color c) { float g = c.r * .3f + c.g * .59f + c.b * .11f; return Color.Lerp(c, new Color(g, g, g), .35f); }
            a = Doux(a); b = Doux(b);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = x / (float)W * Mathf.PI * 2, v = y / (float)H;
                    float o1 = Mathf.Sin(u * 2 + v * 5) * .5f + .5f, o2 = Mathf.Sin(u * 3 - v * 9 + 1.3f) * .5f + .5f;
                    float lignes = Mathf.Pow(Mathf.Abs(Mathf.Sin((v * 7 + o1 * 1.2f) * Mathf.PI)), 6) * .42f + Mathf.Pow(o2, 4) * .2f;
                    var c = Color.Lerp(a, b, o1) * (.1f + lignes);
                    float m = Mathf.Max(c.r, Mathf.Max(c.g, c.b)); if (m > .55f) c *= .55f / m;
                    if (x % 4 == 0 || y % 4 == 0) c *= .82f;   // grille de pixels discrète (moins de moiré au loin)
                    px[y * W + x] = c;
                }
            t.SetPixels32(px); t.Apply(true);
            return t;
        }

        /// <summary>Ruban LED de la finale : traits obliques qui filent, bleu glacier (teinté par la couleur d'émission).</summary>
        static Texture2D TextureRuban()
        {
            const int W = 256, H = 32;
            var t = new Texture2D(W, H, TextureFormat.RGBA32, true) { name = "Ruban", wrapMode = TextureWrapMode.Repeat };
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float k = Mathf.Repeat((x + y * .7f) / 32f, 1); float v = k < .35f ? 1 : k < .5f ? .45f : .12f;
                    if (y < 2 || y > H - 3) v = .9f;
                    px[y * W + x] = new Color(v, v, v);
                }
            t.SetPixels32(px); t.Apply(true);
            return t;
        }

        /// <summary>
        /// Façades de la ville (128 × 128, 4 × 4 étages-fenêtres de 3 m pour une tuile de 12 m) : fenêtres larges allumées au hasard
        /// (émission), bords adoucis, murs sombres. Filtrage trilinéaire et anisotrope : de loin les mipmaps fondent les fenêtres en
        /// une lueur douce au lieu du grain de pixels de l'ancienne texture 64 × 64 à fenêtres de 0,75 m (4e vérification).
        /// </summary>
        static Texture2D TextureFenetres()
        {
            const int W = 128, C = 32;
            var t = new Texture2D(W, W, TextureFormat.RGBA32, true) { name = "Fenêtres", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8 };
            var px = new Color32[W * W];
            var h = new Hasard01(5);
            for (int cy = 0; cy < W / C; cy++)
                for (int cx = 0; cx < W / C; cx++)
                {
                    float on = h.Val() < .42f ? .55f + h.Val() * .45f : .04f;
                    float chaud = h.Val();
                    for (int y = 0; y < C; y++)
                        for (int x = 0; x < C; x++)
                        {
                            // fenêtre de 22 × 15 px centrée dans sa case, bord adouci d'un pixel
                            float dx = Mathf.Abs(x + .5f - C / 2f) - 11, dy = Mathf.Abs(y + .5f - C / 2f - 2) - 7.5f;
                            float k = Mathf.Clamp01(.5f - Mathf.Max(dx, dy));
                            float v = .015f + k * on;
                            px[(cy * C + y) * W + cx * C + x] = new Color(v, v * (.86f + chaud * .08f), v * (.66f + chaud * .14f));
                        }
                }
            t.SetPixels32(px); t.Apply(true);
            return t;
        }

        const int ECRAN_L = 512, ECRAN_H = 256;

        /// <summary>
        /// Tableau d'affichage (512 × 256, lot A) : deux panneaux arrondis aux couleurs des côtés (dégradé vertical, barre de couleur
        /// en bas), chiffres à segments biseautés en italique légère, tracés à la distance exacte (bords adoucis : plus d'escalier
        /// de pixels en gros plan), segments éteints à peine visibles comme un vrai panneau LED, tiret ; pendant un ralenti, un
        /// triangle « lecture » en haut au centre. Aucun texte (les textes du jeu sont dans les fichiers de langue).
        /// </summary>
        static void PeindreEcran(Decor d, int a, int b, bool ralenti, int dernier)
        {
            const int W = ECRAN_L, H = ECRAN_H;
            var px = d.EcranPx;
            if (px == null || px.Length < W * H) return;
            Color bleu = EQ[0], orange = EQ[1];
            for (int y = 0; y < H; y++)
            {
                var f = new Color(.018f, .026f, .05f) * (.8f + .25f * y / H);
                for (int x = 0; x < W; x++) px[y * W + x] = f;
            }
            void Melange(int x, int y, Color c, float k)
            {
                if (k <= 0 || x < 0 || y < 0 || x >= W || y >= H) return;
                px[y * W + x] = Color.Lerp(px[y * W + x], c, Mathf.Min(1, k));
            }
            // rectangle arrondi (coin r), couleur selon la hauteur (dégradé bas → haut)
            void Panneau(int x0, int y0, int x1, int y1, float r, Color bas, Color haut)
            {
                float cx = (x0 + x1) / 2f, cy = (y0 + y1) / 2f, hx = (x1 - x0) / 2f - r, hy = (y1 - y0) / 2f - r;
                for (int y = y0 - 1; y <= y1 + 1; y++)
                    for (int x = x0 - 1; x <= x1 + 1; x++)
                    {
                        float qx = Mathf.Max(Mathf.Abs(x + .5f - cx) - hx, 0), qy = Mathf.Max(Mathf.Abs(y + .5f - cy) - hy, 0);
                        float dd = Mathf.Sqrt(qx * qx + qy * qy) - r;
                        Melange(x, y, Color.Lerp(bas, haut, Mathf.Clamp01((y - y0) / (float)(y1 - y0))), Mathf.Clamp01(.5f - dd));
                    }
            }
            Panneau(14, 26, 242, 230, 12, bleu * .07f, bleu * .26f); Panneau(270, 26, 498, 230, 12, orange * .07f, orange * .26f);
            Panneau(26, 30, 230, 40, 4, bleu, bleu); Panneau(282, 30, 486, 40, 4, orange, orange);
            if (dernier == 0) Panneau(26, 218, 230, 224, 3, bleu, bleu); else if (dernier == 1) Panneau(282, 218, 486, 224, 3, orange, orange);
            var blanc = new Color(.94f, .96f, 1f);
            Nombre(px, W, H, Mathf.Clamp(a, 0, 99), 128, 74, blanc);
            Nombre(px, W, H, Mathf.Clamp(b, 0, 99), 384, 74, blanc);
            Panneau(246, 127, 266, 137, 5, new Color(.78f, .8f, .86f), new Color(.78f, .8f, .86f));
            // filets haut et bas à la couleur d'habillage de l'arène, comme le bandeau TV
            Color acc = d.Accent;
            for (int x = 0; x < W; x++) for (int y = 0; y < 6; y++) { px[y * W + x] = acc; px[(H - 1 - y) * W + x] = acc; }
            if (ralenti)
                for (int y = 226; y < 252; y++)
                    for (int x = 244; x < 272; x++)
                    {
                        // triangle pointe à droite : demi-plans adoucis
                        float fx = x + .5f - 246, fy = y + .5f - 239;
                        float dd = Mathf.Max(-fx, (Mathf.Abs(fy) * 22 + fx * 12) / 25f - 12);
                        Melange(x, y, Color.white, Mathf.Clamp01(.5f - dd));
                    }
            d.EcranTex.SetPixels32(px); d.EcranTex.Apply(true);
        }

        /// <summary>Nombre en chiffres à segments (1 ou 2 chiffres), centré en cx, bas à y0 ; chiffre de 62 × 112 px.</summary>
        static void Nombre(Color32[] px, int W, int H, int n, int cx, int y0, Color c)
        {
            const int L = 62, ESP = 16;
            if (n >= 10) { Chiffre(px, W, H, n / 10, cx - L - ESP / 2, y0, c); Chiffre(px, W, H, n % 10, cx + ESP / 2, y0, c); }
            else Chiffre(px, W, H, n, cx - L / 2, y0, c);
        }

        static readonly byte[] SEG = { 0x3F, 0x06, 0x5B, 0x4F, 0x66, 0x6D, 0x7D, 0x07, 0x7F, 0x6F };

        /// <summary>Un chiffre à 7 segments (capsules espacées, italique 8 %), segments éteints à 7 %, bords adoucis d'un pixel.</summary>
        static void Chiffre(Color32[] px, int W, int H, int k, int x0, int y0, Color c)
        {
            const float L = 62, Hh = 112, E = 15, r = E / 2, g = E * .62f, PENTE = .08f;
            int m = SEG[Mathf.Clamp(k, 0, 9)];
            // segments a b c d e f g : extrémités (repère du chiffre, y vers le haut)
            var s = new[]
            {
                new Vector4(r + g, Hh - r, L - r - g, Hh - r), new Vector4(L - r, Hh - r - g, L - r, Hh / 2 + g * .6f), new Vector4(L - r, Hh / 2 - g * .6f, L - r, r + g),
                new Vector4(r + g, r, L - r - g, r), new Vector4(r, Hh / 2 - g * .6f, r, r + g), new Vector4(r, Hh - r - g, r, Hh / 2 + g * .6f),
                new Vector4(r + g, Hh / 2, L - r - g, Hh / 2),
            };
            for (int y = y0 - 2; y < y0 + Hh + 2; y++)
                for (int x = x0 - 4; x < x0 + L + Hh * PENTE + 4; x++)
                {
                    if (x < 0 || y < 0 || x >= W || y >= H) continue;
                    float lx = x + .5f - x0 - (y + .5f - y0) * PENTE, ly = y + .5f - y0;
                    float allume = 0, eteint = 0;
                    for (int i = 0; i < 7; i++)
                    {
                        var v = s[i]; float ax = v.x, ay = v.y, bx = v.z - v.x, by = v.w - v.y;
                        float t = Mathf.Clamp01(((lx - ax) * bx + (ly - ay) * by) / Mathf.Max(1e-4f, bx * bx + by * by));
                        float dx = lx - ax - bx * t, dy = ly - ay - by * t;
                        float cov = Mathf.Clamp01(r + .5f - Mathf.Sqrt(dx * dx + dy * dy));
                        if ((m & (1 << i)) != 0) allume = Mathf.Max(allume, cov); else eteint = Mathf.Max(eteint, cov);
                    }
                    if (allume <= 0 && eteint <= 0) continue;
                    var o = (Color)px[y * W + x];
                    o = Color.Lerp(o, c, eteint * .07f);
                    px[y * W + x] = Color.Lerp(o, c, allume);
                }
        }

        /// <summary>Couleur de maillot : celle d'un des deux clubs, celle de son côté (bleu ou orange), ou une couleur neutre.</summary>
        /// <summary>
        /// Maillot d'un spectateur : 45 % couleur du club (nuancée), 17 % couleur du côté, le reste en neutres sombres, gris moyens
        /// et quelques teintes sourdes. Peu de blanc et pas de couleurs vives au hasard : la foule se lit par masses de couleur.
        /// </summary>
        static Color Maillot(Hasard01 h, Color club, Color cote)
        {
            float r = h.Val();
            if (r < .45f) return Color.Lerp(club, Color.white, h.Val() * .15f) * (.72f + h.Val() * .23f);
            if (r < .62f) return Color.Lerp(cote, Color.white, h.Val() * .15f) * (.66f + h.Val() * .22f);
            float g = h.Val();
            return g < .55f ? Color.HSVToRGB(.6f + h.Val() * .1f, .15f, .12f + h.Val() * .18f)
                : g < .78f ? Color.HSVToRGB(0, 0, .42f + h.Val() * .2f)
                : Color.HSVToRGB(h.Val(), .25f + h.Val() * .2f, .3f + h.Val() * .25f);
        }

        /// <summary>Petit générateur pseudo-aléatoire déterministe (0 à 1) pour le décor et le public : jamais de hasard global.</summary>
        sealed class Hasard01
        {
            uint s;
            public Hasard01(int graine) { s = (uint)graine * 2654435761u + 1013904223u; if (s == 0) s = 1; }
            public float Val() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return (s & 0xFFFFFF) / 16777216f; }
        }
    }
}
