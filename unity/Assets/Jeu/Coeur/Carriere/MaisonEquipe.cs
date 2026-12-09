using System;
using System.Linq;
using Kickdrive.Coeur.Commun;
using static Kickdrive.Coeur.Commun.Outils;

namespace Kickdrive.Coeur.Carriere
{
    /* =====================================================================================================================
       P20 · Maison d'équipe (#426). Règles chiffrées : docs/GDD.md § 21.
       Quatre pièces de la gaming house, niveaux 0 à 5, plafonnées par le lieu de vie (Installations › Lieu de vie : garage 1,
       appartement 2, loft 3, villa 4, immeuble et stade 5). Coût = base × 1,6^niveau ; entretien 150 € par niveau et par semaine.
       - Chambres : moral +0,35 par niveau et par semaine, attrait au mercato +0,03 par niveau.
       - Salle d'entraînement : progression des attributs mécaniques +4 % par niveau (le centre d'entraînement, lui, fait tout +8 %).
       - Studio de stream : revenus de stream (planning, sessions, créateurs) +10 % par niveau, fans gagnés en stream +15 %,
         une place de créateur de plus par niveau.
       - Salle de sport : fatigue −0,5 par niveau et par semaine, moral +0,1.
       Les pièces ne touchent pas directement le match.
       ===================================================================================================================== */
    public sealed partial class Carriere
    {
        public const int MAISON_MAX = 5, MAISON_ENTR = 150;
        public static readonly (string k, double prix)[] MAISON =
        {
            ("chambres", 25000), ("salle", 35000), ("studio", 30000), ("sport", 20000),
        };
        static readonly int[] MAISON_PLAFOND = { 1, 2, 3, 4, 5, 5 };

        /// <summary>Niveau d'une pièce (0 sans état du club : ne crée rien).</summary>
        public int MaisonNiv(string k) => S?.Club != null && S.Club.Equipe == S.User ? S.Club.Maison.Ou(k, 0) : 0;
        /// <summary>Niveau maximal des pièces selon le lieu de vie actif.</summary>
        public int MaisonPlafond() { int i = Array.FindIndex(BOOT, b => b.k == BootOnCle()); return MAISON_PLAFOND[Math.Max(0, Math.Min(MAISON_PLAFOND.Length - 1, i))]; }
        /// <summary>Prix du niveau l + 1 de la pièce k.</summary>
        public static double MaisonCout(string k, int l)
        {
            int i = Array.FindIndex(MAISON, x => x.k == k);
            return i < 0 ? 0 : RoundJs(MAISON[i].prix * MathsJs.Pow(1.6, l) / 1000) * 1000;
        }
        public double MaisonEntretien() => MAISON.Sum(x => MaisonNiv(x.k)) * MAISON_ENTR;

        /// <summary>Construit le niveau suivant d'une pièce (ligne de finances « Maison d’équipe : … niveau n »).</summary>
        public ResultatClub AmeliorerMaison(string k)
        {
            int i = Array.FindIndex(MAISON, x => x.k == k);
            if (i < 0) return ResultatClub.Non("p20.err.piece");
            if (S.Fired) return ResultatClub.Non("p20.err.fired");
            var e = Club(); int l = MaisonNiv(k);
            if (l >= MAISON_MAX) return ResultatClub.Non("p20.maison.max");
            if (l >= MaisonPlafond()) return ResultatClub.Non("p20.maison.plafond", ("n", MaisonPlafond()));
            double c = MaisonCout(k, l);
            if (!Payer(c, TxC("coeur.p20.f.maison", ("a", TxC("coeur.p20.pieceF." + k)), ("b", l + 1)))) return new ResultatClub { Cle = "p20.err.argent", Manque = c - S.Budget.Value };
            e.Maison[k] = l + 1;
            if (PresseActive && l + 1 >= 2)
            {
                var u = U(); var h = AleaClub("maison", k, l + 1); var p = Pl(h.Pick(u.Roster));
                if (p != null) Post("club.maison", h, DeJoueur(p), "pos", 1, V(("c", u.Name), ("t", TxC("coeur.p20.piece." + k))), S.User);
            }
            return ResultatClub.Fait("p20.maison.ok", ("n", l + 1));
        }

        /* ---------- effets ---------- */
        /// <summary>Progression en plus des attributs mécaniques (fraction, ajoutée au facteur du centre d'entraînement dans Weekly).</summary>
        public double MaisonMeca() => MaisonNiv("salle") * .04;
        public double MaisonMoral() => MaisonNiv("chambres") * .35 + MaisonNiv("sport") * .1;
        public double MaisonRecup() => MaisonNiv("sport") * .5;
        public double MaisonStream() => 1 + MaisonNiv("studio") * .10;
        /// <summary>Attrait au mercato (ajouté au score d'un contrat proposé, P13).</summary>
        public double MaisonAttrait() => MaisonNiv("chambres") * .03 + (MaisonNiv("salle") + MaisonNiv("sport")) * .01;
        public int CreateursMax() => 1 + MaisonNiv("studio");
    }
}
