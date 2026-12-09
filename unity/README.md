# Kickdrive Manager · version Unity

Le jeu porté sur Unity selon `docs/MIGRATION-UNITY.md`. Depuis le 9 déc. 2026, la version Unity est la **référence** du jeu et peut évoluer (plan « triple A ») ; la version navigateur (dossiers `js/`, `css/`, `index.html` à la racine) est figée. Le garde-fou d'équilibrage est `SaisonBornesTests`.

## Déjà là (étape U0)

- `.gitignore` : les dossiers générés par Unity (`Library/`, `Temp/`, `Logs/`…) ne vont jamais dans le dépôt.
- `../.gitattributes` : modèles, textures, sons et polices de `unity/` passent par **Git LFS**.
- `Assets/Jeu/Langues/fr.json`, `en.json` : les 623 textes du jeu, exportés de `js/langues/` par `node outils/exporter-langues.js` (mêmes clés que `tx('clé')`).

## Tests du cœur (sans Unity)

- `Assets/Jeu/Coeur/` : assembly `Kickdrive.Coeur`, sans `UnityEngine`. Déjà là : le hasard du jeu (`Commun/Hasard.cs`) et `MathsJs.Exp`, qui donne les mêmes bits que `Math.exp` de JavaScript (un seul bit d'écart change un tirage, donc tout un match).
- `Tests/Reference/` : résultats de la version navigateur, écrits par `node outils/exporter-reference.js` (graines 11, 4242 et 987654 : 3 × 334 manches avec leurs équipes, scores et empreintes des événements ; plus le hasard et `Math.exp`). Porte de U1 : le moteur C# (`Coeur/Moteur/`) retrouve ces manches, testé par `MoteurTests`. Porte de U2 : `carriere-*.json` (monde de départ, graine après chaque semaine et état complet après 2 saisons sans gestion) ; la carrière C# (`Coeur/Carriere/`) les retrouve à l'identique et sa sauvegarde réécrit une partie du navigateur au caractère près, testé par `CarriereTests`.
- **Garde-fou d'équilibrage (9 déc. 2026)** : `SaisonBornesTests` est l'équivalent C# de `tests/test-saison.js` : 2 saisons sans gestion dans 12 mondes (graines fixes), bornes vérifiées sur la moyenne (budget fin/début, note moyenne du monde et sa dérive, buts par équipe et par manche et part des prolongations en 3c3/2c2/1c1, meilleure équipe d'Europe contre la dernière). Les bornes sont dans `BORNES` en haut du fichier et ne changent qu'avec l'accord de Tim ; une PR qui les fait échouer ajuste son code. Le test affiche un rapport par monde (`dotnet test Tests/Coeur.Tests --filter SaisonBornesTests --logger "console;verbosity=detailed"`).
- **Tests d'identité avec la référence navigateur** (`[Category("ReferenceNavigateur")]`) : `CarriereTests.MondeDeDepartIdentique` et `MoteurTests` (`DeuxSaisonsIdentiques` retiré par P11 #417 : le vestiaire change la simulation de la carrière). Depuis que le jeu Unity est la référence (9 déc. 2026), une PR de Production 2 qui change volontairement la simulation peut les retirer en le disant dans sa description. `CarriereTests.SauvegardeDuNavigateurRelue` reste toujours : les anciennes sauvegardes doivent se charger.
- Lancer depuis `unity/` : `dotnet test Tests/Coeur.Tests` (SDK .NET 8). La CI « Cœur Unity » le lance sur chaque PR qui touche `unity/`, `js/moteur/`, `js/carriere/`, `js/commun/` ou `outils/`, et vérifie que textes et références sont à jour.

## Créer le projet (Tim, une seule fois)

1. Installer **Git LFS** (`git lfs install`), **Unity Hub**, puis dans Unity Hub › Installs : **Unity 6.3 LTS** avec le module *Windows Build Support* (et *Linux Build Support* pour le Steam Deck, *Web Build Support* pour la démo).
2. Unity Hub › New project › modèle **Universal 3D** (URP), version 6.3 LTS, nom `KickdriveManager`, dans un dossier **hors du dépôt** (Unity refuse un dossier qui n'est pas vide).
3. Fermer Unity, puis copier dans `unity/` du dépôt les dossiers `Assets/`, `Packages/` et `ProjectSettings/` du projet créé (garder `unity/Assets/Jeu/` déjà présent).
4. Unity Hub › Add › Add project from disk › choisir `unity/` du dépôt.
5. Dans Unity : Edit › Project Settings › Player : *Company Name* et *Product Name* = `Kickdrive Manager`. Edit › Project Settings › Editor : *Asset Serialization* = **Force Text** (déjà le réglage par défaut, à vérifier).
6. Pousser `Assets/`, `Packages/`, `ProjectSettings/` sur une branche et ouvrir une PR : c'est la porte de U0 (« le projet s'ouvre chez Tim et chez Charlo »).

## Rangement prévu

| Dossier | Contenu |
|---|---|
| `Assets/Jeu/Coeur/` | Moteur de match et carrière en C# **sans** `UnityEngine` (assembly `Kickdrive.Coeur`), testé avec `dotnet test` |
| `Assets/Jeu/Ecrans/` | Menus en UI Toolkit (UXML, USS, contrôleurs) |
| `Assets/Jeu/Spectacle/` | Match 3D, caméras, sons |
| `Assets/Jeu/Langues/` | Textes FR et EN |
| `Assets/Tests/` | Tests Unity (EditMode, PlayMode) |
| `Tests/` | Tests du cœur hors Unity (`dotnet test`) |

## QA automatique : `-autopilote` (ticket #367)

Le `.exe` joue tout seul une saison entière par les vrais écrans, comme un joueur : souris, clavier et manette **virtuels** de l'Input System (clic du pointeur, Entrée / bouton A, flèches, Échap, Q/E, LB/RB, Start, B). Il visite chaque rubrique et ses sous-onglets, les réglages, regarde un match en 3D jusqu'au bout (vue de haut, caméra joueur, ×4), sauvegarde puis recharge la partie en semaine 11 (elle doit être identique au caractère près), et finit sur le bilan de saison (messages, compétition).

```
KickdriveManager.exe -screen-width 1600 -screen-height 900 -screen-fullscreen 0 -autopilote C:\chemin\sortie -langue fr
```

- Sortie : `journal-fr.txt` (écran, action, voie d'entrée, erreurs et exceptions du jeu, écarts de texte : clés brutes, `{valeurs}` non remplacées, textes coupés ou hors de l'écran) et une capture `.jpg` par écran.
- Code de sortie **0** si aucune erreur, **1** sinon. La partie est jouée dans `sortie\sauvegarde-<langue>` : la vraie sauvegarde du joueur n'est jamais touchée. Graine fixe 11 (`-graine n` pour une autre).
- Limite : les champs de texte reçoivent les caractères du système, pas de l'Input System ; l'outil fixe donc la valeur du nom au lieu de la taper.

Réglages : `-capture f.png -ecran reglages -onglet sauvegarde|affichage|credits|interface` (`interface` : l’onglet Affichage défilé jusqu’à la catégorie Interface, sous la ligne de flottaison en 720p).

Mesure des images/s (P8) : `-capture f.png -ecran match -onglet live -attente 30 -mesure 20`, plus `-force-device-index 1` pour un autre GPU et `-qualite bas|moyen|haut` pour un niveau de qualité (sans l'option : le choix des Réglages, sinon Bas sur un GPU faible et Haut ailleurs). Résultat dans `f.png.fps.txt` (moyenne, 1 % le plus lent, GPU).
