/* Vitrina - Copyright (C) 2026 pablolaya_
   SPDX-License-Identifier: GPL-3.0-only */
'use strict';
/* ---------- puente con la app ---------- */
const wv = window.chrome.webview, pending = new Map();
let callId = 0;
function call(m, a = {}, files) {
  return new Promise((ok, no) => {
    const id = ++callId; pending.set(id, { ok, no });
    files ? wv.postMessageWithAdditionalObjects({ id, m, a }, files) : wv.postMessage({ id, m, a });
  });
}
wv.addEventListener('message', ({ data }) => {
  if (data.ev) return events[data.ev]?.(data.d);
  const p = pending.get(data.id); if (!p) return;
  pending.delete(data.id);
  'e' in data ? p.no(new Error(data.e)) : p.ok(data.r);
});
// Llama y muestra el error si lo hay
const act = async (m, a, files) => { try { return await call(m, a, files) ?? true; } catch (e) { toast(e.message); return null; } };

/* ---------- idioma ---------- */
// lang.js lo genera la app: LANG, LOC (formato de fechas y números) y TEXTS. Los textos se escriben en inglés y es.json los traduce.
const tx = (s, ...a) => (TEXTS[s] ?? s.split('~')[0]).replace(/\{(\d)\}/g, (m, i) => a[i] ?? m);
document.documentElement.lang = LANG;

/* ---------- utilidades ---------- */
const $ = (s, r = document) => r.querySelector(s), $$ = (s, r = document) => [...r.querySelectorAll(s)];
const esc = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
const media = p => 'https://media.vitrina.example/' + p;
const P = {
  grid: 'M4 4h6v6H4zM14 4h6v6h-6zM4 14h6v6H4zM14 14h6v6h-6z', list: 'M9 6h11M9 12h11M9 18h11M4.5 6m-.4 0a.4.4 0 1 0 .8 0a.4.4 0 1 0-.8 0M4.5 12m-.4 0a.4.4 0 1 0 .8 0a.4.4 0 1 0-.8 0M4.5 18m-.4 0a.4.4 0 1 0 .8 0a.4.4 0 1 0-.8 0', heart: 'M12 20s-7.5-4.6-7.5-10A4.3 4.3 0 0 1 12 7.2 4.3 4.3 0 0 1 19.5 10c0 5.4-7.5 10-7.5 10z',
  disk: 'M4 14h16M6.5 5h11L20 14v5H4v-5zM16.5 16.800m-.4 0a.4.4 0 1 0 .8 0a.4.4 0 1 0-.8 0', eye: 'M2.5 12S6 5.5 12 5.5 21.5 12 21.5 12 18 18.5 12 18.5 2.5 12 2.5 12zM12 9.500a2.5 2.5 0 1 0 0 5 2.5 2.5 0 0 0 0-5z', hide: 'M4 4l16 16M9.5 5.800C15.5 4 20 9 21.5 12c-.6 1.2-1.5 2.5-2.7 3.600M6 7.500C4 9 3 11 2.5 12c1.5 3 6 8 12 6.2',
  chart: 'M5 20V11M12 20V4M19 20v-6', gear: 'M12 8.500a3.5 3.5 0 1 0 0 7 3.5 3.5 0 0 0 0-7zM12 2.800v2.400M12 18.800v2.400M2.8 12h2.400M18.8 12h2.400M5.5 5.500l1.7 1.700M16.8 16.800l1.7 1.700M5.5 18.500l1.7-1.700M16.8 7.200l1.7-1.7', search: 'M10.5 4a6.5 6.5 0 1 0 0 13 6.5 6.5 0 0 0 0-13zM15.5 15.500L20 20',
  plus: 'M12 5v14M5 12h14', sync: 'M20 11a8 8 0 0 0-14.5-3.500L4 9M4 4.500V9h4.500M4 13a8 8 0 0 0 14.5 3.500L20 15M20 19.500V15h-4.5', filter: 'M4 7h16M7 12h10M10 17h4', sort: 'M7 5v14M4 16l3 3 3-3M17 19V5M14 8l3-3 3 3', dice: 'M5 4h14a1 1 0 0 1 1 1v14a1 1 0 0 1-1 1H5a1 1 0 0 1-1-1V5a1 1 0 0 1 1-1zM8.5 8.500m-.4 0a.4.4 0 1 0 .8 0a.4.4 0 1 0-.8 0M15.5 8.500m-.4 0a.4.4 0 1 0 .8 0a.4.4 0 1 0-.8 0M12 12m-.4 0a.4.4 0 1 0 .8 0a.4.4 0 1 0-.8 0M8.5 15.500m-.4 0a.4.4 0 1 0 .8 0a.4.4 0 1 0-.8 0M15.5 15.500m-.4 0a.4.4 0 1 0 .8 0a.4.4 0 1 0-.8 0',
  tv: 'M3.5 5h17v11h-17zM8 20h8', min: 'M6 12h12', max: 'M6.5 6.500h11v11h-11z', x: 'M6 6l12 12M18 6L6 18', back: 'M14.5 5l-7 7 7 7', more: 'M5.5 12m-.4 0a.4.4 0 1 0 .8 0a.4.4 0 1 0-.8 0M12 12m-.4 0a.4.4 0 1 0 .8 0a.4.4 0 1 0-.8 0M18.5 12m-.4 0a.4.4 0 1 0 .8 0a.4.4 0 1 0-.8 0', edit: 'M4 20l1-4L16 5l3 3L8 19z', folder: 'M3.5 6h6l2 2.500h9V19h-17z', link: 'M13 5h6v6M19 5l-9 9M11 6H5v13h13v-6',
  down: 'M12 4v11M7 11l5 5 5-5M5 20h14', trash: 'M5 7h14M9 7V4.500h6V7M7 7l1 13h8l1-13', tag: 'M4 4h8l8 8-8 8-8-8zM8 8m-.4 0a.4.4 0 1 0 .8 0a.4.4 0 1 0-.8 0', stop: 'M7 7h10v10H7z', check: 'M5 12.500l4.5 4.500L19 7', pad: 'M7.5 7h9a5 5 0 0 1 4.8 6.300l-.7 2.700a2.6 2.6 0 0 1-4.4 1.100L14.5 15h-5l-1.7 2.100a2.6 2.6 0 0 1-4.4-1.100l-.7-2.700A5 5 0 0 1 7.5 7zM8 9.800v3M6.5 11.300h3M15.5 10.500m-.4 0a.4.4 0 1 0 .8 0a.4.4 0 1 0-.8 0M17.3 12.300m-.4 0a.4.4 0 1 0 .8 0a.4.4 0 1 0-.8 0',
  wand: 'M5 19L15 9M17.5 3.500v4M15.5 5.500h4M19 12v3M17.5 13.500h3M8 4v3M6.5 5.500h3', star: 'M12 3.500l2.6 5.4 5.9.8-4.3 4.1 1.1 5.9-5.3-2.9-5.3 2.9 1.1-5.900L3.5 9.700l5.9-.800z', clock: 'M12 4a8 8 0 1 0 0 16 8 8 0 0 0 0-16zM12 8v4.500l3 1.5', store: 'M4 9l1.5-5h13L20 9M4 9v11h16V9M4 9h16M9 20v-6h6v6', chip: 'M7 7h10v10H7zM10 3v4M14 3v4M10 17v4M14 17v4M3 10h4M3 14h4M17 10h4M17 14h4',
};
const ic = n => n === 'play' ? '<svg class="i fl" viewBox="0 0 24 24"><path d="M8 5.200v13.600a1 1 0 0 0 1.500.800l10.600-6.800a1 1 0 0 0 0-1.600L9.500 4.400A1 1 0 0 0 8 5.200z"/></svg>'
  : n === 'heartf' || n === 'starf' ? `<svg class="i fl" viewBox="0 0 24 24"><path d="${P[n.slice(0, -1)]}"/></svg>` : `<svg class="i" viewBox="0 0 24 24"><path d="${P[n]}"/></svg>`;

const nf = new Intl.NumberFormat(LOC, { maximumFractionDigits: 1 });
const dur = s => !s ? '0 min' : s < 60 ? '< 1 min' : s < 3600 ? Math.round(s / 60) + ' min' : nf.format(s / 3600) + ' h';
const size = b => !b ? '' : b > 1e9 ? nf.format(b / 2 ** 30) + ' GB' : nf.format(b / 2 ** 20) + ' MB';
const rtf = new Intl.RelativeTimeFormat(LOC, { numeric: 'auto' });
function ago(t) {
  if (!t) return tx('Never');
  const day = d => new Date(d.getFullYear(), d.getMonth(), d.getDate());
  const n = Math.round((day(new Date(t * 1000)) - day(new Date())) / 864e5);
  const s = n > -7 ? rtf.format(n, 'day') : n > -31 ? rtf.format(Math.round(n / 7), 'week') : n > -365 ? rtf.format(Math.round(n / 30.4), 'month') : rtf.format(Math.round(n / 365), 'year');
  return s[0].toUpperCase() + s.slice(1);
}
const dateES = s => /^\d{4}-\d\d-\d\d$/.test(s) ? new Date(s + 'T12:00').toLocaleDateString(LOC, { day: 'numeric', month: 'long', year: 'numeric' }) : s;
const fold = s => (s || '').normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLowerCase();
const cmp = new Intl.Collator(LOC, { numeric: true, sensitivity: 'base' }).compare;
const debounce = (f, ms) => { let t; return (...a) => { clearTimeout(t); t = setTimeout(() => f(...a), ms); }; };

const STATUS = { none: tx('No status'), backlog: tx('Backlog'), playing: tx('Playing'), beaten: tx('Finished'), completed: tx('100% completed'), paused: tx('On hold'), dropped: tx('Dropped') };
const SORTS = { lastPlayed: tx('Recently played'), name: tx('Name'), playtimeSec: tx('Play time'), added: tx('Recently added'), releaseDate: tx('Release date'), criticScore: tx('Critic score'), userScore: tx('Your rating'), sizeBytes: tx('Size') };
const GROUPS = { none: tx('No grouping'), source: tx('Store'), status: tx('Status'), category: tx('Category'), genre: tx('Genre'), platform: tx('Platform'), year: tx('Release year'), letter: tx('First letter') };

/* ---------- estado ---------- */
let S = null;
const ui = { route: 'library', gameId: null, q: '', sel: new Set(), scroll: 0, scanning: false, meta: null, f: null };
const noFilter = () => ({ source: null, cat: null, fav: false, hidden: false, install: 'all', status: null, genre: null, platform: null });
ui.f = noFilter();
// Índice por identificador: con miles de juegos, buscarlos uno a uno se nota
const at = { list: null, n: 0, map: new Map() };
function indexOf(id) {
  if (at.list !== S.games || at.n !== S.games.length) { at.list = S.games; at.n = S.games.length; at.map = new Map(S.games.map((g, i) => [g.id, i])); }
  return at.map.get(id) ?? -1;
}
const game = id => S.games[indexOf(id)];
const running = id => S.running.find(r => r.gameId === id);
const srcName = id => S.sources.find(s => s.id === id)?.name ?? { manual: tx('Added manually'), emulator: tx('Emulated') }[id] ?? id;

const events = {
  running(d) { const ids = new Set([...S.running, ...d].map(r => r.gameId)); S.running = d; dock(); big.on && big.render(); ui.route === 'game' && actions(); ids.forEach(refreshCard); },
  game(g) {
    if (setup.on) return setup.news(() => { const i = S.games.findIndex(x => x.id === g.id); i < 0 ? S.games.push(g) : S.games[i] = g; });
    const i = indexOf(g.id);
    if (i < 0) { S.games.push(g); renderSoon(); return; }
    const liked = g.favorite && !S.games[i].favorite;
    S.games[i] = g; sideSoon(); refreshCard(g.id);
    if (ui.route === 'game' && ui.gameId === g.id) keepScroll(render);
    if (liked) $$(`[data-a=fav] svg, #view .card[data-id="${g.id}"] .badge i`).forEach(motion.pop);
    if (ui.route === 'library') { const f = featured(); if (f?.id === g.id) feature(); ambient(f); }
    big.on && big.render();
  },
  games(d) { if (setup.on) return setup.news(() => { S.games = d; }); S.games = d; for (const id of ui.sel) if (!game(id)) ui.sel.delete(id); if (ui.route === 'game' && !game(ui.gameId)) ui.route = 'library'; side(); keepScroll(render); big.on && big.render(); },
  sessions(d) { S.sessions = d; if (ui.route === 'stats') render(); },
  scan(d) { ui.scanning = d.active; if (setup.on) { setup.news(() => {}); return void d.errors?.forEach(e => toast(tx('Couldn’t read {0}', e))); } side(); if (!d.active) { if (d.added) toast(d.added === 1 ? tx('1 game added') : tx('{0} games added', d.added)); d.errors?.forEach(e => toast(tx('Couldn’t read {0}', e))); } if (!S.games.length) render(); },
  recomp(d) { ui.recomp = d.step ? d : null; recompPanel(); recompRows(); },
  news(d) { S.news = d; side(); if (ui.route === 'settings') keepScroll(render); },
  selfUpdate(d) { selfProgress(d); },
  meta(d) { ui.meta = d.left ? d : null; metaLine(); },
};
const keepScroll = f => { const v = $('#view'), y = v.scrollTop; f(); v.scrollTop = y; lots.paint(); };
const sideSoon = debounce(() => side(), 60); // al cambiar muchos juegos a la vez se redibuja una sola vez

/* Al redibujar una parte de la página, el foco del teclado sigue en el mismo control */
function keyOf(a) {
  const k = ['id', 'name', 'role', 'type'].filter(n => a.getAttribute?.(n)).map(n => `[${n}="${CSS.escape(a.getAttribute(n))}"]`).join('');
  const d = [...a.attributes].filter(x => x.name.startsWith('data-') && !/^data-(tip|glass|since)/.test(x.name)).map(x => `[${x.name}="${CSS.escape(x.value)}"]`).join('');
  return k + d && a.localName + k + d;
}
function keepFocus(root, f) {
  const a = document.activeElement, key = a && a !== root && root.contains(a) ? keyOf(a) : '';
  const r = f();
  if (key && !a.isConnected) $(key, root)?.focus({ preventScroll: true });
  return r;
}
const renderSoon = debounce(() => { side(); keepScroll(render); }, 80);

/* ---------- apariencia ---------- */
function applyLook() {
  const s = S.settings, r = document.documentElement;
  r.dataset.theme = s.theme; r.style.setProperty('--card', s.cardSize + 'px'); r.style.setProperty('--accent', s.accent);
  const [R, G, B] = [1, 3, 5].map(i => { const c = parseInt(s.accent.substr(i, 2), 16) / 255; return c <= .04 ? c / 12.92 : ((c + .055) / 1.055) ** 2.4; });
  r.style.setProperty('--on-accent', .2126 * R + .7152 * G + .0722 * B > .2 ? '#15121f' : '#fff');
  Glass.set(s.blur, s.refraction);
}
function setting(patch) { Object.assign(S.settings, patch); call('saveSettings', patch).catch(e => toast(e.message)); applyLook(); }
let amb = 0, ambSrc;
function ambient(g) {
  const p = S.settings.ambientArt && g ? g.hero || g.cover : null;
  if (p === ambSrc) return; ambSrc = p;
  const l = $$('#ambient i'); l[amb].classList.remove('on'); amb ^= 1;
  if (p) { l[amb].style.backgroundImage = `url("${media(p)}")`; l[amb].classList.add('on'); }
}

/* ---------- consulta ---------- */
function visible() {
  const f = ui.f, q = fold(ui.q.trim()), s = S.settings.sort;
  const list = S.games.filter(g =>
    (f.hidden ? g.hidden : !g.hidden) && (!f.fav || g.favorite) && (!f.source || g.source === f.source) && (!f.cat || g.categories.includes(f.cat)) &&
    (f.install === 'all' || g.installed === (f.install === 'yes')) && (!f.status || g.status === f.status) && (!f.genre || g.genres.includes(f.genre)) && (!f.platform || g.platform === f.platform) &&
    (!q || fold([g.name, g.recomp || '', ...g.developers, ...g.genres, ...g.categories].join(' ')).includes(q)));
  const by = { name: () => 0, releaseDate: (a, b) => (b.releaseDate || '').localeCompare(a.releaseDate || '') }[s] ?? ((a, b) => (b[s] || 0) - (a[s] || 0));
  return list.sort((a, b) => by(a, b) || cmp(a.name, b.name));
}
const groupsOf = g => ({
  source: () => [srcName(g.source)], status: () => [STATUS[g.status] ?? STATUS.none], category: () => g.categories.length ? g.categories : [tx('No category')], genre: () => g.genres.length ? g.genres : [tx('No genre')],
  platform: () => [g.platform || 'PC'], year: () => [(g.releaseDate || '').slice(0, 4) || tx('No date')], letter: () => { const c = fold(g.name)[0]?.toUpperCase(); return [/[A-Z]/.test(c) ? c : '#']; },
}[S.settings.group] ?? (() => ['']))();
/* Una carátula o una captura pequeña, ampliada a todo el ancho, solo queda bien desenfocada */
const softArt = g => (g.hero ? g.hero === g.autoHero : !g.steamAppId && ['recomp', 'emulator'].includes(g.source)) ? 'soft' : '';
const featured = () => S.games.reduce((m, g) => g.installed && !g.hidden && (g.hero || g.cover) && (!m || g.lastPlayed > m.lastPlayed) ? g : m, undefined);
const activeFilters = () => { const f = ui.f; return (f.install !== 'all') + !!f.status + !!f.genre + !!f.platform; };
const plain = () => !ui.q && JSON.stringify(ui.f) === JSON.stringify(noFilter());

/* ---------- barra lateral ---------- */
const side = () => keepFocus($('#side'), drawSide);
function drawSide() {
  const all = S.games.filter(g => !g.hidden), f = ui.f, lib = ui.route === 'library';
  const n = (id, icon, label, on, count) => `<button class="nav ${on ? 'on' : ''}" data-nav="${esc(id)}" ${on ? 'aria-current="page"' : ''}>${ic(icon)}<span>${esc(label)}</span>${count ? `<b>${count}</b>` : ''}</button>`;
  const cnt = k => { const m = new Map(); all.forEach(g => [].concat(k(g)).forEach(v => m.set(v, (m.get(v) || 0) + 1))); return [...m]; };
  const cats = cnt(g => g.categories).sort((a, b) => cmp(a[0], b[0])), hid = S.games.length - all.length;
  $('#side').setAttribute('aria-label', tx('Library'));
  const el = $('#side'), y = $('.scroll', el)?.scrollTop ?? 0, was = $('.nav.on', el), wasId = was?.dataset.nav, from = was?.getBoundingClientRect();
  el.innerHTML = `<div class="brand"><img src="icon.png" alt="">Vitrina</div><div class="scroll">
    ${n('all', 'grid', tx('All games'), lib && !f.source && !f.cat && !f.fav && !f.hidden && f.install === 'all', all.length)}
    ${n('installed', 'disk', tx('Installed'), lib && f.install === 'yes' && !f.source && !f.cat, all.filter(g => g.installed).length)}
    ${n('fav', 'heart', tx('Favorites'), lib && f.fav, all.filter(g => g.favorite).length)}
    ${hid ? n('hidden', 'hide', tx('Hidden'), lib && f.hidden, hid) : ''}
    ${all.length ? '<h3>' + tx('Stores') + '</h3>' + cnt(g => g.source).sort((a, b) => b[1] - a[1]).map(([s, c]) => n('src:' + s, s === 'emulator' ? 'chip' : s === 'manual' ? 'folder' : 'store', srcName(s), lib && f.source === s, c)).join('') : ''}
    ${cats.length ? '<h3>' + tx('Categories') + '</h3>' + cats.map(([c, k]) => n('cat:' + c, 'tag', c, lib && f.cat === c, k)).join('') : ''}
    </div><div class="foot"><div id="metaline" class="nav" style="font-size:12.5px;pointer-events:none"></div>
    ${S.news ? n('news', 'down', tx('Version {0} available', S.news.version)) : ''}
    <button class="nav" data-nav="scan" ${ui.scanning ? 'disabled' : ''}>${ic('sync')}<span>${ui.scanning ? tx('Looking for games…') : tx('Refresh library')}</span></button>
    ${n('stats', 'chart', tx('Statistics'), ui.route === 'stats')}${n('settings', 'gear', tx('Settings'), ui.route === 'settings')}</div>`;
  $('.scroll', el).scrollTop = y; metaLine();
  const cur = $('.nav.on', el); if (cur && cur.dataset.nav !== wasId) motion.slide(from, cur);
}
function metaLine() { const m = $('#metaline'); if (m) { m.hidden = !ui.meta; if (ui.meta) m.innerHTML = `<i class="pulse"></i><span>${tx('Completing game details: {0}', ui.meta.left)}</span>`; } }
$('#side').addEventListener('click', e => {
  const n = e.target.closest('[data-nav]')?.dataset.nav; if (!n) return;
  if (n === 'news') return void updateSelf();
  if (n === 'scan') return void act('scan');
  if (n === 'stats' || n === 'settings') return go(n);
  const f = noFilter();
  if (n === 'installed') f.install = 'yes'; if (n === 'fav') f.fav = true; if (n === 'hidden') f.hidden = true;
  if (n.startsWith('src:')) f.source = n.slice(4); if (n.startsWith('cat:')) f.cat = n.slice(4);
  ui.f = f; ui.sel.clear(); go('library');
});

/* ---------- barra superior ---------- */
const top_ = () => keepFocus($('#top'), drawTop);
function drawTop() {
  const lib = ui.route === 'library', t = $('#top'), s = S.settings, nf_ = activeFilters();
  t.innerHTML = `${lib ? `<label class="pill glass search" data-glass="23">${ic('search')}<input id="q" type="text" placeholder="${tx('Search games')}" aria-label="${tx('Search games')}" value="${esc(ui.q)}" spellcheck="false"></label>
    <div class="pill glass" data-glass="23"><button class="lb" data-top="sort" aria-haspopup="menu" aria-label="${tx('Sort and group')}">${ic('sort')}<span>${SORTS[s.sort]}</span></button>
    <button class="ib" data-top="filter" data-tip="${tx('Filters')}" aria-label="${tx('Filters')}">${ic('filter')}${nf_ ? `<em>${nf_}</em>` : ''}</button>
    <button class="ib" data-top="view" data-tip="${s.view === 'grid' ? tx('Show as list') : tx('Show as covers')}" aria-label="${tx('Change view')}">${ic(s.view === 'grid' ? 'list' : 'grid')}</button>
    <button class="ib" data-top="random" data-tip="${tx('Pick a random game')}" aria-label="${tx('Pick a random game')}">${ic('dice')}</button></div>`
    : `<div class="pill glass" data-glass="23"><button class="lb" data-top="back">${ic('back')}${tx('Library')}</button></div>`}
    <div class="gap"></div>
    <div class="pill glass" data-glass="23"><button class="ib" data-top="add" data-tip="${tx('Add games')}" aria-label="${tx('Add games')}">${ic('plus')}</button><button class="ib" data-top="big" data-tip="${tx('Full screen (F11)')}" aria-label="${tx('Full screen')}">${ic('tv')}</button></div>
    <div class="pill glass" data-glass="23"><button class="ib" data-top="minimize" aria-label="${tx('Minimize')}">${ic('min')}</button><button class="ib" data-top="maximize" aria-label="${tx('Maximize')}">${ic('max')}</button><button class="ib x" data-top="close" aria-label="${tx('Close')}">${ic('x')}</button></div>`;
}
$('#top').addEventListener('click', e => {
  const b = e.target.closest('[data-top]'); if (!b) return;
  const k = b.dataset.top;
  if (k === 'back') return go('library', true);
  if (k === 'view') { setting({ view: S.settings.view === 'grid' ? 'list' : 'grid' }); top_(); return render(); }
  if (k === 'big') return big.open();
  if (k === 'random') { const l = visible().filter(g => g.installed); return l.length ? openGame(l[Math.floor(Math.random() * l.length)].id) : toast(tx('There are no installed games in this view')); }
  if (k === 'sort') return menu(b, [{ h: tx('Sort by') }, ...Object.entries(SORTS).map(([v, t]) => ({ t, on: S.settings.sort === v, f() { setting({ sort: v }); top_(); render(); } })),
    { h: tx('Group by') }, ...Object.entries(GROUPS).map(([v, t]) => ({ t, on: S.settings.group === v, f() { setting({ group: v }); render(); } }))]);
  if (k === 'filter') return filterMenu(b);
  if (k === 'add') return menu(b, [{ t: tx('Add a game'), i: 'plus', f: addGame }, { t: tx('Add a recomp'), i: 'down', f: addRecomp }, { t: tx('Search a folder'), i: 'folder', f: folderDialog }, { t: tx('Set up emulators'), i: 'chip', f: () => go('settings').then(() => $('#emus').scrollIntoView()) }, { t: tx('Refresh library'), i: 'sync', f: () => act('scan') }]);
  call(k);
});
$('#top').addEventListener('input', debounce(e => { if (e.target.id !== 'q') return; ui.q = e.target.value; render(); }, 90));
$('#topedge').addEventListener('mousedown', () => call('resizeTop'));

function filterMenu(anchor) {
  const vis = S.games.filter(g => !g.hidden), uniq = f => [...new Set(vis.flatMap(f))].filter(Boolean).sort(cmp);
  const draw = () => {
    const f = ui.f, c = (k, v, t) => `<button class="chip ${f[k] === v ? 'on' : ''}" aria-pressed="${f[k] === v}" data-k="${k}" data-v="${esc(v)}">${esc(t)}</button>`;
    const pl = uniq(g => g.platform);
    return `<h3>${tx('Installation')}</h3><div class="chips">${c('install', 'yes', tx('Installed'))}${c('install', 'no', tx('Not installed'))}</div>
      <h3>${tx('Status')}</h3><div class="chips">${Object.entries(STATUS).map(([v, t]) => c('status', v, t)).join('')}</div>
      ${pl.length > 1 ? `<h3>${tx('Platform')}</h3><div class="chips">${pl.map(p => c('platform', p, p)).join('')}</div>` : ''}
      <h3>${tx('Genre')}</h3><div class="chips">${uniq(g => g.genres).map(x => c('genre', x, x)).join('') || '<small>' + tx('They’ll appear as game details are completed.') + '</small>'}</div>
      ${activeFilters() ? '<hr><button class="mi" data-clear>' + ic('x') + '<span>' + tx('Clear filters') + '</span></button>' : ''}`;
  };
  const p = popover(anchor, draw(), tx('Filters'));
  $('button', p)?.focus({ focusVisible: false });
  p.addEventListener('click', e => {
    const c = e.target.closest('[data-k]');
    if (c) { const k = c.dataset.k, off = k === 'install' ? 'all' : null; ui.f[k] = ui.f[k] === c.dataset.v ? off : c.dataset.v; }
    else if (e.target.closest('[data-clear]')) Object.assign(ui.f, { install: 'all', status: null, genre: null, platform: null });
    else return;
    keepFocus(p, () => { p.innerHTML = draw(); }); top_(); side(); render();
  });
}

/* ---------- navegación ---------- */
async function go(route, back) {
  if (ui.route === 'library' && route !== 'library') ui.scroll = $('#view').scrollTop;
  const moved = ui.route !== route, from = ui.route;
  ui.route = route; closePop(); side(); top_(); render(); dock();
  const v = $('#view'); v.scrollTop = route === 'library' && back ? ui.scroll : 0; lots.paint();
  // Si el control que tenía el foco ya no existe, se sigue desde la página nueva o desde el juego que se estaba viendo
  if (moved && [document.body, v].includes(document.activeElement)) (route === 'library' && from === 'game' && $(`.card[data-id="${ui.gameId}"],.card-row[data-id="${ui.gameId}"]`, v) || v).focus({ preventScroll: true });
}
function openGame(id) { motion.pick(id); ui.gameId = id; ui.sel.clear(); go('game'); }
function render() {
  const was = motion.before(), v = $('#view');
  v.classList.toggle('bleed', ui.route === 'game');
  v.setAttribute('aria-label', { game: game(ui.gameId)?.name, stats: tx('Statistics'), settings: tx('Settings') }[ui.route] ?? tx('Library'));
  lots.clear();
  keepFocus(v, { library, game: gamePage, stats: statsPage, settings: settingsPage }[ui.route]);
  queueMicrotask(() => motion.after(was)); // cuando ya se ha repuesto el desplazamiento
}

/* ---------- biblioteca ---------- */
const hasUpdate = g => g.installed && g.update && g.update !== g.updateSkipped;
const art = g => g.cover ? `<img class="c" loading="lazy" decoding="async" src="${media(g.cover)}" alt="">` : g.logo ? `<div class="blank dark"><img class="lg" loading="lazy" src="${media(g.logo)}" alt=""></div>` : `<div class="blank">${g.icon ? `<img src="${media(g.icon)}" alt="">` : ''}<span>${esc(g.name)}</span></div>`;
const picked = g => ui.sel.size ? `aria-pressed="${ui.sel.has(g.id)}"` : '';
function card(g) {
  const r = running(g.id), s = (r ? tx('Playing now') : g.playtimeSec ? dur(g.playtimeSec) : g.installed ? tx('Not played yet') : tx('Not installed')) + (hasUpdate(g) ? ' · ' + tx('New version') : '');
  return `<div class="card ${g.installed ? '' : 'off'} ${ui.sel.has(g.id) ? 'sel' : ''}" role="button" tabindex="0" data-id="${g.id}" ${picked(g)} aria-label="${esc(g.name)}, ${s}${g.favorite ? ', ' + tx('Favorite') : ''}">
    <div class="cover">${art(g)}<div class="badge">${g.favorite ? `<i>${ic('heartf')}</i>` : ''}</div>
    <button class="go ${r ? 'live' : ''}" tabindex="-1" data-go aria-label="${r ? tx('Running') : g.installed ? tx('Play {0}', esc(g.name)) : tx('Install {0}', esc(g.name))}">${r ? '<i class="pulse"></i>' : ic(g.installed ? 'play' : 'down')}</button></div>
    <div class="t">${esc(g.name)}</div><div class="s">${s}</div></div>`;
}
const rowH = () => { const h = (k, t, c = '') => `<button class="${c}" data-sort="${k}">${t}${S.settings.sort === k ? ' ↓' : ''}</button>`; return `<div class="row h"><span></span>${h('name', tx('Name'))}<span>${tx('Store')}</span><span>${tx('Status')}</span>${h('playtimeSec', tx('Time'), 'num')}${h('lastPlayed', tx('Last played'))}${h('sizeBytes', tx('Size'), 'num')}</div>`; };
const row = g => `<div class="row card-row ${ui.sel.has(g.id) ? 'sel' : ''}" role="button" tabindex="0" data-id="${g.id}" ${picked(g)}>${g.cover || g.icon ? `<img class="th" loading="lazy" src="${media(g.cover || g.icon)}" alt="">` : '<i class="th"></i>'}
  <b>${esc(g.name)}</b><span>${esc(srcName(g.source))}</span><span>${g.status === 'none' ? (g.installed ? tx('Installed~one') : tx('Not installed')) : STATUS[g.status]}</span><span class="num">${dur(g.playtimeSec)}</span><span>${ago(g.lastPlayed)}</span><span class="num">${size(g.sizeBytes)}</span></div>`;
function refreshCard(id) { const g = game(id); if (g) $$(`#view [data-id="${id}"].card, #view [data-id="${id}"].card-row`).forEach(c => { const had = c === document.activeElement; const t = document.createElement('template'); t.innerHTML = c.classList.contains('card') ? card(g) : row(g); const n = t.content.firstElementChild; c.replaceWith(n); had && n.focus({ preventScroll: true }); }); }

function feature() {
  const el = $('#feature'), g = featured(); if (!el || !g) return;
  const r = running(g.id);
  el.innerHTML = `<div class="feature" data-id="${g.id}">${g.hero || g.cover ? `<img class="bg ${softArt(g)}" decoding="async" src="${media(g.hero || g.cover)}" alt="">` : ''}${g.logo ? `<img class="logo" src="${media(g.logo)}" alt="${esc(g.name)}">` : `<h1>${esc(g.name)}</h1>`}
    <div class="bar glass" data-glass="30" data-blur="5"><button class="btn pri" data-go>${r ? tx('Running') : ic('play') + (g.lastPlayed ? tx('Keep playing') : tx('Play'))}</button><small>${g.lastPlayed ? tx('{0}, {1} in total', ago(g.lastPlayed), dur(g.playtimeSec)) : tx('You haven’t played it yet')}</small></div></div>`;
}
function library() {
  const list = visible(), v = $('#view'), y = v.scrollTop, f = ui.f, s = S.settings, showF = plain() && featured();
  ambient(featured());
  if (!S.games.length) {
    v.innerHTML = `<div class="empty"><img src="logo.png" alt=""><h2>${ui.scanning ? tx('Looking for your games…') : tx('Your Vitrina is empty')}</h2><p>${ui.scanning ? tx('Checking Steam, Epic, GOG, Xbox and the other stores on this PC.') : tx('Vitrina brings together the games from all your stores. You can also drop an executable or a shortcut here.')}</p>
      ${ui.scanning ? '' : `<div><button class="btn pri" data-do="scan">${ic('sync')}${tx('Find games')}</button><button class="btn" data-do="add">${ic('plus')}${tx('Add manually')}</button></div>`}</div>`; return;
  }
  const title = ui.q ? tx('Results') : f.hidden ? tx('Hidden') : f.fav ? tx('Favorites') : f.cat || (f.source ? srcName(f.source) : f.install === 'yes' ? tx('Installed') : tx('All games'));
  const wrap = l => s.view === 'grid' ? lots.add(l, 'grid') : `<div class="list">${rowH()}${lots.add(l, 'list')}</div>`;
  let body;
  if (!list.length) body = `<div class="empty"><h2>${tx('No games here')}</h2><p>${ui.q ? tx('Nothing matches “{0}”.', esc(ui.q)) : f.fav ? tx('Mark a game as a favorite and it will show up in this list.') : tx('No games match these filters.')}</p>${plain() ? '' : '<div><button class="btn" data-do="reset">' + tx('Show all games') + '</button></div>'}</div>`;
  else if (s.group === 'none') body = wrap(list);
  else {
    const m = new Map(); list.forEach(g => groupsOf(g).forEach(k => m.has(k) ? m.get(k).push(g) : m.set(k, [g])));
    body = [...m].sort((a, b) => s.group === 'year' ? cmp(b[0], a[0]) : cmp(a[0], b[0])).map(([k, l]) => `<h3 class="group">${esc(k)}<span>${l.length}</span></h3>${wrap(l)}`).join('');
  }
  v.innerHTML = `${showF ? '<div id="feature"></div>' : ''}<div class="head"><h2>${esc(title)}</h2><span>${list.length}</span></div>${body}`;
  if (showF) feature();
  lots.start(y);
}

const play = async g => { if (running(g.id)) return; if (pending_(g)) return review(g); if (!g.installed) return g.source === 'recomp' ? addRecomp() : act('install', { id: g.id }); if (await act('launch', { id: g.id })) toast(tx('Opening {0}', g.name)); };
/* Lo que llega en una copia restaurada no se ejecuta hasta que el usuario ve qué es y lo permite. */
const emuOf = g => S.emulators.find(e => e.id === g.emulatorId);
const pending_ = g => g.needsReview || emuOf(g)?.needsReview;
// Hace visibles los caracteres que podrían disfrazar un comando
const plainCode = s => esc(s).replace(/[\p{Cc}\p{Cf}\u2028\u2029]/gu, c => `⟨${c.codePointAt(0).toString(16)}⟩`);
function review(g) {
  const e = emuOf(g), uri = !e && g.launchUri?.trim();
  const l = (t, v) => v ? `<div><dt>${t}</dt><dd class="code">${plainCode(v)}</dd></div>` : '';
  return dialog({
    title: tx('Review {0}', g.name), w: 640, okText: tx('Allow and play'), danger: 1, ok: async () => {
      const r = await act('approve', { id: g.id }); if (!r) return false;
      S.emulators = r; g.needsReview = false; play(game(g.id));
    },
    body: `<p style="margin-bottom:18px">${tx('This game comes from a restored backup. Only allow it if you recognize what it will open on your PC.')}</p><dl>
      ${l(tx('Before playing'), g.preCommand)}${e ? l(tx('Emulator'), e.exe) + l(tx('Arguments'), e.args) + l(tx('Game file'), g.romPath) : uri ? l(tx('Link'), uri) : l(tx('Program'), g.exe || tx('No executable')) + l(tx('Arguments'), g.args) + l(tx('Working folder'), g.workDir)}
      ${!e && !uri && g.runAsAdmin ? l(tx('Permissions'), tx('Runs as administrator')) : ''}${l(tx('After playing'), g.postCommand)}</dl>`,
  });
}
function toggleSel(id) { ui.sel.has(id) ? ui.sel.delete(id) : ui.sel.add(id); refreshCard(id); dock(); }

$('#view').addEventListener('click', e => {
  const d = e.target.closest('[data-do]')?.dataset.do;
  if (d === 'scan') return void act('scan'); if (d === 'add') return addGame();
  if (d === 'reset') { ui.f = noFilter(); ui.q = ''; return void go('library'); }
  const so = e.target.closest('[data-sort]'); if (so) { setting({ sort: so.dataset.sort }); top_(); return render(); }
  if (ui.route !== 'library') return;
  const c = e.target.closest('[data-id]'); if (!c) { if (ui.sel.size) { const s = [...ui.sel]; ui.sel.clear(); s.forEach(refreshCard); dock(); } return; }
  const g = game(c.dataset.id);
  if (e.target.closest('[data-go]')) return void play(g);
  if (e.ctrlKey || ui.sel.size) return toggleSel(g.id);
  openGame(g.id);
});
$('#view').addEventListener('contextmenu', e => { const c = e.target.closest('.card,.card-row,.feature'); if (c) { e.preventDefault(); gameMenu(e, game(c.dataset.id)); } });

function gameMenu(at, g) {
  menu(at, [
    running(g.id) ? { t: tx('Close game'), i: 'stop', f: () => stopGame(g) } : { t: g.installed ? tx('Play') : tx('Install'), i: g.installed ? 'play' : 'down', f: () => play(g) },
    ui.route !== 'game' && { t: tx('View details'), i: 'eye', f: () => openGame(g.id) }, { hr: 1 },
    { t: g.favorite ? tx('Remove from favorites') : tx('Add to favorites'), i: g.favorite ? 'heartf' : 'heart', f: () => patch(g, { favorite: !g.favorite }) },
    { t: tx('Change status'), i: 'check', f: () => menu(at, Object.entries(STATUS).map(([v, t]) => ({ t, on: g.status === v, f: () => patch(g, { status: v }) }))) },
    { t: tx('Categories'), i: 'tag', f: () => catDialog([g]) }, { t: tx('Edit'), i: 'edit', f: () => editGame(g) }, { hr: 1 },
    g.installed && { t: tx('Open folder'), i: 'folder', f: () => act('openFolder', { id: g.id }) },
    g.recomp && { t: tx('Open save copies'), i: 'folder', f: () => act('recompSaves', { id: g.id }) },
    { t: tx('Create shortcut'), i: 'link', f: async () => await act('shortcut', { id: g.id }) && toast(tx('Shortcut created on the desktop')) },
    ui.route === 'library' && { t: tx('Select'), i: 'check', f: () => toggleSel(g.id) },
    { t: g.hidden ? tx('Unhide') : tx('Hide'), i: 'hide', f: () => patch(g, { hidden: !g.hidden }).then(render) },
    g.installed && !['manual', 'emulator', 'recomp'].includes(g.source) && { t: tx('Uninstall'), i: 'trash', f: () => act('uninstall', { id: g.id }) },
    { t: tx('Remove from Vitrina'), i: 'x', danger: 1, f: () => removeGames([g]) },
  ]);
}
const patch = (g, p) => act('update', { id: g.id, patch: p });
const stopGame = g => confirmBox(tx('Close {0}?', g.name), tx('You’ll lose anything you haven’t saved in the game.'), tx('Close game'), () => act('stop', { id: g.id }));
const removeGames = l => confirmBox(l.length === 1 ? tx('Remove {0}?', l[0].name) : tx('Remove {0} games?', l.length), tx('Its details, notes and recorded sessions will be deleted from Vitrina. The game won’t be uninstalled.'), tx('Remove'), async () => { if (await act('remove', { ids: l.map(g => g.id) })) { ui.sel.clear(); dock(); if (ui.route === 'game') go('library', true); } });

/* ---------- dock: juego en marcha y selección ---------- */
function dock() {
  const n = ui.sel.size, el = $('#dock');
  el.innerHTML = S.running.map(r => { const g = game(r.gameId); return g ? `<div class="pill glass" data-glass="27" data-id="${g.id}"><i class="pulse"></i><button class="lb" data-d="open"><b>${esc(g.name)}</b><span data-since="${r.state === 'running' ? r.since : ''}">${r.state === 'running' ? '' : tx('Opening…')}</span></button><button class="btn sm" data-d="stop">${r.state === 'running' ? tx('Close game') : tx('Cancel')}</button></div>` : ''; }).join('')
    + (n ? `<div class="pill glass" data-glass="27"><b>${n === 1 ? tx('1 selected') : tx('{0} selected', n)}</b><button class="ib" data-d="fav" data-tip="${tx('Add to favorites')}" aria-label="${tx('Add to favorites')}">${ic('heart')}</button><button class="ib" data-d="status" data-tip="${tx('Change status')}" aria-label="${tx('Change status')}">${ic('check')}</button><button class="ib" data-d="cat" data-tip="${tx('Categories')}" aria-label="${tx('Categories')}">${ic('tag')}</button><button class="ib" data-d="hide" data-tip="${ui.f.hidden ? tx('Unhide') : tx('Hide')}" aria-label="${tx('Hide')}">${ic('hide')}</button><button class="ib" data-d="remove" data-tip="${tx('Remove from Vitrina')}" aria-label="${tx('Remove')}">${ic('trash')}</button><button class="btn sm" data-d="clear">${tx('Done')}</button></div>` : '');
  tick();
}
const tick = () => $$('[data-since]').forEach(e => { if (e.dataset.since) e.textContent = dur(Date.now() / 1000 - e.dataset.since); });
setInterval(tick, 15000);
$('#dock').addEventListener('click', async e => {
  const b = e.target.closest('[data-d]'); if (!b) return;
  const k = b.dataset.d, id = b.closest('[data-id]')?.dataset.id, ids = [...ui.sel];
  if (k === 'open') return openGame(id);
  if (k === 'stop') return running(id)?.state === 'running' ? stopGame(game(id)) : void act('stop', { id });
  if (k === 'clear') { ui.sel.clear(); ids.forEach(refreshCard); return dock(); }
  if (k === 'fav') await act('bulk', { ids, patch: { favorite: true } });
  if (k === 'hide') { await act('bulk', { ids, patch: { hidden: !ui.f.hidden } }); ui.sel.clear(); dock(); render(); }
  if (k === 'status') menu(b, Object.entries(STATUS).map(([v, t]) => ({ t, f: () => act('bulk', { ids, patch: { status: v } }) })));
  if (k === 'cat') catDialog(ids.map(game));
  if (k === 'remove') removeGames(ids.map(game));
});

/* ---------- menús, diálogos, avisos ---------- */
function closePop() { const o = $('#pop').lastChild, had = o?.contains(document.activeElement); dropPop(); if (had) (o._last.isConnected ? o._last : o._key && $(o._key))?.focus({ preventScroll: true }); }
function dropPop() { for (const p of [...$('#pop').children]) motion.leave(p, null, [{ opacity: 1, transform: 'none' }, { opacity: 0, transform: 'scale(.96)' }], 110); }
function popover(at, html, label) {
  closePop(); const last = document.activeElement;
  const p = document.createElement('div'); p.className = 'menu glass'; p.dataset.glass = 22; p.dataset.blur = 26; p.setAttribute('role', label ? 'dialog' : 'menu'); label && p.setAttribute('aria-label', label); p.innerHTML = html;
  p._last = last; p._key = last === document.body ? '' : keyOf(last);
  p.addEventListener('keydown', e => { if (e.key !== 'Tab') return; e.preventDefault(); const l = $$('button', p), i = l.indexOf(document.activeElement); l[(i + (e.shiftKey ? -1 : 1) + l.length) % l.length]?.focus(); });
  $('#pop').append(p);
  const r = at instanceof Element ? at.getBoundingClientRect() : { left: at.clientX, bottom: at.clientY - 8, right: at.clientX, top: at.clientY };
  p.style.left = Math.max(10, Math.min(r.left, innerWidth - p.offsetWidth - 10)) + 'px';
  p.style.top = Math.max(10, Math.min(r.bottom + 8, innerHeight - p.offsetHeight - 10)) + 'px';
  return p;
}
function menu(at, items) {
  items = items.filter(Boolean);
  const p = popover(at, items.map((m, i) => m.hr ? '<hr>' : m.h ? `<h3>${m.h}</h3>` : `<button class="mi ${m.danger ? 'danger' : ''}" role="${m.on != null ? 'menuitemradio' : 'menuitem'}" ${m.on != null ? `aria-checked="${!!m.on}"` : ''} data-i="${i}">${m.i ? ic(m.i) : ''}<span>${esc(m.t)}</span>${m.on ? ic('check') : ''}</button>`).join(''));
  p.addEventListener('click', e => { const b = e.target.closest('[data-i]'); if (b) { closePop(); items[b.dataset.i].f(); } });
  p.addEventListener('keydown', e => { const l = $$('.mi', p), i = l.indexOf(document.activeElement); if (e.key === 'ArrowDown') l[(i + 1) % l.length].focus(); else if (e.key === 'ArrowUp') l[(i - 1 + l.length) % l.length].focus(); else return; e.preventDefault(); });
  $('.mi', p)?.focus({ focusVisible: false });
}
addEventListener('pointerdown', e => { if (!e.target.closest('#pop')) closePop(); }, true);

function dialog({ title, body, ok, okText = tx('Save'), cancel = tx('Cancel'), w = 680, extra = '', danger, closed }) {
  closePop();
  const last = document.activeElement, m = $('#modal'), b = document.createElement('div');
  b.className = 'back';
  b.innerHTML = `<form class="dlg glass" data-glass="32" data-blur="26" style="--w:${w}px" role="dialog" aria-modal="true" aria-label="${esc(title)}"><header><h2>${esc(title)}</h2><button type="button" class="ib" data-x aria-label="${tx('Close')}">${ic('x')}</button></header><div class="body">${body}</div>${ok ? `<footer>${extra}<button type="button" class="btn" data-x>${cancel}</button><button class="btn ${danger ? 'danger' : 'pri'}">${okText}</button></footer>` : ''}</form>`;
  m.append(b);
  const close = () => { if (b._gone) return; b._gone = 1; motion.leave(b, form, [{ opacity: 1, transform: 'none' }, { opacity: 0, transform: 'translateY(10px) scale(.97)' }], 150); last?.isConnected && last.focus(); closed?.(); };
  b.addEventListener('mousedown', e => { if (e.target === b) b._d = 1; }); b.addEventListener('mouseup', e => { if (e.target === b && b._d) close(); b._d = 0; });
  b.addEventListener('click', e => { if (e.target.closest('[data-x]')) close(); });
  const form = $('form', b);
  form.addEventListener('submit', async e => { e.preventDefault(); if (!ok) return; const s = $('footer .btn:last-child', b); s.disabled = true; try { if (await ok(form) !== false) close(); } finally { s.disabled = false; } });
  form.addEventListener('keydown', e => { if (e.key !== 'Tab') return; const l = $$('button,input,select,textarea', form).filter(x => x.offsetParent && !x.disabled); if (e.shiftKey ? document.activeElement === l[0] : document.activeElement === l.at(-1)) { e.preventDefault(); l[e.shiftKey ? l.length - 1 : 0].focus(); } });
  b._close = close; ($('[autofocus]', b) ?? (danger ? $('footer .btn', b) : $('.body input,.body textarea', b)) ?? $('button', b)).focus();
  return { el: form, close };
}
const confirmBox = (title, text, okText, ok) => dialog({ title, body: `<p>${esc(text)}</p>`, okText, ok, w: 440, danger: 1 });
function toast(t) { const d = document.createElement('div'); d.className = 'toast glass'; d.dataset.glass = 22; d.textContent = t; const b = $('#toasts'); b.append(d); while (b.children.length > 4) b.firstChild.remove(); setTimeout(() => dropToast(d), 3500 + t.length * 45); }
function dropToast(d) {
  if (!d.isConnected) return;
  const rest = [...$('#toasts').children].filter(x => x !== d).map(x => [x, x.getBoundingClientRect().top]);
  motion.leave(d, null, [{ opacity: 1, transform: 'none' }, { opacity: 0, transform: 'translateX(40px)' }], 200);
  rest.forEach(([x, y]) => { const n = y - x.getBoundingClientRect().top; if (n) motion.run(x, [{ transform: `translateY(${n}px)` }, { transform: 'none' }], 380); });
}

let tipT;
addEventListener('pointerover', e => { const t = e.target.closest?.('[data-tip]'), el = $('#tip'); clearTimeout(tipT); if (!t) return el.classList.remove('on'); tipT = setTimeout(() => { if (!t.isConnected) return; el.textContent = t.dataset.tip; const r = t.getBoundingClientRect(); el.style.left = Math.max(8, Math.min(innerWidth - el.offsetWidth - 8, r.left + r.width / 2 - el.offsetWidth / 2)) + 'px'; el.style.top = (r.bottom + el.offsetHeight + 14 > innerHeight || t.dataset.tipUp != null ? r.top - el.offsetHeight - 8 : r.bottom + 8) + 'px'; el.classList.add('on'); }, t.dataset.tipUp != null ? 0 : 450); });
addEventListener('pointerdown', () => $('#tip').classList.remove('on'));

/* ---------- teclado y arrastrar ---------- */
addEventListener('keydown', e => {
  if (big.on) return;
  const typing = e.target.matches('input,textarea,select');
  if (e.key === 'F11') { e.preventDefault(); return big.open(); }
  if (e.key === 'Escape') {
    if ($('#pop').children.length) return closePop();
    if ($('#modal').lastChild) return $('#modal').lastChild._close();
    if (ui.sel.size) { const s = [...ui.sel]; ui.sel.clear(); s.forEach(refreshCard); return dock(); }
    if (e.target.id === 'q' && ui.q) { ui.q = e.target.value = ''; return render(); }
    if (ui.route !== 'library') return go('library', true);
    return;
  }
  if ($('#modal').lastChild) return;
  if (e.key === 'F5') { e.preventDefault(); return void act('scan'); }
  if (e.ctrlKey && e.key === 'f') { e.preventDefault(); if (ui.route !== 'library') go('library'); return $('#q').select(); }
  if (e.ctrlKey && e.key === ',') return go('settings');
  if (e.ctrlKey && e.key === 'n') { e.preventDefault(); return addGame(); }
  if (typing) return;
  if (e.ctrlKey && e.key === 'a' && ui.route === 'library') { e.preventDefault(); visible().forEach(g => ui.sel.add(g.id)); render(); return dock(); }
  const c = e.target.closest?.('.card,.card-row');
  if (c && !e.target.closest('[data-go]')) {
    if (e.key === 'Enter') return openGame(c.dataset.id);
    if (e.key === ' ') { e.preventDefault(); return toggleSel(c.dataset.id); }
  }
  const dir = { ArrowRight: [1, 0], ArrowLeft: [-1, 0], ArrowDown: [0, 1], ArrowUp: [0, -1] }[e.key];
  if (dir && ui.route === 'library' && !$('#pop').children.length) {
    lots.paint(); const l = $$('#view .card,#view .card-row'); if (!l.length) return; e.preventDefault();
    if (!c) return (l.find(x => x.getBoundingClientRect().top > 70) ?? l[0]).focus();
    let i = l.indexOf(c);
    if (dir[0]) i += dir[0];
    else { const r = c.getBoundingClientRect(); const o = l.map((x, k) => [k, x.getBoundingClientRect()]).filter(([, q]) => dir[1] > 0 ? q.top > r.top + 9 : q.top < r.top - 9).sort((a, b) => Math.abs(a[1].top - r.top) - Math.abs(b[1].top - r.top) || Math.abs(a[1].left - r.left) - Math.abs(b[1].left - r.left)); if (!o.length) return; i = o[0][0]; }
    l[i]?.focus(); lots.paint();
  }
});
addEventListener('dragover', e => e.preventDefault());
addEventListener('drop', async e => {
  e.preventDefault(); if (!e.dataTransfer.files.length) return;
  const l = await act('drop', {}, e.dataTransfer.files);
  if (!Array.isArray(l) || !l.length) return toast(tx('Drop an executable (.exe) or a shortcut'));
  if (l.length === 1) return addGame(l[0]);
  if (await act('add', { games: l })) toast(tx('{0} games added', l.length));
});
document.addEventListener('dragstart', e => e.preventDefault());
document.addEventListener('error', e => { if (e.target.matches?.('img.logo')) { const h = document.createElement('h1'); h.textContent = e.target.alt; e.target.replaceWith(h); } }, true);
