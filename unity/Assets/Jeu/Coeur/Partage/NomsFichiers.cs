using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace Kickdrive.Coeur.Partage
{
    /// <summary>
    /// P23 : noms des fichiers à partager, lisibles et triables : « kickdrive-{sorte}[-{club}][-s{saison}]-{aaaammjj-hhmmss}[-{suffixe}].{ext} ».
    /// Le club est réduit à des lettres ASCII sans accent (aucun caractère interdit sous Windows), et un nom déjà pris reçoit -2, -3…
    /// </summary>
    public static class NomsFichiers
    {
        public const int MAX_CLUB = 24;

        /// <summary>Texte réduit à [a-z0-9-] : accents enlevés, le reste devient un tiret, tirets en double ou au bord retirés.</summary>
        public static string Propre(string s, int max = MAX_CLUB)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var d = s.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();
            foreach (char c0 in d)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c0) == UnicodeCategory.NonSpacingMark) continue;
                char c = char.ToLowerInvariant(c0);
                if (c == 'œ') { sb.Append("oe"); continue; }
                if (c == 'æ') { sb.Append("ae"); continue; }
                if (c == 'ß') { sb.Append("ss"); continue; }
                if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9')) sb.Append(c);
                else if (sb.Length > 0 && sb[sb.Length - 1] != '-') sb.Append('-');
            }
            var r = sb.ToString().Trim('-');
            if (r.Length > max) r = r.Substring(0, max).TrimEnd('-');
            return r;
        }

        /// <summary>Nom du fichier (sans dossier). <paramref name="sorte"/> : capture, carte, clip…</summary>
        public static string Nom(string sorte, string club, int saison, DateTime quand, string ext, string suffixe = null)
        {
            var sb = new StringBuilder("kickdrive-").Append(Propre(sorte, 16) is string so && so.Length > 0 ? so : "image");
            var c = Propre(club);
            if (c.Length > 0) sb.Append('-').Append(c);
            if (saison > 0) sb.Append("-s").Append(saison.ToString(CultureInfo.InvariantCulture));
            sb.Append('-').Append(quand.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture));
            var su = Propre(suffixe, 16);
            if (su.Length > 0) sb.Append('-').Append(su);
            sb.Append('.').Append(Propre(ext, 8) is string e && e.Length > 0 ? e : "bin");
            return sb.ToString();
        }

        /// <summary>Chemin libre dans <paramref name="dossier"/> : le nom tel quel, sinon nom-2, nom-3…</summary>
        public static string Unique(string dossier, string nom, Func<string, bool> existe)
        {
            string p = Path.Combine(dossier, nom);
            if (!existe(p)) return p;
            string b = Path.GetFileNameWithoutExtension(nom), x = Path.GetExtension(nom);
            for (int i = 2; i < 10000; i++)
            {
                p = Path.Combine(dossier, b + "-" + i.ToString(CultureInfo.InvariantCulture) + x);
                if (!existe(p)) return p;
            }
            return Path.Combine(dossier, b + "-" + Guid.NewGuid().ToString("N").Substring(0, 8) + x);
        }
    }
}
