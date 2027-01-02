/* Vitrina - Copyright (C) 2026 pablolaya_
   SPDX-License-Identifier: GPL-3.0-only */
'use strict';
/* Mando: reconoce de qué tipo es y con qué nombres se muestran sus botones.
   Los números son posiciones del mando estándar: 0 abajo, 1 derecha, 2 izquierda, 3 arriba. */
const shape = d => `<svg viewBox="0 0 24 24">${d}</svg>`;
const PADS = {
  xbox: { name: 'Xbox', ok: 0, back: 1, keys: ['A', 'B', 'X', 'Y'], l: 'LB', r: 'RB', m: 'RS', combo: tx('View + Menu') },
  playstation: {
    name: 'PlayStation', ok: 0, back: 1, keys: [tx('Cross'), tx('Circle'), tx('Square'), tx('Triangle')], l: 'L1', r: 'R1', m: 'R3', combo: 'Create + Options',
    art: [shape('<path d="M5 5l14 14M19 5L5 19"/>'), shape('<circle cx="12" cy="12" r="8"/>'), shape('<path d="M5 5h14v14H5z"/>'), shape('<path d="M12 4l9 15.5H3z"/>')],
  },
  // En Nintendo se confirma con el botón derecho (A) y se vuelve con el de abajo (B)
  nintendo: { name: 'Nintendo', ok: 1, back: 0, keys: ['B', 'A', 'Y', 'X'], l: 'L', r: 'R', m: 'RS', combo: tx('− and +') },
};
const MODELS = {
  '054c:0ce6': 'DualSense', '054c:0df2': 'DualSense Edge', '054c:05c4': 'DualShock 4', '054c:09cc': 'DualShock 4', '054c:0268': 'DualShock 3',
  '057e:2009': 'Nintendo Switch Pro', '057e:2069': 'Nintendo Switch 2 Pro', '057e:2006': tx('Left Joy-Con'), '057e:2007': tx('Right Joy-Con'), '057e:200e': 'Joy-Con',
};
function padInfo(id = '') {
  const v = /vendor:\s*([0-9a-f]{4})/i.exec(id)?.[1].toLowerCase(), p = /product:\s*([0-9a-f]{4})/i.exec(id)?.[1].toLowerCase();
  const kind = v === '054c' || /dualsense|dualshock|playstation|\bps[345]\b/i.test(id) ? 'playstation'
    : v === '057e' || /nintendo|joy-?con|switch/i.test(id) ? 'nintendo' : 'xbox';
  const model = MODELS[v + ':' + p] ?? (/xinput/i.test(id) ? tx('Xbox-compatible') : id.replace(/\s*\(.*$/, '').trim() || tx('unnamed'));
  // El DualShock 4 llama Share al botón que en el DualSense es Create
  return { kind, model, combo: model === 'DualShock 4' ? 'Share + Options' : null };
}

const held = {}; // botones pulsados, por mando y acción
const pads = {
  now: null, // último mando usado
  get choice() { return PADS[S?.settings.padLayout] ? S.settings.padLayout : 'auto'; },
  kindOf(p) { return this.choice !== 'auto' ? this.choice : p ? padInfo(p.id).kind : 'xbox'; },
  get layout() { return PADS[this.kindOf(this.now)]; },
  get combo() { return this.choice === 'auto' && this.now && padInfo(this.now.id).combo || this.layout.combo; },
  key(i) { const l = this.layout; return l.art ? `<b class="k" role="img" aria-label="${l.keys[i]}">${l.art[i]}</b>` : `<b class="k">${l.keys[i]}</b>`; },
  use(p) {
    if (this.now?.index === p?.index && this.now?.id === p?.id) return;
    this.now = p ? { index: p.index, id: p.id } : null; this.show();
  },
  show() {
    if (big.on) big.focus(); setup.pad();
    const el = $('#padinfo'); if (el) el.innerHTML = this.panel();
    $$('[data-combo]').forEach(k => { k.textContent = this.combo; });
  },
  panel() {
    const l = this.layout, both = `<b class="k">${l.l}</b><b class="k">${l.r}</b>`;
    const rows = [[this.key(l.ok), tx('Play')], [this.key(l.back), tx('Back')], [this.key(2), tx('Favorite')], [this.key(3), tx('Random')], [both, tx('Switch tabs')], [`<b class="k">${l.m}</b>`, tx('Music')]];
    return `<p>${this.now ? tx('Controller in use: {0}', esc(padInfo(this.now.id).model)) : tx('Press any button on the controller so Vitrina can recognize it.')}</p>
      <div class="padkeys">${rows.map(([k, t]) => `<span>${k}${t}</span>`).join('')}</div>`;
  },
};
addEventListener('gamepadconnected', e => { if (!pads.now) pads.use(e.gamepad); });
addEventListener('gamepaddisconnected', e => {
  const i = e.gamepad.index;
  if (pads.now?.index === i) pads.use([...navigator.getGamepads()].find(p => p && p.index !== i));
});

/* Se ignora cuando la ventana no tiene el foco (por ejemplo, con un juego abierto). */
function pad() {
  requestAnimationFrame(pad);
  if (!S) return;
  if (!document.hasFocus()) { for (const k in held) held[k] = Infinity; return; }
  const now = performance.now();
  for (const p of navigator.getGamepads()) {
    if (!p) continue;
    const l = PADS[pads.kindOf(p)], b = i => p.buttons[i]?.pressed, x = p.axes[0] || 0, y = p.axes[1] || 0;
    if (Math.abs(x) > .55 || Math.abs(y) > .55 || p.buttons.some(q => q.pressed)) pads.use(p);
    if (setup.on) for (let n = 0; n < 4; n++) setup.press(n, !!b(n));
    const k = { ok: b(l.ok), back: b(l.back), fav: b(2), rand: b(3), prev: b(4), next: b(5), left: b(14) || x < -.55, right: b(15) || x > .55, up: b(12) || y < -.55, down: b(13) || y > .55, combo: b(8) && b(9), mute: b(11) };
    for (const a in k) {
      const id = p.index + ':' + a;
      if (!k[a]) { held[id] = undefined; continue; }
      if (held[id] === undefined) held[id] = now + 380; else if (['left', 'right', 'up', 'down'].includes(a) && now > held[id]) held[id] = now + 110; else continue;
      if (setup.on) { if (a !== 'combo' && a !== 'mute') setup.do(a); continue; }
      if (a === 'up' || a === 'down') continue;
      if (a === 'combo') { big.padOn = true; if (big.on) big.close(); else big.open(); continue; }
      if (big.on) { big.padOn = true; big.do(a); }
    }
  }
}
