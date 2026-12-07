/* RL Manager · Match 3D : rendu, arène, stades, chorégraphie.
   Scripts classiques chargés dans l'ordre par index.html (pas de modules : le jeu s'ouvre aussi en double-cliquant index.html). */
/* ---------- 3D match renderer ---------- */
const RD={parts:[],rings:[],cars:[],ball:{x:0,y:0,z:0},b0:{x:0,y:0},b1:{x:0,y:0},bt0:0,bdur:1,bh:0,cam:0,shake:0,flash:0,spd:1,t:0,trail:[],led:0};
const TC=[['#3d8cff','#163f8c','#9cc6ff','#7fb8ff'],['#ff9233','#8f430b','#ffcf9a','#ffb15c']];
function rdSet(pos){RD.cars=pos.map((q,i)=>({x:q.x,y:q.y,vx:0,vy:0,a:q.team===0?0:Math.PI,tx:q.x,ty:q.y,vis:!q.absent,absent:!!q.absent,team:q.team,name:q.name,boost:33,sp:0}));RD.ball={x:0,y:0,z:0};RD.b0={x:0,y:0};RD.b1={x:0,y:0};RD.bh=0;RD.parts=[];RD.rings=[];RD.trail=[];RD.cam=0;RD.flash=0;RD.shake=0;RD.goalAt=0;RD.hideBall=false;RD.boom=null;RD.first=true;RD.cars.forEach(c=>{c.a=Math.atan2(-c.y,-c.x)});if(typeof G3!=='undefined'){G3.bs=null;G3.sc=null;G3.lastTeam=undefined}}
function rdEvent(ev,ms,now){RD.kickReset=ev.kind==='kick'&&(RD.reset||RD.first);RD.first=false;
  if(ev.kind==='kick'&&RD.reset){RD.reset=false;RD.cars.forEach((c,i)=>{const q=ev.pos[i];c.x=q.x;c.y=q.y;c.vx=c.vy=0;c.a=Math.atan2(-q.y,-q.x);c.vis=!q.absent});RD.ball={x:0,y:0,z:0};RD.parts=[];RD.hideBall=false}
  ev.pos.forEach((q,i)=>{const c=RD.cars[i];if(!c)return;c.tx=q.x;c.ty=q.y;c.boost=q.boost??c.boost;if(!q.vis&&c.vis){burst(c.x,c.y,.03,40,['#ff8a1f','#ffd25c','#3a3f48','#ffffff'],.9);RD.rings.push({x:c.x,y:c.y,r:0,max:.12,life:.6,col:'#ff8a1f'});RD.shake=Math.max(RD.shake,.4);if(typeof SND!=='undefined')SND.boom(.7)}if(q.vis&&!c.vis){c.x=q.x;c.y=q.y}c.vis=q.vis});
  RD.b0={x:RD.ball.x,y:RD.ball.y};RD.b1=ev.ball;RD.bt0=now;RD.bdur=ms*(ev.kind==='goal'?.42:.72);
  RD.bh=ev.kind==='goal'?(/aérien|volée|touche/.test(ev.txt)?.22:.07):ev.kind==='save'?.16:ev.kind==='prog'?(/aérien/.test(ev.txt)?.3:.1):.05;
  if(ev.kind==='goal'){RD.goalAt=now+RD.bdur;RD.goalSide=ev.goal;RD.reset=true}
  try{chStart(ev,ms,now)}catch(e){console.warn(e);G3.sc=null}
}
function burst(x,y,z,n,cols,pw){for(let i=0;i<n;i++){const a=Math.random()*Math.PI*2,s=(.2+Math.random())*pw;RD.parts.push({x,y,z,vx:Math.cos(a)*s,vy:Math.sin(a)*s*.8,vz:(.3+Math.random()*1.2)*pw,life:.6+Math.random()*.9,max:1.5,col:cols[i%cols.length],sz:.004+Math.random()*.006,g:1.8})}}
function goalFx(side){const gx=side===0?1.02:-1.02,cols=[TC[side][0],TC[side][2],'#ffffff','#ffe07a'];for(let i=0;i<170;i++){const a=(Math.random()-.5)*Math.PI*1.1,s=.3+Math.random()*1.5;RD.parts.push({x:gx,y:RD.ball.y,z:.06,vx:-Math.sign(gx)*Math.cos(a)*s,vy:Math.sin(a)*s,vz:.4+Math.random()*1.8,life:.8+Math.random()*1.2,max:2,col:cols[i%4],sz:.004+Math.random()*.008,g:1.4})}
  RD.rings.push({x:gx,y:RD.ball.y,r:0,max:.5,life:.9,col:TC[side][0]});RD.flash=1;RD.shake=1;RD.boom={side};RD.hideBall=true}
function rdUpdate(dt,now){const maxV=1.6*RD.spd;
  const wrap=x=>{while(x>Math.PI)x-=2*Math.PI;while(x<-Math.PI)x+=2*Math.PI;return x};
  for(const c of RD.cars){const dx=c.tx-c.x,dy=c.ty-c.y,d=Math.hypot(dx,dy);if(c.s===undefined)c.s=Math.hypot(c.vx||0,c.vy||0);if(c.a===undefined)c.a=0;
    const ta=d>.03?Math.atan2(dy,dx):Math.atan2(RD.ball.y-c.y,RD.ball.x-c.x);let da=wrap(ta-c.a);
    if(c.vis&&d>.55&&Math.abs(da)>2.8&&!(c.h>0)&&c.hf===undefined&&now>(c.hfCd||0)&&c.s<maxV*.5){c.a=wrap(c.a+Math.PI);c.s*=.45;da=wrap(ta-c.a);c.hfReq=true;c.hfCd=now+6000}
    const tr=(Math.abs(da)>1.1?5.2:3)*Math.max(1,RD.spd*.7);c.a+=Math.max(-tr*dt,Math.min(tr*dt,da));
    const want=d>.03?Math.min(maxV,d*3.4)*(Math.abs(da)>1.4?.35:.55+.45*Math.cos(da)):0;c.s+=(want-c.s)*Math.min(1,dt*(want>c.s?2.4:3.6));
    c.vx=Math.cos(c.a)*c.s;c.vy=Math.sin(c.a)*c.s;c.x+=c.vx*dt;c.y+=c.vy*dt;c.x=Math.max(-.97,Math.min(.97,c.x));c.y=Math.max(-.95,Math.min(.95,c.y));c.sp=Math.abs(c.s);
    if(c.vis&&c.sp>maxV*.5&&RD.parts.length<700){const ca=Math.cos(c.a),sa=Math.sin(c.a);for(let j=0;j<2;j++)RD.parts.push({x:c.x-ca*.04,y:c.y-sa*.04,z:.012,vx:-ca*.25+(Math.random()-.5)*.15,vy:-sa*.25+(Math.random()-.5)*.15,vz:.05,life:.28,max:.28,col:j?'#fff3c4':TC[c.team][3],sz:.006,g:0})}}
  const k=clamp((now-RD.bt0)/RD.bdur,0,1),e=1-Math.pow(1-k,2.2);RD.ball.x=RD.b0.x+(RD.b1.x-RD.b0.x)*e;RD.ball.y=RD.b0.y+(RD.b1.y-RD.b0.y)*e;RD.ball.z=Math.sin(k*Math.PI)*RD.bh;
  if(RD.goalAt&&now>=RD.goalAt){RD.goalAt=0;goalFx(RD.goalSide)}
  for(const p of RD.parts){p.x+=p.vx*dt;p.y+=p.vy*dt;p.z+=p.vz*dt;p.vz-=p.g*dt;if(p.z<0){p.z=0;p.vz*=-.35;p.vx*=.7;p.vy*=.7}p.life-=dt}RD.parts=RD.parts.filter(p=>p.life>0);
  for(const r of RD.rings){r.life-=dt;r.r+=dt*r.max*1.8}RD.rings=RD.rings.filter(r=>r.life>0);
  RD.cam+=(clamp(RD.ball.x*.6*(RD.zoom||1),-.42*(RD.zoom||1),.42*(RD.zoom||1))-RD.cam)*Math.min(1,dt*2.2);RD.shake=Math.max(0,RD.shake-dt*1.8);RD.flash=Math.max(0,RD.flash-dt*2.4);RD.led+=dt;
}
function crowdCanvas(W,H){const c=document.createElement('canvas');c.width=Math.round(W*1.75);c.height=Math.round(H*.42);const x=c.getContext('2d');let s=4242;const r=()=>(s=s*16807%2147483647)/2147483647;
  const g=x.createLinearGradient(0,0,0,c.height);g.addColorStop(0,'#03050a');g.addColorStop(.35,'#0a0f1a');g.addColorStop(1,'#172033');x.fillStyle=g;x.fillRect(0,0,c.width,c.height);
  const rows=26;for(let j=0;j<rows;j++){const t=j/(rows-1);const y=c.height*(.2+t*.78);const sz=(1.1+t*2.6)*(W/1200)*2;x.fillStyle=`rgba(255,255,255,${.02+t*.03})`;if(j%6===0)x.fillRect(0,y+sz*1.2,c.width,Math.max(1,sz*.5));
    for(let i=0;i<c.width;i+=sz*2.3){const side=i/c.width;const rr=r();const col=rr<.32?(side<.5?'#3d8cff':'#ff9233'):rr<.42?(side<.5?'#ff9233':'#3d8cff'):rr<.75?`hsl(${220+r()*30} 15% ${18+t*22}%)`:`hsl(${r()*360} 30% ${25+t*20}%)`;x.globalAlpha=.55+t*.4;x.fillStyle=col;x.fillRect(i,y,sz*1.5,sz*1.4);x.beginPath();x.arc(i+sz*.75,y-sz*.35,sz*.6,0,7);x.fillStyle=`hsl(25 30% ${30+r()*25}%)`;x.fill()}}
  x.globalAlpha=1;return c}
function rdDraw(cv){if(G3.ok){try{g3Draw(cv);if(G3.v2)v2Draw(cv);return}catch(e){console.warn(e);G3.ok=false;G3.fail=true;cv.style.visibility='';if(G3.cv)G3.cv.remove();if(G3.tags)G3.tags.remove()}}if(v2On(cv)){v2Draw(cv);return}if(G3.loading){g3Loading(cv);return}const x=cv.getContext('2d');const W=cv.width,H=cv.height,d=cv._d||1;if(W<20)return;
  const zf=1.85,zn=1,nearY=.985*H,farY=.36*H,K=(nearY-farY)/(1/zn-1/zf),hz=nearY-K/zn;RD.W=W;RD.H=H;RD.zoom=W/d<560?1.45:1;RD.SC=W*.53*RD.zoom;const EW=RD.SC/.53;
  const sh=RD.shake*W*.006;const ox=(Math.random()-.5)*sh,oy=(Math.random()-.5)*sh;
  const P=(fx,fy,h)=>{const z=zf-(zf-zn)*(fy+1)/2;return [W/2+(fx-RD.cam)*RD.SC/z+ox,hz+K/z-(h||0)*H*1.25/z+oy,1/z]};
  const poly=pts=>{x.beginPath();pts.forEach((p,i)=>i?x.lineTo(p[0],p[1]):x.moveTo(p[0],p[1]));x.closePath()};
  {const bgg=x.createLinearGradient(0,0,0,H);bgg.addColorStop(0,'#03050a');bgg.addColorStop(.45,'#0d1524');bgg.addColorStop(1,'#08110c');x.fillStyle=bgg;x.fillRect(0,0,W,H)}
  if(!RD.crowd||RD.crowd._w!==W||RD.crowd._h!==H){RD.crowd=crowdCanvas(W,H);RD.crowd._w=W;RD.crowd._h=H}
  x.drawImage(RD.crowd,-W*.375-RD.cam*W*.12+ox,oy*.5);
  for(let i=0;i<7;i++){const lx=W*(i+.5)/7-RD.cam*W*.1;const gr=x.createRadialGradient(lx,0,0,lx,0,H*.45);gr.addColorStop(0,'rgba(220,235,255,.22)');gr.addColorStop(1,'rgba(220,235,255,0)');x.fillStyle=gr;x.fillRect(lx-H*.45,0,H*.9,H*.45);x.fillStyle='#f4f8ff';x.beginPath();x.arc(lx,H*.02,2.2*d,0,7);x.fill()}
  for(let i=0;i<14;i++){const tw=Math.sin(RD.led*3+i*7.3);if(tw>.92){x.fillStyle='#fff';x.beginPath();x.arc((i*137.5%100)/100*W,H*(.1+(i*53%23)/100),1.6*d,0,7);x.fill()}}
  const b0=P(-1.25,-1.06,0),b1=P(1.25,-1.06,0),bt=P(-1.25,-1.06,.05);const bh=b0[1]-bt[1];const lg=x.createLinearGradient(0,bt[1],0,b0[1]);lg.addColorStop(0,'#0b1220');lg.addColorStop(1,'#111b30');x.fillStyle=lg;x.fillRect(b0[0],bt[1],b1[0]-b0[0],bh);
  x.save();x.beginPath();x.rect(b0[0],bt[1],b1[0]-b0[0],bh);x.clip();x.font=`700 ${bh*.62}px 'Chakra Petch','Chakra Petch RLM',sans-serif`;x.textBaseline='middle';const txts=['RL MANAGER',S&&S.fictif?'PRO LEAGUE':'RLCS','BOOST ENERGY','NEXUS PERIPHERALS','ARENA TV'];let px=b0[0]-((RD.led*60*d)%(W*.9));for(let i=0;i<14;i++){const tt=txts[i%txts.length];x.fillStyle=i%2?'#ff9a3c':'#5ea2ff';x.fillText(tt,px,bt[1]+bh*.55);px+=x.measureText(tt).width+bh*2}x.restore();
  x.fillStyle='#0d1626';const w0=P(-1.25,-1.06,0),w1=P(1.25,-1.06,0);x.fillRect(w0[0],w0[1],w1[0]-w0[0],3*d);
  {const fl=[[-4,-1.07],[4,-1.07],[4,1.6],[-4,1.6]].map(([a,b])=>P(a,b));x.beginPath();fl.forEach((p,i)=>i?x.lineTo(p[0],p[1]):x.moveTo(p[0],p[1]));x.closePath();const flg=x.createLinearGradient(0,fl[0][1],0,H);flg.addColorStop(0,'#0b1712');flg.addColorStop(1,'#07100b');x.fillStyle=flg;x.fill()}
  const F=[[-1,-.72],[-.9,-1],[.9,-1],[1,-.72],[1,.72],[.9,1],[-.9,1],[-1,.72]].map(([a,b])=>P(a,b));
  const apron=[[-1.12,-.8],[-.98,-1.08],[.98,-1.08],[1.12,-.8],[1.12,.8],[.98,1.1],[-.98,1.1],[-1.12,.8]].map(([a,b])=>P(a,b));poly(apron);x.fillStyle='#0e2a1c';x.fill();
  x.save();poly(F);x.clip();x.fillStyle='#17633a';x.fill();
  const N=16;for(let i=0;i<N;i++){const a=-1+i*2/N,b=a+2/N;poly([P(a,-1),P(b,-1),P(b,1),P(a,1)]);x.fillStyle=i%2?'#1b7343':'#18683c';x.fill()}
  for(let i=-8;i<=8;i++){for(let j=-5;j<=5;j++){if((i+j)%2)continue;const c=P(i*.12,j*.19);x.fillStyle='rgba(255,255,255,.025)';x.beginPath();x.arc(c[0],c[1],W*.012*c[2],0,7);x.fill()}}
  poly([P(-1,-1),P(0,-1),P(0,1),P(-1,1)]);x.fillStyle='rgba(47,128,255,.10)';x.fill();poly([P(0,-1),P(1,-1),P(1,1),P(0,1)]);x.fillStyle='rgba(255,138,31,.09)';x.fill();
  const cc=P(0,0);const sg=x.createRadialGradient(cc[0],cc[1],0,cc[0],cc[1],W*.55);sg.addColorStop(0,'rgba(255,255,255,.10)');sg.addColorStop(1,'rgba(0,0,0,.25)');x.fillStyle=sg;x.fillRect(0,0,W,H);x.restore();
  x.strokeStyle='rgba(255,255,255,.78)';x.lineWidth=2*d;poly(F);x.stroke();
  x.beginPath();let m0=P(0,-1),m1=P(0,1);x.moveTo(m0[0],m0[1]);x.lineTo(m1[0],m1[1]);x.stroke();
  x.beginPath();for(let i=0;i<=48;i++){const a=i/48*Math.PI*2,p=P(Math.cos(a)*.15,Math.sin(a)*.2);i?x.lineTo(p[0],p[1]):x.moveTo(p[0],p[1])}x.stroke();
  for(const s of [-1,1]){poly([P(s,-.4),P(s*.8,-.4),P(s*.8,.4),P(s,.4)]);x.strokeStyle='rgba(255,255,255,.5)';x.stroke()}
  for(const [a,b,big] of [[-.86,-.8,1],[-.86,.8,1],[.86,-.8,1],[.86,.8,1],[0,-.9,1],[0,.9,1],[-.45,-.45,0],[.45,-.45,0],[-.45,.45,0],[.45,.45,0],[-.6,0,0],[.6,0,0],[0,-.5,0],[0,.5,0]]){const p=P(a,b);const r=(big?.035:.014)*RD.SC*p[2];const gr=x.createRadialGradient(p[0],p[1],0,p[0],p[1],r*2);gr.addColorStop(0,'rgba(255,214,90,.95)');gr.addColorStop(.45,'rgba(255,170,40,.55)');gr.addColorStop(1,'rgba(255,170,40,0)');x.fillStyle=gr;x.beginPath();x.ellipse(p[0],p[1],r*2,r*.9,0,0,7);x.fill()}
  for(const r of RD.rings){const p=P(r.x,r.y);x.strokeStyle=r.col;x.globalAlpha=clamp(r.life,0,1);x.lineWidth=3*d;x.beginPath();x.ellipse(p[0],p[1],r.r*RD.SC*p[2],r.r*RD.SC*p[2]*.42,0,0,7);x.stroke();x.globalAlpha=1}
  const goal=(s,front)=>{const tc=TC[s<0?0:1][0],gw=.28,dp=.1*s,gh=.11;const A=P(s,-gw),B=P(s,gw),C=P(s+dp,-gw),D=P(s+dp,gw),At=P(s,-gw,gh),Bt=P(s,gw,gh),Ct=P(s+dp,-gw,gh),Dt=P(s+dp,gw,gh);
    if(!front){poly([C,D,Dt,Ct]);x.fillStyle=tc+'40';x.fill();poly([At,Bt,Dt,Ct]);x.fillStyle=tc+'26';x.fill();poly([A,C,Ct,At]);x.fillStyle=tc+'30';x.fill();
      x.strokeStyle=tc+'55';x.lineWidth=1*d;for(let i=1;i<8;i++){const f=i/8;const p1=P(s+dp,-gw+2*gw*f),p2=P(s+dp,-gw+2*gw*f,gh);x.beginPath();x.moveTo(p1[0],p1[1]);x.lineTo(p2[0],p2[1]);x.stroke()}
      const gl=x.createLinearGradient(A[0],A[1],B[0],B[1]);x.strokeStyle=tc;x.lineWidth=3*d;x.beginPath();x.moveTo(A[0],A[1]);x.lineTo(B[0],B[1]);x.stroke()}
    else{poly([B,D,Dt,Bt]);x.fillStyle=tc+'30';x.fill();x.save();x.shadowColor=tc;x.shadowBlur=14*d;x.strokeStyle=tc;x.lineWidth=3.2*d;x.beginPath();x.moveTo(A[0],A[1]);x.lineTo(At[0],At[1]);x.lineTo(Bt[0],Bt[1]);x.lineTo(B[0],B[1]);x.stroke();x.lineWidth=1.6*d;x.beginPath();x.moveTo(At[0],At[1]);x.lineTo(Ct[0],Ct[1]);x.lineTo(Dt[0],Dt[1]);x.lineTo(Bt[0],Bt[1]);x.moveTo(Ct[0],Ct[1]);x.lineTo(C[0],C[1]);x.moveTo(Dt[0],Dt[1]);x.lineTo(D[0],D[1]);x.stroke();x.restore()}};
  goal(-1,false);goal(1,false);
  const objs=[];RD.cars.forEach(c=>{if(c.vis)objs.push({y:c.y,f:()=>drawCar(x,P,c,d,EW)})});objs.push({y:RD.ball.y,f:()=>drawBall(x,P,d,EW)});objs.sort((a,b)=>a.y-b.y).forEach(o=>o.f());
  for(const p of RD.parts){const q=P(p.x,p.y,p.z);x.globalAlpha=clamp(p.life/p.max*1.6,0,1);x.fillStyle=p.col;x.beginPath();x.arc(q[0],q[1],Math.max(.8*d,p.sz*RD.SC*q[2]),0,7);x.fill()}x.globalAlpha=1;
  goal(-1,true);goal(1,true);
  if(W/d>=520)RD.cars.forEach(c=>{if(!c.vis)return;const q=P(c.x,c.y,.085);x.font=`600 ${Math.max(10.5*d,W*.0105)}px Barlow,"Barlow RLM",sans-serif`;const tw=x.measureText(c.name).width;const ph=Math.max(15*d,W*.016),pw=tw+ph*.9;x.fillStyle='rgba(6,10,18,.78)';x.beginPath();x.roundRect?x.roundRect(q[0]-pw/2,q[1]-ph,pw,ph,ph*.3):x.rect(q[0]-pw/2,q[1]-ph,pw,ph);x.fill();x.fillStyle=TC[c.team][0];x.fillRect(q[0]-pw/2,q[1]-ph,ph*.18,ph);x.fillStyle='#fff';x.textAlign='center';x.textBaseline='middle';x.fillText(c.name,q[0]+ph*.08,q[1]-ph/2)});
  const nb=P(-1.3,1.12),nb2=P(1.3,1.12);x.fillStyle='#0a101c';x.fillRect(nb[0],nb[1],nb2[0]-nb[0],H-nb[1]+4);x.fillStyle='rgba(255,138,31,.5)';x.fillRect(nb[0],nb[1],nb2[0]-nb[0],2*d);
  const vg=x.createRadialGradient(W/2,H*.62,H*.3,W/2,H*.62,W*.75);vg.addColorStop(0,'rgba(0,0,0,0)');vg.addColorStop(1,'rgba(0,0,0,.55)');x.fillStyle=vg;x.fillRect(0,0,W,H);
  if(RD.flash>0){x.fillStyle=`rgba(255,255,255,${RD.flash*.35})`;x.fillRect(0,0,W,H)}
}
function drawCar(x,P,c,d,W){const ca=Math.cos(c.a),sa=Math.sin(c.a),L=.04,Wd=.024,hb=.02,col=TC[c.team];const pt=(l,w,h)=>P(c.x+ca*l-sa*w*.8,c.y+sa*l+ca*w*1.15,h);
  const poly=pts=>{x.beginPath();pts.forEach((p,i)=>i?x.lineTo(p[0],p[1]):x.moveTo(p[0],p[1]));x.closePath()};
  const g=P(c.x,c.y,0);const gr=x.createRadialGradient(g[0],g[1],0,g[0],g[1],W*.05*g[2]);gr.addColorStop(0,col[0]+'88');gr.addColorStop(1,col[0]+'00');x.fillStyle=gr;x.beginPath();x.ellipse(g[0],g[1],W*.05*g[2],W*.022*g[2],0,0,7);x.fill();
  poly([pt(L*1.15,-Wd*1.2,0),pt(L*1.15,Wd*1.2,0),pt(-L*1.15,Wd*1.2,0),pt(-L*1.15,-Wd*1.2,0)]);x.fillStyle='rgba(0,0,0,.45)';x.fill();
  for(const [l,w] of [[.62,1],[.62,-1],[-.62,1],[-.62,-1]]){const p=pt(L*l,Wd*w*1.02,.006);x.fillStyle='#07090d';x.beginPath();x.ellipse(p[0],p[1],W*.008*p[2],W*.0055*p[2],0,0,7);x.fill()}
  const B=[pt(L,-Wd,.005),pt(L,Wd,.005),pt(-L,Wd,.005),pt(-L,-Wd,.005)],T=[pt(L*.95,-Wd*.95,hb),pt(L*.95,Wd*.95,hb),pt(-L,Wd*.95,hb),pt(-L,-Wd*.95,hb)];
  const faces=[[0,1],[1,2],[2,3],[3,0]].map(([i,j])=>({p:[B[i],B[j],T[j],T[i]],y:(B[i][1]+B[j][1])/2,k:i}));faces.sort((a,b)=>a.y-b.y);
  for(const f of faces){poly(f.p);x.fillStyle=f.k===0?col[1]:f.k===2?'#1a1f2a':col[1];x.fill();x.strokeStyle='rgba(0,0,0,.35)';x.lineWidth=.8*d;x.stroke()}
  poly(T);const tg=x.createLinearGradient(T[3][0],T[3][1],T[1][0],T[1][1]);tg.addColorStop(0,col[0]);tg.addColorStop(1,col[2]);x.fillStyle=tg;x.fill();
  const C=[pt(L*.2,-Wd*.72,hb+.004),pt(L*.2,Wd*.72,hb+.004),pt(-L*.6,Wd*.72,hb+.004),pt(-L*.6,-Wd*.72,hb+.004)],Ct=[pt(L*.02,-Wd*.6,hb+.017),pt(L*.02,Wd*.6,hb+.017),pt(-L*.5,Wd*.6,hb+.017),pt(-L*.5,-Wd*.6,hb+.017)];
  for(const [i,j] of [[0,1],[1,2],[3,0]]){poly([C[i],C[j],Ct[j],Ct[i]]);x.fillStyle='#0c1424';x.fill()}poly(Ct);x.fillStyle='#16233a';x.fill();
  poly([C[0],C[1],Ct[1],Ct[0]]);x.fillStyle='rgba(140,200,255,.45)';x.fill();
  const hl=[pt(L*1.01,-Wd*.6,hb*.55),pt(L*1.01,Wd*.6,hb*.55)];x.fillStyle='#fff7d0';for(const h of hl){x.beginPath();x.arc(h[0],h[1],1.6*d,0,7);x.fill()}
  const tl=[pt(-L*1.01,-Wd*.6,hb*.55),pt(-L*1.01,Wd*.6,hb*.55)];x.fillStyle='#ff3b4f';for(const h of tl){x.beginPath();x.arc(h[0],h[1],1.4*d,0,7);x.fill()}}
function drawBall(x,P,d,W){const b=RD.ball;const g=P(b.x,b.y,0);const r=.021*RD.SC*g[2];x.fillStyle=`rgba(0,0,0,${.45-Math.min(b.z,.3)})`;x.beginPath();x.ellipse(g[0],g[1],r*1.25,r*.5,0,0,7);x.fill();
  const c=P(b.x,b.y,b.z+.024);RD.trail.push([c[0],c[1]]);if(RD.trail.length>10)RD.trail.shift();
  if(RD.trail.length>2){x.strokeStyle='rgba(255,255,255,.25)';x.lineWidth=r*.9;x.lineCap='round';x.beginPath();RD.trail.forEach((p,i)=>i?x.lineTo(p[0],p[1]):x.moveTo(p[0],p[1]));x.stroke()}
  x.save();x.shadowColor='rgba(255,255,255,.7)';x.shadowBlur=14*d;const bg=x.createRadialGradient(c[0]-r*.35,c[1]-r*.4,r*.1,c[0],c[1],r);bg.addColorStop(0,'#ffffff');bg.addColorStop(.6,'#cfd6e0');bg.addColorStop(1,'#6e7889');x.fillStyle=bg;x.beginPath();x.arc(c[0],c[1],r,0,7);x.fill();x.restore();
  x.strokeStyle='rgba(60,70,85,.6)';x.lineWidth=1*d;for(let i=0;i<3;i++){x.beginPath();x.arc(c[0],c[1],r*.62,i*2.1+RD.led*2,i*2.1+RD.led*2+1.1);x.stroke()}}
function rdFrame(cv,now){const dt=Math.min(.05,(now-(RD.t||now))/1000);RD.t=now;rdUpdate(dt,now);rdDraw(cv)}

/* ---------- 3D arena (Three.js) ---------- */
const G3={ok:false,loading:false,fail:false};window.G3=G3;
const A3={FX:51.2,FZ:41,RR:6,WH:20,CR:11,GW:8.9,GH:6.6,GD:8.8,BR:1.45,HS:40};
function loadLibs(){if(G3.loading||G3.ok||G3.fail)return;G3.loading=true;
  const J='https://cdn.jsdelivr.net/npm/three@0.128.0/examples/js/';
  const list=['https://cdnjs.cloudflare.com/ajax/libs/three.js/r128/three.min.js',J+'shaders/CopyShader.js',J+'shaders/LuminosityHighPassShader.js',J+'shaders/GammaCorrectionShader.js',J+'shaders/FXAAShader.js',J+'postprocessing/EffectComposer.js',J+'postprocessing/RenderPass.js',J+'postprocessing/ShaderPass.js',J+'postprocessing/UnrealBloomPass.js',J+'environments/RoomEnvironment.js'];
  const fail=()=>{G3.loading=false;G3.fail=true;g3Refresh()};
  const next=i=>{if(i>=list.length){G3.loading=false;try{const t=document.createElement('canvas');if(!(t.getContext('webgl2')||t.getContext('webgl')))throw 0;g3Setup();G3.ok=true}catch(e){console.warn('3D indisponible',e);G3.fail=true}g3Refresh();return}
    if(i===0&&window.THREE){next(1);return}
    const s=document.createElement('script');s.src=list[i];s.onload=()=>next(i+1);s.onerror=()=>{if(i===0&&!list[0].includes('jsdelivr')){list[0]='https://cdn.jsdelivr.net/npm/three@0.128.0/build/three.min.js';next(0)}else fail()};document.head.appendChild(s)};
  next(0);setTimeout(()=>{if(G3.loading){G3.loading=false;G3.fail=true;g3Refresh()}},20000)}
function g3Refresh(){const c=$('#cv');if(!c)return;if(UI.tab==='match'&&M.stage==='live')return;if(DEMO.raf)return;drawStatic()}
function cvs(w,h,f){const c=document.createElement('canvas');c.width=w;c.height=h;f(c.getContext('2d'),w,h);return c}
function tex(c,rep){const t=new THREE.CanvasTexture(c);t.encoding=THREE.sRGBEncoding;t.anisotropy=8;if(rep){t.wrapS=t.wrapT=THREE.RepeatWrapping;t.repeat.set(rep[0],rep[1])}return t}
function rrect(hw,hd,r,n){const pts=[];const cs=[[hw-r,hd-r,0],[-(hw-r),hd-r,Math.PI/2],[-(hw-r),-(hd-r),Math.PI],[hw-r,-(hd-r),Math.PI*1.5]];
  for(const [cx,cz,a0] of cs)for(let i=0;i<=n;i++){const a=a0+i/n*Math.PI/2;pts.push([cx+Math.cos(a)*r,cz+Math.sin(a)*r,Math.cos(a),Math.sin(a)])}return pts}
function g3Outline(){const {FX,FZ,CR,GW}=A3;const pts=[];const add=(x,z,nx,nz)=>pts.push([x,z,nx,nz]);
  // start at +x side middle and go CCW (towards +z)
  const zs=[0,GW*.5,GW,GW+3,FZ*.45,FZ-CR];for(const z of zs)add(FX,z,1,0);
  for(let i=1;i<=10;i++){const a=i/10*Math.PI/2;add(FX-CR+Math.cos(a)*CR,FZ-CR+Math.sin(a)*CR,Math.cos(a),Math.sin(a))}
  for(const x of [FX*.6,FX*.3,0,-FX*.3,-FX*.6,-(FX-CR)])add(x,FZ,0,1);
  for(let i=1;i<=10;i++){const a=Math.PI/2+i/10*Math.PI/2;add(-FX+CR+Math.cos(a)*CR,FZ-CR+Math.sin(a)*CR,Math.cos(a),Math.sin(a))}
  for(const z of [FZ*.45,GW+3,GW,GW*.5,0,-GW*.5,-GW,-GW-3,-FZ*.45,-(FZ-CR)])add(-FX,z,-1,0);
  for(let i=1;i<=10;i++){const a=Math.PI+i/10*Math.PI/2;add(-FX+CR+Math.cos(a)*CR,-FZ+CR+Math.sin(a)*CR,Math.cos(a),Math.sin(a))}
  for(const x of [-FX*.6,-FX*.3,0,FX*.3,FX*.6,FX-CR])add(x,-FZ,0,-1);
  for(let i=1;i<=10;i++){const a=Math.PI*1.5+i/10*Math.PI/2;add(FX-CR+Math.cos(a)*CR,-FZ+CR+Math.sin(a)*CR,Math.cos(a),Math.sin(a))}
  for(const z of [-FZ*.45,-GW-3,-GW,-GW*.5,0])add(FX,z,1,0);
  return pts}
function g3Wall(){const {RR,WH,GW,GH,FX}=A3;const ol=g3Outline();const prof=[];const NR=8;
  for(let i=0;i<=NR;i++){const t=i/NR*Math.PI/2;prof.push([RR*(1-Math.sin(t)),RR*(1-Math.cos(t)),t])}
  for(const y of [GH,GH+2,WH*.7,WH])prof.push([0,y,Math.PI/2]);
  const NT=6;for(let i=1;i<=NT;i++){const t=i/NT*Math.PI/2;prof.push([RR*1.6*(1-Math.cos(t)),WH+RR*1.6*Math.sin(t),Math.PI/2+t])}
  const pos=[],uv=[],idx=[],nrm=[];const W=ol.length,H=prof.length;let acc=0;
  for(let i=0;i<W;i++){const [x,z,nx,nz]=ol[i];if(i)acc+=Math.hypot(x-ol[i-1][0],z-ol[i-1][1]);for(let j=0;j<H;j++){const [d,y,t]=prof[j];pos.push(x-nx*d,y,z-nz*d);uv.push(acc/12,y/6);nrm.push(-nx*Math.sin(t),Math.cos(t)*(t>Math.PI/2?1:1)*(t<=Math.PI/2?1:1),-nz*Math.sin(t))}}
  for(let i=0;i<W-1;i++)for(let j=0;j<H-1;j++){const a=i*H+j,b=(i+1)*H+j;const mx=(ol[i][0]+ol[i+1][0])/2,mz=(ol[i][1]+ol[i+1][1])/2,my=(prof[j][1]+prof[j+1][1])/2;
    if(Math.abs(Math.abs(mx)-FX)<.01&&Math.abs(mz)<GW&&my<GH)continue;idx.push(a,b,a+1,b,b+1,a+1)}
  const g=new THREE.BufferGeometry();g.setAttribute('position',new THREE.Float32BufferAttribute(pos,3));g.setAttribute('uv',new THREE.Float32BufferAttribute(uv,2));g.setIndex(idx);g.computeVertexNormals();faceIn(g,a=>new THREE.Vector3(-a.x,0,-a.z));return {g,ol,prof}}
function g3Line(pts,col,r,op){const c=new THREE.CatmullRomCurve3(pts.map(p=>new THREE.Vector3(p[0],p[1],p[2])),false,'catmullrom',0);const g=new THREE.TubeGeometry(c,Math.max(8,pts.length*3),r,6,false);
  return new THREE.Mesh(g,new THREE.MeshBasicMaterial({color:col,transparent:op<1,opacity:op??1,toneMapped:false}))}
function fieldLines(x,W,H,em){const {FX,FZ}=A3;const px=v=>(v/FX+1)/2*W,pz=v=>(v/FZ+1)/2*H;
  x.strokeStyle=em?'#fff':'rgba(255,255,255,.85)';x.lineWidth=7;x.beginPath();x.moveTo(W/2,0);x.lineTo(W/2,H);x.stroke();x.beginPath();x.arc(W/2,H/2,H*.17,0,7);x.stroke();
  x.lineWidth=5;for(const sd of [-1,1]){x.strokeStyle=em?(sd<0?'#7fb6ff':'#ffb070'):(sd<0?'rgba(150,205,255,.85)':'rgba(255,195,130,.85)');x.beginPath();x.rect(sd<0?0:W-px(-FX+14),pz(-16),px(-FX+14),pz(16)-pz(-16));x.stroke();x.beginPath();x.arc(sd<0?px(-FX+14):W-px(-FX+14),H/2,H*.09,sd<0?-Math.PI/2:Math.PI/2,sd<0?Math.PI/2:Math.PI*1.5);x.stroke()}
  x.fillStyle=em?'#fff':'rgba(255,255,255,.8)';x.beginPath();x.arc(W/2,H/2,10,0,7);x.fill()}
// hexagon cells in a band along the field edge (b px wide), drawn by cell(cx,cy,r,f) where f=0 at the edge … 1 inside
function hexBand(W,H,b,r,cell){const h=r*Math.sqrt(3);for(let c=-1;c*r*1.5<W+r;c++)for(let row=-1;row*h<H+h;row++){const cx=c*r*1.5,cy=row*h+(c%2?h/2:0);const d=Math.min(cx,W-cx,cy,H-cy);if(d>b)continue;cell(cx,cy,r,Math.max(0,d)/b)}}
function hexPath(x,cx,cy,r){x.beginPath();for(let k=0;k<6;k++){const a=k*Math.PI/3;x.lineTo(cx+Math.cos(a)*r,cy+Math.sin(a)*r)}x.closePath()}
function fieldTex(o={}){const W=2048,H=1640,st=o.stripe||.07;return cvs(W,H,(x)=>{
  x.fillStyle=o.grass||'#24502f';x.fillRect(0,0,W,H);
  // subtle team tint per half
  const g=x.createLinearGradient(0,0,W,0);g.addColorStop(0,'rgba(40,110,210,.22)');g.addColorStop(.46,'rgba(40,110,210,0)');g.addColorStop(.54,'rgba(230,120,30,0)');g.addColorStop(1,'rgba(230,120,30,.2)');x.fillStyle=g;x.fillRect(0,0,W,H);
  // mowing stripes with soft edges, plus a fainter cross cut for a checkered lawn
  const N=20,sw=W/N;for(let i=0;i<N;i++){const gg=x.createLinearGradient(i*sw,0,(i+1)*sw,0),c=i%2?`255,255,235,${st*.8}`:`0,20,0,${st*1.1}`;gg.addColorStop(0,`rgba(${c.replace(/,[^,]*$/,',0')})`);gg.addColorStop(.12,`rgba(${c})`);gg.addColorStop(.88,`rgba(${c})`);gg.addColorStop(1,`rgba(${c.replace(/,[^,]*$/,',0')})`);x.fillStyle=gg;x.fillRect(i*sw,0,sw,H)}
  for(let j=0;j<16;j++)if(j%2){x.fillStyle=`rgba(255,255,235,${st*.3})`;x.fillRect(0,j*H/16,W,H/16)}
  let s=7;const r=()=>(s=s*16807%2147483647)/2147483647;
  // grass blades: short slanted strokes, dark base and light tip, written straight into the pixels
  {const im=x.getImageData(0,0,W,H),d=im.data;for(let i=0;i<W*H;i+=1){const k=i*4,n=(r()-.5)*14;d[k]+=n;d[k+1]+=n*1.2;d[k+2]+=n}
   for(let b=0;b<420000;b++){let px=r()*W,py=r()*H;const L=4+r()*7|0,sl=(r()-.5)*.7,lt=r()<.55,amp=lt?18+r()*26:-(14+r()*22),hue=r();for(let t=0;t<L;t++){const xi=px|0,yi=py|0;if(xi<0||yi<0||xi>=W||yi>=H)break;const k=(yi*W+xi)*4,f=lt?t/L:1-t/L;d[k]+=amp*f*(.75+hue*.3);d[k+1]+=amp*f*(1.1+hue*.25);d[k+2]+=amp*f*.55;px+=sl;py-=1}}
   x.putImageData(im,0,0)}
  if(o.frost){for(let i=0;i<60000;i++){x.fillStyle=`rgba(235,245,255,${r()*.16})`;x.fillRect(r()*W,r()*H,2,2)}const e=W*.06;for(const [x0,y0,x1,y1,rx,ry,rw,rh] of [[0,0,e,0,0,0,e,H],[W,0,W-e,0,W-e,0,e,H],[0,0,0,e,0,0,W,e],[0,H,0,H-e,0,H-e,W,e]]){const gg=x.createLinearGradient(x0,y0,x1,y1);gg.addColorStop(0,'rgba(240,247,255,.75)');gg.addColorStop(1,'rgba(240,247,255,0)');x.fillStyle=gg;x.fillRect(rx,ry,rw,rh)}}
  if(o.wet)for(let i=0;i<70;i++){const px=r()*W,py=r()*H,rr=40+r()*160,gg=x.createRadialGradient(px,py,0,px,py,rr);gg.addColorStop(0,'rgba(0,6,12,.28)');gg.addColorStop(1,'rgba(0,6,12,0)');x.fillStyle=gg;x.fillRect(px-rr,py-rr,rr*2,rr*2)}
  // hexagon turf panels along the walls, fading into the grass
  hexBand(W,H,W*.06,30,(cx,cy,rr,f)=>{const a=(1-f)*(1-f);const blue=cx<W/2;hexPath(x,cx,cy,rr*.9);x.fillStyle=`rgba(${blue?'8,22,40':'40,20,6'},${.55*a})`;x.fill();x.lineWidth=3;x.strokeStyle=`rgba(${blue?'120,180,255':'255,180,110'},${.45*a})`;x.stroke()});
  fieldLines(x,W,H,false);
  x.globalAlpha=.12;x.fillStyle='#fff';x.font=`700 ${H*.12}px "Chakra Petch","Chakra Petch RLM",sans-serif`;x.textAlign='center';x.textBaseline='middle';x.fillText('RL',W/2,H/2);x.globalAlpha=1;
  // ambient occlusion toward the walls
  const e=W*.035;for(const [x0,y0,x1,y1,rx,ry,rw,rh] of [[0,0,e,0,0,0,e,H],[W,0,W-e,0,W-e,0,e,H],[0,0,0,e,0,0,W,e],[0,H,0,H-e,0,H-e,W,e]]){const gg=x.createLinearGradient(x0,y0,x1,y1);gg.addColorStop(0,'rgba(0,0,0,.5)');gg.addColorStop(1,'rgba(0,0,0,0)');x.fillStyle=gg;x.fillRect(rx,ry,rw,rh)}
  const vg=x.createRadialGradient(W/2,H/2,H*.25,W/2,H/2,W*.62);vg.addColorStop(0,'rgba(0,0,0,0)');vg.addColorStop(1,'rgba(0,0,0,.3)');x.fillStyle=vg;x.fillRect(0,0,W,H)})}
function lineTex(){return cvs(2048,1640,(x,W,H)=>{x.fillStyle='#000';x.fillRect(0,0,W,H);
  // faint glowing seams on the hexagon panels, then a bright team-colour line where the panels meet the grass
  const b=W*.06;hexBand(W,H,b,30,(cx,cy,rr,f)=>{hexPath(x,cx,cy,rr*.9);x.lineWidth=3;x.strokeStyle=`rgba(${cx<W/2?'70,150,255':'255,150,60'},${.5*(1-f)})`;x.stroke()});
  x.lineWidth=6;for(const blue of [1,0]){x.strokeStyle=blue?'#5aa8ff':'#ffa04a';x.beginPath();if(blue){x.moveTo(W/2,b);x.lineTo(b,b);x.lineTo(b,H-b);x.lineTo(W/2,H-b)}else{x.moveTo(W/2,b);x.lineTo(W-b,b);x.lineTo(W-b,H-b);x.lineTo(W/2,H-b)}x.stroke()}
  fieldLines(x,W,H,true)})}
function grainTex(){return cvs(256,256,(x,W,H)=>{const d=x.createImageData(W,H);let s=3;const r=()=>(s=s*16807%2147483647)/2147483647;for(let i=0;i<W*H;i++){const v=110+r()*40;d.data[i*4]=d.data[i*4+1]=d.data[i*4+2]=v;d.data[i*4+3]=255}
  // blades: short vertical strokes, brighter at the tip, wrapping at the tile edges
  for(let b=0;b<2600;b++){let px=r()*W,py=r()*H;const L=5+r()*9|0,sl=(r()-.5)*.6;for(let t=0;t<L;t++){const k=((((py|0)%H+H)%H)*W+(((px|0)%W+W)%W))*4,v=150+105*t/L;d.data[k]=d.data[k+1]=d.data[k+2]=Math.max(d.data[k],v);px+=sl;py-=1}}
  x.putImageData(d,0,0)})}
function ballEmTex(){return cvs(1024,512,(x,W,H)=>{x.fillStyle='#000';x.fillRect(0,0,W,H);x.strokeStyle='rgba(255,255,255,.35)';x.lineWidth=3;const r=46,h=r*Math.sqrt(3);
  for(let row=-1;row<7;row++)for(let c=-1;c<16;c++){const cx=c*r*1.5,cy=row*h+(c%2?h/2:0);x.beginPath();for(let k=0;k<6;k++){const a=k*Math.PI/3;x.lineTo(cx+Math.cos(a)*r*.95,cy+Math.sin(a)*r*.95)}x.closePath();x.stroke()}
  x.fillStyle='#fff';x.fillRect(0,H/2-9,W,18)})}
/* stadium environment for reflections: dark bowl, overhead light bars, floodlights, team-coloured rings */
function stadiumEnv(r){const T=THREE,es=new T.Scene();const bowl=new T.Mesh(new T.SphereGeometry(100,32,16),new T.MeshBasicMaterial({color:new T.Color(.012,.016,.028),side:T.BackSide}));es.add(bowl);
  const fl=new T.Mesh(new T.PlaneGeometry(200,200),new T.MeshBasicMaterial({color:new T.Color(.02,.05,.025)}));fl.rotation.x=-Math.PI/2;fl.position.y=-12;es.add(fl);
  const bar=new T.MeshBasicMaterial({color:new T.Color(1.1,1.1,1.15)});for(let i=-3;i<=3;i++){const m=new T.Mesh(new T.BoxGeometry(90,.8,2.4),bar);m.position.set(0,45,i*11);es.add(m)}
  const fm=new T.MeshBasicMaterial({color:new T.Color(1.4,1.35,1.25)});for(const sx of [-1,1])for(const sz of [-1,1]){const m=new T.Mesh(new T.BoxGeometry(10,6,1),fm);m.position.set(sx*60,32,sz*50);m.lookAt(0,0,0);es.add(m)}
  for(const [c,z] of [[[.15,.35,.9],1],[[.9,.42,.12],-1]]){const m=new T.Mesh(new T.TorusGeometry(70,.9,6,48,Math.PI),new T.MeshBasicMaterial({color:new T.Color(...c)}));m.rotation.x=Math.PI/2;m.rotation.z=z>0?0:Math.PI;m.position.y=6;es.add(m)}
  const pm=new T.PMREMGenerator(r);const env=pm.fromScene(es,.02).texture;pm.dispose();return env}
function hexTex(col,bg,line){return cvs(256,222,(x,W,H)=>{x.fillStyle=bg;x.fillRect(0,0,W,H);x.strokeStyle=line;x.lineWidth=3;const r=32,h=r*Math.sqrt(3);
  for(let row=-1;row<5;row++)for(let c=-1;c<6;c++){const cx=c*r*1.5,cy=row*h+(c%2?h/2:0);x.beginPath();for(let k=0;k<6;k++){const a=k*Math.PI/3;x.lineTo(cx+Math.cos(a)*r*.92,cy+Math.sin(a)*r*.92)}x.closePath();x.stroke()}})}
function crowdTex(o={}){return cvs(1024,512,(x,W,H)=>{x.fillStyle=o.seat||'#080b12';x.fillRect(0,0,W,H);let s=99;const r=()=>(s=s*16807%2147483647)/2147483647;
  for(let row=0;row<26;row++){const y=row*H/26;x.fillStyle='rgba(255,255,255,.035)';x.fillRect(0,y+H/26-3,W,3);
    for(let i=0;i<W;i+=9+r()*4){const rr=r();const col=rr<.2?'#2f6fd8':rr<.4?'#e0741f':`hsl(${r()*360} ${15+r()*25}% ${22+r()*28}%)`;x.fillStyle=col;x.fillRect(i,y+6,7,9);x.fillStyle=`hsl(25 30% ${30+r()*30}%)`;x.beginPath();x.arc(i+3.5,y+4,3.2,0,7);x.fill();if(r()<.04){x.fillStyle='rgba(255,255,255,.9)';x.fillRect(i+2,y+2,2,2)}}}})}
function ledTex(){return cvs(2048,64,(x,W,H)=>{const g=x.createLinearGradient(0,0,W,0);g.addColorStop(0,'#0a2a66');g.addColorStop(.5,'#110a2a');g.addColorStop(1,'#663006');x.fillStyle=g;x.fillRect(0,0,W,H);
  x.font='700 40px "Chakra Petch","Chakra Petch RLM",sans-serif';x.textBaseline='middle';const words=['RL MANAGER','CHAMPIONSHIP','LIVE','RL MANAGER','SAISON 2027','ARENA'];let px=20;for(let i=0;i<12;i++){const w=words[i%words.length];x.fillStyle=i%2?'#ffb15c':'#9cc6ff';x.fillText(w,px,H/2+2);px+=x.measureText(w).width+70;x.fillStyle='#fff';x.fillRect(px-42,H/2-3,8,8)}})}
function netTex(){return cvs(256,256,(x,W,H)=>{x.clearRect(0,0,W,H);x.strokeStyle='rgba(255,255,255,.75)';x.lineWidth=3;for(let i=0;i<=W;i+=32){x.beginPath();x.moveTo(i,0);x.lineTo(i,H);x.stroke();x.beginPath();x.moveTo(0,i);x.lineTo(W,i);x.stroke()}})}
function ballTex(){return cvs(1024,512,(x,W,H)=>{x.fillStyle='#d9dde3';x.fillRect(0,0,W,H);x.strokeStyle='#5b6370';x.lineWidth=5;const r=46,h=r*Math.sqrt(3);
  for(let row=-1;row<7;row++)for(let c=-1;c<16;c++){const cx=c*r*1.5,cy=row*h+(c%2?h/2:0);x.fillStyle=(row+c)%3===0?'#b9c0ca':'#e8ebef';x.beginPath();for(let k=0;k<6;k++){const a=k*Math.PI/3;x.lineTo(cx+Math.cos(a)*r*.95,cy+Math.sin(a)*r*.95)}x.closePath();x.fill();x.stroke()}
  x.fillStyle='#2c323b';x.fillRect(0,H/2-7,W,14)})}
function dotTex(){return cvs(64,64,(x)=>{const g=x.createRadialGradient(32,32,0,32,32,32);g.addColorStop(0,'rgba(255,255,255,1)');g.addColorStop(.35,'rgba(255,255,255,.7)');g.addColorStop(1,'rgba(255,255,255,0)');x.fillStyle=g;x.fillRect(0,0,64,64)})}
// b: body top line nose→tail, c: canopy top line, yb/cb: their bottoms, w/cw: half-widths, n: section squareness, sp: wing
// cars: closed bodies with wheel arches (ax), width profile (wf), dark trim (dark), own lights, airfoil wing and rim style. Original designs.
const CARV=[{nom:'Octavo',b:[[1.86,.3],[1.66,.42],[1.3,.55],[.9,.65],[.5,.72],[0,.78],[-.5,.82],[-1.0,.82],[-1.42,.76],[-1.68,.56]],yb:.23,w:.97,n:3.6,wf:x=>1-.07*Math.exp(-(x*x)/.25),
    c:[[.62,.74],[.28,.96],[-.22,1.08],[-.72,1.05],[-1.15,.9],[-1.42,.8]],cb:.7,cw:.6,roof:1,dark:(x,y,zn)=>y<.3||(x>1.5&&y<.44&&Math.abs(zn)<.72)||(x<-1.5&&y<.48)||(x>-.05&&x<.3&&y>.42&&y<.6&&Math.abs(zn)>.85),
    wing:{x:-1.42,y:1.08,s:1.86,c:.44,a:-.12,py:.24},lt:{x:1.55,y:.47,z:.5,ry:.42,rz:-.3,l:.32},tl:{x:-1.66,y:.64,z:.42,l:.42},rim:{d:'d5',c:0xc8cdd4}},
  {nom:'Fennix',b:[[1.78,.4],[1.68,.58],[1.4,.72],[.95,.8],[.45,.86],[-.15,.9],[-.75,.94],[-1.25,.93],[-1.58,.84],[-1.74,.62]],yb:.27,w:1.0,n:4.4,
    c:[[.5,.84],[.22,1.1],[-.28,1.26],[-.85,1.25],[-1.28,1.1],[-1.52,.98]],cb:.82,cw:.66,roof:1,dark:(x,y,zn)=>y<.38||(x>1.6&&y<.66&&Math.abs(zn)<.7)||(x<-1.6&&y<.55),
    wing:{x:-1.3,y:1.2,s:1.3,c:.34,a:-.06,py:0},lt:{x:1.68,y:.6,z:.52,ry:.1,l:.3,d:[1,.35]},tl:{x:-1.73,y:.72,z:.5,l:.36},rim:{d:'d5',c:0x2a2f37}},
  {nom:'Dart',b:[[1.94,.26],[1.72,.36],[1.32,.47],[.85,.55],[.35,.61],[-.25,.66],[-.85,.68],[-1.35,.65],[-1.72,.5]],yb:.22,w:.95,n:3.2,wf:x=>1-.1*Math.exp(-((x-.1)*(x-.1))/.2025),
    c:[[.45,.58],[.15,.78],[-.3,.88],[-.75,.84],[-1.05,.72],[-1.25,.66]],cb:.55,cw:.5,roof:1,dark:(x,y,zn)=>y<.29||(x>1.6&&y<.4&&Math.abs(zn)<.7)||(x<-1.55&&y<.44)||(x>-.75&&x<-.4&&y>.38&&y<.55&&Math.abs(zn)>.84),
    wing:{x:-1.6,y:.88,s:1.9,c:.38,a:-.1,py:.18},lt:{x:1.62,y:.4,z:.48,ry:.5,rz:-.25,l:.3},tl:{x:-1.7,y:.54,z:.42,l:.42},rim:{d:'d10',c:0xc8cdd4}},
  {nom:'Spectre',b:[[1.95,.26],[1.75,.36],[1.45,.48],[1.05,.58],[.6,.66],[.2,.74],[-.3,.84],[-.8,.9],[-1.25,.88],[-1.6,.8],[-1.78,.58]],yb:.22,w:.98,n:4.2,ax:[-.92],
    wf:x=>{const t=Math.min(1,Math.max(0,(x+.3)/.8));return 1-.46*t*t*(3-2*t)},// narrow nose between the exposed front wheels, wide rear haunches
    c:[[.55,.7],[.25,.9],[-.2,1.02],[-.7,.98],[-1.2,.86],[-1.55,.8]],cb:.62,cw:.5,dark:(x,y,zn)=>y<.31||(x>1.25&&y<.37)||(x<-1.55&&y<.52)||(x>-.62&&x<-.16&&y>.42&&y<.64&&Math.abs(zn)>.8),
    blades:1,wing:{x:-1.5,y:1.2,s:2.04,c:.52,a:-.14,py:.36},lt:{x:1.5,y:.445,z:.32,ry:.38,rz:-.28,l:.3,w:.05},tl:{x:-1.74,y:.64,z:.36,l:.4},rim:{d:'d10',c:0x15181c}}];
const BOOSTS=[{n:'Flamme',core:[2.6,2.9,4],out:[4,.8,.05],p:['#ffb347','#ff6a1a']},{n:'Plasma',core:[2.6,3.2,4],out:[.6,1.4,4],p:['#9fd2ff','#4aa3ff']},{n:'Néon',core:[3.4,1.2,3.6],out:[1.6,.3,3],p:['#ff6af0','#b05cff']},{n:'Étincelles',core:[4,3.6,1.6],out:[3,2.2,.4],p:['#fff3a0','#ffd24a','#ffffff']},{n:'Toxique',core:[2,4,1.2],out:[.6,3,.4],p:['#9dff6a','#3dff8a']}];
const GOALFX=['Nova','Feu d’artifice','Éclairs','Confettis','Vortex'];
const _cx=document.createElement('canvas').getContext('2d');function cssHex(s){_cx.fillStyle='#000';_cx.fillStyle=s;return _cx.fillStyle}
function hs(s){let h=7;for(const ch of String(s))h=(h*31+ch.charCodeAt(0))>>>0;return h}
let CARGEO=null;
// lofted body: superellipse sections along a spline top line, rounded closed ends (tb = tumblehome)
function carLoft(top,yb,hw,n,tb,o={}){const T=THREE,{arch,dark,wf,ax=[.95,-.92],N=48,M=32}=o,sp=new T.SplineCurve(top.map(p=>new T.Vector2(p[0],p[1]))),pos=[],col=[],idx=[],q=new T.Vector2(),f=(c,k)=>Math.sign(c)*Math.pow(Math.abs(c),k);
  for(let i=0;i<=N;i++){sp.getPoint(i/N,q);const e=Math.pow(1-Math.pow(Math.abs(i/N*2-1),4),.25)*(wf?wf(q.x):1),hh=(q.y-yb)/2*Math.pow(1-Math.pow(Math.abs(i/N*2-1),4),.25),yc=(q.y+yb)/2;
    for(let j=0;j<=M;j++){const t=j/M*Math.PI*2-Math.PI/2,s=Math.sin(t);let y=yc+hh*f(s,2/n);
      if(arch)for(const wx of ax){const d=q.x-wx;if(s>0)y+=.16*Math.max(0,1-(d/.62)**2)*Math.cos(t)**2;if(Math.abs(d)<arch)y=Math.max(y,Math.min(q.y-.05,.3+Math.sqrt(arch*arch-d*d)))}// arch: closed body, fender hump and wheel arch cut out of the sills
      const zn=f(Math.cos(t),2/n)*(1-tb*Math.max(0,s)**2);pos.push(q.x,y,hw*e*zn);const k=dark&&dark(q.x,y,zn)?.05:1;col.push(k,k,k)}}
  for(let i=0;i<N;i++)for(let j=0;j<M;j++){const a=i*(M+1)+j,b=a+M+1;idx.push(a,a+1,b,b,a+1,b+1)}
  const g=new T.BufferGeometry();g.setAttribute('position',new T.Float32BufferAttribute(pos,3));g.setAttribute('color',new T.Float32BufferAttribute(col,3));g.setIndex(idx);g.computeVertexNormals();return g}
function carGeos(){if(CARGEO)return CARGEO;const lo={N:40,M:28};CARGEO=CARV.map(v=>({bg:carLoft(v.b,v.yb,v.w,v.n,.3,{arch:.47,ax:v.ax,dark:v.dark,wf:v.wf,N:64,M:40}),cg:carLoft(v.c,v.cb,v.cw*.86,2.4,.55,lo),
  rg:v.roof?carLoft(v.c.slice(1,5).map(p=>[p[0]-.04,p[1]+.014]),v.cb,v.cw*.72,2.4,.55,lo):null}));
  // lamps sit on the body: ray toward each lamp target, flat ellipsoid aligned with the surface there
  const T=THREE,rc=new T.Raycaster(),sp=new T.SphereGeometry(1,14,6),bm=new T.MeshBasicMaterial({side:T.DoubleSide}),n=new T.Vector3(),u=new T.Vector3(),m=new T.Matrix4();
  CARGEO.lamp=sp;CARV.forEach((v,j)=>{const body=new T.Mesh(CARGEO[j].bg,bm),L=v.lt,R=v.tl;CARGEO[j].lamps=[];
    for(const z of [-1,1])for(const [x,y,lz,d,a]of[[L.x,L.y,L.z,L.d||[.6,1],new T.Vector3(Math.cos(L.ry),0,-z*Math.sin(L.ry))],[R.x,R.y,R.z,[-1,.25],new T.Vector3(0,0,1)]]){
      const tg=new T.Vector3(x,y,z*lz),dir=new T.Vector3(d[0],d[1],0).normalize();rc.set(tg.clone().addScaledVector(dir,3),dir.clone().negate());const h=rc.intersectObject(body)[0];
      if(h){tg.copy(h.point);n.copy(h.face.normal);if(n.dot(dir)<0)n.negate()}else n.copy(dir);
      u.copy(a).addScaledVector(n,-a.dot(n)).normalize();m.makeBasis(u,n,new T.Vector3().crossVectors(u,n));CARGEO[j].lamps.push({p:tg,q:new T.Quaternion().setFromRotationMatrix(m),head:a.z!==1})}});
  return CARGEO}
// wheels, built once: lathed tire with rounded shoulders and tread texture, 5-spoke rim, hub (axis = z)
// boost flame: alpha textures (outer plume with flame tongues, core with shock diamonds) and an additive material with soft edges seen from the side, full when seen end-on
let FLAMETEX=null;
function flameTex(){if(FLAMETEX)return FLAMETEX;const mk=(w,f)=>{const c=cvs(w,128,(x,w,h)=>{const im=x.createImageData(w,h);for(let r=0;r<h;r++)for(let q=0;q<w;q++){const k=(r*w+q)*4;im.data[k]=im.data[k+1]=im.data[k+2]=255;im.data[k+3]=255*Math.max(0,Math.min(1,f(q/w,r/(h-1))))}x.putImageData(im,0,0)});const t=new THREE.CanvasTexture(c);t.wrapS=THREE.RepeatWrapping;return t},sm=(a,b,x)=>{const t=Math.max(0,Math.min(1,(x-a)/(b-a)));return t*t*(3-2*t)},P2=Math.PI*2;
  // L: 0 at the tip (top row), 1 at the nozzle
  FLAMETEX={outer:mk(64,(u,L)=>{const n=.5+.5*(Math.sin(P2*3*u+L*5)*.5+Math.sin(P2*7*u-L*9)*.3+Math.sin(P2*13*u+L*3)*.2);return Math.pow(L,1.4)*(.55+.6*n)*sm(0,.3+.25*n,L)}),
    core:mk(8,(u,L)=>Math.pow(L,.7)*(.55+.45*Math.cos(L*Math.PI*4.5)**2)*sm(.35,.65,L))};return FLAMETEX}
function flameMat(map,c){const m=new THREE.ShaderMaterial({uniforms:{color:{value:new THREE.Color(...c)},map:{value:map},t:{value:0},op:{value:1}},transparent:true,blending:THREE.AdditiveBlending,depthWrite:false,side:THREE.DoubleSide,
  vertexShader:'varying vec2 vUv;varying float vF;void main(){vUv=uv;vec4 mv=modelViewMatrix*vec4(position,1.);vec3 vd=normalize(-mv.xyz);float f=abs(dot(normalize(normalMatrix*normal),vd)),a=abs(dot(normalize((modelViewMatrix*vec4(1.,0.,0.,0.)).xyz),vd));vF=max(f*f,a*a);gl_Position=projectionMatrix*mv;}',
  fragmentShader:'uniform vec3 color;uniform sampler2D map;uniform float t;uniform float op;varying vec2 vUv;varying float vF;void main(){vec4 m=texture2D(map,vec2(vUv.x+t,vUv.y));gl_FragColor=vec4(color*m.rgb*mix(vec3(1.),vec3(.45,.22,.18),vUv.y),m.a*op*vF);}'});
  m.color=m.uniforms.color.value;return m}// same .color API as the other materials, for the boost skins
let WHEELGEO=null;
function wheelGeos(){if(WHEELGEO)return WHEELGEO;const T=THREE,W=.17;
  const prof=[[.24,-W],[.3,-W],[.335,-W+.012],[.352,-W+.035],[.36,-W+.07],[.36,W-.07],[.352,W-.035],[.335,W-.012],[.3,W],[.24,W]];
  const tg=new T.LatheGeometry(prof.map(q=>new T.Vector2(q[0],q[1])),36);tg.rotateX(Math.PI/2);
  const tread=tex(cvs(512,64,(x,w,h)=>{x.fillStyle='#16181b';x.fillRect(0,0,w,h);x.fillStyle='#0a0b0d';for(let i=0;i<24;i++){const u=i*w/24;x.beginPath();x.moveTo(u,h*.3);x.lineTo(u+8,h*.5);x.lineTo(u,h*.7);x.lineTo(u+5,h*.7);x.lineTo(u+13,h*.5);x.lineTo(u+5,h*.3);x.fill()}x.fillRect(0,h*.49,w,2)}),[1,1]);
  const sh=new T.Shape();sh.absarc(0,0,.25,0,Math.PI*2,false);
  for(let k=0;k<5;k++){const a=k*Math.PI*2/5+Math.PI/5,hp=new T.Path();hp.absarc(0,0,.215,a-.48,a+.48,false);hp.absarc(0,0,.085,a+.3,a-.3,true);hp.closePath();sh.holes.push(hp)}
  const disc=new T.ExtrudeGeometry(sh,{depth:.04,bevelEnabled:true,bevelThickness:.012,bevelSize:.01,bevelSegments:1,curveSegments:6});
  const s10=new T.Shape();s10.absarc(0,0,.25,0,Math.PI*2,false);
  for(let k=0;k<10;k++){const a=k*Math.PI/5,hp=new T.Path();hp.absarc(0,0,.222,a-.22,a+.22,false);hp.absarc(0,0,.095,a+.12,a-.12,true);hp.closePath();s10.holes.push(hp)}
  const disc10=new T.ExtrudeGeometry(s10,{depth:.035,bevelEnabled:true,bevelThickness:.01,bevelSize:.008,bevelSegments:1,curveSegments:6});const ring=new T.TorusGeometry(.25,.011,6,40);
  const barrel=new T.CylinderGeometry(.245,.245,.3,24,1,true);barrel.rotateX(Math.PI/2);
  const hub=new T.CylinderGeometry(.05,.065,.07,12);hub.rotateX(Math.PI/2);
  WHEELGEO={tire:tg,tread,disc,disc10,ring,barrel,hub};return WHEELGEO}
function g3Car(team){const T=THREE,grp=new T.Group(),col=new T.Color(TC[team][0]).convertSRGBToLinear(),dark=new T.Color(TC[team][1]).convertSRGBToLinear();const G=carGeos();
  const paint=new T.MeshPhysicalMaterial({color:col,metalness:.5,roughness:.36,clearcoat:1,clearcoatRoughness:.06,envMapIntensity:1.1,vertexColors:true});paint.userData.env=1;paint.onBeforeCompile=sh=>{sh.fragmentShader=sh.fragmentShader.replace('#include <lights_physical_fragment>','#include <lights_physical_fragment>\nmaterial.clearcoat*=vColor.r;').replace('#include <aomap_fragment>','#include <aomap_fragment>\nreflectedLight.directSpecular*=vColor.r;reflectedLight.indirectSpecular*=vColor.r;')};// dark vertex regions (intakes) lose the clearcoat shine
  const paint2=new T.MeshPhysicalMaterial({color:dark,metalness:.55,roughness:.34,clearcoat:.8,clearcoatRoughness:.1,envMapIntensity:1});paint2.userData.env=1;
  const side=new T.MeshStandardMaterial({color:col,emissive:col,emissiveIntensity:.55,metalness:.2,roughness:.4});
  const glass=new T.MeshPhysicalMaterial({color:0x070b12,metalness:.3,roughness:.04,clearcoat:1,clearcoatRoughness:.02,envMapIntensity:2.2});glass.userData.env=1;
  grp.mats={paint,paint2,side};grp.vars=[];
  const blk=new T.MeshStandardMaterial({color:0x07090c,roughness:.5,metalness:.4}),led=new T.MeshBasicMaterial({color:new T.Color(3,3,3.2),toneMapped:false}),red=new T.MeshBasicMaterial({color:new T.Color(3,.15,.15),toneMapped:false});
  const wc=g=>{g.setAttribute('color',new T.Float32BufferAttribute(new Float32Array(g.attributes.position.count*3).fill(1),3));return g};// paint uses vertex colours
  const af=new T.Shape();af.moveTo(.5,0);af.quadraticCurveTo(.23,.16,-.5,.08);af.lineTo(-.5,.04);af.quadraticCurveTo(.1,-.06,.5,0);// airfoil, chord 1
  CARV.forEach((v,j)=>{const vg=new T.Group();const body=new T.Mesh(G[j].bg,paint);body.castShadow=true;vg.add(body);const cab=new T.Mesh(G[j].cg,glass);cab.castShadow=true;vg.add(cab);if(G[j].rg)vg.add(new T.Mesh(G[j].rg,paint));
    const W=v.wing,wg=new T.ExtrudeGeometry(af,{depth:W.s,bevelEnabled:true,bevelThickness:.008,bevelSize:.006,bevelSegments:2,curveSegments:10});wg.scale(W.c,W.c,1);wg.translate(0,0,-W.s/2);
    const wing=new T.Mesh(wg,paint2);wing.position.set(W.x,W.y,0);wing.rotation.z=W.a;wing.castShadow=true;vg.add(wing);
    for(const z of [-1,1]){const ep=new T.Mesh(new T.BoxGeometry(W.c*1.15,.06+W.c*.3,.02),paint2);ep.position.set(W.x-.02,W.y-.03,z*(W.s/2+.01));ep.rotation.z=W.a;vg.add(ep);
      if(W.py){const py=new T.Mesh(new T.BoxGeometry(.07,W.py,.035),blk);py.position.set(W.x+.08,W.y-W.py/2+.02,z*.4);py.rotation.z=.4;vg.add(py)}
}
    for(const lp of G[j].lamps){const hd=lp.head,a=hd?v.lt.l/2:v.tl.l/2,c=hd?(v.lt.w||.07)/2:.028;// black housing with the glowing strip inside, both flush with the paint
      for(const [mt,s,o] of [[blk,.03,-.004],[hd?led:red,0,.004]]){const k=new T.Mesh(G.lamp,mt);k.quaternion.copy(lp.q);k.scale.set(a+s,.012,c+s);k.position.copy(lp.p).add(new T.Vector3(0,o,0).applyQuaternion(lp.q));vg.add(k)}}
    if(v.blades){// Spectre: separate front fender blades on black arms, front splitter
      const fb=new T.Shape();fb.absarc(0,0,.5,.12,Math.PI-.3,false);fb.absarc(0,0,.43,Math.PI-.3,.12,true);fb.closePath();
      const fg=wc(new T.ExtrudeGeometry(fb,{depth:.3,bevelEnabled:true,bevelThickness:.02,bevelSize:.018,bevelSegments:2,curveSegments:14}));fg.translate(0,0,-.15);
      const sg=new T.Shape();sg.moveTo(1.36,-.74);sg.lineTo(1.9,-.56);sg.quadraticCurveTo(2.04,0,1.9,.56);sg.lineTo(1.36,.74);sg.lineTo(1.5,0);sg.closePath();
      const spl=new T.ExtrudeGeometry(sg,{depth:.03,bevelEnabled:true,bevelThickness:.008,bevelSize:.008,bevelSegments:1,curveSegments:8});spl.rotateX(Math.PI/2);const sm=new T.Mesh(spl,blk);sm.position.y=.24;vg.add(sm);
      for(const z of [-1,1]){const f=new T.Mesh(fg,paint);f.position.set(.95,.36,z*.86);f.castShadow=true;vg.add(f);
        const st=new T.Mesh(new T.BoxGeometry(.38,.035,.3),blk);st.position.set(.9,.62,z*.6);st.rotation.x=-z*.85;vg.add(st)}}
    vg.visible=j===0;grp.add(vg);grp.vars.push(vg)});
  const WG=wheelGeos();const tire=new T.MeshStandardMaterial({color:0xffffff,map:WG.tread,bumpMap:WG.tread,bumpScale:.02,roughness:.92,metalness:0});const hubM=new T.MeshStandardMaterial({color:0x2a2f37,metalness:.9,roughness:.38,side:T.DoubleSide});hubM.userData.env=1;const rim=new T.MeshStandardMaterial({color:0xd0d5dd,metalness:1,roughness:.32,envMapIntensity:1.2});rim.userData.env=1;grp.mats.rim=rim;
  grp.wheels=[];const ringM=new T.MeshBasicMaterial({color:col.clone().multiplyScalar(2.2),toneMapped:false});
  grp.mats.fend=paint;// liveries and skins still set mats.fend
  for(const [wx,wz] of [[.95,.86],[.95,-.86],[-.92,.88],[-.92,-.88]]){const w=new T.Group(),o=Math.sign(wz);const t=new T.Mesh(WG.tire,tire);t.castShadow=true;w.add(t,new T.Mesh(WG.barrel,hubM));const d=new T.Mesh(WG.disc,rim);d.position.z=o>0?.11:-.15;const d10=new T.Mesh(WG.disc10,rim);d10.position.z=d.position.z;d10.visible=false;w.add(d10);const rr=new T.Mesh(WG.ring,ringM);rr.position.z=o*.16;w.add(rr);(grp.d5=grp.d5||[]).push(d);(grp.d10=grp.d10||[]).push(d10);(grp.rr=grp.rr||[]).push(rr);const h=new T.Mesh(WG.hub,hubM);h.position.z=o*.15;w.add(d,h);w.position.set(wx,.36,wz);grp.add(w);grp.wheels.push(w)}
  grp.applyVar=k=>{const v=CARV[k];grp.vars.forEach((vg,j)=>vg.visible=j===k);rim.color.set(v.rim.c);grp.d5.forEach(m=>m.visible=v.rim.d==='d5');grp.d10.forEach(m=>m.visible=v.rim.d==='d10')};grp.applyVar(0);
  const glow=new T.Mesh(new T.PlaneGeometry(3.6,2.4),new T.MeshBasicMaterial({map:G3.dot,color:col.clone().multiplyScalar(1.6),transparent:true,opacity:.4,blending:T.AdditiveBlending,depthWrite:false,toneMapped:false}));glow.rotation.x=-Math.PI/2;glow.position.y=.06;grp.add(glow);
  const FT=flameTex(),fl=new T.Group(),plume=(L,r0,r1,k,seg)=>{const g=new T.LatheGeometry(Array.from({length:13},(_,i)=>{const t=i/12;return new T.Vector2(Math.max(.001,(r0+r1*Math.sin(Math.min(t/.3,1)*Math.PI/2))*Math.pow(1-t,k)),t*L)}),seg);g.rotateZ(Math.PI/2);return g};// narrow at the nozzle, swells, then tapers to the tip
  const fc=plume(1.9,.12,.2,.7,16),cc=plume(1.1,.06,.06,.6,12);
  const f1=new T.Mesh(fc,flameMat(FT.outer,BOOSTS[0].out)),f2=new T.Mesh(cc,flameMat(FT.core,BOOSTS[0].core));f1.material.uniforms.op.value=.45;
  const fgl=new T.Sprite(new T.SpriteMaterial({map:G3.dot,color:new T.Color(...BOOSTS[0].core),transparent:true,opacity:.3,blending:T.AdditiveBlending,depthWrite:false,toneMapped:false}));fgl.position.x=-.05;
  const fgr=new T.Mesh(new T.PlaneGeometry(2.6,1.5),new T.MeshBasicMaterial({map:G3.dot,color:new T.Color(...BOOSTS[0].out),transparent:true,opacity:.3,blending:T.AdditiveBlending,depthWrite:false,toneMapped:false}));fgr.rotation.x=-Math.PI/2;fgr.position.set(-1,-.55,0);
  fl.add(f1,f2,fgl,fgr);fl.position.set(-1.45,.62,0);grp.add(fl);grp.flame=fl;grp.fglow=fgl;grp.bglow=fgr;grp.fmat=[f2.material,f1.material,fgl.material,fgr.material];grp.boost=BOOSTS[0];
  const s=1.75;grp.scale.set(s,s,s);grp.qb=new T.Quaternion();grp.off=new T.Vector3();grp.offV=new T.Vector3();grp.rawP=null;grp.lean=new T.Vector2();return grp}
/* liveries: club colours on body, side colour (blue/orange) on stripes and glow */
function g3Smoke(C,n,sd){if(!G3.smoke)return;let k=0;for(const p of G3.smoke){if(p.life>0)continue;const a=Math.random()*Math.PI*2,r=Math.random();p.s.position.set(C.x-sd*Math.random()*3,Math.max(.8,C.y-2+Math.random()*4),C.z+(Math.random()-.5)*6);p.v.set(-sd*(2+Math.random()*7)+Math.cos(a)*3*r,1+Math.random()*3,Math.sin(a)*6*r);p.max=p.life=2.2+Math.random()*1.6;p.sz=2.2+Math.random()*2.4;p.o=1;if(++k>=n)break}}
function g3Livery(){if(!G3.ok||!RD.teams)return;const key=RD.teams.map(t=>t&&t.id).join()+(S&&S.shop&&S.shop.eq||'')+RD.cars.map(c=>c.name).join()+RD.teams.map(t=>t&&t.roster?t.roster.map(id=>pl(id).vh??'').join(''):'').join();if(G3.livKey===key)return;G3.livKey=key;
  RD.cars.forEach((c,i)=>{const g=G3.cars[i];if(!g)return;const t=RD.teams[c.team];const h=hs(c.name);
    const sk=t&&S&&t.id===S.user?skinEq():null,fin=sk?SKTIER[sk.t][2]:{m:.5,r:.36};const op=RD.teams[1-c.team];const col=sk?(op&&op.name===sk.n?[sk.col[1],sk.col[0]]:sk.col):t&&t.col?t.col:[TC[c.team][0],TC[c.team][1]];g.mats.paint.metalness=g.mats.fend.metalness=fin.m;g.mats.paint.roughness=g.mats.fend.roughness=fin.r;const c1=new THREE.Color(cssHex(col[0])).convertSRGBToLinear(),c2=new THREE.Color(cssHex(col[1])).convertSRGBToLinear();
    g.mats.paint.color.copy(c1);g.mats.fend.color.copy(c1);g.mats.paint2.color.copy(c2);
    const v=vehOf(t&&t.roster?t.roster.map(pl).find(q=>q&&q.name===c.name):null,c.name);g.vars.forEach((vg,j)=>vg.visible=j===v);g.carName=VEH[v].n;g.applyVar(v);
    const b=BOOSTS[(h>>>3)%BOOSTS.length];g.boost=b;g.fmat.forEach((m,k)=>m.color.setRGB(...(k%2?b.out:b.core)));
    g.fx=(h>>>6)%GOALFX.length})}

function faceIn(g,ins){const p=g.attributes.position,ix=g.index.array;const v=i=>new THREE.Vector3(p.getX(i),p.getY(i),p.getZ(i));const a=v(ix[0]),b=v(ix[1]),c=v(ix[2]);const n=b.clone().sub(a).cross(c.clone().sub(a));if(n.dot(ins(a))<0){for(let i=0;i<ix.length;i+=3){const t=ix[i+1];ix[i+1]=ix[i+2];ix[i+2]=t}g.index.needsUpdate=true;g.computeVertexNormals()}}
function g3Setup(){const T=THREE;const {FX,FZ,RR,WH,CR,GW,GH,GD,BR}=A3;
  const cv=document.createElement('canvas');cv.className='g3';cv.style.cssText='position:absolute;inset:0;width:100%;height:100%;display:block';G3.cv=cv;
  const r=new T.WebGLRenderer({canvas:cv,antialias:true,powerPreference:'high-performance'});G3.r=r;r.setPixelRatio(Math.min(window.devicePixelRatio||1,1.5));
  r.outputEncoding=T.sRGBEncoding;r.toneMapping=T.ACESFilmicToneMapping;r.toneMappingExposure=1.05;r.shadowMap.enabled=true;r.shadowMap.type=T.PCFSoftShadowMap;
  const sc=new T.Scene();G3.scene=sc;sc.background=new T.Color(0x05070d);sc.fog=new T.Fog(0x05070d,140,320);
  G3.dot=tex(dotTex());
  G3.hemi=new T.HemisphereLight(0xa8c0ff,0x15201a,.32);sc.add(G3.hemi);
  const sun=new T.DirectionalLight(0xfff6ea,1.15);sun.position.set(-12,110,26);sun.castShadow=true;sun.shadow.mapSize.set(2048,2048);const sc2=sun.shadow.camera;sc2.left=-FX-8;sc2.right=FX+8;sc2.top=FZ+8;sc2.bottom=-FZ-8;sc2.near=10;sc2.far=200;sun.shadow.bias=-.0005;sc.add(sun);G3.sun=sun;
  const fill=new T.DirectionalLight(0xcfe0ff,.22);fill.position.set(40,50,-60);sc.add(fill);G3.fill=fill;
  // stadium floodlights from the four towers, raking the pitch
  G3.spots=[];for(const sx of [-1,1])for(const sz of [-1,1]){const sp=new T.SpotLight(0xfff1dc,.6,300,.5,.7,1);sp.position.set(sx*(FX+38),WH+44,sz*(FZ+32));sp.target.position.set(-sx*FX*.25,0,-sz*FZ*.2);sc.add(sp,sp.target);G3.spots.push(sp)}
  // floor
  const fs=new T.Shape();const ip=rrect(FX-RR,FZ-RR,Math.max(1,CR-RR),8);ip.forEach((p,i)=>i?fs.lineTo(p[0],p[1]):fs.moveTo(p[0],p[1]));
  const fg=new T.ShapeGeometry(fs,8);fg.rotateX(Math.PI/2);const uvs=fg.attributes.uv,ps=fg.attributes.position;for(let i=0;i<ps.count;i++)uvs.setXY(i,(ps.getX(i)/(FX-RR)+1)/2,1-(ps.getZ(i)/(FZ-RR)+1)/2);
  const ft=tex(fieldTex());const lt=tex(lineTex());const gt=new T.CanvasTexture(grainTex());gt.wrapS=gt.wrapT=T.RepeatWrapping;gt.repeat.set(60,48);const floor=new T.Mesh(fg,new T.MeshStandardMaterial({map:ft,roughness:.9,metalness:0,bumpMap:gt,bumpScale:.06,emissive:0xffffff,emissiveMap:lt,emissiveIntensity:.32,side:T.DoubleSide}));floor.receiveShadow=true;sc.add(floor);G3.floor=floor;
  // walls
  const {g:wg,ol}=g3Wall();const ht=tex(hexTex(),[1,1]);
  const wall=new T.Mesh(wg,new T.MeshStandardMaterial({color:0x3a5a8a,map:ht,transparent:true,opacity:.22,roughness:.2,metalness:.2,side:T.FrontSide,depthWrite:false,envMapIntensity:1.5}));wall.receiveShadow=true;sc.add(wall);G3.wall=wall;
  const rampM=new T.MeshStandardMaterial({color:0x0c1219,roughness:.78,metalness:.25,side:T.DoubleSide});G3.rampM=rampM;
  // opaque lower ramp so the floor edge looks solid
  {const pos=[],idx=[];const NR=8;for(let i=0;i<ol.length;i++){const [x,z,nx,nz]=ol[i];for(let j=0;j<=NR;j++){const t=j/NR*Math.PI/2;const d=RR*(1-Math.sin(t)),y=RR*(1-Math.cos(t));pos.push(x-nx*d,y,z-nz*d)}}
   for(let i=0;i<ol.length-1;i++)for(let j=0;j<NR;j++){const mx=(ol[i][0]+ol[i+1][0])/2,mz=(ol[i][1]+ol[i+1][1])/2;if(Math.abs(Math.abs(mx)-FX)<.01&&Math.abs(mz)<GW)continue;const a=i*(NR+1)+j,b=(i+1)*(NR+1)+j;idx.push(a,b,a+1,b,b+1,a+1)}
   const g=new T.BufferGeometry();g.setAttribute('position',new T.Float32BufferAttribute(pos,3));g.setIndex(idx);g.computeVertexNormals();const m=new T.Mesh(g,rampM);m.receiveShadow=true;sc.add(m)}
  // neon lines: floor edge, wall top, by team half
  G3.near=[];const half=(sgn,y,inset)=>{const pts=[];for(const p of ol){if(Math.sign(p[0]||1e-6)!==sgn&&Math.abs(p[0])>.01)continue;if(Math.abs(Math.abs(p[0])-FX)<.01&&Math.abs(p[1])<GW+.01&&y<GH)continue;pts.push([p[0]-p[2]*inset,y,p[1]-p[3]*inset])}return pts};
  for(const sgn of [-1,1]){const col=new T.Color(sgn<0?TC[0][0]:TC[1][0]).convertSRGBToLinear().multiplyScalar(2.2);
    const runs=[];let cur=[];for(const p of ol){const isSide=sgn<0?p[0]<=.01:p[0]>=-.01;const inGoal=Math.abs(Math.abs(p[0])-FX)<.01&&Math.abs(p[1])<GW-.01;if(!isSide||inGoal){if(cur.length>1)runs.push(cur);cur=[];continue}cur.push(p)}if(cur.length>1)runs.push(cur);
    const cls=p=>Math.abs(p[0])>=FX-.01?'e':Math.abs(p[1])>=FZ-.01?'s':'c';
    for(const run of runs){const parts=[];let cur=[run[0]];for(let i=1;i<run.length;i++){cur.push(run[i]);if(i<run.length-1&&cls(run[i])!==cls(run[i+1])&&cls(run[i])!=='c'){parts.push(cur);cur=[run[i]]}else if(i<run.length-1&&cls(run[i])==='c'&&cls(run[i+1])!=='c'){parts.push(cur);cur=[run[i]]}}if(cur.length>1)parts.push(cur);
      for(const pt of parts){if(pt.length<2)continue;const near=pt.every(p=>p[1]>FZ*.2&&Math.abs(p[0])<FX-.01||p[1]>=FZ-.01);const a=g3Line(pt.map(p=>[p[0]-p[2]*RR*.02,RR,p[1]-p[3]*RR*.02]),col,.14),b=g3Line(pt.map(p=>[p[0],WH,p[1]]),col,.2);sc.add(a,b);if(near)G3.near.push(a,b);sc.add(g3Line(pt.map(p=>[p[0]-p[2]*(RR-.3),.06,p[1]-p[3]*(RR-.3)]),col.clone().multiplyScalar(.7),.08,.8))}}}
  // metal ribs between the glass panels, each with a light strip in the side's colour
  {const ribs=[];let acc=0;for(let i=1;i<ol.length;i++){acc+=Math.hypot(ol[i][0]-ol[i-1][0],ol[i][1]-ol[i-1][1]);if(acc>=9){acc=0;const [x,z,nx,nz]=ol[i];if(Math.abs(Math.abs(x)-FX)<.01&&Math.abs(z)<GW+1)continue;ribs.push([x,z,nx,nz])}}
   const rg=new T.CylinderGeometry(.24,.24,WH-RR,12);const rm=new T.MeshStandardMaterial({color:0x2a313c,metalness:.9,roughness:.35,envMapIntensity:1});rm.userData.env=1;const im=new T.InstancedMesh(rg,rm,ribs.length);
   const sg=new T.CylinderGeometry(.06,.06,WH-RR-1,6);const sm=new T.MeshBasicMaterial({color:0xffffff,toneMapped:false});const is=new T.InstancedMesh(sg,sm,ribs.length);const o=new T.Object3D();
   ribs.forEach(([x,z,nx,nz],i)=>{o.position.set(x+nx*.25,RR+(WH-RR)/2,z+nz*.25);o.rotation.set(0,Math.atan2(nx,nz),0);o.updateMatrix();im.setMatrixAt(i,o.matrix);o.position.set(x-nx*.05,RR+(WH-RR)/2,z-nz*.05);o.updateMatrix();is.setMatrixAt(i,o.matrix);
     is.setColorAt(i,new T.Color(x<0?TC[0][0]:TC[1][0]).convertSRGBToLinear().multiplyScalar(1.6))});sc.add(im,is)}
  // contact shadows under the cars (stay on the ground, fade with height)
  {const csm=new T.MeshBasicMaterial({map:G3.dot,color:0x000000,transparent:true,opacity:.6,depthWrite:false});G3.cshadow=[];for(let i=0;i<6;i++){const m=new T.Mesh(new T.PlaneGeometry(6.6,4.2),csm.clone());m.rotation.x=-Math.PI/2;m.renderOrder=1;sc.add(m);G3.cshadow.push(m)}}
  // smoke puffs (normal blending, so they read as smoke and not light)
  {G3.smoke=[];const smm=new T.SpriteMaterial({map:G3.dot,color:0x9aa3b0,transparent:true,opacity:0,depthWrite:false});for(let i=0;i<48;i++){const sp=new T.Sprite(smm.clone());sp.visible=false;sc.add(sp);G3.smoke.push({s:sp,life:0,max:1,v:new T.Vector3()})}}
  // goals
  G3.goals=[];for(const sd of [-1,1]){const tm=sd<0?0:1;const col=new T.Color(TC[tm][0]).convertSRGBToLinear();const gx=sd*FX;const g=new T.Group();
    const fm=new T.MeshBasicMaterial({color:col.clone().multiplyScalar(1.5),toneMapped:false});
    const post=(w,h,d,x,y,z)=>{const m=new T.Mesh(new T.BoxGeometry(w,h,d),fm);m.position.set(x,y,z);g.add(m)};
    {const V=(x,y,z)=>new T.Vector3(x,y,z),cr=1.1;const bend=(x,rad)=>{const c=new T.CurvePath();c.add(new T.LineCurve3(V(x,0,GW),V(x,GH-cr,GW)));c.add(new T.QuadraticBezierCurve3(V(x,GH-cr,GW),V(x,GH,GW),V(x,GH,GW-cr)));c.add(new T.LineCurve3(V(x,GH,GW-cr),V(x,GH,-GW+cr)));c.add(new T.QuadraticBezierCurve3(V(x,GH,-GW+cr),V(x,GH,-GW),V(x,GH-cr,-GW)));c.add(new T.LineCurve3(V(x,GH-cr,-GW),V(x,0,-GW)));const m=new T.Mesh(new T.TubeGeometry(c,80,rad,12,false),fm);g.add(m)};
     bend(gx,.27);bend(gx+sd*GD,.12);for(const z of [-GW,GW])for(const y of [GH]){const c=new T.QuadraticBezierCurve3(V(gx,y,z),V(gx+sd*GD*.6,y+.6,z),V(gx+sd*GD,y-.4,z));g.add(new T.Mesh(new T.TubeGeometry(c,16,.12,8,false),fm))}}
    const inner=new T.MeshBasicMaterial({map:tex(netTex(),[3,1]),color:col.clone().multiplyScalar(1.2),transparent:true,opacity:.55,side:T.DoubleSide,depthWrite:false,toneMapped:false});const backM=new T.MeshStandardMaterial({color:0x0a0f18,emissive:col,emissiveIntensity:.18,roughness:.8,side:T.DoubleSide});
    const back=new T.Mesh(new T.PlaneGeometry(GW*2,GH),backM);back.position.set(gx+sd*GD,GH/2,0);back.rotation.y=Math.PI/2;g.add(back);
    for(const z of [-GW,GW]){const s=new T.Mesh(new T.PlaneGeometry(GD,GH),inner);s.position.set(gx+sd*GD/2,GH/2,z);g.add(s)}
    const top=new T.Mesh(new T.PlaneGeometry(GD,GW*2),inner);top.rotation.x=Math.PI/2;top.position.set(gx+sd*GD/2,GH,0);g.add(top);
    const gf=new T.Mesh(new T.PlaneGeometry(GD+RR,GW*2),new T.MeshStandardMaterial({color:0x1b2a24,roughness:.9}));gf.rotation.x=-Math.PI/2;gf.position.set(gx+sd*(GD-RR)/2,.02,0);gf.receiveShadow=true;g.add(gf);
    const nt=tex(netTex(),[3,1.2]);const net=new T.Mesh(new T.PlaneGeometry(GW*2,GH),new T.MeshBasicMaterial({map:nt,transparent:true,opacity:.45,color:col.clone().multiplyScalar(1.4),side:T.DoubleSide,depthWrite:false,toneMapped:false}));net.position.set(gx+sd*(GD-.2),GH/2,0);net.rotation.y=Math.PI/2;g.add(net);
    const gl=new T.PointLight(col,1.6,30,2);gl.position.set(gx+sd*3,GH*.6,0);g.add(gl);
    const lip=new T.Mesh(new T.PlaneGeometry(1.2,GW*2),new T.MeshBasicMaterial({color:col.clone().multiplyScalar(2.2),toneMapped:false}));lip.rotation.x=-Math.PI/2;lip.position.set(gx-sd*RR*.5,.05,0);g.add(lip);
    sc.add(g);G3.goals.push({g,gl,col})}
  // boost pads
  G3.orbs=[];const big=[[-.86,-.82],[-.86,.82],[.86,-.82],[.86,.82],[0,-.92],[0,.92]];const orbM=new T.MeshBasicMaterial({color:new T.Color(3.4,1.9,.4),toneMapped:false});const baseM=new T.MeshStandardMaterial({color:0x2a2f38,metalness:.7,roughness:.3});
  for(const [bx,bz] of big){const x=bx*(FX-RR-2),z=bz*(FZ-RR-2);const b=new T.Mesh(new T.CylinderGeometry(1.6,1.9,.3,24),baseM);b.position.set(x,.15,z);b.receiveShadow=true;sc.add(b);
    const ring=new T.Mesh(new T.TorusGeometry(1.45,.08,6,32),orbM);ring.rotation.x=Math.PI/2;ring.position.set(x,.32,z);sc.add(ring);
    const o=new T.Mesh(new T.SphereGeometry(.75,20,14),orbM);o.position.set(x,1.6,z);sc.add(o);G3.orbs.push(o)}
  const smallM=new T.MeshBasicMaterial({color:new T.Color(1.5,.85,.18),toneMapped:false});const sg=new T.CircleGeometry(.55,16);sg.rotateX(-Math.PI/2);
  for(let i=-3;i<=3;i++)for(const j of [-.6,-.25,.25,.6]){if(i===0&&Math.abs(j)<.3)continue;const m=new T.Mesh(sg,smallM);m.position.set(i*FX*.27,.07,j*FZ*.9);sc.add(m)}
  // stands, crowd, LED band, roof
  const ctex=tex(crowdTex(),[10,1]);const led=tex(ledTex(),[3,1]);G3.led=led;
  {const so=rrect(FX+GD+1.5,FZ+4,CR+6,10);const gnd=new T.Mesh(new T.PlaneGeometry(500,400),new T.MeshStandardMaterial({color:0x070a10,roughness:1}));gnd.rotation.x=-Math.PI/2;gnd.position.y=-.12;sc.add(gnd);G3.gnd=gnd;const rings=[[0,0,1.0],[16,12,1.0],[50,58,1.0]];
   const mk=(r0,r1,y0,y1,mat,v0,v1)=>{const pos=[],uv=[],idx=[];let acc=0;const n=so.length;for(let i=0;i<=n;i++){const p=so[i%n];if(i)acc+=Math.hypot(p[0]-so[(i-1)%n][0],p[1]-so[(i-1)%n][1]);pos.push(p[0]+p[2]*r0,y0,p[1]+p[3]*r0,p[0]+p[2]*r1,y1,p[1]+p[3]*r1);uv.push(acc/40,v0,acc/40,v1)}
     for(let i=0;i<n;i++){const a=i*2;idx.push(a,a+2,a+1,a+1,a+2,a+3)}const g=new T.BufferGeometry();g.setAttribute('position',new T.Float32BufferAttribute(pos,3));g.setAttribute('uv',new T.Float32BufferAttribute(uv,2));g.setIndex(idx);g.computeVertexNormals();faceIn(g,a=>new THREE.Vector3(-a.x,40,-a.z));const m=new T.Mesh(g,mat);sc.add(m);return m};G3.mkRing=mk;const roofG=new T.Group(),towerG=new T.Group();sc.add(roofG,towerG);G3.roofG=roofG;G3.towerG=towerG;
   G3.standB=mk(0,1,0,WH+6,new T.MeshStandardMaterial({color:0x0b1018,roughness:.7}),0,1);
   mk(1,2,WH+6,WH+8,new T.MeshBasicMaterial({map:led,toneMapped:false,color:new T.Color(1.8,1.8,1.8)}),0,1);
   ctex.repeat.set(1,1);G3.ctex=ctex;
   const mkP=(prof,mat)=>{const pos=[],uv=[],idx=[];const n=so.length;let base=0;for(let j=0;j<prof.length-1;j++){const [ra,ya,va]=prof[j],[rb,yb,vb]=prof[j+1];let acc=0;for(let i=0;i<=n;i++){const p=so[i%n];if(i)acc+=Math.hypot(p[0]-so[(i-1)%n][0],p[1]-so[(i-1)%n][1]);pos.push(p[0]+p[2]*ra,ya,p[1]+p[3]*ra,p[0]+p[2]*rb,yb,p[1]+p[3]*rb);uv.push(acc/40,va,acc/40,vb)}for(let i=0;i<n;i++){const a=base+i*2;idx.push(a,a+2,a+1,a+1,a+2,a+3)}base+=(n+1)*2}
     const g=new T.BufferGeometry();g.setAttribute('position',new T.Float32BufferAttribute(pos,3));g.setAttribute('uv',new T.Float32BufferAttribute(uv,2));g.setIndex(idx);g.computeVertexNormals();faceIn(g,a=>new THREE.Vector3(-a.x,40,-a.z));return new T.Mesh(g,mat)};
   const cg=new T.Group();sc.add(cg);G3.crowdG=cg;G3.crowd=mkP([[2,WH+8,0],[22,WH+28,.48],[25,WH+33,.52],[46,WH+52,1]],new T.MeshStandardMaterial({map:ctex,roughness:.95,emissive:0xffffff,emissiveMap:ctex,emissiveIntensity:.35}));cg.add(G3.crowd);
   cg.add(mkP([[22,WH+28,0],[22.4,WH+31,1]],new T.MeshBasicMaterial({map:led,toneMapped:false,color:new T.Color(1.5,1.5,1.5)})),mkP([[22.4,WH+31,0],[25,WH+31,1],[25,WH+33,1]],new T.MeshStandardMaterial({color:0x151a22,roughness:.8})));
   ctex.repeat.set(7,4)
   const roof=new T.Mesh(new T.SphereGeometry(1,64,20,0,Math.PI*2,0,Math.PI/2),new T.MeshStandardMaterial({color:0x080b12,roughness:.9,metalness:.3,side:T.BackSide}));roof.scale.set(150,34,128);roof.position.y=WH+50;roofG.add(roof);
   {const bm=new T.MeshStandardMaterial({color:0x232a35,metalness:.85,roughness:.4});const dome=(u,a)=>new T.Vector3(Math.cos(a)*Math.cos(u)*147,WH+50+Math.sin(u)*33,Math.sin(a)*Math.cos(u)*125);
    for(let i=0;i<12;i++){const a=i/12*Math.PI;const pts=[];for(let k=0;k<=24;k++){const u=k/24*Math.PI;pts.push(dome(u<Math.PI/2?u:Math.PI-u,u<Math.PI/2?a:a+Math.PI))}roofG.add(new T.Mesh(new T.TubeGeometry(new T.CatmullRomCurve3(pts),48,.55,8,false),bm))}
    for(const u of [.35,.75]){const pts=[];for(let k=0;k<64;k++)pts.push(dome(u,k/64*Math.PI*2));roofG.add(new T.Mesh(new T.TubeGeometry(new T.CatmullRomCurve3(pts,true),128,.45,8,true),bm))}}
   const lm=new T.MeshBasicMaterial({color:new T.Color(2.4,2.4,2.6),toneMapped:false});const bm2=new T.MeshStandardMaterial({color:0x1a2029,metalness:.8,roughness:.35});{const halo=new T.Mesh(new T.TorusGeometry(1,.012,8,96),lm);halo.rotation.x=Math.PI/2;halo.scale.set(70,58,70);halo.position.y=WH+34;roofG.add(halo);const h2=halo.clone();h2.scale.set(52,42,52);h2.position.y=WH+40;roofG.add(h2);
    const jb=new T.Group();const shell=new T.Mesh(new T.CylinderGeometry(9,9,7,8,1,true),new T.MeshBasicMaterial({map:led,toneMapped:false,color:new T.Color(1.4,1.4,1.4),side:T.DoubleSide}));jb.add(shell);const cap=new T.Mesh(new T.CylinderGeometry(9.4,7,3,8),bm2);cap.position.y=5;jb.add(cap);const bot=new T.Mesh(new T.CylinderGeometry(7,9.4,1.6,8),bm2);bot.position.y=-4.3;jb.add(bot);jb.position.y=WH+44;roofG.add(jb);G3.jumbo=jb}
   for(const sx of [-1,1])for(const sz of [-1,1]){const t=new T.Mesh(new T.CylinderGeometry(.9,1.8,52,16),bm2);t.position.set(sx*(FX+40),WH+20,sz*(FZ+34));towerG.add(t);const hd=new T.Group();const fr=new T.Mesh(new T.CylinderGeometry(6,6,4.4,24,1,true,-.7,1.4),bm2);fr.position.z=-6;hd.add(fr);for(let a=-2;a<=2;a++)for(let b=0;b<2;b++){const d=new T.Mesh(new T.CircleGeometry(.62,20),lm);const an=a*.26;d.position.set(Math.sin(an)*6.05,b*1.9-.95,Math.cos(an)*6.05-6);d.rotation.y=an;hd.add(d)}hd.position.set(sx*(FX+38),WH+44,sz*(FZ+32));hd.lookAt(0,0,0);towerG.add(hd)}G3.lampM=lm}
  // ball
  const bt=tex(ballTex());G3.ball=new T.Mesh(new T.SphereGeometry(BR,40,28),new T.MeshPhysicalMaterial({map:bt,roughness:.4,metalness:.55,clearcoat:.6,clearcoatRoughness:.15,emissive:0x223044,emissiveMap:tex(ballEmTex()),emissiveIntensity:.3,envMapIntensity:1}));G3.ball.material.userData.env=1;G3.ball.castShadow=true;sc.add(G3.ball);
  G3.bshadow=new T.Mesh(new T.CircleGeometry(BR*1.1,24),new T.MeshBasicMaterial({color:0x000000,transparent:true,opacity:.45,depthWrite:false}));G3.bshadow.rotation.x=-Math.PI/2;sc.add(G3.bshadow);G3.bring=new T.Mesh(new T.RingGeometry(BR*1.05,BR*1.25,32),new T.MeshBasicMaterial({color:new T.Color(2,2,2.4),transparent:true,opacity:.5,side:T.DoubleSide,toneMapped:false,depthWrite:false}));G3.bring.rotation.x=-Math.PI/2;sc.add(G3.bring);
  // cars pool
  G3.cars=[];for(let i=0;i<6;i++){const c=g3Car(i<3?0:1);c.visible=false;sc.add(c);G3.cars.push(c)}
  // particles
  const MAXP=1500;const pg=new T.BufferGeometry();G3.pp=new Float32Array(MAXP*3);G3.pc=new Float32Array(MAXP*3);pg.setAttribute('position',new T.BufferAttribute(G3.pp,3));pg.setAttribute('color',new T.BufferAttribute(G3.pc,3));pg.setDrawRange(0,0);
  G3.pts=new T.Points(pg,new T.PointsMaterial({size:.5,map:G3.dot,vertexColors:true,transparent:true,blending:T.AdditiveBlending,depthWrite:false,toneMapped:false}));G3.pts.frustumCulled=false;sc.add(G3.pts);G3.MAXP=MAXP;
  G3.rings=[];for(let i=0;i<6;i++){const m=new T.Mesh(new T.RingGeometry(.86,1,48),new T.MeshBasicMaterial({color:0xffffff,transparent:true,opacity:0,side:T.DoubleSide,blending:T.AdditiveBlending,depthWrite:false,toneMapped:false}));m.rotation.x=-Math.PI/2;m.visible=false;sc.add(m);G3.rings.push(m)}
  G3.shock=new T.Mesh(new T.SphereGeometry(1,32,20),new T.MeshBasicMaterial({color:0xffffff,transparent:true,opacity:0,blending:T.AdditiveBlending,depthWrite:false,toneMapped:false}));G3.shock.visible=false;sc.add(G3.shock);
  // env map for reflections
  try{{const env=stadiumEnv(r);G3.env0=env;sc.traverse(o=>{const m=o.material;if(m&&m.isMeshStandardMaterial&&m.userData.env){m.envMap=env;m.needsUpdate=true}})}}catch(e){}
  // camera & post
  G3.cam=new T.PerspectiveCamera(42,16/9,.5,700);G3.cam.position.set(0,40,90);G3.look=new T.Vector3();G3.cpos=new T.Vector3(0,40,90);
  const comp=new T.EffectComposer(r);comp.addPass(new T.RenderPass(sc,G3.cam));G3.bloom=new T.UnrealBloomPass(new T.Vector2(512,288),.55,.45,.9);comp.addPass(G3.bloom);comp.addPass(new T.ShaderPass(T.GammaCorrectionShader));
  G3.fin=new T.ShaderPass({uniforms:{tDiffuse:{value:null},ca:{value:.0012},vig:{value:.32}},vertexShader:'varying vec2 vUv;void main(){vUv=uv;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}',
    fragmentShader:'uniform sampler2D tDiffuse;uniform float ca,vig;varying vec2 vUv;void main(){vec2 d=vUv-.5;float r2=dot(d,d);vec2 o=d*ca*(1.+r2*4.);vec3 c=vec3(texture2D(tDiffuse,vUv+o).r,texture2D(tDiffuse,vUv).g,texture2D(tDiffuse,vUv-o).b);c*=1.-vig*smoothstep(.12,.55,r2);gl_FragColor=vec4(c,1.);}'});comp.addPass(G3.fin);
  if(T.FXAAShader){G3.fxaa=new T.ShaderPass(T.FXAAShader);comp.addPass(G3.fxaa)}G3.comp=comp;
  G3.rec=[];G3.sched=[];G3.tmp=[];G3.w=0;G3.h=0;G3.t0=performance.now();G3.v=new T.Vector3();G3.goalT=-99}
/* ---------- arenas: a different stadium for each match ---------- */
const ARENAS=[
  {n:'Dôme Nexus',in:1,fog:[140,320],bg:0x05070d,hemi:[0xa8c0ff,0x15201a,.32],sun:[0xfff6ea,1.15,[-12,110,26]],fill:.22,spotC:0xfff1dc,exp:1.05,bk:1,stand:0x0b1018,ramp:0x0c1219,gnd:0x070a10,lamp:1,crowdE:.35},
  {n:'Stade Azur',sky:['#2f6fc9','#7fb2e8','#d7e9f7'],clouds:1,sunDisk:[3,2.8,2.4],fog:[260,900],hemi:[0xd6e8ff,0x51703e,.6],sun:[0xfff3df,1.9,[-45,100,35]],fill:.35,exp:.95,bk:.35,grass:'#2f6e35',stripe:.1,seat:'#566578',crowdE:.04,stand:0x8d96a3,ramp:0x3a4552,gnd:0x4c6b3d,lamp:.35,canopy:0xe9eef3,scenery:'hills'},
  {n:'Canyon Ocre',sky:['#2a2150','#b0506a','#ffad5c'],sunDisk:[4,2.2,.9],fog:[240,860],hemi:[0xffc8a0,0x5a3a28,.55],sun:[0xffa45c,2.1,[-100,34,36]],fill:.25,spotC:0xffd2a0,exp:1.05,bk:.75,grass:'#4e5b2b',stripe:.06,seat:'#4f3428',crowdE:.1,stand:0x6b4632,ramp:0x2e2019,gnd:0x8a5a3a,lamp:1,canopy:0x3a2a22,scenery:'mesas'},
  {n:'Banquise Boréale',sky:['#02040d','#0b1b3a','#26476f'],stars:1,aurora:1,fog:[180,760],hemi:[0xa8c4ff,0x2a3a55,.5],sun:[0xc6dbff,1,[35,105,-40]],fill:.3,spotC:0xe4efff,exp:1.05,bk:1,grass:'#45625e',frost:1,stripe:.05,seat:'#1d2a3c',crowdE:.25,stand:0x2a3646,ramp:0x1b2533,gnd:0xdfe8f2,lamp:1,canopy:0x1a2230,scenery:'peaks',fx:'snow'},
  {n:'Docks Néon',sky:['#05030c','#1a0d33','#3b1846'],stars:0,fog:[170,700],hemi:[0x9a7cff,0x120c20,.35],sun:[0xc8b4ff,.7,[20,110,40]],fill:.2,spotC:[0xff4fd8,0x38e1ff],exp:1.05,bk:1.2,grass:'#1f3d30',wet:1,stripe:.05,seat:'#120b1e',crowdE:.4,stand:0x150f22,ramp:0x0d0a16,gnd:0x0c0a12,lamp:1,canopy:0x120e1c,scenery:'city',fx:'rain'},
  {n:'Arène Stellaire',sky:['#040919','#0e2250','#2b417c'],stars:1,clouds:1,cloudC:'140,165,230',cloudA:.2,fog:[220,860],hemi:[0x8fa8ff,0x1a2235,.5],sun:[0xbfd0ff,.8,[25,110,30]],fill:.3,spotC:0xffffff,exp:1.1,bk:1.15,grass:'#285c32',stripe:.08,seat:'#0b101c',crowdE:.6,stand:0x0e131c,ramp:0x111722,gnd:0x0a0e16,lamp:1.2,scenery:'stellar',ads:1,tall:1}];
function nextArena(){if(!S)return 0;S.arenaN=((S.arenaN??0)+1)%ARENAS.length;return S.arenaN}
function skyTex(th){const [c0,c1,c2]=th.sky;return cvs(2048,1024,(x,W,H)=>{const g=x.createLinearGradient(0,0,0,H);g.addColorStop(0,c0);g.addColorStop(.3,c1);g.addColorStop(.5,c2);g.addColorStop(1,c2);x.fillStyle=g;x.fillRect(0,0,W,H);
  let s=11;const r=()=>(s=s*16807%2147483647)/2147483647;
  if(th.stars)for(let i=0;i<1400;i++){const y=r()*H*.46;x.fillStyle=`rgba(255,255,255,${(.25+r()*.75)*(1-y/(H*.5))})`;const z=r()<.06?2.4:1.2;x.fillRect(r()*W,y,z,z)}
  if(th.aurora){x.globalCompositeOperation='lighter';for(let b=0;b<3;b++){const y0=H*(.2+b*.06);for(let i=0;i<W;i+=3){const y=y0+Math.sin(i/W*Math.PI*6+b*2)*H*.04+Math.sin(i/W*Math.PI*17)*H*.01;const gg=x.createLinearGradient(0,y-H*.09,0,y+H*.02);const a=.06+.05*Math.sin(i/W*Math.PI*10+b);gg.addColorStop(0,'rgba(80,255,170,0)');gg.addColorStop(.7,`rgba(80,255,170,${a})`);gg.addColorStop(1,'rgba(60,180,255,0)');x.fillStyle=gg;x.fillRect(i,y-H*.09,3,H*.11)}}x.globalCompositeOperation='source-over'}
  if(th.clouds)for(let c=0;c<46;c++){const cx=r()*W,cy=H*(.22+r()*.25),sc=.5+r();for(let k=0;k<9;k++){const px=cx+(r()-.5)*160*sc,py=cy+(r()-.5)*26*sc,rr=(30+r()*50)*sc*(1-(cy/H-.22));const gg=x.createRadialGradient(px,py,0,px,py,rr);const cc=th.cloudC||'255,255,255';gg.addColorStop(0,`rgba(${cc},${th.cloudA||.55})`);gg.addColorStop(1,`rgba(${cc},0)`);x.fillStyle=gg;x.fillRect(px-rr,py-rr,rr*2,rr*2)}}})}
function jumboTex(){return cvs(512,288,(x,W,H)=>{x.fillStyle='#060a14';x.fillRect(0,0,W,H);const g=x.createLinearGradient(0,0,W,0);g.addColorStop(0,'#1f6fff');g.addColorStop(.45,'#0b1530');g.addColorStop(.55,'#2a1406');g.addColorStop(1,'#ff7a1a');x.fillStyle=g;x.fillRect(8,8,W-16,H-16);
  x.fillStyle='rgba(0,0,0,.35)';for(let y=8;y<H-8;y+=4)x.fillRect(8,y,W-16,1);x.textAlign='center';x.textBaseline='middle';x.fillStyle='#fff';x.font='700 54px "Chakra Petch","Chakra Petch RLM",sans-serif';x.fillText('RL MANAGER',W/2,H*.42);x.font='700 30px "Chakra Petch","Chakra Petch RLM",sans-serif';x.fillStyle='#ffd27a';x.fillText('● LIVE',W/2,H*.7)})}
function adsTex(){return cvs(1024,256,(x,W,H)=>{x.fillStyle='#070a12';x.fillRect(0,0,W,H);const y0=H*.66,bh=H*.3;x.fillStyle='#0c1424';x.fillRect(0,y0,W,bh);const words=['RL MANAGER','SAISON 2027','ARÈNE STELLAIRE'];
  for(let k=0;k<4;k++){const x0=k*W/4,c=k%2?'#ff8a2a':'#3d8bff';x.fillStyle=c;if(k%2===0){for(let i=0;i<4;i++){const cx=x0+30+i*36;x.beginPath();x.moveTo(cx,y0+10);x.lineTo(cx+22,y0+bh/2);x.lineTo(cx,y0+bh-10);x.lineTo(cx+10,y0+bh-10);x.lineTo(cx+32,y0+bh/2);x.lineTo(cx+10,y0+10);x.fill()}}else{x.font=`700 ${bh*.5}px "Chakra Petch","Chakra Petch RLM",sans-serif`;x.textAlign='center';x.textBaseline='middle';x.fillText(words[(k>>1)%words.length],x0+W/8,y0+bh/2+2)}}
  x.fillStyle='rgba(255,255,255,.08)';for(let i=0;i<W;i+=3)x.fillRect(i,y0,1,bh)})}
function winTex(){return cvs(128,256,(x,W,H)=>{x.fillStyle='#000';x.fillRect(0,0,W,H);let s=5;const r=()=>(s=s*16807%2147483647)/2147483647;
  for(let y=4;y<H;y+=10)for(let i=3;i<W;i+=9){if(r()<.42)continue;const v=r();x.fillStyle=v<.12?'#ff7be6':v<.24?'#6fe6ff':`rgba(255,${200+r()*40|0},${130+r()*60|0},${.5+r()*.5})`;x.fillRect(i,y,5,6)}})}
function g3Scenery(th){const T=THREE,g=new T.Group();const rough=(geo,f)=>{geo.computeBoundingBox();const bb=geo.boundingBox,p=geo.attributes.position;for(let i=0;i<p.count;i++){const x=p.getX(i),y=p.getY(i),z=p.getZ(i),t=(y-bb.min.y)/(bb.max.y-bb.min.y||1),k=f(x,y,z,Math.atan2(z,x),t);p.setX(i,x*k);p.setZ(i,z*k)}geo.computeVertexNormals()};let s=hs(th.n);const r=()=>(s=s*16807%2147483647)/2147483647;const ring=(n,d0,d1,f)=>{for(let i=0;i<n;i++){const a=i/n*Math.PI*2+r()*.3,d=d0+r()*(d1-d0);f(Math.cos(a)*d,Math.sin(a)*d*.9,i)}};
  if(th.scenery==='hills'){const m=new T.MeshStandardMaterial({color:0x5b7b48,roughness:1});ring(10,560,780,(x,z)=>{const h=new T.Mesh(new T.SphereGeometry(1,32,16),m);h.scale.set(110+r()*120,18+r()*80,110+r()*120);h.position.set(x,-8,z);g.add(h)})}
  if(th.scenery==='mesas'){ring(16,300,700,(x,z)=>{const rad=25+r()*55,h=40+r()*110;const geo=new T.CylinderGeometry(rad*.82,rad*1.15,h,40,10);rough(geo,(px,py,pz,a,t)=>1+.09*Math.sin(a*5+t*3)+.05*Math.sin(a*13)+.06*Math.sin(t*Math.PI*9)*(t<.97));const m=new T.Mesh(geo,new T.MeshStandardMaterial({color:new T.Color().setHSL(.04+r()*.03,.55,.28+r()*.12),roughness:1}));m.position.set(x,h/2-2,z);m.rotation.y=r()*3;g.add(m)})}
  if(th.scenery==='peaks'){const m=new T.MeshStandardMaterial({color:0xdde7f5,roughness:.85});ring(18,360,720,(x,z)=>{const h=110+r()*170;const rad=70+r()*90,geo=new T.CylinderGeometry(rad*.06,rad,h,48,14);const ph=r()*9;rough(geo,(px,py,pz,a,t)=>1+.22*Math.sin(a*3+ph)*(1-t)+.1*Math.sin(a*11+ph*2)+.06*Math.sin(t*20+a*4));const c=new T.Mesh(geo,m);c.position.set(x,h/2-4,z);c.rotation.y=r()*3;g.add(c)})}
  if(th.scenery==='city'){const wt=tex(winTex());const bk=[[0,60,[2,3]],[60,120,[2,6]],[120,999,[3,11]]].map(([lo,hi,rep])=>{const t=wt.clone();t.needsUpdate=true;t.wrapS=t.wrapT=T.RepeatWrapping;t.repeat.set(...rep);return {lo,hi,m:new T.MeshStandardMaterial({color:0x0c0a14,roughness:.6,metalness:.4,emissive:0xffffff,emissiveMap:t,emissiveIntensity:1.1}),l:[]}});
    ring(110,190,560,(x,z)=>{const h=30+r()*r()*230;const b=bk.find(b=>h>=b.lo&&h<b.hi);b.l.push([x,z,14+r()*26,h,14+r()*26])});
    const o=new T.Object3D();for(const b of bk){if(!b.l.length)continue;const im=new T.InstancedMesh(new T.BoxGeometry(1,1,1),b.m,b.l.length);b.l.forEach(([x,z,w,h,d],i)=>{o.position.set(x,h/2-2,z);o.scale.set(w,h,d);o.rotation.set(0,Math.atan2(x,z),0);o.updateMatrix();im.setMatrixAt(i,o.matrix)});g.add(im)}
    const nc=[[3,.4,2.6],[.4,2.4,3.2],[3.2,1.6,.3]];for(let i=0;i<12;i++){const b=bk[2].l[i]||bk[1].l[i];if(!b)break;const [x,z,w,h]=b;const sg=new T.Mesh(new T.PlaneGeometry(w*.9,4),new T.MeshBasicMaterial({color:new T.Color(...nc[i%3]),toneMapped:false,side:T.DoubleSide}));sg.position.set(x*.97,h-6,z*.97);sg.lookAt(0,h-6,0);g.add(sg)}}
  if(th.scenery==='stellar'){const V=(x,y,z)=>new T.Vector3(x,y,z),up=V(0,1,0);const steel=new T.MeshStandardMaterial({color:0x2c3442,metalness:.85,roughness:.38});const lampM=new T.MeshBasicMaterial({color:new T.Color(3.2,3.2,3.4),toneMapped:false});
    const beam=(a,b,rad,m)=>{const d=b.clone().sub(a),L=d.length();const c=new T.Mesh(new T.CylinderGeometry(rad,rad,L,10),m||steel);c.position.copy(a).addScaledVector(d,.5);c.quaternion.setFromUnitVectors(up,d.normalize());g.add(c);return c};
    // two cantilever steel roofs over the side stands: deck, front truss, light row, raked masts and stays
    for(const sz of [-1,1]){const deck=new T.Mesh(new T.BoxGeometry(176,2,36),steel);deck.position.set(0,93,sz*86);deck.rotation.x=sz*.1;g.add(deck);
      const zf=sz*68;beam(V(-88,94,zf),V(88,94,zf),.7);beam(V(-88,86,zf),V(88,86,zf),.7);for(let i=0;i<22;i++){const x0=-88+i*8;beam(V(x0,i%2?94:86,zf),V(x0+8,i%2?86:94,zf),.35)}
      const strip=new T.Mesh(new T.BoxGeometry(170,.7,1),lampM);strip.position.set(0,85,zf);g.add(strip);
      const lg=new T.SphereGeometry(.9,10,8);const li=new T.InstancedMesh(lg,lampM,30);const o=new T.Object3D();for(let i=0;i<30;i++){o.position.set(-84+i*5.8,84.2,zf+sz*1.5);o.updateMatrix();li.setMatrixAt(i,o.matrix)}g.add(li);
      for(const x of [-66,-22,22,66]){beam(V(x,0,sz*114),V(x,104,sz*100),1.5);beam(V(x,104,sz*100),V(x,94,zf),.18);beam(V(x,104,sz*100),V(x*.6,93,sz*104),.4)}}
    // corner floodlight masts with a grid of lamps aimed at the pitch
    for(const sx of [-1,1])for(const sz of [-1,1]){const p=V(sx*112,0,sz*74);beam(p,V(sx*108,100,sz*72),1.3);const hd=new T.Group();const fr=new T.Mesh(new T.BoxGeometry(16,9,1.2),steel);hd.add(fr);for(let i=0;i<5;i++)for(let j=0;j<3;j++){const d=new T.Mesh(new T.CircleGeometry(1.15,16),lampM);d.position.set(-6+i*3,-2.8+j*2.8,.7);hd.add(d)}hd.position.set(sx*107,104,sz*71);hd.lookAt(0,0,0);g.add(hd)}
    // suspended four-sided screen hanging from the roofs by cables
    {const jt=tex(jumboTex());const jb=new T.Group();jb.add(new T.Mesh(new T.BoxGeometry(18,11,18),steel));const sm=new T.MeshBasicMaterial({map:jt,toneMapped:false,color:new T.Color(1.05,1.05,1.05)});for(let k=0;k<4;k++){const s=new T.Mesh(new T.PlaneGeometry(17,9.4),sm);const a=k*Math.PI/2;s.position.set(Math.sin(a)*9.05,0,Math.cos(a)*9.05);s.rotation.y=a;jb.add(s)}
      const rm=new T.MeshBasicMaterial({color:new T.Color(.6,2.2,3.2),toneMapped:false});for(const y of [-5.9,5.9]){const r=new T.Mesh(new T.BoxGeometry(18.6,.5,18.6),rm);r.position.y=y;jb.add(r)}const cone=new T.Mesh(new T.CylinderGeometry(6,3,4,4),steel);cone.rotation.y=Math.PI/4;cone.position.y=-8;jb.add(cone);
      jb.position.set(0,84,0);g.add(jb);for(const sx of [-1,1])for(const sz of [-1,1])beam(V(sx*9,89.5,sz*9),V(sx*44,93,sz*68),.12)}
    // searchlights sweeping the sky and flame jets at the foot of the stands (they flare on goals)
    const bms=[],pyro=[];const so=rrect(A3.FX+A3.GD+1.5,A3.FZ+4,A3.CR+6,6);const bg=new T.CylinderGeometry(7,.5,240,20,1,true);bg.translate(0,120,0);
    for(let i=0;i<10;i++){const p=so[Math.floor(i/10*so.length)];const m=new T.Mesh(bg,new T.MeshBasicMaterial({color:i%2?new T.Color(.15,.45,1.2):new T.Color(1.2,.5,.12),transparent:true,opacity:.11,blending:T.AdditiveBlending,depthWrite:false,side:T.DoubleSide,fog:false,toneMapped:false}));m.position.set(p[0]+p[2]*44,A3.WH+34,p[1]+p[3]*44);m.userData.ph=i*1.7;g.add(m);bms.push(m)}
    const pg=new T.CylinderGeometry(.15,1.4,1,14,1,true);pg.translate(0,.5,0);for(let i=0;i<12;i++){const p=so[Math.floor((i+.5)/12*so.length)];const m=new T.Mesh(pg,new T.MeshBasicMaterial({color:new T.Color(3.2,1.3,.3),transparent:true,opacity:.85,blending:T.AdditiveBlending,depthWrite:false,toneMapped:false}));m.position.set(p[0]+p[2]*1.6,A3.WH+8,p[1]+p[3]*1.6);g.add(m);pyro.push(m)}
    g.userData.beams=bms;g.userData.pyro=pyro}
  if(th.fx){const rain=th.fx==='rain',n=rain?1600:2600,p=new Float32Array(n*(rain?6:3));for(let i=0;i<n;i++){const x=(r()-.5)*240,y=r()*90,z=(r()-.5)*200;if(rain){p.set([x,y,z,x+.15,y+1.8,z],i*6)}else p.set([x,y,z],i*3)}
    const geo=new T.BufferGeometry();geo.setAttribute('position',new T.BufferAttribute(p,3));const f=rain?new T.LineSegments(geo,new T.LineBasicMaterial({color:0xa8b8ff,transparent:true,opacity:.35,depthWrite:false})):new T.Points(geo,new T.PointsMaterial({size:.55,map:G3.dot,color:0xffffff,transparent:true,opacity:.9,depthWrite:false}));f.frustumCulled=false;g.add(f);g.userData.fx=f}
  if(th.canopy){const top=A3.WH+8+44*.6;const c=G3.mkRing(26,50,top+12,top+8,new T.MeshStandardMaterial({color:th.canopy,emissive:th.canopy,emissiveIntensity:.3,roughness:.7,metalness:.1,side:T.DoubleSide}),0,1);c.parent.remove(c);c.castShadow=false;g.add(c);
    const lm=new T.MeshBasicMaterial({color:new T.Color(2.2,2.2,2.3),toneMapped:false});const l=G3.mkRing(26,27,top+11.8,top+11.6,lm,0,1);l.parent.remove(l);if(!th.sunDisk||th.sunDisk[2]<1)g.add(l)}
  return g}
function arenaEnv(th){const T=THREE,es=new T.Scene();es.add(new T.Mesh(new T.SphereGeometry(100,32,16),new T.MeshBasicMaterial({map:th._sky,side:T.BackSide})));
  const fl=new T.Mesh(new T.PlaneGeometry(200,200),new T.MeshBasicMaterial({color:new T.Color(th.gnd).multiplyScalar(.5)}));fl.rotation.x=-Math.PI/2;fl.position.y=-12;es.add(fl);
  if(th.sunDisk){const sd=new T.Mesh(new T.SphereGeometry(8,12,8),new T.MeshBasicMaterial({color:new T.Color(...th.sunDisk).multiplyScalar(3)}));sd.position.set(...th.sun[2]).normalize().multiplyScalar(80);es.add(sd)}
  else{const fm=new T.MeshBasicMaterial({color:new T.Color(1.4,1.35,1.25)});for(const sx of [-1,1])for(const sz of [-1,1]){const m=new T.Mesh(new T.BoxGeometry(10,6,1),fm);m.position.set(sx*60,32,sz*50);m.lookAt(0,0,0);es.add(m)}}
  const pm=new T.PMREMGenerator(G3.r);const env=pm.fromScene(es,.02).texture;pm.dispose();return env}
function g3Arena(i){const T=THREE,th=ARENAS[i]||ARENAS[0],sc=G3.scene,out=!th.in;G3.arena=i;
  if(out&&!th._sky)th._sky=tex(skyTex(th));
  if(!G3.sky){G3.sky=new T.Mesh(new T.SphereGeometry(1000,48,24),new T.MeshBasicMaterial({side:T.BackSide,fog:false,toneMapped:false}));sc.add(G3.sky);
    G3.sunS=new T.Sprite(new T.SpriteMaterial({map:G3.dot,blending:T.AdditiveBlending,fog:false,toneMapped:false,depthWrite:false,transparent:true}));G3.sunS.scale.set(220,220,1);sc.add(G3.sunS)}
  G3.sky.visible=out;if(out){G3.sky.material.map=th._sky;G3.sky.material.needsUpdate=true}
  G3.sunS.visible=!!th.sunDisk;if(th.sunDisk){G3.sunS.material.color.setRGB(...th.sunDisk);G3.sunS.position.set(...th.sun[2]).normalize().multiplyScalar(900)}
  const hz=new T.Color(out?th.sky[2]:th.bg);sc.background=hz;sc.fog=new T.Fog(hz,th.fog[0],th.fog[1]);
  G3.cam.far=out?1500:700;G3.cam.updateProjectionMatrix();
  G3.hemi.color.set(th.hemi[0]);G3.hemi.groundColor.set(th.hemi[1]);G3.hemi.intensity=th.hemi[2];
  G3.sun.color.set(th.sun[0]);G3.sun.intensity=th.sun[1];G3.sun.position.set(...th.sun[2]).normalize().multiplyScalar(113);G3.fill.intensity=th.fill;
  const q=G3.q??2;G3.spots.forEach((sp,k)=>{sp.visible=!!th.spotC&&q>1;if(th.spotC)sp.color.set(Array.isArray(th.spotC)?th.spotC[k%2]:th.spotC)});
  G3.r.toneMappingExposure=th.exp;G3.bk=th.bk;
  G3.roofG.visible=!out;G3.lampM.color.setRGB(2.4*th.lamp,2.4*th.lamp,2.6*th.lamp);
  {const sm=G3.standB.material;if(th.ads&&!G3.adsT)G3.adsT=tex(adsTex(),[1,1]);const want=th.ads?G3.adsT:null;if(sm.map!==want){sm.map=sm.emissiveMap=want;sm.emissive.set(want?0xffffff:0);sm.emissiveIntensity=1.3;sm.needsUpdate=true}sm.color.set(want?0x888888:th.stand)}G3.rampM.color.set(th.ramp);G3.gnd.material.color.set(th.gnd);G3.gnd.scale.set(out?3.4:1,out?4:1,1);
  const key=JSON.stringify([th.grass,th.stripe,th.frost,th.wet]);if(G3.fKey!==key){G3.fKey=key;const fm=G3.floor.material;fm.map.dispose();fm.map=tex(fieldTex(th));fm.needsUpdate=true}
  const fm=G3.floor.material;fm.roughness=th.wet?.38:.9;fm.metalness=th.wet?.2:0;
  if(G3.cKey!==(th.seat||'')){G3.cKey=th.seat||'';const cm=G3.crowd.material,ct=tex(crowdTex(th),[7,4]);G3.ctex.dispose();cm.map=cm.emissiveMap=ct;G3.ctex=ct;cm.needsUpdate=true}
  G3.crowd.material.emissiveIntensity=th.crowdE;const sh=out&&!th.tall?.6:1;G3.crowdG.scale.y=sh;G3.crowdG.position.y=(A3.WH+8)*(1-sh);
  const env=out?(th._env=th._env||arenaEnv(th)):G3.env0;if(env){sc.traverse(o=>{const m=o.material;if(m&&m.isMeshStandardMaterial&&m.userData.env&&m.envMap!==env){m.envMap=env;m.needsUpdate=true}});fm.envMap=th.wet?env:null;fm.envMapIntensity=.9;fm.needsUpdate=true}
  if(G3.arx)G3.arx.visible=false;G3.arx=null;G3.afx=null;if(out){th._g=th._g||g3Scenery(th);if(!th._g.parent)sc.add(th._g);th._g.visible=true;G3.arx=th._g;G3.afx=th._g.userData.fx||null}}
function g3ArenaTick(now,dt){const want=UI.tab==='match'&&M.ar!=null?M.ar:0;if(G3.arena!==want){try{g3Arena(want)}catch(e){console.warn('arène',e);G3.arena=want}}
  const ux=G3.arx&&G3.arx.userData;if(ux&&ux.beams){ux.beams.forEach(m=>{const ph=m.userData.ph;m.rotation.set(Math.cos(now*.23+ph)*.32,0,Math.sin(now*.31+ph)*.38)});const ge=now-(G3.goalT||-99);ux.pyro.forEach((m,i)=>{const burst=ge<2.4?Math.max(0,1-ge/2.4):0;const h=1.6+Math.sin(now*11+i*2)*.4+burst*(20+Math.sin(now*25+i)*3);m.scale.set(1+burst*.8,h,1+burst*.8);m.material.opacity=.55+burst*.4})}
  const f=G3.afx;if(!f)return;const a=f.geometry.attributes.position,p=a.array;
  if(f.isLineSegments){const v=75*dt;for(let i=0;i<p.length;i+=6){p[i+1]-=v;p[i+4]-=v;if(p[i+1]<0){p[i+1]+=90;p[i+4]+=90}}}
  else for(let i=0,k=0;i<p.length;i+=3,k++){p[i+1]-=(3+k%5)*dt;p[i]+=Math.sin(now*.7+k)*dt*1.2;if(p[i+1]<0)p[i+1]+=90}
  a.needsUpdate=true}
function g3Attach(cv){const p=cv.parentNode;if(!p)return;if(G3.cv.parentNode!==p){p.insertBefore(G3.cv,cv.nextSibling);cv.style.visibility='hidden';let tg=p.querySelector('.tags');if(!tg){tg=document.createElement('div');tg.className='tags';p.insertBefore(tg,G3.cv.nextSibling)}G3.tags=tg;G3.tagEls=[];let rl=p.querySelector('.rpl');if(!rl){rl=document.createElement('div');rl.className='rpl';rl.textContent='REPLAY';p.appendChild(rl)}G3.rpl=rl;let fd=p.querySelector('.fade');if(!fd){fd=document.createElement('div');fd.className='fade';p.appendChild(fd)}G3.fade=fd;let cd=p.querySelector('.cdn');if(!cd){cd=document.createElement('div');cd.className='cdn';p.appendChild(cd)}G3.cd=cd}
  const w=p.clientWidth,h=p.clientHeight;if(w&&h&&(w!==G3.w||h!==G3.h)){G3.w=w;G3.h=h;G3.r.setSize(w,h,false);G3.comp.setSize(w,h);if(G3.fxaa){const pr=G3.r.getPixelRatio();G3.fxaa.material.uniforms.resolution.value.set(1/(w*pr),1/(h*pr))}G3.cam.aspect=w/h;G3.cam.updateProjectionMatrix()}}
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

