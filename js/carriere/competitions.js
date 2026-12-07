/* RL Manager · Tournois (tableaux, tours, résultats, qualifications) et bilan par format 3c3 / 2c2 / 1c1.
   Partie « carriere » : voir docs/ORGANISATION.md. Scripts classiques chargés dans l'ordre par index.html. */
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
    if(id===S.user){S.budget+=pr;finLog(`Gains ${name}`,pr);primesGains(pr);if(S.sb){let g=0;for(const r of br.rounds)for(const m of r)if(m.w&&(m.a===id||m.b===id))g+=m.a===id?m.wa:m.wb;S.sb.gw=(S.sb.gw||0)+g}recordUser(type,name,pls[id],br.R)}else t.budget+=pr*.6;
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
