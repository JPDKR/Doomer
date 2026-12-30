# GZDoom Batch Launcher (a.k.a. Doomer)

![Doomer.](/Doomer/Doomer.ico)</br>

Doomer is a small WinForms app I built while playing some Doom. I always wondered what it would look like to have a simple UI listing all of my <ins>.bat</ins> launchers as clickable icons, instead of digging through a folder — so here it is.

## Requirements

* Windows (x64). The installer bundles the .NET 10 runtime, so no separate .NET install is needed.
* [GZDoom](https://zdoom.org/downloads) and/or [DSDA Doom](https://github.com/kraflab/dsda-doom) installed somewhere on disk.
* Your IWADs, WADs and batch files organized in folders (see Configuration below).

## Configuration

The app reads its settings from `%AppData%\Doomer\appsettings.json`, which is created on first run. You can edit that file directly, or open **Settings** with the gear (⚙) button in the app's menu to change everything (including browsing for the executables and folders) without touching JSON.

```json
{
  "Ports": {
    "GZDoom": {
      "Path": "D:\\gzdoom\\gzdoom.exe",
      "Plugins": "plugins"
    },
    "DSDADoom": {
      "Path": "E:\\DSDA\\dsda-doom.exe"
    }
  },
  "Folders": {
    "Batches": {
      "Path": "D:\\GZDoom\\batchs",
      "Extension": ".bat"
    },
    "Images": {
      "Path": "D:\\GZDoom\\batchs\\Pics",
      "Extension": ".png"
    },
    "Wads": {
      "Path": "D:\\GZDoom\\wads"
    }
  },
  "Interface": {
    "Language": "",
    "Icons": {
      "Width": 120,
      "Height": 90,
      "Padding": 5,
      "KeepAspectRatio": true
    }
  }
}
```

* **Ports.GZDoom.Path**: full path to your `gzdoom.exe`.
* **Ports.GZDoom.Plugins**: GZDoom's plugins folder (relative to your GZDoom install, or a full path), where optional plugins live, e.g. SmoothDoom, Corruption Cards.
* **Ports.DSDADoom.Path**: full path to your `dsda-doom.exe` (optional — only needed for DSDA Doom batches). At least one of the two executables must be set.
* **Folders.Batches**: where your `.bat` launchers live, and their extension.
* **Folders.Images**: where the button icons live, and their extension.

  Extensions can be written with or without the dot (`bat` is saved as `.bat`). Settings won't save an empty or invalid one, and if the file has one, the default (`.bat` or `.png`) is used instead.
* **Folders.Wads**: where your WADs live. Archives opened with **From archive...** are extracted here, and a WAD picked from somewhere else is moved here when its batch is saved.
* **IWads**: where each game's IWAD is (`Doom`, `Doom2`, `Tnt`, `Plutonia`), e.g. `D:\DSDA\DOOM2.WAD`. The IWAD list of a new batch offers these four; one left empty is offered by its file name (`doom2.wad`), which the source port looks for in its own folders.
* **Interface.Language**: the app's language — `en` (English) or `es` (Español). Leave it empty to follow Windows' language (English if Windows uses one the app isn't translated to).
* **Interface.Icons**: size and spacing of the buttons in the main window. An image keeps its proportions: it's scaled to fit that size and centered on its button. With `KeepAspectRatio` on (**Keep aspect ratio** in Settings), only the width is edited and the height follows it, keeping the proportions the size had; turn it off to set each one freely. **Reset** in Settings puts back the original size (120 × 90, padding 5).

If the file can't be read (e.g. a typo left it as invalid JSON, or another program has it locked), Doomer starts with the default settings and tells you what's wrong with it, so you can fix it by hand or set everything again from Settings (saving replaces the file).

Settings files from Doomer 1.5.1 and earlier, which kept these under `GZDoom` and `DSDADoom`, are moved to this layout the first time the app starts, and the old file is kept as `appsettings.old.json`.

### Translations

UI texts live in `Doomer/Resources/Strings.resx` (English) and one `Strings.<language>.resx` per translation, e.g. `Strings.es.resx`. To add a language, copy `Strings.es.resx` with the new language code, translate its values, and add it to `Localization.Languages` in `Doomer/Resources/Localization.cs` so it shows up in Settings. A test checks that every translation has all the strings and the same `{0}` placeholders as English.

## Using the app

The main window lists one button per batch file found in `Folders.Batches.Path`, using the matching image from `Folders.Images.Path` (same file name, different extension) as its icon — falling back to plain text if no image is found. The space the image leaves free on its button is filled with the image's main color (orange for Sunlust, say); a black and white image keeps the dark background. The icons are kept scaled to their buttons in `%LocalAppData%\Doomer\thumbnails`, so large images don't slow the list down; that folder can be deleted, since Doomer makes them again. Use the search box in the menu to filter the list by name, whatever its case or accents.

Only one Doomer runs at a time: opening it again brings its window to the front. It opens with the size and position it had when it was closed.

Can't decide? **Library > Play a random one...** picks one of the WADs listed (so the search and the filters narrow it down) and asks whether to play it or pick another.

Click a button to run its batch file. It runs in its own folder, like when it's double-clicked in Explorer (a batch on a network path runs in Doomer's), and without a console window; if it fails (e.g. the executable was moved), Doomer shows the error instead (the end of it, if it's long). A `pause` in the batch is skipped, since there's no console to press a key in. While the game loads, its button shows **Loading...** and the rest of the window can't be used; once the game's window comes to the front (or after 20 seconds if it never does), Doomer minimizes itself, and it comes back when you close the game. Switching to a window that was already open while the game loads doesn't count as the game showing up. While a WAD's game is open, clicking its button again (or double-clicking it) doesn't launch a second copy; the status bar says it's already running. While it's open, its batch can't be edited, deleted or given a Doom Wiki URL: cmd keeps reading the batch file until the game closes, so changing it then would break the launch. Close the game first.

A WAD whose batch uses a file that isn't on disk (the source port, the IWAD, the WAD or an extra file) says **Missing file** on its button, and which one when you hover over it. Relative paths are looked for in the batch's folder, the source ports' and the ones in `DOOMWADDIR` and `DOOMWADPATH`; one your source port finds through its own settings may show as missing, but it still launches. It's checked when the list loads, so press **F5** after putting the file back.

Use **Sort** in the menu to list the WADs **By name**, **By last played** (most recent first) or **By time played** (most played first); WADs never played go last. Mark the ones you play the most as **Favorite** from their right-click menu: they get a gold border and a star in the corner, and stay where the sort order puts them. You can also click that star (it shows up when you hover over a WAD) to mark or unmark it. Choose **View > Favorites** in the menu to list only your favorites (the search still applies); choose it again to list them all. Mark the WADs you've finished as **Completed** from their right-click menu or with the check in their bottom-left corner (it shows up when you hover over a WAD): their image is shaded and the check stays green. Choose **View > Hide completed** to leave them out of the list, so it only shows what you have left to play; a WAD you mark as completed while it's on goes away. Choose **View > With Doom Wiki page** to list only the WADs that have one. The filters can be combined with each other and with the search. Each filter has a check mark while it's on, and **View** itself turns gold. **Library > Mark all as favorites** and **Library > Mark all as completed** mark every WAD at once, including those the search or a filter hides, after asking you to confirm; once all of them are marked, the same option unmarks them all. Each WAD keeps a count of the times you've played it, which you set yourself: launching a WAD only changes it the first time, when it goes from 0 to 1, and a launch that fails doesn't count. Click the count in its top-right corner (it shows up when you hover over a WAD) to add one, right-click it to set it back to 0, or use **Times played...** in its right-click menu to enter any number. A WAD with a count above 1 always shows it (**×2**, **×3**...). Doomer also adds up how long each WAD's game has been open, launched from Doomer, and shows it when you hover over the WAD. The time the computer is asleep isn't counted, nor is the time after you close Doomer while playing. Favorites, completed WADs, play history, time played, the sort order, the filters and the window's position are kept in `%AppData%\Doomer\library.json`. If that file can't be read, Doomer tells you and starts without them, and copies it to `library.damaged-<date>.json` before saving anything over it.

Right-click any WAD button to:

* Mark or unmark it as a **Favorite**.
* Mark or unmark it as **Completed**.
* Set its **Times played** (launching it only takes a count of 0 to 1).
* **Edit** its batch file. You can also rename it there: its icon and its favorite/play history go along with it (a name another batch already uses isn't accepted). The Image box shows its current icon; pick, paste or enter another one to replace it, or leave it as it is to keep it.
* **Change image**: pick a new icon. The file is copied into `Folders.Images.Path`, so the original stays where it was.
* **Use title screen as image**: make the WAD's own title screen its icon, asking first if it already has one. Many WADs use the game's colors for it, so they need the batch's IWAD, or one set in Settings, to be found.
* **Open WAD folder**: opens Explorer with the batch's WAD selected. Relative WAD paths are resolved from the source port's folder.
* **Open Doom Wiki page**: opens the WAD's Doom Wiki page in your browser, if it has one. A WAD with a page also shows a globe in its button's bottom-right corner; clicking it opens the page too.
* **Doom Wiki URL...**: set, change or remove (leave it empty) the WAD's Doom Wiki page. It's also in the batch form.
* **Duplicate** it under a new name (e.g. to try the same WAD with another plugin), along with its icon.
* **Delete** it. The batch and its icon image, if one exists, go to the Recycle Bin (a drive without one, like a network drive, deletes them for good). Deleting it also removes its favorite, completion and play history.

Pressing on one of the corner icons (star, check, globe or count) and releasing elsewhere on the button does nothing, so it never launches the game by accident.

### Keyboard

Everything can be done from the keyboard. Press **F1** in the main window, or choose **Help > Keyboard shortcuts**, to see these shortcuts:

| Key | Does |
|---|---|
| **Ctrl+N** | Add a batch |
| **Ctrl+F** | Go to the search box (**Esc** clears it; **Esc** again or **↓** goes back to the WADs) |
| **F5** | Refresh the list (also **Library > Refresh List**) |
| **Ctrl+R** | Play a random WAD |
| **Ctrl+,** | Settings |
| **Ctrl+U** | Update, when a new version is available |

On the selected WAD (it gets a white ring once you use the keyboard):

| Key | Does |
|---|---|
| **Arrows** | Move around the grid; **Home** / **End** go to the first / last WAD |
| **Enter** | Play |
| **Shift+F10** or the Menu key | Its right-click menu |
| **F2** | Edit |
| **Del** | Delete |
| **Ctrl+D** | Duplicate |
| **F** / **C** | Mark or unmark it as favorite / completed |
| **+** / **−** | One play more / less |
| **W** | Open its Doom Wiki page |

In the batch form and in Settings, **Enter** saves and **Esc** closes without saving (the batch form asks first if you changed anything).

### If something goes wrong

An error Doomer didn't expect is saved, with its details, to `%AppData%\Doomer\errors.log`, and Doomer asks whether to keep going or close. The file stays on your computer (it may have paths with your user name, so check it before sharing it). Once it reaches 1 MB it's kept as `errors.old.log` and a new one is started.

### About Doomer

**Help > About Doomer** shows the installed version, a link to this repository and the changes in every version. They come from `Doomer/Resources/Changelog.md` and its translation, `Changelog.es.md`, which are part of the app, so they show without a connection.

## Adding a new batch file

Whenever you download a new WAD and want a launcher for it, use **Add Batch File** from the menu:

![Add Batch File form](docs/add-batch-file.png)

* <ins>File Name</ins>: the name the batch file (and its button) will use. Its icon is the image with that same name in `Folders.Images.Path`, which the Image field below saves for you.
* <ins>Source Port</ins>: **GZDoom** or **DSDA Doom**. It picks which executable from your settings the batch launches, and how the command is written.
* <ins>IWAD</ins>: the path to the IWAD your WAD was made from. The `.wad` extension is optional — it's added automatically if you leave it out. For example, if your IWADs are under `D:\GZDoom\wads\doom2.wad`, enter `wads/doom2`. The list always offers the four games' IWADs (DOOM, Doom II, TNT and The Plutonia Experiment), each at the path set for it in Settings, or by its file name if none is set — or type any other path. Once you pick the WAD, an empty IWAD is filled in by its maps: DOOM for `E1M1`, Doom II for `MAP01` (TNT and Plutonia use those names too, so pick them yourself). One you chose is left alone.
* <ins>WAD</ins>: the path to the WAD itself, same rule — with or without `.wad`. Other extensions source ports load (e.g. `.pk3`, `.zip`, `.deh`) are kept as-is; a dot in the name alone isn't taken for one, so `wads/eviternity.v1.1` becomes `wads/eviternity.v1.1.wad`. For the Ancient Aliens WAD at `D:\GZDoom\wads\Ancient Aliens\aaliens.wad`, enter `wads/Ancient Aliens/aaliens`.
* <ins>Extra files (optional)</ins>: other files loaded right after the WAD, such as `.deh`/`.bex` patches or a music WAD. Add them with **Add...** or by dropping them from Explorer onto the list, and take them out with **Remove** (or the Delete key).
* <ins>Plugins (optional, GZDoom only)</ins>: extra files you want loaded alongside the WAD (e.g. SmoothDoom, Corruption Cards, IDClever), as many as you like. **Add...** lists the `.wad`/`.pk3`/`.pk7`/`.zip`/`.deh`/`.bex` files in the `Ports.GZDoom.Plugins` folder (relative to your GZDoom install) that the batch doesn't have yet; **Remove** (or the Delete key) takes them out. They're loaded last, in the order they're listed. If a plugin isn't in the folder when you save, you'll be asked to confirm.
* <ins>Arguments (optional)</ins>: anything else to pass to the source port, written at the end of the command as you type it, e.g. `-skill 4 -warp 1`, or `-complevel 9` for DSDA Doom. Arguments added by hand at the end of a batch's command show up here when you edit it, so saving it keeps them.
* <ins>Image (optional)</ins>: the icon for the WAD's button. A new batch without one gets the WAD's title screen, if it has one. Pick a file (PNG, JPG, BMP, GIF or WebP) with **Browse...**, paste the image's URL (right-click the image in your browser > Copy image address; it's downloaded when you save), or right-click the image > Copy image and press **Ctrl+V** in the Image box. Either way the image is stored in `Folders.Images.Path` under the batch's name; a file picked with **Browse...** is copied, so the original stays where it was. Some sites, like Doom Wiki, block downloads from apps — use Copy image + Ctrl+V for those. A download over 20 MB, or one that takes more than 30 seconds, isn't saved.
* <ins>Doom Wiki (optional)</ins>: the WAD's Doom Wiki page (or any other web page about it), e.g. `https://doomwiki.org/wiki/Sigil`; `https://` is added if you leave it out, and spaces become underscores, like Doom Wiki's page names (`Ancient Aliens` -> `Ancient_Aliens`). It's saved in the batch file as a `rem` line, which cmd skips, so it stays with the batch when it's renamed or duplicated. Right-click the WAD's button > **Open Doom Wiki page** to open it.

If a batch file with the same name already exists, you'll be asked to confirm before it's overwritten (if its game is open, close it first). The new batch starts fresh: it doesn't keep the old one's icon (unless you pick it again), favorite, completion or play count. If you enter a full (rooted) path for IWAD, WAD or an extra file that doesn't exist on disk, you'll also get a confirmation before the batch is created — relative paths aren't checked, since they're resolved by the source port at launch time, not by Doomer. A WAD picked from outside `Folders.Wads.Path` is moved into it when you save, along with the extra files in the WAD's folder (those in other folders, like a music WAD you share between batches, stay put), and the batch points to their new place. If a file with the same name is already there, you're asked before it's replaced, and it's only deleted once the batch is saved: if saving fails, everything goes back where it was. Any other batch that loaded those files is updated to point there too, and you're told which ones.

Both IWAD and WAD have a **Browse...** button to pick the file instead of typing the path.

If you just downloaded a WAD as an archive (`.zip`, `.rar` or `.7z`), use **From archive...** at the top of the form. It extracts the archive into its own folder inside the WADs directory named after it with each word capitalized (e.g. `D.O.O.M..rar` → `<WADs>\D.O.O.M\`, `ancient aliens.zip` → `<WADs>\Ancient Aliens\`) — if everything in the archive is inside a single folder, that folder's contents go straight into it — fills in WAD with the `.wad`/`.pk3`/`.pk7` it finds there (asking you to pick one if there are several), and, for a new batch, uses the folder name as the File Name if you haven't typed one yet. Before extracting, it shows the suggested folder name so you can keep it or type a different one. The folder and the batch can have different names: type the batch's name in File Name first, or change it after the import (e.g. the folder `DBP47 Dreamcatcher Apparatus` for the batch `Dreamcatcher Apparatus`); the image always takes the batch's name. You can also drag the archive from Explorer and drop it on Doomer's main window: Add Batch File opens and goes straight to that step. Dropping a `.wad`, `.pk3` or `.pk7` there opens it with that WAD and a name taken from the file. If the extraction fails, you cancel picking the WAD, or you close the form without saving, the folder it extracted into is deleted (unless it already existed before).

The end result is a `.bat` file with a command like this:

```
GZDoom:    "D:\gzdoom\gzdoom" -iwad "wads/doom2.wad" -file "wads/Ancient Aliens/aaliens.wad"
DSDA Doom: "E:\DSDA\dsda-doom" "WadSmoosh/source_wads/tnt.wad" "wads/D.O.O.M\DrakeRC2.wad" -complevel 9
```

Batches are saved as UTF-8. One with accented characters in a path (e.g. `D:\Juegos\Música\sigil.wad`) gets a first line, `@chcp 65001>nul`, which switches the console to UTF-8 so cmd finds the files. A `%` in a path or the arguments is written as `%%`, since cmd would otherwise take it for a variable. Batches written by hand in an older editor's encoding are read correctly too.

When you edit a batch written by hand, saving only replaces its command: other lines, like `@echo off` or `cd /d`, and what comes before the executable, like `start "" /wait`, stay where they were. The command can have its options in any order, paths without quotes, and lines joined with `^`; arguments before the paths are moved after them. It needs an IWAD and a WAD: one without them isn't recognized, and saving it replaces the whole batch. A batch that runs DSDA Doom with `-iwad`/`-file` is still recognized as DSDA Doom by its executable's name. Keep in mind that saving writes the executable from your settings and writes any `%` literally, so a `%USERPROFILE%` in a hand-written path stops working once the batch is saved from Doomer.

A GZDoom batch with plugins also gets a first line, `rem Doomer plugins folder: plugins`, recording the plugins folder it was written with. That way its plugins are still recognized when you edit it after changing the folder in Settings; when you save it again, they're written under the new folder.

## Building and testing

```
dotnet build
dotnet test
```

`Doomer.Tests` covers the services in `Doomer/Services`: building and parsing batch commands (including `%`, hand-written batches and their encoding), launching batches (a real hidden cmd run on a path with accents and `%`), moving WADs and undoing a failed save, extracting archives, the IWAD list, finding plugins, icons and image downloads (against a local HTTP server), favorites, play history and play counts, the error log, and the update check (including the installer's SHA-256). It also checks that every translation has all the strings.

## Creating an installer

To build a distributable installer that doesn't require .NET or Visual Studio on the target machine:

1. Install [Inno Setup](https://jrsoftware.org/isinfo.php) (one-time, on the machine building the installer).
2. Run:
   ```powershell
   .\installer\publish.ps1 -Version 1.0.0
   ```

This publishes a self-contained, single-file build of the app (bundling the .NET runtime) and, if Inno Setup is found, compiles it into `installer\Output\DoomerSetup-<version>.exe`. That single file is all you need to hand out — it installs the app, creates Start Menu/desktop shortcuts, and registers an uninstaller. It's in English or Spanish, following Windows' language.

## Releasing an update

On startup, and from **Help > Check for updates**, Doomer checks the [latest GitHub release](https://github.com/JPDKR/Doomer/releases/latest). If its tag is newer than the installed version, the app offers to update, showing what's new since the installed version (read from the release's changelog; without it, the update is offered just the same): it downloads the `DoomerSetup-<version>.exe` attached to the release, checks it against the SHA-256 GitHub publishes for it, installs it silently and relaunches. If a game or a dialog is open by then, it waits until it's closed. An installer that doesn't match, or a release without that hash, isn't run. Choosing **Skip this version** stops it from asking about that version again; a newer one is still offered. Whether you choose **Not now** or **Skip this version**, the version in the status bar turns into a green **↑ v… available** until you update: click it (or press **Ctrl+U**) to update. Your settings live in `%AppData%\Doomer`, so updating doesn't touch them.

To publish a new version, first add what changed to both `Doomer/Resources/Changelog.md` and `Changelog.es.md`, under a `## <version> - <date>` heading at the top (a test checks that both have the same versions). Then push a version tag:

```
git tag v1.1.0
git push origin v1.1.0
```

The `Release` workflow builds the installer for that version and attaches it to a new GitHub release. It stops before building anything if either changelog has no entry for that version; add it, then delete the tag (`git push --delete origin v1.1.0` and `git tag -d v1.1.0`) and push it again.

## Roadmap

- [x] Support multiple WAD/plugin files per batch.

## License

[MIT](LICENSE)
