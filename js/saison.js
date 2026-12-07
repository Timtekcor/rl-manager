/* RL Manager · Tournois, semaine, saison, début de partie et sauvegarde.
   Scripts classiques chargés dans l'ordre par index.html (pas de modules : le jeu s'ouvre aussi en double-cliquant index.html). */
/* ---------- tournaments ---------- */
const SEED16=[1,16,8,9,4,13,5,12,2,15,7,10,3,14,6,11],SEED8=[1,8,4,5,2,7,3,6];
function makeBracket(ids,type){const n=ids.length;const sd=n===16?SEED16:SEED8;const r0=[];for(let i=0;i<n;i+=2)r0.push({a:ids[sd[i]-1],b:ids[sd[i+1]-1],w:null,wa:0,wb:0,games:[]});return {rounds:[r0],R:Math.log2(n),type,n:EVFMT[type]||3}}
function boFor(br,ri_){const last=ri_===br.R-1;if(isOpen(br.type))return last?7:5;return ri_>=br.R-2?7:5}
function simRound(br,lan,skipUser){const r=br.rounds.length-1;for(const m of br.rounds[r]){if(m.w)continue;if(skipUser&&(m.a===S.user||m.b===S.user))continue;const res=simSeries(team(m.a),team(m.b),boFor(br,r),{lan,n:br.n||3});m.wa=res.wa;m.wb=res.wb;m.games=res.games;m.w=res.wa>res.wb?m.a:m.b}}
function nextRound(br){const r=br.rounds[br.rounds.length-1];if(r.some(m=>!m.w))return false;if(r.length===1)return 'done';const nr=[];for(let i=0;i<r.length;i+=2)nr.push({a:r[i].w,b:r[i+1].w,w:null,wa:0,wb:0,games:[]});br.rounds.push(nr);return true}
function simAll(br,lan){let k;do{simRound(br,lan,false);k=nextRound(br)}while(k===true)}
function places(br){const out={};br.rounds.forEach((r,i)=>{for(const m of r){const lo=m.w===m.a?m.b:m.a;out[lo]=Math.pow(2,br.R-i-1)+1}});const f=br.rounds[br.rounds.length-1][0];out[f.w]=1;return out}
const plIdx=p=>p===1?0:p===2?1:p<=4?2:p<=8?3:4;
const plTxt=p=>p===1?'Vainqueur':p===2?'Finaliste':p<=4?'Demi-finaliste':p<=8?'Quart de finaliste':'Top 16';
function applyResults(br,type,name){const pls=places(br);for(const id in pls){const t=team(id),i=plIdx(pls[id]);t.pts.sp+=PTS[type][i];t.pts.ss+=PTS[type][i];const pr=PRIZE[type][i]*(isOpen(type)&&br.R===3?.6:1);
    if(id===S.user){S.budget+=pr;finLog(`Gains ${name}`,pr);if(S.sb){let g=0;for(const r of br.rounds)for(const m of r)if(m.w&&(m.a===id||m.b===id))g+=m.a===id?m.wa:m.wb;S.sb.gw=(S.sb.gw||0)+g}recordUser(type,name,pls[id],br.R)}else t.budget+=pr*.6;
    if(pls[id]===1){t.rep=clamp(t.rep+(type in EVFMT?1:type==='open'?2:type==='major'?5:8),1,99);for(const pid of t.starters){pl(pid).car.t++}}}
  return pls}
function recordUser(type,name,place,R){S.hist.unshift({s:S.season,name,place});const sb=S.sb;if(type==='open')sb.open=Math.min(sb.open,place);if(type==='major'){sb.maj=true;sb.majP=Math.min(sb.majP||99,place);if(place===1)sb.mwin=true}if(type==='worlds'){sb.wq=true;if(place===1)sb.wwin=true}
  objVerifier();
  if(place===1){S.troph.push(`${name} · saison ${S.season}`);S.board.conf=clamp(S.board.conf+(type in EVFMT?3:type==='open'?8:20),0,100)}
  else if(place<=4)S.board.conf=clamp(S.board.conf+3,0,100)}
function qualified(type){const key=type==='major'?'sp':'ss';const out=[];for(const r in QUOTA){const ts=Object.values(S.teams).filter(t=>t.region===r).sort((a,b)=>b.pts[key]-a.pts[key]||b.rep-a.rep);out.push(...ts.slice(0,QUOTA[r]))}return out.sort((a,b)=>b.pts[key]*REG[b.region].str-a.pts[key]*REG[a.region].str).map(t=>t.id)}
function startEvent(info){
  ensureRoster();
  const type=info.ev,name=type in EVFMT?info.l:type==='open'?`Open ${info.n}`:type==='major'?`Major ${info.n}`:'Mondial',lan=!isOpen(type);
  if(isOpen(type)){
    for(const r in REG){const ids=Object.values(S.teams).filter(t=>t.region===r).sort((a,b)=>b.pts.sp-a.pts.sp||b.rep-a.rep).map(t=>t.id);const pris=ids.slice(0,ids.length>=16?16:8);if(r===U().region&&!pris.includes(S.user))pris[pris.length-1]=S.user;  // le club du joueur est toujours invité (régions à 12 équipes)
      const br=makeBracket(pris,type);
      if(r===U().region){S.event={type,name,lan,br,done:false,n:br.n}}else{simAll(br,lan);applyResults(br,type,name)}}
    if(!S.event.br.rounds[0].some(m=>m.a===S.user||m.b===S.user)){simAll(S.event.br,lan);finishEvent(true)}
  }else{
    const q=qualified(type);const br=makeBracket(q,type);S.event={type,name,lan,br,done:false};
    if(!q.includes(S.user)){simAll(br,lan);finishEvent(true);newsMonde(`Pas de ${name} cette fois`,`${U().name} n’est pas qualifiée pour le ${name}. Vous pouvez suivre les résultats dans l’onglet Compétition.`)}
    else newsAdd(`Qualifiés pour le ${name} !`,`${U().name} fait partie des 16 meilleures équipes du monde pour ce ${name}. La pression d’une LAN pèse sur le sang-froid de vos joueurs.`);
  }
  bilanDebut();
}
function finishEvent(silent){
  const e=S.event;const pls=applyResults(e.br,e.type,e.name);const f=e.br.rounds[e.br.rounds.length-1][0];const wt=team(f.w);
  const up=pls[S.user];
  if(!silent||up)newsAdd(`${e.name} : ${wt.name} s’impose`,`${wt.name} bat ${team(f.w===f.a?f.b:f.a).name} ${Math.max(f.wa,f.wb)}-${Math.min(f.wa,f.wb)} en finale.`+(up?` ${U().name} termine ${plTxt(up).toLowerCase()} et gagne ${eur(PRIZE[e.type][plIdx(up)]*(isOpen(e.type)&&e.br.R===3?.6:1))}.`:''));
  if(e.type==='major')for(const t of Object.values(S.teams))t.pts.sp=0;
  bilanFin(e);
  S.lastEvent={name:e.name,br:e.br,type:e.type};S.event=null;
}

/* ---------- bilan par format : 3c3, 2c2, 1c1 (ticket #128) ----------
   Au début d'un tournoi joué, on note les stats de saison (p.ss) de l'effectif ; à la fin, la différence
   donne les stats du tournoi, cumulées par format dans S.bilan[n] avec les séries et manches gagnées.
   Tournois, titres et meilleure place viennent de S.hist (marche aussi sur une ancienne sauvegarde). */
const fmtNom=n=>n===2?'2c2':n===1?'1c1':'3c3';
function bilanDebut(){const e=S.event;if(e&&!e.ss0)e.ss0=Object.fromEntries(U().roster.map(id=>[id,Object.assign({},pl(id).ss)]))}
function bilanFin(e){if(!e.ss0)return;const n=e.n||EVFMT[e.type]||3;const B=S.bilan||(S.bilan={});const b=B[n]||(B[n]={w:0,l:0,gw:0,gl:0,j:{}});
  for(const r of e.br.rounds)for(const m of r){if(!m.w||(m.a!==S.user&&m.b!==S.user))continue;const uA=m.a===S.user;if(m.w===S.user)b.w++;else b.l++;b.gw+=uA?m.wa:m.wb;b.gl+=uA?m.wb:m.wa}
  for(const [id,s0] of Object.entries(e.ss0)){const p=S.players[id];if(!p||!p.ss)continue;const d={gp:p.ss.gp-s0.gp,g:p.ss.g-s0.g,as:p.ss.as-s0.as,sv:p.ss.sv-s0.sv,mvp:(p.ss.mvp||0)-(s0.mvp||0)};if(d.gp<=0)continue;
    const j=b.j[id]||(b.j[id]={nm:p.name,gp:0,g:0,as:0,sv:0,mvp:0});j.nm=p.name;for(const k in d)j[k]+=d[k]}}
function bilanFormats(){return [3,2,1].map(n=>{const re=n===2?/2c2/:n===1?/1c1/:/^(?!.*(2c2|1c1))/;const h=S.hist.filter(x=>re.test(x.name));const b=(S.bilan||{})[n]||null;
  const js=b?Object.entries(b.j).map(([id,j])=>Object.assign({id,pts:j.g+j.as},j)).sort((a,c)=>c.pts-a.pts||c.g-a.g):[];
  return {n,nom:fmtNom(n),t:h.length,tit:h.filter(x=>x.place===1).length,best:h.length?Math.min(...h.map(x=>x.place)):0,b,top:js[0]||null}})}
function userMatch(){const e=S.event;if(!e)return null;const r=e.br.rounds[e.br.rounds.length-1];return r.find(m=>!m.w&&(m.a===S.user||m.b===S.user))||null}
function progressEvent(){const e=S.event;simRound(e.br,e.lan,true);if(userMatch())return;const k=nextRound(e.br);if(k==='done'){finishEvent(false);return}
  if(!userMatch()){progressEvent()}}

/* ---------- week simulation ---------- */
function finLog(label,amt){S.fin.log.unshift({s:S.season,w:S.week,label,amt});if(S.fin.log.length>60)S.fin.log.length=60;const F=S.finS||(S.finS={}),k=finCat(label);F[k]=(F[k]||0)+Math.round(amt)}
/* catégories des recettes et dépenses de la saison, pour le bilan (#238) */
const finCat=l=>/^Gains /.test(l)?'Gains de tournoi':/^Gain de match/.test(l)?'Gains de match':/^Vente/.test(l)?'Ventes de joueurs':/^Transfert/.test(l)?'Recrutement':/^(Indemnité|Départ)/.test(l)?'Indemnités':/^Amélioration/.test(l)?'Améliorations':/^(Boutique|Concession)/.test(l)?'Boutique et concession':/niveau \d/.test(l)?'Installations (travaux)':l
/* Progression (ticket #73) : entraînement des joueurs IA ralenti de moitié (3 → 1,5) et baisse des mécaniques dès 24 ans (avant 25). */
const IA_ENT=1.5,VIEUX=24;
function weekly(){
  const u=U(),info=wk(S.week);
  const assist=skillOf('assistant'),analyst=skillOf('analyst'),coach=skillOf('coach'),psy=skillOf('psy');
  const plan=S.plan;const cnt={};plan.forEach(d=>cnt[d]=(cnt[d]||0)+1);
  for(const p of Object.values(S.players)){
    const mine=p.team===S.user;
    const ageF=p.age<=18?1.5:p.age<=21?1.15:p.age<=24?.75:.35;
    const gap=p.pot-meanA(p);const gapF=clamp(gap/3,-.25,1.3);const proF=.6+p.a.pro/20*.8;
    if(mine){
      const foc=S.focus[p.id];
      for(const [k,,g] of ATTR){let rate=0;for(const d of plan)rate+=ACT[d][g];const sf=g==='m'?.7+assist/20*.6:g==='j'?.7+(coach+analyst)/40*.6:.8+psy/20*.4;const ff=foc===k?2.2:foc===g?1.5:1;
        p.a[k]=clamp(p.a[k]+.02*rate*ageF*gapF*proF*sf*ff*(1+instNiv('ent')*.08)*(.6+rnd()*.8),1,20)}
      let f=plan.reduce((s,d)=>s+ACT[d].f,0)*(1.25-p.a.end/20*.5)*(1.1-psy/20*.3);if(info.ev)f+=6;
      p.fat=clamp(p.fat+f*.4-6,0,100);
      p.mor=clamp(p.mor+(62-p.mor)*.12+(p.fat>75?-4:0)+(cnt.repos||0)*.6+(cnt.stream||0)*.4+psy/20*1.5+(u.starters.includes(p.id)?0:(p.amb>13?-1.5:0)),5,100);
      if(p.fat>88&&rnd()<.3){p.mor=clamp(p.mor-10,5,100);newsAdd(`${p.name} frôle le burn-out`,`Fatigue à ${Math.round(p.fat)} %. Prévoyez des jours de repos ou baissez l’intensité, sinon ses performances vont chuter.`)}
    }else if(p.team){const t=S.teams[p.team];for(const k of AK)p.a[k]=clamp(p.a[k]+.02*IA_ENT*ageF*gapF*proF*(.7+t.staffQ/20*.6)*(.6+rnd()*.8),1,20);p.fat=clamp(p.fat+(info.ev?4:0)-3+gauss(),0,60);p.mor=clamp(p.mor+(62-p.mor)*.15,5,100)}
    else{for(const k of AK)p.a[k]=clamp(p.a[k]+.02*2*ageF*gapF*proF*(.6+rnd()*.8),1,20);p.fat=clamp(p.fat-5,0,100)}
  }
  const sc=cnt.scrim||0;const ids=u.roster;for(const a of ids)for(const b of ids)if(a<b){const add=sc*2.2*(.7+coach/20*.6)*(u.starters.includes(a)&&u.starters.includes(b)?1:.6);const c=clamp((pl(a).chem[b]??15)+add,0,100);pl(a).chem[b]=c;pl(b).chem[a]=c}
  for(const t of Object.values(S.teams))if(t.id!==S.user)for(const a of t.starters)for(const b of t.starters)if(a!==b)pl(a).chem[b]=clamp((pl(a).chem[b]??15)+1.2,0,100);
  // finances
  const wages=Math.round(u.roster.reduce((s,id)=>s+pl(id).ct.sal,0)/4.33);const sw=Math.round(staffList().reduce((s,x)=>s+x.sal,0)/4.33);/* argent en euros entiers */const spons=SPONS(u.rep);const stream=Math.round((cnt.stream||0)*u.roster.reduce((s,id)=>s+pl(id).pop*7,0)*(1+instNiv('str')*.15)),merch=instNiv('str')*250,entr=instEntretien();
  const fr=FRAIS(u.rep),aide=AIDE(u.rep);S.budget+=spons+aide+stream+merch-wages-sw-fr-entr;if(aide)finLog('Aide de la ligue',aide);if(merch)finLog('Produits dérivés',merch);if(entr)finLog('Entretien des installations',-entr);finLog('Sponsors',spons);finLog('Frais du club',-fr);if(stream)finLog('Streams des joueurs',stream);finLog('Salaires joueurs',-wages);finLog('Salaires staff',-sw);
  S.fin.hist.push({s:S.season,w:S.week,b:Math.round(S.budget)});if(S.fin.hist.length>63)S.fin.hist.shift();
  if(S.budget<0){S.board.conf=clamp(S.board.conf-4,0,100);if(S.week%3===0)newsAdd('Trésorerie dans le rouge','Le propriétaire s’inquiète du solde négatif. Réduisez la masse salariale ou vendez un joueur.')}
  // scouting
  const j=scoutJudge();for(const pid of S.watch){if(!S.players[pid])continue;S.know[pid]=clamp((S.know[pid]||0)+8+j*.9+instNiv('ana')*3,0,100)}
  for(const sid of u.staff.scouts){const s=S.staff[sid];if(!s.reg)continue;const pool=Object.values(S.players).filter(p=>p.region===s.reg&&p.team!==S.user&&(S.know[p.id]||0)<70);for(let i=0;i<5&&pool.length;i++){const p=pool.splice(Math.floor(rnd()*pool.length),1)[0];S.know[p.id]=clamp((S.know[p.id]||0)+12+s.judge,0,100)}}
  if(S.week===14){const ex=u.roster.map(pl).filter(p=>p.ct.end<=S.season);if(ex.length)newsAdd('Contrats en fin de saison',`${ex.map(p=>p.name).join(', ')} ${ex.length>1?'arrivent':'arrive'} en fin de contrat à la fin de la saison. Prolongez depuis la fiche du joueur.`)}
  if(info.merc)aiMarket();
  if(S.week%2===0&&rnd()<.35)randomEvent();
}
function staffList(){const s=U().staff;return [s.coach,s.assistant,s.analyst,s.psy,...s.scouts].filter(Boolean).map(id=>S.staff[id])}
function randomEvent(){const u=U();const p=pl(pick(u.roster));const r=rnd();
  if(r<.3){p.mor=clamp(p.mor+8,5,100);newsAdd(`${p.name} cartonne en ranked`,`${p.name} a atteint le top 10 du classement de sa région cette semaine. Moral en hausse.`)}
  else if(r<.55){const q=pl(pick(u.roster.filter(x=>x!==p.id)));if(q){p.chem[q.id]=clamp((p.chem[q.id]??15)-8,0,100);q.chem[p.id]=p.chem[q.id];newsAdd(`Tensions entre ${p.name} et ${q.name}`,`Un désaccord sur les rotations a dégénéré en vocal. Leur entente baisse un peu ; des scrims et un bon psychologue aideront.`)}}
  else if(r<.75){p.pop=clamp(p.pop+6,0,100);newsAdd(`Le stream de ${p.name} explose`,`Un clip de ${p.name} tourne sur les réseaux. Sa popularité monte, et les revenus de stream avec.`)}
  else{newsAdd('Rumeurs du marché',`Des organisations suivent de près ${p.name}. Attendez-vous à des offres pendant le prochain mercato.`)}}
/* Mercato des clubs IA (ticket #250) : un club peut signer un agent libre si un an de son salaire tient dans 60 % de son budget.
   Avant (20 mois de salaire < budget), les petits clubs (budget ~50 k€) ne pouvaient signer personne : ils gardaient un 57
   pendant que des 70 restaient sans club, et l'écart avec le haut du classement se creusait chaque saison. */
const aiPeut=(t,p)=>ask(p)*12<t.budget*.6;
function aiMarket(){
  const fas=()=>Object.values(S.players).filter(p=>!p.team);
  for(const t of Object.values(S.teams)){if(t.id===S.user)continue;
    const fa=fas().filter(p=>p.region===t.region&&aiPeut(t,p));
    if(t.roster.length<3){const best=fa.sort((a,b)=>ovr(b)-ovr(a))[0];if(best)sign(best,t,ask(best),S.season+ri(0,1));continue}
    if(rnd()<.3){const weak=t.roster.map(pl).sort((a,b)=>ovr(a)-ovr(b))[0];const best=fa.sort((a,b)=>ovr(b)-ovr(a))[0];if(best&&ovr(best)>ovr(weak)+4){release(weak);sign(best,t,ask(best),S.season+ri(0,1));if(ovr(best)>=74)newsMonde(`${t.name} recrute ${best.name}`,`${best.name} (${best.age} ans) remplace ${weak.name}.`)}}
    if(rnd()<.08){const src=Object.values(S.teams).filter(o=>o.id!==t.id&&o.id!==S.user&&o.region===t.region&&o.rep<t.rep);const o=pick(src);if(o){const star=o.roster.map(pl).sort((a,b)=>ovr(b)-ovr(a))[0];const weak=t.roster.map(pl).sort((a,b)=>ovr(a)-ovr(b))[0];const fee=value(star);if(star&&ovr(star)>ovr(weak)+5&&t.budget>fee){t.budget-=fee;o.budget+=fee;release(weak);sign(star,t,ask(star),S.season+ri(1,2));newsMonde(`Transfert : ${star.name} rejoint ${t.name}`,`${o.name} cède son joueur pour ${eur(fee)}.`)}}}
    fillAI(t);
  }
  const u=U();if(rnd()<.45&&u.roster.length){const p=u.roster.map(pl).sort((a,b)=>value(b)-value(a))[0];const buyers=Object.values(S.teams).filter(t=>t.id!==S.user&&t.rep>u.rep&&t.budget>value(p));if(buyers.length&&ovr(p)>teamOvr(pick(buyers))-6){const b=pick(buyers);const fee=Math.round(value(p)*(.9+rnd()*.5)/1000)*1000;newsAdd(`Offre de ${b.name} pour ${p.name}`,`${b.name} propose ${eur(fee)} pour ${p.name}. Le joueur serait tenté par ce projet.`,{type:'offer',pid:p.id,from:b.id,fee})}}
}
function newSeason(){
  const u=U(),sb=S.sb,o=S.board.obj;
  const ok=objAtteint(o,sb),bilan=objBilan(o,sb);
  const B=bilanSaisonDebut(ok,bilan);  // bilan de fin de saison (#238), relevé avant la remise à zéro
  S.board.conf=clamp(S.board.conf+bilan.d,0,100);
  newsAdd(ok?'Objectif de saison atteint':'Objectif de saison manqué',ok?`Le propriétaire est satisfait : « ${o.text} » est rempli${bilan.plus?', et même dépassé':''}. Confiance +${bilan.d}.`:bilan.proche?`« ${o.text} » n’est pas atteint, mais vous n’êtes pas passé loin. Confiance ${bilan.d}.`:`« ${o.text} » n’est pas atteint, et de loin. Confiance ${bilan.d}.`);
  if(S.board.conf<15&&!S.fired){S.fired=true;newsAdd('Vous êtes licencié','Le propriétaire a perdu confiance. Vous pouvez recommencer une carrière ou continuer en mode libre.')}
  contratFinSaison(ok);
  /* Réputation (#230) : visée selon le classement de la saison DANS la région (points, puis niveau réel), pondérée par la force
     de la région. Avant, le rang mondial des points faisait baisser un club d'Europe qui progressait. */
  for(const r in REG){const ts=Object.values(S.teams).filter(t=>t.region===r).sort((a,b)=>b.pts.ss-a.pts.ss||teamOvr(b)-teamOvr(a));
    ts.forEach((t,i)=>{const tgt=15+85*REG[r].str*(1-i/ts.length);t.rep=Math.round(clamp(t.rep*.75+tgt*.25,3,99));t.pts={sp:0,ss:0};if(t.id!==S.user)t.budget=budgetFor(t.rep)})}
  bilanSaisonFin(B);
  S.season++;S.year++;S.week=0;
  for(const p of Object.values(S.players)){p.age++;
    if(p.age>=VIEUX)for(const [k,,g] of ATTR){if(g==='m')p.a[k]=clamp(p.a[k]-rnd()*.5*(p.age-VIEUX+1)*.45,1,20);if((k==='lec'||k==='rot')&&p.age<=28)p.a[k]=clamp(p.a[k]+rnd()*.4,1,20)}
    p.ss={gp:0,g:0,as:0,sv:0,sh:0,mvp:0};p.fat=clamp(p.fat-30,0,100);p.mor=clamp(p.mor+(65-p.mor)*.5,5,100);
    const ret=(p.age>=28&&rnd()<.22*(p.age-27))||(ovr(p)<40&&p.age>22&&rnd()<.35);
    if(ret){if(p.team===S.user)newsAdd(`${p.name} prend sa retraite`,`À ${p.age} ans, ${p.name} arrête la compétition pour se consacrer au stream.`);release(p);delete S.players[p.id];delete S.know[p.id];continue}
    if(p.ct&&p.ct.end<S.season){if(p.team===S.user){newsAdd(`${p.name} quitte le club`,`Son contrat est arrivé à échéance. ${p.name} est désormais agent libre.`);release(p)}else if(rnd()<.75&&ovr(p)>45)p.ct={sal:ask(p),end:S.season+ri(0,1)};else release(p)}
    p.pop=popOf(p);
  }
  S.watch=S.watch.filter(id=>S.players[id]);
  for(const r in REG)for(let i=0;i<Math.round(REG[r].teams*.9);i++){const p=genPlayer(r,rnd()*.75+.1,ri(15,17));p.pop=popOf(p)}
  for(const t of Object.values(S.teams))if(t.id!==S.user)fillAI(t);
  {const fa=Object.values(S.players).filter(p=>!p.team&&!S.watch.includes(p.id)).sort((a,b)=>(a.age>22)-(b.age>22)||ovr(b)-ovr(a));for(const p of fa.slice(230)){delete S.players[p.id];delete S.know[p.id]}}
  ensureRoster();fixStarters(u);S.sb={open:99,maj:false,wq:false,mwin:false,wwin:false};S.board.obj=objFor(u);S.board.c0=S.board.conf;
  newsAdd(`Saison ${S.season} : nouvel objectif`,`Le propriétaire attend : « ${S.board.obj.text} ». Le mercato d’intersaison est ouvert pendant deux semaines.`);
}
function fillAI(t){while(t.roster.length<3){let b=Object.values(S.players).filter(x=>!x.team&&x.region===t.region).sort((x,y)=>ovr(y)-ovr(x))[0];if(!b){b=genPlayer(t.region,.35+rnd()*.3,ri(17,21));b.pop=popOf(b)}sign(b,t,ask(b),S.season+1)}}
function ensureRoster(){const u=U();while(u.roster.length<3){const p=genPlayer(u.region,.3+rnd()*.25+instNiv('aca')*.04,ri(16,18));p.pop=popOf(p);sign(p,u,Math.max(600,ask(p)),S.season+1);S.know[p.id]=100;newsAdd(`L’académie promeut ${p.name}`,`Il manquait des joueurs pour aligner un trio : ${p.name} (${p.age} ans) monte de l’académie avec un petit contrat.`)}fixStarters(u)}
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
function advance(){
  if(S.event){UI.tab='comp';render();toast('Terminez d’abord le tournoi en cours.');return}
  weekly();S.week++;
  if(S.week>20)newSeason();
  if(S.fired&&!S.chomage)licencie();
  else if(!S.fired){if(S.week===MI_SAISON)bilanProprio();contratAuto()}
  const info=wk(S.week);if(info.ev)startEvent(info);
  save();if(S.event)UI.tab='comp';render();
}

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

/* ---------- game start ---------- */
function startCareer(tid,opts){
  S.user=tid;S.man=opts.man||'Manager';const t=U();
  if(opts.name){t.name=opts.name;t.short=(opts.short||opts.name).replace(/[^A-Za-z0-9]/g,'').slice(0,3).toUpperCase()||'RLM'}
  t.staff={coach:null,assistant:null,analyst:null,psy:null,scouts:[]};
  const c=genStaff('coach',ri(8,10));c.team=t.id;t.staff.coach=c.id;
  const sc=genStaff('scout',ri(7,9));sc.team=t.id;sc.reg=t.region;t.staff.scouts=[sc.id];
  t.tac={tempo:1,press:1,boost:1,style:'mix',demo:1,kick:'std'};
  for(const id of t.roster){S.know[id]=100;for(const o of t.roster)if(o!==id)pl(id).chem[o]=clamp((pl(id).chem[o]??40)-5,0,100)}
  S.budget=t.budget;S.board={conf:clamp(opts.conf??60,15,70),obj:objFor(t)};S.board.c0=S.board.conf;S.contrat=opts.contrat||{dur:t.rep<30?1:2,sal:salMgr(t.rep),s:S.season};S.sb={open:99,maj:false,wq:false,mwin:false,wwin:false};
  newsAdd(`Bienvenue chez ${t.name}`,`${S.contrat?`Contrat signé : ${S.contrat.dur} saison${S.contrat.dur>1?'s':''}, ${String(S.contrat.sal).replace('.',',')} k€ par mois. `:''}Le propriétaire vous confie l’équipe. Objectif de la saison : « ${S.board.obj.text} ». Le budget est de ${eur(S.budget)}. Le premier Open commence dans deux semaines : profitez de l’intersaison pour recruter et régler l’entraînement.`);
  newsAdd('Conseil de votre entraîneur',`Un trio gagne grâce à sa synergie. Les scrims la font monter, chaque changement de joueur la fait baisser. Vérifiez aussi la fatigue : un joueur épuisé perd en constance.`);
  S.guide={done:{}};S.tuto={e:0,fini:false,vus:{}};
  UI.tab='home';save();render();
}

/* ---------- save ---------- */
/* Sauvegarde sûre (#210) : une copie de secours garde la semaine précédente, un échec (stockage plein) est signalé
   au joueur au lieu d'être avalé, et une sauvegarde abîmée se récupère depuis la copie de secours. */
const KEY_SECOURS=KEY+'-secours';
let SAVE_SEM=null,SAVE_ALERTE=0;
const saveOk=o=>!!(o&&o.v===1&&o.user&&o.teams&&o.players&&o.teams[o.user]);
function saveEcrire(k,txt){try{localStorage.setItem(k,txt);return true}catch(e){return false}}
function save(){if(!S)return false;S.seed=seed;let txt;try{txt=JSON.stringify(S)}catch(e){return false}
  const sem=S.season+'-'+S.week;let prev=null;
  if(sem!==SAVE_SEM){try{prev=localStorage.getItem(KEY)}catch(e){}}
  let ok=saveEcrire(KEY,txt);
  if(!ok){try{localStorage.removeItem(KEY_SECOURS)}catch(e){}ok=saveEcrire(KEY,txt)}  // stockage plein : la copie de secours laisse sa place
  if(!ok){if(Date.now()-SAVE_ALERTE>120000){SAVE_ALERTE=Date.now();toast('Sauvegarde impossible : le stockage du navigateur est plein. Téléchargez votre partie (Club › Sauvegarde) pour ne rien perdre.')}return false}
  if(prev&&sem!==SAVE_SEM){let bon=false;try{const o=JSON.parse(prev);bon=saveOk(o)&&(o.season+'-'+o.week)!==sem}catch(e){}if(bon)saveEcrire(KEY_SECOURS,prev)}
  SAVE_SEM=sem;return true}
function lireSauvegarde(k){try{const s=localStorage.getItem(k);if(!s)return null;const o=JSON.parse(s);if(!saveOk(o))return null;const S0=S,s0=seed;S=o;seed=o.seed||seed;try{realify()}catch(e){S=S0;seed=s0;return null}return o}catch(e){return null}}
function load(){if(lireSauvegarde(KEY)){SAVE_SEM=S.season+'-'+S.week;return true}
  let brut=null;try{brut=localStorage.getItem(KEY)}catch(e){}
  if(lireSauvegarde(KEY_SECOURS)){SAVE_SEM=S.season+'-'+S.week;if(brut)setTimeout(()=>toast('La sauvegarde était abîmée : la copie de secours (semaine précédente) a été chargée.'),600);return true}
  return false}
function secoursInfo(){try{const s=localStorage.getItem(KEY_SECOURS);if(!s)return null;const o=JSON.parse(s);return saveOk(o)?{season:o.season,week:o.week,club:(o.teams[o.user]||{}).name||''}:null}catch(e){return null}}
function restaurerSecours(){const cur=S,sd=seed;if(!lireSauvegarde(KEY_SECOURS)){S=cur;seed=sd;toast('Pas de copie de secours utilisable.');return}
  SAVE_SEM=S.season+'-'+S.week;saveEcrire(KEY,JSON.stringify(S));UI.tab='home';UI.menu=null;render();toast(`Copie de secours chargée : saison ${S.season}, semaine ${S.week}.`)}
/* charge une partie depuis un code ou un fichier de sauvegarde (#77) */
function chargerPartie(txt){const S0=S,s0=seed;try{const o=JSON.parse(txt);if(!saveOk(o))throw 0;S=o;seed=o.seed||seed;realify();SAVE_SEM=null;save();UI.tab='home';UI.menu=null;render();toast('Partie chargée.');return true}catch(_){S=S0;seed=s0;toast('Sauvegarde invalide : ce fichier ou ce code ne vient pas de RL Manager.');return false}}
window.claude?.hot?.snapshot?.(()=>S?(S.seed=seed,S):null);

