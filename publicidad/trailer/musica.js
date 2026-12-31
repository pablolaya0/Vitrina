/* Vitrina - Copyright (C) 2026 pablolaya_
   SPDX-License-Identifier: GPL-3.0-only */
'use strict';
/* Mezcla: la canción que se ponga en cancion.mp3 (no se incluye) y efectos de sonido sintetizados aquí. */
const INICIO = PIEZA === 'launchers' ? 48 : 17.662; // segundo de la canción en el que empieza el tráiler: su base entra en el pulso 8
async function musica(conCancion = true) {
  const HZ = 48000, c = new OfflineAudioContext(2, HZ * 30, HZ), P = 60 / 83.01, b = k => .04 + k * P;
  const total = c.createGain(), fx = c.createGain(); total.connect(c.destination); fx.gain.value = conCancion ? 1.5 : 2; fx.connect(total);
  let s = 11; const az = () => (s = s * 16807 % 2147483647) / 2147483647;
  const ruido = c.createBuffer(1, HZ * 3, HZ); { const d = ruido.getChannelData(0); for (let i = 0; i < d.length; i++) d[i] = az() * 2 - 1; }
  const ir = c.createBuffer(2, HZ * 2.6, HZ); for (let k = 0; k < 2; k++) { const d = ir.getChannelData(k); for (let i = 0; i < d.length; i++) d[i] = (az() * 2 - 1) * (1 - i / d.length) ** 3; }
  const rev = c.createConvolver(); rev.buffer = ir; const rg = c.createGain(); rg.gain.value = .5; rev.connect(rg).connect(fx);
  if (conCancion) {
    const m = await c.decodeAudioData(await (await fetch('/salida/cancion.mp3')).arrayBuffer()), o = c.createBufferSource(), f = c.createBiquadFilter(), g = c.createGain(); o.buffer = m;
    // Durante el problema suena apagada, como tras una pared, y se abre de golpe con el logo
    if (PIEZA === 'launchers') { g.gain.setValueAtTime(1, 0); g.gain.setValueAtTime(1, 28.9); g.gain.linearRampToValueAtTime(0, 29.95); f.type = 'allpass'; }
    else {
    f.type = 'lowpass'; f.Q.value = .8; f.frequency.setValueAtTime(700, 0); f.frequency.exponentialRampToValueAtTime(2600, b(7)); f.frequency.setValueAtTime(420, b(7.5)); f.frequency.setValueAtTime(21000, b(8) - .004);
    g.gain.setValueAtTime(0, 0); g.gain.linearRampToValueAtTime(.62, .03); g.gain.setValueAtTime(.62, b(8) - .01); g.gain.linearRampToValueAtTime(1, b(8)); g.gain.setValueAtTime(1, 29); g.gain.linearRampToValueAtTime(0, 29.95);
    }
    o.connect(f).connect(g).connect(total); o.start(0, INICIO, 30);
  }
  const env = (g, t, a, v, d) => { g.gain.setValueAtTime(0, t); g.gain.linearRampToValueAtTime(v, t + a); g.gain.exponentialRampToValueAtTime(.0001, t + a + d); };
  const a0 = (n, pan, eco) => { const p = c.createStereoPanner(); p.pan.value = pan; n.connect(p); p.connect(fx); if (eco) { const g = c.createGain(); g.gain.value = eco; p.connect(g).connect(rev); } };
  function tono(f0, f1, t, d, v, { tipo = 'sine', pan = 0, eco = 0, a = .003, baja = d } = {}) { const o = c.createOscillator(), g = c.createGain(); o.type = tipo; o.frequency.setValueAtTime(f0, t); o.frequency.exponentialRampToValueAtTime(f1, t + baja); env(g, t, a, v, d); o.connect(g); a0(g, pan, eco); o.start(t); o.stop(t + a + d + .02); }
  function aire(t, d, v, f0, f1, { tipo = 'bandpass', q = 1, pan = 0, eco = 0, pico = 0 } = {}) {
    const o = c.createBufferSource(), l = c.createBiquadFilter(), g = c.createGain(); o.buffer = ruido; o.loop = true; l.type = tipo; l.Q.value = q; l.frequency.setValueAtTime(f0, t); l.frequency.exponentialRampToValueAtTime(f1, t + d);
    if (pico) { g.gain.setValueAtTime(.0001, t); g.gain.exponentialRampToValueAtTime(v, t + d * pico); g.gain.exponentialRampToValueAtTime(.0001, t + d); } else env(g, t, .003, v, d);
    o.connect(l).connect(g); a0(g, pan, eco); o.start(t, az()); o.stop(t + d + .05);
  }
  // Cristal: parciales inarmónicos cortos, como un toque en una copa
  const cristal = (t, f, v, pan = 0, d = .7) => [[1, 1], [2.76, .5], [5.4, .28], [8.93, .12]].forEach(([r, k]) => tono(f * r, f * r, t, d / r ** .6, v * k, { pan, eco: .5 }));
  const gota = (t, f, v, pan = 0) => tono(f, f * 2.3, t, .11, v, { pan, eco: .35, baja: .08 });
  const impacto = (t, v) => { tono(130, 34, t, .9, .95 * v, { baja: .28 }); aire(t, .06, .5 * v, 2600, 900, { tipo: 'lowpass' }); aire(t, 1.3, .16 * v, 6000, 500, { tipo: 'lowpass', eco: .7 }); };
  // Barrido líquido en cada corte, de lado a lado como la lente que cruza
  const barrido = (t, lado) => { aire(t - .42, .9, .34, 350, 3800, { q: 1.3, pan: -.5 * lado, pico: .46, eco: .3 }); aire(t - .3, .8, .2, 3200, 380, { q: 2.2, pan: .5 * lado, pico: .4 }); for (let i = 0; i < 4; i++) gota(t - .16 + i * .075, 380 + az() * 520, .09, lado * (i / 2 - .75)); };

  if (PIEZA === 'launchers') launchers(); else {
  [0, .5, 1, 1.5, 2, 2.5, 3, 3.5, 4, 4.5, 5, 5.5, 6, 6.25, 6.5].forEach((k, i) => { const p = i % 2 ? .5 : -.5; cristal(b(k), [880, 988, 784, 1046, 932][i % 5], .13, p, .35); aire(b(k), .09, .16, 1800, 700, { pan: p }); });
  aire(b(4), b(8) - b(4), .42, 260, 7500, { q: .9, pico: .97 }); tono(70, 560, b(5), b(8) - b(5) - .02, .13, { tipo: 'sawtooth', a: b(8) - b(5) - .1, baja: b(8) - b(5) - .05 }); aire(b(7.2), b(8) - b(7.2), .3, 6000, 500, { pico: .95 });
  impacto(b(8), 1); [1318, 1568, 1976, 2637].forEach((f, i) => cristal(b(8) + .05 + i * .07, f, .1, (i - 1.5) * .4, 1.6));
  [11, 16, 20, 24, 28, 32, 36].forEach((k, i) => barrido(b(k), i % 2 ? 1 : -1));
  for (let i = 0; i < 9; i++) { gota(b(11.75 + i * .25), 520 * 2 ** (i / 9), .17, (i - 4) * .2); cristal(b(11.75 + i * .25), 1046 * 2 ** (i / 9), .05, (i - 4) * .2, .3); }
  for (let i = 0; i < 6; i++) { const t = b(16.75 + i * .25); aire(t, .022, .55, 3000 + az() * 900, 2200, { q: 2.5, pan: (az() - .5) * .5 }); tono(190, 120, t, .04, .22); }
  cristal(b(22), 1568, .16, .1, .8); gota(b(22), 640, .22); // favorito
  for (let i = 0; i < 12; i++) gota(b(24) + .16 + i * .036, 300 + i * 45, .05, i / 6 - 1); // barras
  impacto(b(28), .45); [29, 30, 31].forEach((k, i) => { tono(320, 210, b(k), .05, .3, { tipo: 'triangle' }); aire(b(k), .03, .3, 2400, 1600, { q: 2 }); cristal(b(k), [1175, 1318, 1568][i], .08, (i - 1) * .4, .5); });
  [32, 33, 34, 35].forEach((k, i) => { impacto(b(k), .5 + i * .06); cristal(b(k), [784, 988, 1175, 1568][i], .13, i % 2 ? .3 : -.3, .8); });
  impacto(b(36), .8); [1046, 1318, 1568, 2093, 2637].forEach((f, i) => cristal(b(36) + .08 + i * .08, f, .09, (i - 2) * .35, 1.8)); gota(b(38), 520, .22); cristal(b(38), 2093, .12, 0, 1.4);

  }
  // Efectos del TikTok de los launchers, con los tiempos de launchers.js
  function launchers() {
    const G = 11.16, q = k => 11.77 + k * 60 / 74;
    for (let i = 0; i < 11; i++) { const t = q(-13 + i), p = i % 2 ? .4 : -.4; tono(620, 620, t, .12, .13, { tipo: 'triangle', pan: p, eco: .2 }); tono(466, 466, t + .1, .2, .13, { tipo: 'triangle', pan: p, eco: .2 }); aire(t, .05, .14, 1800, 900, { pan: p }); }
    [10.36, 10.46, 10.56, 10.66].forEach((t, i) => { aire(t, .02, .5, 3200, 2400, { q: 3, pan: i % 2 ? .3 : -.3 }); });
    impacto(G, .9); [1318, 1568, 1976, 2637].forEach((f, i) => cristal(G + .05 + i * .07, f, .1, (i - 1.5) * .4, 1.6));
    [2, 6, 10, 14, 17, 19].forEach((k, i) => barrido(q(k), i % 2 ? 1 : -1));
    for (let i = 0; i < 9; i++) gota(q(2.5 + i * .25), 520 * 2 ** (i / 9), .15, (i - 4) * .2);
    for (let i = 0; i < 6; i++) { const t = q(6.75 + i * .25); aire(t, .022, .5, 3000 + az() * 900, 2200, { q: 2.5, pan: (az() - .5) * .5 }); tono(190, 120, t, .04, .2); }
    cristal(q(8.35), 1568, .14, 0, .8);
    for (const k of [10.75, 11.75, 12.75]) for (let i = 0; i < 4; i++) aire(q(k) + i * .035, .02, .35, 2600 + az() * 1500, 1800, { q: 3, pan: (az() - .5) * .6 });
    [11.25, 12.25].forEach(k => { tono(180, 90, q(k), .2, .4, { tipo: 'triangle', baja: .16 }); aire(q(k), .05, .3, 1500, 600); }); impacto(q(13.1), .6); [1046, 1318, 1568].forEach((f, i) => cristal(q(13.1) + i * .05, f, .11, (i - 1) * .4, 1));
    [15, 16].forEach((k, i) => { tono(320, 210, q(k), .05, .28, { tipo: 'triangle' }); cristal(q(k), i ? 1318 : 1175, .07, 0, .5); });
    impacto(q(17), .7); cristal(q(17), 1568, .14, 0, 1.2); impacto(q(19), .7); [1046, 1318, 1568, 2093, 2637].forEach((f, i) => cristal(q(19) + .08 + i * .08, f, .09, (i - 2) * .35, 1.8)); gota(q(20.3), 520, .2); gota(q(21), 700, .16);
  }

  const r = await c.startRendering(), L = [r.getChannelData(0), r.getChannelData(1)]; let e = 0; for (const d of L) for (const x of d) e += x * x;
  // Mismo volumen percibido que un vídeo normal de móvil, con los picos redondeados
  const g = conCancion ? .19 / Math.sqrt(e / r.length / 2) : 1; for (const d of L) for (let i = 0; i < d.length; i++) d[i] = .94 * Math.tanh(d[i] * g / .94);
  return r;
}
