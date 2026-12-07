# Organisation de RL Manager : les parties du jeu, leur état, leur maturité

Point fait le 7 décembre 2026 sur `main` (commit `376efa9`, après la PR #255). Ticket #256.
À lire avant de commencer une tâche : il dit **où** se trouve chaque chose, **qui** y touche et **ce qui reste à faire**.

## En une minute

Le jeu marche et il est bien testé, mais le code a grandi trop vite (167 commits en 3 jours, 127 PR fusionnées).
Le rangement en fichiers de la PR #93 a été un bon début, mais plusieurs fichiers sont devenus des fourre-tout :

- `js/interface.js` (124 Ko) contient presque tous les écrans de la carrière, la boutique, la concession, le profil, la liste d'amis et les fenêtres.
- `js/ecran-match.js` (48 Ko) ne contient pas que l'écran du match : aussi l'accueil, la création de carrière, les paramètres, **tous les clics du jeu** et le démarrage.
- `js/match3d.js` (125 Ko) mélange le dessin 3D et la chorégraphie (physique du ballon, trajets des voitures).
- `js/donnees.js` mélange les données, les calculs sur les joueurs **et** une partie de l'économie (salaires, prix, budgets).
- `js/sons.js` contient aussi les visages des joueurs (`FACES`, `toonify`, `faceModal`), qui n'ont rien à voir avec le son.
- Le mode Cartes (`js/cartes.js`, 87 Ko) est un deuxième jeu entier dans un seul fichier.

Résultat : pour une même tâche on touche souvent 3 ou 4 fichiers, et deux personnes qui travaillent en même temps se marchent dessus (surtout dans `interface.js` et `jeu.css`).

**Recommandation principale** : ranger le code en 6 parties (ci-dessous), avec une règle simple de qui a le droit d'appeler qui, puis déplacer le code par petites PR **sans rien changer à son fonctionnement**.

## Les 6 parties du jeu

| Partie | Ce qu'elle fait | Fichiers aujourd'hui | Maturité |
|---|---|---|---|
| **1. Moteur de match** | Simule un match à partir des joueurs, de la tactique et du staff. Aucun affichage. | `js/moteur.js` | ●●●●○ 4/5 |
| **2. Carrière (monde, saison, économie)** | Clubs, joueurs, calendrier, tournois, semaine, argent, mercato, propriétaire, sauvegarde. | `js/donnees.js`, `js/monde.js`, `js/saison.js`, `js/installations.js`, `js/bilan-saison.js` | ●●●○○ 3/5 |
| **3. Spectacle du match** | Ce qu'on voit et entend pendant le match : 3D, vue 2D, sons, voix, commentaire, musique. | `js/match3d.js`, `js/vue2d.js`, `js/sons.js`, `js/voix/`, `js/musique/` | ●●●○○ 3/5 |
| **4. Interfaces (écrans)** | Tous les écrans et menus : accueil, création, Bureau, Équipe, Mercato, Saison, Club, fenêtres, tutoriel. | `js/interface.js`, `js/ecran-match.js`, `js/tutoriel.js`, `css/jeu.css` | ●●○○○ 2/5 |
| **5. Mode Cartes (multijoueur)** | Packs, collection, chimie, divisions, coupe, draft, évolutions, jeu en ligne. | `js/cartes.js`, `js/pack.js`, `js/pack-son.js`, `js/enligne.js`, `css/cartes.css`, `css/pack.css`, `supabase/` | ●●●○○ 3/5 |
| **6. Outils et livraison** | Tests, fusion automatique, rapport d'équilibrage, .exe Windows, site, suivi, Discord. | `tests/`, `.github/`, `site/`, `suivi.html` | ●●●●○ 4/5 |

### Échelle de maturité

1. **Prototype** : ça existe, ça casse facilement.
2. **Jouable** : ça marche, mais c'est fragile ou mal rangé ; on a peur d'y toucher.
3. **Stable** : ça marche, un test automatique le vérifie ; le rangement reste à revoir.
4. **Solide** : testé, mesuré (équilibrage), séparé du reste, documenté.
5. **Fini** : prêt pour une sortie publique, plus que du réglage.

## Le point sur chaque partie

### 1. Moteur de match · 4/5 · Solide

- **Où** : `js/moteur.js` (17 Ko) : `class Game`, `playGame`, `simSeries`, `postGame`, `aiAdjust`, poids des actions (`PROG_W`, `SHOT_W`…). Les attributs et rôles (`AK`, `ROLES`, `ovr`, `teamOvr`) sont dans `js/donnees.js`.
- **État** : bon. Pas d'affichage dedans. Stats calées sur le RLCS (≈2,2 buts par équipe et par manche en 3c3, 2c2 et 1c1, 6,5 tirs cadrés, 2,5 démos). Formats 3c3, 2c2, 1c1. Vérifié par `tests/test-saison.js` (bornes) et par le rapport d'équilibrage sur les PR `majeur`.
- **Problèmes** :
  - Il lit directement la carrière (`S.user`, `S.picks`, `S.form`, `skillOf`) : impossible de l'utiliser proprement ailleurs. Le mode Cartes doit « brancher un faux monde » dans `S` le temps d'un match.
  - Pas de remplacement de joueur pendant un match (bloque le banc du mode Cartes).
  - Les graines fixes du test-saison sont au bord des bornes : la moindre modif peut faire échouer le test par hasard.
- **Recommandations** :
  1. Faire passer au moteur tout ce dont il a besoin en paramètre (équipe du joueur, compos, niveau du staff) au lieu de lire `S`. Ensuite le mode Cartes n'a plus besoin de son « mini-monde ».
  2. Regrouper `AK`, `ROLES`, `ovr`, `teamOvr`, `trioSyn` avec le moteur (`js/moteur/`).
  3. Passer le test-saison sur plus de graines (12 au lieu de 3) et regarder les moyennes.
- **Responsable** : Tim (zone `majeur`).

### 2. Carrière : monde, saison, économie, sauvegarde · 3/5 · Stable

- **Où** :
  - `js/donnees.js` : outils (`$`, `rnd`, `esc`), données (attributs, calendrier `CAL`, gains `PRIZE`, sponsors, améliorations `UPG`), calculs sur les joueurs **et** économie (`value`, `ask`, `budgetFor`, `sign`).
  - `js/monde.js` : vrais clubs et joueurs (`REAL`), création du monde (`newWorld`).
  - `js/saison.js` (34 Ko) : tournois, semaine (`weekly`), résultats (`applyResults`), mercato des clubs IA (`aiMarket`), propriétaire et contrat du manager, licenciement, début de partie, **sauvegarde**.
  - `js/installations.js`, `js/bilan-saison.js` : ajouts récents (#236, #238).
- **État** : la boucle de jeu tourne sur plusieurs saisons sans faillite (aide de la ligue #245), objectifs du propriétaire réalistes (≈74 % de réussite), sauvegarde avec copie de secours (testée). Le test-saison surveille budget et note moyenne.
- **Problèmes** :
  - L'économie est éclatée entre `donnees.js` et `saison.js` : difficile de voir d'un coup d'œil comment l'argent entre et sort.
  - `saison.js` fait trop de choses (tournois + argent + propriétaire + sauvegarde).
  - Beaucoup de systèmes ajoutés le 7 déc. (installations, bilan, objectifs, contrat) n'ont pas encore de test à eux.
  - La sauvegarde est éparpillée : `rlm-save-v1` dans `saison.js`, mais aussi le profil, les amis, les visages, la vue 2D et le mode Cartes qui écrivent chacun dans le navigateur depuis leur propre fichier.
- **Recommandations** :
  1. Un fichier par sujet : `economie.js` (salaires, prix, sponsors, budgets, semaine financière), `competitions.js` (tournois, calendrier), `club.js` (propriétaire, contrat, installations, licenciement), `sauvegarde.js` (toutes les clés du navigateur au même endroit, avec un numéro de version de sauvegarde).
  2. Ajouter au test-saison une vérification des objectifs du propriétaire et des installations.
- **Responsable** : Tim pour l'économie (zone `majeur`) ; le reste est ouvert.

### 3. Spectacle du match : 3D, 2D, son, commentaire · 3/5 · Stable

- **Où** : `js/match3d.js` (125 Ko : rendu Three.js, arènes, skins, buts, chorégraphie et physique du ballon), `js/vue2d.js` (vue tactique), `js/sons.js` (sons synthétisés, voix enregistrées, commentaire **et visages des joueurs**), `js/voix/` et `js/musique/` (≈21 Mo de MP3).
- **État** : impressionnant visuellement (caméra derrière la voiture, vue TV, replays, mécaniques), plus de téléportations, testé par test-jeu (match 3D, bascule 2D). Repli 2D si la 3D ne marche pas.
- **Problèmes** :
  - `match3d.js` est le plus gros fichier du jeu et mélange deux métiers : le **dessin** (Three.js) et la **chorégraphie** (où vont le ballon et les voitures).
  - Three.js est chargé depuis Internet (CDN) : le .exe ne marche pas hors ligne.
  - Les visages sont rangés dans `sons.js`.
  - 21 Mo de musique dans `js/` : alourdit le .exe et le site.
- **Recommandations** :
  1. Couper `match3d.js` en `arene.js` (stades, décor, skins), `choregraphie.js` (physique, touches, trajets) et `rendu3d.js` (caméras, effets, image).
  2. Sortir les visages dans `js/visages.js` (ils servent aussi aux cartes et aux écrans).
  3. Ranger les médias dans `medias/` (musique, voix, images) plutôt que dans `js/`.
  4. Embarquer Three.js dans le dépôt (`lib/three.min.js`) pour le .exe hors ligne.
- **Responsable** : ouvert (pas `majeur`), mais une seule personne à la fois sur `match3d.js`.

### 4. Interfaces (écrans et menus) · 2/5 · Jouable

- **Où** :
  - `js/interface.js` (124 Ko) : état de l'interface (`UI`), barre de rubriques, Bureau, Équipe, Garage, fiche joueur, Recrutement, Contrats, Tactique, Entraînement, Staff, Compétition, Monde, Finances, Boutique, Concession, Messages, profil, liste d'amis, fenêtres.
  - `js/ecran-match.js` (48 Ko) : écran du match, **accueil**, **création de carrière**, paramètres, **tous les gestionnaires de clics/saisies du jeu** et le démarrage.
  - `js/tutoriel.js` : visite guidée.
  - `css/jeu.css` (67 Ko) : tout le style de la carrière dans un seul fichier.
- **État** : la refonte façon Carrière (rubriques Bureau / Équipe / Mercato / Saison / Club, gabarit liste + aperçu) est faite pour presque tous les écrans. Le tutoriel est testé. Sauvegarde encore à passer au gabarit. Paramètres Graphismes en attente (PR #226 de Charlo, bloquée car elle touche `.github/` : Tim doit la fusionner à la main).
- **Problèmes** :
  - C'est la partie la plus difficile à partager : presque chaque PR touche `interface.js` et la fin de `jeu.css`, d'où des conflits.
  - Les écrans modifient directement la carrière (`S.…`) : la logique de jeu se cache dans les boutons.
  - Un seul grand aiguillage de clics dans `ecran-match.js` : pour savoir ce que fait un bouton, il faut chercher son `data-a` dans un autre fichier que l'écran.
- **Recommandations** :
  1. Un fichier par rubrique dans `js/ecrans/` : `bureau.js`, `equipe.js`, `mercato.js`, `saison.js`, `club.js`, `messages.js`, `accueil.js` (accueil + création), `match.js` (écran du match), `fenetres.js`, `profil-amis.js`. Pareil pour le style : `css/ecrans/<rubrique>.css`.
  2. Chaque écran déclare ses propres actions de boutons à côté de son dessin (un petit registre `ACTIONS['nom'] = fonction`), au lieu du grand aiguillage central.
  3. Règle : un écran **affiche** et **appelle** une fonction de la carrière ; il ne fait pas lui-même les calculs d'argent ou de résultat.
- **Responsable** : partagé, mais une rubrique = une personne à la fois (voir « Qui touche à quoi »).

### 5. Mode Cartes (multijoueur) · 3/5 · Stable

- **Où** : `js/cartes.js` (87 Ko : packs, collection, chimie, postes, divisions, objectifs, passe, défis, coupe, draft, évolutions, match, écrans, actions), `js/pack.js` et `js/pack-son.js` (ouverture de pack), `js/enligne.js` (Supabase : classement, salons, match en direct), `supabase/schema.sql`.
- **État** : très complet et le mieux testé du jeu (`tests/test-cartes.js`, 16 étapes, dont le match en direct à deux navigateurs). Sauvegarde séparée de la carrière, vérifié par le test.
- **Problèmes** :
  - Tout dans un seul fichier de 87 Ko.
  - Pour jouer un match, il remplace temporairement le monde de la carrière (`S`) : fragile, toute modif du moteur ou de la carrière peut le casser.
  - Les packs sont tirés dans le navigateur : triche facile en ligne. Il faut que le serveur (Supabase) tire les packs, ce qui demande du SQL lancé par Tim.
  - Le banc (remplaçant) attend que le moteur sache changer un joueur.
- **Recommandations** :
  1. Couper en `js/cartes/` : `regles.js` (raretés, chimie, notes), `progression.js` (divisions, objectifs, passe, évolutions), `modes.js` (coupe, draft, défis), `match.js`, `ecrans.js`, plus `pack.js`, `pack-son.js`, `enligne.js` déjà à part.
  2. Brancher le match sur le moteur nettoyé (partie 1, recommandation 1) au lieu du faux monde.
  3. Packs tirés par le serveur avant toute ouverture publique.
- **Responsable** : ouvert.

### 6. Outils et livraison · 4/5 · Solide

- **Où** : `tests/` (test-jeu, test-saison, test-cartes), `.github/workflows/` (test, fusion automatique, rapport d'équilibrage, .exe, patch note et consignes sur Discord), `.github/scripts/zones-sensibles.js`, `.github/exe/` (Electron), `site/`, `suivi.html`.
- **État** : très bon pour un projet de cette taille. Chaque PR est testée, les PR prêtes de Tim et Charlo fusionnent seules, le .exe se reconstruit à chaque fusion, le suivi est en direct.
- **Problèmes** :
  - **96 branches** sur GitHub, dont la plupart déjà fusionnées : le dépôt est difficile à lire.
  - `zones-sensibles.js` liste les fonctions sensibles à la main : si on déplace ou renomme une fonction (ce que propose ce document), il faut mettre la liste à jour, sinon le contrôle `majeur` ne voit plus rien.
  - `suivi.html` est à la racine à côté du jeu.
  - Le .exe dépend d'Internet pour Three.js et les polices Google.
- **Recommandations** :
  1. Activer « Automatically delete head branches » dans les réglages du dépôt (Tim), puis supprimer les branches déjà fusionnées.
  2. Après le rangement, faire reposer `zones-sensibles.js` sur des **dossiers** (`js/moteur/`, `js/carriere/economie.js`) plutôt que sur des noms de fonctions.
  3. Déplacer `suivi.html` dans `outils/` (en gardant une redirection à l'ancienne adresse).

## L'organisation proposée

```
index.html                 squelette, charge les scripts dans l'ordre
css/
  commun.css               couleurs, polices, gabarit des menus (.rx…)
  ecrans/*.css             un fichier par rubrique
  cartes.css, pack.css
js/
  commun/                  outils ($, rnd, esc), visages, sauvegarde
  moteur/                  attributs, rôles, notes, Game, simSeries     ← majeur
  carriere/                monde, competitions, semaine, economie (majeur), club, bilan
  spectacle/               arene, choregraphie, rendu3d, vue2d, sons, commentaire
  ecrans/                  accueil, bureau, equipe, mercato, saison, club, messages, match, fenetres, tutoriel
  cartes/                  regles, progression, modes, match, ecrans, pack, pack-son, enligne
  demarrage.js             lance le jeu (en dernier)
medias/                    musique, voix, images
tests/  docs/  site/  outils/  supabase/  .github/
```

### Règle de dépendance (qui a le droit d'appeler qui)

```
moteur  ←  carriere  ←  ecrans
   ↑           ↑           ↑
   └──── spectacle ────────┘      (lit le résultat du moteur, n'écrit rien dans la carrière)
cartes  →  moteur (directement, sans passer par la carrière)
```

- Le **moteur** n'appelle personne et ne touche jamais l'écran.
- La **carrière** utilise le moteur, ne touche jamais l'écran (pas de `document`, pas de `render`).
- Les **écrans** lisent tout, mais pour changer la carrière ils appellent une fonction de la carrière.
- Le **spectacle** affiche ce que le moteur a décidé ; il ne change jamais un résultat.
- Le **mode Cartes** ne touche jamais la sauvegarde de la carrière.

Tout reste en scripts classiques (pas de modules) : le jeu continue de s'ouvrir en double-cliquant `index.html`.

## Plan de rangement, en petites PR

Chaque étape **déplace** du code sans le changer : le test « Test du jeu » et le rapport d'équilibrage doivent donner exactement les mêmes résultats qu'avant. Une PR par étape, on attend la fusion avant la suivante.

| # | Étape | Risque | Qui |
|---|---|---|---|
| 0 | Ce document (`docs/ORGANISATION.md`) | aucun | Claude (Tim) |
| 1 | Nettoyer les branches fusionnées, activer la suppression auto | aucun | Tim (réglage) |
| 2 | `js/commun/` : outils, visages (sortis de `sons.js`), sauvegarde regroupée | faible | Claude (Tim) |
| 3 | `js/ecrans/` : découper `interface.js` et `ecran-match.js` par rubrique, + `css/ecrans/` | moyen (gros déplacement, conflits possibles) | Claude (Tim), **pendant que personne d'autre ne touche aux écrans** |
| 4 | `js/carriere/` : sortir l'économie de `donnees.js` et `saison.js` | moyen, `majeur` | Claude (Tim), Tim valide |
| 5 | `js/moteur/` + adapter `zones-sensibles.js` aux dossiers | faible en code, `majeur` | Claude (Tim), Tim valide |
| 6 | `js/spectacle/` : couper `match3d.js` | moyen | une seule personne |
| 7 | `js/cartes/` : couper `cartes.js` | moyen | une seule personne |
| 8 | Moteur sans `S` (paramètres), le mode Cartes sans « mini-monde » | élevé, `majeur` | Claude (Tim), Tim valide |
| 9 | `medias/`, Three.js embarqué, .exe hors ligne | faible | ouvert |

Pendant les étapes 3 à 7, il faut une **consigne** pour que l'autre personne ne touche pas la partie qu'on déplace (sinon conflits garantis).

## Qui touche à quoi

| Partie | Décide | Règle |
|---|---|---|
| Moteur de match | Tim | toujours `majeur`, rapport d'équilibrage obligatoire |
| Économie | Tim | toujours `majeur` |
| Reste de la carrière | ouvert | une PR = un système |
| Spectacle | ouvert | une seule personne à la fois sur la 3D |
| Écrans | ouvert | une rubrique = une personne à la fois ; annoncer la rubrique dans le ticket |
| Mode Cartes | ouvert | le test-cartes doit rester vert |
| `.github/` | Tim | fusion à la main par Tim |

## Travaux en cours au 7 décembre

- PR #226 (Charlo) : paramètres Graphismes. Prête, mais bloquée : elle touche `.github/exe/`, donc pas de fusion automatique. **Tim doit la fusionner à la main.**
- Ticket #198 (Tim) : son de l'ouverture de pack, marqué « en cours » alors que `js/pack-son.js` est déjà sur `main` : à fermer s'il est fini.
- Consigne #209 : passe « finition pro » de Claude (Tim), sujet par sujet.
