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
    /// Onglet Équipe › Académie (P18, #424, docs/GDD.md) : effectif des jeunes et leur progression, promotion annuelle, programme,
    /// circuit amateur ; détection (missions des recruteurs par région, rapports, classement amateur en ligne, tournois) ;
    /// joueurs formés au club. Fiche d'un jeune ou d'un prospect dans un tiroir (Fenetre), promotion en équipe première.
    /// Le potentiel n'est jamais montré tel quel : seulement la fourchette d'étoiles que le club croit (formateur, recruteurs).
    /// </summary>
    public sealed class AcademieEcran : Ecran
    {
        /// <summary>Vue : effectif, detection, formes ; jeune choisi ; région du classement amateur (null = le monde).</summary>
        public static string Vue = "effectif", Sel, RegClassement;

        static readonly Color Or = new Color32(0xff, 0xc5, 0x3d, 0xff);

        public override VisualElement Construire()
        {
            var j = Jeu.I; var C = j.C; var u = C.U(); var e = C.Academie();
            var racine = El("col", "bureau", "aere", "eb-ac"); // 5e vérification : écran dense, aéré (Theme/Interface.uss) ; eb-ac : finitions passe 8 (EcransB.uss)
            Regie.Entete(racine, C, u, "acad");
            var ec = new ScrollView { verticalScrollerVisibility = ScrollerVisibility.Hidden, horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            ec.AddToClassList("ecran"); ec.AddToClassList("eb-defile"); racine.Add(ec);

            int nr = C.Rapports().Count(r => !r.Lu);
            // passe 21 (jury 20) : héros en tête : la qualité de formation (qui quitte la rangée de KPI : une seule place), son
            // contexte, le meilleur jeune et sa fourchette d'étoiles en visuel, les vues à droite
            double q = Math.Round(C.QualiteFormation() * 100);
            // jury 27 : « Académie Ember Collective » passait sur deux lignes à 1600×900 : titre court sur une ligne, le nom du club en
            // sous-titre, le titre entier et la phrase d'aide en infobulle
            var hr = Eb.Heros(ec, u, T("onglet.acad"), u.Name ?? "", "ac-qualite", q, null, "%", T("u.ac.k.qualite"));
            var ht = hr.Id.Q<Label>(className: "eb-heros-t");
            if (ht != null) { ht.style.whiteSpace = WhiteSpace.NoWrap; ht.tooltip = T("p18.nom.academie", ("c", u.Name)) + " · " + T("u.ac.d"); }
            if (hr.Phrase != null) { hr.Phrase.style.whiteSpace = WhiteSpace.NoWrap; hr.Phrase.tooltip = T("u.ac.d"); }
            Eb.Contexte(hr, QualiteCourte(C)).tooltip = QualiteNote(C);
            var meilleur = C.JeunesAcademie().Select(x => (x, est: C.PotentielEstime(x.J.Id))).Where(x => x.est != null)
                .OrderByDescending(x => x.est.EtoilesMin + x.est.EtoilesMax).FirstOrDefault();
            if (meilleur.est != null)
            {
                L(hr.Visuel, T("u.eb.h.ac.top").ToUpperInvariant(), "t-surtitre", "eb-heros-l");
                var et = El(hr.Visuel, "ligne", "eb-heros-et"); var ee = new EtoilesEb(meilleur.est, 20); ee.tooltip = meilleur.x.J.Nom + " · " + ee.tooltip; et.Add(ee);
                L(et, meilleur.x.J.Nom, "t-legende", "t-fort", "eb-heros-cx").style.marginLeft = 10;
            }
            var vues = LotC.Seg(hr.Actions,
                new[] { ("effectif", T("u.ac.v.effectif") + (e.Candidats.Count > 0 ? " (" + e.Candidats.Count + ")" : "")), ("detection", T("u.ac.v.detection") + (nr > 0 ? " (" + nr + ")" : "")), ("circuit", T("u.ac.ligue")), ("formes", T("u.ac.v.formes")) },
                Vue, v => { Vue = v; Rafraichir(); }, "lc-vues");
            if (vues.childCount > 2) vues[2].tooltip = CircuitNote(C);
            hr.Fin();

            if (Vue == "detection") Detection(ec, C, u);
            else if (Vue == "formes") Formes(ec, C, u);
            else if (Vue == "circuit") Circuit(ec, C, u);
            else Effectif(ec, C, u);
            Regie.Cascade(racine); Eb.EtatFinal(racine);
            LotC.FocusEcran(this, racine);
            return racine;
        }

        /* ---------- effectif ---------- */

        void Effectif(VisualElement ec, Carriere C, Equipe u)
        {
            var e = C.Academie(); var jeunes = C.JeunesAcademie();
            int libres = Math.Max(0, Carriere.ACAD_MAX - jeunes.Count);
            // passe 27 (jury 26 : « encore chargée » à 1600) : la rangée de trois tuiles disparaît, chacune doublait un autre bloc :
            // le nombre de jeunes et les places libres sont dans la carte « Vos jeunes » (en-tête et rangée des places), le programme
            // dans sa carte, le rang au circuit amateur dans l'infobulle de son onglet (Construire). L'écran garde un seul point
            // focal (la qualité de formation du héros) et trois blocs : candidats éventuels, tableau des jeunes, fiche du jeune.

            // promotion annuelle à décider
            if (e.Candidats.Count > 0)
            {
                int reste = Math.Max(0, e.CandFin - C.SemAbs);
                var cc = LotC.Carte(ec, T("u.ac.cand.t"), T("u.ac.cand.fin", ("n", LotC.Semaines(Math.Max(1, reste)))), "lc-accent", "eb-ac-cand");
                // passe 26 (jury 25 : « dense, peu de hiérarchie ») : l'explication passe en infobulle de la carte, les candidats montent
                cc.tooltip = T("u.ac.cand.d");
                foreach (var c in C.Candidats()) LigneCandidat(cc, C, u, c);
            }

            // jury 13 : ~110 px vides sous « Vos jeunes » (la colonne de droite est plus haute) : la carte s'étire à sa hauteur et
            // finit sur les places de l'académie (une case par place, libres comprises) et le chemin vers la détection
            var rx = El(ec, "ligne-haut", "lc-duo", "lc-etire");
            var g = LotC.Carte(rx, T("u.ac.jeunes"), T("u.ac.jeunes.n", ("n", jeunes.Count), ("m", Carriere.ACAD_MAX)), "lc-g");
            if (jeunes.Count == 0)
                LotC.Vide(g, "acad", T("u.ac.vide.t"), T("u.ac.vide.d"), T("u.ac.vide.b"), () => { Vue = "detection"; Rafraichir(); });
            else
            {
                if (!jeunes.Any(x => x.J.Id == Sel)) Sel = jeunes[0].J.Id;
                var en = El(g, "ligne", "lc-en");
                en.style.paddingLeft = 13; en.style.paddingRight = 11; // = marge (10) + liseré (3 / 1) d'une ligne : mêmes bords que les cellules
                // jury 10 : en-têtes en casse normale, le style des autres tableaux du jeu (eb-th-l)
                L(en, T("stf.nom"), "eb-th-l").style.flexGrow = 1;
                // jury 11 : « NOTE », « PROGRÈS », « TENDANCE » en capitales à côté de « Potentiel » : même casse partout ; « Tendance »
                // montrait une note moyenne du circuit : la colonne s'appelle Forme (tendance quand elle est connue, sinon note du circuit)
                // jury 16 (n° 11) : vraie cause des colonnes « centrées » : le chiffre de la note était centré dans sa pastille de 44 px
                // (min-width de .ovr) et les en-têtes finissaient à 8 px du bord, Note moy. à 16 : trois retraits différents. Un seul
                // retrait de 14 px pour les en-têtes et les chiffres (pastille serrée sur son chiffre, aligné à droite), USS eb-ac-*
                foreach (var (tx, w) in new[] { (T("u.eb.ac.h.note"), 70f), (T("u.eb.ac.h.prog"), 96f) }) { var hc = Col(en, tx, w); hc.AddToClassList("eb-ac-hd"); ADroite(hc); } Col(en, T("gar.potentiel"), 110).style.paddingLeft = 16;
                // jury 12 : la colonne « Forme » affichait « note moy. 4,1 » : elle s'appelle Note moy. (chiffre aligné à droite) ;
                // la tendance, quand elle est connue, passe en pastille sous le nom
                var hm = L(en, T("u.eb.ac.h.notemoy"), "eb-th-l", "lc-col", "eb-ac-nm"); hm.style.width = 110; hm.style.flexShrink = 0; ADroite(hm); hm.tooltip = T("u.eb.ac.h.notemoy.d");
                foreach (var y in jeunes) LigneJeune(g, C, u, y);
                var esp = El(g, "eb-ac-esp"); esp.style.flexGrow = 1;
                var pl = El(g, "ligne", "eb-ac-places");
                for (int i = 0; i < Carriere.ACAD_MAX; i++)
                {
                    if (i < jeunes.Count) { var jp = jeunes[i].J; var po = new Portrait(jp.Nom, u.Col[0], u.Col[1], 32, jp.Id); po.tooltip = jp.Nom; po.style.marginRight = 6; pl.Add(po); }
                    else { var si = new Silhouette(32); si.style.marginRight = 6; pl.Add(si); }
                }
                var pd = L(pl, libres > 0 ? T("u.eb.ac.places", ("n", libres)) : T("u.eb.ac.complet"), "t-legende", "eb-ac-pl-t"); pd.style.marginLeft = 6;
                Sp(pl);
                if (libres > 0) Eb.Fixe(B(pl, T("u.ac.v.detection") + " →", () => { Vue = "detection"; Rafraichir(); }, "lien"));
            }
            var d = El(rx, "col", "lc-d");
            var sel = jeunes.FirstOrDefault(x => x.J.Id == Sel);
            if (sel != null) Apercu(d, C, u, sel);
            Programme(d, C);

        }

        /* ---------- circuit amateur (classement et derniers matchs) ---------- */

        void Circuit(VisualElement ec, Carriere C, Equipe u)
        {
            var cl = C.ClassementAmateur();
            var bas = El(ec, "ligne-haut", "lc-duo");
            var ca = LotC.Carte(bas, T("u.ac.ligue"), T("u.ac.ligue.d"), "lc-g");
            if (cl.Count == 0) LotC.Vide(ca, "comp", T("u.ac.ligue.vide"), T("u.ac.ligue.vide.d"));
            int i = 0;
            foreach (var x in cl)
            {
                var l = El(ca, "ligne", "lc-row"); if (x.Club) l.AddToClassList("me");
                L(l, (++i).ToString(), "lc-rang");
                L(l, x.Club ? T("p18.nom.academie", ("c", u.Name)) : x.Nom, x.Club ? "gras" : "petit").style.flexGrow = 1;
                L(l, x.V + "–" + x.D, "petit", "mute").style.width = 70;
                L(l, (x.Gp - x.Gc >= 0 ? "+" : "") + (x.Gp - x.Gc), "petit", "mute").style.width = 50;
                L(l, T("u.ac.pts", ("n", x.Pts)), "gras").style.width = 70;
            }
            var cm = LotC.Carte(bas, T("u.ac.matchs"), null, "lc-d");
            var ms = C.MatchsAmateurs().Take(6).ToList();
            if (ms.Count == 0) Eb.Vide(cm, "comp", T("u.ac.matchs.vide"));
            foreach (var m in ms)
            {
                var l = El(cm, "ligne", "lc-row");
                LotC.Etat(l, m.Pour > m.Contre ? T("u.ac.v") : T("u.ac.d1"), m.Pour > m.Contre ? 1 : -1).style.marginRight = 8;
                var tx = El(l, "col"); tx.style.flexGrow = 1; tx.style.flexShrink = 1;
                L(tx, T("u.ac.contre", ("a", m.Adv)) + "  " + m.Pour + "–" + m.Contre, "petit");
                if (m.Meilleur != null) L(tx, T("u.ac.meilleur", ("j", m.Meilleur)) + " · " + T("msg.date", ("s", m.S), ("n", m.W + 1)), "tiny").style.whiteSpace = WhiteSpace.Normal; // passe 14 : « Player of the match » (EN)
            }
        }

        /// <summary>Passe 27 : rang au circuit amateur (ancienne tuile de l'effectif), en infobulle de l'onglet du circuit.</summary>
        static string CircuitNote(Carriere C)
        {
            var cl = C.ClassementAmateur(); int rang = cl.FindIndex(x => x.Club) + 1;
            return rang > 0 ? T("u.ac.ligue") + " : " + Eb.RangTexte(rang, cl.Count) + " · " + T("u.ac.pts", ("n", cl[rang - 1].Pts)) + "\n" + T("u.eb.ac.circuit.voir")
                : T("u.ac.ligue.vide");
        }

        /// <summary>
        /// Jury 9 : « Formateur 4/20 » n'existait pas au Staff. Le formateur de l'académie EST l'entraîneur assistant (Carriere.FormateurNiveau) :
        /// on écrit son vrai nom de poste et sa note, la même que la carte du Staff, ou « poste vacant ».
        /// </summary>
        internal static string QualiteNote(Carriere C)
        {
            var a = C.StaffOf("assistant");
            return a != null ? T("u.eb.ac.qualite.d", ("j", a.Name), ("n", a.Skill), ("i", C.InstNiv("aca"))) : T("u.eb.ac.qualite.vac", ("i", C.InstNiv("aca")));
        }

        static string QualiteCourte(Carriere C)
        {
            var a = C.StaffOf("assistant");
            return a != null ? T("u.eb.ac.qualite.court", ("n", a.Skill), ("i", C.InstNiv("aca"))) : T("u.eb.ac.qualite.court.vac", ("i", C.InstNiv("aca")));
        }

        /// <summary>Titre de colonne, en capitales comme les autres en-têtes de tableau.</summary>
        /// <summary>En-tête de colonne : largeur fixe, une marge à droite (deux en-têtes ne se collent jamais : « CONNAISSANCEPOTENTIEL »).</summary>
        /// <summary>Retrait droit commun des colonnes de chiffres de « Vos jeunes » (en-tête et chiffre finissent au même bord).</summary>
        const float AC_DROITE = 14;

        static Label Col(VisualElement en, string t, float w) { var l = L(en, t, "eb-th-l", "lc-col"); l.style.width = w; l.style.flexShrink = 0; l.style.paddingRight = 8; return l; }

        /// <summary>Chiffre ou en-tête collé au bord droit de sa colonne, au retrait commun AC_DROITE (styles directs, jury 17 n° 9).</summary>
        static Label ADroite(Label l)
        {
            l.style.marginLeft = 0; l.style.marginRight = 0; l.style.paddingLeft = 0; l.style.paddingRight = AC_DROITE;
            l.style.unityTextAlign = TextAnchor.MiddleRight;
            return l;
        }

        void LigneJeune(VisualElement g, Carriere C, Equipe u, JeuneAcademie y)
        {
            var id = y.J.Id; var p = y.J;
            var b = B(g, "", () => { Sel = id; Rafraichir(); }, "gx-l", "lc-jeune");
            if (id == Sel) b.AddToClassList("on");
            var n = El(b, "ligne"); n.style.flexGrow = 1; n.style.flexShrink = 1; n.style.minWidth = 0;
            n.Add(new Portrait(p.Nom, u.Col[0], u.Col[1], 34, id));
            var tx = El(n, "col"); tx.style.marginLeft = 10; tx.style.flexShrink = 1;
            L(tx, p.Nom, "gras");
            var s = El(tx, "ligne");
            L(s, T("fen.ans", ("n", p.Age)) + " · ", "tiny");
            L(s, Regie.Role(p.Role), "tiny");
            if (y.Pret != null) L(s, " · " + T("u.ac.prete"), "tiny");
            if (!string.IsNullOrEmpty(y.Tendance)) LotC.Etat(s, T("p18.tend." + y.Tendance), y.Tendance == "eclot" ? 1 : y.Tendance == "stagne" ? 0 : -1).style.marginLeft = 8;
            int o = MoteurMatch.Ovr(p);
            // jury 13 : pastilles de note centrées dans une colonne de 70 px : la pastille se cale à droite, sous son en-tête
            var oc = El(b, "ligne", "eb-ac-nc"); oc.style.width = 70; oc.style.flexShrink = 0;
            // jury 17 (n° 9, 3e jury) : styles directs (aucune règle de thème ne peut les défaire) : la pastille est collée au bord
            // droit de sa cellule (marge gauche automatique), serrée sur son chiffre ; 8 (cellule) + 6 (marge interne) = AC_DROITE
            oc.style.justifyContent = Justify.FlexEnd; oc.style.paddingLeft = 0; oc.style.paddingRight = AC_DROITE - 6; oc.style.marginLeft = 0; oc.style.marginRight = 0;
            var ov = L(oc, o.ToString(), "ovr", Obc(o));
            ov.style.marginLeft = StyleKeyword.Auto; ov.style.marginRight = 0; ov.style.minWidth = 0; ov.style.flexGrow = 0;
            ov.style.paddingLeft = 6; ov.style.paddingRight = 6; ov.style.unityTextAlign = TextAnchor.MiddleRight;
            int dp = o - (y.OvrArrivee > 0 ? y.OvrArrivee : o);
            var pr = L(b, Composants.Tab((dp > 0 ? "+" : "") + dp), "t-num", "eb-ac-pc", dp > 0 ? "good" : dp < 0 ? "bad" : "mute"); pr.style.width = 96; pr.style.flexShrink = 0; ADroite(pr);
            var et = El(b, "ligne"); et.style.width = 110; et.style.flexShrink = 0; et.style.paddingLeft = 16; et.style.alignItems = Align.Center; // sous son en-tête (décalé de 16)
            // jury 18 (n° 1) : l'ajout des étoiles était resté pris dans le commentaire ci-dessus : cellules vides sur toutes les lignes
            et.Add(new EtoilesEb(C.PotentielEstime(id), 16)); // infobulle : « 0,5 à 2,5 étoiles »
            // jury 10 : « 4,0 » et non « 4 » ; jury 12 : chiffre aligné à droite, en chasse fixe
            var fo = L(b, y.Mj > 0 ? Composants.Tab(Dec1(y.NoteMoy)) : "—", "t-num", "eb-ac-nm", y.Mj > 0 ? "gras" : "mute"); fo.style.width = 110; fo.style.flexShrink = 0; ADroite(fo);
            if (y.Mj > 0) fo.tooltip = T("u.ac.notemoy", ("n", Dec1(y.NoteMoy))) + " · " + T("u.ac.saisonam.v", ("m", y.Mj), ("v", y.V), ("b", y.Buts), ("p", y.Passes));
        }

        /// <summary>Note à une décimale constante (« 4,0 », « 4,1 ») : les notes d'une même colonne se lisent ensemble.</summary>
        internal static string Dec1(double v)
        {
            var t = Math.Round(v, 1).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
            return Langue.Code == "fr" ? t.Replace('.', ',') : t;
        }

        void LigneCandidat(VisualElement parent, Carriere C, Equipe u, JeuneAcademie c)
        {
            var id = c.J.Id; var p = c.J;
            var l = El(parent, "ligne", "lc-row", "lc-cand");
            l.Add(new Portrait(p.Nom, u.Col[0], u.Col[1], 40, id));
            var tx = El(l, "col"); tx.style.marginLeft = 10; tx.style.flexGrow = 1; tx.style.flexShrink = 1;
            L(tx, p.Nom, "gras");
            L(tx, T("fen.ans", ("n", p.Age)) + " · " + Regie.Role(p.Role) + " · " + p.Nat, "tiny");
            int o = MoteurMatch.Ovr(p); L(l, o.ToString(), "ovr", Obc(o)).style.marginRight = 12;
            var et = El(l, "col"); et.style.width = 140; var e = C.PotentielEstime(id); et.Add(new EtoilesEb(e, 16)); L(et, LotC.Etoiles(e), "tiny");
            B(l, T("u.ac.fiche"), () => AcademieUi.FicheJeune(id), "btn", "g", "s").style.marginRight = 8;
            B(l, T("u.ac.integrer"), () => LotC.Res(C.IntegrerCandidat(id), "u.ac.integre", Rafraichir), "go", "s").style.marginRight = 8;
            LotC.Confirmer(l, T("u.ac.refuser"), () => LotC.Res(C.RefuserCandidat(id), "u.ac.refuse", Rafraichir));
        }

        void Apercu(VisualElement d, Carriere C, Equipe u, JeuneAcademie y)
        {
            var p = y.J; var id = p.Id;
            var c = El(d, "carte", "lc-apercu");
            var h = El(c, "ligne");
            h.Add(new Portrait(p.Nom, u.Col[0], u.Col[1], 64, id));
            var tx = El(h, "col"); tx.style.marginLeft = 12; tx.style.flexShrink = 1; tx.style.flexGrow = 1;
            L(tx, p.Nom, "titre-2");
            L(tx, T("fen.ans", ("n", p.Age)) + " · " + Regie.Role(p.Role) + " · " + p.Nat, "petit", "mute");
            // passe 26 (jury 25 : « peu de hiérarchie ») : point focal de la fiche : la note du jeune en grand, à droite de son nom,
            // la note d'arrivée en retrait dessous (une seule source : la ligne « Note » du détail disparaît)
            int on = MoteurMatch.Ovr(p);
            var nz = El(h, "col", "eb-ac-ap-nz");
            var ov = L(nz, on.ToString(), "ovr", Obc(on), "eb-ac-ap-ovr"); ov.tooltip = T("u.eb.note.regle");
            if (y.OvrArrivee > 0) L(nz, T("u.ac.arrivee", ("n", y.OvrArrivee)), "t-legende", "eb-ac-ap-arr");
            var est = C.PotentielEstime(id);
            var et = El(c, "ligne", "lc-pot"); et.Add(new EtoilesEb(est, 20)); L(et, LotC.Etoiles(est), "petit").style.marginLeft = 8;
            LotC.Kv(c, T("u.ac.origine"), T("p18.origine." + y.Origine) + " · " + T("u.ac.saison", ("s", y.Arrivee)));
            LotC.Kv(c, T("u.ac.saisonam"), y.Mj > 0 ? T("u.ac.saisonam.v", ("m", y.Mj), ("v", y.V), ("b", y.Buts), ("p", y.Passes)) : T("u.ac.saisonam.0"));
            if (y.Pret != null) LotC.Kv(c, T("u.ac.pret"), y.Pret);
            var act = El(c, "ligne", "lc-actions");
            B(act, T("u.ac.fiche"), () => AcademieUi.FicheJeune(id), "btn", "g", "s");
            var pro = B(act, T("u.eb.ac.promouvoir"), () => AcademieUi.Promouvoir(id, Rafraichir), "go", "s"); pro.tooltip = T("u.eb.ac.promouvoir.d");
            if (p.Age < 16) Eb.Off(pro, T("p18.r.jeune", ("n", 16)));
            var act2 = El(c, "ligne", "lc-actions", "eb-ac-act2");
            // passe 26 : l'aide du prêt passe en infobulle de son bouton (plus de phrase grise en bas de la fiche)
            if (y.Pret == null) B(act2, T("u.ac.preter"), () => LotC.Res(C.PreterJeune(id), "u.ac.prete.ok", Rafraichir), "btn", "g", "s").tooltip = T("u.ac.pret.d");
            else B(act2, T("u.ac.rappeler"), () => LotC.Res(C.RappelerJeune(id), "u.ac.rappele", Rafraichir), "btn", "g", "s").tooltip = T("u.ac.rappel.d");
            LotC.Confirmer(act2, T("u.ac.liberer"), () => LotC.Res(C.LibererJeune(id), "u.ac.libere", Rafraichir));
            foreach (var x in act.Children().Concat(act2.Children())) { x.style.marginRight = 8; Eb.Fixe(x); }
            AcademieUi.RaisonPromo(c, p);
        }

        void Programme(VisualElement d, Carriere C)
        {
            var c = LotC.Carte(d, T("u.ac.k.programme"));
            var sg = LotC.Seg(c, Carriere.PROGRAMMES.Keys.Select(k => (k, T("p18.prog." + k))), C.Programme, k => LotC.Res(C.ChoisirProgramme(k), null, Rafraichir), "lc-prog");
            int ip = 0; // passe 26 : chaque programme dit son effet au survol (l'effet du programme choisi reste écrit dessous)
            foreach (var k in Carriere.PROGRAMMES.Keys) { if (ip < sg.childCount) sg[ip].tooltip = T("p18.prog." + k + ".d"); ip++; }
            L(c, T("p18.prog." + C.Programme + ".d"), "petit", "mute").style.marginTop = 8;
        }

        /* ---------- détection ---------- */

        void Detection(VisualElement ec, Carriere C, Equipe u)
        {
            var S = C.S; var d = C.Academie().Det;
            var haut = El(ec, "ligne-haut", "lc-duo", "lc-etire"); // les missions prennent la hauteur des rapports : pas de trou sous la carte

            // missions des recruteurs : une région chacun
            var rc = LotC.Carte(haut, T("u.ac.missions"), T("u.ac.missions.n", ("n", u.Staff.Scouts.Count)), "lc-g");
            var scouts = u.Staff.Scouts.Select(id => S.Staff.Ou(id)).Where(s => s != null).ToList();
            if (scouts.Count == 0) LotC.Vide(rc, "rec", T("u.ac.missions.vide"), T("u.ac.missions.vide.d"), T("u.ac.missions.vide.b"), () => Regie.Ouvrir("staff"));
            foreach (var s in scouts)
            {
                var l = El(rc, "col", "lc-mission");
                var h = El(l, "ligne");
                h.Add(new Portrait(s.Name, "#2f80ff", "#8fb8ff", 36, s.Id));
                var tx = El(h, "col"); tx.style.marginLeft = 10; tx.style.flexGrow = 1;
                L(tx, s.Name, "gras");
                L(tx, T("rec.jugement", ("n", s.Judge)) + " · " + T("u.ac.mission", ("r", LotC.Region(s.Reg))), "tiny");
                var sc = s;
                LotC.Seg(l, Carriere.REG.Select(r => (r.Cle, r.Cle)), s.Reg, k => { sc.Reg = k; Jeu.I.Sauver(); Jeu.I.Toast(T("u.ac.mission.ok", ("j", sc.Name), ("r", LotC.Region(k)))); Rafraichir(); }, "lc-reg");
            }
            rc.tooltip = T("u.ac.missions.d"); // passe 26 : la règle des missions en infobulle de la carte

            // rapports des recruteurs
            var rp = LotC.Carte(haut, T("u.ac.rapports"), null, "lc-d");
            var rapports = C.Rapports().Take(5).ToList();
            if (rapports.Count == 0) LotC.Vide(rp, "msg", T("u.ac.rapports.vide"), T("u.ac.rapports.vide.d"));
            foreach (var r in rapports)
            {
                var rr = r;
                var b = B(rp, "", () => { C.RapportLu(rr.Id); Jeu.I.Sauver(); AcademieUi.Rapport(rr.Id); }, "gx-l", "lc-rapport");
                if (!r.Lu) b.AddToClassList("nl");
                var tx = El(b, "col"); tx.style.flexGrow = 1; tx.style.flexShrink = 1;
                var t1 = El(tx, "ligne");
                L(t1, r.Nom, "gras"); L(t1, "  " + T("fen.ans", ("n", r.Age)) + " · " + r.Reg, "tiny");
                L(tx, T("u.ac.par", ("s", r.ScoutNom)) + " · " + T("msg.date", ("s", r.S), ("n", r.W + 1)), "tiny");
                var dr = El(b, "col"); dr.style.alignItems = Align.FlexEnd;
                LotC.Etat(dr, T("p18.avis." + r.Avis), r.Avis == "signer" ? 1 : r.Avis == "suivre" ? 0 : -1);
                L(dr, T("p18.etoiles", ("a", LotC.Dec(r.EtoilesMin)), ("b", LotC.Dec(r.EtoilesMax))), "tiny").style.marginTop = 4;
            }

            // classement amateur en ligne
            var bas = El(ec, "ligne-haut", "lc-duo");
            var cl = LotC.Carte(bas, T("u.ac.classement"), T("u.ac.classement.d"), "lc-g");
            LotC.Seg(cl, new[] { ("*", T("u.ac.monde")) }.Concat(Carriere.REG.Select(r => (r.Cle, r.Cle))), RegClassement ?? "*", k => { RegClassement = k == "*" ? null : k; Rafraichir(); }, "lc-reg");
            var en = El(cl, "ligne", "lc-en"); en.style.marginTop = 10;
            Col(en, "#", 36); L(en, T("stf.nom"), "eb-th-l").style.flexGrow = 1; Col(en, T("u.ac.c.rang"), 90); Col(en, T("u.ac.c.cote"), 54); Col(en, T("rec.connaissance"), 118); Col(en, T("gar.potentiel"), 104); Col(en, "", 76);
            var lad = C.ClassementAmateurEnLigne(RegClassement).Take(10).ToList();
            if (lad.Count == 0) Eb.Vide(cl, "comp", T("u.ac.classement.vide"));
            int n = 0;
            foreach (var x in lad)
            {
                var xx = x; bool suivi = d.Suivis.Contains(x.Id);
                var l = El(cl, "ligne", "lc-row");
                L(l, (++n).ToString(), "lc-rang").style.width = 36;
                var nm = El(l, "col"); nm.style.flexGrow = 1; nm.style.flexShrink = 1; nm.style.minWidth = 0;
                L(nm, x.Nom, "gras"); L(nm, T("fen.ans", ("n", x.Age)) + " · " + Regie.Role(x.Role) + " · " + x.Reg + (x.Club != null ? " · " + (C.Team(x.Club)?.Name ?? "") : ""), "tiny");
                var rg = El(l, "ligne"); rg.style.width = 90; L(rg, T("p18.rang." + Carriere.RangDe(x.Cote)), "tag", "lc-rang-" + Carriere.RangDe(x.Cote));
                L(l, x.Cote.ToString(), "petit").style.width = 54;
                var kn = El(l, "ligne"); kn.style.width = 118; kn.Add(new Barre(x.Know, Dessin.Bleu)); kn.style.paddingRight = 18;
                var pt = El(l, "ligne"); pt.style.width = 104;
                if (x.Know >= 10) pt.Add(new EtoilesEb(C.PotentielEstime(x.Id), 16)); else L(pt, "—", "mute").tooltip = T("u.eb.rec.pot.inc");
                var ac = El(l, "ligne"); ac.style.width = 76; ac.style.justifyContent = Justify.FlexEnd;
                B(ac, T("u.ac.voir"), () => AcademieUi.FicheProspect(xx.Id), "btn", "g", "s");
                if (suivi) L(nm, T("u.ac.suivi"), "tag", "on").style.alignSelf = Align.FlexStart;
            }

            var dr2 = El(bas, "col", "lc-d");
            // prospects suivis
            var sv = LotC.Carte(dr2, T("u.ac.suivis"), d.Suivis.Count.ToString());
            if (d.Suivis.Count == 0) Eb.Vide(sv, "oeil-barre", T("u.ac.suivis.vide"));
            foreach (var id in d.Suivis.ToList())
            {
                var x = C.ProspectDe(id); if (x == null) continue; var xid = id;
                var l = El(sv, "ligne", "lc-row");
                var nm = El(l, "col"); nm.style.flexGrow = 1; nm.style.flexShrink = 1;
                L(nm, x.Nom, "gras"); var kb = new Barre(x.Know, Dessin.Bleu); nm.Add(kb);
                B(l, T("u.ac.voir"), () => AcademieUi.FicheProspect(xid), "btn", "g", "s").style.marginLeft = 8;
            }
            // tournois en ligne
            var to = LotC.Carte(dr2, T("u.ac.tournois"));
            var ts = C.TournoisAmateurs().Take(4).ToList();
            if (ts.Count == 0) Eb.Vide(to, "comp", T("u.ac.tournois.vide"));
            foreach (var t in ts)
            {
                var l = El(to, "col", "lc-row");
                L(l, T("p18.tournoi." + t.Cle, ("n", t.N), ("r", t.Reg)), "gras", "petit");
                L(l, T("u.ac.vainqueurs", ("l", string.Join(", ", t.Noms))), "tiny");
            }
        }

        /* ---------- formés au club ---------- */

        void Formes(VisualElement ec, Carriere C, Equipe u)
        {
            var rx = El(ec, "ligne-haut", "lc-duo");
            var f = LotC.Carte(rx, T("u.ac.formes"), null, "lc-g");
            var fl = C.FormesAuClub().OrderByDescending(x => MoteurMatch.Ovr(x.j)).ToList();
            if (fl.Count == 0) LotC.Vide(f, "acad", T("u.ac.formes.vide"), T("u.ac.formes.vide.d"));
            foreach (var (p, s) in fl)
            {
                var t = p.Team != null ? C.Team(p.Team) : null; var pid = p.Id;
                var b = B(f, "", () => FicheJoueur.Ouvrir(pid), "gx-l");
                b.Add(new Portrait(p.Nom, t?.Col[0] ?? "#3b4659", t?.Col[1] ?? "#8e9bb1", 34, p.Id));
                var tx = El(b, "col"); tx.style.marginLeft = 10; tx.style.flexGrow = 1; tx.style.flexShrink = 1;
                L(tx, p.Nom, "gras"); L(tx, T("u.ac.promu", ("s", s)) + " · " + (t != null ? t.Name : T("fen.libre")), "tiny");
                if (t != null && t.Id == C.S.User) L(b, T("u.cer.votreclub"), "tag", "on").style.marginRight = 10;
                int o = MoteurMatch.Ovr(p); L(b, o.ToString(), "ovr", Obc(o));
            }
            var pe = LotC.Carte(rx, T("u.ac.pepites"), null, "lc-d");
            L(pe, T("u.ac.pepites.d"), "petit", "mute").style.marginBottom = 8;
            var pl = C.PepitesHistorique().Where(x => x.Pid != null).Take(10).ToList();
            if (pl.Count == 0) Eb.Vide(pe, "acad", T("u.ac.pepites.vide"));
            foreach (var x in pl)
            {
                var p = C.Pl(x.Pid); var t = p?.Team != null ? C.Team(p.Team) : null;
                var l = El(pe, "ligne", "lc-row");
                var tx = El(l, "col"); tx.style.flexGrow = 1; tx.style.flexShrink = 1;
                L(tx, x.Nom, "gras"); L(tx, T("u.ac.nee", ("s", x.S), ("r", x.Reg)) + " · " + (t != null ? t.Name : p != null ? T("fen.libre") : T("u.ac.disparu")), "tiny");
                if (x.Club == C.S.User) L(l, T("u.cer.votreclub"), "tag", "on");
                if (p != null) { int o = MoteurMatch.Ovr(p); L(l, o.ToString(), "ovr", Obc(o)).style.marginLeft = 8; }
            }
        }
    }

    /// <summary>Fenêtres de l'académie : fiche d'un jeune ou d'un prospect (tiroir à droite), rapport de recruteur, promotion.</summary>
    public static class AcademieUi
    {
        /// <summary>Promotion en équipe première (premier contrat de 3 saisons), avec la bulle du cœur.</summary>
        public static void Promouvoir(string pid, Action apres)
        {
            var C = Jeu.I.C; var nom = C.JeuneDe(pid)?.J.Nom;
            var r = C.PromouvoirJeune(pid);
            if (r.Ok) { AcademieEcran.Sel = null; Jeu.I.Toast(T("u.ac.promu.ok", ("j", nom), ("c", C.U().Name))); Jeu.I.Sauver(); apres?.Invoke(); }
            else LotC.Res(r);
        }

        /// <summary>Fiche d'un jeune de l'académie (ou d'un candidat de la promotion annuelle).</summary>
        public static void FicheJeune(string pid)
        {
            var j = Jeu.I; var C = j.C; var y = C.JeuneDe(pid); var u = C.U();
            if (y == null) { Fenetre.Fermer(); return; }
            bool candidat = C.Academie().Candidats.Contains(y);
            var box = Fiche(() => FicheJeune(pid), y.J, u.Col[0], u.Col[1], T("u.eb.ac.sur", ("c", u.Name)), C.PotentielEstime(pid), 100, out var corps);
            // jury 8 : les cartes NOTE, PROGRÈS, CERNÉ, MORAL n'avaient qu'un filet courbe : la carte KPI commune, avec un contexte
            var kp = El(corps, "ligne", "eb-kpis", "eb-fi-kpis", "eb-ac-fkpis");
            int o = MoteurMatch.Ovr(y.J);
            var tous = C.JeunesAcademie().Select(x => (double)MoteurMatch.Ovr(x.J)).ToList();
            // jury 13 : « 1er ex æquo sur 4 » sur trois lignes : la tuile Note prend la place qu'il lui faut (rang sur une ligne)
            var kno = Composants.Kpi(kp, o.ToString(), T("u.ac.c.note"), rang: candidat || tous.Count == 0 ? null : Eb.RangDe(tous, o), note: candidat ? T("u.ac.cand.t") : null);
            kno.AddToClassList("eb-ac-knote");
            // jury 24 (n° 5) : « 1er ex æquo sur 4 » (150 px pour 137) : la forme courte « 1er/4 » quand la tuile est trop étroite,
            // la phrase entière en infobulle
            if (!candidat && tous.Count > 0 && kno.Q<Label>(className: "ds-kpi-rang") is Label rgl)
                Eb.FormeAjustee(rgl, () => Eb.PlaceDansRangee(rgl), Eb.RangDe(tous, o), Eb.RangTexte(Eb.Rang(tous, o), tous.Count));
            if (y.OvrArrivee > 0) { int dp = o - y.OvrArrivee; Composants.Kpi(kp, (dp >= 0 ? "+" : "−") + Math.Abs(dp), T("u.ac.c.prog"), note: T("u.ac.arrivee", ("n", y.OvrArrivee))); }
            else Composants.Kpi(kp, "—", T("u.ac.c.prog"), note: T("u.eb.ac.prog.nouveau"));
            Composants.Kpi(kp, Math.Round(y.Know).ToString(), T("u.eb.ac.cerne"), unite: "%", note: T("u.eb.ac.cerne.n")).tooltip = T("u.ac.k.connu"); // jury 7 : « CERNÉ » seul, sur une ligne
            Composants.Kpi(kp, Math.Round(y.J.Mor).ToString(), T("fen.moral"), note: T(Personnalites.HumeurCle(y.J.Mor)));
            var info = El(corps, "carte", "lc-fiche-info");
            LotC.Kv(info, T("u.ac.origine"), T("p18.origine." + y.Origine) + " · " + T("u.ac.saison", ("s", y.Arrivee)));
            if (!string.IsNullOrEmpty(y.Tendance)) LotC.Kv(info, T("u.ac.c.forme"), T("p18.tend." + y.Tendance));
            LotC.Kv(info, T("u.ac.saisonam"), y.Mj > 0 ? T("u.ac.saisonam.v", ("m", y.Mj), ("v", y.V), ("b", y.Buts), ("p", y.Passes)) + " · " + T("u.ac.notemoy", ("n", AcademieEcran.Dec1(y.NoteMoy))) : T("u.ac.saisonam.0"));
            if (y.Pret != null) LotC.Kv(info, T("u.ac.pret"), y.Pret);
            L(info, T("u.eb.ac.connu.d"), "tiny", "mute").style.marginTop = 6;
            Attributs(corps, y.J, 100);
            var act = El(corps, "ligne", "lc-actions", "lc-fiche-act");
            if (candidat)
            {
                B(act, T("u.ac.integrer"), () => { if (LotC.Res(C.IntegrerCandidat(pid), "u.ac.integre")) { Fenetre.Fermer(); j.Afficher(new AcademieEcran(), false); } }, "go", "s");
                LotC.Confirmer(act, T("u.ac.refuser"), () => { if (LotC.Res(C.RefuserCandidat(pid), "u.ac.refuse")) { Fenetre.Fermer(); j.Afficher(new AcademieEcran(), false); } });
            }
            else
            {
                var pro = B(act, T("u.eb.ac.promouvoir"), () => Promouvoir(pid, () => { Fenetre.Fermer(); j.Afficher(new AcademieEcran(), false); }), "go", "s"); pro.tooltip = T("u.eb.ac.promouvoir.d");
                if (y.J.Age < 16) Eb.Off(pro, T("p18.r.jeune", ("n", 16)));
                if (y.Pret == null) B(act, T("u.ac.preter"), () => LotC.Res(C.PreterJeune(pid), "u.ac.prete.ok", () => { j.Afficher(new AcademieEcran(), false); FicheJeune(pid); }), "btn", "g", "s");
                else B(act, T("u.ac.rappeler"), () => LotC.Res(C.RappelerJeune(pid), "u.ac.rappele", () => { j.Afficher(new AcademieEcran(), false); FicheJeune(pid); }), "btn", "g", "s");
                LotC.Confirmer(act, T("u.ac.liberer"), () => { if (LotC.Res(C.LibererJeune(pid), "u.ac.libere")) { Fenetre.Fermer(); j.Afficher(new AcademieEcran(), false); } });
            }
            foreach (var b in act.Children()) { b.style.marginRight = 8; Eb.Fixe(b); }
            if (!candidat) RaisonPromo(corps, y.J);
        }

        /// <summary>Jury 8 : « Promouvoir » cadenassé disait seulement pourquoi au survol ; la raison est maintenant écrite sous les actions.</summary>
        internal static void RaisonPromo(VisualElement parent, Joueur p)
        {
            if (p == null || p.Age >= 16) return;
            var z = El(parent, "ligne", "eb-ac-raison");
            var ic = new Icone("cadenas", 16); ic.style.flexShrink = 0; ic.style.marginRight = 8; z.Add(ic);
            var l = L(z, T("u.eb.ac.promo.age", ("j", p.Nom), ("a", p.Age), ("n", 16)), "t-legende");
            l.style.whiteSpace = WhiteSpace.Normal; l.style.flexShrink = 1;
        }

        /// <summary>Fiche d'un prospect du classement amateur : ce que vos recruteurs en savent, suivre, faire venir à l'académie.</summary>
        public static void FicheProspect(string id)
        {
            var j = Jeu.I; var C = j.C; var x = C.ProspectDe(id);
            if (x == null) { Fenetre.Fermer(); return; }
            var p = C.JoueurDe(x); var e = C.PotentielEstime(id);
            bool suivi = C.ProspectsSuivis().Contains(id);
            var box = Fiche(() => FicheProspect(id), p, "#2f80ff", "#8fb8ff", (x.Club != null ? C.Team(x.Club)?.Name : null) ?? T("u.ac.amateur", ("r", LotC.Region(x.Reg))), e, x.Know, out var corps);
            var kp = El(corps, "ligne", "eb-kpis", "eb-fi-kpis", "eb-ac-fkpis");
            Composants.Kpi(kp, x.Know >= 10 ? LotC.Note(e) : "—", T("u.ac.c.note"), note: x.Know >= 10 ? T("u.eb.ac.estime") : T("u.eb.ac.inconnu"));
            Composants.Kpi(kp, T("p18.rang." + Carriere.RangDe(x.Cote)), T("u.ac.c.rang"), note: T("u.eb.ac.cote", ("n", x.Cote))).AddToClassList("eb-ac-mot");
            Composants.Kpi(kp, Math.Round(x.Know).ToString(), T("rec.connaissance"), unite: "%", note: T("u.eb.ac.cerne.n"));
            Composants.Kpi(kp, x.Titres.ToString(), T("u.ac.titres"), note: T("u.eb.ac.titres.n"));
            var info = El(corps, "carte", "lc-fiche-info");
            LotC.Kv(info, T("u.ac.juge"), T("rec.jugement", ("n", C.JugeRegion(x.Reg))));
            if (x.Club == null) LotC.Kv(info, T("u.ac.prix"), Carriere.Keur(C.PrixProspect(x)));
            if (!string.IsNullOrEmpty(x.Tendance)) LotC.Kv(info, T("u.ac.c.forme"), T("p18.tend." + x.Tendance));
            L(info, x.Know < 25 ? T("u.ac.peu.connu") : T("u.eb.ac.connu.d"), "tiny", "mute").style.marginTop = 6;
            Attributs(corps, p, x.Know);
            var act = El(corps, "ligne", "lc-actions", "lc-fiche-act");
            B(act, suivi ? T("rec.nesuivre") : T("u.ac.suivre"), () => LotC.Res(C.SuivreProspect(id, !suivi), suivi ? null : "u.ac.suivi.ok", () => { j.Afficher(new AcademieEcran(), false); FicheProspect(id); }), "btn", "g", "s");
            if (x.Club == null)
            {
                var rv = B(act, T("u.ac.recruter", ("f", Carriere.Keur(C.PrixProspect(x)))), () =>
                {
                    var r = C.RecruterProspect(id);
                    if (LotC.Res(r, "u.ac.recrute.ok")) { Fenetre.Fermer(); AcademieEcran.Vue = "effectif"; AcademieEcran.Sel = r.Joueur?.Id; j.Afficher(new AcademieEcran(), false); }
                }, "go", "s");
                if (x.Know < 25) Eb.Off(rv, T("p18.r.connu", ("n", 25)));
            }
            else L(act, T("u.ac.autreclub", ("c", C.Team(x.Club)?.Name ?? "")), "petit", "mute");
            foreach (var b in act.Children()) { b.style.marginRight = 8; Eb.Fixe(b); }
        }

        /// <summary>Rapport d'un recruteur : ce qu'il croit, à la date du rapport (avis, fourchette, points forts et faibles, caractère).</summary>
        public static void Rapport(string id)
        {
            var j = Jeu.I; var C = j.C; var r = C.Rapports().FirstOrDefault(x => x.Id == id);
            if (r == null) { Fenetre.Fermer(); return; }
            var box = Fenetre.Ouvrir(() => Rapport(id), "lc-fen");
            Fenetre.Tete(box, T("u.ac.rapport.t", ("j", r.Nom)));
            L(box, T("u.ac.par", ("s", r.ScoutNom)) + " · " + T("msg.datelong", ("s", r.S), ("n", r.W + 1)), "tiny");
            var h = El(box, "ligne", "lc-rap-h");
            h.Add(new Portrait(r.Nom, "#2f80ff", "#8fb8ff", 64, r.Pid));
            var tx = El(h, "col"); tx.style.marginLeft = 12; tx.style.flexGrow = 1;
            L(tx, r.Nom, "titre-2");
            L(tx, T("fen.ans", ("n", r.Age)) + " · " + Regie.Role(r.Role) + " · " + LotC.Region(r.Reg) + " · " + T("p18.rang." + Carriere.RangDe(r.Cote)), "petit", "mute");
            LotC.Etat(h, T("p18.avis." + r.Avis), r.Avis == "signer" ? 1 : r.Avis == "suivre" ? 0 : -1);
            var k = El(box, "kpis");
            LotC.Kpi(k, T("p18.etoiles", ("a", LotC.Dec(r.EtoilesMin)), ("b", LotC.Dec(r.EtoilesMax))), T("gar.potentiel"));
            LotC.Kpi(k, r.OvrMin == r.OvrMax ? r.OvrMin.ToString() : r.OvrMin + "–" + r.OvrMax, T("u.ac.c.note"));
            var fo = El(box, "ligne-haut", "lc-duo");
            var a = El(fo, "carte", "lc-g"); L(a, T("u.ac.forts").ToUpperInvariant(), "ch-t");
            foreach (var f in r.Forts) L(a, "+ " + T("u.attr." + f), "good", "petit");
            var b = El(fo, "carte", "lc-g"); L(b, T("u.ac.faibles").ToUpperInvariant(), "ch-t");
            foreach (var f in r.Faibles) L(b, "− " + T("u.attr." + f), "bad", "petit");
            if (r.Arch != null && Langue.Existe("p11.arch." + r.Arch)) L(box, T("u.ac.caractere", ("a", T("p11.arch." + r.Arch))), "petit").style.marginTop = 10;
            var act = El(box, "ligne", "lc-actions");
            if (C.ProspectDe(r.Pid) != null) B(act, T("u.ac.voir.prospect"), () => FicheProspect(r.Pid), "go", "s");
            else L(act, T("u.ac.parti"), "petit", "mute");
        }

        /* ---------- morceaux de fiche ---------- */

        static VisualElement Fiche(Action refaire, Joueur p, string c0, string c1, string club, EstimationPotentiel est, double know, out VisualElement corps)
        {
            var box = Fenetre.Ouvrir(refaire, "fen-fiche");
            Eb.Tiroir(box); // jury 7 : sous la barre de navigation, voile sombre sur le tableau, fondu en bas
            box.AddToClassList("eb-ac-fiche"); Profondeur.Poser(box, 3);
            TableauReduit(box); // jury 6 : tiroir sur les deux cinquièmes droits, la colonne NOTE de la liste reste visible
            var sv = new ScrollView { verticalScrollerVisibility = ScrollerVisibility.Hidden, horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            sv.AddToClassList("fi-sv"); box.Add(sv);
            var h = El(sv, "fi-tete");
            h.Add(new FondBandeau(c0, c1));
            var vi = El(h, "fi-visage"); vi.Add(new Portrait(p.Nom, c0, c1, 104, p.Id, true));
            var hn = El(h, "col", "fi-id");
            L(hn, club.ToUpperInvariant(), "t-surtitre", "eb-ac-sur"); // jury 9 : surtitre en capitales, comme les autres tiroirs
            L(hn, p.Nom, "fi-nom");
            var ri = El(hn, "ligne", "fi-ri");
            L(ri, Regie.Role(p.Role), "tag", "r-" + p.Role);
            L(ri, T("fen.ans", ("n", p.Age)) + " · " + p.Nat, "petit").style.marginLeft = 8;
            var pt = El(hn, "ligne"); pt.style.marginTop = 6; pt.Add(new EtoilesEb(est, 18)); L(pt, LotC.Etoiles(est), "petit").style.marginLeft = 8;
            B(h, "✕  " + T("fen.fermer"), Fenetre.Fermer, "btn", "g", "s", "fi-fermer", "eb-fi-fermer"); // jury 7 : le même bouton que la fiche joueur
            corps = El(sv, "fi-corps", "lc-fiche-corps");
            // caractère (P11) en mots
            if (know >= 25) VestiaireUi.Archetype(corps, Personnalites.De(p));
            return box;
        }

        /// <summary>
        /// Jury 8 : le tiroir coupait la colonne POTENTIEL du tableau. Tant qu'il est ouvert, l'écran de l'académie se replie à gauche
        /// du tiroir (classe eb-ac-tiroir : marge droite de la largeur du tiroir, colonne d'aperçu masquée, qui répète le tiroir).
        /// </summary>
        static void TableauReduit(VisualElement box)
        {
            if (box == null) return;
            var arbre = box.panel?.visualTree;
            if (arbre == null) { box.schedule.Execute(() => { if (box.panel != null) TableauReduit(box); }).StartingIn(0); return; }
            var ecran = arbre.Q(className: "eb-ac"); if (ecran == null) return;
            ecran.AddToClassList("eb-ac-tiroir");
            // jury 9 : on ne voyait plus que « NOM » sous le tiroir : l'écran se replie à sa gauche (marge de la ScrollView, la règle
            // sur le conteneur interne ne prenait pas) et le voile s'éclaircit pour que le tableau reste lisible
            box.parent?.AddToClassList("eb-voile-leger");
            box.RegisterCallback<DetachFromPanelEvent>(_ => ecran.schedule.Execute(() =>
            {
                var t = ecran.panel?.visualTree;
                if (t == null || t.Q(className: "eb-ac-fiche") == null) ecran.RemoveFromClassList("eb-ac-tiroir");
            }).StartingIn(0));
        }

        /// <summary>Attributs par groupe : exacts quand le club connaît bien le joueur, en fourchette sinon, « ? » s'il est inconnu.</summary>
        static void Attributs(VisualElement corps, Joueur p, double know)
        {
            var at = El(corps, "ligne-haut", "fi-attrs", "lc-attrs");
            double un = (1 - Math.Min(100, know) / 100) * 4;
            foreach (var gr in new[] { "m", "j", "x" })
            {
                var c = El(at, "col", "fi-col");
                L(c, T("u.grp." + gr).ToUpperInvariant(), "fi-gr", "t-surtitre");
                for (int a = 0; a < Attr.Nombre; a++)
                {
                    if (Attr.Groupes[a] != gr) continue;
                    var l = El(c, "ligne", "fi-l");
                    // jury 9 : le même libellé que le Garage (« Vitesse d'exécution », plus d'abréviation), en taille de légende
                    // jury 24 (n° 5) : plus d'ellipse (« Vitesse d'exéc… ») : nom entier, court ou mini selon la place, nom complet en infobulle
                    var ln = Eb.NomAttr(l, a, "fi-l-n", "eb-ac-attr-n"); string ck = Attr.Cles[a];
                    Eb.FormeAjustee(ln, () => Eb.PlaceDansRangee(ln), T("u.attr." + ck),
                        Langue.Existe("u.eb.attr.court." + ck) ? T("u.eb.attr.court." + ck) : null, Langue.Existe("u.eb.attr.mini." + ck) ? T("u.eb.attr.mini." + ck) : null);
                    if (know < 10) { L(l, "—", "fi-l-v", "mute").tooltip = T("u.eb.fi.attr.inc"); continue; }
                    int v = (int)Math.Round(p.A[a]);
                    int lo = (int)Math.Max(1, Math.Round(p.A[a] - un)), hi = (int)Math.Min(20, Math.Round(p.A[a] + un));
                    var x = L(l, hi - lo <= 0 ? v.ToString() : lo + "–" + hi, "fi-l-v"); x.style.color = Garage.Vc(v);
                }
            }
        }
    }
}
