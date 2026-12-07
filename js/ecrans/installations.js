/* RL Manager · Rubrique Club : écran Installations (#236). Règles : carriere/installations.js.
   Partie « ecrans » : voir docs/ORGANISATION.md. Scripts classiques chargés dans l'ordre par index.html. */
function vInst(){const ent=instEntretien();
  const carte=it=>{const l=instNiv(it.k),max=l>=INST_MAX,c=max?0:instCout(it,l),ok=!max&&S.budget>=c;
    return `<div class="card inst"><div class="ch">${ic(it.i,18)}<h3>${it.n}</h3><span class="sp"></span><span class="upips inst-pips" title="Niveau ${l}/${INST_MAX}">${Array.from({length:INST_MAX},(_,i)=>`<i class="${i<l?'on':''}"></i>`).join('')}</span></div>
    <p class="small mute" style="margin:0 0 12px">${it.d}</p>
    <div class="inst-eff"><div><span class="tiny mute">Aujourd’hui</span><b>${it.eff(l)}</b></div>${max?'':`<div><span class="tiny mute">Niveau ${l+1}</span><b class="good">${it.eff(l+1)}</b></div>`}</div>
    <div class="row" style="margin-top:14px;gap:10px;flex-wrap:wrap">${max?'<span class="tag good">Niveau maximum</span>':`<button class="${ok?'go':'btn g'}" data-a="instUp" data-id="${it.k}" ${ok?'':'aria-disabled="true"'}>Construire le niveau ${l+1} · ${keur(c)}</button>`}<span class="sp"></span><span class="tiny mute">Entretien ${keur((l+(max?0:1))*INST_ENTR)} / semaine${max?'':' après travaux'}</span></div></div>`};
  return ph('Installations','Investissez pour le long terme : chaque niveau coûte plus cher que le précédent et demande un entretien chaque semaine')+
  `<div class="kpis" style="margin-bottom:16px">${kp('fin',keur(S.budget),'Solde')}${kp('opt',keur(ent*4.33),'Entretien / mois')}${kp('star',INST.reduce((s,it)=>s+instNiv(it.k),0)+' / '+INST.length*INST_MAX,'Niveaux construits')}</div>
  <div class="grid g2">${INST.map(carte).join('')}</div>`}
document.addEventListener('click',e=>{const b=e.target.closest('[data-a="instUp"]');if(b)instAmeliorer(b.dataset.id)});
