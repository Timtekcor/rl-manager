# RL Manager

Jeu de gestion d'équipe esport dans le navigateur. Ouvre `index.html` dans un navigateur pour jouer (pas de build).

- `index.html` : la page du jeu, qui charge les fichiers ci-dessous
- `css/` : l'apparence, découpée comme le code : `commun.css`, `rubriques.css`, `finitions.css`, un fichier par écran dans `css/ecrans/`, `css/cartes/`, `css/spectacle/`. L'ordre des feuilles dans `index.html` compte (cascade).
- `js/` rangé en parties (détail dans `docs/ORGANISATION.md`) : `commun/` (outils, écussons, visages, sauvegarde) · `moteur/` (joueurs, moteur de match) · `carriere/` (monde, compétitions, semaine, économie, club, entraînement) · `spectacle/` (2D, 3D, stades, chorégraphie, sons, voix, commentaire, musique) · `ecrans/` (une rubrique par fichier, accueil, match, tutoriel) · `cartes/` (mode Cartes multijoueur) · `demarrage.js` (actions et lancement, chargé en dernier)
- `site/` : le site du jeu (https://timtekcor.github.io/rl-manager/site/) avec le lien de téléchargement. Il lit tout seul la dernière version et les PR fusionnées : rien à mettre à jour à la main, sauf pour changer les captures ou les textes. Une copie de secours des nouveautés est dans `site/nouveautes.json` (rafraîchir avec `bash site/maj-nouveautes.sh`).
- `captures/`, `apercu-*.png` : captures d'écran
- `docs/ETAPES.md` : les étapes de production (de l'idée à la sortie), l'étape en cours et le gel des fonctionnalités (à lire en premier)
- `docs/CONCEPT.md`, `docs/GDD.md`, `docs/PERIMETRE-1.0.md`, `docs/JURIDIQUE.md`, `docs/DIRECTION-ARTISTIQUE.md`, `docs/PLAN-PRODUCTION.md` : les documents de pré-production (concept, règles du jeu, contenu de la 1.0, règles juridiques, style, jalons)
- `docs/ORGANISATION.md` : les parties du jeu, leur état, leur maturité et le plan de rangement (à lire avant de commencer une tâche)

## Travailler à deux

**Suivi en direct** : https://timtekcor.github.io/rl-manager/suivi.html montre qui travaille sur quoi, les tâches (tickets) et les demandes de push. Chaque tâche est un ticket : assigne-toi le ticket et mets l'étiquette « en cours » avant de commencer.

**Tim (@Timtekcor)** est le dev principal et le directeur du projet. Rien n'arrive sur `main` sans son accord.

1. Ne pousse jamais directement sur `main` : la branche est protégée.
2. Crée une branche pour chaque changement, par exemple `feature/mode-2c2` ou `fix/camera-but`.
3. Fais des commits courts et clairs, puis pousse ta branche.
4. Ouvre une pull request vers `main` en expliquant ce qui change et comment le tester.
5. Tim relit, commente, puis fusionne ou refuse. Son approbation est obligatoire (fichier `CODEOWNERS`).
6. Avant de commencer une nouvelle tâche, mets ta branche à jour depuis `main`.

Les changements majeurs (moteur de match, économie, refonte de l'interface) se discutent avec Tim avant de commencer.

### Avec Claude

Le fichier `CLAUDE.md` donne ces règles à Claude automatiquement. Claude peut proposer du code, mais c'est toi qui le relis, le testes dans le navigateur et ouvres la pull request. Vérifie que le jeu se lance sans erreur dans la console avant d'envoyer.
