using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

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
            modeles = null;
        }

        public static void Choisir(string code) { if (textes.ContainsKey(code)) Code = code; }

        public static bool Existe(string cle) => textes.TryGetValue("fr", out var f) && f.ContainsKey(cle);

        public static string Tx(string cle, params (string k, object v)[] valeurs) => TxDans(Code, cle, valeurs);

        /// <summary>Texte en français quelle que soit la langue choisie : le cœur écrit ses messages en français (voir plus bas),
        /// les écrans les traduisent à l'affichage avec le modèle « coeur.* » correspondant.</summary>
        public static string TxFr(string cle, params (string k, object v)[] valeurs) => TxDans("fr", cle, valeurs);

        static string TxDans(string code, string cle, (string k, object v)[] valeurs)
        {
            string s = textes.TryGetValue(code, out var d) && d.TryGetValue(cle, out var t) ? t
                : textes.TryGetValue("fr", out var f) && f.TryGetValue(cle, out var tf) ? tf : cle;
            if (valeurs == null || valeurs.Length == 0 || s.IndexOf('{') < 0) return s;
            var sb = new StringBuilder(s.Length + 16);
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] == '{')
                {
                    int j = i + 1; while (j < s.Length && (char.IsLetterOrDigit(s[j]) || s[j] == '_')) j++;
                    // pluriel : {n|semaine|semaines} rend la première forme pour 1 (et 0 en français), la seconde sinon
                    int fin = j < s.Length && s[j] == '|' && j > i + 1 ? s.IndexOf('}', j) : -1;
                    if (fin > 0)
                    {
                        string nom = s.Substring(i + 1, j - i - 1); var formes = s.Substring(j + 1, fin - j - 1).Split('|'); bool fait = false;
                        foreach (var (k, v) in valeurs)
                            if (k == nom && v != null && Nombre(v, out double x))
                            {
                                bool un = code == "fr" ? System.Math.Abs(x) < 2 : x == 1;
                                sb.Append(formes[un || formes.Length < 2 ? 0 : 1]); fait = true; break;
                            }
                        if (fait) { i = fin; continue; }
                    }
                    if (j < s.Length && s[j] == '}' && j > i + 1)
                    {
                        string nom = s.Substring(i + 1, j - i - 1); bool fait = false;
                        foreach (var (k, v) in valeurs)
                            if (k == nom && v != null)
                            {
                                string val = v is double dv ? Kickdrive.Coeur.Commun.JsonNombre.EnTexte(dv) : v.ToString();
                                if (code == "fr") Elider(sb, val);
                                sb.Append(val); fait = true; break;
                            }
                        if (fait) { i = j; continue; }
                    }
                }
                sb.Append(s[i]);
            }
            return sb.ToString();
        }

        /* ---------- élision française ---------- */
        /// <summary>Mots qui s'élident devant une voyelle : « de Ember » → « d’Ember », « le Oxyey » → « l’Oxyey », « que Ember » → « qu’Ember ».</summary>
        static readonly string[] ELIDES = { "de", "le", "que", "De", "Le", "Que" };

        /// <summary>Vrai si le mot commence par une voyelle (h et y exclus : « de Hexito », « de Yanis » ne s'élident pas).</summary>
        public static bool Voyelle(string mot) => !string.IsNullOrEmpty(mot) && "AEIOUaeiouÀÂÄÆÉÈÊËÎÏÔÖŒÙÛÜàâäæéèêëîïôöœùûü".IndexOf(mot[0]) >= 0;

        /// <summary>« de » + nom, élidé devant une voyelle (en français) : De("Ember") → « d’Ember », De("Cyclone") → « de Cyclone ».</summary>
        public static string De(string nom) => Mot("de", nom);
        /// <summary>« le » + nom, élidé devant une voyelle (en français) : Le("Ember") → « l’Ember ».</summary>
        public static string Le(string nom) => Mot("le", nom);

        /// <summary>Le mot suivi du nom, élidé (« d’ », « l’ », « qu’ ») si le nom commence par une voyelle et que la langue est le français.</summary>
        public static string Mot(string mot, string nom) => Code == "fr" && Voyelle(nom) && System.Array.IndexOf(ELIDES, mot) >= 0
            ? mot.Substring(0, mot.Length - 1) + "’" + nom : mot + " " + nom;

        /// <summary>Dans un modèle français, « de {c} » devient « d’Ember » quand la valeur commence par une voyelle (le texte avant est déjà écrit).</summary>
        static void Elider(StringBuilder sb, string val)
        {
            int n = sb.Length;
            if (n < 3 || sb[n - 1] != ' ' || !Voyelle(val)) return;
            foreach (var m in ELIDES)
            {
                int d = n - 1 - m.Length;
                if (d < 0) continue;
                bool ok = true;
                for (int i = 0; i < m.Length && ok; i++) ok = sb[d + i] == m[i];
                // le mot entier seulement : début du texte ou après une espace, une apostrophe, un guillemet ou une parenthèse
                if (!ok || d > 0 && !(char.IsWhiteSpace(sb[d - 1]) || "«(\"’'".IndexOf(sb[d - 1]) >= 0)) continue;
                sb.Length = n - 2; sb.Append('’');
                return;
            }
        }

        /// <summary>Nombre décimal dans la langue choisie (« 1,53 » en français, « 1.53 » en anglais), au plus dec décimales.</summary>
        public static string Nombre(double v, int dec)
        {
            string f = dec <= 0 ? "0" : "0." + new string('#', dec);
            string t = System.Math.Round(v, System.Math.Max(0, dec)).ToString(f, System.Globalization.CultureInfo.InvariantCulture);
            return Code == "fr" ? t.Replace('.', ',') : t;
        }

        static bool Nombre(object v, out double x)
        {
            switch (v)
            {
                case int a: x = a; return true;
                case long a: x = a; return true;
                case double a: x = a; return true;
                case float a: x = a; return true;
                case decimal a: x = (double)a; return true;
                case string t: return double.TryParse(t.Replace(',', '.').Replace("\u00A0", "").Replace(" ", ""), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out x);
                default: x = 0; return false;
            }
        }

        /* ---------- textes écrits par le cœur (P2, #413) ----------
           Le cœur écrit ses messages, objectifs, lignes de finances et actions du match en français, comme le navigateur, et la sauvegarde
           les garde tels quels (identique à la référence). Les écrans les traduisent à l'affichage : chaque clé « coeur.* » de unity-fr.json
           est un modèle (« {a} quitte le club ») reconnu dans le texte français, puis rendu avec le même modèle de la langue choisie.
           Les valeurs reconnues sont traduites à leur tour (objectif entre « », nom d'un tournoi…). Sinon on découpe le texte en morceaux
           (« · ») ou en phrases. Ce qui n'est reconnu nulle part reste tel quel. */
        const string PREFIXE = "coeur.";
        sealed class Modele { public string Cle; public Regex Rx; public string[] Noms; public int Lettres; }
        static List<Modele> modeles;
        static Dictionary<string, string> exacts;
        static readonly Regex PLACE = new Regex(@"\{(\w+)(?:\|([^{}]*))?\}"), PHRASES = new Regex(@"(?<=[.!?])\s+");

        static void Compiler()
        {
            modeles = new List<Modele>(); exacts = new Dictionary<string, string>();
            if (!textes.TryGetValue("fr", out var fr)) return;
            foreach (var kv in fr)
            {
                if (!kv.Key.StartsWith(PREFIXE, System.StringComparison.Ordinal)) continue;
                string f = kv.Value;
                if (f.IndexOf('{') < 0) { exacts[f] = kv.Key; continue; }
                var rx = new StringBuilder("^"); var noms = new List<string>(); int lettres = 0, i = 0;
                foreach (System.Text.RegularExpressions.Match m in PLACE.Matches(f))
                {
                    string lit = f.Substring(i, m.Index - i); rx.Append(ElisionRx(lit)); lettres += lit.Length;
                    string n = m.Groups[1].Value;
                    // pluriel {n|saison|saisons} : l'une ou l'autre forme (la valeur n est reconnue ailleurs dans le modèle)
                    if (m.Groups[2].Success)
                    {
                        rx.Append("(?:" + string.Join("|", m.Groups[2].Value.Split('|').Select(Regex.Escape).OrderByDescending(x => x.Length)) + ")");
                        i = m.Index + m.Length; continue;
                    }
                    // une valeur ne traverse ni « · » ni une fin de phrase
                    if (noms.Contains(n)) rx.Append(@"\k<" + n + ">"); else { rx.Append("(?<" + n + @">(?:(?!\. )[^·])*?)"); noms.Add(n); }
                    i = m.Index + m.Length;
                }
                string fin = f.Substring(i); rx.Append(Regex.Escape(fin)).Append('$'); lettres += fin.Length;
                modeles.Add(new Modele { Cle = kv.Key, Rx = new Regex(rx.ToString(), RegexOptions.CultureInvariant), Noms = noms.ToArray(), Lettres = lettres });
            }
            // les ajouts en fin de texte (« coeur.suf.* » : « {a}, danger ! », « {a} (passe de {b}) »…) d'abord, puis le modèle le plus précis
            modeles = modeles.OrderByDescending(m => m.Cle.StartsWith(PREFIXE + "suf.", System.StringComparison.Ordinal)).ThenByDescending(m => m.Lettres).ToList();
        }

        /// <summary>Morceau de modèle avant une valeur : « de » final reconnu aussi élidé (« d’Ember »), de même « le » et « que ».</summary>
        static string ElisionRx(string lit)
        {
            foreach (var m in ELIDES)
            {
                if (!lit.EndsWith(m + " ", System.StringComparison.Ordinal)) continue;
                int d = lit.Length - m.Length - 1;
                if (d > 0 && !(char.IsWhiteSpace(lit[d - 1]) || "«(\"’'".IndexOf(lit[d - 1]) >= 0)) continue;
                return Regex.Escape(lit.Substring(0, d)) + "(?:" + m + " |" + m.Substring(0, m.Length - 1) + "’)";
            }
            return Regex.Escape(lit);
        }

        /// <summary>Texte écrit en français par le cœur (message, objectif, ligne de finances, action du match), dans la langue choisie.</summary>
        public static string Coeur(string texte) => Code == "fr" || string.IsNullOrEmpty(texte) ? texte : Coeur(texte, 0, out _);

        /// <summary>
        /// Texte montré à l'écran : formats de jeu en « 2v2 » (Formats) et, en anglais, montants à l'anglaise : virgule décimale entre
        /// deux chiffres remplacée par un point (« 2,6 k€ » → « 2.6 k€ »), puis séparateur des milliers d'un montant en euros en virgule
        /// (« 1 250 000 € » → « 1,250,000 € ») : les montants écrits en français par le cœur se lisent à l'anglaise.
        /// </summary>
        public static string Affiche(string t)
        {
            t = Formats(t);
            if (Code != "en" || string.IsNullOrEmpty(t)) return t;
            if (t.IndexOf(',') >= 0)
            {
                char[] r = null;
                for (int i = 1; i + 1 < t.Length; i++)
                    if (t[i] == ',' && char.IsDigit(t[i - 1]) && char.IsDigit(t[i + 1]) && !MilliersAnglais(t, i)) (r ??= t.ToCharArray())[i] = '.';
                if (r != null) t = new string(r);
            }
            if (t.IndexOf('€') >= 0) t = MILLIERS_EUR.Replace(t, m => m.Value.Replace(' ', ',').Replace('\u00A0', ',').Replace('\u202F', ','));
            return t;
        }

        /// <summary>Virgule déjà anglaise des milliers (« 1,150 € », « 382,500 € ») : 1 à 3 chiffres devant (ou un autre groupe), exactement
        /// 3 chiffres derrière. Elle reste une virgule : Affiche peut passer deux fois sur un texte (T puis L) sans faire « 1.150 € ».</summary>
        static bool MilliersAnglais(string t, int i)
        {
            int a = i - 1; while (a >= 0 && char.IsDigit(t[a])) a--;
            int nAvant = i - 1 - a; if (nAvant < 1 || nAvant > 3) return false;
            if (a >= 0 && (t[a] == '.' || t[a] == ',' && (a == 0 || !char.IsDigit(t[a - 1])))) return false;
            int b = i + 1; while (b < t.Length && char.IsDigit(t[b])) b++;
            if (b - i - 1 != 3) return false;
            if (b < t.Length && t[b] == '.' && b + 1 < t.Length && char.IsDigit(t[b + 1])) return false;
            // un montant (€ plus loin sur le même nombre) ou un nombre déjà groupé en milliers
            int c = b; while (c < t.Length && (t[c] == ',' || char.IsDigit(t[c]))) c++;
            while (c < t.Length && (t[c] == ' ' || t[c] == '\u00A0' || t[c] == '\u202F')) c++;
            bool euros = c < t.Length && (t[c] == '€' || c + 1 < t.Length && (t[c] == 'k' || t[c] == 'M') && t[c + 1] == '€');
            return euros || a >= 0 && t[a] == ',' || b < t.Length && t[b] == ',';
        }

        static readonly Regex MILLIERS_EUR = new Regex(@"(?<![\d.,])\d{1,3}(?:[ \u00A0\u202F]\d{3})+(?=[ \u00A0\u202F]?[kM]?€)", RegexOptions.CultureInvariant);

        /// <summary>
        /// Affichage seulement : les formats de jeu « 3c3 », « 2c2 », « 1c1 » s'affichent « 3v3 », « 2v2 », « 1v1 » (FR et EN). Les clés,
        /// identifiants, noms d'épreuve écrits par le cœur et la sauvegarde gardent « 2c2 » ; seuls les textes montrés passent ici.
        /// </summary>
        public static string Formats(string t)
        {
            if (string.IsNullOrEmpty(t) || t.IndexOf('c') < 0) return t;
            char[] r = null;
            for (int i = 0; i + 2 < t.Length; i++)
            {
                char a = t[i];
                if (a < '1' || a > '3' || t[i + 1] != 'c' || t[i + 2] != a) continue;
                if (i > 0 && char.IsLetterOrDigit(t[i - 1])) continue;
                if (i + 3 < t.Length && char.IsLetterOrDigit(t[i + 3])) continue;
                (r ??= t.ToCharArray())[i + 1] = 'v';
            }
            return r == null ? t : new string(r);
        }

        /// <summary>Comme Coeur(texte), et dit si tout le texte a été reconnu (tests).</summary>
        public static string Coeur(string texte, out bool reconnu)
        {
            if (Code == "fr" || string.IsNullOrEmpty(texte)) { reconnu = true; return texte; }
            return Coeur(texte, 0, out reconnu);
        }

        static string Coeur(string t, int prof, out bool ok)
        {
            ok = true;
            if (string.IsNullOrEmpty(t) || prof > 4) return t;
            int a = 0; while (a < t.Length && char.IsWhiteSpace(t[a])) a++;
            int b = t.Length; while (b > a && char.IsWhiteSpace(t[b - 1])) b--;
            if (a == b) return t;
            return t.Substring(0, a) + Noyau(t.Substring(a, b - a), prof, out ok) + t.Substring(b);
        }

        static string Noyau(string t, int prof, out bool ok)
        {
            if (modeles == null) Compiler();
            ok = true;
            if (exacts.TryGetValue(t, out var cle)) return Tx(cle);
            if (Existe("u.cal." + t)) return Tx("u.cal." + t);
            foreach (var m in modeles)
            {
                var r = m.Rx.Match(t); if (!r.Success) continue;
                var v = new (string k, object v)[m.Noms.Length];
                for (int i = 0; i < v.Length; i++) v[i] = (m.Noms[i], Coeur(r.Groups[m.Noms[i]].Value, prof + 1, out _));
                return Tx(m.Cle, v);
            }
            if (t.Contains(" · ")) return Morceaux(t.Split(new[] { " · " }, System.StringSplitOptions.None), " · ", prof, out ok);
            var ph = PHRASES.Split(t);
            if (ph.Length > 1) return Morceaux(ph, " ", prof, out ok);
            ok = false; return t;
        }

        static string Morceaux(string[] parts, string sep, int prof, out bool ok)
        {
            ok = true; var sb = new StringBuilder();
            for (int i = 0; i < parts.Length; i++) { if (i > 0) sb.Append(sep); sb.Append(Coeur(parts[i], prof + 1, out bool o)); ok &= o; }
            return sb.ToString();
        }
    }
}
