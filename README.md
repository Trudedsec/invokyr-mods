# Invokyr Mods

BepInEx (IL2CPP) mods for **Invokyr**.

| Mod | What it does |
| --- | --- |
| [TeamUpgrades](TeamUpgrades/) | Shared team upgrades, late-join syncing and an in-game panel for the host to manage everyone's upgrades. Host only. |
| [InvokyrRoomMap](InvokyrRoomMap/) | Minimap and full level map that reveals rooms as you explore and shows enemies you can hear. |

## Requirements

- Invokyr
- [BepInEx 6 (Unity IL2CPP)](https://builds.bepinex.dev/projects/bepinex_be), run the game once so it generates `BepInEx/interop`

## Installing

Copy each mod's `.dll` into `Invokyr/BepInEx/plugins/<ModName>/` and start the game. Settings are written to `BepInEx/config/` on first launch.

## Building

Needs the .NET SDK (6.0 or newer).

1. Each `.csproj` points at the game folder through the `GameDir` property (default: `C:\Program Files (x86)\Steam\steamapps\common\Invokyr`). Change it if your game is elsewhere, or pass it on the command line.
2. Build:

   ```sh
   dotnet build TeamUpgrades -c Release -p:GameDir="D:\Path\To\Invokyr"
   dotnet build InvokyrRoomMap -c Release -p:GameDir="D:\Path\To\Invokyr"
   ```

The projects reference the BepInEx core assemblies and the generated interop assemblies from `GameDir`, and copy the built DLL into a plugins folder after each build.
