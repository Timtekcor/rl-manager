using System.Collections.Generic;
using Kickdrive.EnLigne;

static class Fabrique
{
    public static EquipePubliee Equipe(string pseudo, int a, int m, int d) => new EquipePubliee
    {
        Pseudo = pseudo,
        Joueurs = new List<JoueurCarte>
        {
            new JoueurCarte { Nom = pseudo + "-A", Note = a, Poste = Poste.Attaquant },
            new JoueurCarte { Nom = pseudo + "-M", Note = m, Poste = Poste.Milieu },
            new JoueurCarte { Nom = pseudo + "-D", Note = d, Poste = Poste.Defenseur },
        }
    };

    public static EquipePubliee Valide(string pseudo, int a, int m, int d) { var e = Equipe(pseudo, a, m, d); ValidationEquipe.Valider(e); return e; }
}
