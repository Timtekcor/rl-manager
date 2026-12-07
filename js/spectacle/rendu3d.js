/* RL Manager · Match 3D (Three.js) : chargement, scène, voitures, effets, caméras.
   Partie « spectacle » : voir docs/ORGANISATION.md. Scripts classiques chargés dans l'ordre par index.html. */
/* ---------- 3D arena (Three.js) ---------- */
const G3={ok:false,loading:false,fail:false};window.G3=G3;
const A3={FX:51.2,FZ:41,RR:6,WH:20,CR:11,GW:8.9,GH:6.6,GD:8.8,BR:1.45,HS:40};
function loadLibs(){if(G3.loading||G3.ok||G3.fail)return;G3.loading=true;
  /* Three.js r128 embarqué dans lib/three/ (le jeu et le .exe marchent sans Internet, #264) ; les CDN restent en secours */
  const J='https://cdn.jsdelivr.net/npm/three@0.128.0/examples/js/',EX=['shaders/CopyShader.js','shaders/LuminosityHighPassShader.js','shaders/GammaCorrectionShader.js','shaders/FXAAShader.js','postprocessing/EffectComposer.js','postprocessing/RenderPass.js','postprocessing/ShaderPass.js','postprocessing/UnrealBloomPass.js','environments/RoomEnvironment.js'];
  const list=['lib/three/three.min.js',...EX.map(f=>'lib/three/examples/js/'+f)],cdn=['https://cdnjs.cloudflare.com/ajax/libs/three.js/r128/three.min.js',...EX.map(f=>J+f)];
  const fail=()=>{G3.loading=false;G3.fail=true;g3Refresh()};
  const next=i=>{if(i>=list.length){G3.loading=false;try{const t=document.createElement('canvas');if(!(t.getContext('webgl2')||t.getContext('webgl')))throw 0;g3Setup();G3.ok=true}catch(e){console.warn('3D indisponible',e);G3.fail=true}g3Refresh();return}
    if(i===0&&window.THREE){next(1);return}
    const s=document.createElement('script');s.src=list[i];s.onload=()=>next(i+1);s.onerror=()=>{if(list[i].startsWith('lib/')){list[i]=cdn[i];next(i)}else if(i===0&&!list[0].includes('jsdelivr')){list[0]='https://cdn.jsdelivr.net/npm/three@0.128.0/build/three.min.js';next(0)}else fail()};document.head.appendChild(s)};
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
  x.globalAlpha=.12;x.fillStyle='#fff';x.font=`700 ${H*.12}px "Chakra Petch","Chakra Petch RLM",sans-serif`;x.textAlign='center';x.textBaseline='middle';x.fillText('PL',W/2,H/2);x.globalAlpha=1;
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
const CARV=[{nom:'Aster',b:[[1.86,.3],[1.66,.42],[1.3,.55],[.9,.65],[.5,.72],[0,.78],[-.5,.82],[-1.0,.82],[-1.42,.76],[-1.68,.56]],yb:.23,w:.97,n:3.6,wf:x=>1-.07*Math.exp(-(x*x)/.25),
    c:[[.62,.74],[.28,.96],[-.22,1.08],[-.72,1.05],[-1.15,.9],[-1.42,.8]],cb:.7,cw:.6,roof:1,dark:(x,y,zn)=>y<.3||(x>1.5&&y<.44&&Math.abs(zn)<.72)||(x<-1.5&&y<.48)||(x>-.05&&x<.3&&y>.42&&y<.6&&Math.abs(zn)>.85),
    wing:{x:-1.42,y:1.08,s:1.86,c:.44,a:-.12,py:.24},lt:{x:1.55,y:.47,z:.5,ry:.42,rz:-.3,l:.32},tl:{x:-1.66,y:.64,z:.42,l:.42},rim:{d:'d5',c:0xc8cdd4}},
  {nom:'Bastion',b:[[1.78,.4],[1.68,.58],[1.4,.72],[.95,.8],[.45,.86],[-.15,.9],[-.75,.94],[-1.25,.93],[-1.58,.84],[-1.74,.62]],yb:.27,w:1.0,n:4.4,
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
function g3Attach(cv){const p=cv.parentNode;if(!p)return;if(G3.cv.parentNode!==p){p.insertBefore(G3.cv,cv.nextSibling);cv.style.visibility='hidden';let tg=p.querySelector('.tags');if(!tg){tg=document.createElement('div');tg.className='tags';p.insertBefore(tg,G3.cv.nextSibling)}G3.tags=tg;G3.tagEls=[];let rl=p.querySelector('.rpl');if(!rl){rl=document.createElement('div');rl.className='rpl';rl.textContent='REPLAY';p.appendChild(rl)}G3.rpl=rl;let fd=p.querySelector('.fade');if(!fd){fd=document.createElement('div');fd.className='fade';p.appendChild(fd)}G3.fade=fd;let cd=p.querySelector('.cdn');if(!cd){cd=document.createElement('div');cd.className='cdn';p.appendChild(cd)}G3.cd=cd}
  const w=p.clientWidth,h=p.clientHeight;if(w&&h&&(w!==G3.w||h!==G3.h)){G3.w=w;G3.h=h;G3.r.setSize(w,h,false);G3.comp.setSize(w,h);if(G3.fxaa){const pr=G3.r.getPixelRatio();G3.fxaa.material.uniforms.resolution.value.set(1/(w*pr),1/(h*pr))}G3.cam.aspect=w/h;G3.cam.updateProjectionMatrix()}}
