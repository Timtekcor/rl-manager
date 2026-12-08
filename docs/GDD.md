# RL Manager · Document de conception du jeu (GDD)

Livrable 2 de la pré-production (ticket #305). Rédigé le 7 décembre 2026 à partir du code de `main` (après la PR #311).
**Document vivant** : toute PR qui change une règle du jeu met à jour la section concernée. Le code reste la référence des chiffres exacts ; ce document dit *ce que fait* chaque système, *pourquoi*, et *ce qu'il doit devenir*.

Légende de l'état : **Solide** (marche, testé) · **À finir** (marche, manques connus) · **Problème** (chevauche un autre système, ou ne sert à rien en jeu) · **Hors 1.0 ?** (à trancher au périmètre, `docs/PERIMETRE-1.0.md`).

Concept, public et piliers : `docs/CONCEPT.md`. Style visuel et sonore : `docs/DIRECTION-ARTISTIQUE.md`.

---

## 1. Boucles de jeu

**Boucle courte (une semaine)** : lire ses messages → régler l'entraînement et la tactique → recruter ou vendre → jouer ou simuler le tournoi de la semaine → voir les conséquences (forme, moral, argent, réputation).

**Boucle de saison** : 21 semaines (`CAL`), le **Circuit Kickdrive** (§9) : intersaison, split de printemps (3 Opens régionaux, Open 2c2, Major de printemps en LAN), mercato, split d'été (3 Opens, Open 1c1, Major d'été en LAN), l'été, le Mondial, la fin de saison (trophées, bilan, objectifs, contrats, retraites, progression).

**Boucle longue (une carrière)** : le manager signe dans un club, remplit (ou non) les objectifs du propriétaire, prolonge son contrat ou est licencié, peut prendre un autre poste, vise le titre mondial.

## 2. Le monde

- **7 régions** (`REG`) : Europe (16 clubs), Amérique du Nord (16), Amérique du Sud (12), MENA, Océanie, Asie-Pacifique, Afrique subsaharienne (8 chacune), avec une force relative (Europe 1,00 → Afrique subsaharienne 0,72) et des nationalités.
- **Clubs** : nom, sigle, couleurs, écusson dessiné par le jeu, réputation, budget, effectif, staff.
- **Monde inventé seul** (#313) : clubs, joueurs, écussons et livrées sont créés par le jeu (`newWorld`, `formerMonde` dans `js/carriere/monde.js`). Chaque club commence avec 3 joueurs et chaque région avec un nombre fixe de joueurs libres (`MONDE_LIBRES`), comme le monde mesuré par l'équilibrage. Voir `docs/JURIDIQUE.md`.
- Le monde vit seul : clubs de l'ordinateur qui recrutent (`aiMarket`), progression et déclin des joueurs, retraites, jeunes générés.
- État : **Solide**.

## 3. Joueurs

- **18 attributs de 1 à 20** en 3 familles (`ATTR` dans `js/moteur/joueurs.js`) :
  - mécaniques : contrôle aérien, dribble, frappe, kickoff, vitesse d'exécution, mécaniques avancées ;
  - jeu : rotation, gestion du boost, lecture du jeu, passes, défense, démos ;
  - mental : sang-froid, communication, adaptabilité, constance, professionnalisme, endurance.
- **Potentiel caché**, âge (pic vers 20–23 ans, baisse des mécaniques dès 24 ans), forme, moral, fatigue, traits (« Joueur de grands matchs », « Sujet au tilt »…).
- **5 rôles** (`ROLES`) : Playmaker, Finisseur, Ancre défensive, Électron libre, Polyvalent ; chaque rôle pondère des attributs différents. La **note générale** dépend du rôle.
- **Le talent est caché** : la *connaissance* d'un joueur (0–100, `know`) fixe la marge d'erreur des notes affichées (`unc` : jusqu'à ±9). Elle monte avec les recruteurs, l'analyste, la salle d'analyse et le suivi.
- État : **Solide**.

## 4. Moteur de match

- Fichiers : `js/moteur/` (zone `majeur`, décide Tim). Aucun affichage, résultats reproductibles par graine.
- Simule une manche de 5 minutes action par action : progression du ballon, tirs, arrêts, passes, démos, kickoff, prolongation à but en or. Pondérations par rôle (`PROG_W`, `SHOT_W`, `CHAL_W`, `DEMO_W`).
- Entrées : attributs, rôles, **synergie du trio**, tactique, niveau de l'entraîneur, forme du jour, voiture.
- Formats : **3c3, 2c2, 1c1** ; séries en BO5 et BO7 (finales).
- **Remplaçants** pendant un match (#281), à l'engagement suivant.
- Calage mesuré sur le RLCS (`tests/test-saison.js`) : ≈2,2 buts par équipe et par manche, 6,5 tirs cadrés, 4,2 arrêts, 2,5 démos par équipe en 3c3 ; prolongations 5–32 %.
- À décider : la PR #287 (Charlo) resserre les écarts (le favori d'un BO5 avec 10 points d'écart gagne 81 % au lieu de 94 %).
- État : **Solide**.

## 5. Tactique

- 6 réglages (`TACO` dans `js/ecrans/equipe.js`) : tempo, pression, boost (économe → voleur), style d'attaque (passing plays, solo, mixte, aérien, tirs de loin), démos, kickoff.
- Chaque réglage a un coût en face de son gain (exemple : pression haute = récupération haute mais contres).
- Pendant le match : consignes en direct (plan de jeu), remplacements.
- Après chaque manche, « Pourquoi vous avez perdu / gagné » (`js/ecrans/pourquoi.js`, #317) : 3 raisons tirées des événements du moteur (trous de rotation, contre-attaques, démos et supériorité numérique, boost, duels, engagements, arrêts, possession), chacune avec le réglage de tactique concerné. Lecture seule : le match n'est pas changé.
- État : **Fait** pour l'explication ; à affiner avec les tests joueurs.

## 6. Entraînement et progression

- Planning de 7 jours (`ACT` dans `js/carriere/entrainement.js`) : méca, scrims, VOD review, ranked, repos, stream ; préréglages (Équilibré, Intensif…). Chaque activité joue sur la forme, les mécaniques, le jeu, le mental et la fatigue.
- Entraînement ciblé par joueur (focus), améliorations achetées (un palier par joueur et par saison, `UPG`).
- État : **À finir** : deux façons de progresser (entraînement et amélioration payée) dont la seconde est un raccourci par l'argent ; à garder ou couper au périmètre.

## 7. Staff

- 5 postes (`STAFFR`) : entraîneur principal, entraîneur assistant, analyste, psychologue, recruteur(s). Chacun a un niveau et un salaire.
- Effets : l'entraîneur joue sur le match et la progression, l'analyste et les recruteurs sur la connaissance des joueurs, le psychologue sur le moral.
- État : **Solide**.

## 8. Recrutement et contrats (Mercato)

- Recherche, suivis et réseau (#159) ; valeur d'un joueur (`value`) selon la note, l'âge et le potentiel ; salaire demandé (`ask`).
- Négociation : salaire et durée ; prolongations ; libération et vente ; transferts entre clubs de l'ordinateur.
- Fenêtre de mercato en milieu de saison.
- **Règle d'effectif régional** (P4, #318) : au plus un joueur importé (d'une autre région) parmi les 3 titulaires. L'effectif garde au moins 2 joueurs de la région : libérer ou vendre le dernier est refusé. Les titulaires complétés automatiquement respectent la règle. Les clubs de l'IA ne recrutent que dans leur région.
- **Clauses** (P4, #318), choisies à la signature ou à la prolongation : indemnité de départ (aucune, 3 ou 6 mois de salaire, versée si on libère le joueur ; 3 mois pour les anciens contrats) et part des gains (0, 5 ou 10 % des gains de tournoi du club, versée au joueur). Une clause généreuse rend le joueur plus facile à convaincre (6 mois d'indemnité ≈ +3,6 % de salaire, 10 % des gains ≈ +10 %).
- État : **Fait** pour la 1.0 ; agents et clause libératoire négociée restent des idées pour une mise à jour.

## 9. Compétitions

Jeu Unity : **Circuit Kickdrive** (P14, #420, `unity/Assets/Jeu/Coeur/Carriere/Circuit.cs`). La saison garde ses 21 semaines et ses 11 tournois : le circuit leur donne une structure, des lieux et une fin de saison.

| Semaines | Phase | Épreuves |
|---|---|---|
| 0–1 | Intersaison | mercato |
| 2–8 | **Split de printemps** | Open 1, Open 2, Open 3 (régionaux, en ligne), Open 2c2 (semaine 7), **Major de printemps** (semaine 8, LAN) |
| 9–16 | **Split d'été** | mercato (9), Open 4, Open 5, Open 1c1 (13), Open 6, **Major d'été** (semaine 16, LAN) |
| 17–19 | Route vers le Mondial | été (17–18), **Mondial** (semaine 19, LAN) |
| 20 | Fin de saison | trophées, bilan, mercato |

- **Opens régionaux** (qualifs) : 16 ou 8 équipes de la région en élimination directe, en ligne, choisies sur les points du split ; le club du joueur y est toujours.
- **Points** (`PTS`) : chaque Open et chaque Major rapporte des points de split (`Pts.Sp`, remis à zéro après le Major) et des points de circuit (`Pts.Ss`, cumulés sur la saison). Opens 2c2 et 1c1 : prix et réputation, pas de points.
- **Majors** : 16 équipes en LAN, qualifiées sur les points du split avec des places par région (`QUOTA` : Europe 5, Amérique du Nord 4, Amérique du Sud 2, MENA 2, autres 1). **Mondial** : 16 équipes en LAN, mêmes places par région, sur les points du circuit.
- **LAN** : une ville hôte par LAN, tirée chaque saison (plus souvent en Europe et en Amérique du Nord), salle de 7 000 à 14 000 places pour un Major, 16 000 à 24 000 pour le Mondial. Le public et l'ambiance montent avec les tours et quand une équipe de la région hôte est encore là (servira au match 3D). Villes réelles et génériques, aucun nom d'événement réel.
- **Classement mondial des joueurs** (top 10, en direct) : note sur 100 = 40 % stats par manche (buts, passes, arrêts, tirs, MVP de manche, pondérées par la force de la région), 35 % résultats de l'équipe (points du circuit pondérés par la région, Majors et Mondial), 25 % niveau du joueur ; au moins 6 manches jouées.
- **Trophées de fin de saison** (début de la nouvelle saison, un message) : champion du monde (vainqueur du Mondial), MVP (1er du classement mondial), révélation (meilleur joueur de 20 ans ou moins), meilleur manager (club qui dépasse le plus son rang attendu d'après sa réputation de début de saison, parmi les 16 meilleurs ; managers inventés pour l'ordinateur), équipe-type (3 meilleurs joueurs de 3 clubs différents), top 10 mondial. Effets sur le club du joueur : moral +12 (MVP), +10 (révélation), +6 (équipe-type) ; confiance du propriétaire +5 (meilleur manager). Aucun prix en argent : l'économie ne change pas.
- **Palmarès** : chaque saison (Majors et Mondial avec vainqueur, finaliste, ville et public ; tous les trophées) est gardée dans la sauvegarde (clé `circuit`), pour l'histoire du club et les légendes (P21).
- **Sauvegarde d'avant P14** : si elle est chargée en cours de saison, cette saison finit à l'ancien format (« Major 1 », « Major 2 », pas de trophées) et le circuit commence à la saison suivante ; chargée en début de saison (semaines 0 à 2), le circuit commence tout de suite.
- Le joueur peut regarder le match en 3D, le suivre en résumé ou le simuler ; « Finir la manche » est bloqué 30 s au début de chaque manche.
- État : **Solide**.

## 10. Économie (zone `majeur`, décide Tim)

- Fichier unique `js/carriere/economie.js` : toutes les entrées et sorties passent par `payer`, `debiter`, `crediter`, avec un journal (`finLog`).
- **Entrées** : prix des tournois (`PRIZE`, jusqu'à 400 000 € pour le Mondial), sponsors selon la réputation (`SPONS`), aide de la ligue aux petits clubs (`AIDE`), streams, ventes de joueurs.
- **Sorties** : salaires des joueurs et du staff, frais de fonctionnement (`FRAIS`), améliorations, voitures, installations (bâtiments + entretien, matériel, lieu de vie), transferts.
- Garde-fous mesurés par `tests/test-saison.js` : un club non géré garde entre 0,6 et 1,3 fois son budget en 2 saisons ; aucune faillite automatique des petits clubs.
- État : **À finir** : trop de « puits d'argent » qui se recouvrent (voir §13).

## 11. Le club et le manager

- **Propriétaire** : objectif de saison selon le rang réel du club dans sa région (0 à 6, ≈2 fois sur 3 atteint en jouant à son niveau), bilan de mi-saison, confiance.
- **Contrat du manager** : durée, offre de renouvellement, licenciement si les objectifs ne sont pas tenus, reprise dans un autre club, fin de carrière.
- **Réputation** du club : évolue avec le classement, fixe sponsors et attrait.
- **Bilan de fin de saison** : résultats, finances par catégorie, objectifs.
- État : **Solide**.

## 12. Installations (Club › Installations)

- 4 bâtiments à 5 niveaux (`INST`) : centre d'entraînement (progression +8 % par niveau), salle d'analyse (connaissance +3 par semaine et par niveau), studio de création (streams +15 %, ventes de produits), académie (talent des jeunes +4 %).
- Coût = base × 1,6 par niveau ; entretien 300 € par niveau et par semaine.
- **Matériel** (onglet Matériel, ancien Base Camp fusionné par #319) : 8 catégories × 4 raretés, un équipement par catégorie ; chaque équipement ajoute de la progression à l'entraînement (+0,5 à +7,5 %), au plus +20 % au total, en plus du centre d'entraînement (`campProg`, appliqué dans `weekly`).
- **Lieu de vie** (onglet Lieu de vie) : 6 lieux du garage au stade ; le lieu actif réduit la fraîcheur perdue à l'entraînement (0 à 60 %). Un lieu acheté reste acquis.
- Aucun de ces bonus ne touche directement le match : la note monte par l'entraînement, une seule progression.
- État : **Solide** ; un seul système d'infrastructure depuis #319.

## 13. Systèmes qui se chevauchent (à trancher au périmètre)

| Système | Ce qu'il fait | Problème |
|---|---|---|
| ~~Base Camp~~ | **Réglé (#319)** : fusionné dans les installations (onglets Matériel et Lieu de vie), bonus de progression réellement appliqué | — |
| **Améliorations payées** (`UPG`) | +2 de note contre 20 000 à 131 000 € | Raccourci de l'entraînement par l'argent |
| **Concession** (Club › Concession) | 4 voitures originales (Aster, Bastion, Dart, Spectre), +1 sur 2 attributs | Petit effet, utile surtout comme cosmétique |
| **Boutique** (Club › Boutique) | 23 livrées de clubs inventés | Cosmétique pur dans un jeu de gestion ; doublon de nom avec la boutique de packs du mode Cartes |

Proposition (au périmètre) : fusionner Base Camp dans les installations, garder une seule progression par l'entraînement, garder Concession et Boutique comme cosmétiques sous un seul écran « Garage du club ».

## 14. Spectacle du match

- 3D Three.js r128 embarqué (marche hors ligne) : arène, voitures originales, ballon physique, mécaniques visibles (aériens, wall drive, flicks, démos), kickoff aux positions officielles, replays, caméra derrière la voiture ou vue TV, qualité adaptative.
- Vue 2D de repli et vue tactique.
- Son : foule, moteurs, boosts, touches, explosions de but ; **commentaire** écrit et voix pré-enregistrées (modèle libre Kokoro) ; musique de menu (5 styles, CC0).
- Résumé des moments forts, statistiques du match, notes des joueurs.
- État : **Solide**, performance sur petit PC non mesurée.

## 15. Écrans et prise en main

- Accueil en tuiles, création de carrière en 4 étapes (manager, club, offre, signature).
- 5 rubriques en onglets : **Bureau** (Régie, messages, objectifs), **Équipe** (Garage, tactique, entraînement, staff), **Mercato**, **Saison** (compétition, monde), **Club** (finances, installations, boutique, concession, sauvegarde).
- Tutoriel guidé par l'entraîneur du club (#168), premiers pas cochés (#76), clavier complet, version téléphone, audit d'accessibilité (#276).
- Paramètres : son, musique, graphismes, plein écran, crédits et licences.
- Langues (P2, #316) : français (référence) et anglais, choix dans Paramètres › Affichage. Textes dans `js/langues/fr.js` et `en.js`, lus par `tx('clé')` (`js/commun/langue.js`). Migration écran par écran : accueil, rubriques, paramètres et crédits d'abord ; le reste du jeu reste en français tant qu'il n'est pas migré. Anglais complet visé à la bêta 0.9.0.
- Profil du joueur (logo, records) et liste d'amis.
- État : **À finir** : écran Sauvegarde (#271), traduction anglaise (`docs/CONCEPT.md`, décision D).

## 16. Sauvegarde

- Navigateur (`localStorage`) avec copie de secours, versionnée (`SAUV.v`) et migrations testées ; code de sauvegarde à copier ; dans le `.exe`, fichier sur le disque (#283).
- État : **Solide**.

## 17. Mode Cartes (multijoueur, **Hors 1.0 ?**)

Presque un second jeu, façon Ultimate Team :
- Packs de cartes joueurs et staff (Bronze, Argent, Or, Or rare ; spéciales En feu, Mondial, Légende), animation d'ouverture, collection, chimie et postes.
- Divisions avec saisons de 4 semaines, objectifs du jour et de la semaine, passe de 30 niveaux, défis de composition, coupe du week-end, draft, évolutions.
- En ligne (Supabase), **seulement après l'accord du joueur** (#314) : équipes publiées comme adversaires, classement, salon à code pour un match en direct à deux.
- Sauvegarde et tirage à part : ne touche jamais la carrière.
- Problèmes ouverts : packs tirés sur l'ordinateur du joueur (triche facile, #272), données personnelles en ligne (`docs/JURIDIQUE.md`), pas de banc de remplaçants.
- Recommandation : `docs/CONCEPT.md`, décision G.

## 18. Ce que le concept promettait et qui n'existe pas encore

- Agents de joueurs.
- Burn-out et relations entre coéquipiers (le moral existe, pas les relations).
- Méta qui change d'une saison à l'autre.

Ces manques sont des candidats pour le périmètre de la 1.0 : ils servent directement les piliers, contrairement à plusieurs systèmes ajoutés (§13).
