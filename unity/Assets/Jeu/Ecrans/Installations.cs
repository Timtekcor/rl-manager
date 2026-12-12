using System;
using System.Collections.Generic;
using System.Linq;
using Kickdrive.Coeur.Carriere;
using UnityEngine;
using UnityEngine.UIElements;
using static Kickdrive.Ecrans.Ui;

namespace Kickdrive.Ecrans
{
    /// <summary>
    /// Rubrique Club › Installations (js/ecrans/installations.js, basecamp.js, basecamp-carte.js ; P5, #319) : trois onglets.
    /// Bâtiments (4 installations à 5 niveaux), Matériel du centre d'entraînement (8 catégories × 4 raretés, achat confirmé dans une fenêtre)
    /// et Lieu de vie (carte de la ville, 6 lieux). Les règles sont celles du cœur (InstAmeliorer, CampAcheter, BootAller).
    /// </summary>
    public sealed class Installations : Ecran
    {
        /// <summary>Onglet (UI.instV), filtre et page du matériel (UI.bcF, UI.bcP), lieu choisi sur la carte (UI.bootSel).</summary>
        public static string Vue = "bat", Filtre = "tout", LieuSel;
        public static int Page;
        const int PAR_PAGE = 10;
        static readonly string[] RAR = { "neutre", "bronze", "argent", "or" };
        static readonly Color[] RAR_C = { new Color32(0x94, 0xa3, 0xb8, 0xff), new Color32(0xcd, 0x7f, 0x32, 0xff), new Color32(0xc0, 0xc7, 0xd1, 0xff), new Color32(0xfa, 0xcc, 0x15, 0xff) };
        /// <summary>Points gagnés au dernier achat (UI.campGain), montrés une fois sur la pastille.</summary>
        static double gain;

        public override VisualElement Construire()
        {
            var j = Jeu.I; var C = j.C; var u = C.U();
            var racine = El("col", "bureau", "ec-in-ecran"); // passe 29 : classe racine propre (règles USS préfixées)
            Regie.Entete(racine, C, u, "fin");
            var ec = new ScrollView { verticalScrollerVisibility = ScrollerVisibility.Hidden, horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            ec.AddToClassList("ecran"); racine.Add(ec);
            if (Vue != "mat" && Vue != "lieux") Vue = "bat";

            var ph = El(ec, "ligne-haut", "in-ph");
            var pt = El(ph, "col"); pt.style.flexGrow = 1;
            // passe 21 (mise en page 1280×720 dédiée) : en fenêtre basse, la phrase d'aide passe en infobulle du titre (.compact)
            L(pt, T("onglet.inst"), "titre").tooltip = T("ins." + Vue + ".d");
            L(pt, T("ins." + Vue + ".d"), "t-legende", "ec-aide-720");
            if (Vue != "bat") Pastilles(ph, C);

            // passe interface 6 : le composant d'onglets commun (indicateur qui glisse)
            var vues = new[] { "bat", "mat", "lieux" };
            Composants.Onglets(ec, "in.vue", vues.Select(v => T("ins.v." + v)).ToList(), Array.IndexOf(vues, Vue), i => { Vue = vues[i]; j.Afficher(this, false); });

            if (Vue == "mat") Materiel(ec, C);
            else if (Vue == "lieux") Lieux(ec, C);
            else Batiments(ec, C);
            Regie.Cascade(racine);
            EcC.FinEntree(racine); // passe 22 (jury 21, n° 1) : aucune carte ne reste invisible si une étape de la cascade ne part pas
            return racine;
        }

        /* ---------- Bâtiments ---------- */
        void Batiments(VisualElement ec, Carriere C)
        {
            var S = C.S;
            // jury 5 : KPI avec leur contexte (« 0 € » et « 0 / 20 » ne disaient rien) et UN bouton principal : le palier recommandé
            // (le moins cher que le budget permet) ; les autres en secondaire, ceux hors budget désactivés avec la somme qui manque
            double budget = S.Budget ?? 0;
            var prochains = Carriere.INST.Where(it => C.InstNiv(it.K) < Carriere.INST_MAX).Select(it => (it, cout: Carriere.InstCout(it, C.InstNiv(it.K)))).ToList();
            var abordables = prochains.Where(x => x.cout <= budget).OrderBy(x => x.cout).ToList();
            reco = abordables.Count > 0 ? abordables[0].it.K : null;
            int faits = Carriere.INST.Sum(it => C.InstNiv(it.K)), tot = Carriere.INST.Length * Carriere.INST_MAX;
            // passe 8 (jury 7, n° 60) : chantiers possibles = combien on peut en payer À LA SUITE avec ce budget (le moins cher
            // d'abord, chaque niveau construit fait monter le prix du suivant), pas combien sont abordables chacun séparément
            int possibles = 0;
            {
                var niv = Carriere.INST.ToDictionary(it => it.K, it => C.InstNiv(it.K)); double reste = budget;
                while (true)
                {
                    var p = Carriere.INST.Where(it => niv[it.K] < Carriere.INST_MAX).Select(it => (it, c: Carriere.InstCout(it, niv[it.K]))).OrderBy(x => x.c).FirstOrDefault();
                    if (p.it == null || p.c > reste || p.c <= 0 || possibles >= 25) break;
                    reste -= p.c; niv[p.it.K]++; possibles++;
                }
            }
            // passe 21 (pour 10 : héros visuel au niveau du Bilan de série) : bandeau aux couleurs du club en tête de l'onglet. Le
            // grand chiffre est celui de l'écran (niveaux construits, compteur animé) avec ses quatre crans pictographiés qui se
            // remplissent ; le solde et l'entretien restent en pastilles à droite (mêmes chiffres, même source qu'avant)
            var hero = El(ec, "carte", "ligne", "ec-in-heros");
            var uc = C.U(); hero.Add(new FondBandeau(uc.Col[0], uc.Col.Length > 1 ? uc.Col[1] : null, .5f));
            var hg = El(hero, "col", "ec-in-heros-g");
            // passe 22 (jury 21, n° 5) : à zéro, « 0 / 20 » ne disait rien : le héros met en vedette le PROCHAIN CHANTIER (le palier
            // recommandé, sinon le moins cher) avec son prix ; la progression 0 / 20 passe dans la phrase. Mêmes sources (INST, InstCout)
            var cible = faits == 0 && prochains.Count > 0
                ? (reco != null ? prochains.First(x => x.it.K == reco) : prochains.OrderBy(x => x.cout).First()) : default;
            if (cible.it != null)
            {
                hero.AddToClassList("ec-in-heros-zero");
                L(hg, T(reco != null ? "u.ec.in.z.t" : "u.ec.in.z.t2").ToUpperInvariant(), "b-surtitre");
                var hv = El(hg, "ligne", "ec-in-heros-v");
                L(hv, T("u.ins." + cible.it.K + ".n"), "t-ecran", "ec-in-heros-nom");
                // passe 29 (jury 28) : en 1280×720 la phrase passait sur deux lignes en petit corps : forme courte (niveau et prix) sur
                // une ligne, la phrase entière en infobulle ; la forme longue reste en 1600×900 (EcransC.uss, .compact)
                string zn = T("u.ec.in.z.n", ("c", Carriere.Keur(cible.cout)), ("f", faits), ("t", tot));
                L(hv, zn, "t-legende", "ec-in-heros-n", "ec-in-heros-n-l").tooltip = zn;
                L(hv, T("u.ec.in.z.n.c", ("c", Carriere.Keur(cible.cout))), "t-legende", "ec-in-heros-n", "ec-in-heros-n-c").tooltip = zn;
                if (reco == null) hv.tooltip = T("u.ec.in.manque", ("c", Carriere.Keur(Math.Round(cible.cout - budget))));
            }
            else
            {
                L(hg, T("ins.construits").ToUpperInvariant(), "b-surtitre");
                var hv = El(hg, "ligne", "ec-in-heros-v");
                var cf = new Compteur("in-faits", faits); cf.AddToClassList("t-affiche"); cf.AddToClassList("t-num"); hv.Add(cf); EcC.Monter(cf, faits, null, this, "in-faits"); // passe 26 : compteur d'entrée
                L(hv, "/ " + tot, "ec-in-heros-u");
                L(hv, faits >= tot ? T("u.ec.in.tout") : T("u.ec.in.niv.d", ("n", tot - faits)), "t-legende", "ec-in-heros-n");
            }
            // passe 8 à 10 (jury 7 à 9) : un cran par bâtiment, avec SON pictogramme, rempli de SES niveaux
            var pb = El(hg, "ligne", "ec-in-crans");
            int nb = Math.Max(1, Carriere.INST.Length), parB = Math.Max(1, tot / nb);
            for (int b = 0; b < nb; b++)
            {
                var itb = Carriere.INST[b]; int nvb = C.InstNiv(itb.K);
                var cc = El(pb, "ligne", "ec-in-cran-c"); if (b == nb - 1) cc.style.marginRight = 0;
                cc.Add(new Icone(Picto(itb.K), 16));
                var cr = El(cc, "ec-in-cran"); cr.style.marginRight = 0;
                var v = El(cr, "ec-in-prog-v"); EcC.Remplir(v, Math.Min(parB, nvb) * 100f / parB, 60 * b);
                cc.tooltip = T("u.ins." + itb.K + ".n") + " · " + T("u.ec.in.niv", ("n", nvb), ("m", Carriere.INST_MAX));
            }
            pb.tooltip = T("u.ec.in.crans", ("n", nb), ("m", parB));
            var kp = El(hero, "ligne", "ec-in-kpis");
            Composants.Kpi(kp, Carriere.Keur(Math.Round(budget)), T("fin.solde"),
                // passe 12 (jury 11, n° 8) : « 1 chantier possible » alors que les quatre sont abordables un par un : les deux chiffres
                note: possibles > 0 ? T("u.ec.in.abord2", ("a", abordables.Count), ("n", possibles)) : prochains.Count > 0 ? T("u.ec.in.manque", ("c", Carriere.Keur(Math.Round(prochains.Min(x => x.cout) - budget)))) : T("u.ec.in.tout"));
            double ent = C.InstEntretien() * 4.33;
            var ke = Composants.Kpi(kp, Carriere.Keur(Math.Round(ent)), T("ins.entmois"),
                note: reco != null ? T("u.ec.in.ent.apres", ("c", Carriere.Keur(Math.Round(ent + Carriere.INST_ENTR * 4.33)))) : T("u.ec.in.ent.d"));
            ke.AddToClassList("dernier");
            // passe 22 (jury 21, n° 4) : en 1280×720 le héros tient sur une ligne ; la note de chaque pastille passe en infobulle
            foreach (var kx in kp.Children()) { var nt = kx.Q<Label>(className: "ds-kpi-note"); if (nt != null) kx.tooltip = nt.text; }
            var g = El(ec, "in-grille");
            foreach (var it in Carriere.INST) CarteInst(El(g, "carte", "in-c"), C, it);
        }

        static string Effet(string k, int l) => l == 0 ? T("u.ins.eff.aucun")
            : k == "ent" ? T("u.ins.eff.ent", ("n", l * 8)) : k == "ana" ? T("u.ins.eff.ana", ("n", l * 3))
            : k == "str" ? T("u.ins.eff.str", ("n", l * 15), ("c", Carriere.Keur(l * 250))) : T("u.ins.eff.aca", ("n", l * 4));

        /// <summary>Effet en forme courte pour la case « Niveau n » (deux lignes au plus) : « Connaissance +3 / sem. ».</summary>
        static string EffetCourt(string k, int l) => l == 0 ? T("u.ins.eff.aucun")
            : k == "ana" ? T("u.ec.in.eff.ana", ("n", l * 3)) : k == "str" ? T("u.ec.in.eff.str", ("n", l * 15), ("c", Carriere.Keur(l * 250))) : Effet(k, l);

        /// <summary>Installation dont le palier est recommandé (bouton principal unique), null si aucune n'est abordable.</summary>
        static string reco;

        /// <summary>Pictogramme de chaque bâtiment (Icone.ICON).</summary>
        static string Picto(string k) => k == "ent" ? "train" : k == "ana" ? "rec" : k == "str" ? "micro" : k == "aca" ? "acad" : "fin";

        void CarteInst(VisualElement c, Carriere C, Installation it)
        {
            var S = C.S; int l = C.InstNiv(it.K); bool max = l >= Carriere.INST_MAX;
            double cout = max ? 0 : Carriere.InstCout(it, l); bool ok = !max && (S.Budget ?? 0) >= cout;
            // en-tête : pictogramme de 48 px, nom, niveau en jauge segmentée (5 cases de 28 × 8) avec « Niv. 2/5 »
            var tete = El(c, "ligne", "ec-in-tete");
            var ic = El(tete, "ec-in-ic"); ic.Add(new Icone(Picto(it.K), 32));
            var nc = El(tete, "col"); nc.style.flexGrow = 1; nc.style.flexShrink = 1;
            L(nc, T("u.ins." + it.K + ".n"), "t-titre");
            var jg = El(nc, "ligne", "ec-in-jauge");
            for (int i = 0; i < Carriere.INST_MAX; i++) { var p = El(jg, "ec-in-seg"); if (i < l) p.AddToClassList("on"); else if (i == l && !max) p.AddToClassList("suiv"); }
            L(jg, T("u.ec.in.niv", ("n", l), ("m", Carriere.INST_MAX)), "t-legende").style.marginLeft = 10;
            jg.tooltip = T("ins.niveaude", ("n", l), ("m", Carriere.INST_MAX));
            if (reco == it.K) L(tete, T("u.ec.in.reco").ToUpperInvariant(), "tag", "on", "ec-in-reco");
            L(c, T("u.ins." + it.K + ".d"), "t-legende", "ec-in-d", "ec-aide-720");
            tete.tooltip = T("u.ins." + it.K + ".d"); // passe 21 : la description reste lisible en infobulle en 1280×720
            // passe 11 (jury 10, transversal 1 : « Studio et Académie coupés sous le pli ») : carte plus basse, effets et bouton sur
            // UNE ligne (l'entretien sous le bouton) : les quatre bâtiments tiennent en 900 px
            var eff = El(c, "ligne", "in-eff", "ec-in-eff");
            var a = El(eff, "in-e"); L(a, T("ins.auj"), "tiny"); L(a, Effet(it.K, l), "gras");
            // passe 7 : flèche entre aujourd'hui et le niveau suivant, gain en vert avec sa forme (▲)
            // passe 12 (jury 11, n° 6-7) : « Connaissance +3 par semaine » et « Streams +15 %, ventes 250 € / semaine » débordaient
            // de leur case sous l'entretien : effet écrit court (EffetCourt) et retour à la ligne permis, case à hauteur auto
            if (!max) { L(eff, "→", "ec-in-fleche"); var b = El(eff, "in-e"); L(b, T("bur.niveau", ("n", l + 1)), "tiny"); L(b, "▲ " + EffetCourt(it.K, l + 1), "gras", "good", "ec-in-gain"); }
            var bas = El(eff, "col", "ec-in-act");
            if (max) L(bas, T("ins.max"), "tag", "etat-good");
            else
            {
                // passe 7 : les deux styles (principal pour le palier recommandé, secondaire sinon) à la même hauteur, sur une ligne
                EcC.Bouton(bas, T("ins.construire", ("n", l + 1), ("c", Carriere.Keur(cout))), () => Construire(C, it), ok,
                    T("u.ins.manque", ("c", Carriere.Keur(Math.Round(cout - (S.Budget ?? 0))))), reco == it.K ? "go" : "btn", "ec-in-bt");
                // passe 8 (jury 7, n° 62) : le bouton principal est réservé au palier recommandé ; le secondaire dit pourquoi
                var bt = bas[bas.childCount - 1];
                // passe 24 (jury 23, n° 7) : en 1280×720 « Construire le niveau 1 · 30 k€ » touchait les bords du bouton : forme
                // courte (« Niveau 1 · 30 k€ ») posée à côté, la feuille n'affiche que la bonne selon « compact » (classe posée
                // après la construction : choix en USS, pas en C#)
                bt.Q<Label>(className: "ec-bt-t")?.AddToClassList("ec-in-bt-l");
                var lc = new Label(Typo(T("u.ec.in.bt.court", ("n", l + 1), ("c", Carriere.Keur(cout))))) { pickingMode = PickingMode.Ignore };
                lc.AddToClassList("ec-bt-t"); lc.AddToClassList("ec-in-bt-c"); bt.Insert(1, lc);
                if (ok && reco != null && reco != it.K) bt.tooltip = T("u.ec.in.pasreco", ("n", T("u.ins." + reco + ".n")));
                else if (ok && reco == it.K) bt.tooltip = T("u.ec.in.reco.d");
            }
            var ent = L(bas, T(max ? "ins.entretien" : "ins.entretien.apres", ("c", Carriere.Keur((l + (max ? 0 : 1)) * Carriere.INST_ENTR))), "t-legende", "mute", "ec-in-ent");
            bas.tooltip = ent.text; // passe 22 : en 1280×720 la ligne d'entretien passe en infobulle (carte plus basse : les 4 bâtiments tiennent)
        }

        void Construire(Carriere C, Installation it)
        {
            var j = Jeu.I; int l = C.InstNiv(it.K);
            double manque = C.InstAmeliorer(it.K);
            if (manque > 0) { j.Toast(T("u.ins.manque", ("c", Carriere.Keur(manque)))); return; }
            if (C.InstNiv(it.K) == l) return;
            j.Sauver(); j.Afficher(this, false);
            j.Toast(T("u.ins.construit", ("n", T("u.ins." + it.K + ".n")), ("l", l + 1)));
        }

        /* ---------- pastilles : solde, progression du matériel, récupération du lieu ---------- */
        static string Pct(double points) => Pourcent(points / 2);
        static string Pourcent(double v) => (Math.Round(v * 10) / 10).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture).Replace('.', Langue() == "fr" ? ',' : '.');
        static string Langue() => Kickdrive.Coeur.Commun.Langue.Code;

        static void Pastilles(VisualElement ph, Carriere C)
        {
            var g = gain; gain = 0;
            var pas = El(ph, "ligne", "in-pas");
            Pastille(pas, T("u.mat.solde"), Carriere.Keur(C.S.Budget ?? 0), null);
            var p = Pastille(pas, T("u.mat.prog"), "+" + Pct(C.CampBonus()) + " %", "good");
            if (g > 0) { L(p, "+" + Pct(g) + " %", "in-gain"); p.AddToClassList("flash-in"); }
            p.tooltip = string.Join("\n", Carriere.CAMP.Where(it => C.CampNiv(it.k) >= 0).Select(it => $"{it.noms[C.CampNiv(it.k)]} : +{Pct(it.bonus[C.CampNiv(it.k)])} %"));
            Pastille(pas, T("u.mat.recup"), "+" + C.BootRecup() + " %", "good");
        }

        static VisualElement Pastille(VisualElement pas, string n, string v, string cls)
        {
            var p = El(pas, "in-pa");
            L(p, n, "tiny");
            var x = L(p, v, "in-pv"); if (cls != null) x.AddToClassList(cls);
            return p;
        }

        /* ---------- Matériel ---------- */
        void Materiel(VisualElement ec, Carriere C)
        {
            var j = Jeu.I; var S = C.S;
            var fil = El(ec, "ligne", "in-fil");
            var filtres = new List<(string k, string n)> { ("tout", T("u.mat.tout")) };
            filtres.AddRange(Carriere.CAMP.Select(it => (it.k, T("u.mat.pl." + it.k))));
            filtres.Add((null, null)); filtres.Add(("eq", T("u.mat.equipes")));
            foreach (var (k, n) in filtres)
            {
                if (k == null) { El(fil, "in-sep"); continue; }
                var b = B(fil, n, () => { Filtre = k; Page = 0; j.Afficher(this, false); }, "in-f");
                if (Filtre == k) b.AddToClassList("on");
            }
            var l = new List<(int i, int r)>();
            for (int i = 0; i < Carriere.CAMP.Length; i++) for (int r = 0; r < 4; r++) l.Add((i, r));
            if (Filtre == "eq") l = l.Where(x => C.CampNiv(Carriere.CAMP[x.i].k) == x.r).ToList();
            else if (Filtre != "tout") l = l.Where(x => Carriere.CAMP[x.i].k == Filtre).ToList();
            int nbp = Math.Max(1, (l.Count + PAR_PAGE - 1) / PAR_PAGE); Page = Math.Min(Page, nbp - 1);
            // passe 21 (pour 10 : états vides illustrés) : pictogramme, la raison, et l'action qui remplit la liste
            if (l.Count == 0) { var v = El(ec, "carte", "in-vide"); Composants.EtatVide(v, "train", T("u.ec.in.vide"), T("u.ec.in.vide.b"), () => { Filtre = "tout"; Page = 0; j.Afficher(this, false); }); }
            else
            {
                var g = El(ec, "in-mg");
                foreach (var (i, r) in l.Skip(Page * PAR_PAGE).Take(PAR_PAGE)) CarteMat(g, C, i, r);
            }
            if (nbp > 1)
            {
                var pg = El(ec, "ligne", "in-pag");
                var pr = B(pg, "‹", () => { Page--; j.Afficher(this, false); }, "in-pb"); pr.SetEnabled(Page > 0);
                for (int p = 0; p < nbp; p++) { int q = p; var b = B(pg, (p + 1).ToString(), () => { Page = q; j.Afficher(this, false); }, "in-pb"); if (p == Page) b.AddToClassList("on"); }
                var sv = B(pg, "›", () => { Page++; j.Afficher(this, false); }, "in-pb"); sv.SetEnabled(Page < nbp - 1);
            }
            var note = L(ec, T("u.mat.note", ("n", Pct(Carriere.CAMP_MAX))), "tiny", "in-note", "ec-aide-720");
            fil.tooltip = note.text; // passe 21 : en 1280×720, la note passe en infobulle des filtres
        }

        static VisualElement Image(string chemin, float w, float h)
        {
            var e = new VisualElement();
            e.style.width = w; e.style.height = h;
            e.style.backgroundImage = Resources.Load<Texture2D>(chemin);
            e.pickingMode = PickingMode.Ignore;
            return e;
        }

        static VisualElement EtoilesRar(int r)
        {
            var e = El("in-et");
            for (int i = 0; i < 4; i++) { var s = L(e, "★", "in-st"); if (i <= r) s.AddToClassList("on"); }
            return e;
        }

        void CarteMat(VisualElement g, Carriere C, int i, int r)
        {
            var it = Carriere.CAMP[i]; int own = C.CampNiv(it.k); double prix = it.prix[r]; bool ok = (C.S.Budget ?? 0) >= prix;
            string etat = own == r ? "eq" : own > r ? "mieux" : ok ? "dispo" : "cher";
            var c = El(g, "carte", "in-m", "r" + r, etat);
            c.style.borderTopColor = RAR_C[r];
            // passe 21 (tout sans défilement à 1600×900, mise en page 1280×720 dédiée) : vignette plus basse, mêmes proportions (5:4),
            // pour que les deux rangées de matériel et la pagination tiennent au-dessus du pli
            bool cpt = Composants.Compact;
            var im = Image($"Basecamp/{it.k}-{RAR[r]}", cpt ? 95 : 125, cpt ? 76 : 100); im.style.alignSelf = Align.Center; c.Add(im);
            var et = EtoilesRar(r); c.Add(et);
            L(c, it.noms[r], "gras", "in-mn");
            var sub = El(c, "ligne", "in-sub");
            L(sub, T("u.mat.cat." + it.k), "tiny");
            var rt = L(sub, T("u.mat.rar." + r).ToUpperInvariant(), "tag", "in-rar"); rt.style.color = RAR_C[r];
            var pl = El(c, "ligne", "in-pl"); L(pl, T("u.mat.progression"), "mute", "petit"); Sp(pl); L(pl, "+" + Pct(it.bonus[r]) + " %", "gras", "good");
            var pied = El(c, "ligne", "in-pied");
            L(pied, Carriere.Keur(prix), "in-px");
            Sp(pied);
            if (etat == "eq") L(pied, T("u.mat.equipe"), "tag", "etat-good");
            else if (etat == "mieux") L(pied, T("u.mat.mieux"), "tiny");
            else
            {
                var b = B(pied, T("u.mat.acheter"), () => Confirmer(C, i, r), "in-buy");
                if (!ok) { b.AddToClassList("off"); b.tooltip = T("u.mat.manque", ("c", Carriere.Keur(prix - (C.S.Budget ?? 0))), ("n", it.noms[r])); }
            }
        }

        void Confirmer(Carriere C, int i, int r)
        {
            var j = Jeu.I; var it = Carriere.CAMP[i]; double prix = it.prix[r];
            if ((C.S.Budget ?? 0) < prix) { j.Toast(T("u.mat.manque", ("c", Carriere.Keur(prix - (C.S.Budget ?? 0))), ("n", it.noms[r]))); return; }
            int own = C.CampNiv(it.k);
            var box = Fenetre.Ouvrir(null, "in-box");
            var mo = El(box, "ligne", "in-mo"); mo.style.borderLeftColor = RAR_C[r];
            mo.Add(Image($"Basecamp/{it.k}-{RAR[r]}", 120, 96));
            var d = El(mo, "col"); d.style.flexGrow = 1; d.style.flexShrink = 1; d.style.marginLeft = 14;
            L(d, it.noms[r], "titre-2");
            L(d, T("u.mat.cat." + it.k) + " · " + T("u.mat.rar." + r), "tiny");
            d.Add(EtoilesRar(r));
            L(d, T("u.mat.progent") + " +" + Pct(it.bonus[r]) + " %" + (own >= 0 ? " · " + T("u.mat.remplace", ("n", it.noms[own]), ("p", Pct(it.bonus[own]))) : ""), "petit", "mute").style.marginTop = 8;
            Ligne(box, T("u.mat.prix"), Carriere.Keur(prix));
            Ligne(box, T("u.mat.apres"), Carriere.Keur((C.S.Budget ?? 0) - prix));
            var bs = El(box, "ligne", "in-act");
            B(bs, T("u.mat.annuler"), Fenetre.Fermer, "btn", "g");
            B(bs, T("u.mat.confirmer"), () => { Fenetre.Fermer(); Acheter(C, i, r); }, "in-buy").style.marginLeft = 10;
        }

        static void Ligne(VisualElement box, string n, string v)
        {
            var l = El(box, "ligne", "in-mol");
            L(l, n, "mute"); Sp(l); L(l, v, "gras");
        }

        void Acheter(Carriere C, int i, int r)
        {
            var j = Jeu.I; var it = Carriere.CAMP[i];
            var res = C.CampAcheter(it.k, r);
            if (!res.ok) { if (res.manque > 0) j.Toast(T("u.mat.manque", ("c", Carriere.Keur(res.manque)), ("n", it.noms[r]))); return; }
            gain = res.gain;
            j.Sauver(); j.Afficher(this, false);
            j.Toast(T("u.mat.installe", ("n", it.noms[r])));
        }

        /* ---------- Lieu de vie ---------- */
        /// <summary>Noms des quartiers sur la carte : position du texte dans le repère 1000 × 520 (BOOT_FOND du navigateur).</summary>
        static readonly (string k, int x, int y)[] QUARTIERS = { ("garage", 60, 500), ("appart", 230, 205), ("loft", 470, 500), ("villa", 870, 470), ("immeuble", 520, 52), ("stade", 200, 28) };

        void Lieux(VisualElement ec, Carriere C)
        {
            var on = C.BootOnCle();
            if (!Array.Exists(Carriere.BOOT, b => b.k == LieuSel)) LieuSel = on;
            var sel = Array.Find(Carriere.BOOT, b => b.k == LieuSel);
            var bk = El(ec, "ligne-haut", "bk");

            var carte = El(bk, "carte", "bk-carte");
            var plan = El(carte, "bk-plan");
            plan.style.backgroundImage = Resources.Load<Texture2D>("Lieux/carte");
            // la carte garde ses proportions (1000 × 520) quelle que soit la largeur de la fenêtre
            plan.RegisterCallback<GeometryChangedEvent>(e => { float h = Mathf.Round(e.newRect.width * .52f); if (Mathf.Abs(plan.resolvedStyle.height - h) > 1) plan.style.height = h; });
            foreach (var (k, x, y) in QUARTIERS)
            {
                var q = L(plan, T("u.lieu." + k + ".q").ToUpperInvariant(), "bk-q");
                q.style.left = Length.Percent(x / 10f); q.style.top = Length.Percent((y - 14) / 5.2f);
            }
            foreach (var b in Carriere.BOOT)
            {
                var k = b.k; bool own = C.BootOwn(k), act = k == on;
                var l = B(plan, "", () => { LieuSel = k; Jeu.I.Afficher(this, false); }, "bk-l");
                if (act) l.AddToClassList("act"); if (k == LieuSel) l.AddToClassList("sel"); if (own) l.AddToClassList("own");
                l.style.left = Length.Percent(b.x / 10f); l.style.top = Length.Percent(b.y / 5.2f);
                El(l, "bk-halo");
                var img = Image("Lieux/" + k, 120, 100); img.AddToClassList("bk-img"); l.Add(img);
                var tag = El(l, "bk-tag");
                L(tag, T("u.lieu." + k + ".n"), "bk-n");
                L(tag, act ? T("u.lieu.votre") : k == "garage" ? T("u.lieu.gratuit") : own ? T("u.lieu.achete") : Carriere.Keur(b.prix), "bk-s");
            }

            var cur = Array.Find(Carriere.BOOT, b => b.k == on);
            var p = El(bk, "carte", "bk-p");
            L(p, T("u.lieu." + sel.k + ".q").ToUpperInvariant(), "b-surtitre");
            L(p, T("u.lieu." + sel.k + ".n"), "titre-2");
            var ill = El(p, "bk-ill"); ill.Add(Image("Lieux/" + sel.k, 220, 183));
            L(p, T("u.lieu." + sel.k + ".d"), "petit", "mute");
            var st = El(p, "bk-st");
            L(st, T("u.lieu.recup"), "tiny");
            var sv = El(st, "ligne"); sv.style.alignItems = Align.FlexEnd;
            L(sv, "+" + sel.recup + " %", "bk-v", "good");
            if (sel.recup != cur.recup) L(sv, (sel.recup > cur.recup ? "▲ " : "▼ ") + Math.Abs(sel.recup - cur.recup), "gras", sel.recup > cur.recup ? "good" : "bad").style.marginLeft = 6;
            int perte = (int)Kickdrive.Coeur.Commun.Outils.RoundJs(Carriere.TRN_FAT * (1 - sel.recup / 100.0));
            var fr = El(p, "bk-fr");
            L(fr, T("u.lieu.frais"), "tiny");
            var fl = El(fr, "ligne"); fl.style.alignItems = Align.Center;
            var bar = new Barre(perte * 100.0 / Carriere.TRN_FAT, Regie.Moyen); bar.style.flexGrow = 1; fl.Add(bar);
            L(fl, "−" + perte, "gras").style.marginLeft = 10;
            L(fr, T("u.lieu.aulieu", ("n", Carriere.TRN_FAT)), "tiny");
            st.style.whiteSpace = WhiteSpace.Normal;
            var bl = El(p, "ligne"); bl.style.marginTop = 14;
            if (sel.k == on) L(bl, T("u.lieu.actuel"), "tag", "etat-good");
            else if (C.BootOwn(sel.k)) B(bl, T("u.lieu.installer"), () => Aller(C, sel.k), "in-buy");
            else
            {
                var b = B(bl, T("u.lieu.demenager", ("c", Carriere.Keur(sel.prix))), () => Aller(C, sel.k), "in-buy");
                if ((C.S.Budget ?? 0) < sel.prix) { b.AddToClassList("off"); b.tooltip = T("u.lieu.manque", ("c", Carriere.Keur(sel.prix - (C.S.Budget ?? 0))), ("n", T("u.lieu." + sel.k + ".n"))); }
            }
            var note = L(p, T("u.lieu.note"), "tiny"); note.style.marginTop = 10; note.style.whiteSpace = WhiteSpace.Normal;
        }

        void Aller(Carriere C, string k)
        {
            var j = Jeu.I; var b = Array.Find(Carriere.BOOT, x => x.k == k); string n = T("u.lieu." + k + ".n");
            if (!C.BootOwn(k))
            {
                if ((C.S.Budget ?? 0) < b.prix) { j.Toast(T("u.lieu.manque", ("c", Carriere.Keur(b.prix - (C.S.Budget ?? 0))), ("n", n))); return; }
                var box = Fenetre.Ouvrir(null, "in-box");
                var mo = El(box, "ligne", "in-mo"); mo.style.borderLeftColor = (Color)new Color32(0x3d, 0xf5, 0xff, 0xff);
                mo.Add(Image("Lieux/" + k, 120, 100));
                var d = El(mo, "col"); d.style.flexGrow = 1; d.style.flexShrink = 1; d.style.marginLeft = 14;
                L(d, T("u.lieu.titre", ("n", n)), "titre-2");
                L(d, T("u.lieu." + k + ".q"), "tiny");
                L(d, T("u.lieu.recup") + " +" + b.recup + " %", "petit", "mute").style.marginTop = 8;
                Ligne(box, T("u.mat.prix"), Carriere.Keur(b.prix));
                Ligne(box, T("u.mat.apres"), Carriere.Keur((C.S.Budget ?? 0) - b.prix));
                var bs = El(box, "ligne", "in-act");
                B(bs, T("u.mat.annuler"), Fenetre.Fermer, "btn", "g");
                B(bs, T("u.lieu.confirmer"), () => { Fenetre.Fermer(); Fait(C, k); }, "in-buy").style.marginLeft = 10;
                return;
            }
            Fait(C, k);
        }

        void Fait(Carriere C, string k)
        {
            var j = Jeu.I; string n = T("u.lieu." + k + ".n");
            var r = C.BootAller(k);
            if (!r.ok) { if (r.manque > 0) j.Toast(T("u.lieu.manque", ("c", Carriere.Keur(r.manque)), ("n", n))); return; }
            j.Sauver(); j.Afficher(this, false);
            j.Toast(r.achat ? T("u.lieu.bienvenue", ("n", n)) : T("u.lieu.retour", ("n", n)));
        }
    }
}
