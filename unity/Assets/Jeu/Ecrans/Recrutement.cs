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
    /// <summary>Mercato : recherche, joueurs suivis, réseau de recruteurs et contrats (vRec, vCtr, negModal du navigateur).</summary>
    public sealed class Recrutement : Ecran
    {
        /// <summary>Vue (UI.rv), joueur sélectionné (UI.rSel) et filtres (UI.f), gardés d'une visite à l'autre.</summary>
        public static string Vue = "recherche", Sel;
        public static string FQ = "", FReg = "", FRole = "", FTri = "ovr";
        public static int FAge = 30;
        public static bool FLibres, FConnus;

        /// <summary>Négociation à ouvrir dès que l'écran est construit (fenêtre de MercatoUi, P13) : joueur (« * » : le joueur choisi), prolongation.</summary>
        static string negId; static bool negRenew;
        /// <summary>Ouvre la négociation avec le premier joueur de la liste (captures d'écran).</summary>
        public static void NegocierPremier() { negId = "*"; negRenew = false; }
        /// <summary>Ouvre la négociation (ou la prolongation) d'un joueur, depuis la fiche complète : la fenêtre s'ouvre sur le Recrutement.</summary>
        public static void Negocier(string id, bool renew)
        {
            negId = id; negRenew = renew;
            if (renew) Vue = "contrats"; else { if (Vue != "recherche" && Vue != "suivis") Vue = "recherche"; Sel = id; }
        }

        VisualElement zoneTable, zoneApercu;
        Label sousTitre;

        public override VisualElement Construire()
        {
            var j = Jeu.I; var C = j.C; var S = C.S; var u = C.U();
            var racine = El("col", "bureau", "eb-rx"); // jury 12 : panneau et colonne Région selon la taille ; passe 14 : colonnes refaites au changement
            Eb.Compact(racine, _ => { foreach (var a in retitrer) a(); if (zoneTable?.panel != null && zoneApercu != null) Remplir(); });
            racine.focusable = true;
            Regie.Entete(racine, C, u, "rec");
            var ec = new ScrollView { verticalScrollerVisibility = ScrollerVisibility.Hidden, horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            ec.AddToClassList("ecran"); ec.AddToClassList("eb-defile"); racine.Add(ec);

            // passe 21 (jury 20) : héros en tête : joueurs bien observés (connaissance ≥ 30 %, le filtre « connus ») et suivis ;
            // sur Contrats, les contrats de l'effectif qui finissent cette saison ; la fenêtre de transferts en visuel, les vues à droite
            HerosEb hr;
            if (Vue == "contrats")
            {
                int fin = u.Roster.Select(C.Pl).Count(p => p?.Ct != null && p.Ct.End <= S.Season);
                hr = Eb.Heros(ec, u, T("onglet.ctr"), "", "ctr-fin", fin, null, null, T("u.eb.h.ctr"));
                Eb.Contexte(hr, fin > 0 ? T("u.eb.h.ctr.prol") : T("u.eb.h.ctr.ok"), fin > 0 ? "bad" : "good");
            }
            else
            {
                int obs = S.Players.Valeurs().Count(p => p.Team != S.User && C.Know(p.Id) >= 30);
                // passe 22 (jury 21, n° 5 : « 0 joueur bien observé ») : sous le premier palier (3 joueurs bien observés), le chiffre
                // se lit comme une progression (« 0 / 3 ») et le contexte met en vedette la prochaine action, chiffrée par la règle
                // du passage de semaine (Semaine.cs : +8 + 0,9 × jugement + 3 × niveau d'analyse par semaine pour un joueur suivi)
                hr = Eb.Heros(ec, u, T("onglet.rec"), "", "rec-obs", obs, null, obs < PALIER_OBS ? "/ " + PALIER_OBS : null, T("u.eb.h.rec"));
                // jury 23 : à 720p la consigne ne restait qu'en infobulle : sa forme courte (« Suivez 3 joueurs ») reste visible
                if (obs < PALIER_OBS)
                {
                    var (lg, ct) = ProchaineObs(C, obs);
                    Eb.Contexte(hr, lg, ct, "eb-heros-next");
                    foreach (var l in hr.Contexte.Query<Label>().ToList()) l.AddToClassList("t-fort");
                }
                else if (Vue != "suivis") Eb.Contexte(hr, T("rec.nsuivis", ("n", S.Watch.Count)));
            }
            sousTitre = hr.Phrase;
            // P13 : état de la fenêtre de transferts (compte à rebours jusqu'à la clôture)
            L(hr.Visuel, T("u.eb.h.mercato").ToUpperInvariant(), "t-surtitre", "eb-heros-l");
            MercatoUi.Decompte(hr.Visuel, C).style.alignSelf = Align.FlexStart;
            var ph = hr.Actions;
            // « Contrats » n'est plus qu'au sous-onglet de la rubrique (il était aussi ici, en double) ; sur Contrats, pas de vues du recrutement
            var seg = El(ph, "seg", "mc-vues");
            if (Vue == "contrats") seg.style.display = DisplayStyle.None;
            int nr = C.RumeursMercato().Count;
            // jury 8 : plus de compteurs entre parenthèses (« Suivis (0) ») : la pastille de compteur des filtres, seulement quand il y a quelque chose
            foreach (var (k, n, c) in new[] { ("recherche", T("rec.v.recherche"), 0), ("suivis", T("u.eb.rec.v.suivis"), S.Watch.Count), ("reseau", T("rec.v.reseau"), 0),
                ("rumeurs", T("u.mc.v.rumeurs"), nr), ("journal", T("u.mc.v.journal"), 0) })
            {
                var b = B(seg, "", () => { Vue = k; negId = null; j.Afficher(new Recrutement(), false); }, "seg-b", "eb-seg-n");
                L(b, n, "eb-seg-n-t");
                if (c > 0) L(b, Composants.Tab(c.ToString()), "ms-n");
                if (Vue == k) b.AddToClassList("on");
            }
            hr.Fin();
            if (Vue == "contrats") hr.Actions.style.display = DisplayStyle.None;

            if (Vue == "reseau") { sousTitre.text = T("rec.vosrec"); Reseau(ec, C, u); }
            else if (Vue == "contrats") Contrats(ec, C, u);
            else if (Vue == "rumeurs") { sousTitre.text = T("u.mc.rum.d"); MercatoUi.Rumeurs(ec, C, () => j.Afficher(new Recrutement(), false)); }
            else if (Vue == "journal") { sousTitre.text = T("u.mc.j.d"); MercatoUi.Journal(ec, C, () => j.Afficher(new Recrutement(), false)); }
            else
            {
                // jury 13 : liste et fiche coupées par le fondu de la page : la rangée prend la hauteur visible (Eb.TenirAuPli), la
                // liste et le panneau la remplissent et défilent dedans ; le pli propre y repousse la ligne ou le bloc coupé
                var rx = El(ec, "ligne-haut", "eb-rx-rangee");
                var gauche = El(rx, "carte", "rx-g");
                if (Vue == "recherche") Filtres(gauche);
                zoneTable = El(gauche, "col", "eb-rx-zt");
                zoneApercu = El(rx, "col", "rx-d");
                Remplir();
                Eb.TenirAuPli(ec, rx, 44, 360);
                // haut/bas (flèches ou croix) quand la page a le focus : joueur précédent/suivant ; gauche/droite : vers les boutons
                NavManette.Liste(racine, d =>
                {
                    var l = Liste(C).Select(p => p.Id).ToList(); if (l.Count == 0) return false;
                    int i = l.IndexOf(Sel);
                    var n = l[Math.Max(0, Math.Min(l.Count - 1, (i < 0 ? 0 : i) + d))];
                    if (n == Sel) return false;
                    Sel = n; Remplir(); return true;
                });
            }
            racine.schedule.Execute(() => { if (!Fenetre.Ouverte) racine.Focus(); }).StartingIn(30);
            // négociation demandée (fiche complète, captures) : la fenêtre s'ouvre sur l'écran
            if (negId != null)
            {
                string id = negId == "*" ? Sel : negId; bool renew = negRenew; negId = null;
                if (id != null) racine.schedule.Execute(() => MercatoUi.Ouvrir(id, renew)).StartingIn(40);
            }
            Regie.Cascade(racine); Eb.EtatFinal(racine);
            return racine;
        }

        /// <summary>Premier palier du héros du Recrutement : un trio de joueurs bien observés (connaissance ≥ 30 %).</summary>
        const int PALIER_OBS = 3;

        /// <summary>
        /// Prochaine action du héros sous le palier : sans joueur suivi, « Suivez 3 joueurs · bien observés en 3 sem. » ; sinon le suivi
        /// le plus avancé encore sous 30 % et le nombre de semaines qu'il lui faut (même gain hebdomadaire que le Cœur).
        /// </summary>
        static (string longue, string courte) ProchaineObs(Carriere C, int obs)
        {
            var S = C.S;
            double gain = Math.Max(1, 8 + C.ScoutJudge() * .9 + C.InstNiv("ana") * 3);
            var suivis = S.Watch.Select(C.Pl).Where(p => p != null && C.Know(p.Id) < 30).OrderByDescending(p => C.Know(p.Id)).ToList();
            int n = Math.Max(1, PALIER_OBS - obs);
            if (suivis.Count == 0)
            {
                string c = n > 1 ? "u.eb.h.rec.next.n" : "u.eb.h.rec.next.1";
                return (T(c, ("n", n), ("w", (int)Math.Ceiling(30 / gain))), T(c + ".c", ("n", n)));
            }
            var b = suivis[0]; double k = C.Know(b.Id);
            return (T("u.eb.h.rec.prog", ("j", b.Nom), ("k", Math.Round(k)), ("w", Math.Max(1, (int)Math.Ceiling((30 - k) / gain)))),
                T("u.eb.h.rec.prog.c", ("j", b.Nom), ("k", Math.Round(k))));
        }

        /* ---------- recherche et suivis ---------- */
        static List<Joueur> Filtrer(Carriere C)
        {
            var S = C.S; string q = (FQ ?? "").ToLowerInvariant();
            var ps = S.Players.Valeurs().Where(p => p.Team != S.User && (FReg == "" || p.Region == FReg) && (FRole == "" || p.Role == FRole) && p.Age <= FAge
                && (!FLibres || p.Team == null) && (!FConnus || C.Know(p.Id) >= 30) && (q == "" || p.Nom.ToLowerInvariant().Contains(q))).ToList();
            Func<Joueur, Joueur, double> cmp =
                FTri == "age" ? (a, b) => a.Age - b.Age :
                FTri == "know" ? (a, b) => C.Know(b.Id) - C.Know(a.Id) :
                FTri == "val" ? (a, b) => Carriere.Value(a) - Carriere.Value(b) :
                (Func<Joueur, Joueur, double>)((a, b) => (MoteurMatch.Ovr(b) + b.Nz[0] * Unc(C, b.Id) * 1.5) - (MoteurMatch.Ovr(a) + a.Nz[0] * Unc(C, a.Id) * 1.5));
            return TriJs.Trier(ps, cmp);
        }

        static List<Joueur> Liste(Carriere C) => Vue == "suivis" ? C.S.Watch.Select(C.Pl).Where(p => p != null).ToList() : Filtrer(C).Take(60).ToList();

        void Remplir()
        {
            var C = Jeu.I.C; var S = C.S;
            var tous = Vue == "recherche" ? Filtrer(C) : null;
            var ps = Vue == "suivis" ? Liste(C) : tous.Take(60).ToList();
            if (Sel == null || C.Pl(Sel) == null || C.Pl(Sel).Team == S.User) Sel = ps.FirstOrDefault()?.Id;
            // jury 6 : l'intro passait sur deux lignes : l'explication des fourchettes passe en infobulle
            // passe 26 (jury 25 : « dense ») : l'aide du clavier rejoint l'explication des fourchettes en infobulle ; le compte reste
            sousTitre.text = Vue == "recherche" ? T("rec.njoueurs", ("n", tous.Count)) : T("rec.nsuivis", ("n", S.Watch.Count));
            string fl = T("u.eb.rec.fleches"); if (fl.Length > 0) fl = char.ToUpperInvariant(fl[0]) + fl.Substring(1);
            sousTitre.tooltip = Vue == "recherche" ? T("rec.fourchettes") + "\n" + fl : fl;

            zoneTable.Clear();
            // jury 5 (D12) : une colonne vide sur toutes les lignes est masquée (potentiel, valeur), la connaissance garde sa jauge
            // ou un œil barré « à observer » ; les en-têtes trient la liste (même tri que la liste déroulante)
            bool pot = ps.Any(p => StarsEst(C, p) != null), val = ps.Any(p => C.Know(p.Id) >= 20);
            // jury 9 : colonne Connaissance à 0 % sur toutes les lignes : tant que personne n'est observé, la colonne disparaît
            // et une ligne dit pourquoi et comment observer ; sinon, « non observé » en toutes lettres sur les lignes à zéro
            bool connu = ps.Any(p => C.Know(p.Id) >= 1);
            // jury 12 : « À observer » sur toutes les lignes visibles : la colonne n'apparaît que si l'un des joueurs du haut de la
            // liste est observé (ou si la liste est triée ou filtrée par connaissance)
            bool colConnu = connu && (FTri == "know" || FConnus || ps.Take(12).Any(p => C.Know(p.Id) >= 1));
            if (!connu && ps.Count > 0)
            {
                var bz = El(zoneTable, "ligne", "eb-rx-obs");
                bz.Add(new Icone("oeil-barre", 20));
                var bl = L(bz, T("u.eb.rec.personne.obs"), "t-legende", "eb-rx-obs-t"); bl.style.whiteSpace = WhiteSpace.Normal; bl.style.flexShrink = 1;
                Eb.Fixe(B(bz, T("rec.v.reseau") + " →", () => { Vue = "reseau"; Jeu.I.Afficher(new Recrutement(), false); }, "lien", "eb-rx-obs-l"));
            }
            // jury 9 : « Âge Rôle » collés après 400 px de vide : l'équipe prend une part de la place libre, le rôle s'écarte de l'âge
            // jury 10 : 360 px vides entre Équipe et Niveau : le joueur en largeur fixe, les chiffres juste après lui, et l'équipe en
            // dernière colonne souple (la place restante finit la ligne au lieu de la couper en deux)
            var cols = new List<Eb.Colonne> { new Eb.Colonne(T("trn.c.joueur"), NOM_L), new Eb.Colonne(T("trn.c.age"), AGE_L, Vue == "recherche" ? "age" : null, true),
                new Eb.Colonne(T("gar.role"), ROLE_L), new Eb.Colonne(T("gar.niveau"), NIV_L, Vue == "recherche" ? "ovr" : null, true) };
            if (pot) cols.Add(new Eb.Colonne(T("rec.pot"), POT_L));
            if (colConnu) cols.Add(new Eb.Colonne(T("rec.connaissance"), CON_L, Vue == "recherche" ? "know" : null));
            if (val) cols.Add(new Eb.Colonne(T("rec.valeur"), VAL_L, Vue == "recherche" ? "val" : null, true));
            // jury 11 : 340 px vides à droite de l'équipe : la région du joueur (où il faut un recruteur pour l'observer) avant l'équipe
            // jury 12 : codes « NA / MENA / OCE » sans légende : le nom de la région en entier
            cols.Add(new Eb.Colonne(T("u.eb.rec.region"), REG_L));
            cols.Add(new Eb.Colonne(T("sai.equipe"), 0));
            var en = Eb.EnTete(zoneTable, cols, FTri, FTri == "ovr" || FTri == "know", k => { FTri = k; Jeu.I.Afficher(new Recrutement(), false); }, "eb-rx-th");
            if (en.childCount > 2) en[2].AddToClassList("eb-col-sep");
            if (pot && en.childCount > 4) en[4].AddToClassList("eb-col-sep");
            if (en.childCount > 0) { en[0].AddToClassList("eb-rx-nomc"); en[en.childCount - 1].AddToClassList("eb-col-sep"); en[en.childCount - 2].AddToClassList("eb-col-sep"); }
            var sv = new ScrollView { verticalScrollerVisibility = ScrollerVisibility.Hidden }; sv.AddToClassList("rx-t"); zoneTable.Add(sv);
            foreach (var p in ps) Ligne(sv, C, p, pot, val, colConnu);
            Densite.Sur(sv, "rx-t");
            Eb.FinirSurLigne(sv, () => sv.contentContainer.Children()); // passe 29 (jury 28) : fondu dès la construction, tableau fini sur une ligne entière
            if (ps.Count == 0)
            {
                if (Vue == "suivis") Composants.EtatVide(sv, "oeil-barre", T("rec.aucunsuivi.d"), T("rec.v.recherche"), () => { Vue = "recherche"; Jeu.I.Afficher(new Recrutement(), false); });
                else Composants.EtatVide(sv, "vide", T("rec.aucunfiltre"), T("u.eb.rec.raz"), () => { FQ = ""; FReg = ""; FRole = ""; FAge = 30; FLibres = false; FConnus = false; Jeu.I.Afficher(new Recrutement(), false); });
            }

            zoneApercu.Clear();
            // jury 7 : le panneau était coupé en bas (« Connaissance des recruteurs ») : il défile, avec un fondu qui le signale
            var asv = new ScrollView(ScrollViewMode.Vertical) { verticalScrollerVisibility = ScrollerVisibility.Hidden, horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            asv.AddToClassList("eb-rx-apsv"); zoneApercu.Add(asv);
            Apercu(asv, C, Sel != null ? C.Pl(Sel) : null);
            FonduDefilement.Poser(zoneApercu);
            Densite.Sur(asv, "rx-ap");
        }

        /// <summary>Largeur de la colonne Joueur (portrait, pseudo, nationalité, badge « Suivi »).</summary>
        static float NOM_L => Eb.EstCompact ? 200 : 230;
        /// <summary>Colonne Région : le nom entier à 1600×900, le code (nom en infobulle) en compact.</summary>
        static float REG_L => Eb.EstCompact ? 80 : 190;
        /// <summary>
        /// Passe 14 (reste de la passe 13) : à 1280×720 la somme des colonnes fixes dépassait la carte (≈ 910 px utiles à côté du
        /// panneau) et l'équipe disparaissait : en compact, chaque colonne est serrée au plus près de son contenu (FR, la langue la plus longue).
        /// </summary>
        static float AGE_L => Eb.EstCompact ? 52 : 56; // « Âge ▲ » trié tient encore
        static float ROLE_L => Eb.EstCompact ? 140 : 160;
        static float NIV_L => Eb.EstCompact ? 88 : 100;
        static float POT_L => Eb.EstCompact ? 100 : 110;
        static float CON_L => Eb.EstCompact ? 120 : 140;
        static float VAL_L => Eb.EstCompact ? 84 : 90;

        static Label Col(VisualElement l, string t, float w, bool flex = false)
        {
            var c = L(l, t, "tiny"); if (flex) c.style.flexGrow = 1; else { c.style.width = w; c.style.flexShrink = 0; }
            return c;
        }

        void Ligne(VisualElement sv, Carriere C, Joueur p, bool pot, bool val, bool connu)
        {
            var S = C.S; var t = p.Team != null ? C.Team(p.Team) : null;
            var b = B(sv, "", () => { Sel = p.Id; Remplir(); }, "eb-tr", "eb-rx-tr", "ds-pli");
            if (p.Id == Sel) Composants.Choisir(b, true);
            var n = Eb.Cellule(b, NOM_L); n.AddToClassList("eb-rx-nomc");
            var (c0, c1, _) = Medaillon.Couleurs(p.Team);
            n.Add(new Portrait(p.Nom, c0, c1, Medaillon.S, p.Id));
            var nn = El(n, "ligne"); nn.style.marginLeft = 10; nn.style.flexShrink = 1; nn.style.minWidth = 0; nn.style.alignItems = Align.Center;
            Composants.Ellipse(L(nn, p.Nom, "gras"));
            var na = L(nn, p.Nat, "t-legende", "eb-rx-nat"); na.style.marginLeft = 6; na.tooltip = LotC.Pays(p.Nat); // jury 12 : code pays expliqué
            if (Vue != "suivis" && S.Watch.Contains(p.Id)) L(nn, T("rec.suivi"), "tag").style.marginLeft = 6;
            L(Eb.Cellule(b, AGE_L, true), Composants.Tab(p.Age.ToString()), "t-num", "eb-rx-age"); // passe 26 : en retrait (gris), le niveau en avant
            var rc = Eb.Cellule(b, ROLE_L); rc.AddToClassList("eb-col-sep"); RoleTag(rc, p.Role);
            // niveau : la valeur (ou la fourchette) en 15/700 et une barre de fourchette de 48 px
            var oc = Eb.Cellule(b, NIV_L, true);
            var (lo, hi) = Fourchette(C, p);
            // jury 12 : la fourchette entière (« 91–99 »), comme la jauge du panneau ; plus de « ≥ 91 » lu comme un minimum garanti
            // jury 8 : la barre de fourchette de 48 px collée à la jauge de connaissance faisait une seule ligne de traits illisible :
            // le niveau seul dans sa colonne (la fourchette dessinée reste dans le panneau de droite et en infobulle)
            L(oc, Composants.Tab(TexteNiveau(lo, hi)), "t-num", "eb-rx-niv", lo == hi ? Obc(lo) : "x");
            oc.tooltip = BulleNiveau(lo, hi);
            double kn = C.Know(p.Id);
            if (pot)
            {
                var st = StarsEst(C, p);
                var ec5 = Eb.Cellule(b, POT_L); ec5.AddToClassList("eb-col-sep");
                var et = L(ec5, st == null ? "—" : Etoiles(st), "rx-et"); if (st == null) { et.AddToClassList("rx-inconnu"); et.tooltip = T("u.eb.rec.pot.inc"); }
            }
            var kc = connu ? Eb.Cellule(b, CON_L) : null;
            if (kc != null && kn < 1) L(kc, T("u.eb.rec.aobs"), "t-legende", "eb-rx-k0");
            else if (kc != null)
            {
                // jury 8 : une jauge simple de 60 px et le pourcentage (les 5 crans se lisaient comme des carrés)
                var kj = El(kc, "eb-rx-kj"); var kji = El(kj, "eb-rx-kj-i"); Eb.Remplir(kji, (float)Math.Max(0, Math.Min(100, kn)));
                L(kc, Composants.Tab(Math.Round(kn) + " %"), "t-legende", "t-num", "eb-rx-kp");
            }
            if (kc != null) kc.tooltip = kn < 1 ? T("u.eb.rec.aobs") + " : " + T("u.eb.rec.aobs.d") : T(kn < 30 ? "rec.k.mal" : kn < 70 ? "rec.k.assez" : "rec.k.bien");
            if (val)
            {
                var vc = Eb.Cellule(b, VAL_L, true);
                if (kn >= 20) Eb.Montant(vc, Carriere.Value(p)); else L(vc, "—", "t-legende").tooltip = T("u.eb.rec.val.inc");
            }
            var rg = Eb.Cellule(b, REG_L); rg.AddToClassList("eb-col-sep");
            // jury 24 (n° 7) : « MENA » coupé en largeur à 720p : un seul libellé, le nom entier s'il tient dans la colonne, le code sinon
            // (mesuré, sans dépendre de Eb.EstCompact qui peut être faux pendant la construction), nom en infobulle
            var rgl = L(rg, LotC.Region(p.Region), "t-legende", "eb-rx-regn");
            rgl.tooltip = LotC.Region(p.Region);
            Eb.FormeAjustee(rgl, () => Eb.PlaceDansRangee(rgl), LotC.Region(p.Region), p.Region ?? "—");
            var tc = El(b, "eb-td", "eb-td-souple", "eb-col-sep");
            if (t != null) { tc.Add(Medaillon.Club(t.Id, 20)); var tn = Composants.Ellipse(L(tc, t.Name, "t-legende", "t-fort")); tn.style.marginLeft = 6; tn.tooltip = t.Name; }
            else L(tc, T("rec.libre"), "t-legende", "good");
        }

        /// <summary>Libellés des filtres à refaire quand l'écran passe en compact ou en sort (passe 30, jury 29 : libellés courts à 720p).</summary>
        readonly List<Action> retitrer = new List<Action>();

        void Filtres(VisualElement c)
        {
            var j = Jeu.I;
            var f = El(c, "ligne", "rx-f");
            var q = new TextField { value = FQ }; q.AddToClassList("rx-q"); Composants.Exemple(q, T(Eb.EstCompact ? "u.eb.rec.f.pseudo" : "rec.pseudo")); q.textEdition.hidePlaceholderOnFocus = true;
            q.tooltip = T("rec.pseudo");
            retitrer.Add(() => q.textEdition.placeholder = T(Eb.EstCompact ? "u.eb.rec.f.pseudo" : "rec.pseudo"));
            // jury 12 : l'exemple se lisait comme une valeur saisie : gris (exemple commun), avec la loupe devant
            var lp = new Icone("rec", 16); lp.AddToClassList("eb-rx-loupe"); lp.pickingMode = PickingMode.Ignore; q.Add(lp);
            q.RegisterValueChangedCallback(e => { FQ = e.newValue; Remplir(); });
            f.Add(q);
            // passe 29 (jury 28 : à 720p la ligne des filtres passait sur deux rangées) : les largeurs viennent de l'USS (classes
            // eb-rx-dd-*), plus étroites en compact, où la liste du tri s'efface (les en-têtes du tableau trient la liste, même tri) ;
            // passe 30 (jury 29 : « Toutes région… », « ≤ 30 an… », « Rechercher un pse… » coupés à 720p) : en compact, libellés courts
            // (« Régions », « ≤ 30 », « Pseudo… », le libellé entier en infobulle), refaits au passage en compact ou à sa sortie
            var regs = Carriere.REG.Select(r => r.Cle).ToList();
            Choix(f, new[] { "" }.Concat(regs).ToList(), new[] { T("rec.toutesreg") }.Concat(regs).ToList(), new[] { T("u.eb.rec.f.reg") }.Concat(regs).ToList(),
                FReg, v => FReg = v, "eb-rx-dd-reg", T("rec.toutesreg"));
            Choix(f, new[] { "" }.Concat(Regie.ROLES.Keys).ToList(), new[] { T("rec.tousroles") }.Concat(Regie.ROLES.Keys.Select(Regie.Role)).ToList(), null, FRole, v => FRole = v, "eb-rx-dd-role");
            var ages = new[] { 17, 19, 21, 23, 25, 30 };
            Choix(f, ages.Select(x => x.ToString()).ToList(), ages.Select(x => T("rec.agele", ("n", x))).ToList(), ages.Select(x => T("u.eb.rec.f.age", ("n", x))).ToList(),
                FAge.ToString(), v => FAge = int.Parse(v), "eb-rx-dd-age", T("u.eb.rec.f.age.t")); // jury 16 : « ≤ 30 ans » touchait la flèche
            var tris = new[] { "ovr", "know", "age", "val" };
            Choix(f, tris.ToList(), tris.Select(x => T("rec.tri." + x)).ToList(), null, FTri, v => FTri = v, "eb-rx-dd-tri");
            // jury 5 : « Agents libres » et « Bien connus » sans état actif visible : des pastilles de filtre avec le nombre de résultats ;
            // passe 30 (jury 29) : les pastilles sont dans la rangée des filtres : à 1600×900 elles passent à la ligne (largeur 100 %,
            // filet dessous), en compact elles suivent les listes sur la même rangée (USS eb-rx-pf)
            var f2 = El(f, "ligne", "ms-f", "eb-rx-pf");
            Pastille(f2, T("rec.libres"), FLibres, () => { bool a = FLibres; FLibres = true; int n = Filtrer(Jeu.I.C).Count; FLibres = a; return n; }, v => FLibres = v);
            Pastille(f2, T("rec.bienconnus"), FConnus, () => { bool a = FConnus; FConnus = true; int n = Filtrer(Jeu.I.C).Count; FConnus = a; return n; }, v => FConnus = v);
            // passe 32 (jury 31, Recrutement-720 : pastilles ovales de ~24 px à côté de listes de ~30 px) : rectangles arrondis (USS
            // eb-rx-pf, rayon des listes) à la hauteur MESURÉE du champ d'une liste de filtre (la hauteur écrite à la main, 30 px
            // logiques, ne suivait pas celle des listes, ≈ 35 px logiques)
            var dd0 = f.Q<DropdownField>()?.Q(className: "unity-base-popup-field__input");
            if (dd0 != null) dd0.RegisterCallback<GeometryChangedEvent>(_ =>
            {
                float hh = dd0.layout.height; if (float.IsNaN(hh) || hh < 20) return;
                f2.Query(className: "ms-fb").ForEach(p => { if (Mathf.Abs(p.resolvedStyle.height - hh) < .5f) return; p.style.height = hh; p.style.minHeight = hh; p.style.maxHeight = hh; });
            });
        }

        void Pastille(VisualElement f, string texte, bool on, Func<int> compte, Action<bool> fixer)
        {
            var b = B(f, "", () => { fixer(!on); Jeu.I.Afficher(new Recrutement(), false); }, "ms-fb");
            if (on) b.AddToClassList("on");
            L(b, (on ? "✓ " : "") + texte); L(b, Composants.Tab(compte().ToString()), "ms-n");
        }

        /// <summary>Liste de filtre ; <paramref name="courts"/> (facultatif) : libellés affichés en compact, <paramref name="aide"/> en infobulle.</summary>
        void Choix(VisualElement f, List<string> cles, List<string> noms, List<string> courts, string cur, Action<string> fixer, string classe, string aide = null)
        {
            string cle = cles.Contains(cur) ? cur : cles[0];
            List<string> Noms() => courts != null && Eb.EstCompact ? courts : noms;
            var dd = new DropdownField(Noms(), Math.Max(0, cles.IndexOf(cle))); dd.AddToClassList("tr-focus"); dd.AddToClassList(classe); dd.style.marginRight = 8;
            if (aide != null) dd.tooltip = aide;
            dd.RegisterValueChangedCallback(e =>
            {
                int i = Noms().IndexOf(e.newValue); if (i < 0) i = noms.IndexOf(e.newValue); if (i < 0 && courts != null) i = courts.IndexOf(e.newValue);
                if (i < 0) return;
                cle = cles[i]; fixer(cle); Remplir();
            });
            if (courts != null) retitrer.Add(() => { var n = Noms(); dd.choices = n; dd.SetValueWithoutNotify(n[Math.Max(0, cles.IndexOf(cle))]); });
            f.Add(dd);
        }

        void Apercu(VisualElement d, Carriere C, Joueur p)
        {
            var S = C.S;
            var c = El(d, "carte", "rx-ap");
            if (p == null) { c.AddToClassList("vide"); L(c, T("rec.selection"), "mute"); return; }
            var t = p.Team != null ? C.Team(p.Team) : null; double k = C.Know(p.Id); bool suivi = S.Watch.Contains(p.Id);
            c.Add(new FondBandeau(t?.Col[0] ?? "#3b4659", t?.Col[1] ?? "#8e9bb1", 0f)); // jury 8 : plus de rayures sur « 24 ans · CA » ni sur « Fiche complète »
            var h = El(c, "ligne", "rx-h");
            // le visage du joueur, comme dans la liste (la silhouette « ZE » ne disait pas qui c'était)
            // jury 15 (n° 15) : fiche coupée en bas : portrait plus petit (84, 72 en compact), radar plus bas, cartes plus serrées
            h.Add(new Portrait(p.Nom, t?.Col[0] ?? "#3b4659", t?.Col[1] ?? "#8e9bb1", Eb.EstCompact ? 72 : 76, p.Id)); // jury 18 (n° 7) : 76 = hauteur du bloc nom, 8 px rendus au bas de la fiche
            var hn = El(h, "col"); hn.style.flexGrow = 1; hn.style.flexShrink = 1; hn.style.marginLeft = 12;
            var cl = El(hn, "ligne");
            if (t != null)
            {
                cl.Add(new Ecusson(t.Col[0], t.Col[1], t.Short, 20)); L(cl, t.Name, "petit").style.marginLeft = 6;
                // jury 19 (n° 4) : « Clause libératoire » finissait sous le fondu à 1600×900 : elle monte en tête de fiche, sur la
                // ligne du club (à la ligne si la place manque) ; la ligne du bas de fiche disparaît (une seule source)
                cl.style.flexWrap = Wrap.Wrap;
                var cv = C.ClauseDe(p);
                var lcv = L(cl, k < 20 ? T("u.eb.rec.clause.inc") : cv != null ? T("u.eb.rec.clause.c", ("e", Carriere.Keur(cv.Value))) : T("u.eb.rec.clause.non"), "t-legende", "eb-rx-clause");
                lcv.tooltip = k < 20 ? T("u.mc.clauselib") + " : " + T("u.eb.rec.val.inc") : cv != null ? T("u.mc.clause", ("e", Carriere.Eur(cv.Value))) : T("u.mc.pasclause");
            }
            else L(cl, T("rec.libre"), "petit", "good");
            L(hn, p.Nom, "titre-2");
            var r = El(hn, "ligne"); RoleTag(r, p.Role); L(r, T("gar.ans", ("n", p.Age)) + " · " + p.Nat, "petit").style.marginLeft = 8;
            var nv = El(h, "col"); Niveau(nv, C, p, false);
            // passe AAA 3 : les actions sous l'identité du joueur, avant le détail (en bas du panneau, « Fiche complète » sortait de l'écran) ;
            // les boutons passent à la ligne entiers plutôt que de couper leur texte (« Suivr/e ») dans une colonne étroite
            // jury 7 : l'action principale sur toute la largeur, les deux autres côte à côte dessous (plus de bouton seul sur sa ligne)
            bool enCours = C.NegoDe(p.Id) is Negociation ng && !ng.Prolong;
            // passe 22 (jury 21, n° 9 : fiche coupée dès « Niveau estimé » à 720p) : en compact, l'action principale, Suivre et la fiche
            // (en icône, nom en infobulle) sur UNE rangée : une rangée de boutons rendue au niveau estimé et à la connaissance
            bool cp = Eb.EstCompact;
            var gz = El(c, cp ? "ligne" : "col", "eb-rx-goz"); // l'autopilote cherche le bouton principal dans un conteneur de .rx-ap
            var go = B(gz, enCours ? T("u.mc.reprise") : p.Team != null ? T("rec.offre") : T("rec.contrat"), () => MercatoUi.Ouvrir(p.Id, false), "go", "eb-rx-go");
            var act = cp ? gz : El(c, "ligne", "rx-act", "eb-rx-act");
            if (cp) { gz.AddToClassList("eb-rx-goc"); go.style.flexGrow = 1; }
            B(act, suivi ? T("rec.nesuivre") : T("rec.suivre"), () =>
            {
                if (S.Watch.Contains(p.Id)) S.Watch.Remove(p.Id);
                else if (S.Watch.Count >= 8) { Jeu.I.Toast(T("rec.max8")); return; }
                else S.Watch.Add(p.Id);
                Jeu.I.Sauver(); Jeu.I.Afficher(new Recrutement(), false);
            }, "btn", "g");
            if (cp)
            {
                var bs = act[act.childCount - 1]; bs.style.marginLeft = 8; Eb.Fixe(bs);
                var bf = B(act, "", () => FicheJoueur.Ouvrir(p.Id), "btn", "g", "eb-rx-fi"); bf.tooltip = T("gar.fiche");
                bf.Add(new Icone("info", 20)); bf.style.marginLeft = 8; Eb.Fixe(bf);
            }
            else
            {
                B(act, T("gar.fiche"), () => FicheJoueur.Ouvrir(p.Id), "btn", "g").style.marginLeft = 8;
                foreach (var b in act.Children()) { b.style.flexGrow = 1; b.style.flexBasis = 0; b.style.whiteSpace = WhiteSpace.NoWrap; }
            }

            // jury 8 : POTENTIEL et VALEUR étaient coupés en bas du panneau : ils passent juste sous les actions, avant la fourchette
            // jury 5 : plus de « — » / « Non observé » en KPI : chaque chiffre dit ce qu'il faut pour le connaître
            var stt = El(c, "ligne", "eb-kpis", "eb-sx-kpis", "ds-pli");
            var stE = StarsEst(C, p);
            var kpot = Composants.Kpi(stt, stE != null ? stE.Value.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',') : "—", T("gar.potentiel"), unite: stE != null ? "/5" : null, note: stE != null ? Etoiles(stE) : T("u.eb.rec.pot.court"));
            kpot.AddToClassList("eb-kpi-pot");
            // jury 10 : l'aide du panneau était coupée en bas : contexte court dans les cartes verrouillées, la phrase en infobulle
            if (stE == null) { Eb.Verrou(kpot); kpot.tooltip = T("u.eb.rec.pot.inc"); }
            if (k >= 20) { var (vv, vu) = Eb.Unite(Carriere.Keur(Carriere.Value(p))); Composants.Kpi(stt, vv, T("rec.valeur"), unite: vu, note: p.Ct != null ? T("u.eb.fi.fin", ("s", p.Ct.End)) : T("rec.libre")).tooltip = Carriere.Eur(Carriere.Value(p)); }
            else Eb.Verrou(Composants.Kpi(stt, "—", T("rec.valeur"), note: T("u.eb.rec.val.court"))).tooltip = T("u.eb.rec.val.inc");
            FourchetteVue(c, C, p);
            // jury 11 : « Connaissance des recruteurs » était coupée sous le fondu : elle suit le niveau estimé, le radar vient après
            var kz = El(c, "col", "ds-pli"); // jury 13 : le bloc connaissance passe entier sous le pli plutôt que coupé
            var kh = El(kz, "ligne"); kh.style.marginTop = 6;
            L(kh, T("rec.connrec"), "t-legende"); Sp(kh); L(kh, k < 1 ? T("u.eb.rec.aobs") : Composants.Tab(Math.Round(k) + " %"), "t-legende", "t-num", "t-fort");
            Eb.Jauge(kz, k, 100, Dessin.Bleu, 30, T("u.eb.rec.seuil30"));
            // jury 16 (n° 4) : la phrase « Encore mal connu… » finissait dans le fondu à 1600×900 : elle redisait la largeur de la
            // fourchette dessinée juste au-dessus ; elle passe en infobulle du bloc (le chiffre et la jauge restent)
            kz.tooltip = T(k < 30 ? "rec.k.mal" : k < 70 ? "rec.k.assez" : "rec.k.bien") + "\n" + T("u.eb.rec.seuil30");

            // P13 : l'agent du joueur et les rumeurs à son sujet (la clause libératoire est en tête de fiche, jury 19)
            // jury 17 (n° 7) : la ligne Agent finissait dans le fondu à 1600×900 : agent et clause passent AVANT le radar (qui, lui,
            // part entier sous le pli s'il ne tient pas) ; les rumeurs suivent le radar
            var ag = C.AgentDe(p.Id);
            var mz = El(c, "col", "mc-ap", "ds-pli");
            var al = El(mz, "ligne");
            Cle(al, T("u.mc.agent").ToUpperInvariant());
            if (ag != null)
            {
                L(al, ag.Nom, "petit", "gras");
                var st = L(al, T("p13.style." + ag.Style), "tag", "mc-style", "s-" + ag.Style); st.style.marginLeft = 8; st.tooltip = T("p13.style." + ag.Style + ".d");
            }
            else L(al, T("p13.agent.aucun"), "petit");
            // radar d'attributs (le profil de la fiche) dès que les recruteurs le connaissent assez pour qu'il ait un sens
            if (k >= 40)
            {
                var rd = El(c, "ligne", "rx-radar", "ds-pli");
                rd.Add(new Radar(FicheJoueur.ProfVals(C, p), Enumerable.Range(0, 6).Select(i => T("u.prof." + i)).ToArray(), Dessin.Bleu, Eb.EstCompact ? 140 : 160));
            }
            else L(c, T("u.eb.rec.radar.court"), "t-legende", "rx-radar-v", "ds-pli").style.whiteSpace = WhiteSpace.Normal;
            if (C.RumeursSurJoueur(p.Id).Any())
            {
                var rz = El(c, "col", "mc-ap", "eb-rx-rum", "ds-pli");
                foreach (var ru in C.RumeursSurJoueur(p.Id).Take(2)) MercatoUi.LigneRumeur(rz, C, ru, true);
            }

        }

        /// <summary>Libellé d'une ligne clé / valeur : au moins 110 px, jamais coupé (« CLAUSE LIBÉRATOIRE » en faisait 122).</summary>
        static void Cle(VisualElement l, string t)
        {
            var k = L(l, t, "tiny"); k.style.minWidth = 110; k.style.flexShrink = 0; k.style.whiteSpace = WhiteSpace.NoWrap; k.style.marginRight = 10;
        }

        /* ---------- réseau ---------- */
        static void Reseau(VisualElement ec, Carriere C, Equipe u)
        {
            var S = C.S; var j = Jeu.I;
            var g = El(ec, "ligne-haut");
            var r = El(g, "carte", "rx-res"); r.style.marginRight = 16;
            var tr = Regie.Titre(r, T("rec.reseau")); L(tr, T("rec.nrec", ("n", u.Staff.Scouts.Count)), "tiny");
            foreach (var s in u.Staff.Scouts.Select(id => S.Staff.Ou(id)).Where(s => s != null))
            {
                var l = El(r, "ligne", "tr-ligne");
                l.Add(new Portrait(s.Name, "#2f80ff", "#8fb8ff", 40, s.Id));
                var n = El(l, "col"); n.style.flexGrow = 1; n.style.marginLeft = 10;
                L(n, s.Name, "gras"); L(n, T("rec.jugement", ("n", s.Judge)), "tiny");
                var cles = Carriere.REG.Select(x => x.Cle).ToList(); var noms = Carriere.REG.Select(x => x.Nom).ToList();
                var dd = new DropdownField(noms, Math.Max(0, cles.IndexOf(s.Reg))); dd.AddToClassList("tr-focus"); dd.style.width = 220;
                dd.tooltip = T("rec.regionde", ("j", s.Name));
                var sc = s; dd.RegisterValueChangedCallback(e => { sc.Reg = cles[noms.IndexOf(e.newValue)]; j.Sauver(); });
                l.Add(dd);
            }
            if (u.Staff.Scouts.Count == 0) Eb.Vide(r, "rec", T("rec.aucunrec"), T("stf.embaucher"), () => { Encadrement.Vue = "marche"; Encadrement.Filtre = "scout"; Encadrement.Sel = null; Regie.Ouvrir("staff"); });
            L(r, T("rec.reseau.d"), "tiny", "mute").style.marginTop = 12;

            var w = El(g, "carte", "rx-res");
            var tw = Regie.Titre(w, T("rec.suivis")); L(tw, S.Watch.Count + "/8", "tiny");
            foreach (var p in S.Watch.Select(C.Pl).Where(p => p != null).ToList())
            {
                var l = El(w, "ligne", "tr-ligne");
                var t = p.Team != null ? C.Team(p.Team) : null;
                l.Add(new Portrait(p.Nom, t?.Col[0] ?? "#3b4659", t?.Col[1] ?? "#8e9bb1", 34, p.Id));
                var n = El(l, "col"); n.style.flexGrow = 1; n.style.marginLeft = 10; n.style.marginRight = 12;
                L(n, p.Nom, "gras"); n.Add(new Barre(C.Know(p.Id), Dessin.Bleu));
                var id = p.Id;
                B(l, T("rec.retirer"), () => { S.Watch.Remove(id); j.Sauver(); j.Afficher(new Recrutement(), false); }, "btn", "g", "s");
            }
            if (S.Watch.Count == 0) Eb.Vide(w, "oeil-barre", T("rec.aucunsuivi"), T("rec.v.recherche"), () => { Vue = "recherche"; j.Afficher(new Recrutement(), false); });
        }

        /* ---------- contrats (vCtr) ---------- */
        void Contrats(VisualElement ec, Carriere C, Equipe u)
        {
            var S = C.S; var j = Jeu.I;
            var ps = u.Roster.Select(C.Pl).OrderBy(p => p.Ct.End).ThenByDescending(p => p.Ct.Sal).ToList();
            sousTitre.text = T("ctr.d", ("n", ps.Count));
            double masse = ps.Sum(p => p.Ct.Sal); int fin = ps.Count(p => p.Ct.End <= S.Season);
            var kp = El(ec, "kpis"); kp.style.marginTop = 0;
            foreach (var (v, n) in new[] { (Carriere.Keur(masse), T("ctr.masse")), (fin.ToString(), T("ctr.finissent")), (Carriere.Keur(S.Budget ?? 0), T("trn.budgetclub")) })
            {
                var k = El(kp, "kpi"); L(k, v, "kpi-v"); L(k, n, "tiny");
            }
            var c = El(ec, "carte");
            var en = El(c, "tr-ligne");
            Col(en, T("trn.c.joueur"), 0, true); Col(en, T("gar.role"), 130); Col(en, T("trn.c.age"), 60); Col(en, T("gar.niveau"), 80);
            Col(en, T("gar.salaire"), 130); Col(en, T("gar.fin"), 70); Col(en, T("sai.statut"), 210); Col(en, "", 380);
            foreach (var p in ps)
            {
                var l = El(c, "tr-ligne");
                var n = El(l, "ligne"); n.style.flexGrow = 1;
                n.Add(new Portrait(p.Nom, u.Col[0], u.Col[1], 32, p.Id)); L(n, p.Nom, "gras").style.marginLeft = 10;
                n.RegisterCallback<ClickEvent>(_ => { Garage.Sel = p.Id; Regie.Ouvrir("squad"); });
                var rc = El(l, "ligne"); rc.style.width = 130; RoleTag(rc, u.RoleDe(p.Id) ?? p.Role);
                L(l, p.Age.ToString(), "petit").style.width = 60;
                var oc = El(l, "ligne"); oc.style.width = 80; L(oc, MoteurMatch.Ovr(p, u.RoleDe(p.Id)).ToString(), "ovr", "mini", Obc(MoteurMatch.Ovr(p, u.RoleDe(p.Id))));
                L(l, T("base.parmois", ("s", Carriere.Keur(p.Ct.Sal))), "petit").style.width = 130;
                L(l, "S" + p.Ct.End, "petit").style.width = 70;
                var sc = El(l, "ligne"); sc.style.width = 210;
                var (et, cl) = p.Ct.End <= S.Season ? (T("gar.termine"), "etat-bad") : p.Ct.End == S.Season + 1 ? (T("ctr.prochaine"), "etat-warn") : (T("ctr.sous"), "etat-good");
                L(sc, et, "tag", cl);
                if (C.VeutPartir(p.Id)) L(sc, T("p11.veut_partir"), "tag", "etat-bad").style.marginLeft = 6;
                var ac = El(l, "ligne", "rx-ac"); ac.style.width = 380; ac.style.justifyContent = Justify.FlexEnd;
                var id = p.Id;
                var ag = C.AgentDe(id);
                if (ag != null) { var st = L(ac, T("p13.style." + ag.Style), "tag", "mc-style", "s-" + ag.Style); st.tooltip = ag.Nom + " · " + T("p13.style." + ag.Style + ".d"); st.style.marginRight = 8; }
                // P13 : la prolongation passe par la négociation en plusieurs tours avec l'agent
                bool enCours = C.NegoDe(id) is Negociation ng && ng.Prolong;
                B(ac, enCours ? T("u.mc.reprise") : T("u.mc.prolonger"), () => MercatoUi.Ouvrir(id, true), "btn", "s");
            }
        }

        /* ---------- aides ---------- */
        static int Unc(Carriere C, string pid) => (int)Outils.RoundJs((100 - C.Know(pid)) / 100 * 9);

        /// <summary>obHtml : note exacte pour nos joueurs, fourchette (shownOvr) pour les autres.</summary>
        static void Niveau(VisualElement parent, Carriere C, Joueur p, bool mini)
        {
            var (lo, hi) = Fourchette(C, p);
            Label l;
            if (lo == hi) l = L(parent, lo.ToString(), "ovr", Obc(lo));
            else { l = L(parent, TexteNiveau(lo, hi), "ovr", "o4", "rx-fourchette", "eb-rx-badge"); l.tooltip = BulleNiveau(lo, hi); }
            if (mini) l.AddToClassList("mini");
        }

        /// <summary>Niveau montré (shownOvr) : la note exacte (bas = haut) ou la fourchette que donnent les recruteurs.</summary>
        static (int lo, int hi) Fourchette(Carriere C, Joueur p)
        {
            int o = MoteurMatch.Ovr(p); int un = Unc(C, p.Id) * 3;
            if (un == 0) return (o, o);
            int c = (int)Outils.RoundJs(o + p.Nz[0] * un * .5), h = (int)Outils.RoundJs(un / 2.0);
            return ((int)Outils.Clamp(c - h, 20, 99), (int)Outils.Clamp(c + h, 20, 99));
        }

        /// <summary>Fourchette de niveau dessinée (piste de 40 à 99, bande estimée) avec ses bornes, sous l'en-tête de l'aperçu.</summary>
        static void FourchetteVue(VisualElement c, Carriere C, Joueur p)
        {
            var (lo, hi) = Fourchette(C, p);
            var z = El(c, "col", "rx-fz", "ds-pli");
            var t = El(z, "ligne"); L(t, T("u.rec.fourchette").ToUpperInvariant(), "tiny"); Sp(t);
            L(t, TexteNiveau(lo, hi), "petit", "gras").tooltip = BulleNiveau(lo, hi);
            var col = lo == hi ? (lo >= 85 ? Regie.Bon : lo >= 72 ? Dessin.Club : Dessin.Bleu) : Dessin.Bleu;
            // jury 16 (n° 4) : fiche finie dans le fondu à 1600×900 : les bornes de l'échelle (40 et 99) de part et d'autre de la
            // piste, sur sa ligne (une ligne de graduations de moins ; les crans 60 et 80 restent dessinés sur la piste)
            var g = El(z, "ligne", "rx-fz-g", "eb-rx-fzl");
            L(g, "40", "tiny");
            var bf = new BarreFourchette(lo, hi, col, 16); bf.AddToClassList("eb-rx-fzb"); g.Add(bf);
            L(g, "99", "tiny");
        }

        /// <summary>
        /// Niveau tel qu'on le connaît : exact, ou fourchette « 74–86 » (jury 12 : « 91–99 » plutôt que « ≥ 91 »)
        /// </summary>
        internal static string TexteNiveau(int lo, int hi) => lo == hi ? lo.ToString() : lo + "–" + hi; // jury 12 : un seul format, la fourchette de la jauge

        internal static string BulleNiveau(int lo, int hi) => lo == hi ? T("u.eb.rec.niv.exact") : T("u.eb.rec.niv.f", ("a", lo), ("b", hi));

        static void RoleTag(VisualElement parent, string r) => Eb.PastilleRole(parent, r); // jury 24 (n° 7) : « Électron libre » coupé : sigle si la place manque

        static double? StarsEst(Carriere C, Joueur p)
        {
            double k = C.Know(p.Id); if (k < 30) return null;
            int jg = C.ScoutJudge();
            double err = p.Nz[1] * (1 - jg / 20.0) * 1.4 * (1 - k / 130);
            double s = Outils.Clamp((p.Pot * 5 - 40) / 11 + err, .5, 5);
            return Outils.RoundJs(s * 2) / 2;
        }

        static string Etoiles(double? s)
        {
            if (s == null) return "?";
            int f = (int)Math.Floor(s.Value); bool demi = s.Value - f > 0;
            return new string('★', f) + (demi ? "½" : "") + new string('☆', 5 - f - (demi ? 1 : 0));
        }
    }
}
