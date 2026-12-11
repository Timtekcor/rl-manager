using System;
using System.Collections.Generic;
using System.Globalization;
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
    /// <summary>
    /// P16 · Diffusion de niveau pro (#422) : l'habillage TV posé sur la scène du match (MatchDirect ne fait que le brancher).
    /// - Entrée des équipes avant la première manche : en LAN la ville, la salle et le public (show lumière du Stade3D),
    ///   en ligne le studio Glint ; puis les cartons des joueurs de chaque équipe (visage, rôle, note) et le face-à-face. Sautable.
    /// - Duo de casters (commentateur d'action et analyste, DuoCasters du cœur) en bandeau sous-titré, avec leurs noms.
    /// - Ralenti de chaque but sous 3 angles (Lecture + Stade3D.Realisation) : angle à l'écran, volet au logo du jeu, sautable (A / Entrée).
    /// - Stats façon télé entre les manches, homme du match en fin de série ; écussons des équipes autour du score.
    /// Avec les animations réduites : pas de mouvement de caméra, volets en fondu, cartons sans cascade.
    /// </summary>
    public sealed class DiffusionTV
    {
        /* ---------- état gardé d'un écran du match à l'autre (l'écran se reconstruit à chaque changement de vue) ---------- */
        static SerieDirecte serie;
        static DuoCasters duo;
        static Manche mancheDuo;
        static SerieDirecte entreeSerie;
        static float entreeDebut = -1;
        static bool entreeFinie;
        /// <summary>Captures (Jeu.cs) : pas d'entrée des équipes sans -entree ; ralenti forcé (-ralenti) à partir de l'angle CaptureAngle.</summary>
        public static bool CaptureSansEntree, CaptureRalenti;
        public static int CaptureAngle;
        /// <summary>Pour l'autopilote : l'entrée des équipes est à l'écran ; angle du ralenti en cours (−1 sans ralenti).</summary>
        public static bool EntreeEnCours { get; private set; }
        public static int AngleRalenti { get; private set; } = -1;
        /// <summary>Plan de l'entrée à l'écran (0 lieu, 1 équipe bleue, 2 équipe orange, 3 face-à-face), −1 hors entrée : captures -plan n.</summary>
        public static int PlanEntree { get; private set; } = -1;

        /// <summary>Durée des plans de l'entrée : ville ou studio, équipe bleue, équipe orange, face-à-face.</summary>
        static readonly float[] PLANS = { 3.2f, 4.4f, 4.4f, 3.6f };

        readonly VisualElement scene;
        readonly Lecture lec;
        readonly SerieDirecte d;
        readonly Carriere C;
        VisualElement entree, entreeCorps, duoB, volet, ralB, angSegs, entreeProg;
        Label duoNom, duoRole, duoTxt, angleL;
        Button passerRal, passerE;
        int planVu = -1;
        float debutLive, duoFin, duoEfface;
        readonly Queue<(bool analyste, string txt)> file = new Queue<(bool, string)>();

        public DiffusionTV(VisualElement scene, Lecture lec, SerieDirecte d, string etape)
        {
            this.scene = scene; this.lec = lec; this.d = d; C = Jeu.I.C;
            Stade3D.AnimReduites = FondArene.Reduit;
            AngleRalenti = -1; EntreeEnCours = false; PlanEntree = -1; debutLive = -1;
            // captures (-ralenti -angle n) : le ralenti du but commence à l'angle demandé
            lec.PremierAngle = CaptureAngle;
            if (serie != d)
            {
                var S = C.S; serie = d; mancheDuo = null;
                duo = new DuoCasters(S.Seed ?? 11, S.Season, S.Week) { NomA = d.U.Short, NomB = d.O.Short, Bo = d.Bo, Lan = S.Event?.Lan == true, Rival = C.EstRival(d.O.Id) };
            }
            Habillage(etape);
            if (etape == "live" && d.G != null)
            {
                Direct();
                bool premiere = d.Games.Count == 0 && d.Feed.Count == 0;
                if (premiere && !CaptureSansEntree && (entreeSerie != d || !entreeFinie)) Entree();
                else Stade3D.I?.Entree(-1, false);
            }
            else
            {
                Stade3D.I?.Entree(-1, false);
                if (etape == "post" && d.Last != null) { if (d.Finie) CartonHomme(); else Stats(); }
            }
        }

        /// <summary>Nom du commentateur d'action ou de l'analyste à l'antenne (fil du direct).</summary>
        public static string Nom(bool analyste) => duo == null ? T(analyste ? "u.md.consultant" : "u.tv.commentaire") : analyste ? duo.Analyste : duo.Action;

        /* ---------- habillage : écussons autour du score, pastille « en direct » ---------- */
        void Habillage(string etape)
        {
            var bug = scene.Q(className: "md-bug");
            if (bug != null)
            {
                var ea = new Ecusson(d.U.Col[0], d.U.Col.Length > 1 ? d.U.Col[1] : null, d.U.Short, 36); ea.AddToClassList("tv-ecu");
                var eb = new Ecusson(d.O.Col[0], d.O.Col.Length > 1 ? d.O.Col[1] : null, d.O.Short, 36); eb.AddToClassList("tv-ecu");
                // écussons dans la rangée du score (la plaque .md-bug porte aussi la barre d'élan dessous)
                var rang = bug.Q(className: "md-bug-r") ?? bug;
                // jury 3 : chaque écusson garde ses couleurs de club, posé sur un cadre au liseré de la couleur du camp joué
                // (bleu, orange) : on voit d'un coup d'œil quel club joue quelle couleur sur le terrain
                // passe 8 : sous l'écusson, un filet de la couleur du CLUB (le cadre garde la couleur du camp) : lien club ↔ camp
                VisualElement Cadre(VisualElement e, string camp, Equipe t)
                {
                    var c = new VisualElement { pickingMode = PickingMode.Ignore }; c.AddToClassList("tv-ecu-c"); c.AddToClassList(camp); c.Add(e);
                    var f = new VisualElement { pickingMode = PickingMode.Ignore }; f.AddToClassList("ec-marque-f"); f.AddToClassList("ec-bug-f");
                    f.style.backgroundColor = Composants.CouleurClub(t.Id); c.Add(f);
                    return c;
                }
                rang.Insert(0, Cadre(ea, "b", d.U)); rang.Add(Cadre(eb, "o", d.O));
                // l'écran géant de l'arène ne doit jamais passer sous le score (Stade3D.MasquerEcrans) : zone du bandeau et de l'élan
                bug.RegisterCallback<GeometryChangedEvent>(_ => ZoneScore());
                scene.RegisterCallback<GeometryChangedEvent>(_ => ZoneScore());
                scene.Q(className: "dx-elan")?.RegisterCallback<GeometryChangedEvent>(_ => ZoneScore());
            }
            // habillage aux couleurs de l'arène du match (studio violet, plein air rose couchant, finale or), comme son écran géant
            scene.AddToClassList("tv-a-" + Arene());
            if (etape != "live") return;
            var live = El(scene, "ligne", "tv-live"); live.pickingMode = PickingMode.Ignore;
            El(live, "tv-live-p");
            L(live, T("u.tv.direct").ToUpperInvariant() + " · " + Lieu().ligne, "tv-live-t");
        }

        /// <summary>
        /// Donne au stade la zone de l'image couverte par le score TV (écussons, noms, score, horloge) et la barre d'élan, en fraction
        /// de la scène ; vide quand le bandeau est caché (entrée des équipes). Le conteneur .md-bug fait toute la largeur : on prend
        /// ses enfants.
        /// </summary>
        /// <summary>Recalcule la zone du score TV (le ralenti le masque, puis le rend).</summary>
        public void MajZoneScore() => ZoneScore();

        void ZoneScore()
        {
            var st = Stade3D.I; if (st == null || scene.panel == null) return;
            var s = scene.worldBound; if (s.width < 1 || s.height < 1) return;
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            void Ajouter(VisualElement e)
            {
                if (e == null || e.resolvedStyle.display == DisplayStyle.None) return;
                var r = e.worldBound; if (r.width < 1 || r.height < 1) return;
                x0 = Mathf.Min(x0, r.xMin); y0 = Mathf.Min(y0, r.yMin); x1 = Mathf.Max(x1, r.xMax); y1 = Mathf.Max(y1, r.yMax);
            }
            var bug = scene.Q(className: "md-bug");
            if (bug != null && bug.resolvedStyle.display != DisplayStyle.None) foreach (var c in bug.Children()) Ajouter(c);
            Ajouter(scene.Q(className: "dx-elan"));
            st.ZoneScore = x1 <= x0 ? Rect.zero : new Rect((x0 - s.xMin) / s.width, (y0 - s.yMin) / s.height, (x1 - x0) / s.width, (y1 - y0) / s.height);
        }

        /// <summary>Arène du match 3D : celle de l'épreuve, ou celle imposée par la ligne de commande (captures), comme Stade3D.</summary>
        string Arene() => Stade3D.AreneForcee ?? Arenes.EnCours(C);

        /// <summary>
        /// Ville et salle (LAN, lieu du Circuit P14) ou studio (en ligne) : (titre, sous-titre, ligne courte). Le nom suit l'arène
        /// montrée : arène en plein air et grand dôme de la finale ont leur nom, avec ou sans ville ; le studio Glint reste celui des Opens.
        /// </summary>
        (string titre, string sous, string ligne) Lieu()
        {
            var l = C.LieuEnCours();
            string a = Arene();
            if (l != null && l.Lan && l.Ville != null)
            {
                string v = Langue.Existe(l.VilleCle) ? T(l.VilleCle) : l.VilleNom ?? l.Ville;
                int h = 0; foreach (char ch in l.Ville) h += ch;
                string salle = a == Arenes.Studio ? T("u.tv.salle." + h % 4, ("v", v)) : T("u.tv.salle." + a, ("v", v));
                string pub = T("u.tv.public", ("n", l.Public.ToString("N0", CultureInfo.GetCultureInfo(Langue.Code == "fr" ? "fr-FR" : "en-US"))));
                return (v, salle + " · " + pub, salle);
            }
            string ep = Regie.Epreuve(C.S.Event?.Name ?? "");
            if (a != Arenes.Studio) return (T("u.tv.arene." + a), T("u.tv.arene.d", ("e", ep)), T("u.tv.arene." + a));
            return (T("u.tv.studio"), T("u.tv.studio.d", ("e", ep)), T("u.tv.studio"));
        }

        /* ---------- en direct : bandeau du duo, ralenti, volet ---------- */
        void Direct()
        {
            // passe AAA 3 : bandeau compact (nom et rôle à gauche, la réplique sur deux lignes au plus à droite), semi-transparent,
            // entrée glissée et en fondu (.on), effacé après ~4 s sans nouvelle réplique
            duoB = El(scene, "ligne", "tv-duo"); duoB.pickingMode = PickingMode.Ignore;
            var tete = El(duoB, "col", "tv-duo-h"); tete.pickingMode = PickingMode.Ignore;
            duoNom = L(tete, "", "tv-duo-n"); duoRole = L(tete, "", "tv-duo-r");
            duoTxt = L(duoB, "", "tv-duo-t");
            foreach (var x in duoB.Query<VisualElement>().ToList()) x.pickingMode = PickingMode.Ignore;

            // ralenti : l'angle rejoint le bandeau RALENTI (un seul bandeau, dans la bande noire du bas) ; « Passer » en bas à droite
            var bandeBas = scene.Q(className: "md-lb-bas");
            var ralT = scene.Q(className: "md-ral");
            ralB = El(bandeBas ?? scene, "ligne", "tv-ral"); ralB.style.display = DisplayStyle.None;
            angleL = ralT != null ? L(ralT, "", "tv-ral-a", "dans") : L(ralB, "", "tv-ral-a");
            // passe 21 (pour 10 : diffusion AAA) : trois crans d'angle à côté de « Angle 1/3 » (celui à l'antenne allumé, les vus
            // pleins) : la progression du ralenti se lit d'un coup d'œil, même sur une image fixe
            angSegs = El(angleL.parent, "ligne", "ec-ral-angles"); angSegs.pickingMode = PickingMode.Ignore;
            for (int i = 0; i < 3; i++) El(angSegs, "ec-ral-ang").pickingMode = PickingMode.Ignore;
            // fond opaque (bouton plein, pas « g ») : le texte blanc restait illisible sur l'image claire de la caméra du but (5e vérification)
            passerRal = B(ralB, "", () => lec.SauterRalenti(Lecture.Maintenant), "btn", "s", "tv-passer");
            L(passerRal, T("u.tv.passer"), "tv-passer-t"); passerRal.Add(new GlypheA());

            volet = El(scene, "ligne", "tv-volet"); volet.pickingMode = PickingMode.Ignore;
            if (FondArene.Reduit) volet.AddToClassList("r");
            volet.Add(new LogoJeu(64));

            lec.Volet += Voler;
            lec.AngleChange += a =>
            {
                AngleRalenti = a;
                if (a < 0) { ralB.style.display = DisplayStyle.None; passerRal.Blur(); return; }
                angleL.text = T("u.tv.angle", ("n", a + 1), ("t", 3)).ToUpperInvariant() + " · " + T("u.tv.angle." + a);
                for (int i = 0; i < angSegs.childCount; i++) { angSegs[i].EnableInClassList("vu", i < a); angSegs[i].EnableInClassList("on", i == a); }
                if (ralB.style.display != DisplayStyle.Flex) { ralB.style.display = DisplayStyle.Flex; passerRal.schedule.Execute(() => passerRal.Focus()).StartingIn(30); }
            };
        }

        /// <summary>Volet au logo : il couvre l'image pendant la coupe (fondu avec les animations réduites).</summary>
        void Voler()
        {
            if (volet == null) return;
            volet.RemoveFromClassList("on"); volet.RemoveFromClassList("out");
            volet.schedule.Execute(() => volet.AddToClassList("on")).StartingIn(16);
            volet.schedule.Execute(() => volet.AddToClassList("out")).StartingIn(16 + (long)(Lecture.VOLET * 1000) + 40);
            volet.schedule.Execute(() => { volet.RemoveFromClassList("on"); volet.RemoveFromClassList("out"); }).StartingIn(16 + (long)(Lecture.VOLET * 2000) + 120);
            Sons.I?.Vent();
        }

        /// <summary>Les répliques du duo pour un événement, ajoutées à celles du commentaire (fil du direct), et le bandeau sous-titré.</summary>
        public void SurEvenement(Evenement e, List<Commentaire.Replique> rp)
        {
            if (duo == null || d.G == null || e == null) return;
            if (mancheDuo != d.G) { mancheDuo = d.G; duo.NouvelleManche(d.Games.Count + 1, d.Wa, d.Wb); }
            var add = duo.Reagir(d.G, e, d.Feed, d.Manches);
            bool fort = e.Kind == "goal" || e.Kind == "save" || e.Kind == "demo" || e.Ot;
            if (fort && rp.Count > 0) Dire(rp[0].Consultant, rp[0].Txt);
            foreach (var r in add) { rp.Add(new Commentaire.Replique { Consultant = r.Analyste, Txt = r.Txt }); Dire(r.Analyste, r.Txt); }
        }

        void Dire(bool analyste, string txt)
        {
            if (string.IsNullOrEmpty(txt)) return;
            file.Enqueue((analyste, txt));
            while (file.Count > 4) file.Dequeue();
        }

        void Bandeau(float now)
        {
            if (duoB == null) return;
            if (now < duoFin) return;
            if (file.Count == 0) { if (now > duoEfface && duoB.ClassListContains("on")) duoB.RemoveFromClassList("on"); return; }
            var (an, txt) = file.Dequeue();
            duoNom.text = Nom(an).ToUpperInvariant();
            duoRole.text = T(an ? "u.tv.analyse" : "u.tv.commentaire");
            duoTxt.text = Typo(txt);
            duoB.EnableInClassList("an", an);
            // déjà à l'antenne : seule la réplique change (léger fondu du texte) ; sinon le bandeau entre en glissant
            if (duoB.ClassListContains("on")) { duoTxt.RemoveFromClassList("vu"); duoTxt.schedule.Execute(() => duoTxt.AddToClassList("vu")).StartingIn(16); }
            else { duoTxt.AddToClassList("vu"); duoB.schedule.Execute(() => duoB.AddToClassList("on")).StartingIn(16); }
            float lu = Mathf.Max(2.2f, txt.Length * .05f) / Mathf.Max(1, lec.Vitesse * .8f);
            duoFin = now + lu;
            duoEfface = now + Mathf.Max(4f, lu);
        }

        /// <summary>
        /// À chaque image du match (Boucle de MatchDirect) : entrée, bandeau, ralenti des captures. Vrai tant que l'entrée
        /// des équipes est à l'écran : le match attend avant le premier engagement.
        /// </summary>
        public bool Bloque(float now)
        {
            Bandeau(now);
            // horloges prises à la première image : la construction de l'écran peut suivre une longue préparation (captures, chargement)
            if (debutLive < 0) debutLive = now;
            if (entree != null && entreeDebut < 0) entreeDebut = now;
            if (CaptureRalenti && lec.PeutRalentir && now - debutLive > 3.5f)
            {
                CaptureRalenti = false;
                int k = -1; float best = 9;
                for (int i = 0; i < 6; i++) { var c = lec.V[i]; if (!c.vis || c.absent) continue; float dd = (c.x - lec.Balle.x) * (c.x - lec.Balle.x) + (c.y - lec.Balle.y) * (c.y - lec.Balle.y); if (dd < best) { best = dd; k = i; } }
                lec.Buteur = k; lec.ButCote = k >= 3 ? 1 : 0;
                lec.LancerRalenti(now, .3f, 3 - CaptureAngle, CaptureAngle);
            }
            if (entree == null) return false;
            float e = now - entreeDebut; int plan = 0;
            while (plan < PLANS.Length && e >= PLANS[plan]) { e -= PLANS[plan]; plan++; }
            if (plan >= PLANS.Length) { FinEntree(); return false; }
            if (plan != planVu) Plan(plan);
            // A / Entrée passent l'entrée : le focus y revient s'il s'est perdu (clic sur le stade, écran reconstruit)
            if (passerE != null && passerE.panel != null && passerE.focusController?.focusedElement == null) passerE.Focus();
            Stade3D.I?.Entree(plan, duo.Lan);   // le stade peut n'être prêt qu'après la première image
            return true;
        }

        /* ---------- entrée des équipes ---------- */
        void Entree()
        {
            if (entreeSerie != d) { entreeSerie = d; entreeDebut = -1; entreeFinie = false; }
            EntreeEnCours = true;
            // pendant l'entrée, l'habillage du match (score, élan, boost, pastille « en direct ») laisse la place aux cartons
            scene.AddToClassList("tv-entree-on");
            entree = El(scene, "col", "tv-entree");
            if (!duo.Lan) entree.AddToClassList("studio");
            // passe 9 (jury 8, n° 77) : sol sombre en dégradé sous les cartons (plus de bande noire nette sous le face-à-face)
            entree.Add(new DegradeBas(new Color32(0x05, 0x07, 0x0c, 0xff)));
            var haut = El(entree, "ligne", "tv-e-haut");
            // jury 5 : même plaque que « EN DIRECT » (pastille, fond opaque) au lieu d'un texte orange de 11 px
            var pl = El(haut, "ligne", "tv-live", "ec-e-plaque"); El(pl, "tv-live-p"); L(pl, T("u.tv.entree").ToUpperInvariant(), "tv-live-t");
            // passe 21 : quatre crans du programme de l'entrée (lieu, équipe bleue, équipe orange, face-à-face) près de la plaque
            entreeProg = El(haut, "ligne", "ec-e-prog"); entreeProg.pickingMode = PickingMode.Ignore;
            for (int i = 0; i < PLANS.Length; i++) El(entreeProg, "ec-e-prog-s").pickingMode = PickingMode.Ignore;
            Sp(haut);
            // classe à part : le « Passer » du ralenti (caché, mais présent) porte aussi tv-passer
            var passer = passerE = B(haut, "", FinEntree, "btn", "s", "tv-passer", "tv-passer-e");   // fond opaque : lisible sur les bandes rayées de la finale
            L(passer, T("u.tv.passer"), "tv-passer-t"); passer.Add(new GlypheA());
            passer.schedule.Execute(() => passer.Focus()).StartingIn(60);
            entreeCorps = El(entree, "col", "tv-e-corps");
        }

        void Plan(int plan)
        {
            using var _m = Mesure.Section("entree.carton" + plan);
            Mesure.Phase = "entrée plan " + plan;
            planVu = plan; PlanEntree = plan;
            Stade3D.I?.Entree(plan, duo.Lan);
            entreeCorps.Clear();
            if (entreeProg != null) for (int i = 0; i < entreeProg.childCount; i++) { entreeProg[i].EnableInClassList("vu", i < plan); entreeProg[i].EnableInClassList("on", i == plan); }
            var c = El(entreeCorps, "col", "tv-carte");
            // passe 10 (jury 9, n° 67) : bande noire de 150 px sous le face-à-face (le mur proche du stade, sans lumière) : le
            // panneau du face-à-face est ancré en bas de l'image, sur un sol en dégradé plus haut (EcransC.uss, .ec-faa-on)
            entree.EnableInClassList("ec-faa-on", plan >= 3);
            if (plan == 0)
            {
                var (titre, sous, _) = Lieu();
                c.AddToClassList("lieu");
                L(c, titre.ToUpperInvariant(), "tv-e-titre");
                L(c, sous, "tv-e-sous");
                L(c, Regie.Epreuve(C.S.Event?.Name ?? "") + " · " + T("u.tv.bo", ("n", d.Bo)), "tv-e-ep");
                Sons.I?.Clameur(duo.Lan ? .35f : .12f, 3);
            }
            else if (plan == 1 || plan == 2) { CartonEquipe(c, plan == 1 ? d.U : d.O, plan == 1 ? 0 : 1); if (duo.Lan) { Sons.I?.Boum(.6f); Sons.I?.Clameur(.4f, 3); } }
            else FaceAFace(c);
            Reveler(c);
        }

        void CartonEquipe(VisualElement c, Equipe t, int cote)
        {
            c.AddToClassList(cote == 0 ? "b" : "o");
            var tete = El(c, "ligne", "tv-e-eq");
            EcC.Marque(tete, t, cote, 56); // passe 8 : écusson + filet du club, et la couleur de camp écrite sous le nom
            var n = El(tete, "col"); n.style.marginLeft = 14;
            L(n, t.Name.ToUpperInvariant(), "tv-e-titre", "eq");
            EcC.PuceCamp(n, cote).style.alignSelf = Align.FlexStart;
            // passe 21 (pour 10) : le niveau public de l'équipe à droite du nom (même chiffre qu'au face-à-face et au Bureau),
            // et une lumière de la couleur du camp derrière le carton (classe ec-e-camp, EcransC.uss)
            var nv = El(tete, "col", "ec-e-niv");
            L(nv, T("u.tv.niveau").ToUpperInvariant(), "tv-e-sur", "ec-e-niv-l");
            Composants.PastilleNote(nv, Niveau(C, t), true);
            var cartes = El(c, "ligne", "tv-e-joueurs");
            foreach (var id in t.Starters)
            {
                var p = C.Pl(id); if (p == null) continue;
                var k = El(cartes, "col", "tv-joueur");
                k.Add(new Portrait(p.Nom, EcC.CampHex(cote), t.Col.Length > 1 ? t.Col[1] : null, 84, p.Id)); // passe 7 : anneau du camp
                L(k, p.Nom, "tv-j-nom");
                L(k, Regie.Role(t.RoleDe(p.Id) ?? p.Role), "tiny");
                Note(k, MoteurMatch.Ovr(p)).AddToClassList("tv-j-note");
            }
        }

        /// <summary>Niveau d'équipe, même définition qu'au bilan de la série et au Bureau : le vrai pour votre équipe (rôles compris),
        /// l'estimation de vos recruteurs pour l'adversaire (null s'il est trop mal connu : « ? »).</summary>
        static int Niveau(Carriere C, Equipe t) => EcC.Niveau(C, t); // passe 10 : niveau public, un seul chiffre pour la série (EcC.Niveau)

        void FaceAFace(VisualElement c)
        {
            c.AddToClassList("faa");
            L(c, T("u.tv.faceaface").ToUpperInvariant(), "tv-e-sur");
            var l = El(c, "ligne", "tv-faa");
            void Cote(Equipe t, int cote)
            {
                var k = El(l, "col", "tv-faa-c", cote == 0 ? "b" : "o");
                // passe 7 : écusson dans une case de hauteur fixe : les deux noms sont sur la même ligne quelle que soit la forme du blason
                // passe 8 (jury 7, défaut 2) : écusson + filet de la couleur du club, puis « EN BLEU / EN ORANGE » sous le nom :
                // le joueur lit d'un coup que son club (bronze, vert…) joue en bleu ou en orange, comme les anneaux des portraits
                var ke = El(k, "ec-faa-ecu"); EcC.Marque(ke, t, cote, 72);
                L(k, t.Name, "tv-j-nom", "tv-faa-n");
                EcC.PuceCamp(k, cote).AddToClassList("ec-faa-camp");
                var nv = El(k, "ligne", "tv-faa-nv");
                L(nv, T("u.tv.niveau").ToUpperInvariant(), "tiny").style.marginRight = 8;
                // passe 10 (jury 9, n° 2) : le niveau public (EcC.Niveau), le même chiffre qu'au Bureau, à la Compétition et au bilan ;
                // pour l'adversaire, l'estimation de vos recruteurs en légende à côté (« non observé » s'ils le connaissent mal)
                Composants.PastilleNote(nv, Niveau(C, t), true);
                var le = EcC.LigneEstimation(k, C, t); le.AddToClassList("ec-faa-est"); if (t.Id == C.S.User) le.style.visibility = Visibility.Hidden; // même hauteur des deux côtés
                // les deux trios côte à côte : visage et pseudo de chaque titulaire
                var trio = El(k, "ligne", "tv-faa-trio");
                foreach (var id in t.Starters)
                {
                    var p = C.Pl(id); if (p == null) continue;
                    var j = El(trio, "col", "tv-faa-j");
                    j.Add(new Portrait(p.Nom, EcC.CampHex(cote), t.Col.Length > 1 ? t.Col[1] : null, 64, p.Id));
                    L(j, p.Nom, "tiny", "tv-faa-jn");
                }
            }
            Cote(d.U, 0);
            var m = El(l, "col", "tv-faa-m");
            L(m, "VS", "tv-vs");
            L(m, T("u.tv.bo", ("n", d.Bo)), "tiny");
            if (duo.Rival) L(m, T("u.tv.rival").ToUpperInvariant(), "tag", "tv-rival");
            Cote(d.O, 1);
        }

        /// <summary>Cascade d'apparition des éléments d'un carton (rien avec les animations réduites).</summary>
        static void Reveler(VisualElement c)
        {
            int n = 0;
            foreach (var e in c.Query<VisualElement>().Where(x => x.ClassListContains("tv-joueur") || x.ClassListContains("tv-faa-j")).ToList().Prepend(c))
            {
                e.AddToClassList("tv-rev");
                if (FondArene.Reduit) { e.AddToClassList("vu"); continue; }
                long t = 40 + 50 * n++;
                e.schedule.Execute(() => e.AddToClassList("vu")).StartingIn(t);
            }
        }

        void FinEntree()
        {
            entreeFinie = true; EntreeEnCours = false; PlanEntree = -1;
            scene.RemoveFromClassList("tv-entree-on");
            Stade3D.I?.Entree(-1, false);
            if (entree != null) { passerE?.Blur(); entree.RemoveFromHierarchy(); entree = null; passerE = null; }
        }

        /* ---------- entre les manches et en fin de série ---------- */
        /// <summary>Barres face à face d'une liste de stats télé.</summary>
        static void Barres(VisualElement p, List<StatTele> stats)
        {
            foreach (var s in stats)
            {
                var r = El(p, "col", "tv-st");
                var l = El(r, "ligne", "tv-st-l");
                string f(double v) => s.Pourcent ? v + " %" : v.ToString(CultureInfo.InvariantCulture);
                L(l, f(s.A), "tv-st-v", "b"); Sp(l); L(l, T("u.tv.st." + s.Cle).ToUpperInvariant(), "tiny"); Sp(l); L(l, f(s.B), "tv-st-v", "o");
                var barre = El(r, "ligne", "tv-st-b");
                double tot = s.A + s.B;
                var a = El(barre, "tv-st-ba"); var b = El(barre, "tv-st-bb");
                a.style.flexGrow = (float)(tot > 0 ? s.A / tot : .5); b.style.flexGrow = (float)(tot > 0 ? s.B / tot : .5);
            }
        }

        /// <summary>Les 3 stats clés d'une plaque télé (tirs, arrêts, possession).</summary>
        static List<StatTele> Cles(List<StatTele> l) => l.Where(s => s.Cle == "tirs" || s.Cle == "arrets" || s.Cle == "possession").ToList();

        /// <summary>
        /// Passe 8 (jury 7, n° 69) : fin de manche. Les chiffres d'équipe (tirs, arrêts, possession) sont dans la colonne de droite ;
        /// la plaque du centre montre désormais les temps forts de la manche : ses buts (minute, club avec écusson et filet, buteur,
        /// passeur), les trois derniers au plus, à la couleur du camp. Aucune statistique en double.
        /// </summary>
        void Stats()
        {
            var x0 = d.Manches.Count > 0 ? d.Manches.Last() : null;
            var p = El(scene, "col", "tv-stats", "ec-forts");
            var h = El(p, "ligne", "tv-stats-h");
            EcC.Marque(h, d.U, 0, 28);
            Sp(h); L(h, T("u.ec.forts", ("n", d.Games.Count)).ToUpperInvariant(), "tv-e-sur"); Sp(h);
            EcC.Marque(h, d.O, 1, 28);
            var buts = x0?.Evs == null ? new List<Evenement>() : x0.Evs.Where(e => e != null && e.Kind == "goal" && e.Goal >= 0 && e.Goal < 2).ToList();
            if (buts.Count == 0) { L(p, T("u.ec.forts.zero"), "t-corps", "ec-forts-vide"); Reveler(p); return; }
            foreach (var e in buts.Skip(Math.Max(0, buts.Count - 3)))
            {
                int camp = e.Goal == 0 ? 0 : 1; var t = camp == 0 ? d.U : d.O;
                var l = El(p, "ligne", "ec-fort", camp == 0 ? "b" : "o");
                double tj = e.T; int sec = (int)Math.Max(0, Math.Round(tj > 300 ? tj - 300 : 300 - tj));
                L(l, (tj > 300 ? "+" : "") + $"{sec / 60}:{sec % 60:00}", "t-num", "ec-fort-t");
                var mk = El(l, "ec-fort-mk"); mk.style.backgroundColor = EcC.Camp(camp);
                EcC.Marque(l, t, camp, 22);
                var tx = El(l, "col", "ec-fort-tx");
                var nm = L(tx, e.Act?.P?.Nom ?? t.Short, "t-corps", "t-fort", "ec-fort-n"); nm.style.color = EcC.CampTexte(camp);
                L(tx, e.Assist?.P != null && e.Assist != e.Act ? T("u.md.but.passe", ("j", e.Assist.P.Nom)) : T("u.ec.but.solo"), "t-legende", "ec-fort-d");
                if (e.Sc != null && e.Sc.Length >= 2) L(l, $"{e.Sc[0]} – {e.Sc[1]}", "t-num", "ec-fort-sc");
            }
            if (buts.Count > 3) L(p, T("u.ec.forts.plus", ("n", buts.Count - 3)), "t-legende", "ec-forts-plus");
            Reveler(p);
        }

        void CartonHomme()
        {
            int gagnant = d.Wa > d.Wb ? 0 : 1;
            var h = Diffusion.Elire(d.Manches.Select(m => m.G).ToList(), gagnant);
            if (h == null) { Stats(); return; }
            var t = h.Cote == 0 ? d.U : d.O;
            var c = El(scene, "ligne", "tv-hdm", h.Cote == 0 ? "b" : "o");
            // jury 5 : portrait de 168 px (attendu 160–200), nom en afficheur, note dans un cartouche or ; entrée scale .9→1 (EcransC.uss)
            var pf = El(c, "ec-hdm-pf"); pf.Add(new Portrait(h.P.Nom, EcC.CampHex(h.Cote), t.Col.Length > 1 ? t.Col[1] : null, 168, h.P.Id)); // anneau : couleur du camp
            var col = El(c, "col", "tv-hdm-c");
            L(col, (T("u.tv.hdm") + " · " + T("u.md.serie")).ToUpperInvariant(), "tv-e-sur"); // cumuls de la série, comme le panneau « Série »
            L(col, h.P.Nom, "tv-hdm-n");
            var eq = El(col, "ligne", "tv-hdm-eq");
            eq.Add(new Ecusson(t.Col[0], t.Col.Length > 1 ? t.Col[1] : null, t.Short, 22));
            L(eq, t.Name + " · " + T("u.tv.hdm.manches", ("n", h.Manches)), "petit").style.marginLeft = 8;
            // passe 9 (jury 8, n° 8) : plus de buts, passes, arrêts, tirs, démos ici (ils sont dans le tableau de droite) : la note
            // de chaque manche (ce que le tableau ne montre pas, il n'a que la moyenne), le MVP de manche marqué d'une étoile
            var ch = El(col, "ligne", "tv-hdm-ch", "ec-hdm-manches");
            int k = 0;
            foreach (var m in d.Manches)
            {
                k++;
                var g = m?.G; if (g == null) continue;
                var x = g.S[h.Cote].Pl.Concat(g.S[h.Cote].Sortis).FirstOrDefault(z => z?.P != null && z.P.Id == h.P.Id);
                var tu = El(ch, "col", "tv-hdm-x", "ec-hdm-m");
                L(tu, T("u.ec.hdm.m", ("n", k)).ToUpperInvariant() + (g.Mvp != null && x != null && g.Mvp == x ? "  ★" : ""), "ec-hdm-m-l");
                var v = L(tu, x == null ? "—" : Composants.Tab(AnalyseVue.Dec(x.Rt)), "ec-hdm-m-v");
                if (x != null) NoteMatch(v, x.Rt);
                tu.tooltip = x == null ? T("u.ec.hdm.m.abs") : T("u.ec.hdm.m.tip", ("n", k), ("a", g.Sc[0]), ("b", g.Sc[1]));
            }
            var nt = El(col, "ligne", "tv-hdm-nt");
            var cart = El(nt, "ligne", "ec-hdm-cart");
            L(cart, T("u.tv.hdm.note").ToUpperInvariant(), "ec-hdm-cart-l"); L(cart, Composants.Tab(AnalyseVue.Dec(h.Note)), "ec-hdm-cart-v");
            if (h.Mvp > 0) L(nt, T("u.ec.hdm.mvp", ("n", h.Mvp)), "t-legende", "ec-hdm-mvp").style.marginLeft = 12;
            // passe 10 (jury 9, n° 22) : 380 px vides à droite des notes : ses actions décisives de la série (buts et passes
            // décisives, manche et minute, score d'après), les trois dernières au plus ; rien qui répète le tableau de droite
            var actions = new List<(int m, Evenement e, bool but)>();
            for (int mi = 0; mi < d.Manches.Count; mi++)
                foreach (var e in d.Manches[mi]?.Evs ?? new List<Evenement>())
                {
                    if (e == null || e.Kind != "goal" || e.Goal != h.Cote) continue;
                    if (e.Act?.P != null && e.Act.P.Id == h.P.Id) actions.Add((mi + 1, e, true));
                    else if (e.Assist?.P != null && e.Assist.P.Id == h.P.Id) actions.Add((mi + 1, e, false));
                }
            var ac = El(c, "col", "ec-hdm-act");
            L(ac, T("u.ec.hdm.act").ToUpperInvariant(), "tv-e-sur", "ec-hdm-act-t");
            if (actions.Count == 0) L(ac, T("u.ec.hdm.act.zero"), "t-legende", "ec-hdm-act-v");
            foreach (var (m, e, but) in actions.Skip(Math.Max(0, actions.Count - 3)))
            {
                var l = El(ac, "ligne", "ec-hdm-act-l");
                double tj = e.T; int sec = (int)Math.Max(0, Math.Round(tj > 300 ? tj - 300 : 300 - tj));
                // passe 11 (jury 10, n° 35) : colonne heure de largeur fixe en chasse fixe, puis 12 px avant l'action (« 3:30Passe » collé)
                L(l, T("u.ec.hdm.act.m", ("n", m)) + " · " + Composants.Tab((tj > 300 ? "+" : "") + $"{sec / 60}:{sec % 60:00}"), "t-legende", "t-num", "ec-hdm-act-q");
                L(l, T(but ? "u.ec.hdm.act.but" : "u.ec.hdm.act.passe"), "t-corps", "t-fort", "ec-hdm-act-k");
                if (e.Sc != null && e.Sc.Length >= 2) L(l, $"{e.Sc[0]} – {e.Sc[1]}", "t-num", "ec-hdm-act-sc");
            }
            if (actions.Count > 3) L(ac, T("u.ec.hdm.act.plus", ("n", actions.Count - 3)), "t-legende", "ec-hdm-act-v");
            // passe 8 (jury 7, n° 69) : plus de plaque « Statistiques de la série » ici : les mêmes chiffres sont dans la colonne de
            // droite (vue Série). Le carton de l'homme du match est seul sur l'image.
            c.AddToClassList("ec-hdm");
            if (FondArene.Reduit) c.AddToClassList("vu"); else c.schedule.Execute(() => c.AddToClassList("vu")).StartingIn(30);
        }
    }

    /// <summary>
    /// Glyphe du bouton A de la manette, dessiné (cercle plein et lettre en traits) : il ne dépend d'aucune police, la case restait
    /// vide quand la lettre manquait (plein air, 4e vérification). Couleurs du thème, sans logo ni couleur d'un fabricant.
    /// </summary>
    public sealed class GlypheA : VisualElement
    {
        public GlypheA()
        {
            AddToClassList("glyphe-a"); pickingMode = PickingMode.Ignore;
            style.width = 20; style.height = 20; style.flexShrink = 0; style.marginLeft = 10;
            generateVisualContent += Dessiner;
        }

        static void Dessiner(MeshGenerationContext mgc)
        {
            var r = mgc.visualElement.contentRect; float d = Mathf.Min(r.width, r.height); if (d <= 0) return;
            var c = new Vector2(r.width / 2, r.height / 2); var p = mgc.painter2D;
            p.fillColor = new Color(.86f, .89f, .95f); p.BeginPath(); p.Arc(c, d / 2, 0, 360); p.Fill();
            p.strokeColor = new Color32(0x10, 0x13, 0x1a, 0xff); p.lineWidth = Mathf.Max(1.6f, d * .11f); p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round;
            float h = d * .27f, w = d * .2f;
            p.BeginPath(); p.MoveTo(c + new Vector2(-w, h)); p.LineTo(c + new Vector2(0, -h)); p.LineTo(c + new Vector2(w, h)); p.Stroke();
            p.BeginPath(); p.MoveTo(c + new Vector2(-w * .55f, h * .3f)); p.LineTo(c + new Vector2(w * .55f, h * .3f)); p.Stroke();
        }
    }
}
