using Kickdrive.EnLigne.Jeu;
using Kickdrive.Spectacle;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace Kickdrive.EnLigne.Editeur
{
    /// <summary>
    /// Scène d'essai du mode en ligne, SANS connexion : liste d'amis, bulles, défi en direct joué en local (ListeAmisDemo).
    /// Elle pose le stade 3D du jeu (Stade3D, avec les matériaux et le modèle de voiture du jeu) : la fenêtre du match l'utilise tel quel.
    /// Ne change ni la scène du jeu ni sa construction (Kickdrive/Construire…).
    /// </summary>
    public static class SceneDemo
    {
        const string SCENE = "Assets/EnLigne/EnLigneDemo.unity", UXML = "Assets/EnLigne/Resources/EnLigne/ListeAmis.uxml",
            PANNEAU = "Assets/Jeu/Ecrans/Kickdrive.PanelSettings.asset", MAT = "Assets/Jeu/Spectacle/Materiaux",
            VOITURE = "Assets/Jeu/Spectacle/Modeles/Voiture.fbx";

        [MenuItem("Kickdrive/En ligne : scène de démo (amis, chat, défi)")]
        public static void Creer()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cam = new GameObject("Caméra").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color32(0x08, 0x0b, 0x11, 0xff);
            cam.cullingMask = ~(1 << Stade3D.COUCHE);
            cam.gameObject.AddComponent<AudioListener>();

            var stade = new GameObject("Stade 3D").AddComponent<Stade3D>();
            stade.Lit = AssetDatabase.LoadAssetAtPath<Material>(MAT + "/Lit.mat");
            stade.Transparent = AssetDatabase.LoadAssetAtPath<Material>(MAT + "/Transparent.mat");
            stade.Additif = AssetDatabase.LoadAssetAtPath<Material>(MAT + "/Additif.mat");
            stade.Modele = AssetDatabase.LoadAssetAtPath<GameObject>(VOITURE);
            if (stade.Lit == null) Debug.LogWarning("Kickdrive : matériaux du stade introuvables, lancez d'abord Kickdrive/Créer la scène du jeu.");

            var go = new GameObject("Liste d'amis (démo hors ligne)");
            var doc = go.AddComponent<UIDocument>();
            doc.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(PANNEAU);
            doc.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UXML);
            go.AddComponent<ListeAmisDemo>();

            EditorSceneManager.SaveScene(scene, SCENE);
            Debug.Log("Kickdrive : scène de démo en ligne créée (" + SCENE + "). Appuyez sur Play.");
        }
    }
}
