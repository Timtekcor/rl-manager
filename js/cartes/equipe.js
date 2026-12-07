/* RL Manager · Mode Cartes : équipe, collectif et chimie.
   Partie « cartes » : voir docs/ORGANISATION.md. Scripts classiques chargés dans l'ordre par index.html. */
/* ---------- équipe et collectif ---------- */
function cEqP(){return CS.eq.p.map(u=>u&&cU(u)).filter(Boolean)}
function cEqS(r){const u=CS.eq.s[r];return u?cU(u):null}
/* ---------- chimie : de 0 à 3 points par titulaire (total sur 9), comme dans les modes à cartes des jeux de foot ----------
   Les 3 places ont un poste ; un joueur hors de son poste n'a aucune chimie. Liens : chaque coéquipier du même club +1,
   chaque coéquipier du même pays +1, les trois de la même région +1, entraîneur du même pays +1. Les Légendes ont toujours 3. */
const CPOS=[{id:'sou',n:'Soutien',r:['PM','EL','PO']},{id:'att',n:'Attaque',r:['FI','EL','PO']},{id:'def',n:'Défense',r:['AN','PO']}];
const cPoste=(p,i)=>!!p&&CPOS[i].r.includes(p.role);
function cChimie(ps,cn){return [0,1,2].map(i=>{const p=ps[i];if(!p)return {v:0,w:[],ok:false};
  if(p.tier==='legende')return {v:3,w:['Légende : toujours au maximum'],ok:true};
  if(!cPoste(p,i))return {v:0,w:[`hors poste : ${ROLES[p.role].n} en ${CPOS[i].n.toLowerCase()}`],ok:false};
  const o=ps.filter((q,j)=>q&&j!==i),w=[];let v=0;
  const cl=o.filter(q=>p.club&&q.club===p.club).length;if(cl){v+=cl;w.push(cl>1?'même club que ses 2 coéquipiers':'même club qu’un coéquipier')}
  const na=o.filter(q=>p.nat&&p.nat!=='—'&&q.nat===p.nat).length;if(na){v+=na;w.push(na>1?'même pays que ses 2 coéquipiers':'même pays qu’un coéquipier')}
  if(o.length===2&&o.every(q=>q.reg===p.reg)){v++;w.push('les trois de la même région')}
  if(cn&&cn===p.nat){v++;w.push('entraîneur du même pays')}
  return {v:Math.min(3,v),w,ok:true}})}
const cChTot=ch=>ch.reduce((s,x)=>s+x.v,0);
const cDia=v=>`<span class="kx-dia" aria-label="Chimie ${v} sur 3">${[0,1,2].map(i=>`<i class="${i<v?'on':''}"></i>`).join('')}</span>`;
/* meilleur ordre des 3 joueurs (postes) pour la chimie, à note égale */
const CPERM=[[0,1,2],[0,2,1],[1,0,2],[1,2,0],[2,0,1],[2,1,0]];
function cPlace(ps,cn){if(ps.length!==3)return ps;let best=ps,bs=-1;for(const o of CPERM){const q=o.map(i=>ps[i]),t=cChTot(cChimie(q,cn));if(t>bs){bs=t;best=q}}return best}
function cLiens(ps){const out=[];for(let i=0;i<ps.length;i++)for(let j=i+1;j<ps.length;j++){const a=ps[i],b=ps[j],l=[];let s=0;
  if(a.club&&a.club===b.club){s+=50;l.push('même club')}if(a.nat&&a.nat!=='—'&&a.nat===b.nat){s+=25;l.push('même pays')}if(a.reg===b.reg){s+=12;l.push('même région')}out.push({a,b,s:Math.min(70,s),l})}return out}
function cColl(ps,asst){if(ps.length<3)return {v:0,li:[],d:0};const li=cLiens(ps),d=new Set(ps.map(p=>p.role)).size;
  return {v:Math.round(clamp(avg(li.map(x=>x.s))+(d===3?18:d===2?8:0)+(asst||4)*.6,0,100)),li,d}}
/* sélection automatique : les 3 meilleurs joueurs (en privilégiant le collectif à note égale) et le meilleur staff de chaque rôle */
function cAuto(seul){const P=CS.col.filter(c=>c.t==='p').sort((a,b)=>cNote(b)-cNote(a));
  for(const r of CRK)if(!seul||!CS.eq.s[r]||!cU(CS.eq.s[r])){const s=CS.col.filter(c=>c.t==='s'&&cS(c).role===r).sort((a,b)=>cNote(b)-cNote(a))[0];CS.eq.s[r]=s?s.u:null}
  if(!seul||CS.eq.p.some(x=>!x||!cU(x))){const cn=cCoachNat(),top=P.slice(0,10);let best=null,bs=-1;
    for(let i=0;i<top.length;i++)for(let j=i+1;j<top.length;j++)for(let k=j+1;k<top.length;k++)for(const o of CPERM){const t=o.map(x=>[top[i],top[j],top[k]][x]),ps=t.map(cP),ch=cChimie(ps,cn),sc=ps.reduce((s,p,x)=>s+p.o-(cPoste(p,x)||p.tier==="legende"?0:4),0)+cChTot(ch)*1.2;if(sc>bs){bs=sc;best=t}}
    if(best)CS.eq.p=best.map(c=>c.u);else CS.eq.p=[0,1,2].map(i=>P[i]?P[i].u:null)}}
function cCoachNat(){const c=cEqS('coach');return c?cS(c).nat:null}
function cEquipe(){const ps=cEqP().map(cP),sk=r=>{const c=cEqS(r);return c?cS(c).skill:4};const coll=cColl(ps,sk('assistant')),pp=CS.eq.p.map(u=>u&&cU(u)?cP(cU(u)):null),cn=cCoachNat(),ch=cChimie(pp,cn);
  return {ps,pp,ch,chT:cChTot(ch),cn,coll,note:ps.length?Math.round(avg(ps.map(p=>p.o))):0,sk:{coach:sk('coach'),assistant:sk('assistant'),analyst:sk('analyst'),psy:sk('psy')},ok:ps.length===3}}
