# Organisation de RL Manager : les parties du jeu, leur état, leur maturité

Mis à jour le 7 décembre 2026 après le rangement (PR #274 et suivante). Premier point : ticket #256.
À lire avant de commencer une tâche : il dit **où** se trouve chaque chose, **qui** y touche et **ce qui reste à faire** pour arriver à 5/5.

**Avant tout : `docs/ETAPES.md`** dit à quelle étape de production est le projet et ce qui est gelé. La feuille de route vers 5/5 ci-dessous ne s'applique que pour ce que l'étape en cours autorise.

## En une minute

Le jeu est rangé en 6 parties, une par dossier. Le rangement n'a rien changé au jeu : chaque ligne de code a été déplacée telle quelle, les tests et les mesures d'équilibrage sont identiques à avant, et 35 captures d'écran en 3 tailles sont identiques au pixel près.

Ce qui reste pour que chaque partie atteigne 5/5 est découpé en tickets (tableau en bas de page).

## Les 6 parties du jeu

| Partie | Ce qu'elle fait | Où | Maturité |
|---|---|---|---|
| **1. Moteur de match** | Simule un match à partir des joueurs, de la tactique et du staff. Aucun affichage. | `js/moteur/` | ●●●●● 5/5 |
| **2. Carrière** | Monde, calendrier, tournois, semaine, argent, mercato, propriétaire, entraînement, installations. | `js/carriere/` | ●●●○○ 3/5 |
| **3. Spectacle du match** | Ce qu'on voit et entend pendant le match : 2D, 3D, stades, vue tactique, sons, voix, commentaire, musique. | `js/spectacle/`, `medias/`, `lib/three/` | ●●●●○ 4/5 |
| **4. Écrans** | Accueil, création, Bureau, Équipe, Mercato, Saison, Club, fenêtres, tutoriel, écran du match. | `js/ecrans/`, `css/` | ●●●●○ 4/5 |
| **5. Mode Cartes (multijoueur)** | Packs, collection, chimie, divisions, coupe, draft, évolutions, jeu en ligne. | `js/cartes/`, `css/cartes/`, `supabase/` | ●●●●○ 4/5 |
| **6. Outils et livraison** | Tests, fusion automatique, rapport d'équilibrage, .exe Windows, site, suivi, Discord. | `tests/`, `.github/`, `site/`, `suivi.html` | ●●●●○ 4/5 |

Et un socle commun : `js/commun/` (outils, écussons, visages, sauvegarde) et `js/demarrage.js` (actions des boutons, lancement).

### Échelle de maturité

1. **Prototype** : ça existe, ça casse facilement.
2. **Jouable** : ça marche, mais c'est fragile ou mal rangé ; on a peur d'y toucher.
3. **Stable** : ça marche, un test automatique le vérifie ; il reste des liens ou des manques gênants.
4. **Solide** : testé, mesuré, rangé à part, documenté.
5. **Fini** : prêt pour une sortie publique, protégé par des tests contre les régressions, plus que du réglage.

## Où est quoi

```
index.html                 squelette : charge les feuilles de style puis les scripts, DANS L'ORDRE
css/
  commun.css               couleurs, polices, composants, grille, responsive
  rubriques.css            rubriques en haut et sous-onglets (après ecrans/accueil.css : la cascade compte)
  ecrans/                  accueil, creation, messages, bureau, equipe-mercato, saison, club, tutoriel
  finitions.css            chargé en dernier des écrans
  cartes/  spectacle/      mode Cartes, vue 2D
js/
  commun/                  outils.js ($, rnd, esc…), ecussons.js, visages.js, sauvegarde.js
  moteur/                  joueurs.js (attributs, rôles, notes, synergie), match.js (class Game, simSeries)
  carriere/                donnees, generation, economie, entrainement, monde, competitions, semaine, club,
                           bilan-saison, installations
  spectacle/               match2d, rendu3d, stades, choregraphie, vue2d, sons, voix, commentaire, musique
  ecrans/                  base (UI, navigation, render), une rubrique par fichier, fenetres, match,
                           accueil, parametres, tutoriel, bilan-saison, installations
  cartes/                  regles, progression, collection, equipe, match, affichage, ecrans, coupe-draft,
                           actions, pack, pack-son, enligne
  demarrage.js             actions des boutons, clavier, crochets de test, lancement : TOUJOURS en dernier
medias/                    musique/, voix/ (avec leurs CREDITS.md)
lib/three/                 Three.js r128 embarqué (le .exe marche sans Internet)
tests/  docs/  site/  supabase/  .github/
```

Règles pratiques :

- Les scripts sont classiques (pas de modules) : tout est global, et **l'ordre dans `index.html` compte**. Un nouveau fichier s'ajoute dans la liste à côté de sa partie, avant `demarrage.js`.
- Une nouvelle fonction va dans le fichier de sa partie, pas « au plus près ». Un nouvel écran : `js/ecrans/<rubrique>.js` et `css/ecrans/<rubrique>.css`.
- Un nouveau bouton : `data-a="monAction"` dans le HTML de l'écran, et l'action dans le même fichier : `Object.assign(ACTIONS,{monAction:({id,v})=>{…}})` (bloc en bas de chaque fichier de `js/ecrans/`). `js/demarrage.js` ne contient plus que le clic commun qui les lance.
- Toutes les clés du navigateur (localStorage) sont listées en tête de `js/commun/sauvegarde.js`.
- Un nouveau champ dans la partie (`S.…`) que les anciennes sauvegardes n'ont pas : monter `SAUV.v` et ajouter sa migration `SAUV.migr[ancienne version]` (même fichier).

### Règle de dépendance (qui a le droit d'appeler qui)

```
moteur  ←  carriere  ←  ecrans
   ↑           ↑           ↑
   └──── spectacle ────────┘      (affiche ce que le moteur a décidé, ne change jamais un résultat)
cartes  →  moteur (directement, sans passer par la carrière)
```

- Le **moteur** n'appelle personne et ne touche jamais l'écran.
- La **carrière** utilise le moteur, ne touche jamais l'écran (pas de `document`, pas de `render`).
- Les **écrans** lisent tout, mais pour changer la carrière ils appellent une fonction de la carrière.
- Le **mode Cartes** ne touche jamais la sauvegarde de la carrière.

Aujourd'hui ces règles sont encore enfreintes à quelques endroits (quelques écrans calculent l'argent eux-mêmes, la carrière appelle `render()` ou `toast()` après certaines actions) : `tests/test-dependances.js` les compte (17 au 7 déc.) et refuse toute nouvelle infraction.

## Le point sur chaque partie et ce qui manque pour 5/5

### 1. Moteur de match · 5/5 (reste #267, les tests de Charlo)

- **Bien** : aucun affichage, stats calées sur le RLCS (≈2,2 buts par équipe et par manche en 3c3, 2c2, 1c1), vérifié par `tests/test-saison.js` et le rapport d'équilibrage des PR `majeur`.
- **Pour 5/5** :
  - #265 : ✓ le moteur ne lit plus la partie (`S`) : la carrière le branche par `MOTEUR.joueur` et `MOTEUR.apresSerie` (`js/moteur/joueurs.js`, `js/carriere/donnees.js`), résultats identiques. Partie 2 ✓ (PR #288) : les joueurs passent par `jr(t, id)` (`t.joueurs` ou `MOTEUR.pl`) et `dirige(t)` ; le mode Cartes n'a plus de « mini-monde ».
  - #266 : ✓ remplaçants (PR #281) : `Game.remplacer(i, k, id)`, entrée au prochain engagement, panneau « Remplacements » du match en direct. Suites possibles (nouveaux tickets) : changements de l'ordinateur sur fatigue (change l'équilibrage), banc du mode Cartes.
  - #267 : ✓ test-saison sur 12 graines, bornes vérifiées sur la moyenne des mondes (plus de faux échecs).
- **Décide** : Tim (zone `majeur`).

### 2. Carrière · 3/5

- **Bien** : la boucle tourne sur plusieurs saisons sans faillite, objectifs réalistes (≈74 % de réussite), économie maintenant dans un seul fichier (`economie.js`), sauvegarde avec copie de secours.
- **Pour 5/5** :
  - #267 : ✓ `tests/test-carriere.js` vérifie les objectifs du propriétaire, les installations, le contrat du manager et le licenciement.
  - #270 : ✓ sauvegarde versionnée (`SAUV` dans `js/commun/sauvegarde.js`) : ajouter un champ à `S` = monter `SAUV.v` et écrire la migration ; testé par `tests/test-sauvegarde.js`.
  - #269 : test automatique qui refuse `document` ou `render` dans `js/carriere/` et `js/moteur/`.
- **Décide** : Tim pour l'économie (`majeur`) ; le reste est ouvert.

### 3. Spectacle du match · 4/5

- **Bien** : rangé en 9 fichiers (rendu, stades, chorégraphie séparés), Three.js et médias embarqués (le .exe marche hors ligne), testé (match 3D, vue 2D).
- **Pour 5/5** :
  - #275 : captures de référence comparées sur chaque PR, pour voir tout de suite un écran ou un match qui change.
  - Performance mesurée sur un petit PC (images par seconde pendant un match) : à ajouter au test.
- **Décide** : ouvert, une seule personne à la fois sur `rendu3d.js` / `choregraphie.js`.

### 4. Écrans · 4/5

- **Bien** : un fichier par rubrique (JS et CSS), gabarit Carrière sur presque tous les écrans, tutoriel testé.
- **Pour 5/5** :
  - #268 : ✓ chaque écran déclare ses actions de boutons (fin du grand aiguillage de `demarrage.js`) ; ✓ l'argent du club passe par `payer`, `acheterVehicule`, `libererJoueur`… de `carriere/economie.js` (PR #289) : aucun écran ne touche `S.budget`.
  - #271 : écran Sauvegarde au gabarit des menus.
  - #275 : ✓ comparaison des captures sur chaque PR.
  - #276 : ✓ audit automatique (`AUDIT=1 LARGEURS=390 node tests/captures.js` → `audit.json` : débordements, éléments coupés, règles axe-core si `axe-core` est installé) et corrections. Reste mineur : ordre des titres (h1 → h3) et région principale sur certains écrans.
- **Décide** : ouvert, une rubrique = une personne à la fois (le dire dans le ticket).

### 5. Mode Cartes · 4/5

- **Bien** : le mieux testé du jeu (16 étapes dans `tests/test-cartes.js`, dont le match en direct à deux), rangé en 12 fichiers, sauvegarde séparée.
- **Pour 5/5** :
  - #265 : ✓ matchs sans « mini-monde » (chaque équipe porte ses joueurs).
  - #272 : packs tirés par le serveur (sinon triche facile en ligne) ; SQL à lancer par Tim.
  - Banc des remplaçants : le moteur sait faire (#266), reste à l'ajouter à l'équipe de cartes, au code d'équipe et au direct.
- **Décide** : ouvert.

### 6. Outils et livraison · 4/5

- **Bien** : chaque PR testée, fusion automatique (qui contrôle maintenant aussi les sous-dossiers de `js/`), .exe reconstruit à chaque fusion, suivi en direct, Discord.
- **Pour 5/5** :
  - #269 : test des règles de dépendance.
  - #275 : rapport visuel sur les PR.
  - Tim : activer « Automatically delete head branches » dans les réglages du dépôt (96 branches, la plupart déjà fusionnées).

## Feuille de route vers 5/5

| Ordre | Ticket | Sujet | Partie | Qui |
|---|---|---|---|---|
| ✓ | #258–#263 | Rangement en dossiers (JS et CSS) | toutes | Claude (Tim), PR #274 |
| ✓ | #264 | Médias rangés, Three.js embarqué, .exe hors ligne | spectacle, outils | Claude (Tim) |
| ✓ | #267 | test-saison sur 12 graines, tests de carrière | moteur, carrière | Charlo |
| ✓ | #269 | Test des règles de dépendance | outils | Claude (Tim) |
| ✓ | #275 | Comparaison des captures sur chaque PR | écrans, outils | Claude (Tim) |
| ✓ | #268 | Actions déclarées par chaque écran | écrans | Claude (Tim) |
| ✓ | #265 | Moteur indépendant de la carrière, Cartes sans mini-monde | moteur, cartes | Claude (Tim), `majeur` |
| ✓ | #266 | Remplaçants pendant un match | moteur, cartes | Claude (Tim), `majeur` |
| ✓ | #270 | Sauvegarde versionnée avec migration | carrière | Claude (Tim) |
| 8 | #271 | Écran Sauvegarde au gabarit | écrans | PR ouverte |
| 9 | #272 | Packs tirés par le serveur | cartes | **Charlo** + SQL lancé par Tim |
| ✓ | #276 | Téléphone et accessibilité | écrans | Claude (Tim) |

## Qui touche à quoi

| Partie | Décide | Règle |
|---|---|---|
| Moteur de match | Tim | toujours `majeur`, rapport d'équilibrage obligatoire |
| Économie (`carriere/economie.js`, `weekly`, `newSeason`, `aiMarket`) | Tim | toujours `majeur` |
| Reste de la carrière | ouvert | une PR = un système |
| Spectacle | ouvert | une seule personne à la fois sur la 3D |
| Écrans | ouvert | une rubrique = une personne à la fois ; l'annoncer dans le ticket |
| Mode Cartes | ouvert | le test-cartes doit rester vert |
| `.github/` | Tim | fusion à la main par Tim |
