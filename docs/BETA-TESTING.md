# Beta testing checklist

**English** · [Español](PRUEBAS-BETA.md)

Thanks for testing Vitrina. You don't need to complete the whole list: pick whatever you can test with your setup. The basics take about 15 minutes.

If something doesn't work as described, open a report in the Issues tab. In **Settings > About Vitrina**, **Report a problem** prepares the details that help. If everything works, that's useful to know too, especially for the items marked with ★.

## Before you start

- If you already use Vitrina, save a backup in **Settings > Your data > Save a backup**.
- Note your Windows version: press `Windows + R` and type `winver`.

## The basics

- [ ] The installer opens, is easy to follow and finishes without errors.
- [ ] The first time you open Vitrina you can choose a language, and everything appears in the one you choose.
- [ ] You can complete the whole initial setup, with music, and the mute button works. If it's your first time, the library stays empty until you select **Get started**.
- [ ] If you have a controller, you can do the whole setup with it.
- [ ] The games from your stores appear, with the right names and no duplicates.
- [ ] A game opens when you select **Play**.
- [ ] When you close the game, Vitrina comes back and adds roughly the time you played.
- [ ] Favorites, notes and categories are still there after closing and reopening Vitrina.

## Stores

For each store you use, check that installed games appear, that they open and that their time is counted.

- [ ] Steam
- [ ] Epic Games ★
- [ ] GOG ★
- [ ] Xbox ★
- [ ] Ubisoft Connect ★
- [ ] EA ★
- [ ] Battle.net ★
- [ ] Riot ★
- [ ] itch.io ★

## Controller and full screen ★

Enter with `F11` or, from the controller, by pressing the two small center buttons together: View + Menu on Xbox, Create + Options on PlayStation, − and + on Nintendo.

- [ ] The D-pad and the left stick move between games.
- [ ] The buttons shown on screen are the ones on your controller and do what they say.
- [ ] If you switch controllers or use the keyboard, the on-screen buttons change too.
- [ ] **Settings > Controller** shows your controller's name and lets you choose other buttons.
- [ ] Everything is readable from a distance, on a TV.

Note the controller's brand and model.

- [ ] In full screen, stay on a game: its music, or an ambient piece, fades in. It stops when you open a game and **M** mutes it.
- [ ] If you have Steam soundtracks installed, they play on their game.

## Emulators ★

- [ ] In **Settings > Emulators** you can add an emulator and the folder with your games.
- [ ] The games appear in the library and open with the emulator.
- [ ] Within seconds the cover, logo and background appear, and then the description. Note the ones left empty or with images from another game, and their file names.
- [ ] If you give an unknown recomp the original game’s name, its images appear.
- [ ] If you add a game by hand with its full name, its details fill in by themselves, even if it isn’t on Steam.
- [ ] If you change its name to another game’s, the details change and what you wrote is kept.
- [ ] Play time is counted.

## Backups ★

Restoring **replaces** your entire library and settings with the ones in the backup.

- [ ] Save a backup, then change the note on a game.
- [ ] Restore the backup: the note goes back to what it was.
- [ ] If you take the backup to another PC, Vitrina asks you to review manually added games before opening them.

## Display and performance

- [ ] With lots of games, scrolling is smooth and nothing freezes when a game opens or closes.
- [ ] With the keyboard only, you can find a game, filter, open its page and come back to the same place.
- [ ] With Windows high contrast on, you can see what is selected and which switches are on.
- [ ] The interface looks right at your Windows scale (100%, 125%, 150%…) and when moving between monitors.
- [ ] It moves smoothly. If it doesn't, try setting **Glass refraction** to zero in Settings and tell us whether it helps.

## Without WebView2 ★

Only if your PC doesn't have it yet. **Don't uninstall it to test this:** other programs use it.

- [ ] The installer downloads it and Vitrina opens afterwards.

## When you finish

- [ ] ★ If you have 0.12.0, update from Vitrina: in **Settings > About Vitrina**, select **Update to 0.13.0**. It closes, installs and opens again with your library intact. Vitrina then tells you that it has been updated.
- [ ] Installing again on top, with Vitrina open, closes it and keeps your library.
- [ ] When uninstalling, it asks whether you want to delete your data and respects your choice. If you choose **Yes**, your library, notes and play time are deleted.
