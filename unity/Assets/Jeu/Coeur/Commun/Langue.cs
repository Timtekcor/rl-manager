using System.Collections.Generic;
using System.Text;

namespace Kickdrive.Coeur.Commun
{
    /// <summary>
    /// Langues du jeu (js/commun/langue.js) : tx("clé") rend le texte dans la langue choisie ; s'il manque, le français ; s'il manque partout, la clé.
    /// tx("clé", ("n", 3)) remplace {n}. Les textes viennent de Langues/fr.json et en.json (exportés du navigateur) et de Langues/unity-*.json
    /// (textes des écrans Unity qui n'existaient pas encore en fichier de langue dans le navigateur).
    /// </summary>
    public static class Langue
    {
        public static readonly (string code, string nom)[] NOMS = { ("fr", "Français"), ("en", "English") };
        static readonly Dictionary<string, Dictionary<string, string>> textes = new Dictionary<string, Dictionary<string, string>>();

        /// <summary>Langue choisie (« fr » par défaut).</summary>
        public static string Code { get; private set; } = "fr";

        /// <summary>Ajoute les textes d'un fichier JSON { "clé": "texte" } à une langue (les derniers chargés gagnent).</summary>
        public static void Charger(string code, string json)
        {
            if (!textes.TryGetValue(code, out var d)) textes[code] = d = new Dictionary<string, string>();
            var o = JsonNoeud.Lire(json).Objet;
            foreach (var k in o.Cles) if (o.Get(k) is JsonTexte t) d[k] = t.V;
        }

        public static void Choisir(string code) { if (textes.ContainsKey(code)) Code = code; }

        public static bool Existe(string cle) => textes.TryGetValue("fr", out var f) && f.ContainsKey(cle);

        public static string Tx(string cle, params (string k, object v)[] valeurs)
        {
            string s = textes.TryGetValue(Code, out var d) && d.TryGetValue(cle, out var t) ? t
                : textes.TryGetValue("fr", out var f) && f.TryGetValue(cle, out var tf) ? tf : cle;
            if (valeurs == null || valeurs.Length == 0 || s.IndexOf('{') < 0) return s;
            var sb = new StringBuilder(s.Length + 16);
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] == '{')
                {
                    int j = i + 1; while (j < s.Length && (char.IsLetterOrDigit(s[j]) || s[j] == '_')) j++;
                    if (j < s.Length && s[j] == '}' && j > i + 1)
                    {
                        string nom = s.Substring(i + 1, j - i - 1); bool fait = false;
                        foreach (var (k, v) in valeurs) if (k == nom && v != null) { sb.Append(v is double dv ? Kickdrive.Coeur.Commun.JsonNombre.EnTexte(dv) : v.ToString()); fait = true; break; }
                        if (fait) { i = j; continue; }
                    }
                }
                sb.Append(s[i]);
            }
            return sb.ToString();
        }
    }
}
