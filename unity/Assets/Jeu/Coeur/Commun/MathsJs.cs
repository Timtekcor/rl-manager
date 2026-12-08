using System;

namespace Kickdrive.Coeur.Commun
{
    /// <summary>
    /// Fonctions mathématiques qui donnent les mêmes bits que JavaScript (moteur V8 de la version navigateur).
    /// Math.Exp de .NET peut différer du dernier bit : un seul écart change un tirage et tout le match qui suit.
    /// Exp est le portage de __ieee754_exp de fdlibm (Sun, licence libre ci-dessous), celui qu'utilise V8.
    /// </summary>
    /// <remarks>
    /// Copyright (C) 2004 by Sun Microsystems, Inc. All rights reserved.
    /// Permission to use, copy, modify, and distribute this software is freely granted, provided that this notice is preserved.
    /// </remarks>
    public static class MathsJs
    {
        const double Huge = 1.0e+300;
        const double Twom1000 = 9.33263618503218878990e-302;
        const double OThreshold = 7.09782712893383973096e+02;
        const double UThreshold = -7.45133219101941108420e+02;
        const double Invln2 = 1.44269504088896338700e+00;
        const double P1 = 1.66666666666666019037e-01;
        const double P2 = -2.77777777770155933842e-03;
        const double P3 = 6.61375632143793436117e-05;
        const double P4 = -1.65339022054652515390e-06;
        const double P5 = 4.13813679705723846039e-08;
        static readonly double[] HalF = { 0.5, -0.5 };
        static readonly double[] Ln2HI = { 6.93147180369123816490e-01, -6.93147180369123816490e-01 };
        static readonly double[] Ln2LO = { 1.90821492927058770002e-10, -1.90821492927058770002e-10 };

        /// <summary>Math.pow tel que la carrière l'utilise (vérifié au bit près dans BasesTests sur ses cas : cubes de note/10, puissances de 1,6).</summary>
        public static double Pow(double x, double y) => Math.Pow(x, y);

        public static double Exp(double x)
        {
            long bits = BitConverter.DoubleToInt64Bits(x);
            uint hx = (uint)(bits >> 32);
            uint lx = (uint)bits;
            int xsb = (int)((hx >> 31) & 1);
            hx &= 0x7fffffff;
            double hi = 0, lo = 0;
            int k = 0;

            if (hx >= 0x40862E42)
            {
                if (hx >= 0x7ff00000)
                {
                    if (((hx & 0xfffff) | lx) != 0) return x + x;
                    return xsb == 0 ? x : 0.0;
                }
                if (x > OThreshold) return Huge * Huge;
                if (x < UThreshold) return Twom1000 * Twom1000;
            }

            // V8 renvoie exactement Math.E pour exp(1) (fdlibm donne un bit de plus).
            if (x == 1.0) return Math.E;

            if (hx > 0x3fd62e42)
            {
                if (hx < 0x3FF0A2B2)
                {
                    hi = x - Ln2HI[xsb]; lo = Ln2LO[xsb]; k = 1 - xsb - xsb;
                }
                else
                {
                    k = (int)(Invln2 * x + HalF[xsb]);
                    double tk = k;
                    hi = x - tk * Ln2HI[0];
                    lo = tk * Ln2LO[0];
                }
                x = hi - lo;
            }
            else if (hx < 0x3e300000)
            {
                if (Huge + x > 1.0) return 1.0 + x;
            }
            else k = 0;

            double t = x * x;
            double c = x - t * (P1 + t * (P2 + t * (P3 + t * (P4 + t * P5))));
            if (k == 0) return 1.0 - ((x * c) / (c - 2.0) - x);
            double y = 1.0 - ((lo - (x * c) / (2.0 - c)) - hi);
            if (k >= -1021)
            {
                if (k == 1024) return y * 2.0 * BitConverter.Int64BitsToDouble(0x7FE0000000000000L);
                return y * BitConverter.Int64BitsToDouble((long)(0x3ff00000 + (k << 20)) << 32);
            }
            return y * BitConverter.Int64BitsToDouble((long)(0x3ff00000 + ((k + 1000) << 20)) << 32) * Twom1000;
        }
    }
}
