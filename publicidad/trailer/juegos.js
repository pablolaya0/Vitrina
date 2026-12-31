/* Vitrina - Copyright (C) 2026 pablolaya_
   SPDX-License-Identifier: GPL-3.0-only */
'use strict';
/* Biblioteca del tráiler. Las imágenes se copian de una biblioteca de Vitrina con «preparar» y no se guardan en Git:
   pertenecen a sus editores. Las horas, notas y tiendas son inventadas. */
const JUEGOS = [
  { name: 'Hollow Knight: Silksong', src: 'steam', h: 46, genres: ['Metroidvania', 'Aventura'], dev: 'Team Cherry', date: '2025-09-04', text: 'Explora un reino embrujado, aprende a moverte como la seda y enfréntate a sus guardianes.' },
  { name: 'Grand Theft Auto V Enhanced', src: 'epic', h: 31, genres: ['Acción'], dev: 'Rockstar North', date: '2025-03-04' },
  { name: 'Stardew Valley', src: 'gog', h: 88, genres: ['Simulación'], dev: 'ConcernedApe', date: '2016-02-26' },
  { name: 'Batman: Arkham Knight', src: 'epic', h: 27, genres: ['Acción', 'Aventura'], dev: 'Rocksteady', date: '2015-06-23' },
  { name: 'Celeste', src: 'itch', h: 19, genres: ['Plataformas'], dev: 'Maddy Makes Games', date: '2018-01-25' },
  { name: 'Undertale', src: 'gog', h: 14, genres: ['Rol'], dev: 'Toby Fox', date: '2015-09-15' },
  { name: 'Hollow Knight', src: 'xbox', h: 52, genres: ['Metroidvania', 'Aventura'], dev: 'Team Cherry', date: '2017-02-24' },
  { name: 'skate.', src: 'ea', h: 12, genres: ['Deportes'], dev: 'Full Circle', date: '2025-09-16' },
  { name: 'Geometry Dash', src: 'steam', h: 44, genres: ['Ritmo'], dev: 'RobTop Games', date: '2014-12-22' },
  { name: 'Batman: Arkham City GOTY', src: 'steam', h: 23, genres: ['Acción', 'Aventura'], dev: 'Rocksteady', date: '2012-09-07' },
  { name: 'Stumble Guys', src: 'steam', h: 9, genres: ['Fiesta'], dev: 'Scopely', date: '2021-10-07' },
  { name: 'MultiVersus', src: 'epic', h: 11, genres: ['Lucha'], dev: 'Player First Games', date: '2024-05-28' },
].map(g => ({ ...g, id: g.name.toLowerCase().replace(/[^a-z0-9]/g, '') }));
