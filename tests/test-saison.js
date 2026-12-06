// Test d'équilibrage (ticket #116) : simule des saisons entières sans interface
// et vérifie que l'économie, la progression des joueurs et les matchs
// (3c3, 2c2, 1c1) restent dans des bornes raisonnables.
// Lancer : node tests/test-saison.js   (besoin de : npm i playwright three@0.128.0)
// Options : SAISONS=2 GRAINES=3 node tests/test-saison.js
// Les mesures sont écrites dans test-captures/saison.json.
const {chromium} = require('playwright');
const fs = require('fs'), path = require('path');

const RACINE = path.resolve(__dirname, '..');
const CAPTURES = path.join(RACINE, 'test-captures');
fs.mkdirSync(CAPTURES, {recursive: true});
const SAISONS = +process.env.SAISONS || 2;
const GRAINES = [11, 4242, 987654].slice(0, +process.env.GRAINES || 3);

// Bornes vérifiées. [min, max] ; une mesure hors bornes fait échouer le test.
const BORNES = {
  // Budget de l'équipe du joueur après les saisons, sans aucune gestion, divisé par le budget de départ.
  budgetFinSurDebut: [0.7, 1.3],
  // Note moyenne des joueurs sous contrat dans le monde, à la fin.
  noteMoyenneMonde: [65, 82],
  // Écart de note moyenne du monde entre le début et la fin.
  derivNoteMonde: [-6, 6],
  // Buts par équipe et par manche, pour chaque format.
  buts: [1.5, 3.0],
  // Part des manches qui vont en prolongation.
  prolongations: [0.05, 0.32],
  // Victoires de la meilleure équipe EU contre la dernière.
  meilleureContreDerniere: [0.8, 0.99],
};

const dansBornes = (v, [a, b]) => typeof v === 'number' && isFinite(v) && v >= a && v <= b;

(async () => {
  const navigateur = await chromium.launch();
  const page = await navigateur.newPage();
  const erreurs = [];
  page.on('pageerror', e => erreurs.push('Erreur JS : ' + e.message));
  page.on('console', m => {
    if (m.type() === 'error' && !/Failed to load resource/.test(m.text())) erreurs.push('Console : ' + m.text());
  });
  // Pas besoin de la 3D ni d'internet : tout est coupé (le jeu se replie sans Three.js).
  await page.route(/^https?:/, r => r.abort());
  await page.goto('file://' + path.join(RACINE, 'index.html'));
  await page.waitForFunction(() => window.RLM && typeof newWorld === 'function', null, {timeout: 15000});

  const resultats = [];
  for (const graine of GRAINES) {
    const r = await page.evaluate(({graine, saisons}) => {
      /* global seed, S, newWorld, teamOvr */
      seed = graine; S = null; newWorld();
      const note = () => {
        const ps = Object.values(S.players).filter(p => p.team);
        return ps.reduce((s, p) => s + RLM.ovr(p), 0) / ps.length;
      };
      const eu = Object.values(S.teams).filter(t => t.region === 'EU').sort((a, b) => b.rep - a.rep);
      // Moteur : 150 matchs par format entre équipes EU.
      const formats = {};
      for (const n of [3, 2, 1]) {
        let buts = 0, ot = 0;
        for (let i = 0; i < 150; i++) {
          const g = RLM.gameN(eu[i % 16], eu[(i * 7 + 3) % 16], n);
          buts += g.sc[0] + g.sc[1]; ot += g.ot ? 1 : 0;
        }
        formats[n + 'c' + n] = {buts: buts / 300, prolongations: ot / 150};
      }
      // Meilleure et dernière équipe EU selon la note de leurs titulaires (pas la réputation).
      const parNote = eu.slice().sort((a, b) => teamOvr(b) - teamOvr(a));
      let v = 0;
      for (let i = 0; i < 150; i++) if (RLM.game(parNote[0], parNote[parNote.length - 1])) v++;
      // Carrière avec la 8e équipe EU, saisons simulées sans aucune gestion.
      const equipe = eu[7];
      const note0 = note();
      RLM.startCareer(equipe.id, {man: 'Test'});
      const budget0 = S.budget, s0 = S.season;
      let garde = 0;
      while (S.season < s0 + saisons && garde++ < 2000) {
        if (RLM.userMatch()) { RLM.simRest(); continue; }
        RLM.advance();
      }
      const tournois = S.hist.filter(h => h.s < s0 + saisons).map(h => h.name);
      return {
        graine, equipe: equipe.name, saisonsFinies: S.season - s0,
        budgetDepart: budget0, budgetFin: Math.round(S.budget), budgetFinSurDebut: S.budget / budget0,
        noteMoyenneMonde: note(), derivNoteMonde: note() - note0,
        meilleureContreDerniere: v / 150, formats,
        tournoisJoues: tournois.length,
        open2c2: tournois.filter(n => /2c2/.test(n)).length, open1c1: tournois.filter(n => /1c1/.test(n)).length,
      };
    }, {graine, saisons: SAISONS});
    resultats.push(r);
  }
  await navigateur.close();

  const fautes = [];
  for (const r of resultats) {
    const g = `graine ${r.graine}`;
    if (r.saisonsFinies < SAISONS) fautes.push(`${g} : seulement ${r.saisonsFinies} saison(s) sur ${SAISONS} jouées (blocage du calendrier ?)`);
    if (r.open2c2 < SAISONS || r.open1c1 < SAISONS) fautes.push(`${g} : Open 2c2 ou Open 1c1 absents de l'historique`);
    for (const k of ['budgetFinSurDebut', 'noteMoyenneMonde', 'derivNoteMonde', 'meilleureContreDerniere'])
      if (!dansBornes(r[k], BORNES[k])) fautes.push(`${g} : ${k} = ${(+r[k]).toFixed(2)}, attendu entre ${BORNES[k][0]} et ${BORNES[k][1]}`);
    for (const [f, m] of Object.entries(r.formats)) {
      if (!dansBornes(m.buts, BORNES.buts)) fautes.push(`${g} : ${f}, ${m.buts.toFixed(2)} buts par équipe et par manche, attendu entre ${BORNES.buts[0]} et ${BORNES.buts[1]}`);
      if (!dansBornes(m.prolongations, BORNES.prolongations)) fautes.push(`${g} : ${f}, ${(m.prolongations * 100).toFixed(0)} % de prolongations, attendu entre ${BORNES.prolongations[0] * 100} et ${BORNES.prolongations[1] * 100} %`);
    }
  }

  fs.writeFileSync(path.join(CAPTURES, 'saison.json'), JSON.stringify({saisons: SAISONS, bornes: BORNES, resultats}, null, 2));
  console.log(`Équilibrage sur ${SAISONS} saison(s), ${GRAINES.length} monde(s) :`);
  for (const r of resultats) {
    const f = r.formats;
    console.log(`• graine ${r.graine} (${r.equipe}) : budget ${Math.round(r.budgetDepart / 1000)} → ${Math.round(r.budgetFin / 1000)} k€, ` +
      `note moyenne ${r.noteMoyenneMonde.toFixed(1)} (${r.derivNoteMonde >= 0 ? '+' : ''}${r.derivNoteMonde.toFixed(1)}), ` +
      `buts 3c3/2c2/1c1 ${f['3c3'].buts.toFixed(2)}/${f['2c2'].buts.toFixed(2)}/${f['1c1'].buts.toFixed(2)}, ` +
      `meilleure contre dernière ${(r.meilleureContreDerniere * 100).toFixed(0)} %`);
  }
  if (erreurs.length) console.log('\nErreurs dans la console :\n- ' + erreurs.join('\n- '));
  if (fautes.length) console.log('\nHors bornes :\n- ' + fautes.join('\n- '));
  if (erreurs.length || fautes.length) process.exit(1);
  console.log('\nÉquilibrage dans les bornes, aucune erreur.');
})();
