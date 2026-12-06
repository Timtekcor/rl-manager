# Règles pour Claude dans ce dépôt

RL Manager est un jeu de gestion d'équipe esport dans le navigateur. Le jeu tient dans `index.html` (squelette), `css/jeu.css` et `js/*.js`, sans build : des scripts classiques chargés dans l'ordre par `index.html` (pas de modules ES, pour que le jeu s'ouvre aussi en double-cliquant `index.html`). Le moteur de match est dans `js/moteur.js`, l'économie dans `js/donnees.js` et `js/saison.js`.

## Qui décide

- **Tim (@Timtekcor)** est le dev principal et le directeur du projet. Il valide toute fusion sur `main`, sauf les pull requests de charlotrp22-ai et de Timtekcor (donc aussi celles que Claude ouvre au nom de Tim) prêtes (pas en brouillon) et sans conflit avec `main`, qui sont validées et fusionnées automatiquement (`.github/workflows/fusion-auto.yml`, hors changements de `.github/`, et seulement si le « Test du jeu » est vert). Une PR qui touche au moteur de match ou à l'économie (zones listées dans `.github/scripts/zones-sensibles.js`) reçoit l'étiquette `majeur` et attend Tim (contrôle fait sur les PR de charlotrp22-ai ; pour retenir une PR de Tim, laisse-la en brouillon ou mets-lui `majeur`).
- Les autres contributeurs sont devs secondaires : ils proposent, Tim décide.

## Règles obligatoires

1. Ne jamais pousser sur `main`. Toujours créer une branche (`feature/...`, `fix/...`) puis ouvrir une pull request vers `main`.
2. Ne jamais fusionner une pull request, ni forcer un push, ni supprimer une branche qui n'est pas la tienne.
3. Avant un changement majeur (moteur de match, économie, refonte de l'interface, réorganisation des fichiers), décrire le plan dans la pull request ou demander d'abord à Tim.
4. Garder les changements petits : une pull request = un sujet.
5. Mettre la branche à jour depuis `main` avant de commencer et avant d'ouvrir la pull request.

## Avant d'ouvrir une pull request

- Ouvrir `index.html` dans un navigateur, lancer un match, et vérifier qu'il n'y a aucune erreur dans la console.
- Le test automatique « Test du jeu » (`tests/test-jeu.js`, lancé sur chaque pull request) doit être vert. En local : `npm i --no-save playwright three@0.128.0 && npx playwright install chromium && node tests/test-jeu.js`.
- Joindre une capture d'écran si l'apparence change.
- Expliquer en français : ce qui change, pourquoi, et comment le tester.

## Suivi des tâches (obligatoire)

Tim et les autres devs suivent le travail en direct sur https://timtekcor.github.io/rl-manager/suivi.html, qui lit les tickets (issues) et les pull requests du dépôt.

1. Avant de commencer une tâche, trouver son ticket dans les issues, ou en créer un s'il n'existe pas.
2. S'assigner le ticket et lui mettre l'étiquette `en cours` (retirer `à faire`). Les autres étiquettes : `à faire` (prévu, personne dessus), `programmé` (à date fixe ou automatique).
3. Pousser la branche tôt, même si le travail n'est pas fini : ouvrir la pull request en brouillon (draft) pour que l'autre voie sur quoi tu travailles. Ensuite, commit et push après chaque étape terminée : un travail qui reste sur ton ordinateur est invisible dans le suivi.
4. Dans la description de la pull request, écrire `Closes #numéro` : le ticket passe dans « Fini » quand Tim fusionne.
5. Si tu abandonnes une tâche, retire-toi du ticket et remets l'étiquette `à faire`.
