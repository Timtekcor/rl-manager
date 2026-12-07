/* RL Manager · Bilan de fin de saison (#238).
   newSeason() relève les chiffres avant la remise à zéro (bilanSaisonDebut / bilanSaisonFin, dans S.bilanS),
   puis renderVue() ouvre ce bilan une fois ; « Commencer la saison » le referme et l'efface. */
function bilanSaisonDebut(ok,bilan){const u=U(),s=S.season;
  const rows=Object.values(S.teams).filter(t=>t.region===u.region).sort((a,b)=>b.pts.ss-a.pts.ss||b.rep-a.rep);
  const h=S.hist.filter(x=>x.s===s),best=h.length?h.slice().sort((a,b)=>a.place-b.place)[0]:null;
  const js=u.roster.map(pl).filter(p=>p&&p.ss&&p.ss.gp).map(p=>({id:p.id,n:p.name,g:p.ss.g,as:p.ss.as,sv:p.ss.sv,mvp:p.ss.mvp||0,gp:p.ss.gp})).sort((a,b)=>(b.g+b.as)-(a.g+a.as)||b.sv-a.sv).slice(0,3);
  const fh=S.fin.hist.filter(x=>x.s===s);
  return {s,rang:rows.indexOf(u)+1,n:rows.length,pts:u.pts.ss,obj:S.board.obj.text,ok,d:bilan.d,proche:!!bilan.proche,plus:!!bilan.plus,c0:Math.round(S.board.conf),
    best,nT:h.length,troph:S.troph.filter(t=>t.endsWith('saison '+s)),js,b0:fh.length?fh[0].b:Math.round(S.budget),rep0:u.rep,fin:S.finS||{}}}
function bilanSaisonFin(B){const u=U();Object.assign(B,{c1:Math.round(S.board.conf),rep1:u.rep,b1:Math.round(S.budget),vire:!!S.fired});S.finS={};S.bilanS=B}
function bilanSaisonModal(){const B=S&&S.bilanS;if(!B||UI.menu||UI.tab==='match'||$('#modal').innerHTML)return;const u=U();
  const sg=v=>(v>0?'+':v<0?'−':'')+Math.abs(v);
  const ent=Object.entries(B.fin),rec=ent.filter(e=>e[1]>0).sort((a,b)=>b[1]-a[1]),dep=ent.filter(e=>e[1]<0).sort((a,b)=>a[1]-b[1]);
  const tot=l=>l.reduce((s,e)=>s+e[1],0);
  const lignes=l=>l.slice(0,5).map(([k,v])=>`<div class="bs-l"><span>${esc(k)}</span><b class="${v<0?'bad':'good'}">${v<0?'−':'+'}${keur(Math.abs(v))}</b></div>`).join('')||'<div class="tiny mute">—</div>';
  const res=B.ok?['good','Objectif atteint'+(B.plus?' et dépassé':'')]:B.proche?['warn','Objectif manqué de peu']:['bad','Objectif manqué'];
  modal(`<div class="bs" role="document"><div class="bs-h" style="--mc:${u.col[0]}">${crest(u,64)}<div><div class="tiny" style="opacity:.85;letter-spacing:.08em">BILAN DE LA SAISON ${B.s}</div><h2>${esc(u.name)}</h2><div class="small" style="opacity:.85">${REG[u.region].n} · ${B.nT} tournoi${B.nT>1?'s':''} joué${B.nT>1?'s':''}</div></div></div>
  <div class="bs-kpis">
    <div class="bs-k"><span>Classement final</span><b class="d">${B.rang}<sup>${B.rang===1?'er':'e'}</sup><small> / ${B.n}</small></b><em>${B.pts} points</em></div>
    <div class="bs-k ${res[0]}"><span>Objectif</span><b>${res[1]}</b><em>« ${esc(B.obj)} »</em></div>
    <div class="bs-k"><span>Confiance du propriétaire</span><b class="d">${B.c0} → ${B.c1}</b><em class="${B.d>=0?'good':'bad'}">${sg(B.d)} sur l’objectif</em></div>
    <div class="bs-k"><span>Réputation</span><b class="d">${B.rep0} → ${B.rep1}</b><em class="${B.rep1>B.rep0?'good':B.rep1<B.rep0?'bad':''}">${B.rep1===B.rep0?'Stable':sg(B.rep1-B.rep0)}</em></div>
  </div>
  <div class="bs-g">
    <section><h3>${ic('comp',16)} Palmarès</h3>${B.troph.length?B.troph.map(t=>`<div class="bs-tr">${ic('star',16)} ${esc(t.replace(/ · saison \d+$/,''))}</div>`).join(''):`<p class="small mute" style="margin:0">Aucun titre cette saison.${B.best?` Meilleur résultat : ${esc(plTxt(B.best.place).toLowerCase())} (${esc(B.best.name)}).`:''}</p>`}</section>
    <section><h3>${ic('squad',16)} Joueurs de la saison</h3>${B.js.length?B.js.map((j,i)=>`<div class="bs-j"><span class="bs-n">${i+1}</span><b>${esc(j.n)}</b><span class="sp"></span><span class="tiny mute">${j.g} b · ${j.as} p · ${j.sv} a${j.mvp?` · ${j.mvp} MVP`:''}</span></div>`).join(''):'<p class="small mute" style="margin:0">Aucun match joué.</p>'}</section>
    <section><h3>${ic('fin',16)} Finances</h3><div class="bs-l"><span>Budget</span><b>${keur(B.b0)} → ${keur(B.b1)}</b></div><div class="bs-fin"><div><div class="tiny mute">Recettes · ${keur(tot(rec))}</div>${lignes(rec)}</div><div><div class="tiny mute">Dépenses · ${keur(Math.abs(tot(dep)))}</div>${lignes(dep)}</div></div></section>
  </div>
  <div class="row bs-pied"><span class="small mute">${B.vire?'Le propriétaire a pris sa décision…':`Nouvel objectif : « ${esc(S.board.obj.text)} »`}</span><span class="sp"></span><button class="go" data-a="bilanOk">${B.vire?'Voir la suite':`Commencer la saison ${B.s+1}`} ${ic('arrow',18)}</button></div></div>`);
  const b=$('#modal [data-a="bilanOk"]');if(b)b.focus({preventScroll:true})}
document.addEventListener('click',e=>{if(e.target.closest('[data-a="bilanOk"]')&&S){delete S.bilanS;save();modal('');render()}});
