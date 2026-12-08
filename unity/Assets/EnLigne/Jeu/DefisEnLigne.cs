using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace Kickdrive.EnLigne.Jeu
{
    public enum EtapeDefi { Aucun, Attente, Lancement, EnMatch, Fini }

    [Serializable] sealed class MessageSalut { public string t = "salut"; public EquipePubliee equipe; }
    [Serializable] sealed class MessageFinir { public string t = "finir"; }
    [Serializable] sealed class MessageGo { public string t = "go"; public string matchId; public long graine; public EquipePubliee hote; public EquipePubliee invite; }

    /// <summary>
    /// Défi en direct entre deux amis.
    /// 1. L'hôte crée un salon privé (session Multiplayer Services, 2 places) et envoie le code à son ami (bulle « Défi »).
    /// 2. L'ami accepte : il rejoint le salon. Les deux ouvrent un canal texte Vivox propre au salon.
    /// 3. L'hôte demande la graine au serveur (PreparerMatchDirect) et envoie « go » : les deux lancent le même match.
    /// 4. Pendant le match, seules les consignes circulent (JournalMatch). À la fin, l'hôte fait valider par le serveur.
    /// Pas de Netcode ni de Relay : un match de gestion n'échange que quelques messages.
    /// </summary>
    public sealed class DefisEnLigne
    {
        public const float SecondesParAction = Rythme.SecondesParAction;

        readonly ServicesEnLigne _s;
        ISession _session;
        string _canal, _amiId;
        bool _estHote;
        MessageGo _go;
        JournalMatch _journal;
        IMoteurMatch _moteur = new MoteurSimplifie();
        float _prochaineAction;
        long _dernierSalut;

        public EtapeDefi Etape { get; private set; }
        public string Statut { get; private set; } = "";
        public EquipePubliee MonEquipe { get; set; }       // à fournir par le jeu (équipe publiée du joueur)
        public bool EstHote => _estHote;
        public int ActionCourante => _journal?.Action ?? 0;
        /// <summary>Les deux équipes et la graine du match en cours (pour la fenêtre du match).</summary>
        public EquipePubliee Hote => _go?.hote;
        public EquipePubliee Invite => _go?.invite;
        public long Graine => _go?.graine ?? 0;

        /// <summary>« Finir la manche » : quand les deux joueurs l'ont demandé, le reste du match se joue tout de suite (le résultat ne change pas : même moteur, même graine).</summary>
        public bool FinDemandee { get; private set; }
        public bool FinAdverse { get; private set; }
        public bool Accelere => FinDemandee && FinAdverse;
        const float SecondesAccelere = 0.05f;

        public void DemanderFin()
        {
            if (Etape != EtapeDefi.EnMatch || FinDemandee) return;
            FinDemandee = true;
            if (_canal != null) _ = _s.Chat.EnvoyerCanal(_canal, "KDS1:" + JsonUtility.ToJson(new MessageFinir()));
            Change?.Invoke();
        }

        /// <summary>Le match vu jusqu'à l'action en cours (pour l'affichage) : buts, tirs, arrêts, démos.</summary>
        public ResultatMatch MatchEnCours { get; private set; }
        public ResultatServeur ResultatFinal { get; private set; }

        public event Action Change;

        public DefisEnLigne(ServicesEnLigne s)
        {
            _s = s;
            _s.Chat.CanalRecu += RecuCanal;
            _s.Amis.ReponseRecue += (id, r) => { if (!r.Accepte && _estHote && _session?.Code == r.CodeSalon) { _s.Chat.MajDefi(id, r.CodeSalon, EtatDefi.Refuse); Quitter(); } };
        }

        static long Maintenant() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        /// <summary>Lance un défi depuis la conversation avec un ami.</summary>
        public async Task<string> Inviter(string amiId)
        {
            if (Etape != EtapeDefi.Aucun && Etape != EtapeDefi.Fini) return "Un défi est déjà en cours.";
            if (MonEquipe == null) return "Publiez d'abord votre équipe.";
            try
            {
                _session = await MultiplayerService.Instance.CreateSessionAsync(new SessionOptions { MaxPlayers = 2, IsPrivate = true, Name = "Défi " + _s.MonPseudo });
                _estHote = true; _amiId = amiId;
                _session.PlayerJoined += _ => { };   // l'invité se signale aussi par « salut » sur le canal
                await OuvrirCanal();
                var inv = InvitationDefi.Nouvelle(_session.Code, _s.MonPseudo, Maintenant());
                await _s.Amis.EnvoyerInvitation(amiId, inv);
                _s.Chat.AjouterDefi(amiId, inv, true);
                Passer(EtapeDefi.Attente, "En attente de votre ami…");
                return null;
            }
            catch (Exception e) { Quitter(); return "Défi impossible : " + e.Message; }
        }

        /// <summary>L'ami appuie sur « Accepter » dans la bulle de défi.</summary>
        public async Task<string> Accepter(string amiId, InvitationDefi inv)
        {
            if (!inv.EstValide(Maintenant())) { _s.Chat.MajDefi(amiId, inv.CodeSalon, EtatDefi.Expire); return "Ce défi a expiré."; }
            if (MonEquipe == null) return "Publiez d'abord votre équipe.";
            try
            {
                _session = await MultiplayerService.Instance.JoinSessionByCodeAsync(inv.CodeSalon);
                _estHote = false; _amiId = amiId;
                await OuvrirCanal();
                await _s.Amis.EnvoyerReponse(amiId, inv.CodeSalon, true);
                _s.Chat.MajDefi(amiId, inv.CodeSalon, EtatDefi.Accepte);
                Passer(EtapeDefi.Attente, "Connexion à l'hôte…");
                EnvoyerSalut();
                return null;
            }
            catch (Exception e) { Quitter(); _s.Chat.MajDefi(amiId, inv.CodeSalon, EtatDefi.Expire); return "Impossible de rejoindre : " + e.Message; }
        }

        public async Task Refuser(string amiId, InvitationDefi inv)
        {
            _s.Chat.MajDefi(amiId, inv.CodeSalon, EtatDefi.Refuse);
            try { await _s.Amis.EnvoyerReponse(amiId, inv.CodeSalon, false); } catch (Exception) { }
        }

        /// <summary>Le joueur donne une consigne pendant le match.</summary>
        public void Consigne(Consigne c) { if (Etape == EtapeDefi.EnMatch) _journal.Demander(c, Maintenant()); }

        /// <summary>Appelé à chaque image par ServicesEnLigne.</summary>
        public void Tick()
        {
            long t = Maintenant();
            if (Etape == EtapeDefi.Attente && !_estHote && t - _dernierSalut > 1500) EnvoyerSalut();
            if (Etape != EtapeDefi.EnMatch || _journal == null) return;
            _journal.Relancer(t);
            if (Time.unscaledTime < _prochaineAction) return;
            // le moteur est déterministe : rejouer avec le journal connu donne exactement les actions déjà vues
            var r = _moteur.Jouer(_go.hote, _go.invite, _go.graine, _journal.Journal);
            // fin : après la 60e action, ou après le but en or de la prolongation
            int fin = r.Evenements.Count == 0 ? MoteurSimplifie.Actions : Math.Max(MoteurSimplifie.Actions, r.Evenements.Max(e => e.Action) + 1);
            if (_journal.Action >= fin || (_journal.FinRecue && !_estHote)) { _ = Terminer(); return; }
            if (!_journal.PeutJouer(t)) return;
            _journal.AvantAction(t);
            _prochaineAction = Time.unscaledTime + (Accelere ? SecondesAccelere : SecondesParAction / _journal.Rattrapage());
            r = _moteur.Jouer(_go.hote, _go.invite, _go.graine, _journal.Journal);   // avec les consignes de cette action
            int i = _journal.Action;
            MatchEnCours = new ResultatMatch
            {
                Evenements = r.Evenements.Where(e => e.Action < i).ToList(),
                ButsA = r.Evenements.Count(e => e.Action < i && e.Type == TypeEvenement.But && e.Cote == 0),
                ButsB = r.Evenements.Count(e => e.Action < i && e.Type == TypeEvenement.But && e.Cote == 1)
            };
            Change?.Invoke();
        }

        async Task Terminer()
        {
            if (Etape != EtapeDefi.EnMatch) return;
            Passer(EtapeDefi.Fini, "Match terminé.");
            _journal.Terminer(Maintenant());
            var fin = _moteur.Jouer(_go.hote, _go.invite, _go.graine, _journal.Journal);
            MatchEnCours = fin;
            if (_estHote)
            {
                try { ResultatFinal = await _s.Serveur.ValiderMatchDirect(_go.matchId, _journal.Journal, fin.Empreinte()); }
                catch (Exception e) { Statut = "Résultat non enregistré : " + e.Message; }
            }
            await _s.Amis.DireOuJeSuis(false, "Dans les menus");
            Change?.Invoke();
            Quitter();
        }

        public void Quitter()
        {
            var canal = _canal; var session = _session;
            _canal = null; _session = null; _journal = null;
            if (canal != null) _ = _s.Chat.QuitterCanal(canal);
            if (session != null) _ = session.LeaveAsync();
            if (Etape != EtapeDefi.Fini) Passer(EtapeDefi.Aucun, "");
        }

        async Task OuvrirCanal()
        {
            _canal = "kd-" + _session.Id;
            await _s.Chat.RejoindreCanal(_canal);
        }

        void EnvoyerSalut()
        {
            _dernierSalut = Maintenant();
            if (_canal != null) _ = _s.Chat.EnvoyerCanal(_canal, "KDS1:" + JsonUtility.ToJson(new MessageSalut { equipe = MonEquipe }));
        }

        async void RecuCanal(string canal, string texte)
        {
            if (canal != _canal || string.IsNullOrEmpty(texte)) return;
            if (texte.StartsWith(CodecMatch.Prefixe)) { var m = CodecMatch.Decoder(texte); if (m != null && _journal != null) _journal.Recevoir(m, Maintenant()); return; }
            if (!texte.StartsWith("KDS1:") || texte.Length > 8000) return;
            var json = texte.Substring(5);

            if (Etape == EtapeDefi.EnMatch && json.Contains("\"finir\""))
            {
                if (!FinAdverse) { FinAdverse = true; Change?.Invoke(); }
                return;
            }
            if (_estHote && Etape == EtapeDefi.Attente && json.Contains("\"salut\""))
            {
                var salut = JsonUtility.FromJson<MessageSalut>(json);
                if (salut?.equipe == null || ValidationEquipe.Valider(salut.equipe) != null) return;
                Passer(EtapeDefi.Lancement, "Adversaire trouvé : préparation du match…");
                try
                {
                    var p = await _s.Serveur.PreparerMatchDirect(_amiId);
                    _go = new MessageGo { matchId = p.MatchId, graine = p.Graine, hote = MonEquipe, invite = salut.equipe };
                    await _s.Chat.EnvoyerCanal(_canal, "KDS1:" + JsonUtility.ToJson(_go));
                    Demarrer();
                }
                catch (Exception e) { Statut = "Le serveur refuse le match : " + e.Message; Quitter(); }
            }
            else if (!_estHote && Etape == EtapeDefi.Attente && json.Contains("\"go\""))
            {
                var go = JsonUtility.FromJson<MessageGo>(json);
                if (go?.hote == null || go.invite == null || ValidationEquipe.Valider(go.hote) != null || ValidationEquipe.Valider(go.invite) != null) return;
                _go = go;
                Demarrer();
            }
        }

        void Demarrer()
        {
            _journal = new JournalMatch(_estHote, Maintenant());
            _journal.AEnvoyer += m => { if (_canal != null) _ = _s.Chat.EnvoyerCanal(_canal, CodecMatch.Encoder(m)); };
            _journal.AutreSilencieux += _ => Statut = "Votre adversaire ne répond plus : le match continue sans lui.";
            MatchEnCours = new ResultatMatch();
            ResultatFinal = null;
            FinDemandee = FinAdverse = false;
            _prochaineAction = Time.unscaledTime + 3f;   // coup d'envoi dans 3 s
            _ = _s.Amis.DireOuJeSuis(true, "En match contre " + (_estHote ? _go.invite.Pseudo : _go.hote.Pseudo));
            Passer(EtapeDefi.EnMatch, "Coup d'envoi !");
        }

        void Passer(EtapeDefi e, string statut) { Etape = e; Statut = statut; Change?.Invoke(); }
    }
}
