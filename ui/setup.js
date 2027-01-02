/* Vitrina - Copyright (C) 2026 pablolaya_
   SPDX-License-Identifier: GPL-3.0-only */
'use strict';
/* Configuración inicial: a pantalla completa dentro de la ventana, con música, y manejable con ratón, teclado o mando.
   Hasta que se pulsa «Empezar» en el penúltimo paso no se buscan juegos ni se consulta nada en internet. */

/* ---------- sonido ---------- */
// La música es «Bossa Nova», de Joth (CC0). Los efectos se generan al momento, en el tono de la canción.
const sound = (() => {
  const KEY = 55, VOLUME = .3; // sol
  const SCALE = [0, 2, 4, 7, 9, 12, 14, 16, 19, 21, 24];
  let ctx = null, out, song, fx, an, bins, src = null, began = 0, from = 0, muted = false;
  const visible = () => document.visibilityState === 'visible';
  const wake = () => { if (ctx && visible() && ctx.state === 'suspended') ctx.resume().catch(() => {}); };
  function ramp(p, v, s) { const t = ctx.currentTime; p.cancelScheduledValues(t); p.setValueAtTime(p.value, t); p.linearRampToValueAtTime(v, t + s); }
  function note(step, at = 0, len = .22, vol = .16, type = 'sine') {
    if (!ctx || ctx.state !== 'running' || muted) return;
    const t = ctx.currentTime + at, f = 440 * 2 ** ((KEY + 12 + step - 69) / 12), g = ctx.createGain();
    g.gain.setValueAtTime(0, t); g.gain.linearRampToValueAtTime(vol, t + .006); g.gain.exponentialRampToValueAtTime(.0001, t + len); g.connect(fx);
    // Una segunda voz aguda y corta da el golpe de cristal
    for (const [k, v, n] of [[1, type, len], ['glass', 'sine', .05]]) {
      const o = ctx.createOscillator(); o.type = v; o.frequency.value = k === 1 ? f : f * 4;
      if (k === 1) o.connect(g); else { const q = ctx.createGain(); q.gain.value = .25; o.connect(q); q.connect(g); }
      o.start(t); o.stop(t + n + .02);
    }
  }
  return {
    get muted() { return muted; },
    get at() { if (!src) return 0; return (from + ctx.currentTime - began) % src.buffer.duration; },
    async start(at = 0, mute = false) {
      muted = mute;
      try {
        ctx = new AudioContext(); const mine = ctx;
        out = ctx.createGain(); out.gain.value = muted ? 0 : 1; out.connect(ctx.destination);
        an = ctx.createAnalyser(); an.fftSize = 512; an.smoothingTimeConstant = .78; bins = new Uint8Array(an.frequencyBinCount);
        song = ctx.createGain(); song.gain.value = 0; song.connect(an); song.connect(out);
        fx = ctx.createGain(); fx.connect(out);
        if (!visible()) ctx.suspend();
        const buf = await ctx.decodeAudioData(await (await fetch('setup.mp3')).arrayBuffer());
        if (ctx !== mine) return;
        src = ctx.createBufferSource(); src.buffer = buf; src.loop = true;
        src.connect(song); from = at; began = ctx.currentTime; src.start(0, at); ramp(song.gain, VOLUME, at ? .5 : 1.6);
      } catch (e) { console.warn(e); } // sin tarjeta de sonido, la configuración sigue igual
    },
    fade(s) { if (ctx) ramp(song.gain, 0, s); },
    stop(s = 1.4) { const c = ctx; if (!c) return; this.fade(s); ctx = src = null; setTimeout(() => c.close(), s * 1000 + 900); },
    mute(on) { muted = on; if (ctx) ramp(out.gain, on ? 0 : 1, .25); },
    see() { if (ctx) visible() ? wake() : ctx.suspend(); }, wake,
    // Fuerza de los graves, de 0 a 1
    level() { if (!src || muted) return 0; an.getByteFrequencyData(bins); return (bins[1] + bins[2] + bins[3]) / 765; },
    move() { note(SCALE[3], 0, .09, .05); }, pick() { note(SCALE[2], 0, .16, .11); note(SCALE[5], .06, .26, .12); },
    off() { note(SCALE[4], 0, .14, .1); note(SCALE[2], .06, .2, .09); },
    next() { [2, 3, 5].forEach((s, i) => note(SCALE[s], i * .055, .3, .12, 'triangle')); }, back() { [3, 1, 0].forEach((s, i) => note(SCALE[s], i * .055, .24, .1, 'triangle')); },
    pop(i) { note(SCALE[i % SCALE.length], 0, .34, .1, 'triangle'); },
    done() { [0, 2, 3, 5, 7, 8, 10].forEach((s, i) => note(SCALE[s], i * .07, 1.1, .1, 'triangle')); },
  };
})();

/* ---------- pasos ---------- */
const setup = (() => {
  const el = $('#setup');
  const STEPS = ['lang', 'look', 'pad', 'stores', 'online', 'find'];
  let on = false, i = 0, byPad = false, byKey = false, pick = 'auto', net = null, raf = 0, shown = new Map(), count = 0, scanned = false, leaving = false, began = 0, stale = false;
  const name = () => STEPS[i], page = () => $('.step:not(.out)', el);

  const tile = (k, v, on, body, cls = '', attr = '') => `<button class="stile glass ${cls} ${on ? 'on' : ''}" data-glass="26" data-${k}="${v}" aria-pressed="${!!on}" ${attr}>${body}<i class="tick">${ic('check')}</i></button>`;
  const head = (t, p) => `<h1>${t}</h1><p class="lead">${p}</p>`;
  // Fotos reales; en cada una, dónde caen los cuatro botones (abajo, derecha, izquierda y arriba), en %
  const PICS = {
    nintendo: ['Nintendo Switch', 520 / 421, [[80.4, 33.7], [90, 30.2], [74.6, 25.4], [83.8, 20]]],
    xbox: ['Xbox', 520 / 478, [[70.8, 23.8], [73.1, 15.7], [61.7, 19.2], [64.6, 10.3]]],
    playstation: ['PlayStation', 520 / 454, [[81.5, 43.8], [91.5, 40.5], [78.5, 34.1], [88.5, 31.1]]],
  };
  const padOn = k => (pads.choice !== 'auto' || !!pads.now) && pads.kindOf(pads.now) === k;
  const pic = (k, [n, r, at]) => tile('pad', k, padOn(k), `<span class="padpic" style="aspect-ratio:${r}"><img src="pad-${k}.png" alt="" draggable="false">${at.map(([x, y], b) => `<i class="hit b${b}" style="left:${x}%;top:${y}%"></i>`).join('')}</span><b>${n}</b>`, 'pad');

  const VIEWS = {
    // Aún no se sabe qué idioma se entiende: va en los dos
    lang: () => `<img class="hi" src="logo.png" alt="Vitrina"><h1>Hello · Hola</h1><p class="lead">Choose your language · Elige tu idioma</p>
      <div class="tiles3">${[['auto', tx('Same as Windows'), LANGS[S.systemLanguage]], ['en', 'English', 'Inglés'], ['es', 'Español', 'Spanish']].map(([k, t, s]) => tile('lang', k, pick === k, `<b ${LANGS[k] ? `lang="${k}"` : ''}>${t}</b><small>${s}</small>`, '', pick === k ? 'data-first' : '')).join('')}</div>`,
    look: () => `${head(tx('Make it yours'), tx('Vitrina changes as you choose.'))}
      <div class="tiles2">${[['light', tx('Light')], ['dark', tx('Dark')]].map(([k, t]) => tile('theme-set', k, S.settings.theme === k, `<span class="mini ${k}"><i></i><u></u><u></u><u></u><u></u><u></u><u></u></span><b>${t}</b>`, 'pic')).join('')}</div>
      <div class="sws" role="group" aria-label="${tx('Accent color')}">${Object.entries(ACCENTS).map(([c, n]) => `<button data-accent="${c}" style="background:${c}" class="${S.settings.accent === c ? 'on' : ''}" aria-pressed="${S.settings.accent === c}" aria-label="${n}" data-tip="${n}"></button>`).join('')}</div>`,
    pad: () => `${head(tx('Playing with a controller?'), tx('You can use Vitrina with one, and do this setup with it too. If you don’t have one, just continue.'))}
      <div class="tiles3 pads">${Object.entries(PICS).map(([k, p]) => pic(k, p)).join('')}</div>
      <div class="card1 glass" data-glass="32"><div id="setpad">${pads.panel()}</div>
      ${sw('padAuto', pads.choice === 'auto', tx('Detect the controller'), tx('Button names change with the one you’re using. Turn this off to always use the same ones.'))}${sw('startFullscreen', S.settings.startFullscreen, tx('Open in full screen'), tx('The mode made for controllers and TVs.'))}</div>`,
    stores: () => `${head(tx('Where do you play?'), tx('Vitrina will look for games from the ones you leave on. It only reads what’s already on this PC.'))}
      <div class="stores">${S.sources.map(s => { const y = !S.settings.disabledSources.includes(s.id); return tile('store', s.id, y, `${ic(s.id === 'recomp' ? 'chip' : 'store')}<b>${esc(s.name)}</b>`, 'row1'); }).join('')}</div>`,
    online: () => `${head(tx('Your library, your choice'), tx('Your library and play time are stored only on this PC.'))}
      <div class="card1 glass" data-glass="32">${sw('online', net.online, tx('Look up game info online'), tx('Sends your games’ names to Steam to get descriptions and images. From Epic and itch.io it only downloads covers. For your emulated games and recomps, it gets details and images from Wikipedia, Wikidata, Wikimedia Commons and Libretro, and asks GitHub about new recomp versions.'))}${sw('updates', net.updates, tx('Look for new versions of Vitrina'), tx('Asks GitHub when Vitrina opens. Nothing about you or your games is sent.'))}</div>
      <p class="fine">${tx('You can change this anytime in Settings. Vitrina is free software under the GPL-3.0 license and comes with no warranty.')}</p>
      <div class="chips"><button class="chip" data-legal="privacidad">${tx('Privacy')}</button><button class="chip" data-legal="licencia">${tx('License')}</button></div>`,
    find: () => `<h1 id="foundh"></h1><p class="lead" id="foundp"></p><div class="found" id="found"></div>`,
  };

  const glyph = (k, t) => byPad ? pads.key(k) : byKey ? `<b class="k">${t}</b>` : '';
  function bars() {
    const L = pads.layout, last = name() === 'find';
    $('.dots', el).innerHTML = STEPS.map((_, k) => `<i class="${k === i ? 'on' : k < i ? 'was' : ''}"></i>`).join('');
    $('.dots', el).setAttribute('aria-label', tx('Step {0} of {1}', i + 1, STEPS.length));
    $('[data-s=back]', el).innerHTML = glyph(L.back, 'Esc') + (i ? tx('Back') : ''); $('[data-s=back]', el).style.visibility = i && !last ? '' : 'hidden';
    $('[data-s=next]', el).innerHTML = (i ? name() === 'online' ? tx('Get started') : last ? tx('Open Vitrina') : tx('Next') : 'Next · Siguiente') + glyph(L.ok, 'Enter');
    $('[data-s=later]', el).hidden = last; $('[data-s=later]', el).textContent = S.settings.welcomeDone ? tx('Close') : tx('Set up later');
    const m = $('[data-s=mute]', el); m.classList.toggle('mute', sound.muted); m.setAttribute('aria-pressed', sound.muted); m.setAttribute('aria-label', tx('Mute')); m.dataset.tip = sound.muted ? tx('Turn sound on') : tx('Mute');
  }

  // El paso que se va sale por un lado y el nuevo entra por el otro, en cascada
  function show(dir) {
    const old = page(), box = $('.stage', el), s = document.createElement('section');
    s.className = 'step s-' + name(); s.innerHTML = VIEWS[name()]();
    if (old) {
      old.classList.add('out'); old.inert = true;
      const a = motion.run(old, [{ opacity: 1, transform: 'none' }, { opacity: 0, transform: `translateX(${-dir * 130}px) scale(.94)` }], 300, { easing: 'cubic-bezier(.4,0,.8,.4)', fill: 'forwards' });
      if (a) a.onfinish = a.oncancel = () => old.remove(); else old.remove();
    }
    box.append(s); box.scrollTop = 0;
    const kids = [...s.children].flatMap(c => c.matches('.tiles2,.tiles3,.stores') ? [...c.children] : [c]);
    kids.forEach((c, k) => motion.run(c, [{ opacity: 0, transform: `translate(${dir * 90}px,${dir ? 0 : 34}px) scale(.94)` }, { opacity: 1, transform: 'none' }], 760, { easing: motion.SOFT, delay: (old ? 110 : 260) + k * 42 }));
    $('.sky', el).style.setProperty('--step', i); bars();
    const f = $('[data-first]', s) ?? $('[data-s=next]', el); f.focus({ focusVisible: byPad || byKey, preventScroll: true });
    if (name() === 'find') { shown = new Map(); count = 0; update(); }
  }
  function go(n) { if (n < 0 || n >= STEPS.length) return; const d = Math.sign(n - i); i = n; d > 0 ? sound.next() : sound.back(); show(d); }

  async function next() {
    if (leaving) return;
    if (name() === 'lang') {
      if ((S.settings.language || '') !== pick) {
        // Si cambia el idioma la página se vuelve a cargar: la música sigue por donde iba
        if ((LANGS[pick] ? pick : S.systemLanguage) !== LANG) { leaving = true; sound.next(); sound.fade(.22); motion.run($('.stage', el), [{ opacity: 1 }, { opacity: 0 }], 240, { fill: 'forwards' }); await new Promise(r => setTimeout(r, 240)); sessionStorage.setup = JSON.stringify({ step: 1, at: sound.at, mute: sound.muted }); }
        await setLanguage(pick); leaving = false; sessionStorage.removeItem('setup');
      }
      return go(1);
    }
    if (name() === 'online') {
      const p = { welcomeDone: true, autoMetadata: net.online, checkUpdates: net.updates };
      leaving = true; const ok = await act('saveSettings', p); leaving = false; if (!ok) return;
      Object.assign(S.settings, p); scanned = false; began = performance.now();
      go(i + 1); if (net.updates) call('selfCheck').catch(() => {});
      await act('scan');
      // Aunque termine al momento, se deja ver un instante
      setTimeout(() => { scanned = true; if (on && name() === 'find') update(); }, Math.max(0, 1500 - performance.now() + began));
      return;
    }
    if (name() === 'find') return finish();
    go(i + 1);
  }

  /* ---------- juegos encontrados ---------- */
  function update() {
    if (!on || name() !== 'find') return;
    const box = $('#found', el), l = S.games.filter(g => !g.hidden), n = l.length, done = scanned && !ui.scanning;
    const room = innerHeight < 700 ? 7 : 14, best = [...l].sort((a, b) => !!b.cover - !!a.cover || b.installed - a.installed || b.lastPlayed - a.lastPlayed).slice(0, room);
    for (const g of best) {
      const old = shown.get(g.id), html = art(g).replace('loading="lazy" ', '');
      if (old) { if (old.html !== html) { old.html = html; old.n.innerHTML = html; } continue; }
      if (shown.size >= room) continue;
      const k = shown.size, c = document.createElement('div'); c.className = 'cover'; c.innerHTML = html; box.append(c); shown.set(g.id, { n: c, html });
      motion.run(c, [{ opacity: 0, transform: 'translateY(40px) scale(.5)' }, { opacity: 1, transform: 'none' }], 820, { easing: motion.SOFT, delay: k * 75 });
      setTimeout(() => on && sound.pop(k), k * 75);
    }
    $('#foundh', el).textContent = !done ? tx('Looking for your games…') : n ? tx('All set!') : tx('Vitrina is ready');
    $('#foundp', el).textContent = n ? n === 1 ? tx('1 game in your library') : tx('{0} games in your library', n) : done ? tx('No games were found on this PC yet. You can add yours with the + button.') : tx('Checking the stores on this PC.');
    page().classList.toggle('busy', !done);
    if (done && !count) setTimeout(() => { if (on && stale) library(); }, 2000);
    if (done && !count) { count = 1; sound.done(); motion.pop($('#foundh', el)); }
  }

  /* ---------- abrir y cerrar ---------- */
  // La biblioteca no se ve durante la configuración: se redibuja de una vez, en un momento tranquilo
  function news(apply) { apply(); stale = true; update(); }
  function library() {
    stale = false; side(); top_(); keepScroll(render);
    // Lo que queda tapado del todo no se llega a pintar: así está listo antes de la transición
    el.style.opacity = .99; setTimeout(() => { if (on) el.style.opacity = ''; }, 400);
  }
  const others = () => [...document.body.children].filter(c => c !== el && !['modal', 'toasts', 'tip', 'pop', 'ghosts', 'defs'].includes(c.id) && c.tagName !== 'SCRIPT');
  function sky() {
    // Azulejos de cristal a tres profundidades, siempre en el mismo sitio
    let seed = 7; const r = (a, b) => { seed = seed * 16807 % 2147483647; return a + seed / 2147483647 * (b - a); };
    return [0, 1, 2].map(z => `<div class="lay z${z}">${Array.from({ length: [9, 7, 5][z] }, (_, k) => { const n = [9, 7, 5][z]; return `<i style="left:${((k + r(.1, .9)) / n * 112 - 6).toFixed(1)}%;top:${r(-4, 92).toFixed(1)}%;--s:${Math.round(r([46, 84, 140][z], [80, 130, 210][z]))}px;--t:${r(14, 30).toFixed(1)}s;--d:${-Math.round(r(0, 30))}s;--y:${Math.round(r(-46, -18) * (z + 1) * .8)}px;--r:${r(-14, 14).toFixed(1)}deg"></i>`; }).join('')}</div>`).join('');
  }
  function beat() {
    if (!on) return; raf = requestAnimationFrame(beat);
    const v = sound.level(), a = $('.aura', el); a.style.opacity = (.45 + v * .55).toFixed(3); a.style.transform = `scale(${(1 + v * .16).toFixed(4)})`;
    const h = $('.step:not(.out) .hi', el); if (h) h.style.scale = (1 + v * .045).toFixed(4);
  }
  function open() {
    if (on) return; on = true; leaving = false; for (const k in PICS) { const m = new Image(); m.src = `pad-${k}.png`; m.decode().catch(() => {}); } byPad = byKey = false; closePop();
    let back = null; try { back = JSON.parse(sessionStorage.setup ?? 'null'); } catch { } sessionStorage.removeItem('setup');
    i = back?.step ?? 0; pick = S.settings.language || 'auto';
    net = { online: S.settings.autoMetadata, updates: S.settings.checkUpdates ?? true };
    el.hidden = false; others().forEach(c => { c.inert = true; });
    el.innerHTML = `<div class="sky" aria-hidden="true">${sky()}</div><div class="aura" aria-hidden="true"></div>
      <header><div class="dots glass" data-glass="17" role="img"></div><span class="gap"></span><button class="btn quiet" data-s="later"></button>
        <div class="pill glass" data-glass="23"><button class="ib" data-s="mute"><svg class="i" viewBox="0 0 24 24"><path d="M4 9.500v5h3.500L12 18.500v-13L7.500 9.500z"/><path class="w" d="M15.5 9a4.200 4.200 0 0 1 0 6M18 6.500a7.800 7.800 0 0 1 0 11"/><path class="no" d="M16 9.500l5 5M21 9.500l-5 5"/></svg></button><button class="ib" data-s="minimize" aria-label="${tx('Minimize')}">${ic('min')}</button><button class="ib" data-s="maximize" aria-label="${tx('Maximize')}">${ic('max')}</button><button class="ib x" data-s="close" aria-label="${tx('Close')}">${ic('x')}</button></div></header>
      <div class="stage"></div>
      <footer><button class="btn big" data-s="back"></button><button class="btn big pri" data-s="next"></button></footer>`;
    // La primera vez que se dibuja cada cristal cuesta fotogramas: se dibujan todos, casi transparentes, antes de empezar
    const box = $('.stage', el), at = i; el.style.opacity = .01;
    for (i = STEPS.length - 2; i >= 0; i--) if (i !== at) box.insertAdjacentHTML('beforeend', `<section class="step out s-${name()}" inert>${VIEWS[name()]()}</section>`);
    i = at; bars(); sound.start(back?.at ?? 0, !!back?.mute);
    setTimeout(() => {
      el.style.opacity = ''; if (!on) return; box.innerHTML = '';
      motion.run(el, [{ opacity: 0 }, { opacity: 1 }], back ? 200 : 700);
      show(back ? 1 : 0); if (!motion.calm) beat();
    }, 260);
  }
  function shut() {
    on = false; cancelAnimationFrame(raf); others().forEach(c => { c.inert = false; });
    // Ampliar un cristal obliga a recalcularlo en cada fotograma: se quitan, y solo se acercan los azulejos del fondo
    $$('[data-glass]', el).forEach(g => { g.style.backdropFilter = 'none'; }); el.style.opacity = '';
    const out = { easing: 'cubic-bezier(.5,0,.2,1)', fill: 'forwards' };
    motion.run($('.sky', el), [{ transform: 'none' }, { transform: 'scale(1.35)' }], 620, out); motion.run(page(), [{ transform: 'none' }, { transform: 'translateY(-46px)' }], 620, out);
    const a = motion.run(el, [{ opacity: 1 }, { opacity: 0 }], 620, out);
    const end = () => { if (on) return; el.hidden = true; el.innerHTML = ''; a?.cancel(); };
    if (a) a.onfinish = end; else end();
  }
  function finish() {
    if (leaving) return; leaving = true; sound.next(); sound.stop(1.8);
    if (ui.route !== 'library') { ui.route = 'library'; stale = true; }
    if (stale) library();
    // Un par de fotogramas para que ya esté pintada cuando empiece la transición
    setTimeout(() => {
      leaving = false; shut();
      if (S.settings.startFullscreen) return big.open();
      motion.after({ key: null, cards: new Map() }); $('#view').focus({ preventScroll: true });
    }, motion.calm ? 0 : 90);
  }
  function later() { sound.back(); sound.stop(.7); library(); shut(); }

  /* ---------- manejo ---------- */
  function choose(b) {
    const d = b.dataset, mark = (sel, hit) => $$(sel, page()).forEach(x => { const y = hit(x); x.classList.toggle('on', y); x.setAttribute('aria-pressed', y); });
    if (d.lang) { pick = d.lang; mark('[data-lang]', x => x === b); }
    else if (d.themeSet) { setting({ theme: d.themeSet }); mark('[data-theme-set]', x => x === b); }
    else if (d.accent) { setting({ accent: d.accent }); mark('[data-accent]', x => x === b); }
    else if (d.pad) { setting({ padLayout: d.pad }); pad(); }
    else if (d.store) { const l = S.settings.disabledSources.filter(x => x !== d.store), y = b.classList.contains('on'); if (y) l.push(d.store); setting({ disabledSources: l }); b.classList.toggle('on', !y); b.setAttribute('aria-pressed', !y); motion.pop($('.tick', b)); return y ? sound.off() : sound.pick(); }
    else if (d.sw) { const y = b.getAttribute('aria-checked') === 'true'; if (d.sw === 'padAuto') { setting({ padLayout: y ? 'auto' : pads.kindOf(pads.now) }); pad(); } else if (d.sw in net) net[d.sw] = y; else setting({ [d.sw]: y }); return y ? sound.pick() : sound.off(); }
    else return;
    if (b.matches('.stile')) motion.run(b, [{ transform: 'scale(.94)' }, { transform: 'none' }], 620, { easing: motion.POP });
    sound.pick();
  }
  function pad() {
    const p = on && $('#setpad', el); if (on) bars(); if (!p) return;
    p.innerHTML = pads.panel(); $('[data-sw=padAuto]', el)?.setAttribute('aria-checked', pads.choice === 'auto');
    $$('.stile.pad', el).forEach(t => { const y = padOn(t.dataset.pad); if (y && !t.classList.contains('on')) motion.pop($('.tick', t)); t.classList.toggle('on', y); t.setAttribute('aria-pressed', y); });
  }
  const lit = { 0: 0, 1: 0, 2: 0, 3: 0 };
  function press(k, down) { if (lit[k] === down) return; lit[k] = down; if (on && name() === 'pad') $$('.stile.pad .b' + k, el).forEach(x => x.classList.toggle('lit', down && padOn(x.closest('.stile').dataset.pad))); }

  // Salta al botón más cercano en esa dirección
  function move(dir) {
    const all = $$('button', el).filter(b => b.offsetParent && !b.disabled && !b.closest('.out') && b.style.visibility !== 'hidden'), cur = document.activeElement;
    if (!all.includes(cur)) return focus($('[data-s=next]', el));
    const c = cur.getBoundingClientRect(), x = c.left + c.width / 2, y = c.top + c.height / 2, side_ = dir === 'left' || dir === 'right', sg = dir === 'left' || dir === 'up' ? -1 : 1;
    let best = null, low = 1e9;
    for (const b of all) {
      if (b === cur) continue; const r = b.getBoundingClientRect(), dx = r.left + r.width / 2 - x, dy = r.top + r.height / 2 - y;
      const along = (side_ ? dx : dy) * sg, off = Math.abs(side_ ? dy : dx); if (along < 6 || side_ && off > Math.max(c.height, r.height) * .7) continue;
      const s = along + off * (side_ ? 2.5 : .6); if (s < low) { low = s; best = b; }
    }
    if (best) focus(best);
  }
  function focus(b) { b.focus({ focusVisible: true }); b.scrollIntoView({ block: 'nearest', behavior: motion.calm ? 'auto' : 'smooth' }); sound.move(); }
  function use(p, k) { if (byPad === p && byKey === k) return; byPad = p; byKey = k; bars(); }
  function go_(a) {
    sound.wake();
    const m = $('#modal').lastChild;
    if (m) { if (a === 'back' || a === 'ok') m._close(); else if (a === 'up' || a === 'down') $('.body', m).scrollBy({ top: a === 'up' ? -160 : 160, behavior: 'smooth' }); return; }
    use(true, false);
    if (a === 'ok') { const b = document.activeElement; return el.contains(b) && b.matches('button') ? b.click() : next(); }
    if (a === 'next') return name() === 'find' ? undefined : next();
    if (a === 'back' || a === 'prev') return i && name() !== 'find' ? go(i - 1) : undefined;
    if (['left', 'right', 'up', 'down'].includes(a)) move(a);
  }
  el.addEventListener('click', e => {
    const b = e.target.closest('button'); if (!b || !on) return; const s = b.dataset.s; sound.wake();
    if (s === 'next') return void next();
    if (s === 'back') return go(i - 1);
    if (s === 'later') return later();
    if (s === 'mute') { sound.mute(!sound.muted); return bars(); }
    if (s) return void call(s);
    if (!b.matches('.sw')) choose(b); // los interruptores los cambia pages.js, que avisa con «sw»
  });
  el.addEventListener('sw', e => { if (on) choose(e.target); });
  let over = null;
  el.addEventListener('pointerover', e => { const b = e.target.closest('.stile,.btn,[data-accent]'); if (b && b !== over && e.pointerType === 'mouse') sound.move(); over = b; });
  el.addEventListener('pointerdown', () => { sound.wake(); use(false, false); });
  let par = 0;
  el.addEventListener('pointermove', e => {
    if (par || motion.calm) return; par = requestAnimationFrame(() => { par = 0; const s = $('.sky', el); if (s) { s.style.setProperty('--px', (e.clientX / innerWidth - .5).toFixed(3)); s.style.setProperty('--py', (e.clientY / innerHeight - .5).toFixed(3)); } });
  }, { passive: true });
  addEventListener('keydown', e => {
    if (!on || $('#modal').lastChild) return;
    e.stopPropagation(); sound.wake(); // los atajos de la biblioteca no funcionan aquí
    const a = { ArrowLeft: 'left', ArrowRight: 'right', ArrowUp: 'up', ArrowDown: 'down' }[e.key];
    if (a) { e.preventDefault(); use(false, true); move(a); }
    else if (e.key === 'Escape') { e.preventDefault(); use(false, true); if (i && name() !== 'find') go(i - 1); }
    else if (e.key === 'Tab') use(false, true);
    else if (e.key === 'Enter' && !el.contains(document.activeElement)) { e.preventDefault(); next(); }
  }, true);
  document.addEventListener('visibilitychange', () => sound.see());

  return { open, news, pad, press, do: go_, get on() { return on; } };
})();
