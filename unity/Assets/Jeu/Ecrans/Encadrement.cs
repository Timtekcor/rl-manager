using System;
using System.Collections.Generic;
using System.Linq;
using Kickdrive.Coeur.Carriere;
using Kickdrive.Coeur.Moteur;
using UnityEngine;
using UnityEngine.UIElements;
using static Kickdrive.Ecrans.Ui;

namespace Kickdrive.Ecrans
{
    /// <summary>Onglet Staff : postes du club, recruteurs, marché filtrable avec aperçu (vStaff, hire, fire du navigateur).</summary>
    public sealed class Encadrement : Ecran
    {
        public static string Filtre = "tous", Sel;
        /// <summary>Tri du marché (skill, jug, gain, sal, age) et sens, gardés d'une visite à l'autre.</summary>
        public static string Tri = "skill"; public static bool TriDesc = true;

        /// <summary>Compétence gagnée (ou perdue) en embauchant ce membre du staff à la place du titulaire du poste (4 si vacant).</summary>
        static int Gain(Carriere C, Staff s) => s.Role == "scout" ? 0 : s.Skill - (C.StaffOf(s.Role)?.Skill ?? 4);
        static readonly string[] POSTES = { "coach", "assistant", "analyst", "psy" };
        static readonly string[] ROLES = { "coach", "assistant", "analyst", "psy", "scout" };
        static string RoleNom(string r) => T("u.stf.r." + r);
        static readonly Color Gris = new Color32(0x3b, 0x46, 0x59, 0xff);

        public override VisualElement Construire()
        {
            var j = Jeu.I; var C = j.C; var S = C.S; var u = C.U();
            var racine = El("col", "bureau");
            Regie.Entete(racine, C, u, "staff");
            var ec = new ScrollView { verticalScrollerVisibility = ScrollerVisibility.Hidden }; ec.AddToClassList("ecran"); racine.Add(ec);
            L(ec, T("onglet.staff"), "titre");
            L(ec, T("stf.d"), "mute", "petit");

            // jury 6 : rangées sur une grille de 4 colonnes égales (gouttière 16 px), cartes de même hauteur
            var postes = El(ec, "ligne-haut", "sx-postes", "eb-sx-rang");
            foreach (var r in POSTES) Poste(postes, C, u, C.StaffOf(r), r);
            var rec = El(ec, "ligne-haut", "sx-postes", "eb-sx-rang");
            foreach (var id in u.Staff.Scouts.ToList()) Poste(rec, C, u, S.Staff.Ou(id), "scout");
            if (u.Staff.Scouts.Count < 3) Poste(rec, C, u, null, "scout");
            BilanStaff(rec, C, u, Math.Max(1, 4 - rec.childCount));

            L(ec, T("stf.marche").ToUpperInvariant(), "b-surtitre").style.marginTop = 20;
            var bf = El(ec, "ligne", "ms-f"); bf.style.marginTop = 10;
            foreach (var k in new[] { "tous" }.Concat(ROLES))
            {
                int n = S.Staff.Valeurs().Count(s => s.Team == null && (k == "tous" || s.Role == k));
                var kk = k;
                var b = B(bf, "", () => { Filtre = kk; Sel = null; j.Afficher(new Encadrement(), false); }, "ms-fb");
                if (Filtre == k) b.AddToClassList("on");
                L(b, k == "tous" ? T("msg.f.tous") : RoleNom(k)); L(b, n.ToString(), "ms-n");
            }
            var market = S.Staff.Valeurs().Where(s => s.Team == null && (Filtre == "tous" || s.Role == Filtre)).ToList();
            Func<Staff, double> cle = Tri == "sal" ? (Func<Staff, double>)(s => s.Sal) : Tri == "age" ? (s => s.Age) : Tri == "jug" ? (s => s.Judge) : Tri == "gain" ? (s => Gain(C, s)) : (s => s.Skill);
            market = (TriDesc ? market.OrderByDescending(cle) : market.OrderBy(cle)).ThenBy(s => s.Role, StringComparer.Ordinal).ThenByDescending(s => s.Skill).ToList();
            if (!market.Any(s => s.Id == Sel)) Sel = market.FirstOrDefault()?.Id;

            var rx = El(ec, "ligne-haut");
            var t = El(rx, "carte", "rx-g", "eb-tab");
            // jury 5 : la colonne « Jugement » était vide sur toutes les lignes : elle n'existe plus que là où elle a un sens (recruteurs)
            bool jug = Filtre == "scout" || (Filtre == "tous" && market.Any(s => s.Role == "scout"));
            var cols = new List<Eb.Colonne> { new Eb.Colonne(T("stf.nom"), 0), new Eb.Colonne(T("gar.role"), 190), new Eb.Colonne(T("stf.competence"), 130, "skill", true) };
            if (jug) cols.Add(new Eb.Colonne(T("stf.jugement"), 110, "jug", true));
            cols.Add(new Eb.Colonne(T("u.eb.stf.gain"), 120, "gain", true)); cols.Add(new Eb.Colonne(T("gar.salaire"), 110, "sal", true)); cols.Add(new Eb.Colonne(T("trn.c.age"), 70, "age", true));
            Eb.EnTete(t, cols, Tri, TriDesc, k => { if (Tri == k) TriDesc = !TriDesc; else { Tri = k; TriDesc = k != "sal" && k != "age"; } j.Afficher(new Encadrement(), false); });
            var sv = new ScrollView { verticalScrollerVisibility = ScrollerVisibility.Hidden }; sv.style.maxHeight = 460; t.Add(sv);
            foreach (var s in market)
            {
                var id = s.Id;
                var l = B(sv, "", () => { Sel = id; j.Afficher(new Encadrement(), false); }, "eb-tr");
                if (id == Sel) Composants.Choisir(l, true);
                var n = El(l, "ligne", "eb-td-nom");
                n.Add(new Portrait(s.Name, Medaillon.N0, Medaillon.N1, Medaillon.S, s.Id)); Composants.Ellipse(L(n, s.Name, "gras")).style.marginLeft = 10;
                L(Eb.Cellule(l, 190), RoleNom(s.Role), "t-legende", "t-fort");
                var sk = Eb.Cellule(l, 130, true);
                var c = L(sk, Composants.Tab(s.Skill.ToString()), "t-num", "eb-sk"); c.style.color = Vc(s.Skill); L(sk, "/20", "t-legende").style.marginLeft = 2;
                if (jug)
                {
                    var jc = Eb.Cellule(l, 110, true);
                    if (s.Role == "scout") { L(jc, Composants.Tab(s.Judge.ToString()), "t-num").style.color = Vc(s.Judge); L(jc, "/20", "t-legende").style.marginLeft = 2; }
                    else L(jc, "—", "t-legende").tooltip = T("u.eb.stf.jug.na");
                }
                var gc = Eb.Cellule(l, 120, true);
                if (s.Role == "scout") L(gc, "—", "t-legende").tooltip = T("u.eb.stf.gain.rec");
                else { double gn = Gain(C, s); Composants.Delta(gc, gn, (gn > 0 ? "+" : gn < 0 ? "−" : "") + Math.Abs(gn), true).tooltip = T("u.eb.stf.gain.d"); }
                Eb.Montant(Eb.Cellule(l, 110, true), s.Sal);
                L(Eb.Cellule(l, 70, true), Composants.Tab(s.Age.ToString()), "t-num");
            }
            if (market.Count == 0) Composants.EtatVide(sv, "staff", T("stf.personne"), T("msg.f.tous"), () => { Filtre = "tous"; j.Afficher(new Encadrement(), false); });
            Apercu(El(rx, "col", "rx-d"), C, u, Sel != null ? S.Staff.Ou(Sel) : null);
            Regie.Cascade(racine);
            return racine;
        }

        /// <summary>Emplacement libre de la rangée des recruteurs : ce que fait le service et ce qu'il coûte (plus de trou, jury 6).
        /// Occupe <paramref name="k"/> colonnes de la grille (largeur = k colonnes + k − 1 gouttières).</summary>
        static void BilanStaff(VisualElement p, Carriere C, Equipe u, int k)
        {
            var c = El(p, "carte", "sx-poste", "eb-sx-bilan");
            c.style.flexGrow = k; c.style.flexBasis = (k - 1) * 16;
            int n = u.Staff.Scouts.Count;
            L(c, T("u.eb.stf.rec.t", ("n", n)).ToUpperInvariant(), "t-surtitre");
            L(c, T("u.eb.stf.rec.d"), "t-legende", "eb-sx-bilan-d");
            double masse = 0;
            foreach (var r in POSTES) masse += C.StaffOf(r)?.Sal ?? 0;
            foreach (var id in u.Staff.Scouts) masse += C.S.Staff.Ou(id)?.Sal ?? 0;
            var m = El(c, "ligne", "eb-sx-masse");
            L(m, T("u.eb.stf.masse"), "t-legende");
            Eb.Montant(m, masse, "eb-sx-masse-v");
            L(m, T("u.eb.stf.parmois"), "t-legende");
        }

        static void Poste(VisualElement p, Carriere C, Equipe u, Staff s, string r)
        {
            var j = Jeu.I;
            var c = El(p, "carte", "sx-poste");
            if (s == null) c.AddToClassList("vac");
            var h = El(c, "ligne");
            if (s != null)
            {
                var fid = s.Id; var fe = new Button(() => FenetreVisage.Ouvrir(fid)) { text = "", tooltip = T("stf.visage") };
                fe.AddToClassList("fedit"); fe.Add(new Portrait(s.Name, u.Col[0], u.Col[1], 52, s.Id)); h.Add(fe);
            }
            else h.Add(new Silhouette(52)); // jury 5 : un poste vacant prend une silhouette, plus un « + » de 12 px
            h.AddToClassList("eb-sx-h");
            var n = El(h, "col"); n.style.marginLeft = 12; n.style.flexShrink = 1;
            L(n, RoleNom(r).ToUpperInvariant(), "t-surtitre", "eb-sx-role");
            Composants.Ellipse(L(n, s != null ? s.Name : T("stf.vacant"), "gras", "sx-nom"));
            L(n, s != null ? T("gar.ans", ("n", s.Age)) + " · " + T("stf.imp." + r) : T("stf.imp." + r), "t-legende").style.whiteSpace = WhiteSpace.Normal;
            var bas = El(c, "ligne", "eb-sx-bas"); bas.style.marginTop = 10;
            if (s != null)
            {
                var k = El(bas, "col"); k.style.flexGrow = 1;
                L(k, r == "scout" ? T("stf.jugement") + " " + s.Judge + "/20 · " + s.Reg : T("stf.competence") + " " + s.Skill + "/20", "t-legende");
                k.Add(new Barre((r == "scout" ? s.Judge : s.Skill) * 5));
                var sid = s.Id;
                Eb.Fixe(B(bas, T("stf.renvoyer"), () => Renvoyer(C, u, sid), "btn", "g", "s")).style.marginLeft = 12;
            }
            else
            {
                // ce que coûte le poste vide : la compétence par défaut (4/20) contre le meilleur candidat du marché
                var best = C.S.Staff.Valeurs().Where(x => x.Team == null && x.Role == r).OrderByDescending(x => r == "scout" ? x.Judge : x.Skill).FirstOrDefault();
                var k = El(bas, "col"); k.style.flexGrow = 1; k.style.flexShrink = 1;
                if (best != null) L(k, T("u.eb.stf.meilleur", ("n", r == "scout" ? best.Judge : best.Skill), ("s", Carriere.Keur(best.Sal))), "t-legende").style.whiteSpace = WhiteSpace.Normal;
                var rr = r; Eb.Fixe(B(bas, T("stf.embaucher"), () => { Filtre = rr; Sel = null; j.Afficher(new Encadrement(), false); }, "btn", "s")).style.marginLeft = 8;
            }
        }

        static void Apercu(VisualElement d, Carriere C, Equipe u, Staff sel)
        {
            var c = El(d, "carte", "rx-ap");
            if (sel == null) { c.AddToClassList("vide"); Composants.EtatVide(c, "staff", T("stf.personne")); return; }
            var now = sel.Role != "scout" ? C.StaffOf(sel.Role) : null;
            c.Add(new FondBandeau(Medaillon.N0, "#121925", .55f));
            var h = El(c, "ligne", "rx-h");
            h.Add(new Portrait(sel.Name, Medaillon.N0, Medaillon.N1, 84, sel.Id));
            var hn = El(h, "col"); hn.style.marginLeft = 14; hn.style.flexGrow = 1; hn.style.flexShrink = 1;
            L(hn, RoleNom(sel.Role).ToUpperInvariant(), "t-surtitre", "eb-sx-role");
            Composants.Ellipse(L(hn, sel.Name, "titre-2"));
            L(hn, T("gar.ans", ("n", sel.Age)) + " · " + T("stf.imp." + sel.Role), "t-legende").style.whiteSpace = WhiteSpace.Normal;
            // jury 5 : « Poste vacant / Poste actuel » ne voulait rien dire en KPI : la comparaison chiffrée avec le titulaire du poste
            var kp = El(c, "ligne", "eb-kpis", "eb-sx-kpis");
            if (sel.Role == "scout")
            {
                Composants.Kpi(kp, sel.Judge.ToString(), T("stf.jugement"), unite: "/20", note: T("u.eb.stf.jug.d"));
                Composants.Kpi(kp, sel.Skill.ToString(), T("stf.competence"), unite: "/20", note: T("rec.nrec", ("n", u.Staff.Scouts.Count)));
            }
            else
            {
                int ref0 = now?.Skill ?? 4; int dg = sel.Skill - ref0;
                Composants.Kpi(kp, sel.Skill.ToString(), T("stf.competence"), unite: "/20", delta: dg,
                    deltaTexte: (dg > 0 ? "+" : dg < 0 ? "−" : "") + Math.Abs(dg) + " " + (now != null ? T("u.eb.stf.vs", ("j", now.Name)) : T("u.eb.stf.vsvide")));
            }
            var (sv, su) = Eb.Unite(Carriere.Keur(sel.Sal));
            double ds = sel.Sal - (now?.Sal ?? 0);
            Composants.Kpi(kp, sv, T("u.eb.stf.salmois"), unite: su, delta: now != null ? ds : (double?)null, hausseBonne: false,
                deltaTexte: now != null ? (ds > 0 ? "+" : ds < 0 ? "−" : "") + Carriere.Keur(Math.Abs(ds)) + " " + T("u.eb.stf.vs", ("j", now.Name)) : null,
                note: now == null ? T("u.eb.stf.licenc", ("c", Carriere.Keur(sel.Sal))) : null).tooltip = Carriere.Eur(sel.Sal);
            string info; string cls = null;
            if (sel.Role != "scout") info = now != null ? T("stf.remplacerait", ("j", now.Name), ("d", (sel.Skill >= now.Skill ? "+" : "") + (sel.Skill - now.Skill)), ("n", now.Name)) : T("stf.libre");
            else if (u.Staff.Scouts.Count >= 3) { info = T("stf.3rec"); cls = "bad"; }
            else info = T("stf.nrec", ("n", u.Staff.Scouts.Count));
            var li = L(c, info, "t-legende", "rx-txt"); li.style.marginTop = 12; if (cls != null) li.AddToClassList(cls);
            var sid = sel.Id;
            var b = Eb.Fixe(B(c, T("stf.embaucher"), () => Embaucher(C, u, sid), "go")); b.style.marginTop = 14; b.style.alignSelf = Align.FlexStart;
            if (sel.Role == "scout" && u.Staff.Scouts.Count >= 3) Eb.Off(b, T("stf.3rec"));
        }

        /// <summary>hire : un recruteur de plus (3 au maximum), ou le nouveau titulaire du poste (l'ancien repart sur le marché).</summary>
        static void Embaucher(Carriere C, Equipe u, string id)
        {
            var j = Jeu.I; var S = C.S; var s = S.Staff.Ou(id); if (s == null) return;
            if (s.Role == "scout")
            {
                if (u.Staff.Scouts.Count >= 3) { j.Toast(T("stf.3rec")); return; }
                u.Staff.Scouts.Add(id); s.Reg = u.Region;
            }
            else
            {
                var o = C.StaffOf(s.Role); if (o != null) o.Team = null;
                if (s.Role == "coach") u.Staff.Coach = id; else if (s.Role == "assistant") u.Staff.Assistant = id; else if (s.Role == "analyst") u.Staff.Analyst = id; else u.Staff.Psy = id;
            }
            s.Team = u.Id; Sel = null;
            j.Sauver(); j.Toast(T("u.stf.rejoint", ("j", s.Name))); j.Afficher(new Encadrement(), false);
        }

        /// <summary>fire : un mois de salaire payé (licencierStaff), le poste redevient vacant.</summary>
        static void Renvoyer(Carriere C, Equipe u, string id)
        {
            var j = Jeu.I; var s = C.S.Staff.Ou(id); if (s == null) return;
            C.LicencierStaff(s);
            if (s.Role == "scout") u.Staff.Scouts.Remove(id);
            else if (s.Role == "coach") u.Staff.Coach = null; else if (s.Role == "assistant") u.Staff.Assistant = null; else if (s.Role == "analyst") u.Staff.Analyst = null; else u.Staff.Psy = null;
            s.Team = null;
            j.Sauver(); j.Afficher(new Encadrement(), false);
        }

        static Label Col(VisualElement l, string t, float w, bool flex = false)
        {
            var c = L(l, t, "tiny"); if (flex) c.style.flexGrow = 1; else { c.style.width = w; c.style.flexShrink = 0; }
            return c;
        }

        static Color Vc(double v) => v > 17 ? new Color32(0x2f, 0xf0, 0xa3, 0xff) : v > 14 ? new Color32(0x86, 0xe2, 0x8f, 0xff) : v > 10 ? new Color32(0xe6, 0xed, 0xf6, 0xff) : v > 5 ? new Color32(0xff, 0xad, 0x5c, 0xff) : new Color32(0xff, 0x64, 0x70, 0xff);
    }
}
