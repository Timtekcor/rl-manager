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
| J4 | **Nom du jeu : « Kickdrive Manager »** (ancien nom de travail « RL Manager ») | « RL » est l'abréviation courante de Rocket League : risque de confusion avec une marque, bloquant pour une boutique | ✓ **Choisi par Tim le 7 déc. 2026** parmi trois noms inventés. « Cars Manager » écarté (marque CARS de Disney, vivante en classe 9, jeux vidéo : USPTO 78977546, 78979236) ; « Aerogoal » écarté (proche d'AIRGOAL et AEROBALL). Première recherche web : aucun jeu ni marque « Kickdrive ». Nom écrit à un seul endroit (`NOM_JEU`, `NOM_COURT`, `NOM_LOGO` dans `js/commun/version.js`). **Recherche d'antériorité sur TMview faite par Tim le 8 déc. 2026** (classes 9 et 41). Reste : dépôt de la marque si Tim le souhaite. Le nom du dépôt GitHub et du .exe changera après cette vérification | Étape 7 |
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
| J16 | **Éditeur de monde et Steam Workshop** (P24, #430) | Contenus créés par les joueurs : vrais noms, logos ou couleurs de clubs et de joueurs ajoutés par des joueurs, droits d'auteur, modération | Le jeu ne livre aucun pack ; packs en fichier local seulement ; **Workshop fermé tant que Tim n'a pas l'avis juridique** (section « Workshop et contenus des joueurs ») | Décision de Tim |
| J17 | **Matières et HDRI du stade 3D, version Unity** (`unity/Assets/Jeu/Textures/CC0/`, passe 4) | Fichiers de tiers (Poly Haven, ambientCG) | En règle : neuf fichiers sources sous licence **CC0 1.0** (domaine public, usage commercial libre), sans logo ni marque ; crédités par courtoisie dans `unity/Assets/Jeu/Resources/Licences/CC0-Textures.txt` (nom, auteurs, adresse, licence), affiché dans Réglages › Crédits. Préparation rejouable : `outils/textures/preparer.py` | ✓ Fait |

## Workshop et contenus des joueurs (P24, #430)

L'éditeur de monde permet au joueur de créer des clubs, des joueurs et des livrées (un « pack de monde », fichier JSON), de l'enregistrer, de l'exporter et d'importer le pack de quelqu'un d'autre. C'est le modèle des éditeurs de base de données des jeux de gestion sportive : c'est aussi là que les joueurs ajoutent des vrais noms. Ce qui suit n'est pas un avis d'avocat ; il prépare la question à poser.

### Risques

1. **Vrais noms, pseudos, logos, sigles et couleurs ajoutés par des joueurs** : un pack qui recrée de vrais clubs ou joueurs d'e-sport touche au droit au nom et à l'image des personnes (parfois mineures) et aux marques des clubs et de leurs sponsors. Tant que le pack reste sur l'ordinateur du joueur, c'est son usage privé ; dès qu'il est partagé, il y a diffusion.
2. **Responsabilité de l'éditeur du jeu** : si le jeu héberge, met en avant, classe ou télécharge lui-même ces packs (Workshop intégré, sélection « packs populaires »), le studio participe à leur diffusion. Il doit pouvoir retirer vite un contenu signalé (régime des hébergeurs ; en Europe, le règlement sur les services numériques impose un mécanisme de signalement et de retrait pour un service d'hébergement).
3. **Droits d'auteur** : un pack peut copier la base de données d'un autre jeu ou d'un site de statistiques (droit des bases de données), ou des textes de tiers (descriptions). Un pack d'un joueur appartient à son auteur : le partager sur le Workshop suppose une licence donnée par l'auteur (les conditions de Steam la prévoient pour Valve ; il faut une licence pour nous aussi).
4. **Modération** : noms injurieux, haineux, à caractère sexuel ou visant une personne ; les contrôles du jeu (caractères, longueurs) ne jugent pas le sens.
5. **Conditions de Steam** : le Workshop est régi par l'accord d'abonné Steam et les conditions du Workshop (contenu de l'auteur, licence à Valve, retrait sur réclamation, mention dans la page du jeu). Intégrer Steamworks est aussi un envoi de données en ligne (règle permanente n° 4) et demande l'accord du joueur.
6. **Marques d'Epic Games et de Psyonix** : un pack peut contenir leurs noms ; même règle que pour les clubs réels.

### Mesures déjà en place (P24)

- Le jeu **ne livre aucun pack** et aucun vrai nom : le monde d'origine reste entièrement inventé ; il n'y a pas de liste de vrais noms dans le jeu (pas même pour les bloquer, ce qui reviendrait à les livrer).
- Packs en **fichier local** seulement (dossier `Packs` des sauvegardes) ; rien n'est envoyé en ligne ; aucun pack n'est mis en avant ni téléchargé par le jeu.
- **Avertissement à l'import** d'un pack reçu : son contenu vient de son auteur, ne pas importer de pack qui reprend des noms, pseudos, logos, sigles ou couleurs de vrais clubs, joueurs, sponsors ou compétitions ; le pack reste sur l'ordinateur.
- **Règles de contenu techniques** : validation stricte (longueurs, caractères sans balise ni caractère de contrôle, bornes, doublons) ; le champ auteur rappelle de ne pas mettre son vrai nom.
- **Pas d'image** dans un pack (pas de logo importé) : les écussons sont dessinés par le jeu à partir de deux couleurs et d'un sigle.
- Bouton « Partager sur le Workshop » **désactivé**, avec la mention « après avis juridique » ; **Steamworks n'est pas intégré**.

### Mesures prévues si le Workshop ouvre

- Règles de contenu publiées (page du jeu et écran de partage) : pas de vrais noms, pseudos, logos, sigles ou couleurs reconnaissables de personnes, clubs, sponsors, compétitions ; pas de contenu injurieux ; l'auteur garantit avoir les droits.
- Case à cocher avant chaque partage (l'auteur accepte les règles et la licence) ; accord du joueur avant toute connexion en ligne.
- Bouton « Signaler » sur chaque pack, retrait rapide, adresse de contact pour les titulaires de droits.
- Aucune mise en avant par le studio de packs de vrais clubs (pas de sélection officielle, pas de tri « vrais clubs »).
- Mise à jour de `docs/CONFIDENTIALITE.md` et des crédits.

### Décision

**Restant à Tim** : ouvrir ou non le Workshop, après l'avis d'un juriste sur les points 1 à 5 (responsabilité d'hébergeur, licence des auteurs, procédure de retrait, conditions de Steam). Tant que ce n'est pas fait, le partage se fait par fichier, sous la responsabilité de l'auteur.

## Règles permanentes pour toutes les PR

1. Aucun nom, pseudo, photo, logo, sigle ou couleur reconnaissable d'une personne, d'un club, d'un sponsor ou d'une compétition réels.
2. Aucune marque d'Epic Games ou de Psyonix dans le jeu, le site ou les fichiers livrés, sauf la mention « non affilié ».
3. Aucun achat en argent réel, aucun pack payant.
4. Aucune donnée envoyée en ligne sans accord explicite du joueur.
5. Tout fichier d'un tiers (police, son, image, bibliothèque) arrive avec sa licence et une ligne dans les crédits.

## Sources

- Politique de contenus de fans d'Epic Games : https://legal.epicgames.com/epicgames/fan-art-policy
- Questionnaire de contenu de Steam (classifications d'âge) : https://partner.steamgames.com/doc/gettingstarted/contentsurvey
