// Test d'équilibrage (ticket #116) : simule des saisons entières sans interface
// et vérifie que l'économie, la progression des joueurs et les matchs
// (3c3, 2c2, 1c1) restent dans des bornes raisonnables.
// Lancer : node tests/test-saison.js   (besoin de : npm i playwright three@0.128.0)
// Options : SAISONS=2 GRAINES=12 node tests/test-saison.js
// Les bornes portent sur la MOYENNE des mondes (ticket #267) : un monde tiré au sort peut sortir des bornes
// sans que l'équilibrage soit faux, la moyenne sur 12 graines évite ces faux échecs. Le calendrier
// (saisons jouées, Opens 2c2 et 1c1) reste vérifié monde par monde.
// Les mesures sont écrites dans test-captures/saison.json (ou dans SORTIE=chemin.json).
// JEU_DIR=dossier lance le jeu d'un autre dossier (utilisé par le rapport d'équilibrage, ticket #118).
const {chromium} = require('playwright');
const fs = require('fs'), path = require('path');

const RACINE = path.resolve(process.env.JEU_DIR || path.join(__dirname, '..'));
const SORTIE = path.resolve(process.env.SORTIE || path.join(__dirname, '..', 'test-captures', 'saison.json'));
fs.mkdirSync(path.dirname(SORTIE), {recursive: true});
const SAISONS = +process.env.SAISONS || 2;
const GRAINES = [11, 4242, 987654, 7, 2027, 31337, 555, 8080, 123456, 99, 64000, 4096].slice(0, +process.env.GRAINES || 12);

// Bornes vérifiées. [min, max] ; une mesure hors bornes fait échouer le test.
const BORNES = {
  // Budget de l'équipe du joueur après les saisons, sans aucune gestion, divisé par le budget de départ.
  budgetFinSurDebut: [0.6, 1.3], // 0,6 : accord de Tim le 7 déc. (#243), les graines fixes étaient au bord de 0,7,
  // Note moyenne des joueurs sous contrat dans le monde, à la fin.
  noteMoyenneMonde: [65, 82],
  // Écart de note moyenne du monde entre le début et la fin.
  derivNoteMonde: [-6, 6],
  // Buts par équipe et par manche, pour chaque format.
  buts: [1.5, 3.0],
  // Part des manches qui vont en prolongation.
  prolongations: [0.05, 0.32],
  // Victoires de la meilleure équipe EU contre la dernière.
  meilleureContreDerniere: [0.8, 1.0], // 1,0 : accord de Tim le 7 déc. (#243) ; main dépassait déjà 0,99 sur certains mondes,
};

const dansBornes = (v, [a, b]) => typeof v === 'number' && isFinite(v) && v >= a && v <= b;

(async () => {
  const navigateur = await chromium.launch();
  const erreurs = [];
  const nouvellePage = async () => {
    const page = await (await navigateur.newContext()).newPage();
    page.on('pageerror', e => erreurs.push('Erreur JS : ' + e.message));
    page.on('console', m => {
      if (m.type() === 'error' && !/Failed to load resource/.test(m.text())) erreurs.push('Console : ' + m.text());
    });
    // Pas besoin de la 3D ni d'internet : tout est coupé (le jeu se replie sans Three.js).
    await page.route(/^https?:/, r => r.abort());
    // 60 s et sans attendre la fin du chargement des médias : sur les machines de GitHub à 2 cœurs, 4 onglets qui chargent le jeu
    // en même temps dépassaient parfois 15 à 30 s (échecs au hasard du 8 déc.) ; le test n'a besoin que des scripts du jeu.
    await page.goto('file://' + path.join(RACINE, 'index.html'), {waitUntil: 'domcontentloaded', timeout: 60000});
    await page.waitForFunction(() => window.RLM && typeof newWorld === 'function', null, {timeout: 60000});
    return page;
  };

  // Les mondes sont simulés en parallèle (un onglet par cœur, 4 au plus) pour tenir dans le temps du « Test du jeu ».
  const resultats = new Array(GRAINES.length), file = GRAINES.map((g, i) => i);
  const simuler = async page => { for (let i; (i = file.shift()) !== undefined;) resultats[i] = await mesurer(page, GRAINES[i]); };
  const mesurer = (page, graine) =>
    page.evaluate(({graine, saisons}) => {
      /* global seed, S, newWorld, teamOvr, U, UPG */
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
      // depense = vrai : on achète en plus chaque semaine toutes les améliorations possibles pour les titulaires
      // (par le vrai bouton du jeu), pour mesurer combien de note l'argent peut acheter.
      const carriere = depense => {
        if (depense) { seed = graine; S = null; newWorld(); }
        const eq = Object.values(S.teams).filter(t => t.region === 'EU').sort((a, b) => b.rep - a.rep)[7];
        RLM.startCareer(eq.id, {man: 'Test'});
        // Les titulaires de départ, suivis même s'ils changent d'équipe (un joueur retraité est ignoré).
        const tit = U().starters.map(id => ({id, note: RLM.ovr(S.players[id]), upg: S.players[id].upg || 0}));
        const budget0 = S.budget, s0 = S.season;
        const acheter = () => {
          for (const id of U().starters) {
            const b = document.createElement('button');
            b.dataset.a = 'upg'; b.dataset.id = id; document.body.appendChild(b); b.click(); b.remove();
          }
        };
        let garde = 0;
        while (S.season < s0 + saisons && garde++ < 2000) {
          if (RLM.userMatch()) { RLM.simRest(); continue; }
          if (depense) acheter();
          RLM.advance();
        }
        const restants = tit.filter(t => S.players[t.id]);
        const gain = restants.reduce((s, t) => s + RLM.ovr(S.players[t.id]) - t.note, 0) / Math.max(1, restants.length);
        let achats = 0, paliers = 0;
        for (const t of restants) for (let i = t.upg; i < (S.players[t.id].upg || 0); i++) { achats += UPG.cost[i]; paliers++; }
        return {eq, s0, budget0, gainTitulaires: gain, achats, paliers};
      };
      const note0 = note();
      const c = carriere(false);
      const equipe = c.eq, budget0 = c.budget0, s0 = c.s0;
      const tournois = S.hist.filter(h => h.s < s0 + saisons).map(h => h.name);
      const mesuresMonde = {budgetFin: Math.round(S.budget), budgetFinSurDebut: S.budget / budget0, noteMoyenneMonde: note(), derivNoteMonde: note() - note0, saisonsFinies: S.season - s0};
      const d = carriere(true);
      return {
        graine, equipe: equipe.name, budgetDepart: budget0, ...mesuresMonde,
        gainTitulairesSansGestion: c.gainTitulaires, gainTitulairesAvecAchats: d.gainTitulaires, depenseAmeliorations: d.achats, paliersAchetes: d.paliers,
        meilleureContreDerniere: v / 150, formats,
        tournoisJoues: tournois.length,
        open2c2: tournois.filter(n => /2c2/.test(n)).length, open1c1: tournois.filter(n => /1c1/.test(n)).length,
      };
    }, {graine, saisons: SAISONS});
  const n = Math.max(1, Math.min(4, require('os').cpus().length, GRAINES.length));
  await Promise.all(Array.from({length: n}, async () => simuler(await nouvellePage())));
  await navigateur.close();

  const fautes = [];
  for (const r of resultats) {
    const g = `graine ${r.graine}`;
    if (r.saisonsFinies < SAISONS) fautes.push(`${g} : seulement ${r.saisonsFinies} saison(s) sur ${SAISONS} jouées (blocage du calendrier ?)`);
    if (r.open2c2 < SAISONS || r.open1c1 < SAISONS) fautes.push(`${g} : Open 2c2 ou Open 1c1 absents de l'historique`);
  }
  // Moyennes sur tous les mondes, comparées aux bornes.
  const moy = f => resultats.reduce((s, r) => s + f(r), 0) / resultats.length;
  const moyennes = {formats: {}};
  for (const k of ['budgetFinSurDebut', 'noteMoyenneMonde', 'derivNoteMonde', 'meilleureContreDerniere']) {
    moyennes[k] = moy(r => r[k]);
    if (!dansBornes(moyennes[k], BORNES[k])) fautes.push(`moyenne : ${k} = ${(+moyennes[k]).toFixed(2)}, attendu entre ${BORNES[k][0]} et ${BORNES[k][1]}`);
  }
  for (const f of Object.keys(resultats[0].formats)) {
    const m = moyennes.formats[f] = {buts: moy(r => r.formats[f].buts), prolongations: moy(r => r.formats[f].prolongations)};
    if (!dansBornes(m.buts, BORNES.buts)) fautes.push(`moyenne : ${f}, ${m.buts.toFixed(2)} buts par équipe et par manche, attendu entre ${BORNES.buts[0]} et ${BORNES.buts[1]}`);
    if (!dansBornes(m.prolongations, BORNES.prolongations)) fautes.push(`moyenne : ${f}, ${(m.prolongations * 100).toFixed(0)} % de prolongations, attendu entre ${BORNES.prolongations[0] * 100} et ${BORNES.prolongations[1] * 100} %`);
  }

  fs.writeFileSync(SORTIE, JSON.stringify({saisons: SAISONS, bornes: BORNES, moyennes, resultats, fautes, erreurs}, null, 2));
  console.log(`Équilibrage sur ${SAISONS} saison(s), ${GRAINES.length} monde(s) :`);
  for (const r of resultats) {
    const f = r.formats;
    console.log(`• graine ${r.graine} (${r.equipe}) : budget ${Math.round(r.budgetDepart / 1000)} → ${Math.round(r.budgetFin / 1000)} k€, ` +
      `note moyenne ${r.noteMoyenneMonde.toFixed(1)} (${r.derivNoteMonde >= 0 ? '+' : ''}${r.derivNoteMonde.toFixed(1)}), ` +
      `buts 3c3/2c2/1c1 ${f['3c3'].buts.toFixed(2)}/${f['2c2'].buts.toFixed(2)}/${f['1c1'].buts.toFixed(2)}, ` +
      `meilleure contre dernière ${(r.meilleureContreDerniere * 100).toFixed(0)} %, ` +
      `titulaires ${r.gainTitulairesSansGestion >= 0 ? '+' : ''}${r.gainTitulairesSansGestion.toFixed(1)} sans gestion, ` +
      `${r.gainTitulairesAvecAchats >= 0 ? '+' : ''}${r.gainTitulairesAvecAchats.toFixed(1)} en achetant toutes les améliorations (${r.paliersAchetes} paliers, ${Math.round(r.depenseAmeliorations / 1000)} k€)`);
  }
  const fm = moyennes.formats;
  console.log(`Moyenne : budget ×${moyennes.budgetFinSurDebut.toFixed(2)}, note moyenne ${moyennes.noteMoyenneMonde.toFixed(1)} (${moyennes.derivNoteMonde >= 0 ? '+' : ''}${moyennes.derivNoteMonde.toFixed(1)}), ` +
    `buts 3c3/2c2/1c1 ${fm['3c3'].buts.toFixed(2)}/${fm['2c2'].buts.toFixed(2)}/${fm['1c1'].buts.toFixed(2)}, meilleure contre dernière ${(moyennes.meilleureContreDerniere * 100).toFixed(0)} %`);
  if (erreurs.length) console.log('\nErreurs dans la console :\n- ' + erreurs.join('\n- '));
  if (fautes.length) console.log('\nHors bornes :\n- ' + fautes.join('\n- '));
  if (erreurs.length || fautes.length) process.exit(1);
  console.log('\nÉquilibrage dans les bornes, aucune erreur.');
})();
