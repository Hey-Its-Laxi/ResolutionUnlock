# Resolution Unlock

A small BepInEx 5 plugin for Unity games that only offer a few fixed window sizes.
It replaces the size the game asks for with a size you choose, and the game's own size keys keep working.

No other mods or libraries are needed. One DLL, one config file.

## Tested games

All four are Unity Mono, 64-bit, and use `Screen.SetResolution`.

| Game | Unity version | Result |
|---|---|---|
| HOUSHOU PLAYER | 2021.1.16f1 | 540x960 -> 1161x2064 (F1), 774x1376 (F2) |
| KAGUYA PLAYER | 2019.2.17f1 | same sizes |
| KIZUNA PLAYER | 2019.2.17f1 | same sizes |
| OURO PLAYER | 2021.1.16f1 | same sizes, runs next to Texture_Replacer |

Sizes measured on a 3840x2160 screen (work area 3840x2160). A smaller screen fits to its own work area,
so it gets smaller numbers.

Other Unity Mono games that call `Screen.SetResolution` should work too. That is not tested.

IL2CPP games are not supported. They need a BepInEx 6 build and a port.

## Install

1. Install BepInEx 5.4.23.2 x64 in the game folder: https://github.com/BepInEx/BepInEx/releases
   Unpack it next to the game's `.exe`.
2. Put `ResolutionUnlock.dll` in `BepInEx/plugins/`.
3. Start the game once. Close it.
4. Edit `BepInEx/config/resolutionunlock.cfg` and start the game again.

The log is `BepInEx/LogOutput.log`. Each rewrite is logged, for example:

```
Game asked 540x960. Using 1161x2064 (x2.15).
Window is now 1161x2064, mode Windowed.
```

## Settings

| Key | Default | Meaning |
|---|---|---|
| `Scale` | `0` | `0` fits the screen. `2` doubles. `3` triples. A value that does not fit is reduced. |
| `Width` | `0` | `0` = automatic. Exact width for the biggest size the game asks for. |
| `Height` | `0` | `0` = automatic. Exact height for the biggest size the game asks for. |
| `Mode` | `Windowed` | `Windowed`, `FullScreenWindow`, `ExclusiveFullScreen` or `MaximizedWindow`. |
| `OverrideGameResolution` | `true` | Replace the sizes the game asks for, including its size keys. |
| `LockResolution` | `true` | Put the window back if something changes its size. Stops after 10 tries. |
| `BaseWidth`, `BaseHeight` | learned | The biggest size the game asks for. The mod fills this in. Leave it alone. |
| `LogGraphicsInfo` | `true` | Log the camera and render texture sizes 3 seconds after start. |

If both `Width` and `Height` are set, the smaller of the two wins and the game's shape is kept.
`Scale` wins over `Width` and `Height`.

## How the size is chosen

- The biggest size the game asks for is the base (540x960 in the tested games).
- The mod saves the base in `BaseWidth` and `BaseHeight`, so a smaller size stays smaller after a restart.
- Smaller requests keep their ratio. F2 (360x640) is exactly 2/3 of F1, so it gets 2/3 of the window.
- The window never gets bigger than the Windows work area of the main screen.
- The window keeps its shape and at least 64 pixels on the short side when that still fits the screen.

## Extreme values

The game stayed open in every case. `Scale = 100`, `Scale = 1.2967422` and `Width = 1, Height = 1`
were run on all four games, with the same result on each.

| Setting | HOUSHOU result | Also run on KAGUYA, KIZUNA, OURO |
|---|---|---|
| `Scale = 100` | reduced to the fit size | yes, same |
| `Scale = 6` | reduced to the fit size | no |
| `Scale = 1.2967422` | 467x830 (F2) | yes, 700x1245 (F1) |
| `Scale = -3` | ignored, fit size | no |
| `Scale = 0.0001` | 64x114 | no |
| `Width = 99999`, `Height = 99999` | reduced to the fit size | no |
| `Width = 1`, `Height = 1` | 64x114 | yes, same |
| `Width = 7680`, `Height = 100` | 64x114 | no |

## Limits

- A game that draws into a fixed small image and then stretches it will not get sharper.
  The tested games draw straight to the screen.
- `FullScreenWindow` and `Windowed` were tested. Unity switches the display mode for `FullScreenWindow`.
  There is no letterbox option yet, so a 9:16 picture on a 16:9 monitor can stretch.
- The fit uses the main screen only. A game on a second monitor is sized for the main one.
- Only the four games above are tested.

## Build

The build needs `BepInEx.dll` and `0Harmony.dll` from BepInEx 5.4.23.2.
They are not in this repository. Point the build at your BepInEx install:

```
cd src/ResolutionUnlock
dotnet build -c Release -p:BepInExCore="C:\path\to\game\BepInEx\core"
```

Or put the two DLLs in `src/ResolutionUnlock/_refs/BepInEx` and run:

```
dotnet build -c Release
```

The output is `bin/Release/netstandard2.0/ResolutionUnlock.dll`.

## License

MIT. See `LICENSE`. BepInEx is LGPL-2.1; see `THIRD-PARTY-NOTICES.md`.
