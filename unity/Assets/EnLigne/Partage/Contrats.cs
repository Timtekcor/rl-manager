using System;
using System.Collections.Generic;

namespace Kickdrive.EnLigne
{
    /// <summary>
    /// Ce qu'échangent le jeu et le code serveur (Cloud Code). Champs publics : lus de la même façon par Unity et par le serveur.
    /// Les noms des fonctions serveur sont ici pour éviter les fautes de frappe des deux côtés.
    /// </summary>
    public static class FonctionsServeur
    {
        public const string Module = "KickdriveEnLigne";
        public const string PublierEquipe = "PublierEquipe";
        public const string ChercherAdversaire = "ChercherAdversaire";
        public const string JouerMatch = "JouerMatch";
        public const string PreparerMatchDirect = "PreparerMatchDirect";
        public const string ValiderMatchDirect = "ValiderMatchDirect";
        public const string Classement = "Classement";
        public const string Signaler = "Signaler";
        public const string MonProfil = "MonProfil";
    }

    [Serializable] public sealed class ReponsePublication { public int Note; public int Chimie; public int Niveau; public int Division; }

    [Serializable] public sealed class AdversaireTrouve { public string JoueurId; public int Niveau; public EquipePubliee Equipe; }

    /// <summary>Résultat calculé par le serveur. Avec la graine, le jeu rejoue exactement le même match à l'écran.</summary>
    [Serializable]
    public sealed class ResultatServeur
    {
        public string MatchId;
        public long Graine;
        public int ButsMoi, ButsAdversaire;
        public bool Victoire;
        public int AncienNiveau, NouveauNiveau, Division;
        public long Empreinte;
        public bool EmpreinteConforme = true;   // match en direct : l'écran de l'hôte a-t-il vu le même match ?
        public EquipePubliee EquipeAdversaire;
    }

    [Serializable] public sealed class MatchDirectPrepare { public string MatchId; public long Graine; public long ExpireMs; }

    [Serializable] public sealed class LigneClassement { public int Rang; public string JoueurId; public string Pseudo; public int Niveau; public int Division; }

    [Serializable] public sealed class Profil { public int Niveau; public int Division; public int Victoires; public int Defaites; public bool EquipePubliee; }

    public enum MotifSignalement { Insulte, Harcelement, Triche, PseudoInapproprie, Autre }
}
