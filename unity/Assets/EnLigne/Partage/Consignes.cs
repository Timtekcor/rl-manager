using System;

namespace Kickdrive.EnLigne
{
    public enum StyleJeu { Passes, Mixte, Solo, Aerien, Long }

    /// <summary>
    /// Une consigne pendant le match. Chaque champ est facultatif (null = inchangé).
    /// Comme lkPropre() dans la version navigateur : seules des valeurs connues passent.
    /// </summary>
    [Serializable]
    public sealed class Consigne
    {
        public int? Tempo, Pressing, Boost, Demos;   // 0, 1 ou 2
        public StyleJeu? Style;

        public bool EstVide => Tempo == null && Pressing == null && Boost == null && Demos == null && Style == null;

        public static Consigne Nettoyer(Consigne c)
        {
            if (c == null) return null;
            int? n(int? v) => v.HasValue && v.Value >= 0 && v.Value <= 2 ? v : null;
            var r = new Consigne
            {
                Tempo = n(c.Tempo), Pressing = n(c.Pressing), Boost = n(c.Boost), Demos = n(c.Demos),
                Style = c.Style.HasValue && Enum.IsDefined(typeof(StyleJeu), c.Style.Value) ? c.Style : null
            };
            return r.EstVide ? null : r;
        }
    }

    /// <summary>Réglages en cours d'une équipe pendant le match.</summary>
    public sealed class Tactique
    {
        public int Tempo = 1, Pressing = 1, Boost = 1, Demos = 1;
        public StyleJeu Style = StyleJeu.Mixte;

        public void Appliquer(Consigne c)
        {
            if (c == null) return;
            if (c.Tempo.HasValue) Tempo = c.Tempo.Value;
            if (c.Pressing.HasValue) Pressing = c.Pressing.Value;
            if (c.Boost.HasValue) Boost = c.Boost.Value;
            if (c.Demos.HasValue) Demos = c.Demos.Value;
            if (c.Style.HasValue) Style = c.Style.Value;
        }
    }

    /// <summary>Une consigne rangée par l'hôte à une action précise (même chose dans le journal envoyé au serveur).</summary>
    [Serializable]
    public sealed class EntreeJournal
    {
        public int Action;     // numéro de l'action avant laquelle la consigne s'applique
        public int Cote;       // 0 = hôte (équipe A), 1 = invité (équipe B)
        public Consigne Consigne;
        public string Id;      // identifiant unique de la demande (évite les doublons)
    }
}
