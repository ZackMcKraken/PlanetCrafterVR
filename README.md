# Planet Crafter VR

[![Planet Crafter VR video](thumbnail.png)](https://www.youtube.com/watch?v=Iu5iqXeYijk)

[Version française](README.fr.md)

Play [The Planet Crafter](https://store.steampowered.com/app/1284190/The_Planet_Crafter/) in VR with motion controllers.

This is a BepInEx plugin that works on top of [UUVR](https://github.com/Raicuparta/uuvr), the universal Unity VR mod by Raicuparta. UUVR puts the game in the headset. This plugin adds the hands.

> **Unofficial fan project**, not affiliated with Miju Games or Raicuparta.
> **Tested on one setup only:** Pimax Crystal with its controllers, in OpenXR through Pimax Play, on Windows 11, with the Steam version of the game. Other headsets may work, but nobody has confirmed it yet. Reports are welcome in the Issues tab.

## What it does

- Aim, mine, open containers and build with your controller, with a laser to show where.
- Holds the multi-tool in your hand.
- Maps all the important actions to controller buttons and sticks.
- Lets you point at menus with the controller.
- Follows your head when you lean or crouch.
- Recenters the view at any time.
- Plays the intro video on a cinema screen instead of in your face.
- Removes the blur behind menus, motion blur, the crosshair and the 60 fps limit of the main menu.

## Requirements

- The Planet Crafter on PC.
- A PC VR headset with two controllers.
- [Rai Pal](https://github.com/Raicuparta/rai-pal), which installs UUVR and BepInEx for you. This plugin was made with UUVR 0.4.0.

The Planet Crafter, UUVR, BepInEx and Rai Pal are not included in this download.

## Installation

**1. Get UUVR running first**

1. Install Rai Pal and open it.
2. Select The Planet Crafter and install **UUVR Mono Modern**.
3. Start the game from Rai Pal with **Run Game Executable**, check that it shows up in the headset, then close it.

**2. Add this plugin**

1. Download `PlanetCrafterVR-x.y.z.zip` from the Releases page.
2. Press Windows + R, paste this and press Enter:
   `%APPDATA%\raicuparta\rai-pal\data\installed-mods`
3. Open the folder with a long number as its name, then `bepinex`. You should see a `BepInEx` folder.
   If you have several numbered folders, the right one has `Planet Crafter` on the first line of `BepInEx\LogOutput.log`.
4. Extract the zip there, so that its `BepInEx` folder merges with the existing one. You should end up with
   `...\bepinex\BepInEx\plugins\PlanetCrafterVR\PlanetCrafterVR.dll`
5. Start the game from Rai Pal again.

On first launch, the plugin applies the UUVR settings it needs (OpenXR, and the menus on a panel in front of you). It does this once, so you can change them afterwards.

If the plugin disappears after reinstalling or updating UUVR, extract the zip again.

## Controls

| Controller | Action |
| --- | --- |
| Right trigger | Mine, interact, build, click in menus |
| Left trigger | Cancel (right mouse button) |
| A | Jump |
| B, short press | Inventory |
| B, long press | Pause menu |
| X | Flashlight |
| Y | Construction menu |
| Right grip, held | Build the same object several times without reopening the menu, or move all items of a kind at once (holds Ctrl) |
| Left stick | Move |
| Left stick click | Start or stop running |
| Right stick left / right | Turn |
| Right stick up / down | Change tool mode, or rotate the object to build |
| Both sticks held down for 1 second | Recenter the view |

The plugin presses the game's default keyboard keys (WASD, Space, Tab, Escape, F, Q, Shift, Ctrl). If you changed the key bindings in the game, set these back to default.

## Settings

Install **BepInExConfigManager** (also available in Rai Pal) and press **F5** in game to change the settings. The window fills the screen, and the game controls are paused while it is open.

You can also edit `BepInEx\config\zackmckraken.planetcraftervr.cfg` with a text editor while the game is closed.

The most useful ones:

- **Controls > Snap turn**: turn in steps, if smooth turning makes you sick.
- **Controls > Smooth turn speed**
- **Head > Head movement range**: how far you can lean, 50 cm by default. If you feel too high, too low or off center, recenter the view.
- **Aiming > Ray pitch**, **Tool > Tool rotation** and **Tool > Laser rotation**: adapt the aim to your controllers.
- **Menus > Main menu rotation**: if the planet is not behind the main menu.
- **Menus > Background opacity** and **Pointer smoothing**: whole numbers from 1 (or 0) to 10.

## Known limitations

- Only tested on a Pimax Crystal (see above). In OpenXR, controllers are declared as Oculus Touch. Headsets that do not support that profile only get aiming and the trigger.
- Left handed mode exists but is untested.
- SteamVR (OpenVR) mode still works as a fallback if you change `Preferred VR APi` in UUVR's settings, but it receives less testing. In that mode, the right grip only builds several times if you bind it to the RB button in SteamVR's controller settings.
- The character's arms are hidden, and so are the chunks that fly to the tool while mining.
- Multiplayer is untested.
- A game or UUVR update can break the plugin.

## Troubleshooting

- **Some buttons or the recentering do nothing:** check that both controllers are on and tracked. The log should contain `Left controller found` and `Right controller found`.
- **F5 does nothing:** put the headset on, or click inside the game window on your monitor first.
- **Nothing in the headset:** start the game from Rai Pal, and check that UUVR works without this plugin.

## Reporting a problem

Open an issue with your headset, your controllers, and the file `BepInEx\LogOutput.log`. Check the log for personal information first, such as your Windows user name in folder paths.

## Uninstall

Delete the folder `BepInEx\plugins\PlanetCrafterVR`.

## Building

No SDK needed, only Windows PowerShell:

```powershell
.\build.ps1 -GameDir "C:\Program Files (x86)\Steam\steamapps\common\The Planet Crafter" -BepInExDir "<path to the BepInEx folder>"
```

The DLL and the zip are created in `dist`.

## Credits

- [Raicuparta](https://github.com/Raicuparta) for UUVR and Rai Pal. None of this would exist without them. See [raicuparta.com](https://raicuparta.com) for more of that work.
- The [BepInEx](https://github.com/BepInEx/BepInEx) and [Harmony](https://github.com/pardeike/Harmony) teams.
- Miju Games for The Planet Crafter.
- Made by ZackMcKraken, with code written with the help of Claude (Anthropic).

## License

[GPL-3.0-or-later](LICENSE)
