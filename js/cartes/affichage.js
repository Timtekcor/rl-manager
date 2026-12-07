/* RL Manager · Mode Cartes : dessin des cartes.
   Partie « cartes » : voir docs/ORGANISATION.md. Scripts classiques chargés dans l'ordre par index.html. */
/* ---------- affichage des cartes ---------- */
/* drapeaux dessinés (formes simples), repli sur le code du pays */
const CFLAG={FR:['v','#1f4fa8','#fff','#e0343c'],BE:['v','#111','#f6d023','#e0343c'],IT:['v','#1d9a4b','#fff','#d5303a'],IE:['v','#1d9a5b','#fff','#f08a32'],PE:['v','#d5303a','#fff','#d5303a'],CA:['v','#d5303a','#fff','#d5303a','dot','#d5303a'],PT:['v','#1d7a3b','#d5303a','#d5303a'],
  DE:['h','#111','#d5303a','#f3c81e'],NL:['h','#b5262f','#fff','#274b9c'],HU:['h','#c8363f','#fff','#3f8a54'],PL:['h','#fff','#fff','#d5303a'],ES:['h','#c8242c','#f5c518','#c8242c'],AR:['h','#74acdf','#fff','#74acdf','dot','#f3b91e'],YE:['h','#c8242c','#fff','#111'],EG:['h','#c8242c','#fff','#111','dot','#c9a227'],KW:['h','#1d8a4b','#fff','#c8242c'],TH:['h','#c8242c','#2a3d8f','#c8242c'],CL:['h','#fff','#fff','#d5303a','dot','#2a4da0'],AE:['h','#1d8a4b','#fff','#111'],ZA:['h','#d5303a','#1d8a4b','#2a3d9a'],MY:['h','#c8242c','#fff','#22368a','dot','#f3c81e'],
  DK:['x','#c8242c','#fff'],SE:['x','#1b68a8','#f6cc1b'],NO:['x','#c22a35','#22408a'],CH:['p','#d5303a','#fff'],GB:['u','#22337a','#fff','#c8242c'],US:['s','#b5262f','#fff','#2a3a78'],
  BR:['d','#1d9a4b','#f6d023','#22408a'],JP:['d','#fff','#fff','#c8242c'],SA:['d','#1a7a45','#1a7a45','#fff'],MA:['d','#c22a35','#c22a35','#1d8a4b'],TR:['d','#d5303a','#d5303a','#fff'],AU:['d','#22337a','#22337a','#fff'],NZ:['d','#22337a','#22337a','#d5303a']};
function cDrapeau(n){const f=CFLAG[n];if(!f)return n&&n!=='—'?`<span class="kc-fl kc-flt">${esc(n)}</span>`:'<span class="kc-fl kc-flt">·</span>';const [t,a,b,c]=f;let g='';
  if(t==='v')g=`<rect width="10" height="20" fill="${a}"/><rect x="10" width="10" height="20" fill="${b}"/><rect x="20" width="10" height="20" fill="${c}"/>`;
  else if(t==='h')g=`<rect width="30" height="7" fill="${a}"/><rect y="6.6" width="30" height="7" fill="${b}"/><rect y="13.3" width="30" height="6.7" fill="${c}"/>`;
  else if(t==='x')g=`<rect width="30" height="20" fill="${a}"/><path d="M0 10h30M11 0v20" stroke="${b}" stroke-width="4"/>`;
  else if(t==='p')g=`<rect width="30" height="20" fill="${a}"/><path d="M9 10h12M15 4v12" stroke="${b}" stroke-width="4"/>`;
  else if(t==='u')g=`<rect width="30" height="20" fill="${a}"/><path d="M0 0l30 20M30 0L0 20" stroke="${b}" stroke-width="3"/><path d="M0 10h30M15 0v20" stroke="${b}" stroke-width="6"/><path d="M0 10h30M15 0v20" stroke="${c}" stroke-width="3"/>`;
  else if(t==='s')g=`<rect width="30" height="20" fill="${b}"/><path d="M0 1.5h30M0 7.2h30M0 12.9h30M0 18.6h30" stroke="${a}" stroke-width="2.9"/><rect width="13" height="10.5" fill="${c}"/>`;
  else g=`<rect width="30" height="20" fill="${a}"/>${n==='BR'?`<path d="M15 3l11 7-11 7L4 10z" fill="${b}"/>`:''}<circle cx="${n==='AU'||n==='NZ'?21:15}" cy="10" r="${n==='BR'?3.6:4.4}" fill="${c}"/>`;
  if(f[4]==='dot')g+=`<circle cx="15" cy="10" r="2.6" fill="${f[5]}"/>`;
  return `<svg class="kc-fl" viewBox="0 0 30 20" role="img" aria-label="${esc(n)}">${g}</svg>`}
/* portrait de carte : le visage dessiné du jeu, détouré (sans son fond rond) pour se poser sur la carte */
/* portrait de la carte : visage réaliste (img/visages, #139) choisi par l'id de la carte, le même pour tous les joueurs
   et indépendant de la carrière ; sinon (visages coupés dans les réglages) le dessin automatique */
const cVis=id=>typeof visOn==='function'&&visOn()&&typeof NVIS==='number'?hsh('v'+id)%NVIS+1:0;
const cBuste=(id,col)=>{const n=!FIMG[id]&&cVis(id);if(n)return `<span class="avw sq kc-ph"><img src="img/visages/${String(n).padStart(3,'0')}.webp" alt="" loading="lazy"></span>`;
  return face(id,col,100,1).replace(/<rect width="100" height="100"[^>]*\/>\s*<circle[^>]*\/>/,'')};
/* silhouette de carte (viewBox 100×140) : épaules douces en haut, pointe arrondie en bas. Sert de masque et de liseré. */
const CFORME='M10 6Q10 2 16 2L84 2Q90 2 90 6L90 7Q90 9 93 9L96 9Q99 9 99 13L99 111Q99 119 91 123L56 137.6Q50 140 44 137.6L9 123Q1 119 1 111L1 13Q1 9 4 9L7 9Q10 9 10 7Z';
const CCADRE=`<svg class="kc-cadre" viewBox="0 0 100 140" preserveAspectRatio="none" aria-hidden="true"><path d="${CFORME}"/></svg>`;
function carteHtml(c,sz,attrs){sz=sz||'m';attrs=attrs||'';
  if(!c)return `<div class="kc kc-${sz} kc-vide" ${attrs}><div class="kc-b">${CCADRE}<span class="kc-plus">+</span></div></div>`;
  const nv=c.nw?'<span class="kc-new" title="Nouvelle carte">Nouveau</span>':'';
  if(c.t==='s'){const s=cS(c);if(!s)return '';const [rn,ik]=CROLE[s.role];
    return `<div class="kc kc-${sz} k-${s.tier} kc-staff" ${attrs}><div class="kc-b"><div class="kc-plis"></div><div class="kc-por">${cBuste('s'+s.k,['#2b3344','#11161f'])}</div>${CCADRE}
    <div class="kc-col"><b class="kc-o">${s.o}</b><span class="kc-r">${ic(ik,16)}</span></div>
    <div class="kc-bas"><div class="kc-nm">${esc(s.name)}</div><div class="kc-sf"><b>${rn}</b><span>Niveau ${s.skill}/20</span></div><div class="kc-ico">${cDrapeau(s.nat)}</div></div>${nv}<div class="kc-reflet"></div></div></div>`}
  const p=cP(c);if(!p)return '';
  return `<div class="kc kc-${sz} k-${p.tier}" ${attrs}><div class="kc-b"><div class="kc-plis"></div><div class="kc-por">${cBuste('k'+p.k,p.col)}</div>${CCADRE}
  <div class="kc-col"><b class="kc-o">${p.o}</b><span class="kc-r">${p.role}</span></div>
  <div class="kc-bas"><div class="kc-nm">${esc(p.name)}</div>
  <div class="kc-st">${p.st.map(([k,v])=>`<span>${k}<b>${v}</b></span>`).join('')}</div>
  <div class="kc-ico">${cDrapeau(p.nat)}<span class="kc-cl">${crest({id:'kc:'+p.sh,name:p.club||'Agent libre',short:p.sh,col:p.col},40)}</span>${c.v?`<span class="kc-tag">${CSPE[c.v].n}</span>`:''}${c.ev?`<span class="kc-tag kc-evo" title="Carte évoluée : +${c.ev}">Évo +${c.ev}</span>`:''}</div></div>${nv}<div class="kc-reflet"></div></div></div>`}
const cTierChip=t=>`<span class="kchip k-${t}">${cTierLbl(t)}</span>`;
function cPackArt(pk,big){const col={bronze:'bronze',argent:'argent',or:'or',premium:'rare',staff:'argent',depart:'or',coupe:'mondial',legende:'legende'}[pk.id];
  return `<div class="kpack k-${col}${big?' big':''}"><span class="kpack-l">RL<b>MANAGER</b></span><span class="kpack-n">${esc(pk.n.replace('Pack ',''))}</span><span class="kpack-c">${pk.c.length} cartes</span></div>`}
function cChances(pk){let g=0,sp=0;for(const s of pk.c){if(s.t!=='p')continue;const tot=Object.values(s.q).reduce((a,b)=>a+b,0);const go=((s.q.or||0)+(s.q.rare||0))/tot;g=1-(1-g)*(1-go);sp=1-(1-sp)*(1-(s.sp||0))}
  return `Au moins un Or : ${Math.round(g*100)} % · spéciale : ${sp?Math.max(1,Math.round(sp*100))+' %':'non'}`}
