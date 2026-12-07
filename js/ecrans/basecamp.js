/* RL Manager · Rubrique Équipe : écran Base Camp. Règles et catalogue : carriere/basecamp.js.
   Partie « ecrans » : voir docs/ORGANISATION.md. Scripts classiques chargés dans l'ordre par index.html. */
const CAMP_SVG={
  pc:'<rect x="20" y="6" width="24" height="52" rx="3"/><path d="M26 14h12M26 20h12"/><circle cx="32" cy="34" r="6"/><path class="lum" d="M24 46v8M40 46v8"/>',
  ecran:'<rect x="6" y="10" width="52" height="32" rx="3"/><path class="lum" d="M12 36l12-10 8 6 12-12 8 6"/><path d="M32 42v8M22 54h20"/>',
  chaise:'<path d="M22 6h20a3 3 0 0 1 3 3l-2 26H21L19 9a3 3 0 0 1 3-3z"/><path class="lum" d="M27 12v16M37 12v16"/><path d="M16 36h32l-2 6H18zM32 42v10M20 56l12-4 12 4M16 26v10M48 26v10"/>',
  clavier:'<rect x="4" y="20" width="56" height="24" rx="4"/><path d="M10 27h4M18 27h4M26 27h4M34 27h4M42 27h4M50 27h4M10 33h4M18 33h4M26 33h4M34 33h4M42 33h4M50 33h4"/><path class="lum" d="M18 39h28"/>',
  souris:'<path d="M32 6c-10 0-14 8-14 18v14c0 10 6 20 14 20s14-10 14-20V24c0-10-4-18-14-18z"/><path d="M18 26h28M32 6v20"/><path class="lum" d="M32 12v8"/>',
  manette:'<path d="M18 18h28c8 0 12 8 13 18 1 9-2 14-7 14-4 0-6-4-9-8H21c-3 4-5 8-9 8-5 0-8-5-7-14 1-10 5-18 13-18z"/><path d="M18 27v10M13 32h10"/><circle class="lum" cx="44" cy="28" r="2"/><circle class="lum" cx="49" cy="34" r="2"/>',
  bureau:'<path d="M4 24h56v6H4z"/><path d="M8 30v26M56 30v26M40 30v16h16M44 36h8"/><path class="lum" d="M4 24l4-4h48l4 4"/>',
  table:'<path d="M6 26h52l-4 6H10z"/><path d="M12 32l-4 24M52 32l4 24M20 32v14M44 32v14"/><path class="lum" d="M10 22h44"/>'};
const campIcone=(k,r,t=96)=>`<svg viewBox="0 0 64 64" width="${t}" height="${t}" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" style="color:${CAMP_RAR[r][2]}">${CAMP_SVG[k]}</svg>`;
const campEtoiles=r=>`<span class="bc-et" aria-label="${r} étoile${r>1?'s':''} sur 3">${[1,2,3].map(i=>`<svg viewBox="0 0 24 24" width="14" height="14" class="${i<=r?'on':''}"><path d="M12 3l2.7 5.6 6.1.9-4.4 4.3 1 6.1L12 17l-5.4 2.9 1-6.1-4.4-4.3 6.1-.9z"/></svg>`).join('')}</span>`;
function vCamp(){const f=UI.bcF||'tout',par=matchMedia('(max-width:700px)').matches?6:10;
  let l=CAMP.flatMap(it=>[0,1,2,3].map(r=>({it,r})));
  if(f==='eq')l=l.filter(x=>campNiv(x.it[0])===x.r);else if(f!=='tout')l=l.filter(x=>x.it[0]===f);
  const nbp=Math.max(1,Math.ceil(l.length/par)),p=Math.min(UI.bcP||0,nbp-1),bon=campBonus(),brut=campBrut(),u=U(),note=teamOvr(u);
  const det=CAMP.filter(it=>campNiv(it[0])>=0).map(it=>`${campNom(it,campNiv(it[0]))} : +${it[3][campNiv(it[0])]} %`).join('\n')||'Aucun équipement installé';
  const gain=UI.campGain;UI.campGain=0;
  const pastilles=`<div class="bc-pas"><div class="bc-pa"><span class="bc-pi">${ic('fin',20)}</span><div><span>Budget équipe</span><b>${keur(S.budget)}</b></div></div>
    <div class="bc-pa${gain?' bc-flash':''}" title="${det}${brut>CAMP_MAX?`\nPlafond : +${CAMP_MAX} %`:''}"><span class="bc-pi bon">${ic('bolt',20)}</span><div><span>Bonus total</span><b class="good">+${bon} %</b></div>${gain?`<i class="bc-gain">+${gain} %</i>`:''}</div></div>`;
  const carte=({it,r})=>{const k=it[0],own=campNiv(k),R=CAMP_RAR[r],prix=it[4][r],ok=S.budget>=prix;
    const etat=own===r?'eq':own>r?'mieux':ok?'dispo':'cher';
    const pied=etat==='eq'?'<span class="bc-badge">Équipé</span>':etat==='mieux'?'<span class="bc-off">Possédé mieux</span>'
      :`<button class="bc-buy" data-a="bcBuy" data-id="${k}" data-v="${r}" ${ok?'':`aria-disabled="true" title="Il manque ${keur(prix-S.budget)}"`}>Acheter</button>`;
    return `<div class="bc-c ${R[0]} ${etat}" style="--rc:${R[2]}"><div class="bc-v">${campIcone(k,r)}</div>${campEtoiles(r)}
      <div class="bc-n"><b>${campNom(it,r)}</b><span class="bc-r">${R[1]}</span></div>
      <div class="bc-l"><span>Note équipe</span><b class="good">+${it[3][r]} %</b></div>
      <div class="bc-f"><b class="bc-px">${keur(prix)}</b>${pied}</div></div>`};
  const fil=[['tout','Tout'],...CAMP.map(it=>[it[0],it[2]]),null,['eq','Équipés']];
  return ph('Le Base Camp','Équipez votre salle d’entraînement : chaque équipement augmente la note de l’équipe.',pastilles)+
  `<div class="bc-fil" role="tablist">${fil.map(x=>x?`<button role="tab" aria-selected="${f===x[0]}" class="${f===x[0]?'on':''}" data-a="bcF" data-v="${x[0]}">${x[1]}</button>`:'<span class="bc-sep"></span>').join('')}
    <span class="sp hide-s"></span><span class="tiny mute hide-s">Note de l’équipe ${note} · avec le Base Camp <b class="good">${Math.round(note*(1+bon/100))}</b></span></div>
  ${l.length?`<div class="bc-g">${l.slice(p*par,p*par+par).map(carte).join('')}</div>`:`<div class="card mute" style="text-align:center;padding:40px">Aucun équipement installé pour l’instant.</div>`}
  ${nbp>1?`<div class="bc-pag"><button data-a="bcP" data-v="${p-1}" ${p?'':'disabled'} aria-label="Page précédente">‹</button>${Array.from({length:nbp},(_,i)=>`<button class="${i===p?'on':''}" data-a="bcP" data-v="${i}">${i+1}</button>`).join('')}<button data-a="bcP" data-v="${p+1}" ${p<nbp-1?'':'disabled'} aria-label="Page suivante">›</button></div>`:''}
  <p class="tiny mute" style="text-align:center;margin-top:10px">Un seul équipement par catégorie : une rareté supérieure remplace l’ancienne. Bonus total plafonné à +${CAMP_MAX} %.</p>`}
function campConfirmer(k,r){const it=CAMP.find(x=>x[0]===k);r=+r;if(!it)return;const prix=it[4][r];
  if(S.budget<prix){toast(`Il manque ${keur(prix-S.budget)} pour ${campNom(it,r)}.`);const b=$('.bc-pa b');if(b){b.classList.remove('refus');void b.offsetWidth;b.classList.add('refus')}return}
  const own=campNiv(k);
  modal(`<div class="bc-box"><div class="bc-mo" style="--rc:${CAMP_RAR[r][2]}"><div class="bc-v">${campIcone(k,r,80)}</div><div><h3>${campNom(it,r)}</h3>${campEtoiles(r)}
    <p class="small mute" style="margin:8px 0 0">Note équipe <b class="good">+${it[3][r]} %</b>${own>=0?` · remplace ${campNom(it,own)} (+${it[3][own]} %)`:''}</p></div></div>
    <div class="bc-mol"><span>Prix</span><b>${keur(prix)}</b></div><div class="bc-mol"><span>Budget après achat</span><b>${keur(S.budget-prix)}</b></div>
    <div class="row" style="gap:10px;justify-content:flex-end;margin-top:16px"><button class="btn g" data-a="close">Annuler</button><button class="bc-buy" data-a="bcOk" data-id="${k}" data-v="${r}">Confirmer l’achat</button></div></div>`)}
document.addEventListener('click',e=>{const b=e.target.closest('[data-a^="bc"]');if(!b||!S)return;const a=b.dataset.a,v=b.dataset.v;
  if(a==='bcF'){UI.bcF=v;UI.bcP=0;render()}else if(a==='bcP'){UI.bcP=+v;render()}
  else if(a==='bcBuy')campConfirmer(b.dataset.id,v);else if(a==='bcOk'){modal('');campAchat(b.dataset.id,v)}});
function campAchat(k,r){const it=CAMP.find(x=>x[0]===k),res=campAcheter(k,r);if(!it)return;
  if(!res.ok){if(res.manque)toast(`Il manque ${keur(res.manque)} pour ${campNom(it,+r)}.`);return}
  UI.campGain=res.gain;render();toast(`${campNom(it,+r)} installé${['chaise','souris','manette','table'].includes(k)?'e':''}.`)}
