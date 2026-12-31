/* Vitrina - Copyright (C) 2026 los autores de Vitrina
   SPDX-License-Identifier: GPL-3.0-only */
'use strict';
/* Modo a pantalla completa, manejable con mando, teclado o ratón. */
const big = {
  on: false, tab: 0, i: 0, list: [], bg: 0, src: null,
  tabs() { return [['Recientes', g => g.lastPlayed], ['Favoritos', g => g.favorite], ['Instalados', g => g.installed], ['Todos', () => true]].map(([t, f]) => [t, S.games.filter(g => !g.hidden && f(g)).sort((a, b) => t === 'Todos' ? cmp(a.name, b.name) : b.lastPlayed - a.lastPlayed || cmp(a.name, b.name))]).filter(([t, l]) => l.length || t === 'Todos'); },
  open() { if (this.on) return; this.on = true; this.src = null; this.tab = this.i = 0; closePop(); call('fullscreen', { on: true }); document.activeElement?.blur(); $('#big').hidden = false; $('#big').innerHTML = '<div class="bgs"><img alt=""><img alt=""></div><div class="sh"></div><div class="hd"><div class="pill glass tabs" data-glass="60"></div><span class="clock"></span></div><div class="info"></div><div class="rowb"><div class="track"></div></div><div class="pill glass hints" data-glass="60"></div>'; this.sig = null; this.render(); },
  close() { this.on = false; $('#big').hidden = true; $('#big').innerHTML = ''; call('fullscreen', { on: false }); render(); },
  render() {
    const T = this.tabs(); this.tab = Math.min(this.tab, T.length - 1);
    const el = $('#big'), cur = this.list[this.i]?.id; this.list = T[this.tab][1];
    const at = this.list.findIndex(g => g.id === cur); if (at >= 0 && this.keep !== false) this.i = at; this.keep = true;
    this.i = Math.max(0, Math.min(this.i, this.list.length - 1));
    $('.tabs', el).innerHTML = T.map(([t], k) => `<button tabindex="-1" class="${k === this.tab ? 'on' : ''}" data-t="${k}">${t}</button>`).join('');
    const sig = this.tab + this.list.map(g => g.id + g.cover + g.installed).join();
    if (sig !== this.sig) { this.sig = sig; $('.track', el).innerHTML = this.list.map((g, k) => `<div class="bc ${g.installed ? '' : 'off'}" data-c="${k}">${art(g)}</div>`).join(''); }
    this.focus();
  },
  focus() {
    const el = $('#big'), g = this.list[this.i], tr = $('.track', el);
    $('.bc.on', el)?.classList.remove('on'); $('.clock', el).textContent = new Date().toLocaleTimeString('es', { hour: '2-digit', minute: '2-digit' });
    if (!g) { $('.info', el).innerHTML = '<p>Aún no hay juegos en la biblioteca.</p>'; return; }
    const c = tr.children[this.i]; c.classList.add('on');
    const pad = parseFloat(getComputedStyle(tr).paddingLeft); tr.style.transform = `translateX(${-Math.max(0, Math.min(c.offsetLeft - pad - c.offsetWidth * 1.2, tr.scrollWidth - innerWidth))}px)`;
    const r = running(g.id);
    $('.info', el).innerHTML = `${g.logo ? `<img class="logo" src="${media(g.logo)}" alt="${esc(g.name)}">` : `<h1>${esc(g.name)}</h1>`}<p>${r ? (r.state === 'running' ? 'Jugando ahora' : 'Abriendo…') : g.lastPlayed ? `${ago(g.lastPlayed)}, ${dur(g.playtimeSec)} en total` : g.installed ? 'Sin estrenar' : 'Sin instalar'}</p>`;
    const h = [[this.padOn ? 'A' : 'Intro', r ? 'Cerrar juego' : g.installed ? 'Jugar' : 'Instalar'], [this.padOn ? 'X' : 'F', g.favorite ? 'Quitar favorito' : 'Favorito'], [this.padOn ? 'Y' : 'R', 'Al azar'], [this.padOn ? 'B' : 'Esc', 'Salir']];
    $('.hints', el).innerHTML = h.map(([k, t]) => `<span><b>${k}</b>${t}</span>`).join('');
    const src = g.hero || g.cover; if (src !== this.src) { this.src = src; const im = $$('.bgs img', el); im[this.bg].classList.remove('on'); this.bg ^= 1; if (src) { im[this.bg].src = media(src); im[this.bg].classList.add('on'); } }
  },
  do(a) {
    if ($('#modal').lastChild) { if (a === 'back') $('#modal').lastChild._close(); if (a === 'ok') document.activeElement.closest('#modal') && document.activeElement.click(); if (a === 'left' || a === 'right') { const l = $$('#modal .back:last-child footer .btn'); l[a === 'left' ? 0 : l.length - 1]?.focus(); } return; }
    const g = this.list[this.i], n = this.list.length;
    if (a === 'back') return this.close();
    if (a === 'prev' || a === 'next') { const t = this.tabs().length; this.tab = (this.tab + (a === 'next' ? 1 : t - 1)) % t; this.i = 0; this.keep = false; return this.render(); }
    if (!g) return;
    if (a === 'left') this.i = Math.max(0, this.i - 1); if (a === 'right') this.i = Math.min(n - 1, this.i + 1);
    if (a === 'rand') this.i = Math.floor(Math.random() * n);
    if (a === 'ok') { const r = running(g.id); return r ? (r.state === 'running' ? stopGame(g) : act('stop', { id: g.id })) : play(g); }
    if (a === 'fav') return patch(g, { favorite: !g.favorite });
    this.focus();
  },
};
$('#big').addEventListener('click', e => { const t = e.target.closest('[data-t]'), c = e.target.closest('[data-c]'); if (t) { big.tab = +t.dataset.t; big.i = 0; big.keep = false; big.render(); } if (c) { if (+c.dataset.c === big.i) big.do('ok'); else { big.i = +c.dataset.c; big.focus(); } } });
$('#big').addEventListener('wheel', e => big.do(e.deltaY > 0 ? 'right' : 'left'), { passive: true });
addEventListener('keydown', e => {
  if (!big.on) return;
  const inModal = $('#modal').lastChild, a = { ArrowLeft: 'left', ArrowRight: 'right', ArrowUp: 'prev', ArrowDown: 'next', Enter: 'ok', Escape: 'back', F11: 'back', f: 'fav', r: 'rand' }[e.key];
  if (!a || (inModal && e.key === 'Enter')) return;
  e.preventDefault(); e.stopImmediatePropagation(); big.padOn = false; big.do(a);
}, true);
setInterval(() => big.on && ($('#big .clock').textContent = new Date().toLocaleTimeString('es', { hour: '2-digit', minute: '2-digit' })), 10000);

/* Mando: se ignora cuando la ventana no tiene el foco (por ejemplo, con un juego abierto). */
const held = {};
function pad() {
  requestAnimationFrame(pad);
  if (!document.hasFocus()) { for (const k in held) held[k] = Infinity; return; }
  const now = performance.now();
  for (const p of navigator.getGamepads()) {
    if (!p) continue;
    const b = i => p.buttons[i]?.pressed, x = p.axes[0] || 0, k = { ok: b(0), back: b(1), fav: b(2), rand: b(3), prev: b(4), next: b(5), left: b(14) || x < -.55, right: b(15) || x > .55, combo: b(8) && b(9) };
    for (const a in k) {
      const id = p.index + a;
      if (!k[a]) { delete held[id]; continue; }
      if (held[id] === undefined) held[id] = now + 380; else if ((a === 'left' || a === 'right') && now > held[id]) held[id] = now + 110; else continue;
      if (a === 'combo') { big.on ? big.close() : big.open(); continue; }
      if (big.on) { big.padOn = true; big.do(a); }
    }
  }
}
pad();

/* ---------- arranque ---------- */
(async () => {
  S = await call('init'); ui.scanning = S.settings.scanOnStart && S.settings.welcomeDone;
  applyLook(); side(); top_(); render(); dock(); Glass.scan();
  if (!S.settings.welcomeDone) welcome(); else if (S.settings.startFullscreen) big.open();
})().catch(e => { document.body.textContent = 'Vitrina no pudo arrancar: ' + e.message; });
