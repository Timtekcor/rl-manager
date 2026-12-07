/* RL Manager · Multijoueur « mode Cartes » (ticket #170).
   Le joueur ouvre des packs, collectionne des cartes de joueurs (vrais joueurs du jeu) et de staff, compose son équipe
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
/* ---------- divisions en paliers, semaine et saison (comme les divisions classées des modes à cartes) ----------
   Chaque division a 5 paliers. Victoire +1 palier (+2 à partir de la 3e victoire de suite), défaite −1 palier ;
   le début de chaque division est un point de contrôle (pas de descente pendant la saison). Au-delà de la division 1 : l'Élite (0).
   Semaine : 3 points par victoire ; 15 points = récompense de base, 30 = récompense améliorée, données le jeudi à 8 h UTC
   selon la division atteinte. Saison de 4 semaines : à la fin, retour 2 divisions plus bas. */
const CPAL=5,CSEM=[15,30],CWK0=Date.UTC(2026,0,1,8),CWKMS=6048e5,CSAIS=4;
const cNow=()=>CX.now||Date.now(),cWk=t=>Math.floor((t-CWK0)/CWKMS);
const cDivN=d=>d>0?'Division '+d:'Élite';
function cRecDe(d,top){const cr=d>0?500+(10-d)*250:3500,pk=d>=7?'bronze':d>=4?'argent':'or',pk2=d>=7?'argent':d>=1?'or':'premium';return top?{cr:cr*2,pk:[pk,pk2]}:{cr,pk:[pk]}}
function cTick(){const wk=cWk(cNow()),sa=Math.floor(wk/CSAIS);let msg=[];
  if(!CS.sem)CS.sem={wk,pts:0,v:0};if(CS.sais==null)CS.sais=sa;if(CS.sais0==null)CS.sais0=CS.sais;
  if(CS.sem.wk!==wk){if(CS.sem.pts>=CSEM[0])CS.recs.push({wk:CS.sem.wk,d:CS.div,top:CS.sem.pts>=CSEM[1]});CS.sem={wk,pts:0,v:0}}
  if(sa>CS.sais){CS.sais=sa;const d0=CS.div;CS.div=Math.min(10,CS.div+2);CS.pal=0;CS.serie=0;CS.adv=null;msg.push(`Nouvelle saison : ${cDivN(d0)} → ${cDivN(CS.div)}.`)}
  msg.push(...cCupTick());cObjTick();if(msg.length){cSave();setTimeout(()=>toast(msg.join(' ')),300)}}
/* ---------- objectifs du jour et de la semaine, passe de saison ----------
   Les objectifs sont les mêmes pour tous les joueurs le même jour (tirés de l'index du jour / de la semaine).
   Points de saison : matchs (plafonnés à 400 par jour) + objectifs. 30 niveaux de 600 points, remis à zéro à chaque saison. */
const CODJ=[
  {id:'j3',t:'Jouer 3 matchs de division',n:3,xp:150,f:c=>c.mode==='div'?1:0},
  {id:'g2',t:'Gagner 2 matchs de division',n:2,xp:200,f:c=>c.mode==='div'&&c.win?1:0},
  {id:'b6',t:'Marquer 6 buts',n:6,xp:150,f:c=>c.sc?c.sc[0]:0},
  {id:'cs',t:'Gagner sans encaisser de but',n:1,xp:200,f:c=>c.win&&c.sc[1]===0?1:0},
  {id:'br',t:'Marquer avec un joueur Bronze',n:1,xp:150,f:c=>c.bt?c.bt.bronze||0:0},
  {id:'pk',t:'Ouvrir 1 pack',n:1,xp:100,f:c=>c.pack?1:0},
  {id:'am',t:'Jouer un défi entre amis ou un match en direct',n:1,xp:100,f:c=>c.mode==='ami'||c.mode==='direct'?1:0},
  {id:'e3',t:'Gagner avec 3 buts d’écart',n:1,xp:200,f:c=>c.win&&c.sc[0]-c.sc[1]>=3?1:0},
  {id:'c3',t:'Gagner avec une chimie de 3/9 ou plus',n:1,xp:150,f:c=>c.win&&c.chT>=3?1:0}];
const CODW=[
  {id:'wg',t:'Gagner 8 matchs de division',n:8,xp:600,f:c=>c.mode==='div'&&c.win?1:0},
  {id:'wb',t:'Marquer 25 buts',n:25,xp:500,f:c=>c.sc?c.sc[0]:0},
  {id:'wc',t:'Gagner 3 matchs avec une chimie de 6/9 ou plus',n:3,xp:600,f:c=>c.win&&c.chT>=6?1:0},
  {id:'wp',t:'Ouvrir 5 packs',n:5,xp:400,f:c=>c.pack?1:0},
  {id:'wa',t:'Marquer 5 buts avec des joueurs Argent',n:5,xp:500,f:c=>c.bt?c.bt.argent||0:0},
  {id:'ws',t:'Gagner 3 matchs de suite en division',n:1,xp:500,f:c=>c.mode==='div'&&c.win&&c.serie===3?1:0},
  {id:'wm',t:'Monter de division',n:1,xp:700,f:c=>c.promo?1:0},
  {id:'wn',t:'Gagner 3 matchs sans encaisser',n:3,xp:600,f:c=>c.win&&c.sc[1]===0?1:0}];
const CXPN=600,CXPJ=400,CPN=30;
const cJour=t=>Math.floor((t-CWK0)/864e5);
function cTirObj(L,k,n){let v=(k*7919+13)%2147483646+1;const r=()=>(v=v*16807%2147483647)/2147483647,a=L.slice();for(let i=a.length-1;i>0;i--){const j=Math.floor(r()*(i+1));[a[i],a[j]]=[a[j],a[i]]}return a.slice(0,n).map(o=>({id:o.id,p:0}))}
function cPasseRec(i){if(i%5===0)return {pk:{5:'bronze',10:'argent',15:'staff',20:'or',25:'or',30:'premium'}[i]};if(i%3===0)return {pk:i<15?'bronze':'argent'};return {cr:150+i*20}}
const cRecTxt=r=>r.pk?cPk(r.pk).n:r.cr.toLocaleString('fr-FR')+' cr';
function cObjTick(){const t=cNow(),dj=cJour(t),wk=cWk(t);if(!CS.obj)CS.obj={};const O=CS.obj;
  if(O.dj!==dj){O.dj=dj;O.d=cTirObj(CODJ,dj,3)}if(O.wk!==wk){O.wk=wk;O.w=cTirObj(CODW,wk,5)}
  if(!CS.passe||CS.passe.sais!==CS.sais)CS.passe={sais:CS.sais,xp:0,nv:0};if(!CS.passe.j||CS.passe.j.dj!==dj)CS.passe.j={dj,xp:0}}
function cXp(n,match){const P=CS.passe,msg=[];if(match){n=Math.max(0,Math.min(n,CXPJ-P.j.xp));P.j.xp+=n}P.xp+=n;
  while(P.nv<CPN&&P.xp>=(P.nv+1)*CXPN){P.nv++;const r=cPasseRec(P.nv);if(r.pk)CS.sac.push(r.pk);else CS.cr+=r.cr;msg.push(`Passe de saison niveau ${P.nv} : ${cRecTxt(r)}.`)}return {n,msg}}
/* c = {mode, win, sc, chT, bt (buts par rareté), serie, promo, pack} ; renvoie les messages (objectifs terminés, niveaux du passe) */
function cObjEv(c){cObjTick();const msg=[];let xp=0;
  for(const [L,D] of [[CS.obj.d,CODJ],[CS.obj.w,CODW]])for(const o of L){if(o.ok)continue;const def=D.find(x=>x.id===o.id);if(!def)continue;const k=def.f(c)||0;if(!k)continue;
    o.p=Math.min(def.n,o.p+k);if(o.p>=def.n){o.ok=1;xp+=def.xp;msg.push(`Objectif réussi : ${def.t} (+${def.xp} points de saison).`)}}
  const r=xp?cXp(xp,false):{msg:[]};return msg.concat(r.msg)}
/* ---------- défis de composition : échanger des cartes en trop contre des packs ----------
   lim : 'rep' (répétable), 'sem' (une fois par semaine), 'une' (une seule fois). Les cartes de l'équipe ne peuvent pas servir. */
const cTierP=p=>p.tier==='rare'?'or':p.tier;
const CDEF=[
  {id:'bronze',n:'Échange Bronze',t:'p',lim:'rep',pk:'bronze',d:'3 joueurs Bronze',c:ps=>[['3 joueurs Bronze',ps.every(p=>cTierP(p)==='bronze')]]},
  {id:'argent',n:'Échange Argent',t:'p',lim:'rep',pk:'argent',d:'3 joueurs Argent',c:ps=>[['3 joueurs Argent',ps.every(p=>cTierP(p)==='argent')]]},
  {id:'staff',n:'Relève du staff',t:'s',lim:'sem',pk:'staff',d:'3 membres du staff',c:()=>[['3 cartes de staff',true]]},
  {id:'pays',n:'Sélection nationale',t:'p',lim:'sem',pk:'or',d:'Au moins 2 joueurs du même pays, note moyenne 70 ou plus',c:ps=>{const n={};for(const p of ps)if(p.nat&&p.nat!=='—')n[p.nat]=(n[p.nat]||0)+1;return [['2 joueurs du même pays',Math.max(0,...Object.values(n))>=2],['Note moyenne 70 ou plus',avg(ps.map(p=>p.o))>=70]]}},
  {id:'club',n:'Trio de club',t:'p',lim:'sem',pk:'or',d:'3 joueurs du même club',c:ps=>[['3 joueurs du même club',!!ps[0].club&&ps.every(p=>p.club===ps[0].club)]]},
  {id:'n80',n:'Équipe d’élite',t:'p',lim:'sem',pk:'premium',d:'Note moyenne 80 ou plus',c:ps=>[['Note moyenne 80 ou plus',avg(ps.map(p=>p.o))>=80]]},
  {id:'chim',n:'Chimie parfaite',t:'p',lim:'une',pk:'premium',d:'Une équipe à 9/9 de chimie (sans entraîneur)',c:ps=>[['Chimie 9/9',cChTot(cChimie(cPlace(ps,null),null))===9]]}];
const cDefN=d=>({rep:'Répétable',sem:'Une fois par semaine',une:'Une seule fois'})[d.lim];
function cDefDispo(d){const x=(CS.def||{})[d.id];if(!x)return true;return d.lim==='rep'||(d.lim==='sem'&&x.wk!==cWk(cNow()))}
function cDefLibres(d){const eq=new Set([...CS.eq.p,...Object.values(CS.eq.s)]);return CS.col.filter(c=>c.t===d.t&&!eq.has(c.u))}
function cDefEval(d,sel){const cs=sel.map(u=>u&&cU(u)).filter(Boolean);if(cs.length<3)return {ok:false,l:[[`3 cartes (${cs.length}/3)`,false],[d.d,false]]};
  const ps=d.t==='p'?cs.map(cP):cs.map(cS),l=d.c(ps);return {ok:l.every(x=>x[1]),l}}
/* remplissage automatique : les 3 cartes les moins chères qui remplissent les conditions */
function cDefAuto(d){const L=cDefLibres(d).sort((a,b)=>cVal(a)-cVal(b)).slice(0,40);let best=null,bv=1e9;
  for(let i=0;i<L.length;i++)for(let j=i+1;j<L.length;j++)for(let k=j+1;k<L.length;k++){const t=[L[i],L[j],L[k]],v=t.reduce((s,c)=>s+cVal(c),0);if(v>=bv)continue;if(cDefEval(d,t.map(c=>c.u)).ok){bv=v;best=t}}
  return best?best.map(c=>c.u):null}
function cDefValider(){const D=CX.def,d=D&&CDEF.find(x=>x.id===D.id);if(!d||!cDefDispo(d))return;const ev=cDefEval(d,D.sel);if(!ev.ok){toast('Les conditions ne sont pas remplies.');return}
  CS.col=CS.col.filter(c=>!D.sel.includes(c.u));CS.sac.push(d.pk);CS.def=CS.def||{};const x=CS.def[d.id]||(CS.def[d.id]={n:0});x.n++;x.wk=cWk(cNow());
  CX.def=null;CX.tab='packs';cSave();render();toast(`Défi « ${d.n} » réussi : ${cPk(d.pk).n} à ouvrir.`)}
/* ---------- évolutions (étape 12) ----------
   On choisit une carte de sa collection pour une évolution, puis on remplit ses objectifs en match avec la carte dans
   l'équipe (pas en draft). À la fin, la carte gagne des points de note pour de bon (c.ev, 15 au plus), et peut changer
   de rareté (un Bronze devient Argent). Une évolution à la fois ; chaque évolution une seule fois par carte. */
const CEVMAX=15;
const CEVO=[
  {id:'bronze',n:'Premiers pas',d:'Un joueur Bronze',ok:p=>p.o<=64,prix:0,b:6,ob:[{k:'mj',n:3,t:'Jouer 3 matchs'},{k:'g',n:2,t:'Marquer 2 buts'}]},
  {id:'argent',n:'Cap sur l’Or',d:'Un joueur Argent',ok:p=>p.o>=65&&p.o<=74,prix:500,b:5,ob:[{k:'mv',n:4,t:'Gagner 4 matchs'},{k:'ga',n:4,t:'4 buts ou passes décisives'}]},
  {id:'mur',n:'Le mur',d:'Un défenseur (AN ou PO) de 79 ou moins',ok:p=>p.o<=79&&(p.role==='AN'||p.role==='PO'),prix:1000,b:4,ob:[{k:'mj',n:5,t:'Jouer 5 matchs'},{k:'sv',n:6,t:'Faire 6 arrêts'}]},
  {id:'buteur',n:'Instinct de buteur',d:'Un attaquant (FI ou EL) de 79 ou moins',ok:p=>p.o<=79&&(p.role==='FI'||p.role==='EL'),prix:1000,b:4,ob:[{k:'mv',n:3,t:'Gagner 3 matchs'},{k:'g',n:5,t:'Marquer 5 buts'}]}];
const cEvoDispo=(e,c)=>{const p=c&&c.t==='p'&&cP(c);return !!p&&e.ok(p)&&!(c.evos||[]).includes(e.id)&&(c.ev||0)<CEVMAX};
function cEvoDebut(id,u){const e=CEVO.find(x=>x.id===id),c=cU(u);if(!e||!c||CS.evo||!cEvoDispo(e,c))return;if(CS.cr<e.prix){toast(`Il faut ${e.prix.toLocaleString('fr-FR')} crédits.`);return}
  CS.cr-=e.prix;CS.evo={id,u,p:{}};cSave();modal('');render();toast(`Évolution « ${e.n} » lancée : mettez ${cP(c).name} dans votre équipe et jouez.`)}
/* après un match : la carte doit être dans l'équipe ; sd = côté du joueur dans le moteur */
function cEvoMatch(sd,win){const E=CS.evo;if(!E)return [];const e=CEVO.find(x=>x.id===E.id),c=cU(E.u);if(!e||!c){CS.evo=null;return []}
  if(!CS.eq.p.includes(E.u))return [];const p=cP(c),x=sd.pl.find(y=>y.p.name===p.name);if(!x)return [];
  const add={mj:1,mv:win?1:0,g:x.st.g,ga:x.st.g+x.st.as,sv:x.st.sv};for(const o of e.ob)E.p[o.k]=Math.min(o.n,(E.p[o.k]||0)+(add[o.k]||0));
  if(!e.ob.every(o=>(E.p[o.k]||0)>=o.n))return [];
  const o0=p.o;c.ev=Math.min(CEVMAX,(c.ev||0)+e.b);c.evos=[...(c.evos||[]),e.id];CS.evo=null;const p2=cP(c);
  return [`Évolution terminée : ${p2.name} passe de ${o0} à ${p2.o}${p2.tier!==p.tier&&!c.v?` (carte ${({bronze:'Bronze',argent:'Argent',or:'Or',rare:'Or rare'})[p2.tier]})`:''} !`]}
function cEvoChoix(id){const e=CEVO.find(x=>x.id===id);if(!e)return;const l=CS.col.filter(c=>cEvoDispo(e,c)).sort((a,b)=>cNote(b)-cNote(a));
  modal(`<div class="kx-choix"><div class="row" style="justify-content:space-between"><h2>Évolution : ${esc(e.n)} <span class="small mute">${esc(e.d)}</span></h2><button class="btn g s" data-a="close">Fermer</button></div>
  <p class="small mute">Choisissez la carte qui va évoluer${e.prix?` (coût : ${e.prix.toLocaleString('fr-FR')} cr)`:''}. Elle gagnera +${e.b} de note une fois les objectifs remplis.</p>
  <div class="kx-grid">${l.map(c=>carteHtml(c,'s',`data-x="evodebut" data-v="${e.id}" data-u="${c.u}" role="button" tabindex="0"`)).join('')||'<p class="mute">Aucune carte de votre collection ne remplit les conditions.</p>'}</div></div>`)}
function cVEvo(){const E=CS.evo,e=E&&CEVO.find(x=>x.id===E.id),c=E&&cU(E.u);
  const cours=e&&c?`<div class="kx-evoc">${carteHtml(c,'m')}<div><div class="ctag cy">Évolution en cours</div><h3>${esc(e.n)} <span class="small mute">+${e.b} de note à la fin</span></h3>
    ${e.ob.map(o=>{const v=E.p[o.k]||0;return `<div class="kx-evol"><span class="small">${esc(o.t)}</span><span class="tiny mute">${v}/${o.n}</span><i><u style="width:${v/o.n*100}%"></u></i></div>`}).join('')}
    <p class="tiny ${CS.eq.p.includes(E.u)?'mute':'warn'}">${CS.eq.p.includes(E.u)?'La carte est dans votre équipe : chaque match compte (sauf la draft).':'Mettez cette carte dans votre équipe : sinon les matchs ne comptent pas.'}</p>
    <button class="btn g s" data-x="evostop">Abandonner l’évolution</button></div></div>`:'';
  return `<h2 class="kx-h2">Évolutions</h2><p class="small mute" style="margin:-4px 0 12px">Faites progresser une carte pour de bon en remplissant des objectifs avec elle en match. Une évolution à la fois.</p>${cours}
  <div class="kx-defs">${CEVO.map(x=>{const n=CS.col.filter(y=>cEvoDispo(x,y)).length,ok=!E&&n>0;return `<button class="kx-def${ok?'':' fait'}" data-x="evo" data-v="${x.id}" ${ok?'':'aria-disabled="true"'}>
    <span class="kx-pkm m-or">${ic('arrow',20)}</span><span class="kx-def-i"><b>${esc(x.n)}</b><span class="small">${esc(x.d)} · ${x.ob.map(o=>o.t.toLowerCase()).join(', ')}</span><span class="tiny mute">${n} carte${n>1?'s':''} possible${n>1?'s':''}${E?' · une évolution est déjà en cours':''}</span></span>
    <span class="kx-def-r"><span class="tiny mute">${x.prix?x.prix.toLocaleString('fr-FR')+' cr':'Gratuit'}</span><b>+${x.b} de note</b></span></button>`}).join('')}</div>`}
function cVDefis(){if(CX.def){const d=CDEF.find(x=>x.id===CX.def.id);if(d)return cVDefi(d);CX.def=null}
  return cVEvo()+`<h2 class="kx-h2" style="margin-top:22px">Défis de composition</h2><p class="small mute" style="margin:-4px 0 12px">Échangez des cartes en trop contre des packs. Les cartes données disparaissent de votre collection ; celles de votre équipe ne peuvent pas servir.</p>
  <div class="kx-defs">${CDEF.map(d=>{const ok=cDefDispo(d),x=(CS.def||{})[d.id];return `<button class="kx-def${ok?'':' fait'}" data-x="defi" data-v="${d.id}" ${ok?'':'aria-disabled="true"'}>
    <span class="kx-pkm m-${d.pk}">${ic('shop',20)}</span><span class="kx-def-i"><b>${esc(d.n)}</b><span class="small">${esc(d.d)}</span><span class="tiny mute">${cDefN(d)}${x&&x.n?` · réussi ${x.n} fois`:''}${ok?'':d.lim==='sem'?' · revient jeudi':' · terminé'}</span></span>
    <span class="kx-def-r"><span class="tiny mute">Récompense</span><b>${esc(cPk(d.pk).n)}</b></span></button>`}).join('')}</div>`}
function cVDefi(d){const D=CX.def,ev=cDefEval(d,D.sel),val=D.sel.reduce((s,u)=>s+(u&&cU(u)?cVal(cU(u)):0),0);
  const slots=[0,1,2].map(i=>{const c=D.sel[i]&&cU(D.sel[i]);return `<div class="kx-slot">${carteHtml(c||null,'m',`data-x="defchoix" data-v="${i}" role="button" tabindex="0" aria-label="${c?'Changer la carte':'Choisir une carte'}"`)}</div>`}).join('');
  return `<div class="row" style="gap:10px;margin-bottom:10px"><button class="btn g s" data-x="defretour">← Défis</button><h2 class="kx-h2" style="margin:0">${esc(d.n)}</h2><span class="tiny mute">${cDefN(d)}</span></div>
  <div class="kx-eq"><section class="kx-terrain kx-defz">${slots}</section>
  <aside class="kx-pan"><h3>Conditions</h3><ul class="kx-cond">${ev.l.map(([t,ok])=>`<li class="${ok?'ok':''}">${ok?'✓':'○'} ${esc(t)}</li>`).join('')}</ul>
  <div class="kx-kpis"><div><span>Récompense</span><b class="small">${esc(cPk(d.pk).n)}</b></div><div><span>Valeur de revente des cartes</span><b class="small">${val.toLocaleString('fr-FR')} cr</b></div></div>
  <p class="tiny mute">Les cartes données disparaissent de votre collection.</p>
  <div class="row"><button class="btn g" data-x="defauto">${ic('bolt',16)} Remplir automatiquement</button><button class="go" data-x="defvalider" ${ev.ok?'':'aria-disabled="true"'}>Valider l’échange</button></div></aside></div>`}
function cDefChoix(i){const D=CX.def,d=CDEF.find(x=>x.id===D.id);const l=cDefLibres(d).filter(c=>!D.sel.some((u,j)=>j!==i&&u===c.u)).sort((a,b)=>cNote(a)-cNote(b));
  modal(`<div class="kx-choix"><div class="row" style="justify-content:space-between"><h2>Choisir une carte <span class="small mute">(${esc(d.d)})</span></h2><button class="btn g s" data-a="close">Fermer</button></div>
  <div class="kx-grid">${l.map(c=>`<div class="kx-gc">${carteHtml(c,'s',`data-x="defpose" data-v="${i}" data-u="${c.u}" role="button" tabindex="0"`)}</div>`).join('')||'<p class="mute">Aucune carte disponible hors de votre équipe.</p>'}</div></div>`)}
function cRecup(){if(!CS.recs.length)return;let cr=0,pk=[];for(const r of CS.recs){const x=cRecDe(r.d,r.top);cr+=x.cr;pk.push(...x.pk)}CS.recs=[];CS.cr+=cr;CS.sac.push(...pk);cSave();render();
  toast(`Récompenses de la semaine : +${cr.toLocaleString('fr-FR')} crédits et ${pk.length} pack${pk.length>1?'s':''} à ouvrir.`)}
const CX={tab:'equipe',view:'hub',open:null,f:'tous'};
let CS=null,CPOOL=null;

/* ---------- réserve de cartes : un monde généré une fois avec une graine fixe (mêmes cartes chez tous les joueurs) ---------- */
function cPool(){if(CPOOL)return CPOOL;const S0=S,s0=seed,P={},ST={};
  try{seed=2027;newWorld();
    for(const p of Object.values(S.players)){const t=p.team?S.teams[p.team]:null,a={};for(const k of AK)a[k]=Math.round(p.a[k]*10)/10;
      P[p.name]={k:p.name,name:p.name,nat:p.nat,reg:p.region,role:p.role,a,club:t?t.name:null,sh:t?t.short:'LIB',col:t?t.col.slice():['#5b6577','#2a3140'],o:ovr({a,role:p.role})}}
    for(const r of CRK)for(let i=0;i<16;i++){const sk=clamp(Math.round(3+i*17/15+gauss()*.6),3,20),k=r+i;ST[k]={k,role:r,name:pick(FIRST)+' '+pick(LAST),nat:pick(REG[pick(['EU','EU','NA','SAM','MENA','OCE'])].nat),skill:sk,o:clamp(38+sk*3,40,98)}}
  }finally{S=S0;seed=s0}
  return CPOOL={P,ST,pl:Object.values(P),st:Object.values(ST)}}
const tierN=o=>o>=84?'rare':o>=75?'or':o>=65?'argent':'bronze';
const TIERLO={bronze:40,argent:65,or:75,rare:84},TIERHI={bronze:64,argent:74,or:83,rare:99};
const CCACHE={};
/* carte de joueur affichée : attributs de la réserve + bonus de la version spéciale */
function cP(c){const ev=Math.max(0,Math.min(CEVMAX,+c.ev||0)),key=c.k+'|'+(c.v||'')+'|'+ev;if(CCACHE[key])return CCACHE[key];const b=cPool().P[c.k];if(!b)return null;const a={...b.a},bo=(c.v&&CSPE[c.v]?CSPE[c.v].b:0)+ev;
  if(bo){let o=ovr({a,role:b.role});for(let i=0;i<400&&o<Math.min(99,b.o+bo);i++){for(const k of AK)a[k]=Math.min(20,a[k]+.02);o=ovr({a,role:b.role})}}
  const o=ovr({a,role:b.role}),S6=(x,y,w)=>Math.round(clamp((a[x]*w+a[y]*(1-w))*5.2-2,1,99));
  return CCACHE[key]={...b,a,o,tier:c.v?c.v:tierN(o),st:[['VIT',S6('vit','kic',.7)],['TIR',S6('tir','fla',.7)],['PAS',S6('pas','lec',.7)],['DRI',S6('dri','bst',.7)],['AÉR',S6('aer','fla',.8)],['DÉF',S6('def','rot',.6)]]}}
const cS=c=>{const b=cPool().ST[c.k];return b?{...b,tier:tierN(b.o)}:null};
const cNote=c=>c.t==='s'?(cS(c)||{o:0}).o:(cP(c)||{o:0}).o;
const cTierLbl=t=>CSPE[t]?CSPE[t].n:CTIER[t];
function cVal(c){const o=cNote(c);let v=o<65?30+o:o<75?150+(o-65)*15:400+(o-75)*90;if(c.v)v*=2.5;if(c.t==='s')v*=.7;return Math.round(v/10)*10}

/* ---------- sauvegarde ---------- */
function cLoad(){if(CS)return CS;try{const o=JSON.parse(localStorage.getItem(CK));if(o&&o.v===1)CS=o}catch(e){}
  if(!CS)CS={v:1,cr:2500,col:[],eq:{p:[null,null,null],s:{coach:null,assistant:null,analyst:null,psy:null}},sty:'mix',div:10,dv:{w:0,l:0,r:[]},sac:['depart'],hist:[],nid:1,seed:(Date.now()%2147480000)+97,st:{w:0,l:0,bp:0,bc:0,packs:0},adv:null};
  if(CS.pal==null){CS.pal=0;CS.serie=0;CS.recs=[];delete CS.dv}
  return CS}
function cSave(){try{localStorage.setItem(CK,JSON.stringify(CS))}catch(e){}}
/* le mode a son propre tirage : la carrière garde exactement le sien */
function cR(fn){const sv=seed;seed=CS.seed;try{return fn()}finally{CS.seed=seed;seed=sv}}
const cU=u=>CS.col.find(x=>x.u===u);

/* ---------- packs ---------- */
function cTire(q){let s=0;for(const k in q)s+=q[k];let r=rnd()*s;for(const k in q){r-=q[k];if(r<=0)return k}return Object.keys(q)[0]}
function cDraw(sl){const P=cPool();
  if(sl.t==='s'){const tr=cTire(sl.q);let l=P.st.filter(s=>tierN(s.o)===(tr==='rare'?'or':tr)&&(!sl.r||s.role===sl.r));if(!l.length)l=P.st.filter(s=>!sl.r||s.role===sl.r);return {t:'s',k:pick(l).k,v:''}}
  const tr=cTire(sl.q),lo=TIERLO[tr],hi=TIERHI[tr];let l=P.pl.filter(p=>p.o>=lo&&p.o<=hi);if(!l.length)l=P.pl;
  let w=0;const ws=l.map(p=>{const x=Math.pow(.86,p.o-lo);w+=x;return x});let r=rnd()*w,b=l[l.length-1];for(let i=0;i<l.length;i++){r-=ws[i];if(r<=0){b=l[i];break}}
  let v='';if(sl.v)v=sl.v;else if(sl.sp&&rnd()<sl.sp){const x=rnd();v=x<.7?'feu':x<.95||b.o<82?'mondial':'legende'}
  return {t:'p',k:b.k,v}}
function cOpen(id){const pk=cPk(id);if(!pk)return null;
  const got=cR(()=>{const l=[];for(const sl of pk.c){let c=cDraw(sl);for(let i=0;i<8&&l.some(x=>x.t===c.t&&x.k===c.k);i++)c=cDraw(sl);l.push(c)}return l});
  const out=got.map(c=>{const dup=CS.col.some(x=>x.t===c.t&&x.k===c.k&&(x.v||'')===(c.v||''));const card={...c,u:'c'+(CS.nid++),nw:1};
    if(dup){const v=cVal(card);CS.cr+=v;return {...card,dup:v}}CS.col.push(card);return card});
  CS.st.packs++;out.sort((a,b)=>(a.t===b.t?0:a.t==='p'?-1:1)||cNote(a)-cNote(b));
  cAuto(true);if(CS.sem){const mo=cObjEv({pack:1});if(mo.length)setTimeout(()=>toast(mo.join(' ')),400)}cSave();return out}
function cBuy(id){const pk=cPk(id);if(!pk||pk.cache)return;if(CS.cr<pk.prix){toast(`Pas assez de crédits : il faut ${pk.prix.toLocaleString('fr-FR')} cr.`);return}
  CS.cr-=pk.prix;cOuvrir(id)}
function cOuvrir(id){const cards=cOpen(id);if(!cards)return;const best=cards.reduce((m,c)=>cRang(c)>cRang(m)?c:m,cards[0]);
  const fx=!!window.PACKFX&&PACKFX.dispo(); /* mise en scène complète : js/pack.js ; sinon (animations réduites) révélation simple */
  CX.open={id,cards,best,step:fx?'fx':cRang(best)>=3?0:9};try{SND.init();if(!fx)SND.tone(220,880,.5,.12)}catch(e){}render();if(fx)PACKFX.joue(CX.open);else if(CX.open.step===0)cTease()}
/* rang d'éclat du pack : 0 bronze … 3 or rare, 4 spéciale, 5 légende (révélation en 3 temps pour les grosses cartes) */
const cRang=c=>c.t==='s'?{bronze:0,argent:1,or:2,rare:2}[cS(c).tier]:c.v==='legende'?5:c.v?4:{bronze:0,argent:1,or:2,rare:3}[cP(c).tier];
function cTease(){const o=CX.open;if(!o||o.step>=3)return;clearTimeout(o.tm);o.tm=setTimeout(()=>{if(CX.open!==o)return;o.step++;try{SND.tone(300+o.step*180,600+o.step*240,.35,.12)}catch(e){}if(o.step>=3)o.step=9;render();cTease()},1100)}

/* ---------- équipe et collectif ---------- */
function cEqP(){return CS.eq.p.map(u=>u&&cU(u)).filter(Boolean)}
function cEqS(r){const u=CS.eq.s[r];return u?cU(u):null}
/* ---------- chimie : de 0 à 3 points par titulaire (total sur 9), comme dans les modes à cartes des jeux de foot ----------
   Les 3 places ont un poste ; un joueur hors de son poste n'a aucune chimie. Liens : chaque coéquipier du même club +1,
   chaque coéquipier du même pays +1, les trois de la même région +1, entraîneur du même pays +1. Les Légendes ont toujours 3. */
const CPOS=[{id:'sou',n:'Soutien',r:['PM','EL','PO']},{id:'att',n:'Attaque',r:['FI','EL','PO']},{id:'def',n:'Défense',r:['AN','PO']}];
const cPoste=(p,i)=>!!p&&CPOS[i].r.includes(p.role);
function cChimie(ps,cn){return [0,1,2].map(i=>{const p=ps[i];if(!p)return {v:0,w:[],ok:false};
  if(p.tier==='legende')return {v:3,w:['Légende : toujours au maximum'],ok:true};
  if(!cPoste(p,i))return {v:0,w:[`hors poste : ${ROLES[p.role].n} en ${CPOS[i].n.toLowerCase()}`],ok:false};
  const o=ps.filter((q,j)=>q&&j!==i),w=[];let v=0;
  const cl=o.filter(q=>p.club&&q.club===p.club).length;if(cl){v+=cl;w.push(cl>1?'même club que ses 2 coéquipiers':'même club qu’un coéquipier')}
  const na=o.filter(q=>p.nat&&p.nat!=='—'&&q.nat===p.nat).length;if(na){v+=na;w.push(na>1?'même pays que ses 2 coéquipiers':'même pays qu’un coéquipier')}
  if(o.length===2&&o.every(q=>q.reg===p.reg)){v++;w.push('les trois de la même région')}
  if(cn&&cn===p.nat){v++;w.push('entraîneur du même pays')}
  return {v:Math.min(3,v),w,ok:true}})}
const cChTot=ch=>ch.reduce((s,x)=>s+x.v,0);
const cDia=v=>`<span class="kx-dia" aria-label="Chimie ${v} sur 3">${[0,1,2].map(i=>`<i class="${i<v?'on':''}"></i>`).join('')}</span>`;
/* meilleur ordre des 3 joueurs (postes) pour la chimie, à note égale */
const CPERM=[[0,1,2],[0,2,1],[1,0,2],[1,2,0],[2,0,1],[2,1,0]];
function cPlace(ps,cn){if(ps.length!==3)return ps;let best=ps,bs=-1;for(const o of CPERM){const q=o.map(i=>ps[i]),t=cChTot(cChimie(q,cn));if(t>bs){bs=t;best=q}}return best}
function cLiens(ps){const out=[];for(let i=0;i<ps.length;i++)for(let j=i+1;j<ps.length;j++){const a=ps[i],b=ps[j],l=[];let s=0;
  if(a.club&&a.club===b.club){s+=50;l.push('même club')}if(a.nat&&a.nat!=='—'&&a.nat===b.nat){s+=25;l.push('même pays')}if(a.reg===b.reg){s+=12;l.push('même région')}out.push({a,b,s:Math.min(70,s),l})}return out}
function cColl(ps,asst){if(ps.length<3)return {v:0,li:[],d:0};const li=cLiens(ps),d=new Set(ps.map(p=>p.role)).size;
  return {v:Math.round(clamp(avg(li.map(x=>x.s))+(d===3?18:d===2?8:0)+(asst||4)*.6,0,100)),li,d}}
/* sélection automatique : les 3 meilleurs joueurs (en privilégiant le collectif à note égale) et le meilleur staff de chaque rôle */
function cAuto(seul){const P=CS.col.filter(c=>c.t==='p').sort((a,b)=>cNote(b)-cNote(a));
  for(const r of CRK)if(!seul||!CS.eq.s[r]||!cU(CS.eq.s[r])){const s=CS.col.filter(c=>c.t==='s'&&cS(c).role===r).sort((a,b)=>cNote(b)-cNote(a))[0];CS.eq.s[r]=s?s.u:null}
  if(!seul||CS.eq.p.some(x=>!x||!cU(x))){const cn=cCoachNat(),top=P.slice(0,10);let best=null,bs=-1;
    for(let i=0;i<top.length;i++)for(let j=i+1;j<top.length;j++)for(let k=j+1;k<top.length;k++)for(const o of CPERM){const t=o.map(x=>[top[i],top[j],top[k]][x]),ps=t.map(cP),ch=cChimie(ps,cn),sc=ps.reduce((s,p,x)=>s+p.o-(cPoste(p,x)||p.tier==="legende"?0:4),0)+cChTot(ch)*1.2;if(sc>bs){bs=sc;best=t}}
    if(best)CS.eq.p=best.map(c=>c.u);else CS.eq.p=[0,1,2].map(i=>P[i]?P[i].u:null)}}
function cCoachNat(){const c=cEqS('coach');return c?cS(c).nat:null}
function cEquipe(){const ps=cEqP().map(cP),sk=r=>{const c=cEqS(r);return c?cS(c).skill:4};const coll=cColl(ps,sk('assistant')),pp=CS.eq.p.map(u=>u&&cU(u)?cP(cU(u)):null),cn=cCoachNat(),ch=cChimie(pp,cn);
  return {ps,pp,ch,chT:cChTot(ch),cn,coll,note:ps.length?Math.round(avg(ps.map(p=>p.o))):0,sk:{coach:sk('coach'),assistant:sk('assistant'),analyst:sk('analyst'),psy:sk('psy')},ok:ps.length===3}}

/* ---------- match : un mini-monde au format de la carrière, branché le temps du match ---------- */
function cSideW(W,id,sd){const t={id,name:sd.name,short:sd.short,col:sd.col,region:'EU',rep:50,roster:[],starters:[],role:{},tac:{tempo:1,press:1,boost:1,style:sd.sty||'mix',demo:1,kick:'std'},staffQ:sd.sk.coach,staff:{coach:null,assistant:null,analyst:null,psy:null,scouts:[]},pts:{sp:0,ss:0}};
  for(const r of CRK){const sid=id+r;W.staff[sid]={id:sid,role:r,skill:sd.sk[r],judge:sd.sk[r],team:id};t.staff[r]=sid}
  const ch=cChimie(sd.ps,sd.cn).map(x=>x.v);t.chim=ch;
  const ids=sd.ps.map((b,i)=>{const pid=id+'_'+i,a={...b.a},an=sd.sk.analyst*.04,ps=sd.sk.psy*.04,cb=ch[i]*.2;a.lec+=an;a.rot+=an;a.def+=an;a.sgf+=ps;a.cst+=ps;for(const k of AK)a[k]=Math.min(20.5,a[k]+cb);
    W.players[pid]={id:pid,name:b.name,nat:b.nat,region:b.reg,role:b.role,a,pot:10,age:22,team:id,mor:clamp(52+sd.sk.psy*2.2,5,100),fat:8,tilt:8,traits:[],chem:{},nz:AK.map(()=>0),ss:{gp:0,g:0,as:0,sv:0,sh:0,mvp:0},car:{gp:0,g:0,t:0}};return pid});
  for(let i=0;i<3;i++)for(let j=i+1;j<3;j++){const c=clamp(20+(ch[i]+ch[j])*10+sd.sk.assistant,0,100);W.players[ids[i]].chem[ids[j]]=c;W.players[ids[j]].chem[ids[i]]=c}
  t.roster=ids.slice();t.starters=ids.slice();W.teams[id]=t;return t}
function cWith(W,fn){const S0=S;S=W;try{return fn()}finally{S=S0}}
/* chaque match a sa propre graine (m.seed) : mêmes équipes + même graine = même match, but pour but et action pour action.
   C'est ce qui permettra de jouer en ligne en n'échangeant que les deux équipes et la graine. */
function cMs(m,fn){const sv=seed;seed=m.seed;try{return fn()}finally{m.seed=seed;seed=sv}}
function cSimule(a,b,ms){const W={v:1,season:1,week:0,teams:{},players:{},staff:{},know:{},names:{},watch:[],inbox:[],nid:1,user:'cA'};
  const A=cSideW(W,'cA',a),B=cSideW(W,'cB',b),m={seed:ms};
  return cMs(m,()=>cWith(W,()=>{const g=new Game(mkSide(A,{}),mkSide(B,{}));const ev=[];let e;while(!g.done&&(e=g.step()))ev.push([e.kind,e.side,e.goal,e.sub||'',e.t,e.vs]);postGame(g,{});
    return {sc:[...g.sc],ev,mvp:g.mvp?g.mvp.p.name:null,notes:g.s.map(sd=>sd.pl.map(x=>x.rt))}}))}
function cMonSide(){const e=cEquipe();return {name:PROF.ps||'Mon équipe',short:(PROF.ps||'MOI').slice(0,4).toUpperCase(),col:['#ffb21f','#5a2a00'],ps:e.pp.filter(Boolean),sk:e.sk,sty:CS.sty,cn:e.cn}}
/* adversaire de division : 3 cartes autour de la note visée, parfois un trio du même club */
const CPSEU=['Turbo','Nitro','Kaz','Mika','Zed','Orion','Pixel','Rook','Sly','Vega','Juno','Blitz','Echo','Fawk','Gizmo','Haze','Ivy','Jett','Koda','Lux'];
function cAdv(d){return cR(()=>{const P=cPool(),tg=56+(10-d)*3.6;let ps;
  if(rnd()<.35){const cl={};for(const p of P.pl)if(p.club)(cl[p.club]=cl[p.club]||[]).push(p);const ok=Object.values(cl).filter(l=>l.length>=3&&Math.abs(avg(l.slice(0,3).map(p=>p.o))-tg)<5);if(ok.length)ps=pick(ok).slice(0,3).map(p=>({k:p.k,v:''}))}
  if(!ps){let w=5,l=[];while(l.length<6&&w<40){l=P.pl.filter(p=>Math.abs(p.o-tg)<=w);w+=3}const pk=[];while(pk.length<3&&l.length){const x=l.splice(Math.floor(rnd()*l.length),1)[0];pk.push(x)}ps=pk.map(p=>({k:p.k,v:''}))}
  if(d<=3&&rnd()<.5)ps[ri(0,2)].v=rnd()<.8?'feu':'mondial';
  const sk={};for(const r of CRK)sk[r]=clamp(Math.round(3+(10-d)*1.6+gauss()),3,20);const cn=rnd()<.25+(10-d)*.05?cP(pick(ps)).nat:null;
  const nm=pick(CPSEU)+pick(['','_77','RL','x','Pro','42','GG','.exe']),h=ri(0,359);
  return {name:nm,short:nm.slice(0,4).toUpperCase(),col:[`hsl(${h} 70% 50%)`,`hsl(${(h+30)%360} 60% 22%)`],c:ps,sk,cn,sty:pick(['pass','mix','solo','aer'])}})}
const cAdvSide=a=>{const ps=a.c.map(cP).filter(Boolean);return {name:a.name,short:a.short,col:a.col,ps:a.ami?ps:cPlace(ps,a.cn),sk:a.sk,sty:a.sty,cn:a.cn||null}};
/* code d'équipe : ce qu'il faut pour rejouer l'équipe d'un ami chez soi (cartes, staff, style), rien d'autre */
function cCode(){const e=cEquipe();const o={n:PROF.ps||'Ami',c:CS.eq.p.map(u=>cU(u)).filter(Boolean).map(c=>c.ev?[c.k,c.v||'',c.ev]:[c.k,c.v||'']),s:CRK.map(r=>{const c=cEqS(r);return c?c.k:''}),y:CS.sty};
  return 'RLMC1.'+btoa(unescape(encodeURIComponent(JSON.stringify(o))))}
function cDecode(txt){try{const s=String(txt||'').trim();if(!s.startsWith('RLMC1.'))return null;const o=JSON.parse(decodeURIComponent(escape(atob(s.slice(6)))));const P=cPool();
  if(!Array.isArray(o.c)||o.c.length!==3||!o.c.every(x=>P.P[x[0]]&&(!x[1]||CSPE[x[1]])))return null;const sk={};CRK.forEach((r,i)=>{const b=P.ST[(o.s||[])[i]];sk[r]=b&&b.role===r?b.skill:4});
  const n=String(o.n||'Ami').slice(0,16);return {name:n,short:n.slice(0,4).toUpperCase(),col:['#3df5ff','#0b3a4a'],c:o.c.map(x=>({k:x[0],v:x[1]||'',ev:Math.max(0,Math.min(CEVMAX,Math.round(+x[2]||0)))})),sk,sty:CSTY.some(y=>y[0]===o.y)?o.y:'mix',cn:(P.ST[(o.s||[])[0]]||{}).nat||null,ami:1}}catch(e){return null}}

function cMatch(adv,mode,direct,mien){if(!mien&&!cEquipe().ok){toast('Il faut 3 joueurs dans votre équipe.');CX.tab='equipe';render();return}
  const W={v:1,season:1,week:0,teams:{},players:{},staff:{},know:{},names:{},watch:[],inbox:[],nid:1,user:'cA'};
  const A=cSideW(W,'cA',mien||cMonSide()),B=cSideW(W,'cB',cAdvSide(adv));
  const m={W,A,B,adv,mode,feed:[],ev:null,speed:CX.speed||1,seed:cR(()=>Math.floor(rnd()*2147483646)+1)};m.ms=m.seed;cTacInit(m);
  const g=m.g=cMs(m,()=>cWith(W,()=>new Game(mkSide(A,{}),mkSide(B,{}))));CX.m=m;
  if(direct){m.direct=1;cMs(m,()=>{while(!g.done)g.step()});cFin();return}
  CX.view='match';render()}
/* match en direct (étape 8) : L = {hcode, icode, hps, ips, seed, moi} ; les deux joueurs construisent les deux équipes
   depuis les mêmes codes, hôte en premier, avec la même graine : ils voient exactement le même match. */
function cMatchLive(L){const A0=cDecode(L.hcode),B0=cDecode(L.icode);if(!A0||!B0){toast('Équipe de l’adversaire illisible.');return false}
  const nm=(o,n,col)=>Object.assign(o,{name:String(n||'Manager').slice(0,16),short:String(n||'MGR').slice(0,4).toUpperCase(),col});
  nm(A0,L.hps,['#ffb21f','#5a2a00']);nm(B0,L.ips,['#3df5ff','#0b3a4a']);
  const W={v:1,season:1,week:0,teams:{},players:{},staff:{},know:{},names:{},watch:[],inbox:[],nid:1,user:'cA'};
  const A=cSideW(W,'cA',cAdvSide(A0)),B=cSideW(W,'cB',cAdvSide(B0));
  const m={W,A,B,adv:L.moi?A0:B0,mode:'direct',moi:L.moi?1:0,feed:[],ev:null,speed:1,seed:L.seed};m.ms=m.seed;cTacInit(m);if(typeof lkInit==='function')lkInit(m);
  m.g=cMs(m,()=>cWith(W,()=>new Game(mkSide(A,{}),mkSide(B,{}))));CX.m=m;modal('');try{SND.init()}catch(e){}UI.menu='multi';CX.view='match';render();return true}
/* consignes pendant le match (étape 9) : plan de jeu, style d'attaque, démos. En solo elles s'appliquent tout de suite ;
   en direct elles passent par l'hôte (lkDemande, js/enligne.js) pour tomber à la même action sur les deux écrans. */
function cTacInit(m){const t=(m.moi?m.B:m.A).tac;m.vis={plan:'equ',style:t.style,demo:t.demo};m.att=0}
function cPas(m){if(m.lk&&typeof lkAvant==='function')lkAvant(m);return m.g.step()}
const cPatch=(k,v)=>k==='plan'?{...CPLAN.find(x=>x[0]===v)[2]}:k==='style'?{style:v}:{demo:+v};
function cConsTxt(p){const pl=p.tempo!=null&&CPLAN.find(x=>['tempo','press','boost'].every(k=>p[k]===x[2][k])),st=p.style!=null&&CSTY.find(x=>x[0]===p.style);
  return [pl&&'plan '+pl[1].toLowerCase(),st&&'style '+st[1].toLowerCase(),p.demo!=null&&CDEMO[p.demo]&&'démos '+CDEMO[p.demo][1].toLowerCase()].filter(Boolean).join(', ')}
function cApplique(m,side,p){Object.assign(m.g.s[side].tac,p);if(side!==(m.moi||0))return;m.att=Math.max(0,m.att-1);cTacMaj(m);
  const f=$('#cxFeed');if(f){const d=document.createElement('div');d.className='tc';d.textContent='Consigne en place : '+cConsTxt(p)+'.';f.prepend(d);while(f.children.length>5)f.lastChild.remove()}}
function cConsigne(m,k,v){if(!m||m.res||m.g.done||!m.vis||m.vis[k]===v)return;m.vis[k]=v;const p=cPatch(k,v);m.att++;
  if(m.lk&&typeof lkDemande==='function')lkDemande(m,p);else cApplique(m,m.moi||0,p);cTacMaj(m)}
function cTacHtml(m){const v=m.vis,sg=(k,L)=>`<div class="seg">${L.map(([x,n])=>`<button class="${v[k]===x?'on':''}" data-x="cons" data-k="${k}" data-v="${x}" aria-pressed="${v[k]===x}">${n}</button>`).join('')}</div>`;
  return `<div class="row"><b>${ic('target',16)} Consignes</b><span class="sp"></span><span class="tiny ${m.att?'warn':'mute kx-tk'}">${m.att?'Envoyée : appliquée à la prochaine action':'Touches ← → : plan de jeu'}</span></div>
  <div class="tiny mute">Plan de jeu</div>${sg('plan',CPLAN)}<div class="tiny mute">Style d’attaque</div>${sg('style',CSTY)}<div class="tiny mute">Démos</div>${sg('demo',CDEMO)}`}
function cTacMaj(m){const el=$('#cxTac');if(el&&!el.hidden)el.innerHTML=cTacHtml(m)}
function cTacOuvre(o){const el=$('#cxTac'),b=$('[data-x=tacp]');if(!el)return;el.hidden=o==null?!el.hidden:!o;if(b)b.setAttribute('aria-expanded',!el.hidden);if(!el.hidden)el.innerHTML=cTacHtml(CX.m)}
function cFin(){const m=CX.m;if(!m||m.res)return;cancelAnimationFrame(m.raf);const g=m.g;cMs(m,()=>{while(!g.done)cPas(m);cWith(m.W,()=>postGame(g,{}))});if(m.lk&&typeof lkFin==='function')lkFin(m);try{VOX.stop();if(!m.direct)SND.end(g)}catch(e){}
  const me=m.moi||0,sc=[g.sc[me],g.sc[1-me]],win=sc[0]>sc[1],d=CS.div;let gain=0,msg=[];
  CS.st[win?'w':'l']++;CS.st.bp+=sc[0];CS.st.bc+=sc[1];
  if(m.mode==='div'){cTick();gain=win?300+(10-d)*70:120+(10-d)*20;CS.adv=null;const p0=CS.sem.pts;
    if(win){CS.serie++;const st=CS.serie>=3?2:1;CS.pal+=st;CS.sem.pts+=3;CS.sem.v++;if(st>1)msg.push(`Série de ${CS.serie} victoires : +2 paliers.`);
      if(d>0&&CS.pal>=CPAL){CS.div--;CS.pal=0;const pk=d>=6?'argent':'or';CS.sac.push(pk);msg.push(CS.div?`Montée en division ${CS.div} ! ${cPk(pk).n} offert.`:`Bienvenue en Élite ! ${cPk(pk).n} offert.`)}}
    else{CS.serie=0;if(CS.pal>0)CS.pal--;else if(d>0)msg.push('Point de contrôle : vous restez en '+cDivN(d).toLowerCase()+'.')}
    for(const x of CSEM)if(p0<x&&CS.sem.pts>=x)msg.push(`${x} points cette semaine : récompense ${x===CSEM[0]?'de base':'améliorée'} débloquée (donnée jeudi).`);
    if(win){const q0=CS.qual||0;CS.qual=Math.min(CQ.max,q0+CQ.gain);if(CS.qual>q0)msg.push(`+${CS.qual-q0} points de qualification pour la coupe du week-end (${CS.qual}/${CQ.prix}).`)}}
  else if(m.mode==='draft'){const x=CS.draft;if(x&&x.etape==='jeu'){x.adv=null;if(win)x.v++;msg.push(win?(x.v>=CDR.n?'Draft remportée : 4 victoires sur 4 !':`Qualifié pour ${CDR.tours[x.v]}.`):`Éliminé en ${CDR.tours[x.v].toLowerCase()}.`);if(!win||x.v>=CDR.n)msg.push(...cDraftFin())}}
  else if(m.mode==='coupe'){const c=CS.cup;gain=win?250:80;if(c&&!c.fin){c[win?'v':'d']++;c.adv=null;c.essai=0;msg.push(`Coupe du week-end : ${c.v} V – ${c.d} D.`);if(c.v+c.d>=CQ.n)msg.push(...cCupFin())}}
  else gain=win?150:50;
  if(m.mode!=='draft')msg.push(...cEvoMatch(g.s[me],win));
  cTick();const tiers={};{const e=cEquipe(),tn={};for(const p of e.pp)if(p)tn[p.name]=p.tier==='rare'?'or':p.tier;for(const x of g.s[me].pl){const t=tn[x.p.name];if(t&&x.st.g)tiers[t]=(tiers[t]||0)+x.st.g}}
  const xm=cXp(m.mode==='div'||m.mode==='coupe'||m.mode==='draft'?(win?120:60):(win?60:30),true);
  msg.push(...cObjEv({mode:m.mode,win,sc,chT:cEquipe().chT,bt:tiers,serie:CS.serie,promo:CS.div<d}),...xm.msg);
  CS.cr+=gain;CS.hist.unshift({a:m.adv.name,sc,ami:m.mode==='ami'||m.mode==='direct',direct:m.mode==='direct'?1:0,coupe:m.mode==='coupe'?1:0,draft:m.mode==='draft'?1:0,d,ms:m.ms});if(CS.hist.length>12)CS.hist.length=12;
  m.res={win,sc,gain,msg,xp:xm.n,mvp:g.mvp?g.mvp.p.name:null,stats:g.s[me].pl.map(x=>({n:x.p.name,g:x.st.g,as:x.st.as,sv:x.st.sv,rt:x.rt}))};
  cSave();if(typeof elPublier==='function')elPublier(true);if(m.mode==='direct'&&typeof lvFermer==='function')lvFermer(true);CX.view='fin';render()}
function cLoop(ts){const m=CX.m;if(UI.menu!=='multi'||CX.view!=='match'||!m){try{VOX.stop()}catch(e){}return}const cv=$('#cv');if(!cv)return;
  if(m.lk)lkPing(m);
  if((!m.ev||ts-m.t0>=m.dur)&&!m.g.done&&(!m.lk||lkPret(m))){const ev=cMs(m,()=>cPas(m));if(!ev){cFin();return}const sp=m.speed*(m.lk?lkRattrape(m):1);m.ev=ev;m.t0=ts;m.dur=ev.dur*1000/(3*sp)*(ev.kind==='goal'?2.4:1);
    if(ev.kind==='kick'&&G3.ok)m.dur=Math.max(m.dur,(RD.reset||RD.first?3400:1800)/sp);RD.spd=sp;try{ev.cast=castLines(m.g,ev)}catch(e){}try{SND.say(ev)}catch(e){}
    rdEvent(ev,m.dur,ts);if(ev.kind==='goal'&&G3.ok)m.dur=RD.bdur+(sp<4?1300+3100/.55+600:1600);m.feed.push(ev);cHud(ev);
    if(m.g.done){m.end=ts+m.dur}}
  if(m.end&&ts>=m.end){cFin();return}
  {const at=$('#cxAtt');if(at)at.hidden=!(m.lk&&m.lk.att&&Date.now()-m.lk.att>700)}
  rdFrame(cv,ts);m.raf=requestAnimationFrame(cLoop)}
function cHud(ev){const a=$('#cxA');if(a){a.textContent=ev.sc[0];$('#cxB').textContent=ev.sc[1];$('#cxClk').textContent=ev.tEnd>300?'+'+fmtT(ev.tEnd-300):fmtT(300-ev.tEnd);$('#cxOt').textContent=CX.m.g.ot?'PROLONGATION':''}
  const f=$('#cxFeed');if(f){const d=document.createElement('div');if(ev.goal>=0)d.className=ev.goal===0?'gb':'go2';const l=ev.cast&&ev.cast.find(x=>!x.c);d.textContent=l?l.txt:ev.txt;f.prepend(d);while(f.children.length>5)f.lastChild.remove()}
  const bn=$('#cxBan');if(bn&&ev.kind==='goal'){bn.innerHTML=`<div class="${ev.goal===0?'b':'o'}">BUT !<span>${esc(ev.act?ev.act.p.name:'')}</span></div>`;const el=bn.firstChild;setTimeout(()=>{if(el.parentNode)el.remove()},2400)}}

/* ---------- affichage des cartes ---------- */
/* drapeaux dessinés (formes simples), repli sur le code du pays */
const CFLAG={FR:['v','#1f4fa8','#fff','#e0343c'],BE:['v','#111','#f6d023','#e0343c'],IT:['v','#1d9a4b','#fff','#d5303a'],IE:['v','#1d9a5b','#fff','#f08a32'],PE:['v','#d5303a','#fff','#d5303a'],CA:['v','#d5303a','#fff','#d5303a','dot','#d5303a'],PT:['v','#1d7a3b','#d5303a','#d5303a'],
  DE:['h','#111','#d5303a','#f3c81e'],NL:['h','#b5262f','#fff','#274b9c'],HU:['h','#c8363f','#fff','#3f8a54'],PL:['h','#fff','#fff','#d5303a'],ES:['h','#c8242c','#f5c518','#c8242c'],AR:['h','#74acdf','#fff','#74acdf','dot','#f3b91e'],YE:['h','#c8242c','#fff','#111'],EG:['h','#c8242c','#fff','#111','dot','#c9a227'],KW:['h','#1d8a4b','#fff','#c8242c'],TH:['h','#c8242c','#2a3d8f','#c8242c'],CL:['h','#fff','#fff','#d5303a','dot','#2a4da0'],AE:['h','#1d8a4b','#fff','#111'],ZA:['h','#d5303a','#1d8a4b','#2a3d9a'],MY:['h','#c8242c','#fff','#22368a','dot','#f3c81e'],
  DK:['x','#c8242c','#fff'],SE:['x','#1b68a8','#f6cc1b'],NO:['x','#c22a35','#22408a'],CH:['p','#d5303a','#fff'],GB:['u','#22337a','#fff','#c8242c'],US:['s','#b5262f','#fff','#2a3a78'],
  BR:['d','#1d9a4b','#f6d023','#22408a'],JP:['d','#fff','#fff','#c8242c'],SA:['d','#1a7a45','#1a7a45','#fff'],MA:['d','#c22a35','#c22a35','#1d8a4b'],TR:['d','#d5303a','#d5303a','#fff'],AU:['d','#22337a','#22337a','#fff'],NZ:['d','#22337a','#22337a','#d5303a']};
function cDrapeau(n){const f=CFLAG[n];if(!f)return n&&n!=='—'?`<span class="kc-fl kc-flt">${esc(n)}</span>`:'<span class="kc-fl kc-flt">·</span>';const [t,a,b,c]=f;let g='';
  if(t==='v')g=`<rect width="10" height="20" fill="${a}"/><rect x="10" width="10" height="20" fill="${b}"/><rect x="20" width="10" height="20" fill="${c}"/>`;
  else if(t==='h')g=`<rect width="30" height="7" fill="${a}"/><rect y="6.6" width="30" height="7" fill="${b}"/><rect y="13.3" width="30" height="6.7" fill="${c}"/>`;
  else if(t==='x')g=`<rect width="30" height="20" fill="${a}"/><path d="M0 10h30M11 0v20" stroke="${b}" stroke-width="4"/>`;
  else if(t==='p')g=`<rect width="30" height="20" fill="${a}"/><path d="M9 10h12M15 4v12" stroke="${b}" stroke-width="4"/>`;
  else if(t==='u')g=`<rect width="30" height="20" fill="${a}"/><path d="M0 0l30 20M30 0L0 20" stroke="${b}" stroke-width="3"/><path d="M0 10h30M15 0v20" stroke="${b}" stroke-width="6"/><path d="M0 10h30M15 0v20" stroke="${c}" stroke-width="3"/>`;
  else if(t==='s')g=`<rect width="30" height="20" fill="${b}"/><path d="M0 1.5h30M0 7.2h30M0 12.9h30M0 18.6h30" stroke="${a}" stroke-width="2.9"/><rect width="13" height="10.5" fill="${c}"/>`;
  else g=`<rect width="30" height="20" fill="${a}"/>${n==='BR'?`<path d="M15 3l11 7-11 7L4 10z" fill="${b}"/>`:''}<circle cx="${n==='AU'||n==='NZ'?21:15}" cy="10" r="${n==='BR'?3.6:4.4}" fill="${c}"/>`;
  if(f[4]==='dot')g+=`<circle cx="15" cy="10" r="2.6" fill="${f[5]}"/>`;
  return `<svg class="kc-fl" viewBox="0 0 30 20" role="img" aria-label="${esc(n)}">${g}</svg>`}
/* portrait de carte : le visage dessiné du jeu, détouré (sans son fond rond) pour se poser sur la carte */
/* portrait de la carte : visage réaliste (img/visages, #139) choisi par l'id de la carte, le même pour tous les joueurs
   et indépendant de la carrière ; sinon (visages coupés dans les réglages) le dessin automatique */
const cVis=id=>typeof visOn==='function'&&visOn()&&typeof NVIS==='number'?hsh('v'+id)%NVIS+1:0;
const cBuste=(id,col)=>{const n=!FIMG[id]&&cVis(id);if(n)return `<span class="avw sq kc-ph"><img src="img/visages/${String(n).padStart(3,'0')}.webp" alt="" loading="lazy"></span>`;
  return face(id,col,100,1).replace(/<rect width="100" height="100"[^>]*\/>\s*<circle[^>]*\/>/,'')};
/* silhouette de carte (viewBox 100×140) : épaules douces en haut, pointe arrondie en bas. Sert de masque et de liseré. */
const CFORME='M10 6Q10 2 16 2L84 2Q90 2 90 6L90 7Q90 9 93 9L96 9Q99 9 99 13L99 111Q99 119 91 123L56 137.6Q50 140 44 137.6L9 123Q1 119 1 111L1 13Q1 9 4 9L7 9Q10 9 10 7Z';
const CCADRE=`<svg class="kc-cadre" viewBox="0 0 100 140" preserveAspectRatio="none" aria-hidden="true"><path d="${CFORME}"/></svg>`;
function carteHtml(c,sz,attrs){sz=sz||'m';attrs=attrs||'';
  if(!c)return `<div class="kc kc-${sz} kc-vide" ${attrs}><div class="kc-b">${CCADRE}<span class="kc-plus">+</span></div></div>`;
  const nv=c.nw?'<span class="kc-new" title="Nouvelle carte">Nouveau</span>':'';
  if(c.t==='s'){const s=cS(c);if(!s)return '';const [rn,ik]=CROLE[s.role];
    return `<div class="kc kc-${sz} k-${s.tier} kc-staff" ${attrs}><div class="kc-b"><div class="kc-plis"></div><div class="kc-por">${cBuste('s'+s.k,['#2b3344','#11161f'])}</div>${CCADRE}
    <div class="kc-col"><b class="kc-o">${s.o}</b><span class="kc-r">${ic(ik,16)}</span></div>
    <div class="kc-bas"><div class="kc-nm">${esc(s.name)}</div><div class="kc-sf"><b>${rn}</b><span>Niveau ${s.skill}/20</span></div><div class="kc-ico">${cDrapeau(s.nat)}</div></div>${nv}<div class="kc-reflet"></div></div></div>`}
  const p=cP(c);if(!p)return '';
  return `<div class="kc kc-${sz} k-${p.tier}" ${attrs}><div class="kc-b"><div class="kc-plis"></div><div class="kc-por">${cBuste('k'+p.k,p.col)}</div>${CCADRE}
  <div class="kc-col"><b class="kc-o">${p.o}</b><span class="kc-r">${p.role}</span></div>
  <div class="kc-bas"><div class="kc-nm">${esc(p.name)}</div>
  <div class="kc-st">${p.st.map(([k,v])=>`<span>${k}<b>${v}</b></span>`).join('')}</div>
  <div class="kc-ico">${cDrapeau(p.nat)}<span class="kc-cl">${crest({id:'kc:'+p.sh,name:p.club||'Agent libre',short:p.sh,col:p.col},40)}</span>${c.v?`<span class="kc-tag">${CSPE[c.v].n}</span>`:''}${c.ev?`<span class="kc-tag kc-evo" title="Carte évoluée : +${c.ev}">Évo +${c.ev}</span>`:''}</div></div>${nv}<div class="kc-reflet"></div></div></div>`}
const cTierChip=t=>`<span class="kchip k-${t}">${cTierLbl(t)}</span>`;
function cPackArt(pk,big){const col={bronze:'bronze',argent:'argent',or:'or',premium:'rare',staff:'argent',depart:'or',coupe:'mondial',legende:'legende'}[pk.id];
  return `<div class="kpack k-${col}${big?' big':''}"><span class="kpack-l">RL<b>MANAGER</b></span><span class="kpack-n">${esc(pk.n.replace('Pack ',''))}</span><span class="kpack-c">${pk.c.length} cartes</span></div>`}
function cChances(pk){let g=0,sp=0;for(const s of pk.c){if(s.t!=='p')continue;const tot=Object.values(s.q).reduce((a,b)=>a+b,0);const go=((s.q.or||0)+(s.q.rare||0))/tot;g=1-(1-g)*(1-go);sp=1-(1-sp)*(1-(s.sp||0))}
  return `Au moins un Or : ${Math.round(g*100)} % · spéciale : ${sp?Math.max(1,Math.round(sp*100))+' %':'non'}`}

/* ---------- écrans ---------- */
function renderCartes(){cLoad();cPool();cTick();document.documentElement.style.setProperty('--club','#b06cff');
  if(CX.view==='match'&&CX.m&&!CX.m.res){cMatchView();return}
  if(CX.view==='fin'&&CX.m&&CX.m.res){cFinView();return}
  CX.view='hub';
  const n=CS.sac.length,T=[['equipe','Équipe','squad'],['packs','Packs','shop'],['defis','Défis','swap'],['collec','Collection','star'],['jouer','Jouer','play'],['obj','Objectifs','target']];
  const corps={equipe:cVEquipe,packs:cVPacks,defis:cVDefis,collec:cVCollec,jouer:cVJouer,obj:cVObj}[CX.tab]();
  $('#app').innerHTML=`<div class="accueil kx">${'<div class="acc-fond"><canvas id="cv"></canvas></div><div class="acc-voile"></div>'}
  <header class="kx-h"><button class="btn g" data-x="retour">← Accueil</button><div class="kx-t"><span class="acc-logo">RL<b>MANAGER</b></span><span class="kx-mode">Multijoueur · Mode Cartes</span></div>
  <div class="kx-pills"><span class="kx-pill">${ic('star',16)} ${cDivN(CS.div)}</span><span class="kx-pill cr" id="kxCr">${CS.cr.toLocaleString('fr-FR')} cr</span><span class="kx-pill">${plogo(PROF.logo,22)} ${esc(PROF.ps||'Manager')}</span></div></header>
  <nav class="kx-tabs" role="tablist">${T.map(([k,l,i],j)=>`<button role="tab" aria-selected="${CX.tab===k}" class="${CX.tab===k?'on':''}" data-x="tab" data-v="${k}">${ic(i,18)} ${l}${k==='packs'&&n?` <span class="n">${n}</span>`:''}${k==='jouer'&&CS.recs.length?` <span class="n">!</span>`:''}<kbd>${j+1}</kbd></button>`).join('')}</nav>
  <main class="kx-m">${corps}</main>${CX.open?cOpenHtml():''}</div>`;
  sizeCanvas();startDemo()}
function cVEquipe(){const e=cEquipe(),pc=CS.eq.p.map(u=>u&&cU(u));
  const slots=pc.map((c,i)=>{const h=e.ch[i],hp=c&&!h.ok;return `<div class="kx-slot s${i}">${carteHtml(c,'l',`data-x="choix" data-v="p${i}" role="button" tabindex="0" aria-label="${CPOS[i].n} : ${c?'changer '+esc(cP(c).name):'choisir un joueur'}"`)}
    <div class="kx-pos${hp?' hp':''}"><b>${CPOS[i].n}</b>${c?cDia(h.v):''}${hp?'<span>Hors poste</span>':''}</div></div>`}).join('');
  const st=CRK.map(r=>{const c=cEqS(r);return `<div class="kx-sslot"><div class="tiny mute">${CROLE[r][0]}</div>${carteHtml(c,'s',`data-x="choix" data-v="${r}" role="button" tabindex="0" aria-label="${CROLE[r][0]}"`)}</div>`}).join('');
  const li=e.pp.map((p,i)=>p?`<li>${cDia(e.ch[i].v)} <b>${esc(p.name)}</b> <span class="mute">(${CPOS[i].n.toLowerCase()})</span> : ${e.ch[i].w.length?e.ch[i].w.join(', '):'aucun lien'}</li>`:'').join('');
  const eff=CRK.map(r=>`<li>${ic(CROLE[r][1],16)} <b>${CROLE[r][0]}</b> (niveau ${e.sk[r]}) : ${CROLE[r][2].toLowerCase()}</li>`).join('');
  return `<div class="kx-eq"><section class="kx-terrain" aria-label="Titulaires">${slots}<div class="kx-staffrow">${st}</div></section>
  <aside class="kx-pan"><div class="kx-kpis"><div><span>Note d’équipe</span><b>${e.note||'–'}</b></div><div><span>Chimie</span><b class="${e.chT>=6?'good':e.chT<3?'bad':''}">${e.ok?e.chT+'<small>/9</small>':'–'}</b><i style="--p:${e.chT/9*100}%"></i></div></div>
  <h3>Chimie des titulaires</h3><ul class="kx-li">${li||'<li class="mute">Placez 3 joueurs pour voir leur chimie.</li>'}</ul>
  <p class="tiny mute">De 0 à 3 points par joueur, seulement à son poste (Soutien : PM, EL, PO · Attaque : FI, EL, PO · Défense : AN, PO). Chaque coéquipier du même club +1, chaque coéquipier du même pays +1, les trois de la même région +1, entraîneur du même pays +1. Les Légendes ont toujours 3. Chaque point améliore toutes les stats du joueur en match et rend les passes plus fiables.</p>
  <h3>Style de jeu</h3>${`<div class="seg">${CSTY.map(([v,n])=>`<button class="${CS.sty===v?'on':''}" data-x="sty" data-v="${v}">${n}</button>`).join('')}</div>`}
  <h3>Staff</h3><ul class="kx-li">${eff}</ul>
  <div class="row"><button class="btn g" data-x="auto">${ic('bolt',16)} Équipe auto</button><button class="go" data-x="tab" data-v="jouer">Jouer ${ic('arrow',18)}</button></div></aside></div>`}
function cVPacks(){const sac=CS.sac.map((id,i)=>`<button class="kx-sac" data-x="ouvrir" data-v="${i}">${cPackArt(cPk(id))}<b>${esc(cPk(id).n)}</b><span class="go s">Ouvrir</span></button>`).join('');
  return `${sac?`<h2 class="kx-h2">Mes packs à ouvrir</h2><div class="kx-sacs">${sac}</div>`:''}<h2 class="kx-h2">Boutique de packs</h2>
  <div class="kx-packs">${CPACK.filter(p=>!p.cache).map(p=>`<div class="kx-pk">${cPackArt(p,1)}<div class="kx-pk-i"><h3>${esc(p.n)}</h3><p class="small">${esc(p.d)}</p><p class="tiny mute">${cChances(p)}</p>
  <button class="go" data-x="acheter" data-v="${p.id}" ${CS.cr<p.prix?'aria-disabled="true"':''}>${p.prix.toLocaleString('fr-FR')} cr</button></div></div>`).join('')}</div>
  <p class="small mute">Gagnez des crédits en match (division ou défi entre amis). Un doublon est revendu tout seul.</p>`}
function cVCollec(){const f=CX.f,P=CS.col.filter(c=>f==='tous'||(f==='staff'?c.t==='s':c.t==='p'&&(f==='joueurs'||(c.v?'spe':cP(c).tier==='rare'?'or':cP(c).tier)===f)));
  P.sort((a,b)=>(a.t===b.t?0:a.t==='p'?-1:1)||cNote(b)-cNote(a));const eq=new Set([...CS.eq.p,...Object.values(CS.eq.s)]);
  const F=[['tous','Toutes'],['joueurs','Joueurs'],['staff','Staff'],['bronze','Bronze'],['argent','Argent'],['or','Or'],['spe','Spéciales']];
  return `<div class="kx-colh"><div class="seg">${F.map(([v,n])=>`<button class="${f===v?'on':''}" data-x="filtre" data-v="${v}">${n}</button>`).join('')}</div><span class="small mute">${CS.col.length} cartes · ${CS.col.filter(c=>c.t==='p').length} joueurs</span></div>
  <div class="kx-grid">${P.map(c=>`<div class="kx-gc${eq.has(c.u)?' eq':''}">${carteHtml(c,'m',`data-x="fiche" data-v="${c.u}" role="button" tabindex="0"`)}${eq.has(c.u)?'<span class="kx-tag">Dans l’équipe</span>':''}</div>`).join('')||'<p class="mute">Aucune carte ici. Ouvrez des packs !</p>'}</div>`}
function cVObj(){cObjTick();const P=CS.passe,t=cNow(),nv=P.nv,dans=ms=>{const j=Math.floor(ms/864e5),h=Math.floor(ms%864e5/36e5),mn=Math.floor(ms%36e5/6e4);return j?`${j} j ${h} h`:h?`${h} h ${mn} min`:`${mn} min`};
  const fd=CWK0+(cJour(t)+1)*864e5,fw=CWK0+(cWk(t)+1)*CWKMS,fs=CWK0+(CS.sais+1)*CSAIS*CWKMS;
  const pr=nv>=CPN?100:(P.xp-nv*CXPN)/CXPN*100;
  const track=[...Array(CPN)].map((_,i)=>{const n=i+1,r=cPasseRec(n),st=n<=nv?'ok':n===nv+1?'cur':'';return `<li class="kx-pn ${st}${r.pk?' pk':''}"><span class="tiny">Niv. ${n}</span>${r.pk?`<span class="kx-pkm m-${r.pk}">${ic('shop',20)}</span>`:`<b>${r.cr.toLocaleString('fr-FR')}</b><span class="tiny">crédits</span>`}${r.pk?`<span class="tiny">${esc(cPk(r.pk).n)}</span>`:''}${n<=nv?`<i class="kx-ok">${ic('star',12)}</i>`:''}</li>`}).join('');
  const liste=(L,D)=>L.map(o=>{const d=D.find(x=>x.id===o.id);return d?`<li class="kx-ob${o.ok?' ok':''}"><div><b>${esc(d.t)}</b><span class="tiny mute">+${d.xp} points de saison</span></div><div class="kx-obp"><span>${o.p}/${d.n}</span><i><u style="width:${o.p/d.n*100}%"></u></i></div></li>`:''}).join('');
  return `<div class="kx-objs"><section class="kx-box kx-passe"><div class="row" style="justify-content:space-between;align-items:flex-end"><div><div class="ctag cy">Passe de saison · saison ${CS.sais-(CS.sais0||CS.sais)+1}</div><h2>Niveau ${nv}<span class="small mute">/${CPN}</span></h2></div>
    <div class="kx-xp"><span class="small">${nv>=CPN?'Passe terminé !':`${P.xp-nv*CXPN}/${CXPN} points vers le niveau ${nv+1}`}</span><i><u style="width:${pr}%"></u></i><span class="tiny mute">Matchs aujourd’hui : ${P.j.xp}/${CXPJ} points · fin de saison dans ${dans(fs-t)}</span></div></div>
    <ol class="kx-track">${track}</ol>
    <p class="tiny mute">Chaque match rapporte des points de saison (victoire 120, défaite 60 ; défi entre amis 60 et 30), jusqu’à ${CXPJ} par jour. Les objectifs en rapportent en plus, sans limite. Les récompenses arrivent dès que le niveau est atteint ; le passe repart à zéro à chaque saison.</p></section>
  <section class="kx-box"><div class="row" style="justify-content:space-between"><h2>Objectifs du jour</h2><span class="tiny mute">nouveaux dans ${dans(fd-t)}</span></div><ul class="kx-obl">${liste(CS.obj.d,CODJ)}</ul></section>
  <section class="kx-box"><div class="row" style="justify-content:space-between"><h2>Objectifs de la semaine</h2><span class="tiny mute">nouveaux dans ${dans(fw-t)}</span></div><ul class="kx-obl">${liste(CS.obj.w,CODW)}</ul></section></div>`}
/* ---------- coupe du week-end (étape 10, comme la compétition du week-end des modes à cartes) ----------
   Qualification : 2 points par victoire de division (12 au plus). Entrée : 6 points, du vendredi au lundi 8 h UTC (9 h à Paris
   en hiver), une campagne par week-end. 10 matchs au plus ; l'adversaire dépend de votre division et de votre forme
   (victoires − défaites). Récompense selon le nombre de victoires, donnée au 10e match ou à la fermeture de la coupe.
   Pas de serveur pour l'instant : tout est calculé dans le navigateur, comme les divisions. */
const CQ={gain:2,max:12,prix:6,n:10,ouv:864e5,ferm:4*864e5};
const CCUP=[[0,400,[]],[2,1000,[]],[3,1500,['argent']],[5,3000,['or']],[7,5000,['premium']],[9,7000,['premium','coupe']],[10,10000,['premium','legende']]];
const cCupRec=v=>{let r=CCUP[0];for(const x of CCUP)if(v>=x[0])r=x;return {v,cr:r[1],pk:r[2].slice()}};
const cCupTxt=r=>[r.cr.toLocaleString('fr-FR')+' cr',...r.pk.map(x=>cPk(x).n)].join(' + ');
function cCupOuv(t){const o=(t-CWK0)%CWKMS;return o>=CQ.ouv&&o<CQ.ferm}
function cCupFin(){const c=CS.cup;if(!c||c.fin)return [];const r=cCupRec(c.v);c.fin=1;c.rec=r;CS.cr+=r.cr;CS.sac.push(...r.pk);
  return [`Coupe terminée avec ${c.v} victoire${c.v>1?'s':''} : ${cCupTxt(r)}${r.pk.length?' (packs dans l’onglet Packs)':''}.`]}
function cCupTick(){const c=CS.cup,t=cNow(),wk=cWk(t);if(!c)return [];if(!c.fin&&(c.wk!==wk||!cCupOuv(t)))return cCupFin();if(c.fin&&c.wk!==wk){CS.cup=null;cSave()}return []}
function cCupEntrer(){const t=cNow(),wk=cWk(t);cTick();if(!cCupOuv(t)||(CS.cup&&CS.cup.wk===wk)||(CS.qual||0)<CQ.prix)return;
  CS.qual-=CQ.prix;CS.cup={wk,v:0,d:0,adv:null};cSave();render()}
const cCupDiv=c=>clamp(CS.div-1-(c.v-c.d),0,10);
function cCupAdv(){const c=CS.cup;if(!c||c.fin)return null;const dv=cCupDiv(c);if(!c.adv){c.adv=cAdv(dv);cSave()}
  /* une équipe publiée par un autre manager remplace celle de l'ordinateur quand il y en a une (jouée par l'ordinateur) */
  if(!c.adv.enligne&&!c.essai&&typeof elAdversaire==='function'&&typeof EL!=='undefined'&&EL.etat==='on'){c.essai=1;const a=c.adv;
    elAdversaire(dv).then(o=>{if(o&&CS.cup===c&&c.adv===a&&!c.fin){c.adv=o;cSave();if(UI.menu==='multi'&&CX.tab==='jouer'&&CX.view==='hub')render()}})}
  return c.adv}
function cVCoupe(){const t=cNow(),wk=cWk(t),c=CS.cup&&CS.cup.wk===wk?CS.cup:null,ouv=cCupOuv(t),q=CS.qual||0;
  const w0=CWK0+wk*CWKMS,date=x=>new Date(x).toLocaleString('fr-FR',{weekday:'long',hour:'2-digit',minute:'2-digit'});
  const prochaine=ouv?w0+CQ.ferm:(t-w0<CQ.ouv?w0+CQ.ouv:w0+CWKMS+CQ.ouv);
  const ech=CCUP.map(([v,cr,pk])=>{const on=c&&c.v>=v;return `<li class="${on?'on':''}"><b>${v}</b><span>${cCupTxt({cr,pk})}</span></li>`}).join('');
  let corps;
  if(c&&!c.fin){const a=cCupAdv(),as=cAdvSide(a),an=Math.round(avg(as.ps.map(p=>p.o))),suiv=CCUP.find(x=>x[0]>c.v);
    corps=`<h2>${c.v} V – ${c.d} D <span class="small mute">match ${c.v+c.d+1}/${CQ.n}</span></h2>
    <div class="kx-cupm" aria-label="${c.v} victoires, ${c.d} défaites">${[...Array(CQ.n)].map((_,i)=>`<i class="${i<c.v?'v':i<c.v+c.d?'d':''}"></i>`).join('')}</div>
    <p class="small">${suiv?`Prochaine récompense à ${suiv[0]} victoires : <b>${cCupTxt({cr:suiv[1],pk:suiv[2]})}</b>.`:'Récompense maximale atteinte !'} <span class="mute">Ferme ${date(w0+CQ.ferm)}.</span></p>
    <div class="kx-vs"><div><div class="tiny mute">Vous</div><b class="d">${cEquipe().note||'–'}</b></div><span class="kx-vsx">VS</span><div><div class="tiny mute">${esc(a.name)}${a.enligne?' <span class="kx-enl">manager en ligne</span>':''}</div><b class="d">${an}</b><span class="tiny mute">${cDivN(cCupDiv(c))} · ${esc(CSTY.find(x=>x[0]===a.sty)[1])}</span></div></div>
    <div class="row"><button class="go" data-x="coupe" data-v="jouer">${ic('play',18)} Jouer le match de coupe</button><button class="btn g" data-x="coupe" data-v="direct">Résultat direct</button></div>`}
  else if(c){corps=`<h2>Coupe terminée : ${c.v} victoire${c.v>1?'s':''}</h2><p class="small">${ic('star',16)} Récompense reçue : <b>${cCupTxt(c.rec)}</b>.</p><p class="small mute">Prochaine coupe ${date(w0+CWKMS+CQ.ouv)}. Qualifiez-vous en gagnant des matchs de division.</p>`}
  else{const ok=q>=CQ.prix,manque=Math.ceil((CQ.prix-q)/CQ.gain);
    corps=`<h2>${ouv?'Ouverte':'Fermée'} <span class="small mute">${ouv?'jusqu’à '+date(prochaine):'ouvre '+date(prochaine)}</span></h2>
    <div class="kx-sem"><div class="row" style="justify-content:space-between"><b>Qualification : ${q}/${CQ.prix} points</b><span class="tiny mute">${CQ.gain} points par victoire de division</span></div><div class="kx-semb"><i style="width:${Math.min(100,q/CQ.prix*100)}%"></i><span style="left:100%" class="${ok?'on':''}">${CQ.prix}</span></div></div>
    ${ouv&&ok?`<button class="go" data-x="coupe" data-v="entrer">${ic('star',18)} Entrer dans la coupe (${CQ.prix} points)</button>`:`<p class="small mute">${ok?'Vous êtes qualifié : revenez dès l’ouverture.':`Encore ${manque} victoire${manque>1?'s':''} de division pour vous qualifier.`}</p>`}`}
  return `<section class="kx-box kx-cup"><div class="ctag cy">Coupe du week-end</div>${corps}
  <p class="tiny mute" style="margin-top:12px">Du vendredi au lundi, ${CQ.n} matchs au plus, une coupe par week-end. Plus vous gagnez, plus les adversaires sont forts.</p>
  <ol class="kx-cupr" aria-label="Récompenses selon les victoires">${ech}</ol></section>`}
/* ---------- draft (étape 11) ----------
   On paie l'entrée, on choisit un joueur parmi 5 pour chaque poste (Attaque, Soutien, Défense) puis un entraîneur parmi 4,
   et on joue jusqu'à 4 matchs à élimination contre des équipes de plus en plus fortes. L'équipe de draft disparaît à la fin :
   ses cartes ne vont pas dans la collection. Récompense selon le nombre de victoires. */
const CDR={prix:1500,n:4,tours:['Huitième de finale','Quart de finale','Demi-finale','Finale'],ordre:[1,0,2,'co'],ecart:[-5,-2,1,4],
  rec:[[0,300,[]],[1,800,[]],[2,1500,['argent']],[3,2500,['or']],[4,4000,['premium']]]};
const cDraftRec=v=>{const r=CDR.rec[Math.min(v,CDR.n)];return {v,cr:r[1],pk:r[2].slice()}};
/* 5 joueurs du poste i (ou 4 entraîneurs), surtout Or, parfois une spéciale ; jamais deux fois le même joueur */
function cDraftCh(x){const d=CS.draft,P=cPool(),pris=new Set(d.c.filter(Boolean).map(c=>c.k));return cR(()=>{const out=[];
  if(x==='co'){const l=P.st.filter(s=>s.role==='coach'),fort=l.filter(s=>s.o>=70);for(let i=0;i<20&&out.length<4;i++){const s=pick(rnd()<.6&&fort.length?fort:l);if(!out.some(c=>c.k===s.k))out.push({t:'s',k:s.k,v:''})}return out}
  const l=P.pl.filter(p=>CPOS[x].r.includes(p.role)&&!pris.has(p.k));
  for(let i=0;i<40&&out.length<5;i++){const tr=cTire({argent:15,or:55,rare:30}),lo=TIERLO[tr],hi=TIERHI[tr],m=l.filter(p=>p.o>=lo&&p.o<=hi&&!out.some(c=>c.k===p.k));if(!m.length)continue;
    const b=pick(m);let v='';if(rnd()<.1){const y=rnd();v=y<.7?'feu':y<.95||b.o<82?'mondial':'legende'}out.push({t:'p',k:b.k,v})}return out})}
function cDraftSide(){const d=CS.draft,ps=d.c.map(cP),co=d.co&&cS(d.co),cn=co?co.nat:null;
  return {name:(PROF.ps||'Draft').slice(0,16),short:(PROF.ps||'DRFT').slice(0,4).toUpperCase(),col:['#ffb21f','#5a2a00'],ps,sk:{coach:co?co.skill:8,assistant:12,analyst:12,psy:12},sty:CS.sty,cn}}
function cDraftEntrer(){if(CS.draft&&CS.draft.etape!=='fin'){cDraftModal();return}if(CS.cr<CDR.prix){toast(`Il faut ${CDR.prix.toLocaleString('fr-FR')} crédits pour entrer dans la draft.`);return}
  CS.cr-=CDR.prix;CS.draft={etape:'choix',n:0,c:[null,null,null],co:null,v:0,adv:null};CS.draft.ch=cDraftCh(CDR.ordre[0]);cSave();cDraftModal()}
function cDraftPrendre(j){const d=CS.draft;if(!d||d.etape!=='choix'||!d.ch[j])return;const x=CDR.ordre[d.n];if(x==='co')d.co=d.ch[j];else d.c[x]=d.ch[j];d.n++;
  if(d.n>=CDR.ordre.length){d.etape='jeu';d.ch=[];cSave();modal('');render();toast('Équipe de draft prête : place au huitième de finale !');return}
  d.ch=cDraftCh(CDR.ordre[d.n]);cSave();cDraftModal()}
function cDraftModal(){const d=CS.draft;if(!d||d.etape!=='choix')return;const x=CDR.ordre[d.n],co=x==='co',cn=co?null:(d.co?cS(d.co).nat:null);
  const prev=c=>{if(co)return '';const q=d.c.map(y=>y?cP(y):null);q[x]=cP(c);const v=cChimie(q,cn)[x].v;return `<div class="kx-pos">${cDia(v)}</div>`};
  const deja=[1,0,2].map(i=>d.c[i]?carteHtml(d.c[i],'s'):`<div class="kx-dvide">${CPOS[i].n}</div>`).join('')+(d.co?carteHtml(d.co,'s'):'<div class="kx-dvide">Entraîneur</div>');
  modal(`<div class="kx-choix kx-draft"><div class="row" style="justify-content:space-between"><h2>Draft · ${co?'Entraîneur':CPOS[x].n} <span class="small mute">choix ${d.n+1}/${CDR.ordre.length}${co?'':' ('+CPOS[x].r.join(', ')+')'}</span></h2><button class="btn g s" data-a="close">Plus tard</button></div>
  <p class="small mute">${co?'L’entraîneur donne +1 de chimie aux joueurs de son pays et renforce toute l’équipe.':'Choisissez un joueur : il joue à ce poste. Les losanges montrent sa chimie avec votre équipe actuelle.'}</p>
  <div class="kx-grid">${d.ch.map((c,j)=>`<div class="kx-gc">${carteHtml(c,'m',`data-x="dpick" data-v="${j}" role="button" tabindex="0"`)}${prev(c)}</div>`).join('')}</div>
  <div class="kx-dteam"><span class="tiny mute">Votre équipe</span><div class="row">${deja}</div></div></div>`)}
function cDraftAdv(){const d=CS.draft;if(!d||d.etape!=='jeu')return null;if(!d.adv){const no=Math.round(avg(d.c.map(c=>cP(c).o))),tg=no+CDR.ecart[d.v];d.adv=cAdv(clamp(Math.round(10-(tg-56)/3.6),0,10));cSave()}return d.adv}
function cDraftFin(){const d=CS.draft;if(!d||d.etape==='fin')return [];const r=cDraftRec(d.v);d.etape='fin';d.rec=r;CS.cr+=r.cr;CS.sac.push(...r.pk);
  return [`Draft terminée : ${d.v} victoire${d.v>1?'s':''}, ${cCupTxt(r)}${r.pk.length?' (packs dans l’onglet Packs)':''}.`]}
function cVDraft(){const d=CS.draft,ech=CDR.rec.map(([v,cr,pk])=>`<li class="${d&&d.etape!=='choix'&&d.v>=v&&(d.etape==='fin'||v<=d.v)?'on':''}"><b>${v}</b><span>${cCupTxt({cr,pk})}</span></li>`).join('');let corps;
  if(d&&d.etape==='jeu'){const a=cDraftAdv(),as=cAdvSide(a),an=Math.round(avg(as.ps.map(p=>p.o))),me=cDraftSide(),ch=cChimie(me.ps,me.cn);
    corps=`<h2>${CDR.tours[d.v]} <span class="small mute">${d.v} victoire${d.v>1?'s':''}</span></h2>
    <div class="kx-cupm kx-drm">${CDR.tours.map((t,i)=>`<i class="${i<d.v?'v':''}" title="${t}"></i>`).join('')}</div>
    <div class="kx-adv">${[1,0,2].map(i=>carteHtml(d.c[i],'s')).join('')}</div>
    <div class="kx-vs"><div><div class="tiny mute">Draft</div><b class="d">${Math.round(avg(me.ps.map(p=>p.o)))}</b><span class="tiny mute">chimie ${cChTot(ch)}/9</span></div><span class="kx-vsx">VS</span><div><div class="tiny mute">${esc(a.name)}</div><b class="d">${an}</b><span class="tiny mute">${esc(CSTY.find(x=>x[0]===a.sty)[1])}</span></div></div>
    <div class="row"><button class="go" data-x="draft" data-v="jouer">${ic('play',18)} Jouer ${CDR.tours[d.v].toLowerCase()}</button><button class="btn g" data-x="draft" data-v="direct">Résultat direct</button></div>`}
  else if(d&&d.etape==='choix')corps=`<h2>Draft en cours <span class="small mute">choix ${d.n+1}/${CDR.ordre.length}</span></h2><button class="go" data-x="draft" data-v="entrer">${ic('swap',18)} Reprendre la draft</button>`;
  else corps=`${d&&d.etape==='fin'?`<h2>Draft terminée : ${d.v} victoire${d.v>1?'s':''}</h2><p class="small">${ic('star',16)} Récompense reçue : <b>${cCupTxt(d.rec)}</b>.</p>`:'<h2>Une équipe d’un soir</h2>'}
    <p class="small mute">Choisissez un joueur parmi 5 pour chaque poste et un entraîneur parmi 4, puis jouez jusqu’à 4 matchs à élimination. L’équipe de draft disparaît à la fin : vos cartes ne bougent pas.</p>
    <button class="go" data-x="draft" data-v="entrer">${ic('swap',18)} ${d?'Nouvelle draft':'Entrer dans la draft'} (${CDR.prix.toLocaleString('fr-FR')} cr)</button>`;
  return `<section class="kx-box kx-cup kx-dr"><div class="ctag cy">Draft</div>${corps}<ol class="kx-cupr" aria-label="Récompenses selon les victoires" style="margin-top:12px">${ech}</ol></section>`}
function cVJouer(){const e=cEquipe();if(!CS.adv)CS.adv=cAdv(CS.div),cSave();if(typeof elJouer==='function')elJouer();const a=CS.adv,as=cAdvSide(a),an=Math.round(avg(as.ps.map(p=>p.o)));
  const d=CS.div,pal=d>0?[...Array(CPAL)].map((_,i)=>`<span class="kx-pal${i<=CS.pal?' on':''}${i===0?' cp':''}" title="${i===0?'Point de contrôle':'Palier '+(i+1)}">${i===0?ic('lock',13):''}</span>`).join('')+`<span class="kx-pal up" title="Montée">${ic('arrow',14)}</span>`:'';
  const wk=cWk(cNow()),nx=CWK0+(wk+1)*CWKMS,rest=nx-cNow(),rj=Math.floor(rest/864e5),rh=Math.floor(rest%864e5/36e5),sw=wk-CS.sais*CSAIS+1;
  const rb=cRecDe(d,false),rt=cRecDe(d,true),rtxt=r=>`${r.cr.toLocaleString('fr-FR')} cr + ${r.pk.map(x=>cPk(x).n).join(' + ')}`,pts=CS.sem.pts;
  const recs=CS.recs.length?`<div class="kx-recs">${ic('star',18)} <div><b>Récompenses de la semaine prêtes</b><span class="small">${CS.recs.map(r=>`${cDivN(r.d)} · ${r.top?'améliorée':'de base'}`).join(' ; ')}</span></div><button class="go s" data-x="recup">Récupérer</button></div>`:'';
  const hist=CS.hist.map(h=>`<li><span class="${h.sc[0]>h.sc[1]?'good':'bad'}">${h.sc[0]>h.sc[1]?'V':'D'} ${h.sc[0]}–${h.sc[1]}</span> contre ${esc(h.a)}${h.ami?` <span class="mute">(${h.direct?'en direct':'ami'})</span>`:h.coupe?' <span class="mute">(coupe)</span>':h.draft?' <span class="mute">(draft)</span>':` <span class="mute">(${h.d>0?'div. '+h.d:'Élite'})</span>`}</li>`).join('');
  return `<div class="kx-jouer"><section class="kx-box">${recs}<div class="ctag cy">Divisions · saison ${CS.sais-(CS.sais0||CS.sais)+1}, semaine ${sw}/${CSAIS}</div><h2>${cDivN(d)}${d>0?` <span class="small mute">palier ${CS.pal+1}/${CPAL}</span>`:` <span class="small mute">${CS.pal} points</span>`}</h2>
  ${d>0?`<div class="kx-pals" aria-label="Palier ${CS.pal+1} sur ${CPAL}">${pal}</div>`:''}
  <p class="small mute">Victoire : +1 palier, +2 à partir de la 3e victoire de suite${CS.serie>=2?` <b class="good">(série en cours : ${CS.serie})</b>`:''}. Défaite : −1 palier. Le début de chaque division est un point de contrôle : pas de descente pendant la saison.</p>
  <div class="kx-sem"><div class="row" style="justify-content:space-between"><b>Semaine : ${pts} points</b><span class="tiny mute">Récompenses ${new Date(nx).toLocaleString('fr-FR',{weekday:'long',hour:'2-digit',minute:'2-digit'})} (dans ${rj?rj+' j ':''}${rh} h)</span></div>
    <div class="kx-semb"><i style="width:${Math.min(100,pts/CSEM[1]*100)}%"></i><span style="left:50%" class="${pts>=CSEM[0]?'on':''}">${CSEM[0]}</span><span style="left:100%" class="${pts>=CSEM[1]?'on':''}">${CSEM[1]}</span></div>
    <p class="tiny mute">3 points par victoire. ${CSEM[0]} points : ${rtxt(rb)}. ${CSEM[1]} points : ${rtxt(rt)}. Selon votre division jeudi. Fin de saison${CS.sais!=null?` dans ${CSAIS-sw+1} semaine${CSAIS-sw+1>1?'s':''}`:''} : retour 2 divisions plus bas.</p></div>
  <div class="kx-vs"><div><div class="tiny mute">Vous</div><b class="d">${e.note||'–'}</b><span class="tiny mute">chimie ${e.ok?e.chT+'/9':'–'}</span></div><span class="kx-vsx">VS</span><div><div class="tiny mute">${esc(a.name)}${a.enligne?' <span class="kx-enl">manager en ligne</span>':''}</div><b class="d">${an}</b><span class="tiny mute">chimie ${cChTot(cChimie(as.ps,as.cn))}/9 · ${esc(CSTY.find(x=>x[0]===a.sty)[1])}</span></div></div>
  <div class="kx-adv">${as.ps.map(p=>carteHtml(a.c.find(c=>c.k===p.k),'s')).join('')}</div>
  <div class="row"><button class="go" data-x="jouer" data-v="div">${ic('play',18)} Jouer le match en 3D</button><button class="btn g" data-x="jouer" data-v="divd">Résultat direct</button></div>
  ${typeof elEtatTxt==='function'?`<p class="tiny kx-elst ${EL.etat}">${elEtatTxt()}</p>`:''}
  <p class="tiny mute">Chaque match : victoire ${(300+(10-CS.div)*70).toLocaleString('fr-FR')} cr · défaite ${(120+(10-CS.div)*20).toLocaleString('fr-FR')} cr · montée de division : un pack offert.</p></section>
  ${cVCoupe()}${cVDraft()}
  <section class="kx-box"><div class="ctag cy">Défi entre amis</div><h2>Affrontez l’équipe d’un ami</h2>
  <p class="small mute">Envoyez votre code d’équipe à un ami ; collez le sien pour jouer contre son équipe (elle est dirigée par l’ordinateur).</p>
  <div class="row"><button class="btn" data-x="code">${ic('link',16)} Copier mon code d’équipe</button></div>
  <textarea id="kxCode" rows="3" placeholder="Collez ici le code d’équipe de votre ami (RLMC1.…)" aria-label="Code d’équipe d’un ami"></textarea>
  <button class="go" data-x="ami">${ic('play',18)} Défier cette équipe</button>
  ${typeof lvHtml==='function'&&EL.etat!=='err'?`<h3 style="margin-top:16px">Match en direct</h3>${lvHtml()}`:''}
  <h3 style="margin-top:14px">Derniers matchs</h3><ul class="kx-li">${hist||'<li class="mute">Aucun match pour l’instant.</li>'}</ul>
  <p class="tiny mute">Bilan : ${CS.st.w} V · ${CS.st.l} D · ${CS.st.packs} packs ouverts. </p>${typeof elClsHtml==='function'&&EL.etat!=='err'?`<h3 style="margin-top:14px">Classement en ligne</h3>${elClsHtml()}`:''}</section></div>`}
function cOpenHtml(){const o=CX.open,pk=cPk(o.id),b=o.best;
  if(o.step==='fx')return '';
  if(o.step<3){const p=b.t==='p'?cP(b):null,tier=b.t==='p'?p.tier:cS(b).tier;
    const indice=o.step===0?`<div class="kx-ind">${cPackArt(pk,1)}</div>`:o.step===1?`<div class="kx-ind big d">${esc(p?p.nat:cS(b).nat)}</div>`:`<div class="kx-ind">${p?crest({id:'kc:'+p.sh,name:p.club||'Agent libre',short:p.sh,col:p.col},140):ic('staff',120)}<div class="d">${esc(p?p.club||'Agent libre':'Staff')}</div></div>`;
    return `<div class="kx-open tease k-${tier}" data-x="vite" role="dialog" aria-label="Ouverture du pack">${indice}<div class="kx-ray"></div><p class="small">Cliquez pour tout révéler</p></div>`}
  return `<div class="kx-open" role="dialog" aria-label="Contenu du pack"><h2>${esc(pk.n)}</h2><div class="kx-rev">${o.cards.map((c,i)=>`<div class="kx-rc" style="--i:${i}">${carteHtml(c,'m')}${c.dup?`<span class="kx-dup">Doublon · +${c.dup} cr</span>`:''}</div>`).join('')}</div>
  <div class="row" style="justify-content:center"><button class="go" data-x="fermer">Continuer ${ic('arrow',18)}</button>${CS.sac.length?`<button class="btn g" data-x="ouvrir" data-v="0">Ouvrir le pack suivant (${CS.sac.length})</button>`:''}</div></div>`}
function cMatchView(){const m=CX.m;MUS.stop();
  $('#app').innerHTML=`<div class="accueil kx kx-live"><div class="acc-fond"><canvas id="cv"></canvas></div>
  <div class="kx-bug"><div class="bt b">${esc(m.A.short)}</div><div class="bs" id="cxA">0</div><div class="bc"><span id="cxClk">5:00</span><small id="cxOt"></small></div><div class="bs" id="cxB">0</div><div class="bt o">${esc(m.B.short)}</div></div>
  <div class="kx-ban" id="cxBan"></div><div class="kx-feed" id="cxFeed" aria-live="polite"></div>
  <div class="kx-att" id="cxAtt" hidden>En attente de ${esc(m.adv.name)}…</div><div class="kx-tac" id="cxTac" hidden></div>
  <div class="kx-ctl"><button class="btn s" data-x="tacp" aria-expanded="false" aria-controls="cxTac">${ic('target',16)} Consignes <kbd>T</kbd></button>${`<div class="seg">${[['auto','Derrière la voiture'],['tv','Vue TV']].map(([v,n])=>`<button class="${(G3.cam3||'auto')===v?'on':''}" data-x="cam" data-v="${v}">${n}</button>`).join('')}</div>`}${m.lk?`<span class="kx-dir">${ic('play',14)} En direct</span>`:`<div class="seg">${[1,2,4].map(v=>`<button class="${m.speed===v?'on':''}" data-x="vitesse" data-v="${v}">×${v}</button>`).join('')}</div><button class="btn g s" data-x="finir">Finir le match</button>`}</div></div>`;
  sizeCanvas();if(G3.idle){cancelAnimationFrame(G3.idle);G3.idle=0}
  RD.teams=[{id:'cA',name:m.A.name,short:m.A.short,col:m.A.col},{id:'cB',name:m.B.name,short:m.B.short,col:m.B.col}];
  rdSet(kickPos(m.g));RD.t=0;RD.first=true;cancelAnimationFrame(m.raf);m.raf=requestAnimationFrame(cLoop)}
function cFinView(){const m=CX.m,r=m.res,g=m.g;
  $('#app').innerHTML=`<div class="accueil kx">${'<div class="acc-fond"><canvas id="cv"></canvas></div><div class="acc-voile"></div>'}<div class="acc-panneau setup kx-fin">
  <div class="ctag ${r.win?'cy':''}">${m.mode==='ami'?'Défi entre amis':m.mode==='direct'?'Match en direct':cDivN(m.adv&&CS.hist[0]?CS.hist[0].d:CS.div)}</div><h2 class="${r.win?'good':'bad'}">${r.win?'Victoire':'Défaite'} ${r.sc[0]} – ${r.sc[1]}${g.ot?' <span class="small mute">(prolongation)</span>':''}</h2>
  <p>Contre <b>${esc(m.adv.name)}</b>.${r.mvp?` Homme du match : <b>${esc(r.mvp)}</b>.`:''}</p>
  <table class="kx-tab"><tr><th>Joueur</th><th>Buts</th><th>Passes</th><th>Arrêts</th><th>Note</th></tr>${r.stats.map(s=>`<tr><td>${esc(s.n)}</td><td>${s.g}</td><td>${s.as}</td><td>${s.sv}</td><td>${s.rt.toFixed(1).replace('.',',')}</td></tr>`).join('')}</table>
  <p class="kx-gain">+${r.gain.toLocaleString('fr-FR')} crédits${r.xp?` · +${r.xp} points de saison`:''}</p>${r.msg.map(x=>`<p class="good"><b>${esc(x)}</b></p>`).join('')}
  <button class="go" data-x="apres" style="justify-content:center">Continuer ${ic('arrow',18)}</button></div></div>`;
  sizeCanvas();startDemo()}
function cChoixModal(slot){const isP=slot[0]==='p'&&slot.length===2,i=isP?+slot[1]:-1;
  const l=CS.col.filter(c=>isP?c.t==='p'&&!CS.eq.p.some((u,j)=>j!==i&&u&&cU(u)&&cU(u).k===c.k):c.t==='s'&&cS(c).role===slot).sort((a,b)=>cNote(b)-cNote(a));
  const pp=CS.eq.p.map(u=>u&&cU(u)?cP(cU(u)):null),cn=cCoachNat(),chA=c=>{if(isP){const q=pp.slice(),j=CS.eq.p.indexOf(c.u);if(j>=0)q[j]=q[i];q[i]=cP(c);return cChimie(q,cn)[i].v}return null};
  if(isP)l.sort((a,b)=>(cPoste(cP(b),i)?1:0)-(cPoste(cP(a),i)?1:0));
  modal(`<div class="kx-choix"><div class="row" style="justify-content:space-between"><h2>${isP?'Choisir : '+CPOS[i].n+' <span class="small mute">('+CPOS[i].r.join(', ')+')</span>':'Choisir : '+CROLE[slot][0]}</h2><button class="btn g s" data-a="close">Fermer</button></div>
  <div class="kx-grid">${l.map(c=>{const v=chA(c);return `<div class="kx-gc">${carteHtml(c,'s',`data-x="pose" data-v="${slot}" data-u="${c.u}" role="button" tabindex="0"`)}${v===null?'':`<div class="kx-pos${cPoste(cP(c),i)?'':' hp'}">${cDia(v)}${cPoste(cP(c),i)?'':'<span>Hors poste</span>'}</div>`}</div>`}).join('')||'<p class="mute">Aucune carte disponible : ouvrez des packs.</p>'}</div></div>`)}
function cFiche(u){const c=cU(u);if(!c)return;const eq=[...CS.eq.p,...Object.values(CS.eq.s)].includes(u);c.nw=0;cSave();
  const p=c.t==='p'?cP(c):null,s=c.t==='s'?cS(c):null;
  const info=p?`<p><b>${esc(p.name)}</b> · ${ROLES[p.role].n} · ${esc(p.club||'Agent libre')} · ${esc(p.nat)} · ${REG[p.reg].n}</p><div class="kx-attr">${ATTR.map(([k,n])=>`<span><i>${esc(n)}</i><b class="${acls(p.a[k])}">${Math.round(p.a[k])}</b></span>`).join('')}</div>`
    :`<p><b>${esc(s.name)}</b> · ${CROLE[s.role][0]} · niveau ${s.skill}/20</p><p class="small">${CROLE[s.role][2]}.</p>`;
  modal(`<div class="kx-fiche">${carteHtml(c,'l')}<div><div class="row" style="justify-content:space-between">${cTierChip(p?p.tier:s.tier)}<button class="btn g s" data-a="close">Fermer</button></div>${info}
  <button class="btn" data-x="vendre" data-v="${u}" ${eq?'aria-disabled="true" title="Retirez-la d’abord de l’équipe"':''}>Vendre rapidement · +${cVal(c).toLocaleString('fr-FR')} cr</button>${eq?'<p class="tiny mute">Carte dans votre équipe : remplacez-la avant de la vendre.</p>':''}</div></div>`)}

/* ---------- actions ---------- */
document.addEventListener('click',e=>{const el=e.target.closest('[data-x]');if(!el||UI.menu!=='multi')return;const a=el.dataset.x,v=el.dataset.v;
  const H={
    retour:()=>{UI.menu='main';CX.tab='equipe';render()},
    tab:()=>{CX.tab=v;render();const b=document.querySelector('.kx-tabs .on');if(b)b.focus({preventScroll:true})},
    acheter:()=>cBuy(v),
    ouvrir:()=>{const id=CS.sac.splice(+v,1)[0];if(id)cOuvrir(id)},
    vite:()=>{if(CX.open){clearTimeout(CX.open.tm);CX.open.step=9;render()}},
    fermer:()=>{if(window.PACKFX)PACKFX.ferme();CX.open=null;render()},
    auto:()=>{cAuto(false);cSave();render();toast('Équipe composée avec vos meilleures cartes.')},
    sty:()=>{CS.sty=v;cSave();render()},
    choix:()=>cChoixModal(v),
    pose:()=>{const u=el.dataset.u;if(v[0]==='p'&&v.length===2){const i=+v[1],j=CS.eq.p.indexOf(u);if(j>=0)CS.eq.p[j]=CS.eq.p[i];CS.eq.p[i]=u}else CS.eq.s[v]=u;const c=cU(u);if(c)c.nw=0;cSave();modal('');render()},
    filtre:()=>{CX.f=v;render()},
    fiche:()=>cFiche(v),
    vendre:()=>{const c=cU(v);if(!c)return;if([...CS.eq.p,...Object.values(CS.eq.s)].includes(v)){toast('Cette carte est dans votre équipe.');return}const g=cVal(c);CS.col=CS.col.filter(x=>x.u!==v);CS.cr+=g;cSave();modal('');render();toast(`Carte vendue : +${g.toLocaleString('fr-FR')} crédits.`)},
    jouer:()=>{SND.init();cMatch(CS.adv||(CS.adv=cAdv(CS.div)),'div',v==='divd')},
    code:()=>{const c=cCode();const ta=$('#kxCode');navigator.clipboard?.writeText(c).then(()=>toast('Code d’équipe copié : envoyez-le à votre ami.'),()=>{if(ta){ta.value=c;ta.select()}toast('Copie bloquée : le code est dans le champ.')})},
    ami:()=>{const o=cDecode(($('#kxCode')||{}).value);if(!o){toast('Code d’équipe invalide.');return}SND.init();cMatch(o,'ami',false)},
    cam:()=>{G3.cam3=v;G3.camHold=0;el.parentElement.querySelectorAll('button').forEach(b=>b.classList.toggle('on',b===el))},
    vitesse:()=>{if(CX.m){CX.m.speed=CX.speed=+v}el.parentElement.querySelectorAll('button').forEach(b=>b.classList.toggle('on',b===el))},
    finir:()=>cFin(),
    draft:()=>{if(v==='entrer')cDraftEntrer();else{const a=cDraftAdv();if(!a){render();return}SND.init();cMatch(a,'draft',v==='direct',cDraftSide())}},
    dpick:()=>cDraftPrendre(+v),
    evo:()=>{if(!CS.evo)cEvoChoix(v)},
    evodebut:()=>cEvoDebut(v,el.dataset.u),
    evostop:()=>{CS.evo=null;cSave();render();toast('Évolution abandonnée.')},
    coupe:()=>{if(v==='entrer')cCupEntrer();else{cTick();const a=cCupAdv();if(!a){render();return}SND.init();cMatch(a,'coupe',v==='direct')}},
    tacp:()=>cTacOuvre(),
    cons:()=>{const k=el.dataset.k;cConsigne(CX.m,k,k==='demo'?+v:v)},
    recup:()=>cRecup(),
    salon:()=>{if(typeof lvCreer==='function')lvCreer()},
    rejoindre:()=>{const c=(($('#kxSalon')||{}).value||'').trim().toUpperCase();if(!/^[A-Z0-9]{4}$/.test(c)){toast('Le code du salon a 4 caractères.');return}if(typeof lvRejoindre==='function')lvRejoindre(c)},
    salonx:()=>{if(typeof lvFermer==='function')lvFermer();render()},
    defi:()=>{const d=CDEF.find(x=>x.id===v);if(!d||!cDefDispo(d))return;CX.def={id:v,sel:[null,null,null]};render()},
    defretour:()=>{CX.def=null;render()},
    defchoix:()=>cDefChoix(+v),
    defpose:()=>{CX.def.sel[+v]=el.dataset.u;modal('');render()},
    defauto:()=>{const d=CDEF.find(x=>x.id===CX.def.id),r=cDefAuto(d);if(r){CX.def.sel=r;render()}else toast('Pas assez de cartes hors de votre équipe pour ce défi.')},
    defvalider:()=>cDefValider(),
    apres:()=>{CX.view='hub';CX.m=null;CX.tab='jouer';render()}};
  (H[a]||(()=>{}))()});
document.addEventListener('keydown',e=>{if(UI.menu!=='multi'||$('#modal').innerHTML||e.ctrlKey||e.metaKey||e.altKey)return;
  if(e.key==='Enter'&&e.target.matches('[data-x][role=button]')){e.preventDefault();e.target.click();return}
  if(e.key==='Escape'){if(CX.open&&CX.open.step==='fx'){if(!PACKFX.passe()){PACKFX.ferme();CX.open=null;render()}}else if(CX.open){CX.open.step<3?(clearTimeout(CX.open.tm),CX.open.step=9):CX.open=null;render()}else if(CX.view==='match'){const t=$('#cxTac');if(t&&!t.hidden)cTacOuvre(false);else if(!(CX.m&&CX.m.lk))cFin()}else if(CX.view==='fin'){CX.view='hub';CX.m=null;render()}else if(CX.def&&CX.tab==='defis'){CX.def=null;render()}else{UI.menu='main';render()}return}
  if(CX.view==='match'&&CX.m&&!CX.m.res&&!/INPUT|TEXTAREA/.test(e.target.tagName)){const m=CX.m;
    if(e.key==='t'||e.key==='T'){e.preventDefault();cTacOuvre();return}
    if(e.key==='ArrowLeft'||e.key==='ArrowRight'){e.preventDefault();const i=CPLAN.findIndex(x=>x[0]===m.vis.plan)+(e.key==='ArrowRight'?1:-1);if(CPLAN[i]){cConsigne(m,'plan',CPLAN[i][0]);toast('Plan de jeu : '+CPLAN[i][1].toLowerCase()+'.')}return}}
  if(CX.view==='hub'&&!CX.open&&!/INPUT|TEXTAREA/.test(e.target.tagName)&&/^[1-6]$/.test(e.key)){CX.tab=['equipe','packs','defis','collec','jouer','obj'][+e.key-1];render()}},true);
window.CARTES={get CS(){return cLoad()},pool:cPool,ouvrir:cOpen,equipe:cEquipe,auto:cAuto,adv:cAdv,code:cCode,decode:cDecode,match:cMatch,carte:cP,simule:cSimule,live:cMatchLive,consigne:cConsigne,coupe:{CQ,CCUP,rec:cCupRec,ouverte:cCupOuv},draft:{CDR,rec:cDraftRec},evo:{CEVO,dispo:cEvoDispo,debut:cEvoDebut,match:cEvoMatch},plans:CPLAN,tick:cTick,objEv:cObjEv,xp:cXp,defis:CDEF,defAuto:cDefAuto,recup:cRecup,monSide:cMonSide,advSide:cAdvSide};
