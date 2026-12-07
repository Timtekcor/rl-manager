/* RL Manager · Sauvegarde de la carrière (copie de secours, chargement, code de sauvegarde). Autres clés du navigateur : rlm_prof et rlm_amis (ecrans/profil-amis.js), rlm_vol, rlm_snd, rlm_voice (spectacle/sons.js), rlm_mus et rlm_mus_s (spectacle/musique.js), rlm_vue (spectacle/vue2d.js), rlm_fictif (carriere/monde.js), rlm_visages (commun/visages.js), rlm-cartes-v1 (clé CK de cartes/regles.js, lue dans cartes/collection.js).
   Partie « commun » : voir docs/ORGANISATION.md. Scripts classiques chargés dans l'ordre par index.html. */
/* ---------- save ---------- */
/* Sauvegarde sûre (#210) : une copie de secours garde la semaine précédente, un échec (stockage plein) est signalé
   au joueur au lieu d'être avalé, et une sauvegarde abîmée se récupère depuis la copie de secours. */
const KEY_SECOURS=KEY+'-secours';
let SAVE_SEM=null,SAVE_ALERTE=0;
/* Version de la sauvegarde (#270). Quand un changement ajoute ou renomme un champ de S que les anciennes sauvegardes n'ont pas :
   monter SAUV.v et ajouter SAUV.migr[ancienne version] = o => {…} qui met la sauvegarde au format suivant.
   Une sauvegarde plus ancienne passe par toutes les migrations au chargement ; une plus récente (jeu pas à jour) est refusée. */
const SAUV={v:1,migr:{}};
function migrer(o){while(o.v<SAUV.v){const f=SAUV.migr[o.v];if(f)f(o);o.v++}return o}
const saveOk=o=>!!(o&&Number.isInteger(o.v)&&o.v>=1&&o.v<=SAUV.v&&o.user&&o.teams&&o.players&&o.teams[o.user]);
const saveTropRecente=o=>!!(o&&Number.isInteger(o.v)&&o.v>SAUV.v&&o.user);
function saveEcrire(k,txt){try{localStorage.setItem(k,txt);return true}catch(e){return false}}
function save(){if(!S)return false;S.seed=seed;let txt;try{txt=JSON.stringify(S)}catch(e){return false}
  const sem=S.season+'-'+S.week;let prev=null;
  if(sem!==SAVE_SEM){try{prev=localStorage.getItem(KEY)}catch(e){}}
  let ok=saveEcrire(KEY,txt);
  if(!ok){try{localStorage.removeItem(KEY_SECOURS)}catch(e){}ok=saveEcrire(KEY,txt)}  // stockage plein : la copie de secours laisse sa place
  if(!ok){if(Date.now()-SAVE_ALERTE>120000){SAVE_ALERTE=Date.now();toast('Sauvegarde impossible : le stockage du navigateur est plein. Téléchargez votre partie (Club › Sauvegarde) pour ne rien perdre.')}return false}
  if(prev&&sem!==SAVE_SEM){let bon=false;try{const o=JSON.parse(prev);bon=saveOk(o)&&(o.season+'-'+o.week)!==sem}catch(e){}if(bon)saveEcrire(KEY_SECOURS,prev)}
  SAVE_SEM=sem;return true}
function lireSauvegarde(k){try{const s=localStorage.getItem(k);if(!s)return null;const o=JSON.parse(s);if(!saveOk(o))return null;migrer(o);const S0=S,s0=seed;S=o;seed=o.seed||seed;try{realify()}catch(e){S=S0;seed=s0;return null}return o}catch(e){return null}}
function load(){if(lireSauvegarde(KEY)){SAVE_SEM=S.season+'-'+S.week;return true}
  let brut=null;try{brut=localStorage.getItem(KEY)}catch(e){}
  if(lireSauvegarde(KEY_SECOURS)){SAVE_SEM=S.season+'-'+S.week;if(brut)setTimeout(()=>toast('La sauvegarde était abîmée : la copie de secours (semaine précédente) a été chargée.'),600);return true}
  return false}
function secoursInfo(){try{const s=localStorage.getItem(KEY_SECOURS);if(!s)return null;const o=JSON.parse(s);return saveOk(o)?{season:o.season,week:o.week,club:(o.teams[o.user]||{}).name||''}:null}catch(e){return null}}
function restaurerSecours(){const cur=S,sd=seed;if(!lireSauvegarde(KEY_SECOURS)){S=cur;seed=sd;toast('Pas de copie de secours utilisable.');return}
  SAVE_SEM=S.season+'-'+S.week;saveEcrire(KEY,JSON.stringify(S));UI.tab='home';UI.menu=null;render();toast(`Copie de secours chargée : saison ${S.season}, semaine ${S.week}.`)}
/* charge une partie depuis un code ou un fichier de sauvegarde (#77) */
function chargerPartie(txt){const S0=S,s0=seed;try{const o=JSON.parse(txt);if(saveTropRecente(o)){toast('Cette sauvegarde vient d’une version plus récente de RL Manager : mettez le jeu à jour pour la charger.');return false}if(!saveOk(o))throw 0;migrer(o);S=o;seed=o.seed||seed;realify();SAVE_SEM=null;save();UI.tab='home';UI.menu=null;render();toast('Partie chargée.');return true}catch(_){S=S0;seed=s0;toast('Sauvegarde invalide : ce fichier ou ce code ne vient pas de RL Manager.');return false}}
window.claude?.hot?.snapshot?.(()=>S?(S.seed=seed,S):null);
