# Tráiler de Vitrina

`trailer/` genera el vídeo vertical de 30 segundos (1080×1920, 60 fps) para TikTok, Reels y Shorts.

La interfaz que aparece es la de `ui/`, con una biblioteca inventada: los juegos no existen y sus carátulas se dibujan en `juegos.js`. La música se sintetiza en `musica.js`. No se usa material de terceros, salvo los nombres de las tiendas y de los mandos, que solo indican compatibilidad.

| Archivo | Contenido |
|---|---|
| `trailer.js` | Guion, textos, cámara y tiempos |
| `juegos.js`, `simulacro.js` | Biblioteca inventada |
| `reloj.js` | Tiempo simulado, para que cada fotograma sea exacto |
| `musica.js` | Banda sonora |
| `mp4.js` | Codificación con WebCodecs y unión en MP4 |
| `render/` | Programa que lo une todo. Necesita .NET 10 y Chrome o Edge |

Para repetirlo, desde la carpeta del proyecto:

```
dotnet run --project publicidad/trailer/render -c Release -- artifacts/trailer preparar
dotnet run --project publicidad/trailer/render -c Release -- artifacts/trailer video
```

`comprobar` reproduce el resultado y busca congelaciones. `fotos 0,6.5,24` en lugar de `video` guarda solo esos instantes. El vídeo no se incluye en Git.
