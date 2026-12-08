using System.Globalization;

namespace Kickdrive.EnLigne
{
    /// <summary>Règle de pseudo de la version navigateur (js/ecrans/profil-amis.js) : 3 à 16 lettres, chiffres, _ . -</summary>
    public static class Pseudo
    {
        public const int Min = 3, Max = 16;
        public const string Erreur = "Pseudo : 3 à 16 caractères (lettres, chiffres, _ . -).";

        public static bool EstValide(string p)
        {
            if (string.IsNullOrEmpty(p)) return false;
            var e = StringInfo.GetTextElementEnumerator(p);
            int n = 0;
            while (e.MoveNext())
            {
                n++;
                var s = e.GetTextElement();
                if (s.Length != 1) return false;
                char c = s[0];
                if (!(char.IsLetterOrDigit(c) || c == '_' || c == '.' || c == '-')) return false;
            }
            return n >= Min && n <= Max && !FiltreMessages.ContientMotInterdit(p);
        }
    }
}
