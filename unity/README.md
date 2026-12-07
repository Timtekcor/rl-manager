# Kickdrive Manager · version Unity

Le jeu porté sur Unity selon `docs/MIGRATION-UNITY.md`. La version navigateur (dossiers `js/`, `css/`, `index.html` à la racine) est la **référence figée** : la version Unity doit donner les mêmes résultats avec la même graine.

## Déjà là (étape U0)

- `.gitignore` : les dossiers générés par Unity (`Library/`, `Temp/`, `Logs/`…) ne vont jamais dans le dépôt.
- `../.gitattributes` : modèles, textures, sons et polices de `unity/` passent par **Git LFS**.
- `Assets/Jeu/Langues/fr.json`, `en.json` : les 623 textes du jeu, exportés de `js/langues/` par `node outils/exporter-langues.js` (mêmes clés que `tx('clé')`).

## Tests du cœur (sans Unity)

- `Assets/Jeu/Coeur/` : assembly `Kickdrive.Coeur`, sans `UnityEngine`. Déjà là : le hasard du jeu (`Commun/Hasard.cs`) et `MathsJs.Exp`, qui donne les mêmes bits que `Math.exp` de JavaScript (un seul bit d'écart change un tirage, donc tout un match).
- `Tests/Reference/` : résultats de la version navigateur, écrits par `node outils/exporter-reference.js` (graines 11, 4242 et 987654 : 3 × 334 manches avec leurs équipes, scores et empreintes des événements ; plus le hasard et `Math.exp`). Porte de U1 : le moteur C# (`Coeur/Moteur/`) retrouve ces manches, testé par `MoteurTests`. Porte de U2 : `carriere-*.json` (monde de départ, graine après chaque semaine et état complet après 2 saisons sans gestion) ; la carrière C# (`Coeur/Carriere/`) les retrouve à l'identique et sa sauvegarde réécrit une partie du navigateur au caractère près, testé par `CarriereTests`.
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
