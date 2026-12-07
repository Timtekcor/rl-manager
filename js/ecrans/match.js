/* RL Manager · Écran du match : avant-match, match en direct, après-match, fin de série.
   Partie « ecrans » : voir docs/ORGANISATION.md. Scripts classiques chargés dans l'ordre par index.html. */
/* ---------- match screen ---------- */
const M={};
function renderMatch(){const m=userMatch();const e=S.event;if(!e||!m){UI.tab='comp';render();return}
  const o=team(m.a===S.user?m.b:m.a),u=U();const bo=boFor(e.br,e.br.rounds.length-1);
  if(!M.live||M.m!==m){Object.assign(M,{m,o,bo,wa:0,wb:0,g:null,stage:'pre',games:[],speed:M.speed||1,ar:nextArena()})}
  const sc=M.stage==='live'&&M.g?M.g.sc:M.stage==='post'&&M.last?M.last.sc:[0,0];
  $('#app').innerHTML=`<div style="padding:14px max(14px,2vw) 40px;max-width:1500px;margin:0 auto">
  <div class="mt"><button class="btn g s" data-a="tab" data-v="comp">← Tournoi</button>${gearBtn(1)}<div><div class="tiny mute">${esc(e.name)} · BO${bo}${e.lan?' · LAN':''} · ${ARENAS[M.ar||0].n}</div><div class="d" style="font-size:20px;font-weight:700">${esc(u.name)} <span class="mute">vs</span> ${esc(o.name)}</div></div><span class="sp"></span><div class="hs">Série<b><span class="dotb">${M.wa}</span> – <span class="doto">${M.wb}</span></b></div><div class="hs">Manche<b>${Math.min(M.games.length+(M.stage==='post'?0:1),bo)} / ${bo}</b></div></div>
  <div class="mgrid"><div><div class="stage"><canvas id="cv"></canvas>
  <div class="bug"><div class="bt b">${esc(u.short)}</div><div class="bs" id="sA">${sc[0]}</div><div class="bc"><span id="clk">${M.stage==='post'?'FIN':'5:00'}</span><small id="clks">${M.stage==='live'?'':'MANCHE '+Math.min(M.games.length+(M.stage==='post'?0:1),bo)}</small></div><div class="bs" id="sB">${sc[1]}</div><div class="bt o">${esc(o.short)}</div></div>
  <div class="boosts l" id="bl"></div><div class="boosts r" id="br"></div><div class="banner" id="ban"></div><div class="cast" id="cast"></div></div>
  <div class="row" style="margin-top:12px" id="ctl"></div></div>
  <div class="card" id="side" style="align-self:start"></div></div></div>`;
  M.live=true;sizeCanvas();v2Sync();
  if(M.stage==='pre')preMatch();else if(M.stage==='post')postView();else liveView();v2Sync();
}
function analystReport(o){const ps=o.starters.map(pl);const k=avg(ps.map(p=>know(p.id)));const an=skillOf('analyst');
  const weak=k<25?null:(()=>{const a={};for(const kk of ['aer','def','rot','bst','tir','pas'])a[kk]=avg(ps.map(p=>p.a[kk]));return Object.entries(a).sort((x,y)=>x[1]-y[1])[0][0]})();
  return `<div class="ch">${ic('eye',18)}<h3>Rapport de l’analyste</h3></div><div style="display:grid;gap:8px">${ps.map(p=>`<div class="pc" data-a="player" data-id="${p.id}" style="cursor:pointer">${pface(p,38)}<div style="flex:1"><div class="pn">${esc(p.name)}</div>${roleTag(o.role[p.id]||p.role)}</div>${obHtml(p,true)}</div>`).join('')}</div>
  <p class="small" style="margin-top:12px">Style ${TACO.style.find(x=>x[0]===o.tac.style)[1].toLowerCase()}, pression ${TACO.press[o.tac.press][1].toLowerCase()}, démos ${TACO.demo[o.tac.demo][1].toLowerCase()}.</p>
  <p class="small">${weak?`Point faible : <b>${ANAME[weak].toLowerCase()}</b>. ${weak==='def'||weak==='rot'?'Un tempo rapide et des passing plays devraient créer des trous.':weak==='bst'?'Volez leur boost pour les étouffer.':weak==='aer'?'Le jeu aérien devrait faire mal.':'Mettez de la pression haute.'}`:'Trop peu d’informations pour un rapport fiable. Recrutez un analyste ou observez leurs joueurs.'}${an<8?' <span class="mute">(analyste peu expérimenté)</span>':''}</p>`}
function tacQuick(){const u=U();return ['tempo','press','boost','style','demo'].map(k=>`<div style="margin-bottom:10px"><div class="tiny mute" style="margin-bottom:3px">${TACN[k]}</div>${seg(k,TACO[k],u.tac[k])}</div>`).join('')}
function startPos(){const u=U();return kickPos({s:[{pl:u.starters.map(id=>({p:pl(id)}))},{pl:M.o.starters.map(id=>({p:pl(id)}))}]})}
function preMatch(){RD.teams=[U(),M.o];rdSet(startPos());drawStatic();$('#side').innerHTML=analystReport(M.o)+`<div class="ch" style="margin:16px -16px 12px;border-top:1px solid var(--line)">${ic('target',18)}<h3>Vos consignes</h3></div>${tacQuick()}`;
  $('#ctl').innerHTML=`<button class="go" data-a="mWatch">${ic('play',18)} Regarder la manche ${M.wa+M.wb+1}</button><button class="btn g" data-a="mSimSeries">Simuler la série</button><button class="btn g" data-a="tab" data-v="tac">Changer le trio</button>`}
function liveView(){if(M.cam===undefined)M.cam='auto';G3.cam3=M.cam;const u3=U();$('#ctl').innerHTML=`<div class="mctl"><div class="mctl-g"><span class="camseg"><span class="mctl-l">Caméra</span>${seg2('mCam',[['auto','Derrière la voiture'],['tv','Vue TV']].concat((M.g?M.g.s[0].pl.map(x=>x.p.id):u3.starters).map((id,i)=>[String(i),pl(id).name])),String(M.cam))}</span></div>
  <div class="mctl-g"><span class="mctl-l">Vitesse</span>${seg2('mSpeed',[['1','×1'],['2','×2'],['4','×4']],String(M.speed))}</div>
  <div class="mctl-g">${ibtn('mSnd',SND.on,'vol','Son du match')}${ibtn('mVoice',SND.voice,'mic','Commentateurs')}</div>
  <div class="mctl-g mctl-fin"><button class="btn g s" data-a="clips">Mes extraits (${CLIPS.count()})</button><button class="btn g s" data-a="mSkip" id="mSkipB">Finir la manche</button></div></div>`;skipTick();
  $('#side').innerHTML=`<div class="ch">${ic('mail',18)}<h3>Commentaire en direct</h3></div><div class="feed" id="feed"></div><div class="ch" style="margin:16px -16px 12px;border-top:1px solid var(--line)">${ic('target',18)}<h3>Consignes en direct</h3></div>${tacQuick()}<div id="subs"></div>`;subMaj();for(const f of M.feed.slice(-40))feedAdd(f)}
/* Remplacements en direct (#266) : chaque joueur du banc peut entrer à la place d'un joueur sur le terrain, au prochain engagement. */
function subMaj(){const el=$('#subs'),g=M.g;if(!el||!g)return;const u=U(),sd=g.s[0],on=sd.pl.map(x=>x.p.id),banc=u.roster.filter(id=>!on.includes(id));
  if(!banc.length){el.innerHTML='';return}const att=(g.chg||[]).filter(c=>c[0]===0);
  el.innerHTML=`<div class="ch" style="margin:16px -16px 12px;border-top:1px solid var(--line)">${ic('swap',18)}<h3>Remplacements</h3></div><p class="tiny mute" style="margin:0 0 8px">Le changement se fait au prochain engagement (après un but ou avant la prolongation).</p>`+
    banc.map(id=>{const p=pl(id),a=att.find(c=>c[2]===id);return `<div style="margin-bottom:10px"><div class="pc">${pface(p,28)}<span class="pn">${esc(p.name)}</span>${roleTag(u.role[id]||p.role)}<span class="tiny mute">Fatigue ${Math.round(p.fat)} %</span></div>
      <div class="row" style="gap:6px;margin-top:6px">${a?`<span class="tiny">Entre à la place de <b>${esc(sd.pl[a[1]].p.name)}</b></span><button class="btn g s" data-a="mSubX" data-v="${a[1]}">Annuler</button>`:sd.pl.map((x,k)=>`<button class="btn g s" data-a="mSub" data-id="${id}" data-v="${k}" aria-label="Faire entrer ${esc(p.name)} à la place de ${esc(x.p.name)}">Pour ${esc(x.p.name)}</button>`).join('')}</div></div>`}).join('')}
/* « Finir la manche » bloqué pendant les 30 premières secondes (temps réel) de chaque manche, décompte sur le bouton. */
const SKIP_LOCK=30000;
function skipTick(){clearTimeout(M.skipT);const b=$('#mSkipB');if(!b)return;const r=Math.ceil(((M.skipAt||0)-Date.now())/1000);b.disabled=r>0;b.textContent=r>0?`Finir la manche (${r} s)`:'Finir la manche';b.title=r>0?'Disponible 30 secondes après le début de la manche':'';if(r>0)M.skipT=setTimeout(skipTick,250)}
function feedAdd(ev){const f=$('#feed');if(!f)return;const d=document.createElement('div');if(ev.goal>=0)d.className=ev.goal===0?'gb':'go2';const t=ev.tEnd>300?`+${fmtT(ev.tEnd-300)}`:fmtT(300-ev.tEnd);d.innerHTML=`<span class="tm">${t}</span>`+(ev.cast&&ev.cast.length?ev.cast.map(l=>`<span class="cl ${l.c?'an':''}">${l.c?'<b>Consultant</b> ':''}${esc(l.txt)}</span>`).join(''):esc(ev.txt));f.prepend(d);while(f.children.length>60)f.lastChild.remove()}
/* bouton icône à bascule (#299) : son, commentateurs ; état lu par les lecteurs d'écran (aria-pressed) */
const ibtn=(a,on,i,t)=>`<button type="button" class="ib${on?' on':''}" data-a="${a}" aria-pressed="${on}" title="${t}" aria-label="${t}">${ic(i,18)}</button>`;
function ibtnMaj(el,on){el.classList.toggle('on',on);el.setAttribute('aria-pressed',on)}
const fmtT=s=>{s=Math.max(0,Math.round(s));return Math.floor(s/60)+':'+String(s%60).padStart(2,'0')};
function hud(ev){const a=$('#sA'),b=$('#sB'),c=$('#clk'),cs=$('#clks');if(a){a.textContent=ev.sc[0];b.textContent=ev.sc[1]}if(c){c.textContent=ev.tEnd>300?'+'+fmtT(ev.tEnd-300):fmtT(300-ev.tEnd);cs.textContent=M.g.ot?'PROLONGATION':''}
  const bl=$('#bl'),br=$('#br');if(bl){const row=i=>{const q=ev.pos[i];return `<div class="bb">${esc(q.name)}${bar(q.vis?q.boost:0,i<3?'#3d8cff':'#ff9233')}</div>`};const on=i=>!ev.pos[i].absent;bl.innerHTML=[0,1,2].filter(on).map(row).join('');br.innerHTML=[3,4,5].filter(on).map(row).join('')}
  const bn=$('#ban');if(bn&&(ev.kind==='goal'||ev.kind==='demo')){const nm=ev.act?ev.act.p.name:'';bn.innerHTML=ev.kind==='goal'?`<div class="${ev.goal===0?'b':'o'}">BUT !<span>${esc(nm)}</span></div>`:`<div class="n">DÉMO · ${esc(nm)}</div>`;const el=bn.firstChild;setTimeout(()=>{if(el.parentNode)el.remove()},ev.kind==='goal'?2400:1300)}}
function castShow(ev){try{SND.say(ev)}catch(e){}const el=$('#cast');if(!el||!ev.cast||!ev.cast.length)return;const l=ev.cast.find(x=>!x.c)||ev.cast[0];el.innerHTML=`<b>${l.c?'Consultant':'Commentateur'}</b>${esc(l.txt)}`;el.classList.add('on');clearTimeout(el._t);el._t=setTimeout(()=>el.classList.remove('on'),ev.kind==='goal'?6000:2600)}
function startLiveGame(){const u=U();RD.teams=[u,M.o];M.ctx={lan:S.event.lan,n:S.event.n||3};M.g=new Game(mkSide(u,M.ctx),mkSide(M.o,M.ctx));M.stage='live';M.feed=[];M.ev=null;M.skipAt=Date.now()+SKIP_LOCK;render();rdSet(kickPos(M.g));RD.t=0;M.raf=requestAnimationFrame(loop)}
function kickPos(g){const pos=[];for(let i=0;i<2;i++){const si=i===0?1:-1;g.s[i].pl.forEach((x,k)=>{pos[i*3+k]={x:-si*[.5,.75,.92][k],y:[.5*si,-.07*si,0][k],vis:true,team:i,name:x.p.name,boost:33}})}return fillPos(pos)}
function loop(ts){if(UI.tab!=='match'||M.stage!=='live'){VOX.stop();return}const cv=$('#cv');if(!cv)return;
  if(!M.ev||ts-M.t0>=M.dur){const ev=M.g.step();if(!ev){endLiveGame();return}M.ev=ev;M.t0=ts;M.dur=ev.dur*1000/(3*M.speed)*(ev.kind==='goal'?2.4:1);if(ev.kind==='kick'&&G3.ok)M.dur=Math.max(M.dur,(RD.reset||RD.first?3400:1800)/M.speed);RD.spd=M.speed;try{ev.cast=castLines(M.g,ev)}catch(e){console.warn(e)}if(ev.kind==='kick'&&G3.ok)setTimeout(()=>castShow(ev),M.dur*.5);else castShow(ev);rdEvent(ev,M.dur,ts);if(ev.kind==='goal'&&G3.ok)M.dur=RD.bdur+(M.speed<4?1300+3100/.55*1000/1000+600:1600);M.feed.push(ev);feedAdd(ev);hud(ev);if(ev.chg)liveView()}
  rdFrame(cv,ts);M.raf=requestAnimationFrame(loop)}
function endLiveGame(){cancelAnimationFrame(M.raf);const g=M.g;SND.end(g);postGame(g,M.ctx);aiAdjust(M.o,g.sc[1]<g.sc[0]);M.games.push([...g.sc]);if(g.sc[0]>g.sc[1])M.wa++;else M.wb++;M.last=g;M.stage='post';render()}
function postView(){const g=M.last,need=Math.ceil(M.bo/2),over=M.wa>=need||M.wb>=need;RD.teams=[U(),M.o];rdSet(startPos());drawStatic();
  const rows=sd=>sd.pl.concat(sd.sortis||[]).map(x=>`<tr><td><div class="pc">${pface(x.p,28)}<span class="pn">${esc(x.p.name)}</span>${x.sortie!=null?' <span class="tiny mute">sorti</span>':x.entree!=null?' <span class="tiny mute">entré</span>':''}${g.mvp===x?' <span class="tag" style="background:var(--warn);color:#111">MVP</span>':''}</div></td><td class="num">${x.st.g}</td><td class="num">${x.st.as}</td><td class="num">${x.st.sv}</td><td class="num">${x.st.sh}</td><td class="num">${x.st.dm}</td><td class="num vn ${x.rt>=7.5?'good':x.rt<5.5?'bad':''}">${x.rt.toFixed(1)}</td></tr>`).join('');
  $('#side').innerHTML=`<div class="ch">${ic('star',18)}<h3>Manche ${M.games.length} : ${g.sc[0]} – ${g.sc[1]}${g.ot?' (prol.)':''}</h3></div><div class="kpis" style="grid-template-columns:repeat(3,minmax(0,1fr));margin-bottom:12px"><div class="kp" style="padding:8px"><div><b style="font-size:18px">${g.shots[0]}–${g.shots[1]}</b><span>Tirs</span></div></div><div class="kp" style="padding:8px"><div><b style="font-size:18px">${Math.round(g.pt[0]/(g.pt[0]+g.pt[1])*100)} %</b><span>Possession</span></div></div><div class="kp" style="padding:8px"><div><b style="font-size:18px">${g.dm[0]}–${g.dm[1]}</b><span>Démos</span></div></div></div>
  ${pqHtml(g,M.feed||[],U().tac)}<div class="scroll"><table><tr><th>Joueur</th><th class="num">B</th><th class="num">P</th><th class="num">A</th><th class="num">T</th><th class="num">D</th><th class="num">Note</th></tr><tr><td colspan="7" class="dotb tiny">${esc(U().name)}</td></tr>${rows(g.s[0])}<tr><td colspan="7" class="doto tiny">${esc(M.o.name)}</td></tr>${rows(g.s[1])}</table></div>${over?'':`<div class="ch" style="margin:16px -16px 12px;border-top:1px solid var(--line)">${ic('target',18)}<h3>Ajustements</h3></div>${tacQuick()}`}`;
  $('#ctl').innerHTML=over?`<b class="d ${M.wa>M.wb?'good':'bad'}" style="font-size:20px">${M.wa>M.wb?'Série gagnée':'Série perdue'} ${M.wa}–${M.wb}</b><button class="go" data-a="mEnd">Retour au tournoi ${ic('arrow',18)}</button>`:`<button class="go" data-a="mWatch">${ic('play',18)} Regarder la manche ${M.games.length+1}</button><button class="btn g" data-a="mSimSeries">Simuler la fin de la série</button>`;
  const bn=$('#ban');if(bn)bn.innerHTML=`<div class="n">${over?(M.wa>M.wb?'VICTOIRE':'DÉFAITE'):`FIN DE LA MANCHE ${M.games.length}`}<span>${g.sc[0]} – ${g.sc[1]}</span></div>`;}
function finishSeries(){const m=M.m,u=U();const uA=m.a===S.user;seriesAfter(u,M.o,M.wa>M.wb);profRecord(M.games,M.wa>M.wb);gainToast(gainSerie(M.wa>M.wb,M.wa,M.o),M.wa>M.wb);m.wa=uA?M.wa:M.wb;m.wb=uA?M.wb:M.wa;m.games=M.games.map(s=>uA?s:[s[1],s[0]]);m.w=M.wa>M.wb?S.user:M.o.id;M.live=false;
  progressEvent();save();UI.tab='comp';render()}
function simRestSeries(){const need=Math.ceil(M.bo/2);while(M.wa<need&&M.wb<need){const g=playGame(U(),M.o,{lan:S.event.lan,n:S.event.n||3});aiAdjust(M.o,g.sc[1]<g.sc[0]);M.games.push([...g.sc]);M.last=g;if(g.sc[0]>g.sc[1])M.wa++;else M.wb++}M.stage='post';render()}
function sizeCanvas(){const c=$('#cv');if(!c)return;const r=c.getBoundingClientRect();const d=Math.min(2,window.devicePixelRatio||1);c.width=Math.max(10,Math.round(r.width*d));c.height=Math.max(10,Math.round(r.height*d));c._d=d}
function drawStatic(){const c=$('#cv');if(c){RD.t=0;rdDraw(c);if(G3.ok&&!window.matchMedia('(prefers-reduced-motion: reduce)').matches)g3Idle()}}
function drawFrame(){drawStatic()}

/* Actions des boutons de cet écran (attribut data-a), lancées par le clic commun de js/demarrage.js (#268). */
Object.assign(ACTIONS,{
  prematch:()=>{UI.tab='match';M.live=false;render()},
  simEvent:()=>{progressEvent();save();render()},
  mWatch:()=>{startLiveGame()},
  mSimSeries:()=>{cancelAnimationFrame(M.raf);simRestSeries()},
  mSkip:()=>{if(Date.now()<(M.skipAt||0))return;cancelAnimationFrame(M.raf);const g=M.g;while(!g.done){M.feed.push(g.step())}endLiveGame()},
  mSnd:({el})=>{SND.init();SND.set(!SND.on);ibtnMaj(el,SND.on)},
  mVoice:({el})=>{SND.setVoice(!SND.voice);ibtnMaj(el,SND.voice)},
  mCam:({v,el})=>{M.cam=v;G3.cam3=v;G3.camHold=0;el.parentElement.querySelectorAll('button').forEach(b=>b.classList.toggle('on',b===el))},
  mVue:({v})=>v2Set(v),
  mSpeed:({v,el})=>{M.speed=+v;el.parentElement.querySelectorAll('button').forEach(b=>b.classList.toggle('on',b===el))},
  mSub:({id,v})=>{if(M.g&&M.g.remplacer(0,+v,id))subMaj()},
  mSubX:({v})=>{if(M.g){M.g.annulerRemplacement(0,+v);subMaj()}},
  mEnd:()=>finishSeries()
});
