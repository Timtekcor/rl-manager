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
| Bureau · Accueil | Que faut-il régler avant le prochain match ? | Jouer le match | **Fait (refonte AAA)** : un seul `.go` (Continuer / Jouer) ; étapes des premiers pas en `.btn`, la prochaine soulignée à la couleur du club. |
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
| Club · Commercial | Comment faire grandir le club ? | Signer un sponsor | **Fait (refonte AAA)** : « Signer » plein par offre ; agence pleine seulement sans offre ; collection et journée fans en `.btn`. Pas de titre d'écran. |
| Club · Boutique / Concession | Quel habillage ? / Quelle voiture ? | Acheter | 3 `.go.s` (un par article) : acceptable dans une grille d'articles. |

## Reste à faire (hors de ce lot, écran par écran)

1. Presse (Flux) : un seul `.go` plein par écran (Bureau et Commercial faits pendant la refonte AAA).
2. Tailles des portraits encore écrites à la main dans les écrans (18 à 52 px) : passer aux tailles `Medaillon.*` au fil des retouches.
3. Vérifier sur captures (`-ecran moment -onglet <genre>`) le rendu des mises en scène en 1280×720 et en texte grand.

## Refonte « triple A » (branche `aaa-ui`, 9 déc. 2026)

Grille de notation d'une interface AAA de jeu de gestion sportive (note sur 10 ; avant = captures `lot-f`, après = estimation à vérifier sur les nouvelles captures).

| # | Critère | Avant | Pourquoi (avant) | Après (est.) |
|---|---|---|---|---|
| 1 | Image et identité (l'accueil donne envie) | 5 | Tuiles à rayures et cliparts plats (voiture, coupe, disquette) : jeu mobile | 8 |
| 2 | Hiérarchie et action principale unique | 6 | 4 boutons orange au Bureau, accueil sans action claire | 9 |
| 3 | Grille et rythme (8 px) | 6 | 10, 14, 18, 26 px mélangés ; blocs du Bureau irréguliers | 8 |
| 4 | Typographie (échelle, display) | 7 | Polices justes ; pas de vrai titre « display » à l'accueil, numéros doublés (« 1 » + « 1. ») | 8,5 |
| 5 | Profondeur et matière | 5 | Surfaces plates, rayures partout comme seule texture | 8 |
| 6 | Habillage broadcast du match | 5 | Score en morceaux laissant voir les écrans géants, élan flottant | 8,5 |
| 7 | Barre d'outils et densité du direct | 5 | « Capture » orpheline sur 2e ligne, groupes mélangés, 3 blocs empilés à droite | 8,5 |
| 8 | États (survol, focus, appui, désactivé) | 7 | Focus d'un seul signal, bord qui change d'épaisseur (saut) | 8,5 |
| 9 | Cohérence des composants (badges, sélection, onglets) | 7 | Sélection orange fixe (ignore la couleur du club), pastille qui mord sur « BUREAU », « Social » en casse différente | 8,5 |
| 10 | Lisibilité et contraste | 8 | Bon dans l'ensemble ; sous-titres de tuiles trop gris | 8,5 |
| | **Moyenne** | **6,1** | | **8,4** |

Reste pour 10/10 : animation d'entrée de l'accueil (révélation de l'image, 400 ms), chiffres tabulaires garantis (la police n'a peut-être pas de chiffres à chasse fixe : vérifier ou réserver la largeur partout), une vraie photo d'équipe dessinée dans la tuile Carrière (voitures du club), transitions de plan du direct (volet) unifiées avec le score, et la vérification à 1280×720 de la barre d'outils du direct.

## Passe AAA 2 (branche `aaa-ui`, 9 déc. 2026) : retours du jury à l'aveugle (6/10)

- **Fin de série (bug de données)** : le carton « Homme du match » cumulait la série (5 buts sur 3 manches, note moyenne, 2 MVP de manche) pendant que le panneau de droite montrait la manche 3 seule (1 but, MVP Lumis59, démos 0–0 contre 0/4 sur la série). Les chiffres étaient justes mais de deux sources différentes sans intitulé. Le panneau a maintenant deux vues, « Série » (par défaut : cumuls de `Diffusion.Stats`, tableau cumulé, homme du match marqué HDM par `Diffusion.Elire`, les sources du carton télé) et « Manche n » (l'ancien panneau) ; le carton dit « HOMME DU MATCH · SÉRIE ».
- **« Ember Team » au classement** : un vrai autre club (noms tirés préfixe + suffixe, `Monde.cs`, seul le nom complet est unique). Le club du joueur porte « VOUS » au classement du Bureau et de la Compétition.
- **Tailles de panneau** : `Jeu.TaillePanneau` pose `panneau-court` (< 900 px logiques de haut) et `panneau-etroit` (< 1600 de large) sur la racine ; 1280×720 donne environ 1490×840. Règles dans `Kickdrive.uss` et `Interface.uss` (accueil, Bureau, direct, frise de la Compétition).
- **Visualisations (Painter2D, `Graphes.cs`)** : `MiniCourbe` (pouls du Bureau, attrait des marques), `BarresForme` (forme récente), `BarreFourchette` (niveau estimé au Recrutement), `Touche` (icônes de touches Q/E, LT/RT, LB/RB selon `Jeu.ManetteActive`). Le pouls garde 6 relevés hebdomadaires dans `Partie.Autres["pouls"]` (affichage seulement).
- **Écrans creux** : Compétition › Tournoi (forme, frise du parcours de la saison, classement court, rivaux à surveiller) ; Messages (en-tête riche, joueurs et clubs cités cliquables, panneau ajusté au contenu, médaillons au lieu des lettres) ; Commercial (emplacements du maillot, attrait et courbe des fans).
- **Accueil** : la tuile Carrière affiche `Kickdrive.Spectacle.Vitrine.Image` (stade en direct) dès qu'elle existe, sinon le dessin ; filigrane « JOUER » retiré.

## Passe AAA 3 (branche `aaa-ui`, 9 déc. 2026) : jury 2 (interface 6/10)

Règles nouvelles dans `Ecrans/Theme/Direct.uss` (chargée en dernier par `Kickdrive.tss`).

- **Direct en plein cadre** (`.md-live`) : bandeau du haut fin, image 3D bord à bord, barre d'outils en bandeau de 52 px posé sur le bas de l'image, jauges de boost fines (pseudo + barre de 4 px) dans les coins bas, mises à jour sans reconstruction. Les consignes et le plan de jeu sont dans un **tiroir** à droite de l'image (`.md-tiroir`) : bouton « Consignes » de la barre, Tab au clavier, LS à la manette ; fermé par défaut, le dernier choix du joueur est gardé (`PlayerPrefs` « direct-tiroir ») ; le temps mort l'ouvre sans changer ce réglage ; la fenêtre du temps mort se centre sur la partie libre de l'image. Captures : `-consigne` ou `-tiroir` l'ouvrent (`MatchDirect.TiroirForce`).
- **Commentaire** : bandeau compact (nom et rôle à gauche, réplique sur deux lignes au plus), semi-transparent, entrée glissée et en fondu, effacé après ~4 s sans nouvelle réplique.
- **Ralenti** : bandes noires haut et bas (10 %), un seul bandeau « RALENTI · ANGLE n/3 · caméra » dans la bande du bas, « Passer » en bas à droite (Clip à sa gauche), plus de jauges, commentaire, barre, élan, tiroir ni pseudos ; volet au logo dessiné.
- **Pseudos sur les voitures** : plaque à la couleur du camp, centrée, écartée à l'écran (de côté puis vers le haut), cachée derrière le ballon (`Stade3D.EcranNom`, `Spectacle/Stade3D.Ui.cs`, lecture seule), fondu avec la distance.
- **Fin de manche, fin de série** (`.md-post`) : voile sombre sur le stade, plus de plaque du score (le titre est la seule mise en scène), plus de jauges vides ; colonne de badges dédiée (HDM, MVP ×n) dans les tableaux.
- **Composants** : `FonduDefilement` (fondu au bas de toute zone qui défile, plus de bouton coupé net) ; `Logo` / `LogoJeu` (`Logos.cs`) : écussons et logos de marques générés d'une graine (forme, motif découpé, biseau, monogramme), logo du jeu dessiné ; `Ui.ClasseNote` (échelle fixe des notes de match : or ≥ 8, vert ≥ 7, neutre ≥ 5,5, rouge) ; une seule couleur de lien (accent du club) ; « Refuser » rouge clair sur fond neutre ; textes à 12 px au moins.
- **Accueil** : plus de pictogrammes en filigrane ni de grille synthwave ; tuile Défis sur fond chaud ; voile franc sous « Carrière ».
