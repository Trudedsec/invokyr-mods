# Invokyr Mods

BepInEx mods for Invokyr.

| Mod | Version | Description | Download |
| --- | --- | --- | --- |
| [Team Upgrades](TeamUpgrades/) | 2.0.0 | Upgrades bought by one player are shared with the team. Host only. | [TeamUpgrades.zip](https://github.com/Trudedsec/invokyr-mods/releases/latest/download/TeamUpgrades.zip) |
| [Room Map](InvokyrRoomMap/) | 0.3.0 | Minimap and full map. Rooms show up as you explore, and enemies show when they're in your view. | [InvokyrRoomMap.zip](https://github.com/Trudedsec/invokyr-mods/releases/latest/download/InvokyrRoomMap.zip) |
| [Treasure Map](InvokyrTreasureMap/) | 0.2.0 | Optional add-on for Room Map. Treasure you spot gets marked on the map. | [InvokyrTreasureMap.zip](https://github.com/Trudedsec/invokyr-mods/releases/latest/download/InvokyrTreasureMap.zip) |

Treasure Map is a separate download. Room Map works fine without it. Install it only if you want treasure on your map.

Coming next: a true top-down map, as a separate add-on for Room Map. See the [roadmap](ROADMAP.md).

## Installing

1. Install [BepInEx 6 for Unity IL2CPP](https://builds.bepinex.dev/projects/bepinex_be) and start the game once so it can set itself up.
2. Download the zip for each mod you want from the [latest release](https://github.com/Trudedsec/invokyr-mods/releases/latest).
3. Extract it into the Invokyr folder (the one with `Invokyr.exe`). The mod ends up in `BepInEx/plugins/<ModName>/`.
4. Start the game. Each mod writes its settings file to `BepInEx/config/` the first time it runs.

## Building from source

You need the .NET SDK (6.0 or newer). The projects look for the game in `C:\Program Files (x86)\Steam\steamapps\common\Invokyr`. If yours is somewhere else, pass `GameDir`:

```sh
dotnet build TeamUpgrades -c Release -p:GameDir="D:\Path\To\Invokyr"
dotnet build InvokyrRoomMap -c Release -p:GameDir="D:\Path\To\Invokyr"
dotnet build InvokyrTreasureMap -c Release -p:GameDir="D:\Path\To\Invokyr"
```

Each build copies the DLL into the game's `BepInEx/plugins` folder. Building Treasure Map builds Room Map too, since it depends on it.

## Credits

- [BetterTeamUpgrades](https://github.com/W1ll-Gale/BetterTeamUpgrades) by MrBytesized (R.E.P.O.), the idea behind Team Upgrades.
- [Minimap](https://thunderstore.io/c/repo/p/dig/Minimap/) by dig (R.E.P.O.), the idea behind the Room Map minimap.
- [InvokyrMMap](https://www.nexusmods.com/invokyr/mods/25) by xmmya, an earlier Invokyr room map used as a reference.

These were used for ideas only. The mods here were written for Invokyr from scratch.

Built with [BepInEx 6](https://github.com/BepInEx/BepInEx), [Il2CppInterop](https://github.com/BepInEx/Il2CppInterop), [HarmonyX](https://github.com/BepInEx/HarmonyX) and [ILSpy](https://github.com/icsharpcode/ILSpy).

Invokyr belongs to its developers. These mods are unofficial.
