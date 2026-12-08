# Les étapes de production de RL Manager

Écrit le 7 décembre 2026 à la demande de Tim. **À lire avant toute tâche, avec `docs/ORGANISATION.md`.**
`ORGANISATION.md` dit *où* se trouve chaque chose dans le code ; ce document dit *à quelle étape du projet on est*, donc *ce qu'on a le droit de faire maintenant*.

## En une minute

Un studio professionnel (AAA ou indépendant sérieux) fait un jeu en étapes, et ne passe à l'étape suivante que quand la précédente est validée (une « porte », *gate* en anglais).
RL Manager a fait l'inverse : en 4 jours, plus de 300 tickets et PR, on est passé directement de l'idée à la production, en ajoutant des fonctionnalités au fil des envies (mode Cartes en ligne, Base Camp, boutique, installations…). Le code est maintenant bien rangé et bien testé, mais **personne n'a écrit ce que doit contenir la version 1.0**, ni **pour qui**, ni **sur quelle plateforme**, ni **si on a le droit de la distribuer** (vrais noms des joueurs et équipes RLCS).

Décision de Tim (7 déc.) : **on revient à l'étape 1, la pré-production, et aucune nouvelle fonctionnalité n'est développée tant qu'elle n'est pas validée.** Les étapes suivantes s'ouvrent une par une. Le même jour, Tim a délégué la validation des portes à Claude, avec une règle : **aucun risque juridique**.

**Étape 1 · Pré-production : VALIDÉE le 7 déc. 2026** (livrables dans `docs/`, tableau plus bas).

**Étape 2 · Tranche verticale : VALIDÉE le 7 déc. 2026, version 0.2.0** (jeu mis en règle, suivi des bugs, protocole de test, version affichée).

**Passage sur Unity (décision de Tim, 7 déc. 2026)** : le plan est dans `docs/MIGRATION-UNITY.md` (validé par Claude sur délégation de Tim). La version navigateur devient la référence figée ; les dates des jalons ci-dessous sont remplacées par celles de ce plan.

**Étape en cours : 3 · Production 2, plan « triple A » (décision de Tim, 9 déc. 2026).** Tim juge le jeu « ennuyant, pauvre en fonctionnalités » et demande un jeu digne d'un grand studio, qui donne envie de jouer et devienne une référence du jeu de gestion. Il a délégué à Claude le choix des gels à lever. L'Alpha 0.5.0 du 9 déc. (validée par dérogation) est donc **rouverte** : le jeu repasse en production avec un périmètre agrandi (P11 à P27 de `docs/PERIMETRE-1.0.md`, en 4 lots A à D, dans l'ordre), et la sortie passe à **avril 2028**. Plan complet : ticket #415 (document « Kickdrive Manager · Plan triple A »).

Gels levés : « plus aucune nouvelle fonctionnalité depuis l'Alpha », « toute demande, même de Tim, devient une idée », « le jeu Unity doit donner les mêmes résultats que le navigateur » (Unity devient la référence ; les bornes du test de saison restent). Gels gardés : mode Cartes après la 1.0, version navigateur figée, règles juridiques, tickets/PR/tests. Rouvertes avant la Bêta : 5 testeurs extérieurs, vraie manette, Steam Deck ou PC modeste (les dérogations du 9 déc. ne valent plus pour la Bêta).

| Jalon | Contenu | Version | Date visée |
|---|---|---|---|
| Lot A · Le cœur qui raconte | P11 à P14 | 0.6.0 | 31 janv. 2027 |
| Lot B · Le match vécu | P15 à P17, début de P25 ; page Steam et bande-annonce ensuite | 0.7.0 | 31 mars 2027 |
| Lot C · La dynastie | P18 à P21 | 0.8.0 | 31 mai 2027 |
| Lot D · Le partage = Alpha (tout est là) | P22 à P24, P25 à P27 finis | 0.9.0 | 31 juil. 2027 |
| Bêta | Testeurs, bêta fermée, manette, Steam Deck, démo Steam Next Fest | 1.0.0-beta | oct. 2027 |
| Sortie | | 1.0.0 | avril 2028 |

Un lot n'ouvre que quand le précédent est jouable, testé (tests verts) et joué 1 heure par Tim et Charlo.

*Historique* : Alpha 0.5.0 (version Unity) atteinte le 9 déc. 2026 par dérogation de Tim, puis rouverte le même jour par le plan « triple A ».

**Point du 8 déc. 2026** : le code Unity des étapes U0 à U4 est sur `main`, mais aucune porte n'est encore validée. Pas de passage de jalon sans validation du précédent : l'état, les pilotes et l'ordre de travail sont dans `docs/MIGRATION-UNITY.md` (« État au 8 décembre 2026 ») et le ticket #367.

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

### Étape 1 · Pré-production (VALIDÉE le 7 déc. 2026)

| Livrable | Document | Statut | Ticket |
|---|---|---|---|
| 1. Décisions de concept : public cible, plateforme de sortie, modèle économique, piliers révisés (vrais noms ou monde fictif, 3D, place du mode Cartes) | `docs/CONCEPT.md` | ✓ validé | #304 |
| 2. GDD vivant dans le dépôt (`docs/GDD.md`) : règles de chaque système tels qu'ils sont, et ce qu'ils doivent devenir | `docs/GDD.md` | ✓ validé | #305 |
| 3. Périmètre de la 1.0 : liste fermée des fonctionnalités, ce qui est gardé, coupé ou reporté après la sortie | `docs/PERIMETRE-1.0.md` | ✓ validé | #306 |
| 4. Juridique : licences, marques, données personnelles, et ce qu'il faut changer avant de distribuer | `docs/JURIDIQUE.md`, `docs/CONFIDENTIALITE.md` | ✓ validé | #307 |
| 5. Bible artistique et sonore (`docs/DIRECTION-ARTISTIQUE.md`) | `docs/DIRECTION-ARTISTIQUE.md` | ✓ validé | #308 |
| 6. Plan de production : jalons Alpha, Bêta, 1.0 avec dates, numéros de version | `docs/PLAN-PRODUCTION.md` | ✓ validé | #309 |

### Étape 2 · Tranche verticale (VALIDÉE le 7 déc. 2026, version 0.2.0)

| Tâche | Ticket |
|---|---|
| ✓ Conformité juridique (P1) : monde inventé seul, livrées inventées, voitures renommées, mention « non affilié », accord avant le jeu en ligne, licences des polices | #313, #314 (PR #323) |
| ✓ Suivi des bugs : étiquettes `bug` et `idée` ; modèles de tickets « Bug » et « Idée » dans une PR à part (elle touche `.github/`, fusion par Tim) | #310 |
| ✓ Protocole de test avec des joueurs extérieurs (`docs/TESTS-JOUEURS.md`) ; la première session se fait pendant la production, avant 0.3.0 | #310 |
| ✓ Numéro de version affiché dans le jeu (`js/commun/version.js`), étiquette `v0.2.0` | #315 |

### Étape 3 · Production (EN COURS depuis le 7 déc. 2026)

Seulement les lignes P1 à P9 de `docs/PERIMETRE-1.0.md`, dans l'ordre du `docs/PLAN-PRODUCTION.md`. Les étapes 4 (Alpha, 0.5.0), 5 (Bêta, 0.9.0), 6 (Version finale) et 7 (Sortie, 1.0.0) ont leurs dates et leurs portes dans le plan.

## Gel des fonctionnalités (règle obligatoire)

Jusqu'à la version 0.2.0 (fin de l'étape 2, atteinte le 7 déc. 2026) :

**Autorisé**
- Corriger un bug (ouvrir un ticket `bug` d'abord).
- Tests, outils, performance, sécurité, rangement du code sans changement de jeu.
- Les livrables de l'étape en cours (documents, décisions, vérifications).
- Terminer une PR déjà ouverte avant le gel si elle ne fait que corriger ou finir l'existant (#302, #287).

**Interdit**
- Toute nouvelle fonctionnalité, nouvel écran, nouveau mode, nouveau système, nouveau contenu.
- Les « finitions » qui ajoutent quelque chose de nouveau.
- Une PR de nouvelle fonctionnalité déjà ouverte repasse en **brouillon** et attend que le périmètre la garde (par exemple Base Camp, #294).

Si quelqu'un (Tim compris) demande une nouvelle fonctionnalité pendant le gel : l'écrire dans un ticket avec l'étiquette `idée`, sans la développer. Les idées seront triées au moment du périmètre. Après 0.2.0, le gel est levé seulement pour les lignes du périmètre. Seul Tim (ou Claude sur sa délégation écrite du 7 déc.) change l'étape en cours ou le périmètre, par un commentaire sur la consigne #312 ou dans ce document.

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

- Quand une porte est validée, Tim (ou Claude à sa demande) change « Étape en cours » en haut de ce document, et le dit en commentaire de la consigne #312.
- Chaque ticket porte l'étiquette de son étape (`étape 1`, `étape 2`…). Un ticket sans étape ne se développe pas.
