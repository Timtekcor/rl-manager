# Voix des commentateurs — sources et licences

Répliques générées à l'avance avec le synthétiseur neuronal libre **Piper** (licence MIT), puis réencodées en MP3 64 kb/s mono, volume harmonisé (-16 LUFS). Aucune voix n'est générée pendant le jeu : tout marche hors ligne.

| Voix | Rôle | Modèle | Données d'entraînement | Licence |
|---|---|---|---|---|
| Pierre | Commentateur | fr_FR-upmc-medium (locuteur « pierre ») | UPMC Pierre, https://github.com/marytts/upmc-pierre-data | CC BY-SA 4.0 |
| Siwis | Consultante | fr_FR-siwis-medium | SIWIS French Speech Synthesis Database, https://datashare.is.ed.ac.uk/handle/10283/2353 | CC BY 4.0 |

Les fichiers audio de ce dossier sont donc diffusés sous **CC BY-SA 4.0** (Pierre) et **CC BY 4.0** (Siwis), avec attribution aux jeux de données ci-dessus et à Piper (https://github.com/rhasspy/piper). Modèles récupérés depuis https://github.com/k2-fsa/sherpa-onnx/releases/tag/tts-models.

Les répliques ne citent aucun nom de joueur : les noms restent dans le commentaire écrit. Pour ajouter une réplique : générer `categorie-N.mp3` avec la même voix et augmenter le compteur de la catégorie dans `VOX.N` (`js/sons.js`).

| Fichier | Voix | Texte |
|---|---|---|
| kick-1.mp3 | Commentateur (Pierre) | Et c'est parti ! |
| kick-2.mp3 | Commentateur (Pierre) | Coup d'envoi, on y va ! |
| kick-3.mp3 | Commentateur (Pierre) | L'engagement est lancé ! |
| kick-4.mp3 | Commentateur (Pierre) | C'est parti pour cette manche ! |
| kick-5.mp3 | Commentateur (Pierre) | Les deux équipes s'élancent vers le ballon ! |
| goal-1.mp3 | Commentateur (Pierre) | But ! Et c'est au fond ! |
| goal-2.mp3 | Commentateur (Pierre) | Il marque ! Quel but ! |
| goal-3.mp3 | Commentateur (Pierre) | But ! Le gardien n'a rien pu faire ! |
| goal-4.mp3 | Commentateur (Pierre) | Ça rentre ! But ! |
| goal-5.mp3 | Commentateur (Pierre) | Et c'est le but ! Superbe action ! |
| goal-6.mp3 | Commentateur (Pierre) | But ! Les filets tremblent ! |
| goal-7.mp3 | Commentateur (Pierre) | Et ça fait mouche ! But ! |
| goal-8.mp3 | Commentateur (Pierre) | But ! Il ne s'est pas fait prier ! |
| wow-1.mp3 | Commentateur (Pierre) | Oh, quel but magnifique ! |
| wow-2.mp3 | Commentateur (Pierre) | Incroyable ! Un but de toute beauté ! |
| wow-3.mp3 | Commentateur (Pierre) | Mais c'est fou ! Quel geste technique ! |
| wow-4.mp3 | Commentateur (Pierre) | Spectaculaire ! Le public est debout ! |
| wow-5.mp3 | Commentateur (Pierre) | Quelle action aérienne, c'est somptueux ! |
| wow-6.mp3 | Commentateur (Pierre) | Mais qu'est-ce que c'est que ça ? Sublime ! |
| clutch-1.mp3 | Commentateur (Pierre) | À la dernière seconde ! C'est incroyable ! |
| clutch-2.mp3 | Commentateur (Pierre) | Au buzzer ! Quel scénario ! |
| clutch-3.mp3 | Commentateur (Pierre) | But en or ! C'est terminé, quelle fin de match ! |
| egal-1.mp3 | Commentateur (Pierre) | Et c'est l'égalisation ! |
| egal-2.mp3 | Commentateur (Pierre) | Tout est à refaire, égalité parfaite ! |
| egal-3.mp3 | Commentateur (Pierre) | Ils recollent au score ! |
| save-1.mp3 | Commentateur (Pierre) | Quel arrêt ! |
| save-2.mp3 | Commentateur (Pierre) | Énorme parade ! |
| save-3.mp3 | Commentateur (Pierre) | Le gardien dit non ! |
| save-4.mp3 | Commentateur (Pierre) | Sauvé sur la ligne ! |
| save-5.mp3 | Commentateur (Pierre) | Superbe intervention défensive ! |
| save-6.mp3 | Commentateur (Pierre) | Arrêt décisif, magnifique ! |
| miss-1.mp3 | Commentateur (Pierre) | Oh, c'est à côté ! |
| miss-2.mp3 | Commentateur (Pierre) | Le tir passe juste au-dessus ! |
| miss-3.mp3 | Commentateur (Pierre) | Pas cadré, dommage ! |
| demo-1.mp3 | Commentateur (Pierre) | Démolition ! |
| demo-2.mp3 | Commentateur (Pierre) | Boum ! Il l'a explosé ! |
| demo-3.mp3 | Commentateur (Pierre) | Énorme démolition ! |
| demo-4.mp3 | Commentateur (Pierre) | Il ne l'a pas raté ! Démolition ! |
| ctr-1.mp3 | Commentateur (Pierre) | Attention, contre-attaque ! |
| ctr-2.mp3 | Commentateur (Pierre) | Ça part très vite en contre ! |
| ctr-3.mp3 | Commentateur (Pierre) | Contre-attaque, ils sont en surnombre ! |
| danger-1.mp3 | Commentateur (Pierre) | Attention, danger devant le but ! |
| danger-2.mp3 | Commentateur (Pierre) | Ça chauffe devant la cage ! |
| danger-3.mp3 | Commentateur (Pierre) | Grosse occasion qui se présente ! |
| danger-4.mp3 | Commentateur (Pierre) | Ils arrivent dans la zone de tir ! |
| min1-1.mp3 | Commentateur (Pierre) | Plus qu'une minute à jouer ! |
| min1-2.mp3 | Commentateur (Pierre) | Dernière minute, tout peut encore arriver ! |
| s30-1.mp3 | Commentateur (Pierre) | Trente secondes ! Tout se joue maintenant ! |
| s30-2.mp3 | Commentateur (Pierre) | Plus que trente secondes au chrono ! |
| ot-1.mp3 | Commentateur (Pierre) | Égalité au buzzer ! On part en prolongation ! |
| ot-2.mp3 | Commentateur (Pierre) | Prolongation ! Le prochain but sera un but en or ! |
| end-1.mp3 | Commentateur (Pierre) | C'est terminé ! Fin de la manche ! |
| end-2.mp3 | Commentateur (Pierre) | Coup de sifflet final ! La manche est terminée ! |
| end-3.mp3 | Commentateur (Pierre) | Et c'est fini ! Quelle manche ! |
| ana-1.mp3 | Consultante (Siwis) | Très belle construction collective sur cette action. |
| ana-2.mp3 | Consultante (Siwis) | La défense n'a rien pu faire, c'était parfaitement exécuté. |
| ana-3.mp3 | Consultante (Siwis) | Ils ont exploité l'espace laissé derrière, c'est du très bon travail. |
| ana-4.mp3 | Consultante (Siwis) | Regardez la rotation, il y avait toujours un joueur en soutien. |
| ana-5.mp3 | Consultante (Siwis) | Quelle lecture du jeu, il avait tout anticipé. |
| ana-6.mp3 | Consultante (Siwis) | C'est la gestion du boost qui fait la différence ici. |
