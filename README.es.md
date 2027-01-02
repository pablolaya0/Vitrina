# Vitrina

[English](README.md) · **Español**

Launcher de juegos para Windows 10 y 11 que reúne todas tus tiendas, con interfaz Liquid Glass.
C# (.NET 10, WinForms) para la parte nativa y WebView2 para la interfaz, sin frameworks de JavaScript.
Disponible en inglés y en español.

## Compilar

```powershell
& "$env:USERPROFILE\.dotnet\dotnet.exe" publish Vitrina.csproj -c Release --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=none -o dist
```

## Pruebas

```powershell
& "$env:USERPROFILE\.dotnet\dotnet.exe" run --project tests
```

Sin dependencias externas. Cubren copias de seguridad, biblioteca, lanzamiento con procesos reales, traducciones e importadores de Steam, Epic, Xbox, Riot, itch.io, carpetas y ROMs.
No cubren la interfaz ni las tiendas que se leen del registro de Windows: GOG, Ubisoft, EA y Battle.net.

## Estructura

| Archivo | Contenido |
|---|---|
| `src/Program.cs` | Arranque, instancia única, `--launch <id>`, `--tray`, `--data <carpeta>`, `--quit` |
| `src/MainForm.cs` | Ventana sin marco, bandeja, pantalla completa, WebView2 |
| `src/Bridge.cs` | Métodos que llama la interfaz, fusión de la biblioteca, cola de metadatos |
| `src/Importers.cs`, `src/SteamFiles.cs` | Steam, Epic, GOG, Xbox, Ubisoft, EA, Battle.net, Riot, itch.io, carpetas y ROMs |
| `src/Recomps.cs` | Detección de recomps, ficha del juego original y aviso de versiones nuevas |
| `src/GridDb.cs` | Fondos, logotipos y carátulas de SteamGridDB |
| `src/Roms.cs` | Juegos emulados: consola, imágenes de Libretro y ficha de Wikipedia y Wikidata |
| `src/FreeArt.cs` | Logotipos y capturas de Wikimedia Commons y Libretro, sin clave |
| `src/Updater.cs` | Instalación y actualización de recomps desde GitHub, copia de partidas y vuelta atrás |
| `src/SelfUpdate.cs` | Aviso de versiones nuevas de Vitrina y su actualización |
| `src/Report.cs` | Informe de fallos sin datos personales, para copiarlo y pegarlo |
| `src/Launcher.cs` | Lanzamiento y tiempo jugado, observando los procesos de la carpeta del juego |
| `src/Metadata.cs` | Fichas e imágenes desde la tienda pública de Steam |
| `src/Library.cs` | Reglas de la biblioteca: fusión con las tiendas y elementos pendientes de revisión |
| `src/Backup.cs` | Copias de seguridad y su validación |
| `src/Store.cs` | Datos en JSON con escritura atómica y copia diaria |
| `src/Music.cs` | Qué archivo de música de este equipo corresponde a cada juego |
| `src/Lang.cs`, `ui/es.json` | Idiomas: los textos se escriben en inglés (`Lang.T`, `tx`) y `es.json` los traduce. Una prueba avisa si falta o sobra alguno |
| `ui/glass.js` | Motor de cristal: mapas de desplazamiento SVG por superficie |
| `ui/app.js`, `ui/pages.js`, `ui/big.js` | Biblioteca; ficha, ajustes y estadísticas; pantalla completa |
| `ui/pad.js` | Mando: qué modelo es, qué botones se muestran y qué hace cada uno |
| `ui/music.js` | Música a pantalla completa: fundidos entre juegos y piezas ambientales, compuestas en el propio código |
| `ui/motion.js` | Animaciones: solo `transform` y `opacity`, y ninguna si Windows las tiene desactivadas |

Para añadir una tienda basta con una función que devuelva `List<Found>` y una línea en `Importers.All`.

## Seguridad de las copias

Una copia puede venir de otra persona. Al restaurarla se validan identificadores, rutas e imágenes, y todo lo que pueda ejecutar algo
queda bloqueado hasta que el usuario lo revisa, salvo que ya estuviera idéntico en ese equipo o sea un enlace estándar de Steam, Epic o Ubisoft.
Si añades un campo a `Game` que influya en qué se ejecuta, inclúyelo en `Backup.Signature`.

## Datos y privacidad

Todo se guarda en `%APPDATA%\Vitrina`. Con un archivo vacío `portable.txt` junto al `.exe`, se guarda en `Datos`, a su lado.
La app no se conecta por su cuenta hasta que se acepta en la configuración inicial. Después consulta Steam (nombres, fichas e imágenes) y descarga carátulas de Epic e itch.io, consulta Wikipedia, Wikidata, Wikimedia Commons, Libretro y GitHub para los juegos emulados, los recomps y lo que no está en Steam, salvo que se desactive en Ajustes. Los detalles están en la [política de privacidad](legal/PRIVACIDAD.md).
Las claves opcionales de Steam y SteamGridDB se cifran con tu cuenta de Windows.

## Beta

- [Notas de la versión 0.13.0](docs/notas/0.13.0.es.md)
- [Lista de pruebas](docs/PRUEBAS-BETA.md), para quien quiera ayudar a probarla

## Licencia

Copyright (C) 2026 pablolaya_.

Vitrina es software libre: puedes redistribuirla y modificarla según los términos de la [GNU General Public License, versión 3](LICENSE) (`GPL-3.0-only`). Se ofrece **sin ninguna garantía**. Quien reparta el programa, modificado o no, tiene que ofrecer también el código fuente correspondiente con esta misma licencia.

- Privacidad, en [inglés](legal/PRIVACY.md) y en [español](legal/PRIVACIDAD.md): qué se guarda y con quién se conecta.
- [Avisos de terceros](legal/AVISOS-DE-TERCEROS.txt): componentes incluidos y sus licencias. Hay que revisarlo al actualizar .NET o WebView2.

Vitrina es un proyecto independiente, sin relación con Valve ni con las demás tiendas.
