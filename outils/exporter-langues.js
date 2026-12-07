// Exporte les textes du jeu (js/langues/fr.js, en.js) en JSON pour la version Unity (docs/MIGRATION-UNITY.md, étape U0).
// Mêmes clés, même syntaxe {valeur} : la fonction tx(clé, valeurs) du C# lit ces fichiers tels quels.
// Lancer : node outils/exporter-langues.js            (écrit unity/Assets/Jeu/Langues/fr.json et en.json)
//          node outils/exporter-langues.js --verifier (échoue si les JSON ne sont plus à jour)
const fs = require('fs'), path = require('path'), vm = require('vm');
const RACINE = path.join(__dirname, '..'), SORTIE = path.join(RACINE, 'unity/Assets/Jeu/Langues');
const ctx = {LANGUES: {}}; vm.createContext(ctx);
for (const l of ['fr', 'en']) vm.runInContext(fs.readFileSync(path.join(RACINE, `js/langues/${l}.js`), 'utf8'), ctx);
let ecart = 0;
for (const [l, textes] of Object.entries(ctx.LANGUES)) {
  const f = path.join(SORTIE, `${l}.json`), json = JSON.stringify(textes, null, 2) + '\n';
  if (process.argv[2] === '--verifier') { if (!fs.existsSync(f) || fs.readFileSync(f, 'utf8') !== json) { console.error(`${l}.json n'est pas à jour : lancer node outils/exporter-langues.js`); ecart++; } }
  else { fs.mkdirSync(SORTIE, {recursive: true}); fs.writeFileSync(f, json); console.log(`${l}.json : ${Object.keys(textes).length} textes`); }
}
process.exit(ecart ? 1 : 0);
