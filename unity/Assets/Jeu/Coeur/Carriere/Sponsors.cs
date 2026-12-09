using System;
using System.Collections.Generic;
using System.Linq;
using Kickdrive.Coeur.Commun;
using Kickdrive.Coeur.Moteur;
using static Kickdrive.Coeur.Commun.Outils;

namespace Kickdrive.Coeur.Carriere
{
    /* =====================================================================================================================
       P20 · Sponsors inventés à négocier (#426), zone « majeur ». Règles chiffrées : docs/GDD.md § 21.
       - Sponsor maillot (1) et partenaires (3 au plus). Le maillot de la ligue (contrat de base, jamais négocié, jamais rompu)
         paie exactement SPONS(réputation) : un club non géré touche ce qu'il touchait avant P20.
       - Une offre : fixe par semaine, durée (1 à 3 saisons), primes (dernier carré et titre d'un Major ou du Mondial), exclusivité
         de catégorie. La marque a un budget caché (réserve), une durée et une exclusivité préférées, une patience.
       - Un sponsor négocié a une satisfaction (humeur des fans P12, réputation, résultats, polémiques) : sous 32 il s'inquiète,
         sous 20 il peut partir.
       ===================================================================================================================== */

    /// <summary>Contrat (ou offre) de sponsor. Place : maillot ou partenaire. Etat : offre, actif, fini, parti, rompu, expire.</summary>
    public sealed class ContratSponsor
    {
        public string Id, Marque, Cat, Place = "partenaire", Etat = "offre", Msg;
        /// <summary>Fixe par semaine (€), primes par Major ou Mondial (dernier carré, titre).</summary>
        public double Fixe, Top4, Titre;
        public int Duree = 1, Debut, Fin;
        public bool Excl;
        /// <summary>Contrat de base de la ligue (maillot) : paie SPONS(réputation), ne part jamais.</summary>
        public bool Ligue;
        /// <summary>Satisfaction 0 à 100 (départ 60), sensibilité 0,8 à 1,3.</summary>
        public double Satis = 60, Sensib = 1;
        /// <summary>Négociation (cachée à l'écran) : réserve de la marque, patience, coût par saison de l'offre de départ, préférences.</summary>
        public double Reserve = 1.1, Base, Rep0;
        public int Patience = 3, PatMax = 3, PrefDuree = 1, Tours;
        public bool PrefExcl;
        /// <summary>Semaine absolue où l'offre expire ; dernière activation ; saison du dernier avertissement.</summary>
        public int Expire, DerActiv = -99, Averti;
    }

    /// <summary>Réponse de la marque à une proposition : Issue signe, contre, rompu ou invalide ; Cle p20.sp.* (Langue.Tx(Cle, Vals)).</summary>
    public sealed class ResultatSponsor
    {
        public bool Ok;
        public string Issue, Cle;
        public ContratSponsor Offre;
        public (string k, object v)[] Vals = new (string, object)[0];
    }

    public sealed partial class Carriere
    {
        public const int PARTENAIRES_MAX = 3, OFFRES_MAX = 4, OFFRE_SEMAINES = 3, RECHERCHE_ECART = 4, ACTIVATION_ECART = 6;
        public const double RECHERCHE_COUT = 2000, PART_PARTENAIRE = .2, BONUS_EXCL = 1.12;
        /// <summary>Catégories et marques inventées (aucune vraie marque).</summary>
        public static readonly (string cat, string[] marques)[] MARQUES =
        {
            ("boisson", new[] { "Zestrix", "Fulgo", "Bolvane" }),
            ("peripherique", new[] { "Kraxon", "Quillio", "Stratik" }),
            ("banque", new[] { "Banque Alvéa", "Nummo", "Vespera Crédit" }),
            ("telecom", new[] { "Lyrion", "Ondafil", "Telvyo" }),
            ("auto", new[] { "Marvane", "Ferrovo", "Kestrane" }),
            ("mode", new[] { "Sorrelle", "Urbanox", "Maison Tavik" }),
            ("alimentation", new[] { "Crockle", "Pastelli", "Granovo" }),
            ("assurance", new[] { "Haldis", "Protavia", "Garanto" }),
        };

        /* ---------- lecture ---------- */
        public List<ContratSponsor> SponsorsActifs() => Club().Sponsors.Where(c => c.Etat == "actif").ToList();
        public List<ContratSponsor> OffresSponsors() => Club().Offres.Where(c => c.Etat == "offre").ToList();
        public ContratSponsor SponsorMaillot() => SponsorsActifs().FirstOrDefault(c => c.Place == "maillot");
        public ContratSponsor SponsorParId(string id) => Club().Sponsors.Concat(Club().Offres).FirstOrDefault(c => c.Id == id);
        /// <summary>Ce que paie un sponsor actif cette semaine (le maillot de la ligue suit la réputation).</summary>
        public double FixeDe(ContratSponsor c) => c.Ligue ? SPONS(U().Rep) : c.Fixe;
        public double SponsorsParSemaine() => SponsorsActifs().Sum(FixeDe);
        /// <summary>Satisfaction en mots : p20.sat.1 (sur le départ) à p20.sat.4 (ravi).</summary>
        public static string SatisfactionCle(ContratSponsor c) => "p20.sat." + (c.Satis >= 70 ? 4 : c.Satis >= 45 ? 3 : c.Satis >= 25 ? 2 : 1);

        /// <summary>
        /// Attrait du club pour les marques (0,7 à 1,4) : 1 + 0,15 × log2(fans / fans de départ selon la réputation) + (humeur − 50) × 0,004
        /// + 0,05 qualifié pour un Major + 0,1 titre majeur cette saison.
        /// </summary>
        public double Attrait()
        {
            var u = U(); var e = Club(); var sb = S.Sb;
            double r = Math.Max(.25, e.Taille / FansDepart(u.Rep));
            return Clamp(1 + .15 * Math.Log(r, 2) + (HumeurFans() - 50) * .004 + (sb != null && sb.Maj ? .05 : 0) + (sb != null && (sb.Mwin || sb.Wwin) ? .1 : 0), .7, 1.4);
        }

        /// <summary>Chances de dernier carré par LAN estimées par les marques (réputation), le titre en vaut le quart ; 3 LAN par saison.</summary>
        double ChanceTop4() => Clamp((U().Rep - 40) / 120, .02, .45);
        double CoutSaison(double fixe, double top4, double titre) { double p = ChanceTop4(); return fixe * CAL.Length + (top4 * p + titre * p / 4) * 3; }
        double BudgetMarque(ContratSponsor o, int duree, bool excl) =>
            o.Base * o.Reserve * (1 - .06 * Math.Abs(duree - o.PrefDuree)) * (o.PrefExcl && !excl ? .88 : !o.PrefExcl && excl ? 1.05 : 1);

        /* ---------- contrat de la ligue ---------- */
        void SponsorLigue(EtatClub e)
        {
            if (e.Sponsors.Any(c => c.Etat == "actif" && c.Place == "maillot")) return;
            e.Sponsors.RemoveAll(c => c.Ligue);
            e.Sponsors.Insert(0, new ContratSponsor { Id = "lg" + e.Nid++, Marque = "ligue", Cat = "ligue", Place = "maillot", Etat = "actif", Ligue = true, Duree = 1, Debut = S.Season, Fin = S.Season, Satis = 100 });
        }

        /// <summary>Somme des sponsors de la semaine (Weekly) : sans P20 géré, c'est exactement SPONS(réputation).</summary>
        double SponsorsSemaine() => S.User == null || U() == null ? 0 : SponsorsParSemaine();

        /* ---------- offres ---------- */
        ContratSponsor NouvelleOffre(Hasard h, string place)
        {
            var e = Club(); var u = U();
            var actifs = SponsorsActifs();
            var bloquees = new HashSet<string>(actifs.Where(c => c.Excl).Select(c => c.Cat));
            var prises = new HashSet<string>(actifs.Concat(OffresSponsors()).Select(c => c.Marque));
            var cats = MARQUES.Where(m => !bloquees.Contains(m.cat) && m.marques.Any(x => !prises.Contains(x))).ToList();
            if (cats.Count == 0) return null;
            var neuves = cats.Where(m => !actifs.Any(c => c.Cat == m.cat)).ToList();
            var cat = h.Pick(neuves.Count > 0 ? neuves : cats);
            string marque = h.Pick(cat.marques.Where(x => !prises.Contains(x)).ToList());
            bool excl = h.Rnd() < .4; int d = h.Ri(1, 3);
            double fixe = RoundJs(SPONS(u.Rep) * (place == "maillot" ? 1 : PART_PARTENAIRE) * Attrait() * (.95 + h.Rnd() * .2) * (excl ? BONUS_EXCL : 1) / 50) * 50;
            double t4 = h.Rnd() < .6 ? RoundJs(fixe * 3 / 500) * 500 : 0, ti = h.Rnd() < .6 ? RoundJs(fixe * 8 / 500) * 500 : 0;
            var o = new ContratSponsor
            {
                Id = IdClub("sp"), Marque = marque, Cat = cat.cat, Place = place, Etat = "offre", Fixe = fixe, Top4 = t4, Titre = ti, Duree = d, Excl = excl,
                PrefDuree = d, PrefExcl = excl, Reserve = 1.05 + h.Rnd() * .2, Sensib = .8 + h.Rnd() * .5, Expire = SemAbs + OFFRE_SEMAINES, Rep0 = u.Rep,
            };
            o.Patience = o.PatMax = h.Ri(2, 4);
            o.Base = CoutSaison(fixe, t4, ti);
            e.Offres.Add(o);
            var m = NewsAdd(TxC("coeur.p20.sp.offre.t", ("a", marque)),
                TxC((place == "maillot" ? "coeur.p20.sp.offre.maillot" : "coeur.p20.sp.offre.part") + (d == 1 ? ".1" : ""), ("a", marque), ("b", TxC("coeur.p20.cat." + cat.cat)), ("c", Eur(fixe)), ("d", d)),
                new ActionMessage { Type = "sponsor", Pid = o.Id });
            o.Msg = m.Id;
            return o;
        }

        bool PlaceLibre(string place)
        {
            var a = SponsorsActifs();
            return place == "maillot" ? a.Any(c => c.Ligue) : a.Count(c => c.Place == "partenaire") < PARTENAIRES_MAX;
        }

        /// <summary>Demande des offres à une agence de partenariats (2 000 €, toutes les 4 semaines) : 2 offres tout de suite.</summary>
        public ResultatClub ChercherSponsors()
        {
            var e = Club();
            if (S.Fired) return ResultatClub.Non("p20.err.fired");
            int reste = e.DerRecherche + RECHERCHE_ECART - SemAbs;
            if (reste > 0) return ResultatClub.Non("p20.sp.recherche.attente", ("n", reste));
            if (!PlaceLibre("maillot") && !PlaceLibre("partenaire")) return ResultatClub.Non("p20.sp.complet");
            if (!Payer(RECHERCHE_COUT, TxC("coeur.p20.f.agence"))) return new ResultatClub { Cle = "p20.err.argent", Manque = RECHERCHE_COUT - S.Budget.Value };
            e.DerRecherche = SemAbs;
            var h = AleaClub("rech", SemAbs); int n = 0;
            if (PlaceLibre("maillot") && NouvelleOffre(h, "maillot") != null) n++;
            while (n < 2 && PlaceLibre("partenaire") && NouvelleOffre(h, "partenaire") != null) n++;
            return ResultatClub.Fait("p20.sp.recherche.ok", ("n", n));
        }

        /* ---------- négociation ---------- */
        ResultatSponsor RepSp(string issue, string cle, ContratSponsor o, params (string k, object v)[] vals) =>
            new ResultatSponsor { Ok = issue == "signe" || issue == "contre", Issue = issue, Cle = cle, Offre = o, Vals = vals };

        string PourquoiPasSigner(ContratSponsor o, bool excl)
        {
            if (S.Fired) return "p20.err.fired";
            if (!PlaceLibre(o.Place)) return o.Place == "maillot" ? "p20.sp.maillot.pris" : "p20.sp.complet";
            var a = SponsorsActifs();
            if (a.Any(c => c.Excl && c.Cat == o.Cat)) return "p20.sp.exclu";
            if (excl && a.Any(c => !c.Ligue && c.Cat == o.Cat)) return "p20.sp.exclu.deja";
            return null;
        }

        /// <summary>
        /// Contre-proposition du manager (fixe par semaine, durée, primes, exclusivité). La marque accepte si le coût par saison tient
        /// dans son budget (réserve × préférences) et signe tout de suite ; sinon elle perd 1 de patience (2 si on demande plus de 35 %
        /// au-dessus) et revient à mi-chemin entre son offre et son budget ; à 0 elle se retire.
        /// </summary>
        public ResultatSponsor ProposerSponsor(string id, double fixe, int duree, double top4, double titre, bool exclusif)
        {
            var o = Club().Offres.FirstOrDefault(x => x.Id == id && x.Etat == "offre");
            if (o == null) return RepSp("invalide", "p20.sp.inconnue", null);
            duree = (int)Clamp(duree, 1, 3); fixe = Math.Max(0, fixe); top4 = Math.Max(0, top4); titre = Math.Max(0, titre);
            string non = PourquoiPasSigner(o, exclusif);
            if (non != null) return RepSp("invalide", non, o);
            o.Tours++;
            double prop = CoutSaison(fixe, top4, titre), B = BudgetMarque(o, duree, exclusif);
            if (prop <= B + 1e-6)
            {
                o.Fixe = RoundJs(fixe); o.Top4 = RoundJs(top4); o.Titre = RoundJs(titre); o.Duree = duree; o.Excl = exclusif;
                Signer(o);
                return RepSp("signe", "p20.sp.signe", o, ("m", o.Marque));
            }
            o.Patience -= prop > B * 1.35 ? 2 : 1;
            if (o.Patience <= 0)
            {
                o.Etat = "rompu"; Club().Offres.Remove(o); FermerMessage(o);
                return RepSp("rompu", "p20.sp.rompu", o, ("m", o.Marque));
            }
            double cur = CoutSaison(o.Fixe, o.Top4, o.Titre) * BudgetMarque(o, duree, exclusif) / Math.Max(1, BudgetMarque(o, o.Duree, o.Excl));
            double cible = Math.Min(B, Math.Max(cur, cur + (B - cur) * .5));
            double k = prop > 0 ? cible / prop : 0;
            o.Fixe = RoundJs(fixe * k / 50) * 50; o.Top4 = RoundJs(top4 * k / 500) * 500; o.Titre = RoundJs(titre * k / 500) * 500; o.Duree = duree; o.Excl = exclusif;
            return RepSp("contre", "p20.sp.contre", o, ("m", o.Marque), ("f", Eur(o.Fixe)));
        }

        /// <summary>Accepte l'offre telle qu'elle est (l'offre de départ ou la dernière contre-proposition de la marque).</summary>
        public ResultatSponsor SignerSponsor(string id)
        {
            var o = Club().Offres.FirstOrDefault(x => x.Id == id && x.Etat == "offre");
            if (o == null) return RepSp("invalide", "p20.sp.inconnue", null);
            string non = PourquoiPasSigner(o, o.Excl);
            if (non != null) return RepSp("invalide", non, o);
            Signer(o);
            return RepSp("signe", "p20.sp.signe", o, ("m", o.Marque));
        }

        public void RefuserSponsor(string id)
        {
            var o = Club().Offres.FirstOrDefault(x => x.Id == id && x.Etat == "offre");
            if (o == null) return;
            o.Etat = "refuse"; Club().Offres.Remove(o); FermerMessage(o);
        }

        /// <summary>Le message de l'offre n'appelle plus de réponse : marqué fait (signée), ou retiré de la boîte (expirée, refusée, rompue),
        /// pour que les offres non traitées ne chassent pas les autres messages (80 au plus).</summary>
        void FermerMessage(ContratSponsor o, bool retirer = true)
        {
            var m = o.Msg != null ? S.Inbox.FirstOrDefault(x => x.Id == o.Msg) : null;
            if (m == null) return;
            if (retirer) S.Inbox.Remove(m);
            else if (m.Act != null) { m.Act.Done = true; m.Read = true; }
        }

        void Signer(ContratSponsor o)
        {
            var e = Club(); var u = U();
            e.Offres.Remove(o); FermerMessage(o, false);
            if (o.Place == "maillot") foreach (var c in e.Sponsors.Where(x => x.Ligue && x.Etat == "actif")) c.Etat = "fini";
            e.Sponsors.RemoveAll(x => x.Ligue && x.Etat == "fini");
            o.Etat = "actif"; o.Debut = S.Season; o.Fin = S.Season + o.Duree - 1; o.Satis = 60; o.Rep0 = u.Rep;
            e.Sponsors.Add(o);
            var h = AleaClub("signe", o.Id);
            if (PresseActive) Post("club.sponsor", h, new Auteur { Type = "club", Nom = u.Name, Handle = "@" + u.Short, Certifie = true, Audience = 300 }, "pos", 2, V(("c", u.Name), ("m", o.Marque)), S.User);
        }

        /// <summary>Rompre un contrat négocié : indemnité de 6 semaines de fixe ; le maillot revient à la ligue.</summary>
        public ResultatClub RompreSponsor(string id)
        {
            var e = Club(); var c = e.Sponsors.FirstOrDefault(x => x.Id == id && x.Etat == "actif" && !x.Ligue);
            if (c == null) return ResultatClub.Non("p20.sp.inconnue");
            Debiter(c.Fixe * 6, TxC("coeur.p20.f.sp.rupture", ("a", c.Marque)));
            c.Etat = "rompu"; e.Sponsors.Remove(c); SponsorLigue(e);
            return ResultatClub.Fait("p20.sp.rupture", ("m", c.Marque));
        }

        /// <summary>Journée d'activation (tournage, séance de dédicaces) : satisfaction +15, titulaires fatigue +4 ; toutes les 6 semaines, pas pendant un tournoi.</summary>
        public ResultatClub ActiverSponsor(string id)
        {
            var c = Club().Sponsors.FirstOrDefault(x => x.Id == id && x.Etat == "actif" && !x.Ligue);
            if (c == null) return ResultatClub.Non("p20.sp.inconnue");
            if (S.Event != null) return ResultatClub.Non("p20.jf.tournoi");
            int reste = c.DerActiv + ACTIVATION_ECART - SemAbs;
            if (reste > 0) return ResultatClub.Non("p20.sp.activ.attente", ("n", reste));
            c.DerActiv = SemAbs; c.Satis = Clamp(c.Satis + 15, 0, 100);
            foreach (var pid in U().Starters) { var p = Pl(pid); p.Fat = Clamp(p.Fat + 4, 0, 100); }
            return ResultatClub.Fait("p20.sp.activ.ok", ("m", c.Marque));
        }

        /* ---------- la semaine, les primes, la fin de saison ---------- */
        void SponsorsSemaineClub(Hasard h)
        {
            var e = Club(); var u = U(); var sb = S.Sb; int w = SemAbs;
            double humeur = HumeurFans();
            foreach (var c in e.Sponsors.Where(x => x.Etat == "actif" && !x.Ligue).ToList())
            {
                double t = 30 + humeur * .4 + Clamp((u.Rep - c.Rep0) * 1.5, -20, 15) + (sb != null && sb.Maj ? 5 : 0) + ((sb?.MajP ?? 99) <= 4 ? 5 : 0)
                    + (sb != null && (sb.Mwin || sb.Wwin) ? 10 : 0) + (S.Budget < 0 ? -10 : 0);
                t = 50 + (t - 50) * c.Sensib;
                c.Satis = Clamp(c.Satis + (t - c.Satis) * .2, 0, 100);
                if (c.Satis < 20 && h.Rnd() < .3)
                {
                    c.Etat = "parti"; e.Sponsors.Remove(c); SponsorLigue(e);
                    NewsAdd(TxC("coeur.p20.sp.parti.t", ("a", c.Marque)), TxC("coeur.p20.sp.parti.d", ("a", c.Marque), ("b", u.Name)));
                    if (PresseActive) Post("club.sponsor.depart", h, DeMedia(MediaAuHasard(h)), "neg", 2, V(("c", u.Name), ("m", c.Marque)), S.User);
                }
                else if (c.Satis < 32 && c.Averti != S.Season)
                {
                    c.Averti = S.Season;
                    NewsAdd(TxC("coeur.p20.sp.inquiet.t", ("a", c.Marque)), TxC("coeur.p20.sp.inquiet.d", ("a", c.Marque)), new ActionMessage { Type = "sponsor", Pid = c.Id });
                }
            }
            // offres expirées
            foreach (var o in e.Offres.Where(x => x.Expire < w).ToList()) { o.Etat = "expire"; e.Offres.Remove(o); FermerMessage(o); }
            if (S.Fired || OffresSponsors().Count >= OFFRES_MAX) return;
            // nouvelles offres : intersaison (semaine 0) une pour le maillot de la ligue et une pour un partenaire, puis 10 % × attrait par semaine
            if (S.Week == 0)
            {
                if (PlaceLibre("maillot")) NouvelleOffre(h, "maillot");
                if (PlaceLibre("partenaire")) NouvelleOffre(h, "partenaire");
            }
            else if (S.Week < CAL.Length - 1 && h.Rnd() < .1 * Attrait())
            {
                string pl = PlaceLibre("partenaire") && (!PlaceLibre("maillot") || h.Rnd() < .7) ? "partenaire" : PlaceLibre("maillot") ? "maillot" : null;
                if (pl != null) NouvelleOffre(h, pl);
            }
        }

        void SponsorsPrimes(string type, int place)
        {
            foreach (var c in Club().Sponsors.Where(x => x.Etat == "actif" && !x.Ligue).ToList())
            {
                if (c.Top4 > 0) Crediter(c.Top4, TxC("coeur.p20.f.sp.top4", ("a", c.Marque)));
                if (place == 1 && c.Titre > 0) Crediter(c.Titre, TxC("coeur.p20.f.sp.titre", ("a", c.Marque)));
                c.Satis = Clamp(c.Satis + (place == 1 ? 12 : 6), 0, 100);
            }
        }

        void SponsorsFinSaison()
        {
            var e = Club(); var u = U(); var h = AleaClub("finS", S.Season);
            foreach (var c in e.Sponsors.Where(x => x.Etat == "actif" && x.Fin < S.Season).ToList())
            {
                e.Sponsors.Remove(c); c.Etat = "fini";
                if (c.Ligue) continue;
                if (c.Satis >= 45)
                {
                    // la marque propose de prolonger au prix du marché (réputation et attrait du jour) + 5 % de fidélité, mêmes primes
                    double marche = SPONS(u.Rep) * (c.Place == "maillot" ? 1 : PART_PARTENAIRE) * Attrait() * (c.Excl ? BONUS_EXCL : 1) * 1.05;
                    var o = new ContratSponsor
                    {
                        Id = IdClub("sp"), Marque = c.Marque, Cat = c.Cat, Place = c.Place, Etat = "offre", Fixe = RoundJs(marche / 50) * 50, Top4 = c.Top4, Titre = c.Titre,
                        Duree = c.Duree, Excl = c.Excl, PrefDuree = c.Duree, PrefExcl = c.Excl, Reserve = 1.05 + h.Rnd() * .15 + (c.Satis - 45) / 400, Sensib = c.Sensib,
                        Expire = SemAbs + OFFRE_SEMAINES, Rep0 = u.Rep, Patience = 3, PatMax = 3,
                    };
                    o.Base = CoutSaison(o.Fixe, o.Top4, o.Titre);
                    e.Offres.Add(o);
                    o.Msg = NewsAdd(TxC("coeur.p20.sp.prolonge.t", ("a", c.Marque)), TxC(o.Duree == 1 ? "coeur.p20.sp.prolonge.d.1" : "coeur.p20.sp.prolonge.d", ("a", c.Marque), ("c", Eur(o.Fixe)), ("d", o.Duree)),
                        new ActionMessage { Type = "sponsor", Pid = o.Id }).Id;
                }
                else NewsAdd(TxC("coeur.p20.sp.fin.t", ("a", c.Marque)), TxC("coeur.p20.sp.fin.d", ("a", c.Marque)));
            }
            SponsorLigue(e);
            foreach (var c in e.Sponsors.Where(x => x.Ligue)) { c.Debut = S.Season; c.Fin = S.Season; }
        }
    }
}
