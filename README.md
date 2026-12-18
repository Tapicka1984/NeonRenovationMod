# Neon Renovation Mod

A mod for **Third Crisis: Neon Nights**. A letter arrives in the mailbox by Zoey's door, offering her a new home.

## What it adds

- A renovation offer in Zoey's mailbox, with a catalogue where you can compare the flats and walk through them before you buy.
- Seven furnished flats. Every flat you buy stays yours.
- The work takes 4 hours of real time. The clock also runs while the game is closed, and two workers guard the door.
- Zoey's original flat doesn't change. Her door asks which home she wants to enter, so story missions keep working.
- A bed (sleep until morning and save) and a working shower in every flat.

| Flat | Price | Size | Bedrooms | Bathrooms | Balcony |
|---|---|---|---|---|---|
| Micro Studio | 6.000 | 18 m² | studio | 1 | no |
| L-Shape Economy | 11.000 | 32 m² | 1 | 1 | no |
| Square Standard | 17.000 | 45 m² | 2 | 1 | yes |
| T-Shape Comfort | 25.000 | 58 m² | 2 | 1 | yes |
| Long Premium | 38.000 | 72 m² | 2 | 2 | yes |
| Luxury Suite | 60.000 | 90 m² | 2 | 3 | yes |
| Halcyon Residence | 75.000 | 160 m² | 4 | 2 | no |

It works on its own. The [Neon Apartment Mod](https://github.com/Tapicka1984/NeonApartmentMod) can be installed at the same time.

## Install

You need the game on Windows, [BepInEx 5 (x64)](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.3) and [Python 3](https://www.python.org/downloads/).

1. Unzip BepInEx into the game folder, so that `winhttp.dll` is next to the game's `.exe`.
2. Start the game once and close it.
3. Open `BepInEx/config/BepInEx.cfg` and set `HideManagerGameObject = true`.
4. Download this repository (Code > Download ZIP) and copy its `BepInEx` folder into the game folder.
5. Run `BepInEx/plugins/NeonRenovationMod/get_sprites.bat`. It should end with `Done`.
6. Start the game and check the mailbox by Zoey's door.

Step 5 is needed because the flats are furnished with the game's own sprites. They are not included here. The script copies them from your installed game and draws the pictures for the catalogue.

If the script can't find the game, pass the path to it:

```
python get_sprites.py "D:\SteamLibrary\steamapps\common\Third Crisis Neon Nights"
```

To update, copy the new files over the old ones and run `get_sprites.bat` again. Don't delete the old folder, your purchases are in it.

## Add your own flat

Every flat is one folder with a `flat.json`, no programming needed. The format is described in [FLATS.md](BepInEx/plugins/NeonRenovationMod/FLATS.md).

## Saves

The mod keeps its progress in `BepInEx/plugins/NeonRenovationMod/saves`, one file for each game save. It doesn't add its own data to your game saves. Money you pay and time you sleep are normal game changes and are saved by the game.

The game makes an autosave after each purchase. One renovation runs at a time.

To uninstall, leave the new home, save the game outside and delete the `NeonRenovationMod` folder.

## Controls in the flat

| Keys | Action |
|---|---|
| Ctrl + PageUp / PageDown | Room brightness |
| Ctrl + Shift + PageUp / PageDown | Lamp brightness |
| Mouse wheel | Zoom |

Numpad + and - work too.

## Settings

The config file is `BepInEx/config/cz.tappy.neonrenovation.cfg`. It appears after the first start with the mod. You can change the renovation time, brightness, zoom and the workers there.

Set `EnableDebugKeys = true` to turn on the test keys:

| Keys | Action |
|---|---|
| Ctrl + F6 | Finish the renovation now |
| Ctrl + Shift + F6 | Write the current position to the log |
| Ctrl + F7 | Open the catalogue (on Zoey's floor) |
| Ctrl + Shift + F7 | Reset the mod in the current save |

## Problems

The log is in `BepInEx/plugins/NeonRenovationMod/NeonRenovationMod.log`. Please attach it when you open an issue.

## Build

You need the .NET SDK and the game with BepInEx installed.

```
dotnet build -c Release -p:GameDir="D:\SteamLibrary\steamapps\common\Third Crisis Neon Nights"
```

---

Unofficial fan mod, not connected to the developers of the game.
