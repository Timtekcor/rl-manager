// Rapport d'équilibrage (ticket #118) : compare les mesures de tests/test-saison.js
// sur main (avant) et sur la branche de la PR (après), et écrit un tableau en Markdown.
// Usage : node .github/scripts/rapport-equilibrage.js avant.json apres.json > rapport.md
const fs = require('fs');

const lire = f => { try { return JSON.parse(fs.readFileSync(f, 'utf8')); } catch (e) { return null; } };
const [avant, apres] = process.argv.slice(2).map(lire);

const moy = (r, f) => r && r.resultats && r.resultats.length ? r.resultats.reduce((s, x) => s + f(x), 0) / r.resultats.length : NaN;
const MESURES = [
  ['Budget de fin / budget de départ (sans gestion)', x => x.budgetFinSurDebut, v => '×' + v.toFixed(2), 'budgetFinSurDebut'],
  ['Budget de départ (k€)', x => x.budgetDepart / 1000, v => v.toFixed(0)],
  ['Budget de fin (k€)', x => x.budgetFin / 1000, v => v.toFixed(0)],
  ['Note moyenne des joueurs sous contrat', x => x.noteMoyenneMonde, v => v.toFixed(1), 'noteMoyenneMonde'],
  ['Dérive de la note moyenne', x => x.derivNoteMonde, v => (v >= 0 ? '+' : '') + v.toFixed(1), 'derivNoteMonde'],
  ['Buts par équipe et par manche, 3c3', x => x.formats['3c3'].buts, v => v.toFixed(2), 'buts'],
  ['Buts par équipe et par manche, 2c2', x => x.formats['2c2'].buts, v => v.toFixed(2), 'buts'],
  ['Buts par équipe et par manche, 1c1', x => x.formats['1c1'].buts, v => v.toFixed(2), 'buts'],
  ['Prolongations, 3c3', x => x.formats['3c3'].prolongations, v => (v * 100).toFixed(0) + ' %', 'prolongations'],
  ['Prolongations, 2c2', x => x.formats['2c2'].prolongations, v => (v * 100).toFixed(0) + ' %', 'prolongations'],
  ['Prolongations, 1c1', x => x.formats['1c1'].prolongations, v => (v * 100).toFixed(0) + ' %', 'prolongations'],
  ['Note des titulaires de départ, sans gestion', x => x.gainTitulairesSansGestion, v => (v >= 0 ? '+' : '') + v.toFixed(1)],
  ['Note des titulaires de départ, en achetant toutes les améliorations', x => x.gainTitulairesAvecAchats, v => (v >= 0 ? '+' : '') + v.toFixed(1)],
  ['Paliers d\'amélioration achetés (3 titulaires)', x => x.paliersAchetes, v => v.toFixed(1)],
  ['Dépense en améliorations (k€)', x => x.depenseAmeliorations / 1000, v => v.toFixed(0)],
  ['Meilleure équipe EU contre la dernière', x => x.meilleureContreDerniere, v => (v * 100).toFixed(0) + ' %', 'meilleureContreDerniere'],
];

const lignes = ['<!-- rapport-equilibrage -->', '## Rapport d\'équilibrage', ''];
if (!apres) {
  lignes.push('La simulation de la branche n\'a pas pu se faire : voir les journaux de l\'action « Rapport d\'équilibrage ».');
} else {
  const bornes = apres.bornes || {};
  const n = apres.resultats.length;
  lignes.push(`${apres.saisons} saison(s) simulée(s) dans ${n} monde(s), avec une équipe moyenne qu'on ne gère pas. Moyenne des ${n} mondes, main contre cette PR.`, '');
  lignes.push('| Mesure | main | Cette PR | Écart | Bornes du test |', '| --- | --- | --- | --- | --- |');
  for (const [nom, f, fmt, cle] of MESURES) {
    const a = moy(avant, f), b = moy(apres, f);
    const ok = cle && bornes[cle] ? (b >= bornes[cle][0] && b <= bornes[cle][1]) : true;
    const ecart = isFinite(a) && isFinite(b) ? (Math.abs(b - a) < 1e-9 ? '=' : (b > a ? '+' : '−') + fmt(Math.abs(b - a)).replace(/^[×+]/, '')) : '';
    const borne = cle && bornes[cle] ? `${fmt(bornes[cle][0])} à ${fmt(bornes[cle][1])}${ok ? '' : ' ⚠️ hors bornes'}` : '';
    lignes.push(`| ${nom} | ${isFinite(a) ? fmt(a) : '–'} | ${isFinite(b) ? fmt(b) : '–'} | ${ecart} | ${borne} |`);
  }
  const fautes = (apres.fautes || []).concat(apres.erreurs || []);
  lignes.push('', fautes.length ? '**Le test d\'équilibrage échoue sur cette PR :**\n\n- ' + fautes.join('\n- ') : 'Toutes les mesures de cette PR sont dans les bornes du test.');
  if (!avant) lignes.push('', '_Mesures de main indisponibles : seule la colonne « Cette PR » est remplie._');
}
lignes.push('', '_Mis à jour automatiquement à chaque push sur une PR étiquetée `majeur` (`.github/workflows/rapport-equilibrage.yml`)._');
process.stdout.write(lignes.join('\n') + '\n');
