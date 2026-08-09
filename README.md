# Mirror in Park

A real-time mirror in the Pratfall park, so you can actually look at the character you just spent ten minutes dressing up.

![The mirror in the park](https://github.com/Andrey04o/Pratfall-MirrorInPark/blob/main/.source/Screenshot.jpg?raw=true)

# Install

Subscribe on the Steam Workshop, or drop the mod folder into:

```text
Pratfall/mods/
```

The mirror appears in the park on its own.

# Settings

With [Universal Mod Config Menu](https://steamcommunity.com/sharedfiles/filedetails/?id=3768245118) installed, press **F6** and pick **Mirror in Park**:

| Setting | What it does |
| --- | --- |
| Resolution scale | The mirror renders at your screen resolution times this. Lower is faster and blurrier. |
| Show the mirror | Hides it without uninstalling. |

# Moving the mirror (only locally)

Launch with `--mirror-debug` to place it yourself:

| Key | Action |
| --- | --- |
| Numpad 0 | Drop the mirror in front of you |
| Numpad 8 / 2 / 4 / 6 | Move it |
| Numpad 1 / 3 | Rotate it |
| Numpad + / − | Taller / shorter |
| Numpad * / / | Wider / narrower |
| Numpad 5 | Save |

The placement is written to `%APPDATA%/Pratfall/mirror_in_park.cfg` and reloaded on the next launch.

# Building from source

Requires the [.NET SDK](https://dotnet.microsoft.com/download) 8.0 or newer and Pratfall installed — the build references the game's assembly.

```sh
git clone https://github.com/Andrey04o/Pratfall-MirrorInPark.git
cd Pratfall-MirrorInPark
./deploy.ps1
```

`deploy.ps1` builds the project and copies the DLL and manifest into `mods/mirror_in_park/`. Pass `-GameDir` if Pratfall is not at the default Steam path.

# See also

- [Pratfall VR](https://github.com/Andrey04o/PratfallVR) - VR mod for Pratfall.
