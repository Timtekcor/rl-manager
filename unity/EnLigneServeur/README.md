# Mode en ligne (branche de proposition, ticket #358)

**Pas dans le périmètre actuel** (`docs/ETAPES.md`, `docs/PERIMETRE-1.0.md`) : cette branche existe pour que Tim voie le mode en ligne branché sur le jeu Unity. Aucune PR tant que Tim n'a pas décidé sur #358. Elle n'ajoute que des fichiers nouveaux (`unity/Assets/EnLigne/`, `unity/EnLigneServeur/`) et ne modifie aucun fichier existant.

## Ce qui est branché sur le jeu

- La **fenêtre du match en direct** utilise directement le stade 3D du jeu (`Kickdrive.Spectacle.Stade3D` et `Lecture`) et sa vue de haut (`Kickdrive.Ecrans.Terrain2D`) : aucune copie. `MiseEnScene` fabrique des `Kickdrive.Coeur.Moteur.Evenement` (même forme que le moteur) à partir des actions du match en ligne.
- Mon équipe en bleu, mêmes placements que le moteur (`rotSpot`), mêmes images chez les deux joueurs ; choix 3D / vue de haut, caméras, consignes en direct, fil du match, « Finir la manche » (accord des deux joueurs).

## Dossiers

| Dossier | Contenu | Compilé |
|---|---|---|
| `Assets/EnLigne/Partage` | Règles communes jeu/serveur, sans Unity (journal de match, conversations, filtre, Elo, moteur simplifié) | toujours |
| `Assets/EnLigne/Spectacle` | `MiseEnScene`, `FenetreMatch` (stade 3D et vue de haut du jeu) | toujours |
| `Assets/EnLigne/Demo` | `ListeAmisDemo` : amis, bulles et défi **sans connexion** | toujours |
| `Assets/EnLigne/Jeu` | Steam, UGS (Friends, Vivox, Multiplayer, Cloud Code), onglet Liste d'amis | **seulement** si les paquets UGS et Steamworks.NET sont installés (`defineConstraints` KD_UGS, KD_STEAM) : sans eux, le jeu ne change pas |
| `Assets/EnLigne/Editeur` | Menu **Kickdrive › En ligne : scène de démo** (crée `Assets/EnLigne/EnLigneDemo.unity`) | éditeur |
| `EnLigneServeur/` | Module Cloud Code (C#) et tests (`dotnet test unity/EnLigneServeur/Tests`, 36 verts) | hors Unity |

## Essayer

1. Ouvrir `unity/` dans Unity 6000.3.30f1, lancer une fois **Kickdrive › Créer la scène du jeu** (matériaux du stade).
2. **Kickdrive › En ligne : scène de démo**, puis Play : cliquer sur Nova_12, écrire, puis « Défier ».

## Reste à faire si Tim valide

Remplacer `MoteurSimplifie` par le vrai moteur (`Kickdrive.Coeur`, déterministe) côté jeu et serveur ; passer les textes dans `Langues/` ; projet Unity Cloud et App ID Steam ; brancher l'onglet dans le menu du jeu.
