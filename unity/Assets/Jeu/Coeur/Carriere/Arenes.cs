using System;

namespace Kickdrive.Coeur.Carriere
{
    /// <summary>
    /// P25 (#431) : l'arène du match 3D, choisie d'après l'épreuve en cours. Trois arènes inventées, même terrain :
    /// « studio » (salle de diffusion néon intimiste : Opens en ligne, 2c2, 1c1, matchs hors tournoi), « pleinair » (arène
    /// extérieure au coucher du soleil : les Majors) et « finale » (grand stade couvert avec écran géant et pyrotechnie : le Mondial).
    /// Le cœur ne fait que choisir ; le dessin est dans Spectacle/Stade3D.Arenes.cs.
    /// </summary>
    public static class Arenes
    {
        public const string Studio = "studio", PleinAir = "pleinair", Finale = "finale";
        public static readonly string[] Toutes = { Studio, PleinAir, Finale };

        /// <summary>Arène d'une épreuve d'après son type (« open », « duo », « solo », « major », « worlds », null hors tournoi).</summary>
        public static string Pour(string type) => type == "worlds" ? Finale : type == "major" ? PleinAir : Studio;

        /// <summary>Arène de l'épreuve en cours de la carrière (studio s'il n'y en a pas).</summary>
        public static string EnCours(Carriere c) => Pour(c?.S?.Event?.Type);

        /// <summary>Nom d'arène de la ligne de commande (captures) : les clés, ou lan / exterieur / mondial ; null si inconnu.</summary>
        public static string Normaliser(string arg)
        {
            switch ((arg ?? "").Trim().ToLowerInvariant())
            {
                case "studio": case "lan": case "salle": return Studio;
                case "pleinair": case "exterieur": case "extérieur": case "major": return PleinAir;
                case "finale": case "mondial": case "worlds": return Finale;
                default: return null;
            }
        }

        /// <summary>
        /// Part des places occupées (0,35 à 1) : le public de la salle sur sa capacité en LAN (Circuit.LieuEnCours), un studio
        /// presque plein (public invité) sinon.
        /// </summary>
        public static double Remplissage(LieuEpreuve lieu)
        {
            if (lieu == null || !lieu.Lan || lieu.Capacite <= 0) return .85;
            return Math.Max(.35, Math.Min(1, lieu.Public / (double)lieu.Capacite));
        }

        /// <summary>Ferveur du public (0 à 1) : l'ambiance de la salle en LAN, une valeur moyenne au studio.</summary>
        public static double Ferveur(LieuEpreuve lieu) => lieu == null || !lieu.Lan ? .5 : Math.Max(0, Math.Min(1, lieu.Ambiance));
    }
}
