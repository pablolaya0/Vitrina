# Tráiler de Vitrina

`trailer/` genera un vídeo vertical de 30 segundos (1080×1920, 60 fps) para TikTok, Reels y Shorts. La interfaz que aparece es la de `ui/`, en blanco y negro.

| Archivo | Contenido |
|---|---|
| `trailer.js` | Guion, textos, cámara y tiempos, contados en pulsos de la canción |
| `liquido.js`, `bn.css` | Fondo líquido, lentes de cristal y colores |
| `juegos.js`, `simulacro.js` | Biblioteca que se muestra. Horas, notas y tiendas son inventadas |
| `logos/` | Logos de las tiendas, de Simple Icons (CC0). Las marcas son de sus dueños |
| `reloj.js` | Tiempo simulado, para que cada fotograma sea exacto |
| `musica.js` | Efectos de sonido y mezcla |
| `analiza.html` | Mide el pulso y la energía de una canción |
| `mp4.js` | Codificación con WebCodecs y unión en MP4 |
| `ingles.json` | Equivalencias para la versión en inglés, también de la interfaz |
| `render/` | Programa que lo une todo. Necesita .NET 10 y Chrome o Edge |

Las carátulas y la canción pertenecen a sus autores: no se guardan en Git ni las cubre la licencia de Vitrina.

Para repetirlo, desde la carpeta del proyecto y con la canción en `artifacts/trailer/cancion.mp3`:

```
dotnet run --project publicidad/trailer/render -c Release -- artifacts/trailer preparar <carpeta de datos de Vitrina>
dotnet run --project publicidad/trailer/render -c Release -- artifacts/trailer video
```

Salen dos vídeos: uno con la canción y otro solo con los efectos. Con `en` al final de la orden salen en inglés, acabados en `-en`. La aplicación solo está en español: la interfaz en inglés existe únicamente en el vídeo. `comprobar` los reproduce y mide; `fotos 0,6.5,24` guarda solo esos instantes. Los vídeos no se incluyen en Git.
