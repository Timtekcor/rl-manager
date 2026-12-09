using System;
using System.Collections.Generic;
using System.Linq;
using Kickdrive.Coeur.Commun;
using Kickdrive.Coeur.Moteur;
using static Kickdrive.Coeur.Commun.Outils;

namespace Kickdrive.Coeur.Carriere
{
    /* =====================================================================================================================
       P18 · Formation et détection (#424), partie « détection ». Règles chiffrées : docs/GDD.md § 21.
       - Classement amateur inventé (ladder en ligne) : des prospects de 14 à 18 ans avec un pseudo inventé, une cote et un rang
         (Cuivre, Acier, Titane, Néon, Plasma, Zénith). Ils ne sont pas dans S.Players : un prospect n'est qu'une graine, un niveau
         et un potentiel ; JoueurDe(x) fabrique le joueur à la demande (toujours le même pour la même graine et le même niveau).
       - Tournois en ligne amateurs (semaines 4, 8, 12, 16, un par région) ; les recruteurs du club (StaffClub.Scouts, région fixée)
         observent les prospects de leur région et envoient un rapport toutes les 2 semaines ; un prospect suivi est mieux connu.
       - Potentiel caché : jamais la valeur exacte au départ, une fourchette d'étoiles (« 3 à 5 étoiles ») qui se resserre avec la
         connaissance et la qualité du recruteur ; un mauvais recruteur peut aussi se tromper (fourchette décalée).
       - Pépites rares : 1 à 3 par saison dans le monde (potentiel 18,6 ou plus) ; les clubs de l'ordinateur les repèrent aussi.
       ===================================================================================================================== */

    /// <summary>Un prospect du classement amateur (ou de l'académie d'un club de l'ordinateur si Club est fixé).</summary>
    public sealed class Prospect
    {
        public string Id, Nom, Reg, Nat, Role, Club, Tendance = "";
        public int Age, Peak, Cote, Graine, Ne, Titres;
        /// <summary>Potentiel caché et niveau moyen actuel des attributs (1 à 20) ; connaissance du club (0 à 100).</summary>
        public double Pot, Niv, Know;
        public bool Pepite;
    }

    /// <summary>Une pépite née dans le monde (pour « que sont-ils devenus ? ») ; Pid = id dans S.Players quand il y arrive.</summary>
    public sealed class PepiteHisto { public string Id, Pid, Nom, Reg, Club; public int S; }

    /// <summary>Un tournoi en ligne amateur : modèle de nom (p18.tournoi.&lt;Cle&gt;), numéro, région, trio vainqueur et finaliste.</summary>
    public sealed class TournoiAmateur
    {
        public string Id, Cle, Reg;
        public int S, W, N;
        public List<string> Ids = new List<string>(), Noms = new List<string>(), Finalistes = new List<string>();
    }

    /// <summary>Rapport d'un recruteur sur un prospect (ce que le recruteur CROIT, à la date du rapport).</summary>
    public sealed class RapportRecruteur
    {
        public string Id, Scout, ScoutNom, Pid, Nom, Reg, Role, Avis, Arch;
        public int S, W, Age, Cote, OvrMin, OvrMax;
        public double EtoilesMin, EtoilesMax;
        /// <summary>Clés d'attributs (Attr.Cles) vus comme points forts et faibles.</summary>
        public List<string> Forts = new List<string>(), Faibles = new List<string>();
        public bool Lu;
    }

    /// <summary>Ce que le club croit du potentiel d'un joueur : fourchette d'étoiles (0,5 à 5, par demi-étoile) et de note actuelle.</summary>
    public sealed class EstimationPotentiel
    {
        public double EtoilesMin, EtoilesMax;
        public int OvrMin, OvrMax, Juge;
        public double Know;
        /// <summary>Vrai quand la fourchette est réduite à une seule valeur (bien connu par un très bon recruteur).</summary>
        public bool Exacte => EtoilesMin == EtoilesMax;
    }

    public sealed class EtatDetection
    {
        public int Nid = 1, TournoiN;
        public List<Prospect> Ladder = new List<Prospect>(), AcadIA = new List<Prospect>();
        public List<TournoiAmateur> Tournois = new List<TournoiAmateur>();
        public List<RapportRecruteur> Rapports = new List<RapportRecruteur>();
        public List<string> Suivis = new List<string>();
        /// <summary>Pépites nées par saison (clé = saison).</summary>
        public Ordre<int> NbPepites = new Ordre<int>();
        public List<PepiteHisto> Pepites = new List<PepiteHisto>();

        static JsonNoeud N(double v) => JsonNoeud.De(v);
        static JsonNoeud T(string v) => JsonNoeud.De(v);

        static JsonObjet ProspectJson(Prospect x)
        {
            var o = new JsonObjet();
            o["id"] = T(x.Id); o["n"] = T(x.Nom); o["r"] = T(x.Reg); o["na"] = T(x.Nat); o["ro"] = T(x.Role); o["c"] = T(x.Club); o["te"] = T(x.Tendance);
            o["a"] = N(x.Age); o["pk"] = N(x.Peak); o["co"] = N(x.Cote); o["g"] = N(x.Graine); o["ne"] = N(x.Ne); o["ti"] = N(x.Titres);
            o["po"] = N(x.Pot); o["ni"] = N(x.Niv); o["k"] = N(x.Know); o["pe"] = JsonNoeud.De(x.Pepite);
            return o;
        }

        static Prospect LireProspect(JsonObjet o) => new Prospect
        {
            Id = EtatFormation.Txt(o, "id"), Nom = EtatFormation.Txt(o, "n"), Reg = EtatFormation.Txt(o, "r"), Nat = EtatFormation.Txt(o, "na"), Role = EtatFormation.Txt(o, "ro") ?? "PO",
            Club = EtatFormation.Txt(o, "c"), Tendance = EtatFormation.Txt(o, "te") ?? "", Age = EtatFormation.Ent(o, "a"), Peak = EtatFormation.Ent(o, "pk", 23), Cote = EtatFormation.Ent(o, "co"),
            Graine = EtatFormation.Ent(o, "g", 1), Ne = EtatFormation.Ent(o, "ne"), Titres = EtatFormation.Ent(o, "ti"), Pot = EtatFormation.Nb(o, "po"), Niv = EtatFormation.Nb(o, "ni"),
            Know = EtatFormation.Nb(o, "k"), Pepite = EtatFormation.Vrai(o, "pe"),
        };

        public static JsonObjet EnJson(EtatDetection d)
        {
            var o = new JsonObjet();
            o["nid"] = N(d.Nid); o["tn"] = N(d.TournoiN);
            var l = new JsonTableau(); foreach (var x in d.Ladder) l.Add(ProspectJson(x)); o["ladder"] = l;
            var a = new JsonTableau(); foreach (var x in d.AcadIA) a.Add(ProspectJson(x)); o["ia"] = a;
            var t = new JsonTableau();
            foreach (var x in d.Tournois)
            {
                var y = new JsonObjet(); y["id"] = T(x.Id); y["k"] = T(x.Cle); y["r"] = T(x.Reg); y["s"] = N(x.S); y["w"] = N(x.W); y["n"] = N(x.N);
                y["ids"] = EtatFormation.Textes(x.Ids); y["noms"] = EtatFormation.Textes(x.Noms); y["fin"] = EtatFormation.Textes(x.Finalistes); t.Add(y);
            }
            o["tournois"] = t;
            var r = new JsonTableau();
            foreach (var x in d.Rapports)
            {
                var y = new JsonObjet();
                y["id"] = T(x.Id); y["sc"] = T(x.Scout); y["scn"] = T(x.ScoutNom); y["pid"] = T(x.Pid); y["n"] = T(x.Nom); y["r"] = T(x.Reg); y["ro"] = T(x.Role); y["av"] = T(x.Avis); y["ar"] = T(x.Arch);
                y["s"] = N(x.S); y["w"] = N(x.W); y["a"] = N(x.Age); y["co"] = N(x.Cote); y["o0"] = N(x.OvrMin); y["o1"] = N(x.OvrMax); y["e0"] = N(x.EtoilesMin); y["e1"] = N(x.EtoilesMax);
                y["f"] = EtatFormation.Textes(x.Forts); y["fa"] = EtatFormation.Textes(x.Faibles); y["lu"] = JsonNoeud.De(x.Lu); r.Add(y);
            }
            o["rapports"] = r;
            o["suivis"] = EtatFormation.Textes(d.Suivis);
            var np = new JsonObjet(); foreach (var k in d.NbPepites.Cles) np[k] = N(d.NbPepites[k]); o["np"] = np;
            var p = new JsonTableau();
            foreach (var x in d.Pepites) { var y = new JsonObjet(); y["id"] = T(x.Id); y["pid"] = T(x.Pid); y["n"] = T(x.Nom); y["r"] = T(x.Reg); y["c"] = T(x.Club); y["s"] = N(x.S); p.Add(y); }
            o["pepites"] = p;
            return o;
        }

        public static EtatDetection DepuisJson(JsonObjet o)
        {
            var d = new EtatDetection { Nid = EtatFormation.Ent(o, "nid", 1), TournoiN = EtatFormation.Ent(o, "tn") };
            foreach (var x in EtatFormation.Tab(o, "ladder")) d.Ladder.Add(LireProspect(x));
            foreach (var x in EtatFormation.Tab(o, "ia")) d.AcadIA.Add(LireProspect(x));
            foreach (var y in EtatFormation.Tab(o, "tournois"))
                d.Tournois.Add(new TournoiAmateur
                {
                    Id = EtatFormation.Txt(y, "id"), Cle = EtatFormation.Txt(y, "k"), Reg = EtatFormation.Txt(y, "r"), S = EtatFormation.Ent(y, "s"), W = EtatFormation.Ent(y, "w"), N = EtatFormation.Ent(y, "n"),
                    Ids = EtatFormation.Liste(y, "ids"), Noms = EtatFormation.Liste(y, "noms"), Finalistes = EtatFormation.Liste(y, "fin"),
                });
            foreach (var y in EtatFormation.Tab(o, "rapports"))
                d.Rapports.Add(new RapportRecruteur
                {
                    Id = EtatFormation.Txt(y, "id"), Scout = EtatFormation.Txt(y, "sc"), ScoutNom = EtatFormation.Txt(y, "scn"), Pid = EtatFormation.Txt(y, "pid"), Nom = EtatFormation.Txt(y, "n"),
                    Reg = EtatFormation.Txt(y, "r"), Role = EtatFormation.Txt(y, "ro"), Avis = EtatFormation.Txt(y, "av"), Arch = EtatFormation.Txt(y, "ar"), S = EtatFormation.Ent(y, "s"), W = EtatFormation.Ent(y, "w"),
                    Age = EtatFormation.Ent(y, "a"), Cote = EtatFormation.Ent(y, "co"), OvrMin = EtatFormation.Ent(y, "o0"), OvrMax = EtatFormation.Ent(y, "o1"),
                    EtoilesMin = EtatFormation.Nb(y, "e0"), EtoilesMax = EtatFormation.Nb(y, "e1"), Forts = EtatFormation.Liste(y, "f"), Faibles = EtatFormation.Liste(y, "fa"), Lu = EtatFormation.Vrai(y, "lu"),
                });
            d.Suivis = EtatFormation.Liste(o, "suivis");
            if (EtatFormation.Obj(o, "np") is JsonObjet np) foreach (var k in np.Cles) d.NbPepites[k] = EtatFormation.Ent(np, k);
            foreach (var y in EtatFormation.Tab(o, "pepites"))
                d.Pepites.Add(new PepiteHisto { Id = EtatFormation.Txt(y, "id"), Pid = EtatFormation.Txt(y, "pid"), Nom = EtatFormation.Txt(y, "n"), Reg = EtatFormation.Txt(y, "r"), Club = EtatFormation.Txt(y, "c"), S = EtatFormation.Ent(y, "s") });
            return d;
        }
    }

    public sealed partial class Carriere
    {
        /// <summary>Potentiel d'une pépite (18,6 à 19,6, soit 5 étoiles ou presque) ; aucun autre jeune ne naît au-dessus de 18,3.</summary>
        public const double PEPITE_POT = 18.6;
        /// <summary>Rangs du classement amateur (texte p18.rang.&lt;clé&gt;) et cote minimale de chacun.</summary>
        public static readonly (string cle, int cote)[] RANGS = { ("cuivre", 0), ("acier", 1500), ("titane", 1680), ("neon", 1840), ("plasma", 2000), ("zenith", 2160) };
        public static readonly string[] TOURNOIS_AMATEURS = { "nocturne", "pepites", "open", "turbo" };
        public const int SEMAINES_TOURNOI = 4, RAPPORTS_MAX = 30, TOURNOIS_MAX = 28;

        /* ---------- lecture pour les écrans ---------- */

        /// <summary>Le classement amateur (une région, ou le monde), de la meilleure cote à la moins bonne.</summary>
        public List<Prospect> ClassementAmateurEnLigne(string region = null) =>
            Academie().Det.Ladder.Where(x => region == null || x.Reg == region).OrderByDescending(x => x.Cote).ThenBy(x => x.Id, StringComparer.Ordinal).ToList();

        public Prospect ProspectDe(string id) => S.Acad?.Det.Ladder.FirstOrDefault(x => x.Id == id) ?? S.Acad?.Det.AcadIA.FirstOrDefault(x => x.Id == id);
        public static string RangDe(int cote) { string r = RANGS[0].cle; foreach (var x in RANGS) if (cote >= x.cote) r = x.cle; return r; }
        public List<TournoiAmateur> TournoisAmateurs(string region = null) => Academie().Det.Tournois.Where(t => region == null || t.Reg == region).ToList();
        public List<RapportRecruteur> Rapports() => Academie().Det.Rapports.ToList();
        public List<string> ProspectsSuivis() => Academie().Det.Suivis.ToList();
        /// <summary>Pépites nées depuis le début (les plus récentes en tête), avec leur club si elles sont arrivées dans le monde.</summary>
        public List<PepiteHisto> PepitesHistorique() => Academie().Det.Pepites.AsEnumerable().Reverse().ToList();

        readonly Dictionary<string, (double niv, int age, Joueur j)> cacheProspects = new Dictionary<string, (double, int, Joueur)>();

        /// <summary>Le joueur d'un prospect (attributs, caractère, note), fabriqué à la demande, hors du monde.</summary>
        public Joueur JoueurDe(Prospect x)
        {
            if (cacheProspects.TryGetValue(x.Id, out var c) && c.niv == x.Niv && c.age == x.Age) return c.j;
            var j = Fabriquer(new Hasard(x.Graine), x.Id, x.Nom, x.Reg, x.Nat, x.Role, x.Age, x.Peak, x.Pot, x.Niv);
            cacheProspects[x.Id] = (x.Niv, x.Age, j);
            return j;
        }

        /// <summary>Le joueur (prospect, jeune de l'académie ou joueur du monde) derrière un id.</summary>
        public Joueur JoueurOuProspect(string id)
        {
            var x = ProspectDe(id); if (x != null) return JoueurDe(x);
            return JeuneDe(id)?.J ?? Pl(id);
        }

        /// <summary>Meilleur jugement des recruteurs du club postés dans cette région (sinon le meilleur recruteur, moins 4).</summary>
        public int JugeRegion(string reg)
        {
            var u = U(); if (u?.Staff == null) return 5;
            var sc = u.Staff.Scouts.Select(id => S.Staff.Ou(id)).Where(s => s != null).ToList();
            var ici = sc.Where(s => s.Reg == reg).ToList();
            if (ici.Count > 0) return ici.Max(s => s.Judge);
            return sc.Count > 0 ? Math.Max(3, sc.Max(s => s.Judge) - 4) : 3;
        }

        /// <summary>Étoiles réelles d'un potentiel (0,5 à 5) : même échelle que la recherche de joueurs (5 étoiles ≈ potentiel 19).</summary>
        internal static double EtoilesVraies(double pot) => Clamp((pot * 5 - 40) / 11, .5, 5);

        static double DemiBas(double v) => Clamp(Math.Floor(v * 2) / 2, .5, 5);
        static double DemiHaut(double v) => Clamp(Math.Ceiling(v * 2) / 2, .5, 5);

        /// <summary>
        /// Fourchette d'étoiles qu'un club voit pour un joueur : largeur (1 − connaissance) × (3,2 − 0,11 × jugement), au moins une demi-étoile
        /// sauf si la connaissance atteint 90 avec un jugement de 15 ou plus ; un recruteur moyen se trompe aussi d'un biais fixe (par joueur).
        /// </summary>
        public static EstimationPotentiel Estimer(Joueur p, double know, int juge, string sel)
        {
            double k = Clamp(know, 0, 100) / 100, vraies = EtoilesVraies(p.Pot);
            double w = (1 - k) * (3.2 - .11 * juge);
            uint e = Personnalites.Empreinte(p.Id + "|pot|" + sel);
            double biais = ((e % 2001) / 1000.0 - 1) * (1 - juge / 20.0) * 1.5 * (1 - know / 130);
            double c = vraies + biais;
            double lo = c - w / 2, hi = c + w / 2;
            if (lo < .5) { hi += .5 - lo; lo = .5; }
            if (hi > 5) { lo = Math.Max(.5, lo - (hi - 5)); hi = 5; }
            double mn = DemiBas(lo), mx = DemiHaut(hi);
            bool exacte = know >= 90 && juge >= 15;
            if (exacte) { mn = mx = Math.Round(vraies * 2, MidpointRounding.AwayFromZero) / 2; }
            else if (mx - mn < .5) { if (mx < 5) mx += .5; else mn -= .5; }
            int o = Ovr(p); double un = (1 - k) * 9;
            return new EstimationPotentiel
            {
                EtoilesMin = mn, EtoilesMax = mx, Juge = juge, Know = know,
                OvrMin = (int)Clamp(RoundJs(o + p.Nz[0] * un * .5 - un / 2), 1, 99), OvrMax = (int)Clamp(RoundJs(o + p.Nz[0] * un * .5 + un / 2), 1, 99),
            };
        }

        /// <summary>Le potentiel estimé par le club pour un prospect, un jeune de l'académie (par le formateur) ou un joueur du monde.</summary>
        public EstimationPotentiel PotentielEstime(string id)
        {
            var x = ProspectDe(id); if (x != null) return Estimer(JoueurDe(x), x.Know, JugeRegion(x.Reg), "det");
            var j = JeuneDe(id); if (j != null) return Estimer(j.J, j.Know, FormateurNiveau(), "acad");
            var p = Pl(id); if (p == null) return null;
            return Estimer(p, Know(id), p.Team == S.User ? Math.Max(ScoutJudge(), FormateurNiveau()) : JugeRegion(p.Region), "monde");
        }

        /* ---------- actions ---------- */

        public ResultatFormation SuivreProspect(string id, bool suivre = true)
        {
            var d = Academie().Det; if (ProspectDe(id) == null) return ResultatFormation.Non("p18.r.inconnu");
            d.Suivis.Remove(id); if (suivre) d.Suivis.Add(id);
            return ResultatFormation.Oui();
        }

        public void RapportLu(string id) { var r = Academie().Det.Rapports.FirstOrDefault(x => x.Id == id); if (r != null) r.Lu = true; }

        /// <summary>Indemnité de formation pour faire venir un prospect à l'académie (30 % de sa valeur, au moins 1 000 €).</summary>
        public double PrixProspect(Prospect x) => Math.Max(1000, RoundJs(Value(JoueurDe(x)) * .3 / 500) * 500);

        /// <summary>Fait venir un prospect du classement amateur à l'académie (connaissance 25 au moins, place libre, budget).</summary>
        public ResultatFormation RecruterProspect(string id)
        {
            var e = Academie(); var d = e.Det; var x = d.Ladder.FirstOrDefault(y => y.Id == id); var u = U();
            if (x == null) return ResultatFormation.Non("p18.r.inconnu");
            if (x.Know < 25) return ResultatFormation.Non("p18.r.connu", ("n", 25));
            if (e.Jeunes.Count >= ACAD_MAX) return ResultatFormation.Non("p18.r.plein", ("n", ACAD_MAX));
            if (x.Pepite && u.Rep < 35 && InstNiv("aca") < 2) return ResultatFormation.Non("p18.r.refus", ("j", x.Nom));
            double prix = PrixProspect(x);
            if (!Payer(prix, $"Transfert de {x.Nom}")) return ResultatFormation.Non("p18.r.budget", ("f", Eur(prix)));
            var j = JoueurDe(x); cacheProspects.Remove(x.Id);
            j.Id = "p" + S.Nid++;
            d.Ladder.Remove(x); d.Suivis.Remove(x.Id);
            var pe = d.Pepites.FirstOrDefault(y => y.Id == x.Id); if (pe != null) { pe.Pid = j.Id; pe.Club = S.User; }
            e.Jeunes.Add(new JeuneAcademie { J = j, Arrivee = S.Season, Origine = "detection", Know = Math.Max(x.Know, 40), OvrArrivee = Ovr(j) });
            if (x.Pepite)
            {
                var h = AleaF("signe", SemAbs, x.Id);
                Post("pepite.signe", h, DeMedia(MediaAuHasard(h)), "pos", 1.2, V(("j", x.Nom), ("c", u.Name), ("g", NombreJs(x.Age))), S.User);
            }
            return ResultatFormation.Oui(j);
        }

        /* ---------- création, semaine, intersaison ---------- */

        static int NbParRegion(Region r) => 4 + r.Teams / 4;

        Prospect NouveauProspect(Hasard h, Region r, int age, bool pepite)
        {
            double q = Clamp(.15 + h.Rnd() * .6, .05, .95) * Math.Sqrt(r.Str);
            double pot = PotentielTire(h, q, pepite); int peak = h.Ri(21, 25);
            var x = new Prospect
            {
                Id = "y" + Academie().Det.Nid++, Nom = NickF(h), Reg = r.Cle, Nat = h.Pick(r.Nat), Role = h.Pick(ROLES_TIRAGE), Age = age, Peak = peak, Pot = pot,
                Niv = NiveauAge(pot, age, peak) * (.92 + h.Rnd() * .1), Graine = h.Ri(1, 2000000000), Ne = S.Season, Pepite = pepite,
            };
            x.Cote = (int)RoundJs(Clamp(1000 + x.Niv * 80 + h.Gauss() * 60, 900, 2600));
            return x;
        }

        void DetectionCreer()
        {
            var h = AleaF("det"); var d = S.Acad.Det;
            foreach (var r in REG) for (int i = 0; i < NbParRegion(r); i++) d.Ladder.Add(NouveauProspect(h, r, h.Ri(ACAD_AGE_MIN, ACAD_AGE_MAX), false));
            var pep = TirerPepites(h, false);
            foreach (var reg in pep.regions) { var x = NouveauProspect(h, Reg(reg), h.Ri(14, 16), true); d.Ladder.Add(x); PepiteNee(x.Id, x.Nom, reg, null); }
        }

        /// <summary>Pépites de la saison : 1 à 3 dans le monde (1 sûre, une 2e une fois sur 2, une 3e une fois sur 5), régions au prorata des clubs ;
        /// parfois la première naît dans votre promotion annuelle (6 % + 4 % par niveau d'académie).</summary>
        (List<string> regions, bool acad) TirerPepites(Hasard h, bool academiePossible = true)
        {
            int n = 1 + (h.Rnd() < .5 ? 1 : 0) + (h.Rnd() < .2 ? 1 : 0);
            bool acad = academiePossible && S.User != null && h.Rnd() < .06 + InstNiv("aca") * .04;
            var l = new List<string>(); int tot = REG.Sum(r => r.Teams);
            for (int i = acad ? 1 : 0; i < n; i++)
            {
                double t = h.Rnd() * tot; string reg = REG[0].Cle;
                foreach (var r in REG) { t -= r.Teams; if (t < 0) { reg = r.Cle; break; } }
                l.Add(reg);
            }
            return (l, acad);
        }

        void PepiteNee(string id, string nom, string reg, string club)
        {
            var d = Academie().Det; string k = S.Season.ToString(System.Globalization.CultureInfo.InvariantCulture);
            d.NbPepites[k] = d.NbPepites.Ou(k, 0) + 1;
            d.Pepites.Add(new PepiteHisto { Id = id, Nom = nom, Reg = reg, S = S.Season, Club = club });
            if (d.Pepites.Count > 40) d.Pepites.RemoveAt(0);
        }

        static void Progresser(Prospect x, Hasard h, double f)
        {
            double gapF = Clamp((x.Pot - x.Niv) / 3, -.25, 1.3);
            x.Niv = Clamp(x.Niv + .04 * f * AgeF(x.Age) * gapF * (.6 + h.Rnd() * .8), 1, 20);
        }

        void DetectionSemaine()
        {
            var d = Academie().Det; var h = AleaF("det", SemAbs);
            foreach (var x in d.Ladder)
            {
                Progresser(x, h, .85);
                double cible = 1000 + x.Niv * 80;
                x.Cote = (int)RoundJs(Clamp(x.Cote + (cible - x.Cote) * .15 + h.Gauss() * 25, 900, 2700));
            }
            foreach (var x in d.AcadIA) { var t = Team(x.Club); Progresser(x, h, t != null ? .8 + t.StaffQ / 20 * .5 : .85); }
            if (S.Week > 0 && S.Week % SEMAINES_TOURNOI == 0 && S.Week <= 16) TournoisSemaine(h);
            Recruteurs(h);
            InteretIA(h);
        }

        void TournoisSemaine(Hasard h)
        {
            var d = Academie().Det;
            foreach (var r in REG)
            {
                var l = d.Ladder.Where(x => x.Reg == r.Cle).Select(x => (x, f: x.Cote + h.Gauss() * 120)).OrderByDescending(y => y.f).ThenBy(y => y.x.Id, StringComparer.Ordinal).Select(y => y.x).ToList();
                if (l.Count < 6) continue;
                d.TournoiN++;
                var t = new TournoiAmateur { Id = "ta" + d.TournoiN, Cle = h.Pick(TOURNOIS_AMATEURS), Reg = r.Cle, S = S.Season, W = S.Week, N = d.TournoiN };
                foreach (var x in l.Take(3)) { t.Ids.Add(x.Id); t.Noms.Add(x.Nom); x.Titres++; x.Cote += 40; x.Know = Clamp(x.Know + 6, 0, 100); }
                foreach (var x in l.Skip(3).Take(3)) { t.Finalistes.Add(x.Nom); x.Cote += 15; }
                d.Tournois.Insert(0, t);
            }
            if (d.Tournois.Count > TOURNOIS_MAX) d.Tournois.RemoveRange(TOURNOIS_MAX, d.Tournois.Count - TOURNOIS_MAX);
        }

        /// <summary>Recruteurs : chaque semaine ils observent 3 prospects de leur région ; toutes les 2 semaines, un rapport sur le plus prometteur.</summary>
        void Recruteurs(Hasard h)
        {
            var d = Academie().Det; var u = U(); if (u?.Staff == null) return;
            int ana = InstNiv("ana");
            foreach (var id in d.Suivis.ToList())
            {
                var x = ProspectDe(id); if (x == null) { d.Suivis.Remove(id); continue; }
                x.Know = Clamp(x.Know + 8 + JugeRegion(x.Reg) * .9 + ana * 3, 0, 100);
            }
            bool msg = false;
            foreach (var sid in u.Staff.Scouts)
            {
                var s = S.Staff.Ou(sid); if (s?.Reg == null) continue;
                var pool = d.Ladder.Where(x => x.Reg == s.Reg).OrderBy(x => x.Id, StringComparer.Ordinal).ToList();
                for (int i = 0; i < 3 && pool.Count > 0; i++) { int k = (int)Math.Floor(h.Rnd() * pool.Count); pool[k].Know = Clamp(pool[k].Know + 6 + s.Judge * .5, 0, 100); pool.RemoveAt(k); }
                if (SemAbs % 2 != 0) continue;
                // le plus prometteur selon CE recruteur, pas déjà rapporté depuis 6 semaines
                var cible = d.Ladder.Where(x => x.Reg == s.Reg && !d.Rapports.Any(r => r.Pid == x.Id && (S.Season - r.S) * CAL.Length + S.Week - r.W < 6))
                    .Select(x => (x, e: Estimer(JoueurDe(x), x.Know + 15, s.Judge, "det")))
                    .OrderByDescending(y => y.e.EtoilesMin + y.e.EtoilesMax).ThenByDescending(y => y.x.Cote).ThenBy(y => y.x.Id, StringComparer.Ordinal).FirstOrDefault();
                if (cible.x == null) continue;
                // message au premier rapport où le recruteur y croit vraiment (3,5 étoiles au moins) : pas seulement au tout premier
                // rapport sur ce prospect, qu'on connaît encore mal (la fourchette y est trop large pour atteindre 3,5 : le message ne partait jamais)
                bool dejaSigne = d.Rapports.Any(r => r.Pid == cible.x.Id && Pepite(r));
                var r0 = Rapport(cible.x, s);
                if (!msg && !dejaSigne && Pepite(r0))
                {
                    msg = true;
                    NewsAdd(Langue.TxFr("coeur.p18.pepite.t", ("s", s.Name), ("j", r0.Nom)),
                        Langue.TxFr("coeur.p18.pepite", ("s", s.Name), ("j", r0.Nom), ("g", r0.Age), ("a", Math.Max(1, (int)Math.Floor(r0.EtoilesMin))), ("b", (int)Math.Ceiling(r0.EtoilesMax))),
                        new ActionMessage { Type = "detect", Pid = r0.Pid, From = r0.Id });
                }
            }
        }

        /// <summary>Rapport qui mérite un message : avis « à faire venir », 3,5 étoiles sûres et 4,5 possibles.</summary>
        static bool Pepite(RapportRecruteur r) => r.Avis == "signer" && r.EtoilesMin >= 3.5 && r.EtoilesMax >= 4.5;

        RapportRecruteur Rapport(Prospect x, Staff s)
        {
            var d = Academie().Det;
            x.Know = Clamp(x.Know + 12 + s.Judge * .6, 0, 100);
            var j = JoueurDe(x); var e = Estimer(j, x.Know, s.Judge, "det");
            double c = (e.EtoilesMin + e.EtoilesMax) / 2;
            double un = (1 - x.Know / 100) * 4;
            var vus = Enumerable.Range(0, Attr.Nombre).Select(k => (k, v: j.A[k] + j.Nz[k] * un)).OrderByDescending(y => y.v).ThenBy(y => y.k).Select(y => Attr.Cles[y.k]).ToList();
            var r = new RapportRecruteur
            {
                Id = "r" + d.Nid++, Scout = s.Id, ScoutNom = s.Name, Pid = x.Id, Nom = x.Nom, Reg = x.Reg, Role = x.Role, S = S.Season, W = S.Week, Age = x.Age, Cote = x.Cote,
                EtoilesMin = e.EtoilesMin, EtoilesMax = e.EtoilesMax, OvrMin = e.OvrMin, OvrMax = e.OvrMax,
                Avis = c >= 3.75 ? "signer" : c >= 2.75 ? "suivre" : "passer", Arch = Personnalites.De(j).Archetype,
                Forts = vus.Take(2).ToList(), Faibles = vus.Skip(vus.Count - 2).ToList(),
            };
            d.Rapports.Insert(0, r);
            if (d.Rapports.Count > RAPPORTS_MAX) d.Rapports.RemoveRange(RAPPORTS_MAX, d.Rapports.Count - RAPPORTS_MAX);
            return r;
        }

        /// <summary>Les clubs de l'ordinateur repèrent aussi les meilleurs prospects (une pépite de 15 ans ou plus : 3 % par semaine).</summary>
        void InteretIA(Hasard h)
        {
            var d = Academie().Det;
            foreach (var x in d.Ladder.ToList())
            {
                double ch = x.Pepite && x.Age >= 15 ? .03 : x.Pot >= 16.5 && x.Age >= 16 ? .01 : 0;
                if (ch == 0 || h.Rnd() >= ch) continue;
                var clubs = S.Teams.Valeurs().Where(t => t.Id != S.User && t.Region == x.Reg).OrderByDescending(t => t.Rep).ThenBy(t => t.Id, StringComparer.Ordinal).Take(5).ToList();
                var t0 = h.Pick(clubs); if (t0 == null) continue;
                bool connu = x.Know >= 30 || d.Suivis.Contains(x.Id);
                d.Ladder.Remove(x); d.Suivis.Remove(x.Id); x.Club = t0.Id; d.AcadIA.Add(x);
                var pe = d.Pepites.FirstOrDefault(y => y.Id == x.Id); if (pe != null) pe.Club = t0.Id;
                if (x.Pepite) Post("pepite.signe", h, DeMedia(MediaAuHasard(h)), "neu", 1, V(("j", x.Nom), ("c", t0.Name), ("g", NombreJs(x.Age))), t0.Id);
                if (connu) NewsAdd(Langue.TxFr("coeur.p18.pepiteia.t", ("c", t0.Name), ("j", x.Nom)), Langue.TxFr("coeur.p18.pepiteia", ("c", t0.Name), ("j", x.Nom), ("g", x.Age)));
            }
        }

        /// <summary>Intersaison : un an de plus, éclosions, départs du classement (19 ans), jeunes formés par l'ordinateur qui passent pros, nouveaux prospects.</summary>
        void DetectionFinSaison(List<string> pepites)
        {
            var d = Academie().Det; var h = AleaF("detfin", S.Season);
            foreach (var x in d.Ladder.ToList())
            {
                x.Age++; double pot = x.Pot; x.Tendance = EvoluerPot(ref pot, x.Niv, h, .2); x.Pot = pot; x.Titres = 0;
                if (x.Age <= ACAD_AGE_MAX) continue;
                d.Ladder.Remove(x); d.Suivis.Remove(x.Id); cacheProspects.Remove(x.Id);
                var j = JoueurDe(x); cacheProspects.Remove(x.Id);
                if (!x.Pepite && Ovr(j) < 52) continue; // il arrête la compétition
                j.Id = "p" + S.Nid++; j.Pop = PopOf0(j); S.Players[j.Id] = j; if (x.Know > 0) S.Know[j.Id] = x.Know;
                var pe = d.Pepites.FirstOrDefault(y => y.Id == x.Id); if (pe != null) pe.Pid = j.Id;
            }
            foreach (var x in d.AcadIA.ToList())
            {
                x.Age++; var t = Team(x.Club); double pot = x.Pot; x.Tendance = EvoluerPot(ref pot, x.Niv, h, t != null ? Clamp((t.StaffQ - 4) / 16, 0, 1) : .2); x.Pot = pot;
                if (x.Age < 18 && t != null) continue;
                d.AcadIA.Remove(x); var j = JoueurDe(x); cacheProspects.Remove(x.Id);
                j.Id = "p" + S.Nid++; j.Pop = PopOf0(j); S.Players[j.Id] = j; if (x.Know > 0) S.Know[j.Id] = x.Know;
                var pe = d.Pepites.FirstOrDefault(y => y.Id == x.Id); if (pe != null) { pe.Pid = j.Id; pe.Club = t?.Id; }
                if (t == null) continue;
                var vieux = t.Roster.Select(Pl).Where(p => p != null && p.Age >= FORMATION_IA_AGE).OrderByDescending(p => p.Age).ThenBy(p => p.Id, StringComparer.Ordinal).FirstOrDefault();
                if (vieux == null && t.Roster.Count >= 4) continue; // pas de place : il reste agent libre
                if (vieux != null) Release(vieux);
                foreach (var oid in t.Roster) if (!j.Chem.ContainsKey(oid)) { j.Chem[oid] = 35; Pl(oid).Chem[j.Id] = 35; }
                Sign(j, t, Ask(j), S.Season + 2);
            }
            foreach (var r in REG)
            {
                int n = d.Ladder.Count(x => x.Reg == r.Cle), neufs = 0;
                while (n < NbParRegion(r) || neufs < 1) { d.Ladder.Add(NouveauProspect(h, r, h.Rnd() < .6 ? 14 : 15, false)); n++; neufs++; }
            }
            foreach (var reg in pepites) { var x = NouveauProspect(h, Reg(reg), h.Ri(14, 16), true); d.Ladder.Add(x); PepiteNee(x.Id, x.Nom, reg, null); }
            d.Suivis.RemoveAll(id => ProspectDe(id) == null);
        }
    }
}
