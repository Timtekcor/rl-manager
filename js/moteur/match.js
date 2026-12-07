/* RL Manager · Moteur de match.
   Scripts classiques chargés dans l'ordre par index.html (pas de modules : le jeu s'ouvre aussi en double-cliquant index.html). */
/* ---------- match engine ---------- */
const PROG_W={PM:3,PO:2,FI:2,EL:1.6,AN:1},SHOT_W={FI:3.2,PM:2,EL:1.5,PO:1.5,AN:.7},CHAL_W={EL:3,PO:2,PM:2,FI:1.5,AN:.8},DEMO_W={EL:3,PO:1.5,PM:1,FI:1,AN:.6};
function pickW(arr,w){const tot=arr.reduce((s,x)=>s+(w[x.role]||1),0);let r=rnd()*tot;for(const x of arr){r-=w[x.role]||1;if(r<=0)return x}return arr[arr.length-1]}
/* Formats 3c3 / 2c2 / 1c1 (ticket #5) : ctx.n = joueurs par équipe (3 par défaut). En 2c2 et 1c1, les meilleurs titulaires
   jouent, sauf si ctx.picks[t.id] donne la liste. FMT règle ce qui change avec moins de joueurs sur le terrain. */
/* Démos (ticket #242) : ~2,5 par équipe et par manche en 3c3, comme en RLCS ; le réglage « Démos » de la tactique reste un vrai choix. */
const DEMO_R=[.04,.09,.17],DEMO_K=.95,DEMO_P=.85,DEMO_DUR=1.5;
const SAVE_W={AN:2,PO:1.5,PM:1.2,FI:1,EL:1},STAT_CADRE=.42,STAT_AST=[.8,.5];
const FMT={3:{trou:.07,dur:1,ecart:8},2:{trou:.07,dur:1.05,ecart:7},1:{trou:.07,dur:1.12,ecart:6}};
function lineup(t,n,ctx){const pk=(ctx.picks&&ctx.picks[t.id])||(n<3&&((dirige(t)||{}).picks||{})[n]);if(pk&&pk.length===n&&pk.every(id=>t.roster.includes(id)))return pk.slice();
  return n>=3?t.starters.slice(0,3):t.starters.slice().sort((a,b)=>ovr(jr(t,b),t.role[b])-ovr(jr(t,a),t.role[a])).slice(0,n)}
function synFor(t,ids){if(ids.length>=3)return trioSyn(t);if(ids.length===1)return 50;
  const [a,b]=ids,ch=jr(t,a).chem[b]??15,r=[a,b].map(id=>t.role[id]||jr(t,id).role);return Math.round(clamp(ch*.75+(r[0]!==r[1]?8:-4)+avg(ids.map(id=>jr(t,id).a.com))*1.1,0,100))}
/* entree : un joueur tel qu'il joue la manche (forme du jour, moral, fatigue, LAN, entraîneur). Sert aux titulaires et aux remplaçants (#266). */
function entree(p,role,ctx,coach,jour=1){const c=.88+.12*clamp(p.mor/100*.5+(1-p.fat/100)*.5,0,1);const form=1+gauss()*.05*(1.4-p.a.cst/20);const lan=ctx.lan?(.965+p.a.sgf/20*.05):1;const m=c*form*lan*jour*(1+(coach-10)/220);const a={};for(const k of AK)a[k]=(p.a[k]+vehBonus(p,k))*m;return {p,a,role,boost:33,demo:-1,st:{g:0,as:0,sv:0,sh:0,dm:0,sc:0}}}
function mkSide(t,ctx){
  fixStarters(t);
  const n=ctx.n||3,ids=lineup(t,n,ctx);
  const J=dirige(t),coach=J?J.coach:t.staffQ;
  const jour=1+gauss()*FORME_JOUR;
  return {t,n,tac:t.tac,ctx,coach,jour,sortis:[],syn:synFor(t,ids),pl:ids.map(id=>{const p=jr(t,id);return entree(p,t.role[id]||p.role,ctx,coach,jour)})};
}
/* Équilibre des forces : avant chaque manche, les attributs des deux équipes sont rapprochés de leur moyenne commune
   (RESSERRE = part de l'écart gardée). Le niveau du match ne change pas (même nombre de buts), seul l'écart de force se réduit :
   l'équipe la plus forte gagne toujours plus souvent, mais une équipe plus faible garde de vraies chances.
   FORME_JOUR : forme collective du jour, tirée par équipe et par manche (écart type de 5 %), pour qu'un exploit reste possible. */
const FORME_JOUR=.05;
const RESSERRE=.55;
function resserrer(a,b){const all=[...a.pl,...b.pl],moy={};for(const k of AK){const m=moy[k]=avg(all.map(x=>x.a[k]));for(const x of all)x.a[k]=m+(x.a[k]-m)*RESSERRE}return moy}
class Game{
  constructor(a,b){this.moy=resserrer(a,b);this.s=[a,b];this.np=a.pl.length;this.F=FMT[this.np]||FMT[3];this.t=0;this.sc=[0,0];this.kick=true;this.poss=0;this.z=1;this.ot=false;this.done=false;this.ctr=false;this.lp=null;this.lt=[null,null];this.pt=[0,0];this.shots=[0,0];this.dm=[0,0];this.n=0;this.vs=seed%2147483646+1}
  /* Remplaçants (#266) : remplacer(i,k,id) demande de faire entrer le joueur id (de l'effectif de l'équipe i) à la place k.
     Comme au foot en salle, le changement se fait au prochain arrêt de jeu : l'engagement qui suit un but, ou celui de la prolongation.
     Sans changement demandé, le match est exactement le même qu'avant (aucun tirage en plus). */
  remplacer(i,k,id){const sd=this.s[i];if(this.done||!sd||!sd.pl[k]||!sd.t.roster.includes(id)||sd.pl.some(x=>x.p.id===id))return false;
    this.chg=(this.chg||[]).filter(c=>!(c[0]===i&&(c[1]===k||c[2]===id)));this.chg.push([i,k,id]);return true}
  annulerRemplacement(i,k){if(this.chg)this.chg=this.chg.filter(c=>!(c[0]===i&&c[1]===k))}
  faireEntrer(ev){const fait=[];for(const [i,k,id] of this.chg){const sd=this.s[i],x=sd.pl[k];if(!x||sd.pl.some(y=>y.p.id===id))continue;
      const p=jr(sd.t,id),n=entree(p,sd.t.role[id]||p.role,sd.ctx,sd.coach,sd.jour);for(const k of AK)n.a[k]=this.moy[k]+(n.a[k]-this.moy[k])*RESSERRE;x.sortie=this.t;n.entree=this.t;sd.sortis.push(x);sd.pl[k]=n;fait.push({side:i,out:x,in:n})}
    this.chg=null;if(!fait.length)return;for(const i of [0,1])if(fait.some(f=>f.side===i)){const sd=this.s[i];sd.syn=synFor(sd.t,sd.pl.map(y=>y.p.id))}
    ev.chg=fait;this.lp=null;this.lt=[null,null]}
  vr(){return (this.vs=this.vs*48271%2147483647)/2147483647}
  alive(i){return this.s[i].pl.filter(x=>x.demo<=this.t)}
  step(){
    if(this.done)return null;
    const ev={t:this.t,kind:'',txt:'',goal:-1,side:-1,act:null,vs:Math.floor(this.vr()*2147483646)+1};
    let dur=(3.4+rnd()*2.4)*this.F.dur;
    for(let i=0;i<2;i++){const sd=this.s[i],op=this.s[1-i];for(const x of sd.pl){x.boost=clamp(x.boost-(5+rnd()*7)*(sd.tac.boost===0?.72:1)+(4+rnd()*8)*(.7+x.a.bst/20*.6)-(op.tac.boost===2?2.5:0),0,100)}}
    if(this.kick&&this.chg)this.faireEntrer(ev);
    if(this.kick){
      const k=[0,1].map(i=>{let al=this.alive(i);if(!al.length){for(const x of this.s[i].pl)x.demo=-1;al=this.s[i].pl}const b=al.reduce((m,x)=>x.a.kic+x.a.vit*.4>m.a.kic+m.a.vit*.4?x:m,al[0]);return b});
      const ks=k.map((x,i)=>x.a.kic+x.a.vit*.4+(this.s[i].tac.kick==='cheat'?.6:this.s[i].tac.kick==='fake'?.3:0));
      const w=rnd()<sig((ks[0]-ks[1])/2.5)?0:1;this.poss=w;this.z=1;this.kick=false;
      ev.kind='kick';ev.side=w;ev.act=k[w];ev.txt=`${k[w].p.name} remporte l’engagement`;dur=2.5;
      if(this.s[1-w].tac.kick==='cheat'&&rnd()<.25){this.z=2;ev.txt+=', le cheat adverse est puni';}
      else if(rnd()<.05){this.z=2;ev.txt+=' et file vers le but';}
      ev.sub=this.s[w].tac.kick==='fake'?'fake':k[w].a.kic>14&&rnd()<.6?'speedflip':'classic';ev.opp=k[1-w];ev.far=this.z===2;
    }else{
      const A=this.s[this.poss],D=this.s[1-this.poss],ai=this.poss;
      const alA=this.alive(ai),alD=this.alive(1-ai);
      const dr=DEMO_R;const dp=dr[A.tac.demo]+dr[D.tac.demo];
      if(!alA.length){this.poss=1-ai;this.z=1;ev.kind='lost';ev.side=1-ai;ev.txt='Plus personne en vie, le ballon change de camp';}
      else if(rnd()<dp*DEMO_K&&alA.length&&alD.length){
        const by=rnd()*dp<dr[D.tac.demo]?1-ai:ai;const atkL=by===ai?alA:alD,tgL=by===ai?alD:alA;
        const at=pickW(atkL,DEMO_W),tg=pick(tgL);
        const ps=sig((at.a.dem-tg.a.vit*.6-tg.a.lec*.4)/2.5)*DEMO_P;
        ev.side=by;ev.act=at;
        if(rnd()<ps){tg.demo=this.t+4;at.st.dm++;at.st.sc+=25;this.dm[by]++;ev.kind='demo';ev.target=tg;ev.txt=`${at.p.name} démolit ${tg.p.name} !`;if(by!==ai&&rnd()<.5){this.poss=by;this.z=1;ev.txt+=' Ballon récupéré.'}}
        else{ev.kind='miss';ev.target=tg;ev.txt=`${at.p.name} rate sa tentative de démo sur ${tg.p.name}`;if(by!==ai)this.z=Math.min(2,this.z+(rnd()<.4?1:0));else if(rnd()<.35){this.poss=1-ai;this.z=1;this.lp=null;this.lt=[null,null];ev.txt+=', le ballon est perdu'}}
        dur=DEMO_DUR;
      }else if(this.z<2){
        const st=A.tac.style;
        if(st==='long'&&this.z===1&&rnd()<.33)this.shoot(ev,alA,alD,'long');
        else{
          const car=pickW(alA,PROG_W),ch=alD.length?pickW(alD,CHAL_W):null;
          let at=st==='pass'?car.a.pas*.45+car.a.lec*.25+car.a.vit*.3:st==='solo'?car.a.dri*.55+car.a.vit*.3+car.a.fla*.15:st==='aer'?car.a.aer*.5+car.a.pas*.2+car.a.vit*.3:car.a.dri*.35+car.a.pas*.35+car.a.vit*.3;
          at*=.92+A.syn/100*.16;if(car.boost<15)at-=1.4;if(A.tac.tempo===2)at-=.35;if(A.tac.tempo===0)at+=.25;
          let df=ch?ch.a.def*.35+ch.a.lec*.35+ch.a.vit*.3:0;
          df*=this.z===0?[.88,1,1.12][D.tac.press]:[.97,1,1.03][D.tac.press];
          df*=.93+avg(alD.map(x=>x.a.rot))/20*.12;if(ch&&ch.boost<15)df-=1.2;
          const P=sig((at-df)/this.F.ecart+(this.z===0?.55:.05)+(alA.length-alD.length)*.6);
          if(rnd()<P){this.z++;const pass=st==='pass'||(st!=='solo'&&rnd()<.45);const mates=alA.filter(x=>x!==car);const to=pass&&mates.length?pick(mates):null;this.lp={pl:to?car:null,to};this.lt[ai]=car;car.st.sc+=4;
            ev.kind='prog';ev.side=ai;ev.act=to||car;
            ev.txt=to?pick([`${car.p.name} trouve ${to.p.name} d’une passe`,`Belle remise de ${car.p.name} pour ${to.p.name}`,`${car.p.name} centre vers ${to.p.name}`]):st==='aer'?`${car.p.name} lance une action aérienne`:pick([`${car.p.name} part en dribble`,`${car.p.name} remonte le ballon`,`${car.p.name} élimine ${ch?ch.p.name:'son vis-à-vis'}`]);
            if(this.z===2)ev.txt+=pick([', danger !',' dans la zone de tir','']);
            {const a=car.a,P=x=>Math.max(0,x);const w=to?{airpass:(st==='aer'?4:.5)+P(a.aer-9)*.28,wallpass:.9+P(a.aer-11)*.1,pass:2.2}:{dribble:.7+a.dri/10,flick:P(a.fla-9)*.24+P(a.dri-11)*.08,aerial:.35+P(a.aer-8)*.16+(st==='aer'?2:0),wall:.9,ceiling:a.aer>13&&a.fla>12?(a.aer+a.fla-24)*.12:0};
  let sm=0;for(const x in w)sm+=w[x];let r=this.vr()*sm;ev.sub=to?'pass':'dribble';for(const x in w){r-=w[x];if(r<=0){ev.sub=x;break}}}ev.from=car;ev.ch=ch;if(D.tac.boost===2&&alD.length&&rnd()<.14)ev.steal=pick(alD);
          }else{
            const press=(A.tac.press===2||A.tac.tempo===2)&&this.z>=1;
            this.poss=1-ai;this.z=this.z===0?2:1;this.ctr=press&&rnd()<.5;this.lp=null;this.lt=[null,null];if(ch)ch.st.sc+=8;
            ev.kind='lost';ev.side=1-ai;ev.act=ch;ev.txt=ch?pick([`${ch.p.name} récupère devant ${car.p.name}`,`Challenge gagné par ${ch.p.name}`,`${ch.p.name} coupe la trajectoire`]):`${car.p.name} perd le ballon`;
            if(this.ctr)ev.txt+=', contre-attaque !';ev.sub=rnd()<.35?'fifty':rnd()<.5?'intercept':'challenge';ev.from=car;ev.ctr=this.ctr;
          }
          if(A.tac.tempo===2)dur*=.82;else if(A.tac.tempo===0)dur*=1.2;
        }
      }else this.shoot(ev,alA,alD,null);
    }
    this.pt[this.poss]+=dur;this.t+=dur;this.n++;
    if(ev.goal>=0&&this.ot){this.done=true}
    else if(!this.ot&&this.t>=300){if(this.sc[0]===this.sc[1]){this.ot=true;this.kick=true;ev.txt+=(ev.txt?' · ':'')+'Égalité au buzzer, prolongation !';ev.ot=true}else{this.done=true;this.t=300}}
    if(this.t>900&&!this.done){this.done=true;this.sc[this.shots[0]>=this.shots[1]?0:1]++}
    ev.wasOT=this.ot&&!ev.ot;ev.buzzer=ev.goal>=0&&!ev.wasOT&&this.t>=300;ev.dur=dur;ev.poss=this.poss;ev.z=this.z;ev.sc=[...this.sc];ev.tEnd=Math.min(this.t,this.ot?this.t:300);
    if(ev.chg)ev.txt=ev.chg.map(f=>`Changement : ${f.in.p.name} remplace ${f.out.p.name}`).join(' · ')+' · '+ev.txt;
    layout(this,ev);return ev;
  }
  shoot(ev,alA,alD,kind){
    const ai=this.poss,A=this.s[ai],D=this.s[1-ai];
    const sh=A.tac.style==='aer'?alA.reduce((m,x)=>x.a.aer>m.a.aer&&rnd()<.6?x:m,pickW(alA,SHOT_W)):pickW(alA,SHOT_W);
    const aerial=kind!=='long'&&rnd()<(A.tac.style==='aer'?.45:.22);
    let xg=kind==='long'?.05:aerial?.18:.155;
    if(this.ctr)xg+=.07;
    const assist=this.lp&&this.lp.to===sh?this.lp.pl:null;if(assist)xg+=.04;
    let pDC=this.F.trou*(1.5-avg(alD.map(x=>x.a.rot))/20)*(1.25-D.syn/100*.5)*(D.tac.boost===2?1.2:1);if(alD.length<this.np)pDC+=.13*(this.np-alD.length)*3/this.np;
    const open=kind!=='long'&&(!alD.length||rnd()<pDC);
    const sk=aerial?sh.a.aer*.6+sh.a.fla*.2+sh.a.tir*.2:sh.a.tir*.6+sh.a.dri*.15+sh.a.sgf*.25;
    const kp=alD.length?alD.reduce((m,x)=>x.a.def+x.a.lec*.5>m.a.def+m.a.lec*.5?x:m,alD[0]):null;
    /* kp = la qualité de la défense (meilleur défenseur) ; l'arrêt revient au joueur placé, tiré selon le rôle et la défense (ticket #246). */
    const gard=()=>{if(alD.length<2)return kp;const w=alD.map(x=>(SAVE_W[x.role]||1)*x.a.def*(x===kp?1.2:1));let r=this.vr()*w.reduce((s,v)=>s+v,0);for(let i=0;i<alD.length;i++){r-=w[i];if(r<=0)return alD[i]}return kp};
    let pg;if(open||!kp)pg=clamp(.55*Math.exp((sk-10)/12),.3,.85);else{const kv=kp.a.def*.5+kp.a.lec*.3+kp.a.rot*.2-(kp.boost<10?1:0);pg=clamp(xg*Math.exp((sk-kv)/14),.02,.85)}
    sh.st.sc+=15;ev.side=ai;ev.act=sh;
    /* Stats façon RL (ticket #240) : un tir n'est compté que s'il est cadré (but ou arrêt), un arrêt seulement si le ballon allait entrer,
       et la passe décisive revient au dernier coéquipier qui a construit l'action. Ne change pas le score : seulement les stats. */
    if(rnd()<pg){this.sc[ai]++;sh.st.g++;sh.st.sh++;this.shots[ai]++;sh.st.sc+=100;
      const lt=this.lt[ai],mates=alA.filter(x=>x!==sh),bon=lt&&lt!==sh&&alA.includes(lt);const ast=assist||(mates.length&&rnd()<(bon?STAT_AST[0]:STAT_AST[1])*(this.np>=3?1:.8)?(bon?lt:pick(mates)):null);if(ast){ast.st.as++;ast.st.sc+=50}
      ev.kind='goal';ev.goal=ai;this.kick=true;this.z=1;
      ev.txt=open?`BUT ! ${sh.p.name} profite d’un trou dans la rotation`:kind==='long'?`BUT ! Frappe lointaine de ${sh.p.name}`:aerial?pick([`BUT ! ${sh.p.name} conclut en aérien`,`BUT ! Double touche de ${sh.p.name}`,`BUT ! ${sh.p.name} reprend de volée en l’air`]):pick([`BUT ! ${sh.p.name} trompe la défense`,`BUT ! Tir puissant de ${sh.p.name}`,`BUT ! ${sh.p.name} place le ballon au fond`]);
      if(ast)ev.txt+=` (passe de ${ast.p.name})`;
      ev.sub=open?'open':kind==='long'?'long':aerial?(sh.a.aer>14&&sh.a.fla>13&&rnd()<.3?'airdribble':rnd()<.15?'ceiling':pick(['aerial','double','redirect'])):(()=>{const a=sh.a,P=x=>Math.max(0,x),w={power:.4+a.tir/12,flick:.15+P(a.fla-10)*.25,placed:1,redirect:.3+P(a.aer-10)*.12,pinch:.35};let sm=0;for(const x in w)sm+=w[x];let r=rnd()*sm;for(const x in w){r-=w[x];if(r<=0)return x}return 'placed'})();ev.assist=ast;ev.xg=pg;ev.ctr=this.ctr;this.lt=[null,null];
    }else{
      ev.kind='save';
      const cadre=kp&&!open&&rnd()<(kind==='long'?STAT_CADRE*.6:STAT_CADRE);ev.cadre=!!cadre;
      if(cadre){const g=gard();g.st.sv++;g.st.sc+=50;sh.st.sh++;this.shots[ai]++;ev.txt=pick([`Arrêt de ${g.p.name} devant ${sh.p.name}`,`${g.p.name} sort le tir de ${sh.p.name}`,`Parade de ${g.p.name}`]);ev.keeper=g}
      else if(kp&&!open&&kind!=='long'&&rnd()<.5){const g=gard();g.st.sc+=15;ev.txt=pick([`${g.p.name} contre la frappe de ${sh.p.name}`,`Tir de ${sh.p.name} contré par ${g.p.name}`]);ev.keeper=g;ev.contre=true}
      else ev.txt=`${sh.p.name} manque le cadre`;
      if(kind==='long')ev.txt=`${sh.p.name} tente sa chance de loin, `+(cadre?`${ev.keeper.p.name} capte`:'à côté');
      if(rnd()<.22){this.z=2;ev.txt+=', le rebond reste chaud'}else{this.poss=1-ai;this.z=rnd()<.5?0:1;this.lt=[null,null]}
      ev.sub=cadre?(aerial?'airsave':pg>.42?'bigsave':pick(['save','block'])):ev.contre?'block':'miss';ev.shooter=sh;ev.reb=this.z===2&&this.poss===ai;ev.xg=pg;ev.long=kind==='long';ev.aer=aerial;
    }
    this.ctr=false;this.lp=null;
  }
}
/* 3v3 rotation spots (attack frame: +1 = opponent goal). Attack: 1st man on the ball, 2nd man supports offset to the far side, 3rd man holds midfield.
   Defence: 1st man shadows between ball and goal, 2nd man back post, 3rd man in net / last back. Low boost on a support role = rotate through a big pad behind the play. */
const BIGPADS=[[-.86,-.82],[-.86,.82],[.86,-.82],[.86,.82],[0,-.92],[0,.92]];
function rotSpot(att,k,bx,by,si,boost){const b=bx*si,side=by>=0?1:-1,cl=(v,a,c)=>Math.max(a,Math.min(c,v));let d,y;
  if(att){if(k===0){d=b-.05;y=by+.04}else if(k===1){d=b>.45?cl(b-.22,.25,.7):cl(b-.32,-.5,.6);y=b>.45?-side*cl(.25+Math.abs(by)*.2,.2,.5):-by*.55}else{d=cl(b-.72,-.82,b>.5?.05:-.15);y=by*.25}}
  else{if(k===0){d=b-.1;y=by*.85}else if(k===1){d=cl(b-.38,-.86,.25);y=-side*cl(.18+Math.abs(by)*.25,.15,.45)}else{d=b<-.25?-.9:cl(b-.62,-.88,-.25);y=b<-.25?by*.18:by*.3}}
  if(k>0&&boost!==undefined&&boost<25){let best=null,bd=9;for(const q of BIGPADS){const qa=q[0]*si;if(qa>b-.15)continue;const dd=Math.hypot(qa-d,q[1]-y);if(dd<bd&&dd<.75){bd=dd;best=q}}if(best){d=best[0]*si;y=best[1]*.98}}
  return [d*si,y]}
/* 6 places de voitures (0–2 bleus, 3–5 orange) même en 2c2 / 1c1 : les places vides restent cachées (absent). */
function fillPos(pos){for(let i=0;i<6;i++)if(!pos[i]){const t=i<3?0:1,si=t===0?1:-1;pos[i]={x:-si*.97,y:.9*si,vis:false,absent:true,team:t,name:'',boost:0}}return pos}
function layout(g,ev){
  const pos=[];let bx,by=clamp(gauss()*.35,-.85,.85);
  const s=g.poss===0?1:-1;
  if(ev.kind==='goal'){const ss=ev.goal===0?1:-1;bx=ss*1.04;by=clamp(gauss()*.12,-.2,.2)}
  else if(g.kick&&ev.kind!=='save'){bx=0;by=0}
  else{bx=s*[-.5,.08,.62][g.z];if(ev.kind==='save'&&g.z!==2)bx=-s*.82}
  ev.ball={x:bx,y:by};
  for(let i=0;i<2;i++){const si=i===0?1:-1;const al=g.s[i].pl;
    const order=al.slice().sort((a,b)=>(a===ev.act||a===ev.opp?-1:b===ev.act||b===ev.opp?1:0)||((a.role==='AN')-(b.role==='AN')));
    order.forEach((x,k)=>{const idx=al.indexOf(x);let px,py;
      if(ev.kind==='goal'||(g.kick&&ev.kind!=='save'&&ev.kind!=='goal')){px=-si*[.5,.75,.92][k];py=[.5*si,-.07*si,0][k]}
      else{const r=rotSpot(i===g.poss,k,bx,by,si,x.boost);px=r[0];py=r[1]}
      if(ev.kind==='goal'&&ev.goal===i&&k===0){px=si*.8;py=by}
      pos[i*3+idx]={x:clamp(px,-.97,.97),y:clamp(py+(rnd()-.5)*.1,-.92,.92),vis:x.demo<=g.t,team:i,name:x.p.name,boost:x.boost};});}
  ev.pos=fillPos(pos);
}
function sideFor(t,ctx){return mkSide(t,ctx)}
function playGame(ta,tb,ctx){const g=new Game(sideFor(ta,ctx),sideFor(tb,ctx));while(!g.done)g.step();postGame(g,ctx);return g}
function postGame(g,ctx){
  const win=g.sc[0]>g.sc[1]?0:1;let mvp=null;
  g.s.forEach((sd,i)=>sd.pl.concat(sd.sortis||[]).forEach(x=>{const p=x.p;p.ss.gp++;p.ss.g+=x.st.g;p.ss.as+=x.st.as;p.ss.sv+=x.st.sv;p.ss.sh+=x.st.sh;p.car.gp++;p.car.g+=x.st.g;p.fat=clamp(p.fat+.8*(1.3-p.a.end/20),0,100);
    x.rt=clamp(5.6+x.st.g*.8+x.st.as*.5+x.st.sv*.45+x.st.dm*.15+x.st.sh*.08+(i===win?.6:-.3),1,10);if(i===win&&(!mvp||x.st.sc>mvp.st.sc))mvp=x}));
  if(mvp)mvp.p.ss.mvp++;g.mvp=mvp;
  for(const sd of g.s){const ids=sd.pl.map(x=>x.p.id);for(const a of ids)for(const b of ids)if(a!==b)jr(sd.t,a).chem[b]=clamp((jr(sd.t,a).chem[b]??15)+.5,0,100)}
}
function simSeries(ta,tb,bo,ctx){let wa=0,wb=0;const games=[];const need=Math.ceil(bo/2);while(wa<need&&wb<need){const g=playGame(ta,tb,ctx);games.push([...g.sc]);if(g.sc[0]>g.sc[1])wa++;else wb++;aiAdjust(ta,g.sc[0]<g.sc[1]);aiAdjust(tb,g.sc[1]<g.sc[0])}seriesAfter(ta,tb,wa>wb);return {wa,wb,games}}
function aiAdjust(t,lost){if(dirige(t)||!lost||rnd()>.4)return;const k=pick(['tempo','press','demo','style']);if(k==='style')t.tac.style=pick(['pass','solo','mix','aer','long']);else t.tac[k]=ri(0,2)}
function seriesAfter(ta,tb,aWon){for(const [t,w] of [[ta,aWon],[tb,!aWon]]){for(const id of t.starters){const p=jr(t,id);p.mor=clamp(p.mor+(w?4:-3)-(p.tilt>14&&!w?2:0),5,100)}}
  if(MOTEUR.apresSerie)MOTEUR.apresSerie(ta,tb,aWon)}

