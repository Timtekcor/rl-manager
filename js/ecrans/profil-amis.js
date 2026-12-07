/* RL Manager · Profil du joueur (logo, bilan, records) et liste d’amis.
   Partie « ecrans » : voir docs/ORGANISATION.md. Scripts classiques chargés dans l'ordre par index.html. */
/* ---------- profil joueur (logos maison + stats de carrière, gardés dans le navigateur à part de la partie) ---------- */
const PLOGO=[
 ['Comète','#ff8a1f','#2a1406',A=>`<circle cx="25" cy="15" r="6" fill="${A}"/><path d="M20.5 19.5L8 32M23 21.5l-9 10M18.5 17L10 25.5" stroke="${A}" stroke-width="2.4" stroke-linecap="round" opacity=".75"/>`],
 ['Foudre','#ffc53d','#1d1a0a',A=>`<path d="M23 6L11.5 22.5h7.5L16.5 34 29 17h-7.6z" fill="${A}"/>`],
 ['Couronne','#ffd76a','#251a3d',A=>`<path d="M9.5 27l-1.5-13 6.5 5.5L20 10l5.5 9.5L32 14l-1.5 13z" fill="${A}"/><rect x="9.5" y="28.5" width="21" height="3.4" rx="1.2" fill="${A}"/>`],
 ['Ballon','#2f80ff','#0a1630',A=>`<circle cx="20" cy="20" r="10.5" fill="#fff"/><path d="M20 14.5l5 3.6-1.9 5.9h-6.2L15 18.1z" fill="${A}"/><path d="M20 14.5V9.6M25 18.1l4.6-1.5M23.1 24l2.9 3.9M16.9 24l-2.9 3.9M15 18.1l-4.6-1.5" stroke="${A}" stroke-width="1.5"/>`],
 ['Fusée','#ff4d6a','#2a0a12',A=>`<path d="M20 6c4.5 4 6 9 5 15l-5 3.5-5-3.5c-1-6 .5-11 5-15z" fill="#fff"/><circle cx="20" cy="15" r="2.4" fill="${A}"/><path d="M15 21l-4 5 4.5-.5M25 21l4 5-4.5-.5" fill="${A}"/><path d="M17.5 26.5L20 34l2.5-7.5z" fill="${A}"/>`],
 ['Loup','#8ea3c4','#0f141d',A=>`<path d="M10 9l5.5 6h9L30 9l-1 12-9 11-9-11z" fill="${A}"/><path d="M15 20l3 1.5M25 20l-3 1.5" stroke="#0f141d" stroke-width="2" stroke-linecap="round"/><path d="M18 27l2 2 2-2z" fill="#0f141d"/>`],
 ['Ailes','#2fd17c','#08201a',A=>`<path d="M19 22C14 22 8 18 6 11c4 2 8 2 11 4M21 22c5 0 11-4 13-11-4 2-8 2-11 4" fill="none" stroke="${A}" stroke-width="2.6" stroke-linecap="round"/><path d="M20 14l3 5-3 9-3-9z" fill="#fff"/>`],
 ['Néon','#b46cff','#160a28',A=>`<path d="${starP(5,12,5)}" fill="none" stroke="${A}" stroke-width="2.4" stroke-linejoin="round"/><circle cx="20" cy="20" r="3" fill="#fff"/>`],
 ['Turbo','#00d1d1','#06201f',A=>`<path d="M8 25a12 12 0 0 1 24 0" fill="none" stroke="${A}" stroke-width="2.6" stroke-linecap="round"/><path d="M20 25l6.5-8" stroke="#fff" stroke-width="2.6" stroke-linecap="round"/><circle cx="20" cy="25" r="2.6" fill="#fff"/><path d="M11 30h18" stroke="${A}" stroke-width="2" stroke-linecap="round" opacity=".6"/>`],
 ['Flamme','#ff6a1f','#2a0e06',A=>`<path d="M20 6c4.5 5 9 8.5 9 15a9 9 0 0 1-18 0c0-4.5 2.4-7 4.6-9 0 3.4 1.2 5.4 3.4 5.6C18 13.6 18.8 9.5 20 6z" fill="${A}"/><path d="M20.5 19c2 2.3 3.6 3.6 3.6 6.2a4.1 4.1 0 0 1-8.2 0c0-2.3 2.4-3.8 4.6-6.2z" fill="#ffd76a"/>`]];
const PROF=(()=>{const d={ps:'',logo:0,w:0,l:0,gw:0,gl:0,bp:0,bc:0};try{return Object.assign(d,JSON.parse(localStorage.getItem('rlm_prof'))||{})}catch(e){return d}})();
function profSave(){try{localStorage.setItem('rlm_prof',JSON.stringify(PROF))}catch(e){}}
function plogo(i,s=40){const [n,A,B,sym]=PLOGO[i]||PLOGO[0];return `<svg width="${s}" height="${s}" viewBox="0 0 40 40" role="img" aria-label="Logo ${n}"><path d="${CSHAPE.hex}" fill="${B}" stroke="${A}" stroke-width="2.2"/>${sym(A)}</svg>`}
/* une série jouée par l'équipe du joueur = un match ; sc[0] = buts du joueur dans chaque manche */
function profRecord(games,won){if(won)PROF.w++;else PROF.l++;for(const sc of games){PROF.bp+=sc[0];PROF.bc+=sc[1];if(sc[0]>sc[1])PROF.gw++;else PROF.gl++}profSave()}
function profHtml(){const m=PROF.w+PROF.l,avg=m?(PROF.bp/m).toFixed(1).replace('.',','):'0',pct=m?Math.round(PROF.w/m*100):0,kp=(i,v,n,c='')=>`<div class="kp"><div class="ki">${ic(i)}</div><div><b class="${c}">${v}</b><span>${n}</span></div></div>`;
  return `<div class="pfhead">${plogo(PROF.logo,84)}<div><div class="tiny mute">Votre logo</div><div class="d" style="font-size:24px;font-weight:700">${esc(PLOGO[PROF.logo][0])}</div><div class="small mute">${m?`${m} match${m>1?'s':''} joué${m>1?'s':''} · ${pct} % de victoires`:'Aucun match joué pour l’instant'}</div></div></div>
  <label class="f">Votre pseudo (pour la liste d’amis)<input type="text" id="pfps" maxlength="16" value="${esc(PROF.ps)}" placeholder="Ex. : Turbo_77" aria-label="Votre pseudo"></label>
  <div><div class="small mute" style="margin-bottom:6px">Choisir un logo</div><div class="pflogos">${PLOGO.map((x,i)=>`<button type="button" class="${i===PROF.logo?'on':''}" data-a="profLogo" data-v="${i}" aria-pressed="${i===PROF.logo}">${plogo(i,46)}${esc(x[0])}</button>`).join('')}</div></div>
  ${profCrests()}
  <div><div class="small mute" style="margin-bottom:6px">Statistiques de carrière</div><div class="kpis">${kp('star',PROF.w,'Matchs gagnés','good')}${kp('swap',PROF.l,'Matchs perdus','bad')}${kp('target',avg,'Buts en moyenne par match')}${kp('bolt',PROF.bp,'Buts au total')}</div>
  <div class="tiny mute" style="margin-top:8px">Manches : ${PROF.gw} gagnée${PROF.gw>1?'s':''}, ${PROF.gl} perdue${PROF.gl>1?'s':''} · Buts encaissés : ${PROF.bc}. Un match = une série jouée par votre équipe en tournoi.</div></div>`}
function profCrests(){if(!S||!S.user||!U())return `<div class="small mute">Écusson du club : lancez une carrière pour le personnaliser.</div>`;
  const u=U(),all=Object.values(S.teams),real=all.filter(t=>CREST[t.name]&&t.id!==u.id).sort((a,b)=>a.name.localeCompare(b.name)),fict=all.filter(t=>!CREST[t.name]&&t.id!==u.id&&t.region===u.region).sort((a,b)=>b.rep-a.rep).slice(0,8);
  const cur=S.ck&&S.teams[S.ck]?S.ck:'',ow={...u,id:'_'},b=(id,t,n)=>`<button type="button" class="${id===cur?'on':''}" data-a="profCrest" data-v="${id}" aria-pressed="${id===cur}" title="${esc(n)}">${crest(t,46)}<span style="max-width:100%;overflow:hidden;text-overflow:ellipsis;white-space:nowrap;padding:0 4px">${esc(n)}</span></button>`;
  return `<div><div class="small mute" style="margin-bottom:6px">Écusson du club</div><div class="pflogos">${b('',ow,'D’origine')}${real.map(t=>b(t.id,t,t.name)).join('')}${fict.map(t=>b(t.id,t,t.name)).join('')}</div><div class="tiny mute" style="margin-top:6px">Écussons maison inspirés des clubs (dessins originaux, pas les logos officiels). Le choix est gardé dans la sauvegarde de la carrière.</div></div>`}
function profModal(){modal(`<div style="padding:20px 22px;position:relative;display:grid;gap:16px"><button class="btn g s" data-a="close" style="position:absolute;top:14px;right:14px">Fermer</button><h2>Profil</h2>${profHtml()}</div>`)}
const profBtn=s=>`<button type="button" class="btn g pfbtn${s?' s':''}" data-a="profModal" title="Profil" aria-label="Profil">${plogo(PROF.logo,s?24:30)}<span class="hide-s">Profil</span></button>`;
/* ---------- liste d'amis (widget en bas à droite) : gardée dans le navigateur pour l'instant, un service en ligne pourra la remplacer plus tard ---------- */
const AMIS=(()=>{try{const a=JSON.parse(localStorage.getItem('rlm_amis'));return Array.isArray(a)?a.filter(f=>f&&typeof f.ps==='string'):[]}catch(e){return []}})();
function amisSave(){try{localStorage.setItem('rlm_amis',JSON.stringify(AMIS))}catch(e){}}
const psOk=s=>/^[\p{L}\p{N}_.-]{3,16}$/u.test(s),PSERR='Pseudo : 3 à 16 caractères (lettres, chiffres, _ . -).';
function amisW(){const w=$('#amis');if(!w)return;if(!UI.menu&&UI.tab==='match'){w.innerHTML='';return}
  const row=f=>`<div class="amr">${plogo(hsh(f.ps.toLowerCase())%PLOGO.length,30)}<b>${esc(f.ps)}</b><button type="button" class="btn g s" data-a="amisDel" data-v="${esc(f.ps)}" title="Retirer" aria-label="Retirer ${esc(f.ps)}">✕</button></div>`;
  w.innerHTML=`${UI.amis?`<div class="amp" role="dialog" aria-label="Liste d’amis">
  <div class="row" style="gap:10px">${plogo(PROF.logo,40)}<div style="flex:1;min-width:0"><b>${PROF.ps?esc(PROF.ps):'Sans pseudo'}</b><div class="tiny mute">${PROF.ps?'Votre profil':'<button type="button" class="btn g s" data-a="profModal">Choisir un pseudo</button>'}</div></div>${S&&S.user&&U()?crest(U(),32):''}</div>
  <form id="amisf" class="row" style="gap:6px"><input type="text" id="amisq" maxlength="16" placeholder="Pseudo d’un ami" aria-label="Pseudo de l’ami à ajouter" autocomplete="off"><button class="btn s">Ajouter</button></form>
  <div>${AMIS.length?AMIS.map(row).join(''):'<div class="small mute">Aucun ami pour l’instant. Ajoutez-en un avec son pseudo.</div>'}</div>
  <div class="tiny mute">Liste gardée sur cet ordinateur. Les amis en ligne arriveront plus tard.</div></div>`:''}
  <button type="button" class="btn g amb" data-a="amisTog" aria-expanded="${!!UI.amis}" aria-label="Liste d’amis">${ic('squad',18)}<span class="amb-l">Liste d’amis</span>${AMIS.length?` <span class="n">${AMIS.length}</span>`:''}</button>`}
function amisAdd(raw){const p=raw.trim(),k=p.toLowerCase();if(!psOk(p)){toast(PSERR);return}
  if(PROF.ps&&PROF.ps.toLowerCase()===k){toast('C’est votre propre pseudo.');return}
  if(AMIS.some(f=>f.ps.toLowerCase()===k)){toast(`${p} est déjà dans vos amis.`);return}
  if(AMIS.length>=50){toast('50 amis au maximum.');return}
  AMIS.push({ps:p,t:Date.now()});AMIS.sort((a,b)=>a.ps.localeCompare(b.ps));amisSave();amisW();$('#amisq').focus();toast(`${p} ajouté à vos amis.`)}

/* Actions des boutons de cet écran (attribut data-a), lancées par le clic commun de js/demarrage.js (#268). */
Object.assign(ACTIONS,{
  profModal:()=>profModal(),
  amisTog:()=>{UI.amis=!UI.amis;amisW();if(UI.amis)$('#amisq').focus()},
  amisDel:({v})=>{const i=AMIS.findIndex(f=>f.ps===v);if(i>=0){AMIS.splice(i,1);amisSave();amisW()}},
  profCrest:({v})=>{if(!S||!S.user)return;S.ck=v||null;save();if($('#modal').innerHTML){profModal();if(!UI.menu&&UI.tab!=='match')render()}else render()},
  profLogo:({v})=>{PROF.logo=+v;profSave();if($('#modal').innerHTML){profModal();if(!UI.menu&&S&&S.user&&UI.tab!=='match')render()}else render()}
});
