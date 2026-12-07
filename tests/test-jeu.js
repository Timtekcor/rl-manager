// Test automatique du jeu (ticket #70) : le jeu se charge, une carrière démarre,
// un match 3D se joue en direct puis la série se termine, sans aucune erreur console.
// Il lance ensuite tests/test-dependances.js (règles entre parties), tests/test-carriere.js (objectifs, installations, contrat, licenciement), tests/test-saison.js (équilibrage), tests/test-cartes.js et tests/test-perf.js.
// Lancer : node tests/test-jeu.js   (besoin de : npm i playwright three@0.128.0)
const {chromium} = require('playwright');
const fs = require('fs'), path = require('path');

const RACINE = path.resolve(__dirname, '..');
const THREE = path.dirname(require.resolve('three/package.json'));
const CAPTURES = path.join(RACINE, 'test-captures');
fs.mkdirSync(CAPTURES, {recursive: true});

(async () => {
  const navigateur = await chromium.launch({args: ['--use-gl=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist']});
  const page = await navigateur.newPage({viewport: {width: 1400, height: 900}});
  const erreurs = [], bloquees = new Set();
  page.on('pageerror', e => erreurs.push('Erreur JS : ' + e.message));
  page.on('console', m => {
    if (m.type() !== 'error') return;
    const url = (m.location() || {}).url || '';
    if (/Failed to load resource/.test(m.text()) && (bloquees.has(url) || !url.startsWith('file:'))) return; // polices et sites externes coupés exprès
    erreurs.push('Console : ' + m.text());
  });

  // Three.js r128 servi en local (le test ne dépend pas des CDN), tout le reste d'internet est coupé.
  await page.route(/^https?:/, r => {
    const url = r.request().url();
    if (/three(@0\.128\.0|\.js\/r128)/.test(url)) {
      const f = url.includes('examples/js/') ? path.join(THREE, 'examples/js', url.split('examples/js/')[1]) : path.join(THREE, 'build/three.min.js');
      return r.fulfill({body: fs.readFileSync(f), contentType: 'application/javascript'});
    }
    bloquees.add(url);
    return r.abort();
  });

  const etape = async (nom, fn) => {
    process.stdout.write('• ' + nom + ' … ');
    await fn();
    console.log('ok');
  };
  const cliquer = sel => page.locator(sel).first().click();
  let echec = null;

  try {
    await etape('Le jeu se charge', async () => {
      await page.goto('file://' + path.join(RACINE, 'index.html'));
      await page.waitForFunction(() => window.RLM && window.RLM.S !== undefined, null, {timeout: 15000});
      await page.getByRole('button', {name: /^Carrière/}).click();
    });

    await etape('Le jeu passe en anglais puis revient en français (#316)', async () => {
      const r = await page.evaluate(() => {
        UI.menu = 'main'; langueChoisir('en'); render();
        const en = document.querySelector('.tuiles').textContent, lang = document.documentElement.lang;
        langueChoisir('fr'); render();
        const fr = document.querySelector('.tuiles').textContent;
        UI.menu = null; render();                                   // retour à la création de carrière, comme après le clic sur « Carrière »
        return {en, lang, fr};
      });
      if (!/Career/.test(r.en) || r.lang !== 'en') throw new Error('accueil pas en anglais : ' + r.en.slice(0, 80));
      if (!/Carrière/.test(r.fr)) throw new Error('retour au français raté');
    });

    await etape('Une carrière démarre', async () => {
      await page.locator('input').first().fill('Test auto');
      // Création en 4 étapes : manager, club, offre du président, signature du contrat.
      await page.getByRole('button', {name: /Choisir un club/}).click();
      await page.getByRole('button', {name: /Réputation/}).first().click();
      await page.getByRole('button', {name: /Rencontrer le président/}).click();
      await page.getByRole('button', {name: /Demander un meilleur salaire/}).click();
      await page.getByRole('button', {name: /Accepter l’offre/}).click();
      await page.getByRole('button', {name: /Signer le contrat/}).click();
      await page.getByRole('button', {name: /Commencer la carrière/}).click();
      await page.waitForFunction(() => RLM.S && RLM.S.user, null, {timeout: 10000});
    });

    await etape('Le tutoriel se suit jusqu’au bout', async () => {
      // Tutoriel guidé (#168) : on clique comme un joueur, « Suivant » ou l'élément mis en lumière pour les étapes « à vous ».
      await page.waitForSelector('#tuto .tuto-bulle', {timeout: 5000});
      for (let i = 0; i < 40; i++) {
        const st = await page.evaluate(() => ({fini: RLM.S.tuto.fini, agir: !!document.querySelector('#tuto.agir'), sel: (TUTO_CARR[RLM.S.tuto.e] || {}).sel}));
        if (st.fini) break;
        if (st.agir) await cliquer(st.sel); else await cliquer('#tuto [data-t=suiv]');
        await page.waitForTimeout(150);
      }
      const r = await page.evaluate(() => ({fini: RLM.S.tuto.fini, bulle: !!document.querySelector('#tuto'), onglet: UI.tab}));
      if (!r.fini || r.bulle || r.onglet !== 'home') throw new Error('tutoriel pas terminé : ' + JSON.stringify(r));
    });

    await etape('Le premier match est prêt', async () => {
      for (let i = 0; i < 20; i++) {
        if (await page.locator('[data-a=mWatch]').count()) break;
        const a = await page.evaluate(() => {
          const b = document.querySelector('[data-a=prematch],[data-a=advance],[data-a=goEvent]');
          if (b) b.click();
          return b ? b.dataset.a : null;
        });
        if (!a) throw new Error('aucun bouton pour avancer jusqu’au match');
        await page.waitForTimeout(400);
      }
      // Conseils du premier match (#168) : on les lit jusqu'au bout avant de lancer la manche.
      for (let i = 0; i < 5 && await page.locator('#tuto [data-t=suiv]').count(); i++) { await cliquer('#tuto [data-t=suiv]'); await page.waitForTimeout(150); }
      await cliquer('[data-a=mWatch]');
    });

    await etape('Le match 3D se joue en direct', async () => {
      await page.waitForFunction(() => window.G3 && (G3.ok || G3.fail), null, {timeout: 20000});
      if (!(await page.evaluate(() => G3.ok))) throw new Error('la 3D ne s’est pas lancée (repli 2D)');
      await page.waitForTimeout(6000);
      await page.screenshot({path: path.join(CAPTURES, 'match.png')});
    });

    await etape('La vue 2D tactique se bascule pendant le match', async () => {
      await page.evaluate(() => document.querySelector('.vtog [data-v="2d"]').click()); // une bulle du tutoriel peut couvrir le terrain
      await page.waitForTimeout(2500);
      const r = await page.evaluate(() => {
        const c = document.querySelector('.stage canvas.v2'), st = document.querySelector('.stage');
        if (!c || !st.classList.contains('is2d') || getComputedStyle(c).display === 'none') return 'canvas 2D absent';
        const px = c.getContext('2d').getImageData(c.width / 2, c.height / 2, 1, 1).data;
        return px[3] ? (localStorage.getItem('rlm_vue') === '2d' ? 'ok' : 'choix non retenu') : 'canvas 2D vide';
      });
      if (r !== 'ok') throw new Error(r);
      await page.screenshot({path: path.join(CAPTURES, 'match-2d.png')});
      await page.evaluate(() => document.querySelector('.vtog [data-v="3d"]').click());
      await page.waitForTimeout(800);
      if (await page.evaluate(() => document.querySelector('.stage').classList.contains('is2d'))) throw new Error('retour en 3D raté');
    });

    await etape('« Finir la manche » est bloqué 30 s au début de la manche', async () => {
      const r = await page.evaluate(() => {
        const b = document.querySelector('[data-a=mSkip]');
        if (!b) return 'bouton absent';
        if (!b.disabled || !/\d+ s\)/.test(b.textContent)) return 'bouton pas bloqué : ' + b.textContent;
        M.skipAt = 0; skipTick();                                   // le test n’attend pas les 30 s
        return b.disabled ? 'toujours bloqué après le délai' : 'ok';
      });
      if (r !== 'ok') throw new Error(r);
    });

    await etape('Un remplaçant entre en jeu (#266)', async () => {
      // Si l'effectif n'a pas de banc, on lui ajoute un agent libre (comme un recrutement) pour pouvoir tester le changement.
      const r = await page.evaluate(() => {
        const u = U();
        if (u.roster.length <= M.g.s[0].pl.length) { const fa = Object.values(S.players).find(p => !p.team); fa.team = u.id; u.roster.push(fa.id); }
        liveView();
        const b = document.querySelector('[data-a=mSub]');
        if (!b) return 'pas de bouton de remplacement';
        const entrant = b.dataset.id; b.click();
        if (!document.querySelector('[data-a=mSubX]')) return 'changement pas enregistré';
        document.querySelector('[data-a=mSkip]').click();
        const sd = M.last.s[0];
        if (sd.sortis.length !== 1 || !sd.pl.some(x => x.p.id === entrant)) return 'le remplaçant n’est pas entré : ' + sd.sortis.length;
        if (!document.querySelector('#side').textContent.includes('entré')) return 'tableau de fin de manche sans le remplaçant';
        if (document.querySelectorAll('#side .pq li').length !== 3) return 'pas 3 raisons « Pourquoi » après la manche (#317)';
        return 'ok';
      });
      if (r !== 'ok') throw new Error(r);
    });

    await etape('La série va jusqu’au bout', async () => {
      let fin = false;
      for (let i = 0; i < 20 && !fin; i++) {
        const a = await page.evaluate(() => {
          if (typeof M !== 'undefined') M.skipAt = 0;              // lever le blocage de 30 s de « Finir la manche »
          for (const k of ['mEnd', 'mSimSeries', 'mSkip', 'mWatch']) {
            const b = document.querySelector(`[data-a=${k}]`);
            if (b) { b.click(); return k; }
          }
          return null;
        });
        if (a === 'mEnd') fin = true;
        await page.waitForTimeout(800);
      }
      await page.screenshot({path: path.join(CAPTURES, 'apres-match.png')});
      if (!fin) throw new Error('pas d’écran de fin de série');
    });

    await etape('La sauvegarde garde une copie de secours et survit à une sauvegarde abîmée', async () => {
      const r = await page.evaluate(() => {
        const b = secoursInfo(), sem = S.season + '-' + S.week, vraie = localStorage.getItem(KEY);
        localStorage.setItem(KEY, '{"v":1,"user":');          // sauvegarde coupée en plein milieu
        const S0 = S; const ok = load(); const res = {b, ok, sem: S && S.season + '-' + S.week};
        localStorage.setItem(KEY, vraie); S = S0; return res;
      });
      if (!r.b) throw new Error('pas de copie de secours après plusieurs semaines');
      if (!r.ok) throw new Error('la copie de secours ne se charge pas');
    });

    await etape('Installations : le matériel du centre d’entraînement donne un vrai bonus (#319)', async () => {
      const r = await page.evaluate(() => {
        const b0 = S.budget, c0 = JSON.stringify(S.camp || {});
        S.budget += 200000;
        const a = campAcheter('pc', 1), p = campProg();
        S.camp = JSON.parse(c0); S.budget = b0; save();
        return {ok: a.ok, p, onglet: TABS.some(t => t[0] === 'camp')};
      });
      if (!r.ok || r.p !== 3) throw new Error('achat de matériel sans bonus de progression : ' + JSON.stringify(r));
      if (r.onglet) throw new Error('l’ancien onglet Base Camp est encore là');
    });

    await etape('Contrats : clauses et règle régionale (#318)', async () => {
      const r = await page.evaluate(() => {
        const u = U(), b0 = S.budget, st0 = u.starters.slice();
        const fa = Object.values(S.players).filter(p => !p.team && p.region !== u.region).slice(0, 2);
        if (fa.length < 2) return 'pas assez d’agents libres d’une autre région';
        for (const p of fa) sign(p, u, ask(p), S.season);
        const [p, q] = fa; p.ct.ind = 6; p.ct.part = 10;
        const lib = coutLiberation(p) === p.ct.sal * 6, prime = primesGains(10000);
        const loc = u.roster.find(id => !isImport(pl(id), u));
        u.starters = [p.id, q.id, loc]; fixStarters(u);
        const imp = u.starters.filter(id => isImport(pl(id), u)).length;
        for (const x of fa) release(x);
        u.starters = st0; fixStarters(u); S.budget = b0; save();
        if (!lib) return 'indemnité de départ mal calculée';
        if (prime !== 1000) return 'part des gains mal versée : ' + prime;
        if (imp > IMPORTS_MAX) return 'deux importés titulaires après fixStarters';
        return 'ok';
      });
      if (r !== 'ok') throw new Error(r);
    });

    await etape('Moteur : 20 matchs simulés', async () => {
      const r = await page.evaluate(() => {
        const t = Object.values(RLM.S.teams);
        for (let i = 0; i < 20; i++) RLM.game(t[i % t.length], t[(i * 7 + 3) % t.length]);
        return true;
      });
      if (!r) throw new Error('simulation impossible');
    });
  } catch (e) {
    echec = e;
    console.log('ÉCHEC');
    await page.screenshot({path: path.join(CAPTURES, 'echec.png')}).catch(() => {});
  }

  await navigateur.close();
  if (erreurs.length) console.log('\nErreurs dans la console :\n- ' + erreurs.join('\n- '));
  if (echec) console.log('\nÉtape ratée : ' + echec.message);
  if (echec || erreurs.length) process.exit(1);
  console.log('\nTout est bon : aucune erreur console.');

  // Règles de dépendance entre les parties du jeu (ticket #269) : lecture du code, quelques millisecondes.
  console.log('\n— Dépendances —');
  const dep = require('child_process').spawnSync(process.execPath, [path.join(__dirname, 'test-dependances.js')], {stdio: 'inherit'});
  if (dep.status !== 0) process.exit(1);

  // Fichiers de langue (P2, ticket #316) : clés utilisées présentes en français, anglais cohérent.
  console.log('\n— Langues —');
  const lng = require('child_process').spawnSync(process.execPath, [path.join(__dirname, 'test-langues.js')], {stdio: 'inherit'});
  if (lng.status !== 0) process.exit(1);

  // Sauvegarde versionnée (ticket #270) : aller-retour, version plus récente et fichier abîmé refusés, migrations.
  console.log('\n— Sauvegarde —');
  const sauv = require('child_process').spawnSync(process.execPath, [path.join(__dirname, 'test-sauvegarde.js')], {stdio: 'inherit'});
  if (sauv.status !== 0) process.exit(1);

  // Carrière (ticket #267) : objectifs du propriétaire, installations, contrat du manager, licenciement.
  console.log('\n— Carrière —');
  const car = require('child_process').spawnSync(process.execPath, [path.join(__dirname, 'test-carriere.js')], {stdio: 'inherit'});
  if (car.status !== 0) process.exit(1);

  // Ensuite, l'équilibrage sur des saisons entières (ticket #116) : économie, progression, formats.
  console.log('\n— Équilibrage —');
  const saison = require('child_process').spawnSync(process.execPath, [path.join(__dirname, 'test-saison.js')], {stdio: 'inherit'});
  if (saison.status !== 0) process.exit(1);

  // Multijoueur « mode Cartes » (ticket #170).
  console.log('\n— Mode Cartes —');
  const cartes = require('child_process').spawnSync(process.execPath, [path.join(__dirname, 'test-cartes.js')], {stdio: 'inherit'});
  if (cartes.status !== 0) process.exit(1);

  // Performance (P8, ticket #321) : appels de dessin, triangles et fuites de mémoire 3D sur un match fixe en 1080p.
  console.log('\n— Performance —');
  const perf = require('child_process').spawnSync(process.execPath, [path.join(__dirname, 'test-perf.js')], {stdio: 'inherit'});
  if (perf.status !== 0) process.exit(1);
})();
