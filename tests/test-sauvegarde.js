// Sauvegarde versionnée (ticket #270) : une partie exportée se recharge à l'identique, une sauvegarde plus ancienne passe par les
// migrations (SAUV.migr), une sauvegarde d'une version plus récente est refusée sans toucher la partie en cours, un fichier abîmé aussi.
// Lancé par tests/test-jeu.js ; seul : node tests/test-sauvegarde.js   (besoin de : npm i playwright)
const {chromium} = require('playwright');
const path = require('path');
const RACINE = path.resolve(process.env.JEU_DIR || path.join(__dirname, '..'));

(async () => {
  const nav = await chromium.launch(), page = await nav.newPage(), erreurs = [];
  page.on('pageerror', e => erreurs.push(e.message));
  await page.route(/^https?:/, r => r.abort());
  await page.goto('file://' + path.join(RACINE, 'index.html'));
  await page.waitForFunction(() => window.RLM && typeof newWorld === 'function' && typeof SAUV === 'object', null, {timeout: 15000});
  const r = await page.evaluate(() => {
    /* global seed, S, newWorld, SAUV, chargerPartie, U */
    const out = {};
    seed = 123; S = null; newWorld();
    const eq = Object.values(S.teams).filter(t => t.region === 'EU')[5];
    RLM.startCareer(eq.id, {man: 'Test sauvegarde'});
    for (let i = 0; i < 6; i++) { if (RLM.userMatch()) RLM.simRest(); else RLM.advance(); }
    S.seed = seed;
    const txt = JSON.stringify(S), club = U().name;
    out.version = S.v === SAUV.v;
    // 1. aller-retour
    // (l'affichage ajoute ensuite ses caches, rkCur, vis… : on compare l'état de jeu)
    const coeur = o => JSON.stringify(['season', 'week', 'budget', 'user', 'teams', 'players', 'staff', 'inbox', 'fin', 'board', 'contrat'].map(k => o[k]));
    S = null; out.recharge = chargerPartie(txt) && coeur(S) === coeur(JSON.parse(txt));
    // 2. version plus récente : refusée, partie en cours intacte
    const avant = JSON.stringify(S), neuf = JSON.parse(txt); neuf.v = SAUV.v + 1;
    out.recenteRefusee = chargerPartie(JSON.stringify(neuf)) === false && JSON.stringify(S) === avant;
    // 3. fichier abîmé : refusé, partie intacte
    out.abimeRefuse = chargerPartie('{"v":1,"pas":"une partie"}') === false && chargerPartie('n’importe quoi') === false && JSON.stringify(S) === avant;
    // 4. migration : on simule une version suivante qui ajoute un champ, une sauvegarde v actuelle doit être migrée au chargement
    const v0 = SAUV.v; SAUV.v = v0 + 1; SAUV.migr[v0] = o => { o.champTest = 'migré'; };
    out.migration = chargerPartie(txt) && S.v === v0 + 1 && S.champTest === 'migré' && U().name === club;
    SAUV.v = v0; delete SAUV.migr[v0];
    return out;
  });
  await nav.close();
  const rates = Object.entries(r).filter(([, ok]) => !ok).map(([k]) => k);
  if (erreurs.length) console.log('Erreurs JS :\n- ' + erreurs.join('\n- '));
  if (rates.length || erreurs.length) { console.log('ÉCHEC sauvegarde : ' + (rates.join(', ') || 'erreurs JS')); process.exit(1); }
  console.log('Sauvegarde : aller-retour identique, version plus récente refusée, fichier abîmé refusé, migration appliquée.');
})();
