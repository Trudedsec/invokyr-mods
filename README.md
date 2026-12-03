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

Download the mod zips from the **[latest release](https://github.com/Trudedsec/invokyr-mods/releases/latest)** and extract them into the Invokyr game folder (the one with `Invokyr.exe`). Each DLL lands in `BepInEx/plugins/<ModName>/`. Start the game, and settings are written to `BepInEx/config/` on first launch.

You only need to build from source if you want to change the mods.

## Building

Needs the .NET SDK (6.0 or newer).

1. Each `.csproj` points at the game folder through the `GameDir` property (default: `C:\Program Files (x86)\Steam\steamapps\common\Invokyr`). Change it if your game is elsewhere, or pass it on the command line.
2. Build:

   ```sh
   dotnet build TeamUpgrades -c Release -p:GameDir="D:\Path\To\Invokyr"
   dotnet build InvokyrRoomMap -c Release -p:GameDir="D:\Path\To\Invokyr"
   ```

The projects reference the BepInEx core assemblies and the generated interop assemblies from `GameDir`, and copy the built DLL into a plugins folder after each build.

## Credits

### Original mods these are based on

- **[BetterTeamUpgrades](https://github.com/W1ll-Gale/BetterTeamUpgrades)** by **MrBytesized** (W1ll-Gale), a mod for R.E.P.O. TeamUpgrades follows its design: host-only authority, per-upgrade share toggles, share and late-join chances, and late-join syncing.
- **[Minimap](https://thunderstore.io/c/repo/p/dig/Minimap/)** by **dig**, a mod for R.E.P.O. It inspired the corner minimap and zoom controls in InvokyrRoomMap.
- **[InvokyrMMap](https://www.nexusmods.com/invokyr/mods/25)** by **xmmya**, a room map mod for Invokyr, used as a reference for InvokyrRoomMap.
- **TeamUpgrades 1.0.0**, the earlier Invokyr version that TeamUpgrades 2.0.0 replaces. It kept the same plugin id and config keys, so existing configs carry over.

No code was copied from these mods. They target a different game (Unity Mono, Photon networking), so their ideas were rewritten for Invokyr (IL2CPP, Mirror networking).

### How they were built

- **[BepInEx 6](https://github.com/BepInEx/BepInEx)** (Unity IL2CPP build) loads the plugins.
- **[Il2CppInterop](https://github.com/BepInEx/Il2CppInterop)** and **[Cpp2IL](https://github.com/SamboyCoding/Cpp2IL)** (bundled with BepInEx) generate the managed interop assemblies the projects compile against.
- **[HarmonyX](https://github.com/BepInEx/HarmonyX)** patches the game's methods.
- **[ILSpy](https://github.com/icsharpcode/ILSpy)** (`ilspycmd`) was used to read the game's interop assemblies and study the reference mods. That is how the game's upgrade system (`CharacterUpgradesManager`, per-character Mirror `SyncList`s) and its player classes were mapped out.
- Built with the .NET SDK, targeting .NET 6.

Invokyr and its assets belong to their developers. This project is unofficial and not affiliated with them.
