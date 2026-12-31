/* Vitrina - Copyright (C) 2026 pablolaya_
   SPDX-License-Identifier: GPL-3.0-only */
'use strict';
/* Liquid Glass: para cada superficie se calcula un mapa de desplazamiento con la forma
   de su borde (rectángulo redondeado con bisel) y se aplica como backdrop-filter.
   El centro queda limpio y el borde curva lo que hay detrás, como una lente. */
const Glass = (() => {
  const NS = 'http://www.w3.org/2000/svg';
  const defs = document.getElementById('defs');
  const maps = new Map(), live = new Map();
  let seq = 0, blur = 10, power = 60;

  function map(w, h, r, bezel) {
    const key = `${w}x${h}x${r}x${bezel}`;
    if (maps.has(key)) return maps.get(key);
    const k = w * h > 120000 ? 0.5 : 1;
    const W = Math.max(2, Math.round(w * k)), H = Math.max(2, Math.round(h * k)), R = r * k, B = bezel * k;
    const c = document.createElement('canvas'); c.width = W; c.height = H;
    const x = c.getContext('2d'), img = x.createImageData(W, H), d = img.data;
    const cx = W / 2, cy = H / 2, ix = cx - R, iy = cy - R;
    for (let j = 0, p = 0; j < H; j++) for (let i = 0; i < W; i++, p += 4) {
      const dx = i + .5 - cx, dy = j + .5 - cy, qx = Math.abs(dx) - ix, qy = Math.abs(dy) - iy;
      let dist, nx = 0, ny = 0;
      if (qx > 0 && qy > 0) { const l = Math.hypot(qx, qy) || 1; dist = R - l; nx = qx / l; ny = qy / l; }
      else if (qx > qy) { dist = cx - Math.abs(dx); nx = 1; }
      else { dist = cy - Math.abs(dy); ny = 1; }
      const t = Math.min(1, Math.max(0, dist / B)), m = Math.pow(1 - t, 2.1);
      d[p] = 128 - Math.sign(dx) * nx * m * 127;
      d[p + 1] = 128 - Math.sign(dy) * ny * m * 127;
      d[p + 2] = 128; d[p + 3] = 255;
    }
    x.putImageData(img, 0, 0);
    const url = c.toDataURL();
    if (maps.size > 60) maps.delete(maps.keys().next().value);
    maps.set(key, url);
    return url;
  }

  const el = (n, a) => { const e = document.createElementNS(NS, n); for (const k in a) e.setAttribute(k, a[k]); return e; };

  function build(node) {
    const st = live.get(node); if (!st) return;
    const w = node.offsetWidth, h = node.offsetHeight; if (!w || !h) return;
    const r = Math.min(+node.dataset.glass || 20, w / 2, h / 2), bezel = Math.max(6, Math.min(r, 26));
    const b = node.dataset.blur ? +node.dataset.blur * blur / 10 : blur * .55;
    // Con mucho desenfoque la refracción no se distingue y cuesta fotogramas en las ventanas grandes
    if (b >= 18) { st.filter?.remove(); st.filter = null; st.rev++; node.style.backdropFilter = `blur(${b}px) saturate(1.5)`; return; }
    if (power === 0) { st.filter?.remove(); st.filter = null; node.style.backdropFilter = `blur(${b + 8}px) saturate(1.6)`; return; }
    const f = el('filter', { id: 'lg' + st.id + '_' + (++st.rev), x: 0, y: 0, width: w, height: h, filterUnits: 'userSpaceOnUse', primitiveUnits: 'userSpaceOnUse', 'color-interpolation-filters': 'sRGB' });
    f.append(el('feImage', { href: map(w, h, Math.round(r), Math.round(bezel)), x: 0, y: 0, width: w, height: h, preserveAspectRatio: 'none', result: 'm' }));
    const s = bezel * 2.6 * power / 60;
    // Aberración cromática: el rojo se desvía algo menos que el azul.
    const rows = ['1 0 0 0 0  0 0 0 0 0  0 0 0 0 0  0 0 0 1 0', '0 0 0 0 0  0 1 0 0 0  0 0 0 0 0  0 0 0 1 0', '0 0 0 0 0  0 0 0 0 0  0 0 1 0 0  0 0 0 1 0'];
    [.88, 1, 1.12].forEach((q, i) => {
      f.append(el('feDisplacementMap', { in: 'SourceGraphic', in2: 'm', scale: s * q, xChannelSelector: 'R', yChannelSelector: 'G', result: 'd' + i }));
      f.append(el('feColorMatrix', { in: 'd' + i, type: 'matrix', values: rows[i], result: 'c' + i }));
    });
    f.append(el('feBlend', { in: 'c0', in2: 'c1', mode: 'screen', result: 'rg' }), el('feBlend', { in: 'rg', in2: 'c2', mode: 'screen' }));
    defs.append(f);
    node.style.backdropFilter = `blur(${b}px) url(#${f.id}) saturate(1.5)`;
    const old = st.filter; st.filter = f;
    if (old) requestAnimationFrame(() => old.remove());
  }

  const ro = new ResizeObserver(es => es.forEach(e => {
    const st = live.get(e.target); if (!st) return;
    clearTimeout(st.t); st.t = setTimeout(() => build(e.target), st.rev ? 90 : 0);
  }));

  // Registra las superficies nuevas y limpia las que ya no están en la página.
  function scan() {
    for (const [n, st] of live) if (!n.isConnected) { ro.unobserve(n); st.filter?.remove(); live.delete(n); }
    document.querySelectorAll('[data-glass]').forEach(n => { if (!live.has(n)) { live.set(n, { id: ++seq, rev: 0 }); build(n); ro.observe(n); } });
  }
  new MutationObserver(scan).observe(document.body, { childList: true, subtree: true });

  // Reflejo que sigue al puntero
  let raf = 0;
  addEventListener('pointermove', e => {
    if (raf) return;
    raf = requestAnimationFrame(() => {
      raf = 0;
      for (const n of live.keys()) {
        const b = n.getBoundingClientRect();
        if (e.clientX < b.left - 80 || e.clientX > b.right + 80 || e.clientY < b.top - 80 || e.clientY > b.bottom + 80) { if (n._lit) { n.style.setProperty('--lit', 0); n._lit = 0; } continue; }
        n.style.setProperty('--mx', e.clientX - b.left + 'px'); n.style.setProperty('--my', e.clientY - b.top + 'px');
        if (!n._lit) { n.style.setProperty('--lit', 1); n._lit = 1; }
      }
    });
  }, { passive: true });

  return { scan, set(b, p) { if (b === blur && p === power) return; blur = b; power = p; for (const n of live.keys()) build(n); } };
})();
