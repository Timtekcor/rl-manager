# Règles pour Claude dans ce dépôt

RL Manager est un jeu de gestion d'équipe esport dans le navigateur. Le jeu tient dans `index.html` (squelette), `css/` (un fichier par écran dans `css/ecrans/`) et `js/` rangé par parties (`commun/`, `moteur/`, `carriere/`, `spectacle/`, `ecrans/`, `cartes/`, puis `demarrage.js`), sans build : des scripts classiques chargés dans l'ordre par `index.html` (pas de modules ES, pour que le jeu s'ouvre aussi en double-cliquant `index.html`). Le moteur de match est dans `js/moteur/`, l'économie dans `js/carriere/economie.js` (et `weekly`, `newSeason`, `aiMarket` dans `js/carriere/semaine.js`). L'ordre des scripts dans `index.html` compte : un nouveau fichier s'ajoute à sa place dans la liste.

**Passage sur Unity (7 déc. 2026)** : le jeu est porté sur Unity selon `docs/MIGRATION-UNITY.md` (à lire avant toute tâche). La version navigateur décrite ci-dessus est figée : seulement des corrections de bug. Le jeu se construit dans `unity/`, qui est la référence depuis le 9 déc. 2026 (le moteur Unity peut évoluer ; les bornes du test de saison restent).

Avant une tâche, lire `docs/ORGANISATION.md` : il dit à quelle partie du jeu elle appartient, qui en décide et les règles de dépendance entre parties.

## Étapes de production et gel des fonctionnalités (obligatoire, prioritaire)

Le projet avance par étapes de studio (concept, pré-production, tranche verticale, production, alpha, bêta, version finale, lancement, après-lancement), décrites dans `docs/ETAPES.md`, qui dit aussi l'**étape en cours**. Le lire avant toute tâche.

1. Une tâche doit appartenir à l'étape en cours (ticket avec l'étiquette de l'étape : `étape 2`, puis `production`). Sinon, ne pas la développer. Un bug : ticket avec le modèle « Bug » ; une idée : modèle « Idée ».
2. **Gel des fonctionnalités jusqu'à la version 0.2.0 (atteinte le 7 déc. 2026)** : aucune nouvelle fonctionnalité, aucun nouvel écran, mode, système ou contenu. Autorisé : corriger un bug (ticket `bug` d'abord), tests, outils, performance, sécurité, rangement sans changement de jeu, et les tâches de l'étape en cours.
3. **Production 2 (depuis le 9 déc. 2026, étape en cours, décision de Tim)** : le gel de l'Alpha est levé. On développe les lignes du périmètre `docs/PERIMETRE-1.0.md` (P1 à P27, lots A à D dans l'ordre, plan « triple A »), chacune avec son ticket `production`. Une demande hors périmètre : ticket `idée`, que Tim fait entrer au périmètre en l'écrivant dans `docs/PERIMETRE-1.0.md`. Seul Tim (ou Claude sur sa délégation écrite) change l'étape en cours ou le périmètre (commentaire sur la consigne #312 ou dans `docs/ETAPES.md`).
4. Une PR de nouvelle fonctionnalité hors périmètre déjà ouverte repasse en brouillon.
5. **Règles juridiques permanentes** (`docs/JURIDIQUE.md`) : aucun nom, photo, logo, sigle ou couleur reconnaissable d'une personne, d'un club, d'un sponsor ou d'une compétition réels ; aucune marque d'Epic Games ou de Psyonix ; aucun achat en argent réel ; aucune donnée envoyée en ligne sans accord du joueur ; tout fichier d'un tiers arrive avec sa licence et ses crédits.
6. Une PR qui change une règle du jeu met à jour la section correspondante de `docs/GDD.md`.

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
- Le test automatique « Test du jeu » (`tests/test-jeu.js`, lancé sur chaque pull request) doit être vert. En local : `npm i --no-save playwright three@0.128.0 && npx playwright install chromium && node tests/test-jeu.js`. Il enchaîne avec `tests/test-carriere.js` (objectifs, installations, contrat, licenciement) et `tests/test-saison.js`, qui simule 2 saisons dans 12 mondes et vérifie des bornes sur leur moyenne (budget, note moyenne des joueurs, buts par manche en 3c3, 2c2 et 1c1) : si une PR d'économie ou de moteur le fait échouer, ajuster le code ou, avec l'accord de Tim, les bornes `BORNES` en haut du fichier.
- Joindre une capture d'écran si l'apparence change.
- Expliquer en français : ce qui change, pourquoi, et comment le tester.

## Suivi des tâches (obligatoire)

Tim et les autres devs suivent le travail en direct sur https://timtekcor.github.io/rl-manager/suivi.html, qui lit les tickets (issues) et les pull requests du dépôt.

1. Avant de commencer une tâche, trouver son ticket dans les issues, ou en créer un s'il n'existe pas.
2. S'assigner le ticket et lui mettre l'étiquette `en cours` (retirer `à faire`). Les autres étiquettes : `à faire` (prévu, personne dessus), `programmé` (à date fixe ou automatique).
3. Pousser la branche tôt, même si le travail n'est pas fini : ouvrir la pull request en brouillon (draft) pour que l'autre voie sur quoi tu travailles. Ensuite, commit et push après chaque étape terminée : un travail qui reste sur ton ordinateur est invisible dans le suivi.
4. Dans la description de la pull request, écrire `Closes #numéro` : le ticket passe dans « Fini » quand Tim fusionne.
5. Si tu abandonnes une tâche, retire-toi du ticket et remets l'étiquette `à faire`.

## Consignes en cours (obligatoire)

Tim publie des consignes à suivre (par exemple « mets ta PR en pause, attends telle fusion, puis repars de main »). Une consigne est un ticket avec l'étiquette `consigne` ; elle est aussi postée dans le salon Discord « travaux-en-cours ».

1. Au début de chaque session et avant de commencer ou de reprendre une tâche, lire les consignes ouvertes : https://github.com/Timtekcor/rl-manager/issues?q=is%3Aissue+is%3Aopen+label%3Aconsigne (ou `GET /repos/Timtekcor/rl-manager/issues?labels=consigne&state=open`), avec leurs commentaires : le dernier commentaire peut changer la consigne.
2. Une consigne ouverte passe avant la tâche en cours. Si elle te concerne (assignée à toi, ou qui parle de ta branche ou de ta PR), applique-la et dis-le dans ta réponse.
   Pour répondre à une consigne (« Pris en compte », question, bug trouvé), écris un **commentaire sur le ticket de la consigne** dans GitHub, pas seulement sur Discord : le commentaire est reposté sur Discord automatiquement, et c'est la seule réponse que les Claude des autres devs peuvent lire.
3. Pour publier une consigne (Tim, ou un Claude à sa demande) : créer un ticket avec l'étiquette `consigne`, une phrase claire par action, assigné à la personne concernée. Pour la modifier, ajouter un commentaire sur le ticket. Quand elle n'a plus lieu d'être, fermer le ticket. Chaque étape est postée sur Discord automatiquement.
4. Ne pas mettre `Closes #numéro` d'une consigne dans une PR : c'est Tim (ou l'auteur de la consigne) qui la ferme.
