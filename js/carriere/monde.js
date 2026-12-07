/* RL Manager · Monde : clubs et joueurs inventés, génération du monde.
   Scripts classiques chargés dans l'ordre par index.html (pas de modules : le jeu s'ouvre aussi en double-cliquant index.html). */
/* ---------- world ---------- */
/* Monde inventé seul (docs/JURIDIQUE.md, J1 et J2, ticket #313) : plus aucun vrai joueur ni vrai club dans le jeu.
   realify() reste pour les anciennes sauvegardes qui l'appellent au chargement : elle ne fait plus rien. */
function realify(){}
/* Même forme de monde qu'avant #313, pour garder l'équilibrage mesuré (tests/test-saison.js) : chaque club garde ses 3 premiers joueurs
   (pas de 4e joueur à la création) et chaque région garde ses meilleurs joueurs libres, en nombre fixé (MONDE_LIBRES). */
const MONDE_LIBRES={EU:12,NA:5,SAM:1,MENA:4,OCE:6,APAC:0,SSA:3};
function formerMonde(){
  for(const r in REG){const ts=Object.values(S.teams).filter(t=>t.region===r&&t.id!==S.user).sort((a,b)=>b.rep-a.rep);
    for(const t of ts){const ids=t.starters.concat(t.roster.filter(x=>!t.starters.includes(x)));
      ids.forEach((id,k)=>{const p=pl(id);if(p&&k>=3){release(p);delete S.players[id]}});fixStarters(t)}}
  for(const r in REG){const n=MONDE_LIBRES[r];if(n==null)continue;
    Object.values(S.players).filter(p=>!p.team&&p.region===r).sort((a,b)=>ovr(b)-ovr(a)).slice(n).forEach(p=>{delete S.players[p.id]})}}
/* le monde est toujours inventé (#313) ; l'ancien interrupteur « monde fictif » (#80) n'existe plus */
function fictifPref(){return true}
function newWorld(){
  S={v:SAUV.v,season:1,year:2027,week:0,teams:{},players:{},staff:{},know:{},watch:[],inbox:[],fin:{hist:[],log:[]},board:null,event:null,hist:[],troph:[],nid:1,names:{},user:null,man:'',plan:PRESET['Équilibré'].slice(),focus:{},sb:null,neg:0,fired:false,fictif:fictifPref()};
  const used=new Set();
  for(const r in REG){const n=REG[r].teams;for(let i=0;i<n;i++){
    let nm;do{nm=(pick(TN1)+' '+pick(TN2)).trim()}while(used.has(nm));used.add(nm);
    const id='t'+(S.nid++);const h=ri(0,359);
    const rep=Math.round(clamp(REG[r].str*(93-i/(n-1)*72)+gauss()*3,5,98));
    const q=clamp(REG[r].str*(.97-i/(n-1)*.36),.1,1);
    const t={id,name:nm,short:nm.split(' ')[0].slice(0,3).toUpperCase(),region:r,rep,budget:budgetFor(rep),col:[`hsl(${h} 62% 44%)`,`hsl(${(h+28)%360} 58% 27%)`],roster:[],starters:[],tac:defTac(),role:{},pts:{sp:0,ss:0},staffQ:clamp(7+rep/9+gauss(),4,19),staff:null};
    S.teams[id]=t;
    for(let k=0;k<3;k++){const p=genPlayer(r,clamp(q+gauss()*.05,.05,1),ri(17,26));sign(p,t,ask(p),1+ri(0,2))}
    if(rnd()<.45){const p=genPlayer(r,clamp(q-.15,.05,1),ri(16,22));sign(p,t,ask(p),1+ri(0,1))}
    for(const a of t.roster)for(const b of t.roster)if(a!==b){const c=ri(40,75);pl(a).chem[b]=c;pl(b).chem[a]=c}
  }
  for(let i=0;i<Math.round(n*1.6);i++)genPlayer(r,rnd()*.65+.05,ri(15,24));}
  for(const r of ['coach','coach','coach','coach','assistant','assistant','assistant','assistant','analyst','analyst','analyst','analyst','psy','psy','psy','scout','scout','scout','scout','scout','scout'])genStaff(r);
  formerMonde();
  for(const p of Object.values(S.players))p.pop=popOf(p);
}
function popOf(p){const t=p.team?S.teams[p.team]:null;return Math.round(clamp(ovr(p)*.7+(t?t.rep*.35:0)-20+gauss()*5,1,100))}

