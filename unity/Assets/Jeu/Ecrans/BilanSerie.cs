using System;
using System.Linq;
using Kickdrive.Coeur.Carriere;
using Kickdrive.Coeur.Moteur;
using UnityEngine;
using UnityEngine.UIElements;
using static Kickdrive.Ecrans.Ui;

namespace Kickdrive.Ecrans
{
    /// <summary>Après une série simulée : le score, puis chaque manche avec ses 3 raisons (« pourquoi on a perdu », P3, pqHtml du navigateur).</summary>
    public sealed class BilanSerie : Ecran
    {
        readonly SerieJouee r;
        readonly Func<Ecran> retour;
        public BilanSerie(SerieJouee serie, Func<Ecran> retour) { r = serie; this.retour = retour; }

        /// <summary>Onglet affiché (P17) : « resume » (pourquoi, P3) ou « analyse » (comment on a joué), et la manche analysée (-1 = série).</summary>
        public static string Onglet = "resume";
        public static int MancheSel = -1;
        bool construit;

        public void Continuer() { Onglet = "resume"; MancheSel = -1; Jeu.I.Afficher(retour()); }

        void Voir(string o) { Onglet = o; Rafraichir(); }

        public override VisualElement Construire()
        {
            var j = Jeu.I; var C = j.C; var u = C.U(); var o = r.Adv;
            var racine = El("col", "bureau", "ec-bs-ecran"); // passe 29 : classe racine propre (règles USS préfixées)
            Regie.Entete(racine, C, u, Regie.Actif ?? "home");
            // passe 10 (jury 9, n° 24) : l'en-tête de la Régie posait « Que faut-il régler avant le prochain match ? » au-dessus d'un
            // bilan : fil d'Ariane « Bilan » et question propre au résultat (le fichier commun Regie.cs n'est pas touché)
            {
                var ao = racine.Q<Label>(className: "ariane-o"); if (ao != null) ao.text = " · " + T("u.ec.pq.ariane").ToUpperInvariant();
                var q = racine.Q<Label>(className: "question"); if (q != null) q.text = T(r.Gagne ? "u.ec.pq.q.g" : "u.ec.pq.q.p");
                // passe 11 (jury 10, n° 54) : « Régie » n'est plus en surbrillance sur le bilan (le fil d'Ariane dit « Bilan de série »)
                foreach (var sb in racine.Query(className: "sous-b").ToList()) sb.RemoveFromClassList("on");
            }
            var ec = new ScrollView { verticalScrollerVisibility = ScrollerVisibility.Hidden }; ec.AddToClassList("ecran"); racine.Add(ec);

            // ---------- le score de la série ----------
            var h = El(ec, "carte", "pq-hero");
            h.Add(FondBandeau.Resultat(r.Gagne)); // règle unique du résultat (systeme-design.md) : jamais la couleur d'un club

            L(h, T("u.pq.serie", ("n", r.Bo), ("e", r.Event ?? "")).ToUpperInvariant(), "b-surtitre", "pq-centre");
            var vs = El(h, "ligne", "pq-vs");
            Camp(vs, u, C.M.TeamOvr(u).ToString(), 0);
            var mil = El(vs, "col", "pq-mil");
            L(mil, (r.Gagne ? T("u.pq.victoire") : T("u.pq.defaite")).ToUpperInvariant(), "pq-res", r.Gagne ? "good" : "bad");
            L(mil, $"{r.Wa}  –  {r.Wb}", "pq-score");
            var pts = El(mil, "ligne", "pq-pts");
            foreach (var x in r.Manches) El(pts, "pq-pt", x.G.Sc[0] > x.G.Sc[1] ? "g" : "p");
            // passe 9 (jury 8, n° 56) : le chiffre vu avant le match (EcC.Niveau)
            Camp(vs, o, EcC.Niveau(C, o).ToString(), 1); // passe 10 (jury 9, n° 2) : niveau public, le même qu'au Bureau
            // passe 7 (jury 6) : les 3 stats clés de la série en barres comparées sous le score, aux couleurs des camps du match
            var cles = Diffusion.Stats(r.Manches).Where(s => s.Cle == "tirs" || s.Cle == "possession" || s.Cle == "arrets").ToList();
            if (cles.Count > 0)
            {
                var bs = El(h, "col", "ec-pq-stats");
                foreach (var s in cles)
                {
                    string f(double v) => s.Pourcent ? v + " %" : v.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    EcC.Comparaison(bs, T("u.tv.st." + s.Cle), s.A, s.B, f(s.A), f(s.B), s.Pourcent); // passe 10 : possession sur 0–100
                }
                if (!construit) EcC.RemplirBarres(bs); // passe 21 : les barres se remplissent à l'ouverture du bilan (< 600 ms)
            }

            // ---------- deux onglets, deux questions : pourquoi ce résultat ? comment avons-nous joué ? (P17) ----------
            // passe interface 6 : le composant d'onglets commun ; barre d'actions collée en bas de l'écran (plus coupée au pli)
            var ks = new[] { "resume", "analyse" };
            var og = Composants.Onglets(ec, "pq.onglet", ks.Select(k => T("u.an.onglet." + k)).ToList(), Array.IndexOf(ks, Onglet), i => Voir(ks[i]));
            og.AddToClassList("ec-pq-ong");
            Button bo = og.Query<Button>().ToList().ElementAtOrDefault(Math.Max(0, Array.IndexOf(ks, Onglet)));
            if (Onglet == "analyse")
            {
                AnalyseVue.Construire(ec, r, MancheSel, i => { MancheSel = i; Rafraichir(); });
                var f = BasDePage(racine);
                if (construit && bo != null) f = bo;
                f.schedule.Execute(() => f.Focus()).StartingIn(60);
                if (!construit) ec.schedule.Execute(() => ec.scrollOffset = Vector2.zero).StartingIn(140);
                construit = true;
                Regie.Cascade(racine);
                return racine;
            }

            // ---------- les raisons, manche par manche ----------
            // passe 9 (jury 8, n° 58) : plus de titre « Pourquoi vous avez perdu » sous l'onglet « Pourquoi ce résultat » qui le dit
            // déjà : la phrase de résumé seule, et les cartes de manche remontent d'environ 70 px (au-dessus de la barre basse)
            // passe 12 (jury 11, transversal n° 42) : la phrase de résumé monte sur la ligne des onglets (36 px de plus pour les manches)
            L(og, T("u.pq.resume", ("a", r.Wa), ("n", r.Manches.Count), ("s", r.Wa > 1 ? "s" : ""), ("se", r.Wa == 1 ? "" : "s")), "t-legende", "mute", "ec-pq-resume", "ec-pq-resume-o");

            CauseUne(ec);
            var grille = El(ec, "pq-grille");
            int i = 0;
            foreach (var x in r.Manches)
            {
                i++;
                var g = x.G; bool gagne = g.Sc[0] > g.Sc[1];
                var c = El(grille, "carte", "pq-manche", gagne ? "g" : "p");
                if (i % 3 == 0) c.AddToClassList("ec-pq-bord"); // passe 7 : la 3e carte d'une rangée touche le bord droit de la grille
                var ch = El(c, "ligne");
                L(ch, T("u.pq.manche", ("n", i)).ToUpperInvariant(), "b-surtitre");
                // passe 10 (jury 9, n° 26) : le MVP sur la ligne du titre (une ligne de moins : la première raison tient entière)
                if (g.Mvp != null) L(ch, T("u.pq.mvp", ("j", g.Mvp.P.Nom)), "t-legende", "mute", "ec-pq-mvp");
                Sp(ch);
                if (g.Ot) L(ch, "OT", "tag").style.marginRight = 8;
                L(ch, $"{g.Sc[0]} – {g.Sc[1]}", "pq-sc", gagne ? "g" : "p");
                // passe 10 (jury 9, n° 27) : la cause n° 1 (« 3/3 manches où elle a pesé ») vient en premier dans chaque manche où elle compte
                // passe 11 (jury 10, n° 53) : la cause n° 1 était répétée mot pour mot dans les trois manches : ici, une ligne chiffrée
                // (« Cause n° 1 · 52 contre 67 »), puis les AUTRES raisons de la manche en entier
                RaisonsManche(c, g, x.Evs);
            }

            // ---------- P15 : ce que vous avez décidé en direct ----------
            if (r.Decisions.Count > 0)
            {
                var cd = El(ec, "carte", "dx-bilan");
                Regie.Titre(cd, T("u.dx.bilan"));
                Decisions(cd, r.Decisions, true);
            }

            var go = BasDePage(racine);
            if (construit && bo != null) go = bo;
            go.schedule.Execute(() => go.Focus()).StartingIn(60);
            // le focus du bouton du bas faisait défiler la vue : elle s'ouvre en haut, sur le score de la série
            if (!construit) ec.schedule.Execute(() => ec.scrollOffset = Vector2.zero).StartingIn(140);

            if (r.Gagne && !construit) racine.schedule.Execute(() => racine.Add(new Confettis(Dessin.Couleur(u.Col[0], Dessin.Club), Dessin.Couleur(u.Col[1], Dessin.Bleu)))).StartingIn(500);
            construit = true;
            Regie.Cascade(racine);
            return racine;
        }

        /// <summary>
        /// Jury 5 : les 9 raisons avaient toutes le même poids. La cause qui revient le plus souvent dans la série (contre vous si la
        /// série est perdue, pour vous si elle est gagnée) passe en tête, en grand, avec le nombre de manches où elle a pesé.
        /// </summary>
        /// <summary>Facteur de la cause n° 1 de la série (Pourquoi.Facteurs, clé K), placé en tête des raisons de chaque manche.</summary>
        string causeUne;

        void CauseUne(VisualElement ec)
        {
            causeUne = null;
            var toutes = r.Manches.SelectMany((x, i) => Pourquoi.Raisons(x.G, x.Evs).Select(ra => (ra, i))).Where(z => z.ra.Bon == r.Gagne).ToList();
            if (toutes.Count == 0) return;
            var top = toutes.GroupBy(z => z.ra.F.K).OrderByDescending(gp => gp.Select(z => z.i).Distinct().Count()).ThenBy(gp => gp.Min(z => z.i)).First();
            int n = top.Select(z => z.i).Distinct().Count();
            causeUne = top.Key;
            // passe 9 (jury 8, n° 57) : la cause n° 1 parle de toute la série (« 3/3 manches ») : ses chiffres sont donc ceux de la
            // série entière, comme le cumul de fin de série, et non ceux de la première manche où elle a pesé (52 contre 67 en
            // manche 1, 40 contre 72 sur la série). Boost et possession : Diffusion.Stats (la source du cumul) ; comptes : sommes.
            var ex = new Raison { F = Cumul(top.Key), Bon = top.First().ra.Bon };
            var c = El(ec, "carte", "ligne-haut", "ec-pq-cause", r.Gagne ? "g" : "p");
            var ic = new IconePq(ex.F.Icone, ex.Bon); ic.AddToClassList("ec-pq-cause-i"); c.Add(ic);
            var tx = El(c, "col"); tx.style.flexGrow = 1; tx.style.flexShrink = 1; tx.style.marginLeft = 18;
            L(tx, T(r.Gagne ? "u.ec.pq.cle.g" : "u.ec.pq.cle.p").ToUpperInvariant(), "t-surtitre");
            L(tx, Texte(ex, r.Tac), "t-corps", "t-fort", "ec-pq-cause-t");
            var m = El(c, "col", "ec-pq-cause-n");
            L(m, Composants.Tab(n + "/" + r.Manches.Count), "t-ecran", "t-num");
            L(m, T("u.ec.pq.manches"), "t-legende");
        }

        /// <summary>Le facteur <paramref name="k"/> (Pourquoi.Facteurs) sur toute la série : comptes additionnés, boost et possession
        /// moyens lus dans Diffusion.Stats (mêmes chiffres que le cumul de fin de série). Lecture seule.</summary>
        Facteur Cumul(string k)
        {
            var fs = r.Manches.Select(x => Pourquoi.Facteurs(x.G, x.Evs).FirstOrDefault(f => f.K == k)).Where(f => f != null).ToList();
            var c = new Facteur { K = k, Icone = fs[0].Icone, D = fs.Sum(f => f.D) };
            foreach (var cle in fs.SelectMany(f => f.N.Keys).Distinct())
                c.N[cle] = cle == "np" ? fs.Max(f => f.N.TryGetValue(cle, out var v) ? v : 0) : fs.Sum(f => f.N.TryGetValue(cle, out var v) ? v : 0);
            var st = Diffusion.Stats(r.Manches);
            string sk = k == "bst" ? "boost" : k == "pos" ? "possession" : null;
            var s = sk == null ? null : st.FirstOrDefault(z => z.Cle == sk);
            if (s != null) { c.N["a"] = s.A; c.N["b"] = s.B; }
            else if (sk != null) { c.N["a"] = Math.Round(fs.Average(f => f.N["a"])); c.N["b"] = Math.Round(fs.Average(f => f.N["b"])); }
            return c;
        }

        void RaisonsManche(VisualElement c, Manche g, System.Collections.Generic.List<Evenement> evs)
        {
            bool gagne = g.Sc[0] > g.Sc[1];
            foreach (var ra in Pourquoi.Raisons(g, evs).OrderBy(z => z.F.K == causeUne ? 0 : 1))
            {
                if (ra.F.K == causeUne)
                {
                    var rl = El(c, "ligne", "ec-pq-rappel", ra.Bon ? "bon" : "mal");
                    var ic = new IconePq(ra.F.Icone, ra.Bon); ic.AddToClassList("ec-pq-rappel-i"); rl.Add(ic);
                    bool chiffres = ra.F.N.ContainsKey("a") && ra.F.N.ContainsKey("b");
                    // passe 12 (jury 11, n° 72) : « Cause n° 1 dans cette manche » répété sur les trois cartes : la valeur seule, nommée
                    // (« Boost moyen : 52 contre 67 ») ; le lien avec la cause n° 1 est dit par l'icône et l'infobulle
                    string nomF = T("u.ec.pq.f." + ra.F.K);
                    L(rl, chiffres ? T("u.ec.pq.rappel.f", ("f", nomF), ("a", Math.Round(ra.F.N["a"])), ("b", Math.Round(ra.F.N["b"])), ("u", ra.F.K == "pos" ? " %" : "")) : nomF, "t-legende", "t-fort", "ec-pq-rappel-t");
                    rl.tooltip = T("u.ec.pq.rappel") + "\n" + Texte(ra, r.Tac);
                    continue;
                }
                var l = El(c, "ligne-haut", "pq-r", ra.Bon ? "bon" : "mal");
                l.Add(new IconePq(ra.F.Icone, ra.Bon));
                var tx = El(l, "col"); tx.style.flexShrink = 1; tx.style.flexGrow = 1; tx.style.marginLeft = 12;
                if (ra.Bon != gagne) L(tx, (ra.Bon ? T("u.pq.positif") : T("u.pq.corriger")).ToUpperInvariant(), "pq-k", ra.Bon ? "good" : "bad");
                // passe 14 (jury 12, n° 63) : la troisième raison tombait sous le pli à 1600×900. Le texte entier, et le constat seul
                // (deux lignes) que la densité automatique montre à son 2e niveau (.ds-auto-2, EcransC.uss) ; le texte entier reste
                // en infobulle de la ligne
                string tout = Texte(ra, r.Tac), court = Texte(ra, r.Tac, true);
                L(tx, tout, "petit", "rx-txt", "ec-pq-long");
                if (court != tout) { L(tx, court, "petit", "rx-txt", "ec-pq-court"); l.tooltip = tout; }
                else tx.Q<Label>(className: "ec-pq-long").RemoveFromClassList("ec-pq-long");
            }
        }

        Button BasDePage(VisualElement racine)
        {
            var bas = El(racine, "ligne", "pq-bas", "ec-pq-barre");
            L(bas, T(r.Gagne ? "u.ec.pq.barre.g" : "u.ec.pq.barre.p", ("a", r.Wa), ("b", r.Wb)), "t-legende", "ec-pq-barre-t");
            Sp(bas);
            B(bas, T("onglet.tac"), () => Regie.Ouvrir("tac"), "btn", "g").style.marginRight = 12;
            return B(bas, T("u.pq.continuer") + "  →", Continuer, "go");
        }

        /// <summary>Les 3 raisons d'une manche (pqHtml), aussi montrées après chaque manche regardée en direct.</summary>
        /// <param name="court">passe 12 (jury 11, n° 54) : le constat seul (deux lignes), le conseil en infobulle : le tableau des
        /// joueurs du panneau de fin de manche remonte au-dessus du pli.</param>
        internal static void Raisons(VisualElement c, Manche g, System.Collections.Generic.List<Evenement> evs, Coeur.Moteur.Tactique tac, string enTete = null, bool court = false)
        {
            bool gagne = g.Sc[0] > g.Sc[1];
            var ras = Pourquoi.Raisons(g, evs).ToList();
            if (enTete != null) ras = ras.OrderBy(ra => ra.F.K == enTete ? 0 : 1).ToList(); // tri stable : le reste garde son ordre
            foreach (var ra in ras)
            {
                var l = El(c, "ligne-haut", "pq-r", ra.Bon ? "bon" : "mal");
                l.Add(new IconePq(ra.F.Icone, ra.Bon));
                var tx = El(l, "col"); tx.style.flexShrink = 1; tx.style.flexGrow = 1; tx.style.marginLeft = 12;
                if (ra.Bon != gagne) L(tx, (ra.Bon ? T("u.pq.positif") : T("u.pq.corriger")).ToUpperInvariant(), "pq-k", ra.Bon ? "good" : "bad");
                if (court) { L(tx, Texte(ra, tac, true), "petit", "rx-txt"); l.tooltip = Texte(ra, tac); }
                else L(tx, Texte(ra, tac), "petit", "rx-txt");
            }
        }

        /// <summary>Les décisions prises en direct (P15), une ligne chacune : « Votre temps mort à 1-2 a renversé la manche ».</summary>
        internal static void Decisions(VisualElement c, System.Collections.Generic.IEnumerable<DecisionDirect> ds, bool manche)
        {
            foreach (var x in ds)
            {
                var l = El(c, "ligne-haut", "dx-bl", x.Type == "tm" || x.Type == "mc" ? (x.Gagnee ? "g" : "p") : "n");
                if (manche) L(l, T("u.dx.manche", ("n", x.Manche)).ToUpperInvariant(), "tiny", "dx-bl-m");
                var col = El(l, "col"); col.style.flexGrow = 1; col.style.flexShrink = 1;
                L(col, Phrase(x), "petit", "rx-txt");
                if ((x.Type == "tm" || x.Type == "mc") && x.Finie) L(col, T("u.dx.phrase.n", ("p", x.Pour), ("c", x.Contre)), "tiny", "mute");
            }
        }

        /// <summary>Le texte d'une décision (clés u.dx.*).</summary>
        internal static string Phrase(DecisionDirect x)
        {
            string nom = x.Nom ?? "";
            switch (x.Type)
            {
                case "tm":
                    {
                        string q = T("u.dx.q.tm", ("c", T("u.dx.ch." + x.Choix).ToLowerInvariant()));
                        return x.Finie ? T("u.dx.phrase", ("q", q), ("a", x.A), ("b", x.B), ("v", T("u.dx.v." + x.Verdict))) : q;
                    }
                case "mc":
                    {
                        string q = T("u.dx.q.mc", ("c", T("u.dx.ch." + x.Choix, ("j", nom))));
                        return x.Finie ? T("u.dx.phrase", ("q", q), ("a", x.A), ("b", x.B), ("v", T("u.dx.v." + x.Verdict))) : q;
                    }
                case "rec":
                    return T("u.dx.phrase.j", ("q", T("u.dx.q.rec", ("j", nom))), ("a", x.A), ("b", x.B), ("j", nom), ("r", T("u.dx.rec." + x.Reaction)));
                default:
                    return T("u.dx.phrase.cj", ("q", T("u.dx.q.cj", ("j", nom), ("c", T("u.dx.cons." + x.Choix + ".l")))), ("a", x.A), ("b", x.B), ("r", T("u.dx.cons.r." + x.Reaction)));
            }
        }

        /// <summary>Passe 8 (jury 7, défaut 2) : écusson et filet de la couleur du club, nom, niveau, puis la couleur de camp jouée
        /// (EN BLEU / EN ORANGE) : les barres bleues et orange du dessous se lisent sans hésiter.</summary>
        static void Camp(VisualElement p, Equipe t, string niveau, int camp)
        {
            var c = El(p, "col", "pq-camp");
            EcC.Marque(c, t, camp, 60);
            L(c, t.Name, "titre-2", "pq-centre").style.marginTop = 6;
            var ln = El(c, "ligne", "ec-pq-camp-l");
            L(ln, T("bur.niveau", ("n", niveau)), "tiny", "pq-centre");
            EcC.PuceCamp(ln, camp).style.marginLeft = 10;
        }

        static string Pl(int n) => n > 1 ? "s" : "";
        static string Se(int n) => n == 1 ? "" : "s";
        static (string, object)[] Nb(string k, int n, params (string, object)[] autres) =>
            new (string, object)[] { (k, n), ("s", Pl(n)), ("se", Se(n)) }.Concat(autres).ToArray();

        /// <summary>Le texte d'une raison : le constat (pour ou contre), puis le conseil de tactique quand c'est contre vous.</summary>
        static string Texte(Raison ra, Coeur.Moteur.Tactique tac, bool constatSeul = false)
        {
            var f = ra.F; int a = (int)f.N["a"], b = (int)f.N["b"];
            string k = "u.pq." + f.K + ".";
            if (ra.Bon)
                switch (f.K)
                {
                    case "rot": case "ctr": return T(k + "pour", Nb("n", a));
                    case "dem": return T(k + "pour", ("a", (int)f.N["da"]), ("b", (int)f.N["db"]), ("x", a > 0 ? T(k + "pour.x", Nb("n", a)) : ""));
                    case "eng": return T(k + "pour", ("ka", (int)f.N["ka"]), ("kb", (int)f.N["kb"]), ("x", a > 0 ? T(k + "pour.x", Nb("n", a)) : ""));
                    case "fin": return T(k + "pour", Nb("n", a, ("m", b)));
                    case "pos": return T(k + "pour", ("n", a));
                    default: return T(k + "pour", ("a", a), ("b", b));
                }
            string constat, conseil;
            switch (f.K)
            {
                case "rot": constat = T(k + "contre", Nb("n", b)); conseil = tac.Boost == 2 ? "c.voleur" : "c"; break;
                case "ctr": constat = T(k + "contre", Nb("n", b)); conseil = tac.Press == 2 || tac.Tempo == 2 ? "c.haut" : "c"; break;
                case "dem":
                    int np = (int)f.N["np"];
                    constat = T(k + "contre", ("a", (int)f.N["da"]), ("b", (int)f.N["db"]), ("x", b > 0 ? T(k + "contre.x", Nb("n", b, ("m", np - 1), ("p", np))) : ""));
                    conseil = tac.Demo == 0 ? "c.jamais" : "c"; break;
                case "bst": constat = T(k + "contre", ("a", a), ("b", b)); conseil = tac.Boost == 2 ? "c.voleur" : tac.Boost == 0 ? "c.econome" : "c"; break;
                case "due": constat = T(k + "contre", ("a", a), ("b", b)); conseil = tac.Press == 0 ? "c.basse" : "c"; break;
                case "eng":
                    constat = T(k + "contre", ("ka", (int)f.N["ka"]), ("kb", (int)f.N["kb"]), ("x", b > 0 ? T(k + "contre.x", Nb("n", b)) : ""));
                    conseil = tac.Kick == "std" || tac.Kick == "classic" ? "c.std" : "c"; break;
                case "fin": constat = T(k + "contre", Nb("n", b, ("m", a))); conseil = tac.Style == "long" ? "c.long" : "c"; break;
                default: constat = T(k + "contre", ("n", b)); conseil = tac.Tempo == 2 ? "c.rapide" : "c"; break;
            }
            return constatSeul ? constat : constat + " " + T(k + conseil);
        }
    }

    /// <summary>Pictogramme d'une raison, dessiné (rotation, contre, cible, boost, duel, engagement, tactique) dans une pastille verte ou rouge.</summary>
    public sealed class IconePq : VisualElement
    {
        readonly string k; readonly Color c;
        public IconePq(string icone, bool bon)
        {
            k = icone; c = bon ? new Color32(0x2f, 0xd1, 0x7c, 0xff) : new Color32(0xff, 0x4d, 0x6a, 0xff);
            AddToClassList("pq-i");
            style.backgroundColor = Dessin.A(c, .14f);
            style.borderTopColor = style.borderBottomColor = style.borderLeftColor = style.borderRightColor = Dessin.A(c, .45f);
            generateVisualContent += Dessiner;
        }

        void Dessiner(MeshGenerationContext mgc)
        {
            var p = mgc.painter2D; float s = contentRect.width / 24f;
            Vector2 P(float x, float y) => new Vector2(x * s, y * s);
            p.strokeColor = c; p.fillColor = c; p.lineWidth = 1.8f * s; p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round;
            void Ligne(params Vector2[] pts) { p.BeginPath(); p.MoveTo(pts[0]); for (int i = 1; i < pts.Length; i++) p.LineTo(pts[i]); p.Stroke(); }
            void Rond(float x, float y, float r, bool plein) { p.BeginPath(); p.Arc(P(x, y), r * s, 0, 360); if (plein) p.Fill(); else p.Stroke(); }
            switch (k)
            {
                case "swap": Ligne(P(6, 9), P(18, 9)); Ligne(P(15, 6), P(18, 9), P(15, 12)); Ligne(P(18, 15), P(6, 15)); Ligne(P(9, 12), P(6, 15), P(9, 18)); break;
                case "arrow": Ligne(P(5, 18), P(19, 6)); Ligne(P(11, 6), P(19, 6), P(19, 14)); break;
                case "target": Rond(12, 12, 7.5f, false); Rond(12, 12, 3.5f, false); Rond(12, 12, 1.2f, true); break;
                case "bolt": p.BeginPath(); p.MoveTo(P(13, 3)); p.LineTo(P(6, 13.5f)); p.LineTo(P(11.5f, 13.5f)); p.LineTo(P(10.5f, 21)); p.LineTo(P(18, 10.5f)); p.LineTo(P(12.5f, 10.5f)); p.ClosePath(); p.Fill(); break;
                case "squad": Rond(9, 9, 3, false); Rond(16, 10, 2.5f, false); Ligne(P(3.5f, 19), P(4, 17), P(6, 15), P(12, 15), P(14, 17), P(14.5f, 19)); Ligne(P(15.5f, 14.5f), P(18.5f, 14.5f), P(20.5f, 17), P(20.5f, 18.5f)); break;
                case "play": p.BeginPath(); p.MoveTo(P(8, 5.5f)); p.LineTo(P(19, 12)); p.LineTo(P(8, 18.5f)); p.ClosePath(); p.Fill(); break;
                default: Rond(7, 7, 2.2f, false); Rond(17, 17, 2.2f, false); Ligne(P(16, 6), P(19, 9)); Ligne(P(19, 6), P(16, 9)); Ligne(P(5, 16), P(8, 19)); Ligne(P(8, 16), P(5, 19)); Ligne(P(9, 9), P(15, 15)); break;
            }
        }
    }
}
