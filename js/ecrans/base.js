/* RL Manager · Socle des écrans : état de l’interface (UI), icônes, rubriques et navigation, petits composants (toasts, barres, graphiques), render().
   Partie « ecrans » : voir docs/ORGANISATION.md. Scripts classiques chargés dans l'ordre par index.html. */
/* ---------- UI ---------- */
/* Actions des boutons (data-a) : chaque écran les ajoute avec Object.assign(ACTIONS,{nom:({id,v,el,e,a})=>…}) ; js/demarrage.js les lance au clic (#268). */
const ACTIONS={};
const UI={menu:'main',tab:'home',sqv:'cards',f:{reg:'',role:'',age:30,q:'',fa:false,sort:'ovr',known:false},setup:{reg:'EU',tid:null,man:'',name:''}};
const ICON={vol:'<path d="M11 5 6 9H2v6h4l5 4V5z"/><path d="M15.5 8.5a5 5 0 0 1 0 7"/><path d="M19 5a10 10 0 0 1 0 14"/>',mic:'<rect x="9" y="2" width="6" height="12" rx="3"/><path d="M5 10v1a7 7 0 0 0 14 0v-1M12 18v4M8 22h8"/>',lock:'<rect x="5" y="11" width="14" height="10" rx="2"/><path d="M8 11V7a4 4 0 0 1 8 0v4"/>',gear:'<circle cx="12" cy="12" r="3"/><path d="M19.4 15a1.65 1.65 0 0 0 .33 1.82l.06.06a2 2 0 1 1-2.83 2.83l-.06-.06a1.65 1.65 0 0 0-1.82-.33 1.65 1.65 0 0 0-1 1.51V21a2 2 0 1 1-4 0v-.09A1.65 1.65 0 0 0 9 19.4a1.65 1.65 0 0 0-1.82.33l-.06.06a2 2 0 1 1-2.83-2.83l.06-.06A1.65 1.65 0 0 0 4.68 15a1.65 1.65 0 0 0-1.51-1H3a2 2 0 1 1 0-4h.09A1.65 1.65 0 0 0 4.6 9a1.65 1.65 0 0 0-.33-1.82l-.06-.06a2 2 0 1 1 2.83-2.83l.06.06A1.65 1.65 0 0 0 9 4.68a1.65 1.65 0 0 0 1-1.51V3a2 2 0 1 1 4 0v.09a1.65 1.65 0 0 0 1 1.51 1.65 1.65 0 0 0 1.82-.33l.06-.06a2 2 0 1 1 2.83 2.83l-.06.06A1.65 1.65 0 0 0 19.4 9a1.65 1.65 0 0 0 1.51 1H21a2 2 0 1 1 0 4h-.09a1.65 1.65 0 0 0-1.51 1z"/>',home:'<path d="M3 11l9-8 9 8v9a1 1 0 0 1-1 1h-5v-6H9v6H4a1 1 0 0 1-1-1z"/>',squad:'<circle cx="9" cy="8" r="3.5"/><path d="M2.5 20c.8-3.6 3.4-5.5 6.5-5.5s5.7 1.9 6.5 5.5"/><circle cx="17" cy="9" r="2.6"/><path d="M16 14.6c2.6.2 4.6 1.9 5.4 5.4"/>',tac:'<rect x="4" y="3" width="16" height="18" rx="2"/><path d="M9 3v3h6V3M8 11h8M8 15h5"/>',train:'<path d="M6.5 6.5v11M17.5 6.5v11M3.5 9v6M20.5 9v6M6.5 12h11"/>',rec:'<circle cx="11" cy="11" r="6.5"/><path d="M16 16l5 5"/>',staff:'<rect x="3" y="7" width="18" height="13" rx="2"/><path d="M8 7V5a2 2 0 0 1 2-2h4a2 2 0 0 1 2 2v2M3 13h18"/>',comp:'<path d="M7 4h10v5a5 5 0 0 1-10 0z"/><path d="M7 6H4v2a3 3 0 0 0 3 3M17 6h3v2a3 3 0 0 1-3 3M12 14v4M8 21h8"/>',shop:'<path d="M5 8h14l-1.2 11.2a1.5 1.5 0 0 1-1.5 1.3H7.7a1.5 1.5 0 0 1-1.5-1.3z"/><path d="M9 10V6.5a3 3 0 0 1 6 0V10"/>',fin:'<circle cx="12" cy="12" r="8.5"/><path d="M15 8.5c-.8-.7-1.8-1-3-1-2 0-3.3 1-3.3 2.4 0 3.3 6.6 1.7 6.6 5 0 1.4-1.4 2.6-3.3 2.6-1.3 0-2.6-.4-3.3-1.2M12 5.5v13"/>',world:'<circle cx="12" cy="12" r="8.5"/><path d="M3.5 12h17M12 3.5c2.5 2.6 3.5 5.4 3.5 8.5s-1 5.9-3.5 8.5c-2.5-2.6-3.5-5.4-3.5-8.5s1-5.9 3.5-8.5z"/>',opt:'<path d="M5 4h11l3 3v13H5z"/><path d="M8 4v5h7V4M8 20v-6h8v6"/>',arrow:'<path d="M5 12h14M13 6l6 6-6 6"/>',mail:'<rect x="3" y="5" width="18" height="14" rx="2"/><path d="M3 7l9 6 9-6"/>',bolt:'<path d="M13 2L4 14h7l-1 8 9-12h-7z"/>',heart:'<path d="M12 20s-7-4.4-7-10a4 4 0 0 1 7-2.6A4 4 0 0 1 19 10c0 5.6-7 10-7 10z"/>',link:'<path d="M9 15l6-6M10 6l1.5-1.5a4 4 0 0 1 5.7 5.7L15.5 12M8.5 12l-1.7 1.7a4 4 0 0 0 5.7 5.7L14 18"/>',star:'<path d="M12 3l2.7 5.6 6.1.9-4.4 4.3 1 6.1L12 17l-5.4 2.9 1-6.1-4.4-4.3 6.1-.9z"/>',target:'<circle cx="12" cy="12" r="8.5"/><circle cx="12" cy="12" r="4.5"/><circle cx="12" cy="12" r="1"/>',swap:'<path d="M4 8h13l-3-3M20 16H7l3 3"/>',eye:'<path d="M2.5 12S6 5.5 12 5.5 21.5 12 21.5 12 18 18.5 12 18.5 2.5 12 2.5 12z"/><circle cx="12" cy="12" r="3"/>',play:'<path d="M7 4.5l12 7.5-12 7.5z"/>'};
ICON.car='<path d="M3 15.5V13l2-4.2A2 2 0 0 1 6.8 7.6h8.6a2 2 0 0 1 1.6.8L20 12.2l1 .8v2.5H3z"/><circle cx="7.5" cy="16.5" r="2"/><circle cx="16.5" cy="16.5" r="2"/>';
const ic=(k,s=20)=>`<svg width="${s}" height="${s}" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">${ICON[k]}</svg>`;
const TABS=[['home','Régie','home'],['msg','Messages','mail'],['squad','Garage','squad'],['tac','Tactique','tac'],['train','Entraînement','train'],['rec','Recrutement','rec'],['ctr','Contrats','opt'],['staff','Staff','staff'],['comp','Compétition','comp'],['fin','Finances','fin'],['inst','Installations','train'],['shop','Boutique','shop'],['dealer','Concession','car'],['world','Monde','world'],['opt','Sauvegarde','opt']];
/* Rubriques en haut (#149) : 5 rubriques, chacune avec ses sous-onglets (clés de TABS). Touches 1-5, Q / E, Échap. */
const RUBS=[['bureau','Bureau','home',['home','msg']],['equipe','Équipe','squad',['squad','tac','train','staff']],['mercato','Mercato','rec',['rec','ctr']],['saison','Saison','comp',['comp','world']],['club','Club','fin',['fin','inst','shop','dealer','opt']]];
const rubDe=k=>RUBS.find(r=>r[3].includes(k))||RUBS[0];
const tabNom=k=>tx('onglet.'+k);   // noms dans js/langues/*.js (P2)
const rubNom=k=>tx('rub.'+k);
function navHtml(unread){const r=rubDe(UI.tab);
  return `<nav class="rubs" aria-label="${tx('base.rubriques')}">${RUBS.map(([k,n,i,ss],j)=>`<button class="${r[0]===k?'on':''}" data-a="tab" data-v="${ss.includes(UI.tab)?UI.tab:(UI.last&&UI.last[k])||ss[0]}" ${r[0]===k?'aria-current="page"':''}><kbd class="hide-s">${j+1}</kbd>${ic(i,18)}<span>${rubNom(k)}</span>${k==='bureau'&&unread?`<span class="n" aria-label="${tx('msg.nonlus',{n:unread})}">${unread}</span>`:''}</button>`).join('')}</nav>`}
function sousHtml(){const r=rubDe(UI.tab);return `<div class="sous"><div class="ariane"><b>${rubNom(r[0])}</b> · ${tabNom(UI.tab)}</div>${r[3].length>1?`<div class="sous-o" role="tablist"><kbd class="hide-s" aria-hidden="true">Q</kbd>${r[3].map(k=>`<button role="tab" aria-selected="${UI.tab===k}" class="${UI.tab===k?'on':''}" data-a="tab" data-v="${k}">${tabNom(k)}${k==='msg'&&nonLus()?` <span class="n">${nonLus()}</span>`:''}</button>`).join('')}<kbd class="hide-s" aria-hidden="true">E</kbd></div>`:''}</div>`}
const ORDRE=RUBS.flatMap(r=>r[3]);
const nonLus=()=>S&&S.inbox?S.inbox.filter(m=>!m.read).length:0;
window.addEventListener('resize',()=>{const h=$('.hdr');if(h)document.documentElement.style.setProperty('--hdr-h',getComputedStyle(h).position==='sticky'?h.offsetHeight+'px':'0px')});
/* Change d'écran : retient le dernier sous-onglet de chaque rubrique, le sens du glissement et l'historique pour Échap. */
function allerA(v,retour){if(!v||v===UI.tab){if(v)render();return}const a=ORDRE.indexOf(UI.tab),b=ORDRE.indexOf(v);
  UI.dir=a<0||b<0?0:(b>a?1:-1);if(!retour&&UI.tab!=='match'){(UI.hist=UI.hist||[]).push(UI.tab);if(UI.hist.length>20)UI.hist.shift()}
  if(b>=0){(UI.last=UI.last||{})[rubDe(v)[0]]=v}UI.tab=v;render()}
/* Clavier : 1-5 rubriques, Q / E sous-onglets, Échap écran précédent. Jamais pendant la saisie, un match ou une fenêtre. */
function toucheNav(e){if(UI.menu||!S||!S.user||S.chomage||UI.tab==='match'||$('#modal').innerHTML||e.ctrlKey||e.metaKey||e.altKey)return;
  const t=e.target;if(t&&(/^(INPUT|SELECT|TEXTAREA)$/.test(t.tagName)||t.isContentEditable))return;
  const k=e.key.toLowerCase(),r=rubDe(UI.tab),i=r[3].indexOf(UI.tab);
  if(/^[1-5]$/.test(k)){const R=RUBS[+k-1];e.preventDefault();allerA(R[3].includes(UI.tab)?UI.tab:(UI.last&&UI.last[R[0]])||R[3][0])}
  else if((k==='q'||k==='e')&&r[3].length>1){e.preventDefault();allerA(r[3][(i+(k==='e'?1:-1)+r[3].length)%r[3].length])}
  else if(UI.tab==='squad'&&UI.sqv!=='list'&&(e.key==='ArrowDown'||e.key==='ArrowUp')){e.preventDefault();gPas(e.key==='ArrowDown'?1:-1)}
  else if(UI.tab==='rec'&&UI.rv!=='reseau'&&(e.key==='ArrowDown'||e.key==='ArrowUp')){e.preventDefault();recPas(e.key==='ArrowDown'?1:-1)}
  else if(UI.tab==='msg'&&(e.key==='ArrowDown'||e.key==='ArrowUp')){e.preventDefault();msgPas(e.key==='ArrowDown'?1:-1)}
  else if(k==='escape'&&UI.hist&&UI.hist.length){e.preventDefault();allerA(UI.hist.pop(),true)}}
const touchesHtml=()=>`<div class="touches" aria-hidden="true"><span><kbd>1</kbd>–<kbd>5</kbd> ${tx('base.t.rubriques')}</span><span><kbd>Q</kbd> <kbd>E</kbd> ${tx('base.t.onglets')}</span><span><kbd>${tx('base.t.echap')}</kbd> ${tx('base.t.retour')}</span></div>`;
function toast(t){const d=document.createElement('div');d.className='toast';d.textContent=t;document.body.appendChild(d);setTimeout(()=>d.remove(),2600)}
/* Filet d'erreurs (#210) : une erreur inattendue du jeu affiche un message clair au lieu de laisser un écran figé. */
let ERR_VU=0;
function erreurJeu(){if(Date.now()-ERR_VU<30000)return;ERR_VU=Date.now();const d=document.createElement('div');d.className='toast err';d.setAttribute('role','alert');
  d.innerHTML=`<span><b>${tx('base.err')}</b> ${tx('base.err.d')}</span><button type="button" class="btn s">${tx('base.recharger')}</button><button type="button" class="btn g s" aria-label="${tx('bur.fermer')}">${tx('bur.fermer')}</button>`;
  const [r,c]=d.querySelectorAll('button');r.onclick=()=>location.reload();c.onclick=()=>d.remove();document.body.appendChild(d);setTimeout(()=>d.remove(),12000)}
window.addEventListener('error',e=>{const f=e.filename||'';if(!f||f.startsWith('file:')||f.startsWith(location.origin+'/'))erreurJeu()});  // pas les extensions ni les sites externes
function gainToast(gp,won){const d=document.createElement('div');d.className='toast gain';d.setAttribute('role','status');d.innerHTML=`<span class="gi">${ic('fin',24)}</span><span><span class="gl">${tx(won?'base.gain.v':'base.gain.d')}</span><b class="vn">+${keur(gp)}</b><span class="gs">${tx('base.gain.s')}</span></span>`;document.body.appendChild(d);setTimeout(()=>d.remove(),3800)}
const vc=v=>v>17?'v5':v>14?'v4':v>10?'v3':v>5?'v2':'v1';
const obc=o=>o>=85?'g':o>=72?'s':'b';
function obHtml(p,sm,mine){const t=mine||p.team===S.user?String(ovr(p,mine&&U().role[p.id])):shownOvr(p);const known=!t.includes('–');return `<span class="ob ${sm?'sm ':''}${known?obc(+t):'u'}">${t}</span>`}
function bar(v,c){return `<div class="bar"><i style="width:${clamp(v,0,100)}%;background:${c||(v>66?'var(--good)':v>40?'var(--warn)':'var(--bad)')}"></i></div>`}


/* charts */
function radar(vals,labels,col,size=240){const cx=size/2,cy=size/2+4,R=size*.34,n=vals.length;const pt=(i,r)=>[cx+Math.sin(i/n*Math.PI*2)*r,cy-Math.cos(i/n*Math.PI*2)*r];
  const ring=f=>vals.map((_,i)=>pt(i,R*f).join(',')).join(' ');
  return `<svg width="100%" viewBox="0 0 ${size} ${size+8}" role="img" aria-label="${tx('base.profil')}" style="max-width:${size+40}px">${[.25,.5,.75,1].map(f=>`<polygon points="${ring(f)}" fill="none" stroke="#ffffff1c"/>`).join('')}${vals.map((_,i)=>`<line x1="${cx}" y1="${cy}" x2="${pt(i,R)[0]}" y2="${pt(i,R)[1]}" stroke="#ffffff14"/>`).join('')}
  <polygon points="${vals.map((v,i)=>pt(i,R*clamp(v,0,20)/20).join(',')).join(' ')}" fill="${col}" fill-opacity=".28" stroke="${col}" stroke-width="2.2"/>${vals.map((v,i)=>{const [x,y]=pt(i,R*clamp(v,0,20)/20);return `<circle cx="${x}" cy="${y}" r="3.2" fill="${col}"/>`}).join('')}
  ${labels.map((l,i)=>{const [x,y]=pt(i,R+22);return `<text x="${x}" y="${y+4}" text-anchor="middle" fill="#c9d3e2" font-size="11.5" font-family="Barlow,Barlow RLM,sans-serif" font-weight="600">${l}</text>`}).join('')}</svg>`}
function ring(v,col,lbl,size=96){const r=size/2-8,c=2*Math.PI*r;return `<svg width="${size}" height="${size}" viewBox="0 0 ${size} ${size}" role="img" aria-label="${lbl} ${Math.round(v)} %"><circle cx="${size/2}" cy="${size/2}" r="${r}" fill="none" stroke="#ffffff14" stroke-width="8"/><circle cx="${size/2}" cy="${size/2}" r="${r}" fill="none" stroke="${col}" stroke-width="8" stroke-linecap="round" stroke-dasharray="${c*clamp(v,0,100)/100} ${c}" transform="rotate(-90 ${size/2} ${size/2})"/><text x="50%" y="52%" text-anchor="middle" dominant-baseline="middle" fill="#eef3fa" font-family="Chakra Petch,Chakra Petch RLM,sans-serif" font-weight="700" font-size="${size*.24}">${Math.round(v)}</text></svg>`}
function profVals(p){const g=k=>{const i=AK.indexOf(k);const s=shownA(p,k,i);return know(p.id)<10?10:s.v};return [avg(['dri','fla','vit'].map(g)),g('aer'),g('tir'),avg(['def','rot'].map(g)),avg(['pas','lec','com'].map(g)),avg(['sgf','cst','ada'].map(g))]}
const PROFL=['Méca','Aérien','Tir','Défense','Collectif','Mental'];

function setClub(){const u=S&&S.user?U():null;const r=document.documentElement.style;if(u){r.setProperty('--club',u.col[0]);r.setProperty('--club2',u.col[1])}}
let R_LAST='';
/* garde la position de défilement des listes (et de la page) quand on re-dessine le même écran, par ex. en cliquant un joueur */
const vueCle=()=>UI.menu?'m'+UI.menu:!S||!S.user?'setup'+((UI.setup&&UI.setup.step)||0):UI.tab;
function scrollGarde(){const app=$('#app'),l=[];if(app)app.querySelectorAll('*').forEach(e=>{if(e.scrollTop||e.scrollLeft){const c=e.tagName+'.'+e.className;l.push([c,[...app.getElementsByClassName(e.className)].filter(x=>x.tagName===e.tagName).indexOf(e),e.scrollTop,e.scrollLeft])}});return {k:vueCle(),y:scrollY,l}}
function scrollRend(g){if(g.k!==vueCle())return;const app=$('#app');if(app)g.l.forEach(([c,i,t,x])=>{const [tag,...cl]=c.split('.'),cn=cl.join('.');const e=cn?[...app.getElementsByClassName(cn)].filter(z=>z.tagName===tag)[i]:null;if(e&&!e.scrollTop&&!e.scrollLeft){e.scrollTop=t;e.scrollLeft=x}});if(scrollY!==g.y)scrollTo(scrollX,g.y)}
/* état vide commun (#295) : icône, titre court et ce qui fera apparaître le contenu, au centre du cadre */
const etatVide=(i,t,d)=>`<div class="etat-vide">${ic(i,26)}<b>${t}</b>${d?`<span>${d}</span>`:''}</div>`;
function render(){const g=scrollGarde();renderVue();scrollRend(g);a11yScroll()}
/* accessibilité (#276) : un tableau qui défile de côté doit pouvoir défiler au clavier */
function a11yScroll(){for(const e of document.querySelectorAll('.scroll:not([tabindex])')){e.tabIndex=0;if(!e.hasAttribute('aria-label'))e.setAttribute('aria-label',tx('base.tableau'))}}
function renderVue(){
  queueMicrotask(()=>{if(typeof tutoMaj==="function")tutoMaj()});
  stopDemo();setClub();amisW();
  if(!UI.menu&&UI.tab==='match')MUS.stop();else MUS.start();
  if(UI.menu){renderMenu();return}
  if(!S||!S.user){renderSetup();return}
  guideMark();
  {const tf=trnFin();if(tf.length){tf.forEach(([p,n])=>newsAdd(`Entraînement terminé : ${p.name}`,`${p.name} a fini son entraînement ${n} : +${TRN.gain} en ${n}. Vous pouvez lancer le suivant.`));save();toast(tf.length>1?`${tf.length} entraînements terminés.`:`${tf[0][0].name} a fini son entraînement (${tf[0][1]} +${TRN.gain}).`)}}
  if(UI.tab==='match'){renderMatch();return}
  if(S.bilanS&&typeof bilanSaisonModal==='function')queueMicrotask(bilanSaisonModal);
  if(S.chomage){renderChomage();return}
  const u=U(),info=wk(S.week),unread=S.inbox.filter(m=>!m.read).length;
  const btn=S.event?(userMatch()?tx('base.jouer'):tx('bur.suite')):tx('bur.continuer');
  $('#app').innerHTML=`<div class="app"><header class="hdr">${crest(u,54)}<div><div class="tn">${esc(u.name)}</div><div class="sub">${esc(S.man)} · ${REG[u.region].n} · ${S.year}</div></div>
  <div class="hstats"><div class="hs">${tx('msg.datelong',{s:S.season,n:S.week+1})}<b>${info.l}</b></div><div class="hs">${tx('base.budget')}<b class="${S.budget<0?'bad':''}">${keur(S.budget)}</b></div><div class="hs hide-s">${tx('sai.reputation')}<b>${u.rep}</b></div><div class="hs hide-s">${tx('sai.points')}<b>${u.pts.ss}</b></div>
  <button class="btn g" data-a="menu" data-v="main" title="${tx('base.retouraccueil')}" aria-label="${tx('base.menu')}">${ic('home',18)}<span class="hide-s">${tx('base.menu')}</span></button>${profBtn()}${gearBtn()}<button class="go" data-a="${S.event?'goEvent':'advance'}">${btn} ${ic('arrow',18)}</button></div>
  </header>${navHtml(unread)}
  <main class="${R_LAST!==UI.tab?'enter':''}" style="--dx:${UI.dir||0}">${sousHtml()}${({home:vHome,msg:vMsg,squad:vSquad,tac:vTac,train:vTrain,camp:vInst,rec:vRec,ctr:vCtr,staff:vStaff,comp:vComp,fin:vFin,inst:vInst,shop:vShop,dealer:vDealer,world:vWorld,opt:vOpt})[UI.tab]()}${touchesHtml()}</main></div>`;
  R_LAST=UI.tab;UI.dir=0;{const h=$('.hdr');if(h&&getComputedStyle(h).position==='sticky')document.documentElement.style.setProperty('--hdr-h',h.offsetHeight+'px');else document.documentElement.style.setProperty('--hdr-h','0px')}
  if(UI.tab==='fin')drawFin();
  countUp();
}
const ph=(t,s,extra)=>`<div class="ph"><div><h2>${t}</h2>${s?`<div class="sub">${s}</div>`:''}</div><span class="sp"></span>${extra||''}</div>`;
const kp=(i,v,l)=>`<div class="kp"><div class="ki">${ic(i,22)}</div><div><b>${v}</b><span>${l}</span></div></div>`;
function nextInfo(){for(let w=S.week;w<CAL.length;w++){const i=wk(w);if(i.ev)return {w,i}}return null}
const CNT={};
function countUp(){const red=matchMedia('(prefers-reduced-motion: reduce)').matches;document.querySelectorAll('[data-cnt]').forEach(el=>{const k=el.dataset.cnt,to=+el.dataset.to,fmt=el.dataset.fmt;const from=CNT[k];CNT[k]=to;if(from==null||from===to||red||isNaN(to))return;el.classList.add(to>from?'up':'dn');const t0=performance.now();const f=t=>{const q=Math.min(1,(t-t0)/400),v=from+(to-from)*(1-Math.pow(1-q,3));el.textContent=fmt==='eur'?keur(Math.round(v)):Math.round(v);if(q<1)requestAnimationFrame(f)};requestAnimationFrame(f)})}
const cnt=(k,v,fmt)=>`<span data-cnt="${k}" data-to="${v}" ${fmt?`data-fmt="${fmt}"`:''}>${fmt==='eur'?keur(v):v}</span>`;
function winOdds(u,o){const e=estTeam(o);if(e==='?')return null;const d=teamOvr(u)+(trioSyn(u)-50)/10-e;return Math.round(clamp(100/(1+Math.exp(-d/4)),3,97))}
function msgWho(m){const t=m.title+' '+m.body;if(m.monde)return ['Rédaction','var(--mute)','Actu'];if(m.act&&m.act.type==='mgrCtr')return ['Propriétaire','var(--warn)','Offre'];if(m.act&&m.act.type==='offer')return ['Directeur sportif','var(--org)','Offre'];if(/BUT|Open|Major|Mondial|s’impose|Qualif|tournoi|match/i.test(m.title))return ['Analyste','var(--cy)','Compétition'];if(/recrute|Transfert|quitte|académie|contrat/i.test(t))return ['Directeur sportif','var(--org)','Mercato'];if(/sponsor|budget|€/i.test(t))return ['Manager commercial','var(--good)','Finances'];if(/moral|fatigue|blessure|forme/i.test(t))return ['Préparateur','var(--warn)','Équipe'];return ['Direction','var(--mute)','Info']}
function briefing(u){const out=[];
  if(u.starters.length<3)out.push({who:['Coach','var(--bad)','Urgent'],t:tx('base.b.titulaire'),b:tx('base.b.titulaire.d'),btn:`<button class="btn s" data-a="tab" data-v="tac">${tx('base.b.tactique')}</button>`});
  for(const id of u.starters){const p=pl(id);if(p.fat>70)out.push({who:['Préparateur','var(--warn)','Fatigue'],t:tx('base.b.fatigue',{j:p.name,n:Math.round(p.fat)}),b:tx('base.b.fatigue.d'),btn:`<button class="btn s g" data-a="tab" data-v="train">${tx('base.b.entr')}</button>`})}
  const exp=u.roster.map(pl).filter(p=>p.ct&&p.ct.end<=S.season);if(exp.length===1){const p=exp[0];out.push({who:['Directeur sportif','var(--org)','Contrat'],t:tx('base.b.contrat',{j:p.name}),b:tx('base.b.contrat.d',{s:keur(p.ct.sal)}),btn:`<button class="btn s" data-a="renew1" data-id="${p.id}">${tx('base.b.prolonger2',{s:keur(renewSal(p))})}</button><button class="btn s g" data-a="player" data-id="${p.id}">${tx('base.b.voir')}</button>`})}else if(exp.length)out.push({who:['Directeur sportif','var(--org)','Contrats'],t:tx('base.b.contrats',{n:exp.length}),b:exp.map(p=>`${p.name} (${tx('base.parmois',{s:keur(renewSal(p))})})`).join(', ')+'. '+tx('base.b.contrats.d'),btn:exp.slice(0,3).map(p=>`<button class="btn s" data-a="renew1" data-id="${p.id}">${tx('base.b.prolonger',{j:esc(p.name)})}</button>`).join('')})
  for(const m of S.inbox.filter(x=>!x.read||(x.act&&(x.act.type==='offer'||x.act.type==='mgrCtr')&&!x.act.done)).slice(0,3)){const offer=m.act&&m.act.type==='offer'&&!m.act.done;out.push({who:msgWho(m),t:m.title,b:m.body,btn:m.act&&m.act.type==='mgrCtr'&&!m.act.done?mgrBtns(m,1):offer?`<button class="btn s" data-a="offerYes" data-id="${m.id}">${tx('msg.accepter')} ${keur(m.act.fee)}</button><button class="btn g s" data-a="offerNo" data-id="${m.id}">${tx('msg.refuser')}</button>`:`<button class="btn g s" data-a="read" data-id="${m.id}">${tx('base.b.lu')}</button>`})}
  return out.slice(0,5)}
function seg2(key,opts,cur){return `<div class="seg">${opts.map(([v,n])=>`<button class="${cur===v?'on':''}" data-a="${key}" data-v="${v}">${n}</button>`).join('')}</div>`}
function estTeam(t){const k=avg(t.starters.map(know));if(k<25)return '?';return Math.round(avg(t.starters.map(id=>{const p=pl(id);return ovr(p)+p.nz[0]*unc(id)*1.5})))}

/* Actions des boutons de cet écran (attribut data-a), lancées par le clic commun de js/demarrage.js (#268). */
Object.assign(ACTIONS,{
  tab:({v})=>{if(UI.tab==='match'){M.live=M.stage!=='live'&&M.live;if(M.stage==='live'){cancelAnimationFrame(M.raf);const g=M.g;while(!g.done){M.feed.push(g.step())}endLiveGame()}}allerA(v)},
  close:()=>modal(''),
  closeBg:()=>modal(''),
  menuSoon:()=>toast('Le mode multijoueur arrive plus tard dans le développement.')
});
