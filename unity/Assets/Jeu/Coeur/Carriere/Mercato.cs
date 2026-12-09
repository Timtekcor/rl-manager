using System;
using System.Collections.Generic;
using System.Linq;
using Kickdrive.Coeur.Commun;
using Kickdrive.Coeur.Moteur;
using static Kickdrive.Coeur.Commun.Outils;

namespace Kickdrive.Coeur.Carriere
{
    /* =====================================================================================================================
       P13 · Mercato d'intersaison (#419). Règles chiffrées : docs/GDD.md § 8.
       - Négociation en plusieurs tours avec le club vendeur (indemnité, ou clause libératoire payée) puis avec l'agent du joueur
         (salaire, durée, prime à la signature, clause libératoire, indemnité de départ, part des gains, rôle promis).
       - Le joueur qui veut partir (P11 VeutPartir) refuse de prolonger, reçoit des offres, digère mal les refus et peut forcer
         son départ à la clôture du mercato. L'ordinateur peut payer la clause libératoire d'un joueur du club.
       - Mercato de l'ordinateur plus vivant pendant l'intersaison (semaines 20, 0 et 1) : transferts entre clubs avec offre
         et contre-offre, clauses levées, échanges, super-équipes (plafonnées), pépites ; journée de clôture (semaines 1 et 9).
       - Rumeurs (objets RumeurMercato, branchables par la presse P12 via IEcouteMercato), journal des transferts et annonces
         officielles (AnnonceOfficielle, à afficher comme une affiche).
       - Hasard : un générateur dérivé (EtatMercato.Graine, semaine, sel), jamais H pour les nouveaux tirages.
       - Sauvegarde : clé « merc » (absente des vieilles parties) et « cl » dans le contrat d'un joueur.

       API pour les écrans (toutes les méthodes publiques de cette classe partielle) :
         Négociation  : OuvrirNego, NegoDe, ProposerTransfert, PayerClause, ProposerContrat, AccepterContreOffre, AbandonnerNego
         Offres reçues: RepondreOffre (messages Act.Type == "offer")
         Lecture      : FenetreMercato, SemainesAvantCloture, AgentDe, ClauseDe, RumeursMercato, JournalMercato,
                        AnnoncesMercato, AnnonceMercato, SuperEquipes, BilanMercato
         Écoute       : EcouteursMercato (IEcouteMercato : Rumeur, Transfert)
       ===================================================================================================================== */

    /// <summary>Termes d'un contrat proposé (par vous, par l'agent ou par le club vendeur).</summary>
    public sealed class OffreContrat
    {
        /// <summary>Salaire par mois (€).</summary>
        public double Sal;
        /// <summary>Durée en saisons (1 à 3).</summary>
        public int Dur = 2;
        /// <summary>Prime à la signature (€, payée une fois).</summary>
        public double Prime;
        /// <summary>Clause libératoire (€) ; 0 = aucune.</summary>
        public double Clause;
        /// <summary>Indemnité de départ en mois de salaire (CLAUSE_IND : 0, 3, 6) et part des gains en % (CLAUSE_PART : 0, 5, 10).</summary>
        public int Ind = 3, Part;
        /// <summary>Rôle promis : titulaire, rotation, remplacant (texte p13.role.*). Titulaire et rotation créent une promesse P11.</summary>
        public string Role = "titulaire";
        /// <summary>Indemnité de transfert (étape « club » seulement).</summary>
        public double Fee;

        public OffreContrat Copie() => (OffreContrat)MemberwiseClone();
    }

    /// <summary>Un tour de négociation, pour l'historique affiché : Qui = vous, agent ou club ; Cle = phrase p13.* ; Offre = termes.</summary>
    public sealed class TourNego { public int N; public string Qui, Cle; public OffreContrat Offre; }

    /// <summary>Négociation en cours avec un joueur (et son club). Etape : club, joueur, signee, rompue.</summary>
    public sealed class Negociation
    {
        public string Pid, Club, Etape, Agent;
        public bool Prolong, ClausePayee;
        /// <summary>Patience restante de l'agent et du club vendeur, et leur patience de départ.</summary>
        public int Patience, PatienceMax, PatClub, Tour, Debut;
        /// <summary>Indemnité demandée par le club vendeur, puis accordée.</summary>
        public double FeeDemande, FeeAccorde;
        /// <summary>Score minimal que l'agent accepte : max(seuil de l'agent, score de sa demande − sa tolérance).</summary>
        public double Ancre;
        /// <summary>Ce que demande l'agent (sa dernière contre-offre) : AccepterContreOffre la signe telle quelle.</summary>
        public OffreContrat Demande;
        public List<TourNego> Tours = new List<TourNego>();
    }

    /// <summary>
    /// Réponse à une action de négociation. Issue : accord (club d'accord ou contrat signé), contre (contre-offre dans Contre),
    /// insulte (offre trop basse, patience −2), rompue (plus de patience), signee, invalide (Cle dit pourquoi, rien n'a changé).
    /// Cle : phrase p13.* à afficher avec Vals.
    /// </summary>
    public sealed class ResultatNego
    {
        public bool Ok;
        public string Issue, Cle;
        public (string k, object v)[] Vals = new (string, object)[0];
        public Negociation Nego;
        public OffreContrat Contre;
        public AnnonceOfficielle Annonce;
    }

    /// <summary>
    /// Rumeur de transfert : la seule source de vérité (écran du mercato, fil Flux et conférences de presse P12 la lisent).
    /// Type : transfert, star, clause, jeune, offre, super, interet (un club veut un de vos joueurs), depart (votre joueur veut partir,
    /// une fois par saison), prolongation (Vers = votre club). Etat : active, confirmee, dementie.
    /// </summary>
    public sealed class RumeurMercato
    {
        public string Id, Type, Pid, Joueur, Vers, De, Etat = "active", Cle;
        /// <summary>Média qui l'a sortie (clé de Carriere.MEDIAS, choisie par la presse selon la fiabilité) ; null dans une vieille sauvegarde.</summary>
        public string Media;
        public int S, W;
        /// <summary>Fiabilité de la source, 0 à 100 (texte p13.fiab.1 à 3 via FiabCle). Les rumeurs plausibles se réalisent souvent.</summary>
        public int Fiab;
        /// <summary>Concerne un joueur du club du joueur humain.</summary>
        public bool Club;

        public static string FiabCle(int f) => "p13.fiab." + (f >= 70 ? 3 : f >= 45 ? 2 : 1);
    }

    /// <summary>Une ligne du journal des transferts. Type : transfert, clause, echange, libre, jeune, force, vente, achat, prolong.</summary>
    public sealed class LigneJournal
    {
        public int S, W, Dur;
        public string Pid, Joueur, De, Vers, Type;
        public double Fee, Sal;
        /// <summary>Transfert majeur (note ≥ 75 ou indemnité ≥ 50 000 €) ; Derniere : conclu le jour de la clôture.</summary>
        public bool Majeur, Derniere;
    }

    /// <summary>
    /// Annonce officielle d'un transfert, à afficher comme une affiche à partager : club (couleurs Col1/Col2), joueur, montant,
    /// durée, et une citation du joueur selon son caractère (Langue.Tx(Citation, ("c", NomClub), ("d", NomDe))).
    /// </summary>
    public sealed class AnnonceOfficielle
    {
        public string Id, Pid, Joueur, Club, NomClub, De, NomDe, Type, Citation, Archetype, Col1, Col2, Role;
        public int S, W, Fin, Age, Note;
        public double Fee, Sal;
        /// <summary>Plus grosse indemnité de l'histoire de la partie.</summary>
        public bool Record;
    }

    /// <summary>Point d'appel pour la presse (P12) ou tout autre système : appelé à chaque rumeur et à chaque transfert.</summary>
    public interface IEcouteMercato
    {
        void Rumeur(RumeurMercato r);
        /// <summary>Annonce : null pour un transfert mineur de l'ordinateur.</summary>
        void Transfert(LigneJournal l, AnnonceOfficielle a);
    }

    /// <summary>État du mercato (S.Merc).</summary>
    public sealed class EtatMercato
    {
        public long Graine;
        public int Nid = 1;
        public List<Negociation> Negos = new List<Negociation>();
        public List<RumeurMercato> Rumeurs = new List<RumeurMercato>();
        public List<LigneJournal> Journal = new List<LigneJournal>();
        public List<AnnonceOfficielle> Annonces = new List<AnnonceOfficielle>();
        /// <summary>Offres refusées par joueur qui veut partir (remis à zéro quand il part ou ne veut plus partir).</summary>
        public Ordre<int> Refus = new Ordre<int>();
        /// <summary>Agent qui refuse de reparler : semaine absolue jusqu'à laquelle (exclue).</summary>
        public Ordre<int> Fermees = new Ordre<int>();
        /// <summary>Compteurs par fenêtre (super-équipe, échange par région…), clé « type|région|fenêtre ».</summary>
        public Ordre<int> Cpt = new Ordre<int>();

        public const int MAX_RUMEURS = 60, MAX_JOURNAL = 240, MAX_ANNONCES = 40;

        /* ---------- sauvegarde (clé « merc ») ---------- */
        static JsonNoeud N(double v) => JsonNoeud.De(v);
        static JsonNoeud T(string v) => JsonNoeud.De(v);
        static bool Present(JsonObjet o, string k) => o.A(k) && !o.Get(k).EstNul;
        static string Txt(JsonObjet o, string k) => Present(o, k) ? o.Get(k).Texte : null;
        static double Nb(JsonObjet o, string k, double d = 0) => Present(o, k) && o.Get(k) is JsonNombre n ? n.V : d;
        static int Ent(JsonObjet o, string k, int d = 0) => (int)Nb(o, k, d);
        static bool Vrai(JsonObjet o, string k) => Present(o, k) && o.Get(k) is JsonBool b && b.V;
        static IEnumerable<JsonObjet> Tab(JsonObjet o, string k) => Present(o, k) && o.Get(k) is JsonTableau t ? t.Elements.OfType<JsonObjet>() : Enumerable.Empty<JsonObjet>();
        static JsonObjet Carte(Ordre<int> o) { var j = new JsonObjet(); foreach (var k in o.Cles) j[k] = N(o[k]); return j; }
        static void LireCarte(JsonObjet o, string k, Ordre<int> d) { if (Present(o, k) && o.Get(k) is JsonObjet j) foreach (var c in j.Cles) d[c] = Ent(j, c); }

        static JsonObjet OffreJson(OffreContrat x)
        {
            var o = new JsonObjet(); o["sal"] = N(x.Sal); o["dur"] = N(x.Dur); o["pr"] = N(x.Prime); o["cl"] = N(x.Clause); o["ind"] = N(x.Ind); o["part"] = N(x.Part); o["role"] = T(x.Role); o["fee"] = N(x.Fee);
            return o;
        }

        static OffreContrat LireOffre(JsonObjet o) => o == null ? null : new OffreContrat
        {
            Sal = Nb(o, "sal"), Dur = Ent(o, "dur", 2), Prime = Nb(o, "pr"), Clause = Nb(o, "cl"), Ind = Ent(o, "ind", 3), Part = Ent(o, "part"), Role = Txt(o, "role") ?? "titulaire", Fee = Nb(o, "fee"),
        };

        public static JsonObjet EnJson(EtatMercato e)
        {
            var o = new JsonObjet(); o["g"] = N(e.Graine); o["nid"] = N(e.Nid);
            var ng = new JsonTableau();
            foreach (var n in e.Negos)
            {
                var j = new JsonObjet(); j["pid"] = T(n.Pid); j["club"] = T(n.Club); j["et"] = T(n.Etape); j["ag"] = T(n.Agent); j["prol"] = JsonNoeud.De(n.Prolong); j["cp"] = JsonNoeud.De(n.ClausePayee);
                j["pat"] = N(n.Patience); j["patM"] = N(n.PatienceMax); j["patC"] = N(n.PatClub); j["tour"] = N(n.Tour); j["deb"] = N(n.Debut); j["feeD"] = N(n.FeeDemande); j["feeA"] = N(n.FeeAccorde); j["anc"] = N(n.Ancre);
                j["dem"] = n.Demande == null ? (JsonNoeud)JsonNul.Valeur : OffreJson(n.Demande);
                var ts = new JsonTableau(); foreach (var t in n.Tours) { var x = new JsonObjet(); x["n"] = N(t.N); x["qui"] = T(t.Qui); x["k"] = T(t.Cle); x["o"] = t.Offre == null ? (JsonNoeud)JsonNul.Valeur : OffreJson(t.Offre); ts.Add(x); }
                j["tours"] = ts; ng.Add(j);
            }
            o["negos"] = ng;
            var rm = new JsonTableau();
            foreach (var r in e.Rumeurs)
            {
                var j = new JsonObjet(); j["id"] = T(r.Id); j["type"] = T(r.Type); j["pid"] = T(r.Pid); j["j"] = T(r.Joueur); j["vers"] = T(r.Vers); j["de"] = T(r.De); j["etat"] = T(r.Etat); j["k"] = T(r.Cle);
                if (r.Media != null) j["m"] = T(r.Media);
                j["s"] = N(r.S); j["w"] = N(r.W); j["f"] = N(r.Fiab); j["club"] = JsonNoeud.De(r.Club); rm.Add(j);
            }
            o["rum"] = rm;
            var jr = new JsonTableau();
            foreach (var l in e.Journal)
            {
                var j = new JsonObjet(); j["s"] = N(l.S); j["w"] = N(l.W); j["pid"] = T(l.Pid); j["j"] = T(l.Joueur); j["de"] = T(l.De); j["vers"] = T(l.Vers); j["type"] = T(l.Type);
                j["fee"] = N(l.Fee); j["sal"] = N(l.Sal); j["dur"] = N(l.Dur); j["maj"] = JsonNoeud.De(l.Majeur); j["der"] = JsonNoeud.De(l.Derniere); jr.Add(j);
            }
            o["jour"] = jr;
            var an = new JsonTableau();
            foreach (var a in e.Annonces)
            {
                var j = new JsonObjet(); j["id"] = T(a.Id); j["pid"] = T(a.Pid); j["j"] = T(a.Joueur); j["club"] = T(a.Club); j["nc"] = T(a.NomClub); j["de"] = T(a.De); j["nd"] = T(a.NomDe); j["type"] = T(a.Type);
                j["cit"] = T(a.Citation); j["arch"] = T(a.Archetype); j["c1"] = T(a.Col1); j["c2"] = T(a.Col2); j["role"] = T(a.Role);
                j["s"] = N(a.S); j["w"] = N(a.W); j["fin"] = N(a.Fin); j["age"] = N(a.Age); j["note"] = N(a.Note); j["fee"] = N(a.Fee); j["sal"] = N(a.Sal); j["rec"] = JsonNoeud.De(a.Record);
                an.Add(j);
            }
            o["ann"] = an;
            o["refus"] = Carte(e.Refus); o["ferm"] = Carte(e.Fermees); o["cpt"] = Carte(e.Cpt);
            return o;
        }

        public static EtatMercato DepuisJson(JsonObjet o)
        {
            var e = new EtatMercato { Graine = (long)Nb(o, "g", 1), Nid = Ent(o, "nid", 1) };
            if (e.Graine < 1) e.Graine = 1;
            foreach (var j in Tab(o, "negos"))
            {
                var n = new Negociation
                {
                    Pid = Txt(j, "pid"), Club = Txt(j, "club"), Etape = Txt(j, "et") ?? "joueur", Agent = Txt(j, "ag"), Prolong = Vrai(j, "prol"), ClausePayee = Vrai(j, "cp"),
                    Patience = Ent(j, "pat"), PatienceMax = Ent(j, "patM"), PatClub = Ent(j, "patC"), Tour = Ent(j, "tour"), Debut = Ent(j, "deb"), FeeDemande = Nb(j, "feeD"), FeeAccorde = Nb(j, "feeA"), Ancre = Nb(j, "anc"),
                    Demande = Present(j, "dem") ? LireOffre(j.Get("dem").Objet) : null,
                };
                foreach (var x in Tab(j, "tours")) n.Tours.Add(new TourNego { N = Ent(x, "n"), Qui = Txt(x, "qui"), Cle = Txt(x, "k"), Offre = Present(x, "o") ? LireOffre(x.Get("o").Objet) : null });
                e.Negos.Add(n);
            }
            foreach (var j in Tab(o, "rum"))
                e.Rumeurs.Add(new RumeurMercato
                {
                    Id = Txt(j, "id"), Type = Txt(j, "type"), Pid = Txt(j, "pid"), Joueur = Txt(j, "j"), Vers = Txt(j, "vers"), De = Txt(j, "de"), Etat = Txt(j, "etat") ?? "active", Cle = Txt(j, "k"), Media = Txt(j, "m"),
                    S = Ent(j, "s"), W = Ent(j, "w"), Fiab = Ent(j, "f"), Club = Vrai(j, "club"),
                });
            foreach (var j in Tab(o, "jour"))
                e.Journal.Add(new LigneJournal
                {
                    S = Ent(j, "s"), W = Ent(j, "w"), Pid = Txt(j, "pid"), Joueur = Txt(j, "j"), De = Txt(j, "de"), Vers = Txt(j, "vers"), Type = Txt(j, "type"),
                    Fee = Nb(j, "fee"), Sal = Nb(j, "sal"), Dur = Ent(j, "dur"), Majeur = Vrai(j, "maj"), Derniere = Vrai(j, "der"),
                });
            foreach (var j in Tab(o, "ann"))
                e.Annonces.Add(new AnnonceOfficielle
                {
                    Id = Txt(j, "id"), Pid = Txt(j, "pid"), Joueur = Txt(j, "j"), Club = Txt(j, "club"), NomClub = Txt(j, "nc"), De = Txt(j, "de"), NomDe = Txt(j, "nd"), Type = Txt(j, "type"),
                    Citation = Txt(j, "cit"), Archetype = Txt(j, "arch"), Col1 = Txt(j, "c1"), Col2 = Txt(j, "c2"), Role = Txt(j, "role"),
                    S = Ent(j, "s"), W = Ent(j, "w"), Fin = Ent(j, "fin"), Age = Ent(j, "age"), Note = Ent(j, "note"), Fee = Nb(j, "fee"), Sal = Nb(j, "sal"), Record = Vrai(j, "rec"),
                });
            LireCarte(o, "refus", e.Refus); LireCarte(o, "ferm", e.Fermees); LireCarte(o, "cpt", e.Cpt);
            return e;
        }
    }

    public sealed partial class Carriere
    {
        /* ---------- réglages (GDD § 8) ---------- */
        /// <summary>Patience du club vendeur (tours), semaines de silence d'un agent après une rupture (requin : 6).</summary>
        public const int PAT_CLUB = 3, FERME_SEM = 4, FERME_REQUIN = 6, NEGO_DUREE = 3, EFFECTIF_MAX = 5;
        /// <summary>Offre « insultante » : score sous le seuil de l'agent de plus de 0,7 ; ou indemnité sous 75 % de la demande du club.</summary>
        public const double INSULTE = .7, CLUB_INSULTE = .75, FORCE_PRIX = .75, MAJEUR_FEE = 50000;
        public const int MAJEUR_NOTE = 75, REFUS_FORCE = 2;

        /// <summary>Écouteurs du mercato (presse P12…), non sauvegardés.</summary>
        public readonly List<IEcouteMercato> EcouteursMercato = new List<IEcouteMercato>();

        public EtatMercato Merc()
        {
            if (S.Merc == null) S.Merc = new EtatMercato { Graine = (S.Seed ?? H.Graine) % 2147483645 + 2 };
            return S.Merc;
        }

        Hasard DesM(params object[] sels)
        {
            uint x = Personnalites.Empreinte(Merc().Graine + "|m|" + string.Join("|", sels));
            return new Hasard(x % 2147483646 + 1);
        }

        static double Arr(double v, double pas) => RoundJs(v / pas) * pas;
        static double ArrHaut(double v, double pas) => Math.Ceiling(v / pas - 1e-9) * pas;

        /// <summary>La fenêtre de transferts est ouverte (semaines 0, 1, 9 et 20).</summary>
        public bool FenetreMercato => Wk(Math.Min(S.Week, CAL.Length - 1)).Merc;

        /// <summary>Semaines avant la clôture de la fenêtre en cours (0 : c'est la dernière semaine) ; -1 si fermée.</summary>
        public int SemainesAvantCloture => !FenetreMercato ? -1 : S.Week == 20 ? 2 : S.Week == 0 ? 1 : 0;

        bool Intersaison => S.Week <= 1 || S.Week == 20;
        /// <summary>Identifiant de la fenêtre : l'intersaison va de la semaine 20 aux semaines 0 et 1 de la saison suivante.</summary>
        string Fenetre => S.Week == 20 ? "i" + (S.Season + 1) : S.Week <= 1 ? "i" + S.Season : "h" + S.Season;

        public Agent AgentDe(string pid) => Agents.De(Pl(pid));

        /// <summary>
        /// Clause libératoire en vigueur (null : aucune). Contrats négociés : la valeur choisie. Clubs de l'ordinateur sans clause écrite :
        /// 45 % en ont une, de 40 à 80 mois de salaire (déduite de l'id et de la fin du contrat, donc stable). Vos anciens contrats : aucune.
        /// </summary>
        public double? ClauseDe(Joueur p)
        {
            if (p?.Ct == null || p.Team == null) return null;
            if (p.Ct.Clause.HasValue) return p.Ct.Clause.Value > 0 ? p.Ct.Clause : null;
            if (p.Team == S.User) return null;
            uint h = Personnalites.Empreinte(p.Id + "#clause" + p.Ct.End);
            if (h % 100 >= 45) return null;
            return Arr(p.Ct.Sal * (40 + (h / 100) % 41), 1000);
        }

        /* =========================================== négociation =========================================== */

        static ResultatNego Invalide(string cle, params (string k, object v)[] vals) => new ResultatNego { Ok = false, Issue = "invalide", Cle = cle, Vals = vals };

        public Negociation NegoDe(string pid) => S.Merc?.Negos.FirstOrDefault(n => n.Pid == pid && (n.Etape == "club" || n.Etape == "joueur"));

        bool TitulaireMerite(Joueur p)
        {
            var u = U(); if (u == null) return true;
            var tit = u.Starters.Where(id => id != p.Id).Select(Pl).Where(q => q != null).ToList();
            return tit.Count < 3 || Ovr(p) >= tit.Min(Ovr) - 1;
        }

        /// <summary>Ce que l'agent demande d'entrée (garanti acceptable : son seuil est atteint).</summary>
        OffreContrat DemandeInitiale(Joueur p, bool prol, Agent ag)
        {
            var c = Personnalites.De(p); double a = Ask(p), v = Value(p);
            var d = new OffreContrat
            {
                Sal = ArrHaut(a * (1 + (ag?.Exigence ?? 0)), 50),
                Dur = c.Ambition >= 14 && p.Age <= 24 ? 2 : p.Age >= 27 ? 3 : 2,
                Prime = ag == null ? 0 : ag.Style == "requin" ? Arr(a * 3, 500) : ag.Style == "presse" ? Arr(a, 500) : 0,
                Clause = c.Ambition >= 13 || ag?.Style == "requin" ? Arr(v * 1.5, 1000) : 0,
                Ind = ag?.Style == "requin" ? 6 : 3,
                Part = c.Ego >= 14 ? 5 : 0,
                Role = TitulaireMerite(p) ? "titulaire" : "rotation",
            };
            double sc = ScoreContrat(p, d, prol, ag);
            double seuil = (ag?.Seuil ?? 0) + .05;
            if (sc < seuil) d.Sal = ArrHaut(d.Sal + (seuil - sc) * a / 5, 50);
            return d;
        }

        /// <summary>
        /// Score d'une offre de contrat (≥ seuil de l'agent : accord). Reprend la règle de la négociation d'avant P13 (salaire, réputation,
        /// statut, loyauté, durée, clauses P4) et ajoute prime, clause libératoire, rôle, exigence de l'agent et confiance (P11).
        /// </summary>
        public double ScoreContrat(Joueur p, OffreContrat o, bool prol, Agent ag)
        {
            var c = Personnalites.De(p); var u = U(); double a = Ask(p), v = Value(p);
            int dur = Math.Max(1, Math.Min(3, o.Dur));
            double salEq = o.Sal + o.Prime * (ag?.Style == "requin" ? 1.3 : 1.1) / (12.0 * dur);
            double repF = ((u?.Rep ?? 50) - (Ovr(p) - 25 + (p.Amb - 10) * 1.5)) / 25;
            double sc = (salEq / a - 1) * 5 + repF;
            double role = o.Role == "titulaire" ? .35 : o.Role == "rotation" ? (c.Ambition >= 14 ? -.2 : 0) : -.45;
            if (ag?.Style == "protecteur") role *= 2;
            sc += role;
            if (prol) { sc += p.Loy * .04; var r = S.Vest?.Rel.Ou(p.Id); if (r != null) sc += (r.Conf - 50) / 100; }
            if (dur == 1 && p.Age > 24) sc -= .15;
            if (dur == 3 && p.Age >= 27) sc += .1;
            if (dur == 3 && c.Ambition >= 15 && p.Age <= 23) sc -= .1;
            sc += ClauseAttrait(o.Ind, o.Part) + MaisonAttrait(); // P20 : maison d'équipe
            if (o.Clause > 0) sc += .25 * Clamp(2 - o.Clause / v, 0, 1) * (c.Ambition >= 13 ? 1.4 : 1);
            else if (c.Ambition >= 14 || ag?.Style == "requin") sc -= .15;
            sc -= 5 * (ag?.Exigence ?? 0);
            return sc;
        }

        /// <summary>
        /// Ouvre (ou reprend) une négociation : prolongation d'un joueur du club, ou recrutement (agent libre : tout de suite avec l'agent ;
        /// joueur sous contrat : d'abord le club vendeur, seulement mercato ouvert). Invalide : Cle p13.nego.* dit pourquoi.
        /// </summary>
        public ResultatNego OuvrirNego(string pid, bool prolongation)
        {
            var p = Pl(pid); var u = U();
            if (p == null || u == null) return Invalide("p13.nego.inconnu");
            if (S.Fired) return Invalide("p13.nego.fired");
            var en = NegoDe(pid);
            if (en != null && en.Prolong == prolongation) return new ResultatNego { Ok = true, Issue = "reprise", Cle = "p13.nego.reprise", Nego = en, Contre = en.Demande };
            if (prolongation && p.Team != S.User) return Invalide("p13.nego.club");
            if (!prolongation && p.Team == S.User) return Invalide("p13.nego.soi");
            var M_ = Merc();
            if (M_.Fermees.Ou(pid, -99) > SemAbs) return Invalide("p13.nego.ferme", ("j", p.Nom), ("n", M_.Fermees[pid] - SemAbs));
            if (prolongation && VeutPartir(pid)) return Invalide("p13.nego.depart", ("j", p.Nom));
            if (!prolongation && u.Roster.Count >= EFFECTIF_MAX) return Invalide("p13.nego.complet", ("n", EFFECTIF_MAX));
            if (!prolongation && p.Team != null && !FenetreMercato) return Invalide("p13.nego.fenetre");
            var ag = Agents.De(p);
            var d = DemandeInitiale(p, prolongation, ag);
            if (d.Sal > Ask(p) * 2.2) return Invalide("p13.nego.rep", ("j", p.Nom), ("e", u.Name));
            var n = new Negociation
            {
                Pid = pid, Prolong = prolongation, Agent = ag?.Id, Debut = SemAbs, Demande = d,
                Patience = (ag?.Patience ?? 4) + (prolongation && p.Loy >= 15 ? 1 : 0), PatClub = PAT_CLUB,
                Etape = !prolongation && p.Team != null ? "club" : "joueur", Club = prolongation ? null : p.Team,
            };
            n.PatienceMax = n.Patience;
            n.Ancre = Math.Max(ag?.Seuil ?? 0, ScoreContrat(p, d, prolongation, ag) - (ag?.Tolerance ?? .4));
            if (n.Etape == "club")
            {
                var t = Team(p.Team);
                double mult = 1;
                var top2 = ParNote(t.Roster.Select(Pl), true).Take(2).ToList();
                if (top2.Contains(p)) mult *= 1.25;
                if (t.Rep > u.Rep) mult *= 1.15;
                if (p.Ct != null && p.Ct.End <= S.Season) mult *= .6; else if (p.Ct != null && p.Ct.End == S.Season + 1) mult *= .85;
                n.FeeDemande = Arr(Value(p) * mult, 500);
                n.Tours.Add(new TourNego { N = 0, Qui = "club", Cle = "p13.club.demande", Offre = new OffreContrat { Fee = n.FeeDemande } });
            }
            else n.Tours.Add(new TourNego { N = 0, Qui = "agent", Cle = ag == null ? "p13.nego.demande.famille" : "p13.nego.demande." + ag.Style, Offre = d.Copie() });
            M_.Negos.RemoveAll(x => x.Pid == pid);
            M_.Negos.Add(n);
            return new ResultatNego { Ok = true, Issue = "ouverte", Cle = n.Etape == "club" ? "p13.club.demande" : n.Tours[0].Cle, Nego = n, Contre = n.Etape == "club" ? new OffreContrat { Fee = n.FeeDemande } : d.Copie(), Vals = new (string, object)[] { ("j", p.Nom), ("e", Eur(n.FeeDemande)) } };
        }

        void Rompre(Negociation n, Joueur p, Agent ag)
        {
            n.Etape = "rompue"; Merc().Negos.Remove(n);
            Merc().Fermees[n.Pid] = SemAbs + (ag?.Style == "requin" ? FERME_REQUIN : FERME_SEM);
            if (n.Prolong && p.Team == S.User) { p.Mor = Clamp(p.Mor - 5, 5, 100); var r = Rel(p.Id); r.Conf = Clamp(r.Conf - 5, 0, 100); Souvenir(r, "nego_rompue", "neg"); }
        }

        /// <summary>Étape « club » : propose une indemnité au club vendeur (il accepte, fait une contre-offre ou refuse).</summary>
        public ResultatNego ProposerTransfert(string pid, double fee)
        {
            var n = NegoDe(pid); var p = Pl(pid);
            if (n == null || p == null) return Invalide("p13.nego.inconnu");
            if (n.Etape != "club") return Invalide("p13.nego.etape");
            if (p.Team != n.Club) { Merc().Negos.Remove(n); return Invalide("p13.nego.parti", ("j", p.Nom)); }
            if (!FenetreMercato) return Invalide("p13.nego.fenetre");
            if (fee > (S.Budget ?? 0)) return Invalide("p13.nego.budget");
            n.Tour++;
            n.Tours.Add(new TourNego { N = n.Tour, Qui = "vous", Cle = "p13.vous.fee", Offre = new OffreContrat { Fee = fee } });
            var t = Team(n.Club);
            if (fee >= n.FeeDemande)
            {
                n.FeeAccorde = fee; n.Etape = "joueur";
                n.Tours.Add(new TourNego { N = n.Tour, Qui = "club", Cle = "p13.club.accord", Offre = new OffreContrat { Fee = fee } });
                return new ResultatNego { Ok = true, Issue = "accord", Cle = "p13.club.accord", Nego = n, Contre = n.Demande.Copie(), Vals = new (string, object)[] { ("c", t.Name), ("e", Eur(fee)), ("j", p.Nom) } };
            }
            bool insulte = fee < n.FeeDemande * CLUB_INSULTE;
            n.PatClub -= insulte ? 2 : 1;
            if (n.PatClub <= 0)
            {
                n.Etape = "rompue"; Merc().Negos.Remove(n);
                n.Tours.Add(new TourNego { N = n.Tour, Qui = "club", Cle = "p13.club.rompu" });
                return new ResultatNego { Ok = true, Issue = "rompue", Cle = "p13.club.rompu", Nego = n, Vals = new (string, object)[] { ("c", t.Name), ("j", p.Nom) } };
            }
            if (!insulte) n.FeeDemande = Math.Max(fee, Arr((n.FeeDemande * 2 + fee) / 3, 500));
            string cle = insulte ? "p13.club.insulte" : "p13.club.contre";
            n.Tours.Add(new TourNego { N = n.Tour, Qui = "club", Cle = cle, Offre = new OffreContrat { Fee = n.FeeDemande } });
            return new ResultatNego { Ok = true, Issue = insulte ? "insulte" : "contre", Cle = cle, Nego = n, Contre = new OffreContrat { Fee = n.FeeDemande }, Vals = new (string, object)[] { ("c", t.Name), ("e", Eur(n.FeeDemande)), ("j", p.Nom) } };
        }

        /// <summary>Étape « club » : paie la clause libératoire (le club ne peut pas refuser) ; l'argent part seulement si le joueur signe.</summary>
        public ResultatNego PayerClause(string pid)
        {
            var n = NegoDe(pid); var p = Pl(pid);
            if (n == null || p == null) return Invalide("p13.nego.inconnu");
            if (n.Etape != "club") return Invalide("p13.nego.etape");
            var cl = ClauseDe(p);
            if (cl == null) return Invalide("p13.club.pasclause", ("j", p.Nom));
            if (!FenetreMercato) return Invalide("p13.nego.fenetre");
            if (cl.Value > (S.Budget ?? 0)) return Invalide("p13.nego.budget");
            n.FeeAccorde = cl.Value; n.ClausePayee = true; n.Etape = "joueur"; n.Tour++;
            n.Tours.Add(new TourNego { N = n.Tour, Qui = "vous", Cle = "p13.vous.clause", Offre = new OffreContrat { Fee = cl.Value } });
            return new ResultatNego { Ok = true, Issue = "accord", Cle = "p13.club.clause", Nego = n, Contre = n.Demande.Copie(), Vals = new (string, object)[] { ("c", Team(p.Team).Name), ("e", Eur(cl.Value)), ("j", p.Nom) } };
        }

        /// <summary>Étape « joueur » : propose un contrat à l'agent. Accord : le contrat est signé (Issue signee, Annonce remplie).</summary>
        public ResultatNego ProposerContrat(string pid, OffreContrat o)
        {
            var n = NegoDe(pid); var p = Pl(pid);
            if (n == null || p == null || o == null) return Invalide("p13.nego.inconnu");
            if (n.Etape != "joueur") return Invalide("p13.nego.etape");
            o = o.Copie(); o.Dur = Math.Max(1, Math.Min(3, o.Dur)); o.Sal = Math.Max(0, o.Sal); o.Prime = Math.Max(0, o.Prime); o.Clause = Math.Max(0, o.Clause);
            if (Array.IndexOf(CLAUSE_IND, o.Ind) < 0) o.Ind = 3;
            if (Array.IndexOf(CLAUSE_PART, o.Part) < 0) o.Part = 0;
            if (o.Role != "titulaire" && o.Role != "rotation" && o.Role != "remplacant") o.Role = "rotation";
            var ag = Agents.Par(n.Agent);
            double cout = n.FeeAccorde + o.Prime + Agents.CommissionDe(ag, o.Sal);
            if (cout > (S.Budget ?? 0)) return Invalide("p13.nego.budget");
            n.Tour++;
            n.Tours.Add(new TourNego { N = n.Tour, Qui = "vous", Cle = "p13.vous.contrat", Offre = o.Copie() });
            double seuil = n.Ancre;
            var h = DesM("nego", pid, n.Debut, n.Tour);
            double sc = ScoreContrat(p, o, n.Prolong, ag) + (h.Rnd() - .5) * .1;
            // une offre au moins aussi bonne que la dernière demande de l'agent est toujours acceptée (avant : le bruit et le seuil
            // pouvaient faire rompre l'agent sur sa propre demande)
            bool demandeTenue = n.Demande != null && ScoreContrat(p, o, n.Prolong, ag) >= ScoreContrat(p, n.Demande, n.Prolong, ag) - 1e-9;
            if (sc >= seuil || demandeTenue) return Conclure(n, p, o, ag);
            bool insulte = sc < seuil - INSULTE;
            n.Patience -= insulte ? 2 : 1;
            if (n.Patience <= 0)
            {
                Rompre(n, p, ag);
                n.Tours.Add(new TourNego { N = n.Tour, Qui = "agent", Cle = "p13.nego.rompue" });
                return new ResultatNego { Ok = true, Issue = "rompue", Cle = "p13.nego.rompue", Nego = n, Vals = new (string, object)[] { ("j", p.Nom), ("n", Merc().Fermees[pid] - SemAbs) } };
            }
            OffreContrat contre;
            if (insulte) contre = n.Demande.Copie();
            else
            {
                // l'agent garde vos termes et demande le salaire qui lui manque ; s'il dépasse de 25 % sa demande, il revient à sa demande
                contre = o.Copie();
                double cible = seuil + .05, s0 = ScoreContrat(p, contre, n.Prolong, ag);
                if (ag?.Style == "presse") cible -= .03;
                contre.Sal = ArrHaut(contre.Sal + Math.Max(0, cible - s0) * Ask(p) / 5, 50);
                if (contre.Sal > n.Demande.Sal * 1.25) contre = n.Demande.Copie();
            }
            n.Demande = contre;
            string cle = insulte ? "p13.nego.insulte" : "p13.nego.contre." + (ag?.Style ?? "famille");
            n.Tours.Add(new TourNego { N = n.Tour, Qui = "agent", Cle = cle, Offre = contre.Copie() });
            return new ResultatNego { Ok = true, Issue = insulte ? "insulte" : "contre", Cle = cle, Nego = n, Contre = contre.Copie(), Vals = new (string, object)[] { ("j", p.Nom), ("s", Eur(contre.Sal)), ("n", n.Patience) } };
        }

        /// <summary>Accepte la dernière demande : à l'étape club, paie l'indemnité demandée ; à l'étape joueur, signe la contre-offre de l'agent.</summary>
        public ResultatNego AccepterContreOffre(string pid)
        {
            var n = NegoDe(pid); var p = Pl(pid);
            if (n == null || p == null) return Invalide("p13.nego.inconnu");
            if (n.Etape == "club") return ProposerTransfert(pid, n.FeeDemande);
            var ag = Agents.Par(n.Agent); var o = n.Demande.Copie();
            if (n.FeeAccorde + o.Prime + Agents.CommissionDe(ag, o.Sal) > (S.Budget ?? 0)) return Invalide("p13.nego.budget");
            n.Tour++;
            n.Tours.Add(new TourNego { N = n.Tour, Qui = "vous", Cle = "p13.vous.accepte", Offre = o.Copie() });
            return Conclure(n, p, o, ag);
        }

        public void AbandonnerNego(string pid) => S.Merc?.Negos.RemoveAll(n => n.Pid == pid);

        ResultatNego Conclure(Negociation n, Joueur p, OffreContrat o, Agent ag)
        {
            var u = U(); string de = p.Team;
            if (!n.Prolong && u.Roster.Count >= EFFECTIF_MAX) return Invalide("p13.nego.complet", ("n", EFFECTIF_MAX));
            if (!n.Prolong && p.Team != n.Club) { Merc().Negos.Remove(n); return Invalide("p13.nego.parti", ("j", p.Nom)); }
            double comm = Agents.CommissionDe(ag, o.Sal);
            if (n.FeeAccorde > 0) PayerTransfert(p, n.FeeAccorde);
            if (o.Prime > 0) Debiter(o.Prime, $"Transfert : prime à la signature de {p.Nom}");
            if (comm > 0) Debiter(comm, $"Transfert : commission de l’agent de {p.Nom}");
            if (n.Prolong) p.Ct = new ContratJoueur { Sal = o.Sal, End = p.Ct.End + o.Dur };
            else { Sign(p, u, o.Sal, S.Season + o.Dur - 1); S.Know[p.Id] = 100; S.Watch.Remove(p.Id); }
            p.Ct.Ind = o.Ind; p.Ct.Part = o.Part; p.Ct.Clause = o.Clause;
            p.Mor = Clamp(p.Mor + 6, 5, 100);
            if ((o.Role == "titulaire" || o.Role == "rotation") && PromesseDe(p.Id) == null)
                Vest().Prom.Add(new Promesse { Pid = p.Id, Type = o.Role, Debut = SemAbs, Duree = o.Role == "titulaire" ? 4 : 6, Seuil = 3 });
            var r = Rel(p.Id); r.Conf = Clamp(r.Conf + 4, 0, 100); Souvenir(r, n.Prolong ? "prolonge" : "signe", "pos");
            n.Etape = "signee"; Merc().Negos.Remove(n);
            n.Tours.Add(new TourNego { N = n.Tour, Qui = "agent", Cle = "p13.nego.accord", Offre = o.Copie() });
            string type = n.Prolong ? "prolong" : n.ClausePayee ? "clause" : de != null ? "achat" : "libre";
            var a = Enregistrer(p, de, S.User, type, n.FeeAccorde, o.Sal, o.Dur, false, true, o.Role);
            if (n.Prolong) NewsAdd(Langue.TxFr("coeur.p13.prol.t", ("j", p.Nom)), Langue.TxFr("coeur.p13.prol.1", ("j", p.Nom), ("f", p.Ct.End), ("s", Eur(o.Sal))));
            else if (de != null) NewsAdd(Langue.TxFr("coeur.p13.signe.t", ("j", p.Nom), ("c", u.Name)), Langue.TxFr("coeur.p13.signe.2", ("j", p.Nom), ("d", Team(de)?.Name ?? ""), ("e", Eur(n.FeeAccorde)), ("f", p.Ct.End), ("s", Eur(o.Sal))));
            else NewsAdd(Langue.TxFr("coeur.p13.signe.t", ("j", p.Nom), ("c", u.Name)), Langue.TxFr("coeur.p13.signe.1", ("j", p.Nom), ("f", p.Ct.End), ("s", Eur(o.Sal))));
            S.Inbox[0].Read = true;
            return new ResultatNego { Ok = true, Issue = "signee", Cle = "p13.nego.accord", Nego = n, Annonce = a, Vals = new (string, object)[] { ("j", p.Nom), ("e", u.Name), ("f", p.Ct.End) } };
        }

        /* =========================================== offres reçues =========================================== */

        /// <summary>
        /// Réponse à une offre pour un joueur du club (message Act.Type == "offer"). Renvoie null si c'est fait, sinon une clé p13.offre.*
        /// (vente impossible : règle régionale). Refuser l'offre d'un joueur qui veut partir le fâche (voir RefuserDepart).
        /// </summary>
        public string RepondreOffre(string msgId, bool oui)
        {
            var m = S.Inbox.FirstOrDefault(x => x.Id == msgId);
            if (m?.Act == null || m.Act.Type != "offer" || m.Act.Done == true) return "p13.offre.traitee";
            var u = U(); var p = Pl(m.Act.Pid); var b = Team(m.Act.From);
            if (oui && p != null && p.Team == S.User && b != null)
            {
                if (!IsImport(p, u) && NbLocaux(u, p.Id) < LOCAUX_MIN && u.Roster.Count > 3) return "p13.offre.regle";
                m.Act.Done = true; m.Read = true;
                DepartUser(p, b, m.Act.Fee, "vente", false);
                return null;
            }
            m.Act.Done = true; m.Read = true;
            if (p != null && p.Team == S.User) RefuserDepart(p, b, true);
            return null;
        }

        /// <summary>Refus d'une offre (ou offre laissée sans réponse à la clôture) : un ambitieux est déçu ; celui qui veut partir le prend très mal.</summary>
        void RefuserDepart(Joueur p, Equipe b, bool explicite)
        {
            if (!VeutPartir(p.Id)) { if (explicite && p.Amb > 13) p.Mor = Clamp(p.Mor - 10, 5, 100); return; }
            var c = Personnalites.De(p); var M_ = Merc();
            int n = M_.Refus.Ou(p.Id, 0) + 1; M_.Refus[p.Id] = n;
            p.Mor = Clamp(p.Mor - (c.Ego >= 15 ? 12 : 8), 5, 100);
            var r = Rel(p.Id); r.Conf = Clamp(r.Conf - 8, 0, 100); r.Rancune = Math.Min(5, r.Rancune + 1); Souvenir(r, "offre_refusee", "neg");
            if (n >= REFUS_FORCE && PeutForcer(p)) NewsAdd(Langue.TxFr("coeur.p13.ultimatum.t", ("j", p.Nom)), Langue.TxFr("coeur.p13.ultimatum.1", ("j", p.Nom)));
            else NewsAdd(Langue.TxFr("coeur.p13.refus.t", ("j", p.Nom)), Langue.TxFr("coeur.p13.refus.1", ("j", p.Nom), ("c", b?.Name ?? "")));
        }

        /// <summary>Peut forcer son départ : ego ≥ 13, loyauté ≤ 8 ou agent requin.</summary>
        bool PeutForcer(Joueur p) { var c = Personnalites.De(p); return c.Ego >= 13 || c.Loyaute <= 8 || Agents.De(p)?.Style == "requin"; }

        /* =========================================== transferts =========================================== */

        /// <summary>Entente de départ avec les nouveaux coéquipiers tirée par le mercato (Sign ne tire alors rien dans H).</summary>
        void PreChem(Joueur p, Equipe t, Hasard h)
        {
            foreach (var oid in t.Roster)
                if (oid != p.Id && !p.Chem.ContainsKey(oid)) { double c = t.Id == S.User ? 18 : h.Ri(15, 30); p.Chem[oid] = c; var q = Pl(oid); if (q != null) q.Chem[p.Id] = c; }
        }

        /// <summary>Un joueur du club part (vente acceptée, clause payée, départ forcé) : argent, contrat chez l'acheteur, académie si besoin.</summary>
        void DepartUser(Joueur p, Equipe b, double fee, string type, bool derniere)
        {
            var h = DesM("dep", SemAbs, p.Id);
            Crediter(fee, type == "clause" ? $"Vente de {p.Nom} (clause libératoire)" : $"Vente de {p.Nom}");
            b.Budget -= fee;
            if (b.Roster.Count >= 4) { var w = ParNote(b.Roster.Select(Pl), false).FirstOrDefault(); if (w != null) Release(w); }
            PreChem(p, b, h);
            Sign(p, b, Math.Max(Ask(p), p.Ct?.Sal ?? 0), S.Season + 2);
            M.FixStarters(b);
            Merc().Refus.Retirer(p.Id); AbandonnerNego(p.Id);
            EnsureRoster();
            Enregistrer(p, S.User, b.Id, type, fee, p.Ct.Sal, 3, derniere, true, null);
        }

        /// <summary>Transfert entre clubs de l'ordinateur : le plus faible de l'acheteur s'en va (effectif stable), le vendeur se complète.</summary>
        void TransfertIA(Joueur p, Equipe vers, double fee, string type, Hasard h, bool derniere)
        {
            var de = Team(p.Team);
            vers.Budget -= fee; if (de != null) de.Budget += fee;
            if (vers.Roster.Count >= 3) { var w = ParNote(vers.Roster.Select(Pl), false).FirstOrDefault(); if (w != null) Release(w); }
            PreChem(p, vers, h);
            Sign(p, vers, Ask(p), S.Season + h.Ri(1, 2));
            if (h.Rnd() < .45) p.Ct.Clause = Arr(p.Ct.Sal * h.Ri(40, 80), 1000); else p.Ct.Clause = 0;
            if (de != null) Completer(de, h);
            Enregistrer(p, de?.Id, vers.Id, type, fee, p.Ct.Sal, p.Ct.End - S.Season + 1, derniere, false, null);
        }

        /// <summary>Un club de l'ordinateur à moins de 3 joueurs signe le meilleur agent libre de sa région (sinon fillAI).</summary>
        void Completer(Equipe t, Hasard h)
        {
            while (t.Roster.Count < 3)
            {
                var b = ParNote(S.Players.Valeurs().Where(x => x.Team == null && x.Region == t.Region && AiPeut(t, x)), true).FirstOrDefault();
                if (b == null) { FillAI(t); return; }
                PreChem(b, t, h); Sign(b, t, Ask(b), S.Season + 1);
            }
        }

        /// <summary>Journal, annonce (transferts du club, ou majeurs), message du monde, écouteurs.</summary>
        AnnonceOfficielle Enregistrer(Joueur p, string de, string vers, string type, double fee, double sal, int dur, bool derniere, bool club, string role, bool news = true)
        {
            var M_ = Merc();
            bool majeur = club || Ovr(p) >= MAJEUR_NOTE || fee >= MAJEUR_FEE;
            var l = new LigneJournal { S = S.Season, W = Math.Min(S.Week, CAL.Length - 1), Pid = p.Id, Joueur = p.Nom, De = de, Vers = vers, Type = type, Fee = fee, Sal = sal, Dur = dur, Majeur = majeur, Derniere = derniere };
            M_.Journal.Add(l); if (M_.Journal.Count > EtatMercato.MAX_JOURNAL) M_.Journal.RemoveAt(0);
            TrancherRumeurs(p.Id, de, vers, type);
            AnnonceOfficielle a = null;
            if (majeur)
            {
                var tv = Team(vers); var td = Team(de);
                var c = Personnalites.De(p);
                string sorte = type == "prolong" ? "prolong" : de == S.User && vers != S.User ? "depart" : "arrivee";
                string grp = GroupeCitation(c.Archetype);
                int v = 1 + (int)(Personnalites.Empreinte(p.Id + "#cit" + S.Season + type) % 2);
                double rec = M_.Annonces.Count > 0 ? M_.Annonces.Max(x => x.Fee) : 0;
                rec = Math.Max(rec, M_.Journal.Take(M_.Journal.Count - 1).Select(x => x.Fee).DefaultIfEmpty(0).Max());
                a = new AnnonceOfficielle
                {
                    Id = "an" + M_.Nid++, Pid = p.Id, Joueur = p.Nom, Club = vers, NomClub = tv?.Name, De = de, NomDe = td?.Name, Type = type, Archetype = c.Archetype,
                    Citation = $"p13.cit.{sorte}.{grp}.{v}", Col1 = tv?.Col[0], Col2 = tv?.Col[1], Role = role, S = l.S, W = l.W, Fin = S.Season + Math.Max(1, dur) - 1,
                    Age = p.Age, Note = Ovr(p), Fee = fee, Sal = sal, Record = fee >= MAJEUR_FEE && fee > rec,
                };
                if (type == "prolong" && p.Ct != null) a.Fin = p.Ct.End;
                M_.Annonces.Add(a); if (M_.Annonces.Count > EtatMercato.MAX_ANNONCES) M_.Annonces.RemoveAt(0);
                if (!news) { }
                else if (!club && tv != null)
                {
                    if (type == "clause") NewsMonde(Langue.TxFr("coeur.p13.vente.t", ("j", p.Nom), ("c", tv.Name)), Langue.TxFr("coeur.p13.monde.clause", ("j", p.Nom), ("c", tv.Name), ("d", td?.Name ?? ""), ("e", Eur(fee))));
                    else if (type == "echange") NewsMonde(Langue.TxFr("coeur.p13.vente.t", ("j", p.Nom), ("c", tv.Name)), Langue.TxFr("coeur.p13.monde.echange", ("j", p.Nom), ("c", tv.Name), ("d", td?.Name ?? "")));
                    else if (td != null) NewsMonde(Langue.TxFr("coeur.p13.vente.t", ("j", p.Nom), ("c", tv.Name)), Langue.TxFr(derniere ? "coeur.p13.monde.derniere" : "coeur.p13.monde.1", ("j", p.Nom), ("c", tv.Name), ("d", td.Name), ("e", Eur(fee))));
                    else NewsMonde(Langue.TxFr("coeur.p13.vente.t", ("j", p.Nom), ("c", tv.Name)), Langue.TxFr(type == "jeune" ? "coeur.p13.monde.jeune" : "coeur.p13.monde.libre", ("j", p.Nom), ("c", tv.Name), ("a", p.Age)));
                }
                else if (club && de == S.User && tv != null)
                {
                    string k = type == "clause" ? "coeur.p13.clause" : type == "force" ? "coeur.p13.force" : "coeur.p13.vente";
                    NewsAdd(Langue.TxFr(k + ".t", ("j", p.Nom), ("c", tv.Name)), Langue.TxFr(k + ".1", ("j", p.Nom), ("c", tv.Name), ("e", Eur(fee))));
                }
            }
            foreach (var e in EcouteursMercato) e.Transfert(l, a);
            return a;
        }

        static string GroupeCitation(string arch)
        {
            switch (arch)
            {
                case "gagneur": case "ambitieux": return "gagneur";
                case "star_capricieuse": return "star";
                case "leader_calme": case "leader_volcanique": return "leader";
                case "fidele": return "fidele";
                case "mercenaire": return "mercenaire";
                case "pro": case "imperturbable": return "pro";
                default: return "discret";
            }
        }

        /* =========================================== la semaine du mercato =========================================== */

        /// <summary>Qui est dans quel club avant aiMarket (pour journaliser ses mouvements).</summary>
        Dictionary<string, string> MercatoAvant() => S.Players.Valeurs().ToDictionary(p => p.Id, p => p.Team);

        /// <summary>Journalise les mouvements faits par aiMarket (recrues libres, transferts) sans en changer les règles.</summary>
        void MercatoApres(Dictionary<string, string> avant)
        {
            foreach (var p in S.Players.Valeurs())
            {
                if (!avant.TryGetValue(p.Id, out var de)) de = null;
                if (p.Team == de || p.Team == null || p.Team == S.User) continue;
                Enregistrer(p, de, p.Team, de == null ? "libre" : "transfert", de == null ? 0 : Value(p), p.Ct?.Sal ?? 0, p.Ct != null ? p.Ct.End - S.Season + 1 : 1, false, false, null, false);
            }
        }

        /// <summary>Appelée à la fin de Weekly : nettoyage, rumeurs, mercato de l'ordinateur, offres et clauses pour vos joueurs, clôture.</summary>
        void MercatoSemaine()
        {
            if (S.User == null) return;
            var M_ = Merc(); int w = S.Week;
            M_.Negos.RemoveAll(n => SemAbs - n.Debut >= NEGO_DUREE || (n.Etape == "club" && !FenetreMercato) || !S.Players.Contient(n.Pid));
            foreach (var k in M_.Refus.Cles.ToList()) if (!S.Players.Contient(k) || Pl(k).Team != S.User || !VeutPartir(k)) M_.Refus.Retirer(k);
            foreach (var k in M_.Fermees.Cles.ToList()) if (M_.Fermees[k] <= SemAbs) M_.Fermees.Retirer(k);
            string f = Fenetre;
            foreach (var k in M_.Cpt.Cles.ToList()) if (!k.EndsWith("|" + f, StringComparison.Ordinal)) M_.Cpt.Retirer(k);
            if (w == 8 || w == 19 || w == 20 || w == 0) Rumeurs(DesM("rum", SemAbs));
            if (!FenetreMercato) return;
            var h = DesM("ia", SemAbs);
            MercatoIA(h, Intersaison ? 1 : .5, false);
            if (!S.Fired) MercatoClub(DesM("club", SemAbs));
            if (w == 1 || w == 9) Cloture(DesM("clo", SemAbs));
        }

        int Cpt(string type, string reg) => Merc().Cpt.Ou(type + "|" + reg + "|" + Fenetre, 0);
        void CptPlus(string type, string reg) { string k = type + "|" + reg + "|" + Fenetre; Merc().Cpt[k] = Merc().Cpt.Ou(k, 0) + 1; }

        /// <summary>Moyenne des 3 meilleures notes de l'effectif (sans « sans », avec « avec »).</summary>
        double Top3(Equipe t, Joueur avec = null, Joueur sans = null)
        {
            var l = t.Roster.Select(Pl).Where(q => q != null && q != sans).Select(q => (double)Ovr(q)).ToList();
            if (avec != null) l.Add(Ovr(avec));
            return l.OrderByDescending(x => x).Take(3).DefaultIfEmpty(0).Average();
        }

        /// <summary>
        /// Plafond des super-équipes : après le transfert, le trio de l'acheteur ne dépasse pas de plus de 3 points le meilleur trio des
        /// AUTRES clubs de la région (pas d'effet cliquet d'une fenêtre à l'autre).
        /// </summary>
        bool SousPlafond(Equipe t, Joueur p)
        {
            var weak = ParNote(t.Roster.Select(Pl), false).FirstOrDefault();
            var de = p.Team != null ? Team(p.Team) : null;
            double apres = Top3(t, p, t.Roster.Count >= 3 ? weak : null);
            double best = S.Teams.Valeurs().Where(x => x.Region == t.Region && x != t).Max(x => x == de ? Top3(x, null, p) : Top3(x));
            return apres <= best + 3;
        }

        IEnumerable<Equipe> ClubsIA(string reg) => S.Teams.Valeurs().Where(t => t.Id != S.User && t.Region == reg);

        /// <summary>Mercato de l'ordinateur (intensité 1 en intersaison, 0,5 en milieu de saison ; clôture : transferts de dernière minute).</summary>
        void MercatoIA(Hasard h, double intens, bool derniere)
        {
            foreach (var reg in REG)
            {
                var clubs = ClubsIA(reg.Cle).OrderBy(t => t.Id, StringComparer.Ordinal).ToList();
                if (clubs.Count < 2) continue;
                // 1. super-équipe : un club du haut de tableau va chercher la star d'un club plus petit (1 par région et par fenêtre)
                if (intens >= 1 && Cpt("star", reg.Cle) == 0 && h.Rnd() < .4) StarIA(clubs, reg.Cle, h, derniere);
                // 2. offres entre clubs, avec contre-offre du vendeur ; un club cité par une rumeur plausible passe plus souvent à l'acte
                foreach (var t in clubs)
                {
                    var rum = Merc().Rumeurs.FirstOrDefault(r => r.Etat == "active" && !r.Club && r.Vers == t.Id && r.Fiab >= 55);
                    double ch = .08 * intens + (rum != null ? rum.Fiab / 100.0 * .6 : 0);
                    if (h.Rnd() < ch) OffreIA(t, h, derniere);
                }
                // 3. échange de joueurs (1 par région et par fenêtre)
                if (intens >= 1 && Cpt("echange", reg.Cle) == 0 && h.Rnd() < .2) EchangeIA(clubs, reg.Cle, h);
                // 4. pépite : un club offre un premier contrat à un jeune agent libre à fort potentiel
                if (intens >= 1) foreach (var t in clubs) if (Cpt("jeune", reg.Cle) < 2 && h.Rnd() < .04) JeuneIA(t, reg.Cle, h);
            }
        }

        RumeurMercato RumeurActive(string pid, string vers) => Merc().Rumeurs.FirstOrDefault(r => r.Etat == "active" && r.Pid == pid && (vers == null || r.Vers == vers));

        /// <summary>Joueur qu'un club de l'ordinateur voudrait (rumeur plausible d'abord) : meilleur que son plus faible de 4, club vendeur moins réputé.</summary>
        Joueur CibleIA(Equipe t)
        {
            var weak = ParNote(t.Roster.Select(Pl), false).FirstOrDefault(); if (weak == null) return null;
            var rum = Merc().Rumeurs.Where(r => r.Etat == "active" && r.Vers == t.Id && !r.Club).Select(r => Pl(r.Pid))
                .FirstOrDefault(q => q != null && q.Team != null && q.Team != S.User && q.Team != t.Id && q.Region == t.Region);
            if (rum != null && Ovr(rum) > Ovr(weak) + 2 && SousPlafond(t, rum)) return rum;
            return ParNote(S.Players.Valeurs().Where(q => q.Team != null && q.Team != S.User && q.Team != t.Id && q.Region == t.Region && Team(q.Team).Rep < t.Rep), true)
                .FirstOrDefault(q => Ovr(q) > Ovr(weak) + 4 && AiPeut(t, q) && Value(q) * 1.15 <= t.Budget * .7 && SousPlafond(t, q));
        }

        void OffreIA(Equipe t, Hasard h, bool derniere)
        {
            var p = CibleIA(t); if (p == null || !SousPlafond(t, p)) return;
            var de = Team(p.Team); double v = Value(p);
            bool cle = ParNote(de.Roster.Select(Pl), true).Take(2).Contains(p);
            double demande = v * (cle ? 1.25 : 1) * (derniere ? 1.15 : 1);
            double offre = Arr(v * (.85 + h.Rnd() * .2), 500);
            if (offre < demande)
            {
                // contre-offre du vendeur à mi-chemin ; l'acheteur suit jusqu'à 120 % de la valeur (130 % le dernier jour)
                double contre = Arr((offre + demande) / 2, 500);
                if (contre > v * (derniere ? 1.3 : 1.2)) { var cl = ClauseDe(p); if (cl != null && cl.Value <= t.Budget * .7 && cl.Value <= v * 2) { TransfertIA(p, t, cl.Value, "clause", h, derniere); } return; }
                offre = contre;
            }
            if (offre > t.Budget * .7) return;
            TransfertIA(p, t, offre, "transfert", h, derniere);
        }

        void StarIA(List<Equipe> clubs, string reg, Hasard h, bool derniere)
        {
            var riches = clubs.OrderByDescending(t => t.Rep).Take(3).ToList();
            var t = riches[(int)Math.Floor(h.Rnd() * riches.Count)];
            var weak = ParNote(t.Roster.Select(Pl), false).FirstOrDefault(); if (weak == null) return;
            var star = ParNote(S.Players.Valeurs().Where(q => q.Team != null && q.Team != S.User && q.Team != t.Id && q.Region == reg), true)
                .FirstOrDefault(q => Ovr(q) > Ovr(weak) + 5 && AiPeut(t, q) && SousPlafond(t, q));
            if (star == null) return;
            var de = Team(star.Team); double v = Value(star);
            bool vendeurFort = clubs.OrderByDescending(x => x.Rep).Take(4).Contains(de);
            var cl = ClauseDe(star);
            double fee; string type;
            if (vendeurFort && cl != null) { fee = cl.Value; type = "clause"; }
            else if (vendeurFort) return;
            else { fee = Arr(v * (1.1 + h.Rnd() * .2), 500); type = "transfert"; }
            if (fee > t.Budget * .8) return;
            bool avant = EstSuperEquipe(t);
            TransfertIA(star, t, fee, type, h, derniere);
            CptPlus("star", reg);
            if (!avant && EstSuperEquipe(t))
            {
                NewsMonde(Langue.TxFr("coeur.p13.super.t", ("c", t.Name)), Langue.TxFr("coeur.p13.super.1", ("j", star.Nom), ("c", t.Name)));
                NouvelleRumeur("super", star, t, null, 95, false, h);
            }
        }

        void EchangeIA(List<Equipe> clubs, string reg, Hasard h)
        {
            for (int essai = 0; essai < 6; essai++)
            {
                var a = clubs[(int)Math.Floor(h.Rnd() * clubs.Count)]; var b = clubs[(int)Math.Floor(h.Rnd() * clubs.Count)];
                if (a == b) continue;
                foreach (var pa in a.Roster.Select(Pl).ToList())
                {
                    // a a deux joueurs à ce poste, b n'en a aucun ; et réciproquement, à note voisine
                    if (a.Roster.Count(x => Pl(x).Role == pa.Role) < 2 || b.Roster.Any(x => Pl(x).Role == pa.Role)) continue;
                    var pb = b.Roster.Select(Pl).FirstOrDefault(q => q.Role != pa.Role && b.Roster.Count(x => Pl(x).Role == q.Role) >= 2 && !a.Roster.Any(x => Pl(x).Role == q.Role) && Math.Abs(Ovr(q) - Ovr(pa)) <= 3);
                    if (pb == null) continue;
                    double sa = Math.Max(pa.Ct?.Sal ?? Ask(pa), Ask(pa)), sb = Math.Max(pb.Ct?.Sal ?? Ask(pb), Ask(pb));
                    a.Roster.Remove(pa.Id); a.Starters.Remove(pa.Id); b.Roster.Remove(pb.Id); b.Starters.Remove(pb.Id);
                    pa.Team = null; pb.Team = null;
                    PreChem(pa, b, h); Sign(pa, b, sa, S.Season + h.Ri(1, 2));
                    PreChem(pb, a, h); Sign(pb, a, sb, S.Season + h.Ri(1, 2));
                    Enregistrer(pa, a.Id, b.Id, "echange", 0, pa.Ct.Sal, pa.Ct.End - S.Season + 1, false, false, null);
                    Enregistrer(pb, b.Id, a.Id, "echange", 0, pb.Ct.Sal, pb.Ct.End - S.Season + 1, false, false, null);
                    CptPlus("echange", reg);
                    return;
                }
            }
        }

        void JeuneIA(Equipe t, string reg, Hasard h)
        {
            var weak = ParNote(t.Roster.Select(Pl), false).FirstOrDefault(); if (weak == null) return;
            var j = ParNote(S.Players.Valeurs().Where(q => q.Team == null && q.Region == reg && q.Age <= 18 && q.Pot >= 15 && !S.Watch.Contains(q.Id)), true)
                .FirstOrDefault(q => Ovr(q) >= Ovr(weak) - 3 && AiPeut(t, q));
            if (j == null) return;
            TransfertIA(j, t, 0, "jeune", h, false);
            CptPlus("jeune", reg);
        }

        /// <summary>Super-équipe : ses 3 meilleurs joueurs sont tous dans le top de la région (contrats en cours) : top 5 pour 8 clubs, 6 pour 12, 8 pour 16.</summary>
        public bool EstSuperEquipe(Equipe t)
        {
            int n = Math.Max(5, (Reg(t.Region)?.Teams ?? 8) / 2);
            var top = ParNote(S.Players.Valeurs().Where(q => q.Team != null && q.Region == t.Region), true).Take(n).Select(q => q.Id).ToHashSet();
            var best = ParNote(t.Roster.Select(Pl), true).Take(3).ToList();
            return best.Count == 3 && best.All(q => top.Contains(q.Id));
        }

        /// <summary>Les super-équipes du moment (toutes les régions, ou une seule).</summary>
        public List<Equipe> SuperEquipes(string region = null) => S.Teams.Valeurs().Where(t => (region == null || t.Region == region) && EstSuperEquipe(t)).ToList();

        /// <summary>Offres pour vos joueurs qui veulent partir ou que leur agent pousse dehors ; clauses libératoires payées par l'ordinateur.</summary>
        void MercatoClub(Hasard h)
        {
            var u = U(); if (u == null) return;
            foreach (var p in u.Roster.Select(Pl).Where(q => q != null).OrderBy(q => q.Id, StringComparer.Ordinal).ToList())
            {
                if (p.Team != S.User) continue;
                double v = Value(p); var ag = Agents.De(p);
                // clause libératoire : un club plus réputé, qui a les moyens et à qui le joueur apporte quelque chose
                var cl = ClauseDe(p);
                if (cl != null)
                {
                    var ach = S.Teams.Valeurs().Where(t => t.Id != S.User && t.Rep > u.Rep && t.Budget >= cl.Value && Ovr(p) >= Top3(t) - 2)
                        .OrderByDescending(t => t.Rep).ThenBy(t => t.Id, StringComparer.Ordinal).FirstOrDefault();
                    double ch = .2 + (VeutPartir(p.Id) ? .25 : 0) + (ag?.Style == "requin" ? .15 : 0);
                    if (ach != null && h.Rnd() < ch) { DepartUser(p, ach, cl.Value, "clause", S.Week == 1 || S.Week == 9); continue; }
                }
                bool pousse = VeutPartir(p.Id) || (Agents.PousseAuDepart(ag, p, u) && h.Rnd() < .35);
                if (!pousse) continue;
                if (S.Inbox.Any(m => m.Act != null && m.Act.Type == "offer" && m.Act.Done != true && m.Act.Pid == p.Id)) continue;
                var rum = Merc().Rumeurs.FirstOrDefault(r => r.Etat == "active" && r.Club && r.Pid == p.Id && r.Vers != S.User);
                var b = rum != null ? Team(rum.Vers) : null;
                if (b == null || b.Budget < v * .8)
                    b = S.Teams.Valeurs().Where(t => t.Id != S.User && t.Rep >= u.Rep - 5 && t.Budget >= v * .8)
                        .OrderBy(t => t.Region == p.Region ? 0 : 1).ThenByDescending(t => t.Rep).ThenBy(t => t.Id, StringComparer.Ordinal).Take(4).OrderBy(_ => h.Rnd()).FirstOrDefault();
                if (b == null) continue;
                double fee = Arr(v * (.8 + h.Rnd() * .2), 1000);
                string k = VeutPartir(p.Id) ? "coeur.p13.offre.1" : "coeur.p13.offre.2";
                NewsAdd(Langue.TxFr("coeur.p13.offre.t", ("c", b.Name), ("j", p.Nom)), Langue.TxFr(k, ("c", b.Name), ("j", p.Nom), ("e", Eur(fee)), ("a", ag?.Nom ?? "")),
                    new ActionMessage { Type = "offer", Pid = p.Id, From = b.Id, Fee = fee });
                if (rum != null) rum.Etat = "confirmee";
            }
        }

        /// <summary>Journée de clôture (semaines 1 et 9) : offres expirées, départs forcés, transferts de dernière minute, rumeurs tranchées.</summary>
        void Cloture(Hasard h)
        {
            var M_ = Merc(); var u = U();
            if (u != null && !S.Fired)
            {
                foreach (var m in S.Inbox.Where(x => x.Act != null && x.Act.Type == "offer" && x.Act.Done != true).ToList())
                {
                    m.Act.Done = true; m.Read = true;
                    var p = Pl(m.Act.Pid); if (p != null && p.Team == S.User) RefuserDepart(p, Team(m.Act.From), false);
                }
                foreach (var p in u.Roster.Select(Pl).Where(q => q != null).OrderBy(q => q.Id, StringComparer.Ordinal).ToList())
                {
                    if (p.Team != S.User || M_.Refus.Ou(p.Id, 0) < REFUS_FORCE || !VeutPartir(p.Id)) continue;
                    double v = Value(p);
                    if (PeutForcer(p))
                    {
                        var b = S.Teams.Valeurs().Where(t => t.Id != S.User && t.Budget >= v * FORCE_PRIX).OrderBy(t => t.Region == p.Region ? 0 : 1).ThenByDescending(t => t.Rep).ThenBy(t => t.Id, StringComparer.Ordinal).FirstOrDefault();
                        if (b != null) { DepartUser(p, b, Arr(v * FORCE_PRIX, 500), "force", true); continue; }
                    }
                    p.Mor = Math.Min(p.Mor, 25); M_.Refus[p.Id] = 0;
                    NewsAdd(Langue.TxFr("coeur.p13.greve.t", ("j", p.Nom)), Langue.TxFr("coeur.p13.greve.1", ("j", p.Nom)));
                }
            }
            int avant = M_.Journal.Count(l => l.Derniere && l.S == S.Season && l.W == S.Week);
            int n = 1 + (S.Week == 1 ? h.Ri(0, 2) : 0);
            var clubs = S.Teams.Valeurs().Where(t => t.Id != S.User).OrderBy(t => t.Id, StringComparer.Ordinal).ToList();
            for (int i = 0; i < n * 4 && M_.Journal.Count(l => l.Derniere && l.S == S.Season && l.W == S.Week) - avant < n; i++)
                OffreIA(clubs[(int)Math.Floor(h.Rnd() * clubs.Count)], h, true);
            foreach (var r in M_.Rumeurs.Where(x => x.Etat == "active"))
            {
                var p = Pl(r.Pid);
                // une prolongation se confirme à la signature (Enregistrer) ; un départ, dès que le joueur a quitté le club
                r.Etat = r.Type == "prolongation" ? "dementie" : r.Type == "depart" ? (p != null && p.Team != r.De ? "confirmee" : "dementie")
                    : p != null && p.Team == r.Vers ? "confirmee" : "dementie";
            }
            int tot = M_.Journal.Count(l => Fen(l) == Fenetre && l.Type != "libre" && l.Type != "prolong");
            int der = M_.Journal.Count(l => Fen(l) == Fenetre && l.Derniere && l.Type != "prolong");
            NewsMonde(Langue.TxFr("coeur.p13.cloture.t"), Langue.TxFr("coeur.p13.cloture.1", ("n", tot), ("k", der)));
        }

        static string Fen(LigneJournal l) => l.W == 20 ? "i" + (l.S + 1) : l.W <= 1 ? "i" + l.S : "h" + l.S;

        /* =========================================== rumeurs =========================================== */

        /// <summary>
        /// Crée une rumeur et la passe aux écouteurs (la presse la publie sur Flux). Une rumeur active identique (joueur, club, type)
        /// est rafraîchie au lieu d'être doublée, sans nouvel écho. Media : imposé (sinon la presse le choisit selon la fiabilité).
        /// </summary>
        RumeurMercato NouvelleRumeur(string type, Joueur p, Equipe vers, Equipe de, int fiab, bool club, Hasard h, string media = null)
        {
            var M_ = Merc();
            var vieille = M_.Rumeurs.FirstOrDefault(x => x.Etat == "active" && x.Pid == p.Id && x.Vers == vers?.Id && x.Type == type);
            if (vieille != null) { vieille.S = S.Season; vieille.W = Math.Min(S.Week, CAL.Length - 1); return vieille; }
            int v = 1 + (int)Math.Floor(h.Rnd() * 3);
            var r = new RumeurMercato { Id = "r" + M_.Nid++, Type = type, Pid = p.Id, Joueur = p.Nom, Vers = vers?.Id, De = de?.Id ?? p.Team, S = S.Season, W = Math.Min(S.Week, CAL.Length - 1), Fiab = fiab, Club = club, Cle = $"p13.rum.{type}.{v}", Media = media };
            if (type == "super") r.Etat = "confirmee";
            M_.Rumeurs.Add(r); if (M_.Rumeurs.Count > EtatMercato.MAX_RUMEURS) M_.Rumeurs.RemoveAt(0);
            foreach (var e in EcouteursMercato) e.Rumeur(r);
            return r;
        }

        /// <summary>Un mouvement a eu lieu (Enregistrer) : les rumeurs actives sur ce joueur sont confirmées ou démenties.</summary>
        void TrancherRumeurs(string pid, string de, string vers, string type)
        {
            foreach (var r in Merc().Rumeurs.Where(x => x.Etat == "active" && x.Pid == pid))
            {
                if (type == "prolong") r.Etat = r.Type == "prolongation" ? "confirmee" : "dementie";
                else r.Etat = r.Type == "depart" ? (de == r.De && vers != r.De ? "confirmee" : "dementie") : r.Vers == vers ? "confirmee" : "dementie";
            }
        }

        /// <summary>3 à 6 rumeurs par semaine de mercato (et la semaine d'avant) : 65 % plausibles (fiabilité 55–90), le reste de l'intox (15–60).</summary>
        void Rumeurs(Hasard h)
        {
            int n = 3 + h.Ri(0, 3);
            var clubs = S.Teams.Valeurs().Where(t => t.Id != S.User).OrderBy(t => t.Id, StringComparer.Ordinal).ToList();
            var u = U();
            for (int i = 0; i < n; i++)
            {
                var t = clubs[(int)Math.Floor(h.Rnd() * clubs.Count)];
                if (h.Rnd() < .65)
                {
                    var p = CibleIA(t);
                    if (p == null || RumeurActive(p.Id, t.Id) != null) continue;
                    var cl = ClauseDe(p);
                    NouvelleRumeur(cl != null && h.Rnd() < .3 ? "clause" : Ovr(p) >= MAJEUR_NOTE ? "star" : "transfert", p, t, Team(p.Team), 55 + h.Ri(0, 35), false, h);
                }
                else
                {
                    var stars = ParNote(S.Players.Valeurs().Where(q => q.Team != null && q.Team != S.User && q.Team != t.Id), true).Take(40).ToList();
                    if (stars.Count == 0) continue;
                    var p = stars[(int)Math.Floor(h.Rnd() * stars.Count)];
                    if (RumeurActive(p.Id, t.Id) != null) continue;
                    NouvelleRumeur(p.Age <= 19 ? "jeune" : "transfert", p, t, Team(p.Team), 15 + h.Ri(0, 45), false, h);
                }
            }
            // vos joueurs : un club s'intéresse à celui qui veut partir, ou à votre meilleur joueur
            if (u == null || S.Fired || u.Roster.Count == 0) return;
            var cible = u.Roster.Select(Pl).Where(q => q != null).OrderByDescending(q => VeutPartir(q.Id) ? 1 : 0).ThenByDescending(Value).First();
            if (!VeutPartir(cible.Id) && h.Rnd() >= .35) return;
            if (Merc().Rumeurs.Any(r => r.Etat == "active" && r.Club && r.Pid == cible.Id && r.Vers != S.User)) return;
            var b = S.Teams.Valeurs().Where(t => t.Id != S.User && t.Rep >= u.Rep - 5 && t.Budget >= Value(cible) * .8).OrderByDescending(t => t.Rep).ThenBy(t => t.Id, StringComparer.Ordinal).Take(5).ToList();
            if (b.Count == 0) return;
            var club = b[(int)Math.Floor(h.Rnd() * b.Count)];
            // celui qui veut partir (P11) : la presse sort l'histoire du départ, une seule fois par saison ; ensuite, ce sont des clubs intéressés
            bool depart = VeutPartir(cible.Id) && !Merc().Rumeurs.Any(r => r.Type == "depart" && r.Pid == cible.Id && r.S == S.Season);
            NouvelleRumeur(depart ? "depart" : "interet", cible, club, u, VeutPartir(cible.Id) ? 80 : 50, true, h);
            NewsAdd(Langue.TxFr("coeur.p13.rumeur.t", ("c", club.Name), ("j", cible.Nom)), Langue.TxFr("coeur.p13.rumeur.1", ("c", club.Name), ("j", cible.Nom)));
        }

        /* =========================================== lecture pour les écrans =========================================== */

        /// <summary>Rumeurs, les plus récentes d'abord (actives seulement par défaut ; région pour filtrer, null = toutes).</summary>
        public List<RumeurMercato> RumeursMercato(bool activesSeulement = true, string region = null)
        {
            var l = S.Merc?.Rumeurs ?? new List<RumeurMercato>();
            return l.Where(r => (!activesSeulement || r.Etat == "active") && (region == null || Pl(r.Pid)?.Region == region || Team(r.Vers)?.Region == region)).Reverse().ToList();
        }

        /// <summary>Journal des transferts, les plus récents d'abord (saison null = tout ce qui est gardé ; majeurs : seulement les gros).</summary>
        public List<LigneJournal> JournalMercato(int? saison = null, bool majeursSeulement = false) =>
            (S.Merc?.Journal ?? new List<LigneJournal>()).Where(l => (saison == null || l.S == saison) && (!majeursSeulement || l.Majeur)).Reverse().ToList();

        public List<AnnonceOfficielle> AnnoncesMercato() => (S.Merc?.Annonces ?? new List<AnnonceOfficielle>()).AsEnumerable().Reverse().ToList();

        public AnnonceOfficielle AnnonceMercato(string id) => S.Merc?.Annonces.FirstOrDefault(a => a.Id == id);

        /// <summary>Bilan d'une fenêtre pour un écran récap : (transferts, dont dernière journée, indemnités totales, plus gros transfert).</summary>
        public (int n, int derniers, double total, LigneJournal record) BilanMercato(int saison)
        {
            var l = JournalMercato(saison).Where(x => x.Type != "libre" && x.Type != "prolong").ToList();
            return (l.Count, l.Count(x => x.Derniere), l.Sum(x => x.Fee), l.OrderByDescending(x => x.Fee).FirstOrDefault());
        }
    }
}
