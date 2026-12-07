/* RL Manager · Multijoueur « mode Cartes » (ticket #170).
   Le joueur ouvre des packs, collectionne des cartes de joueurs (joueurs inventés du jeu) et de staff, compose son équipe
   (3 titulaires + entraîneur, assistant, analyste, psychologue) et l'aligne en match 3D contre les équipes d'autres managers
   (divisions 10 → 1) ou contre l'équipe d'un ami (code d'équipe à partager).
   Sauvegarde à part (localStorage « rlm-cartes-v1 ») : le mode ne touche jamais à la carrière, ni à son tirage « seed ».
   Raretés : Bronze (< 65), Argent (65–74), Or (75–83), Or rare (84+), et cartes spéciales En feu (+3), Mondial (+5), Légende (+7).
   Dessins de cartes originaux (forme, couleurs, textes propres à RL Manager). */
const CK='rlm-cartes-v1';
const CROLE={coach:['Entraîneur','tac','Toute l’équipe joue mieux (comme l’entraîneur en carrière)'],assistant:['Assistant','train','Renforce le collectif entre les titulaires'],analyst:['Analyste','eye','Lecture du jeu, rotation et défense en hausse'],psy:['Psychologue','heart','Moral, sang-froid et constance en hausse']};
const CRK=Object.keys(CROLE);
const CSPE={feu:{n:'En feu',b:3},mondial:{n:'Mondial',b:5},legende:{n:'Légende',b:7}};
const CTIER={bronze:'Bronze',argent:'Argent',or:'Or',rare:'Or rare'};
const CSTY=[['pass','Passes'],['mix','Mixte'],['solo','Solo'],['aer','Aérien'],['long','Tirs de loin']];
/* plans de jeu pendant le match (étape 9) : un clic règle tempo, pression et boost d'un coup, flèches ← → au clavier */
const CPLAN=[['tdef','Très défensif',{tempo:0,press:0,boost:0}],['def','Défensif',{tempo:0,press:1,boost:1}],['equ','Équilibré',{tempo:1,press:1,boost:1}],['off','Offensif',{tempo:2,press:1,boost:1}],['toff','Très offensif',{tempo:2,press:2,boost:2}]],
  CDEMO=[[0,'Jamais'],[1,'Si l’occasion'],[2,'Toujours']];
/* contenu des packs : une ligne = une carte ; t = joueur (p) ou staff (s), q = chances par rareté, sp = chance d'une carte spéciale */
const CPACK=[
  {id:'bronze',n:'Pack Bronze',prix:600,d:'5 joueurs Bronze, parfois Argent, et 1 staff',c:[...Array(5).fill({t:'p',q:{bronze:88,argent:12}}),{t:'s',q:{bronze:85,argent:15}}]},
  {id:'argent',n:'Pack Argent',prix:2000,d:'5 joueurs Argent, parfois Or, et 1 staff',c:[...Array(5).fill({t:'p',q:{bronze:12,argent:83,or:5},sp:.01}),{t:'s',q:{argent:80,or:20}}]},
  {id:'or',n:'Pack Or',prix:5000,d:'1 joueur Or garanti, 4 joueurs Argent ou Or et 1 staff',c:[{t:'p',q:{or:92,rare:8},sp:.03},...Array(4).fill({t:'p',q:{argent:55,or:42,rare:3},sp:.02}),{t:'s',q:{argent:50,or:50}}]},
  {id:'premium',n:'Pack Or premium',prix:12000,d:'1 Or rare garanti, 5 joueurs Or et 1 staff Or',c:[{t:'p',q:{rare:100},sp:.1},...Array(5).fill({t:'p',q:{or:85,rare:15},sp:.05}),{t:'s',q:{or:100}}]},
  {id:'staff',n:'Pack Staff',prix:2500,d:'3 membres du staff, du Bronze à l’Or',c:Array(3).fill({t:'s',q:{bronze:30,argent:50,or:20}})},
  {id:'depart',n:'Pack de départ',prix:0,cache:1,d:'5 joueurs et un staff complet pour commencer',c:[{t:'p',q:{argent:100}},{t:'p',q:{argent:100}},...Array(3).fill({t:'p',q:{bronze:100}}),...CRK.map(r=>({t:'s',q:{bronze:100},r}))]}];
CPACK.push({id:'coupe',n:'Pack Coupe',prix:0,cache:1,d:'1 carte Mondial garantie et 2 joueurs Or',c:[{t:'p',q:{or:70,rare:30},v:'mondial'},...Array(2).fill({t:'p',q:{or:85,rare:15},sp:.05})]},
  {id:'legende',n:'Pack Légende',prix:0,cache:1,d:'1 carte Légende garantie et 2 joueurs Or rare',c:[{t:'p',q:{rare:100},v:'legende'},...Array(2).fill({t:'p',q:{rare:100},sp:.1})]});
const cPk=id=>CPACK.find(x=>x.id===id);
