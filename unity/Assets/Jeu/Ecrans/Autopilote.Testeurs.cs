using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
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
    /// Testeurs simulés (avant-première de la session #324, porte U2) : <c>-autopilote dossier -testeur profil</c> fait jouer la carrière
    /// par un des 5 profils de testeurs. Chaque profil n'utilise que ses propres appareils et ne « sait » que ce qu'un joueur de ce type saurait :
    /// <list type="bullet">
    /// <item><b>debutant</b> : souris seulement, suit toujours le bouton principal, ne lit pas les menus ;</item>
    /// <item><b>fanrl</b> : souris, va droit au match, règle la tactique, essaie toutes les caméras et vitesses ;</item>
    /// <item><b>manette</b> : manette seulement, et <b>sans jamais donner le focus à la main</b> : il faut atteindre chaque bouton avec la croix ;</item>
    /// <item><b>gestion</b> : souris et clavier, ouvre chaque rubrique et clique sur tout ce qui est cliquable, note les clics sans effet visible ;</item>
    /// <item><b>anglophone</b> : jeu en anglais, clavier seulement (flèches, Entrée, Q/E, Échap), note les textes restés en français.</item>
    /// </list>
    /// Chaque constat (bug, écran confus, blocage) va dans <c>constats-profil.txt</c>. Ce n'est pas un vrai test joueur : il ne dit rien du plaisir.
    /// </summary>
    public sealed partial class Autopilote
    {
        public static string ProfilTesteur;
        enum Genre { Bug, Confus, Blocage }

        readonly List<(Genre g, string ecran, string texte)> constats = new List<(Genre, string, string)>();
        readonly HashSet<string> constatsVus = new HashSet<string>();
        readonly List<string> mesures = new List<string>();
        int deplacements, actionsAvantMatch = -1, actionsTotal;
        float tempsAvantMatch = -1;

        Voie VoieProfil => ProfilTesteur == "manette" ? Voie.Manette : ProfilTesteur == "anglophone" ? Voie.Clavier : Voie.Souris;

        void Constat(Genre g, string texte, string cle = null)
        {
            if (!constatsVus.Add(cle ?? (g + texte))) return;
            // sans focus, UI Toolkit ignore les entrées virtuelles : un blocage noté à ce moment peut venir de l'outil
            if (!Application.isFocused && g != Genre.Bug) texte += " (fenêtre sans focus à ce moment : à vérifier, peut venir de l'outil)";
            constats.Add((g, Ecran, texte));
            Ecrire($"CONSTAT {g} · {Ecran} · {texte}");
        }

        void Mesure(string s) { mesures.Add(s); Ecrire("MESURE " + s); }

        /* ---------- le parcours d'un testeur ---------- */
        IEnumerator Testeur()
        {
            Ecrire($"testeur simulé : {ProfilTesteur} · voie {VoieProfil}");
            yield return Attendre(1.5f);
            yield return Capturer("accueil");

            // l'accueil : chacun prend la grande tuile (Carrière)
            var tuile = Boutons().FirstOrDefault(b => b.ClassListContains("big"));
            yield return Agir(tuile, "tuile Carrière");
            yield return Creer();
            if (!J.CarriereEnCours) { Constat(Genre.Blocage, "la carrière n'a jamais commencé"); yield return FinTesteur(); yield break; }
            yield return Capturer("bureau");
            float t0 = Time.realtimeSinceStartup; int a0 = actionsTotal;

            if (ProfilTesteur == "gestion") yield return ExplorerTout();
            if (ProfilTesteur == "manette" || ProfilTesteur == "anglophone") yield return RubriquesSansSouris();
            if (ProfilTesteur == "fanrl") yield return TactiqueAvantMatch();

            int saison0 = J.C.S.Season, garde = 0, seriesVues = 0, bilans = 0, matchsJoues = 0;
            bool exploreMi = false;
            int maxVues = ProfilTesteur == "fanrl" ? 3 : ProfilTesteur == "debutant" ? 2 : 1;
            while (J.CarriereEnCours && J.C.S.Season == saison0 && garde++ < 700)
            {
                if (ProfilTesteur == "gestion" && !exploreMi && J.C.S.Week >= 10 && J.Courant is Bureau) { exploreMi = true; yield return ExplorerTout(); continue; }
                var e = J.Courant;
                if (e is SansClub)
                {
                    yield return Capturer("sans-club");
                    Constat(Genre.Confus, $"sans club en semaine {J.C.S.Week + 1} (licencié ou contrat fini)", "sansclub");
                    var signer = Boutons().FirstOrDefault(b => b.ClassListContains("go") && b.enabledInHierarchy);
                    if (signer == null) { Constat(Genre.Blocage, "sans club et aucun bouton pour signer une offre"); break; }
                    yield return Agir(signer, "signer une offre");
                }
                else if (e is BilanSerie)
                {
                    bilans++;
                    yield return Capturer(bilans <= 2 ? "bilan-serie-" + bilans : null);
                    if (bilans == 1 && Racine.Query(className: "pq-r").ToList().Count == 0) Constat(Genre.Confus, "le bilan de série ne donne aucune raison de la victoire ou de la défaite");
                    if (VoieProfil == Voie.Souris) yield return Agir(Go(), "Continuer (bilan de série)");
                    else { yield return Retour(); Ecrire("retour (Échap / B) : continuer après le bilan"); }
                }
                else if (e is MatchDirect)
                {
                    if (actionsAvantMatch < 0) { actionsAvantMatch = actionsTotal - a0; tempsAvantMatch = Time.realtimeSinceStartup - t0; Mesure($"premier match atteint en {actionsAvantMatch} action(s) depuis le Bureau ({tempsAvantMatch:0} s)"); }
                    if (seriesVues < maxVues) { seriesVues++; yield return RegarderSerie(seriesVues); }
                    else
                    {
                        var sim = Bouton(T("u.md.simserie")) ?? Bouton(T("u.md.simfin"));
                        if (sim == null) Constat(Genre.Confus, "avant le match, pas de bouton pour simuler la série : il faut regarder", "pasdesim");
                        yield return Agir(sim ?? Go(), sim != null ? "Simuler la série" : "suite du match");
                    }
                }
                else if (e is Bureau)
                {
                    if (J.C.UserMatch() != null)
                    {
                        matchsJoues++;
                        // le débutant suit le gros bouton ; les autres simulent une fois qu'ils ont assez regardé
                        if (ProfilTesteur == "debutant" || seriesVues < maxVues) yield return Agir(Boutons().FirstOrDefault(b => b.ClassListContains("b-go")), "bouton principal (Jouer le match)");
                        else yield return Agir(Bouton(T("u.bur.simuler")), "Simuler la série");
                    }
                    else yield return Agir(Boutons().FirstOrDefault(b => b.ClassListContains("b-go")), "Continuer (semaine suivante)");
                }
                else if (e is Competition || Regie.Actif != null)
                {
                    // après un match : on revient au Bureau comme le ferait ce joueur
                    yield return AllerOnglet("home");
                }
                else { Constat(Genre.Confus, $"écran inattendu ({e?.GetType().Name}) : pas de chemin évident pour revenir", "inattendu" + e?.GetType().Name); yield return Retour(); }
                if (garde % 10 == 0) Ecrire($"saison {J.C.S.Season}, semaine {J.C.S.Week + 1}, budget {J.C.S.Budget:0}, erreurs {erreurs}");
            }
            if (J.CarriereEnCours && J.C.S.Season == saison0) Constat(Genre.Blocage, $"la saison n'est pas finie après {garde} actions");
            else Mesure($"saison {saison0} finie en {actionsTotal} actions ({Time.realtimeSinceStartup - debut:0} s)");

            // fin de saison : ce que lit chacun
            if (J.CarriereEnCours)
            {
                if (!(J.Courant is Bureau)) yield return AllerOnglet("home");
                yield return Capturer("bureau-saison-2");
                int nonLus = J.C.S.Inbox.Count(m => !m.Read);
                int impNonLus = J.C.S.Inbox.Count(m => !m.Read && Bureau.Important(m)), imp = J.C.S.Inbox.Count(Bureau.Important);
                Mesure($"messages non lus en fin de saison : {nonLus} sur {J.C.S.Inbox.Count} (importants : {impNonLus} sur {imp})");
                if (ProfilTesteur == "debutant" && impNonLus >= 3) Constat(Genre.Confus, $"{impNonLus} messages importants jamais ouverts sur la saison (offres, contrat, propriétaire) : rien n'a poussé à les lire");
                yield return AllerOnglet("msg");
                yield return Capturer("fin-saison-messages");
                yield return AllerOnglet("comp");
                yield return Capturer("fin-saison-competition");
            }
            yield return FinTesteur();
        }

        /* ---------- création de carrière ---------- */
        IEnumerator Creer()
        {
            int etapes = 0, garde = 0;
            while (J.Courant is Creation cr && garde++ < 20)
            {
                int et = cr.Etape;
                yield return Capturer("creation-" + et + (garde > 1 && et == etapes ? "-b" : ""));
                etapes = et;
                var champ = Racine.Query<TextField>().ToList().FirstOrDefault(c => c.resolvedStyle.display != DisplayStyle.None);
                if (et == 1 && champ != null && string.IsNullOrWhiteSpace(champ.value))
                {
                    string nom = ProfilTesteur == "anglophone" ? "Tester" : "Testeur";
                    if (VoieProfil == Voie.Manette) yield return SaisirManette(champ, nom);
                    else yield return Saisir(champ, nom);
                }
                if (et == 2)
                {
                    // le débutant garde le club proposé ; les autres choisissent
                    int rang = ProfilTesteur == "debutant" ? -1 : ProfilTesteur == "gestion" ? 2 : 0;
                    var clubs = Boutons().Where(b => b.ClassListContains("club")).ToList();
                    if (clubs.Count == 0) Constat(Genre.Confus, "aucun club à choisir à l'étape 2");
                    else if (rang >= 0) yield return Agir(clubs.ElementAtOrDefault(rang) ?? clubs[0], "club n° " + (rang + 1));
                }
                if (et == 3 && ProfilTesteur == "gestion")
                {
                    var dur = Bouton(T("u.crea.btn.dur"));
                    if (dur != null) { yield return Agir(dur, "négocier une saison de plus"); yield return Attendre(.8f); }
                }
                var go = Boutons().LastOrDefault(b => b.ClassListContains("go"));
                if (go == null) { Constat(Genre.Blocage, $"création, étape {et} : aucun bouton pour continuer"); yield break; }
                if (!go.enabledInHierarchy)
                {
                    Constat(Genre.Confus, $"création, étape {et} : le bouton « {Court(go.text)} » est grisé sans dire ce qu'il manque");
                    var c0 = Boutons().FirstOrDefault(b => b.ClassListContains("club") || (b.ClassListContains("seg-b") && !b.ClassListContains("on")));
                    if (c0 != null) yield return Agir(c0, "premier choix venu");
                    continue;
                }
                yield return Agir(go, $"création, étape {et} : {Court(go.text)}");
                yield return Attendre(et >= 3 ? 1.6f : .6f);
            }
            if (J.Courant is Creation) Constat(Genre.Blocage, "création de carrière jamais finie");
        }

        /* ---------- profils ---------- */

        /// <summary>Manette et clavier : chaque rubrique par RB ou 1-5, ses sous-onglets par RT ou E, Start pour les réglages, B/Échap pour revenir, sans souris.</summary>
        IEnumerator RubriquesSansSouris()
        {
            foreach (var cle in new[] { "squad", "tac", "train", "staff", "rec", "comp", "fin", "msg", "flux" })
            {
                yield return AllerOnglet(cle);
                yield return Capturer(cle);
                // le joueur essaie d'entrer dans l'écran : une direction doit sélectionner quelque chose
                var f0 = Focus();
                yield return Direction(VoieProfil, 1);
                var f1 = Focus();
                // écrans à liste (Garage, Recrutement, Messages) : bas change la ligne choisie ; droite doit alors mener aux boutons
                if (f1 != null && !(f1 is Button)) { yield return Direction(VoieProfil, 3); f1 = Focus(); }
                if (f1 == null || !(f1 is Button))
                    Constat(Genre.Blocage, $"rubrique {T("onglet." + cle)} : la {(VoieProfil == Voie.Manette ? "croix" : "flèche bas")} ne sélectionne rien, on ne peut rien faire sans souris", "rien-" + cle);
                else
                {
                    // ce que la navigation permet d'atteindre dans la rubrique
                    var vus = new HashSet<VisualElement>();
                    for (int i = 0; i < 25; i++) { var f = Focus(); if (f != null) vus.Add(f); yield return Direction(VoieProfil, i % 8 < 6 ? 1 : 3); }
                    int nb = Boutons().Count(b => b.enabledInHierarchy && b.GetFirstAncestorOfType<ScrollView>() != null);
                    Mesure($"{T("onglet." + cle)} : {vus.Count} élément(s) atteints à la {(VoieProfil == Voie.Manette ? "croix" : "flèche")} en 25 appuis, {nb} bouton(s) dans la page");
                }
                // un sous-onglet au hasard, atteint sans souris
                var seg = Racine.Query(className: "seg").First()?.Query<Button>().ToList().FirstOrDefault(b => !b.ClassListContains("on"));
                if (seg != null) { yield return Agir(seg, $"{T("onglet." + cle)} · {seg.text}"); yield return Capturer(cle + "-" + Nettoyer(seg.text)); }
            }
            if (VoieProfil == Voie.Manette)
            {
                yield return BoutonManette(GamepadButton.Start); yield return Attendre(.5f);
                if (!(J.Courant is Reglages)) Constat(Genre.Blocage, "Start n'ouvre pas les réglages");
                else
                {
                    yield return Capturer("reglages");
                    var aff = Boutons().FirstOrDefault(b => b.ClassListContains("seg-b") && b.text == T("opt.affichage"));
                    yield return Agir(aff, "réglages · Affichage");
                    yield return Capturer("reglages-affichage");
                    yield return Retour();
                }
            }
            else
            {
                // clavier : les réglages par le bouton de l'en-tête, atteint aux flèches
                var p = Bouton(T("acc.parametres"));
                yield return Agir(p, "Paramètres");
                if (J.Courant is Reglages) { yield return Capturer("reglages"); yield return Retour(); if (J.Courant is Reglages) Constat(Genre.Blocage, "Échap ne ferme pas les réglages"); }
            }
            yield return AllerOnglet("home");
        }

        /// <summary>Le fan de RL : regarde la tactique avant le premier match et change un réglage.</summary>
        IEnumerator TactiqueAvantMatch()
        {
            yield return AllerOnglet("tac");
            yield return Capturer("tactique");
            var choix = Boutons().Where(b => b.ClassListContains("seg-b") && !b.ClassListContains("on") && b.enabledInHierarchy && b.GetFirstAncestorOfType<ScrollView>() != null).ToList();
            if (choix.Count == 0) Constat(Genre.Confus, "aucun réglage de tactique à changer");
            else
            {
                string avant = Signature();
                yield return Agir(choix[0], "tactique · " + choix[0].text);
                if (Signature() == avant && !ToastVisible()) Constat(Genre.Confus, $"tactique : choisir « {choix[0].text} » ne change rien à l'écran");
                yield return Capturer("tactique-changee");
            }
            yield return AllerOnglet("home");
        }

        /// <summary>Regarde une série en direct ; le fan de RL essaie toutes les caméras et les vitesses.</summary>
        IEnumerator RegarderSerie(int n)
        {
            yield return Attendre(.6f);
            yield return Capturer("match-avant-" + n);
            var regarder = Boutons().FirstOrDefault(b => b.ClassListContains("go") && b.text.StartsWith("▶"));
            if (regarder == null) { Constat(Genre.Confus, "écran d'avant-match sans bouton pour regarder"); yield break; }
            yield return Agir(regarder, "Regarder la manche");
            yield return Attendre(3f);
            yield return Capturer("match-direct-" + n);
            if (ProfilTesteur == "fanrl" && n == 1)
            {
                // ×1 quelques secondes : le joueur lit-il le score et le temps ?
                yield return Attendre(6f);
                yield return Capturer("match-x1");
                var cams = Boutons().Where(b => b.ClassListContains("seg-b") && b.parent?.parent?.ClassListContains("md-g2") == true && b.text != "3D" && b.text != T("u.md.haut") && !b.text.StartsWith("×") && b.text != T("u.dx.v.mc")).ToList();
                Mesure($"caméras proposées : {string.Join(", ", cams.Select(c => c.text))}");
                for (int i = 0; i < cams.Count; i++)
                {
                    var c = Boutons().Where(b => b.ClassListContains("seg-b") && b.parent?.parent?.ClassListContains("md-g2") == true && b.text != "3D" && b.text != T("u.md.haut") && !b.text.StartsWith("×") && b.text != T("u.dx.v.mc")).ElementAtOrDefault(i);
                    if (c == null) break;
                    string t = c.text;
                    yield return Agir(c, "caméra " + t); yield return Attendre(2f);
                    yield return Capturer("camera-" + Nettoyer(t));
                }
            }
            yield return Agir(Boutons().FirstOrDefault(b => b.text == "×4"), "vitesse ×4");
            float fin = Time.realtimeSinceStartup + 20 * 60; int manches = 1;
            while (Time.realtimeSinceStartup < fin && J.Courant is MatchDirect)
            {
                var suite = Bouton(T("u.md.suite"));
                var encore = Boutons().FirstOrDefault(b => b.ClassListContains("go") && b.text.StartsWith("▶"));
                if (suite != null) { yield return Capturer("match-fin-serie-" + n); yield return Agir(suite, "Suite (fin de série)"); break; }
                // P15 : un moment clé met le direct en pause ; le testeur laisse jouer (dernier choix)
                var mc = Boutons().LastOrDefault(b => b.ClassListContains("dx-ch"));
                if (mc != null) { yield return Capturer("moment-cle-" + n); yield return Agir(mc, "moment clé : " + mc.Q<Label>()?.text); continue; }
                if (encore != null)
                {
                    if (manches == 1) { yield return Capturer("match-apres-manche-" + n); if (Racine.Query(className: "pq-r").ToList().Count == 0) Constat(Genre.Confus, "après une manche regardée, aucune raison de la victoire ou de la défaite", "pq-manche"); }
                    manches++;
                    yield return Agir(encore, $"Regarder la manche {manches}");
                    var x4 = Boutons().FirstOrDefault(b => b.text == "×4");
                    if (x4 != null && !x4.ClassListContains("on")) yield return Agir(x4, "vitesse ×4");
                }
                yield return Attendre(1f);
            }
            if (J.Courant is MatchDirect && Bouton(T("u.md.suite")) == null) Constat(Genre.Blocage, "le match en direct n'est pas fini après 20 minutes");
        }

        static readonly Regex Dangereux = new Regex("Licenci|Renvo|Libér|Vendre|Vends|Refuser|Démission|Quitter|Nouvelle carrière|Supprim|Effac|Réinitialis|Simuler|Jouer|Continuer|Avancer|Menu|Paramètres|Charger|Sauvegarder", RegexOptions.IgnoreCase);

        /// <summary>L'habitué des jeux de gestion : chaque rubrique, chaque bouton, et ce qui ne réagit pas.</summary>
        IEnumerator ExplorerTout()
        {
            foreach (var cle in new[] { "squad", "tac", "train", "staff", "rec", "comp", "fin", "msg", "flux" })
            {
                yield return AllerOnglet(cle);
                yield return Capturer("explore-" + cle);
                int essais = 0, sansEffet = 0, vers = 0;
                var faits = new HashSet<string>();
                for (int i = 0; i < 60 && essais < 30; i++)
                {
                    if (Regie.Actif != cle) yield return AllerOnglet(cle);
                    var liste = Boutons().Where(b => b.enabledInHierarchy && b.GetFirstAncestorOfType<ScrollView>() != null && !b.ClassListContains("onglet") && !Dangereux.IsMatch(b.text ?? "")).ToList();
                    var b = liste.FirstOrDefault(x => !faits.Contains(Cle(x)) && !x.ClassListContains("on") && !x.ClassListContains("x")); // un onglet ou un choix déjà actif (« on », ou « x » : préréglage, titulaire déjà choisi) ne change rien : pas un constat
                    if (b == null) break;
                    faits.Add(Cle(b)); essais++;
                    string nom = string.IsNullOrWhiteSpace(b.text) ? "(bouton sans texte " + string.Join(".", b.GetClasses()) + ")" : Court(b.text);
                    string avant = Signature(); var ecranAvant = J.Courant; string ongletAvant = Regie.Actif;
                    yield return Cliquer(b, $"{T("onglet." + cle)} · {nom}", Voie.Souris);
                    yield return Attendre(.3f);
                    if (J.Courant != ecranAvant && (J.Courant?.GetType() != ecranAvant?.GetType() || Regie.Actif != ongletAvant))
                    {
                        vers++;
                        yield return Capturer($"explore-{cle}-vers-{J.Courant?.GetType().Name.ToLowerInvariant()}");
                        if (J.Courant is Reglages || Regie.Actif == null) yield return Retour();
                    }
                    else if (Signature() == avant && !ToastVisible()) { sansEffet++; Constat(Genre.Confus, $"{T("onglet." + cle)} : clic sur « {nom} » sans effet visible"); }
                }
                Mesure($"{T("onglet." + cle)} : {essais} bouton(s) essayés, {sansEffet} sans effet visible, {vers} ouvrent un autre écran");
                // la touche E doit aussi marcher ici (raccourci des habitués)
            }
            yield return AllerOnglet("home");
        }

        /* ---------- entrées réservées au profil ---------- */

        /// <summary>Une action avec les appareils du profil : souris = clic ; clavier ou manette = atteindre le bouton avec les flèches/la croix, puis Entrée/A.</summary>
        /// <summary>Le nom tapé à la manette : A sur le champ ouvre le clavier à l'écran, chaque lettre est atteinte à la croix puis tapée, puis « OK ».</summary>
        IEnumerator SaisirManette(TextField champ, string texte)
        {
            champ.Focus(); yield return null;
            yield return BoutonManette(GamepadButton.South); yield return Attendre(.4f);
            if (!ClavierEcran.Ouvert)
            {
                Constat(Genre.Blocage, "A sur le nom du manager n'ouvre pas le clavier à l'écran", "nommanette");
                yield return Saisir(champ, texte); yield break;
            }
            foreach (char c in texte)
            {
                var b = Boutons().FirstOrDefault(x => x.ClassListContains("kb-t") && x.userData is char k && char.ToUpperInvariant(k) == char.ToUpperInvariant(c));
                yield return Agir(b, "clavier à l'écran · " + c);
            }
            yield return Agir(Boutons().FirstOrDefault(x => x.ClassListContains("kb-ok")), "clavier à l'écran · OK");
            yield return Attendre(.3f);
            if (ClavierEcran.Ouvert) { Constat(Genre.Blocage, "« OK » ne ferme pas le clavier à l'écran"); ClavierEcran.Fermer(); }
            if (champ.value != texte) Constat(Genre.Blocage, $"le clavier à l'écran a tapé « {champ.value} » au lieu de « {texte} »");
            else Ecrire($"nom tapé à la manette avec le clavier à l'écran : {texte}");
        }

        IEnumerator Agir(Button b, string quoi)
        {
            actionsTotal++;
            if (b == null) { Constat(Genre.Blocage, $"je ne trouve pas « {quoi} »", "introuvable" + quoi + Ecran); yield return Cliquer(null, quoi, VoieProfil); yield break; }
            if (VoieProfil == Voie.Souris) { yield return Cliquer(b, quoi, Voie.Souris); yield break; }
            yield return Atteindre(b, VoieProfil, quoi);
            yield return Cliquer(b, quoi, VoieProfil, false);
        }

        /// <summary>
        /// Amène le focus sur le bouton avec les seules flèches (ou la croix), comme un joueur : on part de ce qui est sélectionné, on va vers le bouton,
        /// on essaie une autre direction quand le focus ne bouge plus. Bouton jamais atteint = blocage (puis focus forcé pour que la partie continue).
        /// </summary>
        IEnumerator Atteindre(Button cible, Voie v, string quoi)
        {
            var f = Focus();
            if (f == cible) yield break;
            if (f == null)
            {
                yield return Direction(v, 1);
                f = Focus();
                if (f == null)
                {
                    Constat(Genre.Blocage, $"rien n'est sélectionné à l'arrivée sur l'écran et la {(v == Voie.Manette ? "croix" : "flèche")} ne sélectionne rien : impossible d'atteindre « {quoi} » sans souris", "rienfocus-" + Ecran);
                    replis++; cible.Focus(); yield return null; yield break;
                }
            }
            var tentes = new HashSet<(VisualElement, int)>();
            for (int pas = 0; pas < 45; pas++)
            {
                f = Focus();
                if (f == cible) { deplacements += pas; if (pas > 12) Constat(Genre.Confus, $"« {quoi} » demande {pas} appuis de {(v == Voie.Manette ? "croix" : "flèche")}", "loin-" + quoi); yield break; }
                if (f == null || cible.panel == null) break;
                var sv = cible.GetFirstAncestorOfType<ScrollView>();
                if (sv != null && sv.panel != null && f.GetFirstAncestorOfType<ScrollView>() == sv) sv.ScrollTo(f);
                var d = cible.worldBound.center - f.worldBound.center; // y vers le bas
                bool bouge = false;
                foreach (var dir in Ordre(d))
                {
                    if (!tentes.Add((f, dir))) continue;
                    yield return Direction(v, dir);
                    var g = Focus();
                    if (g != null && g != f) { bouge = true; break; }
                }
                if (!bouge) break;
            }
            if (Focus() == cible) yield break;
            Constat(Genre.Blocage, $"« {quoi} » inatteignable à la {(v == Voie.Manette ? "manette" : "flèche du clavier")} (focus bloqué sur {Decrire(Focus())})", "inatteignable-" + quoi + Ecran);
            replis++; cible.Focus(); yield return null;
        }

        /// <summary>0 haut, 1 bas, 2 gauche, 3 droite, de la meilleure à la pire pour aller dans la direction d.</summary>
        static IEnumerable<int> Ordre(Vector2 d)
        {
            int v = d.y < 0 ? 0 : 1, h = d.x < 0 ? 2 : 3;
            bool vert = Mathf.Abs(d.y) > 6 && (Mathf.Abs(d.y) >= Mathf.Abs(d.x) * .5f || Mathf.Abs(d.x) < 6);
            if (vert) { yield return v; if (Mathf.Abs(d.x) > 6) yield return h; }
            else { yield return h; if (Mathf.Abs(d.y) > 6) yield return v; }
            for (int i = 0; i < 4; i++) yield return i;
        }

        IEnumerator Direction(Voie v, int dir)
        {
            if (v == Voie.Manette)
                yield return BoutonManette(dir == 0 ? GamepadButton.DpadUp : dir == 1 ? GamepadButton.DpadDown : dir == 2 ? GamepadButton.DpadLeft : GamepadButton.DpadRight);
            else
                yield return Touche(dir == 0 ? Key.UpArrow : dir == 1 ? Key.DownArrow : dir == 2 ? Key.LeftArrow : Key.RightArrow);
            yield return null; yield return null;
        }

        IEnumerator Retour()
        {
            actionsTotal++;
            if (VoieProfil == Voie.Manette) yield return BoutonManette(GamepadButton.East); else yield return Touche(Key.Escape);
            yield return Attendre(.4f);
        }

        /// <summary>Change de rubrique : clic sur l'onglet (souris), sinon E/RB jusqu'à la bonne (comme un joueur sans souris).</summary>
        IEnumerator AllerOnglet(string cle)
        {
            if (Regie.Actif == cle) yield break;
            if (Regie.Actif == null && !(J.Courant is Bureau))
            {
                // hors de la Régie (match, bilan, réglages) : retour d'abord
                if (VoieProfil == Voie.Souris) { var o = Onglet(cle); if (o != null) { yield return Agir(o, "onglet " + T("onglet." + cle)); yield break; } }
                yield return Retour();
                if (Regie.Actif == null && J.Courant is Accueil) { Constat(Genre.Confus, $"le retour depuis {Ecran} ramène à l'accueil, pas à la carrière"); var rep = Bouton(T("u.acc.reprendre")); if (rep != null) yield return Agir(rep, "Reprendre"); }
            }
            if (VoieProfil == Voie.Souris) { yield return Agir(Onglet(cle), "onglet " + T("onglet." + cle)); yield break; }
            // d'abord la rubrique (RB à la manette, touche 1-5 au clavier), puis le sous-onglet (RT / E)
            int rc = Regie.RubDe(cle);
            for (int i = 0; i < 6 && Regie.Actif != null && Regie.RubDe(Regie.Actif) != rc; i++)
            {
                actionsTotal++;
                if (VoieProfil == Voie.Manette) yield return BoutonManette(GamepadButton.RightShoulder); else yield return Touche(Key.Digit1 + rc);
                parVoie[VoieProfil]++;
                yield return Attendre(.35f);
            }
            for (int i = 0; i < 6 && Regie.Actif != null && Regie.Actif != cle; i++)
            {
                actionsTotal++;
                if (VoieProfil == Voie.Manette) yield return BoutonManette(GamepadButton.RightTrigger); else yield return Touche(Key.E);
                parVoie[VoieProfil]++;
                yield return Attendre(.35f);
            }
            if (Regie.Actif != cle) { Constat(Genre.Blocage, $"impossible d'ouvrir l'onglet {T("onglet." + cle)} sans souris (on est sur {Ecran})", "onglet-" + cle); Regie.Ouvrir(cle); yield return Attendre(.3f); }
        }

        /* ---------- ce que voit le testeur ---------- */

        string Signature()
        {
            var sb = new StringBuilder(J.Courant?.GetType().Name);
            foreach (var te in Racine.Query<TextElement>().ToList())
                if (te.visible && te.resolvedStyle.display != DisplayStyle.None && !(te is Compteur)) sb.Append('|').Append(te.text).Append(te.ClassListContains("on") || te.ClassListContains("x") || te.ClassListContains("choisi") ? "*" : ""); // « x » / « choisi » : sélection (Tactique, préréglages)
            sb.Append("#on").Append(Racine.Query(className: "on").ToList().Count);
            return sb.ToString();
        }

        bool ToastVisible() => Racine.Query<Label>(className: "toast").ToList().Any(t => t.ClassListContains("vu"));

        static string Cle(Button b) => (b.text ?? "") + "§" + string.Join(".", b.GetClasses()) + "§" + Mathf.RoundToInt(b.worldBound.x / 8) + "," + Mathf.RoundToInt(b.worldBound.y / 8);

        static string Decrire(VisualElement e) => e == null ? "rien" : e is Button b && !string.IsNullOrWhiteSpace(b.text) ? "« " + Court(b.text) + " »" : e.GetType().Name + (e.GetClasses().Any() ? "." + string.Join(".", e.GetClasses()) : "");

        static readonly Regex NomPropre = new Regex(@"^\p{Lu}[\p{L}'’-]+( \p{Lu}[\p{L}'’-]+){1,2}$");
        static readonly Regex Francais = new Regex(@"[àâçéèêëîïôûùœ]|\b(le|la|les|des|du|une|et|pour|avec|sans|semaine|équipe|saison|joueurs?|contrat|victoire|défaite|aucun|prochain|manche|série|budget restant)\b", RegexOptions.IgnoreCase);

        /// <summary>Anglophone : textes de l'écran restés en français (noms propres exclus autant que possible : un seul mot capitalisé ne compte pas).</summary>
        void TextesFrancais()
        {
            foreach (var te in Racine.Query<TextElement>().ToList())
            {
                if (!te.visible || te.resolvedStyle.display == DisplayStyle.None || string.IsNullOrWhiteSpace(te.text)) continue;
                string t = te.text.Trim();
                if (!t.Contains(' ') && t.Length > 0 && char.IsUpper(t[0])) continue;
                if (NomPropre.IsMatch(t)) continue; // « Tom Lefèvre » : un nom de personne n'a pas à être traduit
                if (!Francais.IsMatch(t)) continue;
                Constat(Genre.Confus, "texte resté en français : " + Court(t), "fr§" + Court(t));
            }
        }

        IEnumerator FinTesteur()
        {
            Mesure($"actions : {actionsTotal} · souris {parVoie[Voie.Souris]} · clavier {parVoie[Voie.Clavier]} · manette {parVoie[Voie.Manette]} · appuis de navigation {deplacements} · replis {replis} (dont {replisSansFocus} fenêtre sans focus, limite de l'outil)");
            var sb = new StringBuilder();
            sb.AppendLine($"# Testeur simulé « {ProfilTesteur} » · Kickdrive Manager {Application.version} · langue {Langue.Code} · {Screen.width}x{Screen.height}");
            sb.AppendLine($"Erreurs du jeu : {erreurs} · constats : {constats.Count(c => c.g == Genre.Bug)} bug(s), {constats.Count(c => c.g == Genre.Confus)} écran(s) confus, {constats.Count(c => c.g == Genre.Blocage)} blocage(s)");
            sb.AppendLine();
            sb.AppendLine("## Mesures");
            foreach (var m in mesures) sb.AppendLine("- " + m);
            foreach (var g in new[] { Genre.Blocage, Genre.Bug, Genre.Confus })
            {
                sb.AppendLine(); sb.AppendLine("## " + (g == Genre.Blocage ? "Blocages" : g == Genre.Bug ? "Bugs" : "Écrans confus"));
                foreach (var c in constats.Where(c => c.g == g)) sb.AppendLine($"- [{c.ecran}] {c.texte}");
            }
            File.WriteAllText(Path.Combine(Dossier, $"constats-{ProfilTesteur}.txt"), sb.ToString());
            yield return Finir();
        }
    }
}
