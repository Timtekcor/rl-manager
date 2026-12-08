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
        string liberationArmee;

        static readonly string[] NOMS_ATTR = { "Contrôle aérien", "Dribble", "Frappe", "Kickoff", "Vitesse d’exécution", "Mécaniques avancées", "Rotation", "Gestion du boost", "Lecture du jeu", "Passes", "Défense", "Démos", "Sang-froid", "Communication", "Adaptabilité", "Constance", "Professionnalisme", "Endurance" };
        static readonly Dictionary<string, string> GRP = new Dictionary<string, string> { ["m"] = "Mécanique", ["j"] = "Jeu", ["x"] = "Mental" };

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
            var pt = El(ph, "col");
            L(pt, T("gar.titre"), "titre");
            L(pt, T("gar.joueurs", ("n", ps.Count)) + " · " + T("gar.fleches"), "mute", "petit");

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

            racine.RegisterCallback<KeyDownEvent>(e =>
            {
                if (e.keyCode != KeyCode.UpArrow && e.keyCode != KeyCode.DownArrow) return;
                var l = st.Concat(banc).Select(p => p.Id).ToList(); int i = l.IndexOf(Sel);
                Sel = l[Math.Max(0, Math.Min(l.Count - 1, (i < 0 ? 0 : i) + (e.keyCode == KeyCode.UpArrow ? -1 : 1)))];
                e.StopPropagation(); j.Afficher(new Garage(), false);
            }, TrickleDown.TrickleDown);
            racine.schedule.Execute(() => racine.Focus()).StartingIn(30);
            Regie.Cascade(racine);
            return racine;
        }

        static void Ligne(VisualElement liste, Carriere C, Equipe u, Joueur p)
        {
            var r = u.RoleDe(p.Id) ?? p.Role;
            var b = B(liste, "", () => { Sel = p.Id; Jeu.I.Afficher(new Garage(), false); }, "gx-l");
            if (p.Id == Sel) b.AddToClassList("on");
            b.Add(new Portrait(p.Nom, u.Col[0], u.Col[1], 38));
            var n = El(b, "col"); n.style.flexGrow = 1; n.style.marginLeft = 10;
            L(n, p.Nom, "gras");
            L(n, Regie.Role(r) + " · " + T("gar.ans", ("n", p.Age)), "tiny").style.whiteSpace = WhiteSpace.Normal; // #369 : un long rôle passe à la ligne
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
            B(am, T("gar.fiche"), () => FicheJoueur.Ouvrir(sel.Id), "btn", "g", "s", "gx-fiche").style.marginRight = 12;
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
                L(corps, GRP[g].ToUpperInvariant(), "b-surtitre").style.marginTop = g == "m" ? 4 : 12;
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
            foreach (var (n, v) in new[] { (T("sai.manches"), sel.Ss.Gp), (T("gar.buts"), sel.Ss.G), (T("gar.passes"), sel.Ss.As), (T("gar.arrets"), sel.Ss.Sv), ("MVP", sel.Ss.Mvp), (T("gar.titres"), sel.Car.T) })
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
                L(l, Carriere.STAFFR[r], "mute", "petit").style.flexGrow = 1;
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

        static void SwapIn(Carriere C, Equipe u, string bid, string sid)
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
