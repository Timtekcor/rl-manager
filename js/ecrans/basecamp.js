/* RL Manager · Rubrique Équipe : écran Base Camp. Règles et catalogue : carriere/basecamp.js.
   Partie « ecrans » : voir docs/ORGANISATION.md. Scripts classiques chargés dans l'ordre par index.html. */
/* Illustrations : img/basecamp/<catégorie>-<rareté>.svg (dessins originaux, 200×160). */
const campIcone=(k,r,t=150)=>`<img src="img/basecamp/${k}-${CAMP_RAR[r][0]}.svg" width="${t}" height="${Math.round(t*.8)}" alt="" loading="lazy" decoding="async">`;
const campEtoiles=r=>`<span class="bc-et" aria-label="${r+1} étoile${r?'s':''} sur 4">${[0,1,2,3].map(i=>`<svg viewBox="0 0 24 24" width="14" height="14" class="${i<=r?'on':''}"><path d="M12 3l2.7 5.6 6.1.9-4.4 4.3 1 6.1L12 17l-5.4 2.9 1-6.1-4.4-4.3 6.1-.9z"/></svg>`).join('')}</span>`;
function vCamp(){const f=UI.bcF||'tout',par=matchMedia('(max-width:700px)').matches?6:10;
  let l=CAMP.flatMap(it=>[0,1,2,3].map(r=>({it,r})));
  if(f==='eq')l=l.filter(x=>campNiv(x.it[0])===x.r);else if(f!=='tout')l=l.filter(x=>x.it[0]===f);
  const nbp=Math.max(1,Math.ceil(l.length/par)),p=Math.min(UI.bcP||0,nbp-1),bon=noteBonusTotal(),brut=campBrut(),u=U(),note=teamOvr(u);
  const det=[`Lieu : ${bootOn()[1]} +${bootNote()} %`,...CAMP.filter(it=>campNiv(it[0])>=0).map(it=>`${campNom(it,campNiv(it[0]))} : +${it[3][campNiv(it[0])]} %`)].join('\n');
  const gain=UI.campGain;UI.campGain=0;
  const pastilles=`<div class="bc-pas"><div class="bc-pa"><span class="bc-pi">${ic('fin',20)}</span><div><span>Budget équipe</span><b>${keur(S.budget)}</b></div></div>
    <div class="bc-pa${gain?' bc-flash':''}" title="${det}${brut>CAMP_MAX?`\nMatériel plafonné à +${CAMP_MAX} %`:''}"><span class="bc-pi bon">${ic('bolt',20)}</span><div><span>Bonus total</span><b class="good">+${bon} %</b></div>${gain?`<i class="bc-gain">+${gain} %</i>`:''}</div>
    <div class="bc-pa" title="Fraîcheur perdue par entraînement réduite d’autant"><span class="bc-pi bon">${ic('heart',20)}</span><div><span>Récupération</span><b class="good">+${bootRecup()} %</b></div></div></div>`;
  const carte=({it,r})=>{const k=it[0],own=campNiv(k),R=CAMP_RAR[r],prix=it[4][r],ok=S.budget>=prix;
    const etat=own===r?'eq':own>r?'mieux':ok?'dispo':'cher';
    const pied=etat==='eq'?'<span class="bc-badge">Équipé</span>':etat==='mieux'?'<span class="bc-off">Possédé mieux</span>'
      :`<button class="bc-buy" data-a="bcBuy" data-id="${k}" data-v="${r}" ${ok?'':`aria-disabled="true" title="Il manque ${keur(prix-S.budget)}"`}>Acheter</button>`;
    return `<div class="bc-c ${R[0]} ${etat}" style="--rc:${R[2]}"><div class="bc-v">${campIcone(k,r)}</div>${campEtoiles(r)}
      <div class="bc-n"><b>${campNom(it,r)}</b></div><div class="bc-n bc-sub"><span class="tiny mute">${it[1]}</span><span class="bc-r">${R[1]}</span></div>
      <div class="bc-l"><span>Note équipe</span><b class="good">+${it[3][r]} %</b></div>
      <div class="bc-f"><b class="bc-px">${keur(prix)}</b>${pied}</div></div>`};
  const fil=[['tout','Tout'],...CAMP.map(it=>[it[0],it[2]]),null,['eq','Équipés']];
  const vue=UI.bcV||'lieux',seg=`<div class="seg bc-seg" role="tablist">${[['lieux','Carte des lieux'],['mat','Matériel']].map(([k,n])=>`<button role="tab" aria-selected="${vue===k}" class="${vue===k?'on':''}" data-a="bcV" data-v="${k}">${n}</button>`).join('')}</div>`;
  const tete=ph('Le Base Camp','Choisissez où vit l’équipe et équipez sa salle : chaque lieu et chaque équipement augmentent la note de l’équipe.',pastilles)+seg;
  if(vue==='lieux')return tete+bootCarte();
  return tete+`<div class="bc-fil" role="tablist">${fil.map(x=>x?`<button role="tab" aria-selected="${f===x[0]}" class="${f===x[0]?'on':''}" data-a="bcF" data-v="${x[0]}">${x[1]}</button>`:'<span class="bc-sep"></span>').join('')}
    <span class="sp hide-s"></span><span class="tiny mute hide-s">Note de l’équipe ${note} · avec le Base Camp <b class="good">${Math.round(note*(1+bon/100))}</b></span></div>
  ${l.length?`<div class="bc-g">${l.slice(p*par,p*par+par).map(carte).join('')}</div>`:`<div class="card mute" style="text-align:center;padding:40px">Aucun équipement installé pour l’instant.</div>`}
  ${nbp>1?`<div class="bc-pag"><button data-a="bcP" data-v="${p-1}" ${p?'':'disabled'} aria-label="Page précédente">‹</button>${Array.from({length:nbp},(_,i)=>`<button class="${i===p?'on':''}" data-a="bcP" data-v="${i}">${i+1}</button>`).join('')}<button data-a="bcP" data-v="${p+1}" ${p<nbp-1?'':'disabled'} aria-label="Page suivante">›</button></div>`:''}
  <p class="tiny mute" style="text-align:center;margin-top:10px">Un seul équipement par catégorie : une rareté supérieure remplace l’ancienne. Bonus total plafonné à +${CAMP_MAX} %.</p>`}
function campConfirmer(k,r){const it=CAMP.find(x=>x[0]===k);r=+r;if(!it)return;const prix=it[4][r];
  if(S.budget<prix){toast(`Il manque ${keur(prix-S.budget)} pour ${campNom(it,r)}.`);const b=$('.bc-pa b');if(b){b.classList.remove('refus');void b.offsetWidth;b.classList.add('refus')}return}
  const own=campNiv(k);
  modal(`<div class="bc-box"><div class="bc-mo" style="--rc:${CAMP_RAR[r][2]}"><div class="bc-v">${campIcone(k,r,120)}</div><div><h3>${campNom(it,r)}</h3><div class="tiny mute">${it[1]} · ${CAMP_RAR[r][1]}</div>${campEtoiles(r)}
    <p class="small mute" style="margin:8px 0 0">Note équipe <b class="good">+${it[3][r]} %</b>${own>=0?` · remplace ${campNom(it,own)} (+${it[3][own]} %)`:''}</p></div></div>
    <div class="bc-mol"><span>Prix</span><b>${keur(prix)}</b></div><div class="bc-mol"><span>Budget après achat</span><b>${keur(S.budget-prix)}</b></div>
    <div class="row" style="gap:10px;justify-content:flex-end;margin-top:16px"><button class="btn g" data-a="close">Annuler</button><button class="bc-buy" data-a="bcOk" data-id="${k}" data-v="${r}">Confirmer l’achat</button></div></div>`)}
document.addEventListener('click',e=>{const b=e.target.closest('[data-a^="bc"]');if(!b||!S)return;const a=b.dataset.a,v=b.dataset.v;
  if(a==='bcV'){UI.bcV=v;render()}else if(a==='bcF'){UI.bcF=v;UI.bcP=0;render()}else if(a==='bcP'){UI.bcP=+v;render()}
  else if(a==='bcBuy')campConfirmer(b.dataset.id,v);else if(a==='bcOk'){modal('');campAchat(b.dataset.id,v)}});
function campAchat(k,r){const it=CAMP.find(x=>x[0]===k),res=campAcheter(k,r);if(!it)return;
  if(!res.ok){if(res.manque)toast(`Il manque ${keur(res.manque)} pour ${campNom(it,+r)}.`);return}
  UI.campGain=res.gain;render();toast(`${campNom(it,+r)} installé dans la salle.`)}
