using System;
using System.Collections.Generic;
using System.Linq;
using Kickdrive.Coeur.Commun;
using Kickdrive.Coeur.Moteur;

namespace Kickdrive.Coeur.Carriere
{
    /* P16 · Diffusion de niveau pro (#422) : la logique pure de la réalisation TV, sans Unity et testée par DiffusionTests.
       - l'homme du match d'une série (carton de fin de série) ;
       - les stats façon télé d'une manche ou d'une série (tirs, arrêts, possession, boost, démos) ;
       - l'élan (momentum) et le joueur en feu, que l'analyste explique ;
       - le duo de casters de la plateforme inventée « Glint » : un commentateur d'action et un analyste qui se répondent,
         avec un tirage des variantes sans répétition rapprochée.
       Rien ici ne touche au hasard du moteur ni au résultat d'un match : le spectacle ne change jamais un score. */

    /// <summary>L'homme du match d'une série : le joueur, son côté (0 = votre équipe) et ses stats cumulées.</summary>
    public sealed class HommeDuMatch
    {
        public Joueur P;
        public int Cote, Manches, G, As, Sv, Sh, Dm, Mvp;
        /// <summary>Note moyenne des manches jouées.</summary>
        public double Note;
        /// <summary>Score de l'élection (note moyenne, part des MVP de manche).</summary>
        public double Score;
    }

    /// <summary>Une ligne de stats façon télé : valeur de chaque côté (0 = votre équipe). Cle : buts, tirs, arrets, possession, boost, demos.</summary>
    public sealed class StatTele
    {
        public string Cle;
        public double A, B;
        /// <summary>Vrai pour un pourcentage (possession), où A + B = 100.</summary>
        public bool Pourcent;
    }

    /// <summary>Une réplique du duo : du commentateur d'action, ou de l'analyste.</summary>
    public struct RepliqueDuo { public bool Analyste; public string Txt; }

    /// <summary>
    /// Tirage des variantes d'un texte (« a|b|c » dans les fichiers de langue) sans répétition rapprochée : une variante
    /// ne revient pas avant que les <c>memoire</c> dernières de la même clé (ou toutes les autres, s'il y en a moins) soient passées.
    /// Son propre hasard, jamais celui du moteur.
    /// </summary>
    public sealed class Tirage
    {
        readonly Random R;
        readonly int memoire;
        readonly Dictionary<string, List<int>> recents = new Dictionary<string, List<int>>();

        public Tirage(int graine, int memoire = 4) { R = new Random(graine); this.memoire = Math.Max(1, memoire); }

        /// <summary>Un indice de 0 à n − 1 qui n'est pas parmi les derniers tirés pour cette clé.</summary>
        public int Choisir(string cle, int n)
        {
            if (n <= 1) return 0;
            if (!recents.TryGetValue(cle, out var r)) recents[cle] = r = new List<int>();
            int garde = Math.Min(memoire, n - 1);
            while (r.Count > garde) r.RemoveAt(0);
            var libres = new List<int>();
            for (int i = 0; i < n; i++) if (!r.Contains(i)) libres.Add(i);
            int k = libres[R.Next(libres.Count)];
            r.Add(k);
            while (r.Count > garde) r.RemoveAt(0);
            return k;
        }

        /// <summary>Le texte de la clé dans la langue du jeu, une de ses variantes.</summary>
        public string Pk(string cle, params (string k, object v)[] valeurs)
        {
            var t = Langue.Tx(cle, valeurs).Split('|');
            return t[Choisir(cle, t.Length)];
        }

        public double Hasard() => R.NextDouble();
    }

    public static class Diffusion
    {
        /// <summary>Duos de casters inventés de Glint (pseudos du fil Flux, P12) : commentateur d'action, analyste.</summary>
        public static readonly (string action, string analyste)[] DUOS =
        {
            ("Rafale", "Nyla Voss"), ("KenzaKickoff", "Dex Halloran"), ("LaVoixTurbo", "Bramwell"), ("AirtimeAmara", "OvertimeOllie"),
        };

        /// <summary>Le duo à l'antenne pour une semaine de la carrière (même duo pour toute une épreuve).</summary>
        public static (string action, string analyste) Duo(long graine, int saison, int semaine)
        {
            long x = unchecked(graine * 31 + saison * 7 + semaine / 2);
            return DUOS[(int)(((x % DUOS.Length) + DUOS.Length) % DUOS.Length)];
        }

        static IEnumerable<(EnJeu x, int cote)> Joueurs(Manche g)
        {
            for (int i = 0; i < 2; i++)
                foreach (var x in g.S[i].Pl.Concat(g.S[i].Sortis)) if (x?.P != null) yield return (x, i);
        }

        /// <summary>
        /// L'homme du match d'une série : la meilleure note moyenne (plus 0,4 par MVP de manche) dans l'équipe gagnante,
        /// sauf exploit en défaite (un perdant au moins 1,5 point au-dessus). À égalité : buts, puis arrêts, puis nom.
        /// <paramref name="gagnant"/> : 0 si votre équipe gagne la série, 1 sinon.
        /// </summary>
        public static HommeDuMatch Elire(IList<Manche> manches, int gagnant)
        {
            var par = new Dictionary<string, HommeDuMatch>(); double somme;
            var notes = new Dictionary<string, double>();
            foreach (var g in manches)
            {
                if (g == null) continue;
                foreach (var (x, cote) in Joueurs(g))
                {
                    if (!par.TryGetValue(x.P.Id, out var h)) par[x.P.Id] = h = new HommeDuMatch { P = x.P, Cote = cote };
                    h.Manches++; h.G += x.St.G; h.As += x.St.As; h.Sv += x.St.Sv; h.Sh += x.St.Sh; h.Dm += x.St.Dm;
                    if (g.Mvp == x) h.Mvp++;
                    notes.TryGetValue(x.P.Id, out somme); notes[x.P.Id] = somme + x.Rt;
                }
            }
            if (par.Count == 0) return null;
            foreach (var h in par.Values) { h.Note = notes[h.P.Id] / Math.Max(1, h.Manches); h.Score = h.Note + .4 * h.Mvp; }
            Comparison<HommeDuMatch> ordre = (a, b) =>
            {
                int c = b.Score.CompareTo(a.Score); if (c != 0) return c;
                c = b.G.CompareTo(a.G); if (c != 0) return c;
                c = b.Sv.CompareTo(a.Sv); if (c != 0) return c;
                return string.CompareOrdinal(a.P.Nom ?? "", b.P.Nom ?? "");
            };
            var tous = par.Values.ToList(); tous.Sort(ordre);
            var gagnants = tous.Where(h => h.Cote == gagnant).ToList();
            var perdants = tous.Where(h => h.Cote != gagnant).ToList();
            if (gagnants.Count == 0) return tous[0];
            if (perdants.Count > 0 && perdants[0].Score >= gagnants[0].Score + 1.5) return perdants[0];
            return gagnants[0];
        }

        /// <summary>
        /// Stats façon télé de manches jouées (une manche entre deux manches, toute la série à la fin) : buts, tirs, arrêts,
        /// possession, boost moyen (lu dans les positions des événements, s'il y en a) et démos.
        /// </summary>
        public static List<StatTele> Stats(IList<MancheJouee> manches)
        {
            double[] b = new double[2], t = new double[2], a = new double[2], p = new double[2], d = new double[2], bo = new double[2], nb = new double[2];
            foreach (var m in manches)
            {
                var g = m?.G; if (g == null) continue;
                for (int i = 0; i < 2; i++)
                {
                    b[i] += g.Sc[i]; t[i] += g.Shots[i]; p[i] += g.Pt[i]; d[i] += g.Dm[i];
                    foreach (var x in g.S[i].Pl.Concat(g.S[i].Sortis)) a[i] += x.St.Sv;
                }
                if (m.Evs == null) continue;
                foreach (var ev in m.Evs)
                {
                    if (ev?.Pos == null) continue;
                    for (int k = 0; k < ev.Pos.Length; k++)
                    {
                        var q = ev.Pos[k]; if (q == null || q.Absent || !q.Vis) continue;
                        int c = q.Team == 1 ? 1 : 0; bo[c] += q.Boost; nb[c]++;
                    }
                }
            }
            double pos = p[0] + p[1] > 0 ? Math.Round(p[0] / (p[0] + p[1]) * 100) : 50;
            var l = new List<StatTele>
            {
                new StatTele { Cle = "buts", A = b[0], B = b[1] },
                new StatTele { Cle = "tirs", A = t[0], B = t[1] },
                new StatTele { Cle = "arrets", A = a[0], B = a[1] },
                new StatTele { Cle = "possession", A = pos, B = 100 - pos, Pourcent = true },
            };
            if (nb[0] > 0 && nb[1] > 0) l.Add(new StatTele { Cle = "boost", A = Math.Round(bo[0] / nb[0]), B = Math.Round(bo[1] / nb[1]) });
            l.Add(new StatTele { Cle = "demos", A = d[0], B = d[1] });
            return l;
        }

        /// <summary>
        /// L'élan de la manche, de −1 (tout pour l'équipe 1) à 1 (tout pour l'équipe 0), sur les <paramref name="fenetre"/>
        /// derniers événements, les plus récents comptant plus : but 1, arrêt forcé 0,35 (pour l'équipe qui tire), démo 0,2,
        /// action dans la zone adverse 0,1.
        /// </summary>
        public static double Elan(IList<Evenement> evs, int fenetre = 14)
        {
            if (evs == null || evs.Count == 0) return 0;
            int n = Math.Min(fenetre, evs.Count), d0 = evs.Count - n; double s = 0;
            for (int i = 0; i < n; i++)
            {
                var e = evs[d0 + i]; if (e == null) continue;
                double w = (i + 1.0) / n, v = 0; int cote = -1;
                switch (e.Kind)
                {
                    case "goal": cote = e.Goal; v = 1; break;
                    case "save": cote = e.Side; v = .35; break;
                    case "demo": cote = e.Side; v = .2; break;
                    case "prog": if (e.Z == 2) { cote = e.Side; v = .1; } break;
                }
                if (cote == 0) s += v * w; else if (cote == 1) s -= v * w;
            }
            return Math.Tanh(s / 1.2);
        }

        /// <summary>Buts de suite de la même équipe à la fin de la liste (côté, nombre) ; (−1, 0) sans but.</summary>
        public static (int cote, int n) Serie(IList<Evenement> evs)
        {
            int cote = -1, n = 0;
            for (int i = (evs?.Count ?? 0) - 1; i >= 0; i--)
            {
                var e = evs[i]; if (e?.Kind != "goal") continue;
                if (cote < 0) cote = e.Goal;
                if (e.Goal != cote) break;
                n++;
            }
            return (cote, n);
        }

        /// <summary>Le joueur en feu : au moins 2 buts dans la manche ou 3 dans la série (manches finies comprises). Ses buts (manche, série).</summary>
        public static (EnJeu x, int manche, int serie) EnFeu(Manche g, IList<MancheJouee> finies)
        {
            if (g == null) return (null, 0, 0);
            EnJeu meilleur = null; int bm = 0, bs = 0;
            foreach (var (x, _) in Joueurs(g))
            {
                int s = x.St.G;
                if (finies != null) foreach (var m in finies) if (m?.G != null && m.G != g) foreach (var (y, _) in Joueurs(m.G)) if (y.P.Id == x.P.Id) s += y.St.G;
                if ((x.St.G >= 2 || s >= 3) && (s > bs || (s == bs && x.St.G > bm))) { meilleur = x; bm = x.St.G; bs = s; }
            }
            return (meilleur, bm, bs);
        }
    }

    /// <summary>
    /// Le duo de casters de Glint : le commentateur d'action annonce, l'analyste explique la tendance (élan, joueur en feu,
    /// rivalité du fil Flux, P12) et le commentateur lui répond parfois. Complète les répliques de chaque événement
    /// (u.cast.*) par celles du duo (u.duo.*), sans que l'analyste parle plus d'une fois toutes les quelques actions.
    /// </summary>
    public sealed class DuoCasters
    {
        public readonly string Action, Analyste;
        /// <summary>Contexte de la série : rivalité (P12), LAN, noms courts des équipes, score de la série, format.</summary>
        public bool Rival, Lan;
        public string NomA = "", NomB = "";
        public int Wa, Wb, Bo = 5, Numero = 1;
        readonly Tirage tir;
        int depuis, butsManche;
        bool ouvert, prolo;
        readonly HashSet<string> dits = new HashSet<string>();

        public DuoCasters(long graine, int saison, int semaine)
        {
            (Action, Analyste) = Diffusion.Duo(graine, saison, semaine);
            tir = new Tirage(unchecked((int)(graine ^ (saison * 7919L) ^ (semaine * 104729L))), 4);
        }

        /// <summary>Le tirage des variantes, partagé avec le commentaire des événements (pas de répétition rapprochée).</summary>
        public Tirage Tirage => tir;

        /// <summary>Nouvelle manche : numéro et score de la série avant elle.</summary>
        public void NouvelleManche(int numero, int wa, int wb)
        {
            Numero = numero; Wa = wa; Wb = wb; depuis = 0; butsManche = 0; ouvert = prolo = false;
            dits.RemoveWhere(k => k.StartsWith("m:"));
        }

        string Eq(int cote) => cote == 0 ? NomA : NomB;

        /// <summary>Les répliques du duo pour cet événement (souvent aucune) ; <paramref name="feed"/> : les événements de la manche jusqu'à lui.</summary>
        public List<RepliqueDuo> Reagir(Manche g, Evenement ev, IList<Evenement> feed, IList<MancheJouee> finies = null)
        {
            var o = new List<RepliqueDuo>();
            if (g == null || ev == null) return o;
            void C(string cle, params (string, object)[] v) => o.Add(new RepliqueDuo { Txt = tir.Pk(cle, v) });
            void A(string cle, params (string, object)[] v) { o.Add(new RepliqueDuo { Analyste = true, Txt = tir.Pk(cle, v) }); depuis = 0; }
            int need = (Bo + 1) / 2;
            depuis++;
            double elan = Diffusion.Elan(feed);
            int fort = elan >= 0 ? 0 : 1;

            if (ev.Kind == "kick" && !ouvert)
            {
                ouvert = true;
                C("u.duo.ouv", ("n", Numero), ("a", NomA), ("b", NomB), ("wa", Wa), ("wb", Wb), ("x", Analyste));
                if (Rival) A("u.duo.ouv.rival", ("a", NomA), ("b", NomB));
                else if (Wa == need - 1 && Wb == need - 1) A("u.duo.ouv.belle");
                else if (Wa == need - 1 || Wb == need - 1) A("u.duo.ouv.balle", ("t", Eq(Wa == need - 1 ? 0 : 1)));
                else if (Lan) A("u.duo.ouv.lan");
                else A("u.duo.ouv.an", ("a", NomA), ("b", NomB));
                return o;
            }
            if (ev.Kind == "kick" && ev.Ot && !prolo)
            {
                prolo = true;
                A("u.duo.prol", ("t", Eq(fort)));
                if (tir.Hasard() < .5) C("u.duo.rep", ("x", Analyste));
                return o;
            }
            if (ev.Kind == "goal")
            {
                butsManche++;
                int s = ev.Goal < 0 ? 0 : ev.Goal;
                var (feu, bm, bs) = Diffusion.EnFeu(g, finies);
                var (sc, sn) = Diffusion.Serie(feed);
                string nomFeu = feu?.P?.Nom;
                bool parle = false;
                if (feu != null && feu == ev.Act && dits.Add("feu:" + nomFeu + ":" + bs))
                {
                    if (bm >= 2) A("u.duo.feu", ("n", nomFeu), ("b", bm));
                    else A("u.duo.feu.serie", ("n", nomFeu), ("b", bs));
                    parle = true;
                }
                else if (sn >= 2 && sc == s && dits.Add("m:serie:" + s + ":" + sn))
                {
                    A("u.duo.elan", ("t", Eq(s)), ("n", sn));
                    parle = true;
                }
                else if (Rival && butsManche == 1 && dits.Add("m:rival"))
                {
                    A("u.duo.rival.but", ("t", Eq(s)), ("o", Eq(1 - s)));
                    parle = true;
                }
                else if (feed != null && feed.Count > 1)
                {
                    double avant = Diffusion.Elan(feed.Take(feed.Count - 1).ToList());
                    if ((s == 0 ? -avant : avant) >= .45) { A("u.duo.contre", ("t", Eq(s))); parle = true; }
                }
                if (parle && tir.Hasard() < .4) C("u.duo.rep", ("x", Analyste));
                return o;
            }
            if (ev.Kind == "save" && ev.Keeper != null && ev.Keeper.St.Sv >= 3 && dits.Add("m:mur:" + ev.Keeper.P?.Id + ":" + ev.Keeper.St.Sv / 3))
            {
                A("u.duo.mur", ("n", ev.Keeper.P?.Nom ?? ""), ("s", ev.Keeper.St.Sv));
                return o;
            }
            if (ev.Kind != "save" && depuis >= 12 && tir.Hasard() < .3)
            {
                int pos0 = (int)Math.Round(g.Pt[0] / Math.Max(1, g.Pt[0] + g.Pt[1]) * 100);
                if (Math.Abs(elan) >= .45) A("u.duo.tend.elan", ("t", Eq(fort)), ("o", Eq(1 - fort)));
                else if (Math.Abs(g.Shots[0] - g.Shots[1]) >= 3) { int t = g.Shots[0] > g.Shots[1] ? 0 : 1; A("u.duo.tend.tirs", ("t", Eq(t)), ("a", g.Shots[t]), ("b", g.Shots[1 - t])); }
                else { int t = pos0 >= 50 ? 0 : 1; A("u.duo.tend.poss", ("t", Eq(t)), ("p", t == 0 ? pos0 : 100 - pos0)); }
                if (tir.Hasard() < .5) C("u.duo.rep.tend", ("x", Analyste));
            }
            return o;
        }
    }
}
