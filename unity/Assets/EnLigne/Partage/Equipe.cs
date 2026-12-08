using System;
using System.Collections.Generic;
using System.Linq;

namespace Kickdrive.EnLigne
{
    public enum Poste { Attaquant, Milieu, Defenseur }

    [Serializable]
    public sealed class JoueurCarte
    {
        public string Nom;
        public int Note;      // 40 à 99
        public Poste Poste;
    }

    /// <summary>L'équipe qu'un manager publie pour être affrontée (3 titulaires).</summary>
    [Serializable]
    public sealed class EquipePubliee
    {
        public string Pseudo;
        public List<JoueurCarte> Joueurs = new List<JoueurCarte>();
        public int Chimie;    // 0 à 9, recalculée par le serveur
        public int Note;      // recalculée par le serveur : le joueur ne peut pas l'annoncer lui-même

        public int NoteCalculee() => Joueurs.Count == 0 ? 0 : (int)Math.Round(Joueurs.Average(j => j.Note), MidpointRounding.AwayFromZero);

        /// <summary>Chimie : +3 par poste différent couvert, plafonnée à 9 (règle simplifiée du prototype).</summary>
        public int ChimieCalculee() => Math.Min(9, Joueurs.Select(j => j.Poste).Distinct().Count() * 3);
    }

    public static class ValidationEquipe
    {
        public const int Titulaires = 3, NoteMin = 40, NoteMax = 99;

        /// <summary>Vérifie l'équipe et recalcule note et chimie. Renvoie null si tout va bien, sinon la raison du refus.</summary>
        public static string Valider(EquipePubliee e)
        {
            if (e == null) return "Équipe manquante.";
            if (!Pseudo.EstValide(e.Pseudo)) return Pseudo.Erreur;
            if (e.Joueurs == null || e.Joueurs.Count != Titulaires) return $"Il faut exactement {Titulaires} joueurs.";
            foreach (var j in e.Joueurs)
            {
                if (j == null || string.IsNullOrWhiteSpace(j.Nom) || j.Nom.Length > 24) return "Nom de joueur invalide.";
                if (j.Note < NoteMin || j.Note > NoteMax) return $"Note de joueur hors limites ({NoteMin} à {NoteMax}).";
                if (!Enum.IsDefined(typeof(Poste), j.Poste)) return "Poste inconnu.";
            }
            if (e.Joueurs.Select(j => j.Nom.Trim().ToLowerInvariant()).Distinct().Count() != Titulaires) return "Un joueur est en double.";
            e.Note = e.NoteCalculee();
            e.Chimie = e.ChimieCalculee();
            return null;
        }
    }
}
