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
- Renouvellement (P18, jeu Unity, § 21) : le potentiel s'érode après le pic, les jeunes éclosent ou déçoivent, les clubs de l'ordinateur lancent des jeunes formés chez eux ; la note moyenne du monde est mesurée sur 10 saisons (`FormationTests.MondeStableSurDixSaisons`).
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

## 4 bis. Direct interactif (P15, #421, jeu Unity)

Le match où vos décisions se voient (pilier 3). Code : `unity/Assets/Jeu/Coeur/Carriere/DirectInteractif.cs` (`BordTerrain`, `Elan`, `SerieDirecte`), écran `Ecrans/MatchDirect.cs`, bilan `Ecrans/BilanSerie.cs`. Tests : `DirectInteractifTests`.

- **Principe moteur** : sans décision, rien ne change (même tirage que `SimRest`, l'ordinateur ne prend jamais de décision). Une décision change pour un temps les attributs du jour (`EnJeu.A`, après le resserrement) et les poids de rôle (`EnJeu.Poids` : progression, tir, duel, démo, arrêt) de **vos** joueurs seulement. Aucun tirage nouveau. Rien n'est sauvegardé en plus (le direct n'est pas dans la sauvegarde ; seul le moral d'un joueur vexé par un recadrage change).
- **Élan** (−100 à +100, + = vous) : lu dans les événements, retombe tout seul (τ = 30 s de jeu, demi-vie ≈ 21 s). Poussées : but ±40, démo ±9, contre-attaque ±7, action dangereuse ±5 (±2 sinon), ballon récupéré ±3, engagement ±2, tir arrêté ou à côté +3 pour l'attaquant (un gros arrêt : +1 pour le défenseur), démo ratée +2 pour la cible. Affiché en barre bleue/orange sous le tableau d'affichage, cadre jaune au-delà de 55.
- **Moment clé** : quand l'élan dépasse ±55 et a basculé d'au moins 75 points en 40 s de jeu (pas avant 25 s), le direct se met en pause. Au plus 1 par manche et 2 par série (mesuré : 0,8 à 1 par série). Contre vous : *changer d'approche* (réglage de tactique tiré de la pire raison « Pourquoi » de la manche, + toute l'équipe +3 % pendant 60 s, élan adverse cassé de moitié), *replacer X* (le joueur le moins en vue passe en consigne « défense » pour la série, + défense +3 % pendant 60 s), *laisser jouer*. Pour vous : *enfoncer le clou* (attaque +6 % pendant 45 s), *garder la maîtrise* (défense +6 % pendant 60 s), *laisser jouer*. Laisser jouer : un groupe calme (sang-froid ≥ 12) +3 % pendant 45 s, un groupe nerveux (≤ 7) −3 %. Un moment clé passé sans répondre (simulation, « finir la manche », Échap) n'a aucun effet.
- **Temps mort** : 1 par manche, pendant le direct (bouton, T ou Y). Pause, trois messages : *calmer le jeu* (défense, rotation, lecture, sang-froid +10 % × réaction, 90 s), *mettre la pression* (frappe, dribble, vitesse, aérien, passes, flair +13 % × réaction, défense et rotation un peu moins, 90 s), *changer le plan de jeu* (réglage de tactique proposé + tout +6,5 % × réaction, 90 s). L'élan adverse est cassé (30 % gardés). Mesuré sur 1 000 manches équilibrées : mené d'un but à mi-manche, *mettre la pression* donne +4 à +5 points de victoire de manche, *changer le plan* +5 ; devant d'un but en fin de manche, *calmer* +1 à +6 (bornes de test : +3 à +8 %).
- **Réaction selon le caractère** (P11) : calmer aide surtout les nerveux (1 + (10 − sang-froid) × 0,05) ; pousser plaît aux egos et aux calmes, mais un joueur au sang-froid ≤ 5 s'emballe (réaction −0,4) ; le plan est mieux appliqué par les pros ; un leader (≥ 15) sur le terrain ajoute 0,15. La réaction attendue (bonne, mitigée, mauvaise) est montrée avant de choisir.
- **Consignes individuelles** (pour la série, modifiables avant et pendant les manches) : *attaque* (plus de progression et de tirs, moins d'arrêts ; frappe et dribble +5 %), *défense* (moins de tirs, plus de duels et d'arrêts ; défense, rotation, lecture +5 %), *démos* (démos ×2,6 ; démolition +10 %). Adhésion 0,3 à 1,3 : professionnalisme, rôle (un ailier ou un finisseur en défense rechigne, un ancre aussi en attaque), et un gros ego (> 11) n'aime pas rester en défense.
- **Recadrer** un joueur (1 fois par joueur et par manche, 60 s) : sang-froid ≥ 12 ou pro ≥ 15 : +7 % ; sang-froid ≤ 6, ou ego ≥ 15 avec sang-froid ≤ 10 : il le prend mal (−5 % environ et −3 de moral) ; sinon +3 %.
- **Vitesses** : ×1, ×2, ×4, *moments clés* (le direct saute jusqu'au prochain but, moment clé, prolongation ou fin de manche), *résultat immédiat* (le reste de la série simulé, identique à `SimRest`).
- **Bilan** : chaque décision est jugée à la fin de sa manche (« Votre temps mort (mettre la pression) à 1-2 a renversé la manche », buts pour et contre ensuite) dans le récapitulatif de manche et le bilan de série.
- **Reste à faire** : voix des casters sur les décisions (P16), décisions de l'ordinateur (non prévu : l'IA reste identique).

## 5. Tactique

- 6 réglages (`TACO` dans `js/ecrans/equipe.js`) : tempo, pression, boost (économe → voleur), style d'attaque (passing plays, solo, mixte, aérien, tirs de loin), démos, kickoff.
- Chaque réglage a un coût en face de son gain (exemple : pression haute = récupération haute mais contres).
- Pendant le match : consignes en direct (plan de jeu), remplacements, et depuis P15 temps morts, moments clés, consignes individuelles et recadrage (§ 4 bis).
- Après chaque manche, « Pourquoi vous avez perdu / gagné » (`js/ecrans/pourquoi.js`, #317) : 3 raisons tirées des événements du moteur (trous de rotation, contre-attaques, démos et supériorité numérique, boost, duels, engagements, arrêts, possession), chacune avec le réglage de tactique concerné. Lecture seule : le match n'est pas changé.
- **Rapport sur l'adversaire** (P17, #423, jeu Unity : `Coeur/Carriere/RapportAdverse.cs`, écran `Ecrans/AnalyseUi.cs`, bouton sur le Bureau et dans Compétition avant une série) : style d'attaque et intensité (agressif, patient, bloc bas et contre, équilibré), joueur dangereux (note estimée ± marge, son arme), 2 points faibles et 1 point fort (moyennes estimées des titulaires), forme récente (séries du tournoi en cours et du précédent), et une recommandation de 1 ou 2 réglages applicable d'un clic. **Fiabilité** de 5 à 97 % = 8 + connaissance moyenne des titulaires × 0,5 + (niveau de l'analyste − 4) × 2,5 + salle d'analyse × 4 : plus elle est basse, plus les attributs sont bruités et plus le style risque d'être mal lu (le rapport peut se tromper et le dit). Hasard à part (graine de la partie, semaine, adversaire) : même rapport toute la semaine, aucun tirage du hasard principal. Les conseils suivent ce que le moteur récompense : défense ou rotation faibles → tempo rapide ; boost faible → voleur ; aérien faible → jeu aérien ; sinon pression haute ; contre une équipe agressive, pression moyenne (une équipe qui perd le ballon en pressant haut offre un contre).
- **Analyse d'après-match** (P17, onglet « Analyse du match » du bilan de série, série entière ou manche par manche ; `Coeur/Carriere/Analyse.cs`) : cartes de chaleur par équipe et par joueur (positions données par le moteur après chaque action, tenues pendant la durée de l'action, dans le sens de l'attaque ; palette à luminosité croissante, viridis en mode daltonien), possession, temps dans la moitié adverse, tirs et tirs cadrés, buts attendus (somme des chances de but calculées par le moteur au moment du tir), occasions (arrivées dans la zone de tir), duels (engagements, dribbles, récupérations), boost moyen et temps à sec (sous 15, seuil où le moteur pénalise), rotation (temps en dernier défenseur, dans la moitié adverse). Puis **3 enseignements** en mots choisis comme les raisons de P3 (défaite → les plus défavorables) : tournant du match (« Vous avez perdu le milieu après la 3e minute »), boost, rotation ou ancre, duels, finition, occasions, territoire, joueur adverse qui a fait mal, votre joueur décisif. Lecture seule : aucun tirage, aucun résultat ne change (test `RienNeChangeLesResultats`).
- État : **Fait** pour l'explication ; à affiner avec les tests joueurs.

## 6. Entraînement et progression

- Planning de 7 jours (`ACT` dans `js/carriere/entrainement.js`) : méca, scrims, VOD review, ranked, repos, stream ; préréglages (Équilibré, Intensif…). Chaque activité joue sur la forme, les mécaniques, le jeu, le mental et la fatigue.
- Entraînement ciblé par joueur (focus), améliorations achetées (un palier par joueur et par saison, `UPG`).
- État : **À finir** : deux façons de progresser (entraînement et amélioration payée) dont la seconde est un raccourci par l'argent ; à garder ou couper au périmètre.

## 7. Staff

- 5 postes (`STAFFR`) : entraîneur principal, entraîneur assistant, analyste, psychologue, recruteur(s). Chacun a un niveau et un salaire.
- Jeu Unity (P21) : des joueurs retraités arrivent sur le marché du staff, avec un rôle et un niveau tirés de leur carrière (§ 21).
- Effets : l'entraîneur joue sur le match et la progression, l'analyste et les recruteurs sur la connaissance des joueurs, le psychologue sur le moral.
- État : **Solide**.

## 8. Recrutement et contrats (Mercato)

- Recherche, suivis et réseau (#159) ; valeur d'un joueur (`value`) selon la note, l'âge et le potentiel ; salaire demandé (`ask`).
- Négociation : salaire et durée ; prolongations ; libération et vente ; transferts entre clubs de l'ordinateur.
- Fenêtre de mercato en milieu de saison.
- **Règle d'effectif régional** (P4, #318) : au plus un joueur importé (d'une autre région) parmi les 3 titulaires. L'effectif garde au moins 2 joueurs de la région : libérer ou vendre le dernier est refusé. Les titulaires complétés automatiquement respectent la règle. Les clubs de l'IA ne recrutent que dans leur région.
- **Clauses** (P4, #318), choisies à la signature ou à la prolongation : indemnité de départ (aucune, 3 ou 6 mois de salaire, versée si on libère le joueur ; 3 mois pour les anciens contrats) et part des gains (0, 5 ou 10 % des gains de tournoi du club, versée au joueur). Une clause généreuse rend le joueur plus facile à convaincre (6 mois d'indemnité ≈ +3,6 % de salaire, 10 % des gains ≈ +10 %).
- État : **Fait** pour la 1.0 (version navigateur). Le jeu Unity va plus loin avec le mercato d'intersaison P13 ci-dessous.

### Mercato d'intersaison (P13, #419, jeu Unity)

Code : `unity/Assets/Jeu/Coeur/Carriere/Mercato.cs` et `Agents.cs` ; tests : `unity/Tests/Coeur.Tests/MercatoTests.cs` ; textes : clés `p13.*` et `coeur.p13.*`. Sauvegarde : clé `merc` (négociations, rumeurs, journal, annonces, refus) et `cl` (clause libératoire) dans le contrat ; une partie d'avant P13 se charge sans eux. Hasard : générateur dérivé de la graine de la partie, jamais celui du monde.

**Fenêtres** : semaines 0, 1, 9 et 20 (`Merc`). L'**intersaison** va de la semaine 20 aux semaines 0 et 1 de la saison suivante ; la **journée de clôture** est la semaine 1 (et la semaine 9 pour la fenêtre d'hiver). Un agent libre se signe toute l'année ; un joueur sous contrat ne s'achète que fenêtre ouverte.

**Agents** : 36 agents inventés (prénom + nom tirés de listes fixes), 4 styles. L'agent d'un joueur se déduit de son id et de son caractère (P11) : un mercenaire ou une star va plutôt chez un requin, un fidèle chez un loyal, un jeune ou un discret chez un protecteur. 17 ans ou moins : pas d'agent (la famille négocie, patience 4, tolérance 0,4).

| Style | Nombre | Commission (% d'une saison de salaire, payée à la signature) | Patience (tours) | Exigence (salaire demandé) | Tolérance sous sa demande | Particularité |
|---|---|---|---|---|---|---|
| Requin | 12 | 10 % | 3 | +12 % | 0,15 | prime de 3 mois, veut une clause libératoire et 6 mois d'indemnité ; pousse au départ un joueur ≥ 72 dans un club de réputation < 60 (35 % par semaine de mercato) ; boude 6 semaines après une rupture |
| Loyal | 10 | 5 % | 5 | +3 % | 0,4 | seuil −0,05 |
| Pressé | 8 | 7 % | 2 | +6 % | 0,5 | prime d'un mois, seuil −0,15 |
| Protecteur | 6 | 6 % | 4 | +5 % | 0,3 | compte deux fois le rôle promis |

**Négociation en plusieurs tours** (`OuvrirNego`, `ProposerTransfert`, `PayerClause`, `ProposerContrat`, `AccepterContreOffre`) :
1. **Club vendeur** (joueur sous contrat) : demande = valeur × 1,25 si c'est un de ses 2 meilleurs × 1,15 s'il est plus réputé que vous × 0,6 si le contrat finit cette saison (0,85 la suivante). Offre ≥ demande : accord. Offre ≥ 75 % : contre-offre à (2 × demande + offre) / 3, patience −1. En dessous : offre insultante, patience −2. Patience du club : 3 ; à 0, le joueur n'est plus à vendre pendant la fenêtre. **Clause libératoire** : la payer saute cette étape, le club ne peut pas refuser. L'argent ne part qu'à la signature du joueur.
2. **Agent** : il ouvre avec sa demande (salaire = prix × (1 + exigence), durée 2 saisons, 3 à partir de 27 ans, prime selon le style, clause libératoire de 1,5 × la valeur si ambition ≥ 13 ou requin, 6 mois d'indemnité si requin, 5 % des gains si ego ≥ 14, rôle titulaire s'il est au niveau de vos titulaires). Score d'une offre = (salaire équivalent / prix − 1) × 5 + réputation ((rép. du club − (note − 25 + 1,5 × (ambition − 10))) / 25) + rôle (titulaire +0,35, rotation 0 ou −0,2 si ambition ≥ 14, remplaçant −0,45 ; × 2 chez un protecteur) + prolongation (loyauté × 0,04 + (confiance P11 − 50) / 100) − 0,15 pour 1 saison après 24 ans, +0,1 pour 3 saisons à 27 ans et plus, −0,1 pour 3 saisons si ambition ≥ 15 et 23 ans au plus + clauses P4 + clause libératoire (0,25 × (2 − clause / valeur), borné 0–1, × 1,4 si ambition ≥ 13 ; aucune clause : −0,15 si ambition ≥ 14 ou requin) − 5 × exigence, ± 0,05 de bruit. Salaire équivalent = salaire + prime × 1,1 (1,3 chez un requin) / (12 × durée). L'agent signe si le score atteint son **ancre** = max(seuil du style, score de sa demande − tolérance), et toujours si l'offre vaut au moins sa dernière demande (même score sans bruit : il ne rompt jamais sur ses propres termes). Sinon contre-offre (vos termes, salaire monté juste ce qu'il faut ; s'il dépasse de 25 % sa demande, il revient à sa demande), patience −1 ; plus de 0,7 sous l'ancre : offre insultante, retour à sa demande, patience −2. Patience à 0 : rupture, l'agent ne vous reparle pas avant 4 semaines (6 pour un requin), et pour une prolongation le joueur perd 5 de moral et 5 de confiance. Une négociation s'efface après 3 semaines ; un joueur dont la demande dépasserait 2,2 × son prix refuse d'entrée (« le projet ne l'intéresse pas »).
3. **Signature** : indemnité + prime + commission débitées (lignes « Transfert : … », catégorie Recrutement), clauses écrites au contrat, moral +6, confiance +4. **Rôle promis** titulaire ou rotation = promesse P11 (4 semaines, 3 titularisations ; 6 semaines, 3). Effectif de 5 joueurs au plus.

**Joueur qui veut partir** (P11 `VeutPartir`) : il refuse de prolonger ; pendant chaque semaine de mercato, un club (celui de la rumeur, sinon un des 4 plus réputés qui ont les moyens, de sa région d'abord) offre 80 à 100 % de sa valeur. Refuser (ou laisser l'offre sans réponse jusqu'à la clôture) : moral −8 (−12 si ego ≥ 15), confiance −8, rancune +1. Au **2e refus**, s'il a un ego ≥ 13, une loyauté ≤ 8 ou un agent requin, il lance un ultimatum et **force son départ à la clôture** : vendu au club le plus réputé qui peut payer 75 % de sa valeur. Sinon il « fait la grève » : moral ramené à 25. Pour un joueur qui ne veut pas partir, refuser une offre garde la règle d'avant (ambition > 13 : moral −10).

**Clause libératoire de vos joueurs** : pendant chaque semaine de mercato, le club le plus réputé que vous, qui a l'argent et pour qui le joueur est au niveau (note ≥ son trio − 2), la paie avec 20 % de chances (+25 % si le joueur veut partir, +15 % avec un agent requin). Vous ne pouvez pas refuser. Vos anciens contrats n'ont pas de clause ; ceux de l'ordinateur sans clause écrite en ont une dans 45 % des cas, de 40 à 80 mois de salaire.

**Mercato de l'ordinateur** (en plus de `aiMarket`, inchangé) : chaque semaine de fenêtre, par club, 8 % de chances (4 % hors intersaison, + fiabilité × 0,6 si une rumeur plausible le cite) de faire une offre à un club moins réputé de sa région pour un joueur qui dépasse son plus faible de 4 points : offre 85–105 % de la valeur, le vendeur demande 100 % (125 % pour un de ses 2 meilleurs, +15 % le dernier jour), contre-offre à mi-chemin acceptée jusqu'à 120 % (130 % le dernier jour), sinon l'acheteur lève la clause si elle tient dans 70 % de son budget et 2 fois la valeur. En intersaison seulement : **super-équipe** (40 % par région et par fenêtre, une au plus : un des 3 clubs les plus réputés prend le meilleur joueur d'un club plus petit, ou paie sa clause si le vendeur est dans les 4 plus réputés), **échange** (20 %, un au plus : deux clubs s'échangent des joueurs de note voisine, ±3, à des postes qui leur manquent), **pépites** (4 % par club, deux au plus par région : un agent libre de 18 ans au plus, potentiel ≥ 15). **Plafond** : après un transfert, le trio de l'acheteur ne dépasse pas de plus de 3 points le meilleur trio des autres clubs de la région. Effectif stable (le plus faible de l'acheteur s'en va, le vendeur signe le meilleur agent libre de sa région). Journée de clôture : 1 à 3 transferts de dernière minute (1 en semaine 9). Mesuré sur 3 saisons (3 mondes) : 10 à 40 transferts par intersaison, 1 à 10 en hiver ; aucun club ne change plus de 3 joueurs par fenêtre. Super-équipe : ses 3 meilleurs joueurs sont dans le top de la région (5 pour 8 clubs, 6 pour 12, 8 pour 16).

**Rumeurs** : 3 à 6 par semaine les semaines 8, 19, 20 et 0 ; 65 % plausibles (ce que le club veut vraiment, fiabilité 55–90), le reste de l'intox (15–60). En mots : peu fiable (< 45), plausible, source sûre (≥ 70). Une rumeur plausible pousse le club à passer à l'acte ; à la clôture, chaque rumeur est confirmée (le joueur est dans ce club) ou démentie. Pour vos joueurs : une rumeur (et un message) sur celui qui veut partir, sinon 35 % sur votre meilleur joueur ; l'offre suit pendant la fenêtre. Celui qui veut partir fait l'objet d'une rumeur **« départ »** une seule fois par saison (ensuite, ce sont des rumeurs « intérêt »). Une rumeur active identique (joueur, club, type) n'est jamais doublée. Chaque mouvement tranche tout de suite les rumeurs actives sur le joueur (confirmée si elle annonçait ce club, ou ce départ ; une prolongation confirme la rumeur de prolongation) ; la clôture tranche les autres.

**Lien avec la presse (P12)** : les rumeurs du mercato (`S.Merc.Rumeurs`) sont la **seule source de vérité** ; l'écran du mercato (`RumeursMercato()`), le fil Flux et les conférences (`RumeursSurJoueur`) lisent les mêmes. La presse écoute le mercato (`PresseMercato`, un `IEcouteMercato` branché à la création de la carrière) : chaque nouvelle rumeur reçoit un post d'un média dont la fiabilité est proche de la sienne (le média est gardé dans la rumeur), sauf « super-équipe » (déjà couverte par le transfert). Chaque mouvement passe **une fois** par le journal (`Enregistrer`) et donne **un** post (`PresseTransfert`) : transferts de l'ordinateur (y compris `aiMarket`), échanges, pépites, clauses, départs forcés, ventes (offres acceptées via `RepondreOffre`, ou `VendreJoueur`) et signatures après négociation ; pas de post pour une prolongation ni pour un agent libre signé sans bruit (non majeur). Mesure (12 mondes, 2 saisons sans gestion, presse et mercato ensemble) : budget fin/début ×1,17 (borne 0,6–1,3).

**Journal et annonces** : chaque mouvement est journalisé (type transfert, clause, échange, libre, premier contrat, départ forcé, vente, recrue, prolongation ; majeur si note ≥ 75 ou indemnité ≥ 50 000 €). Chaque transfert de votre club et chaque transfert majeur produit une **annonce officielle** (club et couleurs, joueur, âge, note, indemnité, salaire, fin de contrat, record du mercato, citation du joueur selon son caractère : 7 familles × arrivée, prolongation, départ × 2 phrases). Bilan de clôture dans les actualités du monde : nombre de transferts, dont ceux du dernier jour.

**Équilibrage** (`SaisonBornesTests`, 12 mondes, 2 saisons sans gestion) : budget ×1,16 en moyenne (×1,07 avant P13, borne 0,6–1,3 : des joueurs qui veulent partir finissent vendus quand le manager ne répond pas), note moyenne 74,4 (+3,9), meilleure contre dernière 91 %.

- État : **Nouveau** (cœur et tests ; écrans à brancher).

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
- **Cérémonie des trophées** (écran `Ecrans/Ceremonie.cs`) : au premier « Continuer » qui ouvre la nouvelle saison, les trophées sont révélés un par un (MVP, révélation, meilleur manager, équipe-type, top 10, champion en dernier), avant les messages importants du début de saison, qui s'ouvrent ensuite ; A / Entrée pour le suivant, B / Échap pour passer ; vue une fois par saison (clé `ceremonie` de `Partie.Autres`), revue à volonté depuis Saison › Compétition › Palmarès. Compétition montre aussi le calendrier par phases, le classement du circuit avec sa ligne de qualification et le top 10 mondial.
- **Palmarès** : chaque saison (Majors et Mondial avec vainqueur, finaliste, ville et public ; tous les trophées) est gardée dans la sauvegarde (clé `circuit`), pour l'histoire du club et les légendes (P21).
- **Sauvegarde d'avant P14** : si elle est chargée en cours de saison, cette saison finit à l'ancien format (« Major 1 », « Major 2 », pas de trophées) et le circuit commence à la saison suivante ; chargée en début de saison (semaines 0 à 2), le circuit commence tout de suite.
- Le joueur peut regarder le match en 3D, le suivre en résumé ou le simuler ; « Finir la manche » est bloqué 30 s au début de chaque manche.
- État : **Solide**.

## 10. Économie (zone `majeur`, décide Tim)

- Fichier unique `js/carriere/economie.js` : toutes les entrées et sorties passent par `payer`, `debiter`, `crediter`, avec un journal (`finLog`).
- **Entrées** : prix des tournois (`PRIZE`, jusqu'à 400 000 € pour le Mondial), sponsors selon la réputation (`SPONS`), aide de la ligue aux petits clubs (`AIDE`), streams, ventes de joueurs, gain de chaque série jouée (`MGAIN` : 900 € si gagnée, 400 € si perdue, + 150 € par manche gagnée ; Unity, 9 déc. 2026 : payé aussi quand on simule la série, #445, puis ×0,75 pour rester dans les bornes avec les revenus des lots A–D).
- **Sorties** : salaires des joueurs et du staff, frais de fonctionnement (`FRAIS`), améliorations, voitures, installations (bâtiments + entretien, matériel, lieu de vie), transferts.
- Garde-fous mesurés par `tests/test-saison.js` : un club non géré garde entre 0,6 et 1,3 fois son budget en 2 saisons ; aucune faillite automatique des petits clubs.
- État : **À finir** : trop de « puits d'argent » qui se recouvrent (voir §13).
- Jeu Unity : sponsors négociés, créateurs, streams, fans, collections et maison d'équipe (P20) : § 21.

## 11. Le club et le manager

- **Propriétaire** : objectif de saison selon le rang réel du club dans sa région (0 à 6, ≈2 fois sur 3 atteint en jouant à son niveau), bilan de mi-saison, confiance.
- **Contrat du manager** : durée, offre de renouvellement, licenciement si les objectifs ne sont pas tenus, reprise dans un autre club, fin de carrière.
- **Réputation** du club : évolue avec le classement, fixe sponsors et attrait. La réputation **du manager** est à part (§ 21).
- **Bilan de fin de saison** : résultats, finances par catégorie, objectifs.
- État : **Solide**.

## 12. Installations (Club › Installations)

- 4 bâtiments à 5 niveaux (`INST`) : centre d'entraînement (progression +8 % par niveau), salle d'analyse (connaissance +3 par semaine et par niveau), studio de création (streams +15 %, ventes de produits), académie (talent des jeunes +4 %).
- Jeu Unity (P18, § 21) : l'académie fait aussi progresser l'équipe académie (+8 % par niveau), améliore la promotion annuelle (+5 % de qualité par niveau, un 3e jeune au niveau 3) et les chances d'y voir naître une pépite (+4 % par niveau).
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
- **Diffusion de niveau pro (P16, #422, jeu Unity)** — présentation seulement, ne change aucun résultat ni aucune stat :
  - *Entrée des équipes* avant la première manche d'une série regardée : en LAN la ville et la salle du Circuit (public, faisceaux, fumée, jets d'étincelles), en ligne le studio de la plateforme inventée Glint ; cartons des titulaires (visage, rôle, note) puis face-à-face (niveau moyen, format, rivalité P12). Environ 15 s, sautable (A / Entrée).
  - *Duo de casters* de Glint (commentateur d'action + analyste, pseudos inventés, un duo par épreuve) en bandeau sous-titré : l'analyste explique l'élan (buts de suite, but contre le cours du jeu), le joueur en feu (2 buts dans la manche ou 3 dans la série), le gardien « mur » (3 arrêts), la rivalité et les tendances (tirs, possession) ; variantes FR/EN tirées sans répétition rapprochée.
  - *Ralenti de chaque but* : à ×1 trois angles (derrière le buteur à 0,5×, latéral à 0,4×, caméra du but à 0,3×), à ×2 un seul, aucun à ×4 ; volet au logo du jeu entre les angles (fondu si animations réduites), sautable.
  - *Stats façon télé* entre les manches (buts, tirs, arrêts, possession, boost moyen, démos) ; *homme du match* en fin de série : meilleure note moyenne + 0,4 par MVP de manche, dans l'équipe gagnante sauf exploit (perdant ≥ 1,5 point au-dessus).
  - Effets coûteux (fumée, faisceaux, étincelles) coupés en qualité Bas ; caméras fixes avec les animations réduites.
- **Arènes et public (P25, #431, jeu Unity)** — présentation seulement, le terrain (dimensions, murs, buts) et la caméra de diffusion ne changent pas :
  - *Studio* (Opens, 2c2, 1c1) : salle de diffusion néon intimiste, mur LED géant derrière le terrain, petites tribunes ; jets de CO2 au but. *Plein air* (Majors) : arène extérieure au coucher du soleil, ciel, ville et collines dans la brume, mâts d'éclairage, tableau d'affichage ; canons à confettis au but. *Finale* (Mondial) : grand stade couvert à deux anneaux, ruban LED, écran géant, couronne de projecteurs ; pyrotechnie au but. Choix : `Arenes.Pour(type de l'épreuve)` (cœur).
  - Public animé (billboards, un appel de dessin) : remplissage = public / capacité de la salle en LAN (35 à 100 %), 85 % au studio ; ferveur = ambiance de la salle. Il se lève quand le ballon approche d'un but, exulte au but (supporters de l'équipe qui marque bras levés, vague lumineuse à ses couleurs depuis son but), se lève sur un gros arrêt ou une démo, lance une « ola » quand le match est calme. Densité 1 400 / 4 500 / 9 000 spectateurs (Bas / Moyen / Haut).
  - Tableau d'affichage et écrans : score aux couleurs des côtés, icône de lecture pendant les ralentis, couleur de l'équipe qui marque au but. Capture : `-ecran direct -arene studio|pleinair|finale`.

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

- Agents de joueurs : faits dans le jeu Unity (P13, § 8).
- Burn-out et relations entre coéquipiers (le moral existe ; la relation manager-joueur et le vestiaire existent depuis P11, voir § 19).
- Méta qui change d'une saison à l'autre.

Ces manques sont des candidats pour le périmètre de la 1.0 : ils servent directement les piliers, contrairement à plusieurs systèmes ajoutés (§13).

## 19. Personnalités et discussions (P11, #417, jeu Unity)

Code : `unity/Assets/Jeu/Coeur/Carriere/Vestiaire.cs` ; tests : `unity/Tests/Coeur.Tests/VestiaireTests.cs` ; textes : clés `p11.*` et `coeur.p11.*` de `Langues/unity-fr.json` et `unity-en.json`.

### Caractère (tous les joueurs du monde)

Six facettes de 1 à 20, **jamais montrées en chiffres** : un portrait (« Leader calme », « Star capricieuse »…), jusqu'à 3 mots-clés et un niveau en mots par facette (très faible à très élevé). Le caractère n'est ni tiré au hasard ni sauvegardé : il se déduit du joueur, donc une ancienne sauvegarde donne le même caractère.

| Facette | Calcul |
|---|---|
| Ambition | `amb` (tiré à la création, 4–19) |
| Loyauté | `loy` (3–19) |
| Maîtrise de soi | 21 − `tilt`, +2 « Joueur de grands matchs », −2 « Sujet au tilt » (distincte de l'attribut de match « sang-froid ») |
| Professionnalisme | attribut `pro` |
| Ego | 4 + (empreinte FNV-1a de l'id + « #ego ») mod 11 + (ambition − 11) × 0,3 ; +3 « Créatif imprévisible », +2 « Joueur de grands matchs », +1 « Leader vocal », −2 « Bourreau de travail » |
| Leadership | 3 + (empreinte de l'id + « #lead ») mod 9 + 7 si « Leader vocal » + 0,6 par an au-delà de 19 ans + (communication − 10) × 0,25 |

Portrait : le premier qui colle dans l'ordre Star capricieuse (ego ≥ 15, pro ≤ 9), Leader calme (leadership ≥ 14, maîtrise ≥ 12), Meneur au sang chaud (leadership ≥ 14), Compétiteur exigeant (ego ≥ 15, ambition ≥ 14), Fidèle (loyauté ≥ 16, ego ≤ 10), Mercenaire (loyauté ≤ 6, ambition ≥ 13), Tête brûlée (maîtrise ≤ 5), Pro exemplaire (pro ≥ 15), Ambitieux (ambition ≥ 16), Discret (ego ≤ 6, leadership ≤ 8), Imperturbable (maîtrise ≥ 15), sinon Équilibré. Mots-clés (3 au plus) : Leader (≥ 14), Ego fort (≥ 15), Ambitieux (≥ 15), Fidèle (≥ 15), Calme (≥ 15), Nerveux (maîtrise ≤ 5), Pro (≥ 15), Volage (loyauté ≤ 5), Modeste (ego ≤ 5). Niveaux en mots : ≤ 5 très faible, 6–8 faible, 9–12 moyen, 13–15 élevé, ≥ 16 très élevé.

### Relation avec le manager (club du joueur seulement)

- **Confiance** 0–100, de départ 50 + (loyauté − 10) × 1,5 (entre 30 et 70), revient vers cette base de 3 % par semaine. En mots : en froid (< 20), méfiant, neutre, bonne entente, confiance totale (≥ 80).
- **Rancune** et **gratitude** 0–5, chacune −1 toutes les 5 semaines. Elles comptent dans chaque discussion (+2 par point de gratitude, −3 par point de rancune).
- **Souvenirs** : les 8 derniers (sujet, semaine, ton), montrés sur la fiche.
- **Demande de départ** : saison de la demande (ou de la porte ouverte par le manager), lue par le mercato P13.

### Convoquer un joueur

Une convocation par joueur toutes les **2 semaines**. Sujets : féliciter, encourager, recadrer, promettre une place de titulaire, promettre du temps de jeu (rotation), parler de son rôle, le rassurer sur son avenir, lui ouvrir la porte. Chaque sujet donne un score : base du sujet + caractère + contexte + relation ((confiance − 50) × 0,2 + gratitude × 2 − rancune × 3) + un tirage de ±6 (générateur dérivé, pas le hasard du monde). Score ≥ 22 très bien, ≥ 8 bien, ≥ −8 neutre, ≥ −22 mal, sinon très mal ; la réponse du joueur (3 formulations par sujet et par ton) et les effets suivent.

| Sujet | Score (f = forme récente de −1 à 1, r = fois le même sujet en 4 semaines) | Moral / confiance (très bien → très mal) |
|---|---|---|
| Féliciter | 8 + 14 f + 0,8 (ego − 10) − 10 si pro ≥ 14 et f < −0,2 − 12 r | +9/+6, +6/+4, +2/+1, −1/−3, −3/−6 |
| Encourager | 4 + 0,35 (55 − moral) + 0,4 (10 − maîtrise) − 4 si ego ≥ 15 et moral > 60 − 8 r | +10/+5, +7/+3, +2/+1, −2/−3, −4/−6 |
| Recadrer | −4 − 10 f + 1,6 (pro − 10) + 0,8 (maîtrise − 10) − 2 (ego − 10) − 6 si moral < 35 − 10 r | +3/+5, +1/+3, −3/−1, −8/−8 (rancune +1), −12/−14 (rancune +2) |
| Titulaire | titulaire : 6 + 0,4 (amb − 10) ; remplaçant : 10 + (amb − 10) | +10/+6, +7/+4, +3/+2, 0/−1, −2/−3 ; crée une promesse |
| Rotation | 4 − 0,9 (amb − 10) − 0,6 (ego − 10) − 8 s'il est titulaire, +4 sinon | +6/+4, +4/+3, +1/0, −5/−4, −9/−8 ; crée une promesse |
| Rôle | 10 s'il joue à son poste, sinon (pro − 10) − 1,2 (ego − 10) ; − 8 r | +6/+4, +4/+3, +1/+1, −4/−4, −8/−7 |
| Rassurer | 4 + 1,2 (loy − 10) − 0,5 (amb − 10) si réputation < 50 − 6 s'il a demandé à partir | +7/+6, +5/+4, +1/0, −4/−4, −8/−8 ; bien pris : il retire sa demande de départ |
| Ouvrir la porte | s'il veut partir : 10 + 0,6 (amb − 10), sinon −6 − 1,5 (loy − 10) ; relation comptée à moitié | +6/+3, +4/+2, 0/−2, −8/−10, −12/−15 ; sauf « mal », il est sur le départ |

Très bien : gratitude +1. Le joueur « veut partir » si : demande déjà faite, ambition ≥ 14 dans un club de réputation < 45, moral < 35 ou confiance < 30. Forme récente : 60 % le bilan des 5 dernières séries du club, 40 % l'apport du joueur (buts + passes + arrêts / 2 + 2 × homme du match, par manche) comparé à ses coéquipiers.

### Promesses

- **Titulaire** : titulaire au moins 3 semaines sur 4 ; **rotation** : au moins 3 sur 6. Une seule promesse en cours par joueur. Comptée à chaque semaine (titulaires au moment de la semaine).
- **Tenue** : moral +6, confiance +10, gratitude +1, message de remerciement.
- **Rompue** (dès qu'elle ne peut plus être tenue) : moral −(8 + 0,8 × (ego − 10) si ego > 10), confiance −18, rancune +2. Si confiance < 30, ambition ≥ 15 ou loyauté ≤ 6, il **demande à partir** (message avec réponse), sinon simple message.
- Annulée si le joueur quitte le club.

### Le vestiaire chaque semaine (sans message)

- **Leader** (leadership ≥ 14, le plus haut de l'effectif) : moral ≥ 60 → +0,6 de moral par semaine aux autres ; moral < 40 → −0,6.
- **Contagion** : chaque joueur à moins de 32 de moral avec ego ≥ 12 ou leadership ≥ 10 retire 0,4 de moral par semaine aux autres (0,8 au plus).
- **Conflit d'ego** : deux titulaires d'ego ≥ 15 perdent 0,8 d'entente par semaine.

### Événements de vestiaire (1 à 3 par mois de jeu)

Jamais deux semaines de suite ; ensuite 45 % de chances par semaine, et un événement est forcé après 4 semaines calmes (≈ 1,5 par mois, mesuré entre 1,3 et 1,7 sur 2 saisons). Un événement parmi ceux possibles, au poids :

| Événement | Condition | Poids | Effet / réponse |
|---|---|---|---|
| Réclame du temps de jeu | 3 semaines de suite remplaçant, ambition ≥ 12 ou ego ≥ 13, pas de promesse, pas déjà réclamé en 6 semaines | 3 + 0,5 × semaines de banc | Répondre : titulaire, rotation, « il devra gagner sa place » |
| Demande une augmentation | salaire < 80 % de son prix, ambition ≥ 11 ou ego ≥ 13, moral ≥ 40, forme ≥ 0, pas en 10 semaines | 2 | Accepter (salaire = 95 % du prix, au moins +100 €) ou refuser |
| Veut partir | confiance < 25, ou moral < 30 et ambition ≥ 13 | 4 | Le rassurer ou lui ouvrir la porte |
| Remercie | moral ≥ 78, confiance ≥ 65, pas en 10 semaines | 1,5 | Confiance +2 |
| Le leader remobilise | leader au moral ≥ 60, moral moyen < 52, pas en 8 semaines | 2 | +4 de moral aux autres |
| Clash d'ego | deux titulaires d'ego ≥ 15 et entente < 60, pas en 8 semaines | 2 | Entente −6 |
| Un mécontent plombe l'ambiance | un joueur à moins de 32 de moral, pas en 6 semaines | 2 | −3 de moral aux autres |
| Vie de groupe | toujours | 1 | +2 d'entente entre deux joueurs, +1 de moral chacun |

Les promesses tenues ou rompues ajoutent leur message en dehors de ce rythme. Un message de vestiaire sans réponse est classé au bout de 2 semaines : confiance −6, moral −4, rancune +1, souvenir « message resté sans réponse ».

Les réponses à un message suivent le même calcul que les convocations (sujets en plus : « il devra gagner sa place » −8 + (pro − 10) + 0,6 (loy − 10) − 0,8 (amb − 10) − 0,6 (ego − 10), effets +2/+4 … −11/−12, très mal et ambition ≥ 14 → demande de départ ; accepter l'augmentation 18 + relation / 2, +9/+8 … 0/−2 ; refuser −6 + (loy − 10) − 0,6 (amb − 10) − 0,5 (ego − 10), +1/+3 … −12/−12, très mal et loyauté < 10 → demande de départ).

L'ordinateur ne convoque personne : ses joueurs ont un caractère (mercato P13, presse P12) mais pas de relation. Sans aucune gestion, l'effet sur la saison reste dans les bornes de `SaisonBornesTests`.

- Écrans (`Ecrans/VestiaireUi.cs`) : bloc « Caractère » de la fiche joueur (portrait, mots-clés, facettes en mots ; pour vos joueurs humeur, relation, forme, promesse, souvenirs), fenêtre « Convoquer » (sujets grisés avec leur raison, réponse du joueur en bulle avec son visage, effets en pastilles), réponses aux messages de vestiaire (boîte de réception et Bureau › À traiter), encart « Vestiaire » du Bureau, humeur et promesses au Garage (avertissement si un joueur promis n'est pas titulaire).
- État : **Nouveau** (cœur, tests et écrans).

## 20. Presse et fil social inventé (P12, #418, jeu Unity)

Code : `unity/Assets/Jeu/Coeur/Carriere/Presse.cs` (état, conférences, rumeurs), `FilSocial.cs` (la semaine, les séries) et `PresseMercato.cs` (lien avec le mercato) ; tests : `unity/Tests/Coeur.Tests/PresseTests.cs` et `PresseMercatoTests.cs` ; textes : clés `presse.*` et `coeur.presse.*` de `Langues/unity-fr.json` et `unity-en.json`. Tout est inventé : le réseau social s'appelle **Flux**, la plateforme de stream **Glint**, les médias sont Kickoff Daily, Le Cercle Turbo, Boost Hebdo, Overtime Report, Plein Boost, Aerial Weekly, Midfield Pulse et Tribune Nitro (fiabilité des rumeurs de 40 à 85), les casters et journalistes ont des noms inventés.

Hasard : un générateur dérivé (graine de la presse, semaine, sujet), jamais le hasard du monde. Sans réponse du joueur, la presse ne change ni les matchs ni l'économie (seul effet sans action : −2 de moral à un ambitieux (ambition ≥ 14) quand un club plus réputé s'intéresse à lui) ; `SaisonBornesTests` reste vert.

### Fil Flux (à consulter, pas dans la boîte)

- Après chaque série du club : un fan (victoire, défaite, exploit), un caster en cas d'exploit, souvent un joueur du club selon son caractère (le meilleur de la série après une victoire ; après une défaite, une star à l'ego ≥ 15 et pro ≤ 11 se plaint 7 fois sur 10, sinon le leader parle 4 fois sur 10), et 1 fois sur 2 un adversaire à l'ego ≥ 15 qui vient chambrer.
- Chaque semaine : la finale de l'Open régional (caster et fans des deux clubs), le vainqueur de chaque Major et du Mondial, chaque transfert et chaque rumeur du mercato (un post chacun, voir § 8), le n° 1 mondial (toutes les 4 semaines), les fans selon leur humeur (≥ 66 ou ≤ 34), un joueur qui boude (moral < 35, ego ≥ 13 : fans −1) ou qui s'enthousiasme (moral ≥ 75), les trophées de fin de saison (P14) et les promesses rompues (P11, fans −1).
- Environ 3 à 5 posts par semaine, j'aime et partages inventés (audience de l'auteur × importance : Open 1, LAN 3, Mondial 5, × réputation du club × humeur des fans). Chaque modèle a 8 à 10 variantes et une variante n'est pas reprise avant que les n − 2 autres soient passées (mesuré : aucun texte identique deux fois de suite sur 2 saisons).
- Gardés dans la sauvegarde : 150 posts, 40 articles, 6 conférences (environ 30 000 caractères) ; les rumeurs sont gardées par le mercato (60, clé `merc`).

### Humeur et attentes des fans (jauges 0 à 100)

- **Humeur** : départ 50 + (réputation − 50) × 0,2 ; revient de 5 % par semaine vers 45 + réputation × 0,2 (entre 40 et 65). Série gagnée +1,5 (LAN +3, exploit +3, finale +2) ; perdue −1,5 (LAN −2,5, défaite contre plus faible −3) ; titre +4 (LAN +10, Mondial +14) ; finale perdue −1 (LAN +1) ; crise −3 ; conférence manquée −2.
- **Attentes** : départ = réputation, reviennent de 4 % par semaine vers elle ; +1,5 par série gagnée, −1 par perdue ; une place promise en conférence : titre +12, finale +6, « pas à pas » −8.
- **Promesse à la presse** : à la fin de l'épreuve, place tenue → fans +3 ; sinon fans −(2 + 0,5 × places manquées, 8 au plus), et confiance du propriétaire −2 si le titre était promis et le club sort avant le dernier carré.

### Conférences de presse (fenêtre, une seule en attente à la fois)

- **Avant** : début d'un Major ou du Mondial (club qualifié), demi-finale d'une LAN, toute finale de LAN ou d'Open 3c3, une série contre un rival en Open. **Après** : fin d'une LAN, finale d'un Open, élimination par un rival en Open. 2 à 4 questions d'un journaliste d'un média inventé, un message dans la boîte.
- Sans réponse avant la série suivante (avant) ou la semaine suivante (après) : **chaise vide**, fans −2 et post moqueur d'un média.
- Sujets : objectif, adversaire, pression, joueur (le meilleur titulaire ou un jeune ≤ 19 ans ; après coup le plus en forme ou le moins en forme), rivalité, finale, défaite, titre, avenir (joueur qui veut partir ou visé par une rumeur), propriétaire (confiance < 40). Trois tons : **confiant**, **prudent**, **piquant**.

| Sujet | Confiant (moral, fans, proprio, place promise, adversaire, rivalité) | Prudent | Piquant |
|---|---|---|---|
| Objectif | +1, +3, +1, titre, +2, 0 | 0, −1, 0, top 8 | +1, +4, −1, finale, +4 |
| Adversaire | +1, +2, 0, —, +3, +4 | 0, 0, +1, —, −1 | +1, +3, −1, —, +6, +12 |
| Pression | +1, +1 | +1, 0 (confiance des joueurs +1) | 0, +2, −1, —, +2 |
| Joueur | visé : 4 + 0,4 × (ego − 10) ; fans +1 | visé : +1,5 si ambition ≥ 14, −2,5 si ego ≥ 15 | visé : −5 − 0,6 × (ego − 10), +3 si pro ≥ 14 ; équipe −1, fans −1, proprio −1 |
| Rivalité | +1, +3, 0, —, +3, +6 | 0, −1, +1, —, −1, −4 | +1, +5, −2, —, +6, +15 |
| Finale | +1, +3, +1, titre, +2 | +1, 0, 0, finale | +1, +4, −1, titre, +5, +6 |
| Défaite | +1, +1 | +2, +1 (confiance des joueurs +2) | −3, −2, −1 (confiance −4) |
| Titre | +2, +4, +1 | +1, +1, +1 | +1, +5, −1, —, +3, +8 |
| Avenir | visé : +3 fidèle (loyauté ≥ 14), −2 mercenaire, +1 sinon ; fans +2 | visé : −1,5 si fidèle ; fans −1 | visé : −4 (−2 fidèle, −1 ego ≥ 15) ; équipe −1, fans −2 |
| Propriétaire | 0, +2, −1 | 0, 0, +2 | +1, +3, −2 |

- Le moral de chaque joueur non visé est modulé par son caractère (P11) : confiant +1 si ego ≥ 13, −1,5 si maîtrise ≤ 7 ; prudent +1 si pro ≥ 14, −1 si ambition ≥ 15 ; piquant +1,5 si ego ≥ 13, −1 si maîtrise ≤ 7, −1 si pro ≥ 14 ; accuser les joueurs après une défaite : −4 de plus si ego ≥ 15, +1,5 si pro ≥ 14 ; tout prendre sur soi : +1 si loyauté ≥ 14 ; encenser un coéquipier : −1,5 aux egos ≥ 15. Le joueur visé gagne aussi 1,2 × son effet en confiance envers le manager.
- « Adversaire » : moral de chaque titulaire adverse (il est piqué au vif). Les effets s'appliquent dès la réponse ; la conférence finie publie un article sur le ton dominant et la réaction d'un fan.

### Rivalités (club du joueur contre un autre club, 0 à 100)

Série perdue +10 (+12 en finale, +4 en LAN), gagnée +4 si déjà rivaux (score ≥ 25) sinon +1, adversaire qui chambre +3, transfert entre les deux clubs +8 ou +10, réponses en conférence (tableau). −0,8 par semaine. La rivalité **naît à 45** (post de fan et article à la une) et ouvre des questions et des conférences de rivalité.

### Rumeurs (lien avec le mercato P13)

Les rumeurs sont celles du mercato (§ 8), seule source : la presse ne garde plus de liste à elle et publie chaque rumeur du mercato sur Flux (`PresseMercato.cs`). Elle n'en crée qu'en semaine 14 : 7 fois sur 10, sur le joueur du club en fin de contrat qui vaut le plus (prolongation, ou intérêt d'un club plus réputé). API gardée : `PublierRumeur(pid, club, type, fiabilité, média)` (crée une rumeur du mercato ; fiabilité du média ± 10 sinon), `RumeursSurJoueur(pid)`, `RumeursActives()` (= `RumeursMercato()`), `ResoudreRumeur(id, confirmée)`, `PresseTransfert(pid, de, vers, montant)` (post d'un média, « signature » sans montant pour un mouvement gratuit, rivalité ; appelée seulement par l'écoute du mercato). Une vieille sauvegarde qui avait des rumeurs dans `presse` les voit passer dans `merc` au chargement.

### Articles (titre et chapeau, 6 modèles par type)

Série de 4 victoires ou plus, exploit (adversaire de 4 points de note de plus, en LAN ou en finale), retour d'un remplaçant (2 semaines de banc ou plus, puis homme du match ou 3 buts), jeune de 19 ans ou moins qui explose (5 buts + passes ou 2 MVP de manche dans une série), crise (4 défaites sur les 5 dernières séries, au moins 5 séries jouées, au plus une fois en 6 semaines), titre, finale perdue, rivalité née, conférence (selon le ton), trophée P14 d'un joueur du club. **À la une** (aussi dans la boîte) : titres et finales de LAN, exploits et jeunes en LAN, crise, rivalité née, trophées ; environ 3 à 6 messages par saison.

- État : **Nouveau** (cœur et tests ; écrans à brancher : Presse/Flux, fenêtre de conférence, articles au Bureau).

## 21. Histoire et légendes (P21, #427, jeu Unity)

Le monde se souvient : records, Hall of Fame, retraites, anciens joueurs devenus staff, archives de chaque saison. Code : `unity/Assets/Jeu/Coeur/Carriere/Legendes.cs` et `Archives.cs` (état `Partie.Leg`, clé `leg` de la sauvegarde). Hasard dérivé (graine de la partie, sujet), jamais le hasard principal : la simulation du monde ne change pas.

### Records (25, en direct)

- **Joueurs** : buts, passes, arrêts, MVP de manche en une saison ; buts en carrière ; Majors et Mondiaux gagnés en carrière ; trophées de MVP de la saison ; plus jeune vainqueur d'un Major ou du Mondial ; meilleure note jamais atteinte.
- **Monde** : plus longue série de victoires (séries consécutives, tous formats), titres de champion du monde (club), transfert le plus cher (journal du mercato, prolongations exclues), plus grosse affluence d'une LAN, points du circuit en une saison.
- **Périmètre (scène internationale)** : les records de joueur comptent les manches 3c3 des Majors et du Mondial (LAN), pour tous les clubs, au fil de l'eau (carnet du joueur, `Carnet.IG…`) ; les Opens régionaux, le 2c2, le 1c1, la Coupe des nations et l'académie n'y entrent pas. Les titres en carrière sont les Majors et Mondiaux gagnés (les Opens régionaux, jusqu'à 8 par saison, gonflaient le compte : 16 titres dès la saison 3). Pourquoi : en comptant toutes les manches de tous les circuits (110 à 160 par joueur et par saison, 1c1 compris), le meilleur buteur d'une région faible dépassait 300 buts par saison et 700 en trois saisons ; sur la scène internationale (au plus ~60 manches par saison), un record se lit comme chez un fan d’e-sport : 80 à 95 buts et 110 à 130 arrêts en une saison, 200 à 320 buts et 3 à 7 Majors ou Mondiaux en carrière après 6 à 10 saisons. Bornes testées sur 10 saisons (`RecordsCredibles_OrdresDeGrandeur`). Une sauvegarde plus ancienne perd ses records de joueur (ancienne base), qui se réinstallent. Un record du club est un record de même nature restreint au club : il ne dépasse jamais le record du monde correspondant (testé : `RecordsCoherents_ClubSousMonde_ArchivesDuClub`).
- **Mêmes définitions à l'affichage (5e vérification)** : un record de stat de saison garde les manches jouées par son détenteur (`RecordLegende.Gp`) et s'affiche « 89 buts · en 58 manches · 1,53 par manche ». Les stats de saison d'un joueur (cérémonie des trophées, fiche joueur, Garage) comptent toutes les manches officielles et se lisent en manches jouées et moyennes par manche ; les titres d'une légende (Hall of Fame, palmarès) sont ses Majors et Mondiaux, comme les records ; le Garage parle de « trophées (carrière) » pour tous les titres, Opens compris.
- **Votre club** : buts d'un joueur du club en une saison, série de victoires, titres en une saison, points du circuit, achat record, vente record.
- **Vous (manager)** : titres, Mondiaux, plus longue série, séries gagnées, trophées de meilleur manager.
- Vérifiés chaque semaine, à la fin de chaque tournoi et à chaque transfert. Un record qui tombe garde l'ancien (valeur, détenteur) et compte ses chutes ; un dépassement en cours de saison (un autre joueur passe devant celui qui venait de le prendre) ne compte pas comme une chute de plus : l'ancien record reste celui d'avant la saison. La première saison suivie installe les records sans bruit ; ensuite, un record battu par un nouveau détenteur fait un post Flux d'un média (un post de fan pour un record du club), et un article à la une s'il appartient au club du joueur. Une fois par détenteur et par saison.

### Note de carrière (sur 100, à la retraite)

- Titres (35 au plus) : Mondial 10, Major 5, autre titre 0,5 (12 au plus). Trophées (25) : MVP de la saison 10, révélation 3, équipe-type 4, top 10 mondial 1,5 par saison, +2 pour une 1re place mondiale (+1 pour le podium). Longévité (15) : 2,5 par saison au-delà de 6. Stats (10) : 1 par 200 manches (6 au plus) + production par manche (buts + 0,75 passe + 0,6 arrêt) au-delà de 1,5 (4 au plus). Niveau (15) : 0,75 par point de note maximale au-delà de 78.
- Le carnet de carrière de chaque joueur actif suit ses saisons, passes, arrêts, MVP, note maximale, Majors et Mondiaux, et ses saisons, manches, buts et titres avec le club du joueur. Les joueurs du monde de départ (et d'une vieille sauvegarde) reçoivent des saisons estimées avant le suivi (âge − 19).

### Retraites, Hall of Fame, légendes du club

- **Retraite marquante** (note ≥ 24, ou joueur passé par le club du joueur) : gardée (40 au plus hors Hall of Fame) avec une citation d'adieu selon le caractère (P11 : gagneur, star, leader, fidèle, mercenaire, tête brûlée, pro, discret ; 3 variantes). Les 3 plus grandes de la saison arrivent en actu du monde ; elles font un post d'un média et le post d'adieu du joueur ; un joueur du club reçoit un article d'hommage à la une.
- **Hall of Fame** : note ≥ 50, 4 intronisés par saison au plus (les meilleures notes). Annonce dans la boîte (« Hall of Fame : la promotion {année} »), un post par intronisé, un article à la une pour un ancien du club. Cérémonie à l'écran (`CeremonieHallOfFame()`), vue une fois par saison. Sur 10 saisons simulées : peu ou rien les 3 premières saisons, puis 0 à 4 par saison (11 à 13 au total).
- **Légende du club** (maillot retiré) : au moins 3 saisons au club du joueur, et un titre avec lui, 90 manches ou le Hall of Fame. Numéro tiré du joueur (1 à 99, unique dans le club), message et post des fans.

### Anciens joueurs devenus staff

- À la retraite, 40 ans au plus, note ≥ 20 (ou 2 saisons au club du joueur) : chance 30 % (+30 % Hall of Fame, +25 % ancien du club, +10 % leader), 3 au plus par saison.
- Rôle selon ce qui le distinguait : entraîneur principal (leadership, titres), analyste (lecture, rotation, adaptation, défense), entraîneur assistant (mécaniques), recruteur dans sa région (lecture, professionnalisme). Niveau 5 à 18 : 4 + (moyenne des attributs − 10) × 0,5 + note / 12 ± 1 ; salaire comme le reste du staff. Il arrive libre sur le marché du staff (Club › Encadrement) ; message dans la boîte s'il a joué pour le club, sinon actu du monde. 8 anciens joueurs libres au plus : les plus anciens repartent.

### Archives de chaque saison

- Écrites au début de la nouvelle saison : champion du monde, Majors et Mondial (vainqueur, finaliste, ville, public), MVP, révélation, meilleur manager, 5 meilleurs joueurs, classement final du circuit de la région du joueur (8 premiers et le club), 3 plus gros transferts, records battus dans la saison par le club, ses joueurs ou le manager (aucun la première saison, qui installe les records), intronisés et retraites ; votre parcours (club, rang, points, séries gagnées et perdues, objectif et s'il est atteint, résultats des tournois, meilleur buteur, meilleur manager).
- Environ 1,7 ko par saison, 60 saisons au plus ; la clé `leg` pèse environ 50 ko après 10 saisons (6 % de la sauvegarde). Une sauvegarde d'avant P21 reconstruit ses archives depuis l'historique du club, le palmarès du circuit et le journal du mercato (marquées « reconstruites »), et ses records (titres du manager, trophées de MVP, titres mondiaux, transfert record, records du moment).

- État : **Nouveau** (cœur et tests ; écrans à brancher : Histoire avec Records, Hall of Fame, Archives, cérémonie d'intronisation, hommages).
## 22. Le club qui grandit (P20, #426, jeu Unity, zone `majeur`)

Code : `unity/Assets/Jeu/Coeur/Carriere/Sponsors.cs` (sponsors et négociation), `Contenu.cs` (état du club, base de fans, créateurs, streams, collection, journée des fans, semaine du club) et `MaisonEquipe.cs` ; tests : `unity/Tests/Coeur.Tests/ClubTests.cs` ; textes : clés `p20.*` (écrans), `coeur.p20.*` (messages et lignes de finances) et `presse.post.club.*` (posts Flux). Sauvegarde : clé `club` ; une partie d'avant P20 se charge sans elle et l'état se recrée au besoin. Hasard : générateur dérivé (graine du club, semaine, sujet), jamais celui du monde. Tout l'argent passe par `Payer`/`Debiter`/`Crediter` avec une ligne lisible.

**Règle d'or** : un club non géré ne gagne rien de plus qu'avant P20. Le sponsor maillot de départ est le **contrat de la ligue**, qui paie exactement l'ancien `SPONS(réputation)` chaque semaine, ne se négocie pas et ne part jamais. Partenaires, créateurs, streams en plus, collections, journées des fans et maison demandent tous une décision. Mesure (`SaisonBornesTests`, 12 mondes, 2 saisons sans gestion) : budget ×1,17 en moyenne, identique à avant P20.

### Sponsors (marques inventées)

- Places : 1 **sponsor maillot** + 3 **partenaires** au plus. Huit catégories de trois marques inventées : boissons énergisantes, périphériques, banque en ligne, télécoms, automobile, mode urbaine, snacks, assurances.
- **Attrait** du club (0,7 à 1,4) = 1 + 0,15 × log2(fans / fans de départ selon la réputation) + (humeur des fans − 50) × 0,004 + 0,05 si qualifié pour un Major + 0,1 si titre majeur dans la saison.
- **Offre** : fixe par semaine = `SPONS(réputation)` × (1 maillot, 0,2 partenaire) × attrait × 0,95 à 1,15 (× 1,12 si la marque veut l'exclusivité, 4 fois sur 10) ; durée 1 à 3 saisons ; primes 6 fois sur 10 : 3 semaines de fixe par dernier carré de Major ou du Mondial, 8 semaines par titre. Valable 3 semaines (le message disparaît de la boîte à l'expiration).
- Arrivée des offres : semaine 0 de chaque saison (une pour le maillot s'il est à la ligue, une pour un partenaire), puis 10 % × attrait par semaine ; 4 offres ouvertes au plus. **Agence de partenariats** : 2 000 €, toutes les 4 semaines, 2 offres tout de suite.
- **Négociation** : le manager propose fixe, durée, primes et exclusivité. La marque compare le coût par saison (fixe × 21 + primes × chances de dernier carré estimées par la réputation, (réputation − 40) / 120 entre 2 et 45 %, le titre au quart, 3 LAN) à son budget : coût de l'offre de départ × réserve (1,05 à 1,25) × (1 − 0,06 par saison d'écart avec sa durée préférée) × 0,88 si on refuse l'exclusivité qu'elle voulait (× 1,05 si on l'offre). Dans le budget : contrat signé. Sinon patience −1 (−2 si la demande dépasse le budget de 35 %), contre-proposition à mi-chemin entre son offre et son budget ; patience 2 à 4, à 0 la marque se retire.
- **Exclusivité** : aucune autre marque de la même catégorie pendant le contrat. Signer un maillot remplace le contrat de la ligue ; rompre coûte 6 semaines de fixe (« Indemnité de rupture ») et le maillot revient à la ligue.
- **Satisfaction** (0 à 100, départ 60) : va de 20 % par semaine vers 30 + humeur × 0,4 + (réputation − réputation à la signature) × 1,5 (−20 à +15) + 5 qualifié Major + 5 dernier carré + 10 titre − 10 budget négatif, écart à 50 multiplié par la sensibilité de la marque (0,8 à 1,3). Primes : +6 (dernier carré), +12 (titre). Sous 32 : message d'inquiétude (une fois par saison) ; sous 20 : départ 3 fois sur 10 chaque semaine (message, post d'un média). **Journée d'activation** : satisfaction +15, fatigue +4 aux titulaires, toutes les 6 semaines, pas pendant un tournoi.
- Fin de contrat : si la satisfaction est ≥ 45, la marque propose de prolonger au prix du marché du jour + 5 % (mêmes primes) ; sinon elle s'en va.

### Base de fans (taille, régions) et humeur P12

- Taille de départ = 3 000 + réputation² × 10 ; plafond = 2,5 × ce départ (au-delà, −5 % de l'excédent par semaine) ; plancher 0,3 ×. Parts par région : 85 % dans la région du club, 15 % ailleurs selon la taille des régions.
- Chaque semaine : croissance = (humeur P12 − 50) × 0,02 % + 0,2 % par jour « stream » du planning + 0,15 % × popularité / 100 par session de stream en plus (× 1 + 15 % par niveau du studio de la maison), freinée par le plafond ; + 0,4 % de l'audience de chaque créateur (humour × 1,3).
- Résultats : dernier carré d'un Major ou du Mondial +2 % de fans et 3 % de la région du club passent à l'étranger ; titre +5 % (Mondial +8 %) et 6 % ; Open gagné +1 %. Journée des fans +1,5 %. Jamais au-delà du plafond.
- Les fans rapportent seulement par décision : attrait des sponsors, collections, billetterie.

### Créateurs de contenu et streams (plateforme inventée Glint)

- **Vivier** de 5 créateurs inventés par saison : audience 8 000 à 150 000 abonnés (× 0,6 + 0,4 × attrait), style humour, analyse, freestyle ou vlog, fiabilité 40 à 95, salaire = 300 + audience × 0,008 € par semaine. Places : 1 + niveau du studio de stream. Recrutement : 2 semaines de salaire ; séparation : 4 semaines.
- Revenu par semaine = audience × 0,0095 × studio (+10 % par niveau) × (0,7 + humeur × 0,6 / 100) ; analyse × 0,8 mais satisfaction des sponsors +0,5 par semaine ; freestyle : 0,2 % de la région du club passe à l'étranger chaque semaine ; vlog : popularité +0,1 et moral +0,2 pour chaque joueur. Un créateur rapporte peu d'argent net : sa valeur, ce sont les fans.
- **Polémique** : (100 − fiabilité) % × 3 % par semaine : humeur −3, fans −0,5 %, satisfaction des sponsors −6, message. Avec une humeur sous 25, un créateur part 1 fois sur 10 chaque semaine.
- **Streams des joueurs** : 0 à 3 sessions Glint en plus par semaine et par joueur (en plus du jour « stream » du planning, qui rapporte aussi +10 % par niveau du studio). Session : popularité × 7 € × (1 + 15 % par niveau du studio de création) × studio de la maison ; fatigue +2,5, popularité +0,25 ; moral +0,5 si ego ≥ 13, −0,7 si pro ≥ 14, sinon −0,6 à 3 sessions.

### Collection de maillots et journée des fans

- **Collection** : production 12 000 € + 0,15 € par fan ; ventes sur 4 semaines = fans × 0,5 € × (0,4 + humeur × 1,2 / 100) × 0,7 par collection déjà lancée dans la saison × (1 + 5 % par niveau du studio) ; humeur +1 ; 8 semaines entre deux.
- **Journée des fans** (pas pendant un tournoi, 8 semaines entre deux) : spectateurs = min(500 + réputation × 30, fans × 5 % × (0,5 + humeur / 100)), billet 15 €, coût 6 000 € + 4 € par spectateur ; humeur +4, fans +1,5 %, sponsors +5, joueurs fatigue +4 et moral +2.

### Maison d'équipe (gaming house)

Quatre pièces, niveaux 0 à 5, plafonnés par le lieu de vie (§ 12 : garage 1, appartement 2, loft 3, villa 4, immeuble et stade 5). Prix du niveau suivant = base × 1,6^niveau (chambres 25 000 €, salle d'entraînement 35 000 €, studio de stream 30 000 €, salle de sport 20 000 €) ; entretien 150 € par niveau et par semaine (catégorie « Entretien des installations »).

| Pièce | Effet par niveau |
|---|---|
| Chambres | moral +0,35 par semaine ; attrait au mercato (P13) +0,03 sur le score d'un contrat |
| Salle d'entraînement | progression des attributs mécaniques +4 % (le centre d'entraînement fait +8 % sur tout) ; mercato +0,01 |
| Studio de stream | revenus de stream (planning, sessions, créateurs) +10 %, fans gagnés en stream +15 %, +1 place de créateur, collection +5 % |
| Salle de sport | fatigue −0,5 et moral +0,1 par semaine ; mercato +0,01 |

**Équilibrage** : `SaisonBornesTests` ×1,17 (inchangé, borne 0,6–1,3). Test long `CinqSaisonsUnClubBienGereGranditSansExploser` (6 mondes, 5 saisons, un manager qui négocie +10 %, remplit ses places, recrute des créateurs, fait streamer avec mesure, lance collections et journées, construit la maison) : budget ×1,87 en moyenne contre ×1,16 sans gestion (un monde où le manager est licencié n'est pas compté ; certains mondes gérés finissent sous le non géré : dépenser trop dans la maison et les créateurs coûte), base de fans +10 à +65 % et toujours sous son plafond.

- État : **Nouveau** (cœur et tests ; écrans à faire : sponsors et négociation, créateurs et streams, fans, maison d'équipe).
## 23. Carrière du manager (P19, #425, jeu Unity)

Fichiers : `unity/Assets/Jeu/Coeur/Carriere/CarriereManager.cs` et `Nations.cs` ; sauvegarde sous la clé `mgr` (absente tant que la carrière n'en a pas eu besoin). Hasard dérivé de la graine de la partie : le hasard principal et l'équilibrage (`SaisonBornesTests`) ne bougent pas.

### Réputation du manager (0 à 100, distincte de celle du club)

- En mots : inconnu (< 15), prometteur (< 30), reconnu (< 45), réputé (< 60), renommé (< 75), star mondiale (< 90), légende.
- Départ : 8 + 0,12 × réputation du club. Une vieille sauvegarde la reconstruit depuis son historique : + 2,5 par saison jouée (20 au plus), titres de `S.Hist`, finales de LAN, trophées de meilleur manager du circuit.
- Gains : titre en Open +2, en 2c2/1c1 +1,5, Major +6, Mondial +10 ; finale de LAN +1,5 ; exploit (série gagnée contre des titulaires de 4 points de note de plus) +1 ; meilleur manager de la saison (P14) +6 ; MVP de la saison dans le club +1,5 ; objectif du propriétaire atteint +3 (+5 s'il est dépassé) ; conférence de presse faite (P12) +0,4 ; arrivée dans un club plus réputé (+5) +1 ; nommé sélectionneur +2 ; Coupe des nations gagnée +6, finale +3, demi-finale +1.
- Pertes : objectif manqué de peu −1,5, manqué −4 ; conférence manquée −1 ; saison sans titre au-dessus de 50 −1,5 ; licenciement −8 ; contrat non renouvelé −3 ; démission −5 (−2 à l'intersaison ou en fin de contrat) ; sortie en quarts de la Coupe des nations −2.
- Les gains rapetissent près du sommet (× (1,15 − réputation / 100), entre 0,25 et 1,1) et les pertes grandissent avec elle (× (0,6 + réputation / 200)) : une légende se mérite et se perd vite. Chaque changement est gardé avec sa raison (journal, 40 lignes).

### Offres d'autres clubs, démission, changement de club

- Fenêtres : semaines 5, 12 et 18 ; 2 approches par saison au plus, une à la fois. Réputation 25 au moins, sur tous les chemins (aussi `Approcher`, utilisé par les tests et les captures) ; chance = (réputation − 20) / 55, 75 % au plus. Le club vient des 5 plus réputés parmi ceux qui ne dépassent pas la réputation du manager de plus de 15 et ne sont pas nettement plus petits que son club (− 8).
- Étapes (2 semaines pour répondre à chacune, sinon le club passe à autre chose) : **approche discrète** (accepter l'entretien ; en pleine saison, 30 % de fuite : propriétaire −4, confiance de chaque joueur −3, post Flux) → **entretien** (3 questions : objectif, effectif, budget ; 3 réponses chacune, notées 0 à 3 selon le profil du propriétaire : ambitieux si le club a 70 de réputation, bâtisseur dès 40, prudent sinon) → succès si score + (réputation du manager − réputation du club) / 10 + hasard × 2 ≥ 5 → **offre** : 2 saisons (3 si score ≥ 7), salaire de base du club × (1 + (réputation − 40) / 200 + 2 % par point de score), confiance de départ 48 + 2 × score (45 à 70) ; promettre un titre relève l'objectif d'un cran, promettre la stabilité le baisse d'un cran.
- Accepter : changement de club immédiat, impossible pendant un tournoi. Même monde, nouvel effectif, budget du nouveau club, objectif et confiance de l'offre, nouveau contrat ; le staff suit le manager ; les installations restent dans l'ancien club (retrouvées si le manager y revient) ; négociations en cours, relations et promesses du vestiaire quitté, rivalités et humeur des fans repartent de zéro ; le nouveau vestiaire part avec une confiance de (réputation − 40) / 5 de plus. Ces règles valent aussi pour un poste pris au chômage.
- **Démission** à tout moment hors tournoi : réputation (voir plus haut), moral −5 de l'effectif quitté (−2 à l'intersaison), puis chômage : 1 à 3 clubs proposent un poste selon la réputation (plus les offres de contrat en cours).
- **Licenciement relié** : un licenciement ou un contrat non renouvelé coûte de la réputation et un manager reçoit 1 offre de plus dès 35 de réputation (2 dès 60).

### Sélection nationale et Coupe des nations

- Chaque pays (nationalités des régions) a une sélection ; force = moyenne des 3 meilleurs joueurs du pays.
- **Coupe des nations** tous les 2 ans (saisons paires), à l'intersaison : 8 meilleures nations, quarts et demies au meilleur des 3, finale au meilleur des 5, en LAN ; jouée au passage à la semaine 1 (ou plus tôt depuis l'écran). Copies des joueurs et moteur à part : stats de saison, fatigue et hasard du club intacts ; moral des joueurs du club appelés : +6 (titre), +3 (finale), −2 (quarts).
- Sélectionneur (en plus du club) : proposé en semaine 18 de la saison d'avant à un manager de 45 de réputation au moins (80 pour la meilleure nation, 5 de moins par rang jusqu'à la 8e ; 80 % de chance) ; il choisit 3 joueurs du pays (sinon les 3 meilleurs) ; mandat renouvelé s'il atteint les demi-finales.

### Palmarès personnel et managers de l'ordinateur

- Palmarès : clubs entraînés (saisons, séries gagnées et perdues, titres, objectifs, raison du départ), titres, distinctions (meilleur manager, sélectionneur, Coupe des nations), courbe de réputation, records (meilleure série de victoires, plus gros exploit, % de séries gagnées, réputation la plus haute). Servira à P21 (légendes) et P23 (partage).
- Managers de l'ordinateur : chacun a un club, une réputation et des titres. En fin de saison, celui qui finit 3 places sous son rang attendu dans la région (réputation de début de saison) est remercié 45 % du temps (75 % à 5 places, 6 % s'il est juste sous son rang) ; un manager qui a fini 2 places au-dessus peut être recruté par le club plus grand (60 %), sinon le poste va au meilleur manager sans club ou à un nouveau nom inventé. Le meilleur manager de la saison reste en place. Deux posts Flux par saison au plus ; tout est dans la liste des mouvements.
- État : **Nouveau** (cœur et tests ; écrans à brancher : Carrière/Palmarès, fenêtres d'offre et d'entretien, Sélection nationale).
## 24. Formation et détection (P18, #424, jeu Unity)

Code : `unity/Assets/Jeu/Coeur/Carriere/Formation.cs` (académie, circuit amateur, éclosions, formation de l'ordinateur) et `Detection.cs` (classement amateur, tournois, recruteurs, potentiel estimé, pépites) ; tests : `unity/Tests/Coeur.Tests/FormationTests.cs` ; textes : clés `p18.*`, `coeur.p18.*`, `presse.post.academie.*`, `presse.post.pepite.signe.*`, `coeur.presse.art.formation.*`. Tout est inventé (pseudos, clubs amateurs, tournois, rangs). Hasard : un générateur dérivé (graine de l'académie, saison, semaine, sel), jamais le hasard du monde. Sauvegarde : clé `acad` ; une vieille partie sans cette clé la crée à la première lecture (3 ou 4 jeunes, classement amateur).

### Équipe académie (club du joueur)

- 3 à 6 jeunes de 14 à 18 ans, **hors de l'effectif** et hors du monde tant qu'ils ne sont pas promus (ils ne touchent ni le match ni l'économie). Aucun salaire : le coût est l'entretien de l'installation Académie (§ 12).
- Progression chaque semaine, comme l'entraînement de l'équipe pro : programme de l'académie (Équilibré, Mécaniques, Lecture du jeu, Mental : vitesse par famille d'attributs), **formateur** = l'entraîneur assistant (0,7 + niveau/20 × 0,6), installation Académie (+8 % par niveau), âge et écart au potentiel. Un prêt à un club amateur (jusqu'à l'intersaison) donne +20 % de progression mais le jeune ne joue plus le circuit de l'académie.
- **Circuit amateur** : l'académie et 7 clubs amateurs inventés (force 40 à 66), une journée par semaine des semaines 2 à 19 (au meilleur des 5 manches, force = moyenne des 3 meilleurs jeunes présents). Chaque jeune aligné reçoit une note (4 à 10), des buts et des passes, et un peu d'expérience (jeu et mental). Bilan dans la boîte en fin de saison. Un jeune qui brille (note ≥ 8,8, moyenne ≥ 7 sur 4 matchs) fait réagir un fan sur Flux (au plus toutes les 4 semaines).
- **Promotion** dans l'équipe pro (16 ans au moins, effectif pro de 5 au plus) : premier contrat de 3 saisons au salaire demandé (600 € au moins), connaissance 100, post Flux ; le joueur est noté « formé au club ». Quand il manque un joueur pour aligner un trio, l'académie promeut d'abord son meilleur jeune présent (16 ans ou plus) ; sinon un jeune est créé comme avant.
- **Libération** : il devient agent libre dans le monde. À l'intersaison, un jeune de plus de 18 ans non promu part comme agent libre (prévenu en semaine 16).
- **Caractère (P11)** : un jeune ambitieux (ambition ≥ 15, 17 ans ou plus, à 8 points de note du plus faible joueur pro) réclame sa promotion (une fois par saison, moral −4) ; s'il a 18 ans à l'intersaison sans avoir été promu, il part une fois sur deux. Promu, il gagne +10 de moral.
- **Mercato (P13)** : pendant les fenêtres, un club plus réputé de la région peut offrir 110 à 170 % de la valeur d'un jeune qui se montre (note ≥ 58, potentiel ≥ 17, ou moyenne ≥ 7,4 sur 6 matchs ; au plus toutes les 3 semaines) : message avec réponse (accepter : il signe chez eux, l'indemnité entre dans le budget ; refuser : un ambitieux perd 8 de moral).
- **Promotion annuelle** (intersaison) : 2 jeunes de 14 à 15 ans à l'essai (3 avec une Académie de niveau 3 ou plus), qualité selon la réputation, le formateur et l'installation. Le joueur les garde ou les refuse avant la semaine 2 (académie de 6 au plus) ; sans réponse, l'académie en garde assez pour rester à 3 jeunes, les autres partent dans le classement amateur (ils peuvent éclore ailleurs).

### Détection

- **Classement amateur en ligne** : 6 à 8 prospects par région (14 à 18 ans), pseudo inventé, cote (900 à 2 700, suit le niveau) et rang : Cuivre, Acier (1 500), Titane (1 680), Néon (1 840), Plasma (2 000), Zénith (2 160). Ils progressent comme des agents libres. Au moins un nouveau prospect par région chaque saison ; à 19 ans ils quittent le classement (agents libres dans le monde si leur note atteint 52 ou si c'est une pépite, sinon ils arrêtent).
- **Tournois en ligne amateurs** semaines 4, 8, 12 et 16, un par région : trio vainqueur (cote +40, connaissance +6) et finalistes.
- **Recruteurs** (`StaffClub.Scouts`, région fixée) : chaque semaine 3 prospects de leur région observés (connaissance +6 + jugement × 0,5) ; toutes les 2 semaines un **rapport** sur le prospect qu'ils jugent le plus prometteur : fourchette d'étoiles et de note, avis (À faire venir, À suivre, Pas pour nous), deux points forts et deux points faibles, caractère. Le premier rapport où le recruteur voit un prospect à 3,5–5 étoiles (avis « À faire venir ») arrive dans la boîte, une fois par prospect, même si des rapports plus prudents l'ont précédé. Un prospect **suivi** : connaissance +8 + jugement × 0,9 + 3 par niveau de salle d'analyse chaque semaine.
- **Faire venir un prospect** à l'académie : connaissance 25 au moins, place libre, indemnité de formation (30 % de sa valeur, 1 000 € au moins). Une pépite refuse un club de réputation < 35 sans Académie de niveau 2.
- **Potentiel caché** : jamais la valeur exacte au départ. Étoiles vraies = (potentiel × 5 − 40) / 11 (0,5 à 5, comme la recherche). Fourchette de largeur (1 − connaissance/100) × (3,2 − 0,11 × jugement), au moins une demi-étoile, décalée par un biais fixe par joueur d'au plus (1 − jugement/20) × 1,5 × (1 − connaissance/130) : un mauvais recruteur se trompe parfois. Valeur exacte (à la demi-étoile) seulement avec une connaissance de 90 et un jugement de 15 ou plus. Les jeunes de l'académie sont jugés par le formateur.
- **Pépites** : 1 à 3 par saison dans le monde (1 sûre, une 2e une fois sur 2, une 3e une fois sur 5 ; mesuré ≈ 1,7), potentiel 18,6 à 19,6 ; aucun autre jeune ne naît au-dessus de 18,3. La première naît parfois dans votre promotion annuelle (6 % + 4 % par niveau d'Académie). Les clubs de l'ordinateur les repèrent aussi : une pépite de 15 ans ou plus rejoint l'académie d'un des 5 clubs les plus réputés de sa région 3 % des semaines (1 % pour un potentiel ≥ 16,5 à 16 ans), avec un post Flux, et un message si vos recruteurs la connaissaient ; elle passe pro à 18 ans.
- **Presse (P12)** : posts Flux de promotion, de jeune qui éclabousse le circuit et de pépite signée (8 variantes chacun) ; article à la une quand la révélation de l'année (P14) est un joueur formé au club.

### Éclore, stagner, décevoir (variance réelle) et renouvellement du monde

- À chaque intersaison, le potentiel de chaque jeune de 21 ans ou moins (monde, académie, classement) bouge : éclosion (+0,8 à +2,5) avec 12 % + 12 % × q, déception (−0,8 à −2,5) avec 16 % − 8 % × q + 14 % × (potentiel − 13) × (1,3 − q) au-dessus de 13 (sauf les pépites), sinon ±0,3. q = qualité de l'environnement (0 à 1) : formation du club pour l'académie (formateur, installation), staff du club pour l'ordinateur, 0,2 pour un agent libre ou un prospect. Un potentiel très haut déçoit plus souvent : retour vers la moyenne.
- Après le pic, le potentiel s'érode de 0,45 par saison au-delà du pic (1,2 au plus par saison).
- Formation simplifiée de l'ordinateur : chaque intersaison, un club sur deux environ (50 % + 10 % × qualité du staff) lance un jeune formé chez lui (17 à 18 ans) à la place de son plus vieux joueur de 26 ans ou plus.
- Mesuré (6 mondes, 10 saisons sans gestion) : note moyenne du monde 70,2 → 74,6 (+4,4 ; environ +8 avant P18, mesuré sur 4 de ces mondes), pente des 4 dernières saisons ≈ +0,45 par saison (déjà ≈ +0,5 avant P18 : elle vient de la sélection des agents libres par l'ordinateur, à revoir avec l'économie). `SaisonBornesTests` reste vert.
- État : **Nouveau** (cœur et tests ; écrans à faire : Académie, classement amateur, rapports, fiche d'un jeune).

## 25. Défis et scénarios (P22, #428, jeu Unity)

Code : `unity/Assets/Jeu/Coeur/Carriere/Scenarios.cs` (scénarios, codes, défi de la semaine, suivi, fin) ; écrans : `unity/Assets/Jeu/Ecrans/Defis.cs` (écran des défis, fiche, résultat, encart du Bureau) et `Theme/Defis.uss` ; tests : `unity/Tests/Coeur.Tests/ScenariosTests.cs` ; textes : `coeur.df.*` (titres, récits, modificateurs, messages) et `u.df.*`. Tout est inventé (clubs et joueurs du monde généré). Sauvegarde : clé `scen` (absente dans une carrière ordinaire ; une vieille partie sans elle se charge). Les meilleurs scores sont dans un fichier local à part, `defis.json` (dossier des sauvegardes), jamais envoyé en ligne.

### Principe

- Un défi est une carrière normale qui démarre dans une situation écrite, avec 3 paliers de médaille et une durée. Toutes les règles du jeu restent les mêmes (propriétaire, objectifs de saison, mercato…).
- Accès : tuile **Défis** de l'accueil (sous la tuile Carrière), qui affiche le défi de la semaine. Lancer un défi remplace la carrière en cours après confirmation (copie gardée dans `carriere-ancienne.json`).
- **Médaille** : les paliers comptent dans l'ordre (pas d'argent sans le bronze) ; elle est jugée à la dernière semaine. Les qualifications et titres (Major, Mondial, Open gagné) sont **cumulés** sur toute la durée : une nouvelle saison ne les efface pas. Aucun palier à la fin = défi perdu (« objectif »).
- **Défaite immédiate** : licenciement ou départ du club, et la contrainte du scénario (faillite, confiance, jeunes). Le joueur peut aussi abandonner (Bureau). Après la fin, l'écran de résultat s'affiche (médaille, paliers, score, record, code à partager) puis la carrière continue librement.
- **Records locaux** : un par scénario et un par défi de la semaine ; meilleure médaille, puis meilleur score (mesure de score du scénario). Un défi perdu (aucune médaille) n'est jamais un record, même au premier essai.

### Les 8 scénarios (durée 1 saison = 20 semaines sauf mention)

| # | Scénario | Départ | Bronze / Argent / Or | Défaite en plus | Difficulté |
|---|---|---|---|---|---|
| 1 | Premier contrat | Europe, 9e club par réputation, confiance 60 | top 10 / top 6 / top 3 de la région | — | 1 |
| 2 | La remontée | Europe, 15e club, confiance 38 | top 12 / top 8 / qualifié pour un Major | — | 2 |
| 3 | Caisses vides | Amérique du Nord, 8e club, budget 15 000 € | 40 000 / 70 000 / 110 000 € en caisse | budget < −20 000 € | 3 |
| 4 | L'académie d'abord | Amérique du Sud, 6e club, trio de 17 à 19 ans (potentiel +1,5 à +3, attributs × 0,94) | top 7 / top 4 / top 2 | moins de 2 joueurs de 21 ans ou moins | 3 |
| 5 | Sprint vers le Major | Europe, 6e club, **9 semaines** | qualifié pour le Major 1 / dernier carré / Major gagné | — | 3 |
| 6 | Vestiaire en feu | Océanie, 1er club, moral 24 à 38, fatigue +15, synergie −25, confiance 45 | top 2 / qualifié pour le Mondial / dernier carré d'un Major | confiance < 15 % | 4 |
| 7 | Le grand favori | Europe, 1er club, cadres de 25 ans et plus, fatigue +20 à +30, confiance 50 | Open gagné / Major gagné / Mondial gagné | — | 4 |
| 8 | Dynastie express | MENA, 4e club, **2 saisons** (41 semaines) | 1 titre / qualifié pour un Major / qualifié pour le Mondial | — | 5 |

Rang = classement de la région aux points de la saison (puis réputation). Mesuré sans aucune gestion (8 graines) : Premier contrat bronze 8/8 ; La remontée bronze 3/8 ; Caisses vides bronze 1/8 ; L'académie d'abord bronze 6/8 dont 2 or ; Sprint 3/8 ; Vestiaire en feu 5/8 ; Grand favori 5/8 ; Dynastie 3/8. Un joueur qui gère fait mieux : les paliers d'or demandent de vraies décisions.

### Graine partageable

- Code **`KD-XXXX-XXXX`** : 8 caractères de l'alphabet `23456789ABCDEFGHJKLMNPQRSTUVWXYZ` (ni 0, 1, I, O) = 40 bits : scénario (4 bits), modificateur (3 bits), graine du monde (28 bits, 1 à 268 435 456) et clé de contrôle (5 bits) qui repère une faute de frappe (≈ 97 % des fautes d'un caractère). Majuscules ou minuscules, tirets et espaces libres, « KD » facultatif.
- Le même code recrée **exactement** la même partie : monde de `NewWorld` avec la graine, club choisi par son rang de réputation, `StartCareer`, puis les retouches du scénario et du modificateur tirées d'un **hasard dérivé** du code (jamais le hasard du jeu) : la suite de la partie est celle d'une carrière ordinaire avec cette graine.
- La carte d'un scénario ouvre sa « graine officielle » (la même pour tous) ; « Nouvelle graine » en tire une autre.

### Défi de la semaine (hors ligne)

- Calculé depuis la **semaine ISO** de la date UTC (clé « 2026-S50 ») : empreinte de la clé → scénario (8), modificateur (1 à 7) et graine. Même code pour tous les joueurs, sans réseau ; il change chaque lundi.
- Modificateurs : budget serré (budget × 0,6), président nerveux (confiance −15, 20 au moins), effectif épuisé (fatigue +25), moral en berne (moral −20), trio désaccordé (synergie −20), sans entraîneur (pas d'entraîneur principal au départ), coup de pouce d'un sponsor (budget × 1,3).

### Écrans

- **Défis** (`-ecran defis [-onglet liste|fiche|semaine|code|suivi|resultat] [-scenario id|n] [-code texte] [-etape n]`) : défi de la semaine mis en avant, 8 cartes (difficulté, région, durée, médaille obtenue), saisie d'un code (erreurs : format, faute de frappe, version), médailles obtenues ; fiche : récit, situation (club, budget, confiance, niveau, durée, trio), paliers, défaites, code à copier, record. Échap / B : fiche → liste → accueil.
- **Bureau** : encart du défi en cours (semaines restantes, 3 paliers avec la valeur actuelle, contraintes, code, Abandonner).
- **Résultat** : médaille, victoire ou défaite et raison, paliers, score, nouveau record, code à copier ; « Continuer la carrière » ou « Autres défis ».
- État : **Nouveau**.

## 26. Images et clips à partager (P23, #429, jeu Unity)

Pilier 5 « fait pour être partagé ». Présentation seulement : rien ne change dans la partie ni dans la sauvegarde. **Tout reste sur l'ordinateur du joueur** : aucun envoi en ligne, aucun réseau social appelé, le jeu ne fait qu'écrire des fichiers et ouvrir le dossier.

- **Dossier** : `Images\Kickdrive Manager` du joueur, sinon `Application.persistentDataPath/Partage`. Noms lisibles et triables : `kickdrive-{capture|clip|carte}-{club}-s{saison}-{aaaammjj-hhmmss}[-{format}].{png|gif}` (lettres ASCII, un nom pris reçoit -2, -3…). Après chaque enregistrement, un avis en bas à droite donne le nom, le dossier et « Ouvrir le dossier » (ne prend pas le focus, se ferme seul après 10 s). Réglages › Affichage : dossier, bouton Capture, « Clips : aussi en images PNG ».
- **Capture en un bouton** : F12 ou le bouton Vue de la manette, partout ; bouton « Capture » du direct et des Réglages. PNG à pleine résolution avec un petit filigrane « Kickdrive Manager » (police du jeu), écrit sur un fil de fond.
- **Clip d'un but** : pendant le premier angle du ralenti (derrière le buteur, environ 5 s, 6 s au plus), l'image du stade 3D est recadrée en 16:9 strict, réduite et lue sans bloquer le GPU, selon la qualité : Bas 384×216 à 12 i/s, Moyen 512×288 à 15 i/s, Haut 640×360 à 15 i/s ; la première image est prise après la coupe vers la caméra du ralenti (jamais le plan large d'avant). « ● Clip » (bouton, C, stick droit enfoncé) pendant le ralenti ou dans les 8 s qui suivent écrit un GIF animé en boucle : encodeur du jeu (`Coeur/Partage/EncodeurGif.cs`, LZW 12 bits), une palette de 256 couleurs commune à tout le clip (coupe médiane, pas de scintillement), tramage ordonné léger, filigrane matriciel ; les pixels inchangés d'une image à l'autre sont transparents, et le fichier reste sous 5 Mo (sinon une image sur deux, puis sur trois, puis demi-taille). **MP4** : pas d'encodeur vidéo utilisable dans un jeu Unity sans bibliothèque tierce (celui d'Unity n'existe que dans l'éditeur) ; à la place, le réglage « images PNG » écrit aussi chaque image du clip dans un dossier à son nom, pour un logiciel de montage.
- **Carte de fin de saison** : depuis la cérémonie des trophées (« Carte de la saison ») et Saison › Histoire › Archives. Image PNG 1080×1350 (portrait 4:5) ou 1920×1080 (paysage 16:9), tirée de l'archive P21 de la saison : blason et couleurs du club, rang et classement du circuit (5 premiers et le club), palmarès (titres, champion du monde, meilleur manager, sinon meilleur résultat), objectif du propriétaire, joueur de la saison (MVP s'il est du club, sinon le mieux classé du club dans le top mondial, sinon le meilleur buteur), chiffres clés (séries G–P, % de victoires, rang, points ; en paysage records battus et titres en carrière) et **note du manager** sur 10 : 5 ; objectif +2 (manqué −1,5) ; part de séries gagnées × 2,5 − 1 ; rang 1er +1, 2e–3e +0,5, au-delà du 8e −0,5 ; +1 par titre (+2 au plus) ; champion du monde +1 ; meilleur manager +0,5 ; bornée de 1 à 10, au demi-point. Rendu par un panneau UI Toolkit hors écran à la taille réelle (mêmes styles que le jeu).
- Vérifier : `-capture f.png -ecran carte-saison [-onglet paysage] [-carte]` (avec `-carte`, les deux PNG sont écrits à côté de la capture) ; `-capture f.png -ecran direct -ralenti -clip` (GIF du premier but écrit à côté de la capture, la capture montre l'avis) ; `-photo` avec n'importe quel écran (capture en un bouton, puis capture de l'avis). L'autopilote ouvre la carte depuis la cérémonie et l'enregistre.
- État : **Nouveau** (tests du cœur : encodeur relu par un décodeur indépendant, filigrane, noms, mise en page, note, cartes de 3 saisons simulées).

## 27. Éditeur de monde (P24, #430, jeu Unity)

Le joueur crée ou modifie des clubs, des joueurs et des livrées dans un **pack de monde**, l'enregistre en fichier local et le choisit au début d'une nouvelle carrière. Le jeu ne livre aucun pack et aucun vrai nom : tout ce qu'un pack contient vient du joueur (`docs/JURIDIQUE.md`, J16).

Code : `unity/Assets/Jeu/Coeur/Carriere/PackMonde.cs` (format, validation, copie du monde d'origine, application) ; écrans : `Ecrans/EditeurMonde.cs`, `Ecrans/PacksLocaux.cs` (fichiers), choix du monde dans `Ecrans/Creation.cs` (étape 1) ; tests : `unity/Tests/Coeur.Tests/PackMondeTests.cs` ; textes : clés `pack.*` et `u.ed.*`. Sauvegarde : clé `pack` (nom, version, empreinte du pack, livrée de chaque club) ; une partie sans cette clé est une carrière dans le monde d'origine.

### Le pack (fichier JSON versionné)

- En-tête : `format` = `kickdrive-monde`, `versionFormat` (1 aujourd'hui ; un pack d'un format plus récent est refusé avec un message), `id` (nom du fichier : minuscules, chiffres, tirets), `nom`, `auteur`, `description`, `version` du pack, `remplacerLibres`.
- `livrees` : `id`, `nom`, 2 ou 3 `couleurs` (#rrggbb : carrosserie, motif, accent), `motif` (uni, bandes, chevrons, damier, dégradé).
- `clubs` : `id`, `nom` (3 à 28 caractères : lettres, chiffres, espace simple, - ' ’ . &), `sigle` (2 à 4 majuscules ou chiffres), `region` (EU, NA, SAM, MENA, OCE, APAC, SSA), 2 `couleurs`, `reputation` (5 à 98), `budget` (10 000 à 2 000 000 €), `livree` facultative.
- `joueurs` : `id`, `pseudo` (2 à 16 lettres, chiffres, - _ . ; sans espace), `nationalite` (une des nationalités du jeu), `age` (15 à 35), `role` (PM, FI, AN, EL, PO), `region` (obligatoire pour un agent libre ; sinon celle du club), `club` facultatif, `potentiel` facultatif (6 à 20, une décimale), `attributs` (entiers de 1 à 20, chacun facultatif).
- Validation stricte avant tout enregistrement, import ou application : champs inconnus, types, bornes, longueurs, caractères (aucune balise, aucun caractère de contrôle, aucun emoji), doublons (identifiants ; noms de club et pseudos sans tenir compte des majuscules), références (club, livrée), au plus 76 clubs, 800 joueurs, 100 livrées, 2 Mo ; par région au plus son nombre de clubs du monde (16 en EU et NA, 12 en SAM, 8 ailleurs) ; par club au plus 5 joueurs et 1 joueur d'une autre région. Chaque erreur dit l'élément (« Joueur n°3 « Zenix » »), le champ et la règle.
- Un même pack donne toujours le même fichier (indentation fixe) : l'export puis l'import rendent un fichier identique.

### Application au début d'une carrière

- Création de carrière, étape 1 : « Monde de la carrière » = monde d'origine ou un pack valide du dossier Packs. Le monde est refait avec la même graine puis le pack appliqué, avant le choix du club. Jamais pendant une carrière (refusé par le cœur).
- Chaque club du pack prend la place d'un club généré de sa région, **rang de réputation contre rang de réputation** (le meilleur club du pack remplace le meilleur club généré) : le nombre de clubs par région et les compétitions ne changent pas. Il prend le nom, le sigle, les couleurs, la réputation, le budget (un club de l'ordinateur retrouve le budget de sa réputation à la saison suivante, comme les autres) et un staff de niveau 7 + réputation / 9.
- Les joueurs du pack signent dans leur club (salaire demandé, contrat de 1 à 3 saisons) ; un club qui a moins de 3 joueurs du pack garde des joueurs générés du club remplacé pour en avoir 3, les autres quittent le monde. Un joueur sans club devient agent libre de sa région. `remplacerLibres` : les agents libres générés partent.
- Ce que le pack ne dit pas est tiré par un hasard dérivé (graine du monde + identifiant) : attributs manquants (autour de la moyenne des attributs donnés, selon le rôle), potentiel (moyenne des attributs + 0,5 par année avant le pic), caractère, pic de forme, entente. Le hasard principal ne bouge pas. Un joueur généré qui porte le pseudo d'un joueur du pack en change.
- Livrée : la couleur de la livrée habille les voitures du club en match à la place de la couleur du club, selon la règle des couleurs du match 3D ci-dessous ; le motif est gardé avec la carrière (rendu 3D du motif : avec P25).
- Match 3D : la carrosserie est toujours bleu électrique (côté 0) ou orange franc (côté 1, ~#FF7A1A perçu à l'écran), quelles que soient les couleurs des clubs ; néons, filets lumineux, liseré des pneus, traînée de boost et halo au sol sont à la couleur du côté.
- Règle des couleurs secondaires (passe 3) : une voiture n'a jamais de couleur concurrente de celle de son côté. Bandes, toit, aileron et accent ne prennent qu'un neutre (perle, graphite, noir satiné) ou une nuance de la couleur du côté (abricot pâle sur l'orange, marine sur le bleu), tirés de la couleur du club ou de sa livrée : club neutre → son neutre ; club de la teinte du côté → nuance du côté ; autre club → perle (club clair) ou graphite (club foncé). La couleur propre du club n'apparaît qu'en petit : écusson sur le toit (ou le capot) et filet fin au bord de l'aileron ; une couleur de club proche du camp adverse y devient un neutre perle ou graphite (`Stade3D.Livree`, `LivreeNeutre`, `LivreeLisible`).
- Vitrine de l'accueil (pas d'adversaire) : la carrosserie prend la couleur du club, éclaircie si elle est trop sombre ; le reste suit la même règle (neutre ou nuance de la carrosserie, seconde couleur du club sur l'écusson et le filet) (`Stade3D.LivreeVitrine`).
- Accueil › **Éditeur de monde** : onglets Clubs et Joueurs (listes avec recherche par nom, sigle, région, club ou nationalité), Fiche (champs de texte, choix aux boutons, réglages − et +, pastilles de couleur, aperçu de l'écusson et de la livrée, attributs par famille, problèmes de l'élément), Packs (en-tête, validation, Enregistrer, Exporter, Pack vide, Partir du monde d'origine, Mes packs, Importer, Ouvrir le dossier).
- Fichiers : `Packs/` dans le dossier des sauvegardes (`persistentDataPath`) ; `Packs/Import/` pour les fichiers reçus, vérifiés et précédés d'un avertissement sur les contenus (pas de vrais noms ni logos) avant de rejoindre les packs ; `Packs/Exports/<id>-v<version>.json` pour partager. Rien n'est envoyé en ligne.
- « Partager sur le Workshop » est visible mais désactivé, avec la mention de l'avis juridique (décision de Tim, `docs/JURIDIQUE.md`).
- Clavier et manette : tout est un bouton ou un champ focusable ; Échap ou B ramène de la fiche à la liste, puis à l'accueil.
- Captures : `-capture f.png -ecran editeur [-onglet clubs|joueurs|fiche|packs|import] [-joueur] [-livree] [-creation]`.
- État : **Nouveau** (cœur, tests, écrans ; Workshop fermé en attendant l'avis juridique).
