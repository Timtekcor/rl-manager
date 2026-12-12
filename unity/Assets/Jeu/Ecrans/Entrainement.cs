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
    /// Entraînement (js/ecrans/equipe.js, vTrain) : planning de la semaine jour par jour, préréglages, focus de chaque joueur,
    /// fatigue prévue, améliorations payantes, charge de la semaine et impact du staff.
    /// L'entraînement ciblé de 24 h en temps réel arrivera avec la fiche joueur.
    /// </summary>
    public sealed class Entrainement : Ecran
    {
        static readonly string[] ORDRE = { "meca", "scrim", "vod", "ranked", "repos", "stream" };
        static readonly Dictionary<string, Color> ACTC = new Dictionary<string, Color>
        {
            ["meca"] = new Color32(0x2f, 0x80, 0xff, 0xff), ["scrim"] = new Color32(0xff, 0x8a, 0x1f, 0xff), ["vod"] = new Color32(0xb0, 0x7c, 0xff, 0xff),
            ["ranked"] = new Color32(0x2f, 0xd1, 0xc5, 0xff), ["repos"] = new Color32(0x2f, 0xd1, 0x7c, 0xff), ["stream"] = new Color32(0xff, 0x4d, 0x9a, 0xff),
        };
        /// <summary>Noms des attributs (ATTR), traduits (u.attr.*).</summary>
        static string[] NOMS_ATTR => Attr.Cles.Select(k => T("u.attr." + k)).ToArray();
        static (string k, string n)[] GRP => new[] { "m", "j", "x" }.Select(g => (g, T("u.grp." + g))).ToArray();

        public override VisualElement Construire()
        {
            var j = Jeu.I; var C = j.C; var S = C.S; var u = C.U();
            var racine = El("col", "bureau", "eb-trn");
            Regie.Entete(racine, C, u, "train");
            var ec = new ScrollView { verticalScrollerVisibility = ScrollerVisibility.Hidden, horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            ec.AddToClassList("ecran"); ec.AddToClassList("eb-defile"); racine.Add(ec);

            // passe 21 (jury 20) : héros en tête : la fraîcheur moyenne prévue de l'effectif en fin de semaine (même calcul que la
            // colonne Fraîcheur), l'écart avec aujourd'hui, sa jauge ; la légende des apports reste sous le titre, les préréglages à droite
            var ro = u.Roster.Select(C.Pl).Where(x => x != null).ToList();
            double frAuj = ro.Count > 0 ? ro.Average(x => 100 - x.Fat) : 0, frFin = ro.Count > 0 ? ro.Average(x => 100 - FatPrevue(C, x)) : 0;
            var hr = Eb.Heros(ec, u, T("onglet.train"), T("trn.d"), "trn-fr", Math.Round(frFin), null, "%", T("u.eb.h.trn"));
            if (ro.Count > 0)
            {
                double dl = Math.Round(frFin) - Math.Round(frAuj);
                Composants.Delta(hr.Contexte, dl, Composants.Tab((dl > 0 ? "+" : dl < 0 ? "−" : "±") + Math.Abs(dl)) + " " + T("u.eb.h.trn.auj"));
                hr.Contexte.tooltip = T("u.eb.h.trn.d", ("a", Math.Round(frAuj)), ("b", Math.Round(frFin)));
            }
            var jz = Eb.Jauge(hr.Visuel, frFin, 100, frFin >= 70 ? Regie.Bon : frFin >= 45 ? Regie.Moyen : Regie.Mauvais); jz.AddToClassList("eb-heros-jauge");
            // jury 10 : l'« Impact du staff » passait sous le pli : la légende des apports rejoint la ligne du sous-titre
            var sl = El(hr.Id, "ligne", "eb-trn-sl");
            Legende(sl);
            var ph = hr.Actions;
            // jury 5 (D8) : « Équilibré » en orange plein ressemblait au bouton principal : un segment, l'option active en relief
            var pre = El(ph, "seg", "eb-trn-pre"); pre.style.alignSelf = Align.Center;
            int ip = 0; bool aucun = true;
            foreach (var k in Carriere.PRESET.Keys)
            {
                var kk = k;
                var b = B(pre, T("u.preset." + ip++), () => { S.Plan = Carriere.PRESET[kk].ToList(); Recharger(); }, "seg-b");
                if (S.Plan.SequenceEqual(Carriere.PRESET[k])) { b.AddToClassList("on"); aucun = false; }
            }
            if (aucun) L(ph, T("u.eb.trn.perso"), "tag", "eb-trn-perso").style.alignSelf = Align.Center;
            hr.Fin();

            Planning(ec, S);

            // jury 7 : 180 px de vide sous le tableau et carte Budget redondante avec l'en-tête : le staff passe sous le tableau
            // (en une rangée), le prochain palier dans le pied du tableau ; la charge occupe toute la hauteur de la colonne
            var bas = El(ec, "ligne", "eb-trn-bas"); // marge haute : EcransB.uss (12 px en compact)
            var g = El(bas, "col", "tr-g");
            Joueurs(g, C, u);
            Staff(g, C);
            var d = El(bas, "col", "tr-d");
            Charge(d, C, u);
            Regie.Cascade(racine); Eb.EtatFinal(racine);
            return racine;
        }

        static void Recharger() { Jeu.I.Sauver(); Jeu.I.Afficher(new Entrainement(), false); }

        /* ---------- planning de la semaine ---------- */
        /// <summary>Couleurs des trois apports (mécanique, jeu, mental), les mêmes que les stats de la fiche.</summary>
        static readonly Color[] APC = { new Color32(0x2f, 0x80, 0xff, 0xff), new Color32(0xff, 0x8a, 0x1f, 0xff), new Color32(0xb0, 0x7c, 0xff, 0xff) };

        static void Planning(VisualElement ec, Partie S)
        {
            // jury 5 : 21 mini-barres M/J/X sans unité : une seule barre empilée par jour, et la légende une fois (Legende)
            string[] noms = { T("u.grp.m"), T("u.grp.j"), T("u.grp.x") };
            double max = Carriere.ACT.Values.Max(a => a.M + a.J + a.X); if (max <= 0) max = 1;
            var jours = El(ec, "tr-jours");
            for (int i = 0; i < S.Plan.Count; i++)
            {
                int ii = i; var a = S.Plan[i]; var act = Carriere.ACT[a]; var col = ACTC[a];
                var c = El(jours, "carte", "tr-jour", "eb-jour");
                c.style.borderTopColor = col;
                // jury 10 : la fatigue du jour monte sur la ligne du jour (carte plus basse, le staff remonte au-dessus du pli)
                var hj = El(c, "ligne", "eb-jour-h");
                L(hj, T("u.jour." + i).ToUpperInvariant(), "t-surtitre").style.color = col;
                Sp(hj);
                var f = L(hj, (act.F > 0 ? "▲ +" : act.F < 0 ? "▼ −" : "= ") + Math.Abs(act.F), "t-legende", "t-num", "eb-jour-f");
                f.style.color = act.F > 0 ? Regie.Moyen : Regie.Bon;
                f.tooltip = (act.F > 0 ? "+" : act.F < 0 ? "−" : "") + Math.Abs(act.F) + " " + T("msg.cat.fatigue").ToLowerInvariant();
                var h = El(c, "ligne"); h.style.marginTop = 4;
                B(h, "‹", () => Changer(S, ii, -1), "tr-fl").tooltip = T("u.eb.trn.prec");
                // jury 6 : « VOD rev… » : un nom court quand le nom complet ne tient pas (le nom complet en infobulle)
                var n = L(h, Langue.Existe("u.eb.trn.court." + a) ? T("u.eb.trn.court." + a) : T("u.act." + a), "tr-act"); n.style.flexGrow = 1; Composants.Ellipse(n);
                n.tooltip = Langue.Existe("u.eb.trn.court." + a) ? null : T("u.act." + a);
                B(h, "›", () => Changer(S, ii, 1), "tr-fl").tooltip = T("u.eb.trn.suiv");
                // jury 10 : « Méca » puis « Méca ++ » (redit) : ce que la journée apporte, en mots
                L(c, Langue.Existe("u.eb.trn.gain." + a) ? T("u.eb.trn.gain." + a) : T(a == "repos" ? "trn.e.repos" : a == "stream" ? "trn.e.stream" : act.M >= act.J ? "trn.e.meca" : "trn.e.jeu"), "t-legende", "eb-jour-g");
                var em = Eb.Empilee(c, new[] { (act.M, APC[0], noms[0]), (act.J, APC[1], noms[1]), (act.X, APC[2], noms[2]) }, max); em.style.marginTop = 10;
                // jury 7 : Stream et Repos n'apportent aucun attribut : pas de barre grise vide (la place reste, les cartes restent alignées)
                // jury 11 : le bas des cartes SAM et DIM restait vide : la piste grise reste, marquée « aucun apport » (infobulle)
                if (act.M + act.J + act.X <= 0) em.AddToClassList("eb-empile-vide");
            }
        }

        /// <summary>Légende des apports (mécanique, jeu, mental), une fois pour les 7 cartes du planning.</summary>
        static void Legende(VisualElement parent)
        {
            var leg = El(parent, "ligne", "eb-trn-leg");
            L(leg, T("u.eb.trn.apports"), "t-surtitre");
            string[] noms = { T("u.grp.m"), T("u.grp.j"), T("u.grp.x") };
            for (int i = 0; i < 3; i++) { var pc = El(leg, "eb-leg-c"); pc.style.backgroundColor = APC[i]; L(leg, noms[i], "t-legende").style.marginRight = 16; }
        }

        static void Changer(Partie S, int i, int d)
        {
            int k = Array.IndexOf(ORDRE, S.Plan[i]);
            S.Plan[i] = ORDRE[(k + d + ORDRE.Length) % ORDRE.Length];
            Recharger();
        }

        /* ---------- objectifs individuels ---------- */
        static void Joueurs(VisualElement col, Carriere C, Equipe u)
        {
            var S = C.S;
            var c = El(col, "carte");
            Regie.Titre(c, T("trn.obj"));
            var tete = El(c, "tr-ligne", "tr-tete");
            // passe 22 (jury 21, n° 2 : tableau coupé à droite à 720p, « Amél… ») : largeurs de colonnes en classes (eb-trn-c0 à c6,
            // EcransB.uss), resserrées en compact ; la colonne Amélioration y devient une icône (▲, nom en infobulle)
            int ci = 0;
            foreach (var t in new[] { T("trn.c.joueur"), T("trn.c.focus"), T("bur.fraicheur"), T("bur.moral"), T("trn.c.note"), T("onglet.train"), T("bur.amelioration") })
            {
                var l = L(tete, t, "tiny", "eb-trn-c" + ci++);
                if (ci == 7) { l.AddToClassList("eb-trn-amel-t"); l.tooltip = t; var ic = L(tete, "▲", "tiny", "eb-trn-c6", "eb-trn-amel-i"); ic.tooltip = t; }
            }
            foreach (var id in Eb.Ordre(C, u)) // jury 10 : même ordre que le Garage et la Tactique
            {
                var p = C.Pl(id);
                // jury 6 : lignes de 80 px ramenées à 48 : nom et âge sur une ligne, fraîcheur en chiffre à côté de sa barre
                var l = El(c, "tr-ligne", "eb-trn-l");
                var n = El(l, "ligne", "eb-trn-c0");
                n.Add(new Portrait(p.Nom, u.Col[0], u.Col[1], 32, p.Id));
                var nn = El(n, "ligne", "eb-trn-nom"); nn.style.marginLeft = 10;
                Composants.Ellipse(L(nn, p.Nom, "gras")); L(nn, T("gar.ans", ("n", p.Age)), "t-legende", "eb-trn-age");
                n.tooltip = p.Nom + " · " + T("gar.ans", ("n", p.Age)); // à 720p l'âge passe en infobulle (USS)
                n.RegisterCallback<ClickEvent>(_ => { Garage.Sel = id; Regie.Ouvrir("squad"); });

                var choix = new List<string> { T("trn.aucun") }; var cles = new List<string> { "" };
                foreach (var (g, gn) in GRP) { choix.Add(T("trn.groupe", ("n", gn))); cles.Add(g); }
                for (int k = 0; k < Attr.Nombre; k++) { choix.Add($"{NOMS_ATTR[k]} ({Math.Round(p.A[k])})"); cles.Add(Attr.Cles[k]); }
                string cur = S.Focus.Contient(id) ? S.Focus[id] : "";
                var dd = new DropdownField(choix, Math.Max(0, cles.IndexOf(cur))); dd.AddToClassList("tr-focus"); dd.AddToClassList("eb-trn-c1");
                dd.RegisterValueChangedCallback(e =>
                {
                    var v = cles[choix.IndexOf(e.newValue)];
                    if (v == "") S.Focus.Retirer(id); else S.Focus[id] = v;
                    Jeu.I.Sauver();
                });
                l.Add(dd);

                var fr = El(l, "ligne", "eb-trn-fr", "eb-trn-c2");
                var fb = new Barre(100 - p.Fat); fb.style.flexGrow = 1; fr.Add(fb);
                L(fr, Composants.Tab(Math.Round(100 - p.Fat).ToString()), "t-num", "eb-trn-fv");
                double fp = FatPrevue(C, p);
                var pv = L(fr, "→" + Math.Round(100 - fp), "t-legende", "t-num", "eb-trn-fp");
                pv.style.color = fp >= 88 ? Regie.Mauvais : fp >= 75 ? Regie.Moyen : (Color)new Color32(0xa9, 0xb4, 0xc8, 0xff);
                pv.tooltip = T("trn.prevue") + (fp >= 88 ? " · burn-out" : "");
                // jury 11 : « 88 → 88 » malgré +17 de charge : la ligne dit le calcul (40 % de la charge, moins la récupération)
                fr.tooltip = T("u.eb.trn.fr.d2", ("a", Math.Round(100 - p.Fat)), ("b", Math.Round(100 - fp)), ("p", Signe(ChargePonderee(C, p))), ("r", RECUP));
                var mo = El(l, "ligne", "eb-trn-mo", "eb-trn-c3");
                var mv = L(mo, Composants.Tab(Math.Round(p.Mor).ToString()), "t-num", "eb-trn-fv"); mv.style.flexShrink = 1; mv.style.minWidth = 0; // passe 27 : le chiffre rétrécit, jamais le visage
                var hm = new Humeur(p.Mor, 16); hm.style.marginLeft = 6; hm.style.flexShrink = 0; mo.Add(hm); mo.tooltip = T(Personnalites.HumeurCle(p.Mor));
                var no = El(l, "ligne", "eb-trn-c4"); Composants.PastilleNote(no, MoteurMatch.Ovr(p, u.RoleDe(id))).tooltip = T("u.eb.note.regle");
                var tr = El(l, "ligne", "eb-trn-c5"); Cellule(tr, C, u, p);
                Amelioration(El(l, "ligne", "eb-trn-c6"), C, u, p);
            }
            // pied du tableau : le prochain palier (l'ancienne carte Budget répétait l'en-tête) et la règle de couleur des niveaux
            double up = u.Roster.Select(C.Pl).Where(x => x != null && !C.UpgAttente(x)).Select(x => C.UpgCost(x)).Where(x => x > 0).DefaultIfEmpty(0).Min();
            // jury 11 : la fraîcheur projetée ne bougeait pas « malgré +17 de fatigue » : la règle du passage de semaine est écrite
            var ro = u.Roster.Select(C.Pl).Where(x => x != null).ToList();
            if (ro.Count > 0)
            {
                // jury 12 : « +17 à 40 % (≈ +6) » ne tombait pas juste (17 × 0,4 = 6,8) et « récupération −6 » se confondait avec le
                // repos du dimanche (−16, déjà dans +17) : le calcul est écrit en entier, chaque chiffre est celui qu'on obtient
                double load = S.Plan.Sum(d => Carriere.ACT[d].F), coef = ro.Average(x => Modulation(C, x)), ev = Tournoi(C);
                coef = Math.Round(coef, 2); double pond = (load * coef + ev) * .4;
                // jury 13 : « calcul exact mais paragraphe dense » : le calcul devient une équation posée, chaque terme en colonne
                // (chiffre en haut, ce qu'il est en dessous) : chiffres sur une ligne, libellés sur la suivante ; la phrase en infobulle
                var eq = El(c, "ligne", "eb-trn-eq");
                eq.tooltip = T(ev > 0 ? "u.eb.trn.proj3.ev" : "u.eb.trn.proj3", ("c", Signe(load)), ("k", Dec2(coef)), ("e", ev), ("p", Signe1(pond)), ("r", RECUP), ("n", Signe1(pond - RECUP)));
                var et = El(eq, "col", "eb-trn-eq-t");
                L(et, T("u.eb.trn.eq.titre").ToUpperInvariant(), "t-surtitre");
                L(et, T("u.eb.trn.eq.d"), "t-legende", "eb-trn-eq-l");
                // passe 23 (jury 22, n° 8) : à 1280×720 chaque terme prend son libellé court (une ligne), le long en infobulle
                void Terme(string v, string cle, bool fort = false)
                {
                    var z = El(eq, "col", "eb-trn-eq-z"); if (fort) z.AddToClassList("eb-trn-eq-fort");
                    L(z, Composants.Tab(v), "t-num", "eb-trn-eq-v");
                    L(z, T(cle), "t-legende", "eb-trn-eq-l", "eb-trn-eq-ll");
                    L(z, T(cle + ".c"), "t-legende", "eb-trn-eq-lc");
                    z.tooltip = T(cle);
                }
                void Op(string o) => L(eq, o, "eb-trn-eq-o");
                Terme(Signe(load), "u.eb.trn.eq.charge");
                Op("×"); Terme(Dec2(coef), "u.eb.trn.eq.coef");
                if (ev > 0) { Op("+"); Terme("+" + ev, "u.eb.trn.eq.tournoi"); }
                Op("×"); Terme("40 %", "u.eb.trn.eq.part");
                Op("="); Terme(Signe1(pond), "u.eb.trn.eq.ajout");
                Op("−"); Terme(RECUP.ToString(), "u.eb.trn.eq.recup");
                Op("="); Terme(Signe1(pond - RECUP), "u.eb.trn.eq.nette", true);
            }
            var pied = El(c, "ligne", "eb-trn-pied");
            L(pied, up > 0 ? T("u.eb.trn.budget.n", ("c", Carriere.Keur(up)), ("n", Carriere.UPG_NOTE)) : T("trn.max"), "t-legende").tooltip = T("trn.budgetclub.d");
            Sp(pied);
            L(pied, T("u.eb.note.regle"), "t-legende", "eb-note-regle", "eb-trn-regle");
        }

        /* ---------- entraînement individuel (trnCell, trnModal, trnGo de js/ecrans/equipe.js ; règles dans le cœur, TrnStart et TrnFin) ---------- */
        /// <summary>trnReste : « 23 h 05 » ou « 12 min ».</summary>
        public static string Reste(Carriere C, (string k, double t) e)
        {
            int m = (int)Math.Max(0, Math.Ceiling(C.TrnReste(e) / 6e4));
            return m >= 60 ? $"{m / 60} h {m % 60:00}" : $"{m} min";
        }

        static void Cellule(VisualElement l, Carriere C, Equipe u, Joueur p)
        {
            var e = C.TrnOf(p);
            if (e != null)
            {
                var t = L(l, Composants.Tab(Typo(T("u.st3." + e.Value.k) + " · " + Reste(C, e.Value))), "tag"); // passe 32 : chiffres du badge en Barlow
                t.tooltip = T("trn.findans", ("t", Reste(C, e.Value))); return;
            }
            var b = Eb.Fixe(B(l, T("trn.entrainer"), () => Choisir(C, u, p), "btn", "g", "s", "trn-b"));
            if (p.Fat > Carriere.TRN_MAX) Eb.Off(b, T("trn.tropfatigue"));
        }

        /// <summary>trnModal : choix de la stat à travailler.</summary>
        internal static void Choisir(Carriere C, Equipe u, Joueur p)
        {
            var box = Fenetre.Ouvrir(null, "in-box");
            var h = El(box, "ligne");
            h.Add(new Portrait(p.Nom, u.Col[0], u.Col[1], 72, p.Id));
            var hn = El(h, "col"); hn.style.flexGrow = 1; hn.style.marginLeft = 14;
            L(hn, T("trn.cible"), "tiny"); L(hn, p.Nom, "titre-2");
            B(h, T("bur.fermer"), Fenetre.Fermer, "btn", "g", "s");
            var d = L(box, T("trn.modal.d", ("f", C.TrnFat()), ("a", Math.Round(100 - p.Fat)), ("g", Carriere.TRN_GAIN)), "mute");
            d.style.marginTop = 14; d.style.whiteSpace = WhiteSpace.Normal;
            var v = Carriere.Stats3(p, u.RoleDe(p.Id));
            var r = El(box, "ligne", "trn3");
            for (int i = 0; i < Carriere.STATS.Length; i++)
            {
                var k = Carriere.STATS[i].k;
                var b = B(r, "", () => Lancer(C, u, p, k), "btn", "g", "trnb");
                b.style.borderLeftColor = FicheJoueur.STATS[i].c;
                L(b, T("u.st3." + k), "gras"); L(b, $"{v[i]} → {Math.Min(99, v[i] + Carriere.TRN_GAIN)}", "gx-v");
            }
            NavManette.FocusDiffere(r.Q<Button>());
        }

        /// <summary>trnGo</summary>
        static void Lancer(Carriere C, Equipe u, Joueur p, string k)
        {
            var j = Jeu.I;
            if (p.Team != C.S.User) return;
            if (C.TrnOf(p) != null) { j.Toast(T("trn.deja", ("j", p.Nom))); return; }
            if (p.Fat > Carriere.TRN_MAX) { j.Toast(T("trn.fatigue", ("j", p.Nom))); return; }
            if (!C.TrnStart(p, k)) return;
            Fenetre.Fermer(); j.Sauver(); j.Afficher(new Entrainement(), false);
            j.Toast(T("trn.commence", ("j", p.Nom), ("n", T("u.st3." + k)), ("f", C.TrnFat())));
        }

        /// <summary>Fin des entraînements de plus de 24 h (render() de js/ecrans/base.js) : message, sauvegarde et toast. Appelé par l'en-tête de la Régie.</summary>
        public static void Finir(Carriere C)
        {
            var f = C.TrnFin();
            if (f.Count == 0) return;
            foreach (var (p, k) in f)
                C.NewsAdd(T("u.trn.fin.t", ("j", p.Nom)), T("u.trn.fin.d", ("j", p.Nom), ("n", T("u.st3." + k)), ("g", Carriere.TRN_GAIN)));
            Jeu.I.Sauver();
            Jeu.I.Toast(f.Count > 1 ? T("u.trn.fin.n", ("n", f.Count)) : T("u.trn.fin.1", ("j", f[0].p.Nom), ("n", T("u.st3." + f[0].k)), ("g", Carriere.TRN_GAIN)));
        }

        static void Amelioration(VisualElement e, Carriere C, Equipe u, Joueur p)
        {
            var S = C.S; int n = p.Upg ?? 0; double c = C.UpgCost(p);
            // jury 5 : 5 tirets gris illisibles : une barre de progression vers le dernier palier, avec « 2/5 »
            Eb.Progression(e, n, Carriere.UPG_COST.Length, T("trn.palier", ("n", n), ("m", Carriere.UPG_COST.Length))).AddToClassList("eb-trn-prog");
            e.tooltip = T("bur.amelioration") + " · " + T("trn.palier", ("n", n), ("m", Carriere.UPG_COST.Length));
            if (c == 0) { L(e, T("trn.max"), "tag").style.marginLeft = 8; return; }
            if (C.UpgAttente(p)) { var t = L(e, Composants.Tab(Typo(T("sai.saison", ("n", S.Season + 1)))), "tag"); t.style.marginLeft = 8; t.tooltip = T("trn.unpalier"); return; }
            bool ok = (S.Budget ?? 0) >= c;
            var b = B(e, Carriere.Keur(c), () =>
            {
                int o = MoteurMatch.Ovr(p, u.RoleDe(p.Id));
                if (!C.AcheterAmelioration(p, u.RoleDe(p.Id))) { Jeu.I.Toast(T("u.gar.upg.budget", ("c", Carriere.Keur(c)))); return; }
                Recharger();
                Jeu.I.Toast(T("u.gar.upg.ok", ("j", p.Nom), ("a", o), ("b", MoteurMatch.Ovr(p, u.RoleDe(p.Id))), ("n", p.Upg ?? 0), ("m", Carriere.UPG_COST.Length)));
            }, "btn", "s", "g");
            b.style.marginLeft = 8; Eb.Fixe(b);
            if (ok) b.tooltip = T("trn.note", ("n", Carriere.UPG_NOTE)) + " · " + Carriere.Eur(c);
            else Eb.Off(b, T("u.eb.manque", ("c", Carriere.Keur(c - (S.Budget ?? 0)))));
        }

        /// <summary>fatPrevue : fatigue après la semaine, même calcul que weekly().</summary>
        static double FatPrevue(Carriere C, Joueur p) => Outils.Clamp(p.Fat + ChargePonderee(C, p) - RECUP, 0, 100);

        /// <summary>
        /// Même calcul que le passage de semaine du Cœur (Carriere.Weekly) : la charge du planning, modulée par l'endurance et le
        /// psychologue (+6 une semaine de tournoi), compte à 40 % ; la semaine reprend ensuite <see cref="RECUP"/> points de fatigue.
        /// </summary>
        static double ChargePonderee(Carriere C, Joueur p)
        {
            var S = C.S; double f = 0; foreach (var d in S.Plan) f += Carriere.ACT[d].F;
            f = f * Modulation(C, p) + Tournoi(C);
            return f * .4;
        }
        /// <summary>Coefficient d'endurance et de psychologue appliqué à la charge (Carriere.Weekly).</summary>
        static double Modulation(Carriere C, Joueur p) => (1.25 - p.A[Attr.End] / 20 * .5) * (1.1 - C.SkillOf("psy") / 20.0 * .3);
        /// <summary>Charge ajoutée une semaine de tournoi (+6), sinon 0.</summary>
        static double Tournoi(Carriere C) => Carriere.Wk(Math.Min(C.S.Week, Carriere.CAL.Length - 1)).Ev != null ? 6 : 0;
        static string Dec2(double v) { var s = v.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture); return Langue.Code == "fr" ? s.Replace('.', ',') : s; }
        /// <summary>« +6,3 », « −0,5 », « ±0 » : une décimale, pour que le calcul écrit tombe juste.</summary>
        static string Signe1(double v) { var r = Math.Round(v, 1); var s = Math.Abs(r).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture); if (Langue.Code == "fr") s = s.Replace('.', ','); return (r > 0 ? "+" : r < 0 ? "−" : "±") + s; }
        const double RECUP = 6;

        /// <summary>« +1 », « −2 », « ±0 » (fatigue nette de la semaine).</summary>
        static string Signe(double v) { var r = Math.Round(v); return (r > 0 ? "+" : r < 0 ? "−" : "±") + Math.Abs(r); }

        /* ---------- charge, budget, staff ---------- */
        static void Charge(VisualElement col, Carriere C, Equipe u)
        {
            var S = C.S;
            double load = S.Plan.Sum(d => Carriere.ACT[d].F);
            var c = El(col, "carte");
            Regie.Titre(c, T("trn.charge"));
            var hv = El(c, "ligne"); hv.style.alignItems = Align.FlexEnd;
            var v = L(hv, T(load > 30 ? "trn.ch.haute" : load > 12 ? "trn.ch.moy" : "trn.ch.legere"), "t-ecran");
            var colr = load > 30 ? Regie.Mauvais : load > 12 ? Regie.Moyen : Regie.Bon;
            v.style.color = colr;
            // jury 11 : « +17 fatigue » se lisait comme 17 points de fraîcheur perdus : c'est la charge, la fatigue nette est à côté
            var ro = u.Roster.Select(C.Pl).Where(x => x != null).ToList();
            var ch = L(hv, Composants.Tab((load >= 0 ? "+" : "−") + Math.Abs(load)) + " " + T("u.eb.trn.decharge") + (ro.Count > 0 ? " · " + T("u.eb.trn.nette", ("n", Signe1((load * Math.Round(ro.Average(x => Modulation(C, x)), 2) + Tournoi(C)) * .4 - RECUP))) : ""), "t-legende", "t-num");
            ch.style.marginLeft = 12; ch.style.flexShrink = 1; ch.style.whiteSpace = WhiteSpace.Normal;
            // jury 5 : la charge redevient une jauge, avec le repère du seuil où elle devient « haute »
            Eb.Jauge(c, load + 20, 70, colr, 30 + 20, T("u.eb.trn.seuil"));
            var gr = El(c, "ligne", "eb-jauge-g"); L(gr, T("trn.ch.legere"), "t-legende"); Sp(gr); L(gr, T("trn.ch.haute"), "t-legende");
            var al = u.Roster.Select(C.Pl).Where(p => FatPrevue(C, p) >= 88).ToList();
            if (al.Count > 0) { var a = L(c, "! " + T(al.Count > 1 ? "trn.burnout.n" : "trn.burnout.1", ("j", string.Join(", ", al.Select(p => p.Nom)))), "t-legende", "bad"); a.style.marginTop = 8; a.style.whiteSpace = WhiteSpace.Normal; }
            // jury 8 : 200 px de vide sous le texte : la fatigue ajoutée (▲) ou reprise (▼) jour par jour, autour d'un axe zéro
            Composants.Section(c, T("u.eb.trn.parjour")).style.marginTop = 16;
            // jury 12 : barres de 6 à 15 px (une moitié haute et une moitié basse de même taille pour un seul jour négatif) :
            // une seule échelle en px par point, la moitié basse n'a que la place du jour le plus reposant
            double pmax = Math.Max(0, S.Plan.Max(a => Carriere.ACT[a].F)), nmax = Math.Max(0, -S.Plan.Min(a => Carriere.ACT[a].F));
            float ech = (float)Math.Min(6, 100 / Math.Max(1, pmax + nmax));
            var gj = El(c, "ligne", "eb-trn-gj");
            for (int i = 0; i < S.Plan.Count; i++)
            {
                double f = Carriere.ACT[S.Plan[i]].F;
                var k = El(gj, "col", "eb-trn-gj-c");
                L(k, f == 0 ? "=" : (f > 0 ? "+" : "−") + Math.Abs(f), "t-legende", "t-num", "eb-trn-gj-v").style.color = f > 0 ? Regie.Moyen : f < 0 ? Regie.Bon : (Color)new Color32(0xa9, 0xb4, 0xc8, 0xff);
                var haut = El(k, "eb-trn-gj-h"); var bas = El(k, "eb-trn-gj-b");
                haut.style.height = (float)pmax * ech; bas.style.height = (float)nmax * ech;
                var barre = El(f >= 0 ? haut : bas, "eb-trn-gj-i");
                barre.style.height = f == 0 ? 0 : Math.Max(3, (float)Math.Abs(f) * ech); barre.style.backgroundColor = f > 0 ? Regie.Moyen : Regie.Bon;
                var jn = T("u.jour." + i);
                L(k, jn.Length > 3 ? jn.Substring(0, 3).ToUpperInvariant() : jn.ToUpperInvariant(), "t-legende", "eb-trn-gj-j");
                k.tooltip = (Langue.Existe("u.eb.trn.court." + S.Plan[i]) ? T("u.eb.trn.court." + S.Plan[i]) : T("u.act." + S.Plan[i])) + " · " + (f > 0 ? "+" : f < 0 ? "−" : "") + Math.Abs(f) + " " + T("msg.cat.fatigue").ToLowerInvariant();
            }
            // jury 9 : « Vidéo » comme la carte du jour (plus « VOD review »)
            var lg = L(c, T("u.eb.trn.legende"), "t-legende", "eb-trn-chleg"); lg.style.marginTop = 12; lg.style.whiteSpace = WhiteSpace.Normal;
            gj.tooltip = T("u.eb.trn.legende"); // à 720p la légende passe en infobulle du graphe (USS)

        }

        /// <summary>Impact du staff, en une rangée de 4 sous le tableau (jury 7).</summary>
        static void Staff(VisualElement col, Carriere C)
        {
            var c = El(col, "carte", "eb-trn-staff"); // marge haute : EcransB.uss
            var t = Regie.Titre(c, T("trn.staff"));
            B(t, T("onglet.staff") + " →", () => Regie.Ouvrir("staff"), "lien", "ds-section-a");
            var r4 = El(c, "ligne", "eb-trn-st");
            foreach (var r in new[] { "coach", "assistant", "analyst", "psy" })
            {
                var e = El(r4, "col", "eb-trn-st-e");
                var h = El(e, "ligne"); h.style.alignItems = Align.Center;
                Composants.Ellipse(L(h, Regie.Staff(r), "t-legende", "t-fort")).style.flexShrink = 1;
                Sp(h);
                // jury 8 : un poste vacant n'est plus noté « 4/20 » (valeur par défaut des calculs) : « vacant » en gris, barre vide,
                // et un lien Embaucher qui ouvre le marché du staff sur ce poste
                if (C.StaffOf(r) == null)
                {
                    var vl = L(h, T("u.eb.trn.vacant"), "t-legende", "eb-trn-st-vac"); vl.tooltip = T("u.eb.trn.vacant.d");
                    El(e, "eb-trn-st-b").Add(new Barre(0, Dessin.Bleu));
                    var rr = r;
                    var lb = B(e, T("stf.embaucher") + " →", () => { Encadrement.Vue = "marche"; Encadrement.Filtre = rr; Encadrement.Sel = null; Regie.Ouvrir("staff"); }, "lien", "eb-trn-st-emb");
                    lb.tooltip = Eb.ImpStaff(r);
                    continue;
                }
                L(h, Composants.Tab(C.SkillOf(r) + "/20"), "t-num", "eb-trn-st-v");
                El(e, "eb-trn-st-b").Add(new Barre(C.SkillOf(r) * 5, Dessin.Bleu));
                Composants.Ellipse(L(e, Eb.ImpStaff(r), "t-legende", "eb-trn-st-imp"));
                e.tooltip = Regie.Staff(r) + " · " + C.SkillOf(r) + "/20 · " + Eb.ImpStaff(r);
            }
        }
    }
}
