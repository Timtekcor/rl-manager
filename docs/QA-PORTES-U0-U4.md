# QA des portes U0, U3 et U4 de la version Unity (8 déc. 2026, ticket #367)

Campagne faite par Claude sur le PC de Tim, à la place de Charlo (consigne #312, commentaire du 8 déc. 14 h 34). Elle donne les **preuves** ; c'est Tim qui coche les cases de #367. Aucune règle de jeu n'a changé et `unity/Assets/Jeu/Coeur/` n'a pas été touché.

## Machine de test

| | |
|---|---|
| Processeur | AMD Ryzen 7 9800X3D, 8 cœurs / 16 fils |
| Cartes graphiques | AMD Radeon RX 9070 XT (pilote 32.0.32029.2010) et **AMD Radeon Graphics intégrée** au processeur (2 unités de calcul, pilote 32.0.21045.29003) |
| Mémoire | 31,1 Go |
| Système | Windows 11 Famille 10.0.26300 |
| Outils | Unity 6000.3.30f1 (6.3 LTS), .NET SDK 8.0.428, Git 2.56.1 + Git LFS 3.8.1, Node 26.14.0 |

## Porte U0 · le projet s'ouvre dans un clone neuf : **validée**

Clone neuf de `main` (49c3ce3) dans `Desktop\Timclaude\verif-portes\rl-manager`, à côté du dépôt de travail de Tim, qui n'a pas été touché.

| Étape | Résultat | Durée |
|---|---|---|
| `git clone` + `git lfs pull` | OK | 11,5 s |
| Première ouverture (`-batchmode -quit`, import et compilation) | code 0 ; **0 erreur, 0 avertissement** de compilation dans les assemblies du jeu (`Kickdrive.Coeur`, `Kickdrive.Spectacle`, `Kickdrive.Ecrans`, `Kickdrive.Ecrans.Editeur`) | 1 min 04 s |
| Tests EditMode (`-runTests -testPlatform EditMode`) | code 0, **0 test** : il n'existe pas encore de dossier `unity/Assets/Tests/` | 9 s |
| Construction Windows (`-executeMethod Kickdrive.Ecrans.Editeur.Construire.Windows`) | « Build Finished, Result: Success », 0 erreur | 53 s (19 s ensuite) |
| Taille | `KickdriveManager.exe` 667 136 octets ; dossier du jeu 99,7 Mo (37,2 Mo zippé, sans le dossier `…_DoNotShip`) | |
| `dotnet test unity/Tests/Coeur.Tests` | **17 réussis sur 17** | 4 s (7 s avec la compilation) |

Remarque (ticket #372) : chaque construction réécrit `Assets/Scenes/Jeu.unity` avec de nouveaux identifiants (≈ 226 lignes), et la première ouverture fait passer `PC_RPAsset.asset` en version 13 : la copie de travail est « modifiée » après une construction. Ces fichiers ne sont pas dans cette PR.

## Porte U2 · carrière, 0.3.0 : **validée par dérogation de Tim (8 déc. 2026, 23 h 12)**

Preuve technique : `CarriereTests` (3 carrières identiques au navigateur sur 2 saisons, sauvegarde au caractère près). Non fait : la session avec 5 testeurs extérieurs (#324), reportée à la QA de l'Alpha. Le kit est prêt (voir plus bas).

## Porte U3 · une saison complète à la souris, au clavier et à la manette : **validée (8 déc., écrans manquants portés, écarts #369 à #372 corrigés)**

> **Validation par dérogation de Tim (8 déc. 2026, 23 h 11)** : la porte U3 est validée **sans l'essai avec une vraie manette branchée**. Couvert : manette simulée par l'Input System (autopilote et testeur manette, #391 : un seul blocage restant, la saisie du nom sans clavier à l'écran). À refaire avec une vraie manette pendant la QA de l'Alpha.

### Reprise du 8 déc. (soir) : écrans portés et QA finale sur `main` (b250760)

Écrans de la référence ajoutés à Unity (#371), chacun avec captures FR/EN dans `captures/unity/u3e-*.jpg` et une visite de l'autopilote :

| Écran | PR |
|---|---|
| Club › Installations | #374 |
| Fiche joueur complète (Garage, Recrutement) | #377 |
| Carte « Premiers pas » du Bureau | #380 |
| Club › Boutique et Concession | #381 |
| Profil (accueil, en-tête) | #382 |
| Garage : vue Liste, glisser-déposer d'un remplaçant (souris), même action au clavier et à la manette | #383 |

Correctifs :
- #369, débordements (#379) : plus de sigle dans les écussons de moins de 24 px, la ligne « rôle · âge » du Garage passe à la ligne, le nom sur le terrain de la Tactique a un fond.
- #370, anglais (#384) : rôles, attributs, semaines du calendrier, postes du staff, jours et activités d'entraînement passent par des clés. Les données de la sauvegarde ne changent pas.
- #372, la construction ne réécrit plus `Jeu.unity` (#378) : `git status` reste propre après une construction.

| QA finale sur `main` (b250760) | Français | Anglais |
|---|---|---|
| Code de sortie | **0** | **0** |
| Erreurs ou exceptions du jeu | **0** | **0** |
| Écarts relevés (textes coupés, clés brutes, sigles) | **0** | **0** |
| Actions souris / clavier / manette | 52 / 47 / 38 | 52 / 47 / 38 |
| Actions sans effet (repli) | 0 | 0 |
| Captures | 56 | 57 |
| Durée | 3 min 16 s | 3 min 16 s |

Également sur `main` : construction avec 0 erreur et 0 avertissement C# ; `dotnet test unity/Tests/Coeur.Tests` 19/19. Journaux : `captures/unity/qa/journal-u3-fr.txt` et `journal-u3-en.txt`.

Comparaison avec la référence du navigateur (`node tests/captures.js`, 1600 px, FR et EN) : tous les écrans de la référence hors mode Cartes existent dans Unity.

Différences qui restent, sans ticket bloquant :
- ~~l'en-tête Unity a 9 onglets à plat au lieu de 5 rubriques avec sous-onglets, et pas d'icônes~~ : icônes (#401), puis 5 rubriques avec sous-onglets (#410) ;
- ~~l'entraînement individuel (« Entraîner », 24 h) et la modification du visage ne sont pas portés~~ : portés (#402, #403) ;
- ~~la livrée équipée n'apparaît pas encore sur les voitures du match 3D~~ : visible sur les voitures (#404) ;
- l'écusson choisi dans le Profil n'est repris que dans l'en-tête, le Bureau et l'accueil ;
- en anglais, les messages écrits par le cœur (propriétaire, actualité) restent en français, comme dans le navigateur : il faudrait des messages par clé dans le cœur.

Reste à faire par une personne : vérifier une partie avec une **vraie manette** branchée.

### Clavier à l'écran et en-tête en 5 rubriques (8 déc., nuit) : sur `main` (4e918fa)

- **#408, clavier à l'écran** : A sur un champ de texte (nom du manager, nom du club) ouvre un clavier à la croix, AZERTY avec accents en français, QWERTY en anglais. X tape un espace, Y efface, Start ou « OK » valide, B ferme en gardant le texte. Le dernier blocage du testeur manette (#391 : saisie du nom sans clavier) est levé.
- **#410, en-tête en 5 rubriques** comme le navigateur : Bureau, Équipe, Mercato, Saison, Club, chacune avec ses sous-onglets et un fil d'Ariane « Rubrique · Onglet ». Raccourcis : 1 à 5 (rubrique), Q/E (sous-onglet), LB/RB (rubrique), LT/RT (sous-onglet). Une rubrique revient sur son dernier sous-onglet vu.

Testeurs simulés relancés sur `main` (4e918fa), 1600 × 900 en fenêtre :

| | Testeur manette (FR) | Testeur clavier, anglophone (EN) |
|---|---|---|
| Erreurs du jeu | **0** | **0** |
| Blocages | **0** (le nom « Testeur » est tapé au clavier à l'écran) | **0** |
| Bugs | 0 | 0 |
| Écrans confus | 0 | 30, tous des textes écrits par le cœur restés en français (voir plus haut, comme dans le navigateur) |
| Premier match atteint | 19 actions, 48 s | 19 actions, 47 s |
| Saison 1 finie | 75 actions, 190 s | 66 actions, 180 s |
| Actions | 79, toutes à la manette | 68, dont 59 au clavier, 0 à la souris |

Un premier passage, pendant qu'un autre jeu avait le premier plan, a relevé 1 et 17 « blocages », tous marqués « fenêtre sans focus » : sans le focus, UI Toolkit ignore les touches simulées (limite de l'outil). Relancés fenêtre au premier plan : 0 et 0.

L'autopilote (validation de #410 sur `main` à jour, avec #408) : 0 erreur en français et en anglais ; raccourcis E, Q, 2, 1, RB, RT et LB vérifiés.

### Premier passage (8 déc., matin)

### L'outil

`KickdriveManager.exe -autopilote <dossier> -langue fr|en` (fichier `unity/Assets/Jeu/Ecrans/Autopilote.cs`, mode d'emploi dans `unity/README.md`). Il passe par les **mêmes chemins qu'un joueur** : souris, clavier et manette virtuels de l'Input System (le jeu est en « Input System seulement »), donc clic du pointeur sur l'élément à l'écran, Entrée et bouton A (validation de navigation d'UI Toolkit), flèches, Échap, Q/E, LB/RB, Start et B (`Jeu.Update`). Chaque action est vérifiée (le bouton visé doit recevoir le clic) ; une action sans effet compte comme une erreur. Il écoute `Application.logMessageReceived` et contrôle chaque écran : clés de traduction brutes, `{valeurs}` non remplacées, textes coupés ou hors de l'écran. Il joue dans un dossier de sauvegarde à part (la vraie partie n'est jamais touchée) et quitte avec le code 0 seulement sans erreur.

### Le parcours (identique en français et en anglais)

Accueil (flèche droite entre les tuiles) › création de carrière en 4 étapes (région, 3e club, négociation, signature) › Bureau › **chaque rubrique** : Garage (Attributs, Saison, Contrat), Tactique, Entraînement, Staff, Recrutement (Recherche, Suivis, Réseau, Contrats), Compétition (Tournoi, Classement, Calendrier, Résultats, Monde), Finances, Messages › raccourcis E/Q et RB/LB › Réglages par Start (Sauvegarde, Affichage, Crédits) et retour par B › **match en direct en 3D** jusqu'au bout de la série (vue de haut puis 3D, caméra derrière un joueur, ×4, 3 manches) › bilan de série (par Entrée, clic, bouton A ou Échap) › en semaine 11 : Menu › Charger › Reprendre, **partie rechargée identique au caractère près** › le reste de la saison (semaines, séries simulées, matchs) › **saison 2 semaine 1** › Messages (objectif de saison) et Compétition (bilan).

| Passage final (build de cette PR) | Français | Anglais |
|---|---|---|
| Code de sortie | **0** | **0** |
| Erreurs ou exceptions du jeu | **0** | **0** |
| Actions souris / clavier / manette | 35 / 32 / 28 | 35 / 32 / 28 |
| Actions sans effet (repli) | 0 | 0 |
| Captures | 40 | 40 |
| Durée | 2 min 53 s | 2 min 53 s |

Journaux et captures : `captures/unity/qa/` (`journal-fr.txt`, `journal-en.txt`, `fr-*.jpg`, `en-*.jpg`, 1120 × 630, jpg compressé).

Limite de l'outil : les champs de texte d'UI Toolkit reçoivent les caractères du système (événements IMGUI), pas de l'Input System ; l'outil fixe donc la valeur du nom de manager au lieu de la taper. La saisie au vrai clavier n'est pas couverte, ni une vraie manette branchée (les deux passent par les mêmes actions d'Input System que les appareils virtuels).

### Bugs trouvés et corrigés dans cette PR

1. **Stade 3D vide après une manche** (`Spectacle/Stade3D.cs`) : avec la caméra derrière un joueur, l'écran d'après-manche n'affichait qu'un fond bleu et les noms des joueurs. Cause : à l'engagement, la voiture du fond est collée à son mur et la caméra, placée 14 m derrière elle, passait derrière le mur de l'arène. Correctif : la caméra suiveuse reste dans l'arène (2 lignes). Vérifié : `fr-33-match-apres-manche.jpg` montre le stade (avant le correctif : fond bleu vide).
2. **« Indemnité de départ » débordait de sa tuile** (Garage › Contrat) : le libellé passe à la ligne (`Kickdrive.uss`, `.gx-stat > .tiny`).
3. **« Rating » coupé** dans le tableau des joueurs après une manche (anglais) : colonnes de 36 à 44 px (`.md-num`).

### Écarts restants avec la référence du navigateur (35 captures `node tests/captures.js`, 1600 px, FR et EN)

- #369 : petits débordements (sigles des écussons de 12 px, « Ancre défensive · 21 ans » au Garage, étiquettes sur le rond central de la Tactique).
- #370 : en anglais, rôles, attributs, semaines du calendrier (« Intersaison »…) et messages écrits par le cœur restent en français, **comme dans le navigateur** (pas un écart du portage, suite de P2 #316).
- #371 : écrans de la référence absents dans Unity : carte « Premiers pas » du Bureau, Installations, Boutique et concession, Profil (tuile « bientôt »), fiche joueur complète, vue Liste et glisser-déposer du Garage.
- Différences voulues, non comptées : l'en-tête Unity a 9 onglets à plat au lieu de 5 rubriques et sous-onglets (porté depuis, #410) ; l'accueil a une autre mise en page des tuiles ; le mode Cartes est après la 1.0.
- Aucune clé de traduction brute ni `{valeur}` non remplacée trouvée dans les 80 écrans contrôlés.

## Porte U4 · match complet et mesure : **match validé ; 60 images/s en 1080p sur le GPU intégré en qualité Bas (8 déc. soir)**

> Mise à jour du 8 déc. (nuit) : rien n'a changé pour la mesure depuis #400. La livrée équipée sur les voitures du match 3D (#404, finitions Chrome, Perle, Satin) ne change que les réglages de métal et de brillance du matériau déjà en place (pas de nouvelle mesure). Le match complet reste regardé jusqu'au bout par l'autopilote (validation de #410 sur `main` à jour) : 0 erreur, 0 exception, en français et en anglais. Restent pour U4 : la mesure sur un **vrai PC modeste** ou un Steam Deck, par les testeurs (#324).

### Niveaux de qualité Bas, Moyen, Haut (8 déc. soir, ticket #367)

Trois niveaux de qualité d'Unity, chacun avec son URP (`Assets/Settings/Bas_RPAsset`, `Moyen_RPAsset`, `PC_RPAsset` pour Haut), choisis dans **Réglages › Affichage › Qualité graphique** (`Spectacle/Qualite.cs`). Au premier lancement : **Bas** si la carte graphique est faible (GPU intégré Radeon Graphics/Vega, Intel UHD/Iris, ou moins de 3 Go), **Haut** sinon ; ensuite le choix du joueur est gardé.

| | Bas | Moyen | Haut (rendu d'origine) |
|---|---|---|---|
| Résolution de rendu du stade | 67 % | 85 % | 100 % |
| MSAA de l'image du stade | aucun | ×2 | ×4 |
| Anticrénelage d'après-rendu | FXAA | SMAA moyen | SMAA haut |
| Occlusion ambiante (SSAO) | non | non | oui |
| Copies de profondeur et de couleur | non | non | oui |
| Ombres du soleil | nettes, 1 cascade, 1024 px, 200 m | douces, 2 cascades, 2048 px, 260 m | douces hautes, 4 cascades, 2048 px, 260 m |
| Bloom | ¼ de résolution, 4 passes | ¼, 4 passes | ½, 6 passes, filtrage haute qualité |
| Filtrage anisotrope | non | par texture | forcé |

Dans les trois niveaux, la **caméra des menus est éteinte** : elle ne voyait rien (l'interface efface l'écran elle-même) mais coûtait à chaque image une passe d'URP plein écran (SSAO, copies de profondeur et de couleur). Le rendu ne change pas (captures `captures/unity/u4-perf-*.jpg`).

Mesure `-mesure 20`, match en direct en 3D, **1920 × 1080 en fenêtre** (pour ne pas prendre l'écran de Tim ; mêmes chiffres qu'en plein écran avant le changement : 46,3 / 44,3 contre 46,5 / 44,6), `-qualite bas|moyen|haut` :

| GPU | Niveau | Moyenne avant | 1 % bas avant | Moyenne après | **1 % bas après** |
|---|---|---|---|---|---|
| Radeon Graphics intégré (2 unités de calcul) | Bas | 46,3 | 44,3 | 185,1 | **167,0** |
| | Moyen | | | 106,6 | **96,4** |
| | Haut | | | 53,1 | 50,7 |
| | (sans `-qualite` : Bas choisi seul) | | | 184,7 | 169,0 |
| RX 9070 XT | Haut | 1 152,9 | 643,3 | 1 296,6 | **638,4** |
| | Moyen | | | 1 476,1 | 653,3 |
| | Bas | | | 1 752,0 | 697,7 |
| | (sans `-qualite` : Haut choisi seul) | | | 1 306,8 | 662,0 |

Sur le GPU intégré, Bas tient **167 images/s au 1 % le plus lent** en 1080p (objectif 60) et Moyen 96 : la marge couvre un PC plus faible et le Steam Deck (30 visés). Haut garde le rendu d'origine sur la RX 9070 XT (même image, 1 % bas inchangé à la mesure près). Le jeu sur un **vrai PC modeste** reste à mesurer par les testeurs (#324, kit `mesurer-images-par-seconde.bat`).

### Premier passage (8 déc., avant les niveaux de qualité)

### Match complet en 3D

Pendant chaque passage de l'autopilote, la première série du joueur est regardée en 3D **jusqu'à la fin** (3 manches, vue de haut puis 3D, caméra diffusion et caméra joueur, ×4) : **0 erreur, 0 exception** dans le journal, en français et en anglais. Les 9 lancements de mesure (`-ecran match -onglet live`, 30 s chacun) n'ont journalisé aucune exception non plus. Seul message d'erreur du pilote graphique, dans 4 lancements sur 9 : « D3D12PipelineLibrary must be recreated due to invalid disk cache » (cache de shaders de Direct3D 12 reconstruit au lancement, sans effet visible).

### Images par seconde, match en direct en 3D, 1920 × 1080 plein écran

Mesure `-mesure 20` (20 s mesurées sur 30, synchro verticale coupée, sans limite d'images). « 1 % bas » = images/s de l'image au 99e centile de durée.

| Configuration | Moyenne | 1 % le plus lent | Image la plus lente |
|---|---|---|---|
| RX 9070 XT, 16 fils | **999** | **699** | 3,8 ms |
| RX 9070 XT, **2 cœurs** (affinité 0x3) | **537** | **220** | 15,4 ms |
| **GPU intégré** (Radeon Graphics, 2 unités de calcul), 16 fils | **46,5** | **44,6** | 41,5 ms |
| GPU intégré, 2 cœurs | **46,4** | **44,2** | 23,2 ms |
| GPU intégré, 1280 × 720 | **92,6** | **88,4** | 20,5 ms |

- Niveau de qualité : le `.exe` Windows n'a **qu'un seul niveau** (« PC ») ; le niveau « Mobile » est exclu de la plateforme Windows dans `QualitySettings.asset`. La mesure « qualité la plus basse » n'est donc pas possible sans ajouter un niveau (l'option `-qualite n` ajoutée pour la mesure le confirme : elle reste sur « PC »).
- Lecture : sur le GPU intégré, le jeu est **limité par le GPU** (2 fois plus d'images en 720p, aucun changement avec 2 cœurs). Ce GPU de 2 unités de calcul est nettement plus faible qu'un « PC modeste » de jeu (une carte d'entrée de gamme a 5 à 10 fois plus de puissance) : 46 images/s y est un plancher, pas la mesure de la porte. Le processeur limité à 2 cœurs garde plus de 200 images/s : le processeur n'est pas le problème.
- **La case « 60 images/s en 1080p sur un PC modeste » reste à prouver** sur une vraie machine modeste ou un Steam Deck : c'est ce que mesure le kit des testeurs (#324, ci-dessous). Si la cible doit tenir sur un GPU intégré, il faudra un niveau de qualité plus léger (ticket à ouvrir par Tim si besoin).

## Kit des testeurs (#324, préparation seulement)

Dossier `C:\Users\timot\Desktop\Timclaude\tests-joueurs\` (hors du dépôt) :
- `KickdriveManager-windows.zip` (37,2 Mo) : la build de cette PR, avec la fiche et le script de mesure dedans ;
- `FICHE-TESTEUR.md` : installer, lancer, 30 minutes sans aide, les 6 questions de `docs/TESTS-JOUEURS.md`, les notes, et comment relever les images/s ;
- `mesurer-images-par-seconde.bat` : 30 s de match en 3D en 1080p plein écran puis `mesure.png.fps.txt` (moyenne et 1 % bas). Vérifié depuis le zip extrait.

Reste à Charlo : trouver les 5 testeurs.

## Refaire cette QA

```
dotnet test unity/Tests/Coeur.Tests
Unity.exe -batchmode -quit -projectPath unity -executeMethod Kickdrive.Ecrans.Editeur.Construire.Windows -logFile build.log
unity\Builds\Windows\KickdriveManager.exe -screen-width 1600 -screen-height 900 -screen-fullscreen 0 -autopilote qa -langue fr
unity\Builds\Windows\KickdriveManager.exe -screen-width 1600 -screen-height 900 -screen-fullscreen 0 -autopilote qa -langue en
unity\Builds\Windows\KickdriveManager.exe -screen-width 1920 -screen-height 1080 -screen-fullscreen 1 -capture m.png -ecran match -onglet live -attente 30 -mesure 20 [-force-device-index 1] [-qualite bas|moyen|haut]
```
