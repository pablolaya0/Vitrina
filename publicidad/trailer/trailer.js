/* Vitrina - Copyright (C) 2026 pablolaya_
   SPDX-License-Identifier: GPL-3.0-only */
'use strict';
/* Tráiler de 30 s a 60 fps. El guion se cuenta en pulsos de la canción (83,01 por minuto): el pulso 8 es
   donde entra la base, y ahí aparece el logo. Todo se calcula a partir del instante, fotograma a fotograma. */
const TOTAL = 1800, errores = [], PULSO = 60 / 83.01, b = k => .04 + k * PULSO;
addEventListener('error', e => errores.push(e.message));
const $ = s => document.querySelector(s), marco = $('iframe'), W = () => marco.contentWindow;
const lim = (x, a = 0, z = 1) => Math.max(a, Math.min(z, x)), mez = (a, z, k) => a + (z - a) * k;
const tr = (t, a, z) => lim((t - a) / (z - a)), sale = x => 1 - (1 - x) ** 4, entra = x => x ** 3, suave = x => x < .5 ? 16 * x ** 5 : 1 - (-2 * x + 2) ** 5 / 2;
const muelle = x => x <= 0 ? 0 : 1 - Math.exp(-6.5 * x) * Math.cos(9 * x);
const nodo = (html, padre) => { const d = document.createElement('template'); d.innerHTML = html.trim(); return padre.appendChild(d.content.firstChild); };
const golpeP = t => { const k = (t - .04) / PULSO; return k < 0 ? 0 : Math.exp(-(k % 1) * 5); };

/* ---------- blanco o negro ---------- */
// Desde cada pulso, el fondo pasa a ese tono (0 negro, 1 blanco)
const TONOS = [[-9, 0], [8, 1], [11, 0], [16, 1], [20, 0], [24, 1], [28, 0], [32, 1], [33, 0], [34, 1], [35, 0], [36, 0]];
function tono(t) { let i = TONOS.length - 1; while (t < b(TONOS[i][0])) i--; const [k, v] = TONOS[i], a = i ? TONOS[i - 1][1] : v; return mez(a, v, sale(tr(t, b(k), b(k) + .22))); }
function fondo(t) {
  const c = tono(t); liquido({ t: t + 4, claro: c, pulso: golpeP(t), agita: t < b(8) ? tr(t, b(3), b(8)) : 0 });
  const B = document.body.style; B.setProperty('--t', c > .5 ? '#0b0b0c' : '#fff');
  B.setProperty('--metal', c > .5 ? 'linear-gradient(100deg,#000,#66666c 18%,#0c0c0d 34%,#4d4d53 52%,#000 68%,#6c6c73 84%,#000)' : 'linear-gradient(100deg,#fff,#a9a9b1 18%,#fff 34%,#b6b6be 52%,#fff 68%,#a2a2aa 84%,#fff)');
}

/* ---------- textos ---------- */
const TEXTOS = [
  [-2, 3, 210, ['¿Dónde tenía', 'yo *ese juego?*']], [3, 5.5, 210, ['Un launcher', 'para *cada cosa*']], [5.5, 7.7, 210, ['Y ninguno', 'los tiene *todos*']],
  [11, 16, 170, ['Todos tus juegos', 'en *un solo sitio*']], [16, 20, 180, ['Encuéntralos', '*al instante*']], [20, 24, 180, ['Cada juego,', '*como se merece*']],
  [24, 28, 180, ['Mira cuánto', '*has jugado*']], [28, 32, 210, ['Del escritorio', '*al sofá*']],
].map(([a, z, y, l], i) => {
  if (HORIZ) y = [90, 90, 90, 285, 420, 420, 420, 360][i];
  const el = nodo(`<div class="txt${i > 2 ? ' lado' : ''}" style="top:${y}px">${l.map(x => `<div>${x.replace(/\*(.+)\*/, (_, r) => r.split(' ').map(w => '§' + w).join(' ')).split(' ').map(w => `<span>${w[0] === '§' ? `<em>${w.slice(1)}</em>` : w}</span>`).join('<span> </span>')}</div>`).join('')}</div>`, $('#textos'));
  return { a: b(a), b: b(z), el, p: [...el.querySelectorAll('span')].filter(s => s.textContent.trim()) };
});
function textos(t) {
  for (const x of TEXTOS) {
    const on = t >= x.a && t < x.b; x.el.style.display = on ? '' : 'none'; if (!on) continue;
    const fuera = entra(tr(t, x.b - .2, x.b));
    x.p.forEach((s, i) => { const k = sale(tr(t, x.a + i * .06, x.a + i * .06 + .5)); s.style.opacity = k * (1 - fuera); s.style.transform = `translateY(${(1 - k) * 80 - fuera * 60}px) scale(${mez(.88, 1, k)})`; s.style.filter = k < 1 || fuera ? `blur(${(1 - k) * 16 + fuera * 10}px)` : ''; const e = s.firstElementChild; if (e) e.style.backgroundPosition = `${t * 34 + i * 12}% 0`; });
  }
}

/* ---------- el problema: nueve launchers ---------- */
const NOMBRES = { steam: 'Steam', epicgames: 'Epic Games', gogdotcom: 'GOG', xbox: 'Xbox', ubisoft: 'Ubisoft Connect', ea: 'EA app', battledotnet: 'Battle.net', riotgames: 'Riot Games', itchdotio: 'itch.io' }, SVG = {};
const LANH = [[90, 420], [1180, 440], [620, 640], [1230, 820], [640, 410], [110, 640], [1160, 620], [60, 840], [650, 850], [350, 520], [900, 740], [930, 390], [330, 760], [1010, 560], [240, 400], [700, 560]]; // sitios en horizontal
const MX = AN / 2, MY = hv(960, 580); // hacia donde se hunden
const LAN = [ // pulso, x, y, giro, logo, detalle
  [-2, 60, 650, -5, 'steam', 'Actualizando…'], [-1.6, 390, 930, 5, 'epicgames', 'Inicia sesión'], [.5, 40, 1210, 4, 'ea', 'Actualizando…'], [1, 400, 1440, -4, 'ubisoft', 'Inicia sesión'],
  [1.5, 380, 690, 6, 'xbox', 'Abriendo…'], [2, 50, 960, -6, 'gogdotcom', 'Sincronizando…'], [2.5, 370, 1190, 3, 'battledotnet', 'Actualizando…'], [3, 60, 1460, 5, 'riotgames', 'Inicia sesión'], [3.5, 220, 800, -3, 'itchdotio', 'Actualizando…'],
  [4, 330, 1060, 7, 'steam', 'Abriendo…'], [4.5, 90, 1320, -7, 'epicgames', 'Actualizando…'], [5, 400, 620, -5, 'ea', 'Inicia sesión'], [5.5, 30, 760, 6, 'ubisoft', 'Actualizando…'], [6, 390, 1330, -4, 'xbox', 'Sincronizando…'], [6.25, 80, 1110, 5, 'gogdotcom', 'Abriendo…'], [6.5, 360, 880, -6, 'battledotnet', 'Inicia sesión'],
].map(([a, x, y, g, id, d], i) => { if (HORIZ) [x, y] = LANH[i]; return { a: b(a), x, y, g, id, d }; });
function caos(t) {
  const fin = b(8); $('#caos').style.display = t < fin ? '' : 'none'; if (t >= fin) return;
  const h = entra(tr(t, b(7.2), fin)), tiem = tr(t, b(5), fin) * 9;
  LAN.forEach((w, i) => {
    w.el.style.display = t >= w.a ? '' : 'none'; if (t < w.a) return;
    const k = muelle((t - w.a) * 2), giro = w.g + Math.sin(t * 1.3 + i) * 1.6 + h * (i % 2 ? 260 : -260), ang = h * 2.4, dx = w.x + Math.sin(t * 1.1 + i * 1.7) * 14 + Math.sin(t * 47 + i * 9) * tiem - (MX - 320), dy = w.y + Math.cos(t * .9 + i * 2.1) * 18 + Math.cos(t * 53 + i * 5) * tiem - (MY - 95);
    const x = MX - 320 + (dx * Math.cos(ang) - dy * Math.sin(ang)) * (1 - h), y = MY - 95 + (dx * Math.sin(ang) + dy * Math.cos(ang)) * (1 - h);
    w.el.style.transform = `translate(${x}px,${y}px) rotate(${giro}deg) scale(${mez(.4, 1, k) * (1 - h * .97)})`;
  });
}

/* ---------- la app ---------- */
const CAM = (HORIZ ? [
  [10.6, 614, 0, 1325, 1200, .85, 38, 0], [12, 614, 0, 1325, 190, .88, 8, -7], [15.6, 614, 0, 1325, 175, .91, 3, 7],
  [16.7, 0, 0, 830, 130, 1.25, 0, 0], [19.8, 0, 0, 830, 112, 1.3, 0, 0],
  [20.7, 0, 0, 830, 130, 1.25, 0, 0], [23.8, 0, 0, 830, 100, 1.32, 0, 0],
  [24.6, 0, 0, 830, 130, 1.25, 0, 0], [27.7, 0, 0, 830, 112, 1.3, 0, 0], [28.02, 0, 0, 830, 1180, 1.15, 14, 0],
] : [ // pulso, fx, fy, sx, sy, escala, giro X, giro Y
  [10.6, 464, 0, 540, 2080, 1, 38, 0], [12, 464, 0, 540, 600, 1.05, 8, -7], [15.6, 464, 0, 540, 590, 1.09, 3, 7],
  [16.7, 593, 14, 540, 520, 1.74, 0, 0], [19.8, 593, 14, 540, 505, 1.79, 0, 0],
  [20.7, 593, 14, 540, 540, 1.74, 0, 0], [23.8, 593, 14, 540, 510, 1.82, 0, 0],
  [24.6, 593, 14, 540, 520, 1.74, 0, 0], [27.7, 593, 14, 540, 500, 1.79, 0, 0], [28.02, 593, 14, 540, 2050, 1.6, 14, 0],
]).map(([k, ...r]) => [b(k), ...r]);
const SOFA = b(28.02), FIN = b(32);
function camara(t) {
  const v = $('#ventana'); let c, op = 1;
  if (t >= SOFA) { const k = sale(tr(t, SOFA, b(29))), f = entra(tr(t, FIN - .28, FIN)); c = [hv(464, 614), hv(394, 359), hv(540, 1315), mez(hv(2000, 1600), hv(1010, 540), k) - f * 60, mez(hv(.95, .76), hv(1.09, .88), k) + (t - SOFA) * .01 + f * .6, (1 - k) * 30, Math.sin((t - SOFA) * 1.2) * 6]; op = 1 - f; }
  else { let i = 0; while (i < CAM.length - 2 && t >= CAM[i + 1][0]) i++; const A = CAM[i], B = CAM[i + 1], q = tr(t, A[0], B[0]), k = i === 0 ? sale(q) : i === CAM.length - 2 ? entra(q) : B[0] - A[0] < 1 ? suave(q) : q; c = A.slice(1).map((x, j) => mez(x, B[j + 1], k)); }
  const [fx, fy, sx, sy, s, rx, ry] = c; v.style.opacity = t < CAM[0][0] || t >= FIN ? 0 : op;
  v.style.transformOrigin = `${fx}px ${fy}px`; v.style.transform = `translate(${sx - fx}px,${sy - fy}px) perspective(2400px) rotateX(${rx}deg) rotateY(${ry}deg) scale(${s * (1 + golpeP(t) * .006)})`;
  const cada = b(12), z = ((t - cada) / (PULSO * 4)) % 1; $('#brillo i').style.transform = `translateX(${mez(-700, hv(1500, 1800), suave(lim(z * 1.8)))}px) skewX(-18deg)`; $('#brillo').style.opacity = t > cada ? 1 : 0;
}
let vista = null; const desliza = (a, z, y0, y1) => { const v = w$('#view'), tope = HORIZ ? v.scrollHeight - v.clientHeight : 1e9; vista = { a: b(a), b: b(z), y0: Math.min(y0, tope), y1: Math.min(y1, tope) }; };
const w$ = s => W().document.querySelector(s), js = c => W().eval(c);
function escribe(s) { const q = w$('#q'); q.value = s; q.dispatchEvent(new (W().Event)('input', { bubbles: true })); }
const NEGRO = "setting({theme:'dark',accent:'#e4e4e8'});", BLANCO = "setting({theme:'light',accent:'#1c1c1f'});", BUSCA = 'batman';
const GUION = [
  [10.7, () => js("go('settings');go('library')")], [12.6, () => desliza(12.6, 15.4, 0, 900)], [15.8, () => { desliza(15.8, 16.3, 900, 0); }], [16, () => js(BLANCO)],
  ...[...BUSCA].map((_, i) => [16.75 + i * .25, () => escribe(BUSCA.slice(0, i + 1))]),
  [20, () => js(NEGRO + "ui.q='';openGame(S.games[0].id)")], [22, () => w$('[data-a=fav]').click()], [22.4, () => desliza(22.4, 23.8, 0, 210)],
  [24, () => js(BLANCO + "go('stats')")],
  [28.02, () => { $('#ventana').style.height = hv('788px', '718px'); js(NEGRO + "go('library');setting({padLayout:'xbox'});big.padOn=true;big.open()"); }],
  [29, () => js("big.do('right')")], [30, () => js("setting({padLayout:'playstation'});big.do('right')")], [31, () => js("setting({padLayout:'nintendo'});big.do('right')")],
].map(([k, f]) => [b(k), f]).sort((x, y) => x[0] - y[0]);
let hecho = 0;
function app(t) {
  while (hecho < GUION.length && GUION[hecho][0] <= t + 1e-6) GUION[hecho++][1]();
  if (vista) { const k = tr(t, vista.a, vista.b), e = k < .5 ? 2 * k * k : 1 - (-2 * k + 2) ** 2 / 2; w$('#view').scrollTop = mez(vista.y0, vista.y1, e); if (k === 1) vista = null; }
}

/* ---------- logos de las tiendas y mandos ---------- */
let CHIPS = [];
function chips(t) { for (const c of CHIPS) { const on = t >= c.a && t < c.b + .25; c.el.style.visibility = on ? '' : 'hidden'; if (!on) continue; const k = muelle((t - c.a) * 1.9), f = entra(tr(t, c.b, c.b + .25)); c.el.style.transform = `translateY(${(1 - k) * 90 + Math.sin(t * 2 + c.i * .7) * 6 - f * 60}px) scale(${mez(.2, 1, k) * (1 - f)}) rotate(${(1 - k) * 40}deg)`; } }

/* ---------- gotas de cristal ---------- */
// Lentes que cruzan la pantalla en cada corte y deforman lo que tienen debajo
const CORTES = [11, 16, 20, 24, 28, 36].map((k, i) => ({ t: b(k), i }));
const lente = nodo('<div class="gota" style="width:980px;height:980px"></div>', $('#gotas')); refracta(lente, 980, 980, 490, 430, 340, 0, 1.3);
const GOTAS = hv([[170, 150, 1650, 0], [240, 880, 1730, 2], [120, 930, 590, 4], [90, 130, 560, 5]], [[170, 170, 880, 0], [240, 1730, 880, 2], [120, 1740, 210, 4], [90, 190, 230, 5]]).map(([d, x, y, f]) => { const el = nodo(`<div class="gota" style="width:${d}px;height:${d}px"></div>`, $('#gotas')); refracta(el, d, d, d / 2, d * .46, d * .9); return { d, x, y, f, el }; });
function gotas(t) {
  const c = CORTES.find(c => t > c.t - .42 && t < c.t + .5); lente.style.display = c ? '' : 'none';
  if (c) { const k = (t - c.t + .42) / .92, s = c.i % 2 ? 1 : -1, e = k + Math.sin(k * 6.283) * .07; lente.style.transform = `translate(${AN / 2 - 490 + s * mez(-hv(1250, 1650), hv(1250, 1650), e)}px,${AL / 2 - 490 + mez(hv(620, 360), -hv(620, 360), e)}px) scale(${1 + Math.sin(k * 3.1416) * .25},${1 + Math.sin(k * 3.1416) * .12})`; }
  const on = t < b(8) || (t >= b(8) && t < b(11)) || t >= b(36);
  for (const g of GOTAS) { g.el.style.display = on ? '' : 'none'; if (on) g.el.style.transform = `translate(${g.x - g.d / 2 + Math.sin(t * .8 + g.f) * 60}px,${g.y - g.d / 2 + Math.cos(t * .65 + g.f * 1.4) * 80}px) scale(${1 + Math.sin(t * 1.7 + g.f) * .07 + golpeP(t) * .06},${1 - Math.sin(t * 1.7 + g.f) * .07 + golpeP(t) * .06})`; }
}

/* ---------- ventajas y cierre ---------- */
const VENTAJAS = ['Gratis', 'Sin cuentas', 'Sin anuncios', 'Código abierto'].map((n, i) => ({ a: b(32 + i), el: nodo(`<div class="golpe cristal" style="${HORIZ ? `left:${100 + i % 2 * 880}px;top:${300 + (i >> 1) * 264}px` : `top:${470 + i * 250}px`}">${n}</div>`, $('#final')) }));
{ const f = refracta(null, hv(900, 840), 216, 108, 90, 150, 3); VENTAJAS.forEach(v => { v.el.style.backdropFilter = f; }); }
function cierre(t) {
  const fin = b(36);
  VENTAJAS.forEach((g, i) => { const on = t >= g.a && t < fin; g.el.style.display = on ? '' : 'none'; if (!on) return; const k = muelle((t - g.a) * 2.2), f = entra(tr(t, fin - .22, fin)); g.el.style.transform = `translate(${(i % 2 ? 1 : -1) * ((1 - k) * 500 + f * 1100)}px,${Math.sin(t * 2 + i) * 7}px) scale(${mez(.6, 1, k)},${mez(1.3, 1, k)})`; });
  const uno = t >= b(8) && t < b(11.1), dos = t >= fin, on = uno || dos;
  for (const s of ['#marca', '#nombre']) $(s).style.display = on ? '' : 'none'; $('#lema').style.display = $('#pie').style.display = dos ? '' : 'none'; if (!on) return;
  const a = uno ? b(8) : fin, k = muelle((t - a) * 1.5), f = uno ? entra(tr(t, b(10.4), b(11))) : 0, l = sale(tr(t, a + .2, a + 1)), y = uno ? hv(620, 210) : hv(370, 325), ln = dos && HORIZ; $('#final').classList.toggle('dos', dos);
  $('#marca').style.cssText = `top:${y - f * 700}px;opacity:${lim(k * 3) * (1 - f)};transform:perspective(1400px) rotateY(${(1 - k) * 70 + Math.sin((t - a) * 1.5) * 9}deg) rotateX(${Math.cos((t - a) * 1.2) * 5}deg) scale(${mez(.3, 1, k) * (1 + golpeP(t) * .03)})`;
  $('#nombre').style.cssText = `top:${ln ? 255 : y + hv(500, 480) - f * 700}px;opacity:${l * (1 - f)};letter-spacing:${mez(.6, .24, l)}em;text-indent:${ln ? 0 : mez(.6, .24, l)}em`;
  if (dos) { const m = sale(tr(t, b(37), b(37) + .6)), p = muelle((t - b(38)) * 1.7); $('#lema').style.cssText = `top:${hv(1080, 455)}px;opacity:${m};transform:translateY(${(1 - m) * 60}px)`; $('#pie').style.cssText = `top:${hv(1300, 695)}px;transform-origin:${hv('50%', '200px')} 50%;visibility:${p ? '' : 'hidden'};transform:scale(${mez(.3, 1, p) * (1 + golpeP(t) * .025)})`; }
}
const DESTELLOS = [[8, 1, .6]].map(([k, o, d]) => [b(k), o, d]);
function destello(t) { $('#destello').style.opacity = Math.max(...DESTELLOS.map(([a, o, d]) => t < a ? 0 : o * (1 - tr(t, a, a + d)) ** 2)); }

async function listo() {
  await document.fonts.ready;
  for (const n in NOMBRES) { const x = new DOMParser().parseFromString(await (await fetch(`/logos/${n}.svg`)).text(), 'image/svg+xml').querySelector('path').getAttribute('d'); SVG[n] = `<svg viewBox="0 0 24 24"><path d="${x}"/></svg>`; }
  const fl = refracta(null, 640, 190, 44, 60, 110, 5); for (const w of LAN) { w.el = nodo(`<div class="lan cristal"><i>${SVG[w.id]}</i><div>${NOMBRES[w.id]}<small>${w.d}</small></div></div>`, $('#caos')); w.el.style.backdropFilter = fl; }
  const f1 = nodo(`<div class="fila tiendas" style="top:${hv(438, 540)}px"></div>`, $('#chips')), f3 = nodo(`<div class="fila" style="top:${hv(1480, 620)}px"></div>`, $('#chips')), fc = refracta(null, 92, 92, 30, 30, 50, 3);
  CHIPS = Object.keys(NOMBRES).map((n, i) => ({ a: b(11.75 + i * .25), b: b(15.6), i, el: nodo(`<div class="logo cristal" style="position:relative">${SVG[n]}</div>`, f1) })).concat(['Xbox', 'PlayStation', 'Nintendo'].map((n, i) => ({ a: b(29 + i), b: b(31.7), i, el: nodo(`<div class="pad cristal" style="position:relative">${n}</div>`, f3) })));
  CHIPS.slice(0, 9).forEach(c => { c.el.style.backdropFilter = fc; }); CHIPS.slice(9).forEach(c => { c.el.style.backdropFilter = 'blur(12px)'; }); $('#pie span').style.backdropFilter = 'blur(8px)';
  for (let i = 0; i < 100 && !(W().reloj && w$('.card')); i++) { await W().reloj?.avanza(-9000 + i * 16); await new Promise(r => setTimeout(r, 30)); }
  await Promise.all(W().eval('JUEGOS').flatMap(g => ['c.jpg', 'h.jpg', 'l.png'].map(k => { const i = new Image(); i.src = `/media/${g.id}-${k}`; return i.decode(); })));
  await W().reloj.avanza(-1000); return W().document.querySelectorAll('.card').length + ' juegos';
}
async function cuadro(n) {
  const t = n / 60; app(t); fondo(t); caos(t); camara(t); chips(t); cierre(t); textos(t); gotas(t); destello(t);
  await W().reloj.avanza(n * 1000 / 60); return n;
}
// Si el navegador se salta un fotograma, un punto casi invisible en la esquina le obliga a mandarlo de nuevo
const punto = nodo('<i style="position:absolute;right:0;bottom:0;width:1px;height:1px;background:#8881"></i>', document.body);
function repite() { punto.style.background = punto.style.background.includes('0.07') ? '#8882' : '#8881'; return punto.style.background; }
