/* RL Manager · La semaine et la saison : simulation hebdomadaire, événements, mercato des clubs IA, nouvelle saison, avancer, début de carrière.
   Partie « carriere » : voir docs/ORGANISATION.md. Scripts classiques chargés dans l'ordre par index.html. */
/* ---------- week simulation ---------- */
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
        p.a[k]=clamp(p.a[k]+.02*rate*ageF*gapF*proF*sf*ff*(1+instNiv('ent')*.08+(typeof campProg==='function'?campProg():0)/100)*(.6+rnd()*.8),1,20)}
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
function advance(){
  if(S.event){UI.tab='comp';render();toast('Terminez d’abord le tournoi en cours.');return}
  weekly();S.week++;
  if(S.week>20)newSeason();
  if(S.fired&&!S.chomage)licencie();
  else if(!S.fired){if(S.week===MI_SAISON)bilanProprio();contratAuto()}
  const info=wk(S.week);if(info.ev)startEvent(info);
  save();if(S.event)UI.tab='comp';render();
}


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
