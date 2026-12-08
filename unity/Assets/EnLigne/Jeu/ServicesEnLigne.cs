using System;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Core.Environments;
using UnityEngine;

namespace Kickdrive.EnLigne.Jeu
{
    public enum EtatEnLigne { HorsLigne, AccordManquant, SteamAbsent, Connexion, Connecte, Erreur }

    /// <summary>
    /// Point d'entrée du jeu en ligne. À poser une fois sur un objet de la première scène (avec SteamManager).
    /// Ordre imposé : accord du joueur → Steam → Unity Services → connexion Steam → amis, chat, défis.
    /// Aucune connexion anonyme : sans Steam, le jeu reste jouable hors ligne et les menus en ligne sont grisés.
    /// </summary>
    public sealed class ServicesEnLigne : MonoBehaviour
    {
        public static ServicesEnLigne Instance { get; private set; }

        [Tooltip("development pour les tests, production pour les joueurs")]
        public string Environnement = "development";

#if UNITY_EDITOR
        [Tooltip("ÉDITEUR SEULEMENT : connexion anonyme de test quand Steam n'est pas disponible. Absent de tout build livré.")]
        public bool ConnexionTestEditeur = true;
        [Tooltip("Profil de test : mettre un nom différent dans chaque éditeur (Multiplayer Play Mode) pour simuler deux joueurs.")]
        public string ProfilTest = "testeur1";
#endif

        public EtatEnLigne Etat { get; private set; } = EtatEnLigne.HorsLigne;
        public string Message { get; private set; } = "";
        public string MonId => AuthenticationService.Instance.PlayerId;
        public string MonPseudo { get; private set; }

        public AmisEnLigne Amis { get; } = new AmisEnLigne();
        public ChatEnLigne Chat { get; private set; }
        public DefisEnLigne Defis { get; private set; }
        public ServeurEnLigne Serveur { get; } = new ServeurEnLigne();

        public event Action<EtatEnLigne> EtatChange;

        const string CleAccord = "kd_enligne_ok";
        public static bool AccordDonne => PlayerPrefs.GetInt(CleAccord, 0) == 1;

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Chat = new ChatEnLigne(Amis);
            Defis = new DefisEnLigne(this);
        }

        async void Start() { if (AccordDonne) await ConnecterAsync(); else Changer(EtatEnLigne.AccordManquant, "Jeu en ligne désactivé : activez-le dans les paramètres."); }

        void Update() => Defis?.Tick();

        /// <summary>Le joueur accepte la note de confidentialité (fenêtre « Jouer en ligne ? »).</summary>
        public async void DonnerAccord() { PlayerPrefs.SetInt(CleAccord, 1); PlayerPrefs.Save(); await ConnecterAsync(); }

        /// <summary>Le joueur retire son accord : déconnexion et oubli du jeton.</summary>
        public void RetirerAccord()
        {
            PlayerPrefs.SetInt(CleAccord, 0); PlayerPrefs.Save();
            try { Defis.Quitter(); Chat.Fermer(); } catch (Exception) { }
            if (UnityServices.State == ServicesInitializationState.Initialized && AuthenticationService.Instance.IsSignedIn)
                AuthenticationService.Instance.SignOut(true);
            Changer(EtatEnLigne.AccordManquant, "Jeu en ligne désactivé.");
        }

        public async Task ConnecterAsync()
        {
            if (Etat == EtatEnLigne.Connexion || Etat == EtatEnLigne.Connecte) return;
            if (!AccordDonne) { Changer(EtatEnLigne.AccordManquant, "Jeu en ligne désactivé."); return; }
            bool test = false;
#if UNITY_EDITOR
            test = ConnexionTestEditeur && !ConnexionSteam.Disponible();   // exception validée par l'utilisateur (8 déc. 2026) : éditeur seulement
#endif
            if (!test && !ConnexionSteam.Disponible()) { Changer(EtatEnLigne.SteamAbsent, "Lance Steam pour jouer en ligne."); return; }
            Changer(EtatEnLigne.Connexion, "Connexion…");
            try
            {
                var options = new InitializationOptions().SetEnvironmentName(Environnement);
#if UNITY_EDITOR
                if (test) options.SetProfile(string.IsNullOrEmpty(ProfilTest) ? "testeur1" : ProfilTest);
#endif
                if (UnityServices.State != ServicesInitializationState.Initialized)
                    await UnityServices.InitializeAsync(options);

                var auth = AuthenticationService.Instance;
                if (test)
                {
#if UNITY_EDITOR
                    Debug.LogWarning("Connexion de TEST anonyme (éditeur seulement, profil " + ProfilTest + "). Le jeu livré n'accepte que Steam.");
                    await auth.SignInAnonymouslyAsync();
#endif
                }
                else
                {
                    var ticket = await ConnexionSteam.ObtenirTicketAsync(TimeSpan.FromSeconds(15));
                    // SignInWithSteamAsync ignore tout joueur en cache : impossible de rester sur un ancien compte non Steam
                    await auth.SignInWithSteamAsync(ticket, ConnexionSteam.Identite);
                }

                MonPseudo = await NommerAsync(auth);
                await Amis.DemarrerAsync();
                await Chat.DemarrerAsync(MonPseudo);
                Changer(EtatEnLigne.Connecte, "En ligne");
            }
            catch (Exception e)
            {
                Debug.LogWarning("Jeu en ligne indisponible : " + e.Message);
                Changer(EtatEnLigne.Erreur, "Connexion impossible. Réessayez plus tard.");
            }
        }

        /// <summary>Pseudo en ligne = pseudo Steam nettoyé (UGS ajoute #1234 pour le rendre unique).</summary>
        static async Task<string> NommerAsync(IAuthenticationService auth)
        {
            var actuel = await auth.GetPlayerNameAsync();
            if (!string.IsNullOrEmpty(actuel)) return actuel;
            var brut = ConnexionSteam.PseudoSteam() ?? "Testeur";
            var propre = new System.Text.StringBuilder();
            foreach (var c in brut) if (char.IsLetterOrDigit(c) || c == '_' || c == '.' || c == '-') propre.Append(c);
            var p = propre.ToString();
            if (!Pseudo.EstValide(p)) p = "Manager" + UnityEngine.Random.Range(100, 999);
            if (p.Length > Pseudo.Max) p = p.Substring(0, Pseudo.Max);
            return await auth.UpdatePlayerNameAsync(p);
        }

        void Changer(EtatEnLigne e, string message) { Etat = e; Message = message; EtatChange?.Invoke(e); }

        void OnApplicationQuit() { try { Defis?.Quitter(); } catch (Exception) { } }
    }
}
