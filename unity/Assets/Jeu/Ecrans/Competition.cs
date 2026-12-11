using System;
using System.Collections.Generic;
using System.Linq;
using Kickdrive.Coeur.Carriere;
using Kickdrive.Coeur.Commun;
using Kickdrive.Coeur.Moteur;
using UnityEngine;
using UnityEngine.UIElements;
using static Kickdrive.Ecrans.Ui;

namespace Kickdrive.Ecrans
{
    /// <summary>Rubrique Saison : tournoi (tableau), classement, calendrier, résultats et monde (vComp, vWorld du navigateur).</summary>
    public sealed class Competition : Ecran
    {
        /// <summary>Vue (UI.cv ou monde), région du monde (UI.wreg) et équipe sélectionnée (UI.wSel).</summary>
        public static string Vue = "tournoi", Region, WSel;
        /// <summary>Classement du circuit : points du split (vrai) ou de la saison (faux) ; null = selon la phase.</summary>
        public static bool? ClSplit;
        static readonly string[] VUES = { "tournoi", "classement", "calendrier", "top10", "palmares", "resultats", "monde" };
        static readonly Color Violet = new Color32(0xb0, 0x7c, 0xff, 0xff);

        public override VisualElement Construire()
        {
            var j = Jeu.I; var C = j.C; var S = C.S; var u = C.U();
            var racine = El("col", "bureau", "ec-cx-ecran"); // passe 26 : classe racine propre (règles USS préfixées)
            Regie.Entete(racine, C, u, "comp");
            var ec = new ScrollView { verticalScrollerVisibility = ScrollerVisibility.Hidden, horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            ec.AddToClassList("ecran"); racine.Add(ec);

            var ph = El(ec, "ligne"); ph.style.marginBottom = 8;
            var pt = El(ph, "col"); pt.style.flexGrow = 1; pt.style.flexShrink = 1;
            // passe 21 (mise en page 1280×720 dédiée) : la ligne de contexte passe en infobulle du titre en fenêtre basse
            string ctxCx = Vue == "monde" ? T("sai.monde.d") : T("sai.saison", ("n", S.Season)) + " · " + (Carriere.Reg(u.Region)?.Nom ?? u.Region);
            L(pt, T(Vue == "monde" ? "onglet.world" : "onglet.comp"), "titre").tooltip = ctxCx;
            L(pt, ctxCx, "t-legende", "ec-aide-720");
            // passe interface 6 (jury 5, D7) : un seul composant d'onglets, et plus de doublon « Monde » (c'est déjà un sous-onglet
            // de la barre Saison : la vue monde n'a donc pas d'onglets ici)
            if (Vue != "monde")
            {
                var vues = VUES.Where(k => k != "monde").ToList();
                Composants.Onglets(ec, "cx.vue", vues.Select(k => k == "top10" || k == "palmares" ? T("u.cir.cv." + k) : T("sai.cv." + k)).ToList(),
                    vues.IndexOf(Vue), i => { Vue = vues[i]; j.Afficher(new Competition(), false); });
            }

            if (Vue == "classement") Classement(ec, C, u);
            else if (Vue == "calendrier") Calendrier(ec, C);
            else if (Vue == "top10") Top10(ec, C);
            else if (Vue == "palmares") Palmares(ec, C);
            else if (Vue == "resultats") Resultats(ec, S);
            else if (Vue == "monde") Monde(ec, C, u);
            else Tournoi(ec, C, u);
            // sans souris : on commence sur le sous-onglet actif (gauche/droite pour changer de vue, #385)
            racine.schedule.Execute(() => NavManette.SousOngletActif(racine)?.Focus()).StartingIn(50);
            Regie.Cascade(racine);
            return racine;
        }

        /* ---------- tournoi ---------- */
        void Tournoi(VisualElement ec, Carriere C, Equipe u)
        {
            var j = Jeu.I; var S = C.S; var e = S.Event;
            if (e != null)
            {
                var m = C.UserMatch();
                var c = El(ec, "carte", "cx-tour");
                // passe 19 (« pour 10 » : héros visuel sur chaque écran de gestion) : pendant un tournoi, l'écran n'avait qu'un titre de
                // carte au-dessus du tableau. Bandeau aux couleurs du club : tour en cours et format, nom de l'épreuve en grand,
                // l'adversaire (écusson, niveau public, EcC.Niveau) et les actions du match
                var t = El(c, "ligne", "ec-cx-th");
                t.Add(new FondBandeau(u.Col[0], u.Col.Length > 1 ? u.Col[1] : null, .55f));
                var thg = El(t, "col", "ec-cx-th-g");
                var br = e.Br;
                int ir = m != null ? br.Rounds.FindIndex(r => r.Contains(m)) : -1;
                if (ir < 0) ir = Math.Max(0, br.Rounds.Count - 1);
                var noms = new[] { "huit", "quarts", "demies", "finale" }.Select(k => T("sai.tour." + k)).Skip(Math.Max(0, 4 - br.R)).ToArray();
                L(thg, (T("u.ec.cx.th.s") + (ir < noms.Length ? " · " + noms[ir] : "") + " · BO" + Carriere.BoFor(br, ir)).ToUpperInvariant(), "b-surtitre");
                L(thg, Regie.Epreuve(e.Name) + (e.Lan ? " · LAN" : ""), "t-ecran", "ec-cx-th-n");
                VisualElement act;
                if (m != null)
                {
                    var o = C.Team(m.A == S.User ? m.B : m.A);
                    var ad = El(t, "ligne", "ec-cx-th-adv");
                    ad.Add(new Ecusson(o.Col[0], o.Col.Length > 1 ? o.Col[1] : null, o.Short, 40));
                    var at = El(ad, "col", "ec-cx-th-adv-t");
                    L(at, o.Name, "t-corps", "t-fort");
                    L(at, T("u.ec.cx.th.adv"), "t-legende", "mute");
                    Composants.PastilleNote(ad, EcC.Niveau(C, o)).tooltip = T("u.ec.cx.niv.d");
                    ad.tooltip = T("sai.jouercontre", ("e", o.Name));
                    act = El(t, "ligne", "ec-cx-th-act");
                    B(act, T("u.ra.bouton"), () => j.Afficher(new RapportAdversaire(() => new Competition(), "comp")), "btn", "g", "s").style.marginRight = 8;
                    B(act, T("u.bur.simuler"), () => j.AvancerPuis(() => new Competition()), "btn", "g", "s").style.marginRight = 8;
                    B(act, T("u.md.jouer") + "  →", () => j.Afficher(new MatchDirect()), "go", "s");
                }
                else
                {
                    L(thg, T("u.ec.cx.th.sans"), "t-legende", "ec-cx-th-sans");
                    act = El(t, "ligne", "ec-cx-th-act");
                    B(act, T("sai.simuler"), () => { j.Avancer(); j.Afficher(new Competition(), false); }, "btn");
                }
                Tableau(c, C, e.Br, m);
                return;
            }
            var n = Bureau.NextInfo(S);
            var h = El(ec, "carte", "cx-next");
            // passe 10 (jury 9, transversal n° 4) : les barres obliques traversaient les cases de forme (sans texte, donc pas vues
            // comme obstacle) : elles se posent dans le vide du milieu du héros, entre les enjeux et la forme
            h.Add(new FondBandeau(u.Col[0], u.Col[1], .6f));
            // passe 12 (jury 11, n° 1) : « Open 1 » passait sur deux lignes et son « 1 » recouvrait « Dans 1 semaine » (largeur en %
            // mal mesurée, sous-titre posé sur une ligne de hauteur fausse). Le héros devient une rangée en flux : bloc titre à largeur
            // réservée (titre sur UNE ligne, taille réduite pour un nom long), enjeux au centre, forme à droite ; plus rien en absolu
            var hr = El(h, "ligne-haut", "ec-cx-hrow");
            var hg = El(hr, "col", "ec-cx-hg");
            L(hg, T("sai.prochaine").ToUpperInvariant(), "b-surtitre");
            // passe 10 (jury 9, n° 51) : le nom officiel de l'épreuve, le même que la frise du parcours (« Major de printemps », pas « Major 1 »)
            string nomEp = n != null ? NomOfficiel(n.Value.i) : T("bur.finsaison");
            var tg = L(hg, nomEp, "b-geant", "ec-cx-titre"); if (nomEp.Length > 9) tg.AddToClassList("long");
            L(hg, n == null ? T("sai.terminee") : n.Value.w == S.Week ? T("sai.cettesemaine") : T(n.Value.w - S.Week > 1 ? "sai.dans.n" : "sai.dans.1", ("n", n.Value.w - S.Week), ("s", n.Value.w + 1)), "mute");
            // passe 9 (jury 8, n° 73) : 1 000 px de vide entre « Open 1 » et la forme : ce que l'épreuve rapporte au vainqueur (points
            // du circuit et prime, tables du cœur PTS et PRIZE), au centre du héros
            if (n != null && n.Value.i.Ev != null && Carriere.PRIZE.ContainsKey(n.Value.i.Ev))
            {
                string ev = n.Value.i.Ev;
                var enj = El(hr, "ligne", "ec-cx-enjeux");
                void Enjeu(string v, string l, string tip) { var k = El(enj, "col", "ec-cx-enjeu"); L(k, v, "t-titre", "t-num"); L(k, l, "t-legende", "mute"); k.tooltip = tip; }
                double pts = Carriere.PTS.TryGetValue(ev, out var pp) ? pp[0] : 0;
                Enjeu(pts > 0 ? T("u.ec.cx.pts", ("n", pts)) : T("u.ec.cx.pts0"), T("u.ec.cx.pts.l"), T("u.ec.cx.pts.d"));
                Enjeu(T("u.ec.cx.prime", ("v", Carriere.Keur(Carriere.PRIZE[ev][0]))), T("u.ec.cx.prime.l"), T("u.ec.cx.prime.d", ("v", Carriere.Keur(Carriere.PRIZE[ev][Carriere.PRIZE[ev].Length - 1]))));
                // passe 10 (jury 9, n° 52) : 330 px vides dans le héros : le favori de la région (même règle qu'au Bureau : niveau
                // public, EcC.Niveau), l'adversaire à surveiller dans l'épreuve
                // passe 11 (jury 10, n° 21) : le favori devient la troisième pastille de la même ligne, trois pastilles de même largeur
                var fav = S.Teams.Valeurs().Where(t => t.Region == u.Region && t.Id != u.Id).OrderByDescending(t => EcC.Niveau(C, t)).FirstOrDefault();
                if (fav != null)
                {
                    var k = El(enj, "col", "ec-cx-enjeu", "ec-cx-enjeu-fav");
                    var fb = El(k, "ligne", "ec-cx-fav-l");
                    fb.Add(new Ecusson(fav.Col[0], fav.Col.Length > 1 ? fav.Col[1] : null, "", 22));
                    // passe 12 (jury 11, n° 2) : « Vortex C… » : nom en entier (pastille à largeur auto), jamais d'ellipse
                    L(fb, fav.Name, "t-corps", "t-fort", "ec-cx-fav-n");
                    Composants.PastilleNote(fb, EcC.Niveau(C, fav));
                    L(k, T("u.ec.cx.fav.l"), "t-legende", "mute");
                    k.tooltip = T("u.ec.cx.niv.d");
                }
            }
            // passe AAA 2 : l'écran ne s'arrête plus à cette carte (70 % de vide) : forme, parcours de la saison, classement, rivaux
            var fz = El(hr, "col", "cx-forme");
            L(fz, T("bur.forme").ToUpperInvariant(), "tiny");
            var fl = El(fz, "ligne"); fl.style.alignItems = Align.Center; fl.style.marginTop = 6;
            // passe 9 (jury 8, transversal n° 4) : UN composant de forme dans tout le jeu, celui du Bureau : cases carrées V / D
            // (classe commune .forme/.fm), cases vides contournées avant le premier match ; plus de ronds ni de barres ici
            var fm = El(fl, "forme"); fm.style.marginTop = 0;
            var lf = (S.Form ?? new List<string>()).Take(5).ToList();
            foreach (var r in lf) L(fm, r, "fm", r == "V" ? "v" : "d").tooltip = T(r == "V" ? "u.ec.cx.fm.v" : "u.ec.cx.fm.d");
            // passe 11 (jury 10, n° 22) : case à venir pleine (--s3) avec un tiret, lisible sur le fond orangé du héros
            for (int i = lf.Count; i < 5; i++) L(fm, "–", "fm", "ec-fm-vide").tooltip = T("u.ec.cx.forme0");
            L(fl, lf.Count > 0 ? Bilan(S.Form) : T("u.ec.cx.forme0"), lf.Count > 0 ? "t-corps" : "t-legende", lf.Count > 0 ? "t-fort" : "mute").style.marginLeft = 10;
            Parcours(ec, C);
            // passe 18 (jury 17, n° 6) : ~80 px vides sous les rivaux : les deux cartes ont la même hauteur (rangée étirée) et
            // préparent quelques lignes de plus (« ec-cx-opt ») ; celles qui passeraient sous le pli sont retirées (RemplirAuPli) :
            // la rangée finit sur une ligne entière juste au-dessus du fondu, sans vide ni ligne coupée
            var g2 = El(ec, "ligne-haut", "ec-cx-g2"); g2.style.marginTop = 16;
            MiniClassement(El(g2, "carte", "cx-g2"), C, u);
            Rivaux(El(g2, "carte", "cx-d1"), C, u);
            if (ec is ScrollView sv) RemplirAuPli(sv, g2);
            if (S.LastEvent != null)
            {
                var c = El(ec, "carte"); c.style.marginTop = 16;
                Regie.Titre(c, T("sai.dernier", ("e", Regie.Epreuve(S.LastEvent.Name))));
                Tableau(c, C, S.LastEvent.Br, null);
            }
        }

        /// <summary>Nom officiel d'une épreuve du calendrier (celui du cœur au lancement : Carriere.NOM_MAJOR1…), traduit.</summary>
        static string NomOfficiel(Semaine i) =>
            i.Ev == "major" ? Regie.Epreuve(i.N == 1 ? Carriere.NOM_MAJOR1 : Carriere.NOM_MAJOR2) : i.Ev == "worlds" ? Regie.Epreuve(Carriere.NOM_MONDIAL) : Regie.Semaine(i.L);

        static string Bilan(List<string> forme)
        {
            var l = forme.Take(5).ToList();
            return T("u.cx.bilan", ("v", l.Count(x => x == "V")), ("d", l.Count(x => x != "V")));
        }

        /// <summary>
        /// Parcours de la saison en frise : chaque épreuve du calendrier est un jalon sur une ligne (passées éteintes avec votre place,
        /// la prochaine à la couleur du club, LAN marquées d'un losange). Un clic ouvre le calendrier.
        /// </summary>
        static void Parcours(VisualElement ec, Carriere C)
        {
            var S = C.S;
            var ets = C.CalendrierSaison().Where(x => x.Ev != null).ToList();
            if (ets.Count == 0) return;
            var c = El(ec, "carte", "cx-frise"); c.style.marginTop = 16;
            var t = Regie.Titre(c, T("u.cx.parcours"));
            B(t, T("u.cx.calendrier") + "  →", () => { Vue = "calendrier"; Jeu.I.Afficher(new Competition(), false); }, "lien");
            var piste = El(c, "cx-piste");
            var ligne = El(piste, "cx-piste-l"); // trait continu derrière les jalons, du centre du premier au centre du dernier
            ligne.style.left = ligne.style.right = Length.Percent(50f / ets.Count);
            var faite = El(ligne, "cx-piste-f");
            int iProchain = ets.FindIndex(x => !x.Passee);
            EcC.Remplir(faite, iProchain < 0 ? 100 : ets.Count <= 1 ? 0 : 100f * iProchain / (ets.Count - 1), 80); // passe 26 : le parcours fait se remplit
            var rang = El(piste, "cx-jalons");
            for (int i = 0; i < ets.Count; i++)
            {
                var x = ets[i];
                var j = El(rang, "cx-jalon");
                // passe 26 (jury 25, n° 4 : frise serrée en 1280×720) : un jalon sur deux a son nom un cran plus bas (EcransC.uss,
                // .panneau-etroit) : deux noms voisins ne sont jamais sur la même ligne ; semaine aussi en infobulle
                if (i % 2 == 1) j.AddToClassList("ec-cx-impair");
                j.tooltip = T(x.NomCle, ("n", x.N)) + " · " + T("sai.semaine", ("n", x.Semaine + 1));
                if (x.Passee) j.AddToClassList("passe"); if (i == iProchain) j.AddToClassList("on"); if (x.Lan) j.AddToClassList("lan");
                if (x.Ev == "major" || x.Ev == "worlds") j.AddToClassList("gros");
                var mien = x.Passee ? S.Hist.FirstOrDefault(r => r.S == S.Season && r.Name == x.Nom) : null;
                L(j, mien != null ? Place(mien.Place) : x.Passee ? "–" : i == iProchain ? "▶" : "", "cx-jalon-p", mien != null && mien.Place == 1 ? "or" : "");
                El(j, "cx-point");
                // passe 23 (jury 22, n° 3) : en 1280×720 (panneau-etroit) « Major de printemps » touchait « Open 4 » et les semaines
                // étaient masquées : forme courte du nom (« Major print. ») et de la semaine (« Sem. 9 ») ; les deux formes sont posées,
                // l'USS choisit (EcransC.uss, .panneau-etroit) : aucune étiquette plus large que l'écart entre deux jalons
                string nomL = T(x.NomCle, ("n", x.N));
                string cleC = x.Ev == "worlds" ? "u.ec.cx.court.mondial" : x.Ev == "major" ? "u.ec.cx.court.major" + (x.N == 2 ? "2" : "1") : null;
                // passe 27 (jury 26 : semaines absentes sous la frise en 1280×720) : la semaine courte (« S8 », grise) revient pour CHAQUE
                // jalon du panneau étroit, en quinconce avec le nom : jalon pair = nom puis semaine, impair = semaine puis nom (le nom
                // reste un cran plus bas, la semaine prend la place vide au-dessus). Même hauteur de frise, aucune largeur réduite
                Label sc = null;
                if (i % 2 == 1) sc = L(j, T("u.ec.cx.sem.c", ("n", x.Semaine + 1)), "ec-cx-js-c");
                L(j, nomL, "cx-jalon-n", cleC != null ? "ec-cx-jn-l" : "");
                if (cleC != null) L(j, T(cleC), "cx-jalon-n", "ec-cx-jn-c").tooltip = nomL;
                L(j, T("sai.semaine", ("n", x.Semaine + 1)), "cx-jalon-s");
                if (sc == null) L(j, T("u.ec.cx.sem.c", ("n", x.Semaine + 1)), "ec-cx-js-c");
            }
        }

        static string Place(int p) => p == 1 ? T("u.cx.place1") : T("u.cx.place", ("n", p));

        /// <summary>Classement du circuit de la région, en court : le haut, la ligne de qualification, votre club.</summary>
        static void MiniClassement(VisualElement c, Carriere C, Equipe u)
        {
            var S = C.S; bool split = ClSplit ?? S.Week < 17;
            var t = Regie.Titre(c, T("u.cir.cl.titre", ("r", Carriere.Reg(u.Region)?.Nom ?? u.Region)));
            B(t, T("u.cx.complet") + "  →", () => { Vue = "classement"; Jeu.I.Afficher(new Competition(), false); }, "lien");
            var ls = C.ClassementCircuit(u.Region, split);
            if (ls.Count == 0) { Composants.EtatVide(c, "comp", T("u.ec.cx.vide")); return; }
            int q = ls.Count(x => x.Qualifie);
            var moi = ls.FirstOrDefault(x => x.EstJoueur);
            // passe 15 (jury 13, n° 1 et 13) : classement coupé par le fondu : les 5 premiers et vous, chaque ligne « ds-pli » (pli propre)
            var vus = ls.Take(8).ToList();
            if (moi != null && !vus.Contains(moi)) vus.Add(moi);
            double max = Math.Max(1, ls.Max(x => split ? x.PtsSplit : x.PtsCircuit));
            // jury 4 : en début de saison, six barres vides et des « 0 » faisaient un écran mort : sans aucun point, pas de barres,
            // une phrase dit quand le classement prendra forme
            bool vide = ls.All(x => (split ? x.PtsSplit : x.PtsCircuit) <= 0);
            if (vide)
            {
                // jury 5 : un classement « 1 à 5 » à 0 point est un ordre arbitraire. Sans points : favoris rangés par réputation,
                // sans numéro de rang, la réputation en colonne, et la phrase qui dit quand le vrai classement commence
                var nx = Bureau.NextInfo(S);
                // passe 16 (jury 15, n° 9) : le 5e favori passait sous le pli : la phrase « aucun point », le surtitre « Favoris » et la
                // légende du bas deviennent UNE ligne au-dessus de la liste (deux lignes de moins)
                L(c, nx != null ? T("u.ec.cx.fav.zero", ("e", NomOfficiel(nx.Value.i)), ("s", nx.Value.w + 1)) : T("u.ec.cx.fav.zero.c"), "t-legende", "cx-zero").tooltip = T("u.ec.cx.niv");
                // passe 8 (jury 7, n° 96-97) : les favoris sont rangés par NIVEAU D'ÉQUIPE, la même mesure (C.M.TeamOvr) que le
                // classement par niveau du Bureau : un club a le même chiffre sur les deux écrans. Barre sur une échelle de 0 à 100.
                int Niv(LigneCircuit x) { var t = C.Team(x.Equipe); return t == null ? 0 : EcC.Niveau(C, t); } // passe 10 : niveau public (EcC.Niveau)
                var fav = ls.OrderByDescending(Niv).ToList();
                vus = fav.Take(8).ToList();
                if (moi != null && !vus.Contains(moi)) vus.Add(moi);
                foreach (var x in vus)
                {
                    var tm = C.Team(x.Equipe); int nv = Niv(x);
                    var l = El(c, "ligne", "cx-mcl", "ds-pli"); if (x.EstJoueur) l.AddToClassList("me");
                    if (!x.EstJoueur && fav.IndexOf(x) >= 4) l.AddToClassList("ec-cx-opt");
                    // passe 10 (jury 9, n° 34) : rang écrit comme au Bureau (« 1er, 2e, 2e » : ex-aequo au même rang, Bureau.RangNiveau)
                    L(l, tm != null ? Bureau.Place(Bureau.RangNiveau(C, tm).rang) : (fav.IndexOf(x) + 1).ToString(), "gras", "cx-mcl-r", "mute").tooltip = T("u.ec.cx.rangniv");
                    if (tm != null) l.Add(new Ecusson(tm.Col[0], tm.Col[1], tm.Short, 22));
                    // passe 25 : nom en entier (retour à la ligne permis), jamais d'ellipse sur un nom de club
                    var nm = L(l, x.Nom, "t-corps", "gras", "ec-cx-mcl-n"); nm.style.marginLeft = 8; nm.style.flexGrow = 1; nm.style.flexShrink = 1;
                    if (x.EstJoueur) L(l, T("u.bur.vous"), "tag", "on").style.marginLeft = 6;
                    var rb = El(l, "cx-mcl-b", "ec-cx-rep"); var rf = El(rb, "cx-mcl-bf"); EcC.Remplir(rf, Mathf.Clamp(nv, 0, 100), 30 * Math.Min(5, vus.IndexOf(x)));
                    var pn = Composants.PastilleNote(l, nv); pn.AddToClassList("ec-cx-niv"); pn.tooltip = T("u.ec.cx.niv.d");
                }
                return;
            }
            LigneCircuit avant = null;
            foreach (var x in vus)
            {
                if (avant != null && x.Rang > avant.Rang + 1) L(c, "···", "tiny", "mute").style.unityTextAlign = TextAnchor.MiddleCenter;
                var tm = C.Team(x.Equipe);
                var l = El(c, "ligne", "cx-mcl", "ds-pli"); if (x.EstJoueur) l.AddToClassList("me"); if (x.Qualifie) l.AddToClassList("qualif");
                if (!x.EstJoueur && x.Rang > 5) l.AddToClassList("ec-cx-opt");
                L(l, x.Rang.ToString(), "gras", "cx-mcl-r");
                if (tm != null) l.Add(new Ecusson(tm.Col[0], tm.Col[1], tm.Short, 22));
                // passe 25 : plus de nom rogné à 190 px : il prend la place libre et passe à la ligne s'il le faut
                var nm = L(l, x.Nom, "petit", "gras", "ec-cx-mcl-n"); nm.style.marginLeft = 8; nm.style.width = 190; nm.style.flexShrink = 1;
                if (x.EstJoueur) L(l, T("u.bur.vous"), "tag", "on").style.marginLeft = 6;
                double pts = split ? x.PtsSplit : x.PtsCircuit;
                if (vide) { Sp(l); L(l, "—", "petit", "cx-mcl-v", "rx-inconnu"); }
                else
                {
                    var bar = El(l, "cx-mcl-b"); var f = El(bar, "cx-mcl-bf"); EcC.Remplir(f, (float)(100 * pts / max), 30 * Math.Min(5, vus.IndexOf(x))); // passe 26 : les barres se remplissent
                    L(l, Math.Round(pts).ToString(), "petit", "cx-mcl-v");
                }
                if (x.Rang == q && q < ls.Count) { var ql = El(c, "ligne", "cx-qline"); El(ql, "cx-qline-t"); L(ql, T("circuit.cl.ligne", ("n", q)).ToUpperInvariant(), "cx-qline-l"); El(ql, "cx-qline-t"); }
                avant = x;
            }
        }

        /// <summary>
        /// Passe 18 (jury 17, n° 6) : la rangée classement / rivaux finit au pli. La place disponible est la hauteur visible de la page
        /// (moins la bande du fondu, 56 px) sous la rangée ; dans chaque carte, les lignes facultatives (« ec-cx-opt ») qui la feraient
        /// dépasser sont retirées, de la dernière vers la première (avec la ligne de qualification qui les suit) ; elles reviennent une à
        /// une si la place grandit (densité). Page défilée ou trop basse (720p serré) : rien ne change. Passe 20 : la carte des rivaux
        /// peut toujours tenir (un seul rival obligatoire) et ses lignes se partagent le reste jusqu'au bas de sa voisine (EcransC.uss).
        /// </summary>
        static void RemplirAuPli(ScrollView ec, VisualElement rangee)
        {
            // passe 23 (jury 22, n° 3) : en 1280×720 la place sous la frise restait sous 180 px : rien n'était retiré et la carte des rivaux
            // étirait sa ligne (Redline centré sous le fondu). Seuil abaissé : titre et premier rival entiers suffisent (≈ 110 px)
            const float BANDE = 56, MIN = 104;
            float Y(VisualElement e) { float y = 0; for (var x = e; x != null && x != ec.contentContainer; x = x.hierarchy.parent) y += x.layout.y; return y; }
            // passe 19 (jury 18, n° 6) : les lignes étaient retirées à la PREMIÈRE mise en page, avant que la densité automatique
            // (ds-auto-1/2) resserre le haut de la page : la rangée remontait ensuite, sans rien rendre (vide sous les cartes). Quand la
            // place disponible grandit, les lignes retirées reviennent et le calcul se refait (la place ne dépend pas de ces lignes :
            // pas d'oscillation)
            // lignes retirées, dans l'ordre du retrait, avec leur hauteur (marges et ligne de qualification comprises)
            var retirees = new List<(VisualElement e, VisualElement q, float h)>(); float dispoPrec = float.NaN;
            // passe 20 (jury 19, n° 3) : hauteur NATURELLE (sans l'étirement de la rangée) : une ligne qui s'étire (flex-grow) compte
            // pour son contenu, pas pour la place qu'elle remplit ; la carte = somme de ses enfants visibles
            float Nat(VisualElement k)
            {
                if (!k.ClassListContains("cx-riv") && !k.ClassListContains("ec-cx-duel")) return k.layout.height;
                float h = 0;
                foreach (var z in k.Children()) if (z.resolvedStyle.display != DisplayStyle.None && !float.IsNaN(z.layout.height)) h = Mathf.Max(h, z.layout.height + z.resolvedStyle.marginTop + z.resolvedStyle.marginBottom);
                return h + k.resolvedStyle.paddingTop + k.resolvedStyle.paddingBottom + k.resolvedStyle.borderTopWidth + k.resolvedStyle.borderBottomWidth;
            }
            float Naturelle(VisualElement carte)
            {
                float h = carte.resolvedStyle.paddingTop + carte.resolvedStyle.paddingBottom + carte.resolvedStyle.borderTopWidth + carte.resolvedStyle.borderBottomWidth;
                foreach (var k in carte.Children())
                    if (k.resolvedStyle.display != DisplayStyle.None && k.resolvedStyle.position != Position.Absolute && !float.IsNaN(k.layout.height))
                        h += Nat(k) + k.resolvedStyle.marginTop + k.resolvedStyle.marginBottom;
                return h;
            }
            void Ajuster()
            {
                if (ec.panel == null || ec.scrollOffset.y > 1) return;
                float vh = ec.contentViewport.layout.height;
                if (float.IsNaN(vh) || vh < 200 || float.IsNaN(rangee.layout.y)) return;
                float dispo = vh - BANDE - Y(rangee);
                if (!float.IsNaN(dispoPrec) && dispo > dispoPrec + 4 && retirees.Count > 0)
                {
                    // passe 20 : on rend les lignes une à une (la dernière retirée d'abord) tant qu'elles tiennent, d'après leur hauteur
                    // retenue : plus d'image où la carte dépasse le pli (le pli propre de Densite y repoussait une ligne sous le fondu)
                    dispoPrec = dispo;
                    var place = new Dictionary<VisualElement, float>();
                    foreach (var carte in rangee.Children()) place[carte] = dispo - Naturelle(carte);
                    for (int i = retirees.Count - 1; i >= 0; i--)
                    {
                        var (e, q, h) = retirees[i]; var carte = e.parent;
                        if (carte == null || !place.TryGetValue(carte, out var p) || p < 0) continue;
                        if (h > p + 1) { place[carte] = -1; continue; } // la suite de cette carte reste retirée (ordre gardé)
                        place[carte] = p - h;
                        e.style.display = StyleKeyword.Null; if (q != null) q.style.display = StyleKeyword.Null;
                        retirees.RemoveAt(i);
                    }
                    return;
                }
                dispoPrec = dispo;
                if (dispo < MIN) return;
                foreach (var carte in rangee.Children())
                {
                    float trop = Naturelle(carte) - dispo;
                    if (trop <= 1) continue;
                    // ordre de retrait : les lignes facultatives (« ec-cx-opt », de la dernière à la première), puis le bloc d'écarts
                    // (« ec-cx-opt2 »), puis le 2e rival (« ec-cx-opt3 ») : il reste toujours le titre et la première ligne
                    var opts = new List<VisualElement>();
                    foreach (var cl in new[] { "ec-cx-opt3", "ec-cx-opt2", "ec-cx-opt" })
                        opts.AddRange(carte.Children().Where(k => k.ClassListContains(cl) && k.resolvedStyle.display != DisplayStyle.None));
                    for (int i = opts.Count - 1; i >= 0 && trop > 1; i--)
                    {
                        var o = opts[i];
                        float h = Nat(o) + o.resolvedStyle.marginTop + o.resolvedStyle.marginBottom;
                        int ix = carte.IndexOf(o); VisualElement q = null;
                        if (ix >= 0 && ix + 1 < carte.childCount && carte[ix + 1].ClassListContains("cx-qline") && carte[ix + 1].resolvedStyle.display != DisplayStyle.None)
                        { q = carte[ix + 1]; h += q.layout.height + q.resolvedStyle.marginTop + q.resolvedStyle.marginBottom; q.style.display = DisplayStyle.None; }
                        trop -= h;
                        o.style.display = DisplayStyle.None; retirees.Add((o, q, h));
                    }
                }
            }
            ec.RegisterCallback<GeometryChangedEvent>(_ => Ajuster());
            rangee.RegisterCallback<GeometryChangedEvent>(_ => Ajuster());
        }

        /// <summary>
        /// Les rivaux à surveiller : les clubs juste devant et juste derrière vous au classement de la région, avec leur niveau estimé
        /// (même règle que le Bureau : « ? » tant que vos recruteurs les connaissent mal) et le rapport de l'analyste.
        /// </summary>
        static void Rivaux(VisualElement c, Carriere C, Equipe u)
        {
            var S = C.S; bool split = ClSplit ?? S.Week < 17;
            Regie.Titre(c, T("u.cx.rivaux"));
            var ls = C.ClassementCircuit(u.Region, split);
            int i = ls.FindIndex(x => x.EstJoueur);
            int nous = C.M.TeamOvr(u);
            // passe 17 (jury 16, n° 5) : la carte était à moitié vide (un ou deux rivaux quand vous étiez en tête ou en queue, ordre
            // arbitraire sans aucun point) : toujours QUATRE rivaux. Avec des points : la fenêtre de cinq rangs autour de vous, décalée
            // aux bords du classement ; sans point : les quatre clubs dont le niveau public est le plus proche du vôtre
            var rv = new List<LigneCircuit>();
            bool sansPts = ls.All(y => (split ? y.PtsSplit : y.PtsCircuit) <= 0);
            if (sansPts)
            {
                int Ecart(LigneCircuit x) { var t = C.Team(x.Equipe); return t == null ? int.MaxValue : Math.Abs(EcC.Niveau(C, t) - nous); }
                rv.AddRange(ls.Where(x => !x.EstJoueur && C.Team(x.Equipe) != null).OrderBy(Ecart).Take(6));
            }
            else if (i >= 0)
            {
                // passe 18 : fenêtre de sept rangs (six rivaux), les deux derniers retirés s'ils passent sous le pli
                int deb = Math.Max(0, Math.Min(i - 3, ls.Count - 7));
                for (int k = deb; k < Math.Min(ls.Count, deb + 7); k++) if (k != i) rv.Add(ls[k]);
            }
            else rv.AddRange(ls.Take(6));
            if (rv.Count == 0) { Composants.EtatVide(c, "versus", T("u.ec.cx.riv.vide")); return; } // passe 21 : état vide illustré
            int nr = 0;
            foreach (var x in rv)
            {
                var tm = C.Team(x.Equipe); if (tm == null) continue;
                // passe 15 (jury 13, n° 13) : rivaux coupés par le fondu : écusson de 36, ligne plus basse, « ds-pli » (pli propre)
                var l = El(c, "ligne", "cx-riv", "ds-pli");
                // passe 20 (jury 19, n° 3) : seul le premier rival est obligatoire (le 2e en dernier recours) : la carte peut toujours
                // tenir au-dessus du pli ; avant, quatre lignes obligatoires de ~63 px la faisaient dépasser et le pli propre repoussait
                // la dernière sous le fondu, laissant ~90 px vides
                if (nr == 1) l.AddToClassList("ec-cx-opt3"); else if (nr >= 2) l.AddToClassList("ec-cx-opt");
                nr++;
                l.Add(new Ecusson(tm.Col[0], tm.Col[1], tm.Short, 36));
                // passe 24 (jury 23, n° 1) : en 1280×720 le contexte (« 10e/16 de la région au niveau d'équipe ») recouvrait « de votre
                // niveau » sous le chiffre : bloc nom/contexte qui rétrécit et coupe ce qui dépasse (ec-cx-riv-n), contexte sur sa
                // propre ligne avec retour à la ligne (ec-cx-riv-ctx), colonne du chiffre fixe (ec-cx-riv-nv) : aucun recouvrement
                var n = El(l, "col", "ec-cx-riv-n"); n.style.flexGrow = 1; n.style.flexShrink = 1; n.style.marginLeft = 12;
                L(n, tm.Name, "gras", "ec-cx-riv-nom");
                // passe 12 (jury 11, n° 5) : « Rang 13 · 0 pts » alors que personne n'a de point : rang sans base, on le tait
                // passe 17 : sans point, « Aucun point avant le premier tournoi » répété quatre fois : le rang au niveau d'équipe dans
                // la région (même mesure que la colonne de gauche, Bureau.RangNiveau)
                L(n, sansPts ? T("u.ec.cx.riv.niv", ("p", Bureau.Place(Bureau.RangNiveau(C, tm).rang, Bureau.RangNiveau(C, tm).total))) : T("u.cx.rang", ("n", x.Rang), ("p", Math.Round(split ? x.PtsSplit : x.PtsCircuit))), "tiny", "ec-cx-riv-ctx");
                // passe 10 (jury 9, n° 2) : niveau public (EcC.Niveau, même chiffre qu'au Bureau et au bilan), l'estimation de vos
                // recruteurs en complément
                int e = EcC.Niveau(C, tm);
                var nv = El(l, "col", "cx-riv-nv", "ec-cx-riv-nv");
                L(nv, e.ToString(), "ovr", Obc(e)); L(nv, e > nous + 2 ? T("u.cx.plusfort") : e < nous - 2 ? T("u.cx.moinsfort") : T("u.cx.egal"), "tiny", "ec-cx-riv-cmp");
                EcC.LigneEstimation(n, C, tm);
            }
            Duel(c, C, u, ls, split, sansPts);
            L(c, T(sansPts ? "u.ec.cx.rivaux.d0" : "u.ec.cx.rivaux.d"), "tiny", "mute", "ec-cx-riv-d", "ec-cx-opt").style.marginTop = 10; // passe 10 : niveau public, estimation en complément
        }

        /// <summary>
        /// Passe 19 (jury 18, n° 6) : ~90 px vides sous les rivaux. Cause : la rangée prend la hauteur de la carte la plus haute ; les
        /// lignes de rivaux (~60 px) sont retirées une à une, donc la carte finit jusqu'à une ligne plus bas que sa voisine (lignes de
        /// ~30 px). Ce bloc occupe une partie de ce reste (passe 20 : il ne s'étire plus, ce sont les lignes de rivaux qui se partagent le reste) avec ce qui compte face aux rivaux : l'écart à la ligne de
        /// qualification et au premier (avec des points), ou votre rang et l'écart au favori au niveau d'équipe (sans point).
        /// Dernier retiré si la place manque (« ec-cx-opt2 », après toutes les lignes facultatives).
        /// </summary>
        static void Duel(VisualElement c, Carriere C, Equipe u, List<LigneCircuit> ls, bool split, bool sansPts)
        {
            var moi = ls.FirstOrDefault(x => x.EstJoueur);
            if (moi == null || ls.Count < 2) return;
            var d = El(c, "ligne", "ec-cx-duel", "ec-cx-opt2", "ds-pli");
            void Case(string v, string cl, string l, string tip)
            {
                var k = El(d, "col", "ec-cx-duel-k");
                L(k, v, "t-titre", "t-num", cl); L(k, l, "t-legende", "mute", "ec-cx-duel-l"); k.tooltip = tip;
            }
            string Sg(double v) => (Math.Abs(v) < 0.5 ? "±" : v < 0 ? "−" : "+") + Math.Abs(Math.Round(v));
            string Cl(double v) => Math.Abs(v) < 0.5 ? "mute" : v < 0 ? "bad" : "good";
            if (sansPts)
            {
                var (rg, tot) = Bureau.RangNiveau(C, u);
                int nous = EcC.Niveau(C, u);
                Case(Bureau.Place(rg, tot), "", T("u.ec.cx.duel.rang"), T("u.ec.cx.niv.d"));
                var fav = C.S.Teams.Valeurs().Where(t => t.Region == u.Region && t.Id != u.Id).OrderByDescending(t => EcC.Niveau(C, t)).FirstOrDefault();
                if (fav != null) { double e = nous - EcC.Niveau(C, fav); Case(Sg(e), Cl(e), T("u.ec.cx.duel.fav", ("e", fav.Name)), T("u.ec.cx.niv.d")); }
                return;
            }
            double P(LigneCircuit x) => split ? x.PtsSplit : x.PtsCircuit;
            int q = ls.Count(x => x.Qualifie);
            if (q > 0 && q < ls.Count)
            {
                // qualifié : avance sur le premier club hors des places ; sinon : retard sur le dernier qualifié
                var cible = moi.Qualifie ? ls.Where(x => !x.Qualifie).OrderBy(x => x.Rang).First() : ls.Where(x => x.Qualifie).OrderByDescending(x => x.Rang).First();
                double e = P(moi) - P(cible);
                Case(T("u.ec.cx.pts", ("n", Sg(e))), Cl(e), T(moi.Qualifie ? "u.ec.cx.duel.qin" : "u.ec.cx.duel.qout", ("n", q)), cible.Nom);
            }
            var tete = ls.OrderBy(x => x.Rang).First();
            if (tete.EstJoueur)
            {
                var deux = ls.Where(x => !x.EstJoueur).OrderBy(x => x.Rang).First();
                double e = P(moi) - P(deux);
                Case(T("u.ec.cx.pts", ("n", Sg(e))), Cl(e), T("u.ec.cx.duel.avance", ("e", deux.Nom)), deux.Nom);
            }
            else { double e = P(moi) - P(tete); Case(T("u.ec.cx.pts", ("n", Sg(e))), Cl(e), T("u.ec.cx.duel.tete", ("e", tete.Nom)), tete.Nom); }
        }

        /// <summary>bracketHtml : une colonne par tour, les tours pas encore joués « à déterminer ».</summary>
        static void Tableau(VisualElement c, Carriere C, Coeur.Carriere.Tableau br, Rencontre um)
        {
            var S = C.S;
            var noms = new[] { "huit", "quarts", "demies", "finale" }.Select(k => T("sai.tour." + k)).Skip(4 - br.R).ToArray();
            var bk = El(c, "cx-br");
            for (int i = 0; i < br.R; i++)
            {
                var col = El(bk, "cx-bcol");
                L(col, (i < noms.Length ? noms[i] : "") + " · BO" + Carriere.BoFor(br, i), "tiny").style.marginBottom = 8;
                var corps = El(col, "cx-bcorps");
                if (i < br.Rounds.Count)
                    foreach (var m in br.Rounds[i])
                    {
                        var bm = El(corps, "cx-m");
                        if (m.A == S.User || m.B == S.User) bm.AddToClassList("me");
                        if (m == um) bm.AddToClassList("live");
                        Cote(bm, C, m, m.A, m.Wa); Cote(bm, C, m, m.B, m.Wb);
                    }
                else
                    for (int k = 0; k < (int)Math.Pow(2, br.R - i - 1); k++)
                    {
                        var bm = El(corps, "cx-m", "vide");
                        L(bm, T("sai.adeterminer"), "petit", "mute"); L(bm, T("sai.adeterminer"), "petit", "mute");
                    }
            }
        }

        static void Cote(VisualElement bm, Carriere C, Rencontre m, string id, int s)
        {
            var t = C.Team(id);
            var l = El(bm, "ligne", "cx-cote");
            if (m.W != null) l.AddToClassList(m.W == id ? "w" : "lo");
            if (t != null) l.Add(new Ecusson(t.Col[0], t.Col[1], t.Short, 18));
            var n = L(l, t?.Name ?? "?", "petit"); n.style.marginLeft = 6; n.style.flexGrow = 1; n.style.overflow = Overflow.Hidden;
            if (t != null) l.tooltip = t.Name; // passe 25 : case de tableau à largeur fixe : le nom entier en infobulle
            L(l, m.W != null ? s.ToString() : "", "cx-s");
        }

        /* ---------- classement du circuit (P14) : points du split ou de la saison, ligne de qualification, qualifiés provisoires ---------- */
        static void Classement(VisualElement ec, Carriere C, Equipe u)
        {
            var S = C.S; var j = Jeu.I;
            bool split = ClSplit ?? S.Week < 17;
            var prochain = C.CalendrierSaison().FirstOrDefault(x => !x.Passee && (split ? x.Ev == "major" : x.Ev == "worlds"));
            var g = El(ec, "ligne-haut");
            var c = El(g, "carte", "cx-g2");
            var t = Regie.Titre(c, T("u.cir.cl.titre", ("r", Carriere.Reg(u.Region)?.Nom ?? u.Region)));
            var sg = El(t, "seg", "cx-mini");
            foreach (var (v, n) in new[] { (true, T("circuit.cl.split")), (false, T("circuit.cl.circuit")) })
            {
                var vv = v;
                var b = B(sg, n, () => { ClSplit = vv; j.Afficher(new Competition(), false); }, "seg-b");
                if (split == v) b.AddToClassList("on");
            }
            if (prochain != null) L(c, T(prochain.NomCle, ("n", prochain.N)).ToUpperInvariant() + " · " + T(prochain.QualifCle, ("n", prochain.Places)), "tiny", "cx-qinfo");
            var en = El(c, "tr-ligne");
            Col(en, "#", 44); Col(en, T("sai.equipe"), 0, true); Col(en, T("circuit.cl.split"), 120); Col(en, T("circuit.cl.circuit"), 120); Col(en, T("sai.statut"), 130);
            var ls = C.ClassementCircuit(u.Region, split);
            int q = ls.Count(x => x.Qualifie);
            // jury 5 : à 0 point partout, pas de rang arbitraire : clubs rangés par réputation, rang « – » et la raison écrite
            bool zero = ls.Count > 0 && ls.All(x => x.PtsSplit <= 0 && x.PtsCircuit <= 0);
            if (zero)
            {
                ls = ls.OrderByDescending(x => C.Team(x.Equipe)?.Rep ?? 0).ToList();
                L(c, T("u.ec.cx.rep.long"), "t-legende", "cx-zero");
            }
            foreach (var x in ls)
            {
                var id = x.Equipe; var tm = C.Team(id);
                var l = B(c, "", () => { WSel = id; Region = x.Region; Vue = "monde"; j.Afficher(new Competition(), false); }, "cx-clb");
                if (x.EstJoueur) l.AddToClassList("me");
                if (x.Qualifie) l.AddToClassList("qualif");
                L(l, zero ? "–" : x.Rang.ToString(), "gras").style.width = 44;
                var n = El(l, "ligne"); n.style.flexGrow = 1;
                if (tm != null) n.Add(new Ecusson(tm.Col[0], tm.Col[1], tm.Short, 24));
                L(n, x.Nom, "gras").style.marginLeft = 10;
                var a = L(l, Math.Round(x.PtsSplit).ToString(), split ? "gx-v" : "petit", "petit-v"); a.style.width = 120;
                var b2 = L(l, Math.Round(x.PtsCircuit).ToString(), split ? "petit" : "gx-v", "petit-v"); b2.style.width = 120;
                var st = El(l, "ligne"); st.style.width = 130;
                if (x.Qualifie) L(st, "✓ " + T("circuit.cl.qualifie"), "tag", "etat-good");
                if (!zero && x.Rang == q && q < ls.Count)
                {
                    var ql = El(c, "ligne", "cx-qline");
                    El(ql, "cx-qline-t");
                    L(ql, T("circuit.cl.ligne", ("n", q)).ToUpperInvariant(), "cx-qline-l");
                    El(ql, "cx-qline-t");
                }
            }

            // qualifiés si la saison s'arrêtait aujourd'hui (toutes les régions, têtes de série d'abord)
            var d = El(g, "carte", "cx-d1");
            var td = Regie.Titre(d, T("circuit.cl.provisoire"));
            if (prochain != null) L(d, T(prochain.NomCle, ("n", prochain.N)) + (prochain.Lieu?.Ville != null ? " · " + T(prochain.Lieu.VilleCle) : ""), "petit", "mute").style.marginBottom = 8;
            foreach (var x in C.QualifiesProvisoires(split ? "major" : "worlds"))
            {
                var tm = C.Team(x.Equipe);
                var l = El(d, "ligne", "cx-prov"); if (x.EstJoueur) l.AddToClassList("me");
                L(l, x.Rang.ToString(), "tiny").style.width = 26;
                if (tm != null) l.Add(new Ecusson(tm.Col[0], tm.Col[1], tm.Short, 20));
                var nm = L(l, x.Nom, "petit"); nm.style.marginLeft = 8; nm.style.flexGrow = 1; nm.style.flexShrink = 1;
                L(l, x.Region, "tag");
            }
        }

        /* ---------- calendrier de la saison par phases (P14) : LAN, villes, salles, vainqueurs ---------- */
        static void Calendrier(VisualElement ec, Carriere C)
        {
            var cal = C.CalendrierSaison();
            foreach (var ph in new[] { "intersaison", "split1", "split2", "mondial", "fin" })
            {
                var et = cal.Where(x => x.Phase == ph).ToList(); if (et.Count == 0) continue;
                var sec = El(ec, "carte", "cx-phase");
                if (et.Any(x => x.Actuelle)) sec.AddToClassList("on");
                var h = Regie.Titre(sec, T("circuit.phase." + ph).ToUpperInvariant());
                L(h, T("u.cir.semaines", ("a", et[0].Semaine + 1), ("b", et[et.Count - 1].Semaine + 1)), "tiny");
                var g = El(sec, "cx-cal");
                foreach (var x in et) Etape(g, C, x);
            }
        }

        static void Etape(VisualElement g, Carriere C, EtapeCalendrier x)
        {
            var S = C.S;
            var c = El(g, "cx-sem", "cx-et");
            if (x.Actuelle) c.AddToClassList("on");
            else if (x.Semaine < S.Week) c.AddToClassList("passe");
            if (x.Ev != null) c.AddToClassList("ev");
            if (x.Lan) c.AddToClassList("lan");
            var h = El(c, "ligne");
            L(h, T("sai.semaine", ("n", x.Semaine + 1)), "tiny");
            Sp(h);
            if (x.Actuelle) L(h, T("bur.obj.encours"), "tag", "on");
            else if (x.Mercato) L(h, T("u.cir.mercato"), "tag", "cx-merc");
            // passe 11 (jury 10, n° 4) : un seul nom pour un Major, partout « Major de printemps » / « Major d'été » (plus « Major 1 »)
            L(c, x.NomCle == "circuit.ev.major" && Langue.Existe("coeur.ev.major" + x.N) ? T("coeur.ev.major" + x.N) : x.NomCle != null ? T(x.NomCle, ("n", x.N)) : Regie.Semaine(x.Label), "gras", "cx-sem-l");
            if (x.Ev == null) return;
            L(c, T(x.Lan ? "circuit.niv.lan" : "circuit.niv.regional"), "tiny", x.Lan ? "cx-lan-t" : "cx-reg-t");
            if (x.Lieu != null && x.Lieu.Lan && x.Lieu.Ville != null)
                L(c, T(x.Lieu.VilleCle) + " · " + T("circuit.lieu.salle", ("n", Carriere.Milliers(x.Lieu.Capacite))), "petit", "cx-lieu");
            if (x.Resultat?.Vainqueur != null)
            {
                var t = C.Team(x.Resultat.Vainqueur);
                var r = El(c, "ligne", "cx-vq");
                if (t != null) r.Add(new Ecusson(t.Col[0], t.Col[1], t.Short, 18));
                L(r, T("u.cir.vainqueur", ("e", x.Resultat.VainqueurNom)), "petit", "gras", "cx-vq-n");
            }
            var mien = x.Passee ? S.Hist.FirstOrDefault(r => r.S == S.Season && r.Name == x.Nom) : null;
            if (mien != null) L(c, T("u.cir.vous", ("p", Langue.Coeur(Carriere.PlTxt(mien.Place)))), "tiny", mien.Place == 1 ? "good" : "mute");
            else if (!x.Passee && (x.Ev == "major" || x.Ev == "worlds")) L(c, T(x.QualifCle, ("n", x.Places)), "tiny", "cx-q");
        }

        /* ---------- top 10 mondial des joueurs (P14) et course aux trophées ---------- */
        static void Top10(VisualElement ec, Carriere C)
        {
            var S = C.S;
            var top = C.Top10Mondial();
            var g = El(ec, "ligne-haut");
            var c = El(g, "carte", "cx-g2");
            var t = Regie.Titre(c, T("circuit.tr.top10"));
            L(t, T("u.cir.top.d"), "tiny");
            if (top.Count == 0) { var v = El(c, "b-vide"); v.Add(new Etoiles(1, 1, 26)); L(v, T("circuit.top.vide"), "mute"); return; }
            foreach (var x in top)
            {
                var tm = C.Team(x.Equipe); string c0 = tm?.Col[0] ?? "#3b4659", c1 = tm?.Col[1] ?? "#8e9bb1";
                var id = x.Pid;
                var b = B(c, "", () => FicheJoueur.Ouvrir(id), "cx-top");
                if (x.Equipe == S.User) b.AddToClassList("me");
                L(b, x.Rang.ToString(), "cx-rang", x.Rang <= 3 ? "r" + x.Rang : "rx");
                b.Add(new Portrait(x.Nom, c0, c1, 48, x.Pid));
                var n = El(b, "col"); n.style.flexGrow = 1; n.style.flexShrink = 1; n.style.marginLeft = 12;
                var nl = El(n, "ligne");
                L(nl, x.Nom, "gras");
                if (x.Role != null) L(nl, Regie.Role(x.Role), "tag", "r-" + x.Role).style.marginLeft = 8;
                var eq = El(n, "ligne"); eq.style.marginTop = 2;
                if (tm != null) eq.Add(new Ecusson(c0, c1, tm.Short, 18));
                L(eq, x.NomEquipe + " · " + x.Region, "tiny").style.marginLeft = 6;
                var parts = El(b, "col", "cx-parts");
                Part(parts, T("circuit.top.stats"), x.Stats, Dessin.Club);
                Part(parts, T("circuit.top.res"), x.Resultats, Dessin.Bleu);
                Part(parts, T("circuit.top.niv"), x.Niveau, Violet);
                var sc = El(b, "col", "cx-score"); L(sc, Math.Round(x.Score).ToString(), "gx-v"); L(sc, T("circuit.top.score"), "tiny");
            }
            var tr = C.TropheesSaisonEnCours();
            var d = El(g, "carte", "cx-d1");
            Regie.Titre(d, T("circuit.tr.provisoire"));
            Prix(d, C, T("circuit.tr.mvp"), tr.Mvp);
            Prix(d, C, T("circuit.tr.rev"), tr.Revelation);
            Manager(d, C, tr.Manager);
            if (tr.EquipeType.Count > 0) Equipe3(d, C, tr.EquipeType);
        }

        static void Part(VisualElement p, string nom, double v, Color col)
        {
            var l = El(p, "kv"); L(l, nom, "kv-l"); l.Add(new Barre(v, col));
        }

        static void Prix(VisualElement p, Carriere C, string titre, JoueurClasse j)
        {
            if (j == null) return;
            var tm = C.Team(j.Equipe);
            var l = El(p, "ligne", "cx-prix"); if (j.Equipe == C.S.User) l.AddToClassList("me");
            l.Add(new Portrait(j.Nom, tm?.Col[0] ?? "#3b4659", tm?.Col[1] ?? "#8e9bb1", 40, j.Pid));
            var x = El(l, "col"); x.style.marginLeft = 10; x.style.flexShrink = 1;
            L(x, titre.ToUpperInvariant(), "b-surtitre", "cx-prix-t");
            L(x, j.Nom, "gras");
            L(x, j.NomEquipe, "tiny");
        }

        static void Manager(VisualElement p, Carriere C, ManagerPrime m)
        {
            if (m == null) return;
            var tm = C.Team(m.Equipe);
            var l = El(p, "ligne", "cx-prix"); if (m.EstJoueur) l.AddToClassList("me");
            if (tm != null) l.Add(new Ecusson(tm.Col[0], tm.Col[1], tm.Short, 40));
            var x = El(l, "col"); x.style.marginLeft = 10; x.style.flexShrink = 1;
            L(x, T("circuit.tr.man").ToUpperInvariant(), "b-surtitre", "cx-prix-t");
            L(x, m.Nom, "gras");
            L(x, m.NomEquipe + " · " + T("circuit.tr.attendu", ("a", m.Attendu), ("b", m.Obtenu)), "tiny");
        }

        static void Equipe3(VisualElement p, Carriere C, List<JoueurClasse> l)
        {
            var e = El(p, "col", "cx-prix");
            L(e, T("circuit.tr.type").ToUpperInvariant(), "b-surtitre", "cx-prix-t");
            var r = El(e, "ligne"); r.style.marginTop = 6;
            foreach (var j in l)
            {
                var tm = C.Team(j.Equipe);
                var po = new Portrait(j.Nom, tm?.Col[0] ?? "#3b4659", tm?.Col[1] ?? "#8e9bb1", 40, j.Pid); po.tooltip = j.Nom + " · " + j.NomEquipe; po.style.marginRight = 6; r.Add(po);
            }
            L(e, string.Join(", ", l.Select(j => j.Nom)), "tiny").style.marginTop = 4;
        }

        /* ---------- palmarès du circuit (P14) ---------- */
        static void Palmares(VisualElement ec, Carriere C)
        {
            var pal = C.Palmares();
            if (pal.Count == 0)
            {
                var c0 = El(ec, "carte"); var v = El(c0, "b-vide"); v.Add(new Etoiles(1, 1, 26)); L(v, T("circuit.pal.vide"), "mute");
                return;
            }
            foreach (var t in pal)
            {
                var c = El(ec, "carte", "cx-pal");
                var h = Regie.Titre(c, T("circuit.pal.saison", ("n", t.Saison), ("a", t.Annee)).ToUpperInvariant());
                var tt = t;
                B(h, T("u.cer.revoir"), () => { Vue = "palmares"; Jeu.I.Afficher(new Ceremonie(tt, () => new Competition())); }, "btn", "g", "s", "cx-revoir");
                var g = El(c, "ligne-haut");
                var ch = El(g, "col", "cx-champ");
                var tc = t.Champion != null ? C.Team(t.Champion) : null;
                if (tc != null) ch.Add(new Ecusson(tc.Col[0], tc.Col[1], tc.Short, 76));
                L(ch, T("circuit.tr.champion").ToUpperInvariant(), "b-surtitre").style.marginTop = 8;
                L(ch, t.ChampionNom ?? "–", "titre-2", "cx-champ-n");
                if (t.Champion != null && t.Champion == C.S.User) L(ch, T("u.cer.votreclub"), "tag", "on");
                var tr = El(g, "col", "cx-pal-tr");
                Prix(tr, C, T("circuit.tr.mvp"), t.Mvp);
                Prix(tr, C, T("circuit.tr.rev"), t.Revelation);
                Manager(tr, C, t.Manager);
                if (t.EquipeType.Count > 0) Equipe3(tr, C, t.EquipeType);
                var ep = El(g, "col", "cx-pal-ep");
                L(ep, T("u.cir.epreuves").ToUpperInvariant(), "b-surtitre");
                foreach (var e in t.Epreuves)
                {
                    var l = El(ep, "col", "cx-pal-l");
                    L(l, Regie.Epreuve(e.Nom), "gras");
                    L(l, (e.Ville != null ? T("coeur.ville." + e.Ville) : T("circuit.lieu.enligne")) + (e.Public > 0 ? " · " + T("circuit.lieu.public", ("n", Carriere.Milliers(e.Public))) : ""), "tiny");
                    var w = C.Team(e.Vainqueur);
                    var r = El(l, "ligne", "cx-vq");
                    if (w != null) r.Add(new Ecusson(w.Col[0], w.Col[1], w.Short, 18));
                    L(r, T("u.cir.vainqueur", ("e", e.VainqueurNom ?? "?")), "petit", "cx-vq-n");
                    if (e.FinalisteNom != null) L(l, T("u.cer.finale", ("e", e.FinalisteNom)), "tiny");
                }
                if (t.Epreuves.Count == 0) L(ep, "–", "mute");
            }
        }

        /* ---------- résultats ---------- */
        static void Resultats(VisualElement ec, Partie S)
        {
            var g = El(ec, "ligne-haut");
            var b = El(g, "carte"); b.style.flexGrow = 2; b.style.flexBasis = 0; b.style.marginRight = 16;
            Regie.Titre(b, T("sai.bilan"));
            var en = El(b, "tr-ligne");
            Col(en, T("sai.format"), 80); Col(en, T("sai.tournois"), 110); Col(en, T("sai.titres"), 70); Col(en, T("sai.meilleurres"), 170);
            Col(en, T("sai.series"), 80); Col(en, T("sai.manches"), 80); Col(en, T("sai.meilleurjoueur"), 0, true);
            foreach (int n in new[] { 3, 2, 1 })
            {
                string nom = n == 2 ? "2c2" : n == 1 ? "1c1" : "3c3";
                var h = S.Hist.Where(x => n == 3 ? !(x.Name.Contains("2c2") || x.Name.Contains("1c1")) : x.Name.Contains(nom)).ToList();
                BilanFormat bf = S.Bilan != null && S.Bilan.TryGetValue(n, out var z) ? z : null;
                var top = bf?.J.Valeurs().OrderByDescending(x => x.G + x.As).ThenByDescending(x => x.G).FirstOrDefault();
                int tit = h.Count(x => x.Place == 1);
                var l = El(b, "tr-ligne");
                L(l, nom, "gras").style.width = 80;
                L(l, h.Count.ToString(), "petit").style.width = 110;
                var lt = L(l, tit.ToString(), "petit"); lt.style.width = 70; if (tit > 0) lt.AddToClassList("good");
                L(l, h.Count > 0 ? Langue.Coeur(Carriere.PlTxt(h.Min(x => x.Place))) : "–", "petit").style.width = 170;
                L(l, bf != null ? $"{bf.W}–{bf.L}" : "–", "petit").style.width = 80;
                L(l, bf != null ? $"{bf.Gw}–{bf.Gl}" : "–", "petit").style.width = 80;
                var lj = L(l, top != null ? top.Nm + " · " + T("sai.butspasses", ("b", top.G), ("p", top.As)) : "–", "petit"); lj.style.flexGrow = 1;
            }
            L(b, T("sai.bilan.note"), "tiny", "mute").style.marginTop = 8;

            var r = El(g, "carte"); r.style.flexGrow = 1; r.style.flexBasis = 0;
            Regie.Titre(r, T("sai.vosres"));
            foreach (var x in S.Hist.Take(20))
            {
                var l = El(r, "tr-ligne");
                var n = L(l, "S" + x.S + " · " + Regie.Epreuve(x.Name), "petit"); n.style.flexGrow = 1;
                var p = L(l, Langue.Coeur(Carriere.PlTxt(x.Place)), "gras"); if (x.Place == 1) p.AddToClassList("good");
            }
            if (S.Hist.Count == 0) Composants.EtatVide(r, "comp", T("u.ec.cx.res.vide")); // passe 21 : état vide illustré
        }

        /* ---------- monde ---------- */
        static void Monde(VisualElement ec, Carriere C, Equipe u)
        {
            var S = C.S; var j = Jeu.I;
            string reg = Region ?? u.Region;
            var regs = El(ec, "seg"); regs.style.marginBottom = 14; regs.style.width = 700;
            foreach (var rg in Carriere.REG)
            {
                var k = rg.Cle;
                var b = B(regs, k, () => { Region = k; WSel = null; j.Afficher(new Competition(), false); }, "seg-b");
                if (k == reg) b.AddToClassList("on");
            }
            var ts = TriJs.Trier(S.Teams.Valeurs().Where(t => t.Region == reg).ToList(), (a, b) => { double d = b.Pts.Ss - a.Pts.Ss; return d != 0 ? d : b.Rep - a.Rep; });
            if (!ts.Any(t => t.Id == WSel)) WSel = ts.FirstOrDefault()?.Id;
            var rx = El(ec, "ligne-haut");
            var c = El(rx, "carte", "rx-g");
            var en = El(c, "tr-ligne");
            Col(en, "#", 44); Col(en, T("sai.equipe"), 0, true); Col(en, T("sai.reputation"), 110); Col(en, T("u.ec.niv"), 120); Col(en, T("sai.points"), 90); Col(en, T("sai.trio"), 130);
            for (int i = 0; i < ts.Count; i++)
            {
                var x = ts[i]; var id = x.Id;
                var l = B(c, "", () => { WSel = id; j.Afficher(new Competition(), false); }, "gx-l", "cx-ml");
                if (x.Id == WSel) l.AddToClassList("on");
                L(l, (i + 1).ToString(), "gras").style.width = 44;
                var n = El(l, "ligne"); n.style.flexGrow = 1;
                n.Add(new Ecusson(x.Col[0], x.Col[1], x.Short, 26)); var nl = L(n, x.Name, "gras"); nl.style.marginLeft = 10;
                if (x.Id == S.User) nl.AddToClassList("club");
                L(l, Math.Round(x.Rep).ToString(), "petit").style.width = 110;
                var est = EcC.Niveau(C, x); // passe 10 : niveau public
                L(l, est.ToString(), "gx-v", "petit-v").style.width = 120;
                L(l, Math.Round(x.Pts.Ss).ToString(), "gx-v", "petit-v").style.width = 90;
                var tr = El(l, "ligne"); tr.style.width = 130;
                foreach (var pid in x.Starters) { var p = C.Pl(pid); if (p != null) { var po = new Portrait(p.Nom, x.Col[0], x.Col[1], 26, p.Id); po.style.marginRight = 4; tr.Add(po); } }
            }
            var sel = WSel != null ? C.Team(WSel) : null;
            if (sel == null) return;
            var ap = El(rx, "carte", "rx-ap", "rx-d");
            ap.Add(new FondBandeau(sel.Col[0], sel.Col[1]));
            var h = El(ap, "ligne", "rx-h");
            h.Add(new Ecusson(sel.Col[0], sel.Col[1], sel.Short, 84));
            var hn = El(h, "col"); hn.style.marginLeft = 14; hn.style.flexShrink = 1;
            L(hn, (Carriere.Reg(sel.Region)?.Nom ?? sel.Region).ToUpperInvariant(), "b-surtitre");
            L(hn, sel.Name, "titre-2");
            var st = El(ap, "ligne", "rx-stats");
            var e = EcC.Niveau(C, sel); // passe 10 : niveau public, l'estimation des recruteurs dessous
            foreach (var (nm, v) in new[] { (T("sai.reputation"), Math.Round(sel.Rep).ToString()), (T("u.ec.niv"), e.ToString()), (T("sai.pointssaison"), Math.Round(sel.Pts.Ss).ToString()) })
            {
                var s = El(st, "col", "rx-s"); L(s, v, "gx-v"); L(s, nm, "tiny");
            }
            if (sel.Id != S.User) EcC.LigneEstimation(ap, C, sel).style.marginTop = 6;
            L(ap, T("sai.trio").ToUpperInvariant(), "b-surtitre").style.marginTop = 14;
            foreach (var pid in sel.Starters)
            {
                var p = C.Pl(pid); if (p == null) continue;
                var l = El(ap, "ligne", "tr-ligne");
                l.Add(new Portrait(p.Nom, sel.Col[0], sel.Col[1], 34, p.Id));
                var pn = L(l, p.Nom, "gras"); pn.style.marginLeft = 10; pn.style.flexGrow = 1;
                L(l, Regie.Role(p.Role), "tag", "r-" + p.Role);
            }
        }

        static Label Col(VisualElement l, string t, float w, bool flex = false)
        {
            var c = L(l, t, "tiny"); if (flex) c.style.flexGrow = 1; else { c.style.width = w; c.style.flexShrink = 0; }
            return c;
        }
    }
}
