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
    /// Onglet Saison › Histoire (P21, #427, docs/GDD.md § 21) : records (joueurs, monde, votre club, vous), Hall of Fame et hommages aux
    /// retraités, archives saison par saison, légendes du club (maillots retirés) et anciens joueurs devenus staff.
    /// </summary>
    public sealed class HistoireEcran : Ecran
    {
        /// <summary>Vue : records, hof, archives, club ; catégorie de records ; saison d'archive choisie (0 = la plus récente).</summary>
        public static string Vue = "records", Cat = "joueur";
        public static int Saison;

        public override VisualElement Construire()
        {
            var j = Jeu.I; var C = j.C; var u = C.U();
            var racine = El("col", "bureau", "aere", "hi-ecran"); // 5e vérification : écran dense, aéré (Theme/Interface.uss)
            Regie.Entete(racine, C, u, "hist");
            var ec = new ScrollView { verticalScrollerVisibility = ScrollerVisibility.Hidden, horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            ec.AddToClassList("ecran"); racine.Add(ec);
            // jury 7 (n° 101) : plus trois niveaux de navigation empilés : les catégories de records (avec leur nombre) et les autres
            // vues tiennent dans UN seul sélecteur à droite du titre
            var vues = new List<(string k, string nom)>();
            foreach (var k in Carriere.CATEGORIES_RECORDS)
            {
                int nb = C.Records(k).Count;
                vues.Add(("rec:" + k, T("leg.cat." + k) + (nb > 0 ? "  " + nb : "")));
            }
            vues.Add(("hof", T("leg.hof"))); vues.Add(("archives", T("leg.archives"))); vues.Add(("club", T("leg.club")));
            LotC.Tete(ec, T("leg.titre"), T("u.hi.d"), vues, Vue == "records" ? "rec:" + Cat : Vue,
                v => { if (v.StartsWith("rec:")) { Vue = "records"; Cat = v.Substring(4); } else Vue = v; Rafraichir(); });
            Heros(ec, C);
            if (Vue == "hof") Hof(ec, C);
            else if (Vue == "archives") Archives(ec, C);
            else if (Vue == "club") Club(ec, C, u);
            else Records(ec, C);
            Regie.Cascade(racine);
            Composants.Cascade(racine.Query(className: "ea-frise-l").ToList()); // passe 21 : la frise des records entre en cascade
            LotC.FocusEcran(this, racine);
            return racine;
        }

        /// <summary>
        /// Passe 21 (objectif 10 : un héros en tête de chaque écran de gestion) : records du monde tenus par votre club (joueurs ou
        /// club, catégories joueur, monde et manager) en grand chiffre, sur le total établi, et les records internes du club. Lecture seule.
        /// </summary>
        static void Heros(VisualElement ec, Carriere C)
        {
            var S = C.S; int tot = 0, nous = 0;
            foreach (var k in Carriere.CATEGORIES_RECORDS)
            {
                if (k == "club") continue;
                foreach (var r in C.Records(k)) { tot++; if (r.Club == S.User || r.Portee == S.User) nous++; }
            }
            int club = C.Records("club").Count;
            string ctx = tot == 0 ? T("u.ea.hi.heros.vide") : T("u.ea.hi.heros.c", ("t", tot), ("c", club));
            var h = Composants.Heros(ec, T("u.ea.hi.heros.s"), nous.ToString(), null, ctx, "hist", nombre: nous, cleCompteur: "ea-hi-heros",
                zero: nous == 0 ? Portee(C) : null, contexteCourt: tot == 0 ? T("u.ea.hi.heros.vide.c") : T("u.ea.hi.heros.c.c", ("t", tot)));
            h.AddToClassList("ea-hi-heros");
        }

        /// <summary>
        /// Passe 22 (jury 21 n° 5 : « 0 record du monde » en grand) : le record du monde (joueur) le plus à portée d'un joueur du club,
        /// d'après son carnet (scène internationale) : sa valeur en grand, le record en unité, la jauge de progression. Null s'il n'y en a
        /// pas (aucun record établi, aucun joueur) : le héros garde alors son zéro et sa phrase.
        /// </summary>
        static Composants.HerosZero Portee(Carriere C)
        {
            var S = C.S; var L = C.Legendes();
            var nos = S.Players.Valeurs().Where(p => p.Team == S.User).ToList();
            if (nos.Count == 0) return null;
            var mesures = new (string cle, Func<Carnet, Joueur, double> f)[]
            {
                ("j.buts_saison", (k, p) => k?.IG ?? 0), ("j.passes_saison", (k, p) => k?.IAs ?? 0), ("j.arrets_saison", (k, p) => k?.ISv ?? 0),
                ("j.mvp_saison", (k, p) => k?.IMvp ?? 0), ("j.buts_carriere", (k, p) => k?.IGc ?? 0),
                ("j.titres_carriere", (k, p) => (k?.Maj ?? 0) + (k?.Mon ?? 0)), ("j.note", (k, p) => MoteurMatch.Ovr(p)),
            };
            RecordLegende meilleur = null; Joueur qui = null; double val = 0, ratio = -1;
            foreach (var (cle, f) in mesures)
            {
                var r = L.Records.Ou(cle);
                if (r == null || r.Bas || r.Val <= 0 || r.Club == S.User) continue;
                foreach (var p in nos)
                {
                    double v = f(L.Carnets.Ou(p.Id), p), q = v / r.Val;
                    if (v > 0 && q < 1 && q > ratio) { ratio = q; meilleur = r; qui = p; val = v; }
                }
            }
            if (meilleur == null) return null;
            string nomRec = System.Text.RegularExpressions.Regex.Replace(Carriere.NomRecord(meilleur.Cle), @"\s*\([^)]*\)\s*$", "");
            return new Composants.HerosZero
            {
                Surtitre = T("u.ea.hi.zero.s"),
                Valeur = Langue.Nombre(val, 0),
                Unite = T("u.ea.hi.zero.u", ("r", Valeur(meilleur))),
                Contexte = T("u.ea.hi.zero.c", ("j", Nom(qui.Nom)), ("rec", nomRec), ("d", Nom(meilleur.Nom)), ("p", Mathf.RoundToInt((float)ratio * 100))),
                ContexteCourt = T("u.ea.hi.zero.cc", ("j", Nom(qui.Nom)), ("rec", nomRec)),
                Progression = ratio,
                Bulle = T("u.ea.hi.zero.b"),
            };
        }

        /* ---------- records ---------- */

        void Records(VisualElement ec, Carriere C)
        {
            var rx = El(ec, "ligne-haut", "lc-duo");
            var g = El(rx, "col", "lc-g");
            // passe interface 6 (jury 5 : 4 niveaux de navigation) : la catégorie n'est plus un 3e rang d'onglets mais un filtre en
            // pastilles, avec le nombre de records de chacune
            var c = El(g, "carte", "lc-carte");
            var recs = C.Records(Cat);
            if (recs.Count == 0) LotC.Vide(c, "comp", T("u.hi.rec.vide"), T("leg.vide"));
            else
            {
                // passe 27 (jury 26 : Histoire dense, peu de hiérarchie) : les colonnes sont nommées UNE fois en tête de la liste
                // (record, valeur, ancien record) ; chaque ligne ne répète plus « Ancien record » : la valeur reste le point fort
                var tete = El(c, "ligne", "hi-rec-tete");
                var c1 = L(tete, T("u.ea.hi.col.rec").ToUpperInvariant(), "t-etiq", "hi-rec-tete-1"); c1.style.flexBasis = Length.Percent(38);
                L(tete, T("u.ea.hi.col.val").ToUpperInvariant(), "t-etiq", "hi-rec-tete-2");
                L(tete, T("u.a13.hi.ancien").ToUpperInvariant(), "t-etiq", "hi-rec-tete-3");
            }
            foreach (var r in recs) Record(c, C, r);
            // ce que les records comptent (périmètre)
            // passe 26 (jury 25 : trop de texte d'aide) : la définition complète (5 lignes) passe en infobulle ; une ligne courte reste
            var def = L(g, T("u.ea.hi.rec.def.c"), "t-legende", "mute", "t-retour", "hi-def"); def.tooltip = T("u.hi.rec.def"); c.tooltip = T("u.hi.rec.def");
            // derniers records tombés : une frise par saison (jury 5 : la colonne répétait la liste de gauche), chaque record avec le visage
            // ou l'écusson de son détenteur et sa valeur en grand
            var d = LotC.Carte(rx, T("u.hi.recents"), null, "lc-d");
            var rc = C.RecordsRecents(6);
            if (rc.Count == 0) Composants.EtatVide(d, "hist", T("u.hi.recents.vide")).AddToClassList("ea-vide-court");
            var frise = El(d, "col", "ea-frise");
            foreach (var gs in rc.GroupBy(r => r.S))
            {
                var sh = El(frise, "ligne", "ea-frise-s");
                El(sh, "ea-frise-pt");
                L(sh, T("u.ea.hi.saison", ("s", gs.Key)).ToUpperInvariant(), "t-surtitre");
                foreach (var r in gs)
                {
                    var l = El(frise, "ligne", "ea-frise-l");
                    l.Add(Visage(C, r, 40));
                    var tx = El(l, "col"); tx.style.flexGrow = 1; tx.style.flexShrink = 1; tx.style.minWidth = 0; tx.style.marginLeft = 12;
                    // jury 6 : titres sur 2 lignes dans la colonne : le titre court (sans la précision entre parenthèses) sur une ligne,
                    // le titre complet en infobulle
                    string nomRec = Carriere.NomRecord(r.Cle);
                    // jury 7 (n° 99) : plus de titre tronqué (« … au Mon… ») : le titre court passe sur deux lignes s'il le faut
                    L(tx, System.Text.RegularExpressions.Regex.Replace(nomRec, @"\s*\([^)]*\)\s*$", ""), "t-legende", "t-retour").tooltip = nomRec;
                    var vl = El(tx, "ligne"); vl.style.alignItems = Align.FlexEnd;
                    L(vl, Composants.Tab(Valeur(r)), "t-titre", "ea-frise-v");
                    Composants.Ellipse(L(vl, Nom(r.Nom), "t-corps", "t-fort")).style.marginLeft = 8;
                }
            }
        }

        /// <summary>Pseudo affiché avec sa capitale (jury 9, n° 53 : « atowzz » seul en minuscule parmi les pseudos).</summary>
        static string Nom(string n) => string.IsNullOrEmpty(n) ? "—" : char.ToUpperInvariant(n[0]) + n.Substring(1);

        /// <summary>Visage du détenteur d'un record (joueur aux couleurs de son club), sinon l'écusson de son club, sinon un pictogramme.</summary>
        static VisualElement Visage(Carriere C, RecordLegende r, float t)
        {
            if (r.Pid != null)
            {
                var cl = C.Team(r.Club);
                var v = new Portrait(r.Nom, cl?.Col[0] ?? "#3b4659", cl?.Col[1] ?? "#8e9bb1", t, C.Pl(r.Pid) != null ? r.Pid : null);
                return r.Club != null && cl != null ? Medaillon.AvecClub(v, r.Club, t) : v;
            }
            if (r.Club != null && C.Team(r.Club) != null) return Medaillon.Club(r.Club, t);
            var e = El("ea-rec-ic"); e.style.width = t; e.style.height = t; e.Add(new Icone("comp", Mathf.Round(t * .5f)));
            return e;
        }

        /// <summary>Valeur d'un record ; les montants en k€ comme partout ailleurs (jury 8, n° 71 : « 382 500 € »).</summary>
        static string Valeur(RecordLegende r) => r != null && r.Unite == "eur" ? Carriere.Keur(r.Val) : Carriere.ValeurRecord(r);

        static void Record(VisualElement c, Carriere C, RecordLegende r)
        {
            var l = El(c, "ligne", "lc-record", "ds-pli"); // passe 13 : ligne entière au pli (Densite)
            l.Add(Visage(C, r, 44)); l[0].style.marginRight = 16;
            // jury 9 (n° 54) : 500 px vides entre le libellé et le chiffre : le texte prend ~55 % de la ligne, le chiffre suit dans sa
            // colonne (calée à gauche), l'état reste à droite
            // jury 11 (n° 42) : 200 px vides entre libellé et chiffre, et le 6e record sous le pli : texte sur 38 % de la ligne, deux
            // lignes au lieu de trois (« record établi » est déjà dit dans la colonne d'état ; l'ancien record suit le détenteur)
            var tx = El(l, "col"); tx.style.flexGrow = 0; tx.style.flexShrink = 1; tx.style.flexBasis = Length.Percent(38);
            L(tx, Carriere.NomRecord(r.Cle), "gras", "lc-wrap");
            // record d'un club (ou sans club) : le nom une seule fois, pas « Ember Collective (Ember Collective) »
            bool seul = r.NomClub == null || r.NomClub == r.Nom;
            string qui = seul ? T("u.hi.detenteur.seul", ("j", Nom(r.Nom)), ("s", r.S)) : T("leg.detenteur", ("j", Nom(r.Nom)), ("c", r.NomClub), ("s", r.S));
            L(tx, qui, "tiny", "lc-wrap");
            var vc = El(l, "col", "lc-record-vc", "ea-rec-vc");
            // passe 15 (jury 13, n° 14 : « record établi / battu 1 fois » collé au bord droit, loin du chiffre) : l'état suit la valeur,
            // sur sa ligne ; la colonne de droite disparaît (l'ancien record prend la place)
            var vl = El(vc, "ligne", "ea-rec-vl");
            L(vl, Valeur(r), "lc-record-v");
            if (r.S == C.S.Season) { l.AddToClassList("frais"); L(vl, T("u.hi.saison"), "tag", "on", "ea-rec-tag"); }
            L(vl, r.Battu > 0 ? T("u.hi.battu.n", ("n", r.Battu)) : T("u.ea.hi.jamais"), "t-legende", r.Battu > 0 ? "t-fort" : "mute", "ea-rec-battu");
            string gp = Carriere.MancheRecord(r);
            // jury 10 (n° 71) : « 144 buts » sans contexte : un record de carrière n'a pas de compte de manches (le cœur ne garde que
            // celles de la saison) ; on dit au moins ce qu'il cumule
            if (gp == "" && r.Cle != null && r.Cle.EndsWith("_carriere")) gp = T("u.ea.hi.cumul");
            if (gp != "") L(vc, gp, "tiny", "mute", "lc-record-gp");
            // passe 13 (jury 12, n° 44) : 300 px vides entre la valeur et l'état : l'ancien record a sa colonne (valeur et détenteur),
            // ou « premier record » quand il n'y en avait pas
            var ac = El(l, "col", "a13-rec-anc");
            ac.tooltip = T("u.a13.hi.ancien");
            if (r.PrecNom != null)
            {
                var al = El(ac, "ligne", "a13-rec-anc-l");
                L(al, Langue.Tx("leg.u." + r.Unite, ("v", r.Unite == "eur" ? Carriere.Keur(r.Prec) : r.Unite == "public" ? Carriere.Milliers((long)r.Prec) : LotC.Dec(r.Prec))), "t-corps", "t-fort");
                Composants.Ellipse(L(al, Nom(r.PrecNom), "t-legende", "a13-rec-anc-n"));
            }
            else L(ac, T("u.a13.hi.premier"), "t-corps", "mute");
        }

        /* ---------- Hall of Fame ---------- */

        void Hof(VisualElement ec, Carriere C)
        {
            var hof = C.HallOfFame();
            var tete = LotC.Carte(ec, T("leg.hof"), T("u.hi.hof.n", ("n", hof.Count)));
            L(tete, T("u.hi.hof.d", ("n", Carriere.SEUIL_HOF), ("m", Carriere.HOF_MAX_SAISON)), "petit", "mute");
            if (hof.Count == 0) LotC.Vide(tete, "comp", T("u.hi.hof.vide"), T("u.hi.hof.vide.d"));
            foreach (var g in hof.GroupBy(x => x.Retraite))
            {
                var p = C.Promotion(g.Key);
                var h = El(ec, "ligne", "lc-promo");
                L(h, T("leg.promotion", ("a", p.Annee)).ToUpperInvariant(), "b-surtitre").style.flexGrow = 1;
                int s = g.Key;
                B(h, T("u.hi.revoir"), () => Jeu.I.Afficher(new CeremonieHof(C.Promotion(s), () => new HistoireEcran(), true)), "btn", "g", "s");
                var gr = El(ec, "ligne-haut", "lc-hof");
                foreach (var l in g) CarteLegende(gr, C, l);
            }
            var rt = C.Retraites().Where(x => !x.Hof).Take(8).ToList();
            var hm = LotC.Carte(ec, T("u.hi.hommages"));
            if (rt.Count == 0) Composants.EtatVideLigne(hm, "hist", T("u.hi.hommages.vide")); // passe 21 : état vide illustré
            foreach (var l in rt) Hommage(hm, C, l);
        }

        /// <summary>Carte d'une légende : visage, note de carrière et ses cinq parts, palmarès, citation.</summary>
        public static void CarteLegende(VisualElement parent, Carriere C, Legende l)
        {
            var t = C.Team(l.ClubPrincipal ?? l.Club);
            var c = El(parent, "carte", "lc-leg");
            var h = El(c, "ligne");
            h.Add(new Portrait(l.Nom, t?.Col[0] ?? "#3b4659", t?.Col[1] ?? "#8e9bb1", 58, l.Pid));
            var tx = El(h, "col"); tx.style.marginLeft = 12; tx.style.flexGrow = 1; tx.style.flexShrink = 1;
            L(tx, l.Nom, "titre-2");
            L(tx, Regie.Role(l.Role) + " · " + LotC.Pays(l.Nat) + " · " + (l.NomClubPrincipal ?? l.NomClub ?? "—"), "tiny");
            var nt = El(h, "col", "lc-leg-note"); L(nt, Math.Round(l.Note).ToString(), "chiffre"); L(nt, "/100", "tiny");
            foreach (var (k, v, m) in new[] { ("titres", l.NTitres, 35.0), ("trophees", l.NTrophees, 25.0), ("longevite", l.NLongevite, 15.0), ("stats", l.NStats, 10.0), ("niveau", l.NNiveau, 15.0) })
            {
                var r = El(c, "ligne", "lc-part");
                L(r, T("leg.part." + k), "tiny").style.width = 100;
                r.Add(new Barre(v / m * 100, Dessin.Club));
                L(r, LotC.Dec(v), "tiny").style.width = 34; r[2].style.marginLeft = 6;
            }
            L(c, T("u.hi.palmares", ("s", l.Saisons), ("m", l.Majors), ("w", l.Mondiaux), ("g", l.G), ("gp", l.Gp)), "petit").style.marginTop = 6;
            if (l.Citation != null) L(c, Carriere.CitationTexte(l), "lc-citation");
            if (l.Numero > 0 && l.NomClubLegende != null) L(c, T("leg.maillot", ("n", l.Numero)) + " · " + l.NomClubLegende, "tag", "on").style.alignSelf = Align.FlexStart;
            if (l.StaffRole != null) L(c, T("leg.devenu", ("t", T("leg.role." + l.StaffRole))), "tiny", "good").style.marginTop = 4;
        }

        static void Hommage(VisualElement parent, Carriere C, Legende l)
        {
            var t = C.Team(l.Club);
            var r = El(parent, "ligne-haut", "lc-row", "lc-hommage");
            r.Add(new Portrait(l.Nom, t?.Col[0] ?? "#3b4659", t?.Col[1] ?? "#8e9bb1", 40, l.Pid));
            var tx = El(r, "col"); tx.style.marginLeft = 12; tx.style.flexGrow = 1; tx.style.flexShrink = 1;
            L(tx, l.Nom, "gras");
            L(tx, T("u.hi.retraite", ("a", l.Age), ("s", l.Saisons), ("c", l.NomClub ?? "—"), ("y", l.Annee)), "tiny");
            if (l.Citation != null) L(tx, Carriere.CitationTexte(l), "lc-citation");
            L(r, T("u.hi.note", ("n", Math.Round(l.Note))), "tag");
        }

        /* ---------- archives ---------- */

        void Archives(VisualElement ec, Carriere C)
        {
            var arch = C.Archives();
            if (arch.Count == 0) { var v = El(ec, "carte", "lc-carte"); LotC.Vide(v, "comp", T("u.hi.arch.vide"), T("leg.vide")); return; }
            var a = arch.FirstOrDefault(x => x.S == Saison) ?? arch[0];
            var rx = El(ec, "ligne-haut", "lc-duo");
            var g = El(rx, "col", "lc-saisons");
            foreach (var x in arch)
            {
                int s = x.S;
                var b = B(g, "", () => { Saison = s; Rafraichir(); }, "gx-l", "lc-saison-b");
                if (x == a) b.AddToClassList("on");
                var tx = El(b, "col"); tx.style.flexGrow = 1; tx.style.flexShrink = 1; tx.style.minWidth = 0;
                L(tx, T("u.hi.saison.n", ("s", x.S), ("a", x.Annee)), "gras");
                L(tx, x.ChampionNom != null ? T("u.hi.champion", ("c", x.ChampionNom)) : "—", "tiny", "lc-wrap");
                if (x.Parcours?.Resultats.Any(r => r.V == 1) == true) L(b, "★", "lc-or");
            }
            var d = El(rx, "col", "lc-arch"); d.style.flexGrow = 1;
            var h = El(d, "carte", "lc-carte");
            L(h, T("u.hi.saison.n", ("s", a.S), ("a", a.Annee)).ToUpperInvariant(), "b-surtitre");
            L(h, a.ChampionNom != null ? T("u.hi.champion", ("c", a.ChampionNom)) : T("leg.champion"), "titre-2");
            if (a.Reconstruite) L(h, T("leg.reconstruite"), "tiny", "mute");
            // P23 : carte de fin de saison à partager
            if (a.Parcours != null) { int sa = a.S; B(h, T("partage.carte.bouton"), () => Jeu.I.Afficher(new CarteSaisonUi(sa, () => new HistoireEcran())), "btn", "g", "s").style.alignSelf = Align.FlexStart; }
            var kp = El(h, "kpis");
            if (a.Mvp != null) LotC.Kpi(kp, a.Mvp.Nom, T("circuit.tr.mvp"), a.Mvp.Club);
            if (a.Revelation != null) LotC.Kpi(kp, a.Revelation.Nom, T("circuit.tr.rev"), a.Revelation.Club);
            if (a.Manager != null) LotC.Kpi(kp, a.Manager.Nom, T("circuit.tr.man"), a.Manager.Club);

            var duo = El(d, "ligne-haut", "lc-duo");
            var g2 = El(duo, "col", "lc-g");
            if (a.Parcours != null)
            {
                var p = a.Parcours;
                var pc = LotC.Carte(g2, T("leg.parcours"), p.NomClub);
                var k2 = El(pc, "kpis");
                LotC.Kpi(k2, p.Rang > 0 ? "#" + p.Rang : "—", T("u.hi.rang"));
                LotC.Kpi(k2, p.Pts.ToString(), T("u.hi.pts"));
                LotC.Kpi(k2, p.V + "–" + p.D, T("u.mg.c.vd"));
                if (p.Objectif != null) LotC.Kv(pc, T("u.mg.objectif"), Langue.Coeur(p.Objectif) + (p.ObjectifAtteint == true ? "  ✓" : p.ObjectifAtteint == false ? "  ✗" : ""), p.ObjectifAtteint == true ? "good" : p.ObjectifAtteint == false ? "bad" : null);
                foreach (var r in p.Resultats) LotC.Kv(pc, Regie.Epreuve(r.Nom), r.V > 0 ? T("u.hi.place", ("n", (int)r.V)) : "—", r.V == 1 ? "good" : null);
                if (p.Buteur != null) LotC.Kv(pc, T("u.hi.buteur"), p.Buteur.Nom + " · " + T("leg.u.buts", ("v", (int)p.Buteur.V)));
                if (p.Manager != null) LotC.Kv(pc, T("u.hi.manager"), p.Manager);
                if (p.MeilleurManager) L(pc, T("u.hi.meilleurmanager"), "tag", "on").style.alignSelf = Align.FlexStart;
            }
            var ep = LotC.Carte(g2, T("u.hi.epreuves"));
            if (a.Epreuves.Count == 0) Composants.EtatVideLigne(ep, "comp", T("u.ea.hi.epreuves.vide"));
            foreach (var x in a.Epreuves)
            {
                var l = El(ep, "col", "lc-row");
                L(l, Regie.Epreuve(x.Nom), "gras", "petit");
                L(l, T("u.hi.finale", ("w", x.Vainqueur ?? "—"), ("f", x.Finaliste ?? "—")) + (x.Ville != null ? " · " + T("coeur.ville." + x.Ville) : "") + (x.Public > 0 ? " · " + T("circuit.lieu.public", ("n", Carriere.Milliers(x.Public))) : ""), "tiny");
            }
            var d2 = El(duo, "col", "lc-d");
            if (a.Classement.Count > 0)
            {
                var cl = LotC.Carte(d2, T("leg.classement"));
                // les 8 premiers, puis votre club à son vrai rang (« … » s'il est plus loin) : la ligne n'est pas le rang
                int n = 0;
                foreach (var x in a.Classement)
                {
                    n++;
                    bool moi = a.Parcours != null && x.Nom == a.Parcours.NomClub;
                    int rang = moi && a.Parcours.Rang > 0 ? a.Parcours.Rang : n;
                    if (rang > n) L(cl, "…", "tiny", "mute").style.marginLeft = 8;
                    var l = El(cl, "ligne", "lc-row"); if (moi) l.AddToClassList("me");
                    L(l, rang.ToString(), "lc-rang"); l.Add(Medaillon.Club(Medaillon.ClubParNom(x.Nom), Medaillon.XS, x.Nom)); // P26 : blason
                    var nx = L(l, x.Nom, "petit"); nx.style.flexGrow = 1; nx.style.marginLeft = 8; L(l, T("u.ac.pts", ("n", (int)x.V)), "gras");
                }
            }
            if (a.Meilleurs.Count > 0)
            {
                var mb = LotC.Carte(d2, T("leg.meilleurs"));
                foreach (var x in a.Meilleurs)
                {
                    var l = El(mb, "ligne", "lc-row");
                    l.Add(Medaillon.Personne(x.Nom, Medaillon.ClubParNom(x.Club), Medaillon.S)); // P26 : initiales sur la couleur du club
                    var nx = L(l, x.Nom, "gras"); nx.style.flexGrow = 1; nx.style.marginLeft = 8; L(l, x.Club ?? "", "tiny");
                }
            }
            if (a.Transferts.Count > 0)
            {
                var tr = LotC.Carte(d2, T("leg.transferts"));
                foreach (var x in a.Transferts) { var l = El(tr, "col", "lc-row"); L(l, x.Joueur + " · " + Carriere.Keur(x.Fee), "gras", "petit"); L(l, (x.De ?? "—") + " → " + (x.Vers ?? "—"), "tiny"); }
            }
            if (a.Records.Count + a.Intronises.Count + a.Retraites.Count > 0)
            {
                var hs = LotC.Carte(d2, T("u.hi.marquant"));
                foreach (var k in a.Records.Distinct()) L(hs, "▲ " + Carriere.NomRecord(k), "petit", "lc-wrap");
                if (a.Intronises.Count > 0) L(hs, T("u.hi.intronises", ("l", string.Join(", ", a.Intronises))), "petit", "good");
                if (a.Retraites.Count > 0) L(hs, T("u.hi.retraites", ("l", string.Join(", ", a.Retraites))), "tiny");
            }
        }

        /* ---------- votre club ---------- */

        void Club(VisualElement ec, Carriere C, Equipe u)
        {
            var rx = El(ec, "ligne-haut", "lc-duo");
            var g = LotC.Carte(rx, T("leg.club"), u.Name, "lc-g");
            var lg = C.LegendesDuClub();
            if (lg.Count == 0) LotC.Vide(g, "squad", T("u.hi.club.vide"), T("u.hi.club.vide.d", ("s", Carriere.LEGENDE_CLUB_SAISONS)));
            var gr = El(g, "ligne-haut", "lc-hof");
            foreach (var l in lg) CarteLegende(gr, C, l);
            var d = El(rx, "col", "lc-d");
            var rc = LotC.Carte(d, T("u.hi.recclub"));
            var recs = C.Records("club");
            if (recs.Count == 0) Composants.EtatVideLigne(rc, "comp", T("u.hi.rec.vide"));
            foreach (var r in recs) Record(rc, C, r);
            var st = LotC.Carte(d, T("u.hi.staff"));
            var an = C.AnciensDevenusStaff();
            if (an.Count == 0) Composants.EtatVideLigne(st, "staff", T("u.hi.staff.vide"));
            foreach (var l in an)
            {
                var s = C.S.Staff.Ou(l.Staff);
                var r = El(st, "ligne", "lc-row");
                var tx = El(r, "col"); tx.style.flexGrow = 1;
                L(tx, l.Nom, "gras"); L(tx, T("leg.devenu", ("t", T("leg.role." + l.StaffRole))) + " · " + (s?.Team != null ? C.Team(s.Team)?.Name : T("fen.libre")), "tiny");
                L(r, l.StaffNiveau + "/20", "gras");
            }
            if (an.Any(l => C.S.Staff.Ou(l.Staff)?.Team == null)) B(st, T("u.hi.staff.b") + "  →", () => Regie.Ouvrir("staff"), "btn", "g", "s").style.alignSelf = Align.FlexStart;
        }
    }

    /// <summary>
    /// Cérémonie d'intronisation au Hall of Fame (P21) : après la cérémonie des trophées, chaque intronisé est révélé (visage, note de
    /// carrière, palmarès, citation d'adieu), puis un dernier hommage aux autres retraites marquantes. A / Entrée : suivant ; B / Échap : passer.
    /// </summary>
    public sealed class CeremonieHof : Ecran
    {
        readonly PromotionHof p; readonly Func<Ecran> ensuite; readonly bool revoir;
        int i;
        public int Etape => i;
        public int Nombre => p.Intronises.Count + (p.Retraites.Count > 0 ? 1 : 0);

        public CeremonieHof(PromotionHof promotion, Func<Ecran> ensuite, bool revoir = false, int depart = 0)
        {
            p = promotion; this.ensuite = ensuite; this.revoir = revoir; i = Mathf.Clamp(depart, 0, Math.Max(0, Nombre - 1));
        }

        /// <summary>La cérémonie du Hall of Fame si elle est due (début de saison), sinon l'écran suivant.</summary>
        public static Ecran Ou(Func<Ecran> suite)
        {
            var C = Jeu.I.C;
            if (C?.S?.User == null || C.S.Leg == null || C.S.Chomage != null || C.S.Week > 1) return suite();
            var p = C.CeremonieHallOfFame();
            return p != null ? new CeremonieHof(p, suite) : suite();
        }

        public void Suivant() { if (i < Nombre - 1) { i++; Rafraichir(); } else Passer(); }

        public void Passer()
        {
            var C = Jeu.I.C;
            if (!revoir) { C.CeremonieHallOfFameVue(); Jeu.I.Sauver(); }
            Jeu.I.Afficher(ensuite());
        }

        public override VisualElement Construire()
        {
            var C = Jeu.I.C;
            var racine = El("col", "cer", "lc-hofcer");
            racine.Add(new FondCeremonie());
            var haut = El(racine, "ligne", "cer-haut");
            var ti = El(haut, "col"); ti.style.flexGrow = 1;
            L(ti, T("leg.ceremonie").ToUpperInvariant(), "b-surtitre");
            L(ti, T("leg.promotion", ("a", p.Annee)), "titre");
            var passer = B(haut, "", Passer, "btn", "g", "s", "cer-passer");
            L(passer, T("u.cer.passer"), "cer-passer-t"); L(passer, "B", "cer-kbd");

            var scene = El(racine, "cer-scene");
            if (Nombre == 0) L(scene, T("u.hi.hof.vide"), "mute");
            else if (i < p.Intronises.Count) Intronise(scene, C, p.Intronises[i]);
            else Hommages(scene, C);

            var bas = El(racine, "ligne", "cer-bas");
            var pips = El(bas, "ligne", "cer-pips");
            for (int n = 0; n < Nombre; n++) { var x = El(pips, "cer-pip"); if (n < i) x.AddToClassList("fait"); if (n == i) x.AddToClassList("on"); }
            Sp(bas);
            bool fin = i >= Nombre - 1;
            string suivant = fin ? T("u.cer.fin") : i + 1 < p.Intronises.Count ? T("u.hi.cer.suivant") : T("u.hi.hommages");
            var go = B(bas, suivant + "  →", Suivant, "go", "cer-go");
            go.schedule.Execute(() => go.Focus()).StartingIn(60);
            return racine;
        }

        static void Intronise(VisualElement scene, Carriere C, Legende l)
        {
            var t = C.Team(l.ClubPrincipal ?? l.Club);
            var carte = El(scene, "col", "cer-carte");
            L(carte, T("u.hi.cer.entre").ToUpperInvariant(), "cer-cat");
            var v = El(carte, "cer-visage", "cer-or"); v.Add(new Portrait(l.Nom, t?.Col[0] ?? "#3b4659", t?.Col[1] ?? "#8e9bb1", 180, l.Pid));
            L(carte, l.Nom, "cer-nom");
            var eq = El(carte, "ligne", "cer-eq");
            if (t != null) eq.Add(new Ecusson(t.Col[0], t.Col[1], t.Short, 26));
            L(eq, (l.NomClubPrincipal ?? l.NomClub ?? "") + " · " + Regie.Role(l.Role) + " · " + LotC.Pays(l.Nat), "petit").style.marginLeft = 8;
            var st = El(carte, "ligne", "cer-stats");
            Stat(st, Math.Round(l.Note).ToString(), T("u.hi.cer.note"));
            // mêmes définitions que les records (GDD § 21) : les titres d'un joueur sont ses Majors et Mondiaux (les Opens régionaux,
            // jusqu'à 8 par saison, faisaient « 14 titres » à côté de « 2 · 1 ») ; les buts se lisent par manche, comme à la cérémonie
            Stat(st, l.Majors + " · " + l.Mondiaux, T("u.hi.cer.titresm"));
            Stat(st, l.Saisons.ToString(), T("u.mg.k.saisons"));
            Stat(st, Ceremonie.ParManche(l.G, l.Gp), T("u.hi.cer.butsm"));
            if (l.Citation != null) L(carte, Carriere.CitationTexte(l), "cer-sous", "lc-citation-g");
            if (l.ClubLegende == C.S.User) L(carte, T("u.cer.votreclub"), "tag", "on", "cer-mien");
            Animer(carte);
        }

        void Hommages(VisualElement scene, Carriere C)
        {
            var carte = El(scene, "col", "cer-carte");
            L(carte, T("u.hi.hommages").ToUpperInvariant(), "cer-cat");
            var g = El(carte, "cer-top");
            int n = 0;
            foreach (var l in p.Retraites.Take(8))
            {
                var t = C.Team(l.Club);
                var e = El(g, "ligne", "cer-top-j"); if (l.Club == C.S.User) e.AddToClassList("me");
                e.Add(new Portrait(l.Nom, t?.Col[0] ?? "#3b4659", t?.Col[1] ?? "#8e9bb1", 40, l.Pid));
                var tx = El(e, "col"); tx.style.marginLeft = 12; tx.style.flexGrow = 1; tx.style.flexShrink = 1;
                L(tx, l.Nom, "gras");
                L(tx, l.Citation != null ? Carriere.CitationTexte(l) : T("u.hi.retraite", ("a", l.Age), ("s", l.Saisons), ("c", l.NomClub ?? "—"), ("y", l.Annee)), "tiny");
                L(e, Math.Round(l.Note).ToString(), "cer-top-s");
                e.AddToClassList("cer-rev");
                if (FondArene.Reduit) e.AddToClassList("vu"); else { var ee = e; ee.schedule.Execute(() => ee.AddToClassList("vu")).StartingIn(200 + 40 * n++); }
            }
        }

        static void Stat(VisualElement st, string v, string n) { var s = El(st, "col", "cer-stat"); L(s, v, "cer-stat-v"); L(s, n.ToUpperInvariant(), "tiny"); }

        static void Animer(VisualElement carte)
        {
            int n = 0;
            foreach (var e in carte.Children().ToList())
            {
                e.AddToClassList("cer-rev");
                if (FondArene.Reduit) { e.AddToClassList("vu"); continue; }
                long d = 60 + (n < 3 ? 140 * n : 300 + 50 * (n - 2)); n++;
                e.schedule.Execute(() => e.AddToClassList("vu")).StartingIn(d);
            }
        }
    }
}
