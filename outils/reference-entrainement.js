// Valeurs de référence de l'entraînement individuel (trnStart, trnFin de js/carriere/entrainement.js) pour unity/Tests/Coeur.Tests/EntrainementTests.cs.
// Monde de la graine 11, carrière avec la 8e équipe d'Europe (comme outils/exporter-reference.js), horloge fixée à la main.
// Lancer : node outils/reference-entrainement.js
const fs = require('fs'), path = require('path'), vm = require('vm');
const RACINE = path.join(__dirname, '..');
const CARRIERE = ['js/commun/version.js', 'js/commun/langue.js', 'js/commun/outils.js', 'js/moteur/joueurs.js', 'js/carriere/donnees.js', 'js/commun/ecussons.js',
  'js/carriere/generation.js', 'js/carriere/economie.js', 'js/carriere/entrainement.js', 'js/carriere/monde.js', 'js/moteur/match.js', 'js/carriere/competitions.js',
  'js/carriere/semaine.js', 'js/carriere/club.js', 'js/commun/sauvegarde.js', 'js/carriere/bilan-saison.js', 'js/carriere/installations.js', 'js/carriere/basecamp.js'];
const horloge = {t: 1000};
const c = {console, Math, JSON, Object, Array, Set, String, Number, parseInt, isFinite, Date: {now: () => horloge.t}, window: {},
  localStorage: {getItem: () => null, setItem: () => {}, removeItem: () => {}}, document: {title: '', documentElement: {}}, render: () => {}, toast: () => {}, UI: {}};
vm.createContext(c); c.horloge = horloge;
for (const f of CARRIERE) vm.runInContext(fs.readFileSync(path.join(RACINE, f), 'utf8'), c, {filename: f});
const r = vm.runInContext(`(()=>{seed=11;S=null;newWorld();S.seed=seed;
  const eq=Object.values(S.teams).filter(t=>t.region==='EU').sort((a,b)=>b.rep-a.rep)[7];startCareer(eq.id,{man:'Test'});
  const u=U(),[a,b,d]=u.starters.map(pl),out={equipe:eq.id,joueurs:[a.id,b.id,d.id]};
  const etat=p=>({fat:p.fat,a:AK.map(k=>p.a[k]),s3:stats3(p,u.role[p.id])});
  out.avant=[a,b,d].map(etat);
  d.fat=86;
  out.depart=[trnStart(a,'off'),trnStart(a,'def'),trnStart(b,'mec'),trnStart(d,'def'),trnStart(b,'xxx')];
  out.trn=JSON.parse(JSON.stringify(S.trn));
  out.milieu=[a,b,d].map(etat);
  horloge.t=1000+864e5-1;out.finTot=trnFin().length;
  horloge.t=1000+864e5;out.fin=trnFin().map(([p,n])=>[p.id,n]);
  out.apres=[a,b,d].map(etat);out.trnApres=JSON.parse(JSON.stringify(S.trn));
  return out})()`, c);
console.log(JSON.stringify(r));
