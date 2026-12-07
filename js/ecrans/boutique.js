/* RL Manager · Rubrique Club : Boutique (livrées) et Concession (voitures).
   Partie « ecrans » : voir docs/ORGANISATION.md. Scripts classiques chargés dans l'ordre par index.html. */
/* ---------- boutique : livrées de clubs inventés (dessins et écussons du jeu) ---------- */
const SKTIER=[['Élite','Chrome',{m:.92,r:.16}],['Pro','Perle',{m:.62,r:.26}],['Club','Satin',{m:.5,r:.36}]];
const SKCR=1500;
/* Achat de crédits en argent réel : GELÉ (décision de Tim, ticket #69). Ne pas rouvrir sans son accord :
   vrais clubs sans licence, TVA, droit de rétractation, joueurs mineurs, sauvegarde modifiable dans le navigateur. */
const ACHAT_REEL=false;
/* Livrées de clubs inventés (#313, docs/JURIDIQUE.md J2) : noms, sigles et couleurs créés pour le jeu. [id, nom, sigle, couleur 1, couleur 2, finition] */
const SKINS=[['L01','Cobalt Aurora','CBA','#3d7bff','#0d1a3a',0],['L02','Pulsar Royal','PLR','#c04dff','#220b33',0],['L03','Ember Vanguard','EMB','#ff6a3d','#2e0f06',1],['L04','Nordlys Drift','NDD','#47e0c8','#08251f',1],['L05','Atlas Circuit','ATC','#e8e2d0','#3a3a46',1],['L06','Verdant Kite','VKT','#63d15a','#0f2a0c',2],['L07','Orbite Sept','OR7','#ff4fa3','#2e0a1d',2],['L08','Halcyon Forge','HLF','#7fb6ff','#3a1d0a',2],['L09','Lakeshore Comets','LSC','#29b6f6','#0a2230',0],['L10','Mesa Thunder','MST','#ffb02e','#2c1a04',0],['L11','Granite Pilots','GRP','#a9b4c2','#1b2027',1],['L12','Harbor Volts','HBV','#f5e663','#1a2a44',1],['L13','Prairie Sparks','PRS','#ff7b54','#1e2b14',1],['L14','Summit Arcs','SMA','#b8a1ff','#14102c',2],['L15','Dune Mirage','DNM','#e0b25a','#2b1d08',0],['L16','Oasis Pulse','OAP','#2ed1a6','#3a240c',1],['L17','Selva Turbo','SLV','#3ddc84','#0a2418',0],['L18','Andes Raio','ADR','#ffd43b','#1c2b4a',1],['L19','Costa Brisa','CSB','#4fc3f7','#2b1430',2],['L20','Kumo Strike','KMS','#ff5c5c','#1d1d2b',1],['L21','Reef Runners','RFR','#00c2d1','#08262a',1],['L22','Southern Lantern','STL','#ffa94d','#1a1530',1],['L23','Savanna Bolt','SVB','#f2c94c','#2d1b0b',1]].map(([id,n,sh,a,b,t])=>({id,n,sh,col:[a,b],t}));
const SH=()=>S.shop||(S.shop={cr:0,own:[],eq:null});
const skinEq=()=>{const k=S&&S.shop&&S.shop.eq;return k?SKINS.find(x=>x.id===k):null};
const crTxt=n=>n.toLocaleString('fr-FR')+' crédits';
function skinCar(k,w=200){const [a,b]=k.col;return `<svg viewBox="0 0 200 84" width="${w}" style="max-width:100%;display:block" aria-hidden="true"><ellipse cx="100" cy="76" rx="86" ry="5" fill="#0006"/><path d="M14 58L18 44Q30 38 60 36L82 22Q96 18 124 20L150 34Q178 37 186 46L188 58Z" fill="${a}" stroke="#0008" stroke-width="1.2"/><path d="M86 25Q98 22 122 23L142 35H74Z" fill="#0b111b"/><path d="M18 50H186" stroke="${b}" stroke-width="5"/><path d="M20 48L80 47" stroke="#fff" stroke-width="1.6" opacity=".55"/><path d="M10 31H42L40 37H14Z" fill="${b}"/><path d="M28 37V42" stroke="${b}" stroke-width="3"/>${[50,154].map(x=>`<circle cx="${x}" cy="62" r="13" fill="#15181d"/><circle cx="${x}" cy="62" r="7" fill="#cfd5dd" stroke="${a}" stroke-width="2"/>`).join('')}<path d="M182 42h5v5h-5z" fill="#fff6c8"/></svg>`}
function vShop(){const sh=SH(),cash=S.budget;
  return ph('Boutique','Livrées de voiture dessinées pour le jeu, portées par vos trois joueurs en match')+`<div class="kpis">${kp('star',crTxt(sh.cr),'Crédits')}${kp('comp',keur(cash),'Budget du club')}${kp('squad',sh.own.length+' / '+SKINS.length,'Livrées possédées')}</div>
  <div class="card" style="margin-top:16px"><div class="row" style="gap:14px;flex-wrap:wrap"><div class="ki" style="color:var(--org)">${ic('shop',26)}</div><div style="flex:1;min-width:220px"><div class="pn" style="font-size:16px">Crédits et budget du club</div><div class="tiny mute">Les matchs ne rapportent plus de crédits : leurs gains vont au budget du club (3 000 € par série gagnée, 1 000 € par série perdue, +500 € par manche gagnée). Les crédits déjà gagnés restent utilisables. Chaque livrée coûte ${crTxt(SKCR)} ou ${keur(SKEUR)} du budget du club.</div></div>${ACHAT_REEL?'':'<button class="btn" disabled title="Pas d’achat en argent réel pour l’instant">Achat de crédits fermé</button>'}</div></div>
  <p class="tiny mute" style="margin:10px 0 0">Livrées originales, dessinées pour le jeu.</p>
  ${shopVitrine(sh,cash)}`}
/* Boutique façon Carrière (#166) : liste des livrées par finition + vitrine de la livrée sélectionnée. */
function shopVitrine(sh,cash){if(!SKINS.some(k=>k.id===UI.skSel))UI.skSel=sh.eq||SKINS[0].id;const k=SKINS.find(x=>x.id===UI.skSel),T=SKTIER[k.t],own=sh.own.includes(k.id),on=sh.eq===k.id;
  const st=x=>sh.eq===x.id?'<span class="tag good">Équipée</span>':sh.own.includes(x.id)?'<span class="tag">Possédée</span>':'';
  const ap=`<div class="card rx-ap skin ${on?'on':''}" style="--mc:${k.col[0]};--sc:${k.col[0]}"><div class="rx-h">${crest({name:k.n,col:k.col,short:k.sh},64)}<div style="flex:1;min-width:0"><div class="ctag">Livrée ${T[1]} · ${T[0]}</div><h2>${esc(k.n)}</h2></div></div>
    <div class="skv" style="background:radial-gradient(ellipse at 50% 70%,${k.col[0]}44,transparent 70%)">${skinCar(k,360)}</div>
    <div class="row" style="gap:8px;flex-wrap:wrap">${st(k)}<span class="sp"></span>${own?`<button class="btn ${on?'g':''}" data-a="skinEq" data-id="${on?'':k.id}">${on?'Retirer':'Équiper'}</button>`:`<button class="btn b" data-a="skinBuy" data-id="${k.id}" data-v="cr" ${sh.cr<SKCR?'disabled':''}>${crTxt(SKCR)}</button><button class="btn" data-a="skinBuy" data-id="${k.id}" data-v="eur" ${cash<SKEUR?'disabled':''}>${keur(SKEUR)}</button>`}</div>
    <p class="tiny mute">Portée par vos trois joueurs en match.</p></div>`;
  return `<div class="rx" style="margin-top:16px"><div class="card scroll rx-t"><table>${SKTIER.map((T,ti)=>`<tr><th colspan="3">${T[0]} <span class="tiny mute">· finition ${T[1].toLowerCase()}</span></th></tr>${SKINS.filter(x=>x.t===ti).map(x=>`<tr class="click ${x.id===UI.skSel?'sel':''}" data-a="skSel" data-id="${x.id}"><td><div class="pc">${crest({name:x.n,col:x.col,short:x.sh},28)}<span class="pn">${esc(x.n)}</span></div></td><td><span class="sk-pal" style="--a:${x.col[0]};--b:${x.col[1]}"></span></td><td class="num">${st(x)}</td></tr>`).join('')}`).join('')}</table></div>${ap}</div>`}
/* ---------- concession (ticket #131) : voitures achetées par le club pour ses joueurs (carrosseries maison de CARV) ---------- */
/* Voiture conduite : celle achetée et choisie (p.vh), sinon la voiture d'origine du joueur, tirée de son pseudo. */
const vehOf=(p,name)=>p&&p.vh!=null&&VEH[p.vh]?p.vh:hs(p?p.name:name)%VEH.length;
const vehOwn=(p,i)=>!!(p.vg&&p.vg.includes(i));
/* profil de la carrosserie 3D (lignes de caisse et de toit de CARV), vu de côté, nez à droite */
function vehSvg(i,col,w=220){const v=CARV[i],X=x=>(110+x*50).toFixed(1),Y=y=>(78-y*50).toFixed(1),[a,b]=col;
  const body='M'+v.b.map(([x,y])=>X(x)+' '+Y(y)).join('L')+`L${X(v.b[v.b.length-1][0])} ${Y(v.yb)}L${X(v.b[0][0])} ${Y(v.yb)}Z`;
  const cab='M'+v.c.map(([x,y])=>X(x)+' '+Y(y)).join('L')+`L${X(v.c[v.c.length-1][0])} ${Y(v.cb)}L${X(v.c[0][0])} ${Y(v.cb)}Z`;
  const wg=v.wing?`<path d="M${X(v.wing.x-v.wing.c)} ${Y(v.wing.y)}h${(v.wing.c*100).toFixed(1)}" stroke="${b}" stroke-width="4" stroke-linecap="round"/><path d="M${X(v.wing.x-v.wing.c*.4)} ${Y(v.wing.y)}V${Y(v.wing.y-.34)}" stroke="#0b111b" stroke-width="3"/>`:'';
  return `<svg viewBox="0 0 220 96" width="${w}" style="max-width:100%;display:block" aria-hidden="true"><ellipse cx="110" cy="80" rx="98" ry="5" fill="#0006"/><path d="${cab}" fill="#0b111b" stroke="#0008"/><path d="${body}" fill="${a}" stroke="#0008" stroke-width="1.2"/><path d="M${X(v.b[0][0]-.1)} ${Y(v.yb+.14)}H${X(v.b[v.b.length-1][0]+.1)}" stroke="${b}" stroke-width="4"/>${wg}${[.95,-.92].map(x=>`<circle cx="${X(x)}" cy="${Y(.3)}" r="15" fill="#15181d"/><circle cx="${X(x)}" cy="${Y(.3)}" r="8" fill="${'#'+v.rim.c.toString(16).padStart(6,'0')}" stroke="${a}" stroke-width="2"/>`).join('')}</svg>`}
const VEHA=k=>ATTR.find(x=>x[0]===k)[1];
function vDealer(){const u=U(),cash=S.budget,ps=u.roster.map(pl),col=u.col||['#2f80ff','#ff8a1f'];
  const card=(v,i)=>{const bon=Object.keys(v.b).map(k=>`+${v.b[k]} ${VEHA(k)}`).join(' · ');
    const rows=ps.map(p=>{const on=p.vh===i,own=vehOwn(p,i),nat=p.vh==null&&vehOf(p)===i;
      return `<div class="row" style="gap:8px;padding:6px 0;border-top:1px solid var(--line)"><span style="flex:1;min-width:0" class="small">${esc(p.name)}${nat?' <span class="tiny mute">· sa voiture d’origine</span>':''}</span>${on?'<span class="tag good">Au volant</span>':own?`<button class="btn s g" data-a="vehEq" data-id="${p.id}" data-v="${i}">Prendre le volant</button>`:`<button class="btn s" data-a="vehBuy" data-id="${p.id}" data-v="${i}" ${cash<v.prix?'disabled':''}>Acheter ${keur(v.prix)}</button>`}</div>`}).join('');
    return `<div class="card" style="padding:14px"><div class="row" style="gap:10px"><div style="flex:1;min-width:0"><div class="pn" style="font-size:16px">${esc(v.n)}</div><div class="tiny mute">${esc(v.t)} · ${keur(v.prix)}</div></div></div>
    <div class="skv" style="background:radial-gradient(ellipse at 50% 70%,${col[0]}33,transparent 70%)">${vehSvg(i,col)}</div>
    <div class="small">${esc(v.d)}</div><div class="tiny" style="color:var(--good,#2fd17c);margin:4px 0 8px">En match : ${bon}</div>${rows}</div>`};
  const tot=ps.reduce((n,p)=>n+(p.vg?p.vg.length:0),0);
  return ph('Concession','Achetez une voiture à chacun de vos joueurs : elle apparaît en match et donne un petit bonus')+`<div class="kpis">${kp('comp',keur(cash),'Budget du club')}${kp('car',tot,'Voitures achetées')}${kp('squad',ps.filter(p=>p.vh!=null).length+' / '+ps.length,'Joueurs équipés')}</div>
  <p class="tiny mute" style="margin:10px 0 0">Carrosseries maison, dessins originaux. Une voiture achetée appartient au joueur : il la garde s’il quitte le club. Sa voiture d’origine ne donne pas de bonus.</p>
  ${(()=>{/* Concession façon Carrière (#166) : liste des voitures + aperçu de la voiture sélectionnée. */
    const vs=UI.vhSel!=null&&VEH[UI.vhSel]?UI.vhSel:0;
    return `<div class="rx" style="margin-top:14px"><div class="card scroll rx-t"><table><tr><th>Voiture</th><th class="hide-s">Type</th><th class="num">Prix</th><th class="num">Au volant</th></tr>${VEH.map((v,i)=>`<tr class="click ${i===vs?'sel':''}" data-a="vhSel" data-v="${i}"><td><span class="pn">${esc(v.n)}</span></td><td class="hide-s small mute">${esc(v.t)}</td><td class="num">${keur(v.prix)}</td><td class="num">${ps.filter(p=>p.vh===i).length||''}</td></tr>`).join('')}</table></div><div class="rx-ap card" style="--mc:${col[0]}">${card(VEH[vs],vs).replace(/^<div class="card" style="padding:14px">/,'<div>')}</div></div>`})()}`}

/* Actions des boutons de cet écran (attribut data-a), lancées par le clic commun de js/demarrage.js (#268). */
Object.assign(ACTIONS,{
  skinBuy:({id,v})=>{const k=SKINS.find(x=>x.id===id),sh=SH();if(!k||sh.own.includes(id))return;if(v==='cr'){if(sh.cr<SKCR){toast('Pas assez de crédits.');return}sh.cr-=SKCR}else{if(!acheterLivree(k)){toast('Budget du club insuffisant.');return}}sh.own.push(id);sh.eq=id;save();render();toast(`Livrée ${k.n} débloquée et équipée !`)},
  skSel:({id})=>{UI.skSel=id;render()},
  vhSel:({v})=>{UI.vhSel=+v;render()},
  skinEq:({id})=>{SH().eq=id||null;save();render()},
  vehBuy:({id,v})=>{const p=pl(id),i=+v,c=VEH[i];if(!p||!c||p.team!==S.user||vehOwn(p,i))return;if(!acheterVehicule(p,i)){toast('Budget du club insuffisant.');return}save();render();toast(`${p.name} prend le volant de sa ${c.n} !`)},
  vehEq:({id,v})=>{const p=pl(id),i=+v;if(!p||p.team!==S.user||!vehOwn(p,i))return;p.vh=i;save();render()}
});
