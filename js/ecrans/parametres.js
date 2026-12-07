/* RL Manager · Paramètres : son, musique, graphismes, crédits (js/ecrans/credits.js).
   Partie « ecrans » : voir docs/ORGANISATION.md. Scripts classiques chargés dans l'ordre par index.html. */
/* paramètres : mêmes réglages dans le menu et dans la fenêtre ouverte par la roue dentée */
/* Paramètres > Graphismes : dans le .exe, preload.js donne window.rlmExe (mode gardé au relancement) ; sinon plein écran du navigateur */
const estPlein=()=>{try{return window.rlmExe?!!rlmExe.estPlein():!!document.fullscreenElement}catch(e){return false}};
function setPlein(b){try{if(window.rlmExe)rlmExe.plein(b);else if(b)document.documentElement.requestFullscreen().catch(()=>{});else if(document.fullscreenElement)document.exitFullscreen().catch(()=>{})}catch(e){}}
/* l'onglet suit le vrai mode (aussi après F11) : redessiné quand la taille de la fenêtre change */
let optRz=0;const optSuit=()=>{clearTimeout(optRz);optRz=setTimeout(()=>{const o=$('[data-a="ecran"].on');if(o&&o.dataset.v!==(estPlein()?'plein':'fen'))optRf()},150)};
window.addEventListener('resize',optSuit);document.addEventListener('fullscreenchange',optSuit);
function optHtml(){const ot=UI.optT||'son',tabs=seg2('optT',[['son',tx('opt.son')],['gfx',tx('opt.affichage')],['cred',tx('opt.credits')]],ot);
  if(ot==='cred')return tabs+credHtml();
  if(ot==='gfx')return `${tabs}<div><div class="small mute" style="margin-bottom:4px">Langue · Language</div>${seg2('langue',LANGUE_NOMS,LANGUE)}<div class="tiny mute" style="margin-top:4px">${tx('opt.langue.d')}</div></div><div><div class="small mute" style="margin-bottom:4px">${tx('opt.affichage')}</div>${seg2('ecran',[['fen',tx('opt.fen')],['plein',tx('opt.plein')]],estPlein()?'plein':'fen')}</div>
  <div class="tiny mute">${window.rlmExe?tx('opt.exe'):tx('opt.nav')}</div>`;
  return tabs+optSon()}
/* réglages en lignes (#295) : libellé et explication à gauche, interrupteur à droite (role="switch", lu par les lecteurs d'écran) */
const optSw=(a,on,t,d)=>`<div class="opt-l"><div><b>${t}</b>${d?`<span>${d}</span>`:''}</div><button type="button" class="sw${on?' on':''}" role="switch" aria-checked="${on}" aria-label="${t}" data-a="${a}"><i></i></button></div>`;
function optSon(){
  return `<div class="opt-g"><div class="opt-l"><div><b>${tx('opt.volume')}</b><span>${tx('opt.volume.d')}</span></div><b id="volv" class="opt-v">${Math.round(SND.vol*100)} %</b></div>
  <input type="range" id="vol" min="0" max="100" step="5" value="${Math.round(SND.vol*100)}" aria-label="${tx('opt.volume.aria')}">
  ${optSw('menuSnd',SND.on,tx('opt.son'),tx('opt.son.d'))}${optSw('menuVoice',SND.voice,tx('opt.comm'),tx('opt.comm.d'))}${optSw('menuMus',MUS.on,tx('opt.mus'),tx('opt.mus.d'))}${optSw('menuUi',SND.uiOn,tx('opt.ui'),tx('opt.ui.d'))}</div>
  <div><div class="small mute" style="margin-bottom:6px">${tx('opt.style')}</div>${seg2('menuSty',MSTY.map(x=>[x[0],x[1]]),MUS.sty)}</div>`}
function optModal(){modal(`<div class="opt" style="padding:20px 22px;position:relative;display:grid;gap:16px"><button class="btn g s" data-a="close" style="position:absolute;top:14px;right:14px">${tx('opt.fermer')}</button><h2>${ic('gear',22)} ${tx('acc.parametres')}</h2>${optHtml()}</div>`)}
const gearBtn=s=>`<button type="button" class="btn g${s?' s':''}" data-a="optModal" title="Paramètres" aria-label="Paramètres">${ic('gear',s?16:18)}</button>`;

/* Actions des boutons de cet écran (attribut data-a), lancées par le clic commun de js/demarrage.js (#268). */
Object.assign(ACTIONS,{
  optModal:()=>optModal(),
  menuSnd:()=>{SND.init();SND.set(!SND.on);optRf()},
  optT:({v})=>{UI.optT=v;optRf()},
  langue:({v})=>{langueChoisir(v);if($('#modal').innerHTML)optModal();render()},
  ecran:({v})=>setPlein(v==='plein'),
  menuSty:({v})=>{SND.init();MUS.on||MUS.set(true);MUS.setSty(v);optRf()},
  menuMus:()=>{SND.init();MUS.set(!MUS.on);optRf()},
  menuVoice:()=>{SND.setVoice(!SND.voice);optRf()},
  menuUi:()=>{SND.setUi(!SND.uiOn);optRf()},
  clips:()=>{SND.init();clipsView()},
  clipDel:async({v})=>{await CLIPS.del(+v);clipsView()},
  clipTry:({v})=>{SND.init();CLIPS.stop();CLIPS.play('#'+v,9)}
});
