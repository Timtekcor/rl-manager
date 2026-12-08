# Passage du jeu sur Unity

Décision de Tim le 7 décembre 2026 : le jeu passe sur un vrai moteur de jeu, **Unity**.
Ce plan a été rédigé et **validé le 7 déc. 2026 par Claude, sur délégation de Tim** (« valide directement »). Tim peut changer n'importe quelle ligne par un commentaire sur la consigne #312 ; les dates sont les premières à revoir s'il le souhaite.

**À lire avant toute tâche, avec `docs/ETAPES.md` et `docs/ORGANISATION.md`.**

**Mise à jour du 9 déc. 2026 (plan « triple A », `docs/ETAPES.md`)** : le portage est fini. La version Unity devient la référence ; la règle « mêmes résultats que le navigateur » est levée pour laisser le moteur évoluer (les tests `MoteurTests` de comparaison restent comme témoin jusqu'au premier changement voulu du moteur, puis sont remplacés par les bornes du test de saison). Les dates ci-dessous sont remplacées par celles de `docs/ETAPES.md`.

**Note du 9 déc. 2026 (tests)** : `unity/Tests/Coeur.Tests/SaisonBornesTests.cs` (équivalent C# de `tests/test-saison.js`, mêmes bornes, 12 mondes, 2 saisons) est désormais le garde-fou d'équilibrage du jeu Unity. `DeuxSaisonsIdentiques` et `MoteurTests` (catégorie `ReferenceNavigateur`) sont des tests d'identité avec la version navigateur : une PR de Production 2 qui change volontairement la simulation peut les retirer en le disant dans sa description. `SauvegardeDuNavigateurRelue` reste : les anciennes sauvegardes doivent toujours se charger.

## En une minute

- On **ne réécrit pas le jeu au hasard** : la version navigateur actuelle devient la **référence**. Chaque règle (match, économie, saison, mercato) est portée en C# et doit donner **les mêmes résultats** que la version navigateur avec la même graine. C'est ce qui rend la migration sûre.
- Le jeu Unity se construit **dans le même dépôt**, dossier `unity/`, avec les mêmes règles (tickets, branches, PR, tests, suivi).
- L'ordre : d'abord le **cœur sans affichage** (moteur, carrière), testable partout ; ensuite les **écrans** ; ensuite le **match 3D** ; enfin Steam.
- Le périmètre de la 1.0 (`docs/PERIMETRE-1.0.md`) **ne change pas** : on porte ce qui est déjà décidé, rien de plus. Le mode Cartes reste après la 1.0.
- La sortie 1.0 passe de juillet à **octobre 2027** (dates plus bas).

## Choix techniques

| Sujet | Choix | Pourquoi |
|---|---|---|
| Version d'Unity | **Unity 6.3 LTS** (support jusqu'à déc. 2027), sans changer de version majeure avant la 1.0 | Version longue durée la plus récente ; une seule version pour toute l'équipe |
| Licence | **Unity Personal** (gratuite jusqu'à 200 000 $ de revenus et financements par an ; écran de démarrage Unity facultatif depuis Unity 6). Passer à Pro seulement au-delà | Coût zéro tant que le jeu ne dépasse pas ce seuil |
| Rendu | **URP** (Universal Render Pipeline) | Tient 60 images/s sur un PC modeste et 30 sur Steam Deck (objectif P8) |
| Interface | **UI Toolkit** (UXML + USS, proche du HTML/CSS) | Le jeu est surtout des menus : on reprend la structure et la direction artistique (`docs/DIRECTION-ARTISTIQUE.md`) presque telles quelles |
| Langage | C# | Celui d'Unity |
| Cœur du jeu | Bibliothèque C# **sans dépendance à Unity** (`unity/Assets/Jeu/Coeur/`, assembly `Kickdrive.Coeur`, .NET Standard 2.1) | Testable sans Unity (en ligne de commande avec `dotnet test`, donc aussi depuis le cloud et dans GitHub Actions sans licence Unity) |
| Hasard | Même générateur que la version navigateur (`seed = seed × 16807 mod 2147483647`, `js/commun/outils.js`), en entiers 64 bits | Indispensable pour obtenir les mêmes résultats que la référence |
| Textes | Les fichiers `js/langues/fr.js` et `en.js` sont exportés en JSON (`unity/Assets/Jeu/Langues/fr.json`, `en.json`), mêmes clés, même fonction `tx(clé, valeurs)` | Le travail de traduction P2 déjà fait est repris tel quel |
| Sauvegarde | JSON versionné (même principe que `SAUV.v` / `SAUV.migr`), dans le dossier de sauvegarde de l'utilisateur et Steam Cloud | Pas d'import des sauvegardes navigateur : il n'y a pas encore de joueurs publics |
| Plateformes | **Windows** (Steam) en premier, **Steam Deck** vérifié ; **démo navigateur** = build Web d'Unity, à mesurer avant la bêta (taille, temps de chargement) | Décisions de la pré-production (Steam + démo navigateur) |
| Steam | Steamworks.NET (succès, Steam Cloud) à l'étape U5 | Bibliothèque libre (MIT), la plus utilisée avec Unity |
| Fichiers lourds | Git LFS pour les modèles, textures, sons (`.gitattributes` à la création du projet) | Le dépôt reste léger |
| Tests | 1) `dotnet test` sur le cœur à chaque PR ; 2) tests Unity (Unity Test Framework, EditMode et PlayMode) lancés sur le PC de Tim ou en CI avec GameCI quand la licence sera fournie | Garder le niveau de qualité actuel (test-saison, test-sauvegarde, captures) |

## Ce que devient la version navigateur

- Elle reste dans le dépôt, **figée comme référence**. Seuls changements permis : correction de bug (ticket `bug`), et outils d'export pour la migration (graines, résultats de référence, textes).
- Pas de nouvel écran ni de nouvelle traduction côté navigateur (la PR #344 des fenêtres est la dernière).
- Le site GitHub Pages et le `.exe` Electron restent en ligne pour les tests jusqu'à ce que la version Unity les remplace (étape U4).

## Les étapes de la migration

Chaque étape a sa porte, comme les étapes du studio. Les lignes du périmètre (P1 à P9) sont reprises dans la version Unity au fil des étapes.

| Étape | Contenu | Porte de sortie | Version | Date visée |
|---|---|---|---|---|
| **U0 · Fondations** | Projet Unity 6.3 LTS créé par Tim (`unity/`), Git LFS, `.gitignore` Unity, assembly `Kickdrive.Coeur`, `dotnet test` dans GitHub Actions, export des textes en JSON, export des **résultats de référence** de la version navigateur (graines 11, 4242, 987654 : matchs, saisons) | Le projet s'ouvre chez Tim et chez Charlo ; un test vide passe en CI | — | 20 déc. 2026 |
| **U1 · Moteur de match** | Port de `js/moteur/` (joueurs, match) en C# | Pour 1 000 matchs avec les mêmes graines : **mêmes scores et mêmes événements** que la référence | — | 17 janv. 2027 |
| **U2 · Carrière** | Port de `js/carriere/` (monde inventé, économie, semaine, saison, compétitions, mercato de l'IA, installations, objectifs) + sauvegarde | Le test-saison porté passe avec **les mêmes bornes** (`BORNES`) et donne les mêmes chiffres que la référence sur les 3 mondes | **0.3.0** | 14 févr. 2027 |
| **U3 · Écrans** | Accueil et création de carrière, Bureau, Équipe, Mercato, Saison, Club, Messages, fenêtres, options, crédits (P7), sauvegarde (P6), « pourquoi on a perdu » (P3), en UI Toolkit, FR + EN | Une carrière complète se joue à la souris, au clavier et à la manette ; captures comparées aux écrans de référence | **0.4.0** | 11 avr. 2027 |
| **U4 · Match 3D** | Terrain, voitures et livrées inventées, caméras, ralentis, sons, commentaire ; vue 2D de repli ; mesure de performance (P8) | Un match complet sans erreur ; 60 images/s en 1080p sur un PC modeste | **0.5.0 Alpha** | 30 mai 2027 |
| **U5 · Bêta et Steam** | Steamworks (succès, Steam Cloud), Steam Deck, équilibrage final, accessibilité, bêta fermée, build Web pour la démo | Portes de la Bêta de `docs/PLAN-PRODUCTION.md` | **0.9.0 Bêta** | 31 juil. 2027 |
| Version finale | Contrôles Steam, classification d'âge, page boutique (nom commercial vérifié, J4) | Steam accepte le jeu | 1.0.0-rc | 15 sept. 2027 |
| **Sortie** | | | **1.0.0** | **Octobre 2027** |

Pendant U0 à U2, les testeurs extérieurs (#324) continuent sur la version navigateur : le jeu, ses règles et sa boucle sont les mêmes, et leurs retours servent aux écrans Unity.

## État au 8 décembre 2026 et plan d'action

Le code des étapes U0 à U4 est arrivé sur `main` beaucoup plus tôt que prévu (PR #348 à #366, 7 et 8 déc.). Mais **du code fusionné n'est pas une porte franchie**. Règle de Tim (8 déc.) : **pas de passage de jalon sans validation du précédent**. Les portes se valident dans l'ordre, avec une preuve, dans le ticket #367. Depuis le 8 déc. au soir, U0 à U3 sont validées (U2 et U3 par dérogation de Tim) : la version Unity passe en **0.4.0**, puis en **0.5.0 (Alpha)** le 9 déc. après la validation de U4 par dérogation de Tim ; la référence navigateur reste en 0.2.0. Avant cela, le jeu restait en **0.2.0** (`unity/Assets/Jeu/Ecrans/Editeur/Construire.cs`) et l'étape U5 (Steam) ne s'ouvre pas.

| Étape | Code | Preuve déjà faite | Ce qui manque pour la porte | Pilote |
|---|---|---|---|---|
| U0 · Fondations | ✓ | CI `coeur-unity.yml` verte ; projet ouvert et construit chez Tim | Le projet s'ouvre chez Charlo | Charlo |
| U1 · Moteur | ✓ | 1 002 manches identiques au navigateur (`MoteurTests`) | Rien d'autre que la porte U0 | Claude |
| U2 · Carrière, 0.3.0 | ✓ | **Validée le 8 déc. par dérogation de Tim** (sans la session des 5 testeurs, reportée à la QA de l'Alpha). 3 carrières identiques sur 2 saisons, sauvegarde au caractère près (`CarriereTests`) | Session de 5 testeurs extérieurs (#324), problèmes en tickets | Charlo |
| U3 · Écrans, 0.4.0 | ✓ | **Validée le 8 déc. par dérogation de Tim** (sans vraie manette ; manette simulée, `docs/QA-PORTES-U0-U4.md`). Avant : captures dans les PR #355 à #362 | Une saison complète à la souris, au clavier et à la manette ; écrans FR et EN comparés à la référence | Charlo (QA), Claude (correctifs) |
| U4 · Match 3D, Alpha 0.5.0 | ✓ | **Validée le 9 déc. par dérogation de Tim** (sans vraie machine modeste ni Steam Deck : GPU intégré 167 images/s au 1 % en Bas, PR #400 ; à confirmer pendant l'Alpha). Avant : Match complet en 3D, 1 195 images/s sur le PC de Tim | 60 images/s en 1080p sur un **PC modeste**. TMview fait par Tim le 8 déc. Page Steam **reportée par Tim** (8 déc. : le jeu n'est pas encore sortable) : elle n'est plus une condition de l'Alpha | Charlo (mesure), Tim (nom, Steam) |
| U5 · Steam, Bêta 0.9.0 | — | — | Ne commence pas avant la porte U4 | — |

**Pilotes**

| Rôle de studio | Qui | Responsable de |
|---|---|---|
| Directeur du jeu et producteur | Tim | Valide la porte de l'Alpha, décide du périmètre ; compte Steam Direct, vérification TMview, licence Unity pour la CI (GameCI) |
| Programmation, intégration, art technique | Claude | Correctifs des tickets Bug venus des portes, tests, documents ; valide les portes U0 à U3 sur délégation de Tim quand la preuve est là |
| Assurance qualité et tests joueurs | Charlo | Porte U0 chez lui, campagne QA de U3 et U4, mesure sur PC modeste, session des 5 testeurs (#324) |

**Ordre de travail** : 1) Charlo ouvre le projet (U0) → U0 et U1 validées ; 2) #324 → 0.3.0 ; 3) campagne QA des écrans, bugs corrigés → 0.4.0 ; 4) mesure PC modeste → Alpha 0.5.0 (TMview fait, page Steam reportée par Tim). Pendant ce temps, aucune nouvelle fonctionnalité : seulement les correctifs des tickets Bug, les tests et la fin de P2 (#316). Les dates du tableau plus haut restent les dates d'engagement ; si les portes passent plus tôt, on avance sans les changer.

## Correspondance des dossiers

| Navigateur (référence) | Unity |
|---|---|
| `js/commun/` (outils, hasard, langue, sauvegarde, version) | `unity/Assets/Jeu/Coeur/Commun/` |
| `js/moteur/` | `unity/Assets/Jeu/Coeur/Moteur/` |
| `js/carriere/` | `unity/Assets/Jeu/Coeur/Carriere/` |
| `js/ecrans/` + `css/` | `unity/Assets/Jeu/Ecrans/` (UXML, USS, contrôleurs C#) |
| `js/spectacle/` | `unity/Assets/Jeu/Spectacle/` (scènes, caméras, sons) |
| `js/cartes/` | après la 1.0 |
| `js/langues/` | `unity/Assets/Jeu/Langues/*.json` |
| `tests/` | `unity/Tests/` (cœur, `dotnet test`) et `unity/Assets/Tests/` (Unity) |

Les règles de dépendance de `docs/ORGANISATION.md` restent valables : le cœur (moteur, carrière) ne connaît ni les écrans ni le spectacle.

## Qui fait quoi

- **Tim** : installe Unity Hub et Unity 6.3 LTS, crée le projet `unity/` (U0, Claude prépare les fichiers), valide chaque porte, décide de la licence CI (GameCI demande une licence Unity en secret GitHub, à créer par Tim).
- **Claude** : écrit le cœur en C# et ses tests (vérifiables depuis le cloud), les écrans et le match ; vérifie la compilation Unity sur le PC de Tim quand il est allumé ; tient ce document et les tickets.
- **Charlo** : tests extérieurs (#324), QA de chaque étape, tests Unity (#267 porté).

## Règles pendant la migration

1. Une étape commence quand la précédente a passé sa porte (U1 peut commencer pendant U0 dès que le cœur compile).
2. **Aucune règle de jeu ne change pendant le portage.** Une différence avec la référence est un bug du portage, sauf décision écrite de Tim. Les améliorations attendent un ticket `idée`.
3. Une PR = un sujet, comme avant. Les PR qui touchent `unity/Assets/Jeu/Coeur/Moteur/` ou `Carriere/Economie*` reçoivent l'étiquette `majeur`.
4. Les règles juridiques (`docs/JURIDIQUE.md`) s'appliquent à tous les fichiers ajoutés (modèles, sons, polices, paquets de l'Asset Store : licence et crédits obligatoires).

## Sources

- Licences et prix d'Unity : https://unity.com/products/pricing-updates (consulté le 7 déc. 2026)
- Versions d'Unity 6 et durée de support : https://unity.com/releases/unity-6-releases (consulté le 7 déc. 2026)
