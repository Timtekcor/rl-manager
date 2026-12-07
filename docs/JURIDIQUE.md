# Vérification juridique de RL Manager (livrable 4 de la pré-production, ticket #307)

Rédigé et validé le 7 décembre 2026, sur délégation de Tim : **« on ne prend pas de risque juridique »**. Règle pour tout le projet : en cas de doute, on prend l'option la plus sûre, et on ne met rien dans le dépôt public, le site ou le `.exe` qu'on n'a pas le droit de distribuer.

Ce document n'est pas un avis d'avocat. Avant une vente (étape 6), une relecture par un juriste reste recommandée, surtout pour le nom du jeu.

## Pourquoi c'est déjà urgent

Le dépôt GitHub est public, le jeu est en ligne sur GitHub Pages et le `.exe` est téléchargeable par tout le monde. Tout ce qui est dans `main` est donc **déjà distribué publiquement**, même sans vente.

## Les risques, et la décision prise

| # | Sujet | Risque | Décision | Où |
|---|---|---|---|---|
| J1 | **Vrais noms des joueurs RLCS** (liste `REAL`, `REAL2`, `REALFA` dans `js/carriere/monde.js`) | Droit au nom et à l'image des joueurs (personnes réelles, parfois mineures) : pas d'accord | **Retirés du jeu.** Le monde inventé (déjà existant, #80) devient le seul monde | ✓ Fait (#313, #314) |
| J2 | **Noms, sigles et couleurs des vrais clubs** (Gentle Mates, Vitality, Karmine Corp…) et livrées « aux couleurs des clubs réels » de la Boutique | Marques déposées des clubs et de leurs sponsors | **Retirés.** Livrées de la Boutique remplacées par des livrées de clubs inventés ; écussons dessinés d'après les vrais clubs supprimés ; images du site refaites | ✓ Fait (#313, #314) |
| J3 | **Rocket League, RLCS, Psyonix, Epic Games** | Marques d'Epic. Sa politique de contenus de fans n'autorise que du contenu non commercial, accessible gratuitement, avec la mention « non officiel » ; le logo et l'apparence officielle sont interdits | Aucune marque ni logo d'Epic dans le jeu (« RLCS » retiré des panneaux, « RL » retiré du rond central du terrain). Mention « jeu indépendant, non affilié » sur l'accueil et le site | ✓ Fait (#313, #314) |
| J4 | **Nom du jeu : « Kickdrive Manager »** (ancien nom de travail « RL Manager ») | « RL » est l'abréviation courante de Rocket League : risque de confusion avec une marque, bloquant pour une boutique | ✓ **Choisi par Tim le 7 déc. 2026** parmi trois noms inventés. « Cars Manager » écarté (marque CARS de Disney, vivante en classe 9, jeux vidéo : USPTO 78977546, 78979236) ; « Aerogoal » écarté (proche d'AIRGOAL et AEROBALL). Première recherche web : aucun jeu ni marque « Kickdrive ». Nom écrit à un seul endroit (`NOM_JEU`, `NOM_COURT`, `NOM_LOGO` dans `js/commun/version.js`). **Reste avant la page Steam** : recherche d'antériorité sur TMview (marques françaises, européennes, internationales ; classes 9 et 41), puis dépôt si Tim le souhaite. Le nom du dépôt GitHub et du .exe changera après cette vérification | Étape 7 |
| J5 | **Voitures « Octavo » et « Fennix »** | Trop proches des voitures officielles Octane et Fennec | **Renommées** avec des noms sans ressemblance | ✓ Fait (#313, #314) |
| J6 | **Photos de joueurs** | Droit à l'image | Aucune photo n'est dans le dépôt. L'import de photos par le joueur reste local à son appareil (jamais envoyé) | Rien à faire |
| J7 | **Mode Cartes en ligne (Supabase)** | Données personnelles (pseudo, identifiant anonyme, adresse IP vue par le serveur) : RGPD, mineurs | **Accord explicite avant toute connexion**, avec une note de confidentialité (`docs/CONFIDENTIALITE.md`) ; pseudo libre sans vrai nom ; rien ne part en ligne sans cet accord | ✓ Fait (#313, #314) |
| J8 | **Achats en argent réel et packs** | Achats aléatoires (« loot boxes ») interdits en Belgique, mention PEGI, TVA, droit de rétractation, mineurs | Déjà gelé (`ACHAT_REEL=false`, ticket #69). **Décision : jamais de packs payants.** Le jeu sera payant une fois (`docs/CONCEPT.md`, C1) | Règle permanente |
| J9 | **Polices Barlow et Chakra Petch** (`css/polices/`) | Licence SIL OFL 1.1 : le texte de la licence doit accompagner les fichiers | ✓ Fait : `css/polices/OFL-Barlow.txt`, `css/polices/OFL-ChakraPetch.txt` | ✓ Fait (#313, #314) |
| J10 | **Three.js** (`lib/three/`) | Licence MIT : garder le texte | Déjà fait (`lib/three/LICENSE`) | Rien à faire |
| J11 | **Musiques et voix** (`medias/`) | Licences | En règle : musiques CC0, voix générées avec un modèle sous licence Apache 2.0 (`medias/*/CREDITS.md`) | Rien à faire |
| J12 | **Écran des crédits** | Bonne pratique et obligation de certaines licences | Écran « Crédits et licences » dans Paramètres › Crédits (`js/ecrans/credits.js`), textes des licences lisibles hors ligne. Le jeu ne charge plus les polices chez Google (aucune adresse IP envoyée à un tiers) | ✓ Fait (#320) |
| J13 | **Commentaires et voix des vrais casters** | Droit d'auteur et voix de personnes réelles | Déjà refusé le 6 déc. : on écrit nos propres répliques ; l'import d'extraits audio par le joueur reste local | Règle permanente |
| J14 | **Classification d'âge** | Steam génère les classifications régionales à partir de son questionnaire de contenu ; l'Allemagne exige une classification | À remplir à l'étape 6 (aucun contenu sensible prévu) | Étape 6 |
| J15 | **Anciennes sauvegardes** | Une carrière créée avant la mise en conformité garde les vrais noms dans le navigateur du joueur | Ce sont ses données, jamais redistribuées par nous. Le jeu ne les recrée plus | Rien à faire |

## Règles permanentes pour toutes les PR

1. Aucun nom, pseudo, photo, logo, sigle ou couleur reconnaissable d'une personne, d'un club, d'un sponsor ou d'une compétition réels.
2. Aucune marque d'Epic Games ou de Psyonix dans le jeu, le site ou les fichiers livrés, sauf la mention « non affilié ».
3. Aucun achat en argent réel, aucun pack payant.
4. Aucune donnée envoyée en ligne sans accord explicite du joueur.
5. Tout fichier d'un tiers (police, son, image, bibliothèque) arrive avec sa licence et une ligne dans les crédits.

## Sources

- Politique de contenus de fans d'Epic Games : https://legal.epicgames.com/epicgames/fan-art-policy
- Questionnaire de contenu de Steam (classifications d'âge) : https://partner.steamgames.com/doc/gettingstarted/contentsurvey
