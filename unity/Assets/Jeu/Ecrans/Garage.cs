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
            var racine = El("col", "bureau");
            racine.focusable = true;
            Regie.Entete(racine, C, u, "squad");
            var ec = new ScrollView { verticalScrollerVisibility = ScrollerVisibility.Hidden, horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            ec.AddToClassList("ecran"); racine.Add(ec);

            var ps = u.Roster.Select(C.Pl).OrderByDescending(p => u.Starters.Contains(p.Id) ? 1 : 0).ThenByDescending(p => MoteurMatch.Ovr(p)).ToList();
            var st = u.Starters.Select(C.Pl).ToList();
            var banc = ps.Where(p => !u.Starters.Contains(p.Id)).ToList();
            if (!ps.Any(p => p.Id == Sel)) Sel = (st.FirstOrDefault() ?? ps.FirstOrDefault())?.Id;
            var sel = Sel != null ? C.Pl(Sel) : null;

            var ph = El(ec, "ligne"); ph.style.marginBottom = 14;
            var pt = El(ph, "col"); pt.style.flexGrow = 1;
            L(pt, T("gar.titre"), "titre");
            L(pt, Vue == "list" ? T("gar.liste.d", ("n", ps.Count)) : T("gar.joueurs", ("n", ps.Count)) + " · " + T("gar.fleches"), "mute", "petit");
            var sw = El(ph, "seg", "gx-vue");
            foreach (var (k, n) in new[] { ("cards", T("gar.cartes")), ("list", T("gar.liste")) })
            {
                var v = k; var b = B(sw, n, () => { Vue = v; j.Afficher(new Garage(), false); }, "seg-b");
                if (Vue == k) b.AddToClassList("on");
            }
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
                Regie.Cascade(racine); return racine;
            }

            var gx = El(ec, "gx");
            // liste
            var liste = El(gx, "carte", "gx-liste");
            L(liste, T("gar.titulaires").ToUpperInvariant(), "b-surtitre");
            foreach (var p in st) Ligne(liste, C, u, p);
            var bt = L(liste, T("tac.banc").ToUpperInvariant(), "b-surtitre"); bt.style.marginTop = 14;
            if (banc.Count == 0) L(liste, T("gar.aucunremp"), "tiny", "mute");
            foreach (var p in banc) Ligne(liste, C, u, p);

            // centre
            if (sel == null) L(El(gx, "carte", "gx-c"), T("gar.aucunjoueur"), "mute");
            else Centre(gx, C, u, sel, st);

            // détail
            var det = El(gx, "carte", "gx-d");
            var seg = El(det, "seg");
            foreach (var (k, n) in new[] { ("attr", T("gar.attributs")), ("saison", T("sai.saisoncol")), ("contrat", T("msg.cat.contrat")) })
            {
                var b = B(seg, n, () => { Onglet = k; j.Afficher(this, false); }, "seg-b");
                if (Onglet == k) b.AddToClassList("on");
            }
            if (sel != null)
            {
                var corps = El(det, "gx-db");
                if (Onglet == "saison") Saison(corps, sel);
                else if (Onglet == "contrat") Contrat(corps, C, u, sel);
                else Attributs(corps, u, sel);
            }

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
            Regie.Cascade(racine);
            return racine;
        }

        static void Ligne(VisualElement liste, Carriere C, Equipe u, Joueur p)
        {
            var r = u.RoleDe(p.Id) ?? p.Role;
            var b = B(liste, "", () => { if (glisse) return; Sel = p.Id; Jeu.I.Afficher(new Garage(), false); }, "gx-l");
            if (p.Id == Sel) b.AddToClassList("on");
            b.userData = p.Id;
            if (u.Starters.Contains(p.Id)) { b.AddToClassList("gx-drop"); L(b, "", "gx-dd").pickingMode = PickingMode.Ignore; }
            else { b.AddToClassList("gx-drag"); Glisser(b, C, u, p); }
            b.Add(new Portrait(p.Nom, u.Col[0], u.Col[1], 38, p.Id));
            var n = El(b, "col"); n.style.flexGrow = 1; n.style.marginLeft = 10;
            var nl = El(n, "ligne");
            L(nl, p.Nom, "gras");
            if (C.PromesseDe(p.Id) != null) L(nl, T("u.p11.promis"), "tag", "vs-prom-p").style.marginLeft = 6;
            L(n, Regie.Role(r) + " · " + T("gar.ans", ("n", p.Age)), "tiny").style.whiteSpace = WhiteSpace.Normal; // #369 : un long rôle passe à la ligne
            var hu = new Humeur(p.Mor, 20); hu.style.marginRight = 8; b.Add(hu);
            var m = El(b, "gx-m");
            m.Add(new Barre(p.Mor, Dessin.Bleu)); m.Add(new Barre(100 - p.Fat, Regie.Bon));
            Note(b, MoteurMatch.Ovr(p, u.RoleDe(p.Id)));
        }

        void Centre(VisualElement gx, Carriere C, Equipe u, Joueur sel, List<Joueur> st)
        {
            var j = Jeu.I; var S = C.S;
            var r = u.RoleDe(sel.Id) ?? sel.Role; bool tit = u.Starters.Contains(sel.Id);
            var c = El(gx, "carte", "gx-c");
            c.Add(new FondBandeau(u.Col[0], u.Col[1]));
            var haut = El(c, "gx-haut");
            haut.Add(new Buste(sel.Nom, u.Col[0], u.Col[1], 190, Teinte(sel)));
            var o = L(haut, MoteurMatch.Ovr(sel, u.RoleDe(sel.Id)).ToString(), "ovr", "gx-ovr", Obc(MoteurMatch.Ovr(sel, u.RoleDe(sel.Id))));
            L(c, ((tit ? T("tac.titulaire") : T("gar.remplacant")) + " · " + u.Name).ToUpperInvariant(), "b-surtitre").style.alignSelf = Align.Center;
            L(c, sel.Nom, "gx-nom");
            var id = El(c, "ligne"); id.style.justifyContent = Justify.Center;
            L(id, Regie.Role(r), "tag", "r-" + r);
            L(id, T("gar.ans", ("n", sel.Age)) + " · " + sel.Nat, "petit").style.marginLeft = 8;
            // portrait court (P11) : caractère, humeur et relation en mots
            var ca = El(c, "ligne", "vs-court");
            VestiaireUi.Archetype(ca, Personnalites.De(sel));
            ca.Add(new Humeur(sel.Mor, 20)); ca[ca.childCount - 1].style.marginLeft = 10;
            L(ca, T(Personnalites.HumeurCle(sel.Mor)), "petit").style.marginLeft = 6;
            L(ca, "· " + T(Personnalites.RelationCle(C.Rel(sel.Id).Conf)), "petit", "mute").style.marginLeft = 6;
            VestiaireUi.Badges(c, C, sel).style.alignSelf = Align.Center;

            var bande = El(c, "gx-bande");
            var etoiles = StarsEst(C, sel);
            Case(bande, T("gar.potentiel"), Etoiles(etoiles), "etoiles");
            CaseC(bande, T("bur.moral"), "gm" + sel.Id, sel.Mor);
            CaseC(bande, T("bur.fraicheur"), "gf" + sel.Id, 100 - sel.Fat);
            Case(bande, T("sai.saisoncol"), $"{sel.Ss.G} {T("gar.b")}  {sel.Ss.As} {T("gar.pd")}", null);

            // profil
            var pr = El(c, "gx-profil");
            var A = sel.A;
            pr.Add(new Radar(new[] { A[Attr.Tir], A[Attr.Aer], A[Attr.Dri], A[Attr.Def], A[Attr.Rot], A[Attr.Lec] }, new[] { NOMS_ATTR[Attr.Tir], NOMS_ATTR[Attr.Aer], NOMS_ATTR[Attr.Dri], NOMS_ATTR[Attr.Def], NOMS_ATTR[Attr.Rot], NOMS_ATTR[Attr.Lec] }, Dessin.Couleur(u.Col[0], Dessin.Club), 300));

            // amélioration
            var am = El(c, "ligne"); am.style.justifyContent = Justify.Center; am.style.marginTop = 14;
            B(am, T("gar.fiche"), () => FicheJoueur.Ouvrir(sel.Id), "btn", "g", "s", "gx-fiche").style.marginRight = 8;
            B(am, T("p11.convoquer"), () => VestiaireUi.Convoquer(sel.Id), "btn", "g", "s", "vs-convoquer").style.marginRight = 12;
            var pips = El(am, "pips");
            for (int k = 0; k < Carriere.UPG_COST.Length; k++) { var pi = El(pips, "pip"); if (k < (sel.Upg ?? 0)) pi.AddToClassList("on"); }
            double cout = C.UpgCost(sel);
            var bu = B(am, cout == 0 ? T("u.gar.upg.max") : T("u.gar.upg", ("c", Carriere.Keur(cout))), () => Ameliorer(C, u, sel), "btn", "s");
            bu.style.marginLeft = 12;
            if (cout == 0 || C.UpgAttente(sel)) bu.SetEnabled(false);
            if (C.UpgAttente(sel)) L(am, T("u.gar.upg.attente", ("s", S.Season + 1)), "tiny").style.marginLeft = 10;

            if (!tit && st.Count > 0)
            {
                var sw = El(c, "gx-swap");
                L(sw, T("gar.entrer"), "tiny");
                var bs = El(sw, "ligne"); bs.style.justifyContent = Justify.Center; bs.style.marginTop = 6;
                foreach (var q in st)
                {
                    int d = DeltaSyn(C, u, sel.Id, q.Id);
                    var b = B(bs, q.Nom, () => SwapIn(C, u, sel.Id, q.Id), "btn", "g", "s");
                    L(b, (d >= 0 ? "+" : "") + d, "gx-delta", d >= 0 ? "good" : "bad");
                    b.style.marginRight = 8;
                }
            }
        }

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

        /* ---------- vue Liste (UI.sqv = list) : un tableau, un clic ouvre la fiche complète ---------- */
        static void Liste(VisualElement ec, Carriere C, Equipe u, List<Joueur> ps)
        {
            var S = C.S;
            var c = El(ec, "carte", "gx-tab");
            var en = El(c, "tr-ligne", "gx-tr");
            (string t, float w)[] cols = { (T("trn.c.joueur"), 0), (T("gar.role"), 150), (T("trn.c.age"), 60), (T("gar.niveau"), 80), (T("gar.potentiel"), 110), (T("bur.moral"), 70), (T("msg.cat.fatigue"), 80), (T("sai.saisoncol"), 150), (T("gar.salaire"), 90), (T("gar.fin"), 60), (T("bur.amelioration"), 190) };
            foreach (var (t, w) in cols) { var l = L(en, t, "tiny"); l.style.marginLeft = 0; l.style.marginRight = 0; l.style.paddingLeft = 0; if (w == 0) { l.style.flexGrow = 1; l.style.flexBasis = 0; } else { l.style.width = w; l.style.flexShrink = 0; } }
            foreach (var p in ps)
            {
                var id = p.Id; var r = u.RoleDe(p.Id) ?? p.Role;
                var b = B(c, "", () => FicheJoueur.Ouvrir(id), "tr-ligne", "gx-tr", "gx-trb");
                var n = El(b, "ligne"); n.style.flexGrow = 1; n.style.flexShrink = 1; n.style.flexBasis = 0; n.style.overflow = Overflow.Hidden;
                n.Add(new Portrait(p.Nom, u.Col[0], u.Col[1], 32, p.Id));
                L(n, p.Nom, "gras").style.marginLeft = 10;
                L(n, p.Nat + (u.Starters.Contains(p.Id) ? " · " + T("gar.titulaire.min") : ""), "tiny", "mute").style.marginLeft = 6;
                Cell(b, 150).Add(L(Regie.Role(r), "tag", "r-" + r));
                L(Cell(b, 60), p.Age.ToString(), "petit");
                Note(Cell(b, 80), MoteurMatch.Ovr(p, u.RoleDe(p.Id))).AddToClassList("mini");
                L(Cell(b, 110), Etoiles(StarsEst(C, p)), "petit", "etoiles");
                L(Cell(b, 70), Math.Round(p.Mor).ToString(), "petit", p.Mor < 40 ? "bad" : "x");
                L(Cell(b, 80), Math.Round(p.Fat).ToString(), "petit", p.Fat > 70 ? "bad" : "x");
                L(Cell(b, 150), T("gar.bpa", ("b", p.Ss.G), ("p", p.Ss.As), ("a", p.Ss.Sv)), "petit");
                L(Cell(b, 90), Carriere.Keur(p.Ct.Sal), "petit");
                L(Cell(b, 60), "S" + p.Ct.End, "petit");
                var up = Cell(b, 190);
                var pips = El(up, "pips"); for (int k = 0; k < Carriere.UPG_COST.Length; k++) { var pi = El(pips, "pip"); if (k < (p.Upg ?? 0)) pi.AddToClassList("on"); }
                double cout = C.UpgCost(p);
                L(up, cout == 0 ? T("trn.max") : C.UpgAttente(p) ? T("sai.saison", ("n", S.Season + 1)) : Carriere.Keur(cout), "tag").style.marginLeft = 8;
            }
            var bt = L(c, T("gar.budget") + " <b><color=" + ((S.Budget ?? 0) >= 0 ? "#2fd17c" : "#ff4d6a") + ">" + Carriere.Keur(S.Budget ?? 0) + "</color></b>. " + T("gar.paliers", ("n", Carriere.UPG_NOTE)), "tiny", "mute");
            bt.enableRichText = true; bt.style.marginTop = 8;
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
            foreach (var g in new[] { "m", "j", "x" })
            {
                L(corps, T("u.grp." + g).ToUpperInvariant(), "b-surtitre").style.marginTop = g == "m" ? 4 : 12;
                for (int k = 0; k < Attr.Nombre; k++)
                {
                    if (Attr.Groupes[k] != g) continue;
                    var e = El(corps, "kv", "attr"); if (cles.Contains(k)) e.AddToClassList("cle");
                    L(e, NOMS_ATTR[k], "attr-n");
                    e.Add(new Barre(sel.A[k] * 5, Dessin.Club));
                    var v = L(e, Math.Round(sel.A[k]).ToString(), "kv-n"); v.style.color = Vc(sel.A[k]);
                }
            }
            L(corps, T("gar.surlignes", ("r", Regie.Role(r))), "tiny", "mute").style.marginTop = 10;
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
            var l = El(c, "ligne"); l.style.marginTop = 10; l.style.flexWrap = Wrap.Wrap;
            foreach (var (a, b) in new[] { (0, 1), (0, 2), (1, 2) })
            {
                if (a >= st.Count || b >= st.Count) continue;
                double ch = st[a].Chem.TryGetValue(st[b].Id, out var x) ? x : 15;
                L(l, $"{st[a].Nom} – {st[b].Nom} : {Math.Round(ch)}", "petit").style.marginRight = 18;
            }
            L(c, T("gar.synergie.d"), "tiny", "mute").style.marginTop = 6;
        }

        static void Staff(VisualElement c, Carriere C)
        {
            var t = Regie.Titre(c, T("onglet.staff"));
            foreach (var r in new[] { "coach", "assistant", "analyst", "psy" })
            {
                var x = C.StaffOf(r);
                var l = El(c, "ligne", "gx-sl");
                L(l, Regie.Staff(r), "mute", "petit").style.flexGrow = 1;
                if (x == null) { L(l, T("gar.vacant"), "mute", "petit"); continue; }
                L(l, x.Name, "petit");
                var n = L(l, x.Skill.ToString(), "ovr", "mini", x.Skill >= 15 ? "o1" : x.Skill >= 10 ? "o2" : "o3"); n.style.marginLeft = 8;
            }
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

        internal static Color Vc(double v) => v > 17 ? new Color32(0x2f, 0xf0, 0xa3, 0xff) : v > 14 ? new Color32(0x86, 0xe2, 0x8f, 0xff) : v > 10 ? new Color32(0xe6, 0xed, 0xf6, 0xff) : v > 5 ? new Color32(0xff, 0xad, 0x5c, 0xff) : new Color32(0xff, 0x64, 0x70, 0xff);
    }
}
