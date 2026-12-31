/* Vitrina - Copyright (C) 2026 pablolaya_
   SPDX-License-Identifier: GPL-3.0-only */
'use strict';
/* Codifica los fotogramas en H.264 y la música en AAC con WebCodecs, y los une en un MP4. */
const IDIOMA = location.search === '?en' ? '-en' : ''; // sufijo de los vídeos
const junta = l => { const r = new Uint8Array(l.reduce((a, x) => a + x.length, 0)); let p = 0; for (const x of l) { r.set(x, p); p += x.length; } return r; };
const n8 = (...v) => new Uint8Array(v), n16 = (...v) => n8(...v.flatMap(x => [x >> 8 & 255, x & 255])), n32 = (...v) => { const r = new DataView(new ArrayBuffer(v.length * 4)); v.forEach((x, i) => r.setUint32(i * 4, x)); return new Uint8Array(r.buffer); };
const tx = s => new TextEncoder().encode(s), caja = (t, ...d) => { const b = junta(d); return junta([n32(b.length + 8), tx(t), b]); }, llena = (t, f, ...d) => caja(t, n32(f), ...d);
const MAT = n32(0x10000, 0, 0, 0, 0x10000, 0, 0, 0, 0x40000000);
function pista(p, id, dur, off) { // p: {tipo, escala, muestras:[{d,n,k}], entrada, w, h}
  const m = p.muestras, tot = m.reduce((a, x) => a + x.n, 0), v = p.tipo === 'vide';
  const stts = []; for (const x of m) stts.length && stts.at(-1)[1] === x.n ? stts.at(-1)[0]++ : stts.push([1, x.n]);
  const cl = m.map((x, i) => x.k ? i + 1 : 0).filter(Boolean);
  return caja('trak', llena('tkhd', 3, n32(0, 0, id, 0, dur, 0, 0), n16(0, 0, v ? 0 : 256, 0), MAT, n32(v ? p.w * 65536 : 0, v ? p.h * 65536 : 0)),
    caja('mdia', llena('mdhd', 0, n32(0, 0, p.escala, tot), n16(0x55c4, 0)), llena('hdlr', 0, n32(0), tx(p.tipo), n32(0, 0, 0), tx('Vitrina\0')),
      caja('minf', v ? llena('vmhd', 1, n16(0, 0, 0, 0)) : llena('smhd', 0, n16(0, 0)), caja('dinf', llena('dref', 0, n32(1), llena('url ', 1))),
        caja('stbl', llena('stsd', 0, n32(1), p.entrada), llena('stts', 0, n32(stts.length, ...stts.flat())), ...(v ? [llena('stss', 0, n32(cl.length, ...cl))] : []),
          llena('stsc', 0, n32(p.trozos.length, ...p.trozos.flatMap((t, i) => [i + 1, t.n, 1]))), llena('stsz', 0, n32(0, m.length, ...m.map(x => x.d.length))), llena('stco', 0, n32(p.trozos.length, ...p.trozos.map(t => t.p + off)))))));
}
function mp4(V, A, segundos) {
  // Vídeo y audio intercalados cada medio segundo
  const datos = []; let pos = 0; for (const p of [V, A]) { p.trozos = []; p.i = 0; p.t = 0; }
  for (let s = .5; V.i < V.muestras.length || A.i < A.muestras.length; s += .5) for (const p of [V, A]) { const t = { p: pos, n: 0 }; while (p.i < p.muestras.length && p.t < s * p.escala) { const x = p.muestras[p.i++]; datos.push(x.d); pos += x.d.length; p.t += x.n; t.n++; } if (t.n) p.trozos.push(t); }
  const ftyp = caja('ftyp', tx('isom'), n32(512), tx('isomiso2avc1mp41')), dur = segundos * 1000;
  const moov = off => caja('moov', llena('mvhd', 0, n32(0, 0, 1000, dur, 0x10000), n16(256, 0), n32(0, 0), MAT, n32(0, 0, 0, 0, 0, 0, 3)), pista(V, 1, dur, off), pista(A, 2, dur, off));
  return new Blob([ftyp, moov(ftyp.length + moov(0).length + 8), n32(pos + 8), tx('mdat'), ...datos], { type: 'video/mp4' });
}
async function sonido(conCancion) {
  const b = await musica(conCancion), A = { tipo: 'soun', escala: 48000, muestras: [] }; let desc;
  const e = new AudioEncoder({ error: x => { throw x; }, output: (c, m) => { desc ??= m.decoderConfig?.description; const d = new Uint8Array(c.byteLength); c.copyTo(d); A.muestras.push({ d, n: 1024, k: 1 }); } });
  e.configure({ codec: 'mp4a.40.2', sampleRate: 48000, numberOfChannels: 2, bitrate: 192000 });
  for (let i = 0; i < b.length; i += 4800) { const n = Math.min(4800, b.length - i), d = new Float32Array(n * 2); d.set(b.getChannelData(0).subarray(i, i + n)); d.set(b.getChannelData(1).subarray(i, i + n), n); e.encode(new AudioData({ format: 'f32-planar', sampleRate: 48000, numberOfFrames: n, numberOfChannels: 2, timestamp: i / 48000 * 1e6, data: d })); }
  await e.flush(); const asc = new Uint8Array(desc.buffer ?? desc, desc.byteOffset ?? 0, desc.byteLength), dsc = (t, ...d) => { const x = junta(d); return junta([n8(t, x.length), x]); };
  A.muestras.length = Math.min(A.muestras.length, Math.ceil(30 * 48000 / 1024));
  A.entrada = caja('mp4a', n32(0), n16(0, 1), n32(0, 0), n16(2, 16, 0, 0), n32(48000 * 65536 >>> 0), llena('esds', 0, dsc(3, n16(2), n8(0), dsc(4, n8(0x40, 0x15, 0, 0, 0), n32(256000, 192000), dsc(5, asc)), dsc(6, n8(2)))));
  return A;
}
async function codificar(total, fps) {
  const A = await sonido(true), F = await sonido(false), V = { tipo: 'vide', escala: fps * 256, muestras: [], w: 1080, h: 1920 }; let cfg, falla;
  const e = new VideoEncoder({ error: x => { falla = x; }, output: (c, m) => { if (m?.decoderConfig) cfg ??= m.decoderConfig; const d = new Uint8Array(c.byteLength); c.copyTo(d); V.muestras.push({ d, n: 256, k: c.type === 'key' }); } });
  const base = { width: 1080, height: 1920, framerate: fps, bitrate: 18e6, bitrateMode: 'variable', latencyMode: 'quality', avc: { format: 'avc' } };
  let usa; for (const codec of ['avc1.64002a', 'avc1.4d002a', 'avc1.42002a']) for (const hardwareAcceleration of ['prefer-hardware', 'no-preference']) { const c = { ...base, codec, hardwareAcceleration }; if (!usa && (await VideoEncoder.isConfigSupported(c)).supported) usa = c; }
  if (!usa) throw new Error('Este navegador no codifica H.264'); e.configure(usa);
  for (let n = 0; n < total; n++) {
    const r = await fetch('/cuadro/' + n); if (!r.ok) throw new Error('Falta el fotograma ' + n);
    const im = await createImageBitmap(await r.blob()), f = new VideoFrame(yuv(im), { format: 'I420', codedWidth: 1080, codedHeight: 1920, colorSpace: { primaries: 'bt709', transfer: 'bt709', matrix: 'bt709', fullRange: false }, timestamp: Math.round(n * 1e6 / fps), duration: Math.round(1e6 / fps) }); im.close();
    e.encode(f, { keyFrame: n % fps === 0 }); f.close(); while (e.encodeQueueSize > 6) await new Promise(r => e.addEventListener('dequeue', r, { once: true })); if (falla) throw falla;
  }
  await e.flush(); const d = cfg.description, avcC = new Uint8Array(d.buffer ?? d, d.byteOffset ?? 0, d.byteLength), cs = cfg.colorSpace ?? {};
  const P = { bt709: 1, smpte170m: 6 }[cs.primaries] ?? 1, M = { bt709: 1, smpte170m: 6 }[cs.matrix] ?? 1;
  V.entrada = caja('avc1', n32(0), n16(0, 1), n32(0, 0, 0, 0), n16(1080, 1920), n32(0x480000, 0x480000, 0), n16(1), new Uint8Array(32), n16(24, 0xffff), caja('avcC', avcC), caja('colr', tx('nclx'), n16(P, 1, M), n8(cs.fullRange ? 128 : 0)));
  const b = mp4(V, A, total / fps); await fetch('/vitrina-trailer-bn' + IDIOMA + '.mp4', { method: 'POST', body: b }); await fetch('/vitrina-trailer-bn-sin-cancion' + IDIOMA + '.mp4', { method: 'POST', body: mp4(V, F, total / fps) });
  return `${V.muestras.length} fotogramas, ${usa.codec} (${usa.hardwareAcceleration}), ${(b.size / 1e6).toFixed(1)} MB, color ${JSON.stringify(cs)}`;
}
async function escucha() { const b = await musica(), o = []; for (let s = 0; s < 30; s++) { let e = 0, p = 0; for (const x of b.getChannelData(0).subarray(s * 48000, (s + 1) * 48000)) { e += x * x; p = Math.max(p, Math.abs(x)); } o.push(`${s}: ${(10 * Math.log10(e / 48000 + 1e-9)).toFixed(0)}/${p.toFixed(2)}`); } return o.join('  '); }
/* RGB a YUV 4:2:0 en BT.709 con rango de vídeo, que es lo que esperan los móviles y TikTok */
const Lz = document.createElement('canvas').getContext('2d', { willReadFrequently: true });
function yuv(im) {
  const w = 1080, h = 1920; if (Lz.canvas.width !== w || Lz.canvas.height !== h) { Lz.canvas.width = w; Lz.canvas.height = h; }
  Lz.drawImage(im, 0, 0); const p = Lz.getImageData(0, 0, w, h).data, o = new Uint8Array(w * h * 1.5); let y = 0, u = w * h, v = u + u / 4;
  for (let i = 0; i < p.length; i += 4) o[y++] = 16.5 + .18259 * p[i] + .61423 * p[i + 1] + .06201 * p[i + 2];
  for (let j = 0; j < h; j += 2) for (let i = 0; i < w; i += 2) {
    const a = (j * w + i) * 4, b = a + w * 4, r = p[a] + p[a + 4] + p[b] + p[b + 4], g = p[a + 1] + p[a + 5] + p[b + 1] + p[b + 5], z = p[a + 2] + p[a + 6] + p[b + 2] + p[b + 6];
    o[u++] = 128.5 + (-.10064 * r - .33857 * g + .43922 * z) / 4; o[v++] = 128.5 + (.43922 * r - .39894 * g - .04027 * z) / 4;
  }
  return o;
}
