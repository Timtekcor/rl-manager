using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Kickdrive.Coeur.Commun;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;
using static Kickdrive.Ecrans.Ui;

namespace Kickdrive.Ecrans
{
    /// <summary>
    /// Outil de QA (porte U3, ticket #367) : lancé avec <c>-autopilote dossier [-langue en] [-graine n]</c>, il joue une saison entière
    /// par les vrais écrans, comme un joueur : souris, clavier et manette virtuels de l'Input System (mêmes chemins que les vrais appareils :
    /// clic du pointeur, Entrée / bouton A = NavigationSubmitEvent, flèches = NavigationMoveEvent, Échap, Q/E, Start).
    /// Il visite chaque rubrique, regarde un match en 3D, sauvegarde et recharge en cours de saison, écrit un journal et une capture par écran,
    /// puis quitte avec le code 0 s'il n'a vu aucune erreur (1 sinon). Il ne change aucune règle du jeu : il ne fait que cliquer.
    /// </summary>
    public sealed partial class Autopilote : MonoBehaviour
    {
        public static string Dossier;
        enum Voie { Souris, Clavier, Manette }

        StreamWriter journal;
        int erreurs, nCap, tour, replis, replisSansFocus;
        readonly Dictionary<Voie, int> parVoie = new Dictionary<Voie, int> { [Voie.Souris] = 0, [Voie.Clavier] = 0, [Voie.Manette] = 0 };
        readonly HashSet<string> captures = new HashSet<string>(), ecarts = new HashSet<string>();
        Mouse souris; Keyboard clavier; Gamepad manette;
        float debut;

        Jeu J => Jeu.I;
        VisualElement Racine => J.GetComponent<UIDocument>().rootVisualElement;
        string Ecran => J.Courant?.GetType().Name ?? "?";

        void Start()
        {
            debut = Time.realtimeSinceStartup;
            Directory.CreateDirectory(Dossier);
            journal = new StreamWriter(Path.Combine(Dossier, "journal-" + (ProfilTesteur ?? Langue.Code) + ".txt"), false) { AutoFlush = true };
            Application.logMessageReceived += Message;
            // l'outil doit marcher même si la fenêtre n'a pas le focus (lancé depuis un terminal)
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            souris = InputSystem.AddDevice<Mouse>("AutopiloteSouris");
            clavier = InputSystem.AddDevice<Keyboard>("AutopiloteClavier");
            manette = InputSystem.AddDevice<Gamepad>("AutopiloteManette");
            // la vraie souris (et le vrai clavier, la vraie manette) du PC ne doivent pas se mêler aux appareils virtuels :
            // une souris réelle qui bouge déplace le pointeur d'UI Toolkit et le clic virtuel tombe à côté
            foreach (var d in InputSystem.devices.ToList())
                if ((d is Pointer || d is Keyboard || d is Gamepad) && d != souris && d != clavier && d != manette && d.enabled) { InputSystem.DisableDevice(d); coupes.Add(d); }
            Ecrire($"Autopilote · Kickdrive Manager {Application.version} · Unity {Application.unityVersion} · langue {Langue.Code} · {Screen.width}x{Screen.height} · {SystemInfo.graphicsDeviceName}");
            StartCoroutine(ProfilTesteur != null ? Testeur() : Saison());
        }

        readonly List<InputDevice> coupes = new List<InputDevice>();

        void OnDestroy()
        {
            Application.logMessageReceived -= Message;
            foreach (var d in coupes) if (d.added) InputSystem.EnableDevice(d);
        }

        void Message(string texte, string pile, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                erreurs++;
                Ecrire($"ERREUR ({type}) sur {Ecran} : {texte}\n    {pile?.Replace("\n", "\n    ")}");
                if (ProfilTesteur != null) Constat(Genre.Bug, $"erreur du jeu ({type}) : {Court(texte)}");
            }
            else if (type == LogType.Warning) Ecrire($"avertissement sur {Ecran} : {texte}");
        }

        void Ecrire(string s) => journal?.WriteLine($"[{Time.realtimeSinceStartup - debut,7:0.0}s] {s}");
        void Erreur(string s) { erreurs++; Ecrire("ERREUR " + s); }

        /// <summary>P24 : l'éditeur de monde depuis l'accueil (packs, copie du monde d'origine, listes, fiches), puis retour à l'accueil par Échap.</summary>
        IEnumerator Editeur()
        {
            var t = Boutons().FirstOrDefault(b => b.ClassListContains("tuile") && b.Query<Label>().ToList().Any(l => l.text == T("u.ed.tuile")));
            if (t == null) { Erreur("pas de tuile Éditeur de monde sur l'accueil"); yield break; }
            yield return Cliquer(t, "tuile Éditeur de monde", Voie.Manette);
            if (!(J.Courant is EditeurMonde)) { Erreur("la tuile n'ouvre pas l'éditeur de monde"); yield break; }
            EditeurMonde.Onglet = "packs"; J.Afficher(new EditeurMonde(), false); yield return Attendre(.4f);
            yield return Capturer("editeur-packs");
            yield return Cliquer(Bouton(T("u.ed.origine")), "copier le monde d'origine", Voie.Souris);
            yield return Cliquer(Bouton(T("u.ed.o.clubs")), "onglet Clubs", Voie.Clavier);
            yield return Capturer("editeur-clubs");
            yield return Cliquer(Boutons().FirstOrDefault(b => b.ClassListContains("gx-l")), "premier club", Voie.Manette);
            yield return Capturer("editeur-fiche-club");
            yield return Cliquer(Boutons().FirstOrDefault(b => b.ClassListContains("ed-pastille") && !b.ClassListContains("on")), "couleur du club", Voie.Manette);
            yield return Touche(Key.Escape); yield return Attendre(.3f);
            if (EditeurMonde.Onglet != "clubs") Erreur("Échap ne ramène pas de la fiche à la liste des clubs");
            yield return Cliquer(Bouton(T("u.ed.o.joueurs")), "onglet Joueurs", Voie.Souris);
            yield return Capturer("editeur-joueurs");
            yield return Cliquer(Boutons().FirstOrDefault(b => b.ClassListContains("gx-l")), "premier joueur", Voie.Clavier);
            yield return Capturer("editeur-fiche-joueur");
            var err = EditeurMonde.Pack?.Valider();
            if (err == null || err.Count > 0) Erreur("le monde d'origine copié en pack n'est pas valide : " + (err != null && err.Count > 0 ? err[0].Texte() : "aucun pack"));
            EditeurMonde.Pack = null;
            yield return Touche(Key.Escape); yield return Attendre(.3f);
            yield return Touche(Key.Escape); yield return Attendre(.5f);
            if (!(J.Courant is Accueil)) { Erreur("Échap ne ramène pas de l'éditeur de monde à l'accueil"); J.Afficher(new Accueil()); yield return Attendre(.5f); }
        }

        /* ---------- le parcours ---------- */
        IEnumerator Saison()
        {
            yield return Attendre(1.5f);
            yield return Capturer("accueil");
            yield return Editeur();
            // flèches : le focus doit bouger entre les tuiles
            var tuile = Boutons().FirstOrDefault(b => b.ClassListContains("big"));
            if (tuile != null) { tuile.Focus(); yield return null; yield return Touche(Key.RightArrow); yield return Attendre(.2f); var f = Focus(); Ecrire(f != null && f != tuile ? "flèche droite : le focus passe à une autre tuile" : ""); if (f == null || f == tuile) { if (Application.isFocused) Erreur("flèche droite : le focus ne bouge pas sur l'accueil"); else { replis++; replisSansFocus++; Ecrire("flèche droite sans effet sur l'accueil, fenêtre sans focus (limite de l'outil)"); } } }
            yield return DefisVisite();
            tuile = Boutons().FirstOrDefault(b => b.ClassListContains("big"));
            yield return Cliquer(tuile, "tuile Carrière", Voie.Souris);

            // création de carrière, 4 étapes
            yield return Capturer("creation-1");
            var champ = Racine.Query<TextField>().First();
            if (champ != null) yield return Saisir(champ, "Autopilote");
            var na = Boutons().FirstOrDefault(b => b.ClassListContains("seg-b") && !b.ClassListContains("on"));
            yield return Cliquer(na, "région NA", Voie.Souris);
            var eu = Boutons().FirstOrDefault(b => b.ClassListContains("seg-b") && !b.ClassListContains("on"));
            yield return Cliquer(eu, "région EU", Voie.Manette);
            yield return Cliquer(Go(), "Choisir un club", Voie.Clavier);
            yield return Capturer("creation-2");
            yield return Cliquer(Boutons().Where(b => b.ClassListContains("club")).Skip(2).FirstOrDefault(), "3e club", Voie.Souris);
            yield return Cliquer(Go(), "Rencontrer le président", Voie.Manette);
            yield return Capturer("creation-3");
            yield return Cliquer(Bouton(T("u.crea.btn.dur")), "demander une saison de plus", Voie.Souris);
            yield return Attendre(.8f);
            yield return Cliquer(Go(), "Accepter l'offre", Voie.Clavier);
            yield return Capturer("creation-4");
            yield return Cliquer(Go(), "Signer", Voie.Souris);
            yield return Attendre(1.6f);
            yield return Capturer("signature");
            yield return Cliquer(Go(), "Commencer la carrière", Voie.Manette);
            yield return Attendre(.8f);
            if (!J.CarriereEnCours) { Erreur("la carrière n'a pas commencé"); yield return Finir(); yield break; }
            int saison0 = J.C.S.Season;
            Ecrire($"carrière : {J.C.U().Name}, saison {saison0}, semaine {J.C.S.Week + 1}");
            yield return Capturer("bureau");
            yield return PremiersPas();

            // chaque rubrique de la Régie, avec ses sous-onglets
            yield return Rubriques();
            yield return MisesEnSceneVisite();

            // la saison entière
            bool matchVu = false, sauvegardeTestee = false, vestVu = false, rapportVu = false, confVue = false; int garde = 0, bilans = 0;
            while (J.CarriereEnCours && J.C.S.Season == saison0 && garde++ < 600)
            {
                if (!sauvegardeTestee && J.C.S.Week >= 10 && J.Courant is Bureau) { sauvegardeTestee = true; yield return SauvegardeChargement(); continue; }
                var e = J.Courant;
                if (e is SansClub)
                {
                    yield return Capturer("sans-club");
                    var signer = Boutons().FirstOrDefault(b => b.ClassListContains("go") && b.text.StartsWith(T("u.ch.signer", ("c", "")).Trim().Split(' ')[0]));
                    if (signer == null) { Ecrire("sans club et sans offre : fin du parcours"); break; }
                    yield return Cliquer(signer, "signer une offre", Voie.Souris);
                }
                else if (e is BilanSerie)
                {
                    bilans++;
                    yield return Capturer(bilans == 1 ? "bilan-serie" : null);
                    if (bilans == 1) yield return AnalyseVisite();
                    if (bilans % 2 == 0) { yield return Touche(Key.Escape); Ecrire("Échap : continuer après le bilan"); parVoie[Voie.Clavier]++; yield return Attendre(.4f); }
                    else yield return Cliquer(Go(), "Continuer (bilan de série)", Prochaine());
                }
                else if (e is MatchDirect)
                {
                    if (!matchVu) { matchVu = true; yield return MatchEnDirect(); }
                    else
                    {
                        var sim = Bouton(T("u.md.simserie")) ?? Bouton(T("u.md.simfin"));
                        if (sim != null) yield return Cliquer(sim, "Simuler la série", Prochaine());
                        else yield return Cliquer(Go(), "suite du match", Prochaine());
                    }
                }
                else if (e is Bureau)
                {
                    // P11 : le premier message de vestiaire qui attend une réponse est traité par la boîte de réception
                    if (!vestVu && J.C.S.Inbox.FirstOrDefault(VestiaireUi.Attend) is Kickdrive.Coeur.Carriere.Message mv) { vestVu = true; yield return MessageVestiaire(mv); continue; }
                    // P12 : la première conférence de presse en attente, par le bandeau du Bureau
                    if (!confVue && J.C.ConferenceEnAttente() != null) { confVue = true; yield return ConferenceVisite(); continue; }
                    if (J.C.UserMatch() != null)
                    {
                        if (!rapportVu) { rapportVu = true; yield return RapportVisite(); continue; }
                        if (!matchVu || garde % 3 == 0) yield return Cliquer(Bouton(T("u.md.jouer")), "Jouer le match", Prochaine());
                        else yield return Cliquer(Bouton(T("u.bur.simuler")), "Simuler la série", Prochaine());
                    }
                    else yield return Cliquer(Boutons().FirstOrDefault(b => b.ClassListContains("b-go")), "Continuer (semaine suivante)", Prochaine());
                }
                else yield return Cliquer(Onglet("home"), "onglet Bureau", Prochaine());
                if (garde % 10 == 0) Ecrire($"saison {J.C.S.Season}, semaine {J.C.S.Week + 1}, budget {J.C.S.Budget:0}, erreurs {erreurs}");
            }
            if (!matchVu) Erreur("aucun match regardé en direct pendant la saison");
            if (!sauvegardeTestee) Erreur("sauvegarde/chargement pas testé (semaine 10 jamais atteinte sur le Bureau)");
            if (J.CarriereEnCours && J.C.S.Season == saison0) Erreur($"la saison n'est pas finie après {garde} actions");
            else Ecrire($"saison {saison0} terminée : on est en saison {J.C.S.Season}, semaine {J.C.S.Week + 1}");

            if (!vestVu) Ecrire("aucun message de vestiaire à réponse pendant la saison (rien à tester)");
            if (!confVue) Ecrire("aucune conférence de presse pendant la saison (rien à tester)");
            // P14 : la cérémonie des trophées s'ouvre au passage à la nouvelle saison
            if (J.Courant is Ceremonie) yield return CeremonieVisite();
            else if (Ceremonie.AMontrer(J.C) != null) Erreur("la cérémonie des trophées ne s'est pas ouverte au début de la nouvelle saison");
            // P21 : la cérémonie du Hall of Fame suit, s'il y a des intronisés
            if (J.Courant is CeremonieHof) yield return CeremonieHofVisite();
            // bilan de fin de saison : messages du propriétaire, bilan dans Compétition
            if (!(J.Courant is Bureau)) yield return Cliquer(Onglet("home"), "onglet Bureau", Voie.Souris);
            yield return PremiersPasFin();
            if (Profil.W + Profil.Lo == 0) Erreur("profil : aucune série enregistrée après une saison"); else Ecrire($"profil : {Profil.W} V · {Profil.Lo} D, {Profil.Bp} buts");
            yield return Capturer("bureau-saison-2");
            yield return Cliquer(Onglet("msg"), "onglet Messages", Voie.Souris);
            yield return Capturer("fin-saison-messages");
            yield return Cliquer(Onglet("comp"), "onglet Compétition", Voie.Clavier);
            yield return Capturer("fin-saison-competition");
            yield return CircuitFinSaison();
            yield return PresseFinSaison();
            yield return Finir();
        }

        /// <summary>P22 : tuile Défis de l'accueil, liste des scénarios, fiche d'un scénario (manette), code faux refusé, puis Échap jusqu'à l'accueil.</summary>
        IEnumerator DefisVisite()
        {
            var td = Boutons().FirstOrDefault(b => b.ClassListContains("tuile") && b.Q<Label>(className: "tu-t")?.text == T("u.df.tuile"));
            if (td == null) { Erreur("pas de tuile Défis sur l'accueil"); yield break; }
            yield return Cliquer(td, "tuile Défis", Voie.Clavier);
            if (!(J.Courant is DefisEcran)) { Erreur("la tuile Défis n'ouvre pas l'écran des défis"); yield break; }
            yield return Capturer("defis-liste");
            if (Racine.Query(className: "df-carte").ToList().Count != Kickdrive.Coeur.Carriere.Carriere.SCENARIOS.Length) Erreur("défis : il faut 8 cartes de scénario");
            var champ = Racine.Query<TextField>().First();
            if (champ != null)
            {
                yield return Saisir(champ, "KD-2222-2222");
                yield return Cliquer(Bouton(T("u.df.code.btn")), "ouvrir un code faux", Voie.Souris);
                if (DefisEcran.Vue != "liste") Erreur("un code faux ouvre une fiche");
            }
            yield return Cliquer(Boutons().FirstOrDefault(b => b.ClassListContains("df-carte")), "fiche du 1er scénario", Voie.Manette);
            if (DefisEcran.Vue != "fiche") Erreur("la carte de scénario n'ouvre pas sa fiche");
            yield return Capturer("defis-fiche");
            yield return Touche(Key.Escape); yield return Attendre(.4f); parVoie[Voie.Clavier]++;
            if (!(J.Courant is DefisEcran) || DefisEcran.Vue != "liste") Erreur("Échap ne ramène pas de la fiche à la liste des défis");
            yield return Touche(Key.Escape); yield return Attendre(.4f); parVoie[Voie.Clavier]++;
            if (!(J.Courant is Accueil)) Erreur("Échap ne ramène pas des défis à l'accueil");
            else Ecrire("défis : liste, code faux refusé, fiche, retour à l'accueil");
        }

        /// <summary>Lot C : fiche d'un jeune de l'académie (puis Échap), agence de sponsors et fenêtre de négociation (un pas « + » à la manette, puis Échap).</summary>
        IEnumerator LotCVisite()
        {
            yield return LotCVisiteCorps();
            if (Fenetre.Ouverte) { yield return Touche(Key.Escape); yield return Attendre(.3f); parVoie[Voie.Clavier]++; }
            // retour au Bureau : les raccourcis Q/E qui suivent partent de Bureau › Régie
            yield return Cliquer(Onglet("home"), "onglet Bureau", Voie.Souris);
        }

        IEnumerator LotCVisiteCorps()
        {
            AcademieEcran.Vue = "effectif";
            yield return Cliquer(Onglet("acad"), "onglet " + T("onglet.acad"), Voie.Souris);
            if (!(J.Courant is AcademieEcran)) { Erreur("l'onglet Académie ne s'ouvre pas"); yield break; }
            var fiche = Bouton(T("u.ac.fiche"));
            if (fiche == null) { AcademieEcran.Vue = "detection"; yield return Cliquer(Boutons().FirstOrDefault(b => b.ClassListContains("seg-b") && b.text.StartsWith(T("u.ac.v.detection"))), "Académie · détection", Voie.Clavier); fiche = Bouton(T("u.ac.voir")); }
            if (fiche != null)
            {
                yield return Cliquer(fiche, "fiche d'un jeune ou d'un prospect", Voie.Manette);
                if (!Fenetre.Ouverte) Erreur("la fiche de l'académie ne s'ouvre pas");
                yield return Capturer("academie-fiche");
                yield return Touche(Key.Escape); yield return Attendre(.3f); parVoie[Voie.Clavier]++;
                if (Fenetre.Ouverte) Erreur("Échap ne ferme pas la fiche de l'académie");
            }
            else Ecrire("académie : ni jeune ni prospect à ouvrir (rien à tester)");
            CommercialEcran.Vue = "sponsors";
            yield return Cliquer(Onglet("com"), "onglet " + T("onglet.com"), Voie.Souris);
            if (!(J.Courant is CommercialEcran)) { Erreur("l'onglet Commercial ne s'ouvre pas"); yield break; }
            var ch = Boutons().FirstOrDefault(b => b.ClassListContains("lc-chercher") && b.enabledSelf);
            if (ch != null) yield return Cliquer(ch, "chercher des sponsors", Voie.Clavier);
            var neg = Bouton(T("u.com.negocier"));
            if (neg == null) { Ecrire("commercial : aucune offre de sponsor à négocier"); yield break; }
            yield return Cliquer(neg, "négocier un sponsor", Voie.Souris);
            if (!Fenetre.Ouverte) { Erreur("la fenêtre de négociation du sponsor ne s'ouvre pas"); yield break; }
            yield return Capturer("commercial-nego");
            var plus = Boutons().FirstOrDefault(b => b.ClassListContains("lc-pas") && b.text == "+" && DansFenetre(b));
            yield return Cliquer(plus, "négociation · fixe +", Voie.Manette);
            if (!Fenetre.Ouverte) Erreur("le pas « + » a fermé la négociation");
            yield return Touche(Key.Escape); yield return Attendre(.3f); parVoie[Voie.Clavier]++;
            if (Fenetre.Ouverte) Erreur("Échap ne ferme pas la négociation du sponsor");
        }

        /// <summary>P21 : la cérémonie du Hall of Fame (après celle des trophées) : un intronisé de plus, puis B.</summary>
        IEnumerator CeremonieHofVisite()
        {
            var ce = (CeremonieHof)J.Courant; int n = ce.Nombre;
            yield return Attendre(.8f);
            yield return Capturer("ceremonie-hof");
            if (n > 1) { yield return Cliquer(Go(), "Hall of Fame · suivant", Voie.Clavier); if (!(J.Courant is CeremonieHof c2) || c2.Etape != 1) Erreur("« Suivant » ne passe pas à l'intronisé suivant"); }
            yield return BoutonManette(GamepadButton.East); yield return Attendre(.6f); parVoie[Voie.Manette]++;
            if (J.Courant is CeremonieHof) Erreur("B ne passe pas la cérémonie du Hall of Fame");
            else if (J.C.CeremonieHallOfFame() != null) Erreur("cérémonie du Hall of Fame passée mais pas marquée comme vue");
            else Ecrire($"cérémonie du Hall of Fame : {n} étape(s), B l'a passée → {Ecran}");
        }

        /// <summary>P26 : chaque mise en scène (signature, titre, promotion, licenciement, record) par-dessus le Bureau : capture, puis A continue
        /// (une seule fenêtre ouverte à la fois, la suivante arrive), et B ferme la dernière.</summary>
        IEnumerator MisesEnSceneVisite()
        {
            if (!(J.Courant is Bureau)) { J.Afficher(new Bureau()); yield return Attendre(.4f); }
            foreach (var g in MiseEnScene.GENRES) MiseEnScene.Montrer(MiseEnScene.Exemple(J.C, g));
            for (int k = 0; k < MiseEnScene.GENRES.Length; k++)
            {
                var m = MiseEnScene.Courant;
                if (m == null || !Fenetre.Ouverte) { Erreur($"mise en scène {k + 1} : la fenêtre ne s'est pas ouverte"); yield break; }
                yield return Attendre(.5f);
                yield return Capturer("moment-" + m.Genre);
                if (k < MiseEnScene.GENRES.Length - 1)
                {
                    yield return Cliquer(Go(), "mise en scène · suivant", k % 2 == 0 ? Voie.Manette : Voie.Clavier);
                    if (MiseEnScene.Courant == m) Erreur("« Suivant » ne passe pas à la mise en scène suivante");
                }
            }
            yield return BoutonManette(GamepadButton.East); yield return Attendre(.4f); parVoie[Voie.Manette]++;
            if (Fenetre.Ouverte) Erreur("B ne ferme pas la mise en scène");
            else Ecrire($"mises en scène : {MiseEnScene.GENRES.Length} genres vus, B a fermé la dernière → {Ecran}");
        }

        /// <summary>P17 : l'onglet Analyse du bilan de série (série entière puis une manche), puis retour au résumé.</summary>
        IEnumerator AnalyseVisite()
        {
            yield return Cliquer(Bouton(T("u.an.onglet.analyse")), "onglet Analyse du bilan", Voie.Manette);
            if (Racine.Query(className: "an-carte").ToList().Count == 0) Erreur("analyse : aucune carte de chaleur dessinée");
            yield return Capturer("bilan-analyse");
            var m1 = Bouton(T("u.pq.manche", ("n", 1)));
            yield return Cliquer(m1, "analyse de la manche 1", Voie.Clavier);
            yield return Capturer("bilan-analyse-manche");
            yield return Cliquer(Bouton(T("u.an.onglet.resume")), "onglet Pourquoi du bilan", Voie.Souris);
        }

        /// <summary>P17 : le rapport sur l'adversaire depuis le Bureau, la recommandation appliquée, puis retour (Échap).</summary>
        IEnumerator RapportVisite()
        {
            yield return Cliquer(Bouton(T("u.ra.bouton")), "Rapport sur l'adversaire", Voie.Souris);
            if (!(J.Courant is RapportAdversaire)) { Erreur("le rapport sur l'adversaire ne s'est pas ouvert"); yield break; }
            yield return Capturer("rapport-adversaire");
            var ap = Bouton(T("u.ra.appliquer"));
            if (ap != null) yield return Cliquer(ap, "Appliquer la recommandation", Voie.Manette);
            yield return Touche(Key.Escape); parVoie[Voie.Clavier]++; yield return Attendre(.4f);
            if (!(J.Courant is Bureau)) Erreur("Échap ne ramène pas du rapport au Bureau");
        }

        IEnumerator Rubriques()
        {
            var noms = new[] { ("squad", "garage"), ("tac", "tactique"), ("train", "entrainement"), ("staff", "staff"), ("rec", "recrutement"), ("comp", "competition"), ("fin", "finances"), ("msg", "messages"), ("flux", "flux"),
                ("acad", "academie"), ("carr", "carriere"), ("com", "commercial"), ("hist", "histoire"), ("home", "bureau-retour") };
            foreach (var (cle, nom) in noms)
            {
                yield return Cliquer(Onglet(cle), "onglet " + T("onglet." + cle), Prochaine());
                if (Regie.Actif != cle) Erreur($"l'onglet {cle} n'est pas ouvert (Régie : {Regie.Actif})");
                yield return Capturer(nom);
                if (cle == "squad" || cle == "rec" || cle == "comp" || cle == "flux" || cle == "acad" || cle == "carr" || cle == "com" || cle == "hist") yield return SousOnglets(nom);
            }
            yield return Club();
            yield return Fiches();
            yield return MercatoVisite();
            yield return ProfilVisite();
            yield return GarageVues();
            yield return LotCVisite();
            // raccourcis de la Régie depuis Bureau › Régie : E puis Q (sous-onglets), 2 puis 1 (rubriques, clavier), RB puis LB (rubriques, manette)
            yield return Touche(Key.E); yield return Attendre(.4f);
            if (Regie.Actif != "msg") Erreur($"E n'ouvre pas le sous-onglet suivant (Régie : {Regie.Actif})"); else Ecrire("E : sous-onglet suivant (Messages)");
            yield return Touche(Key.Q); yield return Attendre(.4f);
            if (Regie.Actif != "home") Erreur($"Q n'ouvre pas le sous-onglet précédent (Régie : {Regie.Actif})"); else Ecrire("Q : sous-onglet précédent (Régie)");
            yield return Touche(Key.Digit2); yield return Attendre(.4f);
            if (Regie.RubDe(Regie.Actif) != 1) Erreur($"2 n'ouvre pas la rubrique Équipe (Régie : {Regie.Actif})"); else Ecrire("2 : rubrique Équipe");
            yield return Touche(Key.Digit1); yield return Attendre(.4f);
            if (Regie.Actif != "home") Erreur($"1 ne ramène pas à la rubrique Bureau (Régie : {Regie.Actif})");
            yield return BoutonManette(GamepadButton.RightShoulder); yield return Attendre(.4f);
            if (Regie.RubDe(Regie.Actif) != 1) Erreur($"RB n'ouvre pas la rubrique suivante (Régie : {Regie.Actif})"); else Ecrire("RB : rubrique suivante (Équipe)");
            // RT : le sous-onglet qui suit le dernier vu d'Équipe (en boucle : après Académie, on revient au Garage)
            var ssEq = Regie.RUBS[1].ss; int iRt = Array.IndexOf(ssEq, Regie.Actif);
            string attenduRt = iRt >= 0 ? ssEq[(iRt + 1) % ssEq.Length] : null;
            yield return BoutonManette(GamepadButton.RightTrigger); yield return Attendre(.4f);
            if (attenduRt == null || Regie.Actif != attenduRt) Erreur($"RT n'ouvre pas le sous-onglet suivant d'Équipe (Régie : {Regie.Actif}, attendu : {attenduRt})"); else Ecrire("RT : sous-onglet suivant (" + Regie.Actif + ")");
            yield return BoutonManette(GamepadButton.LeftShoulder); yield return Attendre(.4f);
            if (Regie.Actif != "home") Erreur($"LB ne ramène pas à la rubrique Bureau (Régie : {Regie.Actif})");
            parVoie[Voie.Clavier] += 4; parVoie[Voie.Manette] += 3;
            // Réglages par Start (manette), ses trois onglets, puis retour par B
            yield return BoutonManette(GamepadButton.Start); yield return Attendre(.5f);
            if (!(J.Courant is Reglages)) Erreur("Start n'ouvre pas les réglages");
            else
            {
                Ecrire("Start : réglages ouverts");
                yield return Capturer("reglages-sauvegarde");
                foreach (var (o, n) in new[] { (T("opt.affichage"), "reglages-affichage"), (T("opt.credits"), "reglages-credits"), (T("u.sv.titre"), null) })
                {
                    yield return Cliquer(Boutons().FirstOrDefault(b => b.ClassListContains("seg-b") && b.text == o), "réglages · " + o, Prochaine());
                    if (n != null) yield return Capturer(n);
                }
                yield return BoutonManette(GamepadButton.East); yield return Attendre(.5f);
                if (J.Courant is Reglages) Erreur("B ne ferme pas les réglages"); else Ecrire("B : réglages fermés");
            }
            if (!(J.Courant is Bureau)) yield return Cliquer(Onglet("home"), "onglet Bureau", Voie.Souris);
        }

        /// <summary>
        /// Rubrique Club (#371) : sous-onglet Installations et ses trois vues. Achat d'un matériel par la fenêtre de confirmation
        /// (Échap la ferme sans acheter, puis on confirme), choix d'un lieu sur la carte.
        /// </summary>
        IEnumerator Club()
        {
            yield return Cliquer(Onglet("fin"), "onglet " + T("onglet.fin"), Voie.Souris);
            yield return Cliquer(SousClub("inst"), "Club · " + T("onglet.inst"), Voie.Manette);
            if (!(J.Courant is Installations)) { Erreur("Installations ne s'ouvre pas"); yield break; }
            yield return Capturer("installations");
            yield return Cliquer(Boutons().FirstOrDefault(b => b.ClassListContains("seg-b") && b.text == T("ins.v.mat")), "Installations · " + T("ins.v.mat"), Voie.Clavier);
            yield return Capturer("installations-materiel");
            double avant = J.C.S.Budget ?? 0;
            var achat = Boutons().FirstOrDefault(b => b.ClassListContains("in-buy") && !b.ClassListContains("off"));
            yield return Cliquer(achat, "Acheter (matériel)", Voie.Manette);
            if (!Fenetre.Ouverte) Erreur("la fenêtre de confirmation d'achat ne s'ouvre pas");
            yield return Capturer("installations-confirmer");
            yield return Touche(Key.Escape); yield return Attendre(.3f); parVoie[Voie.Clavier]++;
            if (Fenetre.Ouverte || !(J.Courant is Installations)) Erreur("Échap ne ferme pas la fenêtre de confirmation"); else Ecrire("Échap : fenêtre fermée, rien acheté");
            if ((J.C.S.Budget ?? 0) != avant) Erreur("Échap a quand même acheté le matériel");
            yield return Cliquer(Boutons().FirstOrDefault(b => b.ClassListContains("in-buy") && !b.ClassListContains("off")), "Acheter (matériel)", Voie.Souris);
            yield return Cliquer(Boutons().FirstOrDefault(b => b.ClassListContains("in-buy") && DansFenetre(b)), "Confirmer l'achat", Voie.Clavier);
            if ((J.C.S.Budget ?? 0) >= avant || J.C.CampBonus() <= 0) Erreur("l'achat du matériel n'a rien changé"); else Ecrire($"matériel acheté : budget {avant:0} → {J.C.S.Budget:0}, progression +{J.C.CampProg()} %");
            yield return Cliquer(Boutons().FirstOrDefault(b => b.ClassListContains("in-f") && b.text == T("u.mat.equipes")), "filtre Équipés", Voie.Souris);
            yield return Capturer("installations-equipes");
            yield return Cliquer(Boutons().FirstOrDefault(b => b.ClassListContains("seg-b") && b.text == T("ins.v.lieux")), "Installations · " + T("ins.v.lieux"), Voie.Souris);
            yield return Capturer("installations-lieux");
            yield return Cliquer(Boutons().FirstOrDefault(b => b.ClassListContains("bk-l") && !b.ClassListContains("sel")), "un autre lieu sur la carte", Voie.Manette);
            yield return Capturer("installations-lieu");
            yield return Cliquer(Boutons().FirstOrDefault(b => b.ClassListContains("seg-b") && b.text == T("ins.v.bat")), "Installations · " + T("ins.v.bat"), Voie.Clavier);
            yield return BoutiqueConcession();
            yield return Cliquer(SousClub("fin"), "Club · " + T("onglet.fin"), Voie.Souris);
            if (!(J.Courant is Finances)) Erreur("le sous-onglet Finances ne ramène pas aux finances");
            yield return Cliquer(Onglet("home"), "onglet Bureau", Voie.Souris);
        }

        /// <summary>Premiers pas du Bureau (#371) : « Ouvrir » de l'étape 1 mène au Garage et la coche ; la carte compte 1/5.</summary>
        IEnumerator PremiersPas()
        {
            if (!Bureau.GuideVisible(J.C)) { Erreur("la carte Premiers pas n'est pas sur le Bureau d'une nouvelle carrière"); yield break; }
            yield return Cliquer(Boutons().FirstOrDefault(b => b.ClassListContains("b-etape-b")), "Premiers pas · " + T("bur.ouvrir") + " (" + T("bur.guide.squad") + ")", Voie.Manette);
            if (!(J.Courant is Garage)) Erreur("« Ouvrir » de l'étape Effectif n'ouvre pas le Garage");
            yield return Cliquer(Onglet("home"), "onglet Bureau", Voie.Souris);
            if (!Bureau.GuideFait(J.C, "squad") || Bureau.GuideFait(J.C, "tac")) Erreur("l'étape Effectif n'est pas cochée (ou une autre l'est à tort)");
            else Ecrire("Premiers pas : Effectif coché, 1/5");
            yield return Capturer("bureau-premiers-pas");
        }

        /// <summary>Fin de saison : les cinq étapes sont cochées (dont le premier match), « Fermer » retire la carte.</summary>
        IEnumerator PremiersPasFin()
        {
            var manque = Bureau.GUIDE.Where(k => !Bureau.GuideFait(J.C, k)).ToList();
            if (manque.Count > 0) { Erreur("Premiers pas : étapes pas cochées après une saison : " + string.Join(", ", manque)); yield break; }
            yield return Capturer("bureau-premiers-pas-fini");
            yield return Cliquer(Boutons().FirstOrDefault(b => b.ClassListContains("b-guide-off")), "Premiers pas · " + T("bur.fermer"), Voie.Clavier);
            if (Bureau.GuideVisible(J.C) || Racine.Q(className: "b-guide") != null) Erreur("« Fermer » ne retire pas la carte Premiers pas"); else Ecrire("Premiers pas : 5/5, carte fermée");
        }

        /// <summary>
        /// Garage (#371) : vue Liste (un clic ouvre la fiche, Échap la ferme), retour aux Cartes, puis un remplaçant glissé à la souris
        /// sur un titulaire prend sa place ; on le remet par le bouton « Entrer à la place de » (clavier), l'autre façon de faire.
        /// Avec trois joueurs seulement, on fait d'abord signer l'agent libre le moins cher (règles du cœur), noté dans le journal.
        /// </summary>
        IEnumerator GarageVues()
        {
            yield return Cliquer(Onglet("squad"), "onglet " + T("onglet.squad"), Voie.Souris);
            yield return Cliquer(Boutons().FirstOrDefault(b => b.parent != null && b.parent.ClassListContains("gx-vue") && b.text == T("gar.liste")), "Garage · " + T("gar.liste"), Voie.Clavier);
            if (Garage.Vue != "list" || Racine.Q(className: "gx-tab") == null) Erreur("la vue Liste du Garage ne s'affiche pas");
            yield return Capturer("garage-liste");
            yield return Cliquer(Boutons().FirstOrDefault(b => b.ClassListContains("gx-trb")), "Garage · ligne du tableau", Voie.Souris);
            if (!Fenetre.Ouverte) Erreur("un clic sur une ligne de la liste n'ouvre pas la fiche"); else { yield return Touche(Key.Escape); yield return Attendre(.3f); parVoie[Voie.Clavier]++; }
            yield return Cliquer(Boutons().FirstOrDefault(b => b.parent != null && b.parent.ClassListContains("gx-vue") && b.text == T("gar.cartes")), "Garage · " + T("gar.cartes"), Voie.Manette);
            var u = J.C.U();
            if (u.Roster.Count <= u.Starters.Count)
            {
                var r = Garage.SignerRemplacant(J.C);
                if (r == null) { Erreur("pas de remplaçant à signer pour tester le glisser-déposer"); yield break; }
                Ecrire($"préparation : {r.Nom} signé comme remplaçant (agent libre le moins cher)");
                J.Sauver(); J.Afficher(new Garage(), false); yield return Attendre(.4f);
            }
            var banc = Racine.Query<Button>(className: "gx-drag").First();
            var tit = Racine.Query<Button>(className: "gx-drop").ToList().LastOrDefault();
            if (banc == null || tit == null) { Erreur("le Garage n'a pas de ligne de remplaçant ou de titulaire à glisser"); yield break; }
            string b0 = (string)banc.userData, t0 = (string)tit.userData;
            yield return Glisser(banc, tit);
            if ((!u.Starters.Contains(b0) || u.Starters.Contains(t0)) && !Application.isFocused)
            {
                // sans focus, UI Toolkit ignore la souris virtuelle : même échange que le lâcher (SwapIn), compté comme repli de l'outil
                replis++; replisSansFocus++;
                Ecrire("glisser-déposer sans effet, fenêtre sans focus (limite de l'outil) : repli par l'échange du Garage");
                Garage.SwapIn(J.C, u, b0, t0); yield return Attendre(.3f);
            }
            if (!u.Starters.Contains(b0) || u.Starters.Contains(t0)) Erreur("le glisser-déposer n'a pas fait entrer le remplaçant");
            else { Ecrire($"glisser-déposer : {J.C.Pl(b0).Nom} entre à la place de {J.C.Pl(t0).Nom}"); parVoie[Voie.Souris]++; }
            yield return Capturer("garage-glisser");
            // l'autre façon : choisir le joueur sorti, puis « Entrer à la place de » au clavier
            Garage.Sel = t0; J.Afficher(new Garage(), false); yield return Attendre(.3f);
            yield return Cliquer(Boutons().FirstOrDefault(b => b.parent?.parent != null && b.parent.parent.ClassListContains("gx-swap") && b.text.StartsWith(J.C.Pl(b0).Nom)), "Garage · " + T("gar.entrer") + " " + J.C.Pl(b0).Nom, Voie.Clavier);
            if (!u.Starters.Contains(t0)) Erreur("« Entrer à la place de » au clavier ne remet pas le titulaire"); else Ecrire("clavier : titulaire remis à sa place");
            yield return Cliquer(Onglet("home"), "onglet Bureau", Voie.Souris);
        }

        /// <summary>Glisse un élément sur un autre à la souris virtuelle : appui, déplacement en plusieurs pas, lâcher.</summary>
        IEnumerator Glisser(VisualElement de, VisualElement vers)
        {
            Vector2 a = VersEcran(de.worldBound.center), b = VersEcran(vers.worldBound.center);
            var L = UnityEngine.InputSystem.LowLevel.MouseButton.Left;
            InputSystem.QueueStateEvent(souris, new MouseState { position = a }); yield return null;
            InputSystem.QueueStateEvent(souris, new MouseState { position = a }.WithButton(L, true)); yield return null; yield return null;
            for (int i = 1; i <= 12; i++) { InputSystem.QueueStateEvent(souris, new MouseState { position = Vector2.Lerp(a, b, i / 12f) }.WithButton(L, true)); yield return null; }
            yield return Attendre(.2f);
            InputSystem.QueueStateEvent(souris, new MouseState { position = b }.WithButton(L, false)); yield return null; yield return null;
            yield return Attendre(.4f);
        }

        /// <summary>
        /// Profil (#371) : ouvert par le bouton de l'en-tête ; choisir un logo, prendre l'écusson d'un autre club (l'en-tête le montre),
        /// revenir à l'écusson d'origine, puis Échap ferme. Le profil de l'ordinateur n'est pas écrit pendant l'autopilote.
        /// </summary>
        IEnumerator ProfilVisite()
        {
            yield return Cliquer(Boutons().FirstOrDefault(b => b.ClassListContains("pf-entete")), "en-tête · " + T("acc.profil"), Voie.Souris);
            if (!Fenetre.Ouverte) { Erreur("le profil ne s'ouvre pas"); yield break; }
            yield return Capturer("profil");
            yield return Cliquer(Boutons().Where(b => b.ClassListContains("pf-b") && DansFenetre(b)).ElementAtOrDefault(3), "Profil · logo " + T("u.logo.3"), Voie.Clavier);
            if (Profil.Logo != 3) Erreur("le choix du logo ne change pas le profil");
            var ecus = Boutons().Where(b => b.ClassListContains("pf-b") && DansFenetre(b)).Skip(Profil.NbLogos).ToList();
            yield return Cliquer(ecus.ElementAtOrDefault(1), "Profil · écusson d'un autre club", Voie.Manette);
            if (!(J.C.S.Autres.Get("ck") is Kickdrive.Coeur.Commun.JsonTexte)) Erreur("le choix de l'écusson n'est pas gardé dans la partie"); else Ecrire("Profil : logo et écusson choisis");
            yield return Capturer("profil-choix");
            yield return Cliquer(Boutons().Where(b => b.ClassListContains("pf-b") && DansFenetre(b)).Skip(Profil.NbLogos).FirstOrDefault(), "Profil · " + T("u.pf.origine"), Voie.Souris);
            if (J.C.S.Autres.A("ck")) Erreur("« D'origine » ne remet pas l'écusson du club");
            yield return Touche(Key.Escape); yield return Attendre(.3f); parVoie[Voie.Clavier]++;
            if (Fenetre.Ouverte) Erreur("Échap ne ferme pas le profil"); else Ecrire("Échap : profil fermé");
        }

        /// <summary>
        /// Fiche joueur complète (#371) : ouverte depuis le Garage (un de nos joueurs, fermée par Échap) puis depuis le Recrutement
        /// (un joueur d'un autre club : Observer l'ajoute aux suivis et la fiche reste ouverte, un second clic le retire, B la ferme).
        /// </summary>
        IEnumerator Fiches()
        {
            Button Fiche() => Boutons().FirstOrDefault(b => b.text == T("gar.fiche") && !DansFenetre(b));
            yield return Cliquer(Onglet("squad"), "onglet " + T("onglet.squad"), Voie.Souris);
            yield return Cliquer(Fiche(), "Garage · " + T("gar.fiche"), Voie.Souris);
            if (!Fenetre.Ouverte || FicheJoueur.Id != Garage.Sel) Erreur("la fiche complète du Garage ne s'ouvre pas sur le joueur choisi");
            yield return Capturer("fiche-mien");
            yield return Convocation();
            yield return Touche(Key.Escape); yield return Attendre(.3f); parVoie[Voie.Clavier]++;
            if (Fenetre.Ouverte || !(J.Courant is Garage)) Erreur("Échap ne ferme pas la fiche"); else Ecrire("Échap : fiche fermée");
            yield return Cliquer(Onglet("rec"), "onglet " + T("onglet.rec"), Voie.Clavier);
            yield return Cliquer(Fiche(), "Recrutement · " + T("gar.fiche"), Voie.Manette);
            string id = FicheJoueur.Id;
            if (!Fenetre.Ouverte || id == null || J.C.Pl(id)?.Team == J.C.S.User) { Erreur("la fiche complète du Recrutement ne s'ouvre pas"); yield break; }
            yield return Capturer("fiche-autre");
            bool suivi = J.C.S.Watch.Contains(id);
            yield return Cliquer(Boutons().FirstOrDefault(b => DansFenetre(b) && b.text == T(suivi ? "fen.observer.non" : "fen.observer")), "Fiche · " + T("fen.observer"), Voie.Clavier);
            if (J.C.S.Watch.Contains(id) == suivi || !Fenetre.Ouverte) Erreur("Observer ne change pas le suivi, ou ferme la fiche"); else Ecrire("Observer : suivi changé, fiche toujours ouverte");
            yield return Cliquer(Boutons().FirstOrDefault(b => DansFenetre(b) && b.text == T(suivi ? "fen.observer" : "fen.observer.non")), "Fiche · " + T("fen.observer.non"), Voie.Souris);
            if (J.C.S.Watch.Contains(id) != suivi) Erreur("le second clic sur Observer ne remet pas le suivi");
            yield return BoutonManette(GamepadButton.East); yield return Attendre(.4f); parVoie[Voie.Manette]++;
            if (Fenetre.Ouverte || !(J.Courant is Recrutement)) Erreur("B ne ferme pas la fiche"); else Ecrire("B : fiche fermée");
            yield return Cliquer(Onglet("home"), "onglet Bureau", Voie.Souris);
        }

        /// <summary>
        /// Club › Boutique (choisir une livrée ; sans crédits ni 50 k€ en début de carrière, les deux boutons d'achat restent grisés)
        /// et Concession (choisir une voiture, l'acheter pour un joueur : budget débité, le joueur prend le volant).
        /// </summary>
        IEnumerator BoutiqueConcession()
        {
            yield return Cliquer(SousClub("shop"), "Club · " + T("onglet.shop"), Voie.Manette);
            if (!(J.Courant is Boutique)) { Erreur("la Boutique ne s'ouvre pas"); yield break; }
            yield return Capturer("boutique");
            var autre = Boutons().FirstOrDefault(b => b.ClassListContains("sk-l") && !b.ClassListContains("on"));
            yield return Cliquer(autre, "Boutique · une autre livrée", Voie.Clavier);
            var eur = Boutons().FirstOrDefault(b => b.ClassListContains("sk-eur"));
            if (eur == null) Erreur("la vitrine n'a pas de bouton d'achat");
            else if (eur.enabledSelf != (J.C.S.Budget >= Kickdrive.Coeur.Carriere.Carriere.SKEUR)) Erreur("le bouton d'achat en euros ne suit pas le budget");
            else Ecrire($"Boutique : livrée {Boutique.Sel} choisie, achat {(eur.enabledSelf ? "possible" : "grisé (budget < 50 k€)")}");
            yield return Capturer("boutique-livree");
            yield return Cliquer(SousClub("dealer"), "Club · " + T("onglet.dealer"), Voie.Souris);
            if (!(J.Courant is Concession)) { Erreur("la Concession ne s'ouvre pas"); yield break; }
            yield return Capturer("concession");
            yield return Cliquer(Boutons().FirstOrDefault(b => b.ClassListContains("vh-l") && !b.ClassListContains("on")), "Concession · une autre voiture", Voie.Manette);
            int vi = Concession.Sel; double avant = J.C.S.Budget ?? 0;
            var p = J.C.U().Roster.Select(J.C.Pl).FirstOrDefault(x => x.Vg == null || !x.Vg.Contains(vi));
            yield return Cliquer(Boutons().FirstOrDefault(b => b.ClassListContains("vh-b") && b.enabledSelf), "Concession · acheter " + Kickdrive.Coeur.Carriere.Carriere.VEH[vi].N, Voie.Clavier);
            if (p == null || p.Vh != vi || (J.C.S.Budget ?? 0) != avant - Kickdrive.Coeur.Carriere.Carriere.VEH[vi].Prix) Erreur("l'achat d'une voiture n'a pas débité le budget ou le joueur n'a pas pris le volant");
            else Ecrire($"Concession : {Kickdrive.Coeur.Carriere.Carriere.VEH[vi].N} achetée pour {p.Nom}, budget {avant:0} → {J.C.S.Budget:0}");
            yield return Capturer("concession-achat");
        }

        /// <summary>
        /// P11 : « Convoquer » depuis la fiche, un sujet choisi au clavier, la réponse du joueur en bulle ; les sujets ne sont plus affichés
        /// (une convocation toutes les deux semaines) et « Retour à la fiche » rouvre la fiche.
        /// </summary>
        IEnumerator Convocation()
        {
            string pid = FicheJoueur.Id;
            yield return Cliquer(Boutons().FirstOrDefault(b => DansFenetre(b) && b.ClassListContains("vs-convoquer")), "Fiche · " + T("p11.convoquer"), Voie.Manette);
            if (!Fenetre.Ouverte || Racine.Q(className: "vs-sujets") == null) { Erreur("la fenêtre de convocation ne s'ouvre pas"); yield break; }
            yield return Capturer("convocation");
            int avant = J.C.Rel(pid).Souv.Count;
            yield return Cliquer(Boutons().FirstOrDefault(b => DansFenetre(b) && b.ClassListContains("vs-sujet") && b.enabledInHierarchy), "Convocation · premier sujet", Voie.Clavier);
            yield return Attendre(.5f);
            if (Racine.Q(className: "vs-rep") == null || J.C.Rel(pid).Souv.Count == avant) Erreur("la convocation n'a pas donné de réponse du joueur");
            else Ecrire($"convocation : réponse du joueur, ton « {J.C.Rel(pid).Souv[0].Ton} »");
            yield return Capturer("convocation-reponse");
            if (Racine.Q(className: "vs-sujets") != null) Erreur("les sujets restent affichés sous la réponse du joueur");
            yield return Cliquer(Boutons().FirstOrDefault(b => DansFenetre(b) && b.text != null && b.text.StartsWith("← ")), "Convocation · " + T("u.p11.conv.fiche"), Voie.Souris);
            if (!Fenetre.Ouverte || FicheJoueur.Id != pid) Erreur("« Retour à la fiche » ne rouvre pas la fiche");
        }

        /// <summary>P11 : un message de vestiaire (Bureau › À traiter, puis Messages), une réponse choisie, la réaction du joueur en bulle.</summary>
        IEnumerator MessageVestiaire(Kickdrive.Coeur.Carriere.Message m)
        {
            yield return Capturer("bureau-vestiaire");
            Messages.Sel = m.Id; Messages.Filtre = "tous";
            yield return Cliquer(Onglet("msg"), "onglet " + T("onglet.msg"), Voie.Souris);
            if (Messages.Sel != m.Id) Erreur("le message de vestiaire n'est pas ouvert dans la boîte");
            yield return Capturer("message-vestiaire");
            yield return Cliquer(Boutons().FirstOrDefault(b => b.ClassListContains("vs-choix-b")), "Messages · réponse au vestiaire", Prochaine());
            yield return Attendre(.5f);
            if (m.Act.Done != true || Racine.Q(className: "vs-rep") == null) Erreur("la réponse au message de vestiaire ne donne pas de réaction");
            else Ecrire("message de vestiaire : réponse donnée, réaction du joueur affichée");
            yield return Capturer("message-vestiaire-reponse");
            yield return Cliquer(Onglet("home"), "onglet Bureau", Voie.Souris);
        }

        /// <summary>P14 : cérémonie des trophées au début de la saison 2 : A, Entrée, puis B la saute (et la marque vue).</summary>
        IEnumerator CeremonieVisite()
        {
            var ce = (Ceremonie)J.Courant; int n = ce.Nombre;
            yield return Attendre(.8f);
            yield return Capturer("ceremonie-1");
            var voies = new[] { Voie.Manette, Voie.Clavier };
            for (int k = 0; k < 2 && J.Courant is Ceremonie c && c.Etape < n - 1; k++)
            {
                int avant = c.Etape;
                yield return Cliquer(Go(), "Cérémonie · trophée suivant", voies[k]);
                if (!(J.Courant is Ceremonie c2) || c2.Etape != avant + 1) Erreur("« Suivant » ne révèle pas le trophée suivant");
                yield return Attendre(.6f);
                yield return Capturer("ceremonie-" + (k + 2));
            }
            yield return CarteSaisonVisite();
            yield return BoutonManette(GamepadButton.East); yield return Attendre(.6f); parVoie[Voie.Manette]++;
            if (J.Courant is Ceremonie) Erreur("B ne passe pas la cérémonie");
            else if (Ceremonie.AMontrer(J.C) != null) Erreur("cérémonie passée mais pas marquée comme vue");
            else Ecrire($"cérémonie : {n} trophées, B l'a passée → {Ecran}");
        }

        /// <summary>P23 : depuis la cérémonie, la carte de fin de saison : aperçu, enregistrement du PNG (dossier de l'autopilote), B revient.</summary>
        IEnumerator CarteSaisonVisite()
        {
            var bc = Boutons().FirstOrDefault(x => x.text == T("partage.carte.bouton"));
            if (bc == null) { Erreur("cérémonie : pas de bouton « " + T("partage.carte.bouton") + " »"); yield break; }
            yield return Cliquer(bc, "Cérémonie · " + T("partage.carte.bouton"), Voie.Clavier);
            if (!(J.Courant is CarteSaisonUi)) { Erreur("la carte de fin de saison ne s'ouvre pas"); yield break; }
            yield return Attendre(.6f);
            yield return Capturer("carte-saison");
            string avant = Partage.DernierFichier;
            yield return Cliquer(Go(), "Carte · " + T("partage.carte.enregistrer", ("f", "")), Voie.Manette);
            for (int g = 0; g < 100 && (CarteSaisonUi.EnRendu || Partage.EnCours > 0 || Partage.DernierFichier == avant); g++) yield return Attendre(.1f);
            if (Partage.DernierFichier == avant || !System.IO.File.Exists(Partage.DernierFichier)) Erreur("la carte de fin de saison n'a pas été enregistrée");
            else Ecrire("carte de fin de saison enregistrée : " + System.IO.Path.GetFileName(Partage.DernierFichier));
            Partage.Fermer();
            yield return BoutonManette(GamepadButton.East); yield return Attendre(.6f); parVoie[Voie.Manette]++;
            if (!(J.Courant is Ceremonie)) Erreur("B ne ramène pas de la carte à la cérémonie");
        }

        /// <summary>P14 en fin de saison : Palmarès (revoir la cérémonie jusqu'au champion, retour au Palmarès), Top 10, Calendrier.</summary>
        IEnumerator CircuitFinSaison()
        {
            Button Seg(string t) => Boutons().FirstOrDefault(b => b.ClassListContains("seg-b") && b.text == t);
            yield return Cliquer(Seg(T("u.cir.cv.palmares")), "Compétition · " + T("u.cir.cv.palmares"), Voie.Souris);
            yield return Capturer("fin-saison-palmares");
            var rv = Boutons().FirstOrDefault(b => b.ClassListContains("cx-revoir"));
            if (rv == null) { Erreur("Palmarès : pas de saison à revoir après une saison"); yield break; }
            yield return Cliquer(rv, "Palmarès · " + T("u.cer.revoir"), Voie.Manette);
            if (!(J.Courant is Ceremonie)) { Erreur("« Revoir la cérémonie » ne l'ouvre pas"); yield break; }
            for (int g = 0; g < 12 && J.Courant is Ceremonie c; g++)
            {
                if (c.Etape == c.Nombre - 1) { yield return Attendre(.6f); yield return Capturer("ceremonie-finale"); }
                yield return Cliquer(Go(), "Cérémonie · suivant", Voie.Souris);
            }
            if (!(J.Courant is Competition) || Competition.Vue != "palmares") Erreur("la fin de la cérémonie revue ne ramène pas au Palmarès");
            yield return Cliquer(Seg(T("u.cir.cv.top10")), "Compétition · " + T("u.cir.cv.top10"), Voie.Clavier);
            yield return Capturer("fin-saison-top10");
            yield return Cliquer(Seg(T("sai.cv.calendrier")), "Compétition · " + T("sai.cv.calendrier"), Voie.Manette);
            yield return Capturer("fin-saison-calendrier");
        }

        /// <summary>
        /// P13 : « Faire une offre » au Recrutement ouvre la négociation en plusieurs tours ; une offre sous la demande ajoute un tour
        /// (contre-offre), « Abandonner » la ferme ; « Prolonger » aux Contrats ouvre la négociation avec l'agent (Échap la ferme) ;
        /// le Journal ouvre une affiche officielle s'il y en a une.
        /// </summary>
        IEnumerator MercatoVisite()
        {
            var C = J.C; var u = C.U();
            yield return Cliquer(Onglet("rec"), "onglet " + T("onglet.rec"), Voie.Souris);
            if (!(J.Courant is Recrutement)) { Erreur("le Recrutement ne s'ouvre pas"); yield break; }
            var cible = C.S.Players.Valeurs().Where(p => p.Team != null && p.Team != C.S.User && p.Region == u.Region && Kickdrive.Coeur.Carriere.Carriere.Value(p) * 1.5 < (C.S.Budget ?? 0))
                .OrderByDescending(p => Kickdrive.Coeur.Moteur.MoteurMatch.Ovr(p)).FirstOrDefault() ?? C.S.Players.Valeurs().FirstOrDefault(p => p.Team == null && p.Age >= 18);
            if (cible == null) { Ecrire("mercato : aucun joueur à négocier"); yield break; }
            Recrutement.Vue = "recherche"; Recrutement.Sel = cible.Id; J.Afficher(new Recrutement(), false); yield return Attendre(.4f);
            yield return Cliquer(Boutons().FirstOrDefault(b => b.ClassListContains("go") && !DansFenetre(b) && b.parent?.parent?.ClassListContains("rx-ap") == true), "Recrutement · " + T("rec.offre") + " (" + cible.Nom + ")", Voie.Manette);
            yield return Attendre(.4f);
            var n = MercatoUi.Nego;
            if (n == null) Ecrire($"mercato : négociation refusée d'entrée pour {cible.Nom} (bulle d'info)");
            else
            {
                yield return Capturer("nego-" + n.Etape);
                int tours = n.Tours.Count;
                yield return Cliquer(Boutons().LastOrDefault(b => DansFenetre(b) && b.ClassListContains("go") && b.enabledInHierarchy), "Négociation · proposer", Voie.Clavier);
                yield return Attendre(.4f);
                if (MercatoUi.Nego == null || MercatoUi.Nego.Tours.Count <= tours) Erreur("une offre de négociation n'a pas ajouté de tour au dialogue");
                else Ecrire($"négociation : {MercatoUi.Nego.Tours.Count - tours} tour(s) de plus, étape {MercatoUi.Nego.Etape}, patience {MercatoUi.Nego.Patience}/{MercatoUi.Nego.PatienceMax}");
                yield return Capturer("nego-tour");
                yield return Cliquer(Boutons().FirstOrDefault(b => DansFenetre(b) && b.text == T("u.mc.abandon")), "Négociation · " + T("u.mc.abandon"), Voie.Souris);
                if (Fenetre.Ouverte || C.NegoDe(cible.Id) != null) Erreur("« Abandonner » ne ferme pas la négociation"); else Ecrire("négociation abandonnée");
            }
            // prolongation depuis les Contrats
            yield return Cliquer(Boutons().FirstOrDefault(b => b.ClassListContains("sous-b") && b.text == T("onglet.ctr")), "Mercato · " + T("onglet.ctr"), Voie.Souris); // « Contrats » n'est plus qu'au sous-onglet (passe AAA 2)
            yield return Cliquer(Boutons().FirstOrDefault(b => !DansFenetre(b) && b.text == T("u.mc.prolonger")), "Contrats · " + T("u.mc.prolonger"), Voie.Clavier);
            yield return Attendre(.4f);
            if (MercatoUi.Nego == null) Ecrire("prolongation refusée d'entrée (bulle d'info)");
            else
            {
                if (!MercatoUi.Nego.Prolong || MercatoUi.Nego.Etape != "joueur") Erreur("la prolongation ne s'ouvre pas à l'étape de l'agent");
                yield return Capturer("nego-prolongation");
                yield return Touche(Key.Escape); yield return Attendre(.3f); parVoie[Voie.Clavier]++;
                if (Fenetre.Ouverte) Erreur("Échap ne ferme pas la négociation");
            }
            yield return Affiches("affiche");
            yield return Cliquer(Onglet("home"), "onglet Bureau", Voie.Souris);
        }

        /// <summary>Recrutement › Journal : ouvre la première affiche officielle (s'il y en a), la capture, B la ferme.</summary>
        IEnumerator Affiches(string nom)
        {
            if (!(J.Courant is Recrutement)) yield return Cliquer(Onglet("rec"), "onglet " + T("onglet.rec"), Voie.Souris);
            yield return Cliquer(Boutons().FirstOrDefault(b => b.ClassListContains("seg-b") && b.text == T("u.mc.v.journal")), "Recrutement · " + T("u.mc.v.journal"), Voie.Manette);
            var aff = Boutons().FirstOrDefault(b => b.ClassListContains("mc-aff-b"));
            if (aff == null) { Ecrire("journal du mercato : aucune affiche officielle à ouvrir"); yield break; }
            yield return Cliquer(aff, "Journal · " + T("u.mc.aff.voir"), Voie.Souris);
            if (!Fenetre.Ouverte || Racine.Q(className: "mc-affiche") == null) { Erreur("l'affiche officielle ne s'ouvre pas depuis le journal"); yield break; }
            yield return Attendre(.6f);
            yield return Capturer(nom);
            yield return BoutonManette(GamepadButton.East); yield return Attendre(.3f); parVoie[Voie.Manette]++;
            if (Fenetre.Ouverte) Erreur("B ne ferme pas l'affiche");
        }

        /// <summary>P12 : conférence de presse depuis le bandeau du Bureau, une réponse par voie (manette, clavier, souris), effets, fin.</summary>
        IEnumerator ConferenceVisite()
        {
            var cf = J.C.ConferenceEnAttente();
            yield return Capturer("bureau-conference");
            yield return Cliquer(Boutons().FirstOrDefault(b => b.ClassListContains("pr-conf-b")), "Bureau · " + T("u.pr.conf.entrer"), Voie.Manette);
            if (!Fenetre.Ouverte || Racine.Q(className: "pr-reps") == null) { Erreur("la conférence de presse ne s'ouvre pas"); yield break; }
            yield return Capturer("conference");
            var voies = new[] { Voie.Manette, Voie.Clavier, Voie.Souris };
            for (int k = 0; k < 6 && cf.Etat == "attente"; k++)
            {
                var reps = Boutons().Where(b => DansFenetre(b) && b.ClassListContains("pr-rep")).ToList();
                if (reps.Count != 3) { Erreur($"conférence : {reps.Count} réponses proposées au lieu de 3"); break; }
                yield return Cliquer(reps[k % 3], "Conférence · " + T("presse.ton." + Kickdrive.Coeur.Carriere.Carriere.TONS[k % 3]), voies[k % 3]);
                yield return Attendre(.6f);
                if (Racine.Q(className: "pr-effets") == null) Erreur("conférence : pas de relance ni d'effets après la réponse");
                if (k == 0) yield return Capturer("conference-reponse");
                if (cf.Etat == "attente") yield return Cliquer(Boutons().LastOrDefault(b => DansFenetre(b) && b.ClassListContains("go")), "Conférence · " + T("u.pr.conf.suivante"), Prochaine());
            }
            if (cf.Etat != "faite") Erreur("la conférence n'est pas finie après toutes les réponses");
            else Ecrire($"conférence : {cf.Q.Count} questions, tons {string.Join(", ", cf.Q.Select(q => q.Choix))}, fans {J.C.S.Presse.Fans:0}");
            yield return Capturer("conference-fin");
            yield return Cliquer(Boutons().LastOrDefault(b => DansFenetre(b) && b.ClassListContains("go")), "Conférence · " + T("u.pr.conf.quitter"), Voie.Clavier);
            if (Fenetre.Ouverte) Erreur("« Quitter la salle » ne ferme pas la conférence");
        }

        /// <summary>Fin de saison : le fil Flux (filtre Mon club), un article, et une affiche officielle du journal du mercato.</summary>
        IEnumerator PresseFinSaison()
        {
            yield return Cliquer(Onglet("flux"), "onglet " + T("onglet.flux"), Voie.Souris);
            if (!(J.Courant is Flux)) { Erreur("le fil Flux ne s'ouvre pas"); yield break; }
            int posts = J.C.Fil().Count;
            if (posts == 0) Erreur("Flux vide après une saison"); else Ecrire($"Flux : {posts} posts, {J.C.Articles().Count} articles, humeur des fans {J.C.S.Presse?.Fans:0}");
            yield return Capturer("fin-saison-flux");
            var art = Boutons().FirstOrDefault(b => b.ClassListContains("pr-art-l"));
            if (art != null)
            {
                yield return Cliquer(art, "Flux · article", Voie.Clavier);
                if (!Fenetre.Ouverte) Erreur("l'article ne s'ouvre pas"); else { yield return Capturer("article"); yield return Touche(Key.Escape); yield return Attendre(.3f); parVoie[Voie.Clavier]++; }
            }
            yield return Affiches("affiche-fin-saison");
        }

        static bool DansFenetre(VisualElement e) { for (var p = e; p != null; p = p.parent) if (p.ClassListContains("fen-voile")) return true; return false; }

        Button SousClub(string cle) => Onglet(cle);

        /// <summary>Les boutons du premier sélecteur (.seg) de l'écran : sous-onglets d'Équipe, de Recrutement et de Compétition.</summary>
        IEnumerator SousOnglets(string nom)
        {
            var seg = Racine.Query(className: "seg").First();
            if (seg == null) yield break;
            int n = seg.Query<Button>().ToList().Count;
            for (int i = 0; i < n; i++)
            {
                var segs = Racine.Query(className: "seg").First();
                var b = segs?.Query<Button>().ToList().ElementAtOrDefault(i);
                if (b == null || b.ClassListContains("on")) continue;
                string t = b.text;
                yield return Cliquer(b, nom + " · " + t, Prochaine());
                yield return Capturer(nom + "-" + Nettoyer(t));
            }
            // revient au premier sous-onglet
            var p = Racine.Query(className: "seg").First()?.Query<Button>().First();
            if (p != null && !p.ClassListContains("on")) yield return Cliquer(p, nom + " · " + p.text, Voie.Souris);
        }

        IEnumerator MatchEnDirect()
        {
            yield return Attendre(.6f);
            yield return Capturer("match-avant");
            yield return Cliquer(Boutons().FirstOrDefault(b => b.ClassListContains("go") && b.text.StartsWith("▶")), "Regarder la manche", Voie.Souris);
            // entrée des équipes (P16) : capture, puis « Passer » à la manette (le bouton a le focus)
            yield return Attendre(2f);
            if (!DiffusionTV.EntreeEnCours) Erreur("pas d'entrée des équipes avant la première manche");
            else
            {
                yield return Capturer("match-entree");
                yield return Attendre(3.2f);
                yield return Capturer("match-entree-equipe");
                yield return Cliquer(Racine.Query<Button>(className: "tv-passer-e").ToList().FirstOrDefault(b => b.enabledInHierarchy), "passer l'entrée des équipes", Voie.Manette);
                if (DiffusionTV.EntreeEnCours) Erreur("l'entrée des équipes ne se passe pas");
            }
            yield return Attendre(3f);
            yield return Capturer("match-direct-3d");
            // vue de haut puis retour en 3D, caméra derrière un joueur, vitesse ×4
            yield return Cliquer(Bouton(T("u.md.haut")), "vue de haut", Voie.Clavier);
            yield return Attendre(1.5f);
            yield return Capturer("match-direct-2d");
            yield return Cliquer(Boutons().FirstOrDefault(b => b.text == "3D"), "vue 3D", Voie.Manette);
            var cams = Boutons().Where(b => b.ClassListContains("seg-b") && b.parent?.parent?.ClassListContains("md-g2") == true).ToList();
            var camJoueur = cams.LastOrDefault();
            if (camJoueur != null && camJoueur.text != "3D") { yield return Cliquer(camJoueur, "caméra " + camJoueur.text, Voie.Souris); yield return Attendre(2f); yield return Capturer("match-camera-joueur"); }
            yield return Ralenti();
            yield return DirectInteractif();
            var x4d = Boutons().FirstOrDefault(b => b.text == "×4");
            if (x4d != null) yield return Cliquer(x4d, "vitesse ×4", Voie.Souris);
            float fin = Time.realtimeSinceStartup + 20 * 60; int manches = 1;
            while (Time.realtimeSinceStartup < fin && J.Courant is MatchDirect)
            {
                var suite = Bouton(T("u.md.suite"));
                var encore = Boutons().FirstOrDefault(b => b.ClassListContains("go") && b.text.StartsWith("▶"));
                if (suite != null)
                {
                    if (Racine.Q(className: "tv-hdm") == null) Erreur("pas d'homme du match en fin de série");
                    yield return Capturer("match-homme-du-match");
                    yield return Cliquer(suite, "Suite (fin de série)", Prochaine()); break;
                }
                var mcl = Boutons().LastOrDefault(b => b.ClassListContains("dx-ch"));
                if (mcl != null) { yield return Cliquer(mcl, "moment clé : " + mcl.Q<Label>()?.text, Prochaine()); continue; }
                if (encore != null)
                {
                    if (manches == 1) yield return Capturer("match-apres-manche");
                    manches++;
                    yield return Cliquer(encore, $"Regarder la manche {manches}", Prochaine());
                    var x4 = Boutons().FirstOrDefault(b => b.text == "×4");
                    if (x4 != null && !x4.ClassListContains("on")) yield return Cliquer(x4, "vitesse ×4", Voie.Souris);
                }
                yield return Attendre(1f);
            }
            if (J.Courant is MatchDirect) Erreur("le match en direct n'est pas fini après 20 minutes");
            else Ecrire($"match regardé en 3D jusqu'au bout : {manches} manche(s)");
        }

        /// <summary>
        /// Ralenti d'un but sous 3 angles (P16) : à ×1, on attend un but (au plus 2 minutes), on capture les deux premiers angles,
        /// puis on saute le ralenti au clavier (Entrée sur « Passer », qui a le focus).
        /// </summary>
        IEnumerator Ralenti()
        {
            var x1 = Boutons().FirstOrDefault(b => b.text == "×1");
            if (x1 != null && !x1.ClassListContains("on")) yield return Cliquer(x1, "vitesse ×1", Voie.Souris);
            float fin = Time.realtimeSinceStartup + 120;
            while (Time.realtimeSinceStartup < fin && J.Courant is MatchDirect && DiffusionTV.AngleRalenti < 0 && MatchDirect.Etape == "live") yield return Attendre(.25f);
            if (DiffusionTV.AngleRalenti < 0) { Ecrire("pas de but en 2 minutes à ×1 : ralenti non vu"); yield break; }
            yield return Attendre(1.5f);
            yield return Capturer("match-ralenti-angle1");
            fin = Time.realtimeSinceStartup + 10;
            while (Time.realtimeSinceStartup < fin && DiffusionTV.AngleRalenti == 0) yield return Attendre(.2f);
            if (DiffusionTV.AngleRalenti < 1) { Erreur("le ralenti n'a pas changé d'angle"); yield break; }
            yield return Attendre(1.2f);
            yield return Capturer("match-ralenti-angle2");
            var passer = Racine.Query<Button>(className: "tv-passer").ToList().FirstOrDefault(b => b.enabledInHierarchy && !b.ClassListContains("tv-passer-e") && b.resolvedStyle.display != DisplayStyle.None && b.parent?.resolvedStyle.display != DisplayStyle.None);
            yield return Cliquer(passer, "passer le ralenti", Voie.Clavier);
            yield return Attendre(.8f);
            if (DiffusionTV.AngleRalenti >= 0) Erreur("le ralenti ne se passe pas");
            else Ecrire("ralenti vu sous plusieurs angles, puis passé");
        }

        /// <summary>P15 : temps mort (clavier puis manette), consigne individuelle, vitesse « moments clés » et un moment clé.</summary>
        IEnumerator DirectInteractif()
        {
            var d = MatchDirect.D;
            if (d == null || d.G == null) { Erreur("direct interactif : pas de manche en cours"); yield break; }
            int n0 = d.Decisions.Count;
            yield return Cliquer(Boutons().FirstOrDefault(b => b.ClassListContains("dx-tm")), "Temps mort", Voie.Clavier);
            yield return Attendre(.5f);
            var choix = Boutons().Where(b => b.ClassListContains("dx-ch")).ToList();
            if (!Fenetre.Ouverte || choix.Count != 3) { Erreur($"temps mort : la fenêtre n'a pas ses 3 choix ({choix.Count})"); yield break; }
            yield return Capturer("match-temps-mort");
            if (!(Focus() is Button fb && fb.ClassListContains("dx-ch"))) Erreur("temps mort : le focus n'est pas sur un choix (manette)");
            yield return Cliquer(choix[1], "temps mort · " + choix[1].Q<Label>()?.text, Voie.Manette);
            if (Fenetre.Ouverte || d.Decisions.Count == n0 || d.Decisions.Last().Type != "tm") Erreur("temps mort : la décision n'a pas été prise");
            var tm = Boutons().FirstOrDefault(b => b.ClassListContains("dx-tm"));
            if (tm != null && tm.enabledInHierarchy) Erreur("temps mort : le bouton reste actif après usage (un par manche)");
            // passe AAA 3 : les consignes sont dans un tiroir (ouvert par le temps mort) ; s'il est fermé, on l'ouvre par son bouton
            if (!MatchDirect.TiroirOuvert)
            {
                yield return Cliquer(Boutons().FirstOrDefault(b => b.ClassListContains("md-tiroir-b")), "ouvrir le tiroir des consignes", Voie.Souris);
                yield return Attendre(.4f);
                if (!MatchDirect.TiroirOuvert) Erreur("le bouton Consignes n'ouvre pas le tiroir");
            }
            else yield return Attendre(.3f);   // glissade du tiroir ouvert par le temps mort
            // l'onglet « Consignes » du tiroir (le joueur a pu laisser « Fil du match »)
            var ongC = Boutons().FirstOrDefault(b => b.ClassListContains("md-ong-b") && b.text == T("u.md.ong.cons"));
            if (ongC != null && !ongC.ClassListContains("on")) yield return Cliquer(ongC, "tiroir · " + ongC.text, Voie.Souris);
            // consigne individuelle : premier joueur en défense
            var def = Boutons().FirstOrDefault(b => b.ClassListContains("seg-b") && b.text == T("u.dx.cons.def"));
            yield return Cliquer(def, "consigne : rester en défense", Voie.Souris);
            yield return Capturer("match-consignes");
            // moments clés seulement : on attend un moment clé (au plus 40 s), sinon on en déclenche un pour vérifier la fenêtre
            yield return Cliquer(Boutons().FirstOrDefault(b => b.text == T("u.dx.v.mc")), "vitesse moments clés", Voie.Souris);
            // 12 s au plus : à cette vitesse la manche peut finir avant un moment naturel (« moment clé non vérifié »)
            float fin = Time.realtimeSinceStartup + 12;
            while (Time.realtimeSinceStartup < fin && !Fenetre.Ouverte && J.Courant is MatchDirect && MatchDirect.Etape == "live") yield return Attendre(.25f);
            if (!Fenetre.Ouverte && MatchDirect.Etape == "live" && d.Bord != null)
            {
                Ecrire("pas de moment clé naturel en 12 s : moment clé déclenché pour le test");
                d.Bord.ForcerMoment();
                // la fenêtre s'ouvre à la fin de l'action en cours
                float f2 = Time.realtimeSinceStartup + 6;
                while (Time.realtimeSinceStartup < f2 && !Fenetre.Ouverte && MatchDirect.Etape == "live") yield return Attendre(.2f);
            }
            if (!Fenetre.Ouverte) { Ecrire("moment clé non vérifié (manche finie avant)"); yield break; }
            var mc = Boutons().Where(b => b.ClassListContains("dx-ch")).ToList();
            if (mc.Count < 2 || mc.Count > 3) Erreur($"moment clé : {mc.Count} choix au lieu de 2 ou 3");
            yield return Capturer("match-moment-cle");
            if (mc.Count > 0) yield return Cliquer(mc[0], "moment clé · " + mc[0].Q<Label>()?.text, Voie.Clavier);
            if (!d.Decisions.Any(x => x.Type == "mc")) Erreur("moment clé : la décision n'a pas été prise");
        }

        IEnumerator SauvegardeChargement()
        {
            J.Sauver();
            string avant = File.ReadAllText(Jeu.Fichier);
            Ecrire($"sauvegarde en semaine {J.C.S.Week + 1} ({avant.Length} caractères), retour au menu puis Charger");
            yield return Cliquer(Bouton(T("u.crea.menu")), "Menu", Voie.Souris);
            yield return Cliquer(Boutons().FirstOrDefault(b => b.ClassListContains("tuile") && b.Query<Label>().ToList().Any(l => l.text == T("acc.charger"))), "tuile Charger", Voie.Clavier);
            yield return Capturer("charger");
            J.Installer(new Kickdrive.Coeur.Carriere.Partie()); // on oublie la partie en mémoire : seul le fichier compte
            yield return Cliquer(Bouton(T("u.acc.reprendre")), "Reprendre la partie sauvegardée", Voie.Manette);
            yield return Attendre(.6f);
            if (!(J.Courant is Bureau) || !J.CarriereEnCours) { Erreur("le chargement ne ramène pas au Bureau"); yield break; }
            J.Sauver();
            string apres = File.ReadAllText(Jeu.Fichier);
            if (apres != avant) Erreur($"la partie rechargée diffère de la sauvegarde ({avant.Length} → {apres.Length} caractères)");
            else Ecrire("partie rechargée identique au caractère près");
            yield return Capturer("bureau-apres-chargement");
        }

        IEnumerator Finir()
        {
            Ecrire($"FIN · erreurs {erreurs} · captures {nCap} · souris {parVoie[Voie.Souris]} · clavier {parVoie[Voie.Clavier]} · manette {parVoie[Voie.Manette]} · replis {replis} (dont {replisSansFocus} fenêtre sans focus) · écarts {ecarts.Count}");
            yield return Attendre(.3f);
            journal.Flush();
            Application.Quit(erreurs == 0 ? 0 : 1);
        }

        /* ---------- entrées ---------- */
        Voie Prochaine() => (Voie)(tour++ % 3);

        IEnumerator Cliquer(Button b, string quoi, Voie v, bool donnerFocus = true)
        {
            if (b == null) { Erreur($"bouton introuvable : « {quoi} » sur {Ecran}"); yield break; }
            if (!b.enabledInHierarchy) { Erreur($"bouton désactivé : « {quoi} » sur {Ecran}"); yield break; }
            // l'écran a pu se reconstruire pendant qu'on cherchait le bouton (navigation à la croix) : ce bouton-là n'existe plus
            if (b.panel == null) { Ecrire($"bouton retiré de l'écran avant le clic : « {quoi} » sur {Ecran} (l'outil réessaiera)"); yield break; }
            string ecran = Ecran;
            bool recu = false; Action marque = () => recu = true;
            b.clicked += marque;
            if (v == Voie.Souris && FermerCalques(b)) { yield return null; yield return null; if (b.panel == null) { Ecrire($"bouton retiré en fermant un calque : « {quoi} » sur {Ecran}"); yield break; } }
            var sv = b.GetFirstAncestorOfType<ScrollView>();
            if (sv != null && sv.panel != null) { sv.ScrollTo(b); yield return null; yield return null; }
            if (v == Voie.Souris)
            {
                var p = VersEcran(b.worldBound.center);
                InputSystem.QueueStateEvent(souris, new MouseState { position = p });
                yield return null;
                InputSystem.QueueStateEvent(souris, new MouseState { position = p }.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left, true));
                yield return null; yield return null;
                InputSystem.QueueStateEvent(souris, new MouseState { position = p }.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left, false));
                yield return null;
            }
            else
            {
                if (donnerFocus) { b.Focus(); yield return null; }
                if (v == Voie.Clavier) yield return Touche(Key.Enter);
                else yield return BoutonManette(GamepadButton.South);
            }
            for (int i = 0; i < 15 && !recu; i++) yield return null;
            b.clicked -= marque;
            if (!recu)
            {
                // repli : on valide l'élément comme le ferait la navigation, pour que la saison continue ; c'est compté comme une erreur
                replis++;
                // fenêtre sans focus (un autre programme au premier plan) : UI Toolkit ignore alors les clics et les touches,
                // même virtuels ; c'est une limite de l'outil, pas un défaut du jeu, donc pas compté comme erreur
                if (!Application.isFocused) { replisSansFocus++; Ecrire($"{v} sans effet sur « {quoi} » ({ecran}), fenêtre sans focus (limite de l'outil) : repli par NavigationSubmitEvent"); }
                else
                {
                    // ce qui reçoit vraiment le clic à cet endroit : un calque posé par-dessus, ou le bouton hors de la zone visible
                    string dessus = "";
                    if (v == Voie.Souris && b.panel != null)
                    {
                        var pick = b.panel.Pick(b.worldBound.center);
                        if (pick != b && (pick == null || !b.Contains(pick))) dessus = " ; sous le pointeur : " + Chemin(pick);
                    }
                    Erreur($"{v} sans effet sur « {quoi} » ({ecran}) : repli par NavigationSubmitEvent{dessus}");
                }
                using (var e = NavigationSubmitEvent.GetPooled()) { e.target = b; b.SendEvent(e); }
                yield return null;
            }
            parVoie[v]++;
            Ecrire($"{ecran} · {v} · {quoi}{(J.Courant?.GetType().Name != ecran ? " → " + Ecran : "")}");
            yield return Attendre(.35f);
        }

        /// <summary>Un menu déroulant ou une fenêtre laissés ouverts par un clic précédent recouvrent la cible : un joueur les fermerait
        /// d'abord (clic à côté, Échap). On les ferme donc avant de cliquer ailleurs, sinon le clic est « mangé » par le calque.</summary>
        bool FermerCalques(Button b)
        {
            bool ferme = false;
            var arbre = b.panel?.visualTree; if (arbre == null) return false;
            foreach (var d in arbre.Query(className: "unity-base-dropdown").ToList())
                if (!d.Contains(b)) { d.RemoveFromHierarchy(); ferme = true; }
            if (Fenetre.Ouverte && !EnFenetre(b)) { Fenetre.Fermer(); ferme = true; }
            return ferme;
        }

        static bool EnFenetre(VisualElement e) { for (var x = e; x != null; x = x.parent) if (x.ClassListContains("fen-box")) return true; return false; }

        static string Chemin(VisualElement e)
        {
            if (e == null) return "rien";
            var l = new List<string>();
            for (var x = e; x != null && l.Count < 4; x = x.parent)
                l.Add(x.GetType().Name + (x.GetClasses().Any() ? "." + string.Join(".", x.GetClasses()) : "") + (string.IsNullOrEmpty(x.name) ? "" : "#" + x.name));
            return string.Join(" < ", l);
        }

        IEnumerator Touche(Key k)
        {
            InputSystem.QueueStateEvent(clavier, new KeyboardState(k)); yield return Appui();
            InputSystem.QueueStateEvent(clavier, new KeyboardState()); yield return null;
        }

        IEnumerator BoutonManette(GamepadButton k)
        {
            // les gâchettes sont des axes : on les enfonce à fond
            var st = k == GamepadButton.LeftTrigger ? new GamepadState { leftTrigger = 1 } : k == GamepadButton.RightTrigger ? new GamepadState { rightTrigger = 1 } : new GamepadState().WithButton(k);
            InputSystem.QueueStateEvent(manette, st); yield return Appui();
            InputSystem.QueueStateEvent(manette, new GamepadState()); yield return null;
        }

        /// <summary>Durée d'un appui humain (~80 ms, au moins 2 images) : à 300 images/s, 2 images ne font que 7 ms et l'appui peut passer inaperçu.</summary>
        static IEnumerator Appui()
        {
            float fin = Time.realtimeSinceStartup + .08f;
            yield return null; yield return null;
            while (Time.realtimeSinceStartup < fin) yield return null;
        }

        /// <summary>
        /// Saisie du nom. Les champs de texte d'UI Toolkit reçoivent les caractères du système (événements IMGUI), pas de l'Input System :
        /// un clavier virtuel ne peut donc pas taper dedans. On donne le focus au champ puis on fixe sa valeur (limite de l'outil, notée au journal).
        /// </summary>
        IEnumerator Saisir(TextField champ, string texte)
        {
            champ.Focus(); yield return null;
            champ.value = texte; yield return Attendre(.2f);
            if (champ.value != texte) Erreur($"le champ refuse la valeur « {texte} »");
            else Ecrire($"{Ecran} · saisie « {texte} » (valeur fixée : le texte tapé vient du système, pas de l'Input System)");
        }

        Vector2 VersEcran(Vector2 p)
        {
            var arbre = Racine.panel.visualTree.layout;
            float kx = Screen.width / Mathf.Max(1, arbre.width), ky = Screen.height / Mathf.Max(1, arbre.height);
            return new Vector2(p.x * kx, Screen.height - p.y * ky);
        }

        VisualElement Focus() => Racine.panel?.focusController?.focusedElement as VisualElement;

        /* ---------- recherche des boutons ---------- */
        List<Button> Boutons() => Racine.Query<Button>().Where(b => b.visible && b.resolvedStyle.display != DisplayStyle.None && b.worldBound.width > 0).ToList();
        Button Bouton(string debutTexte) => Boutons().FirstOrDefault(b => b.enabledInHierarchy && b.text != null && b.text.StartsWith(debutTexte));
        Button Go() => Boutons().LastOrDefault(b => b.ClassListContains("go") && b.enabledInHierarchy);
        /// <summary>
        /// Le sous-onglet s'il est à l'écran (sa rubrique est ouverte), sinon le bouton de sa rubrique, qui y mène :
        /// la rubrique ouvre son dernier sous-onglet vu (UI.last), qu'on fixe comme si le joueur y était déjà allé.
        /// </summary>
        Button Onglet(string cle)
        {
            var b = Boutons().FirstOrDefault(x => x.ClassListContains("sous-b") && x.text.StartsWith(T("onglet." + cle)));
            if (b != null) return b;
            int r = Regie.RubDe(cle); if (r < 0) return null;
            Regie.Retenir(cle);
            return Boutons().FirstOrDefault(x => x.ClassListContains("rub") && (string)x.userData == Regie.RUBS[r].k);
        }

        static IEnumerator Attendre(float s) { yield return new WaitForSecondsRealtime(s); }

        static string Nettoyer(string s) => Regex.Replace((s ?? "").ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-');

        /* ---------- captures et contrôles de texte ---------- */
        static readonly Regex CleBrute = new Regex(@"^[a-z]{1,8}(\.[a-z0-9]+){1,4}$"), Trou = new Regex(@"\{[a-z0-9]+\}");

        IEnumerator Capturer(string nom)
        {
            yield return Attendre(.5f);
            Controler();
            if (string.IsNullOrEmpty(nom) || !captures.Add(nom)) yield break;
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            nCap++;
            File.WriteAllBytes(Path.Combine(Dossier, $"{ProfilTesteur ?? Langue.Code}-{nCap:00}-{nom}.jpg"), tex.EncodeToJPG(82));
            Destroy(tex);
            Ecrire($"capture {nom} ({Ecran})");
        }

        /// <summary>Clés de traduction brutes, {valeurs} non remplacées, textes qui débordent de leur boîte ou de l'écran.</summary>
        void Controler()
        {
            if (ProfilTesteur == "anglophone") TextesFrancais();
            var arbre = Racine.panel.visualTree.layout;
            foreach (var te in Racine.Query<TextElement>().ToList())
            {
                if (te.resolvedStyle.display == DisplayStyle.None || !te.visible || string.IsNullOrEmpty(te.text)) continue;
                string t = te.text.Trim();
                foreach (var mot in t.Split(' ', '\n'))
                    if (CleBrute.IsMatch(mot) && Langue.Existe(mot)) Ecart($"clé brute « {mot} » sur {Ecran}");
                if (Trou.IsMatch(t)) Ecart($"valeur non remplacée « {Trou.Match(t).Value} » sur {Ecran} : {Court(t)}");
                var r = te.worldBound;
                if (r.width <= 0) continue;
                // les grands titres décoratifs (acc-geant) sortent exprès de l'écran
                if (r.xMax > arbre.width + 2 && !te.ClassListContains("acc-geant")) Ecart($"texte hors de l'écran à droite sur {Ecran} : {Court(t)}");
                // texte coupé exprès par des points de suspension (text-overflow: ellipsis, comme dans le navigateur) : pas un écart
                if (te.resolvedStyle.whiteSpace == WhiteSpace.NoWrap && te.contentRect.width > 0 && te.resolvedStyle.textOverflow != TextOverflow.Ellipsis)
                {
                    var m = te.MeasureTextSize(te.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
                    // sigles des petits écussons : un seul écart par écran
                    if (m.x > te.contentRect.width + 3 && te.ClassListContains("ecu")) Ecart($"sigles d'écusson plus larges que l'écusson (ex. {t}, {m.x:0} px pour {te.contentRect.width:0}) sur {Ecran}", Ecran + "ecu");
                    else if (m.x > te.contentRect.width + 3) Ecart($"texte coupé ({m.x:0} px pour {te.contentRect.width:0}) sur {Ecran} : {Court(t)}");
                }
            }
        }

        void Ecart(string s, string cle = null) { if (ecarts.Add(cle ?? s)) { Ecrire("écart · " + s); if (ProfilTesteur != null) Constat(Genre.Bug, "affichage : " + s, cle ?? s); } }
        static string Court(string s) { s = s.Replace("\n", " "); return s.Length > 70 ? s.Substring(0, 70) + "…" : s; }
    }
}
