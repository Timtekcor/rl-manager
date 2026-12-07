/* RL Manager · Mode Cartes : écrans.
   Partie « cartes » : voir docs/ORGANISATION.md. Scripts classiques chargés dans l'ordre par index.html. */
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
  <button class="go" data-x="acheter" data-v="${p.id}" ${CS.cr<p.prix?`aria-disabled="true" title="Il manque ${(p.prix-CS.cr).toLocaleString('fr-FR')} cr"`:''}>${p.prix.toLocaleString('fr-FR')} cr</button>${CS.cr<p.prix?`<span class="tiny mute kx-manque">Il manque ${(p.prix-CS.cr).toLocaleString('fr-FR')} cr</span>`:''}</div></div>`).join('')}</div>
  <p class="small mute">Gagnez des crédits en match (division ou défi entre amis). Un doublon est revendu tout seul.</p>`}
function cVCollec(){const f=CX.f,P=CS.col.filter(c=>f==='tous'||(f==='staff'?c.t==='s':c.t==='p'&&(f==='joueurs'||(c.v?'spe':cP(c).tier==='rare'?'or':cP(c).tier)===f)));
  P.sort((a,b)=>(a.t===b.t?0:a.t==='p'?-1:1)||cNote(b)-cNote(a));const eq=new Set([...CS.eq.p,...Object.values(CS.eq.s)]);
  const F=[['tous','Toutes'],['joueurs','Joueurs'],['staff','Staff'],['bronze','Bronze'],['argent','Argent'],['or','Or'],['spe','Spéciales']];
  return `<div class="kx-colh"><div class="seg">${F.map(([v,n])=>`<button class="${f===v?'on':''}" data-x="filtre" data-v="${v}">${n}</button>`).join('')}</div><span class="small mute">${CS.col.length} cartes · ${CS.col.filter(c=>c.t==='p').length} joueurs</span></div>
  <div class="kx-grid">${P.map(c=>`<div class="kx-gc${eq.has(c.u)?' eq':''}">${carteHtml(c,'m',`data-x="fiche" data-v="${c.u}" role="button" tabindex="0"`)}${eq.has(c.u)?'<span class="kx-tag">Dans l’équipe</span>':''}</div>`).join('')||`<div class="kx-vide">${etatVide('star','Aucune carte ici','Ouvrez des packs pour remplir votre collection.')}<button class="go" data-x="tab" data-v="packs">Voir mes packs</button></div>`}</div>`}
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
