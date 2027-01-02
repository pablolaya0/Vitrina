/* Vitrina - Copyright (C) 2026 pablolaya_
   SPDX-License-Identifier: GPL-3.0-only */
'use strict';
/* Música a pantalla completa. Suena la melodía del juego elegido, si hay un archivo suyo en el equipo
   (ver src/Music.cs); si no, una ambiental según su género. Las ambientales son originales y se
   generan aquí mismo, con las notas de MOODS: no hay ningún archivo de audio que descargar. */
const music = (() => {
  const WAIT = 900, RATE = 32000;

  /* ---------- música ambiental ---------- */
  // Acordes (uno por compás) y melodía ([pulso, nota, duración]) en semitonos desde la tónica
  const MOODS = {
    calm: { bpm: 72, root: 48, chords: [[0, 4, 7, 11], [-3, 0, 4, 7], [-7, -3, 0, 4], [-5, -1, 2, 4], [0, 4, 7, 11], [-3, 0, 4, 7], [2, 5, 9, 12], [-5, 0, 2, 7]],
      tune: [[0, 7, 2], [2, 9, 1], [3, 7, 1], [4, 4, 3], [8, 5, 2], [10, 4, 1], [11, 2, 1], [12, 2, 3], [16, 7, 2], [18, 12, 2], [20, 11, 1], [21, 9, 3], [24, 5, 2], [26, 9, 2], [28, 7, 4]], bass: [0], light: 1100 },
    epic: { bpm: 66, root: 50, chords: [[0, 3, 7, 12], [-4, 0, 3, 8], [3, 7, 10, 15], [-2, 2, 5, 10], [0, 3, 7, 12], [-7, -4, 0, 5], [-4, 0, 3, 8], [-5, 0, 2, 7]],
      tune: [[0, 0, 3], [3, 2, 1], [4, 3, 3], [7, 2, 1], [8, 7, 3], [11, 5, 1], [12, 5, 2], [14, 2, 2], [16, 7, 3], [19, 8, 1], [20, 8, 2], [22, 5, 2], [24, 3, 2], [26, 5, 1], [27, 3, 1], [28, 2, 4]], bass: [0, 2], light: 1300 },
    dark: { bpm: 54, root: 48, chords: [[0, 3, 7], [0, 3, 7], [1, 5, 8], [1, 5, 8], [0, 3, 6], [0, 3, 6], [-4, 0, 3], [-4, 0, 3]],
      tune: [[0, 7, 5], [8, 8, 5], [16, 6, 5], [24, 3, 5]], bass: [0], light: 620 },
    drive: { bpm: 100, root: 52, chords: [[0, 3, 7], [-4, 0, 3], [3, 7, 10], [-2, 2, 5], [0, 3, 7], [-4, 0, 3], [3, 7, 10], [-2, 2, 5]],
      tune: [[0, 7, 1.5], [1.5, 10, 1.5], [3, 7, 1], [4, 8, 3], [8, 7, 1.5], [9.5, 3, 1.5], [11, 5, 1], [12, 5, 3], [16, 12, 1.5], [17.5, 10, 1.5], [19, 7, 1], [20, 8, 3], [24, 10, 1.5], [25.5, 7, 1.5], [27, 3, 1], [28, 2, 4]], bass: [0, .5, 1.5, 2, 2.5, 3.5], light: 1500 },
    neon: { bpm: 92, root: 45, chords: [[0, 3, 7, 10], [-4, 0, 3, 7], [3, 7, 10, 14], [-2, 2, 5, 9], [0, 3, 7, 10], [-4, 0, 3, 7], [3, 7, 10, 14], [-2, 2, 5, 9]],
      tune: [[0, 3, 2], [2, 7, 2], [4, 7, 1], [5, 5, 1], [6, 3, 2], [8, 10, 3], [11, 7, 1], [12, 9, 2], [14, 5, 2], [16, 12, 2], [18, 10, 2], [20, 8, 2], [22, 7, 2], [24, 7, 2], [26, 3, 2], [28, 5, 2], [30, 2, 2]], bass: [0, 1, 2, 3], light: 1700 },
    play: { bpm: 108, root: 55, chords: [[0, 4, 7], [-3, 0, 4], [-7, -3, 0], [-5, -1, 2], [0, 4, 7], [-3, 0, 4], [-7, -3, 0], [-5, -1, 2]],
      tune: [[0, 4, .5], [.5, 7, .5], [1, 12, 1], [2.5, 9, .5], [3, 7, 1], [4, 4, 1], [5.5, 0, .5], [6, 4, 2], [8, 5, .5], [8.5, 9, .5], [9, 12, 1], [10.5, 9, .5], [11, 5, 1], [12, 7, 1], [13.5, 2, .5], [14, 7, 2], [16, 4, .5], [16.5, 7, .5], [17, 12, 1], [18.5, 14, .5], [19, 12, 1], [20, 9, 1], [21.5, 7, .5], [22, 4, 2], [24, 5, 1], [25, 9, 1], [26, 12, 1], [27, 9, 1], [28, 7, 1.5], [29.5, 11, .5], [30, 7, 2]], bass: [0, 2], light: 1600 },
  };
  // Los géneros llegan en inglés o en español; el primero que coincida decide
  const KINDS = [['dark', /horror|terror|survival|supervivencia/], ['neon', /racing|carrera|sport|deporte|music|rhythm|ritmo/], ['epic', /rpg|rol\b|role|aventura|adventure/], ['play', /puzzle|puzle|platform|plataforma|casual|indie|famil|arcade/], ['drive', /action|accion|shoot|disparo|fight|lucha|hack/]];
  const moodOf = g => { const t = fold(g.genres.join(' ')); return KINDS.find(([, r]) => r.test(t))?.[0] ?? 'calm'; };

  // Ruido siempre igual, para que la pieza también lo sea
  const noise = seed => () => { seed = seed * 16807 % 2147483647; return seed / 1073741824 - 1; };
  const rest = () => new Promise(r => setTimeout(r)); // deja dibujar la pantalla entre un trozo de trabajo y otro
  let echo = null;
  async function room() {
    const b = new AudioBuffer({ numberOfChannels: 2, length: 3 * RATE, sampleRate: RATE });
    for (const ch of [0, 1]) { const d = b.getChannelData(ch), r = noise(17 + ch); for (let i = 0; i < d.length; i++) { const x = 1 - i / d.length; d[i] = r() * x * x * x; if (i % 16000 === 0) await rest(); } }
    return b;
  }
  /* Una capa de ocho compases, con su eco. Cada una se calcula una sola vez, aunque suene en varias vueltas */
  function layer(m, block, tail, write) {
    const beat = 60 / m.bpm, c = new OfflineAudioContext(2, block + tail, RATE), hz = n => 440 * 2 ** ((m.root + n - 69) / 12);
    const mix = c.createGain(), wet = c.createGain(), hall = c.createConvolver(), low = c.createBiquadFilter();
    hall.buffer = echo; wet.gain.value = .5; mix.connect(c.destination); mix.connect(wet); wet.connect(hall); hall.connect(c.destination);
    low.type = 'lowpass'; low.frequency.value = m.light; low.Q.value = .4; low.connect(mix);
    const voice = (type, n, at, len, vol, attack, release, to, pan = 0, cents = 0) => {
      const o = c.createOscillator(), g = c.createGain(), p = c.createStereoPanner(), t = at * beat, end = t + len * beat;
      o.type = type; o.frequency.value = hz(n); o.detune.value = cents; p.pan.value = pan;
      g.gain.setValueAtTime(0, t); g.gain.linearRampToValueAtTime(vol, t + attack); g.gain.setValueAtTime(vol, Math.max(t + attack, end)); g.gain.linearRampToValueAtTime(0, Math.max(t + attack, end) + release);
      o.connect(g); g.connect(p); p.connect(to); o.start(t); o.stop(Math.max(t + attack, end) + release + .05);
    };
    const bell = (n, at, vol, pan) => {
      const t = at * beat;
      for (const [k, v, d] of [[1, 1, 1.9], [2, .28, .9], [5.4, .07, .22]]) {
        const o = c.createOscillator(), g = c.createGain(), p = c.createStereoPanner(); o.frequency.value = hz(n) * k; p.pan.value = pan;
        g.gain.setValueAtTime(0, t); g.gain.linearRampToValueAtTime(vol * v, t + .008); g.gain.exponentialRampToValueAtTime(.0001, t + d); o.connect(g); g.connect(p); p.connect(mix); o.start(t); o.stop(t + d + .05);
      }
    };
    write(voice, bell, mix, low);
    return c.startRendering();
  }
  async function compose(name) {
    const m = MOODS[name], passes = m.bpm > 80 ? 4 : 2, block = Math.round(32 * 60 / m.bpm * RATE), tail = 5 * RATE, loop = block * passes;
    const bars = f => m.chords.forEach((ch, b) => f(ch, b * 4));
    // Qué hace cada capa y en qué vueltas suena
    const last = passes - 1, layers = [
      [p => true, (voice, bell, mix, low) => bars((ch, t) => ch.forEach((n, i) => { const pan = (i / (ch.length - 1) - .5) * 1.1; for (const d of [-6, 6]) voice('sawtooth', n + (n < -4 ? 12 : 0), t, 3.6, .035, .9, 1.6, low, pan, d); }))],
      [p => p || passes === 2, (voice, bell, mix) => bars((ch, t) => m.bass.forEach((x, i) => voice('triangle', ch[0] - 12, t + x, (m.bass[i + 1] ?? 4) - x - .15, .15, .03, .25, mix)))],
      [p => p, (voice, bell) => bars((ch, t) => { for (let k = 0; k < 8; k++) bell(ch[[0, 1, 2, 1][k % 4]] + 12, t + k / 2, .035 + (k % 4 ? 0 : .012), k % 2 ? .45 : -.45); })],
      [p => passes === 2 || p !== 2, (voice, bell) => { for (const [x, n] of m.tune) bell(n + 12, x, .12, -.1); }],
      [p => p === last, (voice, bell, mix) => { for (const [x, n, len] of m.tune) voice('sine', n + 12, x, len * .8, .05, .06, .4, mix, .15); }],
    ];
    echo ??= await room();
    const going = []; for (const [, write] of layers) { going.push(layer(m, block, tail, write)); await rest(); }
    const done = await Promise.all(going);
    const b = new AudioBuffer({ numberOfChannels: 2, length: loop, sampleRate: RATE });
    let peak = 0;
    for (const ch of [0, 1]) {
      const d = b.getChannelData(ch);
      for (let k = 0; k < layers.length; k++) {
        const s = done[k].getChannelData(ch);
        // El eco del final cae sobre el principio, y así la repetición no se nota
        for (let p = 0; p < passes; p++) if (layers[k][0](p)) { for (let i = 0, at = p * block; i < s.length; i++, at++) d[at < loop ? at : at - loop] += s[i]; await rest(); }
      }
      for (let i = 0; i < loop; i++) { const x = Math.abs(d[i]); if (x > peak) peak = x; }
      await rest();
    }
    for (const ch of [0, 1]) { const d = b.getChannelData(ch), k = .6 / peak; for (let i = 0; i < loop; i++) d[i] *= k; await rest(); }
    return b;
  }
  const made = new Map(); // solo las dos últimas: cada una ocupa unos 20 MB
  function ambientOf(name) {
    if (!made.has(name)) { if (made.size > 1) made.delete(made.keys().next().value); made.set(name, compose(name)); }
    return made.get(name);
  }

  /* ---------- reproductor ---------- */
  let ctx = null, out, songs = {}, now = null, timer = 0, want = null, away = false;
  const spots = new Map(); // por dónde iba cada canción
  const live = () => ctx && S.settings.bigMusic && !S.running.length && !away && document.visibilityState === 'visible';
  const level = () => (S.settings.musicVolume / 100) ** 1.6;
  const ramp = (p, v, s) => { const t = ctx.currentTime; p.cancelScheduledValues(t); p.setValueAtTime(p.value, t); p.linearRampToValueAtTime(v, t + s); };

  function source(g) {
    if (!g || !live()) return null;
    if (songs[g.id]) return { key: 'g:' + g.id, id: g.id };
    return S.settings.musicAmbient && g.music !== 'none' ? { key: 'a:' + moodOf(g), mood: moodOf(g) } : null;
  }
  function drop(s) {
    const n = now; now = null; if (!n) return;
    n.dead = true; ramp(n.gain.gain, 0, s);
    if (n.el) spots.set(n.key, n.el.currentTime);
    setTimeout(() => { n.el?.pause(); n.el?.removeAttribute('src'); n.el?.load(); try { n.src?.stop?.(); } catch { } n.gain.disconnect(); }, s * 1000 + 60);
  }
  async function play(s) {
    drop(1.4); if (!s) return;
    const me = now = { key: s.key, gain: ctx.createGain() }, c = ctx; me.gain.gain.value = 0; me.gain.connect(out);
    try {
      if (s.mood) {
        const buffer = await ambientOf(s.mood); if (me.dead || c !== ctx) return;
        me.src = new AudioBufferSourceNode(c, { buffer, loop: true }); me.src.connect(me.gain); me.src.start();
      } else {
        me.el = new Audio('music/' + s.id); me.el.loop = true; me.el.currentTime = spots.get(s.key) || 0;
        me.src = c.createMediaElementSource(me.el); me.src.connect(me.gain); await me.el.play(); if (me.dead) return;
      }
      ramp(me.gain.gain, 1, 1.6);
    } catch (e) { // un archivo roto o borrado: se sigue con la ambiental
      if (me.dead) return; console.warn(e); if (s.id) delete songs[s.id]; now = null; show(want);
    }
  }
  /* Espera a que se pare en un juego: al pasar rápido por varios sigue sonando lo de antes */
  function show(g) {
    want = g ?? null; clearTimeout(timer); if (!ctx) return;
    const s = source(want); if (s?.key === now?.key) return;
    if (!live()) return void drop(.5);
    timer = setTimeout(() => live() && play(source(want)), WAIT);
  }
  const refresh = () => show(want);
  addEventListener('blur', () => { away = true; refresh(); }); addEventListener('focus', () => { away = false; refresh(); });
  document.addEventListener('visibilitychange', refresh);

  return {
    show, refresh, compose, moodOf, moods: Object.keys(MOODS),
    get state() { return { key: now?.key ?? null, gain: now ? +now.gain.gain.value.toFixed(2) : 0, time: now?.el?.currentTime ?? null, songs }; },
    async open() {
      if (ctx) return;
      try { ctx = new AudioContext(); out = ctx.createGain(); out.gain.value = level(); out.connect(ctx.destination); } catch (e) { ctx = null; return console.warn(e); } // sin tarjeta de sonido
      songs = {}; const c = ctx, l = await call('music').catch(() => ({})); if (c !== ctx) return;
      songs = l; refresh();
    },
    close() { clearTimeout(timer); want = null; const c = ctx; if (!c) return; drop(.6); ctx = null; setTimeout(() => c.close(), 900); },
    toggle() { setting({ bigMusic: !S.settings.bigMusic }); refresh(); },
  };
})();
