/* RL Manager · Rubrique Bureau : Messages.
   Partie « ecrans » : voir docs/ORGANISATION.md. Scripts classiques chargés dans l'ordre par index.html. */
/* ---------- Messages (#151) : boîte de réception en deux colonnes, filtres par rubrique, actions dans le message ---------- */
const MSGI={Actu:'world',Offre:'swap','Compétition':'comp',Mercato:'squad',Finances:'fin','Équipe':'heart',Info:'mail'};
/* rubriques et expéditeurs : valeurs internes en français (filtres, sauvegardes), textes affichés par tx() */
const MSGC={Actu:'actu',Offre:'offre',Urgent:'urgent',Fatigue:'fatigue',Contrat:'contrat',Contrats:'contrats','Compétition':'comp',Mercato:'mercato',Finances:'fin','Équipe':'equipe',Info:'info'};
const MSGW={Coach:'coach','Rédaction':'redac','Propriétaire':'proprio','Directeur sportif':'ds','Analyste':'analyste','Manager commercial':'commercial','Préparateur':'prep','Direction':'direction'};
const msgCatNom=c=>MSGC[c]?tx('msg.cat.'+MSGC[c]):c,msgDeNom=w=>MSGW[w]?tx('msg.de.'+MSGW[w]):w;
const MSGF=['tous','nl','Offre','Mercato','Compétition','Équipe','Finances','Actu'];
const msgFNom=k=>k==='tous'?tx('msg.f.tous'):k==='nl'?tx('msg.f.nl'):k==='Offre'?tx('msg.f.offres'):k==='Actu'?tx('msg.f.actu'):msgCatNom(k);
const msgOffre=m=>m.act&&m.act.type==='offer'&&!m.act.done;
function msgListe(){const f=UI.msgF||'tous';return S.inbox.filter(m=>f==='tous'||(f==='nl'?!m.read:msgWho(m)[2]===f))}
function msgOuvrir(id){const m=S.inbox.find(x=>x.id===id);if(!m)return;UI.msgSel=id;if(!m.read){m.read=true;save()}}
function msgPas(d){const L=msgListe();if(!L.length)return;const i=L.findIndex(m=>m.id===UI.msgSel);const n=L[Math.max(0,Math.min(L.length-1,i<0?0:i+d))];msgOuvrir(n.id);render();const el=document.querySelector(`.bl [data-id="${n.id}"]`);if(el){el.focus({preventScroll:true});el.scrollIntoView({block:'nearest'})}}
function msgLiens(c){return ({Mercato:['rec','squad'],Offre:['squad'],'Compétition':['comp'],'Équipe':['train','squad'],Finances:['fin'],Actu:['world']})[c]||[]}
function vMsg(){const L=msgListe(),nl=nonLus();
  if(!L.some(m=>m.id===UI.msgSel)&&L.length)msgOuvrir(L[0].id);
  const m=S.inbox.find(x=>x.id===UI.msgSel&&L.includes(x));
  const cpt=k=>k==='tous'?S.inbox.length:k==='nl'?nl:S.inbox.filter(x=>msgWho(x)[2]===k).length;
  const ligne=x=>{const w=msgWho(x);return `<button class="bm ${x.read?'':'nl'} ${m&&x.id===m.id?'on':''}" data-a="msgOpen" data-id="${x.id}" aria-current="${m&&x.id===m.id}"><span class="bi" style="--mc:${w[1]}">${ic(MSGI[w[2]]||'mail',16)}</span><span class="bt"><span class="row"><b>${esc(x.title)}</b><span class="sp"></span><small>${tx('msg.date',{s:x.s,n:x.w+1})}</small></span><span class="row"><span class="tag" style="--mc:${w[1]}">${msgCatNom(w[2])}</span><small class="ell">${esc(msgDeNom(w[0]))}${msgOffre(x)?' · '+tx('msg.reponse'):''}</small></span></span></button>`};
  const lect=m?(()=>{const w=msgWho(m);return `<article class="bl-lect" aria-live="polite"><div class="row"><span class="tag" style="--mc:${w[1]}">${ic(MSGI[w[2]]||'mail',14)} ${msgCatNom(w[2])}</span><span class="sp"></span><span class="tiny mute">${tx('msg.datelong',{s:m.s,n:m.w+1})}</span></div>
    <div class="bl-de"><span class="bi" style="--mc:${w[1]}">${ic(MSGI[w[2]]||'mail',20)}</span><div><div class="tiny mute">${tx('msg.de')}</div><b>${esc(msgDeNom(w[0]))}</b></div></div>
    <h2>${esc(m.title)}</h2><p class="bl-corps">${esc(m.body)}</p>
    ${m.act&&m.act.type==='mgrCtr'?(m.act.done?`<div class="tiny mute">${tx('msg.traitee')}</div>`:`<div class="bl-offre"><div><div class="tiny mute">${tx('msg.prolong',{n:m.act.dur})}</div><b class="d">${tx('msg.parmois',{s:String(m.act.sal).replace('.',',')})}</b></div><span class="sp"></span>${mgrBtns(m)}</div>`):''}
    ${msgOffre(m)?`<div class="bl-offre"><div><div class="tiny mute">${tx('msg.transfert')}</div><b class="d">${keur(m.act.fee)}</b></div><span class="sp"></span><button class="go" data-a="offerYes" data-id="${m.id}">${tx('msg.accepter')}</button><button class="btn g" data-a="offerNo" data-id="${m.id}">${tx('msg.refuser')}</button></div>`:m.act&&m.act.type==='offer'?`<div class="tiny mute">${tx('msg.traitee')}</div>`:''}
    <div class="row bl-act">${msgLiens(w[2]).map(k=>`<button class="btn g s" data-a="tab" data-v="${k}">${tx('msg.ouvrir',{n:tx('onglet.'+k)})} ${ic('arrow',14)}</button>`).join('')}<span class="sp"></span><button class="btn g s" data-a="msgNonLu" data-id="${m.id}">${tx('msg.nonlu')}</button></div></article>`})():`<div class="bl-lect vide">${ic('mail',36)}<p>${UI.msgF&&UI.msgF!=='tous'?tx('msg.aucun.filtre'):tx('msg.aucun')}</p></div>`;
  return `${ph(tx('onglet.msg'),tx('msg.compte',{n:S.inbox.length})+' · '+tx(nl>1?'msg.nonlus':'msg.nonlu1',{n:nl}),nl?`<button class="btn g s" data-a="msgTousLus">${tx('msg.touslus')}</button>`:'')}
  <div class="bf" role="toolbar" aria-label="${tx('msg.filtrer')}">${MSGF.map(k=>{const n=msgFNom(k);const c=cpt(k);return c||k==='tous'?`<button class="${(UI.msgF||'tous')===k?'on':''}" data-a="msgF" data-v="${k}">${n}<span>${c}</span></button>`:''}).join('')}</div>
  <div class="boite"><div class="bl" role="group" aria-label="${tx('onglet.msg')}">${L.map(ligne).join('')||`<p class="mute" style="padding:16px">${tx('msg.aucun')}</p>`}</div>${lect}</div>`}

/* Actions des boutons de cet écran (attribut data-a), lancées par le clic commun de js/demarrage.js (#268). */
Object.assign(ACTIONS,{
  msgVoir:({id})=>{msgOuvrir(id);allerA('msg')},
  msgOpen:({id})=>{msgOuvrir(id);render();const el=document.querySelector(`.bl [data-id="${id}"]`);if(el)el.focus({preventScroll:true})},
  msgF:({v})=>{UI.msgF=v;UI.msgSel=null;render()},
  msgNonLu:({id})=>{const m=S.inbox.find(x=>x.id===id);if(m){m.read=false;save();render()}},
  msgTousLus:()=>{S.inbox.forEach(m=>{m.read=true});save();render()},
  read:({id})=>{const m=S.inbox.find(x=>x.id===id);if(m&&!m.read){m.read=true;save();render()}}
});
