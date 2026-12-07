/* RL Manager · Économie : gains, points, améliorations, voitures, sponsors, frais, aide de la ligue, valeur et salaire des joueurs, budgets, signatures, journal des finances. Zone « majeur ».
   Partie « carriere » : voir docs/ORGANISATION.md. Scripts classiques chargés dans l'ordre par index.html. */
const PTS={duo:[0,0,0,0,0],solo:[0,0,0,0,0],open:[30,22,16,10,4],major:[120,90,70,45,20],worlds:[0,0,0,0,0]};
const PRIZE={duo:[15000,7000,3500,1500,500],solo:[10000,5000,2500,1000,500],open:[25000,12000,6000,3000,1000],major:[150000,75000,35000,18000,8000],worlds:[400000,180000,90000,45000,20000]};
/* Améliorations payées avec le budget du club : +2 de note garantis par palier (les attributs sous 20 montent ensemble), 5 paliers par joueur, coût ×1,8 à chaque palier */
/* Économie (ticket #72) : paliers ×1,6 (20 000 × 1,6^palier), 316 k€ pour les 5 paliers d'un joueur. */
const UPG={note:2,cost:[20000,32000,51000,82000,131000]};
/* Sponsors par semaine (−30 % par rapport à l'ancien 500 + rép² × 0,9) et frais du club par semaine selon sa taille :
   400 + 22 × rép, soit ~800 € (rép 20), 1 500 € (rép 50), 2 400 € (rép 90). */
/* Concession (ticket #131) : le club achète une voiture pour un joueur. Index = carrosserie 3D de CARV (dessins originaux, pas les modèles du jeu officiel).
   Une voiture achetée et réglée par le club donne +1 sur deux attributs en match (≈ +0,6 de note) ; la voiture d'origine du joueur ne donne rien.
   Repère prix : 1er palier d'amélioration 20 000 € pour +2 de note. */
const VEH=[{n:'Aster',t:'Polyvalente',d:'Équilibrée, nez plongeant : frappe et passes.',prix:10000,b:{tir:1,pas:1}},
  {n:'Bastion',t:'Costaude',d:'Haute et carrée : défense et démos.',prix:10000,b:{def:1,dem:1}},
  {n:'Dart',t:'Basse et vive',d:'Très basse et longue : vitesse et dribble.',prix:12000,b:{vit:1,dri:1}},
  {n:'Spectre',t:'Aérienne',d:'Roues avant à nu, gros aileron : jeu aérien et mécaniques.',prix:14000,b:{aer:1,fla:1}}];
const vehBonus=(p,k)=>p.vh!=null&&VEH[p.vh]?VEH[p.vh].b[k]||0:0;
const SPONS=rep=>Math.round((500+rep*rep*.9)*.7),FRAIS=rep=>Math.round(400+rep*22);
/* Aide de la ligue (ticket #244) : part fixe des droits de diffusion versée chaque semaine aux petits clubs, nulle à partir de 75 de réputation.
   Sans elle, sous ~30 de réputation les frais dépassent les sponsors et un petit club coule même bien géré. rep 20 : 660 €/sem., rep 50 : 300 €/sem. */
const AIDE=rep=>Math.round(Math.max(0,900-rep*12));
function upgApply(p,role){const t=ovr(p,role)+UPG.note,m=meanA(p);while(ovr(p,role)<t&&AK.some(k=>p.a[k]<20))for(const k of AK)p.a[k]=Math.min(20,p.a[k]+.05);p.pot=clamp(p.pot+meanA(p)-m,1,20)}
const upgCost=p=>ovr(p)>=99||AK.every(k=>p.a[k]>=20)?0:UPG.cost[p.upg||0];
/* Un seul palier d'amélioration par joueur et par saison (ticket #117) : l'argent ne peut plus acheter +10 de note d'un coup. */
const upgAttente=p=>p.upgS===S.season;
function value(p){const o=ovr(p);let v=Math.max(3000,Math.pow(Math.max(o-50,1)/10,3)*6000);if(p.age<=20)v*=1.2+clamp(p.pot*5-o,0,30)/25;else if(p.age>=26)v*=.7;return Math.round(v/500)*500}
function ask(p){return Math.round((value(p)*0.02+700)/50)*50}
function budgetFor(rep){return Math.round((rep*rep*55+25000)/1000)*1000}
function sign(p,t,sal,end){if(p.team&&S.teams[p.team]){const o=S.teams[p.team];o.roster=o.roster.filter(x=>x!==p.id);o.starters=o.starters.filter(x=>x!==p.id)}p.team=t.id;p.ct={sal,end};if(!t.roster.includes(p.id))t.roster.push(p.id);for(const o of t.roster)if(o!==p.id){const q=pl(o);if(p.chem[o]==null){const c=t.id===S.user?18:ri(15,30);p.chem[o]=c;q.chem[p.id]=c}}fixStarters(t)}
function release(p){const t=S.teams[p.team];if(t){t.roster=t.roster.filter(x=>x!==p.id);t.starters=t.starters.filter(x=>x!==p.id);fixStarters(t)}p.team=null;p.ct=null}
function finLog(label,amt){S.fin.log.unshift({s:S.season,w:S.week,label,amt});if(S.fin.log.length>60)S.fin.log.length=60;const F=S.finS||(S.finS={}),k=finCat(label);F[k]=(F[k]||0)+Math.round(amt)}
/* catégories des recettes et dépenses de la saison, pour le bilan (#238) */
const finCat=l=>/^Gains /.test(l)?'Gains de tournoi':/^Gain de match/.test(l)?'Gains de match':/^Vente/.test(l)?'Ventes de joueurs':/^Transfert/.test(l)?'Recrutement':/^(Indemnité|Départ)/.test(l)?'Indemnités':/^Amélioration/.test(l)?'Améliorations':/^(Boutique|Concession)/.test(l)?'Boutique et concession':/niveau \d/.test(l)?'Installations (travaux)':l
/* ---------- argent du club (#268) : les écrans appellent ces fonctions, ils ne touchent jamais S.budget eux-mêmes ---------- */
const SKEUR=50000;
/* Gain de fin de série versé au budget du club (plus de crédits) : victoire 3 500 €, défaite 1 500 €, +600 € par manche gagnée (avant : 3 000 €, 1 000 €, +500 €).
   Repère : 1er palier d'amélioration 20 000 €, Open gagné 25 000 €. */
const MGAIN=(won,gw)=>(won?3500:1500)+gw*600;
/* payer : dépense refusée (false) si le budget ne suffit pas ; debiter : dépense obligatoire, le budget peut passer sous zéro. */
function payer(c,label){if(S.budget<c)return false;S.budget-=c;finLog(label,-c);return true}
function debiter(c,label){S.budget-=c;finLog(label,-c)}
function crediter(c,label){S.budget+=c;finLog(label,c)}
const acheterLivree=k=>payer(SKEUR,`Boutique : livrée ${k.n}`);
function acheterVehicule(p,i){const c=VEH[i];if(!payer(c.prix,`Concession : ${c.n} pour ${p.name}`))return false;(p.vg||(p.vg=[])).push(i);p.vh=i;return true}
function acheterAmelioration(p,role){if(!payer(upgCost(p),`Amélioration de ${p.name}`))return false;upgApply(p,role);p.upg=(p.upg||0)+1;p.upgS=S.season;return true}
/* clause payée au club vendeur, qui se renforce avec un agent libre */
function payerTransfert(p,fee){debiter(fee,`Transfert de ${p.name}`);const o=team(p.team);o.budget+=fee;release(p);fillAI(o)}
/* Clauses de contrat (P4, #318) : p.ct.ind = indemnité de départ en mois de salaire (0, 3 ou 6 ; 3 pour les anciens contrats),
   p.ct.part = part des gains de tournoi du club versée au joueur, en % (0, 5 ou 10). Seulement pour le club du joueur :
   les contrats de l'IA n'ont pas de clauses, l'équilibrage du monde ne change pas. */
const CLAUSE_IND=[0,3,6],CLAUSE_PART=[0,5,10];
const ctInd=p=>p.ct&&p.ct.ind!=null?p.ct.ind:3,ctPart=p=>p.ct&&p.ct.part||0;
/* ce que les clauses valent aux yeux du joueur, ajouté à son envie de signer (même échelle que le salaire : 0,05 = 1 % de salaire) */
const clauseAttrait=(ind,part)=>(ind-3)*.06+part*.05;
const coutLiberation=p=>p.ct.sal*ctInd(p);
/* part des gains : prélevée sur les gains de tournoi du club, partagée entre les joueurs qui ont la clause */
function primesGains(pr){const u=U();const pc=u.roster.reduce((s,id)=>s+ctPart(pl(id)),0);if(!pc||!pr)return 0;const c=Math.round(pr*pc/100);debiter(c,'Primes de gains des joueurs');
  for(const id of u.roster){const p=pl(id);if(ctPart(p))p.mor=clamp(p.mor+2,5,100)}return c}
function libererJoueur(p){debiter(coutLiberation(p),`Indemnité ${p.name}`);release(p)}
const licencierStaff=s=>debiter(s.sal,`Départ de ${s.name}`);
function vendreJoueur(p,b,fee){crediter(fee,`Vente de ${p.name}`);b.budget-=fee;sign(p,b,ask(p),S.season+2)}
function gainSerie(won,gw,o){const gp=MGAIN(won,gw);crediter(gp,`Gain de match contre ${o.name}`);return gp}
