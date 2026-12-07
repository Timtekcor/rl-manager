/* RL Manager · Équipe › Base Camp : carte interactive des lieux de bootcamp. Règles : carriere/basecamp.js (BOOT).
   Partie « ecrans » : voir docs/ORGANISATION.md. Scripts classiques chargés dans l'ordre par index.html. */
/* Bâtiments dessinés (dessins originaux), repère 120×100, pied du bâtiment en (60,96). */
const BOOT_SVG={
  garage:`<path d="M18 52L60 30 102 52V96H18Z" fill="#2a3142"/><path d="M18 52L60 30 102 52" stroke="#4a5468" stroke-width="3" fill="none"/>
    <rect x="30" y="58" width="60" height="38" fill="#151a24"/>${[62,68,74,80,86,92].map(y=>`<path d="M30 ${y}H90" stroke="#3a4356" stroke-width="2"/>`).join('')}
    <rect x="44" y="40" width="32" height="10" rx="2" fill="#0b0f18"/><text x="60" y="48" text-anchor="middle" font-family="Arial" font-weight="900" font-size="8" fill="#ff8a1f" filter="url(#bgl)">GG</text>
    <path d="M30 96h60" stroke="#ff8a1f" stroke-width="2" opacity=".7" filter="url(#bgl)"/>`,
  appart:`<rect x="28" y="20" width="64" height="76" fill="#3a3448"/><rect x="28" y="16" width="64" height="6" fill="#4d4660"/>
    ${[26,42,58,74].map((y,j)=>[36,54,72].map((x,i)=>`<rect x="${x}" y="${y}" width="12" height="10" fill="${(i+j)%3===0?'#ffd27a':'#141824'}" ${(i+j)%3===0?'filter="url(#bgl)"':''}/>`).join('')).join('')}
    ${[36,52,68].map(y=>`<path d="M30 ${y}H90" stroke="#544b6a" stroke-width="2"/>`).join('')}<rect x="52" y="82" width="16" height="14" fill="#141824"/>`,
  loft:`<path d="M14 40H106V96H14Z" fill="#6b3b2a"/><path d="M14 40L34 26H86L106 40Z" fill="#4e2a1e"/><rect x="88" y="10" width="8" height="22" fill="#4e2a1e"/>
    ${[24,52,80].map(x=>`<path d="M${x} 90V62a8 8 0 0 1 16 0V90Z" fill="#7fe3ff" opacity=".85" filter="url(#bgl)"/><path d="M${x+8} 54V90M${x} 74H${x+16}" stroke="#2a1810" stroke-width="2"/>`).join('')}
    ${[46,50].map(y=>`<path d="M14 ${y}H106" stroke="#5a3122" stroke-width="1.5"/>`).join('')}`,
  villa:`<rect x="8" y="80" width="52" height="12" rx="2" fill="#2bb3e8" opacity=".9"/><path d="M12 84h40" stroke="#bff3ff" stroke-width="1.5" opacity=".7"/>
    <rect x="40" y="46" width="70" height="46" fill="#e9edf3"/><rect x="24" y="30" width="56" height="20" fill="#f6f8fb"/><rect x="20" y="26" width="64" height="5" fill="#c5ccd8"/>
    <rect x="48" y="58" width="54" height="20" fill="#1d3a55"/><path d="M48 58h54v20H48z" fill="#3df5ff" opacity=".35" filter="url(#bgl)"/><rect x="30" y="34" width="44" height="12" fill="#1d3a55"/>
    <path d="M104 92V50" stroke="#6b4a2a" stroke-width="3"/><path d="M104 50q-12-4-18 4M104 50q12-4 16 6M104 50q-6-10-14-10M104 50q6-10 14-8" stroke="#2fd17c" stroke-width="3" fill="none"/>`,
  immeuble:`<path d="M34 8H86V96H34Z" fill="#14324a"/><path d="M86 8L98 16V96H86Z" fill="#0d2234"/>
    ${Array.from({length:10},(_,j)=>[40,52,64,76].map((x,i)=>`<rect x="${x}" y="${14+j*8}" width="8" height="5" fill="${(i*3+j)%4?'#3df5ff':'#1d4a66'}" opacity="${(i*3+j)%4?.75:1}"/>`).join('')).join('')}
    <rect x="44" y="2" width="32" height="6" rx="1" fill="#0b0f18"/><path d="M48 5H72" stroke="#ff8a1f" stroke-width="2" filter="url(#bgl)"/><rect x="52" y="86" width="16" height="10" fill="#ffd27a" filter="url(#bgl)"/>`,
  stade:`<ellipse cx="60" cy="72" rx="56" ry="24" fill="#2a3346"/><ellipse cx="60" cy="68" rx="52" ry="20" fill="#3a465e"/><ellipse cx="60" cy="70" rx="36" ry="12" fill="#1f7a43"/>
    <path d="M60 58V82M28 70H92" stroke="#fff" stroke-opacity=".5"/><ellipse cx="60" cy="70" rx="6" ry="2.5" fill="none" stroke="#fff" stroke-opacity=".5"/>
    ${[[10,40],[110,40],[24,30],[96,30]].map(([x,y])=>`<path d="M${x} ${y+30}V${y}" stroke="#5b6478" stroke-width="2"/><rect x="${x-5}" y="${y-4}" width="10" height="5" fill="#fff" filter="url(#bgl)"/>`).join('')}
    <path d="M8 72Q60 104 112 72" stroke="#ff8a1f" stroke-width="2" fill="none" opacity=".8" filter="url(#bgl)"/>`};
const bootDessin=(k,w=120)=>`<svg viewBox="0 0 120 100" width="${w}" height="${Math.round(w*.83)}" aria-hidden="true"><defs><filter id="bgl" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="1.6" result="x"/><feMerge><feMergeNode in="x"/><feMergeNode in="SourceGraphic"/></feMerge></filter></defs>${BOOT_SVG[k]}</svg>`;
/* Fond de carte : ville de nuit, banlieue à gauche, mer à droite, rivière, routes, parc olympique en haut. */
const BOOT_FOND=`<defs><pattern id="bcq" width="40" height="40" patternUnits="userSpaceOnUse"><path d="M40 0H0V40" fill="none" stroke="#ffffff08"/></pattern>
  <radialGradient id="bcmer" cx="1" cy=".6" r=".6"><stop offset="0" stop-color="#0c2a4a"/><stop offset="1" stop-color="#0a1626"/></radialGradient>
  <filter id="bgl" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="1.6" result="x"/><feMerge><feMergeNode in="x"/><feMergeNode in="SourceGraphic"/></feMerge></filter></defs>
  <rect width="1000" height="520" fill="#0c111b"/><rect width="1000" height="520" fill="url(#bcq)"/>
  <path d="M760 0Q700 140 740 260Q790 380 720 520H1000V0Z" fill="url(#bcmer)"/>${[0,1,2,3].map(i=>`<path d="M${800+i*40} ${80+i*110}q15-8 30 0t30 0" stroke="#3df5ff" stroke-opacity=".25" fill="none" stroke-width="2"/>`).join('')}
  <path d="M0 330Q160 300 260 350T470 330Q600 300 700 250Q730 235 745 250" stroke="#1d4a7a" stroke-width="14" fill="none" opacity=".7"/><path d="M0 330Q160 300 260 350T470 330Q600 300 700 250Q730 235 745 250" stroke="#3df5ff" stroke-width="1.5" fill="none" opacity=".35"/>
  <path d="M190 40Q260 20 360 50Q400 110 340 170Q250 190 190 150Q150 90 190 40Z" fill="#12261c" opacity=".9"/>
  ${[[460,60,240,190]].map(([x,y,w,h])=>`<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="18" fill="#101a2a" opacity=".9"/>`).join('')}
  <path d="M0 460H1000M80 0V520M420 0V520M0 220H760M640 0V520M220 220L520 470" stroke="#1c2536" stroke-width="10"/><path d="M0 460H1000M80 0V520M420 0V520M0 220H760M640 0V520M220 220L520 470" stroke="#2a3550" stroke-width="1.5" stroke-dasharray="10 12"/>
  ${Array.from({length:26},(_,i)=>{const x=40+(i*137)%700,y=40+(i*89)%440;return `<rect x="${x}" y="${y}" width="${10+(i%3)*6}" height="${8+(i%4)*4}" fill="#161f30"/>`}).join('')}
  ${[['BANLIEUE',60,500],['QUARTIER RÉSIDENTIEL',230,205],['DOCKS',470,500],['CÔTE',870,470],['QUARTIER D’AFFAIRES',520,52],['PARC OLYMPIQUE',200,28]].map(([t,x,y])=>`<text x="${x}" y="${y}" font-family="Chakra Petch,Arial" font-size="13" font-weight="700" letter-spacing="3" fill="#ffffff2a">${t}</text>`).join('')}`;
function bootCarte(){const on=bootOn()[0],sel=BOOT.find(b=>b[0]===UI.bootSel)||bootOn();
  const chemin='M'+BOOT.map(b=>`${b[7]} ${b[8]}`).join('L');
  const lieu=b=>{const k=b[0],own=bootOwn(k),act=k===on,s=k===sel[0];
    return `<g class="bk-l ${act?'act':''} ${s?'sel':''} ${own?'own':''}" data-a="bootSel" data-id="${k}" tabindex="0" role="button" aria-label="${b[1]}" transform="translate(${b[7]} ${b[8]})">
      <ellipse class="bk-halo" cx="0" cy="0" rx="62" ry="20"/><g transform="translate(-60 -96)">${bootDessin(k)}</g>
      <g transform="translate(0 18)"><rect x="-62" y="0" width="124" height="${act||own?36:36}" rx="8" class="bk-tag"/><text x="0" y="15" text-anchor="middle" class="bk-n">${b[1]}</text>
      <text x="0" y="29" text-anchor="middle" class="bk-s">${act?'● Votre bootcamp':k==='garage'?'Gratuit · y retourner':own?'Acheté · y retourner':keur(b[5])}</text></g></g>`};
  const btn=sel[0]===on?`<span class="bc-badge">Votre bootcamp actuel</span>`:bootOwn(sel[0])?`<button class="bc-buy" data-a="bootGo" data-id="${sel[0]}">S’y installer</button>`
    :`<button class="bc-buy" data-a="bootGo" data-id="${sel[0]}" ${S.budget>=sel[5]?'':`aria-disabled="true" title="Il manque ${keur(sel[5]-S.budget)}"`}>Déménager · ${keur(sel[5])}</button>`;
  const cur=bootOn(),d=(a,b)=>a===b?'':`<i class="${a>b?'good':'bad'}">${a>b?'▲':'▼'} ${Math.abs(a-b)}</i>`;
  return `<div class="bk">
  <div class="bk-carte card"><svg viewBox="0 0 1000 520" class="bk-svg">${BOOT_FOND}<path d="${chemin}" class="bk-route"/>${BOOT.map(lieu).join('')}</svg>
    <div class="bk-chips">${BOOT.map(b=>`<button class="${b[0]===sel[0]?'on':''}" data-a="bootSel" data-id="${b[0]}">${b[1]}</button>`).join('')}</div></div>
  <div class="card bk-p"><div class="ctag">${sel[2]}</div><h3 style="font-size:22px;margin:2px 0 8px">${sel[1]}</h3>
    <div class="bk-ill">${bootDessin(sel[0],220)}</div><p class="small mute">${sel[6]}</p>
    <div class="bk-st"><div><span>Note équipe</span><b class="good">+${sel[3]} %</b>${d(sel[3],cur[3])}</div><div><span>Récupération à l’entraînement</span><b class="good">+${sel[4]} %</b>${d(sel[4],cur[4])}</div></div>
    <div class="bk-fr"><span class="tiny mute">Fraîcheur perdue par entraînement</span><div class="bk-bar"><i style="width:${Math.round(TRN.fat*(1-sel[4]/100))/TRN.fat*100}%"></i></div><b>−${Math.round(TRN.fat*(1-sel[4]/100))}</b><span class="tiny mute">au lieu de −${TRN.fat}</span></div>
    <div class="row" style="margin-top:14px">${btn}</div>
    <p class="tiny mute" style="margin:10px 0 0">Un lieu acheté reste à vous : vous pouvez y revenir gratuitement.</p></div></div>`}
document.addEventListener('click',e=>{const b=e.target.closest('[data-a^="boot"]');if(!b||!S)return;const a=b.dataset.a,k=b.dataset.id;
  if(a==='bootSel'){UI.bootSel=k;render()}
  else if(a==='bootGo'){const L=BOOT.find(x=>x[0]===k);if(!L)return;
    if(!bootOwn(k)){if(S.budget<L[5]){toast(`Il manque ${keur(L[5]-S.budget)} pour ${L[1]}.`);return}
      modal(`<div class="bc-box"><div class="bc-mo"><div class="bc-v" style="--rc:#3df5ff">${bootDessin(k,120)}</div><div><h3>Déménager : ${L[1]}</h3><div class="tiny mute">${L[2]}</div>
        <p class="small mute" style="margin:8px 0 0">Note équipe <b class="good">+${L[3]} %</b> · récupération <b class="good">+${L[4]} %</b></p></div></div>
        <div class="bc-mol"><span>Prix</span><b>${keur(L[5])}</b></div><div class="bc-mol"><span>Budget après achat</span><b>${keur(S.budget-L[5])}</b></div>
        <div class="row" style="gap:10px;justify-content:flex-end;margin-top:16px"><button class="btn g" data-a="close">Annuler</button><button class="bc-buy" data-a="bootOk" data-id="${k}">Confirmer le déménagement</button></div></div>`);return}
    bootFait(k)}
  else if(a==='bootOk'){modal('');bootFait(k)}});
function bootFait(k){const r=bootAller(k),L=BOOT.find(x=>x[0]===k);if(!r.ok){if(r.manque)toast(`Il manque ${keur(r.manque)} pour ${L[1]}.`);return}
  UI.campGain=r.achat?L[3]:0;render();toast(r.achat?`${L[1]} : bienvenue dans votre nouveau bootcamp !`:`${L[1]} : l’équipe s’y réinstalle.`)}
