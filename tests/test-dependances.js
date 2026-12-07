// Règles de dépendance entre les parties du jeu (ticket #269, docs/ORGANISATION.md) :
// le moteur ne touche ni l'écran ni la carrière, la carrière ne touche pas l'écran, le mode Cartes ne touche pas la sauvegarde de carrière.
// Le code actuel enfreint encore ces règles à quelques endroits : c'est la « dette » listée plus bas, qui ne doit que baisser.
// Le test échoue si une nouvelle infraction apparaît. Quand une dette baisse, il le dit : mettre DETTE à jour dans la même PR.
// Lancer : node tests/test-dependances.js   (aucune dépendance, lit les fichiers comme du texte ; aussi lancé par tests/test-jeu.js)
const fs = require('fs'), path = require('path');
const JS = path.resolve(__dirname, '..', 'js');

const ECRAN = {document: /\bdocument\b/g, '$(': /(^|[^\w$.])\$\(/g, 'render()': /\brender(Vue|Cartes|Menu|Setup|Match)?\(/g, 'modal()': /\bmodal\(/g,
  'toast()': /\btoast\(/g, innerHTML: /\binnerHTML\b/g, 'UI.': /\bUI\./g};
const REGLES = {
  moteur: {...ECRAN, 'G3.': /\bG3\./g, 'SND.': /\bSND\./g, localStorage: /\blocalStorage\b/g, 'S. (carrière)': /(^|[^\w$.])S\./g, 'skillOf()': /\bskillOf\(/g},
  carriere: {...ECRAN, 'G3.': /\bG3\./g, 'SND.': /\bSND\./g},
  cartes: {'save() de carrière': /(^|[^\w$.])save\(\)/g, 'KEY (sauvegarde carrière)': /\bKEY\b/g},
};

// Dette au 7 déc. 2026 (après le rangement #274) : fichier → règle → nombre toléré. Tickets : #265 (moteur sans S), #268 (écrans), #269.
const DETTE = {
  "moteur/joueurs.js": {"S. (carrière)": 2},
  "moteur/match.js": {"S. (carrière)": 13, "skillOf()": 2},
  "carriere/club.js": {"render()": 3, "toast()": 2, "UI.": 2},
  "carriere/installations.js": {"render()": 1, "toast()": 2},
  "carriere/semaine.js": {"render()": 3, "toast()": 1, "UI.": 3},
};

const sansCommentaires = s => s.replace(/\/\*[\s\S]*?\*\//g, '').replace(/(^|[^:'"`\\])\/\/[^\n]*/g, '$1');
const mesure = {};
for (const [dossier, regles] of Object.entries(REGLES)) {
  for (const f of fs.readdirSync(path.join(JS, dossier)).filter(f => f.endsWith('.js')).sort()) {
    const code = sansCommentaires(fs.readFileSync(path.join(JS, dossier, f), 'utf8'));
    for (const [nom, re] of Object.entries(regles)) {
      const n = (code.match(re) || []).length;
      if (n) (mesure[dossier + '/' + f] = mesure[dossier + '/' + f] || {})[nom] = n;
    }
  }
}
if (process.argv[2] === '--dette') { console.log(JSON.stringify(mesure, null, 2)); process.exit(0); }

const pires = [], mieux = [];
for (const f of new Set([...Object.keys(mesure), ...Object.keys(DETTE)]))
  for (const nom of new Set([...Object.keys(mesure[f] || {}), ...Object.keys(DETTE[f] || {})])) {
    const n = (mesure[f] || {})[nom] || 0, max = (DETTE[f] || {})[nom] || 0;
    if (n > max) pires.push(`js/${f} : ${nom} × ${n} (toléré : ${max})`);
    else if (n < max) mieux.push(`js/${f} : ${nom} × ${n} (avant : ${max})`);
  }
const total = o => Object.values(o).reduce((s, x) => s + Object.values(x).reduce((a, b) => a + b, 0), 0);
console.log(`Dépendances entre parties : ${total(mesure)} infraction(s) connue(s) (dette de départ : ${total(DETTE)}).`);
if (mieux.length) console.log('Bravo, la dette baisse : mettre DETTE à jour (node tests/test-dependances.js --dette).\n- ' + mieux.join('\n- '));
if (pires.length) {
  console.log('ÉCHEC : nouvelles infractions aux règles de docs/ORGANISATION.md (passer par une fonction de la bonne partie) :\n- ' + pires.join('\n- '));
  process.exit(1);
}
