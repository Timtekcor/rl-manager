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
    /// Éditeur de monde (P24, #430), ouvert depuis l'accueil : un pack de monde (clubs, joueurs, livrées) qu'on crée, modifie, enregistre,
    /// exporte et importe en fichier local. Onglets : Clubs, Joueurs (listes avec recherche), Fiche (édition), Packs (fichiers, validation,
    /// import, Workshop désactivé en attendant l'avis juridique). Le pack choisi s'applique à la création d'une carrière (Creation, étape 1).
    /// Échap ou B : de la fiche à la liste, sinon retour à l'accueil.
    /// </summary>
    public sealed class EditeurMonde : Ecran
    {
        public static string Onglet = "packs";
        /// <summary>Le pack en cours d'édition (gardé tant que le jeu tourne).</summary>
        public static PackMonde Pack;
        /// <summary>Élément ouvert dans la fiche : « club » ou « joueur », et son identifiant dans le pack.</summary>
        public static string SelType = "club", Sel;
        static string recherche = "", fichierOuvert;
        static bool modifie;

        static readonly string[] PALETTE =
        {
            "#ff5a1f", "#ff8a1f", "#ffc53d", "#f2e14c", "#8fd14f", "#2fbf71", "#1fb5a8", "#38c6f4",
            "#2f80ff", "#4d5bff", "#8a4dff", "#c04dff", "#ff4da6", "#e8364f", "#f4f4f4", "#8a93a6",
            "#3a4150", "#151c28", "#0b0d12", "#1a0b05", "#0b2416", "#0d1a3a", "#220b33", "#3a0d12",
        };

        static PackMonde P => Pack ?? (Pack = Neuf());

        static PackMonde Neuf() => new PackMonde { Id = "mon-monde", Nom = T("u.ed.pack.defaut") };

        public static void Ouvrir() { Jeu.I.Afficher(new EditeurMonde()); }

        /// <summary>Échap ou B : de la fiche à la liste d'où l'on vient, sinon l'accueil.</summary>
        public void Retour()
        {
            if (Onglet == "fiche") { Onglet = SelType == "joueur" ? "joueurs" : "clubs"; Rafraichir(); }
            else Jeu.I.Afficher(new Accueil());
        }

        public override VisualElement Construire()
        {
            var j = Jeu.I; var p = P;
            var racine = El("col", "bureau", "ed");
            var ec = new ScrollView { verticalScrollerVisibility = ScrollerVisibility.Hidden, horizontalScrollerVisibility = ScrollerVisibility.Hidden }; ec.AddToClassList("ecran"); ec.AddToClassList("ed-ecran"); racine.Add(ec);

            var ph = El(ec, "ligne"); ph.style.marginBottom = 14;
            var pt = El(ph, "col"); pt.style.flexGrow = 1; pt.style.flexShrink = 1;
            L(pt, T("u.ed.titre"), "titre");
            L(pt, T("u.ed.sous", ("p", p.Nom ?? ""), ("c", p.Clubs.Count), ("j", p.Joueurs.Count)) + (modifie ? "  ·  " + T("u.ed.modifie") : ""), "mute", "petit");
            var seg = El(ph, "seg"); seg.style.width = 520; seg.style.marginRight = 16;
            foreach (var (k, n) in new[] { ("clubs", T("u.ed.o.clubs")), ("joueurs", T("u.ed.o.joueurs")), ("fiche", T("u.ed.o.fiche")), ("packs", T("u.ed.o.packs")) })
            {
                var kk = k;
                var b = B(seg, n, () => { Onglet = kk; recherche = ""; Rafraichir(); }, "seg-b");
                if (Onglet == k) b.AddToClassList("on");
            }
            B(ph, T("acc.retour"), () => j.Afficher(new Accueil()), "btn", "g");
            NavManette.Segments(racine);

            if (Onglet == "clubs") Clubs(ec);
            else if (Onglet == "joueurs") Joueurs(ec);
            else if (Onglet == "fiche") Fiche(ec);
            else Packs(ec);
            El(ec, "ed-pied"); // marge du bas : le dernier bouton d'une fiche reste entier au bout du défilement
            Regie.Cascade(racine);
            return racine;
        }

        void Changer() { modifie = true; }

        /* ---------- listes ---------- */
        TextField Recherche(VisualElement p, string ph, Action nouveau, string lblNouveau, out Button bNouveau)
        {
            var l = El(p, "ligne"); l.style.marginBottom = 8;
            var champ = new TextField { value = recherche, maxLength = 24 }; champ.AddToClassList("champ"); champ.style.flexGrow = 1; champ.style.marginRight = 12;
            champ.textEdition.placeholder = ph; l.Add(champ);
            bNouveau = B(l, "+  " + lblNouveau, nouveau, "go");
            return champ;
        }

        void Clubs(VisualElement ec)
        {
            var c = El(ec, "carte");
            var champ = Recherche(c, T("u.ed.cherche.club"), NouveauClub, T("u.ed.nouveau.club"), out var bn);
            var liste = El(c, "col");
            void Remplir()
            {
                liste.Clear();
                string q = (recherche ?? "").Trim().ToLowerInvariant();
                var mauvais = new HashSet<int>(P.Valider().Where(e => e.OuType == "club").Select(e => e.OuIndice - 1));
                var cs = P.Clubs.Where(x => q == "" || (x.Nom ?? "").ToLowerInvariant().Contains(q) || (x.Sigle ?? "").ToLowerInvariant().Contains(q) || (x.Region ?? "").ToLowerInvariant() == q).ToList();
                if (P.Clubs.Count == 0) { L(liste, T("u.ed.vide.clubs"), "mute", "petit").style.marginTop = 10; return; }
                if (cs.Count == 0) { L(liste, T("u.ed.aucun"), "mute", "petit").style.marginTop = 10; return; }
                foreach (var x in cs.Take(120))
                {
                    var id = x.Id;
                    var b = B(liste, "", () => { SelType = "club"; Sel = id; Onglet = "fiche"; Rafraichir(); }, "gx-l");
                    b.Add(new Ecusson(x.C0, x.C1, x.Sigle ?? "", 34));
                    var n = El(b, "col"); n.style.marginLeft = 10; n.style.flexGrow = 1;
                    L(n, x.Nom ?? "?", "gras");
                    L(n, T("u.reg." + x.Region) + " · " + T("u.ed.rep", ("r", x.Reputation)) + " · " + Carriere.Keur(x.Budget), "tiny");
                    int nj = P.Joueurs.Count(pj => pj.Club == x.Id);
                    L(b, T("u.ed.nj", ("n", nj)), "petit", "mute");
                    if (mauvais.Contains(P.Clubs.IndexOf(x))) L(b, "!", "tag").style.marginLeft = 8;
                }
                if (cs.Count > 120) L(liste, T("u.ed.plus", ("n", cs.Count - 120)), "mute", "petit").style.marginTop = 8;
            }
            champ.RegisterValueChangedCallback(e => { recherche = e.newValue; Remplir(); });
            NavManette.SortieChamp(champ, liste);
            Remplir();
            NavManette.FocusDiffere(bn);
        }

        void Joueurs(VisualElement ec)
        {
            var c = El(ec, "carte");
            var champ = Recherche(c, T("u.ed.cherche.joueur"), NouveauJoueur, T("u.ed.nouveau.joueur"), out var bn);
            var liste = El(c, "col");
            void Remplir()
            {
                liste.Clear();
                string q = (recherche ?? "").Trim().ToLowerInvariant();
                var mauvais = new HashSet<int>(P.Valider().Where(e => e.OuType == "joueur").Select(e => e.OuIndice - 1));
                var js = P.Joueurs.Where(x => q == "" || (x.Pseudo ?? "").ToLowerInvariant().Contains(q) || (NomClub(x.Club) ?? "").ToLowerInvariant().Contains(q) || (x.Nat ?? "").ToLowerInvariant() == q).ToList();
                if (P.Joueurs.Count == 0) { L(liste, T("u.ed.vide.joueurs"), "mute", "petit").style.marginTop = 10; return; }
                if (js.Count == 0) { L(liste, T("u.ed.aucun"), "mute", "petit").style.marginTop = 10; return; }
                foreach (var x in js.Take(150))
                {
                    var id = x.Id;
                    var b = B(liste, "", () => { SelType = "joueur"; Sel = id; Onglet = "fiche"; Rafraichir(); }, "gx-l");
                    var n = El(b, "col"); n.style.flexGrow = 1;
                    L(n, x.Pseudo ?? "?", "gras");
                    L(n, T("u.role." + x.Role) + " · " + T("u.ed.age", ("a", x.Age)) + " · " + T("coeur.nation." + x.Nat), "tiny");
                    L(b, x.Club != null ? NomClub(x.Club) ?? "?" : T("u.ed.libre"), "petit", "mute").style.marginRight = 12;
                    L(b, Niveau(x), "chiffre");
                    if (mauvais.Contains(P.Joueurs.IndexOf(x))) L(b, "!", "tag").style.marginLeft = 8;
                }
                if (js.Count > 150) L(liste, T("u.ed.plus", ("n", js.Count - 150)), "mute", "petit").style.marginTop = 8;
            }
            champ.RegisterValueChangedCallback(e => { recherche = e.newValue; Remplir(); });
            NavManette.SortieChamp(champ, liste);
            Remplir();
            NavManette.FocusDiffere(bn);
        }

        static string NomClub(string id) => id == null ? null : P.Clubs.FirstOrDefault(c => c.Id == id)?.Nom;

        /// <summary>Note du joueur sur 100, comme dans le jeu (même calcul que MoteurMatch.Ovr dans son rôle ; attributs absents ignorés).</summary>
        static string Niveau(PackJoueur x)
        {
            if (!x.A.Any(a => a.HasValue)) return "—";
            var rw = Roles.Poids.TryGetValue(x.Role ?? "", out var r) ? r : null;
            double s = 0, w = 0;
            for (int k = 0; k < Attr.Nombre; k++)
            {
                if (!x.A[k].HasValue) continue;
                double ww = Attr.Poids[k] + (rw != null ? rw[k] : 0); s += x.A[k].Value * ww; w += ww;
            }
            return w <= 0 ? "—" : ((int)Math.Round(Math.Max(1, Math.Min(99, s / w * 5.2 - 2)))).ToString();
        }

        /// <summary>Potentiel (stocké sur 20 dans le pack) affiché sur 100, comme la note.</summary>
        static string Pot100(double p) => ((int)Math.Round(Math.Max(1, Math.Min(99, p * 5.2 - 2)))).ToString();

        /// <summary>Erreurs de validation d'un élément du pack (indice dans sa liste), pour la fiche et les listes.</summary>
        static List<ErreurPack> Erreurs(string type, int i) => P.Valider().Where(e => e.OuType == type && e.OuIndice == i + 1).ToList();

        void NouveauClub()
        {
            var pris = new HashSet<string>(P.Clubs.Select(c => c.Id));
            string reg = Carriere.REG.FirstOrDefault(r => P.Clubs.Count(c => c.Region == r.Cle) < r.Teams)?.Cle ?? "EU";
            int n = P.Clubs.Count + 1; string nom = T("u.ed.club.defaut", ("n", n));
            while (P.Clubs.Any(c => string.Equals(c.Nom, nom, StringComparison.OrdinalIgnoreCase))) nom = T("u.ed.club.defaut", ("n", ++n));
            var x = new PackClub { Id = PackMonde.Unique("club-" + n, pris), Nom = nom, Sigle = "C" + Math.Min(n, 999), Region = reg, C0 = PALETTE[(n * 5) % 16], C1 = "#151c28" };
            P.Clubs.Add(x); SelType = "club"; Sel = x.Id; Onglet = "fiche"; Changer(); Rafraichir();
        }

        void NouveauJoueur()
        {
            var pris = new HashSet<string>(P.Joueurs.Select(c => c.Id));
            int n = P.Joueurs.Count + 1; string ps = T("u.ed.joueur.defaut") + n;
            while (P.Joueurs.Any(c => string.Equals(c.Pseudo, ps, StringComparison.OrdinalIgnoreCase))) ps = T("u.ed.joueur.defaut") + ++n;
            var club = SelType == "club" && Sel != null && P.Clubs.Any(c => c.Id == Sel) && P.Joueurs.Count(pj => pj.Club == Sel) < Carriere.EFFECTIF_MAX ? Sel : null;
            var x = new PackJoueur { Id = PackMonde.Unique("joueur-" + n, pris), Pseudo = ps, Club = club, Region = club == null ? "EU" : null };
            for (int k = 0; k < Attr.Nombre; k++) x.A[k] = 12;
            P.Joueurs.Add(x); SelType = "joueur"; Sel = x.Id; Onglet = "fiche"; Changer(); Rafraichir();
        }

        /* ---------- fiche ---------- */
        void Fiche(VisualElement ec)
        {
            var club = SelType == "club" ? P.Clubs.FirstOrDefault(c => c.Id == Sel) : null;
            var jr = SelType == "joueur" ? P.Joueurs.FirstOrDefault(c => c.Id == Sel) : null;
            if (club == null && jr == null)
            {
                var c = El(ec, "carte");
                L(c, T("u.ed.fiche.vide"), "mute");
                var l = El(c, "ligne"); l.style.marginTop = 12;
                B(l, T("u.ed.nouveau.club"), NouveauClub, "btn");
                B(l, T("u.ed.nouveau.joueur"), NouveauJoueur, "btn").style.marginLeft = 8;
                return;
            }
            if (club != null) FicheClub(ec, club); else FicheJoueur(ec, jr);
        }

        static TextField Champ(VisualElement p, string lbl, string val, int max, Action<string> fixer)
        {
            L(p, lbl, "champ-l").style.marginTop = 10;
            var t = new TextField { value = val ?? "", maxLength = max }; t.AddToClassList("champ"); p.Add(t);
            t.RegisterValueChangedCallback(e => { fixer(e.newValue); modifie = true; });
            return t;
        }

        /// <summary>Valeur réglable aux boutons − et + (manette : gauche/droite entre les deux, A pour changer).</summary>
        void Pas(VisualElement p, string lbl, string val, Action moins, Action plus)
        {
            var l = El(p, "ligne", "ed-pas");
            L(l, lbl, "petit").style.flexGrow = 1;
            B(l, "−", () => { moins(); Changer(); Rafraichir(); }, "btn", "g", "s", "ed-pm");
            L(l, val, "chiffre", "ed-val");
            B(l, "+", () => { plus(); Changer(); Rafraichir(); }, "btn", "g", "s", "ed-pm");
        }

        void Choix(VisualElement p, string lbl, IEnumerable<(string k, string n)> options, string val, Action<string> fixer)
        {
            L(p, lbl, "champ-l").style.marginTop = 10;
            var seg = El(p, "seg", "ed-seg");
            foreach (var (k, n) in options)
            {
                var kk = k;
                var b = B(seg, n, () => { fixer(kk); Changer(); Rafraichir(); }, "seg-b");
                if (val == k) b.AddToClassList("on");
            }
        }

        void Couleurs(VisualElement p, string lbl, string val, Action<string> fixer)
        {
            L(p, lbl, "champ-l").style.marginTop = 10;
            var g = El(p, "ed-pal");
            foreach (var c in PALETTE)
            {
                var cc = c;
                var b = B(g, "", () => { fixer(cc); Changer(); Rafraichir(); }, "ed-pastille");
                b.style.backgroundColor = Dessin.Couleur(c);
                b.tooltip = c;
                if (string.Equals(val, c, StringComparison.OrdinalIgnoreCase)) b.AddToClassList("on");
            }
        }

        void Supprimer(VisualElement p, Action faire)
        {
            var l = El(p, "ligne"); l.style.marginTop = 16;
            B(l, T("u.ed.supprimer"), () => { faire(); Sel = null; Changer(); Rafraichir(); }, "btn", "rouge");
        }

        void Problemes(VisualElement p, List<ErreurPack> err)
        {
            if (err.Count == 0) { L(p, T("u.ed.ok"), "petit", "ed-bon").style.marginTop = 12; return; }
            var c = El(p, "ed-err"); c.style.marginTop = 12;
            foreach (var e in err.Take(6)) L(c, "• " + Langue.Tx(e.Cle, e.V), "petit").enableRichText = false;
        }

        void FicheClub(VisualElement ec, PackClub x)
        {
            int ix = P.Clubs.IndexOf(x);
            var rx = El(ec, "ligne-haut");
            var g = El(rx, "carte", "rx-g");
            Regie.Titre(g, T("u.ed.fiche.club"));
            var nom = Champ(g, T("u.ed.f.nom"), x.Nom, 28, v => x.Nom = v);
            var sig = Champ(g, T("u.ed.f.sigle"), x.Sigle, 4, v => x.Sigle = (v ?? "").ToUpperInvariant());
            NavManette.SortieChamp(nom, sig);
            Choix(g, T("u.ed.f.region"), Carriere.REG.Select(r => (r.Cle, r.Cle)), x.Region, v => x.Region = v);
            Pas(g, T("u.ed.f.rep"), x.Reputation.ToString(), () => x.Reputation = Math.Max(PackMonde.REP_MIN, x.Reputation - 5), () => x.Reputation = Math.Min(PackMonde.REP_MAX, x.Reputation + 5));
            Pas(g, T("u.ed.f.budget"), Carriere.Keur(x.Budget), () => x.Budget = Math.Max(PackMonde.BUDGET_MIN, x.Budget - 10000), () => x.Budget = Math.Min(PackMonde.BUDGET_MAX, x.Budget + 10000));
            var sb = g.Query<Button>(className: "seg-b").First(); if (sb != null) NavManette.SortieChamp(sig, sb, nom);
            Couleurs(g, T("u.ed.f.c0"), x.C0, v => x.C0 = v);
            Couleurs(g, T("u.ed.f.c1"), x.C1, v => x.C1 = v);
            Problemes(g, Erreurs("club", ix));
            Supprimer(g, () => { P.Clubs.Remove(x); foreach (var pj in P.Joueurs.Where(pj => pj.Club == x.Id)) { pj.Club = null; pj.Region = pj.Region ?? x.Region; } P.Livrees.RemoveAll(l => l.Id == x.Livree && !P.Clubs.Any(c => c.Livree == l.Id)); });

            // aperçu : écusson et livrée de la voiture
            var d = El(rx, "carte", "rx-d", "ed-fc-d");
            d.Add(new FondBandeau(x.C0, x.C1));
            var h = El(d, "ligne", "rx-h");
            h.Add(new Ecusson(x.C0, x.C1, x.Sigle ?? "", 64));
            var hn = El(h, "col"); hn.style.marginLeft = 14; hn.style.flexShrink = 1;
            L(hn, T("u.reg." + x.Region).ToUpperInvariant(), "b-surtitre"); L(hn, x.Nom ?? "", "titre-2");
            var lv = string.IsNullOrEmpty(x.Livree) ? null : P.Livrees.FirstOrDefault(l => l.Id == x.Livree);
            L(d, T("u.ed.livree"), "champ-l").style.marginTop = 14;
            var cs = lv?.Couleurs ?? new List<string> { x.C0, x.C1 };
            d.Add(new ApercuLivree(cs.ElementAtOrDefault(0), cs.ElementAtOrDefault(1), cs.ElementAtOrDefault(2), lv?.Motif ?? "uni"));
            PackLivree Livree()
            {
                if (lv != null) return lv;
                var pris = new HashSet<string>(P.Livrees.Select(l => l.Id));
                lv = new PackLivree { Id = PackMonde.Unique((x.Id.Length > 24 ? x.Id.Substring(0, 24) : x.Id) + "-livree", pris), Nom = x.Nom ?? x.Id, Couleurs = new List<string> { x.C0, x.C1 } };
                P.Livrees.Add(lv); x.Livree = lv.Id; return lv;
            }
            Choix(d, T("u.ed.f.motif"), PackMonde.MOTIFS.Select(m => (m, T("u.ed.motif." + m))), lv?.Motif ?? "uni", v => Livree().Motif = v);
            Couleurs(d, T("u.ed.f.carrosserie"), cs.ElementAtOrDefault(0), v => { var l = Livree(); l.Couleurs[0] = v; });
            Couleurs(d, T("u.ed.f.motifc"), cs.ElementAtOrDefault(1), v => { var l = Livree(); l.Couleurs[1] = v; });
            if (lv != null) { var r = El(d, "ligne"); r.style.marginTop = 10; B(r, T("u.ed.livree.retirer"), () => { x.Livree = null; P.Livrees.Remove(lv); Changer(); Rafraichir(); }, "btn", "g", "s"); }

            // effectif du club
            L(d, T("u.ed.effectif", ("n", P.Joueurs.Count(pj => pj.Club == x.Id)), ("m", Carriere.EFFECTIF_MAX)), "champ-l").style.marginTop = 14;
            foreach (var pj in P.Joueurs.Where(pj => pj.Club == x.Id))
            {
                var id = pj.Id;
                var b = B(d, "", () => { SelType = "joueur"; Sel = id; Rafraichir(); }, "gx-l");
                L(b, pj.Pseudo ?? "?", "gras").style.flexGrow = 1; L(b, T("u.role." + pj.Role), "tiny"); L(b, Niveau(pj), "chiffre").style.marginLeft = 10;
            }
            L(d, T("u.ed.complete"), "tiny").style.whiteSpace = WhiteSpace.Normal;
            if (P.Joueurs.Count(pj => pj.Club == x.Id) < Carriere.EFFECTIF_MAX) B(d, "+  " + T("u.ed.nouveau.joueur"), NouveauJoueur, "btn", "g", "s").style.marginTop = 8;
            NavManette.FocusDiffere(nom);
        }

        void FicheJoueur(VisualElement ec, PackJoueur x)
        {
            int ix = P.Joueurs.IndexOf(x);
            var rx = El(ec, "ligne-haut");
            var g = El(rx, "carte", "rx-g", "ed-fj-g");
            Regie.Titre(g, T("u.ed.fiche.joueur"));
            var ps = Champ(g, T("u.ed.f.pseudo"), x.Pseudo, 16, v => x.Pseudo = v);
            Pas(g, T("u.ed.f.nat"), T("coeur.nation." + x.Nat) + " (" + x.Nat + ")", () => x.Nat = Voisin(Carriere.NATIONS, x.Nat, -1), () => x.Nat = Voisin(Carriere.NATIONS, x.Nat, 1));
            Pas(g, T("u.ed.f.age"), x.Age.ToString(), () => x.Age = Math.Max(PackMonde.AGE_MIN, x.Age - 1), () => x.Age = Math.Min(PackMonde.AGE_MAX, x.Age + 1));
            var pm = g.Query<Button>(className: "ed-pm").First(); if (pm != null) NavManette.SortieChamp(ps, pm);
            Choix(g, T("u.ed.f.role"), Roles.Cles.Select(r => (r, T("u.role." + r))), x.Role, v => x.Role = v);
            var clubs = new List<string> { null }; clubs.AddRange(P.Clubs.Select(c => c.Id));
            Pas(g, T("u.ed.f.club"), x.Club == null ? T("u.ed.libre") : NomClub(x.Club) ?? x.Club, () => x.Club = Voisin(clubs, x.Club, -1), () => x.Club = Voisin(clubs, x.Club, 1));
            var regs = new List<string> { null }; regs.AddRange(Carriere.REG.Select(r => r.Cle));
            Pas(g, T("u.ed.f.regionj"), x.Region == null ? T("u.ed.region.club") : T("u.reg." + x.Region), () => x.Region = Voisin(regs, x.Region, -1), () => x.Region = Voisin(regs, x.Region, 1));
            string pot = x.Potentiel.HasValue ? Pot100(x.Potentiel.Value) : T("u.ed.auto");
            Pas(g, T("u.ed.f.pot"), pot,
                () => x.Potentiel = x.Potentiel.HasValue && x.Potentiel <= PackMonde.POT_MIN + .01 ? (double?)null : Math.Max(PackMonde.POT_MIN, Math.Round((x.Potentiel ?? 14) - .5, 1)),
                () => x.Potentiel = Math.Min(PackMonde.POT_MAX, Math.Round((x.Potentiel ?? 13.5) + .5, 1)));
            Problemes(g, Erreurs("joueur", ix));
            Supprimer(g, () => P.Joueurs.Remove(x));

            var d = El(rx, "carte", "rx-d", "ed-fj-d");
            var h = El(d, "ligne");
            L(h, x.Pseudo ?? "", "titre-2").style.flexGrow = 1; L(h, Niveau(x), "chiffre");
            L(d, T("u.ed.attributs"), "champ-l").style.marginTop = 6;
            var grille = El(d, "ed-attr");
            foreach (var grp in new[] { "m", "j", "x" })
            {
                var col = El(grille, "col", "ed-attr-col");
                L(col, T("u.ed.grp." + grp), "tiny");
                for (int k = 0; k < Attr.Nombre; k++)
                {
                    if (Attr.Groupes[k] != grp) continue;
                    int kk = k;
                    Pas(col, T("u.attr." + Attr.Cles[k]), x.A[k]?.ToString() ?? "—",
                        () => x.A[kk] = Math.Max(PackMonde.ATTR_MIN, (x.A[kk] ?? 11) - 1), () => x.A[kk] = Math.Min(PackMonde.ATTR_MAX, (x.A[kk] ?? 9) + 1));
                }
            }
            NavManette.FocusDiffere(ps);
        }

        static T2 Voisin<T2>(IList<T2> l, T2 v, int d)
        {
            int i = l.IndexOf(v); if (i < 0) i = 0;
            return l[((i + d) % l.Count + l.Count) % l.Count];
        }

        /* ---------- packs : en-tête, fichiers, import, partage ---------- */
        void Packs(VisualElement ec)
        {
            var j = Jeu.I; var p = P;
            var rx = El(ec, "ligne-haut");
            var g = El(rx, "carte", "rx-g");
            Regie.Titre(g, T("u.ed.pack.titre"));
            var nom = Champ(g, T("u.ed.p.nom"), p.Nom, 40, v => p.Nom = v);
            var id = Champ(g, T("u.ed.p.id"), p.Id, 32, v => p.Id = v);
            var au = Champ(g, T("u.ed.p.auteur"), p.Auteur, 32, v => p.Auteur = v);
            var de = Champ(g, T("u.ed.p.desc"), p.Description, 280, v => p.Description = v); de.multiline = true; de.style.height = 60;
            NavManette.SortieChamp(nom, id); NavManette.SortieChamp(id, au, nom); NavManette.SortieChamp(au, de, id);
            Pas(g, T("u.ed.p.version"), p.Version.ToString(), () => p.Version = Math.Max(1, p.Version - 1), () => p.Version = Math.Min(9999, p.Version + 1));
            var pm = g.Query<Button>(className: "ed-pm").First(); if (pm != null) NavManette.SortieChamp(de, pm, au);
            var lr = El(g, "ligne", "opt-l");
            var lt = El(lr, "col"); lt.style.flexGrow = 1; lt.style.flexShrink = 1; lt.style.marginRight = 16;
            L(lt, T("u.ed.p.libres"), "gras"); L(lt, T("u.ed.p.libres.d"), "petit", "mute");
            var sw = B(lr, "", () => { p.RemplacerLibres = !p.RemplacerLibres; Changer(); Rafraichir(); }, "sw"); if (p.RemplacerLibres) sw.AddToClassList("on"); El(sw, "sw-i");

            var err = p.Valider();
            L(g, err.Count == 0 ? T("u.ed.valide") : T("u.ed.invalide", ("n", err.Count)), err.Count == 0 ? "ed-bon" : "ed-mauvais").style.marginTop = 12;
            if (err.Count > 0) { var c = El(g, "ed-err"); foreach (var e in err.Take(8)) L(c, "• " + e.Texte(), "petit").enableRichText = false; }
            var act = El(g, "ligne", "ed-act");
            var enr = B(act, T("u.ed.enregistrer"), () =>
            {
                if (p.Valider().Count > 0) { j.Toast(T("u.ed.t.invalide")); return; }
                var f = PacksLocaux.Enregistrer(p); if (f != null) { fichierOuvert = f; modifie = false; j.Toast(T("u.ed.t.enregistre")); } else j.Toast(T("u.ed.t.erreur"));
                Rafraichir();
            }, "go");
            B(act, T("u.ed.exporter"), () =>
            {
                if (p.Valider().Count > 0) { j.Toast(T("u.ed.t.invalide")); return; }
                var f = PacksLocaux.Exporter(p); j.Toast(f != null ? T("u.ed.t.exporte", ("f", System.IO.Path.GetFileName(f))) : T("u.ed.t.erreur"));
            }, "btn");
            // Workshop : désactivé tant que Tim n'a pas l'avis juridique (docs/JURIDIQUE.md, « Workshop et contenus des joueurs »)
            var ws = B(act, T("u.ed.workshop"), null, "btn", "g"); ws.SetEnabled(false);
            L(g, T("u.ed.workshop.d"), "tiny").style.whiteSpace = WhiteSpace.Normal;

            var d = El(rx, "carte", "rx-d"); d.style.width = 470;
            Regie.Titre(d, T("u.ed.fichiers"));
            var nv = El(d, "ligne");
            B(nv, T("u.ed.vide"), () => { Pack = Neuf(); fichierOuvert = null; modifie = false; Rafraichir(); }, "btn", "g", "s");
            B(nv, T("u.ed.origine"), () =>
            {
                // copie d'un monde inventé neuf (graine du monde de l'accueil), sans toucher au monde en cours
                var c = new Carriere(j.GraineMonde); c.NewWorld();
                Pack = PackMonde.DepuisMonde(c.S, "monde-origine", T("u.ed.origine.nom")); fichierOuvert = null; modifie = true; Rafraichir();
            }, "btn", "g", "s").style.marginLeft = 8;
            L(d, T("u.ed.mes.packs"), "champ-l").style.marginTop = 12;
            var packs = PacksLocaux.Packs();
            if (packs.Count == 0) L(d, T("u.ed.aucun.pack"), "petit", "mute");
            foreach (var f in packs.Take(12))
            {
                var ff = f;
                var b = B(d, "", () =>
                {
                    if (ff.Pack == null) { j.Toast(ff.Erreurs.FirstOrDefault()?.Texte() ?? T("u.ed.t.erreur")); return; }
                    Pack = ff.Pack; fichierOuvert = ff.Chemin; modifie = false; Sel = null; Rafraichir();
                }, "gx-l");
                if (ff.Chemin == fichierOuvert) b.AddToClassList("on");
                var n = El(b, "col"); n.style.flexGrow = 1;
                L(n, ff.Pack?.Nom ?? ff.Nom, "gras");
                L(n, ff.Pack != null ? T("u.ed.resume", ("c", ff.Pack.Clubs.Count), ("j", ff.Pack.Joueurs.Count), ("v", ff.Pack.Version)) : ff.Nom, "tiny");
                L(b, ff.Valide ? T("u.ed.ok.court") : T("u.ed.ko.court", ("n", ff.Erreurs.Count)), "tag").style.marginLeft = 8;
            }

            L(d, T("u.ed.import"), "champ-l").style.marginTop = 14;
            L(d, T("u.ed.import.d"), "tiny").style.whiteSpace = WhiteSpace.Normal;
            var imp = PacksLocaux.AImporter();
            if (imp.Count == 0) L(d, T("u.ed.import.aucun"), "petit", "mute").style.marginTop = 4;
            foreach (var f in imp.Take(6))
            {
                var ff = f;
                var b = B(d, "", () => Avertissement(ff), "gx-l");
                var n = El(b, "col"); n.style.flexGrow = 1;
                L(n, ff.Pack?.Nom ?? ff.Nom, "gras"); L(n, ff.Nom, "tiny");
                L(b, ff.Valide ? T("u.ed.importer") : T("u.ed.ko.court", ("n", ff.Erreurs.Count)), "tag");
            }
            var od = El(d, "ligne"); od.style.marginTop = 12;
            B(od, T("u.ed.dossier"), () => PacksLocaux.OuvrirDossier(PacksLocaux.Dossier), "btn", "g", "s");
            B(od, T("u.ed.dossier.import"), () => PacksLocaux.OuvrirDossier(PacksLocaux.DossierImport), "btn", "g", "s").style.marginLeft = 8;
            L(d, PacksLocaux.Court(PacksLocaux.Dossier), "tiny", "sv-chemin").style.marginTop = 6;
            NavManette.FocusDiffere(enr);
        }

        /// <summary>
        /// Avant d'importer un pack fait par quelqu'un d'autre : rappel des règles de contenu (pas de vrais noms ni logos), puis validation.
        /// Un pack invalide n'est jamais importé : ses erreurs sont listées.
        /// </summary>
        public static void Avertissement(PacksLocaux.Fichier f)
        {
            var j = Jeu.I;
            var box = Fenetre.Ouvrir(null, "ed-fen");
            Fenetre.Tete(box, T("u.ed.av.titre"));
            L(box, T("u.ed.av.p1"), "petit").style.whiteSpace = WhiteSpace.Normal;
            L(box, T("u.ed.av.p2"), "petit").style.whiteSpace = WhiteSpace.Normal;
            L(box, T("u.ed.av.p3"), "petit", "mute").style.whiteSpace = WhiteSpace.Normal;
            L(box, f.Nom + (f.Pack != null && !string.IsNullOrEmpty(f.Pack.Auteur) ? " · " + T("u.ed.par", ("a", f.Pack.Auteur)) : ""), "tiny").style.marginTop = 10;
            if (!f.Valide)
            {
                var c = El(box, "ed-err"); c.style.marginTop = 8;
                L(c, T("u.ed.invalide", ("n", f.Erreurs.Count)), "ed-mauvais");
                foreach (var e in f.Erreurs.Take(8)) L(c, "• " + e.Texte(), "petit").enableRichText = false;
            }
            var l = El(box, "ligne"); l.style.marginTop = 14;
            B(l, T("u.ed.av.annuler"), Fenetre.Fermer, "btn", "g");
            Sp(l);
            var ok = B(l, T("u.ed.av.ok"), () =>
            {
                var r = PacksLocaux.Importer(f);
                Fenetre.Fermer();
                if (r == null) { j.Toast(T("u.ed.t.invalide")); return; }
                Pack = f.Pack; fichierOuvert = r; modifie = false; j.Toast(T("u.ed.t.importe")); j.Afficher(new EditeurMonde(), false);
            }, "go");
            ok.SetEnabled(f.Valide);
        }
    }

    /// <summary>Aperçu de livrée : une voiture de profil, carrosserie, motif dans la seconde couleur, accent sur la vitre.</summary>
    public sealed class ApercuLivree : VisualElement
    {
        readonly Color c0, c1, c2; readonly string motif;

        public ApercuLivree(string a, string b, string c, string motif)
        {
            c0 = Dessin.Couleur(a, Dessin.Club); c1 = Dessin.Couleur(b, Dessin.Bleu); c2 = Dessin.Couleur(c, new Color(.62f, .79f, 1f, .7f)); this.motif = motif ?? "uni";
            style.height = 110; style.flexShrink = 0; style.marginTop = 6; pickingMode = PickingMode.Ignore;
            generateVisualContent += Dessiner;
        }

        void Dessiner(MeshGenerationContext mgc)
        {
            var r = contentRect; if (r.width < 40) return;
            float s = Mathf.Min(r.width / 340f, r.height / 110f);
            Vector2 o = new Vector2((r.width - 300 * s) / 2, 6 * s);
            Vector2 P(float x, float y) => o + new Vector2(x, y) * s;
            var p = mgc.painter2D;
            void Corps()
            {
                p.BeginPath(); p.MoveTo(P(10, 74)); p.LineTo(P(30, 34)); p.BezierCurveTo(P(36, 22), P(48, 16), P(64, 15)); p.LineTo(P(180, 8));
                p.BezierCurveTo(P(204, 8), P(222, 16), P(236, 28)); p.LineTo(P(268, 52)); p.BezierCurveTo(P(282, 54), P(292, 62), P(292, 74)); p.LineTo(P(292, 88)); p.LineTo(P(10, 88)); p.ClosePath();
            }
            p.fillColor = c0; Corps(); p.Fill();
            // motif (seconde couleur), dessiné dans les limites de la carrosserie
            p.fillColor = c1;
            switch (motif)
            {
                case "bandes":
                    foreach (var y in new[] { 48f, 62f }) { p.BeginPath(); p.MoveTo(P(22, y)); p.LineTo(P(290, y)); p.LineTo(P(290, y + 7)); p.LineTo(P(18, y + 7)); p.ClosePath(); p.Fill(); }
                    break;
                case "chevrons":
                    for (int i = 0; i < 4; i++) { float x = 90 + i * 34; p.BeginPath(); p.MoveTo(P(x, 44)); p.LineTo(P(x + 18, 66)); p.LineTo(P(x, 88)); p.LineTo(P(x - 12, 88)); p.LineTo(P(x + 6, 66)); p.LineTo(P(x - 12, 44)); p.ClosePath(); p.Fill(); }
                    break;
                case "damier":
                    for (int i = 0; i < 6; i++) for (int k = 0; k < 3; k++) if ((i + k) % 2 == 0) { float x = 200 + i * 15, y = 44 + k * 14; p.BeginPath(); p.MoveTo(P(x, y)); p.LineTo(P(x + 15, y)); p.LineTo(P(x + 15, y + 14)); p.LineTo(P(x, y + 14)); p.ClosePath(); p.Fill(); }
                    break;
                case "degrade":
                    for (int i = 0; i < 12; i++) { float x = 10 + i * 24; p.fillColor = Color.Lerp(c0, c1, i / 11f); p.BeginPath(); p.MoveTo(P(x, 60)); p.LineTo(P(x + 25, 60)); p.LineTo(P(x + 25, 88)); p.LineTo(P(x, 88)); p.ClosePath(); p.Fill(); }
                    break;
            }
            p.strokeColor = new Color(1, 1, 1, .5f); p.lineWidth = 2 * s; p.lineJoin = LineJoin.Round; Corps(); p.Stroke();
            p.fillColor = c2;
            p.BeginPath(); p.MoveTo(P(72, 22)); p.LineTo(P(178, 16)); p.BezierCurveTo(P(194, 16), P(208, 22), P(218, 30)); p.LineTo(P(230, 40)); p.LineTo(P(56, 40)); p.ClosePath(); p.Fill();
            foreach (var x in new[] { 72f, 236f })
            {
                p.fillColor = new Color32(0x0a, 0x0d, 0x14, 0xff); p.BeginPath(); p.Arc(P(x, 90), 20 * s, 0, 360); p.Fill();
                p.fillColor = Dessin.A(c1, .8f); p.BeginPath(); p.Arc(P(x, 90), 7 * s, 0, 360); p.Fill();
            }
        }
    }
}
