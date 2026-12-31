/* Vitrina - Copyright (C) 2026 pablolaya_
   SPDX-License-Identifier: GPL-3.0-only */
'use strict';
/* Tráiler de 30 s a 60 fps. Todo se calcula a partir del instante, así que cada fotograma es exacto.
   La música va a 120 pulsos por minuto: los cortes caen en múltiplos de medio segundo. */
const TOTAL = 1800, errores = [];
addEventListener('error', e => errores.push(e.message));
const $ = s => document.querySelector(s), marco = $('iframe'), W = () => marco.contentWindow;
const lim = (x, a = 0, b = 1) => Math.max(a, Math.min(b, x)), mez = (a, b, k) => a + (b - a) * k;
const tr = (t, a, b) => lim((t - a) / (b - a)), sale = x => 1 - (1 - x) ** 4, entra = x => x ** 3, suave = x => x < .5 ? 16 * x ** 5 : 1 - (-2 * x + 2) ** 5 / 2;
const muelle = x => x <= 0 ? 0 : 1 - Math.exp(-6.5 * x) * Math.cos(9 * x);
const nodo = (html, padre) => { const d = document.createElement('template'); d.innerHTML = html.trim(); return padre.appendChild(d.content.firstChild); };

/* ---------- textos: palabra a palabra ---------- */
// [entra, sale, altura, tono, líneas]. Lo que va entre asteriscos se resalta.
const TEXTOS = [
  [-1, 2.5, 200, 'osc', ['¿Dónde tenía', 'yo *ese juego?*']],
  [2.5, 4, 200, 'osc', ['Un launcher', 'para *cada cosa*']],
  [4, 5.6, 200, 'osc', ['Y ninguno', 'los tiene *todos*']],
  [8, 12.5, 170, 'cla', ['Todos tus juegos', 'en *un solo sitio*']],
  [12.5, 16, 170, 'cla', ['Encuéntralos', '*al instante*']],
  [16, 19.5, 170, 'cla', ['Cada juego,', '*como se merece*']],
  [19.5, 22.5, 170, 'cla', ['Mira cuánto', '*has jugado*']],
  [22.5, 25.5, 200, 'osc', ['Del escritorio', '*al sofá*']],
].map(([a, b, y, c, l]) => {
  const el = nodo(`<div class="txt ${c}" style="top:${y}px">${l.map(x => `<div>${x.replace(/\*(.+)\*/, (_, r) => r.split(' ').map(w => '§' + w).join(' ')).split(' ').map(w => `<span>${w[0] === '§' ? `<em>${w.slice(1)}</em>` : w}</span>`).join('<span> </span>')}</div>`).join('')}</div>`, $('#textos'));
  return { a, b, el, p: [...el.querySelectorAll('span')].filter(s => s.textContent.trim()) };
});
function textos(t) {
  for (const x of TEXTOS) {
    const on = t >= x.a && t < x.b; x.el.style.display = on ? '' : 'none'; if (!on) continue;
    const fuera = entra(tr(t, x.b - .22, x.b));
    x.p.forEach((s, i) => { const k = sale(tr(t, x.a + i * .07, x.a + i * .07 + .5)); s.style.opacity = k * (1 - fuera); s.style.transform = `translateY(${(1 - k) * 70 - fuera * 50}px) scale(${mez(.92, 1, k)})`; s.style.filter = k < 1 ? `blur(${(1 - k) * 14}px)` : ''; });
  }
}

/* ---------- el problema ---------- */
const LAN = [ // instante, x, y, giro, color, título, detalle, progreso
  [-.5, 70, 640, -4, '#5b8def', 'Actualizando el launcher…', '43 % · 1,2 GB de 2,8 GB', .43], [-.2, 400, 960, 5, '#e0785a', 'Inicia sesión otra vez', 'Tu sesión ha caducado'],
  [.5, 30, 1260, 3, '#4fae7f', 'Este juego no está aquí', 'Prueba en otra biblioteca'], [1, 420, 700, -3, '#b06be0', 'Verifica tu correo', 'Te hemos enviado un código'],
  [1.5, 150, 1080, 6, '#d8a13a', 'Hay una actualización', 'Reinicia para continuar', .78], [2, 410, 1390, -5, '#5b8def', 'Contraseña incorrecta', 'Te quedan 2 intentos'],
  [2.5, 40, 830, -6, '#dd5577', 'Acepta las condiciones', 'Han cambiado de nuevo'], [2.75, 390, 1130, 4, '#4fae7f', 'Conectando…', 'Tardando más de lo normal', .2],
  [3, 90, 1450, -3, '#b06be0', '¡Ofertas de la semana!', 'Cierra este aviso para jugar'], [3.25, 330, 640, 7, '#e0785a', 'Error de conexión', 'Vuelve a intentarlo'],
  [3.5, 230, 940, -5, '#5b8def', 'Actualizando el launcher…', '44 % · 1,3 GB de 2,8 GB', .44], [3.75, 60, 1220, 5, '#d8a13a', 'Inicia sesión para jugar', 'Otra cuenta más'],
  [4, 400, 1380, -7, '#dd5577', 'Biblioteca vacía', '¿No es esta la tienda?'], [4.25, 120, 720, 4, '#4fae7f', 'Instalando servicios…', 'No cierres esta ventana', .61],
  [4.5, 360, 1050, -4, '#b06be0', 'Actualización necesaria', 'Quedan 38 minutos', .12], [4.75, 200, 1290, 6, '#e0785a', 'Inicia sesión otra vez', 'Tu sesión ha caducado'],
].map(([a, x, y, g, c, t, d, p], i) => ({ a, x, y, g, p, el: nodo(`<div class="lan"><header><i style="background:${c}"></i>Launcher ${i % 9 + 1}<u>×</u></header><div>${t}<small>${d}</small>${p ? `<b><i style="background:${c};width:${p * 100}%"></i></b>` : ''}</div></div>`, $('#caos')) }));
function caos(t) {
  $('#caos').style.display = t < 6 ? '' : 'none'; if (t >= 6) return;
  const h = entra(tr(t, 5.35, 6)), tiem = t > 4 ? (t - 4) * 3 : 0;
  LAN.forEach((w, i) => {
    w.el.style.display = t >= w.a ? '' : 'none'; if (t < w.a) return;
    const k = muelle((t - w.a) * 2.2), giro = w.g + Math.sin(t * 1.3 + i) * .8 + h * (i % 2 ? 200 : -200), cx = 540 - 310, cy = 960 - 110;
    const x = mez(w.x + Math.sin(t * 47 + i * 9) * tiem, cx, h), y = mez(w.y + Math.sin(t * .9 + i * 2) * 9 + Math.cos(t * 53 + i * 5) * tiem, cy, h);
    w.el.style.transform = `translate(${x}px,${y}px) rotate(${giro}deg) scale(${mez(.6, 1, k) * (1 - h)})`; w.el.style.opacity = lim(k * 2);
  });
}

/* ---------- fondos ---------- */
const MANCHAS = [['#claro', '#c9bdf8', 200, 500, .9], ['#claro', '#ffd9bf', 900, 900, .95], ['#claro', '#bfe3ee', 250, 1500, .95], ['#claro', '#f3c6dc', 880, 1750, .7], ['#oscuro', '#5a2f8f', 200, 500, .45], ['#oscuro', '#8f3350', 900, 1400, .4]]
  .map(([p, c, x, y, o]) => ({ x, y, el: nodo(`<i style="background:radial-gradient(closest-side,${c},transparent);opacity:${o}"></i>`, $(p)) }));
function fondo(t) {
  $('#claro').style.opacity = t < 6 ? 0 : t < 22.4 ? 1 : t < 22.7 ? 1 - tr(t, 22.4, 22.7) : t < 25.4 ? 0 : tr(t, 25.4, 25.6);
  MANCHAS.forEach((m, i) => { m.el.style.left = m.x + Math.sin(t * .55 + i * 2) * 170 + 'px'; m.el.style.top = m.y + Math.cos(t * .45 + i * 1.7) * 190 + 'px'; });
}

/* ---------- la app ---------- */
// Cámara: el punto (fx, fy) de la ventana queda en (sx, sy) de la pantalla, con esa escala e inclinación
const CAM = [ // t, fx, fy, sx, sy, escala, giro X, giro Y
  [7.6, 450, 0, 540, 2050, 1.02, 34, 0], [8.7, 450, 0, 540, 670, 1.08, 7, -5], [12.2, 450, 0, 540, 660, 1.12, 3, 5],
  [13, 579, 0, 540, 520, 1.74, 0, 0], [15.9, 579, 0, 540, 510, 1.78, 0, 0],
  [16.6, 579, 0, 540, 530, 1.74, 0, 0], [19.3, 579, 0, 540, 510, 1.8, 0, 0],
  [20, 579, 0, 540, 520, 1.74, 0, 0], [22.2, 579, 0, 540, 500, 1.78, 0, 0],
  [22.75, 450, 0, 540, 2100, 1.1, 24, 0],
];
function camara(t) {
  const v = $('#ventana'); let c;
  if (t >= 22.75) { const k = sale(tr(t, 22.75, 23.5)), f = entra(tr(t, 25.2, 25.5)); c = [450, 380, 540, mez(1900, 1020, k) - f * 60, mez(1, 1.12, k) + (t - 23.5) * .012 + f * .5, (1 - k) * 25, Math.sin((t - 23) * 1.1) * 4]; v.style.opacity = 1 - f; }
  else { let i = 0; while (i < CAM.length - 2 && t >= CAM[i + 1][0]) i++; const A = CAM[i], B = CAM[i + 1], q = tr(t, A[0], B[0]), k = B[0] - A[0] < 1.2 ? (i === 0 ? sale(q) : suave(q)) : q; c = A.slice(1).map((x, j) => mez(x, B[j + 1], k)); v.style.opacity = 1; }
  const [fx, fy, sx, sy, s, rx, ry] = c, on = t >= 7.6 && t < 25.5;
  if (!on) v.style.opacity = 0;
  v.style.transformOrigin = `${fx}px ${fy}px`; v.style.transform = `translate(${sx - fx}px,${sy - fy}px) perspective(2600px) rotateX(${rx}deg) rotateY(${ry}deg) scale(${s})`;
}
let vista = null; // desplazamiento animado de la página
const desliza = (a, b, y0, y1) => { vista = { a, b, y0, y1 }; };
const w$ = s => W().document.querySelector(s), js = c => W().eval(c);
function escribe(s) { const q = w$('#q'); q.value = s; q.dispatchEvent(new (W().Event)('input', { bubbles: true })); }
const GUION = [
  [7.7, () => js("go('settings');go('library')")], [9.4, () => desliza(9.4, 12, 0, 640)], [12.4, () => desliza(12.4, 12.8, 640, 0)],
  ...[...'aventura'].map((_, i, l) => [13.1 + i * .11, () => escribe(l.slice(0, i + 1).join(''))]),
  [15.9, () => js("ui.q='';openGame(S.games[0].id)")], [17.4, () => w$('[data-a=fav]').click()], [18, () => desliza(18, 19.4, 0, 330)],
  [19.5, () => js("go('stats')")],
  [22.72, () => { const v = $('#ventana'); v.style.height = '760px'; js("go('library');setting({padLayout:'xbox'});big.padOn=true;big.open()"); }],
  ...[23.5, 24].map(t => [t, () => js("big.do('right')")]), [25, () => js("setting({padLayout:'nintendo'});big.do('right')")], [24.5, () => js("setting({padLayout:'playstation'});big.do('right')")],
];
GUION.sort((a, b) => a[0] - b[0]);
let hecho = 0;
function app(t) {
  while (hecho < GUION.length && GUION[hecho][0] <= t + 1e-6) GUION[hecho++][1]();
  if (vista) { const k = tr(t, vista.a, vista.b), e = k < .5 ? 2 * k * k : 1 - (-2 * k + 2) ** 2 / 2; w$('#view').scrollTop = mez(vista.y0, vista.y1, e); if (k === 1) vista = null; }
}

/* ---------- etiquetas ---------- */
const TIENDAS = ['Steam', 'Epic Games', 'GOG', 'Xbox', 'Ubisoft', 'EA', 'Battle.net', 'Riot', 'itch.io'];
const fila = y => nodo(`<div class="fila" style="top:${y}px"></div>`, $('#chips')), F1 = fila(440), F2 = fila(530), F3 = fila(1490);
const CHIPS = TIENDAS.map((n, i) => ({ a: 8.75 + i * .125, b: 12.1, i, el: nodo(`<div class="chip">${n}</div>`, i < 5 ? F1 : F2) }))
  .concat(['Xbox', 'PlayStation', 'Nintendo'].map((n, i) => ({ a: 23.5 + i * .25, b: 25.2, i, el: nodo(`<div class="chip" style="font-size:44px">${n}</div>`, F3) })));
function chips(t) { for (const c of CHIPS) { const on = t >= c.a && t < c.b + .3; c.el.style.opacity = 0; if (!on) continue; const k = muelle((t - c.a) * 1.8), f = entra(tr(t, c.b, c.b + .3)); c.el.style.opacity = lim(k * 2) * (1 - f); c.el.style.transform = `translateY(${(1 - k) * 60 + Math.sin(t * 1.6 + c.i) * 4 - f * 40}px) scale(${mez(.5, 1, k)})`; } }

/* ---------- golpes y cierre ---------- */
const GOLPES = ['Gratis', 'Sin cuentas', 'Sin anuncios', 'Código abierto'].map((n, i) => ({ a: 25.5 + i * .5, y: 520 + i * 200, el: nodo(`<div class="golpe" style="top:${520 + i * 200}px">${n}</div>`, $('#final')) }));
$('#lema').innerHTML = 'Todos tus juegos.<br>Un solo sitio.';
function cierre(t) {
  for (const g of GOLPES) { const on = t >= g.a && t < 27.75; g.el.style.display = on ? '' : 'none'; const k = sale(tr(t, g.a, g.a + .3)), f = entra(tr(t, 27.45, 27.75)); g.el.style.opacity = k * (1 - f); g.el.style.transform = `translateY(${-f * 160}px) scale(${mez(1.5, 1, k)})`; }
  const uno = t >= 6 && t < 8.2, dos = t >= 27.6, on = uno || dos;
  for (const s of ['#marca', '#nombre']) $(s).style.display = on ? '' : 'none'; $('#lema').style.display = $('#pie').style.display = dos ? '' : 'none'; if (!on) return;
  const a = uno ? 6 : 27.6, k = muelle((t - a) * 1.5), f = uno ? entra(tr(t, 7.6, 8)) : 0, l = sale(tr(t, a + .25, a + 1.1)), y = uno ? 620 : 380;
  $('#marca').style.cssText = `top:${y - f * 500}px;opacity:${lim(k * 3) * (1 - f)};transform:scale(${mez(.3, 1, k) * (1 + (t - a) * .015)}) rotate(${(1 - lim(k)) * -14}deg)`;
  $('#nombre').style.cssText = `top:${y + 500 - f * 500}px;opacity:${l * (1 - f)};letter-spacing:${mez(.6, .24, l)}em;text-indent:${mez(.6, .24, l)}em`;
  if (dos) { const m = sale(tr(t, 28.1, 28.8)), p = muelle((t - 28.5) * 1.7); $('#lema').style.cssText = `top:1080px;opacity:${m};transform:translateY(${(1 - m) * 60}px)`; $('#pie').style.cssText = `top:1300px;opacity:${lim(p * 2)};transform:scale(${mez(.6, 1, p) * (1 + Math.sin(Math.max(0, t - 29) * 6.28) * .015)})`; }
}
const DESTELLOS = [[6, 1, .55], [16, .35, .3], [22.72, .3, .3], [25.5, .8, .35]];
function destello(t) { $('#destello').style.opacity = Math.max(...DESTELLOS.map(([a, o, d]) => t < a ? 0 : o * (1 - tr(t, a, a + d)) ** 2)); }

async function listo() {
  await document.fonts.ready;
  for (let i = 0; i < 100 && !(W().reloj && w$('.card')); i++) { await W().reloj?.avanza(-9000 + i * 16); await new Promise(r => setTimeout(r, 30)); }
  await Promise.all(W().eval('JUEGOS').flatMap(g => ['c', 'h'].map(k => { const i = new Image(); i.src = `/media/${g.id}-${k}.jpg`; return i.decode(); })));
  await W().reloj.avanza(-1000); return W().document.querySelectorAll('.card').length + ' juegos';
}
async function cuadro(n) {
  const t = n / 60; app(t); fondo(t); caos(t); camara(t); chips(t); cierre(t); textos(t); destello(t);
  await W().reloj.avanza(n * 1000 / 60); return n;
}
// Si el navegador se salta un fotograma, un punto casi invisible en la esquina le obliga a mandarlo de nuevo
const punto = nodo('<i style="position:absolute;right:0;bottom:0;width:1px;height:1px;background:#8881"></i>', document.body);
function repite() { punto.style.background = punto.style.background.includes('0.07') ? '#8882' : '#8881'; return punto.style.background; }
