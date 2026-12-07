// Remet les réglages du son sauvegardés (volume, Son, commentateurs, musique) avant que le jeu ne les lise,
// puis les sauvegarde à chaque changement et à la fermeture (voir main.js).
const { ipcRenderer, contextBridge } = require('electron');
// Paramètres > Graphismes : fenêtré / plein écran (le mode est gardé par main.js).
try {
  contextBridge.exposeInMainWorld('rlmExe', {
    plein: (b) => ipcRenderer.send('rlm-ecran', !!b),
    estPlein: () => ipcRenderer.sendSync('rlm-ecran-lire')
  });
} catch (_) {}
const CLES = ['rlm_vol', 'rlm_snd', 'rlm_voice', 'rlm_mus', 'rlm_mus_s'];
try {
  const r = ipcRenderer.sendSync('rlm-reglages-lire') || {};
  for (const k of CLES) if (typeof r[k] === 'string') localStorage.setItem(k, r[k]);
} catch (_) {}
let t = 0;
const sauver = () => {
  clearTimeout(t);
  try {
    const o = {};
    for (const k of CLES) { const v = localStorage.getItem(k); if (v !== null) o[k] = v; }
    ipcRenderer.sendSync('rlm-reglages-ecrire', o);
  } catch (_) {}
};
const plusTard = () => { clearTimeout(t); t = setTimeout(sauver, 300); };
window.addEventListener('input', plusTard, true);
window.addEventListener('click', plusTard, true);
window.addEventListener('beforeunload', sauver);
