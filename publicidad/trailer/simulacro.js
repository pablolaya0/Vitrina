/* Vitrina - Copyright (C) 2026 pablolaya_
   SPDX-License-Identifier: GPL-3.0-only */
'use strict';
/* Hace de parte nativa: la interfaz del tráiler es la real, con la biblioteca inventada. */
(() => {
  const now = Date.now() / 1000, oyentes = [];
  const games = JUEGOS.map((g, i) => ({
    id: g.id, name: g.name, source: g.src, sourceId: g.id, installed: true, hidden: false, favorite: [2, 5].includes(i), added: now - i * 9e5,
    lastPlayed: now - 3600 * (2 + i * i * 9), playtimeSec: g.h * 3600, sizeBytes: (6 + i * 3.7) * 2 ** 30, releaseDate: g.date, criticScore: 0, userScore: i === 0 ? 100 : 0,
    status: ['playing', 'backlog', 'beaten', 'completed'][i % 4], categories: i % 3 ? [] : ['Para el finde'], genres: g.genres, developers: [g.dev], publishers: [g.dev], features: ['Un jugador', 'Mando compatible'], platform: 'PC',
    cover: g.id + '-c.jpg', hero: g.id + '-h.jpg', logo: g.id + '-l.png', icon: null, screenshots: [],
    description: g.text ?? '', notes: '', website: null, steamAppId: null, emulatorId: null, needsReview: false,
  }));
  const S = {
    version: '0.9.0', dataDir: 'C:\\Vitrina', games, running: [], emulators: [], ignored: 0, autostart: false, steamKeySet: false,
    sessions: Array.from({ length: 26 }, (_, i) => ({ gameId: JUEGOS[i % 6].id, start: now - 86400 * (i + .3), seconds: 1500 + ((i * 2731) % 9000) })),
    sources: [['steam', 'Steam'], ['epic', 'Epic Games'], ['gog', 'GOG'], ['xbox', 'Xbox'], ['ubisoft', 'Ubisoft Connect'], ['ea', 'EA app'], ['battlenet', 'Battle.net'], ['riot', 'Riot Games'], ['itch', 'itch.io']].map(([id, name]) => ({ id, name })),
    settings: { language: LANG, theme: 'dark', accent: '#e4e4e8', blur: 10, refraction: 60, cardSize: 190, view: 'grid', sort: 'lastPlayed', group: 'none', padLayout: 'auto', ambientArt: false, scanOnStart: false, welcomeDone: true, startFullscreen: false, disabledSources: [], autoMetadata: false },
  };
  const envia = d => setTimeout(() => oyentes.forEach(f => f({ data: d })), 0);
  const webview = {
    addEventListener: (_, f) => oyentes.push(f),
    postMessage({ id, m, a }) {
      if (m === 'update') { const g = { ...games.find(x => x.id === a.id), ...a.patch }; games[games.findIndex(x => x.id === a.id)] = g; envia({ id, r: g }); return envia({ ev: 'game', d: g }); }
      envia({ id, r: m === 'init' ? S : null });
    },
  };
  Object.defineProperty(window, 'chrome', { value: { webview }, configurable: true });
})();
