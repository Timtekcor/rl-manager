using System;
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
    /// Fiche joueur complète (playerModal de js/ecrans/fenetres.js) : tiroir à droite de l'écran, ouvert par « Fiche complète »
    /// du Garage et du Recrutement. En-tête (visage, club, rôle, âge, nationalité, potentiel, niveau), chiffres clés,
    /// stats Offensif / Défensif / Mécanique, attributs (en fourchette si le joueur est mal connu), radar, traits, statistiques et actions.
    /// Échap, B, le voile ou « Fermer » la ferment.
    /// </summary>
    public static class FicheJoueur
    {
        /// <summary>Joueur affiché (pour l'autopilote et les captures).</summary>
        public static string Id { get; private set; }

        /// <summary>STATS de js/moteur/joueurs.js : clé, couleur (STC) et poids des attributs.</summary>
        internal static readonly (string k, Color c, (int a, double w)[] poids)[] STATS =
        {
            ("off", new Color32(0xff, 0x8a, 0x1f, 0xff), new[] { (Attr.Tir, 3.0), (Attr.Pas, 2.0), (Attr.Sgf, 2.0), (Attr.Dem, 1.0), (Attr.Com, 1.0) }),
            ("def", new Color32(0x2f, 0x80, 0xff, 0xff), new[] { (Attr.Def, 3.0), (Attr.Rot, 3.0), (Attr.Lec, 2.0), (Attr.Bst, 1.0), (Attr.Cst, 1.0), (Attr.Ada, 1.0) }),
            ("mec", new Color32(0xb0, 0x7c, 0xff, 0xff), new[] { (Attr.Aer, 3.0), (Attr.Dri, 2.0), (Attr.Vit, 2.0), (Attr.Fla, 1.0), (Attr.Kic, 1.0) }),
        };

        /// <summary>Rang dans l'effectif en clair (« 1er de l'effectif »), le total en infobulle du parent.</summary>
        internal static string RangEff(int r, int n, bool exAequo = false) => T(exAequo ? "u.eb.fi.rangeff.eg" : "u.eb.fi.rangeff", ("r", r), ("n", n));

        /// <summary>Rang dans l'effectif, égalités écrites (jury 10 : « ex æquo »).</summary>
        internal static string RangEff(System.Collections.Generic.IEnumerable<double> tous, double v)
        {
            var l = tous.ToList();
            return RangEff(Eb.Rang(l, v), l.Count, Eb.ExAequo(l, v));
        }

        public static void Ouvrir(string id)
        {
            var j = Jeu.I; var C = j.C; var S = C.S; var p = C.Pl(id);
            if (p == null) { Fenetre.Fermer(); return; }
            Id = id;
            var t = p.Team != null ? C.Team(p.Team) : null; bool mine = p.Team == S.User; double k = C.Know(id);
            var u = C.U(); string role = mine ? (u.RoleDe(id) ?? p.Role) : p.Role;
            string c0 = t?.Col[0] ?? "#3b4659", c1 = t?.Col[1] ?? "#8e9bb1";

            var box = Fenetre.Ouvrir(() => Ouvrir(id), "fen-fiche");
            Eb.Tiroir(box); // jury 7 : sous la barre de navigation, voile plus sombre, fondu en bas
            var sv = new ScrollView { verticalScrollerVisibility = ScrollerVisibility.Hidden, horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            sv.AddToClassList("fi-sv"); box.Add(sv);
            // jury 13 : un bloc coupé par le bas du tiroir passe entier sous le pli (pli propre commun)
            Densite.Sur(sv, "fiche");

            // en-tête (mhead)
            if (mine) Eb.Noter(C); // passe 6 : relevé de la semaine (tendances)
            var h = El(sv, "fi-tete", "eb-fi-tete");
            // jury 5 : « Fermer » était posé sur les rayures : elles passent au milieu du bandeau, le bouton reste seul dans son coin
            h.Add(new FondBandeau(c0, c1, .5f));
            // visage (pface) : bouton .fedit vers faceModal, libellé « Visage » au survol ou au focus
            var vi = new Button(() => FenetreVisage.Ouvrir(id)) { text = "", tooltip = T("fen.visage.mod") };
            vi.AddToClassList("fi-visage"); vi.AddToClassList("fedit"); h.Add(vi);
            vi.Add(new Portrait(p.Nom, c0, c1, 92, id, true)); // jury 13 : en-tête plus bas (cadre de 96 px)
            var fl = El(vi, "fedit-b"); var fp = El(fl, "fedit-l"); fp.Add(new Icone("opt", 14)); L(fp, T("fen.visage"));
            var hn = El(h, "col", "fi-id");
            var cl = El(hn, "ligne");
            if (t != null) { cl.Add(new Ecusson(t.Col[0], t.Col[1], t.Short, 24)); L(cl, t.Name, "petit").style.marginLeft = 8; }
            else L(cl, T("fen.libre"), "petit");
            L(hn, p.Nom, "fi-nom");
            var ri = El(hn, "ligne", "fi-ri");
            L(ri, Regie.Role(role), "tag", "r-" + role);
            // jury 9 : « ES (EU) » ici, « ES » au Garage : le même format partout, la région en infobulle
            var ln = L(ri, T("fen.ans", ("n", p.Age)) + " · " + p.Nat, "petit"); ln.style.marginLeft = 8; ln.tooltip = LotC.Region(p.Region);
            // jury 7 : les étoiles sur leur propre ligne (plus de point médian collé), comme dans le Recrutement
            var est = Garage.StarsEst(C, p);
            // jury 13 : bloc Caractère coupé par le pli : les étoiles rejoignent la ligne du rôle (une ligne de moins dans l'en-tête)
            var le = L(ri, est != null ? Garage.Etoiles(est) : "—", "petit", "etoiles", "eb-fi-etoiles"); le.style.marginLeft = 10; le.tooltip = est != null ? T("gar.potentiel") : T("u.eb.rec.pot.inc");
            var nv = El(h, "col", "fi-niv");
            Niveau(nv, C, p, mine ? u.RoleDe(id) : null, mine);
            L(nv, T("fen.niveau"), "t-legende").style.marginTop = 4;
            // jury 6 : la note gagne un contexte : son rang dans l'effectif
            if (mine)
            {
                var ro = u.Roster.Select(C.Pl).Where(x => x != null).ToList();
                // jury 8 : « 1er/3 » sans dire de quoi : « 1er de l'effectif »
                if (ro.Count > 1) L(nv, RangEff(ro.Select(x => (double)MoteurMatch.Ovr(x, u.RoleDe(x.Id))), MoteurMatch.Ovr(p, u.RoleDe(id))), "t-legende").tooltip = T("u.eb.fi.rangeq");
            }
            var fermer = B(h, "✕  " + T("fen.fermer"), Fenetre.Fermer, "btn", "g", "s", "fi-fermer", "eb-fi-fermer");

            var corps = El(sv, "fi-corps");
            // chiffres clés : chacun avec son contexte (tendance, rang dans l'effectif, phrase), jamais « ? » seul
            var kp = El(corps, "ligne", "eb-kpis", "eb-fi-kpis");
            var sv0 = mine ? Eb.Serie(C, id, "v") : null;
            if (k >= 20)
            {
                var (vv, vu) = Eb.Unite(Carriere.Keur(Carriere.Value(p)));
                var kv = Composants.Kpi(kp, vv, T("fen.valeur"), unite: vu,
                    delta: Eb.Ecart(sv0), deltaTexte: Eb.Ecart(sv0) is double dv ? (dv >= 0 ? "+" : "−") + Carriere.Keur(Math.Abs(dv)) : null, serie: sv0 != null && sv0.Count >= 2 ? sv0 : null,
                    note: sv0 == null || sv0.Count < 2 ? (mine ? T("u.eb.fi.valeur.n") : T("u.eb.fi.valeur.est", ("k", Math.Round(k)))) : null);
                kv.tooltip = Carriere.Eur(Carriere.Value(p)) + (mine && (sv0 == null || sv0.Count < 2) ? " · " + T("u.eb.fi.valeur.n.d") : "");
            }
            else Composants.Kpi(kp, "—", T("fen.valeur"), note: T("u.eb.fi.valeur.inc"));
            if (p.Ct != null)
            {
                string rs = null;
                if (t != null) { var sal = t.Roster.Select(C.Pl).Where(x => x?.Ct != null).Select(x => x.Ct.Sal).ToList(); if (sal.Count > 1) rs = T("u.eb.fi.salrang", ("r", Eb.RangDe(sal, p.Ct.Sal))); }
                var (sv1, su) = Eb.Unite(Carriere.Keur(p.Ct.Sal));
                // jury 7 : un seul contexte d'une ligne par carte ; le rang du salaire passe en infobulle
                // jury 15 (n° 7) : « SALAIRE MENSU… » : le titre court du Garage (« Salaire »), le mois passe dans l'unité (« k€/mois »)
                Composants.Kpi(kp, sv1, T("gar.salaire"), unite: T("u.mc.parmois", ("s", su)), note: T("u.eb.fi.fin2", ("s", p.Ct.End))).tooltip = Carriere.Eur(p.Ct.Sal) + (rs != null ? " · " + rs : "");
            }
            else Composants.Kpi(kp, "—", T("gar.salaire"), note: T("fen.sanscontrat"));
            if (mine)
            {
                var sm = Eb.Serie(C, id, "m");
                Composants.Kpi(kp, Math.Round(p.Mor).ToString(), T("fen.moral"), unite: "/100", delta: Eb.Ecart(sm), deltaTexte: Eb.Ecart(sm) is double dm ? (dm >= 0 ? "+" : "−") + Math.Abs(Math.Round(dm)) : null,
                    serie: sm.Count >= 2 ? sm : null, note: sm.Count < 2 ? T(Personnalites.HumeurCle(p.Mor)) : null);
                var sf = Eb.Serie(C, id, "f");
                Composants.Kpi(kp, Math.Round(100 - p.Fat).ToString(), T("fen.fraicheur"), unite: "%", delta: Eb.Ecart(sf), deltaTexte: Eb.Ecart(sf) is double df ? (df >= 0 ? "+" : "−") + Math.Abs(Math.Round(df)) : null,
                    serie: sf.Count >= 2 ? sf : null,
                    note: sf.Count < 2 && u.Roster.Count > 1 ? RangEff(u.Roster.Select(C.Pl).Where(x => x != null).Select(x => 100 - x.Fat), 100 - p.Fat) : null);
            }
            else Composants.Kpi(kp, Math.Round(k).ToString(), T("fen.connaissance"), unite: "%", note: T(k < 30 ? "rec.k.mal" : k < 70 ? "rec.k.assez" : "rec.k.bien"));

            // stats (statsHtml)
            var st = El(corps, "carte", "fi-st");
            // jury 12 : la citation du caractère passait sous le pli : le prochain palier monte sur la ligne du titre (une ligne de moins)
            var sth = El(st, "ligne", "eb-fi-sth"); sth.style.marginBottom = 8; sth.style.alignItems = Align.Center;
            L(sth, T("fen.stats").ToUpperInvariant(), "t-surtitre");
            if (mine)
            {
                Sp(sth);
                double up0 = C.UpgCost(p);
                var pl = L(sth, up0 > 0 ? T("u.eb.fi.palier.court", ("n", Carriere.UPG_NOTE), ("c", Carriere.Keur(up0))) : T("fen.palier.max"), "t-legende", "mute");
                pl.tooltip = up0 > 0 ? T("fen.palier", ("c", Carriere.Keur(up0)), ("n", Carriere.UPG_NOTE)) : null;
            }
            var v3 = !mine && k < 40 ? null : Stats3(p, mine ? u.RoleDe(id) : null);
            for (int i = 0; i < STATS.Length; i++)
            {
                var l = El(st, "ligne", "fi-st3");
                var sn = L(l, T("u.st3." + STATS[i].k), "fi-st3-n");
                // entraînement individuel en cours sur cette stat : temps restant (statsHtml du navigateur)
                var e = mine ? C.TrnOf(p) : null;
                if (e != null && e.Value.k == STATS[i].k) { var tg = L(l, Composants.Tab(Typo(Entrainement.Reste(C, e.Value))), "tag"); tg.tooltip = T("trn.encours"); tg.style.marginRight = 8; } // passe 32 : chiffres du badge en Barlow (Tab → Chiffres)
                var b = new Barre(v3 != null ? v3[i] : 0, STATS[i].c); b.AddToClassList("fi-st3-b"); l.Add(b);
                var lv3 = L(l, v3 != null ? v3[i].ToString() : "—", "fi-st3-v"); if (v3 == null) lv3.tooltip = T("u.eb.fi.attr.inc");
            }

            // jury 8 : STATS était coupée en bas du tiroir : elle passe au-dessus du caractère (P11) : en mots ; pour nos joueurs,
            // humeur, relation, promesse, souvenirs et « Convoquer »
            VestiaireUi.BlocFiche(corps, C, p, mine, k);

            // comparaison au poste : le joueur face à la moyenne des titulaires du monde qui jouent son rôle
            if (v3 != null)
            {
                var (moy, movr, nb) = Eb.MoyennePoste(C, role);
                var cp = El(corps, "carte", "eb-fi-cmp");
                Composants.Section(cp, T("u.eb.fi.poste", ("r", Regie.Role(role))));
                if (moy == null) Composants.EtatVide(cp, "info", T("u.eb.fi.poste.vide"));
                else
                {
                    var leg = El(cp, "ligne", "eb-cmp-leg");
                    L(leg, p.Nom, "t-legende", "t-fort"); Sp(leg); L(leg, T("u.eb.fi.poste.moy", ("n", nb)), "t-legende");
                    int o = MoteurMatch.Ovr(p, mine ? u.RoleDe(id) : null);
                    int gagne = 0;
                    if (!(mine || Unc(C, id) == 0)) o = -1;
                    if (o >= 0) { Composants.BarreComparaison(cp, T("fen.niveau"), o, movr, o.ToString(), movr.ToString(), true, Composants.CouleurClub(p.Team), null); if (o > movr) gagne++; }
                    for (int i = 0; i < STATS.Length; i++)
                    {
                        Composants.BarreComparaison(cp, T("u.st3." + STATS[i].k), v3[i], moy[i], v3[i].ToString(), moy[i].ToString(), true, STATS[i].c, null);
                        if (v3[i] > moy[i]) gagne++;
                    }
                    L(cp, T("u.eb.fi.poste.bilan", ("n", gagne), ("m", STATS.Length + (o >= 0 ? 1 : 0))), "t-legende").style.marginTop = 6;
                }
            }

            // attributs et radar
            var g = El(corps, "ligne-haut", "fi-grille");
            var at = El(g, "ligne-haut", "fi-attrs");
            foreach (var gr in new[] { "m", "j", "x" })
            {
                var c = El(at, "col", "fi-col");
                L(c, T("u.grp." + gr) + " · " + T("u.eb.sur20"), "fi-gr");
                for (int a = 0; a < Attr.Nombre; a++)
                {
                    if (Attr.Groupes[a] != gr) continue;
                    var l = El(c, "ligne", "fi-l");
                    L(l, T("u.attr." + Attr.Cles[a]), "fi-l-n");
                    if (k < 10) { L(l, "—", "fi-l-v", "mute").tooltip = T("u.eb.fi.attr.inc"); continue; }
                    var (sv1, lo, hi) = ShownA(C, p, a);
                    var x = L(l, lo != null ? lo + "–" + hi : sv1.ToString(), "fi-l-v"); x.style.color = Garage.Vc(sv1);
                    // passe 6 : une barre fine sous chaque attribut (lecture d'un coup d'œil, comme les fiches de référence)
                    var ba = El(c, "eb-fi-ab"); var bi = El(ba, "eb-fi-ab-i"); Eb.Remplir(bi, sv1 * 5f); bi.style.backgroundColor = Garage.Vc(sv1);
                }
            }
            var rd = El(g, "col", "fi-radar");
            rd.Add(new Radar(ProfVals(C, p), Enumerable.Range(0, 6).Select(i => T("u.prof." + i)).ToArray(), t != null && t.Id == S.User ? new Color32(0xff, 0x8a, 0x1f, 0xff) : new Color32(0x2f, 0x80, 0xff, 0xff), 220));

            // traits et statistiques
            var bas = El(corps, "ligne-haut", "fi-bas");
            var tr = El(bas, "col", "fi-moitie");
            L(tr, T("fen.traits").ToUpperInvariant(), "t-surtitre").style.marginBottom = 6;
            var tl = El(tr, "ligne"); tl.style.flexWrap = Wrap.Wrap;
            if (k < 40) L(tl, T("fen.traits.inconnus"), "mute", "petit");
            else if (p.Traits.Count == 0) L(tl, T("fen.traits.aucun"), "mute", "petit");
            else foreach (var x in p.Traits) { var e = L(tl, x, "tag"); e.style.marginRight = 6; e.style.marginBottom = 6; }
            var sa = El(bas, "col", "fi-moitie");
            L(sa, T("fen.statistiques").ToUpperInvariant(), "t-surtitre").style.marginBottom = 6;
            L(sa, T("u.fi.bilan", ("gp", p.Ss.Gp), ("g", p.Ss.G), ("gm", Ceremonie.ParManche(p.Ss.G, p.Ss.Gp)), ("as", p.Ss.As), ("sv", p.Ss.Sv), ("mvp", p.Ss.Mvp), ("cg", p.Car.G), ("ct", p.Car.T)), "petit", "mute", "fi-texte");

            // actions
            var ac = El(corps, "ligne", "fi-actions");
            if (mine)
            {
                B(ac, T("fen.prolonger"), () => Negocier(id, true), "btn");
                B(ac, T("fen.liberer", ("c", Carriere.Keur(Carriere.CoutLiberation(p)))), () => Liberer(id), "btn", "g");
            }
            else
            {
                B(ac, p.Team != null ? T("fen.offre", ("c", Carriere.Keur(Carriere.Value(p)))) : T("fen.proposer"), () => Negocier(id, false), "btn");
                B(ac, S.Watch.Contains(id) ? T("fen.observer.non") : T("fen.observer"), () => Observer(id), "btn", "g");
            }
            foreach (var b in ac.Children()) Eb.Fixe(b);
            Profondeur.Poser(box, 3); // jury 6 : ombre sur le bord du tiroir
            box.schedule.Execute(() => fermer.Focus()).StartingIn(40);
        }


        /// <summary>obHtml : note exacte pour nos joueurs, fourchette (shownOvr) pour les autres.</summary>
        static void Niveau(VisualElement parent, Carriere C, Joueur p, string role, bool mine)
        {
            if (mine) { Composants.PastilleNote(parent, MoteurMatch.Ovr(p, role), true); return; }
            int o = MoteurMatch.Ovr(p), un = Unc(C, p.Id) * 3;
            if (un == 0) { Composants.PastilleNote(parent, o, true); return; }
            int c = (int)Outils.RoundJs(o + p.Nz[0] * un * .5), h = (int)Outils.RoundJs(un / 2.0);
            int lo = (int)Outils.Clamp(c - h, 20, 99), hi = (int)Outils.Clamp(c + h, 20, 99);
            L(parent, Recrutement.TexteNiveau(lo, hi), "ovr", "o4", "rx-fourchette", "eb-rx-badge").tooltip = Recrutement.BulleNiveau(lo, hi); // jury 7 : « ≥ 91 » plutôt que « 91–99 »
        }

        static int Unc(Carriere C, string pid) => (int)Outils.RoundJs((100 - C.Know(pid)) / 100 * 9);

        /// <summary>shownA (js/carriere/donnees.js) : valeur affichée d'un attribut, en fourchette selon la connaissance.</summary>
        static (int v, int? lo, int? hi) ShownA(Carriere C, Joueur p, int i)
        {
            int u = Unc(C, p.Id);
            if (u == 0) return ((int)Outils.RoundJs(p.A[i]), null, null);
            double c = Outils.Clamp(p.A[i] + p.Nz[i] * u * .5, 1, 20);
            return ((int)Outils.RoundJs(c), (int)Outils.RoundJs(Outils.Clamp(c - u / 2.0, 1, 20)), (int)Outils.RoundJs(Outils.Clamp(c + u / 2.0, 1, 20)));
        }

        /// <summary>profVals (js/ecrans/base.js) : les six axes du radar.</summary>
        internal static double[] ProfVals(Carriere C, Joueur p)
        {
            bool inconnu = C.Know(p.Id) < 10;
            double G(int a) => inconnu ? 10 : ShownA(C, p, a).v;
            double Moy(params int[] a) => a.Sum(G) / a.Length;
            return new[] { Moy(Attr.Dri, Attr.Fla, Attr.Vit), G(Attr.Aer), G(Attr.Tir), Moy(Attr.Def, Attr.Rot), Moy(Attr.Pas, Attr.Lec, Attr.Com), Moy(Attr.Sgf, Attr.Cst, Attr.Ada) };
        }

        /// <summary>stats3 (js/moteur/joueurs.js) : Offensif, Défensif, Mécanique sur 99, recalés sur la note du joueur. Affichage seulement.</summary>
        internal static int[] Stats3(Joueur p, string role) => Carriere.Stats3(p, role);

        /* ---------- actions (neg, releaseP, watch) ---------- */
        static void Negocier(string id, bool renew)
        {
            Fenetre.Fermer();
            Recrutement.Negocier(id, renew);
            Jeu.I.Afficher(new Recrutement(), false);
        }

        static void Liberer(string id)
        {
            var j = Jeu.I; var C = j.C; var p = C.Pl(id); var u = C.U();
            if (u.Roster.Count <= 3) { j.Toast(T("gar.min3")); return; }
            if (!Carriere.IsImport(p, u) && C.NbLocaux(u, id) < Carriere.LOCAUX_MIN) { j.Toast(T("gar.regle.lib", ("n", Carriere.LOCAUX_MIN), ("j", p.Nom))); return; }
            C.LibererJoueur(p); if (Garage.Sel == id) Garage.Sel = null;
            j.Sauver(); j.Afficher(j.Courant, false); j.Toast(T("gar.libere", ("j", p.Nom)));
        }

        static void Observer(string id)
        {
            var j = Jeu.I; var S = j.C.S;
            if (S.Watch.Contains(id)) S.Watch.Remove(id);
            else if (S.Watch.Count >= 8) { j.Toast(T("rec.max8")); return; }
            else S.Watch.Add(id);
            j.Sauver(); j.Afficher(j.Courant, false); Ouvrir(id);
        }
    }
}
