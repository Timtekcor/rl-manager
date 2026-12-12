using System;
using System.IO;
using Kickdrive.Coeur.Carriere;
using Kickdrive.Coeur.Commun;
using UnityEngine;
using UnityEngine.UIElements;
using static Kickdrive.Ecrans.Ui;

namespace Kickdrive.Ecrans
{
    /// <summary>
    /// Réglages : sauvegarde (P6, vOpt du navigateur), affichage (langue, plein écran, animations) et crédits et licences (P7, credits.js).
    /// Ouvert depuis l'accueil ou l'en-tête de la carrière ; Échap ou B revient à l'écran d'avant.
    /// </summary>
    public sealed class Reglages : Ecran
    {
        public static string Onglet = "sauvegarde";
        /// <summary>Captures : partie de l'onglet à amener à l'écran (« interface » : la catégorie Interface, sous la ligne de flottaison).</summary>
        public static string Viser;
        /// <summary>Choix de la colonne Sauvegarde (UI.svSel) et licence ouverte dans Crédits.</summary>
        static string svSel = "cur", licence;
        /// <summary>Capture -ecran reglages -etat vide (passe 28) : colonne « Copie de secours » ouverte et montrée sans copie.</summary>
        public static bool SecoursVideCapture { set { if (value) svSel = "sec"; secoursVide = value; } }
        static bool secoursVide;
        /// <summary>
        /// Passe 29 (jury 28, États : « la carte dit Aucune copie alors que la liste montre la copie ») : UNE source pour la copie de
        /// secours, lue par la liste des fichiers, la carte d'action, le relevé de la partie et le panneau de droite. Nulle si le fichier
        /// manque ou sous la capture -etat vide.
        /// </summary>
        static FileInfo Secours()
        {
            if (secoursVide) return null;
            try { var f = new FileInfo(Jeu.Fichier + ".secours"); return f.Exists ? f : null; } catch { return null; }
        }
        readonly Func<Ecran> retour;
        string arme;

        public Reglages(Func<Ecran> retour) { this.retour = retour; }

        /// <summary>Retour à l'écran d'avant (Échap, bouton B de la manette).</summary>
        public void Fermer() { licence = null; Jeu.I.Afficher(retour()); }

        public override VisualElement Construire()
        {
            var j = Jeu.I;
            bool car = j.CarriereEnCours;
            if (!car && Onglet == "sauvegarde") Onglet = "affichage";
            var racine = El("col", "bureau", "rg-ecran");
            if (car) Regie.Entete(racine, j.C, j.C.U(), null);
            var ec = new ScrollView { verticalScrollerVisibility = ScrollerVisibility.Hidden }; ec.AddToClassList("ecran"); racine.Add(ec);

            var cles = new System.Collections.Generic.List<string>(); var noms = new System.Collections.Generic.List<string>();
            foreach (var (k, n) in new[] { ("sauvegarde", T("u.sv.titre")), ("affichage", T("opt.affichage")), ("credits", T("opt.credits")) })
            {
                if (k == "sauvegarde" && !car) continue;
                cles.Add(k); noms.Add(n);
            }
            int io = Math.Max(0, cles.IndexOf(Onglet));
            // jury 9 (n° 72) : le même en-tête que les autres écrans : fil d'Ariane « PARAMÈTRES · ONGLET », la question, puis la
            // sous-navigation (mêmes boutons que les sous-onglets des rubriques) et Retour, sur la ligne sous la barre
            var sous = El("sous", "ea-opt-sous"); racine.Insert(racine.IndexOf(ec), sous);
            var ar = El(sous, "ligne", "ariane");
            L(ar, T("acc.parametres").ToUpperInvariant(), "ariane-r"); L(ar, " · " + noms[io].ToUpperInvariant(), "ariane-o");
            L(sous, cles[io] == "credits" ? T("u.ea.opt.q.cred") : cles[io] == "sauvegarde" ? T("u.ea.opt.q.sv") : T("u.ea.opt.q.aff"), "question"); // jury 10 (n° 62) : une question par onglet
            Sp(sous);
            var so = El(sous, "ligne", "sous-o");
            for (int i = 0; i < cles.Count; i++)
            {
                int ii = i;
                var b = B(so, noms[i], () => { if (ii == io) return; Onglet = cles[ii]; licence = null; j.Afficher(this, false); }, "onglet", "sous-b");
                if (i == io) b.AddToClassList("on");
            }
            B(so, T("acc.retour"), Fermer, "btn", "g", "s", "ea-opt-retour").style.marginLeft = 16;

            // titre d'écran et sa phrase, comme les autres écrans
            var ph = El(ec, "ligne", "ea-opt-tete");
            // passe 17 (jury 16, n° 10 : section Interface sous le pli) : sur Affichage, quand la densité automatique s'engage, le titre
            // (redit par le fil d'Ariane « PARAMÈTRES · AFFICHAGE ») cède sa place aux cartes
            if (Onglet == "affichage") ph.AddToClassList("ea-opt-tete-aff");
            var pt = El(ph, "col"); pt.style.flexGrow = 1; pt.style.flexShrink = 1;
            // passe 26 (jury 25 : « dense, peu de hiérarchie ») : le titre nomme l'onglet ouvert (le fil d'Ariane dit déjà « Paramètres ») ;
            // la phrase d'aide passe en infobulle du titre
            L(pt, noms[io], "titre").tooltip = T("u.ea.opt.d");

            if (Onglet == "credits") Credits(ec);
            else if (Onglet == "sauvegarde") Sauvegarde(ec);
            else Affichage(ec);
            Regie.Cascade(racine);
            return racine;
        }

        /* ---------- sauvegarde (P6) ---------- */
        static readonly (string k, string t, string d)[] SV =
        {
            ("cur", "u.sv.cur", "u.sv.cur.d"), ("sec", "u.sv.sec", "u.sv.sec.d"), ("code", "u.sv.code", "u.sv.code.d"), ("new", "u.sv.new", "u.sv.new.d")
        };

        void Sauvegarde(VisualElement ec)
        {
            var j = Jeu.I;
            EcransA.Icones();
            var rx = El(ec, "ligne-haut", "ea-opt-cols", "ea-opt-sv");
            // à gauche : les 4 actions en cartes (2 × 2), puis les fichiers de sauvegarde (la moitié basse vide de la capture aaa-5)
            var l = El(rx, "col", "ea-opt-g");
            Composants.Section(l, T("u.sv.que"));
            var grille = El(l, "ea-grille2");
            bool aSecours = Secours() != null;
            foreach (var (k, t, d) in SV)
            {
                var kk = k;
                string ic = k == "cur" ? "ea-disque" : k == "sec" ? "ea-secours" : k == "code" ? "ea-code" : "ea-nouveau";
                // sans copie de secours, l'action « Revenir à la sauvegarde d'avant » est désactivée et le dit (même source que la liste)
                bool off = k == "sec" && !aSecours;
                var ca = EcransA.CarteAction(grille, ic, T(t), off ? T("u.sv.sec.d.absente") : T(d), svSel == k && !off, () => { svSel = kk; arme = null; j.Afficher(this, false); }, k == "new");
                // passe 30 (jury 29, « carte Copie de secours · Absente à griser ») : aspect désactivé franc : grisée, jamais choisie, sans
                // survol (classe ds-cliquable retirée), hors du parcours du focus ; curseur normal (aucun curseur de clic posé)
                if (off)
                {
                    ca.SetEnabled(false); ca.tooltip = T("u.sv.sec.aucune");
                    ca.RemoveFromClassList("ds-cliquable"); ca.AddToClassList("ea-action-off"); ca.focusable = false;
                }
            }
            Fichiers(l);

            var ap = El(rx, "carte", "rx-ap", "ea-opt-d");
            var u = j.C.U(); var S = j.C.S;
            ap.Add(new FondBandeau(u.Col[0], u.Col[1]));
            var h = El(ap, "ligne", "rx-h");
            h.Add(new Ecusson(u.Col[0], u.Col[1], u.Short, 64));
            var hn = El(h, "col"); hn.style.marginLeft = 16; hn.style.flexShrink = 1;
            L(hn, svSel == "cur" ? T("u.sv.cur.sous", ("m", S.Man ?? "")) : T("u.sv." + svSel).ToUpperInvariant(), "b-surtitre");
            Composants.Ellipse(L(hn, u.Name, "titre-2"));

            if (svSel == "cur")
            {
                Stats(ap, S, Jeu.Fichier);
                // jury 8 (n° 61) : 270 px de vide sous la carte : le relevé des écritures (dernière, taille, prochaine, copie de secours)
                var inf = El(ap, "col", "ea-sv-infos");
                FileInfo fc = null, fs = null;
                try { fc = new FileInfo(Jeu.Fichier); if (!fc.Exists) fc = null; } catch { fc = null; }
                fs = Secours();
                Info(inf, T("u.ea.sv.i.derniere"), fc != null ? EcransA.IlYA(fc.LastWriteTime) : T("u.ea.sv.i.pasencore"));
                Info(inf, T("u.ea.sv.i.taille"), fc != null ? EcransA.Taille(fc.Length) : "—");
                Info(inf, T("u.ea.sv.i.prochaine"), T("u.ea.sv.i.prochaine.v", ("w", Regie.NumSemaine(S) + 1)));
                Info(inf, T("u.sv.sec"), fs == null ? T("u.ea.sv.absent") : fc != null && Math.Abs((fs.LastWriteTime - fc.LastWriteTime).TotalMinutes) < 1 ? T("u.ea.sv.memeecr") : EcransA.IlYA(fs.LastWriteTime));
                // passe 26 : la phrase sur l'écriture automatique (redite par « Prochaine écriture automatique ») passe en infobulle du bouton
                var gs = Gros(ap, T("u.sv.maintenant"), () => { j.Sauver(); j.Toast(T("u.sauve")); j.Afficher(this, false); }, true);
                if (gs != null) gs.tooltip = T("u.sv.auto");
                Gros(ap, T("u.sv.dossier"), () => Application.OpenURL("file:///" + Jeu.DossierSauvegarde.Replace('\\', '/')), false);
            }
            else if (svSel == "sec")
            {
                string f = Jeu.Fichier + ".secours"; Partie sec = null;
                try { if (Secours() != null) sec = Coeur.Carriere.Sauvegarde.Lire(File.ReadAllText(f)); } catch { sec = null; }
                if (sec == null) { Composants.EtatVide(ap, "ea-secours", T("u.sv.sec.aucune")); return; }
                Stats(ap, sec, f);
                L(ap, T("u.sv.sec.p"), "t-legende", "t-retour").style.marginTop = 16;
                Gros(ap, arme == "sec" ? T("u.sv.sec.confirmer") : T("u.sv.sec.btn"), () =>
                {
                    if (arme != "sec") { arme = "sec"; j.Afficher(this, false); return; }
                    j.Installer(sec); j.Sauver(); j.Toast(T("u.acc.chargee")); j.Afficher(new Bureau());
                }, true);
            }
            else if (svSel == "code")
            {
                L(ap, T("u.ea.sv.code.p"), "t-legende", "t-retour").style.marginTop = 16;
                var code = new TextField { multiline = true }; code.AddToClassList("champ"); code.style.marginTop = 8; code.style.height = 110;
                Composants.Exemple(code, T("acc.code.ph")); ap.Add(code);
                Gros(ap, T("acc.code.btn"), () =>
                {
                    var p = Coeur.Carriere.Sauvegarde.Lire(code.value ?? "");
                    if (p == null) { j.Toast(T("u.acc.invalide")); return; }
                    j.Installer(p); j.Sauver(); j.Toast(T("u.acc.chargee")); j.Afficher(new Bureau());
                }, true);
                Gros(ap, T("u.sv.copier"), () => { j.C.Sauver(); GUIUtility.systemCopyBuffer = Coeur.Carriere.Sauvegarde.Ecrire(j.C.S); j.Toast(T("u.sv.copie")); }, false);
            }
            else
            {
                L(ap, T("u.sv.new.p"), "t-legende", "t-retour").style.marginTop = 16;
                Gros(ap, arme == "new" ? T("u.sv.new.confirmer") : T("u.sv.new"), () =>
                {
                    if (arme != "new") { arme = "new"; j.Afficher(this, false); return; }
                    j.Sauver();
                    try { if (File.Exists(Jeu.Fichier)) File.Copy(Jeu.Fichier, Jeu.Ancienne, true); } catch (Exception e) { Debug.LogWarning(e.Message); }
                    j.NouvelleCarriere();
                }, false).AddToClassList("rouge");
                if (arme == "new") L(ap, T("u.ea.sv.new.arme"), "t-legende", "ea-attention").style.marginTop = 8;
            }
        }

        /// <summary>
        /// Les fichiers de sauvegarde du dossier (partie en cours, copie de secours, carrière mise de côté) : date relative et taille,
        /// chemin complet en infobulle et bouton « Copier le chemin » (jury : chemin tronqué en 12 px).
        /// </summary>
        void Fichiers(VisualElement l)
        {
            var c = El(l, "carte", "ea-fichiers");
            // jury 7 (n° 80) : « Ouvrir le dossier » une seule fois à l'écran : ici seulement quand le panneau de droite ne l'a pas
            if (svSel == "cur") Composants.Section(c, T("u.ea.sv.fichiers"));
            else Composants.Section(c, T("u.ea.sv.fichiers"), T("u.sv.dossier"), () => Application.OpenURL("file:///" + Jeu.DossierSauvegarde.Replace('\\', '/')));
            foreach (var (f, nom, ic) in new[] { (Jeu.Fichier, T("u.sv.cur"), "ea-disque"), (Jeu.Fichier + ".secours", T("u.sv.sec"), "ea-secours"), (Jeu.Ancienne, T("u.ea.sv.ancienne"), "ea-dossier") })
            {
                // la copie de secours absente (ou sous -etat vide) : ligne masquée, comme le dit la carte d'action (même source)
                if (f == Jeu.Fichier + ".secours" && Secours() == null) continue;
                var r = El(c, "ligne", "ea-fichier");
                r.Add(new Icone(ic, 20));
                var g = El(r, "col", "ea-fichier-n");
                L(g, nom, "t-corps", "t-fort");
                Composants.Ellipse(L(g, Path.GetFileName(f), "t-legende"));
                FileInfo fi = null;
                try { fi = new FileInfo(f); if (!fi.Exists) fi = null; } catch { fi = null; }
                if (fi != null)
                {
                    // jury 11 (n° 68) : « il y a 13 min » cinq fois sur la page : la date d'écriture de la partie et de sa copie est dite une
                    // fois, dans le panneau de droite ; ici en infobulle (la carrière mise de côté garde la sienne, dite nulle part ailleurs)
                    string date = fi.LastWriteTime.ToString("g", System.Globalization.CultureInfo.GetCultureInfo(Langue.Code == "fr" ? "fr-FR" : "en-GB"));
                    if (f == Jeu.Ancienne) L(r, EcransA.IlYA(fi.LastWriteTime), "t-legende", "ea-fichier-q").tooltip = date;
                    else { Sp(r); r.tooltip = date; }
                    L(r, Composants.Tab(EcransA.Taille(fi.Length)), "t-num", "t-legende", "ea-fichier-t");
                }
                // jury 7 (n° 79) : la partie en cours n'est jamais « pas encore créée » : elle tourne, et s'écrit à chaque semaine
                else L(r, f == Jeu.Fichier && Jeu.I.CarriereEnCours ? T("u.ea.sv.encours") : T("u.ea.sv.absent"), "t-legende", "ea-fichier-q").style.unityTextAlign = TextAnchor.MiddleRight;
            }
            // chemin complet (infobulle) et copie dans le presse-papiers
            var ch = El(c, "ligne", "ea-chemin");
            var lc = Composants.Ellipse(L(ch, PacksLocaux.Court(Jeu.DossierSauvegarde, 3), "t-legende")); lc.tooltip = Jeu.DossierSauvegarde; lc.style.flexGrow = 1;
            var cp = B(ch, "", () => { GUIUtility.systemCopyBuffer = Jeu.DossierSauvegarde; Jeu.I.Toast(T("u.ea.sv.chemin.ok")); }, "btn", "g", "s", "ea-btn-ic");
            cp.Add(new Icone("ea-copier", 16)); L(cp, T("u.ea.sv.chemin"));
        }

        /// <summary>Deux KPI de la partie (saison et semaine, solde) avec leur contexte (rang dans la région, date du fichier).</summary>
        static void Stats(VisualElement ap, Partie S, string fichier)
        {
            var s = El(ap, "ligne", "ea-kpis");
            Composants.Kpi(s, S.Season.ToString(), T("sai.saisoncol"), note: T("u.ea.sv.sem", ("w", Regie.NumSemaine(S))));
            string quand = null;
            try { if (File.Exists(fichier)) quand = T("u.ea.sv.ecrit", ("q", EcransA.IlYA(File.GetLastWriteTime(fichier)))); } catch { }
            // jury 8 (n° 60) : le contexte du solde parle du solde (sa date), plus de la sauvegarde ; la date d'écriture du fichier passe
            // sous la saison
            var ks = s.childCount > 0 ? s[s.childCount - 1] : null;
            // jury 11 (n° 68) : la date d'écriture est dite une seule fois (« Dernière écriture », juste dessous)
            if (quand != null && ks?.Q<Label>(className: "ds-kpi-note") is Label kn) kn.text = Typo(T("u.ea.sv.sem", ("w", Regie.NumSemaine(S))) + " · " + T("u.ea.sv.ecrite"));
            Composants.Kpi(s, Carriere.Keur(S.Budget ?? 0), T("fin.solde"), note: T("u.ea.sv.solde.sem", ("w", Regie.NumSemaine(S))));
        }

        static void Info(VisualElement p, string nom, string val)
        {
            var r = El(p, "ligne", "ea-sv-info");
            L(r, nom, "t-legende", "mute").style.flexGrow = 1;
            L(r, val, "t-legende", "t-fort");
        }

        static Button Gros(VisualElement ap, string t, Action a, bool go)
        {
            var b = go ? B(ap, t, a, "go") : B(ap, t, a, "btn", "g");
            b.style.marginTop = 10; b.style.unityTextAlign = TextAnchor.MiddleCenter;
            return b;
        }

        /* ---------- affichage ---------- */
        void Affichage(VisualElement ec)
        {
            var j = Jeu.I;
            EcransA.Icones();
            // passe interface 6 : deux colonnes (image et accessibilité à gauche ; son, interface et partage à droite) au lieu d'une
            // longue liste à défiler ; chaque carte a son surtitre et son pictogramme
            var cols = El(ec, "ligne-haut", "ea-opt-cols");
            var gC = El(cols, "col", "ea-col"); var dC = El(cols, "col", "ea-col", "ea-col-d");
            var c = Carte(gC, "ea-ecran", T("u.ea.opt.image"));
            Ligne(c, "Langue · Language", T("opt.langue.d"), g =>
            {
                var seg = El(g, "seg"); seg.style.width = 300;
                foreach (var (code, nom) in Langue.NOMS)
                {
                    var b = B(seg, nom, () => { Langue.Choisir(code); PlayerPrefs.SetString("langue", code); j.Afficher(this, false); }, "seg-b");
                    if (Langue.Code == code) b.AddToClassList("on");
                }
            });
            Ligne(c, T("opt.affichage"), T("u.opt.ecran.d"), g =>
            {
                var seg = El(g, "seg"); seg.style.width = 300;
                bool plein = Screen.fullScreenMode != FullScreenMode.Windowed;
                foreach (var (p, nom) in new[] { (false, T("opt.fen")), (true, T("opt.plein")) })
                {
                    var pp = p;
                    var b = B(seg, nom, () => { Jeu.PleinEcran(pp); j.Afficher(this, false); }, "seg-b");
                    if (plein == p) b.AddToClassList("on");
                }
            });
            // qualité graphique (P8) : Bas, Moyen, Haut ; le niveau conseillé dépend de la carte graphique
            Ligne(c, T("u.opt.qualite"), T("u.ea.opt.qualite.d", ("n", T("u.opt.qualite." + Spectacle.Qualite.Cles[Spectacle.Qualite.ParDefaut()]))), g =>
            {
                var seg = El(g, "seg"); seg.style.width = 300;
                for (int n = Spectacle.Qualite.Bas; n <= Spectacle.Qualite.Haut; n++)
                {
                    var q = n;
                    var b = B(seg, T("u.opt.qualite." + Spectacle.Qualite.Cles[q]), () => { Spectacle.Qualite.Appliquer(q); j.Afficher(this, false); }, "seg-b");
                    if (Spectacle.Qualite.Niveau == q) b.AddToClassList("on");
                }
            });
            // synchro verticale (4e vérification) : activée par défaut, plafond à la fréquence de l'écran en repli
            Ligne(c, T("u.opt.vsync"), T("u.ea.opt.vsync.d"), g => Interrupteur(g, Spectacle.Qualite.Synchro, v => { Spectacle.Qualite.ChoisirSynchro(v); j.Afficher(this, false); }));
            // jury 11 (n° 42) : Accessibilité était sous le pli : en tête de la colonne de droite ; image, son et interface à gauche
            var ca = Carte(dC, "ea-acces", T("u.ea.opt.acces"));
            Ligne(ca, T("u.opt.anim"), T("u.opt.anim.d"), g => Interrupteur(g, FondArene.Reduit, v => { FondArene.Reduit = v; PlayerPrefs.SetInt("anim-reduites", v ? 1 : 0); j.Accessibilite(); j.Afficher(this, false); }));
            // accessibilité (#413)
            Ligne(ca, T("u.opt.taille"), T("u.opt.taille.d"), g =>
            {
                var seg = El(g, "seg"); seg.style.width = 300;
                for (int n = 0; n < Regie.ECHELLES.Length; n++)
                {
                    var q = n;
                    var b = B(seg, T("u.opt.taille." + n), () => { Regie.Taille = q; PlayerPrefs.SetInt("taille-texte", q); j.Accessibilite(); j.Afficher(this, false); }, "seg-b");
                    if (Regie.Taille == q) b.AddToClassList("on");
                }
            });
            Ligne(ca, T("u.opt.daltonien"), T("u.opt.daltonien.d"), g => Interrupteur(g, Regie.Daltonien, v => { Regie.Daltonien = v; PlayerPrefs.SetInt("daltonien", v ? 1 : 0); j.Accessibilite(); j.Afficher(this, false); }));
            Ligne(ca, T("u.opt.secousse"), T("u.opt.secousse.d"), g => Interrupteur(g, Spectacle.Stade3D.SansSecousse, v => { Spectacle.Stade3D.SansSecousse = v; PlayerPrefs.SetInt("sans-secousse", v ? 1 : 0); j.Afficher(this, false); }));
            if (j.C != null && Conseils.Possible(j.C))
                Ligne(ca, T("u.tuto.revoir"), T("u.tuto.revoir.d"), g => B(g, T("u.tuto.revoir.b"), () => { Conseils.Revoir(j.C); j.Toast(T("u.tuto.revoir.ok")); }, "btn", "s"));
            // son (U4c) : tout couper, volume, sons d'interface
            var cs = Carte(gC, "ea-son", T("opt.son"));
            // passe 16 (jury 15, n° 15 : section Interface sous le pli) : l'interrupteur et le volume sur la même ligne (une ligne de
            // moins par catégorie) ; la description du volume passe en infobulle des pourcentages
            Ligne(cs, T("opt.son"), T("u.ea.opt.son.d"), g =>
            {
                Interrupteur(g, Spectacle.Sons.Actif, v => { Spectacle.Sons.Regler(v, Spectacle.Sons.Volume, Spectacle.Sons.Interface); j.Afficher(this, false); });
                var seg = El(g, "seg", "ea-opt-seg-vol"); seg.tooltip = T("opt.volume") + " · " + T("opt.volume.d");
                foreach (var pc in new[] { 25, 50, 75, 100 })
                {
                    var p = pc;
                    var b = B(seg, p + " %", () => { Spectacle.Sons.Regler(Spectacle.Sons.Actif, p / 100f, Spectacle.Sons.Interface); Spectacle.Sons.I?.Note(660, 660, .12f, .2f); j.Afficher(this, false); }, "seg-b");
                    if (Mathf.RoundToInt(Spectacle.Sons.Volume * 100) == p) b.AddToClassList("on");
                }
            });
            // P26 : catégorie « Interface » : sons d'interface (coupure) et leur volume, à part du son du match
            // passe 15 (jury 13, n° 5 : bloc Partage coupé, vide) : la catégorie Interface (P26) reste nommée, en sous-titre DANS la carte
            // du son (une carte de moins dans la colonne de gauche, les deux colonnes finissent à la même hauteur)
            var ci = El(cs, "col", "ea-opt-sous-cat");
            var cit = El(ci, "ligne", "ea-opt-ct", "ea-opt-ct-sous");
            var cii = new Icone("ea-curseur", 20); cii.AddToClassList("ea-opt-ci"); cit.Add(cii); // jury 10 (n° 60) : un curseur, plus une enveloppe
            Composants.Section(cit, T("u.opt.interface")).style.flexGrow = 1;
            if (Viser == "interface" && ec is ScrollView sv)
            {
                // 5e vérification : la catégorie Interface était sous la ligne de flottaison et la capture ne défilait pas
                Viser = null;
                void Aller(GeometryChangedEvent _) { ci.UnregisterCallback<GeometryChangedEvent>(Aller); sv.ScrollTo(ci); }
                ci.RegisterCallback<GeometryChangedEvent>(Aller);
            }
            Ligne(ci, T("opt.ui"), T("opt.ui.d"), g =>
            {
                Interrupteur(g, Spectacle.Sons.Interface, v => { Spectacle.Sons.Regler(Spectacle.Sons.Actif, Spectacle.Sons.Volume, v); if (v) Spectacle.Sons.Ui("valider"); j.Afficher(this, false); });
                var seg = El(g, "seg", "ea-opt-seg-vol"); seg.tooltip = T("u.opt.volui") + " · " + T("u.opt.volui.d");
                bool off = !(Spectacle.Sons.Interface && Spectacle.Sons.Actif);
                foreach (var pc in new[] { 25, 50, 75, 100 })
                {
                    var p = pc;
                    var b = B(seg, p + " %", () => { Spectacle.Sons.ReglerUi(p / 100f); Spectacle.Sons.Ui("notif"); j.Afficher(this, false); }, "seg-b");
                    if (Mathf.RoundToInt(Spectacle.Sons.VolumeUi * 100) == p) b.AddToClassList("on");
                    // désactivé avec sa raison (jamais un gris muet) : le son ou les sons d'interface sont coupés
                    if (off) Composants.Desactiver(b, T("u.ea.opt.volui.off"));
                }
            });
            // passe 18 (jury 17, n° 6 : ≈ 90 px vides sous Interface, à gauche) : « Clavier et manette » (aide sans commande) quitte
            // Accessibilité pour la catégorie Interface ; les deux colonnes finissent à la même hauteur (dernière carte étirée)
            Ligne(ci, T("u.opt.touches"), T("u.opt.touches.d"), g => { });
            cols.AddToClassList("ea-opt-cols-egales"); cs.AddToClassList("ea-opt-fin");
            // P23 : images et clips à partager (fichiers locaux seulement)
            var cp = Carte(dC, "partage", T("u.ea.opt.partage")); cp.AddToClassList("ea-opt-fin");
            // chemin raccourci (jury 6 : le chemin Windows complet de l'utilisateur s'affichait) ; le chemin complet en infobulle
            // jury 7 (n° 83) : le chemin affiché est celui du jeu (jamais le dossier de travail forcé par une capture)
            var force = Partage.DossierForce; Partage.DossierForce = null; string dossierJeu = Partage.Dossier; Partage.DossierForce = force;
            Ligne(cp, T("partage.opt.dossier"), T("partage.opt.dossier.d", ("d", PacksLocaux.Court(dossierJeu, 2))), g => B(g, T("partage.ouvrir"), () => Partage.OuvrirDossier(), "btn", "g", "s").tooltip = dossierJeu);
            Ligne(cp, T("partage.opt.capture"), T("partage.opt.capture.d"), g => B(g, T("partage.capture.bouton"), () => { Fermer(); Partage.Capturer(); }, "btn", "g", "s"));
            Ligne(cp, T("partage.opt.png"), T("partage.opt.png.d"), g => Interrupteur(g, Partage.ClipPng, v => { Partage.ClipPng = v; j.Afficher(this, false); }));
        }

        /// <summary>Carte de réglages : pictogramme et surtitre (Composants.Section), puis ses lignes.</summary>
        static VisualElement Carte(VisualElement parent, string icone, string titre)
        {
            var c = El(parent, "carte", "opt-c", "ea-opt-carte");
            var t = El(c, "ligne", "ea-opt-ct");
            var ic = new Icone(icone, 20); ic.AddToClassList("ea-opt-ci"); t.Add(ic);
            Composants.Section(t, titre).style.flexGrow = 1;
            return c;
        }

        static void Ligne(VisualElement c, string t, string d, Action<VisualElement> droite)
        {
            var l = El(c, "ligne", "opt-l");
            var g = El(l, "col"); g.style.flexGrow = 1; g.style.flexShrink = 1; g.style.marginRight = 24;
            L(g, t, "t-corps", "t-fort"); L(g, d, "t-legende", "t-retour").tooltip = d;
            droite(El(l, "ligne", "ea-opt-ld")); // la commande de droite garde sa largeur : « Licence », « Ouvrir le dossier » sur une ligne
        }

        static void Interrupteur(VisualElement g, bool on, Action<bool> fixer)
        {
            var b = B(g, "", () => fixer(!on), "sw");
            if (on) b.AddToClassList("on");
            El(b, "sw-i");
        }

        /* ---------- crédits et licences (P7) ---------- */
        void Credits(VisualElement ec)
        {
            var j = Jeu.I;
            if (licence != null)
            {
                var lc = El(ec, "carte");
                bool cc0 = licence == "CC0";
                var t = Regie.Titre(lc, cc0 ? "CC0 1.0 · " + T("u.cred.textures") : "SIL Open Font License 1.1 · " + (licence == "Barlow" ? "Barlow" : "Chakra Petch"));
                B(t, T("opt.fermer"), () => { licence = null; j.Afficher(this, false); }, "btn", "g", "s");
                var txt = Resources.Load<TextAsset>(cc0 ? "Licences/CC0-Textures" : "Licences/OFL-" + licence);
                var l = L(lc, txt != null ? txt.text : "", "cred-lic"); l.enableRichText = false;
                return;
            }
            EcransA.Icones();
            // passe interface 6 : deux colonnes (le jeu et ses polices ; matières, images et vie privée), surtitres de cartes
            var cols = El(ec, "ligne-haut", "ea-opt-cols");
            var gC = El(cols, "col", "ea-col"); var dC = El(cols, "col", "ea-col", "ea-col-d");
            // passe 19 (jury 18, n° 7 : bas du bloc Images dans le fondu à 1600×900) : la colonne de gauche prend le pas de 44 px des
            // matières (.ea-cred) : les trois cartes tiennent au-dessus du pli, à la hauteur de la colonne de droite
            var c = Carte(gC, "info", "Kickdrive Manager"); c.AddToClassList("ea-cred");
            Ligne(c, "Kickdrive Manager · version " + Application.version, T("cred.equipe"), g => { });
            Ligne(c, T("cred.indep"), T("cred.indep.d"), g => { });
            var f = Carte(gC, "ea-licence", T("cred.polices")); f.AddToClassList("ea-cred");
            // passe 15 (jury 13, n° 6 : « github.com/m4rc1e/C… ») : mention courte (« © année auteurs · OFL 1.1 · source »), en entier
            foreach (var (n, a, cle, src) in new[] { ("Barlow", "© 2017 The Barlow Project Authors", "Barlow", "github.com/jpt/barlow"), ("Chakra Petch", "© 2018 The Chakra Petch Project Authors", "ChakraPetch", "github.com/m4rc1e/Chakra-Petch") })
            {
                var k = cle;
                Ligne(f, n, a + " · SIL OFL 1.1 · " + src, g => B(g, T("cred.licence"), () => { licence = k; j.Afficher(this, false); }, "btn", "g", "s"));
            }
            // passe 4 : matières et HDRI du stade 3D (CC0), une ligne par fichier source de Licences/CC0-Textures.txt
            var cc0Txt = Resources.Load<TextAsset>("Licences/CC0-Textures");
            if (cc0Txt != null)
            {
                // passe 15 (jury 13, n° 6 : liste sous le pli, ~100 px vides à gauche) : lignes d'une ligne de texte (la licence, la même
                // pour toutes, est dite une fois sous le titre) ; les petites cartes passent toutes à gauche
                var tx = Carte(dC, "ea-licence", T("u.cred.textures")); tx.AddToClassList("ea-cred"); // jury 10 (n° 62) : lignes au pas régulier
                L(tx, T("u.ea.cred.toutes", ("l", T("cred.cc0"))), "t-legende", "ea-cred-toutes");
                foreach (var ligne in cc0Txt.text.Split('\n'))
                {
                    var l = ligne.Trim();
                    if (l.Length == 0 || l.StartsWith("#")) continue;
                    var p = l.Split('|');
                    if (p.Length < 4) continue;
                    // passe 16 (jury 15, n° 10 et 15 : liste de droite coupée par le pli) : une ligne de texte par matière (auteur · site),
                    // l'adresse complète en infobulle ; lignes de 44 px
                    string src = p[2].Trim(), site = src.Split('/')[0];
                    string d = p[1].Trim() + " · " + site;
                    // jury 7 (n° 82) : le bouton Licence sur chaque matière (toutes CC0), plus sur la première seulement
                    Ligne(tx, p[0].Trim(), d, g => B(g, T("cred.licence"), () => { licence = "CC0"; j.Afficher(this, false); }, "btn", "g", "s"));
                    tx[tx.childCount - 1].tooltip = p[0].Trim() + " · " + p[1].Trim() + " · " + src;
                }
            }
            var im = Carte(gC, "photo", T("cred.images")); im.AddToClassList("ea-cred");
            Ligne(im, T("cred.dessins"), T("cred.dessines") + " · " + T("cred.propriete"), g => { });
            // passe 17 (jury 16, n° 5 : bloc Images à moitié vide) : les deux autres sources d'images du jeu, avec leur licence
            // (Resources/Visages/CREDITS.md ; image d'accueil rendue par -imagecle dans le stade du jeu)
            Ligne(im, T("cred.portraits"), T("u.ea.cred.portraits.d"), g => { });
            Ligne(im, T("u.ea.cred.accueil"), T("u.ea.cred.accueil.d"), g => { });
            // passe 16 (jury 15, n° 10 : ~70 px vides à gauche) : la vie privée passe sous les matières (colonnes équilibrées) et la
            // dernière carte de chaque colonne s'étire jusqu'au bas de l'autre (EcransA.uss, .ea-cred-cols)
            var v = Carte(cc0Txt != null ? dC : gC, "oeil-barre", T("cred.vie")); v.AddToClassList("ea-cred");
            Ligne(v, T("cred.rien"), T("u.cred.rien.d"), g => { });
            cols.AddToClassList("ea-cred-cols");
            gC[gC.childCount - 1].AddToClassList("ea-cred-fin"); dC[dC.childCount - 1].AddToClassList("ea-cred-fin");
        }
    }
}
