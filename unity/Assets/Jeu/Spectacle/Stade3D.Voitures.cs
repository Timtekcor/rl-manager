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
    /// Masques (Stade3D.Livree, passes 2 et 3 « lisibilité ») : Carrosserie = TOUJOURS la couleur du côté (bleu électrique / orange
    /// franc) ; Club (bandes, toit, aileron) et Accent = un neutre (perle, graphite, noir) ou une nuance de la couleur du côté, tirés
    /// de la couleur du club ou du pack P24 (<see cref="LivreeNeutre"/> : jamais de seconde couleur concurrente, plus de bandes vertes
    /// sur une voiture orange) ; Ecusson (écusson du toit, filet de l'aileron, petits) = la couleur propre du club ; Lueur (filets
    /// lumineux, liseré des pneus) et Neon (néons de bas de caisse) = couleur du côté.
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
        /// <summary>Écusson et filet de chaque côté : la couleur propre du club, en petit (null : pas de club, un neutre clair).</summary>
        readonly Material[] ecusson = new Material[2];
        readonly Color?[] clubVu = new Color?[2];
        static readonly Color PERLE = new Color(.84f, .85f, .88f), GRAPHITE = new Color(.2f, .21f, .24f), NOIR_SATINE = new Color(.06f, .065f, .075f);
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

        /// <summary>
        /// Accent et écusson d'un côté. L'accent suit la règle de la livrée (neutre ou nuance du côté) et contraste avec le masque Club :
        /// la couleur donnée (pack P24, seconde couleur du club) neutralisée, ou le neutre opposé au Club (perle sur graphite, graphite
        /// sur perle). L'écusson prend la couleur du club (lisible : jamais la teinte du camp adverse), avec une petite lueur.
        /// </summary>
        void LivreeAccent(int team, Color club)
        {
            float lc = Luminance(club);
            if (accent[team] != null)
            {
                var k = accentDonne[team] != null ? LivreeNeutre(accentDonne[team].Value, PEINTURE[team]) : lc > .4f ? GRAPHITE : PERLE;
                // accent trop proche du Club : le neutre opposé, pour que les deux masques se lisent
                if (Mathf.Abs(Luminance(k) - lc) < .2f) k = lc > .4f ? GRAPHITE : PERLE;
                accent[team].SetColor("_BaseColor", k);
            }
            if (ecusson[team] != null)
            {
                var e = clubVu[team] ?? PERLE;
                ecusson[team].SetColor("_BaseColor", e);
                ecusson[team].SetColor("_EmissionColor", (e.linear * .3f).gamma);
            }
        }

        static float Luminance(Color c) => .2126f * c.r + .7152f * c.g + .0722f * c.b;

        /// <summary>
        /// Règle de la livrée (passe 3) : la couleur secondaire d'une voiture (masques Club et Accent) ne peut être qu'un neutre ou une
        /// nuance de sa carrosserie, jamais une couleur concurrente. Un club neutre garde son neutre (perle, graphite, noir satiné) ; un
        /// club de la teinte de la carrosserie donne une nuance de celle-ci (claire sur une teinte chaude : abricot pâle sur l'orange ;
        /// foncée sur une teinte froide : marine sur le bleu) ; tout autre club donne perle (club clair) ou graphite (club foncé).
        /// </summary>
        public static Color LivreeNeutre(Color club, Color carro)
        {
            Color.RGBToHSV(club, out var h, out var s, out _);
            Color.RGBToHSV(carro, out var hc, out var sc, out var vc);
            float l = Luminance(club);
            if (s < .22f) return l > .6f ? PERLE : l > .14f ? GRAPHITE : NOIR_SATINE;
            if (sc > .3f && Mathf.Abs(Mathf.DeltaAngle(h * 360, hc * 360)) < 30)
            {
                bool chaude = hc * 360 < 75 || hc * 360 > 330;
                return chaude ? Color.HSVToRGB(hc, sc * .32f, 1) : Color.HSVToRGB(hc, Mathf.Min(1, sc * .95f), Mathf.Min(vc, 1) * .3f);
            }
            return l > .45f ? PERLE : GRAPHITE;
        }

        /// <summary>Pose une peinture : albédo, métal, lissé, et une lueur propre (part <paramref name="lueur"/> de l'albédo, en linéaire).</summary>
        static void Peindre(Material m, Color c, float metal, float lisse, float lueur)
        {
            if (m == null) return;
            m.SetColor("_BaseColor", c);
            m.SetColor("_EmissionColor", (c.linear * lueur).gamma);
            m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", lisse);
        }

        /// <summary>
        /// Peinture corrigée de l'étalonnage de l'arène affichée : le filtre de couleur et la balance des blancs (température) de la
        /// régie sont compensés à l'avance sur l'albédo, pour que l'orange et le bleu sortent pareils dans les trois arènes (le studio
        /// magenta et froid tirait le bleu vers le violet et l'orange vers le rouge). Sans arène : la couleur telle quelle.
        /// </summary>
        Color PeintureCompensee(Color c)
        {
            if (decor == null) return c;
            var l = c.linear; var f = decor.Filtre;
            // température : environ ±0,25 % par point sur le rouge et le bleu (positive = plus chaud), compensée à l'opposé
            float t = decor.Temperature * .0025f;
            l.r /= Mathf.Max(.5f, f.r) * (1 + t); l.g /= Mathf.Max(.5f, f.g); l.b /= Mathf.Max(.5f, f.b) * (1 - t);
            float mx = Mathf.Max(l.r, Mathf.Max(l.g, l.b));
            if (mx > 1) { l.r /= mx; l.g /= mx; l.b /= mx; }
            return l.gamma;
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
            if (accent[team] == null) accent[team] = Mat(PERLE, .6f, .3f);
            if (ecusson[team] == null) ecusson[team] = Mat(PERLE, .8f, .2f);
            LivreeAccent(team, club.GetColor("_BaseColor"));
            // carbone sergé (texture en UV métriques des modèles) sous un vernis : lisse, un peu métallique, la trame accroche la lumière
            var carbone = Mat(new Color32(0x2a, 0x2d, 0x34, 0xff), .82f, .4f, null, TextureCarbone());
            carbone.SetTextureScale("_BaseMap", new Vector2(CARBONE, CARBONE));
            // passe 4 : carbone photographié (Fabric004 : trame, relief et lissé) s'il est là, tuiles de 16 cm ; sinon la trame faite par le code
            PoserMatiere(carbone, Carbone, .82f, new Vector2(6, 6));
            matsVoiture[i] = new[] { corps, club, clubL, noir, vitre, neon, accent[team], carbone, ecusson[team] };
            // vernis : épais et miroir sur la peinture, plus fin sur les bandes et le carbone, une couche sur les vitres
            Vernir(corps, 1f, .94f); Vernir(club, .8f, .9f); Vernir(accent[team], .8f, .9f); Vernir(ecusson[team], .8f, .9f); Vernir(carbone, .9f, .9f); Vernir(vitre, 1f, .97f);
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
            Sportive(v, m);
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

        /// <summary>Échelle du modèle (passe AAA 5, jury n°4 : « voitures jouets ») : un peu plus grandes que le gabarit du FBX.</summary>
        const float ECHELLE_VOITURE = 1.08f;
        /// <summary>Roues : diamètre (+6 %) et voie (+5 %) ; caisse abaissée de 2,5 cm (repère de la voiture, mètres).</summary>
        const float ROUE_K = 1.06f, VOIE_K = 1.05f, CAISSE_BAS = .025f;

        /// <summary>
        /// Assise « sport » sans refaire les FBX (présentation seulement) : modèle un peu agrandi, roues plus grandes (le centre monte
        /// d'autant : le pneu touche toujours le sol) et plus écartées, caisse un peu plus basse. Tout se fait dans le repère de la
        /// voiture (x à droite, y en haut), quel que soit l'axe d'import du FBX ; une seule fois par instance.
        /// </summary>
        static void Sportive(Transform v, GameObject m)
        {
            m.transform.localScale = m.transform.localScale * ECHELLE_VOITURE;
            foreach (var t in m.GetComponentsInChildren<Transform>(true))
            {
                if (t == m.transform) continue;
                if (t.name.StartsWith("Roue", StringComparison.Ordinal))
                {
                    var p = v.InverseTransformPoint(t.position);
                    // centre de la roue à hauteur de son rayon : le rayon grandit, le centre monte d'autant
                    if (p.y > .05f && p.y < 1.5f) p.y *= ROUE_K;
                    p.x *= VOIE_K;
                    t.position = v.TransformPoint(p);
                    t.localScale = t.localScale * ROUE_K;
                }
                else if (t.name.StartsWith("Carrosserie", StringComparison.Ordinal))
                    t.position -= v.up * CAISSE_BAS;
            }
        }

        /// <summary>Matériau du stade pour un masque du modèle (nom du matériau Blender).</summary>
        Material Masque(string n, Material[] mv)
        {
            // mv : corps, club, clubL, noir, vitre, neon, accent, carbone, écusson
            if (n.StartsWith("Carrosserie", StringComparison.Ordinal)) return mv[0];
            if (n.StartsWith("Club", StringComparison.Ordinal)) return mv[1];
            if (n.StartsWith("Lueur", StringComparison.Ordinal)) return mv[2];
            if (n.StartsWith("Vitre", StringComparison.Ordinal)) return mv[4];
            if (n.StartsWith("Neon", StringComparison.Ordinal)) return mv[5];
            if (n.StartsWith("Accent", StringComparison.Ordinal)) return mv[6];
            if (n.StartsWith("Carbone", StringComparison.Ordinal)) return mv[7];
            if (n.StartsWith("Ecusson", StringComparison.Ordinal)) return mv[8];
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
            MotsMatiere(m);   // passe 4 : mots-clés des matières CC0 (carbone) repris après le changement de shader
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
