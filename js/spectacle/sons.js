/* RL Manager · Sons du match synthétisés (stade, ballon, buts) et réglages du son.
   Partie « spectacle » : voir docs/ORGANISATION.md. Scripts classiques chargés dans l'ordre par index.html. */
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
  /* sons d'interface (#295) : très courts et discrets ; coupés avec le son, ou seuls dans Paramètres (rlm_uison) */
  uiOn:(()=>{try{return localStorage.getItem('rlm_uison')!=='0'}catch(e){return true}})(),
  setUi(on){this.uiOn=on;try{localStorage.setItem('rlm_uison',on?'1':'0')}catch(e){}},
  ui(k){if(!this.on||!this.uiOn)return;this.init();if(!this.ok())return;
    if(k==='valider'){this.tone(880,1320,.07,.035,'triangle');setTimeout(()=>this.tone(1320,1760,.06,.025,'triangle'),55)}
    else if(k==='onglet')this.tone(1250,1500,.045,.022,'sine');
    else if(k==='refus')this.tone(320,240,.09,.03,'triangle');
    else this.tone(1900,1300,.03,.02,'triangle')},
  goal(){this.boom(1);setTimeout(()=>this.boom(.6),120);this.swell(.42,5)},
  whoosh(){this.burst(1200,.4,.5,.15,'bandpass')},
  /* commentary: Tim's own audio clips when he added some for this moment, otherwise the recorded neural voice lines (VOX) */
  say(ev){if(!this.on||!this.voice)return;if(!CLIPS.event(ev))VOX.event(ev)},
  end(g){if(!this.on||!this.voice)return;if(CLIPS.has('end'))CLIPS.play('end',4);else VOX.end(g)}};
document.addEventListener('pointerdown',()=>SND.init(),{capture:true});
