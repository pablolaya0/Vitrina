/* Vitrina - Copyright (C) 2026 pablolaya_
   SPDX-License-Identifier: GPL-3.0-only */
'use strict';
/* Reloj simulado: la interfaz solo avanza cuando el tráiler pide el siguiente fotograma. */
const reloj = window.reloj = (() => {
  const BASE = new Date(2026, 11, 31, 21, location.search === '?color' ? 0 : 30).getTime(), D = Date, espera = window.setTimeout.bind(window);
  let T = -9000, n = 0, tareas = new Map(), raf = new Map();
  performance.now = () => T;
  window.Date = class extends D { constructor(...a) { a.length ? super(...a) : super(BASE + T); } static now() { return BASE + T; } };
  window.setTimeout = (f, ms = 0, ...a) => { tareas.set(++n, { f, a, en: T + Math.max(0, ms) }); return n; };
  window.setInterval = (f, ms, ...a) => { tareas.set(++n, { f, a, en: T + ms, cada: ms }); return n; };
  window.clearTimeout = window.clearInterval = i => { tareas.delete(i); };
  window.requestAnimationFrame = f => { raf.set(++n, f); return n; };
  window.cancelAnimationFrame = i => { raf.delete(i); };
  const vistas = new WeakMap(), respira = () => new Promise(r => espera(r, 0));
  async function avanza(t) {
    T = t;
    for (let v = 0; v < 40; v++) {
      const l = [...tareas].filter(([, x]) => x.en <= T).sort((a, b) => a[1].en - b[1].en); if (!l.length) break;
      for (const [i, x] of l) { if (!tareas.has(i)) continue; if (x.cada) x.en = T + x.cada; else tareas.delete(i); x.f(...x.a); }
      await respira();
    }
    const r = [...raf.values()]; raf.clear(); r.forEach(f => f(T));
    await Promise.resolve();
    for (const a of document.getAnimations()) {
      if (a.playState === 'finished') continue;
      if (!vistas.has(a)) { vistas.set(a, T); a.pause(); }
      const t0 = T - vistas.get(a), fin = a.effect.getComputedTiming().endTime;
      if (t0 >= fin) a.finish(); else a.currentTime = t0;
    }
  }
  return { avanza };
})();
