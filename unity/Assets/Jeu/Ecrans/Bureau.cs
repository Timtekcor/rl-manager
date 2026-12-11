using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Kickdrive.Coeur.Carriere;
using Kickdrive.Coeur.Commun;
using Kickdrive.Coeur.Moteur;
using UnityEngine;
using UnityEngine.UIElements;
using static Kickdrive.Ecrans.Ui;

namespace Kickdrive.Ecrans
{
    /// <summary>
    /// Bureau (js/ecrans/bureau.js, vHome) : la régie de la carrière. Bandeau du prochain rendez-vous, À traiter,
    /// pouls de l'équipe, classement de la région, objectif du propriétaire et actu. Les autres rubriques arrivent dans les PR suivantes de U3.
    /// </summary>
    public sealed class Bureau : Ecran
    {
        /* classement de la semaine d'avant, pour les flèches de mouvement (S.rkPrev du navigateur, gardé ici le temps de la session) */
        static Dictionary<string, int> rkPrev = new Dictionary<string, int>(), rkCur;
        static int rkW = -1, rkS = -1;
        /// <summary>Bouton « Refuser et partir » armé : un second clic confirme.</summary>
        string refusArme;

        static Color Bon => Regie.Bon; static Color Moyen => Regie.Moyen; static Color Mauvais => Regie.Mauvais;

        public override VisualElement Construire()
        {
            var j = Jeu.I; var C = j.C; var S = C.S; var u = C.U();
            var racine = El("col", "bureau", "aere", "ds-dense", "b-ecran"); // passe 11 : densité .compact à 720p (Composants.uss, EcransA.uss) // 5e vérification : écran dense, aéré (Theme/Interface.uss)

            Regie.Entete(racine, C, u, "home");
            var ec = new ScrollView { verticalScrollerVisibility = ScrollerVisibility.Hidden, horizontalScrollerVisibility = ScrollerVisibility.Hidden }; ec.AddToClassList("ecran"); racine.Add(ec);

            Bandeau(ec, C, u);
            PresseUi.BureauConference(ec, C); // P12 : conférence de presse en attente
            DefisUi.Encart(ec, C); // P22 : objectifs du scénario en cours
            Guide(ec, C);
            var grille = El(ec, "b-grille");
            var c1 = El(grille, "b-c1");
            ATraiter(c1, C, u);
            PresseUi.BureauUne(c1, C); // P12 : dernier article à la une
            var c2 = El(grille, "b-c2");
            Pouls(c2, C, u);
            VestiaireUi.Encart(c2, C, u);
            var c3 = El(grille, "b-c3");
            Classement(c3, C, u);
            Objectif(c3, C);
            Actu(ec, C);

            Regie.Cascade(racine);
            // passe 21 (micro-animations visibles) : tâches, titulaires et lignes du classement entrent en cascade (≤ 400 ms, commun)
            Composants.Cascade(racine.Query(className: "ds-pli").ToList());
            return racine;
        }

        /* ---------- Premiers pas (guideCard / guideMark de js/ecrans/bureau.js) : S.guide = {done:{clé:1}, off:true}, gardé dans Partie.Autres ---------- */
        public static readonly string[] GUIDE = { "squad", "tac", "train", "match", "fin" };

        static JsonObjet GuideObj(Carriere C) => C?.S?.Autres.Get("guide") as JsonObjet;
        static bool Vrai(JsonNoeud n) => n != null && !n.EstNul && (n is JsonBool ? n.Booleen : !(n is JsonNombre) || n.Nombre != 0);
        public static bool GuideFait(Carriere C, string k) => GuideObj(C)?.Get("done") is JsonObjet d && Vrai(d.Get(k));
        public static bool GuideVisible(Carriere C) { var g = GuideObj(C); return g != null && !Vrai(g.Get("off")); }

        /// <summary>guideMark : coche l'étape de l'écran qu'on vient d'ouvrir (le premier match : l'écran du match en direct).</summary>
        public static void GuideMarquer(Carriere C, string k)
        {
            var g = GuideObj(C); if (k == null || g == null || Vrai(g.Get("off")) || Array.IndexOf(GUIDE, k) < 0 || GuideFait(C, k)) return;
            if (!(g.Get("done") is JsonObjet d)) { d = new JsonObjet(); g["done"] = d; }
            d[k] = JsonNoeud.De(1); Jeu.I.Sauver();
        }

        void Guide(VisualElement ec, Carriere C)
        {
            if (!GuideVisible(C)) return;
            int n = GUIDE.Count(k => GuideFait(C, k)); bool fini = n == GUIDE.Length;
            // passe interface 6 (jury 5 : « À traiter », le pouls et le classement passaient sous le pli) : le guide est replié en une
            // barre de 56 px (progression, prochaine étape et son bouton) ; « Voir les étapes » le déplie
            if (!guideDeplie && !fini) { GuideCompact(ec, C, n); return; }
            var c = El(ec, "carte", "b-guide");
            var t = Regie.Titre(c, T("bur.premiers"));
            L(t, n + "/" + GUIDE.Length, "tiny", "mute");
            if (!fini) B(t, T("u.ea.bur.replier"), () => { guideDeplie = false; Jeu.I.Afficher(new Bureau(), false); }, "btn", "g", "s").style.marginLeft = 10;
            B(t, fini ? T("bur.fermer") : T("bur.masquer"), () => { GuideObj(C)["off"] = JsonNoeud.De(true); Jeu.I.Sauver(); Jeu.I.Afficher(new Bureau(), false); }, "btn", "g", "s", "b-guide-off").style.marginLeft = 10;
            if (fini) { L(c, T("bur.bravo"), "petit").style.marginTop = 10; return; }
            var g = El(c, "ligne-haut", "b-guide-l");
            // une seule action principale par écran (UI-AUDIT) : les étapes ouvrent leur écran avec un bouton secondaire ;
            // la prochaine étape à faire est seulement soulignée (liseré et numéro à la couleur du club), jamais pleine
            string suivante = GUIDE.FirstOrDefault(k => !GuideFait(C, k));
            for (int i = 0; i < GUIDE.Length; i++)
            {
                string k = GUIDE[i]; bool ok = GuideFait(C, k);
                var e = El(g, "ligne-haut", "b-etape"); if (ok) e.AddToClassList("fait"); else if (k == suivante) e.AddToClassList("suivante");
                if (i == GUIDE.Length - 1) e.style.marginRight = 0;
                L(e, ok ? "✓" : (i + 1).ToString(), "b-etape-i");
                var x = El(e, "col"); x.style.flexGrow = 1; x.style.flexShrink = 1;
                L(x, T("bur.guide." + k), "gras", "b-etape-n");
                L(x, T("bur.guide." + k + ".d"), "tiny", "b-etape-d");
                if (ok) L(x, T("bur.fait"), "tiny", "good");
                else if (k != "match") B(x, T("bur.ouvrir") + "  →", () => Regie.Ouvrir(k), "btn", "s", "b-etape-b");
                // passe AAA 3 : le premier match n'a pas de bouton (on y arrive par « Continuer ») : une indication de la même hauteur
                // garde la rangée régulière, même quand les descriptions sont cachées (720p)
                else L(x, T("bur.guide.match.via"), "tiny", "b-etape-via");
            }
        }

        /// <summary>Guide des premiers pas déplié (session) : replié par défaut en barre de progression.</summary>
        static bool guideDeplie;

        void GuideCompact(VisualElement ec, Carriere C, int n)
        {
            string suivante = GUIDE.FirstOrDefault(k => !GuideFait(C, k));
            var c = El(ec, "carte", "b-guide", "ea-guide");
            var g = El(c, "col", "ea-guide-t");
            L(g, T("bur.premiers").ToUpperInvariant(), "t-surtitre");
            var pr = El(g, "ligne", "ea-guide-pr");
            var barre = El(pr, "ea-barre", "ea-guide-b"); var r = El(barre, "ea-barre-r"); r.style.width = Length.Percent(100f * n / GUIDE.Length);
            L(pr, Composants.Tab(n + " / " + GUIDE.Length), "t-legende", "t-num").style.marginLeft = 12;
            if (suivante != null)
            {
                var sx = El(c, "col", "ea-guide-s");
                L(sx, T("u.ea.bur.suivante", ("n", Array.IndexOf(GUIDE, suivante) + 1)), "t-legende");
                Composants.Ellipse(L(sx, T("bur.guide." + suivante), "t-corps", "t-fort")).tooltip = T("bur.guide." + suivante + ".d");
                if (suivante != "match") B(c, T("bur.ouvrir") + "  →", () => Regie.Ouvrir(suivante), "btn", "s").style.marginRight = 8;
                else L(c, T("bur.guide.match.via"), "t-legende").style.marginRight = 12;
            }
            B(c, T("u.ea.bur.deplier"), () => { guideDeplie = true; Jeu.I.Afficher(new Bureau(), false); }, "btn", "g", "s").style.marginRight = 8;
            B(c, T("bur.masquer"), () => { GuideObj(C)["off"] = JsonNoeud.De(true); Jeu.I.Sauver(); Jeu.I.Afficher(new Bureau(), false); }, "btn", "g", "s");
        }

        /* ---------- bandeau : prochain match, tournoi en cours ou semaine ---------- */
        void Bandeau(VisualElement ec, Carriere C, Equipe u)
        {
            var j = Jeu.I; var S = C.S;
            var h = El(ec, "carte", "b-bandeau");
            if (C.UserMatch() == null && S.Event == null) h.AddToClassList("ea-band-semaine"); // passe 11 : héros sur une rangée en compact
            h.Add(new FondBandeau(u.Col[0], u.Col[1], .6f));   // jury 3 : barres au milieu, plus sous « Coup d'envoi J-7 »
            var m = C.UserMatch();
            if (m != null)
            {
                var o = C.Team(m.A == S.User ? m.B : m.A);
                var haut = El(h, "ligne");
                var tg = El(haut, "col");
                L(tg, (T("bur.prochain") + " · " + Regie.Epreuve(S.Event.Name) + (S.Event.Lan ? " · LAN" : "")).ToUpperInvariant(), "b-surtitre");
                L(tg, $"BO{BoActuel(S)} · {T("bur.cettesem")}", "mute", "petit");
                Sp(haut);
                L(haut, T("bur.maintenant"), "b-decompte", "chaud");

                var vs = El(h, "b-vs");
                Camp(vs, u, T("bur.niveausyn", ("n", C.M.TeamOvr(u)), ("s", C.M.TrioSyn(u))), Forme(S));
                var mil = El(vs, "b-cote");
                var od = WinOdds(C, u, o);
                L(mil, T("bur.chances"), "tiny");
                var ov = new Compteur("cote", od ?? 50, x => od == null ? "?" : Math.Round(x) + " %"); ov.AddToClassList("b-pct"); mil.Add(ov);
                var bar = new Barre(od ?? 50, od == null ? new Color(1, 1, 1, .18f) : Dessin.Club); bar.AddToClassList("large"); mil.Add(bar);
                L(mil, od == null ? T("bur.malconnu") : T("bur.estimation"), "tiny").style.marginTop = 8;
                // passe 10 (jury 9, n° 2) : niveau public (EcC.Niveau, le même chiffre à la Compétition, à l'entrée des équipes et au
                // bilan) ; l'estimation de vos recruteurs en complément, libellée comme telle
                EcC.LigneEstimation(Camp(vs, o, T("bur.niveau", ("n", EcC.Niveau(C, o))), null), C, o);

                var bas = El(h, "ligne"); bas.style.justifyContent = Justify.Center; bas.style.marginTop = 8;
                B(bas, T("u.ra.bouton"), () => j.Afficher(new RapportAdversaire(() => new Bureau())), "btn", "g", "b-rapport").style.marginRight = 12;
                B(bas, T("onglet.tac"), () => Regie.Ouvrir("tac"), "btn", "g").style.marginRight = 12;
                B(bas, T("u.bur.simuler"), () => j.AvancerPuis(() => new Bureau()), "btn", "g").style.marginRight = 12;
                var jm = B(bas, T("u.md.jouer") + "  →", () => j.Afficher(new MatchDirect()), "go", "b-go");
                jm.schedule.Execute(() => jm.Focus()).StartingIn(50);
            }
            else if (S.Event != null)
            {
                L(h, T("bur.compencours").ToUpperInvariant(), "b-surtitre");
                L(h, Regie.Epreuve(S.Event.Name), "titre");
                L(h, T("bur.elimine"), "mute");
                var bas = El(h, "ligne"); bas.style.marginTop = 12; Go(bas, T("bur.suite"));
            }
            else
            {
                var info = Carriere.Wk(Math.Min(S.Week, Carriere.CAL.Length - 1)); var n = NextInfo(S);
                var haut = El(h, "ligne-haut");
                var tg = El(haut, "col");
                // surtitre et titre parlent de la même épreuve : la semaine du prochain match (avant : l'épreuve de la semaine en cours,
                // « OPEN 3 · SEMAINE 7 » au-dessus de « Open 2v2 »)
                L(tg, (n != null ? T("bur.prochain") + " · " + T("bur.semaine", ("n", n.Value.w + 1)) : Regie.Semaine(info.L) + " · " + T("bur.semaine", ("n", Regie.NumSemaine(S)))).ToUpperInvariant(), "b-surtitre");
                L(tg, n != null ? Regie.Semaine(n.Value.i.L) : T("bur.finsaison"), "b-geant");
                // passe 26 (jury 25 : « dense, peu de hiérarchie ») : le titre de l'épreuve reste seul en grand ; le conseil de la semaine
                // passe en infobulle du titre, seule l'alerte du mercato reste écrite (courte, sur une ligne)
                string conseil = (info.Merc ? T("bur.mercato") + " " : "") + T("bur.reglez");
                if (tg.childCount > 0) tg[tg.childCount - 1].tooltip = conseil;
                if (info.Merc) { var phr = L(tg, T("bur.mercato"), "mute", "ea-band-phrase"); phr.tooltip = conseil; }
                Sp(haut);
                if (n != null)
                {
                    int wks = n.Value.w - S.Week;
                    var cd = El(haut, "col", "ea-band-cd"); cd.style.alignItems = Align.FlexEnd;
                    L(cd, T("bur.coupenvoi"), "tiny");
                    // jury 4 : « J-7 » sous « semaine 3 » à côté de « semaine 2 » se lisait comme trois dates différentes : le décompte est en semaines
                    L(cd, wks == 0 ? T("bur.cettesemmaj") : wks == 1 ? T("u.bur.dans.1") : T("u.bur.dans.n", ("n", wks)), "b-decompte", wks == 0 ? "chaud" : "froid");
                    // jury 8 (n° 33) : l'adversaire probable (le favori de la région au niveau d'équipe, même source que le classement)
                    var fav = S.Teams.Valeurs().Where(t => t.Region == u.Region && t.Id != u.Id).OrderByDescending(t => C.M.TeamOvr(t)).FirstOrDefault();
                    if (fav != null)
                    {
                        var fl = El(cd, "ligne", "ea-band-fav");
                        L(fl, T("u.ea.bur.fav"), "t-legende");
                        fl.Add(new Ecusson(fav.Col[0], fav.Col[1], "", 22));
                        L(fl, fav.Name, "t-corps", "t-fort");
                        Composants.PastilleNote(fl, EcC.Niveau(C, fav)); // passe 10 : niveau public (EcC.Niveau)
                    }
                }
                var bas = El(h, "ligne", "ea-band-bas"); // jury 7 (n° 25) : resserré à 720p (Theme/EcransA.uss)
                var ecu = Profil.EcussonDe(C, u, 64); ecu.AddToClassList("ea-band-ecu"); bas.Add(ecu);
                var f = El(bas, "col"); f.style.marginLeft = 16;
                L(f, T("bur.forme"), "tiny"); f.Add(Forme(S));
                Sp(bas);
                // cérémonie des trophées pas encore vue (sautée ou chargée d'une sauvegarde) : on peut la lancer d'ici
                if (Ceremonie.AMontrer(C) is TropheesSaison tr)
                    B(bas, T("u.cer.voir", ("n", tr.Saison)), () => j.Afficher(new Ceremonie(tr, () => CeremonieHof.Ou(() => new Bureau()))), "btn", "g", "cer-voir").style.marginRight = 12;
                // P21 : cérémonie du Hall of Fame pas encore vue
                else if (C.S.Week <= 1 && C.S.Leg != null && C.CeremonieHallOfFame() is PromotionHof ph)
                    B(bas, T("u.hi.cer.voir"), () => j.Afficher(new CeremonieHof(ph, () => new Bureau())), "btn", "g", "cer-voir").style.marginRight = 12;
                Go(bas, T("bur.continuer"));
            }
        }

        static int BoActuel(Partie S) => Coeur.Carriere.Carriere.BoFor(S.Event.Br, S.Event.Br.Rounds.Count - 1);

        /// <summary>Bouton principal : « Continuer » jusqu'à la prochaine décision (P27) ; à côté, une seule semaine.</summary>
        void Go(VisualElement p, string texte)
        {
            var j = Jeu.I;
            B(p, T("u.bur.unesemaine"), () => j.AvancerPuis(() => Ceremonie.Ou(() => new Bureau())), "btn", "g").style.marginRight = 12;
            var b = B(p, texte + "  →", () => j.Continuer(() => Ceremonie.Ou(() => new Bureau())), "go", "b-go");
            b.tooltip = T("u.bur.continuer.d");
            b.schedule.Execute(() => b.Focus()).StartingIn(50);
        }

        static readonly Regex RX_IMPORTANT = new Regex("Objectif de saison|Bilan de mi-saison|Ultimatum|licencié|Trésorerie|Contrats en fin|burn-out|Qualifiés pour|nouvel objectif|quitte le club|prend sa retraite|prolonger votre contrat|Contrat prolongé|Vous quittez|non renouvelé|L’académie promeut");
        /// <summary>Message qui arrête « Continuer » : une offre ou un contrat à traiter, ou une nouvelle du propriétaire ou de l'effectif.</summary>
        internal static bool Important(Message m) =>
            m.Monde != true && ((m.Act != null && m.Act.Done != true && (m.Act.Type == "offer" || m.Act.Type == "mgrCtr" || (m.Act.Type == "presse" && m.Act.From == "conf"))) || RX_IMPORTANT.IsMatch(m.Title ?? ""));

        static VisualElement Camp(VisualElement vs, Equipe t, string niveau, VisualElement forme)
        {
            var c = El(vs, "b-camp");
            // passe 24 (jury 23 n° 3 : en semaine de match, à 720p, le duel de 110 px repoussait le Pouls sous le pli) : en mise en
            // page compacte, écusson de 56 px À GAUCHE de la colonne nom, niveau, forme (le duel passe de ≈ 230 à ≈ 100 px)
            if (Composants.Compact)
            {
                c.AddToClassList("ea-camp-c");
                c.Add(new Ecusson(t.Col[0], t.Col[1], t.Short, 56));
                c = El(c, "col", "ea-camp-c-t");
            }
            else c.Add(new Ecusson(t.Col[0], t.Col[1], t.Short, 110));
            L(c, t.Name, "b-equipe");
            L(c, niveau, "tiny");
            if (forme != null) { forme.style.marginTop = 8; c.Add(forme); }
            return c;
        }

        static VisualElement Forme(Partie S)
        {
            // jury 8 (transversal 4) : le composant commun de forme (mêmes pastilles à l'Accueil, en Compétition, en Conférence) ;
            // sans série jouée, 5 cases vides et la semaine de la première série
            var nx = NextInfo(S);
            return Composants.Forme(null, S.Form, nx != null ? T("u.ea.bur.forme.prem", ("s", nx.Value.w + 1)) : T("bur.aucunmatch"));
        }

        /* ---------- À traiter (briefing de js/ecrans/base.js) ---------- */
        void ATraiter(VisualElement col, Carriere C, Equipe u)
        {
            var S = C.S; var j = Jeu.I;
            var c = El(col, "carte", "b-traiter");
            var lst = Briefing(C, u);
            var t = Regie.Titre(c, T("bur.atraiter"));
            // jury 11 (n° 16) : « Voir les 4 → » était en bas de carte, noyé dans le fondu à 720p : en en-tête, à côté du compteur
            if (lst.Count > 2) B(t, T("u.ea.bur.voirtout", ("n", lst.Count)) + " →", () => Regie.Ouvrir("msg"), "lien", "ea-tache-tout");
            L(t, lst.Count.ToString(), "b-cpt");
            if (lst.Count == 0)
            {
                var v = El(c, "b-vide"); v.Add(new Etoiles(1, 1, 26)); L(v, T("bur.rien"), "mute");
                AVenir(c, S);
                return;
            }
            // jury 8 (n° 32) : la 2e proposition était coupée au milieu du texte : 2 tâches au plus, un résumé de 2 lignes au plus
            // (texte complet en infobulle), et « Voir les n » vers les Messages quand il y en a d'autres
            const int MAX = 2;
            foreach (var x in lst.Take(MAX))
            {
                var e = El(c, "b-tache", "ds-pli"); // passe 13 : entière au pli (Densite)
                e.style.borderLeftColor = x.couleur;
                var w = El(e, "ligne");
                var cat = L(w, MsgCatNom(x.cat), "b-cat"); cat.style.color = x.couleur;
                L(w, MsgDeNom(x.de), "tiny").style.marginLeft = 8;
                // passe 22 (jury 21 n° 7 : en 720p « Ouvrir les contrats » / « Répondre » passaient sur leur propre ligne, au-dessus du
                // texte qu'ils commandent) : titre et résumé dans une colonne, l'action à droite sur la même ligne qu'eux
                var lt = El(e, "ligne", "ea-tache-l");
                var tx = El(lt, "col", "ea-tache-tx");
                L(tx, x.titre, "b-tt");
                // jury 9 (n° 32) : plus d'ellipse (« préparez son dép… ») : le résumé passe à la ligne en entier ; un message long garde
                // ses premières phrases entières (texte complet en infobulle)
                // jury 10 (n° 32) : la proposition Lyrion était coupée au milieu de sa phrase : carte compacte (titre + action) ; la
                // première phrase seulement si elle est courte (« Salaire actuel 1,2 k€/mois. »), le texte complet en infobulle et au message
                if (!string.IsNullOrEmpty(x.texte))
                {
                    e.tooltip = x.texte;
                    var court = PhraseCourte(x.texte);
                    if (court != null) L(tx, court, "mute", "petit", "ea-tache-resume");
                }
                // passe 17 (jury 16 : à 720p, une seule tâche avant le pli) : l'action monte sur la ligne de la catégorie, à droite
                // (une rangée de moins par tâche) ; la ligne passe à la ligne d'elle-même si la place manque
                if (x.boutons != null) { var bs = El(lt, "ligne", "ea-tache-bs"); x.boutons(bs); }
            }
            if (lst.Count <= 1) AVenir(c, S);
        }

        /// <summary>
        /// passe 16 (jury 15, n° 2) : avec une seule tâche, la carte laissait ~110 px vides à 720p : les trois semaines suivantes du
        /// calendrier (vraies données de Carriere.CAL), une ligne chacune, entières au pli (ds-pli).
        /// </summary>
        static void AVenir(VisualElement c, Partie S)
        {
            int n0 = S.Week + 1, fin = Math.Min(Coeur.Carriere.Carriere.CAL.Length, n0 + 3);
            if (n0 >= fin) return;
            var z = El(c, "col", "ea-avenir");
            L(z, T("u.ea.bur.avenir").ToUpperInvariant(), "t-surtitre", "ea-avenir-t");
            for (int w = n0; w < fin; w++)
            {
                var i = Coeur.Carriere.Carriere.Wk(w); int d = w - S.Week;
                var e = El(z, "ligne", "ea-avenir-l", "ds-pli");
                if (i.Ev != null) e.AddToClassList("ea-avenir-ev");
                L(e, T("u.ea.bur.avenir.sem", ("n", w + 1)), "t-legende", "t-num", "ea-avenir-n");
                L(e, Regie.Semaine(i.L), "t-corps", i.Ev != null ? "t-fort" : "mute", "ea-avenir-e");
                Sp(e);
                L(e, d == 1 ? T("u.bur.dans.1") : T("u.bur.dans.n", ("n", d)), "t-legende", "ea-avenir-d");
            }
        }

        /// <summary>Première phrase d'un texte si elle tient en 80 signes (sinon null : le texte reste en infobulle).</summary>
        static string PhraseCourte(string t)
        {
            t = (t ?? "").Trim();
            for (int i = 0; i < t.Length; i++)
                if ((t[i] == '.' || t[i] == '!' || t[i] == '?') && (i + 1 == t.Length || t[i + 1] == ' ')) return i + 1 <= 80 ? t.Substring(0, i + 1) : null;
            return t.Length <= 80 ? t : null;
        }

        /// <summary>Résumé d'une tâche sans couper un mot : le texte s'il est court, sinon ses phrases entières jusqu'à ~110 signes
        /// (la première au moins), sinon les mots entiers jusqu'à 100 signes et « … ».</summary>
        internal static string Resume(string t, int max = 110)
        {
            t = (t ?? "").Trim();
            if (t.Length <= max + 10) return t;
            int fin = -1;
            for (int i = 0; i < t.Length - 1; i++)
                if ((t[i] == '.' || t[i] == '!' || t[i] == '?') && t[i + 1] == ' ') { if (i + 1 <= max || fin < 0) fin = i + 1; if (i + 1 > max) break; }
            if (fin > 0 && fin <= max + 40) return t.Substring(0, fin);
            int c = t.LastIndexOf(' ', Math.Min(t.Length - 1, 100));
            return (c > 40 ? t.Substring(0, c) : t.Substring(0, 100)).TrimEnd(',', ';', ':', ' ') + "…";
        }

        struct Tache { public string de, cat, titre, texte; public Color couleur; public Action<VisualElement> boutons; }

        List<Tache> Briefing(Carriere C, Equipe u)
        {
            var S = C.S; var j = Jeu.I; var o = new List<Tache>();
            // jury 10 (n° 34) : « Ouvrir Contrats » : libellé rédigé par onglet (« Ouvrir les contrats »)
            Action<VisualElement> bientot(string onglet) => bs => B(bs, Langue.Existe("u.ea.bur.aller." + onglet) ? T("u.ea.bur.aller." + onglet) : T("bur.ouvrir") + " " + T("onglet." + onglet), () => Regie.Ouvrir(onglet), "btn", "s");
            if (u.Starters.Count < 3) o.Add(new Tache { de = "Coach", cat = "Urgent", couleur = Mauvais, titre = T("base.b.titulaire"), texte = T("base.b.titulaire.d"), boutons = bientot("tac") });
            foreach (var id in u.Starters)
            {
                var p = C.Pl(id);
                if (p.Fat > 70) o.Add(new Tache { de = "Préparateur", cat = "Fatigue", couleur = Moyen, titre = T("base.b.fatigue", ("j", p.Nom), ("n", Math.Round(p.Fat))), texte = T("base.b.fatigue.d"), boutons = bientot("train") });
            }
            var exp = u.Roster.Select(C.Pl).Where(p => p.Ct != null && p.Ct.End <= S.Season).ToList();
            if (exp.Count == 1) o.Add(new Tache { de = "Directeur sportif", cat = "Contrat", couleur = Dessin.Club, titre = T("base.b.contrat", ("j", exp[0].Nom)), texte = T("base.b.contrat.d", ("s", Carriere.Keur(exp[0].Ct.Sal))), boutons = bientot("ctr") });
            else if (exp.Count > 1) o.Add(new Tache { de = "Directeur sportif", cat = "Contrats", couleur = Dessin.Club, titre = T("base.b.contrats", ("n", exp.Count)), texte = string.Join(", ", exp.Select(p => p.Nom)) + ". " + T("base.b.contrats.d"), boutons = bientot("ctr") });
            // messages qui attendent une réponse d'abord (offre, contrat, vestiaire), puis les non lus
            bool Attente(Message x) => x.Act != null && (x.Act.Type == "offer" || x.Act.Type == "mgrCtr" || x.Act.Type == "vest") && x.Act.Done != true || PresseUi.Attend(C, x) || MessagesLotC.Attend(C, x);
            foreach (var m in S.Inbox.Where(x => !x.Read || Attente(x)).OrderByDescending(x => Attente(x) ? 2 : Important(x) && !x.Read ? 1 : 0).Take(3))
            {
                var w = MsgWho(m); var mm = m;
                Action<VisualElement> bt;
                if (VestiaireUi.Attend(m)) bt = bs => VestiaireUi.Choix(bs, mm, r => { j.Afficher(new Bureau(), false); VestiaireUi.FenetreReponse(C, r); }, true);
                else if (m.Act != null && m.Act.Type == "mgrCtr" && m.Act.Done != true) bt = bs =>
                {
                    B(bs, T("bur.prolonger", ("n", mm.Act.Dur)), () => { C.ContratRepondre(mm.Id, true); j.Sauver(); j.Afficher(new Bureau(), false); }, "btn", "s");
                    var non = B(bs, refusArme == mm.Id ? T("bur.confirmer") : T("bur.refuser"), null, "btn", "g", "s", "rouge"); non.style.marginLeft = 8;
                    non.clicked += () =>
                    {
                        if (refusArme != mm.Id) { refusArme = mm.Id; non.text = T("bur.confirmer"); return; }
                        C.ContratRepondre(mm.Id, false); j.Sauver(); j.Afficher(new Bureau(), false);
                    };
                };
                else if (PresseUi.Attend(C, m)) bt = bs => B(bs, T("u.pr.conf.entrer"), () => PresseUi.Conference(mm.Act.Pid), "btn", "s");
                else if (PresseUi.EstPresse(m) && m.Act.From == "article" && C.ArticleDe(m.Act.Pid) != null) bt = bs => B(bs, T("u.pr.art.lire"), () => { mm.Read = true; j.Sauver(); PresseUi.Article(mm.Act.Pid); }, "btn", "s");
                else if (MessagesLotC.Attend(C, m)) bt = bs => MessagesLotC.Briefing(bs, mm);
                else if (m.Act != null && m.Act.Type == "offer" && m.Act.Done != true) bt = bs => B(bs, T("u.ea.bur.aller.msg"), () => { Messages.Sel = mm.Id; Regie.Ouvrir("msg"); }, "btn", "s");
                else bt = bs => B(bs, T("base.b.lu"), () => { mm.Read = true; j.Sauver(); j.Afficher(this, false); }, "btn", "g", "s");
                o.Add(new Tache { de = w.de, cat = w.cat, couleur = w.couleur, titre = Composants.Elision(Langue.Coeur(m.Title)), texte = Composants.Elision(Langue.Coeur(m.Body)), boutons = bt });
            }
            return o.Take(5).ToList();
        }

        /* ---------- pouls de l'équipe ---------- */
        static void Pouls(VisualElement col, Carriere C, Equipe u)
        {
            var c = El(col, "carte");
            var t = Regie.Titre(c, T("bur.pouls"));
            var k = El(c, "ligne", "b-kpis", "ea-kpis", "ea-pouls-k");
            // passe 7 (jury 6 : « SYNERG… » à 720p) : sous 500 px de large, les 4 KPI passent en 2 × 2 plutôt que d'ellipser
            // jury 9 (n° 33) : à 720p le 2 × 2 poussait Moral et Fatigue sous la ligne de flottaison : 4 KPI sur une ligne, en version
            // dense (valeur en taille de titre, marges réduites, contexte qui passe à la ligne) sous 560 px
            k.RegisterCallback<GeometryChangedEvent>(ev => k.EnableInClassList("ea-pouls-dense", ev.newRect.width < 560));
            var ro = u.Roster.Select(C.Pl).Where(p => p != null).ToList();
            var h = Releve(C, u);
            // passe interface 6 (jury 5 : « Fatigue moyenne 16 : bien ou mal ? ») : chaque chiffre a son contexte : rang du niveau dans
            // la région, variation sur la semaine (▲▼, la hausse de la fatigue est mauvaise), tendance quand il y a 2 relevés ou plus,
            // palier de fatigue avec « ! »
            var (rg, nreg) = RangNiveau(C, u); int ovr = C.M.TeamOvr(u);
            double mor = ro.Count > 0 ? Math.Round(ro.Average(p => p.Mor)) : 0, fat = ro.Count > 0 ? Math.Round(ro.Average(p => p.Fat)) : 0;
            string noteFat = fat >= 70 ? "! " + T("u.ea.bur.fat.haute") : fat >= 45 ? T("u.ea.bur.fat.moy") : T("u.ea.bur.fat.ok");
            string palier = fat >= 70 ? "ea-pal-bad" : fat >= 45 ? "ea-pal-warn" : "ea-pal-ok";
            // passe 25 (jury 24 n° 4 : Lynek encore coupé en 720p) : Composants.Compact peut être faux pendant la construction de
            // l'écran (classe « compact » posée après) : les DEUX formes sont construites, l'USS choisit avec « .compact ». Tuiles
            // (1600×900) dans « k » ; bande d'une ligne (720p, passe 21 : libellé, valeur, flèche ; contexte en infobulle) dans « kb ».
            Kp2(k, Math.Round((double)ovr), T("u.ea.bur.k.niveau"), Serie(h, "n"), true, rg > 0 ? Place(rg, nreg) : null, null);
            Kp2(k, Math.Round((double)C.M.TrioSyn(u)), T("u.ea.bur.k.synergie"), Serie(h, "s"), true, null, null);
            Kp2(k, mor, T("u.ea.bur.k.moral"), Serie(h, "m"), true, null, mor < 40 ? T("u.ea.bur.moral.bas") : null);
            var kf = Kp2(k, fat, T("u.ea.bur.k.fatigue"), Serie(h, "f"), false, null, noteFat);
            kf.AddToClassList(palier);
            var kb = El(c, "ligne", "ea-pouls-bande");
            Puce(kb, ovr, T("u.ea.bur.k.niveau"), Serie(h, "n"), true, rg > 0 ? Place(rg, nreg) : null, null);
            Puce(kb, Math.Round((double)C.M.TrioSyn(u)), T("u.ea.bur.k.synergie"), Serie(h, "s"), true, null, null);
            Puce(kb, mor, T("u.ea.bur.k.moral"), Serie(h, "m"), true, null, mor < 40 ? T("u.ea.bur.moral.bas") : null);
            Puce(kb, fat, T("u.ea.bur.k.fatigue"), Serie(h, "f"), false, null, noteFat).AddToClassList(palier);
            // passe 23 (jury 22 n° 7) : si la bande passe sur deux rangées, chaque puce met son libellé AU-DESSUS de sa valeur (une fois
            // pour toutes ; bande masquée hors compact : rangées confondues, rien ne change)
            kb.RegisterCallback<GeometryChangedEvent>(_ =>
            {
                if (kb.ClassListContains("ea-pouls-bande-2l") || kb.childCount < 2) return;
                float y0 = kb[0].layout.y, yn = kb[kb.childCount - 1].layout.y;
                if (!float.IsNaN(yn) && yn > y0 + 4) kb.AddToClassList("ea-pouls-bande-2l");
            });
            int nrel = Serie(h, "m").Count;
            // jury 8 (n° 30) : à 720p la phrase sortait de la carte : phrase courte, retour à la ligne permis
            // passe 26 : la phrase des tendances (aide) est masquée à toutes les tailles (Theme/EcransA.uss, .b-ecran) : elle passe en
            // infobulle de la rangée des chiffres et du titre de la carte
            var tdc = L(c, nrel >= 2 ? T("u.bur.tendance", ("n", nrel)) : T("u.ea.bur.tendance1", ("s", Regie.NumSemaine(C.S) + 1)), "t-legende", "t-retour", "b-tendance");
            k.tooltip = tdc.text; if (t != null) t.tooltip = tdc.text;
            // passe 19 (jury 18, n° 4 : à 720p seul le 1er titulaire tenait, les deux autres partaient sous le fondu après une bande
            // vide) : les titulaires dans un conteneur qui, en mise en page compacte (.compact), passe en rangée de trois cartes
            // (nom et niveau en haut, moral et fraîcheur dessous) : ≈ 100 px au lieu de ≈ 180 px, les trois tiennent sans défiler
            // passe 20 (jury 19, n° 2 : la rangée insécable partait entière sous le pli, ~110 px vides sous les tuiles) : en compact,
            // une ligne par titulaire (portrait 26 px, nom, moral, fraîcheur, niveau), chacune « ds-pli » : seules celles qui ne
            // tiennent pas passent sous le pli
            // passe 25 : les lignes portent toujours « ea-j-ligne » (règles toutes sous .compact) ; Tenir vérifie Compact à la mise en page
            var tj = El(c, "ea-pouls-j");
            Tenir(c, k, tj);
            foreach (var id in u.Starters)
            {
                var p = C.Pl(id); var r = u.RoleDe(id) ?? p.Role;
                var e = El(tj, "b-joueur", "ds-pli");
                e.AddToClassList("ea-j-ligne");
                var pid = id; Composants.Cliquable(e, () => { Garage.Sel = pid; Regie.Ouvrir("squad"); }); // passe 21 : focusable (anneau)
                // jury 11 (n° 17) / passe 25 : portrait 36 px (1600×900) et 22 px (720p) ; la taille est un style en ligne, l'USS choisit
                var pg = new Portrait(p.Nom, u.Col[0], u.Col[1], 36, p.Id); pg.AddToClassList("ea-j-pt-g"); e.Add(pg);
                var pp = new Portrait(p.Nom, u.Col[0], u.Col[1], 22, p.Id); pp.AddToClassList("ea-j-pt-p"); e.Add(pp);
                var n = El(e, "col", "ea-j-nom");
                L(n, p.Nom, "gras");
                L(n, Regie.Role(r), "tiny", "ea-j-role");
                var jb = El(e, "col", "ea-jb");
                Jauge(jb, T("bur.moral"), "m" + id, p.Mor, Dessin.Bleu);
                Jauge(jb, T("bur.fraicheur"), "f" + id, 100 - p.Fat, null);
                // P26 passe 2 : le moral du joueur sur les dernières semaines (relevé du Bureau)
                // jury 7 (n° 26) : pas de courbe plate tant qu'il n'y a qu'un relevé ; la note du joueur est libellée « Niveau »
                var sj = Serie(h, "j." + id);
                if (sj.Count >= 2) { var mc = new MiniCourbe(sj, 0, 100, Dessin.Bleu, 72, 30); mc.AddToClassList("b-j-courbe"); mc.tooltip = T("u.bur.moral.courbe"); e.Add(mc); }
                var nv = El(e, "col", "ea-j-niv");
                L(nv, T("u.ea.bur.k.niveau"), "t-legende", "ea-j-niv-l");
                Composants.PastilleNote(nv, MoteurMatch.Ovr(p, u.RoleDe(id)));
                nv.tooltip = T("u.ea.bur.k.niveau");
            }
        }

        /// <summary>
        /// Passe 24 (jury 23 n° 3 : « trois lignes de 28 px annoncées, une et demie visible ») : en 720p, le Pouls tombe sous le pli dès
        /// que le haut de page grandit (duel d'une semaine de match, conférence, guide). À la première mise en page, si la dernière ligne
        /// de titulaire (hauteurs propres, sans marge de pli) ne finit pas 8 px au-dessus de la bande du fondu (56 px), deux crans :
        /// 1. « ea-bur-serre » sur la page : phrase du bandeau en infobulle, bandeau resserré ;
        /// 2. les titulaires passent AU-DESSUS de la bande des puces (le contexte chiffré reste dans la carte, sous eux).
        /// Les crans ne se retirent jamais (pas d'oscillation) et précèdent la densité automatique (30 ms plus tard).
        /// </summary>
        static void Tenir(VisualElement carte, VisualElement bande, VisualElement tj)
        {
            int cran = 0;
            tj.RegisterCallback<GeometryChangedEvent>(_ =>
            {
                if (cran >= 2 || tj.childCount == 0 || tj.panel == null || !Composants.Compact) return;
                var sv = tj.GetFirstAncestorOfType<ScrollView>();
                if (sv == null || sv.scrollOffset.y > 1) return;
                float vue = sv.contentViewport.layout.height;
                if (float.IsNaN(vue) || vue < 200) return;
                var cc = sv.contentContainer;
                float y = 0;
                for (var x = (VisualElement)tj; x != null && x != cc; x = x.hierarchy.parent) y += x.layout.y;
                float h = 0;
                foreach (var r in tj.Children()) h += r.layout.height + 3;
                if (float.IsNaN(y) || float.IsNaN(h) || y + h + 8 <= vue - 56) return;
                cran++;
                if (cran == 1)
                {
                    for (var x = carte; x != null; x = x.hierarchy.parent) if (x.ClassListContains("bureau")) { x.AddToClassList("ea-bur-serre"); break; }
                }
                else if (bande.parent == carte)
                {
                    carte.Insert(carte.IndexOf(bande), tj);
                    tj.AddToClassList("ea-pouls-j-haut");
                }
            });
        }

        /// <summary>
        /// SEULE SOURCE du rang de niveau d'équipe dans la région (Bureau, Accueil, favoris) : 1 + le nombre de clubs de la région au
        /// niveau d'équipe (MoteurMatch.TeamOvr) strictement supérieur ; deux clubs au même niveau ont le même rang.
        /// </summary>
        /// <summary>
        /// LA source du rang affiché du club (jury 8, n° 67 : Accueil et Bureau) : rang au classement de la région dès qu'un point est
        /// marqué, sinon rang de NIVEAU d'équipe (RangNiveau) ; <c>niveau</c> dit lequel. Accueil, Pouls et favoris passent par ici.
        /// </summary>
        internal static (int rang, int total, bool niveau) RangClub(Carriere C, Equipe u)
        {
            if (C?.S == null || u == null) return (0, 0, true);
            var reg = C.S.Teams.Valeurs().Where(t => t.Region == u.Region).ToList();
            bool sansPoints = reg.All(t => t.Pts.Ss <= 0);
            return sansPoints ? (RangNiveau(C, u).rang, reg.Count, true) : (C.RangRegional(), reg.Count, false);
        }

        /// <summary>Rang écrit partout pareil : « 1er », « 11e » (FR), « 1st », « #11 » (EN), suivi de « /16 » si <paramref name="total"/> &gt; 0.</summary>
        internal static string Place(int rang, int total = 0) => (rang == 1 ? T("u.cx.place1") : T("u.cx.place", ("n", rang))) + (total > 0 ? "/" + total : "");

        internal static (int rang, int total) RangNiveau(Carriere C, Equipe t)
        {
            if (C?.S == null || t == null) return (0, 0);
            var reg = C.S.Teams.Valeurs().Where(x => x.Region == t.Region).ToList();
            int n = C.M.TeamOvr(t);
            return (1 + reg.Count(x => C.M.TeamOvr(x) > n), reg.Count);
        }

        /// <summary>
        /// Puce du pouls en mise en page 720p (passe 21) : libellé, valeur, flèche ▲▼ de la semaine sur UNE ligne ; le contexte complet (variation,
        /// rang, palier) en infobulle et au focus. Mêmes chiffres que les tuiles (une seule source : Kp2 et Puce lisent les mêmes valeurs).
        /// </summary>
        static VisualElement Puce(VisualElement k, double v, string l, List<double> serie, bool hausseBonne, string rang, string note)
        {
            double? d = serie != null && serie.Count >= 2 ? Math.Round(serie[serie.Count - 1] - serie[serie.Count - 2]) : (double?)null;
            bool premier = k.childCount == 0;
            var p = El(k, "ea-pb"); if (premier) p.AddToClassList("ea-pb-1");
            L(p, l, "t-legende", "ea-pb-l");
            var lv = Composants.LabelTab(Langue.Nombre(v, 0)); lv.AddToClassList("ea-pb-v"); p.Add(lv);
            // flèche seule (la variation chiffrée est dans l'infobulle) : la bande tient sur une ligne même en anglais
            if (d.HasValue && d.Value != 0) { var f = L(p, d.Value > 0 ? "▲" : "▼", "ea-pb-d"); f.AddToClassList((d.Value > 0) == hausseBonne ? "ds-delta-bon" : "ds-delta-mauvais"); }
            var info = new List<string> { l + " : " + Langue.Nombre(v, 0) };
            if (d.HasValue) info.Add(T("u.ea.bur.sem", ("v", Math.Abs(d.Value))));
            if (!string.IsNullOrEmpty(rang)) info.Add(rang);
            if (!string.IsNullOrEmpty(note)) info.Add(note);
            else if (!d.HasValue && rang == null) info.Add(T("u.ea.bur.releve1"));
            p.tooltip = Typo(string.Join(" · ", info));
            return p;
        }

        /// <summary>KPI du pouls (Composants.Kpi) : variation sur la semaine quand il y a deux relevés, sinon « 1re semaine », plus rang, tendance, palier.</summary>
        static VisualElement Kp2(VisualElement k, double v, string l, List<double> serie, bool hausseBonne, string rang, string note)
        {
            double? d = serie != null && serie.Count >= 2 ? Math.Round(serie[serie.Count - 1] - serie[serie.Count - 2]) : (double?)null;
            return Composants.Kpi(k, Langue.Nombre(v, 0), l, delta: d, deltaTexte: d.HasValue ? T("u.ea.bur.sem", ("v", Math.Abs(d.Value))) : null, hausseBonne: hausseBonne,
                rang: rang, serie: serie != null && serie.Count >= 2 ? serie : null, note: note ?? (d.HasValue || rang != null ? null : T("u.ea.bur.releve1")));
        }

        /* ---------- relevé du pouls (P26 passe 2) : une ligne par semaine, gardée dans la sauvegarde (Partie.Autres « pouls »),
           6 semaines au plus. Affichage seulement : le cœur ne le lit jamais. ---------- */
        const int RELEVES = 6;

        internal static JsonObjet Releve(Carriere C, Equipe u)
        {
            var S = C.S;
            var o = S.Autres.Get("pouls") as JsonObjet;
            if (o == null) { o = new JsonObjet(); S.Autres["pouls"] = o; }
            int cle = S.Season * 100 + S.Week;
            var ro = u.Roster.Select(C.Pl).Where(p => p != null).ToList();
            var vals = new Dictionary<string, double>
            {
                ["n"] = C.M.TeamOvr(u), ["s"] = C.M.TrioSyn(u),
                ["m"] = ro.Count > 0 ? Math.Round(ro.Average(p => p.Mor)) : 0, ["f"] = ro.Count > 0 ? Math.Round(ro.Average(p => p.Fat)) : 0,
            };
            foreach (var p in ro) vals["j." + p.Id] = Math.Round(p.Mor);
            vals["fa"] = Math.Round(C.Presse().Fans); // passe 13 (jury 12, Flux) : humeur des fans, pour sa tendance
            var semaines = Liste(o, "w");
            bool meme = semaines.Count > 0 && (int)semaines[semaines.Count - 1] == cle;
            // les clés connues gardent leur historique ; une clé nouvelle (joueur arrivé) commence ici
            foreach (var kv in vals)
            {
                var l = Liste(o, kv.Key);
                if (meme && l.Count > 0) l[l.Count - 1] = kv.Value; else l.Add(kv.Value);
                Ecrire(o, kv.Key, l);
            }
            if (!meme) semaines.Add(cle);
            Ecrire(o, "w", semaines);
            // joueurs partis : leur courbe est retirée
            foreach (var kc in o.Cles.ToList()) if (kc.StartsWith("j.") && !vals.ContainsKey(kc)) o.Retirer(kc);
            return o;
        }

        static List<double> Liste(JsonObjet o, string k)
        {
            var l = new List<double>();
            if (o.Get(k) is JsonTableau t) foreach (var n in t.Elements) if (n is JsonNombre x) l.Add(x.V);
            return l;
        }

        static void Ecrire(JsonObjet o, string k, List<double> l)
        {
            var t = new JsonTableau();
            foreach (var v in l.Skip(Math.Max(0, l.Count - RELEVES))) t.Add(JsonNoeud.De(v));
            o[k] = t;
        }

        internal static List<double> Serie(JsonObjet h, string k) => h == null ? new List<double>() : Liste(h, k);

        static void Jauge(VisualElement p, string l, string cle, double v, Color? c)
        {
            var e = El(p, "kv");
            L(e, l, "kv-l");
            e.Add(new Barre(v, c));
            var n = new Compteur(cle, v); n.AddToClassList("kv-n"); e.Add(n);
        }

        /* ---------- classement de la région ---------- */
        static void Classement(VisualElement col, Carriere C, Equipe u)
        {
            var S = C.S;
            var rows = S.Teams.Valeurs().Where(t => t.Region == u.Region).OrderByDescending(t => t.Pts.Ss).ThenByDescending(t => t.Rep).ToList();
            var rk = new Dictionary<string, int>(); for (int i = 0; i < rows.Count; i++) rk[rows[i].Id] = i + 1;
            if (rkW != S.Week || rkS != S.Season) { rkPrev = rkCur ?? new Dictionary<string, int>(); rkCur = rk; rkW = S.Week; rkS = S.Season; }
            var c = El(col, "carte");
            Regie.Titre(c, T("bur.classement", ("r", Coeur.Carriere.Carriere.Reg(u.Region)?.Nom ?? u.Region)));
            int moi = rows.FindIndex(t => t.Id == S.User);
            // jury 4 : avant le premier point, une colonne de « 0 » ne dit rien : « — » et une phrase sur le premier tournoi
            bool vide = rows.All(t => t.Pts.Ss <= 0);
            // passe 16 (jury 15, n° 2 : carte propriétaire au ras du pli à 1600×900) : en densité 2 la phrase cède (EcransA.uss) et
            // reste en infobulle du titre
            if (vide) { var nx = NextInfo(S); c[0].tooltip = nx != null ? T("u.ea.bur.cx0", ("e", Regie.Semaine(nx.Value.i.L)), ("s", nx.Value.w + 1)) : T("u.cx.zero.court"); }
            if (vide) { var nx = NextInfo(S); L(c, nx != null ? T("u.ea.bur.cx0", ("e", Regie.Semaine(nx.Value.i.L)), ("s", nx.Value.w + 1)) : T("u.cx.zero.court"), "tiny", "mute", "cx-zero"); } // jury 8 : phrase courte (3 lignes à 720p)
            if (vide) { Favoris(c, C, rows, u); return; }
            for (int i = 0; i < Math.Min(6, rows.Count); i++) Ligne(c, rows[i], i, u, vide);
            if (moi >= 6) { Saut(c, moi - 6, 7); Ligne(c, rows[moi], moi, u, vide); }
        }

        /// <summary>
        /// Avant le premier point (jury 6 : 8 lignes de tirets) : la phrase du premier tournoi suffit comme état vide, puis les 3 favoris
        /// de la région par niveau d'équipe (écusson, note), et votre club à son rang de niveau s'il n'en fait pas partie.
        /// </summary>
        static void Favoris(VisualElement c, Carriere C, List<Equipe> rows, Equipe u)
        {
            var parNiveau = rows.Select(t => (t, n: EcC.Niveau(C, t))).OrderByDescending(x => x.n).ToList(); // passe 10 : niveau public (EcC.Niveau)
            L(c, T("u.ea.bur.favoris").ToUpperInvariant(), "t-surtitre", "ea-fav-t");
            for (int i = 0; i < parNiveau.Count; i++)
            {
                bool top = i < 3, moi = parNiveau[i].t.Id == u.Id;
                if (!top && !moi) continue;
                if (!top) Saut(c, i - 3, 4);
                var l = El(c, "b-rang", "ea-fav", "ds-pli"); if (moi) l.AddToClassList("moi");
                L(l, Place(RangNiveau(C, parNiveau[i].t).rang), "b-rn");
                l.Add(new Ecusson(parNiveau[i].t.Col[0], parNiveau[i].t.Col[1], "", 22));
                Composants.Ellipse(L(l, parNiveau[i].t.Name, "b-rnom"));
                if (moi) L(l, T("u.bur.vous"), "tag", "on", "b-vous");
                Composants.PastilleNote(l, parNiveau[i].n);
            }
        }

        /// <summary>
        /// Jury 7 (n° 23) : plus de « … » seul au milieu de la liste : un filet pointillé pleine largeur qui dit combien de clubs sont
        /// sautés (« 7 clubs »).
        /// </summary>
        /// Jury 11 (n° 18) : « 7 clubs » seul se lisait mal : les places sautées en clair (« 4e à 10e · 7 clubs »).
        static void Saut(VisualElement c, int n, int debut)
        {
            if (n <= 0) return;
            var s = El(c, "ligne", "ea-saut");
            var txt = n == 1 ? T("u.ea.bur.saut1", ("a", Place(debut))) : T("u.ea.bur.saut2", ("a", Place(debut)), ("b", Place(debut + n - 1)), ("n", n));
            El(s, "ea-saut-f"); L(s, txt, "t-legende", "ea-saut-t"); El(s, "ea-saut-f");
        }

        static void Ligne(VisualElement c, Equipe t, int i, Equipe u, bool vide = false)
        {
            var l = El(c, "b-rang", "ds-pli"); if (t.Id == u.Id) l.AddToClassList("moi");
            // jury 5 : avant le premier point, un rang « 1 à 5 » ne veut rien dire (ordre de réputation) : « — » et l'ordre en infobulle
            var rn = L(l, vide ? "—" : (i + 1).ToString(), "b-rn"); if (vide) rn.tooltip = T("u.ea.bur.ordre");
            l.Add(new Ecusson(t.Col[0], t.Col[1], "", 22));
            L(l, t.Name, "b-rnom");
            // le club du joueur marqué « VOUS » : un club au nom voisin (Ember Team, Ember Collective) ne se confond plus avec le vôtre
            if (t.Id == u.Id) L(l, T("u.bur.vous"), "tag", "on", "b-vous");
            int d = rkPrev.TryGetValue(t.Id, out var av) ? av - (i + 1) : 0;
            L(l, d > 0 ? "▲" + d : d < 0 ? "▼" + (-d) : "", "b-mv", d > 0 ? "good" : "bad");
            var pts = L(l, vide ? "—" : Coeur.Carriere.Carriere.NombreJs(t.Pts.Ss), "b-pts"); if (vide) pts.AddToClassList("rx-inconnu");
        }

        /* ---------- objectif du propriétaire (objCarte) ---------- */
        static void Objectif(VisualElement col, Carriere C)
        {
            var S = C.S; var e = C.ObjEtat();
            double conf = Math.Round(S.Board.Conf); double tr = conf - Math.Round(S.Board.C0 ?? conf);
            var c = El(col, "carte"); c.style.marginTop = 16;
            var t = Regie.Titre(c, T("bur.obj"));
            var (cls, sym, txt) = e.Ok ? ("good", "✓", T("bur.obj.atteint")) : e.N > 0 ? (e.Risque ? "bad" : "warn", "◷", T("bur.obj.encours")) : ("bad", "✕", T("bur.obj.manque"));
            L(t, sym + " " + txt, "tag", "etat-" + cls);
            // passe 15 (jury 13 : « carte Objectif rognée par le fondu, Confiance stable cette saison sous le pli ») : carte plus basse.
            // L'anneau passe de 104 à 72 px et porte sous lui la confiance et sa tendance (« ▲ +3 », « = stable ») : une ligne de
            // moins dans le texte ; la ligne du contrat (déjà au Profil) cède en densité 2 et à 720p.
            var r = El(c, "ligne-haut", "ea-obj");
            var ca = El(r, "col", "ea-obj-conf");
            ca.Add(new Anneau(conf, conf > 55 ? Bon : conf > 30 ? Moyen : Mauvais, 72));
            string phrase = T("bur.confiance") + " " + (tr != 0 ? (tr > 0 ? "▲ +" : "▼ ") + T("bur.cettesaison", ("n", tr)) : T("bur.stable"));
            ca.tooltip = phrase;
            L(ca, T("bur.confiance"), "t-legende", "ea-obj-conf-l");
            var tl = L(ca, tr != 0 ? (tr > 0 ? "▲ +" : "▼ ") + tr : T("u.ea.bur.conf.stable"), "t-legende", "ea-obj-conf-v");
            tl.AddToClassList(tr > 0 ? "good" : tr < 0 ? "bad" : "mute");
            var d = El(r, "col"); d.style.marginLeft = 16; d.style.flexShrink = 1; d.style.flexGrow = 1;
            L(d, Langue.Coeur(S.Board.Obj.Text), "gras", "para");
            L(d, Langue.Coeur(e.Fait) + (e.Ok ? "" : " · " + Langue.Coeur(e.Txt)), "tiny", "mute", "t-retour");
            if (e.Risque) L(d, e.Fin ? T("bur.risque.fin") : T("bur.risque.licencie"), "petit", "bad", "gras").style.marginTop = 4;
            var fin = C.ContratFin();
            if (S.Contrat != null) L(d, T("bur.contrat", ("s", Coeur.Carriere.Carriere.NombreJs(S.Contrat.Sal).Replace('.', ','))) + ", " + (fin <= S.Season ? T("bur.contrat.fin") : T("bur.contrat.jusqua", ("n", fin))), "tiny", "mute", "ea-obj-contrat").style.marginTop = 4;
            if (S.Troph.Count > 0) L(d, "★ " + T(S.Troph.Count > 1 ? "bur.titres" : "bur.titre", ("n", S.Troph.Count)), "petit").style.marginTop = 4;
        }

        /* ---------- actu et messages ---------- */
        static void Actu(VisualElement ec, Carriere C)
        {
            var S = C.S; var j = Jeu.I;
            // passe 21 (objectif 10 : tout tient sans défiler) : l'actu reprend les messages (onglet Messages, compteur de non-lus dans la
            // sous-navigation) ; en 720p elle n'est pas construite, et à 1600×900 la densité de niveau 2 la retire (.ea-actu-bloc)
            if (Composants.Compact) return;
            ec = El(ec, "ea-actu-bloc");
            var st = El(ec, "ligne"); st.style.marginTop = 24; st.style.marginBottom = 10;
            L(st, T("bur.actu").ToUpperInvariant(), "b-surtitre");
            Sp(st);
            int nl = S.Inbox.Count(m => !m.Read);
            B(st, T("bur.boite") + (nl > 0 ? " " + T("bur.nonlus", ("n", nl)) : ""), () => Regie.Ouvrir("msg"), "lien");
            var g = El(ec, "b-actus");
            var lst = S.Inbox.Take(4).ToList();
            if (lst.Count == 0) Composants.EtatVideLigne(g, "msg", T("bur.aucunmsg"));
            foreach (var m in lst)
            {
                var w = MsgWho(m); var mm = m;
                var e = El(g, "carte", "b-actu");
                if (!m.Read) e.AddToClassList("nl");
                e.style.borderTopColor = w.couleur;
                var h = El(e, "ligne");
                var tg = L(h, MsgCatNom(w.cat), "b-cat"); tg.style.color = w.couleur;
                Sp(h); L(h, T("msg.date", ("s", m.S), ("n", m.W + 1)), "tiny");
                L(e, Composants.Elision(Langue.Coeur(m.Title)), "b-tt");
                L(e, Composants.Elision(Langue.Coeur(m.Body)), "mute", "petit", "b-ab");
                if (m.Act != null && m.Act.Type == "offer" && m.Act.Done != true) L(e, T("bur.reponse"), "tag", "on").style.alignSelf = Align.FlexStart;
                Composants.Cliquable(e, () => { if (!mm.Read) { mm.Read = true; j.Sauver(); j.Afficher(new Bureau(), false); } }); // passe 21 : focusable
            }
        }

        /* ---------- aides d'affichage de js/ecrans/base.js et messages.js ---------- */
        internal static (int w, Semaine i)? NextInfo(Partie S)
        {
            // Un tournoi démarre en entrant dans sa semaine : sans tournoi en cours, celui de la semaine est déjà joué.
            int w0 = S.Event == null && S.Week < Coeur.Carriere.Carriere.CAL.Length && Coeur.Carriere.Carriere.Wk(S.Week).Ev != null ? S.Week + 1 : S.Week;
            for (int w = w0; w < Coeur.Carriere.Carriere.CAL.Length; w++) { var i = Coeur.Carriere.Carriere.Wk(w); if (i.Ev != null) return (w, i); }
            return null;
        }

        static int Unc(Carriere C, string pid) => (int)Outils.RoundJs((100 - C.Know(pid)) / 100 * 9);

        internal static int? EstTeam(Carriere C, Equipe t)
        {
            if (t.Starters.Count == 0 || t.Starters.Average(id => C.Know(id)) < 25) return null;
            return (int)Outils.RoundJs(t.Starters.Average(id => { var p = C.Pl(id); return MoteurMatch.Ovr(p) + p.Nz[0] * Unc(C, id) * 1.5; }));
        }

        static int? WinOdds(Carriere C, Equipe u, Equipe o)
        {
            var e = EstTeam(C, o); if (e == null) return null;
            double d = C.M.TeamOvr(u) + (C.M.TrioSyn(u) - 50) / 10.0 - e.Value;
            return (int)Outils.RoundJs(Outils.Clamp(100 / (1 + MathsJs.Exp(-d / 4)), 3, 97));
        }

        static readonly Regex RX_COMP = new Regex("BUT|Open|Major|Mondial|s’impose|Qualif|tournoi|match", RegexOptions.IgnoreCase),
            RX_MERC = new Regex("recrute|Transfert|quitte|académie|contrat", RegexOptions.IgnoreCase),
            RX_FIN = new Regex("sponsor|budget|€", RegexOptions.IgnoreCase),
            RX_EQ = new Regex("moral|fatigue|blessure|forme", RegexOptions.IgnoreCase);
        static readonly Color Mute = new Color32(0x8e, 0x9b, 0xb1, 0xff), Cyan = new Color32(0x3f, 0xd8, 0xff, 0xff), Violet = new Color32(0xb0, 0x7c, 0xff, 0xff), Rose = new Color32(0xff, 0x7a, 0xc6, 0xff);

        /// <summary>msgWho : qui écrit et dans quelle rubrique (valeurs internes en français, textes par msgCatNom / msgDeNom).</summary>
        internal static (string de, Color couleur, string cat) MsgWho(Message m)
        {
            string t = m.Title + " " + m.Body;
            if (m.Monde == true) return ("Rédaction", Mute, "Actu");
            // vestiaire (P11) : c'est le joueur qui écrit
            if (m.Act != null && m.Act.Type == "vest") return (Jeu.I?.C?.Pl(m.Act.Pid)?.Nom ?? "Vestiaire", Violet, "Vestiaire");
            // presse (P12) : conférences et articles à la une, signés par le média
            if (m.Act != null && m.Act.Type == "presse") return (Carriere.MediaNom(PresseUi.MediaDe(Jeu.I?.C, m)) ?? "Presse", Rose, "Presse");
            if (MessagesLotC.Qui(m) is var lc && lc != null) return lc.Value; // lot C : carrière, académie, commercial, histoire
            if (m.Act != null && m.Act.Type == "mgrCtr") return ("Propriétaire", Moyen, "Offre");
            if (m.Act != null && m.Act.Type == "offer") return ("Directeur sportif", Dessin.Club, "Offre");
            if (RX_COMP.IsMatch(m.Title)) return ("Analyste", Cyan, "Compétition");
            if (RX_MERC.IsMatch(t)) return ("Directeur sportif", Dessin.Club, "Mercato");
            if (RX_FIN.IsMatch(t)) return ("Manager commercial", Bon, "Finances");
            if (RX_EQ.IsMatch(t)) return ("Préparateur", Moyen, "Équipe");
            return ("Direction", Mute, "Info");
        }

        static readonly Dictionary<string, string> MSGC = new Dictionary<string, string> { ["Actu"] = "actu", ["Offre"] = "offre", ["Urgent"] = "urgent", ["Fatigue"] = "fatigue", ["Contrat"] = "contrat", ["Contrats"] = "contrats", ["Compétition"] = "comp", ["Mercato"] = "mercato", ["Finances"] = "fin", ["Équipe"] = "equipe", ["Info"] = "info", ["Vestiaire"] = "vest", ["Presse"] = "presse", ["Carrière"] = "carr", ["Académie"] = "acad", ["Commercial"] = "com", ["Histoire"] = "hist" };
        static readonly Dictionary<string, string> MSGW = new Dictionary<string, string> { ["Coach"] = "coach", ["Rédaction"] = "redac", ["Propriétaire"] = "proprio", ["Directeur sportif"] = "ds", ["Analyste"] = "analyste", ["Manager commercial"] = "commercial", ["Préparateur"] = "prep", ["Direction"] = "direction", ["Vestiaire"] = "vest", ["Presse"] = "presse", ["Agent"] = "agent", ["Fédération"] = "fede", ["Formateur"] = "formateur", ["Recruteur"] = "recruteur" };
        internal static string MsgCatNom(string c) => (MSGC.TryGetValue(c, out var k) ? T(Langue.Existe("u.msg.cat." + k) ? "u.msg.cat." + k : "msg.cat." + k) : c).ToUpperInvariant();
        internal static string MsgDeNom(string w) => MSGW.TryGetValue(w, out var k) ? T(Langue.Existe("u.msg.de." + k) ? "u.msg.de." + k : "msg.de." + k) : w;
    }
}
