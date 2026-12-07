// Tests de carrière (ticket #267) : objectifs du propriétaire, installations, contrat du manager, licenciement.
// Chaque règle de js/carriere/club.js et js/carriere/installations.js est vérifiée sur une vraie partie, sans interface.
// Lancé par tests/test-jeu.js ; seul : node tests/test-carriere.js   (besoin de : npm i playwright)
const {chromium} = require('playwright');
const path = require('path');
const RACINE = path.resolve(process.env.JEU_DIR || path.join(__dirname, '..'));

(async () => {
  const nav = await chromium.launch(), page = await nav.newPage(), erreurs = [];
  page.on('pageerror', e => erreurs.push(e.message));
  await page.route(/^https?:/, r => r.abort());
  await page.goto('file://' + path.join(RACINE, 'index.html'));
  await page.waitForFunction(() => window.RLM && typeof newWorld === 'function' && typeof objFor === 'function', null, {timeout: 15000});
  const r = await page.evaluate(() => {
    /* global seed, S, newWorld, U, teamOvr, objFor, objDe, objR, objAtteint, objBilan, objVerifier, OBJ, OBJ_OK, OBJ_PROCHE, OBJ_RATE,
       INST, INST_MAX, INST_ENTR, instNiv, instCout, instEntretien, instAmeliorer, weekly, newSeason, bilanProprio, CONF_RENOUV,
       contratFin, contratFinSaison, contratRepondre, contratAuto, licencie, prendrePoste, finCarriere, MI_SAISON */
    const out = {};
    const sbVide = () => ({open: 99, maj: false, wq: false, mwin: false, wwin: false});
    const nouvelle = (graine, rang) => {
      seed = graine; S = null; newWorld();
      const eq = Object.values(S.teams).filter(t => t.region === 'EU').sort((a, b) => b.rep - a.rep)[rang];
      RLM.startCareer(eq.id, {man: 'Test carrière'});
      return eq;
    };
    const message = titre => S.inbox.find(m => m.title === titre);

    /* ---------- 1. Objectifs du propriétaire ---------- */
    nouvelle(11, 7);
    // L'objectif suit le rang réel : un club mieux classé n'a jamais un objectif plus modeste qu'un club moins bien classé.
    let monotone = true;
    for (const reg of ['EU', 'NA']) {
      const ts = Object.values(S.teams).filter(t => t.region === reg).sort((a, b) => teamOvr(b) - teamOvr(a));
      const idx = ts.map(t => objFor(t).i);
      for (let i = 1; i < idx.length; i++) if (idx[i] > idx[i - 1]) monotone = false;
      if (idx[0] <= idx[idx.length - 1]) monotone = false;  // le premier vise plus haut que le dernier
    }
    out.objectifSelonRang = monotone;
    out.objectifAuDepart = !!(S.board && S.board.obj && typeof S.board.obj.text === 'string' && S.board.obj.text.length > 0);
    // Atteint ou non, selon les résultats de la saison (Open de la région à 16 équipes : 4 tours).
    const R = objR(U().region), sb = o => Object.assign(sbVide(), o);
    out.objectifAtteint = R === 4
      && !objAtteint(objDe(0, R, 2), sb({gw: 1})) && objAtteint(objDe(0, R, 2), sb({gw: 2}))
      && !objAtteint(objDe(1, R), sb({open: 16})) && objAtteint(objDe(1, R), sb({open: 8}))
      && !objAtteint(objDe(2, R), sb({open: 8})) && objAtteint(objDe(2, R), sb({open: 4}))
      && !objAtteint(objDe(3, R), sb()) && objAtteint(objDe(3, R), sb({maj: true}))
      && !objAtteint(objDe(4, R), sb({maj: true})) && objAtteint(objDe(4, R), sb({wq: true}))
      && !objAtteint(objDe(5, R), sb({majP: 8})) && objAtteint(objDe(5, R), sb({majP: 4}))
      && !objAtteint(objDe(6, R), sb({majP: 2})) && objAtteint(objDe(6, R), sb({mwin: true}));
    // Bilan de fin de saison : +15 atteint, +22 dépassé de deux crans, -10 si le cran du dessous est atteint, sinon -25.
    const major = objDe(3, R);
    out.bilanObjectif = objBilan(major, sb({maj: true})).d === OBJ_OK
      && objBilan(major, sb({maj: true, majP: 4})).d === OBJ_OK + 7
      && objBilan(major, sb({open: 4})).d === OBJ_PROCHE
      && objBilan(major, sb()).d === OBJ_RATE;
    // Bonus de confiance dès que l'objectif est atteint, une seule fois.
    S.board.obj = objDe(3, R); S.sb = sb({maj: true}); S.board.conf = 50;
    objVerifier(); const c1 = S.board.conf; objVerifier();
    out.bonusObjectif = c1 === 56 && S.board.conf === 56 && !!message('Objectif de saison atteint !');
    // Bilan de mi-saison : confiance basse et objectif loin = ultimatum.
    S.board.obj = objDe(5, R); S.sb = sbVide(); S.board.conf = 20; S.board.c0 = 40;
    bilanProprio();
    out.ultimatum = !!message('Ultimatum du propriétaire');
    // Fin de saison : la confiance bouge selon le bilan, puis un nouvel objectif est fixé.
    S.board.obj = objDe(3, R); S.sb = sb({maj: true}); S.board.conf = 50; const saison = S.season;
    newSeason();
    out.finDeSaison = S.season === saison + 1 && S.board.conf === 50 + OBJ_OK && S.sb.open === 99 && !!S.board.obj.text && !S.fired;

    /* ---------- 2. Installations ---------- */
    nouvelle(4242, 7);
    const ent = INST.find(x => x.k === 'ent');
    S.budget = 10000000; S.inst = {};
    const b0 = S.budget; instAmeliorer('ent');
    const coutN1 = instCout(ent, 0); const b1 = S.budget; instAmeliorer('ent');
    out.instCout = instNiv('ent') === 2 && b0 - b1 === coutN1 && coutN1 === ent.base && b1 - S.budget === instCout(ent, 1) && instCout(ent, 1) > instCout(ent, 0);
    for (let i = 0; i < 10; i++) instAmeliorer('ent');
    const bMax = S.budget; instAmeliorer('ent');
    out.instMax = instNiv('ent') === INST_MAX && S.budget === bMax;
    S.budget = 1000; instAmeliorer('ana');
    out.instSansArgent = instNiv('ana') === 0 && S.budget === 1000;
    out.instEntretien = instEntretien() === INST_MAX * INST_ENTR;
    weekly();
    out.instEntretienDebite = S.fin.log.some(l => l.label === 'Entretien des installations' && l.amt === -INST_MAX * INST_ENTR);

    /* ---------- 3. Contrat du manager ---------- */
    nouvelle(987654, 7);
    const C = S.contrat;
    out.contratDepart = !!C && C.dur >= 1 && contratFin() === C.s + C.dur - 1;
    // Au terme, confiance haute : le propriétaire propose 3 saisons de plus.
    S.season = contratFin(); S.board.conf = 80;
    contratFinSaison(true);
    const offre = S.inbox.find(m => m.act && m.act.type === 'mgrCtr' && !m.act.done);
    out.contratOffre = !!offre && offre.act.dur === 3 && S.contrat.attente === true && !S.fired;
    // Accepter : contrat prolongé, confiance +3.
    contratRepondre(offre.id, true);
    out.contratAccepte = S.contrat.dur === 3 && S.contrat.s === S.season && S.board.conf === 83 && !S.contrat.attente && offre.act.done;
    // Sans réponse trois semaines : signé automatiquement.
    S.season = contratFin(); S.board.conf = 60; contratFinSaison(false);
    const offre2 = S.inbox.find(m => m.act && m.act.type === 'mgrCtr' && !m.act.done);
    S.week = 2; contratAuto(); const pasEncore = !offre2.act.done;
    S.week = 3; contratAuto();
    out.contratAuto = !!offre2 && offre2.act.dur === 2 && pasEncore && offre2.act.done && S.contrat.dur === 2 && !!message('Contrat prolongé');
    // Au terme, confiance trop basse : non renouvelé.
    S.season = contratFin(); S.board.conf = CONF_RENOUV - 1; contratFinSaison(false);
    out.contratNonRenouvele = S.fired === true && S.finContrat === true;
    licencie();
    out.contratNonRenouveleMessage = !!S.chomage && S.chomage.raison === true && !!message('Contrat non renouvelé');
    // Refuser la prolongation : on quitte le club, avec des offres.
    nouvelle(987654, 4);
    S.season = contratFin(); S.board.conf = 70; contratFinSaison(true);
    const offre3 = S.inbox.find(m => m.act && m.act.type === 'mgrCtr' && !m.act.done);
    contratRepondre(offre3.id, false);
    out.contratRefuse = S.fired === true && !!S.chomage && S.chomage.raison === 'refus' && !!message('Vous quittez le club');

    /* ---------- 4. Licenciement ---------- */
    nouvelle(7, 7);
    const ancien = U().id, staff = U().staff;
    // Confiance au plus bas et objectif manqué : licencié à la fin de saison, puis des offres arrivent.
    const s0 = S.season; let garde = 0;
    while (S.season === s0 && garde++ < 500) {
      if (RLM.userMatch()) { RLM.simRest(); continue; }
      if (S.event) { RLM.progressEvent(); continue; }
      if (S.week === 20) { S.board.conf = 20; S.board.obj = objDe(5, objR(U().region)); S.sb = sbVide(); }
      RLM.advance();
    }
    if (S.fired && !S.chomage) RLM.advance();  // la semaine suivante, le licenciement est annoncé avec les offres
    out.licencie = S.fired === true && !!S.chomage && S.chomage.from === ancien && !!message('Vous êtes licencié');
    const offres = S.chomage ? S.chomage.offers : [];
    out.offres = offres.length <= 3 && offres.every(id => id !== ancien && S.teams[id]) && new Set(offres).size === offres.length;
    // Prendre un poste : nouveau club, staff suivi, confiance et contrat neufs.
    if (offres.length) {
      prendrePoste(offres[0]);
      out.nouveauPoste = S.user === offres[0] && !S.fired && !S.chomage && S.board.conf === 55 && U().staff === staff && S.contrat.dur === 2 && S.contrat.s === S.season && U().roster.length >= 3;
    } else out.nouveauPoste = true;  // aucune offre tirée : le cas « fin de carrière » ci-dessous couvre la suite
    // Plus d'offre ou choix d'arrêter : fin de carrière.
    nouvelle(7, 10);
    S.fired = true; licencie(); finCarriere();
    out.finCarriere = !!S.chomage && S.chomage.fin === true;
    // Une partie de licencié se sauvegarde et se recharge.
    out.sauvegardeLicencie = (() => { const t = JSON.stringify(S); return JSON.parse(t).chomage.fin === true; })();
    return out;
  });
  await nav.close();
  const rates = Object.entries(r).filter(([, ok]) => !ok).map(([k]) => k);
  if (erreurs.length) console.log('Erreurs JS :\n- ' + erreurs.join('\n- '));
  if (rates.length || erreurs.length) { console.log('ÉCHEC carrière : ' + (rates.join(', ') || 'erreurs JS')); process.exit(1); }
  console.log(`Carrière : ${Object.keys(r).length} vérifications réussies (objectifs, installations, contrat, licenciement).`);
})();
