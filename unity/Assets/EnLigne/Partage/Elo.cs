using System;

namespace Kickdrive.EnLigne
{
    /// <summary>Niveau des matchs classés. Calculé seulement par le serveur.</summary>
    public static class Elo
    {
        public const int Depart = 1000, K = 32, Plancher = 100;

        public static double Attendu(int moi, int adversaire) => 1.0 / (1.0 + Math.Pow(10, (adversaire - moi) / 400.0));

        /// <summary>Nouveaux niveaux (gagnant, perdant).</summary>
        public static (int gagnant, int perdant) Calculer(int gagnant, int perdant)
        {
            int d = (int)Math.Round(K * (1 - Attendu(gagnant, perdant)), MidpointRounding.AwayFromZero);
            if (d < 1) d = 1;
            return (gagnant + d, Math.Max(Plancher, perdant - d));
        }

        /// <summary>Division affichée (10 = départ, 1 = meilleure, 0 = élite) à partir du niveau.</summary>
        public static int Division(int niveau) => niveau >= 1900 ? 0 : Math.Max(1, Math.Min(10, 10 - (niveau - 1000) / 100));
    }
}
