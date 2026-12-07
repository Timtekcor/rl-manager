/* RL Manager · Tutoriel guidé (#168).
   Au début d'une carrière, l'entraîneur du club fait visiter le jeu écran par écran : l'élément expliqué est mis en lumière,
   le reste de l'écran est assombri et bloqué ; certaines étapes demandent au joueur de cliquer lui-même.
   Au premier match, deux courtes séries de conseils (avant le match, pendant le direct).
   État : S.tuto = {e: étape en cours, fini: vrai/faux, vus: {pre, live}}. Les anciennes sauvegardes n'ont pas S.tuto :
   pas de tutoriel pour elles, sauf si le joueur clique « Revoir le tutoriel ».
   Scripts classiques : ce fichier est chargé avant js/ecran-match.js (qui démarre le jeu). */
const TUTO_COACH=()=>{const u=S&&S.user&&U(),c=u&&u.staff&&u.staff.coach&&S.staff[u.staff.coach];return c?{id:c.id,n:c.name}:{id:'tuto',n:'Votre entraîneur'}};
const TUTO_CARR=[
  {t:'Bienvenue au club',x:()=>{const u=U(),c=TUTO_COACH();return `${esc(S.man)}, je suis <b>${esc(c.n)}</b>, l’entraîneur de ${esc(u.name)}. Le premier Open commence dans deux semaines : je vous fais faire le tour du club. Ça prend deux minutes, et vous saurez tout ce qu’il faut pour bien démarrer.`},ok:'Suivez le guide',skip:'Je connais déjà le jeu'},
  {v:'home',sel:'.hdr .hstats .hs',tout:1,t:'Le tableau de bord',x:'Toujours en haut : la saison et la semaine en cours, le <b>budget</b> du club, sa réputation et vos points au classement. Surveillez le budget : s’il passe dans le rouge, le propriétaire s’inquiète.'},
  {v:'home',sel:'.hdr .go',t:'C’est vous qui faites avancer le temps',x:'Rien ne bouge tant que vous ne cliquez pas sur <b>Continuer</b> : chaque clic fait passer une semaine (entraînement, salaires, messages). Quand un match arrive, le bouton devient <b>Jouer le match</b>.'},
  {v:'home',sel:'.rubs',t:'Cinq rubriques',x:'Tout le club est rangé en cinq rubriques : Bureau, Équipe, Mercato, Saison et Club. Au clavier : <kbd>1</kbd> à <kbd>5</kbd> pour les rubriques, <kbd>Q</kbd> et <kbd>E</kbd> pour les onglets, <kbd>Échap</kbd> pour revenir.'},
  {v:'home',sel:'.b-hero',t:'Le Bureau',x:'Votre point de départ chaque semaine. En haut, le prochain rendez-vous du calendrier et la forme récente de l’équipe. Quand un match approche, vous y voyez vos chances de victoire.'},
  {v:'home',sel:'.b-traiter',t:'À traiter',x:'Ici s’affiche ce qui demande votre attention : un titulaire manquant, un joueur épuisé, un contrat qui se termine, une offre de transfert. Chaque carte a son bouton pour régler le problème. Quand c’est vide, vous pouvez continuer sereinement.'},
  {v:'home',sel:'.b-obj',t:'Le propriétaire vous juge',x:()=>`Il attend : <b>« ${esc(S.board.obj.text)} »</b>. Sa confiance (${Math.round(S.board.conf)} %) monte quand vous gagnez un tournoi ou finissez dans les quatre premiers, baisse chaque semaine où le budget est dans le rouge, et se joue surtout en fin de saison sur cet objectif. Sous 15 %, vous êtes licencié.`},
  {sel:'.rubs button:nth-child(2)',t:'À vous : ouvrez l’Équipe',x:'Cliquez sur la rubrique <b>Équipe</b> (ou appuyez sur <kbd>2</kbd>).',faire:()=>rubDe(UI.tab)[0]==='equipe'},
  {v:'squad',sel:'.gx',t:'Le Garage : vos joueurs',x:'Chaque joueur a une note globale, un rôle et des attributs (méca, aérien, tir, défense, collectif, mental). Le <b>moral</b> et la <b>fraîcheur</b> changent chaque semaine. Cliquez sur un joueur pour ouvrir sa fiche complète.'},
  {v:'squad',sel:'main .grid.g21',t:'La synergie du trio',x:'Seuls trois titulaires jouent les matchs. Leur <b>synergie</b> compte autant que leur niveau : elle monte avec les scrims et baisse à chaque changement de joueur. Évitez de changer de trio toutes les semaines.'},
  {sel:'.sous-o [data-v="tac"]',t:'À vous : la tactique',x:'Ouvrez l’onglet <b>Tactique</b> (ou appuyez sur <kbd>E</kbd>).',faire:()=>UI.tab==='tac'},
  {v:'tac',sel:'.tx',t:'Trio et plan de jeu',x:'Choisissez vos trois titulaires et leur rôle, puis le plan de jeu : tempo, pressing, gestion du boost, style. Il n’y a pas de réglage parfait : adaptez-vous à l’adversaire avant chaque match.'},
  {v:'train',sel:'.days',t:'L’entraînement de la semaine',x:'Un programme jour par jour. Les <b>scrims</b> soudent le trio, la méca et les ranked font progresser, la VOD review travaille la lecture du jeu, le <b>repos</b> efface la fatigue. Trop de charge et vos joueurs arrivent épuisés au match.'},
  {v:'train',sel:'main .grid.g21',t:'Objectifs individuels',x:'Donnez à chaque joueur un attribut à travailler : il progresse plus vite dessus. Le staff (entraîneur, adjoint, analyste, psy) accélère aussi la progression.'},
  {v:'rec',sel:'main .rx',t:'Le Mercato',x:'Cherchez des joueurs par région, rôle ou âge. Tant qu’un <b>recruteur</b> ne les a pas observés, leurs notes restent floues. Les fenêtres de mercato (intersaison, mi-saison) sont le moment où tous les clubs recrutent ; gardez de quoi payer les salaires.'},
  {v:'comp',sel:'main .cx-next',t:'La saison',x:'Six Opens, deux Majors, deux Opens en 2c2 et 1c1, puis le Mondial. Chaque tournoi rapporte des points au classement et de l’argent ; les meilleurs se qualifient pour les grands rendez-vous.'},
  {v:'fin',sel:'main .kpis',t:'Les finances',x:'Chaque mois, les salaires, le staff et les frais sortent ; les sponsors et les gains de match rentrent. Un budget sain vous permet de recruter et d’améliorer vos joueurs.'},
  {t:'Le jour du match',x:'Quand un match arrive, cliquez sur <b>Jouer le match</b> puis <b>Préparer le match</b> : vous lisez le rapport de l’analyste et ajustez vos consignes. Ensuite, regardez la manche en 3D ou simulez la série. Je vous redonnerai quelques conseils le jour J.'},
  {v:'home',sel:'.b-guide',t:'Vos premières missions',x:'Ces missions restent sur le Bureau pour vous guider pendant les premières semaines. Vous pourrez revoir ce tutoriel à tout moment dans <b>Club › Sauvegarde</b>.'},
  {v:'home',sel:'.hdr .go',t:'À vous de jouer !',x:()=>`Réglez ce que vous voulez, puis cliquez sur <b>Continuer</b> pour lancer la première semaine. Bonne chance, ${esc(S.man)} !`,ok:'Terminer'}
];
const TUTO_PRE=[
  {sel:'#side',t:'Avant le match',x:'L’analyste résume l’adversaire : son niveau, son style, ses joueurs clés. Plus vous l’avez observé, plus le rapport est précis. En dessous, <b>vos consignes</b> pour ce match.'},
  {sel:'#ctl',t:'Regarder ou simuler',x:()=>`Regardez la manche en direct en 3D, ou simulez toute la série d’un coup. Cette série se joue au meilleur des ${M.bo} manches : la première équipe à ${Math.ceil(M.bo/2)} victoires l’emporte.`,ok:'Compris'}
];
const TUTO_LIVE=[
  {sel:'#ctl',t:'Pendant le direct',x:'Changez de caméra, accélérez ×2 ou ×4, ou finissez la manche d’un coup. Entre deux manches, vous pourrez revoir vos consignes avant de relancer.',ok:'Compris'}
];
/* Quelle série de conseils est active maintenant ? */
function tutoActif(){const T=S&&S.tuto;if(!T||UI.menu||!S.user||S.chomage||$('#modal').innerHTML)return null;
  if(UI.tab==='match'){if(!T.fini)return null;const st=M.stage,k=st==='pre'?'pre':st==='live'?'live':null;const V=T.vus||(T.vus={});if(!k||V[k]===true)return null;
    const L=k==='pre'?TUTO_PRE:TUTO_LIVE,i=V[k]||0;return i<L.length?{k,L,i}:null}
  if(T.fini)return null;return {k:'carr',L:TUTO_CARR,i:Math.min(T.e||0,TUTO_CARR.length-1)}}
const tutoCible=s=>s&&s.sel?document.querySelector(s.sel):null;
let TUTO_NAV=0;
/* Appelée après chaque affichage : montre ou cache la bulle, ouvre le bon écran, valide les étapes « à vous ». */
function tutoMaj(){const a=tutoActif();let el=$('#tuto');
  if(!a){if(el)el.remove();document.body.classList.remove('tuto-on');return}
  const s=a.L[a.i];
  if(s.faire&&s.faire()){tutoAller(1);return}
  if(s.v&&UI.tab!==s.v){if(TUTO_NAV++<3){allerA(s.v);return}}TUTO_NAV=0;
  if(!el){el=document.createElement('div');el.id='tuto';document.body.appendChild(el)}
  document.body.classList.add('tuto-on');
  const c=TUTO_COACH(),u=U(),x=typeof s.x==='function'?s.x():s.x,der=a.i===a.L.length-1;
  el.className=s.faire?'agir':'';
  el.innerHTML=`<div class="tuto-v"></div><div class="tuto-v"></div><div class="tuto-v"></div><div class="tuto-v"></div><div class="tuto-spot"></div>
  <div class="tuto-bulle" role="dialog" aria-modal="true" aria-labelledby="tuto-t" aria-describedby="tuto-x"><div class="tuto-tete">${face(c.id,u.col,52,true)}<div><div class="tiny mute">${esc(c.n)} · entraîneur</div><h3 id="tuto-t">${s.t}</h3></div></div>
  <p id="tuto-x">${x}</p>
  ${a.k==='carr'?`<div class="tuto-prog" aria-label="Étape ${a.i+1} sur ${a.L.length}"><i style="width:${(a.i+1)/a.L.length*100}%"></i></div>`:''}
  <div class="row tuto-bt">${s.skip||a.k!=='carr'||der?'':`<button type="button" class="btn g s" data-t="passer">Passer le tutoriel</button>`}${s.skip?`<button type="button" class="btn g s" data-t="passer">${s.skip}</button>`:''}<span class="sp"></span>${a.i>0&&a.k==='carr'?`<button type="button" class="btn g s" data-t="prec" aria-label="Étape précédente">←</button>`:''}${s.faire?`<span class="tuto-agir">${ic('arrow',16)} À vous</span>`:`<button type="button" class="go" data-t="suiv">${s.ok||'Suivant'} ${der?'':ic('arrow',16)}</button>`}</div></div>`;
  const t=tutoCible(s);if(t){const r=t.getBoundingClientRect(),hb=tutoHaut(t);if(r.top<hb+8||r.bottom>innerHeight-20)scrollBy(0,r.height>innerHeight-hb-40?r.top-hb-16:(r.top+r.bottom)/2-(hb+innerHeight)/2)}
  tutoPlacer();const b=el.querySelector('[data-t=suiv]');if(b)b.focus({preventScroll:true})}
/* Bas des bandeaux collés en haut (en-tête, rubriques) : le halo ne passe jamais dessous, sauf pour expliquer ces bandeaux. */
function tutoHaut(t){let h=0;for(const e of document.querySelectorAll('.hdr,.rubs')){if(e.contains(t))return 0;const p=getComputedStyle(e).position;if(p==='sticky'||p==='fixed')h=Math.max(h,e.getBoundingClientRect().bottom)}return h}
/* Met la lumière sur l'élément expliqué et place la bulle à côté (dessous, dessus, ou en bas sur téléphone). */
function tutoPlacer(){const el=$('#tuto'),a=tutoActif();if(!el||!a)return;const s=a.L[a.i],t=tutoCible(s);
  const V=el.querySelectorAll('.tuto-v'),sp=el.querySelector('.tuto-spot'),bu=el.querySelector('.tuto-bulle');
  const W=innerWidth,H=innerHeight,set=(e,x,y,w,h)=>Object.assign(e.style,{left:x+'px',top:y+'px',width:Math.max(0,w)+'px',height:Math.max(0,h)+'px'});
  if(!t||!t.getClientRects().length){set(V[0],0,0,W,H);[1,2,3].forEach(i=>set(V[i],0,0,0,0));sp.style.display='none';bu.className='tuto-bulle centre';bu.style.left=bu.style.top='';return}
  let r=t.getBoundingClientRect();if(s.tout){const L=[...document.querySelectorAll(s.sel)].map(e=>e.getBoundingClientRect()).filter(q=>q.width&&q.height);r={left:Math.min(...L.map(q=>q.left)),top:Math.min(...L.map(q=>q.top)),right:Math.max(...L.map(q=>q.right)),bottom:Math.max(...L.map(q=>q.bottom))}}
  const m=8,x0=Math.max(0,r.left-m),y0=Math.max(tutoHaut(t),r.top-m),x1=Math.min(W,r.right+m),y1=Math.min(H,r.bottom+m);
  set(V[0],0,0,W,y0);set(V[1],0,y1,W,H-y1);set(V[2],0,y0,x0,y1-y0);set(V[3],x1,y0,W-x1,y1-y0);
  sp.style.display='';set(sp,x0,y0,x1-x0,y1-y0);
  bu.className='tuto-bulle';const bw=bu.offsetWidth,bh=bu.offsetHeight;
  if(W<640){bu.classList.add('bas');bu.style.left=bu.style.top='';return}
  let top=y1+14<=H-bh-12?y1+14:y0-bh-14>=12?y0-bh-14:Math.max(12,Math.min(H-bh-12,(y0+y1)/2-bh/2));
  let left=Math.max(12,Math.min(W-bw-12,(x0+x1)/2-bw/2));
  if(top<y1&&top+bh>y0){const dr=W-x1,dl=x0;left=dr>=bw+28?x1+14:dl>=bw+28?x0-bw-14:left}
  bu.style.left=left+'px';bu.style.top=top+'px'}
function tutoAller(d){const a=tutoActif();if(!a)return;const T=S.tuto;
  if(a.k==='carr'){let i=a.i+d;if(d<0)while(i>0&&TUTO_CARR[i].faire)i--;if(i>=TUTO_CARR.length){T.fini=true;T.e=0}else T.e=Math.max(0,i)}
  else{const i=a.i+d;(T.vus=T.vus||{})[a.k]=i>=a.L.length?true:Math.max(0,i)}
  save();const n=a.k==='carr'&&!T.fini?TUTO_CARR[T.e]:null;if(n&&n.v&&UI.tab!==n.v)allerA(n.v);else tutoMaj()}
function tutoPasser(){const T=S.tuto;if(!T)return;T.fini=true;T.e=0;save();tutoMaj();toast('Tutoriel passé. Vous pourrez le revoir dans Club › Sauvegarde.')}
function tutoRevoir(){S.tuto={e:0,fini:false,vus:{}};UI.menu=null;save();allerA('home');tutoMaj()}
document.addEventListener('click',e=>{const b=e.target.closest('[data-t]');if(!b)return;const k=b.dataset.t;
  if(k==='suiv')tutoAller(1);else if(k==='prec')tutoAller(-1);else if(k==='passer')tutoPasser();else if(k==='revoir')tutoRevoir()});
/* Clavier pendant le tutoriel : Entrée ou → pour continuer, ← pour revenir. Les autres raccourcis sont coupés,
   sauf pendant une étape « à vous » où le joueur peut utiliser les touches du jeu. */
document.addEventListener('keydown',e=>{const el=$('#tuto');if(!el||!tutoActif())return;const s=tutoActif();const st=s.L[s.i];
  if(st.faire){if(e.key==='Escape')e.stopImmediatePropagation();return}
  if(e.key==='Tab'){const f=[...el.querySelectorAll('button')];if(!f.length)return;const i=f.indexOf(document.activeElement);e.preventDefault();f[(i+(e.shiftKey?-1:1)+f.length)%f.length].focus();e.stopImmediatePropagation();return}
  if(e.key==='Enter'&&document.activeElement&&el.contains(document.activeElement))return;
  if(e.key==='Enter'||e.key==='ArrowRight'){e.preventDefault();tutoAller(1)}else if(e.key==='ArrowLeft'&&s.k==='carr'){e.preventDefault();tutoAller(-1)}
  e.stopImmediatePropagation()},true);
addEventListener('resize',tutoPlacer);addEventListener('scroll',tutoPlacer,{passive:true});
