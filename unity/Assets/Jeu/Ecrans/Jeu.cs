using System;
using System.IO;
using Kickdrive.Coeur.Carriere;
using Kickdrive.Coeur.Commun;
using UnityEngine;
using UnityEngine.UIElements;

namespace Kickdrive.Ecrans
{
    /// <summary>Un écran du jeu : il construit son arbre d'éléments ; Jeu.I.Afficher le remplace à l'écran.</summary>
    public abstract class Ecran
    {
        public abstract VisualElement Construire();
        /// <summary>Reconstruit l'écran sans l'animation d'entrée (après un clic qui change l'état).</summary>
        protected void Rafraichir() => Jeu.I.Afficher(this, false);
    }

    /// <summary>
    /// Point d'entrée des écrans (étape U3, docs/MIGRATION-UNITY.md) : charge les langues, tient la carrière (Kickdrive.Coeur) et sa sauvegarde,
    /// affiche les écrans. Lancé avec -capture fichier.png [-ecran nom] [-etape n] [-graine n], il prend une capture puis quitte (captures des PR).
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class Jeu : MonoBehaviour
    {
        public TextAsset fr, en, unityFr, unityEn;
        public static Jeu I { get; private set; }
        public Carriere C { get; private set; }
        public bool CarriereEnCours => C?.S?.User != null;

        VisualElement racine, scene, toast;
        Ecran courant;
        bool modeCapture;

        public static string Fichier => Path.Combine(Application.persistentDataPath, "carriere.json");

        void Awake()
        {
            I = this;
            if (fr) Langue.Charger("fr", fr.text); if (en) Langue.Charger("en", en.text);
            if (unityFr) Langue.Charger("fr", unityFr.text); if (unityEn) Langue.Charger("en", unityEn.text);
            Langue.Choisir(PlayerPrefs.GetString("langue", "fr"));
            Application.targetFrameRate = 60;
        }

        void Start()
        {
            racine = GetComponent<UIDocument>().rootVisualElement;
            racine.Clear(); racine.style.flexGrow = 1;
            scene = new VisualElement(); scene.style.flexGrow = 1; racine.Add(scene);
            toast = new Label(); toast.AddToClassList("toast"); toast.pickingMode = PickingMode.Ignore; racine.Add(toast);

            string capture = Arg("-capture");
            if (capture == null && !ChargerPartie()) NouveauMonde(Graine(DateTime.UtcNow.Ticks));
            if (capture != null) { DemarrerCapture(capture); return; }
            Afficher(new Accueil());
        }

        static long Graine(long x) => 1 + Math.Abs(x % 2147483645);

        /// <summary>Un monde neuf (avant la création de carrière), comme newWorld() au chargement du navigateur.</summary>
        public void NouveauMonde(long graine) { C = new Carriere(graine); C.NewWorld(); }

        public bool ChargerPartie()
        {
            try
            {
                if (!File.Exists(Fichier)) return false;
                var S = Sauvegarde.Lire(File.ReadAllText(Fichier));
                if (S == null) return false;
                Installer(S);
                return true;
            }
            catch (Exception e) { Debug.LogWarning("Sauvegarde illisible : " + e.Message); return false; }
        }

        /// <summary>Remplace la partie en cours par une partie chargée.</summary>
        public void Installer(Partie S) { C = new Carriere(S.Seed ?? 1) { S = S }; }

        /// <summary>save() : écrit la partie (avec la graine du hasard) dans le dossier de l'utilisateur, via un fichier temporaire.</summary>
        public void Sauver()
        {
            if (!CarriereEnCours || modeCapture) return;
            C.Sauver();
            try
            {
                string tmp = Fichier + ".tmp";
                File.WriteAllText(tmp, Sauvegarde.Ecrire(C.S));
                if (File.Exists(Fichier)) File.Replace(tmp, Fichier, Fichier + ".secours"); else File.Move(tmp, Fichier);
            }
            catch (Exception e) { Toast("Sauvegarde impossible : " + e.Message); }
        }

        public void Afficher(Ecran e, bool animer = true)
        {
            courant = e;
            scene.Clear();
            VisualElement v;
            try { v = e.Construire(); }
            catch (Exception ex) { Debug.LogException(ex); v = new Label("Erreur d'affichage : " + ex.Message); }
            v.style.flexGrow = 1;
            scene.Add(v);
            if (animer && !FondArene.Reduit) { v.AddToClassList("entree"); v.schedule.Execute(() => v.AddToClassList("vu")).StartingIn(20); }
        }

        public void Toast(string texte)
        {
            ((Label)toast).text = texte; toast.AddToClassList("vu");
            toast.schedule.Execute(() => toast.RemoveFromClassList("vu")).StartingIn(2200);
        }

        /* ---------- captures pour les PR ---------- */
        static string Arg(string nom)
        {
            var a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == nom) return a[i + 1];
            return null;
        }

        void DemarrerCapture(string fichier)
        {
            modeCapture = true;
            long graine = long.TryParse(Arg("-graine"), out var g) ? g : 11;
            int etape = int.TryParse(Arg("-etape"), out var k) ? k : 1;
            if (Arg("-langue") is string l) Langue.Choisir(l);
            NouveauMonde(graine);
            string ecran = Arg("-ecran") ?? "accueil";
            if (ecran == "creation") Afficher(new Creation { Etape = etape, Demo = true });
            else if (ecran == "signature") { var cr = new Creation { Etape = 4, Demo = true }; Afficher(cr); cr.Signer(); }
            else if (ecran == "bureau")
            {
                var cr = new Creation { Demo = true }; cr.Commencer();
                for (int i = 0; i < etape; i++) Avancer();
                Afficher(new Bureau());
            }
            else if (ecran == "garage")
            {
                var cr = new Creation { Demo = true }; cr.Commencer();
                for (int i = 0; i < etape; i++) Avancer();
                if (Arg("-onglet") is string o) Garage.Onglet = o;
                Afficher(new Garage());
            }
            else if (ecran == "tactique")
            {
                var cr = new Creation { Demo = true }; cr.Commencer();
                for (int i = 0; i < etape; i++) Avancer();
                Afficher(new Tactique());
            }
            else if (ecran == "entrainement")
            {
                var cr = new Creation { Demo = true }; cr.Commencer();
                for (int i = 0; i < etape; i++) Avancer();
                Afficher(new Entrainement());
            }
            else if (ecran == "recrutement")
            {
                var cr = new Creation { Demo = true }; cr.Commencer();
                for (int i = 0; i < etape; i++) Avancer();
                if (Arg("-onglet") is string o) { Recrutement.Vue = o == "neg" ? "recherche" : o; if (o == "neg") Recrutement.NegocierPremier(); }
                Afficher(new Recrutement());
            }
            else if (ecran == "competition")
            {
                var cr = new Creation { Demo = true }; cr.Commencer();
                for (int i = 0; i < etape; i++) Avancer();
                if (Arg("-onglet") is string o) Competition.Vue = o;
                Afficher(new Competition());
            }
            else if (ecran == "finances")
            {
                var cr = new Creation { Demo = true }; cr.Commencer();
                for (int i = 0; i < etape; i++) Avancer();
                Afficher(new Finances());
            }
            else if (ecran == "messages")
            {
                var cr = new Creation { Demo = true }; cr.Commencer();
                for (int i = 0; i < etape; i++) Avancer();
                Afficher(new Messages());
            }
            else Afficher(new Accueil());
            float attente = float.TryParse(Arg("-attente"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var at) ? at : 2.5f;
            StartCoroutine(Capturer(fichier, attente));
        }

        System.Collections.IEnumerator Capturer(string fichier, float attente)
        {
            yield return new WaitForSecondsRealtime(attente);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(fichier);
            yield return new WaitForSecondsRealtime(1f);
            Application.Quit();
        }

        /// <summary>Semaine suivante, ou la série du joueur si un tournoi l'attend (comme la boucle de outils/exporter-reference.js).</summary>
        public void Avancer()
        {
            if (C.UserMatch() != null) C.SimRest();
            else if (!C.Advance()) C.SimRest();
            Sauver();
        }
    }
}
