# Build

The build works on Windows and on Linux. It needs no Mono and no Visual Studio.

## Prerequisites

- .NET SDK 10. The plugins target .NET Framework 4.8 through reference packages, and the tests target .NET 10.
- CRC3D3 and KCES2, in the versions of [README.md](README.md). The plugin projects reference the game DLLs in `CRC 3D 3_Data/Managed` and `CR EditSystem_Data/Managed`.
- Access to nuget.org and to the BepInEx feed (nuget.bepinex.dev). `nuget.config` names both.

## Local paths

Copy `LocalPaths.props.user.example` to `LocalPaths.props.user` and set:

- `KcesRoot`: KCES2 folder (the folder with `CR EditSystem.exe`).
- `Crc3d3Root`: CRC3D3 folder (the folder with `CRC 3D 3.exe`).
- `CopyToGame`: `true` copies each plugin DLL to `BepInEx/plugins/<name>/` after build.
- `ExtraPluginRoots`: more folders, separated by `;`, that also get plugins for both programs.

For CI or automated builds, `-p:KcesRoot=...` and `-p:Crc3d3Root=...` win over this file. This file wins over the environment variables `KCES2_ROOT` and `CRC3D3_ROOT`.

## Build

```
dotnet build KCES2-CRC3D3-Mods.slnx -c Release
```

Each plugin DLL is in `src/<plugin name>/bin/Release/`.

## Tests

```
dotnet test --solution KCES2-CRC3D3-Mods.slnx -c Release
```

Run `dotnet build` first. `dotnet test` builds the test projects, but it can skip a plugin project that no test project references.

## Code style

The rules are in [CODE_STYLE.md](CODE_STYLE.md). The build treats warnings as errors, so a style error stops the build.
