/* RL Manager · Écran du match, écrans de départ, actions et démarrage.
   Scripts classiques chargés dans l'ordre par index.html (pas de modules : le jeu s'ouvre aussi en double-cliquant index.html). */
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
  M.live=true;sizeCanvas();
  if(M.stage==='pre')preMatch();else if(M.stage==='post')postView();else liveView();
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
function liveView(){if(M.cam===undefined)M.cam='auto';G3.cam3=M.cam;const u3=U();$('#ctl').innerHTML=`<span class="small mute">Caméra</span>${seg2('mCam',[['auto','Derrière la voiture'],['tv','Vue TV']].concat((M.g?M.g.s[0].pl.map(x=>x.p.id):u3.starters).map((id,i)=>[String(i),pl(id).name])),String(M.cam))}<span class="small mute">Vitesse</span>${seg2('mSpeed',[['1','×1'],['2','×2'],['4','×4']],String(M.speed))}<button class="btn g s" data-a="mSnd">${SND.on?'Son activé':'Son coupé'}</button><button class="btn g s" data-a="mVoice">${SND.voice?'Commentateurs activés':'Commentateurs coupés'}</button><button class="btn g s" data-a="clips">Mes extraits (${CLIPS.count()})</button><button class="btn g s" data-a="mSkip">Finir la manche</button>`;
  $('#side').innerHTML=`<div class="ch">${ic('mail',18)}<h3>Commentaire en direct</h3></div><div class="feed" id="feed"></div><div class="ch" style="margin:16px -16px 12px;border-top:1px solid var(--line)">${ic('target',18)}<h3>Consignes en direct</h3></div>${tacQuick()}`;for(const f of M.feed.slice(-40))feedAdd(f)}
function feedAdd(ev){const f=$('#feed');if(!f)return;const d=document.createElement('div');if(ev.goal>=0)d.className=ev.goal===0?'gb':'go2';const t=ev.tEnd>300?`+${fmtT(ev.tEnd-300)}`:fmtT(300-ev.tEnd);d.innerHTML=`<span class="tm">${t}</span>`+(ev.cast&&ev.cast.length?ev.cast.map(l=>`<span class="cl ${l.c?'an':''}"><b>${l.c?'Consultant':'Commentateur'}</b> ${esc(l.txt)}</span>`).join(''):esc(ev.txt));f.prepend(d);while(f.children.length>60)f.lastChild.remove()}
const fmtT=s=>{s=Math.max(0,Math.round(s));return Math.floor(s/60)+':'+String(s%60).padStart(2,'0')};
function hud(ev){const a=$('#sA'),b=$('#sB'),c=$('#clk'),cs=$('#clks');if(a){a.textContent=ev.sc[0];b.textContent=ev.sc[1]}if(c){c.textContent=ev.tEnd>300?'+'+fmtT(ev.tEnd-300):fmtT(300-ev.tEnd);cs.textContent=M.g.ot?'PROLONGATION':''}
  const bl=$('#bl'),br=$('#br');if(bl){const row=i=>{const q=ev.pos[i];return `<div class="bb">${esc(q.name)}${bar(q.vis?q.boost:0,i<3?'#3d8cff':'#ff9233')}</div>`};const on=i=>!ev.pos[i].absent;bl.innerHTML=[0,1,2].filter(on).map(row).join('');br.innerHTML=[3,4,5].filter(on).map(row).join('')}
  const bn=$('#ban');if(bn&&(ev.kind==='goal'||ev.kind==='demo')){const nm=ev.act?ev.act.p.name:'';bn.innerHTML=ev.kind==='goal'?`<div class="${ev.goal===0?'b':'o'}">BUT !<span>${esc(nm)}</span></div>`:`<div class="n">DÉMO · ${esc(nm)}</div>`;const el=bn.firstChild;setTimeout(()=>{if(el.parentNode)el.remove()},ev.kind==='goal'?2400:1300)}}
function castShow(ev){try{SND.say(ev)}catch(e){}const el=$('#cast');if(!el||!ev.cast||!ev.cast.length)return;const l=ev.cast.find(x=>!x.c)||ev.cast[0];el.innerHTML=`<b>${l.c?'Consultant':'Commentateur'}</b>${esc(l.txt)}`;el.classList.add('on');clearTimeout(el._t);el._t=setTimeout(()=>el.classList.remove('on'),ev.kind==='goal'?6000:2600)}
function startLiveGame(){const u=U();RD.teams=[u,M.o];M.ctx={lan:S.event.lan,n:S.event.n||3};M.g=new Game(mkSide(u,M.ctx),mkSide(M.o,M.ctx));M.stage='live';M.feed=[];M.ev=null;render();rdSet(kickPos(M.g));RD.t=0;M.raf=requestAnimationFrame(loop)}
function kickPos(g){const pos=[];for(let i=0;i<2;i++){const si=i===0?1:-1;g.s[i].pl.forEach((x,k)=>{pos[i*3+k]={x:-si*[.5,.75,.92][k],y:[.5*si,-.07*si,0][k],vis:true,team:i,name:x.p.name,boost:33}})}return fillPos(pos)}
function loop(ts){if(UI.tab!=='match'||M.stage!=='live'){VOX.stop();return}const cv=$('#cv');if(!cv)return;
  if(!M.ev||ts-M.t0>=M.dur){const ev=M.g.step();if(!ev){endLiveGame();return}M.ev=ev;M.t0=ts;M.dur=ev.dur*1000/(3*M.speed)*(ev.kind==='goal'?2.4:1);if(ev.kind==='kick'&&G3.ok)M.dur=Math.max(M.dur,(RD.reset||RD.first?3400:1800)/M.speed);RD.spd=M.speed;try{ev.cast=castLines(M.g,ev)}catch(e){console.warn(e)}if(ev.kind==='kick'&&G3.ok)setTimeout(()=>castShow(ev),M.dur*.5);else castShow(ev);rdEvent(ev,M.dur,ts);if(ev.kind==='goal'&&G3.ok)M.dur=RD.bdur+(M.speed<4?1300+3100/.55*1000/1000+600:1600);M.feed.push(ev);feedAdd(ev);hud(ev)}
  rdFrame(cv,ts);M.raf=requestAnimationFrame(loop)}
function endLiveGame(){cancelAnimationFrame(M.raf);const g=M.g;SND.end(g);postGame(g,M.ctx);aiAdjust(M.o,g.sc[1]<g.sc[0]);M.games.push([...g.sc]);if(g.sc[0]>g.sc[1])M.wa++;else M.wb++;M.last=g;M.stage='post';render()}
function postView(){const g=M.last,need=Math.ceil(M.bo/2),over=M.wa>=need||M.wb>=need;RD.teams=[U(),M.o];rdSet(startPos());drawStatic();
  const rows=sd=>sd.pl.map(x=>`<tr><td><div class="pc">${pface(x.p,28)}<span class="pn">${esc(x.p.name)}</span>${g.mvp===x?' <span class="tag" style="background:var(--warn);color:#111">MVP</span>':''}</div></td><td class="num">${x.st.g}</td><td class="num">${x.st.as}</td><td class="num">${x.st.sv}</td><td class="num">${x.st.sh}</td><td class="num">${x.st.dm}</td><td class="num vn ${x.rt>=7.5?'good':x.rt<5.5?'bad':''}">${x.rt.toFixed(1)}</td></tr>`).join('');
  $('#side').innerHTML=`<div class="ch">${ic('star',18)}<h3>Manche ${M.games.length} : ${g.sc[0]} – ${g.sc[1]}${g.ot?' (prol.)':''}</h3></div><div class="kpis" style="grid-template-columns:repeat(3,minmax(0,1fr));margin-bottom:12px"><div class="kp" style="padding:8px"><div><b style="font-size:18px">${g.shots[0]}–${g.shots[1]}</b><span>Tirs</span></div></div><div class="kp" style="padding:8px"><div><b style="font-size:18px">${Math.round(g.pt[0]/(g.pt[0]+g.pt[1])*100)} %</b><span>Possession</span></div></div><div class="kp" style="padding:8px"><div><b style="font-size:18px">${g.dm[0]}–${g.dm[1]}</b><span>Démos</span></div></div></div>
  <div class="scroll"><table><tr><th>Joueur</th><th class="num">B</th><th class="num">P</th><th class="num">A</th><th class="num">T</th><th class="num">D</th><th class="num">Note</th></tr><tr><td colspan="7" class="dotb tiny">${esc(U().name)}</td></tr>${rows(g.s[0])}<tr><td colspan="7" class="doto tiny">${esc(M.o.name)}</td></tr>${rows(g.s[1])}</table></div>${over?'':`<div class="ch" style="margin:16px -16px 12px;border-top:1px solid var(--line)">${ic('target',18)}<h3>Ajustements</h3></div>${tacQuick()}`}`;
  $('#ctl').innerHTML=over?`<b class="d ${M.wa>M.wb?'good':'bad'}" style="font-size:20px">${M.wa>M.wb?'Série gagnée':'Série perdue'} ${M.wa}–${M.wb}</b><button class="go" data-a="mEnd">Retour au tournoi ${ic('arrow',18)}</button>`:`<button class="go" data-a="mWatch">${ic('play',18)} Regarder la manche ${M.games.length+1}</button><button class="btn g" data-a="mSimSeries">Simuler la fin de la série</button>`;
  const bn=$('#ban');if(bn)bn.innerHTML=`<div class="n">${over?(M.wa>M.wb?'VICTOIRE':'DÉFAITE'):`FIN DE LA MANCHE ${M.games.length}`}<span>${g.sc[0]} – ${g.sc[1]}</span></div>`;}
function finishSeries(){const m=M.m,u=U();const uA=m.a===S.user;seriesAfter(u,M.o,M.wa>M.wb);profRecord(M.games,M.wa>M.wb);{const gp=MGAIN(M.wa>M.wb,M.wa);S.budget+=gp;finLog(`Gain de match contre ${M.o.name}`,gp);gainToast(gp,M.wa>M.wb)}m.wa=uA?M.wa:M.wb;m.wb=uA?M.wb:M.wa;m.games=M.games.map(s=>uA?s:[s[1],s[0]]);m.w=M.wa>M.wb?S.user:M.o.id;M.live=false;
  progressEvent();save();UI.tab='comp';render()}
function simRestSeries(){const need=Math.ceil(M.bo/2);while(M.wa<need&&M.wb<need){const g=playGame(U(),M.o,{lan:S.event.lan,n:S.event.n||3});aiAdjust(M.o,g.sc[1]<g.sc[0]);M.games.push([...g.sc]);M.last=g;if(g.sc[0]>g.sc[1])M.wa++;else M.wb++}M.stage='post';render()}
function sizeCanvas(){const c=$('#cv');if(!c)return;const r=c.getBoundingClientRect();const d=Math.min(2,window.devicePixelRatio||1);c.width=Math.max(10,Math.round(r.width*d));c.height=Math.max(10,Math.round(r.height*d));c._d=d}
function drawStatic(){const c=$('#cv');if(c){RD.t=0;rdDraw(c);if(G3.ok&&!window.matchMedia('(prefers-reduced-motion: reduce)').matches)g3Idle()}}
function drawFrame(){drawStatic()}

/* ---------- setup ---------- */
const DEMO={};
function stopDemo(){if(DEMO.raf)cancelAnimationFrame(DEMO.raf);DEMO.raf=0}
/* ---------- création de carrière en 4 étapes : manager, club, offre, signature (#146) ---------- */
const CREA_ET=['Le manager','Le club','L’offre','La signature'];
function creaNeg(t){const st=UI.setup;if(st.neg&&st.neg.tid===t.id)return st.neg;
  return st.neg={tid:t.id,pat:3,dur:t.rep<30?1:2,sal:Math.round((1.6+t.rep*.05)*10)/10,conf:60,done:{},log:[{w:'p',t:`Bienvenue ! Nous cherchons quelqu’un pour faire grandir ${t.name}. Voici notre proposition, elle est honnête pour un club de notre taille.`}]}}
function creaAsk(k){const st=UI.setup,t=S.teams[st.tid],n=creaNeg(t);if(n.pat<=0||n.done[k])return;n.pat--;n.done[k]=1;
  const ask={sal:'Je voudrais un meilleur salaire.',dur:'Je voudrais une saison de plus pour construire le projet.'}[k];n.log.push({w:'m',t:ask});
  const ok=Math.random()<(k==='sal'?.5:.6)+(n.pat*.08);
  if(ok&&k==='sal'){n.sal=Math.round(n.sal*1.2*10)/10;n.conf-=4;n.log.push({w:'p',t:`D’accord pour ${String(n.sal).replace('.',',')} k€ par mois. Mais à ce prix-là, j’attends des résultats rapidement.`})}
  else if(ok){n.dur=Math.min(3,n.dur+1);n.conf-=3;n.log.push({w:'p',t:`Va pour ${n.dur} saisons. Je vous fais confiance sur la durée, ne me faites pas regretter ce choix.`})}
  else{n.conf-=2;n.log.push({w:'p',t:k==='sal'?'Impossible, notre budget ne le permet pas. L’offre reste la même.':'Une saison de plus ? Prouvez d’abord ce que vous valez.'})}
  if(n.pat<=0)n.log.push({w:'p',t:'Bon, on a assez discuté. C’est mon offre définitive.'});
  try{SND.init();SND.tone(ok?520:300,ok?780:220,.14,.18)}catch(_){}render()}
function renderSetup(){
  if(!S)newWorld();
  const st=UI.setup;st.step=st.step||1;const ts=Object.values(S.teams).filter(t=>t.region===st.reg).sort((a,b)=>a.rep-b.rep).slice(0,8);if(!ts.find(t=>t.id===st.tid))st.tid=ts[1].id;
  const t=S.teams[st.tid];document.documentElement.style.setProperty('--club','#ff8a1f');
  const nomM=esc(st.man||'Manager'),nomC=esc(st.name||t.name),k=st.step;
  const etapes=`<ol class="crea-et">${CREA_ET.map((n,i)=>`<li class="${i+1<k?'fait':i+1===k?'on':''}">${i+1<k?`<button type="button" data-a="crea" data-v="${i+1}">`:'<span>'}<b>${i+1}</b>${n}${i+1<k?'</button>':'</span>'}</li>`).join('')}</ol>`;
  const nav=(prev,next,lbl)=>`<div class="row crea-nav">${prev?`<button type="button" class="btn g" data-a="crea" data-v="${prev}">← Retour</button>`:''}<span class="sp"></span>${next?`<button type="button" class="go" data-a="crea" data-v="${next}">${lbl} ${ic('arrow',18)}</button>`:''}</div>`;
  let body;
  if(k===1)body=`<div class="crea-2c"><div class="grid" style="gap:14px;align-content:start"><h2>Qui êtes-vous ?</h2><p class="mute" style="margin:0">Un manager inconnu, un carnet d’adresses vide et une envie folle de gagner. Tout commence ici.</p>
    <label class="f">Votre nom de manager<input type="text" id="sman" value="${esc(st.man)}" placeholder="Ex. Tim" maxlength="24"></label>
    <div><div class="small mute" style="margin-bottom:4px">Région où vous voulez percer</div>${seg2('sreg',[['EU','Europe'],['NA','Amérique du Nord']],st.reg)}</div>
    <label class="small" style="display:flex;gap:8px;cursor:pointer;align-items:flex-start"><input type="checkbox" data-fictif ${S.fictif?'checked':''} style="margin-top:3px"> <span><b>Monde fictif</b> : noms de joueurs, clubs et écussons inventés, sans aucun vrai joueur ni vrai club</span></label></div>
    <div class="crea-carte"><div class="cc-top">${plogo(PROF.logo,64)}<span class="tiny">LICENCE DE MANAGER</span></div><b id="cmNom">${st.man?esc(st.man):'Votre nom'}</b><div class="cc-l"><span>Région</span><b>${st.reg==='EU'?'Europe':'Amérique du Nord'}</b></div><div class="cc-l"><span>Expérience</span><b>Débutant</b></div><div class="cc-l"><span>Réputation</span><b>${'★'}<span style="opacity:.3">★★★★</span></b></div></div></div>${nav(0,2,'Choisir un club')}`;
  else if(k===2)body=`<h2>Quel club vous tente ?</h2><p class="mute" style="margin:0 0 4px">Les ${ts.length} clubs les plus modestes de la région cherchent un manager. Plus le club est petit, plus l’exploit sera beau.</p>
    <div class="crea-clubs">${ts.map((c,i)=>`<button type="button" class="cclub ${c.id===st.tid?'on':''}" style="--tc:${c.col[0]};animation-delay:${i*.04}s" data-a="stid" data-id="${c.id}" aria-pressed="${c.id===st.tid}">${crest(c,52)}<span class="cc-n"><b>${esc(c.name)}</b><span class="tiny mute">Réputation ${c.rep}<br>Budget ${keur(c.budget)}</span></span><span class="ob sm ${obc(teamOvr(c))}">${teamOvr(c)}</span><span class="cc-trio">${c.starters.map(id=>face(id,c.col,30)).join('')}</span><span class="cc-obj">${ic('target',14)} ${objFor(c.rep).text}</span></button>`).join('')}</div>
    <label class="f">Renommer l’équipe (facultatif)<input type="text" id="sname" value="${esc(st.name)}" placeholder="Garder « ${esc(t.name)} »" maxlength="28"></label>${nav(1,3,'Rencontrer le président')}`;
  else if(k===3){const n=creaNeg(t),fin=n.pat<=0;
    body=`<div class="crea-neg"><div class="cn-chat"><div class="row" style="gap:12px">${crest(t,48)}<div><b>Président de ${nomC}</b><div class="tiny mute">Patience : <span class="cn-pat">${[0,1,2].map(i=>`<i class="${i<n.pat?'on':''}"></i>`).join('')}</span></div></div></div>
      <div class="cn-log" id="cnlog">${n.log.map((m,i)=>`<div class="bul ${m.w}${i>=n.log.length-2?' neuf':''}">${esc(m.t)}</div>`).join('')}</div>
      <div class="cn-act"><button type="button" class="btn g" data-a="creaAsk" data-v="sal" ${fin||n.done.sal?'disabled':''}>${ic('fin',16)} Demander un meilleur salaire</button><button type="button" class="btn g" data-a="creaAsk" data-v="dur" ${fin||n.done.dur?'disabled':''}>${ic('comp',16)} Demander une saison de plus</button></div></div>
      <div class="cn-offre"><div class="tiny mute">OFFRE DE CONTRAT</div><h3>${nomC}</h3>
      <div class="cc-l"><span>Durée</span><b>${n.dur} saison${n.dur>1?'s':''}</b></div><div class="cc-l"><span>Salaire du manager</span><b>${String(n.sal).replace('.',',')} k€ / mois</b></div><div class="cc-l"><span>Budget du club</span><b>${keur(t.budget)}</b></div><div class="cc-l"><span>Objectif</span><b>${objFor(t.rep).text}</b></div>
      <div class="cn-conf"><div class="row"><span class="small">Confiance du président au départ</span><span class="sp"></span><b>${n.conf+(Object.keys(n.done).length?0:5)}</b></div><div class="cn-bar"><i style="width:${n.conf+(Object.keys(n.done).length?0:5)}%"></i></div><div class="tiny mute">${Object.keys(n.done).length?'Chaque demande use un peu sa confiance.':'Accepter sans rien demander : +5 de confiance.'} Sous 15, vous êtes licencié.</div></div></div></div>
      ${nav(2,4,'Accepter l’offre')}`}
  else{const n=creaNeg(t),conf=n.conf+(Object.keys(n.done).length?0:5),sg=st.signed;
    body=`<form id="setup" class="crea-sign ${sg?'signe':''}"><div class="contrat" style="--tc:${t.col[0]}"><div class="ct-h">${crest(t,56)}<div><div class="tiny">CONTRAT DE MANAGER</div><b>${nomC}</b></div><span class="sp"></span><span class="tiny">Saison ${S.season}</span></div>
      <p>Entre <b>${nomC}</b>, ci-après « le club », et <b>${nomM}</b>, ci-après « le manager ».</p>
      <ol><li>Le manager dirige l’équipe pendant <b>${n.dur} saison${n.dur>1?'s':''}</b>.</li><li>Il perçoit <b>${String(n.sal).replace('.',',')} k€ par mois</b>.</li><li>Le club confie au manager un budget de <b>${keur(t.budget)}</b>.</li><li>Objectif de la première saison : <b>${objFor(t.rep).text}</b>.</li></ol>
      <div class="ct-sig"><div><div class="sig-z"><span class="sig">${nomM}</span></div><div class="tiny mute">Le manager</div></div><div><div class="sig-z"><span class="sig pres">Le Président</span></div><div class="tiny mute">Pour le club</div></div></div>
      <div class="tampon" aria-hidden="true">OFFICIEL</div></div>
      ${sg?`<div class="flash"><span>OFFICIEL</span>${nomM} est le nouveau manager de ${nomC}</div><div class="confetti" aria-hidden="true">${Array.from({length:44},(_,i)=>`<i style="--x:${(i*37%100)}%;--d:${(i%7)*.12}s;--r:${i*47%360}deg;background:${[t.col[0],t.col[1],'#fff','#ffc53d'][i%4]}"></i>`).join('')}</div>`:''}
      <div class="row crea-nav">${sg?'':`<button type="button" class="btn g" data-a="crea" data-v="3">← Retour</button>`}<span class="sp"></span>${sg?`<button class="go" type="submit" style="justify-content:center">Commencer la carrière ${ic('arrow',18)}</button>`:`<button type="button" class="go" data-a="creaSign">${ic('star',18)} Signer le contrat</button>`}</div>
      <input type="hidden" id="sconf" value="${conf}"></form>`}
  $('#app').innerHTML=`<div class="accueil sous crea"><div class="acc-fond"><canvas id="cv"></canvas></div><div class="acc-voile"></div><div class="acc-titre" aria-hidden="true">CARRIÈRE</div>
  <div class="crea-box setup" data-k="${k}"><div class="row"><span class="acc-logo" style="font-size:15px">RL<b>MANAGER</b></span><span class="sp"></span><button type="button" class="btn g s" data-a="menu" data-v="main">${ic('home',16)} Menu</button>${gearBtn(1)}</div>${etapes}<div class="crea-corps">${body}</div></div></div>`;
  const lg=$('#cnlog');if(lg)lg.scrollTop=lg.scrollHeight;
  sizeCanvas();startDemo();
}
/* musique du menu : morceaux originaux générés en Web Audio (aucun fichier externe), passent par le volume général */
const MSTY=[['synth','Synthwave',100],['house','House',124],['phonk','Phonk',140],['lofi','Lo-fi',78],['trap','Trap',140]];
const MUS={on:(()=>{try{return localStorage.getItem('rlm_mus')!=='0'}catch(e){return true}})(),sty:(()=>{try{return localStorage.getItem('rlm_mus_s')||'synth'}catch(e){return 'synth'}})(),timer:0,
  set(on){this.on=on;try{localStorage.setItem('rlm_mus',on?'1':'0')}catch(e){}on?this.start():this.stop()},
  setSty(k){this.sty=k;try{localStorage.setItem('rlm_mus_s',k)}catch(e){}this.stop();this.start()},
  start(){if(this.timer||!this.on||!SND.ctx||(!UI.menu&&UI.tab==='match'))return;const c=SND.ctx;this.g=c.createGain();this.g.gain.value=1;this.g.connect(SND.master);let step=0,next=c.currentTime+.1;const st=MSTY.find(x=>x[0]===this.sty)||MSTY[0],dt=15/st[2];
    this.timer=setInterval(()=>{while(next<c.currentTime+.3){this.note(step,next,dt);next+=dt;step++}},100)},
  stop(){if(!this.timer)return;clearInterval(this.timer);this.timer=0;const g=this.g;g.gain.setTargetAtTime(0,SND.t(),.2);setTimeout(()=>g.disconnect(),1500)},
  note(i,t,dt){const c=SND.ctx,o=this.g,hz=m=>440*Math.pow(2,(m-69)/12),b=i%16,bar=(i>>4)%4;
    const v=(f,type,a,d,fq,f1)=>{const s=c.createOscillator(),g=c.createGain(),lp=c.createBiquadFilter();s.type=type;s.frequency.setValueAtTime(f,t);if(f1)s.frequency.exponentialRampToValueAtTime(f1,t+d);lp.type='lowpass';lp.frequency.value=fq;g.gain.setValueAtTime(0,t);g.gain.linearRampToValueAtTime(a,t+.01);g.gain.exponentialRampToValueAtTime(.001,t+d);s.connect(lp);lp.connect(g);g.connect(o);s.start(t);s.stop(t+d+.05)};
    const nz=(a,d,fq,type,at)=>{const s=c.createBufferSource(),f=c.createBiquadFilter(),g=c.createGain(),tt=at||t;s.buffer=SND.noise;f.type=type||'highpass';f.frequency.value=fq;g.gain.setValueAtTime(a,tt);g.gain.exponentialRampToValueAtTime(.001,tt+d);s.connect(f);f.connect(g);g.connect(o);s.start(tt,Math.random()*2);s.stop(tt+d+.05)};
    const kick=a=>v(150,'sine',a,.35,2000,40),snare=a=>{nz(a,.18,1800,'bandpass');v(190,'triangle',a*.6,.1,1000)},hat=(a,at)=>nz(a,.05,7000,'highpass',at);
    const s=this.sty;
    if(s==='house'){const ch=[[57,60,64,67],[53,57,60,64],[48,52,55,59],[55,59,62,65]][bar];
      if(b%4===0)kick(.5);if(b%4===2)hat(.12);if(b%8===4)nz(.18,.12,1400,'bandpass');
      if(b===3||b===6||b===11||b===14)ch.forEach(m=>v(hz(m),'square',.03,.18,1600));if(b%4===2)v(hz(ch[0]-24),'sawtooth',.14,.2,500)}
    else if(s==='phonk'){const sc=[53,56,58,60,63,65],mel=[0,0,3,0,2,0,3,4,0,0,3,0,5,4,3,2];
      if(b===0||b===10)kick(.42);if(b===8)snare(.3);if(b%2===0)hat(.09);
      if(b===0||b===6||b===10)v(hz(41+(bar===3?-2:0)),'sine',.22,.9,400,hz(39));
      if(b%2===0||b>12){const f=hz(sc[mel[b]]+12);v(f,'square',.05,.16,1200);v(f*1.48,'square',.035,.12,1500)}}
    else if(s==='lofi'){const ch=[[57,60,64,67],[50,53,57,60],[55,59,62,65],[48,52,55,59]][bar];
      if(b===0||b===7||b===10)kick(.35);if(b===4||b===12)snare(.13);if(b%2===0)hat(.04+Math.random()*.03);
      if(b===0)ch.forEach(m=>v(hz(m),'triangle',.05,dt*15,700));if(b===0||b===10)v(hz(ch[0]-24),'sine',.2,.6,300);
      if(b%4===2&&Math.random()<.6)v(hz(ch[(i>>2)%4]+12),'sine',.04,.5,1800);if(Math.random()<.3)nz(.012,.02,3000,'bandpass')}
    else if(s==='trap'){const r=[46,46,49,44][bar];
      if(b===0||b===7||b===11)kick(.45);if(b===8)snare(.32);hat(.08);if(b>=12&&bar%2)hat(.06,t+dt/2);
      if(b===0||b===11)v(hz(r-12),'sine',.25,1.2,350,hz(r-14));
      if(b===0)[r+12,r+15,r+19].forEach(m=>v(hz(m),'sawtooth',.02,dt*15,800));if(b%4===2)v(hz(r+24+[0,3,7,10][bar]),'triangle',.04,.25,2200)}
    else{const ch=[[57,60,64],[53,57,60],[48,52,55],[55,59,62]][bar];
      if(b===0)ch.forEach(m=>v(hz(m),'sawtooth',.035,dt*16,900));
      if(b%4===0)v(hz(ch[0]-24),'triangle',.22,.45,600);
      if(b%2===0||b>11)v(hz(ch[[0,1,2,1][b%4]]+12),'square',.04,.22,2400)}}};
/* ---------- écran d'accueil : menu en grandes tuiles (#142) ---------- */
/* illustrations originales en SVG (viewBox 320×180), dessinées pour RL Manager */
const TUART={
  car:`<svg viewBox="0 0 320 180" aria-hidden="true"><defs><linearGradient id="tuC1" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#ffd27a"/><stop offset="1" stop-color="#ff7a0f"/></linearGradient><linearGradient id="tuC2" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#2a3550"/><stop offset="1" stop-color="#0d121c"/></linearGradient></defs>
  <g opacity=".22" stroke="#fff" fill="none">${[0,1,2,3,4,5].map(i=>`<path d="M${150+i*28} 0 l-60 180"/>`).join('')}</g>
  <g transform="translate(206 26)"><path d="M10 0h60v10c0 26-14 42-30 46C24 52 10 36 10 10z" fill="url(#tuC1)" stroke="#fff6" stroke-width="2"/><path d="M10 8H0c0 16 8 24 16 26M70 8h10c0 16-8 24-16 26" fill="none" stroke="#ffc76b" stroke-width="5" stroke-linecap="round"/><rect x="34" y="56" width="12" height="14" fill="#ffb347"/><rect x="20" y="70" width="40" height="10" rx="3" fill="#ff9a3c"/><path d="M40 14l5 10 11 1-8 7 3 11-11-6-11 6 3-11-8-7 11-1z" fill="#fff" opacity=".9"/></g>
  <g transform="translate(40 92) rotate(-6)"><path d="M6 46 18 22c4-8 10-12 20-13l58-4c12 0 22 4 30 12l16 14c8 1 14 6 14 14v10H6z" fill="url(#tuC2)" stroke="#ff9a3c" stroke-width="2.5"/><path d="M44 14l50-3c8 0 15 3 20 9l8 9H34z" fill="#9ec9ff" opacity=".55"/><rect x="128" y="40" width="20" height="6" rx="3" fill="#ffd27a"/><circle cx="38" cy="64" r="15" fill="#0a0d14" stroke="#ff9a3c" stroke-width="3"/><circle cx="124" cy="64" r="15" fill="#0a0d14" stroke="#ff9a3c" stroke-width="3"/><path d="M-30 40h28M-46 52h40M-24 28h20" stroke="#ffd27a" stroke-width="4" stroke-linecap="round" opacity=".8"/></g>
  </svg>`,
  multi:`<svg viewBox="0 0 320 180" aria-hidden="true"><g opacity=".2" fill="none" stroke="#fff">${[0,1,2,3].map(i=>`<circle cx="230" cy="90" r="${30+i*24}"/>`).join('')}</g>
  <g transform="translate(130 60) scale(.8)"><path d="M6 46 18 22c4-8 10-12 20-13l58-4c12 0 22 4 30 12l16 14c8 1 14 6 14 14v10H6z" fill="#1c2a4a" stroke="#6aa8ff" stroke-width="3"/><circle cx="38" cy="64" r="15" fill="#0a0d14" stroke="#6aa8ff" stroke-width="3"/><circle cx="124" cy="64" r="15" fill="#0a0d14" stroke="#6aa8ff" stroke-width="3"/></g>
  <g transform="translate(330 70) scale(-.8 .8)"><path d="M6 46 18 22c4-8 10-12 20-13l58-4c12 0 22 4 30 12l16 14c8 1 14 6 14 14v10H6z" fill="#3a1f4d" stroke="#d58cff" stroke-width="3"/><circle cx="38" cy="64" r="15" fill="#0a0d14" stroke="#d58cff" stroke-width="3"/><circle cx="124" cy="64" r="15" fill="#0a0d14" stroke="#d58cff" stroke-width="3"/></g>
  <path d="M236 22l-18 46h16l-12 40 34-54h-18l14-32z" fill="#ffe45c" stroke="#fff" stroke-width="2"/></svg>`,
  load:`<svg viewBox="0 0 320 180" aria-hidden="true"><g opacity=".18" stroke="#fff">${[0,1,2,3,4,5,6].map(i=>`<path d="M${120+i*30} 180V0"/>`).join('')}</g>
  <g transform="translate(176 30)"><rect x="0" y="10" width="110" height="120" rx="14" fill="#0f3a3e" stroke="#4fe0d0" stroke-width="3"/><rect x="18" y="0" width="74" height="40" rx="6" fill="#4fe0d0"/><rect x="28" y="8" width="14" height="24" rx="3" fill="#0f3a3e"/><rect x="16" y="64" width="78" height="54" rx="6" fill="#eafffb" opacity=".9"/><path d="M28 80h54M28 92h40M28 104h48" stroke="#0f3a3e" stroke-width="4" stroke-linecap="round"/></g>
  <path d="M150 70a50 50 0 1 0 14-34" fill="none" stroke="#4fe0d0" stroke-width="7" stroke-linecap="round" opacity=".55"/><path d="M168 22l-2 20-20-4z" fill="#4fe0d0" opacity=".7"/></svg>`,
  prof:()=>`<svg viewBox="0 0 320 180" aria-hidden="true"><g opacity=".16" fill="#fff">${[0,1,2,3,4,5].map(i=>`<polygon points="${210+i*20},0 ${230+i*20},0 ${170+i*20},180 ${150+i*20},180"/>`).join('')}</g>
  <g transform="translate(196 22) scale(3.4)">${plogo(PROF.logo,40).replace(/^<svg[^>]*>/,'').replace(/<\/svg>$/,'')}</g></svg>`,
  opt:`<svg viewBox="0 0 320 180" aria-hidden="true"><g opacity=".18" stroke="#fff" fill="none"><path d="M120 150h200M120 120h200M120 90h200"/></g>
  <g transform="translate(232 82)" fill="#c6ff5c"><circle r="34" fill="none" stroke="#c6ff5c" stroke-width="16" stroke-dasharray="14 9.6"/><circle r="26" fill="#203018" stroke="#c6ff5c" stroke-width="6"/><circle r="9"/></g>
  <g stroke-linecap="round"><path d="M150 40h44M150 70h30M150 100h56" stroke="#ffffff55" stroke-width="6"/><circle cx="180" cy="40" r="8" fill="#c6ff5c"/><circle cx="160" cy="70" r="8" fill="#c6ff5c"/><circle cx="196" cy="100" r="8" fill="#c6ff5c"/></g></svg>`
};
function tuile(cls,art,titre,sous,attrs,badge){return `<button type="button" class="tuile ${cls}" ${attrs}><span class="tu-art">${art}</span><span class="tu-lbl"><b>${titre}</b><small>${sous}</small></span>${badge||''}</button>`}
function renderMenu(){
  if(!S)newWorld();
  if(UI.menu==='multi'){renderCartes();return}
  document.documentElement.style.setProperty('--club','#ff8a1f');
  const back=`<button class="btn g" data-a="menu" data-v="main" style="justify-content:center">← Retour</button>`;
  const fond=`<div class="acc-fond"><canvas id="cv"></canvas></div><div class="acc-voile"></div>`;
  if(UI.menu==='prof'||UI.menu==='opt'||UI.menu==='load'){
    const box=UI.menu==='prof'?`<h2>Profil</h2>${profHtml()}${back}`:UI.menu==='opt'?`<h2>Paramètres</h2>${optHtml()}${back}`
      :`<h2>Charger une partie</h2><p class="small mute" style="margin:0">Reprenez une carrière depuis un fichier de sauvegarde ou un code copié.</p><label class="btn" style="cursor:pointer;justify-content:center;min-height:48px">${ic('swap',18)} Choisir un fichier<input type="file" accept=".json,application/json,text/plain" data-loadfile style="display:none"></label><textarea id="imp" rows="4" style="width:100%;font-size:14px" placeholder="Ou collez ici un code de sauvegarde" aria-label="Code de sauvegarde"></textarea><button class="go" data-a="import" style="justify-content:center">Charger le code</button>${back}`;
    $('#app').innerHTML=`<div class="accueil sous">${fond}<div class="acc-titre" aria-hidden="true">${UI.menu==='prof'?'PROFIL':UI.menu==='opt'?'RÉGLAGES':'CHARGER'}</div><div class="acc-panneau setup">${box}</div></div>`;
    sizeCanvas();startDemo();return}
  const u=S&&S.user?U():null;
  const carSous=u?`Reprendre avec ${esc(u.name)} · saison ${S.season}, semaine ${S.week+1}`:'Prenez un petit club et visez le Mondial';
  const nom=esc(PROF.ps||(u&&S.man)||'Manager'),m=PROF.w+PROF.l;
  $('#app').innerHTML=`<div class="accueil">${fond}
  <div class="acc-titre" aria-hidden="true">JOUER</div>
  <div class="acc-haut"><span class="acc-logo">RL<b>MANAGER</b></span></div>
  <nav class="tuiles" aria-label="Menu principal">
    ${tuile('t-car big',TUART.car,u?'Continuer la carrière':'Carrière',carSous,'data-a="menu" data-v=""',u?'<span class="tu-badge on">En cours</span>':'')}
    ${tuile('t-multi',TUART.multi,'Multijoueur','Mode Cartes : packs, collection, divisions','data-a="menu" data-v="multi"',`<span class="tu-badge on">Nouveau</span>`)}
    ${tuile('t-load',TUART.load,'Charger une partie','Fichier ou code de sauvegarde','data-a="menu" data-v="load"')}
    ${tuile('t-prof',TUART.prof(),'Profil','Logo, bilan et records','data-a="menu" data-v="prof"')}
    ${tuile('t-opt',TUART.opt,'Paramètres','Son, commentateurs, musique','data-a="menu" data-v="opt"')}
  </nav>
  <div class="acc-bas"><button type="button" class="acc-prof" data-a="menu" data-v="prof">${plogo(PROF.logo,40)}<span><b>${nom}</b><small>${m?`${PROF.w} V · ${PROF.l} D`:'Aucun match joué'}</small></span><span class="acc-xp" style="--p:${m?Math.round(PROF.w/m*100):0}%"></span></button>
  ${u?`<span class="acc-chip">${crest(u,22)} ${esc(u.name)} · S${S.season}</span>`:`<span class="acc-chip">${ic('star',16)} Nouvelle saison prête</span>`}</div></div>`;
  sizeCanvas();startDemo();
}
/* paramètres : mêmes réglages dans le menu et dans la fenêtre ouverte par la roue dentée */
function optHtml(){const tg=(a,on,yes,no)=>`<button type="button" class="btn g" data-a="${a}">${on?yes:no}</button>`;
  return `<label class="f">Volume du son : <b id="volv">${Math.round(SND.vol*100)} %</b><input type="range" id="vol" min="0" max="100" step="5" value="${Math.round(SND.vol*100)}" aria-label="Volume du son"></label>
  <div class="row">${tg('menuSnd',SND.on,'Son activé','Son coupé')}${tg('menuVoice',SND.voice,'Commentateurs activés','Commentateurs coupés')}${tg('menuMus',MUS.on,'Musique activée','Musique coupée')}</div>
  <div><div class="small mute" style="margin-bottom:4px">Style de musique</div>${seg2('menuSty',MSTY.map(x=>[x[0],x[1]]),MUS.sty)}</div>`}
function optModal(){modal(`<div style="padding:20px 22px;position:relative;display:grid;gap:14px"><button class="btn g s" data-a="close" style="position:absolute;top:14px;right:14px">Fermer</button><h2>${ic('gear',22)} Paramètres</h2>${optHtml()}</div>`)}
const gearBtn=s=>`<button type="button" class="btn g${s?' s':''}" data-a="optModal" title="Paramètres" aria-label="Paramètres">${ic('gear',s?16:18)}</button>`;
/* la démo ne touche pas au tirage « seed » de la partie : l'accueil peut s'afficher pendant une carrière (#142) */
function startDemo(){const sv=seed;try{startDemo0()}finally{seed=sv}}
function startDemo0(){const ts=Object.values(S.teams).filter(t=>t.region==='EU').sort((a,b)=>b.rep-a.rep);const mk=()=>new Game(mkSide(ts[0],{}),mkSide(ts[1],{}));RD.teams=[ts[0],ts[1]];DEMO.g=mk();DEMO.ev=null;rdSet(kickPos(DEMO.g));RD.spd=1;RD.t=0;
  const bug=$('#dbug');if(bug)bug.innerHTML=`<div class="bt b">${esc(ts[0].short)}</div><div class="bs" id="dA">0</div><div class="bc"><span id="dclk">5:00</span><small>DÉMO</small></div><div class="bs" id="dB">0</div><div class="bt o">${esc(ts[1].short)}</div>`;
  const lp=now=>{const c=$('#cv');if(!c||S&&S.user&&!UI.menu){DEMO.raf=0;return}if(!DEMO.ev||now-DEMO.t0>=DEMO.dur){const sv=seed;let ev=DEMO.g.step();if(!ev){DEMO.g=mk();rdSet(kickPos(DEMO.g));ev=DEMO.g.step()}DEMO.ev=ev;DEMO.t0=now;DEMO.dur=ev.dur*330*(ev.kind==='goal'?2.4:1);if(ev.kind==='kick'&&G3.ok)DEMO.dur=Math.max(DEMO.dur,RD.reset||RD.first?3400:1800);rdEvent(ev,DEMO.dur,now);if(ev.kind==='goal'&&G3.ok)DEMO.dur=RD.bdur+1300+5636+600;const a=$('#dA');if(a){a.textContent=ev.sc[0];$('#dB').textContent=ev.sc[1];$('#dclk').textContent=fmtT(300-Math.min(300,ev.tEnd))}seed=sv}
    rdFrame(c,now);DEMO.raf=requestAnimationFrame(lp)};
  if(window.matchMedia('(prefers-reduced-motion: reduce)').matches){drawStatic();return}
  DEMO.raf=requestAnimationFrame(lp)}

/* ---------- events ---------- */
document.addEventListener('submit',e=>{if(e.target.id==='amisf'){e.preventDefault();amisAdd($('#amisq').value);return}if(e.target.id==='setup'){e.preventDefault();const st=UI.setup,n=st.neg&&st.neg.tid===st.tid?st.neg:null,c=$('#sconf');UI.setup={reg:'EU',tid:null,man:'',name:''};startCareer(st.tid,{man:(st.man||'').trim()||'Manager',name:(st.name||'').trim(),conf:c?+c.value:60,contrat:n?{dur:n.dur,sal:n.sal,s:S.season}:null})}});
document.addEventListener('input',e=>{const t=e.target;if(t.id==='vol'){SND.init();SND.setVol(t.value/100);$('#volv').textContent=t.value+' %';SND.tone(660,660,.12,.2)}if(t.id==='sman'){UI.setup.man=t.value;const cm=$('#cmNom');if(cm)cm.textContent=t.value||'Votre nom'}if(t.id==='sname')UI.setup.name=t.value});
document.addEventListener('change',e=>{const t=e.target,c=t.dataset.c;if(!c)return;const u=S&&S.user?U():null;
  if(c==='role'){u.role[t.dataset.id]=t.value;save();render()}
  else if(c==='day'){S.plan[+t.dataset.i]=t.value;save();render()}
  else if(c==='focus'){if(t.value)S.focus[t.dataset.id]=t.value;else delete S.focus[t.dataset.id];save()}
  else if(c==='scoutReg'){S.staff[t.dataset.id].reg=t.value;save()}
  else if(c==='f'){const k=t.dataset.k;UI.f[k]=t.type==='checkbox'?t.checked:k==='age'?+t.value:t.value;render();if(k==='q'){const q=$('#fq');q.focus();q.setSelectionRange(q.value.length,q.value.length)}}});
document.addEventListener('change',e=>{const t=e.target;if(t.id!=='pfps')return;const v=t.value.trim();if(v&&!psOk(v)){toast(PSERR);t.value=PROF.ps;return}PROF.ps=v;profSave();amisW();if(v)toast('Pseudo enregistré.')});
const optRf=()=>$('#modal').innerHTML?optModal():render();
document.addEventListener('pointerdown',()=>{SND.init();MUS.start()});
document.addEventListener('keydown',e=>{if(e.key==='Escape'&&$('#modal').innerHTML)modal('');else if(e.key==='Escape'&&UI.amis){UI.amis=false;amisW()}else toucheNav(e)});
document.addEventListener('click',e=>{const el=e.target.closest('[data-a]');if(!el)return;const a=el.dataset.a,id=el.dataset.id,v=el.dataset.v;
  if(a==='closeBg'&&e.target!==el)return;
  if(a!=='closeBg'&&a!=='close'&&el.closest('.modal')&&!['player','neg','offer','watch','releaseP','clipDel','clipTry','face','faceReset','faceImgDel','menuSnd','menuSty','menuMus','menuVoice','profLogo','profCrest','trnPick','trnGo'].includes(a))return;
  const H={
    skinBuy:()=>{const k=SKINS.find(x=>x.id===id),sh=SH();if(!k||sh.own.includes(id))return;if(v==='cr'){if(sh.cr<SKCR){toast('Pas assez de crédits.');return}sh.cr-=SKCR}else{if(S.budget<SKEUR){toast('Budget du club insuffisant.');return}S.budget-=SKEUR;finLog(`Boutique : livrée ${k.n}`,-SKEUR)}sh.own.push(id);sh.eq=id;save();render();toast(`Livrée ${k.n} débloquée et équipée !`)},
    skSel:()=>{UI.skSel=id;render()},vhSel:()=>{UI.vhSel=+v;render()},
    skinEq:()=>{SH().eq=id||null;save();render()},
    vehBuy:()=>{const p=pl(id),i=+v,c=VEH[i];if(!p||!c||p.team!==S.user||vehOwn(p,i))return;if(S.budget<c.prix){toast('Budget du club insuffisant.');return}S.budget-=c.prix;finLog(`Concession : ${c.n} pour ${p.name}`,-c.prix);(p.vg||(p.vg=[])).push(i);p.vh=i;save();render();toast(`${p.name} prend le volant de sa ${c.n} !`)},
    vehEq:()=>{const p=pl(id),i=+v;if(!p||p.team!==S.user||!vehOwn(p,i))return;p.vh=i;save();render()},
    cv:()=>{UI.cv=v;render()},wSel:()=>{UI.wSel=id;render()},
    stF:()=>{UI.stF=v;UI.stSel=null;render();const b=document.querySelector(".bf");if(b&&el.closest(".sx-poste"))b.scrollIntoView({block:"start",behavior:"smooth"})},stSel:()=>{UI.stSel=id;render()},
    rSel:()=>{UI.rSel=id;render()},rv:()=>{UI.rv=v;render()},
    rWatch:()=>{if(S.watch.includes(id))S.watch=S.watch.filter(x=>x!==id);else if(S.watch.length>=8){toast('8 joueurs suivis au maximum.');return}else S.watch.push(id);save();render()},
    gSel:()=>{UI.gSel=id;render();const el=document.querySelector(`.gx-l[data-id="${id}"]`);if(el)el.focus({preventScroll:true})},
    msgVoir:()=>{msgOuvrir(id);allerA('msg')},
    msgOpen:()=>{msgOuvrir(id);render();const el=document.querySelector(`.bl [data-id="${id}"]`);if(el)el.focus({preventScroll:true})},
    msgF:()=>{UI.msgF=v;UI.msgSel=null;render()},
    msgNonLu:()=>{const m=S.inbox.find(x=>x.id===id);if(m){m.read=false;save();render()}},
    msgTousLus:()=>{S.inbox.forEach(m=>{m.read=true});save();render()},
    tab:()=>{if(UI.tab==='match'){M.live=M.stage!=='live'&&M.live;if(M.stage==='live'){cancelAnimationFrame(M.raf);const g=M.g;while(!g.done){M.feed.push(g.step())}endLiveGame()}}allerA(v)},
    advance:()=>advance(),
    profModal:()=>profModal(),
    amisTog:()=>{UI.amis=!UI.amis;amisW();if(UI.amis)$('#amisq').focus()},
    amisDel:()=>{const i=AMIS.findIndex(f=>f.ps===v);if(i>=0){AMIS.splice(i,1);amisSave();amisW()}},
    profCrest:()=>{if(!S||!S.user)return;S.ck=v||null;save();if($('#modal').innerHTML){profModal();if(!UI.menu&&UI.tab!=='match')render()}else render()},
    profLogo:()=>{PROF.logo=+v;profSave();if($('#modal').innerHTML){profModal();if(!UI.menu&&S&&S.user&&UI.tab!=='match')render()}else render()},
    goEvent:()=>{UI.tab=userMatch()?'match':'comp';if(UI.tab==='comp'&&S.event&&!userMatch()){progressEvent();save()}render()},
    read:()=>{const m=S.inbox.find(x=>x.id===id);if(m&&!m.read){m.read=true;save();render()}},
    offerYes:()=>{const m=S.inbox.find(x=>x.id===id);const p=pl(m.act.pid),b=team(m.act.from);if(p&&p.team===S.user){S.budget+=m.act.fee;finLog(`Vente de ${p.name}`,m.act.fee);b.budget-=m.act.fee;sign(p,b,ask(p),S.season+2);ensureRoster();toast(`${p.name} part chez ${b.name}.`)}m.act.done=true;m.read=true;save();render()},
    offerNo:()=>{const m=S.inbox.find(x=>x.id===id);const p=pl(m.act.pid);if(p&&p.amb>13){p.mor=clamp(p.mor-10,5,100);toast(`${p.name} est déçu de rester.`)}m.act.done=true;m.read=true;save();render()},
    trnPick:()=>trnModal(id),
    trnGo:()=>{const p=pl(id);if(!p||p.team!==S.user)return;if(trnOf(p)){toast(`${p.name} s’entraîne déjà.`);return}if(p.fat>TRN.max){toast(`${p.name} est trop fatigué pour s’entraîner.`);return}
      const n=(STATS.find(s=>s[0]===v)||[])[1];if(!trnStart(p,v))return;modal('');save();render();toast(`${p.name} commence un entraînement ${n} (24 h, fraîcheur −${TRN.fat}).`)},
    player:()=>playerModal(id),close:()=>modal(''),closeBg:()=>modal(''),
    teamv:()=>teamModal(id),
    watch:()=>{if(S.watch.includes(id))S.watch=S.watch.filter(x=>x!==id);else if(S.watch.length>=8){toast('8 joueurs suivis au maximum.');return}else S.watch.push(id);save();render();playerModal(id)},
    unwatch:()=>{S.watch=S.watch.filter(x=>x!==id);save();render()},
    neg:()=>{S.neg=0;negModal(id,el.dataset.r==='1')},
    offer:()=>doOffer(id,el.dataset.r==='1'),
    renew1:()=>renew1(id),
    jobTake:()=>prendrePoste(id),
    jobEnd:()=>finCarriere(),
    releaseP:()=>{const p=pl(id),u=U();if(u.roster.length<=3){toast('Il faut au moins 3 joueurs. Recrutez avant de libérer.');return}const c=p.ct.sal*3;S.budget-=c;finLog(`Indemnité ${p.name}`,-c);release(p);modal('');save();render();toast(`${p.name} est libéré.`)},
    swapIn:()=>swapIn(id,v),
    face:()=>faceModal(id),
    faceReset:()=>{if(S.look)delete S.look[id];save();render();faceModal(id)},
    faceImgDel:async()=>{await FACES.del(id);render();faceModal(id)},
    pickF:()=>{const n=+el.dataset.n;S.picks=S.picks||{};if(!id){delete S.picks[n];save();render();return}const u=U();let l=(S.picks[n]&&S.picks[n].length===n?S.picks[n]:lineup(u,n,{})).filter(x=>u.roster.includes(x));
      if(l.includes(id)){toast(n===1?'Choisissez un autre joueur pour le remplacer.':'Cliquez sur un autre joueur : il remplace le plus ancien choix.');return}l.push(id);while(l.length>n)l.shift();S.picks[n]=l;save();render()},
    starter:()=>{const u=U();if(u.starters.includes(id)){u.starters=u.starters.filter(x=>x!==id)}else{if(u.starters.length>=3){toast('Retirez d’abord un titulaire.');return}const imp=u.starters.filter(x=>isImport(pl(x),u)).length;if(isImport(pl(id),u)&&imp>=1){toast('Un seul joueur importé autorisé parmi les titulaires.');return}u.starters.push(id)}save();render()},
    tac:()=>{const u=U();const k=el.dataset.k;u.tac[k]=isNaN(+v)?v:+v;save();if(UI.tab==='match'){el.parentElement.querySelectorAll('button').forEach(b=>b.classList.toggle('on',b===el))}else render()},
    preset:()=>{S.plan=PRESET[v].slice();save();render()},
    upg:()=>{const p=pl(id),c=upgCost(p);if(!c)return;if(upgAttente(p)){toast(`${p.name} a déjà été amélioré cette saison : prochain palier à la saison ${S.season+1}.`);return}if(S.budget<c){toast(`Budget du club insuffisant : il faut ${keur(c)}.`);return}
      const o=ovr(p,U().role[p.id]);S.budget-=c;finLog(`Amélioration de ${p.name}`,-c);upgApply(p,U().role[p.id]);p.upg=(p.upg||0)+1;p.upgS=S.season;
      save();render();toast(`${p.name} passe de ${o} à ${ovr(p,U().role[p.id])} (palier ${p.upg}/${UPG.cost.length}).`)},
    hire:()=>{const s=S.staff[id],u=U();if(s.role==='scout'){if(u.staff.scouts.length>=3){toast('3 recruteurs au maximum.');return}u.staff.scouts.push(id);s.reg=u.region}else{if(u.staff[s.role]){const o=S.staff[u.staff[s.role]];o.team=null}u.staff[s.role]=id}s.team=u.id;save();render();toast(`${s.name} rejoint le staff.`)},
    fire:()=>{const s=S.staff[id],u=U();S.budget-=s.sal;finLog(`Départ de ${s.name}`,-s.sal);if(s.role==='scout')u.staff.scouts=u.staff.scouts.filter(x=>x!==id);else u.staff[s.role]=null;s.team=null;save();render()},
    prematch:()=>{UI.tab='match';M.live=false;render()},
    simEvent:()=>{progressEvent();save();render()},
    mWatch:()=>{startLiveGame()},
    mSimSeries:()=>{cancelAnimationFrame(M.raf);simRestSeries()},
    mSkip:()=>{cancelAnimationFrame(M.raf);const g=M.g;while(!g.done){M.feed.push(g.step())}endLiveGame()},
    menu:()=>{SND.init();UI.menu=v||null;render()},
    optModal:()=>optModal(),
    menuSnd:()=>{SND.init();SND.set(!SND.on);optRf()},
    menuSty:()=>{SND.init();MUS.on||MUS.set(true);MUS.setSty(v);optRf()},
    menuMus:()=>{SND.init();MUS.set(!MUS.on);optRf()},
    menuVoice:()=>{SND.setVoice(!SND.voice);optRf()},
    mSnd:()=>{SND.init();SND.set(!SND.on);el.textContent=SND.on?'Son activé':'Son coupé'},
    mVoice:()=>{SND.setVoice(!SND.voice);el.textContent=SND.voice?'Commentateurs activés':'Commentateurs coupés'},
    clips:()=>{SND.init();clipsView()},
    clipDel:async()=>{await CLIPS.del(+v);clipsView()},
    clipTry:()=>{SND.init();CLIPS.stop();CLIPS.play('#'+v,9)},
    mCam:()=>{M.cam=v;G3.cam3=v;G3.camHold=0;el.parentElement.querySelectorAll('button').forEach(b=>b.classList.toggle('on',b===el))},
    mSpeed:()=>{M.speed=+v;el.parentElement.querySelectorAll('button').forEach(b=>b.classList.toggle('on',b===el))},
    mEnd:()=>finishSeries(),
    sqv:()=>{UI.sqv=v;render()},gTab:()=>{UI.gTab=v;render()},
    wreg:()=>{UI.wreg=v;render()},
    sreg:()=>{UI.setup.reg=v;UI.setup.tid=null;render()},
    stid:()=>{UI.setup.tid=id;render()},
    crea:()=>{SND.init();UI.setup.step=+v;render();window.scrollTo(0,0)},
    creaAsk:()=>creaAsk(v),
    creaSign:()=>{UI.setup.signed=1;try{SND.init();SND.tone(900,1400,.25,.15);setTimeout(()=>SND.tone(140,50,.25,.4),1300)}catch(_){}render()},
    save:()=>{save();toast('Partie sauvegardée.')},
    guideOff:()=>{if(S.guide)S.guide.off=true;save();render()},
    export:()=>{save();const txt=JSON.stringify(S);navigator.clipboard?.writeText(txt).then(()=>toast('Code copié. Gardez-le dans un fichier texte.'),()=>{const ta=$('#imp');ta.value=txt;ta.select();toast('Copie bloquée : le code est dans le champ, copiez-le à la main.')})},
    import:()=>{chargerPartie($('#imp').value)},
    menuSoon:()=>toast('Le mode multijoueur arrive plus tard dans le développement.'),
    dlsave:()=>{save();const d=new Date(),j=n=>String(n).padStart(2,'0');const nom=`rl-manager-${(U().name||'partie').replace(/[^a-z0-9]+/gi,'-').toLowerCase()}-${d.getFullYear()}${j(d.getMonth()+1)}${j(d.getDate())}.json`;const a=document.createElement('a');a.href=URL.createObjectURL(new Blob([JSON.stringify(S)],{type:'application/json'}));a.download=nom;document.body.appendChild(a);a.click();setTimeout(()=>{URL.revokeObjectURL(a.href);a.remove()},1000);toast('Fichier de sauvegarde téléchargé : '+nom)},
    reset:()=>{if(el.dataset.ok!=='1'){el.dataset.ok='1';el.textContent='Confirmer : tout effacer';return}try{localStorage.removeItem(KEY)}catch(_){}S=null;UI.setup={reg:'EU',tid:null,man:'',name:''};render()},
  };
  (H[a]||(()=>{}))();
});
window.addEventListener('resize',()=>{const c=$('#cv');if(!c)return;sizeCanvas();if(!(UI.tab==='match'&&M.stage==='live')&&!DEMO.raf)drawStatic()});

/* test hook */
window.SND=SND;window.MUS=MUS;window.CLIPS=CLIPS;window.VOX=VOX;window.RD=RD;window.chBall=chBall;window.chStart=chStart;window.RLM={get S(){return S},gameN:(a,b,n)=>{const G=new Game(mkSide(a,{n}),mkSide(b,{n}));while(!G.done)G.step();return {sc:G.sc,ot:G.ot,shots:G.shots,dm:G.dm}},goalFx,ovr,game:(a,b)=>{const G=new Game(mkSide(a,{}),mkSide(b,{}));while(!G.done)G.step();return G.sc[0]>G.sc[1]},advance,progressEvent,userMatch,simRest:()=>{const m=userMatch();if(!m)return;const o=team(m.a===S.user?m.b:m.a);const r=simSeries(U(),o,boFor(S.event.br,S.event.br.rounds.length-1),{lan:S.event.lan});const uA=m.a===S.user;m.wa=uA?r.wa:r.wb;m.wb=uA?r.wb:r.wa;m.w=r.wa>r.wb?S.user:o.id;progressEvent()},calib:n=>{const ts=Object.values(S.teams).filter(t=>t.region==='EU').sort((a,b)=>b.rep-a.rep);let g=0,sh=0,ot=0,ev=0,w0=0;for(let i=0;i<n;i++){const a=ts[i%16],b=ts[(i*7+3)%16];const G=new Game(mkSide(a,{}),mkSide(b,{}));while(!G.done)G.step();g+=G.sc[0]+G.sc[1];sh+=G.shots[0]+G.shots[1];ot+=G.ot?1:0;ev+=G.n}const A=ts[0],B=ts[15];for(let i=0;i<n;i++){const G=new Game(mkSide(A,{}),mkSide(B,{}));while(!G.done)G.step();if(G.sc[0]>G.sc[1])w0++}let w1=0;for(let i=0;i<n;i++){const G=new Game(mkSide(ts[4],{}),mkSide(ts[8],{}));while(!G.done)G.step();if(G.sc[0]>G.sc[1])w1++}return {midGap:w1/n,goals:g/n/2,shots:sh/n/2,ot:ot/n,events:ev/n,topVsBottom:w0/n,ovrTop:teamOvr(A),ovrBot:teamOvr(B)}},render,startCareer};

/* boot */
const start=data=>{if(data&&data.v===1&&data.user){S=data;seed=data.seed||seed;realify()}else load();render()};
window.claude?.hot?.ready?window.claude.hot.ready(start):start(window.claude?.hot?.data??null);
loadLibs();
