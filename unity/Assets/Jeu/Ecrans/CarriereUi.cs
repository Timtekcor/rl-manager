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
    /// <summary>
    /// Onglet Bureau › Carrière (P19, #425) : la carrière du manager. Réputation (anneau, courbe, journal des changements), contrat et
    /// démission ; offres d'autres clubs (approche, entretien en 3 questions, contrat) ; palmarès personnel (clubs, titres, distinctions,
    /// records) ; sélection nationale et Coupe des nations ; la scène des managers (carrousel de l'ordinateur).
    /// </summary>
    public sealed class CarriereEcran : Ecran
    {
        /// <summary>Vue : profil, offres, palmares, selection, scene.</summary>
        public static string Vue = "profil";
        /// <summary>Joueurs cochés pour la sélection nationale (avant validation).</summary>
        static readonly List<string> choix = new List<string>();

        public override VisualElement Construire()
        {
            var j = Jeu.I; var C = j.C; var u = C.U();
            var racine = El("col", "bureau");
            Regie.Entete(racine, C, u, "carr");
            var ec = new ScrollView { verticalScrollerVisibility = ScrollerVisibility.Hidden, horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            ec.AddToClassList("ecran"); racine.Add(ec);
            int no = C.OffresEnCours().Count; var sel = C.SelectionDuManager();
            LotC.Tete(ec, T("u.mg.titre"), T("u.mg.d"),
                new[] { ("profil", T("u.mg.v.profil")), ("offres", T("u.mg.v.offres") + (no > 0 ? " (" + no + ")" : "")), ("palmares", T("u.mg.v.palmares")),
                    ("selection", T("u.mg.v.selection") + (sel != null && sel.Attente ? " (1)" : "")), ("scene", T("u.mg.v.scene")) },
                Vue, v => { Vue = v; Rafraichir(); });
            Hero(ec, C, u);
            if (Vue == "offres") Offres(ec, C);
            else if (Vue == "palmares") Palmares(ec, C);
            else if (Vue == "selection") Selection(ec, C);
            else if (Vue == "scene") Scene(ec, C);
            else Profil(ec, C, u);
            Regie.Cascade(racine);
            LotC.FocusEcran(this, racine);
            return racine;
        }

        /* ---------- bandeau du manager ---------- */

        static void Hero(VisualElement ec, Carriere C, Equipe u)
        {
            var e = C.Mgr(); double rep = C.ReputationManager();
            var h = El(ec, "carte", "lc-hero");
            h.Add(new FondBandeau(u.Col[0], "#121925"));
            var l = El(h, "ligne", "lc-hero-l");
            // jury 7 (n° 12) : l'anneau dit ce qu'il mesure (la réputation du club, dans l'en-tête, est un autre chiffre)
            var ca = El(l, "col", "ea-mg-anneau");
            var an = new Anneau(rep, Dessin.Club, 112, "rep-manager"); ca.Add(an);
            L(ca, T("u.ea.mg.anneau"), "t-legende", "ea-mg-anneau-l");
            var tx = El(l, "col"); tx.style.marginLeft = 18; tx.style.flexGrow = 1; tx.style.flexShrink = 1;
            L(tx, T("u.mg.surtitre").ToUpperInvariant(), "b-surtitre");
            L(tx, string.IsNullOrEmpty(C.S.Man) ? T("u.mg.vous") : C.S.Man, "titre");
            var r = El(tx, "ligne");
            L(r, T(C.ReputationManagerCle()), "tag", "on");
            L(r, T("u.mg.club", ("c", u.Name)), "petit").style.marginLeft = 10;
            var kp = El(l, "ligne", "lc-hero-k");
            var pm = C.PalmaresDuManager();
            // jury 7 (n° 13) : « 1 SAISONS » en saison 2 : saisons TERMINÉES, accordées
            Chiffre(kp, pm.Records.Saisons.ToString(), T("u.ea.mg.k.saisons", ("n", pm.Records.Saisons)));
            Chiffre(kp, pm.Records.Titres.ToString(), T("u.mg.k.titres"));
            Chiffre(kp, pm.Records.SeriesJouees > 0 ? LotC.Dec(pm.Records.PctVictoires) + " %" : "—", T("u.mg.k.victoires"));
            // jury 6 : une seule réputation à l'écran, celle du manager (0 à 100, l'anneau). Le 4e chiffre dit d'où elle vient
            // (écart depuis la prise de fonctions), plus un « max. » plus grand que l'anneau qui semblait le contredire.
            // jury 10 (n° 6) : « ±0 » sous une courbe qui va de 10 à 9 : Rep0 est remis à zéro à chaque fin de saison (Coeur). Une
            // seule source : le premier point de la courbe (l'arrivée) et l'anneau, arrondis comme les étiquettes de la courbe.
            double depart = e != null && e.Courbe.Count > 0 ? e.Courbe[0].Rep : e?.Rep0 ?? rep;
            double ecart = e != null ? Math.Round(rep) - Math.Round(depart) : 0;
            // jury 7 (n° 14) : plus de « = » seul en guise de valeur : « ±0 » (stable) en gris
            Chiffre(kp, ecart == 0 ? "±0" : LotC.Signe(ecart), T("u.ea.mg.depuis"), ecart > 0 ? "good" : ecart < 0 ? "bad" : "mute");
            an.tooltip = T("u.ea.mg.rep.bulle", ("n", Math.Round(rep)), ("m", Math.Round(e?.RepMax ?? rep)));
        }

        /// <summary>Ligne libellé à gauche / valeur à droite de la carte Contrat (jury 7, n° 15 : une valeur longue ne colle plus son libellé).</summary>
        static Label Kv(VisualElement parent, string nom, string val, string classe = null)
        {
            var l = El(parent, "ligne", "lc-kv", "ea-kv");
            L(l, nom, "petit", "mute", "ea-kv-n");
            var v = L(l, val, "gras", "petit", "ea-kv-v"); if (classe != null) v.AddToClassList(classe);
            return v;
        }

        static void Chiffre(VisualElement p, string v, string n, string classe = null)
        { var c = El(p, "col", "lc-chiffre"); var lv = L(c, v, "chiffre"); if (classe != null) lv.AddToClassList(classe); L(c, n, "tiny", "ea-mg-chiffre-l"); }

        /* ---------- profil ---------- */

        void Profil(VisualElement ec, Carriere C, Equipe u)
        {
            var e = C.Mgr(); var S = C.S;
            var rx = El(ec, "ligne-haut", "lc-duo", "lc-etire"); // jury 7 (n° 16) : les deux colonnes finissent à la même hauteur
            // passe 13 (jury 12, n° 34 et 35) : courbe de trois points sur 1 100 px, presque plate, et « Ce qui la fait monter » sous
            // le pli : la courbe et le journal côte à côte (trois colonnes de même hauteur avec le contrat), courbe annotée
            var gc = El(rx, "ligne", "lc-g", "a13-mg-g");
            var g = LotC.Carte(gc, T("u.mg.courbe"));
            var pts = e?.Courbe.Select(x => x.Rep).ToList() ?? new List<double>();
            pts.Add(C.ReputationManager());
            // échelle resserrée autour des valeurs (par dizaines, au moins 20 points d'écart) : une réputation de 9 ne se lit plus
            // comme « 0 » au pied d'une échelle de 0 à 100 ; le même chiffre que l'anneau du bandeau
            double mn = pts.Count > 0 ? pts.Min() : 0, mx = pts.Count > 0 ? pts.Max() : 0;
            // passe 13 : échelle de 10 points au moins (par cinq) : un point perdu se voit (10 % de la hauteur, plus 5 %)
            double yb = Math.Max(0, Math.Floor((mn - 3) / 5) * 5), yh = Math.Min(100, Math.Ceiling((mx + 3) / 5) * 5);
            if (yh - yb < 10) { if (yb + 10 <= 100) yh = yb + 10; else yb = 90; }
            // jury 8 (n° 12 et 14) : une ligne plate « vers 10,5 » sous un anneau « 9 », et des paliers posés sous l'axe sans repère :
            // un point ÉTIQUETÉ par relevé (prise de fonctions, fin de chaque saison, aujourd'hui = la valeur de l'anneau), sans aire,
            // et les paliers dessinés en bandes horizontales dans le graphique
            var etq = new List<string>();
            // passe 13 (jury 12, n° 34) : chaque point de fin de saison et « Aujourd'hui » disent ce qui a fait bouger la réputation
            // (raison du journal la plus forte de la saison, et le total de la saison)
            var journal = e?.Journal ?? new List<LigneRep>();
            string Annot(int s)
            {
                var js = journal.Where(x => x.S == s && x.D != 0).ToList(); if (js.Count == 0) return "";
                var m = js.OrderByDescending(x => Math.Abs(x.D)).First(); string tot = LotC.Signe(js.Sum(x => x.D));
                return "\n" + (js.Count == 1 ? T("u.a13.mg.annot1", ("r", Langue.Existe(m.Cle) ? T(m.Cle) : m.Cle), ("d", tot)) : T("u.a13.mg.annotn", ("n", js.Count), ("d", tot)));
            }
            foreach (var x in e?.Courbe ?? new List<PointRep>()) etq.Add(etq.Count == 0 ? T("u.ea.mg.c.debut", ("s", x.S)) : T("u.ea.mg.c.fin", ("s", x.S)) + Annot(x.S));
            bool finVue = e != null && e.Courbe.Count > 1 && e.Courbe[e.Courbe.Count - 1].S == S.Season;
            etq.Add(T("u.ea.mg.c.auj") + (finVue ? "" : Annot(S.Season)));
            g.Add(new CourbeReputation(pts, etq, yb, yh, C.ReputationManagerCle()));
            // jury 7 (n° 11) : la légende dit l'échelle réellement dessinée (avant : « sur 100 » sous un axe de 0 à 20)
            var bas = El(g, "ligne", "ea-mg-courbe-bas");
            L(bas, T("u.ea.mg.courbe.d", ("a", yb), ("b", yh)), "t-legende", "t-retour").style.flexGrow = 1; // jury 11 (n° 55) : une seule échelle (axe zoomé, sur 100)

            var d = El(rx, "col", "lc-d");
            var ct = LotC.Carte(d, T("u.mg.contrat"));
            if (S.Contrat != null)
            {
                // jury 10 (n° 7) : « échu (fin de saison 1) » en saison 2 avec un salaire et un objectif actifs. État réel (Coeur,
                // Club.ContratFinSaison / ContratAuto) : à la fin du contrat le propriétaire propose une prolongation ; l'ancien contrat
                // court tant qu'elle attend, et sans réponse elle est signée d'office au passage en semaine 4 (S.Week ≥ 3).
                var offre = S.Inbox.FirstOrDefault(x => x.Act != null && x.Act.Type == "mgrCtr" && x.Act.Done != true);
                if (S.Contrat.Attente == true || offre != null)
                {
                    var pl = El(ct, "ligne", "ea-mg-prolong");
                    L(pl, T("u.ea.mg.prolong"), "tag", "ea-tag-warn");
                    Sp(pl);
                    B(pl, T("u.ea.mg.voirmsg") + " →", () => { if (offre != null) Messages.Sel = offre.Id; Jeu.I.Afficher(new Messages()); }, "lien", "ea-mg-lien");
                    if (offre != null)
                    {
                        Kv(ct, T("u.ea.mg.offre"), T("u.ea.mg.offre.v", ("n", offre.Act.Dur), ("s", S.Season + offre.Act.Dur - 1)));
                        Kv(ct, T("u.ea.mg.offre.sal"), Carriere.Keur(offre.Act.Sal * 1000) + " " + T("u.mg.parmois"));
                        L(ct, S.Week >= 2 ? T("u.ea.mg.tacite.1") : T("u.ea.mg.tacite", ("w", 4)), "t-legende", "t-retour", "ea-mg-tacite");
                    }
                    Kv(ct, T("u.ea.mg.sal.actuel"), Carriere.Keur(S.Contrat.Sal * 1000) + " " + T("u.mg.parmois"));
                }
                else
                {
                    Kv(ct, T("u.mg.contrat.fin"), T("u.ac.saison", ("s", C.ContratFin() ?? S.Season)));
                    Kv(ct, T("u.mg.contrat.sal"), Carriere.Keur(S.Contrat.Sal * 1000) + " " + T("u.mg.parmois"));
                }
            }
            if (S.Board != null)
            {
                Kv(ct, T("u.mg.confiance"), Math.Round(S.Board.Conf) + " %", S.Board.Conf >= 50 ? "good" : S.Board.Conf >= 30 ? null : "bad");
                // jury 8 (n° 15) : l'objectif sur toute la largeur (libellé au-dessus), plus sur deux lignes serrées à droite
                if (S.Board.Obj != null)
                {
                    var ob = El(ct, "col", "lc-kv", "ea-mg-obj");
                    L(ob, T("u.mg.objectif"), "petit", "mute");
                    L(ob, Langue.Coeur(S.Board.Obj.Text), "gras", "petit", "t-retour");
                }
            }
            var bl = C.BlocageChangement();
            var act = El(ct, "ligne", "lc-actions");
            var dem = LotC.Confirmer(act, T("u.mg.demission"), () =>
            {
                var r = C.Demissionner();
                if (LotC.Res(r)) { Jeu.I.Toast(T("u.mg.demission.ok", ("r", LotC.Signe(r.DRep)))); Jeu.I.Afficher(new Bureau()); }
            }, "btn", "g", "s", "ea-contour-rouge"); // jury 7 (n° 15) : contour rouge, le second appui confirme
            if (bl != null) { if (dem is Button db) Composants.Desactiver(db, T(bl)); else dem.SetEnabled(false); L(ct, T(bl), "t-legende", "t-retour"); }
            else dem.tooltip = T("u.mg.demission.d"); // passe 11 : la mise en garde passe en infobulle, la carte tient au-dessus du pli

            ct.AddToClassList("ea-etire");
            var jr = LotC.Carte(gc, T("u.mg.journal")); jr.AddToClassList("ea-etire"); jr.AddToClassList("a13-mg-journal");
            var lignes = e?.Journal.Take(10).ToList() ?? new List<LigneRep>();
            if (lignes.Count == 0) Composants.EtatVideLigne(jr, "journal", T("u.mg.journal.vide")); // passe 21 : état vide illustré
            foreach (var x in lignes)
            {
                var l = El(jr, "ligne", "lc-row");
                L(l, T("msg.date", ("s", x.S), ("n", x.W + 1)), "tiny").style.width = 124;
                L(l, Langue.Existe(x.Cle) ? T(x.Cle) : x.Cle, "petit").style.flexGrow = 1;
                L(l, LotC.Signe(x.D), "gras", x.D >= 0 ? "good" : "bad");
            }
            // jury 11 (n° 56) : une seule ligne dans une carte étirée (240 px vides) : tant que le journal est court, ce qui fait
            // monter et baisser la réputation (raisons du journal, mêmes libellés)
            if (lignes.Count < 4)
            {
                var gx = El(jr, "col", "ea-mg-leviers");
                Leviers(gx, T("u.ea.mg.lev.plus"), "good", "titre.open", "titre.major", "titre.worlds", "objectif", "exploit", "conference");
                Leviers(gx, T("u.ea.mg.lev.moins"), "bad", "objectif.rate", "oubli", "conference.manquee", "licencie", "demission");
            }
            // passe 15 (jury 13, n° 7 : « ~140 px vides » sous le journal) : le prochain palier de réputation, en vraies données (même
            // valeur que l'anneau, mêmes noms de paliers que la courbe), avec sa jauge
            double rp = C.ReputationManager(); int ip = Array.FindIndex(Carriere.PALIERS_REP, x => rp < x);
            var pb = El(jr, "col", "ea-mg-palier");
            if (ip >= 0)
            {
                int seuil = Carriere.PALIERS_REP[ip], bas0 = ip == 0 ? 0 : Carriere.PALIERS_REP[ip - 1];
                L(pb, T("u.ea.mg.palier", ("p", T("mgr.rep." + (ip + 2))), ("s", seuil)), "t-legende", "mute");
                var lp = El(pb, "ligne", "ea-mg-palier-l");
                lp.Add(new Barre(Math.Max(0, Math.Min(100, (rp - bas0) / Math.Max(1, seuil - bas0) * 100)), Dessin.Club));
                L(lp, T("u.ea.mg.palier.reste", ("n", (int)Math.Ceiling(seuil - rp))), "t-legende", "ea-mg-palier-n");
            }
            else L(pb, T("u.ea.mg.palier.max"), "t-legende", "mute");
        }

        static void Leviers(VisualElement p, string titre, string classe, params string[] raisons)
        {
            L(p, titre, "t-legende", "mute", "ea-mg-lev-t");
            var r = El(p, "ligne", "ea-mg-lev");
            foreach (var k in raisons) L(r, T("mgr.raison." + k), "tag", "ea-mg-lev-" + classe);
        }

        /* ---------- offres d'emploi ---------- */

        void Offres(VisualElement ec, Carriere C)
        {
            var en = C.OffresEnCours();
            var c = LotC.Carte(ec, T("u.mg.offres"), C.ReputationManager() < Carriere.REP_OFFRES ? T("u.mg.offres.seuil", ("n", Carriere.REP_OFFRES)) : null);
            if (en.Count == 0) LotC.Vide(c, "carr", T("u.mg.offres.vide"), T("u.mg.offres.vide.d"));
            foreach (var o in en) CarteOffre(c, C, o, Rafraichir);
            var hist = C.OffresRecues().Where(o => !en.Contains(o)).Take(10).ToList();
            if (hist.Count > 0)
            {
                var h = LotC.Carte(ec, T("u.mg.offres.hist"));
                foreach (var o in hist)
                {
                    var t = C.Team(o.Club);
                    var l = El(h, "ligne", "lc-row");
                    l.Add(LotC.Ecu(C, o.Club, 26));
                    L(l, t?.Name ?? "—", "gras").style.marginLeft = 10;
                    L(l, "  " + T("msg.date", ("s", o.S), ("n", o.W + 1)), "tiny").style.flexGrow = 1;
                    LotC.Etat(l, T("mgr.etape." + o.Etape), o.Etape == "acceptee" ? 1 : o.Etape == "declinee" || o.Etape == "expiree" ? 0 : -1);
                }
            }
        }

        /// <summary>Une offre d'emploi et ses actions selon l'étape (aussi dans Messages).</summary>
        public static void CarteOffre(VisualElement parent, Carriere C, OffreEmploi o, Action apres)
        {
            var t = C.Team(o.Club); if (t == null) return;
            var c = El(parent, "col", "lc-offre");
            var h = El(c, "ligne");
            h.Add(LotC.Ecu(C, t.Id, 44));
            var tx = El(h, "col"); tx.style.marginLeft = 12; tx.style.flexGrow = 1; tx.style.flexShrink = 1;
            L(tx, t.Name, "titre-2");
            L(tx, LotC.Region(t.Region) + " · " + T("u.mg.rep.club", ("n", Math.Round(t.Rep))) + " · " + T("mgr.profil." + Carriere.ProfilClub(t)), "tiny");
            var et = El(h, "col"); et.style.alignItems = Align.FlexEnd;
            LotC.Etat(et, T("mgr.etape." + o.Etape), 0);
            int reste = o.Expire - C.SemAbs;
            if (reste >= 0) L(et, T("u.mg.expire", ("n", LotC.Semaines(Math.Max(1, reste)))), "tiny").style.marginTop = 4;
            // les trois étapes, l'actuelle allumée
            var pas = El(c, "ligne", "lc-etapes");
            foreach (var k in new[] { "approche", "entretien", "offre" })
            {
                var p = L(pas, T("mgr.etape." + k), "lc-etape");
                if (k == o.Etape) p.AddToClassList("on");
                else if (Array.IndexOf(new[] { "approche", "entretien", "offre" }, k) < Array.IndexOf(new[] { "approche", "entretien", "offre" }, o.Etape)) p.AddToClassList("fait");
            }
            var act = El(c, "ligne", "lc-actions");
            var id = o.Id;
            if (o.Etape == "approche")
            {
                L(c, T("u.mg.approche.d"), "petit", "mute");
                B(act, T("u.mg.entretien.oui"), () => LotC.Res(C.RepondreApproche(id, true), () => { Jeu.I.Toast(T("u.mg.entretien.ok")); apres?.Invoke(); }), "go", "s");
                B(act, T("u.mg.decliner"), () => LotC.Res(C.RepondreApproche(id, false), apres), "btn", "g", "s");
            }
            else if (o.Etape == "entretien")
            {
                L(c, T("u.mg.entretien.d"), "petit", "mute");
                B(act, T("u.mg.entretien.passer"), () => CarriereUi.Entretien(id, apres), "go", "s");
            }
            else if (o.Etape == "offre")
            {
                var k = El(c, "kpis");
                LotC.Kpi(k, T("u.mg.saisons", ("n", o.Dur)), T("u.mg.duree"));
                LotC.Kpi(k, Carriere.Keur(o.Sal * 1000), T("u.mg.parmois"));
                LotC.Kpi(k, Math.Round(o.Conf) + " %", T("u.mg.confiance"));
                if (o.Obj != null) L(c, T("u.mg.objectif.v", ("o", Langue.Coeur(o.Obj))), "petit");
                var bl = C.BlocageChangement();
                var oui = B(act, T("u.mg.signer", ("c", t.Name)), () =>
                {
                    var r = C.RepondreOffreEmploi(id, true);
                    if (LotC.Res(r)) { Jeu.I.Toast(T("u.mg.signe", ("c", t.Name))); Jeu.I.Afficher(new Bureau()); }
                }, "go", "s");
                if (bl != null) { Composants.Desactiver(oui, T(bl)); L(c, T(bl), "t-legende", "bad"); }
                LotC.Confirmer(act, T("u.mg.refuser"), () => LotC.Res(C.RepondreOffreEmploi(id, false), apres));
                L(c, T("u.mg.offre.d"), "tiny", "mute");
            }
            foreach (var b in act.Children()) b.style.marginRight = 8;
        }

        /* ---------- palmarès ---------- */

        static void Palmares(VisualElement ec, Carriere C)
        {
            var pm = C.PalmaresDuManager(); var r = pm.Records;
            var kp = LotC.Kpis(ec);
            LotC.Kpi(kp, r.SeriesGagnees + "/" + r.SeriesJouees, T("u.mg.k.series"));
            LotC.Kpi(kp, r.MeilleureSerie.ToString(), T("u.mg.k.serie"), r.MeilleureSerie > 0 ? T("u.mg.k.serie.d", ("s", r.MeilleureSerieS), ("c", r.MeilleureSerieClub ?? "")) : null);
            LotC.Kpi(kp, r.Majors + " · " + r.Mondiaux, T("u.mg.k.majors"));
            LotC.Kpi(kp, r.Exploits.ToString(), T("u.mg.k.exploits"), r.ExploitAdv != null ? T("u.mg.k.exploit.d", ("a", r.ExploitAdv), ("n", r.ExploitEcart)) : null);
            LotC.Kpi(kp, r.MeilleurManager + " · " + r.CoupesNations, T("u.mg.k.distinctions"));

            var rx = El(ec, "ligne-haut", "lc-duo", "lc-etire"); // jury 7 (n° 16) : les deux colonnes finissent à la même hauteur
            var cl = LotC.Carte(rx, T("u.mg.clubs"), r.Clubs.ToString(), "lc-g");
            var en = El(cl, "ligne", "lc-en");
            L(en, T("u.mg.c.club"), "tiny").style.flexGrow = 1;
            foreach (var (n, w) in new[] { (T("u.mg.c.saisons"), 90), (T("u.mg.c.vd"), 70), (T("u.mg.c.titres"), 70), (T("u.mg.c.obj"), 100), (T("u.mg.c.sortie"), 160) }) { var h = L(en, n, "tiny"); h.style.width = w; h.style.flexShrink = 0; h.style.paddingRight = 8; }
            foreach (var p in pm.Clubs.AsEnumerable().Reverse())
            {
                var l = El(cl, "ligne", "lc-row"); if (p.Fin == 0) l.AddToClassList("me");
                l.Add(LotC.Ecu(C, p.Club, 24));
                L(l, p.Nom, "gras").style.flexGrow = 1; l[1].style.marginLeft = 8;
                L(l, p.Fin == 0 ? T("u.mg.c.depuis", ("s", p.Debut)) : p.Fin != p.Debut ? T("u.mg.c.de_a", ("a", p.Debut), ("b", p.Fin)) : T("u.mg.c.une", ("s", p.Debut)), "petit").style.width = 90;
                L(l, p.V + "–" + p.D, "petit").style.width = 70;
                L(l, p.Titres.ToString(), "gras").style.width = 70;
                L(l, p.ObjN > 0 ? p.ObjOk + "/" + p.ObjN : "—", "petit").style.width = 100;
                L(l, T("mgr.sortie." + (p.Sortie ?? "encours")), "tiny").style.width = 160;
            }
            if (pm.Clubs.Count == 0) Composants.EtatVideLigne(cl, "carr", T("u.mg.clubs.vide"));

            var d = El(rx, "col", "lc-d");
            var ti = LotC.Carte(d, T("u.mg.titres"), pm.Titres.Count.ToString());
            if (pm.Titres.Count == 0) LotC.Vide(ti, "comp", T("u.mg.titres.vide"), T("u.mg.titres.vide.d"));
            foreach (var t in pm.Titres.Take(12))
            {
                var l = El(ti, "ligne", "lc-row");
                L(l, T("u.ac.saison", ("s", t.S)), "tiny").style.width = 104;
                L(l, Regie.Epreuve(t.Nom), "gras", "petit").style.flexGrow = 1;
                L(l, t.NomClub ?? "", "tiny");
            }
            var di = LotC.Carte(d, T("u.mg.distinctions"));
            if (pm.Distinctions.Count == 0) Composants.EtatVideLigne(di, "comp", T("u.mg.distinctions.vide"));
            foreach (var x in pm.Distinctions)
                L(di, "★ " + T("mgr.dist." + x.Cle, ("s", x.S), ("p", LotC.Pays(x.Nat))), "petit");
        }

        /* ---------- sélection nationale ---------- */

        void Selection(VisualElement ec, Carriere C)
        {
            var sel = C.SelectionDuManager(); var S = C.S;
            var rx = El(ec, "ligne-haut", "lc-duo", "lc-etire"); // jury 7 (n° 16) : les deux colonnes finissent à la même hauteur
            var g = LotC.Carte(rx, T("u.mg.sel"), null, "lc-g");
            if (sel == null)
            {
                bool assez = C.ReputationManager() >= Carriere.REP_SELECTION;
                LotC.Vide(g, "world", T("u.mg.sel.vide"), assez ? T("u.mg.sel.vide.d2", ("s", C.ProchaineCoupe())) : T("u.mg.sel.vide.d", ("n", Carriere.REP_SELECTION)));
            }
            else
            {
                var h = El(g, "ligne", "lc-sel-h");
                L(h, sel.Nat, "lc-nat");
                var tx = El(h, "col"); tx.style.marginLeft = 14; tx.style.flexGrow = 1;
                L(tx, LotC.Pays(sel.Nat), "titre-2");
                L(tx, T("u.mg.sel.coupe", ("s", sel.Saison)) + (sel.Coupes > 0 ? " · " + T("u.mg.sel.coupes", ("n", sel.Coupes)) : ""), "petit", "mute");
                if (sel.Attente)
                {
                    L(g, T("u.mg.sel.proposition", ("p", LotC.Pays(sel.Nat)), ("s", sel.Saison)), "petit");
                    var act = El(g, "ligne", "lc-actions");
                    B(act, T("u.mg.sel.accepter"), () => LotC.Res(C.RepondreSelection(true), () => { Jeu.I.Toast(T("u.mg.sel.nomme", ("p", LotC.Pays(sel.Nat)))); Rafraichir(); }), "go", "s").style.marginRight = 8;
                    LotC.Confirmer(act, T("u.mg.sel.decliner"), () => LotC.Res(C.RepondreSelection(false), Rafraichir));
                }
                else if (C.CoupeDeLaSaison(sel.Saison) == null)
                {
                    if (choix.Count == 0 || choix.Any(id => C.Pl(id)?.Nat != sel.Nat)) { choix.Clear(); choix.AddRange(sel.Choix.Count == 3 ? sel.Choix : C.JoueursDuPays(sel.Nat).Take(3).Select(p => p.Id)); }
                    L(g, T("u.mg.sel.choisir", ("n", choix.Count)), "petit").style.marginBottom = 6;
                    foreach (var p in C.JoueursDuPays(sel.Nat).Take(10))
                    {
                        var pid = p.Id; bool on = choix.Contains(pid); var t = p.Team != null ? C.Team(p.Team) : null;
                        var b = B(g, "", () => { if (choix.Contains(pid)) choix.Remove(pid); else if (choix.Count < 3) choix.Add(pid); else Jeu.I.Toast(T("u.mg.sel.trois")); Rafraichir(); }, "gx-l", "lc-coche");
                        if (on) b.AddToClassList("on");
                        L(b, on ? "✓" : "", "lc-coche-c");
                        b.Add(new Portrait(p.Nom, t?.Col[0] ?? "#3b4659", t?.Col[1] ?? "#8e9bb1", 30, p.Id));
                        var tx2 = El(b, "col"); tx2.style.marginLeft = 10; tx2.style.flexGrow = 1;
                        L(tx2, p.Nom, "gras"); L(tx2, Regie.Role(p.Role) + " · " + (t?.Name ?? T("fen.libre")), "tiny");
                        int o = MoteurMatch.Ovr(p); L(b, o.ToString(), "ovr", Obc(o));
                    }
                    var act = El(g, "ligne", "lc-actions");
                    var v = B(act, T("u.mg.sel.valider"), () => LotC.Res(C.ChoisirSelection(choix.ToList()), () => { Jeu.I.Toast(T("u.mg.sel.valide")); Rafraichir(); }), "go", "s");
                    v.SetEnabled(choix.Count == 3); v.style.marginRight = 8;
                    if (sel.Choix.Count == 3) L(act, T("u.mg.sel.enregistree"), "tiny", "good");
                    if (Carriere.AnneeCoupe(S.Season) && sel.Saison == S.Season && S.Week <= 2)
                        B(act, T("u.mg.sel.jouer"), () => { var cp = C.JouerCoupeDesNations(); if (cp != null) { Jeu.I.Sauver(); Rafraichir(); } else Jeu.I.Toast(T("mgr.err.tournoi")); }, "btn", "s");
                }
            }

            var d = El(rx, "col", "lc-d");
            var cn = LotC.Carte(d, T("u.mg.nations"));
            L(cn, T("u.mg.nations.d", ("n", Carriere.NATIONS_COUPE)), "tiny", "lc-wrap").style.marginBottom = 6;
            foreach (var n in C.ClassementNations().Take(10))
            {
                var l = El(cn, "ligne", "lc-row"); if (sel != null && n.Code == sel.Nat) l.AddToClassList("me");
                L(l, n.Rang.ToString(), "lc-rang");
                L(l, n.Code, "lc-nat", "petit-nat");
                L(l, LotC.Pays(n.Code), "petit").style.flexGrow = 1; l[2].style.marginLeft = 8;
                L(l, LotC.Dec(n.Force), "gras");
            }
            Coupes(ec, C);
        }

        static void Coupes(VisualElement ec, Carriere C)
        {
            var cp = C.CoupesDesNations();
            var c = LotC.Carte(ec, T("u.mg.coupe"), T("u.mg.coupe.prochaine", ("s", C.ProchaineCoupe())));
            if (cp.Count == 0) { Composants.EtatVideLigne(c, "comp", T("u.mg.coupe.vide")); return; }
            var x = cp.OrderByDescending(k => k.S).First();
            L(c, T("u.mg.coupe.ed", ("s", x.S), ("a", x.Annee)) + " · " + T("u.mg.coupe.vainqueur", ("p", LotC.Pays(x.Vainqueur))), "gras");
            if (x.MeilleurNom != null) L(c, T("u.mg.coupe.mvp", ("j", x.MeilleurNom)), "tiny");
            var tab = El(c, "ligne-haut", "lc-tableau");
            for (int tour = 1; tour <= 3; tour++)
            {
                var col = El(tab, "col", "lc-tour");
                L(col, T("mgr.nat.tour." + tour).ToUpperInvariant(), "tiny");
                foreach (var s in x.Series.Where(k => k.Tour == tour))
                {
                    var m = El(col, "col", "lc-match");
                    foreach (var (n, w) in new[] { (s.A, s.Wa), (s.B, s.Wb) })
                    {
                        var l = El(m, "ligne"); if (n == s.W) l.AddToClassList("lc-gagne"); if (n == x.NatJoueur) l.AddToClassList("me");
                        L(l, n, "lc-nat", "petit-nat"); L(l, LotC.Pays(n), "petit").style.flexGrow = 1; l[1].style.marginLeft = 6; L(l, w.ToString(), "gras");
                    }
                }
            }
        }

        /* ---------- la scène des managers ---------- */

        static void Scene(VisualElement ec, Carriere C)
        {
            var rx = El(ec, "ligne-haut", "lc-duo", "lc-etire"); // jury 7 (n° 16) : les deux colonnes finissent à la même hauteur
            var g = LotC.Carte(rx, T("u.mg.managers"), null, "lc-g");
            int n = 0; double moi = C.ReputationManager(); bool place = false;
            foreach (var m in C.ManagersDuMonde(false).Take(15))
            {
                if (!place && moi >= m.Rep) { place = true; LigneMoi(g, C, ++n, moi); }
                var l = El(g, "ligne", "lc-row");
                L(l, (++n).ToString(), "lc-rang");
                l.Add(LotC.Ecu(C, m.Club, 22));
                var tx = El(l, "col"); tx.style.marginLeft = 8; tx.style.flexGrow = 1; tx.style.flexShrink = 1; tx.style.minWidth = 0;
                L(tx, m.Nom, "gras"); L(tx, C.Team(m.Club)?.Name ?? T("u.mg.sansposte"), "tiny", "lc-wrap");
                L(l, T("u.mg.titres.n", ("n", m.Titres)), "tiny").style.width = 104;
                L(l, Math.Round(m.Rep).ToString(), "gras").style.width = 40;
            }
            if (!place) LigneMoi(g, C, ++n, moi);
            var d = LotC.Carte(rx, T("u.mg.mouvements"), null, "lc-d");
            var mv = C.MouvementsManagers(14);
            if (mv.Count == 0) Composants.EtatVideLigne(d, "rec", T("u.mg.mouvements.vide"));
            foreach (var m in mv)
            {
                var l = El(d, "ligne", "lc-row");
                L(l, T("u.ac.saison", ("s", m.S)), "tiny").style.width = 104;
                L(l, T("mgr.mouv." + m.Type, ("m", m.Nom), ("d", C.Team(m.De)?.Name ?? "—"), ("v", C.Team(m.Vers)?.Name ?? "—")), "petit", "lc-wrap");
            }
        }

        static void LigneMoi(VisualElement g, Carriere C, int n, double rep)
        {
            var l = El(g, "ligne", "lc-row", "me");
            L(l, n.ToString(), "lc-rang");
            l.Add(LotC.Ecu(C, C.S.User, 22));
            var tx = El(l, "col"); tx.style.marginLeft = 8; tx.style.flexGrow = 1;
            L(tx, string.IsNullOrEmpty(C.S.Man) ? T("u.mg.vous") : C.S.Man, "gras"); L(tx, C.U()?.Name ?? "", "tiny");
            L(l, T("u.mg.titres.n", ("n", C.PalmaresDuManager().Records.Titres)), "tiny").style.width = 104;
            L(l, Math.Round(rep).ToString(), "gras").style.width = 40;
        }
    }

    /// <summary>Fenêtre de l'entretien d'embauche (P19) : 3 questions du propriétaire, une réponse chacune, puis la décision du club.</summary>
    public static class CarriereUi
    {
        static string offreId; static readonly string[] rep = new string[3];

        public static void Entretien(string id, Action apres)
        {
            var C = Jeu.I.C; var o = C.OffreDe(id); var t = o != null ? C.Team(o.Club) : null;
            var qs = C.Entretien(id);
            if (t == null || qs.Count == 0) { Fenetre.Fermer(); return; }
            if (offreId != id) { offreId = id; for (int i = 0; i < 3; i++) rep[i] = null; }
            var box = Fenetre.Ouvrir(() => Entretien(id, apres), "lc-fen", "lc-fen-ent");
            Fenetre.Tete(box, T("u.mg.ent.t", ("c", t.Name)));
            var h = El(box, "ligne", "lc-rap-h");
            h.Add(LotC.Ecu(C, t.Id, 48));
            var tx = El(h, "col"); tx.style.marginLeft = 12; tx.style.flexShrink = 1;
            L(tx, T("mgr.profil." + Carriere.ProfilClub(t)), "gras");
            L(tx, T("u.mg.ent.d"), "petit", "mute");
            for (int i = 0; i < qs.Count && i < 3; i++)
            {
                int ii = i; var q = qs[i];
                var c = El(box, "col", "lc-question");
                L(c, (i + 1) + ". " + T(q.Cle, ("c", t.Name)), "gras");
                LotC.Seg(c, q.Reponses.Select(r => (r, T(r))), rep[i], r => { rep[ii] = r; Fenetre.Refaire(); }, "lc-reponses");
            }
            var act = El(box, "ligne", "lc-actions");
            var go = B(act, T("u.mg.ent.envoyer"), () =>
            {
                var r = C.RepondreEntretien(id, rep.ToList());
                if (!LotC.Res(r)) return;
                offreId = null; Fenetre.Fermer();
                Jeu.I.Toast(r.Offre?.Etape == "offre" ? T("u.mg.ent.reussi", ("c", t.Name)) : T("u.mg.ent.rate", ("c", t.Name)));
                apres?.Invoke();
            }, "go", "s");
            go.SetEnabled(rep.All(x => x != null));
            L(act, rep.Count(x => x != null) + "/3", "tiny").style.marginLeft = 10;
            // le focus reste sur la réponse choisie ; au départ, la première question
            LotC.FocusMemo(box, "ent-" + id, box.Query(className: "lc-reponses").First()?.Q<Button>() ?? go);
        }
    }

    /// <summary>
    /// Courbe de réputation du manager (jury 8, n° 12 et 14) : un point étiqueté par relevé (valeur arrondie comme l'anneau), une ligne
    /// sans aire, l'échelle graduée de 5 en 5 alignée sur ses lignes, et les paliers (Inconnu, Prometteur…) en bandes horizontales
    /// nommées ; le palier actuel est teinté.
    /// </summary>
    public sealed class CourbeReputation : VisualElement
    {
        const float G = 44, H = 196, BAS = 48, HAUT = 22; // passe 11 : 184 (journal au-dessus du pli à 1600×900) // marge gauche (graduations), hauteur, place des étiquettes en bas et en haut
        readonly IList<double> v; readonly IList<string> etq; readonly double yb, yh; readonly string palier;
        readonly List<(Label l, int i)> valeurs = new List<(Label, int)>();
        readonly List<(Label l, int i)> axes = new List<(Label, int)>();
        readonly List<(Label l, double y)> graduations = new List<(Label, double)>();
        readonly List<(Label l, double a, double z)> paliers = new List<(Label, double, double)>();

        public CourbeReputation(IList<double> valeurs0, IList<string> etiquettes, double bas, double haut, string palierActuel)
        {
            v = valeurs0 ?? new List<double>(); etq = etiquettes ?? new List<string>(); yb = bas; yh = Math.Max(bas + 1, haut); palier = palierActuel;
            AddToClassList("ea-mg-courbe");
            // passe 15 (jury 13, n° 7 : « ~170 px vides sous le graphique ») : la courbe prend toute la hauteur libre de sa carte
            // (étirée à la hauteur du contrat), 196 px au moins ; le dessin suit la hauteur réelle (Zone)
            style.minHeight = H; style.flexGrow = 1; style.flexShrink = 0; style.alignSelf = Align.Stretch; style.overflow = Overflow.Hidden;
            pickingMode = PickingMode.Ignore;
            for (double y = Math.Ceiling(yb / 5) * 5; y <= yh + 1e-6; y += 5)
                graduations.Add((Lab(Math.Round(y).ToString(), "ea-mg-c-grad"), y));
            // bandes des paliers : nom du palier au milieu de la partie visible de sa bande
            int n = Carriere.PALIERS_REP.Length;
            for (int i = 0; i <= n; i++)
            {
                double b0 = i == 0 ? 0 : Carriere.PALIERS_REP[i - 1], b1 = i == n ? 100 : Carriere.PALIERS_REP[i];
                double a = Math.Max(b0, yb), z = Math.Min(b1, yh);
                if (z - a < (yh - yb) * .12) continue;
                var l = Lab(T("mgr.rep." + (i + 1)), "ea-mg-c-pal");
                if ("mgr.rep." + (i + 1) == palier) l.AddToClassList("on");
                paliers.Add((l, a, z)); // jury 10 (n° 9) : nom posé à gauche, dans sa bande
            }
            for (int i = 0; i < v.Count; i++)
            {
                var lv = Lab(Math.Round(v[i]).ToString(), "ea-mg-c-val"); if (i == v.Count - 1) lv.AddToClassList("on");
                valeurs.Add((lv, i));
                if (i < etq.Count) axes.Add((Lab(etq[i], "ea-mg-c-axe"), i));
            }
            generateVisualContent += Dessiner;
            RegisterCallback<GeometryChangedEvent>(_ => { Placer(); MarkDirtyRepaint(); });
        }

        Label Lab(string t, string c)
        {
            var l = new Label(Langue.Affiche(t)) { pickingMode = PickingMode.Ignore };
            l.AddToClassList("t-legende"); l.AddToClassList(c);
            l.style.position = Position.Absolute; Add(l);
            return l;
        }

        // passe 25 (jury 24 n° 7 : « Fin S1 · Objectif du propriétaire manqué −1 » sur trois lignes chevauchait la légende d'axe de
        // 9 px) : la place des étiquettes en bas suit la plus haute d'entre elles (mesurée à sa largeur), 48 px au moins
        float basDyn = BAS;
        Rect Zone => new Rect(G, HAUT, Mathf.Max(1, layout.width - G - 16), Mathf.Max(1, layout.height - HAUT - basDyn));
        float Y(double val) { var r = Zone; return r.y + r.height * (1 - Mathf.Clamp01((float)((val - yb) / (yh - yb)))); }
        float X(int i) { var r = Zone; return v.Count <= 1 ? r.center.x : r.x + 24 + (r.width - 48) * i / (float)(v.Count - 1); }

        void Placer()
        {
            if (float.IsNaN(layout.width) || layout.width < G + 40) return;
            float hMax = 0;
            foreach (var (l, _) in axes)
            {
                var m = l.MeasureTextSize(l.text, 190, MeasureMode.Exactly, 0, MeasureMode.Undefined);
                if (!float.IsNaN(m.y)) hMax = Mathf.Max(hMax, m.y);
            }
            basDyn = Mathf.Clamp(hMax + 10, BAS, Mathf.Max(BAS, layout.height * .45f));
            foreach (var (l, y) in graduations) { l.style.left = 0; l.style.width = G - 10; l.style.top = Y(y) - 10; l.style.unityTextAlign = TextAnchor.MiddleRight; }
            // jury 10 (n° 9) : le nom du palier était loin de sa bande, à droite : à gauche, juste au-dessus du bas de sa bande
            // passe 15 (jury 13, n° 7 : « Inconnu » collé au ras de l'axe) : le nom se pose en HAUT de sa bande (sous son filet), à
            // gauche, sinon à droite, sinon en bas avec 10 px d'air, à la première place qui ne touche ni un point ni sa valeur
            var zr = Zone;
            foreach (var (l, a, z) in paliers)
            {
                float lw = float.IsNaN(l.layout.width) || l.layout.width < 1 ? 9f * l.text.Length : l.layout.width, lh = 22;
                float ya = Y(a), yz = Y(z);
                var cands = new[]
                {
                    new Vector2(zr.x + 8, yz + 4), new Vector2(zr.xMax - lw - 8, yz + 4),
                    new Vector2(zr.x + 8, ya - lh - 10), new Vector2(zr.xMax - lw - 8, ya - lh - 10), new Vector2(zr.center.x - lw / 2, yz + 4)
                };
                var pos = cands[0]; bool trouve = false;
                foreach (var c in cands)
                {
                    if (c.y < yz - 1 || c.y + lh > ya + 1) continue;
                    var rc = new Rect(c.x - 4, c.y, lw + 8, lh);
                    bool gene = false;
                    for (int i = 0; i < v.Count && !gene; i++)
                    {
                        float xi = X(i), yi = Y(v[i]);
                        gene = rc.Overlaps(new Rect(xi - 30, yi - 36, 60, 22)) || rc.Overlaps(new Rect(xi - 10, yi - 10, 20, 20));
                        // la ligne elle-même (12 échantillons par segment)
                        if (!gene && i > 0)
                            for (int k = 0; k <= 12 && !gene; k++)
                                gene = rc.Contains(Vector2.Lerp(new Vector2(X(i - 1), Y(v[i - 1])), new Vector2(xi, yi), k / 12f));
                    }
                    if (!gene) { pos = c; trouve = true; break; }
                }
                if (!trouve) pos = cands[0];
                l.style.left = pos.x; l.style.top = pos.y;
            }
            // jury 10 (n° 8) : la valeur touchait son point et la ligne : 8 px d'air au-dessus du point
            foreach (var (l, i) in valeurs) { l.style.left = X(i) - 30; l.style.width = 60; l.style.top = Y(v[i]) - 36; l.style.unityTextAlign = TextAnchor.MiddleCenter; }
            // jury 10 (n° 8) : l'axe va de son pied (0) à son sommet, toutes graduations écrites ; la 1re étiquette d'axe part du point
            // vers la droite (jury 9, n° 13 : plus de « 0 » collé à « Arrivée · S1 »), la dernière finit sur son point
            foreach (var (l, i) in axes)
            {
                bool prem = i == 0 && v.Count > 1, der = i == v.Count - 1 && v.Count > 1;
                // passe 13 : deux lignes (relevé, puis ce qui l'a fait bouger), 190 px de large
                l.style.width = 190; l.style.bottom = StyleKeyword.Auto; l.style.top = layout.height - basDyn + 2; l.style.right = StyleKeyword.Auto; l.style.whiteSpace = WhiteSpace.Normal;
                l.style.left = prem ? X(i) - 8 : der ? X(i) + 8 - 190 : X(i) - 95;
                l.style.unityTextAlign = prem ? TextAnchor.MiddleLeft : der ? TextAnchor.MiddleRight : TextAnchor.MiddleCenter;
            }
        }

        void Dessiner(MeshGenerationContext mgc)
        {
            float w = layout.width; if (float.IsNaN(w) || w < G + 40) return;
            var r = Zone; var p = mgc.painter2D;
            // bandes des paliers (le palier actuel teinté à l'accent), séparées par un filet
            int n = Carriere.PALIERS_REP.Length;
            for (int i = 0; i <= n; i++)
            {
                double b0 = i == 0 ? 0 : Carriere.PALIERS_REP[i - 1], b1 = i == n ? 100 : Carriere.PALIERS_REP[i];
                double a = Math.Max(b0, yb), z = Math.Min(b1, yh); if (z <= a) continue;
                float ya = Y(a), yz = Y(z);
                bool on = "mgr.rep." + (i + 1) == palier;
                p.fillColor = on ? new Color(1, 1, 1, .06f) : new Color(1, 1, 1, i % 2 == 0 ? .015f : .035f);
                p.BeginPath(); p.MoveTo(new Vector2(r.x, yz)); p.LineTo(new Vector2(r.xMax, yz)); p.LineTo(new Vector2(r.xMax, ya)); p.LineTo(new Vector2(r.x, ya)); p.ClosePath(); p.Fill();
                if (b0 > yb && b0 < yh) { p.strokeColor = new Color(1, 1, 1, .14f); p.lineWidth = 1; p.BeginPath(); p.MoveTo(new Vector2(r.x, ya)); p.LineTo(new Vector2(r.xMax, ya)); p.Stroke(); }
            }
            // graduations de 5 en 5
            p.strokeColor = new Color(1, 1, 1, .06f); p.lineWidth = 1;
            foreach (var (_, y) in graduations) { float yy = Y(y); p.BeginPath(); p.MoveTo(new Vector2(r.x, yy)); p.LineTo(new Vector2(r.xMax, yy)); p.Stroke(); }
            if (v.Count == 0) return;
            // ligne et points
            if (v.Count > 1)
            {
                p.strokeColor = Dessin.Club; p.lineWidth = 2.5f; p.lineJoin = LineJoin.Round;
                p.BeginPath(); p.MoveTo(new Vector2(X(0), Y(v[0]))); for (int i = 1; i < v.Count; i++) p.LineTo(new Vector2(X(i), Y(v[i]))); p.Stroke();
            }
            for (int i = 0; i < v.Count; i++)
            {
                var q = new Vector2(X(i), Y(v[i])); bool der = i == v.Count - 1;
                if (der) { p.fillColor = Dessin.A(Dessin.Club, .25f); p.BeginPath(); p.Arc(q, 10, Angle.Degrees(0), Angle.Degrees(360)); p.Fill(); }
                p.fillColor = der ? Dessin.Club : new Color32(0x12, 0x18, 0x24, 0xff); p.BeginPath(); p.Arc(q, der ? 5 : 4.5f, Angle.Degrees(0), Angle.Degrees(360)); p.Fill();
                if (!der) { p.strokeColor = Dessin.Club; p.lineWidth = 2; p.BeginPath(); p.Arc(q, 4.5f, Angle.Degrees(0), Angle.Degrees(360)); p.Stroke(); }
            }
        }
    }
}
