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

        public override VisualElement Construire()
        {
            var j = Jeu.I; var C = j.C; var S = C.S; var u = C.U();
            var racine = El("col", "bureau");
            Regie.Entete(racine, C, u, "comp");
            var ec = new ScrollView { verticalScrollerVisibility = ScrollerVisibility.Hidden, horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            ec.AddToClassList("ecran"); racine.Add(ec);

            var ph = El(ec, "ligne"); ph.style.marginBottom = 14;
            var pt = El(ph, "col"); pt.style.flexGrow = 1; pt.style.flexShrink = 1;
            L(pt, T(Vue == "monde" ? "onglet.world" : "onglet.comp"), "titre");
            L(pt, Vue == "monde" ? T("sai.monde.d") : T("sai.saison", ("n", S.Season)) + " · " + (Carriere.Reg(u.Region)?.Nom ?? u.Region), "mute", "petit");
            var seg = El(ph, "seg"); seg.style.width = 640;
            foreach (var k in new[] { "tournoi", "classement", "calendrier", "resultats", "monde" })
            {
                var kk = k;
                var b = B(seg, k == "monde" ? T("onglet.world") : T("sai.cv." + k), () => { Vue = kk; j.Afficher(new Competition(), false); }, "seg-b");
                if (Vue == k) b.AddToClassList("on");
            }

            if (Vue == "classement") Classement(ec, C, u);
            else if (Vue == "calendrier") Calendrier(ec, S);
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
                var t = Regie.Titre(c, e.Name + (e.Lan ? " · LAN" : ""));
                if (m != null)
                {
                    var o = C.Team(m.A == S.User ? m.B : m.A);
                    L(t, T("sai.jouercontre", ("e", o.Name)), "tiny").style.marginRight = 12;
                    B(t, T("u.bur.simuler"), () => j.AvancerPuis(() => new Competition()), "btn", "g", "s").style.marginRight = 8;
                    B(t, T("u.md.jouer") + "  →", () => j.Afficher(new MatchDirect()), "go", "s");
                }
                else B(t, T("sai.simuler"), () => { j.Avancer(); j.Afficher(new Competition(), false); }, "btn");
                Tableau(c, C, e.Br, m);
                return;
            }
            var n = Bureau.NextInfo(S);
            var h = El(ec, "carte", "cx-next");
            h.Add(new FondBandeau(u.Col[0], u.Col[1]));
            L(h, T("sai.prochaine").ToUpperInvariant(), "b-surtitre");
            L(h, n != null ? n.Value.i.L : T("bur.finsaison"), "b-geant");
            L(h, n == null ? T("sai.terminee") : n.Value.w == S.Week ? T("sai.cettesemaine") : T(n.Value.w - S.Week > 1 ? "sai.dans.n" : "sai.dans.1", ("n", n.Value.w - S.Week), ("s", n.Value.w + 1)), "mute");
            if (S.LastEvent != null)
            {
                var c = El(ec, "carte"); c.style.marginTop = 16;
                Regie.Titre(c, T("sai.dernier", ("e", S.LastEvent.Name)));
                Tableau(c, C, S.LastEvent.Br, null);
            }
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
            L(l, m.W != null ? s.ToString() : "", "cx-s");
        }

        /* ---------- classement ---------- */
        static void Classement(VisualElement ec, Carriere C, Equipe u)
        {
            var S = C.S;
            string qual = T(S.Week < 9 ? "sai.q.major1" : S.Week < 17 ? "sai.q.major2" : "sai.q.mondial");
            var c = El(ec, "carte");
            var t = Regie.Titre(c, T("sai.course", ("q", qual)));
            L(t, T("sai.places") + " " + string.Join(" · ", Carriere.QUOTA.Select(x => x.r + " " + x.q)), "tiny");
            var en = El(c, "tr-ligne");
            Col(en, "#", 44); Col(en, T("sai.equipe"), 0, true); Col(en, T("sai.reputation"), 120); Col(en, T("sai.split"), 100); Col(en, T("sai.saisoncol"), 100); Col(en, T("sai.statut"), 140);
            var ts = TriJs.Trier(S.Teams.Valeurs().Where(x => x.Region == u.Region).ToList(), (a, b) => { double d = S.Week >= 17 ? b.Pts.Ss - a.Pts.Ss : b.Pts.Sp - a.Pts.Sp; return d != 0 ? d : b.Rep - a.Rep; });
            int q = Carriere.Quota(u.Region);
            for (int i = 0; i < ts.Count; i++)
            {
                var x = ts[i];
                var l = El(c, "tr-ligne", "cx-cl");
                if (x.Id == S.User) l.AddToClassList("me");
                if (i == q - 1) l.AddToClassList("coupe");
                L(l, (i + 1).ToString(), "gras").style.width = 44;
                var n = El(l, "ligne"); n.style.flexGrow = 1;
                n.Add(new Ecusson(x.Col[0], x.Col[1], x.Short, 24)); L(n, x.Name, "gras").style.marginLeft = 10;
                L(l, Math.Round(x.Rep).ToString(), "petit").style.width = 120;
                L(l, Math.Round(x.Pts.Sp).ToString(), "petit").style.width = 100;
                L(l, Math.Round(x.Pts.Ss).ToString(), "gx-v", "petit-v").style.width = 100;
                var st = El(l, "ligne"); st.style.width = 140;
                if (i < q) L(st, T("sai.qualifie"), "tag", "etat-good");
                var id = x.Id;
                l.RegisterCallback<ClickEvent>(_ => { WSel = id; Region = x.Region; Vue = "monde"; Jeu.I.Afficher(new Competition(), false); });
            }
        }

        /* ---------- calendrier ---------- */
        static void Calendrier(VisualElement ec, Partie S)
        {
            var g = El(ec, "cx-cal");
            for (int w = 0; w < Carriere.CAL.Length; w++)
            {
                var i = Carriere.Wk(w);
                var c = El(g, "cx-sem");
                if (w == S.Week) c.AddToClassList("on");
                if (w < S.Week) c.AddToClassList("passe");
                if (i.Ev != null) c.AddToClassList("ev");
                L(c, T("sai.semaine", ("n", w + 1)), "tiny");
                L(c, Regie.Semaine(i.L), "gras", "cx-sem-l");
                if (w == S.Week) { var tg = L(c, T("bur.obj.encours"), "tag", "on"); tg.style.alignSelf = Align.FlexStart; tg.style.marginTop = 2; }
                else if (i.Ev != null) L(c, "●", "cx-pt");
            }
        }

        /* ---------- résultats ---------- */
        static void Resultats(VisualElement ec, Partie S)
        {
            var g = El(ec, "ligne-haut");
            var b = El(g, "carte"); b.style.flexGrow = 2; b.style.flexBasis = 0; b.style.marginRight = 16;
            Regie.Titre(b, T("sai.bilan"));
            var en = El(b, "tr-ligne");
            Col(en, T("sai.format"), 80); Col(en, T("sai.tournois"), 80); Col(en, T("sai.titres"), 70); Col(en, T("sai.meilleurres"), 170);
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
                L(l, h.Count.ToString(), "petit").style.width = 80;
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
                var n = L(l, "S" + x.S + " · " + x.Name, "petit"); n.style.flexGrow = 1;
                var p = L(l, Langue.Coeur(Carriere.PlTxt(x.Place)), "gras"); if (x.Place == 1) p.AddToClassList("good");
            }
            if (S.Hist.Count == 0) L(r, T("sai.aucunres"), "petit", "mute");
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
            Col(en, "#", 44); Col(en, T("sai.equipe"), 0, true); Col(en, T("sai.reputation"), 110); Col(en, T("sai.niveauest"), 120); Col(en, T("sai.points"), 90); Col(en, T("sai.trio"), 130);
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
                var est = x.Id == S.User ? C.M.TeamOvr(x) : Bureau.EstTeam(C, x);
                L(l, est?.ToString() ?? "?", "gx-v", "petit-v").style.width = 120;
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
            var e = sel.Id == S.User ? C.M.TeamOvr(sel) : Bureau.EstTeam(C, sel);
            foreach (var (nm, v) in new[] { (T("sai.reputation"), Math.Round(sel.Rep).ToString()), (T("sai.niveauest"), e?.ToString() ?? "?"), (T("sai.pointssaison"), Math.Round(sel.Pts.Ss).ToString()) })
            {
                var s = El(st, "col", "rx-s"); L(s, v, "gx-v"); L(s, nm, "tiny");
            }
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
