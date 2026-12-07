/* RL Manager · Langues du jeu (P2, ticket #316). Partie « commun » : voir docs/ORGANISATION.md.
   Les textes sont dans js/langues/fr.js (langue de référence) et js/langues/en.js, chargés juste après ce fichier.
   tx('clé') rend le texte dans la langue choisie ; s'il manque en anglais, le français ; s'il manque partout, la clé.
   tx('clé',{n:3}) remplace {n} dans le texte. La langue est gardée dans localStorage « rlm_langue » (fr par défaut).
   Migration progressive : les écrans passent un par un de textes écrits dans le code à tx('…'). tests/test-langues.js vérifie
   que chaque clé utilisée existe en français et compte ce qui reste à traduire en anglais. */
const LANGUES={};
const LANGUE_NOMS=[['fr','Français'],['en','English']];
let LANGUE=(()=>{try{const l=localStorage.getItem('rlm_langue');return l==='en'?'en':'fr'}catch(e){return 'fr'}})();
function tx(k,v){const d=LANGUES[LANGUE]||{},f=LANGUES.fr||{};let s=d[k]!=null?d[k]:f[k]!=null?f[k]:k;
  if(v)s=s.replace(/\{(\w+)\}/g,(m,x)=>v[x]!=null?v[x]:m);return s}
function langueChoisir(l){if(!LANGUES[l])return;LANGUE=l;try{localStorage.setItem('rlm_langue',l)}catch(e){}document.documentElement.lang=l}
document.documentElement.lang=LANGUE;
