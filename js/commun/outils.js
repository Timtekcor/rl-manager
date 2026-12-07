/* RL Manager · Outils partagés : tirage au hasard (graine de la partie), formats (€, échappement HTML), sélecteur $.
   Partie « commun » : voir docs/ORGANISATION.md. Scripts classiques chargés dans l'ordre par index.html. */
const KEY='rlm-save-v1';
let S=null,seed=(Date.now()%2147480000)+11;
const rnd=()=>(seed=seed*16807%2147483647)/2147483647;
const ri=(a,b)=>a+Math.floor(rnd()*(b-a+1));
const pick=a=>a[Math.floor(rnd()*a.length)];
const gauss=()=>(rnd()+rnd()+rnd()-1.5)*2;
const clamp=(v,a,b)=>v<a?a:v>b?b:v;
const sig=x=>1/(1+Math.exp(-x));
const avg=a=>a.length?a.reduce((s,x)=>s+x,0)/a.length:0;
const esc=s=>String(s).replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
const eur=n=>Math.round(n).toLocaleString('fr-FR')+' €';
const keur=n=>Math.abs(n)>=1e6?(n/1e6).toLocaleString('fr-FR',{maximumFractionDigits:1})+' M€':Math.abs(n)>=1e3?(n/1e3).toLocaleString('fr-FR',{maximumFractionDigits:1})+' k€':Math.round(n)+' €';
const $=s=>document.querySelector(s);
