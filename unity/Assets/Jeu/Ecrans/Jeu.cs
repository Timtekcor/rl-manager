using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kickdrive.Coeur.Carriere;
using Kickdrive.Coeur.Commun;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Kickdrive.Ecrans
{
    /// <summary>Un écran du jeu : il construit son arbre d'éléments ; Jeu.I.Afficher le remplace à l'écran.</summary>
    public abstract class Ecran
    {
        public abstract VisualElement Construire();
        /// <summary>Reconstruit l'écran sans l'animation d'entrée (après un clic qui change l'état).</summary>
        protected void Rafraichir() => Jeu.I.Afficher(this, false);
    }

    /// <summary>
    /// Point d'entrée des écrans (étape U3, docs/MIGRATION-UNITY.md) : charge les langues, tient la carrière (Kickdrive.Coeur) et sa sauvegarde,
    /// affiche les écrans. Lancé avec -capture fichier.png [-ecran nom] [-etape n] [-graine n], il prend une capture puis quitte (captures des PR).
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class Jeu : MonoBehaviour
    {
        public TextAsset fr, en, unityFr, unityEn;
        public static Jeu I { get; private set; }
        public Carriere C { get; private set; }
        public bool CarriereEnCours => C?.S?.User != null;

        VisualElement racine, scene, toast;
        Ecran courant;
        public Ecran Courant => courant;
        /// <summary>Calque du dessus (fenêtres de Fenetre.cs), au-dessus de l'écran et sous la bulle d'info.</summary>
        public VisualElement Calque => racine;
        bool modeCapture;
        /// <summary>Captures : rien n'est écrit sur le disque (sauvegarde, records des défis).</summary>
        public bool ModeCapture => modeCapture;
        /// <summary>Captures : la capture attend que cette condition soit vraie (plan de l'entrée, angle du ralenti), puis -apres secondes.</summary>
        Func<bool> captureQuand;
        /// <summary>-entree -mesure : le clic « Regarder » que la mesure fait elle-même, une fois la capture installée.</summary>
        Action clicMesure;
        /// <summary>Captures : le direct interactif P15 (-tm, -moment, -consigne, -mc, -pas n) plutôt que la diffusion P16.</summary>
        static bool DirectP15() => Drapeau("-tm") || Drapeau("-moment") || Drapeau("-consigne") || Drapeau("-mc") || Arg("-pas") != null;

        static string dossierSauvegarde;
        /// <summary>Dossier des sauvegardes : celui de l'utilisateur, ou celui de l'autopilote (-autopilote) pour ne jamais toucher à la vraie partie.</summary>
        public static string DossierSauvegarde => dossierSauvegarde ?? Application.persistentDataPath;
        public static string Fichier => Path.Combine(DossierSauvegarde, "carriere.json");
        /// <summary>Copie de la carrière remplacée par « Nouvelle carrière » (rien n'est effacé sans trace).</summary>
        public static string Ancienne => Path.Combine(DossierSauvegarde, "carriere-ancienne.json");

        void Awake()
        {
            I = this;
            if (fr) Langue.Charger("fr", fr.text); if (en) Langue.Charger("en", en.text);
            if (unityFr) Langue.Charger("fr", unityFr.text); if (unityEn) Langue.Charger("en", unityEn.text);
            Langue.Choisir(PlayerPrefs.GetString("langue", "fr"));
            Application.targetFrameRate = 60;   // jusqu'au Start : synchro verticale du joueur (Qualite.AppliquerSynchro)
            // -autopilote dossier (QA, ticket #367) : partie neuve dans un dossier à part, langue de -langue sans toucher aux préférences
            if (Arg("-autopilote") is string ap)
            {
                Autopilote.Dossier = Path.GetFullPath(ap);
                SansConseils = true; // les conseils du coach (Conseils.cs) masqueraient des boutons aux clics de l'outil
                // -testeur profil : un des 5 testeurs simulés (debutant, fanrl, manette, gestion, anglophone), voir Autopilote.ProfilTesteurs.cs
                Autopilote.ProfilTesteur = Arg("-testeur");
                dossierSauvegarde = Path.Combine(Autopilote.Dossier, "sauvegarde-" + (Autopilote.ProfilTesteur ?? Arg("-langue") ?? "fr"));
                if (Directory.Exists(dossierSauvegarde)) Directory.Delete(dossierSauvegarde, true);
                Directory.CreateDirectory(dossierSauvegarde);
                if (Arg("-langue") is string la) Langue.Choisir(la);
                Partage.DossierForce = Path.Combine(Autopilote.Dossier, "partage-" + (Autopilote.ProfilTesteur ?? Arg("-langue") ?? "fr"));
            }
            FondArene.Reduit = PlayerPrefs.GetInt("anim-reduites", 0) == 1;
            Regie.Daltonien = PlayerPrefs.GetInt("daltonien", 0) == 1;
            Regie.Taille = Mathf.Clamp(PlayerPrefs.GetInt("taille-texte", 0), 0, Regie.ECHELLES.Length - 1);
            Spectacle.Stade3D.SansSecousse = PlayerPrefs.GetInt("sans-secousse", 0) == 1;
            // -daltonien et -taille n : pour vérifier ces réglages avec le pilote automatique, sans toucher aux préférences
            if (Environment.GetCommandLineArgs().Contains("-daltonien")) Regie.Daltonien = true;
            if (int.TryParse(Arg("-taille"), out var ta)) Regie.Taille = Mathf.Clamp(ta, 0, Regie.ECHELLES.Length - 1);
        }

        float echelleBase = -1;
        const float ECHELLE_MIN = 0.86f;
        Vector2Int ecranVu;
        /// <summary>Applique la taille du texte et les couleurs pour daltoniens à toute l'interface.</summary>
        public void Accessibilite()
        {
            var ps = GetComponent<UIDocument>().panelSettings;
            // Petits écrans (1280×720) : l'échelle automatique (réf. 1920×1080, mélange 0,5) tomberait à 0,67 et le texte de 12 px à 8 px.
            // On la plafonne par le bas à 0,86 et la classe ecran-petit grossit le texte « tiny » (14 px × 0,86 ≈ 12 px réels).
            float k = Mathf.Pow(2f, Mathf.Lerp(Mathf.Log(Mathf.Max(1, Screen.width) / 1920f, 2f), Mathf.Log(Mathf.Max(1, Screen.height) / 1080f, 2f), 0.5f));
            bool petit = k < ECHELLE_MIN;
            if (ps != null) { if (echelleBase < 0) echelleBase = ps.scale; ps.scale = echelleBase * Regie.ECHELLES[Regie.Taille] * (petit ? ECHELLE_MIN / k : 1f); }
            racine?.EnableInClassList("ecran-petit", petit);
            racine?.EnableInClassList("ecran-etroit", Screen.width < Screen.height * 1.45f); // fenêtre presque carrée (4:3, 5:4, 1:1)
            ecranVu = new Vector2Int(Screen.width, Screen.height);
            racine?.EnableInClassList("daltonien", Regie.Daltonien);
            racine?.EnableInClassList("texte-grand", Regie.Taille > 0);
            racine?.EnableInClassList("anim-reduites", FondArene.Reduit); // P26 : plus aucune transition d'interface
        }

        /// <summary>
        /// Vrai quand la dernière action venait de la manette (bouton, croix ou stick franc), faux après le clavier ou la souris :
        /// les icônes de touches (Touche) montrent LB/RB, LT/RT au lieu de Q/E et 1 à 5. -manette le force pour les captures.
        /// </summary>
        public static bool ManetteActive { get; private set; }

        static void Peripherique(Keyboard kb, Gamepad pad)
        {
            if (pad != null && !ManetteActive)
            {
                bool b = pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame || pad.buttonWest.wasPressedThisFrame || pad.buttonNorth.wasPressedThisFrame
                    || pad.leftShoulder.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame || pad.leftTrigger.wasPressedThisFrame || pad.rightTrigger.wasPressedThisFrame
                    || pad.startButton.wasPressedThisFrame || pad.dpad.ReadValue().sqrMagnitude > .25f || pad.leftStick.ReadValue().sqrMagnitude > .36f;
                if (b) ManetteActive = true;
            }
            else if (ManetteActive)
            {
                var ms = Mouse.current;
                if ((kb != null && kb.anyKey.wasPressedThisFrame) || (ms != null && (ms.delta.ReadValue().sqrMagnitude > 16f || ms.leftButton.wasPressedThisFrame))) ManetteActive = false;
            }
        }

        /// <summary>
        /// Classes de mise en page selon la taille LOGIQUE du panneau (après l'échelle d'interface et la taille du texte) :
        /// panneau-court sous 900 px de haut, panneau-etroit sous 1600 px de large (1280×720 donne environ 1490×840).
        /// Les feuilles de style rangent l'écran plus serré avec ces classes, sans toucher au code des écrans.
        /// </summary>
        void TaillePanneau(GeometryChangedEvent e)
        {
            var r = e.newRect; if (r.width <= 0 || r.height <= 0) return;
            racine.EnableInClassList("panneau-court", r.height < 900);
            // passe 11 (jury 10, transversal 2) : mise en page « compact » des fenêtres basses (1280×720 ≈ 1490×840 logiques) ;
            // règles communes dans Theme/Composants.uss (.compact …), Composants.Compact pour le C#
            racine.EnableInClassList("compact", r.height < 900);
            racine.EnableInClassList("panneau-etroit", r.width < 1600);
        }

        void OnDestroy() { var ps = GetComponent<UIDocument>()?.panelSettings; if (ps != null && echelleBase > 0) ps.scale = echelleBase; }

        /// <summary>Plein écran ou fenêtre (Unity garde le mode choisi au relancement).</summary>
        public static void PleinEcran(bool plein)
        {
            if (plein) { var r = Screen.currentResolution; Screen.SetResolution(r.width, r.height, FullScreenMode.FullScreenWindow); }
            else Screen.SetResolution(1600, 900, FullScreenMode.Windowed);
        }

        /// <summary>Nouvelle carrière depuis les réglages : monde neuf puis création.</summary>
        public void NouvelleCarriere() { NouveauMonde(Graine(DateTime.UtcNow.Ticks)); Afficher(new Creation()); }

        /// <summary>
        /// Clavier et manette (porte de U3) : Échap ou B revient en arrière, Q/E ou LT/RT changent de sous-onglet, LB/RB ou 1 à 5 de rubrique,
        /// Start ouvre les réglages. Le reste (flèches, Entrée, croix, A) passe par la navigation d'UI Toolkit.
        /// </summary>
        void Update()
        {
            if (Screen.width != ecranVu.x || Screen.height != ecranVu.y) Accessibilite();
            if (modeCapture || courant == null) return;
            var kb = Keyboard.current; var pad = Gamepad.current;
            Peripherique(kb, pad);
            var focus = racine?.panel?.focusController?.focusedElement as VisualElement;
            bool saisie = focus is TextField || focus?.GetFirstAncestorOfType<TextField>() != null;
            // P23 : capture en un bouton (F12, bouton Vue de la manette) ; clip du ralenti (C, stick droit enfoncé)
            if ((kb != null && kb.f12Key.wasPressedThisFrame) || (pad != null && pad.selectButton.wasPressedThisFrame)) { Partage.Capturer(); return; }
            if (courant is MatchDirect mc && ((!saisie && kb != null && kb.cKey.wasPressedThisFrame) || (pad != null && pad.rightStickButton.wasPressedThisFrame))) { mc.Clip(); return; }
            // clavier à l'écran (manette) : X espace, Y efface, B ou Start ferme ; A sur un champ de texte l'ouvre
            if (ClavierEcran.Ouvert)
            {
                if ((kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && (pad.buttonEast.wasPressedThisFrame || pad.startButton.wasPressedThisFrame))) ClavierEcran.Fermer();
                else if (pad != null && pad.buttonWest.wasPressedThisFrame) ClavierEcran.Taper(' ');
                else if (pad != null && pad.buttonNorth.wasPressedThisFrame) ClavierEcran.Effacer();
                return;
            }
            if (saisie && pad != null && pad.buttonSouth.wasPressedThisFrame) { ClavierEcran.Ouvrir(focus as TextField ?? focus.GetFirstAncestorOfType<TextField>()); return; }
            bool retour = (kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame);
            // Q/E ou LT/RT : sous-onglet de la rubrique ; LB/RB : rubrique ; 1 à 5 : rubrique (toucheNav du navigateur)
            bool prec = (!saisie && kb != null && kb.qKey.wasPressedThisFrame) || (pad != null && pad.leftTrigger.wasPressedThisFrame);
            bool suiv = (!saisie && kb != null && kb.eKey.wasPressedThisFrame) || (pad != null && pad.rightTrigger.wasPressedThisFrame);
            int rub = pad != null && pad.leftShoulder.wasPressedThisFrame ? -1 : pad != null && pad.rightShoulder.wasPressedThisFrame ? 1 : 0;
            int chiffre = -1;
            if (!saisie && kb != null && !Fenetre.Ouverte)
            { var ch = new[] { kb.digit1Key, kb.digit2Key, kb.digit3Key, kb.digit4Key, kb.digit5Key }; for (int i = 0; i < ch.Length; i++) if (ch[i].wasPressedThisFrame) chiffre = i; }
            bool menu = pad != null && pad.startButton.wasPressedThisFrame;
            // P15 : T ou Y demande un temps mort pendant le direct
            bool tempsMort = (!saisie && kb != null && kb.tKey.wasPressedThisFrame) || (pad != null && pad.buttonNorth.wasPressedThisFrame);
            // passe AAA 3 : Tab ou LS ouvre ou ferme le tiroir des consignes du direct
            bool tiroirDirect = (!saisie && kb != null && kb.tabKey.wasPressedThisFrame) || (pad != null && pad.leftStickButton.wasPressedThisFrame);
            if (tiroirDirect && !Fenetre.Ouverte && courant is MatchDirect mt) mt.BasculerTiroir();
            if (tempsMort && !Fenetre.Ouverte && courant is MatchDirect md) md.OuvrirTempsMort();
            else if (retour && Fenetre.Ouverte) { Spectacle.Sons.Ui("retour"); Fenetre.Fermer(); }
            else if (retour)
            {
                Spectacle.Sons.Ui("retour");
                if (courant is Reglages r) r.Fermer();
                else if (courant is BilanSerie bs) bs.Continuer();
                else if (courant is RapportAdversaire ra) ra.Retour();
                else if (courant is Ceremonie ce) ce.Passer();
                else if (courant is CeremonieHof ch) ch.Passer();
                else if (courant is DefisEcran de) de.Retour();
                else if (courant is ResultatDefi rd) rd.Continuer();
                else if (courant is CarteSaisonUi cs) cs.Retour();
                else if (courant is MatchDirect) Afficher(new Competition());
                else if (courant is EditeurMonde em) em.Retour();
                else if (courant is Accueil a && a.Menu != null) { a.Menu = null; Afficher(a); }
                else if (Regie.Actif != null) Afficher(new Accueil());
            }
            else if ((prec || suiv) && Regie.Actif != null) Regie.SousVoisin(suiv ? 1 : -1);
            else if (rub != 0 && Regie.Actif != null) Regie.RubVoisin(rub);
            else if (chiffre >= 0 && Regie.Actif != null) Regie.Rubrique(chiffre);
            else if (menu && !(courant is Reglages)) { var e = courant; Afficher(new Reglages(() => e)); }
        }

        void Start()
        {
            // qualité graphique (P8) : choix du joueur, sinon selon la carte graphique ; -qualite bas|moyen|haut pour la mesure (non gardé)
            Spectacle.Qualite.SansPlafond = Arg("-mesure") != null;
            Spectacle.Qualite.Charger();
            if (Arg("-qualite") is string aq) { int nq = Array.IndexOf(Spectacle.Qualite.Cles, aq); if (nq < 0 && int.TryParse(aq, out var iq)) nq = iq; if (nq >= 0) Spectacle.Qualite.Appliquer(nq, false); }
            // la caméra des menus ne voit rien (l'interface efface l'écran elle-même, le stade a sa caméra) : l'éteindre évite à chaque image
            // une passe d'URP plein écran (occlusion ambiante, copies de profondeur et de couleur), coûteuse sur un GPU modeste
            foreach (var c in FindObjectsByType<Camera>(FindObjectsSortMode.None))
                if ((c.cullingMask & (1 << Spectacle.Stade3D.COUCHE)) == 0 && c.targetTexture == null) c.enabled = false;
            // stade construit et rendu une fois hors écran au lancement : shaders compilés ici, pas à la première image de l'entrée des équipes
            Spectacle.Stade3D.I?.Prechauffer();
            racine = GetComponent<UIDocument>().rootVisualElement;
            racine.Clear(); racine.style.flexGrow = 1;
            racine.RegisterCallback<GeometryChangedEvent>(TaillePanneau);
            if (Drapeau("-manette")) ManetteActive = true;
            scene = new VisualElement(); scene.style.flexGrow = 1; racine.Add(scene);
            toast = new Label(); toast.AddToClassList("toast"); toast.pickingMode = PickingMode.Ignore; racine.Add(toast);
            // P26 : petit son quand les flèches ou la croix déplacent le focus (le survol de la souris est dans Ui.B)
            racine.RegisterCallback<NavigationMoveEvent>(_ => Spectacle.Sons.Ui("survol"), TrickleDown.TrickleDown);
            Accessibilite();

            if (Autopilote.Dossier != null)
            {
                NouveauMonde(long.TryParse(Arg("-graine"), out var ga) ? ga : 11);
                Afficher(new Accueil());
                MiseEnScene.Auto = false; // l'autopilote visite les mises en scène lui-même (MisesEnSceneVisite)
                gameObject.AddComponent<Autopilote>();
                return;
            }
            string capture = Arg("-capture");
            if (capture == null && !ChargerPartie()) NouveauMonde(Graine(DateTime.UtcNow.Ticks));
            if (capture != null) { SansConseils = !Drapeau("-conseils"); DemarrerCapture(capture); return; } // captures : conseils du coach seulement avec -conseils
            Afficher(new Accueil());
        }

        static long Graine(long x) => 1 + Math.Abs(x % 2147483645);

        /// <summary>Un monde neuf (avant la création de carrière), comme newWorld() au chargement du navigateur.</summary>
        public void NouveauMonde(long graine) { GraineMonde = graine; C = new Carriere(graine); C.NewWorld(); }

        /// <summary>Graine du dernier monde neuf : le choix d'un pack (P24) refait ce monde, puis applique le pack.</summary>
        public long GraineMonde { get; private set; } = 11;

        /// <summary>
        /// Création de carrière (P24) : le monde neuf de la même graine, avec le pack choisi (null : monde d'origine). Un pack refusé laisse
        /// le monde d'origine et rend ses erreurs. Jamais pendant une carrière.
        /// </summary>
        public List<ErreurPack> MondeAvecPack(PackMonde pack)
        {
            if (CarriereEnCours) return new List<ErreurPack> { new ErreurPack { Cle = "pack.err.encours" } };
            NouveauMonde(GraineMonde);
            if (pack == null) return new List<ErreurPack>();
            var err = C.AppliquerPack(pack);
            if (err.Count > 0) NouveauMonde(GraineMonde);
            return err;
        }

        public bool ChargerPartie()
        {
            try
            {
                if (!File.Exists(Fichier)) return false;
                var S = Sauvegarde.Lire(File.ReadAllText(Fichier));
                if (S == null) return false;
                Installer(S);
                return true;
            }
            catch (Exception e) { Debug.LogWarning("Sauvegarde illisible : " + e.Message); return false; }
        }

        /// <summary>Remplace la partie en cours par une partie chargée.</summary>
        public void Installer(Partie S) { C = new Carriere(S.Seed ?? 1) { S = S }; }

        /// <summary>save() : écrit la partie (avec la graine du hasard) dans le dossier de l'utilisateur, via un fichier temporaire.</summary>
        public void Sauver()
        {
            if (!CarriereEnCours || modeCapture) return;
            C.Sauver();
            try
            {
                string tmp = Fichier + ".tmp";
                File.WriteAllText(tmp, Sauvegarde.Ecrire(C.S));
                if (File.Exists(Fichier)) File.Replace(tmp, Fichier, Fichier + ".secours"); else File.Move(tmp, Fichier);
            }
            catch (Exception e) { Toast("Sauvegarde impossible : " + e.Message); }
        }

        /// <summary>Pas de conseils du coach (autopilote).</summary>
        public bool SansConseils;

        public void Afficher(Ecran e, bool animer = true)
        {
            // carrière sans club (licencié, contrat fini, départ) : les écrans du club laissent la place aux offres
            // P22 : un scénario vient de finir (victoire ou défaite) : l'écran de résultat passe avant le Bureau
            if (C?.S?.Scen != null && !C.S.Scen.EnCours && !C.S.Scen.Vu && (e is Bureau || e is SansClub)) e = new ResultatDefi();
            if (C?.S?.Chomage != null && !(e is Accueil || e is Reglages || e is SansClub || e is Creation || e is DefisEcran || e is ResultatDefi)) e = new SansClub();
            RetirerFondu(); // passe 28 : un fondu encore en cours est coupé net (aucune vue fantôme ne s'empile)
            var avant = courant;
            // passe 28 (mouvement) : fondu enchaîné. L'ancienne vue reste 150 ms au-dessus, inerte, et s'efface pendant que la nouvelle
            // entre. Pas pour un simple rafraîchissement (même type d'écran : même vitrine 3D, mêmes états partagés), ni pour le direct,
            // ni avec une fenêtre modale ouverte, ni en « Animations réduites » ; en capture, seulement pendant -mouvement-vers.
            bool fondu = animer && !FondArene.Reduit && avant != null && vueCourante != null && vueCourante.parent == scene
                && avant.GetType() != e.GetType() && !(avant is MatchDirect) && !(e is MatchDirect) && !Fenetre.Ouverte
                && (!modeCapture || FonduCapture) && !SansFondu;
            courant = e;
            Fenetre.Fermer();
            var actifAvant = Regie.Actif; // P26 : sens du glissement d'entrée (sous-onglet à gauche ou à droite)
            Regie.Actif = null;
            var ancienne = fondu ? vueCourante : null;
            if (ancienne == null) scene.Clear();
            else for (int k = scene.childCount - 1; k >= 0; k--) if (scene[k] != ancienne) scene.RemoveAt(k); // sans détacher l'ancienne vue
            vueCourante = null;
            VisualElement v;
            using var _m = Kickdrive.Spectacle.Mesure.Section("ecran." + e.GetType().Name);
            try { v = e.Construire(); }
            catch (Exception ex) { Debug.LogException(ex); v = new Label("Erreur d'affichage : " + ex.Message); }
            v.style.flexGrow = 1;
            scene.Insert(0, v);   // l'ancienne vue d'un fondu enchaîné reste au-dessus
            vueCourante = v;
            if (ancienne != null) FonduSortie(ancienne);
            FonduDefilement.Poser(v);   // passe AAA 3 : plus de bouton coupé net au bas d'une zone qui défile
            Densite.Poser(v, e);         // passe 13 : densité automatique quand le contenu dépasse (Defilement.cs)
            Chiffres.Poser(v);           // passe 30 : chiffres de petit corps en Barlow 600, un seul dessin (Composants.cs)
            // Premiers pas du Bureau : l'étape de cet écran est faite
            Conseils.Montrer(e, v);
            Bureau.GuideMarquer(C, e is Garage ? "squad" : e is Tactique ? "tac" : e is Entrainement ? "train" : e is Finances ? "fin" : e is MatchDirect ? "match" : null);
            // P26 : entrée de l'écran (le contenu sous l'en-tête de la carrière), cartes en cascade, puis les moments clés mis en scène
            // passe 32 (jury 31, n° 5 : « 1 image de chevauchement à 72 ms ») : pendant un fondu enchaîné, le contenu de la nouvelle vue
            // n'apparaît qu'une fois l'ancienne retirée (FONDU_SORTIE + 20 ms) : jamais deux contenus visibles sur la même image
            if (animer) { Anim.Entree(v, actifAvant, Regie.Actif, ancienne != null ? FONDU_SORTIE + 24 : 16); Regie.Cascade(v); }
            if (C?.S != null) MiseEnScene.Observer(C);
        }

        /// <summary>Vue de l'écran affiché (enfant de la scène) ; vue qui s'efface pendant un fondu enchaîné (null sinon).</summary>
        VisualElement vueCourante, vueSortante;
        /// <summary>Durée du fondu de sortie de l'ancienne vue (ms). Passe 31 (jury 30 : « textes superposés 73 à 142 ms ») : 150 → 90 ms,
        /// en sortie rapide (EaseOut : la moitié de l'opacité part dans le premier quart) : le sortant est presque effacé quand le
        /// nouveau contenu entre ; il reste toujours à sa place.</summary>
        const int FONDU_SORTIE = 80;
        /// <summary>Captures : vrai le temps de l'Afficher de -mouvement-vers (CaptureMouvement), le seul fondu enchaîné permis en capture.</summary>
        public static bool FonduCapture;
        /// <summary>Pas de fondu enchaîné sous -autopilote ou les tests (l'ancienne vue ne doit jamais être trouvée par un clic virtuel).</summary>
        static readonly bool SansFondu = System.Array.Exists(System.Environment.GetCommandLineArgs(), a => a == "-autopilote" || a == "-testeur");

        /// <summary>
        /// Passe 28 : l'ancienne vue passe au-dessus (position absolue, plein cadre), ne reçoit plus rien (ni pointeur ni focus), et son
        /// opacité va de 1 à 0 en 150 ms ; elle est retirée de la scène juste après (ou tout de suite au prochain Afficher, ou si une
        /// fenêtre modale s'ouvre entre-temps). Ses DetachFromPanelEvent (arrêt de la vitrine 3D de l'accueil…) partent au retrait.
        /// </summary>
        void FonduSortie(VisualElement ancienne)
        {
            if (ancienne.parent != scene) return; // retirée entre-temps (Afficher imbriqué) : rien à effacer
            vueSortante = ancienne;
            var foc = racine?.panel?.focusController?.focusedElement as VisualElement;
            if (foc != null && ancienne.Contains(foc)) foc.Blur();
            ancienne.pickingMode = PickingMode.Ignore; ancienne.focusable = false;
            ancienne.Query<VisualElement>().ForEach(x => { x.pickingMode = PickingMode.Ignore; x.focusable = false; });
            // passe 30 (jury 29, « le contenu sortant descend de 143 px ») : la vue fantôme reste EXACTEMENT à sa place. Sa boîte est
            // mesurée AVANT de la sortir du flux (layout : coordonnées dans la scène, hors translate d'une entrée encore en cours), puis
            // posée en absolu sur ces mêmes left/top/width/height ; ses enfants ne bougent pas. Seul le cadre persistant (enfants directs
            // « entete » et « sous » : barre du haut, fil d'Ariane, sous-onglets) est caché, sans changer la mise en page : le cadre de
            // la nouvelle vue, dessous, bascule d'un coup, et le contenu de l'ancienne fond sur place.
            var bo = ancienne.layout;
            var st = ancienne.style;
            bool mesuree = !float.IsNaN(bo.width) && !float.IsNaN(bo.height) && bo.width > 0 && bo.height > 0;
            st.position = Position.Absolute;
            if (mesuree)
            {
                var rs = ancienne.resolvedStyle;
                float ml = float.IsNaN(rs.marginLeft) ? 0 : rs.marginLeft, mt = float.IsNaN(rs.marginTop) ? 0 : rs.marginTop;
                float bl = scene.resolvedStyle.borderLeftWidth, bt = scene.resolvedStyle.borderTopWidth;
                st.left = bo.x - ml - (float.IsNaN(bl) ? 0 : bl); st.top = bo.y - mt - (float.IsNaN(bt) ? 0 : bt);
                st.width = bo.width; st.height = bo.height;
                st.right = StyleKeyword.Auto; st.bottom = StyleKeyword.Auto;
                st.flexGrow = 0; st.flexShrink = 0;
            }
            else { st.left = 0; st.top = 0; st.right = 0; st.bottom = 0; }
            foreach (var x in ancienne.Children())
                if (x.ClassListContains("entete") || x.ClassListContains("sous")) x.style.visibility = Visibility.Hidden;
            st.transitionProperty = new List<StylePropertyName> { "opacity" };
            st.transitionDuration = new List<TimeValue> { new TimeValue(FONDU_SORTIE, TimeUnit.Millisecond) };
            st.transitionTimingFunction = new List<EasingFunction> { new EasingFunction(EasingMode.EaseOut) };
            st.transitionDelay = new List<TimeValue> { new TimeValue(0) };
            st.opacity = 1;
            scene.schedule.Execute(() =>
            {
                if (vueSortante != ancienne) return;
                if (Fenetre.Ouverte) RetirerFondu(); else ancienne.style.opacity = 0;
            }).StartingIn(16);
            scene.schedule.Execute(() => { if (vueSortante == ancienne) RetirerFondu(); }).StartingIn(FONDU_SORTIE + 20);
        }

        /// <summary>Retire tout de suite la vue d'un fondu enchaîné en cours (rien s'il n'y en a pas).</summary>
        void RetirerFondu()
        {
            var x = vueSortante; vueSortante = null;
            x?.RemoveFromHierarchy();
        }

        /// <summary>Pose une bande (avis d'enregistrement) sous l'écran, dans le flux : l'écran rétrécit d'autant, rien n'est recouvert.</summary>
        public void Docker(VisualElement bande) { bande.RemoveFromHierarchy(); racine.Insert(racine.IndexOf(scene) + 1, bande); }

        /// <summary>Retire tout de suite l'avis court en cours (un avis d'enregistrement le remplace).</summary>
        public void CacherToast() { toast?.RemoveFromClassList("vu"); }

        /// <summary>Avis court en bas de l'écran ; <paramref name="son"/> : « notif » (par défaut), « erreur » pour un refus, null sans son.</summary>
        public void Toast(string texte, string son = "notif")
        {
            if (son != null && !modeCapture) Kickdrive.Spectacle.Sons.Ui(son);
            ((Label)toast).text = texte; toast.AddToClassList("vu");
            toast.schedule.Execute(() => toast.RemoveFromClassList("vu")).StartingIn(2200);
        }

        /* ---------- captures pour les PR ---------- */
        static string Arg(string nom)
        {
            var a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == nom) return a[i + 1];
            return null;
        }

        /// <summary>Option sans valeur de la ligne de commande (-promesse, -remplacant…) : présente où qu'elle soit, même en dernier.</summary>
        static bool Drapeau(string nom) => Array.IndexOf(Environment.GetCommandLineArgs(), nom) >= 0;

        /// <summary>
        /// Taille de fenêtre voulue pour une capture : -screen-width / -screen-height (ceux du script), sinon 1600×900.
        /// Jury 10 (n° 57) : accueil-carriere sortait en 2560×1369 (fenêtre agrandie pendant l'attente) ; on la réimpose avant de photographier.
        /// </summary>
        static Vector2Int TailleCapture()
            => new Vector2Int(int.TryParse(Arg("-screen-width"), out var w) && w > 0 ? w : 1600, int.TryParse(Arg("-screen-height"), out var h) && h > 0 ? h : 900);

        /// <summary>Élément à qui la capture envoie elle-même un évènement (achat de la Boutique) : cet évènement passe le blocage des entrées.</summary>
        static VisualElement cibleCapture;

        /// <summary>
        /// Jury 10 (n° 57) : accueil-carriere-bas montrait le Garage ; la fenêtre d'une capture prend le focus en s'ouvrant, et un clic ou une
        /// touche du joueur (Entrée, souris) la faisait changer d'écran. Pendant une capture, l'interface ignore toute entrée réelle.
        /// </summary>
        void BloquerEntrees()
        {
            void Stop(EventBase e) { if (cibleCapture == null || e.target != cibleCapture) e.StopImmediatePropagation(); }
            racine.RegisterCallback<PointerDownEvent>(Stop, TrickleDown.TrickleDown);
            racine.RegisterCallback<PointerUpEvent>(Stop, TrickleDown.TrickleDown);
            racine.RegisterCallback<ClickEvent>(Stop, TrickleDown.TrickleDown);
            racine.RegisterCallback<WheelEvent>(Stop, TrickleDown.TrickleDown);
            racine.RegisterCallback<KeyDownEvent>(Stop, TrickleDown.TrickleDown);
            racine.RegisterCallback<NavigationSubmitEvent>(Stop, TrickleDown.TrickleDown);
            racine.RegisterCallback<NavigationCancelEvent>(Stop, TrickleDown.TrickleDown);
            racine.RegisterCallback<NavigationMoveEvent>(Stop, TrickleDown.TrickleDown);
        }

        void DemarrerCapture(string fichier)
        {
            modeCapture = true; MiseEnScene.Auto = false;
            BloquerEntrees();
            { var tc = TailleCapture(); if (Screen.width != tc.x || Screen.height != tc.y || Screen.fullScreenMode != FullScreenMode.Windowed) Screen.SetResolution(tc.x, tc.y, FullScreenMode.Windowed); }
            // P23 : les fichiers à partager vont à côté de la capture (jamais dans le dossier Images du joueur)
            Partage.DossierForce = Path.GetDirectoryName(Path.GetFullPath(fichier));
            long graine = long.TryParse(Arg("-graine"), out var g) ? g : 11;
            int etape = int.TryParse(Arg("-etape"), out var k) ? k : 1;
            if (Arg("-langue") is string l) Langue.Choisir(l);
            // P25 : -arene studio|pleinair|finale (ou lan|exterieur|mondial) impose l'arène du match 3D
            Spectacle.Stade3D.AreneForcee = Kickdrive.Coeur.Carriere.Arenes.Normaliser(Arg("-arene"));
            // passe 16 (jury 15, image clé) : -imagecle pose le plan de « jaquette » (Stade3D.Jaquette.cs) dans le Grand Dôme plein,
            // sauf arène demandée ; l'image 3D seule (1920 × 1080) est écrite en carriere-cle.png à côté de la capture
            Spectacle.Stade3D.Jaquette = Drapeau("-imagecle");
            if (Spectacle.Stade3D.Jaquette && Spectacle.Stade3D.AreneForcee == null) Spectacle.Stade3D.AreneForcee = Kickdrive.Coeur.Carriere.Arenes.Finale;
            NouveauMonde(graine);
            string ecran = Arg("-ecran") ?? "accueil";
            if (ecran == "creation")
            {
                Afficher(new Creation { Etape = etape, Demo = true });
                // -clavier texte : clavier à l'écran ouvert sur le premier champ, texte déjà tapé
                if (Arg("-clavier") is string kt && racine.Query<TextField>().First() is TextField tf) { tf.value = ""; ClavierEcran.Ouvrir(tf); foreach (char ch in kt.Replace('_', ' ')) ClavierEcran.Taper(ch); }
            }
            else if (ecran == "signature") { var cr = new Creation { Etape = 4, Demo = true }; Afficher(cr); cr.Signer(); }
            else if (ecran == "bureau")
            {
                // -saisons n : n saisons jouées d'abord ; -promesse : promesse de place de titulaire au 1er titulaire (encart Vestiaire)
                var cr = new Creation { Demo = true }; cr.Commencer();
                CaptureSaisons();
                for (int i = 0; i < etape; i++) Avancer();
                if (Drapeau("-promesse")) C.Convoquer(C.U().Starters[0], "titulaire");
                // -presse : semaines jouées jusqu'à une conférence de presse en attente (bandeau du Bureau, carte « À la une »)
                if (Drapeau("-presse")) for (int n = 0; n < 400 && C.ConferenceEnAttente() == null && CarriereEnCours; n++) Avancer();
                Afficher(new Bureau());
            }
            else if (ecran == "garage")
            {
                var cr = new Creation { Demo = true }; cr.Commencer();
                for (int i = 0; i < etape; i++) Avancer();
                if (Arg("-onglet") is string o) Garage.Onglet = o;
                if (Arg("-vue") is string gv) Garage.Vue = gv;
                if (Drapeau("-remplacant")) Garage.SignerRemplacant(C);
                // -promesse : promesse de temps de jeu au premier remplaçant (avertissement du Garage), sinon au premier titulaire
                if (Drapeau("-promesse")) { var u = C.U(); var rp = u.Roster.FirstOrDefault(x => !u.Starters.Contains(x)) ?? u.Starters[0]; C.Convoquer(rp, "rotation"); Garage.Sel = rp; }
                Afficher(new Garage());
            }
            else if (ecran == "tactique")
            {
                var cr = new Creation { Demo = true }; cr.Commencer();
                for (int i = 0; i < etape; i++) Avancer();
                Afficher(new Tactique());
            }
            else if (ecran == "entrainement")
            {
                var cr = new Creation { Demo = true }; cr.Commencer();
                for (int i = 0; i < etape; i++) Avancer();
                // -trn encours|choix : un entraînement individuel lancé, et la fenêtre du choix de la stat ouverte
                if (Arg("-trn") is string tr) { var u = C.U(); C.TrnStart(C.Pl(u.Starters[0]), "off"); }
                Afficher(new Entrainement());
                if (Arg("-trn") == "choix") { var u = C.U(); Entrainement.Choisir(C, u, C.Pl(u.Starters[1])); }
            }
            else if (ecran == "recrutement")
            {
                var cr = new Creation { Demo = true }; cr.Commencer();
                for (int i = 0; i < etape; i++) Avancer();
                if (Arg("-onglet") is string o) { Recrutement.Vue = o == "neg" ? "recherche" : o; if (o == "neg") Recrutement.NegocierPremier(); }
                Afficher(new Recrutement());
            }
            else if (ecran == "competition")
            {
                var cr = new Creation { Demo = true }; cr.Commencer();
                // -onglet tournoi|classement|calendrier|top10|palmares|resultats|monde ; -saisons n : n saisons jouées d'abord (Palmarès)
                CaptureSaisons();
                for (int i = 0; i < etape; i++) Avancer();
                if (Arg("-onglet") is string o) Competition.Vue = o;
                if (Arg("-points") is string pt) Competition.ClSplit = pt == "split";
                Afficher(new Competition());
            }
            else if (ecran == "finances")
            {
                var cr = new Creation { Demo = true }; cr.Commencer();
                for (int i = 0; i < etape; i++) Avancer();
                Afficher(new Finances());
            }
            else if (ecran == "installations")
            {
                // -onglet bat|mat|lieux, -lieu clé (lieu choisi sur la carte)
                var cr = new Creation { Demo = true }; cr.Commencer();
                for (int i = 0; i < etape; i++) Avancer();
                Installations.Vue = Arg("-onglet") ?? "bat";
                if (Arg("-lieu") is string li) Installations.LieuSel = li;
                Afficher(new Installations());
            }
            else if (ecran == "profil")
            {
                // fenêtre du profil : sur le Bureau d'une carrière, ou sur l'accueil avec -onglet accueil
                if (Arg("-onglet") == "accueil") Afficher(new Accueil(), false);
                else { var cr = new Creation { Demo = true }; cr.Commencer(); for (int i = 0; i < etape; i++) Avancer(); Afficher(new Bureau(), false); }
                Profil.Ouvrir();
            }
            else if (ecran == "boutique" || ecran == "concession")
            {
                // -onglet : livrée choisie (L01…L23) dans la Boutique, voiture choisie (0…3) dans la Concession ; -achat : on l'achète d'abord
                var cr = new Creation { Demo = true }; cr.Commencer();
                for (int i = 0; i < etape; i++) Avancer();
                if (ecran == "boutique") { if (Arg("-onglet") is string o) Boutique.Sel = o; Afficher(new Boutique(), false); }
                else { if (int.TryParse(Arg("-onglet"), out var vi)) Concession.Sel = vi; Afficher(new Concession(), false); }
                var achat = Drapeau("-achat") ? scene.Query<Button>().ToList().FirstOrDefault(b => b.enabledSelf && (b.ClassListContains("sk-eur") || b.ClassListContains("vh-b"))) : null;
                if (achat != null) using (var ev = NavigationSubmitEvent.GetPooled()) { ev.target = achat; cibleCapture = achat; achat.SendEvent(ev); }
            }
            else if (ecran == "fiche")
            {
                // fiche joueur complète : -onglet mien (le meilleur titulaire, sur le Garage) ou autre (le premier joueur du Recrutement)
                var cr = new Creation { Demo = true }; cr.Commencer();
                for (int i = 0; i < etape; i++) Avancer();
                if (Arg("-onglet") == "autre")
                {
                    Recrutement.Vue = "recherche"; var r = new Recrutement(); Afficher(r, false);
                    FicheJoueur.Ouvrir(Recrutement.Sel);
                }
                else if (Arg("-visage") is string fv)
                {
                    // faceModal du meilleur titulaire, avec des réglages « cle=n,cle=n » (ou « auto »)
                    Afficher(new Garage(), false);
                    foreach (var kv in fv.Split(','))
                    { var a = kv.Split('='); if (a.Length == 2 && int.TryParse(a[1], out var nv)) VisageDessine.Look(Garage.Sel, true)[a[0]] = Kickdrive.Coeur.Commun.JsonNoeud.De(nv); }
                    Afficher(new Garage(), false); FenetreVisage.Ouvrir(Garage.Sel);
                }
                else { Afficher(new Garage(), false); FicheJoueur.Ouvrir(Garage.Sel); }
            }
            else if (ecran == "messages")
            {
                // -onglet vest : semaines jouées jusqu'au premier message de vestiaire à réponse, ouvert ; -reponse : on répond (1er choix)
                var cr = new Creation { Demo = true }; cr.Commencer();
                for (int i = 0; i < etape; i++) Avancer();
                if (Arg("-onglet") == "vest")
                {
                    for (int n = 0; n < 400 && !C.S.Inbox.Any(VestiaireUi.Attend); n++) Avancer();
                    var mv = C.S.Inbox.FirstOrDefault(VestiaireUi.Attend);
                    if (mv != null)
                    {
                        Messages.Sel = mv.Id; Messages.Filtre = "tous";
                        if (Drapeau("-reponse")) Messages.Reactions[mv.Id] = C.RepondreVestiaire(mv.Id, Carriere.ChoixMessage(mv)[0]);
                    }
                }
                else if (Arg("-onglet") is string mt && mt != "vest")
                {
                    // lot C : -onglet mgrOffre|sponsor (créés tout de suite), acad|detect|mgrNat|createur (semaines jouées jusqu'au premier) ;
                    // ces messages suivent des choix du joueur (un créateur recruté, un jeune qui perce, une réputation de sélectionneur) :
                    // la capture prépare ces conditions, sinon une carrière sans décisions ne les reçoit jamais
                    if (mt == "mgrOffre") { ReputationPourOffre(); C.Approcher(ClubPourOffre()); }
                    else if (mt == "sponsor") { C.S.Budget = Math.Max(C.S.Budget ?? 0, 10000); C.ChercherSponsors(); }
                    else
                    {
                        PreparerMessageLotC(mt);
                        for (int n = 0; n < 300 && CarriereEnCours && !C.S.Inbox.Any(x => x.Act?.Type == mt); n++) { if (mt == "acad") PreparerMessageLotC(mt); Avancer(); }
                    }
                    var ml = C.S.Inbox.FirstOrDefault(x => x.Act?.Type == mt);
                    if (ml != null) { Messages.Sel = ml.Id; Messages.Filtre = "tous"; }
                }
                // passe 28 (critère États) : -etat vide : boîte vidée (liste et lecteur montrent leur état vide)
                if (Arg("-etat") == "vide") { C.S.Inbox.Clear(); Messages.Sel = null; Messages.Filtre = "tous"; }
                Afficher(new Messages());
            }
            else if (ecran == "convocation")
            {
                // fenêtre de convocation du meilleur titulaire (Garage) ; -onglet reponse : après le sujet -sujet (féliciter par défaut)
                var cr = new Creation { Demo = true }; cr.Commencer();
                for (int i = 0; i < etape; i++) Avancer();
                Afficher(new Garage(), false);
                if (Arg("-onglet") == "reponse") VestiaireUi.Derniere = C.Convoquer(Garage.Sel, Arg("-sujet") ?? "feliciter");
                VestiaireUi.Convoquer(Garage.Sel, () => FicheJoueur.Ouvrir(Garage.Sel));
            }
            else if (ecran == "moment")
            {
                // P26 : mise en scène d'un moment clé par-dessus le Bureau ; -onglet signature|titre|promotion|licenciement|record (signature par défaut)
                var cr = new Creation { Demo = true }; cr.Commencer();
                for (int i = 0; i < etape; i++) Avancer();
                Afficher(new Bureau(), false);
                MiseEnScene.Montrer(MiseEnScene.Exemple(C, Arg("-onglet") ?? "signature"));
            }
            else if (ecran == "ceremonie")
            {
                // cérémonie des trophées après une saison jouée ; -revelation k : k-ième trophée (0 = MVP … dernier = champion)
                var cr = new Creation { Demo = true }; cr.Commencer();
                CaptureSaisons(1);
                var t = C.DerniersTrophees();
                if (t != null) Afficher(new Ceremonie(t, () => new Bureau(), int.TryParse(Arg("-revelation"), out var rv) ? rv : 0));
                else Afficher(new Bureau());
            }
            else if (ecran == "carte-saison")
            {
                // P23 : carte de fin de saison après -saisons n saisons (1 par défaut) ; -onglet portrait|paysage ; -carte : les deux PNG
                // sont aussi écrits (1080×1350 et 1920×1080) à côté de la capture, et la capture attend qu'ils le soient
                var cr = new Creation { Demo = true }; cr.Commencer();
                CaptureSaisons(1);
                CarteSaisonUi.Format = Arg("-onglet") == "paysage" ? FormatCarte.Paysage : FormatCarte.Portrait;
                int sc = C.DerniereSaisonCarte();
                Afficher(new CarteSaisonUi(sc, () => new Bureau()));
                if (Drapeau("-carte") && C.CarteDeSaison(sc) is DonneesCarte dc)
                {
                    CarteSaisonUi.Enregistrer(dc, FormatCarte.Portrait, FormatCarte.Paysage);
                    captureQuand = () => !CarteSaisonUi.EnRendu && Partage.EnCours == 0;
                }
            }
            else if (ecran == "flux")
            {
                // fil Flux (P12) après -etape semaines (12 par défaut) ; -onglet tout|club|joueurs|medias ; -article : le dernier article ouvert
                var cr = new Creation { Demo = true }; cr.Commencer();
                CaptureSaisons();
                int ns = int.TryParse(Arg("-etape"), out var ne) ? ne : 12;
                for (int i = 0; i < ns; i++) Avancer();
                Flux.Filtre = Arg("-onglet") ?? "tout";
                // passe 28 (critère États) : -etat vide : fil, articles et rumeurs vidés (état vide du fil et des rumeurs)
                if (Arg("-etat") == "vide") { var pr = C.Presse(); pr.Fil.Clear(); pr.Articles.Clear(); pr.Rumeurs.Clear(); }
                Afficher(new Flux());
                if (Drapeau("-article") && C.Articles().FirstOrDefault() is ArticlePresse ar) PresseUi.Article(ar.Id);
            }
            else if (ecran == "conference")
            {
                // conférence de presse (P12) : semaines jouées jusqu'à la première en attente ; -onglet question|reponse|fin ; -ton confiant|prudent|piquant
                var cr = new Creation { Demo = true }; cr.Commencer();
                for (int i = 0; i < etape; i++) Avancer();
                for (int n = 0; n < 400 && C.ConferenceEnAttente() == null && CarriereEnCours; n++) Avancer();
                Afficher(new Bureau(), false);
                var cf = C.ConferenceEnAttente();
                if (cf != null)
                {
                    string o = Arg("-onglet") ?? "question";
                    int nq = o == "fin" ? cf.Q.Count : o == "reponse" ? 1 : 0;
                    for (int q = 0; q < nq; q++) PresseUi.Repondre(cf.Id, q, Arg("-ton") ?? Carriere.TONS[q % 3]);
                    if (nq == 0) PresseUi.Conference(cf.Id);
                }
            }
            else if (ecran == "article")
            {
                // article (P12) : semaines jouées jusqu'au premier article à la une (sinon n'importe lequel)
                var cr = new Creation { Demo = true }; cr.Commencer();
                for (int n = 0; n < 400 && !C.Articles(une: true).Any() && CarriereEnCours; n++) Avancer();
                Afficher(new Bureau(), false);
                var ar = C.Articles(une: true).FirstOrDefault() ?? C.Articles().FirstOrDefault();
                if (ar != null) PresseUi.Article(ar.Id);
            }
            else if (ecran == "nego")
            {
                // négociation P13 : -onglet club (joueur sous contrat, étape club), agent (club d'accord, étape agent), libre (agent libre),
                // prolong (prolongation du meilleur titulaire) ; -tours n : n offres sous la demande pour remplir l'historique
                var cr = new Creation { Demo = true }; cr.Commencer();
                for (int i = 0; i < etape; i++) Avancer();
                string o = Arg("-onglet") ?? "club";
                Recrutement.Vue = o == "prolong" ? "contrats" : "recherche";
                Afficher(new Recrutement(), false);
                string pid = CibleNego(o);
                if (pid != null)
                {
                    if (o == "agent") C.AccepterContreOffre(pid);
                    MercatoUi.Ouvrir(pid, o == "prolong");
                    int nt = int.TryParse(Arg("-tours"), out var t0) ? t0 : 0;
                    for (int kt = 0; kt < nt && MercatoUi.Nego != null; kt++) MercatoUi.Proposer();
                }
            }
            else if (ecran == "annonce")
            {
                // affiche d'annonce officielle (P13) : une recrue signée (ou à défaut une prolongation) ; -onglet monde : un transfert majeur d'un autre club
                var cr = new Creation { Demo = true }; cr.Commencer();
                for (int i = 0; i < etape; i++) Avancer();
                AnnonceOfficielle an = null;
                if (Arg("-onglet") == "monde")
                {
                    for (int n = 0; n < 200 && CarriereEnCours && (an = C.AnnoncesMercato().FirstOrDefault(x => x.Club != C.S.User)) == null; n++) Avancer();
                }
                else
                {
                    foreach (var o in new[] { "libre", "prolong" })
                    {
                        var pid = CibleNego(o); if (pid == null) continue;
                        var r = C.AccepterContreOffre(pid);
                        if (r.Ok && r.Annonce != null) { an = r.Annonce; break; }
                        C.AbandonnerNego(pid);
                    }
                }
                Recrutement.Vue = "journal";
                Afficher(new Recrutement(), false);
                if (an != null) MercatoUi.Affiche(an.Id);
            }
            else if (ecran == "staff")
            {
                var cr = new Creation { Demo = true }; cr.Commencer();
                for (int i = 0; i < etape; i++) Avancer();
                if (Arg("-onglet") is string so) Encadrement.Vue = so; // jury 7 : « marche » = marché du staff
                Afficher(new Encadrement());
            }
            else if (ecran == "academie")
            {
                // P18 : -onglet effectif|detection|formes|fiche|prospect|rapport ; -etape n semaines jouées d'abord (8 par défaut : rapports, circuit amateur)
                var cr = new Creation { Demo = true }; cr.Commencer();
                CaptureSaisons();
                int ns = int.TryParse(Arg("-etape"), out var ne) ? ne : 8;
                for (int i = 0; i < ns; i++) Avancer();
                string o = Arg("-onglet") ?? "effectif";
                AcademieEcran.Vue = o == "prospect" || o == "rapport" ? "detection" : o == "fiche" ? "effectif" : o;
                Afficher(new AcademieEcran());
                if (o == "fiche" && C.JeunesAcademie().FirstOrDefault() is JeuneAcademie ja) AcademieUi.FicheJeune(ja.J.Id);
                else if (o == "prospect" && C.ClassementAmateurEnLigne(C.U().Region).FirstOrDefault() is Prospect px) AcademieUi.FicheProspect(px.Id);
                else if (o == "rapport" && C.Rapports().FirstOrDefault() is RapportRecruteur rr) AcademieUi.Rapport(rr.Id);
            }
            else if (ecran == "carriere")
            {
                // P19 : -onglet profil|offres|entretien|palmares|selection|scene ; -saisons n saisons jouées d'abord (1 par défaut)
                var cr = new Creation { Demo = true }; cr.Commencer();
                CaptureSaisons(1);
                for (int i = 0; i < etape; i++) Avancer();
                string o = Arg("-onglet") ?? "profil";
                if (o == "offres" || o == "entretien")
                {
                    // une approche d'un club voisin, comme en semaine 6 (capture seulement : rien n'est sauvegardé)
                    ReputationPourOffre(); var of = C.Approcher(ClubPourOffre());
                    if (o == "entretien" && of != null) C.RepondreApproche(of.Id, true);
                    CarriereEcran.Vue = "offres"; Afficher(new CarriereEcran());
                    if (o == "entretien" && of != null) CarriereUi.Entretien(of.Id, null);
                }
                else
                {
                    if (o == "selection" && C.SelectionDuManager() == null && C.ClassementNations().FirstOrDefault(n => n.Code == C.Pl(C.U().Roster[0])?.Nat) is NationInfo ni)
                    {
                        // un sélectionneur a la réputation que la fédération demande (le cœur refuse sinon)
                        C.Mgr().Rep = Math.Max(C.Mgr().Rep, C.RepPourDiriger(ni.Code));
                        C.NommerSelection(ni.Code, C.ProchaineCoupe(), Drapeau("-attente"));
                    }
                    CarriereEcran.Vue = o; Afficher(new CarriereEcran());
                }
            }
            else if (ecran == "commercial")
            {
                // P20 : -onglet sponsors|nego|contenu|fans|maison ; -etape n semaines jouées d'abord (6 par défaut)
                var cr = new Creation { Demo = true }; cr.Commencer();
                int ns = int.TryParse(Arg("-etape"), out var ne) ? ne : 6;
                for (int i = 0; i < ns; i++) Avancer();
                string o = Arg("-onglet") ?? "sponsors";
                if ((o == "sponsors" || o == "nego") && C.OffresSponsors().Count == 0) { C.S.Budget = Math.Max(C.S.Budget ?? 0, 10000); C.ChercherSponsors(); }
                CommercialEcran.Vue = o == "nego" ? "sponsors" : o;
                Afficher(new CommercialEcran());
                if (o == "nego" && C.OffresSponsors().FirstOrDefault() is ContratSponsor sp) CommercialUi.Negocier(sp.Id, null);
            }
            else if (ecran == "histoire" || ecran == "hof")
            {
                // P21 : -onglet records|hof|archives|club ; -saisons n saisons jouées d'abord (3 par défaut) ; « hof » : la cérémonie
                // d'intronisation de la dernière promotion du Hall of Fame (-revelation k : k-ième étape)
                var cr = new Creation { Demo = true }; cr.Commencer();
                CaptureSaisons(3);
                for (int i = 0; i < etape; i++) Avancer();
                if (ecran == "hof")
                {
                    for (int sk = 0; sk < 6 && CarriereEnCours && C.HallOfFame().Count == 0; sk++) { int s0 = C.S.Season; for (int gk = 0; gk < 3000 && CarriereEnCours && C.S.Season == s0 && C.S.Chomage == null; gk++) Avancer(); }
                    var hf = C.HallOfFame().FirstOrDefault();
                    HistoireEcran.Vue = "hof";
                    if (hf != null) Afficher(new CeremonieHof(C.Promotion(hf.Retraite), () => new HistoireEcran(), true, int.TryParse(Arg("-revelation"), out var rv) ? rv : 0));
                    else Afficher(new HistoireEcran());
                }
                else
                {
                    HistoireEcran.Vue = Arg("-onglet") ?? "records";
                    if (Arg("-cat") is string ct) HistoireEcran.Cat = ct;
                    Afficher(new HistoireEcran());
                }
            }
            else if (ecran == "chomage")
            {
                var cr = new Creation { Demo = true }; cr.Commencer();
                for (int i = 0; i < etape; i++) Avancer();
                C.S.Fired = true; C.Licencie();
                Afficher(new Bureau());
            }
            else if (ecran == "bilan")
            {
                // -resultat g ou p : on enchaîne les séries jusqu'à une victoire ou une défaite
                var cr = new Creation { Demo = true }; cr.Commencer();
                for (int i = 0; i < etape; i++) Avancer();
                string voulu = Arg("-resultat");
                SerieJouee r = null;
                for (int n = 0; n < 400; n++)
                {
                    if (C.UserMatch() == null) { if (!C.Advance()) C.SimRest(); continue; }
                    if (Drapeau("-decisions"))
                    {
                        // P15 : série jouée avec un temps mort, une consigne et un recadrage, pour le bloc « Vos décisions »
                        var sd = new SerieDirecte(C); sd.Commencer();
                        for (int i = 0; i < 60 && !sd.G.Done; i++) { sd.Pas(); sd.Bord.Ignorer(); }
                        var pl = sd.G.S[0].Pl; sd.Consigne(pl[0].P.Id, "def"); sd.Recadrer(pl[pl.Count - 1].P.Id);
                        sd.TempsMort(sd.G.Sc[0] < sd.G.Sc[1] ? "pousser" : "calmer");
                        sd.SimulerFin(); r = sd.Terminer();
                    }
                    else r = C.SimRest();
                    if (voulu == null || (voulu == "g") == r.Gagne) break;
                }
                // -onglet analyse (P17) : l'onglet Analyse du bilan ; -manche n : une manche (1, 2…) au lieu de la série entière
                BilanSerie.Onglet = Arg("-onglet") == "analyse" ? "analyse" : "resume";
                BilanSerie.MancheSel = int.TryParse(Arg("-manche"), out var mn) ? mn - 1 : -1;
                Afficher(r != null ? new BilanSerie(r, () => new Bureau()) : (Ecran)new Bureau());
                // -decisions : la page défile jusqu'au bloc « Vos décisions » (sous les cartes des manches, hors de l'écran sinon)
                if (Drapeau("-decisions") && BilanSerie.Onglet == "resume")
                    scene.schedule.Execute(() =>
                    {
                        var sv = scene.Q<ScrollView>(className: "ecran"); var cd = scene.Q(className: "dx-bilan");
                        if (sv != null && cd != null) sv.ScrollTo(cd);
                    }).StartingIn(500);
            }
            else if (ecran == "rapport")
            {
                // rapport sur l'adversaire avant la prochaine série (P17) ; -analyste n : niveau de l'analyste du club (fiabilité)
                var cr = new Creation { Demo = true }; cr.Commencer();
                for (int i = 0; i < etape; i++) Avancer();
                for (int n = 0; n < 60 && C.UserMatch() == null; n++) if (!C.Advance()) break;
                if (int.TryParse(Arg("-analyste"), out var an) && C.U().Staff != null)
                {
                    var st = C.GenStaff("analyst", an); st.Team = C.S.User; C.U().Staff.Analyst = st.Id;
                }
                Afficher(new RapportAdversaire(() => new Bureau()));
            }
            else if ((ecran == "match" || ecran == "direct") && !DirectP15())
            {
                // -onglet pre|live|post : avant le match, en direct (après -attente secondes), ou après la première manche
                // -ecran direct (P16) : en direct ; -entree [-plan 0|1|2|3] : entrée des équipes (capture quand le plan est à l'écran) ;
                // -ralenti [-angle 0|1|2] : ralenti du premier but de la manche, capturé sous l'angle demandé ; -hommedumatch : fin de série
                // avec l'homme du match ; -apres s : délai après la condition (plan, angle) avant la capture (1,2 s par défaut)
                var cr = new Creation { Demo = true }; cr.Commencer();
                for (int i = 0; i < etape; i++) Avancer();
                for (int n = 0; n < 60 && C.UserMatch() == null; n++) if (!C.Advance()) break;
                // -livree L01 : livrée de la Boutique équipée (S.shop.eq)
                if (Arg("-livree") is string lv) { var sh = new Kickdrive.Coeur.Commun.JsonObjet(); sh["cr"] = Kickdrive.Coeur.Commun.JsonNoeud.De(0); sh["own"] = new Kickdrive.Coeur.Commun.JsonTableau(); sh["eq"] = Kickdrive.Coeur.Commun.JsonNoeud.De(lv); C.S.Autres["shop"] = sh; }
                var o = Arg("-onglet") ?? (ecran == "direct" ? "live" : "pre");
                DiffusionTV.CaptureSansEntree = !Drapeau("-entree"); DiffusionTV.CaptureRalenti = Drapeau("-ralenti"); MatchDirect.Rejeu.Clear();
                MatchDirect.TiroirForce = Drapeau("-tiroir");
                // passe 15 (jury 13, n° 16) : -sansnoms : pas de pseudo au-dessus des voitures ; -imagecle : idem, et l'image 3D seule
                // (sans aucune interface) est écrite en carriere-cle.png à côté de la capture (nouvelle image clé de l'accueil)
                MatchDirect.SansNoms = Drapeau("-sansnoms") || Drapeau("-imagecle");
                DiffusionTV.CaptureAngle = int.TryParse(Arg("-angle"), out var an) ? Mathf.Clamp(an, 0, 2) : 0;
                if (Drapeau("-hommedumatch")) o = "fin";
                MatchDirect.VueSerie = !Drapeau("-manche"); // fin de série : panneau « Série » (par défaut) ou « Manche n » avec -manche
                var dd = MatchDirect.Serie(C);
                MatchDirect.Choisir(Arg("-vue") != "2d", Arg("-camera") ?? "tv", Arg("-camera") == "voiture" ? 0 : -1);
                if (o == "post" && dd != null) { dd.Commencer(); dd.FinirManche(); MatchDirect.Etape = "post"; }
                if (o == "fin" && dd != null) { dd.SimulerFin(); MatchDirect.Etape = "post"; }
                Afficher(new MatchDirect());
                // -entree -mesure : l'écran d'avant-match d'abord ; la mesure clique « Regarder » elle-même quand tout est installé,
                // pour que la construction de la capture (monde, carrière, semaines jouées) ne compte pas comme une image du jeu
                if (o == "live" && Drapeau("-entree") && Arg("-mesure") != null) clicMesure = MatchDirect.Regarder;
                else if (o == "live") MatchDirect.Regarder();
                // passe 14 (jury 12, n° 6) : direct en capture (sans entrée, ralenti ni mesure) à heure fixe du direct, pas au temps réel
                if (o == "live" && !Drapeau("-entree") && !Drapeau("-ralenti") && Arg("-mesure") == null) CaptureFigee();
                if (Drapeau("-entree") && int.TryParse(Arg("-plan"), out var plan)) captureQuand = () => DiffusionTV.PlanEntree == plan;
                if (o == "live" && Drapeau("-ralenti") && dd?.G != null)
                {
                    // un vrai but : le cœur joue la manche jusqu'au premier but, le direct rejoue les trois derniers événements
                    // (le but compris) et son ralenti commence à l'angle demandé
                    var vus = new List<Kickdrive.Coeur.Moteur.Evenement>();
                    for (int i = 0; i < 800 && !dd.G.Done; i++) { var e = dd.Pas(); dd.Bord?.Ignorer(); if (e == null) break; vus.Add(e); if (e.Kind == "goal") break; }
                    if (vus.Count > 0 && vus[vus.Count - 1].Kind == "goal")
                    {
                        DiffusionTV.CaptureRalenti = false;
                        foreach (var e in vus.Skip(Math.Max(0, vus.Count - 3))) MatchDirect.Rejeu.Enqueue(e);
                        // P23 : -clip : le clip GIF du ralenti est demandé tout seul, la capture attend qu'il soit écrit (avis à l'écran)
                        bool clip = Drapeau("-clip"); string ecrit = null;
                        EnregistreurClip.Auto = clip;
                        if (clip) EnregistreurClip.Ecrit += x => ecrit = x;
                        Afficher(new MatchDirect(), false);
                        captureQuand = clip ? () => ecrit != null : () => DiffusionTV.AngleRalenti == DiffusionTV.CaptureAngle;
                        // -but : la capture attend l'explosion du but (effets)
                        if (!clip && Drapeau("-but")) captureQuand = () => Kickdrive.Spectacle.Stade3D.I != null && Kickdrive.Spectacle.Stade3D.I.DernierBut >= 0;
                    }
                }
            }
            else if (ecran == "direct")
            {
                // P15 : le direct interactif en cours de manche (-pas n événements joués), avec -moment (moment clé, -sens pour|contre),
                // -tm (fenêtre du temps mort), -consigne (consignes individuelles et recadrage), -mc (vitesse « moments clés »)
                var cr = new Creation { Demo = true }; cr.Commencer();
                for (int i = 0; i < etape; i++) Avancer();
                for (int n = 0; n < 60 && C.UserMatch() == null; n++) if (!C.Advance()) break;
                var dd = MatchDirect.Serie(C);
                MatchDirect.Choisir(Arg("-vue") != "2d", "tv", -1);
                DiffusionTV.CaptureSansEntree = true; DiffusionTV.CaptureRalenti = false; DiffusionTV.CaptureAngle = 0; MatchDirect.Rejeu.Clear();
                MatchDirect.TiroirForce = Drapeau("-consigne") || Drapeau("-tiroir"); // passe AAA 3 : tiroir des consignes ouvert avec -consigne ou -tiroir
                Afficher(new MatchDirect());
                if (dd != null)
                {
                    MatchDirect.Regarder();
                    int pas = int.TryParse(Arg("-pas"), out var np) ? np : 45;
                    for (int i = 0; i < pas && !dd.G.Done; i++) { dd.Pas(); dd.Bord.Ignorer(); }
                    if (Drapeau("-consigne")) { var pl = dd.G.S[0].Pl; dd.Consigne(pl[0].P.Id, "def"); if (pl.Count > 1) dd.Recadrer(pl[1].P.Id); }
                    if (Drapeau("-mc")) MatchDirect.MomentsCles = true;
                    if (Drapeau("-moment")) dd.Bord.ForcerMoment(Arg("-sens") ?? "contre");
                    else if (Drapeau("-tm")) MatchDirect.TempsMortAuDebut = true;
                    Afficher(new MatchDirect(), false);
                    if (Arg("-mesure") == null) CaptureFigee(); // passe 14 (jury 12, n° 6) : direct-plein et direct-tiroir au même instant
                }
            }
            else if (ecran == "defis")
            {
                // P22 : -onglet liste|fiche|semaine|code|suivi|resultat ; -scenario id ou numéro (1 à 8) ; -code texte (saisie, liste)
                // suivi : -etape n semaines jouées (6 par défaut), Bureau avec le suivi ; resultat : scénario joué jusqu'à sa fin
                string o = Arg("-onglet") ?? "liste";
                string sid = Arg("-scenario") ?? "premier";
                int si = int.TryParse(sid, out var sn) ? Mathf.Clamp(sn - 1, 0, Carriere.SCENARIOS.Length - 1) : Math.Max(0, Carriere.IndexScenario(sid));
                var code = Carriere.LireCode(Carriere.CodeNeuf(si, si * 7919 + 1), out _);
                if (o == "fiche") DefisEcran.Ouvrir(code, null);
                else if (o == "semaine") { var hb = Carriere.DefiDeLaSemaine(DateTime.UtcNow); DefisEcran.Ouvrir(hb.Code, hb.Cle); }
                else if (o == "suivi" || o == "resultat")
                {
                    Installer(Carriere.DemarrerScenario(code, "Tim").S);
                    int ns = int.TryParse(Arg("-etape"), out var ne) ? ne : 6;
                    for (int n = 0; n < (o == "suivi" ? ns : 3000) && CarriereEnCours && C.S.Scen.EnCours; n++) Avancer();
                    Afficher(new Bureau());
                }
                else
                {
                    if (Arg("-code") is string cs) DefisEcran.Saisir(cs);
                    DefisEcran.Vue = "liste"; Afficher(new DefisEcran());
                }
            }
            else if (ecran == "editeur")
            {
                // P24 : -onglet clubs|joueurs|fiche|packs|import ; le pack édité est la copie du monde d'origine (fiche : son meilleur club,
                // -joueur : la fiche de son meilleur joueur) ; import : l'avertissement d'import d'un pack ; -creation : l'étape 1 avec le choix du monde
                var pk = PackMonde.DepuisMonde(C.S, "monde-origine", Langue.Tx("u.ed.origine.nom"));
                EditeurMonde.Pack = pk;
                string o = Arg("-onglet") ?? "packs";
                EditeurMonde.Onglet = o == "import" ? "packs" : o;
                if (Drapeau("-joueur")) { EditeurMonde.SelType = "joueur"; EditeurMonde.Sel = pk.Joueurs.OrderByDescending(x => x.A.Sum(a => a ?? 0)).First().Id; EditeurMonde.Onglet = "fiche"; }
                else { EditeurMonde.SelType = "club"; EditeurMonde.Sel = pk.Clubs.OrderByDescending(x => x.Reputation).First().Id; }
                if (Drapeau("-livree")) { var cl = pk.Clubs.First(x => x.Id == EditeurMonde.Sel); pk.Livrees.Add(new PackLivree { Id = "braise", Nom = "Braise", Couleurs = new List<string> { "#ff5a1f", "#1a0b05", "#ffc53d" }, Motif = "chevrons" }); cl.Livree = "braise"; }
                if (Drapeau("-creation")) { Afficher(new Creation { Demo = true, PackDemo = pk }); }
                else Afficher(new EditeurMonde(), false);
                if (o == "import") EditeurMonde.Avertissement(new PacksLocaux.Fichier { Nom = "ligue-des-forges.json", Pack = pk });
            }
            else if (ecran == "reglages")
            {
                var cr = new Creation { Demo = true }; cr.Commencer();
                for (int i = 0; i < etape; i++) Avancer();
                // -onglet sauvegarde|affichage|credits|interface (interface : l'onglet Affichage, défilé jusqu'à la catégorie Interface)
                if (Arg("-onglet") is string o) { Reglages.Onglet = o == "interface" ? "affichage" : o; Reglages.Viser = o == "interface" ? o : null; }
                // passe 28 (critère États) : -onglet sauvegarde -etat vide : colonne « Copie de secours » sans copie (son état vide)
                if (Arg("-etat") == "vide") { Reglages.Onglet = "sauvegarde"; Reglages.SecoursVideCapture = true; }
                Afficher(new Reglages(() => new Bureau()));
            }
            else if (ecran == "accueil" && Drapeau("-carriere"))
            {
                Accueil.SansImageCle = Drapeau("-vitrine"); Accueil.SansVitrine = Drapeau("-sansvitrine");
                // refonte AAA : accueil avec une carrière en cours (tuile « Continuer la carrière », écusson du club, « Reprendre »)
                // jury 8 (n° 67) : « 9e/16 » ici contre « 11e/16 » au Bureau : la capture de l'accueil restait en semaine 1 quand celle
                // du Bureau avançait d'une semaine (le mercato des IA change les niveaux). Même avance que le Bureau (-etape n).
                var cr = new Creation { Demo = true }; cr.Commencer();
                for (int i = 0; i < etape; i++) Avancer();
                Afficher(new Accueil());
            }
            else
            {
                Accueil.SansImageCle = Drapeau("-vitrine"); Accueil.SansVitrine = Drapeau("-sansvitrine");
                // passe 28 (critère États) : -menu charger|options ouvre un sous-menu ; avec -menu charger, -etat vide|chargement|erreur
                // force l'état du chargement (aucune sauvegarde, lecture en cours, sauvegarde illisible)
                string mn = Arg("-menu");
                Accueil.EtatCapture = mn == "charger" ? Arg("-etat") : null;
                Afficher(new Accueil { Menu = mn == "charger" ? "load" : mn == "options" ? "opt" : null });
            }
            // P23 : -photo : la capture en un bouton (F12) est prise pendant l'attente, la capture de la PR montre l'avis et son chemin
            if (Drapeau("-photo"))
            {
                var cq = captureQuand; bool prise = false; float des = Time.realtimeSinceStartup + 2.5f;
                captureQuand = () =>
                {
                    if (cq != null ? !cq() : Time.realtimeSinceStartup < des) return false;
                    if (!prise) { prise = true; Partage.Capturer(); return false; }
                    return Partage.EnCours == 0 && Partage.DernierFichier != null;
                };
            }
            float attente = float.TryParse(Arg("-attente"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var at) ? at : 2.5f;
            // -diagvitrine : après l'attente, l'état de la vitrine de l'accueil est écrit à côté de la capture (Accueil.Diag), puis capture (-apres s)
            if (Drapeau("-diagvitrine")) { float dv = Time.realtimeSinceStartup + attente; bool fait = false; captureQuand = () => fait || (Time.realtimeSinceStartup >= dv && (fait = Accueil.Diag.Ecrire(Partage.DossierForce))); }
            StartCoroutine(Capturer(fichier, attente));
        }

        /// <summary>
        /// Passe 14 (jury 12, n° 6) : le direct d'une capture avance à l'horloge fixe de la lecture (un pas par tour de sa boucle)
        /// et se fige après -attente secondes de direct (2,5 par défaut) ; la capture part quand il est figé (-apres s ensuite, pour
        /// que la caméra se pose). Deux captures du même direct (tiroir ouvert ou fermé) montrent ainsi le même instant.
        /// </summary>
        void CaptureFigee()
        {
            float s = float.TryParse(Arg("-attente"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var at) ? at : 2.5f;
            Kickdrive.Spectacle.Lecture.HorlogeFixe(Mathf.Max(.1f, s));
            captureQuand = () => Kickdrive.Spectacle.Lecture.Figee;
        }

        System.Collections.IEnumerator Capturer(string fichier, float attente)
        {
            // -mesure s (P8) : sans limite d'images ni synchro, on mesure la durée de chaque image pendant les s dernières secondes de l'attente
            float mesure = float.TryParse(Arg("-mesure"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var ms) ? ms : 0;
            // -entree avec -mesure : la mesure couvre l'entrée des équipes elle-même (de son premier plan à sa fin, au plus s secondes)
            bool mesureEntree = mesure > 0 && Drapeau("-entree");
            if (captureQuand != null && !mesureEntree)
            {
                float lim = Time.realtimeSinceStartup + 90;
                while (!captureQuand() && Time.realtimeSinceStartup < lim) yield return null;
                attente = float.TryParse(Arg("-apres"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var ap) ? ap : 1.2f;
                if (mesure > 0) attente = Mathf.Max(attente, mesure);
            }
            if (mesure > 0)
            {
                Spectacle.Qualite.SansPlafond = true; Spectacle.Qualite.AppliquerSynchro();
                var d = new List<float>();
                // journal : pour chaque image, sa durée, sa phase, les sections notées (Spectacle.Mesure), les ramasse-miettes et la mémoire
                var journal = new List<(float ms, string phase, string sections, double notees, int gc0, int gc2, long mem)>();
                var sw = System.Diagnostics.Stopwatch.StartNew();
                Kickdrive.Spectacle.Mesure.Actif = true;
                double tPrec = 0; int g0 = GC.CollectionCount(0), g2 = GC.CollectionCount(2); long m0 = GC.GetTotalMemory(false);
                void Noter(float duree)
                {
                    var sec = Kickdrive.Spectacle.Mesure.Prendre(out var tot);
                    int n0 = GC.CollectionCount(0), n2 = GC.CollectionCount(2); long mm = GC.GetTotalMemory(false);
                    journal.Add((duree * 1000, Kickdrive.Spectacle.Mesure.Phase, sec, tot, n0 - g0, n2 - g2, mm - m0));
                    g0 = n0; g2 = n2; m0 = mm;
                    d.Add(duree);
                }
                if (mesureEntree)
                {
                    // l'avant-match à l'écran (stade actif) pendant 1,5 s : la construction de la capture est passée
                    Kickdrive.Spectacle.Mesure.Phase = "avant-match";
                    yield return new WaitForSecondsRealtime(1.5f);
                    yield return new WaitForEndOfFrame();
                    Kickdrive.Spectacle.Mesure.Prendre(out _);
                    tPrec = sw.Elapsed.TotalSeconds; g0 = GC.CollectionCount(0); g2 = GC.CollectionCount(2); m0 = GC.GetTotalMemory(false);
                    if (clicMesure != null) { Kickdrive.Spectacle.Mesure.Phase = "clic Regarder"; clicMesure(); clicMesure = null; }
                    float lim = Time.realtimeSinceStartup + 20;
                    float fin = Time.realtimeSinceStartup + mesure;
                    // durée de chaque image : d'une fin d'image à la suivante (les sections notées dans l'intervalle sont les siennes)
                    while (Time.realtimeSinceStartup < fin && (DiffusionTV.EntreeEnCours || (journal.Count < 3 && Time.realtimeSinceStartup < lim)))
                    {
                        yield return new WaitForEndOfFrame();
                        double t = sw.Elapsed.TotalSeconds; Noter((float)(t - tPrec)); tPrec = t;
                    }
                }
                else
                {
                    yield return new WaitForSecondsRealtime(Mathf.Max(0, attente - mesure));
                    Kickdrive.Spectacle.Mesure.Prendre(out _);
                    float fin = Time.realtimeSinceStartup + mesure;
                    while (Time.realtimeSinceStartup < fin) { yield return null; Noter(Time.unscaledDeltaTime); }
                }
                Kickdrive.Spectacle.Mesure.Actif = false;
                var pires = journal.Select((x, i) => (x, i)).OrderByDescending(y => y.x.ms).Take(5).ToList();
                d.Sort();
                float moy = 0; foreach (var x in d) moy += x; moy /= Math.Max(1, d.Count);
                float p99 = d.Count > 0 ? d[Math.Min(d.Count - 1, (int)(d.Count * .99f))] : 0, pire = d.Count > 0 ? d[d.Count - 1] : 0;
                var inv = System.Globalization.CultureInfo.InvariantCulture;
                var txt = new System.Text.StringBuilder(string.Format(inv,
                    "images {0}|resolution {1}x{2}|gpu {9}|qualite {10}|ips_moyen {3:0.0}|ms_moyen {4:0.00}|ms_p99 {5:0.00}|ips_1pc_bas {6:0.0}|ms_pire {7:0.00}|son_crete {8:0.000}|".Replace('|', '\n'),
                    d.Count, Screen.width, Screen.height, 1 / Math.Max(1e-6f, moy), moy * 1000, p99 * 1000, 1 / Math.Max(1e-6f, p99), pire * 1000, Spectacle.Sons.Crete, SystemInfo.graphicsDeviceName, QualitySettings.names[QualitySettings.GetQualityLevel()]));
                // les 5 images les plus longues : rang dans la mesure, phase, sections mesurées et reste (rendu, mise en page et texte de l'interface, GPU)
                for (int k = 0; k < pires.Count; k++)
                {
                    var (x, i) = pires[k];
                    txt.AppendFormat(inv, "pire_{0} {1:0.00} ms | image {2} | phase {3} | {4} | reste {5:0.0} ms (rendu, interface, GPU) | gc0 +{6} gc2 +{7} | memoire {8:+0.0;-0.0} Mo\n",
                        k + 1, x.ms, i + 1, string.IsNullOrEmpty(x.phase) ? "-" : x.phase, string.IsNullOrEmpty(x.sections) ? "aucune section" : x.sections,
                        Math.Max(0, x.ms - x.notees), x.gc0, x.gc2, x.mem / 1048576.0);
                }
                System.IO.File.WriteAllText(fichier + ".fps.txt", txt.ToString());
            }
            else yield return new WaitForSecondsRealtime(attente);
            // jury 10 (n° 57) : la fenêtre a pu être agrandie ou déplacée pendant l'attente ; on réimpose la taille demandée (2 s au plus)
            var taille = TailleCapture();
            if (Screen.width != taille.x || Screen.height != taille.y)
            {
                Screen.SetResolution(taille.x, taille.y, FullScreenMode.Windowed);
                float limTaille = Time.realtimeSinceStartup + 2f;
                while ((Screen.width != taille.x || Screen.height != taille.y) && Time.realtimeSinceStartup < limTaille) yield return null;
                yield return new WaitForSecondsRealtime(.5f); // mise en page refaite à la nouvelle taille
            }
            // passe 27 : -mouvement dossier : 8 images de l'entrée rejouée de l'écran capturé (CaptureMouvement, EcransC.cs)
            var dosMvt = CaptureMouvement.Dossier(fichier);
            if (dosMvt != null) yield return CaptureMouvement.Sequence(dosMvt, courant == null || courant is MatchDirect || Fenetre.Ouverte ? null : (Action)(() => Afficher(courant)));
            yield return new WaitForEndOfFrame();
            if (Drapeau("-imagecle") && Spectacle.Stade3D.I != null)
                Accueil.Diag.EcrireImage(Spectacle.Stade3D.I.Rt, Path.Combine(Path.GetDirectoryName(Path.GetFullPath(fichier)) ?? "", "carriere-cle.png"));
            ScreenCapture.CaptureScreenshot(fichier);
            // passe 13 : la capture « -ecran creation » écrivait son image mais le jeu restait ouvert (tué par le script après 240 s).
            // On attend que l'image soit sur le disque (5 s au plus), puis on quitte proprement (QuitterCapture) avec un filet.
            float limImage = Time.realtimeSinceStartup + 5f;
            yield return new WaitForSecondsRealtime(.5f);
            while (!File.Exists(fichier) && Time.realtimeSinceStartup < limImage) yield return null;
            yield return new WaitForSecondsRealtime(.5f);
            QuitterCapture();
        }

        /// <summary>
        /// Fin d'une capture. Passe 13 : à la Création, le champ du nom de manager peut garder le focus clavier (focus rendu par le clavier
        /// à l'écran, IME ou clavier tactile de Windows ouverts sur le champ) et le lecteur ne se fermait plus après Application.Quit.
        /// On rend la main proprement (clavier à l'écran fermé, focus retiré, écran vidé), puis un filet sur un fil d'arrière-plan termine
        /// le processus s'il tourne encore 6 s après : une capture ne doit jamais bloquer la série de captures.
        /// </summary>
        void QuitterCapture(int code = 0)
        {
            try { ClavierEcran.Fermer(false); } catch (Exception) { }
            try { racine?.panel?.focusController?.focusedElement?.Blur(); } catch (Exception) { }
            try { courant = null; racine?.Clear(); } catch (Exception) { }
            var filet = new System.Threading.Thread(() =>
            {
                System.Threading.Thread.Sleep(6000);
                try { System.Diagnostics.Process.GetCurrentProcess().Kill(); } catch (Exception) { Environment.Exit(code); }
            }) { IsBackground = true, Name = "fin de capture" };
            filet.Start();
            Application.Quit(code);
        }

        /// <summary>Captures : un joueur avec qui une négociation s'ouvre (laissée ouverte) : club, agent, libre ou prolong ; null sinon.</summary>
        string CibleNego(string o)
        {
            var S = C.S; var u = C.U(); bool prol = o == "prolong";
            IEnumerable<Kickdrive.Coeur.Moteur.Joueur> l = prol ? u.Starters.Select(C.Pl)
                : o == "libre" ? S.Players.Valeurs().Where(p => p.Team == null && p.Age >= 18)
                : S.Players.Valeurs().Where(p => p.Team != null && p.Team != S.User && p.Region == u.Region && Carriere.Value(p) * 1.5 < (S.Budget ?? 0));
            foreach (var p in l.Where(p => p != null).OrderByDescending(p => Kickdrive.Coeur.Moteur.MoteurMatch.Ovr(p)).Take(40))
                if (C.OuvrirNego(p.Id, prol).Ok) return p.Id;
            return null;
        }

        /// <summary>Captures : joue -saisons n saisons entières (ou <paramref name="defaut"/>), jusqu'à la semaine 0 de la saison suivante.</summary>
        void CaptureSaisons(int defaut = 0)
        {
            int n = int.TryParse(Arg("-saisons"), out var ns) ? ns : defaut;
            for (int k = 0; k < n && CarriereEnCours; k++)
            {
                int s0 = C.S.Season;
                for (int g = 0; g < 3000 && CarriereEnCours && C.S.Season == s0 && C.S.Chomage == null; g++) Avancer();
            }
        }

        /// <summary>Semaine suivante, ou la série du joueur si un tournoi l'attend (comme la boucle de outils/exporter-reference.js).</summary>
        /// <summary>
        /// Captures : un club qui pourrait vraiment approcher ce manager (comme ClubInteresse : pas plus de 15 points au-dessus de sa
        /// réputation, pas nettement plus petit que son club), sinon le plus modeste de la région : jamais un club de 85 pour un manager de 9.
        /// </summary>
        /// <summary>Captures d'offres : un manager assez connu pour être approché (le cœur refuse sous Carriere.REP_OFFRES).</summary>
        void ReputationPourOffre() { if (C.Mgr() is EtatManager em) em.Rep = Math.Max(em.Rep, Carriere.REP_OFFRES + 5); }

        Kickdrive.Coeur.Moteur.Equipe ClubPourOffre()
        {
            var u = C.U(); double rep = C.ReputationManager();
            var region = C.S.Teams.Valeurs().Where(x => x.Id != C.S.User && x.Region == u.Region).ToList();
            return region.Where(x => x.Rep <= rep + 15 && x.Rep >= u.Rep - 8).OrderByDescending(x => x.Rep).FirstOrDefault()
                ?? region.OrderBy(x => x.Rep).FirstOrDefault();
        }

        /// <summary>Captures des messages du lot C : les conditions qu'un joueur aurait créées (le cœur décide ensuite seul).</summary>
        void PreparerMessageLotC(string type)
        {
            if (type == "createur")
            {
                // un créateur peu fiable recruté : sa polémique finit par arriver
                C.S.Budget = Math.Max(C.S.Budget ?? 0, 20000);
                var cr = C.VivierCreateurs().OrderBy(x => x.Fiab).FirstOrDefault();
                if (cr != null && C.RecruterCreateur(cr.Id).Ok) { var mien = C.Createurs().FirstOrDefault(x => x.Id == cr.Id); if (mien != null) mien.Fiab = 40; }
            }
            else if (type == "acad")
            {
                // un jeune de 16 ans au gros potentiel (refait chaque semaine : les jeunes vieillissent et partent) : un club plus
                // réputé de la région viendra le chercher pendant le mercato
                var y = C.JeunesAcademie().OrderByDescending(x => x.J.Pot).FirstOrDefault();
                if (y != null) { y.J.Age = Math.Max(16, y.J.Age); y.J.Pot = Math.Max(18, y.J.Pot); }
            }
            else if (type == "mgrNat" && C.Mgr() is EtatManager em) em.Rep = Math.Max(em.Rep, 95);
        }

        public SerieJouee Avancer()
        {
            SerieJouee r = null;
            var d = MatchDirect.D;
            if (d != null && d.M == C.UserMatch() && !d.Terminee && (d.G != null || d.Games.Count > 0)) { d.SimulerFin(); r = d.Terminer(); MatchDirect.D = null; }
            else if (C.UserMatch() != null) r = C.SimRest();
            else if (!C.Advance()) r = C.SimRest();
            Sauver();
            return r;
        }

        /// <summary>
        /// « Continuer » (P27, #433) : avance semaine après semaine jusqu'à la prochaine vraie décision, comme les grands jeux de manager :
        /// un match à jouer, une série jouée (son bilan), un message important (offre, contrat, propriétaire, burn-out…), l'ouverture
        /// du mercato, une nouvelle saison, un licenciement. Au plus 8 semaines d'un coup. Même tirage que des clics un par un.
        /// </summary>
        public void Continuer(Func<Ecran> ensuite)
        {
            var S = C.S; int s0 = S.Season, n0 = S.Nid; bool merc0 = Carriere.Wk(Math.Min(S.Week, Carriere.CAL.Length - 1)).Merc;
            // un message important arrivé pendant l'avance s'ouvre directement, même si un match ou un bilan de série l'accompagne :
            // le joueur le lit, puis revient au Bureau (testeur débutant : 22 messages sur 36 jamais ouverts)
            Func<Ecran> messages = () =>
            {
                var imp = C.S.Inbox.Where(m => !m.Read && NumMsg(m) >= n0 && Bureau.Important(m)).OrderByDescending(NumMsg).FirstOrDefault();
                if (imp == null) return ensuite();
                Messages.Filtre = "tous"; Messages.Sel = imp.Id; imp.Read = true; Sauver();
                return new Messages();
            };
            // nouvelle saison : la cérémonie des trophées passe avant les messages importants du début de saison (sinon elle était perdue)
            Func<Ecran> suite = () => Ceremonie.AMontrer(C) is TropheesSaison tr ? new Ceremonie(tr, messages) : messages();
            for (int k = 0; k < 8; k++)
            {
                var r = Avancer();
                if (r != null) { Afficher(new BilanSerie(r, suite)); return; }
                S = C.S;
                if (C.UserMatch() != null || S.Season != s0 || S.Fired || S.Chomage != null) break;
                if (S.Inbox.Any(m => NumMsg(m) >= n0 && Bureau.Important(m))) break;
                bool merc = Carriere.Wk(Math.Min(S.Week, Carriere.CAL.Length - 1)).Merc;
                if (merc && !merc0) break;
                merc0 = merc;
            }
            Afficher(suite(), false);
        }

        static int NumMsg(Message m) => m.Id != null && m.Id.Length > 1 && int.TryParse(m.Id.Substring(1), out var n) ? n : -1;

        /// <summary>Bouton « Simuler la série » : la semaine suivante, puis le bilan de la série si une série vient d'être jouée.</summary>
        public void AvancerPuis(Func<Ecran> ensuite)
        {
            var r = Avancer();
            if (r != null) Afficher(new BilanSerie(r, ensuite));
            else Afficher(ensuite(), false);
        }
    }
}
