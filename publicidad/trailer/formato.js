/* Vitrina - Copyright (C) 2026 pablolaya_
   SPDX-License-Identifier: GPL-3.0-only */
'use strict';
/* Vídeo: el tráiler o, con «?g=launchers», el TikTok de los launchers, en 9:21 (1080×2520) u horizontal.
   Formato del tráiler: vertical (1080×1920) o, con «?h», horizontal (1920×1080). «?en» lo saca en inglés. */
const PIDE = new URLSearchParams(location.search), HORIZ = PIDE.has('h'), AN = HORIZ ? 1920 : 1080, PIEZA = PIDE.get('g') ?? 'trailer', AL = HORIZ ? 1080 : PIEZA === 'trailer' ? 1920 : 2520;
const NOMBRE = PIEZA === 'trailer' ? 'vitrina-trailer-bn' : 'vitrina-tiktok-' + PIEZA;
const SUFIJO = (PIDE.has('en') ? '-en' : '') + (HORIZ ? '-16x9' : ''); // de los archivos
const hv = (v, h) => HORIZ ? h : v;
if (HORIZ) document.documentElement.classList.add('h');
