const { app, BrowserWindow, Menu, ipcMain, session } = require('electron');
const path = require('path');
const fs = require('fs');

// Réglages du son (volume, Son, commentateurs, musique) gardés aussi dans un fichier du profil :
// localStorage n'est pas toujours écrit sur le disque quand on ferme l'appli, et le jeu repartait à 100 %.
const CLES = ['rlm_vol', 'rlm_snd', 'rlm_voice', 'rlm_mus', 'rlm_mus_s'];
const fichierReglages = () => path.join(app.getPath('userData'), 'reglages.json');
ipcMain.on('rlm-reglages-lire', (e) => {
  try { e.returnValue = JSON.parse(fs.readFileSync(fichierReglages(), 'utf8')) || {}; } catch (_) { e.returnValue = {}; }
});
// Mode d'affichage (onglet Graphismes) : « ecran » = 'plein' ou 'fen', gardé dans le même fichier.
const lireReglages = () => { try { return JSON.parse(fs.readFileSync(fichierReglages(), 'utf8')) || {}; } catch (_) { return {}; } };
const ecrireEcran = (plein) => {
  try { const o = lireReglages(); o.ecran = plein ? 'plein' : 'fen'; fs.writeFileSync(fichierReglages(), JSON.stringify(o)); } catch (_) {}
};
ipcMain.on('rlm-ecran-lire', (e) => { const w = BrowserWindow.fromWebContents(e.sender); e.returnValue = !!(w && w.isFullScreen()); });
ipcMain.on('rlm-ecran', (e, plein) => { const w = BrowserWindow.fromWebContents(e.sender); if (w) w.setFullScreen(!!plein); });
ipcMain.on('rlm-reglages-ecrire', (e, r) => {
  try {
    const o = {};
    const ec = lireReglages().ecran;
    if (ec) o.ecran = ec;
    for (const k of CLES) if (r && typeof r[k] === 'string') o[k] = r[k];
    fs.writeFileSync(fichierReglages(), JSON.stringify(o));
  } catch (_) {}
  e.returnValue = true;
});

function createWindow() {
  const win = new BrowserWindow({
    width: 1280,
    height: 800,
    title: 'RL Manager',
    icon: path.join(__dirname, 'icon.png'),
    backgroundColor: '#000000',
    fullscreen: !process.env.RLM_SHOT && lireReglages().ecran === 'plein',
    webPreferences: { contextIsolation: true, nodeIntegration: false, preload: path.join(__dirname, 'preload.js') }
  });
  // RLM_MUTE=1 : son coupé (tests). Sans la variable, le son est normal.
  if (process.env.RLM_MUTE === '1') win.webContents.setAudioMuted(true);
  win.loadFile(path.join(__dirname, 'app', 'index.html'));
  // Garde le mode choisi (Paramètres > Graphismes ou F11) pour le prochain lancement.
  if (!process.env.RLM_SHOT) {
    win.on('enter-full-screen', () => ecrireEcran(true));
    win.on('leave-full-screen', () => ecrireEcran(false));
    win.on('close', () => ecrireEcran(win.isFullScreen()));
  }
  // Tests : RLM_SHOT=chemin.png capture l'écran après RLM_SHOT_DELAY ms (8000) puis ferme l'appli ;
  // RLM_TEST_JS=fichier.js exécute ce script dans la page 3 s après le chargement.
  if (process.env.RLM_SHOT) {
    const log = [];
    const flush = () => require('fs').writeFileSync(process.env.RLM_SHOT + '.log', log.join('\n'));
    win.webContents.on('console-message', (e) => { log.push(`[${e.level}] ${e.message} (${e.sourceId}:${e.lineNumber})`); flush(); });
    win.webContents.on('render-process-gone', (e, d) => { log.push('[crash] render-process-gone ' + JSON.stringify(d)); flush(); });
    win.webContents.on('did-start-navigation', (e) => { log.push('[nav] ' + (e.url || '')); flush(); });
    const t0 = Date.now();
    win.on('close', () => { log.push('[close] fenetre fermee a ' + (Date.now() - t0) + ' ms ' + new Error().stack.split('\n').slice(1, 6).join(' / ')); flush(); });
    app.on('before-quit', () => { log.push('[quit] before-quit a ' + (Date.now() - t0) + ' ms'); flush(); });
    win.webContents.on('unresponsive', () => { log.push('[crash] page bloquee (unresponsive)'); flush(); });
    app.on('child-process-gone', (e, d) => { log.push('[crash] child-process-gone ' + JSON.stringify(d)); flush(); });
    if (process.env.RLM_TEST_JS) {
      win.webContents.once('did-finish-load', () => setTimeout(() =>
        win.webContents.executeJavaScript(require('fs').readFileSync(process.env.RLM_TEST_JS, 'utf8'))
          .catch((err) => log.push('[test] ' + err.message)), 3000));
    }
    setTimeout(async () => {
      require('fs').writeFileSync(process.env.RLM_SHOT, (await win.webContents.capturePage()).toPNG());
      require('fs').writeFileSync(process.env.RLM_SHOT + '.log', log.join('\n'));
      app.quit();
    }, +process.env.RLM_SHOT_DELAY || 8000);
  }
  win.webContents.on('before-input-event', (e, input) => {
    if (input.type === 'keyDown' && input.key === 'F11') {
      win.setFullScreen(!win.isFullScreen());
      e.preventDefault();
    }
  });
}

// En test, profil séparé : ne touche pas à la sauvegarde du joueur.
if (process.env.RLM_SHOT) app.setPath('userData', path.join(app.getPath('temp'), 'rl-manager-test-profile'));
Menu.setApplicationMenu(null);
app.whenReady().then(createWindow);
app.on('before-quit', () => { try { session.defaultSession.flushStorageData(); } catch (_) {} });
app.on('window-all-closed', () => app.quit());
