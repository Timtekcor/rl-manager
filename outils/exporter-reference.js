// Exporte les résultats de référence du moteur de match navigateur pour la version Unity (docs/MIGRATION-UNITY.md, étape U0).
// Porte de U1 : le moteur C# rejoue ces matchs avec les mêmes équipes et la même graine, et doit donner les mêmes scores et événements.
// Le moteur (js/commun/outils.js, js/moteur/joueurs.js, js/moteur/match.js) est chargé tel quel dans node, sans navigateur.
// Lancer : node outils/exporter-reference.js            (écrit unity/Tests/Reference/matchs-<graine>.json)
//          node outils/exporter-reference.js --verifier (échoue si les fichiers ne sont plus à jour)
const fs = require('fs'), path = require('path'), vm = require('vm');
const RACINE = path.join(__dirname, '..'), SORTIE = path.join(RACINE, 'unity/Tests/Reference');
const GRAINES = [11, 4242, 987654], MANCHES = 334, EQUIPES = 8, DETAIL = 3;

function charger() {
  const ctx = {console, Math, JSON, Object, Array, Set, String, Number};
  vm.createContext(ctx);
  for (const f of ['js/commun/outils.js', 'js/moteur/joueurs.js', 'js/moteur/match.js'])
    vm.runInContext(fs.readFileSync(path.join(RACINE, f), 'utf8'), ctx, {filename: f});
  // Ce que la carrière fournit d'habitude au moteur (js/carriere/donnees.js, economie.js) : imports et bonus de véhicule (aucun ici).
  vm.runInContext(`const isImport=(p,t)=>p.region!==t.region;const IMPORTS_MAX=1;const vehBonus=(p,k)=>0;`, ctx);
  return ctx;
}

// FNV-1a 32 bits sur les unités UTF-16 : même calcul en C# (unity/Tests/Coeur.Tests).
function fnv(h, s) { for (let i = 0; i < s.length; i++) { h ^= s.charCodeAt(i); h = Math.imul(h, 16777619) >>> 0; } return h >>> 0; }
const ligne = ev => [ev.kind, ev.side, ev.goal, ev.act ? ev.act.p.id : '', ev.sub || '', ev.sc.join('-'), Math.round(ev.t * 1e6), Math.round(ev.dur * 1e6)].join('|');

// Monde de test : équipes et joueurs tirés avec le hasard du jeu (graine + 1), puis copiés dans le fichier.
function monde(c, graine) {
  vm.runInContext(`seed=${graine + 1}`, c); // seed est un « let » du script : il se change dans le contexte, pas comme propriété
  return vm.runInContext(`(()=>{const T=[],P={};const STY=['pass','solo','mix','aer','long'],KCK=['classic','cheat','fake'];
    for(let i=0;i<${EQUIPES};i++){const t={id:'t'+i,region:i%2?'NA':'EU',roster:[],starters:[],role:{},staffQ:ri(6,16),
      tac:{style:pick(STY),tempo:ri(0,2),press:ri(0,2),boost:ri(0,2),demo:ri(0,2),kick:pick(KCK)}};
      const niv=ri(8,15);for(let j=0;j<5;j++){const id='p'+i+'_'+j,a={};for(const k of AK)a[k]=clamp(niv+ri(-4,4),1,20);
        P[id]={id,name:'Joueur '+i+'.'+j,role:pick(RK),region:j===4&&i===0?'NA':t.region,a,mor:ri(40,95),fat:ri(0,40),tilt:ri(0,20),vh:null,chem:{},ss:{gp:0,g:0,as:0,sv:0,sh:0,mvp:0},car:{gp:0,g:0}};
        t.roster.push(id);if(rnd()<.3)t.role[id]=pick(RK)}
      if(i===0)t.manager={coach:14,picks:{2:[t.roster[1],t.roster[2]]}};T.push(t)}
    return JSON.parse(JSON.stringify({T,P}))})()`, c);
}

function exporter(graine) {
  const c = charger(), {T, P} = monde(c, graine);
  const entree = JSON.parse(JSON.stringify({equipes: T, joueurs: P}));
  c.__P = P; vm.runInContext('MOTEUR.pl=id=>__P[id]', c);
  vm.runInContext(`seed=${graine}`, c);
  const manches = [];
  for (let k = 0; manches.length < MANCHES; k++) {
    const ta = T[k % EQUIPES], tb = T[(k * 3 + 1 + Math.floor(k / EQUIPES)) % EQUIPES];
    if (ta === tb) continue;
    const ctx = {n: [3, 3, 2, 1][k % 4], lan: k % 5 === 0}, serie = k;
    // simSeries du jeu, manche par manche pour garder les événements (même ordre de tirages que simSeries).
    c.__ta = ta; c.__tb = tb; c.__ctx = ctx;
    let wa = 0, wb = 0;
    while (wa < 2 && wb < 2) {
      c.__evs = [];
      const g = vm.runInContext(`(()=>{const g=new Game(sideFor(__ta,__ctx),sideFor(__tb,__ctx));while(!g.done)__evs.push(g.step());postGame(g,__ctx);return g})()`, c);
      let h = 2166136261; for (const ev of c.__evs) h = fnv(h, ligne(ev) + '\n');
      const m = {serie, a: ta.id, b: tb.id, n: ctx.n, lan: ctx.lan, sc: [...g.sc], ot: g.ot, pas: c.__evs.length, t: Math.round(g.t * 1e6), mvp: g.mvp ? g.mvp.p.id : null, hash: h};
      if (manches.length < DETAIL) m.evenements = c.__evs.map(ev => ({ligne: ligne(ev), txt: ev.txt}));
      manches.push(m);
      if (g.sc[0] > g.sc[1]) wa++; else wb++;
      vm.runInContext('aiAdjust(__ta,' + (g.sc[0] < g.sc[1]) + ');aiAdjust(__tb,' + (g.sc[1] < g.sc[0]) + ')', c);
    }
    vm.runInContext('seriesAfter(__ta,__tb,' + (wa > wb) + ')', c);
  }
  const fin = JSON.parse(JSON.stringify({equipes: T, joueurs: P}));
  return {graine, note: 'Généré par outils/exporter-reference.js depuis js/moteur/ : ne pas modifier à la main.', entree, manches, fin, graineFin: vm.runInContext('seed', c)};
}

// Bases du cœur : suite du hasard (rnd, ri, gauss) et Math.exp de JavaScript au bit près (le C# doit retrouver les mêmes bits).
function bases() {
  const c = charger(), bits = x => { const b = new BigUint64Array(new Float64Array([x]).buffer)[0]; return b.toString(16).padStart(16, '0'); };
  const hasard = GRAINES.map(g => { vm.runInContext(`seed=${g}`, c); return {graine: g, rnd: Array.from({length: 20}, () => bits(vm.runInContext('rnd()', c))), ri: Array.from({length: 20}, () => vm.runInContext('ri(-5,12)', c)), gauss: Array.from({length: 20}, () => bits(vm.runInContext('gauss()', c)))}; });
  let s = 12345; const u = () => (s = s * 16807 % 2147483647) / 2147483647;
  const xs = [0, -0, 1, -1, .5, -.5, 1e-9, -1e-9, 0.34657359027997264, 1.0397207708399179, 20, -20, 700, -740];
  for (let i = 0; i < 2000; i++) xs.push((u() - .5) * 16);
  // Math.pow tel que la carrière l'utilise : valeur des joueurs (note entière, donc 49 cas) et coût des installations.
  const pow = [];
  for (let o = 1; o < 50; o++) pow.push([bits(o / 10), bits(3), bits(Math.pow(o / 10, 3))]);
  for (let l = 0; l <= 5; l++) pow.push([bits(1.6), bits(l), bits(Math.pow(1.6, l))]);
  return {note: 'Généré par outils/exporter-reference.js : ne pas modifier à la main.', hasard, exp: xs.map(x => [bits(x), bits(Math.exp(x))]), pow};
}

// Carrière de référence (porte de U2) : le jeu navigateur complet sans écrans (js/carriere/, comme tests/test-saison.js).
// Monde de la graine, carrière avec la 8e équipe d'Europe, 2 saisons simulées sans aucune gestion.
// Écrit l'état S complet après la création du monde et à la fin, et la graine du hasard après chaque pas (pour trouver un écart).
const CARRIERE = ['js/commun/version.js', 'js/commun/langue.js', 'js/commun/outils.js', 'js/moteur/joueurs.js', 'js/carriere/donnees.js', 'js/commun/ecussons.js',
  'js/carriere/generation.js', 'js/carriere/economie.js', 'js/carriere/entrainement.js', 'js/carriere/monde.js', 'js/moteur/match.js', 'js/carriere/competitions.js',
  'js/carriere/semaine.js', 'js/carriere/club.js', 'js/commun/sauvegarde.js', 'js/carriere/bilan-saison.js', 'js/carriere/installations.js', 'js/carriere/basecamp.js'];
function carriere(graine) {
  const c = {console, Math, JSON, Object, Array, Set, String, Number, parseInt, isFinite, Date: {now: () => 0}, window: {},
    localStorage: {getItem: () => null, setItem: () => {}, removeItem: () => {}}, document: {title: '', documentElement: {}}, render: () => {}, toast: () => {}, UI: {}};
  vm.createContext(c);
  for (const f of CARRIERE) vm.runInContext(fs.readFileSync(path.join(RACINE, f), 'utf8'), c, {filename: f});
  return vm.runInContext(`(()=>{seed=${graine};S=null;newWorld();S.seed=seed;const monde=JSON.parse(JSON.stringify(S));
    const eq=Object.values(S.teams).filter(t=>t.region==='EU').sort((a,b)=>b.rep-a.rep)[7];startCareer(eq.id,{man:'Test'});
    /* simRest de window.RLM (js/demarrage.js) : la série du joueur est simulée comme celles de l'ordinateur */
    const simRest=()=>{const m=userMatch();if(!m)return;const o=team(m.a===S.user?m.b:m.a);const r=simSeries(U(),o,boFor(S.event.br,S.event.br.rounds.length-1),{lan:S.event.lan});const uA=m.a===S.user;m.wa=uA?r.wa:r.wb;m.wb=uA?r.wb:r.wa;m.w=r.wa>r.wb?S.user:o.id;progressEvent()};
    const pas=[[0,S.season,S.week,seed,Math.round(S.budget)]],s0=S.season;let g=0;
    while(S.season<s0+2&&g++<2000){if(userMatch()){simRest();pas.push([1,S.season,S.week,seed,Math.round(S.budget)]);continue}advance();pas.push([2,S.season,S.week,seed,Math.round(S.budget)])}
    S.seed=seed;return {graine:${graine},equipe:eq.id,note:'Généré par outils/exporter-reference.js depuis js/carriere/ : ne pas modifier à la main. pas = [0 début, 1 série du joueur simulée, 2 semaine avancée ; saison ; semaine ; graine ; budget arrondi].',pas,monde,fin:JSON.parse(JSON.stringify(S))}})()`, c);
}

let ecart = 0;
const fichiers = GRAINES.map(g => [`matchs-${g}.json`, () => exporter(g)]).concat([['bases.json', bases]], GRAINES.map(g => [`carriere-${g}.json`, () => carriere(g)]));
for (const [nom, faire] of fichiers) {
  const MANCHES_TXT =nom.startsWith('matchs') ? `${MANCHES} manches, ` : '';
  const f = path.join(SORTIE, nom), json = JSON.stringify(faire()) + '\n';
  if (process.argv[2] === '--verifier') { if (!fs.existsSync(f) || fs.readFileSync(f, 'utf8') !== json) { console.error(`${nom} n'est pas à jour : lancer node outils/exporter-reference.js`); ecart++; } }
  else { fs.mkdirSync(SORTIE, {recursive: true}); fs.writeFileSync(f, json); console.log(`${nom} : ${MANCHES_TXT}${(json.length / 1024).toFixed(0)} Ko`); }
}
process.exit(ecart ? 1 : 0);
