// Mesure de performance (P8, ticket #321) : un scénario fixe, toujours le même, pour suivre la fluidité d'une PR à l'autre.
// Scénario : carrière neuve, premier match en 3D, vitesse ×1, en 1920×1080. On mesure 15 s de match avec PERF.mesure (js/spectacle/perf.js).
// Sur le serveur de test, la 3D est dessinée par le processeur (SwiftShader) : les images/s n'y valent rien comme chiffre absolu
// et ne font jamais échouer le test. Ce qui fait échouer : trop d'appels de dessin ou de triangles (budget ci-dessous), ou une fuite
// (le nombre de géométries ou de textures qui grimpe entre deux mesures). L'objectif réel (60 images/s en 1080p sur un PC modeste,
// 30 sur Steam Deck) se vérifie sur ces machines avec « index.html?perf=1 » (docs/TESTS-JOUEURS.md).
// Lancer : node tests/test-perf.js   (besoin de : npm i playwright three@0.128.0). Résultat écrit dans test-captures/perf.json.
const {chromium} = require('playwright');
const fs = require('fs'), path = require('path');

// Budget par image : à revoir seulement avec une raison (nouvel élément du décor…), et en le disant dans la PR.
const BUDGET = {appels: 480, triangles: 400000, fuite: 1.2};   // mesuré le 7 déc. 2026 : 384 appels, 203 k triangles

const RACINE = path.resolve(__dirname, '..');
const THREE = path.dirname(require.resolve('three/package.json'));
const CAPTURES = path.join(RACINE, 'test-captures');
fs.mkdirSync(CAPTURES, {recursive: true});

(async () => {
  const navigateur = await chromium.launch({args: ['--use-gl=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist', '--enable-precise-memory-info']});
  const page = await navigateur.newPage({viewport: {width: 1920, height: 1080}});
  await page.route(/^https?:/, r => {
    const url = r.request().url();
    if (/three(@0\.128\.0|\.js\/r128)/.test(url)) {
      const f = url.includes('examples/js/') ? path.join(THREE, 'examples/js', url.split('examples/js/')[1]) : path.join(THREE, 'build/three.min.js');
      return r.fulfill({body: fs.readFileSync(f), contentType: 'application/javascript'});
    }
    return r.abort();
  });
  const erreurs = [];
  page.on('pageerror', e => erreurs.push(e.message));
  try {
    await page.goto('file://' + path.join(RACINE, 'index.html'));
    await page.waitForFunction(() => window.RLM && window.RLM.S !== undefined, null, {timeout: 15000});
    await page.getByRole('button', {name: /^Carrière/}).click();
    await page.locator('input').first().fill('Test perf');
    await page.getByRole('button', {name: /Choisir un club/}).click();
    await page.getByRole('button', {name: /Réputation/}).first().click();
    await page.getByRole('button', {name: /Rencontrer le président/}).click();
    await page.getByRole('button', {name: /Demander un meilleur salaire/}).click();
    await page.getByRole('button', {name: /Accepter l’offre/}).click();
    await page.getByRole('button', {name: /Signer le contrat/}).click();
    await page.getByRole('button', {name: /Commencer la carrière/}).click();
    await page.waitForFunction(() => RLM.S && RLM.S.user, null, {timeout: 10000});
    await page.evaluate(() => { S.tuto.fini = true; S.tuto.vus = {pre: 1, live: 1}; document.querySelectorAll('#tuto').forEach(x => x.remove()); });
    for (let i = 0; i < 20 && !(await page.locator('[data-a=mWatch]').count()); i++) {
      await page.evaluate(() => { const b = document.querySelector('[data-a=prematch],[data-a=advance],[data-a=goEvent]'); if (b) b.click(); });
      await page.waitForTimeout(400);
    }
    await page.evaluate(() => document.querySelectorAll('#tuto').forEach(x => x.remove()));
    await page.locator('[data-a=mWatch]').first().click();
    await page.waitForFunction(() => window.G3 && (G3.ok || G3.fail), null, {timeout: 20000});
    if (!(await page.evaluate(() => G3.ok))) throw new Error('la 3D ne s’est pas lancée');
    await page.waitForTimeout(3000);                                   // chargement du stade et premier engagement
    const a = await page.evaluate(() => PERF.mesure(7000));
    const b = await page.evaluate(() => PERF.mesure(8000));
    const r = {date: new Date().toISOString(), scenario: 'premier match 3D, ×1, 1920×1080', debut: a, fin: b, budget: BUDGET};
    fs.writeFileSync(path.join(CAPTURES, 'perf.json'), JSON.stringify(r, null, 2));
    console.log(`• ${b.taille} : ${b.fps} images/s (processeur, indicatif), image la plus lente ${b.pire} ms, 95 % sous ${b.p95} ms`);
    console.log(`• par image : ${Math.max(a.appels, b.appels)} appels de dessin (budget ${BUDGET.appels}), ${Math.round(Math.max(a.triangles, b.triangles) / 1000)} k triangles (budget ${BUDGET.triangles / 1000} k)`);
    console.log(`• mémoire 3D : ${a.geometries} → ${b.geometries} géométries, ${a.textures} → ${b.textures} textures${b.tas ? `, tas JS ${a.tas} → ${b.tas} Mo` : ''}`);
    const pb = [];
    if (!(b.images > 0)) pb.push('aucune image dessinée');
    if (Math.max(a.appels, b.appels) > BUDGET.appels) pb.push('trop d’appels de dessin');
    if (Math.max(a.triangles, b.triangles) > BUDGET.triangles) pb.push('trop de triangles');
    if (b.geometries > Math.max(a.geometries * BUDGET.fuite, a.geometries + 20)) pb.push('fuite : les géométries grimpent pendant le match');
    if (b.textures > Math.max(a.textures * BUDGET.fuite, a.textures + 10)) pb.push('fuite : les textures grimpent pendant le match');
    if (erreurs.length) pb.push('erreurs : ' + erreurs.join(' | '));
    if (pb.length) { console.log('ÉCHEC : ' + pb.join(' ; ')); process.exitCode = 1; }
    else console.log('Performance : dans le budget.');
  } catch (e) {
    console.log('ÉCHEC : ' + e.message); process.exitCode = 1;
  }
  await navigateur.close();
})();
