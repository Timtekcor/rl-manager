/* RL Manager · Le club et le manager : objectifs du propriétaire, contrat du manager, licenciement.
   Partie « carriere » : voir docs/ORGANISATION.md. Scripts classiques chargés dans l'ordre par index.html. */
/* Objectif de saison (#225) : choisi selon le rang RÉEL du club dans sa région (note du trio), pas sa réputation,
   et selon les places qualificatives (QUOTA). Échelle de 0 à 6 ; mesuré sur 64 saisons simulées, un club qui joue
   à son niveau remplit son objectif environ 2 fois sur 3. */
const OBJ=[['manches',''],['open8',''],['opensf',''],['major','Se qualifier pour un Major'],['worlds','Se qualifier pour le Mondial'],['majsf','Atteindre le dernier carré d’un Major'],['win','Gagner un Major ou le Mondial']];
const OBJ_OK=15,OBJ_PROCHE=-10,OBJ_RATE=-25;
const objR=reg=>REG[reg]&&REG[reg].teams>=16?4:3;  // tours d'un Open de la région : 16 équipes (4 tours) ou 8 (3 tours)
const objOpenTxt=(w,R)=>{const tour=R-w;return tour<=0?'Gagner un Open':tour===1?'Atteindre la finale d’un Open':tour===2?'Atteindre une demi-finale d’Open':'Atteindre les quarts de finale d’un Open'};
function objFor(t){if(typeof t!=='object')t=U();const reg=t.region,R=objR(reg),Q=QUOTA[reg]||1,ts=Object.values(S.teams).filter(x=>x.region===reg).sort((a,b)=>teamOvr(b)-teamOvr(a)),rk=ts.indexOf(t)+1,N=ts.length;
  let i=rk===1&&REG[reg].str>=.97?5:rk<=Math.max(1,Math.floor(Q*.6))?4:rk<=Q?3:rk<=Q+1?2:rk<=Math.floor(Math.min(N,R===4?16:8)*.7)?1:0;
  if(i===2&&R===3)i=1;  // Open à 8 : une série gagnée = demi-finale, déjà un bel objectif
  return objDe(i,R,clamp(N-rk,1,4))}  // bas de tableau : gagner des manches (4 pour le 12e sur 16 … 1 pour le dernier)
function objDe(i,R,n){const [code,txt]=OBJ[i];n=n||1;return {code,i,n,text:code==='manches'?`Gagner au moins ${n} manche${n>1?'s':''} en tournoi`:code==='open8'?objOpenTxt(1,R):code==='opensf'?objOpenTxt(2,R):txt}}
const objWins=(place,R)=>place>=99?-1:R-Math.ceil(Math.log2(place));
/* ---------- propriétaire et contrat du manager (#214) ----------
   Objectif suivi en direct, bonus dès qu'il est atteint, bilan de mi-saison avec ultimatum si la confiance est basse.
   Le contrat du manager compte : à son terme, le propriétaire propose une prolongation, ou ne renouvelle pas (confiance < 40). */
const MI_SAISON=10,CONF_RENOUV=30;
const salMgr=rep=>Math.round((1.6+rep*.05)*10)/10;
function objAtteint(o,sb){o=o||S.board.obj;sb=sb||S.sb;const R=objR(U().region),w=objWins(sb.open,R);
  return o.code==='manches'?(sb.gw||0)>=(o.n||1)||w>=1:o.code==='open8'?w>=1:o.code==='opensf'?w>=2:o.code==='major'?!!sb.maj:o.code==='worlds'?!!sb.wq:o.code==='majsf'?(sb.majP||99)<=4||!!sb.wwin:!!(sb.mwin||sb.wwin)}
const objIdx=o=>o.i??OBJ.findIndex(x=>x[0]===o.code);
/* fin de saison : +15 si atteint (+22 si dépassé de deux crans), -10 si le cran du dessous est atteint, sinon -25 */
function objBilan(o,sb){const i=objIdx(o),R=objR(U().region),at=k=>objAtteint(objDe(k,R),sb);
  if(at(i)){const plus=i+2<OBJ.length&&at(i+2);return {d:plus?OBJ_OK+7:OBJ_OK,plus}}
  const proche=i>0?at(i-1):(sb.gw||0)>=Math.ceil((o.n||1)/2);return {d:proche?OBJ_PROCHE:OBJ_RATE,proche}}
function objChances(){const c=S.board.obj.code,typ=c==='manches'?['open','duo','solo']:c==='open8'||c==='opensf'?['open']:c==='major'||c==='majsf'?['major']:c==='worlds'?['worlds']:['major','worlds'];let n=0;
  for(let w=S.event?S.week:S.week+1;w<CAL.length;w++)if(typ.includes(wk(w).ev))n++;return n}
function objEtat(){const o=S.board.obj,sb=S.sb,ok=objAtteint(o,sb),n=objChances(),c=S.board.conf;
  const fait=o.code==='manches'?`${sb.gw||0} manche${(sb.gw||0)>1?'s':''} gagnée${(sb.gw||0)>1?'s':''} sur ${o.n||1}`:o.code==='open8'||o.code==='opensf'?(sb.open<99?`Meilleur Open : ${plTxt(sb.open).toLowerCase()}`:'Aucun Open terminé'):o.code==='major'?(sb.maj?'Qualifié pour un Major':'Pas encore de Major'):o.code==='majsf'?(sb.majP?`Meilleur Major : ${plTxt(sb.majP).toLowerCase()}`:'Pas encore de Major'):o.code==='worlds'?(sb.wq?'Qualifié pour le Mondial':'Pas encore qualifié'):(sb.mwin||sb.wwin?'Titre majeur remporté':'Pas encore de titre majeur');
  const ench=o.code==='manches'?'tournoi':o.code==='open8'||o.code==='opensf'?'Open':o.code==='major'||o.code==='majsf'?'Major':o.code==='worlds'?'Mondial':'grand rendez-vous';
  const pire=c+OBJ_RATE,fin=contratFin()===S.season,lic=pire<15,risque=!ok&&(lic||(fin&&pire<CONF_RENOUV));
  return {ok,n,fait,ench,risque,fin:fin&&!lic,txt:ok?'objectif atteint':n?`encore ${n} ${ench}${n>1&&(ench==='Open'||ench==='Major'||ench==='tournoi')?'s':''} pour y arriver`:'plus aucune chance cette saison'}}
function objVerifier(){if(!S.sb||S.sb.objOk||!objAtteint())return;S.sb.objOk=true;S.board.conf=clamp(S.board.conf+6,0,100);
  newsAdd('Objectif de saison atteint !',`Le propriétaire vous félicite : « ${S.board.obj.text} » est rempli. Sa confiance monte, et un bonus vous attend en fin de saison.`)}
function bilanProprio(){const e=objEtat(),c=Math.round(S.board.conf),u=U(),tr=c-Math.round(S.board.c0??c);
  const tend=tr>0?` Elle a gagné ${tr} points depuis le début de saison.`:tr<0?` Elle a perdu ${-tr} points depuis le début de saison.`:'';
  const alerte=e.risque?` Attention : si l’objectif est manqué, ${e.fin?'votre contrat ne sera pas renouvelé':'vous serez licencié'}.`:'';
  if(c>=60&&!e.risque)newsAdd('Bilan de mi-saison : le propriétaire est satisfait',`Confiance : ${c} %.${tend} ${e.ok?'L’objectif est déjà atteint, continuez sur cette lancée.':`Objectif « ${S.board.obj.text} » : ${e.txt}.`}`);
  else if(c>=35||e.ok)newsAdd('Bilan de mi-saison : le propriétaire attend mieux',`Confiance : ${c} %.${tend} ${e.ok?'L’objectif est atteint, mais les résultats doivent suivre.':`Il compte sur vous pour « ${S.board.obj.text} » : ${e.txt}.`}${alerte}`);
  else newsAdd('Ultimatum du propriétaire',`Confiance : ${c} %.${tend} Si « ${S.board.obj.text} » n’est pas atteint d’ici la fin de saison, vous serez remplacé à la tête de ${u.name}. ${e.n?`Il vous reste ${e.txt.replace('encore ','').replace(' pour y arriver','')}.`:''}`)}
function contratFin(){const C=S.contrat;return C?C.s+C.dur-1:null}
function contratFinSaison(ok){const C=S.contrat,u=U();
  if(!C){S.contrat={dur:2,sal:salMgr(u.rep),s:S.season+1};return}
  if(S.fired||S.season<contratFin()||C.attente)return;
  const c=S.board.conf;
  if(c<CONF_RENOUV){S.fired=true;S.finContrat=true;return}  // les messages de fin de saison sont déjà dans la boîte
  const dur=c>=75?3:2,sal=Math.round(Math.max(C.sal,salMgr(u.rep))*(1+(c-50)/250+(ok?.08:0))*10)/10;C.attente=true;
  newsAdd('Le propriétaire veut prolonger votre contrat',`Votre contrat avec ${u.name} se termine. Le propriétaire propose ${dur} saisons de plus à ${String(sal).replace('.',',')} k€ par mois. Sans réponse d’ici trois semaines, l’offre est acceptée.`,{type:'mgrCtr',dur,sal})}
function contratRepondre(id,oui){const m=S.inbox.find(x=>x.id===id);if(!m||!m.act||m.act.type!=='mgrCtr'||m.act.done)return;m.act.done=true;m.read=true;const C=S.contrat;if(C)delete C.attente;
  if(oui){S.contrat={dur:m.act.dur,sal:m.act.sal,s:S.season};S.board.conf=clamp(S.board.conf+3,0,100);toast(`Contrat prolongé jusqu’à la fin de la saison ${contratFin()}.`)}
  else{S.fired=true;S.finContrat='refus';licencie();UI.tab='home'}
  save();render()}
function contratAuto(){if(S.week<3)return;const m=S.inbox.find(x=>x.act&&x.act.type==='mgrCtr'&&!x.act.done);if(!m)return;m.act.done=true;const C=S.contrat;if(C)delete C.attente;S.contrat={dur:m.act.dur,sal:m.act.sal,s:S.season};
  newsAdd('Contrat prolongé',`Sans réponse de votre part, la prolongation a été signée : ${m.act.dur} saisons à ${String(m.act.sal).replace('.',',')} k€ par mois, jusqu’à la fin de la saison ${contratFin()}.`)}

/* ---------- licenciement (#74) : offres d'autres clubs ou fin de partie, plus de « mode libre » ---------- */
function licencie(){const u=U(),fc=S.finContrat;delete S.finContrat;
  // départ volontaire (prolongation refusée) : des clubs de niveau égal ou un peu au-dessus ; sinon plutôt plus modestes
  const pool=fc==='refus'?Object.values(S.teams).filter(t=>t.id!==S.user).sort((a,b)=>Math.abs(a.rep-u.rep-6)-Math.abs(b.rep-u.rep-6)):Object.values(S.teams).filter(t=>t.id!==S.user).sort((a,b)=>(a.rep>u.rep)-(b.rep>u.rep)||(a.region!==u.region)-(b.region!==u.region)||(a.rep>u.rep?a.rep-b.rep:b.rep-a.rep));
  const offers=[];for(const t of pool){if(offers.length>=3)break;if(rnd()<(fc==='refus'?.85:.7))offers.push(t.id)}
  S.chomage={from:S.user,offers,raison:fc||null};S.fired=true;
  const m=S.inbox.find(x=>x.title==='Vous êtes licencié');const txt=`${fc==='refus'?`Vous avez refusé la prolongation : vous quittez ${u.name}.`:fc?`Votre contrat avec ${u.name} est arrivé à son terme et le propriétaire ne le renouvelle pas.`:`Le propriétaire de ${u.name} a perdu confiance.`} ${offers.length?`${offers.length} club${offers.length>1?'s vous proposent':' vous propose'} un poste : choisissez votre prochain défi ou terminez votre carrière.`:'Aucun club ne vous propose de poste pour l’instant : votre carrière s’arrête ici.'}`;
  if(m&&!fc)m.body=txt;else newsAdd(fc==='refus'?'Vous quittez le club':fc?'Contrat non renouvelé':'Vous êtes licencié',txt);
  save()}
function prendrePoste(tid){const old=U(),t=S.teams[tid];if(!S.chomage||!S.chomage.offers.includes(tid)||!t)return;
  t.staff=old.staff;delete old.staff;for(const id of [t.staff.coach,t.staff.assistant,t.staff.analyst,t.staff.psy,...t.staff.scouts])if(id&&S.staff[id])S.staff[id].team=t.id;
  t.tac=t.tac||{tempo:1,press:1,boost:1,style:'mix',demo:1,kick:'std'};
  S.user=tid;S.budget=t.budget;S.board={conf:55,c0:55,obj:objFor(t)};S.chomage=null;S.fired=false;S.sb={open:99,maj:false,wq:false,mwin:false,wwin:false};S.contrat={dur:2,sal:salMgr(t.rep),s:S.season};
  for(const id of t.roster)S.know[id]=100;fixStarters(t);fillAI(old);
  newsAdd(`Bienvenue chez ${t.name}`,`Nouveau départ ! Le propriétaire vous confie l’équipe. Objectif de la saison : « ${S.board.obj.text} ». Le budget est de ${eur(S.budget)}. Contrat de 2 saisons à ${keur(S.contrat.sal*1000)} par mois. Votre staff vous a suivi.`);
  UI.tab='home';save();render();toast(`Vous êtes le nouveau manager de ${t.name}.`)}
function finCarriere(){if(!S.chomage)return;S.chomage.fin=true;save();render()}
