# Voix des commentateurs — sources et licences

Répliques générées à l'avance avec des synthétiseurs neuronaux libres, puis réencodées en MP3 64 kb/s mono, volume harmonisé (-16 LUFS). Aucune voix n'est générée pendant le jeu : tout marche hors ligne.

| Voix | Rôle | Modèle | Données d'entraînement | Licence |
|---|---|---|---|---|
| Siwis | Commentatrice | Kokoro-82M v1.0, voix ff_siwis (Apache 2.0, https://github.com/hexgrad/kokoro) | SIWIS French Speech Synthesis Database, https://datashare.is.ed.ac.uk/handle/10283/2353 | CC BY 4.0 |
| Pierre | Consultant | Piper fr_FR-upmc-medium, locuteur « pierre » (Piper : MIT, https://github.com/rhasspy/piper) | UPMC Pierre, https://github.com/marytts/upmc-pierre-data | CC BY-SA 4.0 |

Les fichiers audio de ce dossier sont donc diffusés sous **CC BY 4.0** (Siwis) et **CC BY-SA 4.0** (Pierre), avec attribution aux jeux de données et aux modèles ci-dessus. Modèles récupérés depuis https://github.com/k2-fsa/sherpa-onnx/releases/tag/tts-models ; phonèmes français par espeak-ng.

Les répliques ne citent aucun nom de joueur : les noms restent dans le commentaire écrit. Pour ajouter une réplique : générer `categorie-N.mp3` avec la même voix et augmenter le compteur de la catégorie dans `VOX.N` (`js/sons.js`).

| Fichier | Voix | Texte |
|---|---|---|
| kick-1.mp3 | Commentatrice (Siwis, Kokoro) | Et c'est parti pour cette manche, les deux équipes foncent vers le ballon ! |
| kick-2.mp3 | Commentatrice (Siwis, Kokoro) | Coup d'envoi, on y va, et ça démarre fort ! |
| kick-3.mp3 | Commentatrice (Siwis, Kokoro) | L'engagement est lancé, voyons qui prend l'avantage. |
| kick-4.mp3 | Commentatrice (Siwis, Kokoro) | Allez, c'est parti, le ballon est en jeu ! |
| kick-5.mp3 | Commentatrice (Siwis, Kokoro) | Les voitures s'élancent, et la manche commence ! |
| goal-1.mp3 | Commentatrice (Siwis, Kokoro) | Et c'est le but ! Quelle frappe, le gardien n'a rien pu faire ! |
| goal-2.mp3 | Commentatrice (Siwis, Kokoro) | But ! Le ballon termine au fond des filets ! |
| goal-3.mp3 | Commentatrice (Siwis, Kokoro) | Et ça rentre ! Superbe action, c'est le but ! |
| goal-4.mp3 | Commentatrice (Siwis, Kokoro) | But ! Il ne s'est pas fait prier, c'est au fond ! |
| goal-5.mp3 | Commentatrice (Siwis, Kokoro) | Et c'est au fond ! Une finition parfaite, but ! |
| goal-6.mp3 | Commentatrice (Siwis, Kokoro) | Ça fait mouche ! Le but est validé, quelle action ! |
| goal-7.mp3 | Commentatrice (Siwis, Kokoro) | But ! Ils font trembler les filets, le public exulte ! |
| goal-8.mp3 | Commentatrice (Siwis, Kokoro) | Et voilà le but ! Une action menée de main de maître. |
| wow-1.mp3 | Commentatrice (Siwis, Kokoro) | Oh, mais quel but magnifique ! C'est d'une beauté incroyable ! |
| wow-2.mp3 | Commentatrice (Siwis, Kokoro) | Incroyable ! Un geste technique de toute beauté, c'est au fond ! |
| wow-3.mp3 | Commentatrice (Siwis, Kokoro) | Mais c'est fou ! Qu'est-ce qu'il vient de faire là ? Sublime ! |
| wow-4.mp3 | Commentatrice (Siwis, Kokoro) | Spectaculaire ! Le public est debout, quel but aérien ! |
| wow-5.mp3 | Commentatrice (Siwis, Kokoro) | Quelle merveille ! On va revoir ce but pendant longtemps ! |
| wow-6.mp3 | Commentatrice (Siwis, Kokoro) | Oh, la folie ! Une action aérienne absolument somptueuse ! |
| clutch-1.mp3 | Commentatrice (Siwis, Kokoro) | À la toute dernière seconde ! C'est incroyable, quel scénario ! |
| clutch-2.mp3 | Commentatrice (Siwis, Kokoro) | Au buzzer ! Mais quelle fin de match, c'est complètement fou ! |
| clutch-3.mp3 | Commentatrice (Siwis, Kokoro) | But en or ! C'est terminé, et quelle délivrance ! |
| egal-1.mp3 | Commentatrice (Siwis, Kokoro) | Et c'est l'égalisation, tout est à refaire ! |
| egal-2.mp3 | Commentatrice (Siwis, Kokoro) | Ils recollent au score, égalité parfaite ! |
| egal-3.mp3 | Commentatrice (Siwis, Kokoro) | Égalisation ! Le match est complètement relancé. |
| save-1.mp3 | Commentatrice (Siwis, Kokoro) | Oh, l'arrêt énorme ! Il sort le ballon du bout du capot ! |
| save-2.mp3 | Commentatrice (Siwis, Kokoro) | Quelle parade ! Le gardien dit non ! |
| save-3.mp3 | Commentatrice (Siwis, Kokoro) | Sauvé sur la ligne ! C'était chaud, très chaud ! |
| save-4.mp3 | Commentatrice (Siwis, Kokoro) | Superbe intervention, il a tout lu, magnifique arrêt ! |
| save-5.mp3 | Commentatrice (Siwis, Kokoro) | Arrêt décisif ! Il garde son équipe dans le match. |
| save-6.mp3 | Commentatrice (Siwis, Kokoro) | Quel réflexe ! Le ballon ne passera pas ! |
| miss-1.mp3 | Commentatrice (Siwis, Kokoro) | Oh, c'est à côté, de très peu ! |
| miss-2.mp3 | Commentatrice (Siwis, Kokoro) | Le tir passe juste au-dessus, quel dommage ! |
| miss-3.mp3 | Commentatrice (Siwis, Kokoro) | Pas cadré, il avait pourtant de l'espace. |
| demo-1.mp3 | Commentatrice (Siwis, Kokoro) | Démolition ! Il l'a littéralement pulvérisé ! |
| demo-2.mp3 | Commentatrice (Siwis, Kokoro) | Boum ! Énorme démolition, il ne l'a pas raté ! |
| demo-3.mp3 | Commentatrice (Siwis, Kokoro) | Oh, la démo ! Il roule sur son adversaire ! |
| demo-4.mp3 | Commentatrice (Siwis, Kokoro) | Démolition ! Son équipe va jouer en infériorité quelques secondes. |
| ctr-1.mp3 | Commentatrice (Siwis, Kokoro) | Attention, contre-attaque, et ils sont en surnombre ! |
| ctr-2.mp3 | Commentatrice (Siwis, Kokoro) | Ça part très vite en contre, la défense est prise de vitesse ! |
| ctr-3.mp3 | Commentatrice (Siwis, Kokoro) | Contre-attaque éclair, attention danger ! |
| danger-1.mp3 | Commentatrice (Siwis, Kokoro) | Attention, ça chauffe devant le but ! |
| danger-2.mp3 | Commentatrice (Siwis, Kokoro) | Grosse occasion qui se présente, attention ! |
| danger-3.mp3 | Commentatrice (Siwis, Kokoro) | Ils arrivent dans la zone de tir, la défense recule ! |
| danger-4.mp3 | Commentatrice (Siwis, Kokoro) | Danger devant la cage, il faut dégager ! |
| min1-1.mp3 | Commentatrice (Siwis, Kokoro) | Plus qu'une minute à jouer, tout peut encore arriver ! |
| min1-2.mp3 | Commentatrice (Siwis, Kokoro) | Dernière minute, et rien n'est encore joué ! |
| s30-1.mp3 | Commentatrice (Siwis, Kokoro) | Trente secondes ! Tout se joue maintenant ! |
| s30-2.mp3 | Commentatrice (Siwis, Kokoro) | Plus que trente secondes au chrono, la tension est énorme ! |
| ot-1.mp3 | Commentatrice (Siwis, Kokoro) | Égalité au buzzer ! On part en prolongation, le prochain but sera décisif ! |
| ot-2.mp3 | Commentatrice (Siwis, Kokoro) | Prolongation ! Le prochain but est un but en or ! |
| end-1.mp3 | Commentatrice (Siwis, Kokoro) | Et c'est terminé ! Fin de la manche, quel spectacle ! |
| end-2.mp3 | Commentatrice (Siwis, Kokoro) | Coup de sifflet final, la manche est terminée ! |
| end-3.mp3 | Commentatrice (Siwis, Kokoro) | C'est fini ! Une manche intense jusqu'au bout. |
| ana-1.mp3 | Consultant (Pierre, Piper) | Très belle construction collective sur cette action, tout le monde a participé. |
| ana-2.mp3 | Consultant (Pierre, Piper) | La défense n'a rien pu faire, c'était parfaitement exécuté. |
| ana-3.mp3 | Consultant (Pierre, Piper) | Ils ont exploité l'espace laissé derrière, c'est du très bon travail. |
| ana-4.mp3 | Consultant (Pierre, Piper) | Regardez la rotation, il y avait toujours un joueur en soutien. |
| ana-5.mp3 | Consultant (Pierre, Piper) | Quelle lecture du jeu, il avait tout anticipé. |
| ana-6.mp3 | Consultant (Pierre, Piper) | C'est la gestion du boost qui fait la différence sur cette action. |
