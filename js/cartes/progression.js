/* RL Manager · Mode Cartes : divisions, objectifs, passe de saison, défis de composition, évolutions.
   Partie « cartes » : voir docs/ORGANISATION.md. Scripts classiques chargés dans l'ordre par index.html. */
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
