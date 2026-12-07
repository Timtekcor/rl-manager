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
            if (n >= 64) throw new NotSupportedException("TriJs : listes de moins de 64 éléments seulement");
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
    }
}
