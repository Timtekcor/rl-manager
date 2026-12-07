/* RL Manager · Fenêtres : fiche joueur, négociation, prolongation, fiche club.
   Partie « ecrans » : voir docs/ORGANISATION.md. Scripts classiques chargés dans l'ordre par index.html. */
/* ---------- modals ---------- */
function modal(h){queueMicrotask(()=>{if(typeof tutoMaj==='function')tutoMaj()});$('#modal').innerHTML=h?`<div class="modal" data-a="closeBg"><div class="box" role="dialog" aria-modal="true">${h}</div></div>`:'';a11yModal()}
/* accessibilité (#276) : la fenêtre porte le nom de son titre, et le clavier y entre (Échap la ferme déjà, js/demarrage.js) */
function a11yModal(){const b=$('#modal .box');if(!b)return;const t=b.querySelector('h1,h2,h3');if(t){t.id=t.id||'modal-titre';b.setAttribute('aria-labelledby',t.id)}else b.setAttribute('aria-label','Fenêtre');if(!b.contains(document.activeElement)){b.tabIndex=-1;b.focus({preventScroll:true})}}
function playerModal(id){const p=pl(id);if(!p){modal('');return}const t=p.team?team(p.team):null,mine=p.team===S.user,k=know(id);
  const col=g=>`<div><h3>${GRP[g]}</h3>${ATTR.filter(a=>a[2]===g).map(([kk,n])=>{const i=AK.indexOf(kk);if(k<10)return `<div class="l"><span>${n}</span><span class="vn mute">?</span></div>`;const s=shownA(p,kk,i);return `<div class="l"><span>${n}</span><span class="vn ${vc(s.v)}">${s.lo!=null?`${s.lo}–${s.hi}`:s.v}</span></div>`}).join('')}</div>`;
  const role=mine?(U().role[id]||p.role):p.role;
  modal(`<div class="mhead" style="--mc:${t?t.col[0]:'#3b4659'}"><button class="fedit" data-a="face" data-id="${p.id}" aria-label="Modifier le visage de ${esc(p.name)}" title="Modifier le visage">${pface(p,104,true)}<span class="fl">${ic('opt',14)} Visage</span></button><div style="flex:1;min-width:200px"><div class="row" style="gap:8px">${t?crest(t,24):''}<span class="small" style="opacity:.85">${t?esc(t.name):'Agent libre'}</span></div><h2 style="font-size:32px;margin:2px 0">${esc(p.name)}</h2><div class="row small" style="gap:8px">${roleTag(role)}<span>${p.age} ans</span><span>· ${p.nat} (${p.region})</span><span>· ${starsHtml(starsEst(p))}</span></div></div>
  <div style="text-align:center">${obHtml(p,false,mine)}<div class="tiny" style="margin-top:4px;opacity:.8">Niveau</div></div><button class="btn g s" data-a="close" style="position:absolute;top:14px;right:14px">Fermer</button></div>
  <div class="mbody"><div class="kpis" style="margin-bottom:18px">${kp('fin',k>=20?keur(value(p)):'?','Valeur estimée')}${kp('opt',p.ct?keur(p.ct.sal):'—',p.ct?`Salaire / mois · fin S${p.ct.end}`:'Sans contrat')}${kp('eye',Math.round(k)+' %','Connaissance')}${mine?kp('heart',Math.round(p.mor),'Moral')+kp('bolt',Math.round(100-p.fat),'Fraîcheur'):''}</div>
  <div class="card st3c" style="margin-bottom:16px"><div class="row" style="margin-bottom:8px"><h3>Stats</h3><span class="sp"></span>${mine&&!trnOf(p)?trnCell(p):''}</div>${statsHtml(p,mine,!mine&&k<40)}${mine?`<p class="tiny mute" style="margin-top:8px">${upgCost(p)?`Prochain palier d’amélioration (onglet Entraînement, ${keur(upgCost(p))}) : +${UPG.note} sur chaque stat.`:'Améliorations au maximum.'}</p>`:''}</div>
  <div class="grid" style="grid-template-columns:minmax(0,2fr) minmax(220px,1fr)"><div class="attrs">${col('m')}${col('j')}${col('x')}</div><div>${radar(profVals(p),PROFL,t&&t.id===S.user?'#ff8a1f':'#2f80ff')}</div></div>
  <div class="grid g2" style="margin-top:14px"><div><h3 style="margin-bottom:6px">Traits</h3><div class="row" style="gap:6px">${k>=40?(p.traits.map(x=>`<span class="tag">${esc(x)}</span>`).join('')||'<span class="mute small">Aucun trait marquant</span>'):'<span class="mute small">Inconnus : il faut mieux l’observer</span>'}</div></div>
  <div><h3 style="margin-bottom:6px">Statistiques</h3><div class="small mute">Saison : ${p.ss.gp} manches, ${p.ss.g} buts, ${p.ss.as} passes, ${p.ss.sv} arrêts, ${p.ss.mvp} MVP. Carrière : ${p.car.g} buts, ${p.car.t} titres.</div></div></div>
  <div class="row" style="margin-top:18px">${mine?`<button class="btn" data-a="neg" data-id="${id}" data-r="1">Prolonger</button><button class="btn g" data-a="releaseP" data-id="${id}">Libérer (${keur(coutLiberation(p))})</button>`:`<button class="btn" data-a="neg" data-id="${id}">${p.team?`Faire une offre (clause ${keur(value(p))})`:'Proposer un contrat'}</button><button class="btn g" data-a="watch" data-id="${id}">${ic('eye',16)} ${S.watch.includes(id)?'Ne plus observer':'Observer'}</button>`}</div></div>`)}
function negModal(id,renew,msg){const p=pl(id);const a=Math.round(ask(p)*(1+S.neg*.1)/50)*50;const fee=renew||!p.team?0:value(p);
  modal(`<div class="mhead" style="--mc:${p.team?team(p.team).col[0]:'#3b4659'}">${pface(p,72,true)}<div style="flex:1"><div class="tiny" style="opacity:.8">${renew?'Prolongation de contrat':'Négociation'}</div><h2>${esc(p.name)}</h2></div><button class="btn g s" data-a="close">Fermer</button></div><div class="mbody">
  <p class="mute">${renew?'Le joueur demande':'Son agent demande'} environ <b style="color:var(--ink)">${eur(a)}</b> par mois.${fee?` Clause de départ à payer à ${esc(team(p.team).name)} : <b style="color:var(--ink)">${eur(fee)}</b>.`:''} Votre budget : ${eur(S.budget)}.</p>
  ${!renew&&isImport(p,U())?`<p class="small" style="margin:0 0 10px"><b class="warn">Joueur importé</b> (${REG[p.region].n}) : la règle régionale n’autorise qu’<b>un importé parmi vos 3 titulaires</b>.</p>`:''}
  ${msg?`<p class="${msg[0]}">${esc(msg[1])}</p>`:''}
  <div class="row" style="align-items:end;flex-wrap:wrap"><label class="f">Salaire mensuel (€)<input type="number" id="nsal" min="300" step="50" value="${a}" style="width:9em"></label>
  <label class="f">Durée<select id="ndur">${[1,2,3].map(n=>`<option value="${n}">${n} saison${n>1?'s':''}</option>`).join('')}</select></label>
  <label class="f">Statut promis<select id="nst"><option value="1">Titulaire</option><option value="0">Remplaçant</option></select></label>
  <label class="f" title="Versée si vous libérez le joueur avant la fin du contrat. Plus elle est haute, plus il est rassuré.">Indemnité de départ<select id="nind">${CLAUSE_IND.map(n=>`<option value="${n}" ${n===(renew?ctInd(p):3)?'selected':''}>${n?n+' mois de salaire':'Aucune'}</option>`).join('')}</select></label>
  <label class="f" title="Part des gains de tournoi du club versée au joueur. Il accepte un salaire plus bas en échange.">Part des gains<select id="npart">${CLAUSE_PART.map(n=>`<option value="${n}" ${n===(renew?ctPart(p):0)?'selected':''}>${n?n+' %':'Aucune'}</option>`).join('')}</select></label>
  <button class="btn" data-a="offer" data-id="${id}" data-r="${renew?1:0}">Envoyer l’offre</button></div></div>`)}
/* prolongation en un clic (#75) : le salaire le plus bas que le joueur accepte pour 2 saisons, titulaire promis (même calcul que doOffer) */
function renewSal(p){const u=U(),a=ask(p);const repF=(u.rep-(ovr(p)-25+(p.amb-10)*1.5))/25;const m=Math.max(0,-(repF+.35+p.loy*.04))/5;return Math.max(300,Math.ceil(a*(1+m+.001)/50)*50)}
function renew1(id){const p=pl(id);if(!p||p.team!==S.user||!p.ct)return;const sal=renewSal(p);p.ct={sal,end:p.ct.end+2,ind:ctInd(p),part:ctPart(p)};p.mor=clamp(p.mor+6,5,100);save();toast(`${p.name} prolonge jusqu’à la saison ${p.ct.end} pour ${keur(sal)}/mois.`);render()}
function doOffer(id,renew){const p=pl(id),u=U();const sal=+$('#nsal').value||0,dur=+$('#ndur').value,st=+$('#nst').value,ind=+(($('#nind')||{}).value??3),part=+(($('#npart')||{}).value??0);const a=ask(p)*(1+S.neg*.1);const fee=renew||!p.team?0:value(p);
  if(!renew&&u.roster.length>=5)return negModal(id,renew,['bad','Effectif complet (5 joueurs). Libérez un joueur avant de recruter.']);
  if(fee>S.budget)return negModal(id,renew,['bad','Budget insuffisant pour payer la clause.']);
  const repF=(u.rep-(ovr(p)-25+(p.amb-10)*1.5))/25;
  const sc=(sal/a-1)*5+repF+(st?.35:-.45)+(renew?p.loy*.04:0)+(dur===1&&p.age>24?-.15:0)+clauseAttrait(ind,part);
  if(sc>=0){if(fee)payerTransfert(p,fee);
    if(renew)p.ct={sal,end:p.ct.end+dur};else{sign(p,u,sal,S.season+dur-1);S.know[id]=100;S.watch=S.watch.filter(x=>x!==id)}
    p.ct.ind=ind;p.ct.part=part;
    p.mor=clamp(p.mor+6,5,100);S.neg=0;save();modal('');toast(renew?`${p.name} prolonge jusqu’à la saison ${p.ct.end}.`:`${p.name} rejoint ${u.name} !`);render()}
  else if(sc>-.7){S.neg++;negModal(id,renew,['warn','Contre-proposition : le joueur veut un meilleur salaire ou plus de garanties.'])}
  else{S.neg=0;negModal(id,renew,['bad',`Refus. ${u.rep<ovr(p)-25?'Votre réputation est trop faible pour ce joueur.':'L’offre est trop éloignée de ses attentes.'}`])}}
function teamModal(id){const t=team(id);modal(`<div class="mhead" style="--mc:${t.col[0]}">${crest(t,72)}<div style="flex:1"><h2 style="font-size:30px">${esc(t.name)}</h2><div class="small" style="opacity:.85">${REG[t.region].n} · réputation ${t.rep} · ${t.pts.ss} points</div></div><button class="btn g s" data-a="close">Fermer</button></div>
  <div class="mbody"><div class="pcards">${t.roster.map(pl).map(p=>`<div class="pcard" data-a="player" data-id="${p.id}"><div class="top" style="background:linear-gradient(135deg,${t.col[0]},#121925 75%)">${pface(p,60)}<div><div class="nm">${esc(p.name)}</div><div class="tiny">${p.age} ans · ${p.nat}${t.starters.includes(p.id)?'':' · remplaçant'}</div><div style="margin-top:4px">${roleTag(p.role)}</div></div>${obHtml(p,true,t.id===S.user)}</div></div>`).join('')}</div>
  <p class="small mute" style="margin-top:12px">Tendance tactique : ${TACO.style.find(x=>x[0]===t.tac.style)[1].toLowerCase()}, démos ${TACO.demo[t.tac.demo][1].toLowerCase()}.</p></div>`)}

/* Actions des boutons de cet écran (attribut data-a), lancées par le clic commun de js/demarrage.js (#268). */
Object.assign(ACTIONS,{
  player:({id})=>playerModal(id),
  teamv:({id})=>teamModal(id),
  face:({id})=>faceModal(id),
  faceReset:({id})=>{if(S.look)delete S.look[id];save();render();faceModal(id)},
  faceImgDel:async({id})=>{await FACES.del(id);render();faceModal(id)}
});
