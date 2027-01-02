/* Vitrina - Copyright (C) 2026 pablolaya_
   SPDX-License-Identifier: GPL-3.0-only */
'use strict';
/* ---------- ficha del juego ---------- */
function actionsHtml(g) {
  const r = running(g.id);
  return `<button class="btn pri big" data-a="${r ? 'stop' : 'play'}">${r ? ic('stop') + (r.state === 'running' ? tx('Close game') : tx('Cancel')) : ic(g.installed ? 'play' : 'down') + (g.installed ? tx('Play') : tx('Install'))}</button>
    <div class="st"><b>${dur(g.playtimeSec)}</b><small>${tx('Play time')}</small></div><div class="st"><b>${ago(g.lastPlayed)}</b><small>${tx('Last played')}</small></div>
    <button class="ib" data-a="fav" data-tip="${g.favorite ? tx('Remove from favorites') : tx('Add to favorites')}" aria-label="${tx('Favorite')}" aria-pressed="${g.favorite}">${ic(g.favorite ? 'heartf' : 'heart')}</button>
    <button class="ib" data-a="edit" data-tip="${tx('Edit')}" aria-label="${tx('Edit')}">${ic('edit')}</button><button class="ib" data-a="more" data-tip="${tx('More options')}" aria-label="${tx('More options')}">${ic('more')}</button>`;
}
function actions() { const g = game(ui.gameId), a = $('.acts'); if (a && g) a.innerHTML = actionsHtml(g); }
/* Recomps: qué es, qué versión hay y cómo se actualiza */
function recompHtml(g) {
  if (!g.recomp) return '';
  const w = ui.recomp?.id === g.id ? ui.recomp : null, up = hasUpdate(g), owner = esc(g.repo?.split('/')[0] ?? ''), b = (a, t, pri) => `<button class="btn sm ${pri ? 'pri' : ''}" data-a="${a}">${t}</button>`;
  const how = { zip: tx('Vitrina can update it for you. Your saves are copied first and you can go back.'), tool: tx('It comes with its own updater. Vitrina copies your saves and opens it.'), self: tx('It updates itself from its start screen. Vitrina copies your saves and opens it.'), setup: tx('It’s built on your PC from your copy of the game, so you have to run its new installer.') };
  const pct = w?.total ? Math.floor(w.done / w.total * 100) : 0;
  const body = w ? `<p style="margin-bottom:10px">${{ check: tx('Checking the new version…'), download: tx('Downloading… {0}% of {1}', pct, size(w.total) || '0 MB'), install: tx('Copying your saves and installing…') }[w.step]}</p><div class="prog" role="progressbar" aria-valuenow="${pct}" aria-valuemin="0" aria-valuemax="100" aria-label="${tx('Update')}"><i style="width:${w.step === 'install' ? 100 : pct}%"></i></div>${w.step === 'download' ? `<div class="chips" style="margin-top:12px">${b('upcancel', tx('Cancel'))}</div>` : ''}`
    : `${up ? `<p style="margin-bottom:12px"><b>${tx('There’s a new version: {0}', esc(g.update))}</b><br>${how[g.how] ?? tx('Download it from its official page and follow its instructions to update it.')}</p>` : ''}
      <div class="chips">${up && g.how === 'zip' ? b('upgo', tx('Update'), 1) : up && (g.how === 'tool' || g.how === 'self') ? b('upopen', tx('Open its updater'), 1) : ''}${g.repo ? b('release', tx('View on GitHub'), up && !['zip', 'tool', 'self'].includes(g.how)) : ''}${up ? b('skip', tx('Skip this version')) : ''}${g.previous != null ? b('undo', g.previous ? tx('Go back to {0}', esc(g.previous)) : tx('Go back to the previous version')) : ''}</div>`;
  return `<section class="panel" id="recomp" style="margin-top:0"><h2>${esc(g.recomp)}</h2><p style="color:var(--dim);margin-bottom:12px">${[tx('PC recompilation of this game'), owner && tx('by {0}', owner), g.version && tx('version {0}', esc(g.version))].filter(Boolean).join(' · ')}</p>${body}</section>`;
}
function recompPanel() { const g = game(ui.gameId), p = $('#recomp'); if (ui.route === 'game' && g && p) p.outerHTML = recompHtml(g); }
const updateRecomp = g => dialog({
  title: tx('Update {0}', g.recomp), w: 480, okText: tx('Update'),
  body: `<p>${tx('Vitrina downloads the file published by {0} on GitHub and checks that it arrived intact. Before changing anything it copies your saves, and it keeps version {1} in case you want to go back.', esc(g.repo.split('/')[0]), esc(g.version || '—'))}</p><p style="color:var(--dim);margin-top:12px">${tx('It’s a program made by fans, not by Vitrina. Update it only if you trust them.')}</p>`,
  ok: () => { ui.recomp = { id: g.id, step: 'check' }; recompPanel(); act('recompUpdate', { id: g.id }).then(r => r?.version && toast(tx('{0} is now on version {1}.', g.recomp, r.version))); },
});
const undoRecomp = g => dialog({
  title: tx('Go back to the previous version'), w: 460, okText: tx('Go back'),
  body: `<p>${tx('The program goes back to how it was before updating. Your saves stay as they are now, and Vitrina copies them first.')}</p><p style="color:var(--dim);margin-top:12px">${tx('If the older version can’t read them, you’ll find the earlier ones in the copies folder.')}</p>`,
  ok: async () => { const r = await act('recompUndo', { id: g.id }); if (r?.version) toast(tx('{0} is now on version {1}.', g.recomp, r.version)); return !!r; },
});
function gamePage() {
  const g = game(ui.gameId), v = $('#view'); ambient(g);
  const open = $('#desc') && !$('#desc').classList.contains('cut') && v.dataset.g === g.id; v.dataset.g = g.id;
  const row = (t, x) => x ? `<div><dt>${t}</dt><dd>${x}</dd></div>` : '', lst = a => esc(a.join(', '));
  const ses = S.sessions.filter(s => s.gameId === g.id).sort((a, b) => b.start - a.start);
  v.innerHTML = `<div class="hero">${g.hero || g.cover ? `<img class="bg ${softArt(g)}" decoding="async" src="${media(g.hero || g.cover)}" alt="">` : ''}<div class="in">${g.logo ? `<img class="logo" src="${media(g.logo)}" alt="${esc(g.name)}">` : `<h1>${esc(g.name)}</h1>`}<div class="bar acts glass" data-glass="34" data-blur="5">${actionsHtml(g)}</div></div></div>
  <div class="sheet"><div>
    ${recompHtml(g)}
    ${g.screenshots.length ? `<section><h2>${tx('Screenshots')}</h2><div class="shots">${g.screenshots.map((s, i) => `<button data-shot="${i}" aria-label="${tx('Enlarge screenshot {0}', i + 1)}"><img loading="lazy" src="${esc(s)}" alt=""></button>`).join('')}</div></section>` : ''}
    <section><h2>${tx('Description')}</h2>${g.description ? `<div class="desc ${g.description.length > 650 && !open ? 'cut' : ''}" id="desc">${esc(g.description)}</div>${g.description.length > 650 && !open ? '<button class="btn sm" data-a="full" style="margin-top:12px">' + tx('Read more') + '</button>' : ''}` : `<p style="color:var(--dim);margin-bottom:12px">${tx('This game has no details yet.')}</p><button class="btn sm" data-a="meta">${ic('wand')}${tx('Find info')}</button>`}</section>
    <section><h2>${tx('Notes')}</h2><textarea id="notes" placeholder="${tx('Codes, tips, where you left off…')}" aria-label="${tx('Notes')}">${esc(g.notes)}</textarea></section>
    ${ses.length ? `<section><h2>${tx('Sessions')}</h2><dl>${ses.slice(0, 8).map(s => `<div><dd>${dur(s.seconds)}</dd><dt>${new Date(s.start * 1000).toLocaleString(LOC, { weekday: 'long', day: 'numeric', month: 'long', hour: '2-digit', minute: '2-digit' })}</dt></div>`).join('')}</dl></section>` : ''}
  </div><aside><dl>
    <div><dt>${tx('Status')}</dt><dd><select id="status" aria-label="${tx('Status')}">${Object.entries(STATUS).map(([k, t]) => `<option value="${k}" ${g.status === k ? 'selected' : ''}>${t}</option>`).join('')}</select></dd></div>
    <div><dt>${tx('Your rating')}</dt><dd class="stars">${[1, 2, 3, 4, 5].map(n => `<button data-star="${n}" class="${g.userScore >= n * 20 ? 'on' : ''}" aria-label="${tx('{0} out of 5', n)}">${ic(g.userScore >= n * 20 ? 'starf' : 'star')}</button>`).join('')}</dd></div>
    ${row(tx('Critic score'), g.criticScore ? tx('{0} out of 100', g.criticScore) : '')}${row(tx('Store'), esc(srcName(g.source)))}${row(tx('Platform'), esc(g.platform))}${row(tx('Developer'), lst(g.developers))}${row(tx('Publisher'), lst(g.publishers))}${row(tx('Release date'), g.releaseDate && esc(dateES(g.releaseDate)))}${row(tx('Size'), size(g.sizeBytes))}
    ${row(tx('Genres'), g.genres.length && `<div class="chips" style="margin-top:5px">${g.genres.map(x => `<button class="chip" data-genre="${esc(x)}">${esc(x)}</button>`).join('')}</div>`)}
    <div><dt>${tx('Categories')}</dt><dd class="chips" style="margin-top:5px">${g.categories.map(x => `<span class="chip">${esc(x)}</span>`).join('')}<button class="chip" data-a="cat">${g.categories.length ? tx('Change') : tx('Add')}</button></dd></div>
    ${row(tx('Features'), lst(g.features))}
    ${g.website || g.steamAppId ? `<div class="chips">${g.website ? '<button class="chip" data-a="web">' + tx('Website') + '</button>' : ''}${g.steamAppId ? '<button class="chip" data-a="steam">' + tx('View on Steam') + '</button>' : ''}</div>` : ''}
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
    release: () => act('openWeb', { url: `https://github.com/${g.repo}/releases` }), upgo: () => updateRecomp(g), upcancel: () => act('recompCancel'), upopen: () => act('recompOpen', { id: g.id }), undo: () => undoRecomp(g), skip: () => patch(g, { updateSkipped: g.update }),
    web: () => act('openWeb', { url: g.website }), steam: () => act('openWeb', { url: 'https://store.steampowered.com/app/' + g.steamAppId }),
  })[a]?.();
});
function shots(g, i) {
  const d = dialog({ title: g.name, w: 1200, body: '<button type="button" style="display:block;width:100%" aria-label="' + tx('Next screenshot') + '"><img style="width:100%;border-radius:18px;display:block" alt=""></button>' });
  const show = n => { i = (n + g.screenshots.length) % g.screenshots.length; $('.body img', d.el).src = g.screenshots[i]; }; show(i);
  $('.body button', d.el).onclick = () => show(i + 1);
  d.el.addEventListener('keydown', e => { if (e.key === 'ArrowRight') show(i + 1); if (e.key === 'ArrowLeft') show(i - 1); });
}

/* ---------- formularios ---------- */
const field = (n, label, val, o = {}) => `<label class="f"><span>${label}</span>${o.area ? `<textarea class="in1" name="${n}" rows="${o.area}">${esc(val)}</textarea>` : `<div class="with"><input class="in1" name="${n}" type="${o.type || 'text'}" value="${esc(val)}" ${o.attr || ''} spellcheck="false">${o.pick ? `<button type="button" class="btn" data-pick="${o.pick}" data-for="${n}">${tx('Browse')}</button>` : ''}</div>`}${o.hint ? `<small>${o.hint}</small>` : ''}</label>`;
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
    title: tx('Add a game'), okText: tx('Add'), w: 560,
    body: field('exe', tx('Executable or shortcut'), d.exe, { pick: 'exe' }) + field('name', tx('Name'), d.name) + field('args', tx('Arguments (optional)'), d.args) + field('launchUri', tx('Or a launch link'), d.launchUri, { attr: 'placeholder="steam://rungameid/620"' })
      + `<input type="hidden" name="workDir" value="${esc(d.workDir)}"><input type="hidden" name="installDir" value="${esc(d.installDir)}">`,
    async ok(f) {
      const v = vals(f); if (!v.exe && !v.launchUri) { toast(tx('Choose an executable or enter a link')); return false; }
      if (v.exe && !v.installDir) v.installDir = v.exe.replace(/\\[^\\]*$/, '');
      const r = await act('add', { games: [v] }); if (!r) return false; openGame(r[0].id);
    },
  }).el.addEventListener('picked', async e => { const f = e.currentTarget, x = await act('describeExe', { path: e.detail }); if (x) for (const k of ['exe', 'name', 'args', 'launchUri', 'workDir', 'installDir']) f.elements[k].value = x[k] ?? ''; });
}
async function folderDialog() {
  const path = await act('pickFolder'); if (typeof path !== 'string') return;
  toast(tx('Looking for games in the folder…'));
  const l = await act('scanFolder', { path }); if (!l) return;
  if (!l.length) return toast(tx('There are no games in that folder'));
  dialog({
    title: tx('Games found'), okText: tx('Add selected'), body: l.map((g, i) => `<label class="res"><input type="checkbox" name="g" value="${i}" ${g.known ? 'disabled' : 'checked'}><span>${esc(g.name)}<br><small style="color:var(--dim)">${g.known ? tx('Already in Vitrina') : esc(g.exe)}</small></span></label>`).join(''),
    async ok(f) { const games = $$('[name=g]:checked', f).map(c => l[c.value]); if (games.length && !await act('add', { games })) return false; },
  });
}
/* Añadir recomps: instalar uno de los conocidos o elegir la carpeta de uno que ya se tiene */
const recompStep = w => { const pct = w.total ? Math.floor(w.done / w.total * 100) : 0; return `<p style="margin-bottom:10px">${{ check: tx('Checking the new version…'), download: tx('Downloading… {0}% of {1}', pct, size(w.total) || '0 MB'), install: tx('Installing…') }[w.step]}</p><div class="prog" role="progressbar" aria-valuenow="${pct}" aria-valuemin="0" aria-valuemax="100" aria-label="${tx('Install')}"><i style="width:${w.step === 'install' ? 100 : pct}%"></i></div>`; };
function recompRow(k) {
  const w = ui.recomp?.id === k.repo ? ui.recomp : null, b = (a, t, pri) => `<button type="button" class="btn sm ${pri ? 'pri' : ''}" data-r="${a}">${t}</button>`;
  return `<div class="res" data-repo="${esc(k.repo)}"><span><b>${esc(k.game)}</b><br><small style="color:var(--dim)">${esc(k.name)} · ${tx('by {0}', esc(k.repo.split('/')[0]))}</small>${w ? `<div style="margin-top:8px">${recompStep(w)}</div>` : ''}</span>${w ? (w.step === 'download' ? b('cancel', tx('Cancel')) : '') : k.id ? b('open', tx('In your library')) : (k.zip ? b('get', tx('Install'), 1) : '') + b('web', tx('View on GitHub'))}</div>`;
}
let recompAdd = null; // diálogo abierto: { form, list }
function recompRows() { if (!recompAdd?.form.isConnected) return; for (const k of recompAdd.list) { const r = $(`[data-repo="${k.repo}"]`, recompAdd.form); if (r && (r._w || ui.recomp?.id === k.repo)) { r.outerHTML = recompRow(k); $(`[data-repo="${k.repo}"]`, recompAdd.form)._w = ui.recomp?.id === k.repo; } } }
async function addRecomp() {
  const c = await act('recompCatalog'); if (!c) return;
  const d = dialog({
    title: tx('Add a recomp'), w: 660, closed: () => recompAdd = null,
    body: `<p>${tx('Recomps are console games turned into PC programs by fans. They don’t include the original game: you need your own copy, and the program will ask you for it.')}</p>
      <div class="res" style="margin:12px 0"><span><b>${tx('I already have one')}</b><br><small style="color:var(--dim)">${tx('Choose its folder and Vitrina will add it.')}</small></span><button type="button" class="btn" data-r="folder">${ic('folder')}${tx('Choose folder')}</button></div>
      ${field('folder', tx('Install new ones in'), c.folder, { pick: 'folder' })}<div id="rlist">${c.list.map(recompRow).join('')}</div>
      <p style="color:var(--dim);margin-top:12px">${tx('The ones without an Install button are set up from their own page. Once you’ve done it, add them by choosing their folder.')}</p>`,
  });
  recompAdd = { form: d.el, list: c.list }; recompRows();
  d.el.addEventListener('click', async e => {
    const b = e.target.closest('[data-r]'); if (!b) return;
    const k = c.list.find(x => x.repo === b.closest('[data-repo]')?.dataset.repo), a = b.dataset.r;
    if (a === 'cancel') return act('recompCancel');
    if (a === 'web') return act('openWeb', { url: `https://github.com/${k.repo}/releases` });
    if (a === 'open') { d.close(); return openGame(k.id); }
    if (a === 'folder') {
      const path = await act('pickFolder'); if (typeof path !== 'string') return;
      const r = await act('recompAdd', { path }); if (!r) return;
      d.close(); return r.count === 1 ? openGame(r.id) : toast(tx('{0} recomps added', r.count));
    }
    if (a === 'get') installRecomp(k, d.el.elements.folder.value.trim(), d);
  });
}
const installRecomp = (k, folder, parent) => dialog({
  title: tx('Install {0}', k.name), w: 480, okText: tx('Install'),
  body: `<p>${tx('Vitrina downloads the file published by {0} on GitHub, checks that it arrived intact and installs it in {1}.', esc(k.repo.split('/')[0]), `<b style="overflow-wrap:anywhere">${esc(folder.replace(/\\+$/, '') + '\\' + k.folder)}</b>`)}</p><p style="margin-top:12px">${tx('To play you need your own copy of {0}. Vitrina doesn’t provide it.', esc(k.game))}</p><p style="color:var(--dim);margin-top:12px">${tx('It’s a program made by fans, not by Vitrina. Install it only if you trust them.')}</p>`,
  ok: () => { act('recompInstall', { repo: k.repo, folder }).then(r => { if (!r?.id) return; k.id = r.id; toast(tx('{0} is installed.', k.name)); if (recompAdd?.form === parent.el) { parent.close(); openGame(r.id); } }); },
});
function catDialog(list) {
  const all = [...new Set(S.games.flatMap(g => g.categories))].sort(cmp);
  dialog({
    title: tx('Categories'), w: 440, body: field('neu', tx('New category'), '', { attr: 'placeholder="' + tx('For example: Co-op') + '"' }) + all.map(c => { const n = list.filter(g => g.categories.includes(c)).length; return `<label class="res"><input type="checkbox" name="c" value="${esc(c)}" ${n === list.length ? 'checked' : ''} ${n && n < list.length ? 'data-mix' : ''}><span>${esc(c)}</span></label>`; }).join(''),
    async ok(f) {
      const ids = list.map(g => g.id), neu = f.elements.neu.value.trim();
      for (const c of $$('[name=c]', f)) { if (c.indeterminate) continue; const n = list.filter(g => g.categories.includes(c.value)).length; if (c.checked && n < list.length) await act('bulk', { ids, addCategory: c.value }); if (!c.checked && n) await act('bulk', { ids, removeCategory: c.value }); }
      if (neu) await act('bulk', { ids, addCategory: neu });
    },
  }).el.querySelectorAll('[data-mix]').forEach(c => c.indeterminate = true);
}
function editGame(g, tab = 'info') {
  const emu = g.source === 'emulator';
  const T = { info: tx('Info'), art: tx('Images'), song: tx('Music'), run: tx('Launch') };
  const img = (k, t, cls = '') => `<div class="art"><span>${t}</span><div class="pv ${cls}" data-pv="${k}"></div><div class="with"><button type="button" class="btn sm" data-img="${k}">${tx('File')}</button><button type="button" class="btn sm" data-url="${k}">${tx('Link')}</button><button type="button" class="btn sm" data-del="${k}">${tx('Remove')}</button></div></div>`;
  const d = dialog({
    title: tx('Edit {0}', g.name), w: 720, closed: () => hush(), extra: `<button type="button" class="btn" data-meta style="margin-right:auto">${ic('wand')}${tx('Find info')}</button>`,
    body: `<div class="seg" style="margin-bottom:18px">${Object.entries(T).map(([k, t]) => `<button type="button" data-tab="${k}">${t}</button>`).join('')}</div>
    <div data-p="info">${field('name', tx('Name'), g.name)}<div class="two">${field('developers', tx('Developer'), g.developers.join(', '))}${field('publishers', tx('Publisher'), g.publishers.join(', '))}${field('genres', tx('Genres, separated by commas'), g.genres.join(', '))}${field('platform', tx('Platform'), g.platform)}${field('releaseDate', tx('Release date (YYYY-MM-DD)'), g.releaseDate)}${field('hours', tx('Hours played'), +(g.playtimeSec / 3600).toFixed(2), { type: 'number', attr: 'min="0" step="any"' })}</div>${field('website', tx('Website'), g.website)}${field('description', tx('Description'), g.description, { area: 5 })}</div>
    <div data-p="art"><div class="arts">${img('cover', tx('Cover'))}${img('hero', tx('Background'))}</div><br>${img('logo', tx('Logo'), 'lg')}</div>
    <div data-p="song"><p>${tx('It plays in full screen when you stay on this game.')}</p><p id="song" style="margin:14px 0" aria-live="polite"></p><div class="chips"><button type="button" class="btn" data-song="pick">${ic('folder')}${tx('Choose a file')}</button><button type="button" class="btn" data-song="hear">${ic('play')}<span>${tx('Listen')}</span></button><button type="button" class="btn" data-song="auto">${tx('Automatic')}</button><button type="button" class="btn" data-song="none">${tx('No music')}</button></div></div>
    <div data-p="run">${emu ? '<p>' + tx('This game opens with its emulator, which you can set up in Settings.') + '</p><br>' : field('launchUri', tx('Launch link'), g.launchUri, { hint: tx('If filled in, it’s used instead of the executable.') }) + field('exe', tx('Executable'), g.exe, { pick: 'exe' }) + field('args', tx('Arguments'), g.args) + field('workDir', tx('Working folder'), g.workDir, { pick: 'folder' }) + field('installDir', tx('Game folder'), g.installDir, { pick: 'folder', hint: tx('Vitrina tracks time by watching the programs in this folder.') }) + sw('admin', g.runAsAdmin, tx('Run as administrator'))}${field('preCommand', tx('Command before playing'), g.preCommand)}${field('postCommand', tx('Command after playing'), g.postCommand)}</div>`,
    async ok(f) {
      const v = vals(f), p = { name: v.name, developers: csv(v.developers), publishers: csv(v.publishers), genres: csv(v.genres), platform: v.platform, releaseDate: v.releaseDate || null, website: v.website, description: v.description, preCommand: v.preCommand, postCommand: v.postCommand };
      if (Math.abs(v.hours * 3600 - g.playtimeSec) > 36) p.playtimeSec = Math.round(v.hours * 3600);
      if (!emu) { for (const k of ['launchUri', 'exe', 'args', 'workDir', 'installDir']) if (v[k] !== (g[k] ?? '')) p[k] = v[k] || null; if (isOn(f, 'admin') !== g.runAsAdmin) p.runAsAdmin = !g.runAsAdmin; }
      return await patch(g, p) ? true : false;
    },
  });
  const el = d.el, show = t => { $$('[data-p]', el).forEach(p => p.hidden = p.dataset.p !== t); $$('[data-tab]', el).forEach(b => { b.classList.toggle('on', b.dataset.tab === t); b.setAttribute('aria-pressed', b.dataset.tab === t); }); };
  const pv = () => { const n = game(g.id); $$('[data-pv]', el).forEach(p => p.innerHTML = n[p.dataset.pv] ? `<img src="${media(n[p.dataset.pv])}" alt="">` : tx('No image')); };
  show(tab); pv();
  // Melodía: cuál suena, de dónde sale y cómo se oye
  let songs = {}, heard = null;
  const hush = () => { heard?.pause(); heard = null; $('[data-song=hear] span', el).textContent = tx('Listen'); };
  const tune = l => {
    if (l) songs = l; hush(); const t = songs[g.id], n = game(g.id);
    $('#song', el).innerHTML = t ? `<b>${esc(t.name)}</b><br>${{ file: tx('Chosen by you'), folder: tx('From your music folder'), steam: tx('From your Steam soundtracks') }[t.from]}` : n.music === 'none' ? tx('This game stays silent.') : n.music ? tx('The file you chose is no longer there.') : S.settings.musicAmbient ? tx('No music of its own. Ambient music plays instead.') : tx('No music of its own.');
    $('[data-song=hear]', el).disabled = !t; $('[data-song=auto]', el).disabled = !n.music; $('[data-song=none]', el).disabled = n.music === 'none';
  };
  act('music').then(tune);
  el.addEventListener('click', async e => {
    const b = e.target.closest('button'); if (!b) return; const s = b.dataset;
    if (s.tab) { show(s.tab); hush(); }
    if (s.song === 'hear') { if (heard) return hush(); heard = new Audio(`music/${g.id}?${Date.now()}`); heard.volume = (S.settings.musicVolume / 100) ** 1.6; heard.onended = heard.onerror = hush; heard.play().catch(() => { hush(); toast(tx('That file can’t be played')); }); $('span', b).textContent = tx('Stop'); }
    else if (s.song) { const r = await act(s.song === 'pick' ? 'musicPick' : 'musicSet', { id: g.id, none: s.song === 'none' }); if (r && r !== true) tune(r); }
    if (s.img) { const src = await act('pickImage'); if (typeof src === 'string') { await act('setImage', { id: g.id, kind: s.img, src }); pv(); } }
    if (s.del) { await act('setImage', { id: g.id, kind: s.del }); pv(); }
    if (s.url) dialog({ title: tx('Image from a link'), w: 480, okText: tx('Use image'), body: field('u', tx('Image address'), '', { attr: 'placeholder="https://"' }), async ok(f) { const r = await act('setImage', { id: g.id, kind: s.url, src: f.elements.u.value.trim() || 'x' }); pv(); return !!r; } });
    if ('meta' in s) { d.close(); metaDialog(game(g.id)); }
  });
}
function metaDialog(g) {
  const d = dialog({ title: tx('Find info'), w: 560, body: field('q', tx('Game name'), g.name) + '<div id="mres"></div>', okText: tx('Search'), cancel: tx('Close'), async ok(f) { await find(f.elements.q.value); return false; } });
  const out = $('#mres', d.el);
  const find = async q => { out.innerHTML = '<p>' + tx('Searching…') + '</p>'; const r = await act('metaSearch', { id: g.id, name: q }); if (!r) return out.innerHTML = ''; const l = r.list; out.innerHTML = (r.note ? `<p style="margin-bottom:8px">${esc(r.note)}</p>` : '') + (l.length ? '<p style="margin-bottom:8px">' + tx('Pick the right game. It will replace the current details and images.') + '</p>' + l.map(c => `<button type="button" class="res" data-app="${esc(c.appId)}">${c.image ? `<img src="${esc(c.image)}" alt="">` : ''}<span>${esc(c.name)}<br><small style="color:var(--dim)">${esc(c.from)}</small></span></button>`).join('') : r.note ? '' : '<p>' + tx('No results. Try another name.') + '</p>'); };
  out.addEventListener('click', async e => { const b = e.target.closest('[data-app]'); if (!b) return; $$('button', out).forEach(x => x.disabled = true); if (await act('metaApply', { id: g.id, appId: b.dataset.app })) { d.close(); toast(tx('Details updated')); } else $$('button', out).forEach(x => x.disabled = false); });
  find(g.name);
}

/* ---------- estadísticas ---------- */
function statsPage() {
  ambient(featured());
  const gs = S.games.filter(g => !g.hidden), total = gs.reduce((a, g) => a + g.playtimeSec, 0), now = new Date(), played = gs.filter(g => g.playtimeSec);
  const days = Array.from({ length: 30 }, (_, i) => ({ d: new Date(now.getFullYear(), now.getMonth(), now.getDate() - 29 + i), s: 0 }));
  const first = days[0].d / 1000, byDay = new Map(days.map(x => [x.d.toDateString(), x]));
  for (const s of S.sessions) { if (s.start < first) continue; const k = byDay.get(new Date(s.start * 1000).toDateString()); if (k) k.s += s.seconds; }
  const max = Math.max(...days.map(x => x.s), 1), month = days.reduce((a, x) => a + x.s, 0), top = [...played].sort((a, b) => b.playtimeSec - a.playtimeSec).slice(0, 10), tm = top[0]?.playtimeSec || 1, sd = d => d.toLocaleDateString(LOC, { day: 'numeric', month: 'long' });
  $('#view').innerHTML = `<div class="page"><h1>${tx('Statistics')}</h1><div class="tiles"><div class="tile"><b>${dur(total)}</b><span>${tx('Total time')}</span></div><div class="tile"><b>${gs.length}</b><span>${tx('Games, {0} installed', gs.filter(g => g.installed).length)}</span></div><div class="tile"><b>${tx('{0}%', gs.length ? Math.round(played.length / gs.length * 100) : 0)}</b><span>${tx('Of the library played')}</span></div><div class="tile"><b>${gs.filter(g => ['beaten', 'completed'].includes(g.status)).length}</b><span>${tx('Games finished')}</span></div></div>
  <div class="panel"><h2>${tx('Last 30 days')}${month ? ': ' + dur(month) : ''}</h2>${month ? `<div class="days" role="img" aria-label="${tx('Play time per day, {0} in total', dur(month))}">${days.map(x => `<div data-tip="${sd(x.d)}: ${dur(x.s)}" data-tip-up><i style="height:${x.s ? Math.max(2, x.s / max * 100) : 0}%"></i></div>`).join('')}</div><div class="axis"><span>${sd(days[0].d)}</span><span>${tx('Most in a day: {0}', dur(max))}</span><span>${tx('Today')}</span></div>` : '<p style="color:var(--dim)">' + tx('Here you’ll see the daily time of the games you open from Vitrina.') + '</p>'}</div>
  ${top.length ? `<div class="panel"><h2>${tx('Most played')}</h2>${top.map(g => `<button class="rank" data-open="${g.id}"><span>${esc(g.name)}</span><div><i style="width:${g.playtimeSec / tm * 100}%"></i></div><span class="num">${dur(g.playtimeSec)}</span></button>`).join('')}</div>` : ''}</div>`;
}
$('#view').addEventListener('click', e => { const o = e.target.closest('[data-open]'); if (o) openGame(o.dataset.open); });

/* ---------- ajustes ---------- */
const ACCENTS = { '#b8a9f6': tx('Iris'), '#5ac8fa': tx('Ice'), '#ff8a5c': tx('Coral'), '#ffd257': tx('Amber'), '#7be0a3': tx('Mint'), '#ff7eb0': tx('Pink'), '#eef2f8': tx('White') };
function settingsPage() {
  const s = S.settings; ambient(featured());
  const range = (k, t, min, max, sub = '') => `<label class="f"><span>${t}</span><input type="range" data-range="${k}" min="${min}" max="${max}" value="${s[k]}">${sub ? `<small>${sub}</small>` : ''}</label>`;
  $('#view').innerHTML = `<div class="page"><h1>${tx('Settings')}</h1>
  <div class="panel"><h2>${tx('Language')}</h2><div class="seg" style="max-width:520px">${[['auto', tx('Same as Windows')], ...Object.entries(LANGS)].map(([k, n]) => `<button data-lang="${k}" class="${(s.language || 'auto') === k ? 'on' : ''}" aria-pressed="${(s.language || 'auto') === k}">${n}</button>`).join('')}</div><small style="display:block;margin-top:10px;color:var(--dim)">${tx('Game details already downloaded keep their language.')}</small></div>
  <div class="panel"><h2>${tx('Appearance')}</h2><div class="f"><span>${tx('Theme')}</span><div class="seg" style="max-width:280px"><button data-theme-set="dark" aria-pressed="${s.theme === 'dark'}" class="${s.theme === 'dark' ? 'on' : ''}">${tx('Dark')}</button><button data-theme-set="light" aria-pressed="${s.theme !== 'dark'}" class="${s.theme === 'light' ? 'on' : ''}">${tx('Light')}</button></div></div>
    <div class="f"><span>${tx('Accent color')}</span><div class="sws">${Object.entries(ACCENTS).map(([c, n]) => `<button data-accent="${c}" style="background:${c}" class="${s.accent === c ? 'on' : ''}" aria-pressed="${s.accent === c}" aria-label="${n}" data-tip="${n}"></button>`).join('')}</div></div>
    <div class="two">${range('refraction', tx('Glass refraction'), 0, 100, tx('At zero you get a simple frosted look, which is lighter.'))}${range('blur', tx('Blur'), 0, 30)}${range('cardSize', tx('Cover size'), 120, 280)}</div>${sw('ambientArt', s.ambientArt, tx('Background follows the game'), tx('Uses the game’s art as ambient light.'))}</div>
  <div class="panel"><h2>${tx('Library')}</h2>${sw('scanOnStart', s.scanOnStart, tx('Look for games when Vitrina opens'))}${sw('importUninstalled', s.importUninstalled, tx('Include games that aren’t installed'), tx('The Steam and Epic ones this PC knows about.'))}${sw('autoMetadata', s.autoMetadata, tx('Look up game info online'), tx('Sends your games’ names to Steam to complete their details and, if they aren’t there, looks them up on Wikipedia, Wikidata, Wikimedia Commons and Libretro. Downloads covers from Epic and itch.io, and asks GitHub about recomps.'))}</div>
  <div class="panel"><h2>${tx('Stores')}</h2>${S.sources.map(x => sw('src:' + x.id, !s.disabledSources.includes(x.id), esc(x.name))).join('')}
    <form id="skey" class="f" style="margin-top:14px"><span>${tx('Steam API key (optional)')}</span><div class="with"><input class="in1" type="password" name="k" aria-label="${tx('Steam API key (optional)')}" autocomplete="off" placeholder="${S.steamKeySet ? tx('Saved and encrypted on this PC') : tx('Paste it here')}"><button class="btn">${tx('Save')}</button>${S.steamKeySet ? '<button type="button" class="btn" data-set="delkey">' + tx('Delete') + '</button>' : ''}</div><small>${tx('Also adds the Steam games you’ve never opened. Get it at steamcommunity.com/dev/apikey.')}</small></form></div>
  <div class="panel"><h2>${tx('Better artwork')}</h2><p>${tx('Games that aren’t on Steam get free images from Libretro, Wikipedia and Wikimedia Commons. With your own SteamGridDB key, which is free, they get better backgrounds and vertical covers.')}</p>
    <form id="gkey" class="f"><span>${tx('SteamGridDB API key (optional)')}</span><div class="with"><input class="in1" type="password" name="k" aria-label="${tx('SteamGridDB API key (optional)')}" autocomplete="off" placeholder="${S.gridKeySet ? tx('Saved and encrypted on this PC') : tx('Paste it here')}"><button class="btn">${tx('Save')}</button>${S.gridKeySet ? '<button type="button" class="btn" data-set="delgrid">' + tx('Delete') + '</button>' : ''}</div><small>${tx('Sign in to SteamGridDB, open Preferences and then API, and copy your key.')}</small></form><button class="btn sm" data-set="getgrid">${tx('Open SteamGridDB')}</button></div>
  <div class="panel" id="emus"><h2>${tx('Emulators')}</h2><p>${tx('Choose the emulator and the folder with your games, and they’ll show up in the library.')}</p>${S.emulators.map(e => `<div class="res"><span><b>${esc(e.name)}</b><br><small style="color:var(--dim)">${e.needsReview ? tx('Needs review.') + ' ' : ''}${esc(e.platform)} ${esc(e.romDir)}</small></span><button class="btn sm" data-emu-scan="${e.id}">${tx('Find games')}</button><button class="btn sm" data-emu="${e.id}">${tx('Edit')}</button></div>`).join('')}<button class="btn" data-emu="" style="margin-top:8px">${ic('plus')}${tx('Add emulator')}</button></div>
  <div class="panel"><h2>${tx('Behavior')}</h2>${sw('minimizeOnLaunch', s.minimizeOnLaunch, tx('Minimize while playing'), tx('The window comes back when you close the game.'))}${sw('closeToTray', s.closeToTray, tx('Keep running in the tray when closed'))}${sw('autostart', S.autostart, tx('Start with Windows'), tx('Starts in the tray.'))}${sw('startFullscreen', s.startFullscreen, tx('Open in full screen'), tx('The mode made for controllers and TVs.'))}</div>
  <div class="panel"><h2>${tx('Controller')}</h2><div class="f"><span>${tx('Buttons shown')}</span><div class="seg" style="max-width:520px">${[['auto', tx('Automatic')], ...Object.entries(PADS).map(([k, l]) => [k, l.name])].map(([k, n]) => `<button data-pad="${k}" class="${pads.choice === k ? 'on' : ''}" aria-pressed="${pads.choice === k}">${n}</button>`).join('')}</div><small>${tx('On automatic they match the last controller you used. Choose them yourself if your controller poses as another one, as can happen with Steam Input or DS4Windows.')}</small></div><div id="padinfo">${pads.panel()}</div></div>
  <div class="panel"><h2>${tx('Music in full screen')}</h2><p>${tx('Stay on a game and its music starts. Vitrina only uses files on your PC: the one you choose in Edit, your music folder and your Steam soundtracks.')}</p>
    ${sw('bigMusic', s.bigMusic, tx('Play music'))}${sw('musicAmbient', s.musicAmbient, tx('Ambient music'), tx('For games with no music of their own, chosen by genre.'))}
    <div style="margin-top:12px">${range('musicVolume', tx('Volume'), 0, 100)}</div>
    <div class="f"><span>${tx('Music folder')}</span><div class="chips"><button class="btn" data-set="musicdir">${s.musicFolder ? tx('Change') : tx('Choose')}</button>${s.musicFolder ? `<button class="btn" data-set="nomusicdir">${tx('Remove')}</button>` : ''}</div><small>${s.musicFolder ? esc(s.musicFolder) : tx('Name each file, or a folder with several, like its game.')}</small></div></div>
  <div class="panel"><h2>${tx('Your data')}</h2><p>${tx('Everything is stored in {0}', esc(S.dataDir))}</p><div class="chips"><button class="btn" data-set="export">${tx('Save a backup')}</button><button class="btn" data-set="restore">${tx('Restore a backup')}</button>${S.ignored ? '<button class="btn" data-set="ignored">' + tx('Bring back removed games') + '</button>' : ''}</div></div>
  <div class="panel"><h2>${tx('Shortcuts')}</h2><div class="keys"><kbd>Ctrl F</kbd><span>${tx('Search')}</span><kbd>Ctrl N</kbd><span>${tx('Add a game')}</span><kbd>F5</kbd><span>${tx('Refresh library')}</span><kbd>F11</kbd><span>${tx('Full screen')}</span><kbd>${tx('Ctrl click')}</kbd><span>${tx('Select several games')}</span><kbd>M</kbd><span>${tx('Music on or off, in full screen')}</span><kbd data-combo>${pads.combo}</kbd><span>${tx('Full screen from the controller')}</span></div></div>
  <div class="panel"><h2>${tx('About Vitrina')}</h2><div class="about"><img src="logo.png" alt=""><div><b>Vitrina</b>${tx('Version {0}', esc(S.version))}</div></div>${sw('checkUpdates', updatesOn(), tx('Look for new versions of Vitrina'), tx('Asks GitHub when Vitrina opens. Nothing about you or your games is sent.'))}<div class="chips" style="margin:8px 0 14px">${S.news ? `<button class="btn pri" data-set="selfupdate">${tx('Update to {0}', esc(S.news.version))}</button>` : `<button class="btn" data-set="selfcheck">${tx('Look for updates')}</button>`}<button class="btn" data-set="setup">${tx('Repeat the initial setup')}</button><button class="btn" data-set="report">${tx('Report a problem')}</button></div><p>Copyright © 2026 pablolaya_.<br>${tx('Free software under the GPL-3.0 license: you can use, study, modify and share it, always under the same license. It comes with no warranty.')}</p><p>${tx('It’s an independent project, not affiliated with Valve or any other store. Trademarks and covers belong to their owners.')}</p><div class="chips">${Object.entries(LEGAL).map(([k, t]) => `<button class="btn" data-legal="${k}">${t}</button>`).join('')}</div></div></div>`;
}
$('#view').addEventListener('sw', async e => {
  const { k, on } = e.detail;
  if (k === 'autostart') { S.autostart = await act('setAutostart', { on }) === true && on; return; }
  if (k.startsWith('src:')) { const id = k.slice(4), l = S.settings.disabledSources.filter(x => x !== id); if (!on) l.push(id); return setting({ disabledSources: l }); }
  setting({ [k]: on }); if (k === 'ambientArt') ambient(featured());
});
const saveRange = debounce(p => setting(p), 120);
$('#view').addEventListener('input', e => { const k = e.target.dataset.range; if (k) saveRange({ [k]: +e.target.value }); });
$('#view').addEventListener('submit', async e => { e.preventDefault(); if (!['skey', 'gkey'].includes(e.target.id)) return; const key = e.target.elements.k.value.trim(); if (!key) return;
  if (e.target.id === 'gkey') { if (await act('setGridKey', { key })) { S.gridKeySet = true; keepScroll(render); toast(tx('Key saved. Looking for your recomps’ images…')); } return; }
  if (await act('setSteamKey', { key })) { S.steamKeySet = true; keepScroll(render); toast(tx('Key saved. Refresh the library to use it.')); } });
$('#view').addEventListener('click', async e => {
  if (ui.route !== 'settings') return;
  const b = e.target.closest('button'); if (!b) return; const d = b.dataset;
  if (d.themeSet) { setting({ theme: d.themeSet }); keepScroll(render); }
  if (d.accent) { setting({ accent: d.accent }); keepScroll(render); }
  if (d.lang) setLanguage(d.lang);
  if (d.pad) { setting({ padLayout: d.pad }); keepScroll(render); }
  if ('emu' in d) emuDialog(S.emulators.find(x => x.id === d.emu));
  if (d.emuScan) scanEmu(d.emuScan);
  if (d.set === 'delkey') { await act('setSteamKey', { key: '' }); S.steamKeySet = false; keepScroll(render); }
  if (d.set === 'delgrid') { await act('setGridKey', { key: '' }); S.gridKeySet = false; keepScroll(render); }
  if (d.set === 'selfupdate') updateSelf();
  if (d.set === 'setup') setup.open();
  if (d.set === 'report') report();
  if (d.set === 'selfcheck') { const r = await act('selfCheck'); if (r === true) toast(tx('You already have the latest version.')); else if (r) updateSelf(); }
  if (d.set === 'getgrid') act('openWeb', { url: 'https://www.steamgriddb.com/profile/preferences/api' });
  if (d.set === 'export') { const f = await act('export'); if (typeof f === 'string') toast(tx('Backup saved to {0}', f)); }
  if (d.set === 'restore') confirmBox(tx('Restore a backup?'), tx('It replaces your current library and settings with the ones in the backup.'), tx('Choose backup'), async () => { const n = await act('restore'); if (n?.games) { S = n; applyLook(); go('library'); const k = S.games.filter(pending_).length; if (n.musicLost) toast(n.musicLost === 1 ? tx('The music of 1 game isn’t in the backup. Choose it again in Edit.') : tx('The music of {0} games isn’t in the backup. Choose it again in Edit.', n.musicLost)); toast(!k ? tx('Backup restored') : k === 1 ? tx('Backup restored. For your safety, you’ll review 1 game the first time you open it.') : tx('Backup restored. For your safety, you’ll review {0} games the first time you open them.', k)); act('scan'); } });
  if (d.set === 'musicdir' || d.set === 'nomusicdir') {
    const r = await act('musicFolder', { clear: d.set === 'nomusicdir' }); if (!r?.folder && d.set === 'musicdir') return;
    S.settings.musicFolder = r?.folder || null; keepScroll(render);
    if (r?.folder) toast(!r.count ? tx('No file there is named like a game in your library') : r.count === 1 ? tx('Music found for 1 game') : tx('Music found for {0} games', r.count));
  }
  if (d.set === 'ignored') { await act('restoreIgnored'); S.ignored = 0; keepScroll(render); act('scan'); }
});
const EMUS = { 'RetroArch': ['', '-L "cores\\core_name.dll" "{rom}"', ''], 'Dolphin': [tx('GameCube and Wii'), '-b -e "{rom}"', 'iso, rvz, wbfs, gcz, ciso'], 'PCSX2': ['PlayStation 2', '-fullscreen -- "{rom}"', 'iso, chd, cso'], 'DuckStation': ['PlayStation', '-fullscreen -- "{rom}"', 'cue, chd, pbp, iso'], 'PPSSPP': ['PSP', '--fullscreen "{rom}"', 'iso, cso, pbp'], 'RPCS3': ['PlayStation 3', '--no-gui "{rom}"', 'bin'], 'mGBA': ['Game Boy Advance', '-f "{rom}"', 'gba, gb, gbc'], 'melonDS': ['Nintendo DS', '-f "{rom}"', 'nds'], 'Cemu': ['Wii U', '-f -g "{rom}"', 'wud, wux, rpx, wua'], [tx('Other')]: ['', '"{rom}"', ''] };
const scanEmu = async id => { const n = await act('scanEmulator', { id }); if (n !== null) toast(n === true || !n ? tx('No new games') : tx('Games added: {0}', n)); };
function emuDialog(e) {
  const x = e ?? { args: '"{rom}"' };
  const d = dialog({
    title: e ? tx('Edit emulator') : tx('Add emulator'), w: 600, extra: e ? '<button type="button" class="btn danger" data-rm style="margin-right:auto">' + tx('Remove') + '</button>' : '',
    body: (e ? '' : `<label class="f"><span>${tx('Emulator')}</span><select name="pre">${Object.keys(EMUS).reverse().map(k => `<option>${k}</option>`).join('')}</select></label>`) + `<div class="two">${field('name', tx('Name'), x.name)}${field('platform', tx('Console'), x.platform)}</div>` + field('exe', tx('Emulator executable'), x.exe, { pick: 'exe' }) + field('romDir', tx('Games folder'), x.romDir, { pick: 'folder' }) + field('extensions', tx('Extensions, separated by commas'), x.extensions, { attr: 'placeholder="iso, chd"' }) + field('args', tx('Arguments'), x.args, { hint: tx('{rom} is replaced with the game file.') }),
    async ok(f) { const v = vals(f); delete v.pre; const r = await act('saveEmulator', { emulator: { ...v, id: e?.id ?? '' } }); if (!r) return false; const i = S.emulators.findIndex(q => q.id === r.id); i < 0 ? S.emulators.push(r) : S.emulators[i] = r; keepScroll(render); if (r.romDir) scanEmu(r.id); },
  });
  d.el.addEventListener('change', v => { if (v.target.name !== 'pre') return; const n = v.target.value, p = EMUS[n], q = d.el.elements; q.name.value = n === tx('Other') ? '' : n; [q.platform.value, q.args.value, q.extensions.value] = p; });
  $('[data-rm]', d.el)?.addEventListener('click', () => confirmBox(tx('Remove {0}?', e.name), tx('Its games are removed from Vitrina too. Your files aren’t touched.'), tx('Remove'), async () => { const l = await act('deleteEmulator', { id: e.id }); if (l) { S.emulators = Array.isArray(l) ? l : []; d.close(); keepScroll(render); } }));
}

/* ---------- idioma, bienvenida y textos legales ---------- */
const LANGS = { en: 'English', es: 'Español' };
// Los textos se cargan con la página: si cambia el idioma, se vuelve a cargar en la misma sección
async function setLanguage(language) {
  if (!await act('saveSettings', { language })) return;
  S.settings.language = language;
  if ((LANGS[language] ? language : S.systemLanguage) === LANG) return ui.route === 'settings' && keepScroll(render);
  sessionStorage.route = ui.route === 'settings' ? 'settings' : ''; location.reload();
  return new Promise(() => {}); // nada más hasta que se recargue
}
/* Primera vez que se abre. El título y el botón van en los dos idiomas porque aún no se sabe cuál se entiende. Si se cierra sin elegir, vale el de Windows. */
function chooseLanguage() {
  return new Promise(ok => {
    let pick = 'auto';
    const d = dialog({
      title: 'Choose your language · Elige tu idioma', w: 520, okText: 'Continue · Continuar', cancel: '', closed: () => setLanguage(pick).then(ok),
      body: `<div class="hello"><img src="logo.png" alt=""></div><div class="langs" role="radiogroup" aria-label="Language · Idioma">${[['auto', tx('Same as Windows ({0})', LANGS[S.systemLanguage])], ...Object.entries(LANGS)].map(([k, n]) => `<label class="res"><input type="radio" name="l" value="${k}" ${k === 'auto' ? 'checked autofocus' : ''}><span ${LANGS[k] ? `lang="${k}"` : ''}>${n}</span></label>`).join('')}</div><p style="margin-top:14px">${tx('You can change it anytime in Settings.')}</p>`,
      ok(f) { pick = f.elements.l.value; },
    });
    $('footer [data-x]', d.el).remove();
  });
}
const LEGAL = { licencia: tx('GPL-3.0 license'), privacidad: tx('Privacy'), avisos: tx('Third-party notices') };
async function legal(name) {
  const t = await act('legal', { name }); if (typeof t !== 'string') return;
  dialog({ title: LEGAL[name], w: 820, body: name === 'privacidad'
    ? `<div class="legal">${t.split(/\r?\n/).slice(1).map(l => l.startsWith('## ') ? `<h3>${esc(l.slice(3))}</h3>` : l.startsWith('- ') ? `<p class="li">${esc(l.slice(2))}</p>` : l.trim() ? `<p>${esc(l)}</p>` : '').join('')}</div>`
    : `<pre class="legal" tabindex="0">${esc(t)}</pre>` });
}
document.addEventListener('click', e => { const n = e.target.closest('[data-legal]')?.dataset.legal; if (n) legal(n); });
/* ---------- versión nueva de Vitrina ---------- */
const updatesOn = () => S.settings.checkUpdates ?? S.settings.autoMetadata;
function updateSelf() {
  const n = S.news; if (!n) return;
  if (!n.can) return dialog({
    title: tx('Vitrina {0} is available', n.version), w: 480, okText: tx('Open GitHub'),
    body: `<p>${tx('This copy of Vitrina can’t update itself. Download the new version from GitHub.')}</p>`, ok: () => { act('openWeb', { url: n.page }); },
  });
  let busy = false;
  const d = dialog({
    title: tx('Vitrina {0} is available', n.version), w: 500, okText: tx('Update'), cancel: tx('Cancel'),
    extra: `<button type="button" class="btn" data-news style="margin-right:auto">${tx('What’s new')}</button>`,
    body: `<p>${tx('You have version {0}. Vitrina downloads the installer from GitHub, checks that it arrived intact and closes to install it. It opens again when it’s done.', esc(S.version))}</p><p style="color:var(--dim);margin-top:12px">${tx('Your library, your notes and your settings stay as they are.')}</p>`,
    closed: () => { selfBar = null; if (busy) act('selfCancel'); },
    async ok(f) {
      busy = true; $('.body', f).innerHTML = `<p style="margin-bottom:10px"></p><div class="prog" role="progressbar" aria-valuemin="0" aria-valuemax="100" aria-label="${tx('Update')}"><i></i></div>`;
      selfBar = f; selfProgress({ done: 0, total: 0 });
      await act('selfUpdate'); busy = false;
    },
  });
  $('[data-news]', d.el).onclick = () => act('openWeb', { url: n.page });
}
/* Vitrina no envía el informe: se enseña entero, se puede cambiar y lo pega el usuario */
async function report() {
  const r = await act('report'); if (!r?.text) return;
  const copy = async () => await act('reportCopy', { text: $('[name=report]', d.el).value }) !== null;
  const d = dialog({
    title: tx('Report a problem'), w: 720, okText: tx('Copy and open GitHub'), cancel: tx('Close'),
    extra: `<button type="button" class="btn" data-copy style="margin-right:auto">${tx('Copy')}</button>`,
    body: `<p>${tx('This report helps find the problem. Vitrina doesn’t send it anywhere: you copy it and paste it yourself.')}</p><p style="color:var(--dim);margin:10px 0 14px">${tx('Game names, folders, your Windows user name and your keys are removed. Even so, read it before you share it, because GitHub is public. You can change or delete whatever you want.')}</p><textarea name="report" class="report" spellcheck="false" aria-label="${tx('Report')}">${esc(r.text)}</textarea><p style="color:var(--dim);margin-top:12px">${tx('On GitHub you need an account. Describe what happened and paste the report in the last box.')}</p>`,
    async ok() { if (!await copy()) return false; act('openWeb', { url: r.url }); toast(tx('Report copied. Paste it on GitHub.')); },
  });
  $('[data-copy]', d.el).onclick = async () => { if (await copy()) toast(tx('Report copied.')); };
}
let selfBar = null;
function selfProgress({ done, total }) {
  if (!selfBar) return; const pct = total ? Math.floor(done / total * 100) : 0, bar = $('.prog', selfBar);
  $('.body p', selfBar).textContent = pct === 100 ? tx('Closing to install…') : tx('Downloading… {0}% of {1}', pct, size(total) || '0 MB');
  bar.setAttribute('aria-valuenow', pct); bar.firstChild.style.width = pct + '%';
}

