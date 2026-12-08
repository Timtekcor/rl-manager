# Plan de production de RL Manager (livrable 6 de la pré-production, ticket #309)

Validé le 7 décembre 2026 par Claude, sur délégation de Tim. Les dates sont des objectifs : si un jalon glisse, on retire du périmètre plutôt que de repousser la sortie, et Tim tranche.

## Jalons

> **Mis à jour le 7 déc. 2026 (passage sur Unity)** : les dates de ce tableau sont remplacées par celles de `docs/MIGRATION-UNITY.md` : 0.3.0 le 14 févr. 2027 (cœur en C#), 0.4.0 le 11 avr. (écrans), Alpha 0.5.0 le 30 mai, Bêta 0.9.0 le 31 juil., 1.0.0-rc le 15 sept., **sortie 1.0.0 en octobre 2027**. Les portes de sortie restent celles du tableau.

| Jalon | Version | Date visée | Porte de sortie |
|---|---|---|---|
| Fin de la pré-production | **0.1.0** | 7 déc. 2026 | Les 6 livrables de l'étape 1 sont validés (`docs/ETAPES.md`) |
| Tranche verticale | **0.2.0** | 14 déc. 2026 | Conformité juridique (P1) fusionnée ; suivi des bugs en place ; protocole de test écrit (`docs/TESTS-JOUEURS.md`) ; version affichée dans le jeu. **Ouvre la production** |
| Production 1 | 0.3.0 | 31 janv. 2027 | P3, P5, P6, P7 et P9 fusionnés ; **première session avec 5 testeurs extérieurs** faite et ses problèmes en tickets |
| **Alpha** (tout est là) | **0.5.0** | 28 févr. 2027 | Toutes les lignes « À faire » de `docs/PERIMETRE-1.0.md` existent et marchent de bout en bout (P2 : fichiers de langue en place, anglais commencé ; P4 fusionné) ; plus aucune nouvelle fonctionnalité ensuite. Page Steam « bientôt disponible » : **reportée par Tim le 8 déc. 2026** (le jeu n'est pas encore sortable), plus une condition de l'Alpha ; nom commercial vérifié sur TMview (J4) le 8 déc. |
| **Bêta** (tout est fini) | **0.9.0** | 30 avr. 2027 | Anglais complet ; objectif de performance tenu (P8) ; bêta fermée sur Steam ; zéro bug bloquant ouvert |
| **Version finale** | **1.0.0-rc** | 15 juin 2027 | Contrôle de la build par Steam, questionnaire de contenu et classifications d'âge, page boutique complète, bande-annonce, dossier de presse |
| **Sortie** | **1.0.0** | Juillet 2027, avant le Mondial de l'été | Date annoncée au moins un mois avant ; démo gratuite dans le navigateur à jour |
| Après la sortie | 1.0.x, 1.1.0 | Dès la sortie | Correctifs chaque semaine le premier mois ; mode Cartes en mise à jour gratuite (1.1.0 visée) |

## Numéros de version

- Format `MAJEUR.MINEUR.CORRECTIF` (versionnage sémantique). Tant que le jeu n'est pas sorti, `0.x`.
- **MINEUR** monte à chaque jalon ; **CORRECTIF** à chaque série de corrections publiées entre deux jalons.
- La version est écrite à un seul endroit : `js/commun/version.js` (`VERSION`), affichée sur l'accueil et dans le `.exe`.
- Chaque jalon = une étiquette Git `v0.x.0` et une version GitHub avec ses notes (reprises des notes de version Discord).
- La version `exe-latest`, reconstruite à chaque fusion, reste la **version de développement** (ce que voient Tim, Charlo et les testeurs). Les joueurs extérieurs reçoivent les versions numérotées.

## Comment on travaille pendant la production

- Chaque ticket porte l'étiquette de son étape (`production` à partir de 0.2.0) et la ligne du périmètre qu'il sert (P1 à P9). Sans ligne du périmètre, pas de développement : ticket `idée`.
- Une PR = un sujet, tests verts, captures si l'apparence change (règles de `CLAUDE.md`).
- Chaque bug a un ticket `bug` (modèle de ticket sur GitHub). On compte les bugs ouverts à chaque jalon.
- Toutes les deux semaines : un point de jalon dans la consigne des étapes (ce qui est fait, ce qui glisse, ce qu'on coupe).

## Budget et coûts connus

- Steam Direct : un droit d'entrée par jeu (100 $ au moment de l'écriture, à vérifier sur Steamworks avant de payer).
- Supabase : offre gratuite tant que le mode Cartes en ligne reste petit.
- Signature de l'exécutable Windows : à prévoir avant la bêta publique (sinon alerte SmartScreen).
- Avis d'un juriste sur le nom commercial : avant la page Steam.
