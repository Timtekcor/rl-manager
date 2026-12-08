using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.CloudCode;

namespace Kickdrive.EnLigne.Jeu
{
    /// <summary>Appels au code serveur (module Cloud Code « KickdriveEnLigne », dossier Serveur/ du dépôt).</summary>
    public sealed class ServeurEnLigne
    {
        static Task<T> Appeler<T>(string fonction, Dictionary<string, object> args = null) =>
            CloudCodeService.Instance.CallModuleEndpointAsync<T>(FonctionsServeur.Module, fonction, args ?? new Dictionary<string, object>());

        public Task<ReponsePublication> PublierEquipe(EquipePubliee e) => Appeler<ReponsePublication>(FonctionsServeur.PublierEquipe, new Dictionary<string, object> { ["equipe"] = e });
        public Task<AdversaireTrouve> ChercherAdversaire() => Appeler<AdversaireTrouve>(FonctionsServeur.ChercherAdversaire);
        public Task<ResultatServeur> JouerMatch(string adversaireId) => Appeler<ResultatServeur>(FonctionsServeur.JouerMatch, new Dictionary<string, object> { ["adversaireId"] = adversaireId });
        public Task<MatchDirectPrepare> PreparerMatchDirect(string adversaireId) => Appeler<MatchDirectPrepare>(FonctionsServeur.PreparerMatchDirect, new Dictionary<string, object> { ["adversaireId"] = adversaireId });
        public Task<ResultatServeur> ValiderMatchDirect(string matchId, IReadOnlyList<EntreeJournal> journal, long empreinte) =>
            Appeler<ResultatServeur>(FonctionsServeur.ValiderMatchDirect, new Dictionary<string, object> { ["matchId"] = matchId, ["journal"] = journal, ["empreinte"] = empreinte });
        public Task<List<LigneClassement>> Classement(int nombre = 50) => Appeler<List<LigneClassement>>(FonctionsServeur.Classement, new Dictionary<string, object> { ["nombre"] = nombre });
        public Task<Profil> MonProfil() => Appeler<Profil>(FonctionsServeur.MonProfil);
        public Task<bool> Signaler(string cibleId, MotifSignalement motif, string extrait) =>
            Appeler<bool>(FonctionsServeur.Signaler, new Dictionary<string, object> { ["cibleId"] = cibleId, ["motif"] = motif, ["extrait"] = extrait });
    }
}
