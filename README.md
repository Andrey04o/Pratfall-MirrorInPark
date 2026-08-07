# Mirror in Lobby

A real-time mirror in the Pratfall hub, so you can actually look at the character you just spent ten minutes dressing up.

The reflection is a true planar mirror — a second camera behind the mirror plane, rendered at your screen resolution and sampled in screen space — so it stays sharp when you walk up to it instead of pixelating like a fixed-size render target would.

In first person the game hides your own body. This mod reveals it while you are in front of the mirror, and puts it back afterwards.

# Install

Subscribe on the Steam Workshop, or drop the mod folder into:

```text
Pratfall/mods/mirror_in_lobby/
├── manifest.json
└── MirrorInLobby.dll
```

The mirror appears in the hub on its own. Nothing to configure to get started.

# Settings

With [Universal Mod Config Menu](https://steamcommunity.com/sharedfiles/filedetails/?id=3768245118) installed, press **F6** and pick **Mirror in Lobby**:

| Setting | What it does |
| --- | --- |
| Resolution scale | The mirror renders at your screen resolution times this. Lower is faster and blurrier. |
| Show the mirror | Hides it without uninstalling. |

Settings apply immediately and are saved to `%APPDATA%/Pratfall/mirror_in_lobby_config.cfg`.

The mod works fine without the config menu — it simply uses the defaults.

# Moving the mirror

Launch with `--mirror-debug` to place it yourself:

| Key | Action |
| --- | --- |
| Numpad 0 | Drop the mirror in front of you |
| Numpad 8 / 2 / 4 / 6 | Move it |
| Numpad 1 / 3 | Rotate it |
| Numpad + / − | Taller / shorter |
| Numpad * / / | Wider / narrower |
| Numpad 5 | Save |

The placement is written to `%APPDATA%/Pratfall/mirror_in_lobby.cfg` and reloaded on the next launch.

# Building from source

Requires the [.NET SDK](https://dotnet.microsoft.com/download) 8.0 or newer and Pratfall installed — the build references the game's assembly.

```sh
git clone https://github.com/Andrey04o/MirrorInLobby.git
cd MirrorInLobby
./deploy.ps1
```

`deploy.ps1` builds the project and copies the DLL and manifest into `mods/mirror_in_lobby/`. Pass `-GameDir` if Pratfall is not at the default Steam path.

# Notes

Godot cannot do oblique near-plane projection, so the reflection camera uses `set_frustum` with the near plane on the mirror surface and the frustum window narrowed to the part of the mirror currently on screen. That clips exactly, keeps texel density tied to the screen rather than the mirror's world size, and self-corrects as you walk away.

# See also

- [Pratfall VR](https://github.com/Andrey04o/PratfallVR) — roomscale VR for Pratfall. The mirror is excluded from the VR UI layers, so it reflects the world and not your wrist panels.
