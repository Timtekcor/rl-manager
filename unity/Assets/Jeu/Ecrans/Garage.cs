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
    /// Le Garage (js/ecrans/equipe.js, vSquad) : l'effectif façon Carrière. Liste à gauche, joueur en grand au centre,
    /// détail en onglets à droite (attributs, saison, contrat), synergie du trio et staff en dessous.
    /// Flèches haut et bas pour passer d'un joueur à l'autre.
    /// </summary>
    public sealed class Garage : Ecran
    {
        /// <summary>Joueur affiché (UI.gSel) et onglet du détail (UI.gTab), gardés d'une visite à l'autre.</summary>
        public static string Sel;
        public static string Onglet = "attr";
        /// <summary>Vue du Garage (UI.sqv) : cartes (par défaut) ou liste.</summary>
        public static string Vue = "cards";
        /// <summary>Glisser-déposer d'un remplaçant sur un titulaire (DRAG du navigateur) : joueur tenu, fantôme et ligne survolée.</summary>
        static string drag; static Label fantome; static VisualElement survol; static Vector2 depart; static bool glisse;
        string liberationArmee;

        /// <summary>Noms des attributs (ATTR), traduits (u.attr.*).</summary>
        static string[] NOMS_ATTR => Attr.Cles.Select(k => T("u.attr." + k)).ToArray();

        public override VisualElement Construire()
        {
            var j = Jeu.I; var C = j.C; var S = C.S; var u = C.U();
            var racine = El("col", "bureau", "eb-gar");
            racine.focusable = true;
            // jury 10 : à 1280×720 la moitié du contenu passait sous le pli : mise en page compacte mesurée sur la hauteur réelle
            // jury 12 : le radar n'a plus de taille fixe par mode : il prend la place qui reste dans la carte (AjusterPli)
            Eb.Compact(racine, c => { if (portrait != null) { portrait.style.width = c ? PORTRAIT_C : PORTRAIT; portrait.style.height = c ? PORTRAIT_C : PORTRAIT; } });
            Regie.Entete(racine, C, u, "squad");
            Eb.AccorderVisages(C); // jury 11 : portraits du staff accordés au prénom dès le premier écran d'équipe
            Eb.Noter(C); // passe 6 : relevé de la semaine (tendances de forme, de moral et de valeur)
            var ec = new ScrollView { verticalScrollerVisibility = ScrollerVisibility.Hidden, horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            ec.AddToClassList("ecran"); ec.AddToClassList("eb-defile"); racine.Add(ec);

            // jury 10 : un seul ordre sur tous les écrans d'équipe (titulaires, puis note dans le rôle joué)
            var ps = Eb.Ordre(C, u).Select(C.Pl).ToList();
            var st = ps.Where(p => u.Starters.Contains(p.Id)).ToList();
            var banc = ps.Where(p => !u.Starters.Contains(p.Id)).ToList();
            if (!ps.Any(p => p.Id == Sel)) Sel = (st.FirstOrDefault() ?? ps.FirstOrDefault())?.Id;
            var sel = Sel != null ? C.Pl(Sel) : null;

            // passe 21 (jury 20) : héros en tête : note de l'équipe (moyenne des titulaires), son rang dans la région, la forme du
            // club (qui quitte le bas de la liste : une seule place) et la bascule Cartes / Liste
            double note = Eb.NoteEquipe(C, u);
            var hr = Eb.Heros(ec, u, T("gar.titre"), Vue == "list" ? T("gar.liste.d", ("n", ps.Count)) : T("gar.joueurs", ("n", ps.Count)) + " · " + T("u.eb.gar.fleches"),
                "gar-note", note, null, null, T("u.eb.h.gar"));
            if (note > 0) Eb.Contexte(hr, Eb.RangRegion(C, u, t => Eb.NoteEquipe(C, t)));
            L(hr.Visuel, T("u.eb.forme.c").ToUpperInvariant(), "t-surtitre", "eb-heros-l");
            if (S.Form == null || S.Form.Count == 0) L(hr.Visuel, T("u.eb.forme.aucun"), "t-legende", "eb-heros-cx");
            else Eb.FormeEquipe(hr.Visuel, C);
            var sw = El(hr.Actions, "seg", "gx-vue");
            foreach (var (k, n) in new[] { ("cards", T("gar.cartes")), ("list", T("gar.liste")) })
            {
                var v = k; var b = B(sw, n, () => { Vue = v; j.Afficher(new Garage(), false); }, "seg-b");
                if (Vue == k) b.AddToClassList("on");
            }
            hr.Fin();
            // promesse de temps de jeu à un joueur qui n'est pas titulaire cette semaine (P11)
            foreach (var (pp, pr) in VestiaireUi.PromessesEnDanger(C, u))
            {
                var al = El(ec, "ligne", "vs-alerte");
                L(al, "!", "vs-alerte-i");
                L(al, T("u.p11.alerte", ("j", pp.Nom), ("p", VestiaireUi.PromTexte(pr)), ("s", VestiaireUi.PromSuivi(pr))), "petit", "vs-txt").style.flexGrow = 1;
            }
            if (Vue == "list")
            {
                Liste(ec, C, u, ps);
                // sans souris : on commence sur le sous-onglet actif (Liste), les lignes du tableau sont en dessous (#385)
                racine.schedule.Execute(() => NavManette.SousOngletActif(racine)?.Focus()).StartingIn(50);
                Regie.Cascade(racine); Eb.EtatFinal(racine); return racine;
            }

            var gx = El(ec, "gx");
            // liste
            var lcarte = El(gx, "carte", "gx-liste");
            // jury 12 : les trois cartes tiennent dans la hauteur visible ; ce qui dépasse défile dans sa carte, avec le fondu
            var liste = Defile(lcarte, "gx-liste");
            Composants.Section(liste, T("gar.titulaires") + " · " + st.Count + "/3");
            foreach (var p in st) Ligne(liste, C, u, p);
            var bt = Composants.Section(liste, T("tac.banc") + " · " + banc.Count); bt.style.marginTop = 16;
            if (banc.Count == 0)
            {
                Composants.EtatVide(liste, "squad", T("gar.aucunremp"), T("u.eb.gar.recruter"), () => Regie.Ouvrir("rec")).AddToClassList("eb-vide-c");
                // jury 13 : à 720p le bouton « Recruter un remplaçant » passait sous le fondu : en compact, une ligne (phrase courte + bouton)
                var vl = El(liste, "ligne", "eb-vide-l");
                var vt = L(vl, T("u.eb.gar.vide.c"), "t-legende"); vt.style.whiteSpace = WhiteSpace.Normal; vt.style.flexShrink = 1;
                Eb.Fixe(B(vl, T("u.eb.gar.recruter.c"), () => Regie.Ouvrir("rec"), "btn", "s")).style.marginLeft = 8;
            }
            foreach (var p in banc) Ligne(liste, C, u, p);
            // passe 21 : la forme du club est montée dans le héros (plus de bloc sous l'effectif)

            // centre
            if (sel == null) L(El(gx, "carte", "gx-c"), T("gar.aucunjoueur"), "mute");
            else Centre(gx, C, u, sel, st);

            // détail
            var det = El(gx, "carte", "gx-d");
            var onglets = new[] { "attr", "saison", "contrat" };
            Composants.Onglets(det, "gar.detail", new[] { T("gar.attributs"), T("sai.saisoncol"), T("msg.cat.contrat") }, Math.Max(0, Array.IndexOf(onglets, Onglet)),
                i => { Onglet = onglets[i]; j.Afficher(this, false); });
            if (sel != null)
            {
                var corps = El(Defile(det), "gx-db");
                if (Onglet == "saison") Saison(corps, sel);
                else if (Onglet == "contrat") Contrat(corps, C, u, sel);
                else { Attributs(corps, u, sel); TenirAttributs(corps); FinirSurLigne(corps); }
            }

            AjusterPli(ec, gx);

            // synergie et staff
            var bas = El(ec, "ligne-haut"); bas.style.marginTop = 16;
            Synergie(El(bas, "carte", "gx-syn"), C, u, st);
            Staff(El(bas, "carte", "gx-staff"), C);

            // haut/bas (flèches ou croix) quand la page a le focus : joueur précédent/suivant ; gauche/droite : vers les boutons (#385)
            NavManette.Liste(racine, d =>
            {
                var l = st.Concat(banc).Select(p => p.Id).ToList(); int i = l.IndexOf(Sel);
                var n = l[Math.Max(0, Math.Min(l.Count - 1, (i < 0 ? 0 : i) + d))];
                if (n == Sel) return false;
                Sel = n; j.Afficher(new Garage(), false); return true;
            });
            racine.schedule.Execute(() => racine.Focus()).StartingIn(30);
            Regie.Cascade(racine); Eb.EtatFinal(racine);
            return racine;
        }

        static void Ligne(VisualElement liste, Carriere C, Equipe u, Joueur p)
        {
            var r = u.RoleDe(p.Id) ?? p.Role;
            var b = B(liste, "", () => { if (glisse) return; Sel = p.Id; Jeu.I.Afficher(new Garage(), false); }, "gx-l", "eb-gl");
            if (p.Id == Sel) b.AddToClassList("on");
            b.userData = p.Id;
            if (u.Starters.Contains(p.Id)) { b.AddToClassList("gx-drop"); L(b, "", "gx-dd").pickingMode = PickingMode.Ignore; }
            else { b.AddToClassList("gx-drag"); Glisser(b, C, u, p); }
            // jury 5 (D10) : le même visage partout (photo de la liste = photo du centre et de la fiche)
            var po = new Portrait(p.Nom, u.Col[0], u.Col[1], Medaillon.M, p.Id); po.style.flexShrink = 0; b.Add(po);
            var n = El(b, "col", "eb-gl-id");
            var nl = El(n, "ligne");
            var nm = Composants.Ellipse(L(nl, p.Nom, "gras", "eb-gl-nom")); nm.tooltip = p.Nom + " · " + T("gar.ans", ("n", p.Age));
            // jury 27 : à 1600×900 l'âge à côté du nom rognait encore le nom (« Lum… ») : la ligne du nom ne porte plus que le nom et le
            // visage d'humeur, à toutes les tailles ; l'âge reste dans l'infobulle du nom, dans le héros du centre et dans la fiche.
            // Leçon 26 : le nom peut rétrécir en dernier recours (styles directs), jamais le visage (flex-shrink 0)
            nm.style.flexShrink = 1; nm.style.minWidth = 0;
            // jury 6 : le badge de rôle était réduit à « … » : l'humeur passe à côté du nom pour lui laisser la place
            var hu = new Humeur(p.Mor, 16); hu.style.marginLeft = 6; hu.style.marginRight = 4; hu.style.flexShrink = 0; nl.Add(hu);
            // jury 5 : « Playmaker · 22 / ans » passait à la ligne : le rôle en badge, l'âge à part, sur une seule ligne
            var ml = El(n, "ligne", "eb-gl-meta");
            Eb.PastilleRole(ml, r, "eb-gl-role"); // jury 24 (n° 1) : une ligne, sigle « AN » si la place manque
            // jury 15 (n° 7) : « Lumux 20 a… » : l'étiquette de promesse poussait l'âge en ellipse ; elle passe à côté du badge de rôle
            // (et à la ligne s'il n'y a pas la place), l'âge garde sa largeur entière
            if (C.PromesseDe(p.Id) != null) L(ml, T("u.p11.promis"), "tag", "vs-prom-p", "eb-gl-prom");
            // forme : tendance de la note sur les dernières semaines relevées (rien tant qu'il n'y a qu'un relevé : le tiret prenait la place du rôle)
            var so = Eb.Serie(C, p.Id, "o");
            if (so.Count >= 2) { var tz = El(b, "eb-gl-tend"); Eb.Tendance(tz, so); }
            var m = El(b, "gx-m");
            m.Add(new Barre(p.Mor, Dessin.Bleu)); m.Add(new Barre(100 - p.Fat, Regie.Bon));
            m.tooltip = T("u.eb.gar.jauges", ("m", Math.Round(p.Mor)), ("f", Math.Round(100 - p.Fat)));
            b.tooltip = m.tooltip; // en compact les jauges s'effacent (le badge de rôle garde sa place) : moral et fraîcheur au survol de la ligne
            Composants.PastilleNote(b, MoteurMatch.Ovr(p, u.RoleDe(p.Id)));
        }

        void Centre(VisualElement gx, Carriere C, Equipe u, Joueur sel, List<Joueur> st)
        {
            var j = Jeu.I; var S = C.S;
            var r = u.RoleDe(sel.Id) ?? sel.Role; bool tit = u.Starters.Contains(sel.Id);
            var (c0, c1, _) = Medaillon.Couleurs(u.Id);
            int ovr = MoteurMatch.Ovr(sel, u.RoleDe(sel.Id));
            var c = El(gx, "carte", "gx-c", "eb-gc");
            // héros : portrait (la photo, comme dans la liste et la fiche ; plus de buste dessiné « KE »), identité, note
            var heros = El(c, "ligne", "eb-gc-heros");
            heros.Add(new FondBandeau(c0, c1, .62f));
            var cadre = El(heros, "eb-gc-portrait");
            cadre.style.borderBottomColor = Composants.CouleurClub(u.Id);
            bool cp = Eb.EstCompact;
            portrait = new Portrait(sel.Nom, c0, c1, cp ? PORTRAIT_C : PORTRAIT, sel.Id, true); cadre.Add(portrait);
            var id = El(heros, "col", "eb-gc-id");
            L(id, ((tit ? T("tac.titulaire") : T("gar.remplacant")) + " · " + u.Name).ToUpperInvariant(), "t-surtitre", "eb-gc-sur");
            Composants.Ellipse(L(id, sel.Nom, "t-ecran", "eb-gc-nom"));
            var ri = El(id, "ligne", "eb-gc-ri");
            L(ri, Regie.Role(r), "tag", "r-" + r);
            var na = L(ri, T("gar.ans", ("n", sel.Age)) + " · " + LotC.Pays(sel.Nat), "t-legende"); na.style.marginLeft = 10; na.tooltip = sel.Nat; // jury 12 : pays en toutes lettres
            // portrait court (P11) : caractère, humeur et relation en mots
            var ca = El(id, "ligne", "vs-court", "eb-gc-car");
            VestiaireUi.Archetype(ca, Personnalites.De(sel));
            // jury 7 : humeur et relation forment un seul bloc insécable : à 720p il passe entier à la ligne (plus de « · Neutre » seul)
            var hr = El(ca, "ligne", "eb-gc-hum");
            // passe 27 (leçon 26) : seul sur sa ligne dans une colonne étroite, le bloc rétrécit par son texte, jamais par le visage
            hr.style.flexShrink = 1; hr.style.minWidth = 0;
            var hv = new Humeur(sel.Mor, 20); hv.style.flexShrink = 0; hr.Add(hv);
            // jury 10 : « Correct  · Neutre » (deux marges + une espace) : un seul libellé, un seul séparateur
            var hl = L(hr, T(Personnalites.HumeurCle(sel.Mor)) + " · " + T(Personnalites.RelationCle(C.Rel(sel.Id).Conf)), "t-legende");
            hl.style.marginLeft = 6; hl.style.flexShrink = 1; hl.style.minWidth = 0; hl.style.whiteSpace = WhiteSpace.Normal; // deux lignes plutôt qu'une coupe
            hr.tooltip = T("p11.humeur") + " · " + T("p11.relation");
            VestiaireUi.Badges(id, C, sel).style.marginTop = 4;
            var nz = El(heros, "col", "eb-gc-note");
            var pn = Composants.PastilleNote(nz, ovr, true); pn.tooltip = T("u.eb.note.d", ("r", Regie.Role(r)));
            L(nz, T("gar.niveau"), "t-legende").style.marginTop = 4;
            var so = Eb.Serie(C, sel.Id, "o");
            if (Eb.Depuis(so) is double dso) Composants.Delta(nz, dso, (dso > 0 ? "+" : dso < 0 ? "−" : "") + Math.Abs(dso), true).tooltip = T("u.eb.depuis", ("n", so.Count));

            // KPI : chacun avec son contexte (tendance, rang, phrase)
            var kp = El(c, "ligne", "eb-kpis");
            var ro = u.Roster.Select(C.Pl).Where(x => x != null).ToList();
            var etoiles = StarsEst(C, sel);
            Composants.Kpi(kp, etoiles != null ? etoiles.Value.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',') : "—", T("gar.potentiel"), unite: etoiles != null ? "/5" : null, note: etoiles != null ? Etoiles(etoiles) : T("u.eb.rec.pot.inc")).AddToClassList("eb-kpi-pot");
            var sm = Eb.Serie(C, sel.Id, "m");
            Composants.Kpi(kp, Math.Round(sel.Mor).ToString(), T("bur.moral"), unite: "/100", delta: Eb.Ecart(sm), deltaTexte: Eb.Ecart(sm) is double dm ? Ecrit(dm) : null, serie: sm.Count >= 2 ? sm : null,
                note: sm.Count < 2 ? T(Personnalites.HumeurCle(sel.Mor)) : null);
            var sf = Eb.Serie(C, sel.Id, "f");
            Composants.Kpi(kp, Math.Round(100 - sel.Fat).ToString(), T("bur.fraicheur"), unite: "%", delta: Eb.Ecart(sf), deltaTexte: Eb.Ecart(sf) is double df ? Ecrit(df) : null,
                note: ro.Count > 1 ? FicheJoueur.RangEff(ro.Select(x => 100 - x.Fat), 100 - sel.Fat) : null);
            // jury 8 : pas de rang (« 1er/3 ») tant qu'aucune manche n'est jouée ; le rang dit « de l'effectif »
            bool joue = ro.Any(x => x.Ss.Gp > 0);
            Composants.Kpi(kp, sel.Ss.G.ToString(), T("gar.buts"), rang: joue && ro.Count > 1 ? FicheJoueur.RangEff(ro.Select(x => (double)x.Ss.G), sel.Ss.G) : null,
                note: T("u.eb.gar.saison2", ("p", sel.Ss.As), ("m", sel.Ss.Gp))); // jury 7 : deux lignes propres, sans point médian pendant

            // actions : la fiche, la convocation, le palier d'amélioration (progression et prix)
            var am = El(c, "ligne", "eb-gc-act");
            B(am, T("gar.fiche"), () => FicheJoueur.Ouvrir(sel.Id), "btn", "s", "gx-fiche").style.marginRight = 8;
            B(am, T("p11.convoquer"), () => VestiaireUi.Convoquer(sel.Id), "btn", "g", "s", "vs-convoquer").style.marginRight = 12;
            Sp(am);
            int nu = sel.Upg ?? 0;
            Eb.Progression(am, nu, Carriere.UPG_COST.Length, T("trn.palier", ("n", nu), ("m", Carriere.UPG_COST.Length))).style.width = 120;
            double cout = C.UpgCost(sel);
            var bu = B(am, cout == 0 ? T("u.gar.upg.max") : T("u.gar.upg", ("c", Carriere.Keur(cout))), () => Ameliorer(C, u, sel), "btn", "s");
            bu.style.marginLeft = 12;
            if (cout == 0) Eb.Off(bu, T("trn.max"));
            else if (C.UpgAttente(sel)) Eb.Off(bu, T("u.gar.upg.attente", ("s", S.Season + 1)));
            else if ((S.Budget ?? 0) < cout) Eb.Off(bu, T("u.eb.manque", ("c", Carriere.Keur(cout - (S.Budget ?? 0)))));
            foreach (var x in am.Children()) if (x is Button) Eb.Fixe(x); // jury 6 : aucun bouton de la barre d'actions ne passe à la ligne à 720p
            // jury 11 : la barre d'actions passait sous le pli (sous le radar) : elle suit les KPI, le radar ferme la carte


            // profil : radar plus compact, libellés dans la carte (jury 5 : « Rotation », « Dribble » coupés en bas)
            var pr = El(c, "gx-profil", "eb-gc-radar"); zoneRadar = pr;
            var A = sel.A;
            // jury 7 : radar dans un carré de 260 px, libellés à 12 px du cercle et alignés vers l'extérieur (plus de chevauchement)
            // jury 10 : « Défense » passait sous le pli à 900 px : radar de 220 px (168 en compact), toujours entier
            radar = new RadarEb(new[] { A[Attr.Tir], A[Attr.Aer], A[Attr.Dri], A[Attr.Def], A[Attr.Rot], A[Attr.Lec] }, new[] { NOMS_ATTR[Attr.Tir], NOMS_ATTR[Attr.Aer], NOMS_ATTR[Attr.Dri], NOMS_ATTR[Attr.Def], NOMS_ATTR[Attr.Rot], NOMS_ATTR[Attr.Lec] }, Composants.CouleurClub(u.Id), cp ? RADAR_C : RADAR, cp ? RADAR_MC : RADAR_M);
            pr.Add(radar);
            // jury 13 : à 720p le radar n'était plus qu'une vignette illisible : sous RADAR_LISIBLE px de place, les six mêmes axes
            // passent en barres sur deux colonnes (mêmes valeurs, même échelle sur 20), lisibles dans 80 px
            var ax = new[] { Attr.Tir, Attr.Aer, Attr.Dri, Attr.Def, Attr.Rot, Attr.Lec };
            barresRadar = El(pr, "ligne", "eb-gc-barres");
            for (int col = 0; col < 2; col++)
            {
                var cz = El(barresRadar, "col", "eb-gc-bcol");
                for (int i = col * 3; i < col * 3 + 3; i++)
                {
                    var bl = El(cz, "ligne", "eb-gc-bl");
                    L(bl, NOMS_ATTR[ax[i]], "t-legende", "eb-gc-bn"); // jury 19 (n° 1) : plus d'ellipse (overflow: hidden rognait les jambages), nom entier
                    var bb = new Barre(A[ax[i]] * 5, Composants.CouleurClub(u.Id)); bb.AddToClassList("eb-gc-bb"); bl.Add(bb);
                    var bv = L(bl, Composants.Tab(Math.Round(A[ax[i]]).ToString()), "t-num", "eb-gc-bv"); bv.style.color = Vc(A[ax[i]]);
                }
            }
            barresRadar.style.display = DisplayStyle.None;
            pr.tooltip = T("u.eb.radar.echelle"); // jury 6 : la légende sous le radar chevauchait « Défense » et sortait de la carte

            if (!tit && st.Count > 0)
            {
                var sw = El(c, "gx-swap");
                L(sw, T("gar.entrer"), "t-legende");
                var bs = El(sw, "ligne"); bs.style.justifyContent = Justify.Center; bs.style.marginTop = 6;
                foreach (var q in st)
                {
                    int d = DeltaSyn(C, u, sel.Id, q.Id);
                    // le nom dans un Label : un bouton qui a un enfant ne se mesure plus sur son propre texte (il se cassait)
                    var b = B(bs, "", () => SwapIn(C, u, sel.Id, q.Id), "btn", "g", "s"); b.style.flexDirection = FlexDirection.Row; b.style.alignItems = Align.Center;
                    L(b, q.Nom, "eb-b-t");
                    L(b, (d > 0 ? "▲ +" : d < 0 ? "▼ −" : "= ") + Math.Abs(d), "gx-delta", d >= 0 ? "good" : "bad");
                    b.style.marginRight = 8; Eb.Fixe(b);
                }
            }
        }

        /// <summary>Radar et portrait du centre, redimensionnés en mise en page compacte (Eb.Compact).</summary>
        RadarEb radar; Portrait portrait; VisualElement zoneRadar, barresRadar;

        /// <summary>Zone défilante qui remplit sa carte (le fondu commun signale la suite) ; rend le conteneur du contenu.</summary>
        static VisualElement Defile(VisualElement carte, string densite = null)
        {
            var sv = new ScrollView(ScrollViewMode.Vertical) { verticalScrollerVisibility = ScrollerVisibility.Hidden, horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            sv.AddToClassList("eb-gx-sv"); carte.Add(sv);
            FonduDefilement.Sur(sv);
            if (densite != null) Densite.Sur(sv, "eb-" + densite); // pli propre dans la colonne : un bloc « ds-pli » coupé passe dessous
            return sv.contentContainer;
        }

        /// <summary>
        /// Jury 12 : à 1600×900 la dernière ligne des attributs et le bas du radar passaient sous le pli, à 720p le radar était coupé
        /// à mi-hauteur. La rangée des trois cartes prend exactement la hauteur visible sous le titre ; le radar prend la place qui
        /// reste dans la carte du centre (entre 110 et 220 px) ; synergie et staff suivent, sous le pli.
        /// </summary>
        void AjusterPli(ScrollView ec, VisualElement gx)
        {
            Eb.TenirAuPli(ec, gx, GX_BAS, GX_MIN);
            if (zoneRadar == null) return;
            zoneRadar.style.flexGrow = 1; zoneRadar.style.flexShrink = 1; zoneRadar.style.flexBasis = 0; zoneRadar.style.minHeight = 0; zoneRadar.style.overflow = Overflow.Hidden;
            var z = zoneRadar;
            z.RegisterCallback<GeometryChangedEvent>(_ =>
            {
                if (radar == null) return;
                float dispo = z.contentRect.height; if (float.IsNaN(dispo) || dispo <= 0) return;
                // jury 16 (n° 6) : « Frappe » (libellé du haut, posé au bord du carré) rogné par le bord de la zone : 8 px d'air au-dessus
                float t = Mathf.Clamp(Mathf.Floor(dispo) - 8, RADAR_LISIBLE, RADAR);
                radar.style.marginTop = 6;
                if (Mathf.Abs(radar.resolvedStyle.height - t) > 2) radar.Taille(t, Mathf.Max(RADAR_MC, t * RADAR_M / RADAR));
                bool lisible = dispo >= RADAR_LISIBLE + 8;
                radar.style.display = lisible ? DisplayStyle.Flex : DisplayStyle.None;
                // jury 19 (n° 1) : trois rangées de 26 px (texte 17 + 9) + 4 px de marge haute : les barres n'apparaissent qu'entières
                if (barresRadar != null) barresRadar.style.display = !lisible && dispo >= BARRES_H ? DisplayStyle.Flex : DisplayStyle.None;
            });
        }
        /// <summary>Hauteur minimale de la rangée des cartes, et marge laissée au-dessus du bord bas (bande pleine du fondu).</summary>
        const float GX_MIN = 470, GX_BAS = 44, BARRES_H = 3 * 26 + 6;
        const float RADAR_LISIBLE = 170, RADAR = 220, RADAR_M = 120, RADAR_C = 168, RADAR_MC = 112, PORTRAIT = 140, PORTRAIT_C = 100;

        static string Ecrit(double d) => (d > 0 ? "+" : d < 0 ? "−" : "") + Math.Abs(Math.Round(d)) + " " + T("u.eb.sem");

        /* ---------- glisser-déposer : un remplaçant tenu à la souris, lâché sur un titulaire, prend sa place (swapIn) ---------- */
        static void Glisser(Button b, Carriere C, Equipe u, Joueur p)
        {
            b.RegisterCallback<PointerDownEvent>(e => { if (e.button != 0) return; drag = p.Id; glisse = false; depart = e.position; }, TrickleDown.TrickleDown);
            b.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (drag != p.Id) return;
                if (!glisse && Vector2.Distance(depart, e.position) < 8) return;
                var racine = b.panel?.visualTree; if (racine == null) return;
                if (!glisse)
                {
                    glisse = true; b.AddToClassList("drag");
                    fantome = new Label(p.Nom); fantome.AddToClassList("gx-fantome"); fantome.pickingMode = PickingMode.Ignore; racine.Add(fantome);
                }
                fantome.style.left = e.position.x + 12; fantome.style.top = e.position.y + 8;
                var cible = Cible(b.panel, e.position);
                if (cible == survol) return;
                survol?.RemoveFromClassList("over"); survol = cible;
                if (cible == null) return;
                cible.AddToClassList("over");
                int d = DeltaSyn(C, u, p.Id, (string)cible.userData);
                var dd = cible.Q<Label>(className: "gx-dd");
                if (dd != null) { dd.text = T("bur.k.synergie") + " " + (d >= 0 ? "+" : "") + d; dd.style.color = d >= 0 ? Regie.Bon : Regie.Mauvais; }
            }, TrickleDown.TrickleDown);
            b.RegisterCallback<PointerUpEvent>(e =>
            {
                if (drag != p.Id) return;
                bool g = glisse; var cible = g ? Cible(b.panel, e.position) : null;
                Lacher(b);
                if (!g) return;
                e.StopImmediatePropagation();
                b.schedule.Execute(() => glisse = false);
                glisse = true;
                if (cible != null) SwapIn(C, u, p.Id, (string)cible.userData);
            }, TrickleDown.TrickleDown);
            b.RegisterCallback<PointerCaptureOutEvent>(_ => { if (drag == p.Id && !glisse) drag = null; });
        }

        static VisualElement Cible(IPanel panel, Vector2 pos)
        {
            for (var x = panel?.Pick(pos); x != null; x = x.parent) if (x.ClassListContains("gx-drop")) return x;
            return null;
        }

        static void Lacher(VisualElement b)
        {
            drag = null; b.RemoveFromClassList("drag");
            fantome?.RemoveFromHierarchy(); fantome = null;
            if (survol != null) { survol.RemoveFromClassList("over"); var dd = survol.Q<Label>(className: "gx-dd"); if (dd != null) dd.text = ""; }
            survol = null;
        }

        /// <summary>Captures et autopilote : fait signer l'agent libre le moins cher de la région pour avoir un remplaçant (règles du cœur : Sign).</summary>
        public static Joueur SignerRemplacant(Carriere C)
        {
            var u = C.U(); if (u.Roster.Count >= 5) return null;
            var p = C.S.Players.Cles.Select(k => C.S.Players.Ou(k)).Where(x => x.Team == null && x.Region == u.Region).OrderBy(Carriere.Ask).FirstOrDefault();
            if (p == null) return null;
            C.Sign(p, u, Carriere.Ask(p), C.S.Season + 1); C.S.Know[p.Id] = 100;
            return p;
        }

        /* ---------- vue Liste (UI.sqv = list) : tableau dense triable ; un clic ouvre la fiche complète ---------- */
        /// <summary>Tri de la vue Liste (clé de colonne) et sens, gardés d'une visite à l'autre.</summary>
        public static string Tri = "ovr"; public static bool TriDesc = true;

        static double CleTri(Carriere C, Equipe u, Joueur p, string k)
        {
            switch (k)
            {
                case "nom": return 0;
                case "age": return p.Age;
                case "pot": return StarsEst(C, p) ?? -1;
                case "forme": return Eb.Depuis(Eb.Serie(C, p.Id, "o")) ?? 0;
                case "mor": return p.Mor;
                case "fat": return p.Fat;
                case "buts": return p.Ss.G;
                case "sal": return p.Ct?.Sal ?? 0;
                case "val": return Carriere.Value(p);
                case "fin": return p.Ct?.End ?? 0;
                case "upg": return p.Upg ?? 0;
                default: return MoteurMatch.Ovr(p, u.RoleDe(p.Id));
            }
        }

        /// <summary>Largeur maximale de la colonne Joueur de la vue Liste (portrait, pseudo, pays en toutes lettres, « titulaire »).</summary>
        const float NOM_MAX = 340;
        /// <summary>
        /// Jury 13 : « Âge, Moral, Fatigue, Buts, Fin centrés » : chiffres et en-têtes étaient alignés à droite mais dans des colonnes
        /// bien plus larges que leur en-tête (le chiffre flottait au milieu du vide). Colonnes à la largeur de l'en-tête trié (« Morale ▼ »),
        /// chiffres sous le bord droit de leur titre.
        /// </summary>
        const float COL_AGE = 58, COL_MOR = 76, COL_FAT = 82;
        /// <summary>Retrait droit d'une pastille de note dans sa cellule : 4 (cellule) + 1 (bord) + 6 (marge interne) ; l'en-tête finit pareil.</summary>
        const float PASTILLE_RETRAIT = 11;

        /// <summary>Chiffre d'une cellule de droite : occupe toute la cellule, texte collé au bord droit, sans marge ni retrait de Label
        /// (jury 17, n° 9 : styles directs, aucune règle de thème ne peut les recentrer).</summary>
        static Label Chiffre(VisualElement cellule, string texte, params string[] classes)
        {
            var l = L(cellule, texte, "t-num"); foreach (var k in classes) l.AddToClassList(k);
            l.enableRichText = true;
            return Droite(l);
        }

        static Label Droite(Label l)
        {
            l.style.flexGrow = 1; l.style.flexShrink = 1; l.style.marginLeft = 0; l.style.marginRight = 0; l.style.paddingLeft = 0; l.style.paddingRight = 0;
            l.style.unityTextAlign = TextAnchor.MiddleRight;
            return l;
        }

        static void Liste(VisualElement ec, Carriere C, Equipe u, List<Joueur> ps)
        {
            var S = C.S;
            var c = El(ec, "carte", "gx-tab", "eb-tab");
            // jury 6 : la colonne Forme n'affichait que des tirets : elle n'apparaît qu'après deux relevés
            bool forme = ps.Any(p => Eb.Serie(C, p.Id, "o").Count >= 2);
            // jury 17 (n° 1) : « ▼ Nive… » : chaque colonne fixe garde la place de la flèche de tri et de son titre entier (Eb.LargeurCol),
            // la même largeur sert à l'en-tête et aux cellules ; n° 9 : la pastille de niveau a un retrait de 11 px (bord + marge interne)
            float wAge = Eb.LargeurCol(T("trn.c.age"), COL_AGE), wNiv = Eb.LargeurCol(T("gar.niveau"), 84, true, PASTILLE_RETRAIT),
                wForme = Eb.LargeurCol(T("u.eb.forme.c"), 76), wPot = Eb.LargeurCol(T("gar.potentiel"), 110), wMor = Eb.LargeurCol(T("bur.moral"), COL_MOR),
                wFat = Eb.LargeurCol(T("msg.cat.fatigue"), COL_FAT), wButs = Eb.LargeurCol(T("gar.buts"), 76), wSal = Eb.LargeurCol(T("gar.salaire"), 96),
                wVal = Eb.LargeurCol(T("u.eb.gar.valeur"), 96), wFin = Eb.LargeurCol(T("gar.fin"), 72);
            var cols = new List<Eb.Colonne>
            {
                new Eb.Colonne(T("trn.c.joueur"), 0, "nom"), new Eb.Colonne(T("gar.role"), 170), new Eb.Colonne(T("trn.c.age"), wAge, "age", true),
                new Eb.Colonne(T("gar.niveau"), wNiv, "ovr", true),
            };
            if (forme) cols.Add(new Eb.Colonne(T("u.eb.forme.c"), wForme, "forme"));
            cols.AddRange(new[]
            {
                new Eb.Colonne(T("gar.potentiel"), wPot, "pot"),
                new Eb.Colonne(T("bur.moral"), wMor, "mor", true), new Eb.Colonne(T("msg.cat.fatigue"), wFat, "fat", true), new Eb.Colonne(T("gar.buts"), wButs, "buts", true),
                // jury 10 : 330 px vides entre le joueur et son rôle : colonne Valeur (même chiffre que l'onglet Contrat), et la place
                // restante partagée entre Joueur et Amélioration (deux colonnes souples) au lieu d'un trou au milieu de la ligne
                // passe 14 : « Goals ▼ » et « Ends ▲ » (anglais, triés) débordaient de 70 et 64 px
                new Eb.Colonne(T("gar.salaire"), wSal, "sal", true), new Eb.Colonne(T("u.eb.gar.valeur"), wVal, "val", true), new Eb.Colonne(T("gar.fin"), wFin, "fin", true), new Eb.Colonne(T("bur.amelioration"), 0, "upg"),
            });
            var en = Eb.EnTete(c, cols, Tri, TriDesc, k => { if (Tri == k) TriDesc = !TriDesc; else { Tri = k; TriDesc = k != "nom" && k != "age" && k != "fat" && k != "fin"; } Jeu.I.Afficher(new Garage(), false); });
            if (en.childCount > 0) en[en.childCount - 1].AddToClassList("eb-col-sep"); // « Fin » et « Amélioration » ne se collent plus
            // passe 14 : 170 px vides entre le joueur et son rôle : la colonne Joueur s'arrête à sa largeur utile (pseudo, pays,
            // « titulaire »), la place restante va à Amélioration, en fin de ligne
            if (en.childCount > 0) en[0].style.maxWidth = NOM_MAX;
            en.style.paddingLeft = 11; // = marge (8) + liseré (3) d'une ligne : en-têtes et cellules commencent au même x
            // jury 16-17 (n° 9) : le niveau est une pastille serrée sur son chiffre, collée au bord droit de sa cellule ; l'en-tête
            // finit au bord du chiffre (même retrait, en style direct : aucune règle USS ne peut le défaire)
            if (en.childCount > 3) { en[3].AddToClassList("eb-th-pastille"); en[3].style.paddingRight = PASTILLE_RETRAIT; en[3].tooltip = T("u.eb.note.regle"); }
            // passe 26 (jury 25 : « dense ») : la règle des paliers passe en infobulle de la colonne Amélioration (et de la ligne du budget)
            if (en.childCount > 0) en[en.childCount - 1].tooltip = T("gar.paliers", ("n", Carriere.UPG_NOTE));
            foreach (var h in en.Children()) if (h.ClassListContains("eb-droite") && !h.ClassListContains("eb-th-pastille")) h.style.paddingRight = 4;
            var tries = Tri == "nom" ? (TriDesc ? ps.OrderByDescending(p => p.Nom, StringComparer.Ordinal) : ps.OrderBy(p => p.Nom, StringComparer.Ordinal)).ToList()
                : (TriDesc ? ps.OrderByDescending(p => CleTri(C, u, p, Tri)) : ps.OrderBy(p => CleTri(C, u, p, Tri))).ThenBy(p => p.Nom, StringComparer.Ordinal).ToList();
            foreach (var p in tries)
            {
                var id = p.Id; var r = u.RoleDe(p.Id) ?? p.Role;
                var b = B(c, "", () => FicheJoueur.Ouvrir(id), "eb-tr", "gx-trb");
                if (id == Sel) Composants.Choisir(b, true);
                var n = El(b, "ligne", "eb-td-nom"); n.style.maxWidth = NOM_MAX;
                n.Add(new Portrait(p.Nom, u.Col[0], u.Col[1], Medaillon.S, p.Id));
                Composants.Ellipse(L(n, p.Nom, "gras")).style.marginLeft = 10;
                // jury 12 : « ES / DK / IT » sans légende : le pays en toutes lettres (code en infobulle)
                var pn = L(n, LotC.Pays(p.Nat) + (u.Starters.Contains(p.Id) ? " · " + T("gar.titulaire.min") : ""), "t-legende"); pn.style.marginLeft = 8; pn.tooltip = p.Nat;
                Composants.Ellipse(pn);
                Eb.PastilleRole(Eb.Cellule(b, 170), r, "eb-gar-role"); // jury 24 : une ligne, sigle si la place manque
                Chiffre(Eb.Cellule(b, wAge, true), Composants.Tab(p.Age.ToString()), "eb-gl-sec"); // passe 26 : chiffres de contexte en retrait
                var nc = Eb.Cellule(b, wNiv, true); nc.AddToClassList("eb-td-pastille");
                var pn2 = Composants.PastilleNote(nc, MoteurMatch.Ovr(p, u.RoleDe(p.Id))); pn2.tooltip = T("u.eb.note.regle");
                // la pastille elle-même est collée à droite (marge gauche automatique), serrée sur son chiffre : 4 (cellule) + 1 (bord)
                // + 6 (marge interne) = PASTILLE_RETRAIT, le retrait de l'en-tête
                pn2.style.marginLeft = StyleKeyword.Auto; pn2.style.marginRight = 0; pn2.style.minWidth = 0; pn2.style.flexGrow = 0;
                pn2.style.paddingLeft = 6; pn2.style.paddingRight = 6; pn2.style.unityTextAlign = TextAnchor.MiddleRight;
                if (forme) Eb.Tendance(Eb.Cellule(b, wForme), Eb.Serie(C, p.Id, "o"));
                var st = StarsEst(C, p);
                L(Eb.Cellule(b, wPot), st != null ? Etoiles(st) : "—", "etoiles", "t-legende");
                var mc = Eb.Cellule(b, wMor, true);
                Chiffre(mc, Composants.Tab(Math.Round(p.Mor).ToString()), p.Mor < 40 ? "bad" : "x");
                var fc = Eb.Cellule(b, wFat, true);
                if (p.Fat > 70) Eb.Alerte(fc, "!", "etat-bad", T("u.eb.fatigue.haute")).style.marginRight = 6;
                Chiffre(fc, Composants.Tab(Math.Round(p.Fat).ToString()), p.Fat > 70 ? "bad" : "x");
                Chiffre(Eb.Cellule(b, wButs, true), Composants.Tab(p.Ss.G.ToString()), "eb-gl-sec").tooltip = T("gar.bpa", ("b", p.Ss.G), ("p", p.Ss.As), ("a", p.Ss.Sv));
                Droite(Eb.Montant(Eb.Cellule(b, wSal, true), p.Ct?.Sal ?? 0));
                Droite(Eb.Montant(Eb.Cellule(b, wVal, true), Carriere.Value(p)));
                var fin = Eb.Cellule(b, wFin, true);
                var lf = Chiffre(fin, "S" + (p.Ct?.End ?? S.Season), "eb-gl-sec"); if (p.Ct != null && p.Ct.End <= S.Season) { lf.AddToClassList("warn"); lf.tooltip = T("gar.termine"); }
                var up = El(b, "eb-td", "eb-td-souple", "eb-col-sep", "eb-gl-upg");
                Eb.Progression(up, p.Upg ?? 0, Carriere.UPG_COST.Length).style.width = 96;
                double cout = C.UpgCost(p);
                L(up, cout == 0 ? T("trn.max") : C.UpgAttente(p) ? T("sai.saison", ("n", S.Season + 1)) : Carriere.Keur(cout), "tag").style.marginLeft = 8;
            }
            // passe 26 (jury 25 : « propre mais dense ») : sous le tableau, le budget seul (la décision des paliers) ; la règle des
            // paliers et celle des pastilles de niveau (jury 7) passent en infobulle (en-têtes Amélioration et Niveau, et cette ligne)
            var bt = L(c, T("gar.budget") + " <b><color=" + ((S.Budget ?? 0) >= 0 ? "#2fd17c" : "#ff4d6a") + ">" + Carriere.Keur(S.Budget ?? 0) + "</color></b>", "t-legende", "eb-gl-budget");
            bt.enableRichText = true; bt.style.marginTop = 16;
            bt.tooltip = T("gar.paliers", ("n", Carriere.UPG_NOTE)) + "\n" + T("u.eb.note.regle");
            // jury 7 : 250 px de vide sous les chiffres : la synergie du trio et le staff, comme sous les cartes
            // passe 14 : la synergie passait sous le pli derrière le bilan : elle suit le tableau, le bilan (rappel des chiffres) ferme la page
            var bas = El(ec, "ligne-haut", "eb-gl-bas2");
            Synergie(El(bas, "carte", "gx-syn"), C, u, u.Starters.Select(C.Pl).Where(x => x != null).ToList());
            Staff(El(bas, "carte", "gx-staff"), C);
            // jury 15 (n° 13) : la rangée de KPI du bas (Niveau, Salaire, Moral, Fraîcheur, Effectif) redisait le tableau et finissait
            // coupée par le fondu : retirée ; les places libres et le chemin vers le recrutement ferment le tableau
            int libres = Math.Max(0, 5 - ps.Count);
            if (libres > 0)
            {
                var rl = El(c, "ligne", "eb-gl-rec");
                var rt = L(rl, T("u.eb.gar.places.d", ("l", libres)), "t-legende"); rt.style.whiteSpace = WhiteSpace.Normal; rt.style.flexShrink = 1;
                Sp(rl);
                Eb.Fixe(B(rl, T("u.eb.gar.recruter") + " →", () => Regie.Ouvrir("rec"), "lien"));
            }
        }

        static VisualElement Cell(VisualElement l, float w) { var c = El(l, "ligne"); c.style.width = w; c.style.flexShrink = 0; return c; }

        static void Case(VisualElement bande, string l, string v, string cls)
        {
            var e = El(bande, "gx-case");
            L(e, l, "tiny");
            var x = L(e, v, "gx-v"); if (cls != null) x.AddToClassList(cls);
        }

        static void CaseC(VisualElement bande, string l, string cle, double v)
        {
            var e = El(bande, "gx-case");
            L(e, l, "tiny");
            var x = new Compteur(cle, v); x.AddToClassList("gx-v"); e.Add(x);
        }

        static void Attributs(VisualElement corps, Equipe u, Joueur sel)
        {
            var r = u.RoleDe(sel.Id) ?? sel.Role;
            var w = Roles.Poids[r];
            var cles = Enumerable.Range(0, Attr.Nombre).OrderByDescending(k => w[k]).ThenBy(k => k).Take(3).ToList();
            // jury 8 : le surlignage plein ressemblait à un « top 3 des valeurs » (Lecture du jeu 16 non surlignée) : la règle est dite
            // EN TÊTE, et la marque devient un repère de rôle (liseré et pastille « CLÉ »), distinct de la couleur des valeurs
            corps.AddToClassList("eb-attr-db"); // jury 16 (n° 6) : en compact, attributs sur deux colonnes (USS)
            var lg = El(corps, "ligne", "eb-attr-regle");
            L(lg, T("u.eb.gar.cle").ToUpperInvariant(), "eb-attr-cle");
            // jury 13 : la règle tient sur une ligne (les couleurs des chiffres passent en infobulle) : 20 px rendus aux attributs
            L(lg, T("u.eb.gar.cles.c", ("r", Regie.Role(r))), "t-legende").style.whiteSpace = WhiteSpace.Normal;
            lg.tooltip = T("u.eb.gar.cles.d", ("r", Regie.Role(r))) + "\n" + T("u.eb.gar.vert");
            foreach (var g in new[] { "m", "j", "x" })
            {
                // jury 5 : attributs sur 20, note sur 99 : l'échelle est écrite sur l'en-tête du groupe
                var sg = Composants.Section(corps, T("u.grp." + g) + " · " + T("u.eb.sur20")); sg.AddToClassList(g == "m" ? "eb-attr-g1" : "eb-attr-g");
                for (int k = 0; k < Attr.Nombre; k++)
                {
                    if (Attr.Groupes[k] != g) continue;
                    var e = El(corps, "kv", "attr", "eb-attr"); if (cles.Contains(k)) { e.AddToClassList("eb-attr-k"); e.tooltip = T("u.eb.gar.cles", ("r", Regie.Role(r))); }
                    // jury 9 : les barres des lignes CLÉ commençaient 40 px plus loin : la pastille vit dans une colonne fixe, vide ailleurs
                    var slot = El(e, "ligne", "eb-attr-slot");
                    if (cles.Contains(k)) { var pt = L(slot, T("u.eb.gar.cle").ToUpperInvariant(), "eb-attr-cle"); pt.tooltip = T("u.eb.gar.cles", ("r", Regie.Role(r))); }
                    // jury 15 (n° 7) : « Contrôle a… », « Lecture d… » en 720p : le nom garde sa largeur (la barre rétrécit), nom court
                    // pour les deux plus longs (« Méca. avancées », nom complet en infobulle)
                    Eb.NomAttrAjuste(e, k, "attr-n", "eb-gar-an"); // jury 24 (n° 2) : forme courte plutôt que collée à la note
                    e.Add(new Barre(sel.A[k] * 5, Dessin.Club));
                    var v = L(e, Math.Round(sel.A[k]).ToString(), "kv-n"); v.style.color = Vc(sel.A[k]);
                    HauteurAttr(e, Eb.EstCompact); // jury 27 : hauteur fixée dès la construction (plus de saut pendant l'entrée)
                }
            }
        }

        /// <summary>
        /// Jury 13 : « attributs Mental coupés sous le pli » (1600×900 et 720p) : les 18 lignes tiennent dans la carte.
        /// Jury 27 : la hauteur était recalculée à chaque mesure de la carte : entre 240 et 320 ms de l'entrée, quand la forme
        /// courte d'un nom (« Méca. avancées ») était appliquée, les rangées changeaient de hauteur et « Adaptabilité » et
        /// « Constance » passaient sous le pli. La hauteur de chaque rangée est désormais FIXE dès la construction : 24 px en une
        /// colonne (texte en légende, la plus basse qui garde les jambages entiers, celle qui tenait toujours au pli), 31 px en deux
        /// colonnes (compact) ; la forme du nom change sans toucher à la hauteur. Seul le passage une/deux colonnes (changement de
        /// taille de la fenêtre) la réapplique.
        /// </summary>
        const float H_ATTR_1COL = 24, H_ATTR_2COL = 31;

        static void HauteurAttr(VisualElement l, bool deux)
        {
            float h = deux ? H_ATTR_2COL : H_ATTR_1COL;
            l.style.height = h; l.style.minHeight = h; l.style.maxHeight = h; l.style.flexShrink = 0;
            l.EnableInClassList("eb-attr-serre", h < 25);
            foreach (var e in l.Children()) if (!(e is Barre)) e.style.height = deux ? h - 6 : h;
        }

        static void TenirAttributs(VisualElement corps)
        {
            var lignes = corps.Query(className: "eb-attr").ToList(); if (lignes.Count == 0) return;
            bool deuxAvant = Eb.EstCompact;
            corps.RegisterCallback<GeometryChangedEvent>(_ =>
            {
                bool deux = corps.resolvedStyle.flexDirection == FlexDirection.Row;
                if (deux == deuxAvant) return;
                deuxAvant = deux;
                foreach (var l in lignes) HauteurAttr(l, deux);
            });
        }

        /// <summary>
        /// Jury 28 (« masque du bas de liste posé avant l'animation ») : pendant l'entrée, la carte du détail montait en opacité avec
        /// son fondu ; deux couches à moitié transparentes l'une sur l'autre laissaient lire « Constance » et « Professionnalisme »
        /// sous le masque (155–237 ms), et le chevron passait sur eux. Le cadre de la carte ne fond plus (USS .eb-gar .gx-d.cascade :
        /// glissé seul) : le fondu est plein dès la construction ; seul le CONTENU (.gx-db) monte en opacité, sous le masque.
        /// Et la colonne se termine sur une ligne ENTIÈRE : le fondu commence 6 px sous la dernière rangée visible en entier (le
        /// chevron est dessiné dans sa bande pleine, donc sous cette rangée, jamais sur un nom). Annulé dès que le joueur défile.
        /// </summary>
        static void FinirSurLigne(VisualElement corps)
        {
            var sv = corps.GetFirstAncestorOfType<ScrollView>(); if (sv == null) return;
            var cc = sv.contentContainer;
            float Y(VisualElement e) { float y = 0; for (var x = e; x != null && x != cc; x = x.hierarchy.parent) y += x.layout.y; return y; }
            void Ajuster()
            {
                if (sv.panel == null || sv.scrollOffset.y > 1) return;
                float vue = sv.contentViewport.layout.height, tout = cc.layout.height;
                if (float.IsNaN(vue) || float.IsNaN(tout) || vue < 120 || tout <= vue + 4) return;
                // 40 px : hauteur minimale du fondu commun (sa bande pleine porte le chevron)
                float limite = vue - 40 - 6, bas = 0;
                foreach (var e in corps.Children())
                {
                    if (e.resolvedStyle.display == DisplayStyle.None || float.IsNaN(e.layout.height)) continue;
                    float b = Y(e) + e.layout.height;
                    if (b <= limite) bas = Mathf.Max(bas, b);
                }
                if (bas > 0) FonduDefilement.Plafond(sv, bas + 6);
            }
            sv.contentViewport.RegisterCallback<GeometryChangedEvent>(_ => Ajuster());
            corps.RegisterCallback<GeometryChangedEvent>(_ => Ajuster());
        }

        static void Saison(VisualElement corps, Joueur sel)
        {
            var g = El(corps, "gx-stats");
            foreach (var (n, v) in new[] { (T("sai.manches"), sel.Ss.Gp), (T("gar.buts"), sel.Ss.G), (T("gar.passes"), sel.Ss.As), (T("gar.arrets"), sel.Ss.Sv), ("MVP", sel.Ss.Mvp), (T("u.gar.trophees"), sel.Car.T) })
            {
                var e = El(g, "gx-stat"); L(e, v.ToString(), "gx-v"); L(e, n, "tiny");
            }
            L(corps, T("gar.carriere", ("n", sel.Car.G)), "petit", "mute").style.marginTop = 10;
            L(corps, T("gar.traits").ToUpperInvariant(), "b-surtitre").style.marginTop = 14;
            var t = El(corps, "ligne"); t.style.flexWrap = Wrap.Wrap; t.style.marginTop = 6;
            if (sel.Traits.Count == 0) L(t, T("gar.aucuntrait"), "mute", "petit");
            foreach (var x in sel.Traits) { var l = L(t, x, "tag"); l.style.marginRight = 6; l.style.marginBottom = 6; }
        }

        void Contrat(VisualElement corps, Carriere C, Equipe u, Joueur sel)
        {
            var j = Jeu.I; var S = C.S;
            var g = El(corps, "gx-stats");
            int ind = Carriere.CtInd(sel), part = Carriere.CtPart(sel);
            foreach (var (n, v) in new[] {
                (T("gar.salmois"), Carriere.Keur(sel.Ct.Sal)), (T("gar.fincontrat"), T("sai.saison", ("n", sel.Ct.End))), (T("gar.valeur"), Carriere.Keur(Carriere.Value(sel))),
                (T("gar.indemnite"), ind > 0 ? T("gar.mois", ("n", ind)) : T("gar.aucune")), (T("gar.part"), part > 0 ? part + " %" : T("gar.aucune")), (T("gar.origine"), Carriere.IsImport(sel, u) ? T("gar.importe") : T("gar.region")) })
            {
                var e = El(g, "gx-stat"); L(e, v, "gx-v", "petit-v"); L(e, n, "tiny");
            }
            if (sel.Ct.End <= S.Season) L(corps, T("gar.termine"), "tag", "etat-warn").style.alignSelf = Align.FlexStart;
            var bs = El(corps, "ligne"); bs.style.marginTop = 12;
            B(bs, T("gar.prolonger"), () => Regie.Ouvrir("ctr"), "btn", "s");
            var lib = B(bs, liberationArmee == sel.Id ? T("u.gar.liberer.ok", ("c", Carriere.Keur(Carriere.CoutLiberation(sel)))) : T("gar.liberer", ("c", Carriere.Keur(Carriere.CoutLiberation(sel)))), null, "btn", "g", "s", "rouge");
            lib.style.marginLeft = 8;
            lib.clicked += () => Liberer(C, u, sel);
            var m = El(corps, "ligne", "gx-masse");
            L(m, T("gar.masse"), "mute", "petit"); Sp(m);
            L(m, T("base.parmois", ("s", Carriere.Keur(u.Roster.Sum(id => C.Pl(id).Ct.Sal)))), "gras");
        }

        static void Synergie(VisualElement c, Carriere C, Equipe u, List<Joueur> st)
        {
            int syn = C.M.TrioSyn(u);
            var t = Regie.Titre(c, T("gar.synergie"));
            var v = new Compteur("gsyn", syn); v.AddToClassList("b-kp-v"); t.Add(v);
            L(t, "/ 100", "mute").style.marginLeft = 6;
            var bar = new Barre(syn, Dessin.Club); bar.AddToClassList("epaisse"); c.Add(bar);
            // jury 10 : une seule présentation (la même qu'à la Tactique) : ententes par paire sur 100, et le calcul du total
            // du moteur ligne à ligne (« moyenne des paires 50 × 0,75 → 38 »), plus de « 55 » sans lien visible avec 41, 58 et 51
            var tz = Eb.SynergieTrio(c, C, u, true); if (tz != null) tz.style.marginTop = 12;
            var roles = st.Select(p => u.RoleDe(p.Id) ?? p.Role).ToList();
            var dbl = roles.GroupBy(x => x).Where(g => g.Count() > 1).ToList();
            var cs = El(c, "ligne", "eb-syn-cons");
            if (st.Count < 3) L(cs, T("gar.synergie.d"), "t-legende").style.whiteSpace = WhiteSpace.Normal;
            else if (dbl.Count == 0) L(cs, T("u.eb.gar.syn.ok"), "t-legende").style.whiteSpace = WhiteSpace.Normal;
            else
            {
                var g0 = dbl[0];
                var lc = L(cs, T(g0.Count() >= 3 ? "u.eb.gar.syn.trois" : "u.eb.gar.syn.deux", ("r", Regie.Role(g0.Key))), "t-legende", "eb-syn-alerte");
                lc.style.whiteSpace = WhiteSpace.Normal; lc.style.flexShrink = 1;
                Eb.Fixe(B(cs, T("onglet.tac") + " →", () => Regie.Ouvrir("tac"), "lien", "eb-syn-lien"));
            }
        }

        /// <summary>
        /// Carte Staff du Garage. Jury 13 : quatre lignes sur ~300 px (≈ 120 px vides dessous) : chaque poste dit ce qu'il apporte
        /// (même mot que l'écran Staff), la note du membre ou « vacant » avec le chemin vers l'embauche ; la masse du staff ferme la carte.
        /// </summary>
        static void Staff(VisualElement c, Carriere C)
        {
            c.AddToClassList("eb-gst");
            Regie.Titre(c, T("onglet.staff"));
            double masse = 0; int vac = 0;
            foreach (var r in new[] { "coach", "assistant", "analyst", "psy" })
            {
                var x = C.StaffOf(r);
                var l = El(c, "ligne", "gx-sl", "eb-gst-l");
                var g = El(l, "col", "eb-gst-g");
                L(g, Regie.Staff(r), "t-fort", "eb-gst-r");
                L(g, Eb.ImpStaff(r), "t-legende", "eb-gst-imp");
                if (x == null) { vac++; L(l, T("gar.vacant"), "t-legende", "eb-gst-vac"); continue; }
                Composants.Ellipse(L(l, x.Name, "eb-gst-nom"));
                var n = L(l, x.Skill.ToString(), "ovr", "mini", x.Skill >= 15 ? "o1" : x.Skill >= 10 ? "o2" : "o3"); n.style.marginLeft = 8; n.style.flexShrink = 0;
                n.tooltip = T("u.eb.gst.note");
            }
            // jury 15 (n° 5) : « 1,3 k€ » sans la recruteuse : la masse vient de la même source que l'écran Staff et les Finances
            // (Carriere.StaffList : quatre postes et recruteurs, celle que la semaine débite)
            masse = C.StaffList().Sum(x => x.Sal);
            var pied = El(c, "ligne", "eb-gst-pied");
            var ms = L(pied, T("u.eb.stf.masse") + " " + T("base.parmois", ("s", Carriere.Keur(masse))), "t-legende");
            ms.style.flexShrink = 1; ms.style.whiteSpace = WhiteSpace.Normal;
            int nrec = C.U().Staff.Scouts.Count; if (nrec > 0) ms.tooltip = T("u.eb.gst.masse.rec", ("n", nrec));
            Sp(pied);
            Eb.Fixe(B(pied, (vac > 0 ? T("u.eb.gst.vac", ("n", vac)) : T("onglet.staff")) + " →", () => Regie.Ouvrir("staff"), "lien", "eb-gst-lien"));
        }

        /* ---------- actions ---------- */
        static int DeltaSyn(Carriere C, Equipe u, string bid, string sid)
        {
            int avant = C.M.TrioSyn(u); var old = u.Starters.ToList();
            u.Starters = old.Select(x => x == sid ? bid : x).ToList();
            int apres = C.M.TrioSyn(u); u.Starters = old;
            return apres - avant;
        }

        internal static void SwapIn(Carriere C, Equipe u, string bid, string sid)
        {
            var j = Jeu.I; int i = u.Starters.IndexOf(sid);
            if (i < 0 || u.Starters.Contains(bid)) return;
            var ns = u.Starters.ToList(); ns[i] = bid;
            if (ns.Count(x => Carriere.IsImport(C.Pl(x), u)) > Carriere.IMPORTS_MAX) { j.Toast(T("gar.unimport")); return; }
            int avant = C.M.TrioSyn(u); u.Starters = ns; int d = C.M.TrioSyn(u) - avant;
            j.Sauver(); j.Afficher(new Garage(), false);
            j.Toast(T("gar.entre", ("a", C.Pl(bid).Nom), ("b", C.Pl(sid).Nom), ("d", (d >= 0 ? "+" : "") + d)));
        }

        static void Ameliorer(Carriere C, Equipe u, Joueur p)
        {
            var j = Jeu.I; double c = C.UpgCost(p); if (c == 0) return;
            if (C.UpgAttente(p)) { j.Toast(T("u.gar.upg.attente", ("s", C.S.Season + 1))); return; }
            if ((C.S.Budget ?? 0) < c) { j.Toast(T("u.gar.upg.budget", ("c", Carriere.Keur(c)))); return; }
            int o = MoteurMatch.Ovr(p, u.RoleDe(p.Id));
            C.AcheterAmelioration(p, u.RoleDe(p.Id));
            j.Sauver(); j.Afficher(new Garage(), false);
            j.Toast(T("u.gar.upg.ok", ("j", p.Nom), ("a", o), ("b", MoteurMatch.Ovr(p, u.RoleDe(p.Id))), ("n", p.Upg ?? 0), ("m", Carriere.UPG_COST.Length)));
        }

        void Liberer(Carriere C, Equipe u, Joueur p)
        {
            var j = Jeu.I;
            if (u.Roster.Count <= 3) { j.Toast(T("gar.min3")); return; }
            if (!Carriere.IsImport(p, u) && C.NbLocaux(u, p.Id) < Carriere.LOCAUX_MIN) { j.Toast(T("gar.regle.lib", ("n", Carriere.LOCAUX_MIN), ("j", p.Nom))); return; }
            if (liberationArmee != p.Id) { liberationArmee = p.Id; j.Afficher(this, false); return; }
            C.LibererJoueur(p); Sel = null;
            j.Sauver(); j.Afficher(new Garage(), false); j.Toast(T("gar.libere", ("j", p.Nom)));
        }

        /* ---------- aides ---------- */
        /// <summary>starsEst : potentiel estimé en demi-étoiles (null si le joueur est mal connu).</summary>
        internal static double? StarsEst(Carriere C, Joueur p)
        {
            double k = C.Know(p.Id); if (k < 30) return null;
            int jg = C.ScoutJudge();
            double err = p.Nz[1] * (1 - jg / 20.0) * 1.4 * (1 - k / 130);
            double s = Outils.Clamp((p.Pot * 5 - 40) / 11 + err, .5, 5);
            return Outils.RoundJs(s * 2) / 2;
        }

        internal static string Etoiles(double? s)
        {
            if (s == null) return "?";
            int f = (int)Math.Floor(s.Value); bool demi = s.Value - f > 0;
            return new string('★', f) + (demi ? "½" : "") + new string('☆', 5 - f - (demi ? 1 : 0));
        }

        /// <summary>Teinte de peau stable pour un joueur (d'après son identifiant).</summary>
        internal static int Teinte(Joueur p) { int h = 0; foreach (var ch in p.Id ?? "") h = h * 31 + ch; return Math.Abs(h) % 5; }

        internal static Color Vc(double v) { v = Math.Round(v); return v > 17 ? new Color32(0x2f, 0xf0, 0xa3, 0xff) : v > 14 ? new Color32(0x86, 0xe2, 0x8f, 0xff) : v > 10 ? new Color32(0xe6, 0xed, 0xf6, 0xff) : v > 5 ? new Color32(0xff, 0xad, 0x5c, 0xff) : new Color32(0xff, 0x64, 0x70, 0xff); }
    }
}
