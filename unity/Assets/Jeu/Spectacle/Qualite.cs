using System;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Kickdrive.Spectacle
{
    /// <summary>
    /// Niveaux de qualité graphique (P8, porte U4) : Bas, Moyen, Haut. Chacun est un niveau de qualité d'Unity avec son propre
    /// URP (Assets/Settings/Bas_RPAsset, Moyen_RPAsset, PC_RPAsset pour Haut) ; le stade 3D y ajoute la résolution de rendu,
    /// l'anticrénelage, les ombres et le bloom (Stade3D.AppliquerQualite). Choix dans Réglages › Affichage, gardé dans PlayerPrefs ;
    /// au premier lancement, Bas si la carte graphique est faible (GPU intégré ou moins de 3 Go), Haut sinon.
    /// </summary>
    public static class Qualite
    {
        public const int Bas = 0, Moyen = 1, Haut = 2;
        public static readonly string[] Cles = { "bas", "moyen", "haut" };
        static readonly string[] NomsUnity = { "Bas", "Moyen", "Haut" };

        public static int Niveau { get; private set; } = Haut;
        public static event Action Change;

        /// <summary>GPU intégré (Radeon Graphics/Vega des Ryzen, Intel UHD/Iris) ou moins de 3 Go de mémoire vidéo.</summary>
        public static bool GpuFaible(string nom, int memoireMo) =>
            memoireMo > 0 && memoireMo < 3000 ||
            Regex.IsMatch(nom ?? "", @"Radeon\(TM\) Graphics|^AMD Radeon Graphics|Radeon Vega|Vega \d+ Graphics|Intel.*(UHD|HD Graphics|Iris)|Microsoft Basic", RegexOptions.IgnoreCase);

        public static int ParDefaut() => GpuFaible(SystemInfo.graphicsDeviceName, SystemInfo.graphicsMemorySize) ? Bas : Haut;

        /// <summary>Au démarrage : le choix du joueur, sinon le niveau par défaut de sa carte graphique.</summary>
        public static void Charger()
        {
            int n = PlayerPrefs.GetInt("qualite", -1);
            Appliquer(n < Bas || n > Haut ? ParDefaut() : n, false);
        }

        public static void Appliquer(int n, bool garder = true)
        {
            n = Mathf.Clamp(n, Bas, Haut);
            int u = Array.IndexOf(QualitySettings.names, NomsUnity[n]);
            if (u >= 0 && QualitySettings.GetQualityLevel() != u) QualitySettings.SetQualityLevel(u, true);
            Niveau = n;
            AppliquerTextures(n);
            if (garder) { PlayerPrefs.SetInt("qualite", n); PlayerPrefs.Save(); }
            // changer de niveau Unity remet sa synchro verticale : on réapplique celle du joueur
            AppliquerSynchro();
            Change?.Invoke();
        }

        /// <summary>Groupe de mipmaps des matières CC0 du stade (Assets/Jeu/Textures/CC0, créé par ImportCC0 dans l'éditeur).</summary>
        public const string GROUPE_CC0 = "CC0";

        /// <summary>
        /// Passe 4 : textures CC0 du stade à demi-résolution en Bas (un niveau de mipmap en moins : mémoire et bande passante d'un
        /// GPU intégré), pleine résolution en Moyen et Haut. Sans le groupe (projet pas encore réimporté) : rien.
        /// </summary>
        static void AppliquerTextures(int n)
        {
            try
            {
                if (!TextureMipmapLimitGroups.HasGroup(GROUPE_CC0)) return;
                QualitySettings.SetTextureMipmapLimitSettings(GROUPE_CC0, new TextureMipmapLimitSettings
                {
                    limitBiasMode = TextureMipmapLimitBiasMode.OffsetGlobalLimit, limitBias = n == Bas ? 1 : 0,
                });
            }
            catch (Exception e) { Debug.LogWarning("Qualité des textures CC0 : " + e.Message); }
        }

        /// <summary>Synchro verticale (Réglages › Affichage), activée par défaut ; gardée dans PlayerPrefs (« vsync »).</summary>
        public static bool Synchro => PlayerPrefs.GetInt("vsync", 1) == 1;
        /// <summary>Mesure de performance (-mesure) : ni synchro ni plafond, quoi que dise le réglage.</summary>
        public static bool SansPlafond;

        public static void ChoisirSynchro(bool on) { PlayerPrefs.SetInt("vsync", on ? 1 : 0); PlayerPrefs.Save(); AppliquerSynchro(); }

        /// <summary>
        /// Synchro verticale (une image par rafraîchissement de l'écran) ; en repli, si le pilote l'ignore, un plafond à la fréquence
        /// de l'écran (Unity ignore targetFrameRate quand la synchro marche). Sans synchro : pas de plafond.
        /// </summary>
        public static void AppliquerSynchro()
        {
            if (SansPlafond) { QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; return; }
            bool on = Synchro;
            QualitySettings.vSyncCount = on ? 1 : 0;
            int hz = Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value);
            Application.targetFrameRate = on ? (hz >= 30 ? hz : 60) : -1;
        }

        /// <summary>Part de la résolution de l'écran où le stade est rendu (renderScale d'URP ; l'image est agrandie ensuite par FSR 1 avec netteté).</summary>
        public static float Echelle => Niveau == Bas ? .67f : Niveau == Moyen ? .85f : 1f;
        /// <summary>Échantillons d'anticrénelage (MSAA) de l'image du stade.</summary>
        public static int Msaa => Niveau == Bas ? 1 : Niveau == Moyen ? 2 : 4;
    }
}
