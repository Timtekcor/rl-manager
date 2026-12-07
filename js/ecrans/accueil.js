/* RL Manager · Accueil en tuiles, création de carrière en 4 étapes, démo 3D du menu.
   Partie « ecrans » : voir docs/ORGANISATION.md. Scripts classiques chargés dans l'ordre par index.html. */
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
    <div class="crea-clubs">${ts.map((c,i)=>`<button type="button" class="cclub ${c.id===st.tid?'on':''}" style="--tc:${c.col[0]};animation-delay:${i*.04}s" data-a="stid" data-id="${c.id}" aria-pressed="${c.id===st.tid}">${crest(c,52)}<span class="cc-n"><b>${esc(c.name)}</b><span class="tiny mute">Réputation ${c.rep}<br>Budget ${keur(c.budget)}</span></span><span class="ob sm ${obc(teamOvr(c))}">${teamOvr(c)}</span><span class="cc-trio">${c.starters.map(id=>face(id,c.col,30)).join('')}</span><span class="cc-obj">${ic('target',14)} ${objFor(c).text}</span></button>`).join('')}</div>
    <label class="f">Renommer l’équipe (facultatif)<input type="text" id="sname" value="${esc(st.name)}" placeholder="Garder « ${esc(t.name)} »" maxlength="28"></label>${nav(1,3,'Rencontrer le président')}`;
  else if(k===3){const n=creaNeg(t),fin=n.pat<=0;
    body=`<div class="crea-neg"><div class="cn-chat"><div class="row" style="gap:12px">${crest(t,48)}<div><b>Président de ${nomC}</b><div class="tiny mute">Patience : <span class="cn-pat">${[0,1,2].map(i=>`<i class="${i<n.pat?'on':''}"></i>`).join('')}</span></div></div></div>
      <div class="cn-log" id="cnlog">${n.log.map((m,i)=>`<div class="bul ${m.w}${i>=n.log.length-2?' neuf':''}">${esc(m.t)}</div>`).join('')}</div>
      <div class="cn-act"><button type="button" class="btn g" data-a="creaAsk" data-v="sal" ${fin||n.done.sal?'disabled':''}>${ic('fin',16)} Demander un meilleur salaire</button><button type="button" class="btn g" data-a="creaAsk" data-v="dur" ${fin||n.done.dur?'disabled':''}>${ic('comp',16)} Demander une saison de plus</button></div></div>
      <div class="cn-offre"><div class="tiny mute">OFFRE DE CONTRAT</div><h3>${nomC}</h3>
      <div class="cc-l"><span>Durée</span><b>${n.dur} saison${n.dur>1?'s':''}</b></div><div class="cc-l"><span>Salaire du manager</span><b>${String(n.sal).replace('.',',')} k€ / mois</b></div><div class="cc-l"><span>Budget du club</span><b>${keur(t.budget)}</b></div><div class="cc-l"><span>Objectif</span><b>${objFor(t).text}</b></div>
      <div class="cn-conf"><div class="row"><span class="small">Confiance du président au départ</span><span class="sp"></span><b>${n.conf+(Object.keys(n.done).length?0:5)}</b></div><div class="cn-bar"><i style="width:${n.conf+(Object.keys(n.done).length?0:5)}%"></i></div><div class="tiny mute">${Object.keys(n.done).length?'Chaque demande use un peu sa confiance.':'Accepter sans rien demander : +5 de confiance.'} Sous 15, vous êtes licencié.</div></div></div></div>
      ${nav(2,4,'Accepter l’offre')}`}
  else{const n=creaNeg(t),conf=n.conf+(Object.keys(n.done).length?0:5),sg=st.signed;
    body=`<form id="setup" class="crea-sign ${sg?'signe':''}"><div class="contrat" style="--tc:${t.col[0]}"><div class="ct-h">${crest(t,56)}<div><div class="tiny">CONTRAT DE MANAGER</div><b>${nomC}</b></div><span class="sp"></span><span class="tiny">Saison ${S.season}</span></div>
      <p>Entre <b>${nomC}</b>, ci-après « le club », et <b>${nomM}</b>, ci-après « le manager ».</p>
      <ol><li>Le manager dirige l’équipe pendant <b>${n.dur} saison${n.dur>1?'s':''}</b>.</li><li>Il perçoit <b>${String(n.sal).replace('.',',')} k€ par mois</b>.</li><li>Le club confie au manager un budget de <b>${keur(t.budget)}</b>.</li><li>Objectif de la première saison : <b>${objFor(t).text}</b>.</li></ol>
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
    ${tuile('t-opt',TUART.opt,'Paramètres','Son, musique, graphismes','data-a="menu" data-v="opt"')}
  </nav>
  <div class="acc-bas"><button type="button" class="acc-prof" data-a="menu" data-v="prof">${plogo(PROF.logo,40)}<span><b>${nom}</b><small>${m?`${PROF.w} V · ${PROF.l} D`:'Aucun match joué'}</small></span><span class="acc-xp" style="--p:${m?Math.round(PROF.w/m*100):0}%"></span></button>
  ${u?`<span class="acc-chip">${crest(u,22)} ${esc(u.name)} · S${S.season}</span>`:`<span class="acc-chip">${ic('star',16)} Nouvelle saison prête</span>`}</div></div>`;
  sizeCanvas();startDemo();
}
/* la démo ne touche pas au tirage « seed » de la partie : l'accueil peut s'afficher pendant une carrière (#142) */
function startDemo(){const sv=seed;try{startDemo0()}finally{seed=sv}}
function startDemo0(){const ts=Object.values(S.teams).filter(t=>t.region==='EU').sort((a,b)=>b.rep-a.rep);const mk=()=>new Game(mkSide(ts[0],{}),mkSide(ts[1],{}));RD.teams=[ts[0],ts[1]];DEMO.g=mk();DEMO.ev=null;rdSet(kickPos(DEMO.g));RD.spd=1;RD.t=0;
  const bug=$('#dbug');if(bug)bug.innerHTML=`<div class="bt b">${esc(ts[0].short)}</div><div class="bs" id="dA">0</div><div class="bc"><span id="dclk">5:00</span><small>DÉMO</small></div><div class="bs" id="dB">0</div><div class="bt o">${esc(ts[1].short)}</div>`;
  const lp=now=>{const c=$('#cv');if(!c||S&&S.user&&!UI.menu){DEMO.raf=0;return}if(!DEMO.ev||now-DEMO.t0>=DEMO.dur){const sv=seed;let ev=DEMO.g.step();if(!ev){DEMO.g=mk();rdSet(kickPos(DEMO.g));ev=DEMO.g.step()}DEMO.ev=ev;DEMO.t0=now;DEMO.dur=ev.dur*330*(ev.kind==='goal'?2.4:1);if(ev.kind==='kick'&&G3.ok)DEMO.dur=Math.max(DEMO.dur,RD.reset||RD.first?3400:1800);rdEvent(ev,DEMO.dur,now);if(ev.kind==='goal'&&G3.ok)DEMO.dur=RD.bdur+1300+5636+600;const a=$('#dA');if(a){a.textContent=ev.sc[0];$('#dB').textContent=ev.sc[1];$('#dclk').textContent=fmtT(300-Math.min(300,ev.tEnd))}seed=sv}
    rdFrame(c,now);DEMO.raf=requestAnimationFrame(lp)};
  if(window.matchMedia('(prefers-reduced-motion: reduce)').matches){drawStatic();return}
  DEMO.raf=requestAnimationFrame(lp)}

/* Actions des boutons de cet écran (attribut data-a), lancées par le clic commun de js/demarrage.js (#268). */
Object.assign(ACTIONS,{
  menu:({v})=>{SND.init();UI.menu=v||null;render()},
  sreg:({v})=>{UI.setup.reg=v;UI.setup.tid=null;render()},
  stid:({id})=>{UI.setup.tid=id;render()},
  crea:({v})=>{SND.init();UI.setup.step=+v;render();window.scrollTo(0,0)},
  creaAsk:({v})=>creaAsk(v),
  creaSign:()=>{UI.setup.signed=1;try{SND.init();SND.tone(900,1400,.25,.15);setTimeout(()=>SND.tone(140,50,.25,.4),1300)}catch(_){}render()}
});
