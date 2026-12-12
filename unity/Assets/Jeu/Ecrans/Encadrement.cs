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
        /// Pour un recruteur (jury 7 : plus de tiret) : son jugement par rapport à votre meilleur recruteur (4 si vous n'en avez pas).
        static int Gain(Carriere C, Staff s)
        {
            if (s.Role != "scout") return s.Skill - (C.StaffOf(s.Role)?.Skill ?? 4);
            var u = C.U(); int best = 4;
            foreach (var id in u.Staff.Scouts) { var x = C.S.Staff.Ou(id); if (x != null && x.Judge > best) best = x.Judge; }
            return s.Judge - best;
        }
        /// <summary>
        /// Jury 8 : UNE seule note par membre du staff, celle qui compte à son poste : la compétence, ou le jugement pour un recruteur.
        /// C'est elle que montrent la carte d'un poste vacant (« meilleur libre »), la colonne Note du marché, son tri et l'écart.
        /// </summary>
        /// <summary>
        /// Jury 9 : l'écart d'un candidat à un poste vacant se calculait contre un 4/20 invisible : un poste vacant (ou un recruteur
        /// quand vous n'en avez aucun) affiche « Nouveau poste » à la place d'un écart.
        /// </summary>
        static bool PosteVacant(Carriere C, Staff s)
        {
            var u = C.U();
            if (s.Role != "scout") return C.StaffOf(s.Role) == null;
            return !u.Staff.Scouts.Any(id => C.S.Staff.Ou(id) != null);
        }

        static int NotePoste(Staff s) => s == null ? 0 : s.Role == "scout" ? s.Judge : s.Skill;

        static readonly string[] POSTES = { "coach", "assistant", "analyst", "psy" };
        static readonly string[] ROLES = { "coach", "assistant", "analyst", "psy", "scout" };
        static string RoleNom(string r) => T("u.stf.r." + r);
        static readonly Color Gris = new Color32(0x3b, 0x46, 0x59, 0xff);

        /// <summary>Vue de l'écran (jury 7) : « equipe » (vos postes) ou « marche » (marché du staff avec le panneau de détail entier).</summary>
        public static string Vue = "equipe";

        public override VisualElement Construire()
        {
            var j = Jeu.I; var C = j.C; var S = C.S; var u = C.U();
            var racine = El("col", "bureau", "eb-sx");
            Regie.Entete(racine, C, u, "staff");
            Eb.AccorderVisages(C); // jury 11 : portrait accordé au prénom (« Léo Jansen » avait un visage de femme)
            Eb.Compact(racine); // passe 11 : à 1280×720, la colonne Apport s'efface (le nom garde sa place)
            // jury 7 : plus jamais de barre de défilement horizontale native (elle s'affichait sous le marché)
            var ec = new ScrollView(ScrollViewMode.Vertical) { verticalScrollerVisibility = ScrollerVisibility.Hidden, horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            ec.AddToClassList("ecran"); ec.AddToClassList("eb-defile"); ec.AddToClassList("eb-sx-ecran"); racine.Add(ec);
            var libres = S.Staff.Valeurs().Where(s => s.Team == null).ToList();

            // en-tête : titre et bascule Votre staff / Marché (même patron que Cartes / Liste du Garage)
            // passe 21 (jury 20) : héros en tête : note moyenne des quatre postes pourvus, les postes vacants nommés, la
            // progression « 3/4 postes » et la bascule Votre staff / Marché
            var pourvus = POSTES.Select(C.StaffOf).Where(x => x != null).ToList();
            var vacants = POSTES.Where(r => C.StaffOf(r) == null).ToList();
            // passe 30 (jury 29 : « Note moyenne du staff 9/20 » calculée sur les quatre postes seuls, le recruteur à 6/20 exclu sans le
            // dire) : la moyenne porte sur TOUS les membres affichés (postes pourvus et recruteurs), chacun avec la note de sa carte
            // (compétence, jugement pour un recruteur : NotePoste) ; affichage seulement
            var membres = pourvus.Concat(u.Staff.Scouts.Select(id => S.Staff.Ou(id)).Where(x => x != null)).ToList();
            double moy = membres.Count > 0 ? membres.Average(x => (double)NotePoste(x)) : 0;
            var hr = Eb.Heros(ec, u, T("onglet.staff"), Vue == "marche" ? T("u.eb.stf.marche.d", ("n", libres.Count)) : T("stf.d") + ".",
                "stf-moy", moy, x => Kickdrive.Coeur.Commun.Langue.Nombre(x, 1), "/20", T("u.eb.h.stf"));
            // passe 31 (jury 30 : « Staff 7,5 /20 » sans libellé à 1280×720, le libellé du héros y est masqué) : forme courte
            // « de moyenne » collée à l'unité, visible seulement en compact (USS .eb-sx .eb-sx-moy-c)
            var rv = hr.Bloc.Q(className: "eb-heros-v");
            if (rv != null) L(rv, T("u.eb.h.stf.c"), "eb-heros-u", "eb-sx-moy-c");
            // passe 23 (jury 22, n° 8) : à 1280×720 plusieurs postes vacants se disent en forme courte (« 2 postes vacants »), noms en infobulle
            // passe 29 (jury 28 : « 3 postes vacants » sous quatre cartes « Poste vacant ») : sans aucun recruteur, sa carte vide est un
            // poste vacant elle aussi ; le contexte le compte à part, avec le même mot : « 3 postes vacants + 1 recruteur »
            bool recVac = u.Staff.Scouts.Count == 0;
            if (vacants.Count > 0)
            {
                string noms = string.Join(", ", vacants.Select(RoleNom));
                if (recVac) Eb.Contexte(hr, T("u.eb.h.stf.vac.rec", ("r", noms)), T("u.eb.h.stf.vac.c.rec", ("n", vacants.Count)), "bad");
                else Eb.Contexte(hr, T("u.eb.h.stf.vac", ("r", noms)), vacants.Count > 1 ? T("u.eb.h.stf.vac.c", ("n", vacants.Count)) : null, "bad");
            }
            else if (recVac) Eb.Contexte(hr, T("u.eb.h.stf.complet.rec"), "bad");
            else Eb.Contexte(hr, T("u.eb.h.stf.complet"), "good");
            L(hr.Visuel, T("u.eb.h.stf.postes").ToUpperInvariant(), "t-surtitre", "eb-heros-l");
            Eb.Progression(hr.Visuel, pourvus.Count, POSTES.Length).AddToClassList("eb-heros-jauge");
            var ph = hr.Actions;
            var sw = El(ph, "seg", "eb-sx-vue");
            foreach (var (k, n) in new[] { ("equipe", T("u.eb.stf.v.equipe")), ("marche", T("u.eb.stf.v.marche", ("n", libres.Count))) })
            {
                var v = k; var b = B(sw, n, () => { Vue = v; j.Afficher(new Encadrement(), false); }, "seg-b");
                if (Vue == k) b.AddToClassList("on");
            }
            hr.Fin();

            if (Vue != "marche")
            {
                // jury 7 : une seule grille de 4 colonnes ; chaque carte est posée dans une cellule sans marge intérieure,
                // pour que « 2 colonnes » mesure exactement 2 cartes et une gouttière (les rangées s'alignent au pixel)
                var postes = El(ec, "ligne", "eb-sx-grille");
                foreach (var r in POSTES) Poste(Cellule(postes, 1), C, u, C.StaffOf(r), r);
                var rec = El(ec, "ligne", "eb-sx-grille");
                foreach (var id in u.Staff.Scouts.ToList()) Poste(Cellule(rec, 1), C, u, S.Staff.Ou(id), "scout");
                if (u.Staff.Scouts.Count < 3) Poste(Cellule(rec, 1), C, u, null, "scout");
                BilanStaff(Cellule(rec, Math.Max(1, 4 - rec.childCount)), C, u);
                Candidats(ec, C, u, libres);
                Regie.Cascade(racine); Eb.EtatFinal(racine);
                return racine;
            }

            var bf = El(ec, "ligne", "ms-f");
            foreach (var k in new[] { "tous" }.Concat(ROLES))
            {
                int n = libres.Count(s => k == "tous" || s.Role == k);
                var kk = k;
                var b = B(bf, "", () => { Filtre = kk; Sel = null; j.Afficher(new Encadrement(), false); }, "ms-fb");
                if (Filtre == k) b.AddToClassList("on");
                L(b, k == "tous" ? T("msg.f.tous") : RoleNom(k)); L(b, n.ToString(), "ms-n");
            }
            var market = libres.Where(s => Filtre == "tous" || s.Role == Filtre).ToList();
            Func<Staff, double> cle = Tri == "sal" ? (Func<Staff, double>)(s => s.Sal) : Tri == "age" ? (s => s.Age) : Tri == "comp" ? (s => s.Skill) : Tri == "gain" ? (s => Gain(C, s)) : (s => NotePoste(s));
            market = (TriDesc ? market.OrderByDescending(cle) : market.OrderBy(cle)).ThenBy(s => s.Role, StringComparer.Ordinal).ThenByDescending(s => NotePoste(s)).ToList();
            if (!market.Any(s => s.Id == Sel)) Sel = market.FirstOrDefault()?.Id;

            var rx = El(ec, "ligne-haut", "eb-sx-marche");
            var t = El(rx, "carte", "rx-g", "eb-tab", "eb-sx-tab");
            // jury 8 : la colonne principale est la note du poste (compétence, jugement pour un recruteur) : le « meilleur libre »
            // de la carte d'un poste vacant s'y retrouve tel quel ; filtre Recruteurs : la compétence en colonne secondaire
            bool jug = Filtre == "scout";
            // jury 10 : « Note du poste … » tronqué (flèche de tri comprise) : « Note » sur 140 px ; un recruteur n'a qu'un Jugement
            // (la compétence ne sert à rien dans les règles du recrutement) : plus de colonne Compétence pour eux
            var cols = new List<Eb.Colonne> { new Eb.Colonne(T("stf.nom"), 0), new Eb.Colonne(T("gar.role"), 190), new Eb.Colonne(T("u.eb.stf.apport"), 0), new Eb.Colonne(ColNote(), 140, "skill", true) };
            cols.Add(new Eb.Colonne(T("u.eb.stf.gain"), 124, "gain", true)); cols.Add(new Eb.Colonne(T("gar.salaire"), 100, "sal", true)); cols.Add(new Eb.Colonne(T("trn.c.age"), 64, "age", true));
            if (Tri == "jug" || Tri == "comp") Tri = "skill";
            var ent = Eb.EnTete(t, cols, Tri, TriDesc, k => { if (Tri == k) TriDesc = !TriDesc; else { Tri = k; TriDesc = k != "sal" && k != "age"; } j.Afficher(new Encadrement(), false); });
            if (ent.childCount > 2) ent[2].AddToClassList("eb-sx-apport");
            var sv = new ScrollView(ScrollViewMode.Vertical) { verticalScrollerVisibility = ScrollerVisibility.Hidden, horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            sv.AddToClassList("eb-sx-sv"); t.Add(sv);
            foreach (var s in market) LigneMarche(sv, C, s, jug, () => { Sel = s.Id; j.Afficher(new Encadrement(), false); }, s.Id == Sel);
            if (market.Count == 0) Composants.EtatVide(sv, "staff", T("stf.personne"), T("msg.f.tous"), () => { Filtre = "tous"; j.Afficher(new Encadrement(), false); });
            Apercu(El(rx, "col", "rx-d"), C, u, Sel != null ? S.Staff.Ou(Sel) : null);
            Regie.Cascade(racine); Eb.EtatFinal(racine);
            return racine;
        }

        /// <summary>Cellule de la grille du staff : <paramref name="k"/> colonnes (largeur = k colonnes + k − 1 gouttières de 16 px).</summary>
        static VisualElement Cellule(VisualElement rang, int k)
        {
            var c = El(rang, "col", "eb-sx-cel");
            c.style.flexGrow = k; c.style.flexBasis = (k - 1) * 16;
            return c;
        }

        /// <summary>Une ligne du marché (tableau du marché et meilleurs candidats de la vue Votre staff).</summary>
        const float LACT = 150; // jury 18 (n° 5) : colonne Embaucher en compact
        const float LNOM = 300, LAPPORT = 240, LRANG = 184, LMASSE = 116; // jury 15 (n° 4) : « 50 » collé à « 1er ex æquo sur 6 » : rang plus large, masse plus étroite (même total)

        /// <summary>Masse salariale mensuelle du staff (postes et recruteurs) : la même que la carte « 1 recruteur sur 3 ».</summary>
        // jury 15 (n° 5) : une seule source pour la masse du staff (Garage, Staff, Finances) : Carriere.StaffList, celle que la semaine débite
        static double MasseStaff(Carriere C, Equipe u) => C.StaffList().Sum(x => x.Sal);

        static VisualElement LigneMarche(VisualElement parent, Carriere C, Staff s, bool jug, Action clic, bool choisi, bool fixe = false)
        {
            var l = B(parent, "", clic, "eb-tr");
            if (choisi) Composants.Choisir(l, true);
            var n = El(l, "ligne", "eb-td-nom");
            if (fixe) { n.style.flexGrow = 0; n.style.flexBasis = LNOM; n.style.width = LNOM; n.style.flexShrink = 0; }
            n.Add(new Portrait(s.Name, Medaillon.N0, Medaillon.N1, Medaillon.S, s.Id)); Composants.Ellipse(L(n, s.Name, "gras")).style.marginLeft = 10;
            // jury 10 : le rôle était encore à 550 px du nom : Rôle en largeur fixe, puis ce qu'apporte le poste (colonne souple)
            var rc = Eb.Cellule(l, 190); L(rc, RoleNom(s.Role), "t-legende", "t-fort");
            var ac = El(l, "eb-td", "eb-td-souple", "eb-sx-apport"); Composants.Ellipse(L(ac, Eb.ImpStaff(s.Role), "t-legende"));
            if (fixe) { ac.style.flexGrow = 0; ac.style.flexBasis = LAPPORT; ac.style.width = LAPPORT; ac.style.flexShrink = 0; }
            var sk = Eb.Cellule(l, 140, true);
            int np = NotePoste(s);
            var c = L(sk, Composants.Tab(np.ToString()), "t-num", "eb-sk"); c.style.color = Vc(np); L(sk, "/20", "t-legende").style.marginLeft = 2;
            sk.tooltip = s.Role == "scout" ? T("stf.jugement") + " " + s.Judge + "/20" : T("stf.competence") + " " + s.Skill + "/20";
            var gc = Eb.Cellule(l, 124, true);
            double gn = Gain(C, s);
            if (PosteVacant(C, s)) { var nv = L(gc, T("u.eb.stf.nouveau"), "t-legende", "eb-sx-nouveau"); nv.tooltip = T("u.eb.stf.nouveau.d"); }
            else Composants.Delta(gc, gn, (gn > 0 ? "+" : gn < 0 ? "−" : "±") + Math.Abs(gn), true).tooltip = s.Role == "scout" ? T("u.eb.stf.gain.rec2") : T("u.eb.stf.gain.d");
            Eb.Montant(Eb.Cellule(l, 100, true), s.Sal);
            L(Eb.Cellule(l, 64, true), Composants.Tab(s.Age.ToString()), "t-num");
            return l;
        }

        /// <summary>
        /// Vue Votre staff, sous les postes (jury 7 : pas de vide sous la grille) : les meilleures recrues possibles, celles qui
        /// font le plus monter un poste ; un clic ouvre le marché sur ce candidat.
        /// </summary>
        static void Candidats(VisualElement ec, Carriere C, Equipe u, List<Staff> libres)
        {
            var j = Jeu.I;
            var c = El(ec, "carte", "eb-tab", "eb-sx-cand");
            Composants.Section(c, T("u.eb.stf.cand"), T("u.eb.stf.v.marche", ("n", libres.Count)), () => { Vue = "marche"; Filtre = "tous"; j.Afficher(new Encadrement(), false); });
            var top = libres.Where(s => Gain(C, s) > 0 && (s.Role != "scout" || u.Staff.Scouts.Count < 3))
                .OrderByDescending(s => Gain(C, s)).ThenBy(s => s.Sal).Take(Composants.Compact ? 4 : 5).ToList(); // passe 14 : 80 px vides sous 4 lignes à 1600×900
            if (top.Count == 0) { Composants.EtatVide(c, "staff", T("u.eb.stf.cand.vide")).AddToClassList("eb-vide-c"); return; }
            // jury 11 : 350 px vides entre Nom et Rôle, 400 entre Apport et Note : colonnes de largeur fixe, Note juste après Apport,
            // et la place restante sert à l'action de la ligne (Embaucher, comme au pied du marché)
            var cols = new List<Eb.Colonne> { new Eb.Colonne(T("stf.nom"), LNOM), new Eb.Colonne(T("gar.role"), 190), new Eb.Colonne(T("u.eb.stf.apport"), LAPPORT), new Eb.Colonne(T("u.eb.stf.note"), 140, null, true),
                new Eb.Colonne(T("u.eb.stf.gain"), 124, null, true), new Eb.Colonne(T("gar.salaire"), 100, null, true), new Eb.Colonne(T("trn.c.age"), 64, null, true),
                // jury 12 : 360 px vides entre Âge et Embaucher : le rang du candidat à son poste et la masse du staff après embauche
                new Eb.Colonne(T("u.eb.stf.c.rang"), LRANG, null, true), new Eb.Colonne(T("u.eb.stf.c.masse"), LMASSE, null, true), new Eb.Colonne("", 0) };
            var ent = Eb.EnTete(c, cols, null, false, null);
            double masse = MasseStaff(C, u);
            if (ent.childCount > 8) { ent[7].AddToClassList("eb-sx-plus"); ent[8].AddToClassList("eb-sx-plus"); }
            if (ent.childCount > 2) ent[2].AddToClassList("eb-sx-apport");
            // jury 18 (n° 5) : à 720p (Apport, Rang et Masse effacés) le tableau s'arrêtait à Âge, ~300 px vides avant Embaucher :
            // en compact le Nom devient la colonne souple et l'action garde une largeur fixe (en-tête et lignes ensemble)
            var noms = new List<VisualElement> { ent[0] }; var acts = new List<VisualElement> { ent[ent.childCount - 1] };
            foreach (var s in top)
            {
                var id = s.Id; var r = s.Role;
                var l = LigneMarche(c, C, s, false, () => { Vue = "marche"; Filtre = r; Sel = id; j.Afficher(new Encadrement(), false); }, false, true);
                var meme = libres.Where(x => x.Role == r).Select(x => (double)NotePoste(x)).ToList();
                var rk = Eb.Cellule(l, LRANG, true); rk.AddToClassList("eb-sx-rk"); rk.AddToClassList("eb-sx-plus");
                var rkl = L(rk, T(Eb.ExAequo(meme, NotePoste(s)) ? "u.eb.stf.rangc.eg" : "u.eb.stf.rangc", ("r", Eb.Rang(meme, NotePoste(s))), ("n", meme.Count)), "t-legende", "t-num");
                rkl.tooltip = T("u.eb.stf.rangm2", ("r", Eb.Rang(meme, NotePoste(s))), ("e", Eb.ExAequo(meme, NotePoste(s)) ? T("u.eb.exaequo") : ""), ("n", meme.Count), ("p", RoleNom(r).ToLowerInvariant()));
                var mc = Eb.Cellule(l, LMASSE, true); mc.AddToClassList("eb-sx-plus");
                var ml = L(mc, Composants.Tab(Carriere.Keur(masse + s.Sal)), "t-num"); ml.tooltip = T("u.eb.stf.c.masse.d", ("a", Carriere.Keur(masse)), ("b", Carriere.Keur(masse + s.Sal)));
                var ac = El(l, "eb-td", "eb-td-souple", "eb-sx-act");
                var b = Eb.Fixe(B(ac, T("stf.embaucher"), () => Embaucher(C, u, id), "btn", "s"));
                if (r == "scout" && u.Staff.Scouts.Count >= 3) Eb.Off(b, T("stf.3rec"));
                noms.Add(l[0]); acts.Add(ac);
            }
            bool? etat = null;
            void Largeurs()
            {
                bool cp = Eb.EstCompact; if (etat == cp) return; etat = cp;
                foreach (var e in noms)
                {
                    e.style.flexGrow = cp ? 1 : 0; e.style.flexShrink = cp ? 1 : 0; e.style.minWidth = 0;
                    e.style.flexBasis = cp ? new StyleLength(0f) : new StyleLength(LNOM); e.style.width = cp ? new StyleLength(StyleKeyword.Auto) : new StyleLength(LNOM);
                }
                foreach (var e in acts)
                {
                    e.style.flexGrow = cp ? 0 : 1; e.style.flexShrink = cp ? 0 : 1;
                    e.style.flexBasis = cp ? new StyleLength(LACT) : new StyleLength(0f); e.style.width = cp ? new StyleLength(LACT) : new StyleLength(StyleKeyword.Auto);
                }
            }
            Largeurs();
            c.RegisterCallback<GeometryChangedEvent>(_ => Largeurs());
            // passe 14 : la légende des colonnes Écart et « Nouveau poste » ferme le tableau (elle n'était qu'en infobulle)
            var lg = L(c, T("u.eb.stf.cand.leg"), "t-legende", "eb-sx-cand-leg"); lg.style.whiteSpace = WhiteSpace.Normal;
        }

        /// <summary>Bilan du service de recrutement, posé dans la place libre de la rangée des recruteurs (jury 7 : « 1 recruteur sur 3 possibles »).</summary>
        static void BilanStaff(VisualElement p, Carriere C, Equipe u)
        {
            var c = El(p, "carte", "sx-poste", "eb-sx-bilan");
            int n = u.Staff.Scouts.Count;
            L(c, T("u.eb.stf.rec.t2", ("n", n)).ToUpperInvariant(), "t-surtitre");
            L(c, T("u.eb.stf.rec.d"), "t-legende", "eb-sx-bilan-d");
            // jury 9 : carte à moitié vide : la couverture des régions (un recruteur par région suivie, les autres sans regard)
            var regs = El(c, "ligne", "eb-sx-regs");
            var suivies = u.Staff.Scouts.Select(id => C.S.Staff.Ou(id)).Where(x => x != null).GroupBy(x => x.Reg).ToDictionary(g => g.Key ?? "", g => g.Max(x => x.Judge));
            foreach (var rg in Carriere.REG)
            {
                bool on = suivies.TryGetValue(rg.Cle, out var jg);
                var pr = L(regs, on ? rg.Cle + " · " + jg + "/20" : rg.Cle, "tag", on ? "eb-sx-reg-on" : "eb-sx-reg-off");
                pr.tooltip = on ? T("u.eb.stf.reg.on", ("r", LotC.Region(rg.Cle)), ("n", jg)) : T("u.eb.stf.reg.off", ("r", LotC.Region(rg.Cle)));
            }
            double masse = MasseStaff(C, u);
            Sp(c);
            var m = El(c, "ligne", "eb-sx-masse");
            L(m, T("u.eb.stf.masse"), "t-legende");
            Eb.Montant(m, masse, "eb-sx-masse-v");
            L(m, T("u.eb.stf.parmois"), "t-legende");
        }

        static void Poste(VisualElement p, Carriere C, Equipe u, Staff s, string r)
        {
            var j = Jeu.I;
            var c = El(p, "carte", "sx-poste", "eb-sx-carte");
            c.tooltip = Eb.ImpStaff(r); // en compact (1280×720) la ligne « âge · apport » s'efface : l'apport reste en infobulle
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
            // passe 29 : la place d'un 2e ou 3e recruteur n'est pas un poste vacant (le service tourne déjà) : « Place libre » ;
            // « Poste vacant » reste le mot des postes que le contexte du héros compte
            bool placeLibre = s == null && r == "scout" && u.Staff.Scouts.Count > 0;
            Composants.Ellipse(L(n, s != null ? s.Name : placeLibre ? T("u.eb.stf.rec.libre") : T("stf.vacant"), "gras", "sx-nom"));
            L(n, s != null ? T("gar.ans", ("n", s.Age)) + " · " + Eb.ImpStaff(r) : Eb.ImpStaff(r), "t-legende", "eb-sx-desc").style.whiteSpace = WhiteSpace.Normal;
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
                // jury 8 : même note que la colonne du marché (NotePoste), et le bouton ouvre le marché trié sur elle : le « 19/20 » s'y retrouve en tête
                var best = C.S.Staff.Valeurs().Where(x => x.Team == null && x.Role == r).OrderByDescending(NotePoste).ThenBy(x => x.Sal).FirstOrDefault();
                var k = El(bas, "col"); k.style.flexGrow = 1; k.style.flexShrink = 1;
                if (best != null) L(k, T(r == "scout" ? "u.eb.stf.meilleur.rec" : "u.eb.stf.meilleur", ("n", NotePoste(best)), ("s", Carriere.Keur(best.Sal))), "t-legende").style.whiteSpace = WhiteSpace.Normal;
                var rr = r; var bid = best?.Id;
                Eb.Fixe(B(bas, T("stf.embaucher"), () => { Vue = "marche"; Filtre = rr; Sel = bid; Tri = "skill"; TriDesc = true; j.Afficher(new Encadrement(), false); }, "btn", "s")).style.marginLeft = 8;
            }
        }

        static void Apercu(VisualElement d, Carriere C, Equipe u, Staff sel)
        {
            var c = El(d, "carte", "rx-ap", "eb-sx-ap");
            if (sel == null) { c.AddToClassList("vide"); Composants.EtatVide(c, "staff", T("stf.personne")); return; }
            var now = sel.Role != "scout" ? C.StaffOf(sel.Role) : null;
            bool vacant = PosteVacant(C, sel);
            c.Add(new FondBandeau(Medaillon.N0, "#121925", 0f)); // jury 8 : plus de rayures sur le nom (aucune barre oblique : x0 = 0)
            var h = El(c, "ligne", "rx-h");
            h.Add(new Portrait(sel.Name, Medaillon.N0, Medaillon.N1, 84, sel.Id));
            var hn = El(h, "col"); hn.style.marginLeft = 14; hn.style.flexGrow = 1; hn.style.flexShrink = 1;
            L(hn, RoleNom(sel.Role).ToUpperInvariant(), "t-surtitre", "eb-sx-role");
            Composants.Ellipse(L(hn, sel.Name, "titre-2"));
            L(hn, T("gar.ans", ("n", sel.Age)) + " · " + Eb.ImpStaff(sel.Role), "t-legende").style.whiteSpace = WhiteSpace.Normal;
            // jury 9 : le panneau défile entre l'en-tête et un pied fixe : « Embaucher » est toujours visible (il était coupé en bas)
            // jury 15 (n° 14) : le défilement interne coupait « Âge » et cachait le rang au poste : plus de zone qui défile, le panneau
            // prend la hauteur de son contenu (la rangée s'allonge avec lui) et le pied reste en bas par un ressort
            var sv = El(c, "col", "eb-sx-apsv", "eb-sx-plein");
            // jury 9 : trois KPI dans 500 px coupaient « COMPÉTEN… » et cassaient « recruteur / s » : deux KPI seulement (la note du
            // poste et le salaire) ; la compétence d'un recruteur passe dans la comparaison, le nombre de recruteurs dans la phrase du bas
            var kp = El(sv, "ligne", "eb-kpis", "eb-sx-kpis");
            if (sel.Role == "scout")
                Composants.Kpi(kp, sel.Judge.ToString(), T("stf.jugement"), unite: "/20", note: T("u.eb.stf.jug.court"));
            else if (now != null)
            {
                int dg = sel.Skill - now.Skill;
                Composants.Kpi(kp, sel.Skill.ToString(), T("stf.competence"), unite: "/20", delta: dg,
                    deltaTexte: (dg > 0 ? "+" : dg < 0 ? "−" : "") + Math.Abs(dg) + " " + T("u.eb.stf.vs", ("j", now.Name)));
            }
            else Composants.Kpi(kp, sel.Skill.ToString(), T("stf.competence"), unite: "/20", note: T("u.eb.stf.nouveau"));
            var (svv, su) = Eb.Unite(Carriere.Keur(sel.Sal));
            double ds = sel.Sal - (now?.Sal ?? 0);
            Composants.Kpi(kp, svv, T("u.eb.stf.salmois"), unite: su, delta: now != null ? ds : (double?)null, hausseBonne: false,
                deltaTexte: now != null ? (ds > 0 ? "+" : ds < 0 ? "−" : "") + Carriere.Keur(Math.Abs(ds)) + " " + T("u.eb.stf.vs", ("j", now.Name)) : null,
                note: now == null ? T("u.eb.stf.licenc2", ("c", Carriere.Keur(sel.Sal))) : null).tooltip = Carriere.Eur(sel.Sal);
            string info; string cls = null;
            if (sel.Role != "scout") info = now != null ? T("stf.remplacerait", ("j", now.Name), ("d", (sel.Skill >= now.Skill ? "+" : "") + (sel.Skill - now.Skill)), ("n", now.Name)) : T("stf.libre");
            else if (u.Staff.Scouts.Count >= 3) { info = T("stf.3rec"); cls = "bad"; }
            else info = T("u.eb.stf.nrec", ("n", u.Staff.Scouts.Count));
            Profil(sv, C, u, sel, now, vacant);
            var li = L(sv, info, "t-legende", "rx-txt"); li.style.marginTop = 12; li.style.whiteSpace = WhiteSpace.Normal; if (cls != null) li.AddToClassList(cls);
            El(c, "eb-sx-ressort");
            var pied = El(c, "ligne", "eb-sx-pied");
            var sid = sel.Id;
            var b = Eb.Fixe(B(pied, T("stf.embaucher"), () => Embaucher(C, u, sid), "go"));
            if (sel.Role == "scout" && u.Staff.Scouts.Count >= 3) Eb.Off(b, T("stf.3rec"));
            L(pied, Carriere.Keur(sel.Sal) + " " + T("u.eb.stf.parmois"), "t-legende", "eb-sx-pied-t");
        }

        /// <summary>
        /// Jury 8 (panneau détail trop court) : le profil du candidat face au titulaire du poste en barres miroir, puis son rang sur le
        /// marché à son poste et ce que coûtera un renvoi futur. Jury 9 : face à un poste vacant, plus de barres contre un 4/20 invisible :
        /// « Nouveau poste » et le candidat seul ; l'âge en texte (une barre d'âge ne voulait rien dire).
        /// </summary>
        static void Profil(VisualElement c, Carriere C, Equipe u, Staff sel, Staff now, bool vacant)
        {
            var z = El(c, "col", "eb-sx-profil");
            Staff refS = now;
            if (sel.Role == "scout") foreach (var id in u.Staff.Scouts) { var x = C.S.Staff.Ou(id); if (x != null && (refS == null || x.Judge > refS.Judge)) refS = x; }
            var cA = Composants.CouleurClub(u.Id);
            if (refS != null && !vacant)
            {
                Composants.Section(z, T("u.eb.stf.profil", ("j", refS.Name)));
                // jury 10 : « Compétence 17/20 contre 8/20 » pour des recruteurs, que la fiche et le Staff ne notent qu'au Jugement
                if (sel.Role == "scout") Composants.BarreComparaison(z, T("stf.jugement"), sel.Judge, refS.Judge, sel.Judge + "/20", refS.Judge + "/20", true, cA);
                else Composants.BarreComparaison(z, T("stf.competence"), sel.Skill, refS.Skill, sel.Skill + "/20", refS.Skill + "/20", true, cA);
                // jury 12 : la barre du salaire avait la couleur du jugement, sans dire si c'est bien ou mal : rouge si plus cher,
                // vert si moins cher, et l'écart chiffré dans le libellé
                double ds = sel.Sal - refS.Sal;
                Color cs = ds > 0 ? Regie.Mauvais : ds < 0 ? Regie.Bon : (Color)new Color32(0xa9, 0xb4, 0xc8, 0xff);
                string lsal = T("u.eb.stf.salmois") + (Math.Abs(ds) >= 1 ? " (" + (ds > 0 ? "+" : "−") + Carriere.Keur(Math.Abs(ds)) + ")" : "");
                Composants.BarreComparaison(z, lsal, sel.Sal, refS.Sal, Carriere.Keur(sel.Sal), Carriere.Keur(refS.Sal), false, cs);
                var la = El(z, "ligne", "eb-sx-age");
                L(la, T("trn.c.age"), "t-legende"); Sp(la);
                L(la, T("u.eb.stf.ages", ("a", sel.Age), ("b", refS.Age), ("j", refS.Name)), "t-legende", "t-fort");
            }
            else
            {
                Composants.Section(z, T("u.eb.stf.nouveau"));
                var ln0 = L(z, T(sel.Role == "scout" ? "u.eb.stf.nouveau.rec" : "u.eb.stf.nouveau.poste", ("p", RoleNom(sel.Role).ToLowerInvariant())), "t-legende");
                ln0.style.whiteSpace = WhiteSpace.Normal;
            }
            var meme = C.S.Staff.Valeurs().Where(x => x.Team == null && x.Role == sel.Role).ToList();
            var ln = El(z, "ligne", "eb-sx-rang-l");
            // jury 11 : « 1er ex æquo/6 sur le marché au poste recruteur » : une phrase entière, le nombre de candidats écrit
            var notes = meme.Select(x => (double)NotePoste(x)).ToList();
            L(ln, T("u.eb.stf.rangm2", ("r", Eb.Rang(notes, NotePoste(sel))), ("e", Eb.ExAequo(notes, NotePoste(sel)) ? T("u.eb.exaequo") : ""), ("n", notes.Count),
                ("p", RoleNom(sel.Role).ToLowerInvariant())), "t-legende").style.whiteSpace = WhiteSpace.Normal;
        }

        static string ColNote() => Filtre == "scout" ? T("stf.jugement") : Filtre == "tous" ? T("u.eb.stf.note") : T("stf.competence");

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
