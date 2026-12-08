using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Unity.Services.Friends;
using Unity.Services.Friends.Models;
using Unity.Services.Friends.Notifications;
using UnityEngine.Scripting;

namespace Kickdrive.EnLigne.Jeu
{

    /// <summary>Un ami tel qu'affiché dans la liste.</summary>
    public sealed class Ami
    {
        public string Id;
        public string Pseudo;
        public Dispo Dispo;
        public string Activite;   // « En match contre X », « Dans les menus »…
    }

    /// <summary>Activité affichée aux amis (présence Friends).</summary>
    [Preserve, Serializable]
    public sealed class ActiviteJeu { [Preserve] public string Texte; [Preserve] public bool EnMatch; }

    /// <summary>Message structuré entre amis (service Friends) : invitations et réponses de défi.</summary>
    [Preserve, Serializable]
    public sealed class MessageAmi
    {
        [Preserve] public string type;
        [Preserve] public string CodeSalon;
        [Preserve] public string PseudoHote;
        [Preserve] public long ExpireMs;
        [Preserve] public bool Accepte;
    }

    /// <summary>
    /// Liste d'amis en ligne (service Friends d'UGS) : demandes, blocage, présence et messages de défi.
    /// Les bulles de discussion passent par Vivox (ChatEnLigne), avec filtre côté serveur.
    /// </summary>
    public sealed class AmisEnLigne
    {
        public const int MaxAmis = 100;

        public event Action Change;                                   // liste, demandes ou présence modifiées
        public event Action<string, InvitationDefi> InvitationRecue;  // (ami, invitation)
        public event Action<string, ReponseDefi> ReponseRecue;

        public bool Pret { get; private set; }

        public IReadOnlyList<Ami> Amis => Pret ? FriendsService.Instance.Friends.Select(VersAmi).OrderBy(a => a.Dispo).ThenBy(a => a.Pseudo).ToList() : new List<Ami>();
        public IReadOnlyList<Ami> DemandesRecues => Pret ? FriendsService.Instance.IncomingFriendRequests.Select(VersAmi).ToList() : new List<Ami>();
        public IReadOnlyList<Ami> DemandesEnvoyees => Pret ? FriendsService.Instance.OutgoingFriendRequests.Select(VersAmi).ToList() : new List<Ami>();
        public IReadOnlyList<Ami> Bloques => Pret ? FriendsService.Instance.Blocks.Select(VersAmi).ToList() : new List<Ami>();

        public bool EstAmi(string id) => Pret && FriendsService.Instance.Friends.Any(r => r.Member.Id == id);
        public bool EstBloque(string id) => Pret && FriendsService.Instance.Blocks.Any(r => r.Member.Id == id);
        public string PseudoDe(string id) => Amis.FirstOrDefault(a => a.Id == id)?.Pseudo ?? "Manager";

        public async Task DemarrerAsync()
        {
            if (Pret) return;
            await FriendsService.Instance.InitializeAsync();
            var f = FriendsService.Instance;
            f.RelationshipAdded += _ => Change?.Invoke();
            f.RelationshipDeleted += _ => Change?.Invoke();
            f.PresenceUpdated += _ => Change?.Invoke();
            f.MessageReceived += Recu;
            Pret = true;
            await DireOuJeSuis(false, "Dans les menus");
            Change?.Invoke();
        }

        /// <summary>Ajoute un ami par son pseudo en ligne (ex. « Turbo_77#4821 »). Renvoie un message pour le joueur.</summary>
        public async Task<string> AjouterParPseudo(string nom)
        {
            nom = (nom ?? "").Trim();
            if (nom.Length < Pseudo.Min) return Pseudo.Erreur;
            if (FriendsService.Instance.Friends.Count >= MaxAmis) return $"{MaxAmis} amis au maximum.";
            try { await FriendsService.Instance.AddFriendByNameAsync(nom); return $"Demande envoyée à {nom}."; }
            catch (Exception e) { return "Demande impossible (pseudo introuvable ?) : " + e.Message; }
        }

        /// <summary>Accepter une demande reçue = envoyer une demande en retour (le service crée l'amitié).</summary>
        public Task Accepter(string id) => FriendsService.Instance.AddFriendAsync(id);
        public Task Refuser(string id) => FriendsService.Instance.DeleteIncomingFriendRequestAsync(id);
        public Task AnnulerDemande(string id) => FriendsService.Instance.DeleteOutgoingFriendRequestAsync(id);
        public Task Retirer(string id) => FriendsService.Instance.DeleteFriendAsync(id);
        public Task Bloquer(string id) => FriendsService.Instance.AddBlockAsync(id);
        public Task Debloquer(string id) => FriendsService.Instance.DeleteBlockAsync(id);

        public Task DireOuJeSuis(bool enMatch, string texte) =>
            FriendsService.Instance.SetPresenceAsync(enMatch ? Availability.Busy : Availability.Online, new ActiviteJeu { Texte = texte, EnMatch = enMatch });

        public Task EnvoyerInvitation(string amiId, InvitationDefi i) =>
            FriendsService.Instance.MessageAsync(amiId, new MessageAmi { type = InvitationDefi.Type, CodeSalon = i.CodeSalon, PseudoHote = i.PseudoHote, ExpireMs = i.ExpireMs });

        public Task EnvoyerReponse(string amiId, string code, bool accepte) =>
            FriendsService.Instance.MessageAsync(amiId, new MessageAmi { type = ReponseDefi.Type, CodeSalon = code, Accepte = accepte });

        void Recu(IMessageReceivedEvent e)
        {
            if (EstBloque(e.UserId) || !EstAmi(e.UserId)) return;   // seuls les amis peuvent inviter
            MessageAmi m;
            try { m = e.GetAs<MessageAmi>(); } catch (Exception) { return; }
            if (m == null) return;
            if (m.type == InvitationDefi.Type)
                InvitationRecue?.Invoke(e.UserId, new InvitationDefi { CodeSalon = m.CodeSalon, PseudoHote = m.PseudoHote, ExpireMs = m.ExpireMs });
            else if (m.type == ReponseDefi.Type)
                ReponseRecue?.Invoke(e.UserId, new ReponseDefi { CodeSalon = m.CodeSalon, Accepte = m.Accepte });
        }

        static Ami VersAmi(Relationship r)
        {
            var p = r.Member?.Presence;
            ActiviteJeu act = null;
            try { act = p?.GetActivity<ActiviteJeu>(); } catch (Exception) { }
            var d = p == null ? Dispo.HorsLigne : p.Availability switch
            {
                Availability.Online => act != null && act.EnMatch ? Dispo.EnMatch : Dispo.EnLigne,
                Availability.Busy => Dispo.EnMatch,
                Availability.Away => Dispo.Absent,
                _ => Dispo.HorsLigne
            };
            return new Ami { Id = r.Member?.Id, Pseudo = r.Member?.Profile?.Name ?? "Manager", Dispo = d, Activite = d == Dispo.HorsLigne ? null : act?.Texte };
        }
    }
}
