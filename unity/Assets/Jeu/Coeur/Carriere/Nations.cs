using System;
using System.Collections.Generic;
using System.Linq;
using Kickdrive.Coeur.Commun;
using Kickdrive.Coeur.Moteur;
using static Kickdrive.Coeur.Commun.Outils;

namespace Kickdrive.Coeur.Carriere
{
    /* ==========================================================================================================
       P19 · Sélections nationales et Coupe des nations (#425).
       Chaque pays (nationalités Nat des régions) a une sélection. La Coupe des nations se joue tous les 2 ans (saisons paires),
       à l'intersaison (semaine 0, jouée au passage à la semaine 1 ou plus tôt depuis l'écran) : les 8 meilleures nations
       (moyenne des 3 meilleurs joueurs du pays), quarts et demies au meilleur des 3, finale au meilleur des 5, en LAN.
       Un manager réputé (45 et plus) peut être nommé sélectionneur en plus de son club (proposition en semaine 18 de la saison
       d'avant) : il choisit 3 joueurs du pays. Les matchs utilisent des copies des joueurs et un moteur à part (hasard dérivé) :
       les stats de saison, la fatigue et le hasard principal ne bougent pas ; seul le moral des joueurs du club du joueur suit le résultat.
       Nom du pays : T("coeur.nation." + code).
       ========================================================================================================== */

    /// <summary>Mandat de sélectionneur du joueur : pays, saison de la Coupe visée, joueurs choisis ; Attente = proposition sans réponse.</summary>
    public sealed class Selection
    {
        public string Nat, Msg;
        public int Saison, Coupes;
        public bool Attente;
        public List<string> Choix = new List<string>();

        internal static JsonObjet EnJson(Selection x)
        {
            var o = new JsonObjet(); o["nat"] = EtatManager.T(x.Nat); o["msg"] = EtatManager.T(x.Msg); o["s"] = EtatManager.N(x.Saison); o["coupes"] = EtatManager.N(x.Coupes);
            o["att"] = JsonNoeud.De(x.Attente); o["choix"] = EtatManager.Textes(x.Choix); return o;
        }
        internal static Selection DepuisJson(JsonObjet o) => new Selection
        {
            Nat = EtatManager.Txt(o, "nat"), Msg = EtatManager.Txt(o, "msg"), Saison = EtatManager.Ent(o, "s"), Coupes = EtatManager.Ent(o, "coupes"),
            Attente = EtatManager.Present(o, "att") && o.Get("att") is JsonBool b && b.V, Choix = EtatManager.Liste(o, "choix"),
        };
    }

    /// <summary>Une nation au classement : force = moyenne des notes de ses 3 meilleurs joueurs.</summary>
    public sealed class NationInfo { public string Code, Region; public int Rang, Joueurs; public double Force; public List<string> Meilleurs = new List<string>(); }

    /// <summary>Une série de la Coupe des nations. Tour : 1 quarts, 2 demies, 3 finale.</summary>
    public sealed class SerieNations { public int Tour, Wa, Wb; public string A, B, W; public List<int[]> Games = new List<int[]>(); }

    /// <summary>Un joueur sélectionné et ses stats dans la Coupe (noms copiés : le palmarès survit aux retraites).</summary>
    public sealed class JoueurNation { public string Nat, Pid, Nom, Club, NomClub; public int Gp, G, As, Sv, Mvp; }

    /// <summary>Une édition de la Coupe des nations.</summary>
    public sealed class CoupeNations
    {
        public int S, Annee, PlaceJoueur;
        public string Vainqueur, Finaliste, NatJoueur, MeilleurPid, MeilleurNom;
        public List<string> Nations = new List<string>();
        public List<SerieNations> Series = new List<SerieNations>();
        public List<JoueurNation> Joueurs = new List<JoueurNation>();
        /// <summary>Sélectionneur de chaque nation (le joueur : S.Man).</summary>
        public Ordre<string> Selectionneurs = new Ordre<string>();

        internal static JsonObjet EnJson(CoupeNations c)
        {
            var o = new JsonObjet();
            o["s"] = EtatManager.N(c.S); o["an"] = EtatManager.N(c.Annee); o["pj"] = EtatManager.N(c.PlaceJoueur); o["v"] = EtatManager.T(c.Vainqueur); o["f"] = EtatManager.T(c.Finaliste);
            o["nj"] = EtatManager.T(c.NatJoueur); o["mp"] = EtatManager.T(c.MeilleurPid); o["mn"] = EtatManager.T(c.MeilleurNom); o["nations"] = EtatManager.Textes(c.Nations);
            o["series"] = EtatManager.Tableau(c.Series, x =>
            {
                var j = new JsonObjet(); j["t"] = EtatManager.N(x.Tour); j["a"] = EtatManager.T(x.A); j["b"] = EtatManager.T(x.B); j["w"] = EtatManager.T(x.W); j["wa"] = EtatManager.N(x.Wa); j["wb"] = EtatManager.N(x.Wb);
                var g = new JsonTableau(); foreach (var s in x.Games) { var p = new JsonTableau(); p.Add(EtatManager.N(s[0])); p.Add(EtatManager.N(s[1])); g.Add(p); } j["g"] = g; return j;
            });
            o["joueurs"] = EtatManager.Tableau(c.Joueurs, x =>
            {
                var j = new JsonObjet(); j["nat"] = EtatManager.T(x.Nat); j["pid"] = EtatManager.T(x.Pid); j["nom"] = EtatManager.T(x.Nom); j["club"] = EtatManager.T(x.Club); j["nclub"] = EtatManager.T(x.NomClub);
                j["gp"] = EtatManager.N(x.Gp); j["g"] = EtatManager.N(x.G); j["as"] = EtatManager.N(x.As); j["sv"] = EtatManager.N(x.Sv); j["mvp"] = EtatManager.N(x.Mvp); return j;
            });
            var s2 = new JsonObjet(); foreach (var k in c.Selectionneurs.Cles) s2[k] = EtatManager.T(c.Selectionneurs[k]); o["sel"] = s2;
            return o;
        }

        internal static CoupeNations DepuisJson(JsonObjet o)
        {
            var c = new CoupeNations
            {
                S = EtatManager.Ent(o, "s"), Annee = EtatManager.Ent(o, "an"), PlaceJoueur = EtatManager.Ent(o, "pj"), Vainqueur = EtatManager.Txt(o, "v"), Finaliste = EtatManager.Txt(o, "f"),
                NatJoueur = EtatManager.Txt(o, "nj"), MeilleurPid = EtatManager.Txt(o, "mp"), MeilleurNom = EtatManager.Txt(o, "mn"), Nations = EtatManager.Liste(o, "nations"),
            };
            foreach (var j in EtatManager.Objets(o, "series"))
            {
                var x = new SerieNations { Tour = EtatManager.Ent(j, "t"), A = EtatManager.Txt(j, "a"), B = EtatManager.Txt(j, "b"), W = EtatManager.Txt(j, "w"), Wa = EtatManager.Ent(j, "wa"), Wb = EtatManager.Ent(j, "wb") };
                if (EtatManager.Present(j, "g")) foreach (var g in j.Get("g").Tableau.Elements) x.Games.Add(new[] { g.Tableau[0].Entier, g.Tableau[1].Entier });
                c.Series.Add(x);
            }
            foreach (var j in EtatManager.Objets(o, "joueurs"))
                c.Joueurs.Add(new JoueurNation
                {
                    Nat = EtatManager.Txt(j, "nat"), Pid = EtatManager.Txt(j, "pid"), Nom = EtatManager.Txt(j, "nom"), Club = EtatManager.Txt(j, "club"), NomClub = EtatManager.Txt(j, "nclub"),
                    Gp = EtatManager.Ent(j, "gp"), G = EtatManager.Ent(j, "g"), As = EtatManager.Ent(j, "as"), Sv = EtatManager.Ent(j, "sv"), Mvp = EtatManager.Ent(j, "mvp"),
                });
            if (EtatManager.Obj(o, "sel") is JsonObjet s2) foreach (var k in s2.Cles) c.Selectionneurs[k] = EtatManager.Txt(s2, k);
            return c;
        }
    }

    public sealed partial class Carriere
    {
        public const int NATIONS_COUPE = 8;
        /// <summary>Réputation demandée pour diriger la nation de rang k (0 = la meilleure) : 80, 75 … 45.</summary>
        public static double RepPourNation(int k) => 80 - 5 * Math.Min(k, NATIONS_COUPE - 1);
        public const double REP_NATIONS_TITRE = 6, REP_NATIONS_FINALE = 3, REP_NATIONS_DEMI = 1, REP_NATIONS_QUART = -2, REP_NOMME = 2;

        /// <summary>Toutes les nations du jeu (une par nationalité des régions), dans l'ordre des régions.</summary>
        public static readonly string[] NATIONS = REG.SelectMany(r => r.Nat).Distinct().ToArray();
        public static string RegionDeNation(string nat) => REG.FirstOrDefault(r => r.Nat.Contains(nat))?.Cle;
        /// <summary>Saison de Coupe des nations (tous les 2 ans : saisons paires).</summary>
        public static bool AnneeCoupe(int s) => s % 2 == 0;
        /// <summary>API UI : saison de la prochaine Coupe des nations (celle-ci si elle n'est pas encore jouée).</summary>
        public int ProchaineCoupe() => AnneeCoupe(S.Season) && CoupeDeLaSaison(S.Season) == null && S.Week <= 1 ? S.Season : S.Season + (AnneeCoupe(S.Season) ? 2 : 1);
        public CoupeNations CoupeDeLaSaison(int s) => S.Mgr?.Coupes.FirstOrDefault(c => c.S == s);
        /// <summary>API UI : éditions jouées, la plus récente en premier.</summary>
        public IReadOnlyList<CoupeNations> CoupesDesNations() => (IReadOnlyList<CoupeNations>)S.Mgr?.Coupes ?? new List<CoupeNations>();
        /// <summary>API UI : mandat de sélectionneur du joueur (null s'il n'en a pas).</summary>
        public Selection SelectionDuManager() => S.Mgr?.Sel;

        /// <summary>Réputation demandée pour diriger une nation : au moins <see cref="REP_SELECTION"/>, plus pour une nation forte.</summary>
        public double RepPourDiriger(string nat)
        {
            var n = ClassementNations().FirstOrDefault(x => x.Code == nat);
            return Math.Max(REP_SELECTION, n == null ? 80 : RepPourNation(n.Rang - 1));
        }

        /// <summary>Nomination directe (tests et captures) : refusée sous la réputation demandée, comme la proposition de la semaine 18.</summary>
        public Selection NommerSelection(string nat, int saison, bool attente)
        {
            var e = S.Mgr; if (e == null || nat == null || e.Rep < RepPourDiriger(nat)) return null;
            return e.Sel = new Selection { Nat = nat, Saison = saison, Attente = attente };
        }

        /// <summary>API UI : joueurs d'un pays (en club ou libres), le meilleur en premier.</summary>
        public List<Joueur> JoueursDuPays(string nat) =>
            TriJs.Trier(S.Players.Valeurs().Where(p => p.Nat == nat).ToList(), (a, b) => { double d = Ovr(b) - Ovr(a); return d != 0 ? d : string.CompareOrdinal(a.Id, b.Id); });

        /// <summary>API UI : classement des nations (3 joueurs au moins), la plus forte en premier.</summary>
        public List<NationInfo> ClassementNations()
        {
            var l = new List<NationInfo>();
            foreach (var n in NATIONS)
            {
                var js = JoueursDuPays(n); if (js.Count < 3) continue;
                l.Add(new NationInfo { Code = n, Region = RegionDeNation(n), Joueurs = js.Count, Meilleurs = js.Take(3).Select(p => p.Id).ToList(), Force = RoundJs(js.Take(3).Average(p => (double)Ovr(p)) * 10) / 10 });
            }
            l = TriJs.Trier(l, (a, b) => { double d = b.Force - a.Force; return d != 0 ? d : string.CompareOrdinal(a.Code, b.Code); });
            for (int i = 0; i < l.Count; i++) l[i].Rang = i + 1;
            return l;
        }

        static string NomNation(string nat) => Langue.TxFr("coeur.nation." + nat);

        /// <summary>Chaque semaine : proposition de sélection (semaine 18 avant une saison de Coupe), convocation (semaine 0), Coupe jouée (semaine 1).</summary>
        void NationsSemaine(EtatManager e)
        {
            if (S.Week == 18 && AnneeCoupe(S.Season + 1)) ProposerSelection(e);
            if (S.Week == 0 && AnneeCoupe(S.Season) && e.Sel != null && e.Sel.Saison == S.Season)
            {
                if (e.Sel.Attente) { e.Sel = null; return; }
                NewsAdd(Langue.TxFr("coeur.mgr.nat.convoc.t"), Langue.TxFr("coeur.mgr.nat.convoc.1", ("p", NomNation(e.Sel.Nat))));
            }
            if (S.Week >= 1 && S.Week <= 2 && AnneeCoupe(S.Season) && CoupeDeLaSaison(S.Season) == null) JouerCoupe(e);
        }

        void ProposerSelection(EtatManager e)
        {
            int s = S.Season + 1;
            if (e.Sel != null && e.Sel.Saison == s || S.Fired || S.Chomage != null || e.Rep < REP_SELECTION) return;
            var cl = ClassementNations().Take(NATIONS_COUPE).ToList();
            var n = cl.FirstOrDefault(x => e.Rep >= RepPourNation(x.Rang - 1));
            if (n == null || AleaMgr("selection", s).Rnd() >= .8) return;
            e.Sel = new Selection { Nat = n.Code, Saison = s, Attente = true };
            e.Sel.Msg = NewsAdd(Langue.TxFr("coeur.mgr.nat.offre.t", ("p", NomNation(n.Code))), Langue.TxFr("coeur.mgr.nat.offre.1", ("p", NomNation(n.Code)), ("s", s)),
                new ActionMessage { Type = "mgrNat", From = n.Code, Pid = "s" + s }).Id;
        }

        /// <summary>API UI : réponse à la proposition de la fédération (sans réponse avant la Coupe, elle choisit quelqu'un d'autre).</summary>
        public ResultatManager RepondreSelection(bool oui)
        {
            var e = Mgr(); var sel = e?.Sel;
            if (sel == null || !sel.Attente) return Refus("selection");
            var m = S.Inbox.FirstOrDefault(x => x.Id == sel.Msg); if (m?.Act != null) { m.Act.Done = true; m.Read = true; }
            if (!oui) { e.Sel = null; return new ResultatManager { Ok = true }; }
            sel.Attente = false;
            e.Distinctions.Add(new DistinctionManager { S = S.Season, Cle = "selection", Nat = sel.Nat, Club = S.User, NomClub = U()?.Name });
            double d = RepAjouter(REP_NOMME, "selection");
            NewsAdd(Langue.TxFr("coeur.mgr.nat.oui.t", ("p", NomNation(sel.Nat))), Langue.TxFr("coeur.mgr.nat.oui.1", ("p", NomNation(sel.Nat)), ("s", sel.Saison)));
            return new ResultatManager { Ok = true, DRep = d };
        }

        /// <summary>API UI : les 3 joueurs choisis par le sélectionneur (du pays, différents). Sans choix, les 3 meilleurs sont appelés.</summary>
        public ResultatManager ChoisirSelection(IList<string> pids)
        {
            var sel = Mgr()?.Sel;
            if (sel == null || sel.Attente || CoupeDeLaSaison(sel.Saison) != null) return Refus("selection");
            var l = (pids ?? new List<string>()).Distinct().ToList();
            if (l.Count != 3 || l.Any(id => Pl(id)?.Nat != sel.Nat)) return Refus("choix");
            sel.Choix = l;
            return new ResultatManager { Ok = true };
        }

        /// <summary>API UI : joue la Coupe des nations tout de suite (saison de Coupe, intersaison, pas encore jouée). Rend l'édition, sinon null.</summary>
        public CoupeNations JouerCoupeDesNations()
        {
            var e = Mgr();
            if (e == null || !AnneeCoupe(S.Season) || S.Week > 2 || CoupeDeLaSaison(S.Season) != null || S.Event != null && !S.Event.Done) return null;
            return JouerCoupe(e);
        }

        static Joueur Copie(Joueur p) => new Joueur { Id = p.Id, Nom = p.Nom, Role = p.Role, Region = p.Region, Nat = p.Nat, Age = p.Age, A = (double[])p.A.Clone(), Mor = p.Mor, Fat = p.Fat, Tilt = p.Tilt };

        CoupeNations JouerCoupe(EtatManager e)
        {
            var sel = e.Sel != null && !e.Sel.Attente && e.Sel.Saison == S.Season ? e.Sel : null;
            if (e.Sel != null && e.Sel.Saison == S.Season && e.Sel.Attente) e.Sel = null;
            var cl = ClassementNations();
            var qual = cl.Take(NATIONS_COUPE).ToList();
            if (sel != null && !qual.Any(n => n.Code == sel.Nat)) { var n = cl.FirstOrDefault(x => x.Code == sel.Nat); if (n != null) qual[qual.Count - 1] = n; else sel = null; }
            if (qual.Count < 2) return null;
            var h = AleaMgr("coupe", S.Season);
            var c = new CoupeNations { S = S.Season, Annee = S.Year, NatJoueur = sel?.Nat, Nations = qual.Select(n => n.Code).ToList() };
            var eqs = new Dictionary<string, Equipe>();
            foreach (var n in qual)
            {
                var ids = sel != null && n.Code == sel.Nat && sel.Choix.Count == 3 && sel.Choix.All(id => Pl(id) != null) ? sel.Choix.ToList() : n.Meilleurs.ToList();
                var t = new Equipe { Id = "nat-" + n.Code, Name = NomNation(n.Code), Short = n.Code, Region = n.Region, Roster = ids.ToList(), Starters = ids.ToList(), StaffQ = 8 + h.Ri(0, 4), Joueurs = new Dictionary<string, Joueur>() };
                t.Tac = new Tactique { Tempo = 1, Press = 1, Boost = 1, Style = h.Pick(STYLES), Demo = h.Ri(0, 2), Kick = "std" };
                foreach (var id in ids) { var q = Copie(Pl(id)); foreach (var o in ids) if (o != id) q.Chem[o] = 45; t.Joueurs[id] = q; }
                if (sel != null && n.Code == sel.Nat) { t.Manager = new Direction { Coach = Clamp(8 + e.Rep / 10, 4, 18) }; c.Selectionneurs[n.Code] = S.Man; }
                else c.Selectionneurs[n.Code] = NomUnique(h.Pick(FIRST) + " " + h.Pick(LAST), "sel|" + n.Code, NomsAvec(c.Selectionneurs));
                eqs[n.Code] = t;
            }
            var mm = new MoteurMatch(h) { Pl = id => null };
            var ctx = new ContexteMatch { N = 3, Lan = true };
            // tableau : 1-8, 4-5, 2-7, 3-6 (moins de 8 nations : 1 contre la dernière, etc.)
            var tour = new List<string>();
            int nq = qual.Count, taille = 1; while (taille < nq) taille *= 2;
            var ordre = taille == 8 ? new[] { 0, 7, 3, 4, 1, 6, 2, 5 } : taille == 4 ? new[] { 0, 3, 1, 2 } : new[] { 0, 1 };
            foreach (int i in ordre) tour.Add(i < nq ? qual[i].Code : null);
            var place = new Ordre<int>();
            for (int r = 1; tour.Count > 1; r++)
            {
                var suiv = new List<string>(); bool finale = tour.Count == 2;
                for (int i = 0; i < tour.Count; i += 2)
                {
                    string a = tour[i], b = tour[i + 1];
                    if (a == null || b == null) { suiv.Add(a ?? b); continue; }
                    var res = mm.SimSeries(eqs[a], eqs[b], finale ? 5 : 3, ctx);
                    var x = new SerieNations { Tour = r, A = a, B = b, Wa = res.Wa, Wb = res.Wb, Games = res.Games, W = res.Wa > res.Wb ? a : b };
                    c.Series.Add(x); suiv.Add(x.W); place[x.W == a ? b : a] = tour.Count;
                }
                tour = suiv;
            }
            c.Vainqueur = tour[0]; place[c.Vainqueur] = 1;
            c.Finaliste = c.Series.Last().W == c.Series.Last().A ? c.Series.Last().B : c.Series.Last().A;
            foreach (var n in qual)
                foreach (var q in eqs[n.Code].Joueurs.Values)
                {
                    var p = Pl(q.Id); var t = p?.Team != null ? Team(p.Team) : null;
                    c.Joueurs.Add(new JoueurNation { Nat = n.Code, Pid = q.Id, Nom = q.Nom, Club = t?.Id, NomClub = t?.Name, Gp = q.Ss.Gp, G = q.Ss.G, As = q.Ss.As, Sv = q.Ss.Sv, Mvp = q.Ss.Mvp });
                }
            var best = c.Joueurs.OrderByDescending(j => j.Mvp * 2 + j.G + j.As * .75 + j.Sv * .6).ThenBy(j => j.Pid, StringComparer.Ordinal).FirstOrDefault();
            c.MeilleurPid = best?.Pid; c.MeilleurNom = best?.Nom;
            e.Coupes.Insert(0, c);
            // moral des joueurs du club du joueur appelés en sélection
            foreach (var j in c.Joueurs)
            {
                var p = Pl(j.Pid); if (p == null || p.Team != S.User || S.User == null) continue;
                int pl = place.Ou(j.Nat, 8); p.Mor = Clamp(p.Mor + (pl == 1 ? 6 : pl == 2 ? 3 : pl <= 4 ? 0 : -2), 5, 100);
            }
            var fin = c.Series.Last(); string sc = fin.W == fin.A ? fin.Wa + "-" + fin.Wb : fin.Wb + "-" + fin.Wa;
            NewsMonde(Langue.TxFr("coeur.mgr.nat.monde.t", ("p", NomNation(c.Vainqueur))), Langue.TxFr("coeur.mgr.nat.monde.1", ("p", NomNation(c.Vainqueur)), ("f", NomNation(c.Finaliste)), ("sc", sc), ("s", S.Season)));
            if (S.Presse != null && !S.Fired) PostManager("mgr.nations.caster", "pos", 4, null, ("e", NomNation(c.Vainqueur)), ("t", NomNation(c.Finaliste)));
            if (sel != null)
            {
                int pl = place.Ou(sel.Nat, 8); c.PlaceJoueur = pl; sel.Coupes++;
                RepAjouter(pl == 1 ? REP_NATIONS_TITRE : pl == 2 ? REP_NATIONS_FINALE : pl <= 4 ? REP_NATIONS_DEMI : REP_NATIONS_QUART, "nations." + Math.Min(pl, 8));
                if (pl == 1)
                {
                    e.Titres.Add(new TitreManager { S = S.Season, Nom = Langue.TxFr("coeur.mgr.coupe"), Type = "nations", Club = "nat-" + sel.Nat, NomClub = NomNation(sel.Nat) });
                    e.Distinctions.Add(new DistinctionManager { S = S.Season, Cle = "nations", Nat = sel.Nat });
                }
                string fr = Langue.TxFr("coeur.mgr.nat.res.1", ("p", NomNation(sel.Nat)), ("pl", Langue.TxFr("coeur.pl." + Math.Min(pl, 8) + "m")));
                if (pl <= 4)
                {
                    e.Sel = new Selection { Nat = sel.Nat, Saison = S.Season + 2, Coupes = sel.Coupes };
                    NewsAdd(Langue.TxFr("coeur.mgr.nat.res.t"), fr + " " + Langue.TxFr("coeur.mgr.nat.prol", ("p", NomNation(sel.Nat))));
                }
                else { e.Sel = null; NewsAdd(Langue.TxFr("coeur.mgr.nat.res.t"), fr + " " + Langue.TxFr("coeur.mgr.nat.finmandat", ("p", NomNation(sel.Nat)))); }
            }
            return c;
        }
    }
}
