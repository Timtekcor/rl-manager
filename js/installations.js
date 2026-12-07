/* RL Manager · Installations du club (#236).
   Quatre installations à 5 niveaux : un investissement à long terme pour les clubs qui ont de l'argent à placer.
   Coût d'un niveau = base × 1,6^niveau actuel (exponentiel), entretien = 300 € par niveau et par semaine.
   Effets lus par weekly() et ensureRoster() (js/saison.js) via instNiv(). Scripts classiques : rien n'est importé. */
const INST_MAX=5,INST_ENTR=300;
const INST=[
  {k:'ent',n:'Centre d’entraînement',i:'train',base:40000,d:'Les joueurs progressent plus vite à l’entraînement de la semaine.',eff:l=>l?`Progression +${l*8} %`:'Aucun bonus'},
  {k:'ana',n:'Salle d’analyse',i:'eye',base:30000,d:'Vos joueurs suivis et vos adversaires sont mieux connus, plus vite.',eff:l=>l?`Connaissance +${l*3} par semaine`:'Aucun bonus'},
  {k:'str',n:'Studio de création',i:'play',base:35000,d:'Des streams plus rentables et des produits dérivés vendus chaque semaine.',eff:l=>l?`Streams +${l*15} %, ventes ${keur(l*250)} / semaine`:'Aucun bonus'},
  {k:'aca',n:'Académie',i:'star',base:45000,d:'Les jeunes promus de l’académie arrivent avec plus de talent.',eff:l=>l?`Talent des jeunes +${l*4} %`:'Aucun bonus'}];
const instNiv=k=>(S&&S.inst&&S.inst[k])||0;
const instCout=(it,l)=>Math.round(it.base*Math.pow(1.6,l)/1000)*1000;
const instEntretien=()=>INST.reduce((s,it)=>s+instNiv(it.k)*INST_ENTR,0);  // par semaine
function instAmeliorer(k){const it=INST.find(x=>x.k===k),l=instNiv(k);if(!it||l>=INST_MAX)return;const c=instCout(it,l);
  if(S.budget<c){toast(`Il manque ${keur(c-S.budget)} pour ce chantier.`);return}
  S.inst=S.inst||{};S.inst[k]=l+1;S.budget-=c;finLog(`${it.n} niveau ${l+1}`,-c);save();render();toast(`${it.n} : niveau ${l+1} construit.`)}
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
