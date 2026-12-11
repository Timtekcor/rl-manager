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
    /// <summary>Ce que partagent les rubriques de la carrière : en-tête avec les onglets, rôles, couleurs d'état.</summary>
    public static class Regie
    {
        public static readonly Dictionary<string, string> ROLES = new Dictionary<string, string> { ["PM"] = "Playmaker", ["FI"] = "Finisseur", ["AN"] = "Ancre défensive", ["EL"] = "Électron libre", ["PO"] = "Polyvalent" };
        public static string Role(string r) => r != null && ROLES.ContainsKey(r) ? T("u.role." + r) : r;
        /// <summary>
        /// Jury 4 : numéro de la semaine EN COURS tel qu'il s'affiche partout (en-tête, bureau, accueil, saison, sauvegardes) :
        /// S.Week compte à partir de 0, l'affichage à partir de 1. Seule source : ne pas réécrire « S.Week + 1 » ailleurs.
        /// </summary>
        public static int NumSemaine(Partie S) => (S?.Week ?? 0) + 1;
        /// <summary>Nom d'une semaine du calendrier ou d'un tournoi (CAL), traduit : « Intersaison », « Mondial », « Open 2c2 »… ; « Open 3 » reste tel quel.
        /// Jury 10 (transversal 4) : « Major 1 » et « Major 2 » du calendrier prennent le nom officiel du cœur (« Major de printemps »,
        /// « Major d'été »), le même que la frise, le tweet et le palmarès.</summary>
        public static string Semaine(string l) =>
            l == "Major 1" ? Epreuve(Carriere.NOM_MAJOR1) : l == "Major 2" ? Epreuve(Carriere.NOM_MAJOR2)
            : l != null && Langue.Existe("u.cal." + l) ? T("u.cal." + l) : l;
        /// <summary>Nom d'une épreuve tel que le cœur l'écrit (S.Event.Name, S.Hist[].Name, palmarès : « Major de printemps », « Open 2c2 »…), traduit.</summary>
        public static string Epreuve(string nom) => string.IsNullOrEmpty(nom) ? nom : Langue.Coeur(nom);
        /// <summary>Nom d'un poste du staff (STAFFR), traduit.</summary>
        public static string Staff(string r) => Langue.Existe("u.staffr." + r) ? T("u.staffr." + r) : Carriere.STAFFR.TryGetValue(r, out var n) ? n : r;
        /* accessibilité (#413) : couleurs pour daltoniens (bleu et orange au lieu de vert et rouge, palette Okabe-Ito), taille du texte */
        public static bool Daltonien;
        public static readonly float[] ECHELLES = { 1f, 1.15f, 1.3f };
        public static int Taille;
        public static Color Bon => Daltonien ? (Color)new Color32(0x56, 0xb4, 0xe9, 0xff) : new Color32(0x2f, 0xd1, 0x7c, 0xff);
        public static Color Moyen => Daltonien ? (Color)new Color32(0xcc, 0x79, 0xa7, 0xff) : new Color32(0xff, 0xc5, 0x3d, 0xff); // passe 13 : pourpre en daltonien (le jaune y est le mauvais)
        public static Color Mauvais => Daltonien ? (Color)new Color32(0xf0, 0xe4, 0x42, 0xff) : new Color32(0xff, 0x4d, 0x6a, 0xff);
        /// <summary>RUBS de js/ecrans/base.js (#149) : 5 rubriques (clé, icône, sous-onglets). « Sauvegarde » (opt) reste le bouton Paramètres de l'en-tête.</summary>
        public static readonly (string k, string ic, string[] ss)[] RUBS =
        {
            ("bureau", "home", new[] { "home", "msg", "flux", "carr" }), ("equipe", "squad", new[] { "squad", "tac", "train", "staff", "acad" }),
            ("mercato", "rec", new[] { "rec", "ctr" }), ("saison", "comp", new[] { "comp", "world", "hist" }), ("club", "fin", new[] { "fin", "inst", "com", "shop", "dealer" }),
        };

        /// <summary>rubDe : la rubrique d'un sous-onglet.</summary>
        public static int RubDe(string k) { for (int i = 0; i < RUBS.Length; i++) if (Array.IndexOf(RUBS[i].ss, k) >= 0) return i; return -1; }

        /// <summary>UI.last : dernier sous-onglet vu de chaque rubrique (la rubrique y ramène).</summary>
        static readonly Dictionary<string, string> dernier = new Dictionary<string, string>();

        /// <summary>La rubrique i ramènera au sous-onglet k (dernier vu).</summary>
        public static void Retenir(string k) { int r = RubDe(k); if (r >= 0) dernier[RUBS[r].k] = k; }

        static string Cible(int r) => Array.IndexOf(RUBS[r].ss, Actif) >= 0 ? Actif : dernier.TryGetValue(RUBS[r].k, out var d) ? d : RUBS[r].ss[0];

        /// <summary>Écran d'un onglet, ou null s'il n'est pas encore porté.</summary>
        static Ecran Ecran(string cle) => cle == "home" ? new Bureau() : cle == "squad" ? new Garage() : cle == "tac" ? new Tactique() : cle == "train" ? new Entrainement() : cle == "staff" ? new Encadrement()
            : cle == "rec" || cle == "ctr" ? new Recrutement() : cle == "comp" || cle == "world" ? new Competition() : cle == "fin" ? new Finances() : cle == "inst" ? new Installations() : cle == "shop" ? new Boutique() : cle == "dealer" ? new Concession() : cle == "msg" ? new Messages() : cle == "flux" ? new Flux()
            // lot C : académie (P18), carrière du manager (P19), club commercial (P20), histoire (P21)
            : cle == "acad" ? new AcademieEcran() : cle == "carr" ? new CarriereEcran() : cle == "com" ? new CommercialEcran() : cle == "hist" ? new HistoireEcran() : (Ecran)null;

        /// <summary>Ouvre un onglet (allerA du navigateur) ; un onglet pas encore porté le dit dans une bulle.</summary>
        public static void Ouvrir(string cle)
        {
            // sous-onglets du navigateur : Contrats dans Recrutement, Monde dans Compétition
            if (cle == "ctr") Recrutement.Vue = "contrats"; else if (cle == "rec" && Recrutement.Vue == "contrats") Recrutement.Vue = "recherche";
            if (cle == "world") Competition.Vue = "monde"; else if (cle == "comp" && Competition.Vue == "monde") Competition.Vue = "tournoi";
            var e = Ecran(cle);
            if (e != null) Jeu.I.Afficher(e);
            else Jeu.I.Toast(T("u.bur.bientot.onglet", ("o", T("onglet." + cle))));
        }

        /// <summary>Onglet « Social » (amis, messages, défis en ligne), fourni par Assets/EnLigne s'il est présent ; null = pas d'onglet.</summary>
        public static Func<Ecran> Social;

        /// <summary>Onglet de la Régie à l'écran (null hors de la carrière) : sert aux raccourcis Q/E et LB/RB.</summary>
        public static string Actif;

        /// <summary>Sous-onglet précédent ou suivant de la rubrique (Q/E, LT/RT), en boucle comme dans le navigateur.</summary>
        public static void SousVoisin(int d)
        {
            int r = RubDe(Actif); if (r < 0) return;
            var ss = RUBS[r].ss; if (ss.Length < 2) return;
            Ouvrir(ss[(Array.IndexOf(ss, Actif) + d + ss.Length) % ss.Length]);
        }

        /// <summary>Rubrique précédente ou suivante (LB/RB), sur son dernier sous-onglet vu.</summary>
        public static void RubVoisin(int d)
        {
            int r = RubDe(Actif); if (r < 0) return;
            Rubrique((r + d + RUBS.Length) % RUBS.Length);
        }

        /// <summary>Rubrique i (touches 1 à 5).</summary>
        public static void Rubrique(int i)
        {
            if (i < 0 || i >= RUBS.Length) return;
            var c = Cible(i); if (c != Actif) Ouvrir(c);
        }

        /// <summary>Le sous-onglet réellement à l'écran : Contrats et Monde sont des vues du Recrutement et de la Compétition, les écrans du Club passent « fin ».</summary>
        static string Reel(string actif)
        {
            var e = Jeu.I.Courant;
            if (actif == "rec" && Recrutement.Vue == "contrats") return "ctr";
            if (actif == "comp" && Competition.Vue == "monde") return "world";
            if (actif == "fin") return e is Installations ? "inst" : e is Boutique ? "shop" : e is Concession ? "dealer" : "fin";
            return actif;
        }

        /// <summary>Onglet de l'en-tête : icône au trait de la rubrique puis son nom, comme les rubriques du navigateur (ic() de js/ecrans/base.js).</summary>
        static Button OngletIc(VisualElement nav, string icone, string nom, Action action)
        {
            var b = B(nav, "", action, "onglet", "avec-ic");
            b.Add(new Icone(icone, 16)); L(b, nom, "onglet-t");
            return b;
        }

        /// <summary>Nom affiché d'un onglet de l'en-tête (le texte est dans un Label, à côté de l'icône).</summary>
        public static string NomOnglet(Button b) => !string.IsNullOrEmpty(b.text) ? b.text : b.Q<Label>(className: "onglet-t")?.text;

        public static void Entete(VisualElement racine, Carriere C, Equipe u, string actif)
        {
            Actif = actif = actif == null ? null : Reel(actif);
            if (actif != null) Retenir(actif);
            var j = Jeu.I; var S = C.S;
            Entrainement.Finir(C); // entraînements individuels finis depuis la dernière visite

            NavManette.Segments(racine);
            var ent = El(racine, "entete");
            ent.Add(Profil.EcussonDe(C, u, 46));
            var en = El(ent, "col", "ent-id"); en.style.marginLeft = 12; en.style.marginRight = 24;
            // passe finition 8 (jury 7, n° 24) : à 1280×720 le nom et la semaine restent entiers (icônes des rubriques et nom de
            // la phase masqués par Composants.uss, .panneau-etroit) ; le texte complet reste en infobulle si un nom très long cède
            var nom = L(en, u.Name, "titre-2"); nom.style.marginBottom = 0; nom.tooltip = u.Name;
            var info = Carriere.Wk(Math.Min(S.Week, Carriere.CAL.Length - 1));
            var li = El(en, "ent-info");
            string sem = T("u.bur.semaine", ("s", S.Season), ("w", NumSemaine(S))), phase = Semaine(info.L);
            L(li, sem, "tiny");
            if (!string.IsNullOrEmpty(phase)) L(li, " · " + phase, "tiny", "ent-phase");
            li.tooltip = sem + (string.IsNullOrEmpty(phase) ? "" : " · " + phase);
            // passe 16 (jury 15, n° 3) : à 1280×720 (panneau-etroit) ou en grand texte, version courte « S1 · sem. 2 · Intersaison »
            // qui passe sur deux lignes au besoin au lieu de l'ellipse (Composants.uss : .ent-court)
            var court = El(en, "ent-court");
            L(court, T("u.ea.ent.court", ("s", S.Season), ("w", NumSemaine(S))) + (string.IsNullOrEmpty(phase) ? "" : " · " + phase), "tiny", "ent-court-t");
            court.tooltip = li.tooltip;

            // navHtml : les 5 rubriques (icône, nom, touche 1-5), pastille des messages non lus sur Bureau
            var nav = El(ent, "onglets");
            nav.Add(new Touche(null, "LB")); // rubrique précédente / suivante à la manette (cachées au clavier : touches 1 à 5)
            int nl = S.Inbox.Count(m => !m.Read);
            int ra = RubDe(actif);
            for (int i = 0; i < RUBS.Length; i++)
            {
                int ri = i;
                var b = OngletIc(nav, RUBS[i].ic, T("rub." + RUBS[i].k).ToUpperInvariant(), () => Rubrique(ri));
                b.AddToClassList("rub"); b.userData = RUBS[i].k;
                b.Insert(0, new Label((i + 1).ToString()) { pickingMode = PickingMode.Ignore }); b[0].AddToClassList("rub-kbd");
                if (i == ra) b.AddToClassList("on");
                // pastille des non-lus accrochée au coin de l'onglet (avant : à côté, elle mordait sur « BUREAU »)
                if (RUBS[i].k == "bureau" && nl > 0) L(b, nl > 99 ? "99+" : nl.ToString(), "pastille").pickingMode = PickingMode.Ignore;
            }
            if (Social != null)
            {
                // icône du bouton « Liste d’amis » du navigateur (profil-amis.js)
                var bs = OngletIc(nav, "squad", T("u.onglet.social").ToUpperInvariant(), () => { if (actif != "social") j.Afficher(Social()); });
                bs.AddToClassList("rub-social"); // jury 8 (n° 31) : à 720p, son icône se masque comme celles des rubriques
                if (actif == "social") bs.AddToClassList("on");
            }
            nav.Add(new Touche(null, "RB"));
            Sp(ent);
            var bud = El(ent, "puce-kpi");
            L(bud, T("u.bur.budget"), "tiny");
            var bv = new Compteur("budget", S.Budget ?? 0, x => Carriere.Keur(Math.Round(x))); bv.AddToClassList("puce-v"); bud.Add(bv);
            if ((S.Budget ?? 0) < 0) bv.AddToClassList("bad");
            var rep = El(ent, "puce-kpi");
            L(rep, T("u.bur.rep"), "tiny");
            // passe 13 (jury 12, n° 19) : « Réput. club 20 » sans contexte : sur 100, avec la tendance depuis le début de la saison
            // (réputation de départ du circuit, Rep0) et le rang dans la région en infobulle
            var rl = El(rep, "ligne", "ds-rep-v");
            var rv = new Compteur("rep", u.Rep); rv.AddToClassList("puce-v"); rl.Add(rv);
            L(rl, "/100", "t-unite", "ds-rep-u");
            double rep0 = S.Circuit?.Rep0 != null && S.Circuit.Rep0.Contient(u.Id) ? S.Circuit.Rep0[u.Id] : u.Rep;
            int dRep = (int)Math.Round(u.Rep) - (int)Math.Round(rep0);
            if (dRep != 0) Composants.Delta(rl, dRep, (dRep > 0 ? "+" : "−") + Math.Abs(dRep)).AddToClassList("ds-rep-d");
            var dansReg = S.Teams.Valeurs().Where(x => x.Region == u.Region).ToList();
            int rangRep = 1 + dansReg.Count(x => x.Id != u.Id && x.Rep > u.Rep);
            rep.tooltip = T("u.a13.rep.bulle", ("r", Bureau.Place(rangRep, dansReg.Count)), ("g", T("u.reg." + u.Region)))
                + (dRep != 0 ? " " + T("u.a13.rep.delta", ("d", (dRep > 0 ? "+" : "−") + Math.Abs(dRep))) : " " + T("u.a13.rep.stable"));
            var ec = j.Courant;
            Profil.Charger();
            var pf = B(ent, "", Profil.Ouvrir, "btn", "g", "s", "pf-entete"); pf.style.marginLeft = 16;
            pf.Add(Profil.LogoImage(Profil.Logo, 22)); L(pf, T("acc.profil")).style.marginLeft = 6;
            B(ent, T("acc.parametres"), () => { if (!(ec is Reglages)) j.Afficher(new Reglages(() => ec)); }, "btn", "g", "s").style.marginLeft = 8;
            B(ent, T("u.crea.menu"), () => j.Afficher(new Accueil()), "btn", "g", "s").style.marginLeft = 8;

            // sousHtml : fil d'Ariane « Rubrique · Onglet » et sous-onglets de la rubrique (Q / E)
            if (ra < 0) return;
            var sous = El(racine, "sous");
            var ar = El(sous, "ligne", "ariane");
            L(ar, T("rub." + RUBS[ra].k).ToUpperInvariant(), "ariane-r"); L(ar, " · " + T("onglet." + actif).ToUpperInvariant(), "ariane-o");
            // P26 : un écran = une question (docs/UI-AUDIT.md) : la question à laquelle l'écran répond, à côté du fil d'Ariane
            if (Langue.Existe("u.q." + actif)) L(sous, T("u.q." + actif), "question");
            Sp(sous);
            var ss = RUBS[ra].ss;
            if (ss.Length < 2) return;
            var so = El(sous, "ligne", "sous-o");
            so.Add(new Touche("Q", "LT")); // icônes de touches dessinées, Q/E au clavier, LT/RT à la manette (Jeu.Update)
            foreach (var cle in ss)
            {
                var k = cle;
                var b = B(so, T("onglet." + k), () => { if (k != Actif) Ouvrir(k); }, "onglet", "sous-b");
                if (k == actif) b.AddToClassList("on");
                if (Ecran(k) == null) b.AddToClassList("plus-tard");
                if (k == "msg" && nl > 0) b.text += "  " + nl;
            }
            so.Add(new Touche("E", "RT"));
        }

        /// <summary>Entrée en cascade des cartes d'un écran.</summary>
        public static void Cascade(VisualElement racine)
        {
            if (FondArene.Reduit) return;
            int k = 0;
            foreach (var carte in racine.Query(className: "carte").ToList())
            {
                // P26 : 40 ms puis 35 ms par carte, au plus 8 pas (une longue liste n'attend pas : 320 ms au plus)
                if (carte.ClassListContains("cascade")) continue;
                carte.AddToClassList("cascade"); int d = Anim.CASCADE_0 + Anim.CASCADE_PAS * Math.Min(k++, Anim.CASCADE_MAX);
                carte.schedule.Execute(() => carte.AddToClassList("vu")).StartingIn(d);
            }
        }

        /// <summary>Titre de carte (.ch du navigateur).</summary>
        public static VisualElement Titre(VisualElement c, string texte)
        {
            var t = El(c, "ch");
            L(t, (texte ?? "").ToUpperInvariant(), "ch-t"); // système de design : titres de cartes en surtitre (capitales espacées)

            Sp(t);
            return t;
        }
    }
}
