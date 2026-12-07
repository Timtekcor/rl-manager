/* RL Manager · Création des joueurs et du staff (pseudos, attributs, potentiel).
   Partie « carriere » : voir docs/ORGANISATION.md. Scripts classiques chargés dans l'ordre par index.html. */
function nick(){for(let i=0;i<50;i++){let n=pick(SYL1)+pick(SYL2);if(rnd()<.12)n+=ri(1,99);if(rnd()<.15)n=n.toLowerCase();if(!S.names[n.toLowerCase()]){S.names[n.toLowerCase()]=1;return n}}return 'Player'+S.nid}

function genPlayer(r,q,age){
  const id='p'+(S.nid++);
  age=age??ri(16,26);
  const pot=clamp(7+q*11+gauss()*1.2+(age<19?rnd()*1.8:0),6,19.6);
  const peak=ri(21,25);
  const f=age>=peak?1:clamp(.55+(age-15)/(peak-15)*.45,.5,1);
  const base=pot*f;
  const role=pick(['PM','PM','FI','FI','AN','AN','EL','PO','PO']);
  const rw=ROLES[role].w,a={};
  for(const k of AK){const g=ATTR.find(x=>x[0]===k)[2];let v=base+(rw[k]?rw[k]*.75:-.4)+gauss()*1.3;if(g==='x')v=base*.85+2+gauss()*2;a[k]=clamp(v,1,20)}
  a.pro=clamp(8+gauss()*3.5,2,20);
  const p={id,name:nick(),age,nat:pick(REG[r].nat),region:r,role,a,pot,peak,amb:ri(4,19),loy:ri(3,19),tilt:ri(2,18),traits:[],team:null,ct:null,mor:65+ri(-10,10),fat:ri(5,25),pop:0,chem:{},nz:AK.map(()=>gauss()*.6),ss:{gp:0,g:0,as:0,sv:0,sh:0,mvp:0},car:{gp:0,g:0,t:0}};
  const nt=rnd()<.35?2:rnd()<.6?1:0;for(let i=0;i<nt;i++){const t=pick(TRAITS);if(!p.traits.includes(t))p.traits.push(t)}
  S.players[id]=p;return p;
}
function genStaff(role,lvl){const id='s'+(S.nid++);const sk=clamp(Math.round(lvl??ri(5,17)),3,20);const s={id,name:pick(FIRST)+' '+pick(LAST),role,skill:sk,judge:role==='scout'?clamp(sk+ri(-2,2),3,20):sk,sal:Math.round((350+sk*sk*11)/50)*50,team:null,reg:null,age:ri(24,52)};S.staff[id]=s;return s}
