/* Vitrina - Copyright (C) 2026 pablolaya_
   SPDX-License-Identifier: GPL-3.0-only */
'use strict';
/* Modo a pantalla completa, manejable con mando, teclado o ratón. */
const big = {
  on: false, tab: 0, i: 0, list: [], bg: 0, src: null,
  tabs() { return [[tx('Recent'), g => g.lastPlayed], [tx('Favorites'), g => g.favorite], [tx('Installed'), g => g.installed], [tx('All'), () => true]].map(([t, f]) => [t, S.games.filter(g => !g.hidden && f(g)).sort((a, b) => t === tx('All') ? cmp(a.name, b.name) : b.lastPlayed - a.lastPlayed || cmp(a.name, b.name))]).filter(([t, l]) => l.length || t === tx('All')); },
  open() { if (this.on) return; this.on = true; this.src = null; this.tab = this.i = 0; closePop(); call('fullscreen', { on: true }); document.activeElement?.blur(); $('#big').hidden = false; $('#big').innerHTML = '<div class="bgs"><img alt=""><img alt=""></div><div class="sh"></div><div class="hd"><div class="pill glass tabs" data-glass="60"></div><span class="clock"></span></div><div class="info" aria-live="polite"></div><div class="rowb"><div class="track"></div></div><div class="pill glass hints" data-glass="60"></div>'; this.sig = null; motion.busy(700); music.open(); this.render();
    motion.run($('#big'), [{ opacity: 0 }, { opacity: 1 }], 260); motion.rise($('#big .track'), 3, 60, 620); motion.rise($('#big .tabs'), 2, -30, 480); motion.rise($('#big .hints'), 6, 30, 480); },
  close() { this.on = false; music.close(); motion.busy(400); $('#big').hidden = true; $('#big').innerHTML = ''; call('fullscreen', { on: false }); render(); },
  render() {
    const T = this.tabs(); this.tab = Math.min(this.tab, T.length - 1);
    const el = $('#big'), cur = this.list[this.i]?.id; this.list = T[this.tab][1];
    const at = this.list.findIndex(g => g.id === cur); if (at >= 0 && this.keep !== false) this.i = at; this.keep = true;
    this.i = Math.max(0, Math.min(this.i, this.list.length - 1));
    $('.tabs', el).innerHTML = '<b class="lr" hidden></b>' + T.map(([t], k) => `<button tabindex="-1" class="${k === this.tab ? 'on' : ''}" data-t="${k}">${t}</button>`).join('') + '<b class="lr" hidden></b>';
    const sig = this.tab + this.list.map(g => g.id + g.cover + g.installed).join();
    if (sig !== this.sig) { this.sig = sig; $('.track', el).innerHTML = ''; }
    this.focus();
  },
  // Solo existen las carátulas cercanas a la elegida; el hueco de las anteriores es el margen de la primera
  strip(tr) {
    const a = Math.max(0, this.i - 18), b = Math.min(this.list.length, this.i + 19), have = new Map([...tr.children].map(c => [+c.dataset.c, c]));
    for (const [k, c] of have) { c.style.marginLeft = ''; if (k < a || k >= b) c.remove(); }
    let next = tr.firstChild;
    for (let k = a; k < b; k++) {
      if (have.has(k)) { next = have.get(k).nextSibling; continue; }
      const g = this.list[k], t = document.createElement('template');
      t.innerHTML = `<div class="bc ${g.installed ? '' : 'off'}" data-c="${k}">${art(g)}</div>`; tr.insertBefore(t.content.firstChild, next);
    }
    const c = tr.firstChild, s = c.offsetWidth + parseFloat(getComputedStyle(tr).columnGap);
    c.style.marginLeft = a * s + 'px';
    return { s, far: have.size > 0 && !have.has(this.i) };
  },
  focus() {
    const el = $('#big'), g = this.list[this.i], tr = $('.track', el);
    $('.bc.on', el)?.classList.remove('on'); $('.clock', el).textContent = new Date().toLocaleTimeString(LOC, { hour: '2-digit', minute: '2-digit' });
    music.show(g);
    if (!g) { $('.info', el).innerHTML = '<p>' + tx('There are no games in the library yet.') + '</p>'; return; }
    const { s, far } = this.strip(tr), c = $(`[data-c="${this.i}"]`, tr), pad = parseFloat(getComputedStyle(tr).paddingLeft); c.classList.add('on');
    if (far) tr.style.transition = 'none'; // un salto largo cruzaría un hueco vacío
    tr.style.transform = `translateX(${-Math.max(0, Math.min(this.i * s - c.offsetWidth * 1.2, this.list.length * s + 2 * pad - innerWidth))}px)`;
    if (far) { tr.offsetWidth; tr.style.transition = ''; }
    const r = running(g.id);
    const other = this.shown !== g.id; this.shown = g.id;
    $('.info', el).innerHTML = `${g.logo ? `<img class="logo" src="${media(g.logo)}" alt="${esc(g.name)}">` : `<h1>${esc(g.name)}</h1>`}<p>${r ? (r.state === 'running' ? tx('Playing now') : tx('Opening…')) : g.lastPlayed ? tx('{0}, {1} in total', ago(g.lastPlayed), dur(g.playtimeSec)) : g.installed ? tx('Not played yet') : tx('Not installed')}</p>`;
    if (other) motion.run($('.info', el), [{ opacity: 0, transform: 'translateX(26px)' }, { opacity: 1, transform: 'none' }], 380);
    const L = pads.layout, k = (i, t) => this.padOn ? pads.key(i) : `<b class="k">${t}</b>`;
    $$('.tabs .lr', el).forEach((n, j) => { n.hidden = !this.padOn; n.textContent = j ? L.r : L.l; });
    const h = [[k(L.ok, tx('Enter')), r ? tx('Close game') : g.installed ? tx('Play') : tx('Install')], [k(2, 'F'), g.favorite ? tx('Unfavorite') : tx('Favorite')], [k(3, 'R'), tx('Random')], [this.padOn ? `<b class="k">${L.m}</b>` : k(0, 'M'), S.settings.bigMusic ? tx('Mute') : tx('Turn on music')], [k(L.back, 'Esc'), tx('Exit')]];
    $('.hints', el).innerHTML = h.map(([k, t]) => `<span>${k}${t}</span>`).join('');
    const src = g.hero || g.cover; if (src !== this.src) { this.src = src; const im = $$('.bgs img', el); im[this.bg].classList.remove('on'); this.bg ^= 1; if (src) { im[this.bg].src = media(src); im[this.bg].classList.toggle('soft', !!softArt(g)); im[this.bg].classList.add('on'); motion.run(im[this.bg], [{ transform: 'scale(1.06)' }, { transform: 'none' }], 1100); } }
  },
  do(a) {
    if ($('#modal').lastChild) { if (a === 'back') $('#modal').lastChild._close(); if (a === 'ok') document.activeElement.closest('#modal') && document.activeElement.click(); if (a === 'left' || a === 'right') { const l = $$('#modal .back:last-child footer .btn'); l[a === 'left' ? 0 : l.length - 1]?.focus(); } return; }
    const g = this.list[this.i], n = this.list.length;
    if (a === 'back') return this.close();
    if (a === 'mute') { music.toggle(); return this.focus(); }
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
  const inModal = $('#modal').lastChild, a = { ArrowLeft: 'left', ArrowRight: 'right', ArrowUp: 'prev', ArrowDown: 'next', Enter: 'ok', Escape: 'back', F11: 'back', f: 'fav', r: 'rand', m: 'mute' }[e.key];
  if (!a || (inModal && e.key === 'Enter')) return;
  e.preventDefault(); e.stopImmediatePropagation(); big.padOn = false; big.do(a);
}, true);
setInterval(() => big.on && ($('#big .clock').textContent = new Date().toLocaleTimeString(LOC, { hour: '2-digit', minute: '2-digit' })), 10000);

pad();

/* ---------- arranque ---------- */
(async () => {
  S = await call('init'); ui.scanning = S.scanning;
  if (sessionStorage.route) { ui.route = sessionStorage.route; sessionStorage.route = ''; }
  applyLook(); side(); top_(); render(); dock(); Glass.scan();
  if (S.updated) toast(S.updated.ok ? tx('{0} is now on version {1}.', 'Vitrina', S.version) : tx('Vitrina {0} couldn’t be installed. You still have version {1}.', S.updated.version, S.version));
  if (!S.settings.welcomeDone || sessionStorage.setup) return setup.open();
  if (!S.settings.language) await chooseLanguage();
  if (S.settings.startFullscreen) big.open();
})().catch(e => { document.body.textContent = tx('Vitrina couldn’t start: {0}', e.message); });
