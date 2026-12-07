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
document.addEventListener('click',e=>{const el=e.target.closest('[data-a]');if(!el)return;const a=el.dataset.a,id=el.dataset.id,v=el.dataset.v;
  if(a==='closeBg'&&e.target!==el)return;
  if(a!=='closeBg'&&a!=='close'&&el.closest('.modal')&&!['player','neg','offer','watch','releaseP','clipDel','clipTry','face','faceReset','faceImgDel','menuSnd','menuSty','menuMus','menuVoice','optT','ecran','profLogo','profCrest','trnPick','trnGo'].includes(a))return;
  const H={
    skinBuy:()=>{const k=SKINS.find(x=>x.id===id),sh=SH();if(!k||sh.own.includes(id))return;if(v==='cr'){if(sh.cr<SKCR){toast('Pas assez de crédits.');return}sh.cr-=SKCR}else{if(S.budget<SKEUR){toast('Budget du club insuffisant.');return}S.budget-=SKEUR;finLog(`Boutique : livrée ${k.n}`,-SKEUR)}sh.own.push(id);sh.eq=id;save();render();toast(`Livrée ${k.n} débloquée et équipée !`)},
    skSel:()=>{UI.skSel=id;render()},vhSel:()=>{UI.vhSel=+v;render()},
    skinEq:()=>{SH().eq=id||null;save();render()},
    vehBuy:()=>{const p=pl(id),i=+v,c=VEH[i];if(!p||!c||p.team!==S.user||vehOwn(p,i))return;if(S.budget<c.prix){toast('Budget du club insuffisant.');return}S.budget-=c.prix;finLog(`Concession : ${c.n} pour ${p.name}`,-c.prix);(p.vg||(p.vg=[])).push(i);p.vh=i;save();render();toast(`${p.name} prend le volant de sa ${c.n} !`)},
    vehEq:()=>{const p=pl(id),i=+v;if(!p||p.team!==S.user||!vehOwn(p,i))return;p.vh=i;save();render()},
    cv:()=>{UI.cv=v;render()},wSel:()=>{UI.wSel=id;render()},
    stF:()=>{UI.stF=v;UI.stSel=null;render();const b=document.querySelector(".bf");if(b&&el.closest(".sx-poste"))b.scrollIntoView({block:"start",behavior:"smooth"})},stSel:()=>{UI.stSel=id;render()},
    rSel:()=>{UI.rSel=id;render()},rv:()=>{UI.rv=v;render()},
    rWatch:()=>{if(S.watch.includes(id))S.watch=S.watch.filter(x=>x!==id);else if(S.watch.length>=8){toast('8 joueurs suivis au maximum.');return}else S.watch.push(id);save();render()},
    gSel:()=>{UI.gSel=id;render();const el=document.querySelector(`.gx-l[data-id="${id}"]`);if(el)el.focus({preventScroll:true})},
    msgVoir:()=>{msgOuvrir(id);allerA('msg')},
    msgOpen:()=>{msgOuvrir(id);render();const el=document.querySelector(`.bl [data-id="${id}"]`);if(el)el.focus({preventScroll:true})},
    msgF:()=>{UI.msgF=v;UI.msgSel=null;render()},
    msgNonLu:()=>{const m=S.inbox.find(x=>x.id===id);if(m){m.read=false;save();render()}},
    msgTousLus:()=>{S.inbox.forEach(m=>{m.read=true});save();render()},
    tab:()=>{if(UI.tab==='match'){M.live=M.stage!=='live'&&M.live;if(M.stage==='live'){cancelAnimationFrame(M.raf);const g=M.g;while(!g.done){M.feed.push(g.step())}endLiveGame()}}allerA(v)},
    advance:()=>advance(),
    profModal:()=>profModal(),
    amisTog:()=>{UI.amis=!UI.amis;amisW();if(UI.amis)$('#amisq').focus()},
    amisDel:()=>{const i=AMIS.findIndex(f=>f.ps===v);if(i>=0){AMIS.splice(i,1);amisSave();amisW()}},
    profCrest:()=>{if(!S||!S.user)return;S.ck=v||null;save();if($('#modal').innerHTML){profModal();if(!UI.menu&&UI.tab!=='match')render()}else render()},
    profLogo:()=>{PROF.logo=+v;profSave();if($('#modal').innerHTML){profModal();if(!UI.menu&&S&&S.user&&UI.tab!=='match')render()}else render()},
    goEvent:()=>{UI.tab=userMatch()?'match':'comp';if(UI.tab==='comp'&&S.event&&!userMatch()){progressEvent();save()}render()},
    read:()=>{const m=S.inbox.find(x=>x.id===id);if(m&&!m.read){m.read=true;save();render()}},
    offerYes:()=>{const m=S.inbox.find(x=>x.id===id);const p=pl(m.act.pid),b=team(m.act.from);if(p&&p.team===S.user){S.budget+=m.act.fee;finLog(`Vente de ${p.name}`,m.act.fee);b.budget-=m.act.fee;sign(p,b,ask(p),S.season+2);ensureRoster();toast(`${p.name} part chez ${b.name}.`)}m.act.done=true;m.read=true;save();render()},
    mgrOui:()=>contratRepondre(id,true),
    mgrNon:()=>{if(el.dataset.ok!=='1'){el.dataset.ok='1';el.textContent='Confirmer : quitter le club';return}contratRepondre(id,false)},
    offerNo:()=>{const m=S.inbox.find(x=>x.id===id);const p=pl(m.act.pid);if(p&&p.amb>13){p.mor=clamp(p.mor-10,5,100);toast(`${p.name} est déçu de rester.`)}m.act.done=true;m.read=true;save();render()},
    trnPick:()=>trnModal(id),
    trnGo:()=>{const p=pl(id);if(!p||p.team!==S.user)return;if(trnOf(p)){toast(`${p.name} s’entraîne déjà.`);return}if(p.fat>TRN.max){toast(`${p.name} est trop fatigué pour s’entraîner.`);return}
      const n=(STATS.find(s=>s[0]===v)||[])[1];if(!trnStart(p,v))return;modal('');save();render();toast(`${p.name} commence un entraînement ${n} (24 h, fraîcheur −${TRN.fat}).`)},
    player:()=>playerModal(id),close:()=>modal(''),closeBg:()=>modal(''),
    teamv:()=>teamModal(id),
    watch:()=>{if(S.watch.includes(id))S.watch=S.watch.filter(x=>x!==id);else if(S.watch.length>=8){toast('8 joueurs suivis au maximum.');return}else S.watch.push(id);save();render();playerModal(id)},
    unwatch:()=>{S.watch=S.watch.filter(x=>x!==id);save();render()},
    neg:()=>{S.neg=0;negModal(id,el.dataset.r==='1')},
    offer:()=>doOffer(id,el.dataset.r==='1'),
    renew1:()=>renew1(id),
    jobTake:()=>prendrePoste(id),
    jobEnd:()=>finCarriere(),
    releaseP:()=>{const p=pl(id),u=U();if(u.roster.length<=3){toast('Il faut au moins 3 joueurs. Recrutez avant de libérer.');return}const c=p.ct.sal*3;S.budget-=c;finLog(`Indemnité ${p.name}`,-c);release(p);modal('');save();render();toast(`${p.name} est libéré.`)},
    swapIn:()=>swapIn(id,v),
    face:()=>faceModal(id),
    faceReset:()=>{if(S.look)delete S.look[id];save();render();faceModal(id)},
    faceImgDel:async()=>{await FACES.del(id);render();faceModal(id)},
    pickF:()=>{const n=+el.dataset.n;S.picks=S.picks||{};if(!id){delete S.picks[n];save();render();return}const u=U();let l=(S.picks[n]&&S.picks[n].length===n?S.picks[n]:lineup(u,n,{})).filter(x=>u.roster.includes(x));
      if(l.includes(id)){toast(n===1?'Choisissez un autre joueur pour le remplacer.':'Cliquez sur un autre joueur : il remplace le plus ancien choix.');return}l.push(id);while(l.length>n)l.shift();S.picks[n]=l;save();render()},
    starter:()=>{const u=U();if(u.starters.includes(id)){u.starters=u.starters.filter(x=>x!==id)}else{if(u.starters.length>=3){toast('Retirez d’abord un titulaire.');return}const imp=u.starters.filter(x=>isImport(pl(x),u)).length;if(isImport(pl(id),u)&&imp>=1){toast('Un seul joueur importé autorisé parmi les titulaires.');return}u.starters.push(id)}save();render()},
    tac:()=>{const u=U();const k=el.dataset.k;u.tac[k]=isNaN(+v)?v:+v;save();if(UI.tab==='match'){el.parentElement.querySelectorAll('button').forEach(b=>b.classList.toggle('on',b===el))}else render()},
    preset:()=>{S.plan=PRESET[v].slice();save();render()},
    upg:()=>{const p=pl(id),c=upgCost(p);if(!c)return;if(upgAttente(p)){toast(`${p.name} a déjà été amélioré cette saison : prochain palier à la saison ${S.season+1}.`);return}if(S.budget<c){toast(`Budget du club insuffisant : il faut ${keur(c)}.`);return}
      const o=ovr(p,U().role[p.id]);S.budget-=c;finLog(`Amélioration de ${p.name}`,-c);upgApply(p,U().role[p.id]);p.upg=(p.upg||0)+1;p.upgS=S.season;
      save();render();toast(`${p.name} passe de ${o} à ${ovr(p,U().role[p.id])} (palier ${p.upg}/${UPG.cost.length}).`)},
    hire:()=>{const s=S.staff[id],u=U();if(s.role==='scout'){if(u.staff.scouts.length>=3){toast('3 recruteurs au maximum.');return}u.staff.scouts.push(id);s.reg=u.region}else{if(u.staff[s.role]){const o=S.staff[u.staff[s.role]];o.team=null}u.staff[s.role]=id}s.team=u.id;save();render();toast(`${s.name} rejoint le staff.`)},
    fire:()=>{const s=S.staff[id],u=U();S.budget-=s.sal;finLog(`Départ de ${s.name}`,-s.sal);if(s.role==='scout')u.staff.scouts=u.staff.scouts.filter(x=>x!==id);else u.staff[s.role]=null;s.team=null;save();render()},
    prematch:()=>{UI.tab='match';M.live=false;render()},
    simEvent:()=>{progressEvent();save();render()},
    mWatch:()=>{startLiveGame()},
    mSimSeries:()=>{cancelAnimationFrame(M.raf);simRestSeries()},
    mSkip:()=>{cancelAnimationFrame(M.raf);const g=M.g;while(!g.done){M.feed.push(g.step())}endLiveGame()},
    menu:()=>{SND.init();UI.menu=v||null;render()},
    optModal:()=>optModal(),
    menuSnd:()=>{SND.init();SND.set(!SND.on);optRf()},
    optT:()=>{UI.optT=v;optRf()},
    ecran:()=>setPlein(v==='plein'),
    menuSty:()=>{SND.init();MUS.on||MUS.set(true);MUS.setSty(v);optRf()},
    menuMus:()=>{SND.init();MUS.set(!MUS.on);optRf()},
    menuVoice:()=>{SND.setVoice(!SND.voice);optRf()},
    mSnd:()=>{SND.init();SND.set(!SND.on);el.textContent=SND.on?'Son activé':'Son coupé'},
    mVoice:()=>{SND.setVoice(!SND.voice);el.textContent=SND.voice?'Commentateurs activés':'Commentateurs coupés'},
    clips:()=>{SND.init();clipsView()},
    clipDel:async()=>{await CLIPS.del(+v);clipsView()},
    clipTry:()=>{SND.init();CLIPS.stop();CLIPS.play('#'+v,9)},
    mCam:()=>{M.cam=v;G3.cam3=v;G3.camHold=0;el.parentElement.querySelectorAll('button').forEach(b=>b.classList.toggle('on',b===el))},
    mVue:()=>v2Set(v),
    mSpeed:()=>{M.speed=+v;el.parentElement.querySelectorAll('button').forEach(b=>b.classList.toggle('on',b===el))},
    mEnd:()=>finishSeries(),
    sqv:()=>{UI.sqv=v;render()},gTab:()=>{UI.gTab=v;render()},
    wreg:()=>{UI.wreg=v;render()},
    sreg:()=>{UI.setup.reg=v;UI.setup.tid=null;render()},
    stid:()=>{UI.setup.tid=id;render()},
    crea:()=>{SND.init();UI.setup.step=+v;render();window.scrollTo(0,0)},
    creaAsk:()=>creaAsk(v),
    creaSign:()=>{UI.setup.signed=1;try{SND.init();SND.tone(900,1400,.25,.15);setTimeout(()=>SND.tone(140,50,.25,.4),1300)}catch(_){}render()},
    save:()=>{if(save())toast('Partie sauvegardée.')},
    secours:()=>{if(el.dataset.ok!=='1'){el.dataset.ok='1';el.textContent='Confirmer : revenir à cette copie';return}restaurerSecours()},
    guideOff:()=>{if(S.guide)S.guide.off=true;save();render()},
    export:()=>{save();const txt=JSON.stringify(S);navigator.clipboard?.writeText(txt).then(()=>toast('Code copié. Gardez-le dans un fichier texte.'),()=>{const ta=$('#imp');ta.value=txt;ta.select();toast('Copie bloquée : le code est dans le champ, copiez-le à la main.')})},
    import:()=>{chargerPartie($('#imp').value)},
    menuSoon:()=>toast('Le mode multijoueur arrive plus tard dans le développement.'),
    dlsave:()=>{save();const d=new Date(),j=n=>String(n).padStart(2,'0');const nom=`rl-manager-${(U().name||'partie').replace(/[^a-z0-9]+/gi,'-').toLowerCase()}-${d.getFullYear()}${j(d.getMonth()+1)}${j(d.getDate())}.json`;const a=document.createElement('a');a.href=URL.createObjectURL(new Blob([JSON.stringify(S)],{type:'application/json'}));a.download=nom;document.body.appendChild(a);a.click();setTimeout(()=>{URL.revokeObjectURL(a.href);a.remove()},1000);toast('Fichier de sauvegarde téléchargé : '+nom)},
    reset:()=>{if(el.dataset.ok!=='1'){el.dataset.ok='1';el.textContent='Confirmer : tout effacer';return}try{localStorage.removeItem(KEY)}catch(_){}S=null;UI.setup={reg:'EU',tid:null,man:'',name:''};render()},
  };
  (H[a]||(()=>{}))();
});
window.addEventListener('resize',()=>{const c=$('#cv');if(!c)return;sizeCanvas();if(!(UI.tab==='match'&&M.stage==='live')&&!DEMO.raf)drawStatic()});

/* test hook */
window.SND=SND;window.MUS=MUS;window.CLIPS=CLIPS;window.VOX=VOX;window.RD=RD;window.chBall=chBall;window.chStart=chStart;window.RLM={get S(){return S},gameN:(a,b,n)=>{const G=new Game(mkSide(a,{n}),mkSide(b,{n}));while(!G.done)G.step();return {sc:G.sc,ot:G.ot,shots:G.shots,dm:G.dm}},goalFx,ovr,game:(a,b)=>{const G=new Game(mkSide(a,{}),mkSide(b,{}));while(!G.done)G.step();return G.sc[0]>G.sc[1]},advance,progressEvent,userMatch,simRest:()=>{const m=userMatch();if(!m)return;const o=team(m.a===S.user?m.b:m.a);const r=simSeries(U(),o,boFor(S.event.br,S.event.br.rounds.length-1),{lan:S.event.lan});const uA=m.a===S.user;m.wa=uA?r.wa:r.wb;m.wb=uA?r.wb:r.wa;m.w=r.wa>r.wb?S.user:o.id;progressEvent()},calib:n=>{const ts=Object.values(S.teams).filter(t=>t.region==='EU').sort((a,b)=>b.rep-a.rep);let g=0,sh=0,ot=0,ev=0,w0=0;for(let i=0;i<n;i++){const a=ts[i%16],b=ts[(i*7+3)%16];const G=new Game(mkSide(a,{}),mkSide(b,{}));while(!G.done)G.step();g+=G.sc[0]+G.sc[1];sh+=G.shots[0]+G.shots[1];ot+=G.ot?1:0;ev+=G.n}const A=ts[0],B=ts[15];for(let i=0;i<n;i++){const G=new Game(mkSide(A,{}),mkSide(B,{}));while(!G.done)G.step();if(G.sc[0]>G.sc[1])w0++}let w1=0;for(let i=0;i<n;i++){const G=new Game(mkSide(ts[4],{}),mkSide(ts[8],{}));while(!G.done)G.step();if(G.sc[0]>G.sc[1])w1++}return {midGap:w1/n,goals:g/n/2,shots:sh/n/2,ot:ot/n,events:ev/n,topVsBottom:w0/n,ovrTop:teamOvr(A),ovrBot:teamOvr(B)}},render,startCareer};

/* boot */
const start=data=>{if(data&&data.v===1&&data.user){S=data;seed=data.seed||seed;realify()}else load();render()};
window.claude?.hot?.ready?window.claude.hot.ready(start):start(window.claude?.hot?.data??null);
loadLibs();
