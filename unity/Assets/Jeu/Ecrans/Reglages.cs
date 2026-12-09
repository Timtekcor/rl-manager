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
            var racine = El("col", "bureau");
            if (car) Regie.Entete(racine, j.C, j.C.U(), null);
            var ec = new ScrollView { verticalScrollerVisibility = ScrollerVisibility.Hidden }; ec.AddToClassList("ecran"); racine.Add(ec);

            var ph = El(ec, "ligne"); ph.style.marginBottom = 16;
            var pt = El(ph, "col"); pt.style.flexGrow = 1;
            L(pt, T("acc.parametres"), "titre");
            L(pt, T("u.opt.d"), "mute", "petit");
            var seg = El(ph, "seg"); seg.style.width = car ? 520 : 360; seg.style.marginRight = 16;
            foreach (var (k, n) in new[] { ("sauvegarde", T("u.sv.titre")), ("affichage", T("opt.affichage")), ("credits", T("opt.credits")) })
            {
                if (k == "sauvegarde" && !car) continue;
                var kk = k;
                var b = B(seg, n, () => { Onglet = kk; licence = null; j.Afficher(this, false); }, "seg-b");
                if (Onglet == k) b.AddToClassList("on");
            }
            B(ph, T("acc.retour"), Fermer, "btn", "g");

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
            var rx = El(ec, "ligne-haut");
            var l = El(rx, "carte", "rx-g");
            L(l, T("u.sv.que"), "tiny").style.marginBottom = 8;
            foreach (var (k, t, d) in SV)
            {
                var kk = k;
                var b = B(l, "", () => { svSel = kk; arme = null; j.Afficher(this, false); }, "gx-l", "sv-l");
                if (svSel == k) b.AddToClassList("on");
                var c = El(b, "col"); c.style.marginLeft = 4;
                L(c, T(t), "gras"); L(c, T(d), "tiny").style.whiteSpace = WhiteSpace.Normal;
            }
            var ap = El(rx, "carte", "rx-ap", "rx-d"); ap.style.width = 560;
            var u = j.C.U(); var S = j.C.S;
            ap.Add(new FondBandeau(u.Col[0], u.Col[1]));
            var h = El(ap, "ligne", "rx-h");
            h.Add(new Ecusson(u.Col[0], u.Col[1], u.Short, 64));
            var hn = El(h, "col"); hn.style.marginLeft = 14;
            L(hn, svSel == "cur" ? T("u.sv.cur.sous", ("m", S.Man ?? "")) : T("u.sv." + svSel).ToUpperInvariant(), "b-surtitre");
            L(hn, u.Name, "titre-2");

            if (svSel == "cur")
            {
                Stats(ap, (S.Season.ToString(), T("sai.saisoncol")), (Regie.NumSemaine(S).ToString(), T("u.sv.semaine")), (Carriere.Keur(S.Budget ?? 0), T("fin.solde")));
                L(ap, T("u.sv.auto"), "petit", "mute").style.marginTop = 12;
                Gros(ap, T("u.sv.maintenant"), () => { j.Sauver(); j.Toast(T("u.sauve")); }, true);
                Gros(ap, T("u.sv.dossier"), () => Application.OpenURL("file:///" + Application.persistentDataPath.Replace('\\', '/')), false);
                L(ap, PacksLocaux.Court(Jeu.Fichier, 3), "tiny", "sv-chemin").style.marginTop = 8;
            }
            else if (svSel == "sec")
            {
                string f = Jeu.Fichier + ".secours"; Partie sec = null;
                try { if (File.Exists(f)) sec = Coeur.Carriere.Sauvegarde.Lire(File.ReadAllText(f)); } catch { sec = null; }
                if (sec == null) { L(ap, T("u.sv.sec.aucune"), "petit", "mute").style.marginTop = 12; return; }
                Stats(ap, (sec.Season.ToString(), T("sai.saisoncol")), (Regie.NumSemaine(sec).ToString(), T("u.sv.semaine")), (Carriere.Keur(sec.Budget ?? 0), T("fin.solde")));
                L(ap, T("u.sv.sec.p"), "petit", "mute").style.marginTop = 12;
                Gros(ap, arme == "sec" ? T("u.sv.sec.confirmer") : T("u.sv.sec.btn"), () =>
                {
                    if (arme != "sec") { arme = "sec"; j.Afficher(this, false); return; }
                    j.Installer(sec); j.Sauver(); j.Toast(T("u.acc.chargee")); j.Afficher(new Bureau());
                }, true);
            }
            else if (svSel == "code")
            {
                var code = new TextField { multiline = true }; code.AddToClassList("champ"); code.style.marginTop = 12; code.style.height = 110;
                code.textEdition.placeholder = T("acc.code.ph"); ap.Add(code);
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
                L(ap, T("u.sv.new.p"), "petit", "mute").style.marginTop = 12;
                Gros(ap, arme == "new" ? T("u.sv.new.confirmer") : T("u.sv.new"), () =>
                {
                    if (arme != "new") { arme = "new"; j.Afficher(this, false); return; }
                    j.Sauver();
                    try { if (File.Exists(Jeu.Fichier)) File.Copy(Jeu.Fichier, Jeu.Ancienne, true); } catch (Exception e) { Debug.LogWarning(e.Message); }
                    j.NouvelleCarriere();
                }, false).AddToClassList("rouge");
            }
        }

        static void Stats(VisualElement ap, params (string v, string n)[] st)
        {
            var s = El(ap, "ligne", "rx-stats");
            foreach (var (v, n) in st) { var c = El(s, "col", "rx-s"); L(c, v, "gx-v"); L(c, n, "tiny"); }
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
            var c = El(ec, "carte", "opt-c");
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
            Ligne(c, T("u.opt.qualite"), T("u.opt.qualite.d", ("n", T("u.opt.qualite." + Spectacle.Qualite.Cles[Spectacle.Qualite.ParDefaut()]))), g =>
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
            Ligne(c, T("u.opt.vsync"), T("u.opt.vsync.d"), g => Interrupteur(g, Spectacle.Qualite.Synchro, v => { Spectacle.Qualite.ChoisirSynchro(v); j.Afficher(this, false); }));
            Ligne(c, T("u.opt.anim"), T("u.opt.anim.d"), g => Interrupteur(g, FondArene.Reduit, v => { FondArene.Reduit = v; PlayerPrefs.SetInt("anim-reduites", v ? 1 : 0); j.Accessibilite(); j.Afficher(this, false); }));
            // accessibilité (#413)
            Ligne(c, T("u.opt.taille"), T("u.opt.taille.d"), g =>
            {
                var seg = El(g, "seg"); seg.style.width = 300;
                for (int n = 0; n < Regie.ECHELLES.Length; n++)
                {
                    var q = n;
                    var b = B(seg, T("u.opt.taille." + n), () => { Regie.Taille = q; PlayerPrefs.SetInt("taille-texte", q); j.Accessibilite(); j.Afficher(this, false); }, "seg-b");
                    if (Regie.Taille == q) b.AddToClassList("on");
                }
            });
            Ligne(c, T("u.opt.daltonien"), T("u.opt.daltonien.d"), g => Interrupteur(g, Regie.Daltonien, v => { Regie.Daltonien = v; PlayerPrefs.SetInt("daltonien", v ? 1 : 0); j.Accessibilite(); j.Afficher(this, false); }));
            Ligne(c, T("u.opt.secousse"), T("u.opt.secousse.d"), g => Interrupteur(g, Spectacle.Stade3D.SansSecousse, v => { Spectacle.Stade3D.SansSecousse = v; PlayerPrefs.SetInt("sans-secousse", v ? 1 : 0); j.Afficher(this, false); }));
            Ligne(c, T("u.opt.touches"), T("u.opt.touches.d"), g => { });
            if (j.C != null && Conseils.Possible(j.C))
                Ligne(c, T("u.tuto.revoir"), T("u.tuto.revoir.d"), g => B(g, T("u.tuto.revoir.b"), () => { Conseils.Revoir(j.C); j.Toast(T("u.tuto.revoir.ok")); }, "btn", "s"));
            // son (U4c) : tout couper, volume, sons d'interface
            var cs = El(ec, "carte", "opt-c"); cs.style.marginTop = 14;
            Ligne(cs, T("opt.son"), T("opt.son.d"), g => Interrupteur(g, Spectacle.Sons.Actif, v => { Spectacle.Sons.Regler(v, Spectacle.Sons.Volume, Spectacle.Sons.Interface); j.Afficher(this, false); }));
            Ligne(cs, T("opt.volume"), T("opt.volume.d"), g =>
            {
                var seg = El(g, "seg"); seg.style.width = 300;
                foreach (var pc in new[] { 25, 50, 75, 100 })
                {
                    var p = pc;
                    var b = B(seg, p + " %", () => { Spectacle.Sons.Regler(Spectacle.Sons.Actif, p / 100f, Spectacle.Sons.Interface); Spectacle.Sons.I?.Note(660, 660, .12f, .2f); j.Afficher(this, false); }, "seg-b");
                    if (Mathf.RoundToInt(Spectacle.Sons.Volume * 100) == p) b.AddToClassList("on");
                }
            });
            // P26 : catégorie « Interface » : sons d'interface (coupure) et leur volume, à part du son du match
            var ci = El(ec, "carte", "opt-c"); ci.style.marginTop = 14;
            Regie.Titre(ci, T("u.opt.interface").ToUpperInvariant());
            if (Viser == "interface" && ec is ScrollView sv)
            {
                // 5e vérification : la catégorie Interface était sous la ligne de flottaison et la capture ne défilait pas
                Viser = null;
                void Aller(GeometryChangedEvent _) { ci.UnregisterCallback<GeometryChangedEvent>(Aller); sv.ScrollTo(ci); }
                ci.RegisterCallback<GeometryChangedEvent>(Aller);
            }
            Ligne(ci, T("opt.ui"), T("opt.ui.d"), g => Interrupteur(g, Spectacle.Sons.Interface, v => { Spectacle.Sons.Regler(Spectacle.Sons.Actif, Spectacle.Sons.Volume, v); if (v) Spectacle.Sons.Ui("valider"); j.Afficher(this, false); }));
            Ligne(ci, T("u.opt.volui"), T("u.opt.volui.d"), g =>
            {
                var seg = El(g, "seg"); seg.style.width = 300; seg.SetEnabled(Spectacle.Sons.Interface && Spectacle.Sons.Actif);
                foreach (var pc in new[] { 25, 50, 75, 100 })
                {
                    var p = pc;
                    var b = B(seg, p + " %", () => { Spectacle.Sons.ReglerUi(p / 100f); Spectacle.Sons.Ui("notif"); j.Afficher(this, false); }, "seg-b");
                    if (Mathf.RoundToInt(Spectacle.Sons.VolumeUi * 100) == p) b.AddToClassList("on");
                }
            });
            // P23 : images et clips à partager (fichiers locaux seulement)
            var cp = El(ec, "carte", "opt-c"); cp.style.marginTop = 14;
            Ligne(cp, T("partage.opt.dossier"), T("partage.opt.dossier.d", ("d", Partage.Dossier)), g => B(g, T("partage.ouvrir"), () => Partage.OuvrirDossier(), "btn", "g", "s"));
            Ligne(cp, T("partage.opt.capture"), T("partage.opt.capture.d"), g => B(g, T("partage.capture.bouton"), () => { Fermer(); Partage.Capturer(); }, "btn", "g", "s"));
            Ligne(cp, T("partage.opt.png"), T("partage.opt.png.d"), g => Interrupteur(g, Partage.ClipPng, v => { Partage.ClipPng = v; j.Afficher(this, false); }));
        }

        static void Ligne(VisualElement c, string t, string d, Action<VisualElement> droite)
        {
            var l = El(c, "ligne", "opt-l");
            var g = El(l, "col"); g.style.flexGrow = 1; g.style.flexShrink = 1; g.style.marginRight = 24;
            L(g, t, "gras"); L(g, d, "petit", "mute");
            droite(El(l, "ligne"));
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
            var c = El(ec, "carte", "opt-c");
            Ligne(c, "Kickdrive Manager · version " + Application.version, T("cred.equipe"), g => { });
            Ligne(c, T("cred.indep"), T("cred.indep.d"), g => { });
            L(ec, T("cred.polices"), "b-surtitre", "cred-t");
            var f = El(ec, "carte", "opt-c");
            foreach (var (n, a, cle, src) in new[] { ("Barlow", "The Barlow Project Authors · Copyright 2017", "Barlow", "github.com/jpt/barlow"), ("Chakra Petch", "The Chakra Petch Project Authors · Copyright 2018", "ChakraPetch", "github.com/m4rc1e/Chakra-Petch") })
            {
                var k = cle;
                Ligne(f, n, a + " · SIL Open Font License 1.1 · " + src, g => B(g, T("cred.licence"), () => { licence = k; j.Afficher(this, false); }, "btn", "g", "s"));
            }
            // passe 4 : matières et HDRI du stade 3D (CC0), une ligne par fichier source de Licences/CC0-Textures.txt
            var cc0Txt = Resources.Load<TextAsset>("Licences/CC0-Textures");
            if (cc0Txt != null)
            {
                L(ec, T("u.cred.textures"), "b-surtitre", "cred-t");
                var tx = El(ec, "carte", "opt-c");
                bool premiere = true;
                foreach (var ligne in cc0Txt.text.Split('\n'))
                {
                    var l = ligne.Trim();
                    if (l.Length == 0 || l.StartsWith("#")) continue;
                    var p = l.Split('|');
                    if (p.Length < 4) continue;
                    string d = p[1].Trim() + " · " + T("cred.cc0") + " · " + p[2].Trim();
                    if (premiere) Ligne(tx, p[0].Trim(), d, g => B(g, T("cred.licence"), () => { licence = "CC0"; j.Afficher(this, false); }, "btn", "g", "s"));
                    else Ligne(tx, p[0].Trim(), d, g => { });
                    premiere = false;
                }
            }
            L(ec, T("cred.images"), "b-surtitre", "cred-t");
            var im = El(ec, "carte", "opt-c");
            Ligne(im, T("cred.dessins"), T("cred.dessines") + " · " + T("cred.propriete"), g => { });
            L(ec, T("cred.vie"), "b-surtitre", "cred-t");
            var v = El(ec, "carte", "opt-c");
            Ligne(v, T("cred.rien"), T("u.cred.rien.d"), g => { });
        }
    }
}
