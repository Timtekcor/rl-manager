// Sauvegarde de toute la progression dans un fichier du PC (plus bas).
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
// Toute la progression (clés « rlm… » : carrière et sa copie de secours, collection du mode Cartes, profil, amis, réglages)
// est recopiée dans progression.json (voir main.js) quelques secondes après chaque changement et à la fermeture.
// Au lancement, si ce fichier est plus récent que localStorage (écriture perdue à la fermeture) ou si localStorage est vide,
// on remet la progression du fichier avant que le jeu ne la lise. rlm_disque_t date la dernière copie connue de localStorage.
const MARQ = 'rlm_disque_t';
const cleProg = (k) => typeof k === 'string' && k.startsWith('rlm') && k !== MARQ && k !== 'rlm_gh';
const lireLocal = () => {
  const o = {};
  for (let i = 0; i < localStorage.length; i++) { const k = localStorage.key(i); if (cleProg(k)) o[k] = localStorage.getItem(k); }
  return o;
};
try {
  const f = ipcRenderer.sendSync('rlm-prog-lire');
  if (f && f.t > (+localStorage.getItem(MARQ) || 0)) {
    for (const k of Object.keys(lireLocal())) if (!(k in f.cles)) localStorage.removeItem(k);
    for (const k in f.cles) if (cleProg(k) && typeof f.cles[k] === 'string') localStorage.setItem(k, f.cles[k]);
    localStorage.setItem(MARQ, String(f.t));
  }
} catch (_) {}
let dernier = null;
const memeProg = (a, b) => {
  if (!a || !b) return false;
  const ka = Object.keys(a);
  if (ka.length !== Object.keys(b).length) return false;
  for (const k of ka) if (a[k] !== b[k]) return false;
  return true;
};
const copierProg = (sync) => {
  try {
    const cles = lireLocal();
    if (memeProg(cles, dernier)) return;
    const t = Date.now();
    localStorage.setItem(MARQ, String(t));
    if (sync) ipcRenderer.sendSync('rlm-prog-ecrire-sync', { t, cles });
    else ipcRenderer.send('rlm-prog-ecrire', { t, cles });
    dernier = cles;
  } catch (_) {}
};
setInterval(() => copierProg(false), 3000);
let tp = 0;
const progBientot = () => { clearTimeout(tp); tp = setTimeout(() => copierProg(false), 800); };
window.addEventListener('click', progBientot, true);
window.addEventListener('keydown', progBientot, true);
window.addEventListener('beforeunload', () => copierProg(true));
document.addEventListener('visibilitychange', () => { if (document.visibilityState === 'hidden') copierProg(true); });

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
