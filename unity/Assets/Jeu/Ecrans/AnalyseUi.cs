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
    /// <summary>
    /// Carte de chaleur dessinée (P17) : terrain vu de dessus, attaque vers la droite, temps passé dans chaque zone.
    /// Palette à luminosité croissante (sombre = peu, clair = beaucoup), lisible sans les couleurs ; en mode daltonien une palette
    /// bleu-vert-jaune sans rouge ni vert opposés. Apparition en fondu de 250 ms (aucune si les animations sont réduites).
    /// </summary>
    public sealed class CarteChaleurVue : VisualElement
    {
        static readonly Color32[] CHAUD = { new Color32(0x1d, 0x11, 0x47, 0xff), new Color32(0x51, 0x12, 0x7c, 0xff), new Color32(0xb7, 0x37, 0x79, 0xff), new Color32(0xfc, 0x89, 0x61, 0xff), new Color32(0xfc, 0xfd, 0xbf, 0xff) };
        static readonly Color32[] VIRIDIS = { new Color32(0x44, 0x01, 0x54, 0xff), new Color32(0x3b, 0x52, 0x8b, 0xff), new Color32(0x21, 0x91, 0x8c, 0xff), new Color32(0x5e, 0xc9, 0x62, 0xff), new Color32(0xfd, 0xe7, 0x25, 0xff) };
        const int FIN = 3;

        readonly CarteChaleur k; float aff;

        public CarteChaleurVue(CarteChaleur carte, float largeur, float hauteur)
        {
            k = carte; AddToClassList("an-carte");
            style.width = largeur; style.height = hauteur; style.flexShrink = 0;
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Dessiner;
            aff = FondArene.Reduit ? 1 : 0;
            if (aff < 1)
            {
                float t0 = -1;
                schedule.Execute(() => { if (t0 < 0) t0 = Time.unscaledTime; aff = Mathf.Min(1, (Time.unscaledTime - t0) / .25f); MarkDirtyRepaint(); }).Every(16).Until(() => aff >= 1);
            }
        }

        /// <summary>Couleur de la palette pour une valeur de 0 à 1.</summary>
        public static Color Palette(float v)
        {
            var p = Regie.Daltonien ? VIRIDIS : CHAUD;
            v = Mathf.Clamp01(v) * (p.Length - 1); int i = Mathf.Min(p.Length - 2, (int)v);
            return Color.Lerp(p[i], p[i + 1], v - i);
        }

        double Val(float fx, float fy)
        {
            // interpolation bilinéaire entre les centres des cases
            float x = fx * CarteChaleur.NX - .5f, y = fy * CarteChaleur.NY - .5f;
            int x0 = Mathf.Clamp(Mathf.FloorToInt(x), 0, CarteChaleur.NX - 1), y0 = Mathf.Clamp(Mathf.FloorToInt(y), 0, CarteChaleur.NY - 1);
            int x1 = Mathf.Min(x0 + 1, CarteChaleur.NX - 1), y1 = Mathf.Min(y0 + 1, CarteChaleur.NY - 1);
            float tx = Mathf.Clamp01(x - x0), ty = Mathf.Clamp01(y - y0);
            double a = k.Part(x0, y0) * (1 - tx) + k.Part(x1, y0) * tx, b = k.Part(x0, y1) * (1 - tx) + k.Part(x1, y1) * tx;
            return a * (1 - ty) + b * ty;
        }

        void Dessiner(MeshGenerationContext mgc)
        {
            var r = contentRect; if (r.width < 4) return; var p = mgc.painter2D;
            Color fond = new Color32(0x0c, 0x16, 0x14, 0xff);
            Dessin.Degrade(mgc, r, fond, fond, fond, fond);
            double max = k.PartMax();
            if (max > 0)
            {
                int nx = CarteChaleur.NX * FIN, ny = CarteChaleur.NY * FIN; float cw = r.width / nx, ch = r.height / ny;
                for (int j = 0; j < ny; j++)
                    for (int i = 0; i < nx; i++)
                    {
                        float v = (float)(Val((i + .5f) / nx, (j + .5f) / ny) / max);
                        if (v < .04f) continue;
                        var c = Palette(v); c.a = Mathf.Clamp01(.25f + v * .75f) * aff;
                        // y du moteur : +1 en bas de l'écran comme la vue 2D
                        Dessin.Degrade(mgc, new Rect(r.x + i * cw, r.y + j * ch, cw + .6f, ch + .6f), c, c, c, c);
                    }
            }
            // lignes du terrain par-dessus
            p.strokeColor = new Color(1, 1, 1, .35f); p.lineWidth = 1.5f;
            p.BeginPath(); p.MoveTo(new Vector2(r.x + 1, r.y + 1)); p.LineTo(new Vector2(r.xMax - 1, r.y + 1)); p.LineTo(new Vector2(r.xMax - 1, r.yMax - 1)); p.LineTo(new Vector2(r.x + 1, r.yMax - 1)); p.ClosePath(); p.Stroke();
            p.BeginPath(); p.MoveTo(new Vector2(r.center.x, r.y)); p.LineTo(new Vector2(r.center.x, r.yMax)); p.Stroke();
            p.BeginPath(); p.Arc(r.center, r.height * .14f, Angle.Degrees(0), Angle.Degrees(360)); p.Stroke();
            float gh = r.height * .3f;
            p.lineWidth = 4;
            p.strokeColor = new Color(1, 1, 1, .55f);
            p.BeginPath(); p.MoveTo(new Vector2(r.x + 2, r.center.y - gh / 2)); p.LineTo(new Vector2(r.x + 2, r.center.y + gh / 2)); p.Stroke();
            p.BeginPath(); p.MoveTo(new Vector2(r.xMax - 2, r.center.y - gh / 2)); p.LineTo(new Vector2(r.xMax - 2, r.center.y + gh / 2)); p.Stroke();
        }
    }

    /// <summary>Légende des cartes de chaleur : dégradé de la palette, « peu » à gauche, « beaucoup » à droite.</summary>
    public sealed class LegendeChaleur : VisualElement
    {
        public LegendeChaleur()
        {
            AddToClassList("ligne"); AddToClassList("an-legende");
            L(this, T("u.an.peu"), "tiny");
            var g = new VisualElement(); g.AddToClassList("an-legende-g"); Add(g);
            g.generateVisualContent += m =>
            {
                var r = g.contentRect; int n = 24;
                for (int i = 0; i < n; i++) { var c = CarteChaleurVue.Palette((i + .5f) / n); Dessin.Degrade(m, new Rect(r.x + r.width * i / n, r.y, r.width / n + .5f, r.height), c, c, c, c); }
            };
            L(this, T("u.an.beaucoup"), "tiny");
            L(this, "  ·  " + T("u.an.sens"), "tiny");
        }
    }

    /// <summary>L'onglet « Analyse » du bilan de série (P17) : comment avons-nous joué ? Enseignements, cartes de chaleur, chiffres, joueurs.</summary>
    public static class AnalyseVue
    {
        /// <summary>Nombre à une décimale, virgule en français.</summary>
        /// <summary>Nombre à une décimale, virgule en français (note 9,1), point en anglais : la même écriture partout.</summary>
        internal static string Dec(double v) { var s = v.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture); return Kickdrive.Coeur.Commun.Langue.Code == "fr" ? s.Replace('.', ',') : s; }

        public static void Construire(VisualElement ec, SerieJouee r, int sel, Action<int> choisir)
        {
            var j = Jeu.I; var u = j.C.U(); var o = r.Adv;
            sel = sel >= r.Manches.Count ? -1 : sel;
            var a = sel < 0 ? Analyse.DeSerie(r) : Analyse.DeManche(r.Manches[sel].G, r.Manches[sel].Evs);

            // choix : la série entière ou une manche
            // passe interface 6 : troisième niveau de navigation = filtre en pastilles (plus un troisième style d'onglets)
            var seg = El(ec, "ligne", "ec-filtres");
            var bs = B(seg, T("u.an.serie"), () => choisir(-1), "ec-filtre"); if (sel < 0) bs.AddToClassList("on");
            for (int i = 0; i < r.Manches.Count; i++)
            {
                int ii = i; var g = r.Manches[i].G;
                var b = B(seg, "", () => choisir(ii), "ec-filtre");
                L(b, T("u.pq.manche", ("n", i + 1)), "ec-filtre-t").pickingMode = PickingMode.Ignore;
                var sc = L(b, Composants.Tab($"{g.Sc[0]}–{g.Sc[1]}"), "ec-filtre-n", g.Sc[0] > g.Sc[1] ? "g" : "p"); sc.pickingMode = PickingMode.Ignore;
                if (sel == i) b.AddToClassList("on");
            }

            // la réponse d'abord : 3 enseignements
            var le = El(ec, "carte", "an-lecons");
            Composants.Section(le, T("u.an.lecons"));
            int n = 0;
            foreach (var l in a.Lecons)
            {
                n++;
                var li = El(le, "ligne-haut", "an-lecon", l.Bon ? "bon" : "mal");
                L(li, n.ToString(), "an-num");
                var tx = El(li, "col"); tx.style.flexGrow = 1; tx.style.flexShrink = 1;
                L(tx, (l.Bon ? T("u.pq.positif") : T("u.pq.corriger")).ToUpperInvariant(), "pq-k", l.Bon ? "good" : "bad");
                L(tx, Texte(l), "an-lecon-t");
            }

            // cartes de chaleur des deux équipes
            var cc = El(ec, "ligne-haut", "an-duo");
            Equipe(cc, u, a.Eq[0], T("u.an.vous"), 0);
            Equipe(cc, o, a.Eq[1], o.Name, 1);
            ec.Add(new LegendeChaleur());

            // les chiffres face à face
            var ch = El(ec, "carte", "an-chiffres");
            Composants.Section(ch, T("u.an.chiffres"));
            var ent = El(ch, "ligne", "an-cmp-t");
            // passe 7 : couleur de CAMP (bleu à gauche, orange à droite, comme sur le terrain et dans le HUD), jamais celle du club
            ca = EcC.Bleu; cb = EcC.Orange;
            // passe 8 : écusson et filet du club devant chaque sigle (lien club ↔ camp)
            EcC.Marque(ent, u, 0, 22).style.marginRight = 8;
            var su = L(ent, u.Short ?? u.Name, "ec-cmp-sig"); su.style.color = EcC.BleuT; Sp(ent); var so = L(ent, o.Short ?? o.Name, "ec-cmp-sig"); so.style.color = EcC.OrangeT;
            EcC.Marque(ent, o, 1, 22).style.marginLeft = 8;
            var q0 = a.Eq[0]; var q1 = a.Eq[1];
            string Pc(double v) => Math.Round(v * 100) + " %";
            Ligne(ch, T("u.an.c.poss"), q0.PartPossession, q1.PartPossession, Pc(q0.PartPossession), Pc(q1.PartPossession), true, true);
            Ligne(ch, T("u.an.c.terr"), q0.PartTerritoire, 1 - q0.PartTerritoire, Pc(q0.PartTerritoire), Pc(q1.PartTerritoire), true, true);
            Ligne(ch, T("u.an.c.tirs"), q0.Tirs, q1.Tirs, $"{q0.Tirs} ({q0.Cadres})", $"{q1.Tirs} ({q1.Cadres})", true);
            Ligne(ch, T("u.an.c.xg"), q0.Xg, q1.Xg, Dec(q0.Xg), Dec(q1.Xg), true);
            Ligne(ch, T("u.an.c.occ"), q0.Occasions, q1.Occasions, q0.Occasions + (q0.GrossesOcc > 0 ? $" ({q0.GrossesOcc})" : ""), q1.Occasions + (q1.GrossesOcc > 0 ? $" ({q1.GrossesOcc})" : ""), true);
            Ligne(ch, T("u.an.c.duels"), q0.DuelsG, q1.DuelsG, q0.DuelsG.ToString(), q1.DuelsG.ToString(), true);
            Ligne(ch, T("u.an.c.boost"), q0.BoostMoy, q1.BoostMoy, Math.Round(q0.BoostMoy).ToString(), Math.Round(q1.BoostMoy).ToString(), true);
            Ligne(ch, T("u.an.c.sec"), q0.PartASec, q1.PartASec, Pc(q0.PartASec), Pc(q1.PartASec), false, true);
            if (a.Np >= 2 && Math.Max(q0.PartSansCouverture, q1.PartSansCouverture) > .02) Ligne(ch, T("u.an.c.couv"), q0.PartSansCouverture, q1.PartSansCouverture, Pc(q0.PartSansCouverture), Pc(q1.PartSansCouverture), false, true);
            L(ch, T("u.an.c.note"), "tiny", "mute").style.marginTop = 10;

            // joueur par joueur : où, quel rôle dans la rotation, boost, duels, tirs
            foreach (var cote in new[] { 0, 1 })
            {
                var t = cote == 0 ? u : o;
                var cj = El(ec, "carte", "an-joueurs");
                Composants.Section(cj, cote == 0 ? T("u.an.vosjoueurs") : T("u.an.leursjoueurs", ("e", t.Name)));
                var gr = El(cj, "ligne-haut", "an-jgrille");
                foreach (var x in a.De(cote).Where(x => x.Temps > 0).OrderByDescending(x => x.Temps)) Joueur(gr, x, a.Np, t, cote);
            }
        }

        static void Equipe(VisualElement p, Equipe t, AnalyseEquipe q, string titre, int camp)
        {
            var c = El(p, "carte", "an-eq");
            var h = El(c, "ligne"); h.style.alignItems = Align.Center;
            EcC.Marque(h, t, camp, 34);
            L(h, titre, "titre-2").style.marginLeft = 10;
            Sp(h); EcC.PuceCamp(h, camp);
            c.Add(new CarteChaleurVue(q.Carte, 420, 336));
            var tr = El(c, "ligne", "an-tiers");
            foreach (var (k, i) in new[] { ("def", 0), ("mil", 1), ("att", 2) })
            {
                var b = El(tr, "col", "an-tier"); L(b, T("u.an.t." + k).ToUpperInvariant(), "tiny"); L(b, Math.Round(q.Carte.Tiers(i) * 100) + " %", "chiffre");
            }
        }

        static Color ca, cb;

        /// <summary>
        /// Une ligne de comparaison (passe interface 6) : barres en miroir qui partent du centre (Composants.BarreComparaison), aux
        /// couleurs des deux clubs, la valeur gagnante en gras.
        /// </summary>
        static void Ligne(VisualElement c, string nom, double a, double b, string ta, string tb, bool plusEstMieux, bool part = false)
        {
            var l = Composants.BarreComparaison(c, nom, a, b, ta, tb, plusEstMieux, ca, cb); l.AddToClassList("ec-an-cmp");
            // passe 10 (jury 9, n° 25) : une part (possession, territoire…) se dessine sur 0–100 %, pas normalisée sur le max
            if (part) { var bs = l.Query(className: "ds-cmp-b").ToList(); if (bs.Count == 2) { bs[0].style.width = Length.Percent(Mathf.Clamp01((float)a) * 100); bs[1].style.width = Length.Percent(Mathf.Clamp01((float)b) * 100); } }
        }

        static void Joueur(VisualElement p, AnalyseJoueur x, int np, Equipe t, int cote)
        {
            var c = El(p, "col", "an-j");
            var h = El(c, "ligne");
            h.Add(new Portrait(x.Nom, EcC.CampHex(cote), t.Col[1], 34, x.Pid)); // anneau à la couleur du camp
            var n = El(h, "col"); n.style.marginLeft = 8;
            L(n, x.Nom, "gras"); L(n, Regie.Role(x.Role), "tiny");
            c.Add(new CarteChaleurVue(x.Carte, 240, 192));
            string Pc(double v) => Math.Round(v * 100) + " %";
            if (np >= 2) Stat(c, T("u.an.j.dernier"), Pc(x.PartDernier));
            Stat(c, T("u.an.j.attaque"), Pc(x.PartAttaque));
            Stat(c, T("u.an.j.boost"), T("u.an.j.boostv", ("m", Math.Round(x.BoostMoy)), ("s", Math.Round(x.PartASec * 100))));
            Stat(c, T("u.an.j.duels"), $"{x.DuelsG} – {x.DuelsP}");
            Stat(c, T("u.an.j.tirs"), T("u.an.j.tirsv", ("t", x.Tirs), ("b", x.Buts), ("x", Dec(x.Xg))));
        }

        static void Stat(VisualElement c, string nom, string v)
        {
            var l = El(c, "ligne", "an-js"); L(l, nom, "tiny"); Sp(l); L(l, v, "petit", "gras");
        }

        /// <summary>Le texte d'un enseignement (clés u.an.l.{clé}.bon / .mal).</summary>
        public static string Texte(Enseignement l)
        {
            var v = new List<(string, object)>();
            foreach (var kv in l.N) v.Add((kv.Key, kv.Key == "x" ? Dec(kv.Value) : ((int)Math.Round(kv.Value)).ToString()));
            int m = l.N.TryGetValue("m", out var mm) ? (int)mm : 0;
            v.Add(("e", m == 1 ? T("u.an.ordinal.1") : T("u.an.ordinal.n")));
            v.Add(("j", l.Nom ?? ""));
            return T("u.an.l." + l.K + (l.Bon ? ".bon" : ".mal"), v.ToArray());
        }
    }

    /// <summary>
    /// Rapport sur l'adversaire (P17), avant une série : que dois-je savoir sur eux ? Fiabilité selon l'analyste et la connaissance,
    /// style de jeu, joueur dangereux, points faibles, forme récente, et la recommandation de tactique à appliquer d'un clic.
    /// </summary>
    public sealed class RapportAdversaire : Ecran
    {
        readonly Func<Ecran> retour; readonly string rubrique;
        bool applique;
        public RapportAdversaire(Func<Ecran> retour, string rubrique = "home") { this.retour = retour; this.rubrique = rubrique; }

        public void Retour() => Jeu.I.Afficher(retour());

        public override VisualElement Construire()
        {
            var j = Jeu.I; var C = j.C; var S = C.S; var u = C.U();
            var racine = El("col", "bureau");
            Regie.Entete(racine, C, u, rubrique);
            var ec = new ScrollView { verticalScrollerVisibility = ScrollerVisibility.Hidden }; ec.AddToClassList("ecran"); racine.Add(ec);
            var m = C.UserMatch();
            if (m == null) { L(ec, T("u.ra.aucun"), "mute"); B(ec, "←  " + T("u.ra.retour"), Retour, "go").style.marginTop = 16; return racine; }
            var o = C.Team(m.A == S.User ? m.B : m.A);
            var r = C.Rapport(o);

            // ---------- en-tête : qui, et à quel point on peut s'y fier ----------
            var h = El(ec, "carte", "ra-hero");
            h.Add(new FondBandeau(o.Col[0], "#0f141d"));
            L(h, (T("u.ra.titre") + " · " + Regie.Epreuve(S.Event?.Name ?? "")).ToUpperInvariant(), "b-surtitre");
            var hl = El(h, "ligne"); hl.style.marginTop = 10;
            hl.Add(new Ecusson(o.Col[0], o.Col[1], o.Short, 72));
            var hn = El(hl, "col"); hn.style.marginLeft = 16; hn.style.flexGrow = 1;
            L(hn, o.Name, "titre");
            L(hn, r.Analyste != null ? T("u.ra.analyste", ("a", r.Analyste), ("n", r.NiveauAnalyste)) : T("u.ra.sansanalyste"), "mute", "petit");
            var fb = El(hl, "col", "ra-fiab");
            L(fb, T("u.ra.fiab").ToUpperInvariant(), "tiny");
            L(fb, r.Fiabilite + " %", "ra-fiab-v", r.Fiabilite >= 60 ? "good" : r.Fiabilite >= 35 ? "warn" : "bad");
            var bar = new Barre(r.Fiabilite, r.Fiabilite >= 60 ? Regie.Bon : r.Fiabilite >= 35 ? Regie.Moyen : Regie.Mauvais); bar.AddToClassList("large"); fb.Add(bar);
            if (r.Fiabilite < 60) L(h, T("u.ra.douteux", ("m", r.Marge)), "petit", "rx-txt").style.marginTop = 10;

            // ---------- quatre réponses courtes ----------
            var g = El(ec, "ra-grille");
            var cs = El(g, "carte", "ra-c");
            Regie.Titre(cs, T("u.ra.style").ToUpperInvariant());
            L(cs, T("tac.o.style." + r.Style), "titre-2");
            L(cs, T("u.ra.int." + r.Intensite), "ra-tag");
            L(cs, T("u.ra.int." + r.Intensite + ".d"), "petit", "rx-txt").style.marginTop = 8;

            var cd = El(g, "carte", "ra-c");
            Regie.Titre(cd, T("u.ra.danger").ToUpperInvariant());
            var p = C.Pl(r.Dangereux);
            if (p != null)
            {
                var dl = El(cd, "ligne");
                dl.Add(new Portrait(p.Nom, o.Col[0], o.Col[1], 52, p.Id));
                var dn = El(dl, "col"); dn.style.marginLeft = 12; dn.style.flexGrow = 1;
                L(dn, p.Nom, "titre-2"); L(dn, Regie.Role(o.RoleDe(p.Id) ?? p.Role), "tiny");
                // note et marge d'erreur : de l'air autour du texte (avant, « 78 ±4 » touchait les bords de la pastille)
                var dno = L(dl, r.DangerNote + (r.Marge > 0 ? $"\u00A0±{r.Marge}" : ""), "ovr", Obc(r.DangerNote));
                dno.style.paddingLeft = 10; dno.style.paddingRight = 10; dno.style.flexShrink = 0; dno.style.whiteSpace = WhiteSpace.NoWrap; dno.style.alignSelf = Align.Center;
                L(cd, T("u.ra.atout", ("a", T("u.attr." + r.DangerAtout).ToLowerInvariant())), "petit", "rx-txt").style.marginTop = 10;
                if (p.Ss != null && p.Ss.Gp > 0) L(cd, T("u.ra.buts", ("g", p.Ss.G), ("m", p.Ss.Gp)), "tiny").style.marginTop = 4;
            }

            var cf = El(g, "carte", "ra-c");
            Regie.Titre(cf, T("u.ra.faibles").ToUpperInvariant());
            foreach (var k in r.Faibles) Attribut(cf, k, r.Estimes[k], Regie.Mauvais);
            L(cf, T("u.ra.fort"), "tiny").style.marginTop = 10;
            Attribut(cf, r.Fort, r.Estimes[r.Fort], Regie.Bon);

            var cr = El(g, "carte", "ra-c");
            Regie.Titre(cr, T("u.ra.forme").ToUpperInvariant());
            if (r.Recents.Count == 0) L(cr, T("u.ra.forme.vide"), "petit", "mute");
            else
            {
                var pts = El(cr, "ligne"); pts.style.marginBottom = 8;
                foreach (var x in r.Recents) L(pts, x.Gagne ? T("u.ra.v") : T("u.ra.d"), "ra-vd", x.Gagne ? "g" : "p");
                foreach (var x in r.Recents.Take(4))
                    L(cr, T(x.Gagne ? "u.ra.serie.v" : "u.ra.serie.d", ("a", x.Wa), ("b", x.Wb), ("e", x.ContreNom ?? "?")), "petit");
                L(cr, T("u.ra.forme.bilan", ("v", r.V), ("n", r.Recents.Count)), "tiny").style.marginTop = 6;
            }

            // ---------- la recommandation, applicable d'un clic ----------
            var rc = El(ec, "carte", "ra-reco");
            Regie.Titre(rc, T("u.ra.reco").ToUpperInvariant());
            Button go = null;
            if (r.Reco.Count == 0) L(rc, applique ? T("u.ra.applique") : T("u.ra.reco.ok"), "petit", applique ? "good" : "mute");
            else
            {
                foreach (var x in r.Reco)
                {
                    var l = El(rc, "ligne-haut", "ra-chg");
                    var tx = El(l, "col"); tx.style.flexGrow = 1; tx.style.flexShrink = 1;
                    L(tx, T("u.ra.chg", ("k", T("tac.n." + x.K)), ("a", T($"tac.o.{x.K}.{x.Avant}")), ("b", T($"tac.o.{x.K}.{x.V}"))), "gras");
                    L(tx, T("u.ra.pq." + x.Raison), "petit", "rx-txt");
                }
                var bl = El(rc, "ligne"); bl.style.marginTop = 12;
                go = B(bl, T("u.ra.appliquer"), () => { C.AppliquerReco(r); j.Sauver(); applique = true; j.Toast(T("u.ra.applique")); Rafraichir(); }, "go");
            }
            if (r.Fiabilite < 35 && r.Reco.Count > 0) L(rc, T("u.ra.reco.prudence"), "tiny", "mute").style.marginTop = 8;

            var bas = El(ec, "ligne", "pq-bas");
            var bret = B(bas, "←  " + T("u.ra.retour"), Retour, "btn", "g"); bret.style.marginRight = 12;
            B(bas, T("onglet.tac"), () => Regie.Ouvrir("tac"), "btn", "g");
            Sp(bas);
            B(bas, T("u.md.jouer") + "  →", () => j.Afficher(new MatchDirect()), "go");
            var f = go ?? bret;
            f.schedule.Execute(() => f.Focus()).StartingIn(60);
            Regie.Cascade(racine);
            return racine;
        }

        static void Attribut(VisualElement c, string k, double v, Color col)
        {
            var l = El(c, "ligne", "ra-attr");
            var n = L(l, T("u.attr." + k), "petit"); n.style.width = 170;
            l.Add(new Barre(v / 20 * 100, col));
            L(l, Math.Round(v).ToString(), "gras").style.marginLeft = 10;
        }
    }
}
