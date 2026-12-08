using System.Text;

namespace Kickdrive.EnLigne
{
    /// <summary>
    /// Prépare le texte d'une bulle pour qu'il reste dans son cadre : UI Toolkit ne coupe les lignes
    /// qu'aux espaces, donc un mot très long (« aaaaaaaa… », une suite d'émojis) sortirait de la bulle.
    /// On glisse une espace sans largeur (U+200B) tous les <see cref="Tranche"/> caractères d'un mot trop long :
    /// invisible, mais la ligne peut s'y couper.
    /// </summary>
    public static class TexteBulle
    {
        public const int Tranche = 18;
        const char Coupure = '​';

        public static string Preparer(string texte)
        {
            if (string.IsNullOrEmpty(texte)) return texte ?? "";
            var sb = new StringBuilder(texte.Length + 8);
            int mot = 0;
            foreach (var c in texte)
            {
                if (char.IsWhiteSpace(c)) { mot = 0; sb.Append(c); continue; }
                if (mot >= Tranche && !char.IsLowSurrogate(c)) { sb.Append(Coupure); mot = 0; }
                sb.Append(c); mot++;
            }
            return sb.ToString();
        }
    }
}
