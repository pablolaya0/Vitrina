/* Vitrina - Copyright (C) 2026 pablolaya_
   SPDX-License-Identifier: GPL-3.0-only */
'use strict';
/* Bibliotecas grandes: de cada rejilla o lista solo existen las filas que se ven y unas pocas más
   por arriba y por abajo. El hueco del resto se reserva con relleno, así que la barra de
   desplazamiento mide lo mismo que si estuvieran todas. */
const lots = (() => {
  let all = [], live = [], m = null, width = 0;
  const html = { grid: g => card(g), list: g => row(g) };
  const node = (g, view) => { const t = document.createElement('template'); t.innerHTML = html[view](g); return t.content.firstElementChild; };

  // Columnas y alto de fila, medidos en un juego de verdad para respetar el tamaño de letra y de carátula
  function measure(l) {
    l.el.style.padding = '0'; l.el.replaceChildren(node(l.games[0], l.view));
    const cs = getComputedStyle(l.el), c = getComputedStyle(l.el.firstChild), h = parseFloat(c.height) + parseFloat(c.marginTop) + parseFloat(c.marginBottom);
    m = l.view === 'grid' ? { cols: cs.gridTemplateColumns.split(' ').length, h, gap: parseFloat(cs.rowGap) || 0 } : { cols: 1, h, gap: 0 };
  }
  const space = (l, a, b) => { const rows = Math.ceil(l.ids.length / m.cols), s = m.h + m.gap; l.el.style.padding = a === b ? `${rows * s - m.gap}px 0 0` : `${a * s}px 0 ${(rows - b) * s}px`; l.a = a; l.b = b; };
  function size() {
    const v = $('#view');
    for (let i = 0; i < 2; i++) { // la barra de desplazamiento puede aparecer y estrechar la página
      width = v.clientWidth; measure(live[0]);
      for (const l of live) { l.el.replaceChildren(); space(l, 0, 0); }
      if (v.clientWidth === width) break;
    }
  }

  /* Prepara las secciones que acaba de escribir library() */
  function start(y) {
    const v = $('#view');
    live = all.map((l, i) => ({ ...l, el: $(`[data-lot="${i}"]`, v) })); all = [];
    if (live.length) { size(); v.scrollTop = y; paint(); }
  }

  /* Dibuja lo que falta y quita lo que ha quedado lejos */
  function paint() {
    if (ui.route !== 'library' || !live.length) return;
    const v = $('#view'), H = v.clientHeight, extra = Math.max(400, H * .6), s = m.h + m.gap, tops = live.map(l => l.el.getBoundingClientRect().top);
    live.forEach((l, i) => {
      const rows = Math.ceil(l.ids.length / m.cols), at = y => Math.max(0, Math.min(rows, y));
      let a = at(Math.floor((-extra - tops[i]) / s)), b = at(Math.ceil((H + extra - tops[i]) / s));
      if (a >= b) a = b = 0;
      if (a === l.a && b === l.b) return;
      const want = l.ids.slice(a * m.cols, b * m.cols), keep = new Set(want), have = new Map();
      for (const c of [...l.el.children]) {
        if (keep.has(c.dataset.id)) { have.set(c.dataset.id, c); continue; }
        if (c === document.activeElement) v.focus({ preventScroll: true });
        c.remove();
      }
      let next = l.el.firstChild;
      for (const id of want) {
        const c = have.get(id);
        if (c) { next = c.nextSibling; continue; }
        const g = game(id); if (g) l.el.insertBefore(node(g, l.view), next);
      }
      space(l, a, b);
    });
  }

  $('#view').addEventListener('scroll', paint, { passive: true });
  new ResizeObserver(() => { const v = $('#view'); if (ui.route !== 'library' || !live.length || v.clientWidth === width) return void paint(); const y = v.scrollTop; size(); v.scrollTop = y; paint(); }).observe($('#view'));

  return {
    add(games, view) { all.push({ games, view, ids: games.map(g => g.id) }); return `<div class="${view === 'grid' ? 'grid' : 'rows'}" data-lot="${all.length - 1}"></div>`; },
    start, paint, clear() { all = []; live = []; },
  };
})();
