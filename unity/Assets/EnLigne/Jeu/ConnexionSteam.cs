using System;
using System.Threading.Tasks;
using Steamworks;

namespace Kickdrive.EnLigne.Jeu
{
    /// <summary>
    /// Ticket de session Steam pour Unity Authentication (doc : authentication/platform-signin/steam).
    /// Comptes Steam uniquement : il n'existe aucun autre moyen de se connecter.
    /// </summary>
    public static class ConnexionSteam
    {
        /// <summary>Même chaîne côté Steam et côté Unity : 5 à 30 caractères alphanumériques.</summary>
        public const string Identite = "unityauthenticationservice";

        static Callback<GetTicketForWebApiResponse_t> _rappel;   // gardé dans un champ, sinon le ramasse-miettes le supprime

        /// <summary>Steam est-il lancé, connecté, et le compte possède-t-il le jeu ?</summary>
        public static bool Disponible()
        {
            try { return SteamAPI.IsSteamRunning() && SteamUser.BLoggedOn(); }
            catch (Exception) { return false; }   // Steamworks pas initialisé (SteamManager absent)
        }

        public static string PseudoSteam() { try { return SteamFriends.GetPersonaName(); } catch (Exception) { return null; } }

        public static Task<string> ObtenirTicketAsync(TimeSpan delai)
        {
            var tcs = new TaskCompletionSource<string>();
            _rappel?.Dispose();
            // le rappel est créé AVANT la demande de ticket, comme l'exige la doc
            _rappel = Callback<GetTicketForWebApiResponse_t>.Create(r =>
            {
                _rappel?.Dispose(); _rappel = null;
                if (r.m_eResult != EResult.k_EResultOK) { tcs.TrySetException(new Exception("Steam a refusé le ticket : " + r.m_eResult)); return; }
                tcs.TrySetResult(BitConverter.ToString(r.m_rgubTicket, 0, r.m_cubTicket).Replace("-", string.Empty));
            });
            SteamUser.GetAuthTicketForWebApi(Identite);
            Task.Delay(delai).ContinueWith(_ => tcs.TrySetException(new TimeoutException("Steam ne répond pas.")));
            return tcs.Task;
        }
    }
}
