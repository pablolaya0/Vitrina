/* Vitrina - Copyright (C) 2026 pablolaya_
   SPDX-License-Identifier: GPL-3.0-only */
'use strict';
/* ---------- ficha del juego ---------- */
function actionsHtml(g) {
  const r = running(g.id);
  return `<button class="btn pri big" data-a="${r ? 'stop' : 'play'}">${r ? ic('stop') + (r.state === 'running' ? 'Cerrar juego' : 'Cancelar') : ic(g.installed ? 'play' : 'down') + (g.installed ? 'Jugar' : 'Instalar')}</button>
    <div class="st"><b>${dur(g.playtimeSec)}</b><small>Tiempo de juego</small></div><div class="st"><b>${ago(g.lastPlayed)}</b><small>Última vez</small></div>
    <button class="ib" data-a="fav" data-tip="${g.favorite ? 'Quitar de favoritos' : 'Añadir a favoritos'}" aria-label="Favorito" aria-pressed="${g.favorite}">${ic(g.favorite ? 'heartf' : 'heart')}</button>
    <button class="ib" data-a="edit" data-tip="Editar" aria-label="Editar">${ic('edit')}</button><button class="ib" data-a="more" data-tip="Más opciones" aria-label="Más opciones">${ic('more')}</button>`;
}
function actions() { const g = game(ui.gameId), a = $('.acts'); if (a && g) a.innerHTML = actionsHtml(g); }
function gamePage() {
  const g = game(ui.gameId), v = $('#view'); ambient(g);
  const open = $('#desc') && !$('#desc').classList.contains('cut') && v.dataset.g === g.id; v.dataset.g = g.id;
  const row = (t, x) => x ? `<div><dt>${t}</dt><dd>${x}</dd></div>` : '', lst = a => esc(a.join(', '));
  const ses = S.sessions.filter(s => s.gameId === g.id).sort((a, b) => b.start - a.start);
  v.innerHTML = `<div class="hero">${g.hero || g.cover ? `<img class="bg" decoding="async" src="${media(g.hero || g.cover)}" alt="">` : ''}<div class="in">${g.logo ? `<img class="logo" src="${media(g.logo)}" alt="${esc(g.name)}">` : `<h1>${esc(g.name)}</h1>`}<div class="bar acts glass" data-glass="34" data-blur="5">${actionsHtml(g)}</div></div></div>
  <div class="sheet"><div>
    ${g.screenshots.length ? `<section><h2>Capturas</h2><div class="shots">${g.screenshots.map((s, i) => `<button data-shot="${i}" aria-label="Ampliar captura ${i + 1}"><img loading="lazy" src="${esc(s)}" alt=""></button>`).join('')}</div></section>` : ''}
    <section><h2>Descripción</h2>${g.description ? `<div class="desc ${g.description.length > 650 && !open ? 'cut' : ''}" id="desc">${esc(g.description)}</div>${g.description.length > 650 && !open ? '<button class="btn sm" data-a="full" style="margin-top:12px">Leer todo</button>' : ''}` : `<p style="color:var(--dim);margin-bottom:12px">Este juego aún no tiene ficha.</p><button class="btn sm" data-a="meta">${ic('wand')}Buscar información</button>`}</section>
    <section><h2>Notas</h2><textarea id="notes" placeholder="Códigos, trucos, por dónde ibas…" aria-label="Notas">${esc(g.notes)}</textarea></section>
    ${ses.length ? `<section><h2>Partidas</h2><dl>${ses.slice(0, 8).map(s => `<div><dd>${dur(s.seconds)}</dd><dt>${new Date(s.start * 1000).toLocaleString('es', { weekday: 'long', day: 'numeric', month: 'long', hour: '2-digit', minute: '2-digit' })}</dt></div>`).join('')}</dl></section>` : ''}
  </div><aside><dl>
    <div><dt>Estado</dt><dd><select id="status" aria-label="Estado">${Object.entries(STATUS).map(([k, t]) => `<option value="${k}" ${g.status === k ? 'selected' : ''}>${t}</option>`).join('')}</select></dd></div>
    <div><dt>Tu nota</dt><dd class="stars">${[1, 2, 3, 4, 5].map(n => `<button data-star="${n}" class="${g.userScore >= n * 20 ? 'on' : ''}" aria-label="${n} de 5">${ic(g.userScore >= n * 20 ? 'starf' : 'star')}</button>`).join('')}</dd></div>
    ${row('Nota de la crítica', g.criticScore ? g.criticScore + ' de 100' : '')}${row('Tienda', esc(srcName(g.source)))}${row('Plataforma', esc(g.platform))}${row('Desarrollador', lst(g.developers))}${row('Editor', lst(g.publishers))}${row('Fecha de salida', g.releaseDate && esc(dateES(g.releaseDate)))}${row('Tamaño', size(g.sizeBytes))}
    ${row('Géneros', g.genres.length && `<div class="chips" style="margin-top:5px">${g.genres.map(x => `<button class="chip" data-genre="${esc(x)}">${esc(x)}</button>`).join('')}</div>`)}
    <div><dt>Categorías</dt><dd class="chips" style="margin-top:5px">${g.categories.map(x => `<span class="chip">${esc(x)}</span>`).join('')}<button class="chip" data-a="cat">${g.categories.length ? 'Cambiar' : 'Añadir'}</button></dd></div>
    ${row('Características', lst(g.features))}
    ${g.website || g.steamAppId ? `<div class="chips">${g.website ? '<button class="chip" data-a="web">Sitio web</button>' : ''}${g.steamAppId ? '<button class="chip" data-a="steam">Ver en Steam</button>' : ''}</div>` : ''}
  </dl></aside></div>`;
}
const saveNotes = debounce((id, notes) => { const g = game(id); if (g) { g.notes = notes; call('update', { id, patch: { notes } }); } }, 700);
$('#view').addEventListener('input', e => { if (e.target.id === 'notes') saveNotes(ui.gameId, e.target.value); });
$('#view').addEventListener('change', e => { if (e.target.id === 'status') patch(game(ui.gameId), { status: e.target.value }); });
$('#view').addEventListener('click', e => {
  if (ui.route !== 'game') return;
  const g = game(ui.gameId), a = e.target.closest('[data-a]')?.dataset.a, st = e.target.closest('[data-star]'), sh = e.target.closest('[data-shot]'), ge = e.target.closest('[data-genre]');
  if (st) return void patch(g, { userScore: g.userScore === st.dataset.star * 20 ? 0 : st.dataset.star * 20 });
  if (ge) { ui.f = { ...noFilter(), genre: ge.dataset.genre }; return void go('library'); }
  if (sh) return shots(g, +sh.dataset.shot);
  const btn = e.target.closest('[data-a]');
  ({
    play: () => play(g), stop: () => running(g.id)?.state === 'running' ? stopGame(g) : act('stop', { id: g.id }), fav: () => patch(g, { favorite: !g.favorite }), edit: () => editGame(g),
    more: () => gameMenu(btn, g), full: () => { $('#desc').classList.remove('cut'); btn.remove(); }, meta: () => metaDialog(g), cat: () => catDialog([g]),
    web: () => act('openWeb', { url: g.website }), steam: () => act('openWeb', { url: 'https://store.steampowered.com/app/' + g.steamAppId }),
  })[a]?.();
});
function shots(g, i) {
  const d = dialog({ title: g.name, w: 1200, body: '<button type="button" style="display:block;width:100%" aria-label="Siguiente captura"><img style="width:100%;border-radius:18px;display:block" alt=""></button>' });
  const show = n => { i = (n + g.screenshots.length) % g.screenshots.length; $('.body img', d.el).src = g.screenshots[i]; }; show(i);
  $('.body button', d.el).onclick = () => show(i + 1);
  d.el.addEventListener('keydown', e => { if (e.key === 'ArrowRight') show(i + 1); if (e.key === 'ArrowLeft') show(i - 1); });
}

/* ---------- formularios ---------- */
const field = (n, label, val, o = {}) => `<label class="f"><span>${label}</span>${o.area ? `<textarea class="in1" name="${n}" rows="${o.area}">${esc(val)}</textarea>` : `<div class="with"><input class="in1" name="${n}" type="${o.type || 'text'}" value="${esc(val)}" ${o.attr || ''} spellcheck="false">${o.pick ? `<button type="button" class="btn" data-pick="${o.pick}" data-for="${n}">Elegir</button>` : ''}</div>`}${o.hint ? `<small>${o.hint}</small>` : ''}</label>`;
const sw = (k, on, title, sub) => `<button type="button" class="sw" role="switch" aria-checked="${!!on}" data-sw="${k}"><div>${title}${sub ? `<small>${sub}</small>` : ''}</div><i></i></button>`;
const isOn = (el, k) => $(`[data-sw="${k}"]`, el).getAttribute('aria-checked') === 'true';
document.addEventListener('click', async e => {
  const s = e.target.closest('.sw'); if (s) { const on = s.getAttribute('aria-checked') !== 'true'; s.setAttribute('aria-checked', on); s.dispatchEvent(new CustomEvent('sw', { bubbles: true, detail: { k: s.dataset.sw, on } })); }
  const p = e.target.closest('[data-pick]'); if (!p) return;
  const f = p.closest('form'), v = await act({ exe: 'pickExe', folder: 'pickFolder' }[p.dataset.pick]); if (typeof v !== 'string') return;
  const inp = f.elements[p.dataset.for]; inp.value = v; inp.dispatchEvent(new CustomEvent('picked', { bubbles: true, detail: v }));
});
const vals = f => Object.fromEntries([...new FormData(f)].map(([k, v]) => [k, v.trim()]));
const csv = s => s.split(',').map(x => x.trim()).filter(Boolean);

function addGame(d) {
  if (!d?.exe && !d?.launchUri) d = {};
  dialog({
    title: 'Añadir un juego', okText: 'Añadir', w: 560,
    body: field('exe', 'Ejecutable o acceso directo', d.exe, { pick: 'exe' }) + field('name', 'Nombre', d.name) + field('args', 'Argumentos (opcional)', d.args) + field('launchUri', 'O un enlace de lanzamiento', d.launchUri, { attr: 'placeholder="steam://rungameid/620"' })
      + `<input type="hidden" name="workDir" value="${esc(d.workDir)}"><input type="hidden" name="installDir" value="${esc(d.installDir)}">`,
    async ok(f) {
      const v = vals(f); if (!v.exe && !v.launchUri) { toast('Elige un ejecutable o escribe un enlace'); return false; }
      if (v.exe && !v.installDir) v.installDir = v.exe.replace(/\\[^\\]*$/, '');
      const r = await act('add', { games: [v] }); if (!r) return false; openGame(r[0].id);
    },
  }).el.addEventListener('picked', async e => { const f = e.currentTarget, x = await act('describeExe', { path: e.detail }); if (x) for (const k of ['exe', 'name', 'args', 'launchUri', 'workDir', 'installDir']) f.elements[k].value = x[k] ?? ''; });
}
async function folderDialog() {
  const path = await act('pickFolder'); if (typeof path !== 'string') return;
  toast('Buscando juegos en la carpeta…');
  const l = await act('scanFolder', { path }); if (!l) return;
  if (!l.length) return toast('No hay juegos en esa carpeta');
  dialog({
    title: 'Juegos encontrados', okText: 'Añadir marcados', body: l.map((g, i) => `<label class="res"><input type="checkbox" name="g" value="${i}" ${g.known ? 'disabled' : 'checked'}><span>${esc(g.name)}<br><small style="color:var(--dim)">${g.known ? 'Ya está en Vitrina' : esc(g.exe)}</small></span></label>`).join(''),
    async ok(f) { const games = $$('[name=g]:checked', f).map(c => l[c.value]); if (games.length && !await act('add', { games })) return false; },
  });
}
function catDialog(list) {
  const all = [...new Set(S.games.flatMap(g => g.categories))].sort(cmp);
  dialog({
    title: 'Categorías', w: 440, body: field('neu', 'Nueva categoría', '', { attr: 'placeholder="Por ejemplo: Cooperativos"' }) + all.map(c => { const n = list.filter(g => g.categories.includes(c)).length; return `<label class="res"><input type="checkbox" name="c" value="${esc(c)}" ${n === list.length ? 'checked' : ''} ${n && n < list.length ? 'data-mix' : ''}><span>${esc(c)}</span></label>`; }).join(''),
    async ok(f) {
      const ids = list.map(g => g.id), neu = f.elements.neu.value.trim();
      for (const c of $$('[name=c]', f)) { if (c.indeterminate) continue; const n = list.filter(g => g.categories.includes(c.value)).length; if (c.checked && n < list.length) await act('bulk', { ids, addCategory: c.value }); if (!c.checked && n) await act('bulk', { ids, removeCategory: c.value }); }
      if (neu) await act('bulk', { ids, addCategory: neu });
    },
  }).el.querySelectorAll('[data-mix]').forEach(c => c.indeterminate = true);
}
function editGame(g, tab = 'info') {
  const emu = g.source === 'emulator';
  const T = { info: 'Información', art: 'Imágenes', run: 'Lanzamiento' };
  const img = (k, t, cls = '') => `<div class="art"><span>${t}</span><div class="pv ${cls}" data-pv="${k}"></div><div class="with"><button type="button" class="btn sm" data-img="${k}">Archivo</button><button type="button" class="btn sm" data-url="${k}">Enlace</button><button type="button" class="btn sm" data-del="${k}">Quitar</button></div></div>`;
  const d = dialog({
    title: 'Editar ' + g.name, w: 720, extra: `<button type="button" class="btn" data-meta style="margin-right:auto">${ic('wand')}Buscar información</button>`,
    body: `<div class="seg" style="margin-bottom:18px">${Object.entries(T).map(([k, t]) => `<button type="button" data-tab="${k}">${t}</button>`).join('')}</div>
    <div data-p="info">${field('name', 'Nombre', g.name)}<div class="two">${field('developers', 'Desarrollador', g.developers.join(', '))}${field('publishers', 'Editor', g.publishers.join(', '))}${field('genres', 'Géneros, separados por comas', g.genres.join(', '))}${field('platform', 'Plataforma', g.platform)}${field('releaseDate', 'Fecha de salida (AAAA-MM-DD)', g.releaseDate)}${field('hours', 'Horas de juego', +(g.playtimeSec / 3600).toFixed(2), { type: 'number', attr: 'min="0" step="any"' })}</div>${field('website', 'Sitio web', g.website)}${field('description', 'Descripción', g.description, { area: 5 })}</div>
    <div data-p="art"><div class="arts">${img('cover', 'Carátula')}${img('hero', 'Fondo')}</div><br>${img('logo', 'Logotipo', 'lg')}</div>
    <div data-p="run">${emu ? '<p>Este juego se abre con su emulador, que se configura en Ajustes.</p><br>' : field('launchUri', 'Enlace de lanzamiento', g.launchUri, { hint: 'Si está relleno, se usa en lugar del ejecutable.' }) + field('exe', 'Ejecutable', g.exe, { pick: 'exe' }) + field('args', 'Argumentos', g.args) + field('workDir', 'Carpeta de trabajo', g.workDir, { pick: 'folder' }) + field('installDir', 'Carpeta del juego', g.installDir, { pick: 'folder', hint: 'Vitrina mide el tiempo observando los programas de esta carpeta.' }) + sw('admin', g.runAsAdmin, 'Abrir como administrador')}${field('preCommand', 'Comando antes de jugar', g.preCommand)}${field('postCommand', 'Comando al terminar', g.postCommand)}</div>`,
    async ok(f) {
      const v = vals(f), p = { name: v.name, developers: csv(v.developers), publishers: csv(v.publishers), genres: csv(v.genres), platform: v.platform, releaseDate: v.releaseDate || null, website: v.website, description: v.description, preCommand: v.preCommand, postCommand: v.postCommand };
      if (Math.abs(v.hours * 3600 - g.playtimeSec) > 36) p.playtimeSec = Math.round(v.hours * 3600);
      if (!emu) { for (const k of ['launchUri', 'exe', 'args', 'workDir', 'installDir']) if (v[k] !== (g[k] ?? '')) p[k] = v[k] || null; if (isOn(f, 'admin') !== g.runAsAdmin) p.runAsAdmin = !g.runAsAdmin; }
      return await patch(g, p) ? true : false;
    },
  });
  const el = d.el, show = t => { $$('[data-p]', el).forEach(p => p.hidden = p.dataset.p !== t); $$('[data-tab]', el).forEach(b => b.classList.toggle('on', b.dataset.tab === t)); };
  const pv = () => { const n = game(g.id); $$('[data-pv]', el).forEach(p => p.innerHTML = n[p.dataset.pv] ? `<img src="${media(n[p.dataset.pv])}" alt="">` : 'Sin imagen'); };
  show(tab); pv();
  el.addEventListener('click', async e => {
    const b = e.target.closest('button'); if (!b) return; const s = b.dataset;
    if (s.tab) show(s.tab);
    if (s.img) { const src = await act('pickImage'); if (typeof src === 'string') { await act('setImage', { id: g.id, kind: s.img, src }); pv(); } }
    if (s.del) { await act('setImage', { id: g.id, kind: s.del }); pv(); }
    if (s.url) dialog({ title: 'Imagen desde un enlace', w: 480, okText: 'Usar imagen', body: field('u', 'Dirección de la imagen', '', { attr: 'placeholder="https://"' }), async ok(f) { const r = await act('setImage', { id: g.id, kind: s.url, src: f.elements.u.value.trim() || 'x' }); pv(); return !!r; } });
    if ('meta' in s) { d.close(); metaDialog(game(g.id)); }
  });
}
function metaDialog(g) {
  const d = dialog({ title: 'Buscar información', w: 560, body: field('q', 'Nombre del juego', g.name) + '<div id="mres"></div>', okText: 'Buscar', cancel: 'Cerrar', async ok(f) { await find(f.elements.q.value); return false; } });
  const out = $('#mres', d.el);
  const find = async q => { out.innerHTML = '<p>Buscando…</p>'; const l = await act('metaSearch', { name: q }); if (!l) return out.innerHTML = ''; out.innerHTML = l.length ? '<p style="margin-bottom:8px">Elige el juego correcto. Sustituirá la ficha y las imágenes actuales.</p>' + l.map(c => `<button type="button" class="res" data-app="${esc(c.appId)}"><img src="${esc(c.image)}" alt=""><span>${esc(c.name)}</span></button>`).join('') : '<p>Sin resultados. Prueba con otro nombre.</p>'; };
  out.addEventListener('click', async e => { const b = e.target.closest('[data-app]'); if (!b) return; $$('button', out).forEach(x => x.disabled = true); if (await act('metaApply', { id: g.id, appId: b.dataset.app })) { d.close(); toast('Ficha actualizada'); } else $$('button', out).forEach(x => x.disabled = false); });
  find(g.name);
}

/* ---------- estadísticas ---------- */
function statsPage() {
  ambient(featured());
  const gs = S.games.filter(g => !g.hidden), total = gs.reduce((a, g) => a + g.playtimeSec, 0), now = new Date(), played = gs.filter(g => g.playtimeSec);
  const days = Array.from({ length: 30 }, (_, i) => ({ d: new Date(now.getFullYear(), now.getMonth(), now.getDate() - 29 + i), s: 0 }));
  for (const s of S.sessions) { const t = new Date(s.start * 1000), k = days.find(x => x.d.toDateString() === t.toDateString()); if (k) k.s += s.seconds; }
  const max = Math.max(...days.map(x => x.s), 1), month = days.reduce((a, x) => a + x.s, 0), top = [...played].sort((a, b) => b.playtimeSec - a.playtimeSec).slice(0, 10), tm = top[0]?.playtimeSec || 1, sd = d => d.toLocaleDateString('es', { day: 'numeric', month: 'long' });
  $('#view').innerHTML = `<div class="page"><h1>Estadísticas</h1><div class="tiles"><div class="tile"><b>${dur(total)}</b><span>Tiempo total</span></div><div class="tile"><b>${gs.length}</b><span>Juegos, ${gs.filter(g => g.installed).length} instalados</span></div><div class="tile"><b>${gs.length ? Math.round(played.length / gs.length * 100) : 0} %</b><span>De la biblioteca estrenada</span></div><div class="tile"><b>${gs.filter(g => ['beaten', 'completed'].includes(g.status)).length}</b><span>Juegos terminados</span></div></div>
  <div class="panel"><h2>Últimos 30 días${month ? ': ' + dur(month) : ''}</h2>${month ? `<div class="days" role="img" aria-label="Tiempo de juego por día, ${dur(month)} en total">${days.map(x => `<div data-tip="${sd(x.d)}: ${dur(x.s)}" data-tip-up><i style="height:${x.s ? Math.max(2, x.s / max * 100) : 0}%"></i></div>`).join('')}</div><div class="axis"><span>${sd(days[0].d)}</span><span>Máximo en un día: ${dur(max)}</span><span>Hoy</span></div>` : '<p style="color:var(--dim)">Aquí verás el tiempo por día de las partidas que abras desde Vitrina.</p>'}</div>
  ${top.length ? `<div class="panel"><h2>Más jugados</h2>${top.map(g => `<button class="rank" data-open="${g.id}"><span>${esc(g.name)}</span><div><i style="width:${g.playtimeSec / tm * 100}%"></i></div><span class="num">${dur(g.playtimeSec)}</span></button>`).join('')}</div>` : ''}</div>`;
}
$('#view').addEventListener('click', e => { const o = e.target.closest('[data-open]'); if (o) openGame(o.dataset.open); });

/* ---------- ajustes ---------- */
const ACCENTS = { '#b8a9f6': 'Iris', '#5ac8fa': 'Hielo', '#ff8a5c': 'Coral', '#ffd257': 'Ámbar', '#7be0a3': 'Menta', '#ff7eb0': 'Rosa', '#eef2f8': 'Blanco' };
function settingsPage() {
  const s = S.settings; ambient(featured());
  const range = (k, t, min, max, sub = '') => `<label class="f"><span>${t}</span><input type="range" data-range="${k}" min="${min}" max="${max}" value="${s[k]}">${sub ? `<small>${sub}</small>` : ''}</label>`;
  $('#view').innerHTML = `<div class="page"><h1>Ajustes</h1>
  <div class="panel"><h2>Apariencia</h2><div class="f"><span>Tema</span><div class="seg" style="max-width:280px"><button data-theme-set="dark" class="${s.theme === 'dark' ? 'on' : ''}">Oscuro</button><button data-theme-set="light" class="${s.theme === 'light' ? 'on' : ''}">Claro</button></div></div>
    <div class="f"><span>Color de acento</span><div class="sws">${Object.entries(ACCENTS).map(([c, n]) => `<button data-accent="${c}" style="background:${c}" class="${s.accent === c ? 'on' : ''}" aria-label="${n}" data-tip="${n}"></button>`).join('')}</div></div>
    <div class="two">${range('refraction', 'Refracción del cristal', 0, 100, 'A cero queda un esmerilado sencillo, más ligero.')}${range('blur', 'Desenfoque', 0, 30)}${range('cardSize', 'Tamaño de las carátulas', 120, 280)}</div>${sw('ambientArt', s.ambientArt, 'Fondo según el juego', 'Usa el arte del juego como luz ambiental.')}</div>
  <div class="panel"><h2>Biblioteca</h2>${sw('scanOnStart', s.scanOnStart, 'Buscar juegos al abrir Vitrina')}${sw('importUninstalled', s.importUninstalled, 'Incluir juegos sin instalar', 'Los de Steam y Epic que conoce este equipo.')}${sw('autoMetadata', s.autoMetadata, 'Consultar datos de juegos en internet', 'Envía a Steam los nombres de tus juegos para completar las fichas. De Epic e itch.io descarga carátulas.')}</div>
  <div class="panel"><h2>Tiendas</h2>${S.sources.map(x => sw('src:' + x.id, !s.disabledSources.includes(x.id), esc(x.name))).join('')}
    <form id="skey" class="f" style="margin-top:14px"><span>Clave de la API de Steam (opcional)</span><div class="with"><input class="in1" type="password" name="k" autocomplete="off" placeholder="${S.steamKeySet ? 'Guardada y cifrada en este equipo' : 'Pégala aquí'}"><button class="btn">Guardar</button>${S.steamKeySet ? '<button type="button" class="btn" data-set="delkey">Borrar</button>' : ''}</div><small>Añade también los juegos de Steam que nunca has abierto. Se consigue en steamcommunity.com/dev/apikey.</small></form></div>
  <div class="panel" id="emus"><h2>Emuladores</h2><p>Indica el emulador y la carpeta con tus juegos, y aparecerán en la biblioteca.</p>${S.emulators.map(e => `<div class="res"><span><b>${esc(e.name)}</b><br><small style="color:var(--dim)">${e.needsReview ? 'Pendiente de revisar. ' : ''}${esc(e.platform)} ${esc(e.romDir)}</small></span><button class="btn sm" data-emu-scan="${e.id}">Buscar juegos</button><button class="btn sm" data-emu="${e.id}">Editar</button></div>`).join('')}<button class="btn" data-emu="" style="margin-top:8px">${ic('plus')}Añadir emulador</button></div>
  <div class="panel"><h2>Comportamiento</h2>${sw('minimizeOnLaunch', s.minimizeOnLaunch, 'Minimizar al jugar', 'La ventana vuelve cuando cierras el juego.')}${sw('closeToTray', s.closeToTray, 'Seguir en la bandeja al cerrar')}${sw('autostart', S.autostart, 'Iniciar con Windows', 'Arranca en la bandeja.')}${sw('startFullscreen', s.startFullscreen, 'Abrir en pantalla completa', 'El modo pensado para mando y televisor.')}</div>
  <div class="panel"><h2>Mando</h2><div class="f"><span>Botones que se muestran</span><div class="seg" style="max-width:520px">${[['auto', 'Automático'], ...Object.entries(PADS).map(([k, l]) => [k, l.name])].map(([k, n]) => `<button data-pad="${k}" class="${pads.choice === k ? 'on' : ''}" aria-pressed="${pads.choice === k}">${n}</button>`).join('')}</div><small>En automático se adaptan al último mando que uses. Elígelos a mano si tu mando se hace pasar por otro, como puede ocurrir con Steam Input o DS4Windows.</small></div><div id="padinfo">${pads.panel()}</div></div>
  <div class="panel"><h2>Tus datos</h2><p>Todo se guarda en ${esc(S.dataDir)}</p><div class="chips"><button class="btn" data-set="export">Guardar copia</button><button class="btn" data-set="restore">Restaurar copia</button>${S.ignored ? '<button class="btn" data-set="ignored">Recuperar juegos quitados</button>' : ''}</div></div>
  <div class="panel"><h2>Atajos</h2><div class="keys"><kbd>Ctrl F</kbd><span>Buscar</span><kbd>Ctrl N</kbd><span>Añadir un juego</span><kbd>F5</kbd><span>Actualizar biblioteca</span><kbd>F11</kbd><span>Pantalla completa</span><kbd>Ctrl clic</kbd><span>Seleccionar varios juegos</span><kbd data-combo>${pads.combo}</kbd><span>Pantalla completa desde el mando</span></div></div>
  <div class="panel"><h2>Acerca de Vitrina</h2><div class="about"><img src="logo.png" alt=""><div><b>Vitrina</b>Versión ${esc(S.version)}</div></div><p>Copyright © 2026 pablolaya_.<br>Software libre con licencia GPL-3.0: puedes usarlo, estudiarlo, modificarlo y compartirlo, siempre con la misma licencia. Se ofrece sin ninguna garantía.</p><p>Es un proyecto independiente, sin relación con Valve ni con las demás tiendas. Las marcas y carátulas pertenecen a sus propietarios.</p><div class="chips">${Object.entries(LEGAL).map(([k, t]) => `<button class="btn" data-legal="${k}">${t}</button>`).join('')}</div></div></div>`;
}
$('#view').addEventListener('sw', async e => {
  const { k, on } = e.detail;
  if (k === 'autostart') { S.autostart = await act('setAutostart', { on }) === true && on; return; }
  if (k.startsWith('src:')) { const id = k.slice(4), l = S.settings.disabledSources.filter(x => x !== id); if (!on) l.push(id); return setting({ disabledSources: l }); }
  setting({ [k]: on }); if (k === 'ambientArt') ambient(featured());
});
const saveRange = debounce(p => setting(p), 120);
$('#view').addEventListener('input', e => { const k = e.target.dataset.range; if (k) saveRange({ [k]: +e.target.value }); });
$('#view').addEventListener('submit', async e => { e.preventDefault(); if (e.target.id !== 'skey') return; const key = e.target.elements.k.value.trim(); if (!key) return; if (await act('setSteamKey', { key })) { S.steamKeySet = true; keepScroll(render); toast('Clave guardada. Actualiza la biblioteca para usarla.'); } });
$('#view').addEventListener('click', async e => {
  if (ui.route !== 'settings') return;
  const b = e.target.closest('button'); if (!b) return; const d = b.dataset;
  if (d.themeSet) { setting({ theme: d.themeSet }); keepScroll(render); }
  if (d.accent) { setting({ accent: d.accent }); keepScroll(render); }
  if (d.pad) { setting({ padLayout: d.pad }); keepScroll(render); }
  if ('emu' in d) emuDialog(S.emulators.find(x => x.id === d.emu));
  if (d.emuScan) scanEmu(d.emuScan);
  if (d.set === 'delkey') { await act('setSteamKey', { key: '' }); S.steamKeySet = false; keepScroll(render); }
  if (d.set === 'export') { const f = await act('export'); if (typeof f === 'string') toast('Copia guardada en ' + f); }
  if (d.set === 'restore') confirmBox('¿Restaurar una copia?', 'Sustituye la biblioteca y los ajustes actuales por los de la copia.', 'Elegir copia', async () => { const n = await act('restore'); if (n?.games) { S = n; applyLook(); go('library'); const k = S.games.filter(pending_).length; toast(k ? `Copia restaurada. Por seguridad, ${k === 1 ? 'revisarás 1 juego' : 'revisarás ' + k + ' juegos'} al abrirlos por primera vez.` : 'Copia restaurada'); act('scan'); } });
  if (d.set === 'ignored') { await act('restoreIgnored'); S.ignored = 0; keepScroll(render); act('scan'); }
});
const EMUS = { 'RetroArch': ['', '-L "cores\\nombre_del_core.dll" "{rom}"', ''], 'Dolphin': ['GameCube y Wii', '-b -e "{rom}"', 'iso, rvz, wbfs, gcz, ciso'], 'PCSX2': ['PlayStation 2', '-fullscreen -- "{rom}"', 'iso, chd, cso'], 'DuckStation': ['PlayStation', '-fullscreen -- "{rom}"', 'cue, chd, pbp, iso'], 'PPSSPP': ['PSP', '--fullscreen "{rom}"', 'iso, cso, pbp'], 'RPCS3': ['PlayStation 3', '--no-gui "{rom}"', 'bin'], 'mGBA': ['Game Boy Advance', '-f "{rom}"', 'gba, gb, gbc'], 'melonDS': ['Nintendo DS', '-f "{rom}"', 'nds'], 'Cemu': ['Wii U', '-f -g "{rom}"', 'wud, wux, rpx, wua'], 'Otro': ['', '"{rom}"', ''] };
const scanEmu = async id => { const n = await act('scanEmulator', { id }); if (n !== null) toast(n === true || !n ? 'No hay juegos nuevos' : `Juegos añadidos: ${n}`); };
function emuDialog(e) {
  const x = e ?? { args: '"{rom}"' };
  const d = dialog({
    title: e ? 'Editar emulador' : 'Añadir emulador', w: 600, extra: e ? '<button type="button" class="btn danger" data-rm style="margin-right:auto">Quitar</button>' : '',
    body: (e ? '' : `<label class="f"><span>Emulador</span><select name="pre">${Object.keys(EMUS).reverse().map(k => `<option>${k}</option>`).join('')}</select></label>`) + `<div class="two">${field('name', 'Nombre', x.name)}${field('platform', 'Consola', x.platform)}</div>` + field('exe', 'Ejecutable del emulador', x.exe, { pick: 'exe' }) + field('romDir', 'Carpeta de juegos', x.romDir, { pick: 'folder' }) + field('extensions', 'Extensiones, separadas por comas', x.extensions, { attr: 'placeholder="iso, chd"' }) + field('args', 'Argumentos', x.args, { hint: '{rom} se sustituye por el archivo del juego.' }),
    async ok(f) { const v = vals(f); delete v.pre; const r = await act('saveEmulator', { emulator: { ...v, id: e?.id ?? '' } }); if (!r) return false; const i = S.emulators.findIndex(q => q.id === r.id); i < 0 ? S.emulators.push(r) : S.emulators[i] = r; keepScroll(render); if (r.romDir) scanEmu(r.id); },
  });
  d.el.addEventListener('change', v => { if (v.target.name !== 'pre') return; const n = v.target.value, p = EMUS[n], q = d.el.elements; q.name.value = n === 'Otro' ? '' : n; [q.platform.value, q.args.value, q.extensions.value] = p; });
  $('[data-rm]', d.el)?.addEventListener('click', () => confirmBox('¿Quitar ' + e.name + '?', 'También se quitan sus juegos de Vitrina. Tus archivos no se tocan.', 'Quitar', async () => { const l = await act('deleteEmulator', { id: e.id }); if (l) { S.emulators = Array.isArray(l) ? l : []; d.close(); keepScroll(render); } }));
}

/* ---------- bienvenida y textos legales ---------- */
const LEGAL = { licencia: 'Licencia GPL-3.0', privacidad: 'Privacidad', avisos: 'Avisos de terceros' };
async function legal(name) {
  const t = await act('legal', { name }); if (typeof t !== 'string') return;
  dialog({ title: LEGAL[name], w: 820, body: name === 'privacidad'
    ? `<div class="legal">${t.split(/\r?\n/).slice(1).map(l => l.startsWith('## ') ? `<h3>${esc(l.slice(3))}</h3>` : l.startsWith('- ') ? `<p class="li">${esc(l.slice(2))}</p>` : l.trim() ? `<p>${esc(l)}</p>` : '').join('')}</div>`
    : `<pre class="legal" tabindex="0">${esc(t)}</pre>` });
}
document.addEventListener('click', e => { const n = e.target.closest('[data-legal]')?.dataset.legal; if (n) legal(n); });
function welcome() {
  dialog({
    title: 'Te damos la bienvenida a Vitrina', w: 580, okText: 'Empezar', cancel: 'Ahora no',
    body: `<div class="hello"><img src="logo.png" alt=""></div><p>Vitrina reunirá los juegos de las tiendas instaladas en este equipo. Tu biblioteca y tu tiempo de juego se guardan solo aquí.</p>
      <div style="margin:12px 0">${sw('online', S.settings.autoMetadata, 'Consultar datos de juegos en internet', 'Envía a Steam los nombres de tus juegos para traer descripciones e imágenes. De Epic e itch.io solo descarga carátulas.')}</div>
      <p>Puedes cambiarlo cuando quieras en Ajustes. Vitrina es software libre con licencia GPL-3.0 y se ofrece sin garantía.</p>
      <div class="chips" style="margin-top:14px"><button type="button" class="chip" data-legal="privacidad">Privacidad</button><button type="button" class="chip" data-legal="licencia">Licencia</button></div>`,
    async ok(f) {
      const p = { welcomeDone: true, autoMetadata: isOn(f, 'online') };
      if (!await act('saveSettings', p)) return false;
      Object.assign(S.settings, p); act('scan'); if (ui.route === 'settings') keepScroll(render);
    },
  });
}
