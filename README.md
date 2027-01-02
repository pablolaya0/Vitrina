# Vitrina

**English** · [Español](README.es.md)

A game launcher for Windows 10 and 11 that brings all your stores together, with a Liquid Glass interface.
C# (.NET 10, WinForms) for the native side and WebView2 for the interface, with no JavaScript frameworks.
Available in English and Spanish.

## Build

```powershell
& "$env:USERPROFILE\.dotnet\dotnet.exe" publish Vitrina.csproj -c Release --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=none -o dist
```

## Tests

```powershell
& "$env:USERPROFILE\.dotnet\dotnet.exe" run --project tests
```

No external dependencies. They cover backups, the library, launching with real processes, translations, and the importers for Steam, Epic, Xbox, Riot, itch.io, folders and ROMs.
They don't cover the interface or the stores read from the Windows registry: GOG, Ubisoft, EA and Battle.net.

## Structure

Code comments are in Spanish.

| File | Contents |
|---|---|
| `src/Program.cs` | Startup, single instance, `--launch <id>`, `--tray`, `--data <folder>`, `--quit` |
| `src/MainForm.cs` | Frameless window, tray, full screen, WebView2 |
| `src/Bridge.cs` | Methods called by the interface, library merging, metadata queue |
| `src/Importers.cs`, `src/SteamFiles.cs` | Steam, Epic, GOG, Xbox, Ubisoft, EA, Battle.net, Riot, itch.io, folders and ROMs |
| `src/Recomps.cs` | Recomp detection, details of the original game and new-version notices |
| `src/GridDb.cs` | Backgrounds, logos and covers from SteamGridDB |
| `src/Roms.cs` | Emulated games: console, Libretro images and details from Wikipedia and Wikidata |
| `src/FreeArt.cs` | Logos and screenshots from Wikimedia Commons and Libretro, no key needed |
| `src/Updater.cs` | Recomp installs and updates from GitHub, save copies and rollback |
| `src/SelfUpdate.cs` | New-version notice for Vitrina and its own update |
| `src/Report.cs` | Problem report without personal data, to copy and paste |
| `src/Launcher.cs` | Launching and play time, by watching the processes in the game's folder |
| `src/Metadata.cs` | Details and images from Steam's public store |
| `src/Library.cs` | Library rules: merging with stores and items pending review |
| `src/Backup.cs` | Backups and their validation |
| `src/Store.cs` | JSON data with atomic writes and a daily backup |
| `src/Music.cs` | Which music file on this PC belongs to each game |
| `src/Lang.cs`, `ui/es.json` | Languages: text is written in English (`Lang.T`, `tx`) and translated by `es.json`. A test reports missing or unused entries |
| `ui/glass.js` | Glass engine: SVG displacement maps for each surface |
| `ui/app.js`, `ui/pages.js`, `ui/big.js` | Library; game details, settings and statistics; full screen |
| `ui/pad.js` | Controller: which model it is, which buttons are shown and what each one does |
| `ui/music.js` | Full-screen music: crossfades between games and ambient pieces, composed in the code itself |
| `ui/motion.js` | Animations: only `transform` and `opacity`, and none if they are turned off in Windows |

To add a store, all you need is a function that returns `List<Found>` and a line in `Importers.All`.

## Backup security

A backup may come from someone else. When it is restored, identifiers, paths and images are validated, and anything that could run something
stays blocked until the user reviews it, unless it was already identical on that PC or is a standard Steam, Epic or Ubisoft link.
If you add a field to `Game` that affects what gets run, include it in `Backup.Signature`.

## Data and privacy

Everything is stored in `%APPDATA%\Vitrina`. With an empty `portable.txt` file next to the `.exe`, it is stored in a `Datos` folder beside it.
The app doesn't connect on its own until you accept during the initial setup. After that it queries Steam (names, details and images) and downloads covers from Epic and itch.io, and looks up emulated games, recomps and anything that isn't on Steam on Wikipedia, Wikidata, Wikimedia Commons, Libretro and GitHub, unless this is turned off in Settings. See the [privacy policy](legal/PRIVACY.md) for details.
The optional Steam and SteamGridDB keys are encrypted with your Windows account.

## Beta

- [Release notes for 0.13.0](docs/notas/0.13.0.md)
- [Testing checklist](docs/BETA-TESTING.md), for anyone who wants to help test it

## License

Copyright (C) 2026 pablolaya_.

Vitrina is free software: you can redistribute it and modify it under the terms of the [GNU General Public License, version 3](LICENSE) (`GPL-3.0-only`). It comes with **no warranty**. Anyone who distributes the program, modified or not, must also offer the corresponding source code under this same license.

- Privacy, in [English](legal/PRIVACY.md) and [Spanish](legal/PRIVACIDAD.md): what is stored and who it connects to.
- [Third-party notices](legal/AVISOS-DE-TERCEROS.txt): included components and their licenses. Review them when updating .NET or WebView2.

Vitrina is an independent project, not affiliated with Valve or any other store.
