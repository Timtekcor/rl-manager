/* RL Manager · jeu en ligne du mode Cartes (Supabase, offre gratuite).
   Étape 6 du plan : chaque joueur se connecte en anonyme, publie son équipe (code RLMC1 + note, chimie, division),
   et affronte en division les équipes publiées par les autres managers (jouées par l'ordinateur).
   Sans réseau ou sans la base, le jeu repasse tout seul sur les adversaires de l'ordinateur.
   La clé ci-dessous est la clé « publishable » : elle est faite pour être publique (les droits sont dans supabase/schema.sql). */
const SUPA={url:'https://acdaniyoqzgcaltowjuw.supabase.co',cle:'sb_publishable_Pd6isVK_4M9h2nwmAZMnMQ_JQBZ9fVt',lib:'https://cdn.jsdelivr.net/npm/@supabase/supabase-js@2'};
const EL={etat:'off',cli:null,uid:null,p:null,pub:0,essai:null,n:0};
const elDispo=()=>!!(SUPA.url&&SUPA.cle)&&EL.etat!=='err';
function elCharger(){if(EL.p)return EL.p;EL.etat='attente';
  EL.p=new Promise((ok,ko)=>{if(window.supabase&&window.supabase.createClient)return ok();const s=document.createElement('script');s.src=SUPA.lib;s.onload=ok;s.onerror=()=>ko(new Error('bibliothèque Supabase introuvable'));document.head.appendChild(s)})
    .then(async()=>{EL.cli=window.supabase.createClient(SUPA.url,SUPA.cle,{auth:{persistSession:true,storageKey:'rlm-enligne'}});
      let s=(await EL.cli.auth.getSession()).data.session;
      if(!s){const r=await EL.cli.auth.signInAnonymously();if(r.error)throw r.error;s=r.data.session}
      EL.uid=s.user.id;EL.etat='on';return EL})
    .catch(e=>{EL.etat='err';EL.p=null;console.warn('Jeu en ligne indisponible :',e&&e.message||e);throw e});
  return EL.p}
/* publie (ou met à jour) l'équipe du joueur ; au plus une fois par minute sauf si force */
async function elPublier(force){if(!elDispo())return false;if(!force&&Date.now()-EL.pub<6e4)return false;EL.pub=Date.now();
  try{await elCharger();const e=cEquipe();if(!e.ok)return false;
    const row={user_id:EL.uid,pseudo:String(PROF.ps||'Manager').slice(0,16),code:cCode(),note:e.note,chimie:e.chT,division:CS.div,victoires:CS.st.w,defaites:CS.st.l,maj:new Date().toISOString()};
    if(!EL.v6)Object.assign(row,{palier:Math.min(999,CS.pal||0),pts_semaine:Math.min(999,CS.sem?CS.sem.pts:0),semaine:CS.sem?CS.sem.wk:0});
    let {error}=await EL.cli.from('equipes').upsert(row);
    /* base pas encore passée à l'étape 7 (colonnes absentes) : on publie sans le classement */
    if(error&&!EL.v6&&/palier|pts_semaine|semaine|column/i.test(error.message||'')){EL.v6=1;for(const k of ['palier','pts_semaine','semaine'])delete row[k];({error}=await EL.cli.from('equipes').upsert(row))}
    if(error)throw error;return true}catch(e){console.warn('Publication de l’équipe impossible :',e&&e.message||e);return false}}
/* cherche l'équipe d'un autre manager pour la division d ; renvoie un adversaire au format de cAdv, ou null */
async function elAdversaire(d){if(!elDispo())return null;
  try{await elCharger();const {data,error}=await EL.cli.rpc('adversaire',{p_div:d});if(error)throw error;if(!data||!data.length)return null;
    const r=data[0],o=cDecode(r.code);if(!o)return null;const h=[...String(r.user_id)].reduce((s,c)=>s*31+c.charCodeAt(0)>>>0,7)%360;
    return {...o,name:String(r.pseudo).slice(0,16),short:String(r.pseudo).slice(0,4).toUpperCase(),col:[`hsl(${h} 70% 52%)`,`hsl(${(h+30)%360} 60% 22%)`],enligne:1,uid:r.user_id}}
  catch(e){console.warn('Recherche d’adversaire en ligne impossible :',e&&e.message||e);return null}}
/* classement : les 50 meilleurs (division, puis palier, puis victoires) ; rafraîchi au plus toutes les 60 s */
async function elClassement(force){if(!elDispo())return null;if(!force&&EL.cls&&Date.now()-EL.cls.t<6e4)return EL.cls;
  try{await elCharger();const cols=EL.v6?'user_id,pseudo,division,victoires,defaites,note':'user_id,pseudo,division,palier,victoires,defaites,note';
    let b=EL.cli.from('equipes').select(cols).order('division',{ascending:true});if(!EL.v6)b=b.order('palier',{ascending:false});
    const {data,error}=await b.order('victoires',{ascending:false}).limit(50);if(error)throw error;
    EL.cls={t:Date.now(),rows:data||[],moi:(data||[]).findIndex(r=>r.user_id===EL.uid)};return EL.cls}
  catch(e){if(!EL.v6&&/palier|column/i.test(e&&e.message||'')){EL.v6=1;return elClassement(true)}console.warn('Classement en ligne indisponible :',e&&e.message||e);return null}}
/* appelé par l'onglet Jouer : publie l'équipe et remplace l'adversaire de l'ordinateur par une vraie équipe si possible */
function elJouer(){if(!elDispo())return;elPublier(false);
  if(!EL.cls||Date.now()-EL.cls.t>=6e4){const t0=EL.cls&&EL.cls.t;elClassement(false).then(c=>{if(c&&c.t!==t0&&UI.menu==='multi'&&CX.tab==='jouer'&&CX.view==='hub')render()})}const a=CS.adv;if(!a||a.enligne||EL.essai===a)return;EL.essai=a;
  elAdversaire(CS.div).then(o=>{if(!o||CS.adv!==a)return;CS.adv=o;cSave();if(UI.menu==='multi'&&CX.tab==='jouer'&&CX.view==='hub')render()})}
const elEtatTxt=()=>EL.etat==='on'?'En ligne : vos adversaires de division sont les équipes d’autres managers quand il y en a.':EL.etat==='attente'?'Connexion au jeu en ligne…':EL.etat==='err'?'Hors ligne : adversaires de l’ordinateur.':'Jeu en ligne prêt : il se connecte à l’ouverture de l’onglet.';
/* encadré « Classement en ligne » de l'onglet Jouer */
function elClsHtml(){const c=EL.cls;if(!c)return EL.etat==='err'?'':'<p class="tiny mute">Chargement du classement…</p>';if(!c.rows.length)return '<p class="tiny mute">Personne n’est encore classé : soyez le premier !</p>';
  const L=c.rows.slice(0,10).map((r,i)=>`<li class="${r.user_id===EL.uid?'moi':''}"><span class="kx-rk">${i+1}</span><b>${esc(r.pseudo)}</b><span>${r.division>0?'Div. '+r.division:'Élite'}${r.palier!=null?' · pal. '+(r.division>0?r.palier+1:r.palier):''}</span><span class="tiny mute">${r.victoires} V · ${r.defaites} D</span></li>`).join('');
  return `<ol class="kx-cls">${L}</ol><p class="tiny mute">${c.moi>=0?`Vous êtes ${c.moi+1}${c.moi?'e':'er'} sur ${c.rows.length}${c.rows.length>=50?' (top 50)':''}.`:'Vous n’êtes pas encore dans le top 50.'}</p>`}
/* ---------- match en direct (étape 8) : salon à code, canal « broadcast » de Supabase Realtime ----------
   L'hôte crée un salon (code de 4 caractères) ; l'invité tape le code et envoie son équipe (« salut », répété tant que
   l'hôte n'a pas répondu) ; l'hôte répond « go » avec son équipe, la graine et le délai ; les deux lancent le même match.
   Aucune donnée n'est stockée : le canal ne sert qu'à se retrouver. */
const LV={ch:null,code:null,role:null,etat:null,tm:0,delai:3500};
const lvPs=()=>String(PROF.ps||'Manager').slice(0,16);
function lvFermer(){clearTimeout(LV.tm);if(LV.ch){try{EL.cli.removeChannel(LV.ch)}catch(e){}}Object.assign(LV,{ch:null,code:null,role:null,etat:null,go:null,lance:0})}
async function lvOuvrir(code,role){lvFermer();if(!cEquipe().ok){toast('Il faut 3 joueurs dans votre équipe.');return false}
  LV.code=code;LV.role=role;LV.etat='connexion';render();
  try{await elCharger();const ch=LV.ch=EL.cli.channel('rlm-salon-'+code,{config:{broadcast:{self:false,ack:false}}});
    ch.on('broadcast',{event:'m'},({payload})=>lvRecu(payload||{}));
    await new Promise((ok,ko)=>{const t=setTimeout(()=>ko(new Error('délai dépassé')),12e3);ch.subscribe(st=>{if(st==='SUBSCRIBED'){clearTimeout(t);ok()}else if(st==='CHANNEL_ERROR'||st==='TIMED_OUT'){clearTimeout(t);ko(new Error(st))}})});
    if(LV.ch!==ch)return false;LV.etat='attente';
    if(role==='invite'){LV.icode=cCode();const env=()=>{if(LV.ch===ch&&LV.etat==='attente'){lvEnv({t:'salut',code:LV.icode,ps:lvPs()});LV.tm=setTimeout(env,1500)}};env()}
    render();return true}
  catch(e){console.warn('Salon en direct impossible :',e&&e.message||e);lvFermer();toast('Connexion au salon impossible. Réessayez.');render();return false}}
function lvEnv(p){if(LV.ch)LV.ch.send({type:'broadcast',event:'m',payload:p})}
function lvRecu(p){
  if(LV.role==='hote'&&p.t==='salut'&&p.code){
    if(!LV.go){if(!cDecode(p.code))return;LV.go={t:'go',hcode:cCode(),hps:lvPs(),icode:p.code,ips:String(p.ps||'Invité').slice(0,16),seed:Math.floor(Math.random()*2147483646)+1,dans:LV.delai}}
    if(p.code===LV.go.icode){lvEnv(LV.go);if(!LV.lance){LV.lance=1;LV.etat='go';lvLancer(LV.go,0,LV.delai)}}}
  else if(LV.role==='invite'&&p.t==='go'&&p.icode===LV.icode&&!LV.lance){LV.lance=1;clearTimeout(LV.tm);LV.etat='go';lvLancer(p,1,Math.max(0,(p.dans||LV.delai)-250))}}
function lvLancer(g,moi,dans){const adv=moi?g.hps:g.ips;toast(`Match en direct contre ${adv} : coup d’envoi dans ${Math.round(dans/1000)} s.`);render();
  setTimeout(()=>{if(LV.etat!=='go')return;LV.etat='match';cMatchLive({hcode:g.hcode,icode:g.icode,hps:g.hps,ips:g.ips,seed:g.seed,moi})},dans)}
function lvCreer(){const A='ABCDEFGHJKLMNPQRSTUVWXYZ23456789';let c='';for(let i=0;i<4;i++)c+=A[Math.floor(Math.random()*A.length)];return lvOuvrir(c,'hote')}
const lvRejoindre=c=>lvOuvrir(c,'invite');
function lvHtml(){if(LV.etat==='connexion')return `<p class="small">Connexion au salon ${esc(LV.code)}…</p><button class="btn g s" data-x="salonx">Annuler</button>`;
  if(LV.etat==='attente'&&LV.role==='hote')return `<div class="kx-salon"><span class="tiny mute">Code du salon</span><b>${esc(LV.code)}</b><span class="small">Donnez ce code à votre ami. Le match commence dès qu’il le tape.</span></div><button class="btn g s" data-x="salonx">Fermer le salon</button>`;
  if(LV.etat==='attente')return `<p class="small">Salon ${esc(LV.code)} : en attente de l’hôte…</p><button class="btn g s" data-x="salonx">Annuler</button>`;
  if(LV.etat==='go')return `<p class="small good">Adversaire trouvé : le match va commencer.</p>`;
  return `<p class="small mute">Vous et un ami regardez le même match au même moment, chacun sur son écran.</p>
  <div class="row"><button class="btn" data-x="salon">${ic('play',16)} Créer un salon</button><input id="kxSalon" maxlength="4" placeholder="Code" aria-label="Code du salon" class="kx-salin"><button class="btn g" data-x="rejoindre">Rejoindre</button></div>`}
window.ENLIGNE={SUPA,EL,LV,lvRecu,charger:elCharger,publier:elPublier,adversaire:elAdversaire,classement:elClassement};
