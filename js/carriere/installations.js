/* RL Manager · Installations du club (#236).
   Quatre installations à 5 niveaux : un investissement à long terme pour les clubs qui ont de l'argent à placer.
   Coût d'un niveau = base × 1,6^niveau actuel (exponentiel), entretien = 300 € par niveau et par semaine.
   Effets lus par weekly() et ensureRoster() (js/saison.js) via instNiv(). Scripts classiques : rien n'est importé. */
const INST_MAX=5,INST_ENTR=300;
const INST=[
  {k:'ent',n:'Centre d’entraînement',i:'train',base:40000,d:'Les joueurs progressent plus vite à l’entraînement de la semaine. Équipez-le aussi en matériel (onglet Matériel).',eff:l=>l?`Progression +${l*8} %`:'Aucun bonus'},
  {k:'ana',n:'Salle d’analyse',i:'eye',base:30000,d:'Vos joueurs suivis et vos adversaires sont mieux connus, plus vite.',eff:l=>l?`Connaissance +${l*3} par semaine`:'Aucun bonus'},
  {k:'str',n:'Studio de création',i:'play',base:35000,d:'Des streams plus rentables et des produits dérivés vendus chaque semaine.',eff:l=>l?`Streams +${l*15} %, ventes ${keur(l*250)} / semaine`:'Aucun bonus'},
  {k:'aca',n:'Académie',i:'star',base:45000,d:'Les jeunes promus de l’académie arrivent avec plus de talent.',eff:l=>l?`Talent des jeunes +${l*4} %`:'Aucun bonus'}];
const instNiv=k=>(S&&S.inst&&S.inst[k])||0;
const instCout=(it,l)=>Math.round(it.base*Math.pow(1.6,l)/1000)*1000;
const instEntretien=()=>INST.reduce((s,it)=>s+instNiv(it.k)*INST_ENTR,0);  // par semaine
function instAmeliorer(k){const it=INST.find(x=>x.k===k),l=instNiv(k);if(!it||l>=INST_MAX)return;const c=instCout(it,l);
  if(S.budget<c){toast(`Il manque ${keur(c-S.budget)} pour ce chantier.`);return}
  S.inst=S.inst||{};S.inst[k]=l+1;S.budget-=c;finLog(`${it.n} niveau ${l+1}`,-c);save();render();toast(`${it.n} : niveau ${l+1} construit.`)}
