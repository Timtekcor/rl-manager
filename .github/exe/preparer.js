// Prépare .github/exe/app : le jeu de main (index.html, css/, js/, img/, medias/, lib/) avec les polices Google embarquées,
// pour que le .exe s'ouvre sans internet (Three.js est embarqué dans lib/three/ depuis #264).
const fs = require('fs'), path = require('path');
const RACINE = path.resolve(__dirname, '..', '..'), APP = path.join(__dirname, 'app');
const UA = 'Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/130.0 Safari/537.36';

(async () => {
  fs.rmSync(APP, { recursive: true, force: true });
  for (const f of ['index.html', 'css', 'js', 'img', 'medias', 'lib']) fs.cpSync(path.join(RACINE, f), path.join(APP, f), { recursive: true });
  const idx = path.join(APP, 'index.html');
  let html = fs.readFileSync(idx, 'utf8');
  const m = html.match(/<link href="(https:\/\/fonts\.googleapis\.com\/css2[^"]*)" rel="stylesheet">/);
  if (!m) throw new Error('lien des polices Google introuvable dans index.html');
  let css = await (await fetch(m[1].replace(/&amp;/g, '&'), { headers: { 'User-Agent': UA } })).text();
  const urls = [...new Set(css.match(/https:\/\/fonts\.gstatic\.com\/[^)\s]+/g) || [])];
  if (!urls.length) throw new Error('aucune police dans la feuille Google');
  fs.mkdirSync(path.join(APP, 'vendor', 'polices'), { recursive: true });
  for (const [i, u] of urls.entries()) {
    const nom = `p${i}${path.extname(new URL(u).pathname) || '.woff2'}`;
    const r = await fetch(u); if (!r.ok) throw new Error(`police ${u} : HTTP ${r.status}`);
    fs.writeFileSync(path.join(APP, 'vendor', 'polices', nom), Buffer.from(await r.arrayBuffer()));
    css = css.split(u).join(`polices/${nom}`);
  }
  fs.writeFileSync(path.join(APP, 'vendor', 'polices.css'), css);
  html = html.replace(/<link rel="preconnect" href="https:\/\/fonts\.(googleapis|gstatic)\.com"( crossorigin)?>\n?/g, '')
             .replace(m[0], '<link href="vendor/polices.css" rel="stylesheet">');
  fs.writeFileSync(idx, html);
  console.log(`app prête : ${urls.length} polices embarquées`);
})().catch(e => { console.error(e); process.exit(1); });
