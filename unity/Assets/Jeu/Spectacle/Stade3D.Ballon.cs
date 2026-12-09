using UnityEngine;
using UnityEngine.Rendering;

namespace Kickdrive.Spectacle
{
    /// <summary>
    /// Le ballon du match, dessiné pour le jeu (aucun ballon réel ni d'un autre jeu) : six panneaux bombés (cube « gonflé » en
    /// sphère) en trois tons clairs (perle, argent bleuté, argent : chaque coin montre les trois, la rotation se lit sans casser
    /// la lecture d'ensemble), coutures fines et sombres creusées (carte de normales faite par le code), un liseré lumineux blanc
    /// chaud discret le long des coutures et un hexagone en relief au centre des panneaux. Passe 2 (jury : le ballon graphite se
    /// perdait dans les arènes sombres) : c'est l'objet le plus clair de l'image, albédo haut (~0,7 en linéaire sur la perle)
    /// mais sans blanc pur ni émission forte (l'ancienne sphère blanche à 92 % et émissive cramait dans le bloom), lissé moyen,
    /// et une très légère lueur de fond qui l'empêche de tomber au noir dans l'ombre. Rayon 0,5 dans le maillage : l'échelle BR × 2 du stade reste la même.
    /// </summary>
    public sealed partial class Stade3D
    {
        /// <summary>Matériaux fichiers qui ne servent qu'à garder dans le jeu les variantes de shader créées par le code (relief du ballon : _NORMALMAP ; vernis : _CLEARCOAT), donnés par le script de construction.</summary>
        public Material[] Variantes;

        /// <summary>Divisions de chaque panneau (6 × N² × 2 triangles : 3 456 pour N = 24, silhouette ronde même en gros plan).</summary>
        const int BALLON_N = 24;
        /// <summary>Taille d'une case de l'atlas (3 × 2 panneaux).</summary>
        const int BALLON_T = 256;
        static Texture2D texBallon, texBallonNormales, texBallonLueur;
        static Mesh maillageBallon;

        /// <summary>Le ballon (maillage, matériau, textures), rangé sous R ; appelé une fois par la construction du stade.</summary>
        GameObject CreerBallon(Transform R)
        {
            var g = new GameObject("Ballon"); g.layer = COUCHE; g.transform.SetParent(R, false);
            g.transform.localScale = Vector3.one * BR * 2;
            g.AddComponent<MeshFilter>().sharedMesh = MaillageBallon();
            var r = g.AddComponent<MeshRenderer>();
            r.shadowCastingMode = ShadowCastingMode.On;
            TexturesBallon();
            // couleur à 1 : l'albédo est dans la texture (perle 86 %, argent bleuté 76 %, argent 62 %, en sRGB) ; lissé moyen, sans
            // métal ; lueur blanc chaud (liseré des coutures et fond très léger, voir la texture de lueur)
            var m = Mat(Color.white, .55f, 0, new Color(1.05f, .93f, .76f), texBallon);
            m.name = "Ballon";
            m.SetTexture("_EmissionMap", texBallonLueur);
            if (texBallonNormales != null)
            {
                m.SetTexture("_BumpMap", texBallonNormales);
                m.SetFloat("_BumpScale", 1);
                m.EnableKeyword("_NORMALMAP");
            }
            r.sharedMaterial = m;
            return g;
        }

        /// <summary>Point du cube (face, u, v dans [−1, 1]) gonflé en sphère de rayon 0,5 (répartition régulière des sommets).</summary>
        static Vector3 SurBallon(Vector3 p)
        {
            float x2 = p.x * p.x, y2 = p.y * p.y, z2 = p.z * p.z;
            var s = new Vector3(p.x * Mathf.Sqrt(1 - y2 / 2 - z2 / 2 + y2 * z2 / 3),
                                p.y * Mathf.Sqrt(1 - z2 / 2 - x2 / 2 + z2 * x2 / 3),
                                p.z * Mathf.Sqrt(1 - x2 / 2 - y2 / 2 + x2 * y2 / 3));
            return s * .5f;
        }

        /// <summary>Six panneaux, chacun dans sa case de l'atlas 3 × 2 (UV), normales de sphère exactes, tangentes calculées.</summary>
        static Mesh MaillageBallon()
        {
            if (maillageBallon != null) return maillageBallon;
            const int N = BALLON_N;
            // repères des six faces : normale, axe u, axe v (u × v = normale, faces vues de l'extérieur)
            var faces = new[]
            {
                (Vector3.right, Vector3.back, Vector3.up), (Vector3.left, Vector3.forward, Vector3.up),
                (Vector3.up, Vector3.right, Vector3.back), (Vector3.down, Vector3.right, Vector3.forward),
                (Vector3.forward, Vector3.right, Vector3.up), (Vector3.back, Vector3.left, Vector3.up),
            };
            int nv = (N + 1) * (N + 1);
            var v = new Vector3[6 * nv]; var n = new Vector3[v.Length]; var uv = new Vector2[v.Length];
            var t = new int[6 * N * N * 6];
            int it = 0;
            for (int f = 0; f < 6; f++)
            {
                var (nf, au, av) = faces[f];
                // marge d'un demi-texel en bord de case : le filtrage ne prend pas la case voisine
                float c0 = (f % 3) / 3f, r0 = (f / 3) / 2f, mu = .5f / (BALLON_T * 3), mv = .5f / (BALLON_T * 2);
                for (int j = 0; j <= N; j++)
                    for (int i = 0; i <= N; i++)
                    {
                        float a = i / (float)N * 2 - 1, b = j / (float)N * 2 - 1;
                        int k = f * nv + j * (N + 1) + i;
                        v[k] = SurBallon(nf + au * a + av * b);
                        n[k] = v[k].normalized;
                        uv[k] = new Vector2(Mathf.Lerp(c0 + mu, c0 + 1 / 3f - mu, i / (float)N), Mathf.Lerp(r0 + mv, r0 + .5f - mv, j / (float)N));
                    }
                for (int j = 0; j < N; j++)
                    for (int i = 0; i < N; i++)
                    {
                        int k = f * nv + j * (N + 1) + i;
                        // face avant d'Unity : cross(b − a, c − a) vers l'extérieur, ici u × v = normale de la face
                        t[it++] = k; t[it++] = k + 1; t[it++] = k + N + 1;
                        t[it++] = k + 1; t[it++] = k + N + 2; t[it++] = k + N + 1;
                    }
            }
            var m = new Mesh { name = "Ballon" };
            m.vertices = v; m.normals = n; m.uv = uv; m.triangles = t;
            m.RecalculateTangents();
            m.RecalculateBounds();
            m.UploadMeshData(true);
            return maillageBallon = m;
        }

        /// <summary>
        /// Les trois textures de l'atlas (768 × 512) : couleur, normales (coutures creusées, hexagone en relief) et lueur
        /// (liseré fin le long des coutures, en retrait de la gorge). d = distance au bord du panneau en unités de face (0 au bord).
        /// </summary>
        static void TexturesBallon()
        {
            if (texBallon != null) return;
            const int T = BALLON_T, W = T * 3, H = T * 2;
            var col = new Color32[W * H]; var lum = new Color32[W * H]; var nor = new Color32[W * H];
            var haut = new float[W * H];
            const float GORGE = .028f, LISERE = .062f, LARG_LISERE = .01f;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int f = (y / T) * 3 + x / T;
                    // trois tons clairs par paires de faces opposées (±X perle, ±Y argent, ±Z argent bleuté) : chaque coin montre
                    // les trois, la rotation se lit sous tous les angles avec un contraste modéré (le ballon reste un seul objet clair)
                    int ton = f / 2;
                    bool clair = ton != 1;
                    float a = ((x % T) + .5f) / T * 2 - 1, b = ((y % T) + .5f) / T * 2 - 1;
                    float d = 1 - Mathf.Max(Mathf.Abs(a), Mathf.Abs(b));
                    // coin arrondi : là où trois panneaux se rencontrent, la gorge suit un arc plutôt qu'un angle vif
                    float ca = Mathf.Max(0, Mathf.Abs(a) - .8f), cb = Mathf.Max(0, Mathf.Abs(b) - .8f);
                    if (ca > 0 && cb > 0) d = Mathf.Min(d, .2f - Mathf.Sqrt(ca * ca + cb * cb));
                    d = Mathf.Max(0, d);
                    // gorge de la couture (profil en U) et hexagone en relief au centre des panneaux clairs
                    float h = Mathf.SmoothStep(0, 1, d / GORGE);
                    float hex = Hexagone(a, b, .3f);
                    if (clair) h += .35f * Mathf.SmoothStep(.04f, 0, Mathf.Abs(hex)) * .5f;
                    // grain d'accroche : alvéoles hexagonales très fines (relief seul, se fond au loin dans les mipmaps)
                    h -= .05f * Mathf.SmoothStep(.3f, 0, Alveole(a * 14, b * 14)) * Mathf.SmoothStep(GORGE, GORGE * 2, d);
                    haut[y * W + x] = h;
                    // couleur : perle (pas blanc pur), argent, argent bleuté ; couture fine presque noire ; grain léger
                    float bruit = (Hache(x, y) - .5f) * .025f;
                    Color c = ton == 0 ? new Color(.86f, .865f, .88f) : ton == 1 ? new Color(.6f, .62f, .66f) : new Color(.74f, .77f, .82f);
                    if (clair && Mathf.Abs(hex) < .025f) c *= .84f;
                    c = Color.Lerp(new Color(.045f, .05f, .06f), c, Mathf.SmoothStep(.25f, 1, h));
                    c.r += bruit; c.g += bruit; c.b += bruit;
                    col[y * W + x] = c;
                    // liseré : filet lumineux fin, parallèle à la couture, adouci aux bords
                    float l = Mathf.Clamp01(1 - Mathf.Abs(d - LISERE) / LARG_LISERE);
                    // fond : 20 % en sRGB (≈ 3 % en linéaire) de lueur sur les panneaux (pas dans la couture), le ballon ne s'éteint pas dans l'ombre d'une voiture
                    float fond = .2f * Mathf.SmoothStep(GORGE, GORGE * 2, d);
                    byte bl = (byte)(Mathf.Max(l * l * (3 - 2 * l), fond) * 255);
                    lum[y * W + x] = new Color32(bl, bl, bl, 255);
                }
            // normales depuis le relief (différences centrées, sans franchir le bord d'une case)
            const float FORCE = 6f;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int bx0 = x / T * T, by0 = y / T * T;
                    int xg = Mathf.Max(bx0, x - 1), xd = Mathf.Min(bx0 + T - 1, x + 1), yb = Mathf.Max(by0, y - 1), yh = Mathf.Min(by0 + T - 1, y + 1);
                    float dx = (haut[y * W + xd] - haut[y * W + xg]) / Mathf.Max(1, xd - xg);
                    float dy = (haut[yh * W + x] - haut[yb * W + x]) / Mathf.Max(1, yh - yb);
                    var nn = new Vector3(-dx * FORCE, -dy * FORCE, 1).normalized;
                    // format attendu par UnpackNormal d'URP sur PC (x dans l'alpha, y dans le vert ; rouge à 1)
                    nor[y * W + x] = new Color32(255, (byte)((nn.y * .5f + .5f) * 255), (byte)((nn.z * .5f + .5f) * 255), (byte)((nn.x * .5f + .5f) * 255));
                }
            texBallon = new Texture2D(W, H, TextureFormat.RGBA32, true) { name = "Ballon", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            texBallon.SetPixels32(col); texBallon.Apply(true, true);
            texBallonLueur = new Texture2D(W, H, TextureFormat.RGBA32, true) { name = "Ballon lueur", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            texBallonLueur.SetPixels32(lum); texBallonLueur.Apply(true, true);
            texBallonNormales = new Texture2D(W, H, TextureFormat.RGBA32, true, true) { name = "Ballon normales", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            texBallonNormales.SetPixels32(nor); texBallonNormales.Apply(true, true);
        }

        /// <summary>Distance signée (approchée) au contour d'un hexagone de rayon r centré sur le panneau.</summary>
        static float Hexagone(float a, float b, float r)
        {
            a = Mathf.Abs(a); b = Mathf.Abs(b);
            return Mathf.Max(a * .866f + b * .5f, b) - r;
        }

        /// <summary>Distance au centre d'alvéole le plus proche d'un réseau hexagonal (pas de 1).</summary>
        static float Alveole(float x, float y)
        {
            const float SY = 1.7320508f;
            float ax = x - Mathf.Round(x), ay = y - Mathf.Round(y / SY) * SY;
            float bx = x - .5f - Mathf.Round(x - .5f), by = y - SY / 2 - Mathf.Round((y - SY / 2) / SY) * SY;
            return Mathf.Sqrt(Mathf.Min(ax * ax + ay * ay, bx * bx + by * by));
        }

        static float Hache(int x, int y)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263);
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
        }
    }
}
