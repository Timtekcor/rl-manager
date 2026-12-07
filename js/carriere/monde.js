/* RL Manager · Monde : clubs, effectifs réels, génération des joueurs.
   Scripts classiques chargés dans l'ordre par index.html (pas de modules : le jeu s'ouvre aussi en double-cliquant index.html). */
/* ---------- world ---------- */
/* real clubs and players (names and nationalities only; ratings, ages and contracts are game estimates).
   Official rosters for the RLCS 2027 Club Championship Kick-Off (London, 9-13 Dec. 2026), checked 6 Dec. 2026
   against club announcements and blast.tv team pages. Rumours are not used. Order = strongest first in each region. */
const REAL={EU:[['Gentle Mates','M8',['#8a5cff','#1c1240'],[['Vatira','FR'],['zen','FR'],['Atow','BE']]],['Team Vitality','VIT',['#f5d400','#1a1a1a'],[['nass','FR'],['Oski','PL'],['diaz','BR']]],['Karmine Corp','KC',['#1f8bff','#0b1c3a'],[['M0nkey M00n','FR'],['bibbaba','HU'],['reyyn','FR']]],['Geekay Esports','GK',['#9b6bff','#22113f'],[['Seikoo','FR'],['juicy','FR'],['mtzr','FR']]],['Ninjas in Pyjamas','NIP',['#e9e9e9','#202020'],[['crr','ES'],['stizzy','ES'],['prozy','CH']]],['Manchester City Esports','MCI',['#6cabdd','#1c2c5b'],[['rise','GB'],['accro','GB'],['TempoH','DK']]],['All Gamers Global','AG',['#ff4b4b','#2a0d0d'],[['Joyo','GB'],['oaly','NL'],['Archie','GB']]],['Team Heretics','TH',['#d4b06a','#111111'],[['AtomiK','ES'],['ajg','AR'],['Dorito','ES']]]],
 NA:[['Shopify Rebellion','SR',['#7ab648','#14260c'],[['Firstkiller','US'],['Atomic','US'],['Daniel','US']]],['Gen.G Mobil1 Racing','GEN',['#c9a227','#1a1a1a'],[['BeastMode','US'],['Tawk','CA'],['Chronic','US']]],['NRG','NRG',['#f6f6f6','#e05a1c'],[['2Piece','US'],['Wahvey','US'],['frosty','US']]],['Spacestation Gaming','SSG',['#ffb400','#1a1a2a'],[['zach','US'],['reveal','US'],['solar','US']]],['FUT Esports','FUT',['#e23b3b','#1b1b1b'],[['Lj','US'],['justin.','US'],['CHEESE.','US']]],['M80','M80',['#ff6a00','#141414'],[['Joreuz','NL'],['Motta','BR'],['Drufinho','BR']]]],
 MENA:[['Team Falcons','FLCN',['#00a86b','#0b2a1d'],[['Rw9','SA'],['Kiileerrz','SA'],['dralii','MA']]],['Twisted Minds','TM',['#b14cff','#1d0b2e'],[['Nwpo','SA'],['trk511','SA'],['Ghaazi','SA']]]],
 SAM:[['FURIA','FUR',['#d9d9d9','#111111'],[['yanxnz','BR'],['swiftt','BR'],['kv1','BR']]],['FaZe Esports','FAZE',['#e4002b','#141414'],[['Lostt','BR'],['crn','BR'],['Bemmz','BR']]],['PCS Stride','PCS',['#2ec4b6','#0d2624'],[['droppz','BR'],['wisty','BR'],['suco','BR']]]],
 APAC:[['Wolves Esports','WLV',['#f2a900','#1a1408'],[['Catalysm','DE'],['Sphinx','MY'],['Kevin','TH']]]],
 OCE:[['PWR','PWR',['#ff3d6e','#24060f'],[['gus','AU'],['Fever','AU'],['Fibérr','AU']]],['Wildcard','WC',['#3dd6ff','#08202a'],[['bananahead','AU'],['caleb.','NZ'],['hntr','AU']]]],
 SSA:[['Pioneers','PNR',['#ffd23f','#2a2208'],[['TehQoz','ES'],['gunz','ZA'],['Sweaty','ZA']]]]};
const REAL2={"EU":[["BIG","BIG",[["Tox","DE"],["Nico","DK"],["osaft","DE"]]],["Ikkaku","IKK",[["Rezears","DE"],["ExoTiiK","FR"],["yujin","FR"]]],["Radosin Corp","RAD",[["Mozzarella","FR"],["ejby","DK"],["Radosin","FR"]]],["Pirate Token","PTK",[["growlii","GB"],["motion","GB"],["Toxiic","GB"]]],["Rotation Station","ROT",[["Mimillo Sama","FR"],["Chippy","GB"],["noahsaki","GB"]]],["Hey, its me, its joshyv.","JOSH",[["Rebmob","GB"],["Vorceful","GB"],["AztraL","BE"]]],["WLT Gaming","WLT",[["Pukis","IE"],["Prysm","GB"],["reeho!","GB"]]],["TheCollector","TCL",[["Mat.","FR"],["Pisky","FR"],["GiuK","FR"]]]],"NA":[["lsf","LSF",[["hazo","US"],["Aqua","US"],["Speed","GB"]]],["Tubby Troubles","TUB",[["Fiv3Up","US"],["rehzzy","GB"],["Crispy","GB"]]],["arancini","ARA",[["sosa","CA"],["Tms","IT"],["dvo","US"]]],["Passion FC","PFC",[["plexi","US"],["Mech","US"],["life","US"]]],["Gulp","GLP",[["aris","US"],["Eris","US"],["Impoh","US"]]],["Team Silenced","SIL",[["creamz","GB"],["pIGEON","PE"],["Resonal","CA"]]],["Legion of Boom","LOB",[["oath","US"],["Ahduhm","US"]]],["1","ONE",[["matter","US"],["Justuszzz","NL"]]],["PLAYHOUSE","PLH",[["Monk","US"],["Juice","US"]]],["LSR","LSR",[["lunarbrawler","US"],["snaz","US"]]]],"SAM":[["True Neutral","TN",[["Kevinacho","AR"],["KNS","BR"],["Rmnn.","AR"]]],["MIBR","MIBR",[["Sadness","BR"],["Aztromick","BR"],["Reysbull","CL"]]],["T18 Esports","T18",[["UmBroken","AR"],["ViitiN","BR"],["misery","AR"]]],["BS+COMPETITION","BSC",[["pan.","CL"],["klaus.","BR"],["LeoDkn","BR"]]],["parmiticos","PRM",[["caard","BR"],["Del1very.","BR"],["snipjz.","BR"]]],["Ex0dreams","EXO",[["edu","BR"],["nachosky","CL"],["Tyzai","CL"]]],["Finishers Esports","FIN",[["PJ","BR"],["Davitrox","CL"],["Reisplasma","BR"]]],["pobres team","POB",[["twistt","BR"],["pl","BR"],["dreankz","BR"]]],["Dynasty","DYN",[["zeeph","BR"],["iguinn","BR"]]]],"MENA":[["NOT","NOT",[["Nush","SA"],["ops","SA"],["Trook","SA"]]],["5Head","5H",[["Abdullah","SA"],["DrKnown","SA"],["M7md","KW"]]],["Team X","TX",[["T7LM","SA"],["Twiz","SA"],["Suspect","SA"]]],["shmn8a mr7","SHM",[["Nadr","SA"],["o0vvl","YE"],["B2seL","SA"]]],["1v1","1V1",[["shadi","SA"],["Willie","SA"],["vFbi","SA"]]],["The White Horse","TWH",[["isRakan","SA"],["nmj","SA"],["bang","SA"]]]],"APAC":[["KINOTROPE gaming","KIN",[["furlashh","US"],["Kash","GB"],["Maxeew","IE"]]],["3CATS","3CT",[["SG risk","—"],["peach","—"],["nai","JP"]]],["Northstar Gaming","NSG",[["Lunar","US"],["Pengoli","AU"],["Taha","US"]]],["Nagatomo Ninjas","NAG",[["kroado","—"],["Kaizen","—"],["jB0X.","—"]]],["Sigmawolfgang","SWG",[["Omexy","—"],["Bluey","—"],["hashir","—"]]],["God Speed","GSP",[["Echo","—"],["Dansku_","—"],["AE Rigorous","—"]]],["Jungle Juicers!","JJ",[["Tossis.","—"],["Mohanned","—"],["Lunatic","—"]]]],"OCE":[["Take Flyte","TFL",[["Fades","TR"],["Amphis","AU"],["Scrub","AU"]]],["Last Dance","LDN",[["vis","—"],["lev.","—"],[".hyp","—"]]],["BGNS","BGNS",[["Creedeny","—"],["shu","—"],["vulty","—"]]],["The Beasts From Beyond","BFB",[["Apples","—"],["wt","—"],["exfusion_","—"]]],["Schmelph","SCH",[["Morse","—"],["nooks","—"],["Kuipier","—"]]],["Club Sandwich","CSW",[["Frenchie","—"],["luxkep","—"],["remiik","—"]]]],"SSA":[["BTF Esports","BTF",[["ravióli †","—"],["Jeff","—"],["Teschow.","—"]]],["ROUNDS","RND",[["onizumaa","—"],["Renshiro","—"],["mvrsyyy","—"]]],["Synthesis","SYN",[["Dcln","—"],["Dapz","—"],["meshinn","—"]]],["le passion","LEP",[["Stake","—"],["N1tro","ZA"],["Devour","ZA"]]],["Team HSK","HSK",[["Anyeelo.","ES"],["duklaz","—"],["BigFootッ","—"]]],["Death Cloud Esports","DCE",[["carca","ES"],["tweex","—"],["kamz","ZA"]]],["Midwest Mafia","MWM",[["Peanuts米","—"],["Waarheid.","—"],["JeromeMoment","—"]]]]};
const REALFA={"EU":[["rust ez 95","FR"],["Hyderr","IT"],["Mikeboy","NL"],["flexx","SE"],["Zamberg","SE"],["Viktor","SE"],["Nuqqet","GB"],["Shila","DE"],["Wozyen","NO"],["JWeyts","BE"],["Energizer","DE"],["Alpha54","FR"]],"NA":[["xpurt","US"],["Jazii","DE"],["Fabso","DE"],["RelatingWave","GB"],["AlphaKep","US"],["bora","US"],["MaJicBear","US"],["Evoh","US"],["kofyr","US"]],"SAM":[["courtz","BR"],["nikko","AR"]],"MENA":[["Glows","SA"],["SQQP","SA"],["iSL6Nii","SA"],["d7oom-24","SA"]],"APAC":[],"OCE":[["Cobbo","AU"],["misty","AU"],["zayd","—"],["kaka","AU"],["Torsos","AU"],["Superlachie","AU"]],"SSA":[["Snowyy","ZA"],["LuiisP","ES"],["2Die4","ZA"]]};
function realify(){if(!S||S.real||S.fictif)return;
  const nm=n=>{S.names[n.toLowerCase()]=1};
  const fa={};for(const r in REALFA)fa[r]=REALFA[r].slice();
  const usedT=new Set();
  const setP=(p,[n,nat])=>{p.name=n;p.nat=nat;p.real=1;nm(n)};
  for(const r in REG){const ts=Object.values(S.teams).filter(t=>t.region===r&&t.id!==S.user).sort((a,b)=>b.rep-a.rep);
    const list=(REAL[r]||[]).map(([n,sh,col,ps])=>[n,sh,col,ps]).concat((REAL2[r]||[]).map(([n,sh,ps])=>[n,sh,null,ps]));
    list.forEach(([n,sh,col,ps],i)=>{const t=ts[i];if(!t)return;usedT.add(t.id);t.name=n;t.short=sh;if(col)t.col=col.slice();
      const ids=t.starters.concat(t.roster.filter(x=>!t.starters.includes(x)));
      ids.forEach((id,k)=>{const p=pl(id);if(!p)return;const src=ps[k]||(k<3?(fa[r]||[]).shift():null);if(src)setP(p,src);else if(k>=3){release(p);delete S.players[id]}});
      fixStarters(t)})}
  /* real free agents replace the generated ones; regions without enough real players keep generated ones for now */
  for(const r in REG){const pool=fa[r]||[];if(!REALFA[r])continue;
    const free=Object.values(S.players).filter(p=>!p.team&&p.region===r&&!p.real).sort((a,b)=>ovr(b)-ovr(a));
    free.forEach(p=>{const src=pool.shift();if(src)setP(p,src);else{delete S.players[p.id]}})}
  S.real=2}
/* interrupteur « monde fictif » (#80) : noms, clubs et écussons inventés, choisi à la création de la carrière */
function fictifPref(){try{return localStorage.getItem('rlm_fictif')==='1'}catch(e){return false}}
function newWorld(){
  S={v:SAUV.v,season:1,year:2027,week:0,teams:{},players:{},staff:{},know:{},watch:[],inbox:[],fin:{hist:[],log:[]},board:null,event:null,hist:[],troph:[],nid:1,names:{},user:null,man:'',plan:PRESET['Équilibré'].slice(),focus:{},sb:null,neg:0,fired:false,fictif:fictifPref()};
  const used=new Set();
  for(const r in REG){const n=REG[r].teams;for(let i=0;i<n;i++){
    let nm;do{nm=(pick(TN1)+' '+pick(TN2)).trim()}while(used.has(nm));used.add(nm);
    const id='t'+(S.nid++);const h=ri(0,359);
    const rep=Math.round(clamp(REG[r].str*(93-i/(n-1)*72)+gauss()*3,5,98));
    const q=clamp(REG[r].str*(.97-i/(n-1)*.36),.1,1);
    const t={id,name:nm,short:nm.split(' ')[0].slice(0,3).toUpperCase(),region:r,rep,budget:budgetFor(rep),col:[`hsl(${h} 62% 44%)`,`hsl(${(h+28)%360} 58% 27%)`],roster:[],starters:[],tac:defTac(),role:{},pts:{sp:0,ss:0},staffQ:clamp(7+rep/9+gauss(),4,19),staff:null};
    S.teams[id]=t;
    for(let k=0;k<3;k++){const p=genPlayer(r,clamp(q+gauss()*.05,.05,1),ri(17,26));sign(p,t,ask(p),1+ri(0,2))}
    if(rnd()<.45){const p=genPlayer(r,clamp(q-.15,.05,1),ri(16,22));sign(p,t,ask(p),1+ri(0,1))}
    for(const a of t.roster)for(const b of t.roster)if(a!==b){const c=ri(40,75);pl(a).chem[b]=c;pl(b).chem[a]=c}
  }
  for(let i=0;i<Math.round(n*1.6);i++)genPlayer(r,rnd()*.65+.05,ri(15,24));}
  for(const r of ['coach','coach','coach','coach','assistant','assistant','assistant','assistant','analyst','analyst','analyst','analyst','psy','psy','psy','scout','scout','scout','scout','scout','scout'])genStaff(r);
  if(!S.fictif)realify();
  for(const p of Object.values(S.players))p.pop=popOf(p);
}
function popOf(p){const t=p.team?S.teams[p.team]:null;return Math.round(clamp(ovr(p)*.7+(t?t.rep*.35:0)-20+gauss()*5,1,100))}

