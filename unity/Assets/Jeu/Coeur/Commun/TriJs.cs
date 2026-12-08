using System;
using System.Collections.Generic;

namespace Kickdrive.Coeur.Commun
{
    /// <summary>
    /// Array.prototype.sort de V8 pour les petites listes (moins de 64 éléments) : une première suite (inversée si elle descend)
    /// puis un tri par insertion binaire. Même ordre que la version navigateur, y compris avec un comparateur incohérent
    /// (le placement des voitures en a un). Trie la liste en place et la renvoie.
    /// </summary>
    public static class TriJs
    {
        public static List<T> Trier<T>(List<T> a, Func<T, T, double> cmp)
        {
            int n = a.Count;
            if (n < 2) return a;
            if (n >= 64) return TriStable(a, cmp);
            // CountAndMakeRun
            int run = 2;
            bool descend = cmp(a[1], a[0]) < 0;
            T prec = a[1];
            for (int i = 2; i < n; i++)
            {
                double o = cmp(a[i], prec);
                if (descend ? o >= 0 : o < 0) break;
                prec = a[i];
                run++;
            }
            if (descend) a.Reverse(0, run);
            // BinaryInsertionSort
            for (int start = run; start < n; start++)
            {
                int left = 0, right = start;
                T pivot = a[start];
                while (left < right)
                {
                    int mid = left + ((right - left) >> 1);
                    if (cmp(pivot, a[mid]) < 0) right = mid; else left = mid + 1;
                }
                for (int p = start; p > left; p--) a[p] = a[p - 1];
                a[left] = pivot;
            }
            return a;
        }

        /// <summary>
        /// Listes longues : V8 fait un TimSort, qui est stable. Avec un comparateur cohérent, tout tri stable donne le même ordre
        /// (les comparateurs de la carrière le sont : notes, âges, points). Tri fusion stable.
        /// </summary>
        static List<T> TriStable<T>(List<T> a, Func<T, T, double> cmp)
        {
            var tmp = new T[a.Count];
            var t = a.ToArray();
            Fusion(t, tmp, 0, t.Length, cmp);
            for (int i = 0; i < t.Length; i++) a[i] = t[i];
            return a;
        }

        static void Fusion<T>(T[] t, T[] tmp, int lo, int hi, Func<T, T, double> cmp)
        {
            if (hi - lo < 2) return;
            int mid = (lo + hi) >> 1;
            Fusion(t, tmp, lo, mid, cmp); Fusion(t, tmp, mid, hi, cmp);
            int i = lo, j = mid, k = lo;
            while (i < mid && j < hi) tmp[k++] = cmp(t[j], t[i]) < 0 ? t[j++] : t[i++];
            while (i < mid) tmp[k++] = t[i++];
            while (j < hi) tmp[k++] = t[j++];
            for (k = lo; k < hi; k++) t[k] = tmp[k];
        }
    }
}
