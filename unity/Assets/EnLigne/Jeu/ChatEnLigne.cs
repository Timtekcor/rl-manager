using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Unity.Services.Vivox;
using UnityEngine;

namespace Kickdrive.EnLigne.Jeu
{
    /// <summary>
    /// Bulles de discussion entre amis : messages directs Vivox, un objet Conversation par ami.
    /// Protections : seuls les amis non bloqués, filtre local (FiltreMessages) + Vivox Safe Text côté serveur,
    /// limite de débit, chat libre désactivable (il ne reste alors que les messages rapides).
    /// </summary>
    public sealed class ChatEnLigne
    {
        const string CleChatLibre = "kd_chat_libre";
        readonly AmisEnLigne _amis;
        readonly Dictionary<string, Conversation> _conversations = new Dictionary<string, Conversation>();
        readonly LimiteDebit _limite = new LimiteDebit(5, 10_000);
        bool _pret;

        public event Action<string> ConversationChange;   // id de l'ami
        public event Action<string, string> CanalRecu;    // (canal, texte) : messages de match en direct

        public ChatEnLigne(AmisEnLigne amis)
        {
            _amis = amis;
            _amis.InvitationRecue += (id, inv) => AjouterDefi(id, inv, false);
        }

        public static bool ChatLibre { get => PlayerPrefs.GetInt(CleChatLibre, 1) == 1; set { PlayerPrefs.SetInt(CleChatLibre, value ? 1 : 0); PlayerPrefs.Save(); } }

        static long Maintenant() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        public async Task DemarrerAsync(string pseudo)
        {
            if (_pret) return;
            await VivoxService.Instance.InitializeAsync();
            await VivoxService.Instance.LoginAsync(new LoginOptions { DisplayName = pseudo, EnableTTS = false });
            VivoxService.Instance.DirectedMessageReceived += Recu;
            VivoxService.Instance.ChannelMessageReceived += m => CanalRecu?.Invoke(m.ChannelName, m.MessageText);
            _pret = true;
        }

        public void Fermer() { if (_pret) { _ = VivoxService.Instance.LogoutAsync(); _pret = false; } }

        public Conversation Avec(string amiId)
        {
            if (!_conversations.TryGetValue(amiId, out var c)) _conversations[amiId] = c = new Conversation(amiId);
            return c;
        }

        public int TotalNonLus => _conversations.Values.Where(c => _amis.EstAmi(c.AmiId)).Sum(c => c.NonLus);

        /// <summary>Charge les derniers messages (historique Vivox) à l'ouverture d'une conversation.</summary>
        public async Task ChargerHistorique(string amiId)
        {
            if (!_pret) return;
            var c = Avec(amiId);
            var h = await VivoxService.Instance.GetDirectTextMessageHistoryAsync(amiId, 50);
            foreach (var m in h) c.Ajouter(VersBulle(m));
            ConversationChange?.Invoke(amiId);
        }

        /// <summary>Envoie un message. Renvoie null si c'est parti, sinon la raison du refus (à afficher).</summary>
        public async Task<string> Envoyer(string amiId, string texte, bool rapide = false)
        {
            if (!_pret) return "Hors ligne.";
            if (!_amis.EstAmi(amiId) || _amis.EstBloque(amiId)) return "Vous ne pouvez écrire qu'à vos amis.";
            if (rapide && !FiltreMessages.MessagesRapides.Contains(texte)) return "Message rapide inconnu.";
            if (!rapide && !ChatLibre) return "Le chat libre est désactivé dans les paramètres : utilisez les messages rapides.";
            string raison = null;
            var propre = rapide ? texte : FiltreMessages.Preparer(texte, out raison);
            if (propre == null) return raison;
            if (!_limite.Autoriser(Maintenant())) return "Doucement : attendez quelques secondes.";
            await VivoxService.Instance.SendDirectTextMessageAsync(amiId, propre);
            // depuis Vivox 16.13 nos propres messages reviennent par DirectedMessageReceived (FromSelf) : rien à ajouter ici
            return null;
        }

        public void MarquerLu(string amiId) { Avec(amiId).MarquerLu(Maintenant()); ConversationChange?.Invoke(amiId); }

        public void AjouterDefi(string amiId, InvitationDefi inv, bool deMoi)
        {
            var c = Avec(amiId);
            c.Ajouter(new Bulle { Id = "defi-" + inv.CodeSalon, AuteurId = deMoi ? null : amiId, DeMoi = deMoi, HeureMs = Maintenant(), Type = TypeBulle.Defi, Defi = inv,
                Texte = deMoi ? "Vous avez lancé un défi." : $"{inv.PseudoHote} vous défie en match en direct !" });
            ConversationChange?.Invoke(amiId);
        }

        public void MajDefi(string amiId, string code, EtatDefi etat) { if (Avec(amiId).MajDefi(code, etat)) ConversationChange?.Invoke(amiId); }

        // ---------- canaux de match (défis en direct) ----------
        public Task RejoindreCanal(string canal) => VivoxService.Instance.JoinGroupChannelAsync(canal, ChatCapability.TextOnly);
        public Task QuitterCanal(string canal) => VivoxService.Instance.LeaveChannelAsync(canal);
        public Task EnvoyerCanal(string canal, string texte) => VivoxService.Instance.SendChannelTextMessageAsync(canal, texte);

        void Recu(VivoxMessage m)
        {
            var ami = m.FromSelf ? m.RecipientPlayerId : m.SenderPlayerId;
            if (string.IsNullOrEmpty(ami) || (!m.FromSelf && (_amis.EstBloque(ami) || !_amis.EstAmi(ami)))) return;
            if (Avec(ami).Ajouter(VersBulle(m))) ConversationChange?.Invoke(ami);
        }

        static Bulle VersBulle(VivoxMessage m)
        {
            bool rapide = FiltreMessages.MessagesRapides.Contains(m.MessageText);
            return new Bulle
            {
                Id = m.MessageId, AuteurId = m.SenderPlayerId, DeMoi = m.FromSelf, Texte = m.MessageText,
                HeureMs = new DateTimeOffset(m.ReceivedTime.ToUniversalTime()).ToUnixTimeMilliseconds(),
                Type = rapide ? TypeBulle.Rapide : TypeBulle.Texte
            };
        }
    }
}
