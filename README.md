# KCES2-CRC3D3-Mods

BepInEx 5 plugins for KCES2 and CRC3D3.

## Supported games

- CRC3D3 third trial (try3), with its 2026.11.15 rebuild.
- KCES2 trial that comes with the CRC3D3 third trial (folder `kces2_try`).

The second trial (try2) is no longer supported. The retail release is not supported yet.

At time of writing, CRC3D3.KCES2LoaderFix also works on COM3D2.5 (which loads KCES1) because of how trivial it is.

## Plugins for KCES2 and CRC3D3

| Plugin                                           | Effect                                          |
|--------------------------------------------------|-------------------------------------------------|
| [KCES2.SkipIntro](src/KCES2.SkipIntro/README.md) | Skips the logo and the caution screen at start. |

## Plugins for CRC3D3

| Plugin                                                       | Effect                                                                              |
|--------------------------------------------------------------|-------------------------------------------------------------------------------------|
| [CRC3D3.CustomScripts](src/CRC3D3.CustomScripts/README.md)   | Loads `.ks` script files from mod folders: replaces game scripts or adds new ones.  |
| [CRC3D3.DebugTools](src/CRC3D3.DebugTools/README.md)         | Shows a debug overlay with the field event points in range and their scripts.       |
| [CRC3D3.EscMenu](src/CRC3D3.EscMenu/README.md)               | Adds the Esc menu rows that other plugins declare, with shared groups.              |
| [CRC3D3.KCES2LoaderFix](src/CRC3D3.KCES2LoaderFix/README.md) | Fixes KCES2 started from CRC3D3 (Edit buttons) loading without its BepInEx plugins. |
| [CRC3D3.KeyHints](src/CRC3D3.KeyHints/README.md)             | Shows key hints at the bottom right for keys that other plugins declare.            |
| [CRC3D3.UiSkin](src/CRC3D3.UiSkin/README.md)                 | Changes the frames and panels of the game UI with skin packs from BepInEx/UiSkins.  |

## Install

1. Install BepInEx 5 (x64) in the CRC3D3 folder, the folder with `CRC 3D 3.exe`. The plugins are tested with BepInEx 5.4.23.5.
2. For the plugins in KCES2, also install BepInEx 5 (x64) in the KCES2 folder (`kces2_try`).
3. Build the plugins. See [BUILD.md](BUILD.md).
4. Copy each plugin DLL to `BepInEx/plugins/<plugin name>/` in the folder of the program that the plugin is for.

If you start KCES2 from the Edit buttons of CRC3D3, install CRC3D3.KCES2LoaderFix in CRC3D3. Without it, KCES2 starts without its plugins.

On Linux with Proton or Wine, set the environment variable `WINEDLLOVERRIDES="winhttp=n,b"`. Without it, BepInEx does not load.

## Problems

Report problems in the [GitHub issues](https://github.com/tanikazhou/KCES2-CRC3D3-Mods/issues). Attach these logs:

- `BepInEx/LogOutput.log` in the folder of the program (CRC3D3 or KCES2).
- The Unity log `Player.log`: `%USERPROFILE%\AppData\LocalLow\KISS\CRC 3D 3\` for CRC3D3, `%USERPROFILE%\AppData\LocalLow\KISS\CR EditSystem\` for KCES2. On Linux, this folder is in the Wine prefix, under `drive_c/users/<user>/`.

## License

BSD Zero Clause License. See [LICENSE](LICENSE).

## Disclaimer

These plugins are unofficial. [KISS](https://www.kisskiss.tv/), the maker of CRC3D3 and KCES2, does not endorse or support them, and is not responsible for problems that they cause. Do not contact KISS about these plugins.
