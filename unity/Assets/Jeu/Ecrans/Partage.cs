using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Kickdrive.Coeur.Commun;
using Kickdrive.Coeur.Partage;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.UIElements;
using static Kickdrive.Ecrans.Ui;

namespace Kickdrive.Ecrans
{
    /// <summary>
    /// P23 · Images et clips à partager (#429, docs/GDD.md § 22) : dossier des fichiers, capture en un bouton (F12, bouton Vue de la
    /// manette, bouton « Capture » du direct et des Réglages), écriture sur un fil de fond, avis à l'écran avec le chemin et
    /// « Ouvrir le dossier ». Tout reste sur l'ordinateur du joueur : rien n'est envoyé en ligne, le jeu n'ouvre aucune connexion ici.
    /// </summary>
    public static class Partage
    {
        /// <summary>Captures des PR (-capture) : les fichiers vont à côté de la capture, jamais dans le dossier du joueur.</summary>
        public static string DossierForce;
        /// <summary>Dernier fichier écrit (chemin complet) et travaux en cours (pour l'avis et le mode capture).</summary>
        public static string DernierFichier { get; private set; }
        public static int EnCours { get; private set; }
        /// <summary>Réglage : un clip écrit aussi ses images en PNG (pour un montage vidéo), dans un dossier à son nom.</summary>
        public static bool ClipPng { get => PlayerPrefs.GetInt("partage-png", 0) == 1; set { PlayerPrefs.SetInt("partage-png", value ? 1 : 0); PlayerPrefs.Save(); } }

        static VisualElement avis;

        /// <summary>
        /// Dossier des fichiers : Images\Kickdrive Manager du joueur (là où il cherche ses captures), sinon le dossier de données du jeu
        /// (Application.persistentDataPath/Partage) si celui des images n'existe pas ou n'est pas accessible en écriture.
        /// </summary>
        public static string Dossier
        {
            get
            {
                if (DossierForce != null) return DossierForce;
                try
                {
                    var img = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
                    if (!string.IsNullOrEmpty(img) && Directory.Exists(img)) return Path.Combine(img, "Kickdrive Manager");
                }
                catch (Exception) { }
                return Path.Combine(Application.persistentDataPath, "Partage");
            }
        }

        /// <summary>Chemin libre pour un nouveau fichier (le dossier est créé ; repli sur le dossier de données s'il ne peut pas l'être).</summary>
        public static string Chemin(string sorte, string ext, int saison = 0, string club = null, string suffixe = null)
        {
            string d = Dossier;
            try { Directory.CreateDirectory(d); }
            catch (Exception) { d = Path.Combine(Application.persistentDataPath, "Partage"); Directory.CreateDirectory(d); }
            if (club == null && Jeu.I?.C?.S?.User != null) { club = Jeu.I.C.U()?.Short; if (saison == 0) saison = Jeu.I.C.S.Season; }
            return NomsFichiers.Unique(d, NomsFichiers.Nom(sorte, club, saison, DateTime.Now, ext, suffixe), p => File.Exists(p) || Directory.Exists(p));
        }

        /// <summary>Lance un travail d'écriture sur un fil de fond ; à la fin (sur le fil principal), l'avis avec le chemin, ou l'erreur.</summary>
        public static void EnFond(Action travail, string chemin, string titreCle, Action fini = null, string[] tous = null)
        {
            if (Jeu.I == null) return;
            EnCours++;
            Jeu.I.StartCoroutine(Attendre(Task.Run(travail), chemin, titreCle, fini, tous));
        }

        static IEnumerator Attendre(Task t, string chemin, string titreCle, Action fini, string[] tous)
        {
            while (!t.IsCompleted) yield return null;
            EnCours--;
            if (t.IsFaulted)
            {
                var e = t.Exception?.GetBaseException();
                Debug.LogWarning("Partage : écriture impossible : " + e);
                Jeu.I.Toast(T("partage.erreur", ("e", e?.Message ?? "?")));
            }
            else { DernierFichier = chemin; if (titreCle != null) Avis(titreCle, chemin, tous); }
            fini?.Invoke();
        }

        /// <summary>PNG d'une image RGBA 8 bits (ligne du bas d'abord, comme les textures d'Unity) ; sûr sur un fil de fond.</summary>
        public static void EcrirePng(string chemin, byte[] rgba, int l, int h, int octets = 4)
        {
            var png = ImageConversion.EncodeArrayToPNG(rgba, octets == 3 ? GraphicsFormat.R8G8B8_UNorm : GraphicsFormat.R8G8B8A8_UNorm, (uint)l, (uint)h);
            var tmp = chemin + ".tmp";
            File.WriteAllBytes(tmp, png);
            if (File.Exists(chemin)) File.Delete(chemin);
            File.Move(tmp, chemin);
        }

        /// <summary>Pixels d'une texture lisible en RGBA, alpha forcé à 255 (une capture d'écran peut avoir un alpha partiel).</summary>
        public static byte[] Octets(Color32[] px)
        {
            var o = new byte[px.Length * 4];
            for (int i = 0, k = 0; i < px.Length; i++, k += 4) { var c = px[i]; o[k] = c.r; o[k + 1] = c.g; o[k + 2] = c.b; o[k + 3] = 255; }
            return o;
        }

        /* ---------- capture en un bouton ---------- */
        static bool capture;

        /// <summary>Capture de l'écran en cours (avec un petit filigrane), en PNG, à pleine résolution.</summary>
        public static void Capturer()
        {
            if (capture || Jeu.I == null) return;
            Jeu.I.StartCoroutine(CaptureCo());
        }

        static IEnumerator CaptureCo()
        {
            capture = true;
            // l'avis précédent n'apparaît pas dans la capture ; le filigrane (police du jeu) est posé pour une image
            if (avis != null) avis.style.display = DisplayStyle.None;
            var fil = new VisualElement(); fil.AddToClassList("pt-filigrane"); fil.pickingMode = PickingMode.Ignore;
            El(fil, "pt-filigrane-p");
            L(fil, T("partage.filigrane"), "pt-filigrane-t").pickingMode = PickingMode.Ignore;
            Jeu.I.Calque.Add(fil);
            yield return null;
            yield return new WaitForEndOfFrame();
            Texture2D tex = null;
            try { tex = ScreenCapture.CaptureScreenshotAsTexture(); }
            catch (Exception e) { Debug.LogWarning("Partage : capture impossible : " + e.Message); }
            fil.RemoveFromHierarchy();
            if (avis != null) avis.style.display = DisplayStyle.Flex;
            capture = false;
            if (tex == null) { Jeu.I.Toast(T("partage.erreur", ("e", "-"))); yield break; }
            int l = tex.width, h = tex.height;
            var px = Octets(tex.GetPixels32());
            UnityEngine.Object.Destroy(tex);
            Spectacle.Sons.I?.Note(1320, 1320, .06f, .12f);
            string chemin = Chemin("capture", "png");
            EnFond(() => EcrirePng(chemin, px, l, h), chemin, "partage.capture.ok");
        }

        /* ---------- avis à l'écran ---------- */

        /// <summary>
        /// Avis d'enregistrement : bande opaque posée sous l'écran, dans le flux (Jeu.Docker) — l'écran rétrécit de sa hauteur le temps
        /// de l'avis, donc il ne recouvre jamais un bouton (4e vérification : il cachait Carte de saison, Photo du Bureau et Clip). Ce qui
        /// a été enregistré, le chemin, « Ouvrir le dossier » et « OK ». Ne prend pas le focus (le match continue) ; atteignable aux
        /// flèches, se ferme seul après 10 secondes.
        /// </summary>
        public static void Avis(string titreCle, string chemin, string[] tous = null)
        {
            if (Jeu.I?.Calque == null) return;
            avis?.RemoveFromHierarchy();
            Jeu.I.CacherToast();
            var a = avis = El("ligne", "pt-avis");
            El(a, "pt-avis-p");
            var tx = El(a, "col", "pt-avis-tx");
            var t = El(tx, "ligne");
            L(t, T(titreCle), "gras");
            // plusieurs fichiers écrits ensemble (carte de saison en deux formats) : tous sont cités
            L(t, string.Join(" · ", (tous != null && tous.Length > 0 ? tous : new[] { chemin }).Select(Path.GetFileName)), "petit", "pt-avis-nom");
            L(tx, Path.GetDirectoryName(chemin) + " · " + T("partage.local"), "tiny", "mute", "pt-avis-ch");
            B(a, T("partage.ouvrir"), () => OuvrirDossier(Path.GetDirectoryName(chemin)), "btn", "g", "s");
            B(a, T("partage.ok"), Fermer, "btn", "g", "s").style.marginLeft = 8;
            Jeu.I.Docker(a);
            var moi = a;
            a.schedule.Execute(() => { if (avis == moi && !(moi.panel?.focusController?.focusedElement is VisualElement f && moi.Contains(f))) Fermer(); }).StartingIn(10000);
        }

        public static void Fermer() { avis?.RemoveFromHierarchy(); avis = null; }

        /// <summary>Ouvre le dossier dans l'explorateur de fichiers du système (adresse file:// locale, aucune connexion).</summary>
        public static void OuvrirDossier(string dossier = null)
        {
            dossier ??= Dossier;
            try { Directory.CreateDirectory(dossier); Application.OpenURL(new Uri(Path.GetFullPath(dossier)).AbsoluteUri); }
            catch (Exception e) { Jeu.I?.Toast(T("partage.erreur", ("e", e.Message))); }
        }
    }
}
