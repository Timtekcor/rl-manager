namespace Kickdrive.EnLigne
{
    /// <summary>
    /// Générateur de la version navigateur (js/commun/outils.js) : seed = seed × 16807 mod 2147483647.
    /// Calcul en entiers 64 bits : mêmes tirages sur le PC du joueur, chez l'adversaire et sur le serveur.
    /// </summary>
    public sealed class Hasard
    {
        public const long Modulo = 2147483647;
        long _graine;

        public Hasard(long graine)
        {
            _graine = graine % Modulo;
            if (_graine <= 0) _graine += Modulo - 1;
        }

        public long Graine => _graine;

        /// <summary>Entier suivant entre 1 et 2147483646.</summary>
        public long Suivant() => _graine = _graine * 16807 % Modulo;

        /// <summary>Entier entre 0 (inclus) et max (exclu), sans nombre à virgule.</summary>
        public int Entier(int max) => max <= 0 ? 0 : (int)((Suivant() - 1) % max);

        /// <summary>Vrai avec une probabilité de pourMille / 1000.</summary>
        public bool Chance(int pourMille) => Entier(1000) < pourMille;
    }
}
