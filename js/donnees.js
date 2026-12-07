/* RL Manager · Outils, données du jeu (attributs, rôles, calendrier, gains) et calculs sur les joueurs.
   Scripts classiques chargés dans l'ordre par index.html (pas de modules : le jeu s'ouvre aussi en double-cliquant index.html). */
const KEY='rlm-save-v1';
let S=null,seed=(Date.now()%2147480000)+11;
const rnd=()=>(seed=seed*16807%2147483647)/2147483647;
const ri=(a,b)=>a+Math.floor(rnd()*(b-a+1));
const pick=a=>a[Math.floor(rnd()*a.length)];
const gauss=()=>(rnd()+rnd()+rnd()-1.5)*2;
const clamp=(v,a,b)=>v<a?a:v>b?b:v;
const sig=x=>1/(1+Math.exp(-x));
const avg=a=>a.length?a.reduce((s,x)=>s+x,0)/a.length:0;
const esc=s=>String(s).replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
const eur=n=>Math.round(n).toLocaleString('fr-FR')+' €';
const keur=n=>Math.abs(n)>=1e6?(n/1e6).toLocaleString('fr-FR',{maximumFractionDigits:1})+' M€':Math.abs(n)>=1e3?(n/1e3).toLocaleString('fr-FR',{maximumFractionDigits:1})+' k€':Math.round(n)+' €';
const $=s=>document.querySelector(s);

/* ---------- data ---------- */
const ATTR=[['aer','Contrôle aérien','m'],['dri','Dribble','m'],['tir','Frappe','m'],['kic','Kickoff','m'],['vit','Vitesse d’exécution','m'],['fla','Mécaniques avancées','m'],
['rot','Rotation','j'],['bst','Gestion du boost','j'],['lec','Lecture du jeu','j'],['pas','Passes','j'],['def','Défense','j'],['dem','Démos','j'],
['sgf','Sang-froid','x'],['com','Communication','x'],['ada','Adaptabilité','x'],['cst','Constance','x'],['pro','Professionnalisme','x'],['end','Endurance','x']];
const AK=ATTR.map(a=>a[0]);
const GRP={m:'Mécanique',j:'Jeu',x:'Mental'};
const GW={aer:1.4,dri:1,tir:1.2,kic:.5,vit:1.2,fla:.6,rot:1.3,bst:1,lec:1.3,pas:1,def:1.2,dem:.5,sgf:.8,com:.6,ada:.5,cst:.8,pro:.3,end:.3};
const ROLES={PM:{n:'Playmaker',w:{dri:3,pas:3,lec:2,vit:2,aer:1,rot:1}},FI:{n:'Finisseur',w:{tir:3,aer:3,sgf:2,vit:1,fla:1}},AN:{n:'Ancre défensive',w:{def:3,rot:3,cst:2,lec:2,bst:1}},EL:{n:'Électron libre',w:{dem:3,bst:3,vit:2,kic:1,aer:1}},PO:{n:'Polyvalent',w:{rot:2,ada:2,lec:2,aer:1,tir:1,def:1,pas:1}}};
const RK=Object.keys(ROLES);
const TRAITS=['Démo dès le kickoff','Joue tout en l’air','Leader vocal','Tireur de loin','Gardien né','Voleur de boost','Joueur de grands matchs','Sujet au tilt','Bourreau de travail','Créatif imprévisible'];
const REG={EU:{n:'Europe',str:1,teams:16,nat:['FR','DE','ES','GB','NL','DK','IT','PL','SE','BE','PT','NO']},NA:{n:'Amérique du Nord',str:.97,teams:16,nat:['US','US','US','CA']},SAM:{n:'Amérique du Sud',str:.9,teams:12,nat:['BR','BR','AR','CL']},MENA:{n:'MENA',str:.89,teams:8,nat:['SA','MA','AE','EG','KW']},OCE:{n:'Océanie',str:.82,teams:8,nat:['AU','AU','NZ']},APAC:{n:'Asie-Pacifique',str:.78,teams:8,nat:['JP','KR','SG','TH']},SSA:{n:'Afrique subsaharienne',str:.72,teams:8,nat:['ZA','ZA','NG','KE']}};
const QUOTA={EU:5,NA:4,SAM:2,MENA:2,OCE:1,APAC:1,SSA:1};
const CAL=['Intersaison','Intersaison','Open 1','Entraînement','Open 2','Entraînement','Open 3','Open 2c2','Major 1','Mercato','Open 4','Entraînement','Open 5','Open 1c1','Open 6','Entraînement','Major 2','Été','Été','Mondial','Fin de saison'];
/* Formats (ticket #5) : « Open 2c2 » (duo) et « Open 1c1 » (solo), un de chaque par saison. Gains et points à part : ils ne comptent pas pour le Major ni le Mondial. */
const EVFMT={duo:2,solo:1},isOpen=t=>t==='open'||t in EVFMT;
const wk=w=>{const l=CAL[w];return {l,ev:l==='Open 2c2'?'duo':l==='Open 1c1'?'solo':l.startsWith('Open')?'open':l.startsWith('Major')?'major':l==='Mondial'?'worlds':null,n:parseInt(l.split(' ')[1])||0,merc:[0,1,9,20].includes(w)}};
const PTS={duo:[0,0,0,0,0],solo:[0,0,0,0,0],open:[30,22,16,10,4],major:[120,90,70,45,20],worlds:[0,0,0,0,0]};
const PRIZE={duo:[15000,7000,3500,1500,500],solo:[10000,5000,2500,1000,500],open:[25000,12000,6000,3000,1000],major:[150000,75000,35000,18000,8000],worlds:[400000,180000,90000,45000,20000]};
const DAYS=['Lun','Mar','Mer','Jeu','Ven','Sam','Dim'];
const ACT={meca:{n:'Méca',f:6,m:1,j:.2,x:.1},scrim:{n:'Scrims',f:8,m:.4,j:.9,x:.3},vod:{n:'VOD review',f:3,m:0,j:.6,x:.5},ranked:{n:'Ranked',f:5,m:.5,j:.4,x:.1},repos:{n:'Repos',f:-16,m:0,j:0,x:0},stream:{n:'Stream',f:2,m:0,j:0,x:0}};
const PRESET={'Équilibré':['meca','scrim','vod','scrim','meca','stream','repos'],'Intensif':['meca','scrim','scrim','vod','meca','scrim','repos'],'Récupération':['vod','repos','meca','repos','scrim','stream','repos']};
/* Améliorations payées avec le budget du club : +2 de note garantis par palier (les attributs sous 20 montent ensemble), 5 paliers par joueur, coût ×1,8 à chaque palier */
/* Économie (ticket #72) : paliers ×1,6 (20 000 × 1,6^palier), 316 k€ pour les 5 paliers d'un joueur. */
const UPG={note:2,cost:[20000,32000,51000,82000,131000]};
/* Sponsors par semaine (−30 % par rapport à l'ancien 500 + rép² × 0,9) et frais du club par semaine selon sa taille :
   400 + 22 × rép, soit ~800 € (rép 20), 1 500 € (rép 50), 2 400 € (rép 90). */
/* Concession (ticket #131) : le club achète une voiture pour un joueur. Index = carrosserie 3D de CARV (dessins originaux, pas les modèles du jeu officiel).
   Une voiture achetée et réglée par le club donne +1 sur deux attributs en match (≈ +0,6 de note) ; la voiture d'origine du joueur ne donne rien.
   Repère prix : 1er palier d'amélioration 20 000 € pour +2 de note. */
const VEH=[{n:'Octavo',t:'Polyvalente',d:'Équilibrée, nez plongeant : frappe et passes.',prix:10000,b:{tir:1,pas:1}},
  {n:'Fennix',t:'Costaude',d:'Haute et carrée : défense et démos.',prix:10000,b:{def:1,dem:1}},
  {n:'Dart',t:'Basse et vive',d:'Très basse et longue : vitesse et dribble.',prix:12000,b:{vit:1,dri:1}},
  {n:'Spectre',t:'Aérienne',d:'Roues avant à nu, gros aileron : jeu aérien et mécaniques.',prix:14000,b:{aer:1,fla:1}}];
const vehBonus=(p,k)=>p.vh!=null&&VEH[p.vh]?VEH[p.vh].b[k]||0:0;
const SPONS=rep=>Math.round((500+rep*rep*.9)*.7),FRAIS=rep=>Math.round(400+rep*22);
/* Aide de la ligue (ticket #244) : part fixe des droits de diffusion versée chaque semaine aux petits clubs, nulle à partir de 75 de réputation.
   Sans elle, sous ~30 de réputation les frais dépassent les sponsors et un petit club coule même bien géré. rep 20 : 660 €/sem., rep 50 : 300 €/sem. */
const AIDE=rep=>Math.round(Math.max(0,900-rep*12));
function upgApply(p,role){const t=ovr(p,role)+UPG.note,m=meanA(p);while(ovr(p,role)<t&&AK.some(k=>p.a[k]<20))for(const k of AK)p.a[k]=Math.min(20,p.a[k]+.05);p.pot=clamp(p.pot+meanA(p)-m,1,20)}
const STAFFR={coach:'Entraîneur principal',assistant:'Entraîneur assistant',analyst:'Analyste',psy:'Psychologue',scout:'Recruteur'};
const SYL1=['Zen','Vat','Kai','Rix','Mon','Atow','Joy','Fly','Nyx','Sky','Volt','Drak','Lum','Kro','Tyr','Ax','Jui','Rapt','Seb','Ost','Nov','Bram','Ech','Vex','Kur','Fiz','Hex','Lyn','Puls','Zyph','Mar','Ret','Sol','Daw','Kin','Gal','Oxy','Tox','Ryz','Vel','Arc','Bly','Cyr','Dex','Fen','Gho','Ivo','Jax','Kev','Lio'];
const SYL2=['','y','ix','o','er','zz','ka','on','ito','ar','us','ae','ey','iq','ek','is','ow','ux','en','ai'];
const FIRST=['Lucas','Hugo','Mehdi','Sofia','Nina','Jonas','Erik','Marco','Lena','Yanis','Tom','Inès','Kevin','Sara','Léo','Noah','Amir','Clara','Mats','Ruben','Alex','Diego','Jade','Théo','Omar','Eva','Kenji','Lars','Paula','Victor'];
const LAST=['Martin','Bernard','Dubois','Moreau','Laurent','Müller','Schmidt','Garcia','Rossi','Jansen','Nielsen','Novak','Silva','Haddad','Kowalski','Andersson','Lefèvre','Costa','Weber','Fontaine','Ibrahim','Moretti','Vidal','Okafor','Tanaka','Kim','Petit','Roux'];
const TN1=['Vortex','Nova','Apex','Kraken','Titan','Pulse','Orbit','Rift','Falcon','Wolves','Hydra','Phoenix','Lynx','Cobalt','Zenith','Storm','Atlas','Vanguard','Echo','Blaze','Onyx','Nebula','Riptide','Spectre','Raptor','Aurora','Comet','Fury','Valor','Quantum','Ember','Glacier','Mirage','Saber','Tempest','Volt','Horizon','Inferno','Nomad','Pixel','Monarch','Solstice','Granite','Cyclone','Redline','Halcyon','Sentinel','Outlaws','Drift','Turbo'];
const TN2=['Esports','Gaming','Club','Squad','Collective','','Academy','Team','RC'];

/* ---------- helpers on players ---------- */
const meanA=p=>avg(AK.map(k=>p.a[k]));
function ovr(p,role){const rw=ROLES[role||p.role].w;let s=0,w=0;for(const k of AK){const ww=GW[k]+(rw[k]||0);s+=p.a[k]*ww;w+=ww}return Math.round(clamp(s/w*5.2-2,1,99))}
const upgCost=p=>ovr(p)>=99||AK.every(k=>p.a[k]>=20)?0:UPG.cost[p.upg||0];
/* Un seul palier d'amélioration par joueur et par saison (ticket #117) : l'argent ne peut plus acheter +10 de note d'un coup. */
const upgAttente=p=>p.upgS===S.season;
/* Stats de la fiche joueur (Offensif, Défensif, Mécanique) sur 0-100, calées sur la note de la carte : leur moyenne donne la note.
   Un palier d'amélioration monte tous les attributs ensemble, donc les 3 stats montent d'autant (+2 chacune). */
const STATS=[['off','Offensif',{tir:3,pas:2,sgf:2,dem:1,com:1}],['def','Défensif',{def:3,rot:3,lec:2,bst:1,cst:1,ada:1}],['mec','Mécanique',{aer:3,dri:2,vit:2,fla:1,kic:1}]];
function stats3(p,role){const raw=STATS.map(([,,w])=>{let s=0,t=0;for(const k in w){s+=p.a[k]*w[k];t+=w[k]}return s/t*5.2-2});const d=ovr(p,role)-avg(raw);return raw.map(v=>Math.round(clamp(v+d,1,99)))}
/* Entraînement ciblé : une stat par joueur, dure 24 h (temps réel), relançable une fois fini, coûte de la fraîcheur.
   À la fin : +1 sur la stat choisie (les attributs de cette stat montent jusqu'à +1 affiché, plafond 20). */
const TRN={dur:864e5,fat:15,gain:1,max:85};
const trnOf=p=>(S.trn||{})[p.id]||null;
function trnStart(p,k){S.trn=S.trn||{};if(trnOf(p)||!STATS.some(s=>s[0]===k)||p.fat>TRN.max)return false;S.trn[p.id]={k,t:Date.now()};p.fat=clamp(p.fat+TRN.fat,0,100);return true}
function trnFin(){if(!S||!S.trn)return [];const fin=[];for(const [id,e] of Object.entries(S.trn)){if(Date.now()-e.t<TRN.dur)continue;delete S.trn[id];const p=S.players[id],st=STATS.find(s=>s[0]===e.k);if(!p||!st||p.team!==S.user)continue;
  const i=STATS.indexOf(st),r=U().role[p.id],t=stats3(p,r)[i]+TRN.gain;let n=0;while(stats3(p,r)[i]<t&&n++<400&&Object.keys(st[2]).some(k=>p.a[k]<20))for(const k in st[2])p.a[k]=Math.min(20,p.a[k]+.01);fin.push([p,st[1]])}return fin}
function value(p){const o=ovr(p);let v=Math.max(3000,Math.pow(Math.max(o-50,1)/10,3)*6000);if(p.age<=20)v*=1.2+clamp(p.pot*5-o,0,30)/25;else if(p.age>=26)v*=.7;return Math.round(v/500)*500}
function ask(p){return Math.round((value(p)*0.02+700)/50)*50}
const team=id=>S.teams[id];
const U=()=>S.teams[S.user];
const pl=id=>S.players[id];
function know(pid){const p=pl(pid);if(p&&p.team===S.user)return 100;return S.know[pid]||0}
function unc(pid){return Math.round((100-know(pid))/100*9)}
function shownA(p,k,i){const u=unc(p.id);if(!u)return {v:Math.round(p.a[k]),lo:null};const c=clamp(p.a[k]+p.nz[i]*u*.5,1,20);return {v:Math.round(c),lo:Math.round(clamp(c-u/2,1,20)),hi:Math.round(clamp(c+u/2,1,20))}}
function shownOvr(p){const u=unc(p.id)*3,o=ovr(p);if(!u)return String(o);const c=Math.round(o+p.nz[0]*u*.5);return `${clamp(c-Math.round(u/2),20,99)}–${clamp(c+Math.round(u/2),20,99)}`}
function starsEst(p){const k=know(p.id);if(k<30)return null;const j=scoutJudge();const err=p.nz[1]*(1-j/20)*1.4*(1-k/130);const s=clamp((p.pot*5-40)/11+err,.5,5);return Math.round(s*2)/2}
function starsHtml(s){if(s==null)return '<span class="mute">?</span>';const f=Math.floor(s);return `<span class="stars" title="${String(s).replace('.',',')} sur 5">${'★'.repeat(f)}${s-f?'½':''}<span class="mute">${'☆'.repeat(5-f-(s-f?1:0))}</span></span>`}
const acls=v=>v>=16?'a4':v>=13?'a3':v>=9?'a2':'a1';
const roleTag=r=>`<span class="tag r-${r}">${ROLES[r].n}</span>`;
/* écussons maison des clubs réels : forme + symbole évocateur dans les couleurs du club (dessins originaux, pas les logos officiels) */
const starP=(n,R,r,cx=20,cy=20)=>'M'+Array.from({length:n*2},(_,i)=>{const a=Math.PI*i/n-Math.PI/2,k=i%2?r:R;return (cx+k*Math.cos(a)).toFixed(1)+' '+(cy+k*Math.sin(a)).toFixed(1)}).join('L')+'Z';
const CSHAPE={shield:'M20 2L36 8V20C36 30 28 36 20 39C12 36 4 30 4 20V8Z',hex:'M20 2L36 11V29L20 38L4 29V11Z',round:'M20 2A18 18 0 1 1 19.9 2Z'};
const CREST={
 'Gentle Mates':['round',A=>`<rect x="13" y="9" width="14" height="14" rx="1.5" fill="${A}"/><rect x="13" y="18.5" width="14" height="2.6" fill="#fff"/><rect x="8" y="22.5" width="24" height="3.6" rx="1.8" fill="${A}"/><path d="M20 30.5c-1.5-2.2-4.5-2.6-7-.6 2.2.2 4.4 1.8 7 .6 2.6 1.2 4.8-.4 7-.6-2.5-2-5.5-1.6-7 .6z" fill="#fff"/>`],
 'Team Vitality':['shield',A=>`<path d="M20 8l9.5 5.5v11L20 30l-9.5-5.5v-11z" fill="none" stroke="${A}" stroke-width="2.6"/><path d="M15 14.5l5 9.5 5-9.5" fill="none" stroke="#fff" stroke-width="2.8" stroke-linejoin="round" stroke-linecap="round"/>`],
 'Karmine Corp':['shield',A=>`<path d="M12 9h5v8.5L24.5 9H31l-8.5 10L31 30h-6.5L17 21v9h-5z" fill="${A}"/><path d="M17 21l3.2-3.6" stroke="#fff" stroke-width="1.6"/>`],
 'Ninjas in Pyjamas':['hex',A=>`<path d="${starP(4,12,3.6)}" fill="${A}"/><circle cx="20" cy="20" r="2.6" fill="#202020"/>`],
 'Manchester City Esports':['round',A=>`<path d="${starP(5,4,1.7,20,11.5)}" fill="#fff"/>${[19,24,29].map(y=>`<path d="M10 ${y}q5-3.2 10 0t10 0" fill="none" stroke="${A}" stroke-width="2.4" stroke-linecap="round"/>`).join('')}`],
 'Team Heretics':['shield',A=>`<path d="M20 7c4.5 5 9 8.5 9 15a9 9 0 0 1-18 0c0-4.5 2.4-7 4.6-9 0 3.4 1.2 5.4 3.4 5.6C18 14.6 18.8 10.5 20 7z" fill="${A}"/><path d="M20.5 20c2 2.3 3.6 3.6 3.6 6.2a4.1 4.1 0 0 1-8.2 0c0-2.3 2.4-3.8 4.6-6.2z" fill="#fff"/>`],
 'All Gamers Global':['round',A=>`<circle cx="20" cy="20" r="10" fill="none" stroke="${A}" stroke-width="2.4"/><ellipse cx="20" cy="20" rx="4.4" ry="10" fill="none" stroke="${A}" stroke-width="2"/><path d="M10 20h20M12 14.5h16M12 25.5h16" stroke="#fff" stroke-width="1.6"/>`],
 'Geekay Esports':['shield',A=>`<path d="M10 25l-1.5-12 6.5 5 5-8 5 8 6.5-5L30 25z" fill="${A}"/><rect x="10" y="26.5" width="20" height="3.4" rx="1.2" fill="#fff"/>`],
 'Shopify Rebellion':['shield',A=>`<rect x="12" y="8" width="2.4" height="24" rx="1" fill="#fff"/><path d="M14.4 9.5q7-3.5 14.6 1.2v11q-7.6-4.7-14.6-1.2z" fill="${A}"/>`],
 'NRG':['hex',A=>`<path d="M23 6L11.5 22.5h7.5L16.5 34 29 17h-7.6z" fill="#fff"/>`],
 'Gen.G Mobil1 Racing':['round',A=>`<rect x="11.5" y="8" width="2.2" height="24" rx="1" fill="${A}"/>${[0,1,2].flatMap(r=>[0,1,2,3].map(c=>`<rect x="${13.7+c*3.8}" y="${9+r*3.8}" width="3.8" height="3.8" fill="${(r+c)%2?A:'#fff'}"/>`)).join('')}`],
 'Spacestation Gaming':['round',A=>`<circle cx="20" cy="20" r="7.5" fill="${A}"/><ellipse cx="20" cy="20" rx="13.5" ry="4" fill="none" stroke="#fff" stroke-width="2" transform="rotate(-22 20 20)"/><circle cx="29" cy="11" r="1.4" fill="#fff"/>`],
 'FUT Esports':['shield',A=>`<circle cx="20" cy="19.5" r="10" fill="#fff"/><path d="${starP(5,4.4,4.4*.81,20,19.5)}" fill="${A}"/><path d="M20 15.1V9.5M24.2 18.1l5.3-1.7M22.6 23l3.3 4.5M17.4 23l-3.3 4.5M15.8 18.1l-5.3-1.7" stroke="${A}" stroke-width="1.6"/>`],
 'M80':['hex',A=>`<path d="${starP(12,12,6.2)}" fill="${A}"/><circle cx="20" cy="20" r="3.4" fill="#fff"/>`]};
/* écusson choisi par le joueur dans le Profil (S.ck = id du club dont il reprend l'écusson maison) */
function crest(t,s=28){const o=S&&S.ck&&t.id===S.user&&S.teams[S.ck];if(o&&o!==t)t=o;const c=CREST[t.name];if(c){const [sh,sym]=c;return `<svg class="crest" width="${s}" height="${s}" viewBox="0 0 40 40" role="img" aria-label="${esc(t.name)}"><path d="${CSHAPE[sh]}" fill="${t.col[1]}" stroke="${t.col[0]}" stroke-width="2.2"/>${sym(t.col[0])}</svg>`}return `<svg class="crest" width="${s}" height="${s}" viewBox="0 0 40 40" aria-hidden="true"><path d="M20 2L36 8V20C36 30 28 36 20 39C12 36 4 30 4 20V8Z" fill="${t.col[0]}"/><path d="M20 2L36 8V20C36 30 28 36 20 39Z" fill="${t.col[1]}"/><text x="20" y="25" text-anchor="middle" font-size="${t.short.length>3?9:11}" font-family="Chakra Petch,Chakra Petch RLM,sans-serif" font-weight="700" fill="#fff">${esc(t.short)}</text></svg>`}
function nick(){for(let i=0;i<50;i++){let n=pick(SYL1)+pick(SYL2);if(rnd()<.12)n+=ri(1,99);if(rnd()<.15)n=n.toLowerCase();if(!S.names[n.toLowerCase()]){S.names[n.toLowerCase()]=1;return n}}return 'Player'+S.nid}

function genPlayer(r,q,age){
  const id='p'+(S.nid++);
  age=age??ri(16,26);
  const pot=clamp(7+q*11+gauss()*1.2+(age<19?rnd()*1.8:0),6,19.6);
  const peak=ri(21,25);
  const f=age>=peak?1:clamp(.55+(age-15)/(peak-15)*.45,.5,1);
  const base=pot*f;
  const role=pick(['PM','PM','FI','FI','AN','AN','EL','PO','PO']);
  const rw=ROLES[role].w,a={};
  for(const k of AK){const g=ATTR.find(x=>x[0]===k)[2];let v=base+(rw[k]?rw[k]*.75:-.4)+gauss()*1.3;if(g==='x')v=base*.85+2+gauss()*2;a[k]=clamp(v,1,20)}
  a.pro=clamp(8+gauss()*3.5,2,20);
  const p={id,name:nick(),age,nat:pick(REG[r].nat),region:r,role,a,pot,peak,amb:ri(4,19),loy:ri(3,19),tilt:ri(2,18),traits:[],team:null,ct:null,mor:65+ri(-10,10),fat:ri(5,25),pop:0,chem:{},nz:AK.map(()=>gauss()*.6),ss:{gp:0,g:0,as:0,sv:0,sh:0,mvp:0},car:{gp:0,g:0,t:0}};
  const nt=rnd()<.35?2:rnd()<.6?1:0;for(let i=0;i<nt;i++){const t=pick(TRAITS);if(!p.traits.includes(t))p.traits.push(t)}
  S.players[id]=p;return p;
}
function genStaff(role,lvl){const id='s'+(S.nid++);const sk=clamp(Math.round(lvl??ri(5,17)),3,20);const s={id,name:pick(FIRST)+' '+pick(LAST),role,skill:sk,judge:role==='scout'?clamp(sk+ri(-2,2),3,20):sk,sal:Math.round((350+sk*sk*11)/50)*50,team:null,reg:null,age:ri(24,52)};S.staff[id]=s;return s}
function budgetFor(rep){return Math.round((rep*rep*55+25000)/1000)*1000}
function sign(p,t,sal,end){if(p.team&&S.teams[p.team]){const o=S.teams[p.team];o.roster=o.roster.filter(x=>x!==p.id);o.starters=o.starters.filter(x=>x!==p.id)}p.team=t.id;p.ct={sal,end};if(!t.roster.includes(p.id))t.roster.push(p.id);for(const o of t.roster)if(o!==p.id){const q=pl(o);if(p.chem[o]==null){const c=t.id===S.user?18:ri(15,30);p.chem[o]=c;q.chem[p.id]=c}}fixStarters(t)}
function release(p){const t=S.teams[p.team];if(t){t.roster=t.roster.filter(x=>x!==p.id);t.starters=t.starters.filter(x=>x!==p.id);fixStarters(t)}p.team=null;p.ct=null}
function fixStarters(t){t.starters=t.starters.filter(id=>t.roster.includes(id));if(t.id!==S.user||t.starters.length<3){const rest=t.roster.filter(id=>!t.starters.includes(id)).sort((a,b)=>ovr(pl(b))-ovr(pl(a)));if(t.id!==S.user)t.starters=t.roster.slice().sort((a,b)=>ovr(pl(b))-ovr(pl(a))).slice(0,3);else while(t.starters.length<3&&rest.length)t.starters.push(rest.shift())}}
const teamOvr=t=>Math.round(avg(t.starters.map(id=>ovr(pl(id),t.role[id]))));
function trioSyn(t){const ids=t.starters;if(ids.length<3)return 0;const pr=[[0,1],[0,2],[1,2]].map(([i,j])=>pl(ids[i]).chem[ids[j]]??15);const roles=ids.map(id=>t.role[id]||pl(id).role);const d=new Set(roles).size;let s=avg(pr)*.75+(d===3?12:d===2?4:-10)+avg(ids.map(id=>pl(id).a.com))*1.1;if(!roles.includes('AN')&&!roles.includes('PO'))s-=7;return Math.round(clamp(s,0,100))}
function defTac(){return {tempo:1,press:1,boost:1,style:pick(['pass','solo','mix','aer','long']),demo:ri(0,2),kick:'std'}}
function newsAdd(title,body,act){S.inbox.unshift({id:'m'+(S.nid++),s:S.season,w:Math.min(S.week,CAL.length-1),title,body,read:false,act:act||null});if(S.inbox.length>80)S.inbox.length=80}
/* Actu du monde (#231) : mercato des autres clubs, résultats lointains. Rangée à part, déjà lue : elle ne gonfle plus le compteur de messages. */
function newsMonde(title,body){newsAdd(title,body);const m=S.inbox[0];m.read=true;m.monde=true}
function staffOf(role){const t=U();const id=t.staff[role];return id?S.staff[id]:null}
const skillOf=r=>{const s=staffOf(r);return s?s.skill:4};
function scoutJudge(){const sc=U().staff.scouts.map(id=>S.staff[id]);return sc.length?Math.max(...sc.map(s=>s.judge)):5}
const isImport=(p,t)=>p.region!==t.region;

