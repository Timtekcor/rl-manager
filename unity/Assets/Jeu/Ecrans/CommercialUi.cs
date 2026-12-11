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
    /// Onglet Club › Commercial (P20, #426, docs/GDD.md § 21) : sponsors (contrats, satisfaction, offres, négociation), créateurs de
    /// contenu et streams Glint des joueurs, base de fans (taille, régions, collection de maillots, journée des fans), maison d'équipe.
    /// Les marques et la plateforme Glint sont inventées. Toutes les sommes passent par le cœur (Debiter / Crediter).
    /// </summary>
    public sealed class CommercialEcran : Ecran
    {
        /// <summary>Vue : sponsors, contenu, fans, maison.</summary>
        public static string Vue = "sponsors";

        public override VisualElement Construire()
        {
            var j = Jeu.I; var C = j.C; var u = C.U();
            var racine = El("col", "bureau", "aere", "ec-com-ecran"); // passe 26 : classe racine propre (règles USS préfixées) // 5e vérification : écran dense, aéré (Theme/Interface.uss)
            Regie.Entete(racine, C, u, "com");
            var ec = new ScrollView { verticalScrollerVisibility = ScrollerVisibility.Hidden, horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            ec.AddToClassList("ecran"); racine.Add(ec);
            int no = C.OffresSponsors().Count;
            var lct = LotC.Tete(ec, T("u.com.titre"), T("u.com.d"),
                new[] { ("sponsors", T("u.com.v.sponsors") + (no > 0 ? " · " + T("u.ec.com.noffres", ("n", no)) : "")), ("contenu", T("u.com.v.contenu")), ("fans", T("u.com.v.fans")), ("maison", T("u.com.v.maison")) },
                Vue, v => { Vue = v; Rafraichir(); });
            // passe 21 (mise en page 1280×720 dédiée) : la phrase d'aide passe en infobulle du titre en fenêtre basse
            var aide = lct.Q<Label>(className: "petit"); if (aide != null) { aide.AddToClassList("ec-aide-720"); var ti = lct.Q<Label>(className: "titre"); if (ti != null) ti.tooltip = aide.text; }
            if (Vue == "contenu") Contenu(ec, C, u);
            else if (Vue == "fans") Fans(ec, C, u);
            else if (Vue == "maison") Maison(ec, C);
            else Sponsors(ec, C);
            Regie.Cascade(racine);
            LotC.FocusEcran(this, racine);
            return racine;
        }

        /* ---------- sponsors ---------- */

        void Sponsors(VisualElement ec, Carriere C)
        {
            var actifs = C.SponsorsActifs(); var offres = C.OffresSponsors(); var e = C.Club();
            // passe interface 6 (jury 5, D4) : chaque KPI a son contexte (par mois, places libres, tendance des fans, palier d'humeur)
            // passe 19 (jury 18, « pour 10 » : un héros visuel sur chaque écran de gestion) : les KPI passent dans un bandeau aux
            // couleurs du club ; le revenu des marques par semaine en devient le grand chiffre (compteur animé), les trois autres
            // restent des pastilles à droite. Mêmes chiffres, même source, une rangée de hauteur voisine
            var hero = El(ec, "carte", "ligne", "ec-com-heros");
            var uc = C.U(); hero.Add(new FondBandeau(uc.Col[0], uc.Col.Length > 1 ? uc.Col[1] : null, .5f));
            var hg = El(hero, "col", "ec-com-heros-g");
            var kp = El(hero, "ligne", "ec-com-kpis");
            double ps = C.SponsorsParSemaine();
            // passe 15 (jury 13, n° 2) : les 602 €/semaine sans marque signée sont le CONTRAT MAILLOT DE LA LIGUE (FixeDe : SPONS de la
            // réputation, versé tant qu'aucune marque n'a le maillot), pas « 1 contrat » face à « Emplacements 0/4 » : un seul nom
            // partout (KPI, case maillot, Messages), et le nombre de MARQUES signées seulement
            int nm = actifs.Count(x => !x.Ligue); bool aBase = actifs.Any(x => x.Ligue);
            string mois = Carriere.Keur(Math.Round(ps * 4.33));
            L(hg, T("u.com.k.parsem").ToUpperInvariant(), "b-surtitre");
            Func<double, string> fmtPs = x => Carriere.Keur(x);
            var cps = new Compteur("com-parsem", ps, fmtPs); cps.AddToClassList("t-affiche"); cps.AddToClassList("t-num"); hg.Add(cps);
            EcC.Monter(cps, ps, fmtPs, this, "com-parsem"); // passe 26 (mouvement) : le point focal monte à l'entrée (450 ms)
            L(hg, aBase ? (nm > 0 ? T("u.ec.com.mois.mixte", ("v", mois), ("n", nm)) : T("u.ec.com.mois.base", ("v", mois))) : T("u.ec.com.mois", ("v", mois), ("n", nm)), "t-legende", "ec-com-heros-n");
            // passe 8 (jury 7, n° 54) : le contrat de base de la ligue n'occupe AUCUN emplacement (il est versé en attendant une marque)
            int pris = Math.Min(actifs.Count(x => !x.Ligue), 1 + Carriere.PARTENAIRES_MAX), places = 1 + Carriere.PARTENAIRES_MAX;
            Composants.Kpi(kp, pris.ToString(), T("u.com.k.empl"), unite: "/ " + places,
                note: pris < places ? T(offres.Count > 0 ? "u.ec.com.libres.o" : "u.ec.com.libres", ("n", places - pris)) : T("u.ec.com.complet"));
            // passe 9 (jury 8, n° 45) : « Attrait 97 % » se lisait comme une note sur 100, invraisemblable pour un club de réputation
            // 20. C.Attrait() est un COEFFICIENT sur les offres des marques (0,7 à 1,4 ; 1 = un club de votre rang) : on affiche
            // l'écart signé (−3 %), sa couleur, et l'échelle en infobulle
            // passe 12 (jury 11, n° 23) : « −3 % » sans couleur ni sens : la valeur prend la couleur de son signe et la note dit ce
            // qu'elle mesure (les offres des marques face à un club de votre rang)
            int pa = (int)Math.Round((C.Attrait() - 1) * 100);
            var ka = Composants.Kpi(kp, AttraitTexte(C.Attrait()), T("u.com.k.attrait"),
                note: pa < 0 ? T("u.ec.com.attrait.moins", ("p", -pa)) : pa > 0 ? T("u.ec.com.attrait.plus", ("p", pa)) : T("u.ec.com.attrait.egal"));
            ka.tooltip = T("u.ec.com.attrait.d");
            if (pa != 0) ka.Q(className: "ds-kpi-v")?.AddToClassList(pa < 0 ? "bad" : "good");
            // passe 15 (jury 13, n° 3) : la mini-courbe des FANS montait à côté d'un attrait négatif (lu comme la courbe de l'attrait) :
            // le KPI garde sa phrase ; l'échelle et ce qui fait l'attrait sont dans la carte « Attrait pour les marques »
            double hu = C.HumeurFans();
            // passe 8 (jury 7, n° 55) : l'humeur en badge (Enthousiastes / Partagés / Mécontents) puis sa conséquence, sans « = » en tête
            var kh = Composants.Kpi(kp, Math.Round(hu).ToString(), T("u.com.k.humeur"), unite: "/ 100",
                note: T(hu >= 60 ? "u.ec.com.hum.bon" : hu >= 40 ? "u.ec.com.hum.moy" : "u.ec.com.hum.bas"));
            var ctxh = kh.Q(className: "ds-kpi-ctx");
            if (ctxh != null) { var bh = L(T(hu >= 60 ? "u.ec.com.hum.bon.b" : hu >= 40 ? "u.ec.com.hum.moy.b" : "u.ec.com.hum.bas.b"), "tag", hu >= 60 ? "etat-good" : hu >= 40 ? "etat-neutre" : "etat-bad", "ec-com-hum"); ctxh.Insert(0, bh); }
            kh.AddToClassList("dernier");

            // passe 18 (jury 17, n° 4) : plus de rangée étirée jusqu'au pli (les cases « Sponsor maillot » et « Partenaire »
            // montaient à ~250 px pour 3 lignes) ni de liste à défilement interne : chaque carte a sa hauteur NATURELLE.
            // Gauche : vos marques, puis deux colonnes (emplacements et agence | attrait) ; droite : les propositions, compactes
            // (la première dépliée, les autres sur une ligne avec « Signer »), qui tiennent sans défilement à 1600×900.
            var rx = El(ec, "ligne-haut", "lc-duo", "ec-com-rx");
            var gc = El(rx, "col", "lc-g");
            // passe 13 (jury 12, n° 16) : la carte « Vos sponsors » ne vient qu'avec une vraie marque signée
            if (actifs.Any(x => !x.Ligue))
            {
                var g = LotC.Carte(gc, T("u.com.vos"));
                foreach (var c in actifs.Where(x => !x.Ligue).OrderBy(x => x.Place == "maillot" ? 0 : 1)) Contrat(g, C, c);
            }
            var duo = El(gc, "ligne-haut", "ec-com-duo");
            var ca = El(duo, "col", "ec-com-duo-a");
            Emplacements(ca, C, actifs, offres.Count);
            int reste = e.DerRecherche + Carriere.RECHERCHE_ECART - C.SemAbs;
            // passe 23 (jury 22, n° 5) : en 1280×720 la carte Agence n'était qu'un liseré sous le pli : elle n'est pas posée ; son
            // action monte dans l'en-tête de la carte des propositions (forme courte, la description en infobulle), au-dessus du pli
            // passe 24 (jury 23, n° 5) : encore un liseré en 720p : Composants.Compact peut être faux à la construction (la classe
            // « compact » n'est posée qu'au premier calcul de géométrie). Les deux formes sont posées ; la feuille EcransC.uss
            // n'affiche que la bonne (.compact : carte Agence en display none, action courte dans l'en-tête des propositions)
            {
                var ag = LotC.Carte(ca, T("u.com.agence"), null, "ec-com-ag");
                L(ag, T("u.com.agence.d", ("f", Carriere.Keur(Carriere.RECHERCHE_COUT))), "petit", "mute", "ec-com-ag-d");
                ag.tooltip = T("u.com.agence.d", ("f", Carriere.Keur(Carriere.RECHERCHE_COUT))); // passe 27 : à 1600×900 la phrase passe en infobulle (EcransC.uss)
                var b = B(ag, T("u.com.agence.b", ("f", Carriere.Keur(Carriere.RECHERCHE_COUT))), () => LotC.Res(C.ChercherSponsors(), Rafraichir), offres.Count == 0 ? "go" : "btn", "s", "lc-chercher"); // une seule action pleine (UI-AUDIT) : l'agence l'est seulement sans offre à signer
                if (reste > 0) Composants.Desactiver(b, T("p20.sp.recherche.attente", ("n", reste)));
            }
            var cb = El(duo, "col", "ec-com-duo-b");
            Attrait(cb, C);

            var d = El(rx, "col", "lc-d", "ec-com-d");
            var oc = LotC.Carte(d, T("u.com.offres"), offres.Count.ToString());
            {
                var tq = oc.Q(className: "ch");
                if (tq != null)
                {
                    var ba = B(tq, T("u.ec.com.ag.court", ("f", Carriere.Keur(Carriere.RECHERCHE_COUT))), () => LotC.Res(C.ChercherSponsors(), Rafraichir), offres.Count == 0 ? "go" : "btn", "s", "lc-chercher", "ec-com-ag-t");
                    ba.tooltip = T("u.com.agence") + " · " + T("u.com.agence.d", ("f", Carriere.Keur(Carriere.RECHERCHE_COUT)));
                    if (reste > 0) Composants.Desactiver(ba, T("p20.sp.recherche.attente", ("n", reste)));
                }
            }
            if (offres.Count == 0) LotC.Vide(oc, "com", T("u.com.offres.vide"), T("u.com.offres.vide.d"));
            else
            {
                // passe 12 (jury 11, n° 25) puis 18 : la première dépliée, les autres repliées sur UNE ligne (logo, nom, montant,
                // Signer, ▾) ; chaque proposition est un bloc entier pour le pli propre (ds-pli)
                var lo = El(oc, "col", "ec-com-offres");
                for (int i = 0; i < offres.Count; i++)
                {
                    var of = OffreCompacte(lo, C, offres[i], Rafraichir, i > 0);
                    of.AddToClassList("ds-pli");
                    if (i == offres.Count - 1) of.AddToClassList("dernier");
                }
            }
        }

        /// <summary>
        /// Les emplacements du club : le maillot et les partenaires (PARTENAIRES_MAX), chacun pris (logo, marque, montant)
        /// ou libre (cadre pointillé et la marche à suivre : signer une proposition ou passer par l'agence).
        /// </summary>
        static void Emplacements(VisualElement col, Carriere C, List<ContratSponsor> actifs, int offres)
        {
            var c = LotC.Carte(col, T("u.com.empl"), T("u.com.empl.n", ("n", Math.Min(actifs.Count(x => !x.Ligue), 1 + Carriere.PARTENAIRES_MAX)), ("m", 1 + Carriere.PARTENAIRES_MAX)));
            var g = El(c, "ligne", "com-empl");
            // passe 8 (jury 7, n° 54) : l'emplacement maillot n'est pris que par une MARQUE ; le contrat de la ligue (versé en attendant)
            // est écrit dans la case libre, plus jamais comme s'il occupait la place
            var maillot = actifs.FirstOrDefault(x => x.Place == "maillot" && !x.Ligue);
            var ligue = actifs.FirstOrDefault(x => x.Ligue);
            // passe 7 (jury 6) : quatre cases de même taille, une par emplacement (maillot, puis chaque place de partenaire, prise ou libre)
            var cm = Case(g, C, maillot, T("p20.place.maillot"), offres, false);
            if (maillot == null && ligue != null) L(cm, T("u.ec.com.ligue.attente", ("c", Carriere.Keur(C.FixeDe(ligue)))), "tiny", "lc-wrap", "ec-com-ligue");
            var parts = actifs.Where(x => x.Place == "partenaire").ToList();
            foreach (var pt in parts.Take(Carriere.PARTENAIRES_MAX)) Case(g, C, pt, T("p20.place.partenaire"), offres, false);
            // passe 11 (jury 10, n° 40) : plus trois cases « Partenaire · Libre » identiques de 160 px : les places de partenaire
            // libres tiennent dans UNE case compacte qui les compte (pastilles), à côté de la case détaillée du maillot
            int libres = Carriere.PARTENAIRES_MAX - Math.Min(parts.Count, Carriere.PARTENAIRES_MAX);
            if (libres > 0)
            {
                var cl = El(g, "col", "com-case", "libre", "ec-com-libres-c");
                L(cl, T("p20.place.partenaire").ToUpperInvariant(), "tiny", "com-case-p");
                var pl = El(cl, "ligne", "ec-com-slots");
                for (int i = 0; i < libres; i++) El(pl, "ec-com-slot");
                L(cl, T("u.ec.com.plibres", ("n", libres)), "gras", "com-case-n");
            }
            if (g.childCount > 0) g[g.childCount - 1].style.marginRight = 0;
            if (g.Query(className: "libre").ToList().Count > 0)
            {
                // passe 25 : en compact la marche à suivre passe en infobulle de la carte (une ligne de moins au-dessus du pli)
                string aide = offres > 0 ? T("u.com.libre.offre") : T("u.com.libre.agence");
                L(c, aide, "t-legende", "ec-com-aide"); c.tooltip = aide;
            }
        }

        static VisualElement Case(VisualElement g, Carriere C, ContratSponsor s, string place, int offres, bool grand)
        {
            var e = El(g, "col", "com-case"); if (grand) e.AddToClassList("grand");
            L(e, place.ToUpperInvariant(), "tiny", "com-case-p");
            if (s != null)
            {
                e.AddToClassList("pris");
                string nom = s.Ligue ? T("p20.ligue") : s.Marque;
                e.Add(new LogoMarque(nom, s.Ligue ? "ligue" : s.Cat, grand ? 56 : 44));
                L(e, nom, "gras", "com-case-n");
                L(e, Carriere.Keur(C.FixeDe(s)) + " " + T("u.com.parsem"), "tiny");
            }
            else
            {
                e.AddToClassList("libre");
                L(e, "+", "com-case-plus");
                L(e, T("u.com.libre"), "gras", "com-case-n");
                // passe 10 (jury 9, n° 46) : la marche à suivre n'est plus répétée dans chaque case (une ligne sous la rangée)
            }
            return e;
        }

        /// <summary>Passe 9 : l'attrait (coefficient des offres, 1 = club de votre rang) en écart signé : « −3 % », « +12 % », « ±0 % ».</summary>
        internal static string AttraitTexte(double a)
        {
            int p = (int)Math.Round((a - 1) * 100);
            return (p > 0 ? "+" : p < 0 ? "−" : "±") + Math.Abs(p) + " %";
        }

        /// <summary>
        /// Passe 15 (jury 13, n° 3) : Attrait pour les marques. Avant : une aire de fans plate sur toute la largeur, « −3 % » et
        /// « ATTRAIT » qui flottaient, « 7 018 fans » isolé, sans échelle. Maintenant : la valeur et sa phrase, l'ÉCHELLE réelle du
        /// coefficient (−30 % à +40 %, zéro = club de votre rang, repère à la valeur), puis ce qui la compose, une ligne par facteur
        /// (base de fans face à celle attendue à votre rang, humeur, Major, titre) avec sa part signée. Les parts reprennent la formule
        /// de Carriere.Attrait() (affichage seulement) ; si elles ne retombent pas sur la valeur du cœur, elles ne sont pas montrées.
        /// </summary>
        static void Attrait(VisualElement col, Carriere C)
        {
            var e = C.Club(); var u = C.U(); var sb = C.S.Sb;
            double a = C.Attrait();
            int pa = (int)Math.Round((a - 1) * 100);
            var c = LotC.Carte(col, T("u.com.attrait"), null, "ec-com-att");
            c.tooltip = T("u.ec.com.attrait.d");
            // valeur et phrase sur une ligne
            var tete = El(c, "ligne", "ec-att-tete");
            L(tete, AttraitTexte(a), "t-ecran", "t-num", "ec-att-v", pa < 0 ? "bad" : pa > 0 ? "good" : "mute");
            L(tete, pa < 0 ? T("u.ec.com.attrait.moins", ("p", -pa)) : pa > 0 ? T("u.ec.com.attrait.plus", ("p", pa)) : T("u.ec.com.attrait.egal"), "t-legende", "ec-att-phrase");
            Echelle(c, a);
            // ce qui fait l'attrait
            double fd = Math.Max(1, Carriere.FansDepart(u.Rep)), r = Math.Max(.25, e.Taille / fd), hu = C.HumeurFans();
            double pf = .15 * Math.Log(r, 2), ph = (hu - 50) * .004, pm = sb != null && sb.Maj ? .05 : 0, pt = sb != null && (sb.Mwin || sb.Wwin) ? .1 : 0;
            double brut = 1 + pf + ph + pm + pt;
            if (Math.Abs(Math.Max(.7, Math.Min(1.4, brut)) - a) > .002) return; // formule du cœur changée : pas de parts fausses
            var f = El(c, "col", "ec-att-facteurs");
            Facteur(f, T("u.ec.com.f.fans"), T("u.ec.com.f.fans.d", ("n", Carriere.Milliers((long)Math.Round(e.Taille))), ("m", Carriere.Milliers((long)Math.Round(fd)))), pf);
            Facteur(f, T("u.ec.com.f.humeur"), T("u.ec.com.f.humeur.d", ("n", Math.Round(hu))), ph);
            Facteur(f, T("u.ec.com.f.major"), T(pm > 0 ? "u.ec.com.f.major.oui" : "u.ec.com.f.major.non"), pm);
            Facteur(f, T("u.ec.com.f.titre"), T(pt > 0 ? "u.ec.com.f.titre.oui" : "u.ec.com.f.titre.non"), pt);
            if (brut < .7 || brut > 1.4) L(c, T("u.ec.com.f.borne"), "t-legende", "ec-att-borne");
        }

        /// <summary>Part signée à une décimale (« −1,4 % », « +5,0 % », « ±0 % »).</summary>
        static string Part(double x)
        {
            double p = Math.Round(x * 100, 1);
            if (Math.Abs(p) < .05) return "±0 %";
            return (p > 0 ? "+" : "−") + Math.Abs(p).ToString("0.0", System.Globalization.CultureInfo.GetCultureInfo(Langue.Code == "en" ? "en-US" : "fr-FR")) + " %";
        }

        /// <summary>Une ligne de facteur : nom, détail chiffré, barre miroir autour de zéro (±20 %), part signée alignée à droite.</summary>
        static void Facteur(VisualElement f, string nom, string detail, double part)
        {
            var l = El(f, "ligne", "ec-att-f");
            var tx = El(l, "col", "ec-att-f-tx");
            L(tx, nom, "t-corps", "t-fort");
            L(tx, detail, "t-legende", "ec-att-f-d");
            l.tooltip = nom + " · " + detail; // passe 27 : le détail chiffré en infobulle à 1600×900 (ligne en retrait, EcransC.uss)
            var b = El(l, "ec-att-f-barre");
            El(b, "ec-att-f-zero");
            if (Math.Abs(part) >= .0005)
            {
                var fl = El(b, "ec-att-f-plein", part < 0 ? "bad" : "good");
                float w = (float)Math.Min(50, Math.Abs(part) / .2 * 50);
                EcC.Remplir(fl, Math.Max(2, w), 60); // passe 26 (mouvement) : la part se remplit depuis le zéro (< 600 ms)
                if (part < 0) fl.style.right = Length.Percent(50); else fl.style.left = Length.Percent(50);
                fl.style.backgroundColor = part < 0 ? Regie.Mauvais : Regie.Bon;
            }
            L(l, Composants.Tab(Part(part)), "t-num", "t-corps", "ec-att-f-v", part <= -.0005 ? "bad" : part >= .0005 ? "good" : "mute");
        }

        /// <summary>
        /// Échelle de l'attrait : piste de −30 % à +40 % (bornes du cœur, 0,7 à 1,4), zéro marqué (« votre rang »), remplissage du zéro à
        /// la valeur (rouge en dessous, vert au-dessus), repère rond à la valeur ; graduations −30 %, 0, +40 % dessous.
        /// </summary>
        static void Echelle(VisualElement c, double a)
        {
            const double MIN = .7, MAX = 1.4;
            float P(double x) => (float)((Math.Max(MIN, Math.Min(MAX, x)) - MIN) / (MAX - MIN) * 100);
            float z = P(1), v = P(a);
            var w = El(c, "col", "ec-att-echelle");
            var piste = El(w, "ec-att-piste");
            if (Math.Abs(v - z) > .2f)
            {
                var pl = El(piste, "ec-att-piste-plein");
                // passe 26 (mouvement) : l'écart se remplit depuis le zéro (« votre rang ») vers la valeur
                if (v < z) pl.style.right = Length.Percent(100 - z); else pl.style.left = Length.Percent(z);
                EcC.Remplir(pl, Math.Abs(v - z));
                pl.style.backgroundColor = a < 1 ? Regie.Mauvais : Regie.Bon;
            }
            var zt = El(piste, "ec-att-piste-zero"); zt.style.left = Length.Percent(z);
            var m = El(piste, "ec-att-repere"); m.style.left = Length.Percent(v);
            Color cm = a < .995 ? Regie.Mauvais : a > 1.005 ? Regie.Bon : new Color(.85f, .88f, .92f);
            m.style.borderTopColor = cm; m.style.borderBottomColor = cm; m.style.borderLeftColor = cm; m.style.borderRightColor = cm;
            var gr = El(w, "ec-att-grad");
            foreach (var (pos, txt, cl) in new[] { (0f, T("u.ec.com.f.min"), "ec-att-g0"), (z, T("u.ec.com.f.rang"), "ec-att-gz"), (100f, T("u.ec.com.f.max"), "ec-att-g1") })
            {
                var g = L(gr, txt, "t-legende", "ec-att-g", cl);
                g.style.left = Length.Percent(pos);
            }
        }

        void Contrat(VisualElement g, Carriere C, ContratSponsor c)
        {
            var l = El(g, "col", "lc-sponsor");
            var h = El(l, "ligne");
            h.Add(new LogoMarque(c.Ligue ? T("p20.ligue") : c.Marque, c.Ligue ? "ligue" : c.Cat, 44));
            var tx = El(h, "col"); tx.style.marginLeft = 12; tx.style.flexGrow = 1; tx.style.flexShrink = 1;
            L(tx, c.Ligue ? T("p20.ligue") : c.Marque, "titre-2");
            // passe 8 : le contrat de la ligue est un revenu de base, pas un « Sponsor maillot »
            L(tx, c.Ligue ? T("u.ec.com.base") : T("p20.place." + c.Place) + (c.Ligue ? "" : " · " + T("coeur.p20.cat." + c.Cat) + (c.Excl ? " · " + T("u.com.exclusif") : "")), "tiny", "lc-wrap");
            var dr = El(h, "col", "lc-sp-montant");
            L(dr, Carriere.Keur(C.FixeDe(c)), "chiffre"); L(dr, T("u.com.parsem"), "tiny");
            // passe 12 (jury 11, n° 24) : carte « Vos sponsors » compacte : l'explication du contrat de la ligue (redite de la case
            // maillot « la ligue verse… en attendant ») passe en infobulle
            if (c.Ligue) { l.tooltip = T("u.com.ligue.d"); l.AddToClassList("ec-com-ligue-l"); return; }
            var k = El(l, "ligne", "lc-sp-l");
            L(k, T("u.com.fin", ("s", c.Fin)), "petit").style.marginRight = 14;
            if (c.Top4 > 0) L(k, T("u.com.top4", ("f", Carriere.Keur(c.Top4))), "petit").style.marginRight = 14;
            if (c.Titre > 0) L(k, T("u.com.titre.p", ("f", Carriere.Keur(c.Titre))), "petit");
            var sat = El(l, "ligne", "lc-sp-l");
            var ls = L(sat, T("u.com.satis"), "tiny"); ls.style.minWidth = 90; ls.style.flexShrink = 0; ls.style.marginRight = 10;
            var bar = new Barre(c.Satis, c.Satis >= 45 ? Regie.Bon : c.Satis >= 25 ? Regie.Moyen : Regie.Mauvais); sat.Add(bar);
            LotC.Etat(sat, T(Carriere.SatisfactionCle(c)), c.Satis >= 45 ? 1 : c.Satis >= 25 ? 0 : -1).style.marginLeft = 10;
            var act = El(l, "ligne", "lc-actions");
            var id = c.Id;
            int reste = c.DerActiv + Carriere.ACTIVATION_ECART - C.SemAbs;
            var a = B(act, T("u.com.activer"), () => LotC.Res(C.ActiverSponsor(id), Rafraichir), "btn", "s");
            a.tooltip = T("u.com.activer.d");
            if (reste > 0) Composants.Desactiver(a, T("p20.sp.activ.attente", ("n", reste)));
            a.style.marginRight = 8;
            LotC.Confirmer(act, T("u.com.rompre", ("f", Carriere.Keur(c.Fixe * 6))), () => LotC.Res(C.RompreSponsor(id), Rafraichir));
        }

        /// <summary>Une offre de sponsor et ses boutons (aussi dans Messages).</summary>
        public static void Offre(VisualElement parent, Carriere C, ContratSponsor o, Action apres, bool replie = false)
        {
            var l = El(parent, "col", "lc-sponsor", "lc-offre-sp");
            if (replie) l.AddToClassList("ec-com-replie");
            var h = El(l, "ligne");
            h.Add(new LogoMarque(o.Marque, o.Cat, 40));
            var tx = El(h, "col"); tx.style.marginLeft = 12; tx.style.flexGrow = 1; tx.style.flexShrink = 1;
            // jury 3 : « Exclusif » à côté du nom de la marque (toujours au même endroit), plus dans la ligne des montants où il passait à la ligne
            var nm = El(tx, "ligne"); L(nm, o.Marque, "gras");
            if (o.Excl) L(nm, T("u.com.exclusif"), "tag").style.marginLeft = 8;
            var dr = El(h, "col", "lc-sp-montant");
            L(dr, Carriere.Keur(o.Fixe), "chiffre"); L(dr, T("u.com.parsem"), "tiny");
            // passe 10 (jury 9, n° 44) : « Sponsor maillot… », « Partenaire · op… » : l'emplacement et le secteur sur leur propre
            // ligne, pleine largeur de la carte, en entier (retour à la ligne permis)
            // passe 11 (jury 10, n° 43) : carte plus compacte (la deuxième proposition n'est plus coupée sous le pli) : emplacement et
            // secteur sous le nom (une ligne de moins)
            var cat = T("p20.place." + o.Place) + " · " + T("coeur.p20.cat." + o.Cat);
            L(tx, cat, "tiny", "ec-com-cat");
            var k = El(l, "ligne", "lc-sp-l", "ec-com-det");
            L(k, T("u.mg.saisons", ("n", o.Duree)), "petit").style.marginRight = 12;
            if (o.Top4 > 0) L(k, T("u.com.top4", ("f", Carriere.Keur(o.Top4))), "petit").style.marginRight = 12;
            if (o.Titre > 0) L(k, T("u.com.titre.p", ("f", Carriere.Keur(o.Titre))), "petit").style.marginRight = 12;
            int reste = o.Expire - C.SemAbs;
            var pa = El(l, "ligne", "lc-sp-l", "ec-com-det");
            L(pa, T("u.com.patience"), "tiny").style.marginRight = 8; LotC.Jauge(pa, o.Patience, o.PatMax);
            Sp(pa);
            if (reste >= 0) L(pa, T("u.mg.expire", ("n", LotC.Semaines(Math.Max(1, reste)))), "tiny");
            var act = El(l, "ligne", "lc-actions");
            var id = o.Id;
            B(act, T("u.com.signer"), () => { var r = C.SignerSponsor(id); LotC.Res(r.Ok, r.Cle, r.Vals, apres); }, "go", "s").style.marginRight = 8;
            var bn = B(act, T("u.com.negocier"), () => CommercialUi.Negocier(id, apres), "btn", "s", "ec-com-det"); bn.style.marginRight = 8;
            B(act, T("u.com.refuser"), () => { C.RefuserSponsor(id); Jeu.I.Sauver(); apres?.Invoke(); }, "btn", "g", "s", "rouge", "ec-com-det");
            if (replie)
                B(act, T("u.ec.com.details") + "  ▾", () => l.RemoveFromClassList("ec-com-replie"), "btn", "g", "s", "ec-com-deplier");

        }

        /// <summary>
        /// Passe 18 (jury 17, n° 4) : une proposition dans l'onglet Sponsors, sans défilement interne. Dépliée : nom, secteur, durée et
        /// primes, patience, Signer / Négocier / Refuser. Repliée : une seule ligne (logo, nom, montant, Signer, ▾ pour les détails).
        /// </summary>
        static VisualElement OffreCompacte(VisualElement parent, Carriere C, ContratSponsor o, Action apres, bool replie)
        {
            var l = El(parent, "col", "lc-sponsor", "lc-offre-sp", "ec-com-of");
            if (replie) l.AddToClassList("ec-com-replie");
            // passe 25 (jury 24, n° 7 : carte Lyrion sous le fondu en 1280×720) : la proposition dépliée l'est seulement hors compact ;
            // en compact (classe posée après la construction : les deux formes existent, EcransC.uss choisit) elle se replie aussi
            else l.AddToClassList("ec-com-replie-c");
            string cat = T("p20.place." + o.Place) + " · " + T("coeur.p20.cat." + o.Cat);
            l.tooltip = cat + (o.Excl ? " · " + T("u.com.exclusif") : "");
            var id = o.Id;
            void Signer() { var r = C.SignerSponsor(id); LotC.Res(r.Ok, r.Cle, r.Vals, apres); }
            var h = El(l, "ligne", "ec-com-of-h");
            h.Add(new LogoMarque(o.Marque, o.Cat, 36));
            var tx = El(h, "col", "ec-com-of-tx");
            var nm = El(tx, "ligne", "ec-com-of-nl"); L(nm, o.Marque, "gras", "ec-com-of-n");
            // passe 23 : en 1280×720 le badge passe sous le nom (le nom garde toute la ligne) ; passe 25 : les deux places sont
            // construites (Composants.Compact peut être faux à la construction), EcransC.uss n'affiche que la bonne
            if (o.Excl) L(nm, T("u.com.exclusif"), "tag", "ec-com-of-ex", "ec-com-of-ex1");
            L(tx, cat, "tiny", "ec-com-cat");
            if (o.Excl) L(tx, T("u.com.exclusif"), "tag", "ec-com-of-ex", "ec-com-of-ex2");
            // passe 23 (jury 22, n° 5) : « Lyri / on » en 1280×720 : le nom ne se coupe jamais (une ligne, USS) ; repliée en compact, le
            // montant passe sous le nom (colonne de droite masquée) pour laisser au nom la place de « Signer » et « ▾ »
            L(tx, T("u.ec.com.of.sem", ("v", Carriere.Keur(o.Fixe))), "t-legende", "ec-com-of-m2");
            var dr = El(h, "col", "lc-sp-montant", "ec-com-of-m");
            L(dr, Carriere.Keur(o.Fixe), "chiffre"); L(dr, T("u.com.parsem"), "tiny", "ec-com-of-ps");
            {
                var hs = El(h, "ligne", "ec-com-of-hact");
                B(hs, T("u.com.signer"), Signer, "go", "s");
                var dp = B(hs, "▾", () => { l.RemoveFromClassList("ec-com-replie"); l.RemoveFromClassList("ec-com-replie-c"); }, "btn", "g", "s", "ec-com-of-dep");
                dp.tooltip = T("u.ec.com.details");
            }
            var k = El(l, "ligne", "lc-sp-l", "ec-com-det", "ec-com-of-k");
            var kt = T("u.mg.saisons", ("n", o.Duree));
            if (o.Top4 > 0) kt += " · " + T("u.com.top4", ("f", Carriere.Keur(o.Top4)));
            if (o.Titre > 0) kt += " · " + T("u.com.titre.p", ("f", Carriere.Keur(o.Titre)));
            L(k, kt, "petit", "lc-wrap", "ec-com-of-kt");
            int reste = o.Expire - C.SemAbs;
            var pa = El(l, "ligne", "lc-sp-l", "ec-com-det");
            L(pa, T("u.com.patience"), "tiny").style.marginRight = 8; LotC.Jauge(pa, o.Patience, o.PatMax, 90);
            Sp(pa);
            if (reste >= 0) L(pa, T("u.mg.expire", ("n", LotC.Semaines(Math.Max(1, reste)))), "tiny");
            var act = El(l, "ligne", "lc-actions", "ec-com-det");
            B(act, T("u.com.signer"), Signer, "go", "s").style.marginRight = 8;
            B(act, T("u.com.negocier"), () => CommercialUi.Negocier(id, apres), "btn", "s").style.marginRight = 8;
            B(act, T("u.com.refuser"), () => { C.RefuserSponsor(id); Jeu.I.Sauver(); apres?.Invoke(); }, "btn", "g", "s", "rouge");
            return l;
        }

        /* ---------- contenu ---------- */

        void Contenu(VisualElement ec, Carriere C, Equipe u)
        {
            var crea = C.Createurs();
            var kp = LotC.Kpis(ec);
            LotC.Kpi(kp, Carriere.Keur(crea.Sum(C.RevenuCreateur)), T("u.com.k.crea"));
            LotC.Kpi(kp, Carriere.Keur(C.StreamsParSemaine()), T("u.com.k.streams"));
            LotC.Kpi(kp, crea.Count + "/" + C.CreateursMax(), T("u.com.k.places"), T("u.com.k.places.d"));

            var rx = El(ec, "ligne-haut", "lc-duo");
            var g = LotC.Carte(rx, T("u.com.crea"), null, "lc-g");
            if (crea.Count == 0) LotC.Vide(g, "flux", T("u.com.crea.vide"), T("u.com.crea.vide.d"));
            foreach (var c in crea) Createur(g, C, c, true);
            var v = LotC.Carte(rx, T("u.com.vivier"), T("u.com.vivier.d"), "lc-d");
            var viv = C.VivierCreateurs();
            if (viv.Count == 0) LotC.Vide(v, "micro", T("u.com.vivier.vide"), null); // passe 21 : état vide illustré
            foreach (var c in viv) Createur(v, C, c, false);

            var st = LotC.Carte(ec, T("u.com.streams"), T("u.com.streams.d", ("f", LotC.Dec(Carriere.STREAM_FAT))));
            foreach (var p in u.Roster.Select(C.Pl).Where(p => p != null))
            {
                var pid = p.Id;
                var l = El(st, "ligne", "lc-row");
                l.Add(new Portrait(p.Nom, u.Col[0], u.Col[1], 32, p.Id));
                var tx = El(l, "col"); tx.style.marginLeft = 10; tx.style.flexGrow = 1; tx.style.flexShrink = 1;
                L(tx, p.Nom, "gras"); L(tx, T("u.com.pop", ("n", Math.Round(p.Pop))) + " · " + T("u.com.session", ("f", Carriere.Keur(C.RevenuSession(p)))) + " · " + T("u.com.fatigue", ("n", Math.Round(p.Fat))), "tiny");
                L(l, T("u.com.sessions"), "tiny").style.marginRight = 8;
                LotC.Seg(l, Enumerable.Range(0, Carriere.STREAMS_MAX + 1).Select(n => (n.ToString(), n.ToString())), C.StreamsDe(pid).ToString(), k => LotC.Res(C.ProgrammerStreams(pid, int.Parse(k)), Rafraichir), "lc-streams");
            }
        }

        void Createur(VisualElement g, Carriere C, Createur c, bool signe)
        {
            var l = El(g, "ligne", "lc-row", "lc-crea");
            var av = El(l, "lc-crea-av", "s-" + c.Style); L(av, c.Nom.Substring(0, 1).ToUpperInvariant(), "lc-crea-i");
            // textes à la ligne dans leur colonne, le bouton garde sa place à droite (les chiffres passaient dessous)
            var tx = El(l, "col"); tx.style.marginLeft = 10; tx.style.flexGrow = 1; tx.style.flexShrink = 1; tx.style.minWidth = 0; tx.style.marginRight = 10;
            var t1 = El(tx, "ligne"); L(t1, c.Nom, "gras"); L(t1, T("p20.style." + c.Style), "tag").style.marginLeft = 8;
            L(tx, T("u.com.abonnes", ("n", Carriere.Milliers((long)c.Audience))) + " · " + T("u.com.rev", ("f", Carriere.Keur(C.RevenuCreateur(c)))), "tiny", "lc-wrap");
            L(tx, T("u.com.fans.sem", ("n", Math.Round(C.FansCreateur(c)))) + " · " + T("u.com.sal", ("f", Carriere.Keur(c.Sal))), "tiny", "lc-wrap");
            L(tx, T("u.com.fiab", ("n", c.Fiab)), "tiny", "lc-wrap", c.Fiab < 55 ? "bad" : "mute");
            var id = c.Id;
            Button b;
            if (signe) b = LotC.Confirmer(l, T("u.com.separer", ("f", Carriere.Keur(c.Sal * 4))), () => LotC.Res(C.LibererCreateur(id), Rafraichir));
            else b = B(l, T("u.com.recruter", ("f", Carriere.Keur(c.Sal * 2))), () => LotC.Res(C.RecruterCreateur(id), Rafraichir), "btn", "s");
            b.style.flexShrink = 0;
        }

        /* ---------- fans ---------- */

        void Fans(VisualElement ec, Carriere C, Equipe u)
        {
            var kp = LotC.Kpis(ec);
            LotC.Kpi(kp, Carriere.Milliers((long)C.FansTaille()), T("u.com.k.fans"));
            double cr = C.FansCroissance();
            var kc = LotC.Kpi(kp, (cr >= 0 ? "+" : "−") + LotC.Dec(Math.Abs(cr)) + " %", T("u.com.k.croissance")); kc[0].AddToClassList(cr >= 0 ? "good" : "bad");
            LotC.Kpi(kp, Math.Round(C.HumeurFans()).ToString(), T("u.com.k.humeur"));
            LotC.Kpi(kp, Carriere.Milliers((long)Carriere.FansPlafond(u.Rep)), T("u.com.k.plafond"), T("u.com.k.plafond.d"));

            var rx = El(ec, "ligne-haut", "lc-duo");
            var g = LotC.Carte(rx, T("u.com.courbe"), null, "lc-g");
            var hist = C.FansHistorique();
            if (hist.Count == 0) LotC.Vide(g, "jaime", T("u.com.courbe.vide"), null); // passe 21 : état vide illustré
            else g.Add(new CourbeLotC(hist.ToList(), Dessin.Bleu, 0, 170, null, null, .2, x => Carriere.Milliers((long)Math.Round(x))));
            var rg = LotC.Carte(rx, T("u.com.regions"), null, "lc-d");
            var par = C.FansParRegion(); double tot = Math.Max(1, par.Sum(x => x.fans));
            foreach (var (reg, f) in par.Take(7))
            {
                var l = El(rg, "ligne", "lc-row");
                var lr = L(l, LotC.Region(reg), "petit"); lr.style.width = 180; lr.style.flexShrink = 0;
                var b = new Barre(f / tot * 100, reg == u.Region ? Dessin.Club : Dessin.Bleu); l.Add(b);
                var lp = L(l, Math.Round(f / tot * 100) + " %", "tiny"); lp.style.width = 58; lp.style.flexShrink = 0; l[2].style.marginLeft = 8;
            }

            var bas = El(ec, "ligne-haut", "lc-duo");
            var col = LotC.Carte(bas, T("u.com.collection"), null, "lc-g");
            L(col, T("u.com.collection.d"), "petit", "mute");
            var k2 = El(col, "kpis");
            LotC.Kpi(k2, Carriere.Keur(C.CollectionCout()), T("u.com.cout"));
            LotC.Kpi(k2, Carriere.Keur(C.CollectionVentes()), T("u.com.ventes"));
            int dc = C.CollectionDans();
            var bc = B(col, T("u.com.collection.b"), () => LotC.Res(C.LancerCollection(), Rafraichir), "btn", "s"); bc.style.alignSelf = Align.FlexStart;
            if (dc > 0) { bc.SetEnabled(false); L(col, T("p20.col.attente", ("n", dc)), "tiny").style.marginTop = 6; }
            if (C.Club().VenteRest > 0) L(col, T("u.com.collection.encours", ("n", C.Club().VenteRest), ("f", Carriere.Keur(C.Club().VenteSem))), "tiny", "good").style.marginTop = 6;

            var jf = LotC.Carte(bas, T("u.com.journee"), null, "lc-d");
            L(jf, T("u.com.journee.d"), "petit", "mute");
            var k3 = El(jf, "kpis");
            LotC.Kpi(k3, Carriere.Milliers((long)C.JourneeSpectateurs()), T("u.com.spect"));
            LotC.Kpi(k3, Carriere.Keur(C.JourneeRecette() - C.JourneeCout()), T("u.com.bilan"));
            int dj = C.JourneeDans();
            var bj = B(jf, T("u.com.journee.b"), () => LotC.Res(C.OrganiserJourneeFans(), Rafraichir), "btn", "s"); bj.style.alignSelf = Align.FlexStart;
            if (dj > 0) { bj.SetEnabled(false); L(jf, T("p20.jf.attente", ("n", dj)), "tiny").style.marginTop = 6; }
            else if (C.S.Event != null) { bj.SetEnabled(false); L(jf, T("p20.jf.tournoi"), "tiny").style.marginTop = 6; }
        }

        /* ---------- maison d'équipe ---------- */

        void Maison(VisualElement ec, Carriere C)
        {
            int plafond = C.MaisonPlafond();
            var kp = LotC.Kpis(ec);
            LotC.Kpi(kp, Carriere.MAISON.Sum(x => C.MaisonNiv(x.k)) + "/" + Carriere.MAISON.Length * Carriere.MAISON_MAX, T("u.com.k.niveaux"));
            LotC.Kpi(kp, Carriere.Keur(C.MaisonEntretien()), T("u.com.k.entretien"));
            LotC.Kpi(kp, plafond.ToString(), T("u.com.k.plafondmaison"), T("u.com.k.plafondmaison.d"));
            var g = El(ec, "ligne-haut", "lc-pieces");
            foreach (var (k, _) in Carriere.MAISON)
            {
                int n = C.MaisonNiv(k); var kk = k;
                var c = El(g, "carte", "lc-piece");
                L(c, T("p20.piece." + k), "titre-2");
                LotC.Pips(c, n, Carriere.MAISON_MAX);
                L(c, T("u.com.niveau", ("n", n), ("m", Carriere.MAISON_MAX)), "tiny").style.marginTop = 4;
                L(c, T("u.com.piece." + k), "petit", "mute", "lc-piece-d");
                Sp(c);
                if (n >= Carriere.MAISON_MAX) L(c, T("p20.maison.max"), "tiny", "good");
                else
                {
                    var b = B(c, T("u.com.ameliorer", ("f", Carriere.Keur(Carriere.MaisonCout(k, n)))), () => LotC.Res(C.AmeliorerMaison(kk), Rafraichir), "btn", "s");
                    if (n >= plafond) { b.SetEnabled(false); L(c, T("p20.maison.plafond", ("n", plafond)), "tiny").style.marginTop = 6; }
                }
            }
            B(ec, T("u.com.lieux") + "  →", () => { Installations.Vue = "lieux"; Regie.Ouvrir("inst"); }, "btn", "g", "s").style.alignSelf = Align.FlexStart;
        }
    }

    /// <summary>Fenêtre de négociation d'un sponsor (P20) : fixe, durée, primes, exclusivité ; la marque signe, contre-propose ou se retire.</summary>
    public static class CommercialUi
    {
        static string offre; static double fixe, top4, titre; static int duree; static bool excl; static string dernier;

        public static void Negocier(string id, Action apres)
        {
            var C = Jeu.I.C; var o = C.SponsorParId(id);
            if (o == null || o.Etat != "offre") { Fenetre.Fermer(); apres?.Invoke(); return; }
            if (offre != id) { offre = id; fixe = o.Fixe; top4 = o.Top4; titre = o.Titre; duree = o.Duree; excl = o.Excl; dernier = null; }
            var box = Fenetre.Ouvrir(() => Negocier(id, apres), "lc-fen", "lc-fen-nego");
            Fenetre.Tete(box, T("u.com.nego.t", ("m", o.Marque)));
            var h = El(box, "ligne", "lc-rap-h");
            h.Add(new LogoMarque(o.Marque, o.Cat, 48));
            var tx = El(h, "col"); tx.style.marginLeft = 12; tx.style.flexGrow = 1;
            L(tx, T("p20.place." + o.Place) + " · " + T("coeur.p20.cat." + o.Cat), "gras");
            L(tx, T("u.com.nego.actuelle", ("f", Carriere.Keur(o.Fixe)), ("d", o.Duree)), "petit", "mute");
            var pa = El(h, "col"); pa.style.alignItems = Align.FlexEnd;
            L(pa, T("u.com.patience"), "tiny"); LotC.Pips(pa, o.Patience, o.PatMax, Regie.Moyen);
            if (dernier != null) L(box, dernier, "lc-nego-rep");

            Pas(box, T("u.com.nego.fixe"), Carriere.Keur(fixe) + " " + T("u.com.parsem"), () => fixe = Math.Max(0, fixe - 250), () => fixe += 250);
            var dl = El(box, "ligne", "lc-nego-l"); L(dl, T("u.mg.duree"), "petit").style.width = 180;
            LotC.Seg(dl, new[] { 1, 2, 3 }.Select(n => (n.ToString(), T("u.mg.saisons", ("n", n)))), duree.ToString(), k => { duree = int.Parse(k); Fenetre.Refaire(); });
            Pas(box, T("u.com.nego.top4"), Carriere.Keur(top4), () => top4 = Math.Max(0, top4 - 500), () => top4 += 500);
            Pas(box, T("u.com.nego.titre"), Carriere.Keur(titre), () => titre = Math.Max(0, titre - 500), () => titre += 500);
            var el = El(box, "ligne", "lc-nego-l"); L(el, T("u.com.exclusif"), "petit").style.width = 180;
            LotC.Seg(el, new[] { ("non", T("u.com.non")), ("oui", T("u.com.oui")) }, excl ? "oui" : "non", k => { excl = k == "oui"; Fenetre.Refaire(); });
            L(box, T("u.com.nego.d"), "tiny", "mute").style.marginTop = 8;

            var act = El(box, "ligne", "lc-actions");
            var go = B(act, T("u.com.nego.proposer"), () =>
            {
                var r = C.ProposerSponsor(id, fixe, duree, top4, titre, excl);
                Jeu.I.Sauver();
                if (r.Issue == "signe" || r.Issue == "rompu") { offre = null; Jeu.I.Toast(T(r.Cle, r.Vals)); Fenetre.Fermer(); apres?.Invoke(); return; }
                dernier = T(r.Cle, r.Vals);
                if (r.Issue == "contre" && r.Offre != null) { fixe = r.Offre.Fixe; top4 = r.Offre.Top4; titre = r.Offre.Titre; duree = r.Offre.Duree; excl = r.Offre.Excl; }
                Fenetre.Refaire();
            }, "go", "s");
            go.style.marginRight = 8;
            B(act, T("u.com.nego.accepter"), () => { var r = C.SignerSponsor(id); offre = null; Fenetre.Fermer(); LotC.Res(r.Ok, r.Cle, r.Vals, apres); }, "btn", "s");
            LotC.FocusMemo(box, "nego-" + id, go);
        }

        static void Pas(VisualElement box, string nom, string val, Action moins, Action plus)
        {
            var l = El(box, "ligne", "lc-nego-l");
            L(l, nom, "petit").style.width = 180;
            B(l, "−", () => { moins(); Fenetre.Refaire(); }, "btn", "g", "s", "lc-pas");
            L(l, val, "gras", "lc-nego-v");
            B(l, "+", () => { plus(); Fenetre.Refaire(); }, "btn", "g", "s", "lc-pas");
        }
    }
}
