# Concept de RL Manager (livrable 1 de la pré-production, ticket #304)

Statut : **proposition à valider par Tim.** Rédigé le 7 décembre 2026. Remplace, une fois validé, la vision de la feuille de route du 4 décembre.
Chaque décision a des options, une recommandation et ce qu'elle change. Tim coche son choix (ou en écrit un autre) dans le ticket #304 ; ce document est alors mis à jour et passe en « validé ».

## La phrase du jeu (pitch)

> **RL Manager, c'est Football Manager pour l'e-sport de voitures-ballon : tu diriges un club, tu recrutes un trio, tu prépares chaque série, et tu regardes tes joueurs la jouer en 3D.**

Promesse gardée du concept : des matchs de 5 minutes lisibles, où la synergie d'un trio compte plus que trois stars.

## Décision A · Public cible

| Option | Pour | Contre |
|---|---|---|
| A1. Fans de l'e-sport Rocket League / RLCS (16–30 ans) | Public passionné, communauté Discord/Twitch, le jeu parle leur langue (rotations, boost, Majors) | Public plus petit que celui des jeux de gestion |
| A2. Joueurs de jeux de gestion sportive (Football Manager, managers e-sport) | Public habitué à payer pour un jeu de gestion profond | Il faut expliquer Rocket League à des gens qui n'y jouent pas |
| **A3. Recommandé : les deux, avec A1 en premier** | Le tutoriel et le vocabulaire visent les fans ; la profondeur (attributs, finances, recrutement) retient les joueurs de gestion | Demande un tutoriel soigné (il existe déjà) |

Ce que ça change : langue (anglais obligatoire pour toucher ces publics hors de France, voir décision D), ton du commentaire, communication sur Twitch/Discord.

## Décision B · Plateforme de sortie

| Option | Pour | Contre |
|---|---|---|
| **B1. Recommandé : PC sur Steam (le `.exe` Electron actuel), avec une démo gratuite dans le navigateur** | Le jeu tourne déjà : aucun portage. Steam donne la boutique, les mises à jour, la liste de souhaits, Steam Deck possible | Electron est lourd (≈140 Mo) ; il faudra signer l'exécutable et tester sur Steam Deck |
| B2. Navigateur seulement, gratuit | Rien à installer, partage par lien | Pas de revenu, pas de vitrine Steam |
| B3. Portage Unity C# (prévu au concept du 4 déc.) | Moteur « standard », consoles possibles plus tard | Tout refaire : plusieurs mois perdus, alors que le jeu HTML/JS marche et est testé |

Ce que ça change : le concept du 4 décembre (Unity) est officiellement abandonné si B1 est choisi. Mobile et consoles : hors sujet pour la 1.0.

## Décision C · Modèle économique

| Option | Pour | Contre |
|---|---|---|
| **C1. Recommandé : jeu payant à petit prix (10–20 €), sans achat dans le jeu** | Simple, honnête, pas de classification « achats aléatoires », pas de risque juridique sur les packs | Le mode Cartes n'a plus de « boutique » en argent réel (il reste jouable avec la monnaie gagnée en jouant) |
| C2. Gratuit avec achats (packs payants) | Revenu potentiel plus haut | Les packs payants sont des achats aléatoires (« loot boxes ») : interdits en Belgique, mention PEGI obligatoire, mauvaise image ; demande serveur, paiement, anti-triche |
| C3. Gratuit, sans rien à vendre | Aucune contrainte | Aucun revenu, mais compatible avec la politique de fans d'Epic (voir décision E) |

## Décision D · Langues

**Recommandé : français et anglais à la 1.0.** Le jeu est aujourd'hui tout en français, textes écrits directement dans le code. Ajouter l'anglais demande de sortir les textes dans des fichiers de langue : c'est un chantier de l'étape Production, à prévoir dès maintenant dans le périmètre. Les voix des commentateurs restent en français à la 1.0 (anglais après la sortie).

## Décision E · Vrais noms ou monde inventé (le pilier contredit)

Le concept du 4 décembre disait « écosystème fictif, sans licence ». Le jeu utilise aujourd'hui les vrais clubs et joueurs RLCS. Voir `docs/JURIDIQUE.md` pour le détail.

| Option | Pour | Contre |
|---|---|---|
| E1. Vrais noms, comme aujourd'hui | Immersion immédiate pour les fans | **Incompatible avec une vente** sans accords (droit au nom des joueurs, marques des clubs, politique d'Epic qui interdit tout but commercial) |
| **E2. Recommandé : monde inventé dans le jeu, et un « fichier d'effectifs » que le joueur peut importer lui-même** | Vendable ; c'est la méthode connue des jeux de gestion sans licence (fichiers de la communauté) ; le moteur et les écrans ne changent pas. **Le monde inventé existe déjà** (case « monde fictif » à la création, #80) : il suffit d'en faire le seul monde livré | Il faut sortir la liste `REAL` du jeu livré et écrire l'import d'un fichier d'effectifs |
| E3. Monde inventé, sans import | Le plus sûr juridiquement | Moins d'attrait pour les fans |

## Décision F · Piliers révisés

Proposition de 5 piliers pour la 1.0 (à garder ou corriger) :

1. **Le trio avant l'individu.** (gardé) La synergie et les rôles décident autant que la note.
2. **Des matchs qu'on regarde, et qu'on comprend.** (changé : 3D au lieu de 2D) Le match 3D est le spectacle, la vue tactique 2D est l'outil d'analyse ; chaque but s'explique dans le résumé.
3. **Le talent est caché.** (gardé) La connaissance d'un joueur monte avec le recrutement et l'analyse ; les notes affichées ont une marge d'erreur.
4. **Une carrière courte et volatile.** (gardé) Jeunes prodiges, déclin vers 24–27 ans, contrats courts, propriétaire exigeant.
5. **Un monde qui vit sans toi.** (changé : vivant, plus forcément fictif selon E) Transferts, retraites, nouvelles stars, saisons RLCS crédibles.

## Décision G · Place du mode Cartes

Le mode Cartes (packs, collection, divisions en ligne, coupe, draft) est presque un deuxième jeu, absent du concept.

| Option | Pour | Contre |
|---|---|---|
| G1. Dans la 1.0, en ligne | Rejouabilité, aspect social | Serveur, anti-triche (#272), RGPD, modération des pseudos, équilibrage d'un second jeu : retarde la 1.0 |
| **G2. Recommandé : la 1.0 est la Carrière ; le mode Cartes sort après, en mise à jour gratuite** | La 1.0 se concentre sur la promesse du jeu ; le travail fait sur Cartes n'est pas perdu (gardé dans le code, caché ou marqué « bientôt ») | Les joueurs actuels du mode Cartes le perdent jusqu'à la mise à jour |
| G3. Le mode Cartes devient la démo gratuite | Vitrine du moteur de match | Mauvais message : la démo ne montre pas le vrai jeu |

## Résumé des recommandations

A3 fans d'abord · B1 Steam + démo navigateur · C1 payant sans achat · D français + anglais · E2 monde inventé + import · F 5 piliers révisés · G2 Carrière d'abord, Cartes après.
