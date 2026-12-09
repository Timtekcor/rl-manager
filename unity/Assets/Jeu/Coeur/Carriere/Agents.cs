using System;
using System.Collections.Generic;
using System.Linq;
using Kickdrive.Coeur.Moteur;
using static Kickdrive.Coeur.Commun.Outils;

namespace Kickdrive.Coeur.Carriere
{
    /* =====================================================================================================================
       P13 · Agents de joueurs (#419). Règles chiffrées : docs/GDD.md § 8.
       - 36 agents inventés (noms tirés de listes fixes, aucune personne réelle), chacun avec un style.
       - L'agent d'un joueur se DÉDUIT de son id et de son caractère (P11) : rien n'est tiré au hasard ni sauvegardé,
         une vieille sauvegarde a donc les mêmes agents. Les joueurs de 17 ans ou moins n'ont pas d'agent (la famille négocie).
       ===================================================================================================================== */

    /// <summary>Un agent de joueurs. Style : requin, loyal, presse, protecteur (texte p13.style.&lt;style&gt;, bulle p13.style.&lt;style&gt;.d).</summary>
    public sealed class Agent
    {
        public string Id, Nom, Agence, Style;
        /// <summary>Commission en % d'une saison de salaire, payée par le club à la signature.</summary>
        public int Commission;
        /// <summary>Tours de négociation avant de claquer la porte.</summary>
        public int Patience;
        /// <summary>Exigence en plus du salaire demandé (0,12 = 12 %).</summary>
        public double Exigence;
        /// <summary>Seuil d'accord : un agent pressé signe un peu en dessous de sa demande (négatif = plus souple).</summary>
        public double Seuil;
        /// <summary>Marge sous sa demande que l'agent tolère (en points de score, 0,05 ≈ 1 % de salaire).</summary>
        public double Tolerance;
    }

    /// <summary>Les agents du monde, calculés sans état.</summary>
    public static class Agents
    {
        public static readonly string[] STYLES = { "requin", "loyal", "presse", "protecteur" };

        static readonly string[] PRENOMS = { "Ilona", "Marek", "Sacha", "Bastien", "Leïla", "Oskar", "Romy", "Tiago", "Maëlle", "Anton", "Selma", "Gaspard", "Nadia", "Elio", "Ysée", "Corentin", "Talia", "Viggo" };
        static readonly string[] NOMS = { "Varenne", "Kessler", "Moravec", "Lindqvist", "Arbogast", "Delorme-Nunes", "Brisset", "Okonkwo", "Hallberg", "Castellane", "Rauch", "Ferrandi", "Tessier", "Volkova", "Nyambura", "Quintero", "Saarinen", "Dumontel" };
        static readonly string[] AGENCES = { "Talents", "Sports & Image", "Management", "Conseil", "Agency", "Partners" };

        /// <summary>Répartition des styles sur les 36 agents : 12 requins, 10 loyaux, 8 pressés, 6 protecteurs.</summary>
        static readonly string[] REPART = Enumerable.Repeat("requin", 12).Concat(Enumerable.Repeat("loyal", 10)).Concat(Enumerable.Repeat("presse", 8)).Concat(Enumerable.Repeat("protecteur", 6)).ToArray();

        public const int NOMBRE = 36;
        static Agent[] tous;

        /// <summary>Les 36 agents, toujours les mêmes.</summary>
        public static IReadOnlyList<Agent> Tous()
        {
            if (tous != null) return tous;
            var l = new Agent[NOMBRE];
            for (int i = 0; i < NOMBRE; i++)
            {
                string nom = NOMS[(i * 7 + 3 + i / PRENOMS.Length) % NOMS.Length];
                l[i] = Creer(i, PRENOMS[i % PRENOMS.Length] + " " + nom, nom + " " + AGENCES[(i * 5) % AGENCES.Length], REPART[(i * 11) % NOMBRE]);
            }
            tous = l;
            return tous;
        }

        static Agent Creer(int i, string nom, string agence, string style)
        {
            var a = new Agent { Id = "ag" + (i + 1).ToString("00"), Nom = nom, Agence = agence, Style = style };
            switch (style)
            {
                case "requin": a.Commission = 10; a.Patience = 3; a.Exigence = .12; a.Seuil = 0; a.Tolerance = .15; break;
                case "loyal": a.Commission = 5; a.Patience = 5; a.Exigence = .03; a.Seuil = -.05; a.Tolerance = .4; break;
                case "presse": a.Commission = 7; a.Patience = 2; a.Exigence = .06; a.Seuil = -.15; a.Tolerance = .5; break;
                default: a.Commission = 6; a.Patience = 4; a.Exigence = .05; a.Seuil = 0; a.Tolerance = .3; break;
            }
            return a;
        }

        public static Agent Par(string id) => Tous().FirstOrDefault(a => a.Id == id);

        /// <summary>
        /// L'agent du joueur (null à 17 ans ou moins). Le style suit le caractère : un mercenaire ou une star va plutôt chez un requin,
        /// un fidèle chez un agent loyal, un jeune ou un discret chez un protecteur ; puis l'agent est choisi parmi ceux de ce style.
        /// </summary>
        public static Agent De(Joueur p)
        {
            if (p == null || p.Age <= 17) return null;
            var c = Personnalites.De(p);
            uint h = Personnalites.Empreinte(p.Id + "#agent");
            double wR = 3 + Math.Max(0, c.Ambition - 10) * .5 + Math.Max(0, c.Ego - 10) * .5 + Math.Max(0, 10 - c.Loyaute) * .6;
            double wL = 2.5 + Math.Max(0, c.Loyaute - 10) * .8;
            double wP = 2 + (p.Age >= 26 ? 2 : 0);
            double wT = 1.5 + (p.Age <= 20 ? 2.5 : 0) + (c.Ego <= 7 ? 1.5 : 0);
            double t = (h % 10000) / 10000.0 * (wR + wL + wP + wT);
            string style = (t -= wR) < 0 ? "requin" : (t -= wL) < 0 ? "loyal" : (t -= wP) < 0 ? "presse" : "protecteur";
            var l = Tous().Where(a => a.Style == style).ToList();
            return l[(int)((h / 10000) % (uint)l.Count)];
        }

        /// <summary>Commission de l'agent pour un contrat (en €, arrondie à 50) : Commission % d'une saison (12 mois) de salaire.</summary>
        public static double CommissionDe(Agent a, double sal) => a == null ? 0 : RoundJs(sal * 12 * a.Commission / 100.0 / 50) * 50;

        /// <summary>Le joueur que l'agent pousse au départ : un requin pousse dès que le club ne joue pas le titre (réputation &lt; 60).</summary>
        public static bool PousseAuDepart(Agent a, Joueur p, Equipe club) =>
            a != null && club != null && a.Style == "requin" && MoteurMatch.Ovr(p) >= 72 && club.Rep < 60;
    }
}
