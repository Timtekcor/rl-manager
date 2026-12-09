using System;
using System.Collections.Generic;
using Kickdrive.Coeur.Carriere;
using UnityEngine;
using UnityEngine.Rendering;

namespace Kickdrive.Spectacle
{
    /// <summary>
    /// Passe 4 (look-dev) : matières photographiées CC0 (Poly Haven, ambientCG ; crédits dans Resources/Licences/CC0-Textures.txt)
    /// posées sur le stade construit par le code. Fichiers sous Assets/Jeu/Textures/CC0, préparés par outils/textures/preparer.py
    /// (albédos neutres de moyenne 0,5 en linéaire : la teinte réglée de chaque pièce est gardée, la texture n'apporte que la
    /// matière ; carte « métal + lissé » d'URP, R = métal, A = lissé), réglages d'import par ImportCC0.cs, champs remplis par
    /// Construire.cs.
    /// - Pelouse : albédo et normales de détail Grass005 (URP Lit, _DETAIL_MULX2) en tuiles de 1,5 m, masque de détail calculé ici :
    ///   variation à grande échelle (la répétition disparaît) et détail effacé sur les lignes peintes (elles restent nettes).
    /// - Décor : béton (escaliers, vomitoires, parvis), métal peint (salle, caissons, cadres), galvanisé (charpentes, mâts),
    ///   tôle perforée (dessous du toit du dôme), dalles de caoutchouc (sol du studio), carbone (pièces des voitures). UV en mètres
    ///   par projection sur la face dominante (les maillages du décor n'ont pas d'UV utiles) et tangentes calculées.
    /// - Reflets : HDRI en cubemaps (Arenes.cs, AppliquerRendu) ; vitrine : studio photo dans une sonde à elle.
    /// Sans les fichiers (scène ancienne), tout reste comme avant (matériaux faits par le code).
    /// Qualité Bas : sans cartes de relief (normales), textures à demi-résolution (groupe de mipmaps « CC0 », Qualite.cs).
    /// </summary>
    public sealed partial class Stade3D
    {
        /// <summary>Une matière CC0 : albédo neutre, normales (OpenGL), métal + lissé (R, A).</summary>
        [Serializable]
        public sealed class MatiereCC0
        {
            public Texture2D Couleur, Normales, MetalLisse;
            public bool Prete => Couleur != null;
        }

        /// <summary>Matières CC0 du décor et des voitures (Construire.cs) ; vides : matériaux faits par le code.</summary>
        public MatiereCC0 Beton, Peint, Galva, Perfore, Caoutchouc, Carbone;
        /// <summary>Pelouse : albédo de détail (linéaire, moyenne 0,5) et normales de détail Grass005.</summary>
        public Texture2D GazonDetail, GazonNormales;
        /// <summary>HDRI en cubemaps de reflets : dôme (cirque désaturé), plein air (toit au crépuscule), studio et vitrine (studio photo).</summary>
        public Cubemap CielFinale, CielPleinAir, CielStudio;

        static readonly int ID_BUMP = Shader.PropertyToID("_BumpMap"), ID_MG = Shader.PropertyToID("_MetallicGlossMap"),
            ID_LISSE = Shader.PropertyToID("_Smoothness"), ID_METAL = Shader.PropertyToID("_Metallic");
        /// <summary>Lissé moyen des cartes « métal + lissé » (ramenées à 1 au 99e centile) : le lissé voulu est divisé par lui.</summary>
        const float LISSE_MOY = .88f;
        /// <summary>Taille d'une tuile de la pelouse de détail (m).</summary>
        const float TUILE_GAZON = 1.5f;

        /// <summary>Matériaux CC0 avec relief : normales coupées en Bas.</summary>
        readonly List<Material> matieresRelief = new List<Material>();
        bool matieresBranchees;
        Texture2D masqueGazon;

        void BrancherMatieres()
        {
            if (matieresBranchees) return;
            matieresBranchees = true;
            Qualite.Change += QualiteMatieres;
        }

        /// <summary>
        /// Teinte de matériau qui garde la couleur réglée d'une pièce sous un albédo de moyenne 0,5 (linéaire) : ×2 en linéaire,
        /// bornée à 1 (une couleur très claire perd un peu de clarté).
        /// </summary>
        static Color Teinte(Color voulu)
        {
            var l = voulu.linear;
            l = new Color(Mathf.Min(1, l.r * 2), Mathf.Min(1, l.g * 2), Mathf.Min(1, l.b * 2), voulu.a);
            return l.gamma;
        }

        /// <summary>
        /// Pose une matière CC0 sur un matériau du stade : albédo (teinte gardée), normales, métal + lissé (lissé voulu ≈ lissé moyen),
        /// échelle des UV. Faux (et rien ne change) si la matière manque.
        /// </summary>
        bool PoserMatiere(Material m, MatiereCC0 mat, float lisse, Vector2 echelle)
        {
            if (m == null || mat == null || !mat.Prete) return false;
            BrancherMatieres();
            m.SetColor(ID_BASE, Teinte(m.GetColor(ID_BASE)));
            m.SetTexture(ID_MAP, mat.Couleur);
            m.SetTextureScale(ID_MAP, echelle);
            if (mat.MetalLisse != null)
            {
                m.SetTexture(ID_MG, mat.MetalLisse);
                m.EnableKeyword("_METALLICSPECGLOSSMAP");
                m.SetFloat(ID_LISSE, Mathf.Clamp01(lisse / LISSE_MOY));
            }
            else m.SetFloat(ID_LISSE, lisse);
            if (mat.Normales != null)
            {
                m.SetTexture(ID_BUMP, mat.Normales); m.SetFloat("_BumpScale", 1);
                if (!matieresRelief.Contains(m)) matieresRelief.Add(m);
                if (Qualite.Niveau != Qualite.Bas) m.EnableKeyword("_NORMALMAP"); else m.DisableKeyword("_NORMALMAP");
            }
            return true;
        }

        /// <summary>
        /// Habille une pièce du décor (maillage fait par le code, UV sans usage) d'une matière CC0 : UV refaits en mètres par
        /// projection sur la face dominante (tuile de <paramref name="tuile"/> m), tangentes, matériau. Sans la matière : rien.
        /// </summary>
        GameObject Habiller(GameObject g, MatiereCC0 mat, float lisse, float tuile)
        {
            if (g == null || mat == null || !mat.Prete) return g;
            var r = g.GetComponent<MeshRenderer>(); var mf = g.GetComponent<MeshFilter>();
            if (r == null || mf == null || mf.sharedMesh == null) return g;
            if (!PoserMatiere(r.sharedMaterial, mat, lisse, Vector2.one / Mathf.Max(.05f, tuile))) return g;
            UvMetres(mf.sharedMesh);
            return g;
        }

        /// <summary>UV en mètres par projection sur la face dominante de chaque sommet (comme les voitures, outils/blender) et tangentes.</summary>
        static void UvMetres(Mesh m)
        {
            var v = m.vertices; var n = m.normals;
            if (n == null || n.Length != v.Length) { m.RecalculateNormals(); n = m.normals; }
            var uv = new Vector2[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                var a = new Vector3(Mathf.Abs(n[i].x), Mathf.Abs(n[i].y), Mathf.Abs(n[i].z));
                uv[i] = a.y >= a.x && a.y >= a.z ? new Vector2(v[i].x, v[i].z) : a.x >= a.z ? new Vector2(v[i].z, v[i].y) : new Vector2(v[i].x, v[i].y);
            }
            m.uv = uv;
            m.RecalculateTangents();
        }

        /// <summary>Normales des matières CC0 en Moyen et Haut seulement (Bas : albédo et lissé, aucun échantillon de plus).</summary>
        void QualiteMatieres()
        {
            bool relief = Qualite.Niveau != Qualite.Bas;
            foreach (var m in matieresRelief)
            {
                if (m == null) continue;
                if (relief) m.EnableKeyword("_NORMALMAP"); else m.DisableKeyword("_NORMALMAP");
                if (m.GetTexture(ID_MG) != null) m.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
        }

        /// <summary>Remet les mots-clés d'un matériau CC0 d'après ses textures et la qualité (après un changement de shader).</summary>
        void MotsMatiere(Material m)
        {
            if (m == null || !matieresBranchees) return;
            if (m.HasProperty(ID_MG) && m.GetTexture(ID_MG) != null) m.EnableKeyword("_METALLICSPECGLOSSMAP");
            if (matieresRelief.Contains(m))
            {
                if (Qualite.Niveau != Qualite.Bas) m.EnableKeyword("_NORMALMAP"); else m.DisableKeyword("_NORMALMAP");
            }
        }

        /* ---------- pelouse ---------- */

        /// <summary>
        /// Détail photographique de la pelouse (Grass005) sur le gazon dessiné par le code : albédo de détail (×2, moyenne 1 : la
        /// couleur et les bandes de tonte ne changent pas), normales de détail en Moyen et Haut (avec le relief du gazon), tuiles de
        /// 1,5 m. Le masque (alpha) module le détail à grande échelle (taches de 8 à 30 m) et l'efface sur les lignes peintes.
        /// </summary>
        void MatiereGazon()
        {
            if (gazonMat == null || GazonDetail == null) return;
            BrancherMatieres();
            gazonMat.SetTexture("_DetailAlbedoMap", GazonDetail);
            gazonMat.SetFloat("_DetailAlbedoMapScale", 1);
            gazonMat.SetTextureScale("_DetailAlbedoMap", new Vector2(2 * FX / TUILE_GAZON, 2 * FZ / TUILE_GAZON));
            if (GazonNormales != null) { gazonMat.SetTexture("_DetailNormalMap", GazonNormales); gazonMat.SetFloat("_DetailNormalMapScale", .6f); }
            if (masqueGazon == null) masqueGazon = MasqueGazon(gazonLignes);
            if (masqueGazon != null) gazonMat.SetTexture("_DetailMask", masqueGazon);
            gazonMat.EnableKeyword("_DETAIL_MULX2");
        }

        /// <summary>
        /// Masque de détail de la pelouse (1024 × 820, alpha) : bruit lent (0,45 à 1) qui casse la répétition des tuiles, ×
        /// (1 − 0,9 × ligne peinte, prise au maximum sur 2 × 2 texels du gazon). Sans les lignes : le bruit seul.
        /// </summary>
        static Texture2D MasqueGazon(byte[] lignes)
        {
            const int W = GAZON_W / 2, H = GAZON_H / 2;
            var px = new byte[W * H];
            bool avec = lignes != null && lignes.Length == GAZON_W * GAZON_H;
            for (int y = 0; y < H; y++)
            {
                float my = y * 2 * FZ / H;   // mètres
                for (int x = 0; x < W; x++)
                {
                    float mx = x * 2 * FX / W;
                    float n = Mathf.PerlinNoise(mx / 26f + 3.1f, my / 26f + 7.7f) * .65f + Mathf.PerlinNoise(mx / 9f + 11.3f, my / 9f + 1.9f) * .35f;
                    float k = Mathf.Lerp(.45f, 1f, Mathf.SmoothStep(.25f, .75f, n));
                    if (avec)
                    {
                        int i0 = y * 2 * GAZON_W + x * 2;
                        int l = Mathf.Max(Mathf.Max(lignes[i0], lignes[i0 + 1]), Mathf.Max(lignes[i0 + GAZON_W], lignes[i0 + GAZON_W + 1]));
                        k *= 1 - .9f * l / 255f;
                    }
                    px[y * W + x] = (byte)Mathf.Clamp(Mathf.RoundToInt(k * 255), 0, 255);
                }
            }
            var t = new Texture2D(W, H, TextureFormat.Alpha8, true, true) { name = "Gazon masque de détail", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 8 };
            t.SetPixelData(px, 0); t.Apply(true, true);
            return t;
        }

        /// <summary>Teinte de la pelouse selon l'arène (léger : l'étalonnage de chaque arène fait le reste).</summary>
        void TeinteGazon(string cle)
        {
            if (gazonMat == null || GazonDetail == null) return;
            var c = cle == Arenes.PleinAir ? new Color(1f, .97f, .88f) : cle == Arenes.Finale ? new Color(.97f, 1f, .97f) : new Color(.96f, .97f, 1f);
            gazonMat.SetColor(ID_BASE, c);
        }

        /* ---------- reflets : HDRI ---------- */

        ReflectionProbe sondeVitrine;

        /// <summary>
        /// Vitrine : sonde à elle (cubemap du studio photo, au-dessus de la sonde du stade par son importance) autour des deux voitures :
        /// les carrosseries reflètent des boîtes à lumière de studio, comme une présentation de voiture. Éteinte pendant les matchs.
        /// </summary>
        void SondeVitrine(bool on)
        {
            if (on && sondeVitrine == null && CielStudio != null && racine != null)
            {
                var g = new GameObject("Sonde de la vitrine"); g.layer = COUCHE; g.transform.SetParent(racine.transform, false);
                g.transform.localPosition = new Vector3(0, 3, 0);
                sondeVitrine = g.AddComponent<ReflectionProbe>();
                sondeVitrine.mode = ReflectionProbeMode.Custom; sondeVitrine.customBakedTexture = CielStudio;
                sondeVitrine.size = new Vector3(36, 14, 30); sondeVitrine.boxProjection = false;
                sondeVitrine.importance = 3; sondeVitrine.blendDistance = 4; sondeVitrine.intensity = 2.6f;
            }
            if (sondeVitrine != null) sondeVitrine.enabled = on;
        }
    }
}
