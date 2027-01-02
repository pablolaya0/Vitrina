# Privacidad de Vitrina

Última actualización: 2 de enero de 2027

Vitrina funciona en tu ordenador. No tiene cuentas, publicidad ni estadísticas de uso, y pablolaya_, responsable del proyecto, no recibe ningún dato tuyo.

## Qué guarda en tu equipo

En %APPDATA%\Vitrina (o en la carpeta Datos, si usas la versión portátil) se guardan tu biblioteca, tus notas, tus categorías, el tiempo jugado, las imágenes, los ajustes, copias diarias y un registro de errores que puede contener nombres de juegos y rutas de tu equipo. Ese registro no se envía a nadie. Si pulsas «Informar de un fallo», en Ajustes, Vitrina te enseña un informe con el final de ese registro, sin los nombres de juegos, las rutas, tu usuario ni tus claves, y con datos básicos de tu equipo: versión de Windows, memoria, gráfica y pantallas. Solo sale de tu equipo si lo copias y lo pegas tú.

Si añades tu clave de la API de Steam o la de SteamGridDB, se guardan cifradas con tu cuenta de Windows y no se incluyen en las copias de seguridad.

## Qué lee

Para encontrar tus juegos, Vitrina lee los archivos y las entradas del registro de Windows que dejan las tiendas instaladas. De Steam lee también qué cuenta se usó por última vez y su tiempo jugado, y de Epic Games, la lista de juegos y el tiempo jugado que su programa guarda en este equipo. Para encontrar recomps, mira en las carpetas donde ya tienes juegos y en las habituales, como «Games» o «Juegos». Para medir tus partidas, mira qué programas se están ejecutando desde la carpeta del juego.

## Con quién se conecta

Vitrina no se conecta por su cuenta a internet hasta que pulsas «Empezar» casi al final de la configuración inicial. Después, si «Consultar datos de juegos en internet» está activado:

- Steam (Valve): envía los nombres de tus juegos o su número en Steam, y recibe nombres, fichas e imágenes. Se consulta en el idioma de Vitrina: en español para la región de España y en inglés para la de Estados Unidos.
- Epic Games e itch.io: descarga las carátulas de los juegos que tengas de esas tiendas, desde la dirección que indica la propia tienda.
- Wikipedia y Wikidata: envía el nombre de tus juegos emulados, de tus recomps y de los que no encuentra en Steam, y recibe su ficha y su carátula. No se envían tus archivos ni sus rutas.
- Wikimedia Commons y Libretro: para esos mismos juegos, descarga carátulas, logotipos y capturas. Para eso la dirección pedida lleva la consola o el nombre del juego.
- SteamGridDB: solo si añades tu clave. Envía la clave y el nombre de tus juegos emulados, de tus recomps y de los que no tienen carátula o fondo, y recibe fondos, logotipos y carátulas.
- GitHub: si tienes recomps, pregunta por la última versión publicada de cada uno. Envía el nombre de su repositorio, que es público. Si pulsas Actualizar o Instalar, descarga el programa de ahí.

Aparte, si «Buscar versiones nuevas de Vitrina» está activado, Vitrina pregunta a GitHub al abrirse, y una vez al día si sigue abierta, cuál es su última versión publicada. No envía nada sobre ti ni sobre tus juegos. Si pulsas Actualizar, descarga de ahí el instalador.

Con esas dos opciones desactivadas, o si eliges «Ahora no», solo hay conexiones cuando tú las provocas:

- Buscas la ficha de un juego o abres una ficha que ya tiene capturas de pantalla (Steam, Wikipedia, Wikidata, Libretro y, con tu clave, SteamGridDB).
- Usas tu clave de la API de Steam: se envían a Steam la clave y el número de tu cuenta para pedir tu lista de juegos.
- Pegas el enlace de una imagen, abres un enlace web o lanzas un juego desde su tienda.

Como en cualquier conexión, esos servicios ven tu dirección IP. Lo que hagan con esos datos depende de sus propias políticas de privacidad.

## Microsoft Edge WebView2

Vitrina muestra su interfaz con WebView2, un componente de Windows que puede enviar a Microsoft datos de diagnóstico y de seguridad según la configuración de tu equipo. Si no lo tienes, el instalador de Vitrina ejecuta el de Microsoft, que lo descarga de sus servidores. Más información: https://privacy.microsoft.com

## Copias de seguridad

Las copias contienen tu biblioteca, tus notas y las rutas de tus juegos. Tenlo en cuenta antes de compartirlas.

## Cómo borrar tus datos

Al desinstalar, elige borrar también la biblioteca, o elimina la carpeta %APPDATA%\Vitrina.
