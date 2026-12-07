/* RL Manager · Voix des commentateurs : extraits ajoutés par le joueur et répliques enregistrées.
   Partie « spectacle » : voir docs/ORGANISATION.md. Scripts classiques chargés dans l'ordre par index.html. */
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
/* ---------- voix des commentateurs : répliques enregistrées à l'avance avec des voix neuronales libres (medias/voix/, sources dans medias/voix/CREDITS.md).
   Commentateur et consultant = deux voix d'homme du modèle neuronal Kokoro (mélanges de voix, voir CREDITS.md). Les répliques ne citent pas de noms : les noms restent dans le commentaire écrit.
   Lecture par <audio> (marche aussi en double-cliquant index.html), volume du jeu, coupée avec le son ou les commentateurs. */
const VOX={N:{"kick":5,"goal":8,"wow":6,"clutch":3,"egal":3,"save":6,"miss":3,"demo":4,"ctr":3,"danger":4,"min1":2,"s30":2,"ot":2,"end":3,"ana":6},ok:typeof Audio!=='undefined'&&!(typeof navigator!=='undefined'&&navigator.webdriver)&&!/[?&]muet\b/.test(location.search),
  q:[],cur:null,prio:0,lastEnd:0,last:{},
  muted(){return !this.ok||!SND.on||!SND.voice||SND.vol<=0||(typeof CLIPS!=='undefined'&&CLIPS.src)||(typeof window!=='undefined'&&window.RLM_MUTE)},
  file(c){const n=this.N[c]||0;if(!n)return null;let k=1+Math.floor(Math.random()*n);if(n>1&&k===this.last[c])k=k%n+1;this.last[c]=k;return `medias/voix/${c}-${k}.mp3`},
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

function clipsView(){const m=CLIPS.meta;modal(`<div style="padding:20px 22px;position:relative"><button class="btn g s" data-a="close" style="position:absolute;top:14px;right:14px">Fermer</button>
<h2 style="margin:0 0 6px">Mes extraits de commentateurs</h2><p class="small mute" style="margin:0 0 14px;max-width:640px">Ajoute tes propres fichiers audio (mp3, wav, m4a, ogg) pour chaque moment du match. Ils restent dans ton navigateur, sur cet appareil, et ne sont envoyés nulle part. Quand il y a plusieurs extraits, le jeu en tire un au hasard. Les extraits courts, de 2 à 6 secondes, rendent le mieux.</p>
${CLIPCAT.map(([k,l,d])=>`<div style="border-top:1px solid var(--line);padding:10px 0;display:flex;gap:12px;flex-wrap:wrap;align-items:center"><div style="min-width:220px;flex:1"><b>${l}</b> <span class="tiny mute">${(m[k]||[]).length} extrait(s)</span><div class="tiny mute">${d}</div>
<div style="margin-top:4px">${(m[k]||[]).map(x=>`<span class="tag" style="display:inline-flex;gap:6px;align-items:center;margin:2px 4px 2px 0">${esc(x.name)} <button class="btn g s" data-a="clipTry" data-v="${x.id}" title="Écouter" style="padding:0 6px">▶</button><button class="btn g s" data-a="clipDel" data-v="${x.id}" title="Supprimer" style="padding:0 6px">✕</button></span>`).join('')}</div></div>
<label class="btn s" style="cursor:pointer">Ajouter<input type="file" accept="audio/*" multiple data-clipcat="${k}" style="display:none"></label></div>`).join('')}</div>`)}
document.addEventListener('change',async e=>{const i=e.target.closest&&e.target.closest('input[data-clipcat]');if(!i||!i.files.length)return;await CLIPS.add(i.dataset.clipcat,[...i.files]);clipsView();if(typeof M!=='undefined'&&M.stage==='live'&&$('#ctl [data-a=clips]'))$('#ctl [data-a=clips]').textContent=`Mes extraits (${CLIPS.count()})`});
