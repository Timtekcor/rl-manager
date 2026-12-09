using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kickdrive.Coeur.Partage;
using Kickdrive.Spectacle;
using UnityEngine;
using UnityEngine.Rendering;

namespace Kickdrive.Ecrans
{
    /// <summary>
    /// P23 : clip GIF d'un but (docs/GDD.md § 22). Pendant le premier angle du ralenti (derrière le buteur, environ 5 s), l'image du
    /// stade 3D est réduite (Graphics.Blit) puis lue sans attendre le GPU (AsyncGPUReadback), à une cadence et une taille qui suivent
    /// la qualité : Bas 384×216 à 15 i/s, Moyen 512×288 à 20 i/s, Haut 640×360 à 20 i/s, 6 s au plus. Les images restent en mémoire
    /// (RVB, 76 Mo au plus en Haut) jusqu'au ralenti suivant ou la fin du direct. « Clip » (bouton, touche C, stick droit enfoncé)
    /// pendant le ralenti ou jusqu'à 8 s après : palette, tramage, filigrane et GIF sur un fil de fond ; l'image du jeu ne bloque pas.
    /// MP4 : aucun encodeur vidéo n'est disponible dans Unity hors de l'éditeur sans bibliothèque tierce ; le réglage « images PNG »
    /// écrit en plus chaque image du clip (pour un logiciel de montage) — voir docs/GDD.md § 22.
    /// </summary>
    public sealed class EnregistreurClip
    {
        public const float DUREE_MAX = 6f, GARDE = 8f;
        readonly Lecture lec;
        readonly List<byte[]> images = new List<byte[]>();
        RenderTexture petit;
        Texture2D lecture;
        int l, h, ips, generation, enVol;
        float prochain, debut = -1, finEnr = -1;
        int angle0 = -1;
        bool enregistre, demande;

        /// <summary>Taille et cadence du clip pour la qualité graphique en cours.</summary>
        public static (int l, int h, int ips) Reglage(int niveau) =>
            niveau == Qualite.Bas ? (384, 216, 15) : niveau == Qualite.Moyen ? (512, 288, 20) : (640, 360, 20);

        /// <summary>Vrai pendant l'enregistrement, ou quand le dernier ralenti est encore là (le bouton « Clip » s'affiche).</summary>
        public bool Disponible(float now) => !demande && (enregistre || (images.Count > 0 && finEnr >= 0 && now - finEnr < GARDE));
        public bool Enregistre => enregistre;
        public bool Demande => demande;
        /// <summary>Captures : un clip est demandé tout seul au premier ralenti (-clip).</summary>
        public static bool Auto;
        /// <summary>Appelé quand le clip est écrit (chemin) : pour le mode capture.</summary>
        public static event Action<string> Ecrit;

        public EnregistreurClip(Lecture lec) { this.lec = lec; }

        /// <summary>À chaque tour de la boucle du direct.</summary>
        public void Tick(float now)
        {
            var st = Stade3D.I;
            bool vue = st != null && st.L == lec && st.Rt != null && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;
            if (!enregistre && lec.Ralenti && lec.RalentiAngle >= 0 && vue && angle0 < 0) Commencer(st, now);
            if (!enregistre)
            {
                if (!lec.Ralenti) angle0 = -1;
                if (demande && enVol == 0) Encoder();
                return;
            }
            // fin : changement d'angle (coupe), fin du ralenti, durée maximale, ou le stade n'est plus à l'écran
            if (!vue || !lec.Ralenti || lec.RalentiAngle != angle0 || now - debut >= DUREE_MAX) { Arreter(now); return; }
            if (now < prochain) return;
            prochain += 1f / ips; if (prochain < now) prochain = now + 1f / ips;
            Saisir(st.Rt);
        }

        void Commencer(Stade3D st, float now)
        {
            Vider();
            generation++;
            var (rl, _, ri) = Reglage(Qualite.Niveau);
            l = rl; ips = ri;
            // hauteur selon le format de l'image du stade (paire), pour ne pas étirer l'image
            h = Mathf.Clamp(Mathf.RoundToInt(l * (float)st.Rt.height / Mathf.Max(1, st.Rt.width) / 2f) * 2, 64, l);
            if (petit == null || petit.width != l || petit.height != h)
            {
                Liberer(false);
                petit = new RenderTexture(l, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "Clip" };
                petit.Create();
            }
            angle0 = lec.RalentiAngle; debut = now; prochain = now; finEnr = -1; enregistre = true;
            if (Auto) demande = true;
        }

        void Arreter(float now) { enregistre = false; finEnr = now; }

        void Saisir(RenderTexture rt)
        {
            Graphics.Blit(rt, petit);
            int k = images.Count; images.Add(null);
            int gen = generation, ll = l, hh = h;
            if (SystemInfo.supportsAsyncGPUReadback)
            {
                enVol++;
                AsyncGPUReadback.Request(petit, 0, TextureFormat.RGBA32, req =>
                {
                    enVol = Math.Max(0, enVol - 1);
                    if (req.hasError || gen != generation || k >= images.Count) return;
                    images[k] = Rvb(req.GetData<byte>(), ll * hh);
                });
            }
            else
            {
                // repli (rare) : lecture immédiate de la petite image, quelques centaines de kilo-octets
                if (lecture == null || lecture.width != l || lecture.height != h) { if (lecture != null) UnityEngine.Object.Destroy(lecture); lecture = new Texture2D(l, h, TextureFormat.RGBA32, false); }
                var avant = RenderTexture.active; RenderTexture.active = petit;
                lecture.ReadPixels(new Rect(0, 0, l, h), 0, 0, false);
                RenderTexture.active = avant;
                images[k] = Rvb(lecture.GetRawTextureData<byte>(), l * h);
            }
        }

        static byte[] Rvb(Unity.Collections.NativeArray<byte> d, int n)
        {
            var o = new byte[n * 3];
            for (int i = 0, s = 0, t = 0; i < n && s + 3 < d.Length; i++, s += 4, t += 3) { o[t] = d[s]; o[t + 1] = d[s + 1]; o[t + 2] = d[s + 2]; }
            return o;
        }

        /// <summary>Le joueur demande le clip : tout de suite si l'enregistrement est fini, sinon à la fin du premier angle.</summary>
        public bool Demander(float now)
        {
            if (!Disponible(now)) return false;
            demande = true;
            Jeu.I?.Toast(T(enregistre ? "partage.clip.enreg" : "partage.clip.encodage"));
            return true;
        }

        static string T(string k) => Ui.T(k);

        void Encoder()
        {
            demande = false;
            var lot = images.Where(x => x != null).ToList();
            images.Clear(); finEnr = -1;
            if (lot.Count < 4) { Jeu.I?.Toast(T("partage.clip.court")); return; }
            int ll = l, hh = h, delai = Mathf.RoundToInt(100f / ips);
            bool png = Partage.ClipPng;
            string chemin = Partage.Chemin("clip", "gif");
            Jeu.I?.Toast(T("partage.clip.encodage"));
            Partage.EnFond(() =>
            {
                foreach (var img in lot) Filigrane.Dessiner(img, ll, hh, basEnHaut: true, octets: 3);
                var tmp = chemin + ".tmp";
                using (var f = File.Create(tmp)) EncodeurGif.Ecrire(f, lot, ll, hh, delai, basEnHaut: true, tramage: 6, octets: 3);
                File.Move(tmp, chemin);
                if (png)
                {
                    // série PNG pour un montage vidéo : un dossier au nom du clip, images numérotées
                    var dir = Path.Combine(Path.GetDirectoryName(chemin), Path.GetFileNameWithoutExtension(chemin));
                    Directory.CreateDirectory(dir);
                    for (int i = 0; i < lot.Count; i++) Partage.EcrirePng(Path.Combine(dir, $"image-{i + 1:000}.png"), lot[i], ll, hh, 3);
                }
            }, chemin, "partage.clip.ok", () => Ecrit?.Invoke(chemin));
        }

        void Vider() { images.Clear(); generation++; finEnr = -1; }

        /// <summary>Fin du direct : la mémoire des images et les textures sont rendues.</summary>
        public void Liberer(bool tout = true)
        {
            if (tout) { Vider(); enregistre = false; demande = false; }
            if (petit != null) { petit.Release(); UnityEngine.Object.Destroy(petit); petit = null; }
            if (tout && lecture != null) { UnityEngine.Object.Destroy(lecture); lecture = null; }
        }
    }
}
