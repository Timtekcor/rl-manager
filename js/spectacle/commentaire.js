/* RL Manager · Commentaire écrit façon caster (répliques originales).
   Partie « spectacle » : voir docs/ORGANISATION.md. Scripts classiques chargés dans l'ordre par index.html. */
/* ---------- caster commentary (original lines, broadcast style) ---------- */
const PK=a=>a[Math.floor(Math.random()*a.length)];
function castLines(g,ev){const out=[],C=t=>out.push({c:0,txt:t}),A=t=>out.push({c:1,txt:t});
  if(!g.cx)g.cx={sh:[0,0],last:-1,quiet:0,min1:false,s30:false,gp:{}};const cx=g.cx;
  const N=x=>x&&x.p?x.p.name:'',T=i=>g.s[i].t.name,Ts=i=>g.s[i].t.short;
  const s=ev.side,o=1-s,a=ev.act,sc=ev.sc,left=300-ev.tEnd,sub=ev.sub||'';
  const scoreTxt=`${sc[0]}–${sc[1]}`;
  if(ev.chg)for(const f of ev.chg)C(PK([`Changement chez ${Ts(f.side)} : ${N(f.in)} entre à la place de ${N(f.out)}.`,`${T(f.side)} fait tourner : ${N(f.out)} sort, ${N(f.in)} prend sa place.`]));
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
