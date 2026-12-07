using System.Collections.Generic;

namespace Kickdrive.Coeur.Commun
{
    /// <summary>
    /// Dictionnaire qui garde l'ordre d'insertion, même après des suppressions : c'est l'ordre de Object.values(...) en JavaScript
    /// pour des clés non numériques (« p12 », « t3 »). Dictionary de .NET réutilise les places libérées et change cet ordre.
    /// </summary>
    public sealed class Ordre<T>
    {
        readonly List<string> cles = new List<string>();
        readonly Dictionary<string, T> valeurs = new Dictionary<string, T>();

        public int Count => cles.Count;
        public IReadOnlyList<string> Cles => cles;

        public T this[string k]
        {
            get => valeurs[k];
            set { if (!valeurs.ContainsKey(k)) cles.Add(k); valeurs[k] = value; }
        }

        public bool Contient(string k) => k != null && valeurs.ContainsKey(k);
        public bool Essayer(string k, out T v) { if (k == null) { v = default; return false; } return valeurs.TryGetValue(k, out v); }
        public T Ou(string k, T defaut = default) => k != null && valeurs.TryGetValue(k, out var v) ? v : defaut;

        public void Retirer(string k)
        {
            if (k != null && valeurs.Remove(k)) cles.Remove(k);
        }

        /// <summary>Object.values(...) : une copie, qu'on peut parcourir en supprimant.</summary>
        public List<T> Valeurs()
        {
            var l = new List<T>(cles.Count);
            foreach (var k in cles) l.Add(valeurs[k]);
            return l;
        }
    }
}
