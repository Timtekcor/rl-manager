/* RL Manager · Vue 2D du match : tableau tactique vu de dessus, à basculer avec la 3D pendant le match.
   Lit l'état déjà calculé pour la 3D (G3.cars, G3.ball, pads) ou, sans 3D, celui du moteur 2D (RD).
   Aucune règle du match ne change : c'est seulement une autre façon de regarder. */
const V2={pref:localStorage.getItem('rlm_vue')==='2d'?'2d':'3d',trail:[],ball:[],t:0};
/* la vue 2D ne s'applique qu'à l'écran du match (le menu garde sa démo 3D) */
function v2On(cv){return V2.pref==='2d'&&typeof UI!=='undefined'&&UI.tab==='match'&&!!(cv&&cv.closest&&cv.closest('.stage'))}
function v2Set(v){V2.pref=v==='2d'?'2d':'3d';try{localStorage.setItem('rlm_vue',V2.pref)}catch(e){}V2.trail=[];V2.ball=[];v2Sync();
  const c=$('#cv');if(c&&!(UI.tab==='match'&&M.stage==='live')&&!DEMO.raf)drawStatic()}
/* boutons et classes qui suivent le choix (bouton 3D/2D sur le terrain, réglages de caméra grisés en 2D) */
function v2Sync(){const st=document.querySelector('.stage');if(!st)return;const on=V2.pref==='2d';st.classList.toggle('is2d',on);
  let c2=st.querySelector('canvas.v2');if(!c2){c2=document.createElement('canvas');c2.className='v2';c2.setAttribute('aria-hidden','true');st.insertBefore(c2,st.querySelector('.bug'))}
  let tg=st.querySelector('.vtog');if(!tg){tg=document.createElement('div');tg.className='vtog';tg.setAttribute('role','group');tg.setAttribute('aria-label','Vue du match');tg.innerHTML=`<button data-a="mVue" data-v="3d" title="Vue 3D (touche V)">3D</button><button data-a="mVue" data-v="2d" title="Vue tactique 2D (touche V)">2D</button><i></i>`;st.appendChild(tg)}
  tg.querySelectorAll('button').forEach(b=>{const o=b.dataset.v===V2.pref;b.classList.toggle('on',o);b.setAttribute('aria-pressed',o)});tg.classList.toggle('r',on);
  document.querySelectorAll('.camseg').forEach(e=>e.classList.toggle('off',on))}
function v2Size(c2){const r=c2.getBoundingClientRect(),d=Math.min(2,window.devicePixelRatio||1),w=Math.max(10,Math.round(r.width*d)),h=Math.max(10,Math.round(r.height*d));if(c2.width!==w||c2.height!==h){c2.width=w;c2.height=h}return d}
/* état courant : positions en unités du terrain 3D (x : longueur, z : largeur) */
function v2State(){const {FX,FZ,BR,HS}=A3;const g3=G3.ok&&G3.cars&&G3.cars.length&&G3.ball;const cars=[];
  RD.cars.forEach((c,i)=>{if(g3){const g=G3.cars[i];if(!g)return;const q=g.quaternion,fx=1-2*(q.y*q.y+q.z*q.z),fz=2*(q.x*q.z-q.w*q.y);
      cars.push({i,x:g.position.x,z:g.position.z,h:g.position.y,a:Math.atan2(fz,fx),vis:g.visible,team:c.team,name:c.name,boost:c.boost??33,fire:g.flame&&g.flame.visible})}
    else cars.push({i,x:c.x*FX,z:c.y*FZ,h:0,a:Math.atan2(Math.sin(c.a)*FZ,Math.cos(c.a)*FX),vis:c.vis,team:c.team,name:c.name,boost:c.boost??33,fire:(c.s||0)>RD.spd*.5})});
  const ball=g3?{x:G3.ball.position.x,z:G3.ball.position.z,h:Math.max(0,G3.ball.position.y-BR),vis:G3.ball.visible!==false}:{x:RD.ball.x*FX,z:RD.ball.y*FZ,h:RD.ball.z*HS,vis:!RD.hideBall};
  return {cars,ball,lt:G3.lastTeam}}
function v2Rr(x,X,Y,w,h,r){x.beginPath();x.moveTo(X+r,Y);x.arcTo(X+w,Y,X+w,Y+h,r);x.arcTo(X+w,Y+h,X,Y+h,r);x.arcTo(X,Y+h,X,Y,r);x.arcTo(X,Y,X+w,Y,r);x.closePath()}
/* terrain dessiné une fois par taille, puis recopié à chaque image */
function v2Pitch(W,H,s,ox,oy,d){const k=W+'x'+H;if(V2.bg&&V2.bg._k===k)return V2.bg;const {FX,FZ,CR,GW,GD,RR}=A3;
  const c=cvs(W,H,x=>{const P=(wx,wz)=>[ox+wx*s,oy+wz*s];
    const bg=x.createRadialGradient(W/2,H/2,0,W/2,H/2,Math.hypot(W,H)*.6);bg.addColorStop(0,'#0d1626');bg.addColorStop(1,'#04070d');x.fillStyle=bg;x.fillRect(0,0,W,H);
    x.strokeStyle='rgba(120,160,220,.05)';x.lineWidth=1;const gs=8*s;for(let gx=ox%gs;gx<W;gx+=gs){x.beginPath();x.moveTo(gx,0);x.lineTo(gx,H);x.stroke()}for(let gy=oy%gs;gy<H;gy+=gs){x.beginPath();x.moveTo(0,gy);x.lineTo(W,gy);x.stroke()}
    // buts : alcôves derrière la ligne
    for(const sd of [-1,1]){const col=sd<0?'61,140,255':'255,146,51';const [gx0,gy0]=P(sd<0?-FX-GD:FX,-GW);const gw=GD*s,gh=GW*2*s;v2Rr(x,gx0,gy0,gw,gh,2.2*s);const gg=x.createLinearGradient(sd<0?gx0:gx0+gw,0,sd<0?gx0+gw:gx0,0);gg.addColorStop(0,`rgba(${col},.08)`);gg.addColorStop(1,`rgba(${col},.32)`);x.fillStyle=gg;x.fill();
      x.save();x.clip();x.strokeStyle=`rgba(${col},.22)`;x.lineWidth=Math.max(1,.6*d);for(let t=-gh;t<gw+gh;t+=1.6*s){x.beginPath();x.moveTo(gx0+t,gy0);x.lineTo(gx0+t-gh,gy0+gh);x.stroke()}x.restore();
      v2Rr(x,gx0,gy0,gw,gh,2.2*s);x.strokeStyle=`rgba(${col},.85)`;x.lineWidth=2*d;x.stroke()}
    // surface de jeu
    const [fx0,fy0]=P(-FX,-FZ);const fw=2*FX*s,fh=2*FZ*s;x.save();x.shadowColor='rgba(0,0,0,.6)';x.shadowBlur=30*d;v2Rr(x,fx0,fy0,fw,fh,CR*s);x.fillStyle='#0f2a22';x.fill();x.restore();
    x.save();v2Rr(x,fx0,fy0,fw,fh,CR*s);x.clip();
    const tg=x.createLinearGradient(0,fy0,0,fy0+fh);tg.addColorStop(0,'#12352b');tg.addColorStop(.5,'#164034');tg.addColorStop(1,'#11322a');x.fillStyle=tg;x.fillRect(fx0,fy0,fw,fh);
    for(let i=0;i<16;i++)if(i%2){x.fillStyle='rgba(255,255,255,.028)';x.fillRect(fx0+i*fw/16,fy0,fw/16,fh)}
    const hb=x.createLinearGradient(fx0,0,fx0+fw,0);hb.addColorStop(0,'rgba(61,140,255,.16)');hb.addColorStop(.5,'rgba(61,140,255,0)');hb.addColorStop(.5,'rgba(255,146,51,0)');hb.addColorStop(1,'rgba(255,146,51,.14)');x.fillStyle=hb;x.fillRect(fx0,fy0,fw,fh);
    const vg=x.createRadialGradient(W/2,H/2,fh*.3,W/2,H/2,fw*.62);vg.addColorStop(0,'rgba(0,0,0,0)');vg.addColorStop(1,'rgba(0,0,0,.35)');x.fillStyle=vg;x.fillRect(fx0,fy0,fw,fh);
    // lignes
    x.strokeStyle='rgba(255,255,255,.42)';x.lineWidth=1.6*d;x.beginPath();x.moveTo(W/2,fy0);x.lineTo(W/2,fy0+fh);x.stroke();
    x.beginPath();x.arc(ox,oy,FZ*.34*s,0,7);x.stroke();x.fillStyle='rgba(255,255,255,.6)';x.beginPath();x.arc(ox,oy,.8*s,0,7);x.fill();
    for(const sd of [-1,1]){x.strokeStyle=sd<0?'rgba(150,200,255,.5)':'rgba(255,195,140,.5)';const bx=sd<0?-FX:FX-14;const [rx,ry]=P(bx,-16);x.strokeRect(rx,ry,14*s,32*s);x.beginPath();x.arc(...P(sd*(FX-14),0),FZ*.18*s,sd<0?-Math.PI/2:Math.PI/2,sd<0?Math.PI/2:Math.PI*1.5);x.stroke()}
    x.restore();
    // bordure de l'arène
    v2Rr(x,fx0,fy0,fw,fh,CR*s);x.lineWidth=2.4*d;const bd=x.createLinearGradient(fx0,0,fx0+fw,0);bd.addColorStop(0,'#3d8cff');bd.addColorStop(.5,'#c9d6ea');bd.addColorStop(1,'#ff9233');x.strokeStyle=bd;x.stroke();
    // petits pads de boost
    x.fillStyle='rgba(255,200,90,.55)';for(let i=-3;i<=3;i++)for(const j of [-.6,-.25,.25,.6]){if(i===0&&Math.abs(j)<.3)continue;const [px,py]=P(i*FX*.27,j*FZ*.9);x.beginPath();x.arc(px,py,Math.max(1.4*d,.55*s),0,7);x.fill()}
    x.globalAlpha=.07;x.fillStyle='#fff';x.font=`700 ${Math.round(FZ*.32*s)}px 'Chakra Petch','Chakra Petch RLM',sans-serif`;x.textAlign='center';x.textBaseline='middle';x.fillText('PL',ox,oy+FZ*.02*s);x.globalAlpha=1});
  c._k=k;V2.bg=c;return c}
function v2Draw(cv){const st=cv.closest('.stage');let c2=st&&st.querySelector('canvas.v2');if(!c2){v2Sync();c2=st&&st.querySelector('canvas.v2');if(!c2)return}
  if(!st.classList.contains('is2d'))v2Sync();
  const d=v2Size(c2),x=c2.getContext('2d'),W=c2.width,H=c2.height;if(W<20)return;const {FX,FZ,GD,RR}=A3;
  const now=performance.now()/1000,dt=Math.min(.1,now-(V2.t||now));V2.t=now;
  // cadrage : tout le terrain, buts compris, avec de la place pour le score en haut et les jauges en bas
  const small=W/d<620,padT=(small?46:58)*d,padB=(small?14:46)*d,padX=(small?10:24)*d;const s=Math.min((W-2*padX)/(2*(FX+GD)),(H-padT-padB)/(2*FZ));const ox=W/2,oy=padT+(H-padT-padB)/2;const P=(wx,wz)=>[ox+wx*s,oy+wz*s];
  x.drawImage(v2Pitch(W,H,s,ox,oy,d),0,0);
  const S2=v2State(),live=UI.tab==='match'&&M.stage==='live';
  // grands pads : allumés, ou anneau de recharge quand ils ont été pris
  const big=[[-.86,-.82],[-.86,.82],[.86,-.82],[.86,.82],[0,-.92],[0,.92]];
  big.forEach(([bx,bz],j)=>{const [px,py]=P(bx*(FX-RR-2),bz*(FZ-RR-2));const r=Math.max(4*d,1.8*s);const left=live&&G3.padT&&G3.padT[j]>performance.now()/1000?(G3.padT[j]-performance.now()/1000)/(10/(3*(RD.spd||1))):0;
    if(left>0){x.strokeStyle='rgba(255,190,80,.25)';x.lineWidth=1.5*d;x.beginPath();x.arc(px,py,r,0,7);x.stroke();x.strokeStyle='rgba(255,190,80,.8)';x.beginPath();x.arc(px,py,r,-Math.PI/2,-Math.PI/2+(1-left)*Math.PI*2);x.stroke()}
    else{const gl=x.createRadialGradient(px,py,0,px,py,r*2.4);gl.addColorStop(0,'rgba(255,200,80,.55)');gl.addColorStop(1,'rgba(255,200,80,0)');x.fillStyle=gl;x.beginPath();x.arc(px,py,r*2.4,0,7);x.fill();x.fillStyle='#ffc552';x.beginPath();x.arc(px,py,r*.62,0,7);x.fill();x.strokeStyle='rgba(255,220,140,.9)';x.lineWidth=1.4*d;x.beginPath();x.arc(px,py,r,0,7);x.stroke()}});
  // traînées (1,2 s) des voitures et du ballon
  if(live){V2.trail.push({t:now,c:S2.cars.map(c=>c.vis?[c.x,c.z]:null)});if(S2.ball.vis)V2.ball.push({t:now,x:S2.ball.x,z:S2.ball.z,lt:S2.lt})}
  while(V2.trail.length&&V2.trail[0].t<now-1.2)V2.trail.shift();while(V2.ball.length&&V2.ball[0].t<now-1)V2.ball.shift();
  x.lineCap='round';x.lineJoin='round';
  S2.cars.forEach((c,k)=>{if(!c.vis||V2.trail.length<3)return;const col=c.team?'255,146,51':'61,140,255';for(let j=1;j<V2.trail.length;j++){const a=V2.trail[j-1].c[k],b=V2.trail[j].c[k];if(!a||!b||Math.hypot(b[0]-a[0],b[1]-a[1])>12)continue;const f=j/V2.trail.length;x.strokeStyle=`rgba(${col},${.5*f})`;x.lineWidth=Math.max(1.5*d,1.6*s*f);x.beginPath();x.moveTo(...P(a[0],a[1]));x.lineTo(...P(b[0],b[1]));x.stroke()}});
  for(let j=1;j<V2.ball.length;j++){const a=V2.ball[j-1],b=V2.ball[j];if(Math.hypot(b.x-a.x,b.z-a.z)>15)continue;const f=j/V2.ball.length,col=b.lt===0?'120,180,255':b.lt===1?'255,180,110':'255,255,255';x.strokeStyle=`rgba(${col},${.7*f})`;x.lineWidth=Math.max(1*d,.9*s*f);x.beginPath();x.moveTo(...P(a.x,a.z));x.lineTo(...P(b.x,b.z));x.stroke()}
  // voitures : jeton aux couleurs de l'équipe, flèche de direction, jauge de boost en anneau
  const R=Math.max(7*d,2.4*s),camI=live&&M.cam!==undefined&&M.cam!=='auto'&&M.cam!=='tv'?+M.cam:-1;
  const order=S2.cars.filter(c=>c.vis).sort((a,b)=>a.h-b.h);
  for(const c of order){const [px,py]=P(c.x,c.z),col=TC[c.team],ca=Math.cos(c.a),sa=Math.sin(c.a),lift=Math.min(1,c.h/12);
    x.fillStyle=`rgba(0,0,0,${.45-lift*.25})`;x.beginPath();x.ellipse(px+R*.18+lift*R*.5,py+R*.3+lift*R*.7,R*1.05,R*.9,0,0,7);x.fill();
    if(c.fire){const fl=x.createLinearGradient(px,py,px-ca*R*3.4,py-sa*R*3.4);fl.addColorStop(0,col[2]);fl.addColorStop(.35,'rgba(255,214,120,.75)');fl.addColorStop(1,'rgba(255,140,40,0)');x.strokeStyle=fl;x.lineWidth=R*.9;x.beginPath();x.moveTo(px-ca*R*.6,py-sa*R*.6);x.lineTo(px-ca*R*(2.8+Math.random()*.6),py-sa*R*(2.8+Math.random()*.6));x.stroke()}
    const rr=R*(1+lift*.25);
    x.fillStyle=col[0];x.beginPath();x.moveTo(px+ca*rr*1.75,py+sa*rr*1.75);x.lineTo(px+ca*rr*.55-sa*rr*.78,py+sa*rr*.55+ca*rr*.78);x.lineTo(px+ca*rr*.55+sa*rr*.78,py+sa*rr*.55-ca*rr*.78);x.closePath();x.fill();
    const gr=x.createRadialGradient(px-rr*.3,py-rr*.35,rr*.1,px,py,rr);gr.addColorStop(0,col[2]);gr.addColorStop(.55,col[0]);gr.addColorStop(1,col[1]);x.fillStyle=gr;x.beginPath();x.arc(px,py,rr,0,7);x.fill();
    x.strokeStyle='rgba(255,255,255,.9)';x.lineWidth=1.4*d;x.stroke();
    x.strokeStyle='rgba(0,0,0,.45)';x.lineWidth=2.6*d;x.beginPath();x.arc(px,py,rr+3*d,0,7);x.stroke();
    const bo=Math.max(0,Math.min(100,c.boost))/100;if(bo>0){x.strokeStyle=bo>.3?'#ffcf5a':'#ff6b4a';x.lineWidth=2.2*d;x.beginPath();x.arc(px,py,rr+3*d,-Math.PI/2,-Math.PI/2+bo*Math.PI*2);x.stroke()}
    if(c.i===camI){x.setLineDash([3*d,3*d]);x.strokeStyle='#fff';x.lineWidth=1.2*d;x.beginPath();x.arc(px,py,rr+7*d,now*2,now*2+7);x.stroke();x.setLineDash([])}
    const ini=String(c.name||'?').replace(/[^\p{L}\p{N}]/gu,'').slice(0,1).toUpperCase()||'?';x.fillStyle='#fff';x.font=`700 ${Math.round(rr*1.05)}px 'Chakra Petch','Chakra Petch RLM',sans-serif`;x.textAlign='center';x.textBaseline='middle';x.fillText(ini,px,py+rr*.06);
    if(!small){x.font=`600 ${Math.round(Math.max(10*d,R*.9))}px Barlow,'Barlow RLM',sans-serif`;const nm=String(c.name||'');const tw=x.measureText(nm).width,ph=Math.max(14*d,R*1.25),pw=tw+ph*.8,ty=py+rr+7*d;x.fillStyle='rgba(5,9,16,.82)';v2Rr(x,px-pw/2,ty,pw,ph,ph*.3);x.fill();x.fillStyle=col[0];x.fillRect(px-pw/2,ty,ph*.16,ph);x.fillStyle='#e9eef6';x.fillText(nm,px+ph*.06,ty+ph/2+.5*d)}}
  // ballon : ombre au sol, puis le ballon grossi selon sa hauteur, halo à la couleur du dernier touché
  const b=S2.ball;if(b.vis){const [px,py]=P(b.x,b.z),hb=Math.min(1,b.h/30),br=Math.max(4.5*d,1.45*s)*(1+hb*.7),ltc=S2.lt===0?'61,140,255':S2.lt===1?'255,146,51':'255,255,255';
    x.fillStyle=`rgba(0,0,0,${.5-hb*.3})`;x.beginPath();x.arc(px,py,Math.max(3.5*d,1.45*s),0,7);x.fill();
    if(b.h>2){x.strokeStyle='rgba(255,255,255,.35)';x.lineWidth=1*d;x.setLineDash([2*d,2*d]);x.beginPath();x.arc(px,py,Math.max(3.5*d,1.45*s)+2*d,0,7);x.stroke();x.setLineDash([])}
    const by=py-hb*R*1.2;const gl=x.createRadialGradient(px,by,0,px,by,br*3);gl.addColorStop(0,`rgba(${ltc},.55)`);gl.addColorStop(1,`rgba(${ltc},0)`);x.fillStyle=gl;x.beginPath();x.arc(px,by,br*3,0,7);x.fill();
    const bg=x.createRadialGradient(px-br*.35,by-br*.4,br*.1,px,by,br);bg.addColorStop(0,'#ffffff');bg.addColorStop(1,'#b9c2cf');x.fillStyle=bg;x.beginPath();x.arc(px,by,br,0,7);x.fill();x.strokeStyle=`rgb(${ltc})`;x.lineWidth=1.6*d;x.stroke();
    if(b.h>6&&!small){x.font=`600 ${Math.round(10*d)}px Barlow,'Barlow RLM',sans-serif`;x.fillStyle='rgba(233,238,246,.8)';x.textAlign='left';x.textBaseline='middle';x.fillText(`↑ ${Math.round(b.h/4)} m`,px+br+5*d,by)}}
  // but : la cage qui vient d'encaisser s'illumine
  const ge=G3.goalT!==undefined&&G3.goalSide!==undefined?now-G3.goalT:9;if(ge<2.5){const sd=G3.goalSide===0?1:-1,col=G3.goalSide===0?'61,140,255':'255,146,51',a=(1-ge/2.5)*(.6+.4*Math.sin(ge*18));const [gx,gy]=P(sd>0?FX:-FX-GD,-A3.GW);x.fillStyle=`rgba(${col},${a*.55})`;v2Rr(x,gx,gy,GD*s,A3.GW*2*s,2.2*s);x.fill();
    const [cx,cy]=P(sd*FX,0);const rr2=(4+ge*30)*s;x.strokeStyle=`rgba(${col},${Math.max(0,.7-ge*.3)})`;x.lineWidth=3*d;x.beginPath();x.arc(cx,cy,rr2,0,7);x.stroke()}
  if(RD.flash>0){x.fillStyle=`rgba(255,255,255,${RD.flash*.25})`;x.fillRect(0,0,W,H)}
  // repère « vue tactique » en haut à gauche (caché pendant un replay et sur téléphone, où le bouton 3D/2D prend sa place)
  if(small||(G3.rpl&&G3.rpl.style.opacity==='1'))return;
  x.font=`700 ${Math.round((small?9:11)*d)}px 'Chakra Petch','Chakra Petch RLM',sans-serif`;x.textAlign='left';x.textBaseline='middle';const lb='VUE TACTIQUE',lw=x.measureText(lb).width,lh=(small?18:22)*d,lx=10*d,ly=10*d;x.fillStyle='rgba(5,9,16,.72)';v2Rr(x,lx,ly,lw+lh*1.3,lh,lh*.3);x.fill();x.fillStyle=live?'#3dff8a':'#8a96a8';x.beginPath();x.arc(lx+lh*.42,ly+lh/2,lh*.14,0,7);x.fill();x.fillStyle='#dfe7f3';x.fillText(lb,lx+lh*.75,ly+lh/2+.5*d)}
/* touche V pendant le match */
document.addEventListener('keydown',e=>{if((e.key==='v'||e.key==='V')&&!e.ctrlKey&&!e.metaKey&&!e.altKey&&UI.tab==='match'&&!$('#modal').innerHTML&&!/INPUT|TEXTAREA|SELECT/.test((e.target&&e.target.tagName)||'')&&document.querySelector('.stage')){v2Set(V2.pref==='2d'?'3d':'2d')}});
