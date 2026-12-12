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
        /// <summary>P15 : vitesse « moments clés seulement » (le direct saute jusqu'au prochain but ou moment clé).</summary>
        static bool sautMc;
        /// <summary>Pour les captures : ouvrir la fenêtre du temps mort dès l'affichage du direct.</summary>
        public static bool TempsMortAuDebut;
        /// <summary>Pour les captures et l'autopilote : vitesse « moments clés seulement ».</summary>
        public static bool MomentsCles { get => sautMc; set { sautMc = value; if (value) vitesse = 1; } }
        static Evenement ev;
        /// <summary>Captures (-ralenti) : événements déjà joués par le cœur, montrés avant de reprendre la manche (les derniers avant un but).</summary>
        public static readonly Queue<Evenement> Rejeu = new Queue<Evenement>();
        /// <summary>Score affiché avant les événements rejoués : celui de la manche, moins les buts encore à montrer.</summary>
        static int[] ScoreAvantRejeu(int[] sc)
        {
            var r = (int[])sc.Clone();
            foreach (var e in Rejeu) if (e.Kind == "goal" && e.Goal >= 0 && e.Goal < 2) r[e.Goal] = Math.Max(0, r[e.Goal] - 1);
            return r;
        }
        /// <summary>Commentateur et consultant (u.cast.*), et leurs répliques pour chaque événement regardé.</summary>
        static readonly Commentaire com = new Commentaire();
        static readonly Dictionary<Evenement, List<Commentaire.Replique>> repl = new Dictionary<Evenement, List<Commentaire.Replique>>();
        static float t0, dur, debloque;
        const float SKIP_LOCK = 30;

        /// <summary>Vue du match : le stade 3D, ou le terrain vu de haut (repli, ou choix du joueur) ; caméra du stade.</summary>
        static bool vue3D = true;
        static string camVue = "tv"; static int camVoiture = -1;
        readonly Lecture lec = new Lecture();
        /// <summary>P23 : clip GIF du ralenti (ClipBut.cs) et son bouton, visible pendant le ralenti et un moment après.</summary>
        EnregistreurClip clip;
        Button clipBtn;
        /// <summary>Pour les captures : vue 3D ou de haut, caméra de diffusion ou derrière la voiture k.</summary>
        public static void Choisir(bool en3D, string vue, int k) { vue3D = en3D; camVue = vue; camVoiture = k; }
        Terrain2D terrain;
        VisualElement image3D;
        /// <summary>Cadre de l'image du match (3D ou de haut) : les fenêtres Temps mort et Moment clé s'y centrent.</summary>
        VisualElement sceneM;
        readonly Label[] noms3D = new Label[6];
        readonly (int i, float x, float y)[] posNoms = new (int, float, float)[6];
        /// <summary>Du plus bas à l'écran au plus haut.</summary>
        readonly float[] nomsA = new float[6];
        /// <summary>Largeur de la plaque d'un pseudo à l'écran : mesurée une fois affichée, estimée avant (12 px gras, ~7,5 px par lettre + marges).</summary>
        float LargeurNom(int i) { var l = noms3D[i]; float w = l.resolvedStyle.width; return w > 4 && !float.IsNaN(w) ? w : l.text.Length * 7.5f + 14; }
        /// <summary>Hauteur de la plaque d'un pseudo (mesurée une fois affichée, 22 px avant).</summary>
        float HauteurNom(int i) { float h = noms3D[i].resolvedStyle.height; return h > 4 && !float.IsNaN(h) ? h : 22f; }
        /// <summary>Jury 3 : zones (coordonnées du panneau) des couches d'interface posées sur l'image, où aucun pseudo ne doit passer.</summary>
        readonly Rect[] caches = new Rect[12];
        static readonly string[] COUCHES = { "md-bug", "md-tiroir", "tv-duo", "md-boosts", "md-ctl-direct", "tv-live", "md-ban", "md-clip", "ec-dx-reg", "md-cast" }; // passe 18 (jury 17, n° 8) : le bandeau du commentaire aussi
        /// <summary>Passe 15 : la plaque centrée en (x, y), de largeur w et hauteur h, ne touche aucune plaque déjà posée (indices &lt; a).</summary>
        bool NomLibre(int a, float x, float y, float w, float h)
        {
            for (int b = 0; b < a; b++)
            {
                if (posNoms[b].y < -9000) continue;
                float wb = LargeurNom(posNoms[b].i), hb = HauteurNom(posNoms[b].i);
                if (Mathf.Abs(posNoms[b].x - x) < (w + wb) / 2 + 6 && Mathf.Abs(posNoms[b].y - y) < (h + hb) / 2 + 3) return false;
            }
            return true;
        }

        /// <summary>
        /// Passe 17 (jury 16, n° 8) : abscisse de la plaque i (centre x, bas y) décalée de côté juste assez pour ne plus toucher le disque
        /// du ballon (centre bx, by, rayon rb, pixels du panneau) ; inchangée si elle ne le touche pas.
        /// </summary>
        float HorsBallon(int i, float x, float y, float bx, float by, float rb, float largeur)
        {
            float wa = LargeurNom(i), ha = HauteurNom(i);
            // demi-corde du disque dans la bande verticale de la plaque (y - ha .. y)
            float dy = by < y - ha ? (y - ha) - by : by > y ? by - y : 0;
            if (dy >= rb) return x;
            float corde = Mathf.Sqrt(rb * rb - dy * dy), ecart = wa / 2 + corde + 4;
            if (Mathf.Abs(x - bx) >= ecart) return x;
            float sens = x >= bx ? 1 : -1;
            float xs = bx + sens * ecart;
            if (xs - wa / 2 < 4 || xs + wa / 2 > largeur - 4) xs = bx - sens * ecart;
            if (xs - wa / 2 < 4 || xs + wa / 2 > largeur - 4) return x; // aucun côté libre : la plaque reste au-dessus du toit, devant le ballon
            return xs;
        }

        int Caches()
        {
            int n = 0;
            if (sceneM == null) return 0;
            foreach (var c in sceneM.Children())
            {
                if (n >= caches.Length) break;
                if (c == image3D || c.resolvedStyle.display == DisplayStyle.None || c.resolvedStyle.opacity < .05f) continue;
                bool couche = false;
                foreach (var k in COUCHES) if (c.ClassListContains(k)) { couche = true; break; }
                if (!couche) continue;
                // tiroir et bandeau du commentaire : seulement quand ils sont sortis (.on)
                if ((c.ClassListContains("md-tiroir") || c.ClassListContains("tv-duo")) && !c.ClassListContains("on")) continue;
                var r = c.worldBound; if (r.width < 1 || r.height < 1 || float.IsNaN(r.width)) continue;
                caches[n++] = r;
            }
            return n;
        }
        bool SousPanneau(Rect plaque, int n)
        {
            for (int k = 0; k < n; k++) if (caches[k].Overlaps(plaque)) return true;
            return false;
        }
        static readonly IComparer<(int i, float x, float y)> ParY = Comparer<(int i, float x, float y)>.Create((a, b) => b.y.CompareTo(a.y));
        /// <summary>Jury 4 : priorité d'un pseudo à l'écran (plus petit = placé d'abord) : voiture suivie, puis distance au ballon.</summary>
        readonly float[] nomsP = new float[6];
        IComparer<(int i, float x, float y)> parPrioriteC;
        IComparer<(int i, float x, float y)> parPriorite => parPrioriteC ??= Comparer<(int i, float x, float y)>.Create((a, b) => nomsP[a.i].CompareTo(nomsP[b.i]));
        float avantTick = -1;
        Label scA, scB, horloge, horlogeS, banniere, castL;
        VisualElement boostG, boostD, feed, ctl, cote, castB, actH;
        /// <summary>Colonne de droite en direct : deux onglets (consignes, fil du match) au lieu de trois blocs empilés.</summary>
        static string ongletCote = "cons";
        Button ongFil;
        Button finir, tmBtn;
        float banFin, castFin;
        CartonBut carton;
        /// <summary>Dernier but vu (rappel dans la bande du ralenti).</summary>
        Evenement dernierBut;
        /// <summary>Habillage TV (P16) : entrée des équipes, duo de casters, ralenti multi-angles, stats télé, homme du match.</summary>
        DiffusionTV tv;
        /// <summary>P15 : barre d'élan (part bleue = votre équipe), fenêtre de décision ouverte (tm ou mc), consignes individuelles.</summary>
        VisualElement elanB, elanF, consJ;
        string fen;

        /// <summary>La série du joueur dans le tournoi en cours, reprise si elle est déjà commencée.</summary>
        public static SerieDirecte Serie(Carriere C)
        {
            var m = C.UserMatch();
            if (m == null) { D = null; return null; }
            if (D == null || D.M != m || D.Terminee) { D = new SerieDirecte(C); etape = "pre"; ev = null; Rejeu.Clear(); }
            return D;
        }

        public override VisualElement Construire()
        {
            var j = Jeu.I; var C = j.C; var S = C.S;
            var d = Serie(C);
            var racine = El("col", "bureau", "md");
            if (d == null) { racine.schedule.Execute(() => j.Afficher(new Competition())).StartingIn(10); return racine; }
            var u = d.U; var o = d.O;
            // passe AAA 3 : en direct, l'image 3D prend toute la place (bandeau du haut fin, barre d'outils et consignes en surimpression)
            bool enDirect = etape == "live" && d.G != null;
            racine.EnableInClassList("md-live", enDirect);
            racine.EnableInClassList("md-post", etape == "post" && d.Last != null);

            // ---------- bandeau du haut ----------
            var haut = El(racine, "ligne", "md-haut");
            B(haut, "←  " + T("u.md.tournoi"), Quitter, "btn", "g", "s");
            var ti = El(haut, "col"); ti.style.marginLeft = 16;
            L(ti, $"{Regie.Epreuve(S.Event.Name)} · BO{d.Bo}{(S.Event.Lan ? " · LAN" : "")}", "tiny");
            var vs = El(ti, "ligne"); L(vs, u.Name, "md-eq"); L(vs, "vs", "md-vs", "mute"); L(vs, o.Name, "md-eq");
            // passe 10 (jury 9, n° 23) : après la manche, la question de l'écran comme sur les écrans de gestion
            if (etape == "post" && d.Last != null) L(haut, T(d.Finie ? "u.ec.md.q.serie" : "u.ec.md.q.manche"), "question", "ec-md-q");
            Sp(haut);
            // en direct : « Finir la manche » et « Résultat immédiat » (on quitte le direct) rangés ici, loin des réglages de la réalisation
            actH = El(haut, "ligne", "md-haut-act");
            Boite(haut, T("u.md.serie"), $"{d.Wa} – {d.Wb}");
            int nm = Math.Min(d.Games.Count + (etape == "post" ? 0 : 1), d.Bo);
            Boite(haut, T("u.md.manche"), $"{nm} / {d.Bo}");

            // ---------- scène et côté ----------
            var corps = El(racine, "ligne-haut", "md-corps");
            var gauche = El(corps, "col", "md-g");
            var scene = sceneM = El(gauche, "md-scene");
            lec.Vitesse = vitesse;
            var st = Stade3D.I;
            if (vue3D && st != null && SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                image3D = El(scene, "md-3d");
                for (int i = 0; i < 6; i++) { var l = L(image3D, "", "md-nom", i < 3 ? "b" : "o"); l.pickingMode = PickingMode.Ignore; l.style.display = DisplayStyle.None; noms3D[i] = l; }
                st.Vue = camVue; st.CamVoiture = camVoiture;
                image3D.RegisterCallback<GeometryChangedEvent>(_ => Dimensionner(st));
                image3D.RegisterCallback<DetachFromPanelEvent>(_ => { if (Stade3D.I != null && Stade3D.I.L == lec) Stade3D.I.Desactiver(); });
            }
            else { terrain = new Terrain2D(lec); scene.Add(terrain); }
            // score TV : une seule plaque opaque accrochée au haut de l'image (écussons, sigles, score, horloge, élan) ;
            // rien du stade (écrans géants, bandeaux LED) ne passe plus entre ses morceaux
            var plaque = El(scene, "col", "md-bug");
            var bug = El(plaque, "ligne", "md-bug-r");
            L(bug, u.Short, "md-bt", "b");
            var sc = etape == "live" && d.G != null ? ScoreAvantRejeu(d.G.Sc) : etape == "post" && d.Last != null ? d.Last.Sc : new[] { 0, 0 };
            // passe 25 (jury 24, diag) : le chiffre du score (48 px de texte) était mesuré dans une boîte de 38 px : le fond passe à un
            // cadre (même taille, même couleur) et le chiffre y garde sa hauteur réelle, centré ; rendu identique
            scA = L(El(bug, "col", "ec-bs-fond"), sc[0].ToString(), "md-bs", "ec-bs-in");
            var bc = El(bug, "col", "md-bc");
            // l'écran se reconstruit en pleine manche (moment clé, temps mort, changement de vue) : l'horloge reprend le temps de jeu,
            // celui d'avant le but rejoué s'il y en a un (comme le score), et non 5:00
            double tj = etape == "live" && d.G != null ? (Rejeu.Count > 0 ? Rejeu.Peek().T : d.G.T) : 0;
            horloge = L(bc, etape == "post" ? T("u.md.fin") : tj > 300 ? "+" + Temps(tj - 300) : Temps(300 - tj), "md-clk");
            horlogeS = L(bc, etape == "live" ? (d.G != null && d.G.Ot && tj > 300 ? T("u.md.prol") : "") : T("u.md.mancheN", ("n", nm)).ToUpperInvariant(), "md-clks");
            scB = L(El(bug, "col", "ec-bs-fond"), sc[1].ToString(), "md-bs", "ec-bs-in");
            L(bug, o.Short, "md-bt", "o");
            // jury 3 : en direct, la série et la manche sont dans le score TV (points des manches gagnées de chaque côté), plus
            // dans l'en-tête : une seule barre de score de diffusion
            if (enDirect)
            {
                var rs = El(plaque, "ligne", "md-bug-serie"); rs.pickingMode = PickingMode.Ignore;
                int besoin = d.Bo / 2 + 1;
                void Points(int gagnees, string cote)
                {
                    var pp = El(rs, "ligne", "md-pts", cote); pp.pickingMode = PickingMode.Ignore;
                    for (int k = 0; k < besoin; k++) { var p = El(pp, "md-pt"); p.pickingMode = PickingMode.Ignore; if (k < gagnees) p.AddToClassList("on"); }
                }
                Points(d.Wa, "b");
                L(rs, T("u.md.bug.serie", ("n", nm), ("m", d.Bo), ("a", d.Wa), ("b", d.Wb)), "md-bug-st").pickingMode = PickingMode.Ignore;
                Points(d.Wb, "o");
            }
            Elan(plaque, u, o);
            // après la manche : l'image du stade passe sous un voile sombre, la seule mise en scène du score est le titre (.md-post)
            if (etape == "post" && image3D != null) { var vp = new VisualElement { pickingMode = PickingMode.Ignore }; vp.AddToClassList("md-voile-post"); scene.Insert(scene.IndexOf(image3D) + 1, vp); }
            // jauges de boost fines dans les coins, seulement en direct (avant ou après la manche, elles restaient vides)
            if (enDirect) Jauges(scene);
            banniere = L(scene, "", "md-ban"); banniere.style.display = DisplayStyle.None;
            // passe interface 6 : carton de but de diffusion en quatre temps (HabillageMatch.cs) à la place du bandeau plein au centre
            carton = new CartonBut(scene);
            castB = El(scene, "col", "md-cast"); castL = L(castB, "", "petit", "rx-txt"); castB.style.display = DisplayStyle.None;
            // ralenti des buts (U4c) : bandes noires haut et bas (format cinéma), un seul bandeau RALENTI (l'angle s'y ajoute, DiffusionTV)
            // dans la bande du bas, « Passer » en bas à droite ; souffle au début et à la fin
            // passe interface 6 (jury 5) : RALENTI en haut à gauche (bande du haut) avec le score réduit au centre, rappel du but
            // (buteur, passe, type de tir) dans la bande du bas, coins de cadre de 4 px sur l'image
            var lbH = El(scene, "ligne", "md-lb", "md-lb-haut"); lbH.pickingMode = PickingMode.Ignore;
            var lbB = El(scene, "ligne", "md-lb", "md-lb-bas");
            var ral = El(lbH, "ligne", "md-ral", "ec-ral"); El(ral, "md-ral-p"); L(ral, T("u.md.ralenti").ToUpperInvariant(), "md-ral-t"); ral.style.display = DisplayStyle.None;
            ral.pickingMode = PickingMode.Ignore;
            // passe 8 (jury 7, n° 118) : score du ralenti en grand (titre d'écran), encadré des deux écussons avec leur filet de club,
            // sigles à la couleur du camp ; nom du buteur en titre (24) et le détail du but en corps, sur une ligne
            var ralPl = El(lbH, "ligne", "ec-ral-plaque"); ralPl.pickingMode = PickingMode.Ignore;
            EcC.Marque(ralPl, u, 0, 28);
            var ralSc = L(ralPl, "", "ec-ral-sc"); ralSc.pickingMode = PickingMode.Ignore; ralSc.enableRichText = true;
            EcC.Marque(ralPl, o, 1, 28);
            // passe 7 : écusson du club du buteur devant le rappel du but
            var ralEcu = El(lbB, "ec-ral-ecu"); ralEcu.pickingMode = PickingMode.Ignore;
            var ralBut = L(lbB, "", "ec-ral-but"); ralBut.pickingMode = PickingMode.Ignore;
            var ralRap = L(lbB, "", "ec-ral-rap"); ralRap.pickingMode = PickingMode.Ignore; ralRap.enableRichText = true;
            Sp(lbB);
            var cadre = El(scene, "ec-ral-cadre"); cadre.pickingMode = PickingMode.Ignore;
            foreach (var k in new[] { "hg", "hd", "bg", "bd" }) El(cadre, "ec-coin", k).pickingMode = PickingMode.Ignore;
            var voile = El(scene, "md-voile"); voile.pickingMode = PickingMode.Ignore;
            clip = new EnregistreurClip(lec);
            // jury 5 : « ● Clip » rose sans explication → pictogramme et libellé clair, même hauteur que « Passer »
            clipBtn = B(scene, "", Clip, "btn", "s", "md-clip", "ec-clip"); clipBtn.style.display = DisplayStyle.None;
            clipBtn.Add(new Icone("photo", 18)); L(clipBtn, T("u.ec.clip"), "ec-clip-t").pickingMode = PickingMode.Ignore;
            clipBtn.tooltip = T("u.ec.clip.d");
            scene.RegisterCallback<DetachFromPanelEvent>(_ => clip?.Liberer());
            lec.RalentiChange += on =>
            {
                ral.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
                if (on)
                {
                    // score réduit (celui d'après le but) et rappel du but rejoué
                    // passe 7 : sigles à la couleur du camp (comme la plaque de score)
                    ralSc.text = $"<color=#{ColorUtility.ToHtmlStringRGB(EcC.BleuT)}>{u.Short}</color>   {scA?.text} – {scB?.text}   <color=#{ColorUtility.ToHtmlStringRGB(EcC.OrangeT)}>{o.Short}</color>";
                    var b = dernierBut;
                    ralBut.text = b?.Act?.P != null ? b.Act.P.Nom.ToUpperInvariant() : "";
                    ralBut.style.display = b?.Act?.P != null ? DisplayStyle.Flex : DisplayStyle.None;
                    // passe 21 (pour 10 : tiers inférieur de diffusion) : le buteur sur une plaque de la couleur de son camp, filet du
                    // camp en haut de la bande (EcransC.uss, .md-lb-bas.b / .o) ; le texte reste blanc (contraste ≥ 3:1 en 36 px gras)
                    lbB.EnableInClassList("b", b != null && b.Goal == 0); lbB.EnableInClassList("o", b != null && b.Goal != 0);
                    ralRap.text = b?.Act?.P != null ? Typo(LigneBut(b, d)) : "";
                    ralEcu.Clear();
                    var eqB = b == null ? null : b.Goal == 0 ? u : o;
                    if (eqB?.Col != null && eqB.Col.Length > 0 && b?.Act?.P != null) { EcC.Marque(ralEcu, eqB, b.Goal == 0 ? 0 : 1, 32); ralEcu.style.display = DisplayStyle.Flex; }
                    else ralEcu.style.display = DisplayStyle.None;
                    carton?.Cacher();
                }
                scene.EnableInClassList("md-ral-on", on);
                racine.EnableInClassList("md-ral-racine", on); // ralenti plein écran : en-tête et commandes masqués
                scene.schedule.Execute(() => tv?.MajZoneScore()).StartingIn(40); // score TV masqué ou rendu : l'écran géant le suit
                voile.RemoveFromClassList("on"); voile.AddToClassList("on");
                voile.schedule.Execute(() => voile.RemoveFromClassList("on")).StartingIn(60);
                Sons.I?.Vent();
            };
            lec.But += (_, __) => Sons.I?.But();
            lec.Demo += (_, __) => Sons.I?.Boum(.7f);
            tv = new DiffusionTV(scene, lec, d, etape);
            // jury 4 : l'épreuve (dans l'en-tête de l'application, retiré en direct) passe sur l'étiquette « EN DIRECT » de la diffusion
            if (enDirect && scene.Q<Label>(className: "tv-live-t") is Label lt)
                lt.text += $" · {Regie.Epreuve(S.Event.Name)} · BO{d.Bo}".ToUpperInvariant();
            ctl = El(gauche, "ligne", "md-ctl");
            var cs = new ScrollView(ScrollViewMode.Vertical) { verticalScrollerVisibility = ScrollerVisibility.Hidden, horizontalScrollerVisibility = ScrollerVisibility.Hidden }; cs.AddToClassList("carte"); cs.AddToClassList("md-cote"); corps.Add(cs);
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

        /* ---------- jury 4 : barre de commandes qui s'efface comme celle d'un lecteur vidéo ---------- */
        float barreVue = -1;
        Vector2 sourisAvant = new Vector2(-1, -1);
        const float BARRE_DELAI = 3f;
        /// <summary>
        /// En direct, la barre de commandes s'estompe (et les jauges et le commentaire descendent) après 3 s sans souris, clavier ni
        /// manette ; elle revient au premier mouvement. Elle reste tant que le tiroir des consignes est ouvert, qu'une fenêtre est
        /// ouverte, que la souris la survole ou que le focus (manette) est sur un de ses boutons.
        /// </summary>
        void MajBarre(float now)
        {
            if (sceneM == null || ctl == null || etape != "live" || !ctl.ClassListContains("md-ctl-direct") || barreVue < 0) return;
            bool actif = false, survol = false;
            var ms = UnityEngine.InputSystem.Mouse.current;
            if (ms != null)
            {
                var pos = ms.position.ReadValue();
                if (sourisAvant.x >= 0 && (pos - sourisAvant).sqrMagnitude > 4f) actif = true;
                sourisAvant = pos;
                if (ms.leftButton.isPressed || ms.rightButton.isPressed || ms.scroll.ReadValue().sqrMagnitude > 0) actif = true;
                if (ctl.panel != null)
                {
                    var pp = RuntimePanelUtils.ScreenToPanel(ctl.panel, new Vector2(pos.x, Screen.height - pos.y));
                    var wb = ctl.worldBound; wb.yMin -= 24; // un peu au-dessus de la barre : elle revient avant que la souris l'atteigne
                    survol = wb.Contains(pp);
                }
            }
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.anyKey.isPressed) actif = true;
            var pad = UnityEngine.InputSystem.Gamepad.current;
            if (pad != null && (pad.buttonSouth.isPressed || pad.buttonEast.isPressed || pad.buttonWest.isPressed || pad.buttonNorth.isPressed
                || pad.leftShoulder.isPressed || pad.rightShoulder.isPressed || pad.startButton.isPressed || pad.selectButton.isPressed
                || pad.leftTrigger.ReadValue() > .3f || pad.rightTrigger.ReadValue() > .3f || pad.dpad.ReadValue().sqrMagnitude > .25f
                || pad.leftStick.ReadValue().sqrMagnitude > .09f || pad.rightStick.ReadValue().sqrMagnitude > .09f)) actif = true;
            var f = ctl.focusController?.focusedElement as VisualElement;
            bool garder = survol || TiroirOuvert || Fenetre.Ouverte || fen != null || (f != null && (ctl.Contains(f) || (reg != null && reg.Contains(f))))
                || (reg != null && reg.ClassListContains("on"));
            if (actif || garder) barreVue = now;
            bool cache = now - barreVue > BARRE_DELAI;
            if (sceneM.ClassListContains("md-ctl-cache") != cache) sceneM.EnableInClassList("md-ctl-cache", cache);
        }

        /* ---------- passe AAA 3 : tiroir des consignes, jauges de boost en surimpression ---------- */
        Button tiroirBtn;
        static bool? tiroir;
        /// <summary>Captures : tiroir des consignes ouvert (vrai) ou fermé (faux) quel que soit le réglage mémorisé ; null : le réglage.</summary>
        public static bool? TiroirForce;
        /// <summary>Capture -sansnoms / -imagecle (passe 15) : aucun pseudo au-dessus des voitures (image propre pour l'image clé de l'accueil).</summary>
        public static bool SansNoms;
        /// <summary>
        /// Le tiroir des consignes est ouvert (en direct). Fermé par défaut ; le dernier choix du joueur (bouton, Tab, LS) est gardé
        /// sur l'ordinateur (PlayerPrefs « direct-tiroir ») ; l'ouverture automatique du temps mort ne change pas ce réglage.
        /// </summary>
        public static bool TiroirOuvert
        {
            get { if (TiroirForce is bool f) return f; if (tiroir == null) tiroir = PlayerPrefs.GetInt("direct-tiroir", 0) == 1; return tiroir.Value; }
        }

        /// <summary>Tab, LS ou le bouton « Consignes » de la barre : ouvre ou ferme le tiroir (choix mémorisé).</summary>
        public void BasculerTiroir() { if (etape == "live") Tiroir(!TiroirOuvert, true, true); }

        void Tiroir(bool ouvert, bool garder, bool anime)
        {
            if (cote == null || !cote.ClassListContains("md-tiroir")) return;
            TiroirForce = null; tiroir = ouvert;
            if (garder) { PlayerPrefs.SetInt("direct-tiroir", ouvert ? 1 : 0); PlayerPrefs.Save(); }
            tiroirBtn?.EnableInClassList("on", ouvert);
            sceneM?.EnableInClassList("md-tir-on", ouvert);
            if (ouvert)
            {
                cote.style.display = DisplayStyle.Flex;
                if (anime && !FondArene.Reduit) cote.schedule.Execute(() => { if (tiroir == true) cote.AddToClassList("on"); }).StartingIn(16);
                else cote.AddToClassList("on");
            }
            else
            {
                cote.RemoveFromClassList("on");
                // fermé : retiré de la mise en page après la glissade (ses boutons ne se prennent plus au clavier ni à la manette)
                if (!anime || FondArene.Reduit) cote.style.display = DisplayStyle.None;
                else cote.schedule.Execute(() => { if (tiroir != true && cote != null) cote.style.display = DisplayStyle.None; }).StartingIn(240);
            }
        }

        /// <summary>Jauges de boost : une ligne fine par joueur (pseudo, barre de 4 px) dans les coins bas de l'image, mises à jour sans être reconstruites.</summary>
        readonly VisualElement[] jaugeL = new VisualElement[6], jaugeF = new VisualElement[6];
        readonly Label[] jaugeN = new Label[6], jaugeV = new Label[6];
        readonly int[] jaugeVu = { -1, -1, -1, -1, -1, -1 };

        void Jauges(VisualElement scene)
        {
            boostG = El(scene, "col", "md-boosts", "l"); boostD = El(scene, "col", "md-boosts", "r");
            // jury 5 : les nombres 37 / 29 / 36 n'avaient pas d'unité : en-tête « BOOST » sur chaque colonne
            foreach (var bx in new[] { boostG, boostD }) L(bx, T("u.ec.boost").ToUpperInvariant(), "ec-boost-t").pickingMode = PickingMode.Ignore;
            for (int i = 0; i < 6; i++)
            {
                var l = El(i < 3 ? boostG : boostD, "col", "md-bb", i < 3 ? "b" : "o"); l.pickingMode = PickingMode.Ignore;
                // jury 3 : pseudo et valeur du boost sur la même ligne (côté terrain pour la valeur), barre de 6 px
                var lt = El(l, "ligne", "md-bb-l"); lt.pickingMode = PickingMode.Ignore;
                jaugeN[i] = L(lt, "", "md-bb-n"); jaugeN[i].pickingMode = PickingMode.Ignore;
                jaugeV[i] = L(lt, "", "md-bb-v"); jaugeV[i].pickingMode = PickingMode.Ignore;
                var b = El(l, "md-bb-b"); b.pickingMode = PickingMode.Ignore;
                jaugeF[i] = El(b, "md-bb-f"); jaugeF[i].pickingMode = PickingMode.Ignore;
                l.style.display = DisplayStyle.None; jaugeL[i] = l;
            }
            boostG.pickingMode = PickingMode.Ignore; boostD.pickingMode = PickingMode.Ignore;
        }

        /// <summary>P23 : « Clip » (bouton, C, stick droit enfoncé) : GIF du ralenti en cours ou du dernier.</summary>
        public void Clip()
        {
            if (clip == null) return;
            if (!clip.Demander(Lecture.Maintenant)) Jeu.I.Toast(T("partage.clip.aucun"));
        }

        /* ---------- avant le match ---------- */
        void Avant(SerieDirecte d)
        {
            etape = "pre";
            lec.Placer(Lecture.Engagement(d.U.Starters.Select(id => Jeu.I.C.Pl(id).Nom).ToList(), d.O.Starters.Select(id => Jeu.I.C.Pl(id).Nom).ToList()));
            Analyste(cote, d);
            consJ = El(cote, "col"); consJ.style.marginTop = 18; ConsJoueurs(d);
            Regie.Titre(cote, T("u.md.consignes")).style.marginTop = 18;
            Consignes(cote, d.U);
            B(ctl, "▶  " + T("u.md.regarder", ("n", d.Wa + d.Wb + 1)), () => Lancer(d), "go").style.marginRight = 10;
            B(ctl, T("u.md.simserie"), () => { d.SimulerFin(); Fin(d); }, "btn", "g").style.marginRight = 10;
            B(ctl, T("u.md.trio"), () => Regie.Ouvrir("tac"), "btn", "g");
            Sp(ctl); Vues(d);
            Precharger(ctl, d);
        }

        /// <summary>
        /// Avant le match, une image sur deux : les visages des six titulaires (Resources.Load) sont chargés pendant que le joueur lit
        /// l'écran, et plus dans l'image où l'entrée des équipes montre leurs cartons.
        /// </summary>
        static void Precharger(VisualElement e, SerieDirecte d)
        {
            var ids = d.U.Starters.Concat(d.O.Starters).Where(id => !string.IsNullOrEmpty(id) && !VisageDessine.Regle(id)).ToList();
            for (int i = 0; i < ids.Count; i++)
            {
                var id = ids[i];
                e.schedule.Execute(() => Visages.Image(Visages.De(id))).StartingIn(200 + 40 * i);
            }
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
                l.Add(new Portrait(p.Nom, EcC.OrangeHex, o.Col.Length > 1 ? o.Col[1] : null, 38, p.Id)); // passe 7 : anneau du camp adverse (orange)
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
        /// <param name="compact">Tiroir du direct (passe 11, jury 10, n° 66 : tiroir coupé sur « Pression ») : l'effet de l'option
        /// n'est écrit qu'en aperçu (survol, focus) ; l'option choisie garde son effet en infobulle.</param>
        static void Consignes(VisualElement c, Equipe u, bool compact = false)
        {
            foreach (var (k, vals) in Tactique.TACK)
            {
                if (k == "kick") continue;
                // jury 4 : chaque réglage est un groupe (carte), ses choix ont un pictogramme (niveau en barres, style d'attaque
                // dessiné), le choix courant est à la couleur du camp, et l'effet attendu est écrit dessous
                var grp = El(c, "col", "md-cgrp");
                // passe 12 (jury 11, n° 49) : dans le tiroir, la ligne « Boost » était coupée sous le chevron : chaque réglage tient
                // sur UNE ligne (nom à gauche, choix à droite), le plan de jeu entier entre dans la hauteur du tiroir
                if (compact) grp.AddToClassList("ec-cgrp-c");
                // passe 15 (jury 13, n° 1) : « Style d'attaque » (5 choix) passait sur trois rangées et sortait du tiroir : titre au-dessus,
                // cinq choix sur une rangée pleine largeur, libellés sur deux lignes au besoin
                if (compact && vals.Length > 3) grp.AddToClassList("ec-cgrp-large");
                L(grp, T("tac.n." + k), "tiny", "md-cgrp-t");
                var seg = El(grp, "seg", "md-seg", "md-seg-ic"); if (!compact) seg.style.marginTop = 4;
                var bs = new List<Button>();
                // jury 5 (bug) : l'aide décrivait toujours l'option extrême (« Rapide », « Haute ») sous une autre option choisie.
                // Elle décrit maintenant l'option CHOISIE ; au survol ou au focus d'une autre option, son effet s'affiche à la place,
                // dans un style distinct (« Aperçu », italique), et l'aide revient au choix courant quand on la quitte.
                var aide = L(grp, "", "tiny", "mute", "md-cgrp-d", "ec-aide");
                void Aide(string v, bool apercu)
                {
                    string txt = DescConsigne(k, v);
                    aide.EnableInClassList("ec-apercu", apercu);
                    aide.text = apercu ? T("u.ec.tac.apercu", ("o", T($"tac.o.{k}.{v}")), ("d", txt)) : txt;
                    aide.style.display = string.IsNullOrEmpty(txt) || compact ? DisplayStyle.None : DisplayStyle.Flex; // tiroir : l'effet en infobulle du choix
                }
                foreach (var v in vals)
                {
                    var vv = v; Button b = null;
                    // passe 16 (jury 15, n° 8) : « Jeu / individ / uel » coupé en plein mot dans le tiroir : libellé court (« Solo »), nom entier en infobulle
                    string nomOpt = compact && Langue.Existe($"u.ec.tac.court.{k}.{v}") ? T($"u.ec.tac.court.{k}.{v}") : T($"tac.o.{k}.{v}");
                    b = BoutonIcone(seg, PictoConsigne(k, v), nomOpt, () => { Tactique.Fixer(u.Tac, k, vv); foreach (var x in bs) x.EnableInClassList("on", x == b); Aide(vv, false); Jeu.I.Sauver(); });
                    if (Tactique.Valeur(u.Tac, k) == v) b.AddToClassList("on");
                    b.RegisterCallback<PointerEnterEvent>(_ => { if (Tactique.Valeur(u.Tac, k) != vv) Aide(vv, true); });
                    b.RegisterCallback<PointerLeaveEvent>(_ => Aide(Tactique.Valeur(u.Tac, k), false));
                    b.RegisterCallback<FocusInEvent>(_ => { if (Tactique.Valeur(u.Tac, k) != vv) Aide(vv, true); });
                    b.RegisterCallback<FocusOutEvent>(_ => Aide(Tactique.Valeur(u.Tac, k), false));
                    b.tooltip = DescConsigne(k, v);
                    bs.Add(b);
                }
                Aide(Tactique.Valeur(u.Tac, k), false);
            }
        }

        /// <summary>Effet d'une option précise du plan de jeu (u.ec.tac.k.v), à défaut la description générale du réglage.</summary>
        static string DescConsigne(string k, string v)
        {
            // passe 10 (jury 9, n° 66) : une seule phrase par option, celle de l'écran Tactique (u.eb.tac), la nôtre à défaut
            if (Langue.Existe($"u.eb.tac.{k}.{v}")) return T($"u.eb.tac.{k}.{v}");
            string cle = $"u.ec.tac.{k}.{v}";
            if (Langue.Existe(cle)) return T(cle);
            return Langue.Existe("tac.dd." + k) ? T("tac.dd." + k) : "";
        }

        /// <summary>Jury 4 : pictogramme d'un choix de consigne (clé de <see cref="Icone.ICON"/>).</summary>
        static string PictoConsigne(string k, string v) => k == "style" ? "s-" + v : v == "0" ? "niv0" : v == "1" ? "niv1" : v == "2" ? "niv2" : "c-" + v;

        /// <summary>Jury 4 : bouton segmenté avec pictogramme au-dessus du libellé (tiroir des consignes).</summary>
        static Button BoutonIcone(VisualElement seg, string picto, string texte, Action action)
        {
            var b = B(seg, "", action, "seg-b", "seg-ic");
            b.Add(new Icone(picto, 20)); // jury 5 : pictogrammes de 20 px (au lieu de 16), libellés en légende
            L(b, texte, "seg-ic-t").pickingMode = PickingMode.Ignore;
            b.tooltip = texte;
            return b;
        }

        /* ---------- en direct ---------- */
        /// <summary>Lance la manche suivante de la série en cours (bouton « Regarder la manche »).</summary>
        public static void Regarder() { if (D != null) Lancer(D); }

        static void Lancer(SerieDirecte d)
        {
            d.Commencer(); com.Nouvelle(); repl.Clear();
            etape = "live"; ev = null; debloque = Lecture.Maintenant + SKIP_LOCK;
            Jeu.I.Afficher(new MatchDirect(), false);
        }

        void Direct(SerieDirecte d)
        {
            var C = Jeu.I.C;
            var s0 = d.G.S[0].Pl.Select(x => x.P.Nom).ToList(); var s1 = d.G.S[1].Pl.Select(x => x.P.Nom).ToList();
            lec.Placer(ev?.Pos ?? Lecture.Engagement(s0, s1));
            // passe AAA 3 : la barre d'outils devient un bandeau fin posé sur le bas de l'image, la colonne des consignes un tiroir
            // escamotable sur la droite de l'image (Tab, LS ou le bouton « Consignes » ; ouvert au temps mort)
            ctl.AddToClassList("md-ctl-direct");
            sceneM.Add(ctl);
            sceneM.Add(cote); cote.AddToClassList("md-tiroir");
            // passe 11 (jury 10, n° 66) : ombre portée de 24 px sur le bord gauche du tiroir (la voiture n'est plus « coupée net »)
            var omb = new VisualElement { pickingMode = PickingMode.Ignore }; omb.AddToClassList("ec-tir-ombre");
            omb.generateVisualContent += mgc =>
            {
                var r = mgc.visualElement.contentRect; if (r.width < 1 || r.height < 1) return;
                var n0 = new Color(0, 0, 0, 0); var n1 = new Color(0, 0, 0, .4f);
                Dessin.Degrade(mgc, new Rect(0, 0, r.width, r.height), n0, n1, n1, n0);
            };
            cote.Add(omb);
            // passe 7 : le tiroir défile proprement : fondu de 32 px en bas (hors défilement) et marge sous le dernier bloc (« Pression » coupé)
            cote.contentContainer.style.paddingBottom = 40;
            var fondu = new VisualElement { pickingMode = PickingMode.Ignore }; fondu.AddToClassList("ec-tir-fondu");
            fondu.generateVisualContent += mgc =>
            {
                var r = mgc.visualElement.contentRect; if (r.width < 1 || r.height < 1) return;
                Color n = new Color32(0x08, 0x0b, 0x11, 0xee);
                Dessin.Degrade(mgc, new Rect(0, 0, r.width, r.height), Dessin.A(n, 0), Dessin.A(n, 0), n, n);
            };
            cote.hierarchy.Add(fondu);
            tmBtn = B(ctl, "", () => OuvrirTempsMort(d), "go", "dx-tm");
            tmBtn.style.marginRight = 6; MajTm(d);
            // passe 8 (jury 7, n° 75) : 18 commandes en 14 px, c'était trop dense. Vitesse, vue et caméra (12 boutons de réglage de la
            // réalisation) passent dans un panneau « Réalisation » qui s'ouvre au-dessus de la barre ; la barre garde 7 actions
            // lisibles : retour, temps mort, réalisation (avec ses réglages en résumé), finir la manche, résultat, capture, consignes.
            // Aucune commande retirée : toutes sont dans le panneau, en 16 px, groupées par rôle.
            reg = El(sceneM, "col", "ec-dx-reg");
            reg.RegisterCallback<PointerDownEvent>(e => e.StopPropagation());
            L(reg, T("u.ec.dx.reg").ToUpperInvariant(), "t-surtitre", "ec-dx-reg-t");
            regBtn = B(ctl, "", () => Reglages(!RegOuvert), "btn", "g", "s", "ec-dx-regb");
            regBtn.tooltip = T("u.ec.dx.reg.d");
            var rbi = El(regBtn, "col", "ec-dx-regb-c"); rbi.pickingMode = PickingMode.Ignore;
            L(rbi, T("u.ec.dx.reg"), "ec-dx-regb-l").pickingMode = PickingMode.Ignore;
            regRes = L(rbi, "", "ec-dx-regb-v"); regRes.pickingMode = PickingMode.Ignore;
            L(regBtn, "▴", "ec-dx-regb-ch").pickingMode = PickingMode.Ignore;
            var vit = El(reg, "ligne", "md-g2");
            L(vit, T("u.md.vitesse").ToUpperInvariant(), "tiny").style.marginRight = 8;
            var seg = El(vit, "seg"); var bs = new List<Button>();
            foreach (var v in new[] { 1, 2, 4, 0 })
            {
                var vv = v; Button b = null;
                b = B(seg, v == 0 ? T("u.dx.v.mc") : "×" + v, () =>
                {
                    sautMc = vv == 0; vitesse = vv == 0 ? 1 : vv; lec.Vitesse = vitesse;
                    foreach (var x in bs) x.EnableInClassList("on", x == b);
                    MajReglages();
                }, "seg-b");
                if (v == 0 ? sautMc : !sautMc && vitesse == v) b.AddToClassList("on"); bs.Add(b);
            }
            Vues(d);
            Reglages(RegOuvert);
            Sp(ctl);
            var cap = B(ctl, "", Partage.Capturer, "btn", "g", "s", "md-capture");
            cap.Add(new Icone("photo", 18)); L(cap, T("partage.capture.bouton"), "md-capture-t"); cap.tooltip = T("partage.capture.bouton"); // en 720p, l'icône seule
            tiroirBtn = B(ctl, "", () => BasculerTiroir(), "btn", "g", "s", "md-tiroir-b");
            L(tiroirBtn, T("u.md.tiroir"), "md-tiroir-t"); tiroirBtn.Add(new Touche("Tab", "LS"));
            tiroirBtn.tooltip = T("u.md.tiroir.d");
            finir = B(actH, T("u.md.finir"), () => { if (Lecture.Maintenant < debloque) return; FinManche(d); }, "btn", "g", "s");
            B(actH, T("u.dx.instant"), () => { Fenetre.Fermer(); d.SimulerFin(); Fin(d); }, "btn", "g", "s").style.marginLeft = 8;
            // jury 4 : en direct, plus de barre d'application au-dessus du score TV (qui porte déjà clubs, série et manche) : le retour
            // au tournoi ouvre la barre de commandes, « Finir la manche » et « Résultat immédiat » la ferment (avant Capture et Consignes)
            var ret = B(ctl, "←", Quitter, "btn", "g", "s", "md-quitter"); ret.tooltip = T("u.md.tournoi");
            ctl.Insert(0, ret);
            ctl.Insert(ctl.IndexOf(cap), actH);
            barreVue = Lecture.Maintenant;
            // colonne de droite : onglets « Consignes » (joueurs et plan de jeu) et « Fil du match » ; le commentaire reste aussi à l'antenne (bandeau du bas)
            var ong = El(cote, "ligne", "md-ong");
            var pCons = El(cote, "col", "md-ong-p"); var pFil = El(cote, "col", "md-ong-p");
            var ongCons = B(ong, T("u.md.ong.cons"), null, "md-ong-b");
            ongFil = B(ong, T("u.md.ong.fil"), null, "md-ong-b");
            El(ongFil, "md-ong-p-neuf").pickingMode = PickingMode.Ignore;   // jury 3 : du nouveau dans le fil = un point
            void Onglet(string k)
            {
                ongletCote = k;
                pCons.style.display = k == "cons" ? DisplayStyle.Flex : DisplayStyle.None;
                pFil.style.display = k == "fil" ? DisplayStyle.Flex : DisplayStyle.None;
                ongCons.EnableInClassList("on", k == "cons"); ongFil.EnableInClassList("on", k == "fil");
                if (k == "fil") ongFil.RemoveFromClassList("neuf");
            }
            ongCons.clicked += () => Onglet("cons"); ongFil.clicked += () => Onglet("fil");
            consJ = El(pCons, "col"); ConsJoueurs(d);
            Regie.Titre(pCons, T("tac.plan")).style.marginTop = 16;
            Consignes(pCons, d.U, true);
            feed = El(pFil, "col", "md-feed");
            // fil reconstruit dans l'ordre : événements de la manche et décisions prises (temps mort, consignes, recadrage)
            var vus = d.Feed.Where(x => !Rejeu.Contains(x)).ToList();
            var dec = d.Decisions.Where(x => x.Manche == d.Games.Count + 1).ToList();
            int kd = 0;
            foreach (var e in vus.Skip(Math.Max(0, vus.Count - 40)))
            {
                while (kd < dec.Count && dec[kd].T <= e.TEnd) LigneDecision(dec[kd++]);
                Ligne(e);
            }
            while (kd < dec.Count) LigneDecision(dec[kd++]);
            // rien encore (entrée des équipes, avant l'engagement) : le duo de casters lance l'avant-match au lieu d'un fil vide
            if (feed.childCount == 0)
            {
                var at = El(feed, "ligne-haut", "md-fl", "md-attente");
                L(at, "", "md-tm");
                L(at, Typo(T(d.Games.Count == 0 ? "u.md.attente" : "u.md.attente.n", ("c", DiffusionTV.Nom(false)), ("a", DiffusionTV.Nom(true)),
                    ("u", d.U.Name), ("o", d.O.Name), ("n", d.Bo), ("m", d.Games.Count + 1))), "petit", "rx-txt").style.flexShrink = 1;
            }
            Onglet(ongletCote);
            Tiroir(TiroirOuvert, false, false);
            if (ev != null) Hud(ev);
            MajElan(d);
            if (TempsMortAuDebut) { TempsMortAuDebut = false; ctl.schedule.Execute(() => OuvrirTempsMort(d)).StartingIn(300); }
        }

        void Dimensionner(Stade3D st)
        {
            if (image3D?.panel == null) return;
            using var _m = Mesure.Section("direct.stade");
            var r = image3D.worldBound; float k = Screen.width / Mathf.Max(1, image3D.panel.visualTree.layout.width);
            int w = Mathf.RoundToInt(r.width * k), h = Mathf.RoundToInt(r.height * k);
            if (w < 64 || h < 64) return;
            // passe 16 : capture -imagecle : la texture du stade à 1920 × 1080 (image clé de l'accueil), quelle que soit la fenêtre
            if (Stade3D.Jaquette) { w = Stade3D.JAQUETTE_L; h = Stade3D.JAQUETTE_H; }
            if (st.L != lec)
            {
                // livrée achetée et équipée en Boutique sur les voitures du club (g3Livery) ; inversée si l'adversaire est le club de la livrée
                var sk = Boutique.Equipee(Jeu.I.C); Color? ca = Club(D?.U); Vector2? fa = null;
                if (sk != null && D?.U != null) { ca = Dessin.Couleur(D.O?.Name == sk.N ? sk.C1 : sk.C0); fa = Boutique.Finition(sk.Tier); }
                // P25 : troisième couleur de la livrée et modèle de voiture de chaque joueur
                st.Accents(Accent(D?.U), Accent(D?.O));
                st.ModeleDe = ModeleDe;
                // P25 : l'arène de l'épreuve (studio, plein air, finale), son public et sa ferveur
                var lieu = Jeu.I.C?.LieuEnCours();
                st.Arene = Arenes.EnCours(Jeu.I.C); st.Remplissage = (float)Arenes.Remplissage(lieu); st.Ferveur = (float)Arenes.Ferveur(lieu);
                // sigles des clubs sur l'écran géant (passe 3)
                st.SigleA = D?.U?.Short; st.SigleB = D?.O?.Short;
                st.Activer(lec, w, h, ca, Club(D?.O), fa);
                // écran géant de l'arène : le score du bandeau (Activer le remet à 0–0 ; l'écran se reconstruit en pleine série)
                int.TryParse(scA?.text, out var sa); int.TryParse(scB?.text, out var sb); st.Tableau(sa, sb);
            }
            else st.Taille(w, h);
            image3D.style.backgroundImage = Background.FromRenderTexture(st.Rt);
        }

        /* ---------- passe 8 : panneau « Réalisation » (vitesse, vue, caméra) au-dessus de la barre ---------- */
        VisualElement reg; Button regBtn; Label regRes;
        static bool regOuvert;
        /// <summary>Captures : panneau de réalisation ouvert (vrai) ou fermé (faux) ; null : le dernier choix. Toujours ouvert sous
        /// l'autopilote (ses clics visent les boutons de vitesse et de caméra).</summary>
        public static bool? ReglagesForce;
        static bool RegOuvert => ReglagesForce ?? (Autopilote.Dossier != null || regOuvert);

        void Reglages(bool ouvert)
        {
            if (reg == null) return;
            if (ReglagesForce == null) regOuvert = ouvert;
            bool o = ReglagesForce ?? (Autopilote.Dossier != null || ouvert);
            reg.EnableInClassList("on", o);
            regBtn?.EnableInClassList("on", o);
            MajReglages();
            if (o) reg.schedule.Execute(PlacerReglages).StartingIn(0);
        }

        /// <summary>Le panneau s'ouvre juste au-dessus du bouton « Réalisation », calé sur son bord gauche.</summary>
        void PlacerReglages()
        {
            if (reg == null || regBtn == null || sceneM == null || regBtn.panel == null) return;
            var b = regBtn.worldBound; var sc = sceneM.worldBound;
            if (float.IsNaN(b.x) || sc.width < 1) return;
            float w = reg.resolvedStyle.width; if (float.IsNaN(w) || w < 1) w = 360;
            reg.style.left = Mathf.Clamp(b.x - sc.x, 8, Mathf.Max(8, sc.width - w - 8));
        }

        /// <summary>Résumé des réglages en cours sous le libellé du bouton : « ×2 · 3D · Diffusion ».</summary>
        void MajReglages()
        {
            if (regRes == null) return;
            string v = sautMc ? T("u.dx.v.mc") : "×" + vitesse;
            string cam = !vue3D || image3D == null ? T("u.md.haut")
                : camVue == "voiture" && D?.G != null && camVoiture >= 0 && camVoiture < D.G.S[0].Pl.Count ? D.G.S[0].Pl[camVoiture].P.Nom : T("u.md.tv");
            regRes.text = Typo(v + " · " + (vue3D && image3D != null ? "3D · " : "") + cam);
            regRes.tooltip = regRes.text; // passe 14 : valeur coupée en ellipse dans la barre étroite (Direct.uss)
        }

        /// <summary>Choix de la vue (3D ou de haut) et de la caméra du stade (diffusion, ou derrière un de vos joueurs).</summary>
        void Vues(SerieDirecte d)
        {
            var g = El(reg ?? ctl, "ligne", "md-g2"); if (reg == null) g.style.marginLeft = 16;
            L(g, T("u.md.vue").ToUpperInvariant(), "tiny").style.marginRight = 8;
            var seg = El(g, "seg");
            var b3 = B(seg, "3D", () => { vue3D = true; Jeu.I.Afficher(new MatchDirect(), false); }, "seg-b");
            var b2 = B(seg, T("u.md.haut"), () => { vue3D = false; Jeu.I.Afficher(new MatchDirect(), false); }, "seg-b");
            (vue3D && image3D != null ? b3 : b2).AddToClassList("on");
            if (image3D == null || d.G == null) return;
            var gc = El(reg ?? ctl, "ligne", "md-g2"); if (reg == null) gc.style.marginLeft = 16;
            L(gc, T("u.md.camera").ToUpperInvariant(), "tiny").style.marginRight = 8;
            var sc = El(gc, "seg"); var bs = new List<Button>();
            void Choix(string txt, string vue, int k)
            {
                Button b = null;
                b = B(sc, txt, () => { camVue = vue; camVoiture = k; var st = Stade3D.I; if (st != null) { st.Vue = vue; st.CamVoiture = k; } foreach (var x in bs) x.EnableInClassList("on", x == b); MajReglages(); }, "seg-b");
                if (camVue == vue && (vue == "tv" || camVoiture == k)) b.AddToClassList("on");
                bs.Add(b);
            }
            Choix(T("u.md.tv"), "tv", -1);
            for (int i = 0; i < d.G.S[0].Pl.Count; i++) Choix(d.G.S[0].Pl[i].P.Nom, "voiture", i);
        }

        void Boucle()
        {
            // passe 14 (jury 12, n° 6) : en capture, un pas fixe de l'horloge du direct par tour (Lecture.HorlogeFixe) : la même
            // image au même instant, tiroir ouvert ou fermé ; hors capture, l'heure réelle
            Lecture.PasHorloge();
            var d = D; if (d == null) return;
            float now = Lecture.Maintenant;
            float dtl = avantTick < 0 ? 0 : Mathf.Min(.05f, now - avantTick); avantTick = now;
            lec.AvecRalenti = vitesse < 4;
            Fete(now);
            lec.Tick(dtl, now);
            clip?.Tick(now);
            if (clipBtn != null) { bool v = clip.Disponible(now); if (v != (clipBtn.style.display == DisplayStyle.Flex)) clipBtn.style.display = v ? DisplayStyle.Flex : DisplayStyle.None; }
            Ambiance();
            MajBarre(now);
            if (image3D != null && Stade3D.I != null && Stade3D.I.L == lec)
            {
                var r = image3D.contentRect;
                // passe AAA 3 : pseudos sur une petite plaque à la couleur du camp, au-dessus du toit des voitures ; coupés pendant
                // le ralenti (image propre), décalés de côté hors du ballon quand il passe devant la voiture (passe 17), en fondu avec la distance ; deux
                // plaques qui se chevauchent sont écartées à l'écran (de côté d'abord, puis vers le haut), la plus basse restant
                // collée à sa voiture
                // jury 3 : coupés aussi pendant l'entrée des équipes et le bandeau « BUT » (le nom du buteur est déjà écrit en grand)
                var st3 = Stade3D.I; bool coupe = SansNoms || lec.Ralenti || DiffusionTV.EntreeEnCours || etape == "post" || (banniere != null && banniere.style.display == DisplayStyle.Flex) || (carton != null && carton.Visible);
                int nCaches = coupe ? 0 : Caches();
                var ib = image3D.worldBound;
                int n = 0;
                for (int i = 0; i < 6; i++)
                {
                    var l = noms3D[i]; var c = lec.V[i];
                    if (!coupe && st3.EcranNom(i, out var p, out var dist, out var bd) && !string.IsNullOrEmpty(c.nom))
                    {
                        if (l.text != c.nom) l.text = c.nom;
                        // jury 3 : pleine opacité jusqu'à 35 m, atténuée au-delà de 60 m (les pseudos lointains n'encombrent plus l'image)
                        // passe 9 (jury 8, n° 66) : 80 % au plus bas (au lieu de 40 %) : une plaque à moitié transparente sur un poteau
                        // semblait dessinée DERRIÈRE lui ; la plaque reste toujours nettement au-dessus de la scène
                        // jury 4 : une voiture qui frôle la caméra (vue voiture) a son pseudo très au-dessus d'elle, qui « flotte » :
                        // caché sous 12 m, en fondu jusqu'à 18 m ; la voiture suivie, elle, garde toujours le sien
                        bool suivie = st3.Vue == "voiture" && st3.CamVoiture == i;
                        nomsA[i] = Mathf.Lerp(1f, .8f, Mathf.InverseLerp(35f, 60f, dist)) * (suivie ? 1f : Mathf.InverseLerp(12f, 18f, dist));
                        if (nomsA[i] < .05f) { if (l.style.display != DisplayStyle.None) l.style.display = DisplayStyle.None; continue; }
                        // priorité : la voiture suivie, puis la plus proche du ballon (c'est elle qu'on regarde)
                        float bx = c.x - lec.Balle.x, by = c.y - lec.Balle.y;
                        nomsP[i] = suivie ? -1f : bx * bx + by * by;
                        float nx = p.x * r.width, ny = p.y * r.height - 14;
                        // passe 17 (jury 16, n° 8) : ballon devant la voiture : la plaque reste à la hauteur du toit et glisse de côté
                        // hors du disque du ballon (du côté de sa voiture, de l'autre si le bord de l'image l'empêche)
                        if (bd.z > 0) nx = HorsBallon(i, nx, ny, bd.x * r.width, bd.y * r.height, bd.z * r.width, r.width);
                        posNoms[n++] = (i, nx, ny);
                    }
                    else if (l.style.display != DisplayStyle.None) l.style.display = DisplayStyle.None;
                }
                Array.Sort(posNoms, 0, n, parPriorite);
                for (int a = 0; a < n; a++)
                {
                    var (i, x, y) = posNoms[a];
                    float wa = LargeurNom(i), y0 = y, ha = HauteurNom(i);
                    bool trop = false;
                    // passe 8 (jury 7, n° 74) : la plaque est d'abord calée dans l'image (le recalage se faisait APRÈS l'évitement et
                    // remettait deux plaques l'une sur l'autre au bord de l'image, en 720p surtout) ; puis, si elle touche une plaque
                    // déjà posée (plus prioritaire), elle MONTE juste au-dessus d'elle (hauteur mesurée + 3 px), sans glisser de côté
                    // (le pseudo reste au-dessus de sa voiture). Plus de deux crans (mêlée de trois voitures ou plus) : on ne l'affiche pas.
                    x = Mathf.Clamp(x, wa / 2 + 4, Mathf.Max(wa / 2 + 4, r.width - wa / 2 - 4));
                    for (int essai = 0; essai < 12; essai++)
                    {
                        int k = -1;
                        for (int b = 0; b < a && k < 0; b++)
                        {
                            if (posNoms[b].y < -9000) continue; // plaque cachée
                            float wb = LargeurNom(posNoms[b].i), hb = HauteurNom(posNoms[b].i);
                            if (Mathf.Abs(posNoms[b].x - x) < (wa + wb) / 2 + 6 && Mathf.Abs(posNoms[b].y - y) < (ha + hb) / 2 + 3) k = b;
                            // passe 10 (jury 9, n° 63) : une plaque posée JUSTE SOUS une autre (moins de 56 px) tombe sur la voiture de
                            // l'autre (Oxyey et arcux66 sur la voiture orange) : même traitement qu'un chevauchement (elle monte, ou se cache)
                            else if (Mathf.Abs(posNoms[b].x - x) < (wa + wb) / 2 + 6 && y > posNoms[b].y && y - posNoms[b].y < hb / 2 + 56) k = b;
                        }
                        if (k < 0) break;
                        // passe 11 (jury 10, n° 63 : « Keven » et « Oxyey » empilés à 720p, la voiture cachée) : d'abord DE CÔTÉ, du
                        // côté de sa voiture, à hauteur égale, si la place est libre et que la plaque reste au-dessus de sa voiture
                        // (décalage d'au plus sa largeur) ; sinon elle monte comme avant
                        if (essai == 0)
                        {
                            float wk = LargeurNom(posNoms[k].i), sens = x >= posNoms[k].x ? 1 : -1;
                            float xs = posNoms[k].x + sens * ((wa + wk) / 2 + 8);
                            if (Mathf.Abs(xs - x) <= wa && xs - wa / 2 >= 4 && xs + wa / 2 <= r.width - 4)
                            {
                                bool libre = true;
                                for (int b = 0; b < a && libre; b++)
                                {
                                    if (posNoms[b].y < -9000) continue;
                                    float wb = LargeurNom(posNoms[b].i), hb = HauteurNom(posNoms[b].i);
                                    if (Mathf.Abs(posNoms[b].x - xs) < (wa + wb) / 2 + 6 && Mathf.Abs(posNoms[b].y - y) < (ha + hb) / 2 + 3) libre = false;
                                }
                                if (libre) { x = xs; y = posNoms[k].y; break; }
                            }
                        }
                        y = posNoms[k].y - (ha + HauteurNom(posNoms[k].i)) / 2 - 3;
                        if (y0 - y > 2 * ha + 8) { trop = true; break; }
                    }
                    // passe 15 (jury 13, n° 12 : une voiture bleue sans étiquette) : dans une mêlée de trois voitures, la troisième plaque
                    // qui devait monter de plus de deux crans était CACHÉE. Avant de la cacher, on cherche une place libre près de sa
                    // voiture : de côté (jusqu'à une fois et demie sa largeur, des deux côtés), à sa hauteur puis un cran au-dessus
                    if (trop)
                    {
                        float x0 = Mathf.Clamp(posNoms[a].x, wa / 2 + 4, Mathf.Max(wa / 2 + 4, r.width - wa / 2 - 4));
                        foreach (float hy in new[] { y0, y0 - ha - 3 })
                        {
                            foreach (float f in new[] { .6f, -.6f, 1f, -1f, 1.5f, -1.5f })
                            {
                                float xc = x0 + f * (wa + 8);
                                if (xc - wa / 2 < 4 || xc + wa / 2 > r.width - 4 || hy - ha < 0) continue;
                                if (!NomLibre(a, xc, hy, wa, ha)) continue;
                                x = xc; y = hy; trop = false; break;
                            }
                            if (!trop) break;
                        }
                    }
                    if (trop)
                    {
                        posNoms[a] = (i, x, -10000);
                        if (noms3D[i].style.display != DisplayStyle.None) noms3D[i].style.display = DisplayStyle.None;
                        continue;
                    }
                    posNoms[a] = (i, x, y);
                    var l = noms3D[i];
                    // jury 3 : une plaque qui passerait sous un panneau de l'interface (tiroir, score, bandeau, jauges, barre) est cachée
                    // passe 15 (jury 13, n° 12) : une voiture au bord d'un panneau (jauges de boost, bandeau) perdait son étiquette : la
                    // plaque glisse d'abord de côté, hors du panneau (au plus une fois et demie sa largeur), avant d'être cachée
                    if (SousPanneau(new Rect(ib.x + x - wa / 2, ib.y + y - ha, wa, ha), nCaches))
                    {
                        bool place = false;
                        foreach (float f in new[] { .6f, -.6f, 1f, -1f, 1.5f, -1.5f })
                        {
                            float xc = x + f * (wa + 8);
                            if (xc - wa / 2 < 4 || xc + wa / 2 > r.width - 4) continue;
                            if (SousPanneau(new Rect(ib.x + xc - wa / 2, ib.y + y - ha, wa, ha), nCaches) || !NomLibre(a, xc, y, wa, ha)) continue;
                            x = xc; posNoms[a] = (i, x, y); place = true; break;
                        }
                        if (!place) { posNoms[a] = (i, x, -10000); if (l.style.display != DisplayStyle.None) l.style.display = DisplayStyle.None; continue; }
                    }
                    l.style.left = x; l.style.top = y;
                    l.style.opacity = nomsA[i];
                    if (l.style.display != DisplayStyle.Flex) l.style.display = DisplayStyle.Flex;
                }
            }
            if (banniere != null && banFin > 0 && now > banFin) { banniere.style.display = DisplayStyle.None; banFin = 0; }
            carton?.Tick(now);
            if (castB != null && castFin > 0 && now > castFin) { castB.style.display = DisplayStyle.None; castFin = 0; }
            if (finir != null)
            {
                int r = Mathf.CeilToInt(debloque - now);
                finir.SetEnabled(r <= 0);
                var ft = r > 0 ? T("u.md.finirN", ("n", r)) : T("u.md.finir");
                if (finir.text != ft) finir.text = ft;
                // passe 14 (jury 12, n° 70) : bouton grisé avec sa raison écrite (« disponible dans 19 s »)
                var fd = r > 0 ? T("u.ec.md.finir.d", ("n", r)) : "";
                if (finir.tooltip != fd) finir.tooltip = fd;
            }
            // jury 3 : « Finir la manche » et « Résultat immédiat » masqués pendant le ralenti et l'entrée des équipes (on ne
            // quitte pas le direct d'un clic perdu pendant un plan de diffusion) ; ils reviennent avec le jeu
            if (actH != null)
            {
                var dsp = lec.Ralenti || DiffusionTV.EntreeEnCours ? DisplayStyle.None : DisplayStyle.Flex;
                if (actH.style.display != dsp) { actH.style.display = dsp; if (dsp == DisplayStyle.None) { var f = actH.focusController?.focusedElement as VisualElement; if (f != null && actH.Contains(f)) f.Blur(); } }
            }
            if (etape != "live" || d.G == null) return;
            if (tv != null && tv.Bloque(now)) return;
            // P15 : une décision attend (pause) ; fermée par Échap ou B, un moment clé vaut « laisser jouer », un temps mort est annulé
            if (fen != null) { if (!Fenetre.Ouverte) Decide(d, fen == "mc" ? "laisser" : null); return; }
            if (ev != null && now - t0 < dur) return;
            if (lec.RalentiPrevu(now)) return;
            if (d.Moment != null) { OuvrirMoment(d); return; }
            Evenement e;
            if (sautMc)
            {
                var l = d.Sauter();
                foreach (var x in l.Take(Math.Max(0, l.Count - 1))) if (x.Kind == "demo" || x.Kind == "save" && x.Cadre) Ligne(x);
                e = l.Count > 0 ? l[l.Count - 1] : null;
            }
            else e = Rejeu.Count > 0 ? Rejeu.Dequeue() : d.Pas();
            if (e == null) { FinManche(d); return; }
            ev = e; t0 = now;
            MajElan(d);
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
                case "save": so.Touche(1); Stade3D.I?.Secouer(e.Sub == "bigsave" ? .25f : .15f); Stade3D.I?.Moment(e.Sub == "bigsave" ? .8f : .35f); so.Clameur(e.Sub == "bigsave" ? .3f : .16f, 2.2f); break;
                case "prog": so.Touche(e.Sub == "flick" || e.Aer ? 1 : .6f); break;
                case "lost": so.Touche(.8f); break;
                case "miss": so.Vent(); break;
            }
        }

        void Hud(Evenement e)
        {
            var d = D;
            if (e.Sc != null) { scA.text = e.Sc[0].ToString(); scB.text = e.Sc[1].ToString(); Stade3D.I?.Tableau(e.Sc[0], e.Sc[1]); }
            horloge.text = e.TEnd > 300 ? "+" + Temps(e.TEnd - 300) : Temps(300 - e.TEnd);
            horlogeS.text = d.G != null && d.G.Ot ? T("u.md.prol") : "";
            if (e.Pos != null && jaugeL[0] != null)
                for (int i = 0; i < 6 && i < e.Pos.Length; i++)
                {
                    var q = e.Pos[i];
                    if (q == null || q.Absent) { jaugeL[i].style.display = DisplayStyle.None; continue; }
                    jaugeL[i].style.display = DisplayStyle.Flex;
                    if (jaugeN[i].text != q.Name) jaugeN[i].text = q.Name;
                    float v = q.Vis ? Mathf.Clamp((float)q.Boost, 0, 100) : 0;
                    jaugeF[i].style.width = Length.Percent(v);
                    int vi = Mathf.RoundToInt(v);
                    if (jaugeV[i] != null && jaugeVu[i] != vi) { jaugeVu[i] = vi; jaugeV[i].text = vi.ToString(); }
                    jaugeL[i].EnableInClassList("vide", v < 12);
                }
            if (e.Kind == "goal" || e.Kind == "demo")
            {
                string nom = e.Act?.P?.Nom ?? "";
                float duree = (e.Kind == "goal" ? 2.8f : 1.5f) / Math.Max(1, vitesse * .7f);
                if (e.Kind == "goal")
                {
                    dernierBut = e;
                    int camp = e.Goal == 0 ? 0 : 1;
                    var eq = camp == 0 ? d.U : d.O;
                    // passe 21 : le score d'après le but passe sur la plaque (en grand, le chiffre du camp qui marque allumé) ; la ligne
                    // du buteur garde la passe et le type de but (une seule place pour le score)
                    carton?.Montrer(camp, T("u.ec.but"), nom, LigneBut(e, d, false), eq?.Id, eq?.Short, duree, e.Sc);
                    Pouls(camp == 0 ? scA : scB);
                }
                else
                {
                    // démolition : la même plaque en petit et neutre, sans éclair (le but reste le seul grand moment)
                    var eq = e.Act != null && d.G != null && d.G.S[1].Pl.Contains(e.Act) ? d.O : d.U;
                    carton?.Montrer(-1, T("u.md.demo"), nom, e.Opp?.P?.Nom != null ? T("u.ec.demo.sur", ("j", e.Opp.P.Nom)) : null, eq?.Id, eq?.Short, duree);
                }
            }
            string cap = repl.TryGetValue(e, out var rp) && rp.Count > 0 ? rp[0].Txt : Langue.Coeur(e.Txt);
            if (tv == null && !string.IsNullOrEmpty(cap) && (e.Kind == "goal" || e.Kind == "save" || e.Kind == "demo" || e.Ot))
            {
                castL.text = Typo(cap); castB.style.display = DisplayStyle.Flex;
                castFin = Lecture.Maintenant + (e.Kind == "goal" ? 5f : 2.6f) / vitesse;
            }
        }

        /// <summary>Ligne du bandeau du buteur : passe décisive, type de but (aérien, de loin, contre, rebond, sur la sirène), score.</summary>
        static string LigneBut(Evenement e, SerieDirecte d, bool score = true)
        {
            var parts = new List<string>();
            if (e.Assist?.P != null && e.Assist != e.Act) parts.Add(T("u.md.but.passe", ("j", e.Assist.P.Nom)));
            else parts.Add(T("u.ec.but.solo"));
            string genre = e.Buzzer ? "buzzer" : e.Aer ? "aer" : e.Far ? "loin" : e.Ctr ? "ctr" : e.Reb ? "reb" : null;
            if (genre != null) parts.Add(T("u.ec.but." + genre));
            if (score && e.Sc != null && e.Sc.Length >= 2) parts.Add($"{d.U.Short} {e.Sc[0]} – {e.Sc[1]} {d.O.Short}");
            return string.Join("  ·  ", parts);
        }

        /// <summary>Pouls du chiffre du score qui change (1,18 puis retour en 350 ms ease-out-back, EcransC.uss).</summary>
        static void Pouls(Label l)
        {
            if (l == null || FondArene.Reduit) return;
            l.AddToClassList("ec-pouls");
            l.schedule.Execute(() => l.RemoveFromClassList("ec-pouls")).StartingIn(40);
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
                if (x.Consultant) { t.AddToClassList("md-an"); t.text = Typo(DiffusionTV.Nom(true).ToUpperInvariant() + " · " + x.Txt); }
            }
            feed.Q(className: "md-attente")?.RemoveFromHierarchy();
            feed.Insert(0, l);
            if (ongletCote != "fil") ongFil?.AddToClassList("neuf");
            while (feed.childCount > 60) feed.RemoveAt(feed.childCount - 1);
        }

        /* ---------- P15 : élan, temps mort, moment clé, consignes individuelles ---------- */

        /// <summary>Barre d'élan sous le tableau d'affichage : bleu = votre équipe, orange = l'adversaire ; elle bascule en 200 ms.</summary>
        void Elan(VisualElement scene, Coeur.Moteur.Equipe u, Coeur.Moteur.Equipe o)
        {
            var el = El(scene, "col", "dx-elan"); el.pickingMode = PickingMode.Ignore;
            var t = El(el, "ligne", "dx-elan-t");
            L(t, u.Short, "tiny", "md-cb"); Sp(t); L(t, T("u.dx.elan").ToUpperInvariant(), "tiny", "dx-elan-n"); Sp(t); L(t, o.Short, "tiny", "md-co");
            elanB = El(el, "dx-elan-b"); elanF = El(elanB, "dx-elan-f"); El(elanB, "dx-elan-c");
            foreach (var x in el.Query<VisualElement>().ToList()) x.pickingMode = PickingMode.Ignore;
            if (etape != "live") el.style.display = DisplayStyle.None;   // pas de style en ligne en direct : l'entrée des équipes la masque (Diffusion.uss)
        }

        void MajElan(SerieDirecte d)
        {
            if (elanF == null) return;
            double v = d.ElanDirect?.V ?? 0;
            elanF.style.width = Length.Percent((float)(50 + v / 2));
            elanB.EnableInClassList("chaud", Math.Abs(v) >= BordTerrain.SEUIL);
            elanB.EnableInClassList("pour", v > 0);
        }

        void MajTm(SerieDirecte d)
        {
            if (tmBtn == null) return;
            bool ok = d.PeutTempsMort;
            tmBtn.text = ok ? "⏸  " + T("u.dx.tmN", ("n", 1)) : T("u.dx.tm.pris");
            tmBtn.SetEnabled(ok);
        }

        /// <summary>Le temps mort (un par manche) : le match s'arrête, trois messages possibles, la réaction attendue de vos joueurs.</summary>
        public void OuvrirTempsMort(SerieDirecte d = null)
        {
            d = d ?? D;
            if (d == null || etape != "live" || fen != null || !d.PeutTempsMort) return;
            fen = "tm";
            Tiroir(true, false, true);   // passe AAA 3 : le temps mort ouvre le tiroir des consignes (le réglage mémorisé ne change pas)
            var box = Boite(T("u.dx.tm.t"), T("u.dx.tm.q"), d);
            var (k, v) = d.Bord.PlanPropose();
            string plan = T("tac.n." + k) + " : " + T($"tac.o.{k}.{v}").ToLowerInvariant();
            foreach (var c in new[] { "calmer", "pousser", "plan" })
                Choix(box, d, c, T("u.dx.ch." + c), T("u.dx.ch." + c + ".d", ("r", plan)), d.Bord.Attendu(c));
            var an = B(box, T("u.dx.annuler"), () => Decide(d, null), "btn", "g", "s"); an.style.alignSelf = Align.Center; an.style.marginTop = 12;
        }

        /// <summary>Le moment clé : l'élan a basculé, le match s'arrête et demande une décision (2 ou 3 choix selon le sens).</summary>
        void OuvrirMoment(SerieDirecte d)
        {
            var m = d.Moment; if (m == null || fen != null) return;
            fen = "mc";
            Sons.I?.Clameur(.25f, 1.6f);
            var box = Boite(T("u.dx.mc.t"), m.Sens == "contre" ? T("u.dx.mc.contre", ("e", d.O.Name)) : T("u.dx.mc.pour"), d);
            box.AddToClassList(m.Sens == "contre" ? "contre" : "pour");
            string plan = m.TacK != null ? T("tac.n." + m.TacK) + " : " + T($"tac.o.{m.TacK}.{m.TacV}").ToLowerInvariant() : "";
            foreach (var c in m.Choix)
            {
                string att = c == "replacer" ? d.Bord.Consignes.ContainsKey(m.Pid ?? "") ? "moyen" : Adh(d, m.Pid) : d.Bord.Attendu(c == "approche" ? "plan" : c);
                Choix(box, d, c, T("u.dx.ch." + c, ("j", m.Nom ?? "")), T("u.dx.ch." + c + ".d", ("r", plan), ("j", m.Nom ?? "")), att);
            }
        }

        static string Adh(SerieDirecte d, string pid)
        {
            var x = d.G?.S[0].Pl.FirstOrDefault(y => y.P.Id == pid); if (x == null) return "moyen";
            double a = d.Bord.Adhesion(x.P, "def", x.Role);
            return a >= .95 ? "bien" : a >= .6 ? "moyen" : "mal";
        }

        /// <summary>Fenêtre de décision (par-dessus le direct, qui reste visible) : titre, la question, le contexte (score, temps, élan).</summary>
        VisualElement Boite(string titre, string question, SerieDirecte d)
        {
            var box = Fenetre.Ouvrir(null, "dx-fen");
            box.parent.AddToClassList("dx-voile");
            DansLaScene(box);
            L(box, titre.ToUpperInvariant(), "b-surtitre", "dx-titre");
            L(box, question, "titre-2", "dx-q");
            var g = d.G; double el = d.ElanDirect?.V ?? 0;
            L(box, T("u.dx.tm.ctx", ("a", g.Sc[0]), ("b", g.Sc[1]), ("t", g.T > 300 ? "+" + Temps(g.T - 300) : Temps(300 - g.T)), ("e", (el >= 0 ? "+" : "") + Math.Round(el))), "tiny", "mute", "dx-ctx");
            El(box, "ligne", "dx-choix");
            box.schedule.Execute(() => box.AddToClassList("on")).StartingIn(16);
            return box;
        }

        /// <summary>
        /// 5e vérification : centrée sur tout l'écran, la fenêtre (980 px) débordait du cadre 3D d'environ 25 px sur la colonne de
        /// droite. Le voile garde tout l'écran mais ses marges ramènent la fenêtre au centre du cadre du match, sans en dépasser.
        /// </summary>
        void DansLaScene(VisualElement box)
        {
            var voile = box.parent; var cq = Jeu.I.Calque;
            if (voile == null || sceneM?.panel == null || cq == null) return;
            Rect r = sceneM.worldBound, c = cq.worldBound;
            // tiroir des consignes ouvert : la fenêtre se centre sur la partie de l'image qu'il laisse libre
            if (tiroir == true && cote != null && cote.ClassListContains("md-tiroir")) { float wt = cote.resolvedStyle.width; if (!(wt > 0)) wt = 400; r.xMax -= wt; }
            if (r.width < 320 || r.height < 240 || c.width < 1) return;
            voile.style.paddingLeft = Mathf.Max(0, r.xMin - c.xMin); voile.style.paddingRight = Mathf.Max(0, c.xMax - r.xMax);
            voile.style.paddingTop = Mathf.Max(0, r.yMin - c.yMin); voile.style.paddingBottom = Mathf.Max(0, c.yMax - r.yMax);
            box.style.maxWidth = r.width - 32; box.style.maxHeight = r.height - 16;
        }

        void Choix(VisualElement box, SerieDirecte d, string cle, string titre, string desc, string attendu)
        {
            var b = B(box.Q(className: "dx-choix"), "", () => Decide(d, cle), "dx-ch");
            L(b, titre, "dx-ch-t");
            L(b, desc, "petit", "mute", "dx-ch-d");
            L(b, T("u.dx.attendu", ("r", T("u.dx.rea." + attendu))), "tiny", "dx-r", attendu);
        }

        /// <summary>Applique le choix (null = rien), ferme la fenêtre et montre la décision sur le direct (bandeau, commentaire, élan).</summary>
        void Decide(SerieDirecte d, string cle)
        {
            string type = fen; fen = null;
            Fenetre.Fermer();
            if (cle == null || d.G == null) { MajTm(d); return; }
            DecisionDirect x = type == "mc" ? d.Repondre(cle) : d.TempsMort(cle);
            if (x == null) { MajTm(d); return; }
            Jeu.I.Sauver();
            string nom = T("u.dx.ch." + cle, ("j", x.Nom ?? ""));
            banniere.text = Typo(T("u.dx.ban", ("t", T(type == "mc" ? "u.dx.mc.t" : "u.dx.tm.t").ToUpperInvariant()), ("c", nom)) + "\n" + T("u.dx.ban.r", ("r", T("u.dx.rea." + x.Reaction))));
            banniere.RemoveFromClassList("b"); banniere.RemoveFromClassList("o"); banniere.AddToClassList("n");
            banniere.style.display = DisplayStyle.Flex; banFin = Lecture.Maintenant + 2.2f;
            LigneDecision(x);
            MajTm(d); MajElan(d);
            if (cle == "replacer") ConsJoueurs(d);
        }

        void LigneDecision(DecisionDirect x)
        {
            if (feed == null) return;
            feed.Q(className: "md-attente")?.RemoveFromHierarchy();
            var l = El("ligne-haut", "md-fl", "dx-fl");
            L(l, Temps(300 - Math.Min(300, x.T)), "md-tm");
            var t = L(l, BilanSerie.Phrase(x), "petit", "rx-txt"); t.style.flexShrink = 1; t.style.flexGrow = 1;
            feed.Insert(0, l);
        }

        /// <summary>Consignes individuelles : pour chaque joueur sur le terrain, libre / attaque / défense / démos, et « Recadrer » (une fois par manche).
        /// La réaction du joueur (selon son caractère) s'affiche à côté de son nom.</summary>
        void ConsJoueurs(SerieDirecte d)
        {
            if (consJ == null) return;
            consJ.Clear();
            Regie.Titre(consJ, T("u.dx.cons.t"));
            var C = Jeu.I.C;
            var pls = d.G != null ? d.G.S[0].Pl.Select(x => (x.P, x.Role)).ToList()
                : d.U.Starters.Select(id => C.Pl(id)).Where(p => p != null).Select(p => (p, d.U.RoleDe(p.Id) ?? p.Role)).ToList();
            foreach (var (p, role) in pls)
            {
                var pid = p.Id;
                var l = El(consJ, "col", "dx-cj");
                var h = El(l, "ligne");
                L(h, p.Nom, "petit", "gras");
                L(h, Regie.Role(role), "tiny", "mute").style.marginLeft = 8;
                Sp(h);
                var rea = L(h, "", "tiny", "dx-rea");
                // la dernière réaction du joueur dans cette manche reste affichée quand l'écran se reconstruit
                var der = d.G == null ? null : d.Decisions.LastOrDefault(x => x.Pid == pid && x.Manche == d.Games.Count + 1 && (x.Type == "cj" || x.Type == "rec"));
                if (der != null) Reaction(rea, T((der.Type == "rec" ? "u.dx.rec." : "u.dx.cons.r.") + der.Reaction), der.Reaction);
                var seg = El(l, "seg", "md-seg", "md-seg-ic"); seg.style.marginTop = 4;
                var bs = new List<Button>();
                d.Consignes.TryGetValue(pid, out var cur);
                foreach (var c in new[] { "libre", "att", "def", "demo" })
                {
                    var cc = c; Button b = null;
                    b = BoutonIcone(seg, "c-" + c, T("u.dx.cons." + c), () =>
                    {
                        var r = d.Consigne(pid, cc == "libre" ? null : cc);
                        foreach (var x in bs) x.EnableInClassList("on", x == b);
                        if (cc != "libre") { Reaction(rea, T("u.dx.cons.r." + r), r); if (d.G != null) LigneDecision(d.Decisions.Last()); }
                        else rea.text = "";
                        Jeu.I.Sauver();
                    });
                    if ((cur ?? "libre") == c) b.AddToClassList("on");
                    bs.Add(b);
                }
                if (d.G != null)
                {
                    Button rb = null;
                    // passe 10 (jury 9, n° 64) : l'icône « msg » était une enveloppe : vraie bulle de parole (on parle au joueur,
                    // « Have a word » en anglais) ; le bouton passe sur la ligne du nom : une rangée de moins par joueur, le tiroir
                    // montre le plan de jeu en entier (Pression n'est plus coupé)
                    rb = B(h, "", () =>
                    {
                        var x = d.Recadrer(pid); if (x == null) return;
                        Reaction(rea, T("u.dx.rec." + x.Reaction), x.Reaction); rb.SetEnabled(false); LigneDecision(x); Jeu.I.Sauver();
                    }, "btn", "s", "g", "dx-rec", "ec-rec");
                    rb.Add(new Icone(EcC.IconeBulle, 16)); L(rb, T("u.dx.recadrer"), "ec-rec-t").pickingMode = PickingMode.Ignore;
                    rb.tooltip = T("u.dx.recadrer");
                    rb.SetEnabled(d.Bord != null && !d.Bord.Recadres.Contains(pid) && !d.G.Done);
                }
            }
        }

        static void Reaction(Label l, string txt, string niveau)
        {
            l.text = txt;
            foreach (var n in new[] { "bien", "moyen", "mal" }) l.EnableInClassList(n, n == niveau);
            l.RemoveFromClassList("on"); l.schedule.Execute(() => l.AddToClassList("on")).StartingIn(16);
        }

        /// <summary>Couleur principale d'un club (livrée des voitures).</summary>
        static Color? Club(Coeur.Moteur.Equipe e)
        {
            // P24 : livrée du pack de monde (couleur de carrosserie), sinon la couleur du club
            var lv = e != null ? Jeu.I?.C?.S?.Pack?.Carrosserie(e.Id) : null;
            if (lv != null) return Dessin.Couleur(lv);
            return e?.Col != null && e.Col.Length > 0 && !string.IsNullOrEmpty(e.Col[0]) ? Dessin.Couleur(e.Col[0]) : (Color?)null;
        }

        /// <summary>Accent de la livrée d'un club (P25) : troisième couleur du pack P24, sinon seconde couleur du club.</summary>
        static Color? Accent(Coeur.Moteur.Equipe e)
        {
            var lv = e != null ? Jeu.I?.C?.S?.Pack?.Livrees.Ou(e.Id) : null;
            if (lv != null && lv.Couleurs.Count > 2 && !string.IsNullOrEmpty(lv.Couleurs[2])) return Dessin.Couleur(lv.Couleurs[2]);
            return e?.Col != null && e.Col.Length > 1 && !string.IsNullOrEmpty(e.Col[1]) ? Dessin.Couleur(e.Col[1]) : (Color?)null;
        }

        /// <summary>Modèle 3D d'un joueur du match (P25) : celui de sa voiture de la Concession, sinon −1 (le stade le tire de son pseudo).</summary>
        static int ModeleDe(string nom)
        {
            var C = Jeu.I?.C; if (C == null || D == null) return -1;
            foreach (var e in new[] { D.U, D.O })
                if (e != null)
                    foreach (var id in e.Roster)
                    {
                        var p = C.Pl(id);
                        if (p != null && p.Nom == nom && p.Vh is int v && v >= 0 && v < Stade3D.DE_CONCESSION.Length) return Stade3D.DE_CONCESSION[v];
                    }
            return -1;
        }

        static string Temps(double s) { int x = (int)Math.Max(0, Math.Round(s)); return $"{x / 60}:{x % 60:00}"; }

        void FinManche(SerieDirecte d)
        {
            d.FinirManche();
            etape = "post"; ev = null;
            Jeu.I.Sauver();
            Jeu.I.Afficher(new MatchDirect(), false);
        }

        /* ---------- après la manche ---------- */
        /// <summary>
        /// Jury 3 : titre d'après-match sur un vrai panneau (dégradé sombre opaque en haut de l'image, liseré à la couleur du résultat),
        /// le score écrit une seule fois et toujours dit pour ce qu'il est : fin de série (score de la série, puis la dernière manche,
        /// celle des écrans géants du stade) ou fin de manche (score de la manche avec les sigles, puis la série).
        /// </summary>
        void TitrePost(SerieDirecte d, Manche g, bool fini)
        {
            if (sceneM == null) return;
            bool gagne = fini ? d.Wa > d.Wb : g.Sc[0] > g.Sc[1];
            var tp = new VisualElement { pickingMode = PickingMode.Ignore }; tp.AddToClassList("md-tpost");
            tp.AddToClassList(gagne ? "gagne" : "perdu");
            Color acc = gagne ? Regie.Bon : Regie.Mauvais; // règle unique du résultat (systeme-design.md)

            Label sousL = null;
            tp.generateVisualContent += mgc =>
            {
                var r = new Rect(0, 0, mgc.visualElement.layout.width, mgc.visualElement.layout.height);
                if (float.IsNaN(r.width) || r.width < 4 || r.height < 4) return;
                var n = new Color(0.02f, 0.03f, 0.05f, 1);
                // jury 4 : le liseré barrait le sous-titre (placé à 72 % de la hauteur, sur le texte) et le tableau de score du stade
                // transparaissait derrière le titre. Le panneau est désormais opaque jusqu'au liseré, posé 12 px SOUS le sous-titre
                // mesuré, puis s'efface en 40 px
                float bas = sousL != null && !float.IsNaN(sousL.layout.yMax) && sousL.layout.yMax > 0 ? sousL.layout.yMax : r.height * .72f;
                // passe 10 (jury 9, n° 20) : deux mini-tableaux « U 5 » du stade (écrans géants vus de loin, illisibles) flottaient
                // juste sous le liseré : la plaque reste opaque 52 px de plus (padding bas de .md-tpost, Theme/EcransC.uss) et les
                // couvre ; le liseré reste 12 px sous le sous-titre
                float lis = Mathf.Min(bas + 12, r.height - 4);
                float hp = Mathf.Min(bas + 64, r.height - 4);
                // jury 5 (bug) : « DÉFAITE 0 – 3 » se superposait encore au mot du décor 3D et aux sigles des écrans géants (image HDR
                // du stade : 3 % de transparence suffisaient à les laisser passer). Plaque TOTALEMENT opaque jusqu'au liseré, fondu court.
                Dessin.Degrade(mgc, new Rect(0, 0, r.width, hp), n, n, n, n);
                Dessin.Degrade(mgc, new Rect(0, hp, r.width, Mathf.Min(40, r.height - hp)), n, n, Dessin.A(n, 0), Dessin.A(n, 0));
                // liseré du résultat sous le titre, plein au centre et qui s'efface sur les côtés
                float y = lis - 3, cx = r.width / 2, lw = Mathf.Min(r.width * .5f, 520);
                Dessin.Degrade(mgc, new Rect(cx - lw, y, lw, 3), Dessin.A(acc, 0), acc, acc, Dessin.A(acc, 0));
                Dessin.Degrade(mgc, new Rect(cx, y, lw, 3), acc, Dessin.A(acc, 0), Dessin.A(acc, 0), acc);
            };
            string sur, grand, sous;
            if (fini)
            {
                sur = T("u.md.serie").ToUpperInvariant() + " · BO" + d.Bo;
                grand = (gagne ? T("u.pq.victoire") : T("u.pq.defaite")).ToUpperInvariant() + $"   {d.Wa} – {d.Wb}";
                sous = T("u.md.post.der", ("n", d.Games.Count), ("a", g.Sc[0]), ("b", g.Sc[1]));
            }
            else
            {
                sur = T("u.md.finmanche", ("n", d.Games.Count));
                // passe 7 : chaque sigle à la couleur de son CAMP (bleu à gauche, orange à droite, comme le HUD), le score à la couleur du résultat
                grand = $"<color=#{ColorUtility.ToHtmlStringRGB(EcC.BleuT)}>{d.U.Short}</color>   {g.Sc[0]} – {g.Sc[1]}   <color=#{ColorUtility.ToHtmlStringRGB(EcC.OrangeT)}>{d.O.Short}</color>";
                sous = T("u.md.post.serie", ("a", d.Wa), ("b", d.Wb), ("n", d.Bo));
            }
            L(tp, sur, "md-tpost-s").pickingMode = PickingMode.Ignore;
            if (fini) L(tp, grand, "md-tpost-t").pickingMode = PickingMode.Ignore;
            else
            {
                // passe 8 : fin de manche, les deux écussons (filet du club) encadrent « EMB 1 – 6 CYC » écrit aux couleurs de camp
                var lg = El(tp, "ligne", "ec-tpost-l"); lg.pickingMode = PickingMode.Ignore;
                EcC.Marque(lg, d.U, 0, 44);
                L(lg, grand, "md-tpost-t").pickingMode = PickingMode.Ignore;
                EcC.Marque(lg, d.O, 1, 44);
            }
            sousL = L(tp, sous, "md-tpost-d"); sousL.pickingMode = PickingMode.Ignore;
            tp.RegisterCallback<GeometryChangedEvent>(_ => tp.MarkDirtyRepaint());
            int i = image3D != null ? sceneM.IndexOf(image3D) : -1;
            var vp = sceneM.Q(className: "md-voile-post");
            if (vp != null) i = sceneM.IndexOf(vp);
            sceneM.Insert(Math.Max(0, i + 1), tp);
            banniere.style.display = DisplayStyle.None;
        }

        void Apres(SerieDirecte d)
        {
            var g = d.Last; var x0 = d.Manches.Last();
            bool fini = d.Finie;
            lec.Placer(Lecture.Engagement(g.S[0].Pl.Select(x => x.P.Nom).ToList(), g.S[1].Pl.Select(x => x.P.Nom).ToList()));
            // passe 11 (jury 10, n° 36) : plus de terrain vide derrière le résultat : les voitures du vainqueur font un tour d'honneur
            feteCamp = (fini ? d.Wa > d.Wb : g.Sc[0] > g.Sc[1]) ? 0 : 1;
            Fete(Lecture.Maintenant, true);
            // passe 13 (jury 12, n° 5) : la fête du dernier but (lyres, bandeaux, écran à la couleur du buteur) s'arrête derrière le
            // résultat : la scène garde l'éclairage neutre, les deux couleurs d'équipe se lisent
            if (Stade3D.I != null) Stade3D.I.CalmerFete();
            TitrePost(d, g, fini);

            if (fini)
            {
                // fin de série : une seule source par vue, intitulée. « Série » (par défaut) : cumuls des manches, comme le carton
                // de l'homme du match et les stats télé de la série ; « Manche n » : la dernière manche seule (avant, le panneau
                // montrait la manche 3 sous un carton qui parlait de toute la série : 5 buts contre 1, deux MVP, démos 0–0 contre 0/4)
                var segV = El(cote, "seg", "md-vue-seg");
                var vueC = El(cote, "col");
                Button bS = null, bM = null;
                void Montrer(bool serie)
                {
                    vueSerie = serie; vueC.Clear();
                    bS.EnableInClassList("on", serie); bM.EnableInClassList("on", !serie);
                    if (serie) ApresSerie(vueC, d); else ApresManche(vueC, d, g, x0, true);
                }
                bS = B(segV, T("u.md.vue.serie"), () => Montrer(true), "seg-b");
                // passe 18 (jury 17, n° 7 : bloc EMB/CYC sous le fondu de l'onglet Manche) : le score de la manche passe dans l'onglet,
                // le titre « MANCHE 3 : 0 – 5 » (redite de l'onglet) quitte le panneau : une ligne de plus pour le tableau et les barres
                bM = B(segV, T("u.md.mancheN", ("n", d.Games.Count)) + " · " + g.Sc[0] + " – " + g.Sc[1] + (g.Ot ? " " + T("u.md.ot") : ""), () => Montrer(false), "seg-b");
                Montrer(vueSerie);
            }
            else ApresManche(cote, d, g, x0);
            // passe 15 (jury 13, n° 1) : le panneau d'après-manche se termine sur une ligne entière du tableau (pli propre : la ligne
            // coupée par le fondu passe sous le pli, rendue au défilement)
            if (cote is ScrollView csv) Densite.Sur(csv, "md-apres");
            if (!fini)
            {
                consJ = El(cote, "col"); consJ.style.marginTop = 18; ConsJoueurs(d);
                Regie.Titre(cote, T("u.md.ajust")).style.marginTop = 18; Consignes(cote, d.U);
            }

            if (fini)
            {
                // jury 5 : plus de « Série perdue » isolé en bas à gauche (le titre dit déjà le résultat) : la barre rappelle la suite
                L(ctl, T("u.ec.post.suite"), "t-legende", "ec-post-suite");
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

        /// <summary>Camp qui célèbre après la manche ou la série (0 vous, 1 l'adversaire), −1 hors de l'après-match.</summary>
        int feteCamp = -1;

        /// <summary>
        /// Passe 11 (jury 10, n° 36) : scène vivante derrière le résultat. Les voitures du vainqueur tournent lentement autour du ballon
        /// posé au rond central (tour d'honneur, une voiture tous les 120°), les autres garés en rang au fond (passe 13). Affichage seul : la
        /// manche est finie, rien du résultat n'est lu ni changé. Animations réduites : voitures garées en étoile autour du ballon.
        /// </summary>
        void Fete(float now, bool placer = false)
        {
            if (etape != "post" || feteCamp < 0) return;
            float t = FondArene.Reduit ? 0 : now * .6f * (feteCamp == 0 ? 1 : -1);
            // passe 13 (jury 12, n° 5 et 7) : les deux équipes dans le cadre, au-dessus de la carte du bas. Le vainqueur tourne sur
            // une ellipse plate derrière le ballon (repère du terrain : y négatif = loin de la caméra, haut de l'image) ; le perdant
            // est garé en rang au fond, tourné vers le ballon (avant, il restait à l'engagement, hors champ : la scène était toute
            // d'une couleur). La séparation de la Lecture garde chaque voiture hors des autres.
            int perdants = 0;
            for (int i = 0; i < 6; i++) { var c = lec.V[i]; if (c.team != feteCamp && c.vis && !c.absent) perdants++; }
            int k = 0, r = 0;
            for (int i = 0; i < 6; i++)
            {
                var c = lec.V[i];
                if (!c.vis || c.absent) continue;
                if (c.team == feteCamp)
                {
                    float a = t + k++ * 2.0944f;
                    // passe 15 (jury 13, « poses de podium aérées ») : ellipse plus ronde (0,21 × 0,11 au lieu de 0,2 × 0,07) : à l'écran,
                    // la profondeur écrasée collait les voitures de devant et de derrière au ballon
                    c.tx = Mathf.Cos(a) * FETE_RX; c.ty = FETE_Y + Mathf.Sin(a) * FETE_RY;
                    if (placer || FondArene.Reduit) { c.x = c.tx; c.y = c.ty; c.a = a + (feteCamp == 0 ? 1.5708f : -1.5708f); c.s = 0; }
                }
                else
                {
                    c.tx = (r++ - (perdants - 1) * .5f) * RANG_ECART; c.ty = RANG_Y;
                    if (placer) { c.x = c.tx; c.y = c.ty; c.a = Mathf.Atan2(-c.y, -c.x); c.s = 0; }
                }
            }
        }

        /// <summary>Centre (y) de l'ellipse du tour d'honneur et rang des perdants (repère du terrain, négatif = haut de l'image).</summary>
        const float FETE_Y = -.14f, RANG_Y = -.36f;
        /// <summary>Passe 15 : rayons de l'ellipse du tour d'honneur et écart des perdants garés (affichage seul).</summary>
        const float FETE_RX = .21f, FETE_RY = .11f, RANG_ECART = .21f;

        /// <summary>Vue de fin de série affichée (série par défaut ; le choix reste le temps de la session).</summary>
        static bool vueSerie = true;
        /// <summary>Captures : vue de fin de série imposée (-manche : la dernière manche).</summary>
        internal static bool VueSerie { set => vueSerie = value; }

        /// <summary>Après une manche : titre, chiffres, pourquoi gagné ou perdu, décisions et tableau des joueurs de cette manche.</summary>
        static void ApresManche(VisualElement cote, SerieDirecte d, Manche g, MancheJouee x0, bool onglet = false)
        {
            if (!onglet) Regie.Titre(cote, T("u.md.mancheres", ("n", d.Games.Count), ("a", g.Sc[0]), ("b", g.Sc[1])) + (g.Ot ? " " + T("u.md.ot") : ""));
            // passe 11 (jury 10, n° 38) : « Pourquoi vous avez perdu » restait sous le pli sur les trois captures : la cause en tête
            // du panneau, puis les chiffres et le tableau des joueurs
            var pq = El(cote, "col", "md-pq", "ec-pq-haut");
            var pqT = L(pq, g.Sc[0] > g.Sc[1] ? T("u.pq.gagne") : T("u.pq.perdu"), "titre-2");
            BilanSerie.Raisons(pq, g, x0.Evs, d.U.Tac, court: true);
            // passe 18 (jury 17, n° 7 : « Boost moyen » dans le fondu en fin de manche) : les deux premières raisons dans le panneau,
            // la suivante en infobulle du titre (toutes restent dans le bilan de la série) : le tableau et les barres tiennent au-dessus du pli
            var rs = pq.Query(className: "pq-r").ToList();
            for (int i = 2; i < rs.Count; i++)
            {
                var tx = rs[i].Query<Label>(className: "rx-txt").ToList().Select(x => x.text).FirstOrDefault();
                if (!string.IsNullOrEmpty(tx)) pqT.tooltip = (string.IsNullOrEmpty(pqT.tooltip) ? "" : pqT.tooltip + "\n") + tx;
                rs[i].style.display = DisplayStyle.None;
            }
            // passe 16 (jury 15, n° 15 : ligne Lumux coupée sous l'onglet « Manche 3 », tableau Cyclone sous le pli en fin de manche) :
            // le tableau des joueurs passe AVANT les barres comparées, il tient en entier à 1600 × 900 ; les barres suivent, chaque
            // ligne « ds-pli » (le pli tombe entre deux lignes entières)
            Stats(cote, g, d, true);
            // passe 17 (jury 16, n° 10 : barres EMB/CYC sous le pli) : barres compactes (une ligne de 20 px, écussons réduits), sans
            // les chiffres à 0 des deux côtés (rien à comparer) ; tableau des joueurs resserré
            var cmp = Comparer(cote, d, Diffusion.Stats(new[] { x0 }), true);
            cmp.style.marginTop = 10;
            foreach (var x in cmp.Children()) x.AddToClassList("ds-pli");
            TenirBloc(cote, cmp, pqT, rs);
            var dm = d.Decisions.Where(x => x.Manche == d.Games.Count).ToList();
            if (dm.Count > 0) { Regie.Titre(cote, T("u.dx.bilan")).style.marginTop = 16; BilanSerie.Decisions(cote, dm, false); }
        }

        /// <summary>
        /// Passe 29 (jury 28, « petites coupes 720p : HDM ») : sous l'onglet « Manche n », la ligne « Démos » des barres comparées
        /// tombait sous le pli (repoussée par le pli propre : le bloc paraissait coupé en bas). À la première mise en page, tant que
        /// le bas du bloc touche la bande du fondu (56 px), le panneau se resserre d'un cran : 1. lignes serrées (« ec-md-serre »,
        /// EcransC.uss) ; 2. la deuxième raison passe en infobulle du titre (comme la troisième). Une fois par panneau, avant le pli
        /// propre (Densite mesure après 30 ms et deux niveaux) : pas d'oscillation.
        /// </summary>
        static void TenirBloc(VisualElement cote, VisualElement bloc, Label pqT, List<VisualElement> raisons)
        {
            int cran = 0;
            void Verifier(GeometryChangedEvent _)
            {
                var sv = bloc.GetFirstAncestorOfType<ScrollView>();
                if (sv == null || cran >= 2 || bloc.panel == null) return;
                float vue = sv.contentViewport.layout.height;
                if (float.IsNaN(vue) || vue < 200 || float.IsNaN(bloc.layout.height)) return;
                float y = 0; for (var x = (VisualElement)bloc; x != null && x != sv.contentContainer; x = x.hierarchy.parent) y += x.layout.y;
                float ajout = 0; foreach (var r in bloc.Children()) if (r.ClassListContains("ds-sous-pli")) ajout += r.resolvedStyle.marginTop;
                if (y + bloc.layout.height - ajout <= vue - 56) return;
                cran++;
                if (cran == 1) { sv.AddToClassList("ec-md-serre"); return; }
                var vis = raisons.Where(r => r.resolvedStyle.display != DisplayStyle.None).ToList();
                if (vis.Count < 2) return;
                var tx = vis[1].Query<Label>(className: "rx-txt").ToList().Select(x => x.text).FirstOrDefault();
                if (!string.IsNullOrEmpty(tx)) pqT.tooltip = tx + (string.IsNullOrEmpty(pqT.tooltip) ? "" : "\n" + pqT.tooltip);
                vis[1].style.display = DisplayStyle.None;
            }
            bloc.RegisterCallback<GeometryChangedEvent>(Verifier);
        }

        /// <summary>
        /// Fin de série, vue « Série » : les cumuls de toutes les manches (tirs, possession, démos par Diffusion.Stats, la source des
        /// stats télé), le tableau des joueurs cumulé (buts, passes, arrêts, tirs, démos, note moyenne) et l'homme du match marqué
        /// (Diffusion.Elire, la source du carton télé).
        /// </summary>
        static void ApresSerie(VisualElement cote, SerieDirecte d)
        {
            var manches = d.Manches.Where(m => m?.G != null).ToList();
            Regie.Titre(cote, T("u.md.serieres", ("a", d.Wa), ("b", d.Wb), ("n", manches.Count)));
            var st = Diffusion.Stats(manches);
            Comparer(cote, d, st);
            // le carton de l'homme du match et ce tableau viennent des mêmes manches
            var hdm = Diffusion.Elire(manches.Select(m => m.G).ToList(), d.Wa > d.Wb ? 0 : 1);
            var t = El(cote, "col", "md-stats", "ec-md-serie"); t.style.marginTop = 12;
            // passe 13 (jury 12, n° 5) : légende des colonnes B P A T D au-dessus du tableau (sous le tableau, elle tombait dans le fondu)
            // passe 15 (jury 13, n° 1) : lignes Cyclone rognées et badge « ★ HDM » à moitié sous le pli : le cumul (déjà dans le titre
            // « n manches ») et la légende du badge (en infobulle du badge) quittent le haut du tableau, une ligne de légende reste
            L(t, T("u.ec.md.cols"), "tiny", "mute", "ec-md-cols").tooltip = T("u.md.cumul", ("n", manches.Count)) + " · " + T("u.md.hdm.legende");
            var en = El(t, "ligne", "md-sl", "md-se");
            var nn = L(en, T("u.md.joueur"), "tiny"); nn.style.flexGrow = 1;
            foreach (var k in new[] { "b", "p", "a", "t", "d" }) L(en, T("u.md.c." + k), "tiny", "md-num").tooltip = EnTete(k); // passe 7 : en-tête en toutes lettres en infobulle
            L(en, T("u.md.note"), "tiny", "md-num", "md-note"); // passe 14 (jury 12, n° 55) : un seul libellé « Note » sur les deux onglets (moyenne de la série, dite par la légende)
            for (int i = 0; i < 2; i++)
            {
                EquipeTitre(t, d, i);
                // cumul par joueur, dans l'ordre d'apparition (titulaires d'abord)
                var ordre = new List<string>(); var cumul = new Dictionary<string, (Joueur p, int g, int a, int s, int sh, int dm, double rt, int n, int mvp)>();
                foreach (var m in manches)
                {
                    var sd = m.G.S[i];
                    foreach (var x in sd.Pl.Concat(sd.Sortis))
                    {
                        if (x?.P == null) continue;
                        if (!cumul.TryGetValue(x.P.Id, out var c)) { ordre.Add(x.P.Id); c = (x.P, 0, 0, 0, 0, 0, 0, 0, 0); }
                        cumul[x.P.Id] = (c.p, c.g + x.St.G, c.a + x.St.As, c.s + x.St.Sv, c.sh + x.St.Sh, c.dm + x.St.Dm, c.rt + x.Rt, c.n + 1, c.mvp + (m.G.Mvp == x ? 1 : 0));
                    }
                }
                foreach (var id in ordre)
                {
                    var c = cumul[id];
                    var l = El(t, "ligne", "md-sl", "ds-pli");
                    // jury 3 : badges (HDM, MVP) sous le nom, dans sa colonne : le nom garde toute la largeur libre (plus de « Ke… »)
                    var n = El(l, "col", "md-sl-n"); n.style.flexGrow = 1; n.style.flexShrink = 1;
                    L(n, c.p.Nom, "petit", "gras", "md-sl-nom");
                    var bd = El(n, "ligne", "md-badges");
                    // passe 12 (jury 11, n° 52) : badges à 14 px réels (plus sous 12 px), avec leur icône
                    if (hdm != null && hdm.P.Id == id) L(bd, "★ " + T("u.md.hdm.court"), "tag", "md-mvp").tooltip = T("u.md.hdm.legende");
                    if (c.mvp > 0) L(bd, "★ " + T("u.md.mvpx", ("n", c.mvp)), "tag", "md-mvpx");
                    if (bd.childCount == 0) bd.style.display = DisplayStyle.None;
                    foreach (var v in new[] { c.g, c.a, c.s, c.sh, c.dm }) L(l, v.ToString(), "petit", "md-num");
                    double moy = c.rt / Math.Max(1, c.n);
                    var r = L(l, AnalyseVue.Dec(moy), "petit", "md-num", "md-note", "gras");
                    NoteMatch(r, moy);
                }
            }
        }

        /// <summary>
        /// Jury 5 (fin de manche) : les chiffres d'équipe en barres comparées qui partent du centre (Composants.BarreComparaison),
        /// sigle de chaque club à sa couleur au-dessus de sa colonne, valeur gagnante en gras ; plus de « 8–36 » en tuile.
        /// </summary>
        static VisualElement Comparer(VisualElement cote, SerieDirecte d, List<StatTele> stats, bool compact = false)
        {
            var bloc = El(cote, "col", "ec-cmp"); bloc.style.marginTop = 8;
            if (compact) bloc.AddToClassList("ec-cmp-compact");
            int ecu = compact ? 20 : 24;
            var h = El(bloc, "ligne", "ec-cmp-h");
            // passe 7 : écusson du club tel quel, sigle et barres à la couleur du camp
            var ea = new Ecusson(d.U.Col[0], d.U.Col.Length > 1 ? d.U.Col[1] : null, d.U.Short, ecu); ea.AddToClassList("ec-cmp-ecu"); h.Add(ea);
            var a = L(h, d.U.Short, "ec-cmp-sig"); a.style.color = EcC.BleuT;
            Sp(h);
            var b = L(h, d.O.Short, "ec-cmp-sig"); b.style.color = EcC.OrangeT;
            var eb = new Ecusson(d.O.Col[0], d.O.Col.Length > 1 ? d.O.Col[1] : null, d.O.Short, ecu); eb.AddToClassList("ec-cmp-ecu"); h.Add(eb);
            foreach (var s in stats)
            {
                if (s.Cle == "buts") continue; // le score est dans le titre
                if (compact && s.A == 0 && s.B == 0) continue; // passe 17 : « 0 – 0 » n'a rien à comparer
                string f(double v) => s.Pourcent ? v + " %" : v.ToString(System.Globalization.CultureInfo.InvariantCulture);
                EcC.Comparaison(bloc, T("u.tv.st." + s.Cle), s.A, s.B, f(s.A), f(s.B), s.Pourcent, s.Cle != "demos_subies"); // passe 10 : possession sur 0–100
            }
            return bloc;
        }

        /// <summary>Passe 8 : titre d'équipe du tableau des joueurs : écusson et filet du club, nom à la couleur du camp.</summary>
        static void EquipeTitre(VisualElement t, SerieDirecte d, int camp)
        {
            var r = El(t, "ligne", "ec-eq-titre"); r.style.marginTop = 8;
            EcC.Marque(r, camp == 0 ? d.U : d.O, camp, 18);
            L(r, (camp == 0 ? d.U.Name : d.O.Name).ToUpperInvariant(), "tiny", camp == 0 ? "md-cb" : "md-co").style.marginLeft = 8;
        }

        /// <summary>En-tête d'une colonne du tableau des joueurs en toutes lettres (B, P, A, T, D).</summary>
        static string EnTete(string k) => T("u.tv.c." + (k == "b" ? "g" : k == "p" ? "as" : k == "a" ? "sv" : k == "t" ? "sh" : "dm"));

        static void Stats(VisualElement c, Manche g, SerieDirecte d, bool compact = false)
        {
            var t = El(c, "col", "md-stats"); t.style.marginTop = compact ? 8 : 12;
            if (compact) t.AddToClassList("ec-md-compact");
            // passe 16 : légende des colonnes au-dessus du tableau (comme la vue Série), plus dans le fondu du bas
            // passe 18 (jury 17, n° 7) : panneau de fin de manche (compact) : la légende passe en infobulle de la ligne d'en-tête
            // (chaque lettre a aussi la sienne) : une ligne de plus au-dessus du pli
            if (!compact) L(t, T("u.ec.md.cols"), "tiny", "mute", "ec-md-cols");
            var en = El(t, "ligne", "md-sl", "md-se");
            if (compact) en.tooltip = T("u.ec.md.cols");
            var nn = L(en, T("u.md.joueur"), "tiny"); nn.style.flexGrow = 1;
            foreach (var k in new[] { "b", "p", "a", "t", "d" }) L(en, T("u.md.c." + k), "tiny", "md-num").tooltip = EnTete(k); // passe 7 : en-tête en toutes lettres en infobulle
            L(en, T("u.md.note"), "tiny", "md-num", "md-note");
            for (int i = 0; i < 2; i++)
            {
                var sd = g.S[i];
                EquipeTitre(t, d, i);
                foreach (var x in sd.Pl.Concat(sd.Sortis))
                {
                    var l = El(t, "ligne", "md-sl", "ds-pli");
                    var n = El(l, "col", "md-sl-n"); n.style.flexGrow = 1; n.style.flexShrink = 1;
                    L(n, x.P.Nom, "petit", "gras", "md-sl-nom");
                    var bd = El(n, "ligne", "md-badges");
                    if (x.Sortie != null) L(bd, T("u.md.sorti"), "tiny");
                    else if (x.Entree != null) L(bd, T("u.md.entre"), "tiny");
                    if (g.Mvp == x) L(bd, "★ MVP", "tag", "md-mvp");
                    if (bd.childCount == 0) bd.style.display = DisplayStyle.None;
                    foreach (var v in new[] { x.St.G, x.St.As, x.St.Sv, x.St.Sh, x.St.Dm }) L(l, v.ToString(), "petit", "md-num");
                    var r = L(l, AnalyseVue.Dec(x.Rt), "petit", "md-num", "md-note", "gras");
                    NoteMatch(r, x.Rt);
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
