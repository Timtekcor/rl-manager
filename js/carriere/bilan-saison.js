/* RL Manager · Bilan de fin de saison (#238) : chiffres relevés par newSeason(). Fenêtre : ecrans/bilan-saison.js.
   Partie « carriere » : voir docs/ORGANISATION.md. Scripts classiques chargés dans l'ordre par index.html. */
function bilanSaisonDebut(ok,bilan){const u=U(),s=S.season;
  const rows=Object.values(S.teams).filter(t=>t.region===u.region).sort((a,b)=>b.pts.ss-a.pts.ss||b.rep-a.rep);
  const h=S.hist.filter(x=>x.s===s),best=h.length?h.slice().sort((a,b)=>a.place-b.place)[0]:null;
  const js=u.roster.map(pl).filter(p=>p&&p.ss&&p.ss.gp).map(p=>({id:p.id,n:p.name,g:p.ss.g,as:p.ss.as,sv:p.ss.sv,mvp:p.ss.mvp||0,gp:p.ss.gp})).sort((a,b)=>(b.g+b.as)-(a.g+a.as)||b.sv-a.sv).slice(0,3);
  const fh=S.fin.hist.filter(x=>x.s===s);
  return {s,rang:rows.indexOf(u)+1,n:rows.length,pts:u.pts.ss,obj:S.board.obj.text,ok,d:bilan.d,proche:!!bilan.proche,plus:!!bilan.plus,c0:Math.round(S.board.conf),
    best,nT:h.length,troph:S.troph.filter(t=>t.endsWith('saison '+s)),js,b0:fh.length?fh[0].b:Math.round(S.budget),rep0:u.rep,fin:S.finS||{}}}
function bilanSaisonFin(B){const u=U();Object.assign(B,{c1:Math.round(S.board.conf),rep1:u.rep,b1:Math.round(S.budget),vire:!!S.fired});S.finS={};S.bilanS=B}
