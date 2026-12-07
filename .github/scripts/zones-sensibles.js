// Compare deux versions du code du jeu (index.html puis tous les js/**/*.js mis bout à bout) et liste les zones « majeures » modifiées :
// moteur de match et économie (règle 3 de CLAUDE.md, ticket #71).
// Usage : node .github/scripts/zones-sensibles.js avant.html apres.html
// Sortie : une zone modifiée par ligne (rien si aucune). Ne lit les fichiers que comme du texte.
const fs = require('fs');

const ZONES = {
  'Économie': ['const PTS', 'const PRIZE', 'const UPG', 'function upgApply', 'const upgCost', 'function value', 'function ask',
    'function budgetFor', 'function sign', 'function applyResults', 'function weekly', 'function aiMarket', 'function newSeason',
    'const SKCR', 'const SKGAIN', 'const ACHAT_REEL'],
  'Moteur de match': ['const AK', 'const GRP', 'const GW', 'const ROLES', 'const ACT', 'const meanA', 'function ovr',
    'function genPlayer', 'function fixStarters', 'const teamOvr', 'function trioSyn', 'const PROG_W', 'function pickW',
    'function mkSide', 'class Game', 'function playGame', 'function postGame', 'function simSeries', 'function aiAdjust'],
};

// Texte d'une définition de premier niveau : de son début jusqu'à la fin du bloc (accolades équilibrées)
// ou jusqu'au « ; » / fin de ligne quand on revient au niveau 0.
function bloc(src, nom) {
  const re = new RegExp('^' + nom.replace(/ /g, '\\s+') + '\\b', 'm');
  const m = re.exec(src);
  if (!m) return null;
  let i = m.index, prof = 0, vu = false;
  for (; i < src.length; i++) {
    const c = src[i];
    if ('{[('.includes(c)) { prof++; vu = true; }
    else if ('}])'.includes(c)) { prof--; if (prof === 0 && nom.startsWith('class')) { i++; break; } }
    else if (prof === 0 && vu && (c === ';' || c === '\n')) break;
    else if (prof === 0 && !vu && c === '\n') break;
  }
  return src.slice(m.index, i).replace(/\s+/g, ' ');
}

const [avant, apres] = process.argv.slice(2).map(f => fs.readFileSync(f, 'utf8'));
for (const [zone, noms] of Object.entries(ZONES))
  for (const nom of noms)
    if (bloc(avant, nom) !== bloc(apres, nom)) console.log(`${zone} : ${nom}`);
