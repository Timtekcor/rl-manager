/* RL Manager · Sons, extraits audio et commentaire.
   Scripts classiques chargés dans l'ordre par index.html (pas de modules : le jeu s'ouvre aussi en double-cliquant index.html). */
/* ---------- sound: procedural stadium audio + French synthetic commentary ---------- */
const SND={ctx:null,vol:(()=>{try{const v=parseFloat(localStorage.getItem('rlm_vol'));return isNaN(v)?1:v}catch(e){return 1}})(),on:(()=>{try{return localStorage.getItem('rlm_snd')!=='0'}catch(e){return true}})(),voice:(()=>{try{return localStorage.getItem('rlm_voice')!=='0'}catch(e){return true}})(),
  init(){if(this.ctx){if(this.ctx.state==='suspended')this.ctx.resume();return}const AC=window.AudioContext||window.webkitAudioContext;if(!AC)return;try{this.ctx=new AC()}catch(e){return}const c=this.ctx;
    this.master=c.createGain();this.master.gain.value=this.on?.9*this.vol:0;this.master.connect(c.destination);
    const len=c.sampleRate*3,buf=c.createBuffer(1,len,c.sampleRate),d=buf.getChannelData(0);let b0=0,b1=0,b2=0;for(let i=0;i<len;i++){const w=Math.random()*2-1;b0=.99765*b0+w*.099;b1=.963*b1+w*.2965;b2=.57*b2+w*1.0526;d[i]=(b0+b1+b2+w*.18)*.2}this.noise=buf;
    // crowd bed
    const src=c.createBufferSource();src.buffer=buf;src.loop=true;const bp=c.createBiquadFilter();bp.type='bandpass';bp.frequency.value=700;bp.Q.value=.6;this.crowd=c.createGain();this.crowd.gain.value=0;src.connect(bp);bp.connect(this.crowd);this.crowd.connect(this.master);src.start();
    const src2=c.createBufferSource();src2.buffer=buf;src2.loop=true;src2.playbackRate.value=.7;const bp2=c.createBiquadFilter();bp2.type='bandpass';bp2.frequency.value=1500;bp2.Q.value=1.2;this.roar=c.createGain();this.roar.gain.value=0;src2.connect(bp2);bp2.connect(this.roar);this.roar.connect(this.master);src2.start();
    // engines
    this.eng=c.createOscillator();this.eng.type='sawtooth';this.eng.frequency.value=70;const lp=c.createBiquadFilter();lp.type='lowpass';lp.frequency.value=380;this.engG=c.createGain();this.engG.gain.value=0;this.eng.connect(lp);lp.connect(this.engG);this.engG.connect(this.master);this.eng.start();
    const bs=c.createBufferSource();bs.buffer=buf;bs.loop=true;const hp=c.createBiquadFilter();hp.type='bandpass';hp.frequency.value=2600;hp.Q.value=.8;this.bst=c.createGain();this.bst.gain.value=0;bs.connect(hp);hp.connect(this.bst);this.bst.connect(this.master);bs.start()},
  t(){return this.ctx?this.ctx.currentTime:0},ok(){return this.ctx&&this.on},
  set(on){this.on=on;try{localStorage.setItem('rlm_snd',on?'1':'0')}catch(e){}if(this.master)this.master.gain.setTargetAtTime(on?.9*this.vol:0,this.t(),.05);if(!on){CLIPS.stop();VOX.stop()}},
  setVol(v){this.vol=v;try{localStorage.setItem('rlm_vol',String(v))}catch(e){}if(VOX.cur)VOX.cur.volume=Math.max(0,Math.min(1,v));if(this.master)this.master.gain.setTargetAtTime(this.on?.9*v:0,this.t(),.05)},
  setVoice(on){this.voice=on;try{localStorage.setItem('rlm_voice',on?'1':'0')}catch(e){}if(!on){CLIPS.stop();VOX.stop()}},
  frame(live,boosting,speed,danger){if(!this.ctx)return;const t=this.t(),dk=CLIPS.src||VOX.cur?.45:1;this.crowd.gain.setTargetAtTime(live?(.05+danger*.09)*dk:0,t,.4);this.engG.gain.setTargetAtTime(live?.012+Math.min(.03,speed*.0004):0,t,.2);this.eng.frequency.setTargetAtTime(55+Math.min(90,speed*.9),t,.2);this.bst.gain.setTargetAtTime(live?Math.min(.06,boosting*.012):0,t,.1)},
  swell(a,dur){if(!this.ctx)return;const t=this.t(),g=this.roar.gain;g.cancelScheduledValues(t);g.setValueAtTime(g.value,t);g.linearRampToValueAtTime(a,t+.25);g.exponentialRampToValueAtTime(.001,t+dur)},
  burst(freq,q,dur,vol,type){if(!this.ok())return;const c=this.ctx,t=this.t();const s=c.createBufferSource();s.buffer=this.noise;const f=c.createBiquadFilter();f.type=type||'lowpass';f.frequency.value=freq;f.Q.value=q;const g=c.createGain();g.gain.setValueAtTime(vol,t);g.gain.exponentialRampToValueAtTime(.001,t+dur);s.connect(f);f.connect(g);g.connect(this.master);s.start(t,Math.random()*2);s.stop(t+dur+.05)},
  tone(f0,f1,dur,vol,type){if(!this.ok())return;const c=this.ctx,t=this.t();const o=c.createOscillator();o.type=type||'sine';o.frequency.setValueAtTime(f0,t);o.frequency.exponentialRampToValueAtTime(Math.max(20,f1),t+dur);const g=c.createGain();g.gain.setValueAtTime(vol,t);g.gain.exponentialRampToValueAtTime(.001,t+dur);o.connect(g);g.connect(this.master);o.start(t);o.stop(t+dur+.05)},
  hit(v){this.tone(140,45,.18,.35*v);this.burst(2400,.7,.06,.25*v,'bandpass')},
  boom(v){this.tone(90,30,.7,.5*v);this.burst(500,.5,.9,.6*v)},
  pop(){this.burst(3000,.6,.25,.18,'bandpass');this.tone(500+Math.random()*400,200,.15,.05,'triangle')},
  beep(go){this.tone(go?990:660,go?990:660,go?.45:.18,.12,'square')},
  chime(){this.tone(1400,1800,.12,.04,'triangle')},
  goal(){this.boom(1);setTimeout(()=>this.boom(.6),120);this.swell(.42,5)},
  whoosh(){this.burst(1200,.4,.5,.15,'bandpass')},
  /* commentary: Tim's own audio clips when he added some for this moment, otherwise the recorded neural voice lines (VOX) */
  say(ev){if(!this.on||!this.voice)return;if(!CLIPS.event(ev))VOX.event(ev)},
  end(g){if(!this.on||!this.voice)return;if(CLIPS.has('end'))CLIPS.play('end',4);else VOX.end(g)}};
document.addEventListener('pointerdown',()=>SND.init(),{capture:true});

/* ---------- commentary clips: audio files Tim adds himself, kept in IndexedDB on his device ---------- */
const CLIPCAT=[['kick','Coup d’envoi','premier engagement et engagement de prolongation'],['goal','But','but classique'],['wow','But spectaculaire','aérien, air dribble, plafond, flick, double touche, frappe lointaine'],['clutch','But décisif','but au buzzer ou en prolongation'],['save','Gros arrêt','arrêt décisif'],['demo','Démolition','voiture explosée'],['end','Fin de match','coup de sifflet final']];
const CLIPS={db:null,meta:{},all:[],dec:{},src:null,prio:0,last:{},
  open(){if(this.db)return Promise.resolve(this.db);return new Promise((res,rej)=>{if(!window.indexedDB)return rej('no idb');const r=indexedDB.open('rlm_clips',1);r.onupgradeneeded=()=>r.result.createObjectStore('c',{keyPath:'id',autoIncrement:true});r.onsuccess=()=>{this.db=r.result;res(this.db)};r.onerror=()=>rej(r.error)})},
  async load(){try{const db=await this.open();this.all=await new Promise(res=>{const q=db.transaction('c').objectStore('c').getAll();q.onsuccess=()=>res(q.result||[]);q.onerror=()=>res([])})}catch(e){this.all=[]}this.meta={};for(const x of this.all)(this.meta[x.cat]=this.meta[x.cat]||[]).push({id:x.id,name:x.name});return this.meta},
  async add(cat,files){const db=await this.open();for(const f of files){const buf=await f.arrayBuffer();await new Promise(res=>{const t=db.transaction('c','readwrite');t.objectStore('c').add({cat,name:f.name,buf});t.oncomplete=res;t.onerror=res})}return this.load()},
  async del(id){const db=await this.open();await new Promise(res=>{const t=db.transaction('c','readwrite');t.objectStore('c').delete(id);t.oncomplete=res;t.onerror=res});delete this.dec[id];return this.load()},
  count(){return this.all.length},
  stop(){if(this.src){try{this.src.stop()}catch(e){}this.src=null;this.prio=0}},
  async play(cat,prio,fb){let L=cat[0]==='#'?this.all.filter(x=>x.id===+cat.slice(1)).map(x=>({id:x.id,name:x.name})):this.meta[cat]||[];for(const f of fb||[]){if(L.length)break;L=this.meta[f]||[]}if(!L.length||!SND.ctx||!SND.on||!SND.voice)return false;
    if(this.src&&prio<=this.prio)return false;
    let c=L[Math.floor(Math.random()*L.length)];if(L.length>1&&c.id===this.last[cat])c=L.find(x=>x.id!==c.id);this.last[cat]=c.id;
    try{let buf=this.dec[c.id];if(!buf){const raw=this.all.find(x=>x.id===c.id);if(!raw)return false;buf=await SND.ctx.decodeAudioData(raw.buf.slice(0));this.dec[c.id]=buf}
      this.stop();const s=SND.ctx.createBufferSource();s.buffer=buf;const g=SND.ctx.createGain();g.gain.value=1.1;s.connect(g);g.connect(SND.master);s.onended=()=>{if(this.src===s){this.src=null;this.prio=0}};s.start();this.src=s;this.prio=prio;return true}catch(e){return false}},
  has(...cats){return cats.some(c=>(this.meta[c]||[]).length)},
  /* returns true when Tim has clips for this moment (they replace the synthetic voice) */
  event(ev){const sp=(typeof RD!=='undefined'&&RD.spd)||1;
    if(ev.kind==='goal'){const clutch=ev.buzzer||ev.wasOT,wow=['airdribble','ceiling','double','flick','long','aerial'].includes(ev.sub);
      if(!this.has('goal','wow','clutch'))return false;
      if(clutch)this.play('clutch',3,['wow','goal']);else if(wow)this.play('wow',2,['goal']);else this.play('goal',2,['wow']);return true}
    const cat=ev.kind==='save'?'save':ev.kind==='demo'?'demo':ev.kind==='kick'?'kick':null;
    if(!cat||!this.has(cat))return false;
    if(sp>=4)return true;
    if(cat==='save'&&(ev.sub==='bigsave'||Math.random()<.3))this.play('save',1);
    else if(cat==='demo')this.play('demo',1);
    else if(cat==='kick'&&(ev.ot||(ev.tEnd||0)<8))this.play('kick',1);return true}};
/* ---------- voix des commentateurs : répliques enregistrées à l'avance avec des voix neuronales libres (js/voix/, sources dans js/voix/CREDITS.md).
   Commentateur et consultant = deux voix d'homme du modèle neuronal Kokoro (mélanges de voix, voir CREDITS.md). Les répliques ne citent pas de noms : les noms restent dans le commentaire écrit.
   Lecture par <audio> (marche aussi en double-cliquant index.html), volume du jeu, coupée avec le son ou les commentateurs. */
const VOX={N:{"kick":5,"goal":8,"wow":6,"clutch":3,"egal":3,"save":6,"miss":3,"demo":4,"ctr":3,"danger":4,"min1":2,"s30":2,"ot":2,"end":3,"ana":6},ok:typeof Audio!=='undefined'&&!(typeof navigator!=='undefined'&&navigator.webdriver)&&!/[?&]muet\b/.test(location.search),
  q:[],cur:null,prio:0,lastEnd:0,last:{},
  muted(){return !this.ok||!SND.on||!SND.voice||SND.vol<=0||(typeof CLIPS!=='undefined'&&CLIPS.src)||(typeof window!=='undefined'&&window.RLM_MUTE)},
  file(c){const n=this.N[c]||0;if(!n)return null;let k=1+Math.floor(Math.random()*n);if(n>1&&k===this.last[c])k=k%n+1;this.last[c]=k;return `js/voix/${c}-${k}.mp3`},
  stop(){const a=this.cur;this.cur=null;this.q=[];this.prio=0;if(a){try{a.pause()}catch(e){}}},
  play(cats,prio){if(this.muted())return;if(this.cur&&prio<=this.prio)return;this.stop();this.prio=prio;this.q=cats.slice();this.next()},
  next(){const c=this.q.shift(),f=c&&this.file(c);if(!f){this.cur=null;this.prio=0;this.lastEnd=performance.now();if(c&&this.q.length)this.next();return}
    const a=new Audio(f);a.volume=Math.max(0,Math.min(1,SND.vol));this.cur=a;const go=()=>{if(this.cur===a)this.next()};a.onended=go;a.onerror=go;const p=a.play();if(p&&p.catch)p.catch(go)},
  /* ne parle pas sans arrêt : les buts coupent tout, le reste seulement quand la voix est libre et après un petit silence */
  event(ev){if(this.muted())return;const sp=(typeof RD!=='undefined'&&RD.spd)||1,sub=ev.sub||'',C=(ev.cast||[]).filter(l=>!l.c).map(l=>l.txt).join(' ');
    if(ev.kind==='goal'){const sc=ev.sc||[0,0],clutch=ev.buzzer||ev.wasOT,wow=['airdribble','ceiling','double','flick','long','aerial'].includes(sub);
      const L=[clutch?'clutch':wow?'wow':'goal'];if(sp<4&&!clutch&&sc[0]===sc[1])L.push('egal');if(sp<2&&Math.random()<.6)L.push('ana');this.play(L,3);return}
    if(sp>=4)return;
    let c=null,pr=0;
    if(/Égalité au buzzer/.test(C)||(ev.kind==='kick'&&ev.ot)){c='ot';pr=2}
    else if(/Plus qu’une minute/.test(C)){c='min1';pr=2}
    else if(/30 secondes/.test(C)){c='s30';pr=2}
    else if(ev.kind==='save'&&(sub==='bigsave'||sub==='airsave')){c='save';pr=2}
    else if(ev.kind==='save'){c=sub==='miss'?'miss':'save';pr=1}
    else if(ev.kind==='demo'){c='demo';pr=1}
    else if(ev.kind==='kick'&&(ev.tEnd||0)<8){c='kick';pr=1}
    else if(ev.ctr){c='ctr';pr=1}
    else if(ev.z===2){c='danger';pr=1}
    if(!c||(sp>=2&&pr<2))return;
    if(this.cur&&pr<=this.prio)return;
    if(!this.cur&&pr<2&&performance.now()-this.lastEnd<4000/sp)return;
    this.play([c],pr)},
  end(g){if(!g)return;this.play(['end'],4)}};
CLIPS.load();
/* visages : réglages (S.look) + images importées (IndexedDB, jamais publiées) */
const FIMG={};
const FACES={db:null,
  open(){if(this.db)return Promise.resolve(this.db);return new Promise((res,rej)=>{if(!window.indexedDB)return rej('no idb');const r=indexedDB.open('rlm_faces',1);r.onupgradeneeded=()=>r.result.createObjectStore('f',{keyPath:'id'});r.onsuccess=()=>{this.db=r.result;res(this.db)};r.onerror=()=>rej(r.error)})},
  async load(){try{const db=await this.open();const all=await new Promise((res,rej)=>{const q=db.transaction('f').objectStore('f').getAll();q.onsuccess=()=>res(q.result);q.onerror=()=>rej(q.error)});for(const x of all)FIMG[x.id]=x.img;if(all.length&&S&&S.user)render()}catch(e){}},
  async put(id,img){const db=await this.open();await new Promise((res,rej)=>{const t=db.transaction('f','readwrite');t.objectStore('f').put({id,img});t.oncomplete=res;t.onerror=()=>rej(t.error)});FIMG[id]=img},
  async del(id){const db=await this.open();await new Promise((res,rej)=>{const t=db.transaction('f','readwrite');t.objectStore('f').delete(id);t.oncomplete=res;t.onerror=()=>rej(t.error)});delete FIMG[id]}};
/* effet caricature : grossit le centre du visage (loupe), aplats de couleurs et contour encré */
function toonify(c){const W=256,x=c.getContext('2d'),src=x.getImageData(0,0,W,W),a=src.data,out=x.createImageData(W,W),o=out.data;
  const cx=W/2,cy=W*.4,R=W*.42,str=.6;
  for(let y=0;y<W;y++)for(let X=0;X<W;X++){const dx=X-cx,dy=y-cy,d=Math.hypot(dx,dy),r=d/R;let sx=X,sy=y;if(r<1&&d>0){const rs=r*(1-str)+Math.pow(r,1.7)*str;sx=cx+dx/d*rs*R;sy=cy+dy/d*rs*R}
    const ix=Math.min(W-1,Math.max(0,Math.round(sx))),iy=Math.min(W-1,Math.max(0,Math.round(sy))),si=(iy*W+ix)*4,di=(y*W+X)*4;o[di]=a[si];o[di+1]=a[si+1];o[di+2]=a[si+2];o[di+3]=255}
  const L=new Float32Array(W*W);for(let i=0;i<W*W;i++)L[i]=o[i*4]*.3+o[i*4+1]*.59+o[i*4+2]*.11;
  const q=v=>Math.round(v/42)*42;
  for(let y=1;y<W-1;y++)for(let X=1;X<W-1;X++){const i=y*W+X;const gx=L[i+1]-L[i-1]+.5*(L[i-W+1]-L[i-W-1]+L[i+W+1]-L[i+W-1]),gy=L[i+W]-L[i-W]+.5*(L[i+W-1]-L[i-W-1]+L[i+W+1]-L[i-W+1]);const e=Math.hypot(gx,gy);const k=e>70?.25:e>45?.6:1;const di=i*4;
    let r=o[di],g=o[di+1],b=o[di+2];const m=(r+g+b)/3;r=m+(r-m)*1.3;g=m+(g-m)*1.3;b=m+(b-m)*1.3;o[di]=clamp(q(r),0,255)*k;o[di+1]=clamp(q(g),0,255)*k;o[di+2]=clamp(q(b),0,255)*k}
  x.putImageData(out,0,0);return c}
function shrinkImg(file,toon){return new Promise((res,rej)=>{const fr=new FileReader();fr.onload=()=>{const im=new Image();im.onload=()=>{const c=document.createElement('canvas');c.width=c.height=256;const k=Math.min(im.width,im.height);c.getContext('2d').drawImage(im,(im.width-k)/2,Math.max(0,(im.height-k)*.2),k,k,0,0,256,256);if(toon)toonify(c);res(c.toDataURL('image/jpeg',.86))};im.onerror=rej;im.src=fr.result};fr.onerror=rej;fr.readAsDataURL(file)})}
const normN=t=>String(t).toLowerCase().normalize('NFD').replace(/[̀-ͯ]/g,'').replace(/\.[a-z0-9]+$/,'').replace(/[^a-z0-9]/g,'');
async function bulkFaces(files){const idx={};for(const p of Object.values(S.players))idx[normN(p.name)]=p.id;for(const x of Object.values(S.staff))idx[normN(x.name)]=idx[normN(x.name)]||x.id;for(const p of Object.values(S.players)){const n=PHOTO[normN(p.name)];if(n)idx[String(n)]=p.id}
  let ok=0;const miss=[];for(const f of files){const id=idx[normN(f.name)];if(!id){miss.push(f.name);continue}try{await FACES.put(id,await shrinkImg(f,UI.toon===true));ok++}catch(_){miss.push(f.name)}}
  UI.bulk={ok,miss};render();toast(`${ok} photo${ok>1?'s':''} associée${ok>1?'s':''}${miss.length?`, ${miss.length} sans correspondance`:''}.`)}
const FOPT={sk:['Teint',['Très clair','Clair','Mat','Hâlé','Foncé','Très foncé']],hc:['Couleur des cheveux',['Noir','Brun foncé','Châtain','Brun clair','Blond','Blanc','Roux','Bleu','Noir 2']],st:['Coiffure',['Courte','Rasée','Bouclée','Longue','Crête','Casquette','Mèche']],beard:['Barbe',['Non','Oui']],hs:['Casque audio',['Non','Oui']],gl:['Lunettes',['Aucune','Rondes','Carrées']],ey:['Yeux',['Grands','Plissés','Rieurs']],mo:['Bouche',['Sourire','Neutre','En coin']],nz:['Nez',['Fin','Rond','Fort']]};
function whoOf(id){const p=S.players[id];if(p)return {name:p.name,col:p.team?team(p.team).col:null};const s=S.staff[id];return s?{name:s.name,col:s.team?team(s.team).col:null}:null}
function faceModal(id){const w=whoOf(id);if(!w)return;const L=(S.look&&S.look[id])||{};
  modal(`<div class="mhead" style="--mc:${w.col?w.col[0]:'#3b4659'}">${face(id,w.col,120,true)}<div style="flex:1"><div class="ctag">Visage</div><h2>${esc(w.name)}</h2><div class="small" style="opacity:.85">Style caricature dessiné, ou ton image importée.</div></div><button class="btn g s" data-a="close" style="position:absolute;top:14px;right:14px">Fermer</button></div>
  <div class="mbody"><div class="grid g3">${Object.entries(FOPT).map(([k,[lab,opts]])=>`<label class="f">${lab}<select data-fc="${k}" data-id="${id}"><option value="">Automatique</option>${opts.map((o,i)=>`<option value="${i}" ${L[k]===i?'selected':''}>${o}</option>`).join('')}</select></label>`).join('')}</div>
  <div class="card" style="margin-top:16px"><div class="ch">${ic('eye',18)}<h3>Image personnalisée</h3></div><p class="small mute">Ajoute une photo du joueur ou du membre du staff. Avec « Effet caricature », le visage est grossi et redessiné en aplats avec un contour. L’image reste uniquement dans ce navigateur : elle n’est jamais publiée avec le jeu.</p>
  <div class="row"><label class="btn" style="cursor:pointer">Importer une photo<input type="file" accept="image/*" data-fimg="${id}" style="display:none"></label><label class="row small" style="gap:6px;cursor:pointer"><input type="checkbox" data-toon ${UI.toon===true?'checked':''}> Effet caricature</label>${FIMG[id]?`<button class="btn g" data-a="faceImgDel" data-id="${id}">Retirer l’image</button>`:''}<span class="sp"></span><button class="btn g" data-a="faceReset" data-id="${id}">Tout remettre en automatique</button></div></div>
  ${S.players[id]?`<div class="row" style="margin-top:14px"><button class="btn g" data-a="player" data-id="${id}">← Retour à la fiche</button></div>`:''}</div>`)}
document.addEventListener('change',async e=>{const t=e.target;if(t.dataset&&t.dataset.fictif!=null&&S&&!S.user){try{localStorage.setItem('rlm_fictif',t.checked?'1':'0')}catch(_){}const m=$('#sman'),n=$('#sname');if(m)UI.setup.man=m.value;if(n)UI.setup.name=n.value;UI.setup.tid=null;S=null;render();return}if(t.dataset&&t.dataset.toon!=null){UI.toon=t.checked;return}if(t.dataset&&t.dataset.visages!=null){try{localStorage.setItem('rlm_visages',t.checked?'1':'0')}catch(_){}render();return}if(t.dataset&&t.dataset.loadfile!=null&&t.files&&t.files[0]){const f=t.files[0];t.value='';chargerPartie(await f.text());return}if(t.dataset&&t.dataset.bulk!=null&&t.files&&t.files.length){await bulkFaces([...t.files]);return}if(t.dataset&&t.dataset.fc){const id=t.dataset.id;S.look=S.look||{};const L=S.look[id]=S.look[id]||{};if(t.value==='')delete L[t.dataset.fc];else L[t.dataset.fc]=+t.value;save();render();faceModal(id);return}
  if(t.dataset&&t.dataset.fimg&&t.files&&t.files[0]){const id=t.dataset.fimg;try{await FACES.put(id,await shrinkImg(t.files[0],UI.toon===true));toast('Image enregistrée dans ce navigateur.')}catch(_){toast('Image illisible.')}render();faceModal(id)}});
FACES.load();

function clipsView(){const m=CLIPS.meta;modal(`<div style="padding:20px 22px;position:relative"><button class="btn g s" data-a="close" style="position:absolute;top:14px;right:14px">Fermer</button>
<h2 style="margin:0 0 6px">Mes extraits de commentateurs</h2><p class="small mute" style="margin:0 0 14px;max-width:640px">Ajoute tes propres fichiers audio (mp3, wav, m4a, ogg) pour chaque moment du match. Ils restent dans ton navigateur, sur cet appareil, et ne sont envoyés nulle part. Quand il y a plusieurs extraits, le jeu en tire un au hasard. Les extraits courts, de 2 à 6 secondes, rendent le mieux.</p>
${CLIPCAT.map(([k,l,d])=>`<div style="border-top:1px solid var(--line);padding:10px 0;display:flex;gap:12px;flex-wrap:wrap;align-items:center"><div style="min-width:220px;flex:1"><b>${l}</b> <span class="tiny mute">${(m[k]||[]).length} extrait(s)</span><div class="tiny mute">${d}</div>
<div style="margin-top:4px">${(m[k]||[]).map(x=>`<span class="tag" style="display:inline-flex;gap:6px;align-items:center;margin:2px 4px 2px 0">${esc(x.name)} <button class="btn g s" data-a="clipTry" data-v="${x.id}" title="Écouter" style="padding:0 6px">▶</button><button class="btn g s" data-a="clipDel" data-v="${x.id}" title="Supprimer" style="padding:0 6px">✕</button></span>`).join('')}</div></div>
<label class="btn s" style="cursor:pointer">Ajouter<input type="file" accept="audio/*" multiple data-clipcat="${k}" style="display:none"></label></div>`).join('')}</div>`)}
document.addEventListener('change',async e=>{const i=e.target.closest&&e.target.closest('input[data-clipcat]');if(!i||!i.files.length)return;await CLIPS.add(i.dataset.clipcat,[...i.files]);clipsView();if(typeof M!=='undefined'&&M.stage==='live'&&$('#ctl [data-a=clips]'))$('#ctl [data-a=clips]').textContent=`Mes extraits (${CLIPS.count()})`});
/* ---------- caster commentary (original lines, broadcast style) ---------- */
const PK=a=>a[Math.floor(Math.random()*a.length)];
function castLines(g,ev){const out=[],C=t=>out.push({c:0,txt:t}),A=t=>out.push({c:1,txt:t});
  if(!g.cx)g.cx={sh:[0,0],last:-1,quiet:0,min1:false,s30:false,gp:{}};const cx=g.cx;
  const N=x=>x&&x.p?x.p.name:'',T=i=>g.s[i].t.name,Ts=i=>g.s[i].t.short;
  const s=ev.side,o=1-s,a=ev.act,sc=ev.sc,left=300-ev.tEnd,sub=ev.sub||'';
  const scoreTxt=`${sc[0]}–${sc[1]}`;
  if(ev.kind==='kick'){const k=N(a),op=N(ev.opp);
    if(sub==='speedflip')C(PK([`Speedflip parfait de ${k}, il gagne le kickoff face à ${op} !`,`${k} arrive en speedflip, beaucoup plus rapide que ${op} sur l’engagement.`,`Kickoff pour ${k}, le speedflip fait la différence.`]));
    else if(sub==='fake')C(PK([`${N(ev.opp)} fait le fake ! ${k} récupère tranquillement le ballon.`,`Fake kickoff côté ${Ts(o)}, ${k} prend le ballon sans opposition.`]));
    else C(PK([`Engagement remporté par ${k}.`,`${k} gagne le 50/50 de l’engagement.`,`Duel au centre, avantage ${k}.`]));
    if(ev.far)C(`Le ballon file directement dans le camp de ${Ts(o)}, danger immédiat !`);
    if(ev.ot)C('Prolongation ! Le prochain but est un but en or.');cx.quiet++}
  else if(ev.kind==='prog'){const f=N(ev.from),r=N(a);cx.quiet++;
    const L={dribble:[`${f} pose le ballon sur le toit et part en dribble.`,`${f} garde le ballon collé à la voiture, il avance.`,`Petit dribble au sol de ${f}, ${Ts(o)} recule.`],
      flick:[`${f} met le ballon sur le capot… et le flick !`,`Gros flick de ${f}, le ballon décolle !`,`${f} se prépare au flick, attention !`],
      wall:[`${f} monte sur le mur, il emmène le ballon avec lui !`,`Wall drive de ${f} le long de la paroi.`,`${f} prend le mur et sort le ballon d’en haut.`],
      wallpass:[`${f} joue le mur pour servir ${r}.`,`Passe en une bande de ${f}, ${r} est à la réception !`],
      ceiling:[`${f} monte jusqu’en haut du mur pour se décrocher !`,`Sortie de mur très haute de ${f}, il va chercher le ballon en l’air !`],
      aerial:[`${f} décolle ! Il prend le ballon dans les airs.`,`Aérien de ${f}, il emmène le ballon vers l’avant.`,`${f} part en l’air, beau contrôle.`],
      airpass:[`${f} lobe le ballon pour ${r}, qui décolle !`,`Centre aérien de ${f}, ${r} est déjà en l’air !`,`Passe en cloche de ${f}, ${r} monte au ballon.`],
      pass:[`${f} trouve ${r} d’une passe au sol.`,`Belle remise de ${f} pour ${r}.`,`${f} temporise et décale ${r}.`,`${f} glisse le ballon vers ${r}, ça joue vite chez ${Ts(s)}.`]};
    C(PK(L[sub]||[`${r} remonte le ballon.`]));
    if(ev.z===2)C(PK([`${Ts(s)} entre dans la zone de tir !`,`Attention, ça arrive devant le but de ${Ts(o)} !`,`Le danger est réel pour ${Ts(o)} !`]));
    if(ev.steal)A(`${N(ev.steal)} est parti voler le boost adverse. ${Ts(o)} affame son adversaire, c’est le plan de jeu.`)}
  else if(ev.kind==='lost'){const c=N(a),f=N(ev.from);cx.quiet++;
    if(sub==='fifty')C(PK([`Gros 50/50 entre ${c} et ${f}… gagné par ${c} !`,`${c} et ${f} se rentrent dedans, le ballon part du côté de ${Ts(s)}.`]));
    else if(sub==='intercept')C(PK([`Interception de ${c}, bien lu !`,`${c} coupe la trajectoire, superbe lecture.`]));
    else C(PK([`${c} gagne le challenge face à ${f}.`,`${f} perd le ballon, ${c} récupère.`,`Récupération de ${c}.`]));
    if(ev.ctr)C(PK([`Contre-attaque ${Ts(s)} ! Ils sont en surnombre !`,`Et ça part en contre, ${Ts(o)} est mal replié !`]))}
  else if(ev.kind==='demo'){cx.quiet=0;C(PK([`DÉMO ! ${N(a)} détruit ${N(ev.target)} !`,`${N(a)} vient exploser ${N(ev.target)}, énorme démo !`,`Boum ! ${N(ev.target)} est démoli par ${N(a)}.`]));if(Math.random()<.5)A(`${Ts(ev.target&&g.s[0].pl.includes(ev.target)?0:1)} joue à deux pendant quelques secondes, c’est le moment d’en profiter.`)}
  else if(ev.kind==='miss'){C(PK([`${N(a)} tente la démo sur ${N(ev.target)}… raté !`,`${N(ev.target)} esquive la démo de ${N(a)}.`]));cx.quiet++}
  else if(ev.kind==='save'){cx.quiet=0;const sh=N(ev.shooter),kp=N(ev.keeper);cx.sh[s]++;cx.sh[o]=0;
    if(sub==='miss')C(PK([`${sh} frappe… à côté !`,`Tir de ${sh}, ça passe au-dessus.`,`${sh} manque le cadre, gros soulagement pour ${Ts(o)}.`]));
    else if(ev.contre)C(PK([`${kp} se jette et contre la frappe de ${sh}.`,`Tir de ${sh}, contré par ${kp} !`]));
    else if(sub==='bigsave')C(PK([`QUELLE PARADE DE ${kp.toUpperCase()} !`,`${kp} sort un arrêt énorme devant ${sh} !`,`Incroyable ! ${kp} dit non à ${sh} !`]));
    else if(sub==='airsave')C(PK([`${kp} s’envole et sort le ballon !`,`Arrêt aérien de ${kp}, il touche du bout du capot !`]));
    else C(PK([`Tir de ${sh}, ${kp} est bien placé.`,`${kp} bloque la frappe de ${sh}.`,`Arrêt de ${kp}.`]));
    if(ev.long&&sub!=='miss')C(`${sh} avait tenté sa chance de très loin.`);
    if(ev.reb)C(PK(['Le rebond reste chaud !','Le ballon traîne devant le but !']));
    if(cx.sh[s]>=3)A(`${Ts(s)} met une grosse pression, ${cx.sh[s]} tirs d’affilée. ${Ts(o)} doit absolument sortir ce ballon.`)}
  else if(ev.kind==='goal'){cx.quiet=0;cx.sh=[0,0];const n=N(a);const gp=cx.gp[n]=(cx.gp[n]||0)+1;
    const L={open:[`${n} pousse le ballon dans le but vide !`,`Le but est ouvert, ${n} ne se fait pas prier !`],long:[`${n} frappe de loin… ET C’EST DEDANS !`,`Un missile de ${n} depuis le milieu de terrain !`],
      airdribble:[`AIR DRIBBLE DE ${n.toUpperCase()} ! Il porte le ballon jusqu’au fond !`,`${n} décolle, garde le ballon en l’air… et le met au fond !`],ceiling:[`${n} part du haut du mur et reprend en l’air, c’est au fond !`,`Sortie de mur de ${n}… BUT !`],
      double:[`Double touche de ${n} ! Le ballon tape le mur du fond et il le reprend !`,`${n} joue le mur du fond et redirige, double touche magnifique !`],redirect:[`${n} reprend en l’air, déviation imparable !`,`Redirect de ${n}, le gardien est battu !`],
      aerial:[`${n} décolle et reprend en pleine lucarne !`,`But aérien de ${n} !`],flick:[`${n} flick… ET C’EST DEDANS !`,`Musty flick de ${n}, le gardien n’a rien vu venir !`,`Le flick de ${n} trompe tout le monde !`],
      pinch:[`${n} pince le ballon contre le mur, c’est parti comme une balle !`,`Pinch de ${n}, le ballon file au fond !`],power:[`Tir surpuissant de ${n} !`,`${n} frappe en flip, ça rentre !`],placed:[`${n} place le ballon hors de portée.`,`${n} prend son temps et trouve le petit filet.`]};
    C('BUT ! '+PK(L[sub]||[`${n} marque !`]));
    if(ev.wasOT)C(`BUT EN OR ! ${T(s)} remporte la manche ${scoreTxt} !`);
    else if(ev.buzzer)C(`À ZÉRO SECONDE ! ${n} marque au buzzer, c’est fou !`);
    else{if(sc[s]===sc[o])C(`Égalisation, ${scoreTxt} !`);else if(sc[s]===sc[o]+1&&left<60)C(`${T(s)} reprend l’avantage à ${Math.max(1,Math.round(left))} secondes de la fin !`);else if(sc[s]-sc[o]>=3)C(`${scoreTxt}, ça devient très lourd pour ${T(o)}.`)}
    if(gp===3)C(`Triplé pour ${n} !`);
    const why=ev.assist?`Tout part du travail de ${N(ev.assist)}, la passe est parfaite.`:ev.ctr?`C’est la contre-attaque qui fait mal. ${Ts(o)} s’est trop engagé.`:sub==='open'?`${Ts(o)} a cassé sa rotation, trois joueurs sur le ballon et plus personne derrière.`:ev.xg>.45?`C’était une occasion énorme, il ne pouvait pas la rater.`:ev.xg<.18?`Très faible probabilité de marquer sur cette frappe, c’est du grand talent.`:null;
    if(why&&Math.random()<.8)A(why)}
  if(ev.kind==='goal'||ev.kind==='save'){}else if(cx.quiet>=8&&Math.random()<.5){cx.quiet=0;const p0=Math.round(g.pt[0]/Math.max(1,g.pt[0]+g.pt[1])*100);
    A(PK([`${Ts(0)} a ${p0} % de possession, mais ${g.shots[1]>g.shots[0]?Ts(1)+' cadre davantage':Ts(0)+' en fait bon usage'}.`,`Pour l’instant ${g.shots[0]} tirs à ${g.shots[1]}. On sent ${g.shots[0]>=g.shots[1]?Ts(0):Ts(1)} un peu au-dessus.`,`Regardez la rotation de ${Ts(Math.random()<.5?0:1)} : toujours un joueur en couverture, c’est très propre.`,`Les boosts sont précieux à ce niveau. Celui qui gère les gros pads gagnera ce match.`]))}
  if(!g.ot&&!cx.min1&&left<=60&&left>30){cx.min1=true;C(`Plus qu’une minute ! ${scoreTxt}.`)}
  if(!g.ot&&!cx.s30&&left<=30&&left>0){cx.s30=true;C(sc[0]===sc[1]?`30 secondes, égalité parfaite, tout reste possible !`:`30 secondes, ${T(sc[0]>sc[1]?1:0)} doit marquer vite !`)}
  if(ev.ot&&ev.kind!=='kick')C('Égalité au buzzer ! On part en prolongation, le prochain but gagne.');
  return out}

