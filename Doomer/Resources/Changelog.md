# Changelog

Shown in Help > About Doomer. Changelog.es.md is its translation: both list the same versions, newest first.

## 1.26.0 - 2026-12-30
- A new batch without an image gets its WAD's title screen as its icon, if the WAD has one.
- Right-click a WAD > Use title screen as image does the same for the ones you already have.

## 1.25.0 - 2026-12-30
- The update dialog shows what's new since the version you have.
- The status bar shows how much of an update has been downloaded.
- Help > Check for updates looks for a new version without having to restart Doomer.

## 1.24.0 - 2026-12-30
- Adding a batch fills in the IWAD by the WAD's maps: DOOM or Doom II. It can be changed, and one you chose is left alone.
- A WAD whose batch uses a file that isn't on disk anymore (the source port included) says so on its button, and shows which one when the mouse is over it.

## 1.23.1 - 2026-12-30
- The list loads much faster when the icons are large images: Doomer keeps them scaled down instead of reading them whole every time.
- Editing a DSDA Doom batch with -file in its arguments no longer opens an empty form.
- A Doom Wiki URL with "%~" in it no longer keeps the game from starting.

## 1.23.0 - 2026-12-30
- Doomer opens with the size and position its window had when it was closed.
- Library > Play a random one (Ctrl+R) picks one of the WADs listed, following the search and the filters.
- A .wad, .pk3 or .pk7 can be dropped on the window to add a batch for it, like archives already could.
- Closing the batch form without saving asks first if anything was changed.

## 1.22.2 - 2026-12-30
- A batch no longer takes the favorite and history that one deleted outside Doomer left under its name.
- Batches run in their own folder, like when they're double-clicked, so hand-written ones with relative paths work.
- When a game fails with a long list of errors, only the last ones are shown, so the message fits on the screen.
- An update waits until the open game or window is closed, instead of closing Doomer over it.
- The + key adds a play on English keyboards too.
- The time played no longer includes the time the computer was asleep.

## 1.22.1 - 2026-12-29
- The installer is also in Spanish.

## 1.22.0 - 2026-12-29
- Doomer keeps how long you've played each WAD. It shows when the mouse is over it, and the list can be sorted by it.
- Doomer no longer freezes while it moves a large WAD to another drive.

## 1.21.0 - 2026-12-29
- Deleting a WAD's batch sends it and its icon to the Recycle Bin.
- WebP images can be used as icons.
- The search ignores accents: "musica" finds "Música".
- A launch that fails no longer counts as having played the WAD.
- Editing a batch written by hand no longer loses the arguments before its paths, or takes DSDA Doom for GZDoom because of them.
- Saving it no longer replaces another line, like a "copy", instead of the command.
- Batches with paths without quotes, options in another order, "start" or lines joined with "^" are understood.

## 1.20.0 - 2026-12-29
- New filter in the View menu to list only the WADs with a Doom Wiki page.

## 1.19.1 - 2026-12-29
- A damaged favorites and play history file is copied before anything is saved over it, and you're told about it.
- Opening Doomer while it's already open shows its window instead of opening a second one, which could lose changes.
- A batch with a "pause" no longer stays running forever, and its errors are shown.
- Doomer opens with the default settings, and tells you, when the settings file can't be opened.
- The .pk7 files that come in an archive with the WAD are added as extra files too.
- A new batch can't be saved over one whose game is open.
- The installers of past updates are deleted from the temp folder, and refreshing the list no longer uses up memory.
- Unexpected errors are saved to a log, and Doomer lets you keep using it when it can.

## 1.19.0 - 2026-12-29
- New Library menu with Refresh List, Mark all as favorites and Mark all as completed. View keeps only the filters.
- New Help menu with the keyboard shortcuts and About Doomer, which shows the changes in every version.

## 1.18.0 - 2026-12-28
- New View menu with the Favorites and Hide completed filters. It turns gold while either is on.
- Every WAD can be marked, or unmarked, as favorite or completed at once.

## 1.17.2 - 2026-12-23
- Changing the language applies to the whole app without restarting it.
- The Add buttons in the batch form no longer cut off their text in Spanish.

## 1.17.1 - 2026-12-23
- Internal changes only.

## 1.17.0 - 2026-12-23
- A WAD button's background is filled with its icon's main color.
- The icons' width and height keep their proportions in Settings, and are 120 x 90 by default.

## 1.16.0 - 2026-12-22
- New button in Settings to reset the icons' size and padding.
- Icons keep their aspect ratio when they're scaled to the button.

## 1.15.0 - 2026-12-21
- Everything can be done from the keyboard. Press F1 to see the shortcuts.
- The selected WAD gets a white ring while you use the keyboard.

## 1.14.0 - 2026-12-21
- An update you decline stays available from the version in the status bar.

## 1.13.0 - 2026-12-21
- The search box can be cleared with a button or with Esc.
- Launching a WAD with a play count of 0 sets it to 1.

## 1.12.0 - 2026-12-10
- Click a WAD's play count to add one, or right-click it to set it back to 0.
- The IWAD list always offers DOOM, Doom II, TNT and The Plutonia Experiment.
- The folder of an imported archive can have a different name from its batch.
- Fixed the blank space left at the bottom of the list after minimizing the window.

## 1.11.1 - 2026-12-01
- Launching a WAD no longer changes its play count, which is set by hand.

## 1.11.0 - 2026-11-03
- Each WAD keeps a count of the times it was played.
- Batches with accents or % in their paths launch correctly.
- Editing a batch written by hand keeps the lines Doomer doesn't write.
- A batch can't be edited or deleted while its game is running.
- If saving a batch fails, the files it moved or replaced go back to where they were.
- A new batch saved over another no longer inherits its icon, marks or play count.
- Deletes the folder extracted from an archive when the import is canceled or fails.
- A damaged settings file no longer stops the app from starting.
- Image downloads are limited to 20 MB, and stalled downloads are canceled.

## 1.10.0 - 2026-10-28
- WADs can be marked as completed, and the completed ones hidden from the list.
- Doomer minimizes itself while you play and comes back when the game closes.
- Favorites follow the chosen sort order instead of always going first.

## 1.9.1 - 2026-10-27
- Doom Wiki addresses with spaces are accepted.
- A message explains why the list is empty when there are no favorites to show.

## 1.9.0 - 2026-10-27
- New filter to list only your favorites.

## 1.8.0 - 2026-10-27
- Favorites show a star that can be clicked to mark or unmark them.
- Each WAD can have a Doom Wiki page, which opens from its menu or its globe icon.

## 1.7.0 - 2026-10-27
- Each game's IWAD can be set in Settings and picked by name.
- A WAD's button shows a loading spinner while its game starts.

## 1.6.11 - 2026-10-22
- Batches can have extra arguments, such as -skill 4 or -complevel 9.
- A batch can be renamed and its image replaced when editing it.
- A WAD's extra files move along with it, and the other batches that use them are updated.
- An image picked with Browse is copied instead of moved.
- A game that's already running isn't launched again.
- Settings checks the file extensions before saving.
- Leftover temporary images are deleted.

## 1.6.0 - 2026-10-21
- The settings file is organized into ports, folders and interface. Earlier files are converted automatically.

## 1.5.1 - 2026-10-21
- Context menus use the dark theme.

## 1.5.0 - 2026-10-21
- WADs can be sorted by name or by last played, and marked as favorites.
- Games launch without a console window. If a batch fails, its error is shown.
- Batches can have several plugins, picked from the plugins folder.
- The IWAD can be picked from a list.
- Archives can be dropped on the main window, and extra files on their list.
- Change image, Open WAD folder and Duplicate were added to the WAD's right-click menu.
- Updates are verified before they're installed, and a version can be skipped.

## 1.4.0 - 2026-10-21
- Extra files are managed in a list, with buttons to add and remove them.

## 1.3.0 - 2026-10-15
- The app is available in Spanish, and the language can be chosen in Settings.
- WADs load in the background, so the window doesn't freeze.
- Batches can load extra files, such as .deh and .bex patches.
- Batches with .pk3 or .pk7 files always use GZDoom.
- The status bar shows the app's version.

## 1.2.1 - 2026-10-14
- The installer shows Dekar as the publisher.

## 1.2.0 - 2026-10-13
- Batches can be created from a .zip, .rar or .7z archive.
- A batch's image can be downloaded from an address or pasted with Ctrl+V.
- Settings opens from a gear button.

## 1.1.3 - 2026-10-07
- WADs are moved into a folder of your choice when a batch is saved.
- The Browse buttons in the batch form are aligned with their text boxes.

## 1.1.2 - 2026-10-07
- No changes from 1.1.0.

## 1.1.0 - 2026-10-06
- First version with an installer. It updates itself from then on.
- List of WADs with their icons, a search box and a dark theme.
- Batches can be created, edited and deleted from the app, with their image.
- Supports GZDoom and DSDA Doom.
- Settings screen for the executables and folders.
