# Tests avec des joueurs extérieurs (protocole, étape 2, ticket #310)

Écrit le 7 décembre 2026. But : savoir si quelqu'un qui ne connaît pas le jeu **comprend**, **s'amuse** et **a envie de rejouer**, et trouver ce qui le bloque. C'est ce qu'un studio appelle un *playtest*. Il ne remplace pas les tests automatiques : il mesure ce qu'aucun test ne voit.

Responsable proposé : Charlo (assurance qualité). Première session : avant la version 0.3.0 (31 janv. 2027, `docs/PLAN-PRODUCTION.md`), puis une session par jalon.

## Qui

- **5 joueurs par session**, qui n'ont jamais vu le jeu et qui ne travaillent pas dessus. Au moins 2 qui jouent à des jeux de voitures-ballon, au moins 2 qui jouent à des jeux de gestion sportive.
- Pas Tim, pas Charlo, pas un joueur déjà testé (un testeur ne découvre le jeu qu'une fois).
- Mineurs : seulement avec l'accord d'un parent.

## Ce qu'on leur donne

- La **version numérotée** du jalon (pas la version de développement), le `.exe` ou le lien du site.
- Aucune explication. Une seule phrase : « C'est un jeu de gestion d'une équipe e-sport de voitures-ballon, joue comme tu veux pendant 30 minutes. »

## Déroulé (45 minutes)

1. **30 minutes de jeu sans aide.** L'observateur regarde (en vrai ou en partage d'écran) et **ne répond à aucune question** : il note où le joueur hésite, se trompe ou abandonne. Le joueur pense à voix haute.
2. **10 minutes de questions**, toujours les mêmes (ci-dessous).
3. **5 minutes** : le joueur note le jeu.

## Ce qu'on note pendant le jeu

| Moment | À noter |
|---|---|
| Création de carrière | Temps pour la finir ; ce qui n'est pas compris |
| Tutoriel | Lu ou passé ; à quelle étape le joueur décroche |
| Premier match | A-t-il trouvé comment le lancer ? A-t-il regardé, accéléré, simulé ? |
| Après le match | Sait-il dire pourquoi il a gagné ou perdu ? |
| Semaine suivante | Sait-il quoi faire ensuite (entraînement, recrutement) ? |
| Partout | Chaque bug, chaque texte pas compris, chaque clic qui ne fait rien |

## Mesure de fluidité (P8)

À chaque session, sur la machine du testeur : ouvrir le jeu avec `?perf=1` à la fin de l'adresse (navigateur) ou, dans le `.exe`, taper `localStorage.setItem('rlm_perf','1')` dans la console puis relancer. Un compteur s'affiche en bas à gauche (images/s, image la plus lente, appels de dessin). Noter pendant le premier match : le modèle de PC (ou Steam Deck), la taille de l'écran et les images/s. **Objectif de la bêta : 60 images/s en 1080p sur un PC modeste, 30 sur Steam Deck.** Le test automatique `tests/test-perf.js` surveille, lui, le budget d'appels de dessin, de triangles et les fuites de mémoire à chaque PR.

## Les questions (toujours les mêmes)

1. Raconte-moi en une phrase ce qu'est ce jeu.
2. Qu'est-ce qui t'a plu ? Qu'est-ce qui t'a ennuyé ?
3. À quel moment tu ne savais plus quoi faire ?
4. Pourquoi ton équipe a gagné ou perdu son dernier match ?
5. Si tu pouvais changer une seule chose, ce serait quoi ?
6. Tu y rejouerais ce soir ? Tu l'achèterais ? (oui / peut-être / non)

## Notes (de 1 à 5)

Compréhension · Plaisir · Envie de rejouer · Clarté des menus · Le match est-il agréable à regarder.

## Après la session

- Chaque bug → un ticket `bug` (modèle « Bug » sur GitHub), avec le moment et la version.
- Chaque blocage de compréhension → un ticket avec l'étiquette de l'étape en cours (ce n'est pas une nouvelle fonctionnalité, c'est une correction de prise en main).
- Chaque envie nouvelle d'un testeur → un ticket `idée` (pas de développement sans passer par le périmètre).
- Un résumé dans la consigne des étapes (#312) : les 5 notes moyennes, les 3 plus gros blocages, la réponse à la question 6.

## Ce qui fait passer la porte

Pour l'Alpha (0.5.0) : au moins 4 testeurs sur 5 savent expliquer le jeu en une phrase (question 1) et lancent leur premier match sans aide. Pour la Bêta (0.9.0) : note moyenne de plaisir au moins 3,5 sur 5 et au moins 3 testeurs sur 5 répondent « oui » ou « peut-être » à la question 6.
