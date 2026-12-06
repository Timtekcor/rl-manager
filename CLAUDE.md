# Règles pour Claude dans ce dépôt

RL Manager est un jeu de gestion d'équipe esport dans le navigateur. Tout le jeu est dans `index.html` (HTML, CSS et JavaScript, sans build).

## Qui décide

- **Tim (@Timtekcor)** est le dev principal et le directeur du projet. Il valide toute fusion sur `main`.
- Les autres contributeurs sont devs secondaires : ils proposent, Tim décide.

## Règles obligatoires

1. Ne jamais pousser sur `main`. Toujours créer une branche (`feature/...`, `fix/...`) puis ouvrir une pull request vers `main`.
2. Ne jamais fusionner une pull request, ni forcer un push, ni supprimer une branche qui n'est pas la tienne.
3. Avant un changement majeur (moteur de match, économie, refonte de l'interface, réorganisation des fichiers), décrire le plan dans la pull request ou demander d'abord à Tim.
4. Garder les changements petits : une pull request = un sujet.
5. Mettre la branche à jour depuis `main` avant de commencer et avant d'ouvrir la pull request.

## Avant d'ouvrir une pull request

- Ouvrir `index.html` dans un navigateur, lancer un match, et vérifier qu'il n'y a aucune erreur dans la console.
- Joindre une capture d'écran si l'apparence change.
- Expliquer en français : ce qui change, pourquoi, et comment le tester.
