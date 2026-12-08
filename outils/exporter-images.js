// Export des dessins de la version navigateur en images pour la version Unity (docs/MIGRATION-UNITY.md, ticket #371).
// UI Toolkit n'affiche pas le SVG : on rend chaque dessin original du jeu en PNG (2× la taille d'affichage) dans
// unity/Assets/Jeu/Resources/<dossier>/, chargé par Resources.Load<Texture2D>. Les dessins ne changent pas : seul leur format change.
// Lancer depuis la racine du dépôt : node outils/exporter-images.js   (besoin de : npm i --no-save playwright)
const fs = require('fs'), path = require('path');
const {chromium} = require('playwright');
const RACINE = path.join(__dirname, '..'), TMP = path.join(RACINE, '_export-image.html'), SORTIE = path.join(RACINE, 'unity', 'Assets', 'Jeu', 'Resources');

(async () => {
  const nav = await chromium.launch(), page = await nav.newPage();
  await page.route(/^https?:/, r => r.abort());
  await page.goto('file://' + path.join(RACINE, 'index.html')); await page.waitForTimeout(600);
  // [dossier, nom, code SVG complet, largeur, hauteur] : rendus sur fond transparent
  const dessins = await page.evaluate(() => {
    const l = [];
    // Matériel du centre d'entraînement : img/basecamp/<catégorie>-<rareté>.svg (200 × 160)
    for (const it of CAMP) for (const r of CAMP_RAR) l.push(['Basecamp', `${it[0]}-${r[0]}`, `<img src="img/basecamp/${it[0]}-${r[0]}.svg">`, 400, 320]);
    // Lieu de vie : les 6 bâtiments (120 × 100) et le fond de la carte (1000 × 520), sans les noms des quartiers (traduits, écrits par l'écran)
    for (const b of BOOT) l.push(['Lieux', b[0], bootDessin(b[0], 240), 240, 200]);
    l.push(['Lieux', 'carte', `<svg viewBox="0 0 1000 520" width="2000" height="1040">${BOOT_FOND.replace(/<text[^>]*>[^<]*<\/text>/g, '')}<path d="M${BOOT.map(b => b[7] + ' ' + b[8]).join('L')}" fill="none" stroke="#3df5ff" stroke-opacity=".35" stroke-width="3" stroke-dasharray="8 10"/></svg>`, 2000, 1040]);
    // Logos du profil (PLOGO, js/ecrans/profil-amis.js) : 10 logos maison (40 × 40, affichés jusqu'à 84 px)
    for (let i = 0; i < PLOGO.length; i++) l.push(['Logos', String(i), plogo(i, 168), 168, 168]);
    return l;
  });
  for (const [dossier, nom, html, w, h] of dessins) {
    // page écrite à côté d'index.html (puis effacée) : les images img/... s'y chargent comme dans le jeu
    fs.writeFileSync(TMP, `<html><body style="margin:0;background:transparent"><div id="d" style="width:${w}px;height:${h}px">${html.replace('<img ', `<img width="${w}" height="${h}" `)}</div></body></html>`);
    await page.goto('file://' + TMP, {waitUntil: 'load'});
    await page.evaluate(() => { const s = document.querySelector('#d svg'); if (s) { s.setAttribute('width', '100%'); s.setAttribute('height', '100%'); } });
    fs.mkdirSync(path.join(SORTIE, dossier), {recursive: true});
    await page.locator('#d').screenshot({path: path.join(SORTIE, dossier, nom + '.png'), omitBackground: true});
  }
  await nav.close(); fs.rmSync(TMP, {force: true});
  console.log(`${dessins.length} images dans ${path.relative(RACINE, SORTIE)}`);
})();
