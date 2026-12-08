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
    /// <summary>Mercato : recherche, joueurs suivis, réseau de recruteurs et contrats (vRec, vCtr, negModal du navigateur).</summary>
    public sealed class Recrutement : Ecran
    {
        /// <summary>Vue (UI.rv), joueur sélectionné (UI.rSel) et filtres (UI.f), gardés d'une visite à l'autre.</summary>
        public static string Vue = "recherche", Sel;
        public static string FQ = "", FReg = "", FRole = "", FTri = "ovr";
        public static int FAge = 30;
        public static bool FLibres, FConnus;

        /// <summary>Négociation ouverte (negModal) : joueur, prolongation, dernier message.</summary>
        /// <summary>Ouvre la négociation avec le premier joueur de la liste (captures d'écran).</summary>
        public static void NegocierPremier() { negId = "*"; negMsg = null; }
        /// <summary>Ouvre la négociation (ou la prolongation) d'un joueur, depuis la fiche complète.</summary>
        public static void Negocier(string id, bool renew)
        {
            negId = id; negRenew = renew; negMsg = null; Jeu.I.C.S.Neg = 0;
            if (renew) Vue = "contrats"; else { if (Vue == "contrats" || Vue == "reseau") Vue = "recherche"; Sel = id; }
        }
        static string negId; static bool negRenew; static (string c, string t)? negMsg;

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
            var seg = El(ph, "seg"); seg.style.width = 560;
            foreach (var (k, n) in new[] { ("recherche", T("rec.v.recherche")), ("suivis", T("rec.v.suivis", ("n", S.Watch.Count))), ("reseau", T("rec.v.reseau")), ("contrats", T("onglet.ctr")) })
            {
                var b = B(seg, n, () => { Vue = k; negId = null; j.Afficher(new Recrutement(), false); }, "seg-b");
                if (Vue == k) b.AddToClassList("on");
            }

            if (Vue == "reseau") { sousTitre.text = T("rec.vosrec"); Reseau(ec, C, u); }
            else if (Vue == "contrats") Contrats(ec, C, u);
            else
            {
                var rx = El(ec, "ligne-haut");
                var gauche = El(rx, "carte", "rx-g");
                if (Vue == "recherche") Filtres(gauche);
                zoneTable = El(gauche, "col");
                zoneApercu = El(rx, "col", "rx-d");
                Remplir();
                racine.RegisterCallback<KeyDownEvent>(e =>
                {
                    if (e.keyCode != KeyCode.UpArrow && e.keyCode != KeyCode.DownArrow) return;
                    if (e.target is TextField || (e.target as VisualElement)?.GetFirstAncestorOfType<TextField>() != null) return;
                    var l = Liste(C).Select(p => p.Id).ToList(); if (l.Count == 0) return;
                    int i = l.IndexOf(Sel);
                    Sel = l[Math.Max(0, Math.Min(l.Count - 1, (i < 0 ? 0 : i) + (e.keyCode == KeyCode.UpArrow ? -1 : 1)))];
                    negId = null; e.StopPropagation(); Remplir();
                }, TrickleDown.TrickleDown);
            }
            racine.schedule.Execute(() => racine.Focus()).StartingIn(30);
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
            if (negId == "*") { negId = Sel; negRenew = false; }
            if (negId != null && C.Pl(negId) != null) Negociation(zoneApercu, C, C.Pl(negId), negRenew, () => Remplir());
            else Apercu(zoneApercu, C, Sel != null ? C.Pl(Sel) : null);
        }

        static Label Col(VisualElement l, string t, float w, bool flex = false)
        {
            var c = L(l, t, "tiny"); if (flex) c.style.flexGrow = 1; else { c.style.width = w; c.style.flexShrink = 0; }
            return c;
        }

        void Ligne(VisualElement sv, Carriere C, Joueur p)
        {
            var S = C.S; var t = p.Team != null ? C.Team(p.Team) : null;
            var b = B(sv, "", () => { Sel = p.Id; negId = null; Remplir(); }, "rx-l", "gx-l");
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
            var et = L(b, Etoiles(StarsEst(C, p)), "rx-et"); et.style.width = 96;
            var k = L(b, Math.Round(C.Know(p.Id)) + " %", "petit"); k.style.width = 70;
            var v = L(b, C.Know(p.Id) >= 20 ? Carriere.Keur(Carriere.Value(p)) : "?", "petit"); v.style.width = 90;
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
            var bu = new Buste(p.Nom, t?.Col[0] ?? "#3b4659", t?.Col[1] ?? "#8e9bb1", 110, Teinte(p)); h.Add(bu);
            var hn = El(h, "col"); hn.style.flexGrow = 1; hn.style.flexShrink = 1; hn.style.marginLeft = 12;
            var cl = El(hn, "ligne");
            if (t != null) { cl.Add(new Ecusson(t.Col[0], t.Col[1], t.Short, 20)); L(cl, t.Name, "petit").style.marginLeft = 6; }
            else L(cl, T("rec.libre"), "petit", "good");
            L(hn, p.Nom, "titre-2");
            var r = El(hn, "ligne"); RoleTag(r, p.Role); L(r, T("gar.ans", ("n", p.Age)) + " · " + p.Nat, "petit").style.marginLeft = 8;
            var nv = El(h, "col"); Niveau(nv, C, p, false);

            var stt = El(c, "ligne", "rx-stats");
            foreach (var (n, v, cls) in new[] { (T("gar.potentiel"), Etoiles(StarsEst(C, p)), "etoiles"), (T("rec.connaissance"), Math.Round(k) + " %", ""), (T("rec.valeur"), k >= 20 ? Carriere.Keur(Carriere.Value(p)) : "?", "") })
            {
                var s = El(stt, "col", "rx-s");
                var lv = L(s, v, "gx-v"); if (cls != "") lv.AddToClassList(cls);
                L(s, n, "tiny");
            }
            L(c, T("rec.connrec"), "tiny").style.marginTop = 14;
            c.Add(new Barre(k, Dessin.Bleu));
            L(c, T(k < 30 ? "rec.k.mal" : k < 70 ? "rec.k.assez" : "rec.k.bien"), "tiny", "mute").style.marginTop = 4;

            var act = El(c, "ligne"); act.style.marginTop = 16;
            B(act, p.Team != null ? T("rec.offre") : T("rec.contrat"), () => { negId = p.Id; negRenew = false; negMsg = null; C.S.Neg = 0; Remplir(); }, "go", "s");
            B(act, suivi ? T("rec.nesuivre") : T("rec.suivre"), () =>
            {
                if (S.Watch.Contains(p.Id)) S.Watch.Remove(p.Id);
                else if (S.Watch.Count >= 8) { Jeu.I.Toast(T("rec.max8")); return; }
                else S.Watch.Add(p.Id);
                Jeu.I.Sauver(); Jeu.I.Afficher(new Recrutement(), false);
            }, "btn", "g").style.marginLeft = 8;
            B(act, T("gar.fiche"), () => FicheJoueur.Ouvrir(p.Id), "btn", "g").style.marginLeft = 8;
        }

        /* ---------- négociation (negModal / doOffer) ---------- */
        static void Negociation(VisualElement d, Carriere C, Joueur p, bool renew, Action redessiner)
        {
            var S = C.S; var u = C.U(); var t = p.Team != null ? C.Team(p.Team) : null;
            double a = Outils.RoundJs(Carriere.Ask(p) * (1 + S.Neg * .1) / 50) * 50;
            double fee = renew || p.Team == null ? 0 : Carriere.Value(p);
            var c = El(d, "carte", "rx-ap", "rx-neg");
            c.Add(new FondBandeau(t?.Col[0] ?? "#3b4659", t?.Col[1] ?? "#8e9bb1"));
            var h = El(c, "ligne", "rx-h");
            h.Add(new Portrait(p.Nom, t?.Col[0] ?? "#3b4659", t?.Col[1] ?? "#8e9bb1", 64, p.Id));
            var hn = El(h, "col"); hn.style.flexGrow = 1; hn.style.marginLeft = 12;
            L(hn, renew ? T("fen.neg.prol") : T("fen.neg"), "tiny");
            L(hn, p.Nom, "titre-2");
            B(h, T("fen.fermer"), () => { negId = null; redessiner(); }, "btn", "g", "s");

            string intro = T(renew ? "fen.neg.demJ" : "fen.neg.demA", ("s", "<b>" + Carriere.Eur(a) + "</b>"));
            if (fee > 0) intro += " " + T("fen.neg.clause", ("e", t.Name), ("c", "<b>" + Carriere.Eur(fee) + "</b>"));
            intro += " " + T("fen.neg.budget", ("b", Carriere.Eur(S.Budget ?? 0)));
            L(c, intro, "mute", "petit").style.marginTop = 10;
            if (!renew && Carriere.IsImport(p, u)) L(c, SansClasses(T("fen.neg.import", ("r", Carriere.Reg(p.Region)?.Nom ?? p.Region))), "petit", "rx-txt").style.marginTop = 8;
            if (negMsg is (string mc, string mt)) { var m = L(c, mt, "petit", "rx-msg", mc); m.style.marginTop = 10; }

            var g = El(c, "rx-form");
            var sal = new IntegerField(T("fen.neg.salaire")) { value = (int)a }; sal.AddToClassList("rx-champ"); g.Add(sal);
            var dur = Champ(g, T("fen.neg.duree"), new[] { 1, 2, 3 }.Select(n => T(n > 1 ? "fen.neg.saisons" : "fen.neg.saison", ("n", n))).ToList(), 0);
            var st = Champ(g, T("fen.neg.statut"), new List<string> { T("fen.neg.tit"), T("fen.neg.remp") }, 0);
            var inds = Carriere.CLAUSE_IND; var parts = Carriere.CLAUSE_PART;
            var ind = Champ(g, T("fen.neg.ind"), inds.Select(n => n > 0 ? T("fen.neg.mois", ("n", n)) : T("fen.neg.aucune")).ToList(), Math.Max(0, Array.IndexOf(inds, renew ? Carriere.CtInd(p) : 3)));
            ind.tooltip = T("fen.neg.ind.aide");
            var part = Champ(g, T("fen.neg.part"), parts.Select(n => n > 0 ? n + " %" : T("fen.neg.aucune")).ToList(), Math.Max(0, Array.IndexOf(parts, renew ? Carriere.CtPart(p) : 0)));
            part.tooltip = T("fen.neg.part.aide");
            var env = B(c, T("fen.neg.envoyer"), () => Offre(C, p, renew, sal.value, dur.index + 1, st.index == 0, inds[ind.index], parts[part.index], redessiner), "go");
            env.style.marginTop = 14;
        }

        static DropdownField Champ(VisualElement g, string label, List<string> choix, int i)
        {
            var dd = new DropdownField(label, choix, i); dd.AddToClassList("tr-focus"); dd.AddToClassList("rx-champ"); g.Add(dd); return dd;
        }

        static void Offre(Carriere C, Joueur p, bool renew, double sal, int dur, bool tit, int ind, int part, Action redessiner)
        {
            var S = C.S; var u = C.U(); var j = Jeu.I;
            double a = Carriere.Ask(p) * (1 + S.Neg * .1);
            double fee = renew || p.Team == null ? 0 : Carriere.Value(p);
            void Msg(string c, string t) { negMsg = (c, t); redessiner(); }
            if (!renew && u.Roster.Count >= 5) { Msg("bad", T("fen.neg.complet")); return; }
            if (fee > (S.Budget ?? 0)) { Msg("bad", T("fen.neg.budgetko")); return; }
            double repF = (u.Rep - (MoteurMatch.Ovr(p) - 25 + (p.Amb - 10) * 1.5)) / 25;
            double sc = (sal / a - 1) * 5 + repF + (tit ? .35 : -.45) + (renew ? p.Loy * .04 : 0) + (dur == 1 && p.Age > 24 ? -.15 : 0) + Carriere.ClauseAttrait(ind, part);
            if (sc >= 0)
            {
                if (fee > 0) C.PayerTransfert(p, fee);
                if (renew) p.Ct = new ContratJoueur { Sal = sal, End = p.Ct.End + dur };
                else { C.Sign(p, u, sal, S.Season + dur - 1); S.Know[p.Id] = 100; S.Watch.Remove(p.Id); }
                p.Ct.Ind = ind; p.Ct.Part = part;
                p.Mor = Outils.Clamp(p.Mor + 6, 5, 100); S.Neg = 0; negId = null; negMsg = null;
                j.Sauver();
                j.Toast(renew ? T("fen.prol", ("j", p.Nom), ("s", p.Ct.End)) : T("fen.rejoint", ("j", p.Nom), ("e", u.Name)));
                if (!renew) Sel = null;
                j.Afficher(new Recrutement(), false);
            }
            else if (sc > -.7) { S.Neg++; Msg("warn", T("fen.neg.contre")); }
            else { S.Neg = 0; Msg("bad", T("fen.neg.refus") + " " + T(u.Rep < MoteurMatch.Ovr(p) - 25 ? "fen.neg.refus.rep" : "fen.neg.refus.loin")); }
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
            if (negId != null && C.Pl(negId) != null)
            {
                var z = El(ec, "col"); z.style.marginBottom = 16; z.style.width = 520;
                Negociation(z, C, C.Pl(negId), negRenew, () => j.Afficher(new Recrutement(), false));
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
                var ac = El(l, "ligne", "rx-ac"); ac.style.width = 380; ac.style.justifyContent = Justify.FlexEnd;
                var id = p.Id;
                if (p.Ct.End <= S.Season + 1)
                    B(ac, T("ctr.prolonger2", ("s", Carriere.Keur(RenewSal(C, p)))), () => Renew1(C, id), "btn", "s").style.marginRight = 6;
                B(ac, T("ctr.negocier"), () => { negId = id; negRenew = true; negMsg = null; S.Neg = 0; j.Afficher(new Recrutement(), false); }, "btn", "g", "s");
            }
        }

        /// <summary>renewSal : le salaire le plus bas que le joueur accepte pour 2 saisons, titulaire promis.</summary>
        static double RenewSal(Carriere C, Joueur p)
        {
            var u = C.U(); double a = Carriere.Ask(p);
            double repF = (u.Rep - (MoteurMatch.Ovr(p) - 25 + (p.Amb - 10) * 1.5)) / 25;
            double m = Math.Max(0, -(repF + .35 + p.Loy * .04)) / 5;
            return Math.Max(300, Math.Ceiling(a * (1 + m + .001) / 50) * 50);
        }

        static void Renew1(Carriere C, string id)
        {
            var S = C.S; var p = C.Pl(id); if (p == null || p.Team != S.User || p.Ct == null) return;
            double sal = RenewSal(C, p);
            p.Ct = new ContratJoueur { Sal = sal, End = p.Ct.End + 2, Ind = Carriere.CtInd(p), Part = Carriere.CtPart(p) };
            p.Mor = Outils.Clamp(p.Mor + 6, 5, 100);
            Jeu.I.Sauver();
            Jeu.I.Toast(T("fen.prol.sal", ("j", p.Nom), ("s", p.Ct.End), ("c", Carriere.Keur(sal))));
            Jeu.I.Afficher(new Recrutement(), false);
        }

        /* ---------- aides ---------- */
        static int Unc(Carriere C, string pid) => (int)Outils.RoundJs((100 - C.Know(pid)) / 100 * 9);

        /// <summary>obHtml : note exacte pour nos joueurs, fourchette (shownOvr) pour les autres.</summary>
        static void Niveau(VisualElement parent, Carriere C, Joueur p, bool mini)
        {
            int o = MoteurMatch.Ovr(p); int un = Unc(C, p.Id) * 3;
            Label l;
            if (un == 0) l = L(parent, o.ToString(), "ovr", Obc(o));
            else
            {
                int c = (int)Outils.RoundJs(o + p.Nz[0] * un * .5), h = (int)Outils.RoundJs(un / 2.0);
                l = L(parent, Outils.Clamp(c - h, 20, 99) + "–" + Outils.Clamp(c + h, 20, 99), "ovr", "o4", "rx-fourchette");
            }
            if (mini) l.AddToClassList("mini");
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

        static int Teinte(Joueur p) { int h = 0; foreach (var ch in p.Id ?? "") h = h * 31 + ch; return Math.Abs(h) % 5; }

        static readonly Regex RX_CLASSE = new Regex("<b class=\"[^\"]*\">");
        static string SansClasses(string s) => RX_CLASSE.Replace(s, "<b>");
    }
}
