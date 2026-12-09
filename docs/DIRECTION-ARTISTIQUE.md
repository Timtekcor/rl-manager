# Bible artistique et sonore de RL Manager (livrable 5 de la pré-production, ticket #308)

Validée le 7 décembre 2026 par Claude, sur délégation de Tim. Elle écrit ce qui a été choisi au fil des PR (style « Overtime Grid » du 6 déc., menus façon Carrière, match 3D) pour que tout nouvel écran, son ou image reste dans le même style.
Captures de référence : `captures/` (menus-*.jpg, match-*.png) et les captures comparées sur chaque PR (`tests/captures.js`).

## 1. L'intention

**Une régie de diffusion e-sport, la nuit.** Fond très sombre, lumières néon qui viennent de l'arène, chiffres nets comme un habillage TV. Le joueur est un manager dans sa salle de contrôle, pas dans un tableur.

Trois mots : **broadcast, lisible, nerveux.**

À éviter : copier l'apparence, les logos, les polices ou les menus d'un jeu ou d'une compétition existants (voir `docs/JURIDIQUE.md`). On s'inspire d'une *structure* (hub central, rubriques, liste + aperçu), jamais d'un *habillage*.

## 2. Couleurs (`css/commun.css`, `:root`)

| Rôle | Variable | Valeur |
|---|---|---|
| Fond | `--bg` | `#080b11` |
| Surfaces, de la plus basse à la plus haute | `--s1` à `--s4` | `#0f141d`, `#151c28`, `#1d2635`, `#263145` |
| Traits | `--line` | `#243044` |
| Texte / texte secondaire | `--ink` / `--mute` | `#eef3fa` / `#8e9bb1` |
| Bleu (équipe bleue, action principale) | `--blue` | `#2f80ff` |
| Orange (équipe orange, accent du club) | `--org`, `--club` | `#ff8a1f` |
| Réussite / échec / attention | `--good` / `--bad` / `--warn` | `#2fd17c` / `#ff4d6a` / `#ffc53d` |

Règles :
- **Jamais de couleur écrite en dur dans un composant** : toujours une variable.
- Les couleurs du club du joueur remplacent `--club` / `--club2` : l'interface prend les couleurs de son équipe.
- Un statut = **couleur + icône + mot**, jamais la couleur seule (daltonisme).
- Contraste du texte au moins 4,5:1 (vérifié par l'audit `AUDIT=1 node tests/captures.js`).

## 3. Typographie (`css/polices/`, licence SIL OFL)

- **Titres, chiffres, onglets : Chakra Petch** (500, 700), variable `--f-titre`. Anguleuse, technique.
- **Texte : Barlow** (400, 500, 600), variable `--f-texte`. Étroite, très lisible en petit.
- Polices embarquées : le jeu ne dépend pas d'Internet. Taille de texte au moins 14 px ; chiffres tabulaires dans les tableaux.

## 4. Mise en page et composants

- **5 rubriques en onglets** en haut (Bureau, Équipe, Mercato, Saison, Club), sous-onglets en dessous ; raccourcis 1–5, Q/E, Échap.
- **Gabarit « liste + aperçu »** (classes `.rx`, `.rx-t`, `.rx-ap`) : liste à gauche, aperçu de l'élément choisi à droite, fiche complète en fenêtre. Trois couches d'information : coup d'œil, aperçu, fiche.
- **Un seul bouton d'action principal par écran.**
- Cartes (`.card`), indicateurs (`.kpis`), étiquettes (`.tag`), icônes `ic()` dessinées par le jeu.
- Écussons des clubs dessinés par le jeu (`js/commun/ecussons.js`), visages dessinés (`js/commun/visages.js`) : jamais de logo ni de photo réels.
- Responsive : vérifier à 1280×720, 1440×900, 1920×1080 et 390 px de large (téléphone).

### 4 bis. Finition « triple A » de la version Unity (déc. 2026, `Theme/Kickdrive.uss`, `Ecrans/Dessins.cs`)

- **Grille de 8 px** (4 px pour les détails) : marges et écarts 8, 16, 24, 32, 40. Rythme vertical du Bureau : 24 px entre les blocs.
- **Profondeur sans ombre portée** (l'USS n'a pas `box-shadow`) : chaque surface (`.carte`, `.verre`, `.fen-box`, `.btn`, tuiles) a un **liseré de lumière en haut** (bord haut plus clair, 10 à 16 % de blanc) ; le bouton principal `.go` a un bord de 2 px dont le haut est éclairci. Lumière = halos dessinés (`Dessin.HaloDans`, toujours limités au cadre), jamais de motif répété.
- **Plus de rayures génériques** : les fonds de bandeau (`FondBandeau`) portent la lumière du club dans un coin, un contre-jour de la 2e couleur et un seul groupe de trois barres obliques à droite (signature d'habillage TV).
- **Accueil** : une image forte dessinée par le jeu (stade la nuit : projecteurs, tribunes, bandeau LED, pelouse en perspective, ballon sous la lumière) pour la Carrière, qui porte la seule action pleine (« Reprendre » / « Commencer ») ; les autres tuiles partagent un gabarit (halo de leur couleur, grand pictogramme au trait en filigrane qui déborde du bord, pictogramme net dans une pastille). Pictogrammes : `Icone.ICON` (grille 24, trait 1,8), jamais de clipart en couleurs pleines.
- **Focus clavier et manette** : toujours deux signaux (bord + fond, ou bord à la couleur du club), et jamais de changement d'épaisseur de bord (pas de saut de mise en page).
- **Sélection dans une liste** : surface relevée neutre (`--s4`) + liseré gauche à la couleur du club ; jamais une teinte orange fixe (elle ne suit pas la couleur du club).
- **Habillage du match (broadcast)** : le score TV est **une plaque opaque** accrochée au bord haut de l'image (écussons, sigles, score à largeur fixe, horloge, élan intégré dessous, liseré haut à la couleur de l'arène) ; bandeau des casters et jauges de boost sur la même matière (`#05070c`). Barre d'outils : [Temps mort] | réalisation (vitesse, vue, caméra, légendes au-dessus) | capture ; les sorties du direct (« Finir la manche », « Résultat immédiat ») sont dans l'en-tête. Colonne de droite en onglets « Consignes » / « Fil du match ».

## 5. Mouvement

- 4 durées : 120, 200, 300, 400 ms. Entrée décélérée `cubic-bezier(0,0,.2,1)`, sortie accélérée `cubic-bezier(.3,0,1,.3)`.
- Cascades de 30 à 50 ms, 500 ms au total au maximum. On n'anime que `transform` et `opacity`.
- `prefers-reduced-motion` coupe les animations à la racine.
- Chaque clic a un retour visuel et sonore (#295) ; pas de double-clic accidentel.
- **Version Unity (P26, #432)** : 150 à 250 ms (entrée d'écran 220, cartes 220 en cascade de 35 ms plafonnée à 320, fenêtres 200, compteurs et jauges 250, appui 150), mots-clés d'easing USS seulement (`ease-out`, `ease-out-cubic`), tout dans `Theme/Interface.uss` et `Anim` (`Ecrans/Interface.cs`) ; « Animations réduites » coupe toutes les transitions. Sons d'interface synthétisés (`Spectacle/Sons.cs`), volume à part dans Réglages › Interface. Audit des écrans : `docs/UI-AUDIT.md`.

## 6. Le match en 3D

- **Même réalisme que le sport réel, sans rien copier** : arène, voitures et ballon dessinés pour le jeu (carrosseries originales, noms de voitures inventés), lignes lumineuses, reflets, projecteurs, fumée, ombres de contact.
- Lisibilité d'abord : équipe bleue / équipe orange, ballon toujours visible, caméra derrière la voiture par défaut, vue TV au choix, fondu au noir pour les coupes (jamais de téléportation).
- Mécaniques visibles (aériens, wall drive, flicks, démos) seulement quand le moteur les décide : le spectacle ne change jamais un résultat.
- Qualité adaptative : sous 38 images/s, les effets coûteux se coupent d'eux-mêmes.
- Panneaux de l'arène : noms inventés (« PRO LEAGUE », sponsors inventés), jamais de vraie compétition ni de vraie marque.

### 6 bis. Matières photographiées (passe 4, version Unity)

- **Matières CC0 seulement** (Poly Haven, ambientCG ; crédits dans Réglages › Crédits, `Resources/Licences/CC0-Textures.txt`), rangées sous `unity/Assets/Jeu/Textures/CC0/<source>/` et préparées par `outils/textures/preparer.py` : albédos **désaturés et ramenés à une moyenne de 0,5** (la couleur de chaque pièce reste celle réglée dans le code ; la photo n'apporte que la matière), carte « métal + lissé » d'URP, normales OpenGL. Jamais de texture avec un logo, un texte ou une marque.
- **Pelouse** : le dessin du terrain (bandes de tonte, lignes) reste fait par le code ; une pelouse photographiée (Grass005) s'y ajoute en **détail** de 1,5 m, plus forte par taches de 8 à 30 m (pas de répétition visible) et **effacée sur les lignes peintes** (elles restent nettes).
- **Décor** : béton (escaliers, vomitoires, parvis), métal peint (salle du studio, caissons, cadres d'écran, cube vidéo), galvanisé (charpentes en treillis, mâts, garde-corps), tôle perforée (dessous du toit du Grand Dôme), dalles de caoutchouc lustrées (sol du studio), carbone sergé (pièces des voitures). Pas de matière sur les sièges ni sur le public (leur dessin reste lisible de loin).
- **Reflets** : un HDRI par arène (salle couverte à gradins désaturée pour le Grand Dôme, toit au crépuscule pour le plein air, studio photo pour le studio), au même niveau moyen que les reflets d'avant ; la vitrine de l'accueil reflète le studio photo (présentation de voiture). En Moyen et Haut, la sonde temps réel de l'arène garde la main pendant les matchs.
- **Qualité Bas** : ni relief ni normales de détail, textures à demi-résolution ; seul l'albédo de détail de la pelouse reste (un échantillon).

## 7. Son

- **Ambiance** : foule, moteurs, boost, touches de ballon, démos, explosions de but, bips du coup d'envoi.
- **Commentaire** : répliques écrites par nous, dans le ton d'un commentateur e-sport français (énergique, précis, jamais insultant) ; voix pré-enregistrées avec un modèle libre (`medias/voix/CREDITS.md`). **Jamais la voix ni les phrases d'un vrai commentateur.**
- **Musique de menu** : 5 styles (électro, hip-hop, lo-fi, rock, synthwave), licence CC0 (`medias/musique/CREDITS.md`), volume harmonisé.
- Volumes harmonisés (musique −15 LUFS, voix −16 LUFS) ; son, musique et voix réglables séparément dans les Paramètres.
- Tout nouveau son : une licence qui permet la vente, une ligne dans le `CREDITS.md` de son dossier.

## 8. Ton des textes

- Français clair. Le jeu **vouvoie** le joueur partout (tutoriel, messages du staff, propriétaire) : garder le vouvoiement.
- Des phrases complètes, pas de jargon de programmeur ; le vocabulaire e-sport (rotation, boost, kickoff, Major) est gardé parce que le public le connaît.
- Un texte = une ligne dans les fichiers de langue (à partir de P2, `docs/PERIMETRE-1.0.md`).
