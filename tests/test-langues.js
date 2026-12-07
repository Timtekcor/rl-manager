// Fichiers de langue (P2, ticket #316) : lecture du code, quelques millisecondes, sans navigateur.
// Échoue si une clé utilisée dans le code avec tx('…') n'existe pas en français (langue de référence),
// si l'anglais a une clé inconnue du français, ou si un texte a des {variables} différentes d'une langue à l'autre.
// Affiche ce qui reste à traduire en anglais (ne fait pas échouer : la traduction complète est pour la bêta 0.9.0).
const fs = require('fs'), path = require('path'), vm = require('vm');
const RACINE = path.resolve(__dirname, '..');
const ctx = {LANGUES: {}};
for (const l of ['fr', 'en']) vm.runInNewContext(fs.readFileSync(path.join(RACINE, 'js/langues', l + '.js'), 'utf8'), ctx);
const {fr, en} = ctx.LANGUES;
const pb = [];
const fichiers = [];
(function lire(d) { for (const f of fs.readdirSync(d, {withFileTypes: true})) { const p = path.join(d, f.name); if (f.isDirectory()) lire(p); else if (p.endsWith('.js') && !p.includes(path.sep + 'langues' + path.sep) && !p.endsWith('langue.js')) fichiers.push(p); } })(path.join(RACINE, 'js'));
const utilisees = new Set();
for (const f of fichiers) for (const m of fs.readFileSync(f, 'utf8').matchAll(/\btx\(\s*'([^']+)'\s*[,)]/g)) {
  utilisees.add(m[1]);
  if (!(m[1] in fr)) pb.push(`clé « ${m[1]} » utilisée dans ${path.relative(RACINE, f)} mais absente de js/langues/fr.js`);
}
const vars = s => [...String(s).matchAll(/\{(\w+)\}/g)].map(m => m[1]).sort().join(',');
for (const k of Object.keys(en)) {
  if (!(k in fr)) pb.push(`clé « ${k} » en anglais mais pas en français`);
  else if (vars(en[k]) !== vars(fr[k])) pb.push(`clé « ${k} » : variables différentes entre le français et l'anglais`);
}
const manque = Object.keys(fr).filter(k => !(k in en));
console.log(`Langues : ${Object.keys(fr).length} textes en français, ${Object.keys(en).length} en anglais (${Math.round(Object.keys(en).length / Math.max(1, Object.keys(fr).length) * 100) } %), ${utilisees.size} clés écrites dans le code.`);
if (manque.length) console.log(`À traduire en anglais (${manque.length}) : ${manque.slice(0, 15).join(', ')}${manque.length > 15 ? '…' : ''}`);
// Version Unity (docs/MIGRATION-UNITY.md) : les JSON de unity/Assets/Jeu/Langues/ doivent suivre js/langues/.
if (require('child_process').spawnSync(process.execPath, [require('path').join(__dirname, '../outils/exporter-langues.js'), '--verifier']).status) pb.push("textes Unity pas à jour : lancer node outils/exporter-langues.js");
if (pb.length) { console.log('ÉCHEC :\n- ' + pb.join('\n- ')); process.exit(1); }
