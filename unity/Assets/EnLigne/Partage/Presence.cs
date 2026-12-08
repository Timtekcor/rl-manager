namespace Kickdrive.EnLigne
{
    /// <summary>Présence d'un ami (pastille) : en ligne, en match, absent, hors ligne.</summary>
    public enum Dispo { EnLigne, EnMatch, Absent, HorsLigne }

    /// <summary>Rythme d'un match en direct, le même pour les deux joueurs : le temps de voir chaque action en 3D (≈ 1 min 40 le match).</summary>
    public static class Rythme
    {
        public const float SecondesParAction = 1.6f;
    }
}
