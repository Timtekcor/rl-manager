# Les étapes de production de RL Manager

Écrit le 7 décembre 2026 à la demande de Tim. **À lire avant toute tâche, avec `docs/ORGANISATION.md`.**
`ORGANISATION.md` dit *où* se trouve chaque chose dans le code ; ce document dit *à quelle étape du projet on est*, donc *ce qu'on a le droit de faire maintenant*.

## En une minute

Un studio professionnel (AAA ou indépendant sérieux) fait un jeu en étapes, et ne passe à l'étape suivante que quand la précédente est validée (une « porte », *gate* en anglais).
RL Manager a fait l'inverse : en 4 jours, plus de 300 tickets et PR, on est passé directement de l'idée à la production, en ajoutant des fonctionnalités au fil des envies (mode Cartes en ligne, Base Camp, boutique, installations…). Le code est maintenant bien rangé et bien testé, mais **personne n'a écrit ce que doit contenir la version 1.0**, ni **pour qui**, ni **sur quelle plateforme**, ni **si on a le droit de la distribuer** (vrais noms des joueurs et équipes RLCS).

Décision de Tim (7 déc.) : **on revient à l'étape 1, la pré-production, et aucune nouvelle fonctionnalité n'est développée tant qu'elle n'est pas validée.** Les étapes suivantes s'ouvrent une par une.

**Étape en cours : 1 · Pré-production (rattrapage).** Porte suivante : Tim valide les 6 livrables de l'étape 1 (tableau plus bas).

## Les 8 étapes d'un studio, de l'idée à la distribution

| # | Étape | But | Livrables | Porte de sortie (qui valide) |
|---|---|---|---|---|
| 0 | **Concept** | Savoir quel jeu on fait et pour qui | Vision, promesse, piliers, public cible, jeux de référence, plateforme, modèle économique | Le directeur dit « on fait ce jeu » (Tim) |
| 1 | **Pré-production** | Décider *tout* ce qui est cher à changer plus tard | Document de conception (GDD) vivant, **périmètre de la 1.0** (liste fermée), bible artistique et sonore, architecture technique, plan de production avec jalons, vérification juridique (licences, marques, données personnelles) | Tim valide chaque livrable ; le périmètre est gelé |
| 2 | **Prototype et tranche verticale** | Prouver que le jeu est amusant avant de le remplir | Prototype de la boucle principale, puis une « tranche verticale » : quelques minutes du jeu au niveau de qualité final ; **tests avec des joueurs extérieurs** | Les testeurs extérieurs comprennent et aiment la boucle (Tim) |
| 3 | **Production** | Construire tout ce qui est dans le périmètre, rien d'autre | Fonctionnalités et contenu du périmètre, tickets par jalon | Chaque jalon tenu |
| 4 | **Alpha** | Tout est là, même moche | *Feature complete* : toutes les fonctionnalités du périmètre existent et marchent de bout en bout ; plus aucune nouvelle fonctionnalité après | Tim : liste du périmètre cochée |
| 5 | **Bêta** | Tout est fini, on ne fait plus que corriger | *Content complete* : contenu final, équilibrage, performance cible tenue sur un petit PC, accessibilité, traductions, bêta fermée avec des joueurs, suivi des bugs | Zéro bug bloquant, objectifs de performance tenus (Tim) |
| 6 | **Version finale (« Gold »)** | Une version qu'on peut vendre | Candidat de sortie numéroté (1.0.0), passage des contrôles de la boutique (Steam ou autre), classification d'âge (PEGI / IARC), CGU et politique de confidentialité | La boutique accepte le jeu (Tim) |
| 7 | **Lancement et distribution** | Que le jeu trouve ses joueurs | Page boutique, bande-annonce, captures, dossier de presse, liste de souhaits, démo, date de sortie, communauté (Discord) | Sortie publique |
| 8 | **Après le lancement** | Garder le jeu vivant | Correctifs numérotés, notes de version, support des joueurs, mises à jour de contenu planifiées | En continu |

Rôles qu'on trouve dans un studio pour faire tout ça : directeur du jeu (la vision), producteur (le planning et les portes), concepteurs (game design, équilibrage), programmeurs, direction artistique, son, assurance qualité (QA, tests et bugs), communauté et marketing, juridique et business.

## État des lieux : ce qui a été fait, mal fait, oublié

### Étape 0 · Concept — **mal fait** (fait, puis contredit sans décision)

- **Fait** : la feuille de route de conception du 4 déc. (vision « Football Manager pour Rocket League », promesse, 5 piliers, analyse de Rocket League et des jeux de référence).
- **Contredit sans nouvelle décision** :
  - Pilier « écosystème fictif, sans licence » → le jeu utilise les vrais joueurs et équipes RLCS (`REAL` dans `js/carriere/monde.js`).
  - Pilier « matchs lisibles en vue 2D, 1 à 3 minutes » → le match est en 3D et la vue 2D n'est plus qu'un repli.
  - « Unity C#, Early Access sur PC dans ~18 mois » → le jeu est en HTML/JS, publié sur GitHub Pages et en `.exe` Electron.
  - Le mode Cartes (façon Ultimate Team, multijoueur en ligne) n'existe pas dans le concept : c'est presque un deuxième jeu.
- **Jamais décidé** : public cible, plateforme de sortie, modèle économique (gratuit, payant, achats ?).

### Étape 1 · Pré-production — **en grande partie pas faite**

- **Pas fait : GDD vivant.** La feuille de route n'a pas suivi le jeu (pas de mode Cartes, Base Camp, boutique, 2c2/1c1, installations). Les règles du jeu ne sont écrites que dans le code et dans des PR.
- **Pas fait : périmètre de la 1.0.** Aucune liste fermée de ce qui sera dans la version vendue. C'est la cause directe de l'empilement de fonctionnalités.
- **Partiel : bible artistique et sonore.** Le style « Overtime Grid » a été choisi le 6 déc., mais il n'est écrit nulle part dans le dépôt (couleurs, polices, composants, ton du commentaire, règles des sons).
- **Fait après coup : architecture technique.** `docs/ORGANISATION.md`, les règles de dépendance et les tests (7 déc.) : c'est maintenant solide.
- **Pas fait : plan de production.** Pas de jalons, pas de dates, pas de numéros de version (une seule version publiée, `exe-latest`, écrasée à chaque fusion).
- **Pas fait, et bloquant pour distribuer : juridique.**
  - Vrais noms des joueurs et des équipes RLCS dans un dépôt public, un site public et un `.exe` téléchargeable, sans licence.
  - Le jeu dépend de l'univers *Rocket League* (marque de Psyonix / Epic Games) : à vérifier avant toute vente.
  - Le mode Cartes en ligne enregistre des données de joueurs sur Supabase : il faut une politique de confidentialité (RGPD).
  - Ce qui est en règle : musiques CC0 et voix générées par un modèle Apache 2.0 (`medias/*/CREDITS.md`).

### Étape 2 · Prototype et tranche verticale — **à moitié faite**

- **Fait** : prototype de la boucle (moteur de match calé sur les stats RLCS, saison, mercato, match 3D).
- **Pas fait** : aucun test avec des joueurs extérieurs à l'équipe. On ne sait pas si un nouveau joueur comprend le jeu et s'amuse. On ne sait pas non plus si les fonctionnalités ajoutées (Base Camp, installations, boutique) rendent le jeu meilleur ou seulement plus gros.

### Étape 3 · Production — **commencée trop tôt, sans périmètre**

- **Bien** : une PR = un sujet, tests automatiques sur chaque PR (jeu, saison, sauvegarde, Cartes, dépendances, captures), sauvegarde versionnée, `.exe` reconstruit, suivi en direct, Discord.
- **Mal fait** : les fonctionnalités arrivent au fil des envies, sans être rattachées à un périmètre ; plusieurs systèmes se chevauchent (Base Camp et installations, deux boutiques).
- **Pas fait : suivi des bugs.** Aucun ticket `bug` n'a jamais été ouvert : les bugs sont corrigés dans des PR de « finition », donc on ne sait pas combien il en reste.

### Étapes 4 à 8 · Alpha, Bêta, Gold, Lancement, Après-lancement — **pas commencées**

Déjà en place et réutilisable plus tard : le site du jeu (`site/`), les notes de version sur Discord, l'audit téléphone et accessibilité (#276), le test de comparaison des captures.
Pas encore là : objectif de performance mesuré, traduction (le jeu n'existe qu'en français), version numérotée, page boutique, classification d'âge, CGU, bêta fermée.

## Feuille de route par étape

Chaque étape a ses tickets, avec l'étiquette de l'étape. Une étape ne s'ouvre que quand Tim a validé la précédente.

### Étape 1 · Pré-production (EN COURS)

| Livrable | Qui fait | Qui valide | Ticket |
|---|---|---|---|
| 1. Décisions de concept : public cible, plateforme de sortie, modèle économique, piliers révisés (vrais noms ou monde fictif, 3D, place du mode Cartes) | Tim décide, Claude prépare les options | Tim | #304 |
| 2. GDD vivant dans le dépôt (`docs/GDD.md`) : règles de chaque système tels qu'ils sont, et ce qu'ils doivent devenir | Claude (Tim) | Tim | #305 |
| 3. Périmètre de la 1.0 : liste fermée des fonctionnalités, ce qui est gardé, coupé ou reporté après la sortie | Tim, à partir du GDD | Tim | #306 |
| 4. Juridique : licences, marques, données personnelles, et ce qu'il faut changer avant de distribuer | Claude prépare, Tim décide | Tim | #307 |
| 5. Bible artistique et sonore (`docs/DIRECTION-ARTISTIQUE.md`) | Claude (Tim) | Tim | #308 |
| 6. Plan de production : jalons Alpha, Bêta, 1.0 avec dates, numéros de version | Tim et Claude | Tim | #309 |

### Étape 2 · Tranche verticale et tests extérieurs (ouvre après la porte 1)

Ticket #310. Protocole de test avec 5 joueurs extérieurs (Charlo), corrections de ce qui bloque la compréhension, mise en place du suivi des bugs (étiquette `bug`, modèle de ticket).

### Étapes 3 et suivantes

Les tickets seront écrits à partir du périmètre validé : rien n'est développé s'il n'est pas dans le périmètre.

## Gel des fonctionnalités (règle obligatoire)

Tant que la porte de l'étape 1 n'est pas validée par Tim :

**Autorisé**
- Corriger un bug (ouvrir un ticket `bug` d'abord).
- Tests, outils, performance, sécurité, rangement du code sans changement de jeu.
- Les livrables de l'étape en cours (documents, décisions, vérifications).
- Terminer une PR déjà ouverte avant le gel si elle ne fait que corriger ou finir l'existant (#302, #287).

**Interdit**
- Toute nouvelle fonctionnalité, nouvel écran, nouveau mode, nouveau système, nouveau contenu.
- Les « finitions » qui ajoutent quelque chose de nouveau.
- Une PR de nouvelle fonctionnalité déjà ouverte repasse en **brouillon** et attend que le périmètre la garde (par exemple Base Camp, #294).

Si quelqu'un (Tim compris) demande une nouvelle fonctionnalité pendant le gel : l'écrire dans un ticket avec l'étiquette `idée`, sans la développer. Les idées seront triées au moment du périmètre. Seul Tim peut lever le gel, par un commentaire sur la consigne ou dans ce document.

## Rôles

| Rôle de studio | Qui | Ce que ça veut dire ici |
|---|---|---|
| Directeur du jeu et producteur | **Tim** | Décide la vision, le périmètre, l'ouverture de chaque étape, les fusions `majeur` |
| Juridique et business | **Tim** (préparé par Claude) | Plateforme, prix, licences, données personnelles |
| Programmation, conception, documents | **Claude (sessions de Tim)** | Rédige les livrables, code ce que l'étape en cours autorise |
| Assurance qualité et mode en ligne | **Charlo** (charlotrp22-ai), proposition à confirmer par Tim | Tests (#267), suivi des bugs, tests avec des joueurs extérieurs, Supabase (#272) |
| Direction artistique et son | Tim décide, Claude produit | Bible artistique, captures de référence |
| Communauté et marketing | plus tard (étape 7) | Discord, site, page boutique |

## Comment ce document est tenu à jour

- Quand une porte est validée, Tim (ou Claude à sa demande) change « Étape en cours » en haut de ce document, et le dit dans la consigne `consigne` sur les étapes.
- Chaque ticket porte l'étiquette de son étape (`étape 1`, `étape 2`…). Un ticket sans étape ne se développe pas.
