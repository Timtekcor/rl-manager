using System;
using System.Collections.Generic;
using System.Linq;
using Kickdrive.Coeur.Carriere;
using Kickdrive.Coeur.Commun;
using Kickdrive.Coeur.Moteur;
using Kickdrive.Spectacle;
using UnityEngine;
using UnityEngine.UIElements;
using static Kickdrive.Ecrans.Ui;

namespace Kickdrive.Ecrans
{
    /// <summary>Écran du match (js/ecrans/match.js) : avant-match avec le rapport de l'analyste et les consignes, manche en direct
    /// (terrain, tableau d'affichage, boost, commentaire, consignes et vitesse), après-manche (statistiques et 3 raisons), fin de série.</summary>
    public sealed class MatchDirect : Ecran
    {
        /// <summary>La série en cours (M.live du navigateur) : elle survit aux changements d'écran tant que la rencontre n'est pas finie.</summary>
        public static SerieDirecte D;
        static string etape = "pre";
        /// <summary>Étape affichée (pre, live, post) : pour les captures.</summary>
        public static string Etape { get => etape; set => etape = value; }
        static int vitesse = 1;
        static Evenement ev;
        /// <summary>Commentateur et consultant (u.cast.*), et leurs répliques pour chaque événement regardé.</summary>
        static readonly Commentaire com = new Commentaire();
        static readonly Dictionary<Evenement, List<Commentaire.Replique>> repl = new Dictionary<Evenement, List<Commentaire.Replique>>();
        static float t0, dur, debloque;
        const float SKIP_LOCK = 30;

        /// <summary>Vue du match : le stade 3D, ou le terrain vu de haut (repli, ou choix du joueur) ; caméra du stade.</summary>
        static bool vue3D = true;
        static string camVue = "tv"; static int camVoiture = -1;
        readonly Lecture lec = new Lecture();
        /// <summary>Pour les captures : vue 3D ou de haut, caméra de diffusion ou derrière la voiture k.</summary>
        public static void Choisir(bool en3D, string vue, int k) { vue3D = en3D; camVue = vue; camVoiture = k; }
        Terrain2D terrain;
        VisualElement image3D;
        readonly Label[] noms3D = new Label[6];
        float avantTick = -1;
        Label scA, scB, horloge, horlogeS, banniere, castL;
        VisualElement boostG, boostD, feed, ctl, cote, castB;
        Button finir;
        float banFin, castFin;
        /// <summary>Habillage TV (P16) : entrée des équipes, duo de casters, ralenti multi-angles, stats télé, homme du match.</summary>
        DiffusionTV tv;

        /// <summary>La série du joueur dans le tournoi en cours, reprise si elle est déjà commencée.</summary>
        public static SerieDirecte Serie(Carriere C)
        {
            var m = C.UserMatch();
            if (m == null) { D = null; return null; }
            if (D == null || D.M != m || D.Terminee) { D = new SerieDirecte(C); etape = "pre"; ev = null; }
            return D;
        }

        public override VisualElement Construire()
        {
            var j = Jeu.I; var C = j.C; var S = C.S;
            var d = Serie(C);
            var racine = El("col", "bureau", "md");
            if (d == null) { racine.schedule.Execute(() => j.Afficher(new Competition())).StartingIn(10); return racine; }
            var u = d.U; var o = d.O;

            // ---------- bandeau du haut ----------
            var haut = El(racine, "ligne", "md-haut");
            B(haut, "←  " + T("u.md.tournoi"), Quitter, "btn", "g", "s");
            var ti = El(haut, "col"); ti.style.marginLeft = 16;
            L(ti, $"{Regie.Epreuve(S.Event.Name)} · BO{d.Bo}{(S.Event.Lan ? " · LAN" : "")}", "tiny");
            var vs = El(ti, "ligne"); L(vs, u.Name, "md-eq"); L(vs, "vs", "md-vs", "mute"); L(vs, o.Name, "md-eq");
            Sp(haut);
            Boite(haut, T("u.md.serie"), $"{d.Wa} – {d.Wb}");
            int nm = Math.Min(d.Games.Count + (etape == "post" ? 0 : 1), d.Bo);
            Boite(haut, T("u.md.manche"), $"{nm} / {d.Bo}");

            // ---------- scène et côté ----------
            var corps = El(racine, "ligne-haut", "md-corps");
            var gauche = El(corps, "col", "md-g");
            var scene = El(gauche, "md-scene");
            lec.Vitesse = vitesse;
            var st = Stade3D.I;
            if (vue3D && st != null && SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                image3D = El(scene, "md-3d");
                for (int i = 0; i < 6; i++) { var l = L(image3D, "", "t2d-nom"); l.style.position = Position.Absolute; l.pickingMode = PickingMode.Ignore; l.style.display = DisplayStyle.None; noms3D[i] = l; }
                st.Vue = camVue; st.CamVoiture = camVoiture;
                image3D.RegisterCallback<GeometryChangedEvent>(_ => Dimensionner(st));
                image3D.RegisterCallback<DetachFromPanelEvent>(_ => { if (Stade3D.I != null && Stade3D.I.L == lec) Stade3D.I.Desactiver(); });
            }
            else { terrain = new Terrain2D(lec); scene.Add(terrain); }
            var bug = El(scene, "ligne", "md-bug");
            L(bug, u.Short, "md-bt", "b");
            var sc = etape == "live" && d.G != null ? d.G.Sc : etape == "post" && d.Last != null ? d.Last.Sc : new[] { 0, 0 };
            scA = L(bug, sc[0].ToString(), "md-bs");
            var bc = El(bug, "col", "md-bc");
            horloge = L(bc, etape == "post" ? T("u.md.fin") : "5:00", "md-clk");
            horlogeS = L(bc, etape == "live" ? "" : T("u.md.mancheN", ("n", nm)).ToUpperInvariant(), "md-clks");
            scB = L(bug, sc[1].ToString(), "md-bs");
            L(bug, o.Short, "md-bt", "o");
            boostG = El(scene, "col", "md-boosts", "l"); boostD = El(scene, "col", "md-boosts", "r");
            banniere = L(scene, "", "md-ban"); banniere.style.display = DisplayStyle.None;
            castB = El(scene, "col", "md-cast"); castL = L(castB, "", "petit", "rx-txt"); castB.style.display = DisplayStyle.None;
            // ralenti des buts (U4c) : bandeau et souffle au début et à la fin
            var ral = El(scene, "ligne", "md-ral"); El(ral, "md-ral-p"); L(ral, T("u.md.ralenti").ToUpperInvariant(), "md-ral-t"); ral.style.display = DisplayStyle.None;
            var voile = El(scene, "md-voile"); voile.pickingMode = PickingMode.Ignore;
            lec.RalentiChange += on =>
            {
                ral.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
                voile.RemoveFromClassList("on"); voile.AddToClassList("on");
                voile.schedule.Execute(() => voile.RemoveFromClassList("on")).StartingIn(60);
                Sons.I?.Vent();
            };
            lec.But += (_, __) => Sons.I?.But();
            lec.Demo += (_, __) => Sons.I?.Boum(.7f);
            tv = new DiffusionTV(scene, lec, d, etape);
            ctl = El(gauche, "ligne", "md-ctl");
            var cs = new ScrollView { verticalScrollerVisibility = ScrollerVisibility.Hidden }; cs.AddToClassList("carte"); cs.AddToClassList("md-cote"); corps.Add(cs);
            cote = cs;

            if (etape == "live" && d.G != null) Direct(d);
            else if (etape == "post" && d.Last != null) Apres(d);
            else Avant(d);

            racine.schedule.Execute(Boucle).Every(16);
            racine.RegisterCallback<DetachFromPanelEvent>(_ => Sons.I?.Ambiance(false, 0, 0, 0));
            Regie.Cascade(racine);
            return racine;
        }

        static void Boite(VisualElement p, string n, string v)
        {
            var b = El(p, "col", "md-hs"); L(b, n.ToUpperInvariant(), "tiny"); L(b, v, "md-hsv");
        }

        void Quitter() { Jeu.I.Afficher(new Competition()); }

        /* ---------- avant le match ---------- */
        void Avant(SerieDirecte d)
        {
            etape = "pre";
            lec.Placer(Lecture.Engagement(d.U.Starters.Select(id => Jeu.I.C.Pl(id).Nom).ToList(), d.O.Starters.Select(id => Jeu.I.C.Pl(id).Nom).ToList()));
            Analyste(cote, d);
            Regie.Titre(cote, T("u.md.consignes")).style.marginTop = 18;
            Consignes(cote, d.U);
            B(ctl, "▶  " + T("u.md.regarder", ("n", d.Wa + d.Wb + 1)), () => Lancer(d), "go").style.marginRight = 10;
            B(ctl, T("u.md.simserie"), () => { d.SimulerFin(); Fin(d); }, "btn", "g").style.marginRight = 10;
            B(ctl, T("u.md.trio"), () => Regie.Ouvrir("tac"), "btn", "g");
            Sp(ctl); Vues(d);
        }

        /// <summary>analystReport : les titulaires adverses, leur plan de jeu et leur point faible si on les connaît assez.</summary>
        static void Analyste(VisualElement c, SerieDirecte d)
        {
            var C = Jeu.I.C; var o = d.O;
            Regie.Titre(c, T("u.md.analyste"));
            var ps = o.Starters.Select(id => C.Pl(id)).Where(p => p != null).ToList();
            double k = ps.Count > 0 ? ps.Average(p => C.Know(p.Id)) : 0;
            int an = C.SkillOf("analyst");
            foreach (var p in ps)
            {
                var l = El(c, "ligne", "md-pj");
                l.Add(new Portrait(p.Nom, o.Col[0], o.Col[1], 38, p.Id));
                var n = El(l, "col"); n.style.marginLeft = 10; n.style.flexGrow = 1;
                L(n, p.Nom, "gras"); L(n, Regie.Role(o.RoleDe(p.Id) ?? p.Role), "tiny");
                var kn = C.Know(p.Id);
                L(l, kn >= 25 ? MoteurMatch.Ovr(p).ToString() : "?", "ovr", kn >= 25 ? Obc(MoteurMatch.Ovr(p)) : "o3");
            }
            string style = T("tac.o.style." + o.Tac.Style).ToLowerInvariant(), press = T("tac.o.press." + o.Tac.Press).ToLowerInvariant(), demo = T("tac.o.demo." + o.Tac.Demo).ToLowerInvariant();
            L(c, T("u.md.an.plan", ("s", style), ("p", press), ("d", demo)), "petit", "rx-txt").style.marginTop = 12;
            string txt;
            if (k < 25) txt = T("u.md.an.peu");
            else
            {
                var cles = new[] { "aer", "def", "rot", "bst", "tir", "pas" };
                var faible = cles.OrderBy(kk => ps.Average(p => p.A[Attr.Indice(kk)])).First();
                string conseil = faible == "def" || faible == "rot" ? "u.md.an.c.def" : faible == "bst" ? "u.md.an.c.bst" : faible == "aer" ? "u.md.an.c.aer" : "u.md.an.c";
                txt = T("u.md.an.faible", ("a", T("u.md.attr." + faible).ToLowerInvariant())) + " " + T(conseil);
            }
            if (an < 8) txt += " " + T("u.md.an.jeune");
            L(c, txt, "petit", "rx-txt").style.marginTop = 6;
        }

        /// <summary>tacQuick : les cinq réglages du plan de jeu, modifiables sans quitter le match (pris en compte au pas suivant).</summary>
        static void Consignes(VisualElement c, Equipe u)
        {
            foreach (var (k, vals) in Tactique.TACK)
            {
                if (k == "kick") continue;
                L(c, T("tac.n." + k), "tiny").style.marginTop = 8;
                var seg = El(c, "seg", "md-seg"); seg.style.marginTop = 4;
                var bs = new List<Button>();
                foreach (var v in vals)
                {
                    var vv = v; Button b = null;
                    b = B(seg, T($"tac.o.{k}.{v}"), () => { Tactique.Fixer(u.Tac, k, vv); foreach (var x in bs) x.EnableInClassList("on", x == b); Jeu.I.Sauver(); }, "seg-b");
                    if (Tactique.Valeur(u.Tac, k) == v) b.AddToClassList("on");
                    bs.Add(b);
                }
            }
        }

        /* ---------- en direct ---------- */
        /// <summary>Lance la manche suivante de la série en cours (bouton « Regarder la manche »).</summary>
        public static void Regarder() { if (D != null) Lancer(D); }

        static void Lancer(SerieDirecte d)
        {
            d.Commencer(); com.Nouvelle(); repl.Clear();
            etape = "live"; ev = null; debloque = Time.unscaledTime + SKIP_LOCK;
            Jeu.I.Afficher(new MatchDirect(), false);
        }

        void Direct(SerieDirecte d)
        {
            var C = Jeu.I.C;
            var s0 = d.G.S[0].Pl.Select(x => x.P.Nom).ToList(); var s1 = d.G.S[1].Pl.Select(x => x.P.Nom).ToList();
            lec.Placer(ev?.Pos ?? Lecture.Engagement(s0, s1));
            var vit = El(ctl, "ligne", "md-g2");
            L(vit, T("u.md.vitesse").ToUpperInvariant(), "tiny").style.marginRight = 8;
            var seg = El(vit, "seg"); var bs = new List<Button>();
            foreach (var v in new[] { 1, 2, 4 })
            {
                var vv = v; Button b = null;
                b = B(seg, "×" + v, () => { vitesse = vv; lec.Vitesse = vv; foreach (var x in bs) x.EnableInClassList("on", x == b); }, "seg-b");
                if (vitesse == v) b.AddToClassList("on"); bs.Add(b);
            }
            Vues(d);
            Sp(ctl);
            finir = B(ctl, T("u.md.finir"), () => { if (Time.unscaledTime < debloque) return; FinManche(d); }, "btn", "g", "s");
            Regie.Titre(cote, T("u.md.direct"));
            feed = El(cote, "col", "md-feed");
            foreach (var e in d.Feed.Skip(Math.Max(0, d.Feed.Count - 40))) Ligne(e);
            Regie.Titre(cote, T("u.md.consignesdirect")).style.marginTop = 18;
            Consignes(cote, d.U);
            if (ev != null) Hud(ev);
        }

        void Dimensionner(Stade3D st)
        {
            if (image3D?.panel == null) return;
            var r = image3D.worldBound; float k = Screen.width / Mathf.Max(1, image3D.panel.visualTree.layout.width);
            int w = Mathf.RoundToInt(r.width * k), h = Mathf.RoundToInt(r.height * k);
            if (w < 64 || h < 64) return;
            if (st.L != lec)
            {
                // livrée achetée et équipée en Boutique sur les voitures du club (g3Livery) ; inversée si l'adversaire est le club de la livrée
                var sk = Boutique.Equipee(Jeu.I.C); Color? ca = Club(D?.U); Vector2? fa = null;
                if (sk != null && D?.U != null) { ca = Dessin.Couleur(D.O?.Name == sk.N ? sk.C1 : sk.C0); fa = Boutique.Finition(sk.Tier); }
                st.Activer(lec, w, h, ca, Club(D?.O), fa);
            }
            else st.Taille(w, h);
            image3D.style.backgroundImage = Background.FromRenderTexture(st.Rt);
        }

        /// <summary>Choix de la vue (3D ou de haut) et de la caméra du stade (diffusion, ou derrière un de vos joueurs).</summary>
        void Vues(SerieDirecte d)
        {
            var g = El(ctl, "ligne", "md-g2"); g.style.marginLeft = 16;
            L(g, T("u.md.vue").ToUpperInvariant(), "tiny").style.marginRight = 8;
            var seg = El(g, "seg");
            var b3 = B(seg, "3D", () => { vue3D = true; Jeu.I.Afficher(new MatchDirect(), false); }, "seg-b");
            var b2 = B(seg, T("u.md.haut"), () => { vue3D = false; Jeu.I.Afficher(new MatchDirect(), false); }, "seg-b");
            (vue3D && image3D != null ? b3 : b2).AddToClassList("on");
            if (image3D == null || d.G == null) return;
            var gc = El(ctl, "ligne", "md-g2"); gc.style.marginLeft = 16;
            L(gc, T("u.md.camera").ToUpperInvariant(), "tiny").style.marginRight = 8;
            var sc = El(gc, "seg"); var bs = new List<Button>();
            void Choix(string txt, string vue, int k)
            {
                Button b = null;
                b = B(sc, txt, () => { camVue = vue; camVoiture = k; var st = Stade3D.I; if (st != null) { st.Vue = vue; st.CamVoiture = k; } foreach (var x in bs) x.EnableInClassList("on", x == b); }, "seg-b");
                if (camVue == vue && (vue == "tv" || camVoiture == k)) b.AddToClassList("on");
                bs.Add(b);
            }
            Choix(T("u.md.tv"), "tv", -1);
            for (int i = 0; i < d.G.S[0].Pl.Count; i++) Choix(d.G.S[0].Pl[i].P.Nom, "voiture", i);
        }

        void Boucle()
        {
            var d = D; if (d == null) return;
            float now = Time.unscaledTime;
            float dtl = avantTick < 0 ? 0 : Mathf.Min(.05f, now - avantTick); avantTick = now;
            lec.AvecRalenti = vitesse < 4;
            lec.Tick(dtl, now);
            Ambiance();
            if (image3D != null && Stade3D.I != null && Stade3D.I.L == lec)
            {
                var r = image3D.contentRect;
                for (int i = 0; i < 6; i++)
                {
                    var l = noms3D[i]; var c = lec.V[i];
                    if (Stade3D.I.Ecran(i, out var p) && !string.IsNullOrEmpty(c.nom))
                    {
                        if (l.text != c.nom) l.text = c.nom;
                        l.style.left = p.x * r.width - 60; l.style.top = p.y * r.height - 18;
                        l.style.color = i < 3 ? (Color)new Color32(0x9c, 0xc6, 0xff, 0xff) : (Color)new Color32(0xff, 0xcf, 0x9a, 0xff);
                        l.style.display = DisplayStyle.Flex;
                    }
                    else l.style.display = DisplayStyle.None;
                }
            }
            if (banniere != null && banFin > 0 && now > banFin) { banniere.style.display = DisplayStyle.None; banFin = 0; }
            if (castB != null && castFin > 0 && now > castFin) { castB.style.display = DisplayStyle.None; castFin = 0; }
            if (finir != null)
            {
                int r = Mathf.CeilToInt(debloque - now);
                finir.SetEnabled(r <= 0);
                finir.text = r > 0 ? T("u.md.finirN", ("n", r)) : T("u.md.finir");
            }
            if (etape != "live" || d.G == null) return;
            if (tv != null && tv.Bloque(now)) return;
            if (ev != null && now - t0 < dur) return;
            if (lec.RalentiPrevu(now)) return;
            var e = d.Pas();
            if (e == null) { FinManche(d); return; }
            ev = e; t0 = now;
            dur = (float)e.Dur / (3f * vitesse) * (e.Kind == "goal" ? 2.4f : 1f);
            if (e.Kind == "kick") dur = Mathf.Max(dur, 1.2f / vitesse);
            repl[e] = com.Lignes(d.G, e);
            tv?.SurEvenement(e, repl[e]);
            lec.Evenement(e, dur * 1000, now);
            Ligne(e);
            Hud(e);
            Bruit(e);
        }

        /// <summary>frame() du navigateur : foule plus forte quand le ballon approche d'un but, moteurs selon la vitesse, souffle des boosts.</summary>
        void Ambiance()
        {
            var so = Sons.I; if (so == null) return;
            if (etape != "live" || D?.G == null) { so.Ambiance(false, 0, 0, 0); return; }
            int nb = 0; float sp = 0;
            foreach (var c in lec.V) { if (!c.vis) continue; sp += c.s; if (lec.Rapide(c)) nb++; }
            so.Ambiance(true, nb, sp / 6f * 60f, Mathf.Max(0, (Mathf.Abs(lec.Balle.x) - .5f) / .5f));
        }

        /// <summary>Sons d'un événement : bip de l'engagement, touches de balle, arrêts.</summary>
        static void Bruit(Evenement e)
        {
            var so = Sons.I; if (so == null) return;
            switch (e.Kind)
            {
                case "kick": so.Note(660, 660, .16f, .1f, 2); so.Note(660, 660, .16f, .1f, 2, .3f); so.Note(990, 990, .42f, .12f, 2, .6f); break;
                case "save": so.Touche(1); Stade3D.I?.Secouer(e.Sub == "bigsave" ? .25f : .15f); so.Clameur(e.Sub == "bigsave" ? .3f : .16f, 2.2f); break;
                case "prog": so.Touche(e.Sub == "flick" || e.Aer ? 1 : .6f); break;
                case "lost": so.Touche(.8f); break;
                case "miss": so.Vent(); break;
            }
        }

        void Hud(Evenement e)
        {
            var d = D;
            if (e.Sc != null) { scA.text = e.Sc[0].ToString(); scB.text = e.Sc[1].ToString(); }
            horloge.text = e.TEnd > 300 ? "+" + Temps(e.TEnd - 300) : Temps(300 - e.TEnd);
            horlogeS.text = d.G != null && d.G.Ot ? T("u.md.prol") : "";
            if (e.Pos != null)
            {
                boostG.Clear(); boostD.Clear();
                for (int i = 0; i < 6; i++)
                {
                    var q = e.Pos[i]; if (q.Absent) continue;
                    var b = El(i < 3 ? boostG : boostD, "md-bb");
                    L(b, q.Name, "tiny");
                    b.Add(new Barre(q.Vis ? (float)q.Boost : 0, Terrain2D.Equipe[i < 3 ? 0 : 1]));
                }
            }
            if (e.Kind == "goal" || e.Kind == "demo")
            {
                string nom = e.Act?.P?.Nom ?? "";
                banniere.text = e.Kind == "goal" ? T("u.md.but") + "  " + nom : T("u.md.demo") + " · " + nom;
                banniere.EnableInClassList("b", e.Kind == "goal" && e.Goal == 0);
                banniere.EnableInClassList("o", e.Kind == "goal" && e.Goal == 1);
                banniere.EnableInClassList("n", e.Kind == "demo");
                banniere.style.display = DisplayStyle.Flex;
                banFin = Time.unscaledTime + (e.Kind == "goal" ? 2.4f : 1.3f) / Math.Max(1, vitesse * .7f);
            }
            string cap = repl.TryGetValue(e, out var rp) && rp.Count > 0 ? rp[0].Txt : Langue.Coeur(e.Txt);
            if (tv == null && !string.IsNullOrEmpty(cap) && (e.Kind == "goal" || e.Kind == "save" || e.Kind == "demo" || e.Ot))
            {
                castL.text = cap; castB.style.display = DisplayStyle.Flex;
                castFin = Time.unscaledTime + (e.Kind == "goal" ? 5f : 2.6f) / vitesse;
            }
        }

        void Ligne(Evenement e)
        {
            if (feed == null) return;
            if (!repl.TryGetValue(e, out var rp) || rp.Count == 0)
            {
                if (string.IsNullOrEmpty(e.Txt)) return;
                rp = new List<Commentaire.Replique> { new Commentaire.Replique { Txt = Langue.Coeur(e.Txt) } };
            }
            var l = El("ligne-haut", "md-fl");
            if (e.Goal >= 0) l.AddToClassList(e.Goal == 0 ? "gb" : "go2");
            L(l, e.TEnd > 300 ? "+" + Temps(e.TEnd - 300) : Temps(300 - e.TEnd), "md-tm");
            var col = El(l, "col"); col.style.flexShrink = 1; col.style.flexGrow = 1;
            foreach (var x in rp)
            {
                var t = L(col, x.Txt, "petit", "rx-txt");
                if (x.Consultant) { t.AddToClassList("md-an"); t.text = DiffusionTV.Nom(true).ToUpperInvariant() + " · " + x.Txt; }
            }
            feed.Insert(0, l);
            while (feed.childCount > 60) feed.RemoveAt(feed.childCount - 1);
        }

        /// <summary>Couleur principale d'un club (livrée des voitures).</summary>
        static Color? Club(Coeur.Moteur.Equipe e) => e?.Col != null && e.Col.Length > 0 && !string.IsNullOrEmpty(e.Col[0]) ? Dessin.Couleur(e.Col[0]) : (Color?)null;

        static string Temps(double s) { int x = (int)Math.Max(0, Math.Round(s)); return $"{x / 60}:{x % 60:00}"; }

        void FinManche(SerieDirecte d)
        {
            d.FinirManche();
            etape = "post"; ev = null;
            Jeu.I.Sauver();
            Jeu.I.Afficher(new MatchDirect(), false);
        }

        /* ---------- après la manche ---------- */
        void Apres(SerieDirecte d)
        {
            var g = d.Last; var x0 = d.Manches.Last();
            bool fini = d.Finie;
            lec.Placer(Lecture.Engagement(g.S[0].Pl.Select(x => x.P.Nom).ToList(), g.S[1].Pl.Select(x => x.P.Nom).ToList()));
            banniere.text = fini ? (d.Wa > d.Wb ? T("u.pq.victoire") : T("u.pq.defaite")).ToUpperInvariant() + $"   {d.Wa} – {d.Wb}" : T("u.md.finmanche", ("n", d.Games.Count)) + $"   {g.Sc[0]} – {g.Sc[1]}";
            banniere.AddToClassList(fini ? (d.Wa > d.Wb ? "b" : "o") : "n");
            banniere.style.display = DisplayStyle.Flex;

            Regie.Titre(cote, T("u.md.mancheres", ("n", d.Games.Count), ("a", g.Sc[0]), ("b", g.Sc[1])) + (g.Ot ? " " + T("u.md.ot") : ""));
            var kp = El(cote, "kpis", "md-kpis");
            double pos = g.Pt[0] / Math.Max(1, g.Pt[0] + g.Pt[1]);
            foreach (var (v, n) in new[] { ($"{g.Shots[0]}–{g.Shots[1]}", T("u.md.tirs")), (Math.Round(pos * 100) + " %", T("u.md.possession")), ($"{g.Dm[0]}–{g.Dm[1]}", T("u.md.demos")) })
            { var k = El(kp, "kpi"); L(k, v, "kpi-v"); L(k, n, "tiny"); }
            var pq = El(cote, "col", "md-pq");
            L(pq, g.Sc[0] > g.Sc[1] ? T("u.pq.gagne") : T("u.pq.perdu"), "titre-2");
            BilanSerie.Raisons(pq, g, x0.Evs, d.U.Tac);
            Stats(cote, g, d);
            if (!fini) { Regie.Titre(cote, T("u.md.ajust")).style.marginTop = 18; Consignes(cote, d.U); }

            if (fini)
            {
                L(ctl, (d.Wa > d.Wb ? T("u.md.serieg") : T("u.md.seriep")) + $" {d.Wa}–{d.Wb}", "md-res", d.Wa > d.Wb ? "good" : "bad");
                Sp(ctl);
                var b = B(ctl, T("u.md.suite") + "  →", () => Fin(d), "go");
                b.schedule.Execute(() => b.Focus()).StartingIn(60);
            }
            else
            {
                var b = B(ctl, "▶  " + T("u.md.regarder", ("n", d.Games.Count + 1)), () => Lancer(d), "go"); b.style.marginRight = 10;
                B(ctl, T("u.md.simfin"), () => { d.SimulerFin(); Fin(d); }, "btn", "g");
                b.schedule.Execute(() => b.Focus()).StartingIn(60);
            }
        }

        static void Stats(VisualElement c, Manche g, SerieDirecte d)
        {
            var t = El(c, "col", "md-stats"); t.style.marginTop = 16;
            var en = El(t, "ligne", "md-sl", "md-se");
            var nn = L(en, T("u.md.joueur"), "tiny"); nn.style.flexGrow = 1;
            foreach (var k in new[] { "b", "p", "a", "t", "d" }) L(en, T("u.md.c." + k), "tiny", "md-num");
            L(en, T("u.md.note"), "tiny", "md-num");
            for (int i = 0; i < 2; i++)
            {
                var sd = g.S[i];
                L(t, (i == 0 ? d.U.Name : d.O.Name).ToUpperInvariant(), "tiny", i == 0 ? "md-cb" : "md-co").style.marginTop = 8;
                foreach (var x in sd.Pl.Concat(sd.Sortis))
                {
                    var l = El(t, "ligne", "md-sl");
                    var n = El(l, "ligne"); n.style.flexGrow = 1; n.style.flexShrink = 1;
                    L(n, x.P.Nom, "petit", "gras");
                    if (x.Sortie != null) L(n, T("u.md.sorti"), "tiny").style.marginLeft = 6;
                    else if (x.Entree != null) L(n, T("u.md.entre"), "tiny").style.marginLeft = 6;
                    if (g.Mvp == x) L(n, "MVP", "tag", "md-mvp").style.marginLeft = 6;
                    foreach (var v in new[] { x.St.G, x.St.As, x.St.Sv, x.St.Sh, x.St.Dm }) L(l, v.ToString(), "petit", "md-num");
                    var r = L(l, x.Rt.ToString("0.0"), "petit", "md-num", "gras");
                    if (x.Rt >= 7.5) r.AddToClassList("good"); else if (x.Rt < 5.5) r.AddToClassList("bad");
                }
            }
        }

        /// <summary>finishSeries, puis le bilan de la série.</summary>
        static void Fin(SerieDirecte d)
        {
            var r = d.Terminer();
            if (r != null) Profil.Enregistrer(d.Games, d.Wa > d.Wb);
            D = null; etape = "pre"; ev = null;
            Jeu.I.Sauver();
            if (r != null) Jeu.I.Afficher(new BilanSerie(r, () => new Competition()));
            else Jeu.I.Afficher(new Competition());
        }
    }
}
