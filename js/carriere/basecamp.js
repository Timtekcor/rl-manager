/* RL Manager · Base Camp : matériel e-sport acheté pour la salle de l'équipe (onglet Équipe › Base Camp).
   8 catégories × 4 raretés (neutre 1 étoile, bronze 2, argent 3, or 4), illustrations dans img/basecamp/. Un seul équipement par catégorie : acheter une rareté
   supérieure remplace l'ancien. Le bonus total est plafonné à +40 %.
   Maquette : le bonus est affiché mais pas encore appliqué au moteur de match (zone majeure, à valider par Tim).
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
/* Achat : renvoie {ok:true, gain} ou {ok:false, manque}. L'écran (ecrans/basecamp.js) affiche le résultat. */
function campAcheter(k,r){const it=CAMP.find(x=>x[0]===k);r=+r;if(!it||!(r>=0&&r<4)||campNiv(k)>=r)return {ok:false,manque:0};const c=it[4][r];
  if(S.budget<c)return {ok:false,manque:c-S.budget};
  const avant=campBonus();campDe()[k]=r;S.budget-=c;finLog(`Base Camp : ${campNom(it,r)}`,-c);save();return {ok:true,gain:campBonus()-avant}}
