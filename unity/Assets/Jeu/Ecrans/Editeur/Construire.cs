using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace Kickdrive.Ecrans.Editeur
{
    /// <summary>
    /// Construit la scène du jeu et le .exe Windows, depuis le menu Kickdrive ou en ligne de commande :
    ///   Unity.exe -batchmode -quit -projectPath unity -executeMethod Kickdrive.Ecrans.Editeur.Construire.Scene
    ///   Unity.exe -batchmode -quit -projectPath unity -executeMethod Kickdrive.Ecrans.Editeur.Construire.Windows
    /// La scène est faite par ce script (et non à la main) pour rester identique chez tout le monde et relisible dans une PR.
    /// </summary>
    public static class Construire
    {
        const string THEME = "Assets/Jeu/Ecrans/Theme/Kickdrive.tss", USS = "Assets/Jeu/Ecrans/Theme/Kickdrive.uss",
            PANNEAU = "Assets/Jeu/Ecrans/Kickdrive.PanelSettings.asset", SCENE = "Assets/Scenes/Jeu.unity", EXE = "Builds/Windows/KickdriveManager.exe";

        [MenuItem("Kickdrive/Créer la scène du jeu")]
        public static void Scene()
        {
            if (!File.Exists(THEME))
            {
                File.WriteAllText(THEME, "@import url(\"unity-theme://default\");\n@import url(\"Kickdrive.uss\");\n");
                AssetDatabase.ImportAsset(THEME);
            }
            var theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(THEME);
            var ps = AssetDatabase.LoadAssetAtPath<PanelSettings>(PANNEAU);
            if (ps == null) { ps = ScriptableObject.CreateInstance<PanelSettings>(); AssetDatabase.CreateAsset(ps, PANNEAU); }
            ps.themeStyleSheet = theme;
            ps.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            ps.referenceResolution = new Vector2Int(1920, 1080);
            ps.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            ps.match = 0.5f;
            ps.clearColor = true;
            ps.colorClearValue = new Color32(0x08, 0x0b, 0x11, 0xff);
            EditorUtility.SetDirty(ps);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = new GameObject("Caméra").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color32(0x08, 0x0b, 0x11, 0xff);
            cam.cullingMask = ~(1 << Spectacle.Stade3D.COUCHE);
            // stade du match (U4b) : il se construit au premier match ; ses matériaux de base sont des fichiers pour que leurs shaders soient dans le jeu
            var stade = new GameObject("Stade 3D").AddComponent<Spectacle.Stade3D>();
            stade.Lit = Materiau("Lit", "Universal Render Pipeline/Lit", m => { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; });
            stade.Transparent = Materiau("Transparent", "Universal Render Pipeline/Particles/Unlit", m => Melange(m, 0, UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            stade.Additif = Materiau("Additif", "Universal Render Pipeline/Particles/Unlit", m => Melange(m, 2, UnityEngine.Rendering.BlendMode.One));
            // P25 finition : vernis des voitures (Complex Lit, _CLEARCOAT) et relief du ballon (_NORMALMAP) ; sans matériau fichier, ces variantes seraient retirées du jeu
            stade.Verni = Materiau("Verni", "Universal Render Pipeline/Complex Lit", m => { m.EnableKeyword("_CLEARCOAT"); m.EnableKeyword("_EMISSION"); m.SetFloat("_ClearCoat", 1); m.SetFloat("_ClearCoatMask", 1); m.SetColor("_EmissionColor", Color.black); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; });
            // passe 4 : matières CC0 du stade (Assets/Jeu/Textures/CC0, réglages d'import par ImportCC0.cs) et HDRI des reflets
            ImportCC0.Preparer();
            stade.Beton = MatiereCC0("concrete_floor_worn_001", "beton"); stade.Peint = MatiereCC0("blue_metal_plate", "peint");
            stade.Galva = MatiereCC0("SheetMetal002", "galva"); stade.Perfore = MatiereCC0("SheetMetal002", "perfore");
            stade.Caoutchouc = MatiereCC0("rubber_tiles", "caoutchouc"); stade.Carbone = MatiereCC0("Fabric004", "carbone");
            stade.GazonDetail = AssetDatabase.LoadAssetAtPath<Texture2D>(CC0 + "Grass005/Grass005_detail.jpg");
            stade.GazonNormales = AssetDatabase.LoadAssetAtPath<Texture2D>(CC0 + "Grass005/Grass005_nor_gl.jpg");
            stade.CielFinale = AssetDatabase.LoadAssetAtPath<Cubemap>(CC0 + "circus_arena/circus_arena_1k.hdr");
            stade.CielPleinAir = AssetDatabase.LoadAssetAtPath<Cubemap>(CC0 + "rooftop_night/rooftop_night_1k.hdr");
            stade.CielStudio = AssetDatabase.LoadAssetAtPath<Cubemap>(CC0 + "studio_kontrast_04/studio_kontrast_04_1k.hdr");
            // variantes de shader des matières CC0 (mêmes mots-clés que les matériaux faits au jeu, Stade3D.Matieres.cs) : relief en
            // Moyen et Haut, sans relief en Bas ; pelouse de détail ; carbone verni. Textures posées pour que les mots-clés tiennent.
            var b = stade.Beton; var c = stade.Carbone;
            stade.Variantes = new[] { stade.Verni, Materiau("LitRelief", "Universal Render Pipeline/Lit", m => { m.EnableKeyword("_NORMALMAP"); m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; }),
                Materiau("LitMatiere", "Universal Render Pipeline/Lit", m => Variante(m, b.Couleur, b.Normales, b.MetalLisse, null, null)),
                Materiau("LitMatiereBas", "Universal Render Pipeline/Lit", m => Variante(m, b.Couleur, null, b.MetalLisse, null, null)),
                Materiau("LitGazon", "Universal Render Pipeline/Lit", m => Variante(m, null, stade.GazonNormales, null, stade.GazonDetail, stade.GazonNormales)),
                Materiau("LitGazonBas", "Universal Render Pipeline/Lit", m => Variante(m, null, null, null, stade.GazonDetail, null)),
                Materiau("VerniMatiere", "Universal Render Pipeline/Complex Lit", m =>
                {
                    Variante(m, c.Couleur, c.Normales, c.MetalLisse, null, null);
                    m.EnableKeyword("_CLEARCOAT"); m.SetFloat("_ClearCoat", 1); m.SetFloat("_ClearCoatMask", 1);
                }) };
            cam.gameObject.AddComponent<AudioListener>();
            // sons du match synthétisés (U4c)
            new GameObject("Sons").AddComponent<Spectacle.Sons>();
            stade.Modele = Modele("Assets/Jeu/Spectacle/Modeles/Voiture.fbx");
            // P25 : les six voitures (outils/blender/voitures.py), deux niveaux de détail chacune
            stade.Modeles = System.Array.ConvertAll(Spectacle.Stade3D.MODELES, n => Modele("Assets/Jeu/Spectacle/Modeles/Voiture_" + n + ".fbx"));
            var go = new GameObject("Jeu");
            var doc = go.AddComponent<UIDocument>(); doc.panelSettings = ps;
            var jeu = go.AddComponent<Jeu>();
            jeu.fr = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Jeu/Langues/fr.json");
            jeu.en = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Jeu/Langues/en.json");
            jeu.unityFr = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Jeu/Langues/unity-fr.json");
            jeu.unityEn = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Jeu/Langues/unity-en.json");
            string avant = File.Exists(SCENE) ? File.ReadAllText(SCENE) : null;
            EditorSceneManager.SaveScene(scene, SCENE);
            // #372 : la scène refaite a de nouveaux identifiants d'objets ; si rien d'autre ne change, on remet le fichier d'avant (git reste propre)
            if (avant != null && Pareil(avant, File.ReadAllText(SCENE))) { File.WriteAllText(SCENE, avant); AssetDatabase.ImportAsset(SCENE, ImportAssetOptions.ForceUpdate); }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(SCENE, true) };

            PlayerSettings.companyName = "Kickdrive Manager";
            PlayerSettings.productName = "Kickdrive Manager";
            PlayerSettings.bundleVersion = "0.5.0"; // monte quand Tim valide une porte (docs/MIGRATION-UNITY.md) ; la référence navigateur reste en 0.2.0
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1600; PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            AssetDatabase.SaveAssets();
            Debug.Log("Kickdrive : scène du jeu créée (" + SCENE + ").");
        }

        /// <summary>Deux scènes au même contenu, aux identifiants locaux près (Unity les tire au hasard et range les objets par identifiant).</summary>
        static bool Pareil(string a, string b)
        {
            string[] Blocs(string t)
            {
                var ids = new System.Collections.Generic.HashSet<string>();
                foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(t, @"^--- !u!\d+ &(-?\d+)", System.Text.RegularExpressions.RegexOptions.Multiline)) ids.Add(m.Groups[1].Value);
                t = System.Text.RegularExpressions.Regex.Replace(t.Replace("\r\n", "\n"), @"(&|fileID: )(-?\d+)", m => ids.Contains(m.Groups[2].Value) ? m.Groups[1].Value + "#" : m.Value);
                var l = t.Split(new[] { "\n--- " }, System.StringSplitOptions.None); System.Array.Sort(l, System.StringComparer.Ordinal); return l;
            }
            return System.Linq.Enumerable.SequenceEqual(Blocs(a), Blocs(b));
        }

        const string MAT = "Assets/Jeu/Spectacle/Materiaux";

        /// <summary>Un modèle FBX fait par script (outils/blender) : normales du fichier, sans animation ni caméra.</summary>
        static GameObject Modele(string chemin)
        {
            if (AssetImporter.GetAtPath(chemin) is ModelImporter mi)
            {
                bool change = mi.importNormals != ModelImporterNormals.Import || mi.importAnimation || mi.animationType != ModelImporterAnimationType.None || mi.importCameras || mi.importLights;
                mi.importNormals = ModelImporterNormals.Import; mi.importAnimation = false; mi.animationType = ModelImporterAnimationType.None;
                mi.importCameras = false; mi.importLights = false; mi.globalScale = 1; mi.useFileScale = true;
                if (change) mi.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
        }

        const string CC0 = "Assets/Jeu/Textures/CC0/";

        /// <summary>Une matière CC0 (albédo, normales, métal + lissé) ; textures absentes : null (le jeu garde ses matériaux faits par le code).</summary>
        static Spectacle.Stade3D.MatiereCC0 MatiereCC0(string dossier, string nom)
        {
            string p = CC0 + dossier + "/" + nom;
            return new Spectacle.Stade3D.MatiereCC0
            {
                Couleur = AssetDatabase.LoadAssetAtPath<Texture2D>(p + "_couleur.jpg"),
                Normales = AssetDatabase.LoadAssetAtPath<Texture2D>(p + "_nor_gl.jpg"),
                MetalLisse = AssetDatabase.LoadAssetAtPath<Texture2D>(p + "_metal_lisse.png"),
            };
        }

        /// <summary>
        /// Matériau fichier qui garde une variante de Lit dans le jeu : _EMISSION, plus _NORMALMAP, _METALLICSPECGLOSSMAP ou
        /// _DETAIL_MULX2 selon les textures demandées (posées quand elles existent, pour que l'inspecteur d'URP ne retire pas le mot-clé).
        /// Un argument null = mot-clé absent ; une texture manquante garde le mot-clé (le jeu fait de même).
        /// </summary>
        static void Variante(Material m, Texture2D couleur, Texture2D normales, Texture2D metalLisse, Texture2D detail, Texture2D detailNormales)
        {
            void Mot(string k, bool on) { if (on) m.EnableKeyword(k); else m.DisableKeyword(k); }
            if (couleur != null) m.SetTexture("_BaseMap", couleur);
            m.SetTexture("_BumpMap", normales); Mot("_NORMALMAP", normales != null);
            m.SetTexture("_MetallicGlossMap", metalLisse); Mot("_METALLICSPECGLOSSMAP", metalLisse != null);
            m.SetTexture("_DetailAlbedoMap", detail); m.SetTexture("_DetailNormalMap", detailNormales); m.SetFloat("_DetailAlbedoMapScale", 1);
            Mot("_DETAIL_MULX2", detail != null);
            m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        }

        static Material Materiau(string nom, string shader, System.Action<Material> regler)
        {
            string chemin = MAT + "/" + nom + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            if (m == null) { Directory.CreateDirectory(MAT); m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, chemin); }
            regler(m); EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Particules URP en transparence (mode 0, mélange alpha) ou additives (mode 2).</summary>
        static void Melange(Material m, int mode, UnityEngine.Rendering.BlendMode dst)
        {
            m.SetFloat("_Surface", 1); m.SetFloat("_Blend", mode);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)dst);
            m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One); m.SetFloat("_DstBlendAlpha", (float)dst);
            m.SetFloat("_ZWrite", 0); m.SetFloat("_Cull", 0);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            m.SetColor("_BaseColor", Color.white);
        }

        [MenuItem("Kickdrive/Construire le jeu Windows")]
        public static void Windows()
        {
            Scene();
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { SCENE }, locationPathName = EXE, target = BuildTarget.StandaloneWindows64, options = BuildOptions.None });
            Debug.Log("Kickdrive : construction " + r.summary.result + " (" + EXE + ", " + r.summary.totalErrors + " erreur(s)).");
            if (Application.isBatchMode && r.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
        }
    }
}
