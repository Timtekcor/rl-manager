using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Kickdrive.Coeur.Commun
{
    /// <summary>
    /// JSON minimal sans dépendance (le cœur ne dépend ni d'Unity ni d'un paquet) : sauvegardes et références.
    /// Les objets gardent l'ordre de leurs clés, comme en JavaScript.
    /// </summary>
    public abstract class JsonNoeud
    {
        public static JsonNoeud Lire(string texte) { int i = 0; var n = new Lecteur(texte).Valeur(ref i); return n; }

        public string Ecrire() { var sb = new StringBuilder(); Ecrire(sb); return sb.ToString(); }
        public abstract void Ecrire(StringBuilder sb);

        public static JsonNoeud De(double v) => new JsonNombre(v);
        public static JsonNoeud De(string v) => v == null ? (JsonNoeud)JsonNul.Valeur : new JsonTexte(v);
        public static JsonNoeud De(bool v) => new JsonBool(v);

        public double Nombre => ((JsonNombre)this).V;
        public int Entier => (int)((JsonNombre)this).V;
        public string Texte => this is JsonNul ? null : ((JsonTexte)this).V;
        public bool Booleen => ((JsonBool)this).V;
        public bool EstNul => this is JsonNul;
        public JsonObjet Objet => (JsonObjet)this;
        public JsonTableau Tableau => (JsonTableau)this;

        internal static void EcrireTexte(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    default:
                        if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }

        sealed class Lecteur
        {
            readonly string s;
            public Lecteur(string s) { this.s = s; }

            void Blancs(ref int i) { while (i < s.Length && (s[i] == ' ' || s[i] == '\n' || s[i] == '\r' || s[i] == '\t')) i++; }

            public JsonNoeud Valeur(ref int i)
            {
                Blancs(ref i);
                if (i >= s.Length) throw new FormatException("JSON incomplet");
                char c = s[i];
                if (c == '{')
                {
                    var o = new JsonObjet(); i++; Blancs(ref i);
                    if (s[i] == '}') { i++; return o; }
                    while (true)
                    {
                        Blancs(ref i); var k = Chaine(ref i); Blancs(ref i);
                        if (s[i] != ':') throw new FormatException("JSON : « : » attendu"); i++;
                        o[k] = Valeur(ref i); Blancs(ref i);
                        if (s[i] == ',') { i++; continue; }
                        if (s[i] == '}') { i++; return o; }
                        throw new FormatException("JSON : « , » ou « } » attendu");
                    }
                }
                if (c == '[')
                {
                    var t = new JsonTableau(); i++; Blancs(ref i);
                    if (s[i] == ']') { i++; return t; }
                    while (true)
                    {
                        t.Add(Valeur(ref i)); Blancs(ref i);
                        if (s[i] == ',') { i++; continue; }
                        if (s[i] == ']') { i++; return t; }
                        throw new FormatException("JSON : « , » ou « ] » attendu");
                    }
                }
                if (c == '"') return new JsonTexte(Chaine(ref i));
                if (s.Length - i >= 4 && string.CompareOrdinal(s, i, "true", 0, 4) == 0) { i += 4; return new JsonBool(true); }
                if (s.Length - i >= 5 && string.CompareOrdinal(s, i, "false", 0, 5) == 0) { i += 5; return new JsonBool(false); }
                if (s.Length - i >= 4 && string.CompareOrdinal(s, i, "null", 0, 4) == 0) { i += 4; return JsonNul.Valeur; }
                int d = i;
                while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
                if (d == i) throw new FormatException($"JSON : caractère inattendu « {c} »");
                return new JsonNombre(double.Parse(s.Substring(d, i - d), NumberStyles.Float, CultureInfo.InvariantCulture));
            }

            string Chaine(ref int i)
            {
                if (s[i] != '"') throw new FormatException("JSON : texte attendu");
                i++;
                var sb = new StringBuilder();
                while (s[i] != '"')
                {
                    char c = s[i++];
                    if (c != '\\') { sb.Append(c); continue; }
                    char e = s[i++];
                    switch (e)
                    {
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'u': sb.Append((char)int.Parse(s.Substring(i, 4), NumberStyles.HexNumber)); i += 4; break;
                        default: sb.Append(e); break;
                    }
                }
                i++;
                return sb.ToString();
            }
        }
    }

    public sealed class JsonNul : JsonNoeud
    {
        public static readonly JsonNul Valeur = new JsonNul();
        public override void Ecrire(StringBuilder sb) => sb.Append("null");
    }

    public sealed class JsonBool : JsonNoeud
    {
        public readonly bool V;
        public JsonBool(bool v) { V = v; }
        public override void Ecrire(StringBuilder sb) => sb.Append(V ? "true" : "false");
    }

    public sealed class JsonNombre : JsonNoeud
    {
        public readonly double V;
        public JsonNombre(double v) { V = v; }
        public override void Ecrire(StringBuilder sb)
        {
            if (double.IsNaN(V) || double.IsInfinity(V)) { sb.Append("null"); return; }
            sb.Append(EnTexte(V));
        }

        /// <summary>String(v) de JavaScript (Number.prototype.toString) : chiffres les plus courts, notation exponentielle hors de [1e-7, 1e21[.</summary>
        public static string EnTexte(double v)
        {
            if (double.IsNaN(v)) return "NaN";
            if (double.IsInfinity(v)) return v > 0 ? "Infinity" : "-Infinity";
            if (v == 0) return "0";
            if (v < 0) return "-" + EnTexte(-v);
            // chiffres les plus courts qui relisent la même valeur (R de .NET Core 3+) ; on en tire chiffres et exposant
            var c = v.ToString("R", CultureInfo.InvariantCulture);
            int e = 0, ie = c.IndexOfAny(new[] { 'E', 'e' });
            if (ie >= 0) { e = int.Parse(c.Substring(ie + 1), CultureInfo.InvariantCulture); c = c.Substring(0, ie); }
            int ip = c.IndexOf('.');
            string ent = ip >= 0 ? c.Substring(0, ip) : c, frac = ip >= 0 ? c.Substring(ip + 1) : "";
            string d = (ent + frac).TrimStart('0'); int lead = (ent + frac).Length - d.Length;
            int n = ent.Length + e - lead; // position de la virgule : valeur = 0.d × 10^n
            d = d.TrimEnd('0'); int k = d.Length;
            if (k <= n && n <= 21) return d + new string('0', n - k);
            if (0 < n && n <= 21) return d.Substring(0, n) + "." + d.Substring(n);
            if (-6 < n && n <= 0) return "0." + new string('0', -n) + d;
            string ex = (n - 1 >= 0 ? "+" : "-") + Math.Abs(n - 1).ToString(CultureInfo.InvariantCulture);
            return (k == 1 ? d : d.Substring(0, 1) + "." + d.Substring(1)) + "e" + ex;
        }
    }

    public sealed class JsonTexte : JsonNoeud
    {
        public readonly string V;
        public JsonTexte(string v) { V = v; }
        public override void Ecrire(StringBuilder sb) => EcrireTexte(sb, V);
    }

    public sealed class JsonTableau : JsonNoeud
    {
        public readonly List<JsonNoeud> Elements = new List<JsonNoeud>();
        public int Count => Elements.Count;
        public JsonNoeud this[int i] => Elements[i];
        public void Add(JsonNoeud n) => Elements.Add(n ?? JsonNul.Valeur);
        public override void Ecrire(StringBuilder sb)
        {
            sb.Append('[');
            for (int i = 0; i < Elements.Count; i++) { if (i > 0) sb.Append(','); Elements[i].Ecrire(sb); }
            sb.Append(']');
        }
    }

    public sealed class JsonObjet : JsonNoeud
    {
        readonly List<string> cles = new List<string>();
        readonly Dictionary<string, JsonNoeud> valeurs = new Dictionary<string, JsonNoeud>();

        public IReadOnlyList<string> Cles => cles;
        public bool A(string k) => valeurs.ContainsKey(k);
        public JsonNoeud Get(string k) => valeurs.TryGetValue(k, out var v) ? v : null;

        public JsonNoeud this[string k]
        {
            get => Get(k);
            set { if (!valeurs.ContainsKey(k)) cles.Add(k); valeurs[k] = value ?? JsonNul.Valeur; }
        }

        public void Retirer(string k) { if (valeurs.Remove(k)) cles.Remove(k); }

        public override void Ecrire(StringBuilder sb)
        {
            sb.Append('{');
            for (int i = 0; i < cles.Count; i++)
            {
                if (i > 0) sb.Append(',');
                EcrireTexte(sb, cles[i]); sb.Append(':'); valeurs[cles[i]].Ecrire(sb);
            }
            sb.Append('}');
        }
    }
}
