# Invokyr Room Map

A minimap and full level map for Invokyr. Rooms are revealed as you explore, teammates are always shown, and enemies appear only while you can hear them.

## Features

- **Corner minimap**, rotating with the player or north-up, with in-game zoom.
- **Full map** while holding **Tab**.
- **Exploration:** rooms you enter (and their neighbours) are revealed. Rooms your teammates enter can count for you too.
- **Hearing-based enemy tracking:** while walking you hear enemies a set number of rooms away. Sprinting drowns out distant sounds. When an enemy leaves your hearing range its marker stays at the last known spot and fades out.
- **Mimics** are flagged with a purple diamond.
- **Ignore lists** hide idols, statues and treasure dice.

## Installing

1. Install [BepInEx 6 (Unity IL2CPP)](https://builds.bepinex.dev/projects/bepinex_be) and run the game once.
2. Put `InvokyrRoomMap.dll` in `Invokyr/BepInEx/plugins/InvokyrRoomMap/`.

## Configuration

`BepInEx/config/local.invokyr.roommap.cfg`

| Section | Setting | Default | Description |
| --- | --- | --- | --- |
| 1 Display | `MinimapEnabled` | `true` | Show the corner minimap. |
| 1 Display | `MinimapSize` | `260` | Minimap size in pixels. |
| 1 Display | `MinimapZoom` | `5` | Pixels per metre. |
| 1 Display | `RotateWithPlayer` | `true` | Facing always up, or north-up. |
| 1 Display | `Opacity` | `0.92` | Map opacity (0–1). |
| 1 Display | `RevealWholeLayout` | `false` | Show every room dimmed from the start. |
| 2 Keys | `FullMapKey` | `Tab` | Hold for the full map. |
| 2 Keys | `ZoomInKey` / `ZoomOutKey` | `Equals` / `Minus` | Minimap zoom. |
| 3 Tracking | `HearingRoomsWalking` | `1` | Hearing range in rooms while walking. |
| 3 Tracking | `HearingRoomsSprinting` | `0` | Hearing range in rooms while sprinting. |
| 3 Tracking | `ForgetSeconds` | `2` | Fade-out time for enemies out of range. |
| 3 Tracking | `ShowTeammates` | `true` | Show teammates. |
| 3 Tracking | `ShareTeammateExploration` | `true` | Teammates' rooms count as explored. |
| 3 Tracking | `MimicTypes` | `MimicMonsterEntity` | Monster classes flagged as mimics. |
| 3 Tracking | `MimicAlwaysVisible` | `false` | Show mimics anywhere on the level. |
| 3 Tracking | `IgnoreTypes` / `IgnoreNames` | idols, statues, dice | Monsters never shown. |
| 3 Tracking | `DebugLog` | `false` | Log tracking details. |

Every monster type seen is written to `BepInEx/LogOutput.log` once, which helps when filling in `MimicTypes` or the ignore lists.

## Credits

- Inspired by **[Minimap](https://thunderstore.io/c/repo/p/dig/Minimap/)** by **dig** for R.E.P.O. Written separately for Invokyr. No code was copied.
- **[InvokyrMMap](https://www.nexusmods.com/invokyr/mods/25)** by **xmmya**, an existing Invokyr room map, used as a reference.
- Built on **BepInEx 6 (IL2CPP)** and **Il2CppInterop**. The game's level, room, player and monster classes were studied with **ILSpy** in the generated interop assemblies.
