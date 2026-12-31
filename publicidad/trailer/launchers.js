/* Vitrina - Copyright (C) 2026 pablolaya_
   SPDX-License-Identifier: GPL-3.0-only */
'use strict';
/* Vídeo de 30 s, en 9:21 para TikTok y en 16:9 para YouTube: querer jugar a algo y pasarse dos horas entre launchers. La canción va a 74 pulsos
   por minuto; se calla un instante y vuelve en GOLPE, que es cuando aparece Vitrina. */
const TOTAL = 1800, errores = [], PULSO = 60 / 74, GOLPE = 11.16, b = k => 11.77 + k * PULSO;
const L = (en, es) => PIDE.has('en') ? en : es, CX = AN / 2, CY = hv(1290, 540);
addEventListener('error', e => errores.push(e.message));
const $ = s => document.querySelector(s), marco = $('iframe'), W = () => marco.contentWindow;
const lim = (x, a = 0, z = 1) => Math.max(a, Math.min(z, x)), mez = (a, z, k) => a + (z - a) * k;
const tr = (t, a, z) => lim((t - a) / (z - a)), sale = x => 1 - (1 - x) ** 4, entra = x => x ** 3, suave = x => x < .5 ? 16 * x ** 5 : 1 - (-2 * x + 2) ** 5 / 2;
const muelle = x => x <= 0 ? 0 : 1 - Math.exp(-6.5 * x) * Math.cos(9 * x);
const nodo = (html, padre) => { const d = document.createElement('template'); d.innerHTML = html.trim(); return padre.appendChild(d.content.firstChild); };
const golpeP = t => { const k = (t - b(-14)) / PULSO; return k < 0 || t > b(-2) && t < GOLPE ? 0 : Math.exp(-(k % 1) * 5); };

/* ---------- textos ---------- */
const TEXTOS = [
  [-1, b(-9), 330, L(['POV: you just want', 'to play *one game*'], ['POV: solo quieres', 'jugar a *un juego*'])], [b(-9), b(-4), 330, L(['still just want', 'to play *one game*'], ['sigues queriendo', 'jugar a *un juego*'])], [b(-4), b(-2), 330, L(['it’s on the', '*other launcher*'], ['está en el', '*otro launcher*'])],
  [b(-2), GOLPE, 330, L(['1 hour 59 minutes', '*later…*'], ['1 h y 59 min', '*después…*'])],
  [b(2), b(6), 330, L(['all your stores,', '*one library*'], ['todas tus tiendas,', '*una biblioteca*'])], [b(6), b(10), 330, L(['type it.', '*found it.*'], ['lo escribes.', '*lo encuentras.*'])], [b(10), b(14), 330, L(['can’t decide?', '*let it pick*'], ['¿no te decides?', '*que elija Vitrina*'])], [b(14), b(17), 420, L(['now do it', '*from the couch*'], ['y ahora,', '*desde el sofá*'])],
  [b(17), b(19), 1260, L(['already *playing.*'], ['ya estás *jugando.*'])],
].map(([a, z, y, l], i) => {
  if (HORIZ) y = [310, 310, 310, 310, 290, 430, 430, 430, 620][i];
  const el = nodo(`<div class="txt${i < 8 ? ' lado' : ''}${i < 4 ? ' gran' : ''}" style="top:${y}px">${l.map(x => `<div>${x.replace(/\*(.+)\*/, (_, r) => r.split(' ').map(w => '§' + w).join(' ')).split(' ').map(w => `<span>${w[0] === '§' ? `<em>${w.slice(1)}</em>` : w}</span>`).join('<span> </span>')}</div>`).join('')}</div>`, $('#textos'));
  return { a, b: z, el, p: [...el.querySelectorAll('span')].filter(s => s.textContent.trim()) };
});
function textos(t) {
  for (const x of TEXTOS) {
    const on = t >= x.a && t < x.b; x.el.style.display = on ? '' : 'none'; if (!on) continue;
    const f = entra(tr(t, x.b - .14, x.b));
    x.p.forEach((s, i) => { const k = sale(tr(t, x.a + i * .05, x.a + i * .05 + .4)); s.style.opacity = k * (1 - f); s.style.transform = `translateY(${(1 - k) * 70 - f * 50}px) scale(${mez(.88, 1, k)})`; const e = s.firstElementChild; if (e) e.style.backgroundPosition = `${t * 30 + i * 12}% 0`; });
  }
}

/* ---------- el problema ---------- */
const NOMBRES = { steam: 'Steam', epicgames: 'Epic Games', gogdotcom: 'GOG', xbox: 'Xbox', ubisoft: 'Ubisoft Connect', ea: 'EA app', battledotnet: 'Battle.net', riotgames: 'Riot Games', itchdotio: 'itch.io' }, SVG = {};
// pulso, x, y, giro, logo o signo, título, detalle, barra. Las bromas van en ventanas sin marca.
const AVISOS = [
  [-13, 70, 850, -3, 'steam', '', L('Updating… 2%', 'Actualizando… 2 %'), .02], [-12, 270, 1080, 3, 'epicgames', '', L('Sign in to continue', 'Inicia sesión para seguir')], [-11, 60, 1310, -2, '@', L('Check your email', 'Mira tu correo'), L('Enter the 6-digit code', 'Escribe el código de 6 cifras')],
  [-10, 250, 1540, 4, '!', L('Code expired', 'Código caducado'), L('We sent you a new one', 'Te hemos enviado otro')], [-9, 80, 1760, -4, 'ubisoft', '', L('Updating… 11%', 'Actualizando… 11 %'), .11], [-8, 260, 940, -4, 'ea', '', L('Sign in to continue', 'Inicia sesión para seguir')],
  [-7, 90, 1190, 4, '↻', L('Restart required', 'Hay que reiniciar'), L('To finish the update', 'Para terminar de actualizar')], [-6, 240, 1430, -3, 'battledotnet', '', L('Updating… 5%', 'Actualizando… 5 %'), .05], [-5, 70, 1650, 3, '§', L('New terms of service', 'Nuevas condiciones'), L('Page 1 of 94', 'Página 1 de 94')],
  [-4, 200, 1050, -5, '?', L('Game not found', 'Juego no encontrado'), L('Try another launcher', 'Prueba en otro launcher')], [-3, 170, 1330, 2, 'steam', '', L('Updating… 3%', 'Actualizando… 3 %'), .03],
].map(([k, x, y, g, id, n, d, p]) => ({ a: b(k), x: hv(x, x + 850), y: hv(y, 50 + (y - 850) * .88), g, id, n, d, p }));
const HORAS = [[-1, '9:00 PM'], [b(-12), '9:06 PM'], [b(-11), '9:14 PM'], [b(-10), '9:21 PM'], [b(-9), '9:33 PM'], [b(-8), '9:47 PM'], [b(-7), '9:58 PM'], [b(-6), '10:12 PM'], [b(-5), '10:26 PM'], [b(-4), '10:39 PM'], [b(-3), '10:51 PM'], [10.36, '10:56 PM'], [10.46, '10:57 PM'], [10.56, '10:58 PM'], [10.66, '10:59 PM']].map(([a, h]) => [a, L(h, h.replace(/(\d+):(\d+) PM/, (_, x, m) => +x + 12 + ':' + m))]);
function caos(t) {
  const fin = GOLPE + .55, on = t < fin, f = sale(tr(t, GOLPE, fin)); $('#caos').style.display = $('#reloj').style.display = on ? '' : 'none'; if (!on) return;
  const vivo = Math.min(t, 10.76); // en el silencio todo se queda quieto
  AVISOS.forEach((w, i) => {
    w.el.style.display = t >= w.a ? '' : 'none'; if (t < w.a) return;
    const k = muelle((t - w.a) * 2.2), dx = w.x + 370 - CX, dy = w.y + 105 - CY, l = Math.hypot(dx, dy) || 1;
    w.el.style.transform = `translate(${w.x + Math.sin(vivo * 1.1 + i * 1.7) * 9 + dx / l * f * 1900}px,${w.y + Math.cos(vivo * .9 + i * 2.1) * 11 + dy / l * f * 2200}px) rotate(${w.g + Math.sin(vivo * 1.2 + i) * 1.2 + f * (i % 2 ? 200 : -200)}deg) scale(${mez(.5, 1, k)})`;
  });
  const h = HORAS.findLast(([a]) => t >= a), s = $('#reloj span'); if (s.textContent !== h[1]) s.textContent = h[1];
  s.style.transform = `translateY(${-f * 1300}px) scale(${1 + Math.exp(-(t - h[0]) * 9) * .14})`;
}

/* ---------- la app ---------- */
const CAM = (HORIZ ? [
  [1.6, 614, 0, 1325, 1200, .85, 32, 0], [2.8, 614, 0, 1325, 190, .88, 6, -6], [5.7, 614, 0, 1325, 175, .91, 2, 6],
  [6.5, 0, 0, 830, 130, 1.25, 0, 0], [9.7, 0, 0, 830, 112, 1.3, 0, 0], [10.4, 0, 0, 830, 150, 1.13, 0, 0], [11, 0, 0, 830, 150, 1.14, 0, 0], [13.7, 0, 0, 830, 120, 1.22, 0, 0], [14.02, 0, 0, 830, 1180, 1.15, 14, 0],
] : [ // pulso, fx, fy, sx, sy, escala, giro X, giro Y
  [1.6, 464, 0, 540, 2700, 1, 32, 0], [2.8, 464, 0, 540, 800, 1.06, 6, -6], [5.7, 464, 0, 540, 780, 1.1, 2, 6],
  [6.5, 593, 14, 540, 650, 1.74, 0, 0], [9.7, 593, 14, 540, 630, 1.79, 0, 0], [10.4, 593, 14, 540, 650, 1.74, 0, 0], [13.7, 593, 14, 540, 625, 1.8, 0, 0], [14.02, 593, 14, 540, 2700, 1.6, 14, 0],
]).map(([k, ...r]) => [b(k), ...r]);
const SOFA = b(14.02), FIN = b(17);
function camara(t) {
  const v = $('#ventana'); let c, op = 1;
  if (t >= SOFA) { const k = sale(tr(t, SOFA, b(15))), f = entra(tr(t, FIN - .25, FIN)); c = [hv(464, 614), hv(394, 359), hv(540, 1315), mez(hv(2700, 1600), hv(1250, 540), k) - f * 60, mez(hv(.95, .76), hv(1.09, .88), k) + (t - SOFA) * .01 + f * .6, (1 - k) * 30, Math.sin((t - SOFA) * 1.2) * 6]; op = 1 - f; }
  else { let i = 0; while (i < CAM.length - 2 && t >= CAM[i + 1][0]) i++; const A = CAM[i], B = CAM[i + 1], q = tr(t, A[0], B[0]), k = i === 0 ? sale(q) : i === CAM.length - 2 ? entra(q) : B[0] - A[0] < 1 ? suave(q) : q; c = A.slice(1).map((x, j) => mez(x, B[j + 1], k)); }
  const [fx, fy, sx, sy, s, rx, ry] = c; v.style.opacity = t < CAM[0][0] || t >= FIN ? 0 : op;
  v.style.transformOrigin = `${fx}px ${fy}px`; v.style.transform = `translate(${sx - fx}px,${sy - fy}px) perspective(2400px) rotateX(${rx}deg) rotateY(${ry}deg) scale(${s * (1 + golpeP(t) * .006)})`;
  const o = $('#toque'), q = tr(t, DADO - .1, DADO + .45); o.style.display = q > 0 && q < 1 ? '' : 'none'; o.style.transform = `scale(${mez(.3, 1.5, sale(q))})`; o.style.opacity = 1 - q;
}
let vista = null; const desliza = (a, z, y0, y1) => { const v = w$('#view'), m = v.scrollHeight - v.clientHeight; vista = { a: b(a), b: b(z), y0: Math.min(y0, m), y1: Math.min(y1, m) }; };
const w$ = s => W().document.querySelector(s), js = c => W().eval(c), DADO = b(10.75), BUSCA = 'hollow';
function escribe(s) { const q = w$('#q'); q.value = s; q.dispatchEvent(new (W().Event)('input', { bubbles: true })); }
const abre = id => js(`openGame('${id}')`);
const GUION_APP = [
  [1.4, () => { const d = { stumbleguys: L('Run, stumble and fall your way to the finish line.', 'Corre, tropieza y cáete hasta llegar a la meta.'), batmanarkhamknight: L('One long night in Gotham, with every villain waiting.', 'Una larga noche en Gotham, con todos los villanos al acecho.') }; for (const id in d) js(`game('${id}').description = ${JSON.stringify(d[id])}`); }],
  [1.5, () => js("setting({accent:'#b8a9f6',theme:'light',cardSize:176});go('settings');go('library')")], [3.4, () => desliza(3.4, 5.4, 0, 700)], [5.7, () => desliza(5.7, 6.2, 700, 0)],
  ...[...BUSCA].map((_, i) => [6.75 + i * .25, () => escribe(BUSCA.slice(0, i + 1))]),
  [10, () => js("ui.q='';go('library')")],
  [10.55, () => { const r = w$('[data-top=random]').getBoundingClientRect(), o = $('#toque').style; o.left = 14 + r.x + r.width / 2 + 'px'; o.top = 14 + r.y + r.height / 2 + 'px'; }],
  [10.85, () => abre('stumbleguys')], [11.85, () => abre('batmanarkhamknight')], [12.85, () => abre('hollowknightsilksong')],
  [14.02, () => { $('#ventana').style.height = hv('788px', '718px'); js("setting({theme:'dark'});go('library');setting({padLayout:'xbox'});big.padOn=true;big.open()"); }],
  [15, () => js("big.do('right')")], [16, () => js("big.do('left')")],
].map(([k, f]) => [b(k), f]).sort((x, y) => x[0] - y[0]);
let hecho = 0;
function app(t) {
  while (hecho < GUION_APP.length && GUION_APP[hecho][0] <= t + 1e-6) GUION_APP[hecho++][1]();
  if (vista) { const k = tr(t, vista.a, vista.b), e = k < .5 ? 2 * k * k : 1 - (-2 * k + 2) ** 2 / 2; w$('#view').scrollTop = mez(vista.y0, vista.y1, e); if (k === 1) vista = null; }
}
const SELLOS = [[11.25, 11.8, 'nah', '#26242e'], [12.25, 12.8, 'nah', '#26242e'], [13.1, 13.9, L('YES!', '¡SÍ!'), '#6a55cc']].map(([a, z, s, c], i) => ({ a: b(a), b: b(z), i, el: nodo(`<div class="sello"><span class="cristal" style="color:${c}">${s}</span></div>`, $('#chips')) }));
let CHIPS = [];
function chips(t) {
  for (const c of CHIPS) { const on = t >= c.a && t < c.b + .25; c.el.style.visibility = on ? '' : 'hidden'; if (!on) continue; const k = muelle((t - c.a) * 1.9), f = entra(tr(t, c.b, c.b + .25)); c.el.style.transform = `translateY(${(1 - k) * 90 + Math.sin(t * 2 + c.i * .7) * 6 - f * 60}px) scale(${mez(.2, 1, k) * (1 - f)}) rotate(${(1 - k) * 40}deg)`; }
  for (const s of SELLOS) { const on = t >= s.a && t < s.b; s.el.style.display = on ? '' : 'none'; if (on) s.el.style.transform = `rotate(${[-7, 6, -4][s.i]}deg) scale(${mez(2.2, 1, sale(tr(t, s.a, s.a + .22))) * (1 - entra(tr(t, s.b - .1, s.b)))})`; }
}

/* ---------- gotas de cristal ---------- */
const CORTES = [2, 6, 10, 14, 17, 19].map((k, i) => ({ t: b(k), i }));
const lente = nodo('<div class="gota" style="width:980px;height:980px"></div>', $('#gotas')); refracta(lente, 980, 980, 490, 430, 340, 0, 1.3);
const GOTAS = hv([[170, 150, 2130, 0], [240, 900, 2230, 2], [120, 950, 820, 4], [90, 120, 760, 5]], [[170, 170, 890, 0], [240, 1740, 890, 2], [120, 1760, 190, 4], [90, 170, 200, 5]]).map(([d, x, y, f]) => { const el = nodo(`<div class="gota" style="width:${d}px;height:${d}px"></div>`, $('#gotas')); refracta(el, d, d, d / 2, d * .46, d * .9); return { d, x, y, f, el }; });
function gotas(t) {
  const c = CORTES.find(c => t > c.t - .42 && t < c.t + .5); lente.style.display = c ? '' : 'none';
  if (c) { const k = (t - c.t + .42) / .92, s = c.i % 2 ? 1 : -1, e = k + Math.sin(k * 6.283) * .07; lente.style.transform = `translate(${AN / 2 - 490 + s * mez(-hv(1250, 1650), hv(1250, 1650), e)}px,${AL / 2 - 490 + mez(hv(760, 360), -hv(760, 360), e)}px) scale(${1 + Math.sin(k * 3.1416) * .25},${1 + Math.sin(k * 3.1416) * .12})`; }
  const on = t >= GOLPE && t < b(2) || t >= b(17);
  for (const g of GOTAS) { g.el.style.display = on ? '' : 'none'; if (on) g.el.style.transform = `translate(${g.x - g.d / 2 + Math.sin(t * .8 + g.f) * 60}px,${g.y - g.d / 2 + Math.cos(t * .65 + g.f * 1.4) * 80}px) scale(${1 + Math.sin(t * 1.7 + g.f) * .07 + golpeP(t) * .06},${1 - Math.sin(t * 1.7 + g.f) * .07 + golpeP(t) * .06})`; }
}

/* ---------- logo, hora y cierre ---------- */
const LINEAS = [[19.7, hv(1330, 375), L('All your games. One place.', 'Todos tus juegos. Un solo sitio.')], [20.3, hv(1490, 500), `<span class="cristal">${hv(L('Free beta on GitHub', 'Beta gratis en GitHub'), L('Free beta: link below', 'Beta gratis: enlace abajo'))}</span>`], [21, hv(1700, 715), `<span style="font-weight:500;font-size:62px;line-height:1.2;display:block">${L('Which launcher do you<br>hate opening the most?', '¿Qué launcher odias<br>abrir más?')}</span>`]].map(([k, y, h]) => ({ a: b(k), el: nodo(`<div class="linea" style="top:${y}px">${h}</div>`, $('#final')) }));
function cierre(t) {
  const fin = b(19), uno = t >= GOLPE && t < b(2.05), dos = t >= fin, on = uno || dos;
  $('#final').classList.toggle('dos', dos); const h = $('#hora'), qh = t >= b(17) && t < fin; h.style.display = qh ? '' : 'none'; if (qh) h.style.transform = `scale(${mez(.4, 1, muelle((t - b(17)) * 2)) * (1 + golpeP(t) * .02)})`;
  for (const l of LINEAS) { const p = muelle((t - l.a) * 1.8); l.el.style.display = p > 0 ? '' : 'none'; l.el.style.transform = `translateY(${(1 - p) * 60}px) scale(${mez(.7, 1, p)})`; l.el.style.opacity = lim(p * 2); }
  for (const s of ['#marca', '#nombre']) $(s).style.display = on ? '' : 'none'; if (!on) return;
  const a = uno ? GOLPE : fin, k = muelle((t - a) * 1.5), f = uno ? entra(tr(t, b(1.5), b(2))) : 0, l = sale(tr(t, a + .15, a + .9)), y = uno ? hv(830, 200) : hv(560, 310), ln = dos && HORIZ;
  $('#marca').style.cssText = `top:${y - f * 700}px;opacity:${lim(k * 3) * (1 - f)};transform:perspective(1400px) rotateY(${(1 - k) * 70 + Math.sin((t - a) * 1.5) * 9}deg) rotateX(${Math.cos((t - a) * 1.2) * 5}deg) scale(${mez(.3, 1, k) * (1 + golpeP(t) * .03)})`;
  $('#nombre').style.cssText = `top:${ln ? 185 : y + hv(540, 500) - f * 700}px;opacity:${l * (1 - f)};letter-spacing:${mez(.6, .24, l)}em;text-indent:${ln ? 0 : mez(.6, .24, l)}em`;
}

async function listo() {
  await document.fonts.ready; document.documentElement.lang = L('en', 'es'); $('#hora').textContent = L('9:01 PM', '21:01');
  for (const n in NOMBRES) { const x = new DOMParser().parseFromString(await (await fetch(`/logos/${n}.svg`)).text(), 'image/svg+xml').querySelector('path').getAttribute('d'); SVG[n] = `<svg viewBox="0 0 24 24"><path d="${x}"/></svg>`; }
  for (const w of AVISOS) w.el = nodo(`<div class="vent cristal"><i>${SVG[w.id] ?? w.id}</i><div>${w.n || NOMBRES[w.id]}<small>${w.d}</small>${w.p ? `<u><b style="width:${w.p * 100}%"></b></u>` : ''}</div></div>`, $('#caos'));
  document.querySelectorAll('.vent,.sello span,#reloj span').forEach(e => { e.style.backdropFilter = 'blur(14px)'; });
  const f1 = nodo(`<div class="fila" style="top:${hv(610, 540)}px"></div>`, $('#chips'));
  CHIPS = Object.keys(NOMBRES).map((n, i) => ({ a: b(2.5 + i * .25), b: b(5.6), i, el: nodo(`<div class="logo cristal">${SVG[n]}</div>`, f1) }));
  for (let i = 0; i < 100 && !(W().reloj && w$('.card')); i++) { await W().reloj?.avanza(-9000 + i * 16); await new Promise(r => setTimeout(r, 30)); }
  await Promise.all(W().eval('JUEGOS').flatMap(g => ['c.jpg', 'h.jpg', 'l.png'].map(k => { const i = new Image(); i.src = `/media/${g.id}-${k}`; return i.decode(); })));
  await W().reloj.avanza(-1000); return W().document.querySelectorAll('.card').length + ' juegos';
}
async function cuadro(n) {
  const t = n / 60, quieto = Math.min(t, 10.76) + Math.max(0, t - GOLPE); app(t);
  liquido({ t: quieto + 4, claro: 1, pulso: golpeP(t), agita: 0, iris: mez(.35, 1, sale(tr(t, GOLPE, GOLPE + .6))) });
  caos(t); camara(t); chips(t); cierre(t); textos(t); gotas(t); $('#destello').style.opacity = t < GOLPE ? 0 : (1 - tr(t, GOLPE, GOLPE + .5)) ** 2;
  await W().reloj.avanza(n * 1000 / 60); return n;
}
// Si el navegador se salta un fotograma, un punto casi invisible en la esquina le obliga a mandarlo de nuevo
const punto = nodo('<i style="position:absolute;right:0;bottom:0;width:1px;height:1px;background:#8881"></i>', document.body);
function repite() { punto.style.background = punto.style.background.includes('0.07') ? '#8882' : '#8881'; return punto.style.background; }
