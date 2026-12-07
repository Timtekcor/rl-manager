/* RL Manager · Attributs, rôles et notes des joueurs ; titulaires, note d’équipe et synergie du trio. Zone « majeur ».
   Partie « moteur » : voir docs/ORGANISATION.md. Scripts classiques chargés dans l'ordre par index.html. */
/* Branchement du moteur (#265) : le moteur ne lit jamais la partie en cours (S). Celui qui l'utilise le branche :
   MOTEUR.joueur(t) → null pour une équipe de l'ordinateur, sinon {coach, picks} pour l'équipe du joueur (niveau de son entraîneur,
   ses compos 2c2 / 1c1) ; MOTEUR.apresSerie(ta, tb, aWon) → effets d'une série sur la partie (forme, connaissance de l'adversaire).
   La carrière les branche dans js/carriere/donnees.js ; sans branchement, toutes les équipes sont jouées par l'ordinateur.
   MOTEUR.pl(id) → le joueur d'identifiant id (la carrière branche S.players). Une équipe peut aussi porter ses propres joueurs
   dans t.joueurs (mode Cartes) : le moteur les prend là, sans « mini-monde » (#265, partie 2). */
const MOTEUR={joueur:null,apresSerie:null,pl:null};
/* jr(t, id) : seul accès du moteur aux joueurs. */
const jr=(t,id)=>t.joueurs?t.joueurs[id]:MOTEUR.pl(id);
/* dirige(t) : {coach, picks} si un humain dirige l'équipe (t.manager, ou MOTEUR.joueur pour la carrière), sinon null. */
const dirige=t=>t.manager||(MOTEUR.joueur&&MOTEUR.joueur(t))||null;
/* ---------- data ---------- */
const ATTR=[['aer','Contrôle aérien','m'],['dri','Dribble','m'],['tir','Frappe','m'],['kic','Kickoff','m'],['vit','Vitesse d’exécution','m'],['fla','Mécaniques avancées','m'],
['rot','Rotation','j'],['bst','Gestion du boost','j'],['lec','Lecture du jeu','j'],['pas','Passes','j'],['def','Défense','j'],['dem','Démos','j'],
['sgf','Sang-froid','x'],['com','Communication','x'],['ada','Adaptabilité','x'],['cst','Constance','x'],['pro','Professionnalisme','x'],['end','Endurance','x']];
const AK=ATTR.map(a=>a[0]);
const GRP={m:'Mécanique',j:'Jeu',x:'Mental'};
const GW={aer:1.4,dri:1,tir:1.2,kic:.5,vit:1.2,fla:.6,rot:1.3,bst:1,lec:1.3,pas:1,def:1.2,dem:.5,sgf:.8,com:.6,ada:.5,cst:.8,pro:.3,end:.3};
const ROLES={PM:{n:'Playmaker',w:{dri:3,pas:3,lec:2,vit:2,aer:1,rot:1}},FI:{n:'Finisseur',w:{tir:3,aer:3,sgf:2,vit:1,fla:1}},AN:{n:'Ancre défensive',w:{def:3,rot:3,cst:2,lec:2,bst:1}},EL:{n:'Électron libre',w:{dem:3,bst:3,vit:2,kic:1,aer:1}},PO:{n:'Polyvalent',w:{rot:2,ada:2,lec:2,aer:1,tir:1,def:1,pas:1}}};
const RK=Object.keys(ROLES);
/* ---------- helpers on players ---------- */
const meanA=p=>avg(AK.map(k=>p.a[k]));
function ovr(p,role){const rw=ROLES[role||p.role].w;let s=0,w=0;for(const k of AK){const ww=GW[k]+(rw[k]||0);s+=p.a[k]*ww;w+=ww}return Math.round(clamp(s/w*5.2-2,1,99))}
/* Stats de la fiche joueur (Offensif, Défensif, Mécanique) sur 0-100, calées sur la note de la carte : leur moyenne donne la note.
   Un palier d'amélioration monte tous les attributs ensemble, donc les 3 stats montent d'autant (+2 chacune). */
const STATS=[['off','Offensif',{tir:3,pas:2,sgf:2,dem:1,com:1}],['def','Défensif',{def:3,rot:3,lec:2,bst:1,cst:1,ada:1}],['mec','Mécanique',{aer:3,dri:2,vit:2,fla:1,kic:1}]];
function stats3(p,role){const raw=STATS.map(([,,w])=>{let s=0,t=0;for(const k in w){s+=p.a[k]*w[k];t+=w[k]}return s/t*5.2-2});const d=ovr(p,role)-avg(raw);return raw.map(v=>Math.round(clamp(v+d,1,99)))}
/* Club dirigé par le joueur : titulaires complétés et remis en règle (P4, #318 : au plus un importé, voir IMPORTS_MAX dans carriere/donnees.js).
   Un importé de trop est remplacé par le meilleur remplaçant de la région ; sans remplaçant de la région, il reste (l'effectif en garde 2 au moins).
   Les clubs de l'IA n'ont que des joueurs de leur région : leur calcul ne change pas. */
function fixStarters(t){t.starters=t.starters.filter(id=>t.roster.includes(id));const J=dirige(t);
  const imp=id=>typeof isImport==='function'&&isImport(jr(t,id),t),max=typeof IMPORTS_MAX==='number'?IMPORTS_MAX:3;
  if(J){let n=t.starters.filter(imp).length;if(n>max){const sorts=t.starters.filter(imp).sort((a,b)=>ovr(jr(t,a))-ovr(jr(t,b)));
      for(const id of sorts){if(n<=max)break;const loc=t.roster.filter(x=>!t.starters.includes(x)&&!imp(x)).sort((a,b)=>ovr(jr(t,b))-ovr(jr(t,a)))[0];if(!loc)break;t.starters[t.starters.indexOf(id)]=loc;n--}}}
  if(!J||t.starters.length<3){const rest=t.roster.filter(id=>!t.starters.includes(id)).sort((a,b)=>ovr(jr(t,b))-ovr(jr(t,a)));if(!J)t.starters=t.roster.slice().sort((a,b)=>ovr(jr(t,b))-ovr(jr(t,a))).slice(0,3);
    else while(t.starters.length<3&&rest.length){const n=t.starters.filter(imp).length,i=n>=max?rest.findIndex(id=>!imp(id)):0;t.starters.push(rest.splice(i<0?0:i,1)[0])}}}
const teamOvr=t=>Math.round(avg(t.starters.map(id=>ovr(jr(t,id),t.role[id]))));
function trioSyn(t){const ids=t.starters;if(ids.length<3)return 0;const pr=[[0,1],[0,2],[1,2]].map(([i,j])=>jr(t,ids[i]).chem[ids[j]]??15);const roles=ids.map(id=>t.role[id]||jr(t,id).role);const d=new Set(roles).size;let s=avg(pr)*.75+(d===3?12:d===2?4:-10)+avg(ids.map(id=>jr(t,id).a.com))*1.1;if(!roles.includes('AN')&&!roles.includes('PO'))s-=7;return Math.round(clamp(s,0,100))}
