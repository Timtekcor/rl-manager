/* RL Manager · Mesure de performance (P8, ticket #321). Partie « spectacle » : voir docs/ORGANISATION.md.
   Objectif de la 1.0 : 60 images/s en 1080p sur un PC modeste, 30 sur Steam Deck (docs/PERIMETRE-1.0.md).
   - PERF.mesure(ms) : mesure pendant ms millisecondes et rend {fps, p95 (ms par image), pire, appels, triangles, geometries, textures}.
     Utilisée par tests/test-perf.js (scénario fixe : un match en 3D, vitesse ×1).
   - Compteur à l'écran pour mesurer sur une vraie machine : ouvrir le jeu avec « ?perf=1 » à la fin de l'adresse
     (ou localStorage rlm_perf = 1 dans le .exe). Rien n'est envoyé nulle part : tout reste à l'écran.
   Lecture seule : ne change ni le rendu ni le match. */
const PERF={
  /* infos du moteur 3D pour une image entière. Le rendu passe par plusieurs passes (lueur, anticrénelage) et renderer.info
     se remet à zéro à chaque passe : on coupe cette remise à zéro et on la fait nous-mêmes une fois par image (cumul de toutes les passes). */
  info(){const r=window.G3&&G3.r;if(!r||!r.info)return {appels:0,triangles:0,geometries:0,textures:0};const i=r.info;i.autoReset=false;
    const o={appels:i.render.calls,triangles:i.render.triangles,geometries:i.memory.geometries,textures:i.memory.textures};i.reset();return o},
  mesure(ms=10000){return new Promise(fin=>{const dt=[];let t0=performance.now(),prev=t0,maxA=0,maxT=0;
    const f=now=>{dt.push(now-prev);prev=now;const i=PERF.info();maxA=Math.max(maxA,i.appels);maxT=Math.max(maxT,i.triangles);
      if(now-t0<ms){requestAnimationFrame(f);return}
      const s=dt.slice(1).sort((a,b)=>a-b),n=s.length||1,moy=s.reduce((x,y)=>x+y,0)/n,i2=PERF.info();if(window.G3&&G3.r&&!PERF.ecranOn)G3.r.info.autoReset=true;
      fin({images:n,fps:Math.round(1000/moy*10)/10,p95:Math.round(s[Math.floor(n*.95)]*10)/10,pire:Math.round(s[n-1]*10)/10,appels:maxA,triangles:maxT,geometries:i2.geometries,textures:i2.textures,
        tas:performance.memory?Math.round(performance.memory.usedJSHeapSize/1048576):null,taille:innerWidth+'×'+innerHeight,ratio:devicePixelRatio})};
    requestAnimationFrame(f)})},
  /* compteur à l'écran (?perf=1) : images/s sur la dernière seconde, pire image, appels de dessin */
  ecran(){const el=document.createElement('div');el.id='perf';el.setAttribute('aria-hidden','true');
    el.style.cssText='position:fixed;left:8px;bottom:8px;z-index:9999;padding:6px 10px;border-radius:8px;background:#000c;color:#7CFC9A;font:600 13px/1.4 ui-monospace,monospace;pointer-events:none;white-space:pre';
    PERF.ecranOn=true;document.body.appendChild(el);let n=0,i={appels:0,triangles:0},t0=performance.now(),prev=t0,pire=0;
    const f=now=>{n++;pire=Math.max(pire,now-prev);prev=now;const i0=PERF.info();if(i0.appels)i=i0;if(now-t0>=1000){const fps=n*1000/(now-t0);
        el.style.color=fps>=55?'#7CFC9A':fps>=30?'#ffc53d':'#ff4d6a';
        el.textContent=`${Math.round(fps)} images/s · pire ${Math.round(pire)} ms\n${i.appels} appels · ${Math.round(i.triangles/1000)} k triangles · ${innerWidth}×${innerHeight}`;n=0;t0=now;pire=0}
      requestAnimationFrame(f)};requestAnimationFrame(f)}
};
(()=>{let on=false;try{on=/[?&]perf=1\b/.test(location.search)||localStorage.getItem('rlm_perf')==='1'}catch(e){}if(on)addEventListener('load',()=>PERF.ecran())})();
