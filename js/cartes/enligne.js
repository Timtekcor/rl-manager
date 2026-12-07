/* RL Manager · jeu en ligne du mode Cartes (Supabase, offre gratuite).
   Étape 6 du plan : chaque joueur se connecte en anonyme, publie son équipe (code RLMC1 + note, chimie, division),
   et affronte en division les équipes publiées par les autres managers (jouées par l'ordinateur).
   Sans réseau ou sans la base, le jeu repasse tout seul sur les adversaires de l'ordinateur.
   La clé ci-dessous est la clé « publishable » : elle est faite pour être publique (les droits sont dans supabase/schema.sql). */
const SUPA={url:'https://acdaniyoqzgcaltowjuw.supabase.co',cle:'sb_publishable_Pd6isVK_4M9h2nwmAZMnMQ_JQBZ9fVt',lib:'https://cdn.jsdelivr.net/npm/@supabase/supabase-js@2'};
const EL={etat:'off',cli:null,uid:null,p:null,pub:0,essai:null,n:0};
/* accord du joueur (#314, docs/JURIDIQUE.md J7) : sans « oui » explicite, aucune connexion au serveur ; la note est docs/CONFIDENTIALITE.md */
const elOk=()=>{try{return localStorage.getItem('rlm_enligne_ok')==='1'}catch(e){return false}};
const elDispo=()=>!!(SUPA.url&&SUPA.cle)&&EL.etat!=='err'&&elOk();
function elCharger(){if(!elOk())return Promise.reject(new Error('jeu en ligne non accepté'));if(EL.p)return EL.p;EL.etat='attente';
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
const elEtatTxt=()=>!elOk()?'Jeu en ligne désactivé : vos adversaires sont joués par l’ordinateur.':EL.etat==='on'?'En ligne : vos adversaires de division sont les équipes d’autres managers quand il y en a.':EL.etat==='attente'?'Connexion au jeu en ligne…':EL.etat==='err'?'Hors ligne : adversaires de l’ordinateur.':'Jeu en ligne prêt : il se connecte à l’ouverture de l’onglet.';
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
function lvFermer(tard){clearTimeout(LV.tm);const ch=LV.ch,f=()=>{try{EL.cli.removeChannel(ch)}catch(e){}};if(ch){if(tard)setTimeout(f,1500);else f()}Object.assign(LV,{ch:null,code:null,role:null,etat:null,go:null,lance:0})}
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
  else if((p.t==='pas'||p.t==='ici')&&LV.etat==='match'&&CX.m&&CX.m.lk&&!CX.m.res)lkRecu(CX.m,p);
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
/* ---------- consignes pendant le match en direct (étape 9) ----------
   Les deux écrans font tourner le même moteur avec la même graine : une consigne doit tomber à la même action des deux
   côtés, sinon les matchs divergent. L'hôte décide : avant chaque action i, il range les consignes reçues (les siennes et
   celles de l'invité) à l'action i et envoie le journal complet (« pas », n = i). L'invité ne joue l'action i qu'une fois
   le « pas » i reçu, applique les consignes rangées à i, puis dit où il en est (« ici », avec ses demandes en attente).
   L'hôte attend l'invité s'il a plus de LK_AV actions de retard ; l'invité en retard accélère (×2, ×4). Chacun renvoie
   son dernier message toutes les 2 s ; sans nouvelles de l'autre pendant LK_TO, on continue seul. */
const LK_AV=2,LK_TO=8000,LK_PING=2000,LK_TAC={tempo:[0,1,2],press:[0,1,2],boost:[0,1,2],demo:[0,1,2],style:['pass','mix','solo','aer','long']};
function lkInit(m){m.lk={hote:!m.moi,i:0,hn:-1,gn:0,log:[],q:[],dem:[],vus:{},id:0,vu:Date.now(),env:0,dern:null,att:0,seul:0}}
/* garde seulement des réglages connus : un message trafiqué ne peut rien glisser d'autre dans le moteur */
function lkPropre(p){const o={};if(p&&typeof p==='object')for(const k in LK_TAC)if(LK_TAC[k].includes(p[k]))o[k]=p[k];return Object.keys(o).length?o:null}
function lkEnv(m,p){m.lk.dern=p;m.lk.env=Date.now();lvEnv(p)}
function lkDemande(m,p){const k=m.lk,id=(k.hote?'h':'g')+(++k.id);p=lkPropre(p);if(!p)return;
  if(k.hote)k.q.push([0,p,id]);else{k.dem.push([id,p]);lkEnv(m,{t:'ici',n:k.i,d:k.dem})}}
function lkRecu(m,p){const k=m.lk;k.vu=Date.now();
  if(k.hote&&p.t==='ici'){const n=+p.n;if(Number.isFinite(n))k.gn=Math.max(k.gn,n);for(const [id,x] of (Array.isArray(p.d)?p.d:[]).slice(0,20)){const q=lkPropre(x);if(typeof id==='string'&&!k.vus[id]&&q){k.vus[id]=1;k.q.push([1,q,id])}}
    if(k.seul&&k.gn>=k.i-LK_AV)k.seul=0}
  else if(!k.hote&&p.t==='pas'&&Array.isArray(p.c)){const n=+p.n;if(Number.isFinite(n)&&n>=k.hn&&p.c.length>=k.log.length){k.hn=n;k.log=p.c.filter(Array.isArray)}if(p.fin)k.fin=1;
    const ids=new Set(k.log.map(x=>x[3]));k.dem=k.dem.filter(x=>!ids.has(x[0]));if(k.seul&&k.hn>=k.i)k.seul=0}}
/* juste avant l'action i (k.i) : l'hôte fixe les consignes en attente, l'invité applique celles que l'hôte a rangées à i */
function lkAvant(m){const k=m.lk,i=k.i;
  if(k.hote){for(const [side,p,id] of k.q){k.log.push([i,side,p,id]);cApplique(m,side,p)}k.q=[];lkEnv(m,{t:'pas',n:i,c:k.log})}
  else for(const [at,side,p] of k.log)if(at===i){const q=lkPropre(p);if(q&&(side===0||side===1))cApplique(m,side,q)}
  k.i++;if(!k.hote)lkEnv(m,{t:'ici',n:k.i,d:k.dem})}
/* peut-on jouer l'action suivante ? */
function lkPret(m){const k=m.lk;if(k.seul)return true;const t=Date.now();
  if(k.hote?k.gn>=k.i-LK_AV:k.hn>=k.i){k.att=0;return true}
  if(!k.att)k.att=t;if(t-k.vu>LK_TO&&t-k.att>LK_TO){k.seul=1;k.att=0;toast(k.hote?'Votre adversaire ne répond plus : le match continue sans l’attendre.':'L’hôte ne répond plus : le match continue sans ses consignes.');return true}return false}
/* l'invité en retard sur l'hôte accélère pour le rattraper */
function lkRattrape(m){const k=m.lk;if(k.hote||k.seul)return 1;const r=k.hn-k.i;return r>=8?4:r>=4?2:1}
function lkPing(m){const k=m.lk;if(k.dern&&Date.now()-k.env>LK_PING)lkEnv(m,k.dern)}
/* fin du match : on libère l'autre (l'hôte donne son nombre total d'actions, l'invité dit de ne plus l'attendre) */
function lkFin(m){const k=m.lk;lkEnv(m,k.hote?{t:'pas',n:k.i,c:k.log,fin:1}:{t:'ici',n:1e9,d:[]})}
/* bouton et fenêtre de l'accord */
const elAccordHtml=()=>elOk()?`<button class="btn g s" data-a="elRetirer">Désactiver le jeu en ligne</button>`:`<button class="btn s" data-a="elAccord">Activer le jeu en ligne</button>`;
const EL_NOTE=`<p class="small">Hors ligne, rien ne quitte votre appareil. En ligne (divisions, classement, match avec un ami), le jeu envoie :</p>
<ul class="small"><li>un identifiant anonyme créé pour votre appareil, le pseudo que vous choisissez, le code de votre équipe de cartes, sa note, votre division et vos résultats ;</li>
<li>à Supabase, le service qui héberge la base du jeu (il voit l’adresse IP de connexion) ;</li>
<li>pour que d’autres joueurs affrontent votre équipe et voient votre pseudo, votre note, votre division et vos résultats, tant que votre équipe est publiée.</li></ul>
<p class="small">Vous pouvez retirer votre accord à tout moment avec « Désactiver le jeu en ligne ». Pour faire effacer vos données, ouvrez un ticket sur la page GitHub du jeu. Ne mettez pas votre vrai nom dans votre pseudo ; si vous avez moins de 15 ans, demandez à un parent avant de jouer en ligne.</p>`;
Object.assign(ACTIONS,{
  elAccord:()=>modal(`<div style="padding:20px 22px;display:grid;gap:12px;max-width:560px"><h2>Jouer en ligne ?</h2>${EL_NOTE}<div class="row" style="gap:8px;justify-content:flex-end"><button class="btn g" data-a="close">Non merci</button><button class="btn b" data-a="elAccepter">J’accepte</button></div></div>`),
  elAccepter:()=>{try{localStorage.setItem('rlm_enligne_ok','1')}catch(e){}EL.etat='off';EL.p=null;modal('');render()},
  elRetirer:()=>{try{localStorage.setItem('rlm_enligne_ok','0')}catch(e){}try{lvFermer()}catch(e){}try{if(EL.cli)EL.cli.auth.signOut()}catch(e){}
    Object.assign(EL,{etat:'off',p:null,cli:null,uid:null,cls:null,essai:null});if(CS&&CS.adv&&CS.adv.enligne){CS.adv=null;cSave()}render()}});
window.ENLIGNE={SUPA,EL,LV,lvRecu,lk:{AV:LK_AV,TO:LK_TO},charger:elCharger,publier:elPublier,adversaire:elAdversaire,classement:elClassement};
