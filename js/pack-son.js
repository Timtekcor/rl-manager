/* RL Manager · bande-son de l'ouverture de pack (ticket #198). Tout est synthétisé, aucun fichier audio.
   Chaîne : chaque son → panoramique → voie directe + envoi vers une réverbération de salle (réponse impulsionnelle calculée)
   → compresseur → volume général du jeu (SND.master). Les sons sont faits de plusieurs couches calées à l'échantillon près
   sur l'horloge audio : une montée qui se coupe net, un impact (sub + corps + claquement + queue), des coups graves pour les
   indices, un battement de cœur pendant la montée de la carte, puis un accord et une fanfare selon la rareté.
   Chaque fonction accepte un décalage `dt` en secondes (sert aussi au rendu hors ligne des tests). */
(function(){
let B=null,IR=null;
const N={D1:36.71,D2:73.42,F2:87.31,A2:110,Bb2:116.54,C3:130.81,D3:146.83,F3:174.61,G3:196,A3:220,Bb3:233.08,C4:261.63,D4:293.66,E4:329.63,F4:349.23,Fs4:369.99,G4:392,A4:440,Bb4:466.16,C5:523.25,D5:587.33,E5:659.25,Fs5:739.99,A5:880,B5:987.77,D6:1174.66,E6:1318.51,Fs6:1479.98,A6:1760,B6:1975.53,D7:2349.32};
const PENTA=[N.D5,N.E5,N.Fs5,N.A5,N.B5,N.D6,N.E6,N.Fs6,N.A6,N.B6,N.D7];
function salle(c){if(IR&&IR.sampleRate===c.sampleRate)return IR;const n=Math.floor(c.sampleRate*2.6),b=c.createBuffer(2,n,c.sampleRate);
  for(let ch=0;ch<2;ch++){const d=b.getChannelData(ch);let y=0;for(let i=0;i<n;i++){const u=i/n,a=.75-.6*u;y+=((Math.random()*2-1)-y)*a;d[i]=y*Math.pow(1-u,2.4)*(i<400?i/400:1)*1.6}}
  return IR=b}
const ctx=()=>window.SND&&SND.ok()&&SND.noise?SND.ctx:null;
function ouvre(){ferme();const c=ctx();if(!c)return;
  const out=c.createGain(),comp=c.createDynamicsCompressor(),dry=c.createGain(),send=c.createGain(),cv=c.createConvolver(),ton=c.createBiquadFilter();
  comp.threshold.value=-15;comp.knee.value=14;comp.ratio.value=3.5;comp.attack.value=.004;comp.release.value=.24;
  cv.buffer=salle(c);ton.type='highpass';ton.frequency.value=180;send.gain.value=.55;out.gain.value=.95;
  dry.connect(comp);send.connect(ton);ton.connect(cv);cv.connect(comp);comp.connect(out);out.connect(SND.master);
  B={c,out,dry,send,k:0};if(window.MUS)MUS.duck=.3}
function ferme(){const b=B;if(!b)return;B=null;if(window.MUS)MUS.duck=1;const t=b.c.currentTime;
  try{b.out.gain.cancelScheduledValues(t);b.out.gain.setValueAtTime(b.out.gain.value,t);b.out.gain.linearRampToValueAtTime(0,t+.14)}catch(e){}
  if(b.c.state!=='closed'&&!(window.OfflineAudioContext&&b.c instanceof OfflineAudioContext))setTimeout(()=>{try{b.out.disconnect()}catch(e){}},400)}
/* coupe tout ce qui sonne (animation passée) et repart d'une chaîne propre pour la suite */
function coupe(){if(B)ouvre()}
const T=dt=>B.c.currentTime+(dt||0)+.012;
/* une voix : gain d'entrée → panoramique → direct + réverbération (wet de 0 à 1) */
function voix(pan,wet){const c=B.c,g=c.createGain(),w=c.createGain();w.gain.value=wet==null?.3:wet;let o=g;
  if(c.createStereoPanner){const p=c.createStereoPanner();p.pan.value=Math.max(-1,Math.min(1,pan||0));g.connect(p);o=p}
  o.connect(B.dry);o.connect(w);w.connect(B.send);return g}
function env(g,t,a,pic,d){g.gain.setValueAtTime(.0001,t);g.gain.linearRampToValueAtTime(pic,t+a);g.gain.exponentialRampToValueAtTime(.0001,t+a+d)}
function osc(type,f,t,dur,dest,cents){const o=B.c.createOscillator();o.type=type;o.frequency.setValueAtTime(f,t);if(cents)o.detune.value=cents;o.connect(dest);o.start(t);o.stop(t+dur+.05);return o}
function bruit(t,dur,dest){const s=B.c.createBufferSource();s.buffer=SND.noise;s.loop=true;s.connect(dest);s.start(t,Math.random()*2);s.stop(t+dur+.05);return s}
function filtre(type,f,q){const x=B.c.createBiquadFilter();x.type=type;x.frequency.value=f;x.Q.value=q==null?.7:q;return x}
/* cloche : fondamentale + partiels inharmoniques qui s'éteignent plus vite */
function cloche(f,t,vol,pan,wet,dur){dur=dur||1.1;const v=voix(pan,wet==null?.55:wet);
  [[1,1,1],[2.76,.42,.5],[5.4,.2,.28],[8.9,.08,.16]].forEach(([m,a,d])=>{if(f*m>15000)return;const g=B.c.createGain();env(g,t,.004,vol*a,dur*d);g.connect(v);osc('sine',f*m,t,dur*d+.05,g)})}
/* souffle : bruit dans un passe-bande qui glisse */
function souffle(t,dur,f0,f1,vol,pan,wet,q){const v=voix(pan,wet),f=filtre('bandpass',f0,q||1.1),g=B.c.createGain();
  f.frequency.setValueAtTime(f0,t);f.frequency.exponentialRampToValueAtTime(f1,t+dur);env(g,t,dur*.45,vol,dur*.55);bruit(t,dur,f);f.connect(g);g.connect(v)}
/* impact de cinéma : sub qui tombe, corps, claquement, queue de bruit dans la salle, éclats */
function choc(t,v,eclats){const c=B.c,d=voix(0,.25);
  let g=c.createGain();env(g,t,.004,.8*v,1.25);g.connect(d);let o=osc('sine',150,t,1.3,g);o.frequency.exponentialRampToValueAtTime(40,t+.13);o.frequency.exponentialRampToValueAtTime(32,t+1.2);
  g=c.createGain();env(g,t,.003,.4*v,.3);g.connect(d);o=osc('triangle',240,t,.35,g);o.frequency.exponentialRampToValueAtTime(58,t+.2);
  const k=voix(0,.4);g=c.createGain();env(g,t,.001,.7*v,.12);let f=filtre('highpass',2600);bruit(t,.15,f);f.connect(g);g.connect(k);
  const q=voix(0,.8);g=c.createGain();env(g,t,.01,.42*v,1.5);f=filtre('lowpass',1400,.5);f.frequency.setValueAtTime(1400,t);f.frequency.exponentialRampToValueAtTime(180,t+1.4);bruit(t,1.6,f);f.connect(g);g.connect(q);
  for(let i=0;i<(eclats||0);i++)cloche(2400+Math.random()*4200,t+.03+Math.random()*.55,.035*v,Math.random()*1.6-.8,.7,.35)}
/* nappe : plusieurs dents de scie désaccordées par note, filtre qui s'ouvre, longue retombée */
function nappe(notes,t,dur,vol,ouv){const c=B.c,v=voix(0,.5),f=filtre('lowpass',500,.8),g=c.createGain();
  f.frequency.setValueAtTime(500,t);f.frequency.exponentialRampToValueAtTime(ouv||5200,t+.45);f.frequency.exponentialRampToValueAtTime(900,t+dur);
  g.gain.setValueAtTime(.0001,t);g.gain.linearRampToValueAtTime(vol*1.4,t+.03);g.gain.setValueAtTime(vol*1.4,t+dur*.5);g.gain.exponentialRampToValueAtTime(.0001,t+dur);
  f.connect(g);g.connect(v);for(const n of notes)for(const ce of [-9,0,8])osc('sawtooth',n,t,dur,f,ce)}
/* cuivre : dent de scie + triangle, attaque qui « s'ouvre » */
function cuivre(f0,t,dur,vol,pan){const c=B.c,v=voix(pan||0,.45),f=filtre('lowpass',700,1.2),g=c.createGain();
  f.frequency.setValueAtTime(700,t);f.frequency.linearRampToValueAtTime(3600,t+.07);f.frequency.exponentialRampToValueAtTime(1500,t+dur);
  g.gain.setValueAtTime(.0001,t);g.gain.linearRampToValueAtTime(vol*1.35,t+.025);g.gain.setValueAtTime(vol*1.1,t+dur*.6);g.gain.exponentialRampToValueAtTime(.0001,t+dur);
  f.connect(g);g.connect(v);osc('sawtooth',f0,t,dur,f,-6);osc('sawtooth',f0,t,dur,f,6);osc('triangle',f0/2,t,dur,f)}

const PS={
  ouvre,ferme,coupe,
  /* le pack arrive : souffle puis pose */
  entree(dt){if(!B)return;const t=T(dt);souffle(t,.5,260,1500,.32,-.25,.35);
    const v=voix(0,.3),g=B.c.createGain();env(g,t+.4,.004,.6,.32);g.connect(v);const o=osc('sine',120,t+.4,.35,g);o.frequency.exponentialRampToValueAtTime(48,t+.6);
    cloche(N.D5,t+.42,.03,.2,.7,.8)},
  /* la charge : montée qui accélère et se coupe net à D secondes */
  charge(D,fort,dt){if(!B)return;const c=B.c,t=T(dt),fin=t+D,v=voix(0,.3),m=c.createGain();
    m.gain.setValueAtTime(1,t);m.gain.setValueAtTime(1,fin-.02);m.gain.linearRampToValueAtTime(0,fin);m.connect(v);
    /* tremblement qui s'emballe */
    const tr=c.createGain();tr.gain.value=.62;tr.connect(m);const lfo=c.createOscillator(),ld=c.createGain();lfo.frequency.setValueAtTime(3.5,t);lfo.frequency.exponentialRampToValueAtTime(fort?24:17,fin);ld.gain.value=.38;lfo.connect(ld);ld.connect(tr.gain);lfo.start(t);lfo.stop(fin+.05);
    let g=c.createGain();g.gain.setValueAtTime(.0001,t);g.gain.exponentialRampToValueAtTime(fort?.2:.15,fin);let f=filtre('lowpass',180,2.5);f.frequency.setValueAtTime(180,t);f.frequency.exponentialRampToValueAtTime(fort?6500:4200,fin);f.connect(g);g.connect(tr);
    for(const ce of [-11,0,10]){const o=osc('sawtooth',N.D2,t,D,f,ce);o.frequency.exponentialRampToValueAtTime(N.D2*(fort?3:2.25),fin)}
    g=c.createGain();g.gain.setValueAtTime(.0001,t);g.gain.exponentialRampToValueAtTime(.3,fin);g.connect(m);const s=osc('sine',36,t,D,g);s.frequency.exponentialRampToValueAtTime(82,fin);
    g=c.createGain();g.gain.setValueAtTime(.0001,t);g.gain.exponentialRampToValueAtTime(fort?.2:.14,fin);f=filtre('bandpass',500,1.4);f.frequency.setValueAtTime(500,t);f.frequency.exponentialRampToValueAtTime(8000,fin);bruit(t,D,f);f.connect(g);g.connect(m)},
  /* le signal : la couleur de la meilleure carte se dévoile */
  signal(rg,dt){if(!B)return;const t=T(dt),f=[N.A4,N.A4,N.D5,N.Fs5,N.A5,N.D6][Math.min(5,rg)];souffle(t-.0,.22,1500,4200,.07,0,.6);
    cloche(f,t+.02,.06,-.2,.7,.9);if(rg>=2)cloche(f*1.5,t+.1,.05,.2,.7,.9);if(rg>=4)cloche(f*2,t+.18,.045,0,.8,1.1)},
  /* le pack se déchire */
  dechire(fort,dt){if(!B)return;const t=T(dt);choc(t,fort?1:.75,fort?9:5);
    souffle(t,.4,5200,900,.16,0,.5,.6);
    const v=voix(0,.5),g=B.c.createGain();env(g,t,.002,.2,.09);const f=filtre('bandpass',3400,3);bruit(t,.12,f);f.connect(g);g.connect(v)},
  /* un indice tombe (0 pays, 1 poste, 2 club) : coup grave qui monte d'un cran à chaque fois */
  indice(i,dt){if(!B)return;const c=B.c,t=T(dt),r=[N.D2,N.F2,N.A2][i]||N.D2,v=voix(0,.5),f=filtre('lowpass',2600,1.5),g=c.createGain();
    f.frequency.setValueAtTime(2600+i*500,t);f.frequency.exponentialRampToValueAtTime(260,t+.75);env(g,t,.008,.2,.95);f.connect(g);g.connect(v);
    for(const ce of [-12,0,11])osc('sawtooth',r,t,1,f,ce);osc('square',r/2,t,1,f);osc('sawtooth',r*1.5,t,1,f,4);
    choc(t,.42+i*.08,2);
    const k=voix(i-1?(i-1)*.3:0,.6),kg=c.createGain();env(kg,t,.001,.14,.05);const kf=filtre('bandpass',5200,4);bruit(t,.07,kf);kf.connect(kg);kg.connect(k)},
  /* la carte monte dans l'ombre : bourdon, battement de cœur qui s'accélère, tension aiguë ; coupé net à D */
  montee(D,dt){if(!B)return;const c=B.c,t=T(dt),fin=t+D,v=voix(0,.4),m=c.createGain();m.gain.setValueAtTime(1,t);m.gain.setValueAtTime(1,fin-.03);m.gain.linearRampToValueAtTime(0,fin);m.connect(v);
    let g=c.createGain();g.gain.setValueAtTime(.0001,t);g.gain.exponentialRampToValueAtTime(.2,fin);let f=filtre('lowpass',140,1);f.frequency.setValueAtTime(140,t);f.frequency.exponentialRampToValueAtTime(1500,fin);f.connect(g);g.connect(m);
    osc('sawtooth',N.D1,t,D,f,-8);osc('sawtooth',N.D2,t,D,f,7);
    g=c.createGain();g.gain.setValueAtTime(.0001,t);g.gain.exponentialRampToValueAtTime(.045,fin);g.connect(m);
    for(const n of [N.D5,N.D5*1.06,N.A5]){const o=osc('sine',n,t,D,g);o.frequency.exponentialRampToValueAtTime(n*1.12,fin)}
    g=c.createGain();g.gain.setValueAtTime(.0001,t);g.gain.exponentialRampToValueAtTime(.13,fin);f=filtre('highpass',900);f.frequency.setValueAtTime(900,t);f.frequency.exponentialRampToValueAtTime(7000,fin);bruit(t,D,f);f.connect(g);g.connect(m);
    /* cœur : deux coups rapprochés, de plus en plus serrés */
    let x=0,pas=.46;while(x<D-.12){for(const [d,a] of [[0,.55],[.13,.38]]){const h=voix(0,.2),hg=c.createGain();env(hg,t+x+d,.004,a,.16);hg.connect(h);const o=osc('sine',78,t+x+d,.2,hg);o.frequency.exponentialRampToValueAtTime(42,t+x+d+.12)}x+=pas;pas*=.78}},
  /* la carte s'allume : impact, accord, fanfare et scintillements selon la rareté (3 Or rare, 4 spéciale, 5 Légende) */
  revele(rg,dt){if(!B)return;const t=T(dt);choc(t,1,12);souffle(t,.7,7000,600,.2,0,.6,.5);
    let t1=t;
    if(rg>=5){/* Légende : deux accords d'approche avant la résolution */
      nappe([N.Bb2,N.F3,N.Bb3,N.D4],t,.62,.05,3800);cuivre(N.Bb4,t,.5,.07,-.2);
      nappe([N.C3,N.G3,N.C4,N.E4],t+.5,.62,.055,4400);cuivre(N.C5,t+.5,.5,.075,.2);
      t1=t+1;choc(t1,.8,10)}
    const acc=rg>=4?[N.D2,N.D3,N.A3,N.D4,N.Fs4,N.A4,N.E5]:[N.D3,N.A3,N.D4,N.Fs4,N.A4];
    nappe(acc,t1,rg>=5?4.2:rg>=4?3.6:3,rg>=4?.05:.055,rg>=4?6500:5200);
    const fan=rg>=5?[[N.D5,0,.2],[N.Fs5,.16,.2],[N.A5,.32,.2],[N.D6,.5,1.8]]:rg>=4?[[N.A4,0,.18],[N.D5,.14,.18],[N.Fs5,.28,.18],[N.A5,.44,1.5]]:[[N.D5,0,.2],[N.A5,.18,1.3]];
    for(const [f,d,l] of fan){cuivre(f,t1+d,l,.085,0);if(rg>=4)cuivre(f/2,t1+d,l,.05,0)}
    const n=rg>=5?26:rg>=4?18:10;for(let i=0;i<n;i++)cloche(PENTA[3+((Math.random()*8)|0)],t1+.1+Math.random()*(rg>=4?2.8:1.8),.028,Math.random()*1.8-.9,.8,.9);
    /* la foule réagit pour les cartes spéciales */
    if(rg>=4&&SND.swell&&SND.roar&&!(window.OfflineAudioContext&&B.c instanceof OfflineAudioContext))setTimeout(()=>{try{SND.swell(rg>=5?.3:.2,rg>=5?4.5:3.2)}catch(e){}},Math.max(0,(t1-B.c.currentTime)*1000))},
  /* une carte est distribuée (i sur n, de gauche à droite) */
  distribue(i,n,dt){if(!B)return;const p=n>1?(i/(n-1))*1.4-.7:0;souffle(T(dt),.09,1500+i*90,3800,.15,p,.25,1.6)},
  /* le dos d'une belle carte s'illumine */
  chaud(pan,dt){if(!B)return;const t=T(dt);souffle(t,.32,700,3600,.07,pan,.5);const v=voix(pan,.5),g=B.c.createGain();g.gain.setValueAtTime(.0001,t);g.gain.exponentialRampToValueAtTime(.07,t+.3);g.gain.linearRampToValueAtTime(0,t+.32);g.connect(v);
    const o=osc('triangle',220,t,.32,g);o.frequency.exponentialRampToValueAtTime(660,t+.32)},
  /* une carte se retourne ; les belles cartes ajoutent une note qui grimpe (k = combien de belles déjà retournées) */
  retourne(r,pan,k,dt){if(!B)return;const c=B.c,t=T(dt),v=voix(pan,.3);
    let g=c.createGain();env(g,t,.002,.2,.07);let f=filtre('highpass',2800);bruit(t,.1,f);f.connect(g);g.connect(v);
    g=c.createGain();env(g,t+.05,.002,.3,.08);g.connect(v);const o=osc('sine',300+r*30,t+.05,.1,g);o.frequency.exponentialRampToValueAtTime(150,t+.12);
    if(r>=2){const f0=PENTA[Math.min(PENTA.length-1,2+(k||0))];cloche(f0,t+.1,.11,pan,.65,1.1);if(r>=3){cloche(f0*1.5,t+.17,.09,pan,.7,1.2);choc(t+.1,.3,3)}}
    else if(r===1)cloche(N.A5,t+.1,.04,pan,.5,.45)},
  /* tout est révélé : petite résolution */
  pret(rg,dt){if(!B)return;const t=T(dt);cloche(N.A5,t,.07,-.15,.7,.9);cloche(N.D6,t+.09,.08,.15,.7,1.2);if(rg>=2)cloche(N.Fs6,t+.18,.06,0,.8,1.3)}};
window.PACKSON=PS;
})();
