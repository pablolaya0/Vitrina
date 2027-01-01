/* Vitrina - Copyright (C) 2026 pablolaya_
   SPDX-License-Identifier: GPL-3.0-only */
'use strict';
/* Movimiento. Solo se animan transform y opacity, que resuelve la tarjeta gráfica, para que
   todo vaya a la frecuencia del monitor. No se crean animaciones permanentes: en reposo, la
   interfaz no gasta nada. Si Windows tiene desactivados los efectos de animación, no hay ninguna. */
const motion = (() => {
  const calm = matchMedia('(prefers-reduced-motion: reduce)');
  // Muelle amortiguado convertido en curva: llega rápido, se pasa un poco y se asienta
  const spring = (damp, freq) => 'linear(' + Array.from({ length: 41 }, (_, i) => { const t = i / 40; return i === 40 ? 1 : +(1 - Math.exp(-damp * t) * Math.cos(freq * t)).toFixed(4); }).join() + ')';
  const EASE = 'cubic-bezier(.2,.8,.2,1)', SOFT = spring(7.5, 5), POP = spring(6, 11);

  function run(el, frames, ms, o = {}) {
    if (!el || calm.matches) return null;
    return el.animate(frames, { duration: ms, easing: EASE, fill: 'backwards', ...o });
  }
  const rise = (el, i = 0, y = 18, ms = 420) => run(el, [{ opacity: 0, transform: `translateY(${y}px)` }, { opacity: 1, transform: 'none' }], ms, { delay: i * 26 });
  const seen = r => r.width && r.bottom > -40 && r.top < innerHeight + 40;
  const pop = el => run(el, [{ transform: 'scale(.55)' }, { transform: 'none' }], 620, { easing: POP });

  // Mientras se mueve la pantalla entera, las barras usan un cristal ligero (ver app.css)
  let busyT;
  function busy(ms) {
    if (calm.matches) return;
    document.body.classList.add('moving'); clearTimeout(busyT);
    busyT = setTimeout(() => document.body.classList.remove('moving'), ms);
  }

  /* ---------- cambios de página ---------- */
  let last = null;
  const key = () => ui.route === 'game' ? 'game:' + ui.gameId : ui.route;

  // Antes de redibujar se anota dónde está cada cosa visible
  function before() {
    const s = { key: last, cards: new Map() };
    if (calm.matches) return s;
    if (last === 'library') for (const c of $$('#view .card,#view .card-row')) {
      const r = c.getBoundingClientRect();
      if (seen(r)) s.cards.set(c.dataset.id + c.classList.contains('card'), { r, c, html: c.outerHTML });
      else if (r.top > innerHeight) break;
    }
    const seg = $$('#view .seg').map(g => $('.on', g)?.getBoundingClientRect());
    if (seg.length) s.seg = seg;
    return s;
  }

  function after(s) {
    const now = key(), from = s.key; last = now;
    if (calm.matches || now !== key()) return;
    if (from === now) {
      if (now === 'library') shuffle(s.cards);
      if (now === 'settings' && s.seg) $$('#view .seg').forEach((g, i) => slide(s.seg[i], $('.on', g)));
      return;
    }
    enter(from);
  }

  function visibleCards() {
    const l = [];
    for (const c of $$('#view .card,#view .card-row')) { const r = c.getBoundingClientRect(); if (seen(r)) l.push([c, r]); else if (r.top > innerHeight) break; }
    return l;
  }

  // Al filtrar u ordenar, cada juego viaja de su sitio anterior al nuevo
  function shuffle(old) {
    let fresh = 0;
    for (const [c, r] of visibleCards()) {
      const o = old.get(c.dataset.id + c.classList.contains('card'));
      if (!o) { run(c, [{ opacity: 0, transform: 'scale(.9)' }, { opacity: 1, transform: 'none' }], 340, { delay: Math.min(fresh++, 14) * 16 }); continue; }
      const x = o.r.left - r.left, y = o.r.top - r.top;
      // Si no ha cambiado se conserva el elemento, y así la imagen no parpadea
      if (o.html === c.outerHTML && !o.c.isConnected) c.replaceWith(o.c);
      if (Math.abs(x) + Math.abs(y) > 1) run(o.c.isConnected ? o.c : c, [{ transform: `translate(${x}px,${y}px)` }, { transform: 'none' }], 520, { easing: SOFT });
    }
  }

  function enter(from) {
    const v = $('#view'); busy(650);
    if (ui.route === 'game') {
      run($('.hero>img.bg', v), [{ opacity: 0, transform: 'scale(1.07)' }, { opacity: 1, transform: 'none' }], 700);
      [...($('.hero .in', v)?.children ?? [])].forEach((e, i) => rise(e, 2 + i * 2, 26, 520));
      $$('.sheet>*', v).forEach((e, i) => rise(e, 5 + i * 2, 30, 520));
      zoom();
    } else if (ui.route === 'library') {
      const back = from?.startsWith('game:') && from.slice(5);
      run($('#feature', v), [{ opacity: 0, transform: 'scale(.975)' }, { opacity: 1, transform: 'none' }], 480);
      rise($('.head', v), 1, 12); rise($('.empty', v), 0, 22, 520);
      visibleCards().forEach(([c], i) => c.dataset.id === back
        ? run(c, [{ opacity: 0, transform: 'scale(1.18)' }, { opacity: 1, transform: 'none' }], 560, { easing: SOFT })
        : rise(c, 1 + Math.min(i, 18), 22));
    } else {
      rise($('.page>h1', v), 0, 12);
      $$('.tile,.panel', v).slice(0, 12).forEach((e, i) => rise(e, 1 + i * 1.6, 22, 460));
      $$('.rank i', v).forEach((e, i) => { e.style.transformOrigin = '0 50%'; run(e, [{ transform: 'scaleX(0)' }, { transform: 'none' }], 760, { delay: 160 + i * 36 }); });
      $$('.days i', v).forEach((e, i) => { e.style.transformOrigin = '50% 100%'; run(e, [{ transform: 'scaleY(0)' }, { transform: 'none' }], 620, { delay: 120 + i * 12 }); });
    }
  }

  // La carátula pulsada se acerca y se funde con la ficha
  let picked = null;
  function pick(id) {
    picked = null; if (calm.matches || ui.route !== 'library') return;
    const img = $(`#view .card[data-id="${CSS.escape(id)}"] .cover`), r = img?.getBoundingClientRect();
    if (r && seen(r)) picked = { r, node: img.cloneNode(true) };
  }
  function zoom() {
    const p = picked; picked = null; if (!p) return;
    const { r, node } = p; $$('.go,.badge', node).forEach(n => n.remove());
    node.setAttribute('aria-hidden', 'true');
    node.style.cssText = `position:fixed;left:${r.left}px;top:${r.top}px;width:${r.width}px;height:${r.height}px;transition:none;z-index:15;pointer-events:none`;
    document.body.append(node);
    const x = (innerWidth * .56 - r.left - r.width / 2) * .55, y = (innerHeight * .3 - r.top - r.height / 2) * .55;
    const a = run(node, [{ opacity: 1, transform: 'none' }, { opacity: 0, transform: `translate(${x}px,${y}px) scale(1.7)` }], 420);
    if (a) a.onfinish = a.oncancel = () => node.remove(); else node.remove();
  }

  /* ---------- marcadores que se deslizan ---------- */
  // El fondo de la opción activa viaja desde la anterior
  function slide(old, el) {
    if (!old || !el || calm.matches) return;
    const r = el.getBoundingClientRect(), x = old.left - r.left, y = old.top - r.top;
    if (!old.width || !r.width || Math.abs(x) + Math.abs(y) < 2) return;
    const m = document.createElement('i'); m.className = 'mark'; m.style.background = getComputedStyle(el).background;
    el.classList.add('sliding'); el.prepend(m);
    const a = run(m, [{ transform: `translate(${x}px,${y}px) scaleX(${old.width / r.width})` }, { transform: 'none' }], 460, { easing: SOFT });
    a.onfinish = a.oncancel = () => { m.remove(); el.classList.remove('sliding'); };
  }

  /* ---------- salidas ---------- */
  // Lo que se cierra pasa a una capa aparte, para que deje de contar como abierto en el acto
  function leave(el, target, frames, ms) {
    if (calm.matches || !el.isConnected) return el.remove();
    const r = el.getBoundingClientRect();
    el.inert = true; el.classList.add('leaving'); $('#ghosts').append(el);
    if (el.matches('.toast')) el.style.cssText += `;position:fixed;left:${r.left}px;top:${r.top}px;width:${r.width}px;margin:0`;
    const a = run(target ?? el, frames, ms, { easing: 'cubic-bezier(.4,0,1,1)', fill: 'forwards' });
    a.onfinish = a.oncancel = () => el.remove();
  }

  // Al señalar un juego se va preparando su imagen grande, para que la ficha se abra sin tirones
  let warmId = null, warmT, warmImg;
  function warm(id) {
    if (id === warmId) return; warmId = id; clearTimeout(warmT);
    warmT = setTimeout(() => { const g = game(id), p = g?.hero || g?.cover; if (!p) return; warmImg = new Image(); warmImg.src = media(p); warmImg.decode().catch(() => {}); }, 70);
  }
  addEventListener('focusin', e => { const c = e.target.closest?.('#view .card,#view .card-row'); if (c) warm(c.dataset.id); });

  /* ---------- carátulas en relieve ---------- */
  let tilted = null;
  const flat = () => { if (tilted) { tilted.style.removeProperty('--rx'); tilted.style.removeProperty('--ry'); tilted = null; } };
  addEventListener('pointermove', e => {
    if (e.pointerType !== 'mouse' || calm.matches) return;
    const c = e.target.closest?.('#view .card'); if (c !== tilted) flat();
    if (!c) return;
    warm(c.dataset.id);
    const w = c.offsetWidth, h = c.firstElementChild.offsetHeight; tilted = c;
    const r = c.getBoundingClientRect();
    c.style.setProperty('--ry', (((e.clientX - r.left) / w - .5) * 11).toFixed(2) + 'deg');
    c.style.setProperty('--rx', ((.5 - Math.min(1, (e.clientY - r.top) / h)) * 9).toFixed(2) + 'deg');
  }, { passive: true });
  document.addEventListener('pointerleave', flat);

  return { run, rise, pop, SOFT, POP, before, after, slide, leave, pick, busy, warm, get calm() { return calm.matches; } };
})();
