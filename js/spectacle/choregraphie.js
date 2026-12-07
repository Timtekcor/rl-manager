/* RL Manager · Chorégraphie 3D : physique du ballon, touches visibles, trajets des voitures, buts, caméra derrière la voiture.
   Partie « spectacle » : voir docs/ORGANISATION.md. Scripts classiques chargés dans l'ordre par index.html. */
/* ---------- 3D choreography v2: ball physics + visible touches ---------- */
const V3=(x,y,z)=>new THREE.Vector3(x,y,z);
/* hasard de la mise en scène : tiré de ev.vs, pour que le même match se rejoue à l'identique */
let R3=Math.random;const R3mk=v=>()=>(v=v*16807%2147483647)/2147483647;
const RND=(a,b)=>a+R3()*(b-a);
const GRAV=30,ROOF=2.9;
function wallPose(x,y,W){const {FZ,RR}=A3;let d,nz,ny;y=Math.max(0,y);if(y<RR){const t=Math.acos(Math.max(-1,Math.min(1,1-y/RR)));d=RR*(1-Math.sin(t));ny=Math.cos(t);nz=-W*Math.sin(t)}else{d=0;ny=0;nz=-W}return {p:V3(x,y,W*(FZ-d-.05)),n:V3(0,ny,nz).normalize()}}
function physStep(s,dt){const {FX,FZ,BR,GW,GH,WH}=A3;s.v.y-=GRAV*dt;s.p.addScaledVector(s.v,dt);
  if(s.p.y<BR){s.p.y=BR;if(s.v.y<-4)s.v.y*=-.55;else s.v.y=0;const f=Math.max(0,1-dt*.7);s.v.x*=f;s.v.z*=f}
  if(Math.abs(s.p.z)>FZ-BR){s.p.z=Math.sign(s.p.z)*(FZ-BR);s.v.z*=-.6}
  {const ax=Math.abs(s.p.x),sx=Math.sign(s.p.x);if(ax>FX-BR){const open=(s.goal||ax>FX)&&Math.abs(s.p.z)<GW-BR*.5&&s.p.y<GH-BR*.5;
    if(open||ax>FX){const back=FX+A3.GD-BR;if(ax>back){s.p.x=sx*back;s.v.x*=-.3}if(Math.abs(s.p.z)>GW-BR){s.p.z=Math.sign(s.p.z)*(GW-BR);s.v.z*=-.3}if(s.p.y>GH-BR){s.p.y=GH-BR;s.v.y=-Math.abs(s.v.y)*.3}}
    else{s.p.x=sx*(FX-BR);s.v.x*=-.6}}}
  if(s.p.y>WH+12){s.p.y=WH+12;s.v.y=-Math.abs(s.v.y)*.5}}
function sstep(a,b,x){const t=Math.max(0,Math.min(1,(x-a)/(b-a)));return t*t*(3-2*t)}
function clampIn(p,m){const {FX,FZ,BR}=A3;m=m??4;p.x=Math.max(-FX+m,Math.min(FX-m,p.x));p.z=Math.max(-FZ+m,Math.min(FZ-m,p.z));p.y=Math.max(BR,p.y);return p}
function segAt(sg,k,dur){if(sg.carry){const u=sstep(sg.k0,sg.k1,k);const p=sg.P.clone().lerp(sg.Q,u);p.y=ROOF+A3.BR*.0+Math.sin(k*dur*9)*.12;return p}
  const t=Math.max(0,(k-sg.k0))*dur;return sg.A.clone().addScaledVector(sg.v0,t).add(V3(0,-.5*GRAV*t*t,0))}
function chBall(sc,k){const s=sc.segs;if(!s.length||k<s[0].k0){const i=Math.min(sc.pre.length-1,Math.max(0,Math.round(k*sc.dur*60)));return sc.pre[i].clone()}
  for(const sg of s)if(k<=sg.k1)return segAt(sg,k,sc.dur);return segAt(s[s.length-1],k,sc.dur)}
function ballVel(sc,k){const e=.01;return chBall(sc,k+e).sub(chBall(sc,k)).multiplyScalar(1/(e*sc.dur))}
/* plan: touches [{k,i(car idx, -1 = wall/none),P,st(style),carryTo}] ; last point is the aim E at k=1 */
function chStart(ev,ms,now){if(!G3.ok||!ev||!ev.ball)return;R3=ev.vs?R3mk(ev.vs):Math.random;const {FX,FZ,BR,GW,GH,WH}=A3;
  const kind=ev.kind,sub=ev.sub||'';const dur=Math.max(.6,(kind==='goal'?RD.bdur:ms)/1000);const t0=now/1000;
  const idx=x=>x&&x.p?RD.cars.findIndex(c=>c.name===x.p.name):-1;
  // current ball state
  const ps=G3.sc;let st;if(ps&&!ps.done){const kk=Math.min(1,(t0-ps.t0)/ps.dur);st={p:chBall(ps,kk),v:ballVel(ps,Math.min(.99,kk))};ps.done=true}else st=G3.bs?{p:G3.bs.p.clone(),v:G3.bs.v.clone()}:{p:V3(0,BR,0),v:V3(0,0,0)};
  if(kind==='kick'&&RD.kickReset){st.p.set(0,BR,0);st.v.set(0,0,0)}
  const pre=[st.p.clone()];const sim={p:st.p.clone(),v:st.v.clone()};for(let i=0;i<Math.ceil(dur*60)+2;i++){physStep(sim,1/60);pre.push(sim.p.clone())}
  const preAt=k=>pre[Math.min(pre.length-1,Math.max(0,Math.round(k*dur*60)))].clone();
  const S=ev.side===1?-1:1;const E=clampIn(V3(ev.ball.x*FX,BR,ev.ball.y*FZ),5);
  const T=[];let wait=0;const add=(k,i,P,s,x)=>T.push(Object.assign({k,i,P:P.clone(),st:s||'none'},x||{}));
  const W=()=>Math.sign((E.z||0)+(st.p.z||0))||(R3()<.5?1:-1);
  const zg=Math.max(-GW+2.6,Math.min(GW-2.6,ev.ball.y*FZ*.45+RND(-3,3)));
  const first=(k)=>{const p=preAt(k);clampIn(p,4);if(p.y>12)p.y=RND(8,12);return p};
  const air=['aerial','double','redirect','airdribble','ceiling','airpass'].includes(sub);
  const fwd=(P,dist,h)=>clampIn(V3(P.x+S*dist,h,P.z*.7+RND(-6,6)),5);
  const vR=58*Math.max(1,RD.spd||1);const cpos=i=>{const c=RD.cars[i];return V3(c.x*FX,0,c.y*FZ)};
  const reach=(i,k0,k1,fn)=>{if(i<0||!RD.cars[i]||!RD.cars[i].vis)return -1;const p=cpos(i);for(let k=k0;k<=k1+1e-6;k+=.02){const q=fn(k);if(Math.hypot(q.x-p.x,q.z-p.z)<=vR*k*dur+5)return k}return -1};
  const pickT=(i,k0,k1,fn,team)=>{let k=reach(i,k0,k1,fn);if(k>=0)return [i,k];team=team??(i>=0?RD.cars[i].team:ev.side);let best=-1,bk=9;RD.cars.forEach((c,j)=>{if(c.team!==team||!c.vis||j===i)return;const kk=reach(j,k0,k1,fn);if(kk>=0&&kk<bk){bk=kk;best=j}});return best>=0?[best,bk]:[i,k1]};
  const reachPt=(i,P,k)=>{if(i<0||!RD.cars[i])return P;const p=cpos(i);const d=Math.hypot(P.x-p.x,P.z-p.z),m=vR*k*dur+4;if(d<=m)return P;const q=P.clone(),t=m/d;q.x=p.x+(P.x-p.x)*t;q.z=p.z+(P.z-p.z)*t;return q};
  if(kind==='kick'){wait=.26;const c=V3(0,BR,0);const tk=idx(ev.act),op=idx(ev.opp);
    if(tk>=0)add(.55,tk,c,sub==='speedflip'?'speedflip':'flip');if(op>=0&&sub!=='fake')add(.55,op,c,'flip');
    const pop=V3(S*RND(6,12),RND(8,13),RND(-8,8));const mate=RD.cars.findIndex((cc,j)=>cc.team===ev.side&&j!==tk&&cc.vis);
    if(mate>=0){add(.82,mate,pop.clone().setY(RND(5,9)),'none')}
    T.push({k:1,i:-1,P:ev.far?V3(S*FX*.55,BR,RND(-10,10)):E,st:'aim'})}
  else if(kind==='goal'||kind==='save'){const goal=kind==='goal';let sh=idx(goal?ev.act:ev.shooter),as=idx(ev.assist);
    const G=V3(S*(goal?FX+4:FX-3),goal?(air||ev.aer?RND(3.2,5.8):RND(1.6,4.8)):(ev.aer?RND(5,9):RND(2,5)),zg);
    if(sub==='miss'&&!goal){G.x=S*(FX-BR);G.z=(R3()<.5?-1:1)*(GW+RND(2,7));G.y=RND(3,9)}
    const kS=goal?1:.66;let k1=.22;
    if(as>=0&&as!==sh){let ka;[as,ka]=pickT(as,.1,.32,first,ev.side);add(ka,as,first(ka),'flip');k1=Math.max(.5,ka+.25)}else{[sh,k1]=pickT(sh,.14,.42,first,ev.side)}
    let P1=k1>=.5?fwd(T[0].P,RND(14,22),RND(5,11)):first(k1);if(k1>=.5)P1=reachPt(sh,P1,k1);
    if(sub==='double'){const bb=V3(S*(FX-BR),RND(11,15),zg*.6);add(k1,sh,P1,'jump');T.push({k:k1+.25*(1-k1),i:-1,P:bb,st:'wall'});add(k1+.45*(1-k1),sh,V3(S*(FX-9),RND(7,10),zg*.7),'flip')}
    else if(sub==='airdribble'){const P0=P1.clone().setY(Math.max(P1.y,3.2));add(k1,sh,P0,'jump');const end=V3(S*(FX-9),RND(7.5,10),zg*.8);const ct=P0.clone().lerp(end,.5);ct.y=end.y+2.5;const n=5;
      for(let j=1;j<=n;j++){const u=j/(n+1),q=P0.clone().multiplyScalar((1-u)*(1-u)).add(ct.clone().multiplyScalar(2*u*(1-u))).add(end.clone().multiplyScalar(u*u));add(k1+u*(kS-k1)*.86,sh,q,'none')}add(k1+.9*(kS-k1),sh,end,'flip',{dodge:true})}
    else if(sub==='ceiling'){const w=W();add(k1,sh,P1,'none');const wq=wallPose(Math.max(-FX+14,Math.min(FX-14,P1.x+S*12)),WH-3,w).p;wq.z-=w*BR;T.push({k:k1+.3*(kS-k1),i:-1,P:wq,st:'wall'});add(k1+.62*(kS-k1),sh,V3(S*(FX-16),RND(9,13),zg*.6),'flip')}
    else if(sub==='flick'){const P=P1.clone().setY(ROOF);add(k1,sh,P,'carry');const Q=fwd(P,RND(8,14),ROOF);Q.y=ROOF;T[T.length-1].carryTo={k:k1+.5*(kS-k1),Q};add(k1+.5*(kS-k1),sh,Q,R3()<.5?'musty':'flick')}
    else if(sub==='pinch'){const w=W();const wp=wallPose(S*FX*.7,RND(1.5,3),w).p;wp.z-=w*BR;add(.5,sh,wp,'flip',{wall:w})}
    else if(sub==='aerial'||sub==='redirect'||ev.aer){add(k1,sh,P1.setY(Math.max(P1.y,RND(6,10))),'flip')}
    else add(k1,sh,P1,sub==='power'||sub==='long'?'flip':R3()<.5?'diag':'jump');
    if(!goal){const kp=idx(ev.keeper);const Gk=sub==='miss'?G:reachPt(kp,G,kS);T.push({k:kS,i:sub==='miss'?-1:kp,P:Gk,st:sub==='miss'?'wall':(ev.aer||G.y>4?'flip':'jump')});T.push({k:1,i:-1,P:clampIn(V3(S*(FX-RND(20,30)),RND(4,10),zg+RND(-16,16))),st:'aim'})}
    else T.push({k:1,i:-1,P:G,st:'goal'})}
  else if(kind==='prog'){const pr=idx(ev.from),rc=idx(ev.act);let [c,k1]=pickT(pr>=0?pr:rc,.12,.42,first,ev.side);const P1=first(k1);
    if(sub==='dribble'||sub==='flick'){P1.y=ROOF;add(k1,c,P1,'carry');const Q=fwd(P1,RND(10,16),ROOF);Q.y=ROOF;T[0].carryTo={k:.7,Q};add(.7,c,Q,sub==='flick'?(R3()<.5?'musty':'flick'):'jump');T.push({k:1,i:-1,P:fwd(Q,RND(8,14),RND(4,9)),st:'aim'})}
    else if(sub==='wall'||sub==='wallpass'||sub==='ceiling'){const w=W();add(k1,c,P1,'none');const hh=sub==='ceiling'?WH-3:RND(6,11);const wq=wallPose(P1.x+S*RND(8,14),hh,w).p;wq.z-=w*(BR+.2);
      if(sub==='wallpass'){T.push({k:.55,i:-1,P:wq,st:'wall'});if(rc>=0&&rc!==c)add(.88,rc,reachPt(rc,fwd(E,0,RND(4,9)),.88-k1),'flip');else add(.88,c,fwd(E,0,RND(4,9)),'flip')}
      else{add(.6,c,wq,'flip',{wall:w})}T.push({k:1,i:-1,P:fwd(E,RND(2,8),RND(3,8)),st:'aim'})}
    else if(sub==='aerial'){add(k1,c,P1,'jump');add(Math.max(.72,k1+.35),c,fwd(P1,RND(12,18),RND(8,12)),'flip');T.push({k:1,i:-1,P:fwd(E,4,RND(3,7)),st:'aim'})}
    else{add(k1,c,P1,R3()<.35?'flip':'jump');const R=E.clone();R.y=sub==='airpass'?RND(7,11):RND(1.6,6);if(rc>=0&&rc!==c){const R2=reachPt(rc,R,.82-k1);R.x=R2.x;R.z=R2.z;add(.82,rc,R,R.y>4?'flip':'jump')}else add(.82,c,R,'jump');T.push({k:1,i:-1,P:fwd(R,RND(6,12),RND(2,6)),st:'aim'})}}
  else if(kind==='lost'){let ch=idx(ev.act),ca=idx(ev.from),kl;[ch,kl]=pickT(ch,.15,.6,first,ev.side);const P1=first(kl);if(sub==='fifty'){const kc=reach(ca,.15,.6,first);if(ca>=0&&kc>=0&&kc<=kl+.04)add(kl,ca,P1,'flip');if(ch>=0)add(kl,ch,P1,'flip');T.push({k:Math.min(.85,kl+.3),i:-1,P:clampIn(P1.clone().add(V3(RND(-6,6),RND(8,12),RND(-6,6)))),st:'aim'})}
    else{if(ch>=0)add(kl,ch,P1,P1.y>4?'flip':'diag')}T.push({k:1,i:-1,P:fwd(E,-S*0,RND(2,7)),st:'aim'})}
  // touch styles: most ground touches are pushes / drive-throughs; dodges are kept for power shots, 50/50s and kickoffs
  {const lastCar=[...T].reverse().find(t=>t.i>=0);T.forEach(t=>{if(t.i<0||kind==='kick'||(kind==='lost'&&sub==='fifty'))return;const ground=t.P.y<4.5;
    if(!ground){if(t.st==='flip'&&t.dodge===undefined)t.dodge=R3()<.15;return}
    if(t.st!=='flip'&&t.st!=='diag')return;const shot=t===lastCar&&(kind==='goal'||kind==='save');
    if(shot&&(sub==='power'||sub==='long'||ev.long))return;const r=R3();t.st=shot?(r<.35?t.st:r<.75?'none':'jump'):(r<.2?t.st:r<.85?'none':'jump')})}
  // build ball segments
  T.sort((a,b)=>a.k-b.k);let segs=[];let prev=null;
  const build=()=>{segs=[];prev=null;for(const t of T){if(prev&&t.k>prev.k+1e-3){if(prev.carryTo&&Math.abs(prev.carryTo.k-t.k)<1e-3)segs.push({k0:prev.k,k1:t.k,carry:true,P:prev.P.clone(),Q:t.P.clone()});
      else{const Tm=(t.k-prev.k)*dur;const v0=t.P.clone().sub(prev.P).multiplyScalar(1/Tm).add(V3(0,.5*GRAV*Tm,0));segs.push({k0:prev.k,k1:t.k,A:prev.P.clone(),v0})}}
    if(!prev||t.k>prev.k+1e-3||t.i>=0)prev=t}};build();
  if(kind==='goal'){const gT=T[T.length-1],hMax=GH-BR-.45;
    for(let it=0;it<10;it++){const sg=segs[segs.length-1];if(!sg||sg.carry)break;const Tm=(sg.k1-sg.k0)*dur;const tl=(S*(FX+.2)-sg.A.x)/(sg.v0.x||1e-6);if(!(tl>0&&tl<Tm))break;
      const zl=sg.A.z+sg.v0.z*tl,zM=GW-1.6;if(Math.abs(zl)>zM){const f=tl/Tm;gT.P.x=S*(FX+BR+.4);const f2=(S*(FX+.2)-sg.A.x)/(gT.P.x-sg.A.x);const zt=Math.sign(zl)*zM*.8;gT.P.z=Math.max(-GW+BR,Math.min(GW-BR,sg.A.z+(zt-sg.A.z)/Math.max(.05,f2)));build();continue}
      const yl=sg.A.y+sg.v0.y*tl-.5*GRAV*tl*tl;if(yl<=hMax&&yl>=BR)break;
      const f=tl/Tm,h=RND(BR+.6,hMax-.3),bul=.5*GRAV*Tm*Tm*f*(1-f);let gy=sg.A.y+(h-sg.A.y-bul)/f;
      if(gy>=BR&&gy<=GH-BR){gT.P.y=gy;build();continue}
      gT.P.y=Math.max(BR,Math.min(GH-BR,gy));const lt=[...T].reverse().find(t=>t!==gT&&t.i>=0);if(!lt)break;lt.k=lt.k+(1-lt.k)*.3;T.forEach(t=>{if(t.carryTo&&t.carryTo.k>lt.k)t.carryTo.k=lt.k});T.sort((a,b)=>a.k-b.k);build()}}
  const sc={t0,dur,kind,sub,pre,segs,T,wait,acts:{}};
  // actors
  T.forEach(t=>{if(t.i<0)return;(sc.acts[t.i]=sc.acts[t.i]||[]).push(t)});
  for(const i in sc.acts){const c=RD.cars[i],g=G3.cars[i];const tl=sc.acts[i];const a={i:+i,tl,p0:V3(c.x*FX,kind==='kick'?0:Math.max(0,g?g.position.y:0),c.y*FZ),wait:kind==='kick'?wait:0};
    a.wps=tl.map(t=>{const bv=ballVel(sc,Math.min(1,t.k+.005));let d=bv.clone().setY(0);if(d.lengthSq()<.01)d=V3(S,0,0);d.normalize();
      let C;if(t.st==='carry')C=V3(t.P.x,0,t.P.z);else if(t.wall){const wp=wallPose(t.P.x-d.x*2.2,Math.max(0,t.P.y-1.2),t.wall);C=wp.p;C.wall=t.wall;C.n=wp.n}else{C=t.P.clone().sub(d.clone().multiplyScalar(2.3));C.y=Math.max(0,t.P.y-1.4)}
      return {k:t.k,C,d,st:t.st,P:t.P,dodge:t.dodge??(R3()<.15)}});
    sc.acts[i]=a}
  G3.bs={p:st.p.clone(),v:st.v.clone()};G3.sc=sc;if(kind==='kick'&&RD.kickReset){G3.snapAll=true;g3Fade()}}
/* car pose along waypoints */
function legPos(a,k,sc){const w=a.wps;const dur=sc.dur;
  if(k<=a.wait)return {p:a.p0.clone(),mode:'g',hold:true};
  let iw=w.findIndex(x=>k<=x.k);
  if(iw<0){const L=w[w.length-1];const t=(k-L.k)*dur;const p=L.C.clone();p.addScaledVector(L.d,Math.min(t,1.2)*18*(1-Math.min(t,1.2)/2.4));if(L.C.y>.3||L.C.wall){const h0=L.C.wall?Math.max(L.C.y,2):L.C.y;p.y=Math.max(0,h0+4*t-.5*GRAV*t*t);if(L.C.wall){p.z-=L.C.wall*Math.min(t*16,8)}}return {p,mode:p.y>.3?'a':'g',after:true,last:L}}
  const B=w[iw];const A=iw>0?{k:w[iw-1].k,C:w[iw-1].C,d:w[iw-1].d}:{k:a.wait,C:a.p0,d:null};
  const span=Math.max(1e-3,B.k-A.k),u=Math.max(0,Math.min(1,(k-A.k)/span));
  if(w[iw-1]&&w[iw-1].st==='carry'&&w[iw-1].P&&B.st!=='carry'){const p=A.C.clone().lerp(B.C,sstep(0,1,u));return {p,mode:'g'}}
  if(B.C.wall){const W=B.C.wall;const base=wallPose(B.C.x-B.d.x*10,0,W).p;const kb=A.k+span*.45;
    if(k<kb){const t=(k-A.k)/(kb-A.k);const p=A.C.clone().setY(0).lerp(base,t*(2-t));return {p,mode:'g'}}
    const t=(k-kb)/(B.k-kb);const x=base.x+(B.C.x-base.x)*t,y=B.C.y*t*(2-t);const wp=wallPose(x,y,W);return {p:wp.p,mode:'w',n:wp.n}}
  if(B.C.y>1.2){const tf=Math.min(span*.8,(.35+B.C.y*.045)/dur);const kt=B.k-tf;const Ag=A.C.clone();
    if(k<kt&&A.C.y<.5&&kt>A.k){const t=(k-A.k)/Math.max(1e-3,kt-A.k);const T0=V3(B.C.x,0,B.C.z).addScaledVector(B.d,-tf*dur*20);const p=Ag.setY(0).lerp(T0,t*(2-t));return {p,mode:'g'}}
    const gph=A.C.y<.5&&kt>A.k;const st=gph?V3(B.C.x,0,B.C.z).addScaledVector(B.d,-tf*dur*20):A.C.clone();const k0=gph?kt:A.k;const t=Math.max(0,Math.min(1,(k-k0)/Math.max(1e-3,B.k-k0)));
    const mid=st.clone().lerp(B.C,.45);mid.y=st.y+(B.C.y-st.y)*(st.y<.5?.62:.5);const p=st.clone().multiplyScalar((1-t)*(1-t)).add(mid.multiplyScalar(2*t*(1-t))).add(B.C.clone().multiplyScalar(t*t));return {p,mode:'a'}}
  // ground approach: bezier with control behind the touch point
  const ctrl=B.C.clone().setY(0).addScaledVector(B.d,-Math.min(10,span*dur*8));const a0=A.C.clone();const air0=a0.y>.3;const e=u*u*(3-2*u);
  const p=a0.clone().multiplyScalar((1-e)*(1-e)).add(ctrl.multiplyScalar(2*e*(1-e))).add(B.C.clone().setY(0).multiplyScalar(e*e));if(air0)p.y=Math.max(0,a0.y*(1-u*3));return {p,mode:p.y>.3?'a':'g'}}
let AX=null;
function flipQ(q,axis,ang){if(!AX)AX={front:new THREE.Vector3(0,0,-1),back:new THREE.Vector3(0,0,1),diag:new THREE.Vector3(.6,0,-1).normalize(),roll:new THREE.Vector3(1,0,0)};return q.clone().multiply(new THREE.Quaternion().setFromAxisAngle(AX[axis],ang))}
function poseQ(f,u){const T=THREE;const x=f.clone().normalize();let y=u.clone().normalize();const z=new T.Vector3().crossVectors(x,y);if(z.lengthSq()<1e-6)z.set(0,0,1);z.normalize();y=new T.Vector3().crossVectors(z,x).normalize();return new T.Quaternion().setFromRotationMatrix(new T.Matrix4().makeBasis(x,y,z))}
function chActor(a,k,sc){const up=V3(0,1,0);const r=legPos(a,k,sc);const e=.012;const r2=legPos(a,Math.min(1.6,k+e),sc);let f=r2.p.clone().sub(r.p);
  if(r.hold){f=V3(-a.p0.x,0,-a.p0.z);if(f.lengthSq()<.01)f=V3(1,0,0)}
  if(f.lengthSq()<1e-6)f=a.lastF?a.lastF.clone():V3(1,0,0);if(r.mode==='a'&&!r.after){const wN=a.wps.find(w=>w.k>=k);if(wN){const am=wN.P.clone().sub(r.p);if(am.lengthSq()>1)f=am.normalize().multiplyScalar(.6).add(f.normalize().multiplyScalar(.4))}}if(r.after&&r.mode==='a')f.y*=.25;if(r.mode==='g')f.y=0;if(f.lengthSq()<1e-6)f=V3(1,0,0);a.lastF=f.clone();
  let u=r.mode==='w'?r.n:up;let q=poseQ(f,u);const spd=f.length()/(e*sc.dur);let p=r.p;
  // flourishes around touches
  for(const w of a.wps){const span=.5/sc.dur;const t=(k-(w.k-span*.25))/span;if(t<0||t>1)continue;const s=sstep(0,1,t);
    if(w.st==='flip'&&w.P&&w.P.y>4.5&&!w.dodge){}else if(w.st==='flip'){q=flipQ(q,'front',-s*Math.PI*2);if(r.mode==='g')p=p.clone().setY(p.y+Math.sin(t*Math.PI)*.9)}
    else if(w.st==='diag'||w.st==='flick'){q=flipQ(q,'diag',-s*Math.PI*2);if(r.mode==='g')p=p.clone().setY(p.y+Math.sin(t*Math.PI)*.9)}
    else if(w.st==='speedflip'){q=flipQ(q,'diag',-sstep(0,.45,t)*Math.PI*1.6);q=flipQ(q,'roll',sstep(.4,1,t)*Math.PI*.4)}
    else if(w.st==='musty'){q=flipQ(q,'back',s*Math.PI*2);p=p.clone().setY(p.y+Math.sin(t*Math.PI)*2.4)}
    else if(w.st==='jump'&&r.mode==='g'){p=p.clone().setY(p.y+Math.sin(t*Math.PI)*1.1)}}
  const boost=r.hold?false:(r.mode==='a'&&!r.after)||(r.mode!=='a'&&spd>34)||r.mode==='w';
  return {p,q,boost,air:r.mode==='a'}}

// critically damped follow: starts and stops without the velocity jump of a plain lerp
function spring(p,v,t,w,dt){const n=Math.max(1,Math.ceil(dt*120)),h=dt/n;for(let i=0;i<n;i++)for(const k of 'xyz'){v[k]+=(w*w*(t[k]-p[k])-2*w*v[k])*h;p[k]+=v[k]*h}}
function g3Draw(cv){g3Attach(cv);G3.v2=v2On(cv);const T=THREE,{FX,FZ,BR,HS,GH}=A3,now=performance.now()/1000,dt=Math.min(.05,now-(G3.last||now));G3.last=now;g3Livery();
  g3ArenaTick(now,dt);
  if(G3.sched.length){const due=G3.sched.filter(s=>s.t<=now);G3.sched=G3.sched.filter(s=>s.t>now);due.forEach(s=>{try{s.f()}catch(e){}})}G3.tmp=G3.tmp.filter(o=>{if(o.until<=now){G3.scene.remove(o.o);o.o.geometry.dispose();return false}o.o.material.opacity=Math.random()<.5?1:.4;return true});
  const live=(UI.tab==='match'&&M.stage==='live')||!!DEMO.raf;
  // ball + cars (physics ball, choreographed touches)
  let sc=live?G3.sc:null;if(!live){G3.sc=null;sc=null}const k=sc?(now-sc.t0)/sc.dur:2;const active=sc&&k<=1;
  let bp;
  if(active)bp=chBall(sc,k);
  else{if(sc&&!sc.done){sc.done=true;G3.bs={p:chBall(sc,1),v:ballVel(sc,.99),goal:sc.kind==='goal'}}
    if(live){if(!G3.bs)G3.bs={p:V3(RD.ball.x*FX,BR,RD.ball.y*FZ),v:V3(0,0,0)};const n=Math.max(1,Math.ceil(dt*120));for(let i=0;i<n;i++)physStep(G3.bs,dt/n);bp=G3.bs.p.clone()}
    else bp=V3(RD.ball.x*FX,BR+RD.ball.z*HS,RD.ball.y*FZ)}
  if(active){let lt=null;for(const t of sc.T){if(t.k<=k&&t.i>=0)lt=t}if(lt&&RD.cars[lt.i]){G3.lastTeam=RD.cars[lt.i].team;G3.lastIdx=lt.i}g3Touches(sc,k)}
  if(sc&&sc.kind==='kick'&&sc.wait&&G3.cd){const s=k<sc.wait*.33?'3':k<sc.wait*.66?'2':k<sc.wait?'1':k<sc.wait+.12?'GO!':'';if(s!==G3.cdLast&&s){SND.beep(s==='GO!')}G3.cdLast=s;G3.cd.textContent=s;G3.cd.style.opacity=s?1:0}else if(G3.cd)G3.cd.style.opacity=0;
  RD.cars.forEach((c,i)=>{const g=G3.cars[i];if(!g)return;g.visible=c.vis;if(!c.vis){c.h=0;c.vh=0;g.rawP=null;return}
    const a=active?sc.acts[i]:null;const pose=a?chActor(a,k,sc):null;let sp=c.sp||0;
    if(pose){const prev=g.rawP||pose.p;g.position.copy(pose.p);if(G3.snapAll||!g.rawP)g.qb.copy(pose.q);else g.qb.slerp(pose.q,1-Math.exp(-dt*16));const ndt=Math.max(.005,dt);c.vx=(pose.p.x/FX-c.x)/ndt;c.vy=(pose.p.z/FZ-c.y)/ndt;const vm=Math.hypot(c.vx,c.vy),vmax=2.2*RD.spd;if(vm>vmax){c.vx*=vmax/vm;c.vy*=vmax/vm}c.x=pose.p.x/FX;c.y=pose.p.z/FZ;c.s=Math.hypot(c.vx,c.vy);c.ya=undefined;c.hfReq=false;c.h=pose.p.y;c.vh=0;const fw=V3(1,0,0).applyQuaternion(pose.q);if(Math.abs(fw.y)<.8)c.a=Math.atan2(fw.z/FZ,fw.x/FX);g.flame.visible=pose.boost;sp=prev.distanceTo(pose.p)/Math.max(.005,dt)/FX}
    else{c.h=c.h||0;if(c.h>0||c.vh>0){c.vh=(c.vh||0)-30*dt;c.h+=c.vh*dt;if(c.h<=0){c.h=0;c.vh=0}}
      if(sc&&sc.kind==='kick'&&k<sc.wait){c.x=c.x;}
      if(c.h===0&&c.wasAir&&live){c.wasAir=false;for(let j=0;j<6;j++)RD.parts.push({x:c.x,y:c.y,z:.005,vx:(Math.random()-.5)*.3,vy:(Math.random()-.5)*.3,vz:.05,life:.35,max:.35,col:'#c9d3e0',sz:.005,g:0})}if(c.h>.8)c.wasAir=true;
      g.position.set(c.x*FX,c.h,c.y*FZ);const yawOf=a=>Math.atan2(-Math.sin(a)*FZ,Math.cos(a)*FX);
      if(c.ya===undefined)c.ya=c.a;let da=c.a-c.ya;while(da>Math.PI)da-=2*Math.PI;while(da<-Math.PI)da+=2*Math.PI;let tq,lean=0;
      if(c.hf!==undefined){c.hf+=dt/.6;const s1=sstep(0,.45,c.hf),s2=sstep(.4,1,c.hf);tq=new T.Quaternion().setFromEuler(new T.Euler(0,yawOf(c.hfa),0,'YXZ'));tq=flipQ(tq,'back',s1*Math.PI);tq=flipQ(tq,'roll',s2*Math.PI);g.position.y+=Math.sin(Math.min(1,c.hf)*Math.PI)*1.6;g.qb.copy(tq);if(c.hf>=1){c.hf=undefined;c.ya=c.hfa+Math.PI}}
      else{if(live&&c.hfReq&&c.h===0){c.hfReq=false;c.hf=0;c.hfa=c.ya}else{c.ya+=da*Math.min(1,dt*7);if(Math.abs(da)>.7&&c.h===0&&sp>RD.spd*.4){lean=Math.sign(da)*.12;if(live&&RD.parts.length<850&&Math.random()<.6){const rr=V3(-1.8,.1,(Math.random()<.5?-1:1)*1.2).applyMatrix4(g.matrixWorld);RD.parts.push({x:rr.x/FX,y:rr.z/FZ,z:.004,vx:0,vy:0,vz:.02,life:.4,max:.4,col:'#e6edf5',sz:.004,g:0})}}}
        tq=new T.Quaternion().setFromEuler(new T.Euler(lean,yawOf(c.ya)-da*.25*(Math.abs(da)>.7?1:0),c.h>0?Math.max(-.45,Math.min(.45,(c.vh||0)*.05)):0,'YXZ'));g.qb.slerp(tq,1-Math.exp(-dt*10))}
      g.flame.visible=live&&sp>RD.spd*.5}
    // smoothing: a jump in the scripted pose goes into an offset that a critically damped spring brings back to 0
    if(G3.snapAll||!g.rawP){g.off.set(0,0,0);g.offV.set(0,0,0);g.lp=null;g.sv=0}else{const d=g.position.clone().sub(g.rawP),L=d.length(),mx=(g.sv+30*Math.max(1,RD.spd))*dt;if(L>mx)g.off.addScaledVector(d,mx/L-1);g.sv+=(Math.min(L,mx)/Math.max(.005,dt)-g.sv)*Math.min(1,dt*6)}
    g.rawP=g.position.clone();g.offV.addScaledVector(g.off,-64*dt).multiplyScalar(Math.max(0,1-16*dt));g.off.addScaledVector(g.offV,dt);g.position.add(g.off);
    // suspension: pitch on acceleration, roll in turns, from the car's own-frame acceleration
    {const ndt=Math.max(.005,dt),v=g.lp?g.position.clone().sub(g.lp).divideScalar(ndt):V3(0,0,0),ac=g.lv?v.clone().sub(g.lv).divideScalar(ndt).applyQuaternion(g.qb.clone().invert()):V3(0,0,0);g.lp=g.position.clone();g.lv=v;
      const gr=g.position.y<.6,cl=(x,m)=>Math.max(-m,Math.min(m,x)),e=1-Math.exp(-dt*6);g.lean.x+=((gr?cl(-ac.z*.0012,.1):0)-g.lean.x)*e;g.lean.y+=((gr?cl(ac.x*.0009,.07):0)-g.lean.y)*e;
      g.quaternion.copy(g.qb).multiply(new T.Quaternion().setFromEuler(new T.Euler(g.lean.x,0,g.lean.y)))}
    if(G3.cshadow){const cs=G3.cshadow[i];cs.visible=g.visible;if(g.visible){const hh=Math.max(0,g.position.y);cs.position.set(g.position.x,.05,g.position.z);const fw=V3(1,0,0).applyQuaternion(g.quaternion);cs.rotation.z=Math.atan2(-fw.z,fw.x);const sk=1+hh*.05;cs.scale.set(sk,sk,1);cs.material.opacity=.62*Math.max(0,1-hh/14)}}
    g.spd=sp;for(const w of g.wheels)w.children.forEach(m=>m.rotation.z-=sp*dt*40);
    if(g.flame.visible){const ln=.55+Math.min(1.1,(g.spd||0)/Math.max(1,RD.spd)*.75),fk=ln*(.85+Math.random()*.3),pu=.8+Math.random()*.3;g.flame.scale.set(fk,1,1);
      const fo=g.fmat[1].uniforms;fo.t.value=(fo.t.value+dt*2.3+Math.random()*.04)%1;fo.op.value=.38+Math.random()*.14;g.fmat[0].uniforms.op.value=.85+Math.random()*.2;g.fglow.scale.set(.75*pu/fk,.75*pu,1);g.bglow.material.opacity=(.26+Math.random()*.1)*Math.max(0,1-g.position.y/6);
      if(RD.parts.length<850&&Math.random()<.6){const sp=V3(-1.6,.62,(Math.random()-.5)*.2).applyMatrix4(g.matrixWorld);RD.parts.push({x:sp.x/FX,y:sp.z/FZ,z:sp.y/HS,vx:(Math.random()-.5)*.14,vy:(Math.random()-.5)*.14,vz:.1+Math.random()*.3,life:.3+Math.random()*.2,max:.5,col:Math.random()<.5?'#ffffff':PK(g.boost.p),sz:.004,g:1.4})}
      if(live&&G3.smoke&&Math.random()<dt*7)for(let q=G3.smoke.length-1;q>=24;q--){const p=G3.smoke[q];if(p.life>0)continue;p.s.position.copy(V3(-2.4-fk,.6,0).applyMatrix4(g.matrixWorld));p.v.set((Math.random()-.5)*1.5,.6+Math.random(),(Math.random()-.5)*1.5);p.max=p.life=.7+Math.random()*.4;p.sz=.9+Math.random()*.6;p.o=.3;break}// boost smoke uses the back half of the pool, the front half stays for goal smoke
      if(RD.parts.length<850){const bk=V3(-2.5,.9,0).applyMatrix4(g.matrixWorld);RD.parts.push({x:bk.x/FX,y:bk.z/FZ,z:bk.y/HS,vx:(Math.random()-.5)*.05,vy:(Math.random()-.5)*.05,vz:.02,life:.45,max:.45,col:PK(g.boost.p),sz:.006,g:0})}}});
  // boost pads: big pads picked up and respawning
  if(live&&!G3.padT)G3.padT=G3.orbs.map(()=>0);
  if(live)G3.orbs.forEach((o,j)=>{if(G3.padT[j]>now){o.visible=false;return}o.visible=true;for(const g of G3.cars){if(!g.visible)continue;const dx=g.position.x-o.position.x,dz=g.position.z-o.position.z;if(dx*dx+dz*dz<9&&g.position.y<2){G3.padT[j]=now+10/(3*RD.spd);o.visible=false;SND.chime();for(let q=0;q<14;q++)RD.parts.push({x:o.position.x/FX,y:o.position.z/FZ,z:.03,vx:(Math.random()-.5)*.5,vy:(Math.random()-.5)*.5,vz:.3+Math.random()*.5,life:.5,max:.5,col:'#ffc24a',sz:.006,g:1.2});break}}});
  else if(G3.orbs)G3.orbs.forEach(o=>o.visible=true);
  // replay
  const rp=G3.rp&&now>=G3.rp.at&&now<G3.rp.at+G3.rp.len;
  if(live&&!rp){G3.rec.push({t:now,c:G3.cars.map(g=>[g.position.clone(),g.quaternion.clone(),g.visible,g.flame.visible]),b:bp.clone(),lt:G3.lastTeam});while(G3.rec.length&&G3.rec[0].t<now-5)G3.rec.shift()}
  if(rp){const tt=G3.rp.from+(now-G3.rp.at)*G3.rp.sp;let j=G3.rec.findIndex(f=>f.t>=tt);if(j<0)j=G3.rec.length-1;const rf=G3.rec[j],r0=G3.rec[Math.max(0,j-1)];if(rf){const u=rf.t>r0.t?clamp((tt-r0.t)/(rf.t-r0.t),0,1):1;rf.c.forEach((s,i)=>{const g=G3.cars[i];if(!g)return;const s0=r0.c[i];g.position.lerpVectors(s0[0],s[0],u);g.quaternion.slerpQuaternions(s0[1],s[1],u);g.visible=s[2];g.flame.visible=s[3]});bp=r0.b.clone().lerp(rf.b,u);G3.lastTeam=rf.lt}}// slow-motion replay: interpolate between recorded frames instead of repeating them
  if(G3.rpl)G3.rpl.style.opacity=rp?1:0;if(live&&!!rp!==!!G3.rpWas){g3Fade();SND.whoosh()}G3.rpWas=!!rp;G3.snapAll=false;{let nb=0,sp=0;G3.cars.forEach(g=>{if(g.visible&&g.flame.visible)nb++});RD.cars.forEach(c=>sp+=c.sp||0);SND.frame(live&&UI.tab==='match',nb,sp/6*A3.FX,Math.max(0,(Math.abs(bp.x)-A3.FX*.5)/(A3.FX*.5)))}
  // ball
  // ball: a scripted position jump goes into an offset that springs back, instead of a one-frame teleport
  {const B=G3.bsm||(G3.bsm={raw:null,v:V3(0,0,0),off:V3(0,0,0),ov:V3(0,0,0)});const ndt=Math.max(.005,dt);
    if(!live||rp||!B.raw||bp.distanceTo(B.raw)>15){B.off.set(0,0,0);B.ov.set(0,0,0);B.v.set(0,0,0)}
    else{const e=bp.clone().sub(B.raw).addScaledVector(B.v,-dt);let ab=V3(0,0,0);if(e.length()>2.5){ab=e;B.off.sub(e)}B.v.copy(bp).sub(B.raw).sub(ab).divideScalar(ndt)}
    B.raw=bp.clone();spring(B.off,B.ov,V3(0,0,0),10,dt);bp=bp.clone().add(B.off)}
  const bx=bp.x,bz=bp.z,by=bp.y;const prevB=G3.bpos||bp.clone();const dB=bp.clone().sub(prevB),LB=dB.length();
  if(LB>1e-4&&LB<25){const ax=V3(0,1,0).cross(dB);if(ax.lengthSq()>1e-8)G3.ball.quaternion.premultiply(new T.Quaternion().setFromAxisAngle(ax.normalize(),LB/BR))}
  G3.bpos=bp.clone();
  const ltc=G3.lastTeam===0||G3.lastTeam===1?TC[G3.lastTeam][0]:'#ffffff';
  if(live&&LB/Math.max(dt,.005)>20&&RD.parts.length<850&&G3.ball.visible!==false)RD.parts.push({x:bx/FX,y:bz/FZ,z:(by-.3)/HS,vx:0,vy:0,vz:0,life:.5,max:.5,col:ltc,sz:.006,g:0});
  G3.ball.visible=rp?true:!RD.hideBall;G3.ball.position.copy(bp);G3.ball.material.emissive.set(ltc);G3.ball.material.emissiveIntensity=G3.lastTeam===undefined?.35:1.1;
  G3.bring.visible=G3.ball.visible;G3.bring.position.set(bx,.08,bz);G3.bring.material.color.set(ltc).multiplyScalar(2);G3.bring.material.opacity=.25+.45*Math.max(0,1-(by-BR)/14);
  if(G3.bshadow){G3.bshadow.visible=G3.ball.visible;G3.bshadow.position.set(bx,.1,bz);const s=1+Math.min(2,(by-BR)/10);G3.bshadow.scale.set(s,s,s);G3.bshadow.material.opacity=.5/s}
  const b={z:(by-BR)/HS};
  // particles
  const n=Math.min(RD.parts.length,G3.MAXP);const tmp=new T.Color();for(let i=0;i<n;i++){const p=RD.parts[i];G3.pp[i*3]=p.x*FX;G3.pp[i*3+1]=p.z*HS+.3;G3.pp[i*3+2]=p.y*FZ;tmp.set(p.col);const k=Math.max(0,p.life/p.max)*2.2;G3.pc[i*3]=tmp.r*k;G3.pc[i*3+1]=tmp.g*k;G3.pc[i*3+2]=tmp.b*k}
  G3.pts.geometry.setDrawRange(0,n);G3.pts.geometry.attributes.position.needsUpdate=true;G3.pts.geometry.attributes.color.needsUpdate=true;
  G3.rings.forEach((m,i)=>{const r=RD.rings[i];if(!r){m.visible=false;return}m.visible=true;m.position.set(r.x*FX,.15,r.y*FZ);const s=Math.max(.1,r.r*FX);m.scale.set(s,s,s);m.material.color.set(r.col).multiplyScalar(2.5);m.material.opacity=Math.min(1,r.life*1.5)});
  if(RD.boom){G3.goalT=now;G3.goalSide=RD.boom.side;G3.boomPos=new T.Vector3(RD.boom.side===0?FX:-FX,3,bz);const sg=G3.cars[G3.lastIdx];const sty=sg&&RD.cars[G3.lastIdx]&&RD.cars[G3.lastIdx].team===RD.boom.side?sg.fx:0;if(live)try{g3GoalFx(sty||0,RD.boom.side,Math.max(-A3.GW,Math.min(A3.GW,bz)))}catch(e){console.warn(e)}RD.boom=null;if(live&&RD.spd<4&&G3.rec.length>20)G3.rp={at:now+1.3,from:now-3.1,sp:.55,len:3.1/.55,side:G3.goalSide}}
  const ge=now-G3.goalT;if(ge<1.1){const s=2+ge*16;G3.shock.visible=true;G3.shock.position.copy(G3.boomPos);G3.shock.scale.set(s,s*.6,s);G3.shock.material.color.set(TC[G3.goalSide][0]).multiplyScalar(2);G3.shock.material.opacity=Math.max(0,.3*(1-ge/1.1))}else G3.shock.visible=false;
  // animated bits
  G3.orbs.forEach((o,i)=>{o.position.y=1.6+Math.sin(now*2+i)*.25;o.rotation.y=now});G3.led.offset.x=(now*.03)%1;
  G3.goals.forEach((g,i)=>{const hot=ge<2.5&&G3.goalSide!==undefined&&((G3.goalSide===0&&i===1)||(G3.goalSide===1&&i===0));g.gl.intensity=hot?6+Math.sin(now*30)*2:1.6});
  G3.bloom.strength=.6+(ge<1?(1-ge)*.8:0)+RD.flash*.3+Math.max(0,.6-(now-(G3.flashT||0))*2)+Math.max(0,.25-(now-(G3.hitT||0))*1.5);
  G3.bloom.strength*=G3.bk||1;
  // camera
  const cam=G3.cam,asp=G3.w/Math.max(1,G3.h),far=asp<1.2?1.5:asp<1.5?1.2:1;const tp=new T.Vector3(),tl=new T.Vector3();let ci3=-1;const wasCar=G3.carCamOn;G3.fovT=42;G3.hideTag=-1;
  if(!live){const a=(now-G3.t0)*.12;tp.set(Math.sin(a)*86*far,38*far,Math.cos(a)*76*far);tl.set(0,0,0);G3.cpos.lerp(tp,Math.min(1,dt*2));G3.look.lerp(tl,Math.min(1,dt*2));if(G3.snapO||!G3.lastLive){G3.cpos.copy(tp);G3.look.copy(tl);G3.snapO=false}}
  else{if(rp){const sd=G3.rp.side===0?1:-1;const tt=(now-G3.rp.at)/G3.rp.len;tp.set(bx-sd*(24-tt*5),Math.max(7,by+6+tt*3),bz*.6+12*Math.sin(tt*2-1)*(bz>0?-1:1));tl.set(bx+sd*5,by*.6+1,bz*.8);G3.cpos.copy(G3.rpc?G3.cpos.lerp(tp,Math.min(1,dt*4)):tp);G3.rpc=true;G3.look.copy(tl)}
    else if(G3.cam3&&G3.cam3!=='tv'&&UI.tab==='match'&&(ci3=g3CamCar(now,sc,k,bp))>=0){const g=G3.cars[ci3];const cp=g.position.clone();const d=bp.clone().sub(cp);let dh=V3(d.x,d.y*.3,d.z);if(dh.lengthSq()<2)dh=V3(1,0,0).applyQuaternion(g.quaternion).setY(0);if(dh.lengthSq()<1e-4)dh=V3(1,0,0);dh.normalize();
      const ct=cp.clone().addScaledVector(dh,-11).add(V3(0,4.3+Math.max(0,cp.y*.15),0));const inG=Math.abs(ct.z)<A3.GW-1;ct.x=Math.max(-FX-(inG?A3.GD-1:-1),Math.min(FX+(inG?A3.GD-1:-1),ct.x));ct.z=Math.max(-FZ+1.2,Math.min(FZ-1.2,ct.z));ct.y=Math.max(1.4,Math.min(A3.WH+8,ct.y));
      const lk=cp.clone().addScaledVector(dh,12).add(V3(0,1.5,0)).lerp(bp,.5);if(!G3.carCamOn){G3.cpos.copy(ct);G3.look.copy(lk);G3.carCamOn=true}G3.cpos.lerp(ct,Math.min(1,dt*8));G3.look.lerp(lk,Math.min(1,dt*10));G3.fovT=g.flame.visible?80:74;G3.hideTag=ci3}
    else if(ge<(G3.rp?1.3:2.6)&&G3.boomPos&&!(sc&&sc.kind==='kick')){G3.rpc=false;const sd=G3.goalSide===0?1:-1,a=ge*.35;tp.set(sd*(FX-36+ge*2),12+ge*1.5,G3.boomPos.z*.3+16*Math.sin(a+.5));tl.set(sd*(FX-3),3.5,G3.boomPos.z*.4)}
    else if(sc&&sc.kind==='kick'&&k<sc.wait+.25){G3.rpc=false;tp.set(0,46*far,FZ+8+(far-1)*30);tl.set(0,0,-5)}
    else{G3.rpc=false;const lx=Math.max(-FX*.7,Math.min(FX*.7,bx*.85));tp.set(lx,40*far+Math.max(0,by-4)*.7,FZ+6+(far-1)*30);tl.set(bx*.9,by*.3,bz*.5-4)}
    if(!rp&&ci3<0){G3.cvel=G3.cvel||V3(0,0,0);G3.lvel=G3.lvel||V3(0,0,0);if(!G3.lastLive||wasCar||(sc&&sc.kind==='kick'&&sc.wait&&k<.05)){G3.cpos.copy(tp);G3.look.copy(tl);G3.cvel.set(0,0,0);G3.lvel.set(0,0,0)}spring(G3.cpos,G3.cvel,tp,ge<2.6?4.8:4,dt);spring(G3.look,G3.lvel,tl,5.8,dt)}}
  if(ci3<0){if(wasCar){G3.carCamOn=false}}G3.near.forEach(m=>m.visible=!live||ci3>=0);G3.lastLive=live;if(Math.abs(cam.fov-G3.fovT)>.1){cam.fov+=(G3.fovT-cam.fov)*Math.min(1,dt*6);if(Math.abs(cam.fov-G3.fovT)<.2)cam.fov=G3.fovT;cam.updateProjectionMatrix()}cam.position.copy(G3.cpos);if(ci3>=0&&G3.cars[ci3].flame.visible){cam.position.x+=(Math.random()-.5)*.08;cam.position.y+=(Math.random()-.5)*.08}if(RD.shake>0){cam.position.x+=(Math.random()-.5)*RD.shake*1.4;cam.position.y+=(Math.random()-.5)*RD.shake*1.4}cam.lookAt(G3.look);
  (()=>{G3.q=G3.q??2;G3.fc=(G3.fc||0)+1;G3.ft=(G3.ft||0)+dt;if(G3.ft>3){const fps=G3.fc/G3.ft;G3.fc=0;G3.ft=0;G3.fps=fps;if(fps<38&&G3.q>0){G3.q--;if(G3.q===1){G3.spots.forEach(l=>l.visible=false);G3.scene.traverse(o=>{if(o.material&&o.material.isMeshStandardMaterial)o.material.needsUpdate=true})}else{G3.r.setPixelRatio(1);G3.w=0}}}
    if(G3.ctex){const hype=Math.max(0,1-(now-(G3.flashT||0))/4);G3.ctex.offset.y=Math.abs(Math.sin(now*(6+hype*6)))*(.002+hype*.012)}
    if(G3.smoke)for(const p of G3.smoke){if(p.life<=0){p.s.visible=false;continue}p.life-=dt;const u=1-p.life/p.max;p.s.position.addScaledVector(p.v,dt);p.v.multiplyScalar(1-dt*.8);p.v.y+=dt*1.2;const sz=p.sz*(1+u*2.2);p.s.scale.set(sz,sz,1);p.s.material.opacity=.42*Math.sin(Math.min(1,u*1.2)*Math.PI)*(1-u*.4)*(p.o||1);p.s.visible=true}
    if(G3.fin)G3.fin.uniforms.ca.value=.0012+Math.max(0,.006-(now-(G3.flashT||0))*.006)})();if(!G3.v2)G3.comp.render(dt);
  // name tags
  if(G3.tags){if(!live||rp){G3.tags.innerHTML='';G3.tagEls=[]}else{if(G3.tagEls.length!==RD.cars.length){G3.tags.innerHTML=RD.cars.map(c=>`<span class="tg ${c.team?'o':'b'}">${esc(c.name.split(' ')[0])}</span>`).join('');G3.tagEls=[...G3.tags.children]}
    const v=G3.v;RD.cars.forEach((c,i)=>{const el=G3.tagEls[i];if(!el)return;if(!c.vis||i===G3.hideTag){el.style.opacity=0;return}v.set(c.x*FX,(c.h||0)+3.4,c.y*FZ).project(cam);el.style.opacity=v.z<1?1:0;el.style.transform=`translate(${(v.x+1)/2*G3.w}px,${(1-v.y)/2*G3.h}px) translate(-50%,-100%)`})}}
}
function g3Fade(){const f=G3.fade;if(!f)return;f.style.transition='none';f.style.opacity=1;void f.offsetWidth;f.style.transition='opacity .4s ease-out';f.style.opacity=0}
function P3(p,v,life,col,g,sz){const {FX,FZ,HS}=A3;if(RD.parts.length>1400)return;RD.parts.push({x:p.x/FX,y:p.z/FZ,z:p.y/HS,vx:v.x/FX,vy:v.z/FZ,vz:v.y/HS,life,max:life,col,sz:sz||.006,g:(g??30)/HS})}
function g3Bolt(a,b,col){const T=THREE;const pts=[];const n=14;for(let i=0;i<=n;i++){const p=a.clone().lerp(b,i/n);if(i&&i<n)p.add(V3(RND(-2.2,2.2),RND(-1,1),RND(-2.2,2.2)));pts.push(p)}
  const ln=new T.Line(new T.BufferGeometry().setFromPoints(pts),new T.LineBasicMaterial({color:col,toneMapped:false,transparent:true}));G3.scene.add(ln);G3.tmp.push({o:ln,until:performance.now()/1000+.35})}
function g3GoalFx(style,side,z){SND.goal();const {FX,GH}=A3;const sd=side===0?1:-1,gx=sd*FX;const now=performance.now()/1000;const tc=TC[side];const C=V3(gx-sd*2,GH*.5,z);G3.sched.push({t:now+.18,f:()=>g3Smoke(C,26,sd)});
  // shockwave pushes nearby cars
  RD.cars.forEach((c,i)=>{const g=G3.cars[i];if(!g||!g.visible)return;const d=g.position.distanceTo(C);if(d<30&&!(G3.sc&&G3.sc.acts&&G3.sc.acts[i]&&(now-G3.sc.t0)/G3.sc.dur<=1)){c.vh=Math.max(c.vh||0,12*(1-d/30)+3);const dx=(g.position.x-C.x)/(d||1),dz=(g.position.z-C.z)/(d||1);c.vx+=dx*1.4/ (1+d*.05);c.vy+=dz*1.4*FX/A3.FZ/(1+d*.05)}});
  if(style===1){for(let r=0;r<7;r++){const at=now+r*.12;const o=V3(gx-sd*RND(2,10),1,z+RND(-10,10));G3.sched.push({t:at,f:()=>P3(o,V3(0,38,0),.55,'#ffffff',30,.004)});
      G3.sched.push({t:at+.55,f:()=>{SND.pop();const q=o.clone().setY(RND(14,22));const cl=[tc[0],tc[2],'#ffe07a','#ffffff',PK(['#ff4b6e','#7dff9b','#c77dff'])];for(let i=0;i<70;i++){const v=V3(RND(-1,1),RND(-1,1),RND(-1,1)).normalize().multiplyScalar(RND(10,22));P3(q,v,RND(.8,1.4),cl[i%cl.length],10,.007)}G3.flashT=performance.now()/1000}})}}
  else if(style===2){for(let r=0;r<6;r++)G3.sched.push({t:now+r*.13,f:()=>{SND.burst(4000,.5,.3,.25,'highpass');const top=V3(gx-sd*RND(0,14),48,z+RND(-14,14));g3Bolt(top,V3(gx-sd*RND(0,4),1,z+RND(-5,5)),new THREE.Color(...(side===0?[2,2.6,4]:[4,2.6,1.4])));G3.flashT=performance.now()/1000;for(let i=0;i<20;i++)P3(V3(gx-sd*2,1,z),V3(RND(-14,14),RND(4,16),RND(-14,14)),.5,'#ffffff',30,.005)}})}
  else if(style===3){const cl=['#ff4b6e','#ffd24a','#4aa3ff','#7dff9b','#ffffff','#c77dff',tc[0]];for(let i=0;i<260;i++)P3(C.clone().add(V3(RND(-2,2),RND(0,3),RND(-6,6))),V3(-sd*RND(4,24),RND(10,30),RND(-16,16)),RND(1.6,2.8),cl[i%cl.length],7,.006)}
  else if(style===4){for(let i=0;i<200;i++){const a=i*.35,r=2+i*.06,h=i*.12;const p=V3(gx-sd*4+Math.cos(a)*r*.6,1+h*.2,z+Math.sin(a)*r);P3(p,V3(-Math.sin(a)*8*.6,12+h,Math.cos(a)*8),1.1+i*.004,i%3?tc[0]:'#ffffff',4,.006)}
    for(let j=0;j<3;j++)G3.sched.push({t:now+j*.2,f:()=>RD.rings.push({x:(gx-sd*4)/FX,y:z/A3.FZ,r:0,max:.35,life:.8,col:tc[2]})})}
  else{for(let i=0;i<120;i++){const v=V3(-sd*RND(0,1),RND(-.3,1),RND(-1,1)).normalize().multiplyScalar(RND(14,34));P3(C,v,RND(.6,1.2),i%2?tc[0]:'#ffffff',20,.007)}}}
function g3Touches(sc,k){for(const t of sc.T){if(t.i<0||t.fx||k<t.k)continue;t.fx=true;const p=chBall(sc,t.k);const c=RD.cars[t.i];const col=c?TC[c.team][2]:'#fff';for(let j=0;j<14;j++)P3(p,V3(RND(-12,12),RND(-4,12),RND(-12,12)),.3,j%2?col:'#ffffff',20,.005);if(p.y<3)RD.rings.push({x:p.x/A3.FX,y:p.z/A3.FZ,r:0,max:.05,life:.35,col});G3.hitT=performance.now()/1000;SND.hit(t.st==='flip'||t.st==='diag'?1:.6)}}
window.G3fx=(s,side,z)=>g3GoalFx(s,side,z);
function g3CamCar(now,sc,k,bp){const vis=i=>G3.cars[i]&&G3.cars[i].visible;
  if(G3.cam3!=='auto'){const i=+G3.cam3;if(vis(i))return i;for(const j of [0,1,2])if(vis(j))return j;return -1}
  let lt=-1;if(sc&&sc.T)for(const t of sc.T)if(t.k<=k&&t.i>=0)lt=t.i;let near=-1,nd=1e9;G3.cars.forEach((g,i)=>{if(!g.visible)return;const d=g.position.distanceTo(bp);if(d<nd){nd=d;near=i}});
  const cand=lt>=0&&vis(lt)?lt:near;if(G3.camCar===undefined||!vis(G3.camCar)||(cand!==G3.camCar&&now-(G3.camHold||0)>1.8)){G3.camCar=cand;G3.camHold=now}return G3.camCar}
function g3Loading(cv){const x=cv.getContext('2d');const W=cv.width,H=cv.height;x.fillStyle='#04060a';x.fillRect(0,0,W,H);const g=x.createRadialGradient(W/2,H/2,0,W/2,H/2,W*.6);g.addColorStop(0,'#13213a');g.addColorStop(1,'#04060a');x.fillStyle=g;x.fillRect(0,0,W,H);
  x.fillStyle='#cfe0ff';x.font=`700 ${Math.round(H*.05)}px "Chakra Petch","Chakra Petch RLM",sans-serif`;x.textAlign='center';x.fillText('Chargement de l’arène 3D…',W/2,H/2);const t=performance.now()/600;x.fillStyle='#ff9233';x.fillRect(W/2-60+Math.sin(t)*50,H/2+H*.05,20,4)}
function g3Idle(){if(G3.idle)return;const step=now=>{const c=$('#cv');if(!c||!G3.ok||(UI.tab==='match'&&M.stage==='live')||DEMO.raf){G3.idle=0;return}rdFrame(c,now);G3.idle=requestAnimationFrame(step)};G3.snapO=true;G3.idle=requestAnimationFrame(step)}
