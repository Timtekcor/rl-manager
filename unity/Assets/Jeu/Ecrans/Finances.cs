using System;
using System.Collections.Generic;
using System.Linq;
using Kickdrive.Coeur.Carriere;
using Kickdrive.Coeur.Commun;
using UnityEngine;
using UnityEngine.UIElements;
using static Kickdrive.Ecrans.Ui;

namespace Kickdrive.Ecrans
{
    /// <summary>Rubrique Club : finances (vFin, finSaisonCarte, finPrevCarte, drawFin du navigateur).</summary>
    public sealed class Finances : Ecran
    {
        public override VisualElement Construire()
        {
            var j = Jeu.I; var C = j.C; var S = C.S; var u = C.U();
            var racine = El("col", "bureau");
            Regie.Entete(racine, C, u, "fin");
            var ec = new ScrollView { verticalScrollerVisibility = ScrollerVisibility.Hidden, horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            ec.AddToClassList("ecran"); racine.Add(ec);

            L(ec, T("onglet.fin"), "titre");
            L(ec, T("fin.d"), "mute", "petit");

            double wages = u.Roster.Sum(id => C.Pl(id).Ct.Sal), sw = C.StaffList().Sum(x => x.Sal);
            double sp = (Carriere.SPONS(u.Rep) + Carriere.AIDE(u.Rep)) * 4.33, fr = Carriere.FRAIS(u.Rep) * 4.33 + C.InstEntretien() * 4.33;
            double stream = StreamSem(S), budget = S.Budget ?? 0;
            double mens = Math.Round(sp - wages - sw - fr + stream * 4.33);

            var kp = El(ec, "kpis");
            Kpi(kp, "fin-solde", budget, T("fin.solde"), budget < 0 ? "bad" : null);
            Kpi(kp, "fin-sp", sp, T(Carriere.AIDE(u.Rep) > 0 ? "fin.k.sponsaide" : "fin.k.spons"), null);
            Kpi(kp, "fin-sal", wages, T("fin.k.saljou"), null);
            Kpi(kp, "fin-staff", sw, T("fin.k.salstaff"), null);
            Kpi(kp, "fin-frais", fr, T(C.InstEntretien() > 0 ? "fin.k.fraisinst" : "fin.k.frais"), null);
            Kpi(kp, "fin-mens", mens, T("fin.k.mensuel"), mens >= 0 ? "good" : "bad", true);

            var l1 = El(ec, "ligne-haut");
            var ev = El(l1, "carte", "fn-demi"); ev.style.marginRight = 16;
            Regie.Titre(ev, T("fin.evol"));
            if (S.Fin.Hist.Count >= 2) ev.Add(new Courbe(S.Fin.Hist.Select(x => x.B).ToList()));
            else Vide(ev, T("fin.courbe"), T("fin.courbe.d"));
            SaisonCarte(El(l1, "carte", "fn-demi"), S);

            var l2 = El(ec, "ligne-haut"); l2.style.marginTop = 16;
            Prevision(El(l2, "carte", "fn-demi"), S, sp, wages, sw, fr, stream);
            var ops = El(l2, "carte", "fn-demi"); ops.style.marginLeft = 16;
            Regie.Titre(ops, T("fin.ops"));
            if (S.Fin.Log.Count == 0) Vide(ops, T("fin.ops.vide"), T("fin.ops.vide.d"));
            foreach (var x in S.Fin.Log.Take(10))
            {
                var l = El(ops, "tr-ligne");
                L(l, T("msg.date", ("s", x.S), ("n", x.W + 1)), "tiny").style.width = 110;
                var n = L(l, Langue.Coeur(x.Label), "petit"); n.style.flexGrow = 1; n.style.flexShrink = 1; n.style.whiteSpace = WhiteSpace.Normal;
                L(l, Signe(x.Amt), "gras", x.Amt < 0 ? "bad" : "good");
            }
            Regie.Cascade(racine);
            return racine;
        }

        static string Signe(double v) => (v < 0 ? "−" : "+") + Carriere.Keur(Math.Abs(v));

        /// <summary>finStreamSem : streams et produits dérivés moyens par semaine depuis le début de saison.</summary>
        static double StreamSem(Partie S)
        {
            var F = S.FinS; if (F == null) return 0;
            return (F.Ou("Streams des joueurs", 0) + F.Ou("Produits dérivés", 0)) / Math.Max(1, S.Week);
        }

        static void Kpi(VisualElement kp, string cle, double v, string nom, string cls, bool signe = false)
        {
            var k = El(kp, "kpi");
            var c = new Compteur(cle, v, x => signe ? (x < 0 ? "−" : "+") + Carriere.Keur(Math.Abs(Math.Round(x))) : Carriere.Keur(Math.Round(x)));
            c.AddToClassList("kpi-v"); if (cls != null) c.AddToClassList(cls); k.Add(c);
            L(k, nom, "tiny").style.whiteSpace = WhiteSpace.Normal;
        }

        static void Vide(VisualElement c, string titre, string d)
        {
            var v = El(c, "col", "fn-vide");
            L(v, titre, "gras"); L(v, d, "petit", "mute");
        }

        /// <summary>finSaisonCarte : recettes et dépenses de la saison par catégorie.</summary>
        static void SaisonCarte(VisualElement c, Partie S)
        {
            var F = S.FinS;
            var ent = F == null ? new List<(string k, double v)>() : F.Cles.Select(k => (k, v: F[k])).Where(e => Math.Round(e.v) != 0).ToList();
            var rec = ent.Where(e => e.v > 0).OrderByDescending(e => e.v).ToList();
            var dep = ent.Where(e => e.v < 0).OrderBy(e => e.v).ToList();
            double max = Math.Max(1, ent.Count > 0 ? ent.Max(e => Math.Abs(e.v)) : 1), net = ent.Sum(e => e.v);
            var t = Regie.Titre(c, T("fin.saison", ("n", S.Season)));
            L(t, Signe(net), "tag", net >= 0 ? "etat-good" : "etat-bad");
            if (ent.Count == 0) { Vide(c, T("fin.pasdebut"), T("fin.pasdebut.d")); return; }
            var g = El(c, "ligne-haut");
            foreach (var (titre, liste) in new[] { (T("fin.recettes"), rec), (T("fin.depenses"), dep) })
            {
                var col = El(g, "col", "fn-col");
                L(col, titre.ToUpperInvariant() + " · " + Carriere.Keur(Math.Abs(liste.Sum(e => e.v))), "tiny").style.marginBottom = 6;
                if (liste.Count == 0) L(col, "—", "tiny");
                foreach (var (k, v) in liste)
                {
                    var l = El(col, "fn-l");
                    var h = El(l, "ligne");
                    var n = L(h, Langue.Coeur(k), "petit"); n.style.flexGrow = 1; n.style.flexShrink = 1;
                    L(h, Signe(v), "gras", v < 0 ? "bad" : "good");
                    l.Add(new Barre(Math.Max(2, Math.Abs(v) / max * 100), v < 0 ? Regie.Mauvais : Regie.Bon));
                }
            }
        }

        /// <summary>finPrevCarte : solde prévu en fin de saison, au rythme actuel (hors gains et transferts).</summary>
        static void Prevision(VisualElement c, Partie S, double sp, double wages, double sw, double fr, double stream)
        {
            int reste = Math.Max(0, Carriere.CAL.Length - S.Week);
            double hebdo = Math.Round((sp - wages - sw - fr) / 4.33 + stream), fin = Math.Round((S.Budget ?? 0) + hebdo * reste), sal = Math.Round((wages + sw) / 4.33);
            var (tc, tt) = fin < 0 ? ("bad", T("fin.t.bad")) : hebdo < 0 ? ("warn", T("fin.t.warn")) : ("good", T("fin.t.good"));
            Regie.Titre(c, T("fin.prev"));
            var k = El(c, "ligne", "fn-prev");
            L(k, (fin < 0 ? "−" : "") + Carriere.Keur(Math.Abs(fin)), "b-geant", fin < 0 ? "bad" : "club");
            L(k, T(reste > 1 ? "fin.dans.n" : "fin.dans.1", ("n", reste)), "petit", "mute").style.marginLeft = 14;
            var l1 = El(c, "tr-ligne"); var n1 = L(l1, T("fin.parsem"), "petit"); n1.style.flexGrow = 1; L(l1, Signe(hebdo), "gras", hebdo < 0 ? "bad" : "good");
            var l2 = El(c, "tr-ligne"); var n2 = L(l2, T("fin.dontsal"), "petit"); n2.style.flexGrow = 1; L(l2, "−" + Carriere.Keur(sal), "gras", "bad");
            L(c, tt, "petit", "rx-msg", tc).style.marginTop = 12;
        }
    }

    /// <summary>Courbe du solde (drawFin) : aire dégradée, ligne club, repères et ligne du zéro.</summary>
    public sealed class Courbe : VisualElement
    {
        readonly List<double> d; readonly double lo, hi; float k;
        const float G = 64, D = 10, H0 = 12, B0 = 24;

        public Courbe(List<double> valeurs)
        {
            d = valeurs; lo = Math.Min(0, d.Min()); hi = d.Max() * 1.08; if (hi <= lo) hi = lo + 1;
            style.height = 250; style.flexGrow = 1;
            k = FondArene.Reduit ? 1 : 0;
            generateVisualContent += Dessiner;
            foreach (var v in new[] { lo, (lo + hi) / 2, hi })
            {
                var l = new Label(Langue.Affiche(Carriere.Keur(Math.Round(v)))); l.AddToClassList("tiny"); l.pickingMode = PickingMode.Ignore;
                l.style.position = Position.Absolute; l.style.left = 0; l.style.width = G - 8; l.style.unityTextAlign = TextAnchor.MiddleRight;
                l.userData = v; Add(l);
            }
            RegisterCallback<GeometryChangedEvent>(_ => { foreach (var l in Children()) l.style.top = Y((double)l.userData) - 9; });
            if (k < 1)
            {
                float t0 = -1;
                schedule.Execute(() => { if (t0 < 0) t0 = Time.unscaledTime; float q = Mathf.Min(1, (Time.unscaledTime - t0) / .8f); k = 1 - Mathf.Pow(1 - q, 3); MarkDirtyRepaint(); }).Every(16).Until(() => k >= 1);
            }
        }

        float X(int i) => G + i / (float)(d.Count - 1) * (contentRect.width - G - D);
        float Y(double v) => H0 + (1 - (float)((v - lo) / (hi - lo))) * (contentRect.height - H0 - B0);

        void Dessiner(MeshGenerationContext mgc)
        {
            var p = mgc.painter2D; float w = contentRect.width; if (w <= G + D) return;
            var club = Dessin.Club;
            p.lineWidth = 1; p.strokeColor = new Color32(0x24, 0x30, 0x44, 0xff);
            foreach (var v in new[] { lo, (lo + hi) / 2, hi }) { p.BeginPath(); p.MoveTo(new Vector2(G, Y(v))); p.LineTo(new Vector2(w - D, Y(v))); p.Stroke(); }
            if (lo < 0)
            {
                p.strokeColor = Regie.Mauvais;
                for (float x = G; x < w - D; x += 8) { p.BeginPath(); p.MoveTo(new Vector2(x, Y(0))); p.LineTo(new Vector2(Mathf.Min(x + 4, w - D), Y(0))); p.Stroke(); }
            }
            int n = d.Count;
            float Yk(int i) => Y(lo + (d[i] - lo) * k);
            // aire : bandes verticales dont l'opacité baisse vers le bas (dégradé)
            float bas = Y(lo);
            for (int b = 0; b < 12; b++)
            {
                float f0 = b / 12f, f1 = (b + 1) / 12f;
                p.fillColor = new Color(club.r, club.g, club.b, .32f * (1 - f0));
                p.BeginPath();
                p.MoveTo(new Vector2(X(0), Mathf.Lerp(Yk(0), bas, f0)));
                for (int i = 1; i < n; i++) p.LineTo(new Vector2(X(i), Mathf.Lerp(Yk(i), bas, f0)));
                for (int i = n - 1; i >= 0; i--) p.LineTo(new Vector2(X(i), Mathf.Lerp(Yk(i), bas, f1)));
                p.ClosePath(); p.Fill();
            }
            p.strokeColor = club; p.lineWidth = 2.5f; p.lineJoin = LineJoin.Round;
            p.BeginPath(); p.MoveTo(new Vector2(X(0), Yk(0))); for (int i = 1; i < n; i++) p.LineTo(new Vector2(X(i), Yk(i))); p.Stroke();
            p.fillColor = club; p.BeginPath(); p.Arc(new Vector2(X(n - 1), Yk(n - 1)), 4.5f, Angle.Degrees(0), Angle.Degrees(360)); p.Fill();
        }
    }
}
