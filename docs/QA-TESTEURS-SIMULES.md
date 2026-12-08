# 5 testeurs simulés de la carrière Unity (8 déc. 2026, ticket #375)

Demande de Tim : faire jouer la carrière par 5 profils de testeurs simulés avant la vraie session (#324). **Ce n'est pas un test joueur** : un programme ne dit pas si le jeu est amusant ni s'il donne envie de rejouer. Ces résultats ne valident pas la porte U2 (0.3.0) ; le retour sur le plaisir vient de Tim et Charlo, puis des 5 vrais testeurs.

## L'outil

`KickdriveManager.exe -screen-width 1600 -screen-height 900 -screen-fullscreen 0 -autopilote <dossier> -testeur <profil> [-langue en]`
(`unity/Assets/Jeu/Ecrans/Autopilote.Testeurs.cs`). Chaque profil n'utilise que ses appareils et joue une saison entière ; il écrit `constats-<profil>.txt` (blocages, bugs, écrans confus, mesures), un journal et des captures. **Laisser la fenêtre du jeu au premier plan** : sinon UI Toolkit ignore les clics virtuels (l'outil le note « à vérifier »).

| Profil | Joue avec | Comportement |
|---|---|---|
| `debutant` | souris | suit toujours le bouton principal, ne lit pas les menus |
| `fanrl` | souris | règle la tactique, regarde 3 séries, essaie toutes les caméras et vitesses |
| `manette` | manette seule | atteint chaque bouton **avec la croix**, sans focus donné à la main ; RB/LB, Start, B |
| `gestion` | souris | ouvre chaque rubrique deux fois et clique sur tout ce qui ne fait pas avancer le temps |
| `anglophone` | clavier seul, jeu en anglais | flèches, Entrée, E/Q, Échap ; relève les textes restés en français |

## Résultats (build du 8 déc., graine 11, PC de Tim)

| Profil | Saison finie | Durée | Erreurs du jeu | Blocages | Points relevés |
|---|---|---|---|---|---|
| débutant | oui | 4 min | 0 | 0 | 1er match en **3 actions** depuis le Bureau ; 22 messages sur 36 jamais ouverts |
| fan de RL | oui | 7 min 30 | 0 (1 clic perdu pendant l'animation de la création) | 0 | 4 caméras et 3 vitesses marchent ; raisons de la défaite après chaque manche |
| manette | oui | 3 min 15 | 0 | **7** | création et 3 rubriques inatteignables à la croix (#385) ; Classement à 24 appuis |
| gestion | oui | 7 min 20 | 0 | 0 | aucun bouton mort confirmé (voir plus bas) |
| anglophone | oui | 3 min 10 | 0 | **8** | mêmes blocages qu'à la manette ; textes du cœur en français (#370) |

### Corrigé dans la PR #376 (ticket #385)

- **Création de carrière** : à la manette ou aux flèches, le focus finissait dans le champ du nom et n'en sortait plus. Le bouton suivant prend maintenant le focus à l'arrivée, et « bas » dans un champ mène au bouton suivant.
- **Recrutement et Messages** : la page prenait le focus pour que haut/bas changent la ligne, mais rien ne menait aux boutons. Maintenant haut/bas (flèches **ou croix**) changent la ligne, gauche/droite entrent dans les boutons (`NavManette.cs`).
- **Garage** : même correctif (après la fusion de #379 et #383).

### Deuxième passe (à jour de main, 8 déc. 18 h, arrêtée avant la fin pour libérer le PC de Tim)

Compilation sans erreur. **manette, anglophone et débutant : saison complète, code de sortie 0, 0 erreur du jeu** ; la saison se joue entièrement à la manette (73 actions, 0 souris). La création de carrière, le Garage (vue fiches), le Recrutement et les Messages sont maintenant utilisables sans souris. Restent 3 sous-onglets où le focus ne va pas (ticket #385, toujours ouvert) : **Garage › Liste** (nouvelle vue de #383), **Recrutement › Suivis** et **Compétition › Classement**. Le nom du manager ne peut pas se taper à la manette (pas de clavier à l'écran) : pas bloquant, « Manager » par défaut. Les profils gestion et fan de RL et l'autopilote d'origine n'ont pas été relancés jusqu'au bout.

### Les 3 sous-onglets restants (PR suivante, #385)

Gauche/droite sur un sous-onglet passent au voisin du même sélecteur (`NavManette.Segments`, branché par `Regie.Entete` sur chaque rubrique) ; depuis la page du Garage ou du Recrutement, gauche/droite mènent au sous-onglet actif ; la Compétition et la vue Liste du Garage s'ouvrent avec le focus sur le sous-onglet actif.

### Déjà en tickets, portés par un autre fil

- #370 : textes écrits par le cœur restés en français dans le jeu en anglais (objectifs du propriétaire, messages, conseils, rôles et attributs).
- #369 : sigles d'écusson trop larges, « Ancre défensive · 20 ans » coupé au Garage.

### Non retenu (limite de l'outil)

- Les « clics sans effet visible » du profil gestion (32) : une partie visait des onglets déjà actifs ; pour les autres (rôles de la Tactique, Embaucher, Négocier, Intensif), le code change bien l'état ou affiche une bulle. L'outil saute maintenant les choix déjà actifs ; à revoir sur la prochaine passe.
- « Nom du manager vide » à la manette : pas bloquant, le jeu met « Manager » par défaut.

### À observer pendant la vraie session (#324)

- Le débutant n'a jamais ouvert les Messages (seule la pastille de l'onglet y pousse) : les vrais testeurs lisent-ils les messages du propriétaire ?
- Le Classement de Compétition demande beaucoup d'appuis à la manette.
