/* RL Manager · Rendu 2D du match (repli sans 3D) et état des voitures et du ballon (RD).
   Partie « spectacle » : voir docs/ORGANISATION.md. Scripts classiques chargés dans l'ordre par index.html. */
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
