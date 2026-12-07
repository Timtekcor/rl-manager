# Voix des commentateurs — sources et licences

Répliques générées à l'avance avec le modèle neuronal libre **Kokoro-82M v1.0** (licence Apache 2.0, https://github.com/hexgrad/kokoro), puis réencodées en MP3 64 kb/s mono, volume harmonisé (-16 LUFS). Aucune voix n'est générée pendant le jeu : tout marche hors ligne. Phonèmes français par espeak-ng ; modèle récupéré depuis https://github.com/k2-fsa/sherpa-onnx/releases/tag/tts-models.

| Voix | Rôle | Réglage |
|---|---|---|
| Commentateur | Buts, arrêts, démos, engagements, fin de manche… | mélange des voix Kokoro im_nicola (75 %) et ff_siwis (25 %) |
| Consultant | Analyse après un but | mélange des voix Kokoro am_onyx (50 à 75 %) et ff_siwis |

La voix ff_siwis vient de la SIWIS French Speech Synthesis Database (CC BY 4.0, https://datashare.is.ed.ac.uk/handle/10283/2353). Ces voix sont synthétiques : elles ne représentent aucune personne réelle.

Pour chaque phrase, plusieurs prises ont été générées et la plus intelligible a été gardée (vérification par reconnaissance vocale Whisper).

Les répliques ne citent aucun nom de joueur : les noms restent dans le commentaire écrit. Pour ajouter une réplique : générer `categorie-N.mp3` avec la même voix et augmenter le compteur de la catégorie dans `VOX.N` (`js/sons.js`).

| Fichier | Voix | Texte |
|---|---|---|
| kick-1.mp3 | Commentateur | Et c'est parti pour cette manche, les deux équipes foncent vers le ballon ! |
| kick-2.mp3 | Commentateur | Coup d'envoi, on y va, et ça démarre fort ! |
| kick-3.mp3 | Commentateur | L'engagement est lancé, voyons qui prend l'avantage. |
| kick-4.mp3 | Commentateur | Allez, c'est parti, le ballon est en jeu ! |
| kick-5.mp3 | Commentateur | Les voitures s'élancent, et la manche commence ! |
| goal-1.mp3 | Commentateur | Et c'est le but ! Quelle frappe, le gardien n'a rien pu faire ! |
| goal-2.mp3 | Commentateur | But ! Le ballon termine au fond des filets ! |
| goal-3.mp3 | Commentateur | Et ça rentre ! Superbe action, c'est le but ! |
| goal-4.mp3 | Commentateur | But ! Il ne s'est pas fait prier, c'est au fond ! |
| goal-5.mp3 | Commentateur | Et c'est au fond ! Une finition parfaite, but ! |
| goal-6.mp3 | Commentateur | Ça fait mouche ! Le but est validé, quelle action ! |
| goal-7.mp3 | Commentateur | But ! Ils font trembler les filets, le public exulte ! |
| goal-8.mp3 | Commentateur | Et voilà le but ! Une action menée de main de maître. |
| wow-1.mp3 | Commentateur | Oh, mais quel but magnifique ! C'est d'une beauté incroyable ! |
| wow-2.mp3 | Commentateur | Incroyable ! Un geste technique de toute beauté, c'est au fond ! |
| wow-3.mp3 | Commentateur | Mais c'est fou ! Qu'est-ce qu'il vient de faire là ? Sublime ! |
| wow-4.mp3 | Commentateur | Spectaculaire ! Le public est debout, quel but aérien ! |
| wow-5.mp3 | Commentateur | Quelle merveille ! On va revoir ce but pendant longtemps ! |
| wow-6.mp3 | Commentateur | Oh, la folie ! Une action aérienne absolument somptueuse ! |
| clutch-1.mp3 | Commentateur | À la toute dernière seconde ! C'est incroyable, quel scénario ! |
| clutch-2.mp3 | Commentateur | Au buzzer ! Mais quelle fin de match, c'est complètement fou ! |
| clutch-3.mp3 | Commentateur | But en or ! C'est terminé, et quelle délivrance ! |
| egal-1.mp3 | Commentateur | Et c'est l'égalisation, tout est à refaire ! |
| egal-2.mp3 | Commentateur | Ils recollent au score, égalité parfaite ! |
| egal-3.mp3 | Commentateur | Égalisation ! Le match est complètement relancé. |
| save-1.mp3 | Commentateur | Oh, l'arrêt énorme ! Il sort le ballon du bout du capot ! |
| save-2.mp3 | Commentateur | Quelle parade ! Le gardien dit non ! |
| save-3.mp3 | Commentateur | Sauvé sur la ligne ! C'était chaud, très chaud ! |
| save-4.mp3 | Commentateur | Superbe intervention, il a tout lu, magnifique arrêt ! |
| save-5.mp3 | Commentateur | Arrêt décisif ! Il garde son équipe dans le match. |
| save-6.mp3 | Commentateur | Quel réflexe ! Le ballon ne passera pas ! |
| miss-1.mp3 | Commentateur | Oh, c'est à côté, de très peu ! |
| miss-2.mp3 | Commentateur | Le tir passe juste au-dessus, quel dommage ! |
| miss-3.mp3 | Commentateur | Pas cadré, il avait pourtant de l'espace. |
| demo-1.mp3 | Commentateur | Démolition ! Il l'a littéralement pulvérisé ! |
| demo-2.mp3 | Commentateur | Boum ! Énorme démolition, il ne l'a pas raté ! |
| demo-3.mp3 | Commentateur | Oh, la démo ! Il roule sur son adversaire ! |
| demo-4.mp3 | Commentateur | Démolition ! Son équipe va jouer en infériorité quelques secondes. |
| ctr-1.mp3 | Commentateur | Attention, contre-attaque, et ils sont en surnombre ! |
| ctr-2.mp3 | Commentateur | Ça part très vite en contre, la défense est prise de vitesse ! |
| ctr-3.mp3 | Commentateur | Contre-attaque éclair, attention danger ! |
| danger-1.mp3 | Commentateur | Attention, ça chauffe devant le but ! |
| danger-2.mp3 | Commentateur | Grosse occasion qui se présente, attention ! |
| danger-3.mp3 | Commentateur | Ils arrivent dans la zone de tir, la défense recule ! |
| danger-4.mp3 | Commentateur | Danger devant la cage, il faut dégager ! |
| min1-1.mp3 | Commentateur | Plus qu'une minute à jouer, tout peut encore arriver ! |
| min1-2.mp3 | Commentateur | Dernière minute, et rien n'est encore joué ! |
| s30-1.mp3 | Commentateur | Trente secondes ! Tout se joue maintenant ! |
| s30-2.mp3 | Commentateur | Plus que trente secondes au chrono, la tension est énorme ! |
| ot-1.mp3 | Commentateur | Égalité au buzzer ! On part en prolongation, le prochain but sera décisif ! |
| ot-2.mp3 | Commentateur | Prolongation ! Le prochain but est un but en or ! |
| end-1.mp3 | Commentateur | Et c'est terminé ! Fin de la manche, quel spectacle ! |
| end-2.mp3 | Commentateur | Coup de sifflet final, la manche est terminée ! |
| end-3.mp3 | Commentateur | C'est fini ! Une manche intense jusqu'au bout. |
| ana-1.mp3 | Consultant | Très belle construction collective sur cette action, tout le monde a participé. |
| ana-2.mp3 | Consultant | La défense n'a rien pu faire, c'était parfaitement exécuté. |
| ana-3.mp3 | Consultant | Ils ont exploité l'espace laissé derrière, c'est du très bon travail. |
| ana-4.mp3 | Consultant | Regardez la rotation, il y avait toujours un joueur en soutien. |
| ana-5.mp3 | Consultant | Quelle lecture du jeu, il avait tout anticipé. |
| ana-6.mp3 | Consultant | C'est la gestion du boost qui fait la différence sur cette action. |
