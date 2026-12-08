# Périmètre de la version 1.0 (livrable 3 de la pré-production, ticket #306)

Validé le 7 décembre 2026 par Claude, sur délégation de Tim (« valide toi-même chaque étape, sans risque juridique »). Base : `docs/CONCEPT.md` (décisions validées), `docs/GDD.md`, `docs/JURIDIQUE.md`.

**C'est une liste fermée.** Rien n'entre dans la 1.0 s'il n'est pas ici. Une nouvelle idée va dans un ticket `idée` ; pour l'ajouter au périmètre, Tim l'écrit dans ce document (avec ce qu'on retire en échange si le planning ne tient plus).

## Décisions de concept validées

| Décision | Choix | Raison |
|---|---|---|
| Public | Fans de l'e-sport de voitures-ballon d'abord, joueurs de jeux de gestion ensuite (A3) | Le tutoriel et le vocabulaire existent déjà pour eux |
| Plateforme | PC sur Steam (le `.exe` actuel) + démo gratuite dans le navigateur (B1) | Aucun portage ; le portage Unity du concept du 4 déc. est abandonné |
| Modèle | Jeu payant une fois, petit prix, **aucun achat dans le jeu** (C1) | Zéro risque sur les achats aléatoires |
| Langues | Français et anglais à la 1.0 (D) ; voix en français seulement | Toucher le public hors de France |
| Monde | **Monde inventé seul** (E3). L'import d'un fichier d'effectifs par le joueur est noté en `idée`, à revoir avec un juriste après la sortie | Zéro risque juridique |
| Piliers | Les 5 piliers révisés de `docs/CONCEPT.md` (F) | Ils décrivent le jeu tel qu'il est devenu |
| Mode Cartes | **Après la 1.0**, en mise à jour gratuite (G2). Il reste jouable dans les versions de développement, marqué « Aperçu », en ligne seulement avec accord | La 1.0 tient la promesse : la Carrière |

## Dans la 1.0

### Déjà là (on ne fait plus que corriger et finir)

- Carrière : monde de 7 régions, saison de 21 semaines, Opens 3c3 / 2c2 / 1c1, Majors, Mondial, points et qualifications.
- Joueurs : 18 attributs, potentiel caché, rôles, connaissance avec marge d'erreur, âge, forme, moral, traits.
- Moteur de match 3c3, 2c2, 1c1, séries BO5 / BO7, remplaçants.
- Tactique (6 réglages), consignes et remplacements en direct.
- Entraînement (planning, focus, améliorations), staff (5 postes), recrutement, contrats, transferts.
- Économie, propriétaire et objectifs, contrat du manager, licenciement, bilan de saison.
- Installations (4 bâtiments).
- Concession (voitures) et Boutique (livrées), cosmétiques avec la monnaie du jeu uniquement.
- Match en 3D, vue 2D, sons, commentaire, voix, musique, résumé et statistiques.
- Accueil, création de carrière, 5 rubriques, tutoriel, clavier, téléphone, paramètres, sauvegarde.

### À faire pendant la production (tickets `production`)

| # | Sujet | Pourquoi | Zone |
|---|---|---|---|
| P1 | #313, #314 · **Conformité juridique** : monde inventé seul, livrées inventées, voitures renommées, mention « non affilié », accord avant le jeu en ligne, licences des polices | `docs/JURIDIQUE.md` | carrière, écrans, cartes |
| P2 | #316 · **Textes dans des fichiers de langue, puis traduction anglaise** | Décision D | tout |
| P3 | #317 · **« Pourquoi on a perdu »** : après le match, 3 raisons lisibles (rotation, boost, démos, tactique) tirées des événements du moteur | Pilier 2 ; aujourd'hui l'effet de la tactique n'est pas montré | écrans (lecture seule du moteur) |
| P4 | #318 · **Règle d'effectif régional** (2 titulaires sur 3 de la région) et **clauses simples** (indemnité de départ, part des gains) | Piliers 4 et 5, promis par le concept | économie (`majeur`) |
| P5 | #319 · **Base Camp fusionné dans les installations** : le matériel devient le contenu du centre d'entraînement, un seul système, un bonus réellement appliqué | Doublon ; le bonus de Base Camp n'agit pas sur le match | carrière, écrans |
| P6 | #271 · **Écran Sauvegarde** au gabarit des menus (#271) | Fini des écrans | écrans |
| P7 | #320 · **Écran « Crédits et licences »** et mentions légales | `docs/JURIDIQUE.md` J12 | écrans |
| P8 | #321 · **Performance mesurée** : objectif 60 images/s en 1080p sur un PC modeste, 30 sur Steam Deck ; mesure automatique dans les tests | Étape Bêta | spectacle, outils |
| P9 | #267, #310 · **Tests de carrière** (#267) et suivi des bugs | Qualité | tests |
| P10 | #358 · **Onglet Social de la carrière** : liste d'amis, bulles de discussion, défis en direct entre amis (PR #393). Ajouté par Tim le 8 déc. 2026. Avant la sortie : comptes Steam seulement, le serveur fait foi (#358), accord du joueur avant toute connexion (`docs/JURIDIQUE.md` J7), démo hors ligne sans faux amis présentés comme réels | Demande de Charlo, décision de Tim | écrans, en ligne |

## Hors de la 1.0

| Sujet | Devient | Raison |
|---|---|---|
| Mode Cartes complet, en ligne (packs, divisions, coupe, draft, évolutions, salon à deux) | Mise à jour gratuite après la sortie ; packs tirés par le serveur (#272) d'abord | Second jeu ; serveur, anti-triche, données personnelles |
| Carte des lieux du Base Camp (PR #294) | Fermée ou reprise dans P5 | Fonctionnalité nouvelle d'un système fusionné |
| Import d'un fichier d'effectifs réels | `idée`, avis juridique d'abord | Risque juridique |
| Voix anglaises, consoles, mobile, Unity | Après la sortie, ou jamais | Hors plateforme et budget |
| Burn-out, relations entre coéquipiers, méta qui change chaque saison, agents | `idée` pour une mise à jour | Profondeur à ajouter une fois la base finie |
| Achats en argent réel, packs payants | **Jamais** | `docs/JURIDIQUE.md` J8 |
