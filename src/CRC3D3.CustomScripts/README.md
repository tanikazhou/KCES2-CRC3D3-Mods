# CRC3D3 Custom Scripts

Script file loader for CRC3D3.

- Serves `.ks` files from mod folders: one folder per mod in `BepInEx/CustomScripts/`, for example `BepInEx/CustomScripts/MyMod/my_event.ks`.
- A file with the name of a game script replaces that script. A file with a new name adds a script that other scripts can call.
- Only files directly in a mod folder count. Subfolders, other file types, empty files and files over 1 MiB are not used.
- If two mods have a file with the same name, neither copy is used: the game uses its own file, and the log shows an error.
- `.patch` files (unified diff, e.g. from `diff -u` or `git diff`) in a mod folder change only the lines they name. They apply on top of the game script or of a mod's copy, and several mods can patch one script.
- A patch finds its lines by content, not by line number. If the script already has the fix, the patch skips itself. If the lines changed, the whole patch is skipped, and the log shows a warning.
- New, changed and removed files take effect within about one second, at the next load of that script. No restart.
- The log (`BepInEx/LogOutput.log`) lists each used file ("replaces game file" or "new file"), each conflict, each file that is not used and each patch result ("patched by", "already fixed", "does not apply").

Toggleable in Plugin settings (ConfigManager).
