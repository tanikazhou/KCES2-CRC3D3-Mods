# KCES2-CRC3D3-Mods

BepInEx 5 plugins for KCES2 and CRC3D3.

## Supported games

- CRC3D3 1.3.2.
- KCES2 1.36.5.

Only the latest version is supported. The trials are no longer supported.

At time of writing, CRC3D3.KCES2LoaderFix also works on COM3D2.5 (which loads KCES1) because of how trivial it is.

## Plugins for KCES2 and CRC3D3

| Plugin                                           | Effect                                          |
|--------------------------------------------------|-------------------------------------------------|
| [KCES2.SkipIntro](src/KCES2.SkipIntro/README.md) | Skips the logo and the caution screen at start. |

## Plugins for CRC3D3

| Plugin                                                       | Effect                                                                              |
|--------------------------------------------------------------|-------------------------------------------------------------------------------------|
| [CRC3D3.CheatWindow](src/CRC3D3.CheatWindow/README.md)       | Shows a window (F8) for money, time, cast values and items.                         |
| [CRC3D3.CustomScripts](src/CRC3D3.CustomScripts/README.md)   | Loads `.ks` script files and script patches from mod folders.                       |
| [CRC3D3.DebugTools](src/CRC3D3.DebugTools/README.md)         | Shows a debug overlay with the field event points in range and their scripts.       |
| [CRC3D3.EscMenu](src/CRC3D3.EscMenu/README.md)               | Adds the Esc menu rows that other plugins declare, with shared groups.              |
| [CRC3D3.KCES2LoaderFix](src/CRC3D3.KCES2LoaderFix/README.md) | Fixes KCES2 started from CRC3D3 (Edit buttons) loading without its BepInEx plugins. |
| [CRC3D3.KeyHints](src/CRC3D3.KeyHints/README.md)             | Shows key hints at the bottom right for keys that other plugins declare.            |
| [CRC3D3.RomanceCheats](src/CRC3D3.RomanceCheats/README.md)   | Adds a Time Left pause button and click-to-set bars to the romance play screen.     |
| [CRC3D3.TextFit](src/CRC3D3.TextFit/README.md)               | Fits text that is longer than its text box, for example translated text.            |

## Developer projects

| Project                                                      | Use                                                                                 |
|--------------------------------------------------------------|-------------------------------------------------------------------------------------|
| [KCES2.Fusebox](src/KCES2.Fusebox/README.md)                 | Shared source code for the plugins of this repo. Not a plugin.                      |
| `tools/CRC3D3.CustomScripts.PatchCheck`                      | Checks the script patches of a mod folder against a CRC3D3 script extract.          |

## Install

1. Install BepInEx 5 (x64) in the CRC3D3 folder, the folder with `CRC 3D 3.exe`. The plugins are tested with BepInEx 5.4.23.5.
2. For the plugins in KCES2, also install BepInEx 5 (x64) in the KCES2 folder, the folder with `CR EditSystem.exe`.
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
