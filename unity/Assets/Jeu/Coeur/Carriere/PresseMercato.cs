using System;
using System.Linq;
using Kickdrive.Coeur.Commun;
using static Kickdrive.Coeur.Commun.Outils;

namespace Kickdrive.Coeur.Carriere
{
    /* =====================================================================================================================
       Lien presse (P12) – mercato (P13). Règles : docs/GDD.md § 8 et § 20.
       - Une seule source de vérité pour les rumeurs de transfert : S.Merc.Rumeurs (RumeurMercato). Le mercato les crée, la presse
         les publie sur Flux (un post par rumeur, d'un média dont la fiabilité colle à celle de la rumeur). La presse n'ajoute que
         les rumeurs de fin de contrat (semaine 14), qui entrent elles aussi dans le mercato.
       - Chaque mouvement passe une seule fois par le journal du mercato (Enregistrer) ; la presse en fait un seul post
         (PresseTransfert), sauf les prolongations et les petites signatures d'agents libres.
       - L'écoute est branchée à la création de la carrière (constructeur de Carriere) et n'est pas sauvegardée.
       ===================================================================================================================== */

    /// <summary>Écoute du mercato par la presse : publie rumeurs et transferts sur Flux.</summary>
    public sealed class PresseMercato : IEcouteMercato
    {
        readonly Carriere C;
        public PresseMercato(Carriere c) { C = c; }
        public void Rumeur(RumeurMercato r) => C.PresseRumeur(r);
        public void Transfert(LigneJournal l, AnnonceOfficielle a) => C.PresseMouvement(l);
    }

    public sealed partial class Carriere
    {
        /// <summary>Type de post Flux (presse.post.rumeur.*) pour chaque type de rumeur du mercato ; « super » n'a pas de post
        /// (c'est déjà un transfert, publié par PresseTransfert).</summary>
        public static string PostDeRumeur(string type)
        {
            switch (type)
            {
                case "depart": return "depart";
                case "prolongation": return "prolongation";
                case "offre": case "clause": case "star": return "offre";
                case "super": return null;
                default: return "interet";
            }
        }

        /// <summary>Le média le plus proche de cette fiabilité (à 15 points près, tiré au hasard dérivé), pour signer une rumeur.</summary>
        string MediaPourFiab(int fiab, Hasard h)
        {
            int ecart = MEDIAS.Min(m => Math.Abs(m.fiab - fiab));
            var l = MEDIAS.Where(m => Math.Abs(m.fiab - fiab) <= ecart + 15).Select(m => m.cle).ToList();
            return l[(int)Math.Floor(h.Rnd() * l.Count)];
        }

        /// <summary>Une rumeur du mercato vient de sortir : un post du média sur Flux ; un ambitieux du club regarde ailleurs
        /// quand un club plus réputé le veut.</summary>
        internal void PresseRumeur(RumeurMercato r)
        {
            if (!PresseActive) return;
            string type = PostDeRumeur(r.Type); var p = Pl(r.Pid);
            if (type == null || p == null) return;
            var h = Alea("rumm", r.Id, r.Pid);
            if (r.Media == null) r.Media = MediaPourFiab(r.Fiab, h);
            string clubNom = Team(r.De)?.Name ?? Langue.TxFr("coeur.presse.libre");
            Post("rumeur." + type, h, DeMedia(r.Media), "neu", r.Club ? 2 : 1, V(("j", r.Joueur), ("c", clubNom), ("d", Team(r.Vers)?.Name ?? clubNom), ("m", MediaNom(r.Media))), r.De);
            var u = U(); var t = Team(r.Vers);
            if (r.Club && p.Team == S.User && (type == "interet" || type == "offre") && t != null && t.Rep > u.Rep && Personnalites.De(p).Ambition >= 14)
                p.Mor = Clamp(p.Mor - 2, 5, 100);
        }

        /// <summary>Une ligne du journal du mercato : un post (PresseTransfert), sauf prolongation et agent libre sans importance.</summary>
        internal void PresseMouvement(LigneJournal l)
        {
            if (!PresseActive || !PresseCouvre(l)) return;
            PresseTransfert(l.Pid, l.De, l.Vers, l.Fee);
        }

        /// <summary>La presse couvre ce mouvement : tout sauf les prolongations et les agents libres signés sans bruit (non majeurs).</summary>
        public static bool PresseCouvre(LigneJournal l) => l.Type != "prolong" && (l.Type != "libre" || l.Majeur);

        /// <summary>
        /// Sauvegarde d'avant le lien presse–mercato : les rumeurs de P12 (EtatPresse.Rumeurs) entrent dans le mercato, la seule
        /// source ; la liste de la presse est vidée. Sans effet sur une sauvegarde récente. Appelée par Sauvegarde au chargement.
        /// </summary>
        public static void RumeursPresseVersMercato(Partie S)
        {
            if (S.Presse == null || S.Presse.Rumeurs.Count == 0) return;
            if (S.Merc == null) S.Merc = new EtatMercato { Graine = (S.Seed ?? 1) % 2147483645 + 2 };
            var M_ = S.Merc;
            // P12 gardait la plus récente en tête ; le mercato, à la fin
            foreach (var x in Enumerable.Reverse(S.Presse.Rumeurs))
            {
                bool club = x.Club != null && x.Club == S.User;
                string type = x.Type == "depart" || x.Type == "prolongation" ? x.Type : x.Type == "offre" ? "offre" : club ? "interet" : "transfert";
                M_.Rumeurs.Add(new RumeurMercato
                {
                    Id = "r" + M_.Nid++, Type = type, Pid = x.Pid, Joueur = x.Nom, Vers = x.Vers, De = x.Club, S = x.S, W = Math.Min(x.W, CAL.Length - 1),
                    Etat = x.Etat == "expiree" ? "dementie" : x.Etat ?? "active", Fiab = x.Fiabilite, Club = club, Media = x.Media, Cle = $"p13.rum.{type}.1",
                });
            }
            while (M_.Rumeurs.Count > EtatMercato.MAX_RUMEURS) M_.Rumeurs.RemoveAt(0);
            S.Presse.Rumeurs.Clear();
        }
    }
}
