/* RL Manager · Données de la carrière : régions, calendrier, staff, noms ; accès à l’état (team, U, pl), connaissance des joueurs, messages.
   Partie « carriere » : voir docs/ORGANISATION.md. Scripts classiques chargés dans l'ordre par index.html. */
const TRAITS=['Démo dès le kickoff','Joue tout en l’air','Leader vocal','Tireur de loin','Gardien né','Voleur de boost','Joueur de grands matchs','Sujet au tilt','Bourreau de travail','Créatif imprévisible'];
const REG={EU:{n:'Europe',str:1,teams:16,nat:['FR','DE','ES','GB','NL','DK','IT','PL','SE','BE','PT','NO']},NA:{n:'Amérique du Nord',str:.97,teams:16,nat:['US','US','US','CA']},SAM:{n:'Amérique du Sud',str:.9,teams:12,nat:['BR','BR','AR','CL']},MENA:{n:'MENA',str:.89,teams:8,nat:['SA','MA','AE','EG','KW']},OCE:{n:'Océanie',str:.82,teams:8,nat:['AU','AU','NZ']},APAC:{n:'Asie-Pacifique',str:.78,teams:8,nat:['JP','KR','SG','TH']},SSA:{n:'Afrique subsaharienne',str:.72,teams:8,nat:['ZA','ZA','NG','KE']}};
const QUOTA={EU:5,NA:4,SAM:2,MENA:2,OCE:1,APAC:1,SSA:1};
const CAL=['Intersaison','Intersaison','Open 1','Entraînement','Open 2','Entraînement','Open 3','Open 2c2','Major 1','Mercato','Open 4','Entraînement','Open 5','Open 1c1','Open 6','Entraînement','Major 2','Été','Été','Mondial','Fin de saison'];
/* Formats (ticket #5) : « Open 2c2 » (duo) et « Open 1c1 » (solo), un de chaque par saison. Gains et points à part : ils ne comptent pas pour le Major ni le Mondial. */
const EVFMT={duo:2,solo:1},isOpen=t=>t==='open'||t in EVFMT;
const wk=w=>{const l=CAL[w];return {l,ev:l==='Open 2c2'?'duo':l==='Open 1c1'?'solo':l.startsWith('Open')?'open':l.startsWith('Major')?'major':l==='Mondial'?'worlds':null,n:parseInt(l.split(' ')[1])||0,merc:[0,1,9,20].includes(w)}};
const STAFFR={coach:'Entraîneur principal',assistant:'Entraîneur assistant',analyst:'Analyste',psy:'Psychologue',scout:'Recruteur'};
const SYL1=['Zen','Vat','Kai','Rix','Mon','Atow','Joy','Fly','Nyx','Sky','Volt','Drak','Lum','Kro','Tyr','Ax','Jui','Rapt','Seb','Ost','Nov','Bram','Ech','Vex','Kur','Fiz','Hex','Lyn','Puls','Zyph','Mar','Ret','Sol','Daw','Kin','Gal','Oxy','Tox','Ryz','Vel','Arc','Bly','Cyr','Dex','Fen','Gho','Ivo','Jax','Kev','Lio'];
const SYL2=['','y','ix','o','er','zz','ka','on','ito','ar','us','ae','ey','iq','ek','is','ow','ux','en','ai'];
const FIRST=['Lucas','Hugo','Mehdi','Sofia','Nina','Jonas','Erik','Marco','Lena','Yanis','Tom','Inès','Kevin','Sara','Léo','Noah','Amir','Clara','Mats','Ruben','Alex','Diego','Jade','Théo','Omar','Eva','Kenji','Lars','Paula','Victor'];
const LAST=['Martin','Bernard','Dubois','Moreau','Laurent','Müller','Schmidt','Garcia','Rossi','Jansen','Nielsen','Novak','Silva','Haddad','Kowalski','Andersson','Lefèvre','Castel','Weber','Fontaine','Ibrahim','Moretti','Vidal','Okafor','Tanaka','Kim','Petit','Roux'];
const TN1=['Vortex','Nova','Apex','Kraken','Titan','Pulse','Orbit','Rift','Falcon','Wolves','Hydra','Phoenix','Lynx','Cobalt','Zenith','Storm','Atlas','Vanguard','Echo','Blaze','Onyx','Nebula','Riptide','Spectre','Raptor','Aurora','Comet','Fury','Valor','Quantum','Ember','Glacier','Mirage','Saber','Tempest','Volt','Horizon','Inferno','Nomad','Pixel','Monarch','Solstice','Granite','Cyclone','Redline','Halcyon','Sentinel','Outlaws','Drift','Turbo'];
const TN2=['Esports','Gaming','Club','Squad','Collective','','Academy','Team','RC'];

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
function defTac(){return {tempo:1,press:1,boost:1,style:pick(['pass','solo','mix','aer','long']),demo:ri(0,2),kick:'std'}}
function newsAdd(title,body,act){S.inbox.unshift({id:'m'+(S.nid++),s:S.season,w:Math.min(S.week,CAL.length-1),title,body,read:false,act:act||null});if(S.inbox.length>80)S.inbox.length=80}
/* Actu du monde (#231) : mercato des autres clubs, résultats lointains. Rangée à part, déjà lue : elle ne gonfle plus le compteur de messages. */
function newsMonde(title,body){newsAdd(title,body);const m=S.inbox[0];m.read=true;m.monde=true}
function staffOf(role){const t=U();const id=t.staff[role];return id?S.staff[id]:null}
const skillOf=r=>{const s=staffOf(r);return s?s.skill:4};
function scoutJudge(){const sc=U().staff.scouts.map(id=>S.staff[id]);return sc.length?Math.max(...sc.map(s=>s.judge)):5}
const isImport=(p,t)=>p.region!==t.region;
/* Règle d'effectif régional (P4, #318) : au plus un joueur importé (d'une autre région) parmi les 3 titulaires, donc 2 titulaires
   sur 3 de la région du club. Pour pouvoir toujours aligner un trio en règle, l'effectif garde au moins 2 joueurs de la région.
   Les clubs de l'IA ne recrutent que dans leur région (aiMarket) : la règle ne les touche pas. */
const IMPORTS_MAX=1,LOCAUX_MIN=2;
const nbLocaux=(t,sans)=>t.roster.filter(id=>id!==sans&&!isImport(jr(t,id),t)).length;
/* Branchement du moteur sur la carrière (#265, voir MOTEUR dans js/moteur/joueurs.js) : l'équipe du joueur a son entraîneur et ses compos ;
   après une série du joueur, sa forme et la connaissance de l'adversaire (analyste) progressent. */
MOTEUR.pl=pl;
MOTEUR.joueur=t=>S&&S.user&&t.id===S.user?{get coach(){return skillOf('coach')},picks:S.picks}:null;
MOTEUR.apresSerie=(ta,tb,aWon)=>{const u=S.user;if(ta.id===u||tb.id===u){const o=ta.id===u?tb:ta;S.form=S.form||[];S.form.unshift((ta.id===u)===aWon?'V':'D');if(S.form.length>10)S.form.length=10;const bonus=22+skillOf('analyst');for(const id of o.roster)S.know[id]=clamp((S.know[id]||0)+bonus,0,100)}};
