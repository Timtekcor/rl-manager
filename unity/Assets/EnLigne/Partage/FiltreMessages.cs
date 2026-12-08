using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Kickdrive.EnLigne
{
    /// <summary>
    /// Premier filtre des bulles de discussion, appliqué dans le jeu avant l'envoi.
    /// Ce n'est pas la seule protection : Vivox Safe Text filtre aussi côté serveur.
    /// </summary>
    public static class FiltreMessages
    {
        public const int LongueurMax = 280;

        /// <summary>Liste courte de départ, à compléter (minuscules, sans accents).</summary>
        static readonly HashSet<string> MotsInterdits = new HashSet<string>
        {
            "connard", "connasse", "encule", "salope", "pute", "batard", "fdp", "ntm", "tg",
            "nique", "pd", "negre", "bougnoule", "youpin",
            "fuck", "fucker", "shit", "bitch", "cunt", "nigger", "faggot", "retard"
        };

        /// <summary>Messages rapides : utilisables même quand le chat libre est désactivé.</summary>
        public static readonly IReadOnlyList<string> MessagesRapides = new[]
        {
            "Bien joué !", "GG", "Revanche ?", "Je suis prêt.", "Pas maintenant, désolé.", "Merci !", "À plus tard !"
        };

        /// <summary>Enlève accents, chiffres-lettres (3 → e) et répétitions pour repérer les contournements.</summary>
        public static string Normaliser(string texte)
        {
            if (string.IsNullOrEmpty(texte)) return string.Empty;
            var d = texte.ToLowerInvariant().Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(d.Length);
            char prec = '\0';
            foreach (var c0 in d)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c0) == UnicodeCategory.NonSpacingMark) continue;
                char c = c0 switch { '0' => 'o', '1' => 'i', '3' => 'e', '4' => 'a', '5' => 's', '7' => 't', '@' => 'a', '$' => 's', _ => c0 };
                if (!char.IsLetterOrDigit(c)) c = ' ';
                if (c == prec && c != ' ') continue;
                sb.Append(c);
                prec = c;
            }
            return sb.ToString();
        }

        static HashSet<string> _normalises;
        static HashSet<string> Normalises => _normalises ??= new HashSet<string>(MotsInterdits.Select(Normaliser));

        public static bool ContientMotInterdit(string texte)
        {
            var n = Normaliser(texte);
            foreach (var mot in n.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                if (Normalises.Contains(mot)) return true;
            // mots collés ou espacés lettre par lettre (« c o n n a r d »)
            var colle = Normaliser(n.Replace(" ", ""));
            foreach (var m in Normalises)
                if (m.Length >= 5 && colle.Contains(m)) return true;
            return false;
        }

        /// <summary>Le message à envoyer, ou null s'il est refusé. raison explique pourquoi au joueur.</summary>
        public static string Preparer(string texte, out string raison)
        {
            raison = null;
            var t = (texte ?? string.Empty).Trim();
            if (t.Length == 0) { raison = "Message vide."; return null; }
            if (t.Length > LongueurMax) { raison = $"{LongueurMax} caractères au maximum."; return null; }
            if (ContientMotInterdit(t)) { raison = "Message refusé : langage inapproprié."; return null; }
            if (ContientLien(t)) { raison = "Les liens ne sont pas autorisés."; return null; }
            return t;
        }

        static bool ContientLien(string t)
        {
            var b = t.ToLowerInvariant();
            return b.Contains("http://") || b.Contains("https://") || b.Contains("www.") || b.Contains("discord.gg");
        }
    }

    /// <summary>Limite de débit : au plus N messages par fenêtre glissante (anti-spam).</summary>
    public sealed class LimiteDebit
    {
        readonly int _max;
        readonly long _fenetreMs;
        readonly Queue<long> _envois = new Queue<long>();

        public LimiteDebit(int max = 5, long fenetreMs = 10_000) { _max = max; _fenetreMs = fenetreMs; }

        public bool Autoriser(long maintenantMs)
        {
            while (_envois.Count > 0 && maintenantMs - _envois.Peek() >= _fenetreMs) _envois.Dequeue();
            if (_envois.Count >= _max) return false;
            _envois.Enqueue(maintenantMs);
            return true;
        }
    }
}
