/* RL Manager · Rubrique Club : écran Installations (#236). Règles : carriere/installations.js.
   Trois onglets depuis la fusion du Base Camp (#319, P5) : Bâtiments, Matériel du centre d'entraînement (ecrans/basecamp.js), Lieu de vie (ecrans/basecamp-carte.js).
   Partie « ecrans » : voir docs/ORGANISATION.md. Scripts classiques chargés dans l'ordre par index.html. */
function vInst(){const ent=instEntretien(),vue=['bat','mat','lieux'].includes(UI.instV)?UI.instV:'bat';
  const carte=it=>{const l=instNiv(it.k),max=l>=INST_MAX,c=max?0:instCout(it,l),ok=!max&&S.budget>=c;
    return `<div class="card inst"><div class="ch">${ic(it.i,18)}<h3>${it.n}</h3><span class="sp"></span><span class="upips inst-pips" title="${tx('ins.niveaude',{n:l,m:INST_MAX})}">${Array.from({length:INST_MAX},(_,i)=>`<i class="${i<l?'on':''}"></i>`).join('')}</span></div>
    <p class="small mute" style="margin:0 0 12px">${it.d}</p>
    <div class="inst-eff"><div><span class="tiny mute">${tx('ins.auj')}</span><b>${it.eff(l)}</b></div>${max?'':`<div><span class="tiny mute">${tx('bur.niveau',{n:l+1})}</span><b class="good">${it.eff(l+1)}</b></div>`}</div>
    <div class="row" style="margin-top:14px;gap:10px;flex-wrap:wrap">${max?`<span class="tag good">${tx('ins.max')}</span>`:`<button class="${ok?'go':'btn g'}" data-a="instUp" data-id="${it.k}" ${ok?'':'aria-disabled="true"'}>${tx('ins.construire',{n:l+1,c:keur(c)})}</button>`}<span class="sp"></span><span class="tiny mute">${tx(max?'ins.entretien':'ins.entretien.apres',{c:keur((l+(max?0:1))*INST_ENTR)})}</span></div></div>`};
  const seg=`<div class="seg bc-seg" role="tablist">${['bat','mat','lieux'].map(k=>[k,tx('ins.v.'+k)]).map(([k,n])=>`<button role="tab" aria-selected="${vue===k}" class="${vue===k?'on':''}" data-a="instV" data-v="${k}">${n}</button>`).join('')}</div>`;
  if(vue==='mat')return ph(tx('onglet.inst'),tx('ins.mat.d'),campPastilles())+seg+campGrille();
  if(vue==='lieux')return ph(tx('onglet.inst'),tx('ins.lieux.d'),campPastilles())+seg+bootCarte();
  return ph(tx('onglet.inst'),tx('ins.bat.d'))+seg+
  `<div class="kpis" style="margin:16px 0">${kp('fin',keur(S.budget),tx('fin.solde'))}${kp('opt',keur(ent*4.33),tx('ins.entmois'))}${kp('star',INST.reduce((s,it)=>s+instNiv(it.k),0)+' / '+INST.length*INST_MAX,tx('ins.construits'))}</div>
  <div class="grid g2">${INST.map(carte).join('')}</div>`}
document.addEventListener('click',e=>{const b=e.target.closest('[data-a="instUp"]');if(b)instAmeliorer(b.dataset.id)});
Object.assign(ACTIONS,{instV:({v})=>{UI.instV=v;render()}});
