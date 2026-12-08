using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;
using Unity.Services.CloudSave.Model;
using Unity.Services.Leaderboards.Model;

namespace Kickdrive.EnLigne.Serveur
{
    /// <summary>
    /// Accès aux données, toujours avec le jeton de service du serveur.
    /// Les données d'un joueur sont « protégées » (Cloud Save) : le jeu peut les lire mais seul le serveur peut les écrire.
    /// </summary>
    public sealed class Stockage
    {
        public const string Classement = "niveau";          // identifiant du classement (Leaderboards) à créer dans le tableau de bord
        public const string CleEquipe = "equipe", CleNiveau = "niveau", CleStats = "stats", CleQuota = "quota", CleMatchDirect = "match_direct";
        public const string Signalements = "signalements";  // données de jeu privées (« custom », private)

        readonly IExecutionContext _ctx;
        readonly IGameApiClient _api;

        public Stockage(IExecutionContext ctx, IGameApiClient api) { _ctx = ctx; _api = api; }

        public async Task<T> Lire<T>(string joueurId, string cle) where T : class
        {
            var r = await _api.CloudSaveData.GetProtectedItemsAsync(_ctx, _ctx.ServiceToken, _ctx.ProjectId, joueurId, new List<string> { cle });
            var item = r.Data?.Results?.FirstOrDefault(x => x.Key == cle);
            return item?.Value == null ? null : Convertir<T>(item.Value);
        }

        public async Task<Dictionary<string, object>> LirePlusieurs(string joueurId, params string[] cles)
        {
            var r = await _api.CloudSaveData.GetProtectedItemsAsync(_ctx, _ctx.ServiceToken, _ctx.ProjectId, joueurId, cles.ToList());
            return (r.Data?.Results ?? new List<Item>()).ToDictionary(x => x.Key, x => x.Value);
        }

        public Task Ecrire(string joueurId, string cle, object valeur) =>
            _api.CloudSaveData.SetProtectedItemAsync(_ctx, _ctx.ServiceToken, _ctx.ProjectId, joueurId, new SetItemBody(cle, valeur));

        public Task EcrireSignalement(string cle, object valeur) =>
            _api.CloudSaveData.SetPrivateCustomItemAsync(_ctx, _ctx.ServiceToken, _ctx.ProjectId, Signalements, new SetItemBody(cle, valeur));

        public async Task<int> Niveau(string joueurId)
        {
            var n = await Lire<JValue>(joueurId, CleNiveau);
            return n == null ? Elo.Depart : n.Value<int>();
        }

        public async Task EcrireNiveau(string joueurId, int niveau, string pseudo)
        {
            await Ecrire(joueurId, CleNiveau, niveau);
            await _api.Leaderboards.AddLeaderboardPlayerScoreAsync(_ctx, _ctx.ServiceToken, Guid.Parse(_ctx.ProjectId), Classement, joueurId,
                new AddLeaderboardScore(niveau, new { pseudo }, null));
        }

        /// <summary>Joueurs proches au classement (pour trouver un adversaire de même niveau).</summary>
        public async Task<List<LeaderboardEntry>> Voisins(string joueurId, int nombre)
        {
            var r = await _api.Leaderboards.GetLeaderboardScoresPlayerRangeAsync(_ctx, _ctx.ServiceToken, Guid.Parse(_ctx.ProjectId), Classement, joueurId, true, nombre);
            return r.Data?.Results ?? new List<LeaderboardEntry>();
        }

        public async Task<List<LeaderboardEntry>> Meilleurs(int nombre)
        {
            var r = await _api.Leaderboards.GetLeaderboardScoresAsync(_ctx, _ctx.ServiceToken, Guid.Parse(_ctx.ProjectId), Classement, true, 0, nombre);
            return r.Data?.Results ?? new List<LeaderboardEntry>();
        }

        public static T Convertir<T>(object valeur) where T : class =>
            valeur is T t ? t : JToken.FromObject(valeur).ToObject<T>(JsonSerializer.CreateDefault());

        public static string PseudoDe(LeaderboardEntry e)
        {
            try { return e.Metadata == null ? null : JToken.FromObject(e.Metadata)["pseudo"]?.ToString(); } catch { return null; }
        }
    }

    /// <summary>Compteurs anti-abus (matchs par heure, signalements par jour), gardés dans les données protégées du joueur.</summary>
    public sealed class Quota
    {
        public long DebutHeureMs; public int Matchs;
        public long DebutJourMs; public int Signalements;

        public bool PrendreMatch(long maintenantMs, int max)
        {
            if (maintenantMs - DebutHeureMs >= 3_600_000) { DebutHeureMs = maintenantMs; Matchs = 0; }
            if (Matchs >= max) return false;
            Matchs++; return true;
        }

        public bool PrendreSignalement(long maintenantMs, int max)
        {
            if (maintenantMs - DebutJourMs >= 86_400_000) { DebutJourMs = maintenantMs; Signalements = 0; }
            if (Signalements >= max) return false;
            Signalements++; return true;
        }
    }

    public sealed class Stats { public int Victoires, Defaites; }

    public sealed class MatchDirectEnAttente { public string MatchId; public string AdversaireId; public long Graine; public long ExpireMs; public bool Utilise; }
}
