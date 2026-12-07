/* RL Manager · Mode Cartes : actions des boutons et du clavier.
   Partie « cartes » : voir docs/ORGANISATION.md. Scripts classiques chargés dans l'ordre par index.html. */
/* ---------- actions ---------- */
document.addEventListener('click',e=>{const el=e.target.closest('[data-x]');if(!el||UI.menu!=='multi')return;const a=el.dataset.x,v=el.dataset.v;
  const H={
    retour:()=>{UI.menu='main';CX.tab='equipe';render()},
    tab:()=>{CX.tab=v;render();const b=document.querySelector('.kx-tabs .on');if(b)b.focus({preventScroll:true})},
    acheter:()=>cBuy(v),
    ouvrir:()=>{const id=CS.sac.splice(+v,1)[0];if(id)cOuvrir(id)},
    vite:()=>{if(CX.open){clearTimeout(CX.open.tm);CX.open.step=9;render()}},
    fermer:()=>{if(window.PACKFX)PACKFX.ferme();CX.open=null;render()},
    auto:()=>{cAuto(false);cSave();render();toast('Équipe composée avec vos meilleures cartes.')},
    sty:()=>{CS.sty=v;cSave();render()},
    choix:()=>cChoixModal(v),
    pose:()=>{const u=el.dataset.u;if(v[0]==='p'&&v.length===2){const i=+v[1],j=CS.eq.p.indexOf(u);if(j>=0)CS.eq.p[j]=CS.eq.p[i];CS.eq.p[i]=u}else CS.eq.s[v]=u;const c=cU(u);if(c)c.nw=0;cSave();modal('');render()},
    filtre:()=>{CX.f=v;render()},
    fiche:()=>cFiche(v),
    vendre:()=>{const c=cU(v);if(!c)return;if([...CS.eq.p,...Object.values(CS.eq.s)].includes(v)){toast('Cette carte est dans votre équipe.');return}const g=cVal(c);CS.col=CS.col.filter(x=>x.u!==v);CS.cr+=g;cSave();modal('');render();toast(`Carte vendue : +${g.toLocaleString('fr-FR')} crédits.`)},
    jouer:()=>{SND.init();cMatch(CS.adv||(CS.adv=cAdv(CS.div)),'div',v==='divd')},
    code:()=>{const c=cCode();const ta=$('#kxCode');navigator.clipboard?.writeText(c).then(()=>toast('Code d’équipe copié : envoyez-le à votre ami.'),()=>{if(ta){ta.value=c;ta.select()}toast('Copie bloquée : le code est dans le champ.')})},
    ami:()=>{const o=cDecode(($('#kxCode')||{}).value);if(!o){toast('Code d’équipe invalide.');return}SND.init();cMatch(o,'ami',false)},
    cam:()=>{G3.cam3=v;G3.camHold=0;el.parentElement.querySelectorAll('button').forEach(b=>b.classList.toggle('on',b===el))},
    vitesse:()=>{if(CX.m){CX.m.speed=CX.speed=+v}el.parentElement.querySelectorAll('button').forEach(b=>b.classList.toggle('on',b===el))},
    finir:()=>cFin(),
    draft:()=>{if(v==='entrer')cDraftEntrer();else{const a=cDraftAdv();if(!a){render();return}SND.init();cMatch(a,'draft',v==='direct',cDraftSide())}},
    dpick:()=>cDraftPrendre(+v),
    evo:()=>{if(!CS.evo)cEvoChoix(v)},
    evodebut:()=>cEvoDebut(v,el.dataset.u),
    evostop:()=>{CS.evo=null;cSave();render();toast('Évolution abandonnée.')},
    coupe:()=>{if(v==='entrer')cCupEntrer();else{cTick();const a=cCupAdv();if(!a){render();return}SND.init();cMatch(a,'coupe',v==='direct')}},
    tacp:()=>cTacOuvre(),
    cons:()=>{const k=el.dataset.k;cConsigne(CX.m,k,k==='demo'?+v:v)},
    recup:()=>cRecup(),
    salon:()=>{if(typeof lvCreer==='function')lvCreer()},
    rejoindre:()=>{const c=(($('#kxSalon')||{}).value||'').trim().toUpperCase();if(!/^[A-Z0-9]{4}$/.test(c)){toast('Le code du salon a 4 caractères.');return}if(typeof lvRejoindre==='function')lvRejoindre(c)},
    salonx:()=>{if(typeof lvFermer==='function')lvFermer();render()},
    defi:()=>{const d=CDEF.find(x=>x.id===v);if(!d||!cDefDispo(d))return;CX.def={id:v,sel:[null,null,null]};render()},
    defretour:()=>{CX.def=null;render()},
    defchoix:()=>cDefChoix(+v),
    defpose:()=>{CX.def.sel[+v]=el.dataset.u;modal('');render()},
    defauto:()=>{const d=CDEF.find(x=>x.id===CX.def.id),r=cDefAuto(d);if(r){CX.def.sel=r;render()}else toast('Pas assez de cartes hors de votre équipe pour ce défi.')},
    defvalider:()=>cDefValider(),
    apres:()=>{CX.view='hub';CX.m=null;CX.tab='jouer';render()}};
  (H[a]||(()=>{}))()});
document.addEventListener('keydown',e=>{if(UI.menu!=='multi'||$('#modal').innerHTML||e.ctrlKey||e.metaKey||e.altKey)return;
  if(e.key==='Enter'&&e.target.matches('[data-x][role=button]')){e.preventDefault();e.target.click();return}
  if(e.key==='Escape'){if(CX.open&&CX.open.step==='fx'){if(!PACKFX.passe()){PACKFX.ferme();CX.open=null;render()}}else if(CX.open){CX.open.step<3?(clearTimeout(CX.open.tm),CX.open.step=9):CX.open=null;render()}else if(CX.view==='match'){const t=$('#cxTac');if(t&&!t.hidden)cTacOuvre(false);else if(!(CX.m&&CX.m.lk))cFin()}else if(CX.view==='fin'){CX.view='hub';CX.m=null;render()}else if(CX.def&&CX.tab==='defis'){CX.def=null;render()}else{UI.menu='main';render()}return}
  if(CX.view==='match'&&CX.m&&!CX.m.res&&!/INPUT|TEXTAREA/.test(e.target.tagName)){const m=CX.m;
    if(e.key==='t'||e.key==='T'){e.preventDefault();cTacOuvre();return}
    if(e.key==='ArrowLeft'||e.key==='ArrowRight'){e.preventDefault();const i=CPLAN.findIndex(x=>x[0]===m.vis.plan)+(e.key==='ArrowRight'?1:-1);if(CPLAN[i]){cConsigne(m,'plan',CPLAN[i][0]);toast('Plan de jeu : '+CPLAN[i][1].toLowerCase()+'.')}return}}
  if(CX.view==='hub'&&!CX.open&&!/INPUT|TEXTAREA/.test(e.target.tagName)&&/^[1-6]$/.test(e.key)){CX.tab=['equipe','packs','defis','collec','jouer','obj'][+e.key-1];render()}},true);
window.CARTES={get CS(){return cLoad()},pool:cPool,ouvrir:cOpen,equipe:cEquipe,auto:cAuto,adv:cAdv,code:cCode,decode:cDecode,match:cMatch,carte:cP,simule:cSimule,live:cMatchLive,consigne:cConsigne,coupe:{CQ,CCUP,rec:cCupRec,ouverte:cCupOuv},draft:{CDR,rec:cDraftRec},evo:{CEVO,dispo:cEvoDispo,debut:cEvoDebut,match:cEvoMatch},plans:CPLAN,tick:cTick,objEv:cObjEv,xp:cXp,defis:CDEF,defAuto:cDefAuto,recup:cRecup,monSide:cMonSide,advSide:cAdvSide};
