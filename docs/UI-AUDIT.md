# Audit de l'interface : un écran = une question (P26, #432)

Fait le 9 déc. 2026 sur la version Unity (`unity/Assets/Jeu/Ecrans`). Règle : chaque écran répond à **une** question, a **une** action principale (bouton `.go`, seul élément plein à la couleur du club) ; le reste est secondaire (`.btn`, contour ou fond neutre).

## Ce qui est en place pour tous les écrans

- **La question** de l'écran s'affiche dans la barre des sous-onglets, à côté du fil d'Ariane (`Regie.Entete`, clés `u.q.<onglet>`, une par sous-onglet, testées par `InterfaceTests`).
- **Visages et blasons** : composant commun `Medaillon` (`Ecrans/Interface.cs`) avec 5 tailles (XS 20, S 28, M 36, L 56, XL 96) ; repli : initiales sur la couleur du club, écusson neutre aux initiales du nom.
- **Mouvement** : entrée d'écran 220 ms (de côté au changement de sous-onglet, l'en-tête reste fixe), cartes en cascade 220 ms (35 ms entre deux, 320 ms au plus), fenêtres 200 ms, compteurs et jauges 250 ms, appui 150 ms. « Animations réduites » : plus aucune transition (classe racine `anim-reduites`).
- **Sons d'interface** (synthétisés, `Spectacle/Sons.cs`) : survol, clic, valider, onglet, retour, notification, erreur, récompense ; volume et coupure dans Réglages › Interface.
- **Mises en scène** (`Ecrans/MiseEnScene.cs`, même fond et même révélation que la cérémonie des trophées) : signature, titre, promotion (palier de réputation ou nouveau poste), licenciement, record du club.

## Écran par écran

| Rubrique · onglet | Question | Action principale | Bruit relevé / à faire |
|---|---|---|---|
| Bureau · Accueil | Que faut-il régler avant le prochain match ? | Jouer le match | 3 `.go` (étapes des premiers pas en `.go.s`) : garder un seul `.go` plein, passer les étapes en `.btn`. |
| Bureau · Messages | Qui attend une réponse ? | Répondre (accepter / prolonger) | Chaque message a maintenant un visage ou un blason. Filtres nombreux (14) : les vides sont déjà masqués. |
| Bureau · Flux | Que dit-on de votre club ? | Entrer en conférence | 3 `.go` dans la presse : la conférence en cours seule doit rester pleine. |
| Bureau · Carrière | Où en est votre carrière ? | Répondre à l'offre en attente | 6 `.go` (offres, sélection) : un seul visible à la fois en pratique, à vérifier sur capture. |
| Équipe · Effectif | Qui joue, et qui est en forme ? | Choisir les titulaires (glisser) | Pas de `.go` : l'action est le glisser-déposer ; correct. |
| Équipe · Tactique | Comment votre équipe doit-elle jouer ? | Choisir le plan | Pas de `.go` ; correct. |
| Équipe · Entraînement | Sur quoi travailler cette semaine ? | Choisir le programme | Pas de `.go` ; correct. |
| Équipe · Staff | Votre encadrement est-il à la hauteur ? | Engager | 1 `.go` ; correct. |
| Équipe · Académie | Quels jeunes faire grandir ? | Promouvoir / intégrer | 6 `.go.s` répartis dans les fiches ; en liste, un seul par aperçu. Pas de titre d'écran (`titre`) : la question le remplace. |
| Mercato · Recrutement | Quel joueur renforcerait votre équipe ? | Faire une offre | 1 `.go` ; correct. |
| Mercato · Contrats | Quels contrats prolonger ? | Prolonger | Négociation (MercatoUi) : 4 `.go`, un par étape de la fenêtre ; correct. |
| Saison · Compétition | Où en êtes-vous ? | Jouer | 14 cartes : la plus dense ; la cascade est plafonnée à 320 ms. Blasons déjà partout. |
| Saison · Monde | Qui domine la scène mondiale ? | Ouvrir une équipe | Correct. |
| Saison · Histoire | Quelle histoire votre club écrit-il ? | Voir les records | Archives : blasons et initiales ajoutés aux classements et meilleurs joueurs. |
| Club · Finances | Votre club vit-il au-dessus de ses moyens ? | (lecture) | Pas d'action : écran de lecture, correct. |
| Club · Installations | Quelle installation améliorer ? | Améliorer | 1 `.go` ; correct. |
| Club · Commercial | Comment faire grandir le club ? | Signer un sponsor | 5 `.go.s` (agence, sponsor, collection, journée fans) : à ramener à un seul plein, les autres en `.btn`. Pas de titre d'écran. |
| Club · Boutique / Concession | Quel habillage ? / Quelle voiture ? | Acheter | 3 `.go.s` (un par article) : acceptable dans une grille d'articles. |

## Reste à faire (hors de ce lot, écran par écran)

1. Bureau, Presse, Commercial : un seul `.go` plein par écran (les autres en `.btn`), à faire avec les corrections d'écrans en cours pour éviter les conflits.
2. Tailles des portraits encore écrites à la main dans les écrans (18 à 52 px) : passer aux tailles `Medaillon.*` au fil des retouches.
3. Vérifier sur captures (`-ecran moment -onglet <genre>`) le rendu des mises en scène en 1280×720 et en texte grand.
