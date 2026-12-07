/* RL Manager · Fenêtres : fiche joueur, négociation, prolongation, fiche club.
   Partie « ecrans » : voir docs/ORGANISATION.md. Scripts classiques chargés dans l'ordre par index.html. */
/* ---------- modals ---------- */
function modal(h){queueMicrotask(()=>{if(typeof tutoMaj==='function')tutoMaj()});$('#modal').innerHTML=h?`<div class="modal" data-a="closeBg"><div class="box" role="dialog" aria-modal="true">${h}</div></div>`:'';a11yModal()}
/* accessibilité (#276) : la fenêtre porte le nom de son titre, et le clavier y entre (Échap la ferme déjà, js/demarrage.js) */
function a11yModal(){const b=$('#modal .box');if(!b)return;const t=b.querySelector('h1,h2,h3');if(t){t.id=t.id||'modal-titre';b.setAttribute('aria-labelledby',t.id)}else b.setAttribute('aria-label',tx('fen.fenetre'));if(!b.contains(document.activeElement)){b.tabIndex=-1;b.focus({preventScroll:true})}}
function playerModal(id){const p=pl(id);if(!p){modal('');return}const t=p.team?team(p.team):null,mine=p.team===S.user,k=know(id);
  const col=g=>`<div><h3>${GRP[g]}</h3>${ATTR.filter(a=>a[2]===g).map(([kk,n])=>{const i=AK.indexOf(kk);if(k<10)return `<div class="l"><span>${n}</span><span class="vn mute">?</span></div>`;const s=shownA(p,kk,i);return `<div class="l"><span>${n}</span><span class="vn ${vc(s.v)}">${s.lo!=null?`${s.lo}–${s.hi}`:s.v}</span></div>`}).join('')}</div>`;
  const role=mine?(U().role[id]||p.role):p.role;
  modal(`<div class="mhead" style="--mc:${t?t.col[0]:'#3b4659'}"><button class="fedit" data-a="face" data-id="${p.id}" aria-label="${tx('fen.visage.de',{j:esc(p.name)})}" title="${tx('fen.visage.mod')}">${pface(p,104,true)}<span class="fl">${ic('opt',14)} ${tx('fen.visage')}</span></button><div style="flex:1;min-width:200px"><div class="row" style="gap:8px">${t?crest(t,24):''}<span class="small" style="opacity:.85">${t?esc(t.name):tx('fen.libre')}</span></div><h2 style="font-size:32px;margin:2px 0">${esc(p.name)}</h2><div class="row small" style="gap:8px">${roleTag(role)}<span>${tx('fen.ans',{n:p.age})}</span><span>· ${p.nat} (${p.region})</span><span>· ${starsHtml(starsEst(p))}</span></div></div>
  <div style="text-align:center">${obHtml(p,false,mine)}<div class="tiny" style="margin-top:4px;opacity:.8">${tx('fen.niveau')}</div></div><button class="btn g s" data-a="close" style="position:absolute;top:14px;right:14px">${tx('fen.fermer')}</button></div>
  <div class="mbody"><div class="kpis" style="margin-bottom:18px">${kp('fin',k>=20?keur(value(p)):'?',tx('fen.valeur'))}${kp('opt',p.ct?keur(p.ct.sal):'—',p.ct?tx('fen.salaire',{s:p.ct.end}):tx('fen.sanscontrat'))}${kp('eye',Math.round(k)+' %',tx('fen.connaissance'))}${mine?kp('heart',Math.round(p.mor),tx('fen.moral'))+kp('bolt',Math.round(100-p.fat),tx('fen.fraicheur')):''}</div>
  <div class="card st3c" style="margin-bottom:16px"><div class="row" style="margin-bottom:8px"><h3>${tx('fen.stats')}</h3><span class="sp"></span>${mine&&!trnOf(p)?trnCell(p):''}</div>${statsHtml(p,mine,!mine&&k<40)}${mine?`<p class="tiny mute" style="margin-top:8px">${upgCost(p)?tx('fen.palier',{c:keur(upgCost(p)),n:UPG.note}):tx('fen.palier.max')}</p>`:''}</div>
  <div class="grid" style="grid-template-columns:minmax(0,2fr) minmax(220px,1fr)"><div class="attrs">${col('m')}${col('j')}${col('x')}</div><div>${radar(profVals(p),PROFL,t&&t.id===S.user?'#ff8a1f':'#2f80ff')}</div></div>
  <div class="grid g2" style="margin-top:14px"><div><h3 style="margin-bottom:6px">${tx('fen.traits')}</h3><div class="row" style="gap:6px">${k>=40?(p.traits.map(x=>`<span class="tag">${esc(x)}</span>`).join('')||`<span class="mute small">${tx('fen.traits.aucun')}</span>`):`<span class="mute small">${tx('fen.traits.inconnus')}</span>`}</div></div>
  <div><h3 style="margin-bottom:6px">${tx('fen.statistiques')}</h3><div class="small mute">${tx('fen.bilan',{gp:p.ss.gp,g:p.ss.g,as:p.ss.as,sv:p.ss.sv,mvp:p.ss.mvp,cg:p.car.g,ct:p.car.t})}</div></div></div>
  <div class="row" style="margin-top:18px">${mine?`<button class="btn" data-a="neg" data-id="${id}" data-r="1">${tx('fen.prolonger')}</button><button class="btn g" data-a="releaseP" data-id="${id}">${tx('fen.liberer',{c:keur(coutLiberation(p))})}</button>`:`<button class="btn" data-a="neg" data-id="${id}">${p.team?tx('fen.offre',{c:keur(value(p))}):tx('fen.proposer')}</button><button class="btn g" data-a="watch" data-id="${id}">${ic('eye',16)} ${S.watch.includes(id)?tx('fen.observer.non'):tx('fen.observer')}</button>`}</div></div>`)}
function negModal(id,renew,msg){const p=pl(id);const a=Math.round(ask(p)*(1+S.neg*.1)/50)*50;const fee=renew||!p.team?0:value(p);
  modal(`<div class="mhead" style="--mc:${p.team?team(p.team).col[0]:'#3b4659'}">${pface(p,72,true)}<div style="flex:1"><div class="tiny" style="opacity:.8">${renew?tx('fen.neg.prol'):tx('fen.neg')}</div><h2>${esc(p.name)}</h2></div><button class="btn g s" data-a="close">${tx('fen.fermer')}</button></div><div class="mbody">
  <p class="mute">${tx(renew?'fen.neg.demJ':'fen.neg.demA',{s:`<b style="color:var(--ink)">${eur(a)}</b>`})}${fee?' '+tx('fen.neg.clause',{e:esc(team(p.team).name),c:`<b style="color:var(--ink)">${eur(fee)}</b>`}):''} ${tx('fen.neg.budget',{b:eur(S.budget)})}</p>
  ${!renew&&isImport(p,U())?`<p class="small" style="margin:0 0 10px">${tx('fen.neg.import',{r:REG[p.region].n})}</p>`:''}
  ${msg?`<p class="${msg[0]}">${esc(msg[1])}</p>`:''}
  <div class="row" style="align-items:end;flex-wrap:wrap"><label class="f">${tx('fen.neg.salaire')}<input type="number" id="nsal" min="300" step="50" value="${a}" style="width:9em"></label>
  <label class="f">${tx('fen.neg.duree')}<select id="ndur">${[1,2,3].map(n=>`<option value="${n}">${tx(n>1?'fen.neg.saisons':'fen.neg.saison',{n})}</option>`).join('')}</select></label>
  <label class="f">${tx('fen.neg.statut')}<select id="nst"><option value="1">${tx('fen.neg.tit')}</option><option value="0">${tx('fen.neg.remp')}</option></select></label>
  <label class="f" title="${tx('fen.neg.ind.aide')}">${tx('fen.neg.ind')}<select id="nind">${CLAUSE_IND.map(n=>`<option value="${n}" ${n===(renew?ctInd(p):3)?'selected':''}>${n?tx('fen.neg.mois',{n}):tx('fen.neg.aucune')}</option>`).join('')}</select></label>
  <label class="f" title="${tx('fen.neg.part.aide')}">${tx('fen.neg.part')}<select id="npart">${CLAUSE_PART.map(n=>`<option value="${n}" ${n===(renew?ctPart(p):0)?'selected':''}>${n?n+' %':tx('fen.neg.aucune')}</option>`).join('')}</select></label>
  <button class="btn" data-a="offer" data-id="${id}" data-r="${renew?1:0}">${tx('fen.neg.envoyer')}</button></div></div>`)}
/* prolongation en un clic (#75) : le salaire le plus bas que le joueur accepte pour 2 saisons, titulaire promis (même calcul que doOffer) */
function renewSal(p){const u=U(),a=ask(p);const repF=(u.rep-(ovr(p)-25+(p.amb-10)*1.5))/25;const m=Math.max(0,-(repF+.35+p.loy*.04))/5;return Math.max(300,Math.ceil(a*(1+m+.001)/50)*50)}
function renew1(id){const p=pl(id);if(!p||p.team!==S.user||!p.ct)return;const sal=renewSal(p);p.ct={sal,end:p.ct.end+2,ind:ctInd(p),part:ctPart(p)};p.mor=clamp(p.mor+6,5,100);save();toast(tx('fen.prol.sal',{j:p.name,s:p.ct.end,c:keur(sal)}));render()}
function doOffer(id,renew){const p=pl(id),u=U();const sal=+$('#nsal').value||0,dur=+$('#ndur').value,st=+$('#nst').value,ind=+(($('#nind')||{}).value??3),part=+(($('#npart')||{}).value??0);const a=ask(p)*(1+S.neg*.1);const fee=renew||!p.team?0:value(p);
  if(!renew&&u.roster.length>=5)return negModal(id,renew,['bad',tx('fen.neg.complet')]);
  if(fee>S.budget)return negModal(id,renew,['bad',tx('fen.neg.budgetko')]);
  const repF=(u.rep-(ovr(p)-25+(p.amb-10)*1.5))/25;
  const sc=(sal/a-1)*5+repF+(st?.35:-.45)+(renew?p.loy*.04:0)+(dur===1&&p.age>24?-.15:0)+clauseAttrait(ind,part);
  if(sc>=0){if(fee)payerTransfert(p,fee);
    if(renew)p.ct={sal,end:p.ct.end+dur};else{sign(p,u,sal,S.season+dur-1);S.know[id]=100;S.watch=S.watch.filter(x=>x!==id)}
    p.ct.ind=ind;p.ct.part=part;
    p.mor=clamp(p.mor+6,5,100);S.neg=0;save();modal('');toast(renew?tx('fen.prol',{j:p.name,s:p.ct.end}):tx('fen.rejoint',{j:p.name,e:u.name}));render()}
  else if(sc>-.7){S.neg++;negModal(id,renew,['warn',tx('fen.neg.contre')])}
  else{S.neg=0;negModal(id,renew,['bad',tx('fen.neg.refus')+' '+tx(u.rep<ovr(p)-25?'fen.neg.refus.rep':'fen.neg.refus.loin')])}}
function teamModal(id){const t=team(id);modal(`<div class="mhead" style="--mc:${t.col[0]}">${crest(t,72)}<div style="flex:1"><h2 style="font-size:30px">${esc(t.name)}</h2><div class="small" style="opacity:.85">${REG[t.region].n} · ${tx('fen.club.info',{r:t.rep,p:t.pts.ss})}</div></div><button class="btn g s" data-a="close">${tx('fen.fermer')}</button></div>
  <div class="mbody"><div class="pcards">${t.roster.map(pl).map(p=>`<div class="pcard" data-a="player" data-id="${p.id}"><div class="top" style="background:linear-gradient(135deg,${t.col[0]},#121925 75%)">${pface(p,60)}<div><div class="nm">${esc(p.name)}</div><div class="tiny">${tx('fen.ans',{n:p.age})} · ${p.nat}${t.starters.includes(p.id)?'':' · '+tx('fen.club.remp')}</div><div style="margin-top:4px">${roleTag(p.role)}</div></div>${obHtml(p,true,t.id===S.user)}</div></div>`).join('')}</div>
  <p class="small mute" style="margin-top:12px">${tx('fen.club.tend')} ${TACO.style.find(x=>x[0]===t.tac.style)[1].toLowerCase()}, ${tx('fen.club.demos')} ${TACO.demo[t.tac.demo][1].toLowerCase()}.</p></div>`)}

/* Actions des boutons de cet écran (attribut data-a), lancées par le clic commun de js/demarrage.js (#268). */
Object.assign(ACTIONS,{
  player:({id})=>playerModal(id),
  teamv:({id})=>teamModal(id),
  face:({id})=>faceModal(id),
  faceReset:({id})=>{if(S.look)delete S.look[id];save();render();faceModal(id)},
  faceImgDel:async({id})=>{await FACES.del(id);render();faceModal(id)}
});
