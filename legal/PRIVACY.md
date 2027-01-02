# Vitrina privacy

Last updated: January 2, 2027

Vitrina runs on your computer. It has no accounts, advertising or usage statistics, and pablolaya_, who is responsible for the project, receives no data about you.

## What it stores on your PC

Your library, notes, categories, play time, images, settings, daily backups and an error log, which may contain game names and paths from your PC, are stored in %APPDATA%\Vitrina (or in the Datos folder if you use the portable version). That log isn't sent to anyone. If you select "Report a problem" in Settings, Vitrina shows you a report with the end of that log, without game names, paths, your user name or your keys, and with basic details of your PC: Windows version, memory, graphics card and screens. It only leaves your PC if you copy it and paste it yourself.

If you add your Steam or SteamGridDB API key, it is encrypted with your Windows account and isn't included in backups.

## What it reads

To find your games, Vitrina reads the files and Windows registry entries left by the stores you have installed. From Steam it also reads which account was used last and its play time, and from Epic Games, the list of games and play time its app keeps on this PC. To find recomps, it looks in the folders where you already have games and in common ones such as "Games". To measure your sessions, it looks at which programs are running from the game's folder.

## Who it connects to

Vitrina doesn't connect to the internet on its own until you select "Get started" near the end of the initial setup. After that, if "Look up game info online" is on:

- Steam (Valve): it sends your games' names or their Steam number, and receives names, details and images. Requests are made in Vitrina's language: for the United States region in English and for the Spain region in Spanish.
- Epic Games and itch.io: it downloads the covers of the games you have from those stores, from the address the store itself provides.
- Wikipedia and Wikidata: it sends the names of your emulated games, your recomps and the games it can't find on Steam, and receives each one's details and cover. Your files and their paths aren't sent.
- Wikimedia Commons and Libretro: for those same games, it downloads covers, logos and screenshots from them. The address requested includes the console or the name of the game.
- SteamGridDB: only if you add your key. It sends the key and the names of your emulated games, your recomps and the games with no cover or background, and receives backgrounds, logos and covers.
- GitHub: if you have recomps, it asks for the latest published version of each one. It sends the name of its repository, which is public. If you press Update or Install, it downloads the program from there.

Separately, if "Look for new versions of Vitrina" is on, Vitrina asks GitHub when it opens, and once a day if it stays open, which is its latest published version. It sends nothing about you or your games. If you press Update, it downloads the installer from there.

With both options off, or if you choose "Not now", connections only happen when you cause them:

- You look up a game's details or open a game that already has screenshots (Steam, Wikipedia, Wikidata, Libretro and, with your key, SteamGridDB).
- You use your Steam API key: the key and your account number are sent to Steam to request your list of games.
- You paste an image link, open a web link or launch a game from its store.

As with any connection, those services can see your IP address. What they do with that data depends on their own privacy policies.

## Microsoft Edge WebView2

Vitrina shows its interface with WebView2, a Windows component that may send diagnostic and security data to Microsoft depending on your PC's settings. If you don't have it, Vitrina's installer runs Microsoft's own, which downloads it from its servers. More information: https://privacy.microsoft.com

## Backups

Backups contain your library, your notes and the paths of your games. Keep that in mind before sharing them.

## How to delete your data

When you uninstall, choose to delete the library too, or delete the %APPDATA%\Vitrina folder.
