/* RL Manager · Mode Cartes : réserve de cartes, sauvegarde (rlm-cartes-v1), packs.
   Partie « cartes » : voir docs/ORGANISATION.md. Scripts classiques chargés dans l'ordre par index.html. */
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
  if(!CS.mi){cNomsInventes(CS);CS.mi=1;cSave()}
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
