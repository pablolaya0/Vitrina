# Tráiler de Vitrina

`trailer/` genera un vídeo vertical de 30 segundos (1080×1920, 60 fps) para TikTok, Reels y Shorts, y otro horizontal (1920×1080) para YouTube e itch.io. La interfaz que aparece es la de `ui/`, en blanco y negro.

| Archivo | Contenido |
|---|---|
| `trailer.js` | Guion, textos, cámara y tiempos, contados en pulsos de la canción |
| `formato.js` | Vertical u horizontal: tamaños y nombre de los archivos |
| `liquido.js`, `bn.css` | Fondo líquido, lentes de cristal y colores |
| `juegos.js`, `simulacro.js` | Biblioteca que se muestra. Horas, notas y tiendas son inventadas |
| `logos/` | Logos de las tiendas, de Simple Icons (CC0). Las marcas son de sus dueños |
| `reloj.js` | Tiempo simulado, para que cada fotograma sea exacto |
| `musica.js` | Efectos de sonido y mezcla |
| `analiza.html` | Mide el pulso y la energía de una canción |
| `mp4.js` | Codificación con WebCodecs y unión en MP4 |
| `ingles.json` | Equivalencias para la versión en inglés del vídeo; la interfaz usa los idiomas de la app |
| `launchers.html`, `launchers.js` | Vídeo de 30 s en 9:21 (1080×2520) para TikTok o en 16:9 para YouTube: dos horas entre launchers y, con la vuelta de la música, Vitrina |
| `render/` | Programa que lo une todo. Necesita .NET 10 y Chrome o Edge |

Las carátulas y la canción pertenecen a sus autores: no se guardan en Git ni las cubre la licencia de Vitrina.

Para repetirlo, desde la carpeta del proyecto y con la canción en `artifacts/trailer/cancion.mp3`:

```
dotnet run --project publicidad/trailer/render -c Release -- artifacts/trailer preparar <carpeta de datos de Vitrina>
dotnet run --project publicidad/trailer/render -c Release -- artifacts/trailer video
```

Salen dos vídeos: uno con la canción y otro solo con los efectos. Con `en` al final de la orden salen en inglés, acabados en `-en`. Con `horizontal` (y después `en`, si se quiere) salen en 16:9, acabados en `-16x9`. Con `launchers` (y después `horizontal` y `en`, si se quiere) sale el vídeo de los launchers, con su propia canción en `cancion.mp3`. `comprobar` los reproduce y mide; `fotos 0,6.5,24` guarda solo esos instantes. Los vídeos no se incluyen en Git.
