/* RL Manager · Mode Cartes : coupe du week-end et draft.
   Partie « cartes » : voir docs/ORGANISATION.md. Scripts classiques chargés dans l'ordre par index.html. */
/* ---------- coupe du week-end (étape 10, comme la compétition du week-end des modes à cartes) ----------
   Qualification : 2 points par victoire de division (12 au plus). Entrée : 6 points, du vendredi au lundi 8 h UTC (9 h à Paris
   en hiver), une campagne par week-end. 10 matchs au plus ; l'adversaire dépend de votre division et de votre forme
   (victoires − défaites). Récompense selon le nombre de victoires, donnée au 10e match ou à la fermeture de la coupe.
   Pas de serveur pour l'instant : tout est calculé dans le navigateur, comme les divisions. */
const CQ={gain:2,max:12,prix:6,n:10,ouv:864e5,ferm:4*864e5};
const CCUP=[[0,400,[]],[2,1000,[]],[3,1500,['argent']],[5,3000,['or']],[7,5000,['premium']],[9,7000,['premium','coupe']],[10,10000,['premium','legende']]];
const cCupRec=v=>{let r=CCUP[0];for(const x of CCUP)if(v>=x[0])r=x;return {v,cr:r[1],pk:r[2].slice()}};
const cCupTxt=r=>[r.cr.toLocaleString('fr-FR')+' cr',...r.pk.map(x=>cPk(x).n)].join(' + ');
function cCupOuv(t){const o=(t-CWK0)%CWKMS;return o>=CQ.ouv&&o<CQ.ferm}
function cCupFin(){const c=CS.cup;if(!c||c.fin)return [];const r=cCupRec(c.v);c.fin=1;c.rec=r;CS.cr+=r.cr;CS.sac.push(...r.pk);
  return [`Coupe terminée avec ${c.v} victoire${c.v>1?'s':''} : ${cCupTxt(r)}${r.pk.length?' (packs dans l’onglet Packs)':''}.`]}
function cCupTick(){const c=CS.cup,t=cNow(),wk=cWk(t);if(!c)return [];if(!c.fin&&(c.wk!==wk||!cCupOuv(t)))return cCupFin();if(c.fin&&c.wk!==wk){CS.cup=null;cSave()}return []}
function cCupEntrer(){const t=cNow(),wk=cWk(t);cTick();if(!cCupOuv(t)||(CS.cup&&CS.cup.wk===wk)||(CS.qual||0)<CQ.prix)return;
  CS.qual-=CQ.prix;CS.cup={wk,v:0,d:0,adv:null};cSave();render()}
const cCupDiv=c=>clamp(CS.div-1-(c.v-c.d),0,10);
function cCupAdv(){const c=CS.cup;if(!c||c.fin)return null;const dv=cCupDiv(c);if(!c.adv){c.adv=cAdv(dv);cSave()}
  /* une équipe publiée par un autre manager remplace celle de l'ordinateur quand il y en a une (jouée par l'ordinateur) */
  if(!c.adv.enligne&&!c.essai&&typeof elAdversaire==='function'&&typeof EL!=='undefined'&&EL.etat==='on'){c.essai=1;const a=c.adv;
    elAdversaire(dv).then(o=>{if(o&&CS.cup===c&&c.adv===a&&!c.fin){c.adv=o;cSave();if(UI.menu==='multi'&&CX.tab==='jouer'&&CX.view==='hub')render()}})}
  return c.adv}
function cVCoupe(){const t=cNow(),wk=cWk(t),c=CS.cup&&CS.cup.wk===wk?CS.cup:null,ouv=cCupOuv(t),q=CS.qual||0;
  const w0=CWK0+wk*CWKMS,date=x=>new Date(x).toLocaleString('fr-FR',{weekday:'long',hour:'2-digit',minute:'2-digit'});
  const prochaine=ouv?w0+CQ.ferm:(t-w0<CQ.ouv?w0+CQ.ouv:w0+CWKMS+CQ.ouv);
  const ech=CCUP.map(([v,cr,pk])=>{const on=c&&c.v>=v;return `<li class="${on?'on':''}"><b>${v}</b><span>${cCupTxt({cr,pk})}</span></li>`}).join('');
  let corps;
  if(c&&!c.fin){const a=cCupAdv(),as=cAdvSide(a),an=Math.round(avg(as.ps.map(p=>p.o))),suiv=CCUP.find(x=>x[0]>c.v);
    corps=`<h2>${c.v} V – ${c.d} D <span class="small mute">match ${c.v+c.d+1}/${CQ.n}</span></h2>
    <div class="kx-cupm" aria-label="${c.v} victoires, ${c.d} défaites">${[...Array(CQ.n)].map((_,i)=>`<i class="${i<c.v?'v':i<c.v+c.d?'d':''}"></i>`).join('')}</div>
    <p class="small">${suiv?`Prochaine récompense à ${suiv[0]} victoires : <b>${cCupTxt({cr:suiv[1],pk:suiv[2]})}</b>.`:'Récompense maximale atteinte !'} <span class="mute">Ferme ${date(w0+CQ.ferm)}.</span></p>
    <div class="kx-vs"><div><div class="tiny mute">Vous</div><b class="d">${cEquipe().note||'–'}</b></div><span class="kx-vsx">VS</span><div><div class="tiny mute">${esc(a.name)}${a.enligne?' <span class="kx-enl">manager en ligne</span>':''}</div><b class="d">${an}</b><span class="tiny mute">${cDivN(cCupDiv(c))} · ${esc(CSTY.find(x=>x[0]===a.sty)[1])}</span></div></div>
    <div class="row"><button class="go" data-x="coupe" data-v="jouer">${ic('play',18)} Jouer le match de coupe</button><button class="btn g" data-x="coupe" data-v="direct">Résultat direct</button></div>`}
  else if(c){corps=`<h2>Coupe terminée : ${c.v} victoire${c.v>1?'s':''}</h2><p class="small">${ic('star',16)} Récompense reçue : <b>${cCupTxt(c.rec)}</b>.</p><p class="small mute">Prochaine coupe ${date(w0+CWKMS+CQ.ouv)}. Qualifiez-vous en gagnant des matchs de division.</p>`}
  else{const ok=q>=CQ.prix,manque=Math.ceil((CQ.prix-q)/CQ.gain);
    corps=`<h2>${ouv?'Ouverte':'Fermée'} <span class="small mute">${ouv?'jusqu’à '+date(prochaine):'ouvre '+date(prochaine)}</span></h2>
    <div class="kx-sem"><div class="row" style="justify-content:space-between"><b>Qualification : ${q}/${CQ.prix} points</b><span class="tiny mute">${CQ.gain} points par victoire de division</span></div><div class="kx-semb"><i style="width:${Math.min(100,q/CQ.prix*100)}%"></i><span style="left:100%" class="${ok?'on':''}">${CQ.prix}</span></div></div>
    ${ouv&&ok?`<button class="go" data-x="coupe" data-v="entrer">${ic('star',18)} Entrer dans la coupe (${CQ.prix} points)</button>`:`<p class="small mute">${ok?'Vous êtes qualifié : revenez dès l’ouverture.':`Encore ${manque} victoire${manque>1?'s':''} de division pour vous qualifier.`}</p>`}`}
  return `<section class="kx-box kx-cup"><div class="ctag cy">Coupe du week-end</div>${corps}
  <p class="tiny mute" style="margin-top:12px">Du vendredi au lundi, ${CQ.n} matchs au plus, une coupe par week-end. Plus vous gagnez, plus les adversaires sont forts.</p>
  <ol class="kx-cupr" aria-label="Récompenses selon les victoires">${ech}</ol></section>`}
/* ---------- draft (étape 11) ----------
   On paie l'entrée, on choisit un joueur parmi 5 pour chaque poste (Attaque, Soutien, Défense) puis un entraîneur parmi 4,
   et on joue jusqu'à 4 matchs à élimination contre des équipes de plus en plus fortes. L'équipe de draft disparaît à la fin :
   ses cartes ne vont pas dans la collection. Récompense selon le nombre de victoires. */
const CDR={prix:1500,n:4,tours:['Huitième de finale','Quart de finale','Demi-finale','Finale'],ordre:[1,0,2,'co'],ecart:[-5,-2,1,4],
  rec:[[0,300,[]],[1,800,[]],[2,1500,['argent']],[3,2500,['or']],[4,4000,['premium']]]};
const cDraftRec=v=>{const r=CDR.rec[Math.min(v,CDR.n)];return {v,cr:r[1],pk:r[2].slice()}};
/* 5 joueurs du poste i (ou 4 entraîneurs), surtout Or, parfois une spéciale ; jamais deux fois le même joueur */
function cDraftCh(x){const d=CS.draft,P=cPool(),pris=new Set(d.c.filter(Boolean).map(c=>c.k));return cR(()=>{const out=[];
  if(x==='co'){const l=P.st.filter(s=>s.role==='coach'),fort=l.filter(s=>s.o>=70);for(let i=0;i<20&&out.length<4;i++){const s=pick(rnd()<.6&&fort.length?fort:l);if(!out.some(c=>c.k===s.k))out.push({t:'s',k:s.k,v:''})}return out}
  const l=P.pl.filter(p=>CPOS[x].r.includes(p.role)&&!pris.has(p.k));
  for(let i=0;i<40&&out.length<5;i++){const tr=cTire({argent:15,or:55,rare:30}),lo=TIERLO[tr],hi=TIERHI[tr],m=l.filter(p=>p.o>=lo&&p.o<=hi&&!out.some(c=>c.k===p.k));if(!m.length)continue;
    const b=pick(m);let v='';if(rnd()<.1){const y=rnd();v=y<.7?'feu':y<.95||b.o<82?'mondial':'legende'}out.push({t:'p',k:b.k,v})}return out})}
function cDraftSide(){const d=CS.draft,ps=d.c.map(cP),co=d.co&&cS(d.co),cn=co?co.nat:null;
  return {name:(PROF.ps||'Draft').slice(0,16),short:(PROF.ps||'DRFT').slice(0,4).toUpperCase(),col:['#ffb21f','#5a2a00'],ps,sk:{coach:co?co.skill:8,assistant:12,analyst:12,psy:12},sty:CS.sty,cn}}
function cDraftEntrer(){if(CS.draft&&CS.draft.etape!=='fin'){cDraftModal();return}if(CS.cr<CDR.prix){toast(`Il faut ${CDR.prix.toLocaleString('fr-FR')} crédits pour entrer dans la draft.`);return}
  CS.cr-=CDR.prix;CS.draft={etape:'choix',n:0,c:[null,null,null],co:null,v:0,adv:null};CS.draft.ch=cDraftCh(CDR.ordre[0]);cSave();cDraftModal()}
function cDraftPrendre(j){const d=CS.draft;if(!d||d.etape!=='choix'||!d.ch[j])return;const x=CDR.ordre[d.n];if(x==='co')d.co=d.ch[j];else d.c[x]=d.ch[j];d.n++;
  if(d.n>=CDR.ordre.length){d.etape='jeu';d.ch=[];cSave();modal('');render();toast('Équipe de draft prête : place au huitième de finale !');return}
  d.ch=cDraftCh(CDR.ordre[d.n]);cSave();cDraftModal()}
function cDraftModal(){const d=CS.draft;if(!d||d.etape!=='choix')return;const x=CDR.ordre[d.n],co=x==='co',cn=co?null:(d.co?cS(d.co).nat:null);
  const prev=c=>{if(co)return '';const q=d.c.map(y=>y?cP(y):null);q[x]=cP(c);const v=cChimie(q,cn)[x].v;return `<div class="kx-pos">${cDia(v)}</div>`};
  const deja=[1,0,2].map(i=>d.c[i]?carteHtml(d.c[i],'s'):`<div class="kx-dvide">${CPOS[i].n}</div>`).join('')+(d.co?carteHtml(d.co,'s'):'<div class="kx-dvide">Entraîneur</div>');
  modal(`<div class="kx-choix kx-draft"><div class="row" style="justify-content:space-between"><h2>Draft · ${co?'Entraîneur':CPOS[x].n} <span class="small mute">choix ${d.n+1}/${CDR.ordre.length}${co?'':' ('+CPOS[x].r.join(', ')+')'}</span></h2><button class="btn g s" data-a="close">Plus tard</button></div>
  <p class="small mute">${co?'L’entraîneur donne +1 de chimie aux joueurs de son pays et renforce toute l’équipe.':'Choisissez un joueur : il joue à ce poste. Les losanges montrent sa chimie avec votre équipe actuelle.'}</p>
  <div class="kx-grid">${d.ch.map((c,j)=>`<div class="kx-gc">${carteHtml(c,'m',`data-x="dpick" data-v="${j}" role="button" tabindex="0"`)}${prev(c)}</div>`).join('')}</div>
  <div class="kx-dteam"><span class="tiny mute">Votre équipe</span><div class="row">${deja}</div></div></div>`)}
function cDraftAdv(){const d=CS.draft;if(!d||d.etape!=='jeu')return null;if(!d.adv){const no=Math.round(avg(d.c.map(c=>cP(c).o))),tg=no+CDR.ecart[d.v];d.adv=cAdv(clamp(Math.round(10-(tg-56)/3.6),0,10));cSave()}return d.adv}
function cDraftFin(){const d=CS.draft;if(!d||d.etape==='fin')return [];const r=cDraftRec(d.v);d.etape='fin';d.rec=r;CS.cr+=r.cr;CS.sac.push(...r.pk);
  return [`Draft terminée : ${d.v} victoire${d.v>1?'s':''}, ${cCupTxt(r)}${r.pk.length?' (packs dans l’onglet Packs)':''}.`]}
function cVDraft(){const d=CS.draft,ech=CDR.rec.map(([v,cr,pk])=>`<li class="${d&&d.etape!=='choix'&&d.v>=v&&(d.etape==='fin'||v<=d.v)?'on':''}"><b>${v}</b><span>${cCupTxt({cr,pk})}</span></li>`).join('');let corps;
  if(d&&d.etape==='jeu'){const a=cDraftAdv(),as=cAdvSide(a),an=Math.round(avg(as.ps.map(p=>p.o))),me=cDraftSide(),ch=cChimie(me.ps,me.cn);
    corps=`<h2>${CDR.tours[d.v]} <span class="small mute">${d.v} victoire${d.v>1?'s':''}</span></h2>
    <div class="kx-cupm kx-drm">${CDR.tours.map((t,i)=>`<i class="${i<d.v?'v':''}" title="${t}"></i>`).join('')}</div>
    <div class="kx-adv">${[1,0,2].map(i=>carteHtml(d.c[i],'s')).join('')}</div>
    <div class="kx-vs"><div><div class="tiny mute">Draft</div><b class="d">${Math.round(avg(me.ps.map(p=>p.o)))}</b><span class="tiny mute">chimie ${cChTot(ch)}/9</span></div><span class="kx-vsx">VS</span><div><div class="tiny mute">${esc(a.name)}</div><b class="d">${an}</b><span class="tiny mute">${esc(CSTY.find(x=>x[0]===a.sty)[1])}</span></div></div>
    <div class="row"><button class="go" data-x="draft" data-v="jouer">${ic('play',18)} Jouer ${CDR.tours[d.v].toLowerCase()}</button><button class="btn g" data-x="draft" data-v="direct">Résultat direct</button></div>`}
  else if(d&&d.etape==='choix')corps=`<h2>Draft en cours <span class="small mute">choix ${d.n+1}/${CDR.ordre.length}</span></h2><button class="go" data-x="draft" data-v="entrer">${ic('swap',18)} Reprendre la draft</button>`;
  else corps=`${d&&d.etape==='fin'?`<h2>Draft terminée : ${d.v} victoire${d.v>1?'s':''}</h2><p class="small">${ic('star',16)} Récompense reçue : <b>${cCupTxt(d.rec)}</b>.</p>`:'<h2>Une équipe d’un soir</h2>'}
    <p class="small mute">Choisissez un joueur parmi 5 pour chaque poste et un entraîneur parmi 4, puis jouez jusqu’à 4 matchs à élimination. L’équipe de draft disparaît à la fin : vos cartes ne bougent pas.</p>
    <button class="go" data-x="draft" data-v="entrer">${ic('swap',18)} ${d?'Nouvelle draft':'Entrer dans la draft'} (${CDR.prix.toLocaleString('fr-FR')} cr)</button>`;
  return `<section class="kx-box kx-cup kx-dr"><div class="ctag cy">Draft</div>${corps}<ol class="kx-cupr" aria-label="Récompenses selon les victoires" style="margin-top:12px">${ech}</ol></section>`}
function cVJouer(){const e=cEquipe();if(!CS.adv)CS.adv=cAdv(CS.div),cSave();if(typeof elJouer==='function')elJouer();const a=CS.adv,as=cAdvSide(a),an=Math.round(avg(as.ps.map(p=>p.o)));
  const d=CS.div,pal=d>0?[...Array(CPAL)].map((_,i)=>`<span class="kx-pal${i<=CS.pal?' on':''}${i===0?' cp':''}" title="${i===0?'Point de contrôle':'Palier '+(i+1)}">${i===0?ic('lock',13):''}</span>`).join('')+`<span class="kx-pal up" title="Montée">${ic('arrow',14)}</span>`:'';
  const wk=cWk(cNow()),nx=CWK0+(wk+1)*CWKMS,rest=nx-cNow(),rj=Math.floor(rest/864e5),rh=Math.floor(rest%864e5/36e5),sw=wk-CS.sais*CSAIS+1;
  const rb=cRecDe(d,false),rt=cRecDe(d,true),rtxt=r=>`${r.cr.toLocaleString('fr-FR')} cr + ${r.pk.map(x=>cPk(x).n).join(' + ')}`,pts=CS.sem.pts;
  const recs=CS.recs.length?`<div class="kx-recs">${ic('star',18)} <div><b>Récompenses de la semaine prêtes</b><span class="small">${CS.recs.map(r=>`${cDivN(r.d)} · ${r.top?'améliorée':'de base'}`).join(' ; ')}</span></div><button class="go s" data-x="recup">Récupérer</button></div>`:'';
  const hist=CS.hist.map(h=>`<li><span class="${h.sc[0]>h.sc[1]?'good':'bad'}">${h.sc[0]>h.sc[1]?'V':'D'} ${h.sc[0]}–${h.sc[1]}</span> contre ${esc(h.a)}${h.ami?` <span class="mute">(${h.direct?'en direct':'ami'})</span>`:h.coupe?' <span class="mute">(coupe)</span>':h.draft?' <span class="mute">(draft)</span>':` <span class="mute">(${h.d>0?'div. '+h.d:'Élite'})</span>`}</li>`).join('');
  return `<div class="kx-jouer"><section class="kx-box">${recs}<div class="ctag cy">Divisions · saison ${CS.sais-(CS.sais0||CS.sais)+1}, semaine ${sw}/${CSAIS}</div><h2>${cDivN(d)}${d>0?` <span class="small mute">palier ${CS.pal+1}/${CPAL}</span>`:` <span class="small mute">${CS.pal} points</span>`}</h2>
  ${d>0?`<div class="kx-pals" aria-label="Palier ${CS.pal+1} sur ${CPAL}">${pal}</div>`:''}
  <p class="small mute">Victoire : +1 palier, +2 à partir de la 3e victoire de suite${CS.serie>=2?` <b class="good">(série en cours : ${CS.serie})</b>`:''}. Défaite : −1 palier. Le début de chaque division est un point de contrôle : pas de descente pendant la saison.</p>
  <div class="kx-sem"><div class="row" style="justify-content:space-between"><b>Semaine : ${pts} points</b><span class="tiny mute">Récompenses ${new Date(nx).toLocaleString('fr-FR',{weekday:'long',hour:'2-digit',minute:'2-digit'})} (dans ${rj?rj+' j ':''}${rh} h)</span></div>
    <div class="kx-semb"><i style="width:${Math.min(100,pts/CSEM[1]*100)}%"></i><span style="left:50%" class="${pts>=CSEM[0]?'on':''}">${CSEM[0]}</span><span style="left:100%" class="${pts>=CSEM[1]?'on':''}">${CSEM[1]}</span></div>
    <p class="tiny mute">3 points par victoire. ${CSEM[0]} points : ${rtxt(rb)}. ${CSEM[1]} points : ${rtxt(rt)}. Selon votre division jeudi. Fin de saison${CS.sais!=null?` dans ${CSAIS-sw+1} semaine${CSAIS-sw+1>1?'s':''}`:''} : retour 2 divisions plus bas.</p></div>
  <div class="kx-vs"><div><div class="tiny mute">Vous</div><b class="d">${e.note||'–'}</b><span class="tiny mute">chimie ${e.ok?e.chT+'/9':'–'}</span></div><span class="kx-vsx">VS</span><div><div class="tiny mute">${esc(a.name)}${a.enligne?' <span class="kx-enl">manager en ligne</span>':''}</div><b class="d">${an}</b><span class="tiny mute">chimie ${cChTot(cChimie(as.ps,as.cn))}/9 · ${esc(CSTY.find(x=>x[0]===a.sty)[1])}</span></div></div>
  <div class="kx-adv">${as.ps.map(p=>carteHtml(a.c.find(c=>c.k===p.k),'s')).join('')}</div>
  <div class="row"><button class="go" data-x="jouer" data-v="div">${ic('play',18)} Jouer le match en 3D</button><button class="btn g" data-x="jouer" data-v="divd">Résultat direct</button></div>
  ${typeof elEtatTxt==='function'?`<p class="tiny kx-elst ${elOk()?EL.etat:'off'}">${elEtatTxt()}</p>${elAccordHtml()}`:''}
  <p class="tiny mute">Chaque match : victoire ${(300+(10-CS.div)*70).toLocaleString('fr-FR')} cr · défaite ${(120+(10-CS.div)*20).toLocaleString('fr-FR')} cr · montée de division : un pack offert.</p></section>
  ${cVCoupe()}${cVDraft()}
  <section class="kx-box"><div class="ctag cy">Défi entre amis</div><h2>Affrontez l’équipe d’un ami</h2>
  <p class="small mute">Envoyez votre code d’équipe à un ami ; collez le sien pour jouer contre son équipe (elle est dirigée par l’ordinateur).</p>
  <div class="row"><button class="btn" data-x="code">${ic('link',16)} Copier mon code d’équipe</button></div>
  <textarea id="kxCode" rows="3" placeholder="Collez ici le code d’équipe de votre ami (RLMC1.…)" aria-label="Code d’équipe d’un ami"></textarea>
  <button class="go" data-x="ami">${ic('play',18)} Défier cette équipe</button>
  ${typeof lvHtml==='function'&&EL.etat!=='err'&&elOk()?`<h3 style="margin-top:16px">Match en direct</h3>${lvHtml()}`:''}
  <h3 style="margin-top:14px">Derniers matchs</h3><ul class="kx-li">${hist||'<li class="mute">Aucun match pour l’instant.</li>'}</ul>
  <p class="tiny mute">Bilan : ${CS.st.w} V · ${CS.st.l} D · ${CS.st.packs} packs ouverts. </p>${typeof elClsHtml==='function'&&EL.etat!=='err'&&elOk()?`<h3 style="margin-top:14px">Classement en ligne</h3>${elClsHtml()}`:''}</section></div>`}
function cOpenHtml(){const o=CX.open,pk=cPk(o.id),b=o.best;
  if(o.step==='fx')return '';
  if(o.step<3){const p=b.t==='p'?cP(b):null,tier=b.t==='p'?p.tier:cS(b).tier;
    const indice=o.step===0?`<div class="kx-ind">${cPackArt(pk,1)}</div>`:o.step===1?`<div class="kx-ind big d">${esc(p?p.nat:cS(b).nat)}</div>`:`<div class="kx-ind">${p?crest({id:'kc:'+p.sh,name:p.club||'Agent libre',short:p.sh,col:p.col},140):ic('staff',120)}<div class="d">${esc(p?p.club||'Agent libre':'Staff')}</div></div>`;
    return `<div class="kx-open tease k-${tier}" data-x="vite" role="dialog" aria-label="Ouverture du pack">${indice}<div class="kx-ray"></div><p class="small">Cliquez pour tout révéler</p></div>`}
  return `<div class="kx-open" role="dialog" aria-label="Contenu du pack"><h2>${esc(pk.n)}</h2><div class="kx-rev">${o.cards.map((c,i)=>`<div class="kx-rc" style="--i:${i}">${carteHtml(c,'m')}${c.dup?`<span class="kx-dup">Doublon · +${c.dup} cr</span>`:''}</div>`).join('')}</div>
  <div class="row" style="justify-content:center"><button class="go" data-x="fermer">Continuer ${ic('arrow',18)}</button>${CS.sac.length?`<button class="btn g" data-x="ouvrir" data-v="0">Ouvrir le pack suivant (${CS.sac.length})</button>`:''}</div></div>`}
function cMatchView(){const m=CX.m;MUS.stop();
  $('#app').innerHTML=`<div class="accueil kx kx-live"><div class="acc-fond"><canvas id="cv"></canvas></div>
  <div class="kx-bug"><div class="bt b">${esc(m.A.short)}</div><div class="bs" id="cxA">0</div><div class="bc"><span id="cxClk">5:00</span><small id="cxOt"></small></div><div class="bs" id="cxB">0</div><div class="bt o">${esc(m.B.short)}</div></div>
  <div class="kx-ban" id="cxBan"></div><div class="kx-feed" id="cxFeed" aria-live="polite"></div>
  <div class="kx-att" id="cxAtt" hidden>En attente de ${esc(m.adv.name)}…</div><div class="kx-tac" id="cxTac" hidden></div>
  <div class="kx-ctl"><button class="btn s" data-x="tacp" aria-expanded="false" aria-controls="cxTac">${ic('target',16)} Consignes <kbd>T</kbd></button>${`<div class="seg">${[['auto','Derrière la voiture'],['tv','Vue TV']].map(([v,n])=>`<button class="${(G3.cam3||'auto')===v?'on':''}" data-x="cam" data-v="${v}">${n}</button>`).join('')}</div>`}${m.lk?`<span class="kx-dir">${ic('play',14)} En direct</span>`:`<div class="seg">${[1,2,4].map(v=>`<button class="${m.speed===v?'on':''}" data-x="vitesse" data-v="${v}">×${v}</button>`).join('')}</div><button class="btn g s" data-x="finir">Finir le match</button>`}</div></div>`;
  sizeCanvas();if(G3.idle){cancelAnimationFrame(G3.idle);G3.idle=0}
  RD.teams=[{id:'cA',name:m.A.name,short:m.A.short,col:m.A.col},{id:'cB',name:m.B.name,short:m.B.short,col:m.B.col}];
  rdSet(kickPos(m.g));RD.t=0;RD.first=true;cancelAnimationFrame(m.raf);m.raf=requestAnimationFrame(cLoop)}
function cFinView(){const m=CX.m,r=m.res,g=m.g;
  $('#app').innerHTML=`<div class="accueil kx">${'<div class="acc-fond"><canvas id="cv"></canvas></div><div class="acc-voile"></div>'}<div class="acc-panneau setup kx-fin">
  <div class="ctag ${r.win?'cy':''}">${m.mode==='ami'?'Défi entre amis':m.mode==='direct'?'Match en direct':cDivN(m.adv&&CS.hist[0]?CS.hist[0].d:CS.div)}</div><h2 class="${r.win?'good':'bad'}">${r.win?'Victoire':'Défaite'} ${r.sc[0]} – ${r.sc[1]}${g.ot?' <span class="small mute">(prolongation)</span>':''}</h2>
  <p>Contre <b>${esc(m.adv.name)}</b>.${r.mvp?` Homme du match : <b>${esc(r.mvp)}</b>.`:''}</p>
  <table class="kx-tab"><tr><th>Joueur</th><th>Buts</th><th>Passes</th><th>Arrêts</th><th>Note</th></tr>${r.stats.map(s=>`<tr><td>${esc(s.n)}</td><td>${s.g}</td><td>${s.as}</td><td>${s.sv}</td><td>${s.rt.toFixed(1).replace('.',',')}</td></tr>`).join('')}</table>
  <p class="kx-gain">+${r.gain.toLocaleString('fr-FR')} crédits${r.xp?` · +${r.xp} points de saison`:''}</p>${r.msg.map(x=>`<p class="good"><b>${esc(x)}</b></p>`).join('')}
  <button class="go" data-x="apres" style="justify-content:center">Continuer ${ic('arrow',18)}</button></div></div>`;
  sizeCanvas();startDemo()}
function cChoixModal(slot){const isP=slot[0]==='p'&&slot.length===2,i=isP?+slot[1]:-1;
  const l=CS.col.filter(c=>isP?c.t==='p'&&!CS.eq.p.some((u,j)=>j!==i&&u&&cU(u)&&cU(u).k===c.k):c.t==='s'&&cS(c).role===slot).sort((a,b)=>cNote(b)-cNote(a));
  const pp=CS.eq.p.map(u=>u&&cU(u)?cP(cU(u)):null),cn=cCoachNat(),chA=c=>{if(isP){const q=pp.slice(),j=CS.eq.p.indexOf(c.u);if(j>=0)q[j]=q[i];q[i]=cP(c);return cChimie(q,cn)[i].v}return null};
  if(isP)l.sort((a,b)=>(cPoste(cP(b),i)?1:0)-(cPoste(cP(a),i)?1:0));
  modal(`<div class="kx-choix"><div class="row" style="justify-content:space-between"><h2>${isP?'Choisir : '+CPOS[i].n+' <span class="small mute">('+CPOS[i].r.join(', ')+')</span>':'Choisir : '+CROLE[slot][0]}</h2><button class="btn g s" data-a="close">Fermer</button></div>
  <div class="kx-grid">${l.map(c=>{const v=chA(c);return `<div class="kx-gc">${carteHtml(c,'s',`data-x="pose" data-v="${slot}" data-u="${c.u}" role="button" tabindex="0"`)}${v===null?'':`<div class="kx-pos${cPoste(cP(c),i)?'':' hp'}">${cDia(v)}${cPoste(cP(c),i)?'':'<span>Hors poste</span>'}</div>`}</div>`}).join('')||'<p class="mute">Aucune carte disponible : ouvrez des packs.</p>'}</div></div>`)}
function cFiche(u){const c=cU(u);if(!c)return;const eq=[...CS.eq.p,...Object.values(CS.eq.s)].includes(u);c.nw=0;cSave();
  const p=c.t==='p'?cP(c):null,s=c.t==='s'?cS(c):null;
  const info=p?`<p><b>${esc(p.name)}</b> · ${ROLES[p.role].n} · ${esc(p.club||'Agent libre')} · ${esc(p.nat)} · ${REG[p.reg].n}</p><div class="kx-attr">${ATTR.map(([k,n])=>`<span><i>${esc(n)}</i><b class="${acls(p.a[k])}">${Math.round(p.a[k])}</b></span>`).join('')}</div>`
    :`<p><b>${esc(s.name)}</b> · ${CROLE[s.role][0]} · niveau ${s.skill}/20</p><p class="small">${CROLE[s.role][2]}.</p>`;
  modal(`<div class="kx-fiche">${carteHtml(c,'l')}<div><div class="row" style="justify-content:space-between">${cTierChip(p?p.tier:s.tier)}<button class="btn g s" data-a="close">Fermer</button></div>${info}
  <button class="btn" data-x="vendre" data-v="${u}" ${eq?'aria-disabled="true" title="Retirez-la d’abord de l’équipe"':''}>Vendre rapidement · +${cVal(c).toLocaleString('fr-FR')} cr</button>${eq?'<p class="tiny mute">Carte dans votre équipe : remplacez-la avant de la vendre.</p>':''}</div></div>`)}
