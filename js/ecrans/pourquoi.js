/* RL Manager · « Pourquoi on a perdu (ou gagné) » : 3 raisons lisibles après chaque manche (P3, ticket #317, pilier 2).
   Partie « ecrans » : voir docs/ORGANISATION.md. Lecture seule du moteur : on relit les événements de la manche (M.feed) et
   les compteurs de la partie (g.sc, g.dm, g.pt, statistiques des joueurs), sans aucun tirage ni changement du match.
   Chaque facteur donne un écart d en « buts à peu près » : positif = en faveur de votre équipe (côté 0), négatif = en faveur de l'adversaire.
   Après une défaite on montre les 3 facteurs les plus défavorables, après une victoire les 3 plus favorables, avec un conseil de tactique. */
function pqFacteurs(g,evs,tac){
  const nb=(f)=>evs.filter(f).length,but=(i,f)=>nb(e=>e&&e.kind==='goal'&&e.goal===i&&f(e));
  const F=[],ajoute=(k,i,d,pour,contre)=>F.push({k,i,d,pour,contre});
  // Rotation : buts marqués dans un trou de la rotation adverse
  const trou=[0,1].map(i=>but(i,e=>e.sub==='open'));
  ajoute('rot','swap',trou[0]-trou[1],
    `${trou[0]} but${trou[0]>1?'s':''} dans un trou de leur rotation. Votre équipe a su attaquer l’espace laissé derrière.`,
    `${trou[1]} but${trou[1]>1?'s':''} encaissé${trou[1]>1?'s':''} sur un trou dans votre rotation. ${tac.boost===2?'Le boost « Voleur » envoie vos joueurs loin de leur place : essayez « Équilibré ».':'Des joueurs bien placés (attribut Rotation) et une meilleure entente dans le trio réduisent ces trous.'}`);
  // Contre-attaques : nées d'une perte de balle quand l'équipe presse haut ou joue vite
  const ctr=[0,1].map(i=>but(i,e=>e.ctr));
  ajoute('ctr','arrow',ctr[0]-ctr[1],
    `${ctr[0]} but${ctr[0]>1?'s':''} en contre-attaque : leur pressing haut les a exposés.`,
    `${ctr[1]} but${ctr[1]>1?'s':''} encaissé${ctr[1]>1?'s':''} en contre-attaque. ${tac.press===2||tac.tempo===2?'Votre pression haute ou votre tempo rapide laisse des espaces quand vous perdez le ballon : baissez d’un cran.':'Leur pression a été punie par des pertes de balle dans votre camp.'}`);
  // Démos : nombre et buts marqués pendant que l'adversaire est en infériorité (une démo dure 4 s de jeu)
  const sup=[0,0];let dem=[-99,-99];for(const e of evs){if(!e)continue;if(e.kind==='demo')dem[e.side]=e.t;if(e.kind==='goal'&&e.t-dem[e.goal]<=4)sup[e.goal]++}
  ajoute('dem','target',(g.dm[0]-g.dm[1])*.18+sup[0]-sup[1],
    `${g.dm[0]} démos contre ${g.dm[1]}${sup[0]?`, dont ${sup[0]} transformée${sup[0]>1?'s':''} en but en supériorité numérique`:''}.`,
    `${g.dm[1]} démos subies contre ${g.dm[0]}${sup[1]?`, et ${sup[1]} but${sup[1]>1?'s':''} encaissé${sup[1]>1?'s':''} à ${g.np-1} contre ${g.np}`:''}. ${tac.demo===0?'Avec « Démos : Jamais », vous ne rendez pas les coups : passez en « Opportuniste ».':'Des joueurs plus rapides et plus lucides (Vitesse, Lecture du jeu) évitent mieux les démos.'}`);
  // Boost : réserve moyenne des voitures sur le terrain pendant la manche
  const bst=[0,1].map(i=>{let s=0,n=0;for(const e of evs){if(!e||!e.pos)continue;for(let k=i*3;k<i*3+3;k++){const p=e.pos[k];if(p&&p.vis&&!p.absent){s+=p.boost;n++}}}return n?s/n:0});
  ajoute('bst','bolt',(bst[0]-bst[1])/16,
    `Plus de boost en réserve (${Math.round(bst[0])} contre ${Math.round(bst[1])} en moyenne) : vos joueurs gagnaient les duels à pleine vitesse.`,
    `Moins de boost que l’adversaire (${Math.round(bst[0])} contre ${Math.round(bst[1])} en moyenne) : vos joueurs arrivaient à sec dans les duels. ${tac.boost===2?'Le boost « Voleur » coûte cher : essayez « Économe » ou « Équilibré ».':tac.boost===0?'Travaillez la gestion du boost à l’entraînement.':'Le réglage « Économe » consomme moins.'}`);
  // Duels : ballons récupérés au contact
  const rec=[0,1].map(i=>nb(e=>e&&e.kind==='lost'&&e.side===i&&e.act));
  ajoute('due','squad',(rec[0]-rec[1])/6,
    `Duels gagnés : ${rec[0]} ballons récupérés contre ${rec[1]}.`,
    `Duels perdus : l’adversaire a récupéré ${rec[1]} ballons contre ${rec[0]} pour vous. ${tac.press===0?'Une pression « Moyenne » vous ferait reprendre le ballon plus haut.':'Leurs défenseurs (Défense, Lecture du jeu) ont lu vos attaques.'}`);
  // Engagements : buts marqués juste après un engagement gagné
  let kw=[0,0],kb=[0,0],last=-1,dep=0;for(const e of evs){if(!e)continue;if(e.kind==='kick'){last=e.side;kw[e.side]++;dep=0;continue}dep++;if(e.kind==='goal'&&last===e.goal&&dep<=2)kb[e.goal]++}
  ajoute('eng','play',(kw[0]-kw[1])/8+kb[0]-kb[1],
    `Engagements gagnés ${kw[0]} contre ${kw[1]}${kb[0]?`, dont ${kb[0]} but${kb[0]>1?'s':''} dans la foulée`:''}.`,
    `Engagements perdus ${kw[0]} contre ${kw[1]}${kb[1]?`, et ${kb[1]} but${kb[1]>1?'s':''} encaissé${kb[1]>1?'s':''} juste après`:''}. ${tac.kick==='std'?'Essayez un kickoff « Cheat » ou « Fake ».':'Le joueur qui part au ballon doit être votre meilleur au kickoff et en vitesse.'}`);
  // Finition et arrêts : tirs cadrés transformés, arrêts des deux défenses
  const arr=[0,1].map(i=>g.s[i].pl.concat(g.s[i].sortis||[]).reduce((s,x)=>s+x.st.sv,0));
  ajoute('fin','target',(arr[0]-arr[1])*.35,
    `Votre défense a sorti ${arr[0]} arrêt${arr[0]>1?'s':''}, contre ${arr[1]} pour la leur.`,
    `Leur défense a sorti ${arr[1]} arrêt${arr[1]>1?'s':''} sur vos tirs cadrés (${arr[0]} pour la vôtre). ${tac.style==='long'?'Les tirs de loin sont faciles à arrêter : construisez davantage.':'Il manquait de la finition (Tir, Sang-froid) ou des occasions plus franches.'}`);
  // Possession
  const pos=g.pt[0]/Math.max(1,g.pt[0]+g.pt[1]);
  ajoute('pos','tac',(pos-.5)*6,
    `Le ballon était à vous ${Math.round(pos*100)} % du temps : vous avez imposé votre jeu.`,
    `L’adversaire a eu le ballon ${Math.round((1-pos)*100)} % du temps. ${tac.tempo===2?'Un tempo « Contrôlé » garde mieux le ballon.':'Vos joueurs le perdaient trop vite : le style « Passing plays » le fait mieux circuler.'}`);
  return F}
function pqRaisons(g,evs,tac){const gagne=g.sc[0]>g.sc[1],F=pqFacteurs(g,evs||[],tac||{});
  const tri=F.filter(f=>gagne?f.d>0:f.d<0).sort((a,b)=>gagne?b.d-a.d:a.d-b.d);
  // Toujours 3 lignes : si moins de 3 facteurs vont dans le sens du résultat, on complète par les plus marquants, présentés à part (« À corriger » après une victoire, « Point positif » après une défaite)
  for(const f of F.slice().sort((a,b)=>Math.abs(b.d)-Math.abs(a.d)))if(tri.length<3&&!tri.includes(f))tri.push(f);
  return {gagne,r:tri.slice(0,3).map(f=>({k:f.k,i:f.i,t:f.d>=0?f.pour:f.contre,bon:f.d>=0}))}}
function pqHtml(g,evs,tac){const {gagne,r}=pqRaisons(g,evs,tac);
  return `<div class="pq"><div class="ch">${ic(gagne?'star':'eye',18)}<h3>${gagne?'Pourquoi vous avez gagné':'Pourquoi vous avez perdu'}</h3></div><ol>${r.map(x=>`<li class="${x.bon?'bon':'mal'}"><span class="pq-i" aria-hidden="true">${ic(x.i,16)}</span><span>${x.bon!==gagne?`<b>${x.bon?'Point positif':'À corriger'} :</b> `:''}${esc(x.t)}</span></li>`).join('')}</ol></div>`}
