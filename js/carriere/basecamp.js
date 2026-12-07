/* RL Manager · Matériel du centre d'entraînement et lieu de vie de l'équipe (Club › Installations, P5, ticket #319).
   Ancien « Base Camp », fusionné dans les installations : un seul système d'infrastructure.
   8 catégories × 4 raretés (neutre 1 étoile, bronze 2, argent 3, or 4), illustrations dans img/basecamp/. Un seul équipement par catégorie : acheter une rareté
   supérieure remplace l'ancien. Points de matériel plafonnés à 40 ; chaque point = +0,5 % de progression à l'entraînement (campProg, au plus +20 %),
   appliqué dans weekly (carriere/semaine.js) à côté du centre d'entraînement (+8 % par niveau). Aucun effet direct sur le match :
   la note progresse par l'entraînement, comme le dit le périmètre (« une seule progression par l'entraînement »).
   Sauvegarde : S.camp = {catégorie: rareté possédée (0 à 3)}, absent dans les anciennes parties. */
const CAMP_RAR=[['neutre','Neutre','#94a3b8','Standard'],['bronze','Bronze','#cd7f32','Pro'],['argent','Argent','#c0c7d1','Élite'],['or','Or','#facc15','Légende']];
const CAMP_MAX=40;
// [clé, nom, pluriel (filtre), bonus en % par rareté, prix en € par rareté, nom du produit par rareté (marques inventées)]
const CAMP=[
  ['pc','PC','PC',[3,6,9,15],[20000,60000,140000,300000],['Nodex Basic','Vortan R5','Cryon X7','Aurion Titan']],
  ['ecran','Écran','Écrans',[2,5,7,12],[12000,40000,100000,220000],['Viewa 24','Lumio 27 Pro','Horizon C32','Prisma Ultra 49']],
  ['chaise','Chaise','Chaises',[2,4,6,10],[10000,30000,80000,180000],['Seato Office','Racer GT','Apex Cloud','Monarch Royale']],
  ['clavier','Clavier','Claviers',[2,4,6,9],[8000,25000,70000,150000],['Typo K100','Strikey TKL','Zenkey Mecha','Goldkey Legend']],
  ['souris','Souris','Souris',[2,4,6,9],[8000,25000,70000,150000],['Clicko M1','Falkor S2','Hawkine Pro','Phantom Aurum']],
  ['manette','Manette','Manettes',[2,4,6,10],[9000,28000,75000,170000],['Padix One','Raptor Pad','Skyline Elite','Sovereign Pad']],
  ['bureau','Bureau','Bureaux',[1,2,4,6],[6000,18000,50000,110000],['Deskro 120','Zeta Frame','Nordik Pro','Empyre Command']],
  ['table','Table','Tables',[1,2,3,5],[5000,15000,40000,90000],['Tactix Board','Briefing Pro','Stratos Elite','War Room Prime']]];
const campDe=()=>S.camp||(S.camp={});
const campNiv=k=>{const c=S&&S.camp;return c&&c[k]!=null?c[k]:-1};
const campNom=(it,r)=>it[5][r];
const campBrut=()=>CAMP.reduce((s,it)=>{const r=campNiv(it[0]);return s+(r>=0?it[3][r]:0)},0);
const campBonus=()=>Math.min(CAMP_MAX,campBrut());
const campProg=()=>campBonus()/2;   // % de progression en plus à l'entraînement
const campPct=v=>String(v/2).replace('.',',');   // points de matériel → texte « 1,5 »
/* Achat : renvoie {ok:true, gain} ou {ok:false, manque}. L'écran (ecrans/basecamp.js) affiche le résultat. */
function campAcheter(k,r){const it=CAMP.find(x=>x[0]===k);r=+r;if(!it||!(r>=0&&r<4)||campNiv(k)>=r)return {ok:false,manque:0};const c=it[4][r];
  if(S.budget<c)return {ok:false,manque:c-S.budget};
  const avant=campBonus();campDe()[k]=r;S.budget-=c;finLog(`Base Camp : ${campNom(it,r)}`,-c);save();return {ok:true,gain:campBonus()-avant}}
/* Lieu de vie de l'équipe : un seul lieu actif. Acheter un lieu le débloque pour toujours, on peut revenir gratuitement
   dans un lieu déjà acheté. Effet : récupération de fraîcheur à l'entraînement (%), appliquée par trnFat (carriere/entrainement.js).
   La colonne « note % » (index 3) n'est plus utilisée depuis la fusion (#319) : elle était affichée mais jamais appliquée.
   Sauvegarde : S.boot = {own:[clés], on:clé}, absent = garage. */
// [clé, nom, quartier, (inutilisé), récupération %, prix €, description, x, y sur la carte]
const BOOT=[
  ['garage','Le Garage','Banlieue',0,0,0,'Là où tout commence : trois PC, un canapé et beaucoup d’ambition.',150,410],
  ['appart','L’Appartement','Quartier résidentiel',2,10,80000,'Un vrai trois-pièces : une chambre par joueur et la fibre.',300,270],
  ['loft','Le Loft','Docks',4,20,200000,'Ancien entrepôt rénové, grande salle de jeu et coin repos.',520,400],
  ['villa','La Villa','Côte',6,30,450000,'Gaming house en bord de mer : piscine, cuisine, salle de sport.',850,350],
  ['immeuble','L’Immeuble','Quartier d’affaires',8,40,800000,'Un étage entier : salles d’analyse, studio de stream, staff sur place.',600,150],
  ['stade','Le Stade','Parc olympique',12,60,1500000,'Le complexe du club : arène d’entraînement, centre médical, hôtel des joueurs.',270,110]];
const bootDe=()=>S.boot||(S.boot={own:['garage'],on:'garage'});
const bootOn=()=>BOOT.find(b=>b[0]===((S&&S.boot&&S.boot.on)||'garage'))||BOOT[0];
const bootOwn=k=>k==='garage'||!!(S&&S.boot&&S.boot.own.includes(k));
const bootRecup=()=>bootOn()[4];
/* Acheter ou rejoindre un lieu : {ok:true, achat} ou {ok:false, manque}. */
function bootAller(k){const b=BOOT.find(x=>x[0]===k);if(!b)return {ok:false,manque:0};const B=bootDe();
  if(!bootOwn(k)){if(S.budget<b[5])return {ok:false,manque:b[5]-S.budget};S.budget-=b[5];B.own.push(k);finLog(`Bootcamp : ${b[1]}`,-b[5]);B.on=k;save();return {ok:true,achat:true}}
  B.on=k;save();return {ok:true,achat:false}}
