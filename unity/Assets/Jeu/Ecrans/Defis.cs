using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kickdrive.Coeur.Carriere;
using Kickdrive.Coeur.Commun;
using UnityEngine;
using UnityEngine.UIElements;
using static Kickdrive.Ecrans.Ui;

namespace Kickdrive.Ecrans
{
    /// <summary>
    /// P22 (#428) : outils communs des défis : meilleurs scores locaux (defis.json, jamais envoyés en ligne), textes des paliers,
    /// lancement d'un code, encart de suivi sur le Bureau.
    /// </summary>
    public static class DefisUi
    {
        public static string FichierRecords => Path.Combine(Jeu.DossierSauvegarde, "defis.json");
        static RecordsDefis records;

        public static RecordsDefis Records()
        {
            if (records != null) return records;
            try { records = RecordsDefis.Lire(File.Exists(FichierRecords) ? File.ReadAllText(FichierRecords) : null); }
            catch (Exception e) { Debug.LogWarning("Records des défis illisibles : " + e.Message); records = new RecordsDefis(); }
            return records;
        }

        public static void SauverRecords()
        {
            if (Jeu.I != null && Jeu.I.ModeCapture) return;
            try { File.WriteAllText(FichierRecords, Records().Ecrire()); }
            catch (Exception e) { Debug.LogWarning("Records des défis : " + e.Message); }
        }

        public static string CleRecord(EtatScenario sc) => sc.Hebdo != null ? "semaine:" + sc.Hebdo : sc.Id;

        public static string Titre(DefScenario d) => T("coeur.df." + d.Id);
        public static string Titre(int i) => Titre(Carriere.SCENARIOS[i]);
        public static string Modif(int m) => T("coeur.df.mod." + Carriere.MODIFICATEURS[Math.Max(0, Math.Min(Carriere.MODIFICATEURS.Length - 1, m))]);
        public static string NomMedaille(int m) => T("u.df.med" + Math.Max(0, Math.Min(3, m)));
        public static string ClasseMedaille(int m) => m >= 3 ? "df-or" : m == 2 ? "df-argent" : m == 1 ? "df-bronze" : "df-aucune";

        public static string TextePalier(Palier p) =>
            p.Mesure == "rang" && p.Seuil <= 1 ? T("u.df.p.rang1") : p.Mesure == "budget" ? T("u.df.p.budget", ("v", Carriere.Eur(p.Seuil))) : T("u.df.p." + p.Mesure, ("v", p.Seuil));

        public static string Valeur(string mesure, double v)
        {
            switch (mesure)
            {
                case "rang": return v <= 1 ? T("u.df.v.rang1") : T("u.df.v.rang", ("v", v));
                case "pts": return T("u.df.v.pts", ("v", v));
                case "budget": return Carriere.Eur(v);
                case "titres": return T("u.df.v.titres", ("v", v));
                case "conf": return T("u.df.v.conf", ("v", v));
                case "jeunes": return T("u.df.v.jeunes", ("v", v));
                default: return v >= 1 ? T("u.df.v.oui") : T("u.df.v.non");
            }
        }

        public static string Duree(int semaines) => semaines >= 41 ? T("u.df.duree.2s") : semaines >= 20 ? T("u.df.duree.1s") : T("u.df.duree.sem", ("n", semaines));

        /// <summary>Pastille de médaille (rond coloré et son nom court).</summary>
        public static VisualElement Pastille(VisualElement parent, int m, bool grande = false)
        {
            var e = El(parent, "df-pastille", ClasseMedaille(m));
            if (grande) e.AddToClassList("df-grande");
            L(e, m > 0 ? "★" : "–", "df-pastille-i");
            return e;
        }

        static string Manager() { Profil.Charger(); return Profil.Ps != "" ? Profil.Ps : T("acc.manager"); }

        /// <summary>Lance un code : la carrière en cours (s'il y en a une) est gardée en copie, puis remplacée après confirmation.</summary>
        public static void Lancer(CodeDefi code, string hebdo)
        {
            var j = Jeu.I;
            Action go = () =>
            {
                Fenetre.Fermer();
                try { if (File.Exists(Jeu.Fichier)) File.Copy(Jeu.Fichier, Jeu.Ancienne, true); } catch (Exception e) { Debug.LogWarning(e.Message); }
                var c = Carriere.DemarrerScenario(code, Manager(), hebdo);
                j.Installer(c.S); j.Sauver();
                j.Toast(T("u.df.lance", ("s", Titre(code.Scenario))));
                j.Afficher(new Bureau());
            };
            if (!j.CarriereEnCours) { go(); return; }
            var box = Fenetre.Ouvrir(null, "df-confirm");
            Fenetre.Tete(box, T("u.df.remplacer.t"));
            L(box, T("u.df.remplacer.d", ("c", j.C.U()?.Name ?? "")), "para");
            var l = El(box, "ligne"); l.style.marginTop = 16;
            Sp(l);
            B(l, T("u.df.annuler"), Fenetre.Fermer, "btn", "g").style.marginRight = 10;
            B(l, T("u.df.commencer") + "  →", go, "go");
        }

        /* ---------- Bureau : suivi des objectifs du scénario ---------- */
        public static void Encart(VisualElement parent, Carriere C)
        {
            var sc = C.S.Scen; if (sc == null || !sc.EnCours) return;
            var def = Carriere.Scenario(sc.Id); if (def == null) return;
            var c = El(parent, "carte", "df-encart");
            var t = Regie.Titre(c, T("u.df.encart", ("s", Titre(def))));
            int r = C.SemainesRestantes();
            L(t, T("u.df.restent", ("n", r)), "tag", r <= 3 ? "etat-warn" : "etat-good");
            if (sc.Mod > 0) L(c, T("u.df.modif", ("m", Modif(sc.Mod))), "tiny").style.marginBottom = 6;
            var lignes = El(c, "df-paliers", "df-paliers-l");
            foreach (var s in C.SuiviScenario()) LignePalier(lignes, s);
            foreach (var (cle, seuil, v, ok) in C.ContraintesScenario())
            {
                var e = El(c, "ligne", "df-contrainte"); if (!ok) e.AddToClassList("bad");
                L(e, (ok ? "✓ " : "✕ ") + T("u.df.c." + cle, ("v", cle == "faillite" ? Carriere.Eur(seuil) : Kickdrive.Coeur.Commun.JsonNombre.EnTexte(seuil))), "petit").style.flexGrow = 1;
                L(e, cle == "faillite" ? Carriere.Eur(v) : Kickdrive.Coeur.Commun.JsonNombre.EnTexte(v), "petit", "gras");
            }
            var bas = El(c, "ligne"); bas.style.marginTop = 8;
            L(bas, T("u.df.code") + " " + sc.Code, "tiny");
            Sp(bas);
            B(bas, T("u.df.abandon"), () => Abandonner(C), "btn", "g", "s", "df-abandon");
        }

        /// <summary>Un palier : en cours, horloge et « Actuellement » ; scénario fini (<paramref name="fini"/>), ✓ ou ✗ et « Final ».</summary>
        public static void LignePalier(VisualElement parent, SuiviPalier s, bool fini = false)
        {
            var e = El(parent, "ligne", "df-palier"); if (s.Ok) e.AddToClassList("ok");
            Pastille(e, s.Niveau);
            var x = El(e, "col"); x.style.flexGrow = 1; x.style.flexShrink = 1; x.style.marginLeft = 10;
            L(x, NomMedaille(s.Niveau) + " · " + TextePalier(s.P), "petit", "gras");
            L(x, T(fini ? "u.df.final" : "u.df.actuel", ("v", Valeur(s.P.Mesure, s.Valeur))), "tiny");
            L(e, s.Ok ? "✓" : fini ? "✗" : "◷", "df-coche", s.Ok ? "good" : fini ? "bad" : "mute");
        }

        static void Abandonner(Carriere C)
        {
            var box = Fenetre.Ouvrir(null, "df-confirm");
            Fenetre.Tete(box, T("u.df.abandon.t"));
            L(box, T("u.df.abandon.d"), "para");
            var l = El(box, "ligne"); l.style.marginTop = 16; Sp(l);
            B(l, T("u.df.annuler"), Fenetre.Fermer, "btn", "g").style.marginRight = 10;
            B(l, T("u.df.abandon"), () => { Fenetre.Fermer(); C.AbandonnerScenario(); Jeu.I.Sauver(); Jeu.I.Afficher(new ResultatDefi()); }, "go");
        }
    }

    /// <summary>
    /// P22 : écran des défis, depuis l'accueil. Liste des 8 scénarios (difficulté, médaille obtenue), défi de la semaine mis en avant,
    /// saisie d'un code, fiche d'un scénario (récit, situation, paliers, code à copier, nouvelle graine), puis lancement.
    /// </summary>
    public sealed class DefisEcran : Ecran
    {
        /// <summary>« liste » ou « fiche ».</summary>
        public static string Vue = "liste";
        /// <summary>Code de la fiche ouverte (scénario, modificateur, graine) et clé du défi de la semaine s'il s'agit de lui.</summary>
        public static CodeDefi Sel;
        public static string SelHebdo;
        static string saisie = "", erreur;
        static Carriere apercu; static string apercuCode;

        /// <summary>Captures : texte tapé dans le champ du code, validé comme par le bouton.</summary>
        public static void Saisir(string texte) { saisie = texte ?? ""; erreur = null; Carriere.LireCode(saisie, out erreur); }

        public static void Ouvrir(CodeDefi code, string hebdo)
        {
            Sel = code; SelHebdo = hebdo; Vue = "fiche"; Jeu.I.Afficher(new DefisEcran());
        }

        /// <summary>Échap ou B : de la fiche à la liste, de la liste à l'accueil.</summary>
        public void Retour()
        {
            if (Vue == "fiche") { Vue = "liste"; Jeu.I.Afficher(new DefisEcran()); }
            else Jeu.I.Afficher(new Accueil());
        }

        static Carriere Apercu(CodeDefi code, string hebdo)
        {
            if (apercu == null || apercuCode != code.Texte) { apercu = Carriere.DemarrerScenario(code, T("acc.manager"), hebdo); apercuCode = code.Texte; }
            return apercu;
        }

        public override VisualElement Construire()
        {
            var racine = El("plein");
            racine.Add(new FondArene());
            // passe interface 6 (jury : « supprimer le grand vide et le filigrane DÉFIS ») : plus de mot géant ; la grille remplit la hauteur
            // jury 11 (n° 70) : l'en-tête maison (petit logo + titre) ne ressemblait à aucun autre écran : même en-tête que les
            // Paramètres hors carrière (fil d'Ariane, question, actions à droite sur la ligne), puis le titre de l'écran.
            // passe 14 : la ligne d'en-tête est posée hors de la zone de contenu, comme aux Paramètres (filet sur toute la largeur,
            // mêmes marges de 28 et même hauteur), et la zone garde ses marges d'écran de 40 px réels
            var sous = El(racine, "sous", "ea-df-sous");
            var zone = El(racine, "df");
            var ar = El(sous, "ligne", "ariane");
            L(ar, T("u.crea.menu").ToUpperInvariant(), "ariane-r");
            L(ar, " · " + T("u.ea.df.ariane").ToUpperInvariant(), "ariane-o");
            if (Vue == "fiche" && Sel != null && Sel.Scenario >= 0 && Sel.Scenario < Carriere.SCENARIOS.Length)
                L(ar, " · " + DefisUi.Titre(Sel.Scenario).ToUpperInvariant(), "ariane-o");
            L(sous, T(Vue == "fiche" ? "u.ea.df.q.fiche" : "u.ea.df.q"), "question");
            Sp(sous);
            if (Vue == "fiche") B(sous, "←  " + T("u.df.retour"), Retour, "btn", "g", "s", "ea-opt-retour").style.marginRight = 8;
            B(sous, T("u.crea.menu"), () => Jeu.I.Afficher(new Accueil()), "btn", "g", "s", "ea-opt-retour");
            L(zone, T("u.df.titre"), "titre", "ea-df-h1");
            var sv = Composants.Defilement(zone, "df-defile"); // défilement signalé (fondu et barre fine), plus de barre native
            if (sv is ScrollView dsv) Densite.Sur(dsv, "defis-" + Vue); // passe 15 (jury 13) : pli propre (rangée entière ou sous le pli)
            if (Vue == "fiche" && Sel != null) Fiche(sv);
            else Liste(sv);
            return racine;
        }

        /* ---------- liste ---------- */
        void Liste(VisualElement p)
        {
            var R = DefisUi.Records();
            var duo = El(p, "ligne-haut", "df-duo");
            var g = El(duo, "df-g");
            // défi de la semaine
            var hb = Carriere.DefiDeLaSemaine(DateTime.UtcNow);
            var def = Carriere.SCENARIOS[hb.Code.Scenario];
            var sem = El(g, "carte", "df-semaine");
            var st = El(sem, "ligne");
            L(st, T("u.df.semaine", ("n", hb.Semaine), ("a", hb.Annee)).ToUpperInvariant(), "b-surtitre");
            Sp(st);
            var rs = R.De("semaine:" + hb.Cle);
            if (rs != null) { DefisUi.Pastille(st, rs.Medaille); L(st, DefisUi.NomMedaille(rs.Medaille), "petit").style.marginLeft = 6; }
            L(sem, DefisUi.Titre(def), "titre");
            L(sem, T("u.df.modif", ("m", DefisUi.Modif(hb.Code.Mod))), "petit", "df-modif");
            // passe 27 (jury 26 : moins de texte d'aide visible) : « même défi pour tous, sans connexion » passe en infobulle de la carte ;
            // le titre et le code restent le point focal
            sem.tooltip = T("u.df.semaine.d");
            var sb = El(sem, "ligne"); sb.style.marginTop = 10;
            L(sb, hb.Code.Texte, "df-code");
            Sp(sb);
            B(sb, T("u.df.voir"), () => Ouvrir(hb.Code, hb.Cle), "btn", "g").style.marginRight = 10;
            var go = B(sb, T("u.df.relever") + "  →", () => DefisUi.Lancer(hb.Code, hb.Cle), "go", "df-relever");
            NavManette.FocusDiffere(go);

            // les 8 scénarios : grille 4 × 2 de cartes illustrées (bandeau à la couleur de la difficulté, pictogramme du récit),
            // difficulté en 5 pastilles de 10 px et badge coloré, médaille en pastille avec infobulle (plus de « – » muet)
            Composants.Section(g, T("u.df.scenarios")).style.marginTop = 24;
            var grille = El(g, "df-grille", "ea-df-grille");
            for (int i = 0; i < Carriere.SCENARIOS.Length; i++)
            {
                int k = i; var d = Carriere.SCENARIOS[i]; var rec = R.De(d.Id);
                var b = B(grille, "", () => Ouvrir(Carriere.LireCode(Carriere.CodeNeuf(k, k * 7919 + 1), out _), null), "df-carte", "ea-df-carte");
                b.Add(new BandeauDefi(d.Difficulte, IconeScenario(d.Id), i + 1));
                var corps = El(b, "col", "ea-df-corps");
                Composants.Ellipse(L(corps, DefisUi.Titre(d), "df-carte-t"));
                L(corps, T("u.reg." + d.Region) + " · " + DefisUi.Duree(d.Duree), "t-legende");
                Difficulte(corps, d.Difficulte);
                var pied = El(corps, "ligne", "ea-df-pied");
                var med = DefisUi.Pastille(pied, rec?.Medaille ?? 0);
                med.tooltip = rec != null && rec.Medaille > 0 ? T("u.df.record", ("m", DefisUi.NomMedaille(rec.Medaille))) : T("u.ea.df.med.aucune");
                L(pied, rec != null ? T("u.df.record", ("m", DefisUi.NomMedaille(rec.Medaille))) : T("u.df.jamais"), "t-legende", rec != null && rec.Medaille > 0 ? "good" : "mute").style.marginLeft = 8;
            }

            // code de défi
            var d2 = El(duo, "df-d");
            var cc = El(d2, "carte");
            Regie.Titre(cc, T("u.df.code.t"));
            // passe 27 : l'explication du code tient sur une ligne courte ; la phrase complète en infobulle de la carte
            L(cc, T("u.ea.df.code.d.c"), "mute", "petit", "t-retour").tooltip = T("u.df.code.d");
            cc.tooltip = T("u.df.code.d");
            var champ = new TextField { value = saisie, maxLength = 14 }; champ.AddToClassList("champ"); champ.style.marginTop = 10;
            Composants.Exemple(champ, "KD-XXXX-XXXX"); cc.Add(champ);
            champ.RegisterValueChangedCallback(e => saisie = e.newValue ?? "");
            var lancer = B(cc, T("u.df.code.btn"), () =>
            {
                var code = Carriere.LireCode(saisie, out var err);
                if (code == null) { erreur = err; Rafraichir(); return; }
                erreur = null; Ouvrir(code, null);
            }, "go"); lancer.style.marginTop = 10;
            NavManette.SortieChamp(champ, lancer, go);
            if (erreur != null) L(cc, T("u.df.err." + erreur), "petit", "bad").style.marginTop = 8;
            var mc = El(d2, "carte"); mc.style.marginTop = 12; // jury 8 (n° 79) : la colonne finit au bas de la grille
            Regie.Titre(mc, T("u.df.medailles"));
            int n = Carriere.SCENARIOS.Sum(x => R.De(x.Id)?.Medaille ?? 0);
            var lm = El(mc, "ligne");
            L(lm, Composants.Tab(n + " / " + Carriere.SCENARIOS.Length * 3), "t-ecran");
            // jury 6 : « médailles sur les 8 scénari » coupé : la légende passe à la ligne dans la carte
            var lmd = L(lm, T("u.df.medailles.d"), "tiny", "t-retour"); lmd.style.marginLeft = 12;
            lm.style.alignItems = Align.Center;
            // progression vers les 24 médailles (barre de 6 px qui se remplit, comme les jauges du système de design)
            var pr = El(mc, "ea-barre"); var pf = El(pr, "ea-barre-r"); pf.style.width = Length.Percent(100f * n / Math.Max(1, Carriere.SCENARIOS.Length * 3));
            var cm = El(mc, "ligne"); cm.style.marginTop = 12;
            for (int m = 3; m >= 1; m--) { int nb = Carriere.SCENARIOS.Count(x => (R.De(x.Id)?.Medaille ?? 0) == m); DefisUi.Pastille(cm, m).tooltip = DefisUi.NomMedaille(m); L(cm, "× " + nb, "t-corps", "t-num").style.marginLeft = 6; El(cm).style.width = 16; }
            L(mc, T("u.df.local"), "tiny").style.marginTop = 10;

            // jury 6 : la colonne de droite était vide sur 330 px : le prochain scénario à relever (le plus facile sans médaille d'or)
            var prochain = Enumerable.Range(0, Carriere.SCENARIOS.Length)
                .Where(x => (R.De(Carriere.SCENARIOS[x].Id)?.Medaille ?? 0) < 3)
                .OrderBy(x => R.De(Carriere.SCENARIOS[x].Id) != null ? 1 : 0).ThenBy(x => Carriere.SCENARIOS[x].Difficulte).ThenBy(x => x)
                .Select(x => (int?)x).FirstOrDefault();
            var pc = El(d2, "carte", "ea-df-prochain"); pc.style.marginTop = 12;
            Regie.Titre(pc, T("u.ea.df.prochain"));
            if (prochain == null) { Composants.EtatVide(pc, "defi", T("u.ea.df.toutor")); return; }
            int kp = prochain.Value; var dp = Carriere.SCENARIOS[kp]; var rp = R.De(dp.Id);
            var lp = El(pc, "ligne", "ea-df-pr-l");
            var ip = new Icone(IconeScenario(dp.Id), 28); ip.style.color = CouleurDifficulte(dp.Difficulte); lp.Add(ip);
            var tp = El(lp, "col", "ea-df-pr-t");
            Composants.Ellipse(L(tp, DefisUi.Titre(dp), "t-corps", "t-fort"));
            L(tp, T("u.reg." + dp.Region) + " · " + DefisUi.Duree(dp.Duree), "t-legende");
            // passe 17 (jury 16, n° 10 : « Prochain défi conseillé » touchait le fondu) : la phrase sous le nom, puis difficulté et
            // « Relever » sur la même rangée (une rangée de moins : la carte finit au-dessus du pli)
            L(pc, rp != null && rp.Medaille > 0 ? T("u.ea.df.viser", ("m", DefisUi.NomMedaille(rp.Medaille + 1))) : T("u.ea.df.premier"), "t-legende", "t-retour");
            var pp = El(pc, "ligne", "ea-df-pr-pied");
            Difficulte(pp, dp.Difficulte);
            Sp(pp);
            B(pp, T("u.ea.df.relever") + " →", () => Ouvrir(Carriere.LireCode(Carriere.CodeNeuf(kp, kp * 7919 + 1), out _), null), "btn", "s", "ea-df-pr-b");
        }

        /// <summary>Pictogramme du récit de chaque scénario (illustration de la carte).</summary>
        static string IconeScenario(string id) => id switch
        {
            "premier" => "carr", "remontee" => "train", "caisses" => "fin", "pepites" => "acad", "sprint" => "comp",
            "vestiaire" => "squad", "favori" => "defi", "dynastie" => "hist", _ => "defi",
        };

        /// <summary>Couleur d'une difficulté (1 à 5) : bleu calme, puis ambre, puis rouge (toujours avec le mot et les pastilles).</summary>
        public static Color CouleurDifficulte(int d) => d <= 1 ? new Color32(0x3f, 0xd6, 0xc6, 0xff) : d == 2 ? new Color32(0x4f, 0x9d, 0xff, 0xff)
            : d == 3 ? new Color32(0xff, 0xc5, 0x3d, 0xff) : d == 4 ? new Color32(0xff, 0x8a, 0x4c, 0xff) : new Color32(0xff, 0x5a, 0x6a, 0xff);

        /// <summary>Difficulté : 5 pastilles de 10 px et un badge au mot (jury : points de 4 px illisibles).</summary>
        static void Difficulte(VisualElement parent, int d)
        {
            var e = El(parent, "ligne", "ea-df-diff");
            var col = CouleurDifficulte(d);
            for (int s = 1; s <= 5; s++)
            {
                var p = El(e, "ea-df-pt");
                if (s <= d) p.style.backgroundColor = col;
            }
            var b = L(e, T("u.df.diff" + d), "t-legende", "ea-df-badge");
            b.style.color = col; b.style.borderTopColor = b.style.borderBottomColor = b.style.borderLeftColor = b.style.borderRightColor = Dessin.A(col, .45f);
            e.tooltip = T("u.ea.df.diff", ("n", d));
        }

        /// <summary>Bandeau illustré d'une carte de scénario : dégradé et halo à la couleur de la difficulté, pictogramme du récit, numéro.</summary>
        sealed class BandeauDefi : VisualElement
        {
            readonly Color c;
            public BandeauDefi(int difficulte, string icone, int numero)
            {
                c = CouleurDifficulte(difficulte); pickingMode = PickingMode.Ignore; AddToClassList("ea-df-bandeau");
                generateVisualContent += mgc =>
                {
                    // jury 10 (n° 58) : le bandeau finissait 14 px avant le bord droit de la carte : contentRect retire le padding
                    // (0 16 px) ; on peint toute la boîte de l'élément
                    var r = new Rect(0, 0, layout.width, layout.height); if (float.IsNaN(r.width) || r.width < 2) return;
                    var fond = new Color(.07f, .09f, .14f, 1);
                    Dessin.Degrade(mgc, r, Color.Lerp(fond, c, .10f), Color.Lerp(fond, c, .26f), Color.Lerp(fond, c, .12f), fond);
                    Dessin.HaloDans(mgc, r, new Vector2(r.width * .82f, r.height * .35f), r.width * .5f, r.height * 1.1f, Dessin.A(c, .22f));
                    Dessin.Degrade(mgc, new Rect(0, r.height - 2, r.width, 2), Dessin.A(c, .9f), Dessin.A(c, .1f), Dessin.A(c, .1f), Dessin.A(c, .9f));
                };
                var ic = new Icone(icone, 32); ic.AddToClassList("ea-df-ic"); ic.style.color = c; Add(ic);
                var n = new Label(numero.ToString("00")); n.AddToClassList("ea-df-num"); Add(n);
            }
        }

        /* ---------- fiche ---------- */
        void Fiche(VisualElement p)
        {
            var code = Sel; var def = Carriere.SCENARIOS[code.Scenario];
            var C = Apercu(code, SelHebdo); var u = C.U(); var S = C.S;
            var duo = El(p, "ligne-haut", "df-duo");
            var g = El(duo, "df-g");
            var c = El(g, "carte", "df-fiche");
            var h = El(c, "ligne");
            L(h, (SelHebdo != null ? T("u.df.semaine.court") : T("u.df.scenario", ("n", code.Scenario + 1))).ToUpperInvariant(), "b-surtitre");
            Sp(h);
            Difficulte(h, def.Difficulte);
            L(c, DefisUi.Titre(def), "titre");
            L(c, T("coeur.df." + def.Id + ".intro", ("c", u.Name)), "para", "df-recit");
            if (code.Mod > 0) L(c, T("u.df.modif", ("m", DefisUi.Modif(code.Mod))) + " — " + T("u.df.mod.d." + Carriere.MODIFICATEURS[code.Mod]), "petit", "df-modif");

            var si = El(g, "carte"); si.style.marginTop = 16;
            Regie.Titre(si, T("u.df.situation"));
            var kp = El(si, "ligne-haut", "df-kpis");
            var ec = El(kp, "df-kpi"); ec.Add(Profil.EcussonDe(C, u, 40)); L(ec, u.Name, "gras").style.marginTop = 6; L(ec, T("u.reg." + u.Region), "tiny");
            Kpi(kp, T("u.df.k.budget"), Carriere.Eur(S.Budget ?? 0));
            Kpi(kp, T("u.df.k.conf"), Math.Round(S.Board.Conf) + " %");
            Kpi(kp, T("u.df.k.niveau"), C.M.TeamOvr(u).ToString());
            Kpi(kp, T("u.df.k.duree"), DefisUi.Duree(def.Duree));
            L(si, T("u.df.trio") + " " + string.Join(" · ", u.Starters.Select(x => { var j = C.Pl(x); return j.Nom + " (" + T("u.df.ans", ("n", j.Age)) + ")"; })), "petit").style.marginTop = 10;
            if (def.Effectif != null) L(si, T("u.df.eff." + def.Effectif), "tiny").style.marginTop = 6;

            var d2 = El(duo, "df-d");
            var pc = El(d2, "carte");
            Regie.Titre(pc, T("u.df.objectifs"));
            for (int i = 0; i < def.Medailles.Length; i++)
            {
                var e = El(pc, "ligne", "df-palier"); DefisUi.Pastille(e, i + 1);
                var x = El(e, "col"); x.style.flexGrow = 1; x.style.flexShrink = 1; x.style.marginLeft = 10;
                L(x, DefisUi.NomMedaille(i + 1), "tiny"); L(x, DefisUi.TextePalier(def.Medailles[i]), "petit", "gras");
            }
            L(pc, T("u.df.defaite"), "tiny").style.marginTop = 10;
            L(pc, "• " + T("u.df.c.licencie"), "petit");
            if (def.BudgetMin.HasValue) L(pc, "• " + T("u.df.c.faillite", ("v", Carriere.Eur(def.BudgetMin.Value))), "petit");
            if (def.ConfMin.HasValue) L(pc, "• " + T("u.df.c.confiance", ("v", def.ConfMin.Value)), "petit");
            if (def.JeunesMin > 0) L(pc, "• " + T("u.df.c.jeunes", ("v", def.JeunesMin)), "petit");

            var cc = El(d2, "carte"); cc.style.marginTop = 16;
            Regie.Titre(cc, T("u.df.code.t"));
            var lc = El(cc, "ligne");
            L(lc, code.Texte, "df-code");
            Sp(lc);
            B(lc, T("u.df.copier"), () => { GUIUtility.systemCopyBuffer = code.Texte; Jeu.I.Toast(T("u.df.copie")); }, "btn", "g", "s");
            L(cc, T("u.df.code.partage"), "tiny").style.marginTop = 6;
            var rec = DefisUi.Records().De(SelHebdo != null ? "semaine:" + SelHebdo : def.Id);
            if (rec != null) L(cc, T("u.df.record", ("m", DefisUi.NomMedaille(rec.Medaille))) + " · " + DefisUi.Valeur(def.Score, rec.Score), "petit", "good").style.marginTop = 6;
            var bas = El(d2, "ligne", "df-bas"); bas.style.marginTop = 16;
            if (SelHebdo == null)
                B(bas, T("u.df.graine"), () => { Sel = Carriere.LireCode(Carriere.CodeNeuf(code.Scenario, DateTime.UtcNow.Ticks), out _); Rafraichir(); }, "btn", "g").style.marginRight = 10;
            Sp(bas);
            var go = B(bas, T("u.df.commencer") + "  →", () => DefisUi.Lancer(code, SelHebdo), "go", "df-commencer");
            NavManette.FocusDiffere(go);
        }

        static void Kpi(VisualElement p, string l, string v)
        {
            var k = El(p, "df-kpi");
            L(k, l, "tiny"); L(k, v, "df-kpi-v");
        }
    }

    /// <summary>P22 : fin du scénario : médaille, paliers, score, record local, code à partager.</summary>
    public sealed class ResultatDefi : Ecran
    {
        bool record; bool fait;

        public void Continuer() { Marquer(); Jeu.I.Afficher(new Bureau()); }

        void Marquer() { var sc = Jeu.I.C?.S?.Scen; if (sc != null && !sc.Vu) { sc.Vu = true; Jeu.I.Sauver(); } }

        public override VisualElement Construire()
        {
            var j = Jeu.I; var C = j.C; var sc = C.S.Scen; var def = Carriere.Scenario(sc.Id);
            if (!fait)
            {
                fait = true;
                record = sc.Etat == "victoire" && DefisUi.Records().Proposer(DefisUi.CleRecord(sc), sc.Medaille, sc.Score, Carriere.MoinsMieux(def.Score), sc.Code);
                if (record) DefisUi.SauverRecords();
            }
            var racine = El("plein");
            racine.Add(new FondArene());
            var zone = El(racine, "df", "df-resultat");
            var box = El(zone, "verre", "df-res-box");
            L(box, (sc.Hebdo != null ? T("u.df.semaine.court") : T("u.df.titre")).ToUpperInvariant(), "b-surtitre");
            L(box, DefisUi.Titre(def), "titre");
            var mid = El(box, "ligne-haut"); mid.style.marginTop = 10;
            var mg = El(mid, "df-res-med");
            DefisUi.Pastille(mg, sc.Medaille, true);
            L(mg, DefisUi.NomMedaille(sc.Medaille).ToUpperInvariant(), "df-res-nom", DefisUi.ClasseMedaille(sc.Medaille));
            var x = El(mid, "col"); x.style.flexGrow = 1; x.style.flexShrink = 1; x.style.marginLeft = 24;
            bool gagne = sc.Etat == "victoire";
            L(x, gagne ? T("u.df.victoire") : T("u.df.defaite.t"), "titre-2", gagne ? "good" : "bad");
            L(x, gagne ? T("coeur.df.fin.med" + sc.Medaille) : T("coeur.df.perdu." + (sc.Raison ?? "objectif")), "para");
            if (record) L(x, "★ " + T("u.df.nouveaurecord"), "petit", "good", "gras").style.marginTop = 6;
            L(x, T("u.df.score", ("v", DefisUi.Valeur(def.Score, sc.Score))), "petit").style.marginTop = 6;
            var pl = El(box, "df-paliers"); pl.style.marginTop = 14;
            foreach (var s in C.SuiviScenario()) DefisUi.LignePalier(pl, s, true);
            var lc = El(box, "ligne"); lc.style.marginTop = 12;
            L(lc, T("u.df.code"), "tiny"); L(lc, sc.Code, "df-code").style.marginLeft = 8;
            Sp(lc);
            B(lc, T("u.df.copier"), () => { GUIUtility.systemCopyBuffer = sc.Code; j.Toast(T("u.df.copie")); }, "btn", "g", "s");
            L(box, T("u.df.res.partage"), "tiny").style.marginTop = 6;
            var bas = El(box, "ligne"); bas.style.marginTop = 18;
            B(bas, T("u.df.autres"), () => { Marquer(); DefisEcran.Vue = "liste"; j.Afficher(new DefisEcran()); }, "btn", "g");
            Sp(bas);
            var go = B(bas, T("u.df.continuer") + "  →", Continuer, "go");
            NavManette.FocusDiffere(go);
            return racine;
        }
    }
}
