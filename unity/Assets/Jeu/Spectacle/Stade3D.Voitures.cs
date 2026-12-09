using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Kickdrive.Spectacle
{
    /// <summary>
    /// Les six voitures du match (P25, #431) : modèles FBX faits par script (outils/blender/voitures.py), deux niveaux de détail chacun
    /// (LODGroup), livrée par masques de matériau. Chaque joueur a son modèle : celui de sa voiture de la Concession s'il en a acheté une
    /// (<see cref="ModeleDe"/>, donné par l'écran du match), sinon un modèle tiré de son pseudo (toujours le même d'un match à l'autre).
    /// Masques (Stade3D.Livree, passe 2 « lisibilité ») : Carrosserie = TOUJOURS la couleur du côté (bleu électrique / orange vif),
    /// Club (bandes, toit, aileron) = couleur du club ou du pack P24 (adaptée si elle rappelle le camp adverse), Accent = troisième
    /// couleur (même adaptation), Lueur (filets lumineux, liseré des pneus) et Neon (néons de bas de caisse) = couleur du côté.
    /// Sans modèles (scène ancienne), le modèle unique <see cref="Modele"/>, sinon les voitures en boîtes.
    /// </summary>
    public sealed partial class Stade3D
    {
        /// <summary>Noms des modèles, dans l'ordre de <see cref="Modeles"/> (fichiers Modeles/Voiture_{nom}.fbx).</summary>
        public static readonly string[] MODELES = { "Lame", "Comete", "Grillon", "Bison", "Vortex", "Puce" };
        /// <summary>Modèle de chaque voiture de la Concession (Carriere.VEH : Aster, Bastion, Dart, Spectre).</summary>
        public static readonly int[] DE_CONCESSION = { 1, 3, 0, 2 };

        /// <summary>Les six modèles, donnés par le script de construction de la scène.</summary>
        public GameObject[] Modeles;
        /// <summary>Modèle choisi pour un joueur (par son nom à l'écran) ; −1 = pas de choix, modèle tiré du nom.</summary>
        public Func<string, int> ModeleDe;
        /// <summary>
        /// Matériau de base « vernis » (URP Complex Lit avec le mot-clé _CLEARCOAT), donné par le script de construction pour que la
        /// variante du shader soit dans le jeu. Sans lui, le shader est cherché par son nom (présent dans l'éditeur) ; s'il manque,
        /// les peintures restent en Lit (même rendu qu'avant).
        /// </summary>
        public Material Verni;

        readonly Dictionary<int, GameObject>[] instances = new Dictionary<int, GameObject>[6];
        readonly Transform[][][] rouesDe = new Transform[6][][];
        readonly Material[][] matsVoiture = new Material[6][];
        readonly int[] modeleVu = { -1, -1, -1, -1, -1, -1 };
        readonly string[] nomVu = new string[6];
        readonly Material[] accent = new Material[2];
        readonly Color?[] accentDonne = new Color?[2];
        Material pneuM, janteM, pharesM, feuxM, echapM;
        /// <summary>Matériaux vernis (peinture, bandes, accent, carbone, vitres) : masque et lissé du vernis, repris quand la qualité change.</summary>
        readonly Dictionary<Material, Vector2> vernis = new Dictionary<Material, Vector2>();
        Shader shaderVerni; bool verniCherche;

        bool AvecModeles
        {
            get
            {
                if (Modeles == null) return false;
                for (int k = 0; k < Modeles.Length; k++) if (Modeles[k] != null) return true;
                return false;
            }
        }

        /// <summary>Modèle tiré du pseudo (hachage stable, le même sur toutes les machines).</summary>
        public static int ModeleParNom(string nom, int n)
        {
            if (n <= 0) return 0;
            uint h = 2166136261;
            unchecked { foreach (char ch in nom ?? "") h = (h ^ ch) * 16777619; }
            return (int)(h % (uint)n);
        }

        /// <summary>Troisième couleur de la livrée de chaque côté (accent du pack P24 ou seconde couleur du club) ; null = dérivée de la livrée.</summary>
        public void Accents(Color? a, Color? b)
        {
            accentDonne[0] = a; accentDonne[1] = b;
            for (int t = 0; t < 2; t++) if (livree[t] != null) LivreeAccent(t, livree[t].GetColor("_BaseColor"));
        }

        /// <summary>Accent d'un côté : la couleur donnée, sinon la livrée éclaircie (filets clairs sur la carrosserie).</summary>
        void LivreeAccent(int team, Color club)
        {
            if (accent[team] == null) return;
            var k = accentDonne[team] != null ? LivreeLisible(accentDonne[team].Value, team) : Color.Lerp(club, Color.white, .62f);
            accent[team].SetColor("_BaseColor", k);
        }

        /// <summary>Remplace VoitureModele d'origine : garde les matériaux de la voiture et montre son premier modèle.</summary>
        void VoitureModele(GameObject v, int i, Material corps, Material club, Material clubL, Material noir, Material vitre, Material neon)
        {
            int team = i < 3 ? 0 : 1;
            if (pneuM == null)
            {
                // gomme sombre satinée, alu clair à demi métallique (une jante tout métal reflète l'arène de nuit et s'éteint : la
                // part diffuse garde le contraste jante claire / pneu sombre lisible de loin), diodes froides des phares bien marquées
                pneuM = Mat(new Color32(0x10, 0x10, 0x12, 0xff), .32f, 0);
                janteM = Mat(new Color32(0xd0, 0xd4, 0xdc, 0xff), .78f, .7f);
                pharesM = Mat(Color.white, .5f, 0, new Color(6.2f, 6.4f, 7f));
                feuxM = Mat(new Color(.6f, .02f, .02f), .6f, 0, new Color(4.6f, .18f, .12f));
                echapM = Mat(new Color(1, .5f, .2f), .4f, 0, new Color(3.2f, 1.3f, .35f));
                Qualite.Change += AppliquerVernis;
            }
            // verre fumé réfléchissant : distinct du noir des garnitures (plus clair, bleuté, miroir), les reflets du stade y glissent
            vitre.SetColor("_BaseColor", new Color(.07f, .1f, .15f)); vitre.SetFloat("_Smoothness", .97f); vitre.SetFloat("_Metallic", .45f);
            vitre.SetColor("_EmissionColor", new Color(.03f, .05f, .09f));
            if (accent[team] == null) { accent[team] = Mat(new Color(.85f, .87f, .9f), .6f, .3f); LivreeAccent(team, club.GetColor("_BaseColor")); }
            // carbone sergé (texture en UV métriques des modèles) sous un vernis : lisse, un peu métallique, la trame accroche la lumière
            var carbone = Mat(new Color32(0x2a, 0x2d, 0x34, 0xff), .82f, .4f, null, TextureCarbone());
            carbone.SetTextureScale("_BaseMap", new Vector2(CARBONE, CARBONE));
            matsVoiture[i] = new[] { corps, club, clubL, noir, vitre, neon, accent[team], carbone };
            // vernis : épais et miroir sur la peinture, plus fin sur les bandes et le carbone, une couche sur les vitres
            Vernir(corps, 1f, .94f); Vernir(club, .8f, .9f); Vernir(accent[team], .8f, .9f); Vernir(carbone, .9f, .9f); Vernir(vitre, 1f, .97f);
            instances[i] = new Dictionary<int, GameObject>();
            rouesDe[i] = new Transform[MODELES.Length + 1][];
            voitures[i] = v.transform;
            axeRoue = Vector3.left;   // les modèles sont retournés (voir Instancier) : leur axe x local pointe vers la gauche de la voiture
            // chaque place montre d'abord un modèle différent : les six sont chargés (et leurs maillages envoyés) dès la construction
            ChoisirModele(i, AvecModeles ? i % Modeles.Length : -1);
        }

        /// <summary>Le nom d'une voiture a changé (nouveau match, remplaçant) : elle prend le modèle de son joueur.</summary>
        void MajModele(int i, Lecture.Voiture c)
        {
            if (instances[i] == null || c.nom == nomVu[i]) return;
            nomVu[i] = c.nom;
            if (!AvecModeles) return;
            int m = ModeleDe != null && !string.IsNullOrEmpty(c.nom) ? ModeleDe(c.nom) : -1;
            if (m < 0 || m >= Modeles.Length || Modeles[m] == null) m = string.IsNullOrEmpty(c.nom) ? i % Modeles.Length : ModeleParNom(c.nom, Modeles.Length);
            ChoisirModele(i, m);
        }

        /// <summary>Montre le modèle m sur la voiture i (−1 : le modèle unique d'avant) ; les autres restent cachés, prêts à resservir.</summary>
        void ChoisirModele(int i, int m)
        {
            var prefab = m >= 0 && Modeles != null && m < Modeles.Length ? Modeles[m] : Modele;
            if (prefab == null && Modeles != null) for (int k = 0; k < Modeles.Length && prefab == null; k++) prefab = Modeles[k];
            if (prefab == null) return;
            if (modeleVu[i] == m && instances[i].ContainsKey(m)) return;
            foreach (var kv in instances[i]) kv.Value.SetActive(kv.Key == m);
            if (!instances[i].TryGetValue(m, out var g))
            {
                g = Instancier(i, prefab);
                instances[i][m] = g;
                rouesDe[i][m + 1] = Roues(g);
            }
            g.SetActive(true);
            modeleVu[i] = m;
            roues[i] = rouesDe[i][m + 1];
            PlacerFlammes(i, g);
        }

        GameObject Instancier(int i, GameObject prefab)
        {
            var v = voitures[i];
            var m = Instantiate(prefab, v, false);
            m.transform.localRotation = Quaternion.Euler(0, 180, 0);   // l'avant des modèles Blender est vers -Z une fois importé
            m.name = "Modèle " + prefab.name;
            var mv = matsVoiture[i];
            foreach (var t in m.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = COUCHE;
            var lod0 = new List<Renderer>(); var lod1 = new List<Renderer>();
            foreach (var rd in m.GetComponentsInChildren<MeshRenderer>(true))
            {
                var ms = rd.sharedMaterials;
                for (int k = 0; k < ms.Length; k++) ms[k] = Masque(ms[k] != null ? ms[k].name : "", mv);
                rd.sharedMaterials = ms;
                bool bas = rd.name.EndsWith("_LOD1", StringComparison.Ordinal);
                rd.shadowCastingMode = bas ? ShadowCastingMode.Off : ShadowCastingMode.On;
                (bas ? lod1 : lod0).Add(rd);
            }
            // deux niveaux de détail : le détaillé de près, le léger dans la vue de diffusion lointaine (jamais caché)
            if (lod1.Count > 0)
            {
                var lg = m.GetComponent<LODGroup>(); if (lg == null) lg = m.AddComponent<LODGroup>();
                float seuil = Qualite.Niveau == Qualite.Haut ? .05f : Qualite.Niveau == Qualite.Moyen ? .08f : .14f;
                lg.SetLODs(new[] { new LOD(seuil, lod0.ToArray()), new LOD(0.0001f, lod1.ToArray()) });
                lg.RecalculateBounds();
            }
            return m;
        }

        /// <summary>Matériau du stade pour un masque du modèle (nom du matériau Blender).</summary>
        Material Masque(string n, Material[] mv)
        {
            // mv : corps, club, clubL, noir, vitre, neon, accent, carbone
            if (n.StartsWith("Carrosserie", StringComparison.Ordinal)) return mv[0];
            if (n.StartsWith("Club", StringComparison.Ordinal)) return mv[1];
            if (n.StartsWith("Lueur", StringComparison.Ordinal)) return mv[2];
            if (n.StartsWith("Vitre", StringComparison.Ordinal)) return mv[4];
            if (n.StartsWith("Neon", StringComparison.Ordinal)) return mv[5];
            if (n.StartsWith("Accent", StringComparison.Ordinal)) return mv[6];
            if (n.StartsWith("Carbone", StringComparison.Ordinal)) return mv[7];
            if (n.StartsWith("Phares", StringComparison.Ordinal)) return pharesM;
            if (n.StartsWith("Feux", StringComparison.Ordinal)) return feuxM;
            if (n.StartsWith("Pneu", StringComparison.Ordinal)) return pneuM;
            if (n.StartsWith("Jante", StringComparison.Ordinal)) return janteM;
            if (n.StartsWith("Echappement", StringComparison.Ordinal)) return echapM;
            return mv[3];
        }

        /// <summary>Ajoute un matériau au vernis (clear coat de Complex Lit) et l'applique selon la qualité.</summary>
        void Vernir(Material m, float masque, float lisse)
        {
            if (m == null) return;
            vernis[m] = new Vector2(masque, lisse);
            AppliquerVernis(m, vernis[m]);
        }

        void AppliquerVernis() { foreach (var kv in vernis) AppliquerVernis(kv.Key, kv.Value); }

        /// <summary>
        /// Vernis en qualité Moyen et Haut (Complex Lit, rendu en forward : une deuxième couche de reflet nette par-dessus la
        /// peinture métallisée) ; en Bas, ou sans le shader, retour au Lit d'origine (aucun coût en plus sur un GPU intégré).
        /// Les propriétés communes (couleur, texture, métal, lissé, émission) passent d'un shader à l'autre.
        /// </summary>
        void AppliquerVernis(Material m, Vector2 v)
        {
            if (m == null || Lit == null) return;
            if (!verniCherche)
            {
                verniCherche = true;
                shaderVerni = Verni != null ? Verni.shader : Shader.Find("Universal Render Pipeline/Complex Lit");
                if (shaderVerni != null && !shaderVerni.isSupported) shaderVerni = null;
            }
            bool avec = shaderVerni != null && Qualite.Niveau != Qualite.Bas;
            var voulu = avec ? shaderVerni : Lit.shader;
            if (m.shader != voulu) m.shader = voulu;
            m.EnableKeyword("_EMISSION");
            if (avec)
            {
                m.EnableKeyword("_CLEARCOAT");
                m.SetFloat("_ClearCoat", 1);
                m.SetFloat("_ClearCoatMask", v.x);
                m.SetFloat("_ClearCoatSmoothness", v.y);
            }
            else m.DisableKeyword("_CLEARCOAT");
        }

        static Transform[] Roues(GameObject g)
        {
            var rs = new List<Transform>();
            foreach (var t in g.GetComponentsInChildren<Transform>(true)) if (t.name.StartsWith("Roue", StringComparison.Ordinal)) rs.Add(t);
            return rs.ToArray();
        }
    }
}
