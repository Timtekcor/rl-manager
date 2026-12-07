// Captures d'écran du jeu, au pixel près d'une fois sur l'autre (ticket #275) : temps, hasard et animations figés, Internet coupé.
// Sert à comparer main et une branche (rapport visuel des PR, .github/workflows/rapport-visuel.yml) et à vérifier qu'un rangement
// ne change rien à l'écran. 35 vues : menu, création de carrière, les 15 écrans de la carrière, fenêtres, mode Cartes.
// Lancer : JEU_DIR=. SORTIE=captures-test LARGEURS=1400,820,390 node tests/captures.js   (besoin de : npm i playwright ; LANGUE=en pour la carrière en anglais)
// Comparer deux dossiers : node tests/captures.js --comparer dossierA dossierB [dossierA2 dossierB2]  (2e passages : écartent les vues instables, ex. décor 3D)
const fs = require('fs'), path = require('path');

if (process.argv[2] === '--comparer') {
  const [a, b, a2, b2] = process.argv.slice(3), noms = fs.readdirSync(a).filter(f => f.endsWith('.png')).sort();
  const pareil = (x, y) => fs.existsSync(y) && Buffer.compare(fs.readFileSync(x), fs.readFileSync(y)) === 0;
  const instables = noms.filter(n => (a2 && !pareil(path.join(a, n), path.join(a2, n))) || (b2 && fs.existsSync(path.join(b, n)) && !pareil(path.join(b, n), path.join(b2, n))));
  const changes = noms.filter(n => !instables.includes(n) && !pareil(path.join(a, n), path.join(b, n)));
  const nouvelles = fs.existsSync(b) ? fs.readdirSync(b).filter(f => f.endsWith('.png') && !noms.includes(f)) : [];
  console.log(JSON.stringify({total: noms.length, changes, nouvelles, instables}));
  process.exit(0);
}

const {chromium} = require('playwright');
const JEU = path.resolve(process.env.JEU_DIR || path.join(__dirname, '..')), OUT = path.resolve(process.env.SORTIE || 'captures-test');
const LARGEURS = (process.env.LARGEURS || '1400').split(',').map(Number);
// AUDIT=1 (ticket #276) : pour chaque vue, largeur qui déborde (défilement horizontal au téléphone) et règles d'accessibilité (axe-core si installé).
const AUDIT = process.env.AUDIT === '1', AUDIT_RES = {};
let AXE = null; try { AXE = fs.readFileSync(require.resolve('axe-core/axe.min.js'), 'utf8'); } catch (e) {}
async function auditer(page, nom) {
  const r = await page.evaluate(() => {
    const W = document.documentElement.clientWidth, trop = [];
    for (const el of document.querySelectorAll('body *')) { const b = el.getBoundingClientRect(); if (b.width && b.right > W + 1 && getComputedStyle(el).position !== 'fixed' && !el.closest('.scroll,[style*="overflow"]')) trop.push((el.id ? '#' + el.id : el.className && typeof el.className === 'string' ? '.' + el.className.split(' ')[0] : el.tagName) + ' ' + Math.round(b.right - W) + 'px'); }
    const coupe = [];
    for (const el of document.querySelectorAll('body *')) { const cs = getComputedStyle(el); if (el.scrollWidth > el.clientWidth + 2 && el.clientWidth > 40 && /hidden|clip/.test(cs.overflowX) && cs.textOverflow !== 'ellipsis' && !/canvas|svg/i.test(el.tagName)) coupe.push((el.id ? '#' + el.id : typeof el.className === 'string' && el.className ? '.' + el.className.split(' ')[0] : el.tagName) + ' ' + (el.scrollWidth - el.clientWidth) + 'px'); }
    return {deborde: document.documentElement.scrollWidth - W, trop: [...new Set(trop)].slice(0, 8), coupe: [...new Set(coupe)].slice(0, 8)};
  });
  if (AXE) { if (!(await page.evaluate(() => !!window.axe))) await page.evaluate(AXE); r.axe = await page.evaluate(async () => (await axe.run(document, {resultTypes: ['violations']})).violations.map(v => ({id: v.id, n: v.nodes.length, ex: v.nodes.slice(0, 3).map(x => x.target.join(' '))}))); }
  AUDIT_RES[nom] = r;
}

(async () => {
  fs.mkdirSync(OUT, {recursive: true});
  const nav = await chromium.launch(), erreurs = [];
  for (const W of LARGEURS) {
    const ctx = await nav.newContext({viewport: {width: W, height: W >= 1000 ? 900 : 844}, reducedMotion: 'reduce'});
    const page = await ctx.newPage();
    page.on('pageerror', e => erreurs.push(W + ' : ' + e.message));
    await page.addInitScript(() => {
      const t = 1796600000000; Date.now = () => t; let s = 42;
      Math.random = () => (s = s * 16807 % 2147483647) / 2147483647;
      performance.now = () => 0; window.requestAnimationFrame = () => 0;
    });
    await page.route(/^https?:/, r => r.abort());
    const essai = async (nom, fn) => { try { await fn(); } catch (e) { erreurs.push(`${W} ${nom} : ${e.message.split('\n')[0]}`); } };
    const shot = async n => { await page.waitForTimeout(250); await page.screenshot({path: path.join(OUT, `${W}-${n}.png`), fullPage: true}); if (AUDIT) await auditer(page, `${W}-${n}`); };
    await page.goto('file://' + path.join(JEU, 'index.html')); await page.waitForTimeout(800);
    await shot('00-menu');
    await essai('création', async () => {
      await page.getByRole('button', {name: /^Carrière/}).click(); await shot('01-crea1');
      await page.locator('input').first().fill('Test'); await page.getByRole('button', {name: /Choisir un club/}).click(); await shot('02-crea2');
      await page.getByRole('button', {name: /Réputation/}).first().click(); await page.getByRole('button', {name: /Rencontrer le président/}).click(); await shot('03-crea3');
      await page.getByRole('button', {name: /Accepter l’offre/}).click(); await shot('04-crea4');
      await page.getByRole('button', {name: /Signer le contrat/}).click(); await page.getByRole('button', {name: /Commencer la carrière/}).click();
      await page.evaluate(() => { if (RLM.S.tuto) RLM.S.tuto.fini = true; const t = document.querySelector('#tuto'); if (t) t.remove(); });
    });
    // LANGUE=en (P2, #316) : la création se fait en français (boutons cherchés par leur texte), puis les écrans de la carrière passent en anglais.
    if (process.env.LANGUE) await page.evaluate(l => langueChoisir(l), process.env.LANGUE);
    for (const k of ['home', 'msg', 'squad', 'tac', 'train', 'staff', 'rec', 'ctr', 'comp', 'world', 'fin', 'inst', 'shop', 'dealer', 'opt'])
      await essai(k, async () => { await page.evaluate(k => { UI.tab = k; render(); }, k); await shot('10-' + k); });
    for (const cv of ['classement', 'calendrier', 'bilan'])
      await essai(cv, async () => { await page.evaluate(v => { UI.tab = 'comp'; UI.cv = v; render(); }, cv); await shot('11-comp-' + cv); });
    await essai('fenêtres', async () => {
      await page.evaluate(() => playerModal(Object.keys(RLM.S.players)[0])); await shot('20-fiche');
      await page.evaluate(() => { modal(''); profModal(); }); await shot('21-profil');
      await page.evaluate(() => { modal(''); optModal(); }); await shot('22-options');
    });
    await essai('cartes', async () => {
      await page.evaluate(() => { modal(''); UI.menu = 'multi'; render(); }); await page.waitForTimeout(500); await shot('30-cartes');
      for (const k of ['equipe', 'collec', 'packs', 'jouer', 'defis', 'obj', 'coupe', 'draft']) {
        await page.evaluate(k => { const b = document.querySelector(`[data-x][data-v="${k}"]`); if (b) b.click(); }, k); await shot('31-c-' + k);
      }
    });
    await ctx.close();
  }
  await nav.close();
  if (AUDIT) fs.writeFileSync(path.join(OUT, 'audit.json'), JSON.stringify(AUDIT_RES, null, 1));
  fs.writeFileSync(path.join(OUT, 'erreurs.txt'), erreurs.join('\n'));
  console.log(`${fs.readdirSync(OUT).filter(f => f.endsWith('.png')).length} captures dans ${OUT}${erreurs.length ? ', erreurs :\n- ' + erreurs.join('\n- ') : ', aucune erreur'}`);
})();
