using System;
using System.Collections.Generic;

namespace Kickdrive.Coeur.Commun
{
    /// <summary>
    /// Hasard du jeu, identique à js/commun/outils.js : seed = seed × 16807 mod 2147483647 (générateur de Park et Miller).
    /// La graine est un entier 64 bits : le produit tient sans perte, comme dans les nombres de JavaScript (moins de 2^53).
    /// </summary>
    public sealed class Hasard
    {
        public long Graine;

        public Hasard(long graine) { Graine = graine; }

        /// <summary>rnd() : nombre dans ]0, 1[.</summary>
        public double Rnd()
        {
            Graine = Graine * 16807 % 2147483647;
            return Graine / 2147483647.0;
        }

        /// <summary>ri(a, b) : entier de a à b inclus.</summary>
        public int Ri(int a, int b) => a + (int)Math.Floor(Rnd() * (b - a + 1));

        /// <summary>pick(liste) : un élément au hasard.</summary>
        /// <summary>Sur une liste vide, le tirage a lieu quand même et rend la valeur par défaut (undefined en JavaScript).</summary>
        public T Pick<T>(IReadOnlyList<T> liste)
        {
            int i = (int)Math.Floor(Rnd() * liste.Count);
            return i < liste.Count ? liste[i] : default;
        }

        /// <summary>gauss() : approximation d'une loi normale, (rnd + rnd + rnd − 1,5) × 2.</summary>
        public double Gauss() => (Rnd() + Rnd() + Rnd() - 1.5) * 2;
    }

    /// <summary>Petites fonctions de js/commun/outils.js, avec les mêmes calculs dans le même ordre.</summary>
    public static class Outils
    {
        public static double Clamp(double v, double a, double b) => v < a ? a : v > b ? b : v;

        public static double Sig(double x) => 1 / (1 + MathsJs.Exp(-x));

        /// <summary>Math.round de JavaScript : arrondi vers le haut à 0,5 (Math.Round de C# arrondit au pair).</summary>
        public static double RoundJs(double x)
        {
            double f = Math.Floor(x);
            return x - f >= 0.5 ? f + 1 : f;
        }

        /// <summary>avg(a) : somme de gauche à droite puis division, 0 pour une liste vide.</summary>
        public static double Avg(IEnumerable<double> valeurs)
        {
            double s = 0; int n = 0;
            foreach (var v in valeurs) { s += v; n++; }
            return n > 0 ? s / n : 0;
        }
    }
}
