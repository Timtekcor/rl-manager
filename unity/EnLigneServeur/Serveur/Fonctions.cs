using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;

namespace Kickdrive.EnLigne.Serveur
{
    /// <summary>
    /// Les fonctions appelées par le jeu. Règle d'or : le serveur ne croit jamais un chiffre envoyé par le jeu.
    /// Il relit les équipes dans ses propres données, tire la graine lui-même et rejoue le match.
    /// </summary>
    public class Fonctions
    {
        public const int MatchsParHeure = 30, SignalementsParJour = 10;
        readonly ILogger<Fonctions> _log;

        public Fonctions(ILogger<Fonctions> log) { _log = log; }

        static long Maintenant() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        static long NouvelleGraine() => RandomNumberGenerator.GetInt32(1, int.MaxValue);

        [CloudCodeFunction(FonctionsServeur.PublierEquipe)]
        public async Task<ReponsePublication> PublierEquipe(IExecutionContext ctx, IGameApiClient api, EquipePubliee equipe)
        {
            var erreur = ValidationEquipe.Valider(equipe);
            if (erreur != null) throw new Exception(erreur);
            var s = new Stockage(ctx, api);
            await s.Ecrire(ctx.PlayerId, Stockage.CleEquipe, equipe);
            int niveau = await s.Niveau(ctx.PlayerId);
            await s.EcrireNiveau(ctx.PlayerId, niveau, equipe.Pseudo);   // entre au classement dès la première publication
            return new ReponsePublication { Note = equipe.Note, Chimie = equipe.Chimie, Niveau = niveau, Division = Elo.Division(niveau) };
        }

        [CloudCodeFunction(FonctionsServeur.ChercherAdversaire)]
        public async Task<AdversaireTrouve> ChercherAdversaire(IExecutionContext ctx, IGameApiClient api)
        {
            var s = new Stockage(ctx, api);
            var voisins = (await s.Voisins(ctx.PlayerId, 10)).Where(v => v.PlayerId != ctx.PlayerId).ToList();
            if (voisins.Count == 0) voisins = (await s.Meilleurs(50)).Where(v => v.PlayerId != ctx.PlayerId).ToList();
            // essaie quelques voisins au hasard jusqu'à trouver une équipe publiée
            foreach (var v in voisins.OrderBy(_ => RandomNumberGenerator.GetInt32(int.MaxValue)).Take(5))
            {
                var eq = await s.Lire<EquipePubliee>(v.PlayerId, Stockage.CleEquipe);
                if (eq != null && ValidationEquipe.Valider(eq) == null)
                    return new AdversaireTrouve { JoueurId = v.PlayerId, Niveau = (int)v.Score, Equipe = eq };
            }
            return null;   // personne pour l'instant : le jeu propose un adversaire de l'ordinateur
        }

        /// <summary>Match contre l'équipe publiée d'un autre manager (asynchrone). Résultat et niveaux calculés ici.</summary>
        [CloudCodeFunction(FonctionsServeur.JouerMatch)]
        public async Task<ResultatServeur> JouerMatch(IExecutionContext ctx, IGameApiClient api, IMoteurMatch moteur, string adversaireId)
        {
            if (string.IsNullOrEmpty(adversaireId) || adversaireId == ctx.PlayerId) throw new Exception("Adversaire invalide.");
            var s = new Stockage(ctx, api);
            await PrendreQuotaMatch(s, ctx.PlayerId);
            var (moi, adv) = await DeuxEquipes(s, ctx.PlayerId, adversaireId);
            long graine = NouvelleGraine();
            var r = moteur.Jouer(moi, adv, graine, null);
            var res = await Enregistrer(s, ctx.PlayerId, moi.Pseudo, adversaireId, adv.Pseudo, r.Vainqueur == 0);
            res.MatchId = "a-" + graine; res.Graine = graine; res.ButsMoi = r.ButsA; res.ButsAdversaire = r.ButsB;
            res.Empreinte = r.Empreinte(); res.EquipeAdversaire = adv;
            return res;
        }

        /// <summary>L'hôte d'un match en direct demande la graine au serveur avant le coup d'envoi.</summary>
        [CloudCodeFunction(FonctionsServeur.PreparerMatchDirect)]
        public async Task<MatchDirectPrepare> PreparerMatchDirect(IExecutionContext ctx, IGameApiClient api, string adversaireId)
        {
            if (string.IsNullOrEmpty(adversaireId) || adversaireId == ctx.PlayerId) throw new Exception("Adversaire invalide.");
            var s = new Stockage(ctx, api);
            await PrendreQuotaMatch(s, ctx.PlayerId);
            await DeuxEquipes(s, ctx.PlayerId, adversaireId);   // les deux doivent avoir une équipe publiée
            var m = new MatchDirectEnAttente { MatchId = Guid.NewGuid().ToString("N"), AdversaireId = adversaireId, Graine = NouvelleGraine(), ExpireMs = Maintenant() + 30 * 60_000 };
            await s.Ecrire(ctx.PlayerId, Stockage.CleMatchDirect, m);
            return new MatchDirectPrepare { MatchId = m.MatchId, Graine = m.Graine, ExpireMs = m.ExpireMs };
        }

        /// <summary>
        /// Fin d'un match en direct : l'hôte envoie le journal des consignes. Le serveur rejoue le match avec la graine
        /// qu'il a lui-même tirée et les équipes qu'il a en mémoire ; c'est son résultat qui compte.
        /// </summary>
        [CloudCodeFunction(FonctionsServeur.ValiderMatchDirect)]
        public async Task<ResultatServeur> ValiderMatchDirect(IExecutionContext ctx, IGameApiClient api, IMoteurMatch moteur,
            string matchId, List<EntreeJournal> journal, long empreinte)
        {
            var s = new Stockage(ctx, api);
            var m = await s.Lire<MatchDirectEnAttente>(ctx.PlayerId, Stockage.CleMatchDirect);
            if (m == null || m.MatchId != matchId || m.Utilise) throw new Exception("Match inconnu ou déjà validé.");
            if (Maintenant() > m.ExpireMs) throw new Exception("Match expiré.");
            var propre = (journal ?? new List<EntreeJournal>()).Take(500)
                .Where(e => e != null && (e.Cote == 0 || e.Cote == 1) && e.Action >= 0 && e.Action < 500)
                .Select(e => new EntreeJournal { Action = e.Action, Cote = e.Cote, Id = e.Id, Consigne = Consigne.Nettoyer(e.Consigne) })
                .Where(e => e.Consigne != null).ToList();
            var (moi, adv) = await DeuxEquipes(s, ctx.PlayerId, m.AdversaireId);
            var r = moteur.Jouer(moi, adv, m.Graine, propre);
            m.Utilise = true;
            await s.Ecrire(ctx.PlayerId, Stockage.CleMatchDirect, m);
            var res = await Enregistrer(s, ctx.PlayerId, moi.Pseudo, m.AdversaireId, adv.Pseudo, r.Vainqueur == 0);
            res.MatchId = m.MatchId; res.Graine = m.Graine; res.ButsMoi = r.ButsA; res.ButsAdversaire = r.ButsB;
            res.Empreinte = r.Empreinte(); res.EmpreinteConforme = res.Empreinte == empreinte; res.EquipeAdversaire = adv;
            if (!res.EmpreinteConforme) _log.LogWarning("Match direct {MatchId} : empreinte différente (hôte {Hote}).", m.MatchId, ctx.PlayerId);
            return res;
        }

        [CloudCodeFunction(FonctionsServeur.Classement)]
        public async Task<List<LigneClassement>> Classement(IExecutionContext ctx, IGameApiClient api, int nombre)
        {
            var s = new Stockage(ctx, api);
            return (await s.Meilleurs(Math.Max(1, Math.Min(100, nombre)))).Select(e => new LigneClassement
            {
                Rang = e.Rank + 1, JoueurId = e.PlayerId, Pseudo = Stockage.PseudoDe(e) ?? "Manager", Niveau = (int)e.Score, Division = Elo.Division((int)e.Score)
            }).ToList();
        }

        [CloudCodeFunction(FonctionsServeur.MonProfil)]
        public async Task<Profil> MonProfil(IExecutionContext ctx, IGameApiClient api)
        {
            var s = new Stockage(ctx, api);
            var d = await s.LirePlusieurs(ctx.PlayerId, Stockage.CleNiveau, Stockage.CleStats, Stockage.CleEquipe);
            int niveau = d.TryGetValue(Stockage.CleNiveau, out var n) ? Convert.ToInt32(n.ToString()) : Elo.Depart;
            var st = d.TryGetValue(Stockage.CleStats, out var x) ? Stockage.Convertir<Stats>(x) : new Stats();
            return new Profil { Niveau = niveau, Division = Elo.Division(niveau), Victoires = st.Victoires, Defaites = st.Defaites, EquipePubliee = d.ContainsKey(Stockage.CleEquipe) };
        }

        /// <summary>Signalement d'un joueur (message, pseudo, triche). Gardé côté serveur et envoyé au salon Discord de modération.</summary>
        [CloudCodeFunction(FonctionsServeur.Signaler)]
        public async Task<bool> Signaler(IExecutionContext ctx, IGameApiClient api, HttpClient http, string cibleId, MotifSignalement motif, string extrait)
        {
            if (string.IsNullOrEmpty(cibleId) || cibleId == ctx.PlayerId) throw new Exception("Signalement invalide.");
            var s = new Stockage(ctx, api);
            var q = await s.Lire<Quota>(ctx.PlayerId, Stockage.CleQuota) ?? new Quota();
            if (!q.PrendreSignalement(Maintenant(), SignalementsParJour)) throw new Exception("Trop de signalements aujourd'hui.");
            await s.Ecrire(ctx.PlayerId, Stockage.CleQuota, q);
            var texte = (extrait ?? "").Length > 500 ? extrait.Substring(0, 500) : extrait ?? "";
            var cle = $"s{Maintenant()}_{ctx.PlayerId.Substring(0, Math.Min(8, ctx.PlayerId.Length))}";
            await s.EcrireSignalement(cle, new { auteur = ctx.PlayerId, cible = cibleId, motif = motif.ToString(), extrait = texte, date = DateTimeOffset.UtcNow });
            await PrevenirDiscord(ctx, api, http, $"🚩 Signalement **{motif}**\nCible : `{cibleId}`\nPar : `{ctx.PlayerId}`\nExtrait : {texte.Replace("@", "@​")}\nClé : `{cle}`");
            return true;
        }

        // ---------- outils ----------

        static async Task PrendreQuotaMatch(Stockage s, string joueurId)
        {
            var q = await s.Lire<Quota>(joueurId, Stockage.CleQuota) ?? new Quota();
            if (!q.PrendreMatch(Maintenant(), MatchsParHeure)) throw new Exception("Trop de matchs en une heure : réessayez plus tard.");
            await s.Ecrire(joueurId, Stockage.CleQuota, q);
        }

        static async Task<(EquipePubliee moi, EquipePubliee adv)> DeuxEquipes(Stockage s, string moiId, string advId)
        {
            var moi = await s.Lire<EquipePubliee>(moiId, Stockage.CleEquipe) ?? throw new Exception("Publiez d'abord votre équipe.");
            var adv = await s.Lire<EquipePubliee>(advId, Stockage.CleEquipe) ?? throw new Exception("L'adversaire n'a pas d'équipe publiée.");
            if (ValidationEquipe.Valider(moi) != null || ValidationEquipe.Valider(adv) != null) throw new Exception("Équipe invalide.");
            return (moi, adv);
        }

        static async Task<ResultatServeur> Enregistrer(Stockage s, string moiId, string moiPseudo, string advId, string advPseudo, bool victoire)
        {
            int nMoi = await s.Niveau(moiId), nAdv = await s.Niveau(advId);
            var (g, p) = victoire ? Elo.Calculer(nMoi, nAdv) : Elo.Calculer(nAdv, nMoi);
            int nouveauMoi = victoire ? g : p, nouveauAdv = victoire ? p : g;
            await s.EcrireNiveau(moiId, nouveauMoi, moiPseudo);
            await s.EcrireNiveau(advId, nouveauAdv, advPseudo);
            await AjouterStat(s, moiId, victoire);
            await AjouterStat(s, advId, !victoire);
            return new ResultatServeur { Victoire = victoire, AncienNiveau = nMoi, NouveauNiveau = nouveauMoi, Division = Elo.Division(nouveauMoi) };
        }

        static async Task AjouterStat(Stockage s, string joueurId, bool victoire)
        {
            var st = await s.Lire<Stats>(joueurId, Stockage.CleStats) ?? new Stats();
            if (victoire) st.Victoires++; else st.Defaites++;
            await s.Ecrire(joueurId, Stockage.CleStats, st);
        }

        /// <summary>Adresse du webhook dans le Secret Manager d'UGS (clé WEBHOOK_MODERATION), jamais dans le code.</summary>
        async Task PrevenirDiscord(IExecutionContext ctx, IGameApiClient api, HttpClient http, string message)
        {
            try
            {
                var secret = await api.SecretManager.GetSecret(ctx, "WEBHOOK_MODERATION");
                var url = secret?.Value;
                if (string.IsNullOrEmpty(url)) return;
                var corps = JsonConvert.SerializeObject(new { content = message, allowed_mentions = new { parse = new string[0] } });
                await http.PostAsync(url, new StringContent(corps, Encoding.UTF8, "application/json"));
            }
            catch (Exception e) { _log.LogWarning("Webhook de modération indisponible : {Erreur}", e.Message); }
        }
    }
}
