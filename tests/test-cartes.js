// Test du multijoueur « mode Cartes » (ticket #170) : la tuile s'ouvre, le pack de départ donne une équipe complète,
// un pack s'achète, un match 3D se joue puis un match en résultat direct, le code d'équipe d'un ami se relit,
// sans erreur console et sans toucher au tirage ni à la sauvegarde de la carrière.
// Lancé par tests/test-jeu.js ; seul : node tests/test-cartes.js   (besoin de : npm i playwright three@0.128.0)
const {chromium} = require('playwright');
const fs = require('fs'), path = require('path');

const RACINE = path.resolve(__dirname, '..');
const THREE = path.dirname(require.resolve('three/package.json'));
const CAPTURES = path.join(RACINE, 'test-captures');
fs.mkdirSync(CAPTURES, {recursive: true});

(async () => {
  const navigateur = await chromium.launch({args: ['--use-gl=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist']});
  const page = await navigateur.newPage({viewport: {width: 1400, height: 900}});
  const erreurs = [];
  page.on('pageerror', e => erreurs.push('Erreur JS : ' + e.message));
  page.on('console', m => { if (m.type() === 'error' && !/Failed to load resource/.test(m.text())) erreurs.push('Console : ' + m.text()); });
  const routeur = r => {
    const url = r.request().url();
    if (/three(@0\.128\.0|\.js\/r128)/.test(url)) {
      const f = url.includes('examples/js/') ? path.join(THREE, 'examples/js', url.split('examples/js/')[1]) : path.join(THREE, 'build/three.min.js');
      return r.fulfill({body: fs.readFileSync(f), contentType: 'application/javascript'});
    }
    return r.abort();
  };
  await page.route(/^https?:/, routeur);
  const etape = async (nom, fn) => { process.stdout.write('• ' + nom + ' … '); const t0 = Date.now(); await fn(); console.log('ok' + (process.env.CHRONO ? ` (${((Date.now() - t0) / 1000).toFixed(1)} s)` : '')); };
  let echec = null;
  try {
    await page.goto('file://' + path.join(RACINE, 'index.html'));
    await page.waitForSelector('.tuile.t-multi', {timeout: 15000});
    const avant = await page.evaluate(() => ({seed, save: localStorage.getItem('rlm-save-v1')}));

    await etape('La tuile Multijoueur ouvre le mode Cartes', async () => {
      await page.click('.tuile.t-multi');
      await page.waitForSelector('.kx-tabs', {timeout: 10000});
    });
    await etape('Le pack de départ donne une équipe complète', async () => {
      await page.click('[data-x=tab][data-v=packs]');
      await page.click('[data-x=ouvrir]');
      await page.keyboard.press('Escape');
      await page.waitForSelector('[data-x=fermer]', {timeout: 8000});
      await page.click('[data-x=fermer]');
      const e = await page.evaluate(() => ({ok: CARTES.equipe().ok, staff: Object.values(CARTES.CS.eq.s).filter(Boolean).length, n: CARTES.CS.col.length}));
      if (!e.ok || e.staff !== 4) throw new Error('équipe incomplète : ' + JSON.stringify(e));
    });
    await etape('Un pack Bronze s’achète avec des crédits', async () => {
      const cr = await page.evaluate(() => CARTES.CS.cr);
      await page.click('[data-x=acheter][data-v=bronze]');
      await page.keyboard.press('Escape');
      await page.waitForSelector('[data-x=fermer]', {timeout: 8000});
      await page.click('[data-x=fermer]');
      const apres = await page.evaluate(() => CARTES.CS.cr);
      if (apres > cr - 600 + 2000) throw new Error('crédits non débités');
    });
    await etape('L’ouverture de pack se joue en entier, puis une grosse carte a droit à sa révélation', async () => {
      await page.evaluate(() => { CARTES.CS.sac.push('bronze'); render(); });
      await page.click('[data-x=ouvrir]');
      await page.waitForSelector('.pkx');
      // 45 s : le contenu du pack dépend de l’heure (CS.seed) ; avec une grosse carte, l’animation dure plus longtemps, et la 3D logicielle de la CI est lente (échecs à 15 s sur #229 et #247)
      await page.waitForFunction(() => PACKFX.etat && PACKFX.etat.pret, null, {timeout: 45000});
      const dos = await page.evaluate(() => document.querySelectorAll('.pkx-c:not(.vu)').length);
      if (dos) throw new Error(dos + ' carte(s) encore face cachée');
      await page.click('.pkx [data-x=fermer]');
      if (await page.$('.pkx')) throw new Error('l’animation reste affichée après « Continuer »');
      // une Légende : indices (pays, poste, club), carte dans l'ombre, puis révélation
      const phases = await page.evaluate(async () => {
        const p = CARTES.pool().pl.slice().sort((a, b) => b.o - a.o)[0];
        const cards = [{t: 'p', k: p.k, v: 'legende', u: 'test1', nw: 1}];
        CX.open = {id: 'premium', cards, best: cards[0], step: 'fx'}; render(); PACKFX.joue(CX.open);
        const vues = new Set();
        for (let i = 0; i < 400 && !PACKFX.etat.pret; i++) { vues.add(PACKFX.etat.phase); await new Promise(r => setTimeout(r, 50)); }
        return [...vues];
      });
      for (const ph of ['indices', 'montee', 'carte', 'fin']) if (!phases.includes(ph)) throw new Error('étape manquante : ' + ph + ' (vues : ' + phases + ')');
      await page.keyboard.press('Escape');
      if (await page.$('.pkx')) throw new Error('Échap ne ferme pas le contenu du pack');
    });
    await etape('Un match de division se joue en 3D', async () => {
      await page.click('[data-x=tab][data-v=jouer]');
      await page.click('[data-x=jouer][data-v=div]');
      await page.waitForSelector('#cxA', {timeout: 8000});
      await page.waitForTimeout(4000);
      // consignes pendant le match : T ouvre le panneau, un plan de jeu s'applique tout de suite en solo
      await page.keyboard.press('t');
      await page.click('[data-x=cons][data-k=plan][data-v=toff]');
      await page.keyboard.press('ArrowLeft');
      const t = await page.evaluate(() => ({tac: {...CX.m.g.s[0].tac}, vis: CX.m.vis.plan, feed: document.querySelector('#cxFeed .tc')?.textContent || '', on: document.querySelector('[data-x=cons][data-v=off]')?.classList.contains('on')}));
      if (t.vis !== 'off' || t.tac.tempo !== 2 || t.tac.press !== 1 || t.tac.boost !== 1 || !/offensif/.test(t.feed) || !t.on) throw new Error('consignes en solo fausses : ' + JSON.stringify(t));
      await page.screenshot({path: path.join(CAPTURES, 'cartes-match.png')});
      await page.click('[data-x=finir]');
      await page.waitForSelector('[data-x=apres]', {timeout: 8000});
      await page.click('[data-x=apres]');
    });
    await etape('Résultat direct et défi entre amis', async () => {
      await page.click('[data-x=jouer][data-v=divd]');
      await page.click('[data-x=apres]');
      const code = await page.evaluate(() => CARTES.code());
      await page.fill('#kxCode', code);
      await page.click('[data-x=ami]');
      await page.click('[data-x=finir]');
      await page.click('[data-x=apres]');
      const r = await page.evaluate(() => ({h: CARTES.CS.hist.length, v: CARTES.CS.sem.v, pts: CARTES.CS.sem.pts}));
      if (r.h !== 3 || r.pts !== r.v * 3) throw new Error('résultats non enregistrés : ' + JSON.stringify(r));
    });
    await etape('La chimie compte de 0 à 3 par joueur, seulement à son poste', async () => {
      const r = await page.evaluate(() => {
        const P = CARTES.pool(), cl = {};
        for (const p of P.pl) if (p.club) (cl[p.club] = cl[p.club] || []).push(p);
        // un trio du même club avec un joueur par poste possible
        let trio = null;
        for (const l of Object.values(cl)) { if (l.length < 3) continue; const t = cPlace(l.slice(0, 3), null); if (t.every((p, i) => cPoste(p, i))) { trio = t; break; } }
        if (!trio) return {skip: true};
        const ok = cChimie(trio, null).map(x => x.v), hp = cChimie([trio[2], trio[0], trio[1]], null).map(x => x.v);
        return {ok, hp, ui: document.querySelectorAll('.kx-pos .kx-dia').length};
      });
      if (r.skip) return;
      if (r.ok.some(v => v < 2)) throw new Error('un trio du même club devrait avoir au moins 2 points chacun : ' + r.ok);
      if (Math.max(...r.ok) > 3) throw new Error('la chimie dépasse 3');
      if (r.ui !== 0 && r.ui !== 3) throw new Error('losanges de chimie mal affichés');
    });
    await etape('Paliers, points de la semaine, récompenses du jeudi et fin de saison', async () => {
      const r = await page.evaluate(() => {
        const C = CARTES.CS, sv = JSON.stringify(C), out = {};
        // victoires de suite : +1, +1, puis +2 paliers ; montée au-delà de 5 paliers
        C.div = 10; C.pal = 0; C.serie = 0;
        const gagne = w => { CX.m = {res: null, g: {sc: w ? [3, 0] : [0, 3], s: [{pl: []}], mvp: null, done: true}, W: {}, adv: {name: 'X'}, mode: 'div', ms: 1}; cMs = (m, f) => null; cFin(); };
        const cMs0 = cMs;
        gagne(1); gagne(1); out.p2 = C.pal; gagne(1); out.p3 = C.pal; out.div = C.div;
        gagne(0); out.perdu = [C.div, C.pal, C.serie];
        cMs = cMs0;
        // semaine suivante : la récompense de base est prête, puis on la récupère
        C.sem.pts = 15; const pk = C.sac.length, cr = C.cr;
        CX.now = Date.now() + 7 * 864e5; CARTES.tick(); out.recs = C.recs.length; CARTES.recup(); out.gainPk = C.sac.length - pk; out.gainCr = C.cr - cr;
        // fin de saison : 2 divisions plus bas
        const d0 = C.div; CX.now = Date.now() + 5 * 7 * 864e5; CARTES.tick(); out.saison = [d0, C.div];
        CX.now = 0; CX.view = 'hub'; CX.m = null;
        Object.assign(C, JSON.parse(sv)); cSave(); render();
        return out;
      });
      if (r.p2 !== 2 || r.p3 !== 4) throw new Error('paliers faux : ' + JSON.stringify(r));
      if (r.perdu[1] !== 3 || r.perdu[2] !== 0) throw new Error('défaite mal comptée : ' + JSON.stringify(r));
      if (r.recs !== 1 || r.gainPk < 1 || r.gainCr <= 0) throw new Error('récompense de la semaine absente : ' + JSON.stringify(r));
      if (r.saison[1] !== Math.min(10, r.saison[0] + 2)) throw new Error('fin de saison fausse : ' + JSON.stringify(r));
      await page.keyboard.press('Escape');
    });
    await etape('Objectifs du jour et de la semaine, passe de saison', async () => {
      const r = await page.evaluate(() => {
        const C = CARTES.CS, sv = JSON.stringify(C);
        CARTES.tick();
        const out = {d: C.obj.d.length, w: C.obj.w.length};
        // un même jour donne les mêmes objectifs
        const ids = C.obj.d.map(o => o.id).join(); C.obj.dj = -1; CARTES.tick(); out.memes = C.obj.d.map(o => o.id).join() === ids;
        // plafond des points de match par jour, puis niveaux du passe
        C.passe = {sais: C.sais, xp: 0, nv: 0, j: C.passe.j}; C.passe.j.xp = 0;
        let m = 0; for (let i = 0; i < 10; i++) m += CARTES.xp(120, true).n; out.plafond = m;
        const sac = C.sac.length, cr = C.cr; CARTES.xp(3000, false); out.nv = C.passe.nv; out.recu = C.sac.length - sac + (C.cr > cr ? 1 : 0);
        // un objectif se remplit et rapporte des points
        const o = C.obj.d[0], xp0 = C.passe.xp;
        for (let i = 0; i < 30; i++) CARTES.objEv({mode: i % 2 ? 'ami' : 'div', win: true, sc: [4, 0], chT: 9, bt: {bronze: 1, argent: 1}, serie: 3, promo: true, pack: 1});
        out.fini = C.obj.d.every(x => x.ok) && C.obj.w.every(x => x.ok); out.gain = C.passe.xp > xp0;
        UI.menu = 'multi'; CX.tab = 'obj'; try { render(); } catch (e) { out.err = e.message; } out.ui = document.querySelectorAll('.kx-pn').length + document.querySelectorAll('.kx-ob').length;
        Object.assign(C, JSON.parse(sv)); cSave(); CX.tab = 'jouer'; render();
        return out;
      });
      if (r.d !== 3 || r.w !== 5 || !r.memes) throw new Error('objectifs mal tirés : ' + JSON.stringify(r));
      if (r.plafond !== 400) throw new Error('plafond de points par jour faux : ' + r.plafond);
      if (r.nv !== 5 || r.recu < 3) throw new Error('niveaux du passe faux : ' + JSON.stringify(r));
      if (!r.fini || !r.gain) throw new Error('objectifs jamais terminés : ' + JSON.stringify(r));
      if (r.ui !== 38) throw new Error('écran des objectifs incomplet : ' + r.ui);
    });
    await etape('Un défi de composition échange 3 cartes contre un pack', async () => {
      await page.evaluate(() => { UI.menu = 'multi'; for (let i = 0; i < 4; i++) CARTES.ouvrir('bronze'); render(); });
      await page.click('[data-x=tab][data-v=defis]');
      await page.click('[data-x=defi][data-v=bronze]');
      await page.click('[data-x=defauto]');
      const avant = await page.evaluate(() => ({col: CARTES.CS.col.length, sac: CARTES.CS.sac.length, sel: CX.def.sel.slice(), eq: [...CARTES.CS.eq.p]}));
      if (avant.sel.some(u => !u) || avant.sel.some(u => avant.eq.includes(u))) throw new Error('remplissage automatique faux : ' + JSON.stringify(avant));
      await page.click('[data-x=defvalider]');
      const apres = await page.evaluate(() => ({col: CARTES.CS.col.length, sac: CARTES.CS.sac.length, def: CARTES.CS.def.bronze.n}));
      if (apres.col !== avant.col - 3 || apres.sac !== avant.sac + 1 || apres.def !== 1) throw new Error('échange non fait : ' + JSON.stringify(apres));
    });
    await etape('Monde inventé : une ancienne carte prend le nom du joueur inventé (#313)', async () => {
      const r = await page.evaluate(() => {
        const P = cPool().P, nv = Object.keys(P)[5], ancien = 'Ancien Nom Test';
        CNOMS[hNom(ancien)] = nv;
        const o = {col: [{u: 1, t: 'p', k: ancien}, {u: 2, t: 'p', k: nv}], code: [[ancien, ''], [nv, 'feu', 2]], sac: ['depart']};
        cNomsInventes(o); delete CNOMS[hNom(ancien)];
        return {a: o.col[0].k === nv, b: o.col[1].k === nv, c: o.code[0][0] === nv && o.code[1][0] === nv, d: o.sac[0] === 'depart'};
      });
      if (!r.a || !r.b || !r.c || !r.d) throw new Error('migration des noms fausse : ' + JSON.stringify(r));
    });
    await etape('Jeu en ligne : sans accord rien ne part, avec l’accord et la base on publie et on trouve un manager', async () => {
      const r = await page.evaluate(async () => {
        const out = {horsLigne: EL.etat};
        // base simulée (même interface que supabase-js) : vérifie la publication et la recherche d'adversaire
        const lignes = [];
        window.supabase = {createClient: () => ({
          auth: {getSession: async () => ({data: {session: null}}), signInAnonymously: async () => ({data: {session: {user: {id: 'moi'}}}, error: null})},
          from: () => { const q = {select: () => q, order: () => q, upsert: async row => { lignes.push(row); return {error: null}; },
            limit: async () => ({data: [{user_id: 'autre', pseudo: 'Rival', division: 9, palier: 2, victoires: 5, defaites: 1, note: 70}, {user_id: 'moi', pseudo: 'Moi', division: 10, palier: 0, victoires: 1, defaites: 0, note: 67}], error: null})}; return q; },
          rpc: async (f, a) => ({data: [{user_id: 'autre', pseudo: 'Rival', code: CARTES.code(), division: a.p_div}], error: null})})};
        // sans l'accord du joueur (#314), rien ne part en ligne
        localStorage.removeItem('rlm_enligne_ok'); EL.etat = 'off'; EL.p = null; EL.pub = 0;
        out.sansAccord = (await ENLIGNE.publier(true)) === false && lignes.length === 0;
        localStorage.setItem('rlm_enligne_ok', '1');
        EL.etat = 'off'; EL.p = null; EL.pub = 0; EL.essai = null;
        out.pub = await ENLIGNE.publier(true); out.ligne = lignes[0];
        const o = await ENLIGNE.adversaire(CARTES.CS.div); out.adv = o && {name: o.name, enligne: o.enligne, n: o.c.length};
        UI.menu = 'multi'; CARTES.CS.adv = null; CX.tab = 'jouer'; render(); await new Promise(f => setTimeout(f, 50));
        out.affiche = CARTES.CS.adv && CARTES.CS.adv.enligne && !!document.querySelector('.kx-enl');
        await new Promise(f => setTimeout(f, 50)); out.cls = document.querySelectorAll('.kx-cls li').length; out.moi = !!document.querySelector('.kx-cls li.moi'); out.palier = 'palier' in out.ligne;
        CARTES.CS.adv = null; cSave(); delete window.supabase; EL.etat = 'err'; render();
        return out;
      });
      if (r.horsLigne === 'on') throw new Error('sans accord ni réseau, le jeu ne doit pas être en ligne : ' + r.horsLigne);
      if (!r.sansAccord) throw new Error('sans l’accord du joueur, le jeu a publié en ligne');
      if (!r.pub || !r.ligne || r.ligne.user_id !== 'moi' || !/^RLMC1\./.test(r.ligne.code) || r.ligne.division !== undefined && typeof r.ligne.division !== 'number') throw new Error('publication fausse : ' + JSON.stringify(r.ligne));
      if (!r.adv || r.adv.name !== 'Rival' || r.adv.n !== 3) throw new Error('adversaire en ligne faux : ' + JSON.stringify(r.adv));
      if (!r.affiche) throw new Error('l’adversaire en ligne n’est pas affiché');
      if (r.cls !== 2 || !r.moi || !r.palier) throw new Error('classement en ligne faux : ' + JSON.stringify({cls: r.cls, moi: r.moi, palier: r.palier}));
    });
    await etape('Match en direct : salon à code, même match chez l’hôte et l’invité', async () => {
      const r = await page.evaluate(async () => {
        const envoyes = [], dort = ms => new Promise(f => setTimeout(f, ms)), out = {};
        const chan = {on: () => chan, subscribe: f => { f('SUBSCRIBED'); return chan; }, send: m => { envoyes.push(m.payload); }};
        window.supabase = {createClient: () => ({
          auth: {getSession: async () => ({data: {session: {user: {id: 'moi'}}}})},
          from: () => { const q = {select: () => q, order: () => q, limit: async () => ({data: [], error: null}), upsert: async () => ({error: null})}; return q; },
          rpc: async () => ({data: [], error: null}), channel: () => chan, removeChannel: () => {}})};
        localStorage.setItem('rlm_enligne_ok', '1'); EL.etat = 'off'; EL.p = null; LV.delai = 20; UI.menu = 'multi'; CX.tab = 'jouer'; CX.view = 'hub'; render();
        // hôte : crée le salon, reçoit l'équipe de l'invité, répond « go » et lance le match
        await lvCreer(); out.code = LV.code; out.attente = LV.etat; out.ui = !!document.querySelector('.kx-salon');
        ENLIGNE.lvRecu({t: 'salut', code: CARTES.code(), ps: 'Invité'});
        const go = envoyes.find(p => p.t === 'go'); out.go = !!go;
        await dort(80); out.hote = CX.view === 'match' && CX.m.mode === 'direct' && CX.m.moi === 0;
        cFin(); const scH = [...CX.m.g.sc]; out.hist = CARTES.CS.hist[0].direct === 1;
        // invité : rejoint, envoie « salut », reçoit le même « go » : même match, vu de l'autre côté
        CX.view = 'hub'; CX.m = null; await lvRejoindre('ABCD'); out.salut = envoyes.some(p => p.t === 'salut' && /^RLMC1\./.test(p.code));
        ENLIGNE.lvRecu({...go, icode: LV.icode}); await dort(80);
        out.invite = CX.view === 'match' && CX.m.moi === 1;
        CX.m.g = null; CX.m = null; CX.view = 'hub';
        CARTES.live({hcode: go.hcode, icode: go.icode, hps: go.hps, ips: go.ips, seed: go.seed, moi: 1}); cFin();
        out.meme = JSON.stringify(CX.m.g.sc) === JSON.stringify(scH);
        out.oriente = JSON.stringify(CARTES.CS.hist[0].sc) === JSON.stringify([scH[1], scH[0]]);
        lvFermer(); delete window.supabase; EL.etat = 'err'; CX.view = 'hub'; CX.m = null; render();
        return out;
      });
      if (!/^[A-Z0-9]{4}$/.test(r.code || '') || r.attente !== 'attente' || !r.ui) throw new Error('salon mal créé : ' + JSON.stringify(r));
      if (!r.go || !r.hote || !r.hist) throw new Error('match en direct côté hôte faux : ' + JSON.stringify(r));
      if (!r.salut || !r.invite) throw new Error('match en direct côté invité faux : ' + JSON.stringify(r));
      if (!r.meme || !r.oriente) throw new Error('l’hôte et l’invité ne voient pas le même match : ' + JSON.stringify(r));
    });
    await etape('Consignes en direct : deux écrans, chaque consigne tombe à la même action, même match', async () => {
      // deuxième joueur dans un autre navigateur (stockage séparé) ; le canal Realtime est simulé par un relais entre les deux pages
      const ctx2 = await navigateur.newContext({viewport: {width: 640, height: 400}}), p2 = await ctx2.newPage();
      await page.setViewportSize({width: 640, height: 400}); // petite 3D : deux pages en rendu logiciel
      p2.on('pageerror', e => erreurs.push('Erreur JS (invité) : ' + e.message));
      p2.on('console', m => { if (m.type() === 'error' && !/Failed to load resource/.test(m.text())) erreurs.push('Console (invité) : ' + m.text()); });
      // l'invité reprend la collection de l'hôte (plus rapide que d'ouvrir le pack de départ en 3D logicielle)
      await ctx2.addInitScript(v => { if (!localStorage.getItem('rlm-cartes-v1')) localStorage.setItem('rlm-cartes-v1', v); }, await page.evaluate(() => localStorage.getItem('rlm-cartes-v1')));
      const relais = {n: 0};
      await page.exposeFunction('__relais', q => { relais.n++; return p2.evaluate(x => ENLIGNE.lvRecu(x), q).catch(() => {}); });
      await p2.exposeFunction('__relais', q => { relais.n++; return page.evaluate(x => ENLIGNE.lvRecu(x), q).catch(() => {}); });
      await p2.route(/^https?:/, routeur);
      // la machine de test est lente avec deux pages en 3D logicielle : on n'attend pas l'événement « load », seulement le jeu
      await p2.goto('file://' + path.join(RACINE, 'index.html'), {waitUntil: 'domcontentloaded', timeout: 90000});
      await p2.waitForFunction(() => window.CARTES && window.ENLIGNE && CARTES.CS && CARTES.equipe().ok, null, {timeout: 90000});
      const brancher = () => {
        const chan = {on: () => chan, subscribe: f => { f('SUBSCRIBED'); return chan; }, send: m => { window.__relais(m.payload); }};
        window.supabase = {createClient: () => ({
          auth: {getSession: async () => ({data: {session: {user: {id: 'u' + Math.random()}}}})},
          from: () => { const q = {select: () => q, order: () => q, limit: async () => ({data: [], error: null}), upsert: async () => ({error: null})}; return q; },
          rpc: async () => ({data: [], error: null}), channel: () => chan, removeChannel: () => {}})};
        localStorage.setItem('rlm_enligne_ok', '1'); EL.etat = 'off'; EL.p = null; LV.delai = 800; UI.menu = 'multi'; CX.tab = 'jouer'; CX.view = 'hub'; CX.m = null; render();
      };
      await page.evaluate(brancher); await p2.evaluate(brancher);
      await page.evaluate(() => lvCreer());
      const code = await page.evaluate(() => LV.code);
      await p2.evaluate(c => lvRejoindre(c), code);
      const enMatch = () => CX.view === 'match' && CX.m && CX.m.lk;
      await page.waitForFunction(enMatch, null, {timeout: 10000}); await p2.waitForFunction(enMatch, null, {timeout: 10000});
      const vite = () => { CX.m.speed = 40; };
      await page.evaluate(vite); await p2.evaluate(vite);
      // l'hôte passe en très offensif au clavier, l'invité en très défensif + jeu aérien à la souris
      await page.waitForFunction(() => CX.m.lk.i > 4, null, {timeout: 30000});
      await page.keyboard.press('ArrowRight'); await page.keyboard.press('ArrowRight');
      await p2.waitForFunction(() => CX.m.lk.i > 8, null, {timeout: 30000});
      await p2.keyboard.press('t');
      await p2.click('[data-x=cons][data-k=plan][data-v=tdef]');
      await p2.click('[data-x=cons][data-k=style][data-v=aer]');
      await p2.screenshot({path: path.join(CAPTURES, 'cartes-consignes-invite.png')});
      // une fois les 4 consignes jouées chez l'invité, on finit d'un coup : l'hôte d'abord (il envoie son nombre total
      // d'actions), puis l'invité, qui doit retomber exactement sur le même match
      await p2.waitForFunction(() => { const k = CX.m.lk; return k.log.length === 4 && k.i > Math.max(...k.log.map(x => x[0])) && !CX.m.att; }, null, {timeout: 60000});
      // 15 s : le message de fin passe par le relais vers la 2e page, qui rend aussi la 3D en logiciel (échecs à 5 s en CI sur #247 et #253)
      await page.evaluate(() => cFin()); await p2.waitForFunction(() => CX.m.lk.fin, null, {timeout: 15000});
      await p2.evaluate(() => cFin());
      const fini = () => CX.view === 'fin' && CX.m && CX.m.res;
      await page.waitForFunction(fini, null, {timeout: 10000}); await p2.waitForFunction(fini, null, {timeout: 10000});
      const bilan = () => { const g = CX.m.g, k = CX.m.lk;
        return {emp: JSON.stringify([g.sc, g.shots, g.dm, g.n, g.s.map(s => s.pl.map(x => [x.st.g, x.st.as, x.st.sv]))]), log: k.log.map(x => [x[0], x[1], x[2]]),
          tac: g.s.map(s => ({...s.tac})), seul: k.seul, res: CX.m.res.sc, hist: CARTES.CS.hist[0]}; };
      const h = await page.evaluate(bilan), i = await p2.evaluate(bilan);
      await page.evaluate(() => { delete window.supabase; EL.etat = 'err'; CX.view = 'hub'; CX.m = null; render(); });
      await ctx2.close(); await page.setViewportSize({width: 1400, height: 900});
      if (h.log.length !== 4 || h.log.filter(x => x[1] === 0).length !== 2 || h.log.filter(x => x[1] === 1).length !== 2) throw new Error('journal des consignes faux : ' + JSON.stringify(h.log));
      if (JSON.stringify(h.log) !== JSON.stringify(i.log)) throw new Error('l’invité n’a pas le journal de l’hôte : ' + JSON.stringify({h: h.log, i: i.log}));
      if (h.tac[0].tempo !== 2 || h.tac[0].press !== 2 || h.tac[1].tempo !== 0 || h.tac[1].style !== 'aer') throw new Error('consignes non appliquées : ' + JSON.stringify(h.tac));
      if (h.emp !== i.emp) throw new Error('les deux écrans ont joué deux matchs différents : ' + JSON.stringify({h: h.emp, i: i.emp}));
      if (h.seul || i.seul) throw new Error('un des deux a cru l’autre déconnecté');
      if (JSON.stringify(i.res) !== JSON.stringify([h.res[1], h.res[0]]) || !i.hist.direct) throw new Error('score de l’invité mal orienté : ' + JSON.stringify({h: h.res, i: i.res}));
    });
    await etape('Coupe du week-end : qualification, 10 matchs, récompense selon les victoires', async () => {
      const r = await page.evaluate(() => {
        const out = {}, W = 6048e5, T0 = Date.UTC(2026, 0, 1, 8), h = 36e5, base = T0 + (Math.floor((Date.now() - T0) / W) + 2) * W;
        const CS = CARTES.CS, coupe = () => document.querySelector('.kx-cup'), btn = v => document.querySelector(`[data-x=coupe][data-v=${v}]`);
        const retour = () => { CX.view = 'hub'; CX.m = null; render(); };
        UI.menu = 'multi'; CX.tab = 'jouer'; CX.m = null; CS.cup = null; CS.qual = 0;
        const nv0 = CS.passe.nv; CS.passe.nv = 30;                 // passe au maximum : ses récompenses ne se mêlent pas à celles de la coupe
        CX.now = base + 6 * 24 * h; retour();                       // mercredi : fermée
        out.ferme = !btn('entrer') && /Fermée/.test(coupe().textContent);
        // qualification : 2 points par victoire de division
        for (let i = 0; i < 60 && CS.qual < 6; i++) { CARTES.match(CS.adv || (CS.adv = CARTES.adv(CS.div)), 'div', true); retour(); }
        out.qual = CS.qual;
        CX.now = base + 26 * h; retour();                            // vendredi 10 h UTC : ouverte
        btn('entrer').click();
        out.entree = !!CS.cup && CS.qual === out.qual - 6 && !!btn('direct');
        const cr0 = CS.cr, sac0 = CS.sac.length; let gains = 0;
        for (let i = 0; i < 10; i++) { btn('direct').click(); gains += CX.m.res.gain; retour(); }
        out.cup = {v: CS.cup.v, d: CS.cup.d, fin: CS.cup.fin}; out.cr = CS.cr - cr0 - gains; out.sac = CS.sac.slice(sac0);
        out.attendu = CARTES.coupe.rec(CS.cup.v);
        out.rejouer = !!btn('entrer'); out.texte = /Coupe terminée/.test(coupe().textContent);
        out.hist = CS.hist[0].coupe === 1;
        // week-end suivant : la coupe ferme lundi en cours de route, la récompense des victoires déjà faites tombe quand même
        CS.qual = 6; CX.now = base + W + 26 * h; retour(); btn('entrer').click();
        for (let i = 0; i < 2; i++) { btn('direct').click(); retour(); }
        const v2 = CS.cup.v, cr1 = CS.cr; CX.now = base + W + 4 * 24 * h + h; retour();
        out.ferm = {fin: CS.cup.fin, cr: CS.cr - cr1, attendu: CARTES.coupe.rec(v2).cr};
        // le pack Légende de la coupe donne bien une Légende
        const L = CARTES.ouvrir('legende').find(c => c.v === 'legende'); out.leg = !!L && CARTES.carte(L).o >= 84;
        CX.now = null; CS.cup = null; CS.qual = 0; CS.passe.nv = nv0; cSave(); retour();
        return out;
      });
      if (!r.ferme) throw new Error('la coupe devrait être fermée le mercredi');
      if (r.qual < 6 || r.qual % 2) throw new Error('points de qualification faux : ' + r.qual);
      if (!r.entree) throw new Error('entrée dans la coupe impossible : ' + JSON.stringify(r));
      if (r.cup.v + r.cup.d !== 10 || !r.cup.fin || !r.texte || !r.hist) throw new Error('campagne de 10 matchs fausse : ' + JSON.stringify(r.cup));
      if (r.cr !== r.attendu.cr || JSON.stringify(r.sac) !== JSON.stringify(r.attendu.pk)) throw new Error('récompense de la coupe fausse : ' + JSON.stringify({cr: r.cr, sac: r.sac, attendu: r.attendu}));
      if (r.rejouer) throw new Error('une deuxième coupe le même week-end ne devrait pas être possible');
      if (!r.ferm.fin || r.ferm.cr !== r.ferm.attendu) throw new Error('fermeture de la coupe : récompense non donnée ' + JSON.stringify(r.ferm));
      if (!r.leg) throw new Error('le pack Légende ne donne pas de Légende');
    });
    await etape('Draft : 4 choix, matchs à élimination, récompense, la collection ne bouge pas', async () => {
      await page.evaluate(() => { const CS = CARTES.CS; CS.draft = null; CS.cr += 1500; UI.menu = 'multi'; CX.tab = 'jouer'; CX.view = 'hub'; CX.m = null; render(); });
      const avant = await page.evaluate(() => ({col: CARTES.CS.col.length, cr: CARTES.CS.cr, sac: CARTES.CS.sac.length, nv: CARTES.CS.passe.nv}));
      await page.evaluate(() => { CARTES.CS.passe.nv = 30; });
      await page.click('[data-x=draft][data-v=entrer]');
      const choix = [];
      for (let i = 0; i < 4; i++) {
        await page.waitForSelector('#modal [data-x=dpick]');
        choix.push(await page.evaluate(() => ({n: document.querySelectorAll('#modal [data-x=dpick]').length, ks: CARTES.CS.draft.ch.map(c => c.t + c.k)})));
        await page.evaluate(() => document.querySelector('#modal [data-x=dpick][data-v="0"]').click());
      }
      const r = await page.evaluate(() => {
        const CS = CARTES.CS, d = CS.draft, out = {etape: d.etape, modal: !!document.querySelector('#modal').innerHTML, c: d.c.map(c => c && c.k), co: !!d.co};
        const btn = v => document.querySelector(`[data-x=draft][data-v=${v}]`); let gains = 0, tours = 0;
        out.cr0 = CS.cr;
        while (CS.draft.etape === 'jeu' && tours < 6) { btn('direct').click(); gains += CX.m.res.gain; tours++; CX.view = 'hub'; CX.m = null; render(); }
        out.tours = tours; out.v = CS.draft.v; out.fin = CS.draft.etape; out.gain = CS.cr - out.cr0 - gains; out.attendu = CARTES.draft.rec(CS.draft.v);
        out.hist = CS.hist[0].draft === 1; out.texte = /Draft terminée/.test(document.querySelector('.kx-dr').textContent);
        return out;
      });
      const apres = await page.evaluate(nv => { const CS = CARTES.CS; const o = {col: CS.col.length, sac: CS.sac.slice(-3)}; CS.passe.nv = nv; CS.draft = null; cSave(); render(); return o; }, avant.nv);
      if (choix.map(x => x.n).join() !== '5,5,5,4') throw new Error('nombre de choix de la draft faux : ' + JSON.stringify(choix.map(x => x.n)));
      if (choix.slice(0, 3).some(x => new Set(x.ks).size !== x.ks.length)) throw new Error('un même joueur proposé deux fois');
      if (r.etape !== 'jeu' || r.modal || r.c.some(k => !k) || !r.co) throw new Error('équipe de draft incomplète : ' + JSON.stringify(r));
      if (r.cr0 !== avant.cr - 1500) throw new Error('entrée de la draft non payée');
      if (r.fin !== 'fin' || r.tours !== Math.min(4, r.v + 1) || !r.hist || !r.texte) throw new Error('élimination fausse : ' + JSON.stringify(r));
      if (r.gain !== r.attendu.cr) throw new Error('récompense de la draft fausse : ' + JSON.stringify(r));
      if (apres.col !== avant.col) throw new Error('les cartes de la draft sont entrées dans la collection');
    });
    await etape('Évolution : une carte Bronze remplit ses objectifs et gagne +6 pour de bon', async () => {
      const u = await page.evaluate(() => { const CS = CARTES.CS; CS.evo = null; UI.menu = 'multi'; CX.view = 'hub'; CX.m = null;
        const c = CS.col.find(x => x.t === 'p' && CARTES.evo.dispo(CARTES.evo.CEVO[0], x)); if (!c) return null;
        if (!CS.eq.p.includes(c.u)) CS.eq.p[0] = c.u; CX.tab = 'defis'; cSave(); render(); return c.u; });
      if (!u) throw new Error('aucune carte Bronze pour l’évolution');
      await page.evaluate(() => document.querySelector('[data-x=evo][data-v=bronze]').click());
      await page.waitForSelector(`#modal [data-x=evodebut][data-u="${u}"]`);
      await page.evaluate(u => document.querySelector(`#modal [data-x=evodebut][data-u="${u}"]`).click(), u);
      const r = await page.evaluate(u => {
        const CS = CARTES.CS, c = CS.col.find(x => x.u === u), o0 = CARTES.carte(c).o, out = {debut: !!CS.evo && CS.evo.u === u, ui: !!document.querySelector('.kx-evoc')};
        CARTES.match(CS.adv || (CS.adv = CARTES.adv(CS.div)), 'div', true); CX.view = 'hub'; CX.m = null;
        out.mj = CS.evo && CS.evo.p.mj;
        const nom = CARTES.carte(c).name, sd = {pl: [{p: {name: nom}, st: {g: 1, as: 0, sv: 0}}]};
        CARTES.evo.match(sd, true); const m = CARTES.evo.match(sd, false);
        out.fin = !CS.evo && c.ev === 6 && c.evos.includes('bronze'); out.msg = m.join(' '); out.o = CARTES.carte(c).o - o0;
        out.code = (CARTES.decode(CARTES.code()).c.find(x => x.k === c.k) || {}).ev;
        out.encore = CARTES.evo.dispo(CARTES.evo.CEVO[0], c);
        out.badge = carteHtml(c, 's').includes('kc-evo');
        return out; }, u);
      if (!r.debut || !r.ui) throw new Error('évolution non lancée : ' + JSON.stringify(r));
      if (r.mj !== 1) throw new Error('un match avec la carte ne compte pas : ' + JSON.stringify(r));
      if (!r.fin || !/Évolution terminée/.test(r.msg) || r.o < 5) throw new Error('évolution non appliquée : ' + JSON.stringify(r));
      if (r.code !== 6) throw new Error('le code d’équipe ne garde pas l’évolution : ' + r.code);
      if (r.encore || !r.badge) throw new Error('la même évolution est encore possible ou la carte n’a pas de pastille');
    });
    await etape('Mêmes équipes + même graine = même match', async () => {
      const r = await page.evaluate(() => {
        const a = CARTES.monSide(), b = CARTES.advSide(CARTES.adv(5)), s0 = seed;
        const x = CARTES.simule(a, b, 123456), y = CARTES.simule(a, b, 123456), z = CARTES.simule(a, b, 654321);
        const k = o => JSON.stringify(o);
        return {meme: k(x) === k(y), diff: k(x.ev) !== k(z.ev), n: x.ev.length, sc: x.sc, seed: seed === s0,
          ms: CARTES.CS.hist.every(h => h.ms > 0)};
      });
      if (!r.meme) throw new Error('deux simulations avec la même graine donnent des matchs différents');
      if (!r.diff || r.n < 20) throw new Error('la graine ne change rien au match : ' + JSON.stringify(r));
      if (!r.seed) throw new Error('la simulation a touché le tirage de la carrière');
      if (!r.ms) throw new Error('graine du match absente de l’historique');
    });
    await etape('La carrière n’est pas touchée', async () => {
      const apres = await page.evaluate(() => ({seed, save: localStorage.getItem('rlm-save-v1')}));
      if (apres.seed !== avant.seed || apres.save !== avant.save) throw new Error('le mode Cartes a changé le tirage ou la sauvegarde de la carrière');
      await page.keyboard.press('Escape');
      if (await page.evaluate(() => UI.menu) !== 'main') throw new Error('Échap ne revient pas à l’accueil');
    });
  } catch (e) {
    echec = e;
    console.log('ÉCHEC');
    await page.screenshot({path: path.join(CAPTURES, 'echec-cartes.png')}).catch(() => {});
  }
  await navigateur.close();
  if (erreurs.length) console.log('\nErreurs dans la console :\n- ' + erreurs.join('\n- '));
  if (echec) console.log('\nÉtape ratée : ' + echec.message);
  if (echec || erreurs.length) process.exit(1);
  console.log('Mode Cartes : tout est bon.');
})();
