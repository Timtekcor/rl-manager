/* RL Manager · Musique du menu (morceaux libres dans medias/musique/).
   Partie « spectacle » : voir docs/ORGANISATION.md. Scripts classiques chargés dans l'ordre par index.html. */
/* musique du menu : vrais morceaux libres de droits (CC0, domaine public), fichiers dans medias/musique/ (sources dans medias/musique/CREDITS.md).
   Lecture par un élément <audio> (marche aussi en double-cliquant index.html), volume réglé sur le volume général et coupé avec le son. */
const MSTY=[['synth','Synthwave'],['electro','Électro'],['rock','Rock'],['lofi','Lo-fi'],['hiphop','Hip-hop']];
const MUS={on:(()=>{try{return localStorage.getItem('rlm_mus')!=='0'}catch(e){return true}})(),sty:(()=>{try{const s=localStorage.getItem('rlm_mus_s'),v={house:'electro',phonk:'rock',trap:'hiphop'}[s]||s;return MSTY.some(x=>x[0]===v)?v:'synth'}catch(e){return 'synth'}})(),timer:0,el:null,n:0,
  set(on){this.on=on;try{localStorage.setItem('rlm_mus',on?'1':'0')}catch(e){}on?this.start():this.stop()},
  setSty(k){this.sty=k;try{localStorage.setItem('rlm_mus_s',k)}catch(e){}this.stop();this.start()},
  duck:1,/* baissée pendant une ouverture de pack */
  cible(){return SND.on?Math.max(0,Math.min(1,SND.vol))*.5*this.duck:0},
  start(){if(this.timer||!this.on||!SND.ctx||(!UI.menu&&UI.tab==='match'))return;
    const el=new Audio(),k=this.sty;this.el=el;this.n=Math.random()<.5?1:2;el.volume=0;el.preload='auto';
    const joue=()=>{el.src=`medias/musique/${k}-${this.n}.mp3`;el.play().catch(()=>{})};
    el.onended=()=>{this.n=this.n===1?2:1;joue()};joue();
    this.timer=setInterval(()=>{const c=this.cible();el.volume=Math.abs(el.volume-c)<.03?c:el.volume+(c>el.volume?.03:-.03)},100)},
  stop(){if(!this.timer)return;clearInterval(this.timer);this.timer=0;const el=this.el;this.el=null;el.onended=null;
    const f=setInterval(()=>{if(el.volume>.04)el.volume-=.04;else{clearInterval(f);el.pause();el.removeAttribute('src');el.load()}},60)}};
