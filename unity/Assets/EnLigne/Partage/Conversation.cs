using System;
using System.Collections.Generic;
using System.Linq;

namespace Kickdrive.EnLigne
{
    public enum TypeBulle { Texte, Rapide, Defi, Systeme }

    public sealed class Bulle
    {
        public string Id;
        public string AuteurId;
        public string Texte;
        public long HeureMs;      // heure d'envoi (millisecondes Unix)
        public bool DeMoi;
        public TypeBulle Type;
        public InvitationDefi Defi;   // seulement pour TypeBulle.Defi
        /// <summary>Première bulle d'une suite du même auteur : on y affiche le nom et l'heure.</summary>
        public bool DebutGroupe;
        /// <summary>Dernière bulle d'une suite : on lui dessine la « queue » de bulle.</summary>
        public bool FinGroupe;
    }

    /// <summary>
    /// Conversation avec un ami, telle qu'affichée en bulles dans l'onglet Liste d'amis.
    /// Pure logique (tri, doublons, non-lus, regroupement) : l'affichage est dans Unity (ListeAmisVue).
    /// </summary>
    public sealed class Conversation
    {
        public const int MaxBulles = 200;
        public const long EcartGroupeMs = 2 * 60 * 1000;

        public string AmiId { get; }
        public long LuJusquaMs { get; private set; }
        readonly List<Bulle> _bulles = new List<Bulle>();
        readonly HashSet<string> _ids = new HashSet<string>();

        public Conversation(string amiId) { AmiId = amiId; }

        public IReadOnlyList<Bulle> Bulles => _bulles;

        /// <summary>Ajoute une bulle (ignorée si déjà reçue). Renvoie vrai si elle est nouvelle.</summary>
        public bool Ajouter(Bulle b)
        {
            if (b == null || string.IsNullOrEmpty(b.Id) || !_ids.Add(b.Id)) return false;
            int i = _bulles.Count;
            while (i > 0 && _bulles[i - 1].HeureMs > b.HeureMs) i--;
            _bulles.Insert(i, b);
            while (_bulles.Count > MaxBulles) { _ids.Remove(_bulles[0].Id); _bulles.RemoveAt(0); }
            if (b.DeMoi && b.HeureMs > LuJusquaMs) LuJusquaMs = b.HeureMs;   // répondre = avoir lu
            Regrouper();
            return true;
        }

        /// <summary>Met à jour l'état d'une invitation de défi déjà affichée (acceptée, refusée…).</summary>
        public bool MajDefi(string codeSalon, EtatDefi etat)
        {
            var b = _bulles.LastOrDefault(x => x.Type == TypeBulle.Defi && x.Defi != null && x.Defi.CodeSalon == codeSalon);
            if (b == null) return false;
            b.Defi.Etat = etat;
            return true;
        }

        public int NonLus => _bulles.Count(b => !b.DeMoi && b.HeureMs > LuJusquaMs);
        public void MarquerLu(long maintenantMs) { if (maintenantMs > LuJusquaMs) LuJusquaMs = maintenantMs; }
        public Bulle Derniere => _bulles.Count == 0 ? null : _bulles[_bulles.Count - 1];

        void Regrouper()
        {
            for (int i = 0; i < _bulles.Count; i++)
            {
                var b = _bulles[i];
                var p = i > 0 ? _bulles[i - 1] : null;
                var s = i < _bulles.Count - 1 ? _bulles[i + 1] : null;
                b.DebutGroupe = p == null || p.DeMoi != b.DeMoi || b.HeureMs - p.HeureMs > EcartGroupeMs || p.Type == TypeBulle.Defi || b.Type == TypeBulle.Defi;
                b.FinGroupe = s == null || s.DeMoi != b.DeMoi || s.HeureMs - b.HeureMs > EcartGroupeMs || s.Type == TypeBulle.Defi || b.Type == TypeBulle.Defi;
            }
        }

        /// <summary>Séparateur de jour entre les bulles : « Aujourd'hui », « Hier », « 3 déc. ».</summary>
        public static string Jour(long heureMs, long maintenantMs, TimeSpan decalage)
        {
            var t = DateTimeOffset.FromUnixTimeMilliseconds(heureMs).ToOffset(decalage).Date;
            var n = DateTimeOffset.FromUnixTimeMilliseconds(maintenantMs).ToOffset(decalage).Date;
            if (t == n) return "Aujourd'hui";
            if (t == n.AddDays(-1)) return "Hier";
            string[] mois = { "janv.", "févr.", "mars", "avr.", "mai", "juin", "juil.", "août", "sept.", "oct.", "nov.", "déc." };
            return $"{t.Day} {mois[t.Month - 1]}";
        }

        /// <summary>Vrai si la bulle i commence un nouveau jour (pour afficher le séparateur).</summary>
        public bool NouveauJour(int i, TimeSpan decalage) =>
            i == 0 || DateTimeOffset.FromUnixTimeMilliseconds(_bulles[i].HeureMs).ToOffset(decalage).Date != DateTimeOffset.FromUnixTimeMilliseconds(_bulles[i - 1].HeureMs).ToOffset(decalage).Date;

        /// <summary>Texte court de l'heure (« 14:05 », « Hier », « 3 déc. ») pour l'en-tête des bulles.</summary>
        public static string Heure(long heureMs, long maintenantMs, TimeSpan decalage)
        {
            var t = DateTimeOffset.FromUnixTimeMilliseconds(heureMs).ToOffset(decalage);
            var n = DateTimeOffset.FromUnixTimeMilliseconds(maintenantMs).ToOffset(decalage);
            if (t.Date == n.Date) return t.ToString("HH:mm");
            if (t.Date == n.Date.AddDays(-1)) return "Hier " + t.ToString("HH:mm");
            string[] mois = { "janv.", "févr.", "mars", "avr.", "mai", "juin", "juil.", "août", "sept.", "oct.", "nov.", "déc." };
            return $"{t.Day} {mois[t.Month - 1]}";
        }
    }

    public enum EtatDefi { Envoye, Accepte, Refuse, Expire, Annule }

    /// <summary>
    /// Invitation à un match en direct, envoyée à un ami (message Friends) et affichée en bulle spéciale.
    /// Champs publics : sérialisable par Unity (JsonUtility, Newtonsoft) et par le serveur.
    /// </summary>
    [Serializable]
    public sealed class InvitationDefi
    {
        public const string Type = "defi";
        public const long DureeMs = 5 * 60 * 1000;

        public string type = Type;
        public string CodeSalon;     // code de la session Multiplayer Services
        public string PseudoHote;
        public long ExpireMs;
        public EtatDefi Etat = EtatDefi.Envoye;

        public static InvitationDefi Nouvelle(string code, string pseudo, long maintenantMs) =>
            new InvitationDefi { CodeSalon = code, PseudoHote = pseudo, ExpireMs = maintenantMs + DureeMs };

        public bool EstValide(long maintenantMs) =>
            type == Type && Etat == EtatDefi.Envoye && maintenantMs < ExpireMs &&
            !string.IsNullOrEmpty(CodeSalon) && CodeSalon.Length <= 16 && CodeSalon.All(char.IsLetterOrDigit);
    }

    /// <summary>Réponse à une invitation (message Friends en retour).</summary>
    [Serializable]
    public sealed class ReponseDefi
    {
        public const string Type = "defi-reponse";
        public string type = Type;
        public string CodeSalon;
        public bool Accepte;
    }
}
