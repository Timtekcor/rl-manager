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
    /// <summary>Mercato : recherche, joueurs suivis, réseau de recruteurs et contrats (vRec, vCtr, negModal du navigateur).</summary>
    public sealed class Recrutement : Ecran
    {
        /// <summary>Vue (UI.rv), joueur sélectionné (UI.rSel) et filtres (UI.f), gardés d'une visite à l'autre.</summary>
        public static string Vue = "recherche", Sel;
        public static string FQ = "", FReg = "", FRole = "", FTri = "ovr";
        public static int FAge = 30;
        public static bool FLibres, FConnus;

        /// <summary>Négociation à ouvrir dès que l'écran est construit (fenêtre de MercatoUi, P13) : joueur (« * » : le joueur choisi), prolongation.</summary>
        static string negId; static bool negRenew;
        /// <summary>Ouvre la négociation avec le premier joueur de la liste (captures d'écran).</summary>
        public static void NegocierPremier() { negId = "*"; negRenew = false; }
        /// <summary>Ouvre la négociation (ou la prolongation) d'un joueur, depuis la fiche complète : la fenêtre s'ouvre sur le Recrutement.</summary>
        public static void Negocier(string id, bool renew)
        {
            negId = id; negRenew = renew;
            if (renew) Vue = "contrats"; else { if (Vue != "recherche" && Vue != "suivis") Vue = "recherche"; Sel = id; }
        }

        VisualElement zoneTable, zoneApercu;
        Label sousTitre;

        public override VisualElement Construire()
        {
            var j = Jeu.I; var C = j.C; var S = C.S; var u = C.U();
            var racine = El("col", "bureau");
            racine.focusable = true;
            Regie.Entete(racine, C, u, "rec");
            var ec = new ScrollView { verticalScrollerVisibility = ScrollerVisibility.Hidden, horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            ec.AddToClassList("ecran"); racine.Add(ec);

            var ph = El(ec, "ligne"); ph.style.marginBottom = 14;
            var pt = El(ph, "col"); pt.style.flexGrow = 1; pt.style.flexShrink = 1;
            L(pt, T(Vue == "contrats" ? "onglet.ctr" : "onglet.rec"), "titre");
            sousTitre = L(pt, "", "mute", "petit");
            // P13 : état de la fenêtre de transferts (compte à rebours jusqu'à la clôture)
            MercatoUi.Decompte(pt, C).style.alignSelf = Align.FlexStart;
            // « Contrats » n'est plus qu'au sous-onglet de la rubrique (il était aussi ici, en double) ; sur Contrats, pas de vues du recrutement
            var seg = El(ph, "seg", "mc-vues");
            if (Vue == "contrats") seg.style.display = DisplayStyle.None;
            int nr = C.RumeursMercato().Count;
            foreach (var (k, n) in new[] { ("recherche", T("rec.v.recherche")), ("suivis", T("rec.v.suivis", ("n", S.Watch.Count))), ("reseau", T("rec.v.reseau")),
                ("rumeurs", T("u.mc.v.rumeurs") + (nr > 0 ? " (" + nr + ")" : "")), ("journal", T("u.mc.v.journal")) })
            {
                var b = B(seg, n, () => { Vue = k; negId = null; j.Afficher(new Recrutement(), false); }, "seg-b");
                if (Vue == k) b.AddToClassList("on");
            }

            if (Vue == "reseau") { sousTitre.text = T("rec.vosrec"); Reseau(ec, C, u); }
            else if (Vue == "contrats") Contrats(ec, C, u);
            else if (Vue == "rumeurs") { sousTitre.text = T("u.mc.rum.d"); MercatoUi.Rumeurs(ec, C, () => j.Afficher(new Recrutement(), false)); }
            else if (Vue == "journal") { sousTitre.text = T("u.mc.j.d"); MercatoUi.Journal(ec, C, () => j.Afficher(new Recrutement(), false)); }
            else
            {
                var rx = El(ec, "ligne-haut");
                var gauche = El(rx, "carte", "rx-g");
                if (Vue == "recherche") Filtres(gauche);
                zoneTable = El(gauche, "col");
                zoneApercu = El(rx, "col", "rx-d");
                Remplir();
                // haut/bas (flèches ou croix) quand la page a le focus : joueur précédent/suivant ; gauche/droite : vers les boutons
                NavManette.Liste(racine, d =>
                {
                    var l = Liste(C).Select(p => p.Id).ToList(); if (l.Count == 0) return false;
                    int i = l.IndexOf(Sel);
                    var n = l[Math.Max(0, Math.Min(l.Count - 1, (i < 0 ? 0 : i) + d))];
                    if (n == Sel) return false;
                    Sel = n; Remplir(); return true;
                });
            }
            racine.schedule.Execute(() => { if (!Fenetre.Ouverte) racine.Focus(); }).StartingIn(30);
            // négociation demandée (fiche complète, captures) : la fenêtre s'ouvre sur l'écran
            if (negId != null)
            {
                string id = negId == "*" ? Sel : negId; bool renew = negRenew; negId = null;
                if (id != null) racine.schedule.Execute(() => MercatoUi.Ouvrir(id, renew)).StartingIn(40);
            }
            Regie.Cascade(racine);
            return racine;
        }

        /* ---------- recherche et suivis ---------- */
        static List<Joueur> Filtrer(Carriere C)
        {
            var S = C.S; string q = (FQ ?? "").ToLowerInvariant();
            var ps = S.Players.Valeurs().Where(p => p.Team != S.User && (FReg == "" || p.Region == FReg) && (FRole == "" || p.Role == FRole) && p.Age <= FAge
                && (!FLibres || p.Team == null) && (!FConnus || C.Know(p.Id) >= 30) && (q == "" || p.Nom.ToLowerInvariant().Contains(q))).ToList();
            Func<Joueur, Joueur, double> cmp =
                FTri == "age" ? (a, b) => a.Age - b.Age :
                FTri == "know" ? (a, b) => C.Know(b.Id) - C.Know(a.Id) :
                FTri == "val" ? (a, b) => Carriere.Value(a) - Carriere.Value(b) :
                (Func<Joueur, Joueur, double>)((a, b) => (MoteurMatch.Ovr(b) + b.Nz[0] * Unc(C, b.Id) * 1.5) - (MoteurMatch.Ovr(a) + a.Nz[0] * Unc(C, a.Id) * 1.5));
            return TriJs.Trier(ps, cmp);
        }

        static List<Joueur> Liste(Carriere C) => Vue == "suivis" ? C.S.Watch.Select(C.Pl).Where(p => p != null).ToList() : Filtrer(C).Take(60).ToList();

        void Remplir()
        {
            var C = Jeu.I.C; var S = C.S;
            var tous = Vue == "recherche" ? Filtrer(C) : null;
            var ps = Vue == "suivis" ? Liste(C) : tous.Take(60).ToList();
            if (Sel == null || C.Pl(Sel) == null || C.Pl(Sel).Team == S.User) Sel = ps.FirstOrDefault()?.Id;
            sousTitre.text = Vue == "recherche" ? T("rec.njoueurs", ("n", tous.Count)) + " · " + T("rec.fleches") + " " + T("rec.fourchettes") : T("rec.nsuivis", ("n", S.Watch.Count));

            zoneTable.Clear();
            var en = El(zoneTable, "rx-l", "rx-en");
            Col(en, T("trn.c.joueur"), 0, true); Col(en, T("trn.c.age"), 50); Col(en, T("gar.role"), 120); Col(en, T("sai.equipe"), 190);
            Col(en, T("gar.niveau"), 80); Col(en, T("rec.pot"), 96); Col(en, T("rec.connu"), 70); Col(en, T("rec.valeur"), 90);
            var sv = new ScrollView { verticalScrollerVisibility = ScrollerVisibility.Hidden }; sv.AddToClassList("rx-t"); zoneTable.Add(sv);
            foreach (var p in ps) Ligne(sv, C, p);
            if (ps.Count == 0) L(sv, Vue == "suivis" ? T("rec.aucunsuivi.d") : T("rec.aucunfiltre"), "petit", "mute").style.paddingTop = 12;

            zoneApercu.Clear();
            Apercu(zoneApercu, C, Sel != null ? C.Pl(Sel) : null);
        }

        static Label Col(VisualElement l, string t, float w, bool flex = false)
        {
            var c = L(l, t, "tiny"); if (flex) c.style.flexGrow = 1; else { c.style.width = w; c.style.flexShrink = 0; }
            return c;
        }

        void Ligne(VisualElement sv, Carriere C, Joueur p)
        {
            var S = C.S; var t = p.Team != null ? C.Team(p.Team) : null;
            var b = B(sv, "", () => { Sel = p.Id; Remplir(); }, "rx-l", "gx-l");
            if (p.Id == Sel) b.AddToClassList("on");
            var n = El(b, "ligne"); n.style.flexGrow = 1; n.style.flexShrink = 1; n.style.overflow = Overflow.Hidden;
            n.Add(new Portrait(p.Nom, t?.Col[0] ?? "#3b4659", t?.Col[1] ?? "#8e9bb1", 32, p.Id));
            var nn = El(n, "col"); nn.style.marginLeft = 10;
            var ln = El(nn, "ligne");
            L(ln, p.Nom, "gras");
            L(ln, p.Nat, "tiny").style.marginLeft = 6;
            if (Vue != "suivis" && S.Watch.Contains(p.Id)) L(ln, T("rec.suivi"), "tag").style.marginLeft = 6;
            var a = L(b, p.Age.ToString(), "petit"); a.style.width = 50;
            var rc = El(b, "ligne"); rc.style.width = 120; RoleTag(rc, p.Role);
            var tc = El(b, "ligne"); tc.style.width = 190;
            if (t != null) { tc.Add(new Ecusson(t.Col[0], t.Col[1], t.Short, 18)); L(tc, t.Name, "petit").style.marginLeft = 6; }
            else L(tc, T("rec.libre"), "petit", "good");
            var oc = El(b, "ligne"); oc.style.width = 80; Niveau(oc, C, p, true);
            // jury 4 : plus de colonnes de « ? » et de « 0 % » : un état explicite (« — » en gris, « Non observé »), et la
            // connaissance en mini-jauge à côté de son pourcentage
            double kn = C.Know(p.Id);
            var st = StarsEst(C, p);
            var et = L(b, st == null ? "—" : Etoiles(st), "rx-et"); et.style.width = 96; if (st == null) et.AddToClassList("rx-inconnu");
            var kc = El(b, "ligne", "rx-k"); kc.style.width = 70;
            if (kn < 1) L(kc, T("u.rec.nonobs"), "tiny", "rx-inconnu");
            else { var jb = new Barre(kn, Dessin.Bleu); jb.AddToClassList("rx-k-b"); kc.Add(jb); L(kc, Math.Round(kn) + " %", "tiny").style.marginLeft = 6; }
            var v = L(b, kn >= 20 ? Carriere.Keur(Carriere.Value(p)) : "—", "petit"); v.style.width = 90; if (kn < 20) v.AddToClassList("rx-inconnu");
        }

        void Filtres(VisualElement c)
        {
            var j = Jeu.I;
            var f = El(c, "ligne", "rx-f");
            var q = new TextField { value = FQ }; q.AddToClassList("rx-q"); q.textEdition.placeholder = T("rec.pseudo"); q.textEdition.hidePlaceholderOnFocus = true;
            q.RegisterValueChangedCallback(e => { FQ = e.newValue; Remplir(); });
            f.Add(q);
            Choix(f, new[] { "" }.Concat(Carriere.REG.Select(r => r.Cle)).ToList(), new[] { T("rec.toutesreg") }.Concat(Carriere.REG.Select(r => r.Cle)).ToList(), FReg, v => FReg = v, 170);
            Choix(f, new[] { "" }.Concat(Regie.ROLES.Keys).ToList(), new[] { T("rec.tousroles") }.Concat(Regie.ROLES.Values).ToList(), FRole, v => FRole = v, 190);
            var ages = new[] { 17, 19, 21, 23, 25, 30 };
            Choix(f, ages.Select(x => x.ToString()).ToList(), ages.Select(x => T("rec.agele", ("n", x))).ToList(), FAge.ToString(), v => FAge = int.Parse(v), 135);
            var tris = new[] { "ovr", "know", "age", "val" };
            Choix(f, tris.ToList(), tris.Select(x => T("rec.tri." + x)).ToList(), FTri, v => FTri = v, 220);
            var f2 = El(c, "ligne", "rx-f");
            Bascule(f2, T("rec.libres"), FLibres, v => FLibres = v);
            Bascule(f2, T("rec.bienconnus"), FConnus, v => FConnus = v);
        }

        void Choix(VisualElement f, List<string> cles, List<string> noms, string cur, Action<string> fixer, float w)
        {
            var dd = new DropdownField(noms, Math.Max(0, cles.IndexOf(cur))); dd.AddToClassList("tr-focus"); dd.style.width = w; dd.style.marginRight = 8;
            dd.RegisterValueChangedCallback(e => { fixer(cles[noms.IndexOf(e.newValue)]); Remplir(); });
            f.Add(dd);
        }

        void Bascule(VisualElement f, string texte, bool on, Action<bool> fixer)
        {
            var b = B(f, (on ? "✓ " : "") + texte, null, "btn", "g", "s", "rx-b");
            if (on) b.AddToClassList("on");
            b.clicked += () => { bool v = !b.ClassListContains("on"); fixer(v); b.EnableInClassList("on", v); b.text = (v ? "✓ " : "") + texte; Remplir(); };
        }

        void Apercu(VisualElement d, Carriere C, Joueur p)
        {
            var S = C.S;
            var c = El(d, "carte", "rx-ap");
            if (p == null) { c.AddToClassList("vide"); L(c, T("rec.selection"), "mute"); return; }
            var t = p.Team != null ? C.Team(p.Team) : null; double k = C.Know(p.Id); bool suivi = S.Watch.Contains(p.Id);
            c.Add(new FondBandeau(t?.Col[0] ?? "#3b4659", t?.Col[1] ?? "#8e9bb1"));
            var h = El(c, "ligne", "rx-h");
            // le visage du joueur, comme dans la liste (la silhouette « ZE » ne disait pas qui c'était)
            h.Add(new Portrait(p.Nom, t?.Col[0] ?? "#3b4659", t?.Col[1] ?? "#8e9bb1", 110, p.Id));
            var hn = El(h, "col"); hn.style.flexGrow = 1; hn.style.flexShrink = 1; hn.style.marginLeft = 12;
            var cl = El(hn, "ligne");
            if (t != null) { cl.Add(new Ecusson(t.Col[0], t.Col[1], t.Short, 20)); L(cl, t.Name, "petit").style.marginLeft = 6; }
            else L(cl, T("rec.libre"), "petit", "good");
            L(hn, p.Nom, "titre-2");
            var r = El(hn, "ligne"); RoleTag(r, p.Role); L(r, T("gar.ans", ("n", p.Age)) + " · " + p.Nat, "petit").style.marginLeft = 8;
            var nv = El(h, "col"); Niveau(nv, C, p, false);
            // passe AAA 3 : les actions sous l'identité du joueur, avant le détail (en bas du panneau, « Fiche complète » sortait de l'écran) ;
            // les boutons passent à la ligne entiers plutôt que de couper leur texte (« Suivr/e ») dans une colonne étroite
            var act = El(c, "ligne", "rx-act"); act.style.marginTop = 0; act.style.flexWrap = Wrap.Wrap;
            bool enCours = C.NegoDe(p.Id) is Negociation ng && !ng.Prolong;
            B(act, enCours ? T("u.mc.reprise") : p.Team != null ? T("rec.offre") : T("rec.contrat"), () => MercatoUi.Ouvrir(p.Id, false), "go", "s");
            B(act, suivi ? T("rec.nesuivre") : T("rec.suivre"), () =>
            {
                if (S.Watch.Contains(p.Id)) S.Watch.Remove(p.Id);
                else if (S.Watch.Count >= 8) { Jeu.I.Toast(T("rec.max8")); return; }
                else S.Watch.Add(p.Id);
                Jeu.I.Sauver(); Jeu.I.Afficher(new Recrutement(), false);
            }, "btn", "g").style.marginLeft = 8;
            B(act, T("gar.fiche"), () => FicheJoueur.Ouvrir(p.Id), "btn", "g").style.marginLeft = 8;
            foreach (var b in act.Children()) { b.style.flexShrink = 0; b.style.whiteSpace = WhiteSpace.NoWrap; b.style.marginTop = 8; }

            FourchetteVue(c, C, p);
            // radar d'attributs (le profil de la fiche) dès que les recruteurs le connaissent assez pour qu'il ait un sens
            if (k >= 40)
            {
                var rd = El(c, "ligne", "rx-radar");
                rd.Add(new Radar(FicheJoueur.ProfVals(C, p), Enumerable.Range(0, 6).Select(i => T("u.prof." + i)).ToArray(), Dessin.Bleu, 190));
            }
            else L(c, T("u.rec.radar.inconnu"), "tiny", "mute", "rx-radar-v");
            var stt = El(c, "ligne", "rx-stats");
            var stE = StarsEst(C, p);
            foreach (var (n, v, cls) in new[] { (T("gar.potentiel"), stE == null ? "—" : Etoiles(stE), stE == null ? "rx-inconnu" : "etoiles"),
                (T("rec.connaissance"), k < 1 ? T("u.rec.nonobs") : Math.Round(k) + " %", k < 1 ? "rx-inconnu-t" : ""),
                (T("rec.valeur"), k >= 20 ? Carriere.Keur(Carriere.Value(p)) : "—", k >= 20 ? "" : "rx-inconnu") })
            {
                var s = El(stt, "col", "rx-s");
                var lv = L(s, v, "gx-v"); if (cls != "") lv.AddToClassList(cls);
                L(s, n, "tiny");
            }
            L(c, T("rec.connrec"), "tiny").style.marginTop = 14;
            c.Add(new Barre(k, Dessin.Bleu));
            L(c, T(k < 30 ? "rec.k.mal" : k < 70 ? "rec.k.assez" : "rec.k.bien"), "tiny", "mute").style.marginTop = 4;

            // P13 : l'agent du joueur, sa clause libératoire, les rumeurs à son sujet
            var ag = C.AgentDe(p.Id);
            var mz = El(c, "col", "mc-ap");
            var al = El(mz, "ligne");
            Cle(al, T("u.mc.agent").ToUpperInvariant());
            if (ag != null)
            {
                L(al, ag.Nom, "petit", "gras");
                var st = L(al, T("p13.style." + ag.Style), "tag", "mc-style", "s-" + ag.Style); st.style.marginLeft = 8; st.tooltip = T("p13.style." + ag.Style + ".d");
            }
            else L(al, T("p13.agent.aucun"), "petit");
            if (p.Team != null)
            {
                var lc = El(mz, "ligne"); lc.style.marginTop = 4;
                Cle(lc, T("u.mc.clauselib").ToUpperInvariant());
                var cv = C.ClauseDe(p);
                L(lc, k < 20 ? "?" : cv != null ? Carriere.Eur(cv.Value) : T("fen.neg.aucune"), "petit");
            }
            foreach (var ru in C.RumeursSurJoueur(p.Id).Take(2)) MercatoUi.LigneRumeur(mz, C, ru, true);

        }

        /// <summary>Libellé d'une ligne clé / valeur : au moins 110 px, jamais coupé (« CLAUSE LIBÉRATOIRE » en faisait 122).</summary>
        static void Cle(VisualElement l, string t)
        {
            var k = L(l, t, "tiny"); k.style.minWidth = 110; k.style.flexShrink = 0; k.style.whiteSpace = WhiteSpace.NoWrap; k.style.marginRight = 10;
        }

        /* ---------- réseau ---------- */
        static void Reseau(VisualElement ec, Carriere C, Equipe u)
        {
            var S = C.S; var j = Jeu.I;
            var g = El(ec, "ligne-haut");
            var r = El(g, "carte", "rx-res"); r.style.marginRight = 16;
            var tr = Regie.Titre(r, T("rec.reseau")); L(tr, T("rec.nrec", ("n", u.Staff.Scouts.Count)), "tiny");
            foreach (var s in u.Staff.Scouts.Select(id => S.Staff.Ou(id)).Where(s => s != null))
            {
                var l = El(r, "ligne", "tr-ligne");
                l.Add(new Portrait(s.Name, "#2f80ff", "#8fb8ff", 40, s.Id));
                var n = El(l, "col"); n.style.flexGrow = 1; n.style.marginLeft = 10;
                L(n, s.Name, "gras"); L(n, T("rec.jugement", ("n", s.Judge)), "tiny");
                var cles = Carriere.REG.Select(x => x.Cle).ToList(); var noms = Carriere.REG.Select(x => x.Nom).ToList();
                var dd = new DropdownField(noms, Math.Max(0, cles.IndexOf(s.Reg))); dd.AddToClassList("tr-focus"); dd.style.width = 220;
                dd.tooltip = T("rec.regionde", ("j", s.Name));
                var sc = s; dd.RegisterValueChangedCallback(e => { sc.Reg = cles[noms.IndexOf(e.newValue)]; j.Sauver(); });
                l.Add(dd);
            }
            if (u.Staff.Scouts.Count == 0) L(r, T("rec.aucunrec"), "petit", "mute");
            L(r, T("rec.reseau.d"), "tiny", "mute").style.marginTop = 12;

            var w = El(g, "carte", "rx-res");
            var tw = Regie.Titre(w, T("rec.suivis")); L(tw, S.Watch.Count + "/8", "tiny");
            foreach (var p in S.Watch.Select(C.Pl).Where(p => p != null).ToList())
            {
                var l = El(w, "ligne", "tr-ligne");
                var t = p.Team != null ? C.Team(p.Team) : null;
                l.Add(new Portrait(p.Nom, t?.Col[0] ?? "#3b4659", t?.Col[1] ?? "#8e9bb1", 34, p.Id));
                var n = El(l, "col"); n.style.flexGrow = 1; n.style.marginLeft = 10; n.style.marginRight = 12;
                L(n, p.Nom, "gras"); n.Add(new Barre(C.Know(p.Id), Dessin.Bleu));
                var id = p.Id;
                B(l, T("rec.retirer"), () => { S.Watch.Remove(id); j.Sauver(); j.Afficher(new Recrutement(), false); }, "btn", "g", "s");
            }
            if (S.Watch.Count == 0) L(w, T("rec.aucunsuivi"), "petit", "mute");
        }

        /* ---------- contrats (vCtr) ---------- */
        void Contrats(VisualElement ec, Carriere C, Equipe u)
        {
            var S = C.S; var j = Jeu.I;
            var ps = u.Roster.Select(C.Pl).OrderBy(p => p.Ct.End).ThenByDescending(p => p.Ct.Sal).ToList();
            sousTitre.text = T("ctr.d", ("n", ps.Count));
            double masse = ps.Sum(p => p.Ct.Sal); int fin = ps.Count(p => p.Ct.End <= S.Season);
            var kp = El(ec, "kpis"); kp.style.marginTop = 0;
            foreach (var (v, n) in new[] { (Carriere.Keur(masse), T("ctr.masse")), (fin.ToString(), T("ctr.finissent")), (Carriere.Keur(S.Budget ?? 0), T("trn.budgetclub")) })
            {
                var k = El(kp, "kpi"); L(k, v, "kpi-v"); L(k, n, "tiny");
            }
            var c = El(ec, "carte");
            var en = El(c, "tr-ligne");
            Col(en, T("trn.c.joueur"), 0, true); Col(en, T("gar.role"), 130); Col(en, T("trn.c.age"), 60); Col(en, T("gar.niveau"), 80);
            Col(en, T("gar.salaire"), 130); Col(en, T("gar.fin"), 70); Col(en, T("sai.statut"), 210); Col(en, "", 380);
            foreach (var p in ps)
            {
                var l = El(c, "tr-ligne");
                var n = El(l, "ligne"); n.style.flexGrow = 1;
                n.Add(new Portrait(p.Nom, u.Col[0], u.Col[1], 32, p.Id)); L(n, p.Nom, "gras").style.marginLeft = 10;
                n.RegisterCallback<ClickEvent>(_ => { Garage.Sel = p.Id; Regie.Ouvrir("squad"); });
                var rc = El(l, "ligne"); rc.style.width = 130; RoleTag(rc, u.RoleDe(p.Id) ?? p.Role);
                L(l, p.Age.ToString(), "petit").style.width = 60;
                var oc = El(l, "ligne"); oc.style.width = 80; L(oc, MoteurMatch.Ovr(p, u.RoleDe(p.Id)).ToString(), "ovr", "mini", Obc(MoteurMatch.Ovr(p, u.RoleDe(p.Id))));
                L(l, T("base.parmois", ("s", Carriere.Keur(p.Ct.Sal))), "petit").style.width = 130;
                L(l, "S" + p.Ct.End, "petit").style.width = 70;
                var sc = El(l, "ligne"); sc.style.width = 210;
                var (et, cl) = p.Ct.End <= S.Season ? (T("gar.termine"), "etat-bad") : p.Ct.End == S.Season + 1 ? (T("ctr.prochaine"), "etat-warn") : (T("ctr.sous"), "etat-good");
                L(sc, et, "tag", cl);
                if (C.VeutPartir(p.Id)) L(sc, T("p11.veut_partir"), "tag", "etat-bad").style.marginLeft = 6;
                var ac = El(l, "ligne", "rx-ac"); ac.style.width = 380; ac.style.justifyContent = Justify.FlexEnd;
                var id = p.Id;
                var ag = C.AgentDe(id);
                if (ag != null) { var st = L(ac, T("p13.style." + ag.Style), "tag", "mc-style", "s-" + ag.Style); st.tooltip = ag.Nom + " · " + T("p13.style." + ag.Style + ".d"); st.style.marginRight = 8; }
                // P13 : la prolongation passe par la négociation en plusieurs tours avec l'agent
                bool enCours = C.NegoDe(id) is Negociation ng && ng.Prolong;
                B(ac, enCours ? T("u.mc.reprise") : T("u.mc.prolonger"), () => MercatoUi.Ouvrir(id, true), "btn", "s");
            }
        }

        /* ---------- aides ---------- */
        static int Unc(Carriere C, string pid) => (int)Outils.RoundJs((100 - C.Know(pid)) / 100 * 9);

        /// <summary>obHtml : note exacte pour nos joueurs, fourchette (shownOvr) pour les autres.</summary>
        static void Niveau(VisualElement parent, Carriere C, Joueur p, bool mini)
        {
            var (lo, hi) = Fourchette(C, p);
            Label l;
            if (lo == hi) l = L(parent, lo.ToString(), "ovr", Obc(lo));
            else l = L(parent, lo + "–" + hi, "ovr", "o4", "rx-fourchette");
            if (mini) l.AddToClassList("mini");
        }

        /// <summary>Niveau montré (shownOvr) : la note exacte (bas = haut) ou la fourchette que donnent les recruteurs.</summary>
        static (int lo, int hi) Fourchette(Carriere C, Joueur p)
        {
            int o = MoteurMatch.Ovr(p); int un = Unc(C, p.Id) * 3;
            if (un == 0) return (o, o);
            int c = (int)Outils.RoundJs(o + p.Nz[0] * un * .5), h = (int)Outils.RoundJs(un / 2.0);
            return ((int)Outils.Clamp(c - h, 20, 99), (int)Outils.Clamp(c + h, 20, 99));
        }

        /// <summary>Fourchette de niveau dessinée (piste de 40 à 99, bande estimée) avec ses bornes, sous l'en-tête de l'aperçu.</summary>
        static void FourchetteVue(VisualElement c, Carriere C, Joueur p)
        {
            var (lo, hi) = Fourchette(C, p);
            var z = El(c, "col", "rx-fz");
            var t = El(z, "ligne"); L(t, T("u.rec.fourchette").ToUpperInvariant(), "tiny"); Sp(t);
            L(t, lo == hi ? lo.ToString() : lo + " – " + hi, "petit", "gras");
            var col = lo == hi ? (lo >= 85 ? Regie.Bon : lo >= 72 ? Dessin.Club : Dessin.Bleu) : Dessin.Bleu;
            z.Add(new BarreFourchette(lo, hi, col, 16));
            var g = El(z, "ligne", "rx-fz-g");
            foreach (var v in new[] { "40", "60", "80", "99" }) { L(g, v, "tiny"); if (v != "99") Sp(g); }
        }

        static void RoleTag(VisualElement parent, string r) => L(parent, Regie.Role(r), "tag", "r-" + r);

        static double? StarsEst(Carriere C, Joueur p)
        {
            double k = C.Know(p.Id); if (k < 30) return null;
            int jg = C.ScoutJudge();
            double err = p.Nz[1] * (1 - jg / 20.0) * 1.4 * (1 - k / 130);
            double s = Outils.Clamp((p.Pot * 5 - 40) / 11 + err, .5, 5);
            return Outils.RoundJs(s * 2) / 2;
        }

        static string Etoiles(double? s)
        {
            if (s == null) return "?";
            int f = (int)Math.Floor(s.Value); bool demi = s.Value - f > 0;
            return new string('★', f) + (demi ? "½" : "") + new string('☆', 5 - f - (demi ? 1 : 0));
        }
    }
}
