/* RL Manager · Démarrage : actions des boutons (clics, saisies, clavier), crochets de test, lancement du jeu. Chargé en dernier.
   Partie « demarrage » : voir docs/ORGANISATION.md. Scripts classiques chargés dans l'ordre par index.html. */
/* ---------- events ---------- */
document.addEventListener('submit',e=>{if(e.target.id==='amisf'){e.preventDefault();amisAdd($('#amisq').value);return}if(e.target.id==='setup'){e.preventDefault();const st=UI.setup,n=st.neg&&st.neg.tid===st.tid?st.neg:null,c=$('#sconf');UI.setup={reg:'EU',tid:null,man:'',name:''};startCareer(st.tid,{man:(st.man||'').trim()||'Manager',name:(st.name||'').trim(),conf:c?+c.value:60,contrat:n?{dur:n.dur,sal:n.sal,s:S.season}:null})}});
document.addEventListener('input',e=>{const t=e.target;if(t.id==='vol'){SND.init();SND.setVol(t.value/100);$('#volv').textContent=t.value+' %';SND.tone(660,660,.12,.2)}if(t.id==='sman'){UI.setup.man=t.value;const cm=$('#cmNom');if(cm)cm.textContent=t.value||'Votre nom'}if(t.id==='sname')UI.setup.name=t.value});
document.addEventListener('change',e=>{const t=e.target,c=t.dataset.c;if(!c)return;const u=S&&S.user?U():null;
  if(c==='role'){u.role[t.dataset.id]=t.value;save();render()}
  else if(c==='day'){S.plan[+t.dataset.i]=t.value;save();render()}
  else if(c==='focus'){if(t.value)S.focus[t.dataset.id]=t.value;else delete S.focus[t.dataset.id];save()}
  else if(c==='scoutReg'){S.staff[t.dataset.id].reg=t.value;save()}
  else if(c==='f'){const k=t.dataset.k;UI.f[k]=t.type==='checkbox'?t.checked:k==='age'?+t.value:t.value;render();if(k==='q'){const q=$('#fq');q.focus();q.setSelectionRange(q.value.length,q.value.length)}}});
document.addEventListener('change',e=>{const t=e.target;if(t.id!=='pfps')return;const v=t.value.trim();if(v&&!psOk(v)){toast(PSERR);t.value=PROF.ps;return}PROF.ps=v;profSave();amisW();if(v)toast('Pseudo enregistré.')});
const optRf=()=>$('#modal').innerHTML?optModal():render();
document.addEventListener('pointerdown',()=>{SND.init();MUS.start()});
document.addEventListener('keydown',e=>{if(e.key==='Escape'&&$('#modal').innerHTML)modal('');else if(e.key==='Escape'&&UI.amis){UI.amis=false;amisW()}else toucheNav(e)});
const CLIC={el:null,t:0};
document.addEventListener('click',e=>{const el=e.target.closest('[data-a]');if(!el)return;const a=el.dataset.a,id=el.dataset.id,v=el.dataset.v;
  if(a==='closeBg'&&e.target!==el)return;
  if(a!=='closeBg'&&a!=='close'&&el.closest('.modal')&&!['player','neg','offer','watch','releaseP','clipDel','clipTry','face','faceReset','faceImgDel','menuSnd','menuSty','menuMus','menuVoice','menuUi','optT','ecran','profLogo','profCrest','trnPick','trnGo'].includes(a))return;
  /* anti double-clic (#295) : un même bouton n'agit qu'une fois en 350 ms (évite un achat ou une signature en double) */
  if(el===CLIC.el&&e.timeStamp-CLIC.t<350)return;CLIC.el=el;CLIC.t=e.timeStamp;
  if(el.disabled||el.getAttribute('aria-disabled')==='true'){try{SND.ui('refus')}catch(x){}return}
  try{SND.ui(el.classList.contains('go')?'valider':el.closest('.rubs,.sous-o,.seg,.tabs')?'onglet':'clic')}catch(x){}
  /* chaque écran déclare ses actions dans ACTIONS (js/ecrans/*.js, #268) */
  (ACTIONS[a]||(()=>{}))({a,id,v,el,e});
});
window.addEventListener('resize',()=>{const c=$('#cv');if(!c)return;sizeCanvas();if(!(UI.tab==='match'&&M.stage==='live')&&!DEMO.raf)drawStatic()});

/* test hook */
window.SND=SND;window.MUS=MUS;window.CLIPS=CLIPS;window.VOX=VOX;window.RD=RD;window.chBall=chBall;window.chStart=chStart;window.RLM={get S(){return S},gameN:(a,b,n)=>{const G=new Game(mkSide(a,{n}),mkSide(b,{n}));while(!G.done)G.step();return {sc:G.sc,ot:G.ot,shots:G.shots,dm:G.dm}},goalFx,ovr,game:(a,b)=>{const G=new Game(mkSide(a,{}),mkSide(b,{}));while(!G.done)G.step();return G.sc[0]>G.sc[1]},advance,progressEvent,userMatch,simRest:()=>{const m=userMatch();if(!m)return;const o=team(m.a===S.user?m.b:m.a);const r=simSeries(U(),o,boFor(S.event.br,S.event.br.rounds.length-1),{lan:S.event.lan});const uA=m.a===S.user;m.wa=uA?r.wa:r.wb;m.wb=uA?r.wb:r.wa;m.w=r.wa>r.wb?S.user:o.id;progressEvent()},calib:n=>{const ts=Object.values(S.teams).filter(t=>t.region==='EU').sort((a,b)=>b.rep-a.rep);let g=0,sh=0,ot=0,ev=0,w0=0;for(let i=0;i<n;i++){const a=ts[i%16],b=ts[(i*7+3)%16];const G=new Game(mkSide(a,{}),mkSide(b,{}));while(!G.done)G.step();g+=G.sc[0]+G.sc[1];sh+=G.shots[0]+G.shots[1];ot+=G.ot?1:0;ev+=G.n}const A=ts[0],B=ts[15];for(let i=0;i<n;i++){const G=new Game(mkSide(A,{}),mkSide(B,{}));while(!G.done)G.step();if(G.sc[0]>G.sc[1])w0++}let w1=0;for(let i=0;i<n;i++){const G=new Game(mkSide(ts[4],{}),mkSide(ts[8],{}));while(!G.done)G.step();if(G.sc[0]>G.sc[1])w1++}return {midGap:w1/n,goals:g/n/2,shots:sh/n/2,ot:ot/n,events:ev/n,topVsBottom:w0/n,ovrTop:teamOvr(A),ovrBot:teamOvr(B)}},render,startCareer};

/* boot */
const start=data=>{if(saveOk(data)){S=migrer(data);seed=data.seed||seed;realify()}else load();render()};
window.claude?.hot?.ready?window.claude.hot.ready(start):start(window.claude?.hot?.data??null);
loadLibs();
