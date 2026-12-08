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

            var postes = El(ec, "ligne-haut", "sx-postes");
            foreach (var r in POSTES) Poste(postes, C, u, C.StaffOf(r), r);
            var rec = El(ec, "ligne-haut", "sx-postes");
            foreach (var id in u.Staff.Scouts.ToList()) Poste(rec, C, u, S.Staff.Ou(id), "scout");
            if (u.Staff.Scouts.Count < 3) Poste(rec, C, u, null, "scout");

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
            var market = S.Staff.Valeurs().Where(s => s.Team == null && (Filtre == "tous" || s.Role == Filtre))
                .OrderBy(s => s.Role, StringComparer.Ordinal).ThenByDescending(s => s.Skill).ToList();
            if (!market.Any(s => s.Id == Sel)) Sel = market.FirstOrDefault()?.Id;

            var rx = El(ec, "ligne-haut");
            var t = El(rx, "carte", "rx-g");
            var en = El(t, "tr-ligne");
            Col(en, T("stf.nom"), 0, true); Col(en, T("gar.role"), 200); Col(en, T("stf.competence"), 110); Col(en, T("stf.jugement"), 100); Col(en, T("gar.salaire"), 110); Col(en, T("trn.c.age"), 60);
            var sv = new ScrollView { verticalScrollerVisibility = ScrollerVisibility.Hidden }; sv.style.maxHeight = 460; t.Add(sv);
            foreach (var s in market)
            {
                var id = s.Id;
                var l = B(sv, "", () => { Sel = id; j.Afficher(new Encadrement(), false); }, "gx-l");
                if (id == Sel) l.AddToClassList("on");
                var n = El(l, "ligne"); n.style.flexGrow = 1;
                n.Add(new Portrait(s.Name, "#3b4659", "#8e9bb1", 30, s.Id)); L(n, s.Name, "gras").style.marginLeft = 10;
                L(l, RoleNom(s.Role), "petit").style.width = 200;
                var c = L(l, s.Skill.ToString(), "gx-v", "petit-v"); c.style.width = 110; c.style.color = Vc(s.Skill);
                L(l, s.Role == "scout" ? s.Judge.ToString() : "", "petit").style.width = 100;
                L(l, Carriere.Keur(s.Sal), "petit").style.width = 110;
                L(l, s.Age.ToString(), "petit").style.width = 60;
            }
            if (market.Count == 0) L(sv, T("stf.personne"), "mute").style.paddingTop = 10;
            Apercu(El(rx, "col", "rx-d"), C, u, Sel != null ? S.Staff.Ou(Sel) : null);
            Regie.Cascade(racine);
            return racine;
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
            else { var v = El(h, "ms-pi"); v.style.width = 52; v.style.height = 52; L(v, "+", "ms-pl").style.fontSize = 22; }
            var n = El(h, "col"); n.style.marginLeft = 12; n.style.flexShrink = 1;
            L(n, RoleNom(r).ToUpperInvariant(), "b-surtitre");
            L(n, s != null ? s.Name : T("stf.vacant"), "gras", "sx-nom");
            L(n, s != null ? T("gar.ans", ("n", s.Age)) + " · " + T("stf.imp." + r) : T("stf.imp." + r), "tiny");
            var bas = El(c, "ligne"); bas.style.marginTop = 10;
            if (s != null)
            {
                var k = El(bas, "col"); k.style.flexGrow = 1;
                L(k, r == "scout" ? T("stf.jugement") + " " + s.Judge + "/20 · " + s.Reg : T("stf.competence") + " " + s.Skill + "/20", "tiny");
                k.Add(new Barre(s.Skill * 5));
                var sid = s.Id;
                B(bas, T("stf.renvoyer"), () => Renvoyer(C, u, sid), "btn", "g", "s").style.marginLeft = 12;
            }
            else { Sp(bas); var rr = r; B(bas, T("stf.embaucher"), () => { Filtre = rr; Sel = null; j.Afficher(new Encadrement(), false); }, "btn", "s"); }
        }

        static void Apercu(VisualElement d, Carriere C, Equipe u, Staff sel)
        {
            var c = El(d, "carte", "rx-ap");
            if (sel == null) { c.AddToClassList("vide"); L(c, T("stf.personne"), "mute"); return; }
            var now = sel.Role != "scout" ? C.StaffOf(sel.Role) : null;
            c.Add(new FondBandeau("#2f80ff", "#121925"));
            var h = El(c, "ligne", "rx-h");
            h.Add(new Portrait(sel.Name, "#3b4659", "#8e9bb1", 84, sel.Id));
            var hn = El(h, "col"); hn.style.marginLeft = 14; hn.style.flexGrow = 1; hn.style.flexShrink = 1;
            L(hn, RoleNom(sel.Role).ToUpperInvariant(), "b-surtitre");
            L(hn, sel.Name, "titre-2");
            L(hn, T("gar.ans", ("n", sel.Age)) + " · " + T("stf.imp." + sel.Role), "petit", "mute");
            L(h, sel.Skill.ToString(), "ovr", sel.Skill >= 15 ? "o1" : sel.Skill >= 10 ? "o2" : "o3");
            var st = El(c, "ligne", "rx-stats");
            foreach (var (v, n) in new[] { (sel.Skill + "/20", T("stf.competence")), sel.Role == "scout" ? (sel.Judge + "/20", T("stf.jugement")) : (now != null ? now.Skill + "/20" : T("stf.vacant"), T("stf.posteactuel")), (T("base.parmois", ("s", Carriere.Keur(sel.Sal))), T("gar.salaire")) })
            {
                var s = El(st, "col", "rx-s"); L(s, v, "gx-v", "petit-v"); L(s, n, "tiny");
            }
            string info; string cls = null;
            if (sel.Role != "scout") info = now != null ? T("stf.remplacerait", ("j", now.Name), ("d", (sel.Skill >= now.Skill ? "+" : "") + (sel.Skill - now.Skill)), ("n", now.Name)) : T("stf.libre");
            else if (u.Staff.Scouts.Count >= 3) { info = T("stf.3rec"); cls = "bad"; }
            else info = T("stf.nrec", ("n", u.Staff.Scouts.Count));
            var li = L(c, info, "petit", "rx-txt"); li.style.marginTop = 12; if (cls != null) li.AddToClassList(cls);
            var sid = sel.Id;
            var b = B(c, T("stf.embaucher"), () => Embaucher(C, u, sid), "go"); b.style.marginTop = 14;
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
