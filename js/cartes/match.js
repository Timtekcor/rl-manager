/* RL Manager · Mode Cartes : match (mini-monde branché le temps du match).
   Partie « cartes » : voir docs/ORGANISATION.md. Scripts classiques chargés dans l'ordre par index.html. */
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
