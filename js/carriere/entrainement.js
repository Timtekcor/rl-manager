/* RL Manager · Entraînement : jours de la semaine, activités, plannings, entraînement ciblé.
   Partie « carriere » : voir docs/ORGANISATION.md. Scripts classiques chargés dans l'ordre par index.html. */
const DAYS=['Lun','Mar','Mer','Jeu','Ven','Sam','Dim'];
const ACT={meca:{n:'Méca',f:6,m:1,j:.2,x:.1},scrim:{n:'Scrims',f:8,m:.4,j:.9,x:.3},vod:{n:'VOD review',f:3,m:0,j:.6,x:.5},ranked:{n:'Ranked',f:5,m:.5,j:.4,x:.1},repos:{n:'Repos',f:-16,m:0,j:0,x:0},stream:{n:'Stream',f:2,m:0,j:0,x:0}};
const PRESET={'Équilibré':['meca','scrim','vod','scrim','meca','stream','repos'],'Intensif':['meca','scrim','scrim','vod','meca','scrim','repos'],'Récupération':['vod','repos','meca','repos','scrim','stream','repos']};
/* Entraînement ciblé : une stat par joueur, dure 24 h (temps réel), relançable une fois fini, coûte de la fraîcheur.
   À la fin : +1 sur la stat choisie (les attributs de cette stat montent jusqu'à +1 affiché, plafond 20). */
const TRN={dur:864e5,fat:15,gain:1,max:85};
const trnOf=p=>(S.trn||{})[p.id]||null;
function trnStart(p,k){S.trn=S.trn||{};if(trnOf(p)||!STATS.some(s=>s[0]===k)||p.fat>TRN.max)return false;S.trn[p.id]={k,t:Date.now()};p.fat=clamp(p.fat+trnFat(),0,100);return true}
/* Fraîcheur perdue par entraînement, réduite par la récupération du lieu de bootcamp (carriere/basecamp.js). */
const trnFat=()=>Math.round(TRN.fat*(1-(typeof bootRecup==='function'?bootRecup():0)/100));
function trnFin(){if(!S||!S.trn)return [];const fin=[];for(const [id,e] of Object.entries(S.trn)){if(Date.now()-e.t<TRN.dur)continue;delete S.trn[id];const p=S.players[id],st=STATS.find(s=>s[0]===e.k);if(!p||!st||p.team!==S.user)continue;
  const i=STATS.indexOf(st),r=U().role[p.id],t=stats3(p,r)[i]+TRN.gain;let n=0;while(stats3(p,r)[i]<t&&n++<400&&Object.keys(st[2]).some(k=>p.a[k]<20))for(const k in st[2])p.a[k]=Math.min(20,p.a[k]+.01);fin.push([p,st[1]])}return fin}
