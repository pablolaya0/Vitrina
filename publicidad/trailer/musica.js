/* Vitrina - Copyright (C) 2026 pablolaya_
   SPDX-License-Identifier: GPL-3.0-only */
'use strict';
/* Banda sonora original, sintetizada aquí mismo: 120 pulsos por minuto, La menor hacia Do mayor. */
async function musica() {
  const HZ = 48000, c = new OfflineAudioContext(2, HZ * 30, HZ), f = n => 440 * 2 ** ((n - 69) / 12);
  const salida = c.createGain(), comp = c.createDynamicsCompressor(); comp.threshold.value = -14; comp.ratio.value = 3.5; comp.attack.value = .006; comp.release.value = .16; salida.connect(comp).connect(c.destination);
  let s = 7; const az = () => (s = s * 16807 % 2147483647) / 2147483647;
  const ruido = c.createBuffer(1, HZ * 3, HZ); { const d = ruido.getChannelData(0); for (let i = 0; i < d.length; i++) d[i] = az() * 2 - 1; }
  // Reverberación
  const ir = c.createBuffer(2, HZ * 2.4, HZ); for (let k = 0; k < 2; k++) { const d = ir.getChannelData(k); for (let i = 0; i < d.length; i++) d[i] = (az() * 2 - 1) * (1 - i / d.length) ** 3.2; }
  const rev = c.createConvolver(); rev.buffer = ir; const rg = c.createGain(); rg.gain.value = .22; rev.connect(rg).connect(salida);
  // Lo melódico pasa por aquí y se aparta con cada bombo
  const mel = c.createGain(); mel.connect(salida); mel.connect(rev);
  const env = (g, t, a, v, d) => { g.gain.setValueAtTime(0, t); g.gain.linearRampToValueAtTime(v, t + a); g.gain.exponentialRampToValueAtTime(.0001, t + a + d); };
  function nota(n, t, d, v, tipo = 'triangle', corte = 4000, dest = mel, a = .005, pan = 0, det = 0) {
    const o = c.createOscillator(), g = c.createGain(), l = c.createBiquadFilter(), p = c.createStereoPanner(); o.type = tipo; o.frequency.value = f(n); o.detune.value = det; l.frequency.value = corte; p.pan.value = pan;
    env(g, t, a, v, d); o.connect(l).connect(g).connect(p).connect(dest); o.start(t); o.stop(t + a + d + .02);
  }
  function aire(t, d, v, f0, f1, tipo = 'bandpass', q = 1, sube = false, dest = salida) {
    const b = c.createBufferSource(), l = c.createBiquadFilter(), g = c.createGain(); b.buffer = ruido; b.loop = true; l.type = tipo; l.Q.value = q; l.frequency.setValueAtTime(f0, t); l.frequency.exponentialRampToValueAtTime(f1, t + d);
    if (sube) { g.gain.setValueAtTime(.0001, t); g.gain.exponentialRampToValueAtTime(v, t + d); g.gain.linearRampToValueAtTime(0, t + d + .03); } else env(g, t, .004, v, d);
    b.connect(l).connect(g).connect(dest); b.start(t, az()); b.stop(t + d + .06);
  }
  const bombo = (t, v = .85) => { const o = c.createOscillator(), g = c.createGain(); o.frequency.setValueAtTime(155, t); o.frequency.exponentialRampToValueAtTime(46, t + .11); env(g, t, .002, v, .3); o.connect(g).connect(salida); o.start(t); o.stop(t + .4); mel.gain.setValueAtTime(.4, t); mel.gain.linearRampToValueAtTime(1, t + .27); };
  const palma = t => { aire(t, .16, .4, 1700, 1300, 'bandpass', .8); aire(t, .2, .1, 4000, 3000, 'highpass', .5, false, rev); }, plato = (t, v) => aire(t, .045, v, 9000, 9000, 'highpass');
  const barrido = t => aire(t - .34, .34, .24, 500, 5200, 'bandpass', 1.1, true);
  const golpe = (t, v = 1) => { bombo(t, .95 * v); nota(28, t, 1.5, .5 * v, 'sine', 400, salida); aire(t, 1.3, .24 * v, 7000, 500, 'lowpass', .3); };

  // 0-6 s: el problema. Zumbido grave, reloj y avisos que se amontonan
  for (const [n, v] of [[33, .2], [33.12, .16], [40, .08]]) nota(n, 0, 6, v, 'sawtooth', 260, salida, .05);
  golpe(0, .7); for (let t = 0; t < 5.5; t += .5) { aire(t, .03, .22, 3200, 3000, 'bandpass', 5); if (t >= 2) bombo(t, .45); } for (let t = 4; t < 5.7; t += .125) aire(t, .025, .1 + (t - 4) * .09, 4200, 4200, 'bandpass', 4);
  [0, .5, 1, 1.5, 2, 2.5, 2.75, 3, 3.25, 3.5, 3.75, 4, 4.25, 4.5, 4.75].forEach((t, i) => { const n = [81, 80, 84, 77, 82][i % 5], p = i % 2 ? .5 : -.5; nota(n, t, .22, .13, 'sine', 9000, mel, .003, p); nota(n - 5, t + .07, .25, .1, 'sine', 9000, mel, .003, p); });
  aire(4, 1.9, .34, 300, 8000, 'bandpass', .9, true); { const o = c.createOscillator(), g = c.createGain(); o.type = 'sawtooth'; o.frequency.setValueAtTime(110, 4); o.frequency.exponentialRampToValueAtTime(880, 5.9); g.gain.setValueAtTime(.0001, 4); g.gain.exponentialRampToValueAtTime(.09, 5.85); g.gain.linearRampToValueAtTime(0, 5.92); o.connect(g).connect(salida); o.start(4); o.stop(6); }

  // Desde el logo: Fa, Sol, La menor, Do
  const AC = [[53, 60, 64, 69], [55, 59, 62, 67], [57, 60, 64, 71], [48, 55, 64, 67]], BAJO = [41, 43, 45, 36];
  const acorde = (k, t, d, v, corte) => AC[k].forEach((n, i) => [-7, 7].forEach(q => nota(n, t, d, v, 'sawtooth', corte, mel, .04, q / 14 + (i - 1.5) * .15, q)));
  golpe(6); acorde(3, 6, 7, .06, 2600); [72, 76, 79, 84, 88].forEach((n, i) => nota(n, 6.05 + i * .09, 3.5, .1, 'sine', 9000, mel, .004, (i - 2) * .25)); barrido(8);
  for (let b = 0; b < 9; b++) { // compases de 2 s, de 8 a 25,5
    const t = 8 + b * 2, k = b % 4, sofa = t >= 22, fin = 25.5;
    acorde(k, t, 1.9, .05, sofa ? 1500 : 2300 + b * 160);
    for (let i = 0; i < 4; i++) { const q = t + i * .5; if (q >= fin) break; if (!(q >= 22 && q < 22.5)) bombo(q, .8); if (i % 2 && !(sofa && q < 23)) palma(q); plato(q + .25, .16); if (b > 1) { plato(q + .125, .06); plato(q + .375, .06); } }
    for (let i = 0; i < 8; i++) { const q = t + i * .25; if (q >= fin) break; nota(BAJO[k] + (i % 8 === 7 ? 12 : 0), q, .2, i % 2 ? .3 : .16, 'sawtooth', 420, mel); nota(BAJO[k], q, .2, .2, 'sine', 400, mel); }
    for (let i = 0; i < 16; i++) { const q = t + i * .125; if (q >= fin) break; if ([1, 4, 7, 9, 12].includes(i) && b < 2) continue; nota(AC[k][[0, 2, 1, 3, 2, 3, 1, 2][i % 8]] + 12 + (i % 16 > 11 ? 12 : 0), q, .2, .075, 'triangle', 6000, mel, .003, i % 2 ? .45 : -.45); }
  }
  // Melodía principal
  [[12.5, 76, .4], [13, 79, .4], [13.5, 81, .8], [14.5, 79, .4], [15, 76, .8], [16, 84, .7], [17, 83, .4], [17.5, 79, .8], [18.5, 81, .4], [19, 84, .8], [20, 88, .7], [21, 86, .4], [21.5, 84, .8], [23.5, 79, .4], [24, 81, .4], [24.5, 84, .4], [25, 86, .5]].forEach(([t, n, d]) => { nota(n, t, d, .1, 'sine', 9000, mel, .008); nota(n, t, d, .04, 'sawtooth', 3200, mel, .008); });
  [12.5, 16, 19.5, 22.5].forEach(barrido); [12.5, 16, 19.5, 22.72].forEach(t => aire(t, .8, .12, 9000, 3000, 'highpass', .4));
  for (let i = 0; i < 8; i++) aire(13.1 + i * .11, .02, .4, 2600 + az() * 900, 2400, 'bandpass', 3); // teclas
  for (let i = 0; i < 9; i++) nota(84 + [0, 2, 4, 7, 9, 12, 14, 16, 19][i], 8.75 + i * .125, .25, .05, 'sine', 9000, mel, .003, (i - 4) * .18); // tiendas
  // Cuatro golpes, uno por ventaja, y acorde final
  [25.5, 26, 26.5, 27].forEach((t, i) => { golpe(t, .75); palma(t); AC[i].forEach(n => nota(n + 12, t, .42, .08, 'sawtooth', 3600)); });
  barrido(27.6); golpe(27.6); AC[3].forEach((n, i) => { nota(n, 27.6, 9, .1, 'sawtooth', 2200, mel, .02, (i - 1.5) * .3); nota(n + 12, 27.6, 9, .07, 'triangle', 6000); }); [72, 76, 79, 84, 88, 91].forEach((n, i) => nota(n, 27.7 + i * .1, 4, .09, 'sine', 9000, mel, .004, (i - 2.5) * .25)); nota(96, 28.6, 1.2, .07, 'sine', 9000);
  salida.gain.setValueAtTime(1, 29.2); salida.gain.linearRampToValueAtTime(0, 30);

  const b = await c.startRendering(); let pico = 0, e = 0; const L = [b.getChannelData(0), b.getChannelData(1)];
  for (const d of L) for (const x of d) { pico = Math.max(pico, Math.abs(x)); e += x * x; }
  // Volumen parejo para móvil, con los picos redondeados para que nada sature
  const g = .17 / Math.sqrt(e / b.length / 2); for (const d of L) for (let i = 0; i < d.length; i++) d[i] = .92 * Math.tanh(d[i] * g / .92);
  return b;
}
