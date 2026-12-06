/* RL Manager · ouverture de pack du mode Cartes (ticket #189).
   Une mise en scène en 4 temps, jouée par-dessus le jeu sans jamais redessiner la page :
   1. le pack arrive et se charge (il tremble, aspire la lumière, puis prend la couleur de sa meilleure carte) ;
   2. il se déchire dans un éclat (onde de choc, étincelles) ;
   3. pour une grosse carte (Or rare, spéciale, Légende) : les indices tombent un à un (pays, poste, club),
      la carte monte dans l'ombre, puis s'allume ;
   4. toutes les cartes sont distribuées face cachée et se retournent, de la plus modeste à la meilleure.
   Un clic, Espace ou Échap passe directement au contenu. Seuls transform et opacity sont animés ;
   les particules sont dessinées sur un seul canvas, sans allocation par image. */
(function(){
const EO='cubic-bezier(0,0,.2,1)',EI='cubic-bezier(.3,0,1,.3)',EB='cubic-bezier(.2,1.5,.4,1)';
/* couleurs de lumière par rareté : [claire, vive] */
const FXC={neutre:['#e6d4ff','#b06cff'],bronze:['#f1cfae','#d08a4c'],argent:['#f3f6f9','#b9c6d6'],or:['#fff0b0','#f0c23a'],rare:['#fff6c8','#ffc21a'],
  feu:['#ffc08a','#ff5a1f'],mondial:['#9ff8ff','#b06cff'],legende:['#ffffff','#f5e2a0']};
const PAYS={FR:'France',BE:'Belgique',IT:'Italie',IE:'Irlande',PE:'Pérou',CA:'Canada',PT:'Portugal',DE:'Allemagne',NL:'Pays-Bas',HU:'Hongrie',PL:'Pologne',ES:'Espagne',AR:'Argentine',YE:'Yémen',EG:'Égypte',KW:'Koweït',TH:'Thaïlande',CL:'Chili',AE:'Émirats',ZA:'Afrique du Sud',
  DK:'Danemark',SE:'Suède',NO:'Norvège',CH:'Suisse',GB:'Royaume-Uni',US:'États-Unis',BR:'Brésil',JP:'Japon',SA:'Arabie saoudite',MA:'Maroc',TR:'Turquie',AU:'Australie',NZ:'Nouvelle-Zélande'};
const N=720;
let X=null;
const A=(el,kf,o)=>el.animate(kf,Object.assign({easing:EO,fill:'backwards'},o));
const son=(f)=>{try{if(window.SND)f(SND)}catch(e){}};
const tierDe=c=>{const x=c.t==='p'?cP(c):cS(c);return x?x.tier:'bronze'};

function sprite(col){const c=document.createElement('canvas');c.width=c.height=64;const g=c.getContext('2d'),r=g.createRadialGradient(32,32,0,32,32,32);
  r.addColorStop(0,'#fff');r.addColorStop(.22,col);r.addColorStop(1,'rgba(0,0,0,0)');g.globalAlpha=1;g.fillStyle=r;g.fillRect(0,0,64,64);return c}
function palette(me,t){const [a,b]=FXC[t]||FXC.neutre;const p=me.o.best.t==='p'?cP(me.o.best):null,cl=p&&p.col&&t!=='neutre'?p.col:[a,b];
  me.pal=[a,b,'#ffffff',cl[0]||a,cl[1]||b];me.sp=me.pal.map(sprite);me.root.style.setProperty('--fx1',a);me.root.style.setProperty('--fx2',b)}
function taille(me){const d=Math.min(window.devicePixelRatio||1,1.5),c=me.cv;me.w=window.innerWidth;me.h=window.innerHeight;c.width=Math.round(me.w*d);c.height=Math.round(me.h*d);me.g.setTransform(d,0,0,d,0,0)}
/* une particule : ty 0 étincelle, 1 trait de vitesse, 2 confetti, 3 poussière aspirée */
function emet(me,x,y,vx,vy,vie,sz,ty,ci){const i=me.k=(me.k+1)%N;me.PX[i]=x;me.PY[i]=y;me.VX[i]=vx;me.VY[i]=vy;me.L[i]=me.M[i]=vie;me.SZ[i]=sz;me.T[i]=ty;me.C[i]=ci;me.RO[i]=Math.random()*6.283}
function gerbe(me,x,y,n,v,traits){for(let i=0;i<n;i++){const a=Math.random()*6.283,s=v*(.25+Math.random()*.75),t=traits&&i%3===0;
  emet(me,x,y,Math.cos(a)*s,Math.sin(a)*s,t?.5+Math.random()*.3:.7+Math.random()*.9,t?2:3+Math.random()*7,t?1:0,i%4===0?2:i%2)}}
function loop(t){const me=X;if(!me)return;let dt=(t-me.t0)/1000;me.t0=t;if(!(dt>0))dt=0;if(dt>.25)me.stats.sauts++;if(dt>me.stats.pire)me.stats.pire=dt;me.stats.images++;if(dt>.05)dt=.05;
  const g=me.g,W=me.w,H=me.h,cx=W/2,cy=H/2,PX=me.PX,PY=me.PY,VX=me.VX,VY=me.VY,L=me.L,M=me.M,SZ=me.SZ,T=me.T,C=me.C,RO=me.RO;
  g.clearRect(0,0,W,H);g.globalCompositeOperation='lighter';
  if(me.pull>0)for(let k=0;k<3;k++){const a=Math.random()*6.283,r=(.3+Math.random()*.32)*Math.max(W,H);emet(me,cx+Math.cos(a)*r,cy+Math.sin(a)*r,0,0,1.3,2+Math.random()*4,3,k)}
  if(me.pluie>0){me.pluie-=dt;for(let k=0;k<2;k++)emet(me,Math.random()*W,-12,(Math.random()-.5)*80,110+Math.random()*170,3.4,5+Math.random()*5,2,(Math.random()*5)|0)}
  if(me.braise>0&&(me.stats.images&3)===0)emet(me,Math.random()*W,H+8,(Math.random()-.5)*20,-30-Math.random()*50,3.5,2+Math.random()*3,4,Math.random()<.5?0:1);
  const fr=Math.pow(.1,dt);
  for(let i=0;i<N;i++){if(L[i]<=0)continue;L[i]-=dt;if(L[i]<=0)continue;const ty=T[i];
    if(ty===3){const dx=cx-PX[i],dy=cy-PY[i],d=Math.sqrt(dx*dx+dy*dy)+1;if(d<46){L[i]=0;continue}const f=1500*dt/d;VX[i]=(VX[i]+dx*f-dy*f*.55)*.985;VY[i]=(VY[i]+dy*f+dx*f*.55)*.985}
    else if(ty===2){VY[i]+=150*dt;VX[i]*=.992;RO[i]+=7*dt}
    else if(ty===4){VX[i]+=(Math.random()-.5)*40*dt}
    else{VX[i]*=fr;VY[i]=VY[i]*fr+170*dt}
    PX[i]+=VX[i]*dt;PY[i]+=VY[i]*dt;
    const u=L[i]/M[i],al=ty===4?Math.min(u,1-u)*1.6:ty===3?Math.min(1,(1-u)*4):u*1.5;g.globalAlpha=al>1?1:al<0?0:al;
    if(ty===1){g.strokeStyle=me.pal[C[i]];g.lineWidth=SZ[i];g.beginPath();g.moveTo(PX[i],PY[i]);g.lineTo(PX[i]-VX[i]*.07,PY[i]-VY[i]*.07);g.stroke()}
    else if(ty===2){const w=SZ[i]*Math.cos(RO[i]);g.fillStyle=me.pal[C[i]];g.fillRect(PX[i]-w/2,PY[i],w,SZ[i]*1.5)}
    else{const s=SZ[i]*(ty===3?1:.45+u*.55);g.drawImage(me.sp[C[i]],PX[i]-s,PY[i]-s,s*2,s*2)}}
  g.globalAlpha=1;
  const n=me.note;if(n){const u=Math.min(1,(t-n.t0)/n.d),e=1-Math.pow(1-u,3),v=Math.round(n.de+(n.a-n.de)*e);if(v!==n.v){n.v=v;n.el.textContent=v}if(u>=1)me.note=null}
  me.raf=requestAnimationFrame(loop)}

function onde(me,gros){const d=document.createElement('div');d.className='pkx-onde';me.sc.appendChild(d);
  A(d,[{transform:'scale(.1)',opacity:.95},{transform:`scale(${gros?9:5})`,opacity:0}],{duration:gros?760:520,fill:'both'}).onfinish=()=>d.remove()}
function eclair(me,f,d){A(me.fl,[{opacity:f},{opacity:0}],{duration:d||420,easing:'ease-out',fill:'both'})}
function secoue(me,amp){const k=[];for(let i=0;i<9;i++){const a=amp*(1-i/9);k.push({transform:`translate(${(Math.sin(i*4.7)*a).toFixed(1)}px,${(Math.cos(i*6.1)*a).toFixed(1)}px)`})}k.push({transform:'none'});me.sc.animate(k,{duration:380,easing:'linear'})}
function tremble(){const k=[];for(let i=0;i<=30;i++){const u=i/30,a=u*u*10;k.push({transform:`translate(${(Math.sin(i*7.3)*a).toFixed(1)}px,${(Math.cos(i*5.1)*a).toFixed(1)}px) rotate(${(Math.sin(i*3.7)*u*u*3.4).toFixed(2)}deg) scale(${(1+u*u*.13).toFixed(3)})`})}return k}
/* le « signal » : la scène prend la couleur de la meilleure carte du pack */
function signal(me,vite){if(me.dit)return;me.dit=true;me.root.classList.remove('pkx-n');me.root.classList.add('k-'+me.tier,'pkx-r'+Math.min(5,me.rg));palette(me,me.tier);
  if(!vite){onde(me,false);eclair(me,.28,300);son(S=>{S.tone(520+me.rg*90,1040+me.rg*180,.3,.07,'triangle')})}}

function finHtml(me){const o=me.o;
  return `<h2 class="pkx-t">${esc(me.pk.n)}</h2><div class="pkx-grid" style="--n:${o.cards.length}">${o.cards.map((c,i)=>`<div class="pkx-c k-${tierDe(c)} r${cRang(c)}${c===o.best?' best':''}" data-i="${i}"><div class="pkx-ci"><div class="pkx-f">${carteHtml(c,'m')}</div><div class="pkx-b"><div class="pkx-dos"><i></i><span>RL<b>MANAGER</b></span></div></div></div><span class="kx-dup">${c.dup?`Doublon · +${c.dup.toLocaleString('fr-FR')} cr`:''}</span></div>`).join('')}</div>
  <div class="row pkx-btn"><button class="go" data-x="fermer">Continuer ${ic('arrow',18)}</button>${CS.sac.length?`<button class="btn g" data-x="ouvrir" data-v="0">Ouvrir le pack suivant (${CS.sac.length})</button>`:''}</div>`}
function retourne(me,el,r){el.classList.add('vu');const ci=el.firstElementChild;
  ci.animate([{transform:'rotateY(180deg) scale(1)'},{transform:`rotateY(90deg) scale(${r>=2?1.16:1.08})`,offset:.5},{transform:'rotateY(0deg) scale(1)'}],{duration:r>=2?520:380,easing:'cubic-bezier(.3,.1,.2,1)'});
  son(S=>{S.tone(640+r*110,860+r*150,.13,.05,'triangle');if(r>=2)S.chime()});
  if(r>=2){const b=el.getBoundingClientRect();gerbe(me,b.left+b.width/2,b.top+b.height/2,r>=3?46:26,r>=3?560:420,false)}}
function pret(me){if(me.pret)return;me.pret=true;me.root.classList.add('pret');me.root.querySelectorAll('.pkx-c').forEach(e=>e.classList.add('vu'));
  const b=me.root.querySelector('.pkx-btn .go');if(b)b.focus({preventScroll:true})}
const att=ms=>new Promise(r=>setTimeout(r,ms));
/* dernier temps : toutes les cartes du pack. direct = on a passé l'animation. */
async function fin(me,direct){if(me.phase==='fin'){pret(me);return}me.phase='fin';me.pull=0;signal(me,true);
  const R=me.root;R.classList.remove('cine');R.classList.add('fin');
  for(const s of ['.pkx-pack','.pkx-ind','.pkx-hero','.pkx-lueur']){const e=R.querySelector(s);if(e){e.getAnimations().forEach(a=>a.cancel());e.remove()}}
  const F=R.querySelector('.pkx-fin');F.innerHTML=finHtml(me);F.hidden=false;me.braise=me.rg>=2?1:0;
  const cs=[...F.querySelectorAll('.pkx-c')];
  if(direct){A(F,[{opacity:0},{opacity:1}],{duration:200});pret(me);return}
  A(F.firstElementChild,[{opacity:0,transform:'translateY(-14px)'},{opacity:1,transform:'none'}],{duration:300});
  cs.forEach((el,i)=>{A(el,[{opacity:0,transform:'translateY(54px) scale(.8)'},{opacity:1,transform:'none'}],{duration:340,delay:i*55})});
  son(S=>{for(let i=0;i<cs.length;i++)setTimeout(()=>{if(X===me&&!me.pret)S.burst(3200,.9,.07,.06,'bandpass')},i*55)});
  if(me.walk){const b=F.querySelector('.pkx-c.best');if(b)b.classList.add('vu')}
  await att(cs.length*55+330);
  const ordre=cs.filter(e=>!e.classList.contains('vu')).sort((a,b)=>cRang(me.o.cards[+a.dataset.i])-cRang(me.o.cards[+b.dataset.i])||(a.dataset.i-b.dataset.i));
  for(const el of ordre){if(X!==me||me.pret)return;const r=cRang(me.o.cards[+el.dataset.i]);
    const gros=r>=3||(r>=2&&el.classList.contains('best'));
    if(gros){el.classList.add('chaud');son(S=>S.tone(180,420,.3,.05,'triangle'));await att(320);if(X!==me||me.pret)return}
    retourne(me,el,r);await att(gros?480:r>=2?230:150)}
  await att(260);if(X===me)pret(me)}

async function sequence(me){const R=me.root,q=s=>R.querySelector(s),cx=()=>me.w/2,cy=()=>me.h/2;
  const ok=async ms=>{await att(ms);if(X!==me||me.phase==='fin')throw 0};
  try{
    /* 1. le pack arrive */
    const pack=q('.pkx-pack'),lueur=q('.pkx-lueur');
    A(pack,[{transform:'translateY(70vh) rotate(-16deg) scale(.5)',opacity:0},{transform:'none',opacity:1}],{duration:520,easing:EB});
    son(S=>{S.burst(900,.6,.45,.16);S.tone(160,240,.35,.08,'triangle')});
    await ok(600);
    /* 2. il se charge */
    const D=me.walk?1750:me.rg>=2?1300:1000;me.pull=1;
    pack.animate(tremble(),{duration:D,easing:'linear',fill:'forwards'});
    A(lueur,[{transform:'scale(.25)',opacity:0},{transform:'scale(1.2)',opacity:1}],{duration:D,easing:'cubic-bezier(.5,0,.9,.5)',fill:'both'});
    A(q('.pkx-couture'),[{transform:'rotate(-6.1deg) scaleX(0)',opacity:0},{transform:'rotate(-6.1deg) scaleX(1)',opacity:1}],{duration:D*.8,delay:D*.2,easing:EI,fill:'both'});
    son(S=>{S.tone(70,me.walk?620:460,D/1000,.09,'triangle');S.burst(1600,1.2,D/1000,.07,'bandpass')});
    await ok(D*.62);signal(me,false);await ok(D*.38);
    /* 3. il se déchire */
    me.pull=0;eclair(me,me.walk?.95:.75,me.walk?520:380);onde(me,true);secoue(me,me.walk?16:10);
    gerbe(me,cx(),cy(),me.walk?190:120,me.walk?1500:1150,true);
    son(S=>{S.boom(me.walk?.7:.5);S.burst(5200,.5,.5,.16,'highpass')});
    A(q('.pkx-h.t'),[{transform:'none',opacity:1},{transform:'translate(-6vw,-75vh) rotate(-24deg)',opacity:0}],{duration:520,fill:'both'});
    A(q('.pkx-h.b'),[{transform:'none',opacity:1},{transform:'translate(5vw,75vh) rotate(16deg)',opacity:0}],{duration:520,fill:'both'});
    A(q('.pkx-couture'),[{opacity:1},{opacity:0}],{duration:120,fill:'both'});
    A(lueur,[{transform:'scale(1.2)',opacity:1},{transform:'scale(3.4)',opacity:0}],{duration:560,fill:'both'});
    R.classList.add('ouvert');
    await ok(me.walk?520:360);
    if(me.walk){const p=cP(me.o.best),ind=q('.pkx-ind'),hero=q('.pkx-hero');
      /* 4. les indices, un par un */
      R.classList.add('cine');me.phase='indices';
      const I=[['Pays',`<span class="pkx-dr">${cDrapeau(p.nat)}</span><b>${esc(PAYS[p.nat]||(p.nat&&p.nat!=='—'?p.nat:'Monde'))}</b>`],['Poste',`<b>${esc(ROLES[p.role].n)}</b>`],
        ['Club',`<span class="pkx-cr">${crest({id:'kc:'+p.sh,name:p.club||'Agent libre',short:p.sh,col:p.col},120)}</span><b>${esc(p.club||'Agent libre')}</b>`]];
      for(let i=0;i<3;i++){ind.innerHTML=`<div class="pkx-i"><small>${I[i][0]}</small><div class="pkx-iv">${I[i][1]}</div></div>`;const el=ind.firstElementChild;
        A(el,[{transform:'scale(2.7)',opacity:0},{transform:'scale(1)',opacity:1}],{duration:240,easing:EO});
        A(el.firstElementChild,[{opacity:0,transform:'translateY(10px)'},{opacity:1,transform:'none'}],{duration:260,delay:160});
        setTimeout(()=>{if(X===me&&me.phase==='indices'){secoue(me,5+i*2);onde(me,false);gerbe(me,cx(),cy(),22+i*8,520,false)}},200);
        son(S=>{S.hit(.6+i*.12);S.tone(196*Math.pow(1.26,i),196*Math.pow(1.26,i),.5,.06,'triangle')});
        await ok(i===2?980:820);
        A(el,[{transform:'none',opacity:1},{transform:'scale(.86)',opacity:0}],{duration:170,easing:EI,fill:'both'});await ok(175)}
      ind.innerHTML='';
      /* 5. la carte monte dans l'ombre… */
      me.phase='montee';hero.hidden=false;me.pull=1;
      A(hero,[{transform:'translateY(64vh) scale(.72)',opacity:0},{transform:'translateY(0) scale(.94)',opacity:1}],{duration:900,easing:'cubic-bezier(.1,.7,.2,1)',fill:'both'});
      son(S=>{S.tone(90,360,1.25,.09,'triangle');S.burst(700,.8,1.2,.08)});
      await ok(1300);
      /* 6. … et s'allume */
      me.pull=0;me.phase='carte';const voile=hero.querySelector('.pkx-voile'),on=hero.querySelector('.kc-o');
      eclair(me,1,620);onde(me,true);secoue(me,20);gerbe(me,cx(),cy(),240,1700,true);if(me.rg>=4)me.pluie=me.rg>=5?3.2:2;
      hero.classList.add('vu');R.classList.remove('cine');R.classList.add('revele');
      A(hero,[{transform:'scale(1.22)'},{transform:'scale(1)'}],{duration:520,easing:EB,fill:'both'});
      if(voile)voile.remove();
      if(on){const a=+on.textContent||0;me.note={el:on,de:Math.max(1,a-14),a,v:-1,t0:performance.now(),d:700}}
      son(S=>{S.boom(.9);[523.25,659.25,783.99,1046.5].forEach((f,i)=>setTimeout(()=>S.tone(f,f,1.3,.05,'triangle'),i*70));if(me.rg>=4)setTimeout(()=>S.tone(1568,2093,.7,.04,'triangle'),320)});
      await ok(3400)}
    fin(me,false)}catch(e){if(e!==0)throw e}}

function joue(o){ferme();const pk=cPk(o.id),b=o.best,rg=cRang(b),p=b.t==='p'?cP(b):null;
  const root=document.createElement('div');root.className='pkx pkx-n';root.setAttribute('role','dialog');root.setAttribute('aria-label','Ouverture du '+pk.n);
  const walk=rg>=3&&!!p;
  root.innerHTML=`<div class="pkx-fond"></div><div class="pkx-teinte"></div><div class="pkx-sol"><i></i></div><div class="pkx-rayons"><i></i></div><div class="pkx-phares"><i></i><i></i><i></i><i></i></div>
  <canvas class="pkx-cv" aria-hidden="true"></canvas>
  <div class="pkx-scene"><div class="pkx-lueur"></div>
    <div class="pkx-pack"><div class="pkx-pk2"><div class="pkx-h t">${cPackArt(pk,1)}</div><div class="pkx-h b">${cPackArt(pk,1)}</div><div class="pkx-couture"></div></div></div>
    <div class="pkx-ind" aria-hidden="true"></div>
    ${walk?`<div class="pkx-hero" hidden><div class="pkx-halo"></div><div class="pkx-flotte"><div class="pkx-tilt">${carteHtml(b,'l')}</div></div><div class="pkx-nom">${cTierChip(p.tier)}<b>${esc(p.name)}</b><i>${b.dup?`Doublon · +${b.dup.toLocaleString('fr-FR')} cr`:'Nouvelle carte'}</i></div></div>`:''}
    <div class="pkx-fin" hidden></div></div>
  <div class="pkx-bande t"></div><div class="pkx-bande b"></div><div class="pkx-flash"></div>
  <p class="pkx-passe">Clic ou Espace : passer</p>`;
  document.body.appendChild(root);
  const cv=root.querySelector('.pkx-cv');
  const me=X={root,o,pk,rg,walk,tier:tierDe(b),phase:'pack',dit:false,pret:false,pull:0,pluie:0,braise:0,note:null,cv,g:cv.getContext('2d'),sc:root.querySelector('.pkx-scene'),fl:root.querySelector('.pkx-flash'),
    w:0,h:0,k:0,t0:performance.now(),ne:performance.now(),stats:{images:0,pire:0,sauts:0},
    PX:new Float32Array(N),PY:new Float32Array(N),VX:new Float32Array(N),VY:new Float32Array(N),L:new Float32Array(N),M:new Float32Array(N),SZ:new Float32Array(N),RO:new Float32Array(N),T:new Uint8Array(N),C:new Uint8Array(N)};
  if(walk){const kb=root.querySelector('.pkx-hero .kc-b');if(kb)kb.insertAdjacentHTML('beforeend','<div class="pkx-voile"></div>')}
  palette(me,'neutre');taille(me);
  me.rz=()=>{if(X===me)taille(me)};window.addEventListener('resize',me.rz);
  root.addEventListener('click',e=>{if(e.target.closest('button')||performance.now()-me.ne<250)return;passe()});
  me.kd=e=>{if(X!==me||me.pret)return;if(e.key===' '||e.key==='Enter'){e.preventDefault();e.stopPropagation();passe()}};document.addEventListener('keydown',me.kd,true);
  /* la grande carte suit le pointeur (légère inclinaison) */
  root.addEventListener('pointermove',e=>{if(me.phase!=='carte')return;const t=root.querySelector('.pkx-tilt');if(!t)return;
    t.style.transform=`rotateY(${((e.clientX/me.w-.5)*22).toFixed(1)}deg) rotateX(${((.5-e.clientY/me.h)*16).toFixed(1)}deg)`});
  A(root,[{opacity:0},{opacity:1}],{duration:200});
  me.raf=requestAnimationFrame(loop);sequence(me);return me}
/* passe au contenu ; renvoie false s'il n'y a plus rien à passer */
function passe(){const me=X;if(!me||me.pret)return false;fin(me,me.phase!=='fin');return true}
function ferme(){const me=X;if(!me)return;X=null;cancelAnimationFrame(me.raf);window.removeEventListener('resize',me.rz);document.removeEventListener('keydown',me.kd,true);me.root.remove()}
const dispo=()=>!(window.matchMedia&&matchMedia('(prefers-reduced-motion:reduce)').matches)&&!!document.body.animate;
window.PACKFX={joue,passe,ferme,dispo,get etat(){return X?{phase:X.phase,pret:X.pret,walk:X.walk,rg:X.rg,stats:X.stats}:null}};
})();
