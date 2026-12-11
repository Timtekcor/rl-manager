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
    /// Tactique (js/ecrans/equipe.js, vTac) : effectif et rôles, équipes 2c2 et 1c1, trio sur le terrain avec ses ententes,
    /// et plan de jeu (tempo, pression, boost, style, démos, kickoff).
    /// </summary>
    public sealed class Tactique : Ecran
    {
        static readonly string[] RK = { "PM", "FI", "AN", "EL", "PO" };
        internal static readonly (string k, string[] v)[] TACK =
        {
            ("tempo", new[] { "0", "1", "2" }), ("press", new[] { "0", "1", "2" }), ("boost", new[] { "0", "1", "2" }),
            ("style", new[] { "pass", "solo", "mix", "aer", "long" }), ("demo", new[] { "0", "1", "2" }), ("kick", new[] { "std", "cheat", "fake" }),
        };
        /// <summary>Place de chaque rôle sur le terrain, en % (RPOS).</summary>
        static readonly Dictionary<string, Vector2> RPOS = new Dictionary<string, Vector2> { ["PM"] = new Vector2(56, 50), ["FI"] = new Vector2(76, 32), ["AN"] = new Vector2(26, 50), ["EL"] = new Vector2(64, 72), ["PO"] = new Vector2(42, 30) };

        public override VisualElement Construire()
        {
            var j = Jeu.I; var C = j.C; var S = C.S; var u = C.U();
            var racine = El("col", "bureau", "eb-tac");
            Regie.Entete(racine, C, u, "tac");
            Eb.Compact(racine); // passe 11 : à 1280×720, titre plus bas
            var ec = new ScrollView { verticalScrollerVisibility = ScrollerVisibility.Hidden, horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            ec.AddToClassList("ecran"); ec.AddToClassList("eb-defile"); racine.Add(ec);

            // passe 21 (jury 20) : héros en tête : la synergie du trio (qui quitte le titre de la carte Trio : une seule place), son
            // rang dans la région et sa jauge
            int syn = C.M.TrioSyn(u);
            var hr = Eb.Heros(ec, u, T("onglet.tac"), T("tac.d"), "tac-syn", syn, null, "/ 100", T("bur.k.synergie"));
            if (syn > 0) Eb.Contexte(hr, Eb.RangRegion(C, u, t => C.M.TrioSyn(t)));
            var jz = Eb.Jauge(hr.Visuel, syn, 100, Dessin.Club); jz.AddToClassList("eb-heros-jauge");
            hr.Fin();

            // jury 13 : « trois colonnes qui défilent chacune » (2 chevrons à 1600×900, 3 à 720p) : UN seul défilement, celui de la
            // page. Les colonnes sont compactées pour tenir à 1600×900 (synergie à côté des ententes, plan de jeu en lignes
            // « libellé + choix ») ; à 720p la page défile et le pli propre commun (Densite) repousse sous le pli le bloc coupé
            // (ligne de l'effectif, option du plan, ligne de format : classe ds-pli)
            var tx = El(ec, "ligne-haut", "eb-tac-rangee");
            Effectif(El(tx, "col", "tx-g"), C, u);
            // jury 7 : la carte 2c2 / 1c1 était coupée sous l'effectif : elle passe sous le terrain, en lignes compactes
            var m = El(tx, "col", "tx-m");
            Terrain(m, C, u);
            Formats(m, C, u);
            Plan(El(tx, "col", "tx-d"), u);
            Regie.Cascade(racine); Eb.EtatFinal(racine);
            return racine;
        }

        static void Recharger() { Jeu.I.Sauver(); Jeu.I.Afficher(new Tactique(), false); }

        /* ---------- effectif et rôles ---------- */
        static void Effectif(VisualElement col, Carriere C, Equipe u)
        {
            var j = Jeu.I;
            var c = El(col, "carte");
            Regie.Titre(c, T("tac.effectif"));
            foreach (var id in Eb.Ordre(C, u)) // jury 10 : même ordre qu'au Garage et à l'Entraînement
            {
                var p = C.Pl(id); bool on = u.Starters.Contains(id); var r = u.RoleDe(id) ?? p.Role;
                // jury 5 (D8) : plus de fond orange plein sur les titulaires (on aurait dit trois sélections) : carte neutre et badge
                var l = El(c, "tx-ligne", "eb-txl", "ds-pli"); if (on) l.AddToClassList("on");
                var h = El(l, "ligne");
                h.Add(new Portrait(p.Nom, u.Col[0], u.Col[1], Medaillon.M, p.Id));
                Composants.Ellipse(L(h, p.Nom, "gras")).style.marginLeft = 10;
                if (on) L(h, T("tac.titulaire"), "tag", "etat-good", "eb-txl-tit").style.marginLeft = 8;
                Sp(h);
                Composants.PastilleNote(h, MoteurMatch.Ovr(p, u.RoleDe(id)));
                var bt = B(h, on ? T("tac.banc") : T("tac.titulaire"), () => Titulaire(C, u, id), "btn", "s", on ? "g" : "x");
                bt.style.marginLeft = 10; bt.style.minWidth = 96; Eb.Fixe(bt);
                var roles = El(l, "tx-roles");
                string Libelle(string x) => Regie.Role(x) + (x == p.Role ? " " + T("tac.naturel") : "");
                var lib = L(l, Libelle(r), "t-legende", "eb-tac-role");
                foreach (var rr in RK)
                {
                    var k = rr;
                    // jury 7 : sélection à la couleur d'accent (plus vert pour AN, bleu pour PM) et nom complet du rôle au survol et au focus
                    var b = B(roles, rr, () => { u.Role[id] = k; Recharger(); }, "tx-role", "r-" + rr, "eb-role");
                    b.tooltip = Libelle(rr);
                    if (rr == r) b.AddToClassList("on");
                    if (rr == p.Role) L(b, "•", "tx-nat");
                    void Voir(bool oui) { lib.text = Typo(oui && k != r ? T("u.eb.tac.apercu") + " " + Libelle(k) : Libelle(r)); lib.EnableInClassList("eb-survol", oui && k != r); }
                    b.RegisterCallback<PointerEnterEvent>(_ => Voir(true)); b.RegisterCallback<PointerLeaveEvent>(_ => Voir(false));
                    b.RegisterCallback<FocusInEvent>(_ => Voir(true)); b.RegisterCallback<FocusOutEvent>(_ => Voir(false));
                }
                lib.BringToFront();
            }
            // jury 7 : les sigles ont une légende écrite, une fois pour toutes
            var lg = El(c, "ligne", "eb-tac-leg");
            // jury 24 (n° 6) : à 720p la légende passait sous le fondu : en compact, noms courts (« Ancre », « Électron ») serrés sur une
            // ligne et demie, la légende entière en infobulle ; les deux formes sont construites, l'USS choisit (.eb-compact / .compact)
            foreach (var rr in RK)
            {
                var e = El(lg, "ligne", "eb-tac-leg-e"); L(e, rr, "eb-tac-leg-s"); L(e, Regie.Role(rr), "t-legende", "eb-tac-leg-l");
                L(e, Langue.Existe("u.eb.role.court." + rr) ? T("u.eb.role.court." + rr) : Regie.Role(rr), "t-legende", "eb-tac-leg-c");
            }
            lg.tooltip = string.Join("\n", RK.Select(rr => rr + " : " + Regie.Role(rr)));
            // jury 9 : le conseil « trois rôles différents » restait muet quand deux titulaires jouent Ancre défensive : alerte écrite
            var al = Eb.AlerteRoles(c, Eb.Synergie(C, u)); if (al != null) al.style.marginTop = 10;
            // jury 12 : le conseil redisait l'alerte et passait sous le pli : en infobulle de l'alerte quand elle est là
            if (al != null) al.tooltip = T("tac.conseil");
            else { var cs = L(c, T("tac.conseil"), "tiny", "mute", "eb-tac-conseil"); cs.style.marginTop = 8; cs.style.whiteSpace = WhiteSpace.Normal; lg.tooltip += "\n\n" + T("tac.conseil"); }
        }

        static void Titulaire(Carriere C, Equipe u, string id)
        {
            var j = Jeu.I;
            if (u.Starters.Contains(id)) u.Starters = u.Starters.Where(x => x != id).ToList();
            else
            {
                if (u.Starters.Count >= 3) { j.Toast(T("u.tac.retirer")); return; }
                int imp = u.Starters.Count(x => Carriere.IsImport(C.Pl(x), u));
                if (Carriere.IsImport(C.Pl(id), u) && imp >= 1) { j.Toast(T("gar.unimport")); return; }
                u.Starters.Add(id);
            }
            Recharger();
        }

        /* ---------- équipes 2c2 et 1c1 (fmtCard) ---------- */
        static void Formats(VisualElement col, Carriere C, Equipe u)
        {
            var S = C.S;
            // passe 22 (jury 21, n° 6 : « Équipes 2v2 et 1v1 » vide au-dessus du pli à 1600×900) : ses lignes étaient repoussées une à
            // une sous le pli et le titre restait seul dans un cadre vide : la carte est un bloc insécable (ds-pli), entière au-dessus
            // du pli ou entière dessous (ds-pli-large : jusqu'à 230 px de vide toléré sous le terrain, la suite se lit à défiler)
            var c = El(col, "carte", "eb-tac-fmt", "ds-pli", "ds-pli-large"); c.style.marginTop = 12;
            Regie.Titre(c, T("gar.f.titre"));
            c.tooltip = T("gar.f.d");
            foreach (int n in new[] { 2, 1 })
            {
                List<string> pk = S.Picks != null && S.Picks.TryGetValue(n, out var x) && x != null && x.Count == n ? x : null;
                var cur = pk ?? Defaut(C, u, n);
                // une ligne par format : sigle, joueurs, puis le mode (Auto ou votre choix)
                var h = El(c, "ligne", "eb-tac-fl");
                L(h, $"{n}c{n}", "gx-v", "petit-v", "eb-tac-fn");
                var bs = El(h, "ligne", "eb-tac-fj");
                var fin = El(h, "ligne", "eb-tac-fm");
                L(fin, pk != null ? T("gar.f.choix") : T("u.eb.tac.auto"), "t-legende").tooltip = pk != null ? null : T("gar.f.auto");
                if (pk != null) Eb.Fixe(B(fin, T("gar.f.autob"), () => { S.Picks.Remove(n); Recharger(); }, "btn", "g", "s")).style.marginLeft = 8;
                foreach (var id in Eb.Ordre(C, u))
                {
                    var pid = id; int nn = n;
                    var b = Eb.Fixe(B(bs, C.Pl(id).Nom, () => Choisir(C, u, nn, pid), "btn", "s", cur.Contains(id) ? "x" : "g"));
                    b.style.marginRight = 6; b.style.marginBottom = 2; b.style.marginTop = 2;
                    if (cur.Contains(id)) b.AddToClassList("choisi");
                }
            }
        }

        /// <summary>lineup(u, n) sans choix : les n meilleurs titulaires.</summary>
        static List<string> Defaut(Carriere C, Equipe u, int n) =>
            TriJs.Trier(u.Starters.ToList(), (a, b) => MoteurMatch.Ovr(C.Pl(b), u.RoleDe(b)) - MoteurMatch.Ovr(C.Pl(a), u.RoleDe(a))).Take(n).ToList();

        static void Choisir(Carriere C, Equipe u, int n, string id)
        {
            var S = C.S;
            S.Picks = S.Picks ?? new Dictionary<int, List<string>>();
            var l = (S.Picks.TryGetValue(n, out var x) && x != null && x.Count == n ? x : Defaut(C, u, n)).Where(i => u.Roster.Contains(i)).ToList();
            if (l.Contains(id)) { Jeu.I.Toast(T(n == 1 ? "gar.f.autre1" : "gar.f.autren")); return; }
            l.Add(id); while (l.Count > n) l.RemoveAt(0);
            S.Picks[n] = l; Recharger();
        }

        /* ---------- trio sur le terrain ---------- */
        static void Terrain(VisualElement col, Carriere C, Equipe u)
        {
            var c = El(col, "carte");
            Regie.Titre(c, T("tac.trio")); // passe 21 : la synergie est dans le héros de l'écran

            var terrain = El(c, "tx-terrain");
            terrain.Add(new Pelouse(u.Col[0]));
            var used = new Dictionary<string, int>(); var nr = new Dictionary<string, int>();
            foreach (var id in u.Starters) { var r = u.RoleDe(id) ?? C.Pl(id).Role; nr[r] = nr.TryGetValue(r, out var v) ? v + 1 : 1; }
            foreach (var id in u.Starters)
            {
                var p = C.Pl(id); var r = u.RoleDe(id) ?? p.Role; var pos = RPOS[r];
                int k = used[r] = (used.TryGetValue(r, out var v) ? v : 0) + 1; float cc = (k - 1) - (nr[r] - 1) / 2f;
                // jury 9 : deux jetons du même rôle se touchaient (étiquette sur le portrait) : écart vertical plus grand
                // jury 10 : deux Ancres à deux hauteurs « sans raison visible » : même colonne, une aile chacune, écrite sous le rôle
                // jury 11 : « aile droite » coupée par le bord du terrain, étiquettes de Lynek et Lumux empilées : deux jetons du même
                // rôle à 30 % et 70 % de la hauteur, le rôle court et l'aile sur UNE étiquette, et les étiquettes du jeton du haut
                // passent AU-DESSUS de son portrait (plus rien entre les deux jetons, rien qui déborde en bas)
                float x = pos.x, y = Mathf.Clamp(pos.y + cc * 30, 8, 92); // jury 12 : 35 % et 65 % : « AN · aile gauche » n'est plus sur la ligne de touche
                var tok = El(terrain, "tx-tok");
                tok.style.left = Length.Percent(x); tok.style.top = Length.Percent(y);
                tok.Add(new Portrait(p.Nom, u.Col[0], u.Col[1], 54, p.Id));
                L(tok, p.Nom, "tx-tok-n");
                if (nr[r] > 1)
                {
                    // jury 23 (n° 6) : « AN · aile gauche » débordait de sa pastille : forme courte « AN · G », la longue en infobulle
                    string ak = cc < 0 ? "u.eb.tac.aile.g" : cc > 0 ? "u.eb.tac.aile.d" : "u.eb.tac.aile.a";
                    var et = L(tok, r + " · " + T(ak + "c"), "tag", "r-" + r, "eb-tac-aile2");
                    et.tooltip = Regie.Role(r) + " · " + T(ak);
                    if (cc < 0) tok.AddToClassList("eb-tok-haut");
                }
                else L(tok, Regie.Role(r), "tag", "r-" + r);
            }
            int imp = u.Starters.Count(id => Carriere.IsImport(C.Pl(id), u));
            if (imp > 1) L(c, T("tac.imports"), "bad", "petit").style.marginTop = 10;
            if (u.Starters.Count == 3)
            {
                // jury 9 : « 55 » à côté de paires à 41, 58 et 51 : les ententes de paires (même arrondi que le moteur), puis la
                // décomposition du total, qui vient de MoteurMatch.TrioSyn (la même source que le Garage et le Bureau)
                // jury 10 : « Moyenne 50 » puis « ententes 38 » à 100 px d'écart : la même présentation qu'au Garage, le total du
                // moteur (MoteurMatch.TrioSyn) décomposé ligne à ligne avec sa pondération, les paires libellées comme des ententes
                // jury 13 : synergie coupée sous le pli : à 1600×900 ententes et calcul côte à côte (comme au Garage), l'un sous
                // l'autre seulement en compact (colonne trop étroite)
                // jury 15 (n° 1) : la largeur réelle décide (Eb.SYN_LARGE_MIN), plus l'état compact mémorisé de l'écran précédent
                var tz = Eb.SynergieTrio(c, C, u, true); if (tz != null) tz.style.marginTop = 12;
                // jury 16 (n° 3) : à 720p le calcul passait encore sous le pli : forme courte (ententes côte à côte, calcul en
                // équation sur une ligne), seule visible en compact ; la forme longue reste à 1600×900 (USS)
                var tc = Eb.SynergieCourte(c, C, u); if (tc != null) tc.style.marginTop = 10;
            }
        }

        /* ---------- plan de jeu ---------- */
        static void Plan(VisualElement col, Equipe u)
        {
            var c = El(col, "carte");
            Regie.Titre(c, T("tac.plan"));
            foreach (var (k, vals) in TACK)
            {
                var bloc = El(c, "tx-plan", "ds-pli");
                // jury 13 : style d'attaque coupé sous le pli : le libellé à gauche de ses choix (une ligne de moins par option)
                var lt = El(bloc, "ligne", "eb-tac-pl");
                L(lt, T("tac.n." + k), "gras", "eb-tac-pn");
                // jury 5 : « Mixt/e » coupé : les cinq styles d'attaque passent sur deux lignes de pastilles entières
                var seg = El(lt, "seg", "eb-tac-ps");
                if (vals.Length > 3) seg.AddToClassList("eb-seg-32"); // jury 8 : 5 styles en pastilles séparées sur 2 colonnes, avec gouttières (la grille 3 + 2 était collée)
                string cur = Valeur(u.Tac, k);
                // jury 5 : l'aide décrivait une autre option que celle choisie : elle décrit l'option choisie, et l'option survolée
                // seulement pendant le survol, dans un style distinct (« Aperçu »)
                var aide = L(bloc, Aide(k, cur), "t-legende", "eb-tac-aide");
                foreach (var v in vals)
                {
                    var vv = v; var kk = k;
                    var b = B(seg, T($"tac.o.{k}.{v}"), () => { Fixer(u.Tac, kk, vv); Recharger(); }, "seg-b");
                    if (cur == v) b.AddToClassList("on");
                    if (vals.Length > 3 && vals.Length % 2 == 1 && v == vals[vals.Length - 1]) b.AddToClassList("eb-seg-seul"); // jury 9 : plus de « Tirs de loin » pleine largeur
                    b.tooltip = Aide(k, v);
                    b.RegisterCallback<PointerEnterEvent>(_ => { if (vv == cur) return; aide.text = Typo(T("u.eb.tac.apercu") + " " + Aide(kk, vv)); aide.AddToClassList("eb-survol"); });
                    b.RegisterCallback<PointerLeaveEvent>(_ => { aide.text = Typo(Aide(kk, cur)); aide.RemoveFromClassList("eb-survol"); });
                    b.RegisterCallback<FocusInEvent>(_ => { if (vv == cur) return; aide.text = Typo(T("u.eb.tac.apercu") + " " + Aide(kk, vv)); aide.AddToClassList("eb-survol"); });
                    b.RegisterCallback<FocusOutEvent>(_ => { aide.text = Typo(Aide(kk, cur)); aide.RemoveFromClassList("eb-survol"); });
                }
            }
        }

        /// <summary>Description d'une option du plan de jeu (u.eb.tac.k.v), ou l'aide générale de la ligne si elle manque.</summary>
        internal static string Aide(string k, string v) => Langue.Existe($"u.eb.tac.{k}.{v}") ? T($"u.eb.tac.{k}.{v}") : T("tac.dd." + k);

        internal static string Valeur(Coeur.Moteur.Tactique t, string k) =>
            k == "tempo" ? t.Tempo.ToString() : k == "press" ? t.Press.ToString() : k == "boost" ? t.Boost.ToString() : k == "demo" ? t.Demo.ToString() : k == "style" ? t.Style : t.Kick;

        internal static void Fixer(Coeur.Moteur.Tactique t, string k, string v)
        {
            switch (k)
            {
                case "tempo": t.Tempo = int.Parse(v); break;
                case "press": t.Press = int.Parse(v); break;
                case "boost": t.Boost = int.Parse(v); break;
                case "demo": t.Demo = int.Parse(v); break;
                case "style": t.Style = v; break;
                default: t.Kick = v; break;
            }
        }
    }

    /// <summary>Terrain vu de dessus (minip du navigateur) : pelouse rayée, lignes, buts aux couleurs des deux camps.</summary>
    public sealed class Pelouse : VisualElement
    {
        readonly Color club;
        public Pelouse(string col0) { club = Dessin.Couleur(col0, Dessin.Club); pickingMode = PickingMode.Ignore; AddToClassList("plein"); generateVisualContent += Dessiner; }

        void Dessiner(MeshGenerationContext mgc)
        {
            var r = contentRect; if (r.width < 2) return; float w = r.width, h = r.height; var p = mgc.painter2D;
            var a = new Color32(0x14, 0x3a, 0x2a, 0xff); var b = new Color32(0x17, 0x44, 0x31, 0xff);
            int bandes = 10;
            for (int i = 0; i < bandes; i++) Dessin.Degrade(mgc, new Rect(w * i / bandes, 0, w / bandes + 1, h), i % 2 == 0 ? (Color)a : b, i % 2 == 0 ? (Color)a : b, i % 2 == 0 ? (Color)a : b, i % 2 == 0 ? (Color)a : b);
            Dessin.Degrade(mgc, new Rect(0, 0, w, h * .5f), new Color(0, 0, 0, .25f), new Color(0, 0, 0, .25f), Color.clear, Color.clear);
            float m = w * .05f, top = h * .04f;
            p.strokeColor = new Color(1, 1, 1, .45f); p.lineWidth = 2;
            p.BeginPath(); p.MoveTo(new Vector2(m, top)); p.LineTo(new Vector2(w - m, top)); p.LineTo(new Vector2(w - m, h - top)); p.LineTo(new Vector2(m, h - top)); p.ClosePath(); p.Stroke();
            p.BeginPath(); p.MoveTo(new Vector2(w / 2, top)); p.LineTo(new Vector2(w / 2, h - top)); p.Stroke();
            p.BeginPath(); p.Arc(new Vector2(w / 2, h / 2), h * .12f, Angle.Degrees(0), Angle.Degrees(360)); p.Stroke();
            float sw = w * .09f, sh = h * .32f;
            p.BeginPath(); p.MoveTo(new Vector2(m, h / 2 - sh / 2)); p.LineTo(new Vector2(m + sw, h / 2 - sh / 2)); p.LineTo(new Vector2(m + sw, h / 2 + sh / 2)); p.LineTo(new Vector2(m, h / 2 + sh / 2)); p.Stroke();
            p.BeginPath(); p.MoveTo(new Vector2(w - m, h / 2 - sh / 2)); p.LineTo(new Vector2(w - m - sw, h / 2 - sh / 2)); p.LineTo(new Vector2(w - m - sw, h / 2 + sh / 2)); p.LineTo(new Vector2(w - m, h / 2 + sh / 2)); p.Stroke();
            Dessin.Degrade(mgc, new Rect(m - 10, h / 2 - h * .12f, 10, h * .24f), Dessin.A(Dessin.Bleu, .7f), Dessin.A(Dessin.Bleu, .7f), Dessin.A(Dessin.Bleu, .7f), Dessin.A(Dessin.Bleu, .7f));
            Dessin.Degrade(mgc, new Rect(w - m, h / 2 - h * .12f, 10, h * .24f), Dessin.A(club, .7f), Dessin.A(club, .7f), Dessin.A(club, .7f), Dessin.A(club, .7f));
        }
    }
}
